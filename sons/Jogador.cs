using System;
using System.Collections.Generic;
using System.Linq;
using static Gearberry.Sonoplastia.Estudio;

namespace Gearberry.Sonoplastia;

// Mãos e pés do jogador: passos, ferramentas, itens e obras.
public static class Jogador
{
    public static IEnumerable<Peca> Pecas()
    {
        foreach (var p in Varias("passo_grama", 5, PassoGrama)) yield return p;
        foreach (var p in Varias("passo_terra", 5, PassoTerra)) yield return p;
        foreach (var p in Varias("passo_madeira", 5, PassoMadeira)) yield return p;
        foreach (var p in Varias("passo_pedra", 4, PassoPedra)) yield return p;
        foreach (var p in Varias("passo_vidro", 4, PassoVidro)) yield return p;
        yield return Toque("porta_abre", PortaAbre);
        yield return Toque("porta_fecha", PortaFecha);
        foreach (var p in Varias("machado", 3, Machado)) yield return p;
        foreach (var p in Varias("picareta", 3, Picareta)) yield return p;
        foreach (var p in Varias("pegar", 3, Pegar)) yield return p;
        foreach (var p in Varias("colocar", 3, Colocar)) yield return p;
        yield return Toque("construir", Construir);
        yield return Toque("construir_grande", ConstruirGrande);
        yield return Toque("desmontar", Desmontar);
        yield return Toque("girar", Girar);
        yield return new("recusa", Classe.Sinal, a => new(Recusa(a)));
        yield return Toque("ligar_esteira", LigarEsteira);
        yield return Toque("ligar_tubo", LigarTubo);
        yield return new("desfazer", Classe.Sinal, a => new(Desfazer(a)));
        yield return Toque("interruptor_liga", a => Interruptor(a, true));
        yield return Toque("interruptor_desliga", a => Interruptor(a, false));
        yield return Toque("plantar", Plantar);
        yield return Toque("arrasto", Arrasto);
    }

    static Peca Toque(string nome, Func<Acaso, double[]> fazer) => new(nome, Classe.Toque, a => new(fazer(a)));

    static IEnumerable<Peca> Varias(string nome, int quantas, Func<Acaso, int, double[]> fazer) =>
        Enumerable.Range(1, quantas).Select(i => Toque($"{nome}{i}", a => fazer(a, i)));

    // --- Peças comuns ---

    static double Perto(Acaso a, double valor, double folga) => valor * a.Entre(1 - folga, 1 + folga);

    // Sorteio que trata oitavas por igual.
    static double Altura(Acaso a, double de, double ate) => de * Math.Pow(ate / de, a.Real());

    // Soma uma camada com energia fixa. O acaso muda o desenho e a mistura continua a mesma,
    // então nenhuma variação salta aos ouvidos.
    internal static void Camada(double[] y, double[] x, double em, double forca)
    {
        double energia = Math.Sqrt(x.Sum(v => v * v)) + 1e-9;
        Somar(y, x, em, 20 * forca / energia);
    }

    // Arredonda só o estalo mais alto. Sem isso, um pico isolado deixaria o golpe fraco.
    internal static double[] Macio(double[] y, double quanto) => Satura(Vezes(y, 1 / y.Max(Math.Abs)), quanto);

    // Peso que cai: grave que desce um pouco enquanto some.
    internal static double[] Baque(double hz, double queda, double ataque = .003) =>
        Vezes(Tom(queda, t => hz * (1 + .6 * Math.Exp(-t / .012))), Golpe(ataque, queda));

    // Atrito ou contato: ruído em uma faixa.
    internal static double[] Atrito(Acaso a, double hz, double q, double ataque, double queda) =>
        Vezes(Faixa(Ruido(ataque + queda, a), hz, q), Golpe(ataque, queda));

    internal static double[] Madeira(Acaso a, double hz, double queda, double brilho = 1) => Juntar(
        Modos(queda * 1.2,
            (hz, 1, queda),
            (Perto(a, hz * 2.76, .03), .45 * brilho, queda * .55),
            (Perto(a, hz * 5.4, .03), .2 * brilho, queda * .3),
            (Perto(a, hz * 8.93, .03), .08 * brilho, queda * .18)),
        Vezes(Atrito(a, 2000, .7, .0005, .012), .5 * brilho));

    internal static double[] Latao(Acaso a, double hz, double queda, double brilho = 1) => Modos(queda * 1.1,
        (hz, 1, queda), (hz + 2.6, .5, queda * .9),
        (Perto(a, hz * 1.58, .015), .55 * brilho, queda * .6),
        (Perto(a, hz * 2.24, .015), .4 * brilho, queda * .42),
        (Perto(a, hz * 2.92, .015), .22 * brilho, queda * .3),
        (Perto(a, hz * 3.77, .015), .12 * brilho, queda * .2));

    static double[] Vidro(Acaso a, double hz, double queda) => Modos(queda * 1.1,
        (hz, 1, queda), (Perto(a, hz * 1.47, .03), .5, queda * .6), (Perto(a, hz * 2.09, .03), .22, queda * .35));

    // Nota de obra: lâmina de madeira com um fio de latão por cima.
    internal static double[] NotaDeObra(Acaso a, double semitons, double queda, double latao = .25)
    {
        double hz = Nota(semitons);
        return Juntar(
            Modos(queda * 1.2, (hz, 1, queda), (hz * 2.76, .22, queda * .35), (hz * 5.4, .09, queda * .16)),
            Vezes(Modos(queda * 1.4, (hz * 2, 1, queda * 1.2), (hz * 2 + 2.4, .7, queda), (hz * 3.16, .3, queda * .4)), latao),
            Vezes(Atrito(a, 1700, .8, .0005, .01), .4));
    }

    // Folhas, areia e lascas: muitos pedaços minúsculos ao redor de um instante.
    internal static double[] Graos(Acaso a, double segundos, int quantos, double centro, double largura, double de, double ate, double curto, double longo)
    {
        var y = Vazio(segundos);
        for (int i = 0; i < quantos; i++)
        {
            double d = a.Entre(curto, longo), em = Math.Max(0, centro + largura * Math.Clamp(a.Normal(), -1.8, 1.8));
            // Os atrasados saem mais fracos, para nenhum virar um tique solto no fim.
            double longe = Math.Max(0, (em - centro) / largura);
            Somar(y, Vezes(Faixa(Ruido(d, a), Altura(a, de, ate), 1.3), Golpe(d * .2, d)), em, (.25 + .75 * a.Real() * a.Real()) * Math.Exp(-.8 * longe));
        }
        return y;
    }

    // --- Passos ---

    // Tempo e força da ponta do pé em relação ao calcanhar.
    static (double Em, double Forca) Ponta(Acaso a) => (a.Entre(.058, .082), a.Entre(.6, .8));

    static double[] PassoGrama(Acaso a, int _)
    {
        var y = Vazio(.32);
        var (em, forca) = Ponta(a);
        Camada(y, Baque(Perto(a, 88, .08), .09, .006), 0, .52);
        Camada(y, Baque(Perto(a, 104, .08), .07, .005), em, .42 * forca);
        // A terra fofa embaixo das folhas.
        Camada(y, Atrito(a, 420, .6, .003, .07), 0, .4);
        Camada(y, Graos(a, .15, 16 + (int)(8 * a.Real()), .012, .012, 1500, 3600, .006, .016), 0, .44);
        Camada(y, Graos(a, .22, 24 + (int)(12 * a.Real()), em + .02, .022, 1500, 3900, .006, .018), 0, .55 * forca + .1);
        return Macio(Baixa(y, 5200), 1.1);
    }

    static double[] PassoTerra(Acaso a, int _)
    {
        var y = Vazio(.3);
        var (em, forca) = Ponta(a);
        Camada(y, Baque(Perto(a, 82, .07), .12), 0, .66);
        Camada(y, Baque(Perto(a, 98, .07), .09), em, .56 * forca);
        Camada(y, Atrito(a, Perto(a, 480, .05), .6, .002, .05), 0, .5);
        Camada(y, Atrito(a, Perto(a, 580, .05), .6, .004, .05), em, .45 * forca);
        Camada(y, Graos(a, .25, 9 + (int)(6 * a.Real()), em + .012, .027, 700, 2000, .003, .008), 0, .27);
        return Macio(Baixa(y, 5000), 1.2);
    }

    static double[] PassoMadeira(Acaso a, int _)
    {
        var y = Vazio(.36);
        var (em, forca) = Ponta(a);
        // O vão embaixo do assoalho responde perto de 115 Hz e cada tábua tem o seu tom.
        double tabua = Perto(a, 205, .06);
        double[] Tabua(double hz) => Baixa(Modos(.25, (Perto(a, 116, .05), .8, .16), (hz, 1, .13), (hz * 1.71, .5, .09), (hz * 2.76, .36, .06), (hz * 5.4, .14, .03)), 2200);
        Camada(y, Tabua(tabua), 0, 1);
        Camada(y, Tabua(tabua * a.Entre(1.05, 1.14)), em, .75 * forca);
        Camada(y, Atrito(a, 900, .7, .001, .025), 0, .2);
        Camada(y, Atrito(a, 1200, .7, .002, .03), em, .17 * forca);
        return Macio(Baixa(y, 5000), 1.2);
    }

    static double[] PassoPedra(Acaso a, int _)
    {
        var y = Vazio(.28);
        var (em, forca) = Ponta(a);
        double[] Contato(double claro) => Juntar(
            Atrito(a, 1300 * claro, .8, .0006, .022),
            Modos(.05, (Perto(a, 760, .06), .35, .03), (Perto(a, 1420, .06), .3, .022), (Perto(a, 2350, .06), .18, .014)));
        Camada(y, Baque(Perto(a, 100, .07), .07, .0015), 0, .5);
        Camada(y, Baque(Perto(a, 118, .07), .055, .0015), em, .4 * forca);
        Camada(y, Contato(1), 0, .62);
        Camada(y, Contato(1.15), em, .55 * forca);
        // A sola raspa entre um contato e outro.
        Camada(y, Vezes(Faixa(Ruido(.09, a), 1900, .9), Arco(.09, .03, .05)), em - .03, .13);
        Camada(y, Graos(a, .2, 5, em + .03, .025, 1400, 3000, .002, .005), 0, .08);
        return Macio(Baixa(y, 5500), 1.8);
    }

    static double[] PassoVidro(Acaso a, int _)
    {
        var y = Vazio(.38);
        var (em, forca) = Ponta(a);
        double placa = Perto(a, 1980, .035), viga = Perto(a, 318, .06);
        Camada(y, Baque(Perto(a, 108, .06), .08, .0015), 0, .5);
        Camada(y, Baque(Perto(a, 122, .06), .06, .0015), em, .4 * forca);
        // A viga embaixo segura a nota, a placa só dá o brilho.
        Camada(y, Latao(a, viga, .17, .8), 0, .36);
        Camada(y, Latao(a, viga * a.Entre(1.03, 1.09), .14, .8), em, .32 * forca);
        Camada(y, Vidro(a, placa, .085), 0, .44);
        Camada(y, Vidro(a, placa * a.Entre(1.05, 1.12), .07), em, .36 * forca);
        Camada(y, Atrito(a, 1500, .8, .0006, .012), 0, .2);
        Camada(y, Atrito(a, 1500, .8, .0006, .012), em, .15 * forca);
        return Macio(Baixa(y, 5500), 1.4);
    }

    // --- Porta ---

    // As folhas correm no trilho. A velocidade comanda força, cor e o ritmo das roldanas.
    static double[] Trilho(Acaso a, double d, Func<double, double> veloz)
    {
        var tremor = Vagar(d, 22, .65, 1, a);
        var ruido = Ruido(d, a);
        var y = Juntar(
            Vezes(Faixa(ruido, t => 170 + 130 * veloz(t), 1.1), t => 1.3 * veloz(t) * tremor(t)),
            Vezes(Faixa(ruido, t => 480 + 420 * veloz(t), 1.4), t => .4 * veloz(t) * tremor(t)));
        for (double t = .03; t < d - .03; t += Perto(a, .034 / Math.Max(.35, veloz(t)), .2))
            Somar(y, Modos(.05, (Perto(a, 390, .08), .5, .04), (Perto(a, 930, .08), .28, .025), (Perto(a, 1750, .08), .1, .015)), t, 1.1 * veloz(t) * a.Entre(.5, 1));
        return Baixa(Baixa(y, 2400), 3200);
    }

    static double[] PortaAbre(Acaso a)
    {
        var y = Vazio(.95);
        Somar(y, Madeira(a, 230, .1, .6), 0, .6);
        Somar(y, Trilho(a, .72, t => Suave(t / .16 + .15) * Suave((.72 - t) / .4)), .012);
        // Cada folha chega ao batente no seu tempo.
        Somar(y, Baixa(Madeira(a, 165, .14, .6), 1500), .66, .34);
        Somar(y, Baixa(Madeira(a, 178, .12, .6), 1500), .705, .22);
        return y;
    }

    static double[] PortaFecha(Acaso a)
    {
        var y = Vazio(.95);
        Somar(y, Madeira(a, 240, .08, .5), 0, .3);
        Somar(y, Trilho(a, .46, t => Suave(t / .1 + .3) * Suave((.46 - t) / .05)), .005, .95);
        // As folhas se encontram e o ar entre elas amortece a batida.
        Somar(y, Baixa(Madeira(a, 128, .24, .8), 1300), .43, 1.1);
        Somar(y, Baque(78, .16), .43, .8);
        Somar(y, Baixa(Madeira(a, 146, .18, .8), 1300), .468, .6);
        Somar(y, Madeira(a, 330, .06, .5), .575, .16);
        return y;
    }

    // --- Ferramentas ---

    static double[] Machado(Acaso a, int _)
    {
        var y = Vazio(.5);
        double tora = Perto(a, 172, .07);
        Camada(y, Baque(Perto(a, 84, .06), .15, .0015), 0, .7);
        Camada(y, Modos(.42, (tora, 1, .32), (tora * 1.62, .6, .22), (tora * 2.76, .5, .14), (tora * 5.4, .28, .07), (tora * 8.93, .12, .03)), 0, 1);
        // O fio entra na fibra e as lascas soltam logo depois.
        Camada(y, Atrito(a, Perto(a, 2100, .08), .7, .0005, .028), 0, .55);
        Camada(y, Atrito(a, 900, .8, .002, .06), .004, .32);
        Camada(y, Graos(a, .2, 6 + (int)(4 * a.Real()), .05, .03, 1200, 3200, .002, .007), 0, .13);
        return Macio(Baixa(y, 5500), 1.6);
    }

    static double[] Picareta(Acaso a, int _)
    {
        var y = Vazio(.55);
        double aco = Perto(a, 1240, .05);
        Camada(y, Baque(Perto(a, 105, .07), .1, .0015), 0, .6);
        Camada(y, Graos(a, .06, 9, .006, .005, 700, 2600, .003, .01), 0, .75);
        Camada(y, Modos(.08, (Perto(a, 640, .07), 1, .05), (Perto(a, 1130, .07), .6, .035)), 0, .4);
        // Tinido abafado pela mão no cabo.
        Camada(y, Latao(a, aco, .32, .7), .001, .8);
        // Lascas que quicam, cada vez mais fracas.
        int lascas = 5 + (int)(4 * a.Real());
        double em = .05;
        for (int k = 0; k < lascas; k++)
        {
            em += a.Entre(.018, .06);
            double hz = Altura(a, 1100, 2600);
            Camada(y, Juntar(Modos(.03, (hz, 1, .02), (hz * 1.63, .5, .012)), Vezes(Atrito(a, hz, 1, .0004, .006), .8)), em, .17 * (1 - em / .5) * a.Entre(.5, 1));
        }
        return Macio(Baixa(y, 6000), 1.9);
    }

    // --- Itens ---

    static double[] Pegar(Acaso a, int i)
    {
        // Um toque leve na nota de baixo e a nota que fica, um degrau acima.
        var (baixo, alto) = i switch { 1 => (7, 12), 2 => (9, 14), _ => (12, 16) };
        var y = Vazio(.34);
        Somar(y, NotaDeObra(a, baixo, .09, .1), 0, .65);
        Somar(y, Baque(150, .05), 0, .35);
        double em = a.Entre(.045, .055);
        Somar(y, NotaDeObra(a, alto, .17, .14), em, .8);
        // O corpo do item na mão, para a nota ter de onde sair.
        Somar(y, Madeira(a, 236, .07, .9), em, .4);
        Somar(y, Atrito(a, 1500, .7, .004, .05), .01, .12);
        return y;
    }

    static double[] Colocar(Acaso a, int _)
    {
        var y = Vazio(.42);
        double caixa = Perto(a, 182, .08), em = a.Entre(.06, .085);
        Camada(y, Baque(Perto(a, 80, .06), .15), 0, .85);
        Camada(y, Madeira(a, caixa, .22, .8), 0, .9);
        // O outro canto da carga assenta em seguida.
        Camada(y, Madeira(a, caixa * a.Entre(1.18, 1.32), .17, .8), em, .45);
        Camada(y, Atrito(a, 750, .7, .003, .06), .004, .2);
        Camada(y, Graos(a, .3, 4, em + .06, .03, 700, 1800, .003, .007), 0, .06);
        return Macio(Baixa(y, 5500), 1.2);
    }

    // --- Obras ---
    // Todas usam sol e dó, com martelo, tábua e peso iguais. Desmontar e desfazer invertem a ordem.

    static double[] Martelada(Acaso a, double hz, double peso = 1) => Juntar(
        Madeira(a, hz, .1),
        Vezes(Latao(a, hz * 4.1, .07, .6), .16),
        Vezes(Baque(95 / peso, .07 * peso), .5 * peso));

    static double[] Assentar(Acaso a, double hz, double peso) => Juntar(
        Vezes(Baque(82 / Math.Sqrt(peso), .2 * peso), .9),
        Baixa(Madeira(a, hz, .2 * peso, .8), 2600));

    static double[] Construir(Acaso a)
    {
        var y = Vazio(1);
        Somar(y, Martelada(a, 330), 0, .62);
        Somar(y, Martelada(a, 348), .125, .7);
        Somar(y, Martelada(a, 372), .243, .82);
        Somar(y, Assentar(a, 170, 1), .4, .85);
        Somar(y, NotaDeObra(a, 7, .36), .485, .66);
        Somar(y, NotaDeObra(a, 12, .46), .62, .72);
        return Sala(y, 3, .12, .28, 3000);
    }

    static double[] ConstruirGrande(Acaso a)
    {
        var y = Vazio(1.75);
        Somar(y, Martelada(a, 236, 1.4), 0, .75);
        Somar(y, Martelada(a, 250, 1.4), .17, .82);
        Somar(y, Martelada(a, 270, 1.4), .33, .95);
        // Vigas de metal encaixam e os vidros assentam nos caixilhos.
        Somar(y, Latao(a, 392, .4, .6), .5, .3);
        foreach (double em in new[] { .54, .6, .635 }) Somar(y, Vidro(a, Altura(a, 1900, 2700), .12), em, .26);
        Somar(y, Assentar(a, 122, 1.6), .7, 1.05);
        Somar(y, NotaDeObra(a, 0, .6, .3), .73, .6);
        Somar(y, NotaDeObra(a, 7, .6, .3), .89, .6);
        Somar(y, NotaDeObra(a, 12, .8, .3), 1.05, .72);
        return Sala(y, 6, .16, .45, 2800);
    }

    // Pino que salta do furo: estalo curto com o tom subindo, na nota da obra.
    static double[] Pino(Acaso a, double semitons) => Juntar(
        Vezes(Tom(.05, t => Nota(semitons) * (.75 + .25 * Suave(t / .02))), Golpe(.001, .05)),
        Vezes(NotaDeObra(a, semitons, .1, .2), .6),
        Vezes(Atrito(a, 1800, .8, .0005, .008), .5));

    static double[] Desmontar(Acaso a)
    {
        var y = Vazio(.95);
        Somar(y, Pino(a, 12), 0, .7);
        Somar(y, Pino(a, 7), .1, .75);
        Somar(y, Pino(a, 0), .215, .75);
        // Três tábuas soltas caem e a última ainda balança.
        Somar(y, Assentar(a, 172, .9), .33, .85);
        Somar(y, Madeira(a, 262, .13), .425, .62);
        Somar(y, Madeira(a, 214, .14), .52, .5);
        Somar(y, Madeira(a, 226, .1), .6, .26);
        Somar(y, Madeira(a, 220, .08), .655, .13);
        return Sala(y, 3, .12, .25, 3000);
    }

    static double[] Desfazer(Acaso a)
    {
        var y = Vazio(.5);
        Somar(y, NotaDeObra(a, 12, .2), 0, .7);
        Somar(y, NotaDeObra(a, 7, .24), .095, .7);
        Somar(y, Assentar(a, 170, .6), .2, .6);
        Somar(y, Martelada(a, 348), .29, .36);
        Somar(y, Martelada(a, 330), .375, .2);
        return Sala(y, 3, .1, .1, 3000);
    }

    static double[] Girar(Acaso a)
    {
        var y = Vazio(.2);
        // A lingueta sobe no dente e cai no vão seguinte.
        Somar(y, Juntar(Modos(.04, (980, .6, .03), (2150, .3, .018)), Vezes(Atrito(a, 1900, .9, .0005, .006), .5)), 0, .8);
        Somar(y, Juntar(Madeira(a, 300, .08, .9), Vezes(Latao(a, 860, .07, .7), .4)), .032, .9);
        return Macio(Baixa(y, 5500), 1.5);
    }

    static double[] Recusa(Acaso a)
    {
        var y = Vazio(.44);
        // Nó do dedo em madeira forrada: sol e mi, descendo.
        foreach (var (semitons, em, forca) in new[] { (-5.0, 0.0, .85), (-8.0, .125, 1.0) })
        {
            double hz = Nota(semitons);
            Somar(y, Modos(.3, (hz, 1, .2), (hz * 2, .3, .13), (hz * 2.76, .16, .08)), em, forca);
            Somar(y, Atrito(a, 420, .7, .002, .03), em, .45 * forca);
        }
        return Baixa(y, 850);
    }

    // --- Ligações ---

    static double[] LigarEsteira(Acaso a)
    {
        var y = Vazio(.68);
        Somar(y, Juntar(Latao(a, 700, .07, .8), Vezes(Atrito(a, 1800, .8, .0005, .01), .6)), 0, .5);
        Somar(y, Juntar(Latao(a, 520, .16, .8), Baque(105, .1), Vezes(Atrito(a, 1500, .8, .0005, .014), .8)), .055, .8);
        // Os roletes pegam velocidade e o som some na distância.
        double Forca(double t) => Suave((t - .1) / .12) * Suave((.66 - t) / .3);
        Somar(y, Vezes(Faixa(Ruido(.68, a), t => 200 + 420 * Suave((t - .1) / .4), 1.5), t => .85 * Forca(t)), 0);
        double vao = .062;
        for (double t = .15; t < .62; t += vao, vao = Math.Max(.034, vao * .9))
            Somar(y, Modos(.06, (Perto(a, 470, .13), 1, .05), (Perto(a, 1090, .1), .45, .03), (Perto(a, 1800, .06), .15, .02)), t + a.Entre(-.003, .003), .75 * Forca(t) * a.Entre(.6, 1));
        return y;
    }

    // Gota ou bolha: o tom sobe enquanto ela fecha.
    static double[] Bolha(double hz, double d) =>
        Vezes(Tom(d, t => hz * (1 + 1.1 * t / d)), Golpe(d * .12, d));

    static double[] LigarTubo(Acaso a)
    {
        var y = Vazio(.69);
        // Duas voltas curtas de rosca e o aperto.
        foreach (var (em, hz) in new[] { (0.0, 1250.0), (.085, 1420.0) })
        {
            Somar(y, Vezes(Faixa(Ruido(.06, a), t => hz * (1 + 4 * t), 2.2), t => Arco(.06, .006, .035)(t) * (.6 + .4 * Math.Sin(Math.Tau * 95 * t))), em, .8);
            Somar(y, Latao(a, hz * .52, .05, .7), em, .22);
        }
        Somar(y, Juntar(Latao(a, 587, .2, .7), Vezes(Baque(120, .09), .8), Vezes(Atrito(a, 1500, .8, .0005, .01), .5)), .175, .75);
        // A água enche o cano: primeiro grave e cheia, depois só gotas.
        Somar(y, Vezes(Faixa(Ruido(.44, a), t => 380 + 500 * t, 1.2), Arco(.44, .07, .3)), .23, .55);
        for (int k = 0; k < 34; k++)
        {
            double u = a.Real(), em = .23 + .36 * u;
            Somar(y, Bolha(Altura(a, 330, 950), a.Entre(.025, .06)), em, .55 * (1 - .75 * u) * a.Entre(.3, 1));
        }
        return Vezes(y, t => Suave((.69 - t) / .08));
    }

    static double[] Interruptor(Acaso a, bool liga)
    {
        var y = Vazio(.24);
        // Mola de latão e encosto de porcelana. Para cima fica mais claro, para baixo mais cheio.
        double tom = liga ? 1.12 : .86;
        Somar(y, Juntar(Modos(.05, (1150 * tom, .6, .04), (2050 * tom, .3, .022)), Vezes(Atrito(a, 1700 * tom, .9, .0005, .006), .5)), 0, liga ? .75 : .85);
        Somar(y, Juntar(
            Modos(.12, (390 * tom, .65, .06), (1010 * tom, .6, .05), (2480 * tom, .6, .04), (3650 * tom, .2, .025)),
            Vezes(Baque(liga ? 150 : 120, .06, .001), .4),
            Vezes(Atrito(a, 2100 * tom, .8, .0005, .008), .6)), liga ? .03 : .024, .9);
        return Macio(Baixa(y, 5500), 1.5);
    }

    static double[] Plantar(Acaso a)
    {
        var y = Vazio(.62);
        // A muda entra, as folhas roçam e duas palmadas firmam a terra.
        Camada(y, Baque(92, .1), 0, .55);
        Camada(y, Atrito(a, 520, .7, .004, .1), 0, .55);
        Camada(y, Graos(a, .3, 26, .07, .04, 600, 2000, .004, .011), 0, .5);
        Camada(y, Graos(a, .3, 14, .1, .05, 1900, 3800, .008, .018), 0, .16);
        foreach (var (em, forca) in new[] { (.235, .85), (.385, .6) })
        {
            Camada(y, Baque(Perto(a, 88, .06), .12), em, .85 * forca);
            Camada(y, Atrito(a, 460, .6, .002, .06), em, .55 * forca);
            Camada(y, Graos(a, .15, 7, .03, .02, 700, 1900, .003, .007), em, .16 * forca);
        }
        return y;
    }

    // Unha na madeira. Modos sem harmonia e quase sem cauda, para dez por segundo não virarem nota.
    static double[] Arrasto(Acaso a) => Alta(Vezes(Macio(Juntar(
        Modos(.06, (430, 1, .024), (760, .55, .018), (1290, .4, .013), (1980, .16, .009)),
        Vezes(Atrito(a, 1400, .7, .001, .012), .5)), 1.4), t => Suave(t / .0015)), 260);
}
