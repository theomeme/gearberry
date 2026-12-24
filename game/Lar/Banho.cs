using Godot;
using static Godot.Mathf;

namespace Gearberry;

// O jogador dentro do lago. Nado.cs decide a altura dos olhos e o ritmo, e Lagoa.cs mostra a água.
public partial class Passeio
{
    public enum Banho { Fora, Praia, Vau, Nadando, Mergulho }

    readonly Nado nado=new();
    Lagoa? lagoa;
    float balanco;

    float Terra => Campo.Altura(pos.X,pos.Y);
    bool Abaixa => Agachado || Input.IsKeyPressed(Key.C);
    float Folego => Integrado ? (float)Nado.Ritmo(Terra) : 1;
    // Quem boia sobe e desce com a água.
    float Balanco => .014f*(float)nado.Flutua(Terra)*Sin(balanco);
    public int Folegos => lagoa?.Folegos ?? 0;
    // Onde a seta da vista aérea fica: no chão ou em cima da água.
    public float Superficie => Max(Terra,(float)Nado.Nivel);

    public Banho NoLago
    {
        get
        {
            if (!Integrado || Campo.Lago(pos.X,pos.Y)>1.25f) return Banho.Fora;
            double chao=Terra;
            return nado.Submerso(chao) ? Banho.Mergulho : nado.Flutua(chao)>.5 ? Banho.Nadando :
                Nado.Agua(chao)>.08 ? Banho.Vau : Banho.Praia;
        }
    }

    // Um atalho ou uma partida aberta começa com os pés no chão, boiando ou na profundidade gravada.
    void Chegar(double descida=0)
    {
        nado.Restaurar(Terra,descida);
        Boiar(0);
        Olhar();
    }

    void Boiar(double dt)
    {
        if (!Integrado) return;
        balanco=(balanco+(float)dt*1.6f)%Tau;
        nado.Avancar(dt,Terra,Abaixa);
    }

    void Molhar(float dt)
    {
        var onde=NoLago;
        lagoa?.Atualizar(dt,onde>=Banho.Vau ? pos : null,camera.Position,-camera.Basis.Z,onde>=Banho.Nadando,onde==Banho.Mergulho,camera.Current,clima.Molhado);
    }
}
