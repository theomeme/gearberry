using System.Linq;
using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Gearberry;

public readonly record struct Junta(int X,int Z)
{
    internal bool Valida() => X is >= -164 and <= 22 && Z is >= -29 and <= 18;
    public static Junta operator +(Junta a,Junta b) => new(a.X+b.X,a.Z+b.Z);
    public static Junta operator -(Junta a,Junta b) => new(a.X-b.X,a.Z-b.Z);
}

// Um segmento sempre ocupa um metro e é gravado com a extremidade menor primeiro.
public readonly record struct Cano(Junta A,Junta B)
{
    public static Cano Entre(Junta a,Junta b) => a.X>b.X || a.Z>b.Z ? new(b,a) : new(a,b);
    internal bool Valido() => A.Valida() && B.Valida() && (B-A is (1,0) or (0,1));
}

public abstract class RedeCampo
{
    internal abstract Junta Raiz { get; }
    internal abstract Junta Porta(Logistica linha,int indice);
    readonly Dictionary<Junta,Junta> seguinte=new();
    protected static readonly Junta[] passos=[new(1,0),new(0,1),new(-1,0),new(0,-1)];
    [JsonInclude] internal HashSet<Cano> Canos { get; private set; }=[];
    readonly Dictionary<Junta,int> distancia=new();
    int calculada=-1;
    [JsonIgnore] public int Revisao { get; protected set; }

    internal bool Valida() => Canos!=null && !Canos.Any(c=>!c.Valido());

    public static List<Cano> Tracar(Junta a,Junta b,bool vertical)
    {
        List<Cano> resultado=[];
        if(!a.Valida() || !b.Valida()) return resultado;
        while(a!=b)
        {
            bool emZ=vertical && a.Z!=b.Z || a.X==b.X;
            var proximo=emZ ? a with { Z=a.Z+Math.Sign(b.Z-a.Z) } : a with { X=a.X+Math.Sign(b.X-a.X) };
            resultado.Add(Cano.Entre(a,proximo));
            a=proximo;
        }
        return resultado;
    }

    public virtual List<Cano> Editar(List<Cano> segmentos,bool remover=false)
    {
        List<Cano> alterados=[];
        if(segmentos.Exists(c=>!c.Valido())) return alterados;
        foreach(var c in segmentos)
            if(remover ? Canos.Remove(c) : Canos.Add(c)) alterados.Add(c);
        if(alterados.Count>0) Revisao++;
        return alterados;
    }

    public int Grau(Junta p)
    {
        int grau=0;
        foreach(var d in passos) if(Canos.Contains(Cano.Entre(p,p+d))) grau++;
        return grau;
    }

    public List<Cano> Trecho(Cano alvo,HashSet<Junta> terminais)
    {
        List<Cano> trecho=[];
        if(!Canos.Contains(alvo)) return trecho;
        trecho.Add(alvo);
        void Seguir(Junta p,Junta d)
        {
            while(!terminais.Contains(p) && Grau(p)==2 && Canos.Contains(Cano.Entre(p,p+d)))
            {
                trecho.Add(Cano.Entre(p,p+d));
                p+=d;
            }
        }
        Seguir(alvo.A,alvo.A-alvo.B);
        Seguir(alvo.B,alvo.B-alvo.A);
        return trecho;
    }

    // Busca em largura compartilhada por todas as estufas, inclusive em circuitos fechados.
    public virtual int Distancia(Junta destino)
    {
        if(calculada!=Revisao)
        {
            distancia.Clear();
            Queue<Junta> fila=new();
            seguinte.Clear();
            fila.Enqueue(Raiz);
            distancia[Raiz]=0;
            while(fila.TryDequeue(out var p))
                foreach(var d in passos)
                {
                    var q=p+d;
                    if(Canos.Contains(Cano.Entre(p,q)) && distancia.TryAdd(q,distancia[p]+1))
                    {
                        seguinte[q]=p;
                        fila.Enqueue(q);
                    }
                }
            calculada=Revisao;
        }
        return distancia.GetValueOrDefault(destino,-1);
    }

    public bool Ligada(Logistica linha,int indice) => Distancia(Porta(linha,indice))>=0;

    internal Junta Proxima(Junta p)
    {
        _=Distancia(p);
        return seguinte.GetValueOrDefault(p,p);
    }
}

public sealed class Tubulacao : RedeCampo
{
    public static readonly Junta Poco=new(5,4);
    public static readonly Junta Principal=new(-13,4);
    // Registro na fachada da sala dos Mochis.
    public static readonly Junta Casa=new(8,0);
    internal override Junta Raiz=>Poco;
    internal override Junta Porta(Logistica linha,int indice)=>Entrada(linha,indice);
    public static Junta Entrada(Logistica linha,int indice)
    {
        if(indice==0) return Principal;
        var p=linha.Local(indice-1);
        // Registro junto ao canteiro direito, orientado pela porta.
        int x=p.Giro is 0 or 1 ? 1 : -1;
        int z=p.Giro is 0 or 3 ? 1 : -1;
        return new((int)MathF.Round(p.X+x*1.3f),(int)MathF.Round(p.Z+z*1.3f));
    }

    // Há água andando enquanto alguém ligado à rede ainda tem lugar para ela.
    public bool Corre(Fazenda f)
    {
        if(!f.Horta.BombaLigada || f.Chuva) return false;
        if(f.Bebedouro.Enchendo(f,false)) return true;
        for(int i=0;i<f.Linha.Total;i++)
        {
            var h=i==0 ? f.Horta : f.Linha.Modulos[i-1];
            if(!h.PausaLocal && h.Agua<Irrigacao.Capacidade && Ligada(f.Linha,i)) return true;
        }
        return false;
    }

    internal void Importar(Logistica linha)
    {
        var desvio=new Junta(Poco.X,6);
        Editar(Tracar(Poco,desvio,false));
        Editar(Tracar(desvio,Principal,false));
        for(int i=1;i<linha.Total;i++)
            Editar(Tracar(desvio,Entrada(linha,i),false));
    }
}
