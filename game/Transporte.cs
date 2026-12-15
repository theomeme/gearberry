using Godot;
using System.Collections.Generic;

// A mesma curva guia o recurso e o vidro. As esteiras têm uma base circular nas esquinas.
public sealed class Transporte
{
    private readonly Node3D _raiz;
    private readonly Curve3D _curva = new() { BakeInterval = .035f };
    private readonly float _comprimento;
    private readonly List<(Node3D, Vector3)> _setas = new();
    private readonly List<Vector3> _obstaculos = new();
    private readonly bool _esteira;

    public Transporte(Node3D pai, Formas f, int[] casas, int tipo, System.Func<int,Vector3>? chao = null, bool agua = false)
    {
        _esteira = tipo == Ligacao.Esteira;
        _raiz = f.Grupo(pai, _esteira ? "Esteira" : "Tubo", Vector3.Zero);
        float h = tipo switch { 1 => .58f, 2 => .95f, 3 => 1.55f, _ => 2.55f };
        bool rede = chao != null;
        chao ??= Fazenda.Chao;
        Vector3 P(int i) => chao(casas[i]) + Vector3.Up * h;
        int fim = casas.Length - 1;
        float recuo = fim == 1 ? .32f : .47f;
        var inicio = P(0).MoveToward(P(1), recuo);
        var destino = P(fim).MoveToward(P(fim - 1), recuo);
        const float raio = .4f;
        const float controle = raio * .552285f; // arco de 90 graus aproximado por Bézier
        if (h > 1.2f)
        {
            _curva.AddPoint(inicio with { Y = .75f });
            var dir = (P(1) - P(0)).Normalized();
            _curva.AddPoint(inicio + Vector3.Down * raio, Vector3.Zero, Vector3.Up * controle);
            _curva.AddPoint(inicio + dir * raio, -dir * controle);
        }
        else _curva.AddPoint(inicio);
        for (int i = 1; i < fim; i++)
        {
            var p = P(i);
            var a = (P(i - 1) - p).Normalized();
            var b = (P(i + 1) - p).Normalized();
            if (a != -b)
            {
                _curva.AddPoint(p + a * .42f, Vector3.Zero, -a * .232f);
                _curva.AddPoint(p + b * .42f, -b * .232f, Vector3.Zero);
                if (_esteira)
                {
                    f.Cilindro(_raiz, p + Vector3.Down * .32f, 1.03f, .17f, "205156");
                    f.Cilindro(_raiz, p + Vector3.Down * .23f, .95f, .05f, "34454d");
                }
            }
            if (i % 2 == 1)
            {
                f.Cilindro(_raiz, p with { Y = .08f }, .46f, .16f, "224851");
                float topo = h - .25f;
                f.Cilindro(_raiz, p with { Y = topo / 2 }, .17f, topo, "b46a38");
                _obstaculos.Add(p);
            }
        }
        if (h > 1.2f)
        {
            var dir = (P(fim - 1) - P(fim)).Normalized();
            _curva.AddPoint(destino + dir * raio, Vector3.Zero, -dir * controle);
            _curva.AddPoint(destino + Vector3.Down * raio, Vector3.Up * controle);
            _curva.AddPoint(destino with { Y = .75f });
        }
        else _curva.AddPoint(destino);
        _comprimento = _curva.GetBakedLength();
        if (_esteira)
        {
            for (int i = 0; i < fim; i++)
            {
                Vector3 dir = (P(i + 1) - P(i)).Normalized();
                var meio = (P(i) + P(i + 1)) / 2;
                var m = f.Grupo(_raiz, "Correia", meio);
                m.Rotation = new(0, Mathf.Atan2(-dir.Z, dir.X), 0);
                f.Caixa(m, new(0, -.335f, 0), new(1.5f, .2f, .83f), "204b50");
                f.Caixa(m, new(0, -.25f, 0), new(1.5f, .09f, .66f), "33474b");
                for (int j = -1; j <= 1; j += 2)
                    f.Caixa(m, new(0, -.198f, j * .386f), new(1.14f, .11f, .095f), "f5a330");
                for (int j = -1; j <= 1; j++)
                {
                    var seta = f.Grupo(m, "Seta", new(.5f * j, -.19f, 0));
                    for (int lado = -1; lado <= 1; lado += 2)
                        f.Caixa(seta, new(0, 0, lado * .083f), new(.07f, .035f, .23f), "ffdf8a").RotationDegrees = new(0, lado * -32, 0);
                    _setas.Add((seta, seta.Position));
                }
            }
        }
        else
        {
            var vidro = Tubo.CriarVidro(Eixo, _comprimento);
            if (rede) ((ShaderMaterial)vidro.MaterialOverride).SetShaderParameter("realce", .12f);
            _raiz.AddChild(vidro);
            int n = Mathf.Max(1, Mathf.RoundToInt(_comprimento / 1.7f));
            for (int j = 0; j <= n; j++)
            {
                var (p, t) = Eixo(Mathf.Lerp(.09f, _comprimento - .09f, (float)j / n));
                var junta = f.Grupo(_raiz, "Aro", p);
                junta.Quaternion = new Quaternion(Vector3.Up, t);
                foreach (int k in new[] { -1, 0, 1 })
                    junta.AddChild(new MeshInstance3D
                    {
                        Mesh = new TorusMesh { InnerRadius = .27f, OuterRadius = k == 0 ? .369f : .342f, Rings = 24, RingSegments = 10 },
                        Position = Vector3.Up * k * .065f,
                        Scale = new(1, k == 0 ? 1.7f : .85f, 1),
                        MaterialOverride = f.Cor(agua ? (k == 0 ? "14568a" : "55d9ff") : k == 0 ? "1d595d" : "ffbc3d")
                    });
            }
        }
        for (float d = 0; d < _comprimento; d += .23f)
        {
            var p = _curva.SampleBaked(d);
            if (p.Y < 2.25f) _obstaculos.Add(p);
        }
    }

    private (Vector3, Vector3) Eixo(float d) =>
        (_curva.SampleBaked(d), (_curva.SampleBaked(Mathf.Min(_comprimento, d + .02f)) - _curva.SampleBaked(Mathf.Max(0, d - .02f))).Normalized());

    public Vector3 Posicao(float u) => _curva.SampleBaked(u * _comprimento);
    public void Animar(float tempo)
    {
        foreach (var (seta, p) in _setas) seta.Position = p + Vector3.Right * (Mathf.PosMod(tempo * 2.72f, .5f) - .25f);
    }

    public float DistanciaNaTela(Camera3D camera, Vector2 mouse)
    {
        float menor = float.PositiveInfinity;
        for (float d = 0; d < _comprimento; d += .12f)
        {
            var p = _curva.SampleBaked(d);
            if (_esteira) p.Y -= .2f;
            menor = Mathf.Min(menor, camera.UnprojectPosition(p).DistanceTo(mouse));
        }
        return menor;
    }

    public Vector3 Desviar(Vector3 pos)
    {
        foreach (var p in _obstaculos)
        {
            var d = pos - p; d.Y = 0;
            if (d.Length() < .58f) pos += (d.IsZeroApprox() ? Vector3.Back : d.Normalized()) * (.58f - d.Length());
        }
        return pos;
    }

    public void Remover()
    {
        _raiz.Visible = false;
        _raiz.QueueFree();
        _curva.Dispose();
    }
}
