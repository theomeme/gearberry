using Godot;
using static Godot.Mathf;

namespace Gearberry;

// Medidas da esteira elevada. O piso de vidro passa sobre a carga e a escada sobe pelos lados da correia.
public static class PonteMina
{
    public const float Piso = 2.2f, Escada = 1.7f, Degrau = .5f, Vao = .62f, Passagem = .38f;

    public static float Altura(float s,float extensao) => Piso*Clamp(Min(s,extensao-s)/Escada,0,1);

    // Distância ao longo da ponte e afastamento do eixo.
    public static (float s,float lado) Posicao(Elevada e,Vector2 p)
    {
        var de=new Vector2(e.De.X,e.De.Z);
        var eixo=(new Vector2(e.Para.X,e.Para.Z)-de).Normalized();
        return (eixo.Dot(p-de),Abs(eixo.Cross(p-de)));
    }
}

public partial class Passeio
{
    // Só se sobe pelas pontas. No alto, os corrimãos seguram o passeio sobre o vidro.
    bool LivrePonte(Vector2 p)
    {
        if (RedeAtiva is not {} f) return true;
        foreach (var e in f.Industria.Elevadas)
        {
            var (s,lado)=PonteMina.Posicao(e,p);
            if (lado>=PonteMina.Vao || PonteMina.Altura(s,e.Extensao())<=PonteMina.Degrau) continue;
            var (de,antes)=PonteMina.Posicao(e,pos);
            bool nela=de>=0 && de<=e.Extensao();
            // Quem estava no lugar quando a ponte foi construída pode sair.
            if (nela && antes>PonteMina.Passagem && antes<PonteMina.Vao && lado>=antes) continue;
            if (!nela || antes>PonteMina.Passagem || lado>PonteMina.Passagem) return false;
        }
        return true;
    }

    float AlturaPonte(Vector2 p)
    {
        if (RedeAtiva is not {} f) return 0;
        foreach (var e in f.Industria.Elevadas)
        {
            var (s,lado)=PonteMina.Posicao(e,p);
            if (lado<=PonteMina.Passagem && s>=0 && s<=e.Extensao()) return PonteMina.Altura(s,e.Extensao());
        }
        return 0;
    }
}
