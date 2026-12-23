using Godot;
namespace Gearberry;

public sealed class Pet
{
    readonly Node3D raiz, corpo, broto;
    readonly Vector3 centro;
    readonly Lado esquerda, direita;
    public Vector2 Chao => new(raiz.GlobalPosition.X, raiz.GlobalPosition.Z);

    public Pet(Node3D mochis, string cor)
    {
        raiz = mochis.GetNode<Node3D>(cor);
        corpo = raiz.GetNode<Node3D>("Corpo" + cor);
        centro = corpo.Position;
        broto = corpo.GetNode<Node3D>("Broto" + cor);
        esquerda = new Lado(raiz, corpo, "E" + cor, -1);
        direita = new Lado(raiz, corpo, "D" + cor, 1);
    }

    sealed class Lado(Node3D raiz, Node3D corpo, string sufixo, int sinal)
    {
        readonly Node3D orelha = corpo.GetNode<Node3D>("Orelha" + sufixo);
        readonly Node3D braco = corpo.GetNode<Node3D>("Braco" + sufixo);
        readonly Node3D pe = raiz.GetNode<Node3D>("Pe" + sufixo);

        public void Posar(float passo, float salto, float onda, float repouso)
        {
            orelha.RotationDegrees = new(0, sinal * (2 * onda - 7 * salto), sinal * (3 * onda + 11 * salto - 9 * repouso));
            braco.RotationDegrees = new(sinal * 26 * passo, 0, sinal * (2 * onda + 25 * salto));
            pe.RotationDegrees = new(-sinal * 25 * passo, -sinal * 36 * repouso, -sinal * 9 * salto);
        }
    }

    public void Animar(float t, Pose pose)
    {
        var (posicao, giro, inclinacao, andar, repouso) = pose;
        float fase = t * (2.1f - .85f * repouso);
        float respirar = Mathf.Sin(fase);
        float passo = Mathf.Sin(10 * t) * andar;
        float salto = Mathf.Abs(passo);
        float onda = Mathf.Sin(fase - .6f);
        raiz.Position = posicao + Vector3.Up * (.095f * salto);
        raiz.RotationDegrees = new(0, giro, 0);
        float altura = .016f * respirar - .17f * repouso;
        corpo.Scale = new(1 - .4f * altura, 1 + altura, 1 - .4f * altura);
        corpo.Position = centro + Vector3.Up * (.32f * altura - .043f * repouso);
        corpo.RotationDegrees = new(inclinacao + 1.6f * respirar, 0, 2 * onda + 5 * passo);
        broto.RotationDegrees = new(-.3f * inclinacao - 8 * salto, 0, 5 * Mathf.Sin(fase - 1) - 9 * passo);
        esquerda.Posar(passo, salto, onda, repouso);
        direita.Posar(passo, salto, onda, repouso);
    }
}
