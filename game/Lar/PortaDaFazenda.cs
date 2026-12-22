using Godot;
namespace Gearberry;

// Os dois ambientes têm escalas diferentes. A soleira mantém o deslocamento
// lateral e a direção do olhar ao trocar de câmera.
public sealed class PortaDaFazenda
{
    public const float XRua = 3.5f, XCasa = 1.8f, Entrada = -.23f, Saida = 3.25f;
    public const float MeiaLargura = .63f;
    readonly Node3D esquerda, direita;
    float abertura;
    readonly MeshInstance3D vao = new()
    {
        Mesh = new QuadMesh { Size = new(1.76f, 2.46f) },
        Position = new(0, 1.23f, -.06f),
        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        Visible = false,
        Layers = 2
    };

    public void Preparar(Texture2D vista)
    {
        vao.MaterialOverride = new StandardMaterial3D
        {
            AlbedoTexture = vista,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
        };
    }

    public void Fechar()
    {
        vao.Hide();
        abertura = 0;
        esquerda.Position = new(-.86f, 0, 0);
        direita.Position = new(.86f, 0, 0);
    }

    public PortaDaFazenda(Node3D pai, Formas f, bool rua)
    {
        var basePorta = f.Grupo(pai, "PortaVerde", rua ? new(XRua, 0, -.74f) : new(XCasa, 0, 3.76f));
        if (!rua) basePorta.RotateY(Mathf.Pi);
        basePorta.AddChild(vao);
        f.Caixa(basePorta, new(0, 2.5f, 0), new(2.02f, .14f, .22f), "714432");
        f.Caixa(basePorta, new(0, .025f, .12f), new(1.87f, .05f, .44f), "bf8651");
        var placa = f.Grupo(basePorta, "Placa", new(0, 2.47f, .17f));
        f.Caixa(placa, default, new(1.12f, .32f, .10f), "805232");
        placa.AddChild(new Label3D
        {
            Text = rua ? "CASA" : "FAZENDA",
            FontSize = 42,
            PixelSize = .004f,
            Modulate = new("ffe4a7"),
            Position = new(0, 0, .056f),
            OutlineSize = 0
        });
        Node3D Folha(int lado)
        {
            f.Caixa(basePorta, new(lado * .93f, 1.23f, 0), new(.12f, 2.46f, .19f), "754730");
            var folha = f.Grupo(basePorta, "Folha", new(lado * .86f, 0, 0));
            for (int i = 0; i < 4; i++)
                f.Caixa(folha, new(-lado * (i + .5f) * .215f, 1.22f, 0), new(.211f, 2.44f, .073f), i % 2 == 0 ? "296856" : "307460");
            foreach (float y in new[] { .29f, 2.13f })
                f.Caixa(folha, new(-lado * .43f, y, .046f), new(.85f, .11f, .06f), "184e45");
            f.Bola(folha, new(-lado * .72f, 1.06f, .086f), Vector3.One * .13f, "ffbf41");
            return folha;
        }
        esquerda = Folha(-1);
        direita = Folha(1);
        // A câmera na soleira deve enxergar o destino sem a outra porta.
        foreach (VisualInstance3D parte in basePorta.FindChildren("*", "VisualInstance3D", true, false))
            parte.Layers = 2;
    }

    public bool Animar(float lateral, float distancia, float dt)
    {
        float alvo = Mathf.Abs(lateral) < 1.12f && distancia is > 0 and < 1.85f ? 1 : 0;
        abertura = Mathf.MoveToward(abertura, alvo, dt * 4);
        float x = .86f + .855f * Mathf.SmoothStep(0, 1, abertura);
        esquerda.Position = new(-x, 0, 0);
        direita.Position = new(x, 0, 0);
        vao.Visible = abertura > 0;
        return vao.Visible;
    }
}
