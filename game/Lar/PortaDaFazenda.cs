using Godot;
using static Gearberry.Oficina;
namespace Gearberry;

public sealed class PortaDaFazenda
{
    readonly Node3D marco, esquerda, direita;

    // De fechada, em 0, a aberta, em 1.
    public float Abertura { get; private set; }
    public bool Abrindo { get; private set; }
    public Vector3 Lugar => marco.GlobalPosition + Vector3.Up * 1.2f;

    public PortaDaFazenda(Node3D casa, Oficina f)
    {
        marco = Grupo(casa, "PortaVerde", new(1.8f, 0, 4));
        foreach (int s in new[] { -1, 1 })
        {
            var placa = Grupo(marco, "Placa", new(0, 2.72f, s * .19f), s == 1 ? 0 : 180);
            f.Caixa(placa, default, new(1.58f, .39f, .11f), "255748");
            placa.AddChild(new Label3D { Text = s == 1 ? "CASA" : "FAZENDA", FontSize = 48,
                PixelSize = .004f, Position = new(0,0,.06f), Modulate = new("fff1bb"), OutlineSize = 0 });
        }
        Node3D Folha(int lado)
        {
            var folha = Grupo(marco, "Folha", new(lado * .46f, 0, 0));
            for (int i = 0; i < 4; i++)
                f.Caixa(folha, new((i - 1.5f) * .23f, 1.23f, 0), new(.23f, 2.46f, .076f), i % 2 == 0 ? "27745c" : "318569");
            foreach (float y in new[] { .27f, 2.18f })
                f.Caixa(folha, new(0, y, 0), new(.91f, .12f, .116f), "194e42");
            f.Elipsoide(folha, new(-lado * .31f, 1.08f, 0), new(.15f, .15f, .30f), "ffbd32");
            return folha;
        }
        esquerda = Folha(-1);
        direita = Folha(1);
    }

    public void Animar(float lateral, float distancia, float dt)
    {
        Abrindo = Mathf.Abs(lateral) < 1.65f && Mathf.Abs(distancia) < 2.15f;
        Abertura = Mathf.MoveToward(Abertura, Abrindo ? 1 : 0, dt * 5);
        float x = .46f + .91f * Mathf.SmoothStep(0, 1, Abertura);
        esquerda.Position = new(-x, 0, 0);
        direita.Position = new(x, 0, 0);
    }
}
