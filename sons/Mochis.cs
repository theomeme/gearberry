using System;
using System.Collections.Generic;
using System.Linq;
using static Gearberry.Sonoplastia.Estudio;

namespace Gearberry.Sonoplastia;

public static class Mochis
{
    // --- Voz ---

    // Ressonâncias de uma boca pequena. Tudo fica uns 30% acima da fala de gente.
    internal readonly record struct Vogal(double F1, double F2, double F3);
    internal static readonly Vogal M = new(420, 900, 2700), U = new(520, 980, 2900), O = new(740, 1250, 3000),
        A = new(1080, 1750, 3200), E = new(800, 2250, 3300), I = new(540, 2700, 3500);

    // Curva suave por pontos iguais no tempo. Em razão, para o ouvido sentir passos iguais.
    static double Curva(double u, params double[] p)
    {
        double k = Math.Clamp(u, 0, 1) * (p.Length - 1);
        int i = Math.Min((int)k, p.Length - 2);
        return p[i] * Math.Pow(p[i + 1] / p[i], Suave(k - i));
    }

    // Uma sílaba. O tom e a vogal passam pelos pontos dados. Brilho abre a boca, sopro mistura o ar.
    internal static double[] Silaba(Acaso a, double d, double[] tom, Vogal[] boca, double brilho = 1, double sopro = .3, double sobe = .02)
    {
        double[] f1 = [.. boca.Select(v => v.F1 * a.Entre(.96, 1.04))], f2 = [.. boca.Select(v => v.F2 * a.Entre(.96, 1.04))], f3 = [.. boca.Select(v => v.F3)];
        var treme = Vagar(d, 22, -.012, .012, a);
        double ritmo = a.Entre(6.5, 8.5), fase = a.Real();
        // O tremor cresce para o fim, como em uma garganta que relaxa.
        double Hz0(double t) => Curva(t / d, tom) * (1 + treme(t) + .016 * (t / d) * Math.Sin(Math.Tau * (ritmo * t + fase)));
        var garganta = Juntar(Vezes(Tom(d, Hz0, Forma.Serra), .55), Vezes(Tom(d, Hz0, Forma.Triangulo), .6));
        garganta = Baixa(garganta, 3600 * brilho);
        var ar = Alta(Rosa(d, a), 450);
        double[] Boca(double[] x, double q) => Juntar(
            Vezes(Faixa(x, t => Curva(t / d, f1), q), .8),
            Vezes(Faixa(x, t => Curva(t / d, f2), 1.5 * q), 2.6 * brilho),
            Vezes(Faixa(x, t => Curva(t / d, f3), 1.8 * q), 1.7 * brilho));
        // Um pouco da garganta passa direto e mantém o corpo redondo.
        var voz = Juntar(Boca(garganta, 4.2), Vezes(Baixa(garganta, 700), .06));
        // A força chega com a boca aberta, um pouco depois do começo.
        double forca(double t) => Arco(d, sobe, d * .5)(t) * (.5 + .5 * Suave(t / (d * .35)));
        var respira = Arco(d, sobe * .6, d * .3);
        // A boca abre no começo e fecha no fim.
        voz = Baixa(voz, t => 700 + 5200 * brilho * Suave(t / .05) * (1 - .75 * Suave((t / d - .55) / .45)));
        return Juntar(Vezes(voz, forca), Vezes(Boca(ar, 1.6), t => sopro * respira(t)));
    }

    internal static double[] Falar(double total, params (double Em, double Forca, double[] Som)[] silabas)
    {
        var y = Vazio(total);
        foreach (var (em, forca, som) in silabas) Somar(y, som, em, forca);
        return Sala(Baixa(Baixa(y, 5200), 5200), 3.2, .1, .16, 3000);
    }

    // Ar que passa por um nariz pequeno, com o ronco leve batendo nele.
    static double[] Ar(Acaso a, double d, double de, double ate, double ronco, double sobe, double desce)
    {
        var solto = Vagar(d, 9, .7, 1, a);
        double bate = a.Entre(21, 24);
        var x = Alta(Rosa(d, a), 300);
        x = Juntar(Faixa(x, t => Curva(t / d, de, ate), 4), Vezes(Faixa(x, t => 2.6 * Curva(t / d, de, ate), 5), .5));
        var arco = Arco(d, sobe, desce);
        var tom = Tom(d, t => bate * (1 - .25 * t / d) + 1.5 * solto(t));
        return Vezes(x, t => arco(t) * solto(t) * (1 - ronco * (.5 + .5 * tom[Math.Min(tom.Length - 1, (int)(t * Hz))])));
    }

    // Patinha de pano no assoalho.
    static double[] Pata(Acaso a, double forca) => Vezes(Juntar(
        Modos(.12, (a.Entre(120, 140), 1, .07), (a.Entre(260, 300), .35, .04)),
        Vezes(Baixa(Ruido(.05, a), 900), Golpe(.003, .035))), forca);

    // --- Matéria ---

    static double[] Grao(Acaso a, double hz, double queda, double q = 1.2) => Vezes(Faixa(Ruido(queda * 1.5, a), hz, q), Golpe(.0004, queda));

    static double[] Mordida(Acaso a, double forca)
    {
        var y = Vazio(.17);
        // Fecha e quebra: muitos grãos no começo, poucos no fim.
        int n = (int)a.Entre(13, 19);
        for (int i = 0; i < n; i++)
        {
            double u = a.Real();
            Somar(y, Grao(a, a.Entre(900, 2700), a.Entre(.003, .011)), i == 0 ? 0 : .085 * u * u, (i == 0 ? 2.2 : a.Entre(.8, 2.6)) * (1 - .5 * u));
        }
        // A bochecha fechada em volta.
        Somar(y, Modos(.09, (a.Entre(330, 400), .3, .035), (a.Entre(680, 780), .25, .025)), 0);
        Somar(y, Vezes(Faixa(Rosa(.07, a), 620, 1.4), Arco(.07, .02, .04)), .085, .6);
        return Vezes(Baixa(Satura(y, 2), 4200), forca);
    }

    static double[] Bolha(double de, double ate, double d) =>
        Vezes(Tom(d * 1.6, t => de * Math.Pow(ate / de, Math.Min(1.3, t / d))), Golpe(.003, d * 1.4));

    static double[] Lambida(Acaso a, double forca, double tom)
    {
        var y = Vazio(.17);
        Somar(y, Vezes(Faixa(Rosa(.05, a), t => 900 + 16000 * t, 1.3), Arco(.05, .006, .035)), 0, .9);
        Somar(y, Bolha(430 * tom, 1050 * tom, .045), .022, .5);
        Somar(y, Bolha(a.Entre(700, 850) * tom, a.Entre(1400, 1700) * tom, .025), a.Entre(.06, .08), .22);
        return Vezes(Baixa(y, 5200), forca);
    }

    static double[] Novelo(Acaso a, double grave, double pano) => Juntar(
        Modos(.2, (grave, .8, .075), (grave * 2.76, .3, .045), (grave * 5.4, .08, .025)),
        Vezes(Baixa(Ruido(.09, a), 750), t => 2 * pano * Golpe(.004, .06)(t)),
        Vezes(Faixa(Ruido(.07, a), 1700, .8), t => .5 * pano * Golpe(.006, .05)(t)));

    static double[] Gota(Acaso a, double de, double ate)
    {
        var y = Vazio(.32);
        Somar(y, Grao(a, 2300, .006), 0, .3);
        Somar(y, Bolha(de, ate, .05), .006);
        Somar(y, Bolha(de * a.Entre(1.35, 1.5), ate * 1.3, .03), a.Entre(.075, .1), .28);
        return Sala(y, 1.4, .1, .12, 3500);
    }

    // --- Instrumentos das recompensas e da interface ---

    // Lâmina de madeira batida com feltro.
    static double[] Lamina(Acaso a, double nota, double queda = .45)
    {
        double f = Nota(nota);
        return Juntar(
            Modos(queda * 1.1, (f, 1, queda), (f * 2.76, .32, queda * .24), (f * 5.4, .13, queda * .1)),
            Vezes(Faixa(Ruido(.02, a), 1700, .9), t => .8 * Golpe(.0008, .012)(t)));
    }

    // Latão pequeno. O par de modos quase iguais dá o brilho vivo.
    static double[] Latao(Acaso a, double nota, double queda = .8)
    {
        double f = Nota(nota), bate = a.Entre(2, 3);
        return Modos(queda * 1.1, (f, .75, queda), (f + bate, .25, queda * .9), (f * 2.01, .2, queda * .5), (f * 2.92, .12, queda * .28), (f * 3.77, .05, queda * .16));
    }

    static double[] Pinca(Acaso a, double nota, double d = .8, double brilho = .25)
    {
        var x = Corda(d, Nota(nota), brilho, a);
        double pico = x.Max(Math.Abs);
        return Vezes(Baixa(x, 3800), t => Suave((d - t) / (d * .5)) / pico);
    }

    // Folha que passa. O tom do ar sobe ou desce com o gesto.
    static double[] Papel(Acaso a, double d, double de, double ate)
    {
        var fibra = Vagar(d, 90, .3, 1, a);
        return Vezes(Baixa(Faixa(Ruido(d, a), t => Curva(t / d, de, ate), 1), 5200), t => Arco(d, .008, d * .7)(t) * fibra(t));
    }

    static double[] Tocar(double total, params (double Em, double Forca, double[] Som)[] notas)
    {
        var y = Vazio(total);
        foreach (var (em, forca, som) in notas) Somar(y, som, em, forca);
        return y;
    }

    // Termina no tempo dado, com uma saída longa e sem degrau.
    static double[] Findar(double[] x, double d) => Vezes(x[..Math.Min(x.Length, N(d))], t => Suave((d - t) / (d * .4)));

    // Sopro da câmera. O avesso do mesmo desenho faz a descida.
    static double[] Voo(Acaso a, bool sobe)
    {
        const double d = 1.1;
        double U(double t) => sobe ? t / d : 1 - t / d;
        var folha = Vagar(d, 11, .75, 1, a);
        var x = Baixa(Alta(Rosa(d, a), 180), 5000);
        x = Juntar(Faixa(x, t => 260 * Math.Pow(5, Suave(U(t))), 1.1), Vezes(Faixa(x, t => 700 * Math.Pow(4.2, Suave(U(t))), 1.6), .35));
        return Vezes(x, t => folha(t) * Math.Pow(Math.Sin(Math.PI * Math.Pow(t / d, sobe ? 1.25 : .8)), 2));
    }

    public static IEnumerable<Peca> Pecas()
    {
        // --- Vozes ---
        yield return new("mochi_oi1", Classe.Voz, a => new(Falar(.42,
            (0, 1, Silaba(a, .3, [430, 415, 520, 660], [M, O, E, I])))));
        yield return new("mochi_oi2", Classe.Voz, a => new(Falar(.42,
            (0, 1, Silaba(a, .34, [390, 370, 440, 555], [U, A, A, O])))));
        yield return new("mochi_feliz1", Classe.Voz, a => new(Falar(1,
            (0, .8, Silaba(a, .17, [470, 610, 560], [M, A, E])),
            (.21, 1, Silaba(a, .18, [500, 665, 600], [U, A, E])),
            (.48, .85, Silaba(a, .34, [545, 700, 620, 480], [M, E, I, U])))));
        yield return new("mochi_feliz2", Classe.Voz, a => new(Falar(1,
            (0, .85, Silaba(a, .2, [420, 585, 510], [U, O, A])),
            (.29, 1, Silaba(a, .36, [480, 660, 600, 450], [M, A, O, U])))));
        yield return new("mochi_chama1", Classe.Voz, a => new(Falar(.8,
            (0, .8, Silaba(a, .2, [410, 450, 400], [M, U, O], .6, .4, .024)),
            (.25, 1, Silaba(a, .32, [385, 470, 430, 360], [M, O, E, U], .65, .4, .03)))));
        yield return new("mochi_chama2", Classe.Voz, a => new(Falar(.9,
            (0, 1, Silaba(a, .26, [470, 400, 430], [O, U, M], .6, .45, .024)),
            (.3, .6, Silaba(a, .13, [400, 380, 410], [M, U, M], .55, .4)),
            (.47, .8, Silaba(a, .27, [440, 400, 355], [U, O, M], .6, .45, .03)))));
        yield return new("mochi_dorme", Classe.Voz, a =>
        {
            var y = Vazio(2.2);
            Somar(y, Ar(a, .85, 520, 950, .6, .06, .3), 0, .8);
            Somar(y, Ar(a, 1.05, 820, 420, .3, .1, .8), 1.05);
            // Um fio de voz na soltura, mais sentido do que ouvido.
            Somar(y, Silaba(a, .75, [385, 410, 375, 350], [U, O, U, M], .45, .2, .15), 1.1, .16);
            return new(Baixa(y, 3800));
        });
        yield return new("mochi_pulo", Classe.Voz, a =>
        {
            var y = Falar(.42, (0, 1, Silaba(a, .11, [500, 610, 700], [U, E, I], .85, .25, .012)));
            Somar(y, Pata(a, .4), .25);
            Somar(y, Pata(a, .28), .288);
            return new(y);
        });

        // --- Casa ---
        foreach (int i in new[] { 1, 2 })
        {
            yield return new("comer" + i, Classe.Toque, a => new(Tocar(.75,
                (0, 1, Mordida(a, 1)), (a.Entre(.2, .23), .8, Mordida(a, 1)), (a.Entre(.42, .47), .62, Mordida(a, 1)))));
        }
        yield return new("beber1", Classe.Toque, a => new(Tocar(.75,
            (0, 1, Lambida(a, 1, .95)), (.2, .85, Lambida(a, 1, 1.08)), (.42, .75, Lambida(a, 1, 1)))));
        yield return new("beber2", Classe.Toque, a => new(Tocar(.75,
            (0, .8, Lambida(a, 1, 1.12)), (.17, 1, Lambida(a, 1, .9)), (.46, .6, Lambida(a, 1, 1.18)))));
        yield return new("novelo1", Classe.Toque, a => new(Novelo(a, 172, .8)));
        yield return new("novelo2", Classe.Toque, a => new(Novelo(a, 188, 1.3)));
        yield return new("racao", Classe.Toque, a =>
        {
            var y = Vazio(.85);
            for (int i = 0; i < 44; i++)
            {
                // Os primeiros batem no latão. Os outros caem sobre ração.
                double u = i / 43.0, em = i == 0 ? 0 : .46 * Math.Pow(u, .85) + a.Entre(0, .02), f = a.Entre(.35, 1) * (1 - .55 * u);
                Somar(y, Grao(a, a.Entre(1000, 2600), a.Entre(.004, .012)), em, 1.8 * f);
                double k = a.Entre(.98, 1.02), metal = (1 - .8 * u) * f;
                Somar(y, Modos(.35, (610 * k, .3 * a.Real(), .3), (964 * k, .26 * a.Real(), .22), (1366 * k, .2 * a.Real(), .16), (1781 * k, .14 * a.Real(), .1), (2300 * k, .08 * a.Real(), .07)), em, metal);
            }
            return new(Baixa(y, 5000));
        });
        yield return new("gota1", Classe.Toque, a => new(Gota(a, 620, 1200)));
        yield return new("gota2", Classe.Toque, a => new(Gota(a, 860, 1650)));
        yield return new("gota3", Classe.Toque, a => new(Gota(a, 430, 850)));
        yield return new("prato", Classe.Toque, a =>
        {
            double[] Contato(double f) => Vezes(Juntar(
                Modos(.35, (1130, .45, .18), (1790, .38, .13), (2650, .25, .09), (3700, .12, .05)),
                Modos(.3, (165, .55, .08), (455, .35, .06), (890, .2, .04)),
                Vezes(Grao(a, 2000, .008), 1)), f);
            return new(Tocar(.5, (0, .7, Contato(1)), (.075, 1, Contato(1)), (.118, .22, Contato(1))));
        });
        yield return new("sino", Classe.Sinal, a =>
        {
            double f = Nota(21);
            double[] Batida() => Juntar(
                Modos(1.5, (f / 2, .1, .7), (f, .7, 1.3), (f + 2.4, .2, 1.2), (f * 1.58, .2, .6), (f * 2.24, .28, .6), (f * 2.92, .2, .45), (f * 3.77, .06, .2)),
                Vezes(Grao(a, 2800, .005), .8));
            return new(Findar(Sala(Tocar(1.9, (0, .85, Batida()), (.27, 1, Batida())), 5, .12, .4), 1.9));
        });

        // --- Recompensas, da mais leve à mais pesada ---
        yield return new("credito", Classe.Sinal, a =>
        {
            double[] Moeda(double f) => Modos(.16, (f, .5, .1), (f * 1.58, .3, .075), (f * 2.24, .15, .05));
            return new(Baixa(Tocar(.32,
                (0, .5, Lamina(a, 7, .14)), (0, .32, Moeda(1175)), (.055, .24, Moeda(1319)), (.06, .4, Lamina(a, 12, .16)), (.105, .12, Moeda(1240))), 4200));
        });
        yield return new("inspiracao", Classe.Sinal, a => new(Findar(Sala(Tocar(.9,
            (0, .55, Pinca(a, 7, .5)), (.085, .6, Pinca(a, 12, .55)), (.17, .65, Pinca(a, 16, .6)), (.26, .8, Pinca(a, 21, .6)),
            (.17, .18, Latao(a, 16, .5)), (.26, .22, Latao(a, 21, .6))), 4, .16, .35), 1.05)));
        yield return new("meta", Classe.Sinal, a => new(Findar(Sala(Tocar(1.2,
            (0, .8, Lamina(a, 7, .4)), (.13, .85, Lamina(a, 12, .45)), (.27, 1, Lamina(a, 16, .7)),
            (0, .35, Pinca(a, -5, .6)), (.27, .4, Pinca(a, 0, .9)), (.27, .28, Latao(a, 16, .8))), 5, .15, .4), 1.35)));
        yield return new("descoberta", Classe.Sinal, a => new(Findar(Sala(Tocar(1.9,
            (0, .7, Pinca(a, -3, 1.1)), (.14, .6, Pinca(a, 4, .9)), (.28, .65, Pinca(a, 9, .9)), (.46, .7, Pinca(a, 14, 1)),
            (0, .5, Lamina(a, 9, .4)), (.28, .5, Lamina(a, 14, .4)), (.66, .75, Lamina(a, 19, .7)),
            (.46, .3, Latao(a, 14, 1)), (.66, .38, Latao(a, 19, 1.1)), (.66, .5, Pinca(a, 7, 1.1))), 7, .2, .6), 2.1)));
        yield return new("objetivo", Classe.Sinal, a => new(Findar(Sala(Tocar(2,
            (0, .85, Lamina(a, 0, .4)), (.12, .85, Lamina(a, 4, .4)), (.24, .9, Lamina(a, 7, .45)), (.36, .95, Lamina(a, 12, .5)), (.56, 1.1, Lamina(a, 16, .9)),
            (0, .6, Pinca(a, -12, .9)), (.36, .45, Pinca(a, -5, .8)), (.56, .8, Pinca(a, -12, 1.4)), (.57, .5, Pinca(a, 0, 1.3)), (.585, .5, Pinca(a, 7, 1.3)),
            (.36, .3, Latao(a, 12, .7)), (.56, .42, Latao(a, 16, 1.2)), (.6, .25, Latao(a, 19, 1.1))), 6, .18, .55), 2.2)));

        // --- Interface ---
        yield return new("foco", Classe.Sinal, a => new(Alta(Tocar(.07, (.001, 1, Juntar(
            Modos(.05, (540, .7, .032), (890, .4, .024), (1490, .35, .016)), Vezes(Grao(a, 1500, .006), .8)))), 200)));
        yield return new("toque", Classe.Sinal, a => new(Juntar(
            Modos(.16, (Nota(4), .9, .075), (Nota(4) * 2.76, .5, .04), (Nota(4) * 5.4, .22, .022)), Vezes(Grao(a, 1900, .008), 1.3))));
        yield return new("aba", Classe.Sinal, a => new(Tocar(.2,
            (0, 1, Papel(a, .07, 1300, 2300)), (.028, 1, Lamina(a, 2, .1)), (0, .4, Lamina(a, -5, .07)))));
        yield return new("abrir", Classe.Sinal, a => new(Sala(Tocar(.3,
            (0, 1.5, Papel(a, .2, 900, 2600)), (0, .75, Lamina(a, 0, .15)), (.085, 1, Lamina(a, 7, .2))), 2.5, .08, .12)));
        yield return new("fechar", Classe.Sinal, a => new(Sala(Tocar(.3,
            (0, 1.5, Papel(a, .2, 2600, 900)), (0, .75, Lamina(a, 7, .15)), (.085, 1, Lamina(a, 0, .2))), 2.5, .08, .12)));
        yield return new("pausa", Classe.Sinal, a =>
        {
            var y = Tocar(.65, (0, 1, Lamina(a, 7, .4)), (0, .6, Pinca(a, 7, .5)), (.12, .9, Lamina(a, 0, .45)), (.12, .7, Pinca(a, -5, .5)));
            return new(Findar(Baixa(y, t => 300 + 4200 * Math.Pow(1 - Suave(t / .3), 2)), .62));
        });
        yield return new("retoma", Classe.Sinal, a =>
        {
            var y = Tocar(.65, (0, .9, Lamina(a, 0, .4)), (0, .7, Pinca(a, -5, .5)), (.15, 1, Lamina(a, 7, .45)), (.15, .7, Pinca(a, 7, .5)));
            return new(Findar(Baixa(y, t => 330 + 4200 * Math.Pow(Suave(t / .32), 2)), .62));
        });
        yield return new("ritmo1", Classe.Sinal, a => new(Tocar(.5,
            (0, .8, Lamina(a, 7, .1)), (.07, .85, Lamina(a, 4, .12)), (.19, 1, Lamina(a, 0, .2)))));
        yield return new("ritmo3", Classe.Sinal, a => new(Tocar(.5,
            (0, .8, Lamina(a, 0, .1)), (.09, .85, Lamina(a, 4, .1)), (.15, 1, Lamina(a, 7, .18)))));
        yield return new("vista_sobe", Classe.Passagem, a => new(Voo(a, true)));
        yield return new("vista_desce", Classe.Passagem, a => new(Voo(a, false)));
        yield return new("salvo", Classe.Sinal, a =>
        {
            // Dois riscos: um curto que desce, um longo que assina.
            var y = Vazio(.75);
            Somar(y, Papel(a, .09, 2400, 1700), 0, 1.7);
            Somar(y, Papel(a, .16, 1600, 2600), .11, 1.9);
            Somar(y, Modos(.1, (330, .2, .05), (910, .1, .03)), 0);
            Somar(y, Lamina(a, 9, .4), .3);
            return new(Findar(Sala(y, 3, .1, .2), .85));
        });
        yield return new("comeco", Classe.Sinal, a => new(Findar(Sala(Tocar(2.3,
            (0, .8, Pinca(a, -12, 1.7)), (.15, .65, Pinca(a, -5, 1.5)), (.3, .65, Pinca(a, 0, 1.5)), (.45, .65, Pinca(a, 4, 1.4)), (.6, .7, Pinca(a, 7, 1.5)), (.8, .7, Pinca(a, 14, 1.4)),
            (.6, .35, Lamina(a, 7, .6)), (.8, .5, Lamina(a, 14, .8)), (.8, .22, Latao(a, 14, 1.2))), 8, .2, .7), 2.6)));
    }
}
