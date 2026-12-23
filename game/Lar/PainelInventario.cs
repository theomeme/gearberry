using Godot;
using System.Collections.Generic;

namespace Gearberry;

public sealed partial class DemoSolar
{
    readonly Panel mochila = new();
    readonly Label tituloBolsa = new(), estadoBolsa = new(), ajudaBolsa = new(), bancadaPronta = new(), estadoPesquisa = new();
    readonly Label[] totais = new Label[Materiais.Length];
    readonly Button construir = new(), serrar = new(), serrarTudo = new(), ampliar = new(), abaBase = new(), abaMina = new();
    readonly Control paginaBase = new(), paginaMina = new(), custoBancada = new();
    readonly Button[] comandosExtracao = [new(),new(),new(),new(),new(),new()];
    readonly Label[] estadosExtracao = [new(),new(),new(),new(),new(),new()], noTerreno = new Label[4];
    // Cada ingrediente fica verde ou coral conforme o estoque.
    readonly List<(Label Texto, Parcela Item)> ingredientes = new();
    static readonly Insumo[] Materiais=[Insumo.Madeira,Insumo.Pedra,Insumo.Tabua,Insumo.Minerio,Insumo.Areia,Insumo.Ferro,Insumo.Vidro,Insumo.Componente];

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

    // Areia, ferro e vidro não têm plural.
    static string Quantos(int n,Insumo tipo) => $"{n} {(tipo is Insumo.Areia or Insumo.Ferro or Insumo.Vidro ? "de " : "")}{Nome(tipo,n)}";

    static string Rotulo(Insumo tipo)
    {
        string nome=Nome(tipo,tipo is Insumo.Pedra or Insumo.Tabua or Insumo.Componente ? 2 : 1);
        return char.ToUpper(nome[0])+nome[1..];
    }

    static string Lista(Parcela[] itens)
    {
        string texto="";
        foreach(var item in itens)
            texto+=(texto=="" ? "" : " + ")+Quantos(item.Quantidade,item.Tipo);
        return texto;
    }

    static string EstadoExtracao(Inventario bolsa, Extrator tipo)
    {
        var m=bolsa.Maquina(tipo);
        if (!m.Instalada) return "Custo   "+Lista(Inventario.Projeto(tipo).Instalacao.Entradas);
        string saida="+"+Lista(Inventario.Lote(tipo).Saidas);
        double resta=System.Math.Ceiling((Producao.Ciclo-m.Progresso)/bolsa.Ritmo);
        return $"{saida}   ·   {(m.Ligada ? "próximo lote em" : "pausa, faltam")} {resta} s";
    }

    static string Processo(Inventario bolsa, Receita lote)
    {
        string entradas=lote.Entradas.Length==0 ? "" : Lista(lote.Entradas)+"   →   ";
        return $"{entradas}{Lista(lote.Saidas)} a cada {Producao.Ciclo/bolsa.Ritmo} s";
    }

    void TrocarReceita(MaquinaMina forno)
    {
        Fazenda.TrocarReceita(forno.Id);
        Avisar($"Forno {forno.Id} preparado para {(forno.Vidro ? "vidro com areia" : "ferro com minério")}. O que havia nele voltou ao inventário.");
    }

    void Informar(string? erro,string sucesso)
    {
        estadoBolsa.Text=erro ?? sucesso;
        estadoBolsa.AddThemeColorOverride("font_color",new Color(erro==null ? Verde : Coral));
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
        Informar(erro,$"{tipo} {(b.Maquina(tipo).Ligada ? "em produção" : "em pausa")}. M para visitar.");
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
        // A estufa pode ser posicionada de qualquer lugar, como faz a tecla N.
        if (acao==3) { Planejar(); return; }
        if (!exterior.NaBancada) return;
        var b=Fazenda.Bolsa;
        int lotes=acao==2 ? b.Lotes(Inventario.Serragem) : 1;
        Informar(acao==0 ? b.Construir() : b.Serrar(lotes),
            acao==0 ? "Bancada construída! Agora você pode serrar madeira." : $"+{2*lotes} tábuas no inventário");
        sons.Clicar();
        AtualizarBolsa();
    }

    // Fila de figuras e quantidades. Devolve onde a próxima começa.
    float Ingredientes(Control pai,Parcela[] itens,float x,float y,bool custo=true)
    {
        foreach (var item in itens)
        {
            var linha=new Label();
            string texto=Quantos(item.Quantidade,item.Tipo);
            float largura=fonte.GetStringSize(texto,fontSize:15).X+4;
            Figura(pai,Icones.Figura(Icones.De(item.Tipo)),x,y+2,20,20);
            Texto(pai,linha,(int)x+26,(int)y,(int)largura,24,15,Claro,texto:texto);
            if (custo) ingredientes.Add((linha,item));
            x+=largura+44;
        }
        return x;
    }

    // Entradas à esquerda da seta e saídas à direita.
    void Troca(Control pai,Receita receita,float x,float y)
    {
        x=Ingredientes(pai,receita.Entradas,x,y);
        Texto(pai,new(),(int)x-8,(int)y,24,24,16,Ouro,texto:"→");
        Ingredientes(pai,receita.Saidas,x+22,y,false);
    }

    Control Linha(Control pai,int y,string nome,int altura=66)
    {
        var fundo=new Panel { Position=new(28,y), Size=new(804,altura) };
        fundo.AddThemeStyleboxOverride("panel",Caixa("173a34","2c544a",12));
        pai.AddChild(fundo);
        Texto(fundo,new(),16,7,300,26,18,texto:nome);
        return fundo;
    }

    void MontarBolsa()
    {
        Painel(mochila,"Inventario",860,622);
        mochila.Hide();
        Texto(mochila,tituloBolsa,28,14,330,42,28);
        abaBase.ToggleMode=abaMina.ToggleMode=true;
        Botao(mochila,abaBase,"AbaBase","Carpintaria",388,19,142,39,()=>MostrarPagina(false));
        Botao(mochila,abaMina,"AbaMina","Mineração",536,19,142,39,()=>MostrarPagina(true));
        Botao(mochila,new(),"FecharBolsa","I   Fechar",696,19,136,39,()=>AbrirBolsa(false));
        for (int i=0;i<Materiais.Length;i++)
        {
            var fundo=new Panel { Position=new(28+101.5f*i,74), Size=new(94,74) };
            fundo.AddThemeStyleboxOverride("panel",Caixa("204740","598573"));
            mochila.AddChild(fundo);
            Figura(fundo,Icones.Figura(Icones.De(Materiais[i])),9,10,30,30);
            Texto(fundo,totais[i]=new(),42,7,50,36,20);
            Texto(fundo,new(),0,47,94,20,13,Claro,HorizontalAlignment.Center,Rotulo(Materiais[i]));
        }
        mochila.AddChild(paginaBase);
        mochila.AddChild(paginaMina);

        var linha=Linha(paginaBase,164,"Bancada de trabalho");
        linha.AddChild(custoBancada);
        Ingredientes(custoBancada,Inventario.Bancada.Entradas,16,35);
        Texto(linha,bancadaPronta,16,35,420,24,15,Verde,texto:"Pronta na clareira. Serve para serrar e montar máquinas.");
        Botao(linha,construir,"ConstruirBancada","",486,11,302,44,()=>Fabricar(0));

        linha=Linha(paginaBase,237,"Serrar madeira");
        Troca(linha,Inventario.Serragem,16,35);
        Botao(linha,serrar,"Serrar","Serrar 2",486,11,120,44,()=>Fabricar(1));
        Botao(linha,serrarTudo,"SerrarTudo","",614,11,174,44,()=>Fabricar(2));

        linha=Linha(paginaBase,310,"Estufa");
        Ingredientes(linha,Inventario.Estufa.Entradas,16,35);
        Botao(linha,ampliar,"ConstruirEstufa","",486,11,302,44,()=>Fabricar(3));

        for (int i=0;i<2;i++)
        {
            var tipo=(Extrator)i;
            linha=Linha(paginaBase,383+73*i,tipo.ToString());
            Texto(linha,estadosExtracao[i],16,35,460,24,15,Claro);
            Ingredientes(linha,Inventario.Projeto(tipo).Instalacao.Entradas,130,9);
            Botao(linha,comandosExtracao[i],tipo.ToString(),"",486,11,302,44,()=>AcionarExtrator(tipo));
        }

        for (int i=2;i<6;i++)
        {
            var tipo=(Extrator)i;
            linha=Linha(paginaMina,164+73*(i-2),tipo.ToString());
            Texto(linha,estadosExtracao[i],16,35,460,24,15,Claro);
            Ingredientes(linha,Inventario.Projeto(tipo).Instalacao.Entradas,130,9);
            Texto(linha,noTerreno[i-2]=new(),356,9,116,24,15,Ouro,HorizontalAlignment.Right);
            Botao(linha,comandosExtracao[i],tipo.ToString(),"",486,11,302,44,()=>Planejar(tipo));
        }
        linha=Linha(paginaMina,456,"Pesquisa na torre do moinho");
        Texto(linha,estadoPesquisa,16,35,460,24,15,Claro);
        Botao(linha,new(),"IrPesquisa","U   Abrir pesquisa",486,11,302,44,()=>{ AbrirBolsa(false); AbrirPesquisa(); });

        Texto(mochila,estadoBolsa,30,534,800,30,16,Verde);
        Texto(mochila,ajudaBolsa,30,572,800,30,15,Ouro);
    }

    string? Falta(Receita receita)
    {
        foreach (var item in receita.Entradas)
            if (item.Quantidade-Fazenda.Bolsa.Quantidade(item.Tipo) is var n and > 0)
                return $"Falta{(n==1 ? "" : "m")} {Quantos(n,item.Tipo)}";
        return null;
    }

    // Um botão desligado diz o motivo no lugar do nome da ação.
    static void Comandar(Button botao,string acao,string? impedimento)
    {
        botao.Text=impedimento ?? acao;
        botao.Disabled=impedimento!=null;
    }

    void AtualizarBolsa()
    {
        var b=Fazenda.Bolsa;
        bool local=exterior.NaBancada, mina=paginaMina.Visible;
        tituloBolsa.Text=local ? "Bancada" : "Inventário";
        abaBase.SetPressedNoSignal(!mina);
        abaMina.SetPressedNoSignal(mina);
        for (int i=0;i<Materiais.Length;i++) totais[i].Text=b.Quantidade(Materiais[i]).ToString();
        foreach (var (texto,item) in ingredientes)
            texto.AddThemeColorOverride("font_color",new Color(b.Quantidade(item.Tipo)>=item.Quantidade ? Verde : Coral));

        const string longe="Só na bancada     H   Ir até ela";
        string? semBancada=b.Construida ? null : "Construa a bancada primeiro";
        custoBancada.Visible=!b.Construida;
        bancadaPronta.Visible=b.Construida;
        Comandar(construir,"Construir bancada",b.Construida ? "Bancada pronta" : Falta(Inventario.Bancada) ?? (local ? null : longe));
        int lotes=b.Lotes(Inventario.Serragem);
        string? serragem=semBancada ?? Falta(Inventario.Serragem) ?? (local ? null : longe);
        // Sem poder serrar, um botão só ocupa a linha e explica o motivo.
        serrar.Visible=serragem==null;
        serrarTudo.Position=new(serragem==null ? 614 : 486,11);
        serrarTudo.Size=new(serragem==null ? 174 : 302,44);
        serrar.Disabled=serragem!=null;
        Comandar(serrarTudo,$"Serrar tudo   +{2*lotes}",serragem);
        Comandar(ampliar,"Posicionar estufa",semBancada ?? (Fazenda.Horta.Etapa!=MontagemRural.Completa ? "Monte antes o poço e a estufa" :
            Fazenda.Linha.Total>=Logistica.Maximo ? "Limite de estufas alcançado" : Falta(Inventario.Estufa)));
        foreach (var tipo in Inventario.Fixas)
        {
            var m=b.Maquina(tipo);
            string lote=$"{Lista(Inventario.Lote(tipo).Saidas)} a cada {Producao.Ciclo/b.Ritmo} s";
            estadosExtracao[(int)tipo].Text=m.Instalada ? EstadoExtracao(b,tipo) : lote;
            Comandar(comandosExtracao[(int)tipo],Comando(m)+" "+tipo.ToString().ToLowerInvariant(),
                m.Instalada ? null : semBancada ?? Falta(Inventario.Projeto(tipo).Instalacao) ?? (local ? null : longe));
        }
        for (int i=2;i<6;i++)
        {
            var tipo=(Extrator)i;
            int n=Fazenda.Industria.Quantas(tipo);
            estadosExtracao[i].Text=tipo==Extrator.Forno ? $"2 de ferro ou de vidro a cada {Producao.Ciclo/b.Ritmo} s" : Processo(b,Inventario.Lote(tipo));
            noTerreno[i-2].Text=n==0 ? "" : $"{n} no terreno";
            Comandar(comandosExtracao[i],"Posicionar "+tipo.ToString().ToLowerInvariant(),
                semBancada ?? (Fazenda.Industria.Maquinas.Count>=Industria.Maximo ? "Limite de máquinas alcançado" : Falta(Inventario.Projeto(tipo).Instalacao)));
        }
        estadoPesquisa.Text=$"{Fazenda.Pesquisa.Total}/{Pesquisa.Todas.Length} descobertas     ·     "+(Disponiveis is var prontas and > 0 ? $"{prontas} ao seu alcance" : $"{Fazenda.Pesquisa.Inspiracao} de inspiração");
        ajudaBolsa.Text=mina ? b.Construida ? "M   Ir à mina          L   Ligar esteiras          Termine a linha na bancada para guardar a sobra" : "H   Ir à bancada" :
            !b.Construida ? "Colete com E na clareira. A árvore fica à esquerda e a rocha à direita." :
            Fazenda.Horta.Etapa!=MontagemRural.Completa ? "Monte o poço com 9 e três toques em E. Depois, a estufa com 0 e dois toques em E." :
            $"H   Bancada          M   Extração          G   Logística          J   Última estufa          {Fazenda.Linha.Total} de {Logistica.Maximo} estufas";
    }
}
