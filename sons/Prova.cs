using System;
using System.Collections.Generic;
using System.Linq;
using static Gearberry.Sonoplastia.Estudio;

namespace Gearberry.Sonoplastia;

// A régua também é medida. Cada caso já escapou uma vez.
static class Prova
{
    public static List<string> Falhas()
    {
        var falhas = new List<string>();
        void Verificar(bool certo, string falha) { if (!certo) falhas.Add(falha); }

        foreach (int semitom in new[] { 0, 7, 12, 19, 28 })
        {
            double erro = 1200 * Math.Log2(Altura(Corda(.8, Nota(semitom), .3, Acaso.De("corda")), Nota(semitom)) / Nota(semitom));
            Verificar(Math.Abs(erro) < 4, $"a corda desafina {erro:0.0} centésimos no semitom {semitom}");
        }

        // O mesmo contato agudo, logo no início ou depois de um silêncio, pede a mesma taxa.
        var toque = Juntar(Modos(.2, (200, 1, .15)), Vezes(Modos(.02, (9000, 1, .004)), .8));
        double[] depois = [.. Vazio(.03), .. toque];
        Verificar(Regua.Taxa([toque]) == Regua.Taxa([depois]) && Regua.Taxa([toque]) > 22050, "a régua não ouve o contato no início do som");

        List<string> Emenda(double[] x) { var fora = new List<string>(); Regua.ConferirEmenda(x, Hz, fora); return fora; }
        var motor = Tom(2, Afinar(110, 2), Forma.Triangulo);
        Verificar(Emenda(motor).Count == 0, "a régua recusa um ciclo limpo");
        Verificar(Emenda(Vezes(motor, t => t is > .9 and < 1 ? 0 : 1)).Count > 0, "a régua aceita um ciclo que emudece no meio");
        Verificar(Emenda(Tom(2, 110.27, Forma.Triangulo)).Count > 0, "a régua aceita um salto na emenda");
        return falhas;
    }

    // Pico do espectro perto da nota esperada, com a posição refinada entre os pontos vizinhos.
    static double Altura(double[] x, double perto)
    {
        const int n = 1 << 16;
        var re = new double[n]; var im = new double[n];
        for (int i = 0; i < x.Length; i++) re[i] = x[i] * (.5 - .5 * Math.Cos(Math.Tau * i / x.Length));
        Regua.Fourier(re, im);
        double Forca(int k) => Math.Log(re[k] * re[k] + im[k] * im[k] + 1e-30);
        int meio = (int)(perto * n / Hz), folga = Math.Max(4, meio / 20);
        int pico = Enumerable.Range(meio - folga, 2 * folga + 1).MaxBy(Forca);
        double a = Forca(pico - 1), b = Forca(pico), c = Forca(pico + 1);
        return (pico + .5 * (a - c) / (a - 2 * b + c)) * Hz / n;
    }
}
