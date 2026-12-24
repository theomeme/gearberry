using Godot;
using static Godot.Mathf;

namespace Gearberry;

// O pátio da feira, depois da porteira. As obras e as esteiras continuam do lado de dentro da cerca.
static class Praca
{
    public const float Piso=.95f, Oeste=-7.6f, Leste=2.9f, Sul=26.2f;
    // Vão da cancela por onde os fregueses chegam da estrada.
    public const float VaoOeste=-.95f, VaoLeste=1.85f;

    // O terreno passa do natural ao plano em poucos metros. Antes da cerca, ele não muda.
    public static float Altura(float x,float z,float natural)
    {
        if (z<=Campo.Sul || z>=28.8f || x is <= -10.6f or >= 5.4f) return natural;
        float plano=SmoothStep(Campo.Sul,19.7f,z)*(1-SmoothStep(25.8f,28.8f,z))*SmoothStep(-10.6f,-7.2f,x)*(1-SmoothStep(2.6f,5.4f,x));
        return Lerp(natural,Piso,plano);
    }

    // Terra batida, na mesma escala de Campo.Trilha.
    public static float Terra(float x,float z) => .3f+new Vector2(x-Clamp(x,-6.4f,1.9f),z-Clamp(z,19.5f,24.9f)).Length();

    // Sem árvores no pátio, em volta da carroça e na estrada até a curva.
    public static bool Clareira(float x,float z) => z>Campo.Sul && (x is > -9.4f and < 4.8f && z<28 || Abs(x-.4f)<5.4f && z<41);

    // O jogador vai até a cancela. A barraca entra nos blocos do passeio.
    public static bool Livre(Vector2 p) => p.Y<18.9f ? Abs(p.X)<2.1f : p.X is > Oeste+.4f and < Leste-.4f && p.Y<Sul-.4f;
}
