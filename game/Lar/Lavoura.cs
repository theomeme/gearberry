using System;
using System.Text.Json.Serialization;

namespace Gearberry;

// Trigo plantado em um retângulo. Um relógio só conta o crescimento e depois a passagem do pórtico.
public sealed record Lavoura
{
    public const int Maximo = 12, Menor = 5, MaiorLargura = 16, MaiorFundura = 12, MetrosPorGrao = 4, Cacamba = 12;
    public const double Crescer = 45;
    // Faixa em volta das plantas para os trilhos e a calha.
    public const float Borda = .7f;

    public int Id { get; init; }
    // Canto noroeste e tamanho, em metros inteiros.
    public int X { get; init; }
    public int Z { get; init; }
    public int Largura { get; init; }
    public int Fundura { get; init; }
    // Canto em que a caçamba entrega: 0 sudeste, 1 nordeste, 2 noroeste e 3 sudoeste.
    public int Canto { get; init; }
    [JsonInclude] public double Crescimento { get; private set; }
    // Metros já colhidos nesta passagem. A seguinte volta pelo outro lado.
    [JsonInclude] public double Colhido { get; private set; }
    [JsonInclude] public bool Volta { get; private set; }
    [JsonInclude] public int Saida { get; internal set; }

    [JsonIgnore] public int Graos => Largura*Fundura/MetrosPorGrao;
    [JsonIgnore] public Area Planta => new(X-Borda,Z-Borda,X+Largura+Borda,Z+Fundura+Borda);
    [JsonIgnore] public Junta Porta => new(Canto<2 ? X+Largura+1 : X-1,Canto is 0 or 3 ? Z+Fundura : Z);
    [JsonIgnore] public Obra Obra => new(Planta,[Porta],true);
    [JsonIgnore] public bool Maduro => Crescimento>=Crescer;
    [JsonIgnore] public bool Esperando => Maduro && Saida+Ganho(Colhido+.25)>Cacamba;
    // Posição do pórtico a partir do oeste.
    [JsonIgnore] public double Portico => Volta ? Largura-Colhido : Colhido;

    [JsonIgnore] public Receita Custo => new([new(Insumo.Tabua,(Largura*Fundura+7)/8),new(Insumo.Ferro,4)],[]);

    int Contados(double metros) => (int)(Graos*Math.Min(metros,Largura)/Largura+1e-9);
    int Ganho(double ate) => Contados(ate)-Contados(Colhido);

    internal bool Valida() => Id>=1 && Canto is >= 0 and < 4 && Largura is >= Menor and <= MaiorLargura && Fundura is >= Menor and <= MaiorFundura &&
        new Junta(X-1,Z).Valida() && new Junta(X+Largura+1,Z+Fundura).Valida() && Crescimento is >= 0 and <= Crescer &&
        Colhido>=0 && Colhido<Largura && (Colhido==0 || Maduro) && Saida is >= 0 and <= Cacamba;

    // A chuva dobra o crescimento. Com a caçamba cheia, o pórtico para e espera a esteira.
    internal void Avancar(double passo,bool chuva)
    {
        if (!Maduro) { Crescimento=Math.Min(Crescer,Crescimento+passo*(chuva ? 2 : 1)); return; }
        double ate=Colhido+passo;
        int ganho=Ganho(ate);
        if (Saida+ganho>Cacamba) return;
        Saida+=ganho;
        Colhido=ate;
        if (Colhido<Largura-1e-9) return;
        Colhido=Crescimento=0;
        Volta=!Volta;
    }
}
