using Godot;
using static Gearberry.Oficina;

namespace Gearberry;

public partial class Passeio
{
    sealed record Posto(Extrator Tipo, Vector2 Centro, Node3D Equipamento, Node3D Movimento,
        Label3D Placa, MeshInstance3D Barra);
    readonly System.Collections.Generic.List<Posto> postos = new();
    public bool VistaExtracao => pos.DistanceTo(new(-4.5f,12.7f)) < 1.35f && !NaBancada && AlvoColeta==null;
    public Extrator? ExtratorProximo { get; private set; }

    void MontarExtratores()
    {
        var c = carpintaria;
        foreach (var tipo in new[]{Extrator.Serraria,Extrator.Pedreira})
        {
            bool serra = tipo == Extrator.Serraria;
            float x = serra ? -2.95f : -6.05f;
            const float z = 16.1f;
            Bloco(x,z,2.5f,1.65f);
            var basePosto = Grupo(this,tipo.ToString(),new(x,Campo.Altura(x,z),z));
            var maquina = Grupo(basePosto,"Equipamento");
            var movel = Grupo(maquina,"Movimento");
            string tinta = serra ? "287768" : "b45832";
            c.Caixa(basePosto,new(0,.12f,0),new(2.5f,.24f,1.65f),"42505b");
            c.Caixa(basePosto,new(0,.26f,0),new(2.42f,.08f,1.58f),tinta);
            foreach (int lado in new[]{-1,1})
            {
                c.Caixa(maquina,new(lado*1.02f,1.2f,.48f),new(.16f,1.94f,.16f),Madeira);
                c.Caixa(basePosto,new(lado*1.05f,.31f,-.65f),new(.28f,.09f,.28f),Latao);
            }
            for(int i=-1;i<=1;i++)
                c.Caixa(maquina,new(0,2.14f+.06f*i,.35f+i*.35f),new(2.54f,.13f,.39f),tinta).RotateX(-.16f);
            if (serra)
            {
                c.Caixa(maquina,new(0,.62f,0),new(1.84f,.61f,.88f),tinta);
                c.Caixa(maquina,new(0,.95f,0),new(2.26f,.12f,1.15f),Pinho);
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
                    c.Cilindro(maquina,new(.82f,1.11f+j*.19f,0),.21f,.92f,Madeira).RotateX(Mathf.Pi/2);
                    c.Cilindro(maquina,new(.82f,1.11f+j*.19f,-.47f),.16f,.02f,Pinho).RotateX(Mathf.Pi/2);
                    c.Caixa(maquina,new(-.79f,1.06f+j*.11f,0),new(.49f,.094f,.95f),Pinho);
                }
            }
            else
            {
                c.Caixa(maquina,new(0,1.84f,0),new(2.18f,.22f,.72f),Latao);
                c.Cilindro(movel,new(0,.49f,0),.21f,.87f,Ferro);
                c.Cilindro(movel,default,.52f,.56f,tinta);
                c.Cilindro(movel,new(0,-.32f,0),.29f,.29f,Ferro);
                for(int j=-2;j<=2;j++)
                    c.Elipsoide(maquina,new(.39f*j,.43f,.08f*j),new(.69f,.55f,.83f),j%2==0?"80848c":"a8a59d");
            }
            var placa = HortaSolar.Placa(basePosto,new(0,2.34f,0));
            placa.PixelSize=.0026f;
            placa.VisibilityRangeEnd=10;
            var barra=c.Caixa(maquina,new(0,.16f,-.84f),new(2,.09f,.04f),"65f6ae");
            postos.Add(new(tipo,new(x,z),maquina,movel,placa,barra));
        }
    }

    void AtualizarExtratores(Fazenda fazenda,bool livre,ref float alcance)
    {
        ExtratorProximo=null;
        foreach(var posto in postos)
        {
            var m=fazenda.Bolsa.Maquina(posto.Tipo);
            posto.Equipamento.Visible=m.Instalada;
            posto.Placa.Text=posto.Tipo + (m.Instalada ? m.Ligada ? "" : " · Pausa" : " · Construir");
            float t=(float)(m.Progresso+(m.Ligada ? fazenda.Fracao : 0))/Producao.Ciclo;
            posto.Barra.Scale=new(2*Mathf.Max(.001f,t),.09f,.04f);
            posto.Barra.Position=new(1-t,.16f,-.84f);
            if(posto.Tipo==Extrator.Serraria) posto.Movimento.Rotation=new(0,0,t*Mathf.Tau*7);
            else posto.Movimento.Position=new(0,1.23f+.15f*Mathf.Cos(t*Mathf.Tau*12),0);
            float d=pos.DistanceTo(posto.Centro);
            if(!livre || d>=alcance) continue;
            alcance=d;
            NaBancada=false;
            ExtratorProximo=posto.Tipo;
        }
    }
}
