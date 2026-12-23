using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Gearberry;

// Coordenadas no terreno, em metros. Giro conta quartos de volta em torno de Y.
public readonly record struct Terreno(float X, float Z, int Giro)
{
    public const float LimiteOeste = -164;
    public bool Valido() => X is >= LimiteOeste+3 and <= 19 && Z is >= -26 and <= 15 && Giro is >= 0 and < 4;
    public bool Conflito(Terreno outro) =>
        System.Math.Abs(X-outro.X)<5.5f && System.Math.Abs(Z-outro.Z)<5.5f;

    // A V0.21 só gravava a ordem. O novo espaçamento deixa uma passagem entre fachadas.
    public static Terreno Legado(int i) => new(-24-(i/8)*5.6f,14-(i%8)*5.6f,0);
}

public sealed record Carga(int Origem, double Inicio)
{
    [JsonInclude] public double Espera { get; internal set; }
    [JsonInclude] public Junta? Posicao { get; internal set; }
    [JsonIgnore] public Junta? Anterior { get; internal set; }
    [JsonInclude] public bool Parada { get; internal set; }
}

// A busca parte da doca. Cada distribuidor encaminha a caixa para uma saída mais próxima.
public sealed class RedeEsteiras : RedeCampo
{
    internal override Junta Raiz=>new(15,-1);
    internal override Junta Porta(Logistica linha,int indice)
    {
        if(indice==0) return new(-15,5);
        var p=linha.Local(indice-1);
        int x=p.Giro is 0 or 1 ? 1 : -1;
        int z=p.Giro is 0 or 3 ? 1 : -1;
        float lateral=p.Giro%2==0 ? 1 : 2.2f;
        float frente=p.Giro%2==0 ? 2.2f : 1;
        return new((int)System.MathF.Round(p.X+x*lateral),(int)System.MathF.Round(p.Z+z*frente));
    }

    internal void Importar(Logistica linha)
    {
        var curva=new Junta(Raiz.X,5);
        Editar(Tracar(Raiz,curva,false));
        for(int i=0;i<linha.Total;i++) Editar(Tracar(curva,Porta(linha,i),false));
    }
}

public enum Divisao { Preferencia, Proporcional, Exclusiva, Inteligente }

// Cada módulo tem sua própria água e ciclo. A estufa original controla a linha inteira.
public sealed class Logistica
{
    public const int Maximo = 200;
    public const int LimiteCargas=64;
    public const int MetrosPorSegundo=4;
    readonly HashSet<Junta> ocupadas=new();
    readonly List<(int distancia,Carga caixa)> ordem=new();
    [JsonIgnore] public int NaFila => EmTransito.FindAll(static c=>c.Parada).Count;
    public List<Irrigacao> Modulos { get; init; } = [];
    public List<Carga> EmTransito { get; init; } = [];
    [JsonInclude] public int Proximo { get; private set; }
    [JsonInclude] public Divisao Modo { get; private set; }
    [JsonIgnore] public int Total => 1 + Modulos.Count;
    [JsonIgnore] public int Pendentes
    {
        get
        {
            int total = 0;
            foreach (var modulo in Modulos) if (modulo.Cultivo == Irrigacao.Ciclo) total++;
            return total;
        }
    }

    public Terreno Local(int i) => Modulos[i].Local ?? Terreno.Legado(i);
    public bool Cabe(Terreno local)
    {
        if (!local.Valido()) return false;
        for (int i=0;i<Modulos.Count;i++)
            if (local.Conflito(Local(i))) return false;
        return true;
    }

    public void Trocar() => Modo = (Divisao)(((int)Modo + 1) % 4);

    internal bool Valida(Fazenda f)
    {
        if (f.Horta.PausaLocal || Modulos == null || Modulos.Count >= Maximo || !System.Enum.IsDefined(Modo) ||
            Proximo < 0 || Proximo >= Total || EmTransito == null ||
            EmTransito.Count > LimiteCargas ||
            ((Modulos.Count > 0 || EmTransito.Count > 0) && f.Horta.Etapa != MontagemRural.Completa)) return false;
        if (!Modulos.TrueForAll(m => m is { Valida: true, Etapa: MontagemRural.Completa, Colheitas: 0, Enviados: 0 })) return false;
        if (f.Horta.Local != null) return false;
        for (int i=0;i<Modulos.Count;i++)
        {
            var p=Local(i);
            if (!p.Valido()) return false;
            for(int j=0;j<i;j++)
                if (p.Conflito(Local(j))) return false;
        }
        double anterior = -1;
        HashSet<Junta> vistas=[];
        foreach (var carga in EmTransito)
        {
            if (carga == null || carga.Origem < 0 || carga.Origem >= Total ||
                !(carga.Inicio >= 0 && carga.Inicio > anterior && carga.Inicio <= f.Tempo) ||
                !(carga.Espera >= 0 && carga.Espera<=f.Tempo-carga.Inicio) ||
                carga.Posicao is {} p && (!p.Valida() || !vistas.Add(p))) return false;
            anterior = carga.Inicio;
        }
        return f.Celeiro.Valido(f.Horta.Enviados - EmTransito.Count);
    }

    // A V0.24 registrava seis segundos de viagem, sem coordenada. Preservar a fração
    // percorrida e recuar até uma posição livre quando dois ramais convergirem.
    internal void Migrar(Fazenda f)
    {
        if(EmTransito is not { Count: >0 and <=LimiteCargas } || !f.Esteiras.Valida()) return;
        ocupadas.Clear();
        foreach(var c in EmTransito)
            if(c?.Posicao is {} pos) ocupadas.Add(pos);
        foreach(var c in EmTransito)
        {
            if(c==null || c.Posicao!=null || c.Origem<0 || c.Origem>=Total) continue;
            var ponto=f.Esteiras.Porta(this,c.Origem);
            int metros=f.Esteiras.Distancia(ponto);
            double t=System.Math.Clamp((f.Tempo-c.Inicio-c.Espera)/6,0,1);
            for(int i=0;i<=metros*t && i<metros;i++)
            {
                if(!ocupadas.Contains(ponto)) c.Posicao=ponto;
                ponto=f.Esteiras.Proxima(ponto);
            }
            if(c.Posicao is {} atual) ocupadas.Add(atual);
        }
    }

    // Uma célula por passo de 0,25 s. Processar a frente da fila primeiro
    // libera espaço para a caixa seguinte sem permitir duas na mesma junção.
    void Transportar(Fazenda f,double passo)
    {
        var rede=f.Esteiras;
        ocupadas.Clear();
        ordem.Clear();
        foreach(var c in EmTransito)
        {
            c.Anterior=c.Posicao;
            c.Parada=false;
            if(c.Posicao is {} p) ocupadas.Add(p);
        }
        foreach(var c in EmTransito)
        {
            var origem=rede.Porta(this,c.Origem);
            if(c.Posicao is not {} atual || rede.Distancia(atual)<0)
            {
                // Se o jogador removeu o trecho sob a caixa, só a recolocar em
                // uma saída desocupada ao restabelecer o caminho da estufa.
                if(rede.Distancia(origem)>=0 && ocupadas.Add(origem))
                {
                    if(c.Posicao is {} antiga) ocupadas.Remove(antiga);
                    c.Anterior=c.Posicao=origem;
                }
                c.Espera+=passo;
                continue;
            }
            ordem.Add((rede.Distancia(atual),c));
        }
        ordem.Sort(static (a,b)=>a.distancia!=b.distancia ? a.distancia.CompareTo(b.distancia) :
            a.caixa.Inicio.CompareTo(b.caixa.Inicio));
        foreach(var (distancia,c) in ordem)
        {
            var p=c.Posicao!.Value;
            var destino=rede.Proxima(p);
            if(distancia==0 && f.Celeiro.Depositar())
            {
                ocupadas.Remove(p);
                EmTransito.Remove(c);
            }
            else if(distancia>0 && ocupadas.Add(destino))
            {
                ocupadas.Remove(p);
                c.Posicao=destino;
            }
            else
            {
                c.Parada=true;
                c.Espera+=passo;
            }
        }
    }

    internal void Avancar(Fazenda f, double passo, bool chuva)
    {
        Transportar(f,passo);
        // A primeira vaga da esteira roda entre os coletores, inclusive o original.
        int inicio = Proximo;
        for (int i = 0; i < Total; i++)
        {
            int indice = (inicio + i) % Total;
            var modulo = indice == 0 ? f.Horta : Modulos[indice - 1];
            int antes = EmTransito.Count;
            modulo.Avancar(passo, chuva, f, indice);
            if (EmTransito.Count != antes) Proximo = (indice + 1) % Total;
        }
    }

    internal bool Embarcar(Fazenda f, int origem)
    {
        if (EmTransito.Count>=LimiteCargas || EmTransito.Count>0 && f.Tempo-EmTransito[^1].Inicio<.5) return false;
        var ponto=f.Esteiras.Porta(this,origem);
        if(!ocupadas.Add(ponto)) return false;
        EmTransito.Add(new(origem,f.Tempo) { Posicao=ponto });
        return true;
    }
}
