using Godot;
using System.Collections.Generic;
using static Gearberry.Oficina;
using static Godot.Mathf;

namespace Gearberry;

// A barraca da feira, a carroça da vila e os fregueses. Quem chega, o que pede e quando vai embora são
// decisões de Feira.cs. No referencial da barraca, X aponta para os fregueses e o chão fica em zero.
public sealed class Barraca
{
    static readonly Vector3 Centro=new(-4.3f,Praca.Piso,22);
    const float Prateleira=.5f, Fila=1.62f, Roletes=.86f, Encosto=-.72f;
    // Os Mochis da vila se distinguem pela cor, como os da casa.
    static readonly (string Nome,string Cor)[] vila=
        [("coral","ff8d78"),("lilás","c3a2f2"),("menta","86e0b4"),("caramelo","dc9c5c"),("rosa","ff9cc6"),("turquesa","45bcc6")];
    public static string Nome(Fregues c) => "Mochi "+vila[(c.Numero-1)%vila.Length].Nome;
    public static Color Cor(Fregues c) => new(vila[(c.Numero-1)%vila.Length].Cor);

    static float LugarZ(int lugar) => 1.4f*(lugar-1);
    static float CaixoteZ(int bem) => 1.08f*bem-1.62f;
    // Para o foco, o som e o atalho.
    public static Vector3 Balcao(int lugar) => Centro+new Vector3(1.15f,.9f,LugarZ(lugar));

    // Pontos do caminho entre a carroça e um lugar do balcão, no plano do mundo.
    sealed class Percurso
    {
        readonly Vector2[] pontos;
        readonly float[] marcas;
        public float Extensao => marcas[^1];

        public Percurso(params Vector2[] pontos)
        {
            this.pontos=pontos;
            marcas=new float[pontos.Length];
            for (int i=1;i<pontos.Length;i++) marcas[i]=marcas[i-1]+pontos[i-1].DistanceTo(pontos[i]);
        }

        Vector2 Ponto(float d)
        {
            int i=1;
            while (i<marcas.Length-1 && d>marcas[i]) i++;
            return pontos[i-1].Lerp(pontos[i],Clamp((d-marcas[i-1])/(marcas[i]-marcas[i-1]),0,1));
        }

        // A média de três pontos arredonda as curvas sem mudar as pontas.
        public Vector2 Em(float d)
        {
            float janela=Min(.45f,Min(d,Extensao-d));
            return (Ponto(d-janela)+2*Ponto(d)+Ponto(d+janela))/4;
        }

        public float Rumo(float d)
        {
            var frente=Em(Min(d+.25f,Extensao))-Em(Max(d-.25f,0));
            return Atan2(frente.X,frente.Y);
        }
    }

    // A traseira da carroça fica virada para o pátio. Os Mochis entram e saem pela cortina.
    const float CarrocaX=3.15f, CarrocaZ=34.6f, Estrado=.65f;
    static readonly Percurso[] idas=new Percurso[Feira.Balcao], voltas=new Percurso[Feira.Balcao];
    static Barraca()
    {
        for (int i=0;i<Feira.Balcao;i++)
        {
            float x=Centro.X+Fila, z=Centro.Z+LugarZ(i);
            idas[i]=new(new(CarrocaX,CarrocaZ),new(3.05f,32.3f),new(1.5f,30.3f),new(.5f,28.3f),new(.15f,26.2f),new(-.45f,24.9f),new(-1.25f,z+.55f),new(x,z));
            voltas[i]=new(new(x,z),new(-1.7f,z+.5f),new(.2f,25.1f),new(.75f,26.2f),new(1.2f,28.3f),new(2.15f,30.3f),new(3.25f,32.3f),new(CarrocaX,CarrocaZ));
        }
    }

    sealed record Tabuleta(Node3D Conteudo,Sprite3D[] Figuras,Label3D[] Contas,MeshInstance3D Prazo,Label3D Aviso)
    {
        public string Texto { get; set; } = "?";
    }

    sealed class Visitante
    {
        public required Node3D Cena { get; init; }
        public required Pet Corpo { get; init; }
        public required BaseMaterial3D[] Tintas { get; init; }
        public required MeshInstance3D Cesta { get; init; }
        public required Label3D Moedas { get; init; }
        public int Numero { get; set; } = -1;
        public int[] Tinha { get; } = new int[2];
        public Transform3D Mesa { get; set; } = Transform3D.Identity;
        public Vector3 Pes { get; set; }
    }

    readonly record struct Chegando(Insumo Tipo,double Inicio);
    readonly record struct Pulo(Insumo Tipo,int Lugar,double Inicio);
    const float Rolar=2.4f, Duracao=.42f;
    readonly List<Chegando> caminho=new();
    readonly List<Pulo> pulos=new();
    readonly Dictionary<Insumo,int> vistos=new();
    readonly Visitante[] visitantes=new Visitante[Feira.Balcao];
    readonly Tabuleta[] tabuletas=new Tabuleta[Feira.Balcao];
    readonly Node3D carroca, folhaOeste, folhaLeste;
    readonly List<Vector3> trilhos=new();
    Feira? conhecida;

    // Lugares ocupados no plano, para o jogador contornar os fregueses. Os vazios ficam longe.
    public Vector2[] Pessoas { get; } = [Longe,Longe,Longe];
    static readonly Vector2 Longe=new(0,-9999);

    public Barraca(Node3D pai,Oficina c,Molde molde)
    {
        var raiz=Grupo(pai,"Feira");
        var g=new Node3D();
        Desenhar(c,g);
        var barraca=Grupo(raiz,"Barraca",Centro);
        barraca.AddChild(new MeshInstance3D { Name="Estrutura",Mesh=molde.Fundir(g) });
        Letreiros(barraca);
        g=new Node3D();
        DesenharRoletes(c,g);
        raiz.AddChild(new MeshInstance3D { Name="Roletes",Mesh=molde.Fundir(g) });
        raiz.AddChild(Bandeirinhas());

        g=new Node3D();
        DesenharCarroca(c,g);
        carroca=Grupo(raiz,"Carroca");
        carroca.Transform=NoTerreno(CarrocaX,CarrocaZ,.9f,1.2f);
        carroca.AddChild(new MeshInstance3D { Mesh=molde.Fundir(g) });
        foreach (float x in new[]{Praca.VaoOeste,Praca.VaoLeste})
        {
            c.Caixa(raiz,new(x,Campo.Altura(x,Praca.Sul)+.62f,Praca.Sul),new(.17f,1.44f,.17f),Madeira);
            c.Caixa(raiz,new(x,Campo.Altura(x,Praca.Sul)+1.38f,Praca.Sul),new(.25f,.08f,.25f),"d79a60");
            // As bandeirinhas passam bem acima da cabeça de quem anda pelo pátio.
            c.Haste(raiz,new(x,Campo.Altura(x,Praca.Sul)+1.4f,Praca.Sul),Mastro(x),.07f,"d79a60");
            c.Elipsoide(raiz,Mastro(x)+Vector3.Up*.05f,new(.14f,.14f,.14f),"ffce77");
        }
        folhaOeste=Folha(raiz,c,Praca.VaoOeste+.1f,1);
        folhaLeste=Folha(raiz,c,Praca.VaoLeste-.1f,-1);

        for (int i=0;i<Feira.Balcao;i++) tabuletas[i]=Pendurar(c,molde,barraca,i);
        g=new Node3D();
        DesenharCesta(c,g);
        var cesta=molde.Fundir(g);
        var mochis=GD.Load<PackedScene>("res://Modelos/Mochis.glb");
        for (int i=0;i<Feira.Balcao;i++) visitantes[i]=Chamar(raiz,mochis,cesta,i);
    }

    // Quem é da vila parte do Mochi branco. A tinta multiplica a textura dele e conserva a sombra da barriga.
    public static (Node3D Cena,BaseMaterial3D[] Tintas) Pintavel(Node3D raiz,PackedScene mochis,string nomeDaCena)
    {
        var cena=mochis.Instantiate<Node3D>();
        cena.Name=nomeDaCena;
        foreach (var outro in new[]{"Amarelo","Azul","Cinza","Preto"}) cena.GetNode(outro).Free();
        raiz.AddChild(cena);
        Dictionary<Material,BaseMaterial3D> copias=new();
        List<BaseMaterial3D> tintas=new();
        foreach (MeshInstance3D m in cena.FindChildren("*","MeshInstance3D",true,false))
        {
            string nome=m.Name;
            bool pele=nome.StartsWith("Corpo") || nome.StartsWith("Orelha") || nome.StartsWith("Braco");
            if (!pele) { m.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off; continue; }
            var original=m.Mesh.SurfaceGetMaterial(0);
            if (!copias.TryGetValue(original,out var copia))
            {
                copias[original]=copia=(BaseMaterial3D)original.Duplicate();
                tintas.Add(copia);
            }
            m.MaterialOverride=copia;
        }
        return (cena,[..tintas]);
    }

    static Visitante Chamar(Node3D raiz,PackedScene mochis,Mesh cesta,int i)
    {
        var (cena,tintas)=Pintavel(raiz,mochis,$"Freguês{i+1}");
        cena.Hide();
        var alca=new MeshInstance3D { Name="Cesta",Mesh=cesta,TopLevel=true };
        cena.AddChild(alca);
        var moedas=new Label3D { FontSize=60,PixelSize=.0042f,Modulate=new("ffd45a"),OutlineModulate=new("5a3413"),OutlineSize=14,
            Billboard=BaseMaterial3D.BillboardModeEnum.Enabled,Visible=false };
        raiz.AddChild(moedas);
        return new() { Cena=cena,Corpo=new(cena,"Branco"),Tintas=tintas,Cesta=alca,Moedas=moedas };
    }

    // Apoia um objeto no declive, com a frente em +Z.
    static Transform3D NoTerreno(float x,float z,float meiaLargura,float meiaExtensao)
    {
        Vector3 P(float dx,float dz) => new(x+dx,Campo.Altura(x+dx,z+dz),z+dz);
        var frente=(P(0,meiaExtensao)-P(0,-meiaExtensao)).Normalized();
        var lado=(P(meiaLargura,0)-P(-meiaLargura,0)).Normalized();
        var cima=frente.Cross(lado).Normalized();
        return new(new Basis(cima.Cross(frente),cima,frente),(P(0,meiaExtensao)+P(0,-meiaExtensao))/2);
    }

    static Node3D Folha(Node3D raiz,Oficina c,float x,int lado)
    {
        var folha=Grupo(raiz,"Cancela",new(x,Campo.Altura(x,Praca.Sul),Praca.Sul));
        const float vao=1.24f;
        foreach (float y in new[]{.34f,.66f,.98f}) c.Caixa(folha,new(lado*vao/2,y,0),new(vao,.1f,.06f),Pinho);
        c.Caixa(folha,new(lado*(vao-.05f),.66f,0),new(.1f,.86f,.09f),Madeira);
        c.Caixa(folha,new(lado*vao/2,.66f,.02f),new(1.3f,.09f,.05f),Pinho).RotateZ(lado*.5f);
        return folha;
    }

    static void Desenhar(Oficina c,Node3D g)
    {
        const string verde="26705e", claro="318a72", tabua="b98250";
        for (int i=-4;i<=4;i++) c.Caixa(g,new(.02f,.02f,i*.54f),new(2.3f,.12f,.525f),i%2==0 ? tabua : "a9723f");
        foreach (int s in new[]{-1,1})
        {
            c.Caixa(g,new(-1,1.46f,s*2.3f),new(.14f,2.84f,.14f),Madeira);
            c.Caixa(g,new(1.04f,1.22f,s*2.3f),new(.14f,2.38f,.14f),Madeira);
            c.Haste(g,new(-1,2.1f,s*2.3f),new(-.3f,2.72f,s*2.3f),.09f,Madeira);
            c.Haste(g,new(1.04f,1.92f,s*2.3f),new(.5f,2.52f,s*2.3f),.09f,Madeira);
            c.Haste(g,new(1.04f,1.98f,s*2.3f),new(1.66f,2.28f,s*2.3f),.07f,Madeira);
            c.Caixa(g,new(-.14f,.32f,s*2.26f),new(1.66f,.52f,.07f),verde);
        }
        c.Vaso(g,new(1.5f,0,2.78f),1.05f,"bb6846");
        c.Caixa(g,new(1.04f,2.44f,0),new(.11f,.13f,4.9f),Madeira);
        c.Caixa(g,new(-1,2.88f,0),new(.11f,.13f,4.9f),Madeira);
        // Frente de tábuas e a prateleira onde ficam as cestas.
        for (int i=-7;i<=7;i++) c.Caixa(g,new(.7f,.3f,i*.302f),new(.07f,.5f,.29f),i%2==0 ? claro : verde);
        c.Caixa(g,new(1,Prateleira-.035f,0),new(.58f,.07f,4.56f),"d79a60");
        foreach (float z in new[]{-2.1f,-.7f,.7f,2.1f})
        {
            c.Haste(g,new(.72f,.16f,z),new(1.18f,Prateleira-.07f,z),.06f,Madeira);
        }
        // Um caixote inclinado para cada bem.
        for (int i=0;i<Feira.Bens.Length;i++)
        {
            var caixote=Caixote(i);
            var k=new Node3D { Transform=caixote };
            g.AddChild(k);
            c.Caixa(k,new(0,-.02f,0),new(.86f,.05f,1),"a9723f");
            c.Caixa(k,new(0,.012f,0),new(.78f,.02f,.92f),"fff3dc");
            foreach (int s in new[]{-1,1})
            {
                c.Caixa(k,new(s*.42f,.06f,0),new(.05f,.19f,1.02f),"d79a60");
                c.Caixa(k,new(0,.06f,s*.49f),new(.86f,.19f,.05f),"c98b4a");
            }
            c.Caixa(g,new(.02f,.33f,CaixoteZ(i)),new(.72f,.5f,.1f),Madeira);
        }
        // Toldo listrado, que também cobre os fregueses. A barra termina em meias-luas.
        for (int i=0;i<10;i++)
        {
            float z=-2.34f+.52f*i;
            string cor=i%2==0 ? "d2452f" : "fff1d6";
            c.Caixa(g,new(.28f,2.68f,z),new(3.14f,.05f,.52f),cor).RotateZ(-.2125f);
            c.Caixa(g,new(1.8f,2.28f,z),new(.05f,.18f,.52f),cor);
            c.Elipsoide(g,new(1.8f,2.19f,z),new(.05f,.26f,.5f),cor);
        }
        foreach (int s in new[]{-1,1}) c.Caixa(g,new(1.02f,2.82f,s*.92f),new(.09f,.8f,.09f),Madeira);
        c.Caixa(g,new(1.1f,3.08f,0),new(.08f,.62f,2.5f),"ffce77");
        c.Caixa(g,new(1.12f,3.08f,0),new(.09f,.5f,2.38f),verde);
        // Sacos de farinha, barril e caixotes vazios no lado da estrada.
        foreach (var (x,z,y,s) in new[]{(-.5f,2.86f,.24f,1f),(.05f,2.95f,.22f,.92f),(-.22f,2.9f,.58f,.86f)})
        {
            c.Elipsoide(g,new(x,y,z),new Vector3(.56f,.5f,.46f)*s,"f1e3c6");
            c.Cilindro(g,new(x,y+.25f*s,z),.15f,.1f,"a4623a");
        }
        c.Cilindro(g,new(-1.25f,.42f,2.92f),.62f,.84f,"a4623a");
        foreach (float y in new[]{.16f,.66f}) c.Cilindro(g,new(-1.25f,y,2.92f),.65f,.07f,"5b6a72");
        c.Cilindro(g,new(-1.25f,.85f,2.92f),.54f,.03f,"e43d30");
        foreach (var (x,y,z,a) in new[]{(-1.75f,.24f,-1.2f,.1f),(-1.78f,.66f,-1.15f,-.22f),(-1.72f,.24f,-.5f,-.15f)})
            c.Caixa(g,new(x,y,z),new(.52f,.4f,.56f),y<.5f ? "c98b4a" : "b98250").RotateY(a);
    }

    static Transform3D Caixote(int bem) => new(new Basis(Vector3.Back,-.33f),new(.21f,.63f,CaixoteZ(bem)));

    static void DesenharCesta(Oficina c,Node3D g)
    {
        c.Cilindro(g,new(0,.09f,0),.36f,.18f,"c98b4a");
        c.Cilindro(g,new(0,.02f,0),.32f,.05f,"a9723f");
        c.Cilindro(g,new(0,.186f,0),.31f,.012f,"6b4527");
        c.Anel(g,new(0,.18f,0),.18f,.045f,"dfa35f");
        c.Anel(g,new(0,.1f,0),.18f,.03f,"b27a3f");
        c.Arco(g,new(0,.18f,0),.17f,.035f,"dfa35f",proporcao:1.25f);
    }

    // Mesa de roletes entre dois pontos, com as pernas até o chão.
    static void Calha(Oficina c,Node3D g,Vector3 a,Vector3 b)
    {
        var x=(b-a).Normalized();
        var z=x.Cross(Vector3.Up).Normalized();
        float l=a.DistanceTo(b);
        var m=new Node3D { Transform=new(new Basis(x,z.Cross(x).Normalized(),z),a) };
        g.AddChild(m);
        c.Caixa(m,new(l/2,-.09f,0),new(l,.06f,.48f),"3f4753");
        foreach (int s in new[]{-1,1}) c.Caixa(m,new(l/2,-.03f,s*.27f),new(l,.13f,.05f),"287768");
        int n=RoundToInt(l/.2f);
        for (int i=0;i<n;i++) c.Haste(m,new((i+.5f)*l/n,-.035f,-.24f),new((i+.5f)*l/n,-.035f,.24f),.07f,"a5b2ba");
    }

    static void Perna(Oficina c,Node3D g,Vector3 p)
    {
        float chao=Campo.Altura(p.X,p.Z)-.06f;
        c.Caixa(g,new(p.X,(p.Y-.1f+chao)/2,p.Z),new(.12f,p.Y-.1f-chao,.12f),"1f5a50");
    }

    // Da porta das esteiras, ao lado da cerca, até as costas da barraca. A carga anda por estes pontos.
    void DesenharRoletes(Oficina c,Node3D g)
    {
        const float porta=17.4f;
        float x=Feira.Porta.X, fundo=Centro.X+Encosto;
        // A esteira termina com a carga a 81 cm do chão.
        Vector3 Na(float z) => new(x,Campo.Altura(x,z)+.81f,z);
        float alto=Praca.Piso+Roletes;
        trilhos.AddRange([Na(porta-.4f),Na(18.45f),new(x,alto,19.45f),new(fundo,alto,19.45f),new(fundo,alto,Centro.Z+1.95f)]);
        for (int i=1;i<trilhos.Count;i++) Calha(c,g,i==1 ? Na(porta-.1f) : trilhos[i-1],trilhos[i]);
        foreach (int i in new[]{2,3}) c.Caixa(g,trilhos[i]-Vector3.Up*.04f,new(.58f,.11f,.58f),"ec9f32");
        foreach (var p in new[]{trilhos[1],trilhos[2],new(-3,alto,19.45f),trilhos[3],new(fundo,alto,Centro.Z-.3f),trilhos[4]}) Perna(c,g,p);
        // Portal verde, como nas máquinas que recebem.
        var chao=Campo.Altura(x,porta);
        foreach (int s in new[]{-1,1}) c.Caixa(g,new(x+s*.42f,chao+.62f,porta),new(.12f,1.5f,.32f),"43c5a4");
        c.Caixa(g,new(x,chao+1.42f,porta),new(.98f,.14f,.36f),"43c5a4");
    }

    static void DesenharCarroca(Oficina c,Node3D g)
    {
        const string verde="2d6f8f", pano="fff1d6";
        c.Caixa(g,new(0,Estrado-.06f,0),new(1.6f,.1f,2.6f),"a9723f");
        foreach (int s in new[]{-1,1})
        {
            c.Caixa(g,new(s*.8f,Estrado+.2f,0),new(.07f,.46f,2.6f),verde);
            c.Caixa(g,new(s*.8f,Estrado+.45f,0),new(.12f,.07f,2.68f),"ffce77");
            c.Haste(g,new(s*.34f,.5f,1.25f),new(s*.26f,.34f,2.5f),.08f,Madeira);
            foreach (int k in new[]{-1,1})
            {
                var roda=Grupo(g,"Roda",new(s*.95f,.4f,k*.82f));
                roda.RotationDegrees=new(0,0,90);
                c.Anel(roda,default,.36f,.1f,Madeira);
                c.Cilindro(roda,default,.17f,.16f,"ffce77");
                for (int i=0;i<6;i++) c.Haste(roda,default,new(.35f*Cos(i*Tau/6),0,.35f*Sin(i*Tau/6)),.05f,Pinho);
            }
        }
        foreach (int k in new[]{-1,1}) c.Haste(g,new(-.95f,.4f,k*.82f),new(.95f,.4f,k*.82f),.08f,"5b6a72");
        c.Caixa(g,new(0,Estrado+.2f,1.27f),new(1.6f,.46f,.07f),verde);
        // Cobertura de lona em arco, fechada na frente e com cortina atrás.
        Vector2 Arcada(float u) => new(.86f*Cos(u*Pi),Estrado+.45f+.98f*Sin(u*Pi));
        const int partes=9;
        for (int i=0;i<partes;i++)
        {
            Vector2 a=Arcada((float)i/partes), b=Arcada((i+1f)/partes), meio=(a+b)/2;
            c.Caixa(g,new(meio.X,meio.Y,0),new(a.DistanceTo(b)*1.1f,.05f,2.72f),i%2==0 ? pano : "f2ddb4").RotateZ((b-a).Angle());
        }
        // As pontas são de ripas cortadas no arco: claras na frente e escuras atrás da cortina.
        for (int i=0;i<8;i++)
        {
            float x=-.7f+.2f*i, alto=.45f+.98f*Sqrt(1-x*x/(.86f*.86f))-.03f;
            c.Caixa(g,new(x,Estrado+alto/2,1.2f),new(.2f,alto,.05f),i%2==0 ? "f2ddb4" : pano);
            c.Caixa(g,new(x,Estrado+alto/2,-1.12f),new(.2f,alto,.05f),"3b221b");
        }
        foreach (int s in new[]{-1,1}) c.Caixa(g,new(s*.46f,Estrado+.5f,-1.22f),new(.42f,.98f,.05f),"d2452f").RotateZ(s*.12f);
        c.Caixa(g,new(0,Estrado+1.06f,-1.24f),new(1.24f,.13f,.08f),"ffce77");
        c.Caixa(g,new(0,.3f,-1.55f),new(.86f,.07f,.34f),Pinho);
        c.Haste(g,new(.86f,Estrado+.4f,-1.25f),new(.86f,Estrado+1.9f,-1.25f),.05f,Madeira);
        c.Caixa(g,new(1.1f,Estrado+1.72f,-1.25f),new(.46f,.3f,.03f),"ff8d78");
    }

    static Vector3 Mastro(float x) => new(x,Campo.Altura(x,Praca.Sul)+3.05f,Praca.Sul);

    // Cordas de bandeirinhas: da porteira à barraca, da barraca à cancela e da porteira à cancela.
    static MeshInstance3D Bandeirinhas()
    {
        var t=new SurfaceTool();
        t.Begin(Mesh.PrimitiveType.Triangles);
        Color[] cores=[new("ff8d78"),new("ffd45a"),new("86e0b4"),new("fff1d6"),new("5aa9d6")];
        void Face(Vector3 normal,Color cor,params Vector3[] p)
        {
            for (int i=2;i<p.Length;i++)
                foreach (var v in new[]{p[0],p[i-1],p[i],p[0],p[i],p[i-1]}) { t.SetNormal(normal); t.SetColor(cor); t.AddVertex(v); }
        }
        void Corda(Vector3 a,Vector3 b,int n)
        {
            Vector3 Em(float u) => a.Lerp(b,u)+Vector3.Down*1.5f*u*(1-u);
            var normal=(b-a).Cross(Vector3.Up).Normalized();
            for (int i=0;i<n;i++)
            {
                Vector3 p=Em((i+.12f)/n), q=Em((i+.88f)/n), de=Em((float)i/n), ate=Em((i+1f)/n);
                Face(normal,new("8a5a34"),de,ate,ate+Vector3.Down*.022f,de+Vector3.Down*.022f);
                Face(normal,cores[i%cores.Length],p,q,(p+q)/2+Vector3.Down*.27f);
            }
        }
        var quina=Centro+new Vector3(1.04f,2.44f,0);
        float mourao=Campo.Altura(0,Campo.Sul+.42f)+3.2f;
        Corda(new(-2.45f,mourao,Campo.Sul+.42f),quina+new Vector3(0,.1f,-2.3f),11);
        Corda(quina+new Vector3(0,.1f,2.3f),Mastro(Praca.VaoOeste),8);
        Corda(new(2.45f,mourao,Campo.Sul+.42f),Mastro(Praca.VaoLeste),16);
        return new() { Name="Bandeirinhas",Mesh=t.Commit(),CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,
            MaterialOverride=new StandardMaterial3D { VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,Roughness=1,CullMode=BaseMaterial3D.CullModeEnum.Disabled } };
    }

    public static Label3D Escrever(Node3D pai,Vector3 p,int tamanho,float pixel,string cor,string texto="")
    {
        var t=new Label3D { Position=p,Text=texto,FontSize=tamanho,PixelSize=pixel,Modulate=new(cor),OutlineSize=0,DoubleSided=false };
        pai.AddChild(t);
        return t;
    }

    public static Sprite3D Figura(Node3D pai,Vector3 p,float lado,string nome)
    {
        var textura=Icones.Figura(nome);
        var s=new Sprite3D { Position=p,Texture=textura,PixelSize=lado/textura.GetWidth(),DoubleSided=false,AlphaCut=SpriteBase3D.AlphaCutMode.Discard };
        pai.AddChild(s);
        return s;
    }

    // O nome da feira e o preço de cada bem.
    static void Letreiros(Node3D barraca)
    {
        var nome=Grupo(barraca,"Letreiro",new(1.17f,3.07f,0),90);
        Escrever(nome,default,96,.0046f,"ffe5b4","FEIRA");
        for (int i=0;i<Feira.Bens.Length;i++)
        {
            var g=Grupo(barraca,"Preco",new(.745f,.63f,CaixoteZ(i)),90);
            g.AddChild(new MeshInstance3D { Mesh=new BoxMesh { Size=new(.52f,.2f,.03f) },MaterialOverride=new StandardMaterial3D { AlbedoColor=new("fff1d6"),Roughness=.8f },
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off });
            Figura(g,new(-.15f,0,.02f),.17f,Icones.De(Feira.Bens[i]));
            Escrever(g,new(.03f,0,.02f),48,.0034f,"3a2a1c",Feira.Preco(Feira.Bens[i]).ToString());
            Figura(g,new(.16f,0,.02f),.13f,"creditos");
        }
    }

    // Uma tabuleta por lugar, pendurada no toldo, com o que falta na cesta e o tempo da gorjeta.
    static Tabuleta Pendurar(Oficina c,Molde molde,Node3D barraca,int lugar)
    {
        var g=Grupo(barraca,$"Tabuleta{lugar+1}",new(1.3f,1.84f,LugarZ(lugar)),90);
        var m=new Node3D();
        c.Caixa(m,default,new(1.06f,.56f,.05f),"ffce77");
        c.Caixa(m,new(0,0,.012f),new(.98f,.48f,.05f),"1d4f45");
        foreach (int s in new[]{-1,1}) c.Haste(m,new(s*.4f,.28f,0),new(s*.4f,.54f,-.02f),.025f,Ferro);
        g.AddChild(new MeshInstance3D { Mesh=molde.Fundir(m) });
        var conteudo=Grupo(g,"Pedido",new(0,0,.045f));
        Sprite3D[] figuras=[Figura(conteudo,default,.21f,"torta"),Figura(conteudo,default,.21f,"torta")];
        Label3D[] contas=[Escrever(conteudo,default,64,.0031f,"fff3dc"),Escrever(conteudo,default,64,.0031f,"fff3dc")];
        foreach (var t in contas) t.HorizontalAlignment=HorizontalAlignment.Left;
        var prazo=c.Caixa(conteudo,new(0,-.2f,0),new(.9f,.035f,.012f),"lffd45a");
        prazo.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        return new(conteudo,figuras,contas,prazo,Escrever(g,new(0,0,.045f),40,.0029f,"b9d8c4"));
    }

    static void Preencher(Tabuleta t,Feira feira,int lugar,Fregues? quem)
    {
        t.Conteudo.Visible=quem!=null;
        t.Aviso.Visible=quem==null;
        if (quem==null)
        {
            int falta=lugar-feira.Lugares==0 ? feira.ParaOutroLugar : -1;
            string aviso=!feira.Aberta ? lugar==1 ? "ABRE COM\nA PRIMEIRA\nCOLHEITA" : "" : falta>0 ? $"MAIS {falta}\n{(falta==1 ? "ENTREGA" : "ENTREGAS")}" : lugar<feira.Lugares ? "LIVRE" : "FECHADO";
            if (t.Texto!=aviso) t.Aviso.Text=t.Texto=aviso;
            return;
        }
        float resta=(float)(quem.Resta/quem.Prazo);
        t.Prazo.Visible=resta>0;
        t.Prazo.Scale=new(.9f*Max(.01f,resta),.035f,.012f);
        t.Prazo.Position=new(-.45f*(1-resta),-.2f,0);
        string texto=quem.Numero.ToString();
        foreach (var i in quem.Itens) texto+=$" {i.Tem}/{i.Pede}";
        if (t.Texto==texto) return;
        t.Texto=texto;
        for (int i=0;i<2;i++)
        {
            bool tem=i<quem.Itens.Count;
            t.Figuras[i].Visible=t.Contas[i].Visible=tem;
            if (!tem) continue;
            var item=quem.Itens[i];
            float y=quem.Itens.Count==1 ? .035f : .125f-.2f*i, escala=quem.Itens.Count==1 ? 1.3f : 1;
            t.Figuras[i].Texture=Icones.Figura(Icones.De(item.Tipo));
            t.Figuras[i].Position=new(-.29f,y,0);
            t.Figuras[i].Scale=Vector3.One*escala;
            t.Contas[i].Text=$"{item.Tem}/{item.Pede}";
            t.Contas[i].Position=new(-.13f,y,0);
            t.Contas[i].Scale=Vector3.One*escala;
            t.Contas[i].Modulate=new Color(item.Falta==0 ? "8df0a8" : "fff3dc");
        }
    }

    static float Suave(float u) => SmoothStep(0,1,Clamp(u,0,1));
    // Acelera e freia nas pontas. No meio, o passo é constante.
    static float Trecho(float u)
    {
        const float r=.07f;
        u=Clamp(u,0,1);
        return (u<r ? u*u/(2*r) : u>1-r ? 1-r-(1-u)*(1-u)/(2*r) : u-r/2)/(1-r);
    }

    const float Festa=1.1f, Pousar=.7f;

    // Posição de um freguês a partir do relógio dele. A cena não guarda o caminho.
    static (Pose Pose,float NaMesa,bool Fora) Andar(Fregues c,float t,float agora)
    {
        const float caminho=(float)Feira.Caminho;
        bool volta=c.Saida!=null;
        var rota=volta ? voltas[c.Lugar] : idas[c.Lugar];
        float saiu=volta ? t-(float)c.Saida!.Value : 0;
        float espera=volta && c.Pago>0 ? Festa : volta ? .3f : 0;
        float u=volta ? (saiu-espera)/(caminho-espera) : t/(caminho-Pousar);
        float d=rota.Extensao*Trecho(u), falta=volta ? rota.Extensao-d : d;
        var p=rota.Em(d);
        float chao=Campo.Altura(p.X,p.Y), degrau=0;
        // Dentro da carroça, o piso é mais alto. O salto passa por cima do degrau.
        const float pulo=2.35f;
        if (falta<pulo)
        {
            float v=falta/pulo, alto=Campo.Altura(CarrocaX,CarrocaZ)+Estrado-chao;
            degrau=v<.5f ? alto : alto*(1-Suave((v-.5f)*2))+.32f*Sin((v-.5f)*Tau);
        }
        float andar=Clamp(Min(u,1-u)*14,0,1);
        // No balcão, olha para os caixotes e de vez em quando para os lados.
        float parado=-90+15*Sin(agora*.7f+c.Numero)*Suave(Sin(agora*.23f+c.Numero*2)*3);
        float perto=Suave((volta ? d : rota.Extensao-d)/.7f);
        float giro=RadToDeg(LerpAngle(DegToRad(parado),rota.Rumo(d),perto));
        float festa=volta && c.Pago>0 && saiu<Festa ? .17f*Abs(Sin(saiu/Festa*2*Pi)) : 0;
        float triste=volta && c.Pago==0 ? 11 : c.Resta==0 && !volta ? 5+4*Sin(agora*5) : 0;
        float naMesa=volta ? 1-Suave((saiu-espera+.35f)/.5f) : Suave((t-(caminho-Pousar-.05f))/Pousar);
        return (new(new(p.X,chao+degrau+festa,p.Y),giro,triste*(1-perto*.4f),andar),naMesa,falta<.75f);
    }

    Transform3D NaPrateleira(int lugar) => new(new Basis(Vector3.Up,.35f*(lugar-1)),Centro+new Vector3(1.02f,Prateleira,LugarZ(lugar)));

    public void Expor(Fazenda fazenda,List<(Insumo Tipo,Transform3D Lugar)> vitrine)
    {
        var feira=fazenda.Feira;
        double agora=fazenda.Tempo+fazenda.Fracao;
        if (conhecida!=feira)
        {
            conhecida=feira;
            caminho.Clear();
            pulos.Clear();
            foreach (var tipo in Feira.Bens) vistos[tipo]=feira.Chegadas(tipo);
            foreach (var v in visitantes) v.Numero=-1;
        }
        carroca.Visible=feira.Aberta;
        Rolagem(feira,agora,vitrine);
        for (int i=0;i<Feira.Balcao;i++)
        {
            var quem=feira.Fregueses.Find(c=>c.Lugar==i);
            Preencher(tabuletas[i],feira,i,quem is { NoBalcao: true } ? quem : null);
            Receber(visitantes[i],quem,i,fazenda.Fracao,agora,vitrine);
        }
        foreach (var p in pulos)
        {
            float u=(float)((agora-p.Inicio)/Duracao);
            if (u is <0 or >=1) continue;
            var de=Centro+Caixote(System.Array.IndexOf(Feira.Bens,p.Tipo))*new Vector3(.1f,.2f,0);
            var ate=visitantes[p.Lugar].Mesa.Origin+Vector3.Up*.24f;
            vitrine.Add((p.Tipo,new(Basis.FromScale(Vector3.One*Lerp(.55f,.36f,u)),de.Lerp(ate,u)+Vector3.Up*.55f*Sin(u*Pi))));
        }
        pulos.RemoveAll(p=>agora>=p.Inicio+Duracao);
        // A cancela abre para quem se aproxima, venha de onde vier.
        float perto=float.PositiveInfinity;
        foreach (var p in Pessoas) perto=Min(perto,p.DistanceTo(new(.45f,Praca.Sul)));
        float aberta=1.75f*(1-SmoothStep(1.1f,2.3f,perto));
        folhaOeste.Rotation=new(0,-aberta,0);
        folhaLeste.Rotation=new(0,aberta,0);
    }

    // O que ainda vem pela mesa de roletes e o que já está nos caixotes.
    void Rolagem(Feira feira,double agora,List<(Insumo Tipo,Transform3D Lugar)> vitrine)
    {
        foreach (var tipo in Feira.Bens)
        {
            int novos=feira.Chegadas(tipo)-vistos[tipo];
            vistos[tipo]+=novos;
            for (int i=0;i<Min(novos,3);i++) caminho.Add(new(tipo,agora+i*.3));
        }
        float reta=0;
        for (int i=1;i<trilhos.Count-1;i++) reta+=trilhos[i-1].DistanceTo(trilhos[i]);
        const float descer=.35f;
        for (int k=caminho.Count-1;k>=0;k--)
        {
            var c=caminho[k];
            int bem=System.Array.IndexOf(Feira.Bens,c.Tipo);
            float d=(float)(agora-c.Inicio)*Rolar, ate=reta+Centro.Z+CaixoteZ(bem)-trilhos[^2].Z;
            if (d<0) continue;
            if (d>=ate+Rolar*descer) { caminho.RemoveAt(k); continue; }
            Vector3 p;
            if (d>=ate)
            {
                var de=new Vector3(trilhos[^1].X,trilhos[^1].Y,Centro.Z+CaixoteZ(bem));
                float u=(d-ate)/(Rolar*descer);
                p=de.Lerp(Centro+Caixote(bem)*new Vector3(-.1f,.06f,0),u)+Vector3.Up*.16f*Sin(u*Pi);
            }
            else p=NosTrilhos(d);
            vitrine.Add((c.Tipo,new(Basis.FromScale(Vector3.One*.8f),p)));
        }
        for (int bem=0;bem<Feira.Bens.Length;bem++)
        {
            var tipo=Feira.Bens[bem];
            var caixote=new Transform3D(Basis.Identity,Centro)*Caixote(bem);
            int n=feira.Quantidade(tipo)-caminho.FindAll(c=>c.Tipo==tipo).Count;
            for (int i=0;i<n;i++)
                vitrine.Add((tipo,caixote*new Transform3D(new Basis(Vector3.Up,i*2.1f+bem)*Basis.FromScale(Vector3.One*.5f),new(.27f-.26f*(i/4),.025f,-.34f+.227f*(i%4)))));
        }
    }

    Vector3 NosTrilhos(float d)
    {
        for (int i=1;i<trilhos.Count;i++)
        {
            float l=trilhos[i-1].DistanceTo(trilhos[i]);
            if (d<=l || i==trilhos.Count-1) return trilhos[i-1].Lerp(trilhos[i],Min(1,d/l));
            d-=l;
        }
        return trilhos[^1];
    }

    void Receber(Visitante v,Fregues? c,int lugar,double fracao,double agora,List<(Insumo Tipo,Transform3D Lugar)> vitrine)
    {
        if (c==null)
        {
            v.Numero=-1;
            v.Cena.Visible=v.Moedas.Visible=false;
            Pessoas[lugar]=Longe;
            return;
        }
        if (v.Numero!=c.Numero)
        {
            v.Numero=c.Numero;
            foreach (var tinta in v.Tintas) tinta.AlbedoColor=Cor(c);
            for (int i=0;i<2;i++) v.Tinha[i]=i<c.Itens.Count ? c.Itens[i].Tem : 0;
        }
        float t=(float)(c.Relogio+fracao), relogio=(float)(agora%3600);
        var (pose,naMesa,dentro)=Andar(c,t,relogio+c.Numero*1.7f);
        v.Cena.Visible=!dentro;
        v.Corpo.Animar(relogio+c.Numero*1.7f,pose);
        v.Pes=pose.Lugar;
        Pessoas[lugar]=dentro ? Longe : new(pose.Lugar.X,pose.Lugar.Z);
        // A cesta vai na frente de quem anda e fica na prateleira de quem espera.
        float rumo=DegToRad(pose.Giro);
        var maos=new Transform3D(new Basis(Vector3.Up,rumo),pose.Lugar+new Vector3(.37f*Sin(rumo),.17f+.05f*Abs(Sin(10*(relogio+c.Numero*1.7f)))*pose.Andar,.37f*Cos(rumo)));
        var mesa=NaPrateleira(lugar);
        v.Mesa=maos.InterpolateWith(mesa,naMesa);
        v.Mesa=new(v.Mesa.Basis,v.Mesa.Origin+Vector3.Up*.22f*Sin(naMesa*Pi));
        v.Cesta.GlobalTransform=v.Mesa;
        int pedidos=0, cheias=0;
        for (int i=0;i<c.Itens.Count;i++)
        {
            var item=c.Itens[i];
            // Quem é dispensado devolve tudo de uma vez.
            for (int k=v.Tinha[i];k<item.Tem;k++) pulos.Add(new(item.Tipo,lugar,agora+(k-v.Tinha[i])*.07));
            v.Tinha[i]=item.Tem;
            pedidos+=item.Pede;
        }
        if (dentro) return;
        foreach (var item in c.Itens)
        {
            int voando=pulos.FindAll(p=>p.Lugar==lugar && p.Tipo==item.Tipo).Count;
            int mostra=CeilToInt(6f*Max(0,item.Tem-voando)/pedidos);
            for (int k=0;k<mostra && cheias<6;k++,cheias++)
            {
                float a=cheias*Tau/5;
                var p=cheias<5 ? new Vector3(.085f*Cos(a),.16f,.085f*Sin(a)) : new(0,.24f,0);
                vitrine.Add((item.Tipo,v.Mesa*new Transform3D(new Basis(Vector3.Up,a*1.7f)*Basis.FromScale(Vector3.One*.34f),p)));
            }
        }
        // O pagamento sobe da cabeça do freguês enquanto ele comemora.
        float pago=c.Saida is {} s && c.Pago>0 ? (t-(float)s)/1.7f : 1;
        v.Moedas.Visible=pago<1;
        if (pago>=1) return;
        v.Moedas.Text=$"+{c.Pago}";
        v.Moedas.Position=new(Centro.X+Fila+.15f,Praca.Piso+1.2f+.55f*Suave(pago),Centro.Z+LugarZ(lugar));
        v.Moedas.Modulate=new Color("ffd45a") with { A=Clamp((1-pago)*3,0,1) };
        v.Moedas.OutlineModulate=new Color("5a3413") with { A=Clamp((1-pago)*3,0,1) };
    }
}
