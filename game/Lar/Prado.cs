using Godot;
using System.Collections.Generic;
using static Godot.Mathf;

namespace Gearberry;

// Mato e flores do gramado. O desenho usa o próprio sorteio e não muda árvores nem rochas.
public partial class Passeio
{
    // Escondidos guarda os tufos cobertos agora, para mexer só nos que mudam.
    sealed record Canteiro(MultiMesh Malha, List<Transform3D> Formas, List<Vector2> Lugares, HashSet<int> Escondidos);
    readonly List<Canteiro> canteiros = new();
    int construidos;
    // Resumo das áreas da indústria, refeito só quando ela muda.
    (Industria? Dona, int Revisao, int Resumo) obrasAparadas;

    // As faces recebem a normal do gramado, para o mato não escurecer contra a luz.
    static void Lamina(SurfaceTool t, Vector3 pe, Vector3 ponta, float largura, Vector3 normal, Color cor)
    {
        var fora = (ponta - pe) with { Y = 0 };
        fora = fora.LengthSquared() < 1e-6f ? Vector3.Right : fora.Normalized();
        var lado = new Vector3(-fora.Z, 0, fora.X) * largura;
        Vector3[] b = [pe - lado - fora * largura * .5f, pe + lado - fora * largura * .5f, pe + fora * largura];
        for (int i = 0; i < 3; i++)
        {
            Vector3 a = b[i], c = b[(i + 1) % 3], meio = (a + c) / 2 - pe;
            if ((c - a).Cross(ponta - a).Dot(meio) > 0) (a, c) = (c, a);
            foreach (var p in new[] { a, c, ponta })
            {
                t.SetNormal(normal);
                t.SetColor(p == ponta ? cor : cor.Darkened(.28f));
                t.AddVertex(p);
            }
        }
    }

    static ArrayMesh Tufo()
    {
        var t = new SurfaceTool();
        t.Begin(Mesh.PrimitiveType.Triangles);
        for (int i = 0; i < 6; i++)
        {
            var fora = Vector3.Right.Rotated(Vector3.Up, Tau * i / 6 + .5f * (i % 2));
            Lamina(t, fora * .05f, fora * (i % 3 == 0 ? .13f : .36f) + Vector3.Up * (1 - .11f * i), .06f, (Vector3.Up + fora * .3f).Normalized(), Colors.White);
        }
        return t.Commit();
    }

    // Haste, cinco pétalas abertas em taça e miolo.
    static ArrayMesh Flor()
    {
        var t = new SurfaceTool();
        t.Begin(Mesh.PrimitiveType.Triangles);
        var topo = Vector3.Up * .82f;
        Lamina(t, default, topo, .02f, Vector3.Up, new Color("69a03f"));
        void Face(Vector3 a, Vector3 b, Vector3 c, Color cor)
        {
            foreach (var p in new[] { a, b, c, a, c, b }) { t.SetNormal(Vector3.Up); t.SetColor(cor); t.AddVertex(p); }
        }
        for (int i = 0; i < 5; i++)
        {
            Vector3 Volta(float giro, float raio, float altura) => topo + Vector3.Right.Rotated(Vector3.Up, Tau * (i + giro) / 5) * raio + Vector3.Up * altura;
            Face(topo, Volta(-.36f, .19f, .09f), Volta(0, .33f, .15f), Colors.White);
            Face(topo, Volta(0, .33f, .15f), Volta(.36f, .19f, .09f), new Color("eee8e2"));
            Face(topo + Vector3.Up * .15f, Volta(-.5f, .09f, .05f), Volta(.5f, .09f, .05f), new Color("ffc53d"));
        }
        return t.Commit();
    }

    void Prado()
    {
        var sorte = new System.Random(311);
        float R(float a, float b) => Lerp(a, b, sorte.NextSingle());
        var tufo = Tufo();
        var flor = Flor();
        var material = new StandardMaterial3D { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Roughness = 1, SpecularMode = BaseMaterial3D.SpecularModeEnum.Disabled };
        Color[] petalas = [new("fff8ea"), new("ffdf63"), new("ffc1cc"), new("d9c6ff")];
        void Plantar(float oeste, float leste, float norte, float sul, int tentativas)
        {
            List<(Transform3D, Color)> folhas = [], flores = [];
            for (int i = 0; i < tentativas; i++)
            {
                float x = R(oeste, leste), z = R(norte, sul);
                // As manchas do prado seguem a mesma variação de cor do gramado.
                float mancha = Sin(x * .31f + 2 * Sin(z * .17f)) * Cos(z * .27f + 1.1f * Cos(x * .13f));
                if (mancha < R(-1.1f, .5f)) continue;
                if (Integrado && (Abs(x - Estufa.X) < 2 && Abs(z - Estufa.Z) < 2 || QuintalSolar.NaGrade(x, z) ||
                    PlantaBaixa.Ocupa(x - PlantaBaixa.X, z - PlantaBaixa.Z) || Reservado(new(x, z)))) continue;
                if (Campo.Trilha(x, z) < 1.2f || Campo.Lago(x, z) < 1.13f || !Livre(new(x, z))) continue;
                var p = new Vector3(x, Campo.Altura(x, z) - .02f, z);
                float h = R(.13f, .34f);
                folhas.Add((new(new Basis(Vector3.Up, R(0, Tau)) * Basis.FromScale(new(h * 1.1f, h, h * 1.1f)), p),
                    Campo.Grama(x, z).Lerp(new Color("4e8f38"), R(.2f, .75f))));
                if (mancha < .3f || sorte.Next(3) > 0) continue;
                float s = R(.3f, .46f);
                var cor = petalas[(FloorToInt(x / 9) * 7 + FloorToInt(z / 8) * 5 & 3) is var c && sorte.Next(5) > 0 ? c : sorte.Next(4)];
                flores.Add((new(new Basis(Vector3.Up, R(0, Tau)) * new Basis(Vector3.Right, R(-.25f, .25f)) * Basis.FromScale(Vector3.One * s), p + new Vector3(R(-.2f, .2f), 0, R(-.2f, .2f))), cor));
            }
            Semear(tufo, folhas, material);
            Semear(flor, flores, material);
        }
        foreach (float x in new[] { -23f, 0 }) Plantar(x, x + 23, -28, 18, 3900);
        if (!Integrado) return;
        // A ala de expansão ganhou mato em trechos separados. A câmera descarta os que não vê.
        for (float x = Campo.Oeste; x < -24; x += 28.2f) Plantar(x, x + 28.2f, -28.5f, 17.5f, 2100);
    }

    void Semear(Mesh malha, List<(Transform3D Forma, Color Cor)> itens, Material material)
    {
        if (itens.Count == 0) return;
        var lote = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = malha, InstanceCount = itens.Count };
        var canteiro = new Canteiro(lote, [], [], []);
        for (int i = 0; i < itens.Count; i++)
        {
            var (forma, cor) = itens[i];
            lote.SetInstanceTransform(i, forma);
            lote.SetInstanceColor(i, cor);
            canteiro.Formas.Add(forma);
            canteiro.Lugares.Add(new(forma.Origin.X, forma.Origin.Z));
        }
        canteiros.Add(canteiro);
        AddChild(new MultiMeshInstance3D { Name = $"Mato{canteiros.Count}", Multimesh = lote, MaterialOverride = material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }

    // Peças repetidas que não mudam durante a partida.
    void Lote(List<Transform3D> itens, string cor)
    {
        var lote = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, InstanceCount = itens.Count,
            Mesh = new SphereMesh { Radius = .5f, Height = 1, RadialSegments = 5, Rings = 2 }
        };
        for (int i = 0; i < itens.Count; i++) lote.SetInstanceTransform(i, itens[i]);
        AddChild(new MultiMeshInstance3D { Multimesh = lote, MaterialOverride = f.Cor(cor) });
    }

    // O mato some sob as construções e volta quando elas saem.
    void Aparar()
    {
        if (RedeAtiva is not {} fazenda) return;
        var linha = fazenda.Linha;
        var resumo = new System.HashCode();
        for (int i = 0; i < linha.Modulos.Count; i++) resumo.Add(linha.Local(i));
        var industria = fazenda.Industria;
        if (obrasAparadas.Dona != industria || obrasAparadas.Revisao != industria.Revisao)
        {
            var areas = new System.HashCode();
            foreach (var obra in industria.Obras()) areas.Add(obra.Planta);
            obrasAparadas = (industria, industria.Revisao, areas.ToHashCode());
        }
        resumo.Add(obrasAparadas.Resumo);
        resumo.Add(fazenda.Decoracao);
        resumo.Add(fazenda.Decoracao.Revisao);
        int atual = resumo.ToHashCode();
        if (atual == construidos) return;
        construidos = atual;
        List<Area> cobertas = [];
        for (int i = 0; i < linha.Modulos.Count; i++) cobertas.Add(Area.Em(linha.Local(i).X, linha.Local(i).Z, 3, 3));
        foreach (var obra in industria.Obras()) cobertas.Add(obra.Planta);
        foreach (var enfeite in fazenda.Decoracao.Postos) cobertas.Add(enfeite.Planta);
        clima.Cobrir(industria.Galpoes.ConvertAll(static g => g.Planta));
        // Cada tufo só olha as áreas do seu trecho de quatro metros. Comparar todos com centenas de enfeites travava um quadro.
        const float trecho = 4, folga = .12f;
        Dictionary<Vector2I, List<Area>> trechos = [];
        foreach (var a in cobertas)
            for (int x = FloorToInt((a.X0 - folga) / trecho); x <= FloorToInt((a.X1 + folga) / trecho); x++)
                for (int z = FloorToInt((a.Z0 - folga) / trecho); z <= FloorToInt((a.Z1 + folga) / trecho); z++)
                {
                    if (!trechos.TryGetValue(new(x, z), out var perto)) trechos[new(x, z)] = perto = [];
                    perto.Add(a);
                }
        var some = new Transform3D(Basis.FromScale(Vector3.One * .0001f), Vector3.Down * 5);
        foreach (var c in canteiros)
            for (int i = 0; i < c.Lugares.Count; i++)
            {
                var p = c.Lugares[i];
                bool coberto = trechos.TryGetValue(new(FloorToInt(p.X / trecho), FloorToInt(p.Y / trecho)), out var perto) && perto.Exists(a => a.Tem(p.X, p.Y, folga));
                if (coberto ? c.Escondidos.Add(i) : c.Escondidos.Remove(i)) c.Malha.SetInstanceTransform(i, coberto ? some : c.Formas[i]);
            }
    }
}
