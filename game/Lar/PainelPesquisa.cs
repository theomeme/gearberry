using Godot;
using System.Linq;

namespace Gearberry;

public sealed partial class DemoSolar
{
    sealed record Cartao(Panel Fundo, Label Nome, Label Custo, Button Acao);
    readonly Panel pesquisa = new();
    readonly Button abaPesquisa = new();
    readonly Label saldoPesquisa = new(), avisoPesquisa = new();
    readonly Cartao[] cartoes = new Cartao[Pesquisa.Todas.Length];
    readonly StyleBoxFlat cartaoComum = Caixa("1d4039","41655b"), cartaoPronto = Caixa("28524a","fbd694"), cartaoFeito = Caixa("245a48","7fcf97");

    int Disponiveis => Pesquisa.Todas.Count(d=>Fazenda.PodePesquisar(d)==null);

    void AbrirPesquisa()
    {
        if (!torre.Visible)
        {
            camada.Show();
            ExibirTorre(true);
        }
        bool abrir=!pesquisa.Visible;
        FecharPaginas();
        pesquisa.Visible=abrir;
        sons.Sinal(Mistura.Aba);
        abaPesquisa.Text=abrir ? "U   Regras" : "U   Pesquisa";
        avisoPesquisa.Text="";
        AtualizarTorre();
    }

    void FecharPaginas()
    {
        logistica.Hide();
        monitor.Hide();
        pesquisa.Hide();
        aba.Text="G   Logística";
        alternarPainel.Text="Máquinas";
        abaPesquisa.Text="U   Pesquisa";
    }

    void MontarPesquisa()
    {
        Botao(torre,abaPesquisa,"PesquisaTorre","U   Pesquisa",400,20,124,38,AbrirPesquisa);
        pesquisa.Name="Pesquisa";
        pesquisa.Position=new(20,180);
        pesquisa.Size=new(910,397);
        pesquisa.AddThemeStyleboxOverride("panel",Caixa("102e2b","102e2b"));
        torre.AddChild(pesquisa);
        Texto(pesquisa,new(),12,2,260,38,23,texto:"Pesquisa");
        Texto(pesquisa,saldoPesquisa,290,4,606,34,18,Ouro,HorizontalAlignment.Right);
        string[] ramos=["Fazenda","Indústria","Mochis"];
        for (int r=0;r<3;r++)
        {
            int y=46+r*99;
            Texto(pesquisa,new(),12,y,96,90,19,Verde,texto:ramos[r]);
            // A seta mostra que a segunda descoberta depende da primeira.
            Texto(pesquisa,new(),494,y,24,90,24,Claro,HorizontalAlignment.Center,"›");
            for (int k=0;k<2;k++) MontarCartao((Descoberta)(r*2+k),110+k*410,y);
        }
        Texto(pesquisa,avisoPesquisa,12,343,886,24,15,Ouro);
        Texto(pesquisa,new(),12,367,886,24,14,Claro,
            texto:$"Inspiração: +{Pesquisa.PorRacao} por ração, +{Pesquisa.PorBrinquedo} por brinquedo e +{Pesquisa.PorRodada} quando os cinco Mochis bebem.     •     Componentes: montadora da mina");
    }

    void MontarCartao(Descoberta d,int x,int y)
    {
        var p=Pesquisa.Projeto(d);
        var fundo=new Panel { Name=d.ToString(), Position=new(x,y), Size=new(380,90) };
        pesquisa.AddChild(fundo);
        var c=cartoes[(int)d]=new(fundo,new(),new(),new());
        Texto(fundo,c.Nome,13,5,230,28,18);
        Texto(fundo,new(),13,32,356,24,14,Claro,texto:p.Efeito);
        Texto(fundo,c.Custo,13,58,240,25,14,Ouro);
        Botao(fundo,c.Acao,"Descobrir"+d,"",254,53,116,30,()=>Descobrir(d),14);
    }

    void Descobrir(Descoberta d)
    {
        var p=Fazenda.Pesquisa;
        if (d==Descoberta.PostoTroca && p.Tem(d)) { p.AlternarTroca(); Chave(p.Trocar); }
        else if (d==Descoberta.BrinquedoMecanico && p.Tem(d)) { p.AlternarMecanicos(); Chave(p.Mecanicos); }
        else if (Fazenda.Pesquisar(d) is {} erro) { avisoPesquisa.Text=erro; sons.Sinal(Mistura.Recusa); return; }
        else avisoPesquisa.Text=d switch
        {
            Descoberta.SaidaRapida => "Saída rápida pronta. O celeiro abastece a grade em metade do tempo.",
            Descoberta.PostoTroca => "Posto de troca aberto. Os brotos vendidos agora viram componentes em vez de créditos.",
            Descoberta.Motores => "Motores reforçados. Todas as máquinas da extração e da mina trabalham em dobro.",
            Descoberta.Separador => "Separador pronto. Na mina, use L, aponte para uma esteira e escolha o item com C.",
            Descoberta.BrinquedoMecanico => "Brinquedo mecânico pronto. A oficina usa um componente do inventário em cada brinquedo.",
            _ => "Esteira elevada pronta. Na mina, use L e depois X. Suba pela escada para ver a carga sob os pés."
        };
        AtualizarTorre();
    }

    void AtualizarPesquisa()
    {
        var p=Fazenda.Pesquisa;
        int pecas=Fazenda.Bolsa.Quantidade(Insumo.Componente);
        saldoPesquisa.Text=$"{p.Inspiracao} de inspiração     •     {pecas} componente{(pecas==1 ? "" : "s")}     •     {p.Total}/{Pesquisa.Todas.Length}";
        foreach (var d in Pesquisa.Todas)
        {
            var c=cartoes[(int)d];
            var projeto=Pesquisa.Projeto(d);
            bool feita=p.Tem(d);
            string? falta=feita ? null : Fazenda.PodePesquisar(d);
            bool? ligada=!feita ? null : d==Descoberta.PostoTroca ? p.Trocar : d==Descoberta.BrinquedoMecanico ? p.Mecanicos : null;
            c.Nome.Text=projeto.Nome;
            c.Custo.Text=!feita ? Pesquisa.Requer(d) is {} antes && !p.Tem(antes) ? $"Requer {Pesquisa.Projeto(antes).Nome.ToLowerInvariant()}" :
                    $"{projeto.Inspiracao} inspiração  +  {projeto.Componentes} componentes" :
                d==Descoberta.PostoTroca ? p.Trocar ? $"{p.Brotos}/{Pesquisa.BrotosPorComponente} brotos na caixa" : "Venda por créditos" :
                d==Descoberta.BrinquedoMecanico ? !p.Mecanicos ? "Só brinquedos comuns" : pecas==0 ? "Sem componentes no inventário" : "Usa 1 componente por brinquedo" :
                "Em uso";
            c.Fundo.AddThemeStyleboxOverride("panel",feita ? cartaoFeito : falta==null ? cartaoPronto : cartaoComum);
            c.Acao.Visible=!feita || ligada!=null;
            c.Acao.Text=ligada==true ? "Desligar" : ligada==false ? "Ligar" : "Descobrir";
            c.Acao.Disabled=falta!=null;
            c.Acao.TooltipText=falta ?? "";
        }
    }
}
