using Godot;
using static Godot.Mathf;
using static Gearberry.Oficina;

namespace Gearberry;

// Torre de cultivo e silo. São redondos e altos, por isso não usam a base das outras máquinas.
public partial class Passeio
{
    const int Andares = 4;
    static float Andar(int k) => .74f+k*1.42f;

    ArrayMesh? malhaTorre, malhaAneis, malhaFolhas, malhaFrutos, malhaSilo;
    // Todas as torres recebem a mesma parte da luz, então um material basta.
    readonly StandardMaterial3D luzDaTorre = new() { AlbedoColor=new("fff0b8"),EmissionEnabled=true,Emission=new("fff0b8"),EmissionEnergyMultiplier=2 };

    // O silo e a torre seguram o passeio pelo contorno redondo. As duas bocas do silo deixam a frente dele reta.
    static bool Esbarra(MaquinaMina m,Vector2 p)
    {
        if (!m.Ocupa(p.X,p.Y,.24f)) return false;
        float raio=m.Tipo==Extrator.Torre ? 1.72f : m.Armazena ? 1.5f : 0;
        if (raio==0 || p.DistanceTo(new(m.Local.X,m.Local.Z))<raio+.24f) return true;
        return m.Armazena && (SetorCultivo.Transformar(m.Local).AffineInverse()*new Vector3(p.X,0,p.Y)).Z<-.9f;
    }

    Posto MontarTorre(Node3D pai,float x,float z,int giro)
    {
        var c=carpintaria;
        ArrayMesh Fazer(ref ArrayMesh? pronta,System.Action<Node3D> desenhar)
        {
            if (pronta!=null) return pronta;
            var g=new Node3D();
            desenhar(g);
            return pronta=molde.Fundir(g);
        }
        var raiz=Grupo(pai,"Torre",new(x,Campo.Altura(x,z),z));
        raiz.Rotation=new(0,giro*Pi/2,0);
        var corpo=Grupo(raiz,"Equipamento");
        corpo.AddChild(new MeshInstance3D { Mesh=Fazer(ref malhaTorre,DesenharTorre) });
        corpo.AddChild(new MeshInstance3D { Name="Luzes",MaterialOverride=luzDaTorre,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,
            Mesh=Fazer(ref malhaAneis,g=>{ for (int k=0;k<Andares;k++) c.Anel(g,new(0,Andar(k)+1.2f,0),1.24f,.13f,"fff0b8"); }) });
        var plantas=Grupo(corpo,"Movimento");
        for (int k=0;k<Andares;k++)
        {
            // Os andares repetem a mesma muda, cada um virado para um lado.
            var andar=Grupo(plantas,"Andar",new(0,Andar(k)+.1f,0),k*37);
            andar.AddChild(new MeshInstance3D { Mesh=Fazer(ref malhaFolhas,DesenharFolhas) });
            andar.AddChild(new MeshInstance3D { Mesh=Fazer(ref malhaFrutos,DesenharFrutos) });
        }
        var placa=HortaSolar.Placa(raiz,new(0,1.95f,-1.85f));
        placa.PixelSize=.003f;
        placa.VisibilityRangeEnd=11;
        var posto=new Posto(Extrator.Torre,new(x,z),raiz,corpo,plantas,Grupo(corpo,"Motor"),placa,c.Caixa(corpo,new(0,.3f,-1.66f),new(1,.08f,.05f),"65f6ae"));
        Crescer(posto,1);
        return posto;
    }

    void DesenharTorre(Node3D g)
    {
        var c=carpintaria;
        const string verde="287768";
        c.Cilindro(g,new(0,.02f,0),3.3f,.86f,verde);
        c.Cilindro(g,new(0,.49f,0),3.42f,.1f,"ffb732");
        c.Cilindro(g,new(0,3.3f,0),.4f,5.7f,"3aa79a");
        for (int k=0;k<Andares;k++)
        {
            c.Cilindro(g,new(0,Andar(k)-.04f,0),2.84f,.14f,"dc9850");
            c.Cilindro(g,new(0,Andar(k)+.03f,0),2.7f,.14f,"59372b");
        }
        for (int i=0;i<8;i++)
        {
            float a=(i+.5f)*Tau/8;
            var p=new Vector3(1.5f*Cos(a),0,1.5f*Sin(a));
            c.Haste(g,p+Vector3.Up*.45f,p+Vector3.Up*6.3f,.1f,verde);
            // Oito faces de vidro entre os montantes.
            float b=i*Tau/8;
            molde.Vidro(g,new(1.4f*Cos(b),3.4f,1.4f*Sin(b)),new(.02f,5.8f,1.14f),"c9f3f526").RotateY(-b);
        }
        c.Cilindro(g,new(0,6.38f,0),3.36f,.24f,verde);
        c.Peca(g,cone,new(0,6.82f,0),new(3.1f,.66f,3.1f),"e07a35");
        c.Elipsoide(g,new(0,7.2f,0),Vector3.One*.42f,"ffb732");
        // Boca de saída, na altura das esteiras.
        var porta=Grupo(g,"Porta",new(0,.62f,-1.58f));
        c.Caixa(porta,new(0,-.17f,0),new(.66f,.12f,.42f),"24433f");
        foreach (int s in new[]{-1,1}) c.Caixa(porta,new(s*.36f,.08f,0),new(.08f,.58f,.42f),"ffb732");
        c.Caixa(porta,new(0,.4f,0),new(.8f,.1f,.44f),"ffb732");
        c.Haste(g,new(0,1.7f,-1.36f),new(0,1.02f,-1.58f),.34f,"3aa79a");
    }

    void DesenharFolhas(Node3D g)
    {
        string[] tons=["74b84e","8cca5a","5fa347"];
        for (int i=0;i<15;i++)
        {
            float a=i*Tau/15;
            carpintaria.Elipsoide(g,new(1.04f*Cos(a),.2f,1.04f*Sin(a)),new(.5f,.46f,.5f),tons[i%3]);
        }
        for (int i=0;i<8;i++)
        {
            float a=i*Tau/8;
            carpintaria.Elipsoide(g,new(.55f*Cos(a),.22f,.55f*Sin(a)),new(.48f,.46f,.48f),tons[(i+1)%3]);
        }
    }

    void DesenharFrutos(Node3D g)
    {
        for (int i=0;i<15;i++)
        {
            float a=(i+.5f)*Tau/15;
            carpintaria.Elipsoide(g,new(1.24f*Cos(a),i%2==0 ? .2f : .3f,1.24f*Sin(a)),new(.2f,.23f,.2f),i%3==0 ? "f0574a" : "e5342f");
        }
    }

    // De 0 a 1. As folhas crescem primeiro e os morangos aparecem no último terço.
    static void Crescer(Posto torre,float quanto)
    {
        float folha=SmoothStep(0,1,Clamp(quanto/.7f,0,1)), fruto=SmoothStep(0,1,Clamp((quanto-.6f)/.35f,0,1));
        foreach (Node3D andar in torre.Movimento.GetChildren())
        {
            andar.GetChild<Node3D>(0).Scale=new(.8f+.2f*folha,.22f+.78f*folha,.8f+.2f*folha);
            var frutos=andar.GetChild<Node3D>(1);
            frutos.Visible=fruto>0;
            frutos.Scale=new(1,Max(.05f,fruto),1);
        }
    }

    void AnimarTorre(Posto posto,Fazenda fazenda,MaquinaMina m)
    {
        double adiante=m.Produzindo ? fazenda.Fracao*fazenda.Industria.Luz : 0;
        float t=(float)Min((m.Progresso+adiante)/m.Segundos,1);
        // Com a saída cheia, os andares esperam prontos para colher.
        Crescer(posto,m.Cheia ? 1 : t);
        posto.Barra.Scale=new(1.3f*Max(.001f,m.Cheia ? 1 : t),.08f,.05f);
        Expor(posto.Base.Transform*new Transform3D(Basis.Identity,new(0,.5f,-1.5f)),Insumo.Morango,(m.Saida+1)/2,.14f,.1f,.7f);
    }

    static void AnimarSilo(Posto posto,MaquinaMina m)
    {
        float nivel=Max(.004f,m.Saida/(float)MaquinaMina.Silo);
        posto.Barra.Scale=new(.3f,2.66f*nivel,.05f);
        posto.Barra.Position=new(0,.77f+1.33f*nivel,-1.47f);
    }

    readonly CylinderMesh cone = new() { TopRadius=.06f,BottomRadius=.5f,Height=1,RadialSegments=14,Rings=1 };

    Posto MontarSilo(Node3D pai,float x,float z,int giro)
    {
        if (malhaSilo==null)
        {
            var g=new Node3D();
            DesenharSilo(g);
            malhaSilo=molde.Fundir(g);
        }
        var raiz=Grupo(pai,"Silo",new(x,Campo.Altura(x,z),z));
        raiz.Rotation=new(0,giro*Pi/2,0);
        var corpo=Grupo(raiz,"Equipamento");
        corpo.AddChild(new MeshInstance3D { Mesh=malhaSilo });
        var placa=HortaSolar.Placa(raiz,new(0,1.95f,-1.85f));
        placa.PixelSize=.003f;
        placa.VisibilityRangeEnd=11;
        // A barra é o nível do trigo atrás do visor.
        return new(Extrator.Silo,new(x,z),raiz,corpo,Grupo(corpo,"Movimento"),Grupo(corpo,"Motor"),placa,carpintaria.Caixa(corpo,new(0,2,-1.47f),new(.3f,1,.05f),"f2bf4c"));
    }

    void DesenharSilo(Node3D g)
    {
        var c=carpintaria;
        const string creme="efe2c4", latao="ce904a";
        c.Cilindro(g,new(0,-.05f,0),3,.5f,"b9a988");
        c.Cilindro(g,new(0,2.1f,0),2.8f,4,creme);
        foreach (float y in new[]{.42f,1.5f,2.7f,3.95f}) c.Cilindro(g,new(0,y,0),2.9f,.13f,latao);
        c.Peca(g,cone,new(0,4.75f,0),new(3.3f,1.35f,3.3f),"c9402f");
        c.Elipsoide(g,new(0,5.5f,0),Vector3.One*.34f,latao);
        // Visor do nível, entre as duas portas.
        c.Caixa(g,new(0,2.1f,-1.4f),new(.5f,2.9f,.1f),"287768");
        c.Caixa(g,new(0,2.1f,-1.44f),new(.36f,2.72f,.06f),"173b34");
        foreach (int s in new[]{-1,1})
        {
            string cor=s>0 ? "43c5a4" : "ffb732";
            var porta=Grupo(g,"Porta",new(s,.62f,-1.45f));
            c.Caixa(porta,new(0,-.17f,.1f),new(.66f,.12f,.62f),"24433f");
            foreach (int k in new[]{-1,1}) c.Caixa(porta,new(k*.36f,.08f,.1f),new(.08f,.58f,.62f),cor);
            c.Caixa(porta,new(0,.4f,.1f),new(.8f,.1f,.64f),cor);
        }
        // Elevador de grãos da entrada até o telhado.
        c.Haste(g,new(1,.95f,-1.3f),new(1,4.35f,-1.02f),.24f,"5b6a72");
        c.Haste(g,new(1,4.35f,-1.02f),new(.45f,4.75f,-.5f),.2f,"5b6a72");
        c.Caixa(g,new(1,4.38f,-1.02f),new(.34f,.3f,.34f),latao);
        // Porta de manutenção no lado oposto.
        c.Caixa(g,new(0,1.12f,1.38f),new(.95f,1.35f,.14f),"995c34");
        c.Caixa(g,new(.3f,1.12f,1.46f),new(.08f,.2f,.05f),latao);
    }
}
