using Godot;
using System.Collections.Generic;

// Encaixes da V4. A câmera projeta os pontos da grade na direção em que o jogador olha.
public partial class PainelAltura : PainelObra
{
    private readonly List<(Encaixe ponto, Vector2 tela)> _alvos = new();
    private MeshInstance3D? _previa;
    private Encaixe? _mostrado;
    private bool _girando;
    public static readonly Rect2 MoverMaquinas = new(24, 108, 208, 40);
    private static readonly string[] Alturas = { "1,40 m", "2,40 m", "3,40 m" };

    public override void Abrir(Camera3D camera, Montagem montagem, Historico arquivo)
    {
        base.Abrir(camera, montagem, arquivo);
        Projetar();
    }

    public void Fechar()
    {
        RetirarPrevia();
        _girando = false;
        Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    private void RetirarPrevia()
    {
        if (_previa != null)
        {
            _previa.Visible = false;
            _previa.QueueFree();
            _previa = null;
        }
        _mostrado = null;
    }

    private void Projetar()
    {
        _alvos.Clear();
        if (Rascunho.Conectada) return;
        var ponta = Rascunho.Ponta;
        var area = GetViewportRect().Size;
        Acrescentar(1, 0);
        Acrescentar(0, -1);
        Acrescentar(0, 1);
        Acrescentar(-1, 0);
        if (Rascunho.Maquinas.HasValue)
        {
            int Distancia(Encaixe p) => Mathf.Abs(p.X - Rascunho.Fim.X) + Mathf.Abs(p.Z - Rascunho.Fim.Z);
            _alvos.Sort((a, b) => Distancia(a.ponto).CompareTo(Distancia(b.ponto)));
        }

        void Acrescentar(int dx, int dz)
        {
            var p = new Encaixe(ponta.X + dx, ponta.Z + dz, Nivel);
            if (!Rascunho.Aceita(p) || _camera.IsPositionBehind(CaminhoTubo.Posicao(p))) return;
            Vector2 pos = Tela(p);
            if (pos.X < 20 || pos.Y < 20 || pos.X > area.X - 20 || pos.Y > area.Y - 152) return;
            // Ao olhar na direção do tubo, duas opções podem se projetar no mesmo lugar.
            foreach (var alvo in _alvos)
                if (pos.DistanceTo(alvo.tela) < 49) pos.Y = alvo.tela.Y + (dz < 0 ? -54 : 54);
            _alvos.Add((p, pos));
        }
    }

    protected override Encaixe? Selecionar(Vector2 mouse)
    {
        Encaixe? ponto = null;
        float melhor = 31;
        foreach (var alvo in _alvos)
        {
            float d = mouse.DistanceTo(alvo.tela);
            if (d < melhor) { ponto = alvo.ponto; melhor = d; }
        }
        return ponto;
    }

    private Rect2 BotaoNivel(int nivel) => new(GetViewportRect().Size.X - 152, 75 + (2 - nivel) * 45, 128, 40);

    public override Acao Entrada(InputEvent e)
    {
        if (e is InputEventMouseButton { ButtonIndex: MouseButton.Right } direito)
        {
            _girando = direito.Pressed;
            Input.MouseMode = _girando ? Input.MouseModeEnum.Captured : Input.MouseModeEnum.Visible;
            return Acao.Nenhuma;
        }
        if (e is InputEventMouseMotion movimento && _girando)
        {
            var r = _camera.Rotation;
            _camera.Rotation = new(Mathf.Clamp(r.X - movimento.Relative.Y * .0024f, -1.48f, 1.28f),
                r.Y - movimento.Relative.X * .0024f, 0);
        }
        int nivel = Nivel;
        if (e is InputEventKey { Pressed: true, Echo: false } tecla)
        {
            if (tecla.Keycode == Key.Q) nivel--;
            if (tecla.Keycode == Key.R) nivel++;
        }
        if (e is InputEventMouseButton { Pressed: true } clique)
        {
            if (clique.ButtonIndex == MouseButton.WheelUp) nivel++;
            if (clique.ButtonIndex == MouseButton.WheelDown) nivel--;
            if (clique.ButtonIndex == MouseButton.Left)
                for (int i = 0; i <= Encaixe.NivelMaximo; i++)
                    if (BotaoNivel(i).HasPoint(clique.Position))
                    {
                        if (i == Nivel) return Acao.Nenhuma;
                        nivel = i;
                    }
        }
        if (nivel != Nivel)
        {
            if (Rascunho.Conectada) return Aviso("Use Z para editar a altura do último trecho.");
            Nivel = Mathf.Clamp(nivel, 0, Encaixe.NivelMaximo);
            _duracao = 0;
            Projetar();
            return Acao.Nenhuma;
        }
        if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
            Projetar();
        var acao = base.Entrada(e);
        if (acao == Acao.Alterou)
        {
            RetirarPrevia();
            Projetar();
        }
        return acao;
    }

    public override void _Process(double delta)
    {
        base._Process(delta);
        if (!Visible) return;
        Projetar();
        var escolhido = Selecionar(GetViewport().GetMousePosition());
        if (!escolhido.HasValue && _alvos.Count > 0) escolhido = _alvos[0].ponto;
        if (escolhido == _mostrado) return;
        RetirarPrevia();
        if (escolhido is not Encaixe p) return;
        var candidato = Rascunho.Copiar();
        if (!candidato.Adicionar(p)) return;
        // O cotovelo substitui os últimos 39 cm do trecho anterior.
        float inicio = new CaminhoTubo(Rascunho).Comprimento - .39f;
        _previa = Tubo.CriarVidro(new CaminhoTubo(candidato), inicio, true);
        _camera.GetParent().AddChild(_previa);
        _mostrado = p;
    }

    public override void _Draw()
    {
        if (_camera == null) return;
        var tela = GetViewportRect().Size;
        bool pronta = Rascunho.Conectada;
        var ponta = Rascunho.Ponta;
        Vector2 centro = Tela(ponta);
        bool visivel = !_camera.IsPositionBehind(CaminhoTubo.Posicao(ponta));
        if (!pronta && visivel && GetViewportRect().HasPoint(centro))
        {
            var proxima = Tela(ponta with { Nivel = Nivel });
            if (Nivel != ponta.Nivel) DrawDashedLine(centro, proxima, Papel, 3, 7);
            foreach (var alvo in _alvos)
                DrawDashedLine(proxima, alvo.tela, new Color("fffcebc9"), 2, 6);
            DrawCircle(centro, 12, Tinta, true, -1, true);
            DrawCircle(centro, 8, Sol, true, -1, true);
        }
        var chao = CaminhoTubo.Chao(Rascunho.Fim);
        if (!pronta && !_camera.IsPositionBehind(chao))
        {
            var tigela = _camera.UnprojectPosition(chao + Vector3.Up * .4f);
            var boca = _camera.UnprojectPosition(chao + Vector3.Up * CaminhoTubo.BocaY);
            if (Rascunho.Aceita(Rascunho.Fim))
                DrawDashedLine(Tela(Rascunho.Fim with { Nivel = Nivel }), tigela, Sol, 3, 7);
            else if (boca.Y < tela.Y - 150)
            {
                Bloco(boca.X - 39, boca.Y - 59, 78, 31, Fundo, 15);
                Texto("Tigela", boca.X - 39, boca.Y - 38, 15, Papel, 78);
            }
        }
        foreach (var alvo in _alvos)
        {
            var p = alvo.tela;
            bool foco = _mostrado == alvo.ponto;
            DrawCircle(p + Vector2.Down * 3, 21, Sombra, true, -1, true);
            DrawCircle(p, foco ? 23 : 20, foco ? Sol : Menta, true, -1, true);
            DrawCircle(p, 16, Verde, true, -1, true);
            DrawLine(p - Vector2.Right * 8, p + Vector2.Right * 8, Papel, 3, true);
            DrawLine(p - Vector2.Down * 8, p + Vector2.Down * 8, Papel, 3, true);
        }
        Bloco(24, 28, 285, 75, Sombra, 22);
        Bloco(24, 24, 285, 75, Papel, 22);
        Bloco(38, 40, 44, 42, Tinta, 13);
        Texto(Rascunho.Maquinas.HasValue ? "V5" : "V4", 38, 67, 18, Sol, 44);
        Texto(Rascunho.Maquinas.HasValue ? "3 de 3 · Tubos" : "Montar tubos", 96, 56, 21, Tinta);
        Texto(pronta ? "Conectado à tigela" : Rascunho.Trechos == 1 ? "1 trecho de vidro" : $"{Rascunho.Trechos} trechos de vidro", 97, 79, 15, Verde);

        Bloco(tela.X - 160, 24, 144, 192, Fundo, 21);
        Texto("Altura", tela.X - 160, 56, 18, Papel, 144);
        for (int i = 0; i <= Encaixe.NivelMaximo; i++)
        {
            var r = BotaoNivel(i);
            bool ativo = i == Nivel;
            Bloco(r.Position.X, r.Position.Y, r.Size.X, r.Size.Y, ativo ? Sol : new Color("426459"), 13);
            Texto(Alturas[i], r.Position.X, r.Position.Y + 27, 18, ativo ? Tinta : Papel, 128);
        }
        Bloco(tela.X - 160, 222, 144, 31, Papel, 15);
        Texto("Q  −     •     R  +", tela.X - 160, 243, 15, Tinta, 144);
        string dica = _duracao > 0 ? _aviso : pronta ? "Conectado! Pressione E para salvar e testar." :
            _alvos.Count == 0 ? "Olhe para a ponta do tubo ou desfaça com Z." :
            "Escolha a altura e clique no + para encaixar o tubo.";
        if (Rascunho.Maquinas.HasValue)
        {
            Bloco(MoverMaquinas.Position.X, MoverMaquinas.Position.Y, MoverMaquinas.Size.X, MoverMaquinas.Size.Y, Fundo, 16);
            Texto("M   Mover máquinas", 24, 134, 16, Papel, 208);
        }
        Barra(dica, $"WASD andar   •   Arraste com o direito para olhar   •   H histórico ({Arquivo.Total})   •   1–7 versões");
    }
}
