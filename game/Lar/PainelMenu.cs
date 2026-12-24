using Godot;
using System;

namespace Gearberry;

public partial class PainelMenu : Control
{
    readonly TextureRect fundo = Foto("Fundo"), proxima = Foto("Proxima");
    readonly Texture2D[] fotos = new Texture2D[7];
    int indice;
    float tempo;

    static TextureRect Foto(string nome) => new()
    {
        Name = nome,
        MouseFilter = MouseFilterEnum.Ignore,
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered
    };

    // O menu processa mesmo com a simulação pausada.
    public override void _Process(double delta)
    {
        if (!fundo.Visible || !IsVisibleInTree()) return;
        tempo += (float)delta;
        if (tempo >= 6)
        {
            tempo -= 6;
            indice = (indice + 1) % fotos.Length;
            fundo.Texture = fotos[indice];
            proxima.Texture = fotos[(indice + 1) % fotos.Length];
        }
        proxima.Modulate = new Color(1, 1, 1, Mathf.SmoothStep(5, 6, tempo));
    }

    readonly VBoxContainer botoes = new();
    Comandos? quadro;
    readonly Label aviso = new();
    readonly TextureRect sombra = new() { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize };
    // O número fica só em project.godot. O menu, as janelas e o painel F3 leem dali.
    public static string Versao => ProjectSettings.GetSetting("gearberry/versao").AsString();
    readonly Label versao = new() { Text = $"{Versao}   •   DEMO" };
    readonly Font serifada = new SystemFont { FontNames = ["Georgia", "DejaVu Serif", "Times New Roman"], FontWeight = 700 };
    readonly Font fonte = new SystemFont { FontNames = ["Avenir Next", "Trebuchet MS", "DejaVu Sans"], FontWeight = 600 };

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        // O nome traz a versão em que a foto foi tirada.
        string[] vistas = ["v0.30-entrada", "v0.32-feira", "v0.30-galpao", "v0.30-mochis", "v0.32-lago", "v0.30-campo", "v0.30-moinho"];
        for (int i = 0; i < vistas.Length; i++)
            fotos[i] = GD.Load<Texture2D>($"res://Capas/{vistas[i]}.png");
        foreach (var foto in new[] { fundo, proxima })
        {
            AddChild(foto);
            foto.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        }
        fundo.Texture = fotos[0];
        proxima.Texture = fotos[1];
        proxima.Modulate = Colors.Transparent;
        AddChild(sombra);
        sombra.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var centro = new CenterContainer();
        AddChild(centro);
        centro.SetAnchorsAndOffsetsPreset(LayoutPreset.LeftWide);
        centro.OffsetLeft = 40;
        centro.OffsetRight = 540;
        centro.AddChild(botoes);
        botoes.AddThemeConstantOverride("separation", 10);
        AddChild(versao);
        versao.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomLeft);
        versao.Position = new(32, Size.Y - 50);
        Estilo(versao, 15, "f2dfbda8");
        AddChild(aviso);
        aviso.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomLeft);
        aviso.HorizontalAlignment = HorizontalAlignment.Center;
        aviso.Position = new(40, Size.Y - 79);
        aviso.Size = new(500, 34);
        Estilo(aviso, 18, "ffe3a3");
    }

    public void Limpar(bool capa)
    {
        foreach (Node filho in botoes.GetChildren())
        {
            botoes.RemoveChild(filho);
            filho.QueueFree();
        }
        quadro?.QueueFree();
        quadro = null;
        fundo.Visible = proxima.Visible = versao.Visible = capa;
        aviso.Text = "";
        sombra.Texture = new GradientTexture2D
        {
            Width = 512,
            Height = 1,
            Gradient = new Gradient
            {
                Offsets = [0, .26f, .56f, 1],
                Colors = [new("0c2827fc"), new("102d2bee"), new(capa ? "102d2b28" : "102d2b80"), new(capa ? "102d2b00" : "102d2b50")]
            }
        };
    }

    // O quadro ocupa o lado livre, à direita dos botões.
    public void Quadro()
    {
        AddChild(quadro = new(fonte, serifada));
        quadro.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterRight, LayoutPresetMode.KeepSize, 24);
    }

    public void Avisar(string mensagem) => aviso.Text = mensagem;

    void Estilo(Label label, int tamanho, string cor)
    {
        label.AddThemeFontOverride("font", fonte);
        label.AddThemeFontSizeOverride("font_size", tamanho);
        label.AddThemeColorOverride("font_color", new Color(cor));
    }

    public void Texto(string texto)
    {
        var label = new Label { Text = texto, HorizontalAlignment = HorizontalAlignment.Center, CustomMinimumSize = new(0, 55) };
        Estilo(label, 18, "fff2d5");
        botoes.AddChild(label);
    }

    public void Titulo(string texto, bool principal = false)
    {
        var topo = new VBoxContainer { CustomMinimumSize = new(400, 0) };
        topo.AddThemeConstantOverride("separation", 0);
        botoes.AddChild(topo);
        topo.AddChild(new TextureRect { Texture = ArteMenu.Emblema(), SizeFlagsHorizontal = SizeFlags.ShrinkCenter });
        var titulo = new Label { Text = texto, HorizontalAlignment = HorizontalAlignment.Center };
        Estilo(titulo, principal ? 71 : 49, "fff1ce");
        titulo.AddThemeFontOverride("font", serifada);
        titulo.AddThemeColorOverride("font_shadow_color", new Color("091c1dcc"));
        titulo.AddThemeConstantOverride("shadow_offset_y", 4);
        topo.AddChild(titulo);
        if (principal)
        {
            var local = new Label { Text = "J A R D I M   S O L A R", HorizontalAlignment = HorizontalAlignment.Center };
            Estilo(local, 17, "f3c67d");
            topo.AddChild(local);
        }
        topo.AddChild(new Control { CustomMinimumSize = new(0, principal ? 12 : 18) });
    }

    static StyleBoxFlat Caixa(string fundo, string borda, int espessura = 1)
    {
        var caixa = new StyleBoxFlat
        {
            BgColor = new Color(fundo),
            BorderColor = new Color(borda),
            ContentMarginLeft = 22,
            ContentMarginRight = 50
        };
        caixa.SetBorderWidthAll(espessura);
        caixa.SetCornerRadiusAll(14);
        return caixa;
    }

    public void Botao(string texto, Action acao, bool principal = false, bool ativo = true, string nota = "")
    {
        var botao = new Button
        {
            Text = texto,
            Disabled = !ativo,
            CustomMinimumSize = new(336, 47),
            SizeFlagsHorizontal = SizeFlags.ShrinkCenter,
            MouseDefaultCursorShape = ativo ? CursorShape.PointingHand : CursorShape.Arrow,
            Icon = ArteMenu.Icone(texto),
            IconAlignment = HorizontalAlignment.Left,
            FocusMode = ativo ? FocusModeEnum.All : FocusModeEnum.None
        };
        botao.AddThemeFontOverride("font", fonte);
        botao.AddThemeFontSizeOverride("font_size", 21);
        botao.AddThemeStyleboxOverride("normal", principal ? Caixa("f6c676", "ffe2a4") : Caixa("214640ed", "8fa68b"));
        botao.AddThemeStyleboxOverride("hover", principal ? Caixa("ffda91", "fff0c4") : Caixa("37635a", "fbd694"));
        botao.AddThemeStyleboxOverride("pressed", principal ? Caixa("e8ac5e", "f8c77c") : Caixa("142f2a", "ebbc74"));
        botao.AddThemeStyleboxOverride("disabled", Caixa("1c3836ca", "54716a"));
        var foco = Caixa("00000000", "ffdf9f", 2);
        foco.SetExpandMarginAll(4);
        botao.AddThemeStyleboxOverride("focus", foco);
        foreach (string estado in new[] { "", "hover_", "pressed_", "focus_", "disabled_" })
        {
            Color tinta = new(!ativo ? "99afa6" : principal ? "1a3630" : "fff3d8");
            botao.AddThemeColorOverride("font_" + estado + "color", tinta);
            botao.AddThemeColorOverride(estado == "" ? "icon_normal_color" : "icon_" + estado + "color", tinta);
        }
        botao.Pressed += acao;
        botoes.AddChild(botao);
        if (nota != "")
        {
            var legenda = new Label { Text = nota, HorizontalAlignment = HorizontalAlignment.Center, CustomMinimumSize = new(0, 34) };
            Estilo(legenda, 15, "d8e5da");
            botoes.AddChild(legenda);
        }
        if (principal) botao.GrabFocus();
    }

    static StyleBoxFlat Trilho(string cor)
    {
        var estilo = new StyleBoxFlat { BgColor = new Color(cor), ContentMarginTop = 4, ContentMarginBottom = 4 };
        estilo.SetCornerRadiusAll(4);
        return estilo;
    }

    public void Ajuste(string nome, int valor, int minimo, int maximo, Action<int> aplicar)
    {
        var ajuste = new VBoxContainer { CustomMinimumSize = new(336, 62), SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
        var linha = new HBoxContainer();
        var legenda = new Label { Text = nome, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var numero = new Label { Text = $"{valor}%" };
        Estilo(legenda, 19, "fff2d5");
        Estilo(numero, 19, "ffd187");
        linha.AddChild(legenda);
        linha.AddChild(numero);
        ajuste.AddChild(linha);
        var barra = new HSlider { MinValue = minimo, MaxValue = maximo, Step = 5, Value = valor, CustomMinimumSize = new(0, 24) };
        barra.AddThemeStyleboxOverride("slider", Trilho("42625c"));
        barra.AddThemeStyleboxOverride("grabber_area", Trilho("f6c676"));
        barra.AddThemeStyleboxOverride("grabber_area_highlight", Trilho("ffda91"));
        barra.ValueChanged += v => { aplicar((int)v); numero.Text = $"{v}%"; };
        ajuste.AddChild(barra);
        botoes.AddChild(ajuste);
    }
}
