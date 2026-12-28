using Godot;

namespace Gearberry;

// A loja aberta: uma ficha por enfeite, com o preço, o que o jogador já tem e os botões de comprar e devolver.
public sealed partial class DemoSolar
{
    const int PorLote=5;
    readonly Panel vitrine=new();
    readonly Label saldoLoja=new(), dicaLoja=new();
    readonly (Label Preco,Label Posse,Button Comprar,Button Devolver)[] artigos=new (Label,Label,Button,Button)[Decoracao.Catalogo.Length];

    static string Nome(Enfeite tipo) => tipo switch
    {
        Enfeite.Pedras => "Pedras de caminho",
        Enfeite.Cerca => "Cerca branca",
        Enfeite.Vaso => "Vaso de flores",
        Enfeite.Banco => "Banco de jardim",
        Enfeite.Lampiao => "Lampião",
        Enfeite.Arco => "Arco de flores",
        Enfeite.Chafariz => "Chafariz",
        _ => "Estátua de Mochi"
    };

    // A folga afasta a câmera. Nas fichas estreitas da barra de obras, ela deixa livre o canto da tecla.
    ImageTexture Foto(Enfeite tipo,float folga=1)
    {
        var (tamanho,meio)=tipo switch
        {
            Enfeite.Pedras => (.56f,.03f), Enfeite.Cerca => (.86f,.42f), Enfeite.Vaso => (.56f,.42f), Enfeite.Banco => (.76f,.4f),
            Enfeite.Lampiao => (1.36f,1.36f), Enfeite.Arco => (1.36f,1.2f), Enfeite.Chafariz => (1.22f,.62f), _ => (1.08f,.88f)
        };
        return Retrato(p=>exterior.ExporEnfeite(p,tipo),tamanho*folga,meio/(tamanho*folga));
    }

    void AbrirLoja(bool abrir)
    {
        // Avisa antes de fechar o painel anterior, para a troca soar como abertura.
        sons.Sinal(abrir ? Mistura.Abrir : Mistura.Fechar);
        if (abrir)
        {
            if (mochila.Visible) AbrirBolsa(false);
            if (torre.Visible) ExibirTorre(false);
            if (quadro.Visible) AbrirFeira(false);
        }
        camada.Show();
        vitrine.Visible=exterior.PainelAberto=abrir;
        Input.MouseMode=abrir ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Captured;
        duracaoAviso=0;
        AtualizarInterface();
    }

    void MontarLoja()
    {
        Painel(vitrine,"Vitrine",860,452);
        vitrine.Hide();
        Texto(vitrine,new(),28,14,130,42,28,texto:"Enfeites");
        Figura(vitrine,Icones.Figura("creditos"),166,26,21,21);
        Texto(vitrine,saldoLoja,194,17,290,42,17,Ouro);
        Botao(vitrine,new(),"LevarEnfeites","N   Colocar na fazenda",494,19,202,39,LevarEnfeites);
        Botao(vitrine,new(),"FecharLoja","E   Fechar",706,19,126,39,()=>AbrirLoja(false));
        for (int i=0;i<artigos.Length;i++) MontarArtigo(i,28+203*(i%4),72+163*(i/4));
        Texto(vitrine,dicaLoja,28,392,804,54,14,Ouro);
        dicaLoja.AutowrapMode=TextServer.AutowrapMode.WordSmart;
    }

    void MontarArtigo(int i,int x,int y)
    {
        var tipo=Decoracao.Catalogo[i];
        var fundo=new Panel { Name="Artigo"+tipo,Position=new(x,y),Size=new(195,155) };
        fundo.AddThemeStyleboxOverride("panel",Caixa("204740","598573"));
        vitrine.AddChild(fundo);
        var foto=Figura(fundo,Foto(tipo),30,4,135,82);
        foto.TextureFilter=CanvasItem.TextureFilterEnum.LinearWithMipmaps;
        artigos[i]=(new(),new(),new(),new());
        Texto(fundo,new(),10,5,30,22,14,Verde,texto:$"{i+1}");
        Texto(fundo,artigos[i].Preco,115,5,70,22,16,Ouro,HorizontalAlignment.Right,$"{Adorno.Preco(tipo)} cr");
        Texto(fundo,new(),10,81,175,22,16,texto:Nome(tipo));
        Texto(fundo,artigos[i].Posse,10,101,175,18,13,Claro);
        Botao(fundo,artigos[i].Comprar,"Comprar"+tipo,"Comprar",8,122,103,27,()=>ComprarEnfeite(tipo),14);
        Botao(fundo,artigos[i].Devolver,"Devolver"+tipo,"Devolver",116,122,71,27,()=>DevolverEnfeite(tipo),13);
        artigos[i].Comprar.TooltipText=$"Shift compra {PorLote} de uma vez.";
        artigos[i].Devolver.TooltipText=$"A loja paga o mesmo preço. Shift devolve {PorLote} de uma vez.";
    }

    void AtualizarLoja()
    {
        var d=Fazenda.Decoracao;
        saldoLoja.Text=$"{Resumir(Fazenda.Creditos)} créditos";
        for (int i=0;i<artigos.Length;i++)
        {
            var tipo=Decoracao.Catalogo[i];
            int guardados=d.Quantidade(tipo), postos=d.NoTerreno(tipo);
            artigos[i].Posse.Text=guardados+postos==0 ? "" : $"Estoque {guardados}"+(postos>0 ? $"  ·  Terreno {postos}" : "");
            artigos[i].Preco.AddThemeColorOverride("font_color",new Color(Fazenda.Creditos<Adorno.Preco(tipo) ? Coral : Ouro));
            Comandar(artigos[i].Comprar,"Comprar",Impedimento(tipo,1));
            artigos[i].Devolver.Disabled=guardados==0;
        }
        if (duracaoAviso>0) return;
        dicaLoja.Text=d.Total==0 ? "Escolha um enfeite. Ele vai para o estoque, e com N você o coloca na fazenda pela vista de cima." :
            $"A loja aceita de volta pelo mesmo preço. Com Shift, compre ou devolva {PorLote} de uma vez. Um enfeite no terreno volta ao estoque sem custo.";
    }

    // Curto o bastante para caber no botão.
    string? Impedimento(Enfeite tipo,int n)
    {
        int falta=n*Adorno.Preco(tipo)-Fazenda.Creditos;
        return Fazenda.PodeComprar(tipo,n)==null ? null : falta>0 ? $"Faltam {falta} cr" : "Limite atingido";
    }

    // Cinco cercas fecham um lado de um canteiro, e cinco pedras, um trecho de trilha.
    static int PorVez() => Input.IsKeyPressed(Key.Shift) ? PorLote : 1;

    void ResponderNaLoja(string texto)
    {
        AtualizarInterface();
        dicaLoja.Text=texto;
        duracaoAviso=4;
    }

    void ComprarEnfeite(Enfeite tipo)
    {
        int n=PorVez();
        if (Fazenda.Comprar(tipo,n) is {} erro)
        {
            sons.Sinal(Mistura.Recusa);
            int falta=n*Adorno.Preco(tipo)-Fazenda.Creditos;
            ResponderNaLoja(falta<=0 ? erro : $"Faltam {falta} créditos"+(n>1 ? $" para levar {n}" : "")+". As encomendas da feira rendem créditos. Veja os pedidos com O.");
            return;
        }
        // O próximo N já leva este enfeite na mão.
        ultimas[Pagina(De(tipo))]=De(tipo);
        sons.Agir(Mistura.Pegar);
        sons.Tocar(Mistura.FreguesFeliz,Passeio.BalcaoDaLoja,.22f);
        exterior.Comemorar();
        int tem=Fazenda.Decoracao.Quantidade(tipo);
        ResponderNaLoja($"{Nome(tipo)}: {tem} no estoque. Use N para colocar na fazenda.");
    }

    void DevolverEnfeite(Enfeite tipo)
    {
        int n=Mathf.Min(PorVez(),Fazenda.Decoracao.Quantidade(tipo));
        if (n==0 || Fazenda.Devolver(tipo,n)!=null) { sons.Sinal(Mistura.Recusa); return; }
        sons.Agir(Mistura.Colocar);
        ResponderNaLoja($"{Nome(tipo)} de volta à loja.   +{n*Adorno.Preco(tipo)} créditos");
    }

    bool TeclaLoja(Key tecla)
    {
        if (tecla is >= Key.Key1 and <= Key.Key8) ComprarEnfeite(Decoracao.Catalogo[tecla-Key.Key1]);
        else if (tecla==Key.N) LevarEnfeites();
        else if (tecla==Key.E) AbrirLoja(false);
        else if (tecla==Key.O) AbrirFeira(true);
        else if (tecla is Key.I or Key.G or Key.U or Key.L or Key.P or Key.V)
        {
            AbrirLoja(false);
            return Tecla(tecla);
        }
        else if (tecla==Key.Space) Pausar();
        else if (tecla==Key.R) Acelerar();
        return true;
    }

    // Da loja para a vista de cima, com o último enfeite comprado na mão.
    void LevarEnfeites() => PlanejarDoAlto(EnfeiteNaMao(),false);

    // Das obras para a loja. Lá, N volta para cá.
    void VisitarLoja()
    {
        sons.Sinal(Mistura.Abrir);
        if (vista.Ativa) { FecharCamadas(); TrocarVista(false); }
        else GuardarPrevia();
        exterior.Ir(19);
        AbrirLoja(true);
    }
}
