using Godot;

// Os botões e a grade usam a mesma projeção para desenhar e detectar o clique.
public partial class PainelObra : Painel
{
    public enum Acao { Nenhuma, Alterou, Testar, Sair }
    protected static readonly Color Verde = new("13856b"), Menta = new("c7ffcd");
    protected Camera3D _camera = null!;
    public Montagem Rascunho { get; private set; } = new();
    protected string _aviso = "";
    protected float _duracao;
    protected int Nivel;
    protected Historico Arquivo = null!;
    private int _indice;
    private Montagem? _antesDoHistorico;

    public virtual void Abrir(Camera3D camera, Montagem montagem, Historico arquivo)
    {
        _camera = camera;
        Arquivo = arquivo;
        _indice = arquivo.Total;
        _antesDoHistorico = null;
        Nivel = montagem.Ponta.Nivel;
        Rascunho = montagem.Copiar();
        _duracao = 0;
        Visible = true;
    }

    public override void _Process(double delta)
    {
        if (!Visible) return;
        _duracao -= (float)delta;
        QueueRedraw();
    }

    protected Vector2 Tela(Encaixe ponto) => _camera.UnprojectPosition(CaminhoTubo.Posicao(ponto));

    protected virtual Encaixe? Selecionar(Vector2 mouse)
    {
        for (int z = -1; z <= 2; z++)
            for (int x = 0; x <= 4; x++)
            {
                var p = new Encaixe(x, z);
                if (p.Disponivel && Tela(p).DistanceTo(mouse) < 38) return p;
            }
        return null;
    }

    protected Rect2 Botao(int indice)
    {
        var centro = GetViewportRect().Size;
        return new Rect2(centro.X / 2 - 340 + indice * 164, centro.Y - 103, indice == 3 ? 190 : 156, 52);
    }

    protected Acao Aviso(string mensagem)
    {
        _aviso = mensagem;
        _duracao = 1.8f;
        return Acao.Nenhuma;
    }

    public virtual Acao Entrada(InputEvent evento)
    {
        Key tecla = Key.None;
        if (evento is InputEventKey { Pressed: true, Echo: false } k) tecla = k.Keycode;
        Encaixe? escolhido = null;
        if (evento is InputEventMouseButton { Pressed: true } clique)
        {
            if (clique.ButtonIndex == MouseButton.Right) tecla = Key.Z;
            if (clique.ButtonIndex == MouseButton.Left)
            {
                escolhido = Selecionar(clique.Position);
                for (int i = 0; i < 4; i++)
                    if (Botao(i).HasPoint(clique.Position))
                        tecla = i switch { 0 => Key.Z, 1 => Key.Y, 2 => Key.X, _ => Key.E };
            }
        }
        var ponta = Rascunho.Ponta;
        switch (tecla)
        {
            case Key.H:
                if (Arquivo.Total == 0) return Aviso("Teste uma montagem para salvá-la no histórico.");
                if (_indice == Arquivo.Total) _antesDoHistorico = Rascunho;
                _indice = _indice == 0 ? Arquivo.Total : _indice - 1;
                Rascunho = _indice == Arquivo.Total ? _antesDoHistorico! : Arquivo.Ler(_indice);
                Nivel = Rascunho.Ponta.Nivel;
                Aviso(_indice == Arquivo.Total ? "Rascunho atual" : $"Montagem {_indice + 1} de {Arquivo.Total}   •   H para alternar");
                return Acao.Alterou;
            case Key.V:
            case Key.Escape: return Acao.Sair;
            case Key.E:
            case Key.Enter:
            case Key.KpEnter:
                return Rascunho.Conectada ? Acao.Testar : Aviso("Conecte o tubo à tigela antes de ligar.");
            case Key.Backspace:
            case Key.Z: return Rascunho.Desfazer() ? Alterou() : Aviso("Ainda não há trechos para desfazer.");
            case Key.Y: return Rascunho.Refazer() ? Alterou() : Aviso("Nenhum trecho para refazer.");
            case Key.X: Rascunho.Limpar(); return Alterou();
            case Key.Right: escolhido = new(ponta.X + 1, ponta.Z); break;
            case Key.Left: escolhido = new(ponta.X - 1, ponta.Z); break;
            case Key.Down: escolhido = new(ponta.X, ponta.Z + 1); break;
            case Key.Up: escolhido = new(ponta.X, ponta.Z - 1); break;
        }
        if (escolhido is not Encaixe p) return Acao.Nenhuma;
        p = p with { Nivel = Nivel };
        if (Rascunho.Adicionar(p)) return Alterou();
        if (Rascunho.Conectada) return Aviso("Já está conectado! Use E para testar ou Z para desfazer.");
        if (!Rascunho.Permite(p)) return Aviso("Fora da área de montagem. Escolha um ponto verde.");
        return Aviso(ponta.Vizinho(p) ? "Esse ponto já tem um tubo. Use Z para desfazer." :
            "Encaixe uma peça por vez nos pontos verdes.");
    }

    private Acao Alterou()
    {
        _indice = Arquivo.Total;
        Nivel = Rascunho.Ponta.Nivel;
        _duracao = 0;
        return Acao.Alterou;
    }

    public override void _Draw()
    {
        if (_camera == null) return;
        var tamanho = GetViewportRect().Size;
        float meio = tamanho.X / 2;
        var mouse = GetViewport().GetMousePosition();
        bool pronta = Rascunho.Conectada;
        var hover = Selecionar(mouse);
        var ponta = Tela(Rascunho.Ponta);
        var destino = Tela(Montagem.Destino);

        Bloco(24, 28, 282, 70, Sombra, 21);
        Bloco(24, 24, 282, 70, Papel, 21);
        Bloco(38, 38, 44, 42, Tinta, 13);
        Texto("V3", 38, 65, 18, Sol, 44);
        Texto("Montar tubos", 96, 55, 21, Tinta);
        Texto(Rascunho.Trechos == 1 ? "1 trecho de vidro" : $"{Rascunho.Trechos} trechos de vidro", 97, 77, 15, Verde);
        Bloco(tamanho.X - 209, 24, 185, 44, Fundo, 22);
        DrawCircle(new(tamanho.X - 185, 46), 6, pronta ? Menta : Sol, true, -1, true);
        Texto(pronta ? "Conectado" : "Em montagem", tamanho.X - 167, 52, 16, Papel);

        bool temSaida = false;
        for (int z = -1; z <= 2; z++)
            for (int x = 0; x <= 4; x++)
            {
                var p = new Encaixe(x, z);
                if (!p.Disponivel) continue;
                var lugar = Tela(p);
                if (!pronta)
                {
                    Ligar(new(x + 1, z));
                    Ligar(new(x, z + 1));
                }
                void Ligar(Encaixe vizinho)
                {
                    if (!vizinho.Disponivel) return;
                    Vector2 dir = (Tela(vizinho) - lugar).Normalized();
                    DrawDashedLine(lugar + dir * 24, Tela(vizinho) - dir * 24, new Color("fffdecaa"), 2, 6);
                }
                if (Rascunho.Aceita(p))
                {
                    temSaida = true;
                    bool foco = p == hover;
                    if (foco)
                    {
                        DrawLine(ponta, lugar, new Color("54ffca88"), 31, true);
                        DrawLine(ponta, lugar, Papel, 3, true);
                    }
                    DrawCircle(lugar + Vector2.Down * 3, 22, Sombra, true, -1, true);
                    DrawCircle(lugar, foco ? 25 : 22, foco ? Sol : Menta, true, -1, true);
                    DrawCircle(lugar, 18, Verde, true, -1, true);
                    DrawLine(lugar - Vector2.Right * 8, lugar + Vector2.Right * 8, Papel, 3, true);
                    DrawLine(lugar - Vector2.Down * 8, lugar + Vector2.Down * 8, Papel, 3, true);
                }
                else if (!pronta && p != Montagem.Destino && p != Rascunho.Ponta)
                {
                    DrawCircle(lugar, 8, new Color("15382fb0"), true, -1, true);
                    DrawCircle(lugar, 5, Papel, true, -1, true);
                }
            }

        if (!pronta)
        {
            DrawCircle(ponta, 16, Tinta, true, -1, true);
            DrawCircle(ponta, 11, Sol, true, -1, true);
            DrawArc(destino, 28, 0, Mathf.Tau, 48, Papel, 4, true);
            if (!Rascunho.Aceita(Montagem.Destino))
            {
                DrawCircle(destino, 20, Tinta, true, -1, true);
                DrawCircle(destino, 9, Sol, true, -1, true);
            }
        }
        var origem = Tela(Montagem.Origem);
        Bloco(origem.X - 154, origem.Y - 19, 119, 38, Fundo, 18);
        Texto("Depósito", origem.X - 154, origem.Y + 6, 16, Papel, 119);
        DrawLine(destino + new Vector2(28, 0), destino + new Vector2(84, 40), Tinta, 3, true);
        Bloco(destino.X + 69, destino.Y + 28, 105, 38, pronta ? Verde : Fundo, 18);
        Texto("Tigela", destino.X + 69, destino.Y + 53, 16, Papel, 105);

        string dica = _duracao > 0 ? _aviso : pronta ? "Conectado! Pressione E para salvar e testar." :
            !temSaida ? "Sem saída. Desfaça o último trecho com Z." :
            "Clique nos pontos verdes para ligar o depósito à tigela.";
        Barra(dica, "Setas para montar    •    H histórico    •    Esc sair    •    4 primeira pessoa");
    }

    protected void Barra(string dica, string rodape)
    {
        var tamanho = GetViewportRect().Size;
        float meio = tamanho.X / 2;
        bool pronta = Rascunho.Conectada;
        var mouse = GetViewport().GetMousePosition();
        Bloco(meio - 276, tamanho.Y - 155, 552, 39, Papel, 19);
        Texto(dica, meio - 276, tamanho.Y - 129, 17, Tinta, 552);
        Bloco(meio - 348, tamanho.Y - 111, 698, 68, Fundo, 22);
        for (int i = 0; i < 4; i++)
        {
            var r = Botao(i);
            bool ativo = i switch { 0 or 2 => Rascunho.Trechos > 0, 1 => Rascunho.PodeRefazer, _ => pronta };
            bool destaque = ativo && (i == 3 || r.HasPoint(mouse));
            if (destaque) Bloco(r.Position.X, r.Position.Y, r.Size.X, r.Size.Y, Sol, 16);
            var (k, nome) = i switch { 0 => ("Z", "Desfazer"), 1 => ("Y", "Refazer"), 2 => ("X", "Limpar"), _ => ("E", "Testar tubo") };
            Atalho(r.Position.X + 13, r.Position.Y + 11, k, nome, destaque);
            if (!ativo) Bloco(r.Position.X, r.Position.Y, r.Size.X, r.Size.Y, new Color("18363085"), 16);
        }
        Bloco(meio - 317, tamanho.Y - 38, 634, 26, Papel, 13);
        Texto(rodape, meio - 317, tamanho.Y - 19, 14, Tinta, 634);
    }
}
