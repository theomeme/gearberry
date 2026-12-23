using Godot;
using System.Collections.Generic;
using static Gearberry.Oficina;

namespace Gearberry;

// Esteiras na altura das portas das máquinas. Acompanham o terreno e mostram cada item.
public sealed class EsteirasMina
{
    const float Altura = .6f;
    sealed record Parte(MultiMesh Lote, Transform3D Encaixe);
    readonly Node3D raiz;
    readonly ShaderMaterial movimento = new() { Shader=GD.Load<Shader>("res://Lar/Correia.gdshader") };
    readonly List<Resource> recursos = new();
    readonly MultiMesh correias, trilhos, semRota, cantos, juncoes, colunas, parados;
    readonly Dictionary<Insumo,Parte[]> itens = new();
    readonly Oficina oficina;
    Industria? anterior;
    int revisao = -1;

    public EsteirasMina(Node3D pai,Oficina f)
    {
        oficina=f;
        raiz=Grupo(pai,"EsteirasMina");
        recursos.Add(movimento);
        BoxMesh Bloco(float x,float y,float z)
        {
            var malha=new BoxMesh { Size=new(x,y,z) };
            recursos.Add(malha);
            return malha;
        }
        var cena=GD.Load<PackedScene>("res://Modelos/Factory/conveyor-long-sides.glb").Instantiate<Node3D>();
        var modelo=cena as MeshInstance3D ?? (MeshInstance3D)cena.FindChildren("*","MeshInstance3D",true,false)[0];
        var reta=modelo.Mesh;
        cena.QueueFree();
        correias=Lote("Correias",Bloco(1,.12f,.6f),movimento);
        trilhos=Lote("Trilhos",reta,null);
        semRota=Lote("SemRota",reta,f.Material("bb6346"));
        cantos=Lote("Cantos",Bloco(.72f,.15f,.72f),f.Material("ec9f32"));
        juncoes=Lote("Juncoes",Bloco(.8f,.2f,.8f),f.Material("ffd05c"));
        colunas=Lote("Colunas",Bloco(.12f,1,.12f),f.Material("276558"));
        parados=Lote("Parados",Bloco(.6f,.05f,.6f),f.Material("lff582a"));

        var bola=new SphereMesh { Radius=.5f,Height=1,RadialSegments=8,Rings=4 };
        var disco=new CylinderMesh { TopRadius=.5f,BottomRadius=.5f,Height=1,RadialSegments=12 };
        var cubo=Bloco(1,1,1);
        recursos.Add(bola);
        recursos.Add(disco);
        Parte Peca(Insumo tipo,Mesh malha,string cor,Vector3 p,Vector3 tam) =>
            new(Lote(tipo.ToString(),malha,f.Material(cor)),new(Basis.FromScale(tam),p));
        itens[Insumo.Minerio]=[Peca(Insumo.Minerio,bola,"5d5a60",new(0,.15f,0),new(.46f,.34f,.42f)),
            Peca(Insumo.Minerio,bola,"e07a3a",new(.08f,.27f,-.05f),new(.22f,.15f,.2f))];
        itens[Insumo.Areia]=[Peca(Insumo.Areia,cubo,Madeira,new(0,.09f,0),new(.48f,.18f,.48f)),
            Peca(Insumo.Areia,bola,"f0d08a",new(0,.19f,0),new(.42f,.27f,.42f))];
        itens[Insumo.Ferro]=[Peca(Insumo.Ferro,cubo,"c3ccd1",new(0,.08f,0),new(.5f,.15f,.36f)),
            Peca(Insumo.Ferro,cubo,"a5b2ba",new(0,.21f,0),new(.4f,.12f,.2f))];
        itens[Insumo.Vidro]=[Peca(Insumo.Vidro,cubo,Madeira,new(0,.05f,0),new(.46f,.1f,.3f)),
            Peca(Insumo.Vidro,cubo,"9fe3e6",new(0,.3f,0),new(.4f,.42f,.07f))];
        itens[Insumo.Componente]=[Peca(Insumo.Componente,disco,"e8a53c",new(0,.1f,0),new(.48f,.14f,.48f)),
            Peca(Insumo.Componente,disco,"9fe3e6",new(0,.2f,0),new(.22f,.1f,.22f))];
    }

    MultiMesh Lote(string nome,Mesh malha,Material? material)
    {
        var lote=new MultiMesh { TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,Mesh=malha };
        raiz.AddChild(new MultiMeshInstance3D { Name=nome,Multimesh=lote,MaterialOverride=material });
        recursos.Add(lote);
        return lote;
    }

    public void Liberar()
    {
        foreach (var r in recursos) r.Dispose();
        recursos.Clear();
    }

    static Vector3 Local(Junta p) => new(p.X,Campo.Altura(p.X,p.Z)+Altura,p.Z);

    static void Aplicar(MultiMesh m,List<Transform3D> lista)
    {
        m.InstanceCount=lista.Count;
        for (int i=0;i<lista.Count;i++) m.SetInstanceTransform(i,lista[i]);
    }

    void Montar(Industria rede)
    {
        anterior=rede;
        revisao=rede.Revisao;
        List<Transform3D> faixas=[], ativos=[], secos=[], curvas=[], nos=[], apoios=[];
        HashSet<Junta> pontos=[];
        foreach (var c in rede.Canos)
        {
            pontos.Add(c.A);
            pontos.Add(c.B);
            var fim=rede.Destino(c);
            Vector3 a=Local(fim==c.A ? c.B : c.A), b=Local(fim);
            // O eixo X acompanha o sentido e a inclinação do trecho.
            var x=b-a;
            var z=x.Cross(Vector3.Up).Normalized();
            var giro=new Basis(x,z.Cross(x).Normalized(),z);
            var centro=(a+b)/2;
            bool ligada=rede.Distancia(fim)>=0;
            (ligada ? ativos : secos).Add(new(giro*Basis.FromScale(new(.5f,.5f,.6f)),centro));
            if (ligada) faixas.Add(new(giro,centro+new Vector3(0,.15f,0)));
        }
        foreach (var p in pontos)
        {
            int grau=rede.Grau(p);
            var d=new Junta(1,0);
            bool reta=grau==2 && rede.Canos.Contains(new(p,p+d))==rede.Canos.Contains(new(p-d,p));
            var centro=Local(p);
            if (!reta || (p.X+p.Z)%3==0) apoios.Add(new(Basis.FromScale(new(1,Altura+.3f,1)),centro-Vector3.Up*(Altura/2+.12f)));
            if (grau>=3) nos.Add(new(Basis.Identity,centro+Vector3.Up*.01f));
            else if (!reta) curvas.Add(new(Basis.Identity,centro+Vector3.Up*.03f));
        }
        Aplicar(correias,faixas);
        Aplicar(trilhos,ativos);
        Aplicar(semRota,secos);
        Aplicar(cantos,curvas);
        Aplicar(juncoes,nos);
        Aplicar(colunas,apoios);
    }

    readonly Dictionary<Insumo,int> contagem = new();

    public void Atualizar(Fazenda fazenda)
    {
        var rede=fazenda.Industria;
        if (anterior!=rede || revisao!=rede.Revisao) Montar(rede);
        // Um metro por segundo. O segundo inteiro é o instante em que a simulação move os itens.
        float u=(float)(fazenda.Tempo%1+fazenda.Fracao);
        movimento.SetShaderParameter("deslocamento",u%1);
        contagem.Clear();
        int presos=0;
        foreach (var v in rede.Volumes)
        {
            contagem[v.Tipo]=contagem.GetValueOrDefault(v.Tipo)+1;
            if (v.Parada) presos++;
        }
        foreach (var (tipo,partes) in itens)
            foreach (var parte in partes) Reservar(parte.Lote,contagem.GetValueOrDefault(tipo));
        Reservar(parados,presos);
        contagem.Clear();
        presos=0;
        foreach (var v in rede.Volumes)
        {
            var de=v.Anterior==default ? v.Posicao : v.Anterior;
            var p=Local(de).Lerp(Local(v.Posicao),Mathf.Min(1,u))+Vector3.Up*.21f;
            var frente=v.Posicao-de;
            var giro=new Basis(Vector3.Up,frente.X==0 && frente.Z!=0 ? Mathf.Pi/2 : 0);
            int i=contagem.GetValueOrDefault(v.Tipo);
            contagem[v.Tipo]=i+1;
            foreach (var parte in itens[v.Tipo]) parte.Lote.SetInstanceTransform(i,new Transform3D(giro,p)*parte.Encaixe);
            if (v.Parada) parados.SetInstanceTransform(presos++,new(Basis.Identity,p));
        }
    }

    // Crescer em blocos evita recriar o lote a cada item novo.
    static void Reservar(MultiMesh lote,int n)
    {
        if (lote.InstanceCount<n) lote.InstanceCount=(n+15)/16*16;
        lote.VisibleInstanceCount=n;
    }
}
