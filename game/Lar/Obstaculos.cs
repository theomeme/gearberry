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

    // Uma esteira baixa não atravessa construções, árvores, água nem estufas.
    // As construções são lidas uma vez, porque a camada consulta milhares de nós ao abrir.
    public System.Predicate<Junta> Passagem()
    {
        if (RedeAtiva is not {} f) return static _ => false;
        var obras=new List<Area>();
        foreach (var obra in f.Industria.Obras()) obras.Add(obra.Planta);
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
            // A grade já ficou de fora acima.
            bool Vago(float x,float z) => LivreCenario(p+new Vector2(x,z)) && (!vizinha || SetorCultivo.Livre(p+new Vector2(x,z),f.Linha));
            return !Reservado(p) && Vago(0,0) && Vago(.15f,0) && Vago(-.15f,0) && Vago(0,.15f) && Vago(0,-.15f);
        };
    }
}
