using System;
using System.Collections.Generic;
using System.Linq;
using static Gearberry.Sonoplastia.Estudio;

namespace Gearberry.Sonoplastia;

// Esteiras, ponte, pórtico, água, colheita e caixas.
public static class Transporte
{
    public static IEnumerable<Peca> Pecas()
    {
        yield return new("esteira", Classe.Maquina, Esteira);
        // Tora, pedra e peça: o mesmo gesto, com corpos de pesos diferentes.
        yield return new("item1", Classe.Toque, a => Item(a, 142, 850, .021));
        yield return new("item2", Classe.Toque, a => Item(a, 171, 1150, .029));
        yield return new("item3", Classe.Toque, a => Item(a, 155, 980, .037));
        yield return new("separador", Classe.Toque, Separador);
        yield return new("ponte", Classe.Maquina, Ponte);
        yield return new("gancho_pega", Classe.Toque, GanchoPega);
        yield return new("gancho_solta", Classe.Toque, GanchoSolta);
        yield return new("portico", Classe.Maquina, Portico);
        yield return new("graos", Classe.Passagem, Graos);
        yield return new("agua_tubo", Classe.Maquina, AguaTubo);
        yield return new("tubo", Classe.Toque, Tubo);
        yield return new("aspersor", Classe.Maquina, Aspersor);
        yield return new("colheita1", Classe.Toque, a => Colheita(a, 3, .030, 480));
        yield return new("colheita2", Classe.Toque, a => Colheita(a, 4, .040, 430));
        yield return new("colheita3", Classe.Toque, a => Colheita(a, 2, .024, 540));
        yield return new("caixa1", Classe.Toque, a => Caixa(a, 118, .028, 4));
        yield return new("caixa2", Classe.Toque, a => Caixa(a, 107, .046, 5));
        yield return new("processador", Classe.Maquina, Processador);
    }

    // --- Peças comuns ---

    // Raspão ou contato: um ruído curto em torno de uma frequência.
    static double[] Grao(Acaso a, double hz, double q, double queda, double ataque = .0005) =>
        Vezes(Faixa(Ruido(ataque + queda, a), hz, q), Golpe(ataque, queda));

    // Bolha: seno que sobe enquanto some.
    static double[] Bolha(double de, double ate, double d)
    {
        double fase = 0;
        var forca = Golpe(.003, d);
        return Fazer(d, t =>
        {
            fase += (de + (ate - de) * t / d) / Hz;
            return Math.Sin(Math.Tau * fase) * forca(t);
        });
    }

    // Baque com o tom que cai um pouco, como massa que cede.
    static double[] Baque(double hz, double d)
    {
        double fase = 0;
        var forca = Golpe(.002, d);
        return Fazer(d, t =>
        {
            fase += hz * (1 + .5 * Math.Exp(-t * 60)) / Hz;
            return Math.Sin(Math.Tau * fase) * forca(t);
        });
    }

    static double[] Madeira(double hz, double queda, double abafo = 1) =>
        Modos(queda * 1.3, (hz, 1, queda), (hz * 2.76, .45 * abafo, queda * .55), (hz * 5.4, .22 * abafo, queda * .3), (hz * 8.93, .1 * abafo, queda * .18));

    // Segura o primeiro pico, para o toque ter corpo sem ficar pontudo.
    static double[] Firme(double[] x, double quanto)
    {
        double pico = x.Max(Math.Abs);
        return Satura(Vezes(x, 1 / pico), quanto);
    }

    static double[] Ferro(double hz, double queda) =>
        Modos(queda * 1.2, (hz, 1, queda), (hz * 1.013, .5, queda * .8), (hz * 1.58, .6, queda * .6), (hz * 2.24, .4, queda * .4), (hz * 2.92, .25, queda * .3), (hz * 3.77, .12, queda * .2));

    // Dois tons quase iguais, sempre com voltas inteiras no ciclo.
    static double[] Motor(double d, double hz, double corte, Acaso a)
    {
        var carga = Vagar(d, .8, .6, 1, a);
        var y = Juntar(Vezes(Tom(d, Afinar(hz, d), Forma.Triangulo), .6), Vezes(Tom(d, Afinar(hz * 1.006, d), Forma.Serra, .3), .35), Vezes(Tom(d, Afinar(hz * 2, d), Forma.Serra, .6), .18));
        return Vezes(Ciclo(y, x => Baixa(Baixa(x, corte), corte * 1.6)), carga);
    }

    // --- Esteira e itens ---

    static Som Esteira(Acaso a)
    {
        const double d = 8;
        var peso = Vagar(d, 1.7, .5, 1, a);
        var cor = Vagar(d, 1.1, 330, 560, a);
        // Borracha: ruído grave que muda de cor devagar.
        var y = Vezes(Ciclo(Rosa(d, a), x => Baixa(Baixa(Alta(x, 110), cor), 900)), t => .36 * peso(t));
        // Roletes: baques fracos, quatro por segundo, com folga para nunca virar compasso.
        for (int i = 0; i < 32; i++)
        {
            double em = i * .25 + a.Entre(-.08, .08), f = a.Entre(.03, .13);
            Somar(y, Baque(a.Entre(120, 175), .11), em, f, true);
            Somar(y, Grao(a, a.Entre(380, 620), 1.2, .1, .022), em, f * 2.6, true);
        }
        // Emenda: dois toques de borracha, a cada passagem por um rolete.
        foreach (double em in new[] { .9, 3.35, 6.2 })
        {
            Somar(y, Grao(a, 1050, 1.4, .04, .005), em, .4, true);
            Somar(y, Madeira(330, .05, .6), em, .13, true);
            Somar(y, Grao(a, 900, 1.4, .04, .005), em + a.Entre(.10, .13), .25, true);
        }
        return new(Ciclo(y, x => Baixa(x, 2400)));
    }

    static Som Item(Acaso a, double hz, double contato, double quique)
    {
        var y = Vazio(.2);
        Somar(y, Baque(hz, .07), 0, .8);
        Somar(y, Madeira(hz * a.Entre(2.1, 2.4), .045, .7), 0, .4);
        Somar(y, Grao(a, contato, .7, .04, .001), 0, 2.6);
        // Um quique pequeno mostra que a peça assentou.
        Somar(y, Baque(hz * 1.15, .06), quique, .3);
        Somar(y, Grao(a, contato * 1.2, .8, .025, .001), quique, .9);
        return new(Baixa(Firme(y, 1.8), 3200));
    }

    static Som Separador(Acaso a)
    {
        var y = Vazio(.36);
        // O pino gira, a palheta varre o ar e bate no batente.
        Somar(y, Grao(a, 1700, 1.2, .018), 0, 1.4);
        Somar(y, Ferro(690, .06), 0, .22);
        Somar(y, Vezes(Faixa(Ruido(.075, a), t => 500 + 9000 * t, 1.2), Arco(.075, .05, .02)), .004, .7);
        Somar(y, Madeira(265, .11), .078, .8);
        Somar(y, Ferro(840, .17), .078, .16);
        Somar(y, Grao(a, 1500, .8, .02), .078, 2.2);
        Somar(y, Madeira(285, .06), .124, .2);
        return new(Baixa(Firme(y, 1.6), 5000));
    }

    // --- Ponte rolante ---

    static Som Ponte(Acaso a)
    {
        const double d = 6;
        var y = Vezes(Ciclo(Motor(d, 98, 800, a), x => Alta(x, 150)), .34);
        // Aço no trilho: um rolar grave e um assobio largo e baixo.
        var peso = Vagar(d, 2.5, .5, 1, a);
        var cor = Vagar(d, 1.3, 700, 1100, a);
        Somar(y, Vezes(Ciclo(Marrom(d, a), x => Baixa(Alta(x, 80), 260)), peso), 0, .45);
        Somar(y, Vezes(Ciclo(Rosa(d, a), x => Faixa(x, cor, 1.1)), peso), 0, .95);
        // Emendas do trilho, com o par de rodas passando logo depois.
        foreach (double em in new[] { .35, 1.5, 2.35, 3.75, 4.8 })
            foreach (double roda in new[] { 0, a.Entre(.085, .1) })
            {
                double f = a.Entre(.6, 1);
                Somar(y, Baque(125, .13), em + roda, .75 * f, true);
                Somar(y, Ferro(a.Entre(505, 530), .22), em + roda, .24 * f, true);
                Somar(y, Grao(a, 1300, .9, .03, .001), em + roda, 1.8 * f, true);
            }
        return new(Ciclo(y, x => Baixa(Sala(x, 14, .3, 1.1, 2500), 3600)));
    }

    static void Corrente(double[] y, Acaso a, double de, double ate, int elos, double forca, double cai)
    {
        for (int i = 0; i < elos; i++)
        {
            double u = (double)i / elos, em = de + (ate - de) * u + a.Entre(0, .012), f = forca * Math.Pow(cai, u) * a.Entre(.6, 1);
            Somar(y, Ferro(a.Entre(1050, 1500), a.Entre(.05, .1)), em, .3 * f);
            Somar(y, Grao(a, a.Entre(1900, 2700), 1.3, .01), em, .7 * f);
        }
    }

    static Som GanchoPega(Acaso a)
    {
        var y = Vazio(.75);
        // Engata.
        Somar(y, Ferro(620, .28), 0, .4);
        Somar(y, Grao(a, 1800, .9, .012), 0, 1);
        Somar(y, Baque(170, .08), 0, .5);
        // Os elos correm e ficam mais firmes.
        Corrente(y, a, .06, .24, 7, .7, 1.8);
        // A corrente estica e a madeira range com o peso.
        Somar(y, Baque(98, .2), .26, .8);
        Somar(y, Madeira(230, .14), .26, .5);
        Somar(y, Ferro(480, .3), .26, .2);
        for (int i = 0; i < 9; i++) Somar(y, Madeira(a.Entre(370, 420), .03, .8), .31 + i * .017 + i * i * .0012, .28 * (1 - i / 11.0));
        return new(Baixa(Sala(y, 9, .12, .3, 2500), 5000));
    }

    static Som GanchoSolta(Acaso a)
    {
        var y = Vazio(.7);
        // O caixote encosta por um canto e depois assenta.
        Somar(y, Baque(92, .2), 0, 1);
        Somar(y, Madeira(215, .15), 0, .6);
        Somar(y, Grao(a, 1300, .8, .018), 0, .9);
        Somar(y, Madeira(248, .1), .042, .4);
        Somar(y, Grao(a, 1600, .8, .012), .042, .4);
        // A corrente afrouxa: elos cada vez mais fracos.
        Corrente(y, a, .11, .42, 9, 1.1, .2);
        return new(Baixa(Sala(y, 9, .12, .3, 2500), 5000));
    }

    // --- Pórtico e grãos ---

    static Som Portico(Acaso a)
    {
        const double d = 6;
        const int Passadas = 16;
        var y = Vezes(Ciclo(Motor(d, 65.4, 480, a), x => Alta(x, 110)), .55);
        var peso = Vagar(d, 1.5, .5, 1, a);
        Somar(y, Vezes(Ciclo(Marrom(d, a), x => Baixa(Alta(x, 80), 240)), peso), 0, .3);
        // As hastes sempre roçam um pouco, mesmo entre as passadas.
        Somar(y, Vezes(Ciclo(Rosa(d, a), x => Faixa(x, 1300, .8)), peso), 0, .16);
        for (int p = 0; p < Passadas; p++)
        {
            double em = p * d / Passadas, forca = a.Entre(.75, 1), sobe = a.Entre(.07, .11), dura = a.Entre(.25, .32), cor = a.Entre(1050, 1500);
            // A pá entra no trigo sempre no mesmo instante da volta.
            Somar(y, Baque(135, .09), em, .28, true);
            Somar(y, Madeira(290, .06, .5), em, .1, true);
            Somar(y, Vezes(Faixa(Rosa(dura, a), t => cor * (1.25 - .9 * t / dura), .9), Arco(dura, sobe, dura - sobe)), em, 1.5 * forca, true);
            // Hastes que dobram, uma a uma.
            int hastes = 16 + (int)(a.Real() * 16);
            for (int i = 0; i < hastes; i++)
            {
                double u = (a.Real() + a.Real()) / 2;
                Somar(y, Grao(a, a.Entre(1100, 2900), 1.8, a.Entre(.008, .025), .002), em + .02 + u * dura, forca * a.Entre(.2, .9), true);
            }
        }
        return new(Ciclo(y, x => Baixa(Baixa(x, 2700), 3300)));
    }

    static Som Graos(Acaso a)
    {
        const double d = 1.5;
        var y = Vazio(d);
        // O monte cresce: no começo o grão bate no metal, no fim bate em grão.
        for (int i = 0; i < 1500; i++)
        {
            double u = (a.Real() + a.Real() * .8) / 1.8, em = .02 + 1.2 * u, f = Math.Pow(a.Real(), 2.5) * 1.3 + .12;
            f *= Suave(u / .22) * Suave((1.05 - u) / .3) + .04;
            Somar(y, Grao(a, a.Entre(1500, 3600), 1.4, a.Entre(.004, .011), .0004), em, f);
            if (a.Sim(.16 * (1 - u))) Somar(y, Ferro(a.Entre(560, 900), .07), em, f * .14);
        }
        // O corpo da massa que escorre.
        Somar(y, Vezes(Faixa(Rosa(1.35, a), t => 750 - 260 * t, .8), Arco(1.35, .3, .6)), 0, .4);
        Somar(y, Vezes(Alta(Baixa(Marrom(1.35, a), 240), 90), Arco(1.35, .35, .6)), 0, .12);
        return new(Baixa(y, 5200));
    }

    // --- Água ---

    static Som AguaTubo(Acaso a)
    {
        const double d = 7;
        var y = Vazio(d);
        // O gorgolejo vem em ondas, sem parar por completo.
        var onda = Vagar(d, 1.6, .45, 1, a);
        for (int i = 0; i < 560; i++)
        {
            double em = a.Entre(0, d), hz = 210 * Math.Pow(4, a.Real()), dur = a.Entre(.04, .1) * Math.Sqrt(400 / hz);
            Somar(y, Bolha(hz, hz * a.Entre(1.25, 1.9), dur), em, onda(em) * (Math.Pow(a.Real(), 2) * .4 + .06), true);
        }
        // Goles maiores, sem ritmo.
        for (int i = 0; i < 11; i++)
        {
            double em = i * d / 11 + a.Entre(-.25, .25), hz = a.Entre(170, 240);
            Somar(y, Bolha(hz, hz * a.Entre(1.5, 1.9), a.Entre(.11, .17)), em, a.Entre(.25, .45), true);
        }
        var fluxo = Vagar(d, 2.2, .6, 1, a);
        Somar(y, Vezes(Ciclo(Rosa(d, a), x => Baixa(Alta(x, 140), 480)), fluxo), 0, .32);
        // A parede de cobre abafa e colore um pouco.
        return new(Ciclo(y, x => Baixa(Baixa(Realce(Realce(x, 390, 3, 4), 910, 4, 3), 1300), 2200)));
    }

    static Som Tubo(Acaso a)
    {
        var y = Vazio(.62);
        const double voo = .3;
        // O sopro sobe enquanto a cápsula se aproxima.
        var sopro = Faixa(Ruido(voo, a), t => 480 + 900 * Suave(t / voo), 1.3);
        Somar(y, Vezes(sopro, t => Suave(t / .008) * (.6 + .4 * t / voo) * Suave((voo - t) / .04)), 0, 1.3);
        // Dobras do tubo flexível.
        for (int i = 0; i < 7; i++) Somar(y, Grao(a, 700 + 60 * i, 2, .014, .002), .03 + i * .036 + a.Entre(-.006, .006), .3);
        // Ploc.
        Somar(y, Bolha(270, 560, .09), voo, .8);
        Somar(y, Baque(150, .12), voo + .004, .5);
        Somar(y, Grao(a, 1100, 1, .015, .001), voo, .5);
        return new(Baixa(Sala(y, 1.2, .12, .12, 2000), 3800));
    }

    static Som Aspersor(Acaso a)
    {
        const double d = 7;
        var forca = Vagar(d, 1.8, .35, 1, a);
        var cor = Vagar(d, .9, 1300, 2100, a);
        var y = Vezes(Ciclo(Rosa(d, a), x => Baixa(Baixa(Alta(x, 350), cor), 3000)), t => .45 * forca(t));
        // Gotas nas folhas: muitas fracas e poucas fortes.
        for (int i = 0; i < 260; i++)
        {
            double em = a.Entre(0, d), f = Math.Pow(a.Real(), 3) * .6 + .05, folha = a.Entre(380, 900);
            Somar(y, Modos(.05, (folha, 1, .035), (folha * 1.9, .4, .02)), em, f * .55, true);
            Somar(y, Grao(a, a.Entre(1200, 2400), 1.4, .014, .0015), em, f * 1.6, true);
            if (a.Sim(.25)) Somar(y, Bolha(folha * 1.2, folha * 2, .04), em + .008, f * .5, true);
        }
        return new(Ciclo(y, x => Baixa(Baixa(x, 2600), 3200)));
    }

    // --- Colheita e caixas ---

    static Som Colheita(Acaso a, int fibras, double solta, double hz)
    {
        var y = Vazio(.3);
        // O talo parte em poucas fibras, a primeira é a mais forte.
        for (int i = 0; i < fibras; i++)
        {
            double em = i == 0 ? 0 : i * .008 + a.Entre(0, .004), f = i == 0 ? 1 : a.Entre(.35, .6);
            Somar(y, Grao(a, a.Entre(1900, 2700), 1, .012, .0003), em, 3 * f);
            Somar(y, Madeira(a.Entre(620, 760), .035), em, .6 * f);
        }
        // O fruto solta: bolha úmida e um corpo macio.
        Somar(y, Bolha(hz, hz * 2.1, .07), solta, .75);
        Somar(y, Bolha(hz * 1.7, hz * 2.9, .035), solta + .022, .25);
        Somar(y, Baque(190, .08), solta, .4);
        // As folhas balançam.
        for (int i = 0; i < 9; i++) Somar(y, Grao(a, a.Entre(1600, 3200), 1.5, .02, .003), solta + .03 + .13 * a.Real(), a.Entre(.08, .24));
        return new(Baixa(y, 5500));
    }

    static Som Caixa(Acaso a, double hz, double canto, int tomates)
    {
        var y = Vazio(.5);
        foreach (var (em, f, k) in new[] { (0.0, 1.0, 1.0), (canto, .55, 1.12) })
        {
            Somar(y, Baque(hz * k, .16), em, f);
            Somar(y, Madeira(hz * 2.1 * k, .13), em, .55 * f);
            Somar(y, Madeira(hz * 3.3 * k, .08), em, .25 * f);
            Somar(y, Grao(a, 1500 * k, .8, .02), em, 2.2 * f);
        }
        // Os tomates se ajeitam lá dentro.
        for (int i = 0; i < tomates; i++)
        {
            double em = canto + .045 + .16 * (i + a.Real() * .8) / tomates, f = (.34 - .045 * i) * a.Entre(.7, 1);
            Somar(y, Baque(a.Entre(200, 290), .06), em, f);
            Somar(y, Grao(a, a.Entre(600, 900), 1.2, .02, .002), em, f * 1.4);
        }
        return new(Baixa(y, 4500));
    }

    // --- Máquina de ração ---

    static Som Processador(Acaso a)
    {
        const double d = 8;
        var y = Vezes(Motor(d, 130.8, 600, a), .085);
        var peso = Vagar(d, 1.4, .5, 1, a);
        Somar(y, Vezes(Ciclo(Rosa(d, a), x => Baixa(Alta(x, 120), 420)), peso), 0, .3);
        // A rosca dá uma volta a cada dois segundos. O latão roça mais em um lado.
        const double volta = 2;
        var rosca = Ciclo(Rosa(d, a), x => Faixa(x, t => 760 + 180 * Math.Sin(Math.Tau * t / volta), 2.5));
        Somar(y, Vezes(rosca, t => Math.Pow(.5 + .5 * Math.Sin(Math.Tau * t / volta), 2) * peso(t)), 0, 1);
        for (int i = 0; i < 16; i++)
            Somar(y, Ferro(a.Entre(610, 690), .12), i * .5 + a.Entre(-.06, .06), a.Entre(.02, .06), true);
        // A fruta desce o tubo aos tombos e vira polpa no fim.
        foreach (double em in new[] { 1.1, 5.35 })
        {
            double t = em;
            for (int i = 0; i < 5; i++)
            {
                Somar(y, Baque(300 - 28 * i, .08), t, .24 + .04 * i, true);
                Somar(y, Grao(a, 650, 1.2, .035, .007), t, .3, true);
                t += a.Entre(.13, .2);
            }
            for (int i = 0; i < 8; i++) Somar(y, Bolha(a.Entre(260, 420), a.Entre(480, 700), a.Entre(.04, .07)), t + .05 + a.Entre(0, .6), a.Entre(.08, .24), true);
        }
        return new(Ciclo(y, x => Baixa(Sala(x, 1.5, .12, .2, 2200), 2600)));
    }
}
