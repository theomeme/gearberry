using System;
using System.Collections.Generic;
using System.Linq;
using static Gearberry.Sonoplastia.Estudio;
using static Gearberry.Sonoplastia.Jogador;
using static Gearberry.Sonoplastia.Mochis;

namespace Gearberry.Sonoplastia;

// A barraca da porteira e os Mochis da vila. As vozes ficam um pouco abaixo das vozes da casa.
public static class Feira
{
    public static IEnumerable<Peca> Pecas()
    {
        yield return new("sineta", Classe.Toque, a => new(Sineta(a)));
        for (int i = 1; i <= 3; i++) yield return new("cesta" + i, Classe.Toque, a => new(Cesta(a)));
        yield return new("roletes", Classe.Passagem, a => new(Roletes(a)));
        yield return new("venda", Classe.Sinal, a => new(Venda(a)));
        yield return new("fregues_oi1", Classe.Voz, a => new(Falar(.55,
            (0, .8, Silaba(a, .15, [330, 350, 325], [M, O, U], .85)),
            (.17, 1, Silaba(a, .27, [345, 420, 505], [O, A, I])))));
        yield return new("fregues_oi2", Classe.Voz, a => new(Falar(.55,
            (0, 1, Silaba(a, .36, [300, 290, 365, 450], [U, O, A, E])))));
        yield return new("fregues_feliz1", Classe.Voz, a => new(Falar(1.05,
            (0, .85, Silaba(a, .18, [355, 460, 420], [M, A, E])),
            (.22, 1, Silaba(a, .17, [380, 505, 455], [U, A, I])),
            (.46, .9, Silaba(a, .36, [420, 540, 480, 365], [M, E, A, U])))));
        yield return new("fregues_feliz2", Classe.Voz, a => new(Falar(.95,
            (0, 1, Silaba(a, .24, [320, 445, 400], [O, A, E])),
            (.3, .9, Silaba(a, .38, [365, 500, 455, 340], [M, I, A, O])))));
        // Decepção pequena, que desce. Ninguém na feira fica bravo.
        yield return new("fregues_triste", Classe.Voz, a => new(Falar(.9,
            (0, 1, Silaba(a, .3, [430, 400, 350], [M, O, U], .7, .4, .024)),
            (.34, .8, Silaba(a, .4, [370, 335, 285, 250], [O, U, U, M], .6, .45, .03)))));
    }

    // Sineta de latão pendurada no balcão. Uma batida só, em mi, que balança um pouco.
    static double[] Sineta(Acaso a)
    {
        double f = Nota(16);
        double[] Batida(double k) => Juntar(
            Modos(1.25, (f, .7, 1.1), (f + 2.8, .24, 1), (f * 1.58, .2, .5), (f * 2.24, .26, .5), (f * 2.92, .16, .36), (f * 3.77, .05, .18)),
            Vezes(Atrito(a, 2600, 1, .0005, .006), .7 * k));
        var y = Vazio(1.5);
        Somar(y, Batida(1), 0);
        Somar(y, Batida(.5), .19, .3);
        return Vezes(Sala(y, 6, .12, .4, 3400), t => Suave((1.6 - t) / .7));
    }

    // Alguma coisa macia cai na palha, que range em volta.
    static double[] Cesta(Acaso a)
    {
        var y = Vazio(.42);
        double g = a.Entre(.92, 1.08);
        Camada(y, Baque(128 * g, .075, .002), 0, .6);
        Camada(y, Atrito(a, 620 * g, .8, .002, .055), 0, .5);
        Camada(y, Modos(.12, (410 * g, .5, .05), (690 * g, .3, .035), (1150 * g, .15, .022)), .001, .35);
        // As fibras apertam e soltam depois do peso.
        Camada(y, Graos(a, .3, 13 + (int)(6 * a.Real()), .02, .06, 1300, 3300, .003, .009), .008, .4);
        return Macio(Baixa(y, 4400), 1.1);
    }

    // Um caixote pequeno corre pela mesa de roletes e encosta no caixote da barraca.
    static double[] Roletes(Acaso a)
    {
        const double d = 1.7;
        var y = Vazio(d + .5);
        double Envelope(double t) => Suave(t / .16) * Math.Pow(Suave((d - t) / .9), .8);
        Camada(y, Vezes(Faixa(Rosa(d, a), t => 420 - 90 * t / d, .8), Envelope), 0, .5);
        // Cada rolete responde quando a carga passa por ele.
        for (double em = 0; em < d - .12; em += a.Entre(.062, .078))
        {
            double hz = a.Entre(300, 380);
            Camada(y, Vezes(Modos(.07, (hz, 1, .035), (hz * 2.76, .3, .018)), 1), em, .2 * (.35 + .65 * Envelope(em)) * a.Entre(.75, 1));
        }
        Camada(y, Madeira(a, 190, .11, .7), d - .1, .62);
        return Macio(Baixa(y, 2900), 1.1);
    }

    // Moedas na gaveta de madeira e três notas que sobem. Uma encomenda inteira foi paga.
    static double[] Venda(Acaso a)
    {
        var y = Vazio(1.1);
        double[] Moeda(double f) => Modos(.3, (f, .5, .2), (f * 1.58, .3, .13), (f * 2.24, .16, .08), (f * 2.92, .07, .05));
        Camada(y, Madeira(a, 210, .1, .6), 0, .5);
        foreach (var (em, f, g) in new[] { (.02, 1175.0, .34), (.075, 1319.0, .28), (.14, 1245.0, .3), (.19, 1568.0, .2) }) Camada(y, Moeda(f), em, g);
        foreach (var (em, nota, g) in new[] { (.05, 7.0, .55), (.17, 12.0, .62), (.3, 16.0, .8) }) Camada(y, NotaDeObra(a, nota, .36, .3), em, g);
        return Vezes(Sala(Baixa(y, 4600), 3.4, .12, .3), t => Suave((1.25 - t) / .5));
    }
}
