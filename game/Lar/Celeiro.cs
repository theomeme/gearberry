using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Gearberry;

public sealed class Celeiro
{
    public const int Capacidade = 12;
    public const double Intervalo = 2;
    [JsonInclude] public int Estoque { get; private set; }
    [JsonInclude] public bool Automatico { get; private set; } = true;
    [JsonInclude] public int ParaCozinha { get; private set; }
    [JsonInclude] public int ParaOficina { get; private set; }
    [JsonInclude] public bool VezDaOficina { get; private set; }
    [JsonInclude] public double Espera { get; private set; }

    internal bool Valido(int enviados) =>
        Estoque is >= 0 and <= Capacidade && Espera is >= 0 and <= Intervalo &&
        ParaCozinha >= 0 && ParaOficina >= 0 && (long)Estoque + ParaCozinha + ParaOficina <= enviados;

    public void Alternar() => Automatico = !Automatico;

    internal bool Depositar()
    {
        if (Estoque >= Capacidade) return false;
        Estoque++;
        return true;
    }

    internal Maquina? Destino(List<Maquina> maquinas)
    {
        Maquina? cozinha = null, oficina = null;
        foreach (var m in maquinas)
        {
            if (!m.Ativa || m.Entrada >= Fazenda.LimiteEntrada) continue;
            if (m.Tipo == Tipo.Cozinha && (cozinha == null || m.Entrada < cozinha.Entrada)) cozinha = m;
            if (m.Tipo == Tipo.Oficina && (oficina == null || m.Entrada < oficina.Entrada)) oficina = m;
        }
        return VezDaOficina ? oficina ?? cozinha : cozinha ?? oficina;
    }

    internal void Avancar(double passo, List<Maquina> maquinas)
    {
        if (!Automatico || Estoque == 0) return;
        Espera = System.Math.Min(Intervalo, Espera + passo);
        if (Espera < Intervalo || Destino(maquinas) is not { } destino) return;
        destino.Entrada++;
        Estoque--;
        Espera = 0;
        VezDaOficina = destino.Tipo == Tipo.Cozinha;
        if (VezDaOficina) ParaCozinha++;
        else ParaOficina++;
    }
}
