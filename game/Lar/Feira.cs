using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace Gearberry;

// Uma linha do pedido.
public sealed class Encomenda
{
    public Insumo Tipo { get; init; }
    public int Pede { get; init; }
    [JsonInclude] public int Tem { get; internal set; }
    [JsonIgnore] public int Falta => Pede-Tem;
}

// Um Mochi que vem da vila com uma cesta. O relógio dele começa quando sai de casa.
public sealed class Fregues
{
    public int Numero { get; init; }
    // Lugar no balcão, a partir do mais perto da porteira.
    public int Lugar { get; init; }
    public List<Encomenda> Itens { get; init; } = [];
    [JsonInclude] public double Relogio { get; internal set; }
    // Instante em que deixou o balcão. Nulo enquanto espera.
    [JsonInclude] public double? Saida { get; internal set; }
    // Créditos deixados no balcão. Quem foi dispensado sai sem pagar.
    [JsonInclude] public int Pago { get; internal set; }

    [JsonIgnore] public bool NoBalcao => Relogio>=Feira.Caminho && Saida==null;
    [JsonIgnore] public int Falta => Itens.Sum(static i=>i.Falta);
    [JsonIgnore] public int Valor => Itens.Sum(static i=>i.Pede*Feira.Preco(i.Tipo));
    [JsonIgnore] public int Gorjeta => (Valor+1)/2;
    // Segundos de balcão em que a gorjeta ainda vale.
    [JsonIgnore] public double Prazo => 45+Itens.Sum(static i=>i.Pede*Feira.Preparo(i.Tipo));
    double Esperou => Math.Max(0,(Saida ?? Relogio)-Feira.Caminho);
    [JsonIgnore] public double Resta => Math.Max(0,Prazo-Esperou);
    // Segundos até desistir. Depois do prazo ainda paga o valor do pedido.
    [JsonIgnore] public double Paciencia => Math.Max(0,Prazo+Feira.Paciencia-Esperou);

    [JsonIgnore] internal bool Valido => Numero>=1 && Lugar is >= 0 and < Feira.Balcao && double.IsFinite(Relogio) && Relogio>=0 && Pago>=0 &&
        (Saida is not {} s ? Pago==0 : s>=Feira.Caminho && s<=Relogio) &&
        Itens is { Count: >=1 } && Itens.TrueForAll(static i=>i!=null && Feira.Vende(i.Tipo) && i.Pede is >= 1 and <= Feira.Maior && i.Tem>=0 && i.Tem<=i.Pede) &&
        Itens.DistinctBy(static i=>i.Tipo).Count()==Itens.Count;
}

// A feira da porteira. Os fregueses pedem só o que a fazenda já produz e pagam em créditos.
public sealed class Feira
{
    public const int Limite=12, Balcao=3, Maior=24;
    // Segundos da vila até o balcão, entre um freguês e outro, e de cada item da banca para a cesta.
    public const double Caminho=12, Folga=20, Passagem=.5;
    // Quanto um freguês ainda espera depois de perder a gorjeta. Sem isso, um pedido difícil fecharia o balcão.
    public const double Paciencia=120;
    // Entregas que abrem o segundo e o terceiro lugar no balcão.
    static readonly int[] degraus=[3,8];
    public static readonly Insumo[] Bens=[Insumo.Farinha,Insumo.Morango,Insumo.Pao,Insumo.Torta];
    public static readonly Junta Porta=new(-1,17);
    public static bool Vende(Insumo tipo) => tipo is Insumo.Farinha or Insumo.Morango or Insumo.Pao or Insumo.Torta;
    // Cada comida vale em créditos o dobro da inspiração que daria na mesa dos Mochis.
    public static int Preco(Insumo tipo) => tipo==Insumo.Farinha ? 1 : 2*Mesa.Valor(tipo);
    internal static int Preparo(Insumo tipo) => tipo switch { Insumo.Farinha=>4, Insumo.Torta=>10, _=>8 };
    // Quanto se pede de cada bem quando o balcão tem um, dois ou três lugares.
    static int Porte(Insumo tipo,int lugares) => (tipo switch
    {
        Insumo.Farinha => (int[])[9,12,15],
        Insumo.Torta => [4,6,10],
        _ => [6,8,12]
    })[lugares-1];

    [JsonInclude] internal Dictionary<Insumo,int> Banca { get; private set; } = [];
    [JsonInclude] public List<Fregues> Fregueses { get; private set; } = [];
    [JsonInclude] public bool Aberta { get; private set; }
    // Segundos até o próximo freguês sair da vila e até o próximo item passar do balcão para uma cesta.
    [JsonInclude] public double Espera { get; private set; }
    [JsonInclude] internal double Vez { get; private set; }
    [JsonInclude] public int Pedidos { get; private set; }
    [JsonInclude] public int Entregas { get; private set; }
    [JsonInclude] public int NoPrazo { get; private set; }
    [JsonInclude] public int Ganho { get; private set; }

    public int Quantidade(Insumo tipo) => Banca.GetValueOrDefault(tipo);
    // Itens que entraram pela esteira desde que a partida foi aberta. Só a cena usa, para mostrar cada um.
    readonly Dictionary<Insumo,int> chegadas=[];
    public int Chegadas(Insumo tipo) => chegadas.GetValueOrDefault(tipo);
    [JsonIgnore] public int Lugares => 1+degraus.Count(d=>Entregas>=d);
    // Entregas que faltam para o próximo lugar. Zero com o balcão completo.
    [JsonIgnore] public int ParaOutroLugar => Lugares<=degraus.Length ? degraus[Lugares-1]-Entregas : 0;
    [JsonIgnore] public IEnumerable<Fregues> Esperando => Fregueses.Where(static c=>c.NoBalcao).OrderBy(static c=>c.Numero);

    [JsonIgnore] public string Dica => !Aberta ? "A feira da porteira abre com a primeira farinha, morango, pão ou torta." :
        ParaOutroLugar is > 0 and var n ? $"Atenda mais {n} {(n==1 ? "pedido" : "pedidos")} da feira para abrir outro lugar no balcão." :
        "Atenda os pedidos da feira no prazo. A gorjeta é metade do valor.";

    [JsonIgnore] internal bool Valida => Banca!=null && Banca.All(b=>Vende(b.Key) && b.Value is >= 0 and <= Limite) &&
        Espera is >= 0 and <= Folga && Vez is >= 0 and <= Passagem && NoPrazo>=0 && NoPrazo<=Entregas && Entregas<=Pedidos && Ganho>=0 &&
        (Aberta || Pedidos==0 && Banca.Count==0) && Fregueses is { Count: <= Balcao } && Fregueses.TrueForAll(c=>c is { Valido: true } && c.Numero<=Pedidos) &&
        Fregueses.DistinctBy(static c=>c.Numero).Count()==Fregueses.Count && Fregueses.DistinctBy(static c=>c.Lugar).Count()==Fregueses.Count;

    // O que esta fazenda sabe fazer, do mais simples ao mais trabalhoso. Com uma padaria, ninguém mais
    // pede farinha: o moinho é um só, e a encomenda disputaria com o pão.
    static List<Insumo> Producao(Fazenda f)
    {
        var fazendo=f.Industria.Circulam();
        bool padaria=fazendo.Contains(Insumo.Pao) || fazendo.Contains(Insumo.Torta);
        return [..Bens.Where(b=>fazendo.Contains(b) && !(padaria && b==Insumo.Farinha))];
    }

    // A mesma fazenda recebe os mesmos pedidos, em qualquer ritmo e depois de reabrir a partida.
    static int Sorte(int numero,int sal,int n)
    {
        unchecked
        {
            uint h=(uint)numero*374761393u+(uint)sal*668265263u;
            h=(h^(h>>13))*1274126177u;
            return (int)((h^(h>>16))%(uint)n);
        }
    }

    internal static List<Encomenda> Montar(int numero,int lugares,List<Insumo> bens)
    {
        // Pelo menos metade dos pedidos quer o que dá mais trabalho.
        var principal=Sorte(numero,1,2)==0 ? bens[^1] : bens[Sorte(numero,2,bens.Count)];
        List<Encomenda> itens=[new() { Tipo=principal,Pede=Porte(principal,lugares) }];
        if (lugares==1 || bens.Count==1 || Sorte(numero,3,2)==0) return itens;
        bens=[..bens.Where(b=>b!=principal)];
        var outro=bens[Sorte(numero,4,bens.Count)];
        itens.Add(new() { Tipo=outro,Pede=Porte(outro,lugares-1) });
        return itens;
    }

    internal bool Receber(Insumo tipo)
    {
        if (!Aberta || !Vende(tipo) || Quantidade(tipo)>=Limite) return false;
        Banca[tipo]=Quantidade(tipo)+1;
        chegadas[tipo]=Chegadas(tipo)+1;
        return true;
    }

    // Uma cesta completa é paga na hora. O atraso custa só a gorjeta.
    void Servir(Fregues quem,Encomenda item,Fazenda f)
    {
        item.Tem++;
        if (quem.Falta>0) return;
        bool noPrazo=quem.Resta>0;
        quem.Pago=quem.Valor+(noPrazo ? quem.Gorjeta : 0);
        quem.Saida=quem.Relogio;
        Entregas++;
        if (noPrazo) NoPrazo++;
        Ganho+=quem.Pago;
        f.Premiar(quem.Pago);
    }

    (Fregues,Encomenda)? Proxima(Func<Insumo,bool> tem)
    {
        foreach (var quem in Esperando)
            foreach (var item in quem.Itens)
                if (item.Falta>0 && tem(item.Tipo)) return (quem,item);
        return null;
    }

    internal void Avancar(double passo,Fazenda f)
    {
        if (!Aberta)
        {
            if (Producao(f).Count==0) return;
            Aberta=true;
        }
        foreach (var c in Fregueses)
        {
            c.Relogio+=passo;
            if (c.NoBalcao && c.Paciencia==0) Despedir(c,f.Bolsa);
        }
        Fregueses.RemoveAll(static c=>c.Relogio-c.Saida>=Caminho);
        Vez=Math.Max(0,Vez-passo);
        if (Vez==0 && Proxima(t=>Quantidade(t)>0) is var (quem,item))
        {
            Banca[item.Tipo]--;
            Vez=Passagem;
            Servir(quem,item,f);
        }
        if (Fregueses.Count>=Lugares) return;
        Espera=Math.Max(0,Espera-passo);
        if (Espera>0 || Producao(f) is not { Count: >0 } bens) return;
        Espera=Folga;
        Pedidos++;
        Fregueses.Add(new() { Numero=Pedidos,Lugar=Enumerable.Range(0,Balcao).First(l=>!Fregueses.Exists(c=>c.Lugar==l)),Itens=Montar(Pedidos,Lugares,bens) });
    }

    // Quanto do inventário serve a quem já está no balcão, descontado o que a banca ainda vai passar.
    internal int Falta(Insumo tipo) => Math.Max(0,Fregueses.Where(static c=>c.NoBalcao).SelectMany(static c=>c.Itens).Where(i=>i.Tipo==tipo).Sum(static i=>i.Falta)-Quantidade(tipo));

    // Das mãos do jogador, os itens vão direto para as cestas, na ordem de chegada.
    internal int Entregar(Fazenda f)
    {
        int n=0;
        foreach (var tipo in Bens)
            for (int i=Math.Min(Falta(tipo),f.Bolsa.Quantidade(tipo));i>0 && Proxima(t=>t==tipo) is var (quem,item);i--)
            {
                f.Bolsa.Retirar(tipo,1);
                Servir(quem,item,f);
                n++;
            }
        return n;
    }

    internal string? Dispensar(int numero,Inventario bolsa)
    {
        if (Fregueses.Find(c=>c.Numero==numero) is not { NoBalcao: true } quem) return "Este freguês não está no balcão.";
        Despedir(quem,bolsa);
        return null;
    }

    // Vai embora sem pagar. O que já estava na cesta volta para o inventário.
    static void Despedir(Fregues quem,Inventario bolsa)
    {
        foreach (var item in quem.Itens)
        {
            bolsa.Guardar(item.Tipo,item.Tem);
            item.Tem=0;
        }
        quem.Saida=quem.Relogio;
    }
}
