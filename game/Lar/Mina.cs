using Godot;
using static Gearberry.Oficina;

namespace Gearberry;

public partial class Passeio
{
    // Encosta a oeste da pedreira. O declive já impedia estufas aqui nas versões anteriores.
    static readonly Rect2 Patio = new(-16.3f,11.4f,9.5f,6.4f);
    static readonly Vector2 MiranteMina = new(-11.6f,8.7f);
    public bool VistaMina => new Rect2(-15.4f,7.9f,7.6f,9).HasPoint(pos) && !NaBancada && AlvoColeta==null;
    Node3D lingotes = null!, chapas = null!;

    static bool NoPatio(float x,float z) => Patio.HasPoint(new(x,z));

    (Vector2,float,float) VisitaMina() =>
        (Livre(MiranteMina) ? MiranteMina : new(-11.6f,12.2f),Mathf.Pi,-.045f);

    void MontarMina()
    {
        MontarPosto(Extrator.Perfuratriz,-9.55f,16.1f,0,"d08b2c",Broca);
        MontarPosto(Extrator.Draga,-12.65f,16.1f,0,"3b7f94",Draga);
        MontarPosto(Extrator.Forno,-15.05f,13.1f,-Mathf.Pi/2,"9a4a35",Forno);
        MontarPosto(Extrator.Montadora,-8.1f,12.95f,Mathf.Pi/2,"5a6f9c",Montadora);
    }

    void Broca(Node3D m,Node3D movel,string tinta)
    {
        var c=carpintaria;
        for(int i=0;i<7;i++)
        {
            float a=i*Mathf.Tau/7;
            var p=new Vector3(.62f*Mathf.Cos(a),.4f,.42f*Mathf.Sin(a));
            c.Elipsoide(m,p,new(.55f,.42f+.06f*(i%3),.5f),i%2==0 ? "5d5a60" : "6e6666");
            c.Elipsoide(m,p+new Vector3(.08f,.17f,-.1f),new(.21f,.14f,.19f),"d3713a");
        }
        foreach(int x in new[]{-1,1})
        foreach(int z in new[]{-1,1})
            c.Haste(m,new(x*1.02f,.3f,z*.66f),new(x*.24f,3.05f,z*.2f),.11f,tinta);
        foreach(float y in new[]{1.45f,2.2f})
        {
            float l=Mathf.Lerp(1.02f,.24f,(y-.3f)/2.75f), p=Mathf.Lerp(.66f,.2f,(y-.3f)/2.75f);
            foreach(int s in new[]{-1,1})
            {
                c.Haste(m,new(-l,y,s*p),new(l,y,s*p),.07f,Ferro);
                c.Haste(m,new(s*l,y,-p),new(s*l,y,p),.07f,Ferro);
            }
        }
        c.Caixa(m,new(0,3.1f,0),new(.68f,.2f,.6f),Latao);
        c.Cilindro(m,new(0,3.3f,0),.36f,.24f,tinta);
        movel.Position=new(0,1.7f,0);
        c.Cilindro(movel,default,.15f,2.5f,"c9d2d2");
        for(int i=0;i<22;i++)
        {
            float a=i*.62f;
            c.Caixa(movel,new(.13f*Mathf.Cos(a),-1.15f+i*.068f,.13f*Mathf.Sin(a)),new(.22f,.045f,.14f),Latao).RotateY(-a);
        }
    }

    void Draga(Node3D m,Node3D movel,string tinta)
    {
        var c=carpintaria;
        c.Elipsoide(m,new(.45f,.36f,.12f),new(1.4f,.85f,1.1f),"e6c98a");
        c.Elipsoide(m,new(-.55f,.31f,.22f),new(1,.5f,.9f),"d9b872");
        foreach(int s in new[]{-1,1})
        {
            c.Haste(m,new(-.95f,.3f,s*.34f),new(-.25f,1.5f,s*.34f),.12f,tinta);
            c.Haste(m,new(.45f,.3f,s*.34f),new(-.25f,1.5f,s*.34f),.12f,tinta);
        }
        c.Cilindro(m,new(-.25f,1.5f,0),.19f,.9f,Latao).RotateX(Mathf.Pi/2);
        movel.Position=new(-.25f,1.5f,0);
        for(int i=0;i<8;i++)
        {
            float a=i*Mathf.Tau/8;
            var fora=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);
            c.Haste(movel,default,fora*.8f,.07f,tinta);
            c.Haste(movel,fora*.8f,new Vector3(Mathf.Cos(a+Mathf.Tau/8),Mathf.Sin(a+Mathf.Tau/8),0)*.8f,.07f,tinta);
            var balde=c.Caixa(movel,fora*.88f,new(.26f,.22f,.4f),i%2==0 ? Latao : "e8a53c");
            balde.RotateZ(a);
        }
        c.Caixa(m,new(.95f,1.02f,-.05f),new(.7f,.09f,.56f),Pinho).RotateZ(-.42f);
    }

    void Forno(Node3D m,Node3D movel,string tinta)
    {
        var c=carpintaria;
        c.Caixa(m,new(0,.85f,.12f),new(1.9f,1.2f,1.25f),"8b8a88");
        for(int j=0;j<4;j++)
        for(int i=0;i<4;i++)
            c.Caixa(m,new(-.72f+i*.48f+(j%2)*.08f,.42f+j*.29f,-.5f),new(.44f,.25f,.08f),(i+j)%3==0 ? "a29a92" : "787a7d");
        c.Elipsoide(m,new(0,1.45f,.12f),new(1.75f,1.05f,1.2f),tinta);
        c.Cilindro(m,new(.5f,2.2f,.25f),.42f,1.35f,"787a7d");
        c.Cilindro(m,new(.5f,2.88f,.25f),.54f,.14f,Latao);
        c.Caixa(m,new(0,.74f,-.55f),new(.86f,.74f,.08f),Ferro);
        // A boca acende apenas enquanto há fusão.
        movel.Position=new(0,.7f,-.61f);
        c.Caixa(movel,default,new(.68f,.55f,.05f),"lff7a22");
        c.Elipsoide(movel,new(-.12f,-.08f,-.03f),new(.26f,.4f,.05f),"lffd45a");
        c.Elipsoide(movel,new(.15f,-.11f,-.03f),new(.21f,.3f,.05f),"lffd45a");
        lingotes=Grupo(m,"Lingotes",new(-.82f,.3f,-.62f));
        chapas=Grupo(m,"Chapas",new(-.82f,.3f,-.62f));
        for(int i=0;i<5;i++)
            c.Caixa(lingotes,new(i<3 ? -.17f+i*.17f : -.09f+(i-3)*.17f,i<3 ? .06f : .17f,0),new(.14f,.1f,.32f),i%2==0 ? "c3ccd1" : "a5b2ba");
        for(int i=0;i<4;i++)
            c.Caixa(chapas,new(-.18f+i*.12f,.24f,0),new(.035f,.46f,.38f),"9fe3e6").RotateZ(-.16f);
    }

    void Montadora(Node3D m,Node3D movel,string tinta)
    {
        var c=carpintaria;
        c.Caixa(m,new(0,.6f,.05f),new(1.9f,.6f,1),tinta);
        c.Caixa(m,new(0,.94f,.05f),new(2.05f,.1f,1.12f),"d5dcd6");
        foreach(int s in new[]{-1,1}) c.Caixa(m,new(s*.62f,1.5f,.38f),new(.14f,1.05f,.14f),Ferro);
        c.Caixa(m,new(0,1.98f,.2f),new(1.5f,.18f,.5f),Latao);
        movel.Position=new(0,1.5f,.05f);
        c.Cilindro(movel,new(0,.16f,0),.14f,.62f,Ferro);
        c.Caixa(movel,new(0,-.17f,0),new(.5f,.13f,.42f),"e8a53c");
        for(int k=-1;k<=1;k+=2)
        {
            var peca=Grupo(m,"Peca",new(.68f*k,1.04f,-.12f));
            c.Cilindro(peca,default,.32f,.08f,Latao);
            for(int i=0;i<6;i++)
            {
                float a=i*Mathf.Tau/6;
                c.Caixa(peca,new(.17f*Mathf.Cos(a),0,.17f*Mathf.Sin(a)),new(.09f,.08f,.08f),Latao).RotateY(-a);
            }
            c.Cilindro(peca,new(0,.05f,0),.14f,.05f,"9fe3e6");
        }
    }
}
