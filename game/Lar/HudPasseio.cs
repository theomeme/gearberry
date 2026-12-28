using Godot;
using System.Linq;
using static Gearberry.Passeio;

namespace Gearberry;

public sealed partial class DemoSolar
{
    readonly Control hud=new() { Name="HudPasseio" };
    readonly Label metaHud=new(), passoHud=new(), avisoHud=new(), tempoHud=new(), guiaHud=new();
    readonly Label[] recursosHud=[new(),new(),new(),new(),new()], nomesHud=[new(),new(),new(),new(),new()];
    readonly TextureRect[] figurasHud=new TextureRect[5];
    static readonly Insumo[] NaMina=[Insumo.Minerio,Insumo.Areia,Insumo.Ferro,Insumo.Vidro], NaFazenda=[Insumo.Madeira,Insumo.Pedra,Insumo.Tabua],
        NoCultivo=[Insumo.Trigo,Insumo.Farinha,Insumo.Morango,Insumo.Pao], NaMesa=[Insumo.Morango,Insumo.Pao,Insumo.Torta];
    // Na ordem do rodízio da tigela.
    static readonly string[] Mochis=["Amarelo","Azul","Preto","Branco","Cinza"];
    readonly Label tituloAlvo=new() { Name="Nome" }, estadoAlvo=new(), acaoAlvo=new() { Name="Acao" }, extraAlvo=new();
    readonly ProgressBar barraAlvo=new(), barraMeta=new();
    readonly Line2D conector=new() { Width=2, DefaultColor=new Color("fff0c9cf") };
    const int LarguraAtalhos=592;
    readonly Label fichaFeira=new();
    Panel cartao=null!, ponto=null!, mira=null!, painelMeta=null!, recursos=null!, atalhos=null!, relogio=null!, ajudaHud=null!, alerta=null!;

    static Panel BlocoHud(Control pai,string nome,int largura,int altura,string fundo="123630f2",string borda="8fb59baf",int raio=14)
    {
        var p=new Panel { Name=nome, Size=new(largura,altura) };
        var estilo=Caixa(fundo,borda,raio);
        estilo.ShadowSize=3;
        estilo.ShadowColor=new Color("10272245");
        p.AddThemeStyleboxOverride("panel",estilo);
        pai.AddChild(p);
        return p;
    }

    void MontarHud()
    {
        camada.AddChild(hud);
        painelMeta=BlocoHud(hud,"Objetivo",328,85);
        Texto(painelMeta,metaHud,17,7,294,29,21);
        Texto(painelMeta,passoHud,17,36,294,24,15,Ouro);
        Barra(painelMeta,barraMeta,66,Verde);
        barraMeta.Size=new(296,6);
        recursos=BlocoHud(hud,"Bolsa",470,62);
        for(int i=0;i<5;i++)
        {
            figurasHud[i]=Figura(recursos,null,14+92*i,8,24,24);
            Texto(recursos,recursosHud[i],43+92*i,4,63,32,20);
            Texto(recursos,nomesHud[i],5+92*i,36,92,20,13,Claro,HorizontalAlignment.Center);
        }
        // As mesmas fichas da vista de cima, em tamanho menor.
        atalhos=BlocoHud(hud,"Ferramentas",LarguraAtalhos,62);
        (string Tecla,string Nome,string Figura)[] telas=[("I","Inventário","mochila"),("B","Construir","obras"),("O","Feira","feira"),("U","Pesquisa","pesquisa"),("G","Logística","logistica"),("F1","Comandos","comandos")];
        for(int i=0;i<telas.Length;i++)
        {
            var tecla=BlocoHud(atalhos,"Tecla"+i,telas[i].Tecla.Length>1 ? 28 : 22,22,"315b50","789f87",6);
            tecla.Position=new(12+96*i,8);
            Texto(tecla,new(),0,0,(int)tecla.Size.X,22,13,Ouro,HorizontalAlignment.Center,telas[i].Tecla);
            Figura(atalhos,Icones.Figura(telas[i].Figura),44+96*i,7,24,24);
            Texto(atalhos,telas[i].Tecla=="O" ? fichaFeira : new(),8+96*i,34,96,22,14,Creme,HorizontalAlignment.Center,telas[i].Nome);
        }
        ajudaHud=BlocoHud(hud,"Guia",300,40);
        Texto(ajudaHud,guiaHud,6,0,288,40,14,Claro,HorizontalAlignment.Center);
        relogio=BlocoHud(hud,"Ritmo",262,40);
        Texto(relogio,tempoHud,0,0,262,40,14,Claro,HorizontalAlignment.Center);
        alerta=BlocoHud(hud,"Aviso",710,42,"193e36f7","f6ca78");
        Texto(alerta,avisoHud,8,0,694,42,15,Ouro,HorizontalAlignment.Center);
        hud.AddChild(conector);
        conector.AddPoint(Vector2.Zero);
        conector.AddPoint(Vector2.Zero);
        cartao=BlocoHud(hud,"Interacao",310,145,"102e2bf7","f5cb83");
        Texto(cartao,tituloAlvo,16,8,278,30,22);
        Texto(cartao,estadoAlvo,16,39,278,24,14,Claro);
        Barra(cartao,barraAlvo,68,Verde);
        barraAlvo.Size=new(278,5);
        var usar=BlocoHud(cartao,"TeclaE",30,29,"ffcf78","ffe6af",8);
        usar.Position=new(16,83);
        Texto(usar,new(),0,0,30,29,17,"193931",HorizontalAlignment.Center,"E");
        Texto(cartao,acaoAlvo,56,80,248,35,16,Ouro);
        Texto(cartao,extraAlvo,16,113,280,24,14,Verde);
        ponto=BlocoHud(hud,"Marcador",16,16,"ffca57","183b34",8);
        mira=BlocoHud(hud,"Mira",8,8,"fff9ed","17362e",4);
        void Ignorar(Node n)
        {
            if(n is Control c) c.MouseFilter=Control.MouseFilterEnum.Ignore;
            foreach(var filho in n.GetChildren()) Ignorar(filho);
        }
        Ignorar(hud);
    }

    void PosicionarHud(Vector2 area)
    {
        hud.Size=area;
        painelMeta.Position=new(18,18);
        recursos.Position=new(area.X-488,18);
        atalhos.Position=new((area.X-LarguraAtalhos)/2,area.Y-80);
        relogio.Position=new(area.X-280,area.Y-58);
        ajudaHud.Position=new(18,area.Y-58);
        alerta.Position=new((area.X-710)/2,area.Y-134);
        mira.Position=area/2-new Vector2(4,4);
    }

    bool direita=true;
    void PosicionarFoco()
    {
        alerta.Visible=duracaoAviso>0;
        ponto.Visible=cartao.Visible=conector.Visible=exterior.Foco!=Alvo.Nenhum;
        if(!cartao.Visible) { direita=true; return; }
        var a=exterior.OlharExterior.UnprojectPosition(exterior.Ancora);
        var area=hud.Size;
        ponto.Position=a-new Vector2(8,8);
        // Manter o cartão do mesmo lado enquanto houver espaço ao lado do alvo.
        const float margem=138;
        if (a.X<cartao.Size.X+margem+12) direita=true;
        if (a.X>area.X-cartao.Size.X-margem-12) direita=false;
        float x=direita ? a.X+margem : a.X-margem-cartao.Size.X;
        float y=Mathf.Clamp(a.Y-80,116,area.Y-282);
        cartao.Position=new(Mathf.Clamp(x,12,area.X-cartao.Size.X-12),y);
        conector.SetPointPosition(0,a);
        conector.SetPointPosition(1,cartao.Position+new Vector2(direita ? 0 : cartao.Size.X,72));
    }

    static string Porcoes(int n) => $"{n} {(n==1 ? "porção" : "porções")}";
    // As placas numeram os galpões pela ordem em que foram construídos.
    string NomeDoGalpao(Galpao g) => $"Galpão {Fazenda.Industria.Galpoes.IndexOf(g)+1}";
    string Vagas(Galpao g)
    {
        int livres=System.Array.FindAll(Fazenda.Industria.Dentro(g),static m=>m==null).Length;
        return livres==0 ? "Todas as vagas em uso" : livres==1 ? "1 vaga livre" : $"{livres} vagas livres";
    }

    // O que a máquina está fazendo e quanto já guardou.
    string EstadoDaMaquina(MaquinaMina m)
    {
        string guardado=$"{m.Saida}/{m.LimiteSaida} {Nome(m.Produto.Tipo,2)}";
        if (m.Armazena) return $"Guardado   ·   {guardado}";
        if (m.Cheia) return $"Saída cheia   ·   {guardado}";
        if (m.Falta() is {} insumo) return $"Falta {Nome(insumo)}   ·   {guardado}";
        // As torres andam com a sobra de energia. As outras, com os motores.
        double ritmo=m.Tipo==Extrator.Torre ? Fazenda.Industria.Luz : Fazenda.Bolsa.Ritmo;
        return ritmo<.05 ? $"Sem energia de sobra   ·   {guardado}" :
            $"+{Lista(m.Lote.Saidas)} em {System.Math.Ceiling((m.Segundos-m.Progresso)/ritmo)} s   ·   {guardado}";
    }

    void AtualizarPasseio()
    {
        var f=Fazenda;
        var b=f.Bolsa;
        var h=f.Horta;
        var c=f.Celeiro;
        bool pronto=h.Etapa==MontagemRural.Completa;
        string etapa=h.Etapa switch {
            MontagemRural.Bomba=>"Instalar bomba",
            MontagemRural.Painel=>"Montar painel solar",
            MontagemRural.Tubo=>"Ativar bomba",
            MontagemRural.Aspersores=>"Instalar aspersores",
            MontagemRural.Coletor=>"Instalar coletor", _=>"" };
        bool poco=h.Etapa<MontagemRural.Aspersores;
        bool semTubo=!poco && !f.Tubos.Ligada(f.Linha,0);
        var industria=f.Industria;
        var galpao=industria.GalpaoPorId(exterior.NoGalpao);
        bool cultivo=exterior.VistaCultivo, fabrica=exterior.VistaMina || cultivo || galpao!=null;
        var banho=exterior.NoLago;
        bool naAgua=banho>=Banho.Vau, noLago=banho!=Banho.Fora;
        // A faixa da esquerda só aparece quando o lugar tem comandos próprios.
        guiaHud.Text=exterior.Dentro ? "6   Mochis      7   Casa      8   Varanda" :
            exterior.NaFeira ? "O   Encomendas      L   Ligar esteiras" :
            naAgua ? "Shift   Nadar rápido      C   Mergulhar" :
            fabrica ? "N   Construir      L   Ligar esteiras" :
            exterior.VistaExtracao ? "H   Bancada      M   Mina" :
            pronto ? "" : "WASD   Andar      Mouse   Olhar      E   Usar";
        ajudaHud.Visible=guiaHud.Text!="";
        var feira=f.Feira;
        int esperando=feira.Fregueses.Count(static c=>c.NoBalcao), naBolsa=f.PodeEntregar();
        metaHud.Text=exterior.Dentro ? "Casa dos Mochis" : exterior.NaFeira ? "Feira da porteira" : noLago ? "Lago da fazenda" : galpao!=null ? NomeDoGalpao(galpao) : cultivo ? "Cultivo" : exterior.VistaMina ? "Indústria" : exterior.VistaExtracao ? "Extração" : pronto ? $"Fazenda   ·   {f.Linha.Total} estufa"+(f.Linha.Total==1?"":"s") : $"Primeira colheita   ·   {(int)h.Etapa+1}/5";
        bool casaLigada=Bebedouro.Ligado(f), daGrade=Bebedouro.PelaGrade(f), comSede=!casaLigada && !daGrade;
        passoHud.Text=exterior.Dentro ? !comSede ? $"Água {f.Bebedouro.Agua}/{Bebedouro.Capacidade}     •     "+(f.Mesa.Total>0 ? $"Mesa {Porcoes(f.Mesa.Total)}" : "F   Bolinha") :
                poco ? "9   Montar o poço     •     F   Bolinha" : "P   Ligar o poço à tigela" :
            exterior.NaFeira ? feira.Aberta ? $"No balcão {esperando}/{feira.Lugares}     •     Entregas {feira.Entregas}" : "Abre com a primeira colheita de comida" :
            noLago ? banho switch
            {
                Banho.Mergulho => "Solte C para voltar à superfície",
                Banho.Nadando => "Segure C para ver o fundo",
                Banho.Vau => "Ainda dá pé. O fundo desce para o meio",
                _ => "Entre na água para nadar"
            } :
            galpao!=null ? $"{Vagas(galpao)}     •     Ponte {galpao.Uso:0%}" :
            cultivo ? f.Mesa.Proxima is {} meta ? $"Meta   •   {meta.Nome}" : $"{f.Mesa.Lanches} lanches servidos" :
            exterior.VistaMina ? $"Componentes {b.Quantidade(Insumo.Componente)}   •   "+(f.Industria.Parados>0 ? $"{f.Industria.Parados} na fila" : $"{f.Industria.Volumes.Count} em trânsito") :
            exterior.VistaExtracao ? $"Estufas possíveis   •   {b.Lotes(Inventario.Estufa)}" :
            semTubo ? "P   Ligar o poço à estufa 1" :
            pronto && h.EnviarRede && !f.Esteiras.Ligada(f.Linha,0) ? "V   Ligar estufa 1 ao celeiro" :
            pronto && comSede ? "P   Levar água aos Mochis" :
            f.Linha.NaFila>0 ? $"Fila {f.Linha.NaFila}   •   Celeiro {c.Estoque}/{Celeiro.Capacidade}" :
            pronto ? $"Colheitas {h.Colheitas}   •   Celeiro {c.Estoque}/{Celeiro.Capacidade}" :
            $"{etapa}     •     {(poco ? "9   Ir ao poço" : "0   Ir à estufa")}";
        barraMeta.Value=pronto ? (double)c.Estoque/Celeiro.Capacidade : (int)h.Etapa/5.0;
        barraMeta.Visible=!exterior.Dentro && !exterior.NaFeira && !noLago && !exterior.VistaExtracao && !fabrica;
        bool comida=cultivo || galpao!=null && System.Array.Exists(industria.Dentro(galpao),m=>m?.Tipo==Extrator.Padaria);
        var lista=exterior.NaFeira ? NaMesa : exterior.Dentro ? cultivo ? NaMesa : NaFazenda : comida ? NoCultivo : fabrica ? NaMina : NaFazenda;
        for(int i=0;i<4;i++)
        {
            bool material=i<lista.Length;
            nomesHud[i].Text=material ? Rotulo(lista[i]) : "Créditos";
            recursosHud[i].Text=material ? b.Quantidade(lista[i]).ToString() : Resumir(f.Creditos);
            figurasHud[i].Texture=Icones.Figura(material ? Icones.De(lista[i]) : "creditos");
        }
        recursosHud[3].AddThemeFontSizeOverride("font_size",recursosHud[3].Text.Length>5 ? 17 : 20);
        figurasHud[4].Texture=Icones.Figura("inspiracao");
        // O brilho avisa que os dois custos de alguma descoberta já estão pagos.
        nomesHud[4].Text="Inspiração";
        recursosHud[4].Text=f.Pesquisa.Inspiracao.ToString();
        int prontas=Disponiveis;
        recursosHud[4].AddThemeColorOverride("font_color",new Color(prontas>0 ? Ouro : Creme));
        // O número é de quem espera. O brilho avisa que você já tem algo do pedido.
        fichaFeira.Text=esperando>0 ? $"Feira  {esperando}" : "Feira";
        fichaFeira.AddThemeColorOverride("font_color",new Color(naBolsa>0 ? Ouro : Creme));
        tempoHud.Text=$"Espaço  {(pausada ? "Retomar" : "Pausa")}    R  {ritmo}×    Esc  Menu";
        PosicionarFoco();
        void Mostrar(string nome,string estado,string usar,string extra,double valor=-1)
        {
            tituloAlvo.Text=nome;
            estadoAlvo.Text=estado;
            acaoAlvo.Text=usar;
            extraAlvo.Text=extra;
            barraAlvo.Visible=valor>=0;
            barraAlvo.Value=valor;
        }
        void MostrarMaquina(MaquinaMina m,string nome,string extra)
        {
            var (recolher,abastecer)=f.Manual(m);
            Mostrar(nome,EstadoDaMaquina(m),
                recolher>0 && abastecer>0 ? "Recolher e abastecer" : recolher>0 ? $"Recolher {Quantos(recolher,m.Produto.Tipo)}" :
                abastecer>0 ? "Abastecer à mão" : m.Armazena ? "Silo vazio" : m.Falta() is {} falta ? $"Sem {Nome(falta)} para abastecer" : "Nada para carregar",
                extra,m.Armazena ? m.Saida/(double)m.LimiteSaida : m.Progresso/m.Segundos);
        }
        string rota=h.EnviarRede ? "Q   Vender próximos brotos" : "Q   Enviar ao celeiro";
        switch(exterior.Foco)
        {
            case Alvo.Poco:
                string bomba=semTubo ? "Sem ligação à 1" : !h.BombaLigada ? "Desligado" : f.Chuva ? "Sem sol" : h.Agua==Irrigacao.Capacidade ? "Cheio" :
                    h.Transporte<Irrigacao.Bombeamento ? "Bombeando" : "Em trânsito";
                Mostrar("Poço de água",poco ? $"Montagem   •   {(int)h.Etapa}/3 etapas" : $"{bomba}   •   Água {h.Agua}/{Irrigacao.Capacidade}",
                    poco ? etapa : h.BombaLigada ? "Desligar bomba" : "Ligar bomba",
                    poco ? "Kit inicial gratuito" : "P   Tubulações     0   Estufa",poco ? (int)h.Etapa/3.0 : h.Agua==Irrigacao.Capacidade ? 1 : h.Transporte/Irrigacao.Percurso);
                break;
            case Alvo.Estufa:
            case Alvo.Modulo:
                bool principal=exterior.NaEstufa;
                var planta=principal ? h : f.Linha.Modulos[exterior.Modulo];
                bool ligada=f.Tubos.Ligada(f.Linha,principal ? 0 : exterior.Modulo+1);
                string fase=!ligada ? "Sem tubo" : planta.PausaLocal || !h.CultivoLigado ? "Pausada" : planta.Cultivo==0 ? "Aguardando água" :
                    planta.Cultivo<Irrigacao.Rega ? "Irrigando" : planta.Cultivo<Irrigacao.Crescimento ? "Crescendo" :
                    planta.Cultivo<Irrigacao.Ciclo ? "Colhendo" : "Celeiro cheio";
                if(!pronto) Mostrar("Estufa principal",poco ? "Falta ligar o poço" : semTubo ? "Sem tubo   •   P   Conectar" : "Montagem do cultivo",
                    poco ? "Ver orientação" : etapa,poco ? "9   Ir ao poço" : "Kit inicial gratuito",(int)h.Etapa/5.0);
                else Mostrar(principal ? "Estufa principal" : $"Estufa {exterior.Modulo+2}",$"{fase}   •   Água {planta.Agua}/{Irrigacao.Capacidade}",
                    principal ? h.CultivoLigado ? "Pausar todo o cultivo" : "Retomar todo o cultivo" :
                    planta.PausaLocal ? "Retomar esta estufa" : "Pausar esta estufa",!ligada ? "P   Conectar ao poço" :
                    !f.Esteiras.Ligada(f.Linha,principal ? 0 : exterior.Modulo+1) ? "V   Traçar esteira     Q   Destino" : principal ? rota : "P   Tubos     0   Estufa principal",planta.Cultivo/Irrigacao.Ciclo);
                break;
            case Alvo.Celeiro:
                Mostrar("Celeiro",$"{c.Estoque}/{Celeiro.Capacidade} brotos   •   {(c.Automatico ? "Automático" : "Em pausa")}",
                    c.Automatico ? "Pausar distribuição" : "Retomar distribuição",pronto ? rota : "9   Montar o poço",(double)c.Estoque/Celeiro.Capacidade);
                break;
            case Alvo.Torre:
                Mostrar("Torre do moinho",$"Prioridade   •   {f.Central.Efetiva()}","Abrir central",prontas>0 ? $"U   Pesquisa   •   {prontas} ao alcance" : "U   Pesquisa     G   Logística");
                break;
            case Alvo.Distribuidor:
                Mostrar("Distribuidor",$"{Regra(f.Linha.Modo)}   •   {f.Linha.EmTransito.Count} em trânsito","Abrir logística","J   Visitar estufas");
                break;
            case Alvo.Bebedouro:
                var tigela=f.Bebedouro;
                string agua=!casaLigada ? daGrade ? "Bomba da grade" : "Sem tubo" : !h.BombaLigada ? "Bomba desligada" : tigela.Agua==Bebedouro.Capacidade ? "Cheia" : f.Chuva ? "Sem sol" : "Enchendo";
                Mostrar("Água dos Mochis",$"Tigela {tigela.Agua}/{Bebedouro.Capacidade}   •   {agua}",poco ? "Ver orientação" : casaLigada ? "Ver a tubulação" : "Ligar ao poço",
                    tigela.Agua>0 ? $"Próximo a beber   •   {Mochis[tigela.Vez]}" : comSede ? "Os Mochis estão com sede" : "A primeira porção vem aí",(double)tigela.Agua/Bebedouro.Capacidade);
                break;
            case Alvo.Mochi:
                Mostrar("Mochi "+Mochis[exterior.MochiProximo].ToLowerInvariant(),casa.Fazendo(exterior.MochiProximo,comSede),"Fazer carinho","F   Jogar a bolinha");
                break;
            case Alvo.Bancada:
                Mostrar("Bancada",b.Construida ? "Pronta para fabricar" : "4 madeiras + 2 pedras","Abrir bancada","I   Inventário");
                break;
            case Alvo.Fonte:
                var fonte=exterior.AlvoColeta!;
                bool arvore=fonte.Tipo==Insumo.Madeira;
                int falta=b.Restante(fonte.Id,f.Tempo);
                Mostrar(arvore ? "Árvore" : "Rocha",falta>0 ? $"Reposição em {falta} s" : $"+{Inventario.Rendimento(fonte.Tipo)} {(arvore ? "madeiras" : "pedras")}",
                    falta>0 ? "Consultar reposição" : arvore ? "Cortar árvore" : "Quebrar rocha","H   Ir à bancada",1-falta/(double)Inventario.Reposicao);
                break;
            case Alvo.Mina:
                var m=industria.PorId(exterior.MaquinaProxima)!;
                MostrarMaquina(m,$"{Nome(m.Tipo)} {m.Id}",(m.TemOutraReceita ? $"Q  {Rotulo(Inventario.Lote(m.Tipo,!m.Segunda).Saidas[0].Tipo)}    " : "")+
                    (m.Galpao>0 ? "" : "L  Ligar    ")+"Del  Desmontar");
                break;
            case Alvo.Moinho:
                MostrarMaquina(industria.Moinho,"Moinho","L   Ligar esteiras");
                break;
            case Alvo.Galpao:
                var casaDeVidro=industria.GalpaoPorId(exterior.ObraProxima)!;
                var (leva,traz)=f.Manual(casaDeVidro);
                Mostrar(NomeDoGalpao(casaDeVidro),$"{Vagas(casaDeVidro)}   ·   Ponte {casaDeVidro.Uso:0%}",
                    leva>0 && traz>0 ? "Recolher e abastecer" : leva>0 ? $"Recolher {leva} {(leva==1 ? "item" : "itens")}" : traz>0 ? "Abastecer o balcão" : "Nada para carregar",
                    "N  Construir    L  Ligar    Del  Desmontar",casaDeVidro.Uso);
                break;
            case Alvo.Lavoura:
                var campo=industria.LavouraPorId(exterior.ObraProxima)!;
                double feito=campo.Maduro ? campo.Colhido/campo.Largura : campo.Crescimento/Lavoura.Crescer;
                string cacamba=$"Caçamba {campo.Saida}/{Lavoura.Cacamba}";
                Mostrar($"Campo de {campo.Largura} por {campo.Fundura} m",(campo.Esperando ? "Pórtico esperando" : campo.Maduro ? $"Colhendo {feito:0%}" :
                    $"Crescendo {feito:0%}"+(f.Chuva ? " com chuva" : ""))+$"   ·   {cacamba}",
                    campo.Saida>0 ? $"Recolher {Quantos(campo.Saida,Insumo.Trigo)}" : "Caçamba vazia","L   Ligar ao moinho     Del   Desmontar",feito);
                break;
            case Alvo.Mesa:
                var mesa=f.Mesa;
                int cabem=f.PodeServir();
                Mostrar("Mesa dos Mochis",mesa.Servindo ? "Hora do lanche" : mesa.Total<Mesa.Minimo ? $"{Porcoes(mesa.Total)}   ·   O lanche começa com {Mesa.Minimo}" :
                    mesa.Falta>0 ? $"{Porcoes(mesa.Total)}   ·   Lanche em {System.Math.Ceiling(mesa.Falta)} s" : $"{Porcoes(mesa.Total)}   ·   Chamando os Mochis",
                    cabem>0 ? $"Servir {Porcoes(cabem)}" : "Nada para servir",mesa.Proxima is {} proxima ? $"Meta   ·   {proxima.Nome}   ·   +{proxima.Premio} cr" : $"{mesa.Lanches} lanches servidos",
                    mesa.Total/(double)(Mesa.Limite*Mesa.Cardapio.Length));
                break;
            case Alvo.Feira:
                var quem=feira.Fregueses.Find(c=>c.Lugar==exterior.LugarProximo && c.NoBalcao);
                string usar=naBolsa>0 ? $"Entregar {Itens(naBolsa)}" : esperando>0 ? "Nada do pedido com você" : "Ninguém no balcão";
                if (quem==null) Mostrar("Feira",feira.Aberta ? LugarVazio(exterior.LugarProximo).Replace("\n","   ·   ") : "Abre com a primeira colheita",usar,"O   Encomendas");
                else Mostrar(Barraca.Nome(quem),string.Join("   ·   ",quem.Itens.Select(static i=>$"{i.Tem}/{i.Pede} {Nome(i.Tipo,i.Pede)}")),usar,
                    $"{Prazo(quem)}   ·   {quem.Valor+(quem.Resta>0 ? quem.Gorjeta : 0)} cr",quem.Resta/quem.Prazo);
                break;
            case Alvo.Loja:
                var enfeites=f.Decoracao;
                int guardados=enfeites.Total-enfeites.Postos.Count;
                Mostrar("Loja de enfeites",enfeites.Total==0 ? "Para o jardim, a casa e a trilha" : $"{guardados} no estoque   ·   {enfeites.Postos.Count} no terreno",
                    "Ver enfeites","N   Colocar na fazenda");
                break;
            case Alvo.Extrator:
                var tipo=exterior.ExtratorProximo!.Value;
                var maquina=b.Maquina(tipo);
                Mostrar(tipo.ToString(),EstadoExtracao(b,tipo),Comando(maquina),maquina.Instalada ? "I   Controlar produção" : "H   Ir à bancada",
                    maquina.Instalada ? maquina.Progresso/Producao.Ciclo : -1);
                break;
        }
    }
}
