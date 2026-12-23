using Godot;
using System.Collections.Generic;
using static Godot.Mathf;

namespace Gearberry;

// Dez linhas por coluna. As peças de todas as estufas compartilham lotes de desenho.
public sealed class SetorCultivo
{
    const float X = -23, Z = 9, Dx = 3.6f, Dz = 3.8f;
    public static Vector3 Centro(int i) => new(X - i/10 * Dx, 0, Z - i%10 * Dz);
    public static int Proximo(Vector2 p, int quantidade)
    {
        int col=RoundToInt((X-p.X)/Dx), fila=RoundToInt((Z-p.Y)/Dz);
        int i=col*10+fila;
        if (col<0 || fila<0 || fila>=10 || i>=quantidade) return -1;
        var centro=Centro(i);
        return Abs(p.X-centro.X)<1.8f && Abs(p.Y-centro.Z)<1.9f ? i : -1;
    }

    public static bool Livre(Vector2 p, int quantidade)
    {
        int col = RoundToInt((X-p.X)/Dx), fila = RoundToInt((Z-p.Y)/Dz);
        int i = col*10+fila;
        if (col < 0 || fila < 0 || fila >= 10 || i >= quantidade) return true;
        var centro = Centro(i);
        return Abs(p.X-centro.X) > 1.36f || Abs(p.Y-centro.Z) > 1.25f;
    }

    readonly Node3D setor;
    readonly Label3D placa;
    readonly MultiMesh plantas;
    readonly List<(MultiMesh lote, int partes)> fixos = new();
    int quantidade = -1;
    double instante = -1;
    const int Maximo = Logistica.Maximo - 1;

    public SetorCultivo(Node3D pai)
    {
        setor = Oficina.Grupo(pai, "AlaOeste");
        placa=HortaSolar.Placa(setor,default);
        var f = new Oficina(simples:true);
        void Pecas(string cor, params (Vector3 pos,Vector3 tam,float angulo)[] partes)
        {
            var lote = Lote(new BoxMesh { Material = f.Material(cor) }, Maximo*partes.Length);
            fixos.Add((lote,partes.Length));
            for (int i=0;i<Maximo;i++)
                for (int j=0;j<partes.Length;j++)
                {
                    var p = partes[j];
                    lote.SetInstanceTransform(i*partes.Length+j,new(new Basis(Vector3.Right,p.angulo)*Basis.FromScale(p.tam),Centro(i)+p.pos));
                }
        }
        Pecas(Oficina.Madeira,(new(0,.15f,0),new(2.33f,.3f,2.12f),0));
        Pecas("204f46",
            (new(-1.1f,.86f,.96f),new(.11f,1.6f,.11f),0),(new(1.1f,.86f,.96f),new(.11f,1.6f,.11f),0),
            (new(-1.1f,.86f,-.96f),new(.11f,1.6f,.11f),0),(new(1.1f,.86f,-.96f),new(.11f,1.6f,.11f),0),
            (new(0,1.63f,.96f),new(2.32f,.13f,.14f),0),(new(0,1.63f,-.96f),new(2.32f,.13f,.14f),0));
        Pecas("83d3bd",(new(0,1.88f,.55f),new(2.5f,.08f,1.25f),.45f),(new(0,1.88f,-.55f),new(2.5f,.08f,1.25f),-.45f));
        Pecas("1f5167",(new(0,1.915f,.55f),new(1.5f,.07f,.78f),.45f));
        Pecas("eaa140",(new(0,2.17f,0),new(2.6f,.12f,.12f),0),(new(0,.39f,0),new(.1f,.1f,2.18f),0));
        Pecas("52923e",(new(.55f,.4f,0),new(.75f,.22f,1.78f),0),(new(-.55f,.4f,0),new(.75f,.22f,1.78f),0));
        plantas = Lote(new SphereMesh { RadialSegments=6,Rings=3,Material=f.Material("ff9f24") },Maximo*6);
    }

    MultiMesh Lote(Mesh mesh,int n)
    {
        var lote = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            Mesh=mesh,InstanceCount=n,VisibleInstanceCount=0 };
        setor.AddChild(new MultiMeshInstance3D { Multimesh=lote });
        return lote;
    }

    public void Atualizar(Fazenda f,int indice)
    {
        placa.Visible=indice>=0;
        if (indice>=0)
        {
            placa.Position=Centro(indice)+Vector3.Up*2.55f;
            placa.Text=$"E   ·   Estufa {indice+2}   ·   {(f.Linha.Modulos[indice].PausaLocal ? "Retomar" : "Pausar")}";
        }
        var modulos=f.Linha.Modulos;
        if (quantidade==modulos.Count && instante==f.Tempo) return;
        instante=f.Tempo;
        if (quantidade!=modulos.Count)
        {
            quantidade=modulos.Count;
            foreach (var (lote,partes) in fixos) lote.VisibleInstanceCount=partes*quantidade;
            plantas.VisibleInstanceCount=quantidade*6;
        }
        for(int i=0;i<quantidade;i++)
        {
            float escala=.045f+.49f*(float)(modulos[i].Cultivo/Irrigacao.Ciclo);
            for(int j=0;j<6;j++)
                plantas.SetInstanceTransform(i*6+j,new(Basis.FromScale(Vector3.One*escala),
                    Centro(i)+new Vector3(j<3 ? -.55f : .55f,.54f+escala*.34f,(j%3-1)*.57f)));
        }
    }
}
