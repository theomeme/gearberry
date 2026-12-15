using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

public readonly record struct Estacao(int Casa, int Tipo);
public readonly record struct Canal(int De, int Para, int Tipo, int Via = -1);

// A coluna extra à esquerda dá espaço para a primeira árvore e seus ramais.
// As casas são identificadores estáveis nas gravações. Mover atualiza os dois extremos.
public sealed record Rede(Estacao[] Unidades, Canal[] Canais)
{
    public const int Largura = 13, Altura = 8, Passo = Largura + 1;
    public const int Nativa = 3 * Passo;
    public static int Casa(int x, int z) => x >= -1 && x < Largura && z >= 0 && z < Altura ? x + 1 + z * Passo : -1;
    public static bool Dentro(int p) => p >= 0 && p < Passo * Altura && p % Passo != 0;
    public static Rede Vazia() => new(new[] { new Estacao(Nativa, 0) }, Array.Empty<Canal>());
    public int Tipo(int casa)
    {
        foreach (var u in Unidades) if (u.Casa == casa) return u.Tipo;
        return -1;
    }
    public Rede Adicionar(int casa, int tipo) => this with { Unidades = Unidades.Append(new Estacao(casa, tipo)).ToArray() };
    public Rede Mover(int de, int para) => this with
    {
        Unidades = Unidades.Select(u => u.Casa == de ? u with { Casa = para } : u).ToArray(),
        Canais = Canais.Select(c => c with { De = c.De == de ? para : c.De, Para = c.Para == de ? para : c.Para }).ToArray()
    };
    public Rede Remover(int casa) => this with
    {
        Unidades = Unidades.Where(u => u.Casa != casa).ToArray(),
        Canais = Canais.Where(c => c.De != casa && c.Para != casa).ToArray()
    };
    public Rede Desligar(int i) => this with { Canais = Canais.Where((c, j) => j != i).ToArray() };
    public Rede Ligar(int a, int b, int tipo, int via = -1)
    {
        if (Tipo(a) > Tipo(b)) (a, b) = (b, a);
        var canal = new Canal(a, b, tipo, via);
        int i = Array.FindIndex(Canais, c => c.De == a && c.Para == b);
        return this with { Canais = i < 0 ? Canais.Append(canal).ToArray() : Canais.Select((c, j) => j == i ? canal : c).ToArray() };
    }
    public static Rede Exemplo()
    {
        var r = Vazia();
        foreach (int z in new[] { 1, 5 })
        {
            int coletor = Casa(1, z), processador = Casa(7, z), prato = Casa(11, z);
            r = r.Adicionar(coletor, 1).Adicionar(processador, 3).Adicionar(prato, 4)
                .Ligar(Nativa, coletor, 2).Ligar(processador, prato, 2);
            foreach (int linha in new[] { z - 1, z + 1 })
            {
                int deposito = Casa(4, linha);
                r = r.Adicionar(deposito, 2).Ligar(coletor, deposito, 1).Ligar(deposito, processador, linha < z ? 3 : 1);
            }
        }
        return r;
    }

    public bool Tracar(out int[][] rotas, out string erro)
    {
        rotas = Array.Empty<int[]>();
        erro = "A macieira da borda faz parte do terreno.";
        if (Unidades == null || Canais == null || !Unidades.Contains(new Estacao(Nativa, 0))) return false;
        var postos = new Dictionary<int, int>();
        var livresParaPet = new HashSet<int>();
        foreach (var u in Unidades)
        {
            erro = "Escolha uma casa livre na grade.";
            if ((u.Casa != Nativa && !Dentro(u.Casa)) || u.Tipo is < 0 or > 4 || !postos.TryAdd(u.Casa, u.Tipo)) return false;
            if (u.Tipo == 4) livresParaPet.Add(u.Casa - Passo);
        }
        erro = "Deixe uma casa livre atrás de cada alimentador para o pet.";
        if (livresParaPet.Any(c => !Dentro(c) || postos.ContainsKey(c))) return false;
        var bloqueadas = new HashSet<int>(postos.Keys);
        bloqueadas.UnionWith(livresParaPet);
        var pares = new HashSet<(int, int)>();
        foreach (var c in Canais)
        {
            erro = "Ligue etapas vizinhas da cadeia de produção.";
            if (!postos.TryGetValue(c.De, out int a) || !postos.TryGetValue(c.Para, out int b) || b != a + 1 ||
                c.Tipo is < 1 or > 4 || !pares.Add((c.De, c.Para))) return false;
            erro = "O ponto de desvio precisa de uma casa livre.";
            if (c.Via != -1 && (!Dentro(c.Via) || !bloqueadas.Add(c.Via))) return false;
        }
        rotas = new int[Canais.Length][];
        // Tentativas limitadas para manter a prévia responsiva mesmo com muitas ligações.
        var ordem = Enumerable.Range(0, Canais.Length).OrderByDescending(i => Canais[i].Via >= 0).ToList();
        for (int tentativa = 0; tentativa < 6; tentativa++)
        {
            var ocupadas = new HashSet<int>(bloqueadas);
            int falha = -1;
            foreach (int i in ordem)
            {
                var c = Canais[i];
                var rota = Trilha(c.De, c.Para, c.Via, ocupadas);
                if (rota == null) { falha = i; break; }
                rotas[i] = rota;
                ocupadas.UnionWith(rota);
            }
            if (falha < 0) { erro = ""; return true; }
            if (ordem[0] == falha) break;
            ordem.Remove(falha);
            ordem.Insert(0, falha);
        }
        erro = "Sem passagem. Mova uma máquina ou marque um desvio livre.";
        return false;
    }

    private static int[]? Trilha(int de, int para, int via, HashSet<int> ocupadas)
    {
        if (via < 0) return Buscar(de, para, ocupadas)?.ToArray();
        var caminho = Passar(de, para);
        if (caminho != null) return caminho;
        caminho = Passar(para, de);
        if (caminho != null) Array.Reverse(caminho);
        return caminho;
        int[]? Passar(int a, int b)
        {
            var parte = Buscar(a, via, ocupadas);
            if (parte == null) return null;
            var resto = Buscar(via, b, new HashSet<int>(ocupadas.Concat(parte)));
            return resto == null ? null : parte.Concat(resto.Skip(1)).ToArray();
        }
    }

    private static List<int>? Buscar(int inicio, int fim, HashSet<int> bloqueio)
    {
        int[] pais = new int[Altura * Passo];
        Array.Fill(pais, -1);
        var fila = new Queue<int>();
        fila.Enqueue(inicio);
        pais[inicio] = inicio;
        while (fila.TryDequeue(out int p))
        {
            if (p == fim)
            {
                var passos = new List<int>();
                for (; p != inicio; p = pais[p]) passos.Add(p);
                passos.Add(inicio);
                passos.Reverse();
                return passos;
            }
            int x = p % Passo - 1, z = p / Passo;
            Visitar(Casa(x + 1, z)); Visitar(Casa(x - 1, z));
            Visitar(Casa(x, z - 1)); Visitar(Casa(x, z + 1));
            void Visitar(int q)
            {
                if (q < 0 || pais[q] != -1 || q != fim && bloqueio.Contains(q)) return;
                if (q % Passo == 0 && inicio != Nativa && fim != Nativa) return;
                pais[q] = p;
                fila.Enqueue(q);
            }
        }
        return null;
    }

    // Fluxo máximo em maçãs/min. Dividir cada máquina em entrada e saída
    // limita a produção dela mesmo com várias conexões. Uma porção usa duas maçãs.
    public int Potencial()
    {
        int n = Unidades.Length * 2 + 2, fonte = n - 2, fim = n - 1;
        var limite = new int[n, n];
        var indice = new Dictionary<int, int>();
        for (int i = 0; i < Unidades.Length; i++)
        {
            var u = Unidades[i];
            indice[u.Casa] = 2 * i;
            limite[2 * i, 2 * i + 1] = Fluxo.Ritmo[u.Tipo] * (u.Tipo >= 3 ? 2 : 1);
            if (u.Tipo == 0) limite[fonte, 2 * i] = 10000;
            if (u.Tipo == 4) limite[2 * i + 1, fim] = 10000;
        }
        foreach (var c in Canais) limite[indice[c.De] + 1, indice[c.Para]] = 10000;
        int total = 0;
        while (true)
        {
            int[] pai = new int[n]; Array.Fill(pai, -1);
            var fila = new Queue<int>();
            fila.Enqueue(fonte); pai[fonte] = fonte;
            while (fila.TryDequeue(out int i) && pai[fim] < 0)
                for (int j = 0; j < n; j++)
                    if (pai[j] < 0 && limite[i, j] > 0) { pai[j] = i; fila.Enqueue(j); }
            if (pai[fim] < 0) return total;
            int extra = int.MaxValue;
            for (int p = fim; p != fonte; p = pai[p]) extra = Math.Min(extra, limite[pai[p], p]);
            for (int p = fim; p != fonte; p = pai[p]) { limite[pai[p], p] -= extra; limite[p, pai[p]] += extra; }
            total += extra;
        }
    }
}

public sealed class ArquivoRede
{
    private readonly string _pasta;
    private readonly List<Rede> _salvas = new();
    public int Total => _salvas.Count;
    public Rede Ler(int i) => _salvas[i];
    public ArquivoRede(string raiz)
    {
        _pasta = Path.Combine(raiz, "V7");
        if (!Directory.Exists(_pasta)) return;
        try
        {
            foreach (string nome in Directory.GetFiles(_pasta, "*.json").OrderBy(s => s, StringComparer.Ordinal))
            {
                try
                {
                    var r = JsonSerializer.Deserialize<Rede>(File.ReadAllText(nome));
                    if (r != null && r.Tracar(out _, out _)) _salvas.Add(r);
                }
                catch (JsonException) { }
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
    public bool Salvar(Rede r)
    {
        if (!r.Tracar(out _, out _)) return false;
        if (Total > 0 && _salvas[^1].Unidades.SequenceEqual(r.Unidades) && _salvas[^1].Canais.SequenceEqual(r.Canais)) return true;
        try
        {
            Directory.CreateDirectory(_pasta);
            string nome = Path.Combine(_pasta, $"{DateTime.UtcNow:yyyyMMdd-HHmmss-fffffff}-{Guid.NewGuid():N}.json");
            File.WriteAllText(nome + ".tmp", JsonSerializer.Serialize(r));
            File.Move(nome + ".tmp", nome);
            _salvas.Add(r);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
    }
}
