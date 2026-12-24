using System;
using System.Collections.Generic;
using System.Linq;
using static Gearberry.Sonoplastia.Ambiente;
using static Gearberry.Sonoplastia.Estudio;
using static Gearberry.Sonoplastia.Jogador;

namespace Gearberry.Sonoplastia;

// O corpo do jogador no lago e o que se ouve embaixo dele.
public static class Agua
{
    public static IEnumerable<Peca> Pecas()
    {
        foreach (var p in Varias("passo_agua", 4, Classe.Toque, Passo)) yield return p;
        foreach (var p in Varias("bracada", 4, Classe.Passagem, Bracada)) yield return p;
        foreach (var p in Varias("bracada_funda", 3, Classe.Passagem, BracadaFunda)) yield return p;
        yield return new("entrar_na_agua", Classe.Toque, a => new(Entrar(a)));
        yield return new("mergulhar", Classe.Passagem, a => new(Mergulhar(a)));
        yield return new("emergir", Classe.Passagem, a => new(Emergir(a)));
        foreach (var p in Varias("bolhas", 3, Classe.Toque, Bolhas)) yield return p;
        yield return new("submerso", Classe.Leito, Submerso);
    }

    static IEnumerable<Peca> Varias(string nome, int quantas, Classe classe, Func<Acaso, double[]> fazer) =>
        Enumerable.Range(1, quantas).Select(i => new Peca($"{nome}{i}", classe, a => new(fazer(a))));

    // A massa de água que se move: ruído em que a altura e a força andam juntas.
    static double[] Empurrao(Acaso a, double d, double de, double meio, double ate, double pico)
    {
        double p = pico * d;
        var vivo = Vagar(d, 14, .65, 1.1, a);
        double Altura(double t) => t < p ? de + (meio - de) * Suave(t / p) : meio + (ate - meio) * Suave((t - p) / (d - p));
        double Envelope(double t) => t < p ? Suave(t / p) : Math.Pow(Suave((d - t) / (d - p)), 1.6);
        return Vezes(Baixa(Alta(Rosa(d, a), 140), Altura), t => Envelope(t) * vivo(t));
    }

    // Bolhas e gotas que rareiam com o tempo.
    static double[] Respingo(Acaso a, double d, int bolhas, int gotas, double grave, double agudo)
    {
        var y = Vazio(d + .08);
        for (int i = 0; i < bolhas; i++)
        {
            double u = a.Real(), hz = grave * Math.Pow(agudo / grave, a.Real());
            Somar(y, Bolha(hz, hz * a.Entre(1.25, 1.8), a.Entre(.025, .07)), d * u * u, Forca(a) * (1 - .7 * u));
        }
        for (int i = 0; i < gotas; i++)
        {
            double u = a.Real();
            Somar(y, Grao(a.Entre(1300, 3200), 1.4, .001, a.Entre(.006, .018), a), d * u * u, .7 * Forca(a) * (1 - .7 * u));
        }
        return y;
    }

    // A perna entra, empurra a água e sai pingando.
    static double[] Passo(Acaso a)
    {
        var y = Vazio(.68);
        double g = a.Entre(.88, 1.12);
        Camada(y, Baque(88 * g, .09, .004), 0, .4);
        Camada(y, Vezes(Baixa(Alta(Rosa(.12, a), 220), 1500), Golpe(.003, .1)), 0, .55);
        Camada(y, Empurrao(a, .34, 280, 980 * g, 420, .28), .004, .75);
        Camada(y, Respingo(a, .3, 15, 9, 320, 1150), .02, .6);
        double sai = a.Entre(.2, .26);
        Camada(y, Empurrao(a, .2, 320, 760 * g, 400, .4), sai, .32);
        Camada(y, Respingo(a, .26, 9, 8, 480, 1500), sai + .05, .34);
        return Macio(Baixa(y, 4600), 1.1);
    }

    // A mão entra e puxa, a água passa pelo corpo e escorre do braço.
    static double[] Bracada(Acaso a)
    {
        var y = Vazio(1.05);
        double g = a.Entre(.88, 1.12), volta = a.Entre(.27, .34);
        Camada(y, Empurrao(a, .42, 240, 1050 * g, 400, .26), 0, .85);
        Camada(y, Respingo(a, .3, 13, 8, 300, 1000), .03, .5);
        Camada(y, Empurrao(a, .52, 200, 540 * g, 280, .42), volta, .6);
        Camada(y, Respingo(a, .4, 17, 12, 420, 1500), volta + .13, .42);
        return Macio(Baixa(y, 4200), 1.1);
    }

    // Embaixo da água sobra o empurrão grave, com poucas bolhas atrás da mão.
    static double[] BracadaFunda(Acaso a)
    {
        var y = Vazio(.95);
        double g = a.Entre(.88, 1.12);
        Camada(y, Baixa(Empurrao(a, .7, 130, 430 * g, 170, .36), 520), 0, 1);
        Camada(y, Vezes(Tom(.6, t => 74 * g + 26 * Math.Exp(-t / .16)), Arco(.6, .12, .4)), .03, .4);
        for (int i = 0; i < 4; i++)
        {
            double hz = a.Entre(190, 420);
            Camada(y, Bolha(hz, hz * a.Entre(1.25, 1.5), a.Entre(.05, .09)), a.Entre(.22, .6), .13);
        }
        return Macio(Baixa(y, 900), 1.1);
    }

    // O chão some e o corpo passa a boiar: um tchibum pequeno, redondo.
    static double[] Entrar(Acaso a)
    {
        var y = Vazio(1.3);
        Camada(y, Baque(72, .2, .005), 0, .75);
        Camada(y, Vezes(Baixa(Alta(Rosa(.2, a), 200), 1700), Golpe(.004, .17)), 0, .7);
        Camada(y, Empurrao(a, .7, 300, 1250, 300, .2), .01, 1);
        // O ar que desceu junto volta em uma bolha grande.
        Camada(y, Bolha(125, 270, .2), .1, .5);
        Camada(y, Respingo(a, .75, 34, 26, 260, 1300), .08, .75);
        return Macio(Baixa(y, 4400), 1.2);
    }

    // A cabeça desce. O mundo de cima se fecha e sobram o grave e as bolhas.
    static double[] Mergulhar(Acaso a)
    {
        const double d = 1.35;
        var y = Vazio(d);
        double Corte(double t) => 230 + 2100 * Math.Pow(1 - Suave(t / .42), 2);
        Camada(y, Vezes(Baixa(Alta(Rosa(1, a), 120), Corte), t => Suave(t / .07) * Math.Pow(Suave((1 - t) / .9), 1.4)), 0, 1);
        Camada(y, Vezes(Tom(1, t => 58 + 46 * Math.Exp(-t / .2)), Arco(1, .14, .7)), .04, .5);
        for (int i = 0; i < 18; i++)
        {
            double u = i / 17.0, hz = a.Entre(170, 520) * (1 + .5 * u);
            Camada(y, Bolha(hz, hz * a.Entre(1.25, 1.6), a.Entre(.04, .09)), .16 + .85 * u * a.Entre(.85, 1.1), .24 * (1 - .65 * u));
        }
        return Macio(Baixa(y, t => 3600 - 2700 * Suave(t / .4)), 1.1);
    }

    // A cabeça sai. O grave se abre, a água escorre e pinga.
    static double[] Emergir(Acaso a)
    {
        const double d = 1.25;
        var y = Vazio(d);
        double Corte(double t) => t < .2 ? 260 + 1900 * Suave(t / .2) : 700 + 1460 * Math.Exp(-(t - .2) / .22);
        Camada(y, Vezes(Baixa(Alta(Rosa(.85, a), 160), Corte), t => Suave(t / .16) * Math.Pow(Suave((.85 - t) / .66), 1.7)), 0, 1);
        Camada(y, Bolha(180, 390, .12), .05, .3);
        Camada(y, Respingo(a, .8, 26, 34, 420, 1700), .16, .8);
        return Macio(Baixa(y, 4600), 1.1);
    }

    // O fôlego sai em bolhas que sobem uma atrás da outra.
    static double[] Bolhas(Acaso a)
    {
        var y = Vazio(.95);
        double em = 0;
        int n = 6 + (int)(4 * a.Real());
        for (int i = 0; i < n; i++)
        {
            double u = (double)i / n, hz = a.Entre(190, 380) * (1 + .7 * u), curta = a.Entre(.045, .085);
            var bolha = Juntar(Bolha(hz, hz * a.Entre(1.3, 1.7), curta), Vezes(Bolha(hz * 2.02, hz * 3, curta * .7), .22));
            Somar(y, bolha, em, (1 - .6 * u) * a.Entre(.7, 1));
            em += a.Entre(.035, .1) * (1 + .5 * u);
        }
        return Baixa(Sala(y, 2.4, .12, .2, 1400), 1900);
    }

    // Ronco grave e macio. A superfície passa por cima e uma bolha escapa de vez em quando.
    static Som Submerso(Acaso a)
    {
        const double d = 13;
        var calma = Vagar(d, .5, .65, 1.1, a);
        var fundo = Em(Ciclo(Rosa(d, a), x => Vezes(Baixa(Baixa(Alta(x, 55), 190), 260), calma)), 0);
        double[] Lado()
        {
            var onda = Vagar(d, .7, .15, 1, a);
            var passa = Ciclo(Rosa(d, a), x => Vezes(Baixa(Alta(x, 150), t => 230 + 300 * onda(t)), onda));
            var soltas = Vazio(d);
            foreach (double t in Instantes(d, _ => .55, .55, a))
            {
                double em = t, hz = a.Entre(200, 420);
                int n = 2 + (int)(3 * a.Real());
                for (int i = 0; i < n; i++)
                {
                    Somar(soltas, Bolha(hz, hz * a.Entre(1.25, 1.6), a.Entre(.05, .1)), em, .55 * Forca(a) * (1 - .18 * i), true);
                    em += a.Entre(.05, .13);
                    hz *= a.Entre(1.02, 1.2);
                }
            }
            return Juntar(Em(passa, -5), Vezes(Ciclo(soltas, x => Baixa(Sala(x, 3, .25, .4, 1100), 1200)), 1.1));
        }
        return Lados(fundo, Lado(), Lado());
    }
}
