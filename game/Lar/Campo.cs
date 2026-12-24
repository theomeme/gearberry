using Godot;
using static Godot.Mathf;
namespace Gearberry;

// A mesma superfície orienta a câmera, as plantações e as trilhas.
static class Campo
{
    // Limites do passeio, marcados pela cerca.
    public const float Oeste = Terreno.LimiteOeste, Leste = 22, Norte = -29, Sul = 18;

    public static float Lago(float x, float z) => new Vector2((x - 13) / 6, (z - 11) / 4.5f).Length();

    public static float Altura(float x, float z)
    {
        if (x < -16) return 0;
        float lago = Lago(x, z);
        float borda = SmoothStep(16, 25, Abs(x)) + (z < 0 ? SmoothStep(29, 36, -z) : SmoothStep(10, 22, z));
        float natural = borda * (.95f + .7f * Sin(x * .35f) + .54f * Cos(z * .32f)) * SmoothStep(1.1f, 1.8f, lago) + (float)Nado.Leito(lago);
        return Praca.Altura(x, z, natural);
    }

    public static float Trilha(float x, float z)
    {
        float entrada = Max(Abs(x - .45f * Sin(z * .8f)), -z);
        float ramal = Max(Abs(z - 8.5f + .55f * Cos(x * .48f)), Abs(x) - (x < 0 ? 16 : 13));
        float predios = Max(Abs(Abs(x) - 13 - .45f * Sin(z)), Max(z - 8, -z - 2));
        float fundos = Max(Abs(x - 11.5f), Max(z - 1, -z - 11));
        float acesso = Max(Abs(z + 11.95f), Max(-x - 8.4f, x - 11.5f));
        float faixa = Max(Abs(z - 5.12f) * 2.15f, Abs(x + 5.4f) - 11);
        float estufa = Max(Abs(x - HortaSolar.Estufa.X), Max(z - 8.4f, HortaSolar.Estufa.Z - z));
        float poco = Max(Abs(z - 3.5f), Max(-x, x - 6));
        float mina = Max(Abs(x + 11.6f) - 2.5f, Abs(z - 12.1f) - 2.9f);
        return Min(mina, Min(Min(faixa, Min(estufa, poco)), Min(Min(fundos, acesso), Min(entrada, Min(ramal, predios)))));
    }

    // A paisagem usa a mesma cor, para a emenda depois da cerca não aparecer.
    public static float Ondulacao(float x, float z) => Sin(x * 1.7f + Cos(z)) * Cos(z * 1.2f);
    public static Color Grama(float x, float z) => new Color("6fac40").Lerp(new Color("9cc451"),
        .5f + .2f * Ondulacao(x, z) + .3f * Sin(x * .11f + 1.3f * Sin(z * .07f)) * Cos(z * .13f));

    // Malha de um metro para as linhas das redes e das obras.
    public static MeshInstance3D Malha()
    {
        var malha = new SurfaceTool();
        malha.Begin(Mesh.PrimitiveType.Triangles);
        int colunas = (int)(Leste - Oeste) + 1, fileiras = (int)(Sul - Norte) + 1;
        for (int j = 0; j < fileiras; j++)
            for (int i = 0; i < colunas; i++)
            {
                malha.AddVertex(new(Oeste + i, Altura(Oeste + i, Norte + j), Norte + j));
                if (i == 0 || j == 0) continue;
                int d = j * colunas + i, a = d - colunas - 1;
                malha.AddIndex(a); malha.AddIndex(a + 1); malha.AddIndex(d);
                malha.AddIndex(a); malha.AddIndex(d); malha.AddIndex(d - 1);
            }
        var linhas = new ShaderMaterial { Shader = GD.Load<Shader>("res://Lar/Grade.gdshader") };
        linhas.SetShaderParameter("limites", new Vector4(Oeste, Norte, Leste, Sul));
        return new() { Name = "Malha", Mesh = malha.Commit(), MaterialOverride = linhas, ExtraCullMargin = 4,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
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
                float ondulacao = Ondulacao(x, z);
                float margem = Min(Min(Trilha(x, z), Praca.Terra(x, z)), (Lago(x, z) - 1) * 6);
                malha.SetColor(new Color("e4b77c").Lerp(Grama(x, z), SmoothStep(.91f, 1.13f, margem + .09f * ondulacao)));
                malha.AddVertex(new(x, Altura(x, z), z));
                if (i == 0 || j == 0) continue;
                int d = j * (n + 1) + i, a = d - n - 2;
                malha.AddIndex(a); malha.AddIndex(a + 1); malha.AddIndex(d);
                malha.AddIndex(a); malha.AddIndex(d); malha.AddIndex(d - 1);
            }
        malha.GenerateNormals();
        // Nada fica embaixo do chão para receber a sombra dele, e desenhá-la custava até 1 ms por quadro.
        return new() { Name = "Chao", Mesh = malha.Commit(), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            MaterialOverride = new StandardMaterial3D { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true } };
    }
}
