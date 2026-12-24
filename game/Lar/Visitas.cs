using Godot;
using static Godot.Mathf;

namespace Gearberry;

// Atalhos do passeio e as áreas que mudam o painel de recursos.
public partial class Passeio
{
    // Em qual galpão o jogador está, contando a calçada da porta. Zero fora deles.
    public int NoGalpao => RedeAtiva?.Industria.Galpoes.Find(g=>g.Planta.Tem(pos.X,pos.Y,3.6f))?.Id ?? 0;
    // Da porteira para fora.
    public bool NaFeira => Integrado && pos.Y>Campo.Sul;
    public bool VistaMina => (MaquinaProxima>0 && ObraProxima==0 && !VistaCultivo || new Rect2(-15.4f,7.9f,7.6f,9).HasPoint(pos)) && !NaBancada && AlvoColeta==null;
    public bool VistaCultivo => Foco is Alvo.Moinho or Alvo.Lavoura or Alvo.Mesa ||
        RedeAtiva?.Industria.PorId(MaquinaProxima)?.Tipo is Extrator.Torre or Extrator.Silo or Extrator.Padaria;

    public void IrAoCampo()
    {
        pos=new(-19.8f,7.1f);
        giro=Pi/2;
        inclinacao=-.21f;
        Chegar();
    }

    (Vector2,float,float) VisitaEstufa()
    {
        if (RedeAtiva is { } f && f.Linha.Modulos.Count>0)
        {
            var terreno=f.Linha.Local(f.Linha.Modulos.Count-1);
            var modelo=SetorCultivo.Transformar(terreno);
            // Percorrer a partir da porta impede que J atravesse a parede da vizinha.
            var visita=new Vector2(terreno.X,terreno.Z);
            for(int passo=1;passo<=45;passo++)
            {
                var p=modelo*(Vector3.Back*(passo*.1f));
                if(!Livre(new(p.X,p.Z))) break;
                visita=new(p.X,p.Z);
            }
            return (visita,terreno.Giro*Pi/2,-.09f);
        }
        return (new(-19.8f,7.1f),Pi/2,-.21f);
    }

    (Vector2,float,float) VisitaMina() =>
        (Livre(MiranteMina) ? MiranteMina : new(-11.6f,12.2f),Pi,-.045f);

    // De frente para o anexo da farinha. Com alguma coisa ali, a vista do atalho 2.
    (Vector2,float,float) VisitaMoinho() =>
        Livre(new(-18.4f,-7)) ? (new(-18.4f,-7),-Pi/2,-.1f) : (new(-9,8.4f),.35f,.09f);

    // Na calçada, de frente para a porta. Com alguma coisa ali, no corredor do galpão.
    public void IrAoGalpao(Galpao g,bool dentro=false)
    {
        var modelo=SetorCultivo.Transformar(g.Local);
        foreach (float z in dentro ? [-.6f] : new[]{-8.4f,-7,-.6f})
        {
            var p=modelo*new Vector3(0,0,z);
            if (!Livre(pos=new(p.X,p.Z))) continue;
            break;
        }
        giro=g.Local.Giro*Pi/2+Pi;
        inclinacao=dentro ? -.3f : -.06f;
        Chegar();
        if (RedeAtiva!=null) AtualizarColeta(RedeAtiva,false);
    }
}
