using Godot;

public sealed class Esteira
{
    public enum Piso { Vidro, Madeira, Vao }
    public Piso Cobertura { get; private set; }
    private readonly Formas _f;
    private readonly Node3D _base, _vidro, _tampa;
    private readonly Node3D[] _frisos = new Node3D[16];
    public Node3D Raiz => _base;

    public Esteira(Node3D pai, Formas formas)
    {
        _f = formas;
        _base = _f.Grupo(pai, "Esteira", Vector3.Zero);
        _vidro = _f.Grupo(_base, "Painéis de vidro", Vector3.Zero);
        _tampa = _f.Grupo(_base, "Tampa de madeira", Vector3.Zero);
        _tampa.Visible = false;
        PisoDaVaranda();
        for (int s = -1; s <= 1; s += 2)
        {
            _f.Caixa(_base, new(1.34f, .176f, s * .48f), new(.27f, .38f, .21f), "1b7077");
            _f.Caixa(_base, new(1.34f, .4f, s * .48f), new(.31f, .097f, .24f), "ffbd39");
        }
    }

    private void PisoDaVaranda()
    {
        _f.Caixa(_base, new(-2.7f, -.1f, 0), new(1.4f, .2f, 1.65f), "b67141");
        _f.Caixa(_base, new(2.48f, -.1f, 0), new(1.84f, .2f, 1.65f), "dc9d5b");
        _f.Caixa(_tampa, new(-.49f, -.031f, 0), new(3.02f, .062f, 1.55f), "e3a566");

        _f.Caixa(_base, new(-.27f, -.62f, 0), new(3.72f, .12f, 1.57f), "243949");
        for (int s = -1; s <= 1; s += 2)
        {
            _f.Caixa(_base, new(-.22f, -.32f, s * .79f), new(3.76f, .62f, .092f), "17565b");
            _f.Caixa(_base, new(-.22f, -.013f, s * .784f), new(3.79f, .065f, .133f), "245257");
            _f.Caixa(_base, new(-.22f, .016f, s * .695f), new(3.8f, .014f, .026f), "ffd372");
            for (int i = 0; i <= 4; i++)
                _f.Cilindro(_base, new(-2.02f + i * .9f, .025f, s * .79f), .065f, .02f, "ffcb64");
        }
        for (int i = 0; i < _frisos.Length; i++)
        {
            _frisos[i] = _f.Grupo(_base, "Elo", Vector3.Zero);
            _f.Caixa(_frisos[i], new(0, -.422f, 0), new(.229f, .074f, 1.25f), "456375");
            if (i % 3 == 0)
                for (int s = -1; s <= 1; s += 2)
                    _f.Caixa(_frisos[i], new(0, -.381f, s * .112f), new(.054f, .008f, .29f), "f8bf4a")
                        .RotationDegrees = new(0, s * 34, 0);
        }

        var vidro = _f.Cor("5ad9ed36");
        vidro.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
        vidro.Roughness = .18f;
        vidro.CullMode = BaseMaterial3D.CullModeEnum.Back;
        var brilho = _f.Cor("d4ffff70");
        brilho.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
        for (int i = 0; i <= 4; i++)
        {
            float x = -2.02f + i * .9f;
            _f.Caixa(_base, new(x, -.021f, 0), new(.037f, .069f, 1.48f), "32565b");
            if (i == 4) break;
            // A última placa termina antes da abertura do dosador.
            float largura = i == 3 ? .31f : .871f;
            var painel = _f.Caixa(_vidro, new(x + .014f + largura / 2, -.012f, 0), new(largura, .023f, 1.41f), "5ad9ed36");
            painel.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            if (i == 3) continue;
            foreach (float d in new[] { .22f, .32f })
            {
                var risco = _f.Caixa(_vidro, new(x + d, .003f, -.32f), new(d < .3f ? .055f : .02f, .003f, .58f), "d4ffff70");
                risco.RotationDegrees = new(0, -27, 0);
                risco.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            }
        }
    }

    public void TrocarPiso()
    {
        Cobertura = (Piso)(((int)Cobertura + 1) % 3);
        _vidro.Visible = Cobertura == Piso.Vidro;
        _tampa.Visible = Cobertura == Piso.Madeira;
    }

    public void Atualizar(Lanche estado, Node3D fruta, Node3D entrega)
    {
        fruta.Position = new(estado.FrutaX, -.251f, -.16f);
        for (int i = 0; i < _frisos.Length; i++)
            _frisos[i].Position = new(-2.27f + (i * .24f + estado.Deslocamento) % 3.84f, 0, 0);
        float t = estado.TigelaCheia ? 1 : estado.Queda;
        entrega.Scale = new(1, Mathf.Lerp(.77f, 1, t), 1);
        float subida = Mathf.SmoothStep(0, 1, Mathf.Min(1, t * 1.45f));
        entrega.Position = new(Mathf.Lerp(Lanche.Saida, Alimentador.Tigela.X, t * t),
            Mathf.Lerp(-.251f, Alimentador.AlturaFruta, subida) + .48f * Mathf.Sin(Mathf.Pi * t), -.16f * (1 - t));
        entrega.Rotation = new(0, 0, .44f * Mathf.Sin(Mathf.Pi * t));
    }
}
