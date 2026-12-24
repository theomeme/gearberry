using Godot;
using System.Collections.Generic;
using static Gearberry.Oficina;
using static Godot.Mathf;

namespace Gearberry;

// O lago por fora e por dentro: água, leito, plantas, peixes, prainha e a marola de quem nada.
// O corpo do jogador segue Nado.cs. Nada daqui muda a partida.
public sealed class Lagoa
{
    static readonly Vector2 Centro=new(Ambiencia.LagoX,Ambiencia.LagoZ), Raios=new(Ambiencia.LagoLargura,Ambiencia.LagoFundura);
    const float Nivel=(float)Nado.Nivel;
    static Vector2 Em(float raio,float angulo) => Centro+raio*Raios*new Vector2(Cos(angulo),Sin(angulo));
    static float Leito(Vector2 p) => Campo.Altura(p.X,p.Y);
    // O guarda-sol e a placa da prainha, que barram o passo.
    static readonly Vector2 GuardaSol=Em(1.08f,-1.95f), Placa=Em(1.09f,-2.36f);
    public static Vector2[] Estacas => [GuardaSol,Placa];

    // Boia na superfície e sai da frente de quem nada.
    sealed class Boiando
    {
        public required Node3D No { get; init; }
        public required Vector2 Lugar { get; init; }
        public required float Raio { get; init; }
        public required float Fase { get; init; }
        public Vector2 Desvio { get; set; }
    }

    sealed class Peixe
    {
        public Vector2 Lugar, Alvo;
        public float Rumo, Fundura, Fase, Susto, Tamanho, Balanco;
    }

    sealed class Bolha
    {
        public Vector3 Lugar;
        public float Tamanho, Fase;
    }

    struct Marola
    {
        public Vector2 Lugar;
        public float Idade, Forca;
    }

    const int Maximo=10, Peixes=9, Bolhas=20;
    const float Vida=2.6f;
    readonly System.Random sorte=new(77);
    readonly ShaderMaterial agua=Shader("Agua"), leito=Shader("Leito"), vista=Shader("Mergulho");
    readonly List<Boiando> soltos=new();
    readonly Peixe[] cardume=new Peixe[Peixes];
    readonly MultiMesh lotePeixes, loteBolhas;
    readonly List<Bolha> bolhas=new();
    readonly List<Marola> marolas=new();
    readonly ColorRect veu;
    float andado, parado, folego, tempo, molhado=-1, dentro;
    Vector2 ultimo;
    bool estava;

    // Quantas vezes o ar saiu em bolhas. Quem cuida do som acompanha a conta.
    public int Folegos { get; private set; }

    static ShaderMaterial Shader(string nome) => new() { Shader=GD.Load<Shader>($"res://Lar/{nome}.gdshader") };
    float R(float a,float b) => Lerp(a,b,sorte.NextSingle());

    public Lagoa(Node3D pai,Oficina c,Molde molde,Vector3 sol,List<(Vector2 Lugar,float Diametro,bool Flor)> folhas)
    {
        var raiz=Grupo(pai,"Lagoa");
        foreach (var (nome,cor) in new[]{("rasa","86e8d3"),("funda","1f8aa3"),("ceu","a6e2f6"),("nublado","8099a8")}) agua.SetShaderParameter(nome,new Color(cor));
        agua.SetShaderParameter("sol",sol);
        leito.SetShaderParameter("areia",new Color("e4b77c"));
        leito.SetShaderParameter("limo",new Color("5c8a72"));
        // O leito fica pouco acima do terreno, que tem a mesma curva em quadrados de 25 cm.
        raiz.AddChild(new MeshInstance3D { Name="Leito",Mesh=Disco(1.06f,26,72,static p=>Leito(p)+.004f+.036f*(1-SmoothStep(.9f,1.05f,Campo.Lago(p.X,p.Y)))),MaterialOverride=leito,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off });
        raiz.AddChild(new MeshInstance3D { Name="Lago",Mesh=Disco(1.03f,18,72,static _=>Nivel),MaterialOverride=agua,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off });

        var g=new Node3D();
        Folha(c,g,false);
        var folha=molde.Fundir(g);
        g=new Node3D();
        Folha(c,g,true);
        var florida=molde.Fundir(g);
        foreach (var (lugar,diametro,flor) in folhas)
        {
            var no=new MeshInstance3D { Name="Folha",Mesh=flor ? florida : folha,Scale=new(diametro,1,diametro),Rotation=new(0,R(0,Tau),0) };
            raiz.AddChild(no);
            soltos.Add(new() { No=no,Lugar=lugar,Raio=diametro/2,Fase=R(0,Tau) });
        }
        g=new Node3D();
        Boia(c,g);
        var boia=new MeshInstance3D { Name="Boia",Mesh=molde.Fundir(g) };
        raiz.AddChild(boia);
        soltos.Add(new() { No=boia,Lugar=Em(.84f,-2.02f),Raio=.46f,Fase=1 });

        g=new Node3D();
        Fundo(c,g);
        raiz.AddChild(new MeshInstance3D { Name="Fundo",Mesh=molde.Fundir(g) });
        g=new Node3D();
        Prainha(c,g);
        raiz.AddChild(new MeshInstance3D { Name="Prainha",Mesh=molde.Fundir(g) });
        raiz.AddChild(Plantas());

        var corrente=Shader("Corrente");
        corrente.SetShaderParameter("peixe",true);
        g=new Node3D();
        CorpoDoPeixe(c,g);
        var malha=molde.Fundir(g);
        lotePeixes=new() { TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseColors=true,UseCustomData=true,Mesh=malha,InstanceCount=Peixes };
        Color[] escamas=[new("ff9a4d"),new("fff4e2"),new("ffd45a"),new("ff7f5c"),new("c9e6f2")];
        for (int i=0;i<Peixes;i++)
        {
            var p=cardume[i]=new() { Lugar=Em(R(.1f,.6f),R(0,Tau)),Rumo=R(0,Tau),Fundura=R(.15f,.85f),Fase=R(0,1),Tamanho=R(.75f,1.25f) };
            p.Alvo=p.Lugar;
            lotePeixes.SetInstanceColor(i,escamas[i%escamas.Length]);
        }
        raiz.AddChild(new MultiMeshInstance3D { Name="Peixes",Multimesh=lotePeixes,MaterialOverride=corrente,CustomAabb=new(new(7,-2.6f,6.4f),new(12,2.6f,9.2f)) });

        loteBolhas=new() { TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,Mesh=new SphereMesh { Radius=.5f,Height=1,RadialSegments=10,Rings=5 },InstanceCount=Bolhas,VisibleInstanceCount=0 };
        raiz.AddChild(new MultiMeshInstance3D { Name="Bolhas",Multimesh=loteBolhas,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,CustomAabb=new(new(6,-3,5.5f),new(14,3,11)),
            MaterialOverride=new StandardMaterial3D { AlbedoColor=new("e4fffb88"),Transparency=BaseMaterial3D.TransparencyEnum.Alpha,Roughness=.05f,RimEnabled=true,Rim=1 } });

        // Embaixo dos painéis, que usam a camada 2.
        var tela=new CanvasLayer { Name="Mergulho",Layer=1 };
        raiz.AddChild(tela);
        veu=new() { Material=vista,MouseFilter=Control.MouseFilterEnum.Ignore,Visible=false };
        veu.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        tela.AddChild(veu);
        Animar(0,0);
    }

    // Anéis no formato do lago. Cada ponto guarda a fundura da água.
    static ArrayMesh Disco(float ate,int aneis,int lados,System.Func<Vector2,float> altura)
    {
        var t=new SurfaceTool();
        t.Begin(Mesh.PrimitiveType.Triangles);
        for (int i=0;i<=aneis;i++)
            for (int k=0;k<lados;k++)
            {
                var p=Em(ate*i/aneis,k*Tau/lados);
                t.SetUV(new(Nivel-Leito(p),0));
                t.AddVertex(new(p.X,altura(p),p.Y));
            }
        for (int i=0;i<aneis;i++)
            for (int k=0;k<lados;k++)
            {
                int a=i*lados+k, b=i*lados+(k+1)%lados;
                foreach (int v in new[]{a,b+lados,b,a,a+lados,b+lados}) t.AddIndex(v);
            }
        t.GenerateNormals();
        return t.Commit();
    }

    static void Folha(Oficina c,Node3D g,bool flor)
    {
        c.Cilindro(g,new(0,.004f,0),1,.028f,"689e48");
        c.Cilindro(g,new(0,.012f,0),.9f,.026f,"7cb554");
        for (int i=0;i<5;i++) c.Caixa(g,new Vector3(0,.027f,0)+.21f*new Vector3(Cos(i*Tau/5),0,Sin(i*Tau/5)),new(.4f,.006f,.02f),"5c9040").RotateY(-i*Tau/5);
        if (!flor) return;
        // O corpo da folha cresce com o diâmetro. A flor fica perto do tamanho original.
        for (int i=0;i<6;i++) c.Elipsoide(g,new(.14f*Cos(i*Tau/6),.082f,.14f*Sin(i*Tau/6)),new(.25f,.15f,.25f),"ffb4bc");
        c.Elipsoide(g,new(0,.124f,0),new(.26f,.13f,.26f),"ffd05c");
    }

    static void Boia(Oficina c,Node3D g)
    {
        c.Anel(g,new(0,.03f,0),.34f,.19f,"ff7a5c");
        for (int i=0;i<4;i++)
        {
            float a=i*Tau/4;
            c.Elipsoide(g,new(.34f*Cos(a),.03f,.34f*Sin(a)),new(.215f,.215f,.17f),"fff4dc").RotateY(-a);
        }
    }

    // Pedras, conchas e uma engrenagem que ninguém sabe de onde veio.
    void Fundo(Oficina c,Node3D g)
    {
        for (int i=0;i<26;i++)
        {
            var p=Em(R(.08f,.9f),R(0,Tau));
            float l=R(.12f,.46f);
            c.Elipsoide(g,new(p.X,Leito(p)+l*.12f,p.Y),new(l,l*R(.45f,.8f),l*R(.7f,1.1f)),i%3==0 ? "8d9488" : i%3==1 ? "76857f" : "a39a82");
        }
        for (int i=0;i<7;i++)
        {
            var p=Em(R(.2f,.8f),R(0,Tau));
            c.Elipsoide(g,new(p.X,Leito(p)+.05f,p.Y),new(.16f,.05f,.13f),i%2==0 ? "ffd9c2" : "f6b6b0").RotateY(R(0,Tau));
        }
        var q=Em(.24f,2.5f);
        var roda=Grupo(g,"Engrenagem",new(q.X,Leito(q)+.34f,q.Y));
        roda.RotationDegrees=new(58,24,8);
        c.Anel(roda,default,.52f,.2f,"b9824a");
        c.Cilindro(roda,default,.34f,.2f,"c99a5c");
        c.Cilindro(roda,default,.14f,.24f,"6a4a30");
        for (int i=0;i<10;i++)
        {
            float a=i*Tau/10;
            c.Caixa(roda,new(.68f*Cos(a),0,.68f*Sin(a)),new(.2f,.17f,.19f),"b9824a").RotateY(-a);
            if (i%2==0) c.Haste(roda,default,new(.5f*Cos(a),0,.5f*Sin(a)),.1f,"a8743f");
        }
        foreach (var (x,z,l) in new[]{(.4f,.3f,.3f),(-.3f,.42f,.24f),(-.5f,-.1f,.2f)}) c.Elipsoide(roda,new(x,.09f,z),new(l,.07f,l*.8f),"5f9458");
    }

    // Só ocupa a faixa de areia em que nada pode ser construído.
    static void Prainha(Oficina c,Node3D g)
    {
        static Vector3 Areia(Vector2 p) => new(p.X,Leito(p),p.Y);
        var sol=Grupo(g,"GuardaSol",Areia(GuardaSol));
        sol.RotationDegrees=new(-7,0,6);
        // A saia do pano fica acima da cabeça de quem passa.
        const float alto=2.75f;
        c.Haste(sol,default,new(0,alto,0),.055f,Madeira);
        c.Peca(sol,Gomos(0),new(0,alto,0),Vector3.One,"ff8d62");
        c.Peca(sol,Gomos(1),new(0,alto,0),Vector3.One,"fff1d6");
        c.Elipsoide(sol,new(0,alto+.01f,0),new(.13f,.13f,.13f),"ffce77");
        var t=Grupo(g,"Toalha",Areia(Em(1.1f,-1.52f))+Vector3.Up*.02f,4);
        for (int i=0;i<7;i++) c.Caixa(t,new(-.63f+.21f*i,0,0),new(.21f,.025f,.5f),i%2==0 ? "5aa9d6" : "fff1d6");
        c.Elipsoide(t,new(-.52f,.06f,0),new(.24f,.11f,.4f),"ffce77");
        // Uma placa para quem chega pela trilha.
        var s=Grupo(g,"Placa",Areia(Placa),-38);
        c.Caixa(s,new(0,.5f,0),new(.09f,1,.09f),Madeira);
        c.Caixa(s,new(0,.92f,.05f),new(.78f,.46f,.05f),"ffce77");
        c.Caixa(s,new(0,.92f,.06f),new(.7f,.38f,.05f),"2d6f8f");
        // Quem nada, com duas ondas embaixo.
        c.Elipsoide(s,new(.12f,.98f,.09f),new(.1f,.1f,.02f),"fff3dc");
        c.Haste(s,new(-.2f,.93f,.09f),new(.03f,.99f,.09f),.05f,"fff3dc");
        foreach (float y in new[]{.86f,.79f})
            for (int i=0;i<4;i++) c.Haste(s,new(-.26f+.13f*i,y+(i%2==0 ? 0 : .035f),.09f),new(-.13f+.13f*i,y+(i%2==0 ? .035f : 0),.09f),.022f,"9fe3f0");
    }

    // Metade dos dez gomos do guarda-sol, com a saia curta na beira. O pano aparece dos dois lados.
    static ArrayMesh Gomos(int resto)
    {
        var t=new SurfaceTool();
        t.Begin(Mesh.PrimitiveType.Triangles);
        void Face(Vector3 a,Vector3 b,Vector3 c)
        {
            var n=(c-a).Cross(b-a).Normalized();
            foreach (var (p,s) in new[]{(a,1),(b,1),(c,1),(a,-1),(c,-1),(b,-1)})
            {
                t.SetNormal(n*s);
                t.AddVertex(p-n*(s<0 ? .012f : 0));
            }
        }
        for (int i=resto;i<10;i+=2)
        {
            Vector3 P(float raio,float y,float u) => new(raio*Cos((i+u)*Tau/10),y,raio*Sin((i+u)*Tau/10));
            Vector3 a=P(.62f,-.13f,0), b=P(.62f,-.13f,1), d=P(1.2f,-.36f,0), e=P(1.2f,-.36f,1);
            Face(default,a,b);
            Face(a,d,e);
            Face(a,e,b);
            Face(d,P(1.21f,-.5f,.5f),e);
        }
        t.Index();
        return t.Commit();
    }

    static void CorpoDoPeixe(Oficina c,Node3D g)
    {
        // A cabeça aponta para +Z. As cores do lote multiplicam as da malha.
        c.Elipsoide(g,default,new(.11f,.15f,.34f),"ffffff");
        c.Elipsoide(g,new(0,-.025f,.01f),new(.095f,.11f,.29f),"f4f4f4");
        foreach (int s in new[]{-1,1}) c.Elipsoide(g,new(0,s*.042f,-.2f),new(.022f,.062f,.15f),"e4e4e4").RotateX(s*.62f);
        c.Elipsoide(g,new(0,.07f,-.03f),new(.02f,.075f,.15f),"dedede").RotateX(-.3f);
        foreach (int s in new[]{-1,1})
        {
            c.Elipsoide(g,new(s*.072f,-.03f,.03f),new(.09f,.016f,.055f),"dedede").RotateZ(-s*.5f);
            c.Elipsoide(g,new(s*.045f,.02f,.115f),new(.022f,.03f,.03f),"1b2422");
        }
    }

    MultiMeshInstance3D Plantas()
    {
        // Um tufo de cinco fitas com um metro de altura.
        var t=new SurfaceTool();
        t.Begin(Mesh.PrimitiveType.Triangles);
        for (int f=0;f<5;f++)
        {
            float a=f*Tau/5+.4f, alto=.62f+.095f*((f*3)%5);
            Vector3 lado=new(-Sin(a),0,Cos(a)), fora=new(Cos(a),0,Sin(a));
            Vector3 P(float u,float s) => fora*(.05f+.17f*u*u)+Vector3.Up*u*alto+lado*s*.05f*Sin(Pi*(.12f+.88f*u));
            for (int i=0;i<4;i++)
            {
                float u=i/4f, v=(i+1)/4f;
                foreach (var (x,s) in new[]{(u,-1f),(u,1f),(v,1f),(u,-1f),(v,1f),(v,-1f)})
                {
                    t.SetNormal((fora+Vector3.Up).Normalized());
                    t.SetColor(new Color("2f6f4c").Lerp(new("93c965"),x));
                    t.AddVertex(P(x,s));
                }
            }
        }
        const int n=46;
        var lote=new MultiMesh { TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseCustomData=true,Mesh=t.Commit(),InstanceCount=n };
        for (int i=0;i<n;i++)
        {
            // Em grupos, com clareiras para nadar entre eles.
            float a=(i%7)*Tau/7+R(-.22f,.22f), raio=Clamp(.52f+.13f*Sin(3*a)+R(-.17f,.17f),.12f,.84f);
            var p=Em(raio,a);
            float alto=Clamp((Nivel-Leito(p))*R(.35f,.7f),.18f,1.1f);
            lote.SetInstanceTransform(i,new(new Basis(Vector3.Up,R(0,Tau))*Basis.FromScale(new(R(.8f,1.3f),alto,R(.8f,1.3f))),new(p.X,Leito(p)-.02f,p.Y)));
            lote.SetInstanceCustomData(i,new(R(0,1),R(.7f,1.2f),R(.1f,.2f),0));
        }
        return new() { Name="Plantas",Multimesh=lote,MaterialOverride=Shader("Corrente"),CastShadow=GeometryInstance3D.ShadowCastingSetting.Off };
    }

    public void Agitar(Vector2 lugar,float forca)
    {
        if (marolas.Count==Maximo) marolas.RemoveAt(0);
        marolas.Add(new() { Lugar=lugar,Forca=forca });
    }

    // Corpo é o ponto de quem está na água, ou nulo. Submerso vale para a câmera do passeio.
    public void Atualizar(float dt,Vector2? corpo,Vector3 olhos,Vector3 frente,bool nadando,bool submerso,bool vendo,float chuva)
    {
        if (chuva!=molhado)
        {
            molhado=chuva;
            agua.SetShaderParameter("chuva",chuva);
            leito.SetShaderParameter("chuva",chuva);
        }
        if (corpo is {} p)
        {
            if (!estava) { Agitar(p,1.1f); ultimo=p; andado=parado=0; }
            float passo=p.DistanceTo(ultimo);
            // Um atalho do teclado não deixa rastro.
            if (passo>1) passo=0;
            ultimo=p;
            andado+=passo;
            parado=passo>.0005f ? 0 : parado+dt;
            if (andado>.42f) { andado=0; if (!submerso) Agitar(p,nadando ? .8f : .6f); }
            if (parado>1.5f) { parado=0; if (!submerso) Agitar(p,.4f); }
        }
        estava=corpo!=null;
        bool mudou=marolas.Count>0;
        for (int i=marolas.Count-1;i>=0;i--)
        {
            var m=marolas[i];
            m.Idade+=dt;
            if (m.Idade>=Vida) marolas.RemoveAt(i); else marolas[i]=m;
        }
        if (mudou)
        {
            var dados=new Vector4[Maximo];
            for (int i=0;i<marolas.Count;i++) dados[i]=new(marolas[i].Lugar.X,marolas[i].Lugar.Y,marolas[i].Idade,marolas[i].Forca);
            agua.SetShaderParameter("marolas",dados);
            agua.SetShaderParameter("quantas",marolas.Count);
        }
        Animar(dt,chuva);
        Borbulhar(dt,submerso ? olhos+frente*.5f+Vector3.Down*.16f : null);
        dentro=MoveToward(dentro,submerso && vendo ? 1 : 0,dt/.12f);
        veu.Visible=dentro>0;
        vista.SetShaderParameter("quanto",dentro);
    }

    void Animar(float dt,float chuva)
    {
        tempo+=dt;
        foreach (var s in soltos)
        {
            var alvo=Vector2.Zero;
            if (estava)
            {
                var v=s.Lugar+s.Desvio-ultimo;
                float d=v.Length(), perto=.42f+s.Raio;
                if (d<perto) alvo=s.Desvio+(d>.01f ? v/d : Vector2.Right)*(perto-d);
            }
            // Sai depressa e volta devagar.
            s.Desvio=s.Desvio.Lerp(alvo,1-Exp(-dt*(alvo==Vector2.Zero ? .5f : 7)));
            var p=s.Lugar+s.Desvio;
            float onda=Sin(tempo*.9f+s.Fase);
            s.No.Position=new(p.X,Nivel+.006f+.008f*onda,p.Y);
            s.No.Rotation=new(.03f*Sin(tempo*.7f+s.Fase),s.No.Rotation.Y,.03f*onda);
        }
        for (int i=0;i<Peixes;i++)
        {
            var p=cardume[i];
            float longe=estava ? p.Lugar.DistanceTo(ultimo) : 9;
            if (longe<1.5f && p.Susto<=0)
            {
                p.Susto=R(.9f,1.5f);
                var fuga=p.Lugar+(p.Lugar-ultimo).Normalized().Rotated(R(-.6f,.6f))*3.4f;
                // Na beira, a saída é dar a volta.
                p.Alvo=Campo.Lago(fuga.X,fuga.Y)<.74f ? fuga : Em(.45f,(p.Lugar-Centro).Angle()+(sorte.Next(2)==0 ? 1.2f : -1.2f));
            }
            p.Susto-=dt;
            if (p.Lugar.DistanceTo(p.Alvo)<.3f) p.Alvo=Em(R(.05f,.68f),R(0,Tau));
            bool assustado=p.Susto>0;
            var rumo=p.Alvo-p.Lugar;
            p.Rumo=RotateToward(p.Rumo,Atan2(rumo.X,rumo.Y),dt*(assustado ? 6 : 1.3f));
            float ritmo=assustado ? 2.1f : .34f+.12f*Sin(tempo*.6f+p.Fase*9);
            p.Lugar+=new Vector2(Sin(p.Rumo),Cos(p.Rumo))*ritmo*dt;
            float fundo=Leito(p.Lugar), y=Lerp(fundo+.18f,Nivel-.24f,Clamp(p.Fundura+.12f*Sin(tempo*.35f+p.Fase*7),0,1));
            lotePeixes.SetInstanceTransform(i,new(new Basis(Vector3.Up,p.Rumo)*Basis.FromScale(Vector3.One*p.Tamanho),new(p.Lugar.X,Max(fundo+.12f,y),p.Lugar.Y)));
            // A cauda acompanha a velocidade. A fase anda junto para o balanço não saltar.
            p.Balanco+=dt*(assustado ? 26 : 7);
            lotePeixes.SetInstanceCustomData(i,new(p.Balanco/Tau+p.Fase,0,assustado ? .06f : .035f,0));
        }
    }

    void Borbulhar(float dt,Vector3? boca)
    {
        folego-=dt;
        if (boca is {} b && folego<=0)
        {
            folego=R(1.1f,2.6f);
            Folegos++;
            for (int i=0;i<6 && bolhas.Count<Bolhas;i++)
                bolhas.Add(new() { Lugar=b+new Vector3(R(-.09f,.09f),R(-.07f,.07f),R(-.09f,.09f)),Tamanho=R(.018f,.05f),Fase=R(0,Tau) });
        }
        if (bolhas.Count==0 && loteBolhas.VisibleInstanceCount==0) return;
        foreach (var x in bolhas)
        {
            x.Fase+=dt*7;
            x.Lugar+=new Vector3(.06f*Sin(x.Fase),.62f,.06f*Cos(x.Fase*.8f))*dt;
        }
        bolhas.RemoveAll(static x=>x.Lugar.Y>Nivel-.02f);
        loteBolhas.VisibleInstanceCount=bolhas.Count;
        for (int i=0;i<bolhas.Count;i++) loteBolhas.SetInstanceTransform(i,new(Basis.FromScale(Vector3.One*bolhas[i].Tamanho),bolhas[i].Lugar));
    }
}
