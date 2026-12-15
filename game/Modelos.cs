using Godot;

public sealed record Modelo(Node3D Raiz, Node3D Animada, MeshInstance3D Luz, Node3D[] Estoque);

// Uma única biblioteca de peças para as duas fazendas.
public sealed class Modelos
{
    private readonly Formas _f;
    public Modelos(Formas f) => _f = f;

    public Modelo Criar(Node3D pai, int i, int capacidade = 4, string fruta = "ee363d", bool sitio = false)
    {
        var f = _f;
        var m = f.Grupo(pai, Planta.Nomes[i], Vector3.Zero);
        string cor = new[] { "44844c", "e89929", "247878", "d45c36", "e49a24", "217987", "28618e" }[i];
        if (!sitio || i != 0)
        {
            f.Caixa(m, new(0, .055f, 0), new(1.44f, .15f, 1.44f), "604c38");
            f.Caixa(m, new(0, .15f, 0), new(1.38f, .12f, 1.38f), cor);
            for (int j = -1; j <= 1; j += 2)
                for (int k = -1; k <= 1; k += 2)
                    f.Cilindro(m, new(j * .6f, .218f, k * .6f), .086f, .03f, "ffdb89");
        }
        var luz = f.Bola(m, new(.49f, .25f, .58f), new(.17f, .1f, .17f), "ffb932");

        Node3D[] estoque = i == 2 ? new Node3D[capacidade] : System.Array.Empty<Node3D>();
        Node3D animada = m;
        switch (i)
        {
            case 0: animada = Arvore(m, fruta, sitio); break;
            case 5:
                f.Cilindro(m, new(0, .56f, 0), 1.25f, .68f, "818a94");
                f.Cilindro(m, new(0, .88f, 0), 1.37f, .16f, "e6c897");
                f.Cilindro(m, new(0, .97f, 0), 1.08f, .035f, "229cca");
                foreach (int lado in new[] { -1, 1 })
                {
                    f.Caixa(m, new(lado * .55f, 1.37f, 0), new(.12f, 1.06f, .13f), "85402c");
                    f.Caixa(m, new(lado * .37f, 1.92f, 0), new(.89f, .13f, 1.28f), "db5435").RotationDegrees = new(0, 0, -lado * 26);
                }
                animada = f.Grupo(m, "Eixo", new(0, 1.43f, 0));
                f.Cilindro(animada, Vector3.Zero, .2f, 1.48f, "c48142").RotationDegrees = new(0, 0, 90);
                f.Caixa(animada, new(.72f, .12f, 0), new(.085f, .35f, .1f), "225568");
                f.Bola(animada, new(.72f, .27f, 0), Vector3.One * .17f, "ffc14d");
                break;
            case 6:
                f.Cilindro(m, new(0, .92f, 0), 1.02f, 1.34f, "185273");
                foreach (float y in new[] { .34f, 1.54f }) f.Cilindro(m, new(0, y, 0), 1.29f, .16f, "73d4e9");
                f.Cilindro(m, new(0, 1.68f, 0), .53f, .13f, "173e58");
                animada = f.Cilindro(m, new(0, .9f, 0), 1.16f, 1, "22baf4");
                for (int j = 1; j <= 4; j++) f.Caixa(m, new(0, .4f + .25f * j, .59f), new(.32f, .037f, .045f), "f6ffff");
                break;
            case 1: animada = Coletor(m); break;
            case 2: Deposito(m, estoque); break;
            case 3: animada = Processador(m); break;
            case 4:
                var tigela = m;
                if (sitio)
                {
                    tigela = f.Grupo(m, "Comida", new(-.29f, .06f, 0));
                    tigela.Scale = Vector3.One * .69f;
                    f.Cilindro(m, new(.39f, .33f, 0), .59f, .24f, "165677");
                    f.Cilindro(m, new(.39f, .46f, 0), .66f, .1f, "75d4ed");
                    f.Cilindro(m, new(.39f, .516f, 0), .54f, .025f, "163553");
                    estoque = new Node3D[] { f.Cilindro(m, new(.39f, .54f, 0), .54f, .03f, "16bfff") };
                }
                f.Cilindro(tigela, new(0, .3f, 0), 1.15f, .18f, "183d43");
                f.Cilindro(tigela, new(0, .46f, 0), 1.05f, .27f, "ee732e");
                f.Cilindro(tigela, new(0, .59f, 0), 1.18f, .12f, "ffbc3c");
                f.Cilindro(tigela, new(0, .65f, 0), .94f, .02f, "713c26");
                f.Pata(tigela, new(0, .43f, .526f), "fff3cd");
                var prato = Racao(tigela, new(0, .7f, 0));
                prato.Scale = new(1.68f, .8f, 1.68f);
                animada = prato;
                break;
        }
        return new Modelo(m, animada, luz, estoque);
    }
    public Node3D Racao(Node3D pai, Vector3 p)
    {
        var m = _f.Grupo(pai, "Porção", p);
        for (int j = 0; j < 6; j++)
        {
            float a = j * Mathf.Tau / 6;
            _f.Bola(m, new(.13f * Mathf.Cos(a), 0, .13f * Mathf.Sin(a)), Vector3.One * .21f, j % 2 == 0 ? "ffa52e" : "ed652f");
        }
        _f.Bola(m, new(0, .09f, 0), Vector3.One * .24f, "ffcd54");
        _f.Bola(m, new(.08f, .2f, 0), new(.22f, .06f, .12f), "75a632").RotationDegrees = new(0, 0, 24);
        return m;
    }

    public Node3D Arvore(Node3D m, string fruta = "ee363d", bool nativa = false)
    {
        if (!nativa)
        {
            _f.Cilindro(m, new(0, .35f, 0), 1.18f, .3f, "995737");
            _f.Cilindro(m, new(0, .5f, 0), 1.28f, .12f, "df8941");
            _f.Cilindro(m, new(0, .55f, 0), 1.1f, .05f, "673828");
        }
        else _f.Cilindro(m, new(0, .23f, 0), .43f, .53f, "86462b");
        _f.Cilindro(m, new(0, .96f, 0), .32f, 1.14f, "86462b");
        var copa = _f.Grupo(m, "Copa", new(0, 1.57f, 0));
        for (int i = 0; i < 5; i++)
        {
            float a = i * Mathf.Tau / 5;
            _f.Bola(copa, new(.39f * Mathf.Cos(a), .1f * Mathf.Sin(2 * a), .39f * Mathf.Sin(a)),
                new(1.08f, 1.12f, 1.05f), i % 2 == 0 ? "53a73e" : "7dbc32");
        }
        _f.Bola(copa, new(0, .46f, 0), new(1.42f, 1.12f, 1.29f), "96c73c");
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.Tau / 8;
            _f.Maca(copa, new(.78f * Mathf.Cos(a), i % 2 == 0 ? .38f : .08f, .78f * Mathf.Sin(a)), .86f, fruta);
        }
        _f.Maca(copa, new(-.22f, .88f, .23f), .9f, fruta);
        return copa;
    }

    private Node3D Coletor(Node3D m)
    {
        _f.Cilindro(m, new(0, .44f, 0), 1.19f, .49f, "206462");
        _f.Cilindro(m, new(0, .64f, 0), 1.37f, .19f, "ffad2a");
        _f.Cilindro(m, new(0, .75f, 0), 1.18f, .07f, "294446");
        var r = _f.Grupo(m, "Garras", new(0, .83f, 0));
        for (int i = 0; i < 4; i++)
        {
            var garra = _f.Grupo(r, "Garra", Vector3.Zero);
            garra.RotationDegrees = new(0, i * 90, 0);
            _f.Caixa(garra, new(.3f, 0, 0), new(.62f, .16f, .15f), "f9d27a");
            _f.Caixa(garra, new(.515f, .14f, 0), new(.16f, .4f, .3f), "ff9724").RotationDegrees = new(0, 0, -18);
            _f.Caixa(garra, new(.57f, .33f, 0), new(.18f, .13f, .33f), "ffda70");
        }
        _f.Cilindro(r, new(0, .05f, 0), .51f, .2f, "508c79");
        _f.Maca(r, new(0, .27f, 0));
        return r;
    }

    private void Deposito(Node3D m, Node3D[] estoque)
    {
        _f.Caixa(m, new(0, .73f, 0), new(1.15f, 1.06f, 1.14f), "167474");
        for (int j = 0; j < 3; j++)
            _f.Caixa(m, new(0, .33f + j * .43f, 0), new(1.29f, .11f, 1.27f), j == 2 ? "ffbf39" : "194953");
        _f.Caixa(m, new(0, 1.26f, 0), new(1.07f, .025f, 1.07f), "1b4947");
        _f.Caixa(m, new(0, .77f, .606f), new(.8f, .64f, .1f), "fff3cd");
        _f.Maca(m, new(0, .76f, .694f), 1.1f);
        for (int i = 0; i < estoque.Length; i++)
        {
            Vector3 p = estoque.Length == 3 ? new((i - 1) * .31f, 1.42f, i == 1 ? -.19f : .14f)
                : new(i % 2 == 0 ? -.25f : .25f, 1.42f, i < 2 ? -.25f : .25f);
            estoque[i] = _f.Grupo(m, "Estoque", p);
            _f.Maca(estoque[i], Vector3.Zero, 1.14f);
        }
    }

    private Node3D Processador(Node3D m)
    {
        _f.Cilindro(m, new(0, .42f, 0), 1.27f, .4f, "244750");
        _f.Cilindro(m, new(0, .89f, 0), 1.18f, .72f, "d84c29");
        _f.Cilindro(m, new(0, 1.17f, 0), 1.36f, .18f, "ffae38");
        _f.Cilindro(m, new(0, 1.28f, 0), 1.08f, .06f, "703d2c");
        for (int s = -1; s <= 1; s += 2)
            _f.Caixa(m, new(s * .48f, .86f, .31f), new(.22f, .62f, .18f), "ffbf43");
        _f.Caixa(m, new(0, .87f, .59f), new(.56f, .25f, .04f), "294b47");
        for (int s = -1; s <= 1; s++)
            _f.Caixa(m, new(.15f * s, .87f, .62f), new(.07f, .13f, .04f), "fef0c3");
        var r = _f.Grupo(m, "Pás", new(0, 1.36f, 0));
        for (int j = 0; j < 3; j++)
        {
            var pa = _f.Grupo(r, "Pá", Vector3.Zero);
            pa.RotationDegrees = new(0, 120 * j, 0);
            _f.Caixa(pa, new(.28f, 0, 0), new(.43f, .13f, .2f), "c3e1cb");
        }
        _f.Cilindro(r, new(0, .04f, 0), .4f, .19f, "255156");
        _f.Cilindro(r, new(0, .15f, 0), .21f, .12f, "ffda58");
        return r;
    }

}
