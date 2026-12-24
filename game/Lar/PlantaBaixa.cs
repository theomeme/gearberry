using System;

namespace Gearberry;

// Planta da casa em metros a partir do centro da sala. O passeio, a gravação e os testes leem
// os mesmos pisos e móveis. As passagens ficam no mesmo eixo da porta até o quintal.
public static class PlantaBaixa
{
    public const float X = -1.8f, Z = -4.65f;
    public const float Passagem = 1.8f, Folga = .27f, FolgaRedonda = .2f;

    readonly record struct Area(float Oeste, float Norte, float Leste, float Sul)
    {
        public bool Tem(float x, float z, float folga = 0) =>
            x > Oeste - folga && x < Leste + folga && z > Norte - folga && z < Sul + folga;
    }

    // Onde os olhos do jogador podem estar, já com a distância das paredes.
    static readonly Area[] pisos =
    [
        new(-4.2f, -3.64f, 4.24f, 3.62f),
        new(4.2f, -.95f, 5, .95f),
        new(4.96f, -3.64f, 12.2f, 3.62f),
        new(Passagem - .67f, 3.6f, Passagem + .67f, 4.36f),
        new(Passagem - .67f, -4.4f, Passagem + .67f, -3.6f),
        new(-4.1f, -6.34f, 4.1f, -4.32f),
        new(Passagem - .76f, -7.1f, Passagem + .76f, -6.3f)
    ];

    // Contorno das peças montadas em Mobiliario.cs, SalaDosPets.cs e MesaDosMochis.cs.
    static readonly Area[] moveis =
    [
        new(-4.5f, -3.75f, -3.6f, .7f),        // cozinha
        new(-2.51f, -3.81f, -.19f, -2.97f),    // banco da janela
        new(-3.72f, 2.95f, -1.24f, 3.87f),     // sofá da sala
        new(-2.72f, .63f, -2.24f, 1.11f),      // cadeira do fundo
        new(-1.76f, 1.68f, -1.28f, 2.16f),     // cadeira ao lado da mesa
        new(3.59f, -3.68f, 4.45f, -1.54f),     // bancada da oficina
        new(3.26f, -2.86f, 3.76f, -2.36f),     // banqueta
        new(8.11f, 2.76f, 11.93f, 3.87f),      // camas
        new(10.06f, 1.4f, 10.88f, 2.95f),      // rampa
        new(9.85f, -3.89f, 12.13f, -2.94f),    // sofá do Mochi azul
        new(11.8f, -2.7f, 12.44f, -1.3f),      // estante baixa
        new(7.1f, -3.88f, 8.82f, -2.83f),      // comedouro
        new(4.7f, 1.45f, 5.44f, 3.9f),         // roletes da mesa dos Mochis
        new(-2.51f, -5.05f, -.19f, -4.09f)     // banco da varanda
    ];

    static readonly (float X, float Z, float Raio)[] redondos =
    [
        (-2.48f, 1.92f, .77f), (.29f, -3.43f, .31f), (3.65f, 2.8f, .44f), (-3.9f, -6, .37f), (3.9f, -6, .37f),
        (12.06f, 1.47f, .34f), (5.91f, 3.24f, .46f), (6.28f, -3.42f, .26f), (5.95f, 1.75f, .56f)
    ];

    // Contorno das paredes e do piso da varanda.
    public static bool Ocupa(float x, float z) =>
        x is >= -4.94f and <= 12.94f && z is >= -4.34f and <= 4.34f || MathF.Abs(x) <= 4.9f && z is >= -6.99f and <= -4;

    static bool NoPiso(float x, float z)
    {
        foreach (var piso in pisos) if (piso.Tem(x, z)) return true;
        return false;
    }

    // A soleira do quintal já conta como área externa.
    public static bool Dentro(float x, float z) => z is <= 4 and >= -6.34f && NoPiso(x, z);

    public static bool Livre(float x, float z)
    {
        if (!NoPiso(x, z)) return false;
        foreach (var movel in moveis) if (movel.Tem(x, z, Folga)) return false;
        foreach (var (cx, cz, raio) in redondos)
            if ((x - cx) * (x - cx) + (z - cz) * (z - cz) < (raio + FolgaRedonda) * (raio + FolgaRedonda)) return false;
        return true;
    }

    // Uma gravação antiga pode ter terminado onde agora existe um móvel.
    public static (float X, float Z)? MaisPerto(float x, float z, Func<float, float, bool> livre, float alcance = 4)
    {
        if (livre(x, z)) return (x, z);
        for (float raio = .05f; raio <= alcance; raio += .05f)
            for (int i = 0; i < 32; i++)
            {
                float a = i * MathF.Tau / 32, px = x + raio * MathF.Cos(a), pz = z + raio * MathF.Sin(a);
                if (livre(px, pz)) return (px, pz);
            }
        return null;
    }
}
