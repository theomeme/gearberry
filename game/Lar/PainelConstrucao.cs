using Godot;
using System;
using System.Collections.Generic;

namespace Gearberry;

// Interface da câmera aérea. O meio da tela fica livre para o terreno.
public sealed partial class DemoSolar
{
    readonly Panel loja = new(), saldos = new(), detalhes = new(), pedido = new(), rodape = new(), abas = new(), guia = new(), legenda = new(), faixaDica = new();
    readonly Label[] precos = new Label[Catalogo.Length];
    readonly Label objetivo = new(), progresso = new(), recompensa = new(), dica = new();
    readonly Label nome = new(), receita = new(), situacao = new(), estoque = new();
    readonly ProgressBar carga = new(), ciclo = new();
    readonly VBoxContainer saidas = new();
    readonly Button[] itens = new Button[Catalogo.Length];
    readonly Button tempo = new(), acelerar = new(), passeio = new(), ligar = new(), pausar = new(), mover = new(), remover = new(), melhorar = new();
    readonly List<(Panel Painel, Camada? Rede, bool Obras)> barras = new();
    readonly Button[] modos = new Button[5];
    readonly Label[] valores = new Label[6];
    readonly Label saida = new();
    TextureRect moeda = null!;
    Comandos comandos = null!;
    readonly Label[] legendas = [new(), new(), new()];
    readonly Panel[] amostras = new Panel[3];
    const string Creme = "fff2d5", Ouro = "ffd38a", Claro = "cce3d7", Verde = "a7e8b1", Coral = "ff9e83";
    readonly Font fonte = new SystemFont { FontNames = ["Avenir Next", "Trebuchet MS", "DejaVu Sans"], FontWeight = 600 };
    readonly Font titulo = new SystemFont { FontNames = ["Georgia", "DejaVu Serif", "Times New Roman"], FontWeight = 700 };

    internal static StyleBoxFlat Caixa(string cor, string borda, int raio = 10)
    {
        var estilo = new StyleBoxFlat { BgColor = new Color(cor), BorderColor = new Color(borda) };
        estilo.SetBorderWidthAll(1);
        estilo.SetCornerRadiusAll(raio);
        return estilo;
    }

    void Painel(Panel painel, string id, int largura, int altura, Control? pai = null)
    {
        painel.Name = id;
        painel.Size = new(largura, altura);
        var fundo = Caixa("102e2bf0", "87ab928c", 15);
        fundo.ShadowColor = new Color("0c282746");
        fundo.ShadowSize = 5;
        painel.AddThemeStyleboxOverride("panel", fundo);
        if (pai == null) camada.AddChild(painel); else pai.AddChild(painel);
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

    static TextureRect Figura(Control pai, Texture2D? textura, float x, float y, float largura, float altura)
    {
        var figura = new TextureRect
        {
            Texture = textura, Position = new(x, y), Size = new(largura, altura), MouseFilter = Control.MouseFilterEnum.Ignore,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered
        };
        pai.AddChild(figura);
        figura.Size = new(largura, altura);
        return figura;
    }

    // Cartões da barra de baixo: figura, nome, custo ou atalho.
    const int LarguraCartao = 101, AlturaCartao = 88;
    Label Ficha(Panel barra, Button botao, int i, string id, string atalho, string texto, Texture2D? figura, Action executar, int largura = LarguraCartao, int inicio = 9)
    {
        Botao(barra, botao, id, "", inicio + i * (largura + 5), 8, largura, AlturaCartao, executar);
        bool foto = figura is ImageTexture;
        // Uma ficha estreita mostra o meio da foto.
        int lado = foto ? Math.Min(82, largura - 2) : 31;
        var quadro = Figura(botao, figura, (largura - lado) / 2, foto ? 2 : 13, lado, foto ? 50 : 31);
        if (foto)
        {
            quadro.Name = "Foto";
            quadro.TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps;
            quadro.StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered;
        }
        Texto(botao, new() { Name = "Atalho" }, 7, 3, 34, 20, 13, Verde, texto: atalho);
        Texto(botao, new() { Name = "Titulo" }, 2, 49, largura - 4, 19, 14, Creme, HorizontalAlignment.Center, texto);
        var extra = new Label();
        Texto(botao, extra, 2, 66, largura - 4, 18, 13, Ouro, HorizontalAlignment.Center);
        foreach (var filho in botao.GetChildren()) if (filho is Control c) c.MouseFilter = Control.MouseFilterEnum.Ignore;
        return extra;
    }

    static void Destacar(Button cartao, bool escolhido, bool ativo = true)
    {
        cartao.SetPressedNoSignal(escolhido);
        cartao.GetNode<Label>("Titulo").AddThemeColorOverride("font_color", new Color(escolhido ? "153b32" : ativo ? Creme : "a1b7b0"));
        cartao.GetNode<Label>("Atalho").AddThemeColorOverride("font_color", new Color(escolhido ? "153b32" : Verde));
    }

    Panel NovaBarra(string id, int cartoes, Camada? rede = null, bool obras = false)
    {
        var barra = new Panel();
        Painel(barra, id, 13 + cartoes * (LarguraCartao + 5), 104);
        barras.Add((barra, rede, obras));
        return barra;
    }

    readonly Queue<(ImageTexture Foto, Action<Node3D> Montar, float Tamanho, float Altura)> retratos = new();
    SubViewport? estudio;
    Camera3D? olho;
    Node3D? palco;

    // Cada figura é uma foto do modelo tridimensional que será construído.
    ImageTexture Retrato(Action<Node3D> montar, float tamanho, float altura = .62f)
    {
        var foto = new ImageTexture();
        retratos.Enqueue((foto, montar, tamanho, altura));
        return foto;
    }

    bool fotografando;

    void Fotos(bool ligar)
    {
        if (fotografando == ligar) return;
        fotografando = ligar;
        if (ligar) RenderingServer.FramePostDraw += Fotografar;
        else RenderingServer.FramePostDraw -= Fotografar;
    }

    // Uma foto por quadro, enquanto o menu está na tela. Um estúdio por ficha manteria a memória de vídeo de todos.
    void Fotografar()
    {
        if (estudio == null)
        {
            estudio = new() { Size = new(246, 150), OwnWorld3D = true, TransparentBg = true, Msaa3D = Viewport.Msaa.Msaa4X };
            camada.AddChild(estudio);
            estudio.AddChild(new DirectionalLight3D { RotationDegrees = new(-46, -34, 0), LightColor = new("ffecd0"), LightEnergy = 1.25f });
            olho = new()
            {
                Fov = 24, Environment = new() { BackgroundMode = Godot.Environment.BGMode.ClearColor,
                    AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new("e6efff"), AmbientLightEnergy = .72f }
            };
            estudio.AddChild(olho);
        }
        if (palco != null)
        {
            var imagem = estudio.GetTexture().GetImage();
            imagem.GenerateMipmaps();
            retratos.Dequeue().Foto.SetImage(imagem);
            palco.Free();
            palco = null;
        }
        if (!retratos.TryPeek(out var proximo))
        {
            Fotos(false);
            estudio.QueueFree();
            return;
        }
        palco = new();
        estudio.AddChild(palco);
        proximo.Montar(palco);
        olho!.LookAtFromPosition(new Vector3(2.7f, 2.9f, 3.9f) * proximo.Tamanho, new(0, proximo.Altura * proximo.Tamanho, 0));
        estudio.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
    }

    // Botão com figura à esquerda e a letra do atalho no canto.
    void Ilustrar(Button botao, string figura, string letra, int largura)
    {
        botao.Icon = Icones.Figura(figura);
        botao.AddThemeConstantOverride("icon_max_width", 17);
        botao.AddThemeConstantOverride("h_separation", 5);
        botao.Alignment = HorizontalAlignment.Left;
        foreach (string estado in new[] { "normal", "hover", "pressed", "hover_pressed" })
            botao.GetThemeStylebox(estado).ContentMarginLeft = 7;
        botao.AddThemeColorOverride("icon_pressed_color", new Color("153b32"));
        botao.AddThemeColorOverride("icon_hover_pressed_color", new Color("153b32"));
        var atalho = new Label { Name = "Atalho" };
        Texto(botao, atalho, largura - 20, 1, 16, 12, 10, Verde, HorizontalAlignment.Right, letra);
        atalho.MouseFilter = Control.MouseFilterEnum.Ignore;
    }

    void MontarInterface()
    {
        MontarEditorTubos();
        Painel(pedido, "Pedido", 324, 88);
        // O nome mais longo divide a linha com o prêmio.
        Texto(pedido, objetivo, 16, 6, 292, 30, 18);
        objetivo.AddThemeFontOverride("font", titulo);
        Texto(pedido, progresso, 16, 35, 296, 44, 14, Verde);
        Texto(pedido, recompensa, 252, 7, 58, 28, 15, Ouro, HorizontalAlignment.Right);
        moeda = Figura(pedido, Icones.Figura("creditos"), 244, 12, 18, 18);

        Painel(abas, "Abas", 429, 48);
        string[] teclas = ["B", "N", "P", "V", "L"], nomes = ["Grade", "Obras", "Água", "Coleta", "Esteiras"], figuras = ["grade", "obras", "tubos", "coleta", "linhas"];
        int[] larguras = [80, 79, 75, 82, 95];
        for (int i = 0, x = 7; i < 5; x += larguras[i++] + 1)
        {
            int modo = i;
            modos[i] = new Button { ToggleMode = true, TooltipText = $"{teclas[i]}   {nomes[i]}" };
            Botao(abas, modos[i], "Aba" + figuras[i], nomes[i], x, 6, larguras[i], 36, () => MudarCamada(modo), 14);
            Ilustrar(modos[i], figuras[i], teclas[i], larguras[i]);
        }

        Painel(saldos, "Recursos", 471, 62);
        string[] rotulos = ["Créditos", "Energia", "Água", "Rações", "Brinquedos", "Celeiro"], icones = ["creditos", "sol", "agua", "racao", "brinquedo", "celeiro"];
        for (int i = 0; i < 6; i++)
        {
            Figura(saldos, Icones.Figura(icones[i]), 10 + i * 76, 8, 21, 21).Name = "Figura" + i;
            Texto(saldos, valores[i] = new() { Name = rotulos[i] }, 35 + i * 76, 5, 54, 28, 16);
            Texto(saldos, new(), 4 + i * 76, 33, 76, 18, 12, Claro, HorizontalAlignment.Center, rotulos[i]);
        }
        Barra(saldos, carga, 52, Ouro);
        carga.Position = new(88, 52);
        carga.Size = new(60, 5);

        Painel(loja, "Loja", 13 + 6 * (LarguraCartao + 5), 104);
        for (int i = 0; i < Catalogo.Length; i++)
        {
            Tipo tipo = Catalogo[i];
            itens[i] = new() { ToggleMode = true, TooltipText = Fazenda.Receita(tipo) };
            precos[i] = Ficha(loja, itens[i], i, tipo.ToString(), $"{i + 1}", Fazenda.Nome(tipo), Retrato(p => mundo.Expor(tipo, p), 1), () => Escolher(tipo));
        }

        Painel(detalhes, "Detalhes", 226, 330);
        Texto(detalhes, nome, 16, 10, 196, 32, 22);
        Texto(detalhes, receita, 16, 40, 196, 46, 15, Claro);
        receita.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        Texto(detalhes, situacao, 16, 86, 196, 24, 16, Ouro);
        Texto(detalhes, estoque, 16, 109, 196, 24, 15);
        Barra(detalhes, ciclo, 138, Verde);
        ciclo.Size = new(194, 7);
        Botao(detalhes, ligar, "Ligar", "L   Ligar a um destino", 12, 156, 202, 36, () => Tecla(Key.L));
        Botao(detalhes, mover, "Mover", "M  Mover", 12, 197, 98, 34, () => Tecla(Key.M));
        Botao(detalhes, pausar, "Pausar", "", 116, 197, 98, 34, () => Tecla(Key.P));
        Botao(detalhes, melhorar, "Melhorar", "", 12, 236, 202, 34, () => Tecla(Key.U));
        Botao(detalhes, remover, "Remover", "", 12, 275, 202, 34, () => Tecla(Key.Delete));
        mover.ToggleMode = ligar.ToggleMode = true;
        saidas.Position = new(12, 319);
        saidas.Size = new(202, 0);
        detalhes.AddChild(saidas);

        Painel(rodape, "Controles", 283, 48);
        Botao(rodape, tempo, "Tempo", "", 7, 6, 122, 36, Pausar, 14);
        Botao(rodape, acelerar, "Ritmo", "", 134, 6, 48, 36, Acelerar, 14);
        Botao(rodape, passeio, "Passeio", "", 187, 6, 89, 36, Voltar, 14);
        tempo.ToggleMode = acelerar.ToggleMode = true;

        Painel(guia, "Camera", 283, 48);
        Texto(guia, new(), 14, 4, 260, 20, 13, Claro, texto: "WASD   Mover        Roda   Zoom");
        Texto(guia, saida, 14, 24, 260, 20, 13, Claro);

        Painel(legenda, "Legenda", 200, 84);
        for (int i = 0; i < 3; i++)
        {
            amostras[i] = new Panel { Position = new(14, 13 + i * 23), Size = new(22, 8) };
            legenda.AddChild(amostras[i]);
            Texto(legenda, legendas[i], 46, 6 + i * 23, 150, 22, 13, Claro);
        }

        Painel(faixaDica, "Dica", 400, 36);
        Texto(faixaDica, dica, 16, 0, 368, 36, 15);
        dica.HorizontalAlignment = HorizontalAlignment.Center;

        MontarFerramentas();
        MontarObra();
        MontarBarraObras();
        MontarHud();
        MontarBolsa();
        MontarFeira();
        MontarLoja();
        MontarTorre();
        MontarLogistica();
        MontarPesquisa();
        comandos = new(fonte, titulo) { Visible = false };
        camada.AddChild(comandos);
        Botao(comandos, new(), "FecharComandos", "F1   Fechar", 566, 14, 126, 36, () => AbrirComandos(false));
        var tela = camada.GetViewport();
        tela.SizeChanged += Posicionar;
        camada.TreeExiting += () =>
        {
            tela.SizeChanged -= Posicionar;
            Fotos(false);
        };
        Posicionar();
    }

    void Posicionar()
    {
        var area = camada.GetViewport().GetVisibleRect().Size;
        editorTubos.Size = mapaTubos.Size = area;
        obra.Position = new((area.X - obra.Size.X) / 2, area.Y - obra.Size.Y - 24);
        PosicionarHud(area);
        mochila.Position = (area - mochila.Size) / 2;
        quadro.Position = (area - quadro.Size) / 2;
        vitrine.Position = (area - vitrine.Size) / 2;
        torre.Position = (area - torre.Size) / 2;
        comandos.Position = (area - comandos.Size) / 2;
        pedido.Position = new(14, 14);
        saldos.Position = new(area.X - saldos.Size.X - 14, 14);
        abas.Position = new((338 + area.X - saldos.Size.X - 14 - abas.Size.X) / 2, 14);
        loja.Position = new((area.X - loja.Size.X) / 2, area.Y - 118);
        foreach (var (barra, _, _) in barras) barra.Position = new((area.X - barra.Size.X) / 2, area.Y - 118);
        rodape.Position = new(area.X - rodape.Size.X - 14, area.Y - 62);
        guia.Position = new(14, area.Y - 62);
        legenda.Position = new(14, area.Y - 154);
        detalhes.Position = new(area.X - detalhes.Size.X - 14, 90);
        PosicionarDica();
        if (vista.Ativa) Enquadrar();
    }

    // A dica ocupa só a largura do texto.
    void PosicionarDica()
    {
        var area = camada.GetViewport().GetVisibleRect().Size;
        float largura = Mathf.Min(area.X - 28, fonte.GetStringSize(dica.Text, fontSize: 15).X + 40);
        dica.Size = new(largura - 32, 36);
        faixaDica.Size = new(largura, 36);
        faixaDica.Position = new((area.X - largura) / 2, area.Y - 162);
    }

    void ListarSaidas()
    {
        foreach (Node filho in saidas.GetChildren())
        {
            saidas.RemoveChild(filho);
            filho.QueueFree();
        }
        int linhas = 0;
        if (selecionada is { } m && TemSaida(m))
            foreach (var tubo in Fazenda.Ligacoes)
            {
                if (tubo.Origem != m.Id) continue;
                linhas++;
                int id = tubo.Destino;
                var destino = Fazenda.Maquinas.Find(d => d.Id == id)!;
                var linha = new Control { CustomMinimumSize = new(202, 50) };
                saidas.AddChild(linha);
                Texto(linha, new(), 4, 0, 190, 20, 13, Verde, texto: $"Para {Fazenda.Nome(destino.Tipo)} #{id}");
                var prioridade = new Button { ToggleMode = true };
                Botao(linha, prioridade, $"Priorizar{id}", tubo.Prioritaria ? "Prioritário" : "Priorizar",
                    0, 21, 104, 27, () => Confirmar(Fazenda.Priorizar(m.Id, id), Mistura.Liga, m.Celula), 13);
                prioridade.SetPressedNoSignal(tubo.Prioritaria);
                prioridade.TooltipText = "Atender primeiro. Clique de novo para voltar ao rodízio.";
                Botao(linha, new(), $"Desligar{id}", "Desligar", 109, 21, 93, 27,
                    () => Confirmar(Fazenda.Desligar(m.Id, id), Mistura.Desliga, m.Celula), 13);
            }
        detalhes.Size = new(226, 322 + linhas * 54);
    }

    void AtualizarInterface()
    {
        var f = Fazenda;
        bool redes = editorTubos.Visible, obras = previa.Visible && vista.Ativa;
        pedido.Visible = abas.Visible = saldos.Visible = rodape.Visible = guia.Visible = faixaDica.Visible = vista.Ativa;
        loja.Visible = Editando;
        detalhes.Visible = Editando && selecionada != null;
        legenda.Visible = redes;
        foreach (var (barra, rede, deObras) in barras) barra.Visible = deObras ? obras : redes && mapaTubos.Camada == rede;
        obra.Visible = previa.Visible && !vista.Ativa;
        hud.Visible = !vista.Ativa && !previa.Visible && !ComPainel && !comandos.Visible;
        if (vista.Ativa) AtualizarAlto(redes, obras);
        if (redes) { mapaTubos.AtualizarResumo(); AtualizarFerramentas(); return; }
        if (previa.Visible) return;
        if (mochila.Visible) { AtualizarBolsa(); return; }
        if (quadro.Visible) { AtualizarFeira(); return; }
        if (vitrine.Visible) { AtualizarLoja(); return; }
        if (torre.Visible) { AtualizarTorre(); return; }
        if (!Editando) { AtualizarPasseio(); return; }
        if (duracaoAviso <= 0)
            Dizer(acao == Acao.Ligar ? "Clique no destino em verde.   •   Botão direito cancela" :
                acao == Acao.Mover ? "Clique num espaço livre para mover a peça com seus tubos.   •   Botão direito cancela" :
                compra is Tipo t ? $"{Fazenda.Nome(t)}: {Fazenda.Receita(t)}.   •   Clique num espaço livre para instalar" :
                f.Dica);
        for (int i = 0; i < Catalogo.Length; i++)
        {
            Tipo tipo = Catalogo[i];
            var item = itens[i];
            item.Disabled = !f.Liberada(tipo);
            item.Modulate = new Color(1, 1, 1, item.Disabled ? .55f : 1);
            precos[i].Text = item.Disabled ? "bloqueada" : $"{Fazenda.Custo(tipo)} cr";
            bool caro = !item.Disabled && f.Creditos < Fazenda.Custo(tipo);
            precos[i].AddThemeColorOverride("font_color", new Color(item.Disabled ? "a1b7b0" : compra == tipo ? caro ? "a33a20" : "153b32" : caro ? Coral : Ouro));
            Destacar(item, compra == tipo, !item.Disabled);
        }
        if (selecionada is not { } m) return;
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

    void Dizer(string texto, bool alerta = false)
    {
        dica.AddThemeColorOverride("font_color", new Color(alerta ? Ouro : Creme));
        if (dica.Text == texto) return;
        dica.Text = texto;
        PosicionarDica();
    }

    // Selo do modo, recursos e relógio valem para todas as camadas.
    void AtualizarAlto(bool redes, bool obras)
    {
        var f = Fazenda;
        int modo = obras ? 1 : !redes ? 0 : mapaTubos.Camada switch { Camada.Agua => 2, Camada.Coleta => 3, _ => 4 };
        for (int i = 0; i < modos.Length; i++)
        {
            modos[i].SetPressedNoSignal(i == modo);
            modos[i].GetNode<Label>("Atalho").AddThemeColorOverride("font_color", new Color(i == modo ? "153b32" : Verde));
        }
        recompensa.Visible = moeda.Visible = modo == 0 && !f.Concluida;
        saida.Text = $"E   Girar        F   Centralizar        Esc   {(modo == 0 ? "Menu" : "Voltar")}";
        progresso.AutowrapMode = modo == 0 ? TextServer.AutowrapMode.Off : TextServer.AutowrapMode.WordSmart;
        if (modo == 0)
        {
            objetivo.Text = f.Concluida ? f.Objetivo : $"{f.Etapa + 1:00}   {f.Objetivo}";
            progresso.Text = f.Progresso + (f.Concluida || f.Libera == "" ? "" : $"\nLibera {f.Libera}");
            recompensa.Text = $"+{f.Premio}";
            // A moeda encosta no valor e deixa o resto da linha para o nome do pedido.
            moeda.Position = new(288 - fonte.GetStringSize(recompensa.Text, fontSize: 15).X, 12);
        }
        else if (modo == 1 && Adereco(peca) != null)
        {
            var d = f.Decoracao;
            objetivo.Text = "Enfeites da fazenda";
            progresso.Text = $"{d.Postos.Count} no terreno   •   {d.Total - d.Postos.Count} no estoque\nO   Ir à loja da feira";
        }
        else if (modo == 1)
        {
            static string Contar(int n, string um, string varios) => $"{n} {(n == 1 ? um : varios)}";
            objetivo.Text = "Obras da fazenda";
            progresso.Text = $"{Contar(f.Linha.Total, "estufa", "estufas")}   •   {Contar(f.Industria.Maquinas.Count, "máquina", "máquinas")}\n" +
                $"{Contar(f.Industria.Galpoes.Count, "galpão", "galpões")}   •   {Contar(f.Industria.Lavouras.Count, "campo de trigo", "campos de trigo")}";
        }
        tempo.Text = Velocidade == 0 ? "Espaço  Retomar" : "Espaço  Pausar";
        tempo.SetPressedNoSignal(Velocidade == 0);
        acelerar.Text = $"{ritmo}×";
        acelerar.TooltipText = "R   Alternar a velocidade";
        acelerar.SetPressedNoSignal(ritmo == 3);
        passeio.Text = modo == 0 ? "B  Passear" : voltarAGrade ? "Esc  Grade" : "Esc  Passear";
        valores[0].Text = Resumir(f.Creditos);
        valores[0].AddThemeFontSizeOverride("font_size", valores[0].Text.Length > 5 ? 14 : 16);
        bool falta = f.Consumo > f.Geracao && f.Energia <= 0;
        valores[1].Text = $"{f.Geracao:0}/{f.Consumo:0}";
        valores[1].AddThemeColorOverride("font_color", new Color(falta ? Coral : Creme));
        valores[1].TooltipText = $"Geração {f.Geracao:0}/s   ·   Demanda {f.Consumo:0}/s   ·   " + (f.Capacidade > 0 ? $"Reserva {f.Energia:0}/{f.Capacidade:0}" : "Sem bateria");
        saldos.GetNode<TextureRect>("Figura1").Texture = Icones.Figura(f.Chuva ? "chuva" : "sol");
        carga.Visible = f.Capacidade > 0;
        carga.Value = f.Capacidade > 0 ? f.Energia / f.Capacidade : 0;
        valores[2].Text = f.Agua.ToString();
        valores[3].Text = f.Refeicoes.ToString();
        valores[4].Text = f.Brinquedos.ToString();
        valores[5].Text = $"{f.Celeiro.Estoque}/{Celeiro.Capacidade}";
    }
}
