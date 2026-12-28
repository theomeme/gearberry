using Godot;
using System.Collections.Generic;
using static Godot.Mathf;

namespace Gearberry;

// O que o terreno permite: onde cabe uma obra e por onde passa uma esteira baixa.
// As distâncias entre construções ficam em Industria.cs e Energia.cs.
public partial class Passeio
{
    static readonly Rect2[] passagens = [new(-7,-12,18.5f,12),new(10.5f,-12.5f,10,12.5f),new(-10.6f,-27,21.2f,15),new(-20.5f,4.4f,36.5f,2)];
    // Onde os atalhos deixam o jogador.
    static readonly Vector2[] chegadas = [new(-19.8f,7.1f),new(0,11.6f),new(-15.9f,7.13f),new(4,13.8f),new(-4.5f,12.4f)];

    string? Chao(Area a,bool plano,float desnivel=.75f)
    {
        var area=new Rect2(a.X0,a.Z0,a.Largura,a.Fundura);
        if (Ocupado(area)) return "Espaço ocupado por uma estrutura.";
        foreach (var (p,r) in circulos) if (area.Grow(r).HasPoint(p)) return "Há uma árvore, rocha ou equipamento.";
        if (System.Array.Exists(passagens,r=>area.Intersects(r))) return "Área reservada para passagem ou produção.";
        foreach (var p in (Vector2[])[..chegadas,MiranteMina])
            if (area.Grow(.5f).HasPoint(p)) return "Deixe livre o ponto de chegada dos atalhos.";
        float baixo=float.PositiveInfinity, alto=float.NegativeInfinity;
        int n=CeilToInt(a.Largura/1.25f), m=CeilToInt(a.Fundura/1.25f);
        for (int i=0;i<=n;i++)
        for (int j=0;j<=m;j++)
        {
            float x=Lerp(a.X0,a.X1,i/(float)n), z=Lerp(a.Z0,a.Z1,j/(float)m), h=Campo.Altura(x,z);
            if (Campo.Lago(x,z)<1.15f) return "Escolha um terreno seco.";
            baixo=Min(baixo,h);
            alto=Max(alto,h);
        }
        if (plano && Max(alto,-baixo)>.055f) return "Escolha um terreno plano.";
        return alto-baixo>desnivel ? "Terreno inclinado demais." : null;
    }

    bool NoCaminho(Area a) => a.Tem(pos.X,pos.Y,.35f);
    const string Afaste = "Você está no lugar da obra. Afaste a prévia.";

    public string? Obstaculo(Terreno estufa)
    {
        var a=Area.Em(estufa.X,estufa.Z,2.45f,2.45f);
        return NoCaminho(a) ? Afaste : Chao(a,true) ??
            (new Rect2(a.X0,a.Z0,a.Largura,a.Fundura).Intersects(Patio) ? "Área reservada para passagem ou produção." : null);
    }

    // Uma máquina na vaga só precisa que ninguém esteja nela. O campo não prende quem está no meio dele.
    public string? Obstaculo(Obra obra,bool plano,bool vaga=false,bool campo=false)
    {
        if (!campo && NoCaminho(obra.Planta)) return Afaste;
        if (vaga) return null;
        // Numa construção alta, a mesma inclinação aparece mais.
        return Chao(obra.Planta,plano,obra.Alta ? .45f : .75f) ?? (System.Array.TrueForAll(obra.Portas,Passagem()) ? null : "Deixe livre a frente das portas.");
    }

    // Por onde se entra e sai: as duas portas da casa, a cerca do quintal, a estufa principal, o celeiro e a porteira da feira.
    static readonly Vector2[] soleiras = [new(0,0),new(0,.6f),new(0,1.2f),new(0,-12.2f),new(0,-12.8f),new(0,5.4f),new(0,5.9f),new(0,6.4f),
        new(-15.9f,5),new(-15.9f,5.6f),new(15.36f,-1.1f),new(0,16.5f),new(0,17.1f),new(0,17.7f)];

    // Um enfeite cabe onde as obras não cabem, como na trilha da casa. Ele só não cobre nem fecha o que já existe.
    public string? Obstaculo(Adorno a)
    {
        var p=a.Planta;
        var area=new Rect2(p.X0,p.Z0,p.Largura,p.Fundura);
        if (a.Esbarra(pos.X,pos.Y,.35f)) return "Você está no lugar do enfeite. Afaste a prévia.";
        if (System.Array.Exists(soleiras,s=>a.Esbarra(s.X,s.Y,.5f))) return "Deixe livre a passagem.";
        if (Ocupado(area) || area.Intersects(new(Estufa.X-2.3f,Estufa.Z-2.4f,4.6f,4.8f))) return "Espaço ocupado por uma estrutura.";
        foreach (var (c,r) in circulos) if (area.Grow(r).HasPoint(c)) return "Há uma árvore, rocha ou equipamento.";
        float baixo=float.PositiveInfinity, alto=float.NegativeInfinity;
        int n=CeilToInt(p.Largura/.4f), m=CeilToInt(p.Fundura/.4f);
        for (int i=0;i<=n;i++)
        for (int j=0;j<=m;j++)
        {
            var q=new Vector2(Lerp(p.X0,p.X1,i/(float)n),Lerp(p.Z0,p.Z1,j/(float)m));
            if (PlantaBaixa.Ocupa(q.X-PlantaBaixa.X,q.Y-PlantaBaixa.Z)) return "Os enfeites ficam do lado de fora da casa.";
            if (QuintalSolar.NaGrade(q.X,q.Y)) return "Este lugar é dos painéis solares.";
            if (Campo.Lago(q.X,q.Y)<1.15f) return "Escolha um terreno seco.";
            if (!LivreCenario(q)) return "Espaço ocupado por uma estrutura.";
            if (RedeAtiva is {} f && !SetorCultivo.Livre(q,f.Linha)) return "Muito perto de uma estufa.";
            float h=Campo.Altura(q.X,q.Y);
            baixo=Min(baixo,h);
            alto=Max(alto,h);
        }
        // Pedras e cercas acompanham a inclinação. O resto fica em pé, com pouca base enterrada.
        return alto-baixo>(a.Tipo is Enfeite.Pedras or Enfeite.Cerca ? 1.2f : .3f) ? "Terreno inclinado demais." : null;
    }

    // Uma esteira baixa não atravessa construções, enfeites, árvores, água nem estufas.
    // As construções são lidas uma vez, porque a camada consulta milhares de nós ao abrir.
    public System.Predicate<Junta> Passagem()
    {
        if (RedeAtiva is not {} f) return static _ => false;
        var obras=new List<Area>();
        foreach (var obra in f.Industria.Obras()) obras.Add(obra.Planta);
        var enfeites=f.Decoracao.Barrados();
        var estufas=new Vector2[f.Linha.Modulos.Count];
        for (int i=0;i<estufas.Length;i++) estufas[i]=new(f.Linha.Local(i).X,f.Linha.Local(i).Z);
        return j =>
        {
            if (!j.Valida()) return false;
            var p=new Vector2(j.X,j.Z);
            if (PlantaBaixa.Ocupa(p.X-PlantaBaixa.X,p.Y-PlantaBaixa.Z) || QuintalSolar.NaGrade(j.X,j.Z) || Campo.Lago(j.X,j.Z)<1.12f) return false;
            if (Abs(j.X-Estufa.X)<2.3f && Abs(j.Z-Estufa.Z)<2.4f) return false;
            bool vizinha=false;
            foreach (var e in estufas)
            {
                float dx=Abs(p.X-e.X), dz=Abs(p.Y-e.Y);
                if (dx<2.45f && dz<2.45f) return false;
                // O tanque passa da parede da estufa.
                vizinha|=dx<4 && dz<4;
            }
            foreach (var a in obras) if (a.Tem(j)) return false;
            if (enfeites.Contains(j)) return false;
            // A grade já ficou de fora acima.
            bool Vago(float x,float z) => LivreCenario(p+new Vector2(x,z)) && (!vizinha || SetorCultivo.Livre(p+new Vector2(x,z),f.Linha));
            return !Reservado(p) && Vago(0,0) && Vago(.15f,0) && Vago(-.15f,0) && Vago(0,.15f) && Vago(0,-.15f);
        };
    }
}
