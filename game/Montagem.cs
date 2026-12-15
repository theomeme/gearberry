using System;
using System.Collections.Generic;

// Cada ponto da grade representa um possível encaixe à altura do tubo.
public readonly record struct Encaixe(int X, int Z, int Nivel = 0)
{
    public const int NivelMaximo = 2;
    public bool MesmaColuna(Encaixe outro) => X == outro.X && Z == outro.Z;
    public bool Vizinho(Encaixe outro) => Math.Abs(X - outro.X) + Math.Abs(Z - outro.Z) == 1;
    public bool Disponivel => X is >= 0 and <= 4 && Z is >= -1 and <= 2 && !MesmaColuna(new(4, -1)) && Nivel is >= 0 and <= NivelMaximo;
}

// Na V5, a saída ocupa a casa ao lado do corpo do depósito.
// Uma casa atrás da tigela fica livre para o Pingo se aproximar.
public readonly record struct Instalacao(Encaixe Deposito, Encaixe Saida, Encaixe Tigela)
{
    public const int Esquerda = -2, Direita = 5, Fundo = -3, Frente = 3;
    public Encaixe Pet => new(Tigela.X, Tigela.Z - 1);
    public static bool Dentro(Encaixe p) => p.X is >= Esquerda and <= Direita &&
        p.Z is >= Fundo and <= Frente && p.Nivel is >= 0 and <= Encaixe.NivelMaximo;
    public static bool MotorValido(Encaixe corpo, Encaixe saida) => corpo.Nivel == 0 && saida.Nivel == 0 &&
        Dentro(corpo) && Dentro(saida) && corpo.Vizinho(saida);
    public bool Valida => MotorValido(Deposito, Saida) && Dentro(Tigela) && Tigela.Nivel == 0 &&
        !Tigela.MesmaColuna(Deposito) && !Tigela.Vizinho(Deposito) &&
        !Tigela.MesmaColuna(Saida) && !Tigela.Vizinho(Saida) &&
        !Pet.MesmaColuna(Deposito) && !Pet.Vizinho(Deposito) && !Pet.MesmaColuna(Saida);

    public bool Permite(Encaixe p) => Dentro(p) && !p.MesmaColuna(Deposito) && !p.MesmaColuna(Pet);
}

public sealed class Montagem
{
    public static readonly Encaixe Origem = new(0, 0);
    public static readonly Encaixe Destino = new(4, 0);
    public Instalacao? Maquinas { get; }
    public Encaixe Inicio => Maquinas?.Saida ?? Origem;
    public Encaixe Fim => Maquinas?.Tigela ?? Destino;
    private readonly List<Encaixe> _pontos = new();

    public Montagem(Instalacao? maquinas = null)
    {
        if (maquinas is { Valida: false }) throw new ArgumentException("Posição inválida das máquinas.");
        Maquinas = maquinas;
        _pontos.Add(Inicio);
    }
    public bool Permite(Encaixe p) => Maquinas?.Permite(p) ?? p.Disponivel;
    private readonly Stack<Encaixe> _removidos = new();
    public IReadOnlyList<Encaixe> Pontos => _pontos;
    public int Trechos => _pontos.Count - 1;
    public Encaixe Ponta => _pontos[^1];
    public bool Conectada => Ponta.MesmaColuna(Fim);
    public bool PodeRefazer => _removidos.Count > 0;

    public Montagem Copiar()
    {
        var copia = new Montagem(Maquinas);
        for (int i = 1; i < _pontos.Count; i++) copia.Adicionar(_pontos[i]);
        return copia;
    }

    public bool Aceita(Encaixe ponto) =>
        !Conectada && Permite(ponto) && Ponta.Vizinho(ponto) && !_pontos.Exists(p => p.MesmaColuna(ponto));

    public bool Adicionar(Encaixe ponto)
    {
        if (!Aceita(ponto)) return false;
        _pontos.Add(ponto);
        _removidos.Clear();
        return true;
    }

    public bool Desfazer()
    {
        if (Trechos == 0) return false;
        _removidos.Push(Ponta);
        _pontos.RemoveAt(Trechos);
        return true;
    }

    public bool Refazer()
    {
        if (!_removidos.TryPop(out var ponto)) return false;
        _pontos.Add(ponto);
        return true;
    }

    public void Limpar()
    {
        while (Desfazer()) { }
    }
}
