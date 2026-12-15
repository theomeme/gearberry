using Godot;

// A interface lê o estado da simulação. Tab deixa o enquadramento livre para o devlog.
public partial class Painel : Control
{
    protected static readonly Color Tinta = new("203c37"), Papel = new("fffae9"), Sol = new("ffd067");
    protected static readonly Color Fundo = new("183630f2"), Sombra = new("1c251f38");
    private readonly SystemFont _fonte = new()
    {
        FontNames = new[] { "Avenir Next", "Trebuchet MS", "Arial" },
        FontWeight = 700
    };
    private Lanche _lanche = null!;
    private Esteira.Piso _piso;
    private bool _tubo = true;
    private int _versao = 2;
    private float _aviso;
    private record struct Estado(int Comeu, bool Ligado, bool Bloqueado, bool Cheia,
        bool Mastigando, bool Chamado, bool Movendo, bool Aviso, Input.MouseModeEnum Mouse);
    private Estado? _ultimoEstado;
    private string _mensagem = "";
    private bool _priorizarMensagem;

    public void Informar(string mensagem)
    {
        _mensagem = mensagem;
        _priorizarMensagem = true;
        _aviso = 2;
        QueueRedraw();
    }

    public void Atualizar(Lanche lanche, Alimentador alimentador, float dt)
    {
        _lanche = lanche;
        var piso = alimentador.Esteira.Cobertura;
        bool mudouPiso = piso != _piso || _versao != alimentador.Versao;
        _versao = alimentador.Versao;
        _tubo = alimentador.UsaTubo;
        _piso = piso;
        if (mudouPiso && !_priorizarMensagem)
        {
            _mensagem = _versao == 5 ? "V5 · Sua fazenda" : _versao == 4 ? "V4 · Tubo em altura" : _versao == 3 ? "V3 · Seu percurso" : _tubo ? "V2 · Tubo de vidro" : piso switch
            {
                Esteira.Piso.Vidro => "V1 · Esteira sob vidro",
                Esteira.Piso.Madeira => "V1 · Piso de madeira",
                _ => "V1 · Vão aberto"
            };
            _aviso = 1.55f;
        }
        _priorizarMensagem = false;
        _aviso -= dt;
        var atual = new Estado(lanche.Comeu, lanche.Ligado, lanche.Bloqueado, lanche.TigelaCheia,
            lanche.Mastigando > 0, lanche.Chamado, lanche.Movendo, _aviso > 0, Input.MouseMode);
        if (mudouPiso || _ultimoEstado != atual) QueueRedraw();
        _ultimoEstado = atual;
    }

    protected void Bloco(float x, float y, float w, float h, Color cor, int raio = 18)
    {
        var caixa = new StyleBoxFlat { BgColor = cor };
        caixa.SetCornerRadiusAll(raio);
        DrawStyleBox(caixa, new Rect2(x, y, w, h));
        caixa.Dispose();
    }

    protected void Texto(string s, float x, float y, int tamanho, Color cor, float largura = -1)
    {
        DrawString(_fonte, new Vector2(x, y), s, largura > 0 ? HorizontalAlignment.Center : HorizontalAlignment.Left,
            largura, tamanho, cor);
    }

    protected void Atalho(float x, float y, string tecla, string acao, bool destaque = false)
    {
        Bloco(x, y, 30, 30, destaque ? Tinta : new Color("436058"), 8);
        Texto(tecla, x, y + 21, 17, Papel, 30);
        Texto(acao, x + 40, y + 21, 17, destaque ? Tinta : Papel);
    }

    private void DesenharMaca(Vector2 p)
    {
        DrawLine(p + new Vector2(-1, -3), p + new Vector2(1, -19), new Color("673f2d"), 3, true);
        DrawCircle(p + new Vector2(-5, 2), 12, new Color("eb5043"), true, -1, true);
        DrawCircle(p + new Vector2(5, 2), 12, new Color("eb5043"), true, -1, true);
        DrawSetTransform(p + new Vector2(8, -15), -.5f, new Vector2(1, .52f));
        DrawCircle(Vector2.Zero, 8, new Color("539a44"), true, -1, true);
        DrawSetTransform(Vector2.Zero);
        DrawCircle(p + new Vector2(-8, -2), 3, new Color("ffb994"), true, -1, true);
    }

    public override void _Draw()
    {
        if (_lanche == null) return;
        var tela = GetViewportRect().Size;
        float centro = tela.X * .5f;
        bool fim = _lanche.Terminou;
        Bloco(24, 28, 264, 78, Sombra, 24);
        Bloco(24, 24, 264, 78, Papel, 24);
        DrawCircle(new(63, 63), 27, new Color("ffe3b7"), true, -1, true);
        DesenharMaca(new(63, 66));
        Texto(fim ? "Pingo está feliz!" : "Lanche do Pingo", 102, 58, 20, Tinta);
        for (int i = 0; i < Lanche.Meta; i++)
            Bloco(103 + i * 39, 73, 34, 9, i < _lanche.Comeu ? new Color("ed6044") : new Color("e1dfc9"), 4);
        Texto($"{_lanche.Comeu} / {Lanche.Meta}", 226, 83, 16, Tinta);

        string status = fim ? "Lanche completo" : !_lanche.Ligado ? (_tubo ? "Tubo parado" : "Esteira parada") :
            _lanche.Bloqueado ? "Tigela cheia" : _lanche.Mastigando > 0 ? "Nhac, nhac!" :
            _lanche.TigelaCheia ? "Maçã servida" : _tubo ? "Tubo ligado" : "Esteira ligada";
        float w = _fonte.GetStringSize(status, HorizontalAlignment.Left, -1, 16).X + 64;
        float x = tela.X - w - 24;
        Bloco(x, 24, w, 44, Fundo, 22);
        DrawCircle(new(x + 23, 46), 6, _lanche.Movendo || fim ? new Color("a5e778") : Sol, true, -1, true);
        Texto(status, x + 39, 52, 16, Papel);

        float y = tela.Y - 108;
        if (_aviso > 0 || _lanche.Bloqueado || fim)
        {
            string dica = _aviso > 0 ? _mensagem : fim ? "Pingo comeu as três maçãs!" :
                "Aguardando o Pingo comer";
            Bloco(centro - 157, y - 58, 314, 42, Papel, 21);
            Texto(dica, centro - 157, y - 30, 17, Tinta, 314);
        }
        if (fim)
        {
            Bloco(centro - 99, y, 198, 58, Fundo, 22);
            Bloco(centro - 94, y + 5, 188, 48, Sol, 17);
            Atalho(centro - 80, y + 14, "R", "Jogar de novo", true);
            Bloco(centro - 135, y + 65, 270, 32, Papel, 16);
            Texto(_versao == 5 ? "M  Máquinas    •    B  Tubos" : "B  Montar tubos     •     V  Versão", centro - 135, y + 87, 15, Tinta, 270);
            return;
        }
        float largura = _tubo && _versao != 5 ? 839 : 992;
        x = centro - largura / 2;
        Bloco(x, y + 4, largura, 62, Sombra, 22);
        Bloco(x, y, largura, 62, Fundo, 22);
        Bloco(x + 6, y + 6, 192, 50, Sol, 17);
        Atalho(x + 17, y + 16, "E", (_lanche.Ligado ? "Parar " : "Ligar ") + (_tubo ? "tubo" : "esteira"), true);
        Atalho(x + 216, y + 16, "F", _lanche.Chamado ? "Pingo vem!" : "Chamar Pingo");
        Atalho(x + 391, y + 16, "B", "Montar tubos");
        Atalho(x + 556, y + 16, "V", _versao switch { 5 => "V4 · Altura", 4 => "V3 · Planta", 3 => "V2 · Tubo", 2 => "V1 · Esteira", _ => "V5 · Montar" });
        if (_versao == 5) Atalho(x + 701, y + 16, "M", "Máquinas");
        if (!_tubo) Atalho(x + 701, y + 16, "G", "Trocar piso");
        Atalho(x + largura - 138, y + 16, "R", "Reiniciar");
        string ajuda = Input.MouseMode == Input.MouseModeEnum.Captured ? "Esc solta o mouse" : "Clique para olhar";
        Bloco(centro - 252, y + 68, 504, 30, new Color("fffae9ed"), 15);
        Texto($"WASD para andar     •     {ajuda}     •     Tab oculta o painel", centro - 250, y + 89, 15, Tinta, 500);
    }
}
