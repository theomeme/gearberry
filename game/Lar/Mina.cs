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
    public bool VistaMina => (MaquinaProxima>0 || new Rect2(-15.4f,7.9f,7.6f,9).HasPoint(pos)) && !NaBancada && AlvoColeta==null;

    static bool NoPatio(float x,float z) => Patio.HasPoint(new(x,z));

    (Vector2,float,float) VisitaMina() =>
        (Livre(MiranteMina) ? MiranteMina : new(-11.6f,12.2f),Mathf.Pi,-.045f);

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
        donaMina=mina;
        foreach (var m in mina.Maquinas)
        {
            if (!instaladas.TryGetValue(m.Id,out var posto))
                instaladas[m.Id]=posto=MontarPosto(this,m.Tipo,m.Local.X,m.Local.Z,m.Local.Giro);
            posto.Placa.Text=$"{m.Tipo} {m.Id}"+(m.Cheia ? " · Saída cheia" : m.Falta() is {} falta ? $" · Falta {DemoSolar.Nome(falta)}" : "");
            Animar(posto,fazenda,m.Progresso,m.Produzindo,m.Vidro);
        }
        correiasMina.Atualizar(fazenda);
    }

    // Modelos com as cores da obra pronta, para as figuras da barra de construção.
    public void ExporMaquina(Node3D pai,Extrator tipo)
    {
        var posto=MontarPosto(pai,tipo,0,0,0);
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
    public Node3D PreviaMina(Node3D pai,Extrator tipo,Material material)
    {
        var posto=MontarPosto(pai,tipo,0,0,0);
        posto.Base.Position=default;
        posto.Placa.Hide();
        posto.Barra.Hide();
        posto.Motor.Hide();
        foreach (MeshInstance3D m in posto.Base.FindChildren("*","MeshInstance3D",true,false))
        {
            m.MaterialOverride=material;
            m.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        }
        void Rotulo(Vector3 p,string texto,string cor)
        {
            var placa=HortaSolar.Placa(posto.Base,p);
            placa.Text=texto;
            placa.PixelSize=.0026f;
            placa.Modulate=new Color(cor);
            placa.NoDepthTest=true;
        }
        Rotulo(new(-1,1.35f,-1),"SAÍDA","ffd36b");
        if (tipo is Extrator.Forno or Extrator.Montadora) Rotulo(new(1,1.35f,-1),"ENTRADA","7df0cc");
        if (tipo==Extrator.Montadora) Rotulo(new(2,1.1f,0),"ENTRADA","7df0cc");
        return posto.Base;
    }

    // Uma esteira baixa não atravessa construções, árvores, água nem estufas.
    public bool Passa(Junta j)
    {
        if (RedeAtiva is not {} f || !j.Valida()) return false;
        var p=new Vector2(j.X,j.Z);
        if (PlantaBaixa.Ocupa(p.X-PlantaBaixa.X,p.Y-PlantaBaixa.Z) || QuintalSolar.NaGrade(j.X,j.Z) || Campo.Lago(j.X,j.Z)<1.12f) return false;
        if (Mathf.Abs(j.X-Estufa.X)<2.3f && Mathf.Abs(j.Z-Estufa.Z)<2.4f) return false;
        for (int i=0;i<f.Linha.Modulos.Count;i++)
        {
            var t=f.Linha.Local(i);
            if (Mathf.Abs(j.X-t.X)<2.45f && Mathf.Abs(j.Z-t.Z)<2.45f) return false;
        }
        if (Reservado(p) || f.Industria.Maquinas.Exists(m=>m.Ocupa(j.X,j.Z))) return false;
        return LivreFixo(p) && LivreFixo(p+new Vector2(.15f,0)) && LivreFixo(p-new Vector2(.15f,0)) &&
            LivreFixo(p+new Vector2(0,.15f)) && LivreFixo(p-new Vector2(0,.15f));
    }

    public string? ObstaculoMina(Extrator tipo,Terreno t)
    {
        var m=new MaquinaMina { Tipo=tipo,Local=t };
        var meia=new Vector2(m.MeiaLargura,m.MeiaFundura);
        var centro=new Vector2(t.X,t.Z);
        var area=new Rect2(centro-meia,meia*2);
        if (area.Grow(.35f).HasPoint(pos)) return "Afaste a prévia do personagem.";
        if (Ocupado(area)) return "Espaço ocupado por uma estrutura.";
        foreach (var (p,r) in circulos) if (area.Grow(r).HasPoint(p)) return "Há uma árvore, rocha ou equipamento.";
        if (area.Intersects(new Rect2(-7,-12,18.5f,12)) || area.Intersects(new Rect2(10.5f,-12.5f,10,12.5f)) ||
            area.Intersects(new Rect2(-10.6f,-27,21.2f,15)) || area.Intersects(new Rect2(-20.5f,4.4f,36.5f,2)))
            return "Área reservada para passagem ou produção.";
        // Pontos de chegada dos atalhos.
        foreach (var p in new Vector2[]{new(-19.8f,7.1f),new(0,11.6f),new(-15.9f,7.13f),new(4,13.8f),new(-4.5f,12.4f),MiranteMina})
            if (area.Grow(.5f).HasPoint(p)) return "Deixe livre o ponto de chegada dos atalhos.";
        float baixo=float.PositiveInfinity, alto=float.NegativeInfinity;
        for (int x=-1;x<=1;x++)
        for (int z=-1;z<=1;z++)
        {
            float a=t.X+meia.X*x, b=t.Z+meia.Y*z, h=Campo.Altura(a,b);
            if (Campo.Lago(a,b)<1.15f) return "Escolha um terreno seco.";
            baixo=Mathf.Min(baixo,h);
            alto=Mathf.Max(alto,h);
        }
        if (alto-baixo>.75f) return "Terreno inclinado demais.";
        if (!Passa(m.PortaSaida)) return "Deixe livre a frente da saída.";
        foreach (var porta in m.Entradas) if (!Passa(porta)) return "Deixe livre a frente da entrada.";
        return null;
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
        var lingotes=Grupo(m,"Lingotes",new(-.82f,.3f,-.62f));
        var chapas=Grupo(m,"Chapas",new(-.82f,.3f,-.62f));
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
