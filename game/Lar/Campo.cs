using Godot;
using static Godot.Mathf;
namespace Gearberry;

// A mesma superfície orienta a câmera, as plantações e as trilhas.
static class Campo
{
    public static float Lago(float x, float z) => new Vector2((x - 13) / 6, (z - 11) / 4.5f).Length();

    public static float Altura(float x, float z)
    {
        if (x < -16) return 0;
        float borda = SmoothStep(16, 25, Abs(x)) + (z < 0 ? SmoothStep(29, 36, -z) : SmoothStep(10, 22, z));
        return borda * (.95f + .7f * Sin(x * .35f) + .54f * Cos(z * .32f))
            * SmoothStep(1.1f, 1.8f, Lago(x, z)) - .8f * (1 - SmoothStep(.75f, 1.12f, Lago(x, z)));
    }

    public static float Trilha(float x, float z)
    {
        float entrada = Max(Abs(x - .45f * Sin(z * .8f)), -z);
        float ramal = Max(Abs(z - 8.5f + .55f * Cos(x * .48f)), Abs(x) - (x < 0 ? 16 : 13));
        float predios = Max(Abs(Abs(x) - 13 - .45f * Sin(z)), Max(z - 8, -z - 2));
        float fundos = Max(Abs(x - 11.5f), Max(z - 1, -z - 11));
        float acesso = Max(Abs(z + 11.95f), Max(-x - 2.9f, x - 11.5f));
        float faixa = Max(Abs(z - 5.12f) * 2.15f, Abs(x + 5.4f) - 11);
        float estufa = Max(Abs(x - HortaSolar.Estufa.X), Max(z - 8.4f, HortaSolar.Estufa.Z - z));
        float poco = Max(Abs(z - 3.5f), Max(-x, x - 6));
        float mina = Max(Abs(x + 11.6f) - 2.5f, Abs(z - 12.1f) - 2.9f);
        return Min(mina, Min(Min(faixa, Min(estufa, poco)), Min(Min(fundos, acesso), Min(entrada, Min(ramal, predios)))));
    }

    public static MeshInstance3D Chao()
    {
        var malha = new SurfaceTool();
        malha.Begin(Mesh.PrimitiveType.Triangles);
        const int n = 320;
        for (int j = 0; j <= n; j++)
            for (int i = 0; i <= n; i++)
            {
                float x = (i - n / 2) * .25f - Max(0,80-i)*1.85f, z = (j - n / 2) * .25f;
                float ondulacao = Sin(x * 1.7f + Cos(z)) * Cos(z * 1.2f);
                var grama = new Color("85b94b").Lerp(new Color("adc95d"), .5f + .32f * ondulacao);
                float margem = Min(Trilha(x, z), (Lago(x, z) - 1) * 6);
                malha.SetColor(new Color("e4b77c").Lerp(grama, SmoothStep(.91f, 1.13f, margem + .09f * ondulacao)));
                malha.AddVertex(new(x, Altura(x, z), z));
                if (i == 0 || j == 0) continue;
                int d = j * (n + 1) + i, a = d - n - 2;
                malha.AddIndex(a); malha.AddIndex(a + 1); malha.AddIndex(d);
                malha.AddIndex(a); malha.AddIndex(d); malha.AddIndex(d - 1);
            }
        malha.GenerateNormals();
        return new() { Mesh = malha.Commit(), MaterialOverride = new StandardMaterial3D { VertexColorUseAsAlbedo = true } };
    }
}
