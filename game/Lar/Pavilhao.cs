using Godot;
using System.Collections.Generic;
using static Godot.Mathf;
using static Gearberry.Oficina;

namespace Gearberry;

// O galpão visto de fora e por dentro. As regras das vagas e da ponte rolante ficam em Galpao.cs.
public partial class Passeio
{
    // Referencial do prédio: a frente aponta para −Z, com a entrada das esteiras em +X.
    const float ParedeX=8.8f, ParedeZ=4.8f, MeioVao=2.93f, Beiral=3.5f, Cumeeira=5.1f;
    const float GanchoAlto=2.95f, GanchoBaixo=1.2f, Bandeja=.47f, Balcao=.66f;

    sealed record Predio(Node3D Base,Node3D Viga,Node3D Carro,Node3D Cabo,Node3D Gancho,Node3D Caixote,Label3D Placa)
    {
        public float Altura { get; set; } = GanchoAlto;
    }

    readonly Molde molde = new();
    readonly Dictionary<int,Predio> predios = new();
    ArrayMesh? malhaGalpao;
    // Itens parados nos balcões, nas bandejas e no caixote. As esteiras os desenham junto com a carga delas.
    readonly List<(Insumo Tipo,Transform3D Lugar)> vitrine = new();
    public System.Action<Fazenda,List<(Insumo Tipo,Transform3D Lugar)>>? ExporMesa { get; set; }
    double ultimoInstante;

    ArrayMesh MalhaDoGalpao()
    {
        if (malhaGalpao!=null) return malhaGalpao;
        var g=new Node3D();
        DesenharGalpao(g);
        return malhaGalpao=molde.Fundir(g);
    }

    void DesenharGalpao(Node3D g)
    {
        var c=carpintaria;
        const string verde="287768", vidro="dffafa12", tabua="995c34";
        c.Caixa(g,new(0,-.17f,0),new(18,.58f,10),"b9a988");
        for (int i=0;i<11;i++)
        for (int j=0;j<6;j++)
            c.Caixa(g,new(-8+i*1.6f,.125f,-4+j*1.6f),new(1.54f,.03f,1.54f),(i+j)%2==0 ? "e4d8ba" : "d8caa8");
        // Cada vaga aparece pintada no piso.
        for (int i=0;i<Galpao.Vagas;i++)
        {
            var (x,z)=Galpao.Lugar(i);
            foreach (int s in new[]{-1,1})
            {
                c.Caixa(g,new(x,.146f,z+s*1.02f),new(2.86f,.02f,.07f),"e88c43");
                c.Caixa(g,new(x+s*1.4f,.146f,z),new(.07f,.02f,2.1f),"e88c43");
            }
        }
        for (int i=0;i<7;i++)
        {
            float x=-ParedeX+i*ParedeX/3;
            foreach (int s in new[]{-1,1})
            {
                bool porta=s<0 && i is >=2 and <=4;
                if (!porta) c.Haste(g,new(x,.1f,s*ParedeZ),new(x,Beiral,s*ParedeZ),.17f,verde);
                else if (i==3) c.Haste(g,new(x,2.7f,s*ParedeZ),new(x,Beiral,s*ParedeZ),.13f,verde);
                c.Haste(g,new(x,Beiral,s*ParedeZ),new(x,Cumeeira,0),.13f,verde);
            }
        }
        foreach (int s in new[]{-1,1})
        {
            c.Haste(g,new(-ParedeX,Beiral,s*ParedeZ),new(ParedeX,Beiral,s*ParedeZ),.16f,verde);
            c.Haste(g,new(s*ParedeX,Beiral,-ParedeZ),new(s*ParedeX,Beiral,ParedeZ),.16f,verde);
            c.Haste(g,new(s*ParedeX,1.05f,-ParedeZ),new(s*ParedeX,1.05f,ParedeZ),.08f,verde);
            // Batente de madeira, com as pontas do telhado apoiadas nele.
            c.Caixa(g,new(s*MeioVao,Beiral/2+.05f,-ParedeZ),new(.26f,Beiral-.1f,.26f),tabua);
            c.Haste(g,new(s*MeioVao,1.05f,-ParedeZ),new(s*ParedeX,1.05f,-ParedeZ),.08f,verde);
            float meio=(MeioVao+ParedeX)/2;
            molde.Vidro(g,new(s*meio,Beiral/2,-ParedeZ),new(ParedeX-MeioVao,Beiral,.03f),vidro);
            molde.Vidro(g,new(s*ParedeX,Beiral/2,0),new(.03f,Beiral,2*ParedeZ),vidro);
            float inclinada=new Vector2(ParedeZ,Cumeeira-Beiral).Length();
            molde.Vidro(g,new(0,(Beiral+Cumeeira)/2,s*ParedeZ/2),new(2*ParedeX,.03f,inclinada),vidro).RotateX(s*Atan2(Cumeeira-Beiral,ParedeZ));
            // Trilhos da ponte, apoiados nas colunas.
            c.Caixa(g,new(0,3.08f,s*4.5f),new(17.3f,.17f,.15f),"5b6a72");
        }
        c.Haste(g,new(-ParedeX,1.05f,ParedeZ),new(ParedeX,1.05f,ParedeZ),.08f,verde);
        molde.Vidro(g,new(0,Beiral/2,ParedeZ),new(2*ParedeX,Beiral,.03f),vidro);
        molde.Vidro(g,new(0,(2.8f+Beiral)/2,-ParedeZ),new(2*MeioVao,Beiral-2.8f,.03f),vidro);
        c.Caixa(g,new(0,2.72f,-ParedeZ),new(2*MeioVao+.5f,.25f,.3f),tabua);
        c.Caixa(g,new(0,Cumeeira+.05f,0),new(2*ParedeX+.4f,.2f,.36f),"e07a35");
        // As luminárias ficam acima da ponte rolante.
        foreach (float x in new[]{-6.2f,-2.1f,2.1f,6.2f})
        {
            c.Haste(g,new(x,4.25f,0),new(x,Cumeeira,0),.05f,Ferro);
            c.Cilindro(g,new(x,4.18f,0),.34f,.16f,"ce904a");
            c.Cilindro(g,new(x,4.06f,0),.7f,.09f,"ce904a");
            c.Elipsoide(g,new(x,3.99f,0),new(.36f,.24f,.36f),"lfff0b8");
        }
        // Portas das esteiras, mesa de roletes e balcão. Verde recebe e amarelo entrega.
        foreach (int s in new[]{-1,1})
        {
            string cor=s>0 ? "43c5a4" : "ffb732";
            foreach (int k in new[]{-1,1}) c.Caixa(g,new(s*7+k*.44f,.72f,-ParedeZ),new(.11f,.86f,.34f),cor);
            c.Caixa(g,new(s*7,1.19f,-ParedeZ),new(1.02f,.13f,.38f),cor);
            c.Caixa(g,new(s*7,.52f,-4.82f),new(.66f,.1f,1.7f),"3f4753");
            foreach (int k in new[]{-1,1}) c.Caixa(g,new(s*7+k*.36f,.55f,-4.82f),new(.07f,.17f,1.7f),verde);
            for (int k=0;k<8;k++) c.Haste(g,new(s*7-.31f,.58f,-5.55f+k*.21f),new(s*7+.31f,.58f,-5.55f+k*.21f),.08f,"a5b2ba");
            foreach (float z in new[]{-5.4f,-4.3f}) c.Caixa(g,new(s*7,.2f,z),new(.5f,.62f,.1f),"1f5a50");
            c.Caixa(g,new(s*7,.36f,-3.3f),new(1.66f,.5f,1.12f),verde);
            c.Caixa(g,new(s*7,Balcao-.05f,-3.3f),new(1.86f,.1f,1.3f),"c58a52");
            foreach (int k in new[]{-1,0,1}) c.Caixa(g,new(s*7+k*.52f,.36f,-2.73f),new(.42f,.34f,.04f),cor);
            for (int i=0;i<vasos.Length;i++) c.Vaso(g,new(s*vasos[i].X,.13f,vasos[i].Y),vasos[i].Z,i==1 ? "a95a3c" : "bb6846");
        }
    }

    Predio ErguerPredio(Galpao g)
    {
        var c=carpintaria;
        var raiz=Grupo(this,$"Galpao{g.Id}");
        raiz.Transform=SetorCultivo.Transformar(g.Local);
        raiz.AddChild(new MeshInstance3D { Name="Predio",Mesh=MalhaDoGalpao() });
        var viga=Grupo(raiz,"Ponte");
        foreach (int s in new[]{-1,1})
        {
            c.Caixa(viga,new(s*.27f,3.32f,0),new(.13f,.24f,9.1f),"ffb732");
            c.Caixa(viga,new(0,3.24f,s*4.5f),new(1,.16f,.24f),"276558");
        }
        var carro=Grupo(viga,"Carro");
        c.Caixa(carro,new(0,3.51f,0),new(.82f,.15f,.66f),"276558");
        c.Haste(carro,new(-.28f,3.66f,0),new(.28f,3.66f,0),.24f,"5b6a72");
        var cabo=c.Cilindro(carro,default,.045f,1,Ferro);
        var gancho=Grupo(carro,"Gancho");
        c.Caixa(gancho,new(0,.08f,0),new(.32f,.2f,.22f),"ffb732");
        c.Cilindro(gancho,new(0,-.06f,0),.09f,.16f,Ferro);
        var caixote=Grupo(gancho,"Caixote");
        c.Caixa(caixote,new(0,-.57f,0),new(.7f,.05f,.7f),Madeira);
        foreach (int s in new[]{-1,1})
        {
            c.Caixa(caixote,new(s*.33f,-.45f,0),new(.05f,.28f,.7f),"c58a52");
            c.Caixa(caixote,new(0,-.45f,s*.33f),new(.7f,.28f,.05f),"c58a52");
            foreach (int k in new[]{-1,1}) c.Haste(caixote,new(0,-.08f,0),new(s*.32f,-.31f,k*.32f),.025f,Ferro);
        }
        var placa=HortaSolar.Placa(raiz,new(0,3.08f,-ParedeZ-.25f));
        placa.PixelSize=.0042f;
        return new(raiz,viga,carro,cabo,gancho,caixote,placa);
    }

    // Onde o gancho desce. Nas máquinas, a bandeja de entrada e a de saída ficam viradas para o corredor.
    static Vector2 Descida(int parada,bool busca)
    {
        var (x,z)=Galpao.Lugar(parada);
        if (parada>=Galpao.Vagas) return new(x,z);
        int lado=z>0 ? 1 : -1;
        return new(x+lado*(busca ? -.62f : .62f),z-lado*1.02f);
    }

    // Lugar do gancho no instante contínuo da viagem e se ele está embaixo.
    static (Vector2 Lugar,bool Embaixo) Guiar(Galpao g,double adiante)
    {
        if (g.Ponte is not {} v) return (Descida(g.Parada,false),false);
        double t=v.Tempo+adiante;
        static Vector2 Entre(int de,int para,Vector2 a,Vector2 b,double t)
        {
            var (x0,z0)=Galpao.Lugar(de);
            var (x1,z1)=Galpao.Lugar(para);
            float todo=(float)Galpao.Percurso(de,para);
            float Parte(float d) => todo<=0 ? 1 : SmoothStep(0,1,Clamp((float)t/(d>0 ? d : todo),0,1));
            return new(Lerp(a.X,b.X,Parte(Abs(x1-x0)/Galpao.Trilho)),Lerp(a.Y,b.Y,Parte(Abs(z1-z0)/Galpao.Carrinho)));
        }
        double ida=Galpao.Percurso(v.Inicio,v.De), volta=Galpao.Percurso(v.De,v.Para);
        if (t<v.Busca) return (Entre(v.Inicio,v.De,Descida(v.Inicio,false),Descida(v.De,true),t),t>=ida-.15);
        t-=v.Busca;
        return (Entre(v.De,v.Para,Descida(v.De,true),Descida(v.Para,false),t),t>=volta-.15);
    }

    void AtualizarGalpoes(Fazenda fazenda)
    {
        var mina=fazenda.Industria;
        double agora=fazenda.Tempo+fazenda.Fracao;
        // A subida e a descida do gancho seguem o relógio da fazenda, inclusive na pausa.
        float passo=(float)Mathf.Clamp(agora-ultimoInstante,0,1)*fazenda.Bolsa.Ritmo;
        ultimoInstante=agora;
        foreach (var (id,p) in predios)
        {
            if (donaMina==mina && mina.GalpaoPorId(id)!=null) continue;
            p.Base.QueueFree();
            predios.Remove(id);
        }
        for (int ordem=0;ordem<mina.Galpoes.Count;ordem++)
        {
            var g=mina.Galpoes[ordem];
            if (!predios.TryGetValue(g.Id,out var p)) predios[g.Id]=p=ErguerPredio(g);
            var dentro=mina.Dentro(g);
            int livres=System.Array.FindAll(dentro,static m=>m==null).Length;
            p.Placa.Text=$"GALPÃO {ordem+1}"+(livres==0 ? "" : $"   ·   {livres} {(livres==1 ? "vaga livre" : "vagas livres")}");
            var (lugar,embaixo)=Guiar(g,fazenda.Fracao*fazenda.Bolsa.Ritmo);
            p.Altura=MoveToward(p.Altura,embaixo ? GanchoBaixo : GanchoAlto,passo*7);
            p.Viga.Position=new(lugar.X,0,0);
            p.Carro.Position=new(0,0,lugar.Y);
            p.Gancho.Position=new(0,p.Altura,0);
            float cabo=3.55f-p.Altura;
            p.Cabo.Position=new(0,3.55f-cabo/2,0);
            p.Cabo.Scale=new(.045f,cabo,.045f);
            var carga=g.Ponte is { Carga: >0 } v ? v : null;
            p.Caixote.Visible=carga!=null;
            var raiz=p.Base.Transform;
            if (carga!=null) Expor(raiz*new Transform3D(Basis.Identity,new(lugar.X,p.Altura-.54f,lugar.Y)),carga.Tipo,(carga.Carga+1)/2,.15f,.15f,.62f);
            // Um item no balcão para cada quatro guardados.
            var fila=new int[2];
            foreach (var (tipo,n) in g.Estoque)
            {
                int lado=Galpao.Balcao(dentro,tipo)==Galpao.Chegada ? 1 : 0;
                for (int k=0;k<(n+3)/4 && fila[lado]<12;k++)
                {
                    int i=fila[lado]++;
                    vitrine.Add((tipo,raiz*new Transform3D(Basis.FromScale(Vector3.One*.82f),
                        new((lado==1 ? 7 : -7)-.66f+.44f*(i%4),Balcao,-3.7f+.4f*(i/4)))));
                }
            }
            foreach (var m in dentro)
            {
                if (m==null) continue;
                var posto=SetorCultivo.Transformar(m.Local);
                Expor(posto*new Transform3D(Basis.Identity,new(-.62f,Bandeja,-1.02f)),m.Produto.Tipo,(4*m.Saida+m.LimiteSaida-1)/m.LimiteSaida,.15f,.12f,.62f);
                int k=0;
                foreach (var item in m.Lote.Entradas)
                    for (int n=(2*m.Guardado(item.Tipo)+m.Limite(item.Tipo)-1)/m.Limite(item.Tipo);n>0;n--,k++)
                        vitrine.Add((item.Tipo,posto*new Transform3D(Basis.FromScale(Vector3.One*.62f),new(.62f+(k%2-.5f)*.3f,Bandeja,-1.02f+(k/2-.5f)*.24f))));
            }
        }
    }

    // Até quatro itens lado a lado.
    void Expor(Transform3D onde,Insumo tipo,int n,float dx,float dz,float escala)
    {
        for (int i=0;i<Min(n,4);i++)
            vitrine.Add((tipo,onde*new Transform3D(Basis.FromScale(Vector3.One*escala),new((i%2*2-1)*dx,0,(i/2*2-1)*dz))));
    }

    // Lugar e escala dos vasos de cada metade do galpão.
    static readonly Vector3[] vasos = [new(8.2f,.4f,1.35f),new(8.1f,4.1f,1.5f),new(3.5f,-4.3f,1.2f)];

    // Paredes, balcões, vasos e o vão por onde se entra.
    static bool LivreGalpao(Galpao g,Vector2 p)
    {
        if (!g.Planta.Tem(p.X,p.Y,.7f)) return true;
        var q=SetorCultivo.Transformar(g.Local).AffineInverse()*new Vector3(p.X,0,p.Y);
        float x=Abs(q.X);
        const float folga=.32f;
        if (Abs(x-ParedeX)<folga && Abs(q.Z)<ParedeZ+folga) return false;
        if (Abs(Abs(q.Z)-ParedeZ)<folga && x<ParedeX+folga && !(q.Z<0 && x<MeioVao-.38f)) return false;
        foreach (var v in vasos) if (new Vector2(x-v.X,q.Z-v.Y).Length()<.17f*v.Z+.24f) return false;
        // Balcão com a mesa de roletes, que também sai um pouco para fora.
        return !(Abs(x-7)<1.15f && q.Z is > -4.2f and < -2.45f) && !(Abs(x-7)<.62f && q.Z is > -5.9f and < -4);
    }

    public void ExporGalpao(Node3D pai) => pai.AddChild(new MeshInstance3D { Mesh=MalhaDoGalpao() });

    // Prévia com a estrutura em uma cor e o vidro em outra, mais clara.
    public Node3D PreviaGalpao(Node3D pai,Material corpo,Material vidro)
    {
        var g=Grupo(pai,"Galpao");
        var m=new MeshInstance3D { Mesh=MalhaDoGalpao(),CastShadow=GeometryInstance3D.ShadowCastingSetting.Off };
        int ultima=m.Mesh.GetSurfaceCount()-1;
        for (int i=0;i<=ultima;i++) m.SetSurfaceOverrideMaterial(i,i==ultima ? vidro : corpo);
        g.AddChild(m);
        return g;
    }
}
