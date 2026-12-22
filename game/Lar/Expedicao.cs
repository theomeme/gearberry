using Godot;
using static Gearberry.Oficina;

namespace Gearberry;

public sealed class Expedicao
{
    readonly Node3D[] caixas = new Node3D[Celeiro.Capacidade];
    readonly Node3D carga;
    readonly Label3D placa, esquerda, direita;
    readonly Oficina f = new(simples: true);
    (int estoque, int cozinha, int oficina, bool carga) anterior = (-1,0,0,false);

    public Expedicao(Node3D pai)
    {
        var baseLocal = Grupo(pai, "Celeiro", new(16,0,-6), Mathf.RadToDeg(-.13f));
        var cais = Grupo(baseLocal, "Expedicao", new(0,0,4.55f));
        placa = HortaSolar.Placa(cais, new(0,3.18f,0));
        esquerda = HortaSolar.Placa(cais, new(-2.32f,2.04f,0));
        direita = HortaSolar.Placa(cais, new(2.32f,2.04f,0));
        for (int lado = 0; lado < 2; lado++)
        {
            float x = lado == 0 ? -2.32f : 2.32f;
            var cor = lado == 0 ? "20746b" : "b4562b";
            foreach (float dx in new[] { -1.03f, 1.03f })
                f.Caixa(cais, new(x+dx,.91f,0), new(.12f,1.82f,.66f), Madeira);
            for (int i = 0; i < 3; i++)
                f.Caixa(cais, new(x,.12f+i*.79f,0), new(2.26f,.13f,.78f), cor);
            for (int i = 0; i < 6; i++)
                caixas[2*i+lado] = Caixa(cais, new(x+(i%3-1)*.64f,.19f+i/3*.79f,0));
        }
        f.Caixa(cais, new(0,2.27f,0), new(5,.1f,.42f), "20746b");
        for (int i = -9; i <= 9; i++)
            f.Caixa(cais, new(i*.25f,2.33f,0), new(.17f,.06f,.44f), Pinho);
        carga = Caixa(cais, default);
        carga.Scale = Vector3.One * .78f;
    }

    Node3D Caixa(Node3D pai, Vector3 pos)
    {
        var g = Grupo(pai, "Caixote", pos);
        f.Caixa(g, new(0,.16f,0), new(.55f,.32f,.53f), Pinho);
        foreach (float y in new[] { .05f, .29f })
            f.Caixa(g, new(0,y,0), new(.59f,.075f,.57f), Madeira);
        f.Elipsoide(g, new(0,.36f,0), new(.39f,.32f,.39f), "ffae32");
        foreach (int lado in new[] { -1, 1 })
            f.Elipsoide(g, new(.09f*lado,.54f,0), new(.26f,.12f,.13f), "80bb40").RotateZ(lado*.58f);
        return g;
    }

    public void Atualizar(Fazenda fazenda)
    {
        var c = fazenda.Celeiro;
        var destino = c.Automatico && c.Estoque > 0 ? c.Destino(fazenda.Maquinas) : null;
        var atual = (c.Estoque, c.ParaCozinha, c.ParaOficina, destino != null);
        if (anterior != atual)
        {
            anterior = atual;
            placa.Text = $"CELEIRO   ·   {c.Estoque}/{Celeiro.Capacidade}";
            esquerda.Text = $"Cozinha  ·  {c.ParaCozinha}";
            direita.Text = $"Oficina  ·  {c.ParaOficina}";
            carga.Visible = destino != null;
            int guardadas = c.Estoque - (carga.Visible ? 1 : 0);
            for (int i = 0; i < caixas.Length; i++) caixas[i].Visible = i < guardadas;
        }
        if (destino == null) return;
        float t = (float)((c.Espera + fazenda.Fracao) / Celeiro.Intervalo);
        carga.Position = new((destino.Tipo == Tipo.Cozinha ? -2.32f : 2.32f) * t, 2.36f, 0);
    }
}
