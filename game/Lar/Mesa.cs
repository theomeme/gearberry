using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace Gearberry;

// Mesa da sala dos Mochis. A comida chega por uma esteira na fachada e quatro deles comem juntos.
public sealed class Mesa
{
    public const int Limite = 12, Minimo = 4, Convidados = 4;
    // Segundos de um lanche: a ida mais longa, a refeição e a volta.
    public const double Intervalo = 60, Chegada = 7, Refeicao = 5, Duracao = 18;
    public static readonly Insumo[] Cardapio = [Insumo.Morango,Insumo.Pao,Insumo.Torta];
    public static readonly Junta Porta = new(3,0);
    public static bool Serve(Insumo tipo) => tipo is Insumo.Morango or Insumo.Pao or Insumo.Torta;
    public static int Valor(Insumo tipo) => tipo switch { Insumo.Morango=>1, Insumo.Pao=>2, _=>4 };

    public sealed record Meta(string Nome,string Dica,int Morangos,int Paes,int Tortas,int Premio);
    static readonly Meta[] metas =
    [
        new("Primeiro lanche","Leve 4 porções à mesa dos Mochis. A torre de cultivo dá morangos.",0,0,0,60),
        new("Pão quentinho","Sirva 4 pães. O moinho faz a farinha e a padaria fica no galpão.",0,4,0,80),
        new("Lanche completo","Sirva 4 morangos, 4 pães e 4 tortas no mesmo lanche.",4,4,4,100),
        new("Mesa farta","Encha a mesa com 12 porções de cada comida.",12,12,12,150)
    ];
    public static int Metas => metas.Length;
    public static Meta Objetivo(int i) => metas[i];

    [JsonInclude] internal Dictionary<Insumo,int> Comida { get; private set; } = [];
    // Segundos desde o começo do último lanche. A mesa nova já pode servir.
    [JsonInclude] public double Espera { get; private set; } = Intervalo;
    [JsonInclude] public bool Servindo { get; private set; }
    [JsonInclude] public double Relogio { get; private set; }
    [JsonInclude] public int Porcoes { get; private set; }
    [JsonInclude] public int Comidas { get; private set; }
    [JsonInclude] public int Lanches { get; private set; }
    [JsonInclude] public int Feitas { get; private set; }

    public int Quantidade(Insumo tipo) => Comida.GetValueOrDefault(tipo);
    [JsonIgnore] public int Total => Comida.Values.Sum();
    [JsonIgnore] public Meta? Proxima => Feitas<metas.Length ? metas[Feitas] : null;
    // Segundos contínuos entre os passos da simulação.
    public double Tempo(Fazenda f) => Servindo ? Math.Min(Relogio+f.Fracao,Duracao) : 0;
    [JsonIgnore] public double Falta => Math.Max(0,Intervalo-Espera);

    [JsonIgnore] internal bool Valida => Comida!=null && Comida.All(c=>Serve(c.Key) && c.Value is >= 0 and <= Limite) &&
        Espera is >= 0 and <= Intervalo && Relogio is >= 0 and < Duracao && (Servindo || Relogio==0 && Porcoes==0 && Comidas==0) &&
        Porcoes>=0 && Porcoes<=Limite*Cardapio.Length && Comidas>=0 && Comidas<=Porcoes && Porcoes-Comidas<=Total && Lanches>=0 && Feitas is >= 0 && Feitas<=metas.Length;

    internal bool Receber(Insumo tipo)
    {
        if (!Serve(tipo) || Quantidade(tipo)>=Limite) return false;
        Comida[tipo]=Quantidade(tipo)+1;
        return true;
    }

    bool Cumpre(Meta m) => Quantidade(Insumo.Morango)>=m.Morangos && Quantidade(Insumo.Pao)>=m.Paes && Quantidade(Insumo.Torta)>=m.Tortas;

    // Devolve a inspiração ganha neste passo.
    internal int Avancar(double passo,Fazenda f)
    {
        Espera=Math.Min(Intervalo,Espera+passo);
        if (!Servindo)
        {
            // Ninguém sai para lanchar enquanto outro Mochi está a caminho da água.
            if (Espera<Intervalo || Total<Minimo || !f.Bebedouro.TodosEmCasa) return 0;
            Servindo=true;
            Espera=0;
            return 0;
        }
        double antes=Relogio;
        Relogio+=passo;
        int ganho=0;
        if (antes<Chegada && Relogio>=Chegada)
        {
            Porcoes=Total;
            Lanches++;
            while (Proxima is {} meta && Cumpre(meta)) { f.Premiar(meta.Premio); Feitas++; }
        }
        // As porções somem aos poucos, um pouco de cada comida.
        int ate=Relogio<Chegada ? 0 : (int)Math.Ceiling(Porcoes*Math.Min(1,(Relogio-Chegada)/Refeicao));
        while (Comidas<ate)
        {
            var tipo=Cardapio.MaxBy(Quantidade);
            Comida[tipo]--;
            Comidas++;
            ganho+=Valor(tipo);
        }
        if (Relogio>=Duracao)
        {
            Servindo=false;
            Relogio=0;
            Porcoes=Comidas=0;
        }
        return ganho;
    }
}
