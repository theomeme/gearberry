using Godot;
using System.Collections.Generic;

namespace Gearberry;

// Funde as peças paradas de um modelo em uma malha só, com a cor de cada peça nos vértices.
// Um prédio de cem peças passa a custar três desenhos: pintura, vidro e luz.
public sealed class Molde
{
    sealed class Massa
    {
        public readonly List<Vector3> Pontos = new(), Normais = new();
        public readonly List<Color> Cores = new();
        public readonly List<int> Faces = new();
    }

    readonly StandardMaterial3D pintura = new() { VertexColorUseAsAlbedo=true, VertexColorIsSrgb=true, Roughness=.8f };
    readonly StandardMaterial3D vidro = new()
    {
        VertexColorUseAsAlbedo=true, VertexColorIsSrgb=true, Roughness=.12f, MetallicSpecular=.6f,
        Transparency=BaseMaterial3D.TransparencyEnum.Alpha, CullMode=BaseMaterial3D.CullModeEnum.Disabled
    };
    readonly Dictionary<Color,StandardMaterial3D> transparentes = new();
    readonly BoxMesh placa = new();
    readonly List<Mesh> prontas = new();

    // Uma chapa de vidro para usar antes da fusão. A cor traz a transparência.
    public MeshInstance3D Vidro(Node3D pai,Vector3 p,Vector3 tamanho,string cor)
    {
        var c=new Color(cor);
        if (!transparentes.TryGetValue(c,out var material))
            transparentes[c]=material=new() { AlbedoColor=c,Transparency=BaseMaterial3D.TransparencyEnum.Alpha };
        var m=new MeshInstance3D { Mesh=placa,Position=p,Scale=tamanho,MaterialOverride=material };
        pai.AddChild(m);
        return m;
    }

    // Consome o modelo e devolve a malha, no referencial dele.
    public ArrayMesh Fundir(Node3D modelo)
    {
        Massa opaca=new(), clara=new();
        Dictionary<Material,Massa> luzes=new();
        Dictionary<Mesh,(Vector3[] P,Vector3[] N,int[] F)> moldes=new();
        void Descer(Node3D no,Transform3D forma)
        {
            if (no is MeshInstance3D { Mesh: {} malha, MaterialOverride: BaseMaterial3D cor })
            {
                if (!moldes.TryGetValue(malha,out var molde))
                {
                    var partes=malha.SurfaceGetArrays(0);
                    moldes[malha]=molde=(partes[(int)Mesh.ArrayType.Vertex].AsVector3Array(),partes[(int)Mesh.ArrayType.Normal].AsVector3Array(),
                        partes[(int)Mesh.ArrayType.Index].AsInt32Array());
                }
                Massa massa=cor.Transparency!=BaseMaterial3D.TransparencyEnum.Disabled ? clara : opaca;
                if (cor.EmissionEnabled && !luzes.TryGetValue(cor,out massa!)) luzes[cor]=massa=new();
                int inicio=massa.Pontos.Count;
                // A escala achata as peças. A normal acompanha pela inversa.
                var giro=forma.Basis.Inverse().Transposed();
                for (int i=0;i<molde.P.Length;i++)
                {
                    massa.Pontos.Add(forma*molde.P[i]);
                    massa.Normais.Add((giro*molde.N[i]).Normalized());
                    massa.Cores.Add(cor.AlbedoColor);
                }
                foreach (int f in molde.F) massa.Faces.Add(inicio+f);
            }
            foreach (var filho in no.GetChildren()) if (filho is Node3D n) Descer(n,forma*n.Transform);
        }
        Descer(modelo,Transform3D.Identity);
        var pronta=new ArrayMesh();
        void Verter(Massa massa,Material material)
        {
            if (massa.Pontos.Count==0) return;
            var partes=new Godot.Collections.Array();
            partes.Resize((int)Mesh.ArrayType.Max);
            partes[(int)Mesh.ArrayType.Vertex]=massa.Pontos.ToArray();
            partes[(int)Mesh.ArrayType.Normal]=massa.Normais.ToArray();
            partes[(int)Mesh.ArrayType.Color]=massa.Cores.ToArray();
            partes[(int)Mesh.ArrayType.Index]=massa.Faces.ToArray();
            pronta.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,partes);
            pronta.SurfaceSetMaterial(pronta.GetSurfaceCount()-1,material);
        }
        Verter(opaca,pintura);
        foreach (var (material,massa) in luzes) Verter(massa,material);
        Verter(clara,vidro);
        modelo.Free();
        prontas.Add(pronta);
        return pronta;
    }

    public void Liberar()
    {
        foreach (var m in prontas) m.Dispose();
        foreach (var m in transparentes.Values) m.Dispose();
        prontas.Clear();
        transparentes.Clear();
        pintura.Dispose();
        vidro.Dispose();
        placa.Dispose();
    }
}
