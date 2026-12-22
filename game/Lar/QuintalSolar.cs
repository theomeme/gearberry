using Godot;
using System.Collections.Generic;
using static Gearberry.Oficina;
using static Gearberry.Fazenda;

namespace Gearberry;

public sealed class QuintalSolar
{
    const float Passo = 2.05f, Pixels = 76, Inclinacao = 67;
    const string Menta = "l70f581", Azul = "l51d9ff", Coral = "lff684b";
    static readonly Vector3 Centro = new(0, .05f, -19.5f);
    static Vector3 Pos(int i) => Centro + new Vector3(i % Colunas - 4.5f, 0, i / Colunas - 3) * Passo;

    public static bool NaGrade(float x, float z) =>
        Mathf.Abs(x - Centro.X) <= 10.6f && Mathf.Abs(z - Centro.Z) <= 7.5f;

    public static bool Livre(Fazenda fazenda, Vector2 jogador)
    {
        foreach (var maquina in fazenda.Maquinas)
        {
            var p = Pos(maquina.Celula);
            if (Mathf.Abs(jogador.X - p.X) < .94f && Mathf.Abs(jogador.Y - p.Z - .08f) < .91f) return false;
        }
        return true;
    }

    sealed record Modelo(Node3D Base, Node3D Movimento, MeshInstance3D Indicador, Node3D Melhoria, Node3D SegundaMelhoria, Node3D Alvo);
    sealed record Tubo(Node3D Base, Vector3 Inicio, Vector3 Fim, Vector3 Curva, Node3D Carga, Node3D Prioridade)
    {
        public Vector3 Ponto(float t) => Inicio.Lerp(Fim, t) + Curva * (4 * t * (1 - t));
    }

    readonly Dictionary<int, (Maquina Maquina, Modelo Modelo)> modelos = new();
    readonly Dictionary<Ligacao, Tubo> tubos = new();
    readonly Dictionary<Tipo, Node3D> fantasmas = new();
    readonly Oficina f;
    readonly Node3D campo, gramado, pomar, alimentador, grade, cursor, proibido, selecao, partida;
    readonly DirectionalLight3D sol, solExterno;
    readonly Godot.Environment ambiente;
    readonly CpuParticles3D chuva;
    readonly Color dia;
    readonly Vector3 angulo;
    Node3D? fantasma;
    public Camera3D Vista { get; } = new() { Name = "GradeSolar", Projection = Camera3D.ProjectionType.Orthogonal };

    public QuintalSolar(Casa casa, Node3D sala, Oficina oficina, Passeio exterior)
    {
        f = oficina;
        solExterno = exterior.GetNode<DirectionalLight3D>("Sol");
        Vista.Environment = exterior.OlharExterior.Environment;
        sol = casa.GetNode<DirectionalLight3D>("Sol");
        dia = sol.LightColor;
        angulo = sol.RotationDegrees;
        ambiente = casa.GetNode<WorldEnvironment>("Ceu").Environment;
        gramado = casa.GetNode<Node3D>("Pomar/Gramado");
        pomar = casa.GetNode<Node3D>("Pomar/MacieirasDaFazenda");
        alimentador = sala.GetNode<Node3D>("Alimentador");
        campo = Grupo(casa, "QuintalSolar");
        campo.AddChild(Vista);
        var eixo = Vector3.Back.Rotated(Vector3.Right, -Mathf.DegToRad(Inclinacao));
        var alvo = Centro + Vector3.Forward * (22 * Passo / (Pixels * eixo.Y));
        Vista.LookAtFromPosition(alvo + eixo * 19, alvo);
        var viewport = Vista.GetViewport();
        void Enquadrar() => Vista.Size = viewport.GetVisibleRect().Size.Y * Passo / Pixels;
        viewport.SizeChanged += Enquadrar;
        Vista.TreeExiting += () => viewport.SizeChanged -= Enquadrar;
        Enquadrar();

        grade = Grupo(campo, "Grade");
        Terreno();
        cursor = Moldura(grade, "Cursor", "lfff4c8", .84f);
        proibido = Moldura(grade, "Ocupado", Coral, .84f);
        selecao = Moldura(grade, "Selecao", "lffb637");
        partida = Moldura(grade, "Origem", Azul);
        chuva = new CpuParticles3D
        {
            Name = "Chuva",
            Position = Centro + Vector3.Up * 6,
            Amount = 1750,
            Lifetime = .87f,
            Emitting = false,
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Box,
            EmissionBoxExtents = new(15, 1.2f, 10.4f),
            Direction = new Vector3(.15f, -1, 0),
            Spread = 4,
            Gravity = new(0, -5, 0),
            InitialVelocityMin = 8,
            InitialVelocityMax = 11,
            Mesh = new BoxMesh { Size = new(.017f, .24f, .017f), Material = f.Material("b6ddf3") }
        };
        campo.AddChild(chuva);
        Mostrar(false);
    }

    void Terreno()
    {
        f.Caixa(campo, Centro + Vector3.Down * .08f, new(20.86f, .1f, 14.71f), "3d5b37");
        for (int i = 0; i < Colunas * Linhas; i++)
        {
            string cor = (i + i / Colunas) % 2 == 0 ? "75985f" : "698b58";
            f.Caixa(campo, Pos(i) + Vector3.Down * .026f, new(1.99f, .052f, 1.99f), cor);
        }
        for (int i = 0; i <= Colunas; i++)
            for (int j = 0; j <= Linhas; j++)
            {
                var p = Centro + new Vector3(i - 5, 0, j - 3.5f) * Passo;
                if (i == 0 || i == Colunas || j == 0 || j == Linhas)
                    f.Cilindro(campo, p, .235f, .2f, Latao);
                else
                    f.Caixa(grade, p, new(.115f, .025f, .115f), "d9d99f").RotationDegrees = new(0, 45, 0);
            }
        foreach (int s in new[] { -1, 1 })
        {
            f.Caixa(campo, Centro + Vector3.Right * s * 10.32f, new(.18f, .13f, 14.66f), Pinho);
            f.Caixa(campo, Centro + Vector3.Back * s * 7.24f, new(20.8f, .13f, .18f), Pinho);
            for (int i = 0; i < 25; i += 2)
            {
                var p = Centro + new Vector3(s * f.Sortear(10.8f, 11.9f), -.09f, i * .61f - 7.2f);
                f.Elipsoide(campo, p, new(.87f, .69f, .94f), i % 3 == 0 ? "7b923b" : "557143");
                f.Elipsoide(campo, p + Vector3.Up * .32f, new(.21f, .13f, .21f), i % 2 == 0 ? "fac166" : Creme);
            }
        }
    }

    Node3D Moldura(Node3D pai, string nome, string cor, float r = .93f)
    {
        var g = Grupo(pai, nome);
        foreach (int s in new[] { -1, 1 })
        {
            f.Caixa(g, new(s * r, .05f, 0), new(.078f, .05f, r * 2), cor);
            f.Caixa(g, new(0, .05f, s * r), new(r * 2, .05f, .078f), cor);
        }
        return g;
    }

    public int Celula(Vector2 mouse)
    {
        Vector3 o = Vista.ProjectRayOrigin(mouse), d = Vista.ProjectRayNormal(mouse);
        var deslocamento = o + d * ((Centro.Y - o.Y) / d.Y) - Centro;
        int x = Mathf.FloorToInt(deslocamento.X / Passo + Colunas * .5f);
        int z = Mathf.FloorToInt(deslocamento.Z / Passo + Linhas * .5f);
        return x >= 0 && x < Colunas && z >= 0 && z < Linhas ? z * Colunas + x : -1;
    }

    public void Mostrar(bool ativa)
    {
        campo.Visible = pomar.Visible = ativa;
        gramado.Visible = !ativa;
        alimentador.Visible = true;
        sol.RotationDegrees = ativa ? new(-56, 156, 0) : angulo;
        Clima(false);
    }

    void Clima(bool molhado)
    {
        chuva.Emitting = chuva.Visible = molhado;
        solExterno.LightEnergy = molhado ? .79f : 1.12f;
        solExterno.LightColor = molhado ? new Color("adcaef") : new Color("ffdaaa");
        Vista.Environment.FogDensity = molhado ? .018f : .007f;
        Vista.Environment.BackgroundColor = molhado ? new Color("98aaba") : new Color("89cfea");
        sol.LightColor = molhado ? new Color("adcaef") : dia;
        sol.LightEnergy = molhado ? .86f : 1.28f;
        ambiente.FogDensity = molhado ? .008f : .0013f;
        ambiente.FogLightColor = molhado ? new Color("859fb2") : new Color("e2e6ec");
    }

    Modelo Construir(Tipo tipo, Node3D pai)
    {
        var p = Grupo(pai, tipo.ToString());
        f.Caixa(p, new(0, .073f, .08f), new(1.58f, .14f, 1.49f), Musgo);
        f.Caixa(p, new(0, .146f, .08f), new(1.55f, .04f, 1.46f), Pinho);
        var movel = Grupo(p, "Movimento", new(0, 0, .13f));
        var corpo = Grupo(p, "Corpo", new(0, 0, .13f));
        switch (tipo)
        {
            case Tipo.Painel:
                f.Cilindro(corpo, new(0, .55f, 0), .23f, .86f, Creme);
                for (int s = -1; s <= 1; s += 2)
                {
                    var asa = Grupo(movel, "Folha", new(s * .422f, 1, 0));
                    asa.RotationDegrees = new(16, s * 8, s * 15);
                    f.Caixa(asa, default, new(.83f, .09f, 1.14f), Latao);
                    f.Caixa(asa, new(0, .052f, 0), new(.76f, .04f, 1.06f), "214875");
                    f.Caixa(asa, new(0, .08f, 0), new(.026f, .02f, 1.06f), "a6d2e3");
                    for (int i = -1; i <= 1; i++)
                        f.Caixa(asa, new(0, .081f, .27f * i), new(.76f, .02f, .025f), "a6d2e3");
                    f.Haste(movel, new(0, .48f, 0), new(s * .48f, 1, 0), .084f, Cobre);
                }
                break;
            case Tipo.Bateria:
                for (int s = -1; s <= 1; s += 2)
                {
                    float x = .34f * s;
                    f.Cilindro(corpo, new(x, .65f, 0), .57f, .94f, "246858");
                    for (int j = 0; j < 4; j++)
                        f.Cilindro(corpo, new(x, .28f + .25f * j, 0), .66f, .093f, Latao);
                    f.Cilindro(corpo, new(x, 1.13f, 0), .58f, .14f, Creme);
                    f.Cilindro(movel, new(x, 1.23f, 0), .27f, .12f, s > 0 ? Cobre : Ferro);
                }
                break;
            case Tipo.Bomba:
                f.Cilindro(corpo, new(0, .46f, 0), 1.24f, .62f, "v297b94");
                f.Anel(corpo, new(0, .77f, 0), .58f, .12f, Latao);
                f.Cilindro(corpo, new(0, .76f, 0), 1.04f, .03f, "299cc2");
                f.Cilindro(movel, new(0, .89f, 0), .24f, .23f, Cobre);
                for (int i = 0; i < 4; i++)
                {
                    var pa = Grupo(movel, "Rotor", new(0, .88f, 0), 90 * i);
                    f.Caixa(pa, new(.25f, 0, 0), new(.45f, .14f, .14f), Creme).RotationDegrees = new(25, 0, 0);
                }
                break;
            case Tipo.Estufa:
                f.Caixa(corpo, new(0, .36f, 0), new(1.4f, .42f, 1.14f), "835236");
                f.Caixa(corpo, new(0, .58f, 0), new(1.28f, .04f, 1), "463321");
                for (int i = 0; i < 6; i++)
                {
                    var broto = Grupo(movel, "Broto", new((i % 3 - 1) * .4f, .7f, i < 3 ? -.23f : .2f), 35 * i);
                    for (int s = -1; s <= 1; s += 2)
                        f.Elipsoide(broto, new(s * .11f, .09f, 0), new(.39f, .21f, .23f),
                            s > 0 ? "a7d83e" : "43ae57").RotationDegrees = new(0, 0, s * 45);
                }
                for (int s = -1; s <= 1; s += 2)
                {
                    f.Caixa(corpo, new(.7f * s, .86f, 0), new(.06f, .7f, 1.18f), Creme);
                    f.Caixa(corpo, new(.36f * s, 1.29f, 0), new(.79f, .035f, 1.17f), "vidro00")
                        .RotationDegrees = new(0, 0, -s * 18);
                }
                f.Caixa(corpo, new(0, 1.42f, 0), new(.073f, .078f, 1.22f), Musgo);
                break;
            case Tipo.Cozinha:
                f.Cilindro(corpo, new(0, .4f, 0), 1.15f, .51f, "vba4931");
                f.Elipsoide(corpo, new(0, .76f, 0), new(1.24f, .64f, 1.24f), Cobre);
                f.Anel(corpo, new(0, .91f, 0), .56f, .126f, Creme);
                f.Cilindro(corpo, new(0, .97f, 0), 1.04f, .045f, "e46d2e");
                for (int s = -1; s <= 1; s += 2)
                    f.Caixa(corpo, new(.68f * s, .87f, 0), new(.29f, .11f, .36f), Ferro);
                f.Haste(movel, new(0, .94f, 0), new(.45f, 1.32f, 0), .116f, Madeira);
                f.Elipsoide(movel, new(-.24f, .98f, .06f), new(.33f, .2f, .33f), "ffca64");
                f.Elipsoide(movel, new(0, .98f, -.26f), new(.27f, .18f, .27f), "be3431");
                break;
            case Tipo.Oficina:
                f.Caixa(corpo, new(0, .53f, 0), new(1.36f, .76f, 1.18f), "v715071");
                f.Cilindro(movel, new(0, 1, 0), .85f, .16f, Latao);
                for (int i = 0; i < 4; i++)
                    f.Caixa(movel, new(0, 1, 0), new(.16f, .15f, 1.12f), Latao).RotationDegrees = new(0, i * 45, 0);
                f.Elipsoide(movel, new(0, 1.21f, 0), new(.48f, .48f, .48f), "tc269a2");
                f.Anel(movel, new(0, 1.21f, 0), .23f, .046f, Creme).RotationDegrees = new(0, 0, 60);
                break;
            case Tipo.Abrigo:
                f.Caixa(corpo, new(0, .54f, 0), new(1.31f, .79f, 1), Creme);
                f.Caixa(corpo, new(0, .47f, .504f), new(.55f, .62f, .026f), Nogueira);
                for (int s = -1; s <= 1; s += 2)
                    f.Caixa(corpo, new(s * .39f, 1.06f, 0), new(.93f, .12f, 1.21f), "vbd5035")
                        .RotationDegrees = new(0, 0, -s * 26);
                f.Caixa(corpo, new(0, 1.27f, 0), new(.16f, .13f, 1.26f), Cobre);
                f.Elipsoide(movel, new(0, 1.37f, .14f), new(.48f, .16f, .36f), Creme);
                for (int i = -1; i <= 1; i++)
                    f.Elipsoide(movel, new(.26f * i, 1.37f, -.23f + i * i * .1f), Vector3.One * .204f, Creme);
                break;
        }
        var melhoria = f.Caixa(p, new(.65f, .2f, .68f), new(.19f, .08f, .19f), Luz);
        melhoria.RotationDegrees = new(0, 45, 0);
        melhoria.Hide();
        var segunda = f.Caixa(p, new(-.65f, .2f, .68f), new(.19f, .08f, .19f), Luz);
        segunda.RotationDegrees = new(0, 45, 0);
        segunda.Hide();
        var indicador = f.Caixa(p, new(0, .205f, .73f), new(.88f, .094f, .126f), Ferro);
        var alvo = Moldura(p, "Entrada", Menta);
        alvo.Hide();
        return new(p, movel, indicador, melhoria, segunda, alvo);
    }

    Tubo Canal(Ligacao l, Vector3 a, Vector3 b)
    {
        var g = Grupo(campo, $"Tubo{l.Origem}_{l.Destino}");
        string cor = l.Recurso switch
        {
            Recurso.Agua => "2199cf",
            Recurso.Broto => "78b637",
            Recurso.Racao => "ed703b",
            _ => "bd79cc"
        };
        var eixo = (b - a).Normalized();
        var lado = eixo.Cross(Vector3.Up);
        float vao = a.DistanceTo(b);
        var curva = Vector3.Up * (.23f + Mathf.Min(1.32f, vao * .29f)) + lado * (.08f * vao);
        var carga = Grupo(g, "Carga");
        var prioridade = Grupo(g, "Prioridade");
        var tubo = new Tubo(g, a, b, curva, carga, prioridade);
        int n = Mathf.Clamp(Mathf.CeilToInt(vao * 1.5f), 4, 18);
        for (int i = 0; i < n; i++)
        {
            var p = tubo.Ponto((float)i / n);
            var q = tubo.Ponto((float)(i + 1) / n);
            f.Haste(g, p, q + (q - p).Normalized() * .02f, .198f, cor);
        }
        var meio = tubo.Ponto(.5f);
        f.Haste(g, meio - eixo * .12f, meio + eixo * .12f, .28f, Ferro);
        f.Haste(prioridade, meio - eixo * .16f, meio + eixo * .16f, .32f, Luz);
        var ponta = meio + Vector3.Up * .2f + eixo * .15f;
        for (int s = -1; s <= 1; s += 2)
            f.Haste(g, ponta, ponta - eixo * .29f + lado * s * .19f, .093f, "fff4da");
        f.Elipsoide(carga, default, Vector3.One * .43f, "l" + cor);
        f.Elipsoide(carga, new(-.07f, .16f, .06f), Vector3.One * .149f, Luz);
        return tubo;
    }

    void Fluxo(Fazenda fazenda)
    {
        foreach (var (l, tubo) in tubos)
        {
            if (fazenda.Ligacoes.Contains(l)) continue;
            tubo.Base.QueueFree();
            tubos.Remove(l);
        }
        foreach (var l in fazenda.Ligacoes)
        {
            var p = modelos[l.Origem].Modelo.Base.Position;
            var q = modelos[l.Destino].Modelo.Base.Position;
            var encaixe = (q - p).Normalized() * .51f;
            var a = p + encaixe + Vector3.Up * .52f;
            var b = q - encaixe + Vector3.Up * .52f;
            if (!tubos.TryGetValue(l, out var tubo) || tubo.Inicio != a || tubo.Fim != b)
            {
                tubo?.Base.QueueFree();
                tubos[l] = tubo = Canal(l, a, b);
            }
            tubo.Prioridade.Visible = l.Prioritaria;
            tubo.Carga.Visible = l.Fluxo > 0;
            if (tubo.Carga.Visible)
                tubo.Carga.Position = tubo.Ponto(1 - (float)(l.Fluxo - fazenda.Fracao)) + Vector3.Up * .15f;
        }
    }

    void Animar(Fazenda fazenda, Maquina m, Modelo modelo)
    {
        float t = (float)(fazenda.Tempo + fazenda.Fracao);
        float fase = (float)m.Progresso;
        var movimento = modelo.Movimento;
        bool produzindo = true;
        switch (m.Tipo)
        {
            case Tipo.Abrigo:
                movimento.Position = new(0, .033f * Mathf.Sin(t * 2.8f), .13f);
                break;
            case Tipo.Painel:
                produzindo = !fazenda.Chuva;
                movimento.Rotation = new(0, 0, produzindo && m.Ativa ? .09f * Mathf.Sin(t * .35f) : 0);
                break;
            case Tipo.Bateria:
                fase = m.Ativa ? (float)(fazenda.Energia / fazenda.Capacidade) : 0;
                produzindo = fase > 0;
                movimento.Position = new(0, .14f * fase, .13f);
                break;
            default:
                produzindo = PodeProduzir(m) && (fazenda.Energia > 0 || fazenda.Geracao > 0);
                if (m.Tipo == Tipo.Estufa) movimento.Scale = new(1, .91f + .21f * fase, 1);
                else movimento.Rotation = new(0, -Mathf.Tau * fase * 2, 0);
                break;
        }
        modelo.Indicador.MaterialOverride = f.Material(!m.Ativa ? Coral : produzindo ? Menta : Luz);
        modelo.Indicador.Scale = new(m.Tipo is Tipo.Painel or Tipo.Abrigo || !m.Ativa ? .86f : .24f + .62f * fase, .094f, .126f);
        modelo.Melhoria.Visible = m.Nivel > 1;
        modelo.SegundaMelhoria.Visible = m.Nivel > 2;
    }

    public void Atualizar(Fazenda fazenda, bool grade, int hover, int selecionado, int origem, Tipo? previa)
    {
        this.grade.Visible = grade;
        alimentador.Visible = !grade;
        if (chuva.Emitting != fazenda.Chuva) Clima(fazenda.Chuva);
        foreach (var (id, atual) in modelos)
        {
            if (fazenda.Maquinas.Contains(atual.Maquina)) continue;
            atual.Modelo.Base.QueueFree();
            modelos.Remove(id);
        }
        selecao.Visible = partida.Visible = false;
        bool ocupado = false;
        foreach (var m in fazenda.Maquinas)
        {
            if (!modelos.TryGetValue(m.Id, out var atual))
                modelos[m.Id] = atual = (m, Construir(m.Tipo, campo));
            var modelo = atual.Modelo;
            var pos = Pos(m.Celula);
            modelo.Base.Position = pos;
            Animar(fazenda, m, modelo);
            modelo.Alvo.Visible = grade && origem >= 0 && fazenda.Compativel(origem, m.Id);
            if (m.Celula == hover) ocupado = true;
            if (m.Id != selecionado && m.Id != origem) continue;
            var marca = m.Id == origem ? partida : selecao;
            marca.Position = pos;
            marca.Show();
        }
        Fluxo(fazenda);

        if (fantasma != null) fantasma.Hide();
        cursor.Visible = proibido.Visible = false;
        if (!grade || hover < 0) return;
        var realce = ocupado && previa != null ? proibido : cursor;
        realce.Position = Pos(hover);
        realce.Show();
        if (ocupado || previa is not Tipo tipo) return;
        if (!fantasmas.TryGetValue(tipo, out fantasma))
        {
            fantasma = Construir(tipo, this.grade).Base;
            fantasma.Scale = Vector3.One * .88f;
            fantasmas[tipo] = fantasma;
        }
        fantasma.Position = realce.Position + Vector3.Up * .14f;
        fantasma.Show();
    }
}
