using Godot;
using System.Collections.Generic;
using System.Linq;
using static Godot.Mathf;

namespace Gearberry;

// Camada das esteiras da mina. Aqui o traçado tem sentido e respeita obstáculos no chão.
public sealed partial class MapaTubos
{
    System.Func<Junta,bool> passa=null!;
    readonly Dictionary<Junta,bool> livres=new();
    readonly HashSet<Junta> entradas=new(), saidas=new();
    readonly List<(Junta de,Junta para)> cadeia=new();
    readonly Stack<(HashSet<Cano>,HashSet<Cano>)> copias=new();
    string aviso="";
    static readonly Color verde=new("5fdcb8");
    static readonly Dictionary<Insumo,Color> cores=new()
    {
        [Insumo.Minerio]=new("e07a3a"), [Insumo.Areia]=new("f0d08a"), [Insumo.Ferro]=new("d5dde2"),
        [Insumo.Vidro]=new("9fe3e6"), [Insumo.Componente]=new("ffb732")
    };

    void PrepararMina()
    {
        livres.Clear();
        entradas.Clear();
        saidas.Clear();
        cadeia.Clear();
        copias.Clear();
        aviso="";
        if(!Mina) return;
        entradas.Add(Industria.Doca);
        foreach(var m in fazenda.Industria.Maquinas)
        {
            saidas.Add(m.PortaSaida);
            entradas.UnionWith(m.Entradas);
        }
        terminais.UnionWith(entradas);
        terminais.UnionWith(saidas);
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
            if(!Aberta(p)) { aviso="Há algo neste lugar. Comece em uma porta ou em terreno livre."; return; }
            inicio=p;
            cadeia.Clear();
            return;
        }
        if(p==de) { inicio=null; return; }
        if(Bloqueado(de,p)) { aviso="Há algo no caminho.   R   Inverte a curva. Você também pode marcar mais curvas."; return; }
        copias.Push(rede.Copiar());
        rede.Editar(RedeCampo.Tracar(de,p,vertical));
        cadeia.AddRange(Industria.Passos(de,p,vertical));
        // Vale desenhar em qualquer ordem: o trecho sempre sai de uma saída e chega a uma entrada.
        // Da entrada à saída da mesma máquina, a linha está apenas passando por ela.
        var origem=cadeia[0].de;
        bool mesma=rede.Maquinas.Exists(m=>m.PortaSaida==p && System.Array.IndexOf(m.Entradas,origem)>=0);
        bool contrario=!mesma && (entradas.Contains(origem) && !saidas.Contains(origem) && !entradas.Contains(p) ||
            saidas.Contains(p) && !entradas.Contains(p) && !saidas.Contains(origem));
        rede.Orientar(contrario ? cadeia.Select(t=>(t.para,t.de)) : cadeia);
        inicio=terminais.Contains(p) ? null : p;
    }

    void RemoverMina()
    {
        if(SobMouse() is not {} cano) return;
        copias.Push(fazenda.Industria.Copiar());
        fazenda.Industria.Editar(Rede.Trecho(cano,terminais),true);
        Recolher();
    }

    void Recolher()
    {
        int n=fazenda.RecolherVolumes();
        aviso=n==0 ? "" : n==1 ? "1 item voltou ao inventário." : $"{n} itens voltaram ao inventário.";
    }

    void ComandoMina(Key tecla)
    {
        switch(tecla)
        {
            case Key.R: vertical=!vertical; break;
            case Key.F: Enquadrar(); break;
            case Key.Z:
                inicio=null;
                if(copias.TryPop(out var copia)) { fazenda.Industria.Repor(copia); Recolher(); }
                break;
            case Key.Delete: case Key.Backspace:
                RemoverMina();
                inicio=null;
                break;
        }
        Atualizar();
    }

    void AjudarMina() => dica.Text=aviso!="" ? aviso : inicio!=null ?
        "Marque curvas e termine em uma entrada, na bancada ou em outra esteira.   R   Inverter curva    •    Botão direito   Soltar ponta" :
        "Ligue uma saída S a uma entrada E. A sobra segue para a bancada.    •    Botão direito   Remover trecho    •    Z   Desfazer";

    void ResumirMina()
    {
        var rede=fazenda.Industria;
        int ligadasMina=rede.Maquinas.Count(m=>rede.TemRota(m.PortaSaida,m.Produto.Tipo));
        resumo.Text=$"{ligadasMina}/{rede.Maquinas.Count} com destino    •    {rede.Volumes.Count} itens"+
            (rede.Parados>0 ? $", {rede.Parados} na fila" : "")+$"    •    {rede.Canos.Count} m";
    }

    void DesenharTerreno(Vector2 canto,Vector2 fim)
    {
        // Metros ocupados no chão. O traçado precisa contorná-los.
        for(int x=Max(-60,FloorToInt(canto.X));x<=Min(22,fim.X);x++)
            for(int z=Max(-29,FloorToInt(canto.Y));z<=Min(18,fim.Y);z++)
            {
                var j=new Junta(x,z);
                if(!Aberta(j)) DrawRect(new Rect2(Tela(j)-Vector2.One*escala*.42f,Vector2.One*escala*.84f),new Color("0d2a27"));
            }
        foreach(var m in fazenda.Industria.Maquinas)
        {
            var tam=new Vector2(m.MeiaLargura,m.MeiaFundura)*2*escala;
            var ret=new Rect2(Tela(new Vector2(m.Local.X,m.Local.Z))-tam/2,tam);
            DrawRect(ret,new Color("4a6a86"));
            DrawRect(ret,m.Produzindo ? Ativa : seco,false,2);
        }
    }

    void DesenharSentidos()
    {
        var rede=fazenda.Industria;
        foreach(var c in rede.Canos)
        {
            var para=rede.Destino(c);
            Vector2 a=Tela(para==c.A ? c.B : c.A), b=Tela(para), v=(b-a).Normalized(), p=(a+b)/2;
            var lado=v.Orthogonal()*Min(5,escala*.23f);
            Linha(p-lado-v*3,p+v*2,fundo,2);
            Linha(p+lado-v*3,p+v*2,fundo,2);
        }
        foreach(var v in rede.Volumes)
        {
            var de=v.Anterior==default ? v.Posicao : v.Anterior;
            var p=Tela(de).Lerp(Tela(v.Posicao),(float)Min(1,fazenda.Tempo%1+fazenda.Fracao));
            float r=Clamp(escala*.24f,3,7);
            DrawCircle(p,r+1.5f,fundo);
            DrawCircle(p,r,cores[v.Tipo]);
        }
    }

    void DesenharPortas()
    {
        float r=Clamp(escala*.4f,6,11);
        void Porta(Junta j,string letra,Color cor)
        {
            DrawCircle(Tela(j),r+2,fundo);
            DrawCircle(Tela(j),r,cor);
            if(escala>=12) Rotulo(Tela(j),letra,fundo,13);
        }
        foreach(var m in fazenda.Industria.Maquinas)
        {
            foreach(var e in m.Entradas) Porta(e,"E",verde);
            Porta(m.PortaSaida,"S",ouro);
            if(escala>=12) Rotulo(Tela(new Vector2(m.Local.X,m.Local.Z)),$"{m.Tipo} {m.Id}",texto,12);
        }
    }
}
