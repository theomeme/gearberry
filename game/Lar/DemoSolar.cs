using System;
using Godot;

namespace Gearberry;

public sealed partial class DemoSolar
{
    enum Acao { Selecionar, Ligar, Mover }
    static readonly Tipo[] Catalogo = [Tipo.Painel, Tipo.Bomba, Tipo.Bateria, Tipo.Estufa, Tipo.Cozinha, Tipo.Oficina];

    readonly QuintalSolar mundo;
    readonly HortaSolar horta;
    readonly Sons sons;
    readonly Casa casa;
    readonly Passeio exterior;
    readonly Action<Key> visitar;
    readonly CanvasLayer camada = new() { Name = "Fazenda", Layer = 2 };
    Maquina? selecionada;
    Tipo? compra;
    Acao acao;
    int ritmo = 1;
    bool pausada;
    float duracaoAviso;

    public bool Ativa { get; private set; }
    public bool Editando { get; private set; }
    public bool BloquearMouse => Editando || camada.GetViewport().GuiGetHoveredControl() != null;
    public Fazenda Fazenda { get; private set; } = new();
    public int Velocidade => pausada ? 0 : ritmo;

    public DemoSolar(Casa casa, Node3D sala, Oficina oficina, Sons sons, Action<Key> visitar, Passeio exterior)
    {
        this.casa = casa;
        this.exterior = exterior;
        this.sons = sons;
        this.visitar = visitar;
        horta = new HortaSolar(exterior);
        mundo = new QuintalSolar(casa, sala, oficina, exterior);
        casa.AddChild(camada);
        MontarInterface();
        Ocultar();
    }

    public void Ocultar() => camada.Hide();
    public EstadoSolar? Capturar() => Ativa ? new(Fazenda, Editando, ritmo, pausada, exterior.Capturar()) : null;

    public void Abrir(bool aPe)
    {
        Restaurar(new(new Fazenda(), !aPe, 1, false));
        if (aPe) exterior.Ir(1);
        Escolher(Tipo.Painel);
    }

    public void Restaurar(EstadoSolar? estado)
    {
        mochila.Visible = exterior.PainelAberto = torre.Visible = false;
        pedido.Visible = rodape.Visible = true;
        Ativa = camada.Visible = estado != null;
        mundo.Mostrar(Ativa);
        horta.Mostrar(Ativa);
        if (estado == null)
        {
            exterior.RedeAtiva = null;
            Editando = false;
            return;
        }
        bool retomando = Fazenda == estado.Fazenda;
        Fazenda = estado.Fazenda;
        exterior.RedeAtiva = Fazenda;
        exterior.Restaurar(estado.Passeio);
        ritmo = estado.Ritmo;
        pausada = estado.Pausada;
        if (!retomando) Selecionar(null);
        TrocarVista(estado.Grade);
        Avancar(0);
    }

    void TrocarVista(bool grade)
    {
        Editando = grade;
        Input.MouseMode = Input.MouseModeEnum.Visible;
        camada.Show();
        if (grade) mundo.Vista.MakeCurrent();
        else exterior.Caminhar(casa.Sensibilidade);
        loja.Visible = energia.Visible = entregas.Visible = detalhes.Visible = grade;
        passeio.Text = grade ? "B   Passear" : "B   Grade";
        duracaoAviso = 0;
        AtualizarInterface();
    }

    public void SairParaFazenda()
    {
        Restaurar(new(new Fazenda(), false, 1, false, exterior.Capturar()));
    }

    void Avisar(string texto, float segundos = 3)
    {
        duracaoAviso = segundos;
        dica.Text = texto;
    }

    void Selecionar(Maquina? maquina, Tipo? instalar = null)
    {
        selecionada = maquina;
        compra = instalar;
        acao = Acao.Selecionar;
        duracaoAviso = 0;
        ListarSaidas();
        AtualizarInterface();
    }

    void Escolher(Tipo tipo)
    {
        if (!Fazenda.Liberada(tipo)) { Avisar("Cumpra os objetivos para liberar esta máquina."); return; }
        Selecionar(null, tipo);
    }

    bool Confirmar(string? erro)
    {
        if (erro != null) { Avisar(erro); return false; }
        sons.Clicar();
        Selecionar(selecionada);
        return true;
    }

    public void Clique(InputEventMouseButton mouse)
    {
        if (!Editando || !mouse.Pressed) return;
        if (mouse.ButtonIndex == MouseButton.Right)
        {
            Selecionar(acao == Acao.Selecionar ? null : selecionada);
            return;
        }
        if (mouse.ButtonIndex != MouseButton.Left) return;
        int celula = mundo.Celula(mouse.Position);
        if (celula < 0) return;
        var alvo = Fazenda.Em(celula);
        if (acao == Acao.Mover)
            Confirmar(Fazenda.Mover(selecionada!.Id, celula));
        else if (acao == Acao.Ligar)
        {
            if (alvo == null) Avisar("Clique numa máquina de destino. Botão direito cancela.");
            else if (Confirmar(Fazenda.Ligar(selecionada!.Id, alvo.Id)))
                Avisar($"Ligação com {Fazenda.Nome(alvo.Tipo)} pronta. Use L para criar outro ramal.");
        }
        else if (alvo != null) Selecionar(alvo);
        else if (compra is Tipo tipo)
        {
            if (Confirmar(Fazenda.Instalar(tipo, celula))) Selecionar(Fazenda.Em(celula));
        }
        else Selecionar(null);
    }

    public bool Tecla(Key tecla)
    {
        if (!Editando && tecla == Key.M)
        {
            if (mochila.Visible) AbrirBolsa(false);
            if (torre.Visible) ExibirTorre(false);
            VisitarLinha(15);
            return true;
        }
        if (mochila.Visible && tecla != Key.Escape)
        {
            if (tecla is Key.I or Key.E) AbrirBolsa(false);
            else if (tecla == Key.H) { AbrirBolsa(false); VisitarLinha(14); }
            else if (tecla == Key.G) { AbrirBolsa(false); AbrirLogistica(); }
            else if (tecla == Key.J) { AbrirBolsa(false); VisitarLinha(11); }
            return true;
        }
        if (torre.Visible && tecla != Key.Escape)
        {
            if (tecla == Key.H) { ExibirTorre(false); VisitarLinha(14); }
            else if (tecla == Key.I) { ExibirTorre(false); AbrirBolsa(true); }
            else if (tecla == Key.G) AbrirLogistica();
            else if (tecla is Key.J or Key.K) VisitarLinha(tecla == Key.J ? 11 : 13);
            else if (tecla is Key.E or Key.T) ExibirTorre(false);
            else if (tecla == Key.B) { ExibirTorre(false); TrocarVista(true); }
            else if (!monitor.Visible && !logistica.Visible && tecla is >= Key.Key1 and <= Key.Key6) Configurar((int)tecla - (int)Key.Key1);
            if (tecla is not (Key.Space or Key.R)) return true;
        }
        switch (tecla)
        {
            case Key.Escape: return false;
            case Key.B: TrocarVista(!Editando); return true;
            case Key.Space: pausada = !pausada; break;
            case Key.R:
                ritmo = ritmo == 1 ? 3 : 1;
                break;
            default:
                if (!Editando)
                {
                    if (tecla == Key.Tab) camada.Visible = !camada.Visible;
                    else if (tecla == Key.H) VisitarLinha(14);
                    else if (tecla == Key.I) AbrirBolsa(true);
                    else if (tecla is Key.E or Key.Q) Interagir(tecla);
                    else if (tecla == Key.G) AbrirLogistica();
                    else if (tecla is Key.J or Key.K) VisitarLinha(tecla == Key.J ? 11 : 13);
                    else if (tecla == Key.T)
                    {
                        camada.Show();
                        duracaoAviso = 0;
                        exterior.Ir(10);
                        AtualizarInterface();
                    }
                    else if (tecla is Key.Key9 or Key.Key0)
                    {
                        duracaoAviso = 0;
                        exterior.Ir(tecla == Key.Key9 ? 9 : 0);
                        AtualizarInterface();
                    }
                    else if (tecla is >= Key.Key1 and <= Key.Key5)
                    {
                        duracaoAviso = 0;
                        exterior.Ir((int)tecla - (int)Key.Key0);
                        AtualizarInterface();
                    }
                    else if (tecla is Key.Key6 or Key.Key7 or Key.Key8)
                    {
                        visitar(tecla == Key.Key6 ? Key.Key2 : tecla == Key.Key7 ? Key.Key1 : Key.Key3);
                        AtualizarInterface();
                    }
                    else return tecla == Key.E;
                    return true;
                }
                if (tecla is Key.E or Key.T) Avisar("Use B para passear e interagir a pé.   •   T   Torre do moinho");
                else if (tecla is >= Key.Key1 and <= Key.Key6)
                    Escolher(Catalogo[(int)tecla - (int)Key.Key1]);
                else if (tecla is Key.L or Key.M or Key.Delete or Key.Backspace or Key.P or Key.U)
                {
                    if (selecionada == null) Avisar("Selecione uma máquina na grade.");
                    else Comandar(tecla, selecionada);
                }
                return true;
        }
        AtualizarInterface();
        return true;
    }

    void Comandar(Key tecla, Maquina m)
    {
        duracaoAviso = 0;
        switch (tecla)
        {
            case Key.L:
                if (!TemSaida(m)) { Avisar("Selecione uma bomba, estufa, cozinha ou oficina para enviar recursos."); return; }
                acao = acao == Acao.Ligar ? Acao.Selecionar : Acao.Ligar;
                break;
            case Key.M: acao = acao == Acao.Mover ? Acao.Selecionar : Acao.Mover; break;
            case Key.Delete:
            case Key.Backspace:
                var erro = Fazenda.Remover(m.Id);
                if (erro == null) selecionada = null;
                Confirmar(erro);
                break;
            case Key.P: Confirmar(Fazenda.Alternar(m.Id)); break;
            case Key.U: Confirmar(Fazenda.Melhorar(m.Id)); break;
        }
        AtualizarInterface();
    }

    static bool TemSaida(Maquina m) => m.Tipo is Tipo.Bomba or Tipo.Estufa or Tipo.Cozinha or Tipo.Oficina;

    public void Avancar(float dt)
    {
        if (!Ativa) return;
        bool avisando = duracaoAviso > 0;
        duracaoAviso -= dt;
        double tempoAnterior = Fazenda.Tempo;
        int etapa = Fazenda.Etapa;
        if (Velocidade > 0 && dt > 0) Fazenda.Avancar(dt * Velocidade);
        if (Fazenda.Etapa != etapa)
        {
            sons.Chamar();
            Avisar($"Objetivo {etapa + 1} concluído!   {recompensa.Text}", 5);
        }
        int hover = Editando ? mundo.Celula(camada.GetViewport().GetMousePosition()) : -1;
        int id = selecionada?.Id ?? -1;
        exterior.AtualizarColeta(Fazenda, Editando);
        horta.Atualizar(Fazenda, Editando, exterior.Modulo);
        mundo.Atualizar(Fazenda, Editando, hover, id, acao == Acao.Ligar ? id : -1,
            acao == Acao.Mover ? selecionada?.Tipo : compra);
        int zona = exterior.ExtratorProximo is {} maquinaLocal ? 8+(int)maquinaLocal : exterior.VistaExtracao ? 210 : exterior.NaBancada ? 7 : exterior.AlvoColeta is {} fonteLocal ? 1000+fonteLocal.Id : exterior.Modulo >= 0 ? 10+exterior.Modulo : exterior.NoDistribuidor ? 6 : exterior.NaTorre ? 5 : exterior.NoCeleiro ? 4 : exterior.NoPoco ? 1 : exterior.NaEstufa ? 2 : exterior.Dentro ? 3 : 0;
        if (Fazenda.Tempo != tempoAnterior || avisando && duracaoAviso <= 0 || zona != zonaAnterior)
            AtualizarInterface();
        zonaAnterior = zona;
    }

    int zonaAnterior;
    const string Creme = "fff2d5", Ouro = "ffd38a", Claro = "cce3d7", Verde = "a7e8b1";
    readonly Font fonte = new SystemFont { FontNames = ["Avenir Next", "Trebuchet MS", "DejaVu Sans"], FontWeight = 600 };
    readonly Font titulo = new SystemFont { FontNames = ["Georgia", "DejaVu Serif", "Times New Roman"], FontWeight = 700 };
    readonly Panel loja = new(), energia = new(), entregas = new(), detalhes = new(), pedido = new(), rodape = new();
    readonly Control comandos = new(), guia = new();
    readonly Button[] itens = new Button[Catalogo.Length];
    readonly Label[] precos = new Label[Catalogo.Length];
    readonly Label objetivo = new(), progresso = new(), recompensa = new(), saldo = new(), dica = new();
    readonly Label clima = new(), potencia = new(), reserva = new(), agua = new(), refeicoes = new(), brinquedos = new(), armazenados = new();
    readonly Label nome = new(), receita = new(), situacao = new(), estoque = new(), sugestao = new(), instrucao = new();
    readonly ProgressBar carga = new(), ciclo = new();
    readonly VBoxContainer saidas = new();
    readonly Button tempo = new(), acelerar = new(), passeio = new(), ligar = new(), pausar = new(), mover = new(), remover = new(), melhorar = new();

    static StyleBoxFlat Caixa(string cor, string borda, int raio = 10)
    {
        var estilo = new StyleBoxFlat { BgColor = new Color(cor), BorderColor = new Color(borda) };
        estilo.SetBorderWidthAll(1);
        estilo.SetCornerRadiusAll(raio);
        return estilo;
    }

    void Painel(Panel painel, string id, int largura, int altura)
    {
        painel.Name = id;
        painel.Size = new(largura, altura);
        var fundo = Caixa("102e2bf5", "87ab92ae", 15);
        fundo.ShadowColor = new Color("0c282746");
        fundo.ShadowSize = 5;
        painel.AddThemeStyleboxOverride("panel", fundo);
        camada.AddChild(painel);
    }

    void Texto(Control pai, Label linha, int x, int y, int largura, int altura, int tamanho, string cor = Creme,
        HorizontalAlignment alinhamento = HorizontalAlignment.Left, string texto = "")
    {
        linha.Position = new(x, y);
        linha.Size = new(largura, altura);
        linha.ClipText = true;
        linha.Text = texto;
        linha.VerticalAlignment = VerticalAlignment.Center;
        linha.HorizontalAlignment = alinhamento;
        linha.AddThemeFontOverride("font", tamanho >= 21 ? titulo : fonte);
        linha.AddThemeFontSizeOverride("font_size", tamanho);
        linha.AddThemeColorOverride("font_color", new Color(cor));
        pai.AddChild(linha);
    }

    void Botao(Control pai, Button botao, string id, string texto, int x, int y, int largura, int altura, Action executar, int tamanho = 15)
    {
        botao.Name = id;
        botao.Position = new(x, y);
        botao.Size = new(largura, altura);
        botao.Text = texto;
        botao.MouseDefaultCursorShape = Control.CursorShape.PointingHand;
        botao.FocusMode = Control.FocusModeEnum.None;
        botao.AddThemeFontOverride("font", fonte);
        botao.AddThemeFontSizeOverride("font_size", tamanho);
        botao.AddThemeStyleboxOverride("normal", Caixa("214640", "618379"));
        botao.AddThemeStyleboxOverride("hover", Caixa("37635a", "fbd694"));
        botao.AddThemeStyleboxOverride("pressed", Caixa("f6c676", "ffe2a4"));
        botao.AddThemeStyleboxOverride("hover_pressed", Caixa("ffdb96", "ffe2a4"));
        botao.AddThemeStyleboxOverride("disabled", Caixa("1c3936", "34534b"));
        botao.AddThemeColorOverride("font_color", new Color(Creme));
        botao.AddThemeColorOverride("font_hover_color", new Color(Creme));
        botao.AddThemeColorOverride("font_pressed_color", new Color("153b32"));
        botao.AddThemeColorOverride("font_hover_pressed_color", new Color("153b32"));
        botao.AddThemeColorOverride("font_disabled_color", new Color("a1b7b0"));
        botao.Pressed += executar;
        pai.AddChild(botao);
    }

    static void Barra(Control pai, ProgressBar barra, int y, string cor)
    {
        barra.Position = new(16, y);
        barra.ShowPercentage = false;
        barra.MaxValue = 1;
        barra.AddThemeFontSizeOverride("font_size", 1);
        barra.AddThemeStyleboxOverride("background", Caixa("35554f", "35554f", 4));
        barra.AddThemeStyleboxOverride("fill", Caixa(cor, cor, 4));
        pai.AddChild(barra);
        barra.Size = new(190, 8);
    }

    void MontarInterface()
    {
        Painel(pedido, "Pedido", 784, 80);
        Texto(pedido, objetivo, 20, 8, 380, 34, 23);
        Texto(pedido, recompensa, 20, 41, 380, 28, 16, Ouro);
        Texto(pedido, progresso, 405, 6, 359, 68, 17, Verde, HorizontalAlignment.Right);

        Painel(loja, "Loja", 222, 426);
        Texto(loja, new(), 15, 12, 92, 32, 23, texto: "Loja");
        Texto(loja, saldo, 88, 12, 119, 32, 17, Ouro, HorizontalAlignment.Right);
        for (int i = 0; i < Catalogo.Length; i++)
        {
            Tipo tipo = Catalogo[i];
            Button item = itens[i] = new();
            Botao(loja, item, tipo.ToString(), $"   {i + 1}    {Fazenda.Nome(tipo)}", 12, 56 + i * 60, 198, 52, () => Escolher(tipo), 17);
            item.Alignment = HorizontalAlignment.Left;
            Texto(item, precos[i] = new(), 123, 0, 60, 52, 16, Ouro, HorizontalAlignment.Right);
            item.ToggleMode = true;
            item.TooltipText = Fazenda.Receita(tipo);
        }

        Painel(energia, "Energia", 222, 184);
        Texto(energia, new(), 16, 11, 190, 32, 22, texto: "Energia");
        Texto(energia, clima, 16, 46, 190, 24, 16, Ouro);
        Texto(energia, potencia, 16, 71, 190, 47, 16, Claro);
        Texto(energia, reserva, 16, 122, 190, 24, 16);
        Barra(energia, carga, 155, Ouro);

        Painel(entregas, "Entregas", 222, 145);
        Texto(entregas, new(), 16, 10, 190, 32, 22, texto: "Entregas");
        Texto(entregas, agua, 16, 40, 190, 24, 16, "a3e0ff");
        Texto(entregas, refeicoes, 16, 64, 190, 24, 16, "ffb593");
        Texto(entregas, brinquedos, 16, 88, 190, 24, 16, "d8baff");
        Texto(entregas, armazenados, 16, 112, 190, 24, 16, Ouro);

        Painel(detalhes, "Detalhes", 222, 465);
        detalhes.AddChild(guia);
        detalhes.AddChild(comandos);
        Texto(detalhes, nome, 16, 13, 190, 32, 22);
        Texto(guia, instrucao, 16, 49, 190, 72, 17, Ouro);
        instrucao.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        Texto(guia, new(), 16, 142, 190, 23, 14, Verde, texto: "PRÓXIMO PASSO");
        Texto(guia, sugestao, 16, 166, 190, 92, 17);
        sugestao.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        Texto(guia, new(), 16, 284, 190, 23, 14, Verde, texto: "COMO CONSTRUIR");
        Texto(guia, new(), 16, 312, 190, 134, 15, Claro,
            texto: "Clique para selecionar.\nL   Ligar ao destino\nM   Mover uma peça\n\nA energia chega a todas\nas máquinas sem tubos.");

        Texto(comandos, receita, 16, 45, 190, 45, 15, Claro);
        receita.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        Texto(comandos, situacao, 16, 90, 190, 25, 17, Ouro);
        Texto(comandos, estoque, 16, 117, 190, 24, 15);
        Barra(comandos, ciclo, 148, Verde);
        Botao(comandos, ligar, "Ligar", "L   Ligar", 12, 169, 198, 36, () => Tecla(Key.L));
        Botao(comandos, mover, "Mover", "M  Mover", 12, 211, 96, 34, () => Tecla(Key.M));
        Botao(comandos, pausar, "Pausar", "", 114, 211, 96, 34, () => Tecla(Key.P));
        Botao(comandos, melhorar, "Melhorar", "", 12, 251, 198, 34, () => Tecla(Key.U));
        Botao(comandos, remover, "Remover", "", 12, 291, 198, 34, () => Tecla(Key.Delete));
        mover.ToggleMode = ligar.ToggleMode = true;
        var rolagem = new ScrollContainer
        {
            Position = new(12, 337),
            Size = new(198, 118),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
        };
        comandos.AddChild(rolagem);
        rolagem.AddChild(saidas);
        saidas.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;

        Painel(rodape, "Controles", 1252, 56);
        Texto(rodape, dica, 16, 3, 772, 50, 16);
        dica.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        Botao(rodape, tempo, "Tempo", "", 800, 9, 154, 38, () => Tecla(Key.Space));
        Botao(rodape, acelerar, "Ritmo", "", 962, 9, 80, 38, () => Tecla(Key.R));
        Botao(rodape, passeio, "Passeio", "", 1050, 9, 107, 38, () => Tecla(Key.B));
        Texto(rodape, new(), 1165, 8, 80, 40, 14, Claro, HorizontalAlignment.Center, "Esc  Menu");
        tempo.ToggleMode = acelerar.ToggleMode = true;
        MontarBolsa();
        MontarTorre();
        MontarLogistica();
        camada.GetViewport().SizeChanged += Posicionar;
        Posicionar();
    }

    void Posicionar()
    {
        var area = camada.GetViewport().GetVisibleRect().Size;
        mochila.Position = (area - mochila.Size) / 2;
        torre.Position = (area - torre.Size) / 2;
        float topo = (area.Y - 720) / 2 + 14;
        loja.Position = new(14, topo);
        energia.Position = new(14, topo + 438);
        entregas.Position = new(area.X - 236, topo);
        detalhes.Position = new(area.X - 236, topo + 157);
        pedido.Position = new((area.X - pedido.Size.X) / 2, 14);
        rodape.Position = new((area.X - rodape.Size.X) / 2, area.Y - 70);
    }

    void ListarSaidas()
    {
        foreach (Node filho in saidas.GetChildren())
        {
            saidas.RemoveChild(filho);
            filho.QueueFree();
        }
        if (selecionada is not { } m || !TemSaida(m)) return;
        foreach (var tubo in Fazenda.Ligacoes)
        {
            if (tubo.Origem != m.Id) continue;
            int id = tubo.Destino;
            var destino = Fazenda.Maquinas.Find(d => d.Id == id)!;
            var linha = new Control { CustomMinimumSize = new(0, 53) };
            saidas.AddChild(linha);
            Texto(linha, new(), 4, 0, 175, 22, 14, Verde, texto: $"Para {Fazenda.Nome(destino.Tipo)} #{id}");
            var prioridade = new Button { ToggleMode = true };
            Botao(linha, prioridade, $"Priorizar{id}", tubo.Prioritaria ? "Prioritário" : "Priorizar",
                0, 23, 90, 29, () => Confirmar(Fazenda.Priorizar(m.Id, id)), 14);
            prioridade.SetPressedNoSignal(tubo.Prioritaria);
            prioridade.TooltipText = "Atender primeiro. Clique de novo para voltar ao rodízio.";
            Botao(linha, new(), $"Desligar{id}", "Desligar", 94, 23, 82, 29,
                () => Confirmar(Fazenda.Desligar(m.Id, id)), 14);
        }
        if (saidas.GetChildCount() == 0)
        {
            var vazio = new Label { CustomMinimumSize = new(0, 72) };
            Texto(saidas, vazio, 0, 0, 190, 72, 15, Verde, texto: "Sem saídas ligadas.\nUse L e escolha o destino.");
        }
    }

    void PainelDoCeleiro()
    {
        var c = Fazenda.Celeiro;
        var h = Fazenda.Horta;
        bool pronta = h.Etapa == MontagemRural.Completa;
        objetivo.Text = $"Celeiro    /    {c.Estoque} de {Celeiro.Capacidade} brotos";
        recompensa.Text = !c.Automatico ? "Distribuição pausada" :
            c.Estoque == 0 ? "Aguardando brotos" :
            Fazenda.ProximaEntrega() is { } m ? $"Enviando para {m.Tipo}" : "Sem máquina livre • B   Grade";
        progresso.Text = $"Entregues    ·    Cozinha {c.ParaCozinha}    ·    Oficina {c.ParaOficina}\n" +
            (!pronta ? "Monte o poço e a estufa" : h.EnviarRede ? "Estufa → Celeiro" : "Estufa → Venda automática");
        if (duracaoAviso <= 0)
            dica.Text = $"E   {(c.Automatico ? "Pausar" : "Retomar")} distribuição      " +
                (pronta ? $"Q   {(h.EnviarRede ? "Vender próximos brotos" : "Enviar ao celeiro")}" : "9   Poço") +
                "      0   Estufa";
    }

    void PainelDaHorta()
    {
        var h = Fazenda.Horta;
        bool noPoco = exterior.NoPoco, naEstufa = exterior.NaEstufa;
        bool montarPoco = h.Etapa < MontagemRural.Aspersores;
        bool pronta = h.Etapa == MontagemRural.Completa;
        string etapa = h.Etapa switch
        {
            MontagemRural.Bomba => "Instalar a bomba",
            MontagemRural.Painel => "Montar o painel solar",
            MontagemRural.Tubo => "Ligar o tubo à estufa",
            MontagemRural.Aspersores => "Instalar os aspersores",
            MontagemRural.Coletor => "Instalar o coletor automático",
            _ => ""
        };
        string poco = !h.BombaLigada ? "Bomba desligada" : Fazenda.Chuva ? "Chuva • sem sol" :
            h.Agua == Irrigacao.Capacidade ? "Tanque cheio" :
            h.Transporte < Irrigacao.Bombeamento ? "Bombeando" : "Água em trânsito";
        string plantio = !h.CultivoLigado ? "Cultivo pausado" : h.Cultivo == 0 ? "Aguardando água" :
            h.Cultivo < Irrigacao.Rega ? "Irrigando" : h.Cultivo < Irrigacao.Crescimento ? "Crescendo" :
            h.Cultivo < Irrigacao.Ciclo ? "Colhendo" : "Celeiro cheio";
        objetivo.Text = pronta ? $"Estufa    /    {plantio}" : $"Primeira colheita    ·    {(int)h.Etapa+1}/5";
        recompensa.Text = pronta ? $"{poco}    ·    Reserva {h.Agua}/{Irrigacao.Capacidade}" :
            $"{(montarPoco ? "Poço" : "Estufa")}    /    {etapa}";
        progresso.Text = pronta ?
            $"{h.Colheitas} colheitas    ·    {Fazenda.Creditos} créditos\n{(h.EnviarRede ? $"3   Celeiro   •   {Fazenda.Celeiro.Estoque}/{Celeiro.Capacidade} brotos" : "Venda automática   •   +1 por broto")}" :
            "Kit de montagem gratuito\n9   Poço    0   Estufa    H   Bancada";
        if (duracaoAviso > 0) return;
        if (!pronta && (montarPoco ? noPoco : naEstufa))
            dica.Text = $"E    {etapa}      •      Tab   Ocultar";
        else if (naEstufa && montarPoco)
            dica.Text = "Estufa sem água.   •   Primeiro monte o poço com 9 e E.     T   Torre";
        else if (noPoco && !pronta)
            dica.Text = $"E   {(h.BombaLigada ? "Desligar" : "Ligar")} bomba     0   Montar estufa     T   Torre";
        else if (!pronta)
            dica.Text = montarPoco ? "9   Poço     H   Coleta e bancada     I   Inventário     M   Extração" :
                "Siga o tubo até a estufa perto do moinho ou use 0.   •   Tab   Ocultar";
        else if (noPoco)
            dica.Text = $"E   {(h.BombaLigada ? "Desligar" : "Ligar")} bomba     0   Estufa     Tab   Ocultar";
        else if (naEstufa)
            dica.Text = $"E   {(h.CultivoLigado ? "Pausar" : "Retomar")} cultivo      Q   {(h.EnviarRede ? "Vender brotos" : "Enviar ao celeiro")}      G   Expandir      3   Celeiro";
        else
            dica.Text = "H   Bancada    I   Inventário    G   Logística    J   Estufas    M   Extração    T   Torre";
    }

    void AtualizarInterface()
    {
        var f = Fazenda;
        if (mochila.Visible) { AtualizarBolsa(); return; }
        if (torre.Visible) { AtualizarTorre(); return; }
        objetivo.Text = f.Concluida ? f.Objetivo : $"{f.Etapa + 1:00}   {f.Objetivo}";
        progresso.Text = f.Progresso;
        recompensa.Text = f.Recompensa;
        tempo.Text = Velocidade == 0 ? "Espaço   Retomar" : "Espaço   Pausar";
        tempo.SetPressedNoSignal(Velocidade == 0);
        acelerar.Text = $"R   {ritmo}×";
        acelerar.SetPressedNoSignal(ritmo == 3);
        if (duracaoAviso <= 0)
            dica.Text = !Editando && exterior.Dentro ? "WASD   Andar     Arco   Sala dos Mochis     Porta verde   Fazenda     F   Bolinha     Tab   Ocultar" :
                !Editando ? "WASD   Andar    1–4   Fazenda    5   Rede    6   Mochis    7   Casa    8   Varanda    Tab   Ocultar" :
                acao == Acao.Ligar ? "Clique no destino em verde.   •   Botão direito cancela." :
                acao == Acao.Mover ? "Clique num espaço livre para mover a peça com seus tubos.   •   Botão direito cancela." :
                compra is Tipo t ? $"Clique num espaço livre para instalar {Fazenda.Nome(t)}.   •   Botão direito cancela." :
                f.Dica;
        if (!Editando)
        {
            if (exterior.VistaExtracao || exterior.ExtratorProximo != null || exterior.NaBancada || exterior.AlvoColeta != null) PainelColeta();
            else if (exterior.Modulo >= 0)
            {
                var modulo=f.Linha.Modulos[exterior.Modulo];
                objetivo.Text=$"Estufa {exterior.Modulo+2}   /   Ala oeste";
                recompensa.Text=modulo.PausaLocal ? "Pausa local" : !f.Horta.CultivoLigado ? "Cultivo geral pausado" :
                    modulo.Cultivo==Irrigacao.Ciclo ? "Aguardando espaço" : modulo.Cultivo==0 ? "Aguardando água" : "Cultivando";
                progresso.Text=$"Reserva   {modulo.Agua}/3 águas\nCiclo   {modulo.Cultivo/Irrigacao.Ciclo:0%}";
                if (duracaoAviso<=0) dica.Text=$"E   {(modulo.PausaLocal ? "Retomar" : "Pausar")} esta estufa      G   Logística      0   Estufa principal";
            }
            else if (exterior.NoDistribuidor)
            {
                objetivo.Text="Distribuidor";
                recompensa.Text=$"{f.Linha.Modo}    ·    {f.Central.Efetiva()}";
                progresso.Text=$"{f.Linha.EmTransito.Count} a caminho do celeiro\n{f.Celeiro.Estoque} brotos no estoque";
                if (duracaoAviso <= 0) dica.Text="E   Abrir logística     J   Estufas     T   Torre";
            }
            else if (exterior.NaTorre) PainelDoMoinho();
            else if (exterior.NoCeleiro) PainelDoCeleiro();
            else if (!exterior.Dentro) PainelDaHorta();
            return;
        }

        saldo.Text = $"{f.Creditos} créditos";
        for (int i = 0; i < Catalogo.Length; i++)
        {
            Tipo tipo = Catalogo[i];
            var item = itens[i];
            item.Disabled = !f.Liberada(tipo);
            precos[i].Text = item.Disabled ? "bloq." : $"{Fazenda.Custo(tipo)} cr";
            precos[i].AddThemeColorOverride("font_color", new Color(item.Disabled ? "a1b7b0" : compra == tipo ? "153b32" : Ouro));
            item.SetPressedNoSignal(compra == tipo);
        }
        clima.Text = f.Chuva ? "Chuva" : "Sol";
        potencia.Text = $"Geração    {f.Geracao:0}/s\nDemanda   {f.Consumo:0}/s";
        reserva.Text = f.Capacidade == 0 ? "Sem reserva" : $"Reserva   {f.Energia:0}/{f.Capacidade:0}";
        carga.Value = f.Capacidade > 0 ? f.Energia / f.Capacidade : 0;
        agua.Text = $"Água    {f.Agua}";
        refeicoes.Text = $"Rações    {f.Refeicoes}";
        armazenados.Text = $"Celeiro    {f.Celeiro.Estoque}/{Celeiro.Capacidade} brotos";
        brinquedos.Text = $"Brinquedos    {f.Brinquedos}";

        comandos.Visible = selecionada != null;
        guia.Visible = !comandos.Visible;
        if (selecionada is not { } m)
        {
            nome.Text = compra is Tipo tipo ? Fazenda.Nome(tipo) : "Construção";
            instrucao.Text = compra is Tipo alvo ? Fazenda.Receita(alvo) : "Escolha uma máquina na loja.";
            sugestao.Text = f.Dica;
            return;
        }
        bool abrigo = m.Tipo == Tipo.Abrigo;
        nome.Text = $"{Fazenda.Nome(m.Tipo)} #{m.Id}";
        receita.Text = (m.Nivel > 1 ? $"{m.Nivel}×   " : "") + Fazenda.Receita(m.Tipo);
        situacao.Text = f.Situacao(m);
        estoque.Text = f.Estoque(m);
        ciclo.Visible = TemSaida(m);
        ciclo.Value = m.Progresso;
        ligar.Visible = TemSaida(m);
        ligar.SetPressedNoSignal(acao == Acao.Ligar);
        mover.SetPressedNoSignal(acao == Acao.Mover);
        pausar.Visible = remover.Visible = !abrigo;
        pausar.Text = m.Ativa ? "P  Pausar" : "P  Ativar";
        int custoMelhoria = f.CustoMelhoria(m);
        melhorar.Visible = !abrigo;
        melhorar.Disabled = custoMelhoria == 0;
        melhorar.Text = custoMelhoria > 0 ? $"U   Melhorar   ·   {custoMelhoria} cr" :
            m.Nivel == 1 ? "Melhoria bloqueada" : "Nível máximo";
        melhorar.TooltipText = "O nível multiplica a produção, o consumo e a capacidade de armazenamento de energia.";
        remover.Text = $"Del   Remover   +{m.Nivel * Fazenda.Custo(m.Tipo)} cr";
    }
}
