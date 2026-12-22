using Godot;
using static Gearberry.Oficina;

namespace Gearberry;

public sealed class Ambientes(Oficina f)
{
    const float Altura = 2.85f, TopoDosVaos = 3.13f;
    public void Construir(Node3D casa, Node3D sala)
    {
        LuzDoDia(casa);
        Estrutura(casa, 4.6f, false, TopoDosVaos);
        Estrutura(sala, 4, true);
        Fachada(casa);
        // A divisória pertence aos dois ambientes.
        var divisoria = Grupo(casa, "Passagem", new(4.6f, 0, 0), -90);
        Parede(divisoria, -4, -1.3f);
        Parede(divisoria, 1.3f, 4);
        Abertura(divisoria, 1.3f, 1.69f, false);
        Parede(Grupo(casa, "Fundos", new(0, 0, 4), 180), -4.6f, 4.6f);
        Janelas(Grupo(casa, "Lateral", new(-4.6f, 0, 0), 90));
        Janelas(Grupo(sala, "Lateral", new(-4, 0, 0), 90));
        Parede(Grupo(sala, "Lateral", new(4, 0, 0), -90), -4, 4);
        var jardim = Grupo(sala, "Portinhola", new(0, 0, -4));
        Parede(jardim, -4, -.56f);
        Parede(jardim, .56f, 4);
        Abertura(jardim, .56f, .66f, false);
        f.Caixa(jardim, new(-.8f, .39f, .34f), new(.11f, .78f, .75f), Madeira);
        new Mobiliario(f).Decorar(casa, sala);
        Pomar(casa);
    }
    void LuzDoDia(Node3D g)
    {
        g.AddChild(new WorldEnvironment
        {
            Name = "Ceu",
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Sky,
                Sky = new Sky { SkyMaterial = new ProceduralSkyMaterial { SkyTopColor = new Color("709bba"), SkyHorizonColor = new Color("f3eee4"), SunAngleMax = 0 } },
                AmbientLightSource = Godot.Environment.AmbientSource.Color,
                AmbientLightColor = new Color("ffefdb"),
                AmbientLightEnergy = .46f,
                SsaoEnabled = true,
                SsaoRadius = .43f,
                SsaoIntensity = 2.25f,
                SsaoPower = 1.32f,
                TonemapMode = Godot.Environment.ToneMapper.Filmic,
                TonemapExposure = 1.18f,
                TonemapWhite = 4.4f,
                FogEnabled = true,
                FogDensity = .0013f,
                FogSkyAffect = .08f,
                FogLightColor = new Color("e2e6ec"),
            }
        });
        g.AddChild(new DirectionalLight3D
        {
            Name = "Sol",
            RotationDegrees = new(-32, 156, 0),
            LightColor = new Color("ffe5ba"),
            LightEnergy = 1.28f,
            ShadowBlur = 1.1f,
            ShadowEnabled = true,
            ShadowNormalBias = .72f,
            DirectionalShadowMaxDistance = 27
        });
    }
    void Estrutura(Node3D g, float r, bool claraboia, float alturaFrente = Altura)
    {
        string[] tabuas = { "s996847", "sa57554", "s9b7052", "s97694b", "sab7e5b" };
        for (int i = 0; i < 32; i++)
        {
            float corte = f.Sortear(-r + .8f, r - .8f);
            foreach (int s in new[] { -1, 1 })
                f.Caixa(g, new((s * r + corte) / 2, -.06f, -3.875f + .25f * i), new(r - s * corte - .006f, .12f, .249f), tabuas[f.Sorte.Next(5)]);
        }
        f.Caixa(g, new(0, -.145f, 0), new(r * 2, .06f, 8), Nogueira);
        const int n = 16;
        Vector3 P(int i) => new(r * Mathf.Cos(i * Mathf.Pi / n), Altura + 1.6f * Mathf.Sin(i * Mathf.Pi / n), 0);
        for (int i = 0; i < n; i++)
        {
            var a = P(i); var b = P(i + 1); var delta = b - a;
            bool vidro = claraboia && i >= 8 && i < 15;
            f.Caixa(g, (a + b) / 2, new(delta.Length() + .017f, vidro ? .025f : .14f, 8.2f), vidro ? "vidro00" : Creme).Rotation = new(0, 0, Mathf.Atan2(delta.Y, delta.X));
            if (vidro && i % 3 == 0) f.Caixa(g, a, new(.067f, .11f, 8.1f), Madeira);
        }
        foreach (int s in new[] { -1, 1 })
        {
            float baseOitao = s < 0 ? alturaFrente : Altura;
            float topo = Altura + 1.655f;
            f.Caixa(g, new(0, (topo + baseOitao) / 2, s * 4), new(2 * r, topo - baseOitao, .16f), "ge9d2b5");
            f.Caixa(g, new(s * r, 2.81f, 0), new(.31f, .26f, 8.2f), Madeira);
            f.Caixa(g, new(s * r, .15f, 0), new(.29f, .29f, 8.1f), Madeira);
            foreach (float z in new[] { -3.87f, 3.87f, -1.46f, 1.46f })
                f.Caixa(g, new(s * r, 1.43f, z), new(.37f, 2.86f, .19f), Madeira);
        }
        foreach (float z in new[] { -3.82f, -1.46f, 1.46f, 3.82f })
            f.Arco(g, new(0, Altura, z), r - .09f, .26f, Madeira, 0, 180, 1.53f / (r - .09f));
        f.Caixa(g, new(0, 4.27f, 0), new(.29f, .26f, 8.4f), Nogueira);
        f.Lampada(Grupo(g, "LuzFixa"), new(0, 2.96f, -.65f), 1.3f, sombras: false);
        f.LuzLocal(g, new(0, 2, 2.7f), 5, .62f);
    }
    void Parede(Node3D g, float a, float b, float altura = Altura) =>
        f.Caixa(g, new((a + b) / 2, altura / 2, 0), new(b - a, altura, .18f), Creme);
    void Janelas(Node3D g)
    {
        f.Caixa(g, new(0, .42f, 0), new(8, .84f, .2f), Creme);
        f.Caixa(g, new(0, .83f, 0), new(8, .12f, .4f), Pinho);
        for (int i = -4; i <= 4; i++)
            f.Caixa(g, new(i, 1.83f, 0), new(i % 2 == 0 ? .15f : .061f, 2, .14f), Madeira);
        for (int i = -3; i <= 3; i += 2)
            f.Arco(g, new(i, 2.18f, 0), .96f, .105f, Madeira, 0, 180, .61f);
        f.Caixa(g, new(0, 2.19f, 0), new(8, .065f, .09f), Pinho);
    }
    void Abertura(Node3D g, float r, float y, bool circular)
    {
        const int n = 32;
        float passo = 2 * r / n;
        for (int i = 0; i < n; i++)
        {
            float x = -r + (i + .5f) * passo;
            float dy = Mathf.Sqrt(r * r - x * x);
            float h = TopoDosVaos - y - dy;
            f.Caixa(g, new(x, TopoDosVaos - h / 2, 0), new(passo, h, .18f), Creme);
            if (circular) f.Caixa(g, new(x, (y - dy) / 2, 0), new(passo, y - dy, .18f), Creme);
        }
        if (circular) return;
        foreach (int s in new[] { -1, 1 })
        {
            var centro = new Vector3(0, y, s * .084f);
            f.Arco(g, centro, r, .2f, Madeira);
            f.Arco(g, centro + Vector3.Back * s * .065f, r + .085f, .04f, Pinho);
            f.Caixa(g, new(s * r, y / 2, 0), new(.22f, y, .34f), Madeira);
        }
    }
    void Fachada(Node3D casa)
    {
        var g = Grupo(casa, "Varanda", new(0, 0, -4));
        Parede(g, -4.6f, -2.65f, TopoDosVaos);
        Parede(g, -.05f, .78f, TopoDosVaos);
        Parede(g, 2.82f, 4.6f, TopoDosVaos);
        const float xJanela = -1.35f, yJanela = 1.72f;
        Abertura(Grupo(g, "RecorteJanela", new(xJanela, 0, 0)), 1.3f, yJanela, true);
        var janela = Grupo(g, "Janela", new(xJanela, yJanela, 0));
        f.Arco(janela, default, 1.3f, .24f, Madeira, 0, 360);
        f.Arco(janela, new(0, 0, .078f), 1.21f, .065f, Latao, 0, 360);
        f.Caixa(janela, new(0, -.93f, .08f), new(1.98f, .09f, .33f), Pinho);
        Abertura(Grupo(g, "Porta", new(1.8f, 0, 0)), 1.02f, 1.78f, false);
        var porta = Grupo(g, "Folha", new(2.88f, 0, 0), -15);
        for (int i = 0; i < 11; i++)
        {
            float x = (i + .5f) * .165f;
            float h = 1.72f + Mathf.Sqrt(.86f - (x - .91f) * (x - .91f));
            f.Caixa(porta, new(x, h / 2, 0), new(.162f, h, .13f), i % 2 == 1 ? Madeira : Pinho);
        }
        foreach (float h in new[] { .36f, 1.58f }) f.Caixa(porta, new(.91f, h, .08f), new(1.84f, .105f, .06f), Ferro);
        f.Elipsoide(porta, new(1.64f, 1, .16f), new(.15f, .15f, .15f), Latao);
        for (int j = 0; j < 11; j++) f.Caixa(g, new(0, -.07f, -.125f - .25f * j), new(9.2f, .14f, .249f), "sac7b54");
        foreach (float x in new[] { -4.42f, 4.43f })
            f.Caixa(g, new(x, .48f, -1.37f), new(.14f, .13f, 2.75f), Madeira);
        f.Caixa(g, new(0, .62f, -2.66f), new(9.12f, .13f, .12f), Madeira);
        for (int i = -4; i <= 4; i++) f.Caixa(g, new(i, .36f, -2.66f), new(.115f, .82f, .115f), Madeira);
    }
    void Pomar(Node3D g)
    {
        var campo = Grupo(g, "Pomar", new(0, -.2f, 0));
        f.Caixa(campo, new(0, -.18f, 0), new(150, .34f, 150), "98a950");
        for (int i = 0; i < 22; i++)
        {
            float a = i * Mathf.Tau / 22;
            f.Elipsoide(campo, new(48 * Mathf.Cos(a), -1, 48 * Mathf.Sin(a)), new(30, f.Sortear(11, 25), 27), i % 2 == 1 ? "679277" : "6e9075");
            f.Elipsoide(campo, new(58 * Mathf.Cos(a), f.Sortear(12, 21), 58 * Mathf.Sin(a)), new(19, 5, 11), "fffdfa");
        }
        var gramado = Grupo(campo, "Gramado");
        for (int i = -5; i <= 6; i++)
        {
            var terreno = i is >= -2 and <= 3 ? gramado : campo;
            Arvore(terreno, new(4 * i + 1.6f, .01f, (i >= 0 && i <= 2 ? -22 : -10) + f.Sortear(-1, 1)));
            Arvore(terreno, new(4 * i + 2, .01f, -19 + f.Sortear(-1, 1)));
            if (i >= -2 && i <= 2) Arvore(i == -2 ? gramado : campo, new(-8, 0, 4 * i));
        }
        for (int i = -16; i <= 26; i += 2) f.Caixa(gramado, new(i, .56f, -8), new(.105f, 1.12f, .13f), Pinho);
        foreach (float y in new[] { .43f, .91f }) f.Caixa(gramado, new(5, y, -8), new(42, .1f, .09f), Madeira);
        for (int i = 0; i < 45; i++)
        {
            var p = new Vector3(f.Sortear(-7, 16), 0, f.Sortear(-9.9f, -4.2f));
            if (p.Z > -6.98f && Mathf.Abs(p.X) < 4.85f) p.Z -= 3;
            if (p.X > -1.5f && p.X < 10.3f && p.Z < -6.75f) p.Z -= 10;
            var terreno = p.Z < -7.6f ? gramado : campo;
            f.Elipsoide(terreno, p, new(.58f, f.Sortear(.23f, .68f), .4f), i % 2 == 0 ? "8b9c39" : "637e36");
            f.Elipsoide(terreno, p + Vector3.Up * .26f, new(.09f, .09f, .09f), i % 3 == 0 ? "fff9d9" : "ffb637");
        }
        for (int i = 0; i < 5; i++)
        {
            Arvore(campo, new(17, 0, 4 * i - 6.4f));
            f.Elipsoide(campo, new(13.2f + i * .61f, .02f, .06f), new(.85f, .09f, .7f), "d4b589");
        }
        var moinho = Grupo(campo, "Moinho", new(-5.7f, 0, -25));
        f.Cilindro(moinho, new(0, 3, 0), 2.8f, 6, Creme);
        f.Elipsoide(moinho, new(0, 6, 0), new(3.3f, 2.2f, 3.3f), "9e492c");
        for (int i = 0; i < 4; i++)
        {
            var pa = Grupo(moinho, "Pá", new(0, 5.4f, 1.64f));
            pa.RotationDegrees = new(0, 0, 27 + i * 90);
            f.Caixa(pa, new(0, 1.8f, 0), new(.14f, 3.6f, .14f), Madeira);
            f.Caixa(pa, new(.32f, 2.32f, 0), new(.53f, 2.54f, .09f), Creme);
        }
        var pomar = Grupo(campo, "MacieirasDaFazenda");
        pomar.Hide();
        for (int i = 0; i < 5; i++) Arvore(pomar, new(-1.8f + i * 4.1f, 0, -25.6f + f.Sortear(-1, 1)));
    }
    void Arvore(Node3D g, Vector3 p)
    {
        var a = Grupo(g, "Macieira", p);
        f.Cilindro(a, new(0, 1.12f, 0), .32f, 2.36f, Madeira);
        string[] verdes = { "617f37", "8ea143", "456b3e", "768639" };
        for (int i = 0; i < 4; i++)
        {
            float ang = i * 2.4f;
            Vector3 fora = new(Mathf.Cos(ang), 0, Mathf.Sin(ang));
            var ponta = fora * f.Sortear(.52f, 1.26f) + Vector3.Up * f.Sortear(2, 3.4f);
            f.Haste(a, Vector3.Up, ponta, .14f, Madeira);
            f.Elipsoide(a, ponta, new(1.91f, 1.64f, 1.85f), verdes[i % 4]);
            for (int j = 0; j < 3; j++) f.Elipsoide(a, ponta + fora.Rotated(Vector3.Up, f.Sortear(-.7f, .7f)) * (.86f - j * .24f) + Vector3.Down * (.38f + j * .2f), new(.19f, .2f, .19f), "c9412e");
        }
    }
}
