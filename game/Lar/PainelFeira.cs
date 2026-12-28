using Godot;
using System.Linq;

namespace Gearberry;

// As encomendas em um quadro só: o que há na barraca, quem está no balcão e o que falta em cada cesta.
public sealed partial class DemoSolar
{
    sealed record Comanda(Panel Fundo,StyleBoxFlat Cor,Label Nome,Label Prazo,ProgressBar Tempo,TextureRect[] Figuras,Label[] Contas,Label[] Bolsos,Label Valor,Button Dispensar,Label Livre)
    {
        public int Numero { get; set; }
    }

    readonly Panel quadro=new();
    readonly Label saldoFeira=new(), dicaFeira=new();
    readonly (Label Estoque,Label Bolso)[] banca=new (Label,Label)[Feira.Bens.Length];
    readonly Comanda[] comandas=new Comanda[Feira.Balcao];
    readonly Button entregar=new();

    bool ComPainel => mochila.Visible || torre.Visible || quadro.Visible || vitrine.Visible;
    static string Itens(int n) => $"{n} {(n==1 ? "item" : "itens")}";
    // Cinco algarismos não cabem ao lado da moeda.
    static string Resumir(int n) => n<10000 ? n.ToString() : $"{n/1000} mil";

    void AbrirFeira(bool abrir)
    {
        // Avisa antes de fechar o painel anterior, para a troca soar como abertura.
        sons.Sinal(abrir ? Mistura.Abrir : Mistura.Fechar);
        if (abrir)
        {
            if (mochila.Visible) AbrirBolsa(false);
            if (torre.Visible) ExibirTorre(false);
            if (vitrine.Visible) AbrirLoja(false);
        }
        camada.Show();
        quadro.Visible=exterior.PainelAberto=abrir;
        Input.MouseMode=abrir ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Captured;
        duracaoAviso=0;
        AtualizarInterface();
    }

    void MontarFeira()
    {
        Painel(quadro,"Encomendas",860,452);
        quadro.Hide();
        Texto(quadro,new(),28,14,150,42,28,texto:"Feira");
        Texto(quadro,saldoFeira,138,17,410,42,15,Verde);
        Botao(quadro,new(),"IrFeira","F   Ir à feira",560,19,136,39,()=>Tecla(Key.F));
        Botao(quadro,new(),"FecharFeira","O   Fechar",706,19,126,39,()=>AbrirFeira(false));
        for (int i=0;i<banca.Length;i++)
        {
            var fundo=new Panel { Position=new(28+203*i,74), Size=new(195,72) };
            fundo.AddThemeStyleboxOverride("panel",Caixa("204740","598573"));
            quadro.AddChild(fundo);
            Figura(fundo,Icones.Figura(Icones.De(Feira.Bens[i])),12,12,32,32);
            Texto(fundo,new(),54,5,90,24,16,texto:Rotulo(Feira.Bens[i]));
            Texto(fundo,new(),120,5,64,24,15,Ouro,HorizontalAlignment.Right,$"{Feira.Preco(Feira.Bens[i])} cr");
            banca[i]=(new(),new());
            Texto(fundo,banca[i].Estoque,54,27,134,20,14,Claro);
            Texto(fundo,banca[i].Bolso,54,46,134,20,14,Verde);
        }
        for (int i=0;i<comandas.Length;i++) comandas[i]=NovaComanda(28+271*i,158);
        Botao(quadro,entregar,"Entregar","",28,388,300,44,EntregarNaFeira);
        Texto(quadro,dicaFeira,346,384,486,52,14,Ouro);
        dicaFeira.AutowrapMode=TextServer.AutowrapMode.WordSmart;
    }

    Comanda NovaComanda(int x,int y)
    {
        var fundo=new Panel { Position=new(x,y), Size=new(262,216) };
        fundo.AddThemeStyleboxOverride("panel",Caixa("173a34","2c544a",12));
        quadro.AddChild(fundo);
        var cor=Caixa("ffffff","fff2d5",9);
        var bola=new Panel { Position=new(16,15), Size=new(18,18) };
        bola.AddThemeStyleboxOverride("panel",cor);
        fundo.AddChild(bola);
        Comanda c=new(fundo,cor,new(),new(),new(),new TextureRect[2],[new(),new()],[new(),new()],new(),new(),new());
        Texto(fundo,c.Nome,44,9,206,30,19);
        Texto(fundo,c.Prazo,16,40,234,22,14,Claro);
        Barra(fundo,c.Tempo,66,Verde);
        c.Tempo.Size=new(230,6);
        for (int k=0;k<2;k++)
        {
            c.Figuras[k]=Figura(fundo,null,16,81+31*k,24,24);
            Texto(fundo,c.Contas[k],48,79+31*k,124,28,16);
            Texto(fundo,c.Bolsos[k],150,79+31*k,96,28,13,Verde,HorizontalAlignment.Right);
        }
        Texto(fundo,c.Valor,16,144,234,24,15,Ouro);
        Botao(fundo,c.Dispensar,"Dispensar","Dispensar",16,174,230,30,()=>DispensarFregues(c.Numero),14);
        c.Dispensar.TooltipText="O freguês vai embora sem pagar e a cesta volta para o inventário.";
        Texto(fundo,c.Livre,16,0,230,216,15,Claro,HorizontalAlignment.Center);
        return c;
    }

    static string Prazo(Fregues c) => c.Saida!=null ? c.Pago>0 ? "Voltando para casa" : "Foi embora sem a encomenda" :
        !c.NoBalcao ? "Chegando" : c.Resta>0 ? $"Gorjeta por mais {System.Math.Ceiling(c.Resta)} s" : $"Vai embora em {System.Math.Ceiling(c.Paciencia)} s";

    // Um lugar vazio diz quando ele volta a ser usado.
    string LugarVazio(int i)
    {
        var feira=Fazenda.Feira;
        if (!feira.Aberta) return i==1 ? "Abre com a primeira\nfarinha, morango, pão ou torta" : "";
        if (i<feira.Lugares) return feira.Espera>0 ? $"Lugar livre\nPróximo freguês em {System.Math.Ceiling(feira.Espera)} s" : "Lugar livre";
        return i==feira.Lugares ? $"Abre com mais {feira.ParaOutroLugar} {(feira.ParaOutroLugar==1 ? "entrega" : "entregas")}" : "Fechado";
    }

    void AtualizarFeira()
    {
        var feira=Fazenda.Feira;
        var bolsa=Fazenda.Bolsa;
        saldoFeira.Text=feira.Entregas==0 ? "" : $"{feira.Entregas} {(feira.Entregas==1 ? "entrega" : "entregas")}   ·   {feira.NoPrazo} no prazo   ·   +{feira.Ganho} créditos";
        for (int i=0;i<banca.Length;i++)
        {
            var tipo=Feira.Bens[i];
            banca[i].Estoque.Text=$"{feira.Quantidade(tipo)}/{Feira.Limite} na barraca";
            banca[i].Bolso.Text=bolsa.Quantidade(tipo) is > 0 and var n ? $"Com você {n}" : "";
        }
        for (int i=0;i<comandas.Length;i++)
        {
            var c=comandas[i];
            var quem=feira.Fregueses.Find(f=>f.Lugar==i);
            foreach (var filho in c.Fundo.GetChildren()) if (filho is Control parte) parte.Visible=(parte==c.Livre)==(quem==null);
            c.Fundo.Modulate=new(1,1,1,quem==null ? .75f : 1);
            if (quem==null) { c.Livre.Text=LugarVazio(i); continue; }
            c.Numero=quem.Numero;
            c.Cor.BgColor=Barraca.Cor(quem);
            c.Nome.Text=Barraca.Nome(quem);
            c.Prazo.Text=Prazo(quem);
            c.Prazo.AddThemeColorOverride("font_color",new Color(quem.NoBalcao && quem.Resta==0 ? Coral : Claro));
            c.Tempo.Visible=quem.NoBalcao;
            c.Tempo.Value=quem.Resta>0 ? quem.Resta/quem.Prazo : quem.Paciencia/Feira.Paciencia;
            c.Tempo.AddThemeStyleboxOverride("fill",quem.Resta>0 ? barraEmDia : barraAtrasada);
            for (int k=0;k<2;k++)
            {
                bool tem=k<quem.Itens.Count;
                c.Figuras[k].Visible=c.Contas[k].Visible=c.Bolsos[k].Visible=tem;
                if (!tem) continue;
                var item=quem.Itens[k];
                int meus=bolsa.Quantidade(item.Tipo);
                c.Figuras[k].Texture=Icones.Figura(Icones.De(item.Tipo));
                // Dispensado, ele devolve a cesta e leva só o pedido que fez.
                c.Contas[k].Text=$"{item.Tem}/{item.Pede} {Nome(item.Tipo,item.Pede)}";
                c.Contas[k].AddThemeColorOverride("font_color",new Color(item.Falta==0 ? Verde : Creme));
                c.Bolsos[k].Text=item.Falta==0 ? "Pronto" : meus>0 && quem.Saida==null ? $"Com você {meus}" : "";
            }
            c.Valor.Text=quem.Saida!=null ? quem.Pago>0 ? $"Pagou {quem.Pago} créditos" : "" : $"{quem.Valor} créditos"+(quem.Resta>0 ? $"  +  {quem.Gorjeta} de gorjeta" : "");
            c.Dispensar.Visible=quem.NoBalcao;
        }
        int leva=Fazenda.PodeEntregar();
        bool aqui=exterior.Foco==Passeio.Alvo.Feira;
        Comandar(entregar,$"Entregar {Itens(leva)}",!feira.Aberta ? "A feira ainda não abriu" : leva==0 ? "Nada do pedido no inventário" : aqui ? null : $"{Itens(leva)} para entregar no balcão");
        if (duracaoAviso>0) return;
        dicaFeira.Text=!feira.Aberta ? "Uma torre de cultivo ou um campo de trigo já bastam. Monte em Construir, com B." :
            leva>0 && !aqui ? "Vá à feira com F e entregue com E. O que chega pela esteira vai sozinho para as cestas." :
            feira.ParaOutroLugar>0 ? feira.Dica : "A esteira que chega à porteira abastece a barraca. O que não couber nela volta ao inventário.";
    }

    readonly StyleBoxFlat barraEmDia=Caixa(Verde,Verde,4), barraAtrasada=Caixa(Coral,Coral,4);

    // A resposta a um botão ocupa o lugar da dica por alguns segundos.
    void Responder(string texto)
    {
        AtualizarInterface();
        dicaFeira.Text=texto;
        duracaoAviso=4;
    }

    void DispensarFregues(int numero)
    {
        var quem=Fazenda.Feira.Fregueses.Find(c=>c.Numero==numero);
        int volta=quem?.Itens.Sum(static i=>i.Tem) ?? 0;
        var erro=Fazenda.Dispensar(numero);
        sons.Sinal(erro==null ? Mistura.Toque : Mistura.Recusa);
        Responder(erro ?? $"{Barraca.Nome(quem!)} foi embora."+(volta>0 ? $" {Itens(volta)} da cesta {(volta==1 ? "voltou" : "voltaram")} para o inventário." : ""));
    }

    void EntregarNaFeira()
    {
        var feira=Fazenda.Feira;
        var (pagas,ganho,lugares)=(feira.Entregas,feira.Ganho,feira.Lugares);
        int n=Fazenda.Entregar();
        sons.Agir(n>0 ? Mistura.Colocar : Mistura.Recusa);
        string texto=n==0 ? !feira.Aberta ? feira.Dica : feira.Esperando.Any() ? "Você não tem nada do que eles pediram." : "Ninguém no balcão agora." :
            feira.Entregas>pagas ? Venda(pagas,ganho,lugares) : $"{Itens(n)} {(n==1 ? "colocado" : "colocados")} nas cestas.";
        if (quadro.Visible) { Responder(texto); return; }
        AtualizarInterface();
        Avisar(texto,n>0 ? 4 : 5);
    }

    // O que contar depois de uma ou mais entregas completas.
    string Venda(int pagas,int ganho,int lugares)
    {
        var feira=Fazenda.Feira;
        int n=feira.Entregas-pagas;
        return $"{(n==1 ? "Encomenda entregue" : $"{n} encomendas entregues")}!   +{feira.Ganho-ganho} créditos"+(feira.Lugares>lugares ? "   •   Outro lugar abriu no balcão" : "");
    }

    // A feira também muda sozinha, pela esteira e pelo relógio dos fregueses.
    string? recadoDaFeira;
    void ContarFeira(bool aberta,int pagas,int ganho,int lugares,int desistencias)
    {
        var feira=Fazenda.Feira;
        string? novo=feira.Aberta && !aberta ? "A feira da porteira abriu!   •   O   Ver encomendas" :
            feira.Entregas>pagas ? Venda(pagas,ganho,lugares) :
            Desistencias()>desistencias ? "Um freguês cansou de esperar. A cesta voltou para o inventário." : null;
        recadoDaFeira=novo ?? recadoDaFeira;
        // Quem está construindo ou em um painel continua a ler a dica dali. O recado espera a volta ao passeio.
        if (recadoDaFeira==null || !hud.Visible || novo==null && duracaoAviso>0) return;
        Avisar(recadoDaFeira,5);
        recadoDaFeira=null;
    }

    int Desistencias() => Fazenda.Feira.Fregueses.Count(static c=>c.Saida!=null && c.Pago==0);
}
