using Godot;

namespace Gearberry;

public sealed partial class DemoSolar
{
    readonly Panel mochila = new();
    readonly Label tituloBolsa = new(), estadoBolsa = new(), ajudaBolsa = new();
    readonly Label[] totais = [new(),new(),new()];
    readonly Button construir = new(), serrar = new(), serrarTudo = new(), ampliar = new();
    readonly Label[] faltas = [new(),new(),new()];

    readonly Control paginaBase = new(), paginaMina = new();
    readonly Button abaMina = new(), receitaForno = new(), melhorarSaida = new(), melhorarMotores = new();
    readonly Label[] totaisMina = [new(),new(),new(),new(),new()];
    readonly Label[] processosMina = [new(),new(),new(),new()];
    readonly Label estadoSaida = new(), estadoMotores = new();
    readonly Button[] comandosExtracao = [new(),new(),new(),new(),new(),new()];
    readonly Label[] estadosExtracao = [new(),new(),new(),new(),new(),new()];

    public static string Nome(Insumo tipo,int n=1) => tipo switch
    {
        Insumo.Madeira => n==1 ? "madeira" : "madeiras",
        Insumo.Pedra => n==1 ? "pedra" : "pedras",
        Insumo.Tabua => n==1 ? "tábua" : "tábuas",
        Insumo.Minerio => n==1 ? "minério" : "minérios",
        Insumo.Areia => "areia",
        Insumo.Ferro => "ferro",
        Insumo.Vidro => "vidro",
        _ => n==1 ? "componente" : "componentes"
    };

    static string Rotulo(Insumo tipo)
    {
        string nome=Nome(tipo,tipo is Insumo.Pedra or Insumo.Tabua or Insumo.Componente ? 2 : 1);
        return char.ToUpper(nome[0])+nome[1..];
    }

    static string Lista(Parcela[] itens)
    {
        string texto="";
        foreach(var item in itens)
            texto+=(texto=="" ? "" : " + ")+$"{item.Quantidade} {Nome(item.Tipo,item.Quantidade)}";
        return texto;
    }

    static string EstadoExtracao(Inventario bolsa, Extrator tipo)
    {
        var m=bolsa.Maquina(tipo);
        if (!m.Instalada) return "Custo   "+Lista(Inventario.Projeto(tipo).Instalacao.Entradas);
        var lote=bolsa.Lote(tipo);
        string saida="+"+Lista(lote.Saidas);
        if (m.Ligada && bolsa.Falta(tipo) is {} falta) return $"{saida}   ·   falta {Nome(falta)}";
        double resta=System.Math.Ceiling((Producao.Ciclo-m.Progresso)/bolsa.Ritmo);
        return $"{saida}   ·   {(m.Ligada ? "próximo lote em" : "pausa, faltam")} {resta} s";
    }

    // No painel há espaço para mostrar o que a máquina consome.
    static string ReceitaExtracao(Inventario bolsa, Extrator tipo)
    {
        if (bolsa.Maquina(tipo).Instalada) return EstadoExtracao(bolsa,tipo);
        var lote=bolsa.Lote(tipo);
        string custo=Lista(Inventario.Projeto(tipo).Instalacao.Entradas);
        return tipo<Extrator.Perfuratriz ? $"{custo}   →   {Lista(lote.Saidas)} / {Producao.Ciclo} s" : "Custo   "+custo;
    }

    static string Processo(Inventario bolsa, Extrator tipo)
    {
        var lote=bolsa.Lote(tipo);
        string entradas=lote.Entradas.Length==0 ? "" : Lista(lote.Entradas)+"   →   ";
        return $"{entradas}{Lista(lote.Saidas)} / {Producao.Ciclo/bolsa.Ritmo} s";
    }

    void TrocarReceita()
    {
        Fazenda.Bolsa.AlternarForno();
        string produto=Fazenda.Bolsa.FundirVidro ? "vidro com areia" : "ferro com minério";
        Informar(null,$"Forno preparado para {produto}.");
        if (!mochila.Visible) Avisar($"Forno preparado para {produto}.");
    }

    void Informar(string? erro,string sucesso)
    {
        estadoBolsa.Text=erro ?? sucesso;
        estadoBolsa.AddThemeColorOverride("font_color",new Color(erro==null ? Verde : "ff9987"));
    }

    void Melhorar(bool saida)
    {
        if (!exterior.NaBancada) return;
        Informar(saida ? Fazenda.AcelerarCeleiro() : Fazenda.Bolsa.Motorizar(),
            saida ? "O celeiro agora envia um broto a cada 2 s." : "Todas as máquinas da extração e da mina trabalham em dobro.");
        sons.Clicar();
        AtualizarBolsa();
    }

    void MostrarPagina(bool mina)
    {
        paginaMina.Visible=mina;
        paginaBase.Visible=!mina;
        AtualizarBolsa();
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
        if (abrir)
        {
            paginaMina.Visible=exterior.VistaMina;
            paginaBase.Visible=!paginaMina.Visible;
        }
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
        mochila.AddChild(paginaBase);
        mochila.AddChild(paginaMina);
        paginaMina.Hide();
        Botao(mochila,abaMina,"AbaMina","",474,19,170,39,()=>MostrarPagina(!paginaMina.Visible));
        MontarPaginaMina();
        string[] nomes=["MADEIRA","PEDRA","TÁBUAS"];
        string[] receitas=["Bancada de trabalho","2 tábuas","Estufa"];
        for(int i=0;i<3;i++)
        {
            var fundo=new Panel { Position=new(28+258*i,78), Size=new(248,93) };
            fundo.AddThemeStyleboxOverride("panel",Caixa("204740","598573"));
            paginaBase.AddChild(fundo);
            Texto(fundo,new(),18,9,210,24,14,Verde,texto:nomes[i]);
            Texto(fundo,totais[i],18,32,214,48,31);
            Texto(paginaBase,new(),30,201+i*73,354,28,18,texto:receitas[i]);
            Texto(paginaBase,faltas[i],30,229+i*73,426,25,15,Claro);
        }
        Botao(paginaBase,construir,"ConstruirBancada","Construir bancada",479,205,312,44,()=>Fabricar(0));
        Botao(paginaBase,serrar,"Serrar","Serrar 2",479,278,139,44,()=>Fabricar(1));
        Botao(paginaBase,serrarTudo,"SerrarTudo","Serrar tudo",629,278,162,44,()=>Fabricar(2));
        Botao(paginaBase,ampliar,"ConstruirEstufa","Posicionar estufa",479,351,312,44,()=>Fabricar(3));
        foreach (var tipo in new[]{Extrator.Serraria,Extrator.Pedreira})
        {
            int i=(int)tipo, y=413+i*65;
            Texto(paginaBase,new(),30,y,354,27,18,texto:tipo.ToString());
            Texto(paginaBase,estadosExtracao[i],30,y+27,444,24,15,Claro);
            Botao(paginaBase,comandosExtracao[i],tipo.ToString(),"",479,y+4,312,44,()=>AcionarExtrator(tipo));
        }
        Texto(mochila,estadoBolsa,29,547,762,37,16,Verde);
        Texto(mochila,ajudaBolsa,29,591,762,40,15,Ouro);
    }

    static readonly Insumo[] MateriaisMina=[Insumo.Minerio,Insumo.Areia,Insumo.Ferro,Insumo.Vidro,Insumo.Componente];

    void MontarPaginaMina()
    {
        for(int i=0;i<5;i++)
        {
            var fundo=new Panel { Position=new(28+154*i,78), Size=new(147,93) };
            fundo.AddThemeStyleboxOverride("panel",Caixa("204740","598573"));
            paginaMina.AddChild(fundo);
            Texto(fundo,new(),14,9,128,24,14,Verde,texto:Rotulo(MateriaisMina[i]).ToUpper());
            Texto(fundo,totaisMina[i],14,32,120,48,31);
        }
        for(int i=2;i<6;i++)
        {
            var tipo=(Extrator)i;
            int y=186+(i-2)*61;
            bool forno=tipo==Extrator.Forno;
            Texto(paginaMina,new(),30,y,110,27,18,texto:tipo.ToString());
            Texto(paginaMina,processosMina[i-2],146,y+1,328,27,15,Verde);
            Texto(paginaMina,estadosExtracao[i],30,y+27,444,24,15,Claro);
            Botao(paginaMina,comandosExtracao[i],tipo.ToString(),"",479,y+4,forno ? 150 : 312,44,()=>AcionarExtrator(tipo));
            if(forno) Botao(paginaMina,receitaForno,"ReceitaForno","",641,y+4,150,44,()=>{ TrocarReceita(); sons.Clicar(); AtualizarBolsa(); });
        }
        Texto(paginaMina,new(),30,432,430,27,18,Ouro,texto:"Saída rápida do celeiro");
        Texto(paginaMina,estadoSaida,30,459,444,24,15,Claro);
        Botao(paginaMina,melhorarSaida,"MelhorarSaida","",479,436,312,44,()=>Melhorar(true));
        Texto(paginaMina,new(),30,490,430,27,18,Ouro,texto:"Motores reforçados");
        Texto(paginaMina,estadoMotores,30,517,444,24,15,Claro);
        Botao(paginaMina,melhorarMotores,"MelhorarMotores","",479,494,312,44,()=>Melhorar(false));
    }

    void AtualizarPaginaMina()
    {
        var b=Fazenda.Bolsa;
        bool local=exterior.NaBancada;
        for(int i=0;i<5;i++) totaisMina[i].Text=b.Quantidade(MateriaisMina[i]).ToString();
        for(int i=0;i<4;i++) processosMina[i].Text=Processo(b,(Extrator)(i+2));
        receitaForno.Text=b.FundirVidro ? "Vidro   ·   Trocar" : "Ferro   ·   Trocar";
        void Melhoria(Button botao,Label estado,Receita custo,bool pronta,string efeito)
        {
            botao.Text=pronta ? "Instalada" : "Instalar";
            botao.Disabled=pronta || !local || !b.Construida || b.Lotes(custo)==0;
            estado.Text=pronta ? efeito : $"{Lista(custo.Entradas)}   →   {efeito}";
        }
        Melhoria(melhorarSaida,estadoSaida,Inventario.MelhoriaSaida,Fazenda.Celeiro.Rapido,"1 broto a cada 2 s");
        Melhoria(melhorarMotores,estadoMotores,Inventario.MelhoriaMotores,b.Motores,"máquinas em dobro");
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
        abaMina.Text=paginaMina.Visible ? "Carpintaria" : "Mineração";
        AtualizarPaginaMina();
        foreach (var tipo in Inventario.Maquinas)
        {
            var m=b.Maquina(tipo);
            var botao=comandosExtracao[(int)tipo];
            botao.Text=Comando(m)+(tipo==Extrator.Forno ? "" : " "+tipo.ToString().ToLowerInvariant());
            botao.Disabled=!m.Instalada && (!local || !b.Construida || !b.PodeInstalar(tipo));
            estadosExtracao[(int)tipo].Text=ReceitaExtracao(b,tipo);
        }
        ajudaBolsa.Text=paginaMina.Visible ? local ? "M   Ir à mina     •     Sem insumos, a máquina espera e conserva o ciclo." :
            "M   Ir à mina     H   Bancada, onde ficam as obras e as melhorias" : !local ? "H   Bancada     M   Ver máquinas     E   Coletar na árvore e na rocha" :
            !b.Construida ? "Colete com E na clareira. A árvore fica à esquerda e a rocha à direita." :
            Fazenda.Horta.Etapa!=MontagemRural.Completa ? "Feche com I. Monte primeiro o poço (9 e E três vezes) e a estufa (0 e E duas vezes)." :
            $"M   Extração     G   Logística     J   Última estufa     •     {Fazenda.Linha.Total} / 200 estufas";
    }
}
