using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace Gearberry;

// Uma viagem do gancho. O item sai da origem quando ele sobe e chega ao destino quando ele desce.
public sealed record Viagem(int Inicio,int De,int Para,Insumo Tipo)
{
    public const double Gancho = .4;
    [JsonInclude] public int Carga { get; internal set; }
    [JsonInclude] public double Tempo { get; internal set; }
    [JsonIgnore] public double Busca => Galpao.Percurso(Inicio,De)+Gancho;
    [JsonIgnore] public double Fim => Busca+Galpao.Percurso(De,Para)+Gancho;
}

// Prédio de vidro com seis vagas. As esteiras chegam às portas e a ponte rolante leva os itens lá dentro.
public sealed class Galpao
{
    public const int Maximo = 6, Vagas = 6, Limite = 16, Carga = 8, Guarda = 8;
    // Paradas da ponte depois das vagas: o balcão de chegada e o de saída.
    public const int Chegada = 6, Pronto = 7;
    public const float MeiaLargura = 9, MeiaFundura = 5;
    internal const float Trilho = 7, Carrinho = 5; // metros por segundo em cada eixo

    // Quatro vagas no fundo e duas ao lado da porta, todas viradas para o corredor.
    static readonly (int X,int Z,int Giro)[] lugares = [(-6,3,0),(-2,3,0),(2,3,0),(6,3,0),(-4,-3,2),(4,-3,2)];

    public int Id { get; init; }
    public Terreno Local { get; init; }
    [JsonInclude] internal Dictionary<Insumo,int> Estoque { get; private set; } = [];
    [JsonInclude] public Viagem? Ponte { get; internal set; }
    [JsonInclude] public int Parada { get; private set; }
    // Média do tempo em que a ponte trabalha. Perto de 1, ela é o limite do galpão.
    [JsonInclude] public double Uso { get; private set; }
    [JsonInclude] internal int UltimaVaga { get; private set; }
    [JsonInclude] internal Insumo UltimaSaida { get; private set; }

    public int Quantidade(Insumo tipo) => Estoque.GetValueOrDefault(tipo);
    [JsonIgnore] public int Total => Estoque.Values.Sum();

    Junta Ponto(int x,int z) => new Junta((int)Local.X,(int)Local.Z)+Area.Girar(x,z,Local.Giro);
    // Como nas máquinas, de frente para o prédio a entrada fica à esquerda e a saída à direita.
    [JsonIgnore] public Junta Entrada => Ponto(7,-6);
    [JsonIgnore] public Junta Saida => Ponto(-7,-6);
    [JsonIgnore] public Area Planta => Local.Giro%2==0 ? Area.Em(Local.X,Local.Z,MeiaLargura,MeiaFundura) : Area.Em(Local.X,Local.Z,MeiaFundura,MeiaLargura);
    // Nada fecha a porta por onde se entra a pé.
    [JsonIgnore] public Obra Obra => new(Planta,[Entrada,Saida,Ponto(0,-6)],true);

    public Terreno Vaga(int i)
    {
        var (x,z,giro)=lugares[i];
        var p=Ponto(x,z);
        return new(p.X,p.Z,(giro+Local.Giro)%4);
    }

    // Onde o gancho para, no referencial do prédio.
    public static (float X,float Z) Lugar(int parada) => parada switch
    {
        Chegada => (7,-3.3f),
        Pronto => (-7,-3.3f),
        _ => (lugares[parada].X,lugares[parada].Z)
    };

    internal static double Percurso(int de,int para)
    {
        var (x0,z0)=Lugar(de);
        var (x1,z1)=Lugar(para);
        return Math.Max(Math.Abs(x1-x0)/Trilho,Math.Abs(z1-z0)/Carrinho);
    }

    internal bool Valida()
    {
        if (Id<1 || Estoque==null || Local.Giro is < 0 or > 3 || Local.X!=MathF.Round(Local.X) || Local.Z!=MathF.Round(Local.Z)) return false;
        if (!Entrada.Valida() || !Saida.Valida() || Parada is < 0 or > Pronto || UltimaVaga is < 0 or >= Vagas || Uso is not (>= 0 and <= 1)) return false;
        if (Estoque.Any(e=>e.Key<Insumo.Minerio || !Enum.IsDefined(e.Key) || e.Value<0 || e.Value>Limite+Carga)) return false;
        return Ponte is not {} v || v.Inicio is >= 0 and <= Pronto && v.De is >= 0 and <= Pronto && v.Para is >= 0 and <= Pronto && v.De!=v.Para &&
            Enum.IsDefined(v.Tipo) && v.Carga is >= 0 and <= Carga && v.Tempo>=0 && v.Tempo<v.Fim;
    }

    // --- O que entra e o que sai ---

    static bool Usa(MaquinaMina?[] dentro,Insumo tipo) => Array.Exists(dentro,m=>m?.Limite(tipo)>0);
    static bool Produz(MaquinaMina?[] dentro,Insumo tipo) => Array.Exists(dentro,m=>m!=null && m.Produto.Tipo==tipo);

    internal bool Aceita(MaquinaMina?[] dentro,Insumo tipo) => Usa(dentro,tipo);
    internal bool Receber(MaquinaMina?[] dentro,Insumo tipo)
    {
        if (!Usa(dentro,tipo) || Quantidade(tipo)>=Limite) return false;
        Estoque[tipo]=Quantidade(tipo)+1;
        return true;
    }

    // Produtos seguem para fora. Do que outra máquina daqui usa, o balcão guarda uma carga e solta a sobra.
    internal int Sobra(MaquinaMina?[] dentro,Insumo tipo) => !Usa(dentro,tipo) ? Quantidade(tipo) :
        Produz(dentro,tipo) ? Math.Max(0,Quantidade(tipo)-Guarda) : 0;
    // Matéria-prima que ainda cabe no balcão. O que se faz aqui dentro não precisa vir de fora.
    internal int Cabe(MaquinaMina?[] dentro,Insumo tipo) => Usa(dentro,tipo) && !Produz(dentro,tipo) ? Math.Max(0,Limite-Quantidade(tipo)) : 0;

    internal Insumo? ProximaSaida(MaquinaMina?[] dentro,Func<Insumo,bool> temRota)
    {
        int n=Enum.GetValues<Insumo>().Length;
        for (int i=1;i<=n;i++)
        {
            var tipo=(Insumo)(((int)UltimaSaida+i)%n);
            if (Sobra(dentro,tipo)>0 && temRota(tipo)) return tipo;
        }
        return null;
    }

    internal void Embarcar(Insumo tipo)
    {
        Tirar(tipo,1);
        UltimaSaida=tipo;
    }

    internal void Tirar(Insumo tipo,int n)
    {
        int resta=Quantidade(tipo)-n;
        if (resta>0) Estoque[tipo]=resta; else Estoque.Remove(tipo);
    }

    internal void Guardar(Insumo tipo,int n) { if (n>0) Estoque[tipo]=Quantidade(tipo)+n; }

    // Balcão em que cada tipo fica: matéria-prima perto da entrada, produto perto da saída.
    public static int Balcao(MaquinaMina?[] dentro,Insumo tipo) => Usa(dentro,tipo) && !Produz(dentro,tipo) ? Chegada : Pronto;

    // --- Ponte rolante ---

    internal void Avancar(MaquinaMina?[] dentro,double passo)
    {
        Ponte??=Escolher(dentro);
        Uso+=((Ponte==null ? 0 : 1)-Uso)*Math.Min(1,passo/20);
        if (Ponte is not {} v) return;
        v.Tempo+=passo;
        if (v.Carga==0 && v.Tempo>=v.Busca)
        {
            v.Carga=Math.Min(Carga,Math.Min(Disponivel(dentro,v.De,v.Tipo),Falta(dentro,v.Para,v.Tipo)));
            if (v.Carga<=0) { v.Carga=0; Terminar(v.De); return; }
            if (v.De>=Vagas) Tirar(v.Tipo,v.Carga); else dentro[v.De]!.Saida-=v.Carga;
        }
        if (v.Tempo<v.Fim) return;
        // Se a máquina mudou de receita ou saiu do lugar, a carga fica no balcão.
        int resta=v.Carga;
        if (v.Para<Vagas) while (resta>0 && dentro[v.Para]?.Receber(v.Tipo)==true) resta--;
        Guardar(v.Tipo,resta);
        Terminar(v.Para);
    }

    void Terminar(int onde)
    {
        Parada=onde;
        Ponte=null;
    }

    int Disponivel(MaquinaMina?[] dentro,int de,Insumo tipo) =>
        de>=Vagas ? Quantidade(tipo) : dentro[de] is {} m && m.Produto.Tipo==tipo ? m.Saida : 0;
    int Falta(MaquinaMina?[] dentro,int para,Insumo tipo) =>
        para>=Vagas ? Limite-Quantidade(tipo) : dentro[para] is {} m ? m.Limite(tipo)-m.Guardado(tipo) : 0;

    // De uma máquina direto para outra sempre que houver o bastante. Depois, do balcão.
    int Origem(MaquinaMina?[] dentro,Insumo tipo,int minimo)
    {
        int melhor=-1;
        for (int i=0;i<Vagas;i++)
            if (dentro[i] is {} m && m.Produto.Tipo==tipo && m.Saida>=minimo && (melhor<0 || m.Saida>dentro[melhor]!.Saida)) melhor=i;
        return melhor>=0 ? melhor : Quantidade(tipo)>=minimo ? Balcao(dentro,tipo) : -1;
    }

    // Só vale buscar meia reserva pronta, e com lugar para ela no balcão.
    bool Recolhe(MaquinaMina m) => 2*m.Saida>=m.LimiteSaida && 2*(Limite-Quantidade(m.Produto.Tipo))>=m.LimiteSaida;

    // Leva e traz: quem acabou de receber material entrega o que já tem pronto.
    // Depois vêm quem parou sem material, quem parou com a saída cheia, as entradas e os lotes prontos.
    Viagem? Escolher(MaquinaMina?[] dentro)
    {
        if (Parada<Vagas && dentro[Parada] is {} aqui && Recolhe(aqui)) return new(Parada,Parada,Balcao(dentro,aqui.Produto.Tipo),aqui.Produto.Tipo);
        for (int etapa=0;etapa<4;etapa++)
            for (int k=1;k<=Vagas;k++)
            {
                int i=(UltimaVaga+k)%Vagas;
                if (dentro[i] is not {} m) continue;
                if (etapa%2==0)
                    foreach (var item in m.Lote.Entradas)
                    {
                        // Quem parou recebe um lote. Os outros esperam a ponte juntar meia reserva.
                        int tem=m.Guardado(item.Tipo), meia=m.Limite(item.Tipo)/2;
                        if (etapa==0 ? tem>=item.Quantidade : tem>meia) continue;
                        int de=Origem(dentro,item.Tipo,etapa==0 ? item.Quantidade-tem : meia);
                        if (de<0) continue;
                        UltimaVaga=i;
                        return new(Parada,de,i,item.Tipo);
                    }
                else if ((etapa==3 || m.Cheia) && Recolhe(m))
                {
                    UltimaVaga=i;
                    return new(Parada,i,Balcao(dentro,m.Produto.Tipo),m.Produto.Tipo);
                }
            }
        return null;
    }
}
