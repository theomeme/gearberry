using Godot;
using static Gearberry.Oficina;
namespace Gearberry;

public sealed class SalaDosPets
{
    readonly Pet branco, amarelo, cinza, azul, preto;
    readonly Pet[] todos;
    readonly Pose[] poses = new Pose[Bebedouro.Mochis];
    readonly Node3D sala;
    readonly Node3D bolinha, comida;
    readonly AguaDaCasa agua;
    public MesaDosMochis Mesa { get; }
    readonly Node3D espiral = new() { Name = "Espiral" };
    readonly Node3D[] frutas = new Node3D[4];
    readonly SomDaFazenda sons;
    readonly MeshInstance3D lampada;
    readonly Material ligada, apagada;
    public readonly Rotina Ciclo = new();
    float tempo, jogada = 4;
    int lado = 1, brinquedos;
    bool lanchando;
    // Quanto o Mochi branco pode se afastar e se há água no fim da refeição dele.
    float passeio = Folga, sede;
    const float Folga = 3;
    const float X = -3.11f, Z = .24f;
    static readonly Vector3 Tigela = new(X, 0, Z + .81f);

    // Caminhos até a água, na ordem do rodízio: Amarelo, Azul, Preto, Branco e Cinza.
    static readonly Passada Agua = new(-2.84f, .003f, 1.7f), Rampa = new(2.72f, .9f, -1.87f);
    static readonly Passada[] DaRampa = [new(1.2f, .1f, -1.87f), new(.7f, .01f, -1.7f), new(-.45f, .003f, .3f),
        new(-1.25f, .003f, 1.5f), new(-2.15f, .003f, 1.8f), Agua];
    static readonly Trajeto[] idas =
    [
        new(Tigela, new(1.05f, .037f, .8f), new(-.2f, .02f, 1.3f), new(-1.3f, .01f, 1.62f), new(-2.15f, .003f, 1.8f), Agua),
        new(Tigela, new(-3.33f, .58f, -2.39f), new(-2.4f, .01f, -1.85f, .28f), new(-1.95f, .003f, -.7f), new(-1.93f, .003f, 1), new(-2.2f, .003f, 1.68f), Agua),
        new(Tigela, [new(3.08f, 1.077f, -2.38f), Rampa, .. DaRampa]),
        new(Tigela, new(-1.25f, .04f, .24f), new(-1.95f, .01f, .85f), new(X + .505f, .003f, Z + .81f)),
        new(Tigela, [new(3.14f, 1.085f, -.46f), new(2.98f, 1.085f, -1), new(2.93f, 1.3f, -1.42f, .1f), Rampa with { Salto = .08f }, .. DaRampa])
    ];
    const float Alto = 2.35f;
    // Sequência de cotovelos do tubo no referencial da tigela, em metros. O trecho longo passa
    // rente ao beiral, acima dos olhos de quem está na varanda.
    static readonly Vector3[] Rota ={
        new(-2.84f,1.5f,14.16f), new(-2.84f,Alto,14.16f), new(-3.99f,Alto,14.16f), new(-3.99f,Alto,2.87f),
        new(0,Alto,2.87f), new(0,Alto,0), new(0,.43f,0)
    };
    // Lugar do processador no mundo.
    public static readonly Vector3 Maquina = Ambientes.Origem + new Vector3(8.6f - Z - Rota[0].Z, 0, X + Rota[0].X);
    public static readonly Vector3 LugarDaAgua = Ambientes.Origem + new Vector3(8.6f - Tigela.Z, .62f, Tigela.X);
    static readonly float Comprimento = Distancia();
    static float Distancia()
    {
        float total = 0;
        for (int i = 1; i < Rota.Length; i++) total += Rota[i - 1].DistanceTo(Rota[i]);
        return total;
    }
    static Vector3 NaRota(float distancia)
    {
        for (int i = 1; i < Rota.Length; i++)
        {
            float trecho = Rota[i - 1].DistanceTo(Rota[i]);
            if (distancia <= trecho) return Rota[i - 1].Lerp(Rota[i], distancia / trecho);
            distancia -= trecho;
        }
        return Rota[^1];
    }
    // Borda do telhado da varanda, onde o tubo fica pendurado.
    static readonly Vector2 Beiral = new(-3.78f, 2.62f);
    void Processador(Oficina f, Node3D g)
    {
        for (int i = 1; i < Rota.Length; i++)
        {
            var a = Rota[i - 1]; var b = Rota[i];
            var eixo = (b - a).Normalized();
            if (i == Rota.Length - 1) b.Y = .66f;
            f.Haste(g, a, b, .234f, "vidro00");
            f.Elipsoide(g, a, Vector3.One * .32f, Latao);
            for (float j = 1.24f; j < a.DistanceTo(b) - .21f; j += 1.24f)
            {
                var ponto = a + eixo * j;
                f.Haste(g, ponto - eixo * .057f, ponto + eixo * .057f, .291f, Latao);
                if (i == 3 && ponto.Z < 12.9f) f.Haste(g, ponto, new(Beiral.X, Beiral.Y, ponto.Z), .05f, Latao);
            }
        }
        // Passagem pela parede dos fundos.
        foreach (int lado in new[] { -1, 1 })
            f.Haste(g, new(-.89f + lado * .09f, Alto, 2.87f), new(-.89f + lado * .15f, Alto, 2.87f), .42f, Latao);
        var m = Grupo(g, "Processador", Rota[0] with { Y = 0 }, 90);
        f.Cilindro(m, new(0, .34f, 0), 1.17f, 1.05f, Musgo);
        f.Cilindro(m, new(0, 1.37f, 0), 1.12f, 1.14f, "vidro00");
        m.AddChild(espiral);
        f.Cilindro(m, new(0, 1.35f, 0), .154f, 1.15f, Cobre);
        for (int i = 0; i < 16; i++)
        {
            float a = i * .9f;
            f.Elipsoide(espiral, new(.34f * Mathf.Sin(a), .82f + i * .07f, .34f * Mathf.Cos(a)), new(.29f, .15f, .29f), i % 4 == 0 ? Latao : Cobre);
        }
        f.Elipsoide(m, new(0, 1.99f, 0), new(1.31f, .45f, 1.31f), Verde);
        f.Cilindro(m, new(0, 2.19f, 0), .42f, .16f, Latao);
        f.Elipsoide(m, new(0, .62f, .59f), new(.24f, .24f, .14f), Luz);
        foreach (float y in new[] { .09f, .78f, 1.94f }) f.Cilindro(m, new(0, y, 0), 1.27f, .11f, Latao);
    }
    public SalaDosPets(Oficina f, Node3D sala, SomDaFazenda sons)
    {
        this.sons = sons;
        this.sala = sala;
        var mochis = GD.Load<PackedScene>("res://Modelos/Mochis.glb").Instantiate<Node3D>();
        mochis.Name = "Mochis";
        sala.AddChild(mochis);
        branco = new Pet(mochis, "Branco");
        amarelo = new Pet(mochis, "Amarelo");
        cinza = new Pet(mochis, "Cinza");
        azul = new Pet(mochis, "Azul");
        preto = new Pet(mochis, "Preto");
        todos = [amarelo, azul, preto, branco, cinza];
        bolinha = Grupo(sala, "Novelo");
        f.Elipsoide(bolinha, default, new(.32f, .32f, .32f), "t9e3d34");
        for (int i = 0; i < 4; i++) f.Anel(bolinha, default, .155f, .015f, "tc45440").RotationDegrees = new(i * 21, i * 74, 0);
        var baseTigela = Grupo(sala, "Alimentador", new(X, 0, Z));
        f.Caixa(baseTigela, new(-.24f, .085f, .4f), new(1.05f, .17f, 1.71f), Verde);
        f.Caixa(baseTigela, new(-.24f, .18f, .4f), new(1.08f, .067f, 1.75f), Pinho);
        f.Caixa(baseTigela, new(-.53f, .71f, .4f), new(.27f, 1.12f, 1.72f), Musgo);
        f.Cilindro(baseTigela, new(-.51f, 1.33f, .41f), .25f, .14f, Latao);
        ligada = f.Material(Luz); apagada = f.Material(Ferro);
        lampada = f.Elipsoide(baseTigela, new(-.51f, 1.43f, .41f), new(.19f, .19f, .19f), Luz);
        comida = Grupo(baseTigela, "Porção");
        for (int i = 0; i < 9; i++)
            f.Elipsoide(comida, new(.166f * Mathf.Sin(i * 2.4f), .39f + .042f * (i % 3), .167f * Mathf.Cos(i * 2.4f)), new(.138f, .127f, .132f), i % 2 == 0 ? "d44625" : "ffb442");
        for (int i = 0; i < 2; i++)
        {
            float z = .81f * i;
            string metal = i == 0 ? Latao : "b88a8ac";
            f.Cilindro(baseTigela, new(0, .29f, z), .564f, .155f, metal);
            f.Cilindro(baseTigela, new(0, .37f, z), .514f, .012f, "382822");
            f.Anel(baseTigela, new(0, .373f, z), .27f, .046f, metal);
        }
        Processador(f, baseTigela);
        f.Cilindro(baseTigela, new(0, .683f, 0), .287f, .12f, Latao);
        agua = new(f, baseTigela);
        Mesa = new(f, sala);
        for (int i = 0; i < coracoes.Length; i++)
            sala.AddChild(coracoes[i] = new Sprite3D { Name = "Coracao" + i, Texture = Icones.Figura("coracao"), PixelSize = .0026f, Visible = false,
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        for (int i = 0; i < frutas.Length; i++)
            frutas[i] = f.Elipsoide(baseTigela, default, new(.15f, .15f, .15f), i % 2 == 0 ? "e43923" : "ffac28");
        f.Vaso(sala, new(-3.42f, 0, 2.32f), 1.01f, Creme);
        Atualizar(0);
    }
    public EstadoDosPets Capturar() => new(Ciclo.Capturar(), tempo, jogada, lado, espiral.Rotation.Y, brinquedos);

    public void Restaurar(EstadoDosPets estado)
    {
        Ciclo.Restaurar(estado.Ciclo);
        tempo = estado.Tempo;
        jogada = estado.Jogada;
        lado = estado.Lado;
        brinquedos = estado.Brinquedos;
        espiral.Rotation = new(0, estado.Espiral, 0);
        Atualizar(0);
    }

    // Lugares dos Mochis no plano do mundo e altura da cabeça de cada um.
    public void Localizar(Vector2[] companhia, float[] alturas)
    {
        for (int i = 0; i < companhia.Length; i++)
        {
            companhia[i] = todos[i].Chao;
            alturas[i] = Ambientes.Origem.Y + poses[i].Lugar.Y + .62f;
        }
    }

    // Carinho: o Mochi olha para quem chamou, dá dois pulinhos e solta corações.
    const float Afago = 1.6f;
    readonly Sprite3D[] coracoes = new Sprite3D[3];
    int querido;
    float afago = Afago, rumo;

    public void Acariciar(int quem, Vector3 olhos)
    {
        if (afago < .5f * Afago) return;
        querido = quem;
        afago = 0;
        var d = sala.ToLocal(olhos) - poses[quem].Lugar;
        rumo = Mathf.Atan2(d.X, d.Z);
        var aqui = OndeEsta(quem);
        sons.Tocar(Mistura.MochiFeliz, aqui);
        foreach (float pulo in Pulinhos) sons.Tocar(Mistura.MochiPulo, aqui, pulo * Afago);
    }

    // Onde os pés tocam o chão depois de cada pulinho, em frações do afago.
    static readonly float[] Pulinhos = [.31f, .62f];
    Vector3 OndeEsta(int quem) => sala.ToGlobal(poses[quem].Lugar + Vector3.Up * .5f);

    // Usa o tempo real. A reação acontece mesmo com a fazenda em pausa.
    public void Reagir(float dt)
    {
        Conversar(dt);
        afago = Mathf.Min(afago + dt, Afago);
        for (int i = 0; i < coracoes.Length; i++)
        {
            float u = (afago - i * .22f) / (Afago - .5f);
            coracoes[i].Visible = afago < Afago && u is > 0 and < 1;
            if (!coracoes[i].Visible) continue;
            coracoes[i].Position = poses[querido].Lugar + new Vector3((i - 1) * .19f + .05f * Mathf.Sin(u * 7 + i), .98f + .62f * u, .1f);
            coracoes[i].Scale = Vector3.One * Mathf.SmoothStep(0, 1, Mathf.Min(1, u * 5));
            coracoes[i].Modulate = new Color(1, 1, 1, Mathf.Min(1, (1 - u) * 2.5f));
        }
    }

    Pose Afagar(int quem, Pose pose)
    {
        poses[quem] = pose;
        if (quem != querido || afago >= Afago) return pose;
        // Quem está a caminho da água pula sem parar de andar.
        float u = afago / Afago, atento = Curva(u, 0, .14f) * (1 - Curva(u, .8f, 1)) * (1 - Mathf.Min(1, pose.Andar));
        float pulo = u < .62f ? .15f * Mathf.Abs(Mathf.Sin(u / .31f * Mathf.Pi)) : 0;
        return pose with
        {
            Lugar = pose.Lugar + Vector3.Up * pulo,
            Giro = Mathf.RadToDeg(Mathf.LerpAngle(Mathf.DegToRad(pose.Giro), rumo, atento)),
            Inclinacao = Mathf.Lerp(pose.Inclinacao, -9, atento),
            Repouso = pose.Repouso * (1 - atento)
        };
    }

    public string Fazendo(int quem, bool semAgua)
    {
        var p = poses[quem];
        if (quem == 3 && Ciclo.Comida && p.Lugar.DistanceTo(new(X + .505f, 0, Z)) < .2f) return "Comendo a ração";
        if (p.Lugar.DistanceTo(Agua.Lugar) < .1f || quem == 3 && p.Lugar.DistanceTo(new(X + .505f, 0, Z + .81f)) < .1f) return "Bebendo água";
        if (p.Andar > .1f) return quem == 0 && jogada < 2.4f ? "Atrás da bolinha" : quem == 3 && Ciclo.Ligado ? "Hora da ração" :
            lanchando && quem != 3 ? "Hora do lanche" : "Passeando até a água";
        if (lanchando && quem != 3) return "Lanchando à mesa";
        return semAgua ? "Com sede" : p.Repouso > .5f ? "Dormindo" : "Descansando";
    }

    // Verdadeiro com o jogador no quarto dos Mochis.
    public bool Perto { private get; set; }
    bool estava;
    float saudacao, chamado = 20, sopro = 3;
    readonly System.Random acaso = new(5);

    int? Acordado()
    {
        int primeiro = acaso.Next(poses.Length);
        for (int i = 0; i < poses.Length; i++)
            if ((primeiro + i) % poses.Length is var quem && poses[quem].Repouso < .5f) return quem;
        return null;
    }

    // Quem entra é recebido por um Mochi acordado. Depois, algum deles chama de vez em quando.
    void Conversar(float dt)
    {
        saudacao -= dt;
        if (Perto && !estava && saudacao <= 0 && Acordado() is { } primeiro)
        {
            saudacao = 20;
            sons.Tocar(Mistura.MochiOi, OndeEsta(primeiro), .25f);
        }
        estava = Perto;
        if ((sopro -= dt) <= 0)
        {
            sopro = 4.6f;
            if (System.Array.FindIndex(poses, static p => p.Repouso > .5f) is >= 0 and var quem) sons.Tocar(Mistura.MochiDorme, OndeEsta(quem));
        }
        if ((chamado -= dt) > 0) return;
        chamado = 25 + 35 * acaso.NextSingle();
        if (Perto && !lanchando && Acordado() is { } alguem) sons.Tocar(Mistura.MochiChama, OndeEsta(alguem));
    }

    // Segundos em que a bolinha toca o chão. Cada quique é mais fraco que o anterior.
    static readonly float[] quiques = [.69f, 1.07f, 1.28f];

    public void Jogar()
    {
        if (jogada < 2.5f || lanchando) return;
        jogada = 0; lado = -lado;
        var aqui = sala.ToGlobal(bolinha.Position);
        sons.Tocar(Mistura.Novelo, aqui);
        foreach (float quique in quiques) sons.Tocar(Mistura.NoveloFraco, aqui, quique, true);
    }

    // Segundos depois da entrega em que o Mochi branco morde a ração e, com a tigela cheia, bebe.
    static readonly float[] mordidas = [1.6f, 2.15f, 2.7f], goles = [4.35f, 5.05f, 5.75f];
    void Mastigar(float antes, float agora)
    {
        bool Passou(float marca) => antes < marca && agora >= marca;
        foreach (float m in mordidas) if (Passou(m)) sons.Tocar(Mistura.Comer, sala.ToGlobal(new(X, .4f, Z)));
        foreach (float g in goles) if (Passou(g)) sons.Tocar(sede > .5f ? Mistura.Beber : Mistura.Comer, sala.ToGlobal(Tigela + Vector3.Up * .4f));
    }
    static float Curva(float t, float a, float b) => Mathf.SmoothStep(0, 1, Mathf.Clamp((t - a) / (b - a), 0, 1));
    void Receber(float dt, Fazenda fazenda)
    {
        agua.Atualizar(dt, fazenda);
        if (agua.Chegou) sons.Tocar(Mistura.Gota, LugarDaAgua);
        if (fazenda.Brinquedos > brinquedos && jogada >= 2.5f && !lanchando)
        {
            brinquedos = fazenda.Brinquedos;
            Jogar();
        }
        if (!Ciclo.Ligado && fazenda.Refeicoes > Ciclo.Refeicoes)
            Ciclo.Restaurar(new(true, fazenda.Refeicoes, 0));
        if (!Ciclo.Ligado) return;
        double t = Ciclo.Tempo + dt;
        bool servindo = t < Rotina.Duracao;
        Ciclo.Restaurar(new(servindo, Ciclo.Refeicoes, servindo ? t : 0));
    }

    public void Atualizar(float dt, Fazenda? fazenda = null)
    {
        tempo += dt; jogada += dt;
        lanchando = fazenda?.Mesa.Servindo == true;
        bool tinha = Ciclo.Comida;
        float antes = (float)(Ciclo.Tempo - Rotina.Entrega);
        if (fazenda == null) Ciclo.Avancar(dt);
        else Receber(dt, fazenda);
        // As poses usam segundos em relação à chegada da porção.
        float t = (float)(Ciclo.Tempo - Rotina.Entrega);
        if (dt > 0)
        {
            if (!tinha && Ciclo.Comida) sons.Tocar(Mistura.Racao, sala.ToGlobal(new(X, .5f, Z)));
            Mastigar(antes, t);
        }
        if (Ciclo.Ligado) espiral.RotateY(-dt * 2.4f);
        if (fazenda == null) agua.Demonstrar(Ciclo.Agua, t >= 0 && t < .48f);
        lampada.MaterialOverride = Ciclo.Ligado ? ligada : apagada;
        comida.Visible = Ciclo.Comida;
        for (int i = 0; i < frutas.Length; i++)
        {
            const float intervalo = .48f;
            float d = (float)(Ciclo.Tempo / Rotina.Entrega) * (Comprimento + intervalo * (frutas.Length - 1)) - i * intervalo;
            frutas[i].Visible = (fazenda == null || Ciclo.Ligado) && d >= 0 && d < Comprimento;
            frutas[i].Position = NaRota(Mathf.Max(0, d));
        }
        // A refeição do branco tem preferência. Se ela chega durante a ida à água, ele volta antes.
        passeio = Mathf.MoveToward(passeio, Ciclo.Ligado && Ciclo.Tempo > 5 ? 0 : Folga, dt * 2.4f);
        sede = Mathf.MoveToward(sede, fazenda == null || fazenda.Bebedouro.Agua > 0 ? 1 : 0, dt * 1.2f);
        float ir = Curva(t, 0, 1.3f) - Curva(t, 6.22f, 7.88f);
        float beber = sede * (Curva(t, 3, 4) - Curva(t, 6.18f, 7.89f));
        float comer = Curva(t, 1.29f, 1.72f) - Curva(t, 2.83f, 3.18f)
                    + Curva(t, 4, 4.43f) - Curva(t, 5.84f, 6.22f);
        float passo = Mathf.Sin(ir * Mathf.Pi) + Mathf.Sin(beber * Mathf.Pi);
        var livre = Visitar(3, new(new(-1.25f, .04f, .24f), -13 + 9 * Mathf.Sin(tempo * 1.5f), -7), fazenda, passeio);
        var lugar = new Vector3(Mathf.Lerp(livre.Lugar.X, X + .505f, ir), Mathf.Lerp(livre.Lugar.Y, .003f, Curva(ir, .27f, .5f)),
            Mathf.Lerp(livre.Lugar.Z, Z, ir) + .81f * beber);
        branco.Animar(tempo, Afagar(3, new(lugar, Mathf.RadToDeg(Mathf.LerpAngle(Mathf.DegToRad(livre.Giro), -Mathf.Pi / 2, ir)),
            Mathf.Lerp(livre.Inclinacao, 0, ir) + comer * (21 + 4 * Mathf.Sin(tempo * 11)), Mathf.Min(Mathf.Max(passo, livre.Andar), 1))));
        cinza.Animar(tempo, Afagar(4, Visitar(4, new(new(3.14f, 1.085f, -.46f), -91, 8, Repouso: 1), fazenda)));
        preto.Animar(tempo + 2, Afagar(2, Visitar(2, new(new(3.08f, 1.077f, -2.38f), -66 + 7 * Mathf.Sin(tempo * .71f), 4), fazenda)));
        azul.Animar(tempo + 4, Afagar(1, Visitar(1, new(new(-3.33f, .58f, -2.39f), 33 + 9 * Mathf.Sin(tempo * .82f), -3), fazenda)));
        amarelo.Animar(tempo, Afagar(0, Visitar(0, Brincar(fazenda != null && jogada >= 5), fazenda)));
    }

    // Quem bebe a seguir já pode estar a caminho e quem acabou de beber ainda volta para casa.
    Pose Visitar(int quem, Pose casa, Fazenda? fazenda, float limite = float.PositiveInfinity)
    {
        if (fazenda?.Bebedouro is not {} b) return casa;
        if (MesaDosMochis.Lanchar(quem, casa, fazenda, tempo) is {} lanche) return lanche;
        double relogio = b.Relogio(fazenda);
        if (quem == b.Vez) relogio -= Bebedouro.Sede;
        else if (b.Goles == 0 || quem != (b.Vez + Bebedouro.Mochis - 1) % Bebedouro.Mochis) return casa;
        return idas[quem].Em((float)relogio, casa, tempo, limite);
    }

    Pose Brincar(bool dormir)
    {
        float bola = Mathf.Clamp(jogada / 1.43f, 0, 1);
        float correr = Curva(jogada, .25f, 2.34f);
        // Cada quique começa com 55% da velocidade vertical anterior.
        float voo = jogada, duracao = .69f;
        for (int i = 0; i < 3 && voo > duracao; i++)
        {
            voo -= duracao;
            duracao *= .55f;
        }
        float salto = Mathf.Max(0, 4.905f * voo * (duracao - voo));
        bolinha.Position = new(1.05f + lado * (bola * 2 - 1) * .74f, .2f + salto, 1.49f - .12f * Mathf.Sin(bola * Mathf.Pi));
        bolinha.Rotation = new(0, 0, -lado * (bola * 2 - 1) * 6.5f);
        float avancar = Mathf.Sin(correr * Mathf.Pi);
        float giro = Mathf.Lerp(-34, lado * 64, avancar);
        return new(new(1.05f + lado * (correr * 2 - 1) * .74f, .037f, .8f - .42f * avancar),
            giro, (1 - avancar) * (6 + 8 * Mathf.Sin(tempo * 2)), avancar, dormir ? 1 : 0);
    }
}
