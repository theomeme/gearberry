using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// O editor mantém uma proposta até o clique. A prévia e a construção usam
// exatamente as mesmas regras de ocupação e cálculo de rotas.
public partial class PainelRede : Painel
{
    private const int Mover = 5, Esteira = 6, Tubo = 7, Remover = 8;
    private readonly Camera3D _mapa = new() { Projection = Camera3D.ProjectionType.Orthogonal, Size = 15.65f };
    private readonly Camera3D _olhos = new() { Fov = 68, Near = .04f };
    private CenarioRede _cenario = null!;
    private Sons _som = null!;
    private ArquivoRede _arquivo = null!;
    private Rede _rede = Rede.Vazia();
    private readonly Stack<Rede> _antes = new(), _depois = new();
    private int _vista;
    private Vector2 _tamanho;
    private int _historico, _potencial, _nivel, _ferramenta = 1;
    private int _casa = -1, _sob = -1, _origem = -1, _via = -1, _pressionada = -1, _botao = -1, _removerCanal = -1;
    private bool _arrastando, _passeio, _ocultar, _pausa, _editar = true;
    private Vector2 _inicio, _mouse;
    private Rede? _proposta;
    private int[][] _rotas = Array.Empty<int[]>();
    private Fluxo? _fluxo;
    private float _tempo, _duracao, _velocidade = 1;
    private string _aviso = "", _motivo = "";
    private int _mover = -1, _alvo = -1, _prever = -1;
    private readonly int[] _quantidades = new int[7];
    private const int Poco = 10, Caixa = 11;
    private bool _sitio;
    private int Ferramenta(int i) => !_sitio ? i : i switch { 0 => Poco, 5 => Caixa, _ => i };
    private static int TipoPeca(int ferramenta) => ferramenta switch { Poco => 5, Caixa => 6, < 5 => ferramenta, _ => -1 };
    private bool Ligando => _ferramenta == Esteira || _ferramenta == Tubo;
    private int TransporteEscolhido => _ferramenta == Esteira ? 1 : 2 + _nivel;
    public bool Ativa => _cenario.Raiz.Visible;

    public void Preparar(Node3D raiz, Formas formas, Sons som, string pasta, bool sitio = false)
    {
        _sitio = sitio;
        if (sitio) { _rede = Rede.ExemploCasa(); _ferramenta = Mover; }
        _arquivo = new ArquivoRede(pasta, sitio);
        _historico = _arquivo.Total;
        _som = som;
        _cenario = new CenarioRede(raiz, formas, sitio);
        raiz.AddChild(_mapa); raiz.AddChild(_olhos);
        _mapa.RotationDegrees = new(-55, 0, 0);
        _mapa.Position = new Vector3(0, .32f, .59f) + _mapa.Basis.Z * 26;
        if (_historico > 0) _rede = _arquivo.Ler(_historico - 1);
        Carregar(_rede);
    }

    public void Abrir(bool ativa)
    {
        _cenario.Raiz.Visible = Visible = ativa;
        _som.SilenciarMotor();
        Input.MouseMode = Input.MouseModeEnum.Visible;
        _editar = true;
        _passeio = _ocultar = false;
        Cancelar();
        if (!ativa) return;
        _mapa.MakeCurrent();
        Apontar(GetViewport().GetMousePosition());
        QueueRedraw();
    }

    private void Avisar(string texto)
    {
        _aviso = texto;
        _duracao = 2.7f;
    }

    private void Cancelar()
    {
        _origem = _via = _pressionada = -1;
        _arrastando = false;
        _duracao = 0;
        _proposta = null;
    }

    private void Carregar(Rede rede)
    {
        if (!rede.Tracar(out var vias, out var erro)) { Avisar(erro); return; }
        _rede = rede;
        _cenario.Montar(rede, vias);
        _potencial = rede.Sitio ? 0 : rede.Potencial();
        Array.Clear(_quantidades);
        foreach (var u in rede.Unidades) _quantidades[u.Tipo]++;
        _fluxo = null;
        Cancelar();
    }

    private void Aplicar(Rede rede)
    {
        if (!rede.Tracar(out _, out var erro)) { Avisar(erro); return; }
        _antes.Push(_rede);
        _depois.Clear();
        _historico = _arquivo.Total;
        Carregar(rede);
        _som.Clicar();
    }

    private void Voltar(bool refazer)
    {
        if (_origem >= 0) { Cancelar(); return; }
        var dados = refazer ? _depois : _antes;
        if (!dados.TryPop(out var p)) { Avisar(refazer ? "Nada para refazer." : "Nada para desfazer."); return; }
        (refazer ? _antes : _depois).Push(_rede);
        Carregar(p);
        _som.Clicar();
    }

    private void Salvar()
    {
        if (_arquivo.Salvar(_rede)) { _historico = _arquivo.Total; Avisar($"Fazenda salva   •   Montagem {_arquivo.Total}"); }
        else Avisar("Não consegui gravar esta montagem.");
    }

    private void Historico()
    {
        if (_arquivo.Total == 0) { Avisar("Use S para guardar uma montagem, mesmo incompleta."); return; }
        int i = (_historico + _arquivo.Total - 1) % _arquivo.Total;
        Aplicar(_arquivo.Ler(i));
        _historico = i;
        Avisar($"Montagem {i + 1} de {_arquivo.Total}   •   H alterna   •   Z volta ao rascunho");
    }

    private void Iniciar()
    {
        Cancelar();
        if (_fluxo == null)
        {
            _fluxo = new Fluxo(_rede);
            if (_rede.Unidades.Length > 1) Salvar();
            _duracao = Mathf.Min(_duracao, 1.6f);
        }
        _editar = _pausa = _ocultar = false;
        _som.Clicar();
        _mapa.MakeCurrent();
    }

    private void Passear()
    {
        if (_editar) Iniciar();
        _passeio = !_passeio;
        _ocultar = false;
        Input.MouseMode = Input.MouseModeEnum.Visible;
        if (!_passeio) { _mapa.MakeCurrent(); return; }
        _vista = -1;
        ProximaVista();
        _olhos.MakeCurrent();
    }

    private void ProximaVista()
    {
        if (_sitio)
        {
            _vista = (_vista + 1) % 3;
            _olhos.Position = _vista switch { 0 => new(3.75f, 1.74f, 9.22f), 1 => new(6.14f, 1.8f, 1.69f), _ => new(-3.2f, 1.74f, 8.5f) };
            _olhos.LookAt(_vista switch { 0 => new Vector3(5.5f, 1.42f, 2.1f), 1 => new Vector3(1.58f, .59f, -.48f), _ => new Vector3(-1, .92f, 0) });
            return;
        }
        var alvos = _rede.Unidades.Where(u => u.Tipo == 4).OrderByDescending(u => u.Casa).ToArray();
        _vista = (_vista + 1) % (alvos.Length + 1);
        if (_vista == alvos.Length)
        {
            _olhos.Position = new(5.3f, 1.82f, 9.25f);
            _olhos.RotationDegrees = new(-8, 23, 0);
            return;
        }
        var prato = CenarioRede.Chao(alvos[_vista].Casa);
        // Procura um ponto livre da frente do pet, com espaço para ver a chegada da carga.
        foreach (float distancia in new[] { 4.5f, 3.8f, 5.2f, 3f })
            foreach (float lado in new[] { 2.1f, 1.25f, -1.8f, 0f })
            {
                var pos = prato + new Vector3(lado, 1.72f, distancia);
                if (pos.Z > 9.45f || pos.X > 11.1f || pos.X < -11.5f || _cenario.Desviar(pos).DistanceTo(pos) > .01f) continue;
                _olhos.Position = pos;
                _olhos.LookAt(prato + new Vector3(-1.24f, .77f, 0));
                return;
            }
        _olhos.Position = new(prato.X, 1.78f, 9.24f);
        _olhos.LookAt(prato + Vector3.Up * .77f);
    }

    private void Caminhar(float dt)
    {
        int K(Key k) => Input.IsKeyPressed(k) ? 1 : 0;
        var r = _olhos.Rotation;
        r.X = Mathf.Clamp(r.X + (K(Key.Up) - K(Key.Down)) * dt * 1.3f, -1.42f, 1.27f);
        r.Y += (K(Key.Left) - K(Key.Right)) * dt * 1.55f;
        _olhos.Rotation = r;
        Vector3 d = new(K(Key.D) - K(Key.A), 0, K(Key.S) - K(Key.W));
        float v = Input.IsKeyPressed(Key.Shift) ? 6f : 3.65f;
        var pos = _olhos.Position + d.Normalized().Rotated(Vector3.Up, r.Y) * dt * v;
        pos.X = Mathf.Clamp(pos.X, -11.95f, 11.2f);
        pos.Z = Mathf.Clamp(pos.Z, -6.88f, 9.47f);
        _olhos.Position = _cenario.Desviar(pos);
    }

    private Vector2 Tela(int casa, float y = 0) => _mapa.UnprojectPosition(CenarioRede.Chao(casa) + Vector3.Up * y);
    private void Apontar(Vector2 mouse)
    {
        _mouse = mouse;
        _botao = BotaoEm(mouse);
        _sob = _casa = _removerCanal = -1;
        if (!_editar || _botao >= 0) { Projetar(); return; }
        var p = _mapa.ProjectRayOrigin(mouse);
        var d = _mapa.ProjectRayNormal(mouse);
        _casa = CenarioRede.Casa(p - d * (p.Y / d.Y));
        if (_rede.Tipo(_casa) >= 0) _sob = _casa;
        if (_sob < 0)
        {
            foreach (var u in _rede.Unidades)
            {
                Vector2 baseP = Tela(u.Casa);
                bool alto = _rede.Fixa(u.Casa) || Ligando || _ferramenta == Remover || _origem < 0 && _ferramenta == Mover;
                float raio = u.Tipo == 0 ? 37 : 29;
                float h = u.Tipo switch { 0 => 91, 4 => 26, _ => 47 };
                if (alto && new Rect2(baseP.X - raio, baseP.Y - h, 2 * raio, h + 24).HasPoint(mouse))
                { _sob = u.Casa; break; }
            }
        }
        if (_ferramenta == Remover) _removerCanal = _cenario.LigacaoEm(_mapa, mouse);
        Projetar();
    }

    private void Projetar()
    {
        _mover = _prever = _alvo = -1;
        _proposta = null;
        _motivo = "";
        if (!_editar || _botao >= 0) return;
        int a = _rede.Tipo(_origem), b = _rede.Tipo(_sob);
        bool ligar = _origem >= 0 && _sob >= 0 && _origem != _sob && (Ligando || _arrastando && Rede.PodemLigar(a, b) && _ferramenta != Mover);
        if (ligar)
        {
            if (!Rede.PodemLigar(a, b)) { _motivo = "Ligue etapas vizinhas da cadeia. As opções válidas estão em verde."; return; }
            _proposta = _rede.Ligar(_origem, _sob, TransporteEscolhido, _via);
            _alvo = _sob;
        }
        else if (_origem >= 0 && (_arrastando || _ferramenta == Mover))
        {
            if (!Rede.Dentro(_casa) || _origem == _casa) return;
            if (_rede.Fixa(_origem)) { _motivo = "Esta peça é fixa. Use T para conectá-la."; return; }
            _mover = _origem;
            _alvo = _casa;
            _proposta = _rede.Mover(_origem, _casa);
        }
        else if (_origem < 0 && TipoPeca(_ferramenta) >= 0 && Rede.Dentro(_casa) && _sob < 0)
        {
            _alvo = _casa; _prever = TipoPeca(_ferramenta);
            _proposta = _rede.Adicionar(_casa, _prever);
        }
        if (_proposta != null && !_proposta.Tracar(out _rotas, out _motivo)) _proposta = null;
    }

    private void Confirmar(bool repetir)
    {
        int origem = _origem;
        if (_proposta != null)
        {
            Aplicar(_proposta);
            if (repetir && Ligando && origem >= 0) _origem = origem;
        }
        else
        {
            string msg = _motivo;
            Cancelar();
            if (msg != "") Avisar(msg);
        }
    }

    private void Apagar()
    {
        if (_rede.Fixa(_sob)) { Avisar("Esta peça faz parte do terreno."); return; }
        if (_sob >= 0) Aplicar(_rede.Remover(_sob));
        else if (_removerCanal >= 0) Aplicar(_rede.Desligar(_removerCanal));
        else Avisar("Clique numa máquina ou no trajeto que deseja remover.");
    }

    private void Pressionar(bool repetir)
    {
        _duracao = 0;
        if (_ferramenta == Remover) { Apagar(); return; }
        if (_origem < 0 && _sob >= 0)
        {
            _inicio = _mouse;
            _pressionada = _sob;
            return;
        }
        if (_origem >= 0 && _sob == _origem && !(_ferramenta == Mover && _casa != _origem)) { Cancelar(); return; }
        if (_origem >= 0 && Ligando && _sob < 0 && Rede.Dentro(_casa))
        {
            _via = _casa == _via ? -1 : _casa;
            _som.Clicar();
            return;
        }
        if (_proposta != null || _motivo != "") Confirmar(repetir);
        else if (_origem >= 0) Cancelar();
        else Avisar(Ligando ? "Escolha a máquina de origem e depois o destino." : "Escolha uma casa dentro da grade.");
    }

    private void Soltar(bool repetir)
    {
        if (_pressionada < 0) return;
        if (_arrastando) { Confirmar(repetir); _arrastando = false; }
        else
        {
            if (TipoPeca(_ferramenta) >= 0 || _rede.Fixa(_pressionada) && _ferramenta == Mover) _ferramenta = Tubo;
            _origem = _pressionada;
            _som.Clicar();
        }
        _pressionada = -1;
    }

    private void Escolher(int ferramenta)
    {
        if (!Ligando || ferramenta != Esteira && ferramenta != Tubo) Cancelar();
        _ferramenta = ferramenta;
        _duracao = 0;
    }

    private void Comando(Key k)
    {
        if (k == Key.C) { Passear(); return; }
        if (k == Key.S && !_passeio) { Salvar(); return; }
        if (!_editar)
        {
            switch (k)
            {
                case Key.B: Abrir(true); break;
                case Key.V when _passeio: ProximaVista(); break;
                case Key.E: case Key.Space: _pausa = !_pausa; break;
                case Key.Tab: _ocultar = !_ocultar; break;
                case Key.R: _velocidade = _velocidade == 1 ? 2 : _velocidade == 2 ? 4 : 1; break;
                case Key.Escape:
                    if (Input.MouseMode == Input.MouseModeEnum.Captured) Input.MouseMode = Input.MouseModeEnum.Visible;
                    else if (_passeio) Passear(); else Abrir(true);
                    break;
            }
            return;
        }
        switch (k)
        {
            case Key.Escape: Cancelar(); break;
            case Key.M: Escolher(Mover); break;
            case Key.T: Escolher(Tubo); break;
            case Key.F: Escolher(Esteira); break;
            case Key.Delete: case Key.Backspace: Escolher(Remover); break;
            case Key.Q: case Key.R: Escolher(Tubo); _nivel = (_nivel + (k == Key.R ? 1 : 2)) % 3; break;
            case Key.Z: Voltar(false); break;
            case Key.Y: Voltar(true); break;
            case Key.X: Aplicar(_sitio ? Rede.Quintal() : Rede.Vazia()); Escolher(1); Avisar("Terreno livre. Z recupera a montagem anterior."); break;
            case Key.H: Historico(); break;
            case Key.G: Aplicar(_sitio ? Rede.ExemploCasa() : Rede.Exemplo()); Escolher(Tubo); Avisar("Exemplo pronto   •   E inicia a produção   •   Z volta à sua fazenda"); break;
            case Key.Enter: case Key.E: Iniciar(); break;
        }
    }

    public void Entrada(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true, Echo: false } k)
        {
            Comando(k.Keycode);
            Apontar(_mouse);
            return;
        }
        if (e is InputEventMouseMotion m)
        {
            if (_passeio && Input.MouseMode == Input.MouseModeEnum.Captured)
            {
                var r = _olhos.Rotation;
                _olhos.Rotation = new(Mathf.Clamp(r.X - m.Relative.Y * .0024f, -1.42f, 1.27f), r.Y - m.Relative.X * .0024f, 0);
                return;
            }
            if (_pressionada >= 0 && _inicio.DistanceTo(m.Position) > 9) { _arrastando = true; _origem = _pressionada; }
            Apontar(m.Position); return;
        }
        if (e is not InputEventMouseButton b) return;
        Apontar(b.Position);
        if (b.ButtonIndex == MouseButton.Right && b.Pressed)
        {
            if (!_editar) Input.MouseMode = Input.MouseModeEnum.Visible;
            else if (_origem >= 0 || _pressionada >= 0) Cancelar();
            else
            {
                int canal = _cenario.LigacaoEm(_mapa, b.Position);
                if (canal >= 0) Aplicar(_rede.Desligar(canal));
                else Escolher(Mover);
            }
        }
        if (b.ButtonIndex != MouseButton.Left) return;
        if (b.Pressed)
        {
            if (_botao >= 0) BotaoClicado(_botao);
            else if (_passeio) Input.MouseMode = Input.MouseModeEnum.Captured;
            else if (_editar) Pressionar(b.ShiftPressed);
        }
        else if (_editar) Soltar(b.ShiftPressed);
        Apontar(b.Position);
    }

    public void Simular(float dt)
    {
        var tamanho = GetViewportRect().Size;
        if (tamanho != _tamanho && tamanho.X > 0)
        {
            _tamanho = tamanho;
            _mapa.Size = 15.65f * Mathf.Max(1, 16 * tamanho.Y / (9 * tamanho.X));
            Apontar(GetViewport().GetMousePosition());
        }
        _duracao -= dt;
        if (!_pausa || _editar) _tempo += dt;
        if (!_editar && _fluxo != null)
        {
            int servidas = _fluxo.Servidas;
            if (!_pausa) _fluxo.Avancar(dt * _velocidade);
            _som.Producao(!_pausa && _rede.Canais.Length > 0, servidas != _fluxo.Servidas);
            if (_passeio)
            {
                // Subpassos evitam cruzar a parede da casa ao correr com poucos quadros.
                int passos = Mathf.Max(1, Mathf.CeilToInt(dt * 30));
                for (int passo = 0; passo < passos; passo++) Caminhar(dt / passos);
            }
        }
        _cenario.Animar(_editar ? null : _fluxo, _tempo, _proposta == null ? -1 : _mover, _proposta == null ? -1 : _prever, _alvo);
        QueueRedraw();
    }

    private static readonly Color Verde = new("11684f"), Menta = new("aaffc4"), Coral = new("ff815d");
    private static readonly string[] Ferramentas = { "Macieira", "Coletor", "Depósito", "Processador", "Alimentador", "Mover", "Esteira", "Tubo", "Remover", "Iniciar" };
    private static readonly string[] Alturas = { "0,95 m", "1,55 m", "2,55 m" };
    private static readonly Key[] Atalhos = { Key.Z, Key.Y, Key.S, Key.H, Key.X, Key.G, Key.R };
    private static readonly Key[] Rodada = { Key.B, Key.C, Key.E, Key.R };
    private Rect2 Botao(int i)
    {
        Vector2 t = GetViewportRect().Size;
        float meio = t.X / 2;
        if (!_editar) return new Rect2(meio - 331 + i * 167, t.Y - 76, 161, 50);
        if (i < 10) return new Rect2(meio - 554 + i * 110 + (i >= 5 ? 7 : 0), t.Y - 98, i == 9 ? 113 : 105, 72);
        if (i == 15) return new Rect2(t.X - 173, 360, 151, 44);
        if (i == 16) return new Rect2(t.X - 174, 435, 153, 40);
        return new Rect2(meio - 327 + (i - 10) * 131, 28, 126, 42);
    }
    private int BotaoEm(Vector2 p)
    {
        if (_ocultar || Input.MouseMode == Input.MouseModeEnum.Captured) return -1;
        for (int i = 0; i < (_editar ? (_ferramenta == Tubo ? 17 : 16) : 4); i++) if (Botao(i).HasPoint(p)) return i;
        return -1;
    }
    private void BotaoClicado(int i)
    {
        if (!_editar) Comando(Rodada[i]);
        else if (i < 9) Escolher(Ferramenta(i));
        else if (i == 9) Iniciar();
        else Comando(Atalhos[i - 10]);
    }

    private string Dica()
    {
        if (_duracao > 0) return _aviso;
        if (!_editar)
        {
            if (_sitio) return _passeio ? "WASD andar   •   Clique para olhar   •   V alterna casa, janela e pomar   •   Tab oculta" : "C passeia pela casa   •   V muda a vista no passeio   •   B volta à grade";
            if (_passeio) return "WASD andar   •   Clique para olhar   •   V muda a vista   •   Esc libera   •   Tab oculta o painel";
            if (_potencial == 0) return "Sem rota completa até um pet. Observe os estoques ou use B para expandir.";
            return "O painel à direita mostra as últimas entregas.   •   C para passear   •   Tab oculta o painel";
        }
        if (_motivo != "" && _alvo >= 0) return _motivo;
        if (_sitio)
        {
            if (_botao == 0) return "O poço fornece água. Use um tubo até a caixa d’água.";
            if (_botao == 5) return "A caixa guarda quatro doses de água. Ligue a saída à tigela com um tubo.";
            if (_botao == 15) return "Monte as duas linhas da varanda. Z recupera o projeto anterior.";
            if (_botao == 1) return "O coletor aceita frutos de qualquer uma das três árvores.";
            if (_botao == 2) return "O depósito guarda quatro frutas e libera até 15 por minuto.";
            if (_botao == 3) return "Duas frutas rendem uma porção.";
            if (_botao == 4) return "Cada pet precisa de uma porção de comida e uma dose de água.";
            if (_sob == Rede.Varanda && _origem < 0) return "Tigela da varanda. Conecte um processador e uma caixa d’água.";
            if (_rede.Tipo(_sob) == 0 && _origem < 0) return "Árvore nativa. Clique nela e em um coletor para colher frutas.";
            if (_ferramenta == Poco) return "Clique no quintal para instalar um poço. Ligue-o à caixa d’água com T.";
            if (_ferramenta == Caixa) return "Clique no quintal para instalar a caixa. Use T para ligar o poço e a tigela.";
            if (_ferramenta == 1 && _rede.Canais.Length == 0) return "Coloque um coletor e ligue-o a uma árvore com T. M move as máquinas.";
            if ((_ferramenta == 1 || _ferramenta == Mover && _origem < 0 && _mover < 0) && _sob < 0) return "E inicia a produção   •   C passeia pela fazenda   •   X limpa o quintal   •   M move peças";
        }
        if (_botao >= 0 && _botao < 5) return _botao switch
        {
            0 => "Plante uma muda grátis. Cada macieira fornece até 60 maçãs por minuto.",
            1 => "Cada coletor colhe 30 maçãs por minuto e pode abastecer vários depósitos.",
            2 => "Um depósito guarda 4 maçãs e libera até 15 por minuto.",
            3 => "Transforma duas maçãs em uma porção a cada 4 segundos.",
            _ => "Alimenta um pet a cada 4 segundos. Deixe uma casa livre atrás da tigela."
        };
        if (_botao == 14) return "Comece uma nova fazenda. Use Z para recuperar a anterior.";
        if (_botao == 15) return "Veja uma fábrica equilibrada. Z devolve a sua montagem.";
        if (_mover >= 0 || _ferramenta == Mover) return "Arraste uma máquina ou clique nela e depois em uma casa livre.";
        if (_ferramenta == Remover) return "Clique no trajeto ou na máquina para remover. Z desfaz a operação.";
        if (_origem >= 0)
        {
            if (_via >= 0) return "Desvio marcado. Clique no destino para concluir a ligação.";
            if (_motivo != "") return _motivo;
            return "Clique no destino verde. Use Shift para ligar outro ramal ou marque um desvio no chão.";
        }
        if (Ligando) return "Ligue duas etapas vizinhas com dois cliques. Clique direito remove o trajeto.";
        if (_rede.Unidades.Length == 1 && _ferramenta == 1) return "Coloque um coletor na grade. A macieira da esquerda já produz maçãs.";
        if (_rede.Canais.Length == 0 && _quantidades[1] > 0 && _ferramenta == 1) return "Escolha Tubo ou Esteira. Clique na macieira e depois no coletor.";
        if (_ferramenta == 0) return "Clique para plantar outras macieiras. Nesta versão, as mudas são grátis.";
        if (_sob == Rede.Nativa) return "Macieira nativa fixa. Clique nela e depois em um coletor para fazer a conexão.";
        if (_sob >= 0) return "Arraste para mover ou clique para conectar. Use Shift no destino para criar ramais.";
        if (_ferramenta == 4) return "Escolha a posição da tigela. A casa amarela fica reservada para o pet.";
        return "Clique para colocar " + (_ferramenta == 0 ? "uma macieira" : "um " + Ferramentas[_ferramenta].ToLower()) + ". Use T para ligar as máquinas com tubos.";
    }

    private void CasaIluminada(int casa, Color cor)
    {
        if (casa < 0) return;
        var tam = new Vector2(Tela(1).X - Tela(0).X, Tela(Rede.Passo).Y - Tela(0).Y) * .94f;
        var r = new Rect2(Tela(casa) - tam / 2, tam);
        DrawRect(r, new Color(cor, .18f));
        DrawRect(r, cor, false, 3, true);
    }

    private void Guia()
    {
        if (_alvo >= 0)
        {
            CasaIluminada(_alvo, _proposta == null ? Coral : Menta);
            if (_proposta != null && _proposta.Tipo(_alvo) == 4) CasaIluminada(_alvo - Rede.Passo, Sol);
        }
        if (_via >= 0) CasaIluminada(_via, Sol);
        if (_origem >= 0) CasaIluminada(_origem, Sol);
        else if (_sob >= 0) CasaIluminada(_sob, _ferramenta == Remover ? Coral : Sol);
        if (_proposta == null || _origem < 0) return;
        for (int j = 0; j < _rotas.Length; j++)
        {
            var c = _proposta.Canais[j];
            if (c.De != _alvo && c.Para != _alvo) continue;
            var rota = _rotas[j];
            for (int i = 1; i < rota.Length; i++)
            {
                var a = Tela(rota[i - 1], .36f); var b = Tela(rota[i], .36f);
                DrawLine(a, b, Verde, 8, true); DrawDashedLine(a, b, Menta, 4, 7);
            }
        }
    }

    private string Estado(Estacao u)
    {
        if (_sitio && _editar)
        {
            if (u.Casa == Rede.Varanda) return "Tigela da casa";
            if (u.Casa == Rede.Pereira) return "Pereira";
            if (u.Casa == Rede.Laranjeira) return "Laranjeira";
        }
        if (_editar) return u.Casa == Rede.Nativa ? "Macieira nativa" : Planta.Nomes[u.Tipo];
        var p = _fluxo!.Postos[u.Casa];
        if (_sitio && u.Tipo == 4) return p.Agua == 0 ? "Sem água" : p.Estoque == 0 ? "Sem comida" : "Comendo";
        if (_sitio && u.Tipo == 0 && p.Saidas.Count == 0) return "Livre";
        if (p.Bloqueado) return p.Saidas.Count == 0 ? "Sem saída" : _sitio ? "Em espera" : "Bloqueado";
        if (u.Tipo == 5) return "Bombeando";
        if (u.Tipo == 6) return $"{p.Estoque + p.Prontas} / 4";
        if (_sitio && u.Tipo == 0) return p.Total == 1 ? "1 fruta" : $"{p.Total} frutas";
        if (u.Tipo > 0 && p.Estoque == 0 && !_rede.Canais.Any(c => c.Para == u.Casa)) return "Sem entrada";
        return u.Tipo switch
        {
            0 => p.Total == 1 ? "1 maçã" : $"{p.Total} maçãs",
            1 => p.Decorrido > 0 ? "Colhendo" : "Livre",
            2 => $"{p.Estoque + p.Prontas} / 4",
            3 => p.Decorrido > 0 ? $"{p.Progresso * 100:0}%" : $"{p.Estoque} / 2",
            _ => p.Total == 1 ? "1 porção" : $"{p.Total} porções"
        };
    }

    private void Identificar()
    {
        foreach (var u in _rede.Unidades)
        {
            bool junto = _rede.Tipo(u.Casa - 1) >= 0 || _rede.Tipo(u.Casa + 1) >= 0;
            bool escolhido = _editar && (_origem == u.Casa || _sob == u.Casa);
            bool proximo = _editar && _origem >= 0 && Rede.PodemLigar(_rede.Tipo(_origem), u.Tipo) && _ferramenta != Mover;
            if (_mover == u.Casa && _proposta != null) continue;
            if (proximo) CasaIluminada(u.Casa, Menta);
            var centro = Tela(u.Casa);
            string nome = Estado(u);
            if (junto && _editar && nome.Length >= 10) nome = u.Tipo switch { 3 => "Preparo", 4 => "Tigela", 0 => "Árvore", 6 => "Caixa", _ => nome };
            if (junto && !_editar && nome.Length >= 10) nome = nome == "Sem entrada" ? "Sem fruta" : nome.Replace(" porções", " serv.");
            float largura = junto ? 65 : Mathf.Clamp(nome.Length * 7.6f + 15, 62, 128);
            var cor = escolhido ? Sol : proximo ? Menta : !_editar && _fluxo!.Postos[u.Casa].Bloqueado ? Coral : Fundo;
            float x = centro.X - largura / 2, y = centro.Y + 8;
            Bloco(x, y + 2, largura, 23, Sombra, 11);
            Bloco(x, y, largura, 23, cor, 11);
            Texto(nome, x, y + 16, junto ? 11 : 13, cor == Fundo ? Papel : Tinta, largura);
        }
    }

    private void Icone(int i, Vector2 p, Color tinta)
    {
        void Disco(float x, float y, float raio, Color cor) => DrawCircle(p + new Vector2(x, y), raio, cor, true, -1, true);
        void Linha(float x, float y, float a, float b, Color cor, float esp = 3) => DrawLine(p + new Vector2(x, y), p + new Vector2(a, b), cor, esp, true);
        var ouro = new Color("ffb334");
        var azul = new Color("209284");
        var vermelho = new Color("ee5b34");
        switch (i)
        {
            case Poco:
                foreach (int lado in new[] { -1, 1 }) { Linha(lado * 12, -5, lado * 12, 10, ouro, 4); Linha(0, -16, lado * 18, -5, vermelho, 6); }
                Bloco(p.X - 16, p.Y + 3, 32, 13, azul, 4); Linha(-17, 3, 17, 3, new Color("72d8ff"), 5); break;
            case Caixa:
                Bloco(p.X - 13, p.Y - 15, 26, 31, new Color("238acb"), 6);
                foreach (int lado in new[] { -1, 1 }) Linha(-15, 13 * lado, 15, 13 * lado, new Color("8be5ff"), 5);
                for (int j = -1; j <= 1; j++) Linha(-4, j * 5, 4, j * 5, Papel, 2); break;
            case 0:
                Linha(0, 2, 0, 17, new Color("874b2c"), 7);
                Disco(-8, 0, 10, new Color("4a9948")); Disco(7, 0, 11, new Color("60b14c")); Disco(0, -9, 11, new Color("90c94c"));
                Disco(-9, -2, 4, vermelho); Disco(6, -10, 4, vermelho); Disco(9, 4, 4, vermelho); break;
            case 1:
                Disco(0, 1, 17, azul); Disco(0, 0, 14, Tinta);
                for (int k = 0; k < 4; k++) { var dir = Vector2.Right.Rotated(k * Mathf.Pi / 2 + .28f); DrawLine(p + dir * 7, p + dir * 17, ouro, 7, true); }
                Disco(0, 0, 7, vermelho); Disco(2, -5, 3, new Color("aee05d")); break;
            case 2:
                Bloco(p.X - 15, p.Y - 12, 30, 29, azul, 5); Bloco(p.X - 18, p.Y - 15, 36, 7, ouro, 3);
                Bloco(p.X - 8, p.Y - 4, 16, 16, Papel, 4); Disco(0, 4, 5, vermelho); break;
            case 3:
                Disco(0, 1, 17, vermelho); Disco(0, -1, 14, ouro); Disco(0, -1, 11, Tinta);
                for (int k = 0; k < 3; k++) DrawLine(p, p + Vector2.Right.Rotated(k * Mathf.Tau / 3 - .42f) * 10, Papel, 5, true);
                Disco(0, 0, 4, ouro); break;
            case 4:
                Bloco(p.X - 15, p.Y - 2, 30, 17, vermelho, 7); Bloco(p.X - 19, p.Y - 5, 38, 7, ouro, 3);
                Disco(0, -10, 4, tinta); Disco(-8, -13, 3, tinta); Disco(0, -18, 3, tinta); Disco(8, -13, 3, tinta); break;
            case 5:
                for (int j = 0; j < 4; j++)
                {
                    var v = Vector2.Right.Rotated(j * Mathf.Pi / 2);
                    DrawLine(p, p + v * 17, tinta, 3, true);
                    foreach (int s in new[] { -1, 1 }) DrawLine(p + v * 17, p + v * 17 - v.Rotated(.7f * s) * 9, tinta, 3, true);
                }
                break;
            case 6:
                Bloco(p.X - 20, p.Y - 11, 40, 22, tinta, 10);
                for (int k = -1; k <= 1; k++) Disco(k * 11, 0, 4, azul); break;
            case 7:
                Linha(-17, 0, 17, 0, new Color("8cdfe3"), 16); Linha(-17, -3, 17, -3, Papel, 3);
                foreach (int s in new[] { -1, 1 }) Linha(12 * s, -12, 12 * s, 12, tinta, 5); break;
            case 8:
                Bloco(p.X - 12, p.Y - 9, 24, 25, tinta, 5); Linha(-15, -13, 15, -13, tinta, 4); Linha(-6, -18, 6, -18, tinta, 4);
                foreach (int s in new[] { -1, 1 }) Linha(s * 4, -5, s * 4, 11, azul, 3); break;
            case 9: DrawColoredPolygon(new[] { p + new Vector2(-10, -15), p + new Vector2(15, 0), p + new Vector2(-10, 15) }, tinta); break;
        }
    }

    private void PainelProporcao(Vector2 t)
    {
        float x = t.X - 181;
        Bloco(x, 123, 167, 291, Sombra, 21); Bloco(x, 119, 167, 291, Papel, 21);
        if (_sitio)
        {
            Texto("Na varanda", x, 152, 19, Tinta, 167);
            Texto("Comida", x, 187, 16, Verde, 167);
            Texto("Fruta → Coletor", x, 210, 14, Tinta, 167);
            Texto("↓ Depósito", x, 231, 14, Tinta, 167);
            Texto("↓ Processador", x, 252, 14, Tinta, 167);
            Texto("Água", x, 284, 16, new Color("116eaa"), 167);
            Texto("Poço → Caixa", x, 306, 14, Tinta, 167);
            Texto("Ambos → Tigela", x, 341, 15, Verde, 167);
        }
        else
        {
            Texto("Por macieira", x, 151, 19, Tinta, 167);
            Texto("60 maçãs / min", x, 173, 14, Verde, 167);
            DrawLine(new(x + 15, 186), new(x + 152, 186), new Color("dbdcc5"), 2);
            for (int i = 0; i < 4; i++)
            {
                float y = 198 + i * 39;
                Bloco(x + 12, y, 29, 28, Tinta, 9);
                Texto(i == 1 ? "4" : "2", x + 12, y + 20, 16, Sol, 29);
                Texto(new[] { "Coletores", "Depósitos", "Processadores", "Alimentadores" }[i], x + 47, y + 19, 14, Tinta);
            }
        }
        var b = Botao(15);
        Bloco(b.Position.X, b.Position.Y, b.Size.X, b.Size.Y, _botao == 15 ? Verde : Tinta, 14);
        Texto("G   Ver exemplo", b.Position.X, b.Position.Y + 28, 16, Papel, b.Size.X);
        if (_ferramenta == Tubo)
        {
            var r = Botao(16);
            Bloco(r.Position.X, r.Position.Y, r.Size.X, r.Size.Y, Sol, 14);
            Texto($"R   {Alturas[_nivel]}", r.Position.X, r.Position.Y + 26, 16, Tinta, r.Size.X);
        }
    }

    private void Topo(Vector2 t)
    {
        Bloco(20, 22, 264, 70, Sombra, 21); Bloco(20, 18, 264, 70, Papel, 21);
        Bloco(32, 31, 46, 44, Tinta, 13); Texto(_sitio ? "V8" : "V7", 32, 60, 19, Sol, 46);
        Texto(_sitio ? "Casa e pomar" : "Pomar livre", 91, 48, 22, Tinta);
        int maquinas = _rede.Unidades.Count(u => u.Tipo != 0);
        string legenda = _editar ? $"{maquinas} máq.  •  {_rede.Canais.Length} " + (_rede.Canais.Length == 1 ? "ligação" : "ligações")
            : _pausa ? "Pausado" : _fluxo!.Servidas == 1 ? "1 porção servida" : $"{_fluxo.Servidas} porções servidas";
        Texto(legenda, 92, 70, 14, Verde);
        float x = t.X - 286;
        Bloco(x, 18, 266, 70, Fundo, 21);
        if (_sitio)
        {
            Texto(_editar ? "Cada refeição do pet" : "Estoque da varanda", x, 44, 15, Papel, 266);
            var prato = _fluxo?.Postos[Rede.Varanda];
            Texto(_editar ? "1 porção + 1 dose de água" : $"Comida {prato!.Estoque}/2   •   Água {prato.Agua}/2", x, 71, 17, Sol, 266);
        }
        else
        {
            Texto(_editar ? "Potencial da rede" : $"Últimos 60 s    •    {_fluxo!.UltimoMinuto} porções", x, 44, 15, Papel, 266);
            Texto($"Até {_potencial / 2f:0.#} porções / min".Replace('.', ','), x, 71, 19, Sol, 266);
        }
        if (!_editar) return;
        PainelProporcao(t);
        string[] nomes = { "Z  Desfazer", "Y  Refazer", "S  Salvar", $"H  Histórico {_arquivo.Total}", "X  Nova" };
        for (int i = 0; i < 5; i++)
        {
            var r = Botao(i + 10);
            Bloco(r.Position.X, r.Position.Y, r.Size.X, r.Size.Y, _botao == i + 10 ? Verde : Fundo, 15);
            Texto(nomes[i], r.Position.X, r.Position.Y + 27, 15, Papel, r.Size.X);
        }
    }

    public override void _Draw()
    {
        if (_ocultar || _cenario == null || !Visible) return;
        var t = GetViewportRect().Size;
        if (_editar) Guia();
        if (!_passeio) Identificar();
        Topo(t);
        float meio = t.X / 2;
        float y = t.Y - (_editar ? 145 : 123);
        Bloco(meio - 359, y, 718, 32, Papel, 15);
        Texto(Dica(), meio - 358, y + 22, 15, Tinta, 716);
        if (!_editar)
        {
            Bloco(meio - 340, t.Y - 86, 680, 70, Fundo, 22);
            string[] nomes = { "B   Editar", _passeio ? "C   Ver grade" : "C   Passear", _pausa ? "E   Retomar" : "E   Pausar", $"R   {_velocidade}×" };
            for (int i = 0; i < 4; i++)
            {
                var r = Botao(i);
                Bloco(r.Position.X, r.Position.Y, r.Size.X, r.Size.Y, i == 0 ? Sol : _botao == i ? Verde : new Color("395f55"), 15);
                Texto(nomes[i], r.Position.X, r.Position.Y + 32, 17, i == 0 ? Tinta : Papel, r.Size.X);
            }
            return;
        }
        Bloco(meio - 565, t.Y - 107, 1130, 90, Fundo, 23);
        for (int i = 0; i < 10; i++)
        {
            var r = Botao(i);
            int ferramenta = Ferramenta(i), tipo = TipoPeca(ferramenta);
            bool ativo = ferramenta == _ferramenta;
            var tinta = ativo || i == 9 ? Tinta : Papel;
            var cor = ativo ? Sol : i == 9 ? Menta : i == _botao ? Verde : new Color("36594f");
            Bloco(r.Position.X, r.Position.Y, r.Size.X, r.Size.Y, cor, 15);
            Icone(ferramenta, r.GetCenter() - Vector2.Down * 10, tinta);
            Texto(i == 9 && _fluxo != null ? "Retomar" : tipo >= 0 ? Planta.Nomes[tipo] : Ferramentas[i], r.Position.X, r.End.Y - 9, 14, tinta, r.Size.X);
            if (tipo >= 0)
            {
                var p = r.Position + new Vector2(88, 15);
                DrawCircle(p, 11, Tinta, true, -1, true);
                Texto($"{_quantidades[tipo]}", p.X - 11, p.Y + 4, 12, Papel, 22);
            }
        }
    }
}
