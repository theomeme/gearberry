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
        monitor.Hide();
        alternarPainel.Text = "Máquinas";
        logistica.Visible = !logistica.Visible;
        aba.Text = logistica.Visible ? "Regras" : "G   Logística";
        resultadoCompra.Text = "";
        AtualizarTorre();
    }

    void ConstruirLote(int n)
    {
        var f = Fazenda;
        resultadoCompra.AddThemeColorOverride("font_color",new Color("ff9987"));
        var p = exterior.Capturar();
        if (!SetorCultivo.Livre(new(p.X,p.Z),f.Linha.Modulos.Count+n))
        {
            resultadoCompra.Text = "Você está no terreno da nova estufa. Saia para o corredor com J.";
            return;
        }
        var erro = f.Expandir(n);
        resultadoCompra.Text = erro ?? $"Ala oeste ampliada   ·   +{n}   ·   {4*n} tábuas e {3*n} pedras usadas";
        resultadoCompra.AddThemeColorOverride("font_color",new Color(erro == null ? Verde : "ff9987"));
        sons.Clicar();
        AtualizarTorre();
    }

    int Possiveis => System.Math.Min(Logistica.Maximo-Fazenda.Linha.Total,Fazenda.Bolsa.Lotes(Inventario.Estufa));

    void MontarLogistica()
    {
        Botao(torre,aba,"LogisticaTorre","G   Logística",510,20,125,38,AbrirLogistica);
        logistica.Position = new(20,180);
        logistica.Size = new(910,397);
        logistica.AddThemeStyleboxOverride("panel",Caixa("102e2b","102e2b"));
        torre.AddChild(logistica);
        Texto(logistica,new(),12,3,450,38,23,texto:"Ala oeste   /   Estufas");
        Texto(logistica,capacidade,415,6,480,32,17,Verde,HorizontalAlignment.Right);
        Texto(logistica,materiais,12,44,875,26,16,Claro);
        Botao(logistica,new(),"MaisUma","+1 estufa",12,82,149,41,()=>ConstruirLote(1));
        Botao(logistica,new(),"MaisDez","+10 estufas",172,82,167,41,()=>ConstruirLote(10));
        Botao(logistica,completar,"Maximo","",350,82,228,41,()=>ConstruirLote(Possiveis));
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
        Botao(logistica,new(),"VisitarAla","J   Ver estufas",12,339,207,39,()=>VisitarLinha(11));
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
            Avisar("Monte o poço (9) e a estufa (0) para ativar o distribuidor.");
            return;
        }
        if (torre.Visible) ExibirTorre(false);
        camada.Show();
        duracaoAviso=0;
        exterior.Ir(vista);
        AtualizarInterface();
    }

    void AtualizarLogistica()
    {
        var f=Fazenda;
        var l=f.Linha;
        var b=f.Celeiro;
        capacidade.Text=$"{l.Total} / {Logistica.Maximo} estufas    ·    {f.Horta.Colheitas} colheitas";
        materiais.Text=$"Por estufa   ·   4 tábuas + 3 pedras       Inventário   ·   {f.Bolsa.Quantidade(Insumo.Tabua)} tábuas e {f.Bolsa.Quantidade(Insumo.Pedra)} pedras      H   Bancada";
        completar.Text=$"Máximo   +{Possiveis}";
        completar.Disabled=Possiveis==0;
        enviar.Disabled=f.Horta.Etapa!=MontagemRural.Completa;
        enviar.Text=enviar.Disabled ? "Monte o poço (9) e a estufa (0)" : f.Horta.EnviarRede ? "Estufas → Celeiro   ·   Trocar" : "Estufas → Venda   ·   Trocar";
        for(int i=0;i<3;i++) preferir[i].SetPressedNoSignal((int)f.Central.Preferencia==i);
        int esperando=l.Pendentes+(f.Horta.Cultivo==Irrigacao.Ciclo ? 1 : 0);
        fluxo.Text=$"{esperando} à espera    ·    {l.EmTransito.Count} em trânsito    ·    {b.Estoque}/12 guardados";
        fluxo.AddThemeColorOverride("font_color",new Color(esperando>0 ? "ff9987" : Ouro));
        string regra=l.Modo switch
        {
            Divisao.Proporcional => "80/20   ·   Quatro entregas preferenciais em cinco",
            Divisao.Exclusiva => "Exclusiva   ·   Esperar pelo destino escolhido",
            Divisao.Inteligente => "Inteligente   ·   Menos receitas disponíveis",
            _ => "Preferencial   ·   Usar o outro destino se lotar"
        };
        modo.Text=regra+"   ›";
        string estado=!b.Automatico ? "Saída pausada no celeiro" : b.Estoque==0 ? "Aguardando estoque" :
            f.ProximaEntrega() is { } alvo ? $"Destino   ·   {alvo.Tipo} #{alvo.Id}" : "Sem destino livre na grade";
        string motivo=f.Central.FaltamRacoes() ? "Meta de rações ativa" :
            f.Central.Preferencia==Prioridade.Alternar && l.Modo!=Divisao.Inteligente ? "50/50   ·   Selecione um destino para priorizá-lo" : "Prioridade da torre";
        diagnostico.Text=$"{motivo}    •    {estado}\nColeta em 6 s    •    Uma saída a cada 4 s    •    Clique no modo para trocar";
    }
}
