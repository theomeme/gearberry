using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Gearberry;

public enum Insumo { Madeira, Pedra, Tabua, Minerio, Areia, Ferro, Vidro, Componente }
public readonly record struct Parcela(Insumo Tipo, int Quantidade);
public sealed record Receita(Parcela[] Entradas, Parcela[] Saidas);

public sealed record ProjetoExtrator(Receita Instalacao, Receita Lote);
public enum Extrator { Serraria, Pedreira, Perfuratriz, Draga, Forno, Montadora }

public sealed class Producao
{
    public const int Ciclo = 12;
    [JsonInclude] public bool Instalada { get; private set; }
    [JsonInclude] public bool Ligada { get; private set; }
    [JsonInclude] public double Progresso { get; private set; }

    internal bool Valida(bool bancada) => Instalada
        ? bancada && Progresso >= 0 && Progresso < Ciclo
        : !Ligada && Progresso == 0;

    internal void Alternar()
    {
        Instalada = true;
        Ligada = !Ligada;
    }

    internal bool ConcluirCiclo(double passo)
    {
        if (!Ligada) return false;
        Progresso += passo;
        if (Progresso < Ciclo) return false;
        Progresso -= Ciclo;
        return true;
    }
}

public sealed class Inventario
{
    [JsonInclude] public Producao Serraria { get; private set; } = new();
    [JsonInclude] public Producao Pedreira { get; private set; } = new();
    [JsonInclude] public Producao Perfuratriz { get; private set; } = new();
    [JsonInclude] public Producao Draga { get; private set; } = new();
    [JsonInclude] public Producao Forno { get; private set; } = new();
    [JsonInclude] public Producao Montadora { get; private set; } = new();
    // O único forno atende uma receita por vez. Essa é a escolha central da mina.
    [JsonInclude] public bool FundirVidro { get; private set; }
    [JsonInclude] public bool Motores { get; private set; }
    public int Ritmo => Motores ? 2 : 1;

    // Quem extrai vem antes de quem consome.
    public static readonly Extrator[] Maquinas = Enum.GetValues<Extrator>();
    public Producao Maquina(Extrator tipo) => tipo switch
    {
        Extrator.Serraria => Serraria,
        Extrator.Pedreira => Pedreira,
        Extrator.Perfuratriz => Perfuratriz,
        Extrator.Draga => Draga,
        Extrator.Forno => Forno,
        _ => Montadora
    };
    static readonly ProjetoExtrator Serra = new(new([new(Insumo.Tabua,2),new(Insumo.Pedra,1)], []), new([], [new(Insumo.Tabua,4)]));
    static readonly ProjetoExtrator Mina = new(new([new(Insumo.Tabua,2),new(Insumo.Pedra,2)], []), new([], [new(Insumo.Pedra,3)]));
    static readonly ProjetoExtrator Broca = new(new([new(Insumo.Tabua,4),new(Insumo.Pedra,4)], []), new([], [new(Insumo.Minerio,2)]));
    static readonly ProjetoExtrator Areal = new(new([new(Insumo.Tabua,4),new(Insumo.Pedra,2)], []), new([], [new(Insumo.Areia,2)]));
    static readonly ProjetoExtrator Fornalha = new(new([new(Insumo.Tabua,2),new(Insumo.Pedra,8)], []),
        new([new(Insumo.Minerio,2)], [new(Insumo.Ferro,2)]));
    static readonly ProjetoExtrator Bancadao = new(new([new(Insumo.Tabua,4),new(Insumo.Ferro,4)], []),
        new([new(Insumo.Ferro,2),new(Insumo.Vidro,1)], [new(Insumo.Componente,1)]));
    static readonly Receita Vidraria = new([new(Insumo.Areia,2)], [new(Insumo.Vidro,2)]);
    public static readonly Receita MelhoriaMotores = new([new(Insumo.Componente,3),new(Insumo.Vidro,4)], []);
    public static readonly Receita MelhoriaSaida = new([new(Insumo.Componente,3),new(Insumo.Ferro,4)], []);

    public static ProjetoExtrator Projeto(Extrator tipo) => tipo switch
    {
        Extrator.Serraria => Serra,
        Extrator.Pedreira => Mina,
        Extrator.Perfuratriz => Broca,
        Extrator.Draga => Areal,
        Extrator.Forno => Fornalha,
        _ => Bancadao
    };
    public Receita Lote(Extrator tipo) => tipo == Extrator.Forno && FundirVidro ? Vidraria : Projeto(tipo).Lote;

    public Insumo? Falta(Extrator tipo)
    {
        foreach (var item in Lote(tipo).Entradas)
            if (Quantidade(item.Tipo) < item.Quantidade) return item.Tipo;
        return null;
    }

    // Trocar a receita conserva o calor, ou seja, o progresso do ciclo.
    internal void AlternarForno() => FundirVidro = !FundirVidro;

    internal string? Motorizar()
    {
        if (Motores) return "Os motores já estão instalados.";
        var erro = Construida ? Aplicar(MelhoriaMotores,1) : "Construa a bancada primeiro.";
        if (erro == null) Motores = true;
        return erro;
    }

    internal string? PagarSaida() => Construida ? Aplicar(MelhoriaSaida,1) : "Construa a bancada primeiro.";

    public bool PodeInstalar(Extrator tipo) => Construida && !Maquina(tipo).Instalada && Lotes(Projeto(tipo).Instalacao)>0;

    internal string? Acionar(Extrator tipo)
    {
        if (!Construida) return "Construa a bancada com H e E primeiro.";
        var maquina = Maquina(tipo);
        if (!maquina.Instalada)
        {
            var custo = Projeto(tipo).Instalacao;
            if (Aplicar(custo,1) is {} erro) return erro;
        }
        maquina.Alternar();
        return null;
    }

    // Um passo fixo da fazenda. Falta de insumo ou reserva cheia conserva o progresso.
    // Os insumos só saem do saldo quando o lote termina, junto com a entrega.
    internal void Avancar(double passo)
    {
        foreach (var tipo in Maquinas)
        {
            var maquina = Maquina(tipo);
            var lote = Lote(tipo);
            if (maquina.Ligada && Lotes(lote) > 0 && maquina.ConcluirCiclo(passo*Ritmo)) Aplicar(lote,1);
        }
    }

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
        foreach (var tipo in Maquinas)
            if (Maquina(tipo)?.Valida(Construida) != true) return false;
        if (Motores && !Construida) return false;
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
