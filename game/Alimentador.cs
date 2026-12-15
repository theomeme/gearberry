using Godot;

// Compartilha o depósito, a tigela e o estado da rodada entre os percursos.
public sealed class Alimentador
{
    public static readonly Vector3 Tigela = new(1.88f, 0, 0);
    public const float AlturaFruta = .451f;
    public bool Visivel { set => _base.Visible = value; }
    private readonly Formas _f;
    private readonly Node3D _base, _maca, _entrega, _alavanca;
    private readonly MeshInstance3D _luz;
    private readonly Node3D _motor, _boca, _tigela, _piso;
    private bool _posicionando;
    public Vector3 PosicaoDeposito => _motor.Position;
    public Vector3 PosicaoTigela => _tigela.Position;
    private readonly Tubo _tubo;
    public Esteira Esteira { get; }
    private Tubo? _montado;
    public int Versao { get; private set; }
    public bool UsaTubo => Versao != 1;
    private Tubo Ativo => Versao >= 3 ? _montado! : _tubo;
    public float Comprimento => Versao >= 3 ? Ativo.Caminho.AntesDaQueda : Lanche.Saida - Lanche.Entrada;
    public Vector3 Desviar(Vector3 pos) => UsaTubo && !_posicionando ? Ativo.Desviar(pos) : pos;

    public Alimentador(Node3D pai, Formas formas)
    {
        _f = formas;
        _base = _f.Grupo(pai, "Alimentador", Vector3.Zero);
        Varanda();
        _piso = _f.Grupo(_base, "Deck", Vector3.Zero);
        for (int i = 0; i < 17; i++)
            _f.Caixa(_piso, new(-3.2f + i * .4f, -.095f, 0), new(.391f, .19f, 1.64f),
                i % 2 == 0 ? "d99957" : "e3a566");
        _motor = _f.Grupo(_base, "Depósito", Vector3.Zero);
        _boca = _f.Grupo(_base, "Elevador", Vector3.Zero);
        _tigela = _f.Grupo(_base, "Tigela", Vector3.Zero);
        Motor();
        Saida();
        Elevador();
        Esteira = new Esteira(_base, formas);
        _tubo = new Tubo(_base, formas);
        _luz = _f.Bola(_motor, new(.03f, 1.31f, .626f), new(.185f, .185f, .075f), "ff6642");
        _alavanca = _f.Grupo(_motor, "Chave", Vector3.Zero);
        _f.Cilindro(_alavanca, new(0, .22f, 0), .07f, .45f, "354050");
        _f.Bola(_alavanca, new(0, .44f, 0), Vector3.One * .23f, "ff562f");
        _maca = _f.Grupo(_base, "Em trânsito", Vector3.Zero);
        _entrega = _f.Grupo(_base, "Na saída", Vector3.Zero);
        _f.Maca(_maca, Vector3.Zero);
        _f.Maca(_entrega, Vector3.Zero);
        Escolher(2);
    }

    public void Montar(Montagem montagem, int versao)
    {
        if (_montado != null)
        {
            _montado.Raiz.Visible = false;
            _montado.Raiz.QueueFree();
        }
        _montado = new Tubo(_base, _f, montagem);
        Escolher(versao);
        if (montagem.Maquinas is Instalacao m) Mover(m);
        _maca.Visible = _entrega.Visible = false;
        _luz.MaterialOverride = _f.Cor(montagem.Conectada ? "87fc64" : "ffbb30");
        _alavanca.Rotation = Vector3.Zero;
    }

    public void Escolher(int versao)
    {
        _posicionando = false;
        Versao = versao;
        _motor.Position = new(-2.55f, 0, 0);
        _motor.Rotation = _boca.Rotation = Vector3.Zero;
        _boca.Position = CaminhoTubo.Chao(Montagem.Origem);
        _tigela.Position = Tigela;
        _motor.Visible = _tigela.Visible = true;
        _piso.Visible = _boca.Visible = UsaTubo;
        bool tubo = UsaTubo;
        if (_montado != null) _montado.Raiz.Visible = versao >= 3;
        _tubo.Raiz.Visible = versao == 2;
        Esteira.Raiz.Visible = !tubo;
        _alavanca.Position = tubo ? new(.543f, .48f, .64f) : new(.645f, .48f, .28f);
        _maca.Scale = tubo ? Vector3.One : new(1, .77f, 1);
        _entrega.Scale = Vector3.One;
    }

    private void Mover(Instalacao m)
    {
        _motor.Position = CaminhoTubo.Chao(m.Deposito);
        _boca.Position = CaminhoTubo.Chao(m.Saida);
        _tigela.Position = CaminhoTubo.Chao(m.Tigela);
        Vector3 direcao = _boca.Position - _motor.Position;
        _motor.Rotation = _boca.Rotation = new(0, Mathf.Atan2(-direcao.Z, direcao.X), 0);
    }

    public void IniciarPosicionamento()
    {
        Escolher(5);
        _posicionando = true;
        if (_montado != null) _montado.Raiz.Visible = false;
        _maca.Visible = _entrega.Visible = false;
        _alavanca.Rotation = Vector3.Zero;
    }

    public void Prever(Instalacao m, bool mostrarTigela, bool valida)
    {
        Mover(m);
        _tigela.Visible = mostrarTigela;
        _luz.MaterialOverride = _f.Cor(valida ? "87fc64" : "ff5635");
    }

    private void Elevador()
    {
        _f.Caixa(_boca, new(-.20f, .18f, 0), new(1.16f, .36f, .76f), "16616a");
        _f.Caixa(_boca, new(-.20f, .05f, 0), new(1.21f, .1f, .83f), "174854");
        _f.Cilindro(_boca, new(0, .405f, 0), .72f, .13f, "247979");
        for (int i = 0; i < 3; i++)
            _f.Caixa(_boca, new(0, .15f + i * .07f, .387f), new(.39f, .029f, .026f), "123844");
    }

    public void Atualizar(Lanche estado)
    {
        _alavanca.RotationDegrees = UsaTubo
            ? new(0, 0, estado.Ligado ? -36 : 0)
            : new(estado.Ligado ? -36 : 36, 0, 0);
        _luz.MaterialOverride = _f.Cor(estado.Ligado ? "87fc64" : "ff5635");
        _maca.Visible = !estado.Terminou && !estado.UltimaEmCurso;
        _entrega.Visible = estado.TigelaCheia || estado.Queda > 0;
        if (UsaTubo) Ativo.Atualizar(estado, _maca, _entrega);
        else Esteira.Atualizar(estado, _maca, _entrega);
    }

    private void Varanda()
    {
        // O deck e o gramado ficam na mesma altura. O vão só troca a cobertura visual.
        string[] madeiras = { "d59051", "dc9d5b", "e3a566", "d99957", "e4a365" };
        for (int i = 0; i < 17; i++)
        {
            float x = -3.2f + i * .4f;
            string cor = madeiras[i % madeiras.Length];
            _f.Caixa(_base, new(x, -.095f, 3.01f), new(.391f, .19f, 4.38f), cor);
            _f.Caixa(_base, new(x, -.095f, -1.16f), new(.391f, .19f, .68f), cor);
            _f.Cilindro(_base, new(x, .001f, 1.05f), .032f, .005f, "845638");
            if (i % 3 == 0)
                _f.Bola(_base, new(x + .07f, 0, 2.13f + i * .065f), new(.063f, .006f, .22f), "be7840");
        }
    }

    private void Motor()
    {
        var m = _motor;
        _f.Caixa(m, new(0, .63f, 0), new(1.17f, 1.28f, 1.15f), "208584");
        _f.Caixa(m, new(0, .1f, 0), new(1.27f, .2f, 1.23f), "174854");
        _f.Caixa(m, new(0, 1.29f, 0), new(1.29f, .19f, 1.24f), "fab239");
        _f.Caixa(m, new(0, 1.42f, 0), new(1.18f, .12f, 1.15f), "19505a");
        _f.Caixa(m, new(0, 1.52f, 0), new(1.32f, .14f, 1.3f), "eda03a");
        for (int i = -1; i <= 1; i++)
            for (int j = -1; j <= 1; j++)
                _f.Maca(m, new(i * .39f, 1.64f + j * .035f, j * .38f), .98f);
        _f.Maca(m, new(.06f, 1.94f, .05f));
        _f.Caixa(m, new(0, .72f, .59f), new(.83f, .81f, .06f), "175261");
        _f.Caixa(m, new(0, .72f, .625f), new(.72f, .7f, .021f), "ffde95");
        _f.Maca(m, new(0, .68f, .68f), 1.28f);
        _f.Caixa(m, new(.595f, .23f, 0), new(.04f, .43f, .79f), "173942");
        for (int i = -1; i <= 1; i++)
            _f.Caixa(m, new(.594f, .92f + i * .089f, 0), new(.02f, .042f, .62f), "164a50");
    }

    private void Saida()
    {
        var b = _tigela;
        _f.Cilindro(b, new(0, .049f, 0), 1.04f, .1f, "184855");
        _f.Cilindro(b, new(0, .17f, 0), .94f, .23f, "e77633");
        b.AddChild(new MeshInstance3D
        {
            Mesh = new TorusMesh { InnerRadius = .389f, OuterRadius = .521f },
            Position = new(0, .308f, 0),
            MaterialOverride = _f.Cor("ffbc40")
        });
        _f.Cilindro(b, new(0, .287f, 0), .876f, .008f, "783426");
        _f.Pata(b, new(0, .113f, .47f), "fff3cb");
    }
}
