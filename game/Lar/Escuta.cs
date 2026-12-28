using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.InteropServices;

namespace Gearberry;

// Um toque. Sem lugar, é um sinal para o jogador. A espera é contada em segundos da fazenda.
public readonly record struct Evento(Som Som, Vector3? Onde, float Espera = 0);

// Algo que soa sem parar. A chave reconhece a mesma máquina de um quadro para o outro.
// A fase, quando existe, é o segundo do arquivo que combina com a animação.
public readonly record struct Continuo(int Chave, Som Som, Vector3 Onde, float Ganho, float Fase = -1);

// Lugares que só a cena conhece.
public sealed record Palco
{
    public required Vector3 Bomba { get; init; }
    public required Vector3 Estufa { get; init; }
    public required Vector3 Serraria { get; init; }
    public required Vector3 Pedreira { get; init; }
    public required Vector3 Moenda { get; init; }
    public required Vector3 Celeiro { get; init; }
    public required Vector3 Distribuidor { get; init; }
    public required Vector3 Mesa { get; init; }
    public required Vector3 Tigela { get; init; }
    public required Func<int, Vector3> Celula { get; init; }
    public required Vector3 Roletes { get; init; }
    public required Func<int, Vector3> Balcao { get; init; }
}

// Ouve a simulação. Compara cada quadro com o anterior e conta o que mudou, sem alterar a fazenda.
public sealed class Escuta(Palco palco)
{
    // Máquinas, galpões e campos já dividem uma numeração na indústria. O resto fica acima dela.
    const int Grade = 1_000_000, Estufas = 2_000_000, Fixas = 3_000_000, Chafarizes = 4_000_000;
    // Metros além dos quais nenhuma máquina é ouvida.
    const float Alcance = 40;
    const float AlturaDaColeta = 2.24f, AlturaDaPonte = 2.2f;

    struct Marca
    {
        public int Quadro, Golpes, Entrada, Saida;
        public double Progresso;
    }

    public List<Evento> Eventos { get; } = [];
    public List<Continuo> Continuos { get; } = [];

    readonly Dictionary<int, Marca> marcas = [];
    readonly Dictionary<int, (Viagem? Viagem, int Carga)> pontes = [];
    readonly List<double> cultivos = [], fluxos = [];
    readonly int[] mesa = new int[Mesa.Cardapio.Length];
    Fazenda? conhecida;
    Vector3 ouvido;
    readonly Dictionary<int, (bool NoBalcao, int Tem, bool Saiu)> fregueses = [];
    int quadro, vendas, depositos, despachos, goles, etapa, metas, descobertas, encomendas, chegadas;
    double lanche, sede, segundo;
    bool abastecida;

    // O jogador encheu uma máquina com as mãos. Esse gesto já tem o próprio som.
    public void Abastecer() => abastecida = true;

    public void Observar(Fazenda f, Vector3 onde, bool parada, float dt)
    {
        Eventos.Clear();
        Continuos.Clear();
        ouvido = onde;
        quadro++;
        bool nova = conhecida != f;
        if (nova)
        {
            conhecida = f;
            marcas.Clear();
            pontes.Clear();
            cultivos.Clear();
            fluxos.Clear();
            fregueses.Clear();
            procura = 0;
        }
        OuvirCultivo(f);
        OuvirGrade(f);
        OuvirIndustria(f);
        OuvirGalpoes(f);
        OuvirCampos(f);
        OuvirRedes(f, dt);
        OuvirMochis(f);
        OuvirFeira(f.Feira);
        OuvirJardim(f.Decoracao);
        if (Subiu(ref etapa, f.Etapa)) Eventos.Add(new(Mistura.Objetivo, null));
        if (Subiu(ref metas, f.Mesa.Feitas)) Eventos.Add(new(Mistura.Meta, null));
        if (Subiu(ref descobertas, f.Pesquisa.Total)) Eventos.Add(new(Mistura.Descoberta, null));
        // Uma fazenda que acabou de abrir não conta o que passou, e uma parada não trabalha.
        if (nova) Eventos.Clear();
        if (parada) Continuos.Clear();
        abastecida = false;
    }

    // --- Auxiliares ---

    static Vector3 Em(Terreno t, float altura = 1) => new(t.X, altura, t.Z);
    static Vector3 Em(Junta j, float altura = .5f) => new(j.X, altura, j.Z);
    bool Longe(Vector3 p, float alcance) => Vector3.DistanceSquared(p, ouvido) > alcance * alcance;

    void Soar(Som som, Vector3 onde, float espera = 0)
    {
        if (!Longe(onde, som.Longe)) Eventos.Add(new(som, onde, espera));
    }

    void Continuar(int chave, Som som, Vector3 onde, float ganho = 1, float fase = -1)
    {
        if (Longe(onde, som.Longe)) return;
        ganho *= som.Ganho(Vector3.Distance(onde, ouvido));
        if (ganho > .003f) Continuos.Add(new(chave, som, onde, ganho, fase));
    }

    static bool Subiu(ref int antes, int agora)
    {
        bool subiu = agora > antes;
        antes = agora;
        return subiu;
    }

    static bool Cruzou(double antes, double agora, double marca) => antes < marca && agora >= marca;

    // Quem saiu do alcance e voltou começa de novo, sem contar o que fez enquanto isso.
    ref Marca Lembrar(int chave, out bool recente)
    {
        ref var marca = ref CollectionsMarshal.GetValueRefOrAddDefault(marcas, chave, out bool existia);
        recente = existia && marca.Quadro == quadro - 1;
        marca.Quadro = quadro;
        return ref marca;
    }

    // --- Estufas, celeiro e grade ---

    void OuvirCultivo(Fazenda f)
    {
        var h = f.Horta;
        bool mesmas = cultivos.Count == f.Linha.Total;
        if (!mesmas) { cultivos.Clear(); cultivos.AddRange(new double[f.Linha.Total]); }
        for (int i = 0; i < f.Linha.Total; i++)
        {
            var modulo = i == 0 ? h : f.Linha.Modulos[i - 1];
            double antes = cultivos[i], agora = cultivos[i] = modulo.Cultivo;
            var p = i == 0 ? palco.Estufa : Em(f.Linha.Local(i - 1));
            // O ciclo volta a zero quando o coletor termina a estufa.
            if (mesmas && agora < antes) Soar(Mistura.Colheita, p);
            if (h.CultivoLigado && !modulo.PausaLocal && agora is > 0 and < Irrigacao.Rega) Continuar(Estufas + i, Mistura.Aspersor, p);
        }
        if (Subiu(ref vendas, h.Colheitas - h.Enviados)) Eventos.Add(new(Mistura.Credito, null));
        if (Subiu(ref depositos, h.Enviados - f.Linha.EmTransito.Count)) Soar(Mistura.Caixa, palco.Celeiro);
        if (Subiu(ref despachos, f.Celeiro.ParaCozinha + f.Celeiro.ParaOficina)) Soar(Mistura.Encomenda, palco.Distribuidor);
    }

    void OuvirGrade(Fazenda f)
    {
        bool energia = f.Energia > 0 || f.Geracao > 0;
        foreach (var m in f.Maquinas)
        {
            var som = m.Tipo switch { Tipo.Bomba => Mistura.Bomba, Tipo.Cozinha => Mistura.Cozinha, Tipo.Oficina => Mistura.Oficina, _ => null };
            if (som == null) continue;
            var p = palco.Celula(m.Celula);
            if (Longe(p, som.Longe)) continue;
            ref var antes = ref Lembrar(Grade + m.Id, out bool recente);
            if (recente && m.Progresso < antes.Progresso && m.Tipo != Tipo.Bomba) Soar(Mistura.Lote, p);
            antes.Progresso = m.Progresso;
            // A bomba da grade é um modelo pequeno.
            if (energia && f.PodeProduzir(m)) Continuar(Grade + m.Id, som, p, m.Tipo == Tipo.Bomba ? .4f : 1);
        }
        // Cada cápsula que parte reinicia o fluxo da ligação.
        bool mesmas = fluxos.Count == f.Ligacoes.Count;
        if (!mesmas) { fluxos.Clear(); fluxos.AddRange(new double[f.Ligacoes.Count]); }
        for (int i = 0; i < f.Ligacoes.Count; i++)
        {
            var l = f.Ligacoes[i];
            if (mesmas && l.Fluxo > fluxos[i] && f.PorId(l.Origem) is { } origem) Soar(Mistura.Tubo, palco.Celula(origem.Celula));
            fluxos[i] = l.Fluxo;
        }
    }

    // --- Indústria ---

    void OuvirIndustria(Fazenda f)
    {
        var bolsa = f.Bolsa;
        double adiante = f.Fracao * bolsa.Ritmo;
        Trabalhar(Fixas + 1, Extrator.Serraria, palco.Serraria, bolsa.Serraria.Progresso, Producao.Ciclo, bolsa.Serraria.Ligada, adiante);
        Trabalhar(Fixas + 2, Extrator.Pedreira, palco.Pedreira, bolsa.Pedreira.Progresso, Producao.Ciclo, bolsa.Pedreira.Ligada, adiante);
        OuvirMaquina(f.Industria.Moinho, palco.Moenda, adiante);
        foreach (var m in f.Industria.Maquinas) OuvirMaquina(m, Em(m.Local), m.Tipo == Extrator.Torre ? f.Fracao * f.Industria.Luz : adiante);
    }

    void OuvirMaquina(MaquinaMina m, Vector3 p, double adiante)
    {
        if (Longe(p, Alcance)) return;
        if (!m.Armazena) Trabalhar(m.Id, m.Tipo, p, m.Progresso, m.Segundos, m.Produzindo, adiante);
        // Dentro do galpão quem entrega é a ponte, que já tem o próprio som.
        if (m.Galpao > 0) return;
        int entrada = 0;
        foreach (var n in m.Entrada.Values) entrada += n;
        ref var antes = ref Lembrar(-1 - m.Id, out bool recente);
        if (recente && !abastecida && entrada > antes.Entrada) Soar(Mistura.Item, p);
        if (recente && m.Armazena && m.Saida > antes.Saida) Soar(Mistura.Graos, p);
        (antes.Entrada, antes.Saida) = (entrada, m.Saida);
    }

    void Trabalhar(int chave, Extrator tipo, Vector3 p, double progresso, int segundos, bool produzindo, double adiante)
    {
        if (Longe(p, Alcance)) return;
        double instante = progresso + (produzindo ? adiante : 0);
        ref var antes = ref Lembrar(chave, out bool recente);
        if (Mistura.Batidas(tipo) is var (golpe, vezes))
        {
            // O golpe cai na metade de cada volta, como na animação. No fim do lote a conta volta a zero.
            int n = (int)(Math.Min(1, instante / segundos) * vezes + .5);
            if (recente && n > antes.Golpes) Soar(golpe, p);
            antes.Golpes = n;
        }
        if (recente && progresso < antes.Progresso) Soar(tipo == Extrator.Torre ? Mistura.Colheita : Mistura.Lote, p);
        antes.Progresso = progresso;
        // A broca dá cinco voltas nos seis segundos do arquivo e dez no lote.
        if (produzindo && Mistura.Trabalho(tipo) is { } som) Continuar(chave, som, p, 1, tipo == Extrator.Perfuratriz ? (float)(instante % 6) : -1);
    }

    static Vector3 NoGalpao(Galpao g, float x, float z, float altura)
    {
        var (dx, dz) = g.Local.Giro switch { 0 => (x, z), 1 => (z, -x), 2 => (-x, -z), _ => (-z, x) };
        return new(g.Local.X + dx, altura, g.Local.Z + dz);
    }

    internal static Vector3 NaParada(Galpao g, int parada, float altura = 1.4f) => Galpao.Lugar(parada) is var (x, z) ? NoGalpao(g, x, z, altura) : default;

    void OuvirGalpoes(Fazenda f)
    {
        foreach (var g in f.Industria.Galpoes)
        {
            if (Longe(Em(g.Local), Alcance)) { pontes.Remove(g.Id); continue; }
            bool recente = pontes.TryGetValue(g.Id, out var antes);
            var agora = (g.Ponte, g.Ponte?.Carga ?? 0);
            pontes[g.Id] = agora;
            ref var balcao = ref Lembrar(g.Id, out bool visto);
            int guardado = g.Total;
            bool chegou = visto && !abastecida && guardado > balcao.Entrada;
            balcao.Entrada = guardado;
            if (recente)
            {
                bool outra = !ReferenceEquals(antes.Viagem, g.Ponte);
                if (g.Ponte is { Carga: > 0 } v && (outra || antes.Carga == 0)) Soar(Mistura.GanchoPega, NaParada(g, v.De));
                if (outra && antes.Viagem is { } feita && antes.Carga > 0) Soar(Mistura.GanchoSolta, NaParada(g, feita.Para));
                // O balcão também cresce quando a ponte entrega nele.
                else if (chegou) Soar(Mistura.Item, NaParada(g, Galpao.Chegada, .8f));
            }
            if (g.Ponte is not { } viagem) continue;
            double t = viagem.Tempo + f.Fracao * f.Bolsa.Ritmo;
            bool ida = t < viagem.Busca;
            var (de, para) = ida ? (viagem.Inicio, viagem.De) : (viagem.De, viagem.Para);
            double percurso = Galpao.Percurso(de, para), andado = ida ? t : t - viagem.Busca;
            // O motor descansa enquanto o gancho desce e sobe.
            if (percurso > 0 && andado < percurso)
                Continuar(g.Id, Mistura.Ponte, Vector3.Lerp(NaParada(g, de, 3.3f), NaParada(g, para, 3.3f), (float)(andado / percurso)));
        }
    }

    void OuvirCampos(Fazenda f)
    {
        foreach (var l in f.Industria.Lavouras)
        {
            float x = l.X + (float)l.Portico, z = Math.Clamp(ouvido.Z, l.Z, l.Z + l.Fundura);
            var p = new Vector3(x, 1.2f, z);
            if (Longe(p, Alcance)) continue;
            ref var antes = ref Lembrar(l.Id, out bool recente);
            if (recente && l.Saida > antes.Saida) Soar(Mistura.Graos, Em(l.Porta, 1));
            antes.Saida = l.Saida;
            if (l.Maduro && !l.Esperando) Continuar(l.Id, Mistura.Portico, p);
        }
    }

    // --- Esteiras e canos ---

    // Uma rede comprida soa no ponto mais perto de quem ouve. A procura percorre a rede toda, então não é feita a cada quadro.
    const float Intervalo = .2f;
    readonly Vector3?[] perto = new Vector3?[3], soando = new Vector3?[3];
    float procura;

    void OuvirRedes(Fazenda f, float dt)
    {
        var mina = f.Industria;
        if ((procura -= dt) <= 0)
        {
            procura = Intervalo;
            perto[0] = Trecho(mina, .5f, Mistura.Esteira.Longe, c => mina.Distancia(mina.Destino(c)) >= 0);
            foreach (var e in mina.Elevadas)
            {
                if (mina.Distancia(e.Para) < 0) continue;
                Vector3 de = Em(e.De, AlturaDaPonte), ate = Em(e.Para, AlturaDaPonte), d = ate - de;
                var q = de + d * Math.Clamp(Vector3.Dot(ouvido - de, d) / d.LengthSquared(), 0, 1);
                if (perto[0] is not { } atual || Vector3.DistanceSquared(q, ouvido) < Vector3.DistanceSquared(atual, ouvido)) perto[0] = q;
            }
            perto[1] = Trecho(f.Esteiras, AlturaDaColeta, Mistura.Esteira.Longe, c => f.Esteiras.Distancia(c.A) >= 0);
            perto[2] = Trecho(f.Tubos, .2f, Mistura.AguaNoCano.Longe, c => f.Tubos.Distancia(c.A) >= 0);
        }
        bool agua = f.Tubos.Corre(f);
        for (int i = 0; i < perto.Length; i++)
        {
            // O ponto desliza pela rede em vez de saltar de um metro para o outro.
            if (perto[i] is not { } alvo) { soando[i] = null; continue; }
            var atual = soando[i] is { } antes && Vector3.Distance(antes, alvo) < 6 ? antes : alvo;
            float falta = Vector3.Distance(atual, alvo), passo = 9 * dt;
            soando[i] = atual = falta <= passo ? alvo : atual + (alvo - atual) * passo / falta;
            if (i < 2) Continuar(Fixas + 10 + i, Mistura.Esteira, atual);
            else if (agua) Continuar(Fixas + 12, Mistura.AguaNoCano, atual);
        }
        if (agua) Continuar(Fixas + 13, Mistura.Bomba, palco.Bomba, 1, (float)((f.Tempo + f.Fracao) % 4));
        OuvirFiltros(f);
    }

    Vector3? Trecho(RedeCampo rede, float altura, float alcance, Func<Cano, bool> anda)
    {
        Vector3? melhor = null;
        float menor = alcance * alcance;
        foreach (var c in rede.Canos)
        {
            var p = new Vector3((c.A.X + c.B.X) / 2f, altura, (c.A.Z + c.B.Z) / 2f);
            float d = Vector3.DistanceSquared(p, ouvido);
            if (d >= menor || !anda(c)) continue;
            menor = d;
            melhor = p;
        }
        return melhor;
    }

    // As esteiras andam um metro por segundo. A palheta vira quando um item entra no trecho filtrado.
    void OuvirFiltros(Fazenda f)
    {
        double agora = Math.Floor(f.Tempo);
        if (agora == segundo) return;
        segundo = agora;
        foreach (var filtro in f.Industria.Filtros)
        {
            var p = Em(filtro.Trecho.A);
            if (Longe(p, Mistura.Separador.Longe)) continue;
            foreach (var v in f.Industria.Volumes)
                if (!v.Alto && v.Posicao != v.Anterior && Cano.Entre(v.Anterior, v.Posicao) == filtro.Trecho) { Soar(Mistura.Separador, p); break; }
        }
    }

    // --- Mochis ---

    // Segundos do lanche em que alguém morde e em que os quatro pulam. Os pulos são os da animação.
    static readonly double[] mordidas = [7.35, 7.9, 8.6, 9.15, 9.8, 10.4], pulos = [Mesa.Chegada + 4, Mesa.Chegada + 4.45];
    // Segundos de um item entre a portinhola e o prato, os mesmos da animação.
    const float Roletes = 2.2f;

    void OuvirMochis(Fazenda f)
    {
        for (int i = 0; i < mesa.Length; i++)
            if (Subiu(ref mesa[i], f.Mesa.Quantidade(Mesa.Cardapio[i]))) Soar(Mistura.Prato, palco.Mesa, Roletes);
        double t = f.Mesa.Tempo(f);
        if (lanche == 0 && t > 0) Soar(Mistura.Sino, palco.Mesa);
        foreach (double m in mordidas) if (Cruzou(lanche, t, m)) Soar(Mistura.Comer, palco.Mesa);
        foreach (double p in pulos) if (Cruzou(lanche, t, p)) Soar(Mistura.MochiPulo, palco.Mesa);
        if (Cruzou(lanche, t, pulos[0])) Soar(Mistura.MochiFeliz, palco.Mesa);
        // A refeição inteira vira inspiração. Um sinal no fim basta.
        if (Cruzou(lanche, t, Mesa.Chegada + Mesa.Refeicao)) Eventos.Add(new(Mistura.Inspiracao, null));
        lanche = t;

        double r = f.Bebedouro.Relogio(f);
        if (Cruzou(sede, r, Bebedouro.Sede - 1.35) || Cruzou(sede, r, Bebedouro.Sede - .4)) Soar(Mistura.Beber, palco.Tigela);
        sede = r;
        if (Subiu(ref goles, f.Bebedouro.Goles) && goles % Bebedouro.Mochis == 0) Eventos.Add(new(Mistura.Inspiracao, null));
    }

    // --- Feira ---

    // Segundos entre o caixote e a cesta, entre a sineta e o cumprimento e entre a última peça e o agradecimento.
    const float AteACesta = .42f, Cumprimento = .55f, Obrigado = .75f;

    void OuvirFeira(Feira feira)
    {
        foreach (var c in feira.Fregueses)
        {
            var p = palco.Balcao(c.Lugar);
            int tem = 0;
            foreach (var i in c.Itens) tem += i.Tem;
            bool visto = fregueses.TryGetValue(c.Numero, out var antes);
            fregueses[c.Numero] = (c.NoBalcao, tem, c.Saida != null);
            if (!visto) continue;
            if (c.NoBalcao && !antes.NoBalcao)
            {
                Soar(Mistura.Sineta, p);
                Soar(Mistura.FreguesOi, p, Cumprimento);
            }
            if (tem > antes.Tem) Soar(Mistura.Cesta, p, AteACesta);
            if (c.Saida != null && !antes.Saiu) Soar(c.Pago > 0 ? Mistura.FreguesFeliz : Mistura.FreguesTriste, p, c.Pago > 0 ? Obrigado : 0);
        }
        // Quem já voltou para a vila não é mais acompanhado.
        if (fregueses.Count > feira.Fregueses.Count)
            foreach (int n in fregueses.Keys) if (!feira.Fregueses.Exists(c => c.Numero == n)) fregueses.Remove(n);
        if (Subiu(ref encomendas, feira.Entregas)) Eventos.Add(new(Mistura.Venda, null));
        int vieram = 0;
        foreach (var tipo in Feira.Bens) vieram += feira.Chegadas(tipo);
        if (Subiu(ref chegadas, vieram)) Soar(Mistura.Roletes, palco.Roletes);
    }

    // --- Jardim ---

    // O encaixe é de meio metro, e só um chafariz cabe em cada ponto. A posição serve de chave.
    void OuvirJardim(Decoracao d)
    {
        foreach (var a in d.Postos)
            if (a.Tipo == Enfeite.Chafariz)
                Continuar(Chafarizes + (int)((a.Local.X + 200) * 2) * 200 + (int)((a.Local.Z + 50) * 2), Mistura.AguaNoCano, Em(a.Local, .8f));
    }
}

// Distribui as vozes contínuas. Quando há mais fontes do que vozes, ficam as mais fortes.
public sealed class Elenco
{
    public sealed class Voz
    {
        public Som? Som { get; internal set; }
        public int Chave { get; internal set; }
        public Vector3 Onde { get; internal set; }
        public float Fase { get; internal set; }
        // Volume de agora e aonde ele vai.
        public float Ganho { get; internal set; }
        public float Alvo { get; internal set; }
        // Verdadeiro só no quadro em que a voz troca de som.
        public bool Estreia { get; internal set; }
    }

    // Quem já toca só perde o lugar para alguém bem mais forte. Sem isso, duas máquinas iguais se revezariam.
    const float Vantagem = 1.5f, Entrada = .15f, Saida = .35f;
    const int Escolhida = -2;
    readonly int juntas;
    readonly List<int> lugar = [];
    readonly List<float> forca = [];

    public Voz[] Vozes { get; }

    // A reserva cobre as vozes que ainda estão sumindo.
    public Elenco(int juntas, int reserva)
    {
        this.juntas = juntas;
        Vozes = new Voz[juntas + reserva];
        for (int i = 0; i < Vozes.Length; i++) Vozes[i] = new();
    }

    int Procurar(Som? som, int chave)
    {
        for (int i = 0; i < Vozes.Length; i++) if (Vozes[i].Som == som && (som == null || Vozes[i].Chave == chave)) return i;
        return -1;
    }

    public void Escalar(List<Continuo> fontes, float dt)
    {
        foreach (var v in Vozes) { v.Alvo = 0; v.Estreia = false; }
        lugar.Clear();
        forca.Clear();
        foreach (var f in fontes)
        {
            int k = Procurar(f.Som, f.Chave);
            lugar.Add(k);
            forca.Add(f.Ganho * MathF.Pow(10, f.Som.Db / 20) * (k >= 0 ? Vantagem : 1));
        }
        for (int n = 0; n < juntas; n++)
        {
            int melhor = -1;
            for (int i = 0; i < fontes.Count; i++)
                if (lugar[i] != Escolhida && (melhor < 0 || forca[i] > forca[melhor])) melhor = i;
            if (melhor < 0) break;
            var f = fontes[melhor];
            int k = lugar[melhor] >= 0 ? lugar[melhor] : Procurar(null, 0);
            lugar[melhor] = Escolhida;
            if (k < 0) continue;
            var v = Vozes[k];
            if (v.Som == null) (v.Som, v.Chave, v.Fase, v.Ganho, v.Estreia) = (f.Som, f.Chave, f.Fase, 0, true);
            (v.Onde, v.Alvo) = (f.Onde, f.Ganho);
        }
        foreach (var v in Vozes)
        {
            float passo = dt / (v.Alvo > v.Ganho ? Entrada : Saida);
            v.Ganho = Math.Abs(v.Alvo - v.Ganho) <= passo ? v.Alvo : v.Ganho + MathF.CopySign(passo, v.Alvo - v.Ganho);
            if (v.Ganho <= 0 && v.Alvo <= 0) v.Som = null;
        }
    }
}
