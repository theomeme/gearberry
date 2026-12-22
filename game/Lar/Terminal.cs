using Godot;
using static Gearberry.Oficina;

namespace Gearberry;

public sealed class Terminal
{
    public static readonly Vector2 Local = new(-12.55f, -2.35f);
    readonly Node3D[] luzes = new Node3D[3];
    readonly Node3D nivel;

    public Terminal(Node3D pai)
    {
        var f = new Oficina(simples: true);
        var g = Grupo(pai, "Terminal", new(Local.X,0,Local.Y));
        HortaSolar.Placa(g, new(0,2.28f,0)).Text = "TORRE   ·   Central da fazenda";
        f.Caixa(g, new(0,.12f,0), new(1.72f,.24f,.66f), Madeira);
        f.Caixa(g, new(0,.56f,0), new(1.46f,.94f,.53f), "25675e");
        f.Caixa(g, new(0,1.04f,0), new(1.73f,.15f,.68f), Pinho);
        f.Caixa(g, new(0,1.46f,-.1f), new(1.56f,.85f,.28f), Latao);
        f.Caixa(g, new(0,1.46f,.05f), new(1.44f,.73f,.05f), "133831");
        for (int i = 0; i < 3; i++)
        {
            float x = (i-1)*.44f;
            f.Cilindro(g, new(x,1.56f,.1f), .24f,.06f, "41655b").RotateX(Mathf.Pi/2);
            luzes[i] = f.Elipsoide(g, new(x,1.56f,.14f), new(.18f,.18f,.08f), "la8ff84");
            f.Cilindro(g, new(x,1.13f,.23f), .14f,.08f, Cobre);
        }
        nivel = Grupo(g,"Estoque",new(-.56f,1.28f,.1f));
        f.Caixa(nivel,new(.56f,0,0),new(1.12f,.065f,.036f),Luz);
    }

    public void Atualizar(Fazenda f)
    {
        luzes[0].Visible = f.Central.VenderExcedente;
        luzes[1].Visible = f.Central.GarantirRacoes;
        luzes[2].Visible = f.Central.PouparEnergia;
        nivel.Scale = new(Mathf.Max(.001f, (float)f.Celeiro.Estoque / Celeiro.Capacidade),1,1);
    }
}
