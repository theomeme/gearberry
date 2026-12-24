using Godot;
using System;
using System.IO;

namespace Gearberry;

public partial class Menu : CanvasLayer
{
    enum Tela { Inicio, Jogo, Pausa, Modos, AjustesInicio, AjustesPausa, ComandosInicio, ComandosPausa, SairMenu, SairDesktop, Substituir }

    [Export] public string Pasta { get; set; } = "user://";
    string Arquivo => ProjectSettings.GlobalizePath(Pasta.PathJoin("partida08.json"));
    string Preferencias => Pasta.PathJoin("preferencias.cfg");
    Casa casa = null!;
    Camera3D capa = null!;
    Partida inicial = null!, pausa = null!;
    Partida? salva;
    string? ultimaGravacao;
    bool confirmarSubstituicao;
    Input.MouseModeEnum mouse;
    Tela tela;
    readonly ConfigFile ajustes = new();
    readonly PainelMenu painel = new();

    public override void _Ready()
    {
        casa = GetNode<Casa>("../Casa");
        capa = GetNode<Camera3D>("../Capa");
        capa.LookAtFromPosition(new(5.96f, 1.06f, -2.96f), new(8.36f, .565f, -2.05f));
        inicial = casa.Capturar();
        AddChild(painel);
        ajustes.Load(Preferencias);
        AplicarVolume(Volume);
        AplicarAmbiente(Ambiente);
        AplicarEfeitos(Efeitos);
        AplicarMouse(Sensibilidade);
        AjustarCenario();
        GetWindow().SizeChanged += AjustarCenario;
        GetTree().AutoAcceptQuit = false;
        Inicio();
    }

    void Pausar()
    {
        GetTree().Paused = true;
        casa.Sinal(Mistura.Pausar);
        mouse = Input.MouseMode;
        Input.MouseMode = Input.MouseModeEnum.Visible;
        pausa = casa.Capturar();
        casa.OcultarPainel();
        Mostrar(Tela.Pausa);
    }

    void Inicio()
    {
        GetTree().Paused = true;
        Input.MouseMode = Input.MouseModeEnum.Visible;
        casa.OcultarPainel();
        capa.MakeCurrent();
        salva = Partida.Ler(Arquivo);
        ultimaGravacao = salva?.Serializar();
        Mostrar(Tela.Inicio);
    }

    void Comecar(Partida? gravacao)
    {
        confirmarSubstituicao = gravacao == null;
        casa.Sinal(Mistura.Comeco);
        Jogar(gravacao ?? inicial);
    }

    void Retomar()
    {
        casa.Sinal(Mistura.Retomar);
        Jogar(pausa, mouse);
    }

    void Jogar(Partida partida, Input.MouseModeEnum modo = Input.MouseModeEnum.Visible)
    {
        tela = Tela.Jogo;
        Hide();
        capa.ClearCurrent();
        Input.MouseMode = modo;
        casa.Restaurar(partida);
        GetTree().Paused = false;
    }

    public override void _Input(InputEvent evento)
    {
        if (evento is not InputEventKey { Keycode: Key.Escape, Pressed: true, Echo: false }) return;
        GetViewport().SetInputAsHandled();
        if (tela is not (Tela.Inicio or Tela.Jogo or Tela.Pausa)) casa.Sinal(Mistura.Fechar);
        switch (tela)
        {
            case Tela.Jogo: if (!casa.CancelarObra()) Pausar(); break;
            case Tela.Pausa: Retomar(); break;
            case Tela.AjustesInicio: case Tela.AjustesPausa: VoltarDosAjustes(); break;
            case Tela.Modos: case Tela.ComandosInicio: Mostrar(Tela.Inicio); break;
            case Tela.ComandosPausa: Mostrar(Tela.Pausa); break;
            case Tela.SairDesktop: case Tela.SairMenu: case Tela.Substituir: Mostrar(Tela.Pausa); break;
        }
    }

    void Mostrar(Tela destino)
    {
        tela = destino;
        Show();
        painel.Limpar(destino is Tela.Inicio or Tela.Modos or Tela.AjustesInicio or Tela.ComandosInicio);
        switch (destino)
        {
            case Tela.Inicio:
                painel.Titulo("Gearberry", principal: true);
                // Quem já tem uma fazenda continua com um clique.
                if (salva != null) painel.Botao("Continuar", () => Comecar(salva), principal: true);
                painel.Botao("Explorar fazenda", () => { Comecar(null); casa.IniciarDemo(true); }, principal: salva == null);
                if (salva == null) painel.Botao("Continuar", () => { }, ativo: false);
                painel.Botao("Outros modos", () => Mostrar(Tela.Modos));
                painel.Botao("Comandos", () => Mostrar(Tela.ComandosInicio));
                painel.Botao("Ajustes", () => Mostrar(Tela.AjustesInicio));
                painel.Botao("Sair do jogo", Desligar);
                if (salva == null && File.Exists(Arquivo)) painel.Avisar("Não foi possível ler a partida.");
                break;
            case Tela.Modos:
                painel.Titulo("Outros modos");
                painel.Botao("Jogar demo", () => { Comecar(null); casa.IniciarDemo(); }, nota: "A mesma fazenda, começando pela grade");
                painel.Botao("Passear pela casa", () => Comecar(null), nota: "Só a casa e os Mochis");
                painel.Botao("Jardim de verão", () => { GetTree().Paused = false; GetTree().ChangeSceneToFile("res://Lar/Jardim.tscn"); }, nota: "A cena da V0.9, sem produção");
                painel.Botao("Voltar", () => Mostrar(Tela.Inicio), principal: true);
                break;
            case Tela.ComandosInicio:
            case Tela.ComandosPausa:
                painel.Titulo("Comandos");
                painel.Quadro();
                painel.Botao("Voltar", () => Mostrar(destino == Tela.ComandosInicio ? Tela.Inicio : Tela.Pausa), principal: true);
                break;
            case Tela.Pausa:
                painel.Titulo("Pausa");
                painel.Botao("Retomar", Retomar, principal: true);
                painel.Botao("Salvar", () =>
                {
                    if (confirmarSubstituicao && File.Exists(Arquivo)) Mostrar(Tela.Substituir);
                    else Salvar();
                });
                painel.Botao("Comandos", () => Mostrar(Tela.ComandosPausa));
                painel.Botao("Ajustes", () => Mostrar(Tela.AjustesPausa));
                painel.Botao("Voltar ao menu", () => Sair(Tela.SairMenu));
                painel.Botao("Sair do jogo", () => Sair(Tela.SairDesktop));
                break;
            case Tela.AjustesInicio:
            case Tela.AjustesPausa:
                painel.Titulo("Ajustes");
                // O campo soa atrás do menu. Para os efeitos, um clique mostra o volume novo.
                painel.Ajuste("Volume geral", Volume, 0, 100, v => { AplicarVolume(v); casa.Sinal(Mistura.Toque); });
                painel.Ajuste("Ambiente", Ambiente, 0, 100, AplicarAmbiente);
                painel.Ajuste("Efeitos", Efeitos, 0, 100, v => { AplicarEfeitos(v); casa.Sinal(Mistura.Toque); });
                painel.Ajuste("Sensibilidade do mouse", Sensibilidade, 25, 200, AplicarMouse);
                painel.Ajuste("Nitidez do cenário", Nitidez, 50, 100, AplicarNitidez);
                painel.Botao("Voltar", VoltarDosAjustes, principal: true);
                break;
            case Tela.Substituir:
                painel.Titulo("Substituir?");
                painel.Texto("A gravação anterior será substituída.");
                painel.Botao("Cancelar", () => Mostrar(Tela.Pausa), principal: true);
                painel.Botao("Salvar", () => { Mostrar(Tela.Pausa); Salvar(); });
                break;
            case Tela.SairMenu:
            case Tela.SairDesktop:
                painel.Titulo("Sair da partida?");
                painel.Texto("O progresso sem salvar será perdido.");
                painel.Botao("Cancelar", () => Mostrar(Tela.Pausa), principal: true);
                painel.Botao(destino == Tela.SairMenu ? "Voltar ao menu" : "Sair do jogo", () => Encerrar(destino));
                break;
        }
    }

    void Salvar()
    {
        if (!pausa.Salvar(Arquivo))
        {
            painel.Avisar("Não foi possível salvar a partida.");
            casa.Sinal(Mistura.Recusa);
            return;
        }
        ultimaGravacao = pausa.Serializar();
        confirmarSubstituicao = false;
        painel.Avisar("Jogo salvo");
        casa.Sinal(Mistura.Salvo);
    }

    void Sair(Tela destino)
    {
        if (pausa.Serializar() == ultimaGravacao) Encerrar(destino);
        else Mostrar(destino);
    }

    void Encerrar(Tela destino)
    {
        if (destino == Tela.SairMenu) Inicio();
        else Desligar();
    }

    // O som se cala antes de a janela fechar. Um corte seco estala e prende os arquivos dele na saída.
    async void Desligar()
    {
        casa.Silenciar();
        await ToSignal(GetTree().CreateTimer(.1), SceneTreeTimer.SignalName.Timeout);
        GetTree().Quit();
    }

    public override void _Notification(int aviso)
    {
        if (aviso == NotificationWMCloseRequest) Desligar();
    }

    int Volume => Preferencia("volume", 0, 100);
    int Ambiente => Preferencia("ambiente", 0, 100);
    int Efeitos => Preferencia("efeitos", 0, 100);
    int Sensibilidade => Preferencia("mouse", 25, 200);

    int Preferencia(string nome, int minimo, int maximo)
    {
        var valor = ajustes.GetValue("jogo", nome, 100);
        return valor.VariantType == Variant.Type.Int ? Math.Clamp(valor.AsInt32(), minimo, maximo) : 100;
    }

    void AplicarVolume(int valor) => Regular("volume", "Master", valor);
    // Campo, chuva e cômodos.
    void AplicarAmbiente(int valor) => Regular("ambiente", nameof(Pista.Ambiente), valor);
    // Máquinas, jogador, Mochis e botões.
    void AplicarEfeitos(int valor) => Regular("efeitos", nameof(Pista.Efeitos), valor);

    void Regular(string nome, string pista, int valor)
    {
        ajustes.SetValue("jogo", nome, valor);
        int i = AudioServer.GetBusIndex(pista);
        AudioServer.SetBusMute(i, valor == 0);
        AudioServer.SetBusVolumeDb(i, Mathf.LinearToDb(Math.Max(1, valor) / 100f));
    }

    void AplicarMouse(int valor)
    {
        ajustes.SetValue("jogo", "mouse", valor);
        casa.Sensibilidade = valor / 100f;
    }

    // Ampliar tem um custo fixo. Acima deste valor, ele supera o que se poupa desenhando menos pontos.
    const int Compensa = 85;

    // Sem escolha do jogador, o cenário usa perto de 1920 x 1080 pontos e é ampliado para a janela.
    // Textos e painéis continuam na resolução da janela.
    int Automatica
    {
        get
        {
            var janela = GetWindow().Size;
            int valor = 5 * Mathf.RoundToInt(20 * Mathf.Sqrt(1920f * 1080 / Math.Max(1, janela.X * janela.Y)));
            return valor > Compensa ? 100 : Math.Max(50, valor);
        }
    }

    int Nitidez => ajustes.HasSectionKey("jogo", "nitidez") ? Preferencia("nitidez", 50, 100) : Automatica;

    void AplicarNitidez(int valor)
    {
        if (valor != Automatica) ajustes.SetValue("jogo", "nitidez", valor);
        else if (ajustes.HasSectionKey("jogo", "nitidez")) ajustes.EraseSectionKey("jogo", "nitidez");
        AjustarCenario();
    }

    void AjustarCenario()
    {
        int valor = Nitidez;
        var janela = GetWindow();
        janela.Scaling3DMode = valor > Compensa ? Viewport.Scaling3DModeEnum.Bilinear : Viewport.Scaling3DModeEnum.Fsr;
        janela.Scaling3DScale = valor > Compensa ? 1 : valor / 100f;
    }

    public override void _ExitTree()
    {
        GetWindow().SizeChanged -= AjustarCenario;
        GetTree().AutoAcceptQuit = true;
    }

    void VoltarDosAjustes()
    {
        Mostrar(tela == Tela.AjustesInicio ? Tela.Inicio : Tela.Pausa);
        if (ajustes.Save(Preferencias) != Error.Ok) painel.Avisar("Não foi possível salvar os ajustes.");
    }
}
