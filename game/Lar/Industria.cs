using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace Gearberry;

// Uma máquina ocupa coordenadas inteiras para que suas portas coincidam com as juntas.
public sealed class MaquinaMina
{
    public const int Silo = 60, EnergiaDaTorre = 4;
    // O moinho faz parte da fazenda desde o começo. As portas ficam no lado oeste, longe do barril.
    static readonly Terreno lugarDoMoinho = new(-13,-5,0);
    static readonly Junta trigoDoMoinho = new(-16,-8), farinhaDoMoinho = new(-16,-6);

    public int Id { get; init; }
    public Extrator Tipo { get; init; }
    public Terreno Local { get; init; }
    // Dentro de um galpão, a ponte rolante atende a máquina e as portas dela não são usadas.
    [JsonInclude, JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] public int Galpao { get; internal set; }
    // Até a V0.29 só o forno tinha outra receita. O nome antigo continua nas partidas salvas.
    [JsonInclude, JsonPropertyName("Vidro")] public bool Segunda { get; internal set; }
    [JsonInclude] public double Progresso { get; internal set; }
    [JsonInclude] public int Saida { get; internal set; }
    [JsonInclude] internal Dictionary<Insumo,int> Entrada { get; private set; } = [];

    [JsonIgnore] public Receita Lote => Inventario.Lote(Tipo,Segunda);
    [JsonIgnore] public Parcela Produto => Lote.Saidas[0];
    [JsonIgnore] public int Segundos => Inventario.Projeto(Tipo).Segundos;
    // Lotes guardados na entrada e na saída. No galpão há espaço para a ponte passar menos vezes.
    [JsonIgnore] public int Reserva => Galpao>0 ? 4 : 2;
    [JsonIgnore] public int LimiteSaida => Armazena ? Silo : Reserva*Produto.Quantidade;
    [JsonIgnore] public bool Cheia => Saida+Produto.Quantidade>LimiteSaida;
    [JsonIgnore] public bool Produzindo => !Armazena && !Cheia && Falta()==null;
    [JsonIgnore] public bool Extrai => Tipo is Extrator.Perfuratriz or Extrator.Draga;
    [JsonIgnore] public bool Armazena => Tipo==Extrator.Silo;
    [JsonIgnore] public bool TemOutraReceita => Inventario.Projeto(Tipo).Segunda!=null;
    public static bool CabeNoGalpao(Extrator tipo) => tipo is Extrator.Forno or Extrator.Montadora or Extrator.Padaria;
    // O silo guarda o que entrega. As outras têm um lugar para cada ingrediente.
    public int Guardado(Insumo tipo) => Armazena ? tipo==Produto.Tipo ? Saida : 0 : Entrada.GetValueOrDefault(tipo);

    public int Limite(Insumo tipo)
    {
        if (Armazena) return tipo==Produto.Tipo ? Silo : 0;
        foreach (var item in Lote.Entradas) if (item.Tipo==tipo) return Reserva*item.Quantidade;
        return 0;
    }

    public Insumo? Falta()
    {
        foreach (var item in Lote.Entradas) if (Guardado(item.Tipo)<item.Quantidade) return item.Tipo;
        return null;
    }

    Junta Porta(int x,int z) => new Junta((int)Local.X,(int)Local.Z)+Area.Girar(x,z,Local.Giro);

    // De frente para a máquina, a entrada fica à esquerda e a saída à direita.
    [JsonIgnore] public Junta PortaSaida => Tipo switch
    {
        Extrator.Moinho => farinhaDoMoinho,
        Extrator.Torre => Porta(0,-2),
        Extrator.Silo => Porta(-1,-2),
        _ => Porta(-1,-1)
    };
    [JsonIgnore] public Junta[] Entradas => Tipo switch
    {
        Extrator.Moinho => [trigoDoMoinho],
        Extrator.Silo => [Porta(1,-2)],
        Extrator.Forno or Extrator.Padaria => [Porta(1,-1)],
        Extrator.Montadora => [Porta(1,-1),Porta(2,0)],
        _ => []
    };
    // Portas que uma esteira pode usar.
    [JsonIgnore] public Junta[] Portas => Galpao>0 ? [] : [PortaSaida,..Entradas];

    static (float Largura,float Fundura) Medida(Extrator tipo) => tipo switch
    {
        Extrator.Torre => (1.75f,1.75f),
        Extrator.Silo => (1.5f,1.5f),
        _ => (1.25f,.825f)
    };
    internal float MeiaLargura => Local.Giro%2==0 ? Medida(Tipo).Largura : Medida(Tipo).Fundura;
    internal float MeiaFundura => Local.Giro%2==0 ? Medida(Tipo).Fundura : Medida(Tipo).Largura;
    [JsonIgnore] public Area Planta => Area.Em(Local.X,Local.Z,MeiaLargura,MeiaFundura);
    [JsonIgnore] public Obra Obra => new(Planta,Portas,Tipo is Extrator.Torre or Extrator.Silo);
    public bool Ocupa(float x,float z,float folga=0) => Planta.Tem(x,z,folga);

    internal static MaquinaMina NovoMoinho() => new() { Tipo=Extrator.Moinho,Local=lugarDoMoinho };

    internal bool Valida()
    {
        bool moinho=Tipo==Extrator.Moinho;
        if (!Enum.IsDefined(Tipo) || Tipo<Extrator.Perfuratriz || Entrada==null || Segunda && !TemOutraReceita) return false;
        if (moinho ? Id!=0 || Local!=lugarDoMoinho : Id<1) return false;
        if (Galpao<0 || Galpao>0 && !CabeNoGalpao(Tipo) || Galpao==0 && Tipo==Extrator.Padaria) return false;
        if (Local.Giro is < 0 or > 3 || Local.X!=MathF.Round(Local.X) || Local.Z!=MathF.Round(Local.Z)) return false;
        if (!Portas.All(p=>p.Valida())) return false;
        return Progresso>=0 && Progresso<Segundos && Saida>=0 && Saida<=LimiteSaida && (!Armazena || Entrada.Count==0 && Progresso==0) &&
            Entrada.All(e=>e.Value>=0 && e.Value<=Limite(e.Key));
    }

    internal void Avancar(double passo)
    {
        if (!Produzindo) return;
        Progresso+=passo;
        if (Progresso<Segundos-1e-9) return;
        Progresso=Math.Max(0,Progresso-Segundos);
        foreach (var item in Lote.Entradas) Entrada[item.Tipo]-=item.Quantidade;
        Saida+=Produto.Quantidade;
    }

    internal bool Receber(Insumo tipo)
    {
        if (Guardado(tipo)>=Limite(tipo)) return false;
        if (Armazena) Saida++; else Entrada[tipo]=Guardado(tipo)+1;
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

// O chão que uma construção cobre e as portas que precisam continuar livres.
// As altas também tomam o lugar das esteiras da coleta, que passam por cima das máquinas.
public readonly record struct Obra(Area Planta,Junta[] Portas,bool Alta=false)
{
    internal bool Conflito(Obra outra) => Planta.Cruza(outra.Planta,.3f) || Tampa(outra) || outra.Tampa(this);
    bool Tampa(Obra outra)
    {
        foreach (var p in outra.Portas) if (Planta.Tem(p,.3f)) return true;
        return false;
    }
}

// Esteiras baixas com sentido. Cada tipo de item segue até uma entrada que o aceite.
public sealed class Industria : RedeCampo
{
    public const int Maximo = 60, LimiteVolumes = 240;
    // Ao lado da bancada. Tudo que chega aqui entra no inventário.
    public static readonly Junta Doca = new(-6,11);
    internal override Junta Raiz => Doca;
    internal override Junta Porta(Logistica linha,int indice) => Doca;

    public List<MaquinaMina> Maquinas { get; init; } = [];
    public List<Galpao> Galpoes { get; init; } = [];
    public List<Lavoura> Lavouras { get; init; } = [];
    // O moinho já está no quintal. Ninguém o monta nem o desmonta.
    MaquinaMina? moinho;
    public MaquinaMina Moinho { get => moinho ??= MaquinaMina.NovoMoinho(); init => moinho=value ?? throw new System.Text.Json.JsonException(); }
    public List<Volume> Volumes { get; init; } = [];
    [JsonInclude] internal HashSet<Cano> Invertidos { get; private set; } = [];
    [JsonInclude] internal int ProximoId { get; private set; } = 1;
    [JsonInclude] internal List<Filtro> Filtros { get; private set; } = [];
    [JsonInclude] internal List<Elevada> Elevadas { get; private set; } = [];
    [JsonIgnore] public int Parados => Volumes.Count(static v=>v.Parada);

    public MaquinaMina? PorId(int id) => Maquinas.Find(m=>m.Id==id);
    public Galpao? GalpaoPorId(int id) => Galpoes.Find(g=>g.Id==id);
    public Lavoura? LavouraPorId(int id) => Lavouras.Find(l=>l.Id==id);
    public int Quantas(Extrator tipo) => Maquinas.Count(m=>m.Tipo==tipo);
    public static bool NaJazida(Terreno t) => t.X is >= -16 and <= -7 && t.Z is >= 12 and <= 17;
    // Materiais da coleta e da bancada não andam nas esteiras.
    static bool Transporta(Insumo tipo) => tipo>=Insumo.Minerio && Enum.IsDefined(tipo);

    // Tudo que ocupa o terreno. As máquinas de um galpão já estão na área dele.
    public IEnumerable<Obra> Obras()
    {
        foreach (var m in Maquinas) if (m.Galpao==0) yield return m.Obra;
        foreach (var g in Galpoes) yield return g.Obra;
        foreach (var l in Lavouras) yield return l.Obra;
    }

    // Itens que esta fazenda já faz, na ordem do inventário.
    public List<Insumo> Circulam()
    {
        SortedSet<Insumo> itens=[..Maquinas.Select(m=>m.Produto.Tipo),..Volumes.Select(v=>v.Tipo),..Filtros.Select(f=>f.Tipo)];
        if (Lavouras.Count>0) itens.Add(Insumo.Trigo);
        if (itens.Contains(Insumo.Trigo)) itens.Add(Insumo.Farinha);
        return [..itens];
    }

    internal bool Valida(bool bancada)
    {
        if (!Valida() || Invertidos==null || !Invertidos.IsSubsetOf(Canos) || Maquinas==null || Volumes==null || Galpoes==null || Lavouras==null) return false;
        if (Maquinas.Count>Maximo || Volumes.Count>LimiteVolumes || Galpoes.Count>Galpao.Maximo || Lavouras.Count>Lavoura.Maximo) return false;
        if (!bancada && Maquinas.Count+Galpoes.Count+Lavouras.Count>0) return false;
        if (Moinho.Tipo!=Extrator.Moinho || !Moinho.Valida()) return false;
        if (Maquinas.Exists(m=>m==null || m.Tipo==Extrator.Moinho || !m.Valida() || m.Extrai && !NaJazida(m.Local))) return false;
        if (Galpoes.Exists(g=>g==null || !g.Valida()) || Lavouras.Exists(l=>l==null || !l.Valida())) return false;
        List<int> ids=[..Maquinas.Select(m=>m.Id),..Galpoes.Select(g=>g.Id),..Lavouras.Select(l=>l.Id)];
        if (ids.Exists(i=>i<1 || i>=ProximoId) || ids.Distinct().Count()!=ids.Count) return false;
        // Cada máquina de galpão tem uma vaga só dela.
        if (Maquinas.Exists(m=>m.Galpao>0 && (GalpaoPorId(m.Galpao) is not {} g || Array.IndexOf(Dentro(g),m)<0))) return false;
        var obras=Obras().ToList();
        for (int i=0;i<obras.Count;i++)
            for (int j=0;j<i;j++)
                if (obras[i].Conflito(obras[j])) return false;
        if (Volumes.Exists(v=>v==null || !Transporta(v.Tipo) || !v.Posicao.Valida())) return false;
        if (Filtros==null || Filtros.Exists(f=>!Canos.Contains(f.Trecho) || !Transporta(f.Tipo)) ||
            Filtros.DistinctBy(f=>f.Trecho).Count()!=Filtros.Count) return false;
        if (Elevadas==null || Elevadas.Exists(e=>!e.Valida())) return false;
        var suspensas=Elevadas.SelectMany(e=>e.Meio()).ToList();
        if (suspensas.Distinct().Count()!=suspensas.Count || Volumes.Exists(v=>v.Alto && !suspensas.Contains(v.Posicao))) return false;
        return Volumes.DistinctBy(v=>(v.Posicao,v.Alto)).Count()==Volumes.Count;
    }

    // --- Construção ---

    // Entradas que já existem no terreno, com o que dizer a quem tenta cobri-las.
    IEnumerable<(Junta Porta,string Motivo)> Fixas()
    {
        yield return (Doca,"Deixe livre a entrada da bancada.");
        yield return (Mesa.Porta,"Deixe livre a entrada da mesa dos Mochis.");
        yield return (Feira.Porta,"Deixe livre a entrada da feira.");
        foreach (var p in Moinho.Portas) yield return (p,"Deixe livres as portas do moinho.");
    }

    // Um enfeite pode encostar nas construções, mas não fecha portas nem esteiras.
    internal string? Espaco(Adorno novo)
    {
        foreach (var o in Obras())
        {
            if (novo.Planta.Cruza(o.Planta)) return "Muito perto de uma construção.";
            if (Array.Exists(o.Portas,novo.Barra)) return "Deixe livre a frente das portas.";
        }
        foreach (var (porta,motivo) in Fixas()) if (novo.Barra(porta)) return motivo;
        foreach (var c in Canos) if (novo.Barra(c.A) || novo.Barra(c.B)) return "Há uma esteira neste lugar.";
        foreach (var e in Elevadas)
            if (novo.Barra(e.De) || novo.Barra(e.Para) || e.Meio().Any(novo.Barra)) return "Há uma esteira elevada neste lugar.";
        return null;
    }

    // Por que nada pode ser erguido aqui. Nulo quando o lugar está livre.
    internal string? Espaco(Obra nova)
    {
        foreach (var o in Obras()) if (nova.Conflito(o)) return "Muito perto de outra construção.";
        foreach (var (porta,motivo) in Fixas()) if (nova.Planta.Tem(porta,.6f)) return motivo;
        foreach (var c in Canos) if (nova.Planta.Tem(c.A) || nova.Planta.Tem(c.B)) return "Há uma esteira neste lugar.";
        foreach (var e in Elevadas)
            if (nova.Planta.Tem(e.De) || nova.Planta.Tem(e.Para) || e.Meio().Any(j=>nova.Planta.Tem(j))) return "Há uma esteira elevada neste lugar.";
        return null;
    }

    // Uma estufa ocupa 4,9 m.
    public bool Livre(Terreno estufa) => Espaco(new Obra(Area.Em(estufa.X,estufa.Z,2.45f,2.45f),[]))==null;

    public (Galpao Galpao,int Vaga)? VagaEm(float x,float z)
    {
        foreach (var g in Galpoes)
            for (int i=0;i<Galpao.Vagas;i++)
                if (g.Vaga(i) is var t && t.X==x && t.Z==z) return (g,i);
        return null;
    }

    // De um ponto qualquer do piso do galpão, a vaga mais próxima.
    public Terreno? VagaPerto(float x,float z) => Galpoes.Find(g=>g.Planta.Tem(x,z)) is {} casa ?
        Enumerable.Range(0,Galpao.Vagas).Select(casa.Vaga).MinBy(v=>(v.X-x)*(v.X-x)+(v.Z-z)*(v.Z-z)) : null;

    // O canto de saída mais perto de quem recebe trigo.
    public int MelhorCanto(Lavoura l)
    {
        List<Junta> destinos=[..Moinho.Entradas,..Maquinas.Where(m=>m.Armazena).SelectMany(m=>m.Entradas)];
        int Longe(int canto) => (l with { Canto=canto }).Porta is var p ? destinos.Min(d=>Math.Abs(d.X-p.X)+Math.Abs(d.Z-p.Z)) : 0;
        return Enumerable.Range(0,4).MinBy(Longe);
    }

    public string? PodeMontar(Extrator tipo,Terreno local)
    {
        if (Maquinas.Count>=Maximo) return $"Limite de {Maximo} máquinas atingido.";
        if (VagaEm(local.X,local.Z) is var (g,i))
            return !MaquinaMina.CabeNoGalpao(tipo) ? "Esta máquina fica do lado de fora." : Dentro(g)[i]!=null ? "Esta vaga já tem uma máquina." : null;
        if (tipo==Extrator.Padaria) return "A padaria ocupa uma vaga dentro do galpão.";
        var nova=new MaquinaMina { Id=ProximoId,Tipo=tipo,Local=local };
        if (tipo==Extrator.Moinho || !nova.Valida()) return "Fora dos limites da fazenda.";
        if (nova.Extrai && !NaJazida(local)) return "Extraia na jazida. J leva até lá.";
        return Espaco(nova.Obra);
    }

    internal MaquinaMina Montar(Extrator tipo,Terreno local)
    {
        // Na vaga, a máquina sempre fica virada para o corredor.
        var m=VagaEm(local.X,local.Z) is var (g,i) ? new MaquinaMina { Id=ProximoId++,Tipo=tipo,Local=g.Vaga(i),Galpao=g.Id } :
            new MaquinaMina { Id=ProximoId++,Tipo=tipo,Local=local };
        Maquinas.Add(m);
        Revisao++;
        return m;
    }

    internal void Desmontar(MaquinaMina m)
    {
        Maquinas.Remove(m);
        Revisao++;
    }

    public string? PodeErguer(Terreno local)
    {
        var novo=new Galpao { Id=ProximoId,Local=local };
        if (Galpoes.Count>=Galpao.Maximo) return $"Limite de {Galpao.Maximo} galpões atingido.";
        return !novo.Valida() ? "Fora dos limites da fazenda." : Espaco(novo.Obra);
    }

    internal Galpao Erguer(Terreno local)
    {
        var g=new Galpao { Id=ProximoId++,Local=local };
        Galpoes.Add(g);
        Revisao++;
        return g;
    }

    internal void Demolir(Galpao g)
    {
        Galpoes.Remove(g);
        Revisao++;
    }

    public string? PodePlantar(Lavoura nova)
    {
        if (Lavouras.Count>=Lavoura.Maximo) return $"Limite de {Lavoura.Maximo} campos atingido.";
        if (nova.Largura<Lavoura.Menor || nova.Fundura<Lavoura.Menor) return $"Um campo tem pelo menos {Lavoura.Menor} por {Lavoura.Menor} metros.";
        if (nova.Largura>Lavoura.MaiorLargura || nova.Fundura>Lavoura.MaiorFundura) return $"Um campo tem no máximo {Lavoura.MaiorLargura} por {Lavoura.MaiorFundura} metros.";
        return (nova with { Id=ProximoId }).Valida() ? Espaco(nova.Obra) : "Fora dos limites da fazenda.";
    }

    internal Lavoura Plantar(Lavoura nova)
    {
        var l=nova with { Id=ProximoId++ };
        Lavouras.Add(l);
        Revisao++;
        return l;
    }

    internal void Arrancar(Lavoura l)
    {
        Lavouras.Remove(l);
        Revisao++;
    }

    internal void MudouReceita() => Revisao++;

    // As seis vagas, com nulo nas que estão livres.
    readonly Dictionary<int,MaquinaMina?[]> dentro=new();
    public MaquinaMina?[] Dentro(Galpao g)
    {
        Preparar();
        if (dentro.TryGetValue(g.Id,out var vagas)) return vagas;
        vagas=new MaquinaMina?[Galpao.Vagas];
        foreach (var m in Maquinas)
            for (int i=0;i<Galpao.Vagas;i++)
                if (m.Galpao==g.Id && m.Local==g.Vaga(i)) vagas[i]=m;
        return dentro[g.Id]=vagas;
    }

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
    // Quem recebe em cada junta. Duas portas podem dividir o mesmo metro.
    readonly Dictionary<Junta,List<MaquinaMina>> entradas=new();
    readonly Dictionary<Junta,Galpao> chegadas=new();
    readonly HashSet<Junta> saidas=new();
    int calculadas=-1;

    void Preparar()
    {
        if (calculadas==Revisao) return;
        calculadas=Revisao;
        rotas.Clear();
        portoes.Clear();
        suspensas.Clear();
        dentro.Clear();
        entradas.Clear();
        chegadas.Clear();
        saidas.Clear();
        foreach (var f in Filtros) portoes[f.Trecho]=f.Tipo;
        foreach (var e in Elevadas) foreach (var j in e.Meio()) suspensas[j]=e;
        void Ligar(MaquinaMina m)
        {
            saidas.Add(m.PortaSaida);
            foreach (var p in m.Entradas)
            {
                if (!entradas.TryGetValue(p,out var lista)) entradas[p]=lista=[];
                lista.Add(m);
            }
        }
        Ligar(Moinho);
        foreach (var m in Maquinas) if (m.Galpao==0) Ligar(m);
        foreach (var l in Lavouras) saidas.Add(l.Porta);
        foreach (var g in Galpoes) { chegadas[g.Entrada]=g; saidas.Add(g.Saida); }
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
        else
        {
            foreach (var (p,lista) in entradas) if (tipo is not {} t || lista.Exists(m=>m.Limite(t)>0)) Marcar(new(p,false),0);
            foreach (var (p,g) in chegadas) if (tipo is not {} t || g.Aceita(Dentro(g),t)) Marcar(new(p,false),0);
            if (tipo is not {} comida || Mesa.Serve(comida)) Marcar(new(Mesa.Porta,false),0);
            if (tipo is not {} bem || Feira.Vende(bem)) Marcar(new(Feira.Porta,false),0);
        }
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

    // Parte da luz que as torres receberam no último passo, de 0 a 1. Cheia até o primeiro passo da partida aberta.
    [JsonIgnore] public double Luz { get; private set; } = 1;

    // A sobra é a energia que a grade jogaria fora neste passo. As torres de cultivo só usam essa parte.
    internal void Avancar(Fazenda f,double passo,double sobra,bool chuva)
    {
        double rapido=passo*f.Bolsa.Ritmo;
        int torres=Maquinas.Count(static m=>m.Tipo==Extrator.Torre && m.Produzindo);
        Luz=Math.Min(1,sobra/(passo*MaquinaMina.EnergiaDaTorre*Math.Max(1,torres)));
        foreach (var m in Maquinas) m.Avancar(m.Tipo==Extrator.Torre ? passo*Luz : rapido);
        Moinho.Avancar(rapido);
        foreach (var g in Galpoes) g.Avancar(Dentro(g),rapido);
        foreach (var l in Lavouras) l.Avancar(passo,chuva);
        // As esteiras industriais andam um metro por segundo, sempre em segundos inteiros.
        if ((long)Math.Round(f.Tempo/passo)%(long)Math.Round(1/passo)!=0) return;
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
        // Quem parou na porta do galpão, da mesa ou da feira vai para o inventário, e a fila atrás dele volta a andar.
        do while (pendentes.RemoveAll(v=>Mover(v,f))>0) { }
        while (pendentes.RemoveAll(v=>Sobrar(v,f))>0);
        foreach (var v in pendentes) v.Parada=true;
        if (Moinho.Saida>0 && Embarcar(Moinho.PortaSaida,Moinho.Produto.Tipo)) Moinho.Saida--;
        foreach (var m in Maquinas)
            if (m.Galpao==0 && m.Saida>0 && Embarcar(m.PortaSaida,m.Produto.Tipo)) m.Saida--;
        foreach (var g in Galpoes)
            if (g.ProximaSaida(Dentro(g),t=>TemRota(g.Saida,t)) is {} tipo && Embarcar(g.Saida,tipo)) g.Embarcar(tipo);
        foreach (var l in Lavouras)
            if (l.Saida>0 && Embarcar(l.Porta,Insumo.Trigo)) l.Saida--;
    }

    // Um item só sai da porta quando existe um destino que o aceite.
    bool Embarcar(Junta porta,Insumo tipo)
    {
        if (Volumes.Count>=LimiteVolumes || !TemRota(porta,tipo) || !ocupadas.Add(new(porta,false))) return false;
        Volumes.Add(new(tipo) { Posicao=porta,Anterior=porta });
        return true;
    }

    bool Mover(Volume v,Fazenda f)
    {
        var p=v.Posicao;
        if (!v.Alto && (p==Doca ? f.Bolsa.Guardar(v.Tipo,1) : Entregar(p,v.Tipo,f)))
        {
            ocupadas.Remove(new(p,false));
            Volumes.Remove(v);
            return true;
        }
        // As máquinas têm preferência. A bancada recebe a sobra.
        return Seguir(v,Rota(v.Tipo,false)) || Seguir(v,Rota(v.Tipo,true));
    }

    bool Entregar(Junta p,Insumo tipo,Fazenda f)
    {
        if (entradas.TryGetValue(p,out var lista)) foreach (var m in lista) if (m.Receber(tipo)) return true;
        if (chegadas.TryGetValue(p,out var g) && g.Receber(Dentro(g),tipo)) return true;
        return p==Mesa.Porta && f.Mesa.Receber(tipo) || p==Feira.Porta && f.Feira.Receber(tipo);
    }

    // Uma linha mista travaria no primeiro item sem lugar. Estas três portas guardam a sobra na bancada.
    bool Sobrar(Volume v,Fazenda f)
    {
        var p=v.Posicao;
        bool aceita=chegadas.TryGetValue(p,out var g) && g.Aceita(Dentro(g),v.Tipo) || p==Mesa.Porta && Mesa.Serve(v.Tipo) || p==Feira.Porta && Feira.Vende(v.Tipo);
        if (v.Alto || !aceita || !f.Bolsa.Guardar(v.Tipo,1)) return false;
        ocupadas.Remove(new(p,false));
        Volumes.Remove(v);
        return true;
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
            !saidas.Contains(v.Posicao)) && bolsa.Guardar(v.Tipo,1));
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
            m.Segunda=tipo==Extrator.Forno && bolsa.FundirVidro;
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
