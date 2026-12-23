using Godot;
using System.Collections.Generic;
using static Godot.Mathf;

namespace Gearberry;

// As instâncias vêm das malhas e materiais da estufa principal, inclusive do interior.
public sealed class SetorCultivo
{
    // Base compacta para caber no passo mínimo de 5,5 m mesmo com tanques frente a frente.
    internal static readonly Vector3 Tanque=new(2.36f,0,1.45f);
    public static Transform3D Transformar(Terreno t) =>
        new(new Basis(Vector3.Up,t.Giro*Pi/2),new(t.X,0,t.Z));

    public static bool Livre(Vector2 p,Logistica linha)
    {
        for(int i=0;i<linha.Modulos.Count;i++)
        {
            var terreno=linha.Local(i);
            if (p.DistanceSquaredTo(new(terreno.X,terreno.Z))>16) continue;
            var local=Transformar(terreno).Inverse()*new Vector3(p.X,0,p.Y);
            if(local.DistanceSquaredTo(Tanque)<.67f*.67f) return false;
            if (Abs(local.X)<2.22f && Abs(local.Z)<2.29f &&
                (Abs(local.X)>.36f || local.Z < -1.69f)) return false;
        }
        return true;
    }

    enum Parte { Fixa, Folha, Fruto, Carrinho, Gota, Colhido, Nivel }
    readonly record struct Peca(Transform3D Forma,Vector3 Origem,int Fila);
    sealed record Lote(Parte Tipo,MultiMeshInstance3D No,MultiMesh Malha,List<Peca> Pecas);
    readonly List<Lote> lotes=new();
    readonly Label3D placa;
    Logistica? anterior;
    int quantidade=-1;
    double instante=-1;

    public SetorCultivo(Node3D pai,Node3D estrutura,Node3D cultivo,Node3D[] mudas,Node3D[] frutos,Node3D coletor,Node3D gotas,Node3D tanque,Node3D nivel)
    {
        var setor=Oficina.Grupo(pai,"AlaOeste");
        placa=HortaSolar.Placa(setor,default);
        var grupos=new Dictionary<(Mesh,Material,Parte),List<Peca>>();
        void Ler(Node3D raiz)
        {
            foreach(MeshInstance3D m in raiz.FindChildren("*","MeshInstance3D",true,false))
            {
                var forma=raiz.GlobalTransform.AffineInverse()*m.GlobalTransform;
                var tipo=Parte.Fixa;
                var origem=Vector3.Zero;
                int fila=0;
                if(raiz==tanque)
                {
                    forma=new Transform3D(Basis.FromScale(new(.63f,1,.63f)),Tanque)*forma;
                    if(nivel.IsAncestorOf(m)) tipo=Parte.Nivel;
                }
                else if (gotas.IsAncestorOf(m))
                {
                    tipo=Parte.Gota;
                    fila=m.GetIndex();
                    origem=mudas[fila/4].Position;
                }
                else if(coletor.IsAncestorOf(m))
                {
                    tipo=m.Mesh is SphereMesh ? Parte.Colhido : Parte.Carrinho;
                    fila=RoundToInt((forma.Origin.X-Sign(forma.Origin.X)*1.21f)/.2f+1.5f);
                }
                else
                    for (int i=0;i<mudas.Length;i++)
                        if(mudas[i].IsAncestorOf(m))
                        {
                            tipo=m==frutos[i] ? Parte.Fruto : Parte.Folha;
                            origem=mudas[i].Position;
                            fila=i%4;
                            break;
                        }
                var chave=(m.Mesh,m.MaterialOverride,tipo);
                if(!grupos.TryGetValue(chave,out var pecas)) grupos[chave]=pecas=new();
                pecas.Add(new(forma,origem,fila));
            }
        }
        Ler(estrutura);
        Ler(cultivo);
        Ler(tanque);
        foreach(var ((mesh,material,tipo),pecas) in grupos)
        {
            var malha=new MultiMesh { TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,
                Mesh=mesh,InstanceCount=(Logistica.Maximo-1)*pecas.Count,VisibleInstanceCount=0 };
            var grupo=new MultiMeshInstance3D { Multimesh=malha, MaterialOverride=material };
            if(tipo==Parte.Nivel) grupo.Name="AguaReservatorios";
            if(material is BaseMaterial3D { Transparency: BaseMaterial3D.TransparencyEnum.Alpha }) grupo.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
            setor.AddChild(grupo);
            lotes.Add(new(tipo,grupo,malha,pecas));
        }
    }

    // Vistas do alto, as mudas deixam de fazer sombra e, de muito longe, ficam menores que um ponto.
    int distante;
    public void Afastar(float distancia)
    {
        int nivel=distancia>140 ? 2 : distancia>60 ? 1 : 0;
        if(nivel==distante) return;
        distante=nivel;
        foreach(var lote in lotes)
        {
            if(lote.Tipo==Parte.Fixa) continue;
            lote.No.Visible=nivel<2;
            lote.No.CastShadow=nivel==0 ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off;
        }
    }

    public void Atualizar(Fazenda f,int indice)
    {
        var linha=f.Linha;
        placa.Visible=indice>=0;
        if(indice>=0)
        {
            placa.Position=Transformar(linha.Local(indice))*new Vector3(0,3.28f,2);
            placa.Text=$"Estufa {indice+2}   ·   Água {linha.Modulos[indice].Agua}/3";
        }
        bool mudou=anterior!=linha || quantidade!=linha.Modulos.Count;
        if(!mudou && instante==f.Tempo) return;
        anterior=linha;
        quantidade=linha.Modulos.Count;
        instante=f.Tempo;
        foreach(var lote in lotes)
        {
            if(!mudou && lote.Tipo==Parte.Fixa) continue;
            int n=0;
            for(int i=0;i<quantidade;i++)
            {
                var modulo=linha.Modulos[i];
                var baseLocal=Transformar(linha.Local(i));
                float t=(float)modulo.Cultivo;
                float avanco=Clamp((t-(float)Irrigacao.Crescimento)/(float)(Irrigacao.Ciclo-Irrigacao.Crescimento),0,1);
                if(lote.Tipo==Parte.Gota && (t<=0 || t>=Irrigacao.Rega || !modulo.CultivoLigado || modulo.PausaLocal)) continue;
                foreach(var p in lote.Pecas)
                {
                    var forma=p.Forma;
                    if(lote.Tipo==Parte.Nivel)
                    {
                        float altura=Max(.001f,modulo.Agua/(float)Irrigacao.Capacidade);
                        forma.Basis=forma.Basis.Scaled(new(1,altura,1));
                        forma.Origin.Y=.26f+.67f*altura;
                    }
                    bool colhido=avanco>(p.Fila+.5f)/4;
                    if(lote.Tipo is Parte.Folha or Parte.Fruto)
                    {
                        if(lote.Tipo==Parte.Fruto && (t<4 || colhido)) continue;
                        float s=colhido ? .2f : .2f+.8f*SmoothStep(0,(float)Irrigacao.Crescimento,t);
                        forma=new(forma.Basis.Scaled(Vector3.One*s),p.Origem+(forma.Origin-p.Origem)*s);
                    }
                    if(lote.Tipo is Parte.Carrinho or Parte.Colhido)
                    {
                        if(lote.Tipo==Parte.Colhido && !colhido) continue;
                        forma.Origin.Z+=Lerp(-1.45f,1.45f,avanco);
                    }
                    if(lote.Tipo==Parte.Gota)
                    {
                        float u=(t*1.7f+p.Fila*.25f)%1;
                        float a=p.Fila*Pi/2+t*3;
                        forma.Origin=p.Origem+new Vector3(Cos(a)*u*.32f,1.08f-u*u,Sin(a)*u*.32f);
                    }
                    lote.Malha.SetInstanceTransform(n++,baseLocal*forma);
                }
            }
            lote.Malha.VisibleInstanceCount=n;
        }
    }
}
