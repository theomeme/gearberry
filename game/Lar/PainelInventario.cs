using Godot;
using System.Collections.Generic;

namespace Gearberry;

public sealed partial class DemoSolar
{
    readonly Panel mochila = new();
    readonly Label tituloBolsa = new(), estadoBolsa = new(), ajudaBolsa = new(), bancadaPronta = new(), estadoPesquisa = new();
    readonly (TextureRect Figura, Label Total, Label Nome)[] totais = new (TextureRect, Label, Label)[Materiais.Length];
    readonly Button construir = new(), serrar = new(), serrarTudo = new(), ampliar = new();
    // Carpintaria, indústria e cultivo, na ordem das abas.
    readonly Button[] abasBolsa = [new(),new(),new()];
    readonly Control[] paginasBolsa = [new(),new(),new()];
    int paginaBolsa;
    readonly Control custoBancada = new();
    readonly Button[] comandosExtracao = [new(),new()];
    readonly Label[] estadosExtracao = [new(),new()];
    readonly Dictionary<Peca,(Label Descricao, Label NoTerreno, Button Posicionar)> projetos = new();
    readonly Label estadoMoinho = new(), estadoMesa = new(), estadoFeira = new();
    // Cada ingrediente fica verde ou coral conforme o estoque.
    readonly List<(Label Texto, Parcela Item)> ingredientes = new();
    static readonly Insumo[] Materiais=[Insumo.Madeira,Insumo.Pedra,Insumo.Tabua,Insumo.Minerio,Insumo.Areia,Insumo.Ferro,Insumo.Vidro,Insumo.Componente],
        MateriaisDoCultivo=[Insumo.Tabua,Insumo.Ferro,Insumo.Vidro,Insumo.Morango,Insumo.Trigo,Insumo.Farinha,Insumo.Pao,Insumo.Torta];

    public static string Nome(Insumo tipo,int n=1) => tipo switch
    {
        Insumo.Madeira => n==1 ? "madeira" : "madeiras",
        Insumo.Pedra => n==1 ? "pedra" : "pedras",
        Insumo.Tabua => n==1 ? "tábua" : "tábuas",
        Insumo.Minerio => n==1 ? "minério" : "minérios",
        Insumo.Areia => "areia",
        Insumo.Ferro => "ferro",
        Insumo.Vidro => "vidro",
        Insumo.Componente => n==1 ? "componente" : "componentes",
        Insumo.Morango => n==1 ? "morango" : "morangos",
        Insumo.Trigo => "trigo",
        Insumo.Farinha => "farinha",
        Insumo.Pao => n==1 ? "pão" : "pães",
        _ => n==1 ? "torta" : "tortas"
    };

    // A fazenda já tem a torre do moinho. A de cultivo sempre aparece com o nome inteiro.
    public static string Nome(Extrator tipo) => tipo==Extrator.Torre ? "Torre de cultivo" : tipo.ToString();
    static bool Masculino(Extrator tipo) => tipo is Extrator.Forno or Extrator.Silo or Extrator.Moinho;

    // Areia, ferro, vidro, trigo e farinha não têm plural.
    static bool SemPlural(Insumo tipo) => tipo is Insumo.Areia or Insumo.Ferro or Insumo.Vidro or Insumo.Trigo or Insumo.Farinha;
    static string Quantos(int n,Insumo tipo) => $"{n} {(SemPlural(tipo) ? "de " : "")}{Nome(tipo,n)}";

    static string Rotulo(Insumo tipo)
    {
        string nome=Nome(tipo,tipo is Insumo.Madeira or Insumo.Minerio ? 1 : 2);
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

    // O que cada construção faz, com o ritmo que os motores já dão.
    string Descricao(Peca p)
    {
        if (p==Peca.Galpao) return "Seis vagas e uma ponte rolante que leva e traz os itens";
        if (p==Peca.Trigo) return $"1 trigo a cada {Lavoura.MetrosPorGrao} m²   ·   Cresce em {Lavoura.Crescer} s, ou em {(Lavoura.Crescer+1)/2} s com chuva";
        if (p==Peca.Silo) return $"Guarda até {MaquinaMina.Silo} de trigo entre o campo e o moinho";
        var projeto=Inventario.Projeto(Maquina(p)!.Value);
        if (p==Peca.Torre) return $"{Lista(projeto.Lote.Saidas)} a cada {projeto.Segundos} s com a energia que sobra na grade";
        string tempo=$"a cada {projeto.Segundos/Fazenda.Bolsa.Ritmo} s";
        if (projeto.Segunda is {} outra) return $"{Lista(projeto.Lote.Saidas)} ou {Lista(outra.Saidas)} {tempo}";
        return (projeto.Lote.Entradas.Length==0 ? "" : Lista(projeto.Lote.Entradas)+"   →   ")+$"{Lista(projeto.Lote.Saidas)} {tempo}";
    }

    void TrocarReceita(MaquinaMina forno)
    {
        Fazenda.TrocarReceita(forno.Id);
        sons.Sinal(Mistura.Girar);
        Avisar($"{forno.Tipo} {forno.Id}: agora faz {Nome(forno.Produto.Tipo,2)}. O que havia dentro voltou ao inventário.");
    }

    void Informar(string? erro,string sucesso)
    {
        if (erro!=null) sons.Sinal(Mistura.Recusa);
        estadoBolsa.Text=erro ?? sucesso;
        estadoBolsa.AddThemeColorOverride("font_color",new Color(erro==null ? Verde : Coral));
    }

    void MostrarPagina(int qual)
    {
        paginaBolsa=qual;
        sons.Sinal(Mistura.Aba);
        AtualizarBolsa();
    }

    static string Comando(Producao m) => !m.Instalada ? "Construir" : m.Ligada ? "Pausar" : "Retomar";

    // A primeira vez constrói a máquina. As outras mexem no interruptor dela.
    string? Acionar(Extrator tipo)
    {
        var m=Fazenda.Bolsa.Maquina(tipo);
        bool pronta=m.Instalada;
        var erro=Fazenda.Bolsa.Acionar(tipo);
        if (erro!=null) return erro;
        if (pronta) Chave(m.Ligada); else sons.Agir(Mistura.Construir);
        return null;
    }

    void AcionarExtrator(Extrator tipo)
    {
        var b=Fazenda.Bolsa;
        if (!b.Maquina(tipo).Instalada && !exterior.NaBancada) return;
        Informar(Acionar(tipo),$"{tipo} {(b.Maquina(tipo).Ligada ? "em produção" : "em pausa")}. M para visitar.");
        AtualizarBolsa();
    }

    void AbrirBolsa(bool abrir)
    {
        sons.Sinal(abrir ? Mistura.Abrir : Mistura.Fechar);
        camada.Show();
        // A aba combina com o que está na mira.
        if (abrir) paginaBolsa=exterior.VistaCultivo ? 2 : exterior.VistaMina || exterior.NoGalpao>0 ? 1 : 0;
        mochila.Visible=exterior.PainelAberto=abrir;
        Input.MouseMode=abrir ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Captured;
        estadoBolsa.Text="";
        duracaoAviso=0;
        AtualizarInterface();
    }

    void Fabricar(int acao)
    {
        // A estufa pode ser posicionada de qualquer lugar, como faz a tecla N.
        if (acao==3) { Planejar(Peca.Estufa); return; }
        if (!exterior.NaBancada) return;
        var b=Fazenda.Bolsa;
        int lotes=acao==2 ? b.Lotes(Inventario.Serragem) : 1;
        var erro=acao==0 ? b.Construir() : b.Serrar(lotes);
        Informar(erro,acao==0 ? "Bancada construída! Agora você pode serrar madeira." : $"+{2*lotes} tábuas no inventário");
        if (erro==null && acao==0) sons.Agir(Mistura.Construir);
        else if (erro==null) Colher(Mistura.Machado);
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
        Texto(fundo,new(),16,altura<60 ? altura/2-23 : 7,300,26,18,texto:nome);
        return fundo;
    }

    // Custo ao lado do nome, descrição embaixo e quantas já existem no fim da linha.
    void LinhaDeProjeto(Control pagina,int y,int altura,Peca p)
    {
        var linha=Linha(pagina,y,Titulo(p),altura);
        int alto=altura/2-24;
        Label descricao=new(), noTerreno=new();
        var botao=new Button();
        Ingredientes(linha,Custo(p).Entradas,162,alto+2);
        Texto(linha,descricao,16,alto+25,430,20,14,Claro);
        Texto(linha,noTerreno,446,alto+25,100,20,14,Ouro,HorizontalAlignment.Right);
        Botao(linha,botao,p.ToString(),"",556,alto+6,232,36,()=>Planejar(p));
        projetos[p]=(descricao,noTerreno,botao);
    }

    void MontarBolsa()
    {
        Painel(mochila,"Inventario",860,622);
        mochila.Hide();
        Texto(mochila,tituloBolsa,28,14,270,42,28);
        string[] ids=["AbaBase","AbaMina","AbaCultivo"], nomes=["Carpintaria","Indústria","Cultivo"];
        for (int i=0;i<3;i++)
        {
            int qual=i;
            abasBolsa[i].ToggleMode=true;
            Botao(mochila,abasBolsa[i],ids[i],nomes[i],312+126*i,19,120,39,()=>MostrarPagina(qual));
        }
        Botao(mochila,new(),"FecharBolsa","I   Fechar",706,19,126,39,()=>AbrirBolsa(false));
        for (int i=0;i<Materiais.Length;i++)
        {
            var fundo=new Panel { Position=new(28+101.5f*i,74), Size=new(94,74) };
            fundo.AddThemeStyleboxOverride("panel",Caixa("204740","598573"));
            mochila.AddChild(fundo);
            totais[i]=(Figura(fundo,null,9,10,30,30),new(),new());
            Texto(fundo,totais[i].Total,42,7,50,36,20);
            Texto(fundo,totais[i].Nome,0,47,94,20,13,Claro,HorizontalAlignment.Center);
        }
        foreach (var pagina in paginasBolsa) mochila.AddChild(pagina);
        var (paginaBase,paginaMina,paginaCultivo)=(paginasBolsa[0],paginasBolsa[1],paginasBolsa[2]);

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

        for (int i=0;i<paginas[1].Length;i++) LinhaDeProjeto(paginaMina,161+52*i,48,paginas[1][i]);
        linha=Linha(paginaMina,473,"Pesquisa na torre do moinho",48);
        Texto(linha,estadoPesquisa,16,25,530,20,14,Claro);
        Botao(linha,new(),"IrPesquisa","U   Abrir pesquisa",556,6,232,36,()=>{ AbrirBolsa(false); AbrirPesquisa(); });

        for (int i=1;i<paginas[0].Length;i++) LinhaDeProjeto(paginaCultivo,161+60*(i-1),54,paginas[0][i]);
        (string Nome,Label Estado,string Id,string Ir,System.Action Acao)[] lugares=
        [
            ("Moinho",estadoMoinho,"IrMoinho","Ir ao moinho",()=>{ AbrirBolsa(false); VisitarLinha(17); }),
            ("Mesa dos Mochis",estadoMesa,"IrMesa","Ir à mesa",()=>{ AbrirBolsa(false); Tecla(Key.Key6); }),
            ("Feira da porteira",estadoFeira,"VerFeira","O   Ver encomendas",()=>AbrirFeira(true))
        ];
        for (int i=0;i<lugares.Length;i++)
        {
            var (nome,estado,id,ir,acao)=lugares[i];
            linha=Linha(paginaCultivo,161+60*(paginas[0].Length-1+i),nome,54);
            Texto(linha,estado,16,27,530,20,14,Claro);
            Botao(linha,new(),id,ir,556,9,232,36,acao);
        }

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
        bool local=exterior.NaBancada;
        tituloBolsa.Text=local ? "Bancada" : "Inventário";
        for (int i=0;i<3;i++)
        {
            abasBolsa[i].SetPressedNoSignal(i==paginaBolsa);
            paginasBolsa[i].Visible=i==paginaBolsa;
        }
        for (int i=0;i<totais.Length;i++)
        {
            var tipo=(paginaBolsa==2 ? MateriaisDoCultivo : Materiais)[i];
            totais[i].Figura.Texture=Icones.Figura(Icones.De(tipo));
            totais[i].Total.Text=b.Quantidade(tipo).ToString();
            totais[i].Nome.Text=Rotulo(tipo);
        }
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
        var industria=Fazenda.Industria;
        foreach (var (p,(descricao,noTerreno,posicionar)) in projetos)
        {
            var (n,limite,oque)=p switch
            {
                Peca.Galpao => (industria.Galpoes.Count,Galpao.Maximo,"galpões"),
                Peca.Trigo => (industria.Lavouras.Count,Lavoura.Maximo,"campos"),
                _ => (industria.Quantas(Maquina(p)!.Value),Industria.Maximo,"máquinas")
            };
            descricao.Text=Descricao(p);
            noTerreno.Text=n==0 ? "" : $"{n} no terreno";
            Comandar(posicionar,"Posicionar "+Titulo(p).ToLowerInvariant(),semBancada ??
                ((Maquina(p)==null ? n : industria.Maquinas.Count)>=limite ? $"Limite de {oque} alcançado" :
                p==Peca.Padaria && industria.Galpoes.Count==0 ? "Construa antes um galpão" : Falta(Custo(p))));
        }
        estadoMoinho.Text=EstadoDaMaquina(industria.Moinho);
        var mesa=Fazenda.Mesa;
        estadoMesa.Text=mesa.Proxima is {} meta ? meta.Dica : $"{Porcoes(mesa.Total)}   ·   {mesa.Lanches} lanches servidos";
        var feira=Fazenda.Feira;
        estadoFeira.Text=feira.Entregas==0 || feira.ParaOutroLugar>0 ? feira.Dica : $"{feira.Entregas} entregas   ·   {feira.NoPrazo} no prazo   ·   +{feira.Ganho} créditos";
        estadoPesquisa.Text=$"{Fazenda.Pesquisa.Total}/{Pesquisa.Todas.Length} descobertas     ·     "+(Disponiveis is var prontas and > 0 ? $"{prontas} ao seu alcance" : $"{Fazenda.Pesquisa.Inspiracao} de inspiração");
        ajudaBolsa.Text=paginaBolsa>0 ? !b.Construida ? "H   Ir à bancada" : paginaBolsa==1 ?
                "M   Ir à mina          L   Ligar esteiras          Termine a linha na bancada para guardar a sobra" :
                "L   Ligar esteiras          Morango, pão e torta seguem até a mesa dos Mochis ou até a feira" :
            !b.Construida ? "Colete com E na clareira. A árvore fica à esquerda e a rocha à direita." :
            Fazenda.Horta.Etapa!=MontagemRural.Completa ? "Monte o poço com 9 e três toques em E. Depois, a estufa com 0 e dois toques em E." :
            $"H   Bancada          M   Extração          G   Logística          J   Última estufa          {Fazenda.Linha.Total} de {Logistica.Maximo} estufas";
    }
}
