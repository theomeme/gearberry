using Godot;
using static Godot.Mathf;
using static Gearberry.Oficina;

namespace Gearberry;

// A loja de enfeites no pátio da feira: o carrinho, as miniaturas com preço e quem atende.
// Compra e devolução são regras de Energia.cs, e o painel fica em PainelLoja.cs.
public partial class Passeio
{
    // No referencial do carrinho, a frente aponta para +Z, e o chão do pátio fica em zero.
    static readonly Transform3D Carrinho = new(new Basis(Vector3.Up,-Pi/2),new(2.2f,Praca.Piso,23.35f));
    // Para o foco e para o som. Fora do meio, a ficha do foco cobre menos miniaturas.
    public static readonly Vector3 BalcaoDaLoja = Carrinho*new Vector3(.3f,.95f,.45f);
    static readonly Vector3 AmostraDeLampiao = Carrinho*new Vector3(2.25f,0,-.2f), AmostraDeVaso = Carrinho*new Vector3(1.75f,0,.05f);
    static readonly Vector3 Atendimento = Carrinho*new Vector3(-1.95f,0,.1f);
    const float DegrauBaixo=.62f, DegrauAlto=1.14f;

    Pet? lojista;
    float giroDoLojista=-90;
    double festejo=double.NegativeInfinity;
    bool vendeu;

    // Quem atende comemora a compra com dois pulinhos.
    public void Comemorar() => vendeu=true;

    void MontarLoja()
    {
        var raiz=Grupo(this,"Loja");
        raiz.Transform=Carrinho;
        var g=new Node3D();
        DesenharCarrinho(g);
        raiz.AddChild(new MeshInstance3D { Name="Carrinho",Mesh=molde.Fundir(g) });
        Barraca.Escrever(raiz,new(0,2.52f,.9f),96,.0038f,"fff1d6","ENFEITES");
        // Miniaturas dos próprios enfeites. Os baixos ficam na frente, e os altos, no degrau de trás.
        float[] escalas=[.44f,.245f,.38f,.3f,.205f,.21f,.205f,.255f];
        foreach (var tipo in Decoracao.Catalogo)
        {
            var (lugar,etiqueta)=NaVitrine(tipo);
            var mini=ExporEnfeite(raiz,tipo);
            mini.Position=lugar;
            mini.Scale=Vector3.One*escalas[(int)tipo];
            foreach (var parte in mini.GetChildren()) if (parte is GeometryInstance3D p)
            {
                p.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
                p.VisibilityRangeEnd=45;
            }
            int preco=Adorno.Preco(tipo);
            var valor=Barraca.Escrever(raiz,etiqueta+new Vector3(-.045f,0,.02f),48,.0027f,"3a2a1c",preco.ToString());
            var moeda=Barraca.Figura(raiz,etiqueta+new Vector3(preco<100 ? .075f : .1f,0,.02f),.105f,"creditos");
            valor.VisibilityRangeEnd=moeda.VisibilityRangeEnd=20;
        }
        // Um lampião e um vaso em tamanho real, na ponta do carrinho.
        foreach (var (tipo,lugar) in new[]{(Enfeite.Lampiao,AmostraDeLampiao),(Enfeite.Vaso,AmostraDeVaso)}) ExporEnfeite(this,tipo).Position=lugar;
        Atender(raiz);

        Bloco(2.2f,23.4f,1.36f,2.9f);
        Bloco(2.3f,25.35f,.66f,1.1f);
        circulos.Add((new(Atendimento.X,Atendimento.Z),.56f));
    }

    // Lugar da miniatura e da etiqueta de preço.
    static (Vector3 Miniatura,Vector3 Etiqueta) NaVitrine(Enfeite tipo)
    {
        int i=(int)tipo;
        float x=-.93f+.62f*(i%4);
        return i<4 ? (new(x,DegrauBaixo+.03f,.3f),new(x,DegrauBaixo-.1f,.675f)) : (new(x,DegrauAlto+.03f,-.34f),new(x,DegrauAlto-.1f,.015f));
    }

    void DesenharCarrinho(Node3D g)
    {
        var c=carpintaria;
        const string escuro="6d4a94", claro="8d68b6", tabua="d79a60", dourado="ffce77";
        c.Caixa(g,new(0,.42f,0),new(2.66f,.1f,1.24f),"a9723f");
        // Frente de tábuas e um degrau alto atrás.
        for (int i=-4;i<=4;i++)
        {
            c.Caixa(g,new(i*.296f,.44f,.62f),new(.285f,.34f,.06f),i%2==0 ? claro : escuro);
            c.Caixa(g,new(i*.296f,.88f,-.02f),new(.285f,.5f,.05f),i%2==0 ? escuro : claro);
        }
        foreach (int s in new[]{-1,1})
        {
            c.Caixa(g,new(s*1.32f,.44f,0),new(.06f,.34f,1.24f),escuro);
            c.Caixa(g,new(s*1.32f,.88f,-.32f),new(.06f,.52f,.62f),escuro);
            // Rodas na frente e pés atrás.
            var roda=Grupo(g,"Roda",new(s*1.37f,.31f,.76f));
            roda.RotationDegrees=new(90,0,0);
            c.Anel(roda,default,.27f,.08f,Madeira);
            c.Cilindro(roda,default,.16f,.16f,dourado);
            for (int i=0;i<6;i++) c.Haste(roda,default,new(.26f*Cos(i*Tau/6),0,.26f*Sin(i*Tau/6)),.045f,Pinho);
            c.Caixa(g,new(s*1.2f,.19f,-.5f),new(.1f,.42f,.1f),Madeira);
            // O toldo fica apoiado em quatro colunas.
            c.Caixa(g,new(s*1.27f,1.3f,.54f),new(.09f,1.72f,.09f),Madeira);
            c.Caixa(g,new(s*1.27f,1.42f,-.56f),new(.09f,1.96f,.09f),Madeira);
            c.Haste(g,new(s*1.27f,1.72f,.54f),new(s*1.27f,2.02f,.94f),.06f,Madeira);
        }
        c.Haste(g,new(-1.37f,.31f,.7f),new(1.37f,.31f,.7f),.07f,"5b6a72");
        // O pano do fundo destaca as miniaturas das árvores atrás da cerca.
        c.Caixa(g,new(0,1.76f,-.6f),new(2.46f,1.2f,.03f),"d9c9f2");
        c.Caixa(g,new(0,DegrauBaixo-.01f,.3f),new(2.7f,.05f,.7f),tabua);
        c.Caixa(g,new(0,DegrauAlto-.01f,-.33f),new(2.7f,.05f,.68f),tabua);
        foreach (var tipo in Decoracao.Catalogo) c.Caixa(g,NaVitrine(tipo).Etiqueta,new(.32f,.15f,.025f),"fff1d6");

        // Toldo listrado, com a barra em meias-luas, como o da barraca ao lado.
        for (int i=0;i<10;i++)
        {
            float x=-1.314f+.292f*i;
            string cor=i%2==0 ? "a98ae0" : "fff1d6";
            c.Caixa(g,new(x,2.26f,.13f),new(.292f,.045f,1.76f),cor).RotateX(.205f);
            c.Caixa(g,new(x,2.02f,.995f),new(.292f,.14f,.04f),cor);
            c.Elipsoide(g,new(x,1.95f,.995f),new(.28f,.2f,.04f),cor);
        }
        foreach (int s in new[]{-1,1}) c.Caixa(g,new(s*.72f,2.35f,.82f),new(.07f,.5f,.07f),Madeira);
        c.Caixa(g,new(0,2.52f,.86f),new(2.1f,.46f,.05f),dourado);
        c.Caixa(g,new(0,2.52f,.87f),new(2,.37f,.05f),"4a2f6b");
        foreach (int s in new[]{-1,1}) Moita(g,new(s*1.03f,2.7f,.88f),.11f,4,["ff8fb3","fff4ea"]);
    }

    // Mochi ameixa, de chapéu de palha. O broto sai pela copa do chapéu.
    void Atender(Node3D raiz)
    {
        var (cena,tintas)=Barraca.Pintavel(this,GD.Load<PackedScene>("res://Modelos/Mochis.glb"),"Lojista");
        foreach (var tinta in tintas) tinta.AlbedoColor=new("a56cc0");
        var g=new Node3D();
        carpintaria.Cilindro(g,new(0,.745f,0),.62f,.03f,"f0cf86");
        carpintaria.Elipsoide(g,new(0,.77f,0),new(.4f,.24f,.4f),"f0cf86");
        carpintaria.Cilindro(g,new(0,.775f,0),.405f,.05f,"6d4a94");
        var corpo=cena.GetNode<Node3D>("Branco/CorpoBranco");
        var chapeu=new MeshInstance3D { Name="Chapeu",Mesh=molde.Fundir(g),Transform=corpo.Transform.AffineInverse() };
        corpo.AddChild(chapeu);
        lojista=new(cena,"Branco");
        lojista.Animar(0,new(Atendimento,giroDoLojista));
    }

    // Quem atende acompanha com o olhar o jogador que chega perto.
    void AtualizarLoja(Fazenda fazenda)
    {
        double agora=fazenda.Tempo+fazenda.Fracao;
        if (vendeu || agora<festejo) (vendeu,festejo)=(false,vendeu ? agora : double.NegativeInfinity);
        float relogio=(float)(agora%3600), u=(float)((agora-festejo)/.9);
        var ate=new Vector2(camera.Position.X-Atendimento.X,camera.Position.Z-Atendimento.Z);
        bool perto=camera.Current && ate.LengthSquared()<25;
        // Ao lado há a porteira aberta e o carrinho. O giro fica entre os dois.
        float alvo=perto ? Clamp(RadToDeg(Atan2(ate.X,ate.Y)),-165,-15) : -90+14*Sin(relogio*.6f)*SmoothStep(0,1,3*Sin(relogio*.21f));
        giroDoLojista=Lerp(giroDoLojista,alvo,1-Exp(-(float)GetProcessDeltaTime()*5));
        float pulo=u is >=0 and <1 ? .2f*Abs(Sin(u*2*Pi)) : 0;
        lojista!.Animar(relogio,new(Atendimento+Vector3.Up*pulo,giroDoLojista));
    }
}
