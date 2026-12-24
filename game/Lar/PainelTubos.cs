using Godot;
using System.Collections.Generic;
using System.Linq;

namespace Gearberry;

// Camadas de água, coleta e indústria desenhadas sobre a fazenda.
public sealed partial class DemoSolar
{
    readonly Control editorTubos=new() { Name="Tubulacao",MouseFilter=Control.MouseFilterEnum.Ignore };
    readonly MapaTubos mapaTubos=new() { Name="Mapa",MouseDefaultCursorShape=Control.CursorShape.Cross };
    readonly MeshInstance3D malha=Campo.Malha();
    readonly List<(Camada Rede,Key Tecla,Button Botao,Label Extra)> ferramentas=new();
    static readonly (Key Tecla,string Atalho,string Nome,string Figura) Tracar=(Key.None,"","Traçar","ligar"), Curva=(Key.R,"R","Curva","curva"),
        Apagar=(Key.Delete,"Del","Remover","remover"), Desfazer=(Key.Z,"Z","Desfazer","desfazer");

    void MontarEditorTubos()
    {
        camada.AddChild(editorTubos);
        editorTubos.AddChild(mapaTubos);
        editorTubos.Hide();
        exterior.AddChild(malha);
        malha.Hide();
        mapaTubos.Montar(vista,(ShaderMaterial)malha.MaterialOverride,fonte,progresso,texto=>{ duracaoAviso=0; Dizer(texto); },som=>sons.Agir(som));
    }

    void MontarFerramentas()
    {
        void Barra(Camada rede,params (Key Tecla,string Atalho,string Nome,string Figura)[] lista)
        {
            var barra=NovaBarra("Ferramentas"+rede,lista.Length,rede);
            for(int i=0;i<lista.Length;i++)
            {
                var (tecla,atalho,nome,figura)=lista[i];
                var botao=new Button { ToggleMode=true };
                var extra=Ficha(barra,botao,i,$"{rede}{figura}",atalho,nome,Icones.Figura(figura),()=>mapaTubos.Acionar(tecla));
                ferramentas.Add((rede,tecla,botao,extra));
            }
        }
        Barra(Camada.Agua,Tracar,Curva,Apagar,Desfazer);
        Barra(Camada.Coleta,Tracar,Curva,(Key.Q,"Q","Destino","destino"),Apagar,Desfazer);
        Barra(Camada.Mina,Tracar,Curva,(Key.X,"X","Elevada","elevada"),(Key.C,"C","Separador","separador"),Apagar,Desfazer);
    }

    void AtualizarFerramentas()
    {
        foreach(var (rede,tecla,botao,extra) in ferramentas)
        {
            if(rede!=mapaTubos.Camada) continue;
            var (escolhida,texto,liberada)=mapaTubos.Estado(tecla);
            extra.Text=texto;
            extra.AddThemeColorOverride("font_color",new Color(escolhida ? "153b32" : liberada ? Ouro : "a1b7b0"));
            Destacar(botao,escolhida,liberada);
        }
    }

    void AbrirTubos(Camada rede)
    {
        camada.Show();
        string? falta=rede switch
        {
            Camada.Mina when !Fazenda.Industria.Obras().Any() => "Construa uma máquina, um campo ou um galpão com N antes de traçar esteiras.",
            Camada.Agua when Fazenda.Horta.Etapa<MontagemRural.Aspersores => "Monte a bomba no poço com 9 e três toques em E. Depois use P.",
            Camada.Coleta when Fazenda.Horta.Etapa!=MontagemRural.Completa => "Monte os aspersores e o coletor na estufa principal com 0 e E. Depois use V.",
            _ => null
        };
        if(falta!=null) { AtualizarInterface(); Recusar(falta); return; }
        sons.Sinal(Mistura.Aba);
        bool daGrade=Editando || voltarAGrade;
        FecharCamadas();
        Editando=false;
        voltarAGrade=daGrade;
        duracaoAviso=0;
        Sobrevoar();
        exterior.PainelAberto=editorTubos.Visible=malha.Visible=true;
        (string Titulo,string Primeira,string Segunda,string Terceira)=rede switch
        {
            Camada.Agua => ("Rede de água","Ligado ao poço","Sem ligação","Junção ou prévia"),
            Camada.Coleta => ("Esteiras de coleta","Chega ao celeiro","Sem rota","Distribuidor"),
            _ => ("Esteiras da indústria","Leva a uma entrada","Sem destino","Obstáculo no chão")
        };
        objetivo.Text=Titulo;
        string[] nomes=[Primeira,Segunda,Terceira], tons=[rede==Camada.Agua ? "4fc9ee" : "9ee49b","ff8a66",rede==Camada.Mina ? "e0452b" : "ffce77"];
        for(int i=0;i<3;i++)
        {
            legendas[i].Text=nomes[i];
            amostras[i].AddThemeStyleboxOverride("panel",Caixa(tons[i],"fff3d2",4));
        }
        mapaTubos.Abrir(Fazenda,rede,exterior.Passagem());
        Enquadrar();
        AtualizarInterface();
    }
}
