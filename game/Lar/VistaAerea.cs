using Godot;
using static Godot.Mathf;

namespace Gearberry;

// Câmera única da construção, das obras e das redes. Os comandos mudam a meta e a pose a
// alcança em poucos quadros. As contas ficam aqui para os mapas não consultarem o motor a cada ponto.
public sealed class VistaAerea
{
    const float Perto = 9, Longe = 215;

    readonly record struct Pose(Vector2 Alvo, float Distancia, float Giro, float Inclinacao)
    {
        public Transform3D Lugar()
        {
            var giro = new Basis(Vector3.Up, Giro) * new Basis(Vector3.Right, -Inclinacao);
            return new(giro, new Vector3(Alvo.X, 0, Alvo.Y) + giro.Z * Distancia);
        }
    }

    Pose atual = new(default, 40, 0, 1), meta = new(default, 40, 0, 1);
    Transform3D inversa = Transform3D.Identity;
    Vector2 meio = new(640, 360);
    float foco = 1000;

    public Camera3D Camera { get; } = new() { Name = "GradeSolar", Fov = 34, Near = .4f, Far = 900 };
    public bool Ativa { get; private set; }
    public bool Moveu { get; private set; }
    // O jogador já escolheu outro ponto ou outra distância.
    public bool Solta { get; private set; }
    public Vector2 Alvo => atual.Alvo;
    public float Distancia => atual.Distancia;
    public float Giro => atual.Giro;
    // Para onde a câmera vai olhar no fim do movimento.
    public float Rumo => meta.Giro;
    // Pixels por metro no centro da tela.
    public float Escala => foco / atual.Distancia;

    void Medir()
    {
        var area = Camera.GetViewport().GetVisibleRect().Size;
        meio = area / 2;
        foco = area.Y / (2 * Tan(DegToRad(Camera.Fov) / 2));
    }

    public void Abrir(Vector2 jogador, float giro)
    {
        Camera.MakeCurrent();
        if (Ativa) return;
        Ativa = true;
        Medir();
        atual = new(jogador, Perto, giro, DegToRad(34));
        meta = meta with { Giro = 0 };
        Atualizar(0);
    }

    public void Fechar() => Ativa = false;

    static Vector2 Projetar(Transform3D inversa, Vector3 p, float foco)
    {
        var q = inversa * p;
        return new Vector2(q.X, -q.Y) * (foco / Max(.05f, -q.Z));
    }

    public Vector2 Tela(Vector3 p) => meio + Projetar(inversa, p, foco);

    Vector2 Chao(Pose pose, Vector2 tela, float altura)
    {
        var lugar = pose.Lugar();
        var d = lugar.Basis * new Vector3((tela.X - meio.X) / foco, (meio.Y - tela.Y) / foco, -1);
        float t = (altura - lugar.Origin.Y) / Min(d.Y, -.01f);
        return new(lugar.Origin.X + d.X * t, lugar.Origin.Z + d.Z * t);
    }

    // Em terreno ondulado, a altura do ponto encontrado corrige a próxima tentativa.
    public Vector2 Chao(Vector2 tela, System.Func<Vector2, float>? cota = null)
    {
        var p = Chao(atual, tela, 0);
        if (cota != null)
            for (int i = 0; i < 4; i++) p = Chao(atual, tela, cota(p));
        return p;
    }

    // Procura a pose em que o retângulo do terreno cabe na parte livre da tela.
    public void Enquadrar(Rect2 terreno, Rect2 livre, float inclinacao, float altura = 0)
    {
        Medir();
        float t = DegToRad(inclinacao);
        var alvo = terreno.GetCenter();
        float d = 45;
        for (int i = 0; i < 14; i++)
        {
            var lado = new Pose(alvo, d, meta.Giro, t).Lugar().AffineInverse();
            Vector2 min = Vector2.Inf, max = -Vector2.Inf;
            foreach (var canto in new[] { terreno.Position, terreno.End, new(terreno.Position.X, terreno.End.Y), new(terreno.End.X, terreno.Position.Y) })
            {
                var p = Projetar(lado, new(canto.X, altura, canto.Y), foco);
                min = min.Min(p);
                max = max.Max(p);
            }
            var erro = (min + max) / 2 - (livre.GetCenter() - meio);
            alvo += new Vector2(erro.X, erro.Y / Sin(t)).Rotated(-meta.Giro) * d / foco;
            d = Clamp(d * Max((max.X - min.X) / livre.Size.X, (max.Y - min.Y) / livre.Size.Y), Perto, Longe);
        }
        meta = new(alvo, d, meta.Giro, t);
        Solta = false;
    }

    public void Girar() => meta = meta with { Giro = meta.Giro + Pi / 2 };

    static Vector2 Dentro(Vector2 p) => new(Clamp(p.X, Campo.Oeste, Campo.Leste), Clamp(p.Y, Campo.Norte - 2, Campo.Sul + 2));

    // O terreno acompanha a mão, sem suavização.
    public void Arrastar(Vector2 pixels)
    {
        var passo = new Vector2(pixels.X, pixels.Y / Sin(atual.Inclinacao)).Rotated(-atual.Giro) * atual.Distancia / foco;
        meta = meta with { Alvo = Dentro(meta.Alvo - passo) };
        atual = atual with { Alvo = Dentro(atual.Alvo - passo) };
        Moveu = Solta = true;
    }

    public void Andar(Vector2 direcao, float dt)
    {
        meta = meta with { Alvo = Dentro(meta.Alvo + direcao.Rotated(-meta.Giro) * dt * (6 + meta.Distancia * .75f)) };
        Solta = true;
    }

    // O ponto sob o cursor continua no lugar durante a aproximação.
    public void Aproximar(float fator, Vector2 cursor)
    {
        var antes = Chao(meta, cursor, 0);
        meta = meta with { Distancia = Clamp(meta.Distancia * fator, Perto, Longe) };
        meta = meta with { Alvo = Dentro(meta.Alvo + antes - Chao(meta, cursor, 0)) };
        Solta = true;
    }

    // Movimentos comuns a todas as camadas: botão do meio, dois dedos e pinça no trackpad.
    public bool Gesto(InputEvent evento)
    {
        switch (evento)
        {
            case InputEventMouseMotion m when (m.ButtonMask & MouseButtonMask.Middle) != 0: Arrastar(m.Relative); return true;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp } b: Aproximar(.84f, b.Position); return true;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelDown } b: Aproximar(1.19f, b.Position); return true;
            case InputEventPanGesture g: Arrastar(-g.Delta * 24); return true;
            case InputEventMagnifyGesture g: Aproximar(1 / Max(.2f, g.Factor), g.Position); return true;
            default: return false;
        }
    }

    public void Atualizar(float dt)
    {
        Medir();
        float k = 1 - Exp(-11 * dt);
        var antes = atual;
        atual = new(atual.Alvo.Lerp(meta.Alvo, k), Exp(Lerp(Log(atual.Distancia), Log(meta.Distancia), k)),
            LerpAngle(atual.Giro, meta.Giro, k), Lerp(atual.Inclinacao, meta.Inclinacao, k));
        if (atual.Alvo.DistanceSquaredTo(meta.Alvo) < 1e-6f && Abs(atual.Distancia - meta.Distancia) < .002f && Abs(AngleDifference(atual.Giro, meta.Giro)) < 1e-4f)
            atual = meta;
        Moveu = atual != antes || inversa == Transform3D.Identity;
        Camera.Transform = atual.Lugar();
        inversa = Camera.Transform.AffineInverse();
    }
}
