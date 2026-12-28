using System;
using Godot;

namespace Gearberry;

public sealed partial class DemoSolar
{
    enum Acao { Selecionar, Ligar, Mover }
    static readonly Tipo[] Catalogo = [Tipo.Painel, Tipo.Bomba, Tipo.Bateria, Tipo.Estufa, Tipo.Cozinha, Tipo.Oficina];

    readonly QuintalSolar mundo;
    readonly HortaSolar horta;
    readonly SomDaFazenda sons;
    readonly Casa casa;
    readonly Passeio exterior;
    readonly Action<Key> visitar;
    readonly CanvasLayer camada = new() { Name = "Fazenda", Layer = 2 };
    readonly VistaAerea vista = new();
    Maquina? selecionada;
    Tipo? compra;
    Acao acao;
    int ritmo = 1;
    bool pausada;
    float duracaoAviso;
    // As redes e as obras abertas a partir da grade voltam para ela.
    bool voltarAGrade;

    public bool Ativa { get; private set; }
    public bool Editando { get; private set; }
    public bool Aerea => vista.Ativa;
    public Fazenda Fazenda { get; private set; } = new();
    public int Velocidade => pausada ? 0 : ritmo;

    public DemoSolar(Casa casa, Node3D sala, Oficina oficina, SomDaFazenda sons, Action<Key> visitar, Passeio exterior)
    {
        this.casa = casa;
        this.exterior = exterior;
        this.sons = sons;
        this.visitar = visitar;
        horta = new HortaSolar(exterior);
        vista.Camera.Environment = exterior.OlharExterior.Environment;
        casa.AddChild(vista.Camera);
        casa.AddChild(voce = Marcador());
        exterior.Aerea = vista;
        mundo = new QuintalSolar(casa, sala, oficina, vista);
        casa.AddChild(camada);
        MontarInterface();
        Fotos(DisplayServer.GetName() != "headless");
        Ocultar();
    }

    public void Ocultar() => camada.Hide();
    public EstadoSolar? Capturar() => Ativa ? new(Fazenda, Editando || voltarAGrade, ritmo, pausada, exterior.Capturar()) : null;

    public void Abrir(bool aPe)
    {
        Restaurar(new(new Fazenda(), !aPe, 1, false));
        if (aPe) exterior.Ir(1);
        Escolher(Tipo.Painel);
    }

    public void Restaurar(EstadoSolar? estado)
    {
        editorTubos.Visible=malha.Visible=previa.Visible=false;
        mochila.Visible = quadro.Visible = vitrine.Visible = exterior.PainelAberto = torre.Visible = comandos.Visible = false;
        Ativa = camada.Visible = estado != null;
        mundo.Mostrar(Ativa);
        horta.Mostrar(Ativa);
        if (estado == null)
        {
            exterior.RedeAtiva = null;
            Editando = voltarAGrade = false;
            vista.Fechar();
            casa.Destelhar(false);
            voce.Hide();
            return;
        }
        bool retomando = Fazenda == estado.Fazenda;
        Fazenda = estado.Fazenda;
        exterior.RedeAtiva = Fazenda;
        exterior.Restaurar(estado.Passeio);
        ritmo = estado.Ritmo;
        pausada = estado.Pausada;
        if (!retomando)
        {
            Selecionar(null);
            recadoDaFeira = null;
            exterior.ReiniciarClima();
        }
        TrocarVista(estado.Grade, !retomando);
        Avancar(0);
    }

    void TrocarVista(bool grade, bool enquadrar = true)
    {
        enquadrar |= !vista.Ativa || !Editando;
        Editando = grade;
        voltarAGrade = false;
        duracaoAviso = 0;
        if (grade)
        {
            Sobrevoar();
            if (enquadrar) Enquadrar();
        }
        else
        {
            if (vista.Ativa) sons.Sinal(Mistura.VistaDesce);
            camada.Show();
            vista.Fechar();
            casa.Destelhar(false);
            exterior.Caminhar(casa.Sensibilidade);
        }
        AtualizarInterface();
    }

    // Seta no lugar do jogador, apontada para onde ele olha.
    readonly Node3D voce;
    static Node3D Marcador()
    {
        var g = new Node3D { Name = "Voce", Visible = false };
        var t = new SurfaceTool();
        t.Begin(Mesh.PrimitiveType.Triangles);
        foreach (float r in new[] { 1.22f, 1 })
        {
            t.SetColor(new Color(r > 1 ? "14332f" : "ffce77"));
            float y = r > 1 ? 0 : .02f, recuo = r > 1 ? .06f : 0;
            Vector3 ponta = new(0, y, -.95f * r), direita = new(.64f * r, y, .62f * r), meio = new(0, y, .26f * r + recuo), esquerda = new(-.64f * r, y, .62f * r);
            foreach (var p in new[] { ponta, direita, meio, ponta, meio, esquerda }) t.AddVertex(p);
        }
        g.AddChild(new MeshInstance3D { Mesh = t.Commit(), Position = Vector3.Up * .12f, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            MaterialOverride = new StandardMaterial3D { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, NoDepthTest = true, RenderPriority = 2,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, CullMode = BaseMaterial3D.CullModeEnum.Disabled } });
        g.AddChild(new Label3D { Text = "VOCÊ", FixedSize = true, FontSize = 44, PixelSize = .0003f, Offset = new(0, -34), Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true, RenderPriority = 4, OutlineRenderPriority = 3, Modulate = new("ffce77"), OutlineModulate = new("14332f"), OutlineSize = 14 });
        return g;
    }

    // A grade, as redes e as obras usam a mesma câmera sobre a fazenda.
    void Sobrevoar()
    {
        camada.Show();
        Input.MouseMode = Input.MouseModeEnum.Visible;
        if (!vista.Ativa)
        {
            cursor = camada.GetViewport().GetMousePosition();
            sons.Sinal(Mistura.VistaSobe);
        }
        var olhar = exterior.OlharExterior;
        vista.Abrir(new(olhar.Position.X, olhar.Position.Z), olhar.Rotation.Y);
        casa.Destelhar(true);
    }

    // Grade, obras, água, coleta e mina, na ordem das abas.
    void MudarCamada(int modo)
    {
        sons.Sinal(Mistura.Aba);
        if (modo == 0) { FecharCamadas(); TrocarVista(true); }
        else if (modo == 1) Planejar();
        else AbrirTubos((Camada)(modo - 2));
    }

    void FecharCamadas() => editorTubos.Visible=malha.Visible=previa.Visible=exterior.PainelAberto=false;

    bool FecharCamada()
    {
        if (!vista.Ativa || !editorTubos.Visible && !previa.Visible) return false;
        sons.Sinal(Mistura.Aba);
        FecharCamadas();
        TrocarVista(voltarAGrade);
        return true;
    }

    void Voltar()
    {
        if (!FecharCamada()) TrocarVista(false);
    }

    void Acelerar()
    {
        ritmo = ritmo == 1 ? 3 : 1;
        sons.Sinal(ritmo == 1 ? Mistura.Ritmo1 : Mistura.Ritmo3);
        AtualizarInterface();
    }

    void Pausar()
    {
        pausada = !pausada;
        sons.Sinal(pausada ? Mistura.Pausar : Mistura.Retomar);
        AtualizarInterface();
    }

    // O retângulo livre fica entre o selo do alto e a barra de ferramentas.
    void Enquadrar()
    {
        var area = camada.GetViewport().GetVisibleRect().Size;
        var livre = new Rect2(48, 112, area.X - 96, area.Y - 112 - 176);
        if (editorTubos.Visible) mapaTubos.Enquadrar(livre);
        else if (previa.Visible) vista.Enquadrar(AreaDaObra(), livre, 60);
        else vista.Enquadrar(QuintalSolar.Area, livre, 57);
    }

    public void SairParaFazenda()
    {
        Restaurar(new(new Fazenda(), false, 1, false, exterior.Capturar()));
    }

    void Avisar(string texto, float segundos = 3)
    {
        duracaoAviso = segundos;
        Dizer(texto, true);
        avisoHud.Text = texto;
    }

    void Recusar(string motivo, float segundos = 3)
    {
        sons.Sinal(Mistura.Recusa);
        Avisar(motivo, segundos);
    }

    void Chave(bool ligada) => sons.Agir(ligada ? Mistura.Liga : Mistura.Desliga);

    void Selecionar(Maquina? maquina, Tipo? instalar = null)
    {
        selecionada = maquina;
        compra = instalar;
        acao = Acao.Selecionar;
        duracaoAviso = 0;
        ListarSaidas();
        AtualizarInterface();
    }

    void Escolher(Tipo tipo)
    {
        if (!Fazenda.Liberada(tipo)) { Recusar("Cumpra os objetivos para liberar esta máquina."); return; }
        Selecionar(null, tipo);
        sons.Sinal(Mistura.Toque);
    }

    bool Confirmar(string? erro, Som som, int celula)
    {
        if (erro != null) { Recusar(erro); return false; }
        sons.Agir(som, QuintalSolar.Pos(celula));
        Selecionar(selecionada);
        return true;
    }

    // Último ponto do cursor sobre o terreno. Em cima de um painel, ele não muda.
    Vector2 cursor;

    // Arrastar, girar a roda e usar o trackpad movem a câmera em qualquer camada.
    public void Entrada(InputEvent evento)
    {
        if (evento is InputEventMouse ponteiro) cursor = ponteiro.Position;
        if (comandos.Visible) return;
        if (vista.Ativa && vista.Gesto(evento)) return;
        if (evento is InputEventMouseButton { Pressed: true } mouse) Clique(mouse);
        else if (previa.Visible && evento is InputEventMouseButton { ButtonIndex: MouseButton.Left }) SoltarObra();
    }

    void Clique(InputEventMouseButton mouse)
    {
        if (previa.Visible)
        {
            if (mouse.ButtonIndex==MouseButton.Right) CancelarObra();
            else if (mouse.ButtonIndex==MouseButton.Left) PressionarObra();
            else if (mouse.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
                ajusteDistancia=Mathf.Clamp(ajusteDistancia+(mouse.ButtonIndex==MouseButton.WheelUp ? 1 : -1),-8,8);
            return;
        }
        if (!Editando) return;
        if (mouse.ButtonIndex == MouseButton.Right)
        {
            Selecionar(acao == Acao.Selecionar ? null : selecionada);
            return;
        }
        if (mouse.ButtonIndex != MouseButton.Left) return;
        int celula = mundo.Celula(mouse.Position);
        if (celula < 0) return;
        var alvo = Fazenda.Em(celula);
        if (acao == Acao.Mover)
            Confirmar(Fazenda.Mover(selecionada!.Id, celula), Mistura.Colocar, celula);
        else if (acao == Acao.Ligar)
        {
            if (alvo == null) Recusar("Clique numa máquina de destino. Botão direito cancela.");
            else if (Confirmar(Fazenda.Ligar(selecionada!.Id, alvo.Id), Mistura.LigarTubo, celula))
                Avisar($"Ligação com {Fazenda.Nome(alvo.Tipo)} pronta. Use L para criar outro ramal.");
        }
        else if (alvo != null)
        {
            Selecionar(alvo);
            sons.Sinal(Mistura.Toque);
        }
        else if (compra is Tipo tipo)
        {
            if (Confirmar(Fazenda.Instalar(tipo, celula), Mistura.Construir, celula)) Selecionar(Fazenda.Em(celula));
        }
        else Selecionar(null);
    }

    void AbrirComandos(bool abrir)
    {
        sons.Sinal(abrir ? Mistura.Abrir : Mistura.Fechar);
        camada.Show();
        comandos.Visible = abrir;
        // Por cima de outro painel ou da vista de cima, o cursor já está solto.
        if (!vista.Ativa && !ComPainel)
        {
            exterior.PainelAberto = abrir;
            Input.MouseMode = abrir ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Captured;
        }
        AtualizarInterface();
    }

    static Camada? Rede(Key k) => k switch { Key.P=>Camada.Agua, Key.V=>Camada.Coleta, Key.L=>Camada.Mina, _=>null };

    // Comandos iguais em todas as camadas vistas de cima.
    bool TeclaAerea(Key tecla)
    {
        switch (tecla)
        {
            // Enquadrada, a fazenda continua inteira na tela depois do giro.
            case Key.E: vista.Girar(); sons.Sinal(Mistura.Girar); if (!vista.Solta) Enquadrar(); return true;
            case Key.F: Enquadrar(); sons.Sinal(Mistura.Toque); return true;
            case Key.Space: Pausar(); return true;
            case Key.W: case Key.A: case Key.S: case Key.D: return true;
            case Key.Up: case Key.Down: case Key.Left: case Key.Right: return true;
            default: return false;
        }
    }

    public bool Tecla(Key tecla)
    {
        if (tecla == Key.Escape) return false;
        if (tecla == Key.F1 || comandos.Visible)
        {
            if (tecla is Key.F1 or Key.E) AbrirComandos(!comandos.Visible);
            return true;
        }
        if (vista.Ativa && TeclaAerea(tecla)) return true;
        if (editorTubos.Visible || previa.Visible && vista.Ativa)
        {
            if (tecla == Key.B) MudarCamada(0);
            else if (Rede(tecla) is {} rede)
            {
                if (editorTubos.Visible && rede==mapaTubos.Camada) FecharCamada();
                else AbrirTubos(rede);
            }
            else if (editorTubos.Visible)
            {
                if (tecla == Key.N) MudarCamada(1); else mapaTubos.Comando(tecla);
            }
            else TeclaObra(tecla);
            return true;
        }
        if (mochila.Visible && paginaBolsa>0 && tecla==Key.L)
        {
            AbrirBolsa(false);
            AbrirTubos(Camada.Mina);
            return true;
        }
        if (previa.Visible) return TeclaObra(tecla);
        if (quadro.Visible)
        {
            if (tecla == Key.F) { AbrirFeira(false); VisitarLinha(18); }
            else if (tecla is Key.O or Key.E) AbrirFeira(false);
            else if (tecla is Key.I or Key.G or Key.U or Key.L)
            {
                AbrirFeira(false);
                return Tecla(tecla);
            }
            else if (tecla == Key.Space) Pausar();
            else if (tecla == Key.R) Acelerar();
            return true;
        }
        if (vitrine.Visible) return TeclaLoja(tecla);
        if (!Editando && !ComPainel && Rede(tecla) is {} qual) { AbrirTubos(qual); return true; }
        if (tecla == Key.N && !ComPainel) { Planejar(); return true; }
        if (tecla == Key.O && !vista.Ativa) { AbrirFeira(true); return true; }
        if (!Editando && tecla == Key.M)
        {
            bool naMina=mochila.Visible && paginaBolsa==1;
            if (mochila.Visible) AbrirBolsa(false);
            if (torre.Visible) ExibirTorre(false);
            // M dá a volta pela clareira, pela mina e pelos galpões.
            var galpoes=Fazenda.Industria.Galpoes;
            int neste=galpoes.FindIndex(g=>g.Id==exterior.NoGalpao);
            if (naMina || exterior.VistaExtracao) VisitarLinha(16);
            else if ((neste>=0 || exterior.VistaMina) && neste+1<galpoes.Count)
            {
                camada.Show();
                duracaoAviso=0;
                exterior.IrAoGalpao(galpoes[neste+1]);
                sons.Sinal(Mistura.Aba);
                AtualizarInterface();
            }
            else VisitarLinha(15);
            return true;
        }
        if (mochila.Visible && tecla != Key.Escape)
        {
            if (tecla is Key.I or Key.E) AbrirBolsa(false);
            else if (tecla == Key.H) { AbrirBolsa(false); VisitarLinha(14); }
            else if (tecla == Key.G) { AbrirBolsa(false); AbrirLogistica(); }
            else if (tecla == Key.U) { AbrirBolsa(false); AbrirPesquisa(); }
            else if (tecla == Key.J) { AbrirBolsa(false); VisitarLinha(11); }
            else if (tecla == Key.O) { AbrirBolsa(false); AbrirFeira(true); }
            return true;
        }
        if (torre.Visible && tecla != Key.Escape)
        {
            if (tecla == Key.H) { ExibirTorre(false); VisitarLinha(14); }
            else if (tecla == Key.I) { ExibirTorre(false); AbrirBolsa(true); }
            else if (tecla == Key.G) AbrirLogistica();
            else if (tecla == Key.U) AbrirPesquisa();
            else if (tecla is Key.J or Key.K) VisitarLinha(tecla == Key.J ? 11 : 13);
            else if (tecla is Key.E or Key.T) ExibirTorre(false);
            else if (tecla == Key.O) { ExibirTorre(false); AbrirFeira(true); }
            else if (tecla == Key.B) { ExibirTorre(false); TrocarVista(true); }
            else if (!monitor.Visible && !logistica.Visible && !pesquisa.Visible && tecla is >= Key.Key1 and <= Key.Key6) Configurar((int)tecla - (int)Key.Key1);
            if (tecla is not (Key.Space or Key.R)) return true;
        }
        switch (tecla)
        {
            case Key.B: TrocarVista(!Editando); return true;
            case Key.Space: Pausar(); return true;
            case Key.R: Acelerar(); return true;
            default:
                if (!Editando)
                {
                    // Os atalhos que levam a outro lugar soam como a troca de uma página.
                    if (tecla is Key.T or >= Key.Key0 and <= Key.Key9) sons.Sinal(Mistura.Aba);
                    if (tecla == Key.Tab) camada.Visible = !camada.Visible;
                    else if (tecla == Key.H) VisitarLinha(14);
                    else if (tecla == Key.I) AbrirBolsa(true);
                    else if (tecla is Key.E or Key.Q) Interagir(tecla);
                    else if (tecla is Key.Delete or Key.Backspace) Desmontar();
                    else if (tecla == Key.G) AbrirLogistica();
                    else if (tecla == Key.U) AbrirPesquisa();
                    else if (tecla is Key.J or Key.K) VisitarLinha(tecla == Key.J ? 11 : 13);
                    else if (tecla == Key.T)
                    {
                        camada.Show();
                        duracaoAviso = 0;
                        exterior.Ir(10);
                        AtualizarInterface();
                    }
                    else if (tecla is Key.Key9 or Key.Key0)
                    {
                        duracaoAviso = 0;
                        exterior.Ir(tecla == Key.Key9 ? 9 : 0);
                        AtualizarInterface();
                    }
                    else if (tecla is >= Key.Key1 and <= Key.Key5)
                    {
                        duracaoAviso = 0;
                        exterior.Ir((int)tecla - (int)Key.Key0);
                        AtualizarInterface();
                    }
                    else if (tecla is Key.Key6 or Key.Key7 or Key.Key8)
                    {
                        visitar(tecla == Key.Key6 ? Key.Key2 : tecla == Key.Key7 ? Key.Key1 : Key.Key3);
                        exterior.Mirar(Fazenda,false);
                        AtualizarInterface();
                    }
                    else return tecla == Key.E;
                    return true;
                }
                if (tecla == Key.T) Recusar("Use B para passear. A torre do moinho abre a pé, com T.");
                else if (tecla is >= Key.Key1 and <= Key.Key6)
                    Escolher(Catalogo[(int)tecla - (int)Key.Key1]);
                // Com uma máquina escolhida, P pausa e L liga. Sem ela, abrem as redes.
                else if (tecla == Key.V || selecionada == null && tecla is Key.P or Key.L) AbrirTubos(Rede(tecla)!.Value);
                else if (tecla is Key.L or Key.M or Key.Delete or Key.Backspace or Key.P or Key.U)
                {
                    if (selecionada == null) Recusar("Selecione uma máquina na grade.");
                    else Comandar(tecla, selecionada);
                }
                return true;
        }
    }

    void Comandar(Key tecla, Maquina m)
    {
        duracaoAviso = 0;
        switch (tecla)
        {
            case Key.L:
                if (!TemSaida(m)) { Recusar("Selecione uma bomba, estufa, cozinha ou oficina para enviar recursos."); return; }
                acao = acao == Acao.Ligar ? Acao.Selecionar : Acao.Ligar;
                sons.Sinal(Mistura.Toque);
                break;
            case Key.M:
                acao = acao == Acao.Mover ? Acao.Selecionar : Acao.Mover;
                sons.Sinal(Mistura.Toque);
                break;
            case Key.Delete:
            case Key.Backspace:
                var erro = Fazenda.Remover(m.Id);
                if (erro == null) selecionada = null;
                Confirmar(erro, Mistura.Desmontar, m.Celula);
                break;
            case Key.P:
                var falha = Fazenda.Alternar(m.Id);
                Confirmar(falha, m.Ativa ? Mistura.Liga : Mistura.Desliga, m.Celula);
                break;
            case Key.U: Confirmar(Fazenda.Melhorar(m.Id), Mistura.Construir, m.Celula); break;
        }
        AtualizarInterface();
    }

    static bool TemSaida(Maquina m) => m.Tipo is Tipo.Bomba or Tipo.Estufa or Tipo.Cozinha or Tipo.Oficina;

    public void Avancar(float dt)
    {
        if (!Ativa) return;
        bool avisando = duracaoAviso > 0;
        duracaoAviso -= dt;
        double tempoAnterior = Fazenda.Tempo;
        int etapa = Fazenda.Etapa;
        string premio = Fazenda.Recompensa;
        bool estreia = Fazenda.Bebedouro.Goles < Bebedouro.Mochis;
        int metas = Fazenda.Mesa.Feitas;
        var feira = Fazenda.Feira;
        var (aberta, pagas, ganhos, lugares, desistencias) = (feira.Aberta, feira.Entregas, feira.Ganho, feira.Lugares, Desistencias());
        if (Velocidade > 0 && dt > 0) Fazenda.Avancar(dt * Velocidade);
        if (Fazenda.Etapa != etapa)
        {
            Avisar($"Objetivo {etapa + 1} concluído!   {premio}", 5);
        }
        if (estreia && Fazenda.Bebedouro.Goles >= Bebedouro.Mochis)
            Avisar($"Os cinco Mochis beberam!   +{Pesquisa.PorRodada} de inspiração a cada rodada", 5);
        // Um lanche caprichado cumpre mais de uma meta.
        if (Fazenda.Mesa.Feitas > metas)
        {
            string nomes = "";
            int ganho = 0;
            for (int i = metas; i < Fazenda.Mesa.Feitas; i++)
            {
                nomes += (nomes == "" ? "" : i == Fazenda.Mesa.Feitas - 1 ? " e " : ", ") + Mesa.Objetivo(i).Nome;
                ganho += Mesa.Objetivo(i).Premio;
            }
            Avisar($"{nomes}!   +{ganho} créditos", 5);
        }
        else ContarFeira(aberta, pagas, ganhos, lugares, desistencias);
        voce.Visible = vista.Ativa;
        if (vista.Ativa) Navegar(dt);
        int hover = Editando && camada.GetViewport().GuiGetHoveredControl() == null ? mundo.Celula(cursor) : -1;
        int id = selecionada?.Id ?? -1;
        exterior.AtualizarColeta(Fazenda, vista.Ativa);
        horta.SemEsteiras = editorTubos.Visible && mapaTubos.Camada == Camada.Agua;
        horta.Distancia = vista.Ativa ? vista.Distancia : 0;
        horta.Atualizar(Fazenda, Editando, exterior.Modulo);
        mundo.Atualizar(Fazenda, Editando, hover, id, acao == Acao.Ligar ? id : -1,
            acao == Acao.Mover ? selecionada?.Tipo : compra);
        var zona=(exterior.Foco,exterior.Modulo,exterior.MochiProximo,exterior.AlvoColeta?.Id,exterior.ExtratorProximo,exterior.MaquinaProxima+exterior.ObraProxima,
            exterior.Dentro,exterior.NoGalpao,exterior.VistaExtracao || exterior.VistaMina,exterior.LugarProximo,exterior.NaFeira,exterior.NoLago);
        if (Fazenda.Tempo != tempoAnterior || avisando && duracaoAviso <= 0 || zona != zonaAnterior)
            AtualizarInterface();
        zonaAnterior = zona;
        if (previa.Visible) AtualizarObra();
        else if (hud.Visible) PosicionarFoco();
    }

    void Navegar(float dt)
    {
        static int Tecla(Key a, Key b) => Input.IsPhysicalKeyPressed(a) || Input.IsPhysicalKeyPressed(b) ? 1 : 0;
        var direcao = new Vector2(Tecla(Key.D, Key.Right) - Tecla(Key.A, Key.Left), Tecla(Key.S, Key.Down) - Tecla(Key.W, Key.Up));
        if (direcao != Vector2.Zero) vista.Andar(direcao.Normalized(), dt);
        vista.Atualizar(dt);
        var olhar = exterior.OlharExterior;
        voce.Position = new(olhar.Position.X, exterior.Superficie, olhar.Position.Z);
        voce.Rotation = new(0, olhar.Rotation.Y, 0);
        // A placa tem tamanho fixo na tela. Só a seta cresce quando a câmera se afasta.
        float escala = Mathf.Max(1, vista.Distancia / 45);
        voce.GetChild<Node3D>(0).Scale = Vector3.One * escala;
        // O nome acompanha a câmera e fica embaixo da seta em qualquer giro.
        voce.GetChild<Node3D>(1).GlobalPosition = voce.Position + Vector3.Back.Rotated(Vector3.Up, vista.Giro) * 1.2f * escala;
        if (editorTubos.Visible && vista.Moveu) mapaTubos.QueueRedraw();
    }

    (Passeio.Alvo, int, int, int?, Extrator?, int, bool, int, bool, int, bool, Passeio.Banho) zonaAnterior;
}
