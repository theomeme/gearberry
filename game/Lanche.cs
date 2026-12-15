using System;

// A lógica não precisa da cena, da câmera ou do áudio para funcionar.
public sealed class Lanche
{
    public const int Meta = 3;
    public const float Entrada = -2.48f;
    public const float Saida = 1.30f;

    public Lanche(bool desdeDeposito = false)
    {
        FrutaX = desdeDeposito ? Entrada : .02f;
    }

    public bool Ligado { get; private set; }
    public float FrutaX { get; private set; }
    public float Deslocamento { get; private set; }
    public float Queda { get; private set; }
    public bool TigelaCheia { get; private set; }
    public int Comeu { get; private set; }
    public float Mastigando { get; private set; }
    public float Aproximacao { get; private set; }
    public bool Chamado { get; private set; }
    public bool Terminou => Comeu == Meta;
    public bool Movendo => Ligado && FrutaX < Saida && !UltimaEmCurso;
    public bool UltimaEmCurso => Comeu == Meta - 1 && (TigelaCheia || Queda > 0);
    public bool Bloqueado => FrutaX >= Saida && TigelaCheia;

    // O pet pode se distrair. Chamar antecipa a volta, sem forçá-lo a comer.
    private float _descanso, _esperaNaTigela;
    public void AlternarMotor() => Ligado = !Terminou && !Ligado;
    public void Chamar() => Chamado = !Terminou;

    public void Avancar(float dt, float comprimento = Saida - Entrada)
    {

        if (Movendo)
        {
            float anterior = FrutaX;
            // A posição de referência da V1 acompanha a distância real mesmo em rotas mais longas.
            float passo = dt * 1.12f * (Saida - Entrada) / comprimento;
            FrutaX = Math.Min(Saida, FrutaX + passo);
            Deslocamento += FrutaX - anterior;
        }

        // Depois que a portinhola abre, a gravidade conclui a entrega.
        if (Queda > 0)
        {
            Queda += dt / 0.55f;
            if (Queda >= 1)
            {
                Receber();
                Queda = 0;
            }
        }
        else if (Ligado && FrutaX >= Saida && !TigelaCheia)
        {
            Queda = 0.001f;
            FrutaX = Entrada;
        }

        AvancarPet(dt);
    }

    public void Receber()
    {
        TigelaCheia = true;
        _esperaNaTigela = .42f;
    }

    public void AvancarPet(float dt)
    {
        Mastigando = Math.Max(0, Mastigando - dt);
        _descanso = Math.Max(0, _descanso - dt);
        _esperaNaTigela -= dt;
        bool vem = Chamado || (TigelaCheia && _descanso <= 0);
        if (Mastigando == 0)
            Aproximacao = Math.Clamp(Aproximacao + dt * (vem ? 0.91f : -0.68f), 0, 1);

        if (Aproximacao == 1 && TigelaCheia && _esperaNaTigela <= 0 && Mastigando == 0)
        {
            TigelaCheia = false;
            Comeu++;
            Chamado = false;
            Mastigando = 1.25f;
            _descanso = 4.8f;
            if (Terminou) Ligado = false;
        }
    }
}
