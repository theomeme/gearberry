using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace Gearberry;

// Uma máquina da mina ocupa coordenadas inteiras para que suas portas coincidam com as juntas.
public sealed class MaquinaMina
{
    public const int Reserva = 2; // lotes guardados na entrada e na saída
    public int Id { get; init; }
    public Extrator Tipo { get; init; }
    public Terreno Local { get; init; }
    [JsonInclude] public bool Vidro { get; internal set; }
    [JsonInclude] public double Progresso { get; internal set; }
    [JsonInclude] public int Saida { get; internal set; }
    [JsonInclude] internal Dictionary<Insumo,int> Entrada { get; private set; } = [];

    [JsonIgnore] public Receita Lote => Inventario.Lote(Tipo,Vidro);
    [JsonIgnore] public Parcela Produto => Lote.Saidas[0];
    [JsonIgnore] public int LimiteSaida => Reserva*Produto.Quantidade;
    [JsonIgnore] public bool Cheia => Saida+Produto.Quantidade>LimiteSaida;
    [JsonIgnore] public bool Produzindo => !Cheia && Falta()==null;
    [JsonIgnore] public bool Extrai => Tipo is Extrator.Perfuratriz or Extrator.Draga;
    public int Guardado(Insumo tipo) => Entrada.GetValueOrDefault(tipo);

    public int Limite(Insumo tipo)
    {
        foreach (var item in Lote.Entradas) if (item.Tipo==tipo) return Reserva*item.Quantidade;
        return 0;
    }

    public Insumo? Falta()
    {
        foreach (var item in Lote.Entradas) if (Guardado(item.Tipo)<item.Quantidade) return item.Tipo;
        return null;
    }

    // Quartos de volta em torno de Y. A frente do modelo aponta para −Z antes do giro.
    Junta Porta(int x,int z)
    {
        var d=Local.Giro switch { 0=>new Junta(x,z), 1=>new(z,-x), 2=>new(-x,-z), _=>new(-z,x) };
        return new Junta((int)Local.X,(int)Local.Z)+d;
    }

    // De frente para a máquina, a entrada fica à esquerda e a saída à direita.
    [JsonIgnore] public Junta PortaSaida => Porta(-1,-1);
    [JsonIgnore] public Junta[] Entradas => Tipo switch
    {
        Extrator.Forno => [Porta(1,-1)],
        Extrator.Montadora => [Porta(1,-1),Porta(2,0)],
        _ => []
    };

    internal float MeiaLargura => Local.Giro%2==0 ? 1.25f : .825f;
    internal float MeiaFundura => Local.Giro%2==0 ? .825f : 1.25f;
    public bool Ocupa(float x,float z,float folga=0) =>
        Math.Abs(x-Local.X)<MeiaLargura+folga && Math.Abs(z-Local.Z)<MeiaFundura+folga;

    internal bool Conflito(MaquinaMina outra)
    {
        if (Math.Abs(Local.X-outra.Local.X)<MeiaLargura+outra.MeiaLargura+.3f &&
            Math.Abs(Local.Z-outra.Local.Z)<MeiaFundura+outra.MeiaFundura+.3f) return true;
        return Bloqueia(outra) || outra.Bloqueia(this);
    }

    bool Bloqueia(MaquinaMina outra) => Ocupa(outra.PortaSaida.X,outra.PortaSaida.Z,.3f) ||
        outra.Entradas.Any(p=>Ocupa(p.X,p.Z,.3f));

    internal bool Valida()
    {
        if (Tipo is < Extrator.Perfuratriz or > Extrator.Montadora || Id<1 || Entrada==null || Vidro && Tipo!=Extrator.Forno) return false;
        if (Local.Giro is < 0 or > 3 || Local.X!=MathF.Round(Local.X) || Local.Z!=MathF.Round(Local.Z)) return false;
        if (!PortaSaida.Valida() || !Entradas.All(p=>p.Valida())) return false;
        return Progresso is >= 0 and < Producao.Ciclo && Saida>=0 && Saida<=LimiteSaida &&
            Entrada.All(e=>e.Value>=0 && e.Value<=Limite(e.Key));
    }

    internal void Avancar(double passo)
    {
        if (!Produzindo) return;
        Progresso+=passo;
        if (Progresso<Producao.Ciclo) return;
        Progresso-=Producao.Ciclo;
        foreach (var item in Lote.Entradas) Entrada[item.Tipo]-=item.Quantidade;
        Saida+=Produto.Quantidade;
    }

    internal bool Receber(Insumo tipo)
    {
        if (Guardado(tipo)>=Limite(tipo)) return false;
        Entrada[tipo]=Guardado(tipo)+1;
        return true;
    }
}

public sealed record Volume(Insumo Tipo)
{
    [JsonInclude] public Junta Posicao { get; internal set; }
    [JsonIgnore] public Junta Anterior { get; internal set; }
    [JsonInclude] public bool Alto { get; internal set; }
    [JsonIgnore] public bool AnteriorAlto { get; internal set; }
    [JsonInclude] public bool Parada { get; internal set; }
}

// O trecho filtrado só deixa passar um tipo, e esse tipo só sai da junta por ele.
public readonly record struct Filtro(Cano Trecho,Insumo Tipo);

// Uma esteira reta que sai do chão, passa por cima das outras e desce na outra ponta.
public readonly record struct Elevada(Junta De,Junta Para)
{
    public const int Minimo = 4, Maximo = 12;
    internal int Extensao() => Math.Abs(Para.X-De.X)+Math.Abs(Para.Z-De.Z);
    internal Junta Passo() => new(Math.Sign(Para.X-De.X),Math.Sign(Para.Z-De.Z));
    internal int Indice(Junta j)
    {
        int n=(j.X-De.X)*Math.Sign(Para.X-De.X)+(j.Z-De.Z)*Math.Sign(Para.Z-De.Z);
        return n>0 && n<Extensao() && De+new Junta(Passo().X*n,Passo().Z*n)==j ? n : 0;
    }
    // Pontos suspensos, sem as duas pontas que tocam o chão.
    internal IEnumerable<Junta> Meio()
    {
        var d=Passo();
        for (var j=De+d; j!=Para; j+=d) yield return j;
    }
    internal bool Valida() => De.Valida() && Para.Valida() && (De.X==Para.X || De.Z==Para.Z) && Extensao() is >= Minimo and <= Maximo;
}

// Esteiras baixas com sentido. Cada tipo de item segue até uma entrada que o aceite.
public sealed class Industria : RedeCampo
{
    public const int Maximo = 40, LimiteVolumes = 160;
    // Ao lado da bancada. Tudo que chega aqui entra no inventário.
    public static readonly Junta Doca = new(-6,11);
    internal override Junta Raiz => Doca;
    internal override Junta Porta(Logistica linha,int indice) => Doca;

    public List<MaquinaMina> Maquinas { get; init; } = [];
    public List<Volume> Volumes { get; init; } = [];
    [JsonInclude] internal HashSet<Cano> Invertidos { get; private set; } = [];
    [JsonInclude] internal int ProximoId { get; private set; } = 1;
    [JsonInclude] internal List<Filtro> Filtros { get; private set; } = [];
    [JsonInclude] internal List<Elevada> Elevadas { get; private set; } = [];
    [JsonIgnore] public int Parados => Volumes.Count(static v=>v.Parada);

    public MaquinaMina? PorId(int id) => Maquinas.Find(m=>m.Id==id);
    public int Quantas(Extrator tipo) => Maquinas.Count(m=>m.Tipo==tipo);
    public static bool NaJazida(Terreno t) => t.X is >= -16 and <= -7 && t.Z is >= 12 and <= 17;

    internal bool Valida(bool bancada)
    {
        if (!Valida() || Invertidos==null || !Invertidos.IsSubsetOf(Canos) || Maquinas==null || Volumes==null) return false;
        if (Maquinas.Count>Maximo || Volumes.Count>LimiteVolumes || Maquinas.Count>0 && !bancada) return false;
        if (Maquinas.Exists(m=>m==null || !m.Valida() || m.Id>=ProximoId || m.Extrai && !NaJazida(m.Local))) return false;
        if (Volumes.Exists(v=>v==null || v.Tipo is < Insumo.Minerio or > Insumo.Componente || !v.Posicao.Valida())) return false;
        for (int i=0;i<Maquinas.Count;i++)
            for (int j=0;j<i;j++)
                if (Maquinas[i].Id==Maquinas[j].Id || Maquinas[i].Conflito(Maquinas[j])) return false;
        if (Filtros==null || Filtros.Exists(f=>!Canos.Contains(f.Trecho) || f.Tipo is < Insumo.Minerio or > Insumo.Componente) ||
            Filtros.DistinctBy(f=>f.Trecho).Count()!=Filtros.Count) return false;
        if (Elevadas==null || Elevadas.Exists(e=>!e.Valida())) return false;
        var suspensas=Elevadas.SelectMany(e=>e.Meio()).ToList();
        if (suspensas.Distinct().Count()!=suspensas.Count || Volumes.Exists(v=>v.Alto && !suspensas.Contains(v.Posicao))) return false;
        return Volumes.DistinctBy(v=>(v.Posicao,v.Alto)).Count()==Volumes.Count;
    }

    public string? PodeMontar(Extrator tipo,Terreno local)
    {
        var nova=new MaquinaMina { Id=ProximoId,Tipo=tipo,Local=local };
        if (Maquinas.Count>=Maximo) return $"Limite de {Maximo} máquinas atingido.";
        if (!nova.Valida()) return "Fora dos limites da fazenda.";
        if (nova.Extrai && !NaJazida(local)) return "Extraia na jazida. J leva até lá.";
        if (Maquinas.Exists(nova.Conflito)) return "Muito perto de outra máquina.";
        if (nova.Ocupa(Doca.X,Doca.Z,.6f)) return "Deixe livre a entrada da bancada.";
        foreach (var c in Canos)
            if (nova.Ocupa(c.A.X,c.A.Z) || nova.Ocupa(c.B.X,c.B.Z)) return "Há uma esteira neste lugar.";
        foreach (var e in Elevadas)
            if (nova.Ocupa(e.De.X,e.De.Z) || nova.Ocupa(e.Para.X,e.Para.Z) || e.Meio().Any(j=>nova.Ocupa(j.X,j.Z))) return "Há uma esteira elevada neste lugar.";
        return null;
    }

    internal MaquinaMina Montar(Extrator tipo,Terreno local)
    {
        var m=new MaquinaMina { Id=ProximoId++,Tipo=tipo,Local=local };
        Maquinas.Add(m);
        Revisao++;
        return m;
    }

    internal void Desmontar(MaquinaMina m)
    {
        Maquinas.Remove(m);
        Revisao++;
    }

    internal void MudouReceita() => Revisao++;

    // Uma estufa ocupa 4,9 m. As esteiras baixas também precisam de passagem.
    public bool Livre(Terreno estufa) =>
        !Maquinas.Exists(m=>m.Ocupa(estufa.X,estufa.Z,2.45f)) &&
        !Canos.Any(c=>Perto(c.A,estufa) || Perto(c.B,estufa)) &&
        !Elevadas.Exists(e=>Perto(e.De,estufa) || Perto(e.Para,estufa) || e.Meio().Any(j=>Perto(j,estufa)));
    static bool Perto(Junta j,Terreno t) => Math.Abs(j.X-t.X)<2.45f && Math.Abs(j.Z-t.Z)<2.45f;

    // --- Traçado ---

    public override List<Cano> Editar(List<Cano> segmentos,bool remover=false)
    {
        var alterados=base.Editar(segmentos,remover);
        if (remover)
        {
            Invertidos.ExceptWith(alterados);
            Filtros.RemoveAll(f=>alterados.Contains(f.Trecho));
        }
        return alterados;
    }

    // Traçar por cima de uma esteira existente troca o sentido dela.
    public void Orientar(IEnumerable<(Junta de,Junta para)> passos)
    {
        foreach (var (de,para) in passos)
        {
            var c=Cano.Entre(de,para);
            if (!Canos.Contains(c)) continue;
            if (c.A==de) Invertidos.Remove(c); else Invertidos.Add(c);
        }
        Revisao++;
    }

    public void Tracar(params Junta[] pontos)
    {
        for (int i=1;i<pontos.Length;i++)
        {
            Editar(Tracar(pontos[i-1],pontos[i],false));
            Orientar(Passos(pontos[i-1],pontos[i],false));
        }
    }

    public static List<(Junta de,Junta para)> Passos(Junta a,Junta b,bool vertical)
    {
        List<(Junta,Junta)> lista=[];
        foreach (var c in Tracar(a,b,vertical))
        {
            var proximo=c.A==a ? c.B : c.A;
            lista.Add((a,proximo));
            a=proximo;
        }
        return lista;
    }

    public Insumo? Filtrado(Cano c)
    {
        foreach (var f in Filtros) if (f.Trecho==c) return f.Tipo;
        return null;
    }

    public void Filtrar(Cano c,Insumo? tipo)
    {
        if (!Canos.Contains(c)) return;
        Filtros.RemoveAll(f=>f.Trecho==c);
        if (tipo is {} t) Filtros.Add(new(c,t));
        Revisao++;
    }

    public string? Elevar(Junta de,Junta para)
    {
        var nova=new Elevada(de,para);
        if (de.X!=para.X && de.Z!=para.Z) return "A esteira elevada segue em linha reta.";
        if (!nova.Valida()) return $"A esteira elevada tem de {Elevada.Minimo} a {Elevada.Maximo} metros.";
        // Redesenhar as mesmas pontas no sentido oposto inverte a esteira.
        bool Mesma(Elevada e) => e==nova || e.De==para && e.Para==de;
        if (Elevadas.Exists(e=>!Mesma(e) && e.Meio().Any(j=>nova.Indice(j)>0))) return "Duas esteiras elevadas não se cruzam.";
        Elevadas.RemoveAll(Mesma);
        Elevadas.Add(nova);
        Revisao++;
        return null;
    }

    public void Baixar(Elevada e)
    {
        if (Elevadas.Remove(e)) Revisao++;
    }

    public sealed record Copia(HashSet<Cano> Canos,HashSet<Cano> Invertidos,List<Filtro> Filtros,List<Elevada> Elevadas);
    public Copia Copiar() => new(new(Canos),new(Invertidos),new(Filtros),new(Elevadas));
    public void Repor(Copia copia)
    {
        Canos.Clear();
        Canos.UnionWith(copia.Canos);
        Invertidos.Clear();
        Invertidos.UnionWith(copia.Invertidos);
        Filtros.Clear();
        Filtros.AddRange(copia.Filtros);
        Elevadas.Clear();
        Elevadas.AddRange(copia.Elevadas);
        Revisao++;
    }

    public Junta Destino(Cano c) => Invertidos.Contains(c) ? c.A : c.B;

    // --- Rotas ---

    // A rede tem dois níveis. O mesmo metro pode ter um item no chão e outro suspenso.
    readonly record struct No(Junta P,bool Alto);
    readonly Dictionary<(Insumo?,bool),Dictionary<No,int>> rotas=new();
    readonly Dictionary<Cano,Insumo> portoes=new();
    readonly Dictionary<Junta,Elevada> suspensas=new();
    int calculadas=-1;

    void Preparar()
    {
        if (calculadas==Revisao) return;
        calculadas=Revisao;
        rotas.Clear();
        portoes.Clear();
        suspensas.Clear();
        foreach (var f in Filtros) portoes[f.Trecho]=f.Tipo;
        foreach (var e in Elevadas) foreach (var j in e.Meio()) suspensas[j]=e;
    }

    // Um portão do mesmo tipo na saída da junta obriga o item a passar por ele.
    bool TemPortao(Junta de,Insumo? tipo)
    {
        if (tipo is not {} t || portoes.Count==0) return false;
        foreach (var d in passos)
        {
            var c=Cano.Entre(de,de+d);
            if (portoes.TryGetValue(c,out var f) && f==t && Destino(c)==de+d) return true;
        }
        return false;
    }

    bool Segue(Junta de,Junta para,Insumo? tipo)
    {
        var c=Cano.Entre(de,para);
        if (!Canos.Contains(c) || Destino(c)!=para) return false;
        if (tipo==null) return true;
        return portoes.TryGetValue(c,out var f) ? f==tipo : !TemPortao(de,tipo);
    }

    // Distância até uma entrada que aceita o item, seguindo o sentido das esteiras.
    Dictionary<No,int> Rota(Insumo? tipo,bool bancada)
    {
        Preparar();
        if (rotas.TryGetValue((tipo,bancada),out var rota)) return rota;
        rota=new();
        Queue<No> fila=new();
        void Marcar(No n,int d) { if (rota.TryAdd(n,d)) fila.Enqueue(n); }
        if (bancada) Marcar(new(Doca,false),0);
        else foreach (var m in Maquinas)
            if (tipo is not {} t || m.Limite(t)>0) foreach (var p in m.Entradas) Marcar(new(p,false),0);
        while (fila.TryDequeue(out var n))
        {
            int d=rota[n]+1;
            if (n.Alto)
            {
                var e=suspensas[n.P];
                var antes=n.P-e.Passo();
                if (antes!=e.De) Marcar(new(antes,true),d);
                else if (!TemPortao(e.De,tipo)) Marcar(new(e.De,false),d);
                continue;
            }
            foreach (var passo in passos)
                if (Segue(n.P+passo,n.P,tipo)) Marcar(new(n.P+passo,false),d);
            foreach (var e in Elevadas)
                if (e.Para==n.P) Marcar(new(e.Para-e.Passo(),true),d);
        }
        return rotas[(tipo,bancada)]=rota;
    }

    public override int Distancia(Junta p) => Rota(null,true).TryGetValue(new(p,false),out int d) || Rota(null,false).TryGetValue(new(p,false),out d) ? d : -1;
    public bool TemRota(Junta p,Insumo tipo) => Rota(tipo,false).ContainsKey(new(p,false)) || Rota(tipo,true).ContainsKey(new(p,false));

    // --- Transporte ---

    readonly HashSet<No> ocupadas=new();
    readonly Dictionary<Junta,int> vez=new();
    readonly List<Volume> pendentes=new();

    internal void Avancar(Inventario bolsa,double passo,double tempo)
    {
        foreach (var m in Maquinas) m.Avancar(passo*bolsa.Ritmo);
        // As esteiras industriais andam um metro por segundo, sempre em segundos inteiros.
        if ((long)Math.Round(tempo/passo)%(long)Math.Round(1/passo)!=0) return;
        ocupadas.Clear();
        pendentes.Clear();
        foreach (var v in Volumes)
        {
            v.Anterior=v.Posicao;
            v.AnteriorAlto=v.Alto;
            v.Parada=false;
            ocupadas.Add(new(v.Posicao,v.Alto));
            pendentes.Add(v);
        }
        // Repetir enquanto alguém andar faz a fila inteira avançar junta, em qualquer traçado.
        while (pendentes.RemoveAll(v=>Mover(v,bolsa))>0) { }
        foreach (var v in pendentes) v.Parada=true;
        foreach (var m in Maquinas)
        {
            if (m.Saida==0 || Volumes.Count>=LimiteVolumes) continue;
            var porta=m.PortaSaida;
            if (!TemRota(porta,m.Produto.Tipo) || !ocupadas.Add(new(porta,false))) continue;
            m.Saida--;
            Volumes.Add(new(m.Produto.Tipo) { Posicao=porta,Anterior=porta });
        }
    }

    bool Mover(Volume v,Inventario bolsa)
    {
        var p=v.Posicao;
        if (!v.Alto && (p==Doca ? bolsa.Guardar(v.Tipo,1) : Entregar(p,v.Tipo)))
        {
            ocupadas.Remove(new(p,false));
            Volumes.Remove(v);
            return true;
        }
        // As máquinas têm preferência. A bancada recebe a sobra.
        return Seguir(v,Rota(v.Tipo,false)) || Seguir(v,Rota(v.Tipo,true));
    }

    bool Entregar(Junta p,Insumo tipo)
    {
        foreach (var m in Maquinas)
            foreach (var porta in m.Entradas)
                if (porta==p && m.Receber(tipo)) return true;
        return false;
    }

    bool Seguir(Volume v,Dictionary<No,int> rota)
    {
        var p=v.Posicao;
        if (v.Alto)
        {
            if (!suspensas.TryGetValue(p,out var e)) return false;
            var q=p+e.Passo();
            return Ir(v,new(q,q!=e.Para),rota);
        }
        // Quatro direções no chão e depois as subidas que partem daqui.
        int inicio=vez.GetValueOrDefault(p), total=4+Elevadas.Count;
        for (int i=0;i<total;i++)
        {
            int k=(inicio+i)%total;
            No q;
            if (k<4)
            {
                q=new(p+passos[k],false);
                if (!Segue(p,q.P,v.Tipo)) continue;
            }
            else
            {
                var e=Elevadas[k-4];
                if (e.De!=p || TemPortao(p,v.Tipo)) continue;
                q=new(p+e.Passo(),true);
            }
            if (!Ir(v,q,rota)) continue;
            vez[p]=(k+1)%total;
            return true;
        }
        return false;
    }

    bool Ir(Volume v,No q,Dictionary<No,int> rota)
    {
        if (!rota.ContainsKey(q) || !ocupadas.Add(q)) return false;
        ocupadas.Remove(new(v.Posicao,v.Alto));
        v.Posicao=q.P;
        v.Alto=q.Alto;
        return true;
    }

    // Itens de um trecho removido voltam ao inventário.
    internal int Recolher(Inventario bolsa)
    {
        Preparar();
        return Volumes.RemoveAll(v=>(v.Alto ? !suspensas.ContainsKey(v.Posicao) :
            Grau(v.Posicao)==0 && !Elevadas.Exists(e=>e.De==v.Posicao || e.Para==v.Posicao) &&
            !Maquinas.Exists(m=>m.PortaSaida==v.Posicao)) && bolsa.Guardar(v.Tipo,1));
    }

    // A mina fixa da V0.26 vira quatro máquinas no mesmo lugar, ligadas por uma linha
    // que passa pelas entradas e termina na bancada.
    internal void Importar(Inventario bolsa)
    {
        void Trazer(Extrator tipo,Producao? antiga,int x,int z,int giro)
        {
            if (antiga is not { Instalada: true }) return;
            var m=Montar(tipo,new(x,z,giro));
            m.Progresso=antiga.Progresso;
            m.Vidro=tipo==Extrator.Forno && bolsa.FundirVidro;
        }
        Trazer(Extrator.Perfuratriz,bolsa.Perfuratriz,-10,16,0);
        Trazer(Extrator.Draga,bolsa.Draga,-13,16,0);
        Trazer(Extrator.Forno,bolsa.Forno,-15,13,3);
        Trazer(Extrator.Montadora,bolsa.Montadora,-8,13,1);
        bolsa.EsquecerMina();
        if (Maquinas.Count==0) return;
        Tracar(new(-11,15),new(-14,15),new(-14,12),new(-9,12),new(-9,11),Doca);
        Tracar(new(-9,14),new(-9,12));
    }
}
