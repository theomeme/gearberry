using Godot;
using System.Collections.Generic;
using static Gearberry.Oficina;
using static Godot.Mathf;
namespace Gearberry;

// Coordenadas em metros a partir do centro da sala principal.
public sealed class Ambientes(Oficina f, List<Node3D> cobertura, List<OmniLight3D> externas)
{
    public static readonly Vector3 Origem = new(PlantaBaixa.X, .035f, PlantaBaixa.Z);
    const string Cal = "ffe3ae", Cedro = "935039", Folha = "26705e", Telha = "be4932";
    const float PeDireito = 3.18f;

    public PortaDaFazenda Construir(Node3D casa, Node3D sala)
    {
        var ala = Grupo(casa, "AlaDosMochis", new(8.6f, 0, 0));
        Cobertura(casa, 4.6f, 2.35f);
        Cobertura(ala, 4, 1.84f);
        for (int i = 0; i < 20; i++)
            f.Caixa(casa, new(4, -.067f, -3.8f + i * .4f), new(17.2f, .134f, .399f),
                i % 3 == 0 ? "bd8052" : i % 3 == 1 ? "bf8458" : "b77a4e");

        foreach (int s in new[] { -1, 1 })
        {
            var parede = Grupo(casa, s > 0 ? "Fachada" : "Fundos", new(0, 0, s * 4));
            Janela(parede, -4.6f, .86f, s > 0 ? -1.65f : -1.35f, 2.54f, s);
            Painel(parede, 2.74f, 4.6f);
            Painel(parede, .86f, 2.74f, 2.51f);
            foreach (int lado in new[] { -1, 1 })
                f.Caixa(parede, new(1.8f + lado * .94f, 1.28f, 0), new(.15f, 2.56f, .28f), Cedro);
            f.Caixa(parede, new(1.8f, 2.55f, 0), new(2.16f, .19f, .31f), Madeira);
            var pets = Grupo(ala, "Parede", new(0, 0, s * 4));
            Janela(pets, -4, 4, s > 0 ? -1.45f : .6f, 2.38f, s);
            foreach (float x in new[] { -4.6f, 4.6f, 12.6f })
                f.Caixa(casa, new(x, 1.6f, s * 4), new(.27f, 3.2f, .28f), Cedro);
            f.Caixa(casa, new(s < 0 ? -4.6f : 12.6f, 1.59f, 0), new(.18f, 3.18f, 8), Cal);
        }
        var arco = Grupo(casa, "Arco", new(4.6f, 0, 0), -90);
        Painel(arco, -4, -1.31f);
        Painel(arco, 1.31f, 4);
        Painel(arco, -1.31f, 1.31f, 2.93f);
        f.Arco(arco, new(0, 1.75f, 0), 1.28f, .24f, Folha, 0, 180, .92f);
        foreach (int s in new[] { -1, 1 })
            f.Caixa(arco, new(s * 1.28f, .88f, 0), new(.24f, 1.76f, .26f), Folha);

        Entrada(casa);
        Varanda(casa);
        f.LuzLocal(casa, new(.4f, 2.68f, -.2f), 6, 2.2f);
        f.LuzLocal(ala, new(-.45f, 2.76f, .1f), 6, 2.35f);
        new Mobiliario(f).Decorar(casa, sala);
        return new PortaDaFazenda(casa, f);
    }

    void Painel(Node3D g, float a, float b, float de = 0, float ate = PeDireito) =>
        f.Caixa(g, new((a + b) / 2, (de + ate) / 2, 0), new(b - a, ate - de, .18f), Cal);

    void Janela(Node3D g, float a, float b, float x, float largura, int face)
    {
        float r = largura / 2;
        Painel(g, a, x - r);
        Painel(g, x + r, b);
        Painel(g, x - r, x + r, 0, 1.05f);
        Painel(g, x - r, x + r, 2.52f);
        foreach (int s in new[] { -1, 1 })
        {
            f.Caixa(g, new(x + s * r, 1.78f, 0), new(.13f, 1.58f, .26f), Madeira);
            f.Caixa(g, new(x + s * (r + .37f), 1.78f, face * .15f), new(.55f, 1.54f, .1f), Folha);
            foreach (float y in new[] { 1.27f, 2.28f })
                f.Caixa(g, new(x + s * (r + .37f), y, face * .22f), new(.59f, .09f, .06f), "56a182");
        }
        foreach (float y in new[] { 1.04f, 2.53f })
            f.Caixa(g, new(x, y, 0), new(largura + .36f, .13f, .39f), Cedro);
        f.Caixa(g, new(x, 1.8f, 0), new(.07f, 1.46f, .09f), Creme);
        f.Caixa(g, new(x, 2.02f, 0), new(largura, .07f, .09f), Creme);
        if (face < 0) return;
        f.Caixa(g, new(x, .88f, .3f), new(largura, .28f, .37f), "bc623d");
        for (int i = -3; i <= 3; i++)
        {
            float u = x + i * .32f;
            f.Elipsoide(g, new(u, 1.05f, .32f), new(.46f, .31f, .4f), i % 2 == 0 ? "729c37" : "438447");
            f.Elipsoide(g, new(u, 1.21f, .39f), new(.21f, .18f, .2f), i % 2 == 0 ? "ffbb30" : "ff7760");
        }
    }

    // Tudo o que a câmera aérea retira para mostrar o interior.
    Node3D Alto(Node3D pai, Vector3 p = default)
    {
        var g = Grupo(pai, "Cobertura", p);
        cobertura.Add(g);
        return g;
    }

    void Cobertura(Node3D pai, float r, float h)
    {
        var g = Alto(pai);
        float angulo = Atan2(h, r);
        foreach (int s in new[] { -1, 1 })
        {
            var telhado = Grupo(g, "Telhado", new(0, PeDireito + h, 0));
            telhado.RotateZ(-s * angulo);
            float comprimento = Sqrt(r * r + h * h) + .27f;
            f.Caixa(telhado, new(s * comprimento / 2, 0, 0), new(comprimento, .2f, 9), Telha);
            for (int i = -6; i <= 6; i++)
                f.Caixa(telhado, new(s * comprimento / 2, .12f, i * .7f), new(comprimento, .09f, .13f), "dd6239");
            f.Caixa(telhado, new(s * comprimento / 2, 0, 4.51f), new(comprimento, .29f, .17f), "ffcc7c");

            var oit = Grupo(g, "Oitão", new(0, PeDireito, s * 4), s < 0 ? 180 : 0);
            var t = new SurfaceTool();
            t.Begin(Mesh.PrimitiveType.Triangles);
            t.AddVertex(new(-r, 0, 0));
            t.AddVertex(new(0, h, 0));
            t.AddVertex(new(r, 0, 0));
            t.GenerateNormals();
            var painel = f.Peca(oit, t.Commit(), default, Vector3.One, "f2a653");
            painel.MaterialOverride = new StandardMaterial3D { AlbedoColor = new("f2a653"), CullMode = BaseMaterial3D.CullModeEnum.Disabled };
            f.Caixa(oit, default, new(2 * r, .24f, .34f), Cedro);
            var centro = new Vector3(0, h * .42f, .13f);
            f.Cilindro(oit, centro, 1.12f, .16f, Folha).RotateX(Pi / 2);
            f.Arco(oit, centro + Vector3.Back * .1f, .56f, .1f, Creme, 0, 360);
            f.Elipsoide(oit, centro + Vector3.Back * .13f, new(.45f,.45f,.14f), "ffbe3e");
            for (int i = 0; i < 8; i++)
            {
                var d = Vector3.Up.Rotated(Vector3.Back, Pi * i / 4);
                f.Elipsoide(oit, centro + d * .36f + Vector3.Back * .13f, new(.09f,.18f,.07f), Creme).RotateZ(Pi * i / 4);
            }
        }
        f.Caixa(g, new(0, PeDireito + h, 0), new(.32f,.34f,9.18f), "933e30");
        f.Caixa(g, new(0, 3.12f, 0), new(2*r,.11f,8), "edbe8d");
        foreach (float z in new[] { -3.7f, -1.45f, 1.45f, 3.7f })
            f.Caixa(g, new(0, 3, z), new(2*r,.18f,.22f), Cedro);
    }

    void Entrada(Node3D casa)
    {
        var g = Grupo(casa, "Alpendre", new(1.8f, 0, 4));
        f.Caixa(g, new(0, -.06f, .65f), new(3.32f, .12f, 1.3f), Pinho);
        var alto = Alto(casa);
        f.Caixa(alto, new(1.8f, 2.98f, 4.67f), new(3.64f, .13f, 1.65f), Folha).RotateX(.16f);
        for (int i = -4; i <= 4; i++)
            f.Caixa(alto, new(1.8f + i * .4f, 3.06f, 4.67f), new(.055f, .06f, 1.65f), "52a17b").RotateX(.16f);
        foreach (int s in new[] { -1, 1 })
        {
            float x = s * 1.47f;
            f.Caixa(g, new(x, 1.4f, 1.1f), new(.17f, 2.8f, .17f), Cedro);
            f.Caixa(g, new(x, .24f, 1.1f), new(.32f,.48f,.32f), "d79a60");
            f.Caixa(g, new(x * .86f, 2.58f, 1.1f), new(.11f,.75f,.12f), Pinho).RotateZ(-s * .75f);
            externas.Add(f.Lampada(g, new(x * .72f, 2.44f, 1.15f), .4f));
        }
        f.Caixa(g, new(0, 2.8f, 1.15f), new(3.43f,.14f,.18f), Madeira);
        f.Caixa(alto, new(-3.1f, 4.62f, -.83f), new(.86f, 3.04f, .85f), "bb6041");
        f.Caixa(alto, new(-3.1f, 6.1f, -.83f), new(1.08f, .24f, 1.07f), Cedro);
    }

    void Varanda(Node3D casa)
    {
        const float Fundo = 1.24f, Vao = .98f;
        var g = Grupo(casa, "Varanda", new(0, 0, -5.35f));
        f.Caixa(g, new(0,-.09f,0), new(9,.18f,2.7f), Pinho);
        f.Caixa(Alto(g), new(0,2.83f,0), new(9.4f,.16f,3), Folha).RotateX(-.11f);
        foreach (int s in new[] { -1, 1 })
        {
            f.Caixa(g, new(s * 4.36f, 1.34f, -Fundo), new(.19f, 2.68f, .19f), Madeira);
            f.Caixa(g, new(s * 4.36f, .96f, 0), new(.17f, .14f, 2.66f), Pinho);
            // O guarda-corpo termina nos dois lados da saída, alinhada com a porta da frente.
            float poste = PlantaBaixa.Passagem + s * Vao, canto = s * 4.36f, comprimento = Abs(canto - poste);
            f.Caixa(g, new(poste, .6f, -Fundo), new(.19f, 1.2f, .19f), Madeira);
            f.Caixa(g, new(poste, 1.23f, -Fundo), new(.27f, .08f, .27f), "d79a60");
            foreach (float y in new[] { .32f, .96f })
                f.Caixa(g, new((poste + canto) / 2, y, -Fundo), new(comprimento, .13f, .16f), Pinho);
            int barras = CeilToInt(comprimento) - 1;
            for (int i = 1; i <= barras; i++)
                f.Caixa(g, new(Lerp(poste, canto, i / (barras + 1f)), .49f, -Fundo), new(.13f, .98f, .13f), Madeira);
        }
        f.Caixa(g, new(PlantaBaixa.Passagem, -.05f, -1.6f), new(2.24f, .09f, .52f), "b9a88f");
        externas.Add(f.Lampada(g, new(-1.35f, 2.12f, .1f), .6f));
    }
}
