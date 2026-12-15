using Godot;
using System;

// Cenário da V6. O centro de cada casa é compartilhado pelo desenho e pelo editor.
public sealed class Fazenda
{
    public const float Passo = 1.5f;
    public static Vector3 Chao(int casa) => new((casa % Planta.Colunas - 5) * Passo, 0, (casa / Planta.Colunas - 2.5f) * Passo);
    public static int Casa(Vector3 p) => Planta.Casa(Mathf.RoundToInt(p.X / Passo + 5), Mathf.RoundToInt(p.Z / Passo + 2.5f));
    public readonly Node3D Raiz;
    public readonly Pingo Pingo;
    private readonly Formas _f;
    private readonly Node3D[] _maquinas = new Node3D[5], _cargas = new Node3D[4], _estoque;
    private readonly MeshInstance3D[] _luzes = new MeshInstance3D[5];
    private readonly Transporte?[] _linhas = new Transporte[4];
    private readonly Node3D _rotor, _misturador, _prato, _copa;
    private readonly Lanche _repouso = new();
    private readonly Node3D _grade, _grama;

    public Fazenda(Node3D pai, Formas f)
    {
        _f = f;
        Raiz = f.Grupo(pai, "Fazenda", Vector3.Zero);
        _grade = f.Grupo(Raiz, "Grade", Vector3.Zero);
        _grama = f.Grupo(Raiz, "Gramado", Vector3.Zero);
        Terreno();
        var modelos = new Modelos(f);
        var pecas = new Modelo[5];
        for (int i = 0; i < 5; i++)
        {
            pecas[i] = modelos.Criar(Raiz,i,3);
            _maquinas[i] = pecas[i].Raiz;
            _luzes[i] = pecas[i].Luz;
        }
        _copa = pecas[0].Animada;
        _rotor = pecas[1].Animada;
        _estoque = pecas[2].Estoque;
        _misturador = pecas[3].Animada;
        _prato = pecas[4].Animada;
        Pingo = new Pingo(Raiz, f);
        for (int i = 0; i < 4; i++)
        {
            _cargas[i] = f.Grupo(Raiz, "Carga" + i, Vector3.Zero);
            if (i == 3) modelos.Racao(_cargas[i], Vector3.Zero);
            else f.Maca(_cargas[i], Vector3.Zero, 1.16f);
        }
    }

    private void Terreno()
    {
        var campo = _f.Grupo(Raiz, "Pastagem", Vector3.Zero);
        _f.Caixa(campo, new(0, -.15f, 0), new(25, .2f, 17), "8cc346");
        _f.Caixa(_grade, new(0, -.07f, 0), new(16.64f, .1f, 9.14f), "668947");
        for (int i = 0; i < Planta.Colunas * Planta.Linhas; i++)
            _f.Caixa(_grade, Chao(i) + Vector3.Down * .05f, new(1.473f, .1f, 1.473f), i % 2 == 0 ? "97c85e" : "88be55");
        _f.Caixa(_grama, new(0, -.06f, 0), new(18, .12f, 9.8f), "91c452");
        var sementes = new Random(8);
        for (int i = 0; i < 130; i++)
        {
            var p = new Vector3(sementes.NextSingle() * 16 - 8, .02f, sementes.NextSingle() * 9 - 4.5f);
            for (int j = -1; j <= 1; j++)
                _f.Bola(_grama, p + Vector3.Right * j * .078f, new(.053f, .19f, .073f), i % 2 == 0 ? "62a544" : "b6d950").RotationDegrees = new(0, 0, -32 * j);
            if (i % 5 == 0) _f.Bola(_grama, p + Vector3.Up * .12f, new(.17f, .09f, .17f), i % 3 == 0 ? "ffd55d" : "fff9dd");
        }
        for (int x = -11; x <= 11; x += 2)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                float z = 5.35f * s;
                _f.Caixa(campo, new(x, .39f, z), new(.18f, .94f, .18f), "b26f39");
                _f.Caixa(campo, new(x, .87f, z), new(.24f, .12f, .24f), "ffdf9b");
                if (x < 11)
                    foreach (float y in new[] { .24f, .64f }) _f.Caixa(campo, new(x + 1, y, z), new(2, .14f, .11f), "e7ae64");
            }
        }
        var azar = new Random(46);
        for (int k = 0; k < 390; k++)
        {
            float x = azar.NextSingle() * 23 - 11.5f, z = azar.NextSingle() * 14 - 7;
            if (Mathf.Abs(x) < 8.54f && Mathf.Abs(z) < 4.7f) continue;
            var p = new Vector3(x, .05f, z);
            if (k % 3 == 0)
            {
                _f.Bola(campo, p, new(.89f, .78f, .86f), k % 2 == 0 ? "559d4a" : "6cac37");
                continue;
            }
            _f.Bola(campo, p, new(.27f, .32f, .23f), "448b3e");
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.Tau / 5;
                _f.Bola(campo, p + new Vector3(.1f * Mathf.Cos(a), .2f, .1f * Mathf.Sin(a)), Vector3.One * .15f,
                    k % 2 == 0 ? "fff6d8" : "ff9974");
            }
            _f.Bola(campo, p + Vector3.Up * .26f, Vector3.One * .14f, "ffb02d");
        }
        foreach (int lado in new[] { -1, 1 })
            foreach (int z in new[] { -4, 1, 5 })
            {
                var a = _f.Grupo(campo, "Pomar", new(lado * (z == 1 ? 10.7f : 9.94f), 0, z));
                a.Scale = Vector3.One * 1.68f;
                new Modelos(_f).Arvore(a);
            }
    }

    public void Montar(Planta planta)
    {
        if (!planta.Tracar(out var rotas)) return;
        for (int i = 0; i < 5; i++) _maquinas[i].Position = Chao(planta.Casas[i]);
        for (int i = 0; i < 4; i++)
        {
            _linhas[i]?.Remover();
            _linhas[i] = rotas[i].Length == 0 ? null : new Transporte(Raiz, _f, rotas[i], planta.Ligacoes[i].Tipo);
        }
    }

    public void Prever(Planta planta, int mover, int destino)
    {
        for (int i = 0; i < 5; i++)
            _maquinas[i].Position = i == mover && destino >= 0 ? Chao(destino) + Vector3.Up * .18f : Chao(planta.Casas[i]);
    }

    public int LigacaoEm(Camera3D camera, Vector2 mouse)
    {
        float menor = 24;
        int alvo = -1;
        for (int i = 0; i < 4; i++)
            if (_linhas[i] is Transporte tubo)
            {
                float d = tubo.DistanciaNaTela(camera, mouse);
                if (d < menor) { menor = d; alvo = i; }
            }
        return alvo;
    }

    public void Animar(Producao? ciclo, float t)
    {
        _grade.Visible = ciclo == null;
        _grama.Visible = ciclo != null;
        var pet = ciclo?.Pet ?? _repouso;
        Pingo.Animar(pet, t, _maquinas[4].Position + Vector3.Forward * .17f);
        _prato.Visible = pet.TigelaCheia;
        _copa.Rotation = new(0, 0, .033f * Mathf.Sin(t * 1.75f));
        _rotor.Rotation = new(0, (ciclo?.Tempo ?? t * .13f) * 2.4f, 0);
        _misturador.Rotation = new(0, (ciclo?.Preparo ?? 0) * Mathf.Tau * 4, 0);
        for (int i = 0; i < 3; i++) _estoque[i].Visible = ciclo == null || ciclo.Estoque > i;
        for (int i = 0; i < 5; i++)
            _luzes[i].MaterialOverride = _f.Cor(i == 4 || _linhas[i] != null ? "a6ff74" : "ff8e42");
        for (int i = 0; i < 4; i++)
        {
            float u = ciclo?.Curso[i] ?? -1;
            _cargas[i].Visible = u >= 0;
            if (_linhas[i] is not Transporte transporte) continue;
            transporte.Animar(ciclo?.Tempo ?? 0);
            if (u >= 0) _cargas[i].Position = transporte.Posicao(u);
        }
    }

    public Vector3 Desviar(Vector3 pos)
    {
        foreach (var m in _maquinas) Afastar(m.Position, .92f);
        Afastar(Pingo.Posicao, .72f);
        foreach (var l in _linhas) if (l != null) pos = l.Desviar(pos);
        return pos;
        void Afastar(Vector3 p, float raio)
        {
            var d = pos - p; d.Y = 0;
            if (d.Length() < raio) pos += (d.IsZeroApprox() ? Vector3.Back : d.Normalized()) * (raio - d.Length());
        }
    }
}
