using Godot;
using System.Collections.Generic;
using static Gearberry.Oficina;

namespace Gearberry;

public partial class Passeio
{
    public sealed record Fonte(int Id, Insumo Tipo, Vector2 Centro, Node3D Modelo, Node3D Resto);
    readonly List<Fonte> fontes = new();
    readonly Oficina carpintaria = new(simples:true);
    static readonly Vector2 LocalBancada = new(-4.5f,10.15f);
    Node3D mesa = null!, projeto = null!;
    Label3D madeira = null!, rocha = null!, placaMesa = null!;
    public Fonte? AlvoColeta { get; private set; }
    public bool NaBancada { get; private set; }

    void Registrar(int id, Node3D modelo, Insumo tipo)
    {
        var p = modelo.Position;
        if (!Integrado || p.X < -95 || p.X > 22 || p.Z < -29 || p.Z > 18) return;
        var resto = Grupo(this,"Reposicao",p);
        resto.Hide();
        if (tipo==Insumo.Madeira)
        {
            carpintaria.Cilindro(resto,new(0,.19f,0),.56f,.38f,Madeira);
            carpintaria.Cilindro(resto,new(0,.386f,0),.49f,.016f,Pinho);
            carpintaria.Cilindro(resto,new(0,.4f,0),.27f,.012f,"d5a361");
        }
        else for (int i=-1;i<=1;i++)
            carpintaria.Elipsoide(resto,new(.26f*i,.12f,.13f*i*i),new(.39f,.29f,.36f),"84878c");
        fontes.Add(new(id,tipo,new(p.X,p.Z),modelo,resto));
    }

    void MontarClareira()
    {
        var c=carpintaria;
        var p=new Vector3(LocalBancada.X,0,LocalBancada.Y);
        var baseMesa=Grupo(this,"Carpintaria",p);
        mesa=Grupo(baseMesa,"Bancada");
        projeto=Grupo(baseMesa,"Fundacao");
        foreach (float x in new[]{-.84f,.84f})
        foreach (float z in new[]{-.32f,.32f})
        {
            c.Caixa(projeto,new(x,.25f,z),new(.1f,.5f,.1f),Pinho);
            c.Caixa(projeto,new(x,.48f,z),new(.15f,.09f,.15f),"ffbd41");
            c.Caixa(mesa,new(x,.53f,z),new(.14f,1.06f,.14f),Madeira);
            c.Caixa(mesa,new(x,.12f,z),new(.19f,.24f,.19f),"215b54");
        }
        for(int i=-1;i<=1;i++)
        {
            c.Caixa(mesa,new(0,1.03f,i*.33f),new(2.15f,.13f,.315f),Pinho);
            c.Caixa(projeto,new(0,.11f,i*.24f),new(1.88f,.09f,.21f),"dfa868");
        }
        c.Caixa(projeto,new(0,.18f,0),new(.85f,.04f,.58f),"398a95");
        c.Caixa(mesa,new(0,.83f,.36f),new(1.69f,.23f,.11f),"21695c");
        c.Caixa(mesa,new(0,.38f,0),new(1.76f,.1f,.72f),Madeira);
        for(int i=0;i<4;i++)
            c.Caixa(mesa,new(-.25f,.48f+i*.1f,0),new(1.04f,.09f,.48f),i%2==0 ? Pinho : "e3ab64");
        c.Caixa(mesa,new(0,1.37f,-.42f),new(2.06f,.55f,.12f),"286e64");
        for(int i=0;i<5;i++)
        {
            c.Cilindro(mesa,new(-.76f+i*.18f,1.3f,-.28f),.057f,.33f,"dad7b8");
            c.Cilindro(mesa,new(-.76f+i*.18f,1.54f,-.28f),.095f,.17f,"de8737");
        }
        c.Caixa(mesa,new(.58f,1.16f,.06f),new(.42f,.14f,.39f),Ferro);
        c.Caixa(mesa,new(.58f,1.3f,.06f),new(.6f,.15f,.32f),Latao);
        c.Caixa(mesa,new(-.22f,1.115f,.11f),new(.81f,.03f,.42f),"f9dda0");
        var arvore=Modelo("tree_oak",-7.2f,10.15f,4.6f);
        var pedra=Modelo("rock_large",-1.8f,10.15f,2.2f);
        foreach (MeshInstance3D m in arvore.FindChildren("*","MeshInstance3D",true,false))
        {
            m.SetSurfaceOverrideMaterial(0,f.Cor("589744"));
            m.SetSurfaceOverrideMaterial(1,f.Cor("81452d"));
        }
        foreach (MeshInstance3D m in pedra.FindChildren("*","MeshInstance3D",true,false))
        {
            m.SetSurfaceOverrideMaterial(0,f.Cor("847669"));
            m.SetSurfaceOverrideMaterial(1,f.Cor("a9a396"));
        }
        Registrar(0,arvore,Insumo.Madeira);
        Registrar(1,pedra,Insumo.Pedra);
        circulos.Add((new(-7.2f,10.15f),.68f));
        circulos.Add((new(-1.8f,10.15f),.84f));
        madeira=HortaSolar.Placa(baseMesa,new(-2.7f,1.32f,.65f));
        rocha=HortaSolar.Placa(baseMesa,new(2.7f,1.32f,.65f));
        placaMesa=HortaSolar.Placa(baseMesa,new(0,1.93f,0));
        foreach (var placa in new[]{madeira,rocha,placaMesa})
        {
            placa.PixelSize=.0025f;
            placa.VisibilityRangeBegin=2.4f;
            placa.VisibilityRangeEnd=8;
        }
    }

    public void AtualizarColeta(Fazenda fazenda,bool grade)
    {
        var bolsa=fazenda.Bolsa;
        mesa.Visible=bolsa.Construida;
        projeto.Visible=!bolsa.Construida;
        placaMesa.Text=bolsa.Construida ? "BANCADA" : "CONSTRUIR BANCADA";
        madeira.Text=bolsa.Restante(0,fazenda.Tempo)>0 ? "REBROTANDO" : "MADEIRA";
        rocha.Text=bolsa.Restante(1,fazenda.Tempo)>0 ? "REPOSIÇÃO" : "PEDRA";
        AlvoColeta=null;
        NaBancada=false;
        bool livre=!grade && !Dentro && !NoPoco && !NaEstufa && !NoCeleiro && !NaTorre && !NoDistribuidor && Modulo<0;
        float alcance=2.26f;
        if (livre && pos.DistanceTo(LocalBancada)<alcance)
        {
            NaBancada=true;
            alcance=pos.DistanceTo(LocalBancada);
        }
        AtualizarExtratores(fazenda,livre,ref alcance);
        foreach (var ponto in fontes)
        {
            bool esgotado=bolsa.Restante(ponto.Id,fazenda.Tempo)>0;
            ponto.Resto.Visible=esgotado;
            ponto.Modelo.Visible=!esgotado;
            if (!livre) continue;
            float d=pos.DistanceTo(ponto.Centro);
            if (d>=alcance) continue;
            NaBancada=false;
            ExtratorProximo=null;
            AlvoColeta=ponto;
            alcance=d;
        }
    }
}
