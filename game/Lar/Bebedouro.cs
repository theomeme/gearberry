using System;
using System.Text.Json.Serialization;

namespace Gearberry;

// Tigela de água dos Mochis. A rede do poço e a bomba da grade enchem a mesma vasilha.
public sealed class Bebedouro
{
    public const int Capacidade = 4, Mochis = 5;
    // Um Mochi bebe a cada 20 s. A visita cobre a ida mais longa, desde a cama do Cinza.
    public const double Percurso = Irrigacao.Percurso, Sede = 20, Visita = 9;

    [JsonInclude] public int Agua { get; private set; }
    [JsonInclude] public int Goles { get; private set; }
    [JsonInclude] public double Transporte { get; private set; }
    [JsonInclude] public double Espera { get; private set; }

    // Tudo o que já caiu na tigela. Só aumenta, e por isso marca cada chegada.
    [JsonIgnore] public int Recebida => Agua + Goles;
    // Quem bebe a seguir, na ordem dos lugares da sala.
    [JsonIgnore] public int Vez => Goles % Mochis;

    [JsonIgnore] public bool Valido =>
        Agua is >= 0 and <= Capacidade && Goles >= 0 && Transporte is >= 0 and < Percurso &&
        Espera is >= 0 and < Sede && (Agua > 0 || Espera <= Sede - Visita);

    public static bool Ligado(Fazenda f) => f.Tubos.Distancia(Tubulacao.Casa) >= 0;
    // O abrigo da grade entrega na mesma tigela.
    public static bool PelaGrade(Fazenda f) => f.Ligacoes.Exists(l => l.Destino == 1 && l.Recurso == Recurso.Agua);
    public bool Enchendo(Fazenda f, bool chuva) => Agua < Capacidade && f.Horta.BombaLigada && !chuva && Ligado(f);

    // Segundos desde o último gole, contínuos entre os passos da simulação.
    public double Relogio(Fazenda f) => Math.Min(Espera + f.Fracao, Agua > 0 ? Sede : Sede - Visita);

    internal void Receber() => Agua = Math.Min(Capacidade, Agua + 1);

    // Devolve verdadeiro quando os cinco terminam uma rodada.
    internal bool Avancar(double passo, bool chuva, Fazenda f)
    {
        // Com a tigela vazia ninguém sai do lugar.
        Espera = Math.Min(Espera + passo, Agua > 0 ? Sede : Sede - Visita);
        bool bebeu = Espera >= Sede;
        if (bebeu)
        {
            Espera = 0;
            Agua--;
            Goles++;
        }
        if (!Ligado(f)) Transporte = 0;
        else if (Enchendo(f, chuva) && (Transporte += passo) >= Percurso)
        {
            Transporte = 0;
            Agua++;
        }
        return bebeu && Vez == 0;
    }
}
