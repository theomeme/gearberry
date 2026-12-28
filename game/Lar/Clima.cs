using Godot;
using System.Collections.Generic;
using static Godot.Mathf;

namespace Gearberry;

// Céu, neblina, luz e chuva em um só lugar. A simulação informa apenas se está chovendo.
public sealed class Clima
{
    static readonly Color Sol = new("ffdcae"), SolFraco = new("b4cde8"), Longe = new("bcdcef"), LongeMolhado = new("8c9ea9"),
        Submersa = new("2c8f98"), SubmersaMolhada = new("3b6872");
    readonly Environment ambiente;
    readonly DirectionalLight3D luz;
    readonly ShaderMaterial ceu, gotas;
    readonly Material nuvens;
    readonly MultiMeshInstance3D chuva;
    readonly float sombra;
    float molhado = -1, recuoAnterior = -1;
    bool submersoAntes;

    // De sol, em 0, a chuva, em 1.
    public float Molhado => Max(0, molhado);

    public Clima(Node3D pai, Environment ambiente, DirectionalLight3D luz, Material nuvens)
    {
        this.ambiente = ambiente;
        this.luz = luz;
        this.nuvens = nuvens;
        sombra = luz.DirectionalShadowMaxDistance;
        ceu = new ShaderMaterial { Shader = GD.Load<Shader>("res://Lar/Ceu.gdshader") };
        ceu.SetShaderParameter("sol", luz.Transform.Basis.Z);
        ambiente.BackgroundMode = Environment.BGMode.Sky;
        ambiente.Sky = new Sky { SkyMaterial = ceu, RadianceSize = Sky.RadianceSizeEnum.Size32 };
        ambiente.ReflectedLightSource = Environment.ReflectionSource.Disabled;
        // Só o que está longe perde contraste. As sombras perto do jogador continuam nítidas.
        ambiente.FogMode = Environment.FogModeEnum.Depth;
        ambiente.FogSkyAffect = 0;
        ambiente.FogSunScatter = .12f;

        gotas = new ShaderMaterial { Shader = GD.Load<Shader>("res://Lar/Chuva.gdshader") };
        Cobrir([]);
        const int Gotas = 3200;
        var sorte = new System.Random(77);
        var lote = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true,
            Mesh = new BoxMesh { Size = new(.011f, .32f, .011f) }, InstanceCount = Gotas
        };
        for (int i = 0; i < Gotas; i++)
        {
            lote.SetInstanceTransform(i, Transform3D.Identity);
            lote.SetInstanceCustomData(i, new(sorte.NextSingle(), sorte.NextSingle(), sorte.NextSingle(), sorte.NextSingle()));
        }
        chuva = new MultiMeshInstance3D
        {
            Name = "Chuva", Multimesh = lote, MaterialOverride = gotas, Visible = false,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new(new(-400, -1, -400), new(800, 80, 800))
        };
        pai.AddChild(chuva);
        Pintar(0);
    }

    // Casa, abrigo, celeiro, estufa principal, barraca da feira e loja de enfeites. Depois deles, os galpões da partida.
    static readonly Vector4[] telhados =
        [new(-6.9f, -9.3f, 11.3f, .3f), new(-6.5f, -11.5f, 2.9f, -8.9f), new(12, -10.4f, 20.2f, -1.6f), new(-17.9f, .6f, -13.9f, 4.7f), new(-5.6f, 19.5f, -2.45f, 24.5f),
        new(1.25f, 21.9f, 2.95f, 24.8f)];

    public void Cobrir(List<Area> galpoes)
    {
        List<Vector4> todos = [.. telhados];
        foreach (var g in galpoes) todos.Add(new(g.X0, g.Z0, g.X1, g.Z1));
        gotas.SetShaderParameter("quantas", todos.Count);
        while (todos.Count < telhados.Length + Galpao.Maximo) todos.Add(default);
        gotas.SetShaderParameter("cobertas", todos.ToArray());
    }

    // A primeira chamada depois de abrir uma partida não faz transição.
    public void Reiniciar() => molhado = -1;

    // A câmera aérea informa a distância até o chão. A neblina e as sombras começam depois dela.
    // Dentro do lago, a mesma neblina faz a água fechar a vista em poucos metros.
    public void Atualizar(bool chovendo, float dt, Vector3 centro, float recuo = 0, bool submerso = false)
    {
        bool aereo = recuo > 0;
        gotas.SetShaderParameter("centro", centro);
        gotas.SetShaderParameter("lado", aereo ? 58f : 34f);
        gotas.SetShaderParameter("espessura", aereo ? 3f : 1f);
        float alvo = chovendo ? 1 : 0;
        if (molhado == alvo && recuo == recuoAnterior && submerso == submersoAntes) return;
        recuoAnterior = recuo;
        submersoAntes = submerso;
        luz.DirectionalShadowMaxDistance = aereo ? Clamp(recuo * 1.9f, sombra, 330) : sombra;
        // Do alto, tudo está quase à mesma distância. Um mapa só tem a mesma nitidez e custa menos que quatro.
        luz.DirectionalShadowMode = aereo ? DirectionalLight3D.ShadowMode.Orthogonal : DirectionalLight3D.ShadowMode.Parallel4Splits;
        Pintar(molhado < 0 ? alvo : MoveToward(molhado, alvo, dt / 1.8f), recuo);
    }

    void Pintar(float quanto, float recuo = 0)
    {
        molhado = quanto;
        chuva.Visible = molhado > 0 && !submersoAntes;
        gotas.SetShaderParameter("forca", molhado);
        ceu.SetShaderParameter("chuva", molhado);
        ((ShaderMaterial)nuvens).SetShaderParameter("chuva", molhado);
        luz.LightEnergy = Lerp(1.16f, .62f, molhado);
        luz.LightColor = Sol.Lerp(SolFraco, molhado);
        ambiente.FogLightColor = Longe.Lerp(LongeMolhado, molhado);
        ambiente.FogDepthBegin = recuo + Lerp(70, 6, molhado);
        ambiente.FogDepthEnd = recuo + Lerp(700, 210, molhado);
        ambiente.FogDepthCurve = Lerp(1, .8f, molhado);
        ambiente.FogDensity = Lerp(.7f, .97f, molhado);
        ambiente.FogSkyAffect = submersoAntes ? 1 : 0;
        if (!submersoAntes) return;
        ambiente.FogLightColor = Submersa.Lerp(SubmersaMolhada, molhado);
        ambiente.FogDepthBegin = 0;
        ambiente.FogDepthEnd = 13;
        ambiente.FogDepthCurve = .75f;
        ambiente.FogDensity = .98f;
    }
}
