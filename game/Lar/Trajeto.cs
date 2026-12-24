using Godot;
using static Godot.Mathf;
namespace Gearberry;

// Pose de um Mochi no referencial da sala.
public readonly record struct Pose(Vector3 Lugar, float Giro, float Inclinacao = 0, float Andar = 0, float Repouso = 0);

// Ponto do caminho. O salto é a altura do pulo dado para chegar nele.
readonly record struct Passada(float X, float Y, float Z, float Salto = 0)
{
    public Vector3 Lugar => new(X, Y, Z);
}

// Ida e volta de um Mochi até a tigela. O relógio do bebedouro decide a posição, e por isso a cena
// continua do mesmo ponto depois de pausar, acelerar ou abrir a partida.
sealed class Trajeto
{
    const float Velocidade = 1.4f, Arranque = .45f, Curva = .22f;
    // Segundos com o focinho na tigela, antes e depois do gole.
    float antes = 1.5f, focinho = 1.5f;
    public float Depois { get; init; } = 1.2f;
    // No lanche, todos saem juntos e esperam na mesa. O instante 0 é o começo da refeição.
    public float Partida { init => (antes, focinho) = (value - duracao, 0); }
    readonly Passada[] pontos;
    readonly float[] marcas;
    readonly float duracao, giroFinal;
    float Comprimento => marcas[^1];
    public float Saida => duracao + antes;

    public Trajeto(Vector3 tigela, params Passada[] pontos)
    {
        this.pontos = pontos;
        marcas = new float[pontos.Length];
        for (int i = 1; i < pontos.Length; i++)
            marcas[i] = marcas[i - 1] + pontos[i - 1].Lugar.DistanceTo(pontos[i].Lugar);
        duracao = Comprimento / Velocidade + Arranque;
        var frente = tigela - pontos[^1].Lugar;
        giroFinal = Atan2(frente.X, frente.Z);
    }

    Vector3 Em(float d)
    {
        int i = 1;
        while (i < marcas.Length - 1 && d > marcas[i]) i++;
        float u = Clamp((d - marcas[i - 1]) / (marcas[i] - marcas[i - 1]), 0, 1);
        return pontos[i - 1].Lugar.Lerp(pontos[i].Lugar, u) + Vector3.Up * (4 * pontos[i].Salto * u * (1 - u));
    }

    static float Suave(float u) => SmoothStep(0, 1, Clamp(u, 0, 1));

    // O instante 0 é o gole. O limite segura quem precisa ficar perto de casa.
    public Pose Em(float t, Pose casa, float tempo, float limite = float.PositiveInfinity)
    {
        float u = Clamp(t < 0 ? (t + Saida) / duracao : 1 - (t - Depois) / duracao, 0, 1);
        // Acelera e freia em trechos curtos. No meio a velocidade é constante.
        float r = Arranque / duracao;
        float v = u < r ? u * u / (2 * r) : u > 1 - r ? 1 - r - (1 - u) * (1 - u) / (2 * r) : u - r / 2;
        float d = Min(Comprimento * v / (1 - r), limite);
        if (d <= 0) return casa;

        // O lugar de descanso do Amarelo muda com a brincadeira. O desvio some nos primeiros metros.
        Vector3 Lugar(float s) => Em(s) + (casa.Lugar - pontos[0].Lugar) * (1 - Suave(s / 1.3f));
        float janela = Min(Curva, Min(d, Comprimento - d));
        var lugar = (Lugar(d - janela) + 2 * Lugar(d) + Lugar(d + janela)) / 4;
        var rumo = Lugar(Min(d + .2f, Comprimento)) - Lugar(Max(d - .2f, 0));
        float giro = Atan2(rumo.X, rumo.Z) + (t > 0 ? Pi : 0);
        float solto = Suave(d / .5f), chegando = Suave((Comprimento - d) / .5f);
        giro = LerpAngle(giroFinal, LerpAngle(DegToRad(casa.Giro), giro, solto), chegando);
        float andar = Clamp(Min(u, 1 - u) / r, 0, 1);
        float beber = d < Comprimento - .02f ? 0 : Suave(Min(t + focinho, Depois - t) / .35f);
        return new(lugar, RadToDeg(giro), casa.Inclinacao * (1 - solto) + beber * (21 + 4 * Sin(tempo * 11)),
            Max(andar, casa.Andar * (1 - solto)), casa.Repouso * (1 - Suave(d / .3f)));
    }
}
