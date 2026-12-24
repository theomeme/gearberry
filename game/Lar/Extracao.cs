using Godot;
using static Gearberry.Oficina;

namespace Gearberry;

public partial class Passeio
{
    sealed record Posto(Extrator Tipo, Vector2 Centro, Node3D Base, Node3D Equipamento, Node3D Movimento,
        Node3D Motor, Label3D Placa, MeshInstance3D Barra);
    // Serraria e pedreira. As máquinas da mina ficam em Mina.cs.
    readonly System.Collections.Generic.List<Posto> postos = new();
    public bool VistaExtracao => pos.DistanceTo(new(-4.5f,12.7f)) < 1.35f && !NaBancada && AlvoColeta==null;
    public Extrator? ExtratorProximo { get; private set; }

    void MontarExtratores()
    {
        foreach (var (tipo,x) in new[]{(Extrator.Serraria,-2.95f),(Extrator.Pedreira,-6.05f)})
        {
            Bloco(x,16.1f,2.5f,1.65f);
            postos.Add(MontarPosto(this,tipo,x,16.1f,0));
        }
        MontarMina();
    }

    // A frente do posto aponta para −Z antes do giro. No galpão, a ponte entrega em bandejas e não há telhado.
    Posto MontarPosto(Node3D pai,Extrator tipo,float x,float z,int giro,bool dentro=false)
    {
        if (tipo==Extrator.Torre) return MontarTorre(pai,x,z,giro);
        if (tipo==Extrator.Silo) return MontarSilo(pai,x,z,giro);
        var c = carpintaria;
        (string tinta,System.Action<Node3D,Node3D,string> desenhar) = tipo switch
        {
            Extrator.Serraria => ("287768",Serraria),
            Extrator.Pedreira => ("b45832",Pedreira),
            Extrator.Perfuratriz => ("d08b2c",Broca),
            Extrator.Draga => ("3b7f94",Draga),
            Extrator.Forno => ("9a4a35",(m,movel,tinta) => Forno(m,movel,tinta,dentro)),
            Extrator.Padaria => ("c9764a",Padaria),
            _ => ("5a6f9c",(System.Action<Node3D,Node3D,string>)Montadora)
        };
        var basePosto = Grupo(pai,tipo.ToString(),new(x,Campo.Altura(x,z),z));
        basePosto.Rotation = new(0,giro*Mathf.Pi/2,0);
        var maquina = Grupo(basePosto,"Equipamento");
        var movel = Grupo(maquina,"Movimento");
        // Fundação profunda para acompanhar a encosta sem deixar vãos.
        c.Caixa(basePosto,new(0,-.33f,0),new(2.5f,1.14f,1.65f),"42505b");
        c.Caixa(basePosto,new(0,.26f,0),new(2.42f,.08f,1.58f),tinta);
        foreach (int lado in new[]{-1,1})
            c.Caixa(basePosto,new(lado*1.05f,.31f,-.65f),new(.28f,.09f,.28f),Latao);
        if (tipo is Extrator.Serraria or Extrator.Pedreira || tipo==Extrator.Montadora && !dentro)
        {
            foreach (int lado in new[]{-1,1})
                c.Caixa(maquina,new(lado*1.02f,1.2f,.48f),new(.16f,1.94f,.16f),Madeira);
            for(int i=-1;i<=1;i++)
                c.Caixa(maquina,new(0,2.14f+.06f*i,.35f+i*.35f),new(2.54f,.13f,.39f),tinta).RotateX(-.16f);
        }
        desenhar(maquina,movel,tinta);
        if (dentro) Bandejas(maquina);
        else if (tipo>=Extrator.Perfuratriz) Portas(maquina,tipo);
        var motor=Grupo(maquina,"Motor",new(1.12f,.5f,-.66f));
        c.Cilindro(motor,default,.3f,.22f,"e8a53c").RotateX(Mathf.Pi/2);
        c.Cilindro(motor,new(0,0,-.13f),.14f,.06f,"9fe3e6").RotateX(Mathf.Pi/2);
        var placa = HortaSolar.Placa(basePosto,new(0,tipo==Extrator.Perfuratriz ? 1.95f : 2.34f,tipo==Extrator.Perfuratriz ? -.9f : 0));
        placa.PixelSize=.0026f;
        placa.VisibilityRangeEnd=10;
        var barra=c.Caixa(maquina,new(0,.16f,-.84f),new(2,.09f,.04f),"65f6ae");
        return new(tipo,new(x,z),basePosto,maquina,movel,motor,placa,barra);
    }

    void Serraria(Node3D m,Node3D movel,string tinta)
    {
        var c=carpintaria;
        c.Caixa(m,new(0,.62f,0),new(1.84f,.61f,.88f),tinta);
        c.Caixa(m,new(0,.95f,0),new(2.26f,.12f,1.15f),Pinho);
        movel.Position = new(0,1.04f,-.22f);
        c.Cilindro(movel,default,.86f,.08f,"d8dfd9").RotateX(Mathf.Pi/2);
        for (int j=0;j<12;j++)
        {
            float a=j*Mathf.Tau/12;
            c.Caixa(movel,new(.43f*Mathf.Cos(a),.43f*Mathf.Sin(a),0),new(.12f,.125f,.06f),"a6b7bf").RotateZ(a+.34f);
        }
        c.Cilindro(movel,new(0,0,-.07f),.21f,.11f,Latao).RotateX(Mathf.Pi/2);
        for(int j=0;j<3;j++)
        {
            c.Cilindro(m,new(.82f,1.11f+j*.19f,0),.21f,.92f,Madeira).RotateX(Mathf.Pi/2);
            c.Cilindro(m,new(.82f,1.11f+j*.19f,-.47f),.16f,.02f,Pinho).RotateX(Mathf.Pi/2);
            c.Caixa(m,new(-.79f,1.06f+j*.11f,0),new(.49f,.094f,.95f),Pinho);
        }
    }

    void Pedreira(Node3D m,Node3D movel,string tinta)
    {
        var c=carpintaria;
        c.Caixa(m,new(0,1.84f,0),new(2.18f,.22f,.72f),Latao);
        c.Cilindro(movel,new(0,.49f,0),.21f,.87f,Ferro);
        c.Cilindro(movel,default,.52f,.56f,tinta);
        c.Cilindro(movel,new(0,-.32f,0),.29f,.29f,Ferro);
        for(int j=-2;j<=2;j++)
            c.Elipsoide(m,new(.39f*j,.43f,.08f*j),new(.69f,.55f,.83f),j%2==0?"80848c":"a8a59d");
    }

    void AtualizarExtratores(Fazenda fazenda)
    {
        var b=fazenda.Bolsa;
        foreach(var posto in postos)
        {
            var m=b.Maquina(posto.Tipo);
            posto.Equipamento.Visible=m.Instalada;
            posto.Placa.Text=posto.Tipo + (!m.Instalada ? " · Construir" : !m.Ligada ? " · Pausa" : "");
            Animar(posto,fazenda,m.Progresso,m.Ligada);
        }
        AtualizarMina(fazenda);
    }

    static void Animar(Posto posto,Fazenda fazenda,double progresso,bool produzindo,bool segunda=false)
    {
        if (posto.Tipo is Extrator.Torre or Extrator.Silo) return;
        posto.Motor.Visible=fazenda.Bolsa.Motores;
        float t=Mathf.Min(1,(float)(progresso+(produzindo ? fazenda.Fracao*fazenda.Bolsa.Ritmo : 0))/Inventario.Projeto(posto.Tipo).Segundos);
        posto.Barra.Scale=new(2*Mathf.Max(.001f,t),.09f,.04f);
        posto.Barra.Position=new(1-t,.16f,-.84f);
        switch(posto.Tipo)
        {
            case Extrator.Serraria: posto.Movimento.Rotation=new(0,0,t*Mathf.Tau*7); break;
            case Extrator.Pedreira: posto.Movimento.Position=new(0,1.23f+.15f*Mathf.Cos(t*Mathf.Tau*12),0); break;
            case Extrator.Perfuratriz: posto.Movimento.Rotation=new(0,-t*Mathf.Tau*10,0); break;
            case Extrator.Draga: posto.Movimento.Rotation=new(0,0,-t*Mathf.Tau*3); break;
            case Extrator.Montadora: posto.Movimento.Position=new(0,1.42f+.12f*Mathf.Cos(t*Mathf.Tau*8),.05f); break;
            case Extrator.Forno: case Extrator.Padaria:
                posto.Movimento.Visible=produzindo;
                posto.Movimento.Scale=new(1,1+.07f*Mathf.Sin(t*Mathf.Tau*18),1);
                posto.Equipamento.GetNode<Node3D>("Primeira").Visible=!segunda;
                posto.Equipamento.GetNode<Node3D>("Segunda").Visible=segunda;
                break;
        }
    }
}
