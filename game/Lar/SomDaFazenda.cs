using Godot;
using System;
using System.Collections.Generic;
using Ponto = System.Numerics.Vector3;

namespace Gearberry;

// A saída de som do jogo. A Escuta conta o que a fazenda faz, a Ambiencia conta o que o campo faz e os comandos
// contam o que o jogador fez. Aqui cada pedido vira volume, lado e pista.
public sealed partial class SomDaFazenda(Passeio exterior, PortaDaFazenda porta) : Node
{
    const int Juntas = 14, Reserva = 6, Toques = 14, Avisos = 5;
    // Metros por quadro que nenhum passo alcança. Acima disso, o jogador usou um atalho.
    const float Salto = 1.5f;
    // Uma braçada leva mais longe que um passo.
    const float Alcance = 1.7f;
    // No menu inicial, quem ouve está na entrada da fazenda.
    static readonly Vector3 Entrada = new(0, 1.6f, 8);

    readonly record struct Pedido(Som Som, Vector3 Onde, float Espera, bool DaFazenda);

    readonly AudioStream[][] arquivos = new AudioStream[Mistura.Todos.Count][];
    readonly int[] ultimos = new int[Mistura.Todos.Count];
    readonly double[] tocados = new double[Mistura.Todos.Count];
    readonly Habito[] habitos = new Habito[Mistura.Todos.Count];
    readonly Random sorte = new();

    readonly AudioListener3D ouvinte = new() { Name = "Ouvinte" };
    readonly (Som Som, AudioStreamPlayer Saida)[] camadas = new (Som, AudioStreamPlayer)[8];
    readonly AudioStreamPlayer3D[] motores = new AudioStreamPlayer3D[Juntas + Reserva], golpes = new AudioStreamPlayer3D[Toques];
    readonly AudioStreamPlayer[] sinais = new AudioStreamPlayer[Avisos];
    readonly (int Pista, AudioEffectLowPassFilter Filtro)[] paredes = new (int, AudioEffectLowPassFilter)[3];

    readonly Elenco elenco = new(Juntas, Reserva);
    readonly Pegadas pegadas = new();
    readonly List<Continuo> fontes = [];
    readonly List<Evento> natureza = [];
    readonly List<Pedido> fila = [];
    Escuta escuta = null!;
    Ambiencia ambiencia = null!;
    DemoSolar demo = null!;
    SalaDosPets pets = null!;

    Fundo fundo;
    Som? sinal;
    double relogio;
    float presenca = 1;
    int pas, folegos, vez, pe = 1;
    bool agiu, aberta, andando;
    Passeio.Banho banho;
    Vector2 pisada;

    // --- Montagem ---

    public override void _Ready()
    {
        Name = "Som";
        ProcessMode = ProcessModeEnum.Always;
        foreach (var som in Mistura.Todos)
        {
            arquivos[som.Numero] = new AudioStream[som.Arquivos];
            for (int i = 0; i < som.Arquivos; i++) arquivos[som.Numero][i] = GD.Load<AudioStream>($"res://Sons/{som.Arquivo(i)}.wav");
            ultimos[som.Numero] = -1;
            tocados[som.Numero] = double.NegativeInfinity;
        }
        AddChild(ouvinte);
        ouvinte.MakeCurrent();
        Som[] fundos = [Mistura.Vento, Mistura.Insetos, Mistura.Chuva, Mistura.ChuvaNoTelhado, Mistura.ChuvaNoVidro, Mistura.DentroDeCasa, Mistura.DentroDaEstufa, Mistura.Submerso];
        for (int i = 0; i < camadas.Length; i++)
            camadas[i] = (fundos[i], Entrar(new AudioStreamPlayer { Name = "Fundo" + i, Stream = arquivos[fundos[i].Numero][0], Bus = fundos[i].Pista.ToString() }));
        for (int i = 0; i < motores.Length; i++) motores[i] = Entrar(NoLugar("Motor" + i));
        for (int i = 0; i < golpes.Length; i++) golpes[i] = Entrar(NoLugar("Golpe" + i));
        for (int i = 0; i < sinais.Length; i++) sinais[i] = Entrar(new AudioStreamPlayer { Name = "Sinal" + i, Bus = nameof(Pista.Interface) });
        Pista[] cercadas = [Pista.Ar, Pista.Fora, Pista.Dentro];
        for (int i = 0; i < paredes.Length; i++)
        {
            int pista = AudioServer.GetBusIndex(cercadas[i].ToString());
            paredes[i] = (pista, (AudioEffectLowPassFilter)AudioServer.GetBusEffect(pista, 0));
        }
        escuta = new(exterior.Palco());
        ambiencia = new(exterior.Copas());
        GetTree().NodeAdded += Ligar;
    }

    public override void _ExitTree() => GetTree().NodeAdded -= Ligar;

    public void Silenciar()
    {
        ProcessMode = ProcessModeEnum.Disabled;
        foreach (var (_, saida) in camadas) saida.Stop();
        foreach (var saida in sinais) saida.Stop();
        foreach (var saida in motores) saida.Stop();
        foreach (var saida in golpes) saida.Stop();
    }

    public void Acompanhar(DemoSolar demo, SalaDosPets pets) => (this.demo, this.pets) = (demo, pets);

    T Entrar<T>(T no) where T : Node
    {
        AddChild(no);
        return no;
    }

    // O volume já chega pronto. Do Godot vem só a posição entre os dois lados.
    static AudioStreamPlayer3D NoLugar(string nome) => new()
    {
        Name = nome, AttenuationModel = AudioStreamPlayer3D.AttenuationModelEnum.Disabled, AttenuationFilterCutoffHz = 20500, AreaMask = 0
    };

    // Todo botão e toda barra respondem, inclusive os que uma tela cria depois.
    void Ligar(Node no)
    {
        if (no is Slider barra) barra.ValueChanged += _ => Sinal(Mistura.Foco);
        if (no is not BaseButton botao) return;
        botao.Pressed += () => Sinal(Mistura.Toque);
        botao.MouseEntered += () => { if (!botao.Disabled) Sinal(Mistura.Foco); };
        // Uma tela nova escolhe o primeiro botão sozinha. Só conta o foco que o teclado levou.
        botao.FocusEntered += () => { if (PeloTeclado()) Sinal(Mistura.Foco); };
    }

    static readonly StringName[] setas = ["ui_up", "ui_down", "ui_left", "ui_right", "ui_focus_next", "ui_focus_prev"];
    static bool PeloTeclado() => Array.Exists(setas, static s => Input.IsActionPressed(s));

    // --- Pedidos ---

    // Um sinal para o jogador. Quando um comando pede mais de um, fica o mais importante.
    public void Sinal(Som som)
    {
        if (sinal == null || som.Peso > sinal.Peso) sinal = som;
    }

    // Algo que o jogador fez. Sem lugar, acontece nas mãos dele e dispensa o clique do botão.
    public void Agir(Som som, Vector3? onde = null, float espera = 0)
    {
        if (som.Pista == Pista.Interface) { Sinal(som); return; }
        agiu = true;
        fila.Add(new(som, onde ?? ouvinte.Position, espera, false));
    }

    // Algo que aconteceu no mundo. A espera pode seguir o ritmo da fazenda.
    public void Tocar(Som som, Vector3 onde, float espera = 0, bool daFazenda = false) => fila.Add(new(som, onde, espera, daFazenda));

    public void Abastecer() => escuta.Abastecer();

    // --- Quadro a quadro ---

    static Vector3 No(Ponto p) => new(p.X, p.Y, p.Z);
    static Ponto Do(Vector3 p) => new(p.X, p.Y, p.Z);

    // Os olhos do jogador, um ponto sobre o centro da vista aérea ou a entrada, no menu inicial.
    Lugar? Posicionar()
    {
        var camera = GetViewport().GetCamera3D();
        if (camera == exterior.OlharExterior)
        {
            ouvinte.Transform = camera.Transform;
            if (exterior.NoLago == Passeio.Banho.Mergulho) return Lugar.Submerso;
            return Ambiencia.Onde(camera.Position.X, camera.Position.Z, exterior.RedeAtiva, Do(HortaSolar.Estufa));
        }
        if (exterior.Aerea is { Ativa: true } vista && camera == vista.Camera)
        {
            ouvinte.Transform = new(new(Vector3.Up, vista.Giro), new(vista.Alvo.X, Mathf.Clamp(vista.Distancia * .25f, 4, 30), vista.Alvo.Y));
            return Lugar.Alto;
        }
        ouvinte.Transform = new(Basis.Identity, Entrada);
        return null;
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        relogio += delta;
        for (int i = 0; i < habitos.Length; i++) habitos[i].Passar(dt);
        bool pausa = GetTree().Paused;
        var lugar = Posicionar();
        // Sem uma fazenda aberta, a casa segue o tempo real.
        int ritmo = demo.Ativa ? demo.Velocidade : 1;
        bool jogando = lugar != null, parada = pausa || ritmo == 0;
        float molhado = jogando ? exterior.Molhado : 0;
        presenca = Mathf.MoveToward(presenca, jogando && pausa ? .6f : 1, dt * 2);
        // A água fecha os ouvidos bem mais depressa que uma porta.
        float passagem = lugar == Lugar.Submerso || fundo.Agua > 0 ? .16f : .6f;
        fundo = fundo.Rumo(Fundo.De(lugar ?? Lugar.Campo, molhado, porta.Abertura), dt / passagem);
        Forrar();
        Emparedar();

        Atender(pausa ? 0 : dt, parada ? 0 : dt * ritmo);
        natureza.Clear();
        var ouvido = Do(ouvinte.Position);
        ambiencia.Avancar(dt, molhado, lugar ?? Lugar.Campo, ouvido, natureza);
        foreach (var e in natureza) Soar(e.Som, No(e.Onde!.Value), presenca);
        fontes.Clear();
        if (jogando) OuvirMundo(ouvido, parada, dt);
        var margem = Ambiencia.Margem(ouvido);
        fontes.Add(new(-1, Mistura.Lago, margem, presenca * Mistura.Lago.Ganho(Ponto.Distance(margem, ouvido))));
        elenco.Escalar(fontes, dt);
        Girar();
        Sinalizar();
    }

    void OuvirMundo(Ponto ouvido, bool parada, float dt)
    {
        if (demo.Ativa)
        {
            escuta.Observar(demo.Fazenda, ouvido, parada, dt);
            fontes.AddRange(escuta.Continuos);
            // Quando dois golpes iguais caem juntos, fica o mais perto.
            if (escuta.Eventos.Count > 1) escuta.Eventos.Sort((a, b) => Forca(b, ouvido).CompareTo(Forca(a, ouvido)));
            foreach (var e in escuta.Eventos)
                if (e.Onde is not { } onde) Sinal(e.Som);
                else if (e.Espera > 0) Tocar(e.Som, No(onde), e.Espera, true);
                else Soar(e.Som, No(onde));
        }
        if (pets.Ciclo.Ligado && !parada)
        {
            var maquina = Do(SalaDosPets.Maquina + Vector3.Up * 1.2f);
            fontes.Add(new(-2, Mistura.Processador, maquina, Mistura.Processador.Ganho(Ponto.Distance(maquina, ouvido))));
        }
        if (exterior.PasQuePassaram != pas)
        {
            pas = exterior.PasQuePassaram;
            Soar(Mistura.Pa, exterior.CuboDoMoinho);
        }
        if (exterior.Folegos != folegos)
        {
            folegos = exterior.Folegos;
            Soar(Mistura.Bolhas, ouvinte.Position + Vector3.Down * .2f);
        }
        if (porta.Abrindo != aberta)
        {
            aberta = porta.Abrindo;
            Soar(aberta ? Mistura.PortaAbre : Mistura.PortaFecha, porta.Lugar);
        }
    }

    static float Forca(Evento e, Ponto ouvido) => e.Onde is { } onde ? e.Som.Ganho(Ponto.Distance(onde, ouvido)) : 1;

    // Camadas de fundo. Cada uma começa em um ponto qualquer do arquivo para o campo não soar sempre igual.
    void Forrar()
    {
        ReadOnlySpan<float> pesos = [fundo.Vento, fundo.Insetos, fundo.Chuva, fundo.Telhado, fundo.Vidro, fundo.Casa, fundo.Estufa, fundo.Agua];
        for (int i = 0; i < camadas.Length; i++)
        {
            var (som, saida) = camadas[i];
            float peso = pesos[i] * presenca;
            if (peso > .002f)
            {
                saida.VolumeDb = som.Db + Mathf.LinearToDb(peso);
                if (!saida.Playing) saida.Play(DeQualquerPonto(saida.Stream));
            }
            else if (saida.Playing) saida.Stop();
        }
    }

    float DeQualquerPonto(AudioStream arquivo) => (float)arquivo.GetLength() * sorte.NextSingle();

    void Emparedar()
    {
        for (int i = 0; i < paredes.Length; i++)
        {
            float parede = i < 2 ? fundo.Abafado : fundo.Interno;
            AudioServer.SetBusVolumeDb(paredes[i].Pista, Fundo.Perda(parede));
            paredes[i].Filtro.CutoffHz = Fundo.Corte(parede);
        }
    }

    // Sons marcados para daqui a pouco, cada um no próprio relógio.
    void Atender(float dt, float daFazenda)
    {
        for (int i = 0; i < fila.Count; i++)
        {
            var p = fila[i];
            fila[i] = p = p with { Espera = p.Espera - (p.DaFazenda ? daFazenda : dt) };
            if (p.Espera <= 0) Soar(p.Som, p.Onde);
        }
        fila.RemoveAll(static p => p.Espera <= 0);
    }

    // Motores que soam sem parar. No ritmo rápido, eles sobem um pouco de tom.
    void Girar()
    {
        float tom = demo.Ativa && demo.Velocidade > 1 ? 1.12f : 1;
        if (demo.Ativa && demo.Fazenda.Pesquisa.Tem(Descoberta.Motores)) tom *= 1.06f;
        for (int i = 0; i < motores.Length; i++)
        {
            var voz = elenco.Vozes[i];
            var saida = motores[i];
            if (voz.Som is not { } som)
            {
                if (saida.Playing) saida.Stop();
                continue;
            }
            saida.Position = No(voz.Onde);
            saida.VolumeDb = som.Db + Mathf.LinearToDb(Math.Max(voz.Ganho, 1e-4f));
            // Duas máquinas iguais lado a lado não podem soar como uma só.
            float proprio = voz.Fase >= 0 ? 1 : 1 + .02f * MathF.Sin(voz.Chave * 2.4f);
            saida.PitchScale = som.Pista == Pista.Fora ? tom * proprio : 1;
            if (!voz.Estreia) continue;
            saida.Stream = arquivos[som.Numero][0];
            saida.Bus = som.Pista.ToString();
            saida.Play(voz.Fase >= 0 ? voz.Fase : DeQualquerPonto(saida.Stream));
        }
    }

    // --- Toques ---

    bool Livre(Som som) => relogio - tocados[som.Numero] >= som.Pausa;

    // Escolhe o arquivo, sem repetir o anterior, e devolve o volume e o tom deste toque.
    (AudioStream Arquivo, float Db, float Tom) Preparar(Som som)
    {
        int n = som.Numero, i = sorte.Next(som.Arquivos);
        if (i == ultimos[n]) i = (i + 1) % som.Arquivos;
        ultimos[n] = i;
        tocados[n] = relogio;
        float db = som.Db;
        if (som.Cansa)
        {
            db += habitos[n].Db;
            habitos[n].Tocar();
        }
        return (arquivos[n][i], db, 1 + som.Solto * (2 * sorte.NextSingle() - 1));
    }

    void Soar(Som som, Vector3 onde, float peso = 1)
    {
        float ganho = peso * som.Ganho(ouvinte.Position.DistanceTo(onde));
        if (ganho < .003f || !Livre(som)) return;
        AudioStreamPlayer3D? saida = null;
        foreach (var g in golpes)
        {
            if (!g.Playing) { saida = g; break; }
            if (saida == null || g.VolumeDb < saida.VolumeDb) saida = g;
        }
        // Com todas as saídas ocupadas, o toque mais fraco dá lugar.
        if (saida!.Playing && saida.VolumeDb > som.Db + Mathf.LinearToDb(ganho)) return;
        (saida.Stream, float db, saida.PitchScale) = Preparar(som);
        saida.VolumeDb = db + Mathf.LinearToDb(ganho);
        saida.Bus = som.Pista.ToString();
        saida.Position = onde;
        saida.Play();
    }

    void Sinalizar()
    {
        var som = sinal;
        bool dispensa = agiu && som is { Peso: <= 1 };
        sinal = null;
        agiu = false;
        if (som == null || dispensa || !Livre(som)) return;
        var saida = sinais[vez = (vez + 1) % sinais.Length];
        (saida.Stream, saida.VolumeDb, saida.PitchScale) = Preparar(som);
        saida.Play();
    }

    // O passeio anda a cada quadro de física. Medir aqui dá o mesmo ritmo de passos em qualquer taxa de quadros.
    public override void _PhysicsProcess(double delta)
    {
        var olhos = exterior.OlharExterior;
        bool antes = andando;
        andando = !GetTree().Paused && olhos.Current;
        if (!andando) return;
        Vector2 p = new(olhos.Position.X, olhos.Position.Z), de = pisada;
        pisada = p;
        float metros = antes ? de.DistanceTo(p) : 0;
        var vinha = banho;
        banho = exterior.NoLago;
        if (metros > Salto) return;
        if (antes && banho != vinha) Mergulhar(vinha, olhos.Position + Vector3.Down * .3f);
        bool nadando = banho >= Passeio.Banho.Nadando;
        if (!pegadas.Andar(nadando ? metros / Alcance : metros, (float)delta)) return;
        pe = -pe;
        // Os pés ficam um metro e meio abaixo dos ouvidos. As mãos de quem nada, logo ali.
        var (abaixo, aoLado) = nadando ? (.3f, .4f) : (1.5f, .16f);
        Soar(exterior.Piso(), olhos.Position + Vector3.Down * abaixo + olhos.Basis.X * (aoLado * pe));
    }

    void Mergulhar(Passeio.Banho vinha, Vector3 onde)
    {
        if (banho == Passeio.Banho.Mergulho) Soar(Mistura.Mergulhar, onde);
        else if (vinha == Passeio.Banho.Mergulho) Soar(Mistura.Emergir, onde);
        else if (banho == Passeio.Banho.Nadando) Soar(Mistura.EntrarNaAgua, onde);
    }
}
