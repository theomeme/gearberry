using Godot;
using static Gearberry.Oficina;
using static Godot.Mathf;
namespace Gearberry;

// Do registro na fachada até a tigela. O cano de vidro corre sob as vigas e mostra cada porção chegando.
sealed class AguaDaCasa
{
    const string Rede = "238d98", Uniao = "ffb542", Aco = "b88a8ac", Clara = "51bddd";
    // Referencial da tigela de comida: x aponta para a fachada e z para o fundo do quarto.
    const float Fachada = 7.34f, Lado = -1.44f, Alto = 2.75f, Painel = -.53f, Bica = 1.02f, Tigela = .81f;
    static readonly Vector3[] Rota = [
        new(Fachada, .14f, Lado), new(Fachada, Alto, Lado), new(Painel, Alto, Lado), new(Painel, Alto, Tigela),
        new(Painel, Bica, Tigela), new(0, Bica, Tigela), new(0, .64f, Tigela) ];

    readonly Node3D fio, medidor, volante;
    readonly MeshInstance3D jato, agua;
    readonly Node3D[] porcoes = new Node3D[4];
    readonly Material aberto, fechado;
    readonly MeshInstance3D[] roda;
    readonly float comprimento;
    Fazenda? conhecida;
    float nivel, caindo;
    int recebida;

    // Verdadeiro no quadro em que uma porção cai na tigela.
    public bool Chegou { get; private set; }

    public AguaDaCasa(Oficina f, Node3D g)
    {
        for (int i = 1; i < Rota.Length; i++) comprimento += Rota[i - 1].DistanceTo(Rota[i]);

        // Registro na fachada, onde termina a tubulação do quintal.
        f.Haste(g, Rota[0] with { Y = 0 }, Rota[1], .16f, Rede);
        f.Haste(g, Rota[1], new(6.98f, Alto, Lado), .16f, Rede);
        f.Elipsoide(g, Rota[1], Vector3.One * .26f, Uniao);
        f.Haste(g, new(7.23f, Alto, Lado), new(7.17f, Alto, Lado), .34f, Uniao);
        foreach (float y in new[] { .55f, 1.9f })
        {
            f.Caixa(g, new(7.26f, y, Lado), new(.16f, .07f, .1f), Latao);
            f.Cilindro(g, new(Fachada, y, Lado), .22f, .08f, Latao);
        }
        f.Elipsoide(g, new(Fachada, 1.12f, Lado), new(.29f, .33f, .29f), Uniao);
        volante = Grupo(g, "Registro", new(Fachada + .21f, 1.12f, Lado));
        f.Haste(volante, new(-.12f, 0, 0), new(.02f, 0, 0), .07f, Latao);
        var aro = f.Anel(volante, default, .14f, .042f, "e65d36");
        aro.RotateZ(Pi / 2);
        roda = [aro, f.Caixa(volante, default, new(.03f, .27f, .036f), "e65d36"), f.Caixa(volante, default, new(.03f, .036f, .27f), "e65d36")];
        aberto = f.Material("8bd06a");
        fechado = f.Material("e65d36");

        // Cano de vidro preso às vigas, com o fio de água por dentro.
        fio = Grupo(g, "Fio");
        for (int i = 2; i < 5; i++)
        {
            var a = i == 2 ? new Vector3(6.98f, Alto, Lado) : Rota[i - 1];
            var b = i == 4 ? Rota[i] with { Y = 1.25f } : Rota[i];
            var eixo = (b - a).Normalized();
            f.Haste(g, a, b, .14f, "vidro00");
            f.Haste(fio, a, b, .078f, "489bb7").CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            if (i > 2) f.Elipsoide(g, a, Vector3.One * .22f, Aco);
            int n = RoundToInt(a.DistanceTo(b) / 1.12f);
            for (int j = 1; j < n; j++)
            {
                var p = a.Lerp(b, j / (float)n);
                f.Haste(g, p - eixo * .035f, p + eixo * .035f, .19f, Aco);
                if (i == 3) f.Haste(g, p, p + Vector3.Left * .27f, .04f, Aco);
            }
        }
        f.Haste(g, new(7.04f, Alto, Lado), new(6.98f, Alto, Lado), .3f, Aco);
        foreach (float viga in new[] { 6.81f, 4.56f, 1.66f })
        {
            f.Haste(g, new(viga, Alto, Lado), new(viga, 2.92f, Lado), .05f, Aco);
            f.Haste(g, new(viga - .05f, Alto, Lado), new(viga + .05f, Alto, Lado), .2f, Aco);
        }
        f.Cilindro(g, new(Painel, 1.28f, Tigela), .22f, .06f, Aco);

        // Bica sobre a tigela.
        f.Haste(g, new(Painel + .12f, Bica, Tigela), new(Painel + .16f, Bica, Tigela), .24f, Aco);
        f.Haste(g, new(Painel + .1f, Bica, Tigela), Rota[5], .1f, Aco);
        f.Elipsoide(g, Rota[5], Vector3.One * .15f, Aco);
        f.Haste(g, Rota[5], new(0, .7f, Tigela), .1f, Aco);
        f.Cilindro(g, new(0, .69f, Tigela), .15f, .07f, Aco);
        jato = f.Cilindro(g, new(0, .52f, Tigela), .06f, .3f, Clara);
        agua = f.Cilindro(g, new(0, .374f, Tigela), .49f, .029f, Clara);
        agua.Name = "Água";

        // O medidor fica entre as duas tigelas, com uma marca por porção.
        const float baixo = .58f, altura = .46f;
        var visor = new Vector3(Painel + .2f, baixo, .42f);
        f.Haste(g, visor, visor + Vector3.Up * altura, .13f, "vidro00");
        foreach (float y in new[] { -.02f, altura + .02f }) f.Cilindro(g, visor + Vector3.Up * y, .18f, .05f, Aco);
        for (int i = 1; i < Bebedouro.Capacidade; i++)
            f.Cilindro(g, visor + Vector3.Up * (altura * i / Bebedouro.Capacidade), .145f, .012f, Aco);
        medidor = Grupo(g, "Nivel", visor);
        f.Cilindro(medidor, new(0, altura / 2, 0), .085f, altura, Clara);

        for (int i = 0; i < porcoes.Length; i++)
            porcoes[i] = f.Elipsoide(g, default, Vector3.One * (.21f - .025f * i), "l58efff");
    }

    Vector3 NaRota(float distancia)
    {
        for (int i = 1; i < Rota.Length; i++)
        {
            float trecho = Rota[i - 1].DistanceTo(Rota[i]);
            if (distancia <= trecho) return Rota[i - 1].Lerp(Rota[i], distancia / trecho);
            distancia -= trecho;
        }
        return Rota[^1];
    }

    // Sem fazenda, a casa de demonstração tem água própria durante a refeição.
    public void Demonstrar(bool servida, bool caiu)
    {
        Ligar(true, true);
        Encher(servida ? Bebedouro.Capacidade : 0);
        jato.Visible = caiu;
        foreach (var p in porcoes) p.Hide();
    }

    public void Atualizar(float dt, Fazenda fazenda)
    {
        var b = fazenda.Bebedouro;
        if (fazenda != conhecida)
        {
            conhecida = fazenda;
            nivel = b.Agua;
            recebida = b.Recebida;
            caindo = 0;
        }
        Chegou = b.Recebida > recebida;
        recebida = b.Recebida;
        caindo = Chegou ? .7f : Max(0, caindo - dt);
        jato.Visible = caindo > 0;
        nivel = MoveToward(nivel, b.Agua, dt * 1.6f);
        Encher(nivel);
        bool ligada = Bebedouro.Ligado(fazenda);
        Ligar(ligada, ligada || Bebedouro.PelaGrade(fazenda));

        double andado = b.Transporte + (b.Enchendo(fazenda, fazenda.Chuva) ? fazenda.Fracao : 0);
        float frente = comprimento * (float)(andado / Bebedouro.Percurso);
        for (int i = 0; i < porcoes.Length; i++)
        {
            float d = frente - i * .27f;
            porcoes[i].Visible = andado > 0 && d > 0;
            if (porcoes[i].Visible) porcoes[i].Position = NaRota(d);
        }
    }

    void Ligar(bool ligada, bool molhado)
    {
        fio.Visible = molhado;
        volante.Rotation = new(ligada ? Pi / 4 : 0, 0, 0);
        foreach (var peca in roda) peca.MaterialOverride = ligada ? aberto : fechado;
    }

    void Encher(float quanto)
    {
        float u = quanto / Bebedouro.Capacidade;
        agua.Visible = u > .01f;
        float d = Lerp(.17f, .49f, Sqrt(u));
        agua.Scale = new(d, .029f, d);
        medidor.Visible = u > .01f;
        medidor.Scale = new(1, Max(u, .01f), 1);
    }
}
