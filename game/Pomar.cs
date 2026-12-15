using Godot;
using System;

public sealed class Pomar
{
    private readonly Formas _f;
    private readonly Node3D _mundo, _floresDaGrade, _entorno;
    private readonly WorldEnvironment _ambiente;
    public bool LinhaAtiva
    {
        set
        {
            _entorno.Visible = !value;
            _ambiente.Environment.FogDensity = value ? .001f : .006f;
        }
    }
    private readonly Random _sorte = new(123);
    private readonly Node3D _pas;
    private float Entre(float a, float b) => Mathf.Lerp(a, b, _sorte.NextSingle());

    public Pomar(Node3D pai, Formas formas)
    {
        _f = formas;
        _mundo = _f.Grupo(pai, "Pomar", Vector3.Zero);
        var ceu = new ProceduralSkyMaterial
        {
            SkyTopColor = new Color("429adc"),
            SkyHorizonColor = new Color("c6f2fd"),
            SkyCurve = .14f,
            GroundHorizonColor = new Color("fff2c6"),
            SunAngleMax = 0
        };
        _mundo.AddChild(_ambiente = new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Sky,
                Sky = new Sky { SkyMaterial = ceu },
                AmbientLightSource = Godot.Environment.AmbientSource.Color,
                AmbientLightColor = new Color("fff4ef"),
                AmbientLightEnergy = .61f,
                FogEnabled = true,
                FogDensity = .006f,
                FogSkyAffect = .05f,
                FogLightColor = new Color("ffeecb"),
                FogLightEnergy = 1.05f,
                SsaoEnabled = true,
                SsaoRadius = .7f,
                SsaoIntensity = 2f
            }
        });
        _mundo.AddChild(new DirectionalLight3D
        {
            RotationDegrees = new(-48, -38, 0),
            ShadowEnabled = true,
            LightColor = new Color("fff2d9"),
            LightEnergy = 1.04f,
            DirectionalShadowMaxDistance = 36,
            LightAngularDistance = 1.1f
        });
        foreach (int s in new[] { -1, 1 })
        {
            _f.Caixa(_mundo, new(0, -.34f, s * 30.9f), new(120, .6f, 60), "93c852");
            _f.Caixa(_mundo, new(s * 32, -.34f, 0), new(60, .6f, 1.81f), "93c852");
        }

        for (int i = 0; i < 28; i++)
        {
            float a = i * Mathf.Tau / 28;
            Vector3 dir = new(Mathf.Sin(a), 0, Mathf.Cos(a));
            _f.Bola(_mundo, dir * Entre(30, 38) + Vector3.Down * 2, new(24, Entre(7, 14), 24),
                i % 2 == 0 ? "74ad88" : "589f87");
            if (i % 3 == 0)
                for (int j = 0; j < 4; j++)
                    _f.Bola(_mundo, dir * 42 + new Vector3(j * 2, 8 + j % 3, 0), new(7, 3, 6), "fffcf3");
        }

        Celeiro();
        _pas = Moinho();
        _entorno = _f.Grupo(_mundo, "Quintal", Vector3.Zero);
        for (int i = -5; i <= 5; i++)
        {
            Cerca(new(i * 2, 0, -6.5f), 0);
            Cerca(new(i * 2, 0, 8), 0);
            if (Math.Abs(i) < 4)
            {
                Cerca(new(-8, 0, i * 2), Mathf.Pi / 2);
                Cerca(new(8, 0, i * 2), Mathf.Pi / 2);
            }
        }
        foreach (var p in new Vector3[] { new(-5.4f,0,-1.5f), new(4.2f,0,-3.9f), new(-6,0,3), new(6,0,3),
            new(-3,0,6), new(2,0,7), new(-10,0,-7), new(9,0,-12), new(8,0,-9), new(0,0,-16) })
            Arvore(p);

        for (int i = 0; i < 110; i++)
        {
            float x = Entre(-11, 11);
            float z = Entre(-10, 10);
            if (Math.Abs(x) < 5 && Math.Abs(z) < 4.5f) continue;
            _f.Bola(_entorno, new(x, 0, z), new(Entre(1, 2.1f), Entre(.8f, 2.3f), 1.4f),
                i % 2 == 0 ? "62aa4d" : "79bc43");
        }

        _floresDaGrade = _f.Grupo(_entorno, "Flores da grade", Vector3.Zero);
        for (int i = 0; i < 620; i++)
        {
            float x = Entre(-7.5f, 7.5f);
            float z = Entre(-6, 7);
            if (Math.Abs(x) < 3.55f && z > -1.75f && z < 5.5f) continue;
            var canteiro = Mathf.Abs(x) < 4 && z >= -3.4f && z < 3.4f ? _floresDaGrade : _entorno;
            var baseFlor = new Vector3(x, 0, z);
            float h = Entre(.08f, .23f);
            for (int j = -1; j <= 1; j++)
                _f.Bola(canteiro, baseFlor + new Vector3(j * .065f, h * .32f, 0),
                    new(.065f, h, .069f), i % 2 == 0 ? "639c3f" : "badf51").RotationDegrees = new(0, 0, j * -30);
            if (i % 3 != 0) continue;
            string cor = (i % 4) switch { 0 => "ff9091", 1 => "ffcb35", _ => "fff6d8" };
            _f.Cilindro(canteiro, baseFlor + Vector3.Up * h * .6f, .024f, h * 1.4f, "559643");
            for (int j = 0; j < 5; j++)
            {
                float a = Mathf.Tau * j / 5;
                _f.Bola(canteiro, baseFlor + new Vector3(.065f * Mathf.Cos(a), h * 1.3f + .061f * Mathf.Sin(a), 0),
                    new(.094f, .094f, .046f), cor);
            }
            _f.Bola(canteiro, baseFlor + new Vector3(0, h * 1.3f, .023f), new(.088f, .088f, .06f), "ffa422");
        }
    }

    public void Animar(float tempo, bool usandoGrade)
    {
        _pas.Rotation = new(0, 0, tempo * -.34f);
        _floresDaGrade.Visible = !usandoGrade;
    }

    private void Cerca(Vector3 ponto, float giro)
    {
        var poste = _f.Grupo(_entorno, "Cerca", ponto);
        poste.Rotation = new(0, giro, 0);
        _f.Caixa(poste, new(0, .57f, 0), new(.17f, 1.25f, .17f), "e2ae6b");
        _f.Caixa(poste, new(0, 1.2f, 0), new(.21f, .12f, .21f), "fff1c7");
        foreach (float y in new[] { .34f, .85f })
            _f.Caixa(poste, new(1, y, 0), new(2, .16f, .091f), "f6ce93");
    }

    private void Arvore(Vector3 pos)
    {
        var arvore = _f.Grupo(_entorno, "Macieira", pos);
        arvore.Scale = Vector3.One * Entre(.82f, 1.2f);
        _f.Cilindro(arvore, new(0, 1, 0), .45f, 2.3f, "885236");
        for (int i = -1; i <= 1; i++)
        {
            _f.Cilindro(arvore, new(i * .45f, 1.78f, 0), .24f, 1.7f, "885236").RotationDegrees = new(0, 0, i * -47);
            _f.Bola(arvore, new(i, 2.71f + .13f * i, 0), new(2.35f, 2.1f, 2.3f), i == 1 ? "77b731" : "479844");
        }
        _f.Bola(arvore, new(0, 3.64f, 0), new(2.76f, 2.17f, 2.65f), "85bf39");
        _f.Bola(arvore, new(.05f, 2.69f, .61f), new(2.2f, 2.24f, 2.15f), "60a939");
        for (int k = 0; k < 17; k++)
        {
            float a = Mathf.Tau * k / 17;
            _f.Bola(arvore, new(1.84f * Mathf.Sin(a), Entre(2.36f, 3.20f), 1.44f * Mathf.Cos(a)), Vector3.One * .26f, "f54a30");
        }
    }

    private void Celeiro()
    {
        var b = _f.Grupo(_mundo, "Celeiro", new(-8.5f, 0, -12));
        b.Scale = Vector3.One * .85f;
        b.RotationDegrees = new(0, 17, 0);
        _f.Caixa(b, new(0, 1.65f, 0), new(6, 3.4f, 4.2f), "c54a31");
        for (int i = -9; i <= 9; i++)
        {
            float h = 5.32f - Math.Abs(i) * .212f;
            _f.Caixa(b, new(i * .315f, h * .5f, 2.1f), new(.305f, h, .14f), i % 2 == 0 ? "e66039" : "db5035");
        }
        for (int s = -1; s <= 1; s += 2)
        {
            _f.Caixa(b, new(s * 1.59f, 4.36f, 0), new(4.06f, .19f, 5.45f), "29525a").RotationDegrees = new(0, 0, -s * 34);
            _f.Caixa(b, new(s * 1.59f, 4.36f, 2.76f), new(4.06f, .21f, .16f), "fff2cc").RotationDegrees = new(0, 0, -s * 34);
            _f.Caixa(b, new(s * 2.93f, 1.7f, 2.21f), new(.2f, 3.45f, .15f), "ffe8c1");
            _f.Caixa(b, new(s * .72f, 1.41f, 2.21f), new(1.4f, 2.84f, .15f), "a9372d");
            _f.Caixa(b, new(s * 1.49f, 1.44f, 2.32f), new(.16f, 2.95f, .13f), "fff2cc");
            _f.Caixa(b, new(0, 1.42f, 2.32f), new(.14f, 3.95f, .13f), "fff2cc").RotationDegrees = new(0, 0, s * 45);
        }
        _f.Caixa(b, new(0, 2.96f, 2.32f), new(6, .2f, .15f), "fff2cc");
        _f.Caixa(b, new(0, 3.94f, 2.24f), new(1.11f, 1.08f, .13f), "fff2cc");
        _f.Caixa(b, new(0, 3.94f, 2.32f), new(.84f, .81f, .1f), "28505a");
    }

    private Node3D Moinho()
    {
        var m = _f.Grupo(_mundo, "Moinho", new(-1.2f, 0, -15));
        m.Scale = Vector3.One * .74f;
        _f.Cilindro(m, new(0, 2.7f, 0), 2.55f, 5.5f, "ffe5ae");
        _f.Bola(m, new(0, 5.4f, 0), new(3.2f, 2.3f, 3.2f), "e46037");
        var pas = _f.Grupo(m, "Pás", new(0, 5, 1.71f));
        for (int i = 0; i < 4; i++)
        {
            var p = _f.Grupo(pas, "Pá", Vector3.Zero);
            p.RotationDegrees = new(0, 0, i * 90);
            _f.Caixa(p, new(0, 1.6f, 0), new(.14f, 3.25f, .11f), "744832");
            _f.Caixa(p, new(.32f, 2.14f, 0), new(.54f, 2.12f, .08f), "fff7df");
        }
        _f.Bola(pas, Vector3.Zero, Vector3.One * .67f, "e88634");
        return pas;
    }
}
