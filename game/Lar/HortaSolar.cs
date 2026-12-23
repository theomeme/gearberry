using Godot;
using static Gearberry.Oficina;
using static Gearberry.Irrigacao;
using static Godot.Mathf;
namespace Gearberry;

// Instalações fixas do mapa. As peças são criadas uma vez e acompanham o relógio da Fazenda.
public sealed class HortaSolar
{
    public static readonly Vector3 Poco = new(6.6f, 0, 3);
    public static readonly Vector3 Estufa = new(-15.9f, 0, 2.65f);
    public static readonly Vector3 Motor = new(5.1f, 0, 3.55f);
    public static readonly Vector3 Tanque = new(-13.32f, 0, 4.1f);
    static readonly Vector3[] Caminho = [
        Motor + Vector3.Up * 1.15f, new(5.1f, 2.78f, 3.55f), new(5.1f, 2.78f, 5.9f),
        new(-13.32f, 2.78f, 5.9f), new(-13.32f, 2.78f, 4.1f), Tanque + Vector3.Up * 1.76f
    ];
    const string Turquesa = "20746b", Mel = "f7ab35", AguaViva = "l37caff", Marfim = "fff1ba";
    readonly Oficina f = new(simples: true);
    readonly Node3D baseRural, bomba, painel, tubo, gotas, irrigadores, coletor, carga, rotor, nivel;
    readonly Node3D[] mudas = new Node3D[8];
    readonly Node3D[] pingos = new Node3D[32];
    readonly Node3D[] frutos = new Node3D[8], recolhidos = new Node3D[8];
    readonly Label3D placaPoco, placaEstufa;
    readonly float comprimento;

    readonly Terminal terminal;
    readonly Esteiras esteiras;
    readonly SetorCultivo setor;
    readonly Expedicao expedicao;
    internal static Label3D Placa(Node3D pai, Vector3 local)
    {
        var texto = new Label3D {
            Position = local, FontSize = 46, PixelSize = .005f, Modulate = new("fff3c6"),
            OutlineModulate = new("113a37"), OutlineSize = 14, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            VisibilityRangeEnd = 18, VisibilityRangeEndMargin = 2
        };
        pai.AddChild(texto);
        return texto;
    }

    public HortaSolar(Passeio exterior)
    {
        baseRural = Grupo(exterior, "HortaSolar");
        terminal = new(baseRural);
        setor = new(baseRural);
        esteiras = new(baseRural);
        expedicao = new(baseRural);
        var g = Grupo(baseRural, "Cultivo", Estufa);
        placaPoco = Placa(baseRural, Poco + new Vector3(-.7f, 3.36f, .7f));
        placaEstufa = Placa(g, new(0, 3.28f, 2));
        bomba = Grupo(baseRural, "Bomba", Motor);
        painel = Grupo(baseRural, "PainelSolar", Motor + new Vector3(-.92f, 0, 0));
        f.Caixa(baseRural, Motor + new Vector3(-.52f,.08f,0), new(2.12f,.16f,.92f), Madeira);
        f.Cilindro(baseRural, Tanque + Vector3.Up*.06f, 1.22f, .12f, Pinho);
        rotor = MontarBomba();
        tubo = Grupo(baseRural, "Adutora");
        for (int i = 1; i < Caminho.Length; i++)
        {
            var a = Caminho[i-1];
            var b = Caminho[i];
            comprimento += a.DistanceTo(b);
            var vidro = f.Haste(tubo, a, b, .21f, "71ced8");
            vidro.MaterialOverride = new StandardMaterial3D {
                AlbedoColor = new("52d9f38c"), Transparency = BaseMaterial3D.TransparencyEnum.Alpha
            };
            f.Elipsoide(tubo, a, Vector3.One * .31f, Turquesa);
        }
        foreach (float x in new[] { 4.5f, 1.5f, -1.5f, -4.5f, -9, -13.32f })
        {
            f.Cilindro(tubo, new(x, 1.36f, 5.9f), .115f, 2.72f, Turquesa);
            f.Cilindro(tubo, new(x, .18f, 5.9f), .26f, .36f, Madeira);
            f.Cilindro(tubo, new(x, 2.78f, 5.9f), .32f, .15f, Mel).RotateZ(Pi/2);
        }
        carga = Grupo(tubo, "Agua");
        f.Elipsoide(carga, default, Vector3.One * .34f, AguaViva);
        var tanque = Grupo(tubo, "Reservatorio", Tanque);
        foreach (float y in new[] { .16f, 1.68f })
            f.Cilindro(tanque, new(0,y,0), 1.05f, .22f, Turquesa);
        for (int i = 0; i < 6; i++)
            f.Cilindro(tanque, new(.45f * Cos(i*Tau/6), .9f, .45f * Sin(i*Tau/6)), .06f, 1.5f, Mel);
        nivel = Grupo(tanque, "Nivel", new(0, .26f, 0));
        f.Cilindro(nivel, new(0,.67f,0), .87f, 1.34f, "269fd6");
        irrigadores = Grupo(g, "Aspersores");
        gotas = Grupo(irrigadores, "Gotas");
        coletor = Grupo(g, "Coletor");
        Canteiros(g);
        baseRural.Hide();
    }

    Node3D MontarBomba()
    {
        f.Caixa(bomba, new(0,.21f,0), new(.93f,.1f,.82f), Turquesa);
        f.Cilindro(bomba, new(0,.63f,0), .72f, .87f, Turquesa);
        foreach (float y in new[] { .3f, 1.05f }) f.Cilindro(bomba, new(0,y,0), .79f, .13f, Mel);
        f.Haste(bomba, new(0,.69f,0), new(1.55f,.69f,-.55f), .16f, Cobre);
        var roda = Grupo(bomba, "Rotor", new(0,.68f,.4f));
        f.Anel(roda, default, .27f, .066f, Marfim).RotateX(Pi/2);
        for (int i = 0; i < 3; i++)
            f.Caixa(roda, default, new(.52f, .045f, .055f), Marfim).RotateZ(i * Pi / 3);
        f.Cilindro(roda, default, .17f, .15f, "e65d36").RotateX(Pi/2);
        f.Cilindro(painel, new(0,.7f,0), .12f, 1.4f, Ferro);
        var placa = Grupo(painel, "Celulas", new(0,1.48f,0));
        placa.RotateX(-.65f);
        f.Caixa(placa, default, new(1.32f,.94f,.08f), Marfim);
        for (int i = -1; i <= 1; i++)
            for (int j = -1; j <= 1; j++)
                f.Caixa(placa, new(.42f*i,.29f*j,.05f), new(.395f,.268f,.03f), "37558b");
        return roda;
    }

    void Canteiros(Node3D g)
    {
        f.Haste(irrigadores, Tanque - Estufa + Vector3.Up * 1.68f, new(1.21f,1.73f,1.45f), .1f, Cobre);
        f.Haste(irrigadores, new(-1.21f,1.73f,1.45f), new(1.21f,1.73f,1.45f), .1f, Cobre);
        for (int lado = 0; lado < 2; lado++)
        {
            float x = lado == 0 ? -1.21f : 1.21f;
            f.Caixa(g, new(x,.24f,0), new(1.12f,.48f,3.58f), Pinho);
            f.Caixa(g, new(x,.49f,0), new(1.03f,.05f,3.43f), "59372b");
            f.Caixa(g, new(x,.39f,0), new(1.16f,.09f,3.62f), "dc9850");
            f.Haste(irrigadores, new(x,1.73f,-1.62f), new(x,1.73f,1.6f), .085f, Cobre);
            f.Caixa(coletor, new(x,1.38f,0), new(.94f,.17f,.23f), Mel);
            f.Cilindro(coletor, new(x,1.24f,0), .3f,.15f, Turquesa);
            for (int j = 0; j < 4; j++)
            {
                int i = lado * 4 + j;
                float z = (j-1.5f)*.84f;
                f.Cilindro(irrigadores, new(x,1.65f,z), .18f,.12f, Mel);
                var muda = mudas[i] = Grupo(g, "Muda", new(x,.51f,z));
                for (int k = 0; k < 4; k++)
                {
                    var dir = Vector3.Right.Rotated(Vector3.Up, k*Pi/2);
                    f.Elipsoide(muda, dir*.18f + Vector3.Up*.19f, new(.49f,.19f,.23f),
                        k % 2 == 0 ? "82ba3c" : "359053").Rotation = new(0,k*Pi/2,.69f);
                    pingos[i*4+k] = f.Elipsoide(gotas, default, new(.047f,.12f,.047f), AguaViva);
                }
                recolhidos[i] = f.Elipsoide(coletor, new(x + (j-1.5f)*.2f,1.5f,.04f),
                    new(.19f,.2f,.19f), "ff6239");
                frutos[i] = f.Elipsoide(muda, new(0,.43f,0), new(.42f,.45f,.42f), "ff6239");
            }
        }
        f.Caixa(coletor, new(0,2.1f,0), new(3.17f,.14f,.14f), Turquesa);
        foreach (int s in new[] {-1,1})
            f.Cilindro(coletor, new(s*1.51f,1.78f,0), .075f,.72f, Mel);
    }

    Vector3 NoTubo(float t)
    {
        float restante = comprimento * t;
        for (int i = 1; i < Caminho.Length; i++)
        {
            var a = Caminho[i-1];
            float trecho = a.DistanceTo(Caminho[i]);
            if (restante <= trecho) return a.Lerp(Caminho[i], restante / trecho);
            restante -= trecho;
        }
        return Caminho[^1];
    }

    public void Mostrar(bool ativa) => baseRural.Visible = ativa;

    public void Atualizar(Fazenda fazenda, bool grade, int modulo)
    {
        setor.Atualizar(fazenda,modulo);
        esteiras.Atualizar(fazenda, grade);
        terminal.Atualizar(fazenda);
        expedicao.Atualizar(fazenda);
        var h = fazenda.Horta;
        bomba.Visible = h.Etapa >= MontagemRural.Painel;
        painel.Visible = h.Etapa >= MontagemRural.Tubo;
        tubo.Visible = h.Etapa >= MontagemRural.Aspersores;
        irrigadores.Visible = h.Etapa >= MontagemRural.Coletor;
        coletor.Visible = h.Etapa == MontagemRural.Completa;
        var bombeando = h.BombaLigada && !fazenda.Chuva && h.Agua < Capacidade;
        float transporte = (float)(h.Transporte + (bombeando ? fazenda.Fracao : 0));
        rotor.Rotation = new(0,0,-Tau * transporte);
        carga.Visible = transporte >= Bombeamento;
        if (carga.Visible) carga.Position = NoTubo((float)((transporte - Bombeamento) / (Percurso - Bombeamento)));
        nivel.Scale = new(1, Max(.001f, h.Agua / (float)Capacidade), 1);

        float t = (float)h.Cultivo;
        if (t > 0 && h.CultivoLigado && (t < Crescimento || coletor.Visible && t < Ciclo))
            t += (float)fazenda.Fracao;
        float avanco = Clamp((float)((t - Crescimento) / (Ciclo - Crescimento)), 0, 1);
        bool volta = h.Colheitas % 2 == 1;
        coletor.Position = new(0,0,Lerp(-1.45f,1.45f,volta ? 1-avanco : avanco));
        gotas.Visible = h.CultivoLigado && t > 0 && t < Rega;
        for (int i = 0; i < mudas.Length; i++)
        {
            int fila = volta ? 3 - i%4 : i%4;
            bool colhido = avanco > (fila+.5f)/4;
            recolhidos[i].Visible = colhido;
            mudas[i].Scale = Vector3.One * (colhido ? .2f : .2f + .8f * SmoothStep(0,(float)Crescimento,t));
            frutos[i].Visible = t >= 4 && !colhido;
            if (!gotas.Visible) continue;
            for (int j = 0; j < 4; j++)
            {
                float u = (t * 1.7f + j * .25f) % 1;
                float a = j * Pi / 2 + t * 3;
                pingos[i*4+j].Position = mudas[i].Position + new Vector3(Cos(a)*u*.32f,1.08f-u*u,Sin(a)*u*.32f);
            }
        }
        placaPoco.Text = tubo.Visible ? fazenda.Chuva ? "POÇO  ·  Sem sol" : !h.BombaLigada ? "POÇO  ·  Pausa" :
            h.Agua == Capacidade ? "POÇO  ·  Cheio" : "POÇO  ·  Ligado" : "POÇO  ·  9";
        placaEstufa.Text = coletor.Visible ? $"ESTUFA  ·  {h.Colheitas} colheitas" : "ESTUFA  ·  0";
    }
}
