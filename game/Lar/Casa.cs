using Godot;
using System.Collections.Generic;
namespace Gearberry;

public partial class Casa : Node3D
{
    SalaDosPets pets = null!;
    SomDaFazenda sons = null!;
    public void Sinal(Som som) => sons.Sinal(som);
    public void Silenciar() => sons.Silenciar();
    readonly Label titulo = new(), ajuda = new();
    readonly CanvasLayer painel = new();
    public float Sensibilidade { get; set; } = 1;
    public bool CancelarObra() => demo.CancelarObra();
    public void OcultarPainel() { painel.Hide(); demo.Ocultar(); }
    DemoSolar demo = null!;
    readonly Passeio exterior = new() { Name = "Exterior", Integrado = true };
    PortaDaFazenda porta = null!;
    readonly List<Node3D> cobertura = new();
    readonly List<OmniLight3D> externas = new();
    float energia;

    // Vista de cima, a casa mostra os cômodos e os Mochis.
    public void Destelhar(bool aberta)
    {
        foreach (var parte in cobertura) parte.Visible = !aberta;
    }

    public void Acariciar(int mochi) => pets.Acariciar(mochi, exterior.OlharExterior.GlobalPosition);
    public string Fazendo(int mochi, bool semAgua) => pets.Fazendo(mochi, semAgua);

    public void IniciarDemo(bool aPe = false)
    {
        painel.Hide();
        pets.Ciclo.Restaurar(new(false, 0, 0));
        demo.Abrir(aPe);
    }
    public override void _Ready()
    {
        GetWindow().Title = $"Gearberry  ·  Jardim Solar  ·  {PainelMenu.Versao}";
        AddChild(exterior);
        var casa = Oficina.Grupo(this, "Chale", Ambientes.Origem);
        var sala = Oficina.Grupo(this, "SalaDosPets", Ambientes.Origem + new Vector3(8.6f, 0, 0), -90);
        var f = new Oficina(simples: true);
        porta = new Ambientes(f, cobertura, externas).Construir(casa, sala);
        energia = externas[0].LightEnergy;
        // Entra antes dos painéis para ouvir todos os botões.
        AddChild(sons = new(exterior, porta));
        pets = new SalaDosPets(f, sala, sons);
        exterior.ExporMesa = pets.Mesa.Expor;
        AddChild(painel);
        demo = new DemoSolar(this, sala, new Oficina(), sons, Visitar, exterior);
        sons.Acompanhar(demo, pets);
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
        // A gravação antiga guarda a pose interna em metros locais e graus.
        var p = exterior.Dentro ? exterior.Local : new Vector3(-.87f, 1.48f, 3.26f);
        var r = exterior.OlharExterior.RotationDegrees;
        return new(p.X, p.Y, p.Z, r.Y, r.X, p.Y < 1, painel.Visible, pets.Capturar(), demo.Capturar());
    }

    public void Restaurar(Partida partida)
    {
        exterior.Agachado = partida.Solar == null && partida.Baixo;
        painel.Visible = partida.Painel;
        pets.Restaurar(partida.Pets);
        demo.Restaurar(partida.Solar);
        if (partida.Solar == null || partida.Solar.Passeio?.Interior == true)
            exterior.Visitar(new(partida.X, partida.Z), partida.Giro, partida.Inclinacao);
        if (partida.Solar == null) exterior.Caminhar(Sensibilidade);
        AtualizarPainel();
    }

    void Visitar(Key tecla)
    {
        exterior.Agachado = false;
        var (local, giro, inclinacao) = tecla switch
        {
            Key.Key2 => (new Vector2(4.39f, .05f), -86f, -12f),
            Key.Key3 => (new Vector2(1.8f, -5.7f), -8f, -5f),
            _ => (new Vector2(.68f, 3.22f), 18f, -5f)
        };
        exterior.Visitar(local, giro, inclinacao);
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (demo.Ativa) demo.Entrada(e);
    }

    public override void _Input(InputEvent e)
    {
        if (demo.Ativa)
        {
            if (e is InputEventKey { Pressed: true, Echo: false } tecla && demo.Tecla(tecla.Keycode)) return;
            if (!exterior.OlharExterior.Current) return;
        }
        if (e is not InputEventKey { Pressed: true, Echo: false } k) return;
        switch (k.Keycode)
        {
            case Key.Key1: case Key.Key2: case Key.Key3: Visitar(k.Keycode); break;
            case Key.C when !demo.Ativa: exterior.Agachado = !exterior.Agachado; break;
            case Key.E when !demo.Ativa: pets.Ciclo.Alternar(); sons.Agir(pets.Ciclo.Ligado ? Mistura.Liga : Mistura.Desliga); break;
            case Key.F: pets.Jogar(); break;
            case Key.Tab when !demo.Ativa: painel.Visible = !painel.Visible; break;
            case Key.Escape: Input.MouseMode = Input.MouseModeEnum.Visible; break;
        }
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        demo.Avancar(dt);
        pets.Perto = exterior.Dentro && !demo.Aerea && exterior.Local.X > 4.35f;
        pets.Reagir(dt);
        if (demo.Ativa) pets.Atualizar(dt * demo.Velocidade, demo.Fazenda);
        else pets.Atualizar(dt);
        Iluminar(dt);
        if (demo.Aerea) return;
        pets.Localizar(exterior.Companhia, exterior.Alturas);
        var p = exterior.Local;
        porta.Animar(p.X - 1.8f, p.Z - 4, dt);
        if (!demo.Ativa && !exterior.Dentro)
        {
            painel.Hide();
            exterior.Agachado = false;
            demo.SairParaFazenda();
        }
        AtualizarPainel();
    }

    // Lâmpadas sem sombra atravessam a parede. Dentro dos cômodos, as da porta e da varanda se apagam.
    void Iluminar(float dt)
    {
        bool abrigado = !demo.Aerea && exterior.Dentro && exterior.Local.Z > -4;
        float meta = abrigado ? 0 : energia;
        if (externas[0].LightEnergy == meta) return;
        foreach (var luz in externas)
        {
            luz.LightEnergy = Mathf.MoveToward(luz.LightEnergy, meta, dt * 4 * energia);
            luz.Visible = luz.LightEnergy > 0;
        }
    }

    void AtualizarPainel()
    {
        if (!painel.Visible) return;
        var p = exterior.Local;
        string lugar = p.Z < -4 ? "Varanda" : p.X > 4.35f ? "Sala dos Mochis" : "Casa do pomar";
        var ciclo = pets.Ciclo;
        string estado = !ciclo.Ligado ? "Tubo pausado" : ciclo.Comida ? "Lanche servido" : ciclo.Agua ? "Hora da água" : ciclo.Tempo >= Rotina.Bebeu ? "Mochi branco satisfeito" : "Lanche a caminho";
        titulo.Text = $"{lugar}    /    {estado}    ·    Refeições  {ciclo.Refeicoes}";
        ajuda.Text = $"WASD  andar     Clique  olhar     Esc  menu     1  Casa     2  Mochis     3  Varanda     C  abaixar     E  tubo     F  bolinha     Tab  ocultar";
        ajuda.ResetSize();
        ajuda.Position = new((GetViewport().GetVisibleRect().Size.X - ajuda.Size.X) / 2, GetViewport().GetVisibleRect().Size.Y - 65);
    }
}
