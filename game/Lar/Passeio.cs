using Godot;
using System.Collections.Generic;
using static Godot.Mathf;
namespace Gearberry;

public partial class Passeio : Jardim
{
    readonly System.Random sorte = new(1010);
    // As reservas só impedem construções. O jogador passa entre as plantas e sobre o lugar da bomba.
    readonly List<Rect2> blocos = new(), reservas = new();
    readonly List<(Vector2 centro, float raio)> circulos = new();
    readonly Dictionary<string, PackedScene> modelos = new();
    Barraca? barraca;
    Node3D pas = null!;
    Paisagem paisagem = null!;
    Clima clima = null!;
    float giro, inclinacao, sensibilidade = 1;
    Vector2 pos;
    protected override Vector3 LugarPreto => new(4.97f, 0, .55f);
    protected override Vector3 Estufa => Integrado ? HortaSolar.Estufa : base.Estufa;
    protected override bool JardimOriginal => !Integrado;

    public bool PainelAberto { get; set; }
    public bool Agachado { get; set; }
    public Vector3 Local => camera.Position - Ambientes.Origem;
    public bool Dentro => Integrado && PlantaBaixa.Dentro(Local.X, Local.Z);

    public void Visitar(Vector2 local, float angulo, float vertical)
    {
        pos = Desprender(local + new Vector2(PlantaBaixa.X, PlantaBaixa.Z)) ?? pos;
        giro = DegToRad(angulo);
        inclinacao = Clamp(DegToRad(vertical), -1.38f, 1.38f);
        Chegar();
    }

    public bool Integrado { get; init; }
    public Camera3D OlharExterior => camera;
    public Fazenda? RedeAtiva { get; set; }
    public VistaAerea? Aerea { get; set; }
    public Caminhada Capturar() => new(pos.X, Min(pos.Y, Caminhada.Cerca), giro, inclinacao, Dentro,
        Max(0, pos.Y - Caminhada.Cerca), NoLago == Banho.Mergulho ? (float)nado.Descida : 0);

    public void Restaurar(Caminhada? estado)
    {
        if (estado == null || Desprender(new(estado.X, estado.Z + estado.Alem)) is not {} livre) { Ir(5); return; }
        pos = livre;
        giro = estado.Giro;
        inclinacao = estado.Inclinacao;
        Chegar(estado.Fundo);
    }

    public void Caminhar(float ajuste)
    {
        sensibilidade = ajuste;
        if (!Livre(pos)) Ir(5);
        camera.MakeCurrent();
        Input.MouseMode = Input.MouseModeEnum.Captured;
    }

    // Um móvel ou uma máquina pode ter ocupado o lugar desde a gravação.
    Vector2? Desprender(Vector2 p) =>
        PlantaBaixa.MaisPerto(p.X, p.Y, (x, z) => Livre(new(x, z))) is {} livre ? new(livre.X, livre.Z) : null;

    float R(float a, float b) => Lerp(a, b, sorte.NextSingle());

    public override void _Ready()
    {
        base._Ready();
        if (!Integrado) GetWindow().Title = $"Gearberry  ·  Passeio na fazenda  ·  {PainelMenu.Versao}";
        camera.Name = "Olhar";
        camera.Far = 820;
        camera.Fov = 67;
        camera.Near = .035f;
        camera.Environment.AmbientLightEnergy = .43f;
        paisagem = new(this, circulos);
        clima = new(this, camera.Environment, GetNode<DirectionalLight3D>("Sol"), paisagem.Nuvens);
        var cfg = new ConfigFile();
        if (cfg.Load("user://preferencias.cfg") == Error.Ok && cfg.GetValue("jogo", "mouse", 100).VariantType == Variant.Type.Int)
            sensibilidade = Clamp(cfg.GetValue("jogo", "mouse").AsInt32(), 25, 200) / 100f;
        ajuda.Text = "  WASD  Andar     Shift  Correr     Mouse  Olhar     C  Abaixar     1–4  Vistas     Tab  Ocultar     Esc  Menu";
        ajuda.AddThemeFontSizeOverride("font_size", 18);
        ajuda.Visible = !Integrado;
        if (!Integrado) Input.MouseMode = Input.MouseModeEnum.Captured;
        Ir(Integrado ? 5 : 1);
    }

    protected override void Trilha() { } // Pintada na malha do terreno.
    protected override void Terreno() => AddChild(Campo.Chao());

    Node3D Modelo(string arquivo, float x, float z, float escala, float giro = 0)
    {
        if (!modelos.TryGetValue(arquivo, out var cena))
            modelos[arquivo] = cena = GD.Load<PackedScene>($"res://Modelos/{arquivo}.glb");
        var item = cena.Instantiate<Node3D>();
        AddChild(item);
        item.Position = new(x, Campo.Altura(x, z), z);
        item.Scale = Vector3.One * escala;
        item.RotateY(giro);
        return item;
    }

    void Bloco(float x, float z, float l, float p) => blocos.Add(new Rect2(x - l / 2, z - p / 2, l, p).Grow(.24f));

    protected override void Bosque()
    {
        var moinho = Modelo("building_windmill_red", -13, -5, 6, .25f);
        pas = (Node3D)moinho.FindChild("*fan*", true, false);
        Modelo("Barn", Integrado ? 16 : 13, -6, 1, -.13f);
        Modelo("building_well_red", HortaSolar.Poco.X, HortaSolar.Poco.Z, 3);
        for (int i = 0; i < 3; i++)
            for (int j = 0; j < 4; j++)
                Modelo("Crops", -9.9f + i * 1.92f, (Integrado ? -1.1f : .1f) + j * 1.56f, 1.05f);
        // Estes sorteios eram das nuvens da V0.10. Mantê-los conserva o lugar das árvores e das
        // rochas, cuja numeração está nas partidas salvas.
        for (int i = 0; i < 32; i++) sorte.NextSingle();
        // Limites no plano XZ, com folga para o corpo do jogador.
        if (!Integrado) Bloco(3.5f, -5, 4.6f, 8.8f);
        if (!Integrado) Bloco(Estufa.X, Estufa.Z, 4, 4.2f);
        else
        {
            foreach (int lado in new[] { -1, 1 })
                Bloco(Estufa.X + lado * 1.29f, Estufa.Z, 1.38f, 4.1f);
            Bloco(Estufa.X, Estufa.Z - 2, 4, .14f);
            Bloco(Terminal.Local.X, Terminal.Local.Y, 1.72f, .66f);
            reservas.Add(LugarDaBomba);
            reservas.Add(new Rect2(HortaSolar.Tanque.X - .79f, HortaSolar.Tanque.Z - .79f, 1.58f, 1.58f));
            circulos.Add((new(SalaDosPets.Maquina.X, SalaDosPets.Maquina.Z), .87f));
        }

        if (Integrado)
        {
            foreach (int lado in new[] { -1, 1 }) Bloco(lado * 1.47f, .45f, .32f, .32f);
            // Floreiras sob as duas janelas da fachada.
            Bloco(-3.45f, -.2f, 2.54f, .4f);
            Bloco(5.35f, -.2f, 2.38f, .4f);
        }
        circulos.Add((new(-13, -5), 2.42f));
        // Caixotes, saco, barril e carroça que acompanham o modelo do moinho.
        foreach (var (x, z, r) in new[] { (-10.42f, -6.42f, .82f), (-10.3f, -5.2f, .56f), (-10.62f, -3.85f, .42f), (-15.7f, -4.5f, .62f), (-15, -3, .84f) })
            circulos.Add((new(x, z), r));
        Bloco(-3.22f, 2.55f, 3.2f, 3.6f);
        if (Integrado) reservas.Add(new Rect2(-10.8f, -1.8f, 5.6f, 6.1f).Grow(.24f));
        else Bloco(-8, 2.45f, 5.6f, 6.1f);
        // A cerca, com o portão do caminho e, na fazenda, o da esteira da mesa.
        Bloco(-5.25f, 5.9f, 7.68f, .18f);
        if (!Integrado) Bloco(5.25f, 5.9f, 7.68f, .18f);
        else
        {
            Bloco(1.95f, 5.9f, 1.08f, .18f);
            Bloco(6.3f, 5.9f, 5.58f, .18f);
        }
        circulos.Add((new(6.6f, 3), 1.24f));
        if (!Integrado)
            foreach (Vector2 pet in new Vector2[] { new(.3f, 4.1f), new(-.68f, 3.6f), new(1.26f, 3.5f), new(LugarPreto.X, LugarPreto.Z), new(-1.3f, .45f) })
                circulos.Add((pet, .54f));
        if (Integrado)
        {
            Bloco(LocalBancada.X,LocalBancada.Y,2.14f,1);
            MontarClareira();
            MontarExtratores();
            barraca = new(this, carpintaria, molde);
            Bloco(-4.25f, 22, 2.4f, 4.9f);
            // A mesa de roletes, a folha aberta da porteira e os sacos ao lado da barraca.
            // Os roletes começam depois da célula da porta, para a esteira do jogador caber nela.
            Bloco(-1, 18.5f, .5f, 1.9f);
            Bloco(-3, 19.45f, 4.5f, .5f);
            Bloco(2.45f, 19.6f, .1f, 2.3f);
            Bloco(-4.75f, 24.85f, 1.6f, .8f);
            // Caixotes vazios nas costas da barraca e o vaso na ponta do balcão.
            Bloco(-6.05f, 21.15f, .56f, 1.3f);
            circulos.Add((new(-2.8f, 24.78f), .44f));
            MontarLoja();
        }
        Lago();
        Floresta();
        Prado();
    }

    // Na fazenda, o lago é o de Lagoa.cs. O passeio antigo fica com o disco opaco. Os sorteios são os mesmos nos dois,
    // porque o número de cada pedra da margem está nas partidas salvas.
    void Lago()
    {
        List<(Vector2, float, bool)> folhas = new();
        if (!Integrado)
        {
            var agua = f.Cilindro(this, new(13, -.24f, 11), 12, .04f, "39a9b7");
            agua.Name = "Lago";
            agua.Scale *= new Vector3(1, 1, .75f);
        }
        for (int i = 0; i < 20; i++)
        {
            float a = R(0, Tau), r = R(.61f, .87f), largura = R(.32f, .66f);
            float x = 13 + 6 * r * Cos(a), z = 11 + 4.5f * r * Sin(a);
            if (Integrado) { folhas.Add((new(x, z), largura, i % 2 != 0)); continue; }
            f.Cilindro(this, new(x, -.197f, z), largura, .04f, "689e48");
            if (i % 2 == 0) continue;
            for (int j = 0; j < 6; j++)
            {
                float b = Tau * j / 6;
                f.Bola(this, new(x + .067f * Cos(b), -.115f, z + .067f * Sin(b)), new(.12f, .15f, .12f), "ffb4bc");
            }
            f.Bola(this, new(x, -.073f, z), Vector3.One * .13f, "ffd05c");
        }
        for (int i = 0; i < 40; i++)
        {
            float a = R(0, Tau), r = R(.1f, .83f), largura = R(.25f, 1.1f);
            if (!Integrado) f.Bola(this, new(13 + 6 * r * Cos(a), -.213f, 11 + 4.5f * r * Sin(a)), new(largura, .012f, .075f), "a3e6db");
            if (i % 3 == 0) continue;
            // A trilha da casa chega à água entre as pedras e a placa. As que cairiam ali vão para o lado.
            const float boca = 3.2f;
            if (Integrado && a is > boca and < 3.6f) a = boca - (a - boca) / 2;
            float x = 13 + 6.3f * Cos(a), z = 11 + 4.8f * Sin(a);
            if (z < 8.9f) continue;
            var pedra = Modelo("rock_large", x, z, R(.6f, 1.7f), a);
            foreach (MeshInstance3D mesh in pedra.FindChildren("*", "MeshInstance3D", true, false))
            {
                mesh.SetSurfaceOverrideMaterial(0, f.Cor("847669"));
                mesh.SetSurfaceOverrideMaterial(1, f.Cor("a9a396"));
            }
            Registrar(100+i,pedra,Insumo.Pedra);
            circulos.Add((new(x, z), .65f));
            for (int j = 0; j < 4; j++)
            {
                float jx = x + R(-.35f, .35f), jz = z + R(-.35f, .35f), alto = R(.6f, 1.35f);
                // Com a água transparente, o pé do junco precisa chegar ao fundo.
                float ponta = .17f + alto / 2, pe = Integrado ? Min(.17f - alto / 2, Campo.Altura(jx, jz) - .05f) : .17f - alto / 2;
                f.Cilindro(this, new(jx, (ponta + pe) / 2, jz), .065f, ponta - pe, "659344").RotateZ(R(-.3f, .3f));
            }
        }
        if (!Integrado) return;
        lagoa = new(this, carpintaria, molde, GetNode<DirectionalLight3D>("Sol").Transform.Basis.Z, folhas);
        foreach (var estaca in Lagoa.Estacas) circulos.Add((estaca, .3f));
    }

    void Floresta()
    {
        int numero=200;
        void Arvore(float x, float z)
        {
            if (Integrado && x < -18.7f) x -= 154;
            if (z < -15 && Abs(x) < 14) z -= 14;
            bool pinho = sorte.Next(3) == 0;
            var arvore = Modelo(pinho ? "tree_pine" : "tree_oak", x, z, R(3.2f, 6), R(0, Tau));
            foreach (MeshInstance3D m in arvore.FindChildren("*", "MeshInstance3D", true, false))
            {
                m.SetSurfaceOverrideMaterial(0, f.Cor(pinho ? "276557" : sorte.Next(2) == 0 ? "589744" : "81ad45"));
                m.SetSurfaceOverrideMaterial(1, f.Cor("81452d"));
            }
            // A mina, o pátio da feira e a estrada ocupam o lugar de algumas árvores. O número continua
            // reservado para não trocar a identidade das fontes nas partidas salvas.
            if (Integrado && (NoPatio(x,z) || Praca.Clareira(x,z))) { numero++; arvore.QueueFree(); return; }
            Registrar(numero++,arvore,Insumo.Madeira);
            // O tronco cresce com a árvore. Nas menores, a copa já começa na altura dos olhos.
            float escala = arvore.Scale.X;
            circulos.Add((new(x, z), escala < (pinho ? 3.35f : 3.45f) ? .95f : Max(.63f, .24f + .098f * escala)));
        }
        for (int i = 0; i < 42; i++)
        {
            sorte.NextSingle(); // Altura da antiga colina.
            for (int j = 0; j < 4; j++)
            {
                float x = R(-26, 26), z = R(17, 27) * (j % 2 == 0 ? 1 : -1);
                if (j < 2) Arvore(x, z);
                else Arvore(Sign(z) * (Abs(z) + 3), x * .68f);
            }
        }
        if (!Integrado) { Arvore(-.5f, -4); Arvore(6.6f, -4); }
        Arvore(Integrado ? 8.2f : 6.1f, 5); Arvore(Integrado ? -8 : -6, 13);
        Arvore(-10, 12); Arvore(Integrado ? -20 : -16, 3); Arvore(3, 17); Arvore(Integrado ? -9 : -7, -8);
    }

    // Quem anda pelo chão da casa. O jogador contorna os Mochis, e um Mochi que chega perto não o prende.
    public Vector2[] Companhia { get; } = new Vector2[Bebedouro.Mochis];
    public float[] Alturas { get; } = new float[Bebedouro.Mochis];

    bool Encosta(Vector2 p)
    {
        bool Perto(Vector2 mochi)
        {
            float d = p.DistanceSquaredTo(mochi);
            return d < .62f * .62f && d < pos.DistanceSquaredTo(mochi);
        }
        return System.Array.Exists(Companhia, Perto) || barraca != null && System.Array.Exists(barraca.Pessoas, Perto);
    }

    static readonly Rect2 LugarDaBomba = new Rect2(HortaSolar.Motor.X - .5f, HortaSolar.Motor.Z - .45f, 1, .9f).Merge(
        new Rect2(HortaSolar.Motor.X - 1.55f, HortaSolar.Motor.Z - .45f, 1, .9f)).Grow(.24f);

    bool Livre(Vector2 p) => LivreFixo(p) && LivrePonte(p) && (RedeAtiva is not {} f ||
        !f.Industria.Maquinas.Exists(m=>Esbarra(m,p)) && f.Industria.Galpoes.TrueForAll(g=>LivreGalpao(g,p)) &&
        f.Industria.Lavouras.TrueForAll(l=>LivreCampo(l,p)) && !f.Decoracao.Postos.Exists(a=>a.Esbarra(p.X,p.Y,.24f)));

    bool Reservado(Vector2 p) => reservas.Exists(r => r.HasPoint(p));
    bool Ocupado(Rect2 area) => blocos.Exists(b => area.Intersects(b)) || reservas.Exists(r => area.Intersects(r));

    bool LivreFixo(Vector2 p) => LivreCenario(p) &&
        (RedeAtiva is not {} f || SetorCultivo.Livre(p, f.Linha) && QuintalSolar.Livre(f, p));

    // O que há perto de cada faixa de 4 m, para uma consulta não percorrer a fazenda inteira.
    readonly Dictionary<int, (Rect2[] Blocos, (Vector2 centro, float raio)[] Circulos)> faixas = new();
    int separados;

    (Rect2[] Blocos, (Vector2 centro, float raio)[] Circulos) Perto(float x)
    {
        if (separados != blocos.Count + circulos.Count)
        {
            faixas.Clear();
            separados = blocos.Count + circulos.Count;
        }
        int i = FloorToInt(x / 4);
        if (!faixas.TryGetValue(i, out var faixa))
        {
            float de = i * 4, ate = de + 4;
            faixas[i] = faixa = ([..blocos.FindAll(b => b.Position.X <= ate && b.End.X >= de)],
                [..circulos.FindAll(c => c.centro.X - c.raio <= ate && c.centro.X + c.raio >= de)]);
        }
        return faixa;
    }

    // Casa, celeiro, água, árvores e equipamentos. As estufas e as máquinas da grade ficam de fora.
    bool LivreCenario(Vector2 p)
    {
        if (Integrado && PlantaBaixa.Ocupa(p.X - PlantaBaixa.X, p.Y - PlantaBaixa.Z))
            return PlantaBaixa.Livre(p.X - PlantaBaixa.X, p.Y - PlantaBaixa.Z);
        var local = (p - new Vector2(16,-6)).Rotated(-.13f);
        if (Integrado && local.Y is >= 4 and <= 5.2f && Abs(local.X) is >= .93f and <= 3.7f) return false;
        if (new Rect2(-3.8f, -4.25f, 7.6f, 8.5f).HasPoint((p - new Vector2(Integrado ? 16 : 13, -6)).Rotated(-.13f))) return false;
        if (p.X > 22 || p.X < (Integrado ? Gearberry.Terreno.LimiteOeste : -22) || p.Y > 18 && !(Integrado && Praca.Livre(p)) || p.Y < -29 || !Integrado && Campo.Lago(p.X, p.Y) < 1.05f) return false;
        var etapa = RedeAtiva?.Horta.Etapa ?? MontagemRural.Bomba;
        if (etapa == MontagemRural.Completa && Abs(p.X-11.42f)<.9f && Abs(p.Y+11.1f)<.91f) return false;
        if (etapa >= MontagemRural.Painel && LugarDaBomba.HasPoint(p)) return false;
        if (etapa >= MontagemRural.Aspersores && p.DistanceSquaredTo(new(HortaSolar.Tanque.X, HortaSolar.Tanque.Z)) < .79f * .79f) return false;
        var (perto, redondos) = Perto(p.X);
        foreach (var b in perto) if (b.HasPoint(p)) return false;
        foreach (var (c, r) in redondos) if (c.DistanceSquaredTo(p) < r * r) return false;
        return true;
    }

    public void Ir(int vista)
    {
        (pos, giro, inclinacao) = vista switch
        {
            19 => (new Vector2(-.1f,23.1f),-Pi/2,-.16f),
            18 => (new Vector2(.3f,20.8f),1.9f,-.1f),
            17 => VisitaMoinho(),
            16 => VisitaMina(),
            15 => (new Vector2(-4.5f,12.5f),Pi,-.075f),
            14 => (new Vector2(-4.5f,12.25f),0f,RedeAtiva?.Bolsa.Construida==true ? -.26f : -.49f),
            11 => VisitaEstufa(),
            12 => (new Vector2(7,8.3f), .67f, .23f),
            13 => (new Vector2(8.7f,-9.95f), -1.17f, .21f),
            10 => (Terminal.Local + new Vector2(0, 2.85f), 0f, -.08f),
            9 => (new Vector2(3.38f, 5.30f), -.88f, -.17f),
            0 => (new Vector2(Estufa.X, Estufa.Z + 4.48f), 0f, -.055f),
            2 => (new Vector2(-9, 8.4f), .35f, .09f),
            3 when Integrado => (new Vector2(14.84f, 2.92f), -.13f, .012f),
            3 => (new Vector2(10, 5), -.28f, .02f),
            5 => (new Vector2(Integrado ? -2.42f : -2.9f, Integrado ? -11.96f : -10.6f), -.31f, -.17f),
            4 => (new Vector2(4, 13.8f), -1.2f, -.16f),
            _ => (new Vector2(0, 11.6f), 0f, Integrado ? .055f : -.045f)
        };
        // Um enfeite pode estar onde o atalho termina. As obras não ocupam esses lugares.
        pos = Desprender(pos) ?? pos;
        Chegar();
        if (RedeAtiva != null) AtualizarColeta(RedeAtiva,false);
    }

    // Uma partida aberta já começa com o céu certo, sem a passagem do sol para a chuva.
    public void ReiniciarClima() => clima.Reiniciar();

    void Olhar()
    {
        // A altura dos olhos independe do cômodo e da proximidade da porta. Só a água muda essa conta.
        float olhos = Integrado ? (float)nado.Olhos(Terra) + Balanco : Terra + (Abaixa ? .78f : 1.62f);
        camera.Position = new(pos.X, olhos + AlturaPonte(pos), pos.Y);
        camera.Rotation = new(inclinacao, giro, 0);
        bool comodo = Dentro && Local.Z > -4;
        camera.SetCullMaskValue(10, !comodo);
    }

    public override void _ExitTree()
    {
        if (Integrado) correiasMina.Liberar();
        LiberarCampos();
        LiberarEnfeites();
        molde.Liberar();
        luzDaTorre.Dispose();
        cone.Dispose();
        carpintaria.Liberar();
        base._ExitTree();
    }

    public override void _Process(double delta)
    {
        base._Process(delta);

        float volta = (float)delta * .56f * ritmoDasPas;
        pas.RotateZ(volta);
        giroDasPas += volta;
        paisagem.Girar((float)delta);
        bool chove = RedeAtiva?.Chuva == true;
        if (Aerea is { Ativa: true } alto) clima.Atualizar(chove, (float)delta, new(alto.Alvo.X, 0, alto.Alvo.Y), alto.Distancia);
        else clima.Atualizar(chove, (float)delta, camera.Position, 0, NoLago == Banho.Mergulho);
        Molhar((float)delta);
        Aparar();
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!camera.Current || PainelAberto) return;
        if (Input.MouseMode != Input.MouseModeEnum.Captured && DisplayServer.GetName() != "headless") return;
        int Tecla(Key k) => Input.IsPhysicalKeyPressed(k) ? 1 : 0;
        giro += (Tecla(Key.Left) - Tecla(Key.Right)) * (float)delta * DegToRad(100);
        inclinacao = Clamp(inclinacao + (Tecla(Key.Up) - Tecla(Key.Down)) * (float)delta * 1.5f, -1.38f, 1.38f);
        var direcao = new Vector2(Tecla(Key.D) - Tecla(Key.A), Tecla(Key.S) - Tecla(Key.W)).Normalized().Rotated(-giro);
        var passo = direcao * (float)delta * (Input.IsKeyPressed(Key.Shift) ? 6 : 3.25f) * Folego;
        var aoLado = pos + new Vector2(passo.X, 0);
        if (Livre(aoLado) && !Encosta(aoLado)) pos = aoLado;
        var adiante = pos + new Vector2(0, passo.Y);
        if (Livre(adiante) && !Encosta(adiante)) pos = adiante;
        Boiar(delta);
        Olhar();
    }

    public override void _UnhandledInput(InputEvent evento)
    {
        if (!camera.Current || PainelAberto) return;
        if (evento is InputEventMouseButton { Pressed: true }) Input.MouseMode = Input.MouseModeEnum.Captured;
        if (evento is InputEventMouseMotion m && Input.MouseMode == Input.MouseModeEnum.Captured)
        {
            giro -= m.Relative.X * .0023f * sensibilidade;
            inclinacao = Clamp(inclinacao - m.Relative.Y * .0023f * sensibilidade, -1.38f, 1.38f);
            Olhar();
        }
        if (Integrado) return;
        if (evento is not InputEventKey { Pressed: true, Echo: false } e) return;
        switch (e.Keycode)
        {
            case Key.Key1: case Key.Key2: case Key.Key3: case Key.Key4: Ir((int)e.Keycode - (int)Key.Key0); break;
            case Key.Tab: ajuda.Visible = !ajuda.Visible; break;
            case Key.Escape:
                Input.MouseMode = Input.MouseModeEnum.Visible;
                GetTree().ChangeSceneToFile("res://Lar/Jogo.tscn");
                break;
        }
    }
}
