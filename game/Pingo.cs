using Godot;

public sealed class Pingo
{
    public bool Visivel { set => _raiz.Visible = value; }
    private readonly Node3D _raiz, _corpo, _rabo, _coracao;
    public Vector3 Posicao => _raiz.Position;
    private readonly Node3D[] _olhos = new Node3D[2];
    private readonly Node3D[] _pes = new Node3D[4];
    private const string Mel = "f29842", Creme = "fff1c8", Cafe = "44252a";

    public Pingo(Node3D pai, Formas f)
    {
        _raiz = f.Grupo(pai, "Pingo", Vector3.Zero);
        _corpo = f.Grupo(_raiz, "Corpo", Vector3.Zero);
        _rabo = f.Grupo(_corpo, "Cauda", new(.01f, .43f, -.34f));
        f.Bola(_rabo, new(.08f, .13f, -.22f), new(.31f, .42f, .57f), Mel);
        f.Bola(_rabo, new(.10f, .26f, -.38f), new(.28f, .32f, .33f), Creme);
        f.Bola(_corpo, new(0, .54f, 0), new(1.03f, .98f, 1.02f), Mel);
        f.Bola(_corpo, new(0, .482f, .22f), new(.94f, .846f, .73f), Creme);
        for (int i = 0; i < 2; i++)
        {
            int s = 2 * i - 1;
            var orelha = f.Grupo(_corpo, "Orelha", new(s * .358f, .91f, 0));
            orelha.RotationDegrees = new(0, 0, -s * 29);
            f.Bola(orelha, Vector3.Zero, new(.298f, .51f, .29f), Mel);
            f.Bola(orelha, new(0, .05f, .067f), new(.20f, .318f, .177f), "f57260");
            _olhos[i] = f.Grupo(_corpo, "Olho", new(.198f * s, .606f, .542f));
            f.Bola(_olhos[i], Vector3.Zero, new(.104f, .142f, .077f), Cafe);
            f.Bola(_olhos[i], new(-.012f, .03f, .038f), Vector3.One * .033f, "ffffff");
            f.Bola(_corpo, new(s * .315f, .478f, .487f), new(.144f, .076f, .051f), "ff9380");
            f.Bola(_corpo, new(s * .048f, .446f, .576f), new(.097f, .037f, .035f), Cafe)
                .RotationDegrees = new(0, 0, s * 17);
            for (int j = 0; j < 2; j++)
            {
                var pe = f.Grupo(_raiz, "Pata", new(s * .24f, .106f, j == 0 ? .255f : -.222f));
                _pes[2 * i + j] = pe;
                f.Bola(pe, Vector3.Zero, new(.255f, .22f, .31f), Creme);
            }
        }
        f.Bola(_corpo, new(0, .518f, .595f), new(.114f, .078f, .061f), Cafe);
        f.Cilindro(_corpo, new(0, 1.077f, .06f), .052f, .25f, "548631");
        f.Bola(_corpo, new(.124f, 1.173f, .055f), new(.343f, .126f, .203f), "93d439").RotationDegrees = new(0, 0, 26);
        f.Bola(_corpo, new(-.11f, 1.13f, .055f), new(.266f, .108f, .167f), "65b73a").RotationDegrees = new(0, 0, -26);
        _coracao = f.Grupo(_raiz, "Coração", Vector3.Zero);
        for (int s = -1; s <= 1; s += 2)
            f.Bola(_coracao, new(.062f * s, 0, 0), new(.193f, .32f, .14f), "ff3854").RotationDegrees = new(0, 0, -s * 39);
    }

    public void Animar(Lanche estado, float tempo, Vector3? alvo = null)
        => Animar(estado.Aproximacao, estado.Mastigando, tempo, alvo);

    public void Animar(float aproximacao, float mastigando, float tempo, Vector3? alvo)
    {
        float u = Mathf.SmoothStep(0, 1, aproximacao);
        bool andando = u > 0 && u < 1;
        float passo = andando ? Mathf.Sin(tempo * 16) : 0;
        float mastiga = mastigando > 0 ? Mathf.Abs(Mathf.Sin(mastigando * 11)) : 0;
        Vector3 repouso = new(2.64f, 0, -1.25f);
        if (alvo.HasValue) repouso = alvo.Value + new Vector3(.12f, 0, -1.19f);
        _raiz.Position = repouso.Lerp(alvo.HasValue ? alvo.Value + new Vector3(.08f, 0, -.87f)
            : Alimentador.Tigela + new Vector3(.41f, 0, -.77f), u);
        _raiz.Rotation = new(0, alvo.HasValue ? -.08f : -.14f - .37f * u, 0);
        _corpo.Position = new(0, .015f * Mathf.Sin(tempo * 3) + .068f * Mathf.Abs(passo) - .05f * mastiga, 0);
        _corpo.Rotation = new(.19f * mastiga, 0, .042f * Mathf.Sin(tempo * 2.5f));
        _rabo.Rotation = new(0, .79f * Mathf.Sin(tempo * 6), 0);
        for (int i = 0; i < _pes.Length; i++)
        {
            float apoio = (i == 0 || i == 3) ? passo : -passo;
            var pe = _pes[i];
            pe.Position = new(pe.Position.X, .106f + .065f * Mathf.Max(0, apoio),
                (i % 2 == 0 ? .255f : -.222f) + .1f * apoio);
        }
        foreach (var olho in _olhos)
            olho.Scale = new(1, tempo % 3.25f > 3.12f || mastiga > .6f ? .11f : 1, 1);
        _coracao.Visible = mastigando > 0;
        _coracao.Position = new(0, 1.45f + (1.25f - mastigando) * .45f, 0);
        _coracao.Scale = Vector3.One * Mathf.Clamp(mastigando * 3, .01f, 1);
    }
}
