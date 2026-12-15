using Godot;

// A casa ocupa três colunas do lado direito. A porta dá para a trilha da frente.
public static class CasaRural
{
    private const float Esquerda = 5.35f, Direita = 9.65f, Frente = 4.32f, Centro = 7.5f;
    private const string Parede = "ffe2ad", Madeira = "79442f", Guarnicao = "fff3cd", Verde = "227b72";

    public static void Construir(Node3D raiz, Formas f)
    {
        var casa = f.Grupo(raiz, "Casa", Vector3.Zero);
        MeshInstance3D Bloco(float x, float y, float z, float l, float a, float p, string cor) =>
            f.Caixa(casa, new(x, y, z), new(l, a, p), cor);
        for (int i = 0; i < 18; i++)
            Bloco(Centro, .045f, (i - 8.5f) * .48f, 4.46f, .14f, .47f, i % 2 == 0 ? "d1945d" : "e2ac71");
        Bloco(4.54f, .065f, 0, 1.65f, .14f, 3, "a05e36");
        Bloco(Centro, .08f, 4.56f, 2.22f, .16f, .59f, "c07b4a");
        for (int j = 0; j < 4; j++) Bloco(Centro, .012f, 5.14f + j * .49f, 1.68f, .055f, .42f, "edc693");
        Bloco(Centro, 1.53f, -Frente, 4.4f, 3.05f, .16f, Parede);
        Bloco(Direita, 1.53f, 0, .16f, 3.05f, 8.65f, Parede);
        Bloco(Centro, 2.77f, Frente, 4.4f, .55f, .16f, Parede);
        // Janela aberta para o pomar.
        Bloco(Esquerda, .29f, 0, .16f, .58f, 5.6f, Parede);
        Bloco(Esquerda, 2.87f, 0, .16f, .36f, 5.6f, Parede);
        Bloco(Esquerda, .58f, 0, .44f, .12f, 5.7f, Madeira);
        Bloco(Esquerda, 2.69f, 0, .26f, .15f, 5.7f, Madeira);
        foreach (int s in new[] { -1, 1 })
        {
            Bloco(Esquerda, 1.53f, s * 3.56f, .16f, 3.05f, 1.53f, Parede);
            Bloco(Esquerda, 1.55f, s * 2.79f, .24f, 2.99f, .14f, Madeira);
            Bloco(Esquerda, 1.64f, s * 2.48f, .18f, 2.16f, .48f, Verde);
            Bloco(Centro + s * 1.52f, 1.25f, Frente, 1.36f, 2.5f, .16f, Parede);
            Bloco(Centro + s * .86f, 1.3f, Frente, .14f, 2.6f, .32f, Madeira);
            foreach (float x in new[] { Esquerda, Direita }) Bloco(x, 1.54f, s * Frente, .22f, 3.1f, .23f, Madeira);
            float janela = Centro + s * 1.5f;
            Bloco(janela, 1.67f, 4.43f, .87f, 1.13f, .09f, Verde);
            Bloco(janela, 1.67f, 4.49f, .72f, .95f, .06f, "78c3d7");
            Bloco(janela, 1.67f, 4.53f, .06f, .99f, .06f, Guarnicao);
            Bloco(janela, 1.67f, 4.53f, .76f, .06f, .06f, Guarnicao);
            Bloco(janela, .97f, 4.55f, .95f, .25f, .32f, Madeira);
            for (int j = -2; j <= 2; j++)
            {
                f.Bola(casa, new(janela + j * .17f, 1.13f, 4.6f), new(.28f, .27f, .32f), "469537");
                f.Bola(casa, new(janela + j * .17f, 1.23f, 4.71f), Vector3.One * .16f, j % 2 == 0 ? "ff7554" : "ffcc39");
            }
            // Paredes do oitão e telhado de duas águas.
            for (int i = 0; i < 14; i++) Bloco(Centro, 3.04f + i * .091f, s * Frente, 4.4f - i * .31f, .1f, .17f, Parede);
            var telhado = Bloco(Centro + s * 1.25f, 3.62f, 0, 3.02f, .19f, 9.34f, "be4933");
            telhado.RotationDegrees = new(0, 0, -s * 30);
            for (int i = 0; i < 9; i++)
                Bloco(Centro + s * (.17f + i * .29f), 4.36f - i * .1674f, 0, .38f, .12f, 9.37f, i % 2 == 0 ? "df5f3f" : "d85638").RotationDegrees = telhado.RotationDegrees;
            Bloco(Centro + s * 1.25f, 3.61f, 4.69f, 3.08f, .21f, .13f, Guarnicao).RotationDegrees = telhado.RotationDegrees;
            Bloco(Centro, 2.99f, s * Frente, 4.5f, .17f, .32f, Madeira);
        }
        Bloco(Centro, 4.47f, 0, .3f, .19f, 9.51f, "993b2e");
        Bloco(8.63f, 4.11f, -2, .64f, 1.7f, .72f, "9c4934");
        Bloco(8.63f, 4.94f, -2, .82f, .25f, .89f, "f2cb99");
        Bloco(8.63f, 5.08f, -2, .54f, .04f, .6f, "543531");
        Bloco(Centro, 2.54f, Frente, 1.99f, .18f, .31f, Madeira);
        Bloco(Centro, 3.42f, 4.47f, .72f, .59f, .14f, Verde);
        f.Pata(casa, new(Centro, 3.35f, 4.55f), Guarnicao);
        Bloco(Centro, .13f, .32f, 2.2f, .04f, 4.35f, Verde);
        for (int i = -1; i <= 1; i += 2) Bloco(Centro, .153f, .32f + i * 1.95f, 2.12f, .02f, .11f, "ffd483");
        Bloco(9, .38f, -.75f, 1, .49f, 3.2f, Madeira);
        Bloco(9, .69f, -.75f, 1.03f, .26f, 3.23f, "ef9e40");
        Bloco(9.38f, 1, -.75f, .26f, .89f, 3.21f, "df7743");
        // Vaso no peitoril.
        f.Cilindro(casa, new(Esquerda, .77f, -1.77f), .34f, .28f, "db6542");
        for (int j = -2; j <= 2; j++)
            f.Bola(casa, new(Esquerda, 1f, -1.77f + j * .08f), new(.16f, .36f, .13f), j % 2 == 0 ? "76b635" : "399360").RotationDegrees = new(j * 24, 0, 0);
    }

    public static Vector3 Desviar(Vector3 p)
    {
        ParedeEm(Esquerda, 0, .16f, 8.64f);
        ParedeEm(Direita, 0, .16f, 8.64f);
        ParedeEm(Centro, -Frente, 4.4f, .16f);
        ParedeEm(Centro - 1.52f, Frente, 1.4f, .16f);
        ParedeEm(Centro + 1.52f, Frente, 1.4f, .16f);
        return p;

        void ParedeEm(float x, float z, float l, float c)
        {
            float dx = p.X - x, dz = p.Z - z;
            float a = l / 2 + .22f - Mathf.Abs(dx), b = c / 2 + .22f - Mathf.Abs(dz);
            if (a <= 0 || b <= 0) return;
            if (a < b) p.X += dx < 0 ? -a : a;
            else p.Z += dz < 0 ? -b : b;
        }
    }
}
