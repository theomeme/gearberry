using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text.Json;

// Na grade, uma casa é o índice da linha vezes a largura mais a coluna.
// Cada par consecutivo de máquinas tem uma ligação, opcional durante a edição.
public readonly record struct Ligacao(int Tipo, int Via = -1)
{
    public const int Desligada = 0, Esteira = 1, Tubo = 2;
    public bool Ativa => Tipo != Desligada;
}

public sealed record Planta(int[] Casas, Ligacao[] Ligacoes)
{
    public const int Colunas = 11, Linhas = 6;
    public static readonly string[] Nomes = { "Macieira", "Coletor", "Depósito", "Processador", "Alimentador", "Poço", "Caixa d’água" };
    public static int Casa(int x, int z) => x >= 0 && x < Colunas && z >= 0 && z < Linhas ? z * Colunas + x : -1;
    public static bool Dentro(int p) => p >= 0 && p < Colunas * Linhas;
    public int Pet => Casas[4] - Colunas;
    public int Total => Ligacoes.Count(l => l.Ativa);
    public static Planta Inicial() => new(new[] { Casa(1, 2), Casa(3, 3), Casa(5, 1), Casa(7, 3), Casa(9, 2) },
        new Ligacao[] { new(1), new(2), new(1), new(0) });

    public Planta Mover(int i, int casa)
    {
        int[] novas = (int[])Casas.Clone();
        novas[i] = casa;
        return this with { Casas = novas };
    }
    public Planta Ligar(int i, Ligacao ligacao)
    {
        var novas = (Ligacao[])Ligacoes.Clone();
        novas[i] = ligacao;
        return this with { Ligacoes = novas };
    }

    public bool Tracar(out int[][] rotas)
    {
        rotas = new int[4][];
        if (Casas is not { Length: 5 } || Ligacoes is not { Length: 4 } || !Dentro(Pet)
            || !Casas.All(Dentro) || Casas.Append(Pet).Distinct().Count() != 6 ||
            Ligacoes.Any(l => l.Tipo is < 0 or > 4 || l.Via != -1 && !Dentro(l.Via))) return false;
        var ocupadas = new HashSet<int>(Casas) { Pet };
        foreach (var l in Ligacoes)
            if (l.Ativa && l.Via >= 0 && !ocupadas.Add(l.Via)) return false;
        // Se o primeiro caminho fechar outra saída, tente montar as ligações em outra ordem.
        return Resolver(0, ocupadas, rotas);
    }

    private bool Resolver(int n, HashSet<int> usadas, int[][] rotas)
    {
        if (n == 4) return true;
        for (int i = 0; i < 4; i++)
        {
            if (rotas[i] != null) continue;
            var l = Ligacoes[i];
            if (!l.Ativa)
            {
                rotas[i] = Array.Empty<int>();
                if (Resolver(n + 1, usadas, rotas)) return true;
                rotas[i] = null!;
                return false;
            }
            int a = Casas[i], b = Casas[i + 1];
            var caminho = Buscar(a, l.Via < 0 ? b : l.Via, usadas);
            if (caminho == null) return false;
            var bloqueio = new HashSet<int>(usadas);
            bloqueio.UnionWith(caminho);
            if (l.Via >= 0)
            {
                var fim = Buscar(l.Via, b, bloqueio);
                if (fim == null) continue;
                caminho.AddRange(fim.Skip(1));
                bloqueio.UnionWith(fim);
            }
            rotas[i] = caminho.ToArray();
            if (Resolver(n + 1, bloqueio, rotas)) return true;
            rotas[i] = null!;
        }
        return false;
    }

    private static List<int>? Buscar(int inicio, int fim, HashSet<int> usadas)
    {
        var anterior = new int[Colunas * Linhas];
        Array.Fill(anterior, -1);
        var fila = new Queue<int>();
        fila.Enqueue(inicio);
        anterior[inicio] = inicio;
        while (fila.TryDequeue(out int p))
        {
            if (p == fim)
            {
                var passos = new List<int>();
                for (; p != inicio; p = anterior[p]) passos.Add(p);
                passos.Add(inicio);
                passos.Reverse();
                return passos;
            }
            int x = p % Colunas, z = p / Colunas;
            Visitar(Casa(x + 1, z)); Visitar(Casa(x - 1, z));
            Visitar(Casa(x, z + 1)); Visitar(Casa(x, z - 1));
            void Visitar(int q)
            {
                if (q < 0 || anterior[q] >= 0 || q != fim && usadas.Contains(q)) return;
                anterior[q] = p;
                fila.Enqueue(q);
            }
        }
        return null;
    }
}

// Um item por transporte. A saída só libera o item quando o destino tem espaço.
public sealed class Producao
{
    private readonly float[] _segundos = new float[4];
    public readonly float[] Curso = { -1, -1, -1, -1 };
    public Lanche Pet { get; } = new(true);
    public int Colhidas { get; private set; }
    public int Estoque { get; private set; }
    public int Ingredientes { get; private set; }
    public float Coleta { get; private set; }
    public float Preparo { get; private set; }
    public int Porcoes { get; private set; }
    public bool Pausa { get; set; }
    public bool Fim => Pet.Terminou;
    public float Tempo { get; private set; }
    private float _safra = .4f;
    public Producao(Planta planta)
    {
        if (!planta.Tracar(out var rotas) || planta.Total != 4) throw new ArgumentException("Faltam conexões.");
        for (int i = 0; i < 4; i++)
        {
            var tipo = planta.Ligacoes[i].Tipo;
            _segundos[i] = (rotas[i].Length - 1) * (tipo == 1 ? .55f : .36f) + (tipo > 2 ? .5f * (tipo - 2) : 0);
        }
    }
    public void Avancar(float dt)
    {
        if (Pausa) return;
        Pet.AvancarPet(dt);
        if (Fim) return;
        Tempo += dt;
        for (int i = 0; i < 4; i++)
            if (Curso[i] >= 0) Curso[i] = Math.Min(1, Curso[i] + dt / _segundos[i]);
        if (Curso[3] >= 1 && !Pet.TigelaCheia) { Pet.Receber(); Curso[3] = -1; }
        if (Ingredientes == 2)
        {
            Preparo = Math.Min(1, Preparo + dt / 2.8f);
            if (Preparo >= 1 && Curso[3] < 0)
            {
                Ingredientes = 0;
                Porcoes++;
                Preparo = Curso[3] = 0;
            }
        }
        if (Curso[2] >= 1 && Ingredientes < 2) { Ingredientes++; Curso[2] = -1; }
        if (Estoque > 0 && Curso[2] < 0) { Estoque--; Curso[2] = 0; }
        if (Curso[1] >= 1 && Estoque < 3) { Estoque++; Curso[1] = -1; }
        if (Coleta > 0)
        {
            Coleta = Math.Min(1, Coleta + dt / .65f);
            if (Coleta >= 1 && Curso[1] < 0) { Coleta = 0; Curso[1] = 0; }
        }
        if (Curso[0] >= 1 && Coleta == 0) { Curso[0] = -1; Coleta = .001f; }
        _safra -= dt;
        if (_safra <= 0 && Curso[0] < 0 && Colhidas < Lanche.Meta * 2)
        {
            Colhidas++;
            Curso[0] = 0;
            _safra = 1.15f;
        }
    }
}

public sealed class ArquivoLinha
{
    private readonly string _pasta;
    private readonly List<Planta> _salvas = new();
    public int Total => _salvas.Count;
    public Planta Ler(int i) => _salvas[i];
    public ArquivoLinha(string raiz)
    {
        _pasta = Path.Combine(raiz, "V6");
        if (!Directory.Exists(_pasta)) return;
        try
        {
            foreach (var nome in Directory.GetFiles(_pasta, "*.json").OrderBy(p => p, StringComparer.Ordinal))
            {
                try
                {
                    var p = JsonSerializer.Deserialize<Planta>(File.ReadAllText(nome));
                    if (p != null && p.Tracar(out _) && p.Total == 4) _salvas.Add(p);
                }
                catch (JsonException) { }
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
    public bool Salvar(Planta p)
    {
        if (!p.Tracar(out _) || p.Total != 4) return false;
        if (Total > 0 && _salvas[^1].Casas.SequenceEqual(p.Casas) && _salvas[^1].Ligacoes.SequenceEqual(p.Ligacoes)) return true;
        try
        {
            Directory.CreateDirectory(_pasta);
            string nome = Path.Combine(_pasta, $"{DateTime.UtcNow:yyyyMMdd-HHmmss-fffffff}-{Guid.NewGuid():N}.json");
            File.WriteAllText(nome + ".tmp", JsonSerializer.Serialize(p));
            File.Move(nome + ".tmp", nome);
            _salvas.Add(p);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
    }
}
