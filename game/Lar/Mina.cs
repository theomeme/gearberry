using Godot;
using System.Collections.Generic;
using static Gearberry.Oficina;

namespace Gearberry;

public partial class Passeio
{
    // Encosta a oeste da pedreira. O declive já impedia estufas aqui nas versões anteriores.
    static readonly Rect2 Patio = new(-16.3f,11.4f,9.5f,6.4f);
    static readonly Vector2 MiranteMina = new(-11.6f,8.7f), Deposito = new(-6.05f,10.3f);
    readonly Dictionary<int,Posto> instaladas = new();
    EsteirasMina correiasMina = null!;
    Industria? donaMina;
    Node3D deposito = null!;
    Label3D placaJazida = null!;
    public int MaquinaProxima { get; private set; }

    static bool NoPatio(float x,float z) => Patio.HasPoint(new(x,z));

    void MontarMina()
    {
        var c=carpintaria;
        correiasMina=new(this,c);
        // Sorteio próprio, para não mudar a posição das árvores.
        var acaso=new System.Random(27);
        var veios=new[]{new List<Transform3D>(),new List<Transform3D>(),new List<Transform3D>()};
        for (int i=0;i<90;i++)
        {
            float x=Patio.Position.X+Patio.Size.X*acaso.NextSingle(), z=Patio.Position.Y+Patio.Size.Y*acaso.NextSingle();
            float t=.12f+.3f*acaso.NextSingle();
            int k=x<-11.8f && i%3!=0 ? 2 : i%2;
            veios[k].Add(new(new Basis(Vector3.Up,6*acaso.NextSingle())*Basis.FromScale(k==2 ? new(t*2.6f,.05f,t*2) : new(t,t*.45f,t*.8f)),
                new(x,Campo.Altura(x,z)+.01f,z)));
        }
        Lote(veios[0],"5d5a60");
        Lote(veios[1],"d3713a");
        Lote(veios[2],"f0d393");
        foreach (var (x,z) in new[]{(-17.1f,11.3f),(-6.4f,11.9f),(-17.1f,17.4f)})
        {
            var p=new Vector3(x,Campo.Altura(x,z),z);
            c.Caixa(this,p+Vector3.Up*.3f,new(.12f,.7f,.12f),Madeira);
            c.Caixa(this,p+Vector3.Up*.68f,new(.2f,.12f,.2f),"ffbd41");
        }
        placaJazida=HortaSolar.Placa(this,new(-11.6f,3.1f,17.2f));
        placaJazida.PixelSize=.004f;

        MontarAnexo();
        // Funil entre a árvore e a bancada, onde a linha termina.
        Bloco(Deposito.X,Deposito.Y,.6f,.6f);
        deposito=Grupo(this,"Deposito",new(Deposito.X,0,Deposito.Y));
        c.Caixa(deposito,new(0,.32f,0),new(.8f,.64f,.66f),"287768");
        c.Caixa(deposito,new(0,.68f,0),new(.9f,.1f,.76f),"ffb732");
        c.Caixa(deposito,new(0,.74f,0),new(.68f,.03f,.54f),"173b34");
        foreach (int s in new[]{-1,1}) c.Haste(deposito,new(s*.36f,.64f,.62f),new(s*.36f,.78f,.3f),.07f,"ffb732");
        c.Caixa(deposito,new(.02f,.98f,-.2f),new(.42f,.36f,.3f),Pinho);
        var placa=HortaSolar.Placa(deposito,new(0,1.45f,0));
        placa.Text="ENTRADA DO INVENTÁRIO";
        placa.PixelSize=.0022f;
        placa.VisibilityRangeBegin=2.6f;
        placa.VisibilityRangeEnd=9;
    }

    // Portas na altura das esteiras. Verde recebe e amarelo entrega.
    void Portas(Node3D m,Extrator tipo)
    {
        var c=carpintaria;
        void Porta(Vector3 p,string cor,bool lateral=false)
        {
            var g=Grupo(m,"Porta",p,lateral ? -90 : 0);
            c.Caixa(g,new(0,-.17f,0),new(.66f,.12f,.34f),"24433f");
            foreach (int s in new[]{-1,1}) c.Caixa(g,new(s*.36f,.08f,0),new(.08f,.58f,.38f),cor);
            c.Caixa(g,new(0,.4f,0),new(.8f,.1f,.4f),cor);
        }
        Porta(new(-1,.62f,-.68f),"ffb732");
        if (tipo is Extrator.Forno or Extrator.Montadora) Porta(new(1,.62f,-.68f),"43c5a4");
        if (tipo==Extrator.Montadora) Porta(new(1.2f,.62f,0),"43c5a4",true);
    }

    // Entrada à esquerda e saída à direita, na mesma ordem das portas.
    void Bandejas(Node3D m)
    {
        var c=carpintaria;
        foreach (int s in new[]{-1,1})
        {
            c.Caixa(m,new(s*.62f,.2f,-1),new(.44f,.4f,.3f),"24433f");
            c.Caixa(m,new(s*.62f,.42f,-1.02f),new(.68f,.09f,.54f),s<0 ? "ffb732" : "43c5a4");
        }
    }

    void AtualizarMina(Fazenda fazenda)
    {
        var mina=fazenda.Industria;
        deposito.Visible=fazenda.Bolsa.Construida;
        placaJazida.Visible=mina.Maquinas.Count==0;
        placaJazida.Text="JAZIDA   ·   N   Construir";
        foreach (var (id,posto) in instaladas)
        {
            if (donaMina==mina && mina.PorId(id)!=null) continue;
            posto.Base.QueueFree();
            instaladas.Remove(id);
        }
        vitrine.Clear();
        AtualizarGalpoes(fazenda);
        AtualizarCampos(fazenda);
        AtualizarMoinho(fazenda,(float)GetProcessDeltaTime());
        ExporMesa?.Invoke(fazenda,vitrine);
        barraca?.Expor(fazenda,vitrine);
        AtualizarEnfeites(fazenda);
        AtualizarLoja(fazenda);
        donaMina=mina;
        foreach (var m in mina.Maquinas)
        {
            if (!instaladas.TryGetValue(m.Id,out var posto))
                instaladas[m.Id]=posto=MontarPosto(this,m.Tipo,m.Local.X,m.Local.Z,m.Local.Giro,m.Galpao>0);
            posto.Placa.Text=$"{DemoSolar.Nome(m.Tipo)} {m.Id}"+(m.Armazena ? $" · {m.Saida}/{m.LimiteSaida}" : m.Cheia ? " · Saída cheia" : m.Falta() is {} falta ? $" · Falta {DemoSolar.Nome(falta)}" : "");
            Animar(posto,fazenda,m.Progresso,m.Produzindo,m.Segunda);
            if (m.Tipo==Extrator.Torre) AnimarTorre(posto,fazenda,m);
            else if (m.Tipo==Extrator.Silo) AnimarSilo(posto,m);
        }
        luzDaTorre.EmissionEnergyMultiplier=.12f+2.1f*(float)mina.Luz;
        correiasMina.Atualizar(fazenda,vitrine);
    }

    // Modelos com as cores da obra pronta, para as figuras da barra de construção.
    public void ExporMaquina(Node3D pai,Extrator tipo)
    {
        var posto=MontarPosto(pai,tipo,0,0,0,tipo==Extrator.Padaria);
        posto.Base.Position=default;
        posto.Placa.Hide();
        posto.Barra.Hide();
    }

    public void ExporEstufa(Node3D pai)
    {
        var copia=(Node3D)GetNode<Node3D>("Estufa").Duplicate();
        pai.AddChild(copia);
        copia.Transform=Transform3D.Identity;
    }

    // O mesmo modelo construído, com um único material translúcido.
    public Node3D PreviaMina(Node3D pai,Extrator tipo,Material material,bool dentro)
    {
        var posto=MontarPosto(pai,tipo,0,0,0,dentro);
        posto.Base.Position=default;
        posto.Placa.Hide();
        posto.Barra.Hide();
        posto.Motor.Hide();
        foreach (MeshInstance3D m in posto.Base.FindChildren("*","MeshInstance3D",true,false))
        {
            m.MaterialOverride=material;
            m.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        }
        return posto.Base;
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

    void Forno(Node3D m,Node3D movel,string tinta,bool dentro)
    {
        var c=carpintaria;
        c.Caixa(m,new(0,.85f,.12f),new(1.9f,1.2f,1.25f),"8b8a88");
        for(int j=0;j<4;j++)
        for(int i=0;i<4;i++)
            c.Caixa(m,new(-.72f+i*.48f+(j%2)*.08f,.42f+j*.29f,-.5f),new(.44f,.25f,.08f),(i+j)%3==0 ? "a29a92" : "787a7d");
        c.Elipsoide(m,new(0,1.45f,.12f),new(1.75f,1.05f,1.2f),tinta);
        // No galpão, a chaminé é curta para o caixote da ponte passar por cima.
        float topo=dentro ? 2.2f : 2.88f;
        c.Haste(m,new(.5f,1.52f,.25f),new(.5f,topo,.25f),.42f,"787a7d");
        c.Cilindro(m,new(.5f,topo,.25f),.54f,.14f,Latao);
        c.Caixa(m,new(0,.74f,-.55f),new(.86f,.74f,.08f),Ferro);
        // A boca acende apenas enquanto há fusão.
        movel.Position=new(0,.7f,-.61f);
        c.Caixa(movel,default,new(.68f,.55f,.05f),"lff7a22");
        c.Elipsoide(movel,new(-.12f,-.08f,-.03f),new(.26f,.4f,.05f),"lffd45a");
        c.Elipsoide(movel,new(.15f,-.11f,-.03f),new(.21f,.3f,.05f),"lffd45a");
        var lingotes=Grupo(m,"Primeira",new(-.82f,.3f,-.62f));
        var chapas=Grupo(m,"Segunda",new(-.82f,.3f,-.62f));
        for(int i=0;i<5;i++)
            c.Caixa(lingotes,new(i<3 ? -.17f+i*.17f : -.09f+(i-3)*.17f,i<3 ? .06f : .17f,0),new(.14f,.1f,.32f),i%2==0 ? "c3ccd1" : "a5b2ba");
        for(int i=0;i<4;i++)
            c.Caixa(chapas,new(-.18f+i*.12f,.24f,0),new(.035f,.46f,.38f),"9fe3e6").RotateZ(-.16f);
    }

    // Forno de barro caiado com a mesa da fornada ao lado.
    void Padaria(Node3D m,Node3D movel,string tinta)
    {
        var c=carpintaria;
        c.Caixa(m,new(-.28f,.78f,.14f),new(1.72f,1.06f,1.16f),"f1e3c6");
        c.Elipsoide(m,new(-.28f,1.3f,.14f),new(1.68f,1.02f,1.14f),"dd9c58");
        c.Caixa(m,new(-.28f,1.27f,.14f),new(1.8f,.09f,1.24f),tinta);
        c.Haste(m,new(-.72f,1.5f,.34f),new(-.72f,2.16f,.34f),.32f,"a4623a");
        c.Cilindro(m,new(-.72f,2.18f,.34f),.44f,.1f,"6d4030");
        c.Caixa(m,new(-.28f,.8f,-.45f),new(.82f,.52f,.06f),"3a2925");
        c.Elipsoide(m,new(-.28f,1.05f,-.45f),new(.82f,.5f,.07f),"3a2925");
        c.Caixa(m,new(-.28f,.51f,-.52f),new(1,.09f,.28f),"a4623a");
        // As brasas só acendem durante a fornada.
        movel.Position=new(-.28f,.8f,-.49f);
        c.Caixa(movel,new(0,-.1f,0),new(.64f,.26f,.05f),"lff7a22");
        foreach (int s in new[]{-1,1}) c.Elipsoide(movel,new(s*.15f,.04f,-.01f),new(.24f,.34f,.05f),"lffd45a");
        c.Caixa(m,new(.9f,.8f,.1f),new(.62f,.08f,1.3f),"c58a52");
        foreach (int s in new[]{-1,1}) c.Caixa(m,new(.9f,.5f,.1f+s*.54f),new(.5f,.56f,.09f),Madeira);
        c.Haste(m,new(1.14f,.9f,-.42f),new(1.14f,.9f,.12f),.1f,"e8c08a");
        var paes=Grupo(m,"Primeira",new(.84f,.84f,.1f));
        var tortas=Grupo(m,"Segunda",new(.84f,.84f,.1f));
        for (int i=-1;i<=1;i++)
        {
            c.Elipsoide(paes,new(0,.08f,i*.38f),new(.4f,.22f,.27f),"cd8540");
            c.Elipsoide(paes,new(0,.16f,i*.38f),new(.26f,.08f,.1f),"f3c884");
            c.Cilindro(tortas,new(0,.05f,i*.38f),.36f,.1f,"dca45c");
            c.Cilindro(tortas,new(0,.11f,i*.38f),.29f,.03f,"cf3650");
        }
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
