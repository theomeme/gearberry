using System.Text.Json.Serialization;

namespace Gearberry;

public enum Prioridade { Alternar, Cozinha, Oficina }

public sealed class Central
{
    [JsonInclude] public Prioridade Preferencia { get; private set; }
    [JsonInclude] public bool VenderExcedente { get; private set; }
    [JsonInclude] public bool GarantirRacoes { get; private set; }
    [JsonInclude] public bool PouparEnergia { get; private set; }
    [JsonInclude] public int Meta { get; private set; } = 5;
    [JsonInclude] public int Reserva { get; private set; } = 20;
    [JsonInclude] public int Vendidos { get; internal set; }

    // Os contadores da campanha zeram a cada pedido. A torre acompanha uma janela contínua.
    [JsonInclude] internal System.Collections.Generic.List<double> Entregas { get; private set; } = [];

    internal bool Valida(Irrigacao h, double tempo, int refeicoes) =>
        Entregas != null && Entregas.Count <= refeicoes && Entregas.TrueForAll(t => t > tempo - 60 && t <= tempo) && System.Enum.IsDefined(Preferencia) &&
        Meta is 1 or 3 or 5 && Reserva is 20 or 35 or 50 &&
        Vendidos >= 0 && Vendidos <= h.Colheitas - h.Enviados;

    public void Priorizar(Prioridade valor) => Preferencia = valor;
    public void AlternarVenda() => VenderExcedente = !VenderExcedente;
    public void AlternarRacoes() => GarantirRacoes = !GarantirRacoes;
    public void AlternarEnergia() => PouparEnergia = !PouparEnergia;
    public void MudarMeta() => Meta = Meta == 5 ? 1 : Meta + 2;
    public void MudarReserva() => Reserva = Reserva == 50 ? 20 : Reserva + 15;

    public bool FaltamRacoes() => GarantirRacoes && Entregas.Count < Meta;
    public Prioridade Efetiva() => FaltamRacoes() ? Prioridade.Cozinha : Preferencia;
    public bool SuspenderOficinas(Fazenda f) => PouparEnergia && f.Capacidade > 0 &&
        f.Energia * 100 < f.Capacidade * Reserva;
}
