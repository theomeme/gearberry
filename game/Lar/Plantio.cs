using Godot;
using System.Collections.Generic;
using static Godot.Mathf;
using static Gearberry.Oficina;

namespace Gearberry;

// Campos de trigo com o pórtico que os colhe, e o anexo em que o moinho recebe o grão.
public partial class Passeio
{
    const float Trilho=.5f, RaioDoMolinete=.46f;

    sealed record Trigal(Lavoura Campo,Node3D Base,MultiMeshInstance3D Plantas,Node3D Portico,Node3D Molinete,MeshInstance3D Nivel,Label3D Placa);

    readonly Dictionary<int,Trigal> trigais = new();
    // Campos do mesmo tamanho repetem as malhas.
    readonly Dictionary<(int Largura,int Fundura),MultiMesh> searas = new();
    readonly Dictionary<Lavoura,ArrayMesh> canteirosDeTrigo = new();
    readonly Dictionary<int,(ArrayMesh Armacao,ArrayMesh Molinete)> porticos = new();
    readonly ShaderMaterial trigo = new() { Shader=GD.Load<Shader>("res://Lar/Trigo.gdshader") };
    ArrayMesh? feixe;
    Label3D placaMoinho = null!;
    float ritmoDasPas = 1;

    // Seis hastes e cinco espigas em meio metro quadrado. A espiga guarda onde se prende.
    static ArrayMesh Feixe()
    {
        var t=new SurfaceTool();
        t.Begin(Mesh.PrimitiveType.Triangles);
        void Ponto(Vector3 p,Vector3 normal,bool espiga,Vector3 raiz)
        {
            t.SetNormal(normal);
            t.SetColor(espiga ? Colors.Red : Colors.Black);
            t.SetUV(new(raiz.X,raiz.Z));
            t.SetUV2(new(raiz.Y,0));
            t.AddVertex(p);
        }
        var sorte=new System.Random(7);
        for (int i=0;i<6;i++)
        {
            float a=i*Tau/6+.4f, r=i==5 ? .02f : .17f;
            var pe=new Vector3(r*Cos(a),0,r*Sin(a));
            var ponta=new Vector3(pe.X*1.35f,.7f+.17f*sorte.NextSingle(),pe.Z*1.35f);
            var normal=(Vector3.Up+pe*1.6f).Normalized();
            // Duas folhas cruzadas por haste.
            foreach (var l in new[]{new Vector3(-Sin(a),0,Cos(a))*.06f,new Vector3(Cos(a),0,Sin(a))*.06f})
                foreach (var p in new[]{pe-l,pe+l,ponta}) Ponto(p,normal,false,default);
            if (i==5) continue;
            var fora=new Vector3(Cos(a),0,Sin(a));
            var topo=ponta+Vector3.Up*.33f+fora*.07f;
            var meio=ponta.Lerp(topo,.42f);
            for (int k=0;k<4;k++)
            {
                Vector3 Volta(int n) => meio+new Vector3(Cos(a+n*Pi/2),0,Sin(a+n*Pi/2))*.09f;
                // Cada face tem a própria inclinação, para o sol desenhar a espiga.
                float b=a+(k+.5f)*Pi/2;
                var face=new Vector3(Cos(b),.62f,Sin(b)).Normalized();
                foreach (var p in new[]{ponta,Volta(k),Volta(k+1),topo,Volta(k+1),Volta(k)}) Ponto(p,face,true,ponta);
            }
        }
        return t.Commit();
    }

    // As fileiras acompanham o pórtico, que as corta uma por vez.
    MultiMesh Seara(int largura,int fundura)
    {
        if (searas.TryGetValue((largura,fundura),out var pronta)) return pronta;
        var lote=new MultiMesh { TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseCustomData=true,Mesh=feixe??=Feixe(),InstanceCount=largura*fundura*4 };
        var acaso=new System.Random(61);
        for (int i=0,n=0;i<largura*2;i++)
        for (int j=0;j<fundura*2;j++,n++)
        {
            float x=.25f+i*.5f, z=.25f+j*.5f, alto=.9f+.2f*acaso.NextSingle();
            lote.SetInstanceTransform(n,new(new Basis(Vector3.Up,acaso.NextSingle()*Tau)*Basis.FromScale(new(1.05f,alto,1.05f)),
                new(x+.07f*(acaso.NextSingle()-.5f),.05f,z+.1f*(acaso.NextSingle()-.5f))));
            lote.SetInstanceCustomData(n,new(x,acaso.NextSingle(),0,0));
        }
        return searas[(largura,fundura)]=lote;
    }

    // Encostada no canto de saída, fora da área plantada.
    static Vector2 Cacamba(Lavoura l) => new(l.X+(l.Canto<2 ? l.Largura+.52f : -.52f),l.Z+(l.Canto is 0 or 3 ? l.Fundura : 0));
    static bool LivreCampo(Lavoura l,Vector2 p) => Cacamba(l) is var c && !(Abs(p.X-c.X)<.52f && Abs(p.Y-c.Y)<.64f);

    // Terra arada, trilhos, calha e a caçamba no canto de saída.
    void DesenharCampo(Node3D g,Lavoura l)
    {
        var c=carpintaria;
        float w=l.Largura, d=l.Fundura;
        c.Caixa(g,new(w/2,-.16f,d/2),new(w+.2f,.4f,d+.2f),"8d6238");
        for (int i=0;i<l.Largura*2;i++) c.Caixa(g,new(.25f+i*.5f,.05f,d/2),new(.32f,.08f,d+.1f),"a87b49");
        foreach (float z in new[]{-Trilho,d+Trilho})
        {
            for (float x=0;x<=w;x+=1) c.Caixa(g,new(x,.03f,z),new(.2f,.08f,.36f),"7a4728");
            c.Caixa(g,new(w/2,.1f,z),new(w+1,.08f,.1f),"5b6a72");
            foreach (int s in new[]{-1,1}) c.Caixa(g,new(w/2+s*(w/2+.48f),.2f,z),new(.1f,.3f,.24f),"e07a35");
        }
        bool sul=l.Canto is 0 or 3;
        float saida=sul ? d : 0, fora=sul ? 1 : -1;
        c.Caixa(g,new(w/2,.3f,saida+fora*.2f),new(w+.5f,.09f,.3f),"3f4753");
        c.Caixa(g,new(w/2,.38f,saida+fora*.34f),new(w+.5f,.18f,.05f),"ffb732");
        for (int i=0;i<=l.Largura/4;i++) c.Caixa(g,new(w*i/(l.Largura/4),.14f,saida+fora*.24f),new(.08f,.3f,.2f),"24433f");
        // Caçamba. O lado de fora encosta na primeira junta da esteira.
        var lugar=Cacamba(l)-new Vector2(l.X,l.Z);
        var b=Grupo(g,"Cacamba",new(lugar.X,0,lugar.Y),l.Canto<2 ? 0 : 180);
        c.Caixa(b,new(0,.36f,0),new(.52f,.5f,.72f),"287768");
        foreach (int s in new[]{-1,1})
        {
            c.Caixa(b,new(s*.27f,.74f,0),new(.06f,.34f,.8f),"287768");
            c.Caixa(b,new(0,.74f,s*.38f),new(.52f,.34f,.06f),"287768");
            c.Caixa(b,new(.32f,.7f,s*.36f),new(.16f,.58f,.08f),"ffb732");
        }
        c.Caixa(b,new(.32f,1.02f,0),new(.16f,.1f,.8f),"ffb732");
        c.Caixa(b,new(.36f,.45f,0),new(.22f,.12f,.62f),"24433f");
    }

    void DesenharPortico(Node3D g,int fundura)
    {
        var c=carpintaria;
        const string verde="287768", ouro="ffb732";
        float m=fundura/2f+Trilho;
        foreach (int s in new[]{-1,1})
        {
            c.Caixa(g,new(0,.36f,s*m),new(1.12f,.18f,.24f),"24433f");
            foreach (int k in new[]{-1,1})
            {
                c.Haste(g,new(k*.38f,.25f,s*m-.09f),new(k*.38f,.25f,s*m+.09f),.24f,Ferro);
                c.Haste(g,new(k*.4f,.42f,s*m),new(k*.09f,2.2f,s*m),.12f,verde);
            }
            c.Caixa(g,new(0,1.2f,s*m),new(.5f,.1f,.12f),verde);
            c.Caixa(g,new(0,2.28f,s*m),new(.56f,.34f,.42f),ouro);
        }
        c.Caixa(g,new(0,2.34f,0),new(.2f,.18f,2*m),verde);
        c.Caixa(g,new(0,1.86f,0),new(.12f,.1f,2*m),verde);
        for (int i=0;i<fundura;i++)
        {
            float a=-m+i*2*m/fundura, b=a+2*m/fundura;
            c.Haste(g,new(0,i%2==0 ? 2.3f : 1.88f,a),new(0,i%2==0 ? 1.88f : 2.3f,b),.07f,verde);
        }
        // Barra de corte e rosca que leva o grão até a calha.
        c.Caixa(g,new(0,.26f,0),new(.36f,.12f,fundura),"5b6a72");
        c.Haste(g,new(0,.4f,-fundura/2f),new(0,.4f,fundura/2f),.17f,ouro);
        foreach (int s in new[]{-1,1}) c.Caixa(g,new(0,.98f,s*(fundura/2f+.06f)),new(.2f,1.2f,.08f),"e07a35");
        // Cabine com a janela para o campo.
        c.Caixa(g,new(0,2.78f,m-.9f),new(.8f,.72f,.86f),"f3ecd9");
        c.Caixa(g,new(0,2.86f,m-.9f),new(.84f,.36f,.62f),"3f7f8c");
        c.Caixa(g,new(0,3.18f,m-.9f),new(.98f,.1f,1.02f),"e07a35");
    }

    void DesenharMolinete(Node3D g,int fundura)
    {
        var c=carpintaria;
        float l=fundura-.1f;
        c.Haste(g,new(0,0,-l/2),new(0,0,l/2),.1f,"5b6a72");
        for (int i=0;i<6;i++)
        {
            float a=i*Tau/6;
            var p=new Vector3(RaioDoMolinete*Cos(a),RaioDoMolinete*Sin(a),0);
            c.Caixa(g,p,new(.05f,.12f,l),"e07a35").RotateZ(a+Pi/2);
            for (int k=0;k<=2;k++) c.Haste(g,new(0,0,(k-1)*(l/2-.05f)),p+Vector3.Back*(k-1)*(l/2-.05f),.045f,"f3ecd9");
        }
    }

    Trigal Plantar(Node3D pai,Lavoura l)
    {
        var raiz=Grupo(pai,$"Campo{l.Id}",new(l.X,Campo.Altura(l.X+l.Largura/2f,l.Z+l.Fundura/2f),l.Z));
        var forma=new Lavoura { Largura=l.Largura,Fundura=l.Fundura,Canto=l.Canto };
        if (!canteirosDeTrigo.TryGetValue(forma,out var chao))
        {
            var g=new Node3D();
            DesenharCampo(g,l);
            canteirosDeTrigo[forma]=chao=molde.Fundir(g);
        }
        if (!porticos.TryGetValue(l.Fundura,out var p))
        {
            Node3D a=new(), b=new();
            DesenharPortico(a,l.Fundura);
            DesenharMolinete(b,l.Fundura);
            porticos[l.Fundura]=p=(molde.Fundir(a),molde.Fundir(b));
        }
        raiz.AddChild(new MeshInstance3D { Name="Chao",Mesh=chao });
        var plantas=new MultiMeshInstance3D { Name="Trigo",Multimesh=Seara(l.Largura,l.Fundura),MaterialOverride=trigo,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off };
        raiz.AddChild(plantas);
        var portico=Grupo(raiz,"Portico",new(0,0,l.Fundura/2f));
        portico.AddChild(new MeshInstance3D { Mesh=p.Armacao });
        var molinete=Grupo(portico,"Molinete",new(0,.98f,0));
        molinete.AddChild(new MeshInstance3D { Mesh=p.Molinete });
        var lugar=Cacamba(l)-new Vector2(l.X,l.Z);
        var cacamba=new Vector3(lugar.X,0,lugar.Y);
        var placa=HortaSolar.Placa(raiz,cacamba+Vector3.Up*1.5f);
        placa.PixelSize=.003f;
        placa.VisibilityRangeEnd=11;
        var nivel=carpintaria.Caixa(raiz,cacamba+Vector3.Up*.62f,new(.48f,.02f,.7f),"efb23c");
        return new(l,raiz,plantas,portico,molinete,nivel,placa);
    }

    // Um campo pequeno no meio da colheita, para a ficha da obra.
    public void ExporCampo(Node3D pai)
    {
        var t=Plantar(pai,new() { Largura=8,Fundura=5 });
        t.Base.Position=new(-4,0,-2.5f);
        t.Placa.Hide();
        t.Nivel.Hide();
        t.Portico.Position=t.Portico.Position with { X=2.6f };
        t.Plantas.SetInstanceShaderParameter("crescimento",1f);
        t.Plantas.SetInstanceShaderParameter("corte",2.6f);
        t.Plantas.SetInstanceShaderParameter("lado",-1f);
    }

    void AtualizarCampos(Fazenda fazenda)
    {
        var mina=fazenda.Industria;
        foreach (var (id,t) in trigais)
        {
            if (mina.LavouraPorId(id)==t.Campo) continue;
            t.Base.QueueFree();
            trigais.Remove(id);
        }
        trigo.SetShaderParameter("visitante",camera.Position);
        foreach (var l in mina.Lavouras)
        {
            if (!trigais.TryGetValue(l.Id,out var t)) trigais[l.Id]=t=Plantar(this,l);
            double adiante=fazenda.Fracao*(fazenda.Chuva && !l.Maduro ? 2 : 1);
            float cresceu=(float)Min((l.Crescimento+adiante)/Lavoura.Crescer,1);
            float colhido=l.Maduro ? (float)Min(l.Colhido+(l.Esperando ? 0 : adiante),l.Largura) : 0;
            float x=l.Volta ? l.Largura-colhido : colhido;
            t.Plantas.SetInstanceShaderParameter("crescimento",cresceu);
            t.Plantas.SetInstanceShaderParameter("corte",x);
            t.Plantas.SetInstanceShaderParameter("lado",colhido>0 ? l.Volta ? 1f : -1f : 0f);
            t.Portico.Position=t.Portico.Position with { X=x };
            t.Molinete.Rotation=new(0,0,-x/RaioDoMolinete*1.3f);
            float cheia=l.Saida/(float)Lavoura.Cacamba;
            t.Nivel.Visible=l.Saida>0;
            t.Nivel.Position=t.Nivel.Position with { Y=.62f+.13f*cheia };
            t.Nivel.Scale=new(.48f,.02f+.26f*cheia,.7f);
            t.Placa.Text=l.Esperando ? "Trigo · Caçamba cheia" : l.Maduro ? "Trigo · Colhendo" : $"Trigo · {(int)(100*cresceu)}%";
        }
    }

    // --- Moinho ---

    // Anexo de madeira encostado na torre, com as duas portas viradas para o oeste.
    void MontarAnexo()
    {
        var modelo=new Node3D();
        var c=carpintaria;
        const string tabua="b0713f", quina="6d4030";
        c.Caixa(modelo,new(0,.14f,0),new(1.62f,.42f,3),"8d8f93");
        c.Caixa(modelo,new(0,1.12f,0),new(1.5f,1.7f,2.88f),tabua);
        for (int i=0;i<=8;i++) c.Caixa(modelo,new(-.755f,1.12f,-1.32f+i*.33f),new(.02f,1.68f,.03f),"8d5630");
        foreach (int s in new[]{-1,1})
        {
            c.Caixa(modelo,new(-.74f,1.15f,s*1.42f),new(.14f,1.78f,.14f),quina);
            c.Caixa(modelo,new(0,1.96f,s*1.42f),new(1.5f,.12f,.12f),quina);
        }
        c.Caixa(modelo,new(-.05f,2.2f,0),new(1.95f,.12f,3.3f),"c9402f").RotateZ(Pi/11);
        c.Caixa(modelo,new(.42f,2.02f,0),new(.66f,.3f,2.7f),tabua);
        // Funil do grão e bica da farinha. Verde recebe e amarelo entrega.
        foreach (int s in new[]{-1,1})
        {
            string cor=s<0 ? "43c5a4" : "ffb732";
            var porta=Grupo(modelo,"Porta",new(-.82f,.62f,s));
            c.Caixa(porta,new(0,-.17f,0),new(.34f,.12f,.66f),"24433f");
            foreach (int k in new[]{-1,1}) c.Caixa(porta,new(0,.08f,k*.36f),new(.36f,.58f,.08f),cor);
            c.Caixa(porta,new(0,.4f,0),new(.38f,.1f,.8f),cor);
            c.Caixa(porta,new(.06f,.1f,0),new(.02f,.46f,.62f),"2c211c");
        }
        // Espiga pintada entre as portas.
        c.Caixa(modelo,new(-.78f,1.42f,0),new(.06f,.62f,.62f),"efe2c4");
        c.Haste(modelo,new(-.83f,1.18f,0),new(-.83f,1.5f,0),.04f,"cf9f45");
        c.Elipsoide(modelo,new(-.83f,1.62f,0),new(.06f,.2f,.11f),"f0b23c");
        for (int i=0;i<3;i++)
            foreach (int s in new[]{-1,1}) c.Elipsoide(modelo,new(-.83f,1.34f+i*.1f,s*.08f),new(.06f,.15f,.09f),"f0b23c");
        var anexo=Grupo(this,"AnexoMoinho",new(-14.65f,0,-7));
        anexo.AddChild(new MeshInstance3D { Mesh=molde.Fundir(modelo) });
        Bloco(-14.65f,-7,1.5f,2.9f);
        placaMoinho=HortaSolar.Placa(this,new(-15.75f,2.05f,-7));
        placaMoinho.PixelSize=.003f;
        placaMoinho.VisibilityRangeEnd=11;
    }

    void AtualizarMoinho(Fazenda fazenda,float delta)
    {
        var m=fazenda.Industria.Moinho;
        ritmoDasPas=MoveToward(ritmoDasPas,m.Produzindo ? 3.4f : 1,delta*1.2f);
        placaMoinho.Text="Moinho"+(m.Cheia ? " · Saída cheia" : m.Falta()!=null ? " · Falta trigo" : " · Moendo");
        Expor(new(Basis.Identity,new(-15.52f,.5f,-6)),Insumo.Farinha,(m.Saida+1)/2,.12f,.13f,.62f);
    }

    void LiberarCampos()
    {
        foreach (var s in searas.Values) s.Dispose();
        searas.Clear();
        feixe?.Dispose();
        trigo.Dispose();
    }
}
