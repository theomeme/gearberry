using Godot;

namespace Gearberry;

public sealed partial class DemoSolar
{
    readonly Panel logistica = new();
    readonly Label materiais = new();
    readonly Label capacidade = new(), diagnostico = new(), fluxo = new(), resultadoCompra = new();
    readonly Button aba = new(), modo = new(), enviar = new(), completar = new();
    readonly Button[] preferir = [new(),new(),new()];

    void AbrirLogistica()
    {
        if (!torre.Visible)
        {
            camada.Show();
            ExibirTorre(true);
        }
        bool abrir = !logistica.Visible;
        FecharPaginas();
        logistica.Visible = abrir;
        sons.Sinal(Mistura.Aba);
        aba.Text = logistica.Visible ? "Regras" : "G   Logística";
        resultadoCompra.Text = "";
        AtualizarTorre();
    }

    int Possiveis => System.Math.Min(Logistica.Maximo-Fazenda.Linha.Total,Fazenda.Bolsa.Lotes(Inventario.Estufa));

    void MontarLogistica()
    {
        Botao(torre,aba,"LogisticaTorre","G   Logística",534,20,124,38,AbrirLogistica);
        logistica.Position = new(20,180);
        logistica.Size = new(910,397);
        logistica.AddThemeStyleboxOverride("panel",Caixa("102e2b","102e2b"));
        torre.AddChild(logistica);
        Texto(logistica,new(),12,3,450,38,23,texto:"Construção   /   Estufas");
        Texto(logistica,capacidade,415,6,480,32,17,Verde,HorizontalAlignment.Right);
        Texto(logistica,materiais,12,44,875,26,16,Claro);
        Botao(logistica,new(),"MaisUma","Posicionar estufa",12,82,246,41,()=>Planejar(Peca.Estufa));
        Botao(logistica,completar,"Maximo","",268,82,310,41,()=>Planejar(Peca.Estufa,true));
        Botao(logistica,enviar,"EnviarLinha","",592,82,302,41,()=>Configurar(8));
        Texto(logistica,resultadoCompra,12,126,880,32,15,Verde);
        Texto(logistica,new(),12,165,310,36,22,texto:"Distribuidor");
        Texto(logistica,fluxo,265,166,630,34,16,Ouro,HorizontalAlignment.Right);
        string[] nomes = ["Alternar","Cozinha","Oficina"];
        for(int i=0;i<3;i++)
        {
            int indice=i;
            preferir[i].ToggleMode=true;
            Botao(logistica,preferir[i],"Preferir"+i,nomes[i],12+139*i,213,128,39,()=>Configurar(indice));
        }
        Botao(logistica,modo,"ModoLinha","",438,213,456,39,()=>{ Fazenda.Linha.Trocar(); AtualizarTorre(); });
        Texto(logistica,diagnostico,12,258,880,65,16,Claro);
        Botao(logistica,new(),"VisitarAla","J   Última estufa",12,339,207,39,()=>VisitarLinha(11));
        Botao(logistica,new(),"VisitarEntrada","Ver coleta",230,339,207,39,()=>VisitarLinha(12));
        Botao(logistica,new(),"VisitarSaida","K   Ver distribuidor",448,339,207,39,()=>VisitarLinha(13));
        Botao(logistica,new(),"VoltarRegras","Regras da torre",666,339,228,39,AbrirLogistica);
    }

    void VisitarLinha(int vista)
    {
        if (vista==13 && Fazenda.Horta.Etapa!=MontagemRural.Completa)
        {
            if (torre.Visible) ExibirTorre(false);
            camada.Show();
            Recusar("Monte o poço (9) e a estufa (0) para ativar o distribuidor.");
            return;
        }
        if (torre.Visible) ExibirTorre(false);
        camada.Show();
        duracaoAviso=0;
        sons.Sinal(Mistura.Aba);
        exterior.Ir(vista);
        AtualizarInterface();
    }

    static string Regra(Divisao modo) => modo switch
    {
        Divisao.Proporcional => "80/20",
        Divisao.Exclusiva => "Exclusiva",
        Divisao.Inteligente => "Inteligente",
        _ => "Preferencial"
    };

    void AtualizarLogistica()
    {
        var f=Fazenda;
        var l=f.Linha;
        var b=f.Celeiro;
        capacidade.Text=$"{l.Total} / {Logistica.Maximo} estufas    ·    {f.Horta.Colheitas} colheitas";
        materiais.Text=$"Por estufa   ·   4 tábuas + 3 pedras       Inventário   ·   {f.Bolsa.Quantidade(Insumo.Tabua)} tábuas e {f.Bolsa.Quantidade(Insumo.Pedra)} pedras      H   Bancada";
        resultadoCompra.Text="N   Construir no passeio     •     J   Ir ao campo durante a prévia     •     Cada clique confirma uma estufa";
        completar.Text=$"Em série   ·   até {Possiveis}";
        completar.Disabled=Possiveis==0;
        enviar.Disabled=f.Horta.Etapa!=MontagemRural.Completa;
        enviar.Text=enviar.Disabled ? "Monte o poço (9) e a estufa (0)" : f.Horta.EnviarRede ? "Estufas → Celeiro   ·   Trocar" : "Estufas → Venda   ·   Trocar";
        for(int i=0;i<3;i++) preferir[i].SetPressedNoSignal((int)f.Central.Preferencia==i);
        int esperando=l.Pendentes+(f.Horta.Cultivo==Irrigacao.Ciclo ? 1 : 0);
        int retidas=0;
        foreach(var caixa in l.EmTransito)
            if(caixa.Posicao is not {} p || f.Esteiras.Distancia(p)<0) retidas++;
        fluxo.Text=$"{esperando} à espera   ·   {l.EmTransito.Count-retidas-l.NaFila} em trânsito   ·   {l.NaFila} na fila   ·   {retidas} sem rota   ·   {b.Estoque}/12 guardados";
        fluxo.AddThemeColorOverride("font_color",new Color(esperando+retidas>0 ? "ff9987" : Ouro));
        string efeito=l.Modo switch
        {
            Divisao.Proporcional => "Quatro entregas preferenciais em cinco",
            Divisao.Exclusiva => "Esperar pelo destino escolhido",
            Divisao.Inteligente => "Menos receitas disponíveis",
            _ => "Usar o outro destino se lotar"
        };
        modo.Text=$"{Regra(l.Modo)}   ·   {efeito}   ›";
        string estado=!b.Automatico ? "Saída pausada no celeiro" : b.Estoque==0 ? "Aguardando estoque" :
            f.ProximaEntrega() is { } alvo ? $"Destino   ·   {alvo.Tipo} #{alvo.Id}" : "Sem destino livre na grade";
        string motivo=f.Central.FaltamRacoes() ? "Meta de rações ativa" :
            f.Central.Preferencia==Prioridade.Alternar && l.Modo!=Divisao.Inteligente ? "50/50   ·   Selecione um destino para priorizá-lo" : "Prioridade da torre";
        diagnostico.Text=$"{motivo}    •    {estado}\nColeta a 4 m/s    •    Uma saída a cada {b.Intervalo} s    •    V no passeio para editar esteiras";
    }
}
