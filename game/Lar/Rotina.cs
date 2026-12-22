namespace Gearberry;

// O interruptor suspende o transporte. O Mochi branco termina o que já foi entregue.
public sealed class Rotina
{
    public bool Ligado { get; private set; } = true;
    public int Refeicoes { get; private set; }
    public double Tempo { get; private set; }
    public const double Entrega = 8, Comeu = Entrega + 3, Bebeu = Entrega + 6, Duracao = Entrega + 8;
    public bool Comida => Tempo >= Entrega && Tempo < Comeu;
    public bool Agua => Tempo >= Entrega && Tempo < Bebeu;
    public sealed record Estado(bool Ligado, int Refeicoes, double Tempo);
    public Estado Capturar() => new(Ligado, Refeicoes, Tempo);
    public void Restaurar(Estado estado) => (Ligado, Refeicoes, Tempo) = estado;

    public void Alternar() => Ligado = !Ligado;
    public void Avancar(double dt)
    {
        if (!Ligado && Tempo < Entrega) return;
        Tempo += dt;
        while (Tempo >= Duracao - 1e-9)
        {
            Refeicoes++;
            Tempo = Ligado ? System.Math.Max(0, Tempo - Duracao) : 0;
        }
    }
}
