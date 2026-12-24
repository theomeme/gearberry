using Godot;
using System.Collections.Generic;

namespace Gearberry;

// Uma malha por acabamento. Só os pulsos de água mudam entre edições.
sealed class TubosCampo
{
    readonly MultiMeshInstance3D ligados, secos, juntas, pontas, agua;
    readonly List<(Vector3 a,Vector3 b)>[] ondas=[[],[],[],[]];
    Tubulacao? anterior;
    int revisao,total;
    (int Galpoes,int Campos) cobertos;

    public TubosCampo(Node3D pai,Oficina oficina)
    {
        MultiMeshInstance3D Grupo(string nome,string cor,bool esfera=false)
        {
            Mesh forma=esfera ? new SphereMesh { RadialSegments=10,Rings=5 } :
                new CylinderMesh { Height=1,RadialSegments=10 };
            var grupo=new MultiMeshInstance3D { Name=nome,MaterialOverride=oficina.Material(cor),
                Multimesh=new MultiMesh { TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,Mesh=forma } };
            pai.AddChild(grupo);
            return grupo;
        }
        ligados=Grupo("Rede","238d98");
        secos=Grupo("Isolados","a35c45");
        juntas=Grupo("Conexoes","ffb542",true);
        pontas=Grupo("Registros","ff9468",true);
        agua=Grupo("Agua","l58efff",true);
    }

    internal const float Altura=.14f;
    static Vector3 Ponto(Junta p) => new(p.X,Campo.Altura(p.X,p.Z)+Altura,p.Z);
    static Transform3D Bola(Vector3 p,float tamanho) => new(Basis.FromScale(Vector3.One*tamanho),p);
    static Transform3D Tubo(Vector3 a,Vector3 b) =>
        new(new Basis(new Quaternion(Vector3.Up,(b-a).Normalized())) *
            Basis.FromScale(new(.21f,a.DistanceTo(b),.21f)),(a+b)/2);

    static void Aplicar(MultiMeshInstance3D grupo,List<Transform3D> formas)
    {
        var m=grupo.Multimesh;
        m.InstanceCount=formas.Count;
        for(int i=0;i<formas.Count;i++) m.SetInstanceTransform(i,formas[i]);
    }

    void Montar(Fazenda f)
    {
        var rede=f.Tubos;
        cobertos=(f.Industria.Galpoes.Count,f.Industria.Lavouras.Count);
        // O tubo passa por baixo do piso do galpão e da terra do campo.
        List<Area> pisos=[..f.Industria.Galpoes.ConvertAll(static g=>g.Planta),..f.Industria.Lavouras.ConvertAll(static l=>l.Planta)];
        bool Coberto(Junta j) => pisos.Exists(p=>p.Tem(j));
        anterior=rede;
        revisao=rede.Revisao;
        total=f.Linha.Total;
        List<Transform3D> ativos=[], soltos=[], unioes=[], registros=[];
        HashSet<Junta> pontos=[];
        foreach(var onda in ondas) onda.Clear();
        foreach(var c in rede.Canos)
        {
            if(Coberto(c.A) && Coberto(c.B)) continue;
            if(!Coberto(c.A)) pontos.Add(c.A);
            if(!Coberto(c.B)) pontos.Add(c.B);
            var a=Ponto(c.A);
            var b=Ponto(c.B);
            int d=rede.Distancia(c.A), e=rede.Distancia(c.B);
            if(d<0) { soltos.Add(Tubo(a,b)); continue; }
            ativos.Add(Tubo(a,b));
            if(d<e) ondas[d%4].Add((a,b));
            else ondas[e%4].Add((b,a));
        }
        foreach(var j in pontos)
        {
            int grau=rede.Grau(j);
            // Em linha reta os dois vizinhos horizontais estão ambos presentes ou ambos ausentes.
            var direita=new Junta(1,0);
            bool leste=rede.Canos.Contains(new(j,j+direita));
            bool oeste=rede.Canos.Contains(new(j-direita,j));
            if(grau==2 && leste==oeste) continue;
            unioes.Add(Bola(Ponto(j),grau>2 ? .39f : .27f));
        }
        ativos.Add(Tubo(Ponto(Tubulacao.Poco),HortaSolar.Motor+Vector3.Up*.65f));
        for(int i=0;i<total;i++)
        {
            var j=Tubulacao.Entrada(f.Linha,i);
            var tanque=i==0 ? HortaSolar.Tanque : SetorCultivo.Transformar(f.Linha.Local(i-1))*SetorCultivo.Tanque;
            var fim=tanque+Vector3.Up*.22f;
            bool ligado=rede.Distancia(j)>=0;
            (ligado ? ativos : soltos).Add(Tubo(Ponto(j),fim));
            (ligado ? unioes : registros).Add(Bola(fim,.31f));
        }
        // O registro da casa fica na fachada, à frente do último tubo.
        bool casa=Bebedouro.Ligado(f);
        var registro=new Vector3(Tubulacao.Casa.X,Altura+.03f,-.42f);
        (casa ? ativos : soltos).Add(Tubo(Ponto(Tubulacao.Casa),registro));
        (casa ? unioes : registros).Add(Bola(registro,.31f));
        Aplicar(ligados,ativos);
        Aplicar(secos,soltos);
        Aplicar(juntas,unioes);
        Aplicar(pontas,registros);
        int max=0;
        foreach(var onda in ondas) max=Mathf.Max(max,onda.Count);
        agua.Multimesh.VisibleInstanceCount=-1;
        agua.Multimesh.InstanceCount=max;
    }

    public bool Atualizar(Fazenda f)
    {
        if(anterior!=f.Tubos || revisao!=f.Tubos.Revisao || total!=f.Linha.Total || cobertos!=(f.Industria.Galpoes.Count,f.Industria.Lavouras.Count)) Montar(f);
        bool bombear=f.Bebedouro.Enchendo(f,f.Chuva);
        if(!bombear && f.Horta.BombaLigada && !f.Chuva)
            for(int i=0;i<total;i++)
            {
                var h=i==0 ? f.Horta : f.Linha.Modulos[i-1];
                if(!h.PausaLocal && h.Agua<Irrigacao.Capacidade && f.Tubos.Ligada(f.Linha,i))
                { bombear=true; break; }
            }
        agua.Visible=bombear;
        if(!bombear) return false;
        float t=(float)((f.Tempo+f.Fracao)*2%4);
        var grupo=ondas[(int)t%4];
        agua.Multimesh.VisibleInstanceCount=grupo.Count;
        int indice=0;
        foreach(var (a,b) in grupo)
            agua.Multimesh.SetInstanceTransform(indice++,Bola(a.Lerp(b,t-(int)t),.31f));
        return true;
    }
}
