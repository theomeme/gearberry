using Godot;

namespace Gearberry;

public sealed partial class DemoSolar
{
    readonly Panel torre = new(), monitor = new();
    readonly Button alternarPainel = new();
    readonly VBoxContainer linhas = new();
    readonly Label[] leituras = [new(),new(),new(),new()];
    readonly Label[] motivos = [new(),new(),new()];
    readonly Label destino = new(), situacaoTorre = new();
    readonly Button[] ajustes = [new(),new(),new(),new(),new(),new()];
    readonly Button meta = new(), limite = new(), rota = new();

    void Interagir(Key tecla)
    {
        camada.Show();
        duracaoAviso = 0;
        exterior.Mirar(Fazenda,false);
        var h = Fazenda.Horta;
        if (tecla == Key.Q)
        {
            if (Fazenda.Industria.PorId(exterior.MaquinaProxima) is {} m)
            {
                if (m.TemOutraReceita) TrocarReceita(m); else Recusar($"{Nome(m.Tipo)} tem uma receita só.");
                AtualizarInterface();
                return;
            }
            if (!exterior.NaEstufa && exterior.Modulo<0 && !exterior.NoCeleiro) Recusar("Para mudar o destino, vá à estufa (0) ou ao celeiro (3).");
            else if (h.Etapa != MontagemRural.Completa) Recusar("Termine a montagem do poço (9) e da estufa (0) antes de escolher o destino.");
            else
            {
                h.AlternarDestino();
                Chave(h.EnviarRede);
                Avisar(h.EnviarRede ? "Destino geral • Celeiro     V   Conferir esteiras" : "Destino geral • Venda");
            }
        }
        else if (exterior.Foco == Passeio.Alvo.Bebedouro)
        {
            AbrirTubos(Camada.Agua);
            return;
        }
        else if (exterior.Foco == Passeio.Alvo.Mochi)
        {
            casa.Acariciar(exterior.MochiProximo);
            AtualizarInterface();
            return;
        }
        else if (exterior.Foco == Passeio.Alvo.Mesa)
        {
            int n = Fazenda.Servir();
            sons.Agir(n>0 ? Mistura.Colocar : Mistura.Recusa);
            Avisar(n>0 ? $"{Porcoes(n)} na mesa dos Mochis." : Fazenda.Mesa.Proxima?.Dica ?? "Morango, pão e torta vão à mesa.",n>0 ? 3 : 5);
        }
        else if (exterior.Foco == Passeio.Alvo.Feira)
        {
            EntregarNaFeira();
            return;
        }
        else if (exterior.Foco == Passeio.Alvo.Loja)
        {
            AbrirLoja(true);
            return;
        }
        else if (Fazenda.Industria.LavouraPorId(exterior.ObraProxima) is {} campo)
        {
            int n = Fazenda.Colher(campo.Id);
            sons.Agir(n>0 ? Mistura.Pegar : Mistura.Recusa);
            Avisar(n>0 ? $"+{Quantos(n,Insumo.Trigo)} no inventário" : "O pórtico ainda não colheu nada.");
        }
        else if (Fazenda.Industria.GalpaoPorId(exterior.ObraProxima) is {} galpao)
        {
            var (saiu,entrou)=Fazenda.Atender(galpao);
            Carregar(saiu,entrou);
            Avisar(saiu+entrou==0 ? "Nada para carregar agora." : Carregado(saiu,saiu==1 ? "1 item" : $"{saiu} itens",entrou,"no balcão"));
        }
        else if ((exterior.Foco == Passeio.Alvo.Moinho ? Fazenda.Industria.Moinho : Fazenda.Industria.PorId(exterior.MaquinaProxima)) is {} maquina)
        {
            var produto=maquina.Produto.Tipo;
            var (saiu,entrou)=Fazenda.Atender(maquina);
            Carregar(saiu,entrou);
            Avisar(saiu+entrou==0 ? maquina.Armazena ? "O silo está vazio." : maquina.Falta() is {} falta ? $"Sem {Nome(falta)} no inventário." : "Nada para carregar agora." :
                Carregado(saiu,Quantos(saiu,produto),entrou,"na entrada"));
        }
        else if (exterior.ExtratorProximo is {} tipo)
        {
            if (Acionar(tipo) is {} erro) Recusar(erro);
            exterior.AtualizarColeta(Fazenda,false);
        }
        else if (exterior.NaBancada) AbrirBolsa(true);
        else if (exterior.AlvoColeta is {} ponto)
        {
            if (Fazenda.Bolsa.Coletar(ponto.Id,ponto.Tipo,Fazenda.Tempo) is {} erro) Recusar(erro);
            else
            {
                Colher(ponto.Tipo==Insumo.Madeira ? Mistura.Machado : Mistura.Picareta);
                Avisar($"+{Inventario.Rendimento(ponto.Tipo)} {ponto.Tipo}    •    I   Inventário     H   Bancada");
            }
            exterior.AtualizarColeta(Fazenda,false);
        }
        else if (exterior.Modulo >= 0)
        {
            var estufa=Fazenda.Linha.Modulos[exterior.Modulo];
            estufa.AlternarModulo();
            Chave(!estufa.PausaLocal);
        }
        else if (exterior.NoDistribuidor) AbrirLogistica();
        else if (exterior.NaTorre) ExibirTorre(true);
        else if (exterior.NoPoco)
        {
            bool obra = h.Etapa < MontagemRural.Aspersores;
            h.UsarPoco();
            if (obra) sons.Agir(Mistura.Construir); else Chave(h.BombaLigada);
            if (h.Etapa == MontagemRural.Aspersores && h.BombaLigada)
                Avisar("Poço ligado!   •   Use P para traçar os tubos até a estufa.");
        }
        else if (exterior.NaEstufa)
        {
            if (h.Etapa < MontagemRural.Aspersores)
                Recusar("Falta ligar o poço.   •   Pressione 9 e depois E para concluir a montagem.", 5);
            else
            {
                bool obra = h.Etapa < MontagemRural.Completa;
                h.UsarEstufa();
                if (obra) sons.Agir(Mistura.Construir); else Chave(h.CultivoLigado);
            }
        }
        else if (exterior.NoCeleiro)
        {
            Fazenda.Celeiro.Alternar();
            Chave(Fazenda.Celeiro.Automatico);
        }
        else Recusar("Aproxime-se e olhe para o objeto que deseja usar.");
        AtualizarInterface();
    }

    // A ferramenta bate e o material chega à mão logo depois.
    void Colher(Som ferramenta)
    {
        sons.Agir(ferramenta);
        sons.Agir(Mistura.Pegar,espera:.24f);
    }

    void Carregar(int saiu,int entrou)
    {
        if (entrou>0) sons.Abastecer();
        if (saiu>0) sons.Agir(Mistura.Pegar);
        if (entrou>0) sons.Agir(Mistura.Colocar,espera:saiu>0 ? .2f : 0);
        if (saiu+entrou==0) sons.Sinal(Mistura.Recusa);
    }

    static string Carregado(int saiu,string produto,int entrou,string onde) =>
        (saiu>0 ? $"+{produto} no inventário" : "")+(saiu>0 && entrou>0 ? "     •     " : "")+
        (entrou>0 ? $"{entrou} {(entrou==1 ? "item colocado" : "itens colocados")} {onde}" : "");

    void Desmontar()
    {
        var industria=Fazenda.Industria;
        if (industria.PorId(exterior.MaquinaProxima) is {} m) Retirar($"{Nome(m.Tipo)} {m.Id}",()=>Fazenda.Desmontar(m.Id));
        else if (industria.GalpaoPorId(exterior.ObraProxima) is {} g) Retirar(NomeDoGalpao(g),()=>Fazenda.Demolir(g.Id));
        else if (industria.LavouraPorId(exterior.ObraProxima) is {} l) Retirar("Campo de trigo",()=>Fazenda.Arrancar(l.Id));
    }

    // Retirar uma construção devolve tudo, então não pede confirmação.
    void Retirar(string nome,System.Func<string?> acao)
    {
        var erro=acao();
        sons.Agir(erro==null ? Mistura.Desmontar : Mistura.Recusa,LugarDaObra());
        exterior.AtualizarColeta(Fazenda,vista.Ativa);
        AtualizarInterface();
        Avisar(erro ?? $"{nome} saiu do terreno. Custo e materiais voltaram ao inventário.");
    }

    void ExibirTorre(bool abrir)
    {
        sons.Sinal(abrir ? Mistura.Abrir : Mistura.Fechar);
        FecharPaginas();
        exterior.PainelAberto = torre.Visible = abrir;
        Input.MouseMode = abrir ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Captured;
        duracaoAviso = 0;
        AtualizarInterface();
    }

    void Configurar(int i)
    {
        var c = Fazenda.Central;
        switch (i)
        {
            case 0: case 1: case 2: c.Priorizar((Prioridade)i); break;
            case 3: c.AlternarVenda(); break;
            case 4: c.AlternarRacoes(); break;
            case 5: c.AlternarEnergia(); break;
            case 6: c.MudarMeta(); break;
            case 7: c.MudarReserva(); break;
            case 8: Fazenda.Horta.AlternarDestino(); break;
        }
        sons.Sinal(Mistura.Toque);
        AtualizarTorre();
    }

    void MontarTorre()
    {
        Painel(torre,"Central",950,588);
        torre.Hide();
        Texto(torre,new(),30,9,350,34,23,texto:"Central da fazenda");
        Texto(torre,situacaoTorre,30,43,350,24,14,Verde);
        Botao(torre,alternarPainel,"MaquinasTorre","Máquinas",668,20,120,38,() =>
        {
            bool mostrar = !monitor.Visible;
            FecharPaginas();
            monitor.Visible = mostrar;
            sons.Sinal(Mistura.Aba);
            alternarPainel.Text = monitor.Visible ? "Regras" : "Máquinas";
            AtualizarTorre();
        });
        Botao(torre,new(),"FecharTorre","E   Fechar",798,20,122,38,()=>ExibirTorre(false));
        string[] titulos = ["POÇO  /  ESTUFA","CELEIRO","ENERGIA DA GRADE","ABRIGO"];
        for (int i = 0; i < 4; i++)
        {
            var fundo = new Panel { Position = new(30+i*225,76), Size = new(215,98) };
            fundo.AddThemeStyleboxOverride("panel",Caixa("214640","41655b"));
            torre.AddChild(fundo);
            Texto(fundo,new(),13,7,190,23,13,Verde,texto:titulos[i]);
            Texto(fundo,leituras[i],13,30,195,59,16);
        }
        Texto(torre,new(),30,187,410,34,22,texto:"Prioridade do celeiro");
        Botao(torre,rota,"RotaTorre","",646,189,274,34,()=>Configurar(8));
        string[] opcoes = ["1   Alternar","2   Cozinha","3   Oficina"];
        string[] regras = ["Vender o excedente quando o celeiro encher","Priorizar a cozinha abaixo da meta de rações","Pausar oficinas abaixo da reserva de bateria"];
        for (int i = 0; i < 3; i++)
        {
            int indice = i;
            ajustes[i].ToggleMode = ajustes[i+3].ToggleMode = true;
            Botao(torre,ajustes[i],"Prioridade"+i,opcoes[i],30+i*144,234,134,41,()=>Configurar(indice));
            int y = 342+i*66;
            Texto(torre,new(),30,y,540,26,17,texto:regras[i]);
            Texto(torre,motivos[i],30,y+25,571,24,14,Claro);
            Botao(torre,ajustes[i+3],"Regra"+i,"",778,y+3,142,40,()=>Configurar(indice+3));
        }
        Texto(torre,destino,474,229,446,53,16,Ouro,HorizontalAlignment.Right);
        Texto(torre,new(),30,291,500,38,22,texto:"Regras automáticas");
        Botao(torre,meta,"MetaTorre","",612,411,151,40,()=>Configurar(6));
        Botao(torre,limite,"LimiteTorre","",612,477,151,40,()=>Configurar(7));
        Texto(torre,new(),30,536,890,36,15,Verde,texto:"Clique nos limites para ajustar.     •     1–6   Opções       R   Ritmo       Espaço   Pausa       B   Grade");
        monitor.Position = new(20,180);
        monitor.Size = new(910,397);
        monitor.AddThemeStyleboxOverride("panel",Caixa("102e2b","102e2b"));
        torre.AddChild(monitor);
        Texto(monitor,new(),12,4,350,34,22,texto:"Máquinas da grade");
        Texto(monitor,new(),14,46,210,24,14,Verde,texto:"INSTALAÇÃO");
        Texto(monitor,new(),232,46,204,24,14,Verde,texto:"ESTADO");
        Texto(monitor,new(),446,46,290,24,14,Verde,texto:"ESTOQUE E CAPACIDADE");
        Texto(monitor,new(),753,46,114,24,14,Verde,texto:"CICLO");
        var lista = new ScrollContainer
        {
            Position = new(10,75), Size = new(890,265),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
        };
        monitor.AddChild(lista);
        lista.AddChild(linhas);
        Texto(monitor,new(),12,348,882,34,15,Verde,texto:"B   Construir na grade      •      Use Regras para voltar às prioridades.");
    }

    void AtualizarMonitor()
    {
        int i = 0;
        foreach (var m in Fazenda.Maquinas)
        {
            if (i == linhas.GetChildCount())
            {
                var linha = new Panel { CustomMinimumSize = new(862,39) };
                linha.AddThemeStyleboxOverride("panel",Caixa(i%2 == 0 ? "214640" : "183a35","214640"));
                linhas.AddChild(linha);
                Texto(linha,new(),6,0,208,39,16);
                Texto(linha,new(),222,0,205,39,16,Ouro);
                Texto(linha,new(),436,0,294,39,16);
                Texto(linha,new(),743,0,105,39,16,Verde);
            }
            var item = linhas.GetChild<Panel>(i++);
            item.Show();
            item.GetChild<Label>(0).Text = $"{Fazenda.Nome(m.Tipo)}  #{m.Id}";
            item.GetChild<Label>(1).Text = Fazenda.Situacao(m);
            item.GetChild<Label>(2).Text = Fazenda.Estoque(m);
            item.GetChild<Label>(3).Text = m.Tipo is Tipo.Abrigo or Tipo.Painel or Tipo.Bateria ? "—" : $"{m.Progresso:0%}";
        }
        while (i < linhas.GetChildCount()) linhas.GetChild<Panel>(i++).Hide();
    }

    void AtualizarTorre()
    {
        var f = Fazenda;
        var c = f.Central;
        var h = f.Horta;
        var b = f.Celeiro;
        situacaoTorre.Text = $"{f.Creditos} créditos    •    {(pausada ? "Pausado" : $"{ritmo}×")}    •    {(f.Chuva ? "Chuva" : "Sol")}";
        string bomba = !f.Tubos.Ligada(f.Linha,0) ? "Sem tubo" : !h.BombaLigada ? "Parada" : f.Chuva ? "Sem sol" : h.Agua == Irrigacao.Capacidade ? "Cheio" : "Ligada";
        string cultivo = !h.CultivoLigado ? "Parada" : h.Cultivo == 0 ? "Sem água" : h.Cultivo == Irrigacao.Ciclo ? "Lotada" : "Ativa";
        leituras[0].Text = $"{bomba}  ·  {h.Agua}/3 águas\n{cultivo}  ·  {h.Colheitas} lote{(h.Colheitas == 1 ? "" : "s")}";
        leituras[1].Text = $"{b.Estoque}/{Celeiro.Capacidade} brotos\nCozinha {b.ParaCozinha}   Oficina {b.ParaOficina}";
        leituras[2].Text = $"+{f.Geracao:0}/s   −{f.Consumo:0}/s\n" + (f.Capacidade == 0 ? "Sem bateria" : $"Carga   {100*f.Energia/f.Capacidade:0.#}%");
        leituras[3].Text = $"{f.Refeicoes} rações\n{f.Brinquedos} brinquedos";
        if (pesquisa.Visible) { AtualizarPesquisa(); return; }
        if (logistica.Visible) { AtualizarLogistica(); return; }
        if (monitor.Visible) { AtualizarMonitor(); return; }
        rota.Disabled = h.Etapa != MontagemRural.Completa;
        rota.Text = rota.Disabled ? "Montar poço e estufa primeiro" : h.EnviarRede ? "Estufa → Celeiro   ·   Trocar" : "Estufa → Venda   ·   Trocar";
        for (int i = 0; i < 3; i++)
        {
            ajustes[i].SetPressedNoSignal((int)c.Preferencia == i);
            bool ligada = i == 0 ? c.VenderExcedente : i == 1 ? c.GarantirRacoes : c.PouparEnergia;
            ajustes[i+3].SetPressedNoSignal(ligada);
            ajustes[i+3].Text = $"{i+4}   {(ligada ? "Ligada" : "Desligada")}";
        }
        meta.Text = $"{c.Meta} em 60 s";
        limite.Text = $"{c.Reserva}%";
        string envio = !b.Automatico ? "Saída pausada no celeiro" : b.Estoque == 0 ? "Aguardando brotos" :
            f.ProximaEntrega() is { } m ? $"Próxima entrega → {m.Tipo} #{m.Id}" : "Sem máquina livre na grade";
        destino.Text = $"Prioridade atual   ·   {c.Efetiva()}\n{envio}";
        motivos[0].Text = $"{c.Vendidos} excedentes vendidos   ·   " + (f.Pesquisa.Trocar ? $"Posto de troca {f.Pesquisa.Brotos}/{Pesquisa.BrotosPorComponente}   ·   " : "") + (!h.EnviarRede ? "Requer envio da estufa ao celeiro" :
            b.Estoque == Celeiro.Capacidade ? "Celeiro cheio" : "Ainda há espaço no celeiro");
        motivos[1].Text = $"{c.Entregas.Count} entregues nos últimos 60 s   ·   " + (c.FaltamRacoes() ? "Cozinha tem preferência" : "Vale a prioridade escolhida");
        motivos[2].Text = f.Capacidade == 0 ? "Instale uma bateria na grade para usar esta regra" :
            c.SuspenderOficinas(f) ? "Carga baixa   ·   Oficinas em pausa automática" : "Controle manual das oficinas";
    }
}
