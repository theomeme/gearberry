using Godot;
using static Gearberry.Oficina;
namespace Gearberry;

// Os GLBs do Furniture Kit têm origens e unidades diferentes. Cada peça é
// centralizada no piso antes de receber as dimensões da planta em metros.
public sealed class Mobiliario(Oficina f)
{
    const string Salvia = "51836a", Mel = "e9a246", Argila = "d86847", Marfim = "fff0c6";
    void Movel(Node3D pai, string nome, Vector3 pos, Vector3 tamanho, float giro = 0, string tecido = Salvia)
    {
        var baseMovel = Grupo(pai, nome, pos, giro);
        var modelo = GD.Load<PackedScene>($"res://Modelos/Kenney/{nome}.glb").Instantiate<Node3D>();
        baseMovel.AddChild(modelo);
        var inversa = baseMovel.GlobalTransform.AffineInverse();
        Aabb? volume = null;
        foreach (MeshInstance3D parte in modelo.FindChildren("*", "MeshInstance3D", true, false))
        {
            var caixa = inversa * parte.GlobalTransform * parte.GetAabb();
            volume = volume?.Merge(caixa) ?? caixa;
            for (int i = 0; i < parte.Mesh.GetSurfaceCount(); i++)
            {
                var material = parte.GetActiveMaterial(i)?.ResourceName;
                var cor = material switch
                {
                    "wood" when nome.StartsWith("kitchen") => Salvia,
                    "wood" when nome.Contains("plant", System.StringComparison.OrdinalIgnoreCase) => "ca6c43",
                    "wood" => "b97643",
                    "woodDark" => "70402d",
                    "carpet" => tecido,
                    "carpetDarker" => "973f32",
                    "carpetWhite" => Marfim,
                    "metal" when nome == "kitchenStove" => "384951",
                    "metal" when nome == "books" => Mel,
                    "metal" => "efbc70",
                    "metalMedium" => "407069",
                    "metalLight" => "f6e3b6",
                    "glass" or "metalDark" => "263c39",
                    "plant" => "7bad48",
                    "lamp" => Luz,
                    _ => Marfim
                };
                parte.SetSurfaceOverrideMaterial(i, f.Material(cor));
            }
        }
        var limites = volume!.Value;
        modelo.Position -= limites.GetCenter() * new Vector3(1, 0, 1) + Vector3.Up * limites.Position.Y;
        baseMovel.Scale = tamanho / limites.Size;
    }

    void Vaso(Node3D pai, Vector3 pos, float h, string tipo = "pottedPlant") =>
        Movel(pai, tipo, pos, new(h * .51f, h, h * .51f), 25);

    void Livros(Node3D pai, Vector3 pos, float giro = 0) =>
        Movel(pai, "books", pos, new(.54f, .36f, .29f), giro, Argila);

    public void Decorar(Node3D casa, Node3D sala)
    {
        Cozinha(Grupo(casa, "Cozinha", new(-4.04f, 0, -1.09f), 90));
        var mesa = Grupo(casa, "Mesa", new(-2.48f, 0, 1.92f));
        Movel(mesa, "tableRound", default, new(1.54f, .8f, 1.54f));
        Movel(mesa, "chairRounded", new(0, 0, -1.05f), new(.48f, .98f, .48f));
        Movel(mesa, "chairRounded", new(.96f, 0, 0), new(.48f, .98f, .48f), -90);
        Vaso(mesa, new(0, .8f, 0), .48f, "plantSmall1");
        f.Lampada(mesa, new(0, 2.22f, 0), 2);
        Movel(casa, "rugRounded", new(.08f, 0, -.4f), new(4.15f, .024f, 2.45f), 90, "e9aa5a");
        Movel(casa, "benchCushion", new(-1.35f, 0, -3.39f), new(2.31f, .78f, .83f));
        Movel(casa, "pillow", new(-2.03f, .404f, -3.51f), new(.48f, .46f, .24f), 19, Mel);
        Movel(casa, "loungeSofa", new(-2.48f, 0, 3.41f), new(2.48f, 1.08f, .92f), 180, Argila);
        Vaso(casa, new(.29f, 0, -3.43f), 1.21f);
        Vaso(casa, new(3.65f, 0, 2.8f), 1.72f);
        Vaso(casa, new(-3.9f, 0, -6), 1.45f);
        Vaso(casa, new(3.9f, 0, -6), 1.45f);
        Movel(casa, "benchCushion", new(-1.35f, 0, -4.57f), new(2.31f, .78f, .83f), 180, Mel);
        var oficina = Grupo(casa, "Oficina", new(4.02f, 0, -2.61f), -90);
        Movel(oficina, "desk", default, new(2.14f, .9f, .86f));
        Movel(oficina, "stoolBar", new(0, 0, .51f), new(.5f, .67f, .5f));
        Movel(oficina, "radio", new(.39f, .9f, -.09f), new(.77f, .56f, .29f));
        Movel(oficina, "lampRoundTable", new(-.69f, .9f, 0), new(.4f, .68f, .4f));
        f.Caixa(oficina, new(0, 1.95f, -.27f), new(2.1f, .085f, .37f), Pinho);
        Livros(oficina, new(-.53f, 2, -.29f));
        Vaso(oficina, new(.69f, 2, -.24f), .49f, "plantSmall2");
        f.Caixa(casa, new(-2.48f, 1.96f, 3.78f), new(2.64f, .12f, .34f), Madeira);
        Livros(casa, new(-2.76f, 2.02f, 3.71f), 180);
        Vaso(casa, new(-1.63f, 2.02f, 3.73f), .46f, "plantSmall1");
        f.Caixa(casa, new(-2.86f, 2.7f, -3.72f), new(.71f, .1f, .48f), Madeira);
        Vaso(casa, new(-2.86f, 2.75f, -3.7f), .42f, "plantSmall1");
        Hera(casa, new(-3.02f, 2.72f, -3.44f));
        f.LuzLocal(casa, new(-3.1f, 1.65f, -2.47f), 2.7f, .72f);
        f.LuzLocal(casa, new(3.39f, 1.38f, -2.8f), 2.19f, .65f);
        Dormitorio(sala);
    }

    void Cozinha(Node3D g)
    {
        string[] partes = ["kitchenCabinetDrawer", "kitchenSink", "kitchenStove", "kitchenCabinet"];
        for (int i = 0; i < 4; i++)
            Movel(g, partes[i], new((i - 1.5f) * .884f, 0, 0), new(.88f, i == 1 ? 1.01f : .93f, .89f));
        foreach (int lado in new[] { -1, 1 })
            Movel(g, "kitchenCabinetUpperDouble", new(lado * 1.33f, 1.61f, -.19f), new(.89f, .84f, .46f));
        Movel(g, "kitchenFridge", new(2.21f, 0, 0), new(.86f, 1.92f, .79f));
        Movel(g, "kitchenCoffeeMachine", new(-1.31f, .93f, 0), new(.43f, .43f, .44f));
        Movel(g, "toaster", new(1.32f, .93f, .05f), new(.4f, .29f, .24f));
        foreach (int lado in new[] { -1, 1 })
            f.Caixa(g, new(lado * 1.63f, 1.69f, -.45f), new(.09f, 1.58f, .12f), Madeira);
        f.Caixa(g, new(0, 1.72f, -.21f), new(1.77f, .085f, .41f), Pinho);
        Vaso(g, new(-.51f, 1.77f, -.19f), .53f, "plantSmall2");
        Livros(g, new(.35f, 1.77f, -.19f));
    }

    void Hera(Node3D pai, Vector3 p)
    {
        for (int i = 0; i < 3; i++)
        {
            int n = i == 1 ? 6 : 4;
            for (int j = 0; j < n; j++)
            {
                float lado = (j % 2 == 0 ? 1 : -1);
                var folha = f.Elipsoide(pai, p + new Vector3(.16f * i + .052f * lado, -.118f * j, .035f * i),
                    new(.16f, .21f, .093f), (j + i) % 3 == 0 ? "95b849" : "4c8546");
                folha.RotateZ(lado * .48f);
            }
        }
    }

    void Dormitorio(Node3D sala)
    {
        Movel(sala, "rugRound", new(.32f, 0, .38f), new(4.13f, .025f, 4.13f), 0, "daa256");
        var camas = Grupo(sala, "Camas", new(3.31f, 0, -1.42f), -90);
        foreach (int s in new[] { -1, 1 })
        {
            float x = s * .96f;
            Movel(camas, "sideTableDrawers", new(x, 0, 0), new(1.90f, .78f, 1.11f));
            Movel(camas, "bedSingle", new(x, .78f, .04f), new(1.08f, .5f, 1.84f), s * 90, s == 1 ? Mel : Argila);
            f.Caixa(camas, new(x, 2.42f, -.15f), new(1.91f, .11f, .92f), Pinho);
            Vaso(camas, new(x, 2.48f, -.13f), .53f, "plantSmall2");
        }
        var rampa = Grupo(camas, "Rampa", new(-.45f, .43f, 1.29f));
        rampa.RotationDegrees = new(25, 0, 0);
        f.Caixa(rampa, default, new(.82f, .10f, 1.87f), Pinho);
        for (int i = -4; i <= 4; i++) f.Caixa(rampa, new(0, .068f, .19f * i), new(.81f, .05f, .058f), Madeira);
        Movel(sala, "loungeSofa", new(-3.41f, 0, -2.39f), new(2.28f, 1.16f, .95f), 90, Salvia);
        Movel(sala, "pillow", new(-3.47f, .59f, -3.13f), new(.5f, .48f, .22f), 105, Argila);
        Movel(sala, "bookcaseOpenLow", new(-2, 0, -3.52f), new(1.4f, .97f, .63f));
        // Trenzinho de madeira com as cores dos recursos da rede.
        var trem = Grupo(sala, "Trenzinho", new(-1.73f, 1.07f, -3.46f));
        f.Caixa(trem, default, new(.63f, .09f, .25f), Argila);
        f.Caixa(trem, new(.14f, .15f, 0), new(.25f, .31f, .23f), Salvia);
        f.Caixa(trem, new(.14f, .32f, 0), new(.32f, .06f, .29f), Mel);
        f.Cilindro(trem, new(-.19f, .12f, 0), .11f, .16f, Mel);
        for (int i = -1; i <= 1; i++)
            f.Cilindro(trem, new(i * .22f, -.025f, .117f), .15f, .065f, Nogueira).RotateX(Mathf.Pi / 2);
        Livros(sala, new(-2.25f, .32f, -3.45f));
        Livros(sala, new(-2.37f, .97f, -3.49f));
        Vaso(sala, new(1.47f, 0, -3.46f), 1.34f);
        Vaso(sala, new(3.24f, 0, 2.69f), 1.8f);
        f.Lampada(sala, new(2.57f, 2.46f, 1.45f), 1.52f);
        f.LuzLocal(sala, new(-2.47f, 1.87f, -1.89f), 2.95f, .52f);
        var pata = Grupo(sala, "Pata", new(0, 2.21f, -3.84f));
        f.Elipsoide(pata, default, new(1.22f, 1.22f, .15f), Musgo);
        f.Arco(pata, new(0, 0, .046f), .59f, .061f, Latao, 0, 360);
        f.Elipsoide(pata, new(0, -.12f, .086f), new(.48f, .34f, .05f), Creme);
        for (int i = 0; i < 4; i++)
            f.Elipsoide(pata, new((i - 1.5f) * .21f, i == 0 || i == 3 ? .064f : .237f, .084f), new(.15f, .20f, .056f), Creme).RotateZ((1.5f - i) * .36f);
        foreach (int lado in new[] { -1, 1 })
        {
            f.Caixa(sala, new(lado * 2.26f, 2.42f, -3.71f), new(2.04f, .09f, .46f), Madeira);
            Hera(sala, new(lado * 2.63f - .16f, 2.48f, -3.4f));
            Vaso(sala, new(lado * 2.83f, 2.47f, -3.68f), .58f, "plantSmall1");
            Livros(sala, new(lado * 1.83f, 2.47f, -3.69f));
        }
    }
}
