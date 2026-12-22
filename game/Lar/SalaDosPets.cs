using Godot;
using static Gearberry.Oficina;
namespace Gearberry;

public sealed class SalaDosPets
{
    readonly Pet branco, amarelo, cinza, azul, preto;
    readonly Node3D bolinha, comida, agua, jato;
    readonly Node3D espiral = new() { Name = "Espiral" };
    readonly Node3D[] frutas = new Node3D[4];
    readonly Sons sons;
    readonly MeshInstance3D lampada;
    readonly Material ligada, apagada;
    public readonly Rotina Ciclo = new();
    float tempo, jogada = 4;
    int lado = 1, aguas, brinquedos;
    float tempoAgua;
    const float X = -3.11f, Z = .24f;
    // Sequência de cotovelos do tubo no referencial da tigela, em metros.
    static readonly Vector3[] Rota ={
        new(-3.99f,1.21f,11.81f), new(-3.99f,1.21f,2.87f),
        new(0,1.21f,2.87f), new(0,1.21f,0), new(0,.43f,0)
    };
    static readonly float Comprimento = Distancia();
    static float Distancia()
    {
        float total = 0;
        for (int i = 1; i < Rota.Length; i++) total += Rota[i - 1].DistanceTo(Rota[i]);
        return total;
    }
    static Vector3 NaRota(float distancia)
    {
        for (int i = 1; i < Rota.Length; i++)
        {
            float trecho = Rota[i - 1].DistanceTo(Rota[i]);
            if (distancia <= trecho) return Rota[i - 1].Lerp(Rota[i], distancia / trecho);
            distancia -= trecho;
        }
        return Rota[^1];
    }
    void Processador(Oficina f, Node3D g)
    {
        for (int i = 1; i < Rota.Length; i++)
        {
            var a = Rota[i - 1]; var b = Rota[i];
            var eixo = (b - a).Normalized();
            if (i == Rota.Length - 1) b.Y = .66f;
            f.Haste(g, a, b, .234f, "vidro00");
            f.Elipsoide(g, a, Vector3.One * .32f, Latao);
            for (float j = 1.24f; j < a.DistanceTo(b) - .21f; j += 1.24f)
            {
                var ponto = a + eixo * j;
                f.Haste(g, ponto - eixo * .057f, ponto + eixo * .057f, .291f, Latao);
                if (i == 1 && j > 2) f.Haste(g, ponto, ponto - Vector3.Up * 1.42f, .078f, Musgo);
            }
        }
        var m = Grupo(g, "Processador", Rota[0] - Vector3.Up * 1.21f, 90);
        f.Cilindro(m, new(0, .34f, 0), 1.17f, 1.05f, Musgo);
        f.Cilindro(m, new(0, 1.37f, 0), 1.12f, 1.14f, "vidro00");
        m.AddChild(espiral);
        f.Cilindro(m, new(0, 1.35f, 0), .154f, 1.15f, Cobre);
        for (int i = 0; i < 16; i++)
        {
            float a = i * .9f;
            f.Elipsoide(espiral, new(.34f * Mathf.Sin(a), .82f + i * .07f, .34f * Mathf.Cos(a)), new(.29f, .15f, .29f), i % 4 == 0 ? Latao : Cobre);
        }
        f.Elipsoide(m, new(0, 1.99f, 0), new(1.31f, .45f, 1.31f), Verde);
        f.Cilindro(m, new(0, 2.21f, 0), .35f, .14f, Latao);
        f.Elipsoide(m, new(0, 2.29f, 0), new(.24f, .19f, .24f), Luz);
        foreach (float y in new[] { .09f, .78f, 1.94f }) f.Cilindro(m, new(0, y, 0), 1.27f, .11f, Latao);
    }
    public SalaDosPets(Oficina f, Node3D sala, Sons sons)
    {
        this.sons = sons;
        var mochis = GD.Load<PackedScene>("res://Modelos/Mochis.glb").Instantiate<Node3D>();
        mochis.Name = "Mochis";
        sala.AddChild(mochis);
        branco = new Pet(mochis, "Branco");
        amarelo = new Pet(mochis, "Amarelo");
        cinza = new Pet(mochis, "Cinza");
        azul = new Pet(mochis, "Azul");
        preto = new Pet(mochis, "Preto");
        bolinha = Grupo(sala, "Novelo");
        f.Elipsoide(bolinha, default, new(.32f, .32f, .32f), "t9e3d34");
        for (int i = 0; i < 4; i++) f.Anel(bolinha, default, .155f, .015f, "tc45440").RotationDegrees = new(i * 21, i * 74, 0);
        var baseTigela = Grupo(sala, "Alimentador", new(X, 0, Z));
        f.Caixa(baseTigela, new(-.24f, .085f, .4f), new(1.05f, .17f, 1.71f), Verde);
        f.Caixa(baseTigela, new(-.24f, .18f, .4f), new(1.08f, .067f, 1.75f), Pinho);
        f.Caixa(baseTigela, new(-.53f, .71f, .4f), new(.27f, 1.12f, 1.72f), Musgo);
        f.Cilindro(baseTigela, new(-.51f, 1.33f, .41f), .25f, .14f, Latao);
        ligada = f.Material(Luz); apagada = f.Material(Ferro);
        lampada = f.Elipsoide(baseTigela, new(-.51f, 1.43f, .41f), new(.19f, .19f, .19f), Luz);
        comida = Grupo(baseTigela, "Porção");
        jato = f.Cilindro(baseTigela, new(0, .51f, .81f), .054f, .3f, "51bddd");
        agua = f.Cilindro(baseTigela, new(0, .376f, .81f), .49f, .029f, "51bddd");
        agua.Name = "Água";
        for (int i = 0; i < 9; i++)
            f.Elipsoide(comida, new(.166f * Mathf.Sin(i * 2.4f), .39f + .042f * (i % 3), .167f * Mathf.Cos(i * 2.4f)), new(.138f, .127f, .132f), i % 2 == 0 ? "d44625" : "ffb442");
        for (int i = 0; i < 2; i++)
        {
            float z = .81f * i;
            string metal = i == 0 ? Latao : "b88a8ac";
            f.Cilindro(baseTigela, new(0, .29f, z), .564f, .155f, metal);
            f.Cilindro(baseTigela, new(0, .37f, z), .514f, .012f, "382822");
            f.Anel(baseTigela, new(0, .373f, z), .27f, .046f, metal);
            float y = i == 0 ? 1.21f : .8f;
            float d = i == 0 ? .234f : .112f;
            if (i == 0) Processador(f, baseTigela);
            else
            {
                f.Haste(baseTigela, new(0, y, 3.85f), new(0, y, z), d, "vidro00");
                f.Haste(baseTigela, new(0, y, z), new(0, .66f, z), d, "vidro00");
                f.Haste(baseTigela, new(0, y, 3.85f), new(0, y, z), .069f, "489bb7");
                for (float j = z; j < 3.88f; j += .92f)
                    f.Haste(baseTigela, new(0, y, j - .047f), new(0, y, j + .047f), d + .055f, metal);
                f.Elipsoide(baseTigela, new(0, y, z), Vector3.One * (d + .072f), metal);
            }
            f.Cilindro(baseTigela, new(0, .683f, z), d + .053f, .12f, metal);
        }
        for (int i = 0; i < frutas.Length; i++)
            frutas[i] = f.Elipsoide(baseTigela, default, new(.15f, .15f, .15f), i % 2 == 0 ? "e43923" : "ffac28");
        f.Vaso(sala, new(-3.42f, 0, 2.32f), 1.01f, Creme);
        Atualizar(0);
    }
    public EstadoDosPets Capturar() => new(Ciclo.Capturar(), tempo, jogada, lado, espiral.Rotation.Y, aguas, brinquedos, tempoAgua);

    public void Restaurar(EstadoDosPets estado)
    {
        Ciclo.Restaurar(estado.Ciclo);
        tempo = estado.Tempo;
        jogada = estado.Jogada;
        lado = estado.Lado;
        aguas = estado.Agua;
        brinquedos = estado.Brinquedos;
        tempoAgua = estado.Jato;
        espiral.Rotation = new(0, estado.Espiral, 0);
        Atualizar(0);
    }

    public void Jogar()
    {
        if (jogada < 2.5f) return;
        jogada = 0; lado = -lado;
        sons.Chamar();
    }
    static float Curva(float t, float a, float b) => Mathf.SmoothStep(0, 1, Mathf.Clamp((t - a) / (b - a), 0, 1));
    void Receber(float dt, Fazenda fazenda)
    {
        tempoAgua = fazenda.Agua > aguas ? 8 : Mathf.Max(0, tempoAgua - dt);
        aguas = fazenda.Agua;
        if (fazenda.Brinquedos > brinquedos && jogada >= 2.5f)
        {
            brinquedos = fazenda.Brinquedos;
            Jogar();
        }
        if (!Ciclo.Ligado && fazenda.Refeicoes > Ciclo.Refeicoes)
            Ciclo.Restaurar(new(true, fazenda.Refeicoes, 0));
        if (!Ciclo.Ligado) return;
        double t = Ciclo.Tempo + dt;
        bool servindo = t < Rotina.Duracao;
        Ciclo.Restaurar(new(servindo, Ciclo.Refeicoes, servindo ? t : 0));
    }

    public void Atualizar(float dt, Fazenda? fazenda = null)
    {
        tempo += dt; jogada += dt;
        bool tinha = Ciclo.Comida;
        if (fazenda == null) Ciclo.Avancar(dt);
        else Receber(dt, fazenda);
        if (!tinha && Ciclo.Comida) sons.Producao(false, true);
        // As poses usam segundos em relação à chegada da porção.
        float t = (float)(Ciclo.Tempo - Rotina.Entrega);
        if (Ciclo.Ligado) espiral.RotateY(-dt * 2.4f);
        jato.Visible = fazenda == null ? t >= 0 && t < .48f : tempoAgua > 7.5f;
        lampada.MaterialOverride = Ciclo.Ligado ? ligada : apagada;
        comida.Visible = Ciclo.Comida; agua.Visible = fazenda == null ? Ciclo.Agua : tempoAgua > 0;
        for (int i = 0; i < frutas.Length; i++)
        {
            const float intervalo = .48f;
            float d = (float)(Ciclo.Tempo / Rotina.Entrega) * (Comprimento + intervalo * (frutas.Length - 1)) - i * intervalo;
            frutas[i].Visible = (fazenda == null || Ciclo.Ligado) && d >= 0 && d < Comprimento;
            frutas[i].Position = NaRota(Mathf.Max(0, d));
        }
        float ir = Curva(t, 0, 1.3f) - Curva(t, 6.22f, 7.88f);
        float beber = fazenda != null && !agua.Visible ? 0 : Curva(t, 3, 4) - Curva(t, 6.18f, 7.89f);
        float comer = Curva(t, 1.29f, 1.72f) - Curva(t, 2.83f, 3.18f)
                    + Curva(t, 4, 4.43f) - Curva(t, 5.84f, 6.22f);
        float passo = Mathf.Sin(ir * Mathf.Pi) + Mathf.Sin(beber * Mathf.Pi);
        float x = Mathf.Lerp(-1.25f, X + .505f, ir);
        float giro = Mathf.Lerp(-13 + 9 * Mathf.Sin(tempo * 1.5f), -90, ir);
        float inclinacao = Mathf.Lerp(-7, 0, ir) + comer * (21 + 4 * Mathf.Sin(tempo * 11));
        branco.Animar(tempo, new(x, Mathf.Lerp(.04f, .003f, Curva(ir, .27f, .5f)), Z + .81f * beber), giro, inclinacao, Mathf.Min(passo, 1));
        cinza.Animar(tempo, new(3.14f, 1.085f, -.46f), -91, 8, repouso: 1);
        preto.Animar(tempo + 2, new(3.08f, 1.077f, -2.38f), -66 + 7 * Mathf.Sin(tempo * .71f), 4);
        azul.Animar(tempo + 4, new(-3.33f, .58f, -2.39f), 33 + 9 * Mathf.Sin(tempo * .82f), -3);
        Brincar(fazenda != null && jogada >= 5);
    }

    void Brincar(bool dormir)
    {
        float bola = Mathf.Clamp(jogada / 1.43f, 0, 1);
        float correr = Curva(jogada, .25f, 2.34f);
        // Cada quique começa com 55% da velocidade vertical anterior.
        float voo = jogada, duracao = .69f;
        for (int i = 0; i < 3 && voo > duracao; i++)
        {
            voo -= duracao;
            duracao *= .55f;
        }
        float salto = Mathf.Max(0, 4.905f * voo * (duracao - voo));
        bolinha.Position = new(1.05f + lado * (bola * 2 - 1) * .74f, .2f + salto, 1.49f - .12f * Mathf.Sin(bola * Mathf.Pi));
        bolinha.Rotation = new(0, 0, -lado * (bola * 2 - 1) * 6.5f);
        float avancar = Mathf.Sin(correr * Mathf.Pi);
        float giro = Mathf.Lerp(-34, lado * 64, avancar);
        amarelo.Animar(tempo, new(1.05f + lado * (correr * 2 - 1) * .74f, .037f, .8f - .42f * avancar),
            giro, (1 - avancar) * (6 + 8 * Mathf.Sin(tempo * 2)), avancar, dormir ? 1 : 0);
    }
}
