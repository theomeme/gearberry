using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Gearberry;

public enum Insumo { Madeira, Pedra, Tabua }
public readonly record struct Parcela(Insumo Tipo, int Quantidade);
public sealed record Receita(Parcela[] Entradas, Parcela[] Saidas);

public sealed class Inventario
{
    public const int Reposicao = 30;
    public static readonly Receita Bancada = new([new(Insumo.Madeira,4),new(Insumo.Pedra,2)], []);
    public static readonly Receita Serragem = new([new(Insumo.Madeira,2)], [new(Insumo.Tabua,2)]);
    public static readonly Receita Estufa = new([new(Insumo.Tabua,4),new(Insumo.Pedra,3)], []);

    [JsonInclude] public bool Construida { get; private set; }
    [JsonInclude] internal Dictionary<Insumo,int> Itens { get; private set; } = [];
    [JsonInclude] internal Dictionary<int,double> Retorno { get; private set; } = [];
    public int Quantidade(Insumo tipo) => Itens.GetValueOrDefault(tipo);
    public int Restante(int ponto,double tempo) => (int)Math.Ceiling(Math.Max(0,Retorno.GetValueOrDefault(ponto)-tempo));
    public static int Rendimento(Insumo tipo) => tipo == Insumo.Madeira ? 8 : 5;

    internal bool Valido(double tempo)
    {
        if (Itens == null || Retorno == null) return false;
        foreach (var (tipo,n) in Itens)
            if (!Enum.IsDefined(tipo) || n < 0) return false;
        foreach (var (ponto,t) in Retorno)
            if (ponto < 0 || !double.IsFinite(t) || t < 0 || t > tempo + Reposicao) return false;
        return true;
    }

    internal string? Coletar(int ponto, Insumo tipo, double tempo)
    {
        if (ponto < 0 || tipo is not (Insumo.Madeira or Insumo.Pedra)) return "Fonte inválida.";
        int espera = Restante(ponto,tempo);
        if (espera > 0) return $"Disponível em {espera} s.";
        int ganho = Rendimento(tipo);
        if (Quantidade(tipo) > int.MaxValue - ganho) return "Inventário cheio.";
        Itens[tipo] = Quantidade(tipo) + ganho;
        Retorno[ponto] = tempo + Reposicao;
        return null;
    }

    public int Lotes(Receita receita)
    {
        int limite = int.MaxValue;
        foreach (var item in receita.Entradas)
            limite = Math.Min(limite,Quantidade(item.Tipo)/item.Quantidade);
        foreach (var item in receita.Saidas)
            limite = Math.Min(limite,(int.MaxValue-Quantidade(item.Tipo))/item.Quantidade);
        return limite;
    }

    // Só altera o saldo depois de validar todas as entradas e saídas do lote.
    string? Aplicar(Receita receita,int lotes)
    {
        if (lotes <= 0 || lotes > Lotes(receita)) return "Materiais insuficientes. Abra o inventário com I.";
        foreach (var item in receita.Entradas)
            Itens[item.Tipo] -= lotes*item.Quantidade;
        foreach (var item in receita.Saidas)
            Itens[item.Tipo] = Quantidade(item.Tipo) + lotes*item.Quantidade;
        return null;
    }

    internal string? Construir()
    {
        if (Construida) return "A bancada já está pronta.";
        var erro = Aplicar(Bancada,1);
        if (erro == null) Construida = true;
        return erro;
    }

    internal string? Serrar(int lotes) => Construida ? Aplicar(Serragem,lotes) : "Construa a bancada primeiro.";
    internal string? GastarEstufas(int lotes) => Construida ? Aplicar(Estufa,lotes) : "Use H e E para construir a bancada.";
}
