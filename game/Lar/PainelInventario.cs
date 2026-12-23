using Godot;

namespace Gearberry;

public sealed partial class DemoSolar
{
    readonly Panel mochila = new();
    readonly Label tituloBolsa = new(), estadoBolsa = new(), ajudaBolsa = new();
    readonly Label[] totais = [new(),new(),new()];
    readonly Button construir = new(), serrar = new(), serrarTudo = new(), ampliar = new();
    readonly Label[] faltas = [new(),new(),new()];

    readonly Button[] comandosExtracao = [new(),new()];
    readonly Label[] estadosExtracao = [new(),new()];

    static string EstadoExtracao(Inventario bolsa, Extrator tipo)
    {
        var m=bolsa.Maquina(tipo);
        var projeto=Inventario.Projeto(tipo);
        var lote=projeto.Lote;
        var custo=projeto.Instalacao.Entradas;
        string produto=tipo==Extrator.Serraria ? "tábuas" : "pedras";
        if (!m.Instalada)
            return $"{custo[0].Quantidade} tábuas + {custo[1].Quantidade} {(custo[1].Quantidade==1 ? "pedra" : "pedras")}   →   {lote.Quantidade} {produto} / {Producao.Ciclo} s";
        return $"+{lote.Quantidade} {produto}   ·   {(m.Ligada ? "próximo lote em" : "pausa, faltam")} {System.Math.Ceiling(Producao.Ciclo-m.Progresso)} s";
    }

    static string Comando(Producao m) => !m.Instalada ? "Construir" : m.Ligada ? "Pausar" : "Retomar";

    void AcionarExtrator(Extrator tipo)
    {
        var b=Fazenda.Bolsa;
        if (!b.Maquina(tipo).Instalada && !exterior.NaBancada) return;
        var erro=b.Acionar(tipo);
        estadoBolsa.Text=erro ?? $"{tipo} {(b.Maquina(tipo).Ligada ? "em produção" : "em pausa")}. M para visitar.";
        estadoBolsa.AddThemeColorOverride("font_color",new Color(erro==null ? Verde : "ff9987"));
        sons.Clicar();
        AtualizarBolsa();
    }

    void AbrirBolsa(bool abrir)
    {
        camada.Show();
        mochila.Visible=exterior.PainelAberto=abrir;
        Input.MouseMode=abrir ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Captured;
        estadoBolsa.Text="";
        duracaoAviso=0;
        AtualizarInterface();
    }

    void Fabricar(int acao)
    {
        if (!exterior.NaBancada) return;
        if (acao==3) { Planejar(); return; }
        var b=Fazenda.Bolsa;
        int lotes=acao==2 ? b.Lotes(Inventario.Serragem) : 1;
        string? erro=acao switch
        {
            0 => b.Construir(),
            _ => b.Serrar(lotes)
        };
        estadoBolsa.Text=erro ?? (acao==0 ? "Bancada construída! Agora você pode serrar madeira." :
            $"+{2*lotes} tábuas no inventário");
        estadoBolsa.AddThemeColorOverride("font_color",new Color(erro==null ? Verde : "ff9987"));
        sons.Clicar();
        AtualizarBolsa();
    }

    void MontarBolsa()
    {
        Painel(mochila,"Inventario",820,650);
        mochila.Hide();
        Texto(mochila,tituloBolsa,28,14,560,42,28);
        Botao(mochila,new(),"FecharBolsa","I   Fechar",656,19,136,39,()=>AbrirBolsa(false));
        string[] nomes=["MADEIRA","PEDRA","TÁBUAS"];
        string[] receitas=["Bancada de trabalho","2 tábuas","Estufa"];
        for(int i=0;i<3;i++)
        {
            var fundo=new Panel { Position=new(28+258*i,78), Size=new(248,93) };
            fundo.AddThemeStyleboxOverride("panel",Caixa("204740","598573"));
            mochila.AddChild(fundo);
            Texto(fundo,new(),18,9,210,24,14,Verde,texto:nomes[i]);
            Texto(fundo,totais[i],18,32,214,48,31);
            Texto(mochila,new(),30,201+i*73,354,28,18,texto:receitas[i]);
            Texto(mochila,faltas[i],30,229+i*73,426,25,15,Claro);
        }
        Botao(mochila,construir,"ConstruirBancada","Construir bancada",479,205,312,44,()=>Fabricar(0));
        Botao(mochila,serrar,"Serrar","Serrar 2",479,278,139,44,()=>Fabricar(1));
        Botao(mochila,serrarTudo,"SerrarTudo","Serrar tudo",629,278,162,44,()=>Fabricar(2));
        Botao(mochila,ampliar,"ConstruirEstufa","Posicionar estufa",479,351,312,44,()=>Fabricar(3));
        foreach (var tipo in new[]{Extrator.Serraria,Extrator.Pedreira})
        {
            int i=(int)tipo, y=413+i*65;
            Texto(mochila,new(),30,y,354,27,18,texto:tipo.ToString());
            Texto(mochila,estadosExtracao[i],30,y+27,444,24,15,Claro);
            Botao(mochila,comandosExtracao[i],tipo.ToString(),"",479,y+4,312,44,()=>AcionarExtrator(tipo));
        }
        Texto(mochila,estadoBolsa,29,547,762,37,16,Verde);
        Texto(mochila,ajudaBolsa,29,591,762,40,15,Ouro);
    }

    void AtualizarBolsa()
    {
        var b=Fazenda.Bolsa;
        bool local=exterior.NaBancada;
        tituloBolsa.Text=local ? "Bancada   /   Inventário" : "Inventário";
        totais[0].Text=b.Quantidade(Insumo.Madeira).ToString();
        totais[1].Text=b.Quantidade(Insumo.Pedra).ToString();
        totais[2].Text=b.Quantidade(Insumo.Tabua).ToString();
        faltas[0].Text=b.Construida ? "Disponível na clareira" : "4 madeiras   +   2 pedras";
        faltas[1].Text="2 madeiras   →   2 tábuas";
        faltas[2].Text="4 tábuas   +   3 pedras    ·    Requer o kit inicial";
        construir.Disabled=!local || b.Construida || b.Lotes(Inventario.Bancada)==0;
        construir.Text=b.Construida ? "Bancada pronta" : "Construir bancada";
        serrar.Disabled=serrarTudo.Disabled=!local || !b.Construida || b.Lotes(Inventario.Serragem)==0;
        serrarTudo.Text=$"Serrar tudo  (+{2*b.Lotes(Inventario.Serragem)})";
        ampliar.Disabled=!local || !b.Construida || Possiveis==0 || Fazenda.Horta.Etapa!=MontagemRural.Completa;
        foreach (var tipo in new[]{Extrator.Serraria,Extrator.Pedreira})
        {
            var m=b.Maquina(tipo);
            var botao=comandosExtracao[(int)tipo];
            botao.Text=Comando(m)+" "+tipo.ToString().ToLowerInvariant();
            botao.Disabled=!m.Instalada && (!local || !b.Construida || !b.PodeInstalar(tipo));
            estadosExtracao[(int)tipo].Text=EstadoExtracao(b,tipo);
        }
        ajudaBolsa.Text=!local ? "H   Bancada     M   Ver máquinas     E   Coletar na árvore e na rocha" :
            !b.Construida ? "Colete com E na clareira. A árvore fica à esquerda e a rocha à direita." :
            Fazenda.Horta.Etapa!=MontagemRural.Completa ? "Feche com I. Monte primeiro o poço (9 e E três vezes) e a estufa (0 e E duas vezes)." :
            $"M   Extração     G   Logística     J   Última estufa     •     {Fazenda.Linha.Total} / 200 estufas";
    }
}
