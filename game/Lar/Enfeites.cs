using Godot;
using System.Collections.Generic;
using static Godot.Mathf;
using static Gearberry.Oficina;

namespace Gearberry;

// Os enfeites da loja no terreno: modelos, água, luz e apoio no relevo. Preço, encaixe e colisão ficam em Decoracao.cs.
public partial class Passeio
{
    // O corpo é uma malha fundida. A segunda malha tem material próprio: água que corre, vidro que acende ou ouro que brilha.
    sealed record Escultura(ArrayMesh Corpo,ArrayMesh? Extra=null,Material? Tinta=null);
    readonly Dictionary<Enfeite,Escultura> esculturas = new();
    readonly ShaderMaterial correnteza = new() { Shader=GD.Load<Shader>("res://Lar/Chafariz.gdshader") };
    readonly StandardMaterial3D vidroDoLampiao = new() { AlbedoColor=new("ffe9b0"),EmissionEnabled=true,Emission=new("ffc765"),Roughness=.4f };
    // Um pouco de brilho próprio mantém a cor de ouro do lado da sombra.
    readonly StandardMaterial3D ouro = new() { VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,Roughness=.34f,MetallicSpecular=.85f,
        EmissionEnabled=true,Emission=new("b9770f"),EmissionEnergyMultiplier=.42f };
    // Laje irregular, de poucos lados.
    readonly CylinderMesh laje = new() { TopRadius=.45f,BottomRadius=.5f,Height=1,RadialSegments=7,Rings=0 };

    Node3D? enfeites;
    (Decoracao? Dona,int Revisao) posto;
    // Acender todos os lampiões custaria uma luz para cada um. Estas ficam com os mais próximos de quem olha.
    readonly OmniLight3D[] lamparinas = new OmniLight3D[8];
    readonly List<Vector3> lampioes = new();

    Escultura Modelar(Enfeite tipo)
    {
        if (esculturas.TryGetValue(tipo,out var pronta)) return pronta;
        ArrayMesh Fazer(System.Action<Node3D> desenhar)
        {
            var g=new Node3D();
            desenhar(g);
            return molde.Fundir(g);
        }
        return esculturas[tipo]=tipo switch
        {
            Enfeite.Pedras => new(Fazer(Lajes)),
            Enfeite.Cerca => new(Fazer(Cercado)),
            Enfeite.Vaso => new(Fazer(Floreira)),
            Enfeite.Banco => new(Fazer(Assento)),
            Enfeite.Lampiao => new(Fazer(Poste),Fazer(g=>carpintaria.Cilindro(g,new(0,2.18f,0),.27f,.34f,"ffe9b0")),vidroDoLampiao),
            Enfeite.Arco => new(Fazer(Portal)),
            Enfeite.Chafariz => new(Fazer(Bacias),AguaCorrente(),correnteza),
            _ => new(Fazer(Pedestal),Fazer(MochiDeOuro),ouro)
        };
    }

    // Um metro de trilha. As lajes chegam perto da borda, e duas peças vizinhas combinam em qualquer giro.
    void Lajes(Node3D g)
    {
        foreach (var (x,z,l,f,a,cor) in new[]{(-.2f,-.24f,.62f,.52f,.3f,"c4baa8"),(.3f,-.27f,.4f,.5f,1.1f,"ada495"),(-.31f,.25f,.4f,.5f,2.2f,"b3a998"),
            (.11f,.2f,.46f,.42f,.7f,"d0c7b6"),(.39f,.16f,.25f,.36f,.2f,"bcb2a1"),(.27f,.42f,.36f,.2f,.1f,"a89f90")})
        {
            var pedra=carpintaria.Peca(g,laje,new(x,.008f,z),Vector3.One,cor);
            pedra.Transform=new(Basis.FromScale(new(l,.09f,f))*new Basis(Vector3.Up,a),pedra.Position);
        }
        foreach (var (x,z,d) in new[]{(-.06f,.45f,.08f),(.07f,-.02f,.07f),(-.47f,.01f,.07f)}) carpintaria.Elipsoide(g,new(x,.01f,z),new(d,.06f,d),"948b7e");
    }

    // Os mourões das pontas são os mesmos da peça vizinha, então uma emenda mostra um só.
    void Cercado(Node3D g)
    {
        var c=carpintaria;
        const string claro="fdf5e3", escuro="eadcc0";
        foreach (int s in new[]{-1,1})
        {
            c.Caixa(g,new(s,.27f,0),new(.13f,1.14f,.13f),escuro);
            c.Caixa(g,new(s,.86f,0),new(.19f,.05f,.19f),claro);
            c.Elipsoide(g,new(s,.94f,0),Vector3.One*.15f,"ffce77");
        }
        foreach (float y in new[]{.24f,.56f}) c.Caixa(g,new(0,y,.03f),new(1.88f,.09f,.04f),escuro);
        for (int i=-3;i<=3;i++)
        {
            c.Caixa(g,new(i*.26f,.38f,-.012f),new(.145f,.66f,.045f),claro);
            c.Caixa(g,new(i*.26f,.71f,-.012f),new(.1025f,.1025f,.045f),claro).RotateZ(Pi/4);
        }
    }

    // Uma moita de folhas com flores por cima, espalhadas em espiral.
    void Moita(Node3D g,Vector3 meio,float raio,int flores,string[] petalas)
    {
        string[] tons=["5f9c45","78b550","4f8a3f"];
        for (int i=0;i<7;i++)
        {
            float a=i*Tau/6;
            var p=i==6 ? Vector3.Up*raio*.45f : new Vector3(Cos(a)*raio*.55f,(i%2)*raio*.16f,Sin(a)*raio*.55f);
            carpintaria.Elipsoide(g,meio+p,new Vector3(1.05f,.86f,1.05f)*raio,tons[i%3]);
        }
        for (int i=0;i<flores;i++)
        {
            // Pontos bem distribuídos na metade de cima de uma esfera.
            float y=1-(i+.5f)/flores*.92f, r=Sqrt(1-y*y), a=i*2.4f;
            var fora=new Vector3(r*Cos(a),y,r*Sin(a));
            var p=meio+new Vector3(fora.X*1.04f,.1f+fora.Y*.88f,fora.Z*1.04f)*raio;
            Florir(g,p,fora,raio*.42f,petalas[i%petalas.Length]);
        }
    }

    void Florir(Node3D g,Vector3 p,Vector3 fora,float d,string cor)
    {
        var flor=Grupo(g,"Flor",p);
        flor.Quaternion=new Quaternion(Vector3.Up,fora.Normalized());
        carpintaria.Elipsoide(flor,default,new(d,d*.42f,d),cor);
        carpintaria.Elipsoide(flor,Vector3.Up*d*.18f,new(d*.42f,d*.3f,d*.42f),"ffd45a");
    }

    void Floreira(Node3D g)
    {
        var c=carpintaria;
        const string barro="c56f4a";
        c.Cilindro(g,new(0,-.04f,0),.44f,.22f,"a85a3a");
        c.Peca(g,cone,new(0,.24f,0),new(.72f,.46f,.72f),barro).RotateX(Pi);
        c.Cilindro(g,new(0,.27f,0),.6f,.34f,barro);
        c.Cilindro(g,new(0,.45f,0),.7f,.1f,"d9845b");
        c.Cilindro(g,new(0,.505f,0),.6f,.02f,"4a3426");
        Moita(g,new(0,.62f,0),.3f,9,["ff8fb3","fff4ea","ff8fb3","ffb35c"]);
    }

    void Assento(Node3D g)
    {
        var c=carpintaria;
        const string ferro="1f5a50", clara="d99c58", escura="c2853f";
        foreach (int s in new[]{-1,1})
        {
            c.Caixa(g,new(s*.64f,.13f,-.22f),new(.07f,.6f,.07f),ferro);
            c.Haste(g,new(s*.64f,-.17f,.2f),new(s*.64f,.98f,.35f),.075f,ferro);
            c.Caixa(g,new(s*.64f,.41f,0),new(.07f,.06f,.52f),ferro);
            c.Haste(g,new(s*.74f,.43f,-.22f),new(s*.74f,.66f,-.22f),.05f,ferro);
            c.Caixa(g,new(s*.74f,.67f,.02f),new(.1f,.05f,.54f),clara);
        }
        for (int i=0;i<3;i++) c.Caixa(g,new(0,.465f,-.2f+i*.17f),new(1.6f,.055f,.15f),i==1 ? escura : clara);
        for (int i=0;i<2;i++) c.Caixa(g,new(0,.69f+i*.2f,.265f+i*.03f),new(1.6f,.15f,.05f),i==0 ? escura : clara).RotateX(.13f);
    }

    void Poste(Node3D g)
    {
        var c=carpintaria;
        const string ferro="1f5a50", dourado="ffce77";
        c.Cilindro(g,new(0,.02f,0),.44f,.34f,ferro);
        c.Cilindro(g,new(0,.24f,0),.28f,.14f,ferro);
        c.Cilindro(g,new(0,.32f,0),.2f,.05f,dourado);
        c.Haste(g,new(0,.2f,0),new(0,2,0),.105f,ferro);
        c.Cilindro(g,new(0,1.62f,0),.17f,.06f,dourado);
        // Um vasinho pendurado de cada lado.
        c.Haste(g,new(-.3f,1.75f,0),new(.3f,1.75f,0),.045f,ferro);
        foreach (int s in new[]{-1,1})
        {
            c.Haste(g,new(s*.27f,1.6f,0),new(s*.27f,1.75f,0),.02f,ferro);
            c.Elipsoide(g,new(s*.27f,1.53f,0),new(.2f,.16f,.2f),"c56f4a");
            c.Elipsoide(g,new(s*.27f,1.6f,0),new(.23f,.13f,.23f),"6aa84c");
            for (int i=0;i<3;i++) c.Elipsoide(g,new(s*.27f+.08f*Cos(i*2.1f),1.64f,.08f*Sin(i*2.1f)),Vector3.One*.085f,i==1 ? "fff4ea" : "ff8fb3");
        }
        c.Cilindro(g,new(0,1.99f,0),.34f,.07f,ferro);
        for (int i=0;i<4;i++)
        {
            float a=i*Tau/4+Pi/4;
            c.Haste(g,new(.15f*Cos(a),2,.15f*Sin(a)),new(.15f*Cos(a),2.36f,.15f*Sin(a)),.028f,ferro);
        }
        c.Peca(g,cone,new(0,2.45f,0),new(.52f,.22f,.52f),ferro);
        c.Elipsoide(g,new(0,2.59f,0),Vector3.One*.11f,dourado);
    }

    // Dois arcos ligados por travessas, com a trepadeira por cima. O sorteio é próprio e o desenho, sempre o mesmo.
    void Portal(Node3D g)
    {
        var c=carpintaria;
        const string claro="fdf5e3", escuro="eadcc0";
        const float raio=.9f, ombro=1.5f, lado=.2f;
        // Caminho pela frente do arco, do pé esquerdo ao direito, em metros.
        const float volta=raio*Pi, todo=2*ombro+volta;
        static (Vector3 Lugar,Vector3 Fora) Em(float d)
        {
            if (d<ombro) return (new(-raio,d,0),Vector3.Left);
            if (d>ombro+volta) return (new(raio,todo-d,0),Vector3.Right);
            float a=Pi-(d-ombro)/raio;
            var fora=new Vector3(Cos(a),Sin(a),0);
            return (fora*raio+Vector3.Up*ombro,fora);
        }
        foreach (int s in new[]{-1,1})
        {
            foreach (int k in new[]{-1,1}) c.Caixa(g,new(k*raio,ombro/2-.12f,s*lado),new(.1f,ombro+.24f,.1f),claro);
            c.Arco(g,new(0,ombro,s*lado),raio,.09f,claro);
        }
        for (float d=.3f;d<todo;d+=.4f)
        {
            var (p,_)=Em(d);
            c.Haste(g,p+Vector3.Back*(lado+.05f),p-Vector3.Back*(lado+.05f),.055f,escuro);
        }
        var sorte=new System.Random(33);
        float R(float a,float b) => Lerp(a,b,sorte.NextSingle());
        string[] tons=["6ba44b","86bd58","5a9646","79b150"], petalas=["ff8fb3","fff4ea","ffb3cd"];
        // Folhas inclinadas, cada uma para um lado. No alto há mais do que nos pés.
        const int folhas=120;
        for (int i=0;i<folhas;i++)
        {
            float u=(i+.5f)/folhas;
            var (p,fora)=Em(.1f+(todo-.2f)*(u+.09f*Sin(2*Tau*u)/2));
            float d=R(.15f,.25f);
            var folha=c.Elipsoide(g,p+fora*R(-.02f,.12f)+Vector3.Back*R(-.25f,.25f),Vector3.One,tons[i%4]);
            folha.Transform=new(new Basis(new Quaternion(Vector3.Up,(fora+new Vector3(R(-.6f,.6f),R(-.3f,.6f),R(-.8f,.8f))).Normalized()))*
                new Basis(Vector3.Up,R(0,Tau))*Basis.FromScale(new(d,d*.42f,d*1.5f)),folha.Position);
        }
        for (int i=0;i<30;i++)
        {
            var (p,fora)=Em(.25f+(todo-.5f)*(i+.5f)/30);
            // As flores ficam do lado de fora, metade virada para cada frente.
            float z=(i%2*2-1)*R(.12f,.28f);
            Florir(g,p+fora*R(.06f,.13f)+Vector3.Back*z,fora+Vector3.Back*z*4,R(.11f,.17f),petalas[i%3]);
        }
    }

    const float BordaDoTanque=1.08f, NivelDoTanque=.445f, BordaDaTaca=.52f, NivelDaTaca=1.16f, Bico=1.5f;

    void Bacias(Node3D g)
    {
        var c=carpintaria;
        const string pedra="d3c9b6", clara="e8e0cf", sombra="b5ab99";
        c.Cilindro(g,new(0,-.04f,0),2.44f,.3f,sombra);
        c.Cilindro(g,new(0,.2f,0),2.26f,.42f,pedra);
        c.Anel(g,new(0,.42f,0),BordaDoTanque,.2f,clara);
        for (int i=0;i<12;i++)
        {
            float a=i*Tau/12;
            c.Caixa(g,new(1.12f*Cos(a),.2f,1.12f*Sin(a)),new(.06f,.3f,.2f),clara).RotateY(-a);
        }
        c.Cilindro(g,new(0,.46f,0),.5f,.2f,pedra);
        c.Cilindro(g,new(0,.76f,0),.26f,.6f,clara);
        c.Cilindro(g,new(0,.62f,0),.36f,.08f,sombra);
        c.Peca(g,cone,new(0,1,0),new(1.04f,.28f,1.04f),pedra).RotateX(Pi);
        c.Anel(g,new(0,1.14f,0),BordaDaTaca,.09f,clara);
        c.Cilindro(g,new(0,1.27f,0),.15f,.3f,clara);
        c.Elipsoide(g,new(0,1.45f,0),new(.24f,.17f,.24f),"ffce77");
    }

    // Fios de queda livre e dois espelhos redondos.
    static ArrayMesh AguaCorrente()
    {
        var t=new SurfaceTool();
        t.Begin(Mesh.PrimitiveType.Triangles);
        void Ponto(Vector3 p,Vector3 n,float x,float y) { t.SetNormal(n); t.SetUV(new(x,y)); t.AddVertex(p); }
        void Espelho(float altura,float raio)
        {
            const int n=24;
            for (int i=0;i<n;i++)
            {
                Vector3 P(int k) => new(raio*Cos(k*Tau/n),altura,raio*Sin(k*Tau/n));
                Ponto(new(0,altura,0),Vector3.Up,-1,0);
                Ponto(P(i),Vector3.Up,-1,raio);
                Ponto(P(i+1),Vector3.Up,-1,raio);
            }
        }
        // O ângulo, a saída e a queda no plano do fio. O impulso é quanto ele subiria sem a gravidade.
        void Fio(float a,Vector2 de,Vector2 ate,float impulso,float grossura,float fase)
        {
            const int partes=9;
            var rumo=new Vector3(Cos(a),0,Sin(a));
            var lado=new Vector3(-Sin(a),0,Cos(a));
            Vector2 Em(float u) => new(Lerp(de.X,ate.X,u),de.Y+impulso*u+(ate.Y-de.Y-impulso)*u*u);
            (Vector3 P,Vector3 N) Canto(int i,int k)
            {
                float u=(float)i/partes;
                var p=Em(u);
                var frente=(Em(Min(1,u+.05f))-Em(Max(0,u-.05f))).Normalized();
                var cima=rumo*-frente.Y+Vector3.Up*frente.X;
                float b=k*Tau/4;
                var n=lado*Cos(b)+cima*Sin(b);
                return (rumo*p.X+Vector3.Up*p.Y+n*grossura*(1-.35f*u),n);
            }
            for (int i=0;i<partes;i++)
                for (int k=0;k<4;k++)
                    foreach (var (di,dk) in new[]{(0,0),(1,0),(1,1),(0,0),(1,1),(0,1)})
                    {
                        var (p,n)=Canto(i+di,k+dk);
                        Ponto(p,n,fase,(float)(i+di)/partes);
                    }
        }
        Espelho(NivelDoTanque,BordaDoTanque-.05f);
        Espelho(NivelDaTaca,BordaDaTaca-.02f);
        for (int i=0;i<6;i++) Fio(i*Tau/6,new(.05f,Bico),new(.36f,NivelDaTaca),.62f,.032f,i*.37f%1);
        for (int i=0;i<10;i++) Fio((i+.5f)*Tau/10,new(BordaDaTaca+.02f,NivelDaTaca+.05f),new(.8f,NivelDoTanque),.06f,.04f,i*.61f%1);
        return t.Commit();
    }

    void Pedestal(Node3D g)
    {
        var c=carpintaria;
        const string pedra="d3c9b6", clara="e8e0cf";
        c.Caixa(g,new(0,.02f,0),new(1.06f,.4f,1.06f),"b5ab99");
        c.Caixa(g,new(0,.38f,0),new(.84f,.36f,.84f),pedra);
        c.Caixa(g,new(0,.58f,0),new(1,.1f,1),clara);
        c.Caixa(g,new(0,.39f,-.43f),new(.5f,.2f,.04f),"ffce77");
        foreach (int s in new[]{-1,1})
        {
            c.Elipsoide(g,new(s*.4f,.25f,-.44f),new(.3f,.2f,.24f),"5f9c45");
            Florir(g,new(s*.4f,.34f,-.5f),new(0,1,-.7f),.14f,"ff8fb3");
            Florir(g,new(s*.49f,.3f,-.42f),new(s*.5f,1,-.3f),.11f,"fff4ea");
        }
    }

    void MochiDeOuro(Node3D g)
    {
        var cena=GD.Load<PackedScene>("res://Modelos/Mochis.glb").Instantiate<Node3D>();
        var mochi=cena.GetNode<Node3D>("Branco");
        cena.RemoveChild(mochi);
        cena.Free();
        // As cores dizem quem é olho e quem é corpo. O brilho vem do material da peça.
        foreach (MeshInstance3D m in mochi.FindChildren("*","MeshInstance3D",true,false))
        {
            string nome=m.Name;
            m.MaterialOverride=carpintaria.Material(nome.StartsWith("Olho") || nome=="Sorriso" ? "7a4a12" : nome.StartsWith("Folha") || nome.StartsWith("Pe") ? "f7cf5e" : "eeb63c");
        }
        g.AddChild(mochi);
        mochi.Transform=new(new Basis(Vector3.Up,Pi)*Basis.FromScale(Vector3.One*1.3f),new(0,.62f,0));
    }

    // Pedras e cercas acompanham o terreno, e a ponta de uma cerca encontra a da vizinha. O resto fica em pé, com a base enterrada.
    public static Transform3D Assentar(Adorno a)
    {
        var t=SetorCultivo.Transformar(a.Local);
        float Cota(Vector3 v) => Campo.Altura(a.Local.X+v.X,a.Local.Z+v.Z);
        t.Origin.Y=Cota(default);
        if (a.Tipo is not (Enfeite.Pedras or Enfeite.Cerca)) return t;
        Vector3 x=t.Basis.X, z=t.Basis.Z;
        float meia=a.Tipo==Enfeite.Cerca ? 1 : .5f, de=Cota(-x*meia), ate=Cota(x*meia);
        t.Origin.Y=(de+ate)/2;
        t.Basis.X=x with { Y=(ate-de)/(2*meia) };
        if (a.Tipo==Enfeite.Pedras) t.Basis.Z=z with { Y=Cota(z*meia)-Cota(-z*meia) };
        return t;
    }

    void AtualizarEnfeites(Fazenda fazenda)
    {
        var d=fazenda.Decoracao;
        correnteza.SetShaderParameter("tempo",(float)((fazenda.Tempo+fazenda.Fracao)%3600));
        if (enfeites==null || posto!=(d,d.Revisao)) Enfeitar(d);
        // Na chuva, o céu escurece e os lampiões acendem.
        float noite=clima.Molhado;
        vidroDoLampiao.EmissionEnergyMultiplier=.5f+2.2f*noite;
        if (noite>0 && lampioes.Count>0)
        {
            var olhar=Aerea is { Ativa: true } alto ? new Vector3(alto.Alvo.X,0,alto.Alvo.Y) : camera.Position;
            if (lampioes.Count>lamparinas.Length) lampioes.Sort((a,b)=>a.DistanceSquaredTo(olhar).CompareTo(b.DistanceSquaredTo(olhar)));
        }
        for (int i=0;i<lamparinas.Length;i++)
        {
            bool acesa=noite>0 && i<lampioes.Count;
            lamparinas[i].Visible=acesa;
            if (!acesa) continue;
            lamparinas[i].Position=lampioes[i];
            lamparinas[i].LightEnergy=1.2f*noite;
        }
    }

    // Um lote por enfeite em cada faixa da fazenda. A câmera descarta os que não vê.
    void Enfeitar(Decoracao d)
    {
        const float faixa=32;
        if (enfeites==null)
        {
            enfeites=Grupo(this,"Jardim");
            correnteza.SetShaderParameter("clara",new Color("f1fdff"));
            correnteza.SetShaderParameter("funda",new Color("58c3e0"));
            for (int i=0;i<lamparinas.Length;i++) lamparinas[i]=carpintaria.LuzLocal(this,default,5.5f,0);
        }
        posto=(d,d.Revisao);
        foreach (var antigo in enfeites.GetChildren()) antigo.Free();
        lampioes.Clear();
        // O lampião de amostra, ao lado da loja, também acende.
        lampioes.Add(AmostraDeLampiao+Vector3.Up*2.15f);
        Dictionary<(Enfeite,int),List<Transform3D>> canteiros=new();
        foreach (var a in d.Postos)
        {
            var chave=(a.Tipo,FloorToInt(a.Local.X/faixa));
            if (!canteiros.TryGetValue(chave,out var lugares)) canteiros[chave]=lugares=new();
            var lugar=Assentar(a);
            lugares.Add(lugar);
            if (a.Tipo==Enfeite.Lampiao) lampioes.Add(lugar.Origin+Vector3.Up*2.15f);
        }
        foreach (var ((tipo,_),lugares) in canteiros)
        {
            void Lote(Mesh malha,Material? tinta)
            {
                var lote=new MultiMesh { TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,Mesh=malha,InstanceCount=lugares.Count };
                for (int i=0;i<lugares.Count;i++) lote.SetInstanceTransform(i,lugares[i]);
                enfeites!.AddChild(new MultiMeshInstance3D { Name=tipo.ToString(),Multimesh=lote,MaterialOverride=tinta,
                    CastShadow=tipo==Enfeite.Pedras || tinta!=null && tinta!=ouro ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On });
            }
            var peca=Modelar(tipo);
            Lote(peca.Corpo,null);
            if (peca.Extra!=null) Lote(peca.Extra,peca.Tinta);
        }
    }

    // O modelo solto, de frente para +Z. A loja usa as miniaturas, e as fichas, as fotos.
    public Node3D ExporEnfeite(Node3D pai,Enfeite tipo,Material? material=null)
    {
        var g=Grupo(pai,"Enfeite",default,180);
        var peca=Modelar(tipo);
        void Parte(Mesh malha,Material? tinta) => g.AddChild(new MeshInstance3D { Mesh=malha,MaterialOverride=material ?? tinta,
            CastShadow=material==null ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off });
        Parte(peca.Corpo,null);
        if (peca.Extra!=null) Parte(peca.Extra,peca.Tinta);
        return g;
    }

    void LiberarEnfeites()
    {
        correnteza.Dispose();
        vidroDoLampiao.Dispose();
        ouro.Dispose();
        laje.Dispose();
    }
}
