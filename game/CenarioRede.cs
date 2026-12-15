using Godot;
using System;
using System.Linq;
using System.Collections.Generic;

public sealed class CenarioRede
{
    private sealed record Objeto(Modelo Modelo, Pingo? Pet);
    private sealed record Trecho(Transporte Tubo, int[] Rota, Node3D Cargas, List<Node3D> Frutas);
    public readonly Node3D Raiz;
    private readonly Node3D _grade, _gramado;
    private readonly Formas _f;
    private readonly Modelos _modelos;
    private readonly Dictionary<Estacao, Objeto> _objetos = new();
    private readonly Dictionary<Canal, Trecho> _trechos = new();
    private readonly Modelo[] _previas = new Modelo[7];
    private Rede _rede = Rede.Vazia();
    public static Vector3 Chao(int p) => new((p % Rede.Passo - 7) * 1.5f, 0, (p / Rede.Passo - 3.5f) * 1.5f);
    public static int Casa(Vector3 pos) => Rede.Casa(Mathf.RoundToInt(pos.X / 1.5f + 6), Mathf.RoundToInt(pos.Z / 1.5f + 3.5f));

    private static string Fruta(int p) => p == Rede.Pereira ? "ffd039" : p == Rede.Laranjeira ? "ff7715" : "ee363d";

    public CenarioRede(Node3D pai, Formas f, bool sitio = false)
    {
        _f = f;
        _modelos = new(f);
        Raiz = f.Grupo(pai, sitio ? "Quintal" : "PomarLivre", Vector3.Zero);
        _grade = f.Grupo(Raiz, "Grade", Vector3.Zero);
        _gramado = f.Grupo(Raiz, "Gramado", Vector3.Zero);
        Paisagem();
        if (sitio) CasaRural.Construir(Raiz, f);
        var caixa = f.Grupo(Raiz, "Prateleira", Vector3.Zero);
        for (int i = 0; i < _previas.Length; i++)
        {
            _previas[i] = _modelos.Criar(caixa, i, sitio: sitio);
            _previas[i].Raiz.Visible = false;
            foreach (var node in _previas[i].Raiz.FindChildren("*", "MeshInstance3D", true, false))
                ((MeshInstance3D)node).Transparency = .38f;
        }
    }

    private void Paisagem()
    {
        var campo = _f.Grupo(Raiz, "Sítio", Vector3.Zero);
        _f.Caixa(campo, new(0, -.14f, 0), new(36, .22f, 25), "81b849");
        _f.Caixa(_grade, new(0, -.075f, 0), new(19.61f, .12f, 12.11f), "578749");
        for (int z = 0; z < Rede.Altura; z++)
            for (int x = 0; x < Rede.Largura; x++)
                _f.Caixa(_grade, Chao(Rede.Casa(x, z)) + Vector3.Down * .05f, new(1.47f, .1f, 1.47f), (x + z) % 2 == 0 ? "9dca62" : "90c259");
        _f.Caixa(_gramado, new(0, -.065f, 0), new(24, .13f, 16), "88bc50");
        var rng = new Random(714);
        float R(float a, float b) => Mathf.Lerp(a, b, rng.NextSingle());
        // Uma trilha livre de obstáculos dá espaço para observar a fábrica de frente.
        for (int i = -17; i <= 17; i++)
        {
            for (int j = 0; j < 3; j++)
            {
                var pedra = _f.Cilindro(campo, new(i * .7f + .24f * (j % 2), .002f, 7.2f + j * .56f), R(.62f, .8f), .054f, j % 2 == 0 ? "e7bf87" : "dfb477");
                pedra.Scale *= new Vector3(1.07f, 1, .81f);
            }
        }
        foreach (int s in new[] { -1, 1 })
        {
            for (int i = -7; i <= 7; i++)
            {
                float z = s < 0 ? -7.45f : 10.1f;
                _f.Caixa(campo, new(i * 2, .43f, z), new(.19f, .95f, .19f), "a45a2e");
                _f.Caixa(campo, new(i * 2, .92f, z), new(.24f, .12f, .24f), "ffe0a2");
                if (i < 7) foreach (float y in new[] { .28f, .68f })
                    _f.Caixa(campo, new(i * 2 + 1, y, z), new(2, .13f, .1f), "f3ba75");
            }
            foreach (int z in new[] { -6, -2, 3, 7 })
            {
                float x = s == 1 ? 12.8f : -14;
                x += R(-.45f, .45f);
                _f.Cilindro(campo, new(x, 1, z), .46f, 2.2f, "905334");
                for (int j = -1; j <= 1; j++)
                    _f.Bola(campo, new(x + j * .75f, 2.55f - Math.Abs(j) * .68f, z), new(2.25f, 2.65f, 2.41f), j == 0 ? "73b742" : "469445");
            }
        }
        for (int i = 0; i < 830; i++)
        {
            float x = R(-15, 15), z = R(-9, 10);
            bool centro = Mathf.Abs(x) < 10.05f && Mathf.Abs(z) < 6.2f;
            if (centro && i % 3 != 0 || z > 6.8f && z < 8.8f || x < -9.7f && x > -11.35f && Mathf.Abs(z) < 6) continue;
            var pai = centro ? _gramado : campo;
            var p = new Vector3(x, .025f, z);
            if (!centro && i % 4 == 0)
            {
                _f.Bola(pai, p, new(1.05f, R(.5f, 1.22f), 1), i % 3 == 0 ? "69a739" : "40924c");
                continue;
            }
            for (int j = -1; j <= 1; j++)
                _f.Bola(pai, p + Vector3.Right * j * .075f, new(.06f, .22f, .075f), i % 2 == 0 ? "629d46" : "b9d952").RotationDegrees = new(0, 0, -j * 30);
            if (i % (centro ? 5 : 2) != 0) continue;
            string cor = i % 5 == 0 ? "ff8568" : i % 3 == 0 ? "ffc433" : "fff5d3";
            for (int j = 0; j < 5; j++)
            {
                float a = j * Mathf.Tau / 5;
                _f.Bola(pai, p + new Vector3(.095f * Mathf.Cos(a), .14f + .04f * Mathf.Sin(a), .075f * Mathf.Sin(a)), Vector3.One * .134f, cor);
            }
            _f.Bola(pai, p + new Vector3(0, .17f, .04f), Vector3.One * .11f, "ffac26");
        }
    }

    public void Montar(Rede rede, int[][] rotas)
    {
        _rede = rede;
        foreach (var u in _objetos.Keys.Except(rede.Unidades).ToArray())
        {
            var raiz = _objetos[u].Modelo.Raiz;
            raiz.Visible = false; raiz.QueueFree();
            _objetos.Remove(u);
        }
        foreach (var u in rede.Unidades)
        {
            if (_objetos.ContainsKey(u)) continue;
            var m = _modelos.Criar(Raiz, u.Tipo, fruta: Fruta(u.Casa), sitio: rede.Sitio);
            m.Raiz.Position = Chao(u.Casa);
            if (rede.Fixa(u.Casa) && u.Tipo == 0) m.Raiz.Scale = Vector3.One * 1.22f;
            if (u.Tipo == 4)
            {
                // As patas ficam na mesma plataforma da tigela, acima da grama.
                _f.Caixa(m.Raiz, new(0, .095f, -1.36f), new(1.38f, .18f, 1.39f), "77482c");
                for (int j = -2; j <= 2; j++)
                    _f.Caixa(m.Raiz, new(j * .273f, .202f, -1.36f), new(.263f, .07f, 1.39f), j % 2 == 0 ? "dfa056" : "ecb667");
            }
            _objetos.Add(u, new(m, u.Tipo == 4 ? new Pingo(m.Raiz, _f) : null));
        }
        foreach (var c in _trechos.Keys.ToArray())
        {
            int i = Array.IndexOf(rede.Canais, c);
            var trecho = _trechos[c];
            if (i >= 0 && trecho.Rota.SequenceEqual(rotas[i])) continue;
            trecho.Tubo.Remover();
            trecho.Cargas.Visible = false; trecho.Cargas.QueueFree();
            _trechos.Remove(c);
        }
        for (int i = 0; i < rotas.Length; i++)
        {
            var c = rede.Canais[i];
            if (_trechos.ContainsKey(c)) continue;
            var tubo = new Transporte(Raiz, _f, rotas[i], c.Tipo, Chao, rede.Tipo(c.De) >= 5);
            _trechos[c] = new(tubo, rotas[i], _f.Grupo(Raiz, "Cargas", Vector3.Zero), new());
        }
    }

    public int LigacaoEm(Camera3D camera, Vector2 mouse)
    {
        int alvo = -1; float limite = 19;
        for (int i = 0; i < _rede.Canais.Length; i++)
        {
            float d = _trechos[_rede.Canais[i]].Tubo.DistanciaNaTela(camera, mouse);
            if (d < limite) { alvo = i; limite = d; }
        }
        return alvo;
    }

    public void Animar(Fluxo? fluxo, float tempo, int mover, int tipo, int casa)
    {
        _grade.Visible = fluxo == null;
        _gramado.Visible = fluxo != null;
        for (int i = 0; i < _previas.Length; i++)
        {
            var m = _previas[i].Raiz;
            m.Visible = i == tipo && mover < 0 && casa >= 0;
            if (m.Visible) m.Position = Chao(casa) + Vector3.Up * .15f;
        }
        foreach (var (u, obj) in _objetos)
        {
            var m = obj.Modelo;
            var p = fluxo?.Postos[u.Casa];
            m.Raiz.Position = u.Casa == mover && casa >= 0 ? Chao(casa) + Vector3.Up * .14f : Chao(u.Casa);
            m.Luz.MaterialOverride = _f.Cor(p?.Bloqueado == true ? "ff7838" : p?.Decorrido > 0 ? "a4ff65" : "ffbc41");
            switch (u.Tipo)
            {
                case 0:
                    m.Animada.Rotation = new(0, 0, .035f * Mathf.Sin(tempo * 1.9f + u.Casa)); break;
                case 1:
                    m.Animada.Rotation = new(0, (p?.Progresso ?? 0) * Mathf.Tau, 0); break;
                case 2:
                    for (int j = 0; j < m.Estoque.Length; j++) m.Estoque[j].Visible = p == null ? j < 2 : j < p.Estoque + p.Prontas;
                    break;
                case 3:
                    m.Animada.Rotation = new(0, (p?.Progresso ?? 0) * Mathf.Tau * 4, 0); break;
                case 5:
                    m.Animada.Rotation = new((p?.Progresso ?? 0) * Mathf.Tau, 0, 0); break;
                case 6:
                    float nivel = p == null ? .52f : (p.Estoque + p.Prontas) * .26f;
                    m.Animada.Visible = nivel > 0;
                    m.Animada.Scale = new(1.16f, Mathf.Max(.01f, nivel), 1.16f);
                    m.Animada.Position = new(0, .41f + nivel / 2, 0);
                    break;
                case 4:
                    if (_rede.Sitio) m.Estoque[0].Visible = p?.Agua > 0;
                    float fase = p?.Progresso ?? 0;
                    m.Animada.Visible = p?.Estoque > 0 && fase < .7f;
                    float uPet = Mathf.Clamp(Mathf.Min((fase - .35f) * 4, (1 - fase) * 5), 0, 1);
                    obj.Pet!.Animar(uPet, fase > .7f ? (1 - fase) * 4 : 0, tempo, new Vector3(_rede.Sitio ? -.23f + .5f * Mathf.SmoothStep(.55f, .75f, fase) : .15f, .237f, -.15f));
                    break;
            }
        }
        for (int i = 0; i < _rede.Canais.Length; i++)
        {
            var c = _rede.Canais[i]; var t = _trechos[c];
            t.Tubo.Animar(fluxo?.Tempo ?? 0);
            int n = 0;
            if (fluxo != null)
            {
                var ramo = fluxo.Ramos[i];
                foreach (int fim in ramo.Chegadas)
                {
                    if (n >= t.Frutas.Count)
                    {
                        var carga = _f.Grupo(t.Cargas, "Item", Vector3.Zero);
                        if (ramo.Agua)
                        {
                            _f.Bola(carga, Vector3.Zero, Vector3.One * .48f, "119aff");
                            _f.Bola(carga, new(-.07f, .145f, .136f), Vector3.One * .107f, "adfaff");
                        }
                        else if (ramo.Destino.Unidade.Tipo == 4) _modelos.Racao(carga, Vector3.Zero);
                        else _f.Maca(carga, Vector3.Zero, 1.17f, _rede.Sitio && _rede.Tipo(c.De) == 0 ? Fruta(c.De) : "ee363d");
                        t.Frutas.Add(carga);
                    }
                    var item = t.Frutas[n++];
                    item.Visible = true;
                    item.Position = t.Tubo.Posicao(1f - (fim - fluxo.Agora) / (float)ramo.Duracao);
                }
            }
            for (; n < t.Frutas.Count; n++) t.Frutas[n].Visible = false;
        }
    }

    public Vector3 Desviar(Vector3 pos)
    {
        foreach (var (u, obj) in _objetos)
        {
            Afastar(obj.Modelo.Raiz.Position, 1);
            if (u.Tipo == 4) Afastar(Chao(u.Casa - Rede.Passo), .71f);
        }
        foreach (var t in _trechos.Values) pos = t.Tubo.Desviar(pos);
        return _rede.Sitio ? CasaRural.Desviar(pos) : pos;
        void Afastar(Vector3 p, float raio)
        {
            var d = pos - p; d.Y = 0;
            if (d.Length() < raio) pos += (d.IsZeroApprox() ? Vector3.Back : d.Normalized()) * (raio - d.Length());
        }
    }
}
