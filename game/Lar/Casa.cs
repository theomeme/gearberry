using Godot;
namespace Gearberry;

public partial class Casa : Node3D
{
    readonly Camera3D camera = new() { Name = "Olhar", Fov = 57, Near = .04f, Far = 145 };
    SalaDosPets pets = null!;
    Sons sons = null!;
    readonly Label titulo = new(), ajuda = new();
    readonly CanvasLayer painel = new();
    public float Sensibilidade { get; set; } = 1;
    public void OcultarPainel() { painel.Hide(); demo.Ocultar(); }
    bool baixo;
    DemoSolar demo = null!;
    readonly System.Collections.Generic.List<Node3D> interior = new();
    readonly Passeio exterior = new() { Name = "Exterior", Integrado = true };

    public void ExibirExterior(bool mostrar)
    {
        SepararAmbientes(false, mostrar);
        porta.Fechar();
        exterior.Entrada.Fechar();
        foreach (var no in interior) no.Visible = !mostrar;
        exterior.Visible = mostrar;
        exterior.ProcessMode = mostrar ? ProcessModeEnum.Inherit : ProcessModeEnum.Disabled;
    }
    public void IniciarDemo(bool aPe = false)
    {
        painel.Hide();
        pets.Ciclo.Restaurar(new(false, 0, 0));
        demo.Abrir(aPe);
    }
    float giro, inclinacao;
    PortaDaFazenda porta = null!;
    // Ao abrir, afastamos os dois cenários no mesmo mundo 3D. A câmera
    // auxiliar vê só o destino. A camada 2 evita desenhar a própria textura.
    readonly SubViewport janela = new()
    {
        Name = "VistaDaPorta",
        Size = new(528, 738),
        RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled,
        GuiDisableInput = true
    };
    readonly Camera3D espia = new() { CullMask = 1 | 4 };
    bool separados;

    void SepararAmbientes(bool abrir, bool naRua)
    {
        if (separados == abrir) return;
        separados = abrir;
        exterior.Position = abrir ? new(240, 0, 0) : Vector3.Zero;
        exterior.Visible = abrir || naRua;
        foreach (var no in interior) no.Visible = abrir || !naRua;
        // Durante a passagem, cada sol ilumina só seu ambiente.
        GetNode<DirectionalLight3D>("Sol").LightCullMask = abrir && naRua ? 1u : 3u;
        exterior.GetNode<DirectionalLight3D>("Sol").LightCullMask = abrir ? (naRua ? 6u : 4u) : 7u;
        janela.RenderTargetUpdateMode = abrir ? SubViewport.UpdateMode.Always : SubViewport.UpdateMode.Disabled;
    }

    void JanelaDaPorta(bool naRua, float lateral, float distancia, float dt)
    {
        var folha = naRua ? exterior.Entrada : porta;
        bool aberta = folha.Animar(lateral, distancia, dt);
        SepararAmbientes(aberta, naRua);
        if (!aberta) return;
        float y = naRua ? exterior.OlharExterior.Position.Y : camera.Position.Y;
        float d = Mathf.Max(.35f, distancia + .57f);
        espia.Environment = naRua ? GetNode<WorldEnvironment>("Ceu").Environment : exterior.OlharExterior.Environment;
        espia.Position = naRua ? new(PortaDaFazenda.XCasa + lateral, y, 3.70f + d)
            : exterior.Position + new Vector3(PortaDaFazenda.XRua + lateral, y, -.68f - d);
        espia.Rotation = new(0, naRua ? 0 : Mathf.Pi, 0);
        espia.SetFrustum(2.46f, new(naRua ? -lateral : lateral, 1.23f - y), d, 100);
    }

    void Atravessar(bool entrando, float lateral)
    {
        if (entrando)
        {
            var angulos = exterior.OlharExterior.RotationDegrees;
            exterior.SairDaCasa(lateral, exterior.OlharExterior.Rotation);
            camera.Position = new(PortaDaFazenda.XCasa + lateral, 1.48f, 2.88f);
            giro = angulos.Y;
            inclinacao = angulos.X;
            baixo = false;
            Olhar(0, 0);
        }
        else
        {
            // O passeio independente pela casa só inicia uma rede ao sair.
            if (!demo.Ativa) IniciarDemo();
            exterior.SairDaCasa(lateral, camera.Rotation);
        }
        demo.Atravessar(entrando);
        sons.Clicar();
    }

    public override void _Ready()
    {
        GetWindow().Title = "Gearberry  ·  Jardim Solar  ·  V0.13";
        var sala = Oficina.Grupo(this, "SalaDosPets", new(8.6f, 0, 0), -90);
        var oficina = new Oficina();
        var interiorSolar = new Oficina(simples: true);
        new Ambientes(interiorSolar).Construir(this, sala);
        porta = new(this, new Formas(), false);
        AddChild(janela);
        janela.AddChild(espia);
        sons = new Sons(this);
        pets = new SalaDosPets(interiorSolar, sala, sons);
        foreach (var filho in GetChildren())
            if (filho is Node3D { Visible: true } no) interior.Add(no);
        AddChild(exterior);
        foreach (GeometryInstance3D objeto in exterior.FindChildren("*", "GeometryInstance3D", true, false))
            if (objeto.Layers == 1) objeto.Layers = 4;
        porta.Preparar(janela.GetTexture());
        exterior.Entrada.Preparar(janela.GetTexture());
        ExibirExterior(false);
        AddChild(camera);
        camera.Current = true;
        AddChild(painel);
        demo = new DemoSolar(this, sala, oficina, sons, camera, Visitar, exterior);
        foreach (var texto in new[] { titulo, ajuda })
        {
            painel.AddChild(texto);
            texto.AddThemeStyleboxOverride("normal", new StyleBoxFlat
            {
                BgColor = new Color("152e2be5"),
                CornerRadiusTopLeft = 12,
                CornerRadiusTopRight = 12,
                CornerRadiusBottomLeft = 12,
                CornerRadiusBottomRight = 12,
                ContentMarginLeft = 18,
                ContentMarginRight = 18,
                ContentMarginTop = 10,
                ContentMarginBottom = 10
            });
            texto.AddThemeColorOverride("font_color", new Color("fff2d2"));
            texto.AddThemeFontSizeOverride("font_size", texto == titulo ? 17 : 15);
        }
        titulo.Position = new(24, 21);
        Visitar(Key.Key1);
    }

    public Partida Capturar()
    {
        var p = camera.Position;
        return new(p.X, p.Y, p.Z, giro, inclinacao, baixo, painel.Visible, pets.Capturar(), demo.Capturar());
    }

    public void Restaurar(Partida partida)
    {
        camera.Position = new(partida.X, partida.Y, partida.Z);
        giro = partida.Giro;
        inclinacao = partida.Inclinacao;
        Olhar(0, 0);
        baixo = partida.Baixo;
        painel.Visible = partida.Painel;
        pets.Restaurar(partida.Pets);
        demo.Restaurar(partida.Solar);
        AtualizarPainel();
    }

    void Visitar(Key tecla)
    {
        baixo = false;
        (camera.Position, giro, inclinacao) = tecla switch
        {
            Key.Key2 => (new Vector3(4.39f, 1.18f, .05f), -82f, -5f),
            Key.Key5 => (new Vector3(-3.08f, 1.49f, -5.01f), 10f, -4f),
            Key.Key3 => (new Vector3(1.8f, 1.56f, -5.7f), demo.Ativa ? -8f : 180f, -5f),
            _ => (new Vector3(-.87f, 1.48f, 3.26f), -5f, -4f)
        };
        Olhar(0, 0);
    }
    void Olhar(float x, float y)
    {
        giro += x; inclinacao = Mathf.Clamp(inclinacao + y, -82, 82);
        camera.RotationDegrees = new(inclinacao, giro, 0);
    }
    public override void _UnhandledInput(InputEvent e)
    {
        if (demo.Ativa && e is InputEventMouseButton mouse) demo.Clique(mouse);
    }

    public override void _Input(InputEvent e)
    {
        if (demo.Ativa)
        {
            if (e is InputEventKey { Pressed: true, Echo: false } tecla && demo.Tecla(tecla.Keycode)) return;
            if (demo.Editando || !camera.Current || demo.BloquearMouse && e is InputEventMouseButton) return;
        }
        if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
            Input.MouseMode = Input.MouseModeEnum.Captured;
        if (e is InputEventMouseMotion m && Input.MouseMode == Input.MouseModeEnum.Captured)
            Olhar(-m.Relative.X * .145f * Sensibilidade, -m.Relative.Y * .145f * Sensibilidade);
        if (e is not InputEventKey { Pressed: true, Echo: false } k) return;
        switch (k.Keycode)
        {
            case Key.Key1: case Key.Key2: case Key.Key3: Visitar(k.Keycode); break;
            case Key.C: baixo = !baixo; break;
            case Key.E when !demo.Ativa: pets.Ciclo.Alternar(); sons.Clicar(); break;
            case Key.F: pets.Jogar(); break;
            case Key.Tab when !demo.Ativa: painel.Visible = !painel.Visible; break;
            case Key.Escape: Input.MouseMode = Input.MouseModeEnum.Visible; break;
        }
    }

    // Volumes de passagem em planta, com folga para a câmera.
    internal static bool Livre(float x, float z)
    {
        if (z < -3.64f)
        {
            if (z > -4.36f) return x > 1.14f && x < 2.46f;
            return z > -6.32f && Mathf.Abs(x) < 4.1f && (z > -5.45f || Mathf.Abs(x) < 3.41f);
        }
        if (z > 3.61f || x < -4.16f || x > 12.14f) return false;
        if (Mathf.Abs(x - 4.6f) < .42f) return Mathf.Abs(z) < .94f;
        if (x < 4.6f)
        {
            if (x < -3.33f && z < .84f || x > 3.27f && z < -1.12f) return false;
            if (z < -2.72f && x > -2.91f && x < .75f || z < -3.06f && x > 2.6f) return false;
            if (z > 2.64f && (x < -1 || x > 3.06f)) return false;
            return new Vector2(x + 2.48f, z - 1.92f).Length() > 1.26f && (Mathf.Abs(x + 2.48f) > .59f || z < .24f);
        }
        if (z < -2.46f || z > 2.45f && x > 7.71f) return false;
        if (x > 9.92f && x < 11.21f && z > .92f) return false;
        if (x > 11.52f && z < .68f || x < 6.2f && z > 2.11f) return false;
        return true;
    }
    static int Eixo(Key positivo, Key negativo) => (Input.IsKeyPressed(positivo) ? 1 : 0) - (Input.IsKeyPressed(negativo) ? 1 : 0);
    public override void _Process(double delta)
    {
        float dt = Mathf.Min(.1f, (float)delta);
        demo.Avancar(dt);
        if (demo.Ativa) pets.Atualizar(dt * demo.Velocidade, demo.Fazenda);
        else pets.Atualizar(dt);
        if (demo.Ativa && demo.Editando) return;
        if (exterior.OlharExterior.Current)
        {
            var rua = exterior.OlharExterior.Position;
            float deslocamento = rua.X - PortaDaFazenda.XRua;
            JanelaDaPorta(true, deslocamento, rua.Z - PortaDaFazenda.Entrada, dt);
            if (rua.Z <= PortaDaFazenda.Entrada && rua.Z > -.47f && Mathf.Abs(deslocamento) <= PortaDaFazenda.MeiaLargura)
                Atravessar(true, deslocamento);
            return;
        }
        if (!camera.Current) return;
        Olhar(100 * dt * Eixo(Key.Left, Key.Right), 88 * dt * Eixo(Key.Up, Key.Down));
        var p = camera.Position;
        var passo = new Vector3(Eixo(Key.D, Key.A), 0, Eixo(Key.S, Key.W)).Normalized()
            .Rotated(Vector3.Up, Mathf.DegToRad(giro)) * dt * (Input.IsKeyPressed(Key.Shift) ? 4.5f : 2.52f);
        if (Livre(p.X + passo.X, p.Z)) p.X += passo.X;
        if (Livre(p.X, p.Z + passo.Z)) p.Z += passo.Z;
        p.Y = Mathf.MoveToward(p.Y, baixo ? .73f : Mathf.Lerp(1.48f, 1.18f, Mathf.SmoothStep(3.58f, 4.38f, p.X)), dt * 3);
        camera.Position = p;
        float lateral = p.X - PortaDaFazenda.XCasa;
        JanelaDaPorta(false, lateral, PortaDaFazenda.Saida - p.Z, dt);
        if (p.Z >= PortaDaFazenda.Saida && Mathf.Abs(lateral) <= PortaDaFazenda.MeiaLargura)
        {
            Atravessar(false, lateral);
            return;
        }
        AtualizarPainel();
    }

    void AtualizarPainel()
    {
        if (!painel.Visible) return;
        var p = camera.Position;
        string lugar = p.Z < -4 ? "Varanda" : p.X > 4.35f ? "Sala dos Mochis" : "Casa do pomar";
        var ciclo = pets.Ciclo;
        string estado = !ciclo.Ligado ? "Tubo pausado" : ciclo.Comida ? "Lanche servido" : ciclo.Agua ? "Hora da água" : ciclo.Tempo >= Rotina.Bebeu ? "Mochi branco satisfeito" : "Lanche a caminho";
        titulo.Text = $"{lugar}    /    {estado}    ·    Refeições  {ciclo.Refeicoes}";
        ajuda.Text = $"WASD  andar     Clique  olhar     Esc  menu     1  Casa     2  Mochis     3  Varanda     C  abaixar     E  tubo     F  bolinha     Tab  ocultar";
        ajuda.ResetSize();
        ajuda.Position = new((GetViewport().GetVisibleRect().Size.X - ajuda.Size.X) / 2, GetViewport().GetVisibleRect().Size.Y - 65);
    }
}
