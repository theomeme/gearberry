using Godot;
using System.Collections.Generic;

// Biblioteca de peças simples compartilhadas pela varanda, o pomar e o pet.
public sealed class Formas
{
    private readonly Dictionary<string, StandardMaterial3D> _cores = new();
    private readonly BoxMesh _cubo = new();
    private readonly SphereMesh _bola = new() { RadialSegments = 20, Rings = 10 };
    private readonly CylinderMesh _cilindro = new() { RadialSegments = 24, Height = 1, TopRadius = .5f, BottomRadius = .5f };

    public StandardMaterial3D Cor(string hex)
    {
        if (!_cores.TryGetValue(hex, out var material))
        {
            material = new StandardMaterial3D { AlbedoColor = new Color(hex), Roughness = .8f };
            _cores.Add(hex, material);
        }
        return material;
    }

    public Node3D Grupo(Node3D pai, string nome, Vector3 lugar)
    {
        var grupo = new Node3D { Name = nome, Position = lugar };
        pai.AddChild(grupo);
        return grupo;
    }

    private MeshInstance3D Peca(Node3D pai, Mesh malha, Vector3 lugar, Vector3 tamanho, string cor)
    {
        var peca = new MeshInstance3D
        {
            Mesh = malha,
            Position = lugar,
            Scale = tamanho,
            MaterialOverride = Cor(cor)
        };
        pai.AddChild(peca);
        return peca;
    }

    public MeshInstance3D Caixa(Node3D pai, Vector3 lugar, Vector3 tamanho, string cor)
        => Peca(pai, _cubo, lugar, tamanho, cor);

    public MeshInstance3D Bola(Node3D pai, Vector3 lugar, Vector3 tamanho, string cor)
        => Peca(pai, _bola, lugar, tamanho, cor);

    public MeshInstance3D Cilindro(Node3D pai, Vector3 lugar, float largura, float altura, string cor)
        => Peca(pai, _cilindro, lugar, new(largura, altura, largura), cor);

    public void Maca(Node3D pai, Vector3 lugar, float escala = 1, string cor = "ee363d")
    {
        var fruta = Grupo(pai, "Maçã", lugar);
        fruta.Scale = Vector3.One * escala;
        foreach (int s in new[] { -1, 1 })
            Bola(fruta, new(.052f * s, 0, 0), new(.29f, .33f, .36f), cor);
        if (cor == "ffd039") Bola(fruta, new(0, .115f, 0), new(.25f, .26f, .25f), cor);
        Bola(fruta, new(.095f, .07f, .149f), new(.06f, .075f, .024f), "ffb690");
        Cilindro(fruta, new(0, .18f, 0), .035f, .16f, "633a28").RotationDegrees = new(0, 0, -13);
        Bola(fruta, new(.105f, .237f, 0), new(.21f, .067f, .124f), "7dc43b").RotationDegrees = new(0, 0, 27);
    }

    public void Pata(Node3D pai, Vector3 lugar, string cor)
    {
        Bola(pai, lugar, new(.19f, .136f, .036f), cor);
        for (int i = -1; i <= 1; i++)
            Bola(pai, lugar + new Vector3(i * .098f, i == 0 ? .15f : .102f, 0), new(.077f, .09f, .04f), cor);
    }
}
