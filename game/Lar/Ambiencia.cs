using System;
using System.Collections.Generic;
using System.Numerics;

namespace Gearberry;

public enum Lugar { Campo, Varanda, Casa, Estufa, Galpao, Alto, Submerso }

// Volume de cada camada do fundo e quanto as paredes seguram, de 0 a 1: do que vem de fora e do que soa na casa.
public readonly record struct Fundo(float Vento, float Insetos, float Chuva, float Telhado, float Vidro, float Casa, float Estufa, float Abafado, float Interno, float Agua = 0)
{
    // Molhado acompanha o céu, de sol a chuva. A porta aberta deixa o quintal entrar na casa.
    public static Fundo De(Lugar lugar, float molhado, float porta)
    {
        float parede = 1 - .55f * porta;
        var f = lugar switch
        {
            Lugar.Casa => new Fundo(1, 1, 1, 1, 0, 1, 0, parede, 0),
            Lugar.Varanda => new(.85f, .85f, .7f, .5f, 0, 0, 0, 0, parede),
            Lugar.Estufa => new(.5f, .5f, .35f, 0, 1, 0, 1, .22f, 1),
            Lugar.Galpao => new(.6f, .6f, .4f, 0, 1, 0, .8f, .13f, 1),
            // Do alto venta mais, os grilos ficam no chão e a casa está sem telhado.
            Lugar.Alto => new(1.2f, .45f, .85f, 0, 0, 0, 0, 0, 0),
            // Debaixo d'água, tudo o que vem de cima chega como por trás de uma parede.
            Lugar.Submerso => new(.35f, .2f, .5f, 0, 0, 0, 0, 1, 1, 1),
            _ => new(1, 1, 1, 0, 0, 0, 0, 0, parede)
        };
        float seco = 1 - molhado;
        return f with { Insetos = f.Insetos * seco * seco, Chuva = f.Chuva * molhado, Telhado = f.Telhado * molhado, Vidro = f.Vidro * molhado };
    }

    static float Rumo(float de, float para, float passo) => Math.Abs(para - de) <= passo ? para : de + MathF.CopySign(passo, para - de);

    public Fundo Rumo(Fundo alvo, float passo) => new(Rumo(Vento, alvo.Vento, passo), Rumo(Insetos, alvo.Insetos, passo), Rumo(Chuva, alvo.Chuva, passo),
        Rumo(Telhado, alvo.Telhado, passo), Rumo(Vidro, alvo.Vidro, passo), Rumo(Casa, alvo.Casa, passo), Rumo(Estufa, alvo.Estufa, passo), Rumo(Abafado, alvo.Abafado, passo), Rumo(Interno, alvo.Interno, passo), Rumo(Agua, alvo.Agua, passo));

    // O filtro de uma parede: aberto em 18 kHz e fechado em 700 Hz, com 8 dB a menos.
    public static float Corte(float parede) => 18000 * MathF.Pow(700f / 18000, parede);
    public static float Perda(float parede) => -8 * parede;
}

// O que o campo faz sozinho: rajadas, pássaros, sapos, trovões e estalos da casa.
public sealed class Ambiencia
{
    public const float LagoX = 13, LagoZ = 11, LagoLargura = 6, LagoFundura = 4.5f;
    static readonly Area abrigo = new(-6.5f, -11.5f, 2.9f, -8.9f);

    readonly Random sorte;
    readonly IReadOnlyList<Vector3> arvores;
    float rajada = 5, passaro = 1.5f, sapo = 4, trovao = 4, estalo = 9;

    public Ambiencia(IReadOnlyList<Vector3> arvores, int semente = 31)
    {
        this.arvores = arvores;
        sorte = new(semente);
    }

    static bool NaEstufa(float x, float z, float centroX, float centroZ) => Math.Abs(x - centroX) < 2.1f && Math.Abs(z - centroZ) < 2.1f;

    // Onde está quem ouve. A casa e a estufa do quintal existem mesmo sem uma fazenda aberta.
    public static Lugar Onde(float x, float z, Fazenda? f, Vector3 estufa)
    {
        float lx = x - PlantaBaixa.X, lz = z - PlantaBaixa.Z;
        if (PlantaBaixa.Dentro(lx, lz)) return lz > -4 ? Lugar.Casa : Lugar.Varanda;
        if (abrigo.Tem(x, z)) return Lugar.Varanda;
        if (NaEstufa(x, z, estufa.X, estufa.Z)) return Lugar.Estufa;
        if (f == null) return Lugar.Campo;
        foreach (var g in f.Industria.Galpoes) if (g.Planta.Tem(x, z)) return Lugar.Galpao;
        for (int i = 0; i < f.Linha.Modulos.Count; i++)
            if (f.Linha.Local(i) is var t && NaEstufa(x, z, t.X, t.Z)) return Lugar.Estufa;
        return Lugar.Campo;
    }

    // Ponto da margem mais perto de quem ouve. Dentro do lago, a água está em volta.
    public static Vector3 Margem(Vector3 p)
    {
        float x = (p.X - LagoX) / LagoLargura, z = (p.Z - LagoZ) / LagoFundura, r = MathF.Sqrt(x * x + z * z);
        return r <= 1 ? p with { Y = -.2f } : new(LagoX + LagoLargura * x / r, -.2f, LagoZ + LagoFundura * z / r);
    }

    float Entre(float a, float b) => a + (b - a) * sorte.NextSingle();
    bool Bateu(ref float espera, float dt, float minimo, float maximo)
    {
        espera -= dt;
        if (espera > 0) return false;
        espera = Entre(minimo, maximo);
        return true;
    }

    Vector3 EmVolta(Vector3 ouvido, float perto, float longe, float altura)
    {
        float a = Entre(0, MathF.Tau), r = Entre(perto, longe);
        return ouvido + new Vector3(r * MathF.Cos(a), altura, r * MathF.Sin(a));
    }

    // Uma árvore a até 45 m, fora do ombro de quem ouve.
    Vector3? Galho(Vector3 ouvido)
    {
        for (int i = 0; i < 12 && arvores.Count > 0; i++)
        {
            var p = arvores[sorte.Next(arvores.Count)];
            float d = Vector2.Distance(new(p.X, p.Z), new(ouvido.X, ouvido.Z));
            if (d is > 6 and < 45) return p;
        }
        return null;
    }

    public void Avancar(float dt, float molhado, Lugar lugar, Vector3 ouvido, List<Evento> eventos)
    {
        if (Bateu(ref rajada, dt, 9, 22)) eventos.Add(new(Mistura.Rajada, EmVolta(ouvido, 8, 16, 1)));
        // Os pássaros se calam na chuva e os sapos gostam dela.
        if (Bateu(ref passaro, dt, 3.5f, 11) && molhado < .3f && Galho(ouvido) is { } galho)
            eventos.Add(new(sorte.Next(6) == 0 ? Mistura.Corruira : Mistura.Passaro, galho));
        if (Bateu(ref sapo, dt * (1 + 2 * molhado), 6, 17))
        {
            float a = Entre(0, MathF.Tau);
            eventos.Add(new(Mistura.Sapo, new(LagoX + LagoLargura * MathF.Cos(a), 0, LagoZ + LagoFundura * MathF.Sin(a))));
        }
        if (molhado < .6f) trovao = Math.Min(trovao, 4);
        else if (Bateu(ref trovao, dt, 11, 27)) eventos.Add(new(sorte.Next(5) < 3 ? Mistura.TrovaoLonge : Mistura.TrovaoPerto, EmVolta(ouvido, 40, 60, 20)));
        if (lugar == Lugar.Casa && Bateu(ref estalo, dt, 14, 38)) eventos.Add(new(Mistura.Estalo, EmVolta(ouvido, 2, 4.5f, .8f)));
    }
}

// Pés de quem anda. O ritmo vem da distância, e por isso é igual em qualquer taxa de quadros.
public sealed class Pegadas
{
    // Metros entre dois passos andando e correndo, e o caminho até o primeiro.
    public const float Andando = 1.25f, Correndo = 1.75f, Primeiro = .35f;
    const float Corrida = 4.6f, Parou = .15f;
    float andado = Andando - Primeiro, parado;

    // Verdadeiro quando um pé toca o chão.
    public bool Andar(float metros, float dt)
    {
        if (metros < 1e-4f)
        {
            parado += dt;
            if (parado >= Parou) andado = Andando - Primeiro;
            return false;
        }
        parado = 0;
        andado += metros;
        float passo = metros / dt > Corrida ? Correndo : Andando;
        if (andado < passo) return false;
        andado = Math.Min(andado - passo, passo);
        return true;
    }
}
