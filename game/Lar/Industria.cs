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
    [JsonInclude] public bool Parada { get; internal set; }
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
        return Volumes.DistinctBy(v=>v.Posicao).Count()==Volumes.Count;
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
        !Canos.Any(c=>Perto(c.A,estufa) || Perto(c.B,estufa));
    static bool Perto(Junta j,Terreno t) => Math.Abs(j.X-t.X)<2.45f && Math.Abs(j.Z-t.Z)<2.45f;

    // --- Traçado ---

    public override List<Cano> Editar(List<Cano> segmentos,bool remover=false)
    {
        var alterados=base.Editar(segmentos,remover);
        if (remover) Invertidos.ExceptWith(alterados);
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

    public (HashSet<Cano>,HashSet<Cano>) Copiar() => (new(Canos),new(Invertidos));
    public void Repor((HashSet<Cano> canos,HashSet<Cano> invertidos) copia)
    {
        Canos.Clear();
        Canos.UnionWith(copia.canos);
        Invertidos.Clear();
        Invertidos.UnionWith(copia.invertidos);
        Revisao++;
    }

    public Junta Destino(Cano c) => Invertidos.Contains(c) ? c.A : c.B;
    bool Segue(Junta de,Junta para)
    {
        var c=Cano.Entre(de,para);
        return Canos.Contains(c) && Destino(c)==para;
    }

    // --- Rotas ---

    readonly Dictionary<(Insumo?,bool),Dictionary<Junta,int>> rotas=new();
    int calculadas=-1;

    // Distância até a entrada mais próxima que aceita o item, seguindo o sentido das esteiras.
    Dictionary<Junta,int> Rota(Insumo? tipo,bool bancada)
    {
        if (calculadas!=Revisao) { rotas.Clear(); calculadas=Revisao; }
        if (rotas.TryGetValue((tipo,bancada),out var rota)) return rota;
        rota=new();
        Queue<Junta> fila=new();
        void Destino(Junta p) { if (rota.TryAdd(p,0)) fila.Enqueue(p); }
        if (bancada) Destino(Doca);
        else foreach (var m in Maquinas)
            if (tipo is not {} t || m.Limite(t)>0) foreach (var p in m.Entradas) Destino(p);
        while (fila.TryDequeue(out var p))
            foreach (var d in passos)
                if (Segue(p+d,p) && rota.TryAdd(p+d,rota[p]+1)) fila.Enqueue(p+d);
        return rotas[(tipo,bancada)]=rota;
    }

    public override int Distancia(Junta p) => Rota(null,true).TryGetValue(p,out int d) || Rota(null,false).TryGetValue(p,out d) ? d : -1;
    public bool TemRota(Junta p,Insumo tipo) => Rota(tipo,false).ContainsKey(p) || Rota(tipo,true).ContainsKey(p);

    // --- Transporte ---

    readonly HashSet<Junta> ocupadas=new();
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
            v.Parada=false;
            ocupadas.Add(v.Posicao);
            pendentes.Add(v);
        }
        // Repetir enquanto alguém andar faz a fila inteira avançar junta, em qualquer traçado.
        while (pendentes.RemoveAll(v=>Mover(v,bolsa))>0) { }
        foreach (var v in pendentes) v.Parada=true;
        foreach (var m in Maquinas)
        {
            if (m.Saida==0 || Volumes.Count>=LimiteVolumes) continue;
            var porta=m.PortaSaida;
            if (!TemRota(porta,m.Produto.Tipo) || !ocupadas.Add(porta)) continue;
            m.Saida--;
            Volumes.Add(new(m.Produto.Tipo) { Posicao=porta,Anterior=porta });
        }
    }

    bool Mover(Volume v,Inventario bolsa)
    {
        var p=v.Posicao;
        if (p==Doca ? bolsa.Guardar(v.Tipo,1) : Entregar(p,v.Tipo))
        {
            ocupadas.Remove(p);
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

    bool Seguir(Volume v,Dictionary<Junta,int> rota)
    {
        var p=v.Posicao;
        int inicio=vez.GetValueOrDefault(p);
        for (int i=0;i<4;i++)
        {
            int k=(inicio+i)%4;
            var q=p+passos[k];
            if (!Segue(p,q) || !rota.ContainsKey(q) || !ocupadas.Add(q)) continue;
            ocupadas.Remove(p);
            v.Posicao=q;
            vez[p]=(k+1)%4;
            return true;
        }
        return false;
    }

    // Itens de um trecho removido voltam ao inventário.
    internal int Recolher(Inventario bolsa) => Volumes.RemoveAll(v=>
        Grau(v.Posicao)==0 && !Maquinas.Exists(m=>m.PortaSaida==v.Posicao) && bolsa.Guardar(v.Tipo,1));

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
