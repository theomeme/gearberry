using Godot;
using System.Collections.Generic;
using System.Linq;
using static Godot.Mathf;

namespace Gearberry;

// Camada das esteiras da indústria. Aqui o traçado tem sentido e respeita obstáculos no chão.
public sealed partial class MapaTubos
{
    // O que uma esteira pode ligar: máquinas de fora, galpões, campos, o moinho e a mesa.
    readonly record struct Posto(string Nome,Area Planta,Junta[] Entradas,Junta? Saida,Insumo[] Produtos);
    readonly List<Posto> postos=new();
    System.Predicate<Junta> passa=null!;
    readonly Dictionary<Junta,bool> livres=new();
    readonly HashSet<Junta> entradas=new(), saidas=new();
    readonly List<(Junta de,Junta para)> cadeia=new();
    readonly Stack<Industria.Copia> copias=new();
    // Pontes da cadeia atual, no sentido em que foram desenhadas.
    readonly List<(Junta de,Junta para)> pontes=new();
    Junta comeco;
    bool elevando;
    string aviso="";
    static readonly Color verde=new("5fdcb8");
    static readonly Dictionary<Insumo,Color> cores=new()
    {
        [Insumo.Minerio]=new("e07a3a"), [Insumo.Areia]=new("f0d08a"), [Insumo.Ferro]=new("d5dde2"),
        [Insumo.Vidro]=new("9fe3e6"), [Insumo.Componente]=new("ffb732"), [Insumo.Morango]=new("ee4a40"),
        [Insumo.Trigo]=new("dda63a"), [Insumo.Farinha]=new("fbf3df"), [Insumo.Pao]=new("bb7434"), [Insumo.Torta]=new("e36a88")
    };

    void PrepararMina()
    {
        livres.Clear();
        entradas.Clear();
        saidas.Clear();
        cadeia.Clear();
        copias.Clear();
        pontes.Clear();
        elevando=false;
        aviso="";
        postos.Clear();
        if(!Mina) return;
        MarcarObstaculos();
        ListarPostos();
        entradas.Add(Industria.Doca);
        foreach(var p in postos)
        {
            if(p.Saida is {} s) saidas.Add(s);
            entradas.UnionWith(p.Entradas);
        }
        terminais.UnionWith(entradas);
        terminais.UnionWith(saidas);
    }

    void ListarPostos()
    {
        var rede=fazenda.Industria;
        foreach(var m in rede.Maquinas)
            if(m.Galpao==0) postos.Add(new($"{DemoSolar.Nome(m.Tipo)} {m.Id}",m.Planta,m.Entradas,m.PortaSaida,[m.Produto.Tipo]));
        // A ordem é a mesma das placas dos galpões.
        for(int i=0;i<rede.Galpoes.Count;i++)
        {
            var g=rede.Galpoes[i];
            postos.Add(new($"Galpão {i+1}",g.Planta,[g.Entrada],g.Saida,[..rede.Dentro(g).OfType<MaquinaMina>().Select(m=>m.Produto.Tipo).Distinct()]));
        }
        foreach(var l in rede.Lavouras) postos.Add(new("Campo de trigo",l.Planta,[],l.Porta,[Insumo.Trigo]));
        // O moinho, a mesa e a feira sempre aceitam esteiras. Eles só contam no resumo e no enquadramento quando há o que levar.
        bool trigo=rede.Lavouras.Count>0 || rede.Moinho.Saida>0;
        postos.Add(new("Moinho",Area.Em(-13,-5,2.4f,2.4f),rede.Moinho.Entradas,rede.Moinho.PortaSaida,trigo ? [Insumo.Farinha] : []));
        postos.Add(new("Mesa dos Mochis",Area.Em(3,-1.1f,1.5f,.9f),[Mesa.Porta],null,[]));
        postos.Add(new("Feira",Area.Em(-4.3f,22,1.2f,2.4f),[Feira.Porta],null,[]));
    }

    // Cantos das construções que a câmera precisa mostrar.
    IEnumerable<Junta> EmUso()
    {
        bool lanche=fazenda.Industria.Maquinas.Exists(static m=>m.Tipo is Extrator.Torre or Extrator.Padaria);
        foreach(var p in postos)
        {
            if(p.Nome=="Moinho" ? p.Produtos.Length==0 : p.Saida==null && !lanche) continue;
            yield return new(FloorToInt(p.Planta.X0),FloorToInt(p.Planta.Z0));
            yield return new(CeilToInt(p.Planta.X1),CeilToInt(p.Planta.Z1));
            foreach(var e in p.Entradas) yield return e;
            if(p.Saida is {} s) yield return s;
        }
    }

    // O terreno mostra os metros que o traçado precisa contornar.
    void MarcarObstaculos()
    {
        var metros=new byte[187*48];
        for(int x=-164;x<=22;x++)
            for(int z=-29;z<=18;z++)
                if(!Aberta(new(x,z))) metros[(z+29)*187+x+164]=255;
        linhas.SetShaderParameter("ocupado",ImageTexture.CreateFromImage(Image.CreateFromData(187,48,false,Image.Format.R8,metros)));
    }

    bool Aberta(Junta j)
    {
        if(!livres.TryGetValue(j,out bool livre)) livres[j]=livre=passa(j);
        return livre;
    }

    bool Bloqueado(Junta de,Junta para) => !Aberta(de) || Industria.Passos(de,para,vertical).Exists(p=>!Aberta(p.para));

    void CliqueMina(Junta p)
    {
        var rede=fazenda.Industria;
        aviso="";
        if(inicio is not {} de)
        {
            if(!Aberta(p)) { Recusar("Há algo neste lugar. Comece em uma porta ou em terreno livre."); return; }
            soar(Mistura.Toque);
            inicio=comeco=p;
            cadeia.Clear();
            pontes.Clear();
            return;
        }
        if(p==de) { inicio=null; soar(Mistura.Toque); return; }
        if(Bloqueado(de,p)) { Recusar(elevando ? "A esteira elevada precisa de terreno livre embaixo." :
            "Há algo no caminho.   R   Inverte a curva. Você também pode marcar mais curvas."); return; }
        var antes=rede.Copiar();
        if(elevando)
        {
            if(rede.Elevar(de,p) is {} erro) { Recusar(erro); return; }
            pontes.Add((de,p));
            elevando=false;
        }
        else
        {
            rede.Editar(RedeCampo.Tracar(de,p,vertical));
            cadeia.AddRange(Industria.Passos(de,p,vertical));
        }
        copias.Push(antes);
        soar(Mistura.LigarEsteira);
        // Vale desenhar em qualquer ordem: o trecho sempre sai de uma saída e chega a uma entrada.
        // Da entrada à saída da mesma máquina, a linha está apenas passando por ela.
        var origem=comeco;
        bool mesma=postos.Exists(o=>o.Saida==p && System.Array.IndexOf(o.Entradas,origem)>=0);
        bool contrario=!mesma && (entradas.Contains(origem) && !saidas.Contains(origem) && !entradas.Contains(p) ||
            saidas.Contains(p) && !entradas.Contains(p) && !saidas.Contains(origem));
        rede.Orientar(contrario ? cadeia.Select(t=>(t.para,t.de)) : cadeia);
        foreach(var (a,b) in pontes) rede.Elevar(contrario ? b : a,contrario ? a : b);
        inicio=terminais.Contains(p) ? null : p;
    }

    void RemoverMina()
    {
        if(PonteSobMouse() is {} ponte)
        {
            copias.Push(fazenda.Industria.Copiar());
            fazenda.Industria.Baixar(ponte);
            soar(Mistura.Desmontar);
            Recolher();
            return;
        }
        if(SobMouse() is not {} cano) return;
        copias.Push(fazenda.Industria.Copiar());
        fazenda.Industria.Editar(Rede.Trecho(cano,terminais),true);
        soar(Mistura.Desmontar);
        Recolher();
    }

    // No cruzamento, a ponte está por cima e responde primeiro.
    Elevada? PonteSobMouse()
    {
        foreach(var e in fazenda.Industria.Elevadas)
        {
            Vector2 a=new(e.De.X,e.De.Z), b=new(e.Para.X,e.Para.Z);
            var v=(b-a).Normalized();
            var q=Geometry2D.GetClosestPointToSegment(mouse,NoAlto(a+v*.6f),NoAlto(b-v*.6f));
            if(mouse.DistanceTo(q)<Min(12,Escala*.5f)) return e;
        }
        return null;
    }

    Vector2 NoAlto(Vector2 p) => vista.Tela(new(p.X,Cota(p)+EsteirasMina.Subida,p.Y));

    void Separar()
    {
        if(!fazenda.Pesquisa.Tem(Descoberta.Separador)) { Recusar("Descubra o separador na torre com U para escolher o que passa em cada esteira."); return; }
        if(SobMouse() is not {} cano)
        {
            if(ferramenta==Ferramenta.Separar) Recusar("Aponte para um trecho de esteira no chão.");
            else Escolher(Ferramenta.Separar);
            return;
        }
        var rede=fazenda.Industria;
        // Só o que a fazenda já produz entra na volta.
        var itens=rede.Circulam();
        if(itens.Count==0) { Recusar("Construa uma máquina ou um campo antes de separar itens."); return; }
        copias.Push(rede.Copiar());
        int atual=rede.Filtrado(cano) is {} t ? itens.IndexOf(t) : -1;
        Insumo? novo=atual+1<itens.Count ? itens[atual+1] : null;
        rede.Filtrar(cano,novo);
        soar(Mistura.Separador);
        aviso=novo is {} n ? $"Separador: aqui só passa {DemoSolar.Nome(n)}, e na bifurcação esse item sempre vem por aqui.   C   Próximo item" : "Separador removido. O trecho aceita qualquer item.";
    }

    void AlternarPonte()
    {
        if(!fazenda.Pesquisa.Tem(Descoberta.EsteiraElevada)) { Recusar("Descubra a esteira elevada na torre com U para cruzar linhas."); return; }
        soar(Mistura.Aba);
        elevando=!elevando;
        ferramenta=Ferramenta.Tracar;
    }

    void Recolher()
    {
        int n=fazenda.RecolherVolumes();
        aviso=n==0 ? "" : n==1 ? "1 item voltou ao inventário." : $"{n} itens voltaram ao inventário.";
    }

    void DesfazerMina()
    {
        if(!copias.TryPop(out var copia)) return;
        fazenda.Industria.Repor(copia);
        Recolher();
    }

    string AjudaMina() => ferramenta==Ferramenta.Separar ? "Clique em um trecho no chão para escolher o item que passa por ele.   •   Botão direito volta a traçar" : elevando ?
        inicio!=null ? $"Marque a descida em linha reta, de {Elevada.Minimo} a {Elevada.Maximo} metros.   •   Botão direito solta a ponta" :
        "Clique onde a esteira sobe e depois onde ela desce." : inicio!=null ?
        "Marque as curvas e termine em uma entrada, na bancada ou em outra esteira.   •   Botão direito solta a ponta" :
        "Ligue uma saída S a uma entrada E. O que sobrar pode ir à bancada.   •   Botão direito remove o trecho";

    void ResumirMina()
    {
        var rede=fazenda.Industria;
        int comSaida=postos.Count(p=>p.Produtos.Length>0), comDestino=postos.Count(p=>p.Saida is {} s && System.Array.Exists(p.Produtos,t=>rede.TemRota(s,t)));
        resumo.Text=$"{comDestino}/{comSaida} saídas com destino   •   {rede.Canos.Count+rede.Elevadas.Sum(e=>e.Extensao())} metros\n"+
            $"{rede.Volumes.Count} itens na linha"+(rede.Parados>0 ? $"   •   {rede.Parados} na fila" : "");
    }

    void DesenharSentidos()
    {
        var rede=fazenda.Industria;
        foreach(var c in rede.Canos)
        {
            var para=rede.Destino(c);
            Vector2 a=Tela(para==c.A ? c.B : c.A), b=Tela(para);
            Seta((a+b)/2,(b-a).Normalized());
        }
        foreach(var (cano,tipo) in rede.Filtros)
        {
            var p=(Tela(cano.A)+Tela(cano.B))/2;
            float r=Clamp(Escala*.3f,5,11);
            DrawRect(new Rect2(p-Vector2.One*(r+2),Vector2.One*(r+2)*2),fundo);
            DrawRect(new Rect2(p-Vector2.One*r,Vector2.One*r*2),cores[tipo]);
            DrawRect(new Rect2(p-Vector2.One*r,Vector2.One*r*2),texto,false,2);
        }
        foreach(var e in rede.Elevadas) Ponte(e.De,e.Para,rede.Distancia(e.Para)>=0 ? Ativa : seco);
    }

    // A linha sobe no primeiro metro e desce no último, como a esteira construída.
    void Ponte(Junta de,Junta para,Color cor)
    {
        Vector2 a=new(de.X,de.Z), b=new(para.X,para.Z), v=(b-a).Normalized();
        Vector2[] partes=[Tela(a),NoAlto(a+v),NoAlto(b-v),Tela(b)];
        float l=Clamp(Escala*.24f,2.5f,8);
        DrawPolyline(partes,texto,l+5,true);
        DrawPolyline(partes,fundo,l+2,true);
        DrawPolyline(partes,cor,l,true);
        var sentido=(partes[2]-partes[1]).Normalized();
        for(float t=1.5f;t<a.DistanceTo(b)-1;t+=2) Seta(NoAlto(a+v*t),sentido);
    }

    void DesenharPortas()
    {
        float r=Clamp(Escala*.36f,6,12);
        foreach(var p in postos)
        {
            foreach(var e in p.Entradas) Marco(Tela(e),r,verde,"E",13);
            if(p.Saida is {} s) Marco(Tela(s),r,ouro,"S",13);
        }
        Nomear(r+2);
    }

    // O nome vai para o lado da construção em que não cobre portas nem outros nomes. Em caso de empate, fica embaixo.
    void Nomear(float raio)
    {
        var cheios=terminais.Select(j=>new Rect2(Tela(j)-Vector2.One*raio,Vector2.One*raio*2)).ToList();
        foreach(var (nome,planta,_,_,_) in postos)
        {
            // De longe, só as construções grandes continuam com nome.
            if(Escala*Max(planta.Largura,planta.Fundura)<30) continue;
            var tam=fonte.GetStringSize(nome,fontSize:14);
            float x0=(planta.X0+planta.X1)/2, z0=(planta.Z0+planta.Z1)/2;
            Vector2 Lado(float x,float z) => vista.Tela(new(x0+x*planta.Largura/2,Campo.Altura(x0,z0)+.2f,z0+z*planta.Fundura/2));
            var area=new[]{(0,1),(0,-1),(1,0),(-1,0)}.Select(d=>
            {
                var borda=Lado(d.Item1,d.Item2);
                var fora=(borda-Lado(0,0)).Normalized();
                return new Rect2(borda+new Vector2(fora.X*(tam.X/2+5),fora.Y*11)-tam/2,tam);
            }).MinBy(a=>cheios.Sum(c=>c.Intersection(a).Area)-a.Position.Y*.01f);
            Rotulo(area.GetCenter(),nome,texto,14);
            cheios.Add(area);
        }
    }
}
