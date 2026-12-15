using Godot;

public partial class Varanda : Node3D
{
    private Lanche _lanche = new();
    private Alimentador _alimentador = null!;
    private Pingo _pingo = null!;
    private Pomar _pomar = null!;
    private readonly Camera3D _camera = new() { Fov = 59, Current = true, Near = .045f };
    private readonly PainelRede _rede = new(), _casa = new();
    private readonly PainelLinha _linha = new();
    private readonly Painel _painel = new();
    private readonly PainelObra _planta = new() { Visible = false };
    private readonly PainelAltura _altura = new() { Visible = false };
    private readonly PainelMaquinas _maquinas = new() { Visible = false };
    private bool _retomarTubos;
    private PainelObra _obra = null!;
    private readonly System.Collections.Generic.Dictionary<int, Historico> _arquivos = new();
    private readonly System.Collections.Generic.Dictionary<int, Montagem> _projetos = new();
    private readonly Camera3D _aerea = new() { Projection = Camera3D.ProjectionType.Orthogonal, Size = 5.95f };
    private Transform3D _vistaAnterior, _vistaTubos;
    private int _versaoAnterior;
    private Sons _sons = null!;
    private float _tempo;

    public override void _Ready()
    {
        var f = new Formas();
        _pomar = new Pomar(this, f);
        _alimentador = new Alimentador(this, f);
        _pingo = new Pingo(this, f);
        AddChild(_camera);
        _sons = new Sons(this);
        var camada = new CanvasLayer();
        AddChild(camada);
        camada.AddChild(_painel);
        camada.AddChild(_planta);
        camada.AddChild(_altura);
        camada.AddChild(_maquinas);
        _obra = _altura;
        string pasta = ProjectSettings.GlobalizePath("user://montagens");
        foreach (int v in new[] { 3, 4, 5 })
        {
            _arquivos[v] = new Historico(pasta, v);
            _projetos[v] = _arquivos[v].Ultima();
        }
        AddChild(_aerea);
        _aerea.RotationDegrees = new(-60, 0, 0);
        _aerea.Position = new Vector3(.1f, Tubo.Altura, .53f) + _aerea.Basis.Z * 9;
        Inicio();
        camada.AddChild(_linha);
        _linha.Preparar(this, f, _sons, pasta);
        camada.AddChild(_rede);
        _rede.Preparar(this, f, _sons, pasta);
        camada.AddChild(_casa);
        _casa.Preparar(this, f, _sons, pasta, true);
        MostrarFazenda(8);
    }

    private void MostrarFazenda(int versao)
    {
        bool ativa = versao >= 6;
        _pomar.LinhaAtiva = ativa;
        _alimentador.Visivel = _pingo.Visivel = _painel.Visible = !ativa;
        _linha.Abrir(versao == 6);
        _rede.Abrir(versao == 7);
        _casa.Abrir(versao == 8);
        if (!ativa) _camera.MakeCurrent();
    }

    private void Inicio()
    {
        _lanche = new Lanche(_alimentador.Versao >= 3);
        _tempo = 0;
        _camera.Position = new(2.41f, 1.82f, 3.84f);
        _camera.RotationDegrees = new(-13.7f, 30, 0);
        if (_alimentador.Versao == 4) VistaDaVaranda();
        if (_alimentador.Versao == 5) VistaDaFazenda();
        if (_alimentador.Versao == 3)
        {
            _camera.Position = new(1.88f, 1.94f, 4.48f);
            _camera.RotationDegrees = new(-14, 23, 0);
        }
    }

    private void VistaDaVaranda()
    {
        _camera.Position = new(2.32f, 1.82f, 4.92f);
        _camera.RotationDegrees = new(-3.7f, 24, 0);
    }

    private void VistaDaFazenda()
    {
        _camera.Position = new(1.35f, 1.82f, 5.55f);
        _camera.RotationDegrees = new(-5, 14, 0);
    }

    private void Posicionar(bool retomar)
    {
        _retomarTubos = retomar;
        _vistaTubos = _camera.Transform;
        _altura.Fechar();
        _altura.Visible = false;
        VistaDaFazenda();
        _camera.RotationDegrees = new(-20, 14, 0);
        _maquinas.Abrir(_camera, _alimentador, _pingo, _altura.Rascunho, _arquivos[5].Total);
    }

    private void Posicionar(PainelMaquinas.Acao acao)
    {
        if (acao == PainelMaquinas.Acao.Nenhuma) return;
        _sons.Clicar();
        if (acao == PainelMaquinas.Acao.Mudou) return;
        _maquinas.Fechar();
        if (acao == PainelMaquinas.Acao.Cancelar && !_retomarTubos)
        {
            Editar(PainelObra.Acao.Sair);
            return;
        }
        if (acao == PainelMaquinas.Acao.Cancelar) _camera.Transform = _vistaTubos;
        else _camera.RotationDegrees = new(-5, _camera.RotationDegrees.Y, 0);
        if (acao == PainelMaquinas.Acao.Historico)
            _altura.Abrir(_camera, _arquivos[5].Ultima(), _arquivos[5]);
        else if (acao == PainelMaquinas.Acao.Conectar && _altura.Rascunho.Maquinas != _maquinas.Proposta)
            _altura.Abrir(_camera, new Montagem(_maquinas.Proposta), _arquivos[5]);
        else _altura.Visible = true;
        _alimentador.Montar(_altura.Rascunho, 5);
    }

    private void Construir(int versao, bool mover = false)
    {
        _versaoAnterior = _alimentador.Versao;
        _vistaAnterior = _camera.Transform;
        _obra = versao >= 4 ? _altura : _planta;
        _sons.SilenciarMotor();
        _painel.Visible = false;
        Input.MouseMode = Input.MouseModeEnum.Visible;
        if (versao >= 4)
        {
            if (versao == 4 && _versaoAnterior != 4) VistaDaVaranda();
            if (versao == 5 && _versaoAnterior != 5) VistaDaFazenda();
            _camera.MakeCurrent();
        }
        else _aerea.MakeCurrent();
        _obra.Abrir(versao >= 4 ? _camera : _aerea, _projetos[versao], _arquivos[versao]);
        if (versao == 5 && (mover || !_obra.Rascunho.Maquinas.HasValue)) Posicionar(false);
        else _alimentador.Montar(_obra.Rascunho, versao);
    }

    private void Exibir(int versao)
    {
        if (versao < 3) _alimentador.Escolher(versao);
        else _alimentador.Montar(_projetos[versao], versao);
    }

    private void Editar(PainelObra.Acao acao)
    {
        if (acao == PainelObra.Acao.Nenhuma) return;
        _sons.Clicar();
        int v = _alimentador.Versao;
        if (acao == PainelObra.Acao.Alterou)
        {
            _alimentador.Montar(_obra.Rascunho, v);
            return;
        }
        if (v >= 4) _altura.Fechar();
        if (acao == PainelObra.Acao.Testar)
        {
            _projetos[v] = _obra.Rascunho.Copiar();
            _arquivos[v].Salvar(_projetos[v]);
            var vista = _camera.Transform;
            Inicio();
            if (v >= 4) _camera.Transform = vista;
            _lanche.AlternarMotor();
            _painel.Informar(_arquivos[v].Falhou ? "Erro ao salvar no disco" : $"V{v} · Montagem salva");
        }
        else
        {
            Exibir(_versaoAnterior);
            _camera.Transform = _vistaAnterior;
        }
        _camera.MakeCurrent();
        _obra.Visible = false;
        _painel.Visible = true;
    }

    private void TrocarVersao(int versao, bool editar)
    {
        if (_obra.Visible || _maquinas.Visible)
        {
            if (versao == _alimentador.Versao) return;
            if (_maquinas.Visible) _maquinas.Fechar();
            Editar(PainelObra.Acao.Sair);
        }
        if (versao >= 6) { MostrarFazenda(versao); return; }
        if (_linha.Ativa || _rede.Ativa || _casa.Ativa) MostrarFazenda(versao);
        if (versao >= 3 && (editar || !_projetos[versao].Conectada)) Construir(versao);
        else Exibir(versao);
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true, Echo: false } numero &&
            numero.Keycode >= Key.Key1 && numero.Keycode <= Key.Key8)
        {
            TrocarVersao(1 + (int)numero.Keycode - (int)Key.Key1, true);
            return;
        }
        if (_casa.Ativa) { _casa.Entrada(e); return; }
        if (_rede.Ativa) { _rede.Entrada(e); return; }
        if (_linha.Ativa) { _linha.Entrada(e); return; }
        if (_maquinas.Visible)
        {
            Posicionar(_maquinas.Entrada(e));
            return;
        }
        if (_obra.Visible)
        {
            if (_alimentador.Versao == 5 && (e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.M } ||
                e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } clique &&
                PainelAltura.MoverMaquinas.HasPoint(clique.Position))) Posicionar(true);
            else Editar(_obra.Entrada(e));
            return;
        }
        if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
            Input.MouseMode = Input.MouseModeEnum.Captured;
        if (e is InputEventMouseMotion m && Input.MouseMode == Input.MouseModeEnum.Captured)
            Olhar(-m.Relative * .0024f);
        if (e is not InputEventKey { Pressed: true, Echo: false } tecla) return;
        switch (tecla.Keycode)
        {
            case Key.Escape: Input.MouseMode = Input.MouseModeEnum.Visible; break;
            case Key.E when !_lanche.Terminou:
                _lanche.AlternarMotor();
                _sons.Clicar();
                break;
            case Key.F when !_lanche.Terminou:
                _lanche.Chamar();
                _sons.Chamar();
                break;
            case Key.Tab: _painel.Visible = !_painel.Visible; break;
            case Key.M when _alimentador.Versao == 5: Construir(5, true); break;
            case Key.B: Construir(_alimentador.Versao >= 3 ? _alimentador.Versao : 5); break;
            case Key.V:
                TrocarVersao(_alimentador.Versao == 1 ? 5 : _alimentador.Versao - 1, false);
                break;
            case Key.G when !_alimentador.UsaTubo: _alimentador.Esteira.TrocarPiso(); break;
            case Key.R: Inicio(); break;
        }
    }

    private void Olhar(Vector2 giro)
    {
        Vector3 r = _camera.Rotation;
        _camera.Rotation = new(Mathf.Clamp(r.X + giro.Y, -1.48f, 1.28f), r.Y + giro.X, 0);
    }

    private void Caminhar(float dt)
    {
        int Tecla(Key k) => Input.IsKeyPressed(k) ? 1 : 0;
        if (!_obra.Visible && !_maquinas.Visible) Olhar(new Vector2(Tecla(Key.Left) - Tecla(Key.Right), Tecla(Key.Up) - Tecla(Key.Down)) * dt * 1.6f);
        var dir = new Vector3(Tecla(Key.D) - Tecla(Key.A), 0, Tecla(Key.S) - Tecla(Key.W));
        var pos = _camera.Position + dir.Normalized().Rotated(Vector3.Up, _camera.Rotation.Y) * dt * 2.9f;
        bool fazenda = _alimentador.Versao == 5;
        pos.X = fazenda ? Mathf.Clamp(pos.X, -4.65f, 4.65f) : Mathf.Clamp(pos.X, -4.05f, 4.05f);
        pos.Z = fazenda ? Mathf.Clamp(pos.Z, -4.1f, 5.7f) : Mathf.Clamp(pos.Z, -2.15f, 4.95f);
        if (_maquinas.Visible) { _camera.Position = pos; return; }
        // Mantém o observador fora do depósito, da tigela e do pet.
        if (fazenda) Desviar(_alimentador.PosicaoDeposito, .99f);
        else if (pos.X < -1.68f && pos.X > -3.43f && Mathf.Abs(pos.Z) < .94f)
        {
            if (Mathf.Abs(_camera.Position.Z) >= .94f) pos.Z = _camera.Position.Z;
            else pos.X = _camera.Position.X;
        }
        pos = _alimentador.Desviar(pos);
        Desviar(_alimentador.PosicaoTigela);
        Desviar(_pingo.Posicao);
        _camera.Position = pos;

        void Desviar(Vector3 obstaculo, float raio = .74f)
        {
            Vector3 distancia = new(pos.X - obstaculo.X, 0, pos.Z - obstaculo.Z);
            if (distancia.Length() < raio)
                pos += (distancia.IsZeroApprox() ? Vector3.Back : distancia.Normalized()) * (raio - distancia.Length());
        }
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        _tempo += dt;
        _pomar.Animar(_tempo, _alimentador.Versao == 5);
        if (_casa.Ativa) { _casa.Simular(dt); return; }
        if (_rede.Ativa) { _rede.Simular(dt); return; }
        if (_linha.Ativa) { _linha.Simular(dt); return; }
        Vector3? alvo = _alimentador.Versao == 5 && (!_maquinas.Visible || _maquinas.EscolhendoTigela)
            ? _alimentador.PosicaoTigela : null;
        if (_obra.Visible || _maquinas.Visible)
        {
            if (_altura.Visible || _maquinas.Visible) Caminhar(dt);
            _pingo.Animar(_lanche, _tempo, alvo);
            return;
        }
        Caminhar(dt);
        bool cheiaAntes = _lanche.TigelaCheia;
        int comeuAntes = _lanche.Comeu;
        _lanche.Avancar(dt, _alimentador.Comprimento);
        _sons.Atualizar(_lanche, cheiaAntes, comeuAntes);
        _painel.Atualizar(_lanche, _alimentador, dt);
        _pingo.Animar(_lanche, _tempo, alvo);
        _alimentador.Atualizar(_lanche);
    }
}
