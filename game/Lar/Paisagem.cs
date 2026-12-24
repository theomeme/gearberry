using Godot;
using System.Collections.Generic;
using static Godot.Mathf;

namespace Gearberry;

// Tudo o que fica além da cerca. As malhas são criadas uma vez, sem colisão e sem sombra.
public sealed class Paisagem
{
    // Um pouco para dentro da malha de Campo.cs, que cobre a emenda.
    const float Oeste = -186, Leste = 38, Norte = -38, Sul = 38;
    static readonly float[] Aneis = [0, 1.7f, 6, 11, 18, 27, 37, 48, 61, 76, 93, 112, 133, 156, 181, 208, 237, 268, 300];
    static readonly Color[] Campos = [new("7fb048"), new("72a544"), new("93bb52"), new("6a9c46"), new("88b757"), new("c3b45c"), new("7aab4a")];
    readonly System.Random sorte = new(2029);
    readonly Node3D raiz = new() { Name = "Paisagem" };
    readonly List<Node3D> moinhos = [];
    public ShaderMaterial Nuvens { get; } = new() { Shader = GD.Load<Shader>("res://Lar/Nuvens.gdshader") };

    float R(float a, float b) => Lerp(a, b, sorte.NextSingle());

    static float Hash(int x, int y)
    {
        uint h = (uint)x * 374761393u + (uint)y * 668265263u;
        h = (h ^ (h >> 13)) * 1274126177u;
        return ((h ^ (h >> 16)) & 0xffff) / 65535f;
    }

    static float Ruido(float x, float y)
    {
        int i = FloorToInt(x), j = FloorToInt(y);
        float u = SmoothStep(0, 1, x - i), v = SmoothStep(0, 1, y - j);
        return Lerp(Lerp(Hash(i, j), Hash(i + 1, j), u), Lerp(Hash(i, j + 1), Hash(i + 1, j + 1), u), v);
    }

    static float Fora(float x, float z) => new Vector2(x - Clamp(x, Oeste, Leste), z - Clamp(z, Norte, Sul)).Length();

    // Colinas em três ondas, da mais baixa perto da cerca à mais alta junto da serra.
    public static float Altura(float x, float z)
    {
        float d = Fora(x, z);
        if (d <= 0) return Campo.Altura(x, z);
        float borda = Campo.Altura(Clamp(x, Oeste, Leste), Clamp(z, Norte, Sul));
        static float Crista(float d, float lugar, float largura) => Exp(-Pow((d - lugar) / largura, 2));
        return borda * (1 - SmoothStep(0, 40, d))
            + SmoothStep(0, 34, d) * (1.2f + 4.5f * Ruido(x / 47, z / 47) + 1.6f * Ruido(x / 19 + 5, z / 19))
            + Crista(d, 62, 25) * (3.5f + 9 * Ruido(x / 74 + 7, z / 74))
            + Crista(d, 152, 40) * (9 + 21 * Ruido(x / 105, z / 105 + 3))
            + SmoothStep(195, 292, d) * (17 + 25 * Ruido(x / 120 + 11, z / 120));
    }

    // Raios que saem do retângulo da fazenda. Os cantos se abrem em leque.
    static List<(Vector2 P, Vector2 N)> Contorno(float espaco, int leque)
    {
        List<(Vector2, Vector2)> raios = [];
        Vector2[] cantos = [new(Oeste, Norte), new(Leste, Norte), new(Leste, Sul), new(Oeste, Sul)];
        for (int lado = 0; lado < 4; lado++)
        {
            Vector2 a = cantos[lado], b = cantos[(lado + 1) % 4], n = (b - a).Normalized().Rotated(-Pi / 2);
            int partes = CeilToInt(a.DistanceTo(b) / espaco);
            for (int i = 0; i < partes; i++) raios.Add((a.Lerp(b, (float)i / partes), n));
            for (int i = 0; i < leque; i++) raios.Add((b, n.Rotated(Pi / 2 * i / leque)));
        }
        return raios;
    }

    static MeshInstance3D Malha(SurfaceTool t, string nome)
    {
        t.GenerateNormals();
        return new() { Name = nome, Mesh = t.Commit(), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            MaterialOverride = new StandardMaterial3D { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Roughness = 1, SpecularMode = BaseMaterial3D.SpecularModeEnum.Disabled } };
    }

    static SurfaceTool Facetas()
    {
        var t = new SurfaceTool();
        t.Begin(Mesh.PrimitiveType.Triangles);
        t.SetSmoothGroup(uint.MaxValue);
        return t;
    }

    // O apoio de árvores, casas e estrada vem da malha facetada, não da função contínua.
    const float Casa = 20;
    readonly Dictionary<(int, int), List<(Vector3 A, Vector3 B, Vector3 C)>> relevo = [];

    void Terra(SurfaceTool t, Vector3 a, Vector3 b, Vector3 c)
    {
        Triangulo(t, a, b, c, CorDoCampo((a + b + c) / 3));
        for (int i = FloorToInt(Min(a.X, Min(b.X, c.X)) / Casa); i <= FloorToInt(Max(a.X, Max(b.X, c.X)) / Casa); i++)
            for (int j = FloorToInt(Min(a.Z, Min(b.Z, c.Z)) / Casa); j <= FloorToInt(Max(a.Z, Max(b.Z, c.Z)) / Casa); j++)
            {
                if (!relevo.TryGetValue((i, j), out var lista)) relevo[(i, j)] = lista = [];
                lista.Add((a, b, c));
            }
    }

    float Chao(float x, float z)
    {
        if (Fora(x, z) <= 0) return Campo.Altura(x, z);
        if (relevo.TryGetValue((FloorToInt(x / Casa), FloorToInt(z / Casa)), out var lista))
            foreach (var (a, b, c) in lista)
            {
                float area = (b.X - a.X) * (c.Z - a.Z) - (c.X - a.X) * (b.Z - a.Z);
                if (Abs(area) < 1e-4f) continue;
                float u = ((x - a.X) * (c.Z - a.Z) - (c.X - a.X) * (z - a.Z)) / area;
                float v = ((b.X - a.X) * (z - a.Z) - (x - a.X) * (b.Z - a.Z)) / area;
                if (u >= -.001f && v >= -.001f && u + v <= 1.002f) return a.Y + u * (b.Y - a.Y) + v * (c.Y - a.Y);
            }
        return Altura(x, z);
    }

    static void Triangulo(SurfaceTool t, Vector3 a, Vector3 b, Vector3 c, Color cor)
    {
        foreach (var p in new[] { a, b, c })
        {
            t.SetColor(cor);
            t.AddVertex(p);
        }
    }

    Color CorDoCampo(Vector3 p)
    {
        float d = Fora(p.X, p.Z);
        int i = FloorToInt((p.X + 9 * Ruido(p.Z / 40, 2)) / 31), j = FloorToInt((p.Z + 9 * Ruido(p.X / 40, 8)) / 24);
        var talhao = Campos[(int)(Hash(i, j) * 6.99f)];
        return Campo.Grama(p.X, p.Z).Lerp(talhao, SmoothStep(6, 40, d)).Darkened(.05f * Hash(RoundToInt(p.X * 3), RoundToInt(p.Z * 3)));
    }

    void Colinas()
    {
        var t = Facetas();
        var raios = Contorno(8, 18);
        Vector3 Ponto(int k, int anel)
        {
            var (p, n) = raios[k % raios.Count];
            float d = Aneis[anel] + (anel < 2 || anel == Aneis.Length - 1 ? 0 : (Hash(k % raios.Count, anel) - .5f) * .5f * (Aneis[anel + 1] - Aneis[anel]));
            var q = p + n * d;
            // A borda fica enterrada. A emenda aparece onde a colina atravessa o gramado.
            return new(q.X, Altura(q.X, q.Y) - (anel == 0 ? 1.4f : anel == 1 ? .1f : 0), q.Y);
        }
        for (int k = 0; k < raios.Count; k++)
            for (int anel = 0; anel + 1 < Aneis.Length; anel++)
            {
                Vector3 a = Ponto(k, anel), b = Ponto(k + 1, anel), c = Ponto(k + 1, anel + 1), d = Ponto(k, anel + 1);
                if (a.DistanceSquaredTo(b) < .01f) Terra(t, a, d, c);
                else if ((k + anel) % 2 == 0) { Terra(t, a, c, b); Terra(t, a, d, c); }
                else { Terra(t, a, d, b); Terra(t, b, d, c); }
            }
        raiz.AddChild(Malha(t, "Colinas"));
    }

    void Serra(string nome, float distancia, float baixo, float alto, string cor, int semente)
    {
        var t = Facetas();
        var raios = Contorno(15, 30);
        var tinta = new Color(cor);
        // Cristas longas e arredondadas, com poucos picos.
        float Perfil(int k) => Lerp(baixo, alto, .55f * Ruido(k / 9f, semente) + .3f * Ruido(k / 3.6f, semente + 20) + .15f * Hash(k, semente + 40));
        Vector3 Ponto(int k, float recuo, float parte)
        {
            k %= raios.Count;
            var (p, n) = raios[k];
            var q = p + n * (distancia - recuo + 16 * Hash(k, semente + 5));
            return new(q.X, Perfil(k) * parte * (parte > .9f ? 1 : .82f + .36f * Hash(k, semente + 9)), q.Y);
        }
        for (int k = 0; k < raios.Count; k++)
            foreach (var (r0, h0, r1, h1) in new[] { (120f, 0f, 78f, .36f), (78f, .36f, 32f, .74f), (32f, .74f, 0f, 1f) })
            {
                Vector3 a = Ponto(k, r0, h0), b = Ponto(k + 1, r0, h0), c = Ponto(k + 1, r1, h1), d = Ponto(k, r1, h1);
                Triangulo(t, a, c, b, tinta.Darkened(.03f * Hash(k, 3)));
                Triangulo(t, a, d, c, tinta.Lightened(.03f * Hash(k, 9)));
            }
        raiz.AddChild(Malha(t, nome));
    }

    // Copia a malha do kit e deixa a cor da copa por conta de cada instância.
    static ArrayMesh Arvore(string arquivo)
    {
        var cena = GD.Load<PackedScene>($"res://Modelos/{arquivo}.glb").Instantiate<Node3D>();
        var original = cena as MeshInstance3D ?? (MeshInstance3D)cena.FindChildren("*", "MeshInstance3D", true, false)[0];
        var malha = (ArrayMesh)original.Mesh.Duplicate();
        malha.SurfaceSetMaterial(0, new StandardMaterial3D { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Roughness = 1 });
        malha.SurfaceSetMaterial(1, new StandardMaterial3D { AlbedoColor = new("7d4a30"), Roughness = 1 });
        cena.Free();
        return malha;
    }

    // Setores separados deixam a câmera descartar o que está fora da vista e simplificar o que está longe.
    void Lote(string nome, Mesh malha, List<(Transform3D Forma, Color Cor)> itens, Material? material = null, float setor = 95)
    {
        var grupo = new Node3D { Name = nome };
        raiz.AddChild(grupo);
        var setores = new Dictionary<(int, int), List<(Transform3D Forma, Color Cor)>>();
        foreach (var item in itens)
        {
            var chave = (FloorToInt(item.Forma.Origin.X / setor), FloorToInt(item.Forma.Origin.Z / setor));
            if (!setores.TryGetValue(chave, out var parte)) setores[chave] = parte = [];
            parte.Add(item);
        }
        foreach (var parte in setores.Values)
        {
            var lote = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = malha, InstanceCount = parte.Count };
            for (int i = 0; i < parte.Count; i++)
            {
                lote.SetInstanceTransform(i, parte[i].Forma);
                lote.SetInstanceColor(i, parte[i].Cor);
            }
            grupo.AddChild(new MultiMeshInstance3D { Multimesh = lote, MaterialOverride = material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }
    }

    Transform3D Plantada(float x, float z, Vector3 tamanho) =>
        new(new Basis(Vector3.Up, R(0, Tau)) * Basis.FromScale(tamanho), new(x, Chao(x, z) - .12f, z));

    static bool NaFazenda(float x, float z, float folga = 1.6f) =>
        x > Campo.Oeste - folga && x < Campo.Leste + folga && z > Campo.Norte - folga && z < Campo.Sul + folga;

    void Vegetacao()
    {
        List<(Transform3D, Color)> carvalhos = [], pinheiros = [], frutiferas = [], moitas = [];
        Color[] folhas = [new("6f9f45"), new("5c9148"), new("85ab47"), new("4f8450"), new("9bb551")];
        void Plantar(float x, float z, bool pinho, float s)
        {
            if (NaFazenda(x, z)) return;
            if (pinho) pinheiros.Add((Plantada(x, z, new Vector3(1, R(1.05f, 1.35f), 1) * s), new Color("2f6e58").Lerp(new Color("4a8560"), R(0, 1))));
            else carvalhos.Add((Plantada(x, z, new Vector3(1, R(.86f, 1.1f), 1) * s), folhas[sorte.Next(folhas.Length)]));
        }
        var raios = Contorno(8, 18);
        // Bosques espalhados pelas encostas.
        for (int i = 0; i < 74; i++)
        {
            var (p, n) = raios[sorte.Next(raios.Count)];
            var centro = p + n * (4 + 170 * Pow(R(0, 1), 1.5f)) + new Vector2(R(-14, 14), R(-14, 14));
            bool pinho = sorte.Next(3) == 0;
            int quantos = sorte.Next(5, 14);
            for (int j = 0; j < quantos; j++)
            {
                var q = centro + Vector2.Right.Rotated(R(0, Tau)) * R(1, 15);
                Plantar(q.X, q.Y, pinho ^ sorte.Next(6) == 0, R(4.2f, 7.6f));
            }
        }
        // A faixa entre a cerca e as colinas acompanha as duas margens da ala oeste.
        for (float x = Campo.Oeste - 14; x < -24; x += R(3.4f, 9))
            foreach (int lado in new[] { -1, 1 })
            {
                float z = lado < 0 ? Campo.Norte - R(2.5f, 12) : Campo.Sul + R(2.5f, 15);
                Plantar(x + R(-1, 1), z, sorte.Next(4) == 0, R(3.6f, 6.4f));
                if (sorte.Next(3) > 0) Moita(x + R(-3, 3), lado < 0 ? Campo.Norte - R(1.2f, 4) : Campo.Sul + R(1.2f, 4));
            }
        for (float z = Campo.Norte - 6; z < Campo.Sul + 8; z += R(3, 7)) Plantar(Campo.Oeste - R(3, 14), z, sorte.Next(4) == 0, R(3.8f, 6.6f));
        void Moita(float x, float z)
        {
            if (NaFazenda(x, z, .6f)) return;
            float s = R(.8f, 2.3f);
            moitas.Add((Plantada(x, z, new(s * 1.3f, s, s * 1.2f)), folhas[sorte.Next(4)].Darkened(.12f)));
        }
        foreach (var (p, n) in Contorno(3.1f, 5))
            if (sorte.Next(3) > 0) Moita(p.X + n.X * R(-3, 6), p.Y + n.Y * R(-3, 6));
        // Pomares em fileiras, como nas artes conceituais.
        for (int i = 0; i < 15; i++)
        {
            var (p, n) = raios[(i * raios.Count / 15 + sorte.Next(4)) % raios.Count];
            var inicio = p + n * R(26, 66);
            var fila = n.Rotated(Pi / 2 + R(-.35f, .35f));
            var tom = i % 3 == 0 ? new Color("a9c257") : i % 3 == 1 ? new Color("e8c7c1") : new Color("82b04c");
            for (int a = 0; a < 5; a++)
                for (int b = -4; b <= 4; b++)
                {
                    var q = inicio + n * (a * 5.4f) + fila * (b * 4.6f);
                    frutiferas.Add((Plantada(q.X, q.Y, new Vector3(1.15f, .88f, 1.15f) * R(2.7f, 3.4f)), tom.Lightened(R(0, .12f))));
                }
        }
        // Ciprestes marcam as estradas até as casas distantes.
        for (int i = 0; i < 9; i++)
        {
            var (p, n) = raios[sorte.Next(raios.Count)];
            var de = p + n * R(38, 90);
            var rumo = n.Rotated(R(-1.2f, 1.2f));
            for (int j = 0; j < 7; j++)
            {
                var q = de + rumo * (j * 6.5f);
                pinheiros.Add((Plantada(q.X, q.Y, new(3, 7.4f, 3)), new Color("35695a")));
            }
        }
        // O sorteio acima não muda. O pátio da feira só retira o que caiu nele.
        foreach (var lista in new[] { carvalhos, pinheiros, frutiferas, moitas }) lista.RemoveAll(static i => Praca.Clareira(i.Item1.Origin.X, i.Item1.Origin.Z));
        Lote("Carvalhos", Arvore("tree_oak"), carvalhos);
        Lote("Pinheiros", Arvore("tree_pine"), pinheiros);
        Lote("Pomares", Arvore("tree_oak"), frutiferas);
        Lote("Moitas", new SphereMesh { Radius = .5f, Height = 1, RadialSegments = 7, Rings = 3 }, moitas,
            new StandardMaterial3D { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Roughness = 1 });
    }

    void Casas()
    {
        // Volume, telhado e chaminé em uma malha só. A cor de cada parte fica nos vértices.
        var t = Facetas();
        void Face(Color cor, params Vector3[] p) { for (int i = 2; i < p.Length; i++) Triangulo(t, p[0], p[i - 1], p[i], cor); }
        void Bloco(Vector3 a, Vector3 b, Color cor)
        {
            Face(cor, new(a.X, b.Y, b.Z), new(b.X, b.Y, b.Z), new(b.X, a.Y, b.Z), new(a.X, a.Y, b.Z));
            Face(cor, new(b.X, b.Y, a.Z), new(a.X, b.Y, a.Z), new(a.X, a.Y, a.Z), new(b.X, a.Y, a.Z));
            Face(cor, new(b.X, b.Y, b.Z), new(b.X, b.Y, a.Z), new(b.X, a.Y, a.Z), new(b.X, a.Y, b.Z));
            Face(cor, new(a.X, b.Y, a.Z), new(a.X, b.Y, b.Z), new(a.X, a.Y, b.Z), new(a.X, a.Y, a.Z));
            Face(cor, new(a.X, b.Y, a.Z), new(b.X, b.Y, a.Z), new(b.X, b.Y, b.Z), new(a.X, b.Y, b.Z));
        }
        Color parede = new("f4e2bd"), telha = new("c4553a"), escura = new("7a4631");
        Bloco(new(-3, -2, -2), new(3, 2.6f, 2), parede);
        Bloco(new(1.3f, 3, -.9f), new(2, 5.6f, -.2f), escura);
        Bloco(new(-.5f, -.5f, 1.95f), new(.5f, 1.7f, 2.06f), escura);
        foreach (int s in new[] { -1, 1 })
        {
            Vector3 a = new(-3.4f, 2.4f, s * 2.5f), b = new(3.4f, 2.4f, s * 2.5f), c = new(3.4f, 4.7f, 0), d = new(-3.4f, 4.7f, 0);
            if (s > 0) Face(telha, d, c, b, a); else Face(telha.Lightened(.08f), c, d, a, b);
            Bloco(new(s * 1.7f - .45f, .9f, 1.95f), new(s * 1.7f + .45f, 1.8f, 2.05f), new Color("5b8fa0"));
            if (s > 0) Face(parede, new(3, 2.6f, 2), new(3, 4.6f, 0), new(3, 2.6f, -2));
            else Face(parede, new(-3, 2.6f, -2), new(-3, 4.6f, 0), new(-3, 2.6f, 2));
        }
        t.GenerateNormals();
        List<(Transform3D, Color)> lugares = [];
        foreach (var (x, z) in new[] { (-31f, -96f), (-22, -101), (-41, -92), (74, -74), (83, -69), (66, 88), (75, 82), (58, 95), (-92, 84), (-101, 89), (-118, -92), (-258, -18), (-262, -7) })
            lugares.Add((new(new Basis(Vector3.Up, Atan2(-10 - x, -z) + R(-.4f, .4f)) * Basis.FromScale(Vector3.One * R(1.1f, 1.5f)), new(x, Chao(x, z) + .3f, z)), Colors.White));
        Lote("Casas", t.Commit(), lugares, new StandardMaterial3D { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Roughness = 1 });
        // Moinhos no alto das colinas, voltados para a fazenda.
        var modelo = GD.Load<PackedScene>("res://Modelos/building_windmill_red.glb");
        foreach (var (x, z, s) in new[] { (-52f, -101f, 15f), (92, 63, 14), (-250, 22, 15) })
        {
            var moinho = modelo.Instantiate<Node3D>();
            raiz.AddChild(moinho);
            moinho.Position = new(x, Chao(x, z) - .3f, z);
            moinho.Scale = Vector3.One * s;
            moinho.RotateY(Atan2(-6 - x, -4 - z));
            foreach (GeometryInstance3D parte in moinho.FindChildren("*", "GeometryInstance3D", true, false))
                parte.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            moinhos.Add((Node3D)moinho.FindChild("*fan*", true, false));
        }
    }

    // A estrada da porteira continua até a vila da colina.
    void Estrada()
    {
        var t = Facetas();
        Vector2[] curva = [new(.4f, 36), new(-3, 48), new(4, 60), new(19, 68), new(34, 71), new(49, 80), new(64, 84)];
        var pontos = new List<Vector2>();
        for (int i = 0; i + 1 < curva.Length; i++)
        {
            Vector2 a = curva[Max(0, i - 1)], b = curva[i], c = curva[i + 1], d = curva[Min(curva.Length - 1, i + 2)];
            for (int j = 0; j < 10; j++) pontos.Add(b.CubicInterpolate(c, a, d, j / 10f));
        }
        Vector3 Beira(int i, int lado)
        {
            var rumo = (pontos[Min(i + 1, pontos.Count - 1)] - pontos[Max(i - 1, 0)]).Normalized();
            var p = pontos[i] + rumo.Rotated(Pi / 2) * lado * 1.15f;
            return new(p.X, Chao(p.X, p.Y) + .16f, p.Y);
        }
        for (int i = 0; i + 1 < pontos.Count; i++)
        {
            Vector3 a = Beira(i, 1), b = Beira(i, -1), c = Beira(i + 1, -1), d = Beira(i + 1, 1);
            var cor = new Color("e0b57c").Darkened(.07f * Hash(i, 4));
            Triangulo(t, a, b, c, cor);
            Triangulo(t, a, c, d, cor);
        }
        raiz.AddChild(Malha(t, "Estrada"));
    }

    // A cerca explica o limite do passeio. Cada módulo se inclina junto com o terreno.
    void Cerca(List<(Vector2 Centro, float Raio)> obstaculos)
    {
        var t = new SurfaceTool();
        t.Begin(Mesh.PrimitiveType.Triangles);
        void Peca(Vector3 p, Vector3 tamanho) => t.AppendFrom(new BoxMesh { Size = tamanho }, 0, new Transform3D(Basis.Identity, p));
        Peca(new(0, .5f, 0), new(.058f, 1.2f, .15f));
        Peca(new(0, 1.13f, 0), new(.082f, .07f, .21f));
        foreach (float y in new[] { .42f, .84f }) Peca(new(.5f, y, 0), new(1, .13f, .07f));
        const float Folga = .42f, Passo = 2.45f;
        Vector2[] cantos = [new(Campo.Oeste - Folga, Campo.Norte - Folga), new(Campo.Leste + Folga, Campo.Norte - Folga),
            new(Campo.Leste + Folga, Campo.Sul + Folga), new(Campo.Oeste - Folga, Campo.Sul + Folga)];
        List<Transform3D> formas = [];
        void Fila(Vector2 a, Vector2 b)
        {
            int partes = Max(1, RoundToInt(a.DistanceTo(b) / Passo));
            for (int i = 0; i < partes; i++)
            {
                Vector2 p = a.Lerp(b, (float)i / partes), q = a.Lerp(b, (i + 1f) / partes), meio = (p + q) / 2;
                // O vão da porteira.
                if (Abs(meio.Y - Campo.Sul - Folga) < .1f && Abs(meio.X) < 2.6f) continue;
                if (obstaculos.Exists(o => o.Centro.DistanceTo(meio) < 1.25f)) continue;
                var de = new Vector3(p.X, Campo.Altura(p.X, p.Y), p.Y);
                var para = new Vector3(q.X, Campo.Altura(q.X, q.Y), q.Y);
                var eixo = para - de;
                formas.Add(new(new Basis(eixo, Vector3.Up, eixo.Cross(Vector3.Up).Normalized()), de));
            }
        }
        for (int lado = 0; lado < 4; lado++) Fila(cantos[lado], cantos[(lado + 1) % 4]);
        // O pátio da feira, com o vão da cancela para a estrada.
        float norte = Campo.Sul + Folga;
        Fila(new(Praca.Oeste, norte), new(Praca.Oeste, Praca.Sul));
        Fila(new(Praca.Oeste, Praca.Sul), new(Praca.VaoOeste, Praca.Sul));
        Fila(new(Praca.VaoLeste, Praca.Sul), new(Praca.Leste, Praca.Sul));
        Fila(new(Praca.Leste, Praca.Sul), new(Praca.Leste, norte));
        var lote = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = t.Commit(), InstanceCount = formas.Count };
        for (int i = 0; i < formas.Count; i++) lote.SetInstanceTransform(i, formas[i]);
        raiz.AddChild(new MultiMeshInstance3D { Name = "Cerca", Multimesh = lote, MaterialOverride = new StandardMaterial3D { AlbedoColor = new("b77f4c"), Roughness = .9f } });
    }

    void Porteira()
    {
        var g = new Node3D { Name = "Porteira", Position = new(0, Campo.Altura(0, Campo.Sul + .42f), Campo.Sul + .42f) };
        raiz.AddChild(g);
        var f = new Oficina(simples: true);
        foreach (int s in new[] { -1, 1 })
        {
            f.Caixa(g, new(s * 2.45f, 1.55f, 0), new(.26f, 3.5f, .26f), Oficina.Madeira);
            f.Caixa(g, new(s * 2.45f, 3.36f, 0), new(.4f, .12f, .4f), "d79a60");
            // As folhas ficam abertas para fora: a do lado da feira dobra junto da cerca e a outra acompanha o pátio.
            var folha = Oficina.Grupo(g, "Folha", new(s * 2.33f, 0, .12f), s < 0 ? -170 : 97);
            for (int i = 0; i < 4; i++) f.Caixa(folha, new(-s * 1.13f, .3f + i * .3f, 0), new(2.3f, .11f, .07f), Oficina.Pinho);
            f.Caixa(folha, new(-s * 1.13f, .75f, .02f), new(2.4f, .11f, .06f), Oficina.Pinho).RotateZ(s * .4f);
            f.Caixa(folha, new(-s * 2.23f, .75f, 0), new(.11f, 1.2f, .1f), Oficina.Madeira);
        }
        f.Caixa(g, new(0, 2.98f, 0), new(5.2f, .2f, .2f), Oficina.Madeira);
        f.Caixa(g, new(0, 2.5f, 0), new(2.7f, .62f, .1f), "26705e");
        foreach (int s in new[] { -1, 1 })
        {
            f.Haste(g, new(s * 1.05f, 2.8f, 0), new(s * 1.05f, 2.98f, 0), .05f, Oficina.Ferro);
            var nome = new Label3D { Text = "GEARBERRY", Position = new(0, 2.5f, s * .06f), FontSize = 64, PixelSize = .0058f, Modulate = new("ffe5b4"), OutlineSize = 0, DoubleSided = false };
            if (s < 0) nome.RotateY(Pi);
            g.AddChild(nome);
        }
    }

    void Ceu()
    {
        var cena = GD.Load<PackedScene>("res://Modelos/cloud_big.glb").Instantiate<Node3D>();
        var original = cena as MeshInstance3D ?? (MeshInstance3D)cena.FindChildren("*", "MeshInstance3D", true, false)[0];
        List<(Transform3D, Color)> nuvens = [];
        for (int i = 0; i < 36; i++)
        {
            float x = -470 + 780 * (i + R(0, .8f)) / 36;
            float z = (i % 2 == 0 ? -1 : 1) * R(95, 330) - 10;
            float s = R(11, 21) * (1 + Abs(z) / 420);
            nuvens.Add((new(new Basis(Vector3.Up, R(0, Tau)) * Basis.FromScale(new(s, s * R(.5f, .72f), s)), new(x, R(62, 100) + Abs(z) * .16f, z)), Colors.White));
        }
        // O vento desloca as nuvens no shader. O volume precisa cobrir o percurso inteiro.
        Lote("Nuvens", original.Mesh, nuvens, Nuvens, 5000);
        foreach (MultiMeshInstance3D lote in raiz.GetNode("Nuvens").GetChildren())
            lote.CustomAabb = new(new(-600, 30, -450), new(1000, 220, 900));
        cena.Free();
    }

    public Paisagem(Node3D pai, List<(Vector2 Centro, float Raio)> obstaculos)
    {
        pai.AddChild(raiz);
        Colinas();
        Serra("Serra", 366, 22, 82, "7fb39f", 1);
        Serra("SerraDistante", 470, 66, 168, "8ab4dc", 60);
        Vegetacao();
        Casas();
        Estrada();
        Cerca(obstaculos);
        Porteira();
        Ceu();
    }

    public void Girar(float dt)
    {
        foreach (var pas in moinhos) pas.RotateZ(dt * .42f);
    }
}
