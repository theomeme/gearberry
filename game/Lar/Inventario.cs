using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Gearberry;

public enum Insumo { Madeira, Pedra, Tabua, Minerio, Areia, Ferro, Vidro, Componente, Morango, Trigo, Farinha, Pao, Torta }
public readonly record struct Parcela(Insumo Tipo, int Quantidade);
public sealed record Receita(Parcela[] Entradas, Parcela[] Saidas);

public sealed record ProjetoExtrator(Receita Instalacao, Receita Lote, Receita? Segunda = null, int Segundos = Producao.Ciclo);
// O número de cada tipo está nas partidas salvas. Tipos novos entram no fim.
public enum Extrator { Serraria, Pedreira, Perfuratriz, Draga, Forno, Montadora, Torre, Silo, Moinho, Padaria }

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
    // Só a V0.26 grava estes campos. Industria.Importar os converte em máquinas no terreno.
    [JsonInclude, JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] internal Producao? Perfuratriz { get; private set; }
    [JsonInclude, JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] internal Producao? Draga { get; private set; }
    [JsonInclude, JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] internal Producao? Forno { get; private set; }
    [JsonInclude, JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] internal Producao? Montadora { get; private set; }
    [JsonInclude, JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] internal bool FundirVidro { get; private set; }
    internal void EsquecerMina()
    {
        Perfuratriz=Draga=Forno=Montadora=null;
        FundirVidro=false;
    }

    [JsonInclude] public bool Motores { get; private set; }
    public int Ritmo => Motores ? 2 : 1;

    // Estas duas têm lugar fixo na clareira e entregam direto ao inventário.
    public static readonly Extrator[] Fixas = [Extrator.Serraria,Extrator.Pedreira];
    public Producao Maquina(Extrator tipo) => tipo switch
    {
        Extrator.Serraria => Serraria,
        Extrator.Pedreira => Pedreira,
        _ => throw new ArgumentOutOfRangeException(nameof(tipo))
    };
    static ProjetoExtrator Projetar(Parcela[] custo,Parcela[] entra,Parcela sai,Receita? segunda=null,int segundos=Producao.Ciclo) =>
        new(new(custo,[]),new(entra,[sai]),segunda,segundos);
    static readonly Dictionary<Extrator,ProjetoExtrator> projetos = new()
    {
        [Extrator.Serraria] = Projetar([new(Insumo.Tabua,2),new(Insumo.Pedra,1)],[],new(Insumo.Tabua,4)),
        [Extrator.Pedreira] = Projetar([new(Insumo.Tabua,2),new(Insumo.Pedra,2)],[],new(Insumo.Pedra,3)),
        [Extrator.Perfuratriz] = Projetar([new(Insumo.Tabua,4),new(Insumo.Pedra,4)],[],new(Insumo.Minerio,2)),
        [Extrator.Draga] = Projetar([new(Insumo.Tabua,4),new(Insumo.Pedra,2)],[],new(Insumo.Areia,2)),
        [Extrator.Forno] = Projetar([new(Insumo.Tabua,2),new(Insumo.Pedra,8)],[new(Insumo.Minerio,2)],new(Insumo.Ferro,2),
            new([new(Insumo.Areia,2)],[new(Insumo.Vidro,2)])),
        [Extrator.Montadora] = Projetar([new(Insumo.Tabua,4),new(Insumo.Ferro,4)],[new(Insumo.Ferro,2),new(Insumo.Vidro,1)],new(Insumo.Componente,1)),
        [Extrator.Torre] = Projetar([new(Insumo.Vidro,6),new(Insumo.Ferro,4),new(Insumo.Componente,4)],[],new(Insumo.Morango,4),segundos:24),
        [Extrator.Silo] = Projetar([new(Insumo.Tabua,6),new(Insumo.Ferro,4)],[new(Insumo.Trigo,1)],new(Insumo.Trigo,1)),
        [Extrator.Moinho] = Projetar([],[new(Insumo.Trigo,6)],new(Insumo.Farinha,3)),
        [Extrator.Padaria] = Projetar([new(Insumo.Pedra,8),new(Insumo.Ferro,2)],[new(Insumo.Farinha,2)],new(Insumo.Pao,2),
            new([new(Insumo.Farinha,2),new(Insumo.Morango,2)],[new(Insumo.Torta,2)]))
    };

    public static ProjetoExtrator Projeto(Extrator tipo) => projetos[tipo];
    public static Receita Lote(Extrator tipo,bool segunda=false) => segunda ? projetos[tipo].Segunda ?? projetos[tipo].Lote : projetos[tipo].Lote;

    internal bool Guardar(Insumo tipo,int n)
    {
        if (Quantidade(tipo) > int.MaxValue-n) return false;
        if (n==0) return true;
        Itens[tipo] = Quantidade(tipo)+n;
        return true;
    }
    internal void Retirar(Insumo tipo,int n) => Itens[tipo] = Quantidade(tipo)-n;
    internal string? Pagar(Receita custo) => Construida ? Aplicar(custo,1) : "Construa a bancada com H e E.";
    internal void Devolver(Receita custo) { foreach (var item in custo.Entradas) Guardar(item.Tipo,item.Quantidade); }

    internal void Motorizar() => Motores = true;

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

    // Um passo fixo da fazenda. Reserva cheia conserva o progresso.
    internal void Avancar(double passo)
    {
        foreach (var tipo in Fixas)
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
    public static readonly Receita Galpao = new([new(Insumo.Tabua,12),new(Insumo.Vidro,12),new(Insumo.Ferro,8)], []);

    [JsonInclude] public bool Construida { get; private set; }
    [JsonInclude] internal Dictionary<Insumo,int> Itens { get; private set; } = [];
    [JsonInclude] internal Dictionary<int,double> Retorno { get; private set; } = [];
    public int Quantidade(Insumo tipo) => Itens.GetValueOrDefault(tipo);
    public int Restante(int ponto,double tempo) => (int)Math.Ceiling(Math.Max(0,Retorno.GetValueOrDefault(ponto)-tempo));
    public static int Rendimento(Insumo tipo) => tipo == Insumo.Madeira ? 8 : 5;

    internal bool Valido(double tempo)
    {
        foreach (var tipo in Fixas)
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
