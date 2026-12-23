using Godot;
using System.Collections.Generic;
using static Godot.Mathf;
namespace Gearberry;

public partial class Passeio : Jardim
{
    readonly System.Random sorte = new(1010);
    readonly List<Rect2> blocos = new();
    readonly List<(Vector2 centro, float raio)> circulos = new();
    readonly Dictionary<string, PackedScene> modelos = new();
    Node3D pas = null!;
    float giro, inclinacao, sensibilidade = 1;
    Vector2 pos;
    protected override Vector3 LugarPreto => new(4.97f, 0, .55f);
    protected override Vector3 Estufa => Integrado ? HortaSolar.Estufa : base.Estufa;
    protected override bool JardimOriginal => !Integrado;

    public bool PainelAberto { get; set; }
    public int Modulo => SetorCultivo.Proximo(pos,RedeAtiva?.Linha.Modulos.Count ?? 0);
    public bool NoDistribuidor => RedeAtiva?.Horta.Etapa == MontagemRural.Completa && pos.DistanceTo(new(11.42f,-11.1f)) < 3.65f;
    public bool NaTorre => Integrado && pos.DistanceTo(Terminal.Local) < 3.15f;
    public bool NoCeleiro => Integrado && pos.DistanceTo(new(15.4f, -1.45f)) < 5;
    public bool NoPoco => pos.DistanceTo(new(HortaSolar.Motor.X, HortaSolar.Motor.Z)) < 2.8f ||
        pos.DistanceTo(new(HortaSolar.Poco.X, HortaSolar.Poco.Z)) < 2.8f;
    public bool NaEstufa => pos.DistanceTo(new(Estufa.X, Estufa.Z + 1)) < 3.55f;
    public bool Agachado { get; set; }
    public Vector3 Local => camera.Position - Ambientes.Origem;
    public bool Dentro => Integrado && Ambientes.Dentro(Local.X, Local.Z);

    public void Visitar(Vector2 local, float angulo, float vertical)
    {
        pos = local + new Vector2(Ambientes.Origem.X, Ambientes.Origem.Z);
        giro = DegToRad(angulo);
        inclinacao = Clamp(DegToRad(vertical), -1.38f, 1.38f);
        Olhar();
    }

    public bool Integrado { get; init; }
    public Camera3D OlharExterior => camera;
    public Fazenda? RedeAtiva { get; set; }
    public Caminhada Capturar() => new(pos.X, pos.Y, giro, inclinacao, Dentro);

    public void Restaurar(Caminhada? estado)
    {
        if (estado == null || !Livre(new(estado.X, estado.Z))) { Ir(5); return; }
        pos = new(estado.X, estado.Z);
        giro = estado.Giro;
        inclinacao = estado.Inclinacao;
        Olhar();
    }

    public void Caminhar(float ajuste)
    {
        sensibilidade = ajuste;
        if (!Livre(pos)) Ir(5);
        camera.MakeCurrent();
        Input.MouseMode = Input.MouseModeEnum.Captured;
    }

    float R(float a, float b) => Lerp(a, b, sorte.NextSingle());

    public override void _Ready()
    {
        base._Ready();
        if (!Integrado) GetWindow().Title = "Gearberry  ·  Passeio na fazenda  ·  V0.20";
        camera.Name = "Olhar";
        camera.Far = 125;
        camera.Fov = 67;
        camera.Near = .035f;
        camera.Environment.BackgroundColor = new("89cfea");
        camera.Environment.FogDensity = .007f;
        camera.Environment.FogSkyAffect = .18f;
        camera.Environment.FogLightColor = new("ffedca");
        camera.Environment.AmbientLightEnergy = .39f;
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
        for (int i = 0; i < 16; i++)
        {
            float a = Tau * i / 16;
            var nuvem = Modelo("cloud_big", 42 * Cos(a), 42 * Sin(a), R(3, 5), a);
            nuvem.Position = new(nuvem.Position.X, R(9, 15), nuvem.Position.Z);
            foreach (MeshInstance3D m in nuvem.FindChildren("*", "MeshInstance3D", true, false))
                m.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        }
        // Limites no plano XZ, com folga para o corpo do jogador.
        if (!Integrado) Bloco(3.5f, -5, 4.6f, 8.8f);
        if (!Integrado) Bloco(Estufa.X, Estufa.Z, 4, 4.2f);
        else
        {
            foreach (int lado in new[] { -1, 1 })
                Bloco(Estufa.X + lado * 1.29f, Estufa.Z, 1.38f, 4.1f);
            Bloco(Estufa.X, Estufa.Z - 2, 4, .14f);
            Bloco(Terminal.Local.X, Terminal.Local.Y, 1.72f, .66f);
            Bloco(HortaSolar.Motor.X - .52f, HortaSolar.Motor.Z, 2.05f, .9f);
            circulos.Add((new(HortaSolar.Tanque.X,HortaSolar.Tanque.Z), .79f));
            circulos.Add((new(HortaSolar.Tanque.X,5.9f), .33f));
        }

        if (Integrado)
            foreach (int lado in new[] { -1, 1 }) Bloco(lado * 1.47f, .45f, .32f, .32f);
        Bloco(-13, -5, 5.2f, 4.5f);
        Bloco(-3.22f, 2.55f, 3.2f, 3.6f);
        Bloco(-8, Integrado ? 1.25f : 2.45f, 5.6f, 6.1f);
        foreach (int s in new[] { -1, 1 }) Bloco(s * 5.25f, 5.9f, 7.68f, .18f);
        circulos.Add((new(6.6f, 3), 1.24f));
        if (!Integrado)
            foreach (Vector2 pet in new Vector2[] { new(.3f, 4.1f), new(-.68f, 3.6f), new(1.26f, 3.5f), new(LugarPreto.X, LugarPreto.Z), new(-1.3f, .45f) })
                circulos.Add((pet, .54f));
        if (Integrado)
        {
            Bloco(LocalBancada.X,LocalBancada.Y,2.14f,1);
            MontarClareira();
            MontarExtratores();
        }
        Lago();
        Floresta();
        Flores();
    }

    void Lago()
    {
        var agua = f.Cilindro(this, new(13, -.24f, 11), 12, .04f, "39a9b7");
        agua.Scale *= new Vector3(1, 1, .75f);
        for (int i = 0; i < 20; i++)
        {
            float a = R(0, Tau), r = R(.61f, .87f);
            float x = 13 + 6 * r * Cos(a), z = 11 + 4.5f * r * Sin(a);
            f.Cilindro(this, new(x, -.197f, z), R(.32f, .66f), .04f, "689e48");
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
            float a = R(0, Tau), r = R(.1f, .83f);
            f.Bola(this, new(13 + 6 * r * Cos(a), -.213f, 11 + 4.5f * r * Sin(a)), new(R(.25f, 1.1f), .012f, .075f), "a3e6db");
            if (i % 3 == 0) continue;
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
                f.Cilindro(this, new(x + R(-.35f, .35f), .17f, z + R(-.35f, .35f)), .065f, R(.6f, 1.35f), "659344").RotateZ(R(-.3f, .3f));
        }
    }

    void Floresta()
    {
        int numero=200;
        void Arvore(float x, float z)
        {
            if (Integrado && x < -18.7f) x -= 82;
            if (z < -15 && Abs(x) < 14) z -= 14;
            bool pinho = sorte.Next(3) == 0;
            var arvore = Modelo(pinho ? "tree_pine" : "tree_oak", x, z, R(3.2f, 6), R(0, Tau));
            foreach (MeshInstance3D m in arvore.FindChildren("*", "MeshInstance3D", true, false))
            {
                m.SetSurfaceOverrideMaterial(0, f.Cor(pinho ? "276557" : sorte.Next(2) == 0 ? "589744" : "81ad45"));
                m.SetSurfaceOverrideMaterial(1, f.Cor("81452d"));
            }
            Registrar(numero++,arvore,Insumo.Madeira);
            circulos.Add((new(x, z), .63f));
        }
        for (int i = 0; i < 42; i++)
        {
            float a = Tau * i / 42;
            f.Bola(this, new((Integrado && Cos(a) < -.42f ? 112 : 37) * Cos(a), -3, (Sin(a) < 0 ? 47 : 37) * Sin(a)), new(21, R(12, 26), 20), "80a977");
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

    void Flores()
    {
        var folhas = new List<Transform3D>();
        var flores = new List<Transform3D>();
        for (int i = 0; i < 4400; i++)
        {
            float x = R(-23, 23), z = R(-19, 19);
            if (Integrado && (Abs(x - Estufa.X) < 2 && Abs(z - Estufa.Z) < 2 || QuintalSolar.NaGrade(x, z) || Ambientes.Ocupa(new(x, z)))) continue;
            if (Campo.Trilha(x, z) < 1.25f || Campo.Lago(x, z) < 1.13f || !Livre(new(x, z))) continue;
            var p = new Vector3(x, Campo.Altura(x, z), z);
            float h = R(.09f, .32f);
            var baseFolha = new Basis(Vector3.Up, R(0, Tau));
            for (int j = -1; j <= 1; j++)
                folhas.Add(new(baseFolha * new Basis(Vector3.Back, j * .6f) * Basis.FromScale(new(.06f, h, .045f)), p + Vector3.Up * h * .42f));
            if (i % 5 == 0) flores.Add(new(Basis.FromScale(new(.15f, .12f, .15f)), p + Vector3.Up * h));
        }
        Lote(folhas, "609631");
        Lote(flores, "ffdc65");
    }

    void Lote(List<Transform3D> itens, string cor)
    {
        var lote = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            Mesh = new SphereMesh { Radius = .5f, Height = 1, RadialSegments = 5, Rings = 2, Material = f.Cor(cor) },
            InstanceCount = itens.Count
        };
        for (int i = 0; i < itens.Count; i++) lote.SetInstanceTransform(i, itens[i]);
        AddChild(new MultiMeshInstance3D { Multimesh = lote });
    }

    bool Livre(Vector2 p)
    {
        if (Integrado && Ambientes.Ocupa(p))
            return Ambientes.Livre(p.X - Ambientes.Origem.X, p.Y - Ambientes.Origem.Z);
        var local = (p - new Vector2(16,-6)).Rotated(-.13f);
        if (Integrado && local.Y is >= 4 and <= 5.2f && Abs(local.X) is >= .93f and <= 3.7f) return false;
        if (new Rect2(-3.8f, -4.25f, 7.6f, 8.5f).HasPoint((p - new Vector2(Integrado ? 16 : 13, -6)).Rotated(-.13f))) return false;
        if (p.X > 22 || p.X < (Integrado ? -95 : -22) || p.Y > 18 || p.Y < -29 || Campo.Lago(p.X, p.Y) < 1.05f) return false;
        if (RedeAtiva?.Horta.Etapa == MontagemRural.Completa && Abs(p.X-11.42f)<.9f && Abs(p.Y+11.1f)<.91f) return false;
        if (RedeAtiva != null && !SetorCultivo.Livre(p,RedeAtiva.Linha.Modulos.Count)) return false;
        if (RedeAtiva != null && !QuintalSolar.Livre(RedeAtiva, p)) return false;
        foreach (var b in blocos) if (b.HasPoint(p)) return false;
        foreach (var (c, r) in circulos) if (c.DistanceSquaredTo(p) < r * r) return false;
        return true;
    }

    public void Ir(int vista)
    {
        (pos, giro, inclinacao) = vista switch
        {
            15 => (new Vector2(-4.5f,12.5f),Pi,-.075f),
            14 => (new Vector2(-4.5f,12.25f),0f,RedeAtiva?.Bolsa.Construida==true ? -.26f : -.49f),
            11 => (new Vector2(-19.8f,7.1f), RedeAtiva?.Linha.Total==2 ? 2.1f : 1.37f, -.11f),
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
        Olhar();
        if (RedeAtiva != null) AtualizarColeta(RedeAtiva,false);
    }

    void Olhar()
    {
        // A altura dos olhos independe do cômodo e da proximidade da porta.
        float altura = Integrado ? 1.55f : 1.62f;
        camera.Position = new(pos.X, Campo.Altura(pos.X, pos.Y) + (Agachado || Input.IsKeyPressed(Key.C) ? .78f : altura), pos.Y);
        camera.Rotation = new(inclinacao, giro, 0);
    }

    public override void _Process(double delta)
    {
        base._Process(delta);

        pas.RotateZ((float)delta * .56f);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!camera.Current || PainelAberto) return;
        if (Input.MouseMode != Input.MouseModeEnum.Captured && DisplayServer.GetName() != "headless") return;
        int Tecla(Key k) => Input.IsPhysicalKeyPressed(k) ? 1 : 0;
        giro += (Tecla(Key.Left) - Tecla(Key.Right)) * (float)delta * DegToRad(100);
        inclinacao = Clamp(inclinacao + (Tecla(Key.Up) - Tecla(Key.Down)) * (float)delta * 1.5f, -1.38f, 1.38f);
        var direcao = new Vector2(Tecla(Key.D) - Tecla(Key.A), Tecla(Key.S) - Tecla(Key.W)).Normalized().Rotated(-giro);
        var passo = direcao * (float)delta * (Input.IsKeyPressed(Key.Shift) ? 6 : 3.25f);
        if (Livre(pos + new Vector2(passo.X, 0))) pos.X += passo.X;
        if (Livre(pos + new Vector2(0, passo.Y))) pos.Y += passo.Y;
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
