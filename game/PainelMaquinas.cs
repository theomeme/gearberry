using Godot;

// A posição do cursor é projetada no chão da fazenda. Cada casa da grade tem
// exatamente o comprimento de um trecho de tubo.
public partial class PainelMaquinas : Painel
{
    public enum Acao { Nenhuma, Mudou, Conectar, Cancelar, Historico }
    private static readonly Color Verde = new("12674e"), Claro = new("aaffc6"), Erro = new("f66b50");
    private Camera3D _camera = null!;
    private Pingo _pingo = null!;
    private Instalacao? _anterior;
    private Alimentador _modelo = null!;
    private Encaixe _corpo, _tigela, _direcao, _selecao;
    private bool _escolhendoTigela, _girando;
    private float _aviso;
    private string _erro = "";
    private int _historico;
    public Instalacao Proposta => new(_corpo, new(_corpo.X + _direcao.X, _corpo.Z + _direcao.Z), _tigela);
    public bool EscolhendoTigela => _escolhendoTigela;
    private bool Valida => _escolhendoTigela ? Proposta.Valida : Instalacao.MotorValido(_corpo, Proposta.Saida);

    public void Abrir(Camera3D camera, Alimentador modelo, Pingo pingo, Montagem projeto, int historico)
    {
        _camera = camera;
        _modelo = modelo;
        _pingo = pingo;
        var atual = projeto.Maquinas;
        _anterior = projeto.Trechos > 0 ? atual : null;
        _historico = historico;
        _escolhendoTigela = _girando = false;
        _aviso = 0;
        _corpo = atual?.Deposito ?? new(-1, 0);
        _tigela = atual?.Tigela ?? Montagem.Destino;
        _direcao = atual is Instalacao m ? new(m.Saida.X - _corpo.X, m.Saida.Z - _corpo.Z) : new(1, 0);
        Input.MouseMode = Input.MouseModeEnum.Visible;
        _modelo.IniciarPosicionamento();
        Visible = true;
        Selecionar(_corpo);
    }

    public void Fechar()
    {
        Visible = _girando = false;
        Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    private void Selecionar(Encaixe ponto)
    {
        if (!Instalacao.Dentro(ponto)) return;
        _selecao = ponto;
        if (_escolhendoTigela) _tigela = ponto;
        else _corpo = ponto;
        _modelo.Prever(Proposta, _escolhendoTigela, Valida);
        _aviso = 0;
        QueueRedraw();
    }

    private Encaixe? SobCursor(Vector2 tela)
    {
        Vector3 origem = _camera.ProjectRayOrigin(tela), raio = _camera.ProjectRayNormal(tela);
        if (raio.Y > -.001f) return null;
        var p = origem - raio * (origem.Y / raio.Y);
        var casa = new Encaixe(Mathf.RoundToInt((p.X - CaminhoTubo.EntradaX) / CaminhoTubo.Passo),
            Mathf.RoundToInt(p.Z / CaminhoTubo.Passo));
        return Instalacao.Dentro(casa) ? casa : null;
    }

    private Rect2 Botao(int i) => new(GetViewportRect().Size.X / 2 - 312 + 208 * i, GetViewportRect().Size.Y - 101, 204, 50);
    private Acao Avisar(string mensagem)
    {
        _aviso = 1.8f;
        _erro = mensagem;
        return Acao.Nenhuma;
    }

    public Acao Entrada(InputEvent evento)
    {
        if (evento is InputEventMouseButton { ButtonIndex: MouseButton.Right } direito)
        {
            _girando = direito.Pressed;
            Input.MouseMode = _girando ? Input.MouseModeEnum.Captured : Input.MouseModeEnum.Visible;
        }
        if (evento is InputEventMouseMotion mouse)
        {
            if (_girando)
            {
                var r = _camera.Rotation;
                _camera.Rotation = new(Mathf.Clamp(r.X - mouse.Relative.Y * .0024f, -1.48f, 1.28f),
                    r.Y - mouse.Relative.X * .0024f, 0);
            }
            else if (mouse.Position.Y < GetViewportRect().Size.Y - 112 && SobCursor(mouse.Position) is Encaixe p)
                Selecionar(p);
            return Acao.Nenhuma;
        }
        Key tecla = evento is InputEventKey { Pressed: true, Echo: false } k ? k.Keycode : Key.None;
        if (evento is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } clique)
        {
            if (Botao(0).HasPoint(clique.Position)) tecla = Key.E;
            else if (Botao(1).HasPoint(clique.Position)) tecla = _escolhendoTigela ? Key.Z : Key.R;
            else if (Botao(2).HasPoint(clique.Position)) tecla = Key.H;
            else if (SobCursor(clique.Position) is Encaixe p)
            {
                Selecionar(p);
                tecla = Key.E;
            }
            else return Avisar("Clique dentro da área pontilhada.");
        }

        switch (tecla)
        {
            case Key.Escape: return Acao.Cancelar;
            case Key.H: return _historico > 0 ? Acao.Historico : Avisar("O histórico começa ao testar o primeiro tubo.");
            case Key.Left: Selecionar(new(_selecao.X - 1, _selecao.Z)); break;
            case Key.Right: Selecionar(new(_selecao.X + 1, _selecao.Z)); break;
            case Key.Up: Selecionar(new(_selecao.X, _selecao.Z - 1)); break;
            case Key.Down: Selecionar(new(_selecao.X, _selecao.Z + 1)); break;
            case Key.R when !_escolhendoTigela:
                _direcao = new(-_direcao.Z, _direcao.X);
                Selecionar(_corpo);
                return Acao.Mudou;
            case Key.Backspace:
            case Key.Z:
                if (!_escolhendoTigela) return Acao.Cancelar;
                _escolhendoTigela = false;
                Selecionar(_corpo);
                return Acao.Mudou;
            case Key.Enter:
            case Key.E:
                if (!Valida) return Avisar(_escolhendoTigela ? "Deixe espaço para os tubos e para o Pingo." : "Gire a saída para dentro da área ou mova o depósito.");
                if (_escolhendoTigela) return Acao.Conectar;
                _escolhendoTigela = true;
                Selecionar(_tigela);
                return Acao.Mudou;
        }
        return Acao.Nenhuma;
    }

    public override void _Process(double delta)
    {
        if (!Visible) return;
        _aviso -= (float)delta;
        QueueRedraw();
    }

    private Vector2 Tela(Vector3 p) => _camera.UnprojectPosition(p);
    private void Marcar(Encaixe casa, Color cor)
    {
        var baseP = CaminhoTubo.Chao(casa);
        float d = CaminhoTubo.Passo * .48f;
        Vector3[] cantos = { new(-d,0,-d), new(d,0,-d), new(d,0,d), new(-d,0,d) };
        var vertices = new Vector2[4];
        for (int i = 0; i < 4; i++)
        {
            if (_camera.IsPositionBehind(baseP + cantos[i])) return;
            vertices[i] = Tela(baseP + cantos[i]);
        }
        DrawColoredPolygon(vertices, new Color(cor, .14f));
        for (int i = 0; i < 4; i++) DrawLine(vertices[i], vertices[(i+1)%4], cor, 3, true);
    }

    public override void _Draw()
    {
        if (_camera == null) return;
        var tela = GetViewportRect().Size;
        // Evita desenhar a grade por cima do rosto do Pingo.
        Rect2 areaPet = new();
        var centroPet = _pingo.Posicao + Vector3.Up * .62f;
        if (!_camera.IsPositionBehind(centroPet))
        {
            Vector2 centro = Tela(centroPet);
            float raio = centro.DistanceTo(Tela(centroPet + _camera.Basis.X * .57f));
            areaPet = new Rect2(centro - Vector2.One * raio, Vector2.One * 2 * raio);
        }
        float meio = tela.X / 2;
        for (int z = Instalacao.Fundo; z <= Instalacao.Frente; z++)
            for (int x = Instalacao.Esquerda; x <= Instalacao.Direita; x++)
            {
                var p = CaminhoTubo.Chao(new(x,z));
                if (_camera.IsPositionBehind(p)) continue;
                var t = Tela(p);
                if (t.Y > tela.Y - 117 || areaPet.HasPoint(t)) continue;
                DrawCircle(t, 4.8f, new Color("18363097"), true, -1, true);
                DrawCircle(t, 3, Papel, true, -1, true);
                void Linha(Encaixe vizinho)
                {
                    var q = CaminhoTubo.Chao(vizinho);
                    if (!Instalacao.Dentro(vizinho) || _camera.IsPositionBehind(q)) return;
                    var fim = Tela(q);
                    if (!areaPet.HasPoint(fim) && fim.DistanceTo(t) < 800)
                        DrawDashedLine(t, fim, new Color("fff9e981"), 1.5f, 5);
                }
                Linha(new(x + 1, z));
                Linha(new(x, z + 1));
            }

        Marcar(_selecao, Valida ? Claro : Erro);
        if (!_escolhendoTigela) Marcar(Proposta.Saida, Valida ? Sol : Erro);
        else Marcar(Proposta.Pet, Valida ? Sol : Erro);
        var saida = CaminhoTubo.Chao(Proposta.Saida) + Vector3.Up * .55f;
        if (!_camera.IsPositionBehind(saida))
        {
            var pos = Tela(saida);
            DrawLine(pos, pos - Vector2.Down * 37, Sol, 3, true);
            DrawCircle(pos, 6, Sol, true, -1, true);
            Bloco(pos.X - 37, pos.Y - 65, 74, 30, Fundo, 15);
            Texto("Saída", pos.X - 37, pos.Y - 44, 15, Sol, 74);
        }

        Bloco(24, 28, 327, 75, Sombra, 22);
        Bloco(24, 24, 327, 75, Papel, 22);
        Bloco(38, 40, 44, 42, Tinta, 13);
        Texto("V5", 38, 67, 18, Sol, 44);
        Texto(_escolhendoTigela ? "Coloque o alimentador" : "Coloque o depósito", 95, 56, 20, Tinta);
        Texto(_escolhendoTigela ? "2 de 3    •    Alimentação" : "1 de 3    •    Armazenamento", 96, 79, 15, Verde);
        Bloco(tela.X - 206, 24, 182, 44, Fundo, 22);
        DrawCircle(new(tela.X - 183, 46), 6, Valida ? Claro : Erro, true, -1, true);
        Texto(Valida ? "Local livre" : "Sem espaço", tela.X - 164, 52, 16, Papel);

        string dica = _aviso > 0 ? _erro : !Valida ? (_escolhendoTigela ? "Afaste a tigela do depósito e deixe espaço para o Pingo." : "Gire a saída ou afaste o depósito da borda.") :
            _escolhendoTigela && _anterior.HasValue && _anterior != Proposta ? "Ao confirmar a mudança, você terá que refazer os tubos. Esc cancela." :
            _escolhendoTigela ? "Clique para colocar a tigela. O espaço amarelo fica para o Pingo." :
            "Clique no chão para posicionar o depósito. A saída fica em amarelo.";
        Bloco(meio - 310, tela.Y - 154, 620, 39, Papel, 19);
        Texto(dica, meio - 310, tela.Y - 128, 16, Tinta, 620);
        Bloco(meio - 321, tela.Y - 110, 642, 68, Fundo, 22);
        for (int i = 0; i < 3; i++)
        {
            var r = Botao(i);
            bool foco = i == 0 ? Valida : r.HasPoint(GetViewport().GetMousePosition());
            if (foco) Bloco(r.Position.X, r.Position.Y, r.Size.X, r.Size.Y, Sol, 16);
            var (k, nome) = i switch
            {
                0 => ("E", "Posicionar"),
                1 => _escolhendoTigela ? ("Z", "Voltar") : ("R", "Girar saída"),
                _ => ("H", $"Histórico ({_historico})")
            };
            Atalho(r.Position.X + 19, r.Position.Y + 10, k, nome, foco);
        }
        Bloco(meio - 303, tela.Y - 37, 606, 26, Papel, 13);
        Texto("WASD andar    •    Arraste com o direito para olhar    •    Setas mover    •    Esc sair", meio - 303, tela.Y - 19, 14, Tinta, 606);
    }
}
