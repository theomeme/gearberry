using Godot;
using System.Collections.Generic;
using static Gearberry.Oficina;

namespace Gearberry;

// Esteiras na altura das portas das máquinas. Acompanham o terreno e mostram cada item.
public sealed class EsteirasMina
{
    internal const float Altura = .6f;
    sealed record Parte(MultiMesh Lote, Transform3D Encaixe);
    readonly Node3D raiz;
    readonly ShaderMaterial movimento = new() { Shader=GD.Load<Shader>("res://Lar/Correia.gdshader") };
    readonly List<Resource> recursos = new();
    readonly MultiMesh correias, trilhos, semRota, cantos, juncoes, colunas, parados, vidros, barras, portais;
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

        var transparente=new StandardMaterial3D
        {
            AlbedoColor=new Color("c9f3f540"), Transparency=BaseMaterial3D.TransparencyEnum.Alpha,
            Roughness=.08f, MetallicSpecular=.7f, CullMode=BaseMaterial3D.CullModeEnum.Disabled
        };
        recursos.Add(transparente);
        vidros=Lote("PisoVidro",Bloco(1,1,1),transparente);
        barras=Lote("Estrutura",Bloco(1,1,1),f.Material("276558"));
        portais=Lote("Portais",Bloco(1,1,1),f.Material("ffbd41"));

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
        itens[Insumo.Morango]=[Peca(Insumo.Morango,bola,"e5342f",new(-.09f,.16f,.02f),new(.3f,.33f,.3f)),
            Peca(Insumo.Morango,bola,"f0574a",new(.13f,.12f,-.06f),new(.24f,.25f,.24f)),
            Peca(Insumo.Morango,bola,"6fae3c",new(-.09f,.32f,.02f),new(.25f,.07f,.25f))];
        itens[Insumo.Trigo]=[Peca(Insumo.Trigo,disco,"dba33d",new(0,.17f,0),new(.2f,.34f,.2f)),
            Peca(Insumo.Trigo,bola,"f6cf67",new(0,.38f,0),new(.4f,.26f,.4f)),
            Peca(Insumo.Trigo,disco,"9b5b2c",new(0,.2f,0),new(.23f,.06f,.23f))];
        itens[Insumo.Farinha]=[Peca(Insumo.Farinha,bola,"f6ecd4",new(0,.19f,0),new(.42f,.42f,.36f)),
            Peca(Insumo.Farinha,disco,"a4623a",new(0,.41f,0),new(.13f,.1f,.13f))];
        itens[Insumo.Pao]=[Peca(Insumo.Pao,bola,"cd8540",new(0,.14f,0),new(.54f,.29f,.32f)),
            Peca(Insumo.Pao,bola,"f3c884",new(0,.25f,0),new(.36f,.09f,.13f))];
        itens[Insumo.Torta]=[Peca(Insumo.Torta,disco,"dca45c",new(0,.1f,0),new(.5f,.15f,.5f)),
            Peca(Insumo.Torta,disco,"cf3650",new(0,.18f,0),new(.41f,.04f,.41f)),
            Peca(Insumo.Torta,bola,"fff4dc",new(0,.22f,0),new(.17f,.11f,.17f))];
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

    internal const float Subida = .8f;
    static Vector3 Local(Junta p,bool alto=false) => new(p.X,Campo.Altura(p.X,p.Z)+Altura+(alto ? Subida : 0),p.Z);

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
        void Trecho(Vector3 a,Vector3 b,bool ligada)
        {
            // O eixo X acompanha o sentido e a inclinação do trecho.
            var x=b-a;
            var z=x.Cross(Vector3.Up).Normalized();
            var giro=new Basis(x,z.Cross(x).Normalized(),z);
            var centro=(a+b)/2;
            (ligada ? ativos : secos).Add(new(giro*Basis.FromScale(new(.5f,.5f,.6f)),centro));
            if (ligada) faixas.Add(new(giro,centro+giro.Y*.15f));
        }
        foreach (var c in rede.Canos)
        {
            pontos.Add(c.A);
            pontos.Add(c.B);
            var fim=rede.Destino(c);
            Trecho(Local(fim==c.A ? c.B : c.A),Local(fim),rede.Distancia(fim)>=0);
        }
        foreach (var e in rede.Elevadas)
        {
            bool ligada=rede.Distancia(e.Para)>=0;
            var antes=e.De;
            foreach (var j in e.Meio())
            {
                Trecho(Local(antes,antes!=e.De),Local(j,true),ligada);
                antes=j;
            }
            Trecho(Local(antes,true),Local(e.Para),ligada);
        }
        MontarPontes(rede);
        MontarPortais(rede);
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

    static Transform3D Barra(Vector3 a,Vector3 b,float grossura)
    {
        var x=b-a;
        var lado=Mathf.Abs(x.Normalized().Y)>.95f ? Vector3.Right : Vector3.Up;
        var z=x.Cross(lado).Normalized()*grossura;
        return new(new Basis(x,z.Cross(x).Normalized()*grossura,z),(a+b)/2);
    }

    // Escadas pelos lados da correia, vidro no trecho alto e corrimãos até as pontas.
    void MontarPontes(Industria rede)
    {
        List<Transform3D> placas=[], pecas=[];
        foreach (var e in rede.Elevadas)
        {
            var de=new Vector3(e.De.X,0,e.De.Z);
            var x=new Vector3(e.Passo().X,0,e.Passo().Z);
            var z=x.Cross(Vector3.Up);
            float l=e.Extensao();
            Vector3 Em(float s,float lado,float y)
            {
                var p=de+x*s+z*lado;
                return p+Vector3.Up*(Campo.Altura(p.X,p.Z)+y);
            }
            float Piso(float s) => PonteMina.Altura(s,l);
            var giro=new Basis(x,Vector3.Up,x.Cross(Vector3.Up));
            const int degraus=7;
            foreach (float lado in new[]{-1f,1f})
            {
                for (int ponta=0;ponta<2;ponta++)
                for (int i=1;i<=degraus;i++)
                {
                    float t=PonteMina.Escada*(i-.5f)/degraus, s=ponta==0 ? t : l-t;
                    pecas.Add(new(giro*Basis.FromScale(new(.25f,.06f,.2f)),Em(s,lado*.44f,PonteMina.Piso*i/degraus-.03f)));
                }
                // Longarina e corrimão acompanham a escada e o piso.
                float[] cortes=[0,PonteMina.Escada,l-PonteMina.Escada,l];
                for (int i=0;i<3;i++)
                {
                    float a=cortes[i], b=cortes[i+1];
                    pecas.Add(Barra(Em(a,lado*.56f,Piso(a)-.03f),Em(b,lado*.56f,Piso(b)-.03f),.08f));
                    pecas.Add(Barra(Em(a,lado*.56f,Piso(a)+.92f),Em(b,lado*.56f,Piso(b)+.92f),.055f));
                }
                foreach (float s in cortes) pecas.Add(Barra(Em(s,lado*.56f,0),Em(s,lado*.56f,Piso(s)+.95f),.07f));
                // Os apoios ficam entre dois metros inteiros e deixam passar a linha de baixo.
                for (float s=3.5f;s<l-2;s+=2) pecas.Add(Barra(Em(s,lado*.56f,0),Em(s,lado*.56f,PonteMina.Piso+.92f),.07f));
            }
            for (float s=PonteMina.Escada;s<l-PonteMina.Escada-.01f;)
            {
                float fim=Mathf.Min(s+1,l-PonteMina.Escada);
                placas.Add(new(giro*Basis.FromScale(new(fim-s-.03f,.045f,1.06f)),Em((s+fim)/2,0,PonteMina.Piso-.03f)));
                s=fim;
            }
        }
        Aplicar(vidros,placas);
        Aplicar(barras,pecas);
    }

    // Um portal por separador, com o item escolhido em cima.
    readonly List<(Insumo tipo,Transform3D lugar)> icones = new();
    void MontarPortais(Industria rede)
    {
        List<Transform3D> pecas=[];
        icones.Clear();
        foreach (var (c,tipo) in rede.Filtros)
        {
            var p=(Local(c.A)+Local(c.B))/2;
            var x=(Local(c.B)-Local(c.A)) with { Y=0 };
            var giro=new Basis(x.Normalized(),Vector3.Up,x.Normalized().Cross(Vector3.Up));
            foreach (float s in new[]{-1f,1f}) pecas.Add(new(giro*Basis.FromScale(new(.14f,1.35f,.1f)),p+giro*new Vector3(0,.12f,s*.43f)));
            pecas.Add(new(giro*Basis.FromScale(new(.44f,.1f,.98f)),p+Vector3.Up*.83f));
            icones.Add((tipo,new(giro.Scaled(Vector3.One*1.15f),p+Vector3.Up*.9f)));
        }
        Aplicar(portais,pecas);
    }

    readonly Dictionary<Insumo,int> contagem = new();

    // A vitrine traz os itens parados fora das esteiras: balcões do galpão, caixote da ponte e mesa.
    public void Atualizar(Fazenda fazenda,List<(Insumo Tipo,Transform3D Lugar)> vitrine)
    {
        var rede=fazenda.Industria;
        if (anterior!=rede || revisao!=rede.Revisao) Montar(rede);
        // Um metro por segundo. O segundo inteiro é o instante em que a simulação move os itens.
        float u=(float)(fazenda.Tempo%1+fazenda.Fracao);
        movimento.SetShaderParameter("deslocamento",u%1);
        contagem.Clear();
        int presos=0;
        foreach (var (tipo,_) in icones) contagem[tipo]=contagem.GetValueOrDefault(tipo)+1;
        foreach (var (tipo,_) in vitrine) contagem[tipo]=contagem.GetValueOrDefault(tipo)+1;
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
        void Por(Insumo tipo,Transform3D lugar)
        {
            int i=contagem.GetValueOrDefault(tipo);
            contagem[tipo]=i+1;
            foreach (var parte in itens[tipo]) parte.Lote.SetInstanceTransform(i,lugar*parte.Encaixe);
        }
        foreach (var (tipo,lugar) in icones) Por(tipo,lugar);
        foreach (var (tipo,lugar) in vitrine) Por(tipo,lugar);
        foreach (var v in rede.Volumes)
        {
            var de=v.Anterior==default ? v.Posicao : v.Anterior;
            var p=Local(de,v.Anterior==default ? v.Alto : v.AnteriorAlto).Lerp(Local(v.Posicao,v.Alto),Mathf.Min(1,u))+Vector3.Up*.21f;
            var frente=v.Posicao-de;
            var giro=new Basis(Vector3.Up,frente.X==0 && frente.Z!=0 ? Mathf.Pi/2 : 0);
            Por(v.Tipo,new(giro,p));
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
