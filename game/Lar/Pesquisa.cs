using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Gearberry;

// A ordem segue os ramos da árvore. Cada descoberta ímpar exige a anterior.
public enum Descoberta { SaidaRapida, PostoTroca, Motores, Separador, BrinquedoMecanico, EsteiraElevada }

public sealed record ProjetoPesquisa(string Nome, int Inspiracao, int Componentes, string Efeito);

// As ideias vêm dos cuidados com os Mochis e a mina fornece as peças.
public sealed class Pesquisa
{
    public const int PorRacao = 2, PorBrinquedo = 3, PorMecanico = 9, PorRodada = 1, BrotosPorComponente = 12, TetoAntigo = 60;

    static readonly ProjetoPesquisa[] projetos =
    [
        new("Saída rápida",30,5,"O celeiro envia um broto a cada 2 s"),
        new("Posto de troca",90,15,"12 brotos vendidos viram 1 componente"),
        new("Motores reforçados",15,10,"Extração e mina trabalham em dobro"),
        new("Separador",45,30,"Escolha que item passa em cada esteira"),
        new("Brinquedo mecânico",30,10,"Com 1 componente, rende 9 de inspiração"),
        new("Esteira elevada",60,20,"Cruze linhas por um piso de vidro")
    ];
    public static readonly Descoberta[] Todas = Enum.GetValues<Descoberta>();
    public static ProjetoPesquisa Projeto(Descoberta d) => projetos[(int)d];
    public static Descoberta? Requer(Descoberta d) => (int)d%2==1 ? d-1 : null;

    [JsonInclude] public int Inspiracao { get; private set; }
    [JsonInclude] internal HashSet<Descoberta> Feitas { get; private set; } = [];
    [JsonInclude] public bool Trocar { get; private set; }
    [JsonInclude] public bool Mecanicos { get; private set; }
    [JsonInclude] public int Brotos { get; private set; }

    public bool Tem(Descoberta d) => Feitas.Contains(d);
    [JsonIgnore] public int Total => Feitas.Count;

    internal void Inspirar(int n) => Inspiracao=(int)Math.Min(int.MaxValue,(long)Inspiracao+n);

    // Partidas sem pesquisa conservam as melhorias e recebem parte das entregas já feitas.
    internal void Importar(int racoes,int brinquedos,bool rapida,bool motores)
    {
        Inspiracao=(int)Math.Min(TetoAntigo,(long)racoes*PorRacao+(long)brinquedos*PorBrinquedo);
        if (rapida) Feitas.Add(Descoberta.SaidaRapida);
        if (motores) Feitas.Add(Descoberta.Motores);
    }

    internal void Concluir(Descoberta d)
    {
        Inspiracao-=Projeto(d).Inspiracao;
        Feitas.Add(d);
        // As duas conversões começam ligadas para o efeito aparecer logo.
        if (d==Descoberta.PostoTroca) Trocar=true;
        if (d==Descoberta.BrinquedoMecanico) Mecanicos=true;
    }

    public void AlternarTroca() => Trocar=Tem(Descoberta.PostoTroca) && !Trocar;
    public void AlternarMecanicos() => Mecanicos=Tem(Descoberta.BrinquedoMecanico) && !Mecanicos;

    // Devolve verdadeiro quando o broto recebido completa um componente.
    internal bool ReceberBroto()
    {
        if (++Brotos<BrotosPorComponente) return false;
        Brotos=0;
        return true;
    }

    internal bool Valida(bool rapida,bool motores)
    {
        if (Feitas==null || Inspiracao<0 || Brotos is < 0 or >= BrotosPorComponente) return false;
        foreach (var d in Feitas)
            if (!Enum.IsDefined(d) || Requer(d) is {} antes && !Tem(antes)) return false;
        return Tem(Descoberta.SaidaRapida)==rapida && Tem(Descoberta.Motores)==motores &&
            (!Trocar || Tem(Descoberta.PostoTroca)) && (!Mecanicos || Tem(Descoberta.BrinquedoMecanico));
    }
}
