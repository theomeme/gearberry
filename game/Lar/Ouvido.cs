using Godot;
using System.Collections.Generic;
using System.Linq;
using Ponto = System.Numerics.Vector3;

namespace Gearberry;

// O que o passeio conta a quem cuida do som: o chão sob os pés, o céu, as árvores e o lugar de cada máquina fixa.
public partial class Passeio
{
    float giroDasPas;

    public float Molhado => clima.Molhado;
    // Uma volta tem quatro pás. O número muda quando uma delas passa pelo ponto mais baixo.
    public int PasQuePassaram => Mathf.FloorToInt(giroDasPas / (Mathf.Pi / 2));
    public Vector3 CuboDoMoinho => pas.GlobalPosition;

    // Os pássaros cantam da copa das árvores que também dão madeira.
    public IReadOnlyList<Ponto> Copas() => [.. fontes.Where(a => a.Tipo == Insumo.Madeira).Select(a => new Ponto(a.Centro.X, 4, a.Centro.Y))];

    public Palco Palco() => new()
    {
        Bomba = new(HortaSolar.Motor.X, .6f, HortaSolar.Motor.Z),
        Estufa = new(HortaSolar.Estufa.X, 1, HortaSolar.Estufa.Z),
        Serraria = Fixa(Extrator.Serraria),
        Pedreira = Fixa(Extrator.Pedreira),
        Moenda = new(-14.65f, 1, -7),
        Celeiro = new(15, 1.4f, -1.4f),
        Distribuidor = new(11.42f, 1, -11.1f),
        Mesa = Medida(MesaDosMochis.Lugar),
        Tigela = Medida(SalaDosPets.LugarDaAgua),
        Celula = static c => Medida(QuintalSolar.Pos(c) + Vector3.Up),
        Roletes = new(-3.4f, Praca.Piso + .81f, 19.45f),
        Balcao = static lugar => Medida(Barraca.Balcao(lugar))
    };

    static Ponto Medida(Vector3 p) => new(p.X, p.Y, p.Z);
    Ponto Fixa(Extrator tipo)
    {
        var c = postos.Find(p => p.Tipo == tipo)!.Centro;
        return new(c.X, 1, c.Y);
    }

    public Som Piso()
    {
        if (AlturaPonte(pos) > .3f) return Mistura.PassoNoVidro;
        if (Dentro) return Mistura.PassoNaMadeira;
        if (NoLago is >= Banho.Vau and var banho) return banho == Banho.Mergulho ? Mistura.BracadaFunda : banho == Banho.Nadando ? Mistura.Bracada : Mistura.PassoNaAgua;
        if (RedeAtiva is { } f)
        {
            if (f.Industria.Galpoes.Exists(g => g.Planta.Tem(pos.X, pos.Y, .2f))) return Mistura.PassoNaPedra;
            if (f.Industria.Lavouras.Exists(l => l.Planta.Tem(pos.X, pos.Y))) return Mistura.PassoNaTerra;
        }
        bool terra = Campo.Trilha(pos.X, pos.Y) < 1 || NoPatio(pos.X, pos.Y) || Integrado && (Praca.Terra(pos.X, pos.Y) < 1 || Campo.Lago(pos.X, pos.Y) < 1.17f);
        return terra ? Mistura.PassoNaTerra : Mistura.PassoNaGrama;
    }
}
