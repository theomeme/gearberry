using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace Gearberry;

// Na ordem das fichas da loja. A gravação usa estes números e nomes, então um enfeite novo entra no fim.
public enum Enfeite { Pedras, Cerca, Vaso, Banco, Lampiao, Arco, Chafariz, Estatua }

// Um enfeite no terreno. O lugar encaixa de meio em meio metro, para uma cerca começar onde a outra termina.
public readonly record struct Adorno(Enfeite Tipo,Terreno Local)
{
    // Meias medidas do chão ocupado e do corpo que ninguém atravessa. Todo enfeite é simétrico: o corpo vai de De
    // até Ate para os dois lados do meio, e um quarto de volta só troca a largura pela fundura. Os redondos usam o raio.
    readonly record struct Medida(int Preco,float Largura,float Fundura,float De=0,float Ate=0,float Corpo=0,float Raio=0,bool Alto=false);
    static readonly Medida[] medidas=
    [
        new(4,.5f,.5f),                                  // pedras, rentes ao chão
        new(6,.94f,.05f,Ate:1,Corpo:.05f),               // cerca de 2 m, que encosta na vizinha
        new(10,.4f,.4f,Raio:.36f),                       // vaso
        new(20,.85f,.4f,Ate:.8f,Corpo:.3f),              // banco
        new(25,.25f,.25f,Raio:.17f,Alto:true),           // lampião
        new(45,.94f,.3f,De:.78f,Ate:1,Corpo:.24f,Alto:true), // arco, com passagem entre os pés
        new(120,1.25f,1.25f,Raio:1.2f),                  // chafariz
        new(250,.6f,.6f,Ate:.5f,Corpo:.5f)               // estátua
    ];

    public static int Preco(Enfeite tipo) => medidas[(int)tipo].Preco;
    Medida Forma => medidas[(int)Tipo];
    // As pedras ficam embaixo dos pés, das esteiras e dos outros enfeites.
    [JsonIgnore] public bool EmPe => Tipo!=Enfeite.Pedras;
    // Chega à altura das esteiras da coleta.
    [JsonIgnore] public bool Alto => Forma.Alto;
    [JsonIgnore] public Area Planta => Local.Giro%2==0 ? Area.Em(Local.X,Local.Z,Forma.Largura,Forma.Fundura) : Area.Em(Local.X,Local.Z,Forma.Fundura,Forma.Largura);

    public bool Esbarra(float x,float z,float folga)
    {
        if (!EmPe) return false;
        var m=Forma;
        float dx=MathF.Abs(x-Local.X), dz=MathF.Abs(z-Local.Z);
        if (m.Raio>0) return dx*dx+dz*dz<(m.Raio+folga)*(m.Raio+folga);
        if (Local.Giro%2!=0) (dx,dz)=(dz,dx);
        return dx>m.De-folga && dx<m.Ate+folga && dz<m.Corpo+folga;
    }

    // Uma esteira precisa de meio metro a partir do corpo. Vale nos dois sentidos: para traçar e para enfeitar.
    public bool Barra(Junta j) => Esbarra(j.X,j.Z,.5f);
    // O mesmo meio metro, para as esteiras que passam por cima.
    [JsonIgnore] public Area Arredores => new(Planta.X0-.5f,Planta.Z0-.5f,Planta.X1+.5f,Planta.Z1+.5f);

    // As pedras só disputam lugar com outras pedras. Um centímetro perdoa a conta em ponto flutuante de duas peças encostadas.
    internal bool Conflito(Adorno outro) => EmPe==outro.EmPe && Planta.Cruza(outro.Planta,-.01f);

    internal bool Valido()
    {
        static bool Encaixa(float v) => v*2==MathF.Round(v*2);
        // Nada encosta na cerca da fazenda.
        return Enum.IsDefined(Tipo) && Local.Giro is >= 0 and < 4 && Encaixa(Local.X) && Encaixa(Local.Z) &&
            Planta is { X0: >= Terreno.LimiteOeste+.2f, X1: <= 21.8f, Z0: >= -28.8f, Z1: <= 17.8f };
    }
}

// O que veio da loja da feira: uma parte no estoque, outra no terreno. Nada aqui produz, gasta energia ou depende do tempo.
public sealed class Decoracao
{
    public const int Maximo=400;
    public static readonly Enfeite[] Catalogo=Enum.GetValues<Enfeite>();

    [JsonInclude] internal Dictionary<Enfeite,int> Estoque { get; private set; }=[];
    [JsonInclude] public List<Adorno> Postos { get; private set; }=[];
    // Só a cena usa, para saber quando redesenhar.
    [JsonIgnore] public int Revisao { get; private set; }

    public int Quantidade(Enfeite tipo) => Estoque.GetValueOrDefault(tipo);
    public int NoTerreno(Enfeite tipo) => Postos.Count(a=>a.Tipo==tipo);
    // O limite conta tudo o que foi comprado. Assim, recolher um enfeite sempre cabe no estoque.
    [JsonIgnore] public int Total => Postos.Count+Estoque.Values.Sum();

    // Por que o enfeite não cabe aqui, sem olhar as construções. Nulo quando o lugar serve.
    internal string? Espaco(Adorno novo) => !novo.Valido() ? "Fora dos limites da fazenda." :
        Postos.Exists(novo.Conflito) ? "Já há um enfeite neste lugar." : null;

    // Uma obra não divide o chão nem com as pedras, que atravessariam o piso dela.
    internal bool Ocupa(Area planta,params Junta[] portas) => Postos.Exists(a=>a.Planta.Cruza(planta) || Array.Exists(portas,a.Barra));

    // O enfeite sob o cursor. Quem está em pé responde antes das pedras embaixo dele.
    public Adorno? Em(float x,float z)
    {
        Adorno? achado=null;
        float menor=0;
        foreach (var a in Postos)
        {
            // Uma cerca tem 10 cm. A folga deixa o cursor alcançá-la.
            if (!a.Planta.Tem(x,z,a.EmPe ? .2f : 0)) continue;
            float d=(a.Local.X-x)*(a.Local.X-x)+(a.Local.Z-z)*(a.Local.Z-z)+(a.EmPe ? 0 : 100);
            if (achado==null || d<menor) (achado,menor)=(a,d);
        }
        return achado;
    }

    // Metros em que uma esteira baixa não passa.
    public HashSet<Junta> Barrados()
    {
        HashSet<Junta> metros=[];
        foreach (var a in Postos)
            for (int x=(int)MathF.Floor(a.Local.X)-1;x<=(int)MathF.Ceiling(a.Local.X)+1;x++)
                for (int z=(int)MathF.Floor(a.Local.Z)-1;z<=(int)MathF.Ceiling(a.Local.Z)+1;z++)
                    if (a.Barra(new(x,z))) metros.Add(new(x,z));
        return metros;
    }

    internal void Somar(Enfeite tipo,int n) => Estoque[tipo]=Quantidade(tipo)+n;

    internal void Por(Adorno a)
    {
        Somar(a.Tipo,-1);
        Postos.Add(a);
        Revisao++;
    }

    internal bool Tirar(Adorno a)
    {
        if (!Postos.Remove(a)) return false;
        Somar(a.Tipo,1);
        Revisao++;
        return true;
    }

    [JsonIgnore] internal bool Valida
    {
        get
        {
            if (Estoque==null || Postos==null || Postos.Count>Maximo) return false;
            if (!Estoque.All(e=>Enum.IsDefined(e.Key) && e.Value is >= 0 and <= Maximo) || Total>Maximo) return false;
            for (int i=0;i<Postos.Count;i++)
            {
                if (!Postos[i].Valido()) return false;
                for (int j=0;j<i;j++) if (Postos[i].Conflito(Postos[j])) return false;
            }
            return true;
        }
    }
}
