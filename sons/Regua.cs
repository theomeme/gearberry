using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using static Gearberry.Sonoplastia.Estudio;

namespace Gearberry.Sonoplastia;

// Leito e Maquina repetem sem parar. Toque e Sinal respondem na hora. Voz é de Mochi.
// Passagem cresce antes de cair, como vento, trovão ou o voo da câmera.
public enum Classe { Leito, Maquina, Toque, Sinal, Voz, Passagem }

public sealed record Peca(string Nome, Classe Classe, Func<Acaso, Som> Fazer);

// Ajusta nível e taxa, grava o WAV e mede o que foi gravado.
public static class Regua
{
    public sealed record Medida(string Nome, Classe Classe, double Segundos, int Taxa, bool Estereo, double Pico, double Nivel, double Movimento, double Centro, double Agudos, long Bytes, List<string> Fora);

    static bool Repete(Classe c) => c is Classe.Leito or Classe.Maquina;
    static double Alvo(Classe c) => c switch { Classe.Leito => -28, Classe.Maquina => -23, _ => -16 };
    static double Em(double x) => 20 * Math.Log10(Math.Max(x, 1e-9));
    static double Potencia(double[] x, int de, int n)
    {
        double s = 0;
        for (int i = de; i < de + n; i++) { double v = x[((i % x.Length) + x.Length) % x.Length]; s += v * v; }
        return s / n;
    }

    public static Medida Gravar(Peca p, string pasta)
    {
        var fora = new List<string>();
        var som = p.Fazer(Acaso.De(p.Nome));
        bool volta = Repete(p.Classe);
        double[][] canais = som.Estereo ? [som.E, som.D] : [som.E];
        if (canais.Any(c => c.Length == 0 || c.Any(v => !double.IsFinite(v)))) throw new InvalidDataException(p.Nome + ": vazio ou com valor inválido");
        if (canais.Any(c => c.Length != canais[0].Length)) throw new InvalidDataException(p.Nome + ": canais de tamanhos diferentes");
        // Nada abaixo de 30 Hz chega a uma caixa pequena, só ocupa espaço.
        canais = canais.Select(c => volta ? Ciclo(c, x => Alta(Alta(x, 30), 30)) : Alta(Alta(c, 30), 30)).ToArray();
        if (!volta)
        {
            canais = canais.Select(c => Aparar(c)).ToArray();
            int n = canais.Max(c => c.Length);
            canais = canais.Select(c => { Array.Resize(ref c, n); for (int i = 0; i < 24; i++) c[i] *= i / 24.0; return c; }).ToArray();
        }

        int taxa = Taxa(canais);
        canais = canais.Select(c => Reamostrar(c, taxa, volta)).ToArray();
        double nivel = Nivel(canais, taxa, volta), pico = canais.Max(c => c.Max(Math.Abs));
        double teto = volta ? Db(-3) : Db(-1);
        double ganho = Math.Min(Db(Alvo(p.Classe) - nivel), teto / pico);
        canais = canais.Select(c => Vezes(c, ganho)).ToArray();
        nivel += Em(ganho);
        pico *= ganho;
        string arquivo = Path.Combine(pasta, p.Nome + ".wav");
        Escrever(arquivo, canais, taxa, volta);

        double segundos = (double)canais[0].Length / taxa;
        var (centro, agudos) = Espectro(canais[0], taxa);
        foreach (var c in canais)
        {
            if (Math.Abs(c.Average()) > .003) fora.Add($"deslocado do zero {c.Average():0.000}");
            if (volta) ConferirEmenda(c, taxa, fora); else ConferirPontas(c, taxa, p.Classe, fora);
        }
        if (nivel < Alvo(p.Classe) - 4) fora.Add($"fraco: um pico isolado segura o nível em {nivel:0.0}");
        return new(p.Nome, p.Classe, segundos, taxa, som.Estereo, Em(pico), nivel, Movimento(canais[0], taxa), centro, agudos, new FileInfo(arquivo).Length, [.. fora.Distinct()]);
    }

    // Menor taxa que guarda o que se ouve. O que fica de fora está 42 dB abaixo do resto.
    internal static int Taxa(double[][] canais)
    {
        foreach (int taxa in new[] { 11025, 16000, 22050 })
            if (canais.All(c => 10 * Math.Log10(Acima(c, Hz, taxa * .45) + 1e-12) < -42)) return taxa;
        return 32000;
    }

    static double Acima(double[] x, int taxa, double hz)
    {
        var p = Densidade(x);
        double todo = p.Sum() + 1e-30;
        return p.Where((_, i) => i * (double)taxa / (2 * (p.Length - 1)) > hz).Sum() / todo;
    }

    static double[] Reamostrar(double[] x, int taxa, bool volta)
    {
        int n = (int)Math.Round(x.Length * (double)taxa / Hz);
        double passo = (double)x.Length / n, corte = Math.Min(1, 1 / passo) * .96;
        const int Meia = 40;
        var y = new double[n];
        for (int i = 0; i < n; i++)
        {
            double c = i * passo, soma = 0;
            int k0 = (int)Math.Floor(c) - Meia;
            for (int k = k0; k <= k0 + 2 * Meia + 1; k++)
            {
                double d = c - k;
                if (Math.Abs(d) > Meia) continue;
                int j = volta ? ((k % x.Length) + x.Length) % x.Length : k;
                if (j < 0 || j >= x.Length) continue;
                double s = Math.Abs(d) < 1e-9 ? corte : Math.Sin(Math.PI * corte * d) / (Math.PI * d);
                soma += x[j] * s * (.5 + .5 * Math.Cos(Math.PI * d / Meia));
            }
            y[i] = soma;
        }
        return y;
    }

    // Peso K da norma BS.1770, que aproxima o volume percebido.
    static double[] Peso(double[] x, int taxa)
    {
        static double[] Passar(double[] x, double b0, double b1, double b2, double a1, double a2)
        {
            var y = new double[x.Length];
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
        double k = Math.Tan(Math.PI * 1681.9744509555319 / taxa), q = .7071752369554193, vh = Math.Pow(10, 3.99984385397 / 20), vb = Math.Pow(vh, .499666774155), a0 = 1 + k / q + k * k;
        var y = Passar(x, (vh + vb * k / q + k * k) / a0, 2 * (k * k - vh) / a0, (vh - vb * k / q + k * k) / a0, 2 * (k * k - 1) / a0, (1 - k / q + k * k) / a0);
        k = Math.Tan(Math.PI * 38.13547087613982 / taxa); q = .5003270373253953; a0 = 1 + k / q + k * k;
        return Passar(y, 1, -2, 1, 2 * (k * k - 1) / a0, (1 - k / q + k * k) / a0);
    }

    // Ciclos usam a média do arquivo. Os outros usam os 60 ms mais fortes.
    static double Nivel(double[][] canais, int taxa, bool volta)
    {
        var pesados = canais.Select(c => volta ? Peso([.. c, .. c], taxa)[c.Length..] : Peso([.. c, .. new double[taxa / 10]], taxa)).ToArray();
        int n = pesados[0].Length, janela = volta ? n : Math.Min(n, taxa * 6 / 100);
        double melhor = 0;
        for (int i = 0; i + janela <= n; i += Math.Max(1, janela / 8)) melhor = Math.Max(melhor, pesados.Sum(c => Potencia(c, i, janela)));
        return -.691 + 10 * Math.Log10(melhor + 1e-12);
    }

    // Quanto o volume passeia, em dB, entre trechos de 100 ms. Perto de zero, soa como chiado parado.
    static double Movimento(double[] x, int taxa)
    {
        int janela = taxa / 10, n = x.Length / janela;
        if (n < 3) return 0;
        var db = Enumerable.Range(0, n).Select(k => Math.Max(-60, 10 * Math.Log10(Potencia(x, k * janela, janela) / (Potencia(x, 0, x.Length) + 1e-30) + 1e-12))).ToArray();
        double media = db.Average();
        return Math.Sqrt(db.Average(v => (v - media) * (v - media)));
    }

    internal static void ConferirEmenda(double[] x, int taxa, List<string> fora)
    {
        int n = x.Length;
        double media = Math.Sqrt(Enumerable.Range(0, n - 1).Average(i => (x[i + 1] - x[i]) * (x[i + 1] - x[i])));
        double salto = Math.Abs(x[0] - x[n - 1]) / (media + 1e-12);
        if (salto > 6) fora.Add($"salto na emenda, {salto:0.0} vezes o normal");
        // Um buraco ou uma batida só na emenda denuncia a repetição.
        int janela = taxa * 4 / 100;
        var outras = Enumerable.Range(1, Math.Max(1, n / janela - 2)).Select(k => Potencia(x, k * janela, janela)).ToArray();
        double aqui = Potencia(x, -janela / 2, janela);
        if (aqui < outras.Min() * .5) fora.Add("buraco na emenda");
        if (aqui > outras.Max() * 2) fora.Add("batida na emenda");
        // Uma máquina ligada nunca some por completo. O silêncio no meio do ciclo parece um desligamento.
        int passo = taxa / 100, mudo = 0, maior = 0, trechos = n / passo;
        double limite = Potencia(x, 0, n) * 1e-4;
        for (int k = 0; k < 2 * trechos; k++) maior = Math.Max(maior, mudo = Potencia(x, k % trechos * passo, passo) < limite ? mudo + 1 : 0);
        if (maior >= 6) fora.Add($"fica mudo por {10 * Math.Min(maior, trechos)} ms");
    }

    static void ConferirPontas(double[] x, int taxa, Classe classe, List<string> fora)
    {
        double pico = x.Max(Math.Abs);
        double inicio = 1000.0 * Array.FindIndex(x, v => Math.Abs(v) > .1 * pico) / taxa;
        if (classe is Classe.Toque or Classe.Sinal && inicio > 15) fora.Add($"responde em {inicio:0} ms, o limite é 15");
        if (classe == Classe.Voz && inicio > 30) fora.Add($"responde em {inicio:0} ms, o limite é 30");
        double fim = Em(Math.Sqrt(Potencia(x, x.Length - taxa / 200, taxa / 200)) / pico);
        if (fim > -45) fora.Add($"termina cortado, em {fim:0} dB");
    }

    // A janela vale zero nas bordas. As primeiras começam antes do som, senão o contato de um toque não conta.
    static double[] Densidade(double[] x)
    {
        const int n = 2048;
        var soma = new double[n / 2 + 1];
        for (int de = -3 * n / 4; de < x.Length; de += n / 4)
        {
            var re = new double[n]; var im = new double[n];
            for (int i = Math.Max(0, -de); i < n && de + i < x.Length; i++) re[i] = x[de + i] * (.5 - .5 * Math.Cos(Math.Tau * i / n));
            Fourier(re, im);
            for (int i = 0; i <= n / 2; i++) soma[i] += re[i] * re[i] + im[i] * im[i];
        }
        return soma;
    }

    static (double Centro, double Agudos) Espectro(double[] x, int taxa)
    {
        var p = Densidade(x);
        double todo = p.Sum() + 1e-30, passo = taxa / 2.0 / (p.Length - 1);
        return (p.Select((v, i) => v * i * passo).Sum() / todo, 100 * p.Where((_, i) => i * passo > 5000).Sum() / todo);
    }

    internal static void Fourier(double[] re, double[] im)
    {
        int n = re.Length;
        for (int i = 1, j = 0; i < n; i++)
        {
            int b = n >> 1;
            for (; (j & b) != 0; b >>= 1) j ^= b;
            j ^= b;
            if (i < j) { (re[i], re[j]) = (re[j], re[i]); (im[i], im[j]) = (im[j], im[i]); }
        }
        for (int l = 2; l <= n; l <<= 1)
        {
            double w = -Math.Tau / l;
            for (int k = 0; k < l / 2; k++)
            {
                double c = Math.Cos(w * k), s = Math.Sin(w * k);
                for (int i = k; i < n; i += l)
                {
                    int j = i + l / 2;
                    double a = re[j] * c - im[j] * s, b = re[j] * s + im[j] * c;
                    re[j] = re[i] - a; im[j] = im[i] - b;
                    re[i] += a; im[i] += b;
                }
            }
        }
    }

    // WAV de 16 bits. O bloco smpl marca a repetição, que o Godot lê ao importar.
    static void Escrever(string arquivo, double[][] canais, int taxa, bool volta)
    {
        int n = canais[0].Length, c = canais.Length;
        using var w = new BinaryWriter(File.Create(arquivo));
        w.Write("RIFF"u8); w.Write(36 + 2 * n * c + (volta ? 68 : 0)); w.Write("WAVEfmt "u8);
        w.Write(16); w.Write((short)1); w.Write((short)c); w.Write(taxa); w.Write(taxa * c * 2); w.Write((short)(c * 2)); w.Write((short)16);
        w.Write("data"u8); w.Write(2 * n * c);
        for (int i = 0; i < n; i++)
            foreach (var canal in canais) w.Write((short)Math.Round(Math.Clamp(canal[i], -1, 1) * 32767));
        if (!volta) return;
        w.Write("smpl"u8); w.Write(60);
        foreach (int v in new[] { 0, 0, (int)(1e9 / taxa), 60, 0, 0, 0, 1, 0, 0, 0, 0, n, 0, 0 }) w.Write(v);
    }

    // --- Folha de espectrogramas ---

    const int Largura = 370, Onda = 46, Altura = 190, Texto = 16;

    // Quatro por linha. Em cima a onda, embaixo as frequências de 50 Hz a 16 kHz em escala logarítmica.
    // As linhas horizontais marcam 100, 1.000 e 10.000 Hz.
    public static void Folha(string arquivo, IReadOnlyList<string> wavs)
    {
        int colunas = Math.Min(4, wavs.Count), linhas = (wavs.Count + colunas - 1) / colunas, celula = Texto + Onda + Altura + 8;
        int w = colunas * (Largura + 8), h = linhas * celula;
        var rgb = new byte[w * h * 3];
        void Ponto(int x, int y, int r, int g, int b)
        {
            if (x < 0 || y < 0 || x >= w || y >= h) return;
            int k = 3 * (y * w + x);
            rgb[k] = (byte)r; rgb[k + 1] = (byte)g; rgb[k + 2] = (byte)b;
        }
        for (int q = 0; q < wavs.Count; q++)
        {
            int x0 = q % colunas * (Largura + 8), y0 = q / colunas * celula;
            var (x, taxa, volta) = Ler(wavs[q]);
            Escrita(Ponto, x0 + 2, y0 + 3, $"{Path.GetFileNameWithoutExtension(wavs[q])} {(double)x.Length / taxa:0.00}s");
            double pico = x.Max(Math.Abs) + 1e-9;
            for (int i = 0; i < Largura; i++)
            {
                int de = (int)((long)i * x.Length / Largura), ate = Math.Max(de + 1, (int)((long)(i + 1) * x.Length / Largura));
                double min = 0, max = 0;
                for (int k = de; k < Math.Min(ate, x.Length); k++) { min = Math.Min(min, x[k]); max = Math.Max(max, x[k]); }
                for (int y = (int)(Onda / 2 * (1 - max / pico)); y <= (int)(Onda / 2 * (1 - min / pico)); y++) Ponto(x0 + i, y0 + Texto + y, 120, 200, 160);
            }
            const int n = 1024;
            var quadros = new double[Largura][];
            double maior = 1e-12;
            for (int i = 0; i < Largura; i++)
            {
                int centro = (int)((long)i * x.Length / Largura);
                var re = new double[n]; var im = new double[n];
                for (int k = 0; k < n; k++) { int j = centro - n / 2 + k; if (volta) j = (j + x.Length) % x.Length; re[k] = j >= 0 && j < x.Length ? x[j] * (.5 - .5 * Math.Cos(Math.Tau * k / n)) : 0; }
                Fourier(re, im);
                quadros[i] = Enumerable.Range(0, n / 2 + 1).Select(k => re[k] * re[k] + im[k] * im[k]).ToArray();
                maior = Math.Max(maior, quadros[i].Max());
            }
            for (int y = 0; y < Altura; y++)
            {
                double f = 50 * Math.Pow(320, 1 - (double)y / Altura), bin = f * n / taxa;
                bool guia = new[] { 100, 1000, 10000 }.Any(g => Math.Abs(Altura * (1 - Math.Log(g / 50.0) / Math.Log(320)) - y) < .5);
                for (int i = 0; i < Largura; i++)
                {
                    int k = (int)bin;
                    double v = k + 1 < quadros[i].Length ? quadros[i][k] + (quadros[i][k + 1] - quadros[i][k]) * (bin - k) : 0;
                    double u = Math.Clamp(1 + 10 * Math.Log10(v / maior + 1e-12) / 72, 0, 1);
                    // Do azul-escuro ao amarelo, passando pelo vermelho.
                    Ponto(x0 + i, y0 + Texto + Onda + y, (int)(255 * Math.Clamp(1.7 * u - .25, 0, 1)) + (guia ? 40 : 0) * (u < .8 ? 1 : 0),
                        (int)(255 * Math.Clamp(2.2 * u - 1.1, 0, 1)) + (guia ? 40 : 0) * (u < .8 ? 1 : 0), (int)(255 * Math.Clamp(u < .5 ? 1.3 * u + .06 : 1.36 - 1.4 * u, 0, 1)));
                }
            }
        }
        Png(arquivo, w, h, rgb);
    }

    static (double[] X, int Taxa, bool Volta) Ler(string arquivo)
    {
        var b = File.ReadAllBytes(arquivo);
        int c = BitConverter.ToInt16(b, 22), taxa = BitConverter.ToInt32(b, 24), n = BitConverter.ToInt32(b, 40) / 2 / c;
        return (Enumerable.Range(0, n).Select(i => BitConverter.ToInt16(b, 44 + 2 * c * i) / 32768.0).ToArray(), taxa, b.Length > 44 + 2 * c * n);
    }

    // Letras de 3 por 5 pontos, em cinco linhas de três bits.
    const string Letras = "0123456789abcdefghijklmnopqrstuvwxyz_.- ";
    const string Traços = "75557 26227 71747 71717 55711 74717 74757 71111 75757 75717 25755 65656 34443 65556 74647 74644 34553 55755 72227 11152 55655 44447 57755 65555 25552 65644 25563 65655 34216 72222 55557 55552 55775 55255 55222 71247 00007 00002 00700 00000";
    static void Escrita(Action<int, int, int, int, int> ponto, int x, int y, string texto)
    {
        var formas = Traços.Split(' ');
        foreach (char c in texto)
        {
            int k = Letras.IndexOf(c);
            if (k >= 0)
                for (int i = 0; i < 5; i++)
                    for (int j = 0; j < 3; j++)
                        if ((formas[k][i] - '0' & (4 >> j)) != 0)
                            for (int s = 0; s < 4; s++) ponto(x + 2 * j + s % 2, y + 2 * i + s / 2, 255, 240, 200);
            x += 8;
        }
    }

    static void Png(string arquivo, int w, int h, byte[] rgb)
    {
        using var f = File.Create(arquivo);
        f.Write([0x89, 0x50, 0x4E, 0x47, 13, 10, 26, 10]);
        void Bloco(string tipo, byte[] dados)
        {
            var corpo = Encoding.ASCII.GetBytes(tipo).Concat(dados).ToArray();
            var quatro = new byte[4];
            BinaryPrimitives.WriteInt32BigEndian(quatro, dados.Length); f.Write(quatro);
            f.Write(corpo);
            uint crc = 0xFFFFFFFF;
            foreach (byte b in corpo) { crc ^= b; for (int i = 0; i < 8; i++) crc = (crc & 1) != 0 ? crc >> 1 ^ 0xEDB88320 : crc >> 1; }
            BinaryPrimitives.WriteUInt32BigEndian(quatro, ~crc); f.Write(quatro);
        }
        var cabeca = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(cabeca, w);
        BinaryPrimitives.WriteInt32BigEndian(cabeca.AsSpan(4), h);
        cabeca[8] = 8; cabeca[9] = 2;
        Bloco("IHDR", cabeca);
        using var m = new MemoryStream();
        using (var z = new ZLibStream(m, CompressionLevel.Fastest, true))
            for (int y = 0; y < h; y++) { z.WriteByte(0); z.Write(rgb, y * w * 3, w * 3); }
        Bloco("IDAT", m.ToArray());
        Bloco("IEND", []);
    }
}
