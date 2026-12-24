using System;
using System.Collections.Generic;
using System.Linq;
using static Gearberry.Sonoplastia.Estudio;

namespace Gearberry.Sonoplastia;

public static class Ambiente
{
    // --- Auxiliares ---

    // Leva a camada a um nível médio conhecido, para a mistura ser escrita em dB.
    internal static double[] Em(double[] x, double db)
    {
        double rms = Math.Sqrt(x.Average(v => v * v)) + 1e-12;
        return Vezes(x, Db(db) / rms);
    }

    // Instantes sorteados. A taxa, em eventos por segundo, pode mudar com o tempo.
    internal static IEnumerable<double> Instantes(double segundos, Func<double, double> taxa, double teto, Acaso a)
    {
        for (double t = -Math.Log(1 - a.Real()) / teto; t < segundos; t += -Math.Log(1 - a.Real()) / teto)
            if (a.Real() * teto < taxa(t)) yield return t;
    }

    // Atrito de uma folha ou respingo: ruído curto em uma faixa.
    internal static double[] Grao(double hz, double q, double sobe, double queda, Acaso a) =>
        Vezes(Faixa(Ruido(sobe + queda, a), hz, q), t => Golpe(sobe, queda)(t) * Suave((sobe + queda - t) / (.25 * queda)));

    // Bolha que sobe de tom enquanto se fecha.
    internal static double[] Bolha(double de, double ate, double d) =>
        Vezes(Tom(d, t => de * Math.Pow(ate / de, t / d)), t => Golpe(.003, d * 1.3)(t) * Suave((d - t) / (.3 * d)));

    // Muitas gotas fracas e poucas fortes, com um limite para nenhuma se destacar no ciclo.
    internal static double Forca(Acaso a) => Math.Min(1.9, .4 * Math.Exp(.7 * a.Normal()));

    // Gota para um ponto do estéreo. O lado mais longe só perde volume.
    // Com abertura 1 ela cai em um lado só, e os agudos dos dois ficam independentes.
    static void Pingar(double[] e, double[] d, double[] x, double em, double ganho, double abertura, Acaso a)
    {
        double p = abertura >= 1 ? a.Um(-1.0, 1.0) : a.Entre(-1, 1) * abertura;
        Somar(e, x, em, ganho * Math.Sqrt((1 - p) / 2), true);
        Somar(d, x, em, ganho * Math.Sqrt((1 + p) / 2), true);
    }

    // Os graves são os mesmos nos dois lados e o resto é de cada um.
    internal static Som Lados(double[] meio, double[] e, double[] d) => new(Juntar(meio, e), Juntar(meio, d));

    // As três chuvas usam o mesmo aguaceiro: mesma força média e mesmo passeio lento.
    static Func<double, double> Aguaceiro(double segundos, Acaso a) => Vagar(segundos, .6, .88, 1.08, a);

    // Nota de pássaro: seno desenhado, harmônicos, sopro na mesma altura e aspereza opcional.
    static double[] Pio(double d, Func<double, double> hz, Func<double, double> env, double h2, double h3, double rouco, Acaso a)
    {
        var treme = Vagar(d + .01, 45, -1, 1, a);
        double f(double t) => hz(t) * (1 + (.004 + .012 * rouco) * treme(t));
        var y = Juntar(Tom(d, f), Vezes(Tom(d, t => 2 * f(t)), h2), Vezes(Tom(d, t => 3 * f(t)), h3));
        var grao = Vagar(d + .01, 160, 1 - .75 * rouco, 1, a);
        var sopro = Vezes(Faixa(Ruido(d, a), f, 9), .25 + .5 * rouco);
        // A nota incha no meio, como um fôlego.
        return Vezes(Juntar(Vezes(y, grao), sopro), t => env(t) * (.62 + .38 * Math.Sin(Math.PI * Math.Clamp(t / d, 0, 1))));
    }

    static double Entre(double de, double ate, double u) => de + (ate - de) * Suave(u);

    // Quinze metros de ar: menos agudo e um pouco do campo em volta.
    static double[] Longe(double[] x, double corte, double mistura, double cauda = .8) =>
        Sala(Baixa(x, corte), 13, mistura, cauda, 3000);

    // --- Peças ---

    public static IEnumerable<Peca> Pecas()
    {
        yield return new("vento", Classe.Leito, a => Vento(a));
        yield return new("rajada1", Classe.Passagem, a => Rajada1(a));
        yield return new("rajada2", Classe.Passagem, a => Rajada2(a));
        yield return new("rajada3", Classe.Passagem, a => Rajada3(a));
        yield return new("passaro1", Classe.Voz, a => BemTeVi(a));
        yield return new("passaro2", Classe.Voz, a => Sabia(a));
        yield return new("passaro3", Classe.Voz, a => Pardais(a));
        yield return new("passaro4", Classe.Voz, a => Canario(a));
        yield return new("passaro5", Classe.Voz, a => Rolinha(a));
        yield return new("passaro6", Classe.Voz, a => Corruira(a));
        yield return new("insetos", Classe.Leito, a => Insetos(a));
        yield return new("chuva", Classe.Leito, a => Chuva(a));
        yield return new("chuva_telhado", Classe.Leito, a => ChuvaTelhado(a));
        yield return new("chuva_vidro", Classe.Leito, a => ChuvaVidro(a));
        yield return new("trovao1", Classe.Passagem, a => Trovao1(a));
        yield return new("trovao2", Classe.Passagem, a => Trovao2(a));
        yield return new("lago", Classe.Leito, a => Lago(a));
        yield return new("sapo1", Classe.Voz, a => Sapo1(a));
        yield return new("sapo2", Classe.Voz, a => Sapo2(a));
        yield return new("casa", Classe.Leito, a => Casa(a));
        yield return new("estalo1", Classe.Toque, a => Estalo1(a));
        yield return new("estalo2", Classe.Toque, a => Estalo2(a));
        yield return new("estufa", Classe.Leito, a => Estufa(a));
    }

    // --- Vento ---

    static Som Vento(Acaso a)
    {
        const double d = 23;
        var f1 = Vagar(d, .55, .32, 1, a);
        var f2 = Vagar(d, .7, .14, 1, a);
        var f3 = Vagar(d, .8, .15, 1, a);
        // O campo inteiro respira devagar por cima das três camadas.
        var campo = Vagar(d, .4, .62, 1.1, a);
        var meio = Em(Ciclo(Rosa(d, a), x => Vezes(Baixa(Alta(Alta(x, 150), 130), t => 230 + 300 * f1(t)), t => campo(t) * f1(t))), 0);
        double[] Lado()
        {
            // Cada lado respira quase junto com o outro.
            var p2 = Vagar(d, .7, .75, 1.15, a);
            var p3 = Vagar(d, .9, .7, 1.2, a);
            var folha = Vagar(d, 9, .6, 1.1, a);
            var sopro = Ciclo(Rosa(d, a), x => Vezes(Baixa(Alta(Alta(x, 280), 280), t => 330 + 260 * f1(t)), f1));
            var copas = Ciclo(Rosa(d, a), x => Vezes(Faixa(Alta(x, 450), t => 700 + 700 * f2(t), .6), t => f2(t) * p2(t) * folha(t)));
            var capim = Ciclo(Rosa(d, a), x => Vezes(Baixa(Alta(x, 1500), t => 2100 + 900 * f3(t)), t => f3(t) * p3(t)));
            return Ciclo(Juntar(Em(sopro, -7), Em(copas, -2.5), Em(capim, -17)), x => Vezes(Baixa(Baixa(x, 2900), 3400), campo));
        }
        return Lados(meio, Lado(), Lado());
    }

    static Som Rajada1(Acaso a)
    {
        const double d = 4.2;
        double env(double t) => t < 1.5 ? Math.Pow(Suave(t / 1.5), 1.4) : Math.Pow(Suave((d - t) / (d - 1.5)), 1.5);
        var vivo = Vagar(d, 5, .6, 1.1, a);
        var y = Em(Vezes(Faixa(Alta(Rosa(d, a), 600), t => 1200 + 1300 * env(t), .7), t => env(t) * vivo(t)), 0);
        var sopro = Em(Vezes(Baixa(Alta(Rosa(d, a), 180), 520), env), -8);
        var graos = Vazio(d);
        foreach (double t in Instantes(d - .1, t => 420 * env(t) * vivo(t), 480, a))
            Somar(graos, Grao(a.Entre(1500, 4200), 1.6, a.Entre(.003, .01), a.Entre(.02, .06), a), t, env(t) * Forca(a));
        return new(Baixa(Baixa(Juntar(y, sopro, Em(graos, 0)), 4300), 4300));
    }

    static Som Rajada2(Acaso a)
    {
        const double d = 5.2;
        // Duas lufadas encostadas, como a copa que balança e volta.
        double env(double t) => Math.Min(1, Math.Exp(-Math.Pow((t - 1.7) / .75, 2)) + .72 * Math.Exp(-Math.Pow((t - 3.1) / .7, 2))) * Suave(t / .6) * Suave((d - t) / 1.4);
        var vivo = Vagar(d, 7, .45, 1.1, a);
        var sopro = Em(Vezes(Baixa(Alta(Rosa(d, a), 150), t => 350 + 450 * env(t)), env), 0);
        var copa = Em(Vezes(Faixa(Rosa(d, a), t => 900 + 700 * env(t), .7), t => env(t) * vivo(t)), -3);
        var folhas = Vazio(d);
        foreach (double t in Instantes(d - .1, t => 260 * Math.Pow(env(t), 1.3) * vivo(t), 300, a))
            Somar(folhas, Grao(a.Entre(900, 3400), 2.2, a.Entre(.002, .006), a.Entre(.02, .05), a), t, (.3 + env(t)) * Forca(a));
        return new(Baixa(Baixa(Juntar(sopro, copa, Em(folhas, 1)), 4000), 4000));
    }

    static Som Rajada3(Acaso a)
    {
        const double d = 6.8;
        double env(double t) => t < 2.6 ? Math.Pow(Suave(t / 2.6), 1.3) : Math.Pow(Suave((d - t) / (d - 2.6)), 1.4);
        var vivo = Vagar(d, 2.2, .65, 1.1, a);
        var sopro = Em(Vezes(Baixa(Alta(Rosa(d, a), 110), t => 180 + 330 * env(t) * vivo(t)), t => env(t) * vivo(t)), 0);
        var longe = Em(Vezes(Faixa(Rosa(d, a), t => 500 + 350 * env(t), .8), t => Math.Pow(env(t), 1.5)), -9);
        return new(Baixa(Juntar(sopro, longe), 1500));
    }

    // --- Pássaros ---

    static Som BemTeVi(Acaso a)
    {
        var y = Vazio(1.15);
        double f(double t, double d, double de, double topo, double ate, double onde) =>
            t < onde * d ? Entre(de, topo, t / (onde * d)) : Entre(topo, ate, (t - onde * d) / ((1 - onde) * d));
        Somar(y, Pio(.15, t => f(t, .15, 2050, 2650, 2350, .55), Arco(.15, .018, .05), .4, .16, .6, a), 0, .75);
        Somar(y, Pio(.10, t => f(t, .10, 2300, 2650, 2500, .5), Arco(.10, .014, .04), .38, .14, .55, a), .235, .6);
        Somar(y, Pio(.46, t => f(t, .46, 2500, 3350, 2050, .27), t => Arco(.46, .03, .2)(t), .45, .2, .65, a), .39, 1);
        return new(Longe(y, 7000, .2));
    }

    static Som Sabia(Acaso a)
    {
        var y = Vazio(2.1);
        // Começo, meio e fim de cada nota: assobio redondo, sempre com um pequeno arco.
        foreach (var (em, d, de, meio, ate, g) in new[]
        {
            (0.0, .27, 1850.0, 2100.0, 2020.0, .8), (.36, .22, 2350.0, 2600.0, 2380.0, .9), (.66, .31, 1950.0, 1760.0, 1850.0, 1.0),
            (1.07, .17, 2500.0, 2850.0, 2700.0, .75), (1.31, .42, 2250.0, 2120.0, 1720.0, .9)
        })
        {
            double fase = a.Real(), ritmo = a.Entre(17, 23);
            Somar(y, Pio(d, t => (t < d / 2 ? Entre(de, meio, 2 * t / d) : Entre(meio, ate, 2 * t / d - 1)) * (1 + .012 * Suave(t / .1) * Math.Sin(Math.Tau * (ritmo * t + fase))),
                Arco(d, .035, .09), .14, .03, .08, a), em, g);
        }
        return new(Longe(y, 6000, .24, 1));
    }

    static Som Pardais(Acaso a)
    {
        var y = Vazio(1.35);
        double em = 0;
        foreach (double pausa in new[] { .21, .13, .31, .17, .2 })
        {
            double d = a.Entre(.06, .1), topo = a.Entre(3900, 4800), de = topo * a.Entre(.68, .8), ate = topo * a.Entre(.58, .72), onde = a.Entre(.25, .45);
            Somar(y, Pio(d, t => t < onde * d ? Entre(de, topo, t / (onde * d)) : Entre(topo, ate, (t - onde * d) / ((1 - onde) * d)),
                Arco(d, .008, .035), .3, .08, .4, a), em, a.Entre(.6, 1));
            em += pausa + a.Entre(-.02, .03);
        }
        return new(Longe(y, 6500, .2, .7));
    }

    static Som Canario(Acaso a)
    {
        var y = Vazio(2.2);
        double em = 0, passo = .135;
        int n = 0;
        while (em < 1.25)
        {
            double d = Math.Min(.075, passo * .72), alto = 3700 + 28 * n + a.Entre(-50, 50);
            Somar(y, Pio(d, t => Entre(alto, alto * .8, t / d), Arco(d, .009, .025), .16, .04, .12, a), em, .45 + .025 * n + a.Entre(-.05, .05));
            em += passo * a.Entre(.97, 1.03);
            passo = Math.Max(.052, passo * .925);
            n++;
        }
        double f = .42;
        Somar(y, Pio(f, t => (t < .12 ? Entre(2900, 3450, t / .12) : Entre(3450, 2850, (t - .12) / .3)) * (1 + .013 * Math.Sin(Math.Tau * 24 * t)), Arco(f, .03, .18), .16, .04, .1, a), em + .07, .95);
        return new(Longe(y, 6200, .22, .9));
    }

    static Som Rolinha(Acaso a)
    {
        var y = Vazio(2.5);
        // Cada arrulho tem um degrau: um "u" curto que cai no "uu" cheio.
        foreach (double em in new[] { 0, .57, 1.12, 1.71 })
        {
            double d = a.Entre(.37, .42), topo = a.Entre(590, 635), fim = a.Entre(455, 480);
            Somar(y, Pio(d, t => t < .1 ? Entre(500, topo, t / .1) : Entre(topo, fim, (t - .1) / (d - .1)),
                t => Arco(d, .04, .16)(t) * (1 - .45 * Math.Exp(-Math.Pow((t - .115) / .022, 2))), .2, .07, .22, a), em, a.Entre(.82, 1));
        }
        return new(Longe(y, 1500, .25, .7));
    }

    static Som Corruira(Acaso a)
    {
        var y = Vazio(2.4);
        double em = 0;
        // Três motivos de sílabas repetidas, sem pausa entre eles, que descem no fim.
        foreach (var (vezes, d, de, ate) in new[] { (4, .062, 3300.0, 4500.0), (3, .085, 4700.0, 3400.0), (7, .05, 3000.0, 4300.0), (6, .06, 4400.0, 2900.0), (4, .08, 3500.0, 2500.0) })
            for (int i = 0; i < vezes; i++)
            {
                double k = a.Entre(.95, 1.05) * (1 - .012 * i), dd = d * a.Entre(.9, 1.1);
                Somar(y, Pio(dd, t => k * (Entre(de, ate, t / dd) + 260 * Math.Sin(Math.Tau * 1.5 * t / dd)), Arco(dd, .01, .03), .2, .05, .2, a), em, a.Entre(.55, 1) * (em < .2 ? .75 : 1));
                em += dd + a.Entre(.008, .02);
            }
        return new(Longe(y, 5200, .36, 1));
    }

    // --- Insetos ---

    static Som Insetos(Acaso a)
    {
        const double d = 15;
        var y = Vazio(d);
        // Grilo de cri-cri: três ou quatro raspadas por canto, em turnos com pausa.
        var g1 = Vazio(d);
        var tom1 = Vagar(d, 1.2, 3650, 4050, a);
        foreach (var (de, ate) in new[] { (.4, 3.9), (5.6, 8.3), (10.2, 13.6) })
            for (double t = de; t < ate; t += a.Entre(.42, .66))
            {
                int n = a.Um(3, 3, 4);
                double g = Suave((t - de + .5) / 1.2) * Suave((ate - t + .4) / 1.2) * a.Entre(.75, 1), hz = tom1(t) * a.Entre(.99, 1.01);
                for (int i = 0; i < n; i++)
                    Somar(g1, Pio(.03, u => hz * (1.02 - 1.6 * u), Arco(.03, .009, .015), .05, 0, .25, a), t + .044 * i, g * (.65 + .15 * i), true);
            }
        // Grilo de trinado macio, mais grave. Fica bem atrás dos outros, porque quase um tom cansa logo.
        var g2 = Vazio(d);
        var tom2 = Vagar(d, 2.2, 2750, 3150, a);
        foreach (var (de, ate) in new[] { (2.1, 4.4), (8.7, 10.6) })
        {
            double s = ate - de;
            var ritmo = Vagar(s, 1.2, 21, 26, a);
            double fase = 0;
            var pulso = Fazer(s, t => { fase += ritmo(t) / Hz; return Math.Pow(.5 + .5 * Math.Sin(Math.Tau * fase), 1.6); });
            Somar(g2, Vezes(Vezes(Pio(s, t => tom2(de + t), Arco(s, .8, 1), .04, 0, .2, a), pulso), .7), de, 1, true);
        }
        // Cigarras ao longe: uma névoa que incha e esvazia, nunca um tom.
        var onda = Vagar(d, .45, 0, 1, a);
        var zum = Vagar(d, 30, .5, 1, a);
        var cig = Ciclo(Ruido(d, a), x => Vezes(Faixa(Faixa(x, t => 4300 + 500 * onda(t), 3), t => 4500 + 500 * onda(t), 2.5), t => (.12 + onda(t)) * zum(t)));
        // O ar quente do campo segura as pausas.
        var brisa = Vagar(d, .5, .6, 1, a);
        var ar = Ciclo(Rosa(d, a), x => Vezes(Baixa(Alta(x, 180), t => 450 + 300 * brisa(t)), brisa));
        y = Ciclo(Juntar(Em(g1, -8), Em(g2, -18), Em(cig, -9)), x => Sala(Baixa(Baixa(x, 4600), 5000), 14, .35, .9, 3500));
        return new(Juntar(y, Em(ar, -9)));
    }

    // --- Chuva ---

    static Som Chuva(Acaso a)
    {
        const double d = 16;
        var forca = Aguaceiro(d, a);
        double[] Fundo(double de, double ate) => Ciclo(Rosa(d, a), x => Vezes(Baixa(Alta(x, de), ate), forca));
        var meio = Em(Fundo(130, 480), -5);
        double[] e = Vazio(d), r = Vazio(d);
        // Miúdas no chão e no capim.
        foreach (double t in Instantes(d, t => 800 * forca(t), 900, a))
            Pingar(e, r, Grao(a.Entre(1100, 3600), a.Entre(1, 2.2), .001, a.Entre(.008, .022), a), t, 1.1 * Forca(a), 1, a);
        // Médias: um corpo curto e o respingo.
        foreach (double t in Instantes(d, t => 170 * forca(t), 190, a))
        {
            double hz = a.Entre(550, 1500);
            Pingar(e, r, Juntar(Modos(.05, (hz, .5, a.Entre(.02, .045))), Grao(hz * 1.7, 1.1, .001, .02, a)), t, 1.2 * Forca(a), 1, a);
        }
        // Grandes em folhas largas.
        foreach (double t in Instantes(d, t => 34 * forca(t), 38, a))
        {
            double hz = a.Entre(230, 520);
            Pingar(e, r, Juntar(Modos(.12, (hz, .7, a.Entre(.05, .1)), (hz * 1.7, .3, .04)), Vezes(Grao(hz * 3.2, .9, .001, .025, a), .8)), t, 1.25 * Math.Min(1.1, Forca(a)), .25, a);
        }
        double nivel = Math.Sqrt(e.Average(v => v * v));
        double[] Lado(double[] gotas) => Ciclo(Juntar(Vezes(gotas, 1 / nivel), Em(Fundo(480, 2600), -4)), x => Baixa(Baixa(Baixa(x, 4300), 4800), 6000));
        return Lados(meio, Lado(e), Lado(r));
    }

    static Som ChuvaTelhado(Acaso a)
    {
        const double d = 13;
        var forca = Aguaceiro(d, a);
        double[] Fundo(double de, double ate) => Ciclo(Rosa(d, a), x => Vezes(Baixa(Baixa(Alta(x, de), ate), ate), forca));
        var meio = Em(Fundo(130, 420), -5);
        double[] e = Vazio(d), r = Vazio(d), grandes = Vazio(d);
        // Barro em cima, forro de madeira embaixo: o corpo manda e o contato quase some.
        foreach (double t in Instantes(d, t => 360 * forca(t), 400, a))
        {
            double hz = a.Entre(260, 800);
            Pingar(e, r, Juntar(Modos(.12, (hz, .8, a.Entre(.03, .07)), (hz * 1.58, .3, .03)), Vezes(Grao(a.Entre(700, 1200), .9, .0015, .014, a), .9)), t, Forca(a), 1, a);
        }
        foreach (double t in Instantes(d, t => 22 * forca(t), 26, a))
        {
            double hz = a.Entre(160, 290);
            Somar(grandes, Juntar(Modos(.2, (hz, .8, a.Entre(.08, .15)), (hz * 2.76, .35, .06)), Vezes(Grao(900, .9, .0015, .016, a), .8)), t, 1.2 * Math.Min(1.3, Forca(a)), true);
        }
        double nivel = Math.Sqrt(e.Average(v => v * v));
        double[] Lado(double[] gotas) => Ciclo(Juntar(Vezes(Ciclo(gotas, x => Alta(x, 240)), 1 / nivel), Em(Fundo(400, 800), -8)), x => Sala(Baixa(Baixa(x, 1250), 1700), 5, .15, .35, 1500));
        return Lados(Ciclo(Juntar(meio, Vezes(grandes, .75 / nivel)), x => Sala(Baixa(Baixa(x, 1250), 1700), 5, .15, .35, 1500)), Lado(e), Lado(r));
    }

    static Som ChuvaVidro(Acaso a)
    {
        const double d = 13;
        var forca = Aguaceiro(d, a);
        double[] Fundo(double de, double ate) => Ciclo(Rosa(d, a), x => Vezes(Baixa(Alta(x, de), ate), forca));
        var meio = Em(Fundo(150, 450), -4);
        double[] e = Vazio(d), r = Vazio(d);
        // Toque de vidro molhado: dois modos curtos e um contato pequeno.
        foreach (double t in Instantes(d, t => 210 * forca(t), 240, a))
        {
            double hz = a.Entre(1200, 2700);
            Pingar(e, r, Juntar(Modos(.07, (hz, .55, a.Entre(.018, .05)), (hz * a.Entre(1.28, 1.42), .25, .025)), Vezes(Grao(hz, 1.2, .001, .012, a), 1.1)), t, Math.Min(1.4, Forca(a)), 1, a);
        }
        // A placa inteira responde às gotas grandes.
        foreach (double t in Instantes(d, t => 16 * forca(t), 19, a))
        {
            double hz = a.Entre(380, 720);
            Pingar(e, r, Juntar(Modos(.12, (hz, .6, .07), (hz * 2.3, .4, .045)), Vezes(Grao(hz * 3, 1, .001, .018, a), .8)), t, 1.2 * Math.Min(1.2, Forca(a)), .3, a);
        }
        // Água que escorre pela placa.
        double[] ae = Vazio(d), ar = Vazio(d);
        foreach (double t in Instantes(d, _ => 90, 90, a))
        {
            double hz = a.Entre(450, 1150);
            Pingar(ae, ar, Bolha(hz, hz * a.Entre(1.25, 1.9), a.Entre(.025, .06)), t, Forca(a), 1, a);
        }
        double nivel = Math.Sqrt(e.Average(v => v * v)), agua = Math.Sqrt(ae.Average(v => v * v));
        double[] Lado(double[] gotas, double[] escorre) => Ciclo(Juntar(Vezes(gotas, 1 / nivel), Vezes(escorre, Db(-6) / agua), Em(Fundo(450, 1900), -4)),
            x => Sala(Baixa(Baixa(x, 4300), 5200), 6, .14, .4, 3000));
        return Lados(meio, Lado(e, ae), Lado(r, ar));
    }

    // --- Trovão ---

    static double[] Ronco(double d, Func<double, double> env, Func<double, double> corte, Acaso a)
    {
        var rola = Vagar(d, 11, .35, 1.1, a);
        var x = Juntar(Vezes(Marrom(d, a), .8), Vezes(Rosa(d, a), .7));
        // O corpo entre 120 e 400 Hz é o que chega a uma caixa pequena.
        return Vezes(Realce(Baixa(Baixa(Alta(Alta(x, 105), 75), corte), 900), 260, .7, 7), t => env(t) * rola(t));
    }

    static Som Trovao1(Acaso a)
    {
        const double d = 9.4;
        double env(double t)
        {
            double s = 0;
            foreach (var (em, sobe, cai, g) in new[] { (1.0, .5, .6, .7), (3.0, .5, .75, 1.0), (5.1, .6, .8, .68), (7.0, .6, .9, .38) })
                s += g * Math.Exp(-Math.Pow((t - em) / (t < em ? sobe : cai), 2));
            return (s + .1) * Suave(t / .5) * Suave((d - t) / 1.8);
        }
        return new(Sala(Ronco(d, env, t => 520 - 34 * t, a), 25, .3, .55, 900));
    }

    static Som Trovao2(Acaso a)
    {
        const double d = 7.6;
        double pancada(double t) => Suave(t / .05) * Math.Exp(-t / .38);
        double cauda(double t) => (.45 * Math.Exp(-Math.Pow((t - 1.5) / .65, 2)) + .34 * Math.Exp(-Math.Pow((t - 3.1) / .9, 2)) + .16 * Math.Exp(-Math.Pow((t - 4.9) / 1.1, 2))) * Suave((d - t) / 2);
        var golpe = Vezes(Ronco(d, pancada, t => 260 + 900 * Math.Exp(-t / .16), a), 1.25);
        var peito = Vezes(Tom(1.2, t => 85 + 70 * Math.Exp(-t / .09)), t => .22 * Suave(t / .03) * Math.Exp(-t / .22) * Suave((1.2 - t) / .3));
        return new(Sala(Juntar(golpe, Ronco(d, cauda, t => 430 - 25 * t, a), peito), 22, .25, .5, 1200));
    }

    // --- Lago ---

    static Som Lago(Acaso a)
    {
        const double d = 13;
        var calma = Vagar(d, .8, .7, 1.1, a);
        var fundo = Em(Ciclo(Rosa(d, a), x => Vezes(Baixa(Alta(x, 170), 620), calma)), -2);
        var bolhas = Vazio(d);
        foreach (double t in Instantes(d, _ => 9, 9, a))
        {
            double hz = a.Entre(380, 900);
            Somar(bolhas, Bolha(hz, hz * a.Entre(1.3, 1.9), a.Entre(.03, .07)), t, .1 * Forca(a), true);
        }
        var ondas = Vazio(d);
        // Marolas de tamanhos diferentes na beira, algumas em par. A água que volta borbulha mais do que sopra.
        foreach (var (em, g) in new[] { (.4, .8), (1.05, .45), (3.1, 1), (5.2, .5), (5.95, .9), (8.3, .6), (9.9, 1), (10.4, .5), (11.8, .7) })
        {
            double s = a.Entre(.6, 1) + .7 * g, pico = a.Entre(.08, .24), alto = a.Entre(300, 700);
            double env(double t) => t <= 0 || t >= s ? 0 : t < pico ? Suave(t / pico) : Math.Pow(Suave((s - t) / (s - pico)), 1.8);
            var vivo = Vagar(s, 12, .4, 1.1, a);
            Somar(ondas, Vezes(Baixa(Alta(Rosa(s, a), 200), t => 240 + alto * env(t)), t => .6 * env(t) * vivo(t)), em, g, true);
            Somar(ondas, Bolha(a.Entre(150, 230), a.Entre(280, 400), a.Entre(.08, .14)), em + a.Entre(.04, .2), .3 * g, true);
            foreach (double t in Instantes(s, t => 60 * env(t - .06), 60, a))
            {
                double hz = a.Entre(360, 1200);
                Somar(ondas, Bolha(hz, hz * a.Entre(1.3, 2), a.Entre(.025, .08)), em + t, .22 * g * Forca(a), true);
            }
        }
        return new(Ciclo(Juntar(fundo, Vezes(bolhas, 4), Em(ondas, 0)), x => Baixa(x, 2800)));
    }

    // --- Sapos ---

    static Som Sapo1(Acaso a)
    {
        const double d = .42;
        // A garganta pulsa e a boca abre e fecha.
        var fonte = Juntar(Tom(d, t => Entre(118, 96, t / d) + 3 * Math.Sin(60 * t), Forma.Serra), Vezes(Ruido(d, a), .12));
        var pulso = Vagar(d, 40, .55, 1.1, a);
        var y = Juntar(Vezes(Faixa(fonte, t => Entre(430, 620, t / .15) - 160 * Suave((t - .2) / .2), 4.5), 1.0), Vezes(Faixa(fonte, t => Entre(1000, 1250, t / .15), 5), .4));
        return new(Sala(Baixa(Vezes(Alta(Alta(y, 260), 260), t => Arco(d, .03, .2)(t) * pulso(t)), 2200), 9, .16, .4, 2000));
    }

    static Som Sapo2(Acaso a)
    {
        var y = Vazio(.9);
        foreach (var (em, hz, g) in new[] { (0.0, 392.0, .8), (.2, 415.0, 1.0), (.43, 370.0, .85) })
        {
            // Papo cheio de ar: um sopro oco que dobra o tom para cima no ataque.
            var nota = Vezes(Tom(.2, t => hz * (1 - .14 * Math.Exp(-t / .018)), Forma.Triangulo), Golpe(.009, .17));
            var oco = Vezes(Modos(.2, (hz * 2.76, .22, .05), (hz * 1.52, .2, .08)), Golpe(.004, .2));
            var sopro = Vezes(Faixa(Ruido(.05, a), hz * 2, 1.5), t => .5 * Golpe(.005, .04)(t));
            Somar(y, Vezes(Juntar(nota, oco, sopro), t => Suave((.2 - t) / .05)), em + a.Entre(0, .012), g);
        }
        return new(Sala(Baixa(y, 2400), 9, .16, .4, 2000));
    }

    // --- Casa e estufa ---

    static Som Casa(Acaso a)
    {
        const double d = 13;
        var fora = Vagar(d, .6, .25, 1, a);
        var ar = Em(Ciclo(Rosa(d, a), x => Baixa(Baixa(Alta(x, 130), 300), 480)), -3);
        var meio = Em(Ciclo(Rosa(d, a), x => Vezes(Baixa(Faixa(x, t => 210 + 170 * fora(t), .8), 650), fora)), 0);
        double[] Lado() => Em(Ciclo(Rosa(d, a), x => Vezes(Baixa(Baixa(Alta(x, 300), t => 420 + 260 * fora(t)), 900), t => .4 + .6 * fora(t))), -5);
        return Lados(Juntar(ar, meio), Lado(), Lado());
    }

    // Fibra que prende e solta: pequenos impactos na mesma tábua, cada vez mais juntos.
    static double[] Fibra(double hz, double queda, double contato, Acaso a) => Juntar(
        Modos(queda * 1.5, (hz, 1, queda), (hz * 2.76 * a.Entre(.97, 1.03), .42, queda * .5), (hz * 5.4 * a.Entre(.97, 1.03), .16, queda * .28)),
        Vezes(Grao(a.Entre(1300, 2100), .9, .0006, .011, a), contato));

    static Som Estalo1(Acaso a)
    {
        var y = Vazio(.75);
        double em = 0, passo = .052;
        for (int i = 0; i < 9; i++)
        {
            double u = i / 8.0;
            Somar(y, Fibra(a.Entre(300, 330) * (1 + .22 * u), .075, .9, a), em, (.55 + .45 * Math.Sin(Math.PI * Math.Min(1, u + .25))) * a.Entre(.7, 1));
            em += passo * a.Entre(.8, 1.2);
            passo *= .86;
        }
        return new(Sala(Baixa(y, 3800), 4, .16, .28, 2500));
    }

    static Som Estalo2(Acaso a)
    {
        var y = Vazio(.5);
        Somar(y, Fibra(172, .14, 1.3, a), 0);
        Somar(y, Fibra(205, .12, .7, a), .038, .35);
        Somar(y, Fibra(186, .14, .6, a), .135, .22);
        return new(Sala(Baixa(y, 3000), 4, .14, .28, 2200));
    }

    static Som Estufa(Acaso a)
    {
        const double d = 13.5;
        var respira = Vagar(d, .6, .7, 1.05, a);
        var ar = Em(Ciclo(Rosa(d, a), x => Vezes(Baixa(Alta(x, 140), 420), respira)), 0);
        // Ventilação em sol, com dois tons quase iguais e o ar que ela empurra.
        double f1 = Afinar(98, d), f2 = Afinar(98.4, d);
        var ventila = Em(Ciclo(Juntar(Tom(d, f1, Forma.Triangulo), Tom(d, f2, Forma.Triangulo, .3), Vezes(Tom(d, Afinar(196, d)), .35)), x => Vezes(Baixa(x, 400), respira)), -14);
        double[] e = Vazio(d), r = Vazio(d);
        double em = .35;
        // Dez gotas de força parecida. Nenhuma se destaca a ponto de marcar a volta.
        foreach (double pausa in new[] { 1.2, 1.75, .8, 1.5, 1.95, .95, 1.4, 1.1, 1.85, 1.0 })
        {
            double hz = a.Entre(620, 980), k = a.Entre(1.5, 1.9);
            Pingar(e, r, Juntar(Bolha(hz, hz * k, a.Entre(.04, .065)), Vezes(Modos(.08, (hz * 2.9, .3, .05)), .5), Vezes(Grao(1900, 1, .001, .008, a), .35)), em, a.Entre(7, 8.5), .35, a);
            em += pausa;
        }
        double[] Lado(double[] gotas) => Juntar(Em(Ciclo(Rosa(d, a), x => Vezes(Baixa(Alta(x, 420), t => 800 + 500 * respira(t)), respira)), -6), Ciclo(gotas, x => Sala(Baixa(x, 4000), 7, .3, .6, 3000)));
        return Lados(Juntar(ar, ventila), Lado(e), Lado(r));
    }
}
