using Godot;
using System.Collections.Generic;
using static Gearberry.Oficina;
using static Godot.Mathf;

namespace Gearberry;

// A mesa baixa do quarto dos Mochis e a portinhola na fachada por onde a comida chega.
// Referencial da sala deles: x aponta para a fachada e z para a sala principal.
public sealed class MesaDosMochis
{
    const float Tampo=.42f, Roletes=.5f, Raio=.56f, Linha=3.45f, Fachada=4;
    static readonly Vector3 Centro=new(1.75f,Tampo,2.65f);
    // No mundo, para o foco e o painel.
    public static readonly Vector3 Lugar=NoMundo(Centro), Portinhola=new(3.2f,.95f,-.3f);
    static Vector3 NoMundo(Vector3 p) => Ambientes.Origem+new Vector3(8.6f-p.Z,p.Y,p.X);

    // Segundos de um item entre a portinhola e a mesa.
    const float Percurso=2.2f;
    readonly record struct Chegando(Insumo Tipo,double Inicio);
    readonly List<Chegando> caminho=new();
    readonly Dictionary<Insumo,int> vistos=new();
    readonly Node3D sala;
    Fazenda? conhecida;

    // Azul, Amarelo, Cinza e Preto, do lado da passagem até o lado da janela.
    static Vector3 Almofada(int i)
    {
        float a=DegToRad(-63+42*i);
        return new(Centro.X+.9f*Sin(a),.075f,Centro.Z-.9f*Cos(a));
    }

    static readonly Passada[] rampa=[new(2.72f,.9f,-1.87f),new(1.2f,.1f,-1.87f),new(2.1f,.003f,.55f)];
    static Trajeto Ida(int lugar,params Passada[] pontos)
    {
        var p=Almofada(lugar);
        return new(Centro,[..pontos,new(p.X,p.Y,p.Z)]) { Partida=(float)Mesa.Chegada,Depois=(float)Mesa.Refeicao };
    }
    // Na ordem dos Mochis da sala. O Branco continua com a ração dele.
    static readonly Trajeto?[] idas=
    [
        Ida(1,new(1.05f,.037f,.8f),new(1.2f,.02f,1.3f)),
        Ida(0,new(-3.33f,.58f,-2.39f),new(-2.4f,.01f,-1.85f,.28f),new(-.6f,.003f,-.7f),new(.2f,.003f,1.3f)),
        Ida(3,[new(3.08f,1.077f,-2.38f),..rampa,new(2.5f,.003f,1.35f)]),
        null,
        Ida(2,[new(3.14f,1.085f,-.46f),new(2.98f,1.085f,-1),new(2.93f,1.3f,-1.42f,.1f),..rampa])
    ];

    public MesaDosMochis(Oficina f,Node3D sala)
    {
        this.sala=sala;
        var g=Grupo(sala,"MesaDosMochis");
        // Mesa redonda com três pratos.
        f.Cilindro(g,new(Centro.X,.04f,Centro.Z),.62f,.08f,Nogueira);
        f.Cilindro(g,new(Centro.X,.2f,Centro.Z),.2f,.32f,Madeira);
        f.Cilindro(g,new(Centro.X,Tampo-.04f,Centro.Z),2*Raio,.08f,Pinho);
        f.Cilindro(g,new(Centro.X,Tampo+.003f,Centro.Z),2*Raio-.14f,.008f,"f3e6cb");
        foreach (var tipo in Mesa.Cardapio)
        {
            f.Cilindro(g,Prato(tipo)+Vector3.Up*.012f,.4f,.024f,"fff8ea");
            f.Anel(g,Prato(tipo)+Vector3.Up*.024f,.19f,.02f,"c9793f");
        }
        string[] cores=["7fa9d9","f3c04b","aab0ba","565a68"];
        for (int i=0;i<Mesa.Convidados;i++)
        {
            var p=Almofada(i);
            f.Elipsoide(g,p with { Y=.045f },new(.56f,.12f,.56f),cores[i]);
        }
        // Mesa de roletes que vem da parede.
        float inicio=Fachada-.12f, fim=Centro.X-.3f, meio=(inicio+fim)/2, extensao=inicio-fim;
        f.Caixa(g,new(meio,Roletes-.08f,Linha),new(extensao,.07f,.5f),"3f4753");
        foreach (int s in new[]{-1,1}) f.Caixa(g,new(meio,Roletes-.04f,Linha+s*.27f),new(extensao,.14f,.05f),"287768");
        for (float x=fim+.1f;x<inicio;x+=.2f) f.Haste(g,new(x,Roletes-.03f,Linha-.24f),new(x,Roletes-.03f,Linha+.24f),.07f,"a5b2ba");
        foreach (float x in new[]{fim+.15f,meio,inicio-.2f}) f.Caixa(g,new(x,.2f,Linha),new(.09f,.4f,.42f),"1f5a50");
        // Portinhola, com cortina de tiras por dentro e a caixa de entrega por fora.
        f.Caixa(g,new(Fachada-.1f,.79f,Linha),new(.06f,.62f,.74f),"287768");
        f.Caixa(g,new(Fachada-.12f,.76f,Linha),new(.06f,.5f,.6f),"24332f");
        for (int i=-2;i<=2;i++) f.Caixa(g,new(Fachada-.16f,.8f,Linha+i*.115f),new(.02f,.4f,.095f),i%2==0 ? "43c5a4" : "3aa79a");
        float fora=Fachada+.2f, boca=8.6f-(Mesa.Porta.X-PlantaBaixa.X);
        f.Caixa(g,new(fora,.46f,3.65f),new(.24f,.92f,1.1f),"b0713f");
        f.Caixa(g,new(fora+.02f,.95f,3.65f),new(.38f,.08f,1.24f),"c9402f");
        f.Caixa(g,new(fora+.13f,.62f,boca),new(.04f,.46f,.62f),"2c211c");
        foreach (int s in new[]{-1,1}) f.Caixa(g,new(fora+.18f,.7f,boca+s*.36f),new(.16f,.58f,.08f),"43c5a4");
        f.Caixa(g,new(fora+.18f,1,boca),new(.16f,.1f,.8f),"43c5a4");
        // Um pãozinho entalhado ao lado da boca.
        f.Elipsoide(g,new(fora+.12f,.6f,3.28f),new(.05f,.2f,.28f),"f3c884");
    }

    static Vector3 Prato(Insumo tipo)
    {
        float a=System.Array.IndexOf(Mesa.Cardapio,tipo)*Tau/3+.5f;
        return Centro+new Vector3(.27f*Cos(a),.007f,.27f*Sin(a));
    }

    // Quem está no lanche segue este caminho em vez do da água.
    public static Pose? Lanchar(int quem,Pose casa,Fazenda fazenda,float tempo)
    {
        if (!fazenda.Mesa.Servindo || idas[quem] is not {} ida) return null;
        float t=(float)(fazenda.Mesa.Tempo(fazenda)-Mesa.Chegada);
        var pose=ida.Em(t,casa,tempo);
        // Um pulinho de satisfação antes de voltar.
        float fim=(float)Mesa.Refeicao, u=(t-fim+1)/.9f;
        return u is > 0 and < 1 ? pose with { Lugar=pose.Lugar+Vector3.Up*.13f*Abs(Sin(u*Tau)) } : pose;
    }

    // Põe na vitrine o que está nos pratos e o que ainda vem pela mesa de roletes.
    public void Expor(Fazenda fazenda,List<(Insumo Tipo,Transform3D Lugar)> vitrine)
    {
        var mesa=fazenda.Mesa;
        double agora=fazenda.Tempo+fazenda.Fracao;
        if (conhecida!=fazenda)
        {
            conhecida=fazenda;
            caminho.Clear();
            foreach (var tipo in Mesa.Cardapio) vistos[tipo]=mesa.Quantidade(tipo);
        }
        caminho.RemoveAll(c=>agora>=c.Inicio+Percurso);
        foreach (var tipo in Mesa.Cardapio)
        {
            int tem=mesa.Quantidade(tipo), novos=Min(tem-vistos[tipo],3);
            vistos[tipo]=tem;
            for (int i=0;i<novos;i++) caminho.Add(new(tipo,agora+i*.4));
        }
        foreach (var tipo in Mesa.Cardapio)
        {
            int servidos=mesa.Quantidade(tipo)-caminho.FindAll(c=>c.Tipo==tipo).Count;
            // Um item no prato para cada três porções.
            for (int i=0;i<(servidos+2)/3;i++)
            {
                float a=i*Tau/4+.7f;
                Por(tipo,Prato(tipo)+new Vector3(.088f*Cos(a),.024f,.088f*Sin(a)),.36f,i*1.9f);
            }
        }
        foreach (var c in caminho)
        {
            float u=(float)((agora-c.Inicio)/Percurso);
            if (u<0) continue;
            var fim=Prato(c.Tipo)+Vector3.Up*.03f;
            var virada=new Vector3(Centro.X,Roletes+.01f,Linha);
            var p=u<.75f ? new Vector3(Lerp(Fachada-.14f,Centro.X,u/.75f),Roletes+.01f,Linha) :
                virada.Lerp(fim,SmoothStep(0,1,(u-.75f)*4))+Vector3.Up*.12f*Sin((u-.75f)*4*Pi);
            Por(c.Tipo,p,Lerp(.7f,.36f,Clamp((u-.75f)*4,0,1)),0);
        }

        void Por(Insumo tipo,Vector3 p,float escala,float giro) =>
            vitrine.Add((tipo,sala.GlobalTransform*new Transform3D(new Basis(Vector3.Up,giro)*Basis.FromScale(Vector3.One*escala),p)));
    }
}
