using Godot;
using System.Collections.Generic;
using static Godot.Mathf;

namespace Gearberry;

// O que a tecla N constrói, na ordem das fichas e das páginas. As últimas seguem a ordem de Enfeite.
enum Peca { Estufa, Torre, Trigo, Silo, Perfuratriz, Draga, Forno, Montadora, Padaria, Galpao,
    Pedras, Cerca, Vaso, Banco, Lampiao, Arco, Chafariz, Estatua }

public sealed partial class DemoSolar
{
    // O que está na mira e por que ainda não pode ser construído.
    readonly record struct Esboco(Terreno Lugar,Lavoura? Campo,string? Erro);

    static readonly Peca[][] paginas = [[Peca.Estufa,Peca.Torre,Peca.Trigo,Peca.Silo],
        [Peca.Perfuratriz,Peca.Draga,Peca.Forno,Peca.Montadora,Peca.Padaria,Peca.Galpao],
        [Peca.Pedras,Peca.Cerca,Peca.Vaso,Peca.Banco,Peca.Lampiao,Peca.Arco,Peca.Chafariz,Peca.Estatua]];
    static readonly string[] nomesDasPaginas = ["Cultivo","Indústria","Enfeites"];
    readonly Node3D previa=new() { Name="PreviaEstufa",Visible=false };
    // Cada peça tem uma prévia ao ar livre e, se couber no galpão, outra para a vaga.
    readonly Dictionary<(Peca,bool),Node3D> previas=new();
    readonly MultiMeshInstance3D vagasLivres=new() { Name="Vagas",TopLevel=true,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off };
    (Industria? Dona,int Revisao) vagasDe;
    readonly Panel obra=new();
    readonly Label gradeObra=new();
    readonly Label situacaoObra=new() { Name="Situacao" }, custoObra=new(), pecasObra=new() { Name="Pecas" }, controleObra=new();
    readonly StandardMaterial3D contorno=new() { ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded };
    readonly StandardMaterial3D vidroObra=new() { ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
        Transparency=BaseMaterial3D.TransparencyEnum.Alpha,RenderPriority=1 };
    // O primeiro passe grava só a profundidade e o segundo pinta a superfície mais próxima.
    // Com um passe, as peças de trás somam cor e a prévia vira uma mancha.
    readonly ShaderMaterial corpoObra=new() { Shader=new() { Code="shader_type spatial;\nrender_mode unshaded,depth_draw_always,shadows_disabled;\nvoid fragment() { ALPHA = 0.0; }" } };
    readonly StandardMaterial3D tintaObra=new() { Transparency=BaseMaterial3D.TransparencyEnum.Alpha,RenderPriority=1,Roughness=1,EmissionEnabled=true,EmissionEnergyMultiplier=.22f };
    readonly Peca[] ultimas=[Peca.Estufa,Peca.Perfuratriz,Peca.Pedras];
    Peca peca;
    bool emSerie, encaixe=true;
    int rotacao;
    float ajusteDistancia;
    // Primeiro canto do campo e o canto de saída, quando o jogador escolhe um.
    Vector2I? esquina;
    int? canto;
    bool arrastando;
    (int,int) medida;

    static int Pagina(Peca p) => p<Peca.Perfuratriz ? 0 : p<Peca.Pedras ? 1 : 2;
    static Extrator? Maquina(Peca p) => p switch
    {
        Peca.Torre => Extrator.Torre,
        Peca.Silo => Extrator.Silo,
        Peca.Perfuratriz => Extrator.Perfuratriz,
        Peca.Draga => Extrator.Draga,
        Peca.Forno => Extrator.Forno,
        Peca.Montadora => Extrator.Montadora,
        Peca.Padaria => Extrator.Padaria,
        _ => null
    };
    static bool VaiNaVaga(Peca p) => Maquina(p) is {} tipo && MaquinaMina.CabeNoGalpao(tipo);
    // O campo e o galpão são grandes demais para posicionar da altura dos olhos.
    static bool SoDoAlto(Peca p) => p is Peca.Trigo or Peca.Galpao;
    static string Titulo(Peca p) => p switch
    {
        Peca.Torre => "Torre de cultivo",
        Peca.Trigo => "Campo de trigo",
        Peca.Silo => "Silo de trigo",
        Peca.Galpao => "Galpão de vidro",
        _ => Adereco(p) is {} tipo ? Nome(tipo) : p.ToString()
    };
    // Os materiais de uma obra. Um enfeite já foi pago na loja.
    static Receita Custo(Peca p) => p switch
    {
        Peca.Estufa => Inventario.Estufa,
        Peca.Galpao => Inventario.Galpao,
        Peca.Trigo => new Lavoura { Largura=Lavoura.Menor,Fundura=Lavoura.Menor }.Custo,
        _ => Inventario.Projeto(Maquina(p)!.Value).Instalacao
    };

    void MontarObra()
    {
        corpoObra.NextPass=tintaObra;
        exterior.AddChild(previa);
        previa.AddChild(vagasLivres);
        vagasLivres.MaterialOverride=new StandardMaterial3D { AlbedoColor=new("70ef9d66"),NoDepthTest=true,RenderPriority=1,
            ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,Transparency=BaseMaterial3D.TransparencyEnum.Alpha };
        vagasLivres.Multimesh=new() { TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,Mesh=new BoxMesh { Size=new(2.8f,.04f,2.04f) } };
        Painel(obra,"Posicionamento",884,134);
        Texto(obra,situacaoObra,18,7,620,33,21);
        Texto(obra,gradeObra,643,9,221,29,16,Verde,HorizontalAlignment.Right);
        Texto(obra,custoObra,18,40,846,26,16,Claro);
        Texto(obra,pecasObra,18,69,850,26,15,Verde);
        Texto(obra,controleObra,18,97,850,26,15,Ouro,texto:"R   Girar          Roda   Distância          J   Ir ao local          Clique / E   Confirmar          Esc   Cancelar");
        obra.Hide();
    }

    // --- Prévias ---

    Node3D Previa(Peca p,bool dentro)
    {
        if (previas.TryGetValue((p,dentro),out var pronta)) return pronta;
        Node3D nova;
        if (p==Peca.Estufa) nova=PreviaEstufa();
        else if (p==Peca.Trigo) nova=PreviaCampo();
        else if (Adereco(p) is {} tipo)
        {
            nova=exterior.ExporEnfeite(previa,tipo,corpoObra);
            // Exposto, o enfeite fica de frente para a câmera. No terreno, a frente segue o giro.
            nova.Rotation=default;
            var a=new Adorno(tipo,default).Planta;
            Contornar(nova,a.Largura,a.Fundura,.06f);
        }
        else if (p==Peca.Galpao)
        {
            nova=exterior.PreviaGalpao(previa,corpoObra,vidroObra);
            Contornar(nova,2*Galpao.MeiaLargura,2*Galpao.MeiaFundura,.2f);
            var g=new Galpao();
            Sinalizar(nova,[g.Entrada],g.Saida);
            Letreiro(nova,"PORTA",new(0,1.4f,-5.4f),"fff3d2");
        }
        else
        {
            var m=new MaquinaMina { Tipo=Maquina(p)!.Value };
            nova=exterior.PreviaMina(previa,m.Tipo,corpoObra,dentro);
            Contornar(nova,m.Planta.Largura,m.Planta.Fundura,.34f);
            // Dentro do galpão, quem atende a máquina é a ponte rolante.
            if (!dentro) Sinalizar(nova,m.Entradas,m.PortaSaida);
        }
        return previas[(p,dentro)]=nova;
    }

    // O tamanho na tela não muda com a distância.
    static Label3D Letreiro(Node3D pai,string texto,Vector3 p,string cor,int tamanho=40)
    {
        var placa=new Label3D { Text=texto,Position=p,FixedSize=true,FontSize=tamanho,PixelSize=.0003f,NoDepthTest=true,RenderPriority=4,OutlineRenderPriority=3,
            OutlineSize=14,OutlineModulate=new("14332f"),Modulate=new(cor),Billboard=BaseMaterial3D.BillboardModeEnum.Enabled };
        pai.AddChild(placa);
        return placa;
    }

    // Uma chapa e um nome no metro em que cada esteira encosta.
    void Sinalizar(Node3D pai,Junta[] entradas,Junta saida)
    {
        void Porta(Junta j,string nome,string cor)
        {
            pai.AddChild(new MeshInstance3D { Mesh=new BoxMesh { Size=new(.8f,.08f,.8f) },Position=new(j.X,.1f,j.Z),MaterialOverride=contorno,
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off });
            Letreiro(pai,nome,new(j.X,.9f,j.Z),cor);
        }
        foreach (var e in entradas) Porta(e,"ENTRADA","7df0cc");
        Porta(saida,"SAÍDA","ffd36b");
    }

    // Contorno da base, para conferir o espaço ocupado.
    void Contornar(Node3D pai,float largura,float fundura,float altura)
    {
        void Linha(Vector3 p,Vector3 tam) => pai.AddChild(new MeshInstance3D { Mesh=new BoxMesh { Size=tam },Position=p,MaterialOverride=contorno });
        foreach (int s in new[]{-1,1})
        {
            Linha(new(0,altura,s*fundura/2),new(largura+.06f,.07f,.07f));
            Linha(new(s*largura/2,altura,0),new(.07f,.07f,fundura+.06f));
        }
    }

    Node3D PreviaEstufa()
    {
        var modelo=new Node3D { Name="Estufa" };
        previa.AddChild(modelo);
        foreach(MeshInstance3D parte in exterior.GetNode<Node3D>("Estufa").FindChildren("*","MeshInstance3D",true,false))
        {
            bool vidro=parte.MaterialOverride is StandardMaterial3D material &&
                material.Transparency==BaseMaterial3D.TransparencyEnum.Alpha;
            modelo.AddChild(new MeshInstance3D { Mesh=parte.Mesh,Transform=parte.Transform,
                MaterialOverride=vidro ? vidroObra : contorno, CastShadow=GeometryInstance3D.ShadowCastingSetting.Off });
        }
        void Marca(Vector3 p,Vector3 tam,float giro=0)
        {
            var m=new MeshInstance3D { Mesh=new BoxMesh { Size=tam }, Position=p,MaterialOverride=contorno };
            m.RotateY(giro);
            modelo.AddChild(m);
        }
        foreach(int lado in new[]{-1,1})
        {
            Marca(new(2*lado,.09f,0),new(.08f,.08f,4.1f));
            Marca(new(0,.09f,2*lado),new(4.1f,.08f,.08f));
            Marca(new(.24f*lado,.12f,2.48f),new(.13f,.06f,.75f),lado*.76f);
        }
        modelo.AddChild(new MeshInstance3D { Position=SetorCultivo.Tanque+Vector3.Up*.9f,
            Mesh=new CylinderMesh { TopRadius=.34f,BottomRadius=.34f,Height=1.8f },MaterialOverride=contorno });
        Marca(new(0,.12f,2.76f),new(.14f,.06f,1.1f));
        var porta=HortaSolar.Placa(modelo,new(0,2.32f,2.15f));
        porta.Text="ENTRADA";
        porta.PixelSize=.003f;
        return modelo;
    }

    // Peças de um metro que esticam até o tamanho do campo.
    Node3D PreviaCampo()
    {
        var modelo=new Node3D { Name="Campo" };
        previa.AddChild(modelo);
        var cubo=new BoxMesh();
        void Parte(string nome,Material material) => modelo.AddChild(new MeshInstance3D { Name=nome,Mesh=cubo,MaterialOverride=material,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off });
        Parte("Chao",vidroObra);
        foreach (string lado in new[]{"Norte","Sul","Oeste","Leste","Saida"}) Parte(lado,contorno);
        Letreiro(modelo,"SAÍDA",default,"ffd36b").Name="PlacaSaida";
        Letreiro(modelo,"",default,"fff3d2",60).Name="Medida";
        return modelo;
    }

    static void Moldar(Node3D campo,Lavoura l)
    {
        float w=l.Largura, d=l.Fundura;
        void Por(string nome,Vector3 p,Vector3 tamanho)
        {
            var parte=campo.GetNode<Node3D>(nome);
            parte.Position=p;
            parte.Scale=tamanho;
        }
        Por("Chao",new(w/2,.08f,d/2),new(w,.06f,d));
        Por("Norte",new(w/2,.13f,0),new(w+.1f,.08f,.1f));
        Por("Sul",new(w/2,.13f,d),new(w+.1f,.08f,.1f));
        Por("Oeste",new(0,.13f,d/2),new(.1f,.08f,d));
        Por("Leste",new(w,.13f,d/2),new(.1f,.08f,d));
        var porta=new Vector3(l.Porta.X-l.X,.16f,l.Porta.Z-l.Z);
        Por("Saida",porta,new(1.1f,.12f,.7f));
        Por("PlacaSaida",porta+Vector3.Up*.9f,Vector3.One);
        Por("Medida",new(w/2,.5f,d/2),Vector3.One);
        campo.GetNode<Label3D>("Medida").Text=$"{l.Largura} × {l.Fundura} m";
    }

    // Vagas livres acesas enquanto a peça escolhida cabe no galpão.
    void AcenderVagas()
    {
        vagasLivres.Visible=VaiNaVaga(peca);
        var mina=Fazenda.Industria;
        if (!vagasLivres.Visible || vagasDe==(mina,mina.Revisao)) return;
        vagasDe=(mina,mina.Revisao);
        List<Transform3D> livres=[];
        foreach (var g in mina.Galpoes)
        {
            var dentro=mina.Dentro(g);
            for (int i=0;i<Galpao.Vagas;i++) if (dentro[i]==null) livres.Add(SetorCultivo.Transformar(g.Vaga(i)).Translated(Vector3.Up*.18f));
        }
        vagasLivres.Multimesh.InstanceCount=livres.Count;
        for (int i=0;i<livres.Count;i++) vagasLivres.Multimesh.SetInstanceTransform(i,livres[i]);
    }

    // --- Abrir e trocar de peça ---

    void Escolher(Peca nova)
    {
        peca=ultimas[Pagina(nova)]=nova;
        SoltarCanto();
    }

    void SoltarCanto()
    {
        esquina=null;
        canto=null;
        arrastando=false;
        fila=null;
        levantado=null;
    }

    // A pé, cada página abre em uma peça que se posiciona da altura dos olhos.
    static Peca DeOlho(Peca p) => SoDoAlto(p) ? paginas[Pagina(p)][0] : p;

    // A peça mais provável de cada lugar.
    void Planejar()
    {
        var d=Fazenda.Decoracao;
        // Quem estava enfeitando continua, enquanto houver o que colocar.
        bool enfeitando=Adereco(peca)!=null && d.Total>d.Postos.Count;
        if (vista.Ativa) Planejar(peca);
        // O pátio da feira fica fora da fazenda. De lá, só se enfeita de cima.
        else if (exterior.Foco==Passeio.Alvo.Loja || enfeitando && exterior.NaFeira) LevarEnfeites();
        else if (exterior.NoGalpao>0) Planejar(VaiNaVaga(peca) ? peca : Peca.Forno);
        else Planejar(enfeitando ? EnfeiteNaMao() : DeOlho(ultimas[exterior.VistaMina ? 1 : 0]));
    }

    void Planejar(Peca nova,bool serie=false)
    {
        if (vista.Ativa || SoDoAlto(nova)) { PlanejarDoAlto(nova,serie); return; }
        bool bancada=mochila.Visible;
        if (bancada) AbrirBolsa(false);
        sons.Sinal(Mistura.Abrir);
        if (torre.Visible) ExibirTorre(false);
        camada.Show();
        Escolher(nova);
        if (bancada || exterior.Dentro) IrAoLocal();
        previa.Visible=obra.Visible=true;
        emSerie=serie;
        ajusteDistancia=0;
        rotacao=DeFrente();
        duracaoAviso=0;
        AtualizarInterface();
        AtualizarObra();
    }

    // Vista de cima, a prévia segue o cursor e a obra continua aberta para a próxima construção.
    void PlanejarDoAlto(Peca nova,bool serie)
    {
        bool daGrade=Editando || voltarAGrade;
        sons.Sinal(Mistura.Aba);
        if (mochila.Visible) AbrirBolsa(false);
        if (quadro.Visible) AbrirFeira(false);
        if (vitrine.Visible) AbrirLoja(false);
        if (torre.Visible) ExibirTorre(false);
        FecharCamadas();
        Editando=false;
        voltarAGrade=daGrade;
        Sobrevoar();
        exterior.PainelAberto=previa.Visible=malha.Visible=true;
        var linhas=(ShaderMaterial)malha.MaterialOverride;
        linhas.SetShaderParameter("plano",0f);
        linhas.SetShaderParameter("elevacao",.05f);
        linhas.SetShaderParameter("mostrar_ocupado",false);
        emSerie=serie;
        encaixe=true;
        Escolher(nova);
        rotacao=DeFrente();
        duracaoAviso=0;
        Enquadrar();
        AtualizarInterface();
        AtualizarObra();
    }

    // Peças que se constroem no mesmo pedaço da fazenda dividem o enquadramento.
    int Zona() => peca switch
    {
        Peca.Estufa => 0,
        Peca.Perfuratriz or Peca.Draga => 1,
        Peca.Forno or Peca.Montadora => Fazenda.Industria.Galpoes.Count>0 ? 2 : 1,
        Peca.Padaria => Fazenda.Industria.Galpoes.Count>0 ? 2 : 3,
        >= Peca.Pedras => 4,
        _ => 3
    };

    // Continuar de onde a última construção parou é quase sempre o que se quer.
    Rect2 AreaDaObra()
    {
        var mina=Fazenda.Industria;
        static Rect2 Em(Area a,float folga) => new Rect2(a.X0,a.Z0,a.Largura,a.Fundura).Grow(folga);
        switch (Zona())
        {
            case 0:
                var t=Fazenda.Linha.Modulos.Count>0 ? Fazenda.Linha.Local(Fazenda.Linha.Modulos.Count-1) : new Terreno(-20,2,0);
                return new(Max(Campo.Oeste,t.X-17),Clamp(t.Z-10,Campo.Norte,Campo.Sul-20),30,20);
            case 1: return new(-19,5,16,13);
            case 2: return Em(mina.Galpoes[^1].Planta,3);
            // O primeiro enfeite costuma ficar no jardim, entre a casa e a porteira.
            case 4 when Fazenda.Decoracao.Postos is []: return new(-13,-1,26,18);
            case 4:
                var ultimo=Fazenda.Decoracao.Postos[^1].Local;
                return new(Clamp(ultimo.X-13,Campo.Oeste,Campo.Leste-26),Clamp(ultimo.Z-9,Campo.Norte,Campo.Sul-18),26,18);
        }
        (int Id,Area Planta) ultima=(0,default);
        void Ver(int id,Area planta) { if (id>ultima.Id) ultima=(id,planta); }
        foreach (var g in mina.Galpoes) Ver(g.Id,g.Planta);
        foreach (var l in mina.Lavouras) Ver(l.Id,l.Planta);
        foreach (var m in mina.Maquinas) if (m.Tipo is Extrator.Torre or Extrator.Silo) Ver(m.Id,m.Planta);
        // Sem nada ainda, o campo aberto entre o moinho e as primeiras estufas.
        if (ultima.Id==0) return new(-50,-24,35,27);
        var meio=Em(ultima.Planta,0).GetCenter();
        return new(Clamp(meio.X-18,Campo.Oeste,Campo.Leste-36),Clamp(meio.Y-14,Campo.Norte,Campo.Sul-28),36,28);
    }

    // A porta da estufa e as portas da máquina começam voltadas para quem olha.
    int DeFrente() => PosMod(RoundToInt((vista.Ativa ? vista.Rumo : exterior.OlharExterior.Rotation.Y)/(Pi/2))+(peca==Peca.Estufa ? 0 : 2),4);

    void IrAoLocal()
    {
        int zona=Zona();
        if (zona==1) exterior.Ir(16);
        else if (zona==2) exterior.IrAoGalpao(Fazenda.Industria.Galpoes[^1],true);
        else if (zona==4) exterior.Ir(1);
        else exterior.IrAoCampo();
    }

    // Esc fecha primeiro o que estiver aberto por cima do jogo.
    public bool CancelarObra()
    {
        if (comandos.Visible) { AbrirComandos(false); return true; }
        if (mochila.Visible) { AbrirBolsa(false); return true; }
        if (torre.Visible) { ExibirTorre(false); return true; }
        if (quadro.Visible) { AbrirFeira(false); return true; }
        if (vitrine.Visible) { AbrirLoja(false); return true; }
        if (previa.Visible && esquina!=null) { SoltarCanto(); AtualizarObra(); return true; }
        if (FecharCamada()) return true;
        if (!previa.Visible) return false;
        sons.Sinal(Mistura.Fechar);
        GuardarPrevia();
        return true;
    }

    void GuardarPrevia()
    {
        previa.Visible=false;
        exterior.Mirar(Fazenda,false);
        AtualizarInterface();
    }

    // Do alto, as obras soam sob o cursor. A pé, à frente do jogador.
    Vector3? LugarDaObra() => vista.Ativa && Apontado() is var p ? new(p.X,1,p.Y) : null;

    // --- Mira ---

    // Ponto do terreno sob o cursor ou à frente do jogador.
    Vector2 Apontado()
    {
        if (vista.Ativa) return vista.Chao(cursor,static v=>Campo.Altura(v.X,v.Y));
        var cam=exterior.OlharExterior;
        Vector3 frente=-cam.Basis.Z;
        float d=frente.Y<-.01f ? -cam.Position.Y/frente.Y : 10;
        var p=cam.Position+frente*Clamp(d+ajusteDistancia,3.5f,12);
        return new(p.X,p.Z);
    }

    Terreno AlvoObra()
    {
        var q=Apontado();
        // A pé dentro do galpão, a mira escolhe entre as vagas dele.
        var olho=exterior.OlharExterior.Position;
        if (!vista.Ativa && VaiNaVaga(peca) && Fazenda.Industria.Galpoes.Find(g=>g.Planta.Tem(olho.X,olho.Z))?.Planta is {} piso)
            q=new(Clamp(q.X,piso.X0+.1f,piso.X1-.1f),Clamp(q.Y,piso.Z0+.1f,piso.Z1-.1f));
        if (VaiNaVaga(peca) && Fazenda.Industria.VagaPerto(q.X,q.Y) is {} vaga) return vaga;
        float passo=Adereco(peca)!=null ? .5f : peca!=Peca.Estufa || encaixe && vista.Ativa ? 1 : .25f;
        if (!encaixe && !vista.Ativa && peca==Peca.Estufa) return new(q.X,q.Y,rotacao);
        return new(Round(q.X/passo)*passo,Round(q.Y/passo)*passo,rotacao);
    }

    // Do primeiro canto até o cursor, dentro das medidas que o pórtico alcança.
    Lavoura AlvoCampo()
    {
        static (int Inicio,int Tamanho) Faixa(int a,int b,int maior)
        {
            int n=Clamp(Abs(b-a),Lavoura.Menor,maior);
            return (b<a ? a-n : a,n);
        }
        var q=Apontado();
        Vector2I p=new(RoundToInt(q.X),RoundToInt(q.Y)), a=esquina ?? p;
        var (x,largura)=Faixa(a.X,p.X,Lavoura.MaiorLargura);
        var (z,fundura)=Faixa(a.Y,p.Y,Lavoura.MaiorFundura);
        var l=new Lavoura { X=x,Z=z,Largura=largura,Fundura=fundura };
        return l with { Canto=canto ?? Fazenda.Industria.MelhorCanto(l) };
    }

    bool NaVaga(Terreno t) => VaiNaVaga(peca) && Fazenda.Industria.VagaEm(t.X,t.Z)!=null;

    Esboco Esbocar()
    {
        if (Adereco(peca) is {} enfeite) return EsbocarEnfeite(enfeite);
        if (peca==Peca.Trigo)
        {
            var l=AlvoCampo();
            return new(new(l.X,l.Z,0),l,Fazenda.PodePlantar(l) ?? exterior.Obstaculo(l.Obra,true,campo:true));
        }
        var t=AlvoObra();
        string? erro=peca switch
        {
            Peca.Estufa => Fazenda.PodeExpandir(t),
            Peca.Galpao => Fazenda.PodeErguer(t),
            _ => Fazenda.PodeMontar(Maquina(peca)!.Value,t)
        } ?? ForaDaVista(t) ?? peca switch
        {
            Peca.Estufa => exterior.Obstaculo(t),
            Peca.Galpao => exterior.Obstaculo(new Galpao { Local=t }.Obra,true),
            _ => exterior.Obstaculo(new MaquinaMina { Tipo=Maquina(peca)!.Value,Local=t }.Obra,false,NaVaga(t))
        };
        return new(t,null,erro);
    }

    string? ForaDaVista(Terreno t)
    {
        if (vista.Ativa) return null;
        var cam=exterior.OlharExterior;
        var centro=new Vector3(t.X,1.2f,t.Z);
        return exterior.Dentro || cam.IsPositionBehind(centro) || !cam.GetViewport().GetVisibleRect().HasPoint(cam.UnprojectPosition(centro)) ?
            "Olhe para o terreno ou use J para ir ao campo." : null;
    }

    // O que o cursor aponta. As máquinas de dentro respondem antes do telhado de vidro.
    (string Nome,System.Func<string?> Acao,string? Antes)? SobCursor()
    {
        T? Mirado<T>(List<T> lista,System.Func<T,Area> area,System.Func<T,float> alto) where T : class
        {
            // Descer a mira encontra primeiro o que está mais perto da câmera.
            for (float h=7;h>=0;h-=.5f)
            {
                var q=vista.Chao(cursor,_=>h);
                foreach (var item in lista) if (alto(item)>=h && area(item).Tem(q.X,q.Y)) return item;
            }
            return null;
        }
        var mina=Fazenda.Industria;
        if (Mirado(mina.Maquinas,static m=>m.Planta,static m=>m.Tipo==Extrator.Torre ? 7 : m.Armazena ? 5 : 2) is {} maquina)
            return ($"{Nome(maquina.Tipo)} {maquina.Id}",()=>Fazenda.Desmontar(maquina.Id),null);
        if (Mirado(mina.Galpoes,static g=>g.Planta,static _=>3.5f) is {} galpao)
            return (NomeDoGalpao(galpao),()=>Fazenda.Demolir(galpao.Id),mina.Maquinas.Exists(m=>m.Galpao==galpao.Id) ? "Para desmontar, retire antes as máquinas de dentro" : null);
        if (Mirado(mina.Lavouras,static l=>l.Planta,static _=>1) is {} campo) return ("Campo de trigo",()=>Fazenda.Arrancar(campo.Id),null);
        return null;
    }

    void AtualizarObra()
    {
        SeguirFila();
        var e=Esbocar();
        bool dentro=NaVaga(e.Lugar);
        var modelo=Previa(peca,dentro);
        foreach (var outra in previas.Values) outra.Visible=outra==modelo;
        var enfeite=Adereco(peca);
        previa.Transform=enfeite is {} qual ? Passeio.Assentar(new(qual,e.Lugar)) :
            SetorCultivo.Transformar(e.Lugar).Translated(Vector3.Up*(Maquina(peca)==null ? 0 : Campo.Altura(e.Lugar.X,e.Lugar.Z)));
        if (e.Campo is {} l)
        {
            Moldar(modelo,l);
            // Cada metro que o campo ganha ou perde sob o cursor dá um toque.
            if (esquina!=null && (l.Largura,l.Fundura)!=medida) sons.Sinal(Mistura.Arrasto);
            medida=(l.Largura,l.Fundura);
        }
        AcenderVagas();
        var cor=new Color(e.Erro==null ? "70ef9d" : "ff705d");
        contorno.AlbedoColor=cor;
        vidroObra.AlbedoColor=new Color(cor,peca==Peca.Trigo ? .42f : peca==Peca.Galpao ? .1f : .23f);
        tintaObra.AlbedoColor=new Color(cor,.78f);
        tintaObra.Emission=cor;
        if (vista.Ativa)
        {
            ((ShaderMaterial)malha.MaterialOverride).SetShaderParameter("cursor",Apontado());
            MostrarObra(e);
            return;
        }
        string nome=Titulo(peca).ToLowerInvariant();
        gradeObra.Text=dentro ? "Vaga do galpão" : enfeite!=null ? "Encaixe de 50 cm" : peca!=Peca.Estufa ? "Encaixe de 1 m" : encaixe ? "X   Encaixe de 25 cm" : "X   Movimento livre";
        situacaoObra.Text=e.Erro ?? (dentro ? $"Vaga livre   ·   Construir {nome}" : emSerie ? "Terreno livre   ·   Construção em série" : $"Terreno livre   ·   {(enfeite==null ? "Construir" : "Colocar")} {nome}");
        situacaoObra.AddThemeColorOverride("font_color",cor);
        string lista="", virar=$"Q   {nomesDasPaginas[Seguinte(peca)]}";
        if (enfeite is {} tipo)
        {
            var d=Fazenda.Decoracao;
            if (e.Erro!=null && EnfeiteMirado()!=null) situacaoObra.Text+="     Del   Guardar no estoque";
            custoObra.Text=$"Estoque   {d.Quantidade(tipo)}          No terreno   {d.NoTerreno(tipo)}          O   Loja da feira, {Adorno.Preco(tipo)} créditos cada";
            foreach (var item in Decoracao.Catalogo) lista+=$"{(int)item+1}   {Curto(De(item))}     ";
            pecasObra.Text=lista+virar;
            return;
        }
        var custo=Custo(peca).Entradas;
        string estoque="";
        foreach (var item in custo) estoque+=(estoque=="" ? "" : ", ")+Quantos(Fazenda.Bolsa.Quantidade(item.Tipo),item.Tipo);
        custoObra.Text=$"Custo   {Lista(custo)}          Estoque   {estoque}";
        for (int i=0;i<paginas[Pagina(peca)].Length;i++) lista+=$"{i+1}   {Titulo(paginas[Pagina(peca)][i])}       ";
        pecasObra.Text=lista+virar;
    }

    // --- Barra de fichas ---

    readonly List<(Peca Qual,Button Botao,Label Extra)> obras=new();
    readonly Button[] abasDeObra=[new(),new(),new()];
    const int LarguraAba=98, FaixaDeFichas=541;

    void MontarBarraObras()
    {
        var barra=new Panel();
        Painel(barra,"BarraObras",9+LarguraAba+7+FaixaDeFichas+9,104);
        barras.Add((barra,null,true));
        string[] figuras=["cultivo","industria","enfeites"];
        for (int i=0;i<paginas.Length;i++)
        {
            int qual=i;
            abasDeObra[i].ToggleMode=true;
            Botao(barra,abasDeObra[i],"Pagina"+i,nomesDasPaginas[i],9,8+i*30,LarguraAba,28,()=>{ Trocar(ultimas[qual]); AtualizarObra(); },14);
            Ilustrar(abasDeObra[i],figuras[i],"Q",LarguraAba);
        }
        for (int pagina=0;pagina<paginas.Length;pagina++)
        {
            int n=paginas[pagina].Length, largura=(FaixaDeFichas-5*(n-1))/n;
            for (int i=0;i<n;i++)
            {
                var qual=paginas[pagina][i];
                int numero=i;
                var (tamanho,altura)=qual switch
                {
                    Peca.Estufa => (2.5f,.62f), Peca.Torre => (4.9f,.72f), Peca.Silo => (4f,.66f), Peca.Trigo => (4.4f,.2f), Peca.Galpao => (8.8f,.2f), _ => (1.75f,.62f)
                };
                var foto=Adereco(qual) is {} enfeite ? Foto(enfeite,1.22f) : Retrato(p=>
                {
                    if (qual==Peca.Estufa) exterior.ExporEstufa(p);
                    else if (qual==Peca.Trigo) exterior.ExporCampo(p);
                    else if (qual==Peca.Galpao) exterior.ExporGalpao(p);
                    else exterior.ExporMaquina(p,Maquina(qual)!.Value);
                },tamanho,altura);
                var botao=new Button { ToggleMode=true };
                string nome=largura>110 ? Titulo(qual) : Curto(qual);
                obras.Add((qual,botao,Ficha(barra,botao,i,"Obra"+qual,$"{i+1}",nome,foto,()=>TeclaObra(Key.Key1+numero),largura,9+LarguraAba+7)));
            }
        }
    }

    // Nas fichas estreitas só cabe a primeira palavra.
    static string Curto(Peca p) => Titulo(p).Split(' ')[0];
    // A página para onde a tecla Q leva.
    static int Seguinte(Peca p) => (Pagina(p)+1)%paginas.Length;

    // Quantas peças o inventário paga, ou o que impede a construção. De um enfeite, o estoque ou o preço na loja.
    (string Texto,bool Falta) AoAlcance(Peca p)
    {
        if (Adereco(p) is {} tipo)
            return Fazenda.Decoracao.Quantidade(tipo) is > 0 and var tem ? ($"tem {tem}",false) : ($"{Adorno.Preco(tipo)} cr",Fazenda.Creditos<Adorno.Preco(tipo));
        int lotes=Fazenda.Bolsa.Lotes(Custo(p));
        if (lotes==0) return ("sem material",true);
        if (p==Peca.Trigo) return ($"até {Min(8*Fazenda.Bolsa.Quantidade(Insumo.Tabua),Lavoura.MaiorLargura*Lavoura.MaiorFundura)} m²",false);
        if (p==Peca.Padaria && Fazenda.Industria.Galpoes.Count==0) return ("pede galpão",true);
        return ($"dá para {lotes}",false);
    }

    void MostrarObra(Esboco e)
    {
        int pagina=Pagina(peca);
        for (int i=0;i<abasDeObra.Length;i++)
        {
            abasDeObra[i].SetPressedNoSignal(i==pagina);
            // A tecla aparece só na aba para onde ela leva.
            abasDeObra[i].GetNode<Label>("Atalho").Visible=i==Seguinte(peca);
        }
        foreach (var (qual,botao,extra) in obras)
        {
            botao.Visible=Pagina(qual)==pagina;
            if (!botao.Visible) continue;
            var (texto,falta)=AoAlcance(qual);
            extra.Text=texto;
            extra.AddThemeColorOverride("font_color",new Color(falta ? qual==peca ? "a33a20" : Coral : qual==peca ? "153b32" : Ouro));
            Destacar(botao,qual==peca);
        }
        if (duracaoAviso>0) return;
        // Em qualquer página, um enfeite no caminho da obra pode ser guardado com Del.
        if (Adereco(peca)==null && e.Erro!=null && esquina==null && EnfeiteMirado() is {} posto) { Dizer($"{Nome(posto.Tipo)}   •   Del   Guardar no estoque"); return; }
        if (Adereco(peca) is {} enfeite && (e.Erro==null || EnfeiteMirado()!=null || SobCursor()==null)) { Dizer(DicaDoEnfeite(enfeite,e),e.Erro!=null); return; }
        if (e.Erro!=null && esquina==null && SobCursor() is {} alvo) { Dizer($"{alvo.Nome}   •   {alvo.Antes ?? "Del   Desmontar e recuperar tudo"}"); return; }
        string custo=Lista((e.Campo?.Custo ?? Custo(peca)).Entradas);
        Dizer(e.Erro ?? (e.Campo is {} l ? esquina==null ? $"{Titulo(peca)}: 1 tábua a cada 8 m² e 4 de ferro.   •   Clique em um canto e arraste até o outro" :
            $"{custo}.   •   {l.Graos} trigos por colheita   •   Solte ou clique para plantar   •   R muda a saída" :
            NaVaga(e.Lugar) ? $"{Titulo(peca)}: {custo}.   •   Clique para montar nesta vaga" :
            $"{Titulo(peca)}: {custo}.   •   Clique para construir   •   R gira a {(peca is Peca.Estufa or Peca.Galpao ? "porta" : "saída")}"),e.Erro!=null);
    }

    // --- Construir e desmontar ---

    // Aperta em um canto e solta no outro. Um clique sem arrastar deixa o campo aberto até o segundo clique.
    void PressionarObra()
    {
        if (Adereco(peca) is {} enfeite) { PressionarEnfeite(enfeite); return; }
        if (peca!=Peca.Trigo || esquina!=null) { ConfirmarObra(); return; }
        var q=Apontado();
        esquina=new(RoundToInt(q.X),RoundToInt(q.Y));
        arrastando=true;
        sons.Sinal(Mistura.Toque);
        duracaoAviso=0;
        AtualizarObra();
    }

    void SoltarObra()
    {
        if (Adereco(peca) is {} enfeite) { SoltarEnfeite(enfeite); return; }
        if (!arrastando || esquina is not {} a) return;
        arrastando=false;
        var q=Apontado();
        if (Max(Abs(q.X-a.X),Abs(q.Y-a.Y))<2) return;
        if (Esbocar().Erro is not {} erro) { ConfirmarObra(); return; }
        // O gesto termina aqui. O próximo clique começa outro campo.
        SoltarCanto();
        Recusar(erro);
        AtualizarObra();
    }

    void ConfirmarObra()
    {
        var e=Esbocar();
        if (Adereco(peca) is {} enfeite) { Colocar(enfeite,e); return; }
        string? recusa=e.Erro ?? peca switch
        {
            Peca.Estufa => Fazenda.Expandir(e.Lugar),
            Peca.Galpao => Fazenda.Erguer(e.Lugar),
            Peca.Trigo => Fazenda.Plantar(e.Campo!),
            _ => Fazenda.Montar(Maquina(peca)!.Value,e.Lugar)
        };
        if (recusa!=null) { sons.Sinal(Mistura.Recusa); AtualizarObra(); return; }
        sons.Agir(peca switch { Peca.Estufa or Peca.Galpao => Mistura.ConstruirGrande, Peca.Trigo => Mistura.Plantar, _ => Mistura.Construir },
            vista.Ativa ? new(e.Lugar.X,1,e.Lugar.Z) : null);
        SoltarCanto();
        exterior.AtualizarColeta(Fazenda,vista.Ativa);
        bool alto=vista.Ativa;
        string feito;
        if (peca==Peca.Estufa) feito=$"Estufa {Fazenda.Linha.Total} construída.   "+(alto ? "•   P   Água     V   Coleta" : "P   Tubos     V   Esteiras     J   Visitar");
        else if (peca==Peca.Galpao) feito="Galpão no lugar.   •   Escolha uma máquina e clique em uma vaga acesa";
        else if (peca==Peca.Trigo) feito="Campo plantado.   •   L   Levar o trigo ao moinho";
        else
        {
            var nova=Fazenda.Industria.Maquinas[^1];
            string nome=$"{Nome(nova.Tipo)} {nova.Id}";
            feito=nova.Galpao>0 ? $"{nome} na vaga. A ponte rolante leva e traz os itens."+(alto ? "" : "     N   Construir outra") :
                alto ? $"{nome} no lugar.   •   L   Ligar as esteiras" : $"{nome} no lugar.   L   Ligar esteiras     E   Carregar à mão     N   Construir outra";
        }
        if (alto) { AtualizarInterface(); Avisar(feito); AtualizarObra(); return; }
        if (emSerie && Possiveis>0) { AtualizarObra(); return; }
        GuardarPrevia();
        Avisar(feito,5);
    }

    void Trocar(Peca nova)
    {
        sons.Sinal(Mistura.Aba);
        int zona=Zona(), pagina=Pagina(peca);
        bool girar=(peca==Peca.Estufa)!=(nova==Peca.Estufa);
        emSerie=false;
        duracaoAviso=0;
        if (!vista.Ativa && SoDoAlto(nova)) { obra.Visible=false; PlanejarDoAlto(nova,false); return; }
        Escolher(nova);
        if (girar) rotacao=DeFrente();
        // Quem já escolheu um lugar com a câmera continua nele.
        if (vista.Ativa && zona!=Zona() && !vista.Solta) Enquadrar();
        // O selo do alto conta o que há em cada página.
        if (pagina!=Pagina(nova)) AtualizarInterface();
    }

    bool TeclaObra(Key tecla)
    {
        if (tecla==Key.R) sons.Sinal(Mistura.Girar);
        else if (tecla is Key.X or Key.J) sons.Sinal(Mistura.Toque);
        switch(tecla)
        {
            case Key.X when peca==Peca.Estufa: encaixe=!encaixe; break;
            case Key.R when peca==Peca.Trigo: canto=(AlvoCampo().Canto+1)%4; break;
            case Key.R: rotacao=(rotacao+1)%4; break;
            case Key.Q:
                var outra=ultimas[Seguinte(peca)];
                Trocar(vista.Ativa ? outra : DeOlho(outra));
                break;
            case Key.O when vista.Ativa || Adereco(peca)!=null: VisitarLoja(); return true;
            case Key.J when vista.Ativa: Enquadrar(); break;
            case Key.J: IrAoLocal(); ajusteDistancia=0; rotacao=peca==Peca.Estufa ? 1 : DeFrente(); break;
            case >= Key.Key1 and <= Key.Key9 when tecla-Key.Key1<paginas[Pagina(peca)].Length: Trocar(paginas[Pagina(peca)][tecla-Key.Key1]); break;
            case Key.Delete: case Key.Backspace:
                bool enfeitando=Adereco(peca)!=null;
                if (!vista.Ativa && !enfeitando) return true;
                if (EnfeiteMirado() is {} posto) Guardar(posto);
                else if (vista.Ativa && SobCursor() is {} alvo) Retirar(alvo.Nome,alvo.Acao);
                else Recusar(enfeitando ? "Aponte para o enfeite que deseja guardar." : "Aponte para a construção que deseja desmontar.");
                break;
            case Key.E: case Key.Enter: ConfirmarObra(); return true;
            case Key.N: SoltarCanto(); CancelarObra(); return true;
            case Key.Escape: return false;
            default: return true;
        }
        if (previa.Visible) AtualizarObra();
        return true;
    }
}
