using Godot;
using System.Collections.Generic;

// Retas e arcos de 90 graus, parametrizados por distância em metros.
// O vidro, a maçã e a área de passagem usam este mesmo caminho.
public sealed class CaminhoTubo
{
    private const float Curva = .39f;
    public const float EntradaX = -1.53f, EntradaY = .24f, BocaY = 1f;
    public static readonly float Passo = (Alimentador.Tigela.X - EntradaX) / 4;
    private readonly record struct Trecho(Vector3 Inicio, Vector3 Direcao, Vector3 Saida, float Fim);
    private readonly List<Trecho> _partes = new();
    public float Comprimento => _partes[^1].Fim;
    public float AntesDaQueda { get; }
    public static float Altura(int nivel) => Tubo.Altura + nivel;
    public Vector3 Entrada { get; }
    public Vector3 Tigela { get; }
    public static Vector3 Chao(Encaixe p) => new(EntradaX + p.X * Passo, 0, p.Z * Passo);
    public static Vector3 Posicao(Encaixe p) => new(EntradaX + p.X * Passo, Altura(p.Nivel), p.Z * Passo);

    public CaminhoTubo(Montagem? montagem)
    {
        Entrada = Chao(montagem?.Inicio ?? Montagem.Origem);
        Tigela = Chao(montagem?.Fim ?? Montagem.Destino);
        var pontos = new List<Vector3> { Entrada + Vector3.Up * EntradaY };
        if (montagem == null)
        {
            pontos.Add(Posicao(Montagem.Origem));
            pontos.Add(Posicao(Montagem.Destino));
        }
        else
        {
            // O nível de cada ponto define a altura do trecho que chega até ele.
            // A primeira coluna prolonga o elevador. As demais recebem uma curva em cada ponta.
            var origem = montagem.Inicio;
            if (montagem.Trechos > 0) origem = origem with { Nivel = montagem.Pontos[1].Nivel };
            pontos.Add(Posicao(origem));
            for (int i = 1; i <= montagem.Trechos; i++)
            {
                var destino = Posicao(montagem.Pontos[i]);
                var ultimo = pontos[^1];
                if (!Mathf.IsEqualApprox(ultimo.Y, destino.Y))
                    pontos.Add(new(ultimo.X, destino.Y, ultimo.Z));
                pontos.Add(destino);
            }
        }

        bool conectado = montagem == null || montagem.Conectada;
        if (conectado) pontos.Add(Tigela + Vector3.Up * BocaY);
        Vector3 inicio = pontos[0];
        float total = 0;
        for (int i = 1; i < pontos.Count; i++)
        {
            Vector3 direcao = (pontos[i] - pontos[i - 1]).Normalized();
            Vector3 saida = i == pontos.Count - 1 ? direcao : (pontos[i + 1] - pontos[i]).Normalized();
            bool curva = direcao.Dot(saida) < .5f;
            Vector3 fim = curva ? pontos[i] - direcao * Curva : pontos[i];
            total += inicio.DistanceTo(fim);
            _partes.Add(new(inicio, direcao, Vector3.Zero, total));
            if (conectado && i == pontos.Count - 2) AntesDaQueda = total + pontos[i].Y - Tubo.Altura;
            if (curva)
            {
                total += Curva * Mathf.Pi / 2;
                _partes.Add(new(fim, direcao, saida, total));
                inicio = pontos[i] + saida * Curva;
            }
            else inicio = fim;
        }
    }

    public (Vector3 centro, Vector3 tangente) Eixo(float distancia)
    {
        float anterior = 0;
        foreach (var p in _partes)
        {
            if (distancia <= p.Fim)
            {
                float d = distancia - anterior;
                if (p.Saida == Vector3.Zero) return (p.Inicio + d * p.Direcao, p.Direcao);
                float a = d / Curva;
                float s = Mathf.Sin(a), c = Mathf.Cos(a);
                return (p.Inicio + Curva * (s * p.Direcao + (1 - c) * p.Saida), c * p.Direcao + s * p.Saida);
            }
            anterior = p.Fim;
        }
        // Queda livre entre o último aro e a tigela.
        return (Tigela + Vector3.Up * (BocaY - (distancia - Comprimento)), Vector3.Down);
    }

    public Vector3 Desviar(Vector3 pos)
    {
        // Amostras do eixo impedem que o jogador atravesse os suportes ou as curvas.
        for (float d = .4f; d < Comprimento; d += .15f)
        {
            var eixo = Eixo(d).centro;
            if (eixo.Y >= 2.30f) continue;
            Vector3 delta = pos - eixo;
            delta.Y = 0;
            float distancia = delta.Length();
            if (distancia < .57f)
                pos += (distancia > .001f ? delta / distancia : Vector3.Back) * (.57f - distancia);
        }
        return pos;
    }
}
