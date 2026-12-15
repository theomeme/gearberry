using Godot;
using System.Collections.Generic;

// A superfície do vidro e as duas maçãs usam o mesmo eixo, medido em metros.
public sealed class Tubo
{
    public const float Altura = 1.40f;
    private const float EntradaY = CaminhoTubo.EntradaY;
    private const float BocaY = CaminhoTubo.BocaY, Raio = .295f;
    public CaminhoTubo Caminho { get; }
    private readonly Formas _f;
    private readonly MeshInstance3D? _sinal;
    private readonly List<Vector3> _postes = new();
    public Node3D Raiz { get; }

    public Tubo(Node3D pai, Formas f, Montagem? montagem = null)
    {
        _f = f;
        Caminho = new CaminhoTubo(montagem);
        Raiz = f.Grupo(pai, montagem == null ? "Tubo de vidro" : "Minha montagem", Vector3.Zero);
        Raiz.AddChild(CriarVidro(Caminho));
        Junta(Caminho.Entrada + Vector3.Up * .49f, false);
        Junta(Caminho.Tigela + Vector3.Up * BocaY, false);
        if (montagem == null)
        {
            Suporte(new(-.93f, Altura, 0), false);
            Suporte(new(.89f, Altura, 0), false);
            _sinal = f.Bola(Raiz, new(.89f, .90f, .14f), new(.096f, .096f, .036f), "ffbb30");
        }
        else
        {
            // Reserve as duas pontas para as máquinas. Um pé junto à tigela atravessaria a borda.
            for (int i = 2; i <= montagem.Trechos; i += 2)
            {
                var a = CaminhoTubo.Posicao(montagem.Pontos[i - 1]);
                var b = CaminhoTubo.Posicao(montagem.Pontos[i]);
                a.Y = b.Y;
                var centro = (a + b) / 2;
                if (!montagem.Pontos[i].MesmaColuna(montagem.Fim))
                    Suporte(centro, a.X == b.X);
            }
        }
    }

    public void Atualizar(Lanche lanche, Node3D fruta, Node3D entrega)
    {
        float progresso = Mathf.InverseLerp(Lanche.Entrada, Lanche.Saida, lanche.FrutaX);
        fruta.Position = Caminho.Eixo(progresso * Caminho.AntesDaQueda).centro;
        fruta.Scale = new(1, .88f, 1);
        float t = lanche.TigelaCheia ? 1 : lanche.Queda;
        float fim = Caminho.Comprimento + BocaY - Alimentador.AlturaFruta;
        // A maçã entra na curva com velocidade e acelera na descida.
        entrega.Position = Caminho.Eixo(Mathf.Lerp(Caminho.AntesDaQueda, fim, .53f * t + .47f * t * t)).centro;
        entrega.Scale = new(1, Mathf.Lerp(.88f, 1, t), 1);
        entrega.Rotation = new(0, 0, -.32f * Mathf.Sin(Mathf.Pi * t));
        if (_sinal != null) _sinal.MaterialOverride = _f.Cor(lanche.Bloqueado ? "ff7137" : lanche.Ligado ? "a5fc54" : "ffd16c");
    }

    public Vector3 Desviar(Vector3 pos)
    {
        pos = Caminho.Desviar(pos);
        foreach (var poste in _postes)
        {
            var delta = new Vector3(pos.X - poste.X, 0, pos.Z - poste.Z);
            if (delta.Length() < .35f)
                pos += (delta.IsZeroApprox() ? Vector3.Back : delta.Normalized()) * (.35f - delta.Length());
        }
        return pos;
    }

    public static MeshInstance3D CriarVidro(CaminhoTubo caminho, float inicio = .49f - EntradaY, bool previa = false)
        => CriarVidro(caminho.Eixo, caminho.Comprimento, inicio, previa);

    public static MeshInstance3D CriarVidro(System.Func<float, (Vector3 centro, Vector3 tangente)> eixo,
        float comprimento, float inicio = 0, bool previa = false)
    {
        // Cada seção circular fica perpendicular à trajetória da maçã.
        int secoes = Mathf.Max(2, Mathf.CeilToInt((comprimento - inicio) * 26));
        const int lados = 40;
        Vector3 anterior = eixo(inicio).tangente;
        Vector3 lateral = Mathf.Abs(anterior.Z) < .9f ? Vector3.Back : Vector3.Right;
        lateral = anterior.Cross(lateral).Cross(anterior).Normalized();
        using var malha = new SurfaceTool();
        malha.Begin(Mesh.PrimitiveType.Triangles);
        for (int i = 0; i <= secoes; i++)
        {
            float d = Mathf.Lerp(inicio, comprimento, (float)i / secoes);
            var (centro, tangente) = eixo(d);
            // Transporta a seção circular pela curva sem torcer o tubo nas mudanças de eixo.
            lateral = (new Quaternion(anterior, tangente) * lateral).Normalized();
            anterior = tangente;
            Vector3 cima = lateral.Cross(tangente);
            for (int j = 0; j < lados; j++)
            {
                float a = Mathf.Tau * j / lados;
                Vector3 normal = Mathf.Cos(a) * cima + Mathf.Sin(a) * lateral;
                malha.SetNormal(normal);
                malha.AddVertex(centro + Raio * normal);
                if (i == 0) continue;
                int p = (i - 1) * lados + j;
                int q = (i - 1) * lados + (j + 1) % lados;
                malha.AddIndex(p);
                malha.AddIndex(p + lados);
                malha.AddIndex(q);
                malha.AddIndex(q);
                malha.AddIndex(p + lados);
                malha.AddIndex(q + lados);
            }
        }
        return new MeshInstance3D
        {
            Name = previa ? "Prévia" : "Vidro", Mesh = malha.Commit(),
            MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>(previa ? "res://Previa.gdshader" : "res://Vidro.gdshader") },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        };
    }

    private void Junta(Vector3 centro, bool horizontal, bool longitudinal = false)
    {
        var junta = _f.Grupo(Raiz, "Junta", centro);
        if (horizontal) junta.RotationDegrees = longitudinal ? new(90, 0, 0) : new(0, 0, -90);
        Aro(0, .369f, 1.72f, "225766");
        Aro(-.064f, .347f, .64f, "ffb132");
        Aro(.064f, .347f, .64f, "ffb132");
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.Tau / 8;
            _f.Bola(junta, new(.366f * Mathf.Sin(a), 0, .366f * Mathf.Cos(a)), Vector3.One * .045f, "ffdb8b");
        }

        // A sombra da conexão sobre os olhos encobre a expressão do Pingo.
        if (!horizontal && centro.Y == BocaY)
            foreach (MeshInstance3D peca in junta.GetChildren())
                peca.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;

        void Aro(float y, float raio, float espessura, string cor)
        {
            junta.AddChild(new MeshInstance3D
            {
                Mesh = new TorusMesh { InnerRadius = .273f, OuterRadius = raio },
                Scale = new(1, espessura, 1), Position = new(0, y, 0), MaterialOverride = _f.Cor(cor)
            });
        }
    }

    private void Suporte(Vector3 centro, bool longitudinal)
    {
        Junta(centro, true, longitudinal);
        var p = _f.Grupo(Raiz, "Suporte", new(centro.X, 0, centro.Z));
        _postes.Add(centro);
        float extra = centro.Y - Altura;
        if (longitudinal) p.RotationDegrees = new(0, 90, 0);
        _f.Caixa(p, new(0, .53f + extra/2, 0), new(.165f, 1.05f + extra, .19f), "a9552c");
        _f.Caixa(p, new(0, .53f + extra/2, .095f), new(.128f, .85f + extra, .015f), "d88a42");
        _f.Caixa(p, new(0, .055f, 0), new(.39f, .11f, .61f), "194556");
        foreach (int lado in new[] { -1, 1 })
        {
            _f.Cilindro(p, new(0, .12f, lado * .24f), .07f, .033f, "ffd678");
            _f.Caixa(p, new(0, .845f + extra, lado * .15f), new(.11f, .37f, .074f), "b66a30")
                .RotationDegrees = new(lado * 39, 0, 0);
        }
        _f.Caixa(p, new(0, .17f, 0), new(.23f, .14f, .26f), "227274");
        _f.Caixa(p, new(0, .245f, 0), new(.234f, .032f, .265f), "f7b33c");
        _f.Caixa(p, new(0, .91f + extra, 0), new(.23f, .16f, .266f), "225766");
        _f.Caixa(p, new(0, 1.02f + extra, 0), new(.24f, .11f, .53f), "247979");
    }
}
