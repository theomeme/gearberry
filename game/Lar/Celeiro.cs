using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Gearberry;

public sealed class Celeiro
{
    public const int Capacidade = 12;
    // Segundos entre duas saídas para a grade.
    [JsonInclude] public bool Rapido { get; private set; }
    [JsonIgnore] public double Intervalo => Rapido ? 2 : 4;

    // A caixa em viagem mantém a fração do percurso.
    internal void Acelerar()
    {
        if (Rapido) return;
        Rapido = true;
        Espera /= 2;
    }
    [JsonInclude] public int Alvo { get; private set; }
    [JsonInclude] public int Turno { get; private set; }

    internal void Cancelar(int id)
    {
        if (Alvo != id) return;
        Alvo = 0;
        Espera = 0;
    }
    [JsonInclude] public int Estoque { get; private set; }
    [JsonInclude] public bool Automatico { get; private set; } = true;
    [JsonInclude] public int ParaCozinha { get; private set; }
    [JsonInclude] public int ParaOficina { get; private set; }
    [JsonInclude] public bool VezDaOficina { get; private set; }
    [JsonInclude] public double Espera { get; private set; }

    internal bool Valido(int enviados) =>
        Turno is >= 0 and < 5 && Alvo >= 0 && Estoque is >= 0 and <= Capacidade && Espera >= 0 && Espera <= Intervalo &&
        ParaCozinha >= 0 && ParaOficina >= 0 && (long)Estoque + ParaCozinha + ParaOficina <= enviados;

    public void Alternar() => Automatico = !Automatico;

    internal bool Depositar()
    {
        if (Estoque >= Capacidade) return false;
        Estoque++;
        return true;
    }

    internal Maquina? Destino(List<Maquina> maquinas, Prioridade prioridade = Prioridade.Alternar, bool suspender = false, Divisao modo = Divisao.Preferencia)
    {
        Maquina? cozinha = null, oficina = null;
        foreach (var m in maquinas)
        {
            if (!m.Ativa || m.Entrada >= Fazenda.LimiteEntrada) continue;
            if (m.Id == Alvo && Alvo != 0 && (m.Tipo == Tipo.Cozinha || m.Tipo == Tipo.Oficina && !suspender)) return m;
            if (m.Tipo == Tipo.Cozinha && (cozinha == null || m.Entrada < cozinha.Entrada)) cozinha = m;
            if (!suspender && m.Tipo == Tipo.Oficina && (oficina == null || m.Entrada < oficina.Entrada)) oficina = m;
        }
        bool preferirOficina = prioridade == Prioridade.Oficina || prioridade == Prioridade.Alternar && VezDaOficina;
        if (modo == Divisao.Exclusiva && prioridade != Prioridade.Alternar)
            return preferirOficina ? oficina : cozinha;
        if (modo == Divisao.Proporcional && prioridade != Prioridade.Alternar && Turno == 4)
            preferirOficina = !preferirOficina;
        if (modo == Divisao.Inteligente && cozinha != null && oficina != null)
        {
            int falta = cozinha.Entrada * 3 - oficina.Entrada * 2;
            if (falta != 0) preferirOficina = falta > 0;
        }
        return preferirOficina ? oficina ?? cozinha : cozinha ?? oficina;
    }

    internal void Avancar(double passo, List<Maquina> maquinas, Prioridade prioridade = Prioridade.Alternar, bool suspender = false, Divisao modo = Divisao.Preferencia)
    {
        if (!Automatico || Estoque == 0) return;
        var destino = Destino(maquinas, prioridade, suspender, modo);
        if (destino == null) { Cancelar(Alvo); return; }
        if (Alvo != destino.Id) { Alvo = destino.Id; Espera = 0; }
        Espera += passo;
        if (Espera < Intervalo) return;
        Alvo = 0;
        if (modo == Divisao.Proporcional) Turno = (Turno + 1) % 5;
        destino.Entrada++;
        Estoque--;
        Espera = 0;
        VezDaOficina = destino.Tipo == Tipo.Cozinha;
        if (VezDaOficina) ParaCozinha++;
        else ParaOficina++;
    }
}
