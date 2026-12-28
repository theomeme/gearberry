using Godot;
using static Godot.Mathf;

namespace Gearberry;

// A página de enfeites das obras: colocar, mover, guardar e fazer filas de pedras ou de cercas.
// Mira, prévia e barra de fichas são as mesmas das outras páginas, em Posicionamento.cs.
public sealed partial class DemoSolar
{
    // Até onde cada modelo sobe, na ordem de Enfeite. O cursor alcança o corpo, e não só o chão dele.
    static readonly float[] alturas=[.1f,.9f,1,.9f,2.7f,2.5f,1.6f,1.9f];
    // Primeira peça da fila e quantas ela já tem, enquanto o botão estiver apertado.
    (Adorno Primeira,int Pecas)? fila;
    Vector2 percorrido;
    // Onde o cursor apertou um enfeite para levá-lo a outro lugar.
    Vector2? levantado;

    // O enfeite que a peça das obras representa.
    static Enfeite? Adereco(Peca p) => p<Peca.Pedras ? null : (Enfeite)(p-Peca.Pedras);
    static Peca De(Enfeite tipo) => Peca.Pedras+(int)tipo;
    static bool EmFila(Enfeite tipo) => tipo is Enfeite.Pedras or Enfeite.Cerca;

    // O último enfeite comprado ou usado. Sem nenhum dele no estoque, o primeiro que houver.
    Peca EnfeiteNaMao()
    {
        var d=Fazenda.Decoracao;
        var ultimo=ultimas[Pagina(Peca.Pedras)];
        if (d.Quantidade(Adereco(ultimo)!.Value)>0) return ultimo;
        foreach (var tipo in Decoracao.Catalogo) if (d.Quantidade(tipo)>0) return De(tipo);
        return ultimo;
    }

    Esboco EsbocarEnfeite(Enfeite tipo)
    {
        var a=new Adorno(tipo,AlvoObra());
        return new(a.Local,null,Fazenda.PodeEnfeitar(a) ?? ForaDaVista(a.Local) ?? exterior.Obstaculo(a));
    }

    // Descer a mira encontra primeiro o que está mais perto da câmera, como nas construções.
    Adorno? EnfeiteMirado()
    {
        var d=Fazenda.Decoracao;
        if (d.Postos.Count==0) return null;
        if (!vista.Ativa)
        {
            var p=Apontado();
            return d.Em(p.X,p.Y);
        }
        for (float h=2.75f;h>=0;h-=.25f)
        {
            float altura=h;
            var q=vista.Chao(cursor,v=>Campo.Altura(v.X,v.Y)+altura);
            if (d.Em(q.X,q.Y) is {} a && alturas[(int)a.Tipo]>=h) return a;
        }
        return null;
    }

    // Um clique coloca. Em cima de um enfeite, tira-o do lugar e o deixa na mão. Arrastar leva direto ao lugar novo.
    void PressionarEnfeite(Enfeite tipo)
    {
        duracaoAviso=0;
        var e=EsbocarEnfeite(tipo);
        if (e.Erro!=null && EnfeiteMirado() is {} posto)
        {
            Fazenda.Recolher(posto);
            sons.Agir(Mistura.Pegar);
            Escolher(De(posto.Tipo));
            rotacao=posto.Local.Giro;
            levantado=Apontado();
            AtualizarObra();
            return;
        }
        if (!Colocar(tipo,e) || !EmFila(tipo) || !previa.Visible) return;
        fila=(new(tipo,e.Lugar),1);
        percorrido=Apontado();
    }

    void SoltarEnfeite(Enfeite tipo)
    {
        fila=null;
        if (levantado is not {} de) return;
        levantado=null;
        // Sem arrastar, o enfeite continua na mão até o próximo clique.
        if (!Arrastado(de)) return;
        var e=EsbocarEnfeite(tipo);
        if (e.Erro==null) Colocar(tipo,e);
        else { sons.Sinal(Mistura.Recusa); AtualizarObra(); }
    }

    bool Arrastado(Vector2 de) => Apontado().DistanceTo(de)>=.75f;

    bool Colocar(Enfeite tipo,Esboco e)
    {
        if ((e.Erro ?? Fazenda.Enfeitar(new(tipo,e.Lugar)))!=null) { sons.Sinal(Mistura.Recusa); AtualizarObra(); return false; }
        // Os grandes soam como uma obra, no lugar deles. Os pequenos saem da mão do jogador.
        if (tipo>=Enfeite.Arco) sons.Agir(Mistura.Construir,vista.Ativa ? new(e.Lugar.X,1,e.Lugar.Z) : null);
        else sons.Agir(Mistura.Colocar);
        exterior.AtualizarColeta(Fazenda,vista.Ativa);
        if (vista.Ativa || Fazenda.Decoracao.Quantidade(tipo)>0) { AtualizarObra(); return true; }
        // A pé, a prévia fica aberta enquanto houver outro igual para colocar.
        GuardarPrevia();
        Avisar($"{Nome(tipo)} no lugar.   •   N   Colocar outro enfeite",5);
        return true;
    }

    // Completa o caminho que o cursor fez desde o último quadro. A cerca não sai da linha da primeira peça.
    void SeguirFila()
    {
        if (fila is not var (primeira,pecas)) return;
        var ate=Apontado();
        bool cerca=primeira.Tipo==Enfeite.Cerca;
        if (cerca && primeira.Local.Giro%2==0) ate.Y=primeira.Local.Z;
        else if (cerca) ate.X=primeira.Local.X;
        int passos=CeilToInt(percorrido.DistanceTo(ate)/.25f), antes=pecas;
        for (int i=1;i<=passos;i++)
        {
            var q=percorrido.Lerp(ate,i/(float)passos);
            // Cada pedra gira um quarto em relação à anterior, para a trilha não repetir o mesmo desenho.
            var a=new Adorno(primeira.Tipo,new(Round(q.X*2)/2,Round(q.Y*2)/2,cerca ? primeira.Local.Giro : (primeira.Local.Giro+pecas)%4));
            if (Fazenda.PodeEnfeitar(a)==null && exterior.Obstaculo(a)==null && Fazenda.Enfeitar(a)==null) pecas++;
        }
        percorrido=ate;
        fila=(primeira,pecas);
        if (pecas>antes) sons.Agir(Mistura.Colocar);
    }

    void Guardar(Adorno posto)
    {
        var erro=Fazenda.Recolher(posto);
        sons.Agir(erro==null ? Mistura.Pegar : Mistura.Recusa);
        exterior.AtualizarColeta(Fazenda,vista.Ativa);
        AtualizarInterface();
        if (vista.Ativa) Avisar(erro ?? $"{Nome(posto.Tipo)} de volta ao estoque.");
    }

    // O que a faixa de dica diz sobre o enfeite na mão ou sob o cursor.
    string DicaDoEnfeite(Enfeite tipo,Esboco e)
    {
        int tem=Fazenda.Decoracao.Quantidade(tipo);
        if (fila is var (_,pecas)) return $"{Nome(tipo)}: {pecas} na fila e {tem} no estoque.   •   Solte para terminar";
        if (e.Erro!=null && EnfeiteMirado() is {} posto) return $"{Nome(posto.Tipo)}   •   Clique para mover   •   Del   Guardar no estoque";
        if (tem==0) return $"{Nome(tipo)}: {Adorno.Preco(tipo)} créditos na loja da feira.   •   O   Ir à loja";
        if (e.Erro==null && levantado is {} de && Arrastado(de)) return $"{Nome(tipo)}   •   Solte para deixar aqui";
        return e.Erro ?? $"{Nome(tipo)}: {tem} no estoque.   •   "+(EmFila(tipo) ? "Clique para colocar ou arraste para fazer uma fila" : "Clique para colocar")+"   •   R   Girar   •   O   Loja";
    }
}
