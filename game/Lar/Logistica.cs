using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Gearberry;

public sealed record Carga(int Origem, double Inicio);

public enum Divisao { Preferencia, Proporcional, Exclusiva, Inteligente }

// Cada módulo tem sua própria água e ciclo. A estufa original controla a linha inteira.
public sealed class Logistica
{
    public const int Maximo = 200, Preco = 20;
    public const double Viagem = 6;
    public List<Irrigacao> Modulos { get; init; } = [];
    public List<Carga> EmTransito { get; init; } = [];
    [JsonInclude] public int Proximo { get; private set; }
    [JsonInclude] public Divisao Modo { get; private set; }
    [JsonIgnore] public int Total => 1 + Modulos.Count;
    [JsonIgnore] public int Pendentes
    {
        get
        {
            int total = 0;
            foreach (var modulo in Modulos) if (modulo.Cultivo == Irrigacao.Ciclo) total++;
            return total;
        }
    }

    public void Trocar() => Modo = (Divisao)(((int)Modo + 1) % 4);

    internal bool Valida(Fazenda f)
    {
        if (f.Horta.PausaLocal || Modulos == null || Modulos.Count >= Maximo || !System.Enum.IsDefined(Modo) ||
            Proximo < 0 || Proximo >= Total || EmTransito == null ||
            EmTransito.Count + f.Celeiro.Estoque > Celeiro.Capacidade ||
            ((Modulos.Count > 0 || EmTransito.Count > 0) && f.Horta.Etapa != MontagemRural.Completa)) return false;
        if (!Modulos.TrueForAll(m => m is { Valida: true, Etapa: MontagemRural.Completa, Colheitas: 0, Enviados: 0 })) return false;
        double anterior = f.Tempo - Viagem;
        foreach (var carga in EmTransito)
        {
            if (carga == null || carga.Origem < 0 || carga.Origem >= Total ||
                !(carga.Inicio > anterior && carga.Inicio <= f.Tempo)) return false;
            anterior = carga.Inicio;
        }
        return f.Celeiro.Valido(f.Horta.Enviados - EmTransito.Count);
    }

    internal void Avancar(Fazenda f, double passo, bool chuva)
    {
        if (EmTransito.Count > 0 && f.Tempo - EmTransito[0].Inicio >= Viagem && f.Celeiro.Depositar())
            EmTransito.RemoveAt(0);
        // A primeira vaga da esteira roda entre os coletores, inclusive o original.
        int inicio = Proximo;
        for (int i = 0; i < Total; i++)
        {
            int indice = (inicio + i) % Total;
            var modulo = indice == 0 ? f.Horta : Modulos[indice - 1];
            int antes = EmTransito.Count;
            modulo.Avancar(passo, chuva, f, indice);
            if (EmTransito.Count != antes) Proximo = (indice + 1) % Total;
        }
    }

    internal bool Embarcar(double tempo, int origem)
    {
        if (EmTransito.Count > 0 && tempo - EmTransito[^1].Inicio < .5) return false;
        EmTransito.Add(new(origem,tempo));
        return true;
    }
}
