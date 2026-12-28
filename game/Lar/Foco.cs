using Godot;

namespace Gearberry;

public partial class Passeio
{
    public enum Alvo { Nenhum, Poco, Estufa, Celeiro, Torre, Distribuidor, Modulo, Bancada, Fonte, Extrator, Mina, Bebedouro, Mochi, Mesa, Galpao, Lavoura, Moinho, Feira, Loja }
    public Alvo Foco { get; private set; }
    public Vector3 Ancora { get; private set; }
    public int Modulo { get; private set; } = -1;
    public int MochiProximo { get; private set; } = -1;
    // Lugar do balcão da feira.
    public int LugarProximo { get; private set; } = -1;
    // Galpão ou campo na mira.
    public int ObraProxima { get; private set; }
    public bool NaBancada => Foco == Alvo.Bancada;
    public bool NaEstufa => Foco == Alvo.Estufa;
    public bool NoPoco => Foco == Alvo.Poco;
    public bool NoCeleiro => Foco == Alvo.Celeiro;
    public bool NaTorre => Foco == Alvo.Torre;
    public bool NoDistribuidor => Foco == Alvo.Distribuidor;

    // O passeio usa obstáculos em XZ. Projetamos os pontos de uso sem criar corpos físicos duplicados.
    public void Mirar(Fazenda fazenda, bool grade)
    {
        Foco=Alvo.Nenhum;
        Modulo=MochiProximo=LugarProximo=-1;
        ExtratorProximo=null;
        MaquinaProxima=ObraProxima=0;
        AlvoColeta=null;
        if (grade || !Integrado) return;
        float melhor=float.PositiveInfinity;
        var frente=new Vector2(-Mathf.Sin(giro),-Mathf.Cos(giro));
        var inversa=camera.Transform.AffineInverse();
        var area=camera.GetViewport().GetVisibleRect();
        int indice=-1;
        void Candidato(Alvo tipo, Vector2 ponto, float raio, float altura, int id=-1)
        {
            float distancia=pos.DistanceSquaredTo(ponto);
            if (distancia>raio*raio || (ponto-pos).Dot(frente)<=0) return;
            var alvo=new Vector3(ponto.X,altura,ponto.Y);
            var local=inversa*alvo;
            if (local.Z>=-.08f || !area.HasPoint(camera.UnprojectPosition(alvo))) return;
            float erro=(local.X*local.X+local.Y*local.Y)/(local.Z*local.Z);
            float custo=erro+.07f*distancia;
            if (custo>=melhor) return;
            melhor=custo;
            Foco=tipo;
            Ancora=alvo;
            indice=id;
        }

        if (Dentro)
        {
            Candidato(Alvo.Bebedouro,new(SalaDosPets.LugarDaAgua.X,SalaDosPets.LugarDaAgua.Z),2.7f,SalaDosPets.LugarDaAgua.Y);
            Candidato(Alvo.Mesa,new(MesaDosMochis.Lugar.X,MesaDosMochis.Lugar.Z),2.1f,MesaDosMochis.Lugar.Y);
            for(int i=0;i<Companhia.Length;i++) Candidato(Alvo.Mochi,Companhia[i],2.3f,Alturas[i],i);
            if (Foco==Alvo.Mochi) MochiProximo=indice;
            return;
        }
        Candidato(Alvo.Poco,new(HortaSolar.Motor.X,HortaSolar.Motor.Z),2.8f,1.14f);
        Candidato(Alvo.Poco,new(HortaSolar.Poco.X,HortaSolar.Poco.Z),2.8f,1.45f);
        Candidato(Alvo.Estufa,new(Estufa.X,Estufa.Z+1),3.55f,1.42f);
        Candidato(Alvo.Estufa,new(Estufa.X,Estufa.Z-.85f),2.35f,1.18f);
        Candidato(Alvo.Torre,Terminal.Local,3.15f,1.42f);
        Candidato(Alvo.Celeiro,new(15.4f,-1.45f),5,1.35f);
        if (fazenda.Horta.Etapa==MontagemRural.Completa)
            Candidato(Alvo.Distribuidor,new(11.42f,-11.1f),3.65f,1.26f);
        Candidato(Alvo.Bancada,LocalBancada,2.26f,1.02f);
        foreach(var posto in postos)
            Candidato(Alvo.Extrator,posto.Centro,2.6f,1.15f+Campo.Altura(posto.Centro.X,posto.Centro.Y),(int)posto.Tipo);
        foreach(var m in fazenda.Industria.Maquinas)
            Candidato(Alvo.Mina,new(m.Local.X,m.Local.Z),m.Armazena || m.Tipo==Extrator.Torre ? 3.6f : 2.9f,1.15f+Campo.Altura(m.Local.X,m.Local.Z),m.Id);
        foreach(var g in fazenda.Industria.Galpoes)
        {
            if (!g.Planta.Tem(pos.X,pos.Y,3)) continue;
            var predio=SetorCultivo.Transformar(g.Local);
            foreach (int balcao in new[]{Galpao.Chegada,Galpao.Pronto})
            {
                var (x,z)=Galpao.Lugar(balcao);
                var p=predio*new Vector3(x,0,z);
                Candidato(Alvo.Galpao,new(p.X,p.Z),2.7f,.95f,g.Id);
            }
        }
        foreach(var l in fazenda.Industria.Lavouras)
            Candidato(Alvo.Lavoura,Cacamba(l),2.8f,.95f,l.Id);
        Candidato(Alvo.Moinho,new(-15.4f,-7),3.1f,1.15f);
        if (NaFeira)
        {
            // A entrega serve a todos. A ficha mostra quem espera, ou um lugar vago quando não há ninguém.
            var feira=fazenda.Feira;
            bool alguem=feira.Fregueses.Exists(static c=>c.NoBalcao);
            for(int i=0;i<Feira.Balcao;i++)
                if (alguem ? feira.Fregueses.Exists(c=>c.Lugar==i && c.NoBalcao) : feira.Aberta ? i<feira.Lugares : i==1)
                    Candidato(Alvo.Feira,new(Barraca.Balcao(i).X,Barraca.Balcao(i).Z),4,Barraca.Balcao(i).Y,i);
            Candidato(Alvo.Loja,new(BalcaoDaLoja.X,BalcaoDaLoja.Z),4,BalcaoDaLoja.Y);
        }
        Candidato(Alvo.Mesa,new(MesaDosMochis.Portinhola.X,MesaDosMochis.Portinhola.Z),2.6f,MesaDosMochis.Portinhola.Y);
        for(int i=0;i<fontes.Count;i++)
            Candidato(Alvo.Fonte,fontes[i].Centro,2.26f,fontes[i].Tipo==Insumo.Pedra ? 1.04f : 1.36f,i);
        for(int i=0;i<fazenda.Linha.Modulos.Count;i++)
        {
            var terreno=fazenda.Linha.Local(i);
            if (pos.DistanceSquaredTo(new(terreno.X,terreno.Z))>25) continue;
            var modelo=SetorCultivo.Transformar(terreno);
            var frenteEstufa=modelo*Vector3.Back;
            var fundo=modelo*(Vector3.Forward*.85f);
            Candidato(Alvo.Modulo,new(frenteEstufa.X,frenteEstufa.Z),3.55f,1.42f,i);
            Candidato(Alvo.Modulo,new(fundo.X,fundo.Z),2.35f,1.18f,i);
        }
        // A fundação é mais baixa que a bancada pronta. Preservar a mesma área de uso.
        if (NaBancada && !fazenda.Bolsa.Construida)
        {
            var baseMesa=Ancora with { Y=.26f };
            if (area.HasPoint(camera.UnprojectPosition(baseMesa))) Ancora=baseMesa;
        }
        if (Foco==Alvo.Modulo) Modulo=indice;
        if (Foco==Alvo.Feira) LugarProximo=indice;
        if (Foco==Alvo.Fonte) AlvoColeta=fontes[indice];
        if (Foco==Alvo.Mina) MaquinaProxima=indice;
        if (Foco is Alvo.Galpao or Alvo.Lavoura) ObraProxima=indice;
        if (Foco==Alvo.Extrator) ExtratorProximo=(Extrator)indice;
    }
}
