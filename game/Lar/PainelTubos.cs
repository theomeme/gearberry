using Godot;

namespace Gearberry;

public sealed partial class DemoSolar
{
    readonly Panel editorTubos=new();
    readonly MapaTubos mapaTubos=new() { Name="Mapa",Position=new(20,82), Size=new(1120,440),
        ClipContents=true, MouseDefaultCursorShape=Control.CursorShape.Cross };
    readonly Button fecharRede=new();
    readonly Label tituloRede=new(), legendaRede=new();
    readonly Label ajudaTubos=new(), estadoTubos=new(), teclasRede=new();
    const string TeclasRede="R   Inverter curva      Z   Desfazer      Roda   Zoom      Arraste com o botão do meio   Mover mapa      F   Enquadrar      Esc   Fechar";

    void MontarEditorTubos()
    {
        Painel(editorTubos,"Tubulacao",1160,652);
        editorTubos.Hide();
        Texto(editorTubos,tituloRede,24,12,414,52,28,texto:"Rede de irrigação");
        Texto(editorTubos,estadoTubos,387,15,584,46,17,Verde,HorizontalAlignment.Right);
        Botao(editorTubos,fecharRede,"FecharTubos","P    Fechar",995,17,140,42,()=>FecharTubos());
        editorTubos.AddChild(mapaTubos);
        Texto(editorTubos,ajudaTubos,24,532,1116,32,17,Ouro);
        Texto(editorTubos,legendaRede,24,568,1100,28,15,Claro);
        Texto(editorTubos,teclasRede,24,601,1112,30,15,Creme);
    }

    void AbrirTubos(Camada camadaRede)
    {
        camada.Show();
        bool esteiras=camadaRede==Camada.Coleta;
        if(camadaRede==Camada.Mina)
        {
            if(Fazenda.Industria.Maquinas.Count==0)
            {
                Avisar("Construa uma máquina da mina com N antes de traçar esteiras.");
                return;
            }
            fecharRede.Text="L    Fechar";
            tituloRede.Text="Esteiras da mina";
            legendaRede.Text="S   Saída       E   Entrada       Verde   Leva a uma entrada       Coral   Sem destino       •       As setas mostram o sentido";
            MostrarEditor(camadaRede);
            return;
        }
        if(Fazenda.Horta.Etapa<MontagemRural.Aspersores)
        {
            Avisar("Monte a bomba no poço com 9 e três toques em E. Depois use P.");
            return;
        }
        if(esteiras && Fazenda.Horta.Etapa!=MontagemRural.Completa)
        {
            Avisar("Monte os aspersores e o coletor na estufa principal com 0 e E. Depois use V.");
            return;
        }
        fecharRede.Text=esteiras ? "V    Fechar" : "P    Fechar";
        tituloRede.Text=esteiras ? "Esteiras de coleta" : "Rede de irrigação";
        legendaRede.Text=esteiras ?
            "Verde   Ligado ao celeiro       Coral   Sem rota       Amarelo   Distribuidor ou prévia       •       As setas indicam o caminho até a doca" :
            "Azul   Ligado ao poço       Coral   Sem ligação       Amarelo   Junção ou prévia       •       Os cruzamentos unem os tubos";
        MostrarEditor(camadaRede);
    }

    void MostrarEditor(Camada camadaRede)
    {
        duracaoAviso=0;
        exterior.PainelAberto=editorTubos.Visible=true;
        Input.MouseMode=Input.MouseModeEnum.Visible;
        string Nova(string tecla,string nome,Descoberta d) => $"{tecla}   {nome}{(Fazenda.Pesquisa.Tem(d) ? "" : " (pesquisa)")}      ";
        teclasRede.Text=camadaRede==Camada.Mina ? Nova("C","Separador",Descoberta.Separador)+Nova("X","Esteira elevada",Descoberta.EsteiraElevada)+
            "R   Inverter curva      Z   Desfazer      Roda   Zoom      F   Enquadrar      Esc   Fechar" : TeclasRede;
        mapaTubos.Abrir(Fazenda,fonte,ajudaTubos,estadoTubos,camadaRede,exterior.Passa);
        AtualizarInterface();
    }

    public bool FecharTubos()
    {
        if(!editorTubos.Visible) return false;
        exterior.PainelAberto=editorTubos.Visible=false;
        Input.MouseMode=Input.MouseModeEnum.Captured;
        AtualizarInterface();
        return true;
    }
}
