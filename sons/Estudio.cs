using System;
using System.Linq;

namespace Gearberry.Sonoplastia;

public enum Forma { Seno, Triangulo, Serra, Quadrada }

// Sorteio próprio, para o mesmo nome gerar sempre o mesmo som.
public sealed class Acaso(ulong semente)
{
    ulong estado = semente;

    public static Acaso De(string nome)
    {
        ulong h = 14695981039346656037;
        foreach (char c in nome) h = (h ^ c) * 1099511628211;
        return new(h);
    }

    // De 0 a 1.
    public double Real()
    {
        ulong z = estado += 0x9E3779B97F4A7C15;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EB;
        return ((z ^ (z >> 31)) >> 11) * (1.0 / (1UL << 53));
    }

    public double Entre(double de, double ate) => de + (ate - de) * Real();
    public double Normal() => Math.Sqrt(-2 * Math.Log(1 - Real())) * Math.Cos(Math.Tau * Real());
    public bool Sim(double chance) => Real() < chance;
    public T Um<T>(params T[] itens) => itens[(int)(Real() * itens.Length)];
}

// Um ou dois canais em 44,1 kHz. A régua ajusta o nível e a taxa ao gravar.
public sealed class Som(double[] esquerda, double[]? direita = null)
{
    public double[] E { get; } = esquerda;
    public double[] D { get; } = direita ?? esquerda;
    public bool Estereo { get; } = direita != null;
}

// Peças para montar um som. Tempos em segundos, frequências em hertz e ganhos lineares.
public static class Estudio
{
    public const int Hz = 44100;
    public static int N(double segundos) => (int)Math.Round(segundos * Hz);
    public static double Db(double db) => Math.Pow(10, db / 20);
    // Nota da escala temperada em semitons a partir do dó central, 261,63 Hz.
    public static double Nota(double semitons) => 261.6256 * Math.Pow(2, semitons / 12);

    // --- Fontes ---

    public static double[] Vazio(double segundos) => new double[N(segundos)];

    public static double[] Fazer(double segundos, Func<double, double> f)
    {
        var y = Vazio(segundos);
        for (int i = 0; i < y.Length; i++) y[i] = f((double)i / Hz);
        return y;
    }

    // Os três ruídos emendam o fim no começo sem salto, por isso servem para ciclos.
    public static double[] Ruido(double segundos, Acaso a)
    {
        var y = Vazio(segundos);
        for (int i = 0; i < y.Length; i++) y[i] = 2 * a.Real() - 1;
        return y;
    }

    public static double[] Rosa(double segundos, Acaso a) => Ciclo(Ruido(segundos, a), x =>
    {
        var y = new double[x.Length];
        double b0 = 0, b1 = 0, b2 = 0;
        for (int i = 0; i < x.Length; i++)
        {
            b0 = .99765 * b0 + x[i] * .099046;
            b1 = .963 * b1 + x[i] * .2965164;
            b2 = .57 * b2 + x[i] * 1.0526913;
            y[i] = (b0 + b1 + b2 + x[i] * .1848) * .22;
        }
        return y;
    });

    public static double[] Marrom(double segundos, Acaso a) => Ciclo(Ruido(segundos, a), x =>
    {
        var y = new double[x.Length];
        double s = 0;
        for (int i = 0; i < x.Length; i++) y[i] = 3.5 * (s = .996 * s + .02 * x[i]);
        return Alta(y, 25);
    });

    // A frequência pode variar com o tempo. A fase acumula, sem estalos.
    public static double[] Tom(double segundos, Func<double, double> hz, Forma forma = Forma.Seno, double fase = 0)
    {
        var y = Vazio(segundos);
        double p = fase;
        for (int i = 0; i < y.Length; i++)
        {
            double passo = hz((double)i / Hz) / Hz;
            double u = p - Math.Floor(p);
            y[i] = forma switch
            {
                Forma.Seno => Math.Sin(Math.Tau * u),
                Forma.Triangulo => 1 - 4 * Math.Abs(u - .5),
                Forma.Serra => 2 * u - 1 - Quina(u, passo),
                _ => (u < .5 ? 1 : -1) + Quina(u, passo) - Quina((u + .5) % 1, passo)
            };
            p += passo;
        }
        return y;
    }

    public static double[] Tom(double segundos, double hz, Forma forma = Forma.Seno, double fase = 0) => Tom(segundos, _ => hz, forma, fase);

    // Arredonda a quina da serra e da quadrada, que de outro modo criaria agudos falsos.
    static double Quina(double u, double passo)
    {
        if (passo <= 0) return 0;
        if (u < passo) { u /= passo; return u + u - u * u - 1; }
        if (u > 1 - passo) { u = (u - 1) / passo; return u * u + u + u + 1; }
        return 0;
    }

    // Frequência mais próxima que cabe em um número inteiro de voltas do ciclo.
    public static double Afinar(double hz, double segundos) => Math.Max(1, Math.Round(hz * segundos)) / segundos;

    // Corpo que vibra depois de uma batida. Queda é o tempo até o modo perder 60 dB.
    public static double[] Modos(double segundos, params (double Hz, double Ganho, double Queda)[] modos)
    {
        var y = Vazio(segundos);
        foreach (var (hz, ganho, queda) in modos)
        {
            if (hz >= Hz * .48) continue;
            double w = Math.Tau * hz / Hz, r = Math.Pow(10, -3 / (queda * Hz));
            double c = 2 * r * Math.Cos(w), a = 0, b = ganho * r * Math.Sin(w), rr = r * r;
            for (int i = 1; i < y.Length; i++)
            {
                y[i] += b;
                (a, b) = (b, c * b - rr * a);
            }
        }
        return y;
    }

    // Corda ou palheta pinçada. Brilho de 0 a 1.
    public static double[] Corda(double segundos, double hz, double brilho, Acaso a)
    {
        var y = Vazio(segundos);
        double atraso = Hz / hz - .5;
        int n = (int)atraso;
        double f = atraso - n;
        var linha = Baixa(Ruido((n + 2.0) / Hz, a), 800 + 9000 * brilho);
        int m = linha.Length, k = 0;
        for (int i = 0; i < y.Length; i++)
        {
            // Do mais antigo ao mais novo, com n + 2, n + 1 e n amostras de atraso.
            double x0 = linha[k], x1 = linha[(k + 1) % m], x2 = linha[(k + 2) % m];
            y[i] = x0;
            double d1 = x0 * f + x1 * (1 - f), d2 = x1 * f + x2 * (1 - f);
            linha[k] = .997 * (d1 + d2) / 2;
            k = (k + 1) % m;
        }
        return Alta(y, 40);
    }

    // --- Filtros ---

    static double[] Bi(double[] x, double b0, double b1, double b2, double a0, double a1, double a2)
    {
        var y = new double[x.Length];
        b0 /= a0; b1 /= a0; b2 /= a0; a1 /= a0; a2 /= a0;
        double z1 = 0, z2 = 0;
        for (int i = 0; i < x.Length; i++)
        {
            double v = b0 * x[i] + z1;
            z1 = b1 * x[i] - a1 * v + z2;
            z2 = b2 * x[i] - a2 * v;
            y[i] = v;
        }
        return y;
    }

    static (double C, double Alfa) Corte(double hz, double q)
    {
        double w = Math.Tau * Math.Clamp(hz, 5, Hz * .49) / Hz;
        return (Math.Cos(w), Math.Sin(w) / (2 * q));
    }

    // Passa-baixa, passa-alta, passa-faixa e realce de uma região.
    public static double[] Baixa(double[] x, double hz, double q = .7071)
    {
        var (c, al) = Corte(hz, q);
        return Bi(x, (1 - c) / 2, 1 - c, (1 - c) / 2, 1 + al, -2 * c, 1 - al);
    }

    public static double[] Alta(double[] x, double hz, double q = .7071)
    {
        var (c, al) = Corte(hz, q);
        return Bi(x, (1 + c) / 2, -1 - c, (1 + c) / 2, 1 + al, -2 * c, 1 - al);
    }

    public static double[] Faixa(double[] x, double hz, double q)
    {
        var (c, al) = Corte(hz, q);
        return Bi(x, al, 0, -al, 1 + al, -2 * c, 1 - al);
    }

    public static double[] Realce(double[] x, double hz, double q, double db)
    {
        var (c, al) = Corte(hz, q);
        double a = Math.Pow(10, db / 40);
        return Bi(x, 1 + al * a, -2 * c, 1 - al * a, 1 + al / a, -2 * c, 1 - al / a);
    }

    // As mesmas três formas com a frequência variando no tempo.
    public static double[] Baixa(double[] x, Func<double, double> hz, double q = .7071) => Variavel(x, hz, q, 0);
    public static double[] Faixa(double[] x, Func<double, double> hz, double q) => Variavel(x, hz, q, 1);
    public static double[] Alta(double[] x, Func<double, double> hz, double q = .7071) => Variavel(x, hz, q, 2);

    static double[] Variavel(double[] x, Func<double, double> hz, double q, int saida)
    {
        var y = new double[x.Length];
        double s1 = 0, s2 = 0, k = 1 / q, a1 = 0, a2 = 0, a3 = 0;
        for (int i = 0; i < x.Length; i++)
        {
            if (i % 16 == 0)
            {
                double g = Math.Tan(Math.PI * Math.Clamp(hz((double)i / Hz), 5, Hz * .45) / Hz);
                a1 = 1 / (1 + g * (g + k));
                a2 = g * a1;
                a3 = g * a2;
            }
            double v3 = x[i] - s2, v1 = a1 * s1 + a2 * v3, v2 = s2 + a2 * s1 + a3 * v3;
            s1 = 2 * v1 - s1;
            s2 = 2 * v2 - s2;
            y[i] = saida == 0 ? v2 : saida == 1 ? k * v1 : x[i] - k * v1 - v2;
        }
        return y;
    }

    // Aplica qualquer cadeia de filtros a um som em ciclo. A primeira volta só aquece os filtros,
    // e por isso o fim emenda no começo.
    public static double[] Ciclo(double[] x, Func<double[], double[]> cadeia) => cadeia([.. x, .. x])[x.Length..(2 * x.Length)];

    // --- Ganho e envelope ---

    public static double[] Vezes(double[] x, double ganho) => Array.ConvertAll(x, v => v * ganho);
    public static double[] Vezes(double[] x, double[] y) => x.Select((v, i) => i < y.Length ? v * y[i] : 0).ToArray();
    public static double[] Vezes(double[] x, Func<double, double> ganho)
    {
        var y = new double[x.Length];
        for (int i = 0; i < x.Length; i++) y[i] = x[i] * ganho((double)i / Hz);
        return y;
    }

    // Batida: sobe em ataque segundos e cai 60 dB em queda segundos.
    public static Func<double, double> Golpe(double ataque, double queda) => t =>
        t < 0 ? 0 : t < ataque ? Suave(t / ataque) : Math.Pow(10, -3 * (t - ataque) / queda);

    // Som sustentado: sobe, mantém e desce até o fim.
    public static Func<double, double> Arco(double segundos, double sobe, double desce) => t =>
        t <= 0 || t >= segundos ? 0 : Suave(Math.Min(t / sobe, (segundos - t) / desce));

    public static double Suave(double u)
    {
        u = Math.Clamp(u, 0, 1);
        return u * u * (3 - 2 * u);
    }

    // Aquece e segura os picos. Quanto maior, mais distorce.
    public static double[] Satura(double[] x, double quanto)
    {
        double teto = Math.Tanh(quanto);
        return Array.ConvertAll(x, v => Math.Tanh(v * quanto) / teto);
    }

    // Valor que passeia sem ritmo entre dois limites, com tantos pontos por segundo.
    // Repete depois do tempo dado, então também serve para ciclos.
    public static Func<double, double> Vagar(double segundos, double porSegundo, double de, double ate, Acaso a)
    {
        int n = Math.Max(3, (int)Math.Round(segundos * porSegundo));
        var pontos = Enumerable.Range(0, n).Select(_ => a.Entre(de, ate)).ToArray();
        return t =>
        {
            double u = t / segundos * n;
            int i = (int)Math.Floor(u);
            double p = pontos[((i % n) + n) % n], q = pontos[(((i + 1) % n) + n) % n];
            return p + (q - p) * Suave(u - i);
        };
    }

    // --- Montagem ---

    // Soma um som em um instante. Com volta, o que passa do fim continua no começo, como pede um ciclo.
    public static void Somar(double[] destino, double[] x, double em, double ganho = 1, bool volta = false)
    {
        int d = N(em), n = destino.Length;
        for (int i = 0; i < x.Length; i++)
        {
            int k = d + i;
            if (volta) k = ((k % n) + n) % n;
            else if (k < 0 || k >= n) continue;
            destino[k] += ganho * x[i];
        }
    }

    // Camadas que começam juntas.
    public static double[] Juntar(params double[][] camadas)
    {
        var y = new double[camadas.Max(c => c.Length)];
        foreach (var c in camadas)
            for (int i = 0; i < c.Length; i++) y[i] += c[i];
        return y;
    }

    // Acima de 1, mais agudo e mais curto.
    public static double[] Esticar(double[] x, double razao)
    {
        var y = new double[(int)(x.Length / razao)];
        for (int i = 0; i < y.Length; i++)
        {
            double u = i * razao;
            int k = (int)u;
            double f = u - k, a = x[Math.Max(0, k - 1)], b = x[k], c = x[Math.Min(x.Length - 1, k + 1)], d = x[Math.Min(x.Length - 1, k + 2)];
            y[i] = b + .5 * f * (c - a + f * (2 * a - 5 * b + 4 * c - d + f * (3 * (b - c) + d - a)));
        }
        return y;
    }

    // Reverberação pequena. Tamanho em metros, mistura de 0 a 1 e cauda em segundos até −60 dB.
    // O resultado fica mais longo que a entrada. Para um ciclo, use dentro de Ciclo.
    public static double[] Sala(double[] x, double tamanho, double mistura, double cauda, double brilho = 4500)
    {
        double[] fatores = [1, 1.17, 1.31, 1.49, 1.73, 1.91, 2.13, 2.39];
        var linhas = fatores.Select(k => new double[Math.Max(8, N(k * tamanho / 340))]).ToArray();
        var ganhos = linhas.Select(l => Math.Pow(10, -3.0 * l.Length / (cauda * Hz))).ToArray();
        var pontos = new int[8];
        var graves = new double[8];
        double alfa = 1 - Math.Exp(-Math.Tau * brilho / Hz);
        var y = new double[x.Length + N(cauda)];
        var saidas = new double[8];
        for (int i = 0; i < y.Length; i++)
        {
            double entra = i < x.Length ? x[i] : 0, soma = 0, sai = 0;
            for (int k = 0; k < 8; k++)
            {
                graves[k] += alfa * (linhas[k][pontos[k]] - graves[k]);
                saidas[k] = graves[k] * ganhos[k];
                soma += saidas[k];
                sai += k % 2 == 0 ? saidas[k] : -saidas[k];
            }
            for (int k = 0; k < 8; k++)
            {
                linhas[k][pontos[k]] = entra + saidas[k] - soma / 4;
                pontos[k] = (pontos[k] + 1) % linhas[k].Length;
            }
            y[i] = (1 - mistura) * entra + mistura * .6 * sai;
        }
        return y;
    }

    // Corta o silêncio do fim, abaixo de −60 dB do pico, com uma saída curta.
    public static double[] Aparar(double[] x)
    {
        double limite = x.Max(Math.Abs) * .001;
        int fim = Array.FindLastIndex(x, v => Math.Abs(v) > limite) + 1;
        fim = Math.Min(x.Length, fim + N(.01));
        var y = x[..fim];
        int n = Math.Min(N(.012), y.Length);
        for (int i = 0; i < n; i++) y[^(i + 1)] *= (double)i / n;
        return y;
    }
}
