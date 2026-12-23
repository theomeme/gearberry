using Godot;
using static Gearberry.Passeio;

namespace Gearberry;

public sealed partial class DemoSolar
{
    readonly Control hud=new() { Name="HudPasseio" };
    readonly Label metaHud=new(), passoHud=new(), avisoHud=new(), tempoHud=new(), guiaHud=new();
    readonly Label[] recursosHud=[new(),new(),new(),new(),new()], nomesHud=[new(),new(),new(),new(),new()];
    static readonly Insumo[] NaMina=[Insumo.Minerio,Insumo.Areia,Insumo.Ferro,Insumo.Vidro], NaFazenda=[Insumo.Madeira,Insumo.Pedra,Insumo.Tabua];
    readonly Label tituloAlvo=new() { Name="Nome" }, estadoAlvo=new(), acaoAlvo=new() { Name="Acao" }, extraAlvo=new();
    readonly ProgressBar barraAlvo=new(), barraMeta=new();
    readonly Line2D conector=new() { Width=2, DefaultColor=new Color("fff0c9cf") };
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
        recursos=BlocoHud(hud,"Bolsa",470,68);
        string[] cores={"f5c088","c6d9e8",Verde,Ouro,"f3b6d3"};
        for(int i=0;i<5;i++)
        {
            Texto(recursos,nomesHud[i],94*i,6,94,23,13,cores[i],HorizontalAlignment.Center);
            Texto(recursos,recursosHud[i],94*i,25,94,36,22,Creme,HorizontalAlignment.Center);
        }
        atalhos=BlocoHud(hud,"Ferramentas",660,52);
        string[] teclas={"I","H","M","G","U","B"};
        string[] nomes={"Inventário","Bancada","Extração","Logística","Pesquisa","Grade"};
        for(int i=0;i<6;i++)
        {
            var tecla=BlocoHud(atalhos,"Tecla"+i,27,28,"315b50","789f87",7);
            tecla.Position=new(13+108*i,12);
            Texto(tecla,new(),0,0,27,28,15,Ouro,HorizontalAlignment.Center,teclas[i]);
            Texto(atalhos,new(),46+108*i,8,78,36,14,Creme,texto:nomes[i]);
        }
        ajudaHud=BlocoHud(hud,"Guia",288,52);
        Texto(ajudaHud,guiaHud,6,0,276,52,14,Claro,HorizontalAlignment.Center);
        relogio=BlocoHud(hud,"Ritmo",270,52);
        Texto(relogio,tempoHud,0,1,270,50,14,Claro,HorizontalAlignment.Center);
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
        atalhos.Position=new((area.X-660)/2,area.Y-69);
        relogio.Position=new(area.X-288,area.Y-69);
        ajudaHud.Position=new(18,area.Y-69);
        alerta.Position=new((area.X-710)/2,area.Y-124);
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
        guiaHud.Text=exterior.Dentro ? "6   Mochis     7   Casa     8   Varanda" :
            exterior.VistaMina ? "N Construir   L Esteiras   B Grade" :
            pronto ? "P Tubos   V Esteiras   N Obra   J Estufas" : "WASD   Andar     Tab   Ocultar HUD";
        metaHud.Text=exterior.Dentro ? "Casa dos Mochis" : exterior.VistaMina ? "Mineração" : exterior.VistaExtracao ? "Extração" : pronto ? $"Fazenda   ·   {f.Linha.Total} estufa"+(f.Linha.Total==1?"":"s") : "Primeira colheita";
        passoHud.Text=exterior.Dentro ? "F   Bolinha     •     Porta verde para sair" :
            exterior.VistaMina ? $"Componentes {b.Quantidade(Insumo.Componente)}   •   "+(f.Industria.Parados>0 ? $"{f.Industria.Parados} na fila" : $"{f.Industria.Volumes.Count} em trânsito") :
            exterior.VistaExtracao ? $"Estufas possíveis   •   {b.Lotes(Inventario.Estufa)}" :
            semTubo ? "P   Ligar o poço à estufa 1" :
            pronto && h.EnviarRede && !f.Esteiras.Ligada(f.Linha,0) ? "V   Ligar estufa 1 ao celeiro" :
            f.Linha.NaFila>0 ? $"Fila {f.Linha.NaFila}   •   Celeiro {c.Estoque}/{Celeiro.Capacidade}" :
            pronto ? $"Colheitas {h.Colheitas}   •   Celeiro {c.Estoque}/{Celeiro.Capacidade}" :
            $"{(int)h.Etapa+1}/5    {(poco ? "9   Poço" : "0   Estufa")}    •    {etapa}";
        barraMeta.Value=pronto ? (double)c.Estoque/Celeiro.Capacidade : (int)h.Etapa/5.0;
        barraMeta.Visible=!exterior.Dentro && !exterior.VistaExtracao && !exterior.VistaMina;
        bool mina=exterior.VistaMina && !exterior.Dentro;
        var lista=mina ? NaMina : NaFazenda;
        for(int i=0;i<4;i++)
        {
            nomesHud[i].Text=i<lista.Length ? Rotulo(lista[i]) : "Créditos";
            recursosHud[i].Text=(i<lista.Length ? b.Quantidade(lista[i]) : f.Creditos).ToString();
        }
        // O brilho avisa que os dois custos de alguma descoberta já estão pagos.
        nomesHud[4].Text="Inspiração";
        recursosHud[4].Text=f.Pesquisa.Inspiracao.ToString();
        int prontas=Disponiveis;
        recursosHud[4].AddThemeColorOverride("font_color",new Color(prontas>0 ? Ouro : Creme));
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
                Mostrar("Distribuidor",$"{f.Linha.Modo}   •   {f.Linha.EmTransito.Count} em trânsito","Abrir logística","J   Visitar estufas");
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
                var m=f.Industria.PorId(exterior.MaquinaProxima)!;
                var (recolher,abastecer)=f.Manual(m);
                string produto=Nome(m.Produto.Tipo,2);
                string guardado=$"{m.Saida}/{m.LimiteSaida} {produto}";
                double resta=System.Math.Ceiling((Producao.Ciclo-m.Progresso)/b.Ritmo);
                Mostrar($"{m.Tipo} {m.Id}",m.Cheia ? $"Saída cheia   ·   {guardado}" : m.Falta() is {} insumo ? $"Falta {Nome(insumo)}   ·   {guardado}" :
                    $"+{Lista(m.Lote.Saidas)} em {resta} s   ·   {guardado}",
                    recolher>0 && abastecer>0 ? "Recolher e abastecer" : recolher>0 ? $"Recolher {recolher} {Nome(m.Produto.Tipo,recolher)}" :
                    abastecer>0 ? "Abastecer à mão" : m.Falta() is {} f2 ? $"Sem {Nome(f2)} para abastecer" : "Nada para carregar",
                    (m.Tipo==Extrator.Forno ? $"Q  {(m.Vidro ? "Ferro" : "Vidro")}    " : "")+"L  Ligar    Del  Desmontar",m.Progresso/Producao.Ciclo);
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
