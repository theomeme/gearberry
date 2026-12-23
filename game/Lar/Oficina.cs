using Godot;
using System.Collections.Generic;
using System;

namespace Gearberry;

// Primitivas compartilhadas. Os móveis usam coordenadas locais em metros.
public sealed class Oficina(bool simples = false)
{
    readonly Dictionary<string, Material> materiais = new();
    readonly BoxMesh caixa = new();
    readonly SphereMesh esfera = new() { RadialSegments = simples ? 10 : 18, Rings = simples ? 5 : 10 };
    readonly CylinderMesh cilindro = new() { Height = 1, RadialSegments = simples ? 12 : 40 };
    readonly Shader acabamento = GD.Load<Shader>("res://Lar/Acabamento.gdshader");
    // Solta as referências do C# ao sair da cena. Deixá-las para o coletor de lixo
    // disputava com o encerramento do Godot e podia abortar o processo.
    public void Liberar()
    {
        foreach (var m in materiais.Values) m.Dispose();
        materiais.Clear();
        caixa.Dispose();
        esfera.Dispose();
        cilindro.Dispose();
    }
    public const string Pinho = "m995c34", Madeira = "m7a4728", Nogueira = "m583623", Creme = "pe9d2b5",
        Verde = "v7b805d", Musgo = "v4d604c", Latao = "bce904a", Cobre = "bb36436", Ferro = "b434141", Luz = "lffda8b";
    public readonly Random Sorte = new(93);
    public float Sortear(float a, float b) => Mathf.Lerp(a, b, Sorte.NextSingle());
    public static Node3D Grupo(Node3D pai, string nome, Vector3 p = default, float giro = 0)
    {
        Node3D g = new() { Name = nome, Position = p, RotationDegrees = new(0, giro, 0) };
        pai.AddChild(g); return g;
    }
    public Material Material(string id)
    {
        if (materiais.TryGetValue(id, out var m)) return m;
        if (id == "vidro00")
            return materiais[id] = new ShaderMaterial { Shader = GD.Load<Shader>("res://Lar/Vidro.gdshader") };
        char tipo = id.Length == 7 ? id[0] : ' ';
        Color cor = new Color(id[^6..]);
        int superficie = tipo switch
        {
            'p' => 0,
            'm' => 1,
            't' => 2,
            'b' => 3,
            'v' => 4,
            's' => 5,
            'a' => 6,
            'g' => 7,
            _ => -1
        };
        if (superficie >= 0 && !simples)
        {
            var shader = new ShaderMaterial { Shader = acabamento };
            shader.SetShaderParameter("cor", cor);
            shader.SetShaderParameter("tipo", superficie);
            m = shader;
        }
        else if (tipo == 'f')
        {
            var folhas = new ShaderMaterial { Shader = GD.Load<Shader>("res://Lar/Folhas.gdshader") };
            folhas.SetShaderParameter("cor", cor);
            m = folhas;
        }
        else m = new StandardMaterial3D
        {
            AlbedoColor = cor,
            Roughness = .8f,
            EmissionEnabled = tipo == 'l',
            Emission = cor,
            EmissionEnergyMultiplier = 1.75f
        };
        materiais.Add(id, m); return m;
    }
    public MeshInstance3D Peca(Node3D pai, Mesh malha, Vector3 p, Vector3 tam, string cor)
    {
        var obj = new MeshInstance3D { Mesh = malha, Position = p, Scale = tam, MaterialOverride = Material(cor) };
        if (cor == "vidro00" || cor.StartsWith("l")) obj.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        pai.AddChild(obj); return obj;
    }
    public MeshInstance3D Caixa(Node3D g, Vector3 p, Vector3 tam, string cor) => Peca(g, caixa, p, tam, cor);
    public MeshInstance3D Elipsoide(Node3D g, Vector3 p, Vector3 tam, string cor) => Peca(g, esfera, p, tam, cor);
    public MeshInstance3D Cilindro(Node3D g, Vector3 p, float d, float h, string cor) => Peca(g, cilindro, p, new(d, h, d), cor);
    public MeshInstance3D Haste(Node3D g, Vector3 a, Vector3 b, float d, string cor)
    {
        var v = b - a; var o = Cilindro(g, (a + b) / 2, d, v.Length(), cor);
        o.Quaternion = new Quaternion(Vector3.Up, v.Normalized()); return o;
    }
    public void Arco(Node3D g, Vector3 centro, float r, float d, string cor, float inicio = 0, float fim = 180, float proporcao = 1)
    {
        Vector3 P(float u) => centro + new Vector3(r * Mathf.Cos(u), proporcao * r * Mathf.Sin(u), 0);
        int n = Mathf.CeilToInt((fim - inicio) / (simples ? 12f : 7.5f));
        Vector3 a = P(Mathf.DegToRad(inicio));
        for (int i = 1; i <= n; i++)
        {
            var b = P(Mathf.DegToRad(Mathf.Lerp(inicio, fim, (float)i / n)));
            Haste(g, a, b + (b - a).Normalized() * d * .08f, d, cor); a = b;
        }
    }
    public MeshInstance3D Anel(Node3D g, Vector3 p, float r, float d, string cor)
    {
        var t = new TorusMesh { InnerRadius = r - d / 2, OuterRadius = r + d / 2, Rings = simples ? 18 : 56, RingSegments = simples ? 5 : 10 };
        return Peca(g, t, p, Vector3.One, cor);
    }
    public OmniLight3D LuzLocal(Node3D g, Vector3 p, float alcance, float energia, bool sombras = false)
    {
        var luz = new OmniLight3D { Position = p, LightColor = new Color("ffbd72"), LightEnergy = energia * 1.24f, OmniRange = alcance, ShadowEnabled = sombras, ShadowBlur = 2f, LightSpecular = .35f };
        g.AddChild(luz);
        return luz;
    }
    public OmniLight3D Lampada(Node3D g, Vector3 p, float cabo, bool sombras = false)
    {
        Haste(g, p, p + Vector3.Up * cabo, .028f, Ferro);
        Cilindro(g, p, .14f, .17f, Latao);
        Elipsoide(g, p + Vector3.Down * .12f, new(.46f, .18f, .46f), Musgo);
        Cilindro(g, p + Vector3.Down * .15f, .465f, .03f, Latao);
        Elipsoide(g, p + Vector3.Down * .22f, new(.28f, .26f, .28f), Luz);
        return LuzLocal(g, p + Vector3.Down * .39f, sombras ? 5.4f : 3.7f, 1.15f, sombras);
    }
    public void Vaso(Node3D g, Vector3 p, float s = 1, string cor = "bb6846")
    {
        var v = Grupo(g, "Planta", p); v.Scale = Vector3.One * s;
        Cilindro(v, new(0, .13f, 0), .29f, .26f, cor); Cilindro(v, new(0, .24f, 0), .33f, .065f, cor); Cilindro(v, new(0, .28f, 0), .28f, .012f, "3b3020");
        for (int i = 0; i < 12; i++)
        {
            var ramo = Grupo(v, "Ramo", new(0, .27f, 0), i * 137);
            var ponta = new Vector3(Sortear(.12f, .37f), Sortear(.1f, .57f), 0);
            Haste(ramo, Vector3.Zero, ponta, .013f, Musgo);
            Elipsoide(ramo, ponta, new(.34f, .057f, .185f), i % 3 == 0 ? "97b842" : "527638").RotationDegrees = new(0, 0, Sortear(-45, 40));
        }
    }
    public void Tapete(Node3D g, Vector3 p, float l, float c)
    {
        string[] cores = { "t704331", "t9f7455", "t744a37", "t915e46", "t5c5e48", "tb49970", "t6e664d" };
        for (int i = 0; i < cores.Length; i++) Caixa(g, p + Vector3.Up * (.012f + i * .001f), new(l - .12f * i, .018f, c - .12f * i), cores[i]);
        foreach (int s in new[] { -1, 1 })
        {
            for (int i = -10; i <= 10; i++) Caixa(g, p + new Vector3(i * l / 22, .012f, s * (c / 2 + .045f)), new(.06f, .013f, .13f), "tddbc87");
            for (int i = -3; i <= 3; i++) Caixa(g, p + new Vector3(s * (l / 2 - .47f), .029f, i * .37f), new(.114f, .005f, .114f), "tdaac74").RotationDegrees = new(0, 45, 0);
        }
        for (int i = 0; i < 3; i++) Caixa(g, p + Vector3.Up * (.029f + .002f * i), new(.94f - i * .17f, .004f, .94f - i * .17f), i == 1 ? "t9b825e" : "t5f5a40").RotationDegrees = new(0, 45, 0);
    }
}
