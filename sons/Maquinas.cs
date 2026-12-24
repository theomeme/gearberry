using System;
using System.Collections.Generic;
using System.Linq;
using static Gearberry.Sonoplastia.Estudio;

namespace Gearberry.Sonoplastia;

public static class Maquinas
{
    // Todos os ciclos duram um número par de segundos. Assim estas frequências fecham em voltas
    // inteiras e são idênticas em todas as máquinas: juntas, formam dó e sol sem bater.
    const double Do2 = 65.5, Sol2 = 98, Do3 = 131, Sol3 = 196, Do4 = 262, Sol4 = 392;

    public static IEnumerable<Peca> Pecas()
    {
        yield return new("bomba", Classe.Maquina, Bomba);
        yield return new("cozinha", Classe.Maquina, Cozinha);
        yield return new("oficina", Classe.Maquina, Oficina);
        yield return new("serraria", Classe.Maquina, Serraria);
        yield return new("pedreira", Classe.Maquina, Pedreira);
        yield return new("perfuratriz", Classe.Maquina, Perfuratriz);
        yield return new("draga", Classe.Maquina, Draga);
        yield return new("forno", Classe.Maquina, Forno);
        yield return new("padaria", Classe.Maquina, Padaria);
        yield return new("montadora", Classe.Maquina, Montadora);
        yield return new("torre", Classe.Maquina, Torre);
        yield return new("moinho", Classe.Maquina, Moinho);
        for (int i = 1; i <= 3; i++)
        {
            int k = i;
            yield return new("batida" + k, Classe.Toque, a => Batida(a, k));
            yield return new("balde" + k, Classe.Toque, a => Balde(a, k));
            yield return new("prensa" + k, Classe.Toque, a => Prensa(a, k));
            yield return new("pa" + k, Classe.Passagem, a => Pa(a, k));
            yield return new("lote" + k, Classe.Toque, a => Lote(a, k));
        }
        yield return new("encomenda", Classe.Toque, Encomenda);
    }

    // --- Auxiliares ---

    // Leva uma camada a um valor eficaz em dB, para a mistura dos ciclos ficar explícita.
    static double[] Nivel(double[] x, double db) => Vezes(x, Db(db) / Math.Sqrt(x.Average(v => v * v) + 1e-20));
    // O mesmo pelo pico, para os toques.
    static double[] Pico(double[] x, double pico) => Vezes(x, pico / (x.Max(Math.Abs) + 1e-12));

    // Filtro de quarta ordem, para o arquivo caber em uma taxa menor.
    static double[] Fecha(double[] x, double hz) => Ciclo(x, v => Baixa(Baixa(v, hz, .54), hz, 1.31));
    static double[] Fecho(double[] x, double hz) => Baixa(Baixa(x, hz, .54), hz, 1.31);

    // Arredonda só os picos raros, para um estalo não abaixar o ciclo inteiro.
    static double[] Doma(double[] x, double folga = 5.5) => Array.ConvertAll(Nivel(x, 0), v => folga * Math.Tanh(v / folga));

    // Ruído de faixa em ciclo, com força que varia.
    static double[] Sopro(double d, double de, double ate, Acaso a, Func<double, double> forca) =>
        Vezes(Ciclo(Rosa(d, a), x => Baixa(Alta(x, de), ate)), forca);

    // Motor pequeno: dois tons quase iguais, filtro que abre com a carga e rolamento.
    static double[] Motor(double d, double hz, Forma forma, double corte, Func<double, double> carga, Acaso a, double rolamento = -14)
    {
        var tons = Juntar(Tom(d, hz, forma), Vezes(Tom(d, hz + .5, forma, .3), .45), Vezes(Tom(d, 2 * hz, Forma.Seno, .1), .3));
        tons = Ciclo(tons, x => Baixa(Baixa(x, t => corte * (.7 + .5 * carga(t % d))), 2.2 * corte));
        var giro = Sopro(d, hz, 4 * hz, a, t => 1 + .3 * Math.Sin(Math.Tau * 4 * t));
        return Vezes(Juntar(Nivel(tons, 0), Nivel(giro, rolamento)), t => .7 + .4 * carga(t));
    }

    // Bolha: seno que sobe e some.
    static double[] Bolha(double de, double ate, double dura) =>
        Vezes(Tom(dura, t => de + (ate - de) * Math.Pow(t / dura, 1.5)), t => Math.Pow(Math.Sin(Math.PI * Math.Pow(t / dura, .55)), 1.4));

    // Grão de ruído. O q diz se é areia (baixo) ou pedrinha (alto).
    static double[] Grao(double hz, double q, double queda, Acaso a, double ataque = .0008) =>
        Vezes(Faixa(Ruido(queda + ataque, a), hz, q), Golpe(ataque, queda));

    // Pedrinha: dois modos curtos e um contato de areia.
    static double[] Seixo(double hz, Acaso a) => Juntar(
        Modos(.06, (hz, 1, a.Entre(.018, .04)), (hz * a.Entre(1.5, 1.9), .45, .018)), Vezes(Grao(hz * 1.4, 1, .008, a), .8));

    // Madeira batida de leve.
    static double[] Toc(double hz, double queda, double contato, Acaso a) => Juntar(
        Modos(queda * 1.6, (hz, 1, queda), (hz * 2.76, .4, queda * .5), (hz * 5.4, .14, queda * .25)),
        Vezes(Grao(Math.Min(2600, hz * 5), .8, .012, a), contato));

    // Eventos em instantes sorteados: muitos fracos e poucos fortes.
    static void Semear(double[] y, double porSegundo, Acaso a, Func<double, double> chance, Func<double, double[]> faz, double raro = 2.2)
    {
        double d = (double)y.Length / Hz;
        for (int i = 0; i < d * porSegundo; i++)
        {
            double t = a.Entre(0, d), forca = .08 + .92 * Math.Pow(a.Real(), raro);
            if (a.Sim(chance(t))) Somar(y, faz(t), t, forca, true);
        }
    }

    // Morro suave entre dois instantes de um ciclo.
    static double Morro(double t, double de, double ate, double sobe, double desce) =>
        t <= de || t >= ate ? 0 : Suave((t - de) / sobe) * Suave((ate - t) / desce);

    static double[] Saida(double[] x, double segundos)
    {
        double d = (double)x.Length / Hz;
        return Vezes(x, t => Suave((d - t) / segundos));
    }

    // --- Ciclos ---

    static Som Bomba(Acaso a)
    {
        const double d = 4;
        // A carga sobe junto com cada empurrão de água.
        double Carga(double t) { double u = t % 1; return .1 + .9 * Suave(u / .1) * Suave((1 - u) / .75); }
        var motor = Motor(d, Do3, Forma.Triangulo, 520, Carga, a, -16);
        var agua = Vazio(d);
        for (int i = 0; i < 4; i++)
        {
            double meio = a.Entre(850, 1050), dura = a.Entre(.5, .6);
            var chua = Vezes(Faixa(Rosa(dura, a), t => 380 + meio * Math.Sin(Math.PI * Math.Pow(t / dura, .6)), .9),
                t => Suave(t / .05) * Math.Pow(1 - t / dura, 1.7));
            Somar(agua, Pico(chua, 1), i, a.Entre(.88, 1), true);
            for (int k = 0; k < 26; k++)
            {
                double hz = a.Entre(320, 900);
                Somar(agua, Bolha(hz, hz * a.Entre(1.3, 2), a.Entre(.025, .06)), i + .03 + .6 * Math.Pow(a.Real(), 1.4), a.Entre(.05, .24), true);
            }
        }
        // Fio de água que sobra no cano entre as voltas.
        var cano = Vazio(d);
        Semear(cano, 16, a, _ => 1, _ => { double hz = a.Entre(420, 1000); return Bolha(hz, hz * 1.5, a.Entre(.02, .045)); });
        var raios = Vazio(d);
        for (int i = 0; i < 12; i++)
            Somar(raios, Modos(.12, (587, 1, .09), (928, .5, .06), (1315, .3, .04)), i / 3.0 + .16 + a.Entre(-.008, .008), a.Entre(.4, 1), true);
        return new(Fecha(Juntar(Nivel(motor, -25), Nivel(agua, -20.5), Nivel(cano, -30), Nivel(raios, -37)), 3400));
    }

    static Som Cozinha(Acaso a)
    {
        const double d = 6;
        var fervura = Vagar(d, 1.6, .35, 1, a);
        var caldo = Vazio(d);
        Semear(caldo, 40, a, fervura, _ => { double hz = a.Entre(230, 620); return Bolha(hz, hz * a.Entre(1.25, 1.8), a.Entre(.03, .07)); }, 1.6);
        // Bolhas gordas de caldo grosso, que estouram com um ploc.
        Semear(caldo, 4, a, fervura, _ =>
        {
            double hz = a.Entre(130, 210);
            var b = Vazio(.16);
            Somar(b, Bolha(hz, hz * 2.1, a.Entre(.09, .13)), 0, 1.5);
            Somar(b, Grao(700, 1.2, .02, a, .002), .085, .8);
            return b;
        }, 1);
        var fogo = Vezes(Ciclo(Marrom(d, a), x => Baixa(x, 380)), Vagar(d, 3, .5, 1, a));
        // A colher raspa duas vezes, em trechos diferentes, e toca a borda uma vez.
        var colher = Vazio(d);
        foreach (var (em, dura, hz) in new[] { (.9, .75, 900.0), (3.7, .55, 1080.0) })
        {
            var aspero = Vagar(dura, 38, .15, 1, a);
            var raspa = Vezes(Faixa(Rosa(dura, a), t => hz * (1 + .35 * Math.Sin(Math.PI * t / dura)), 1.8), t => aspero(t) * Arco(dura, .2, .3)(t));
            Somar(colher, Pico(raspa, 1), em, 1, true);
            Somar(colher, Pico(Ciclo(raspa, x => Juntar(Faixa(x, 588, 22), Faixa(x, 930, 25))), .45), em, 1, true);
        }
        Somar(colher, Toc(330, .1, .2, a), 4.55, .55, true);
        Somar(colher, Modos(.5, (588, .3, .4), (930, .16, .3), (1318, .1, .2)), 4.55, .55, true);
        var gira = Motor(d, Sol2, Forma.Triangulo, 260, Vagar(d, .7, .3, .8, a), a, -10);
        return new(Fecha(Juntar(Nivel(caldo, -21), Nivel(fogo, -27), Nivel(colher, -28), Nivel(gira, -29)), 3300));
    }

    static Som Oficina(Acaso a)
    {
        const double d = 6;
        // Cada engrenagem tem o próprio latão. O corpo de madeira da mesa segura o agudo.
        double[] latao = [1180, 1340, 1570, 1760, 2090];
        var toques = Vazio(d);
        void Dente(double em, int k, double forca)
        {
            double hz = latao[k] * a.Entre(.985, 1.015);
            Somar(toques, Juntar(Modos(.09, (hz, .5, .06), (hz * 1.58, .25, .035), (hz * 2.24, .1, .02)), Vezes(Toc(300 + 28 * k, .06, .12, a), .5)), em, forca, true);
        }
        // Dois trens de engrenagens com andamento irregular e faltas.
        for (double t = 0; t < d - .06; t += a.Entre(.11, .21)) if (a.Sim(.85)) Dente(t, a.Um(0, 1, 2), a.Entre(.3, .85));
        for (double t = .07; t < d - .1; t += a.Entre(.3, .62)) Dente(t, a.Um(3, 4), a.Entre(.15, .5));
        // Uma mola que recebe corda, em dentes que aceleram.
        double em = 2.35, passo = .075;
        for (int i = 0; i < 9; i++) { Dente(em, 2 + i % 2, .22 + .04 * i); em += passo; passo *= .9; }
        // Uma peça se encaixa e a mesa responde.
        Somar(toques, Toc(210, .12, .2, a), 4.62, 1, true);
        Somar(toques, Modos(.5, (Nota(19), .16, .4), (Nota(19) + 2.5, .1, .35), (Nota(19) * 1.58, .05, .2)), 4.64, 1, true);
        var motor = Motor(d, Sol3, Forma.Triangulo, 480, Vagar(d, 1, .2, .9, a), a, -13);
        return new(Fecha(Juntar(Doma(Nivel(toques, 0), 4.2), Nivel(motor, -2.5)), 3900));
    }

    static Som Serraria(Acaso a)
    {
        const double d = 8;
        // Duas toras por ciclo, de tamanhos diferentes. O disco perde meio por cento de giro no corte.
        double Corte(double t) => Morro(t, .3, 4.1, 1.3, 1.5) + .75 * Morro(t, 4.7, 7.7, .9, 1.4);
        double Giro(double t) => 1 - .005 * Corte(t);
        double media = Enumerable.Range(0, 8000).Average(i => Giro(i * d / 8000));
        double Certo(double hz) => Afinar(hz, d) / media;
        var disco = Juntar(Tom(d, t => Certo(Sol3) * Giro(t), Forma.Triangulo), Vezes(Tom(d, t => Certo(Sol3 + .5) * Giro(t), Forma.Triangulo, .4), .5),
            Vezes(Tom(d, t => Certo(Sol2) * Giro(t), Forma.Triangulo, .2), .7), Vezes(Tom(d, t => Certo(Sol4) * Giro(t), Forma.Seno, .1), .22));
        var ar = Vagar(d, 2.5, .75, 1, a);
        disco = Vezes(Ciclo(disco, x => Baixa(x, 700)), t => ar(t) * (.75 + .25 * Corte(t)));
        // O corte: serragem em faixa média, com a fibra da madeira passando pelos dentes.
        var fibra = Vagar(d, 28, .4, 1, a);
        var nos = Vagar(d, 3, .6, 1, a);
        var corte = Ciclo(Rosa(d, a), x => Baixa(Faixa(x, t => 480 + 420 * Corte(t % d) * nos(t), .75), 1500));
        corte = Vezes(corte, t => Corte(t) * fibra(t) * nos(t));
        var lascas = Vazio(d);
        Semear(lascas, 60, a, t => Corte(t), _ => Toc(a.Entre(260, 620), a.Entre(.015, .035), .25, a));
        var vento = Sopro(d, 150, 600, a, Vagar(d, 2, .6, 1, a));
        return new(Fecha(Juntar(Nivel(disco, -23), Nivel(corte, -20.5), Nivel(lascas, -26), Nivel(vento, -31)), 1900));
    }

    static Som Pedreira(Acaso a)
    {
        const double d = 6;
        var carga = Vagar(d, 1.2, .2, .9, a);
        var motor = Motor(d, Do2, Forma.Serra, 330, carga, a, -10);
        // Pequenos deslizamentos, cada um com pedras que perdem força.
        var pedras = Vazio(d);
        foreach (var (em, n, dura) in new[] { (.35, 16, .7), (1.75, 9, .4), (2.9, 22, .95), (4.65, 12, .55) })
            for (int i = 0; i < n; i++)
            {
                double u = Math.Pow(a.Real(), 1.5), hz = a.Entre(480, 1500);
                double t = em + dura * u, f = (1 - .75 * u) * a.Entre(.25, 1);
                // Cada pedra quica uma ou duas vezes.
                for (int q = 0; q < 3; q++) { Somar(pedras, Seixo(hz, a), t, f, true); t += a.Entre(.035, .08) * (1 - .25 * q); f *= .45; }
            }
        Semear(pedras, 5, a, _ => 1, _ => Seixo(a.Entre(600, 1700), a));
        var chao = Vezes(Ciclo(Marrom(d, a), x => Baixa(x, 300)), Vagar(d, 2, .4, 1, a));
        return new(Fecha(Doma(Juntar(Nivel(motor, -21), Nivel(pedras, -23), Nivel(chao, -28))), 3300));
    }

    static Som Perfuratriz(Acaso a)
    {
        const double d = 6, volta = 1.2;
        // Cada volta morde com força própria.
        double[] forca = [1, .82, .95, .74, .9];
        double Mordida(double t)
        {
            t %= d;
            double u = t % volta / volta;
            return forca[(int)(t / volta) % 5] * Math.Pow(Math.Sin(Math.PI * Math.Pow(u, .8)), 1.6);
        }
        var motor = Motor(d, Do2, Forma.Serra, 360, t => .2 + .7 * Mordida(t), a, -12);
        var moagem = Vazio(d);
        Semear(moagem, 190, a, t => .12 + .88 * Mordida(t), t => Grao(a.Entre(330, 800) + 500 * Mordida(t), a.Entre(1.5, 5), a.Entre(.012, .04), a), 1.8);
        // A rocha geme por baixo, na nota do sol.
        var rocha = Vezes(Ciclo(Rosa(d, a), x => Juntar(Faixa(x, Sol3, 5), Vezes(Faixa(x, 330, 2), .8))), t => .12 + Mordida(t));
        // Minério que raspa no latão da rosca.
        var minerio = Vazio(d);
        Semear(minerio, 7, a, Mordida, _ => { double hz = a.Entre(1150, 1700); return Modos(.12, (hz, 1, .09), (hz * 1.58, .4, .05)); }, 1.5);
        return new(Fecha(Doma(Juntar(Nivel(motor, -23), Nivel(moagem, -21), Nivel(rocha, -24), Nivel(minerio, -36))), 2900));
    }

    static Som Draga(Acaso a)
    {
        const double d = 6;
        var balanco = Vagar(d, .8, .2, .9, a);
        var motor = Motor(d, Sol2, Forma.Triangulo, 420, balanco, a, -9);
        // A areia escorre em ondas sem compasso.
        double Onda(double t) => .12 + Morro(t, .2, 1.9, .35, 1.2) + .7 * Morro(t, 2.3, 3.6, .25, .9) + .9 * Morro(t, 4, 5.9, .5, 1.2);
        var fino = Vagar(d, 14, .6, 1, a);
        var areia = Vezes(Ciclo(Rosa(d, a), x => Baixa(Alta(x, 1100), t => 1900 + 1300 * Onda(t % d))), t => Onda(t) * fino(t));
        var graos = Vazio(d);
        Semear(graos, 260, a, t => Math.Min(1, Onda(t)), _ => Grao(a.Entre(1200, 3000), a.Entre(1, 3), a.Entre(.004, .012), a));
        // Eixo de madeira molhada, bem baixo.
        var eixo = Vazio(d);
        foreach (double em in new[] { 1.15, 3.85 }) Somar(eixo, Toc(185, .12, .1, a), em, a.Entre(.7, 1), true);
        return new(Fecha(Juntar(Nivel(motor, -20), Nivel(areia, -26), Nivel(graos, -27), Nivel(eixo, -34)), 3500));
    }

    static Som Forno(Acaso a)
    {
        const double d = 8;
        var chama = Vagar(d, 4, .3, 1, a);
        var folego = Vagar(d, .9, .6, 1, a);
        var fogo = Ciclo(Marrom(d, a), x => Baixa(x, t => 170 + 260 * chama(t) * folego(t)));
        fogo = Vezes(fogo, t => chama(t) * folego(t));
        // A chaminé ressoa em dó e sol.
        var chamine = Vezes(Ciclo(Rosa(d, a), x => Juntar(Faixa(x, Do3, 5), Vezes(Faixa(x, Sol3, 6), .7), Vezes(Faixa(x, Do4, 6), .35))), t => folego(t) * chama(t + .12));
        var metal = Vazio(d);
        var fervura = Vagar(d, 1.1, 0, 1, a);
        Semear(metal, 9, a, fervura, _ => { double hz = a.Entre(150, 330); return Bolha(hz, hz * a.Entre(1.3, 1.7), a.Entre(.07, .14)); }, 1.3);
        var estalos = Vazio(d);
        foreach (double em in new[] { .55, 1.62, 1.75, 3.1, 4.38, 5.05, 5.13, 6.4, 7.28 }) Somar(estalos, Estalo(a.Entre(650, 1300), a), em, a.Entre(.4, 1), true);
        return new(Fecha(Juntar(Nivel(fogo, -21), Nivel(chamine, -22.5), Nivel(metal, -23), Nivel(estalos, -32)), 2900));
    }

    // Lenha que estala: contato de 1 a 4 ms e um resto de madeira oca.
    static double[] Estalo(double hz, Acaso a) => Juntar(
        Vezes(Grao(hz * 1.8, .7, a.Entre(.004, .012), a, .0004), 1.6), Modos(.06, (hz * .5, .5, .045), (hz, .4, .025)));

    static Som Padaria(Acaso a)
    {
        const double d = 8;
        var chama = Vagar(d, 5, .25, 1, a);
        var fogo = Vezes(Ciclo(Marrom(d, a), x => Baixa(Alta(x, 150), t => 380 + 380 * chama(t))), chama);
        // O barro ressoa mais alto que a chaminé do forno.
        var barro = Vezes(Ciclo(Rosa(d, a), x => Juntar(Faixa(x, Do4, 4), Vezes(Faixa(x, Sol4, 4), .8))), t => chama(t + .1));
        var brasa = Sopro(d, 600, 1500, a, Vagar(d, 1, .3, 1, a));
        // Estalinhos em cachos, como brasa de verdade.
        var estalos = Vazio(d);
        var cacho = Vagar(d, 2, -.35, 1, a);
        Semear(estalos, 26, a, cacho, _ => Vezes(Estalo(a.Entre(1100, 2300), a), .7), 2.6);
        foreach (double em in new[] { 1.3, 4.1, 6.55 }) Somar(estalos, Estalo(a.Entre(700, 950), a), em, a.Entre(.6, .85), true);
        return new(Fecha(Doma(Juntar(Nivel(fogo, -23), Nivel(barro, -24.5), Nivel(brasa, -31), Nivel(estalos, -25.5))), 4000));
    }

    static Som Montadora(Acaso a)
    {
        const double d = 6;
        var motor = Motor(d, Do3, Forma.Serra, 430, Vagar(d, 1.3, .25, .9, a), a, -12);
        // A correia de couro dá oito voltas no ciclo. A emenda dela bate de leve na polia.
        var correia = Vazio(d);
        for (int i = 0; i < 8; i++)
        {
            double em = i * .75 + a.Entre(-.02, .02) + .2;
            Somar(correia, Juntar(Vezes(Modos(.12, (Do4, .6, .08), (430, .3, .05)), t => Suave(t / .01)), Vezes(Grao(800, .8, .05, a, .012), .9)), em, a.Entre(.3, 1), true);
            Somar(correia, Vezes(Grao(700, .8, .04, a, .01), .5), em + .19, a.Entre(.4, 1), true);
        }
        var couro = Sopro(d, 500, 1300, a, t => .55 + .45 * Math.Sin(Math.Tau * t / .75));
        var folga = Vagar(d, 9, .5, 1, a);
        return new(Fecha(Doma(Juntar(Nivel(motor, -21), Nivel(correia, -28), Nivel(Vezes(couro, folga), -28))), 2600));
    }

    static Som Torre(Acaso a)
    {
        const double d = 10;
        var fluxo = Vagar(d, 1.3, .1, 1, a);
        var fio = Vazio(d);
        Semear(fio, 62, a, fluxo, _ => { double hz = 520 * Math.Pow(3.2, a.Real()); return Bolha(hz, hz * a.Entre(1.15, 1.6), a.Entre(.014, .04)); }, 3);
        // De vez em quando uma gota maior desce os quatro andares, cada um mais grave.
        var gotas = Vazio(d);
        foreach (double em in new[] { .8, 4.3, 7.1 })
            for (int k = 0; k < 4; k++)
            {
                double hz = new[] { 1175.0, 988, 784, 587 }[k] * a.Entre(.97, 1.03), t = em + k * .34 + a.Entre(-.06, .06);
                Somar(gotas, Bolha(hz * .75, hz * 1.35, a.Entre(.05, .075)), t, a.Entre(.5, 1), true);
                Somar(gotas, Modos(.15, (hz * 2.02, .08, .12)), t + .02, a.Entre(.5, 1), true);
            }
        var lamina = Sopro(d, 450, 1500, a, t => .5 + .5 * fluxo(t + .1));
        var brilho = Vagar(d, .5, .6, 1, a);
        var lampadas = Vezes(Juntar(Tom(d, Sol3), Vezes(Tom(d, Sol3 + .3), .5), Vezes(Tom(d, Do3), .7), Vezes(Tom(d, Sol4), .15)), brilho);
        return new(Fecha(Ciclo(Juntar(Nivel(fio, -23), Nivel(gotas, -25), Nivel(lamina, -25), Nivel(lampadas, -36)), x => Sala(x, 2.2, .14, .35, 3000)), 3500));
    }

    static Som Moinho(Acaso a)
    {
        const double d = 8, giro = 2;
        // A mó não é redonda por inteiro: pesa mais em um lado a cada volta.
        var falha = Vagar(d, 5, .6, 1, a);
        double Peso(double t) => (.62 + .38 * Math.Sin(Math.Tau * t / giro)) * falha(t);
        var pedra = Vezes(Ciclo(Marrom(d, a), x => Juntar(Baixa(x, 330), Vezes(Faixa(x, Sol2, 4), 1.2), Vezes(Faixa(x, Sol3, 4), 1.2))), Peso);
        var arrasto = Vezes(Ciclo(Rosa(d, a), x => Faixa(x, t => 420 + 160 * Peso(t % d), 1.1)), Peso);
        var trigo = Vazio(d);
        Semear(trigo, 170, a, t => .25 + .75 * Peso(t), _ => Grao(a.Entre(850, 2300), a.Entre(1.2, 4), a.Entre(.005, .016), a), 2.6);
        // Dentes de madeira, quase dois por segundo, sem dois toques iguais.
        var dentes = Vazio(d);
        for (int i = 0; i < 16; i++)
            Somar(dentes, Toc((i % 2 == 0 ? 262 : 294) * a.Entre(.98, 1.02), a.Entre(.09, .13), .14, a), .22 + i * .5 + a.Entre(-.03, .03), a.Entre(.5, 1), true);
        return new(Fecha(Ciclo(Juntar(Nivel(pedra, -20.5), Nivel(arrasto, -25), Nivel(trigo, -25), Nivel(dentes, -25.5)), x => Sala(x, 3, .16, .3, 2500)), 2900));
    }

    // --- Golpes e avisos ---

    // Baque grave cujo tom cai.
    static double[] Baque(double dura, double de, double ate, double queda) =>
        Vezes(Tom(dura, t => ate + (de - ate) * Math.Exp(-t / .022)), Golpe(.002, queda));

    static Som Batida(Acaso a, int k)
    {
        var y = Vazio(.6);
        double corpo = new[] { 78, 72, 84 }[k - 1];
        Somar(y, Baque(.32, corpo * 2.1, corpo, a.Entre(.17, .21)), 0, .8);
        // Ferro abafado pelo peso do pilão.
        double ferro = a.Entre(290, 340);
        Somar(y, Modos(.2, (ferro, .45, .13), (ferro * 1.58, .3, .09), (ferro * 2.24, .2, .06)), 0);
        for (int i = 0; i < 7; i++) Somar(y, Grao(a.Entre(700, 2200), 1, a.Entre(.012, .03), a), i == 0 ? 0 : a.Entre(0, .014), a.Entre(1.1, 1.8));
        // As lascas caem depois.
        for (int i = 0; i < 8 + k; i++)
        {
            double u = Math.Pow(a.Real(), 1.3);
            Somar(y, Seixo(a.Entre(850, 2100), a), .07 + .36 * u, a.Entre(.12, .34) * (1 - .6 * u));
        }
        return new(Fecho(Satura(y, 1.2), 5200));
    }

    static Som Balde(Acaso a, int k)
    {
        var y = Vazio(.5);
        // Morde a areia.
        Somar(y, Pico(Vezes(Faixa(Ruido(.12, a), t => 1500 - 5500 * t, .8), Golpe(.004, a.Entre(.09, .12))), .8), 0);
        Somar(y, Baque(.16, 210, 118, .13), 0, .5);
        double latao = new[] { 392, 440, 349 }[k - 1];
        Somar(y, Modos(.25, (latao, .3, .16), (latao * 1.58, .2, .11), (latao * 2.24, .1, .07), (latao * 2.92, .05, .05)), .004);
        // Despeja: grãos que rareiam.
        double onde = a.Entre(.1, .13);
        for (int i = 0; i < 110; i++)
        {
            double u = Math.Pow(a.Real(), 1.5);
            Somar(y, Grao(a.Entre(1200, 3400), a.Entre(1, 2.5), a.Entre(.005, .014), a), onde + .27 * u, a.Entre(.15, .75) * (1 - .75 * u));
        }
        return new(Fecho(y, 5500));
    }

    static Som Prensa(Acaso a, int k)
    {
        var y = Vazio(.55);
        const double carimbo = .035;
        // O sopro desce de tom até o carimbo e escapa depois.
        Somar(y, Pico(Vezes(Faixa(Ruido(.07, a), t => 1900 - 14000 * t, .8), Arco(.07, .006, .03)), .34), 0);
        Somar(y, Baque(.26, 200, new[] { 98, 92, 104 }[k - 1], a.Entre(.15, .19)), carimbo, .8);
        double latao = new[] { 523, 494, 560 }[k - 1];
        Somar(y, Modos(.35, (latao, .34, .22), (latao * 1.58, .26, .15), (latao * 2.24, .18, .1), (latao * 2.92, .09, .06)), carimbo);
        Somar(y, Grao(1500, .8, .018, a), carimbo, 1.6);
        double fuga = a.Entre(.2, .26);
        Somar(y, Pico(Vezes(Faixa(Ruido(fuga, a), t => 2300 - 3500 * t, .7), Arco(fuga, .03, fuga - .04)), .16), carimbo + a.Entre(.05, .08));
        return new(Fecho(y, 5500));
    }

    static Som Pa(Acaso a, int k)
    {
        double d = new[] { 1.15, 1.05, 1.25 }[k - 1], meio = d * a.Entre(.42, .48);
        double Perto(double t) => t < meio ? Suave(t / meio) : Suave((d - t) / (d - meio));
        var sopro = Vezes(Baixa(Alta(Rosa(d, a), 70), t => 130 + 430 * Math.Pow(Perto(t), 1.5)), t => Math.Pow(Perto(t), 1.6));
        // O pano treme um pouco depois de passar.
        var treme = Vagar(d, 15, .2, 1, a);
        var pano = Vezes(Faixa(Rosa(d, a), 620, .8), t => treme(t) * Math.Pow(Perto(t - .07), 3));
        var y = Juntar(Pico(sopro, 1), Pico(pano, .5));
        if (k == 3)
        {
            // Rangido do eixo: a madeira prende e solta, e o passo dos estalos cai no fim.
            double t = meio + .04;
            for (int i = 0; i < 20; i++)
            {
                double u = i / 19.0;
                Somar(y, Modos(.05, (620, .7, .035), (1090, 1, .025), (1720, .5, .015)), t, .42 * Math.Sin(Math.PI * (u * .92 + .04)));
                t += (.0125 + .009 * u * u) * a.Entre(.9, 1.1);
            }
        }
        return new(Fecho(y, 3500));
    }

    static Som Lote(Acaso a, int k)
    {
        var y = Vazio(.5);
        // Trava, item na bandeja e a nota de uma lâmina pequena de madeira e latão.
        Somar(y, Toc(a.Entre(330, 380), .05, .3, a), 0, .5);
        double cai = a.Entre(.045, .06);
        Somar(y, Toc(a.Entre(185, 215), .09, .25, a), cai, .75);
        Somar(y, Toc(a.Entre(230, 260), .05, .1, a), cai + a.Entre(.055, .075), .22);
        double hz = Nota(new[] { 12, 16, 19 }[k - 1]);
        Somar(y, Vezes(Modos(.42, (hz, .5, .34), (hz + 2.5, .16, .3), (hz * 2.76, .07, .1), (hz * .5, .12, .16)), t => Suave(t / .003)), cai + .008);
        return new(Fecho(Saida(y, .1), 3400));
    }

    static Som Encomenda(Acaso a)
    {
        const double d = 1.35;
        var y = Vazio(d);
        // A caixa desliza sobre a madeira.
        var tabuas = Vagar(.36, 42, .25, 1, a);
        Somar(y, Pico(Vezes(Faixa(Rosa(.36, a), t => 520 + 900 * t, .9), t => tabuas(t) * Suave(t / .01) * Suave((.36 - t) / .08)), .7), 0);
        Somar(y, Toc(240, .06, .2, a), 0, .22);
        // Assenta em dois cantos.
        Somar(y, Baque(.25, 170, 88, .2), .35, .8);
        Somar(y, Toc(172, .13, .3, a), .35, .6);
        Somar(y, Toc(205, .09, .2, a), .425, .28);
        // O sininho de latão responde em sol, com o dó por baixo.
        double hz = Nota(19);
        Somar(y, Modos(.85, (hz, .4, .8), (hz + 2.6, .2, .75), (hz * 1.58, .09, .4), (hz * 2.24, .1, .35), (hz * 2.92, .05, .2), (Nota(12), .14, .5)), .5);
        Somar(y, Grao(2400, 1, .006, a), .5, .1);
        return new(Fecho(Saida(Sala(y, 5, .12, .3)[..N(d)], .3), 5000));
    }
}
