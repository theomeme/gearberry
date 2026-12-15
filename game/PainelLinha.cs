using Godot;
using System;
using System.Collections.Generic;

// Editor da V6. A planta só muda ao confirmar uma operação válida.
// O painel usa a câmera ortográfica para projetar as mesmas casas que recebe no clique.
public partial class PainelLinha : Painel
{
    private readonly Camera3D _mapa = new() { Projection = Camera3D.ProjectionType.Orthogonal, Size = 11.65f };
    private readonly Camera3D _olhos = new() { Fov = 66, Near = .045f };
    private Fazenda _fazenda = null!;
    private Sons _som = null!;
    private ArquivoLinha _arquivo = null!;
    private Planta _planta = Planta.Inicial();
    private readonly Stack<Planta> _anteriores = new(), _proximas = new();
    private int _historico;
    private Producao? _ciclo;
    private int _modo = 2, _nivel, _origem = -1, _via = -1, _arrasto = -1, _sob = -1, _casa = -1;
    private Vector2 _inicio, _mouse;
    private bool _arrastando, _primeira, _oculto;
    private string _aviso = "";
    private float _duracao, _tempo;
    public bool Ativa => _fazenda.Raiz.Visible;
    private bool Editando => _ciclo == null;
    private bool Movendo => _modo == 0 || _arrastando && IndiceLigacao(_sob) < 0;
    private int Tipo => _modo == 1 ? 1 : 2 + _nivel;
    private int Falta => Array.FindIndex(_planta.Ligacoes, l => !l.Ativa);
    private string Nome(int i) => Planta.Nomes[i];
    private static readonly string[] Alturas = { "0,95 m", "1,55 m", "2,55 m" };

    public void Preparar(Node3D raiz, Formas formas, Sons som, string pasta)
    {
        _som = som;
        _arquivo = new ArquivoLinha(pasta);
        _historico = _arquivo.Total;
        if (_historico > 0) _planta = _arquivo.Ler(_historico - 1);
        _fazenda = new Fazenda(raiz, formas);
        _fazenda.Montar(_planta);
        raiz.AddChild(_mapa);
        raiz.AddChild(_olhos);
        _mapa.RotationDegrees = new(-56, 0, 0);
        _mapa.Position = new Vector3(0, .46f, .68f) + _mapa.Basis.Z * 22;
    }

    public void Abrir(bool ativo)
    {
        _fazenda.Raiz.Visible = Visible = ativo;
        _som.SilenciarMotor();
        Input.MouseMode = Input.MouseModeEnum.Visible;
        Cancelar();
        _primeira = _oculto = false;
        if (!ativo) return;
        _modo = 2;
        _mapa.MakeCurrent();
        _ciclo = null;
        _duracao = 0;
        _fazenda.Prever(_planta, -1, -1);
        _fazenda.Animar(null, _tempo);
        Apontar(GetViewport().GetMousePosition());
        QueueRedraw();
    }

    private void Cancelar()
    {
        _origem = _via = _arrasto = -1;
        _arrastando = false;
    }

    private void Avisar(string texto)
    {
        _aviso = texto;
        _duracao = 2.35f;
    }

    private void Exibir(Planta p)
    {
        _planta = p;
        _fazenda.Montar(p);
        _som.Clicar();
        _duracao = 0;
        Cancelar();
    }

    private bool Aplicar(Planta p)
    {
        if (!p.Tracar(out _))
        {
            Avisar("Sem espaço. Deixe uma casa atrás da tigela e evite cruzamentos.");
            return false;
        }
        _anteriores.Push(_planta);
        _proximas.Clear();
        _historico = _arquivo.Total;
        Exibir(p);
        return true;
    }

    private void Voltar(bool refazer)
    {
        if (_origem >= 0) { Cancelar(); return; }
        var origem = refazer ? _proximas : _anteriores;
        if (!origem.TryPop(out var p)) { Avisar(refazer ? "Nada para refazer." : "Nada para desfazer."); return; }
        (refazer ? _anteriores : _proximas).Push(_planta);
        Exibir(p);
    }

    private void Historico()
    {
        if (_arquivo.Total == 0) { Avisar("Inicie uma produção para guardar sua montagem."); return; }
        int i = (_historico + _arquivo.Total - 1) % _arquivo.Total;
        Aplicar(_arquivo.Ler(i));
        _historico = i;
        Avisar($"Montagem {i + 1} de {_arquivo.Total}   •   Z volta ao projeto anterior");
    }

    private void Testar()
    {
        if (Falta >= 0) { Avisar($"Ligue {Nome(Falta)} e {Nome(Falta + 1)} antes de iniciar."); return; }
        Cancelar();
        _fazenda.Prever(_planta, -1, -1);
        _ciclo = new Producao(_planta);
        _duracao = 0;
        _oculto = false;
        _som.Clicar();
        if (!_arquivo.Salvar(_planta)) Avisar("A produção iniciou, mas a gravação falhou.");
        _historico = _arquivo.Total;
    }

    private void Camera()
    {
        _primeira = !_primeira;
        Input.MouseMode = Input.MouseModeEnum.Visible;
        if (!_primeira) { _mapa.MakeCurrent(); return; }
        _olhos.Position = new(.0f, 1.78f, 5.05f);
        _olhos.RotationDegrees = new(-10, 0, 0);
        _olhos.MakeCurrent();
    }

    private Vector2 Tela(int casa, float altura = 0) => _mapa.UnprojectPosition(Fazenda.Chao(casa) + Vector3.Up * altura);
    private bool Compacto(int i)
    {
        int casa = _planta.Casas[i];
        foreach (int c in _planta.Casas)
            if (Math.Abs(casa - c) == 1 && casa / Planta.Colunas == c / Planta.Colunas) return true;
        return false;
    }
    private Rect2 Rotulo(int i)
    {
        Vector2 p = Tela(_planta.Casas[i]);
        float largura = Compacto(i) ? 85 : i >= 3 ? 126 : 103;
        return new Rect2(p.X - largura / 2, p.Y + 14, largura, 29);
    }

    private void Apontar(Vector2 pos)
    {
        _mouse = pos;
        Vector3 o = _mapa.ProjectRayOrigin(pos), dir = _mapa.ProjectRayNormal(pos);
        _casa = Fazenda.Casa(o - dir * (o.Y / dir.Y));
        _sob = -1;
        if (BotaoEm(pos) >= 0) { _casa = -1; return; }
        // O topo dos modelos também pode ser clicado, inclusive a copa da macieira.
        for (int i = 4; i >= 0; i--)
        {
            var p = Tela(_planta.Casas[i]);
            float altura = i == 0 ? 100 : i == 4 ? 49 : 68;
            if (Rotulo(i).HasPoint(pos) || new Rect2(p.X - 38, p.Y - altura, 76, altura + 16).HasPoint(pos) ||
               _casa == _planta.Casas[i]) { _sob = i; break; }
        }
    }

    private int IndiceLigacao(int alvo) => alvo >= 0 && _origem >= 0 && Math.Abs(alvo - _origem) == 1 ? Math.Min(alvo, _origem) : -1;
    private void Conectar(int destino)
    {
        int i = IndiceLigacao(destino);
        if (i < 0) { Avisar("Ligue máquinas consecutivas na ordem dos números."); return; }
        Aplicar(_planta.Ligar(i, new(Tipo, _via)));
    }

    private void Clique()
    {
        if (_origem < 0)
        {
            if (_sob >= 0) { _origem = _sob; _duracao = 0; _som.Clicar(); }
            else Avisar("Clique em uma máquina ou no nome dela.");
            return;
        }
        if (_sob == _origem && (_modo != 0 || _casa == _planta.Casas[_origem])) { Cancelar(); return; }
        if (_modo == 0)
        {
            if (_casa >= 0) Aplicar(_planta.Mover(_origem, _casa));
            else Cancelar();
        }
        else if (_sob >= 0) Conectar(_sob);
        else if (_casa >= 0 && _casa != _planta.Pet)
        {
            _via = _via == _casa ? -1 : _casa;
            _duracao = 0;
        }
        else Cancelar();
    }

    private void Ferramenta(int modo)
    {
        if (modo == 0 || _modo == 0) Cancelar();
        _modo = modo;
        _duracao = 0;
    }

    private void Comando(Key tecla)
    {
        if (Editando)
        {
            switch (tecla)
            {
                case Key.Escape: Cancelar(); break;
                case Key.M: Ferramenta(0); break;
                case Key.F: Ferramenta(1); break;
                case Key.T: Ferramenta(2); break;
                case Key.Q:
                case Key.R:
                    Ferramenta(2); _nivel = (_nivel + (tecla == Key.R ? 1 : 2)) % 3; break;
                case Key.Z: Voltar(false); break;
                case Key.Y: Voltar(true); break;
                case Key.H: Historico(); break;
                case Key.X: Aplicar(_planta with { Ligacoes = new Ligacao[4] }); break;
                case Key.A:
                    var p = _planta;
                    for (int i = 0; i < 4; i++) if (!p.Ligacoes[i].Ativa) p = p.Ligar(i, new(Tipo));
                    Aplicar(p);
                    break;
                case Key.Enter: case Key.E: Testar(); break;
            }
        }
        else
        {
            switch (tecla)
            {
                case Key.B: case Key.M: Abrir(true); break;
                case Key.C: Camera(); break;
                case Key.Tab: _oculto = !_oculto; break;
                case Key.R: Testar(); break;
                case Key.E:
                case Key.Space:
                    if (_ciclo!.Fim) Testar(); else _ciclo.Pausa = !_ciclo.Pausa;
                    break;
                case Key.F: _ciclo!.Pet.Chamar(); _som.Chamar(); break;
                case Key.Escape:
                    if (Input.MouseMode == Input.MouseModeEnum.Captured) Input.MouseMode = Input.MouseModeEnum.Visible;
                    else if (_primeira) Camera(); else Abrir(true);
                    break;
            }
        }
    }

    public void Entrada(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true, Echo: false } k) { Comando(k.Keycode); return; }
        if (e is InputEventMouseMotion m)
        {
            if (_primeira && Input.MouseMode == Input.MouseModeEnum.Captured)
            {
                var r = _olhos.Rotation;
                _olhos.Rotation = new(Mathf.Clamp(r.X - m.Relative.Y * .0025f, -1.4f, 1.2f), r.Y - m.Relative.X * .0025f, 0);
                return;
            }
            Apontar(m.Position);
            if (_arrasto >= 0 && _inicio.DistanceTo(m.Position) > 9)
            {
                _arrastando = true;
                _origem = _arrasto;
            }
            return;
        }
        if (e is not InputEventMouseButton b) return;
        Apontar(b.Position);
        if (b.ButtonIndex == MouseButton.Right && b.Pressed)
        {
            if (!Editando) { Input.MouseMode = Input.MouseModeEnum.Visible; return; }
            if (_origem >= 0) { Cancelar(); return; }
            int ligacao = _fazenda.LigacaoEm(_mapa, b.Position);
            if (ligacao >= 0) Aplicar(_planta.Ligar(ligacao, new(0)));
            return;
        }
        if (b.ButtonIndex != MouseButton.Left) return;
        if (b.Pressed)
        {
            int botao = BotaoEm(b.Position);
            if (botao >= 0) { Comando(Botoes()[botao].tecla); return; }
            if (_primeira) { Input.MouseMode = Input.MouseModeEnum.Captured; return; }
            if (!Editando) return;
            _inicio = b.Position;
            _arrasto = _origem < 0 ? _sob : -1;
            if (_arrasto < 0) Clique();
        }
        else if (_arrasto >= 0)
        {
            int alvo = _arrasto;
            _arrasto = -1;
            if (!_arrastando) { Clique(); return; }
            _arrastando = false;
            if (_modo != 0 && IndiceLigacao(_sob) >= 0) Conectar(_sob);
            else if (_casa >= 0 && _casa != _planta.Casas[alvo]) Aplicar(_planta.Mover(alvo, _casa));
            Cancelar();
        }
    }

    public void Simular(float dt)
    {
        if (_ciclo?.Pausa != true) _tempo += dt;
        _duracao -= dt;
        if (_ciclo != null)
        {
            int antes = _ciclo.Pet.Comeu;
            bool cheia = _ciclo.Pet.TigelaCheia;
            _ciclo.Avancar(dt);
            _som.Atualizar(_ciclo.Pet, cheia, antes, !_ciclo.Pausa && !_ciclo.Fim);
        }
        if (_primeira)
        {
            int K(Key k) => Input.IsKeyPressed(k) ? 1 : 0;
            var dir = new Vector3(K(Key.D) - K(Key.A), 0, K(Key.S) - K(Key.W));
            var pos = _olhos.Position + dir.Normalized().Rotated(Vector3.Up, _olhos.Rotation.Y) * dt * 4.2f;
            pos.X = Mathf.Clamp(pos.X, -8.94f, 8.94f);
            pos.Z = Mathf.Clamp(pos.Z, -5.05f, 5.05f);
            _olhos.Position = _fazenda.Desviar(pos);
        }
        if (Editando)
        {
            bool mover = Movendo && _origem >= 0 && _casa >= 0 && Array.IndexOf(_planta.Casas, _casa) < 0;
            _fazenda.Prever(_planta, mover ? _origem : -1, _casa);
        }
        _fazenda.Animar(_ciclo, _tempo);
        QueueRedraw();
    }

    private static readonly Color Verde = new("137155"), Menta = new("acffd0"), Coral = new("ff795b");
    private (Key tecla, string nome)[] Botoes() => Editando
        ? new (Key, string)[] { (Key.M,"Mover"),(Key.F,"Esteira"),(Key.T,"Tubo"),(Key.R,Alturas[_nivel]),(Key.Z,"Desfazer"),
            (Falta>=0?Key.A:Key.E,Falta>=0?"Completar":"Iniciar"),(Key.H,$"Histórico  {_arquivo.Total}"),(Key.X,"Limpar"),(Key.Y,"Refazer") }
        : new (Key, string)[] { (Key.B,"Editar"),(Key.C,_primeira?"Ver de cima":"Passear"),(Key.F,"Chamar Pingo"),
            (Key.E,_ciclo!.Fim?"Repetir":_ciclo.Pausa?"Continuar":"Pausar") };

    private Rect2 Botao(int i)
    {
        var t = GetViewportRect().Size;
        if (!Editando) return new Rect2(t.X / 2 - 345 + 174 * i, t.Y - 86, 167, 49);
        if (i >= 6) return new Rect2(t.X / 2 - 201 + (i - 6) * 136, 26, 132, 42);
        return new Rect2(t.X / 2 - 452 + i * 148, t.Y - 88, i == 5 ? 166 : 142, 50);
    }

    private int BotaoEm(Vector2 p)
    {
        if (_oculto || Input.MouseMode == Input.MouseModeEnum.Captured) return -1;
        for (int i = 0; i < (Editando ? 9 : 4); i++) if (Botao(i).HasPoint(p)) return i;
        return -1;
    }

    private void Marcar(int casa, Color cor)
    {
        if (casa < 0) return;
        Vector2 p = Tela(casa);
        Vector2 tam = new(Tela(1).X - Tela(0).X, Tela(11).Y - Tela(0).Y);
        var r = new Rect2(p - tam * .48f, tam * .96f);
        DrawRect(r, new Color(cor, .23f));
        DrawRect(r, cor, false, 3, true);
    }

    private void Previa()
    {
        if (_origem < 0)
        {
            if (_sob >= 0) Marcar(_planta.Casas[_sob], Sol);
            else if (_casa >= 0) Marcar(_casa, Papel);
            return;
        }
        Marcar(_planta.Casas[_origem], Sol);
        int i = IndiceLigacao(_sob);
        if (Movendo)
        {
            if (_casa < 0) return;
            var p = _planta.Mover(_origem, _casa);
            bool ok = p.Tracar(out var novas);
            Marcar(_casa, ok ? Menta : Coral);
            if (ok)
            {
                if (_origem == 4) Marcar(p.Pet, Sol);
                foreach (var rota in novas) Trilha(rota);
            }
            return;
        }
        if (_via >= 0) Marcar(_via, Sol);
        if (i < 0)
        {
            if (_casa >= 0 && _sob < 0)
                DrawDashedLine(Tela(_planta.Casas[_origem]), Tela(_casa), Papel, 3, 7);
            return;
        }
        bool valida = _planta.Ligar(i, new(Tipo, _via)).Tracar(out var rotas);
        Marcar(_planta.Casas[_sob], valida ? Menta : Coral);
        if (valida) Trilha(rotas[i]);
    }

    private void Trilha(int[] rota)
    {
        for (int j = 1; j < rota.Length; j++)
        {
            var a = Tela(rota[j - 1], .42f);
            var b = Tela(rota[j], .42f);
            DrawLine(a, b, Verde, 8, true);
            DrawDashedLine(a, b, Menta, 4, 7);
        }
    }

    private string Dica()
    {
        if (_duracao > 0) return _aviso;
        if (!Editando)
        {
            if (_primeira) return "WASD para andar   •   Clique para olhar   •   Esc solta o mouse   •   C volta à grade";
            if (_ciclo!.Fim) return "Pingo comeu as três porções!   •   R para repetir   •   B para editar";
            return "2 maçãs por porção   •   C para passear em primeira pessoa   •   Tab oculta o painel";
        }
        if (_origem >= 0 && Movendo && _casa >= 0 && !_planta.Mover(_origem, _casa).Tracar(out _)) return "Casa bloqueada. Reserve espaço para o Pingo e para as conexões.";
        if (_origem >= 0 && Movendo) return "Solte ou clique na casa desejada. As conexões acompanham a máquina.";
        if (_origem >= 0) return _via >= 0 ? "Desvio marcado. Clique no destino para confirmar ou em Esc para cancelar." :
            "Clique no destino destacado. Para fazer um desvio, marque uma casa antes.";
        if (_modo == 0) return "Arraste uma máquina na grade ou clique nela e depois na casa desejada.";
        if (Falta >= 0) return $"Clique em {Nome(Falta)} e depois em {Nome(Falta + 1)} para ligar as máquinas.";
        return "Tudo conectado! Inicie a produção ou arraste uma máquina para mudar o percurso.";
    }

    public override void _Draw()
    {
        if (!Visible || _oculto || _fazenda == null) return;
        var t = GetViewportRect().Size;
        float meio = t.X / 2;
        if (Editando) Previa();
        if (!_primeira)
        {
            for (int i = 0; i < 5; i++)
            {
                var r = Rotulo(i);
                var pos = r.Position;
                bool aceso = Editando && (i == _origem || _origem < 0 && (i == _sob || i == Falta && _modo != 0));
                bool opcao = Editando && !Movendo && (_origem < 0 ? Falta >= 0 && i == Falta + 1 : IndiceLigacao(i) >= 0);
                var fundo = aceso ? Sol : opcao ? Menta : Fundo;
                var tinta = aceso || opcao ? Tinta : Papel;
                Bloco(pos.X, pos.Y + 3, r.Size.X, 29, Sombra, 13);
                Bloco(pos.X, pos.Y, r.Size.X, 29, fundo, 13);
                DrawCircle(pos + new Vector2(15, 14.5f), 10, tinta, true, -1, true);
                Texto($"{i + 1}", pos.X + 5, pos.Y + 19, 13, fundo, 20);
                string nome = Compacto(i) ? i switch { 2 => "Depósito", 3 => "Process.", 4 => "Tigela", _ => Nome(i) } : Nome(i);
                Texto(nome, pos.X + 27, pos.Y + 20, Compacto(i) ? 12 : 14, tinta, r.Size.X - 31);
                if (_ciclo == null) continue;
                string info = i switch
                {
                    0 => $"{_ciclo.Colhidas}/6 colhidas",
                    1 => _ciclo.Coleta > 0 ? "Coletando" : "Livre",
                    2 => $"{_ciclo.Estoque}/3 em estoque",
                    3 => _ciclo.Ingredientes == 2 ? $"Preparo {100 * _ciclo.Preparo:0}%" : $"{_ciclo.Ingredientes}/2 maçãs",
                    _ => _ciclo.Pet.TigelaCheia ? "Servido" : $"{_ciclo.Pet.Comeu}/3 porções"
                };
                float largura = Compacto(i) ? 86 : 110;
                float x = pos.X + (r.Size.X - largura) / 2;
                float y = pos.Y + 32;
                if (y + 24 > t.Y - 142) y = pos.Y - 26;
                Bloco(x, y, largura, 24, Papel, 12);
                Texto(info, x, y + 17, Compacto(i) ? 11 : 13, Tinta, largura);
            }
        }
        Bloco(23, 24, 273, 72, Sombra, 22);
        Bloco(23, 20, 273, 72, Papel, 22);
        Bloco(36, 33, 47, 46, Tinta, 14);
        Texto("V6", 36, 63, 20, Sol, 47);
        Texto("Pomar do Pingo", 96, 51, 22, Tinta);
        Texto(Editando ? "Montagem na grade" : _ciclo!.Fim ? "Rodada concluída" : _ciclo.Pausa ? "Produção pausada" : "Em produção", 97, 75, 15, Verde);
        float x0 = t.X - 252;
        Bloco(x0, 20, 228, 72, Fundo, 22);
        int total = Editando ? 4 : 3, feitas = Editando ? _planta.Total : _ciclo!.Pet.Comeu;
        Texto(Editando ? $"{feitas} de 4 conexões" : $"{feitas} de 3 porções", x0, 51, 19, Papel, 228);
        for (int i = 0; i < total; i++)
            Bloco(x0 + 22 + i * 186f / total, 64, 186f / total - 4, 9, i < feitas ? Sol : new Color("587766"), 5);
        if (Editando && _origem < 0 && Falta >= 0 && _modo != 0)
        {
            var a = Tela(_planta.Casas[Falta], .63f);
            var b = Tela(_planta.Casas[Falta + 1], .63f);
            var d = (b - a).Normalized();
            if (a.DistanceTo(b) > 128)
            {
                a += d * 49; b -= d * 49;
                DrawDashedLine(a, b, Tinta, 6, 8);
                DrawDashedLine(a, b, Sol, 3, 8);
                DrawLine(b, b - d.Rotated(.62f) * 13, Sol, 4, true);
                DrawLine(b, b - d.Rotated(-.62f) * 13, Sol, 4, true);
            }
        }

        float w = Editando ? 926 : 710;
        Bloco(meio - w / 2, t.Y - 98, w, 70, Fundo, 22);
        Bloco(meio - 339, t.Y - 142, 678, 38, Papel, 18);
        Texto(Dica(), meio - 337, t.Y - 117, 16, Tinta, 674);
        var botoes = Botoes();
        for (int i = 0; i < botoes.Length; i++)
        {
            var r = Botao(i);
            var p = r.Position;
            bool selecionado = Editando ? i == _modo : i == 3;
            bool executar = Editando && i == 5;
            bool foco = selecionado || executar;
            if (i >= 6 || foco || r.HasPoint(_mouse) || Editando && i == 3)
                Bloco(p.X, p.Y, r.Size.X, r.Size.Y, selecionado ? Sol : executar ? Menta : r.HasPoint(_mouse) ? Verde : i >= 6 ? Fundo : new Color("416257"), 14);
            var (key, nome) = botoes[i];
            if (i >= 6)
                Texto($"{key}  {nome}", p.X, p.Y + 27, 15, Papel, r.Size.X);
            else
                Atalho(p.X + 10, p.Y + 10, key.ToString(), nome, foco);
        }
        if (Editando)
        {
            Bloco(meio - 334, t.Y - 25, 668, 23, Fundo, 11);
            Texto("Arraste para mover    •    Clique direito remove a ligação    •    Esc cancela    •    1–7 versões", meio - 334, t.Y - 9, 14, Papel, 668);
        }
    }
}
