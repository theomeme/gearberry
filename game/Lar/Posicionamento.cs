using Godot;
using System.Collections.Generic;
using static Godot.Mathf;

namespace Gearberry;

public partial class Passeio
{
    public void IrAoCampo()
    {
        pos=new(-19.8f,7.1f);
        giro=Pi/2;
        inclinacao=-.21f;
        Olhar();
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

    public string? Obstaculo(Terreno t)
    {
        var centro=new Vector2(t.X,t.Z);
        var area=new Rect2(centro-Vector2.One*2.45f,Vector2.One*4.9f);
        if (area.HasPoint(pos)) return "Afaste a prévia do personagem.";
        foreach (var b in blocos)
            if (area.Intersects(b)) return "Espaço ocupado por uma estrutura.";
        foreach (var (p,r) in circulos)
            if (area.Grow(r).HasPoint(p)) return "Há uma árvore, rocha ou equipamento.";
        if (area.Intersects(new Rect2(-7,-12,18.5f,12)) ||
            area.Intersects(new Rect2(10.5f,-12.5f,10,12.5f)) ||
            area.Intersects(new Rect2(-10.6f,-27,21.2f,15)) ||
            area.Intersects(new Rect2(-20.5f,4.4f,36.5f,2)) ||
            area.HasPoint(new(-19.8f,7.1f)) || area.HasPoint(new(0,11.6f)) ||
            area.Intersects(Patio) || area.HasPoint(MiranteMina) ||
            area.HasPoint(new(-15.9f,7.13f)) || area.HasPoint(new(4,13.8f)))
            return "Área reservada para passagem ou produção.";
        for(int x=-1;x<=1;x++)
            for(int z=-1;z<=1;z++)
            {
                float a=t.X+2.35f*x, b=t.Z+2.35f*z;
                if(Campo.Lago(a,b)<1.15f || Abs(Campo.Altura(a,b))>.055f) return "Escolha um terreno plano e seco.";
            }
        return null;
    }
}

public sealed partial class DemoSolar
{
    readonly Node3D previa=new() { Name="PreviaEstufa",Visible=false };
    readonly Panel obra=new();
    readonly Label gradeObra=new();
    readonly Label situacaoObra=new() { Name="Situacao" }, custoObra=new(), controleObra=new();
    readonly StandardMaterial3D contorno=new() { ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded };
    readonly StandardMaterial3D vidroObra=new() { ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
        Transparency=BaseMaterial3D.TransparencyEnum.Alpha };
    bool emSerie, encaixe=true;
    int rotacao;
    float ajusteDistancia;
    readonly Node3D previaEstufa=new() { Name="Estufa" };
    readonly Dictionary<Extrator,Node3D> previasMina=new();
    // Sem máquina escolhida, a obra é uma estufa.
    Extrator? modelo;
    Extrator ultima=Extrator.Perfuratriz;

    void MontarObra()
    {
        exterior.AddChild(previa);
        previa.AddChild(previaEstufa);
        var original=exterior.GetNode<Node3D>("Estufa");
        foreach(MeshInstance3D parte in original.FindChildren("*","MeshInstance3D",true,false))
        {
            bool vidro=parte.MaterialOverride is StandardMaterial3D material &&
                material.Transparency==BaseMaterial3D.TransparencyEnum.Alpha;
            previaEstufa.AddChild(new MeshInstance3D { Mesh=parte.Mesh,Transform=parte.Transform,
                MaterialOverride=vidro ? vidroObra : contorno, CastShadow=GeometryInstance3D.ShadowCastingSetting.Off });
        }
        void Marca(Vector3 p,Vector3 tam,float giro=0)
        {
            var m=new MeshInstance3D { Mesh=new BoxMesh { Size=tam }, Position=p,MaterialOverride=contorno };
            m.RotateY(giro);
            previaEstufa.AddChild(m);
        }
        foreach(int lado in new[]{-1,1})
        {
            Marca(new(2*lado,.09f,0),new(.08f,.08f,4.1f));
            Marca(new(0,.09f,2*lado),new(4.1f,.08f,.08f));
            Marca(new(.24f*lado,.12f,2.48f),new(.13f,.06f,.75f),lado*.76f);
        }
        previaEstufa.AddChild(new MeshInstance3D { Position=SetorCultivo.Tanque+Vector3.Up*.9f,
            Mesh=new CylinderMesh { TopRadius=.34f,BottomRadius=.34f,Height=1.8f },MaterialOverride=contorno });
        Marca(new(0,.12f,2.76f),new(.14f,.06f,1.1f));
        var porta=HortaSolar.Placa(previaEstufa,new(0,2.32f,2.15f));
        porta.Text="ENTRADA";
        porta.PixelSize=.003f;
        Painel(obra,"Posicionamento",884,108);
        Texto(obra,situacaoObra,18,7,620,33,21);
        Texto(obra,gradeObra,643,9,221,29,16,Verde,HorizontalAlignment.Right);
        Texto(obra,custoObra,18,40,846,26,16,Claro);
        Texto(obra,controleObra,18,70,850,26,15,Ouro,texto:"1–5   Modelo     R   Girar     Roda   Distância     J   Ir ao local     Clique / E   Confirmar     Esc   Cancelar");
        obra.Hide();
    }

    void Trocar(Extrator? tipo)
    {
        modelo=tipo;
        if (tipo is {} t)
        {
            ultima=t;
            if (!previasMina.ContainsKey(t))
            {
                previasMina[t]=exterior.PreviaMina(previa,t,vidroObra);
                Marcar(previasMina[t],contorno);
            }
        }
        previaEstufa.Visible=tipo==null;
        foreach (var (qual,no) in previasMina) no.Visible=qual==tipo;
    }

    static void Marcar(Node3D pai,Material material)
    {
        // Contorno da base, para conferir o espaço ocupado.
        void Linha(Vector3 p,Vector3 tam) => pai.AddChild(new MeshInstance3D { Mesh=new BoxMesh { Size=tam },Position=p,MaterialOverride=material });
        foreach (int s in new[]{-1,1})
        {
            Linha(new(0,.34f,s*.83f),new(2.56f,.07f,.07f));
            Linha(new(s*1.25f,.34f,0),new(.07f,.07f,1.7f));
        }
    }

    void Planejar(bool serie=false) => Planejar(serie || !exterior.VistaMina ? null : ultima,serie);

    void Planejar(Extrator? tipo,bool serie=false)
    {
        bool bancada=mochila.Visible;
        if (bancada) AbrirBolsa(false);
        if (torre.Visible) ExibirTorre(false);
        camada.Show();
        if (bancada || exterior.Dentro) IrAoLocal(tipo);
        Trocar(tipo);
        previa.Visible=obra.Visible=true;
        emSerie=serie;
        ajusteDistancia=0;
        rotacao=DeFrente();
        duracaoAviso=0;
        AtualizarInterface();
        AtualizarObra();
    }

    // A porta da estufa e as portas da máquina começam voltadas para o jogador.
    int DeFrente() => PosMod(RoundToInt(exterior.OlharExterior.Rotation.Y/(Pi/2))+(modelo==null ? 0 : 2),4);

    void IrAoLocal(Extrator? tipo)
    {
        if (tipo==null) exterior.IrAoCampo(); else exterior.Ir(16);
    }

    public bool CancelarObra()
    {
        if (!previa.Visible) return false;
        previa.Visible=obra.Visible=false;
        exterior.Mirar(Fazenda,false);
        AtualizarInterface();
        return true;
    }

    Terreno AlvoObra()
    {
        var cam=exterior.OlharExterior;
        Vector3 frente=-cam.Basis.Z;
        float d=frente.Y<-.01f ? -cam.Position.Y/frente.Y : 10;
        var p=cam.Position+frente*Clamp(d+ajusteDistancia,3.5f,12);
        if (modelo!=null) return new(Round(p.X),Round(p.Z),rotacao);
        return encaixe ? new(Round(p.X*4)/4,Round(p.Z*4)/4,rotacao) : new(p.X,p.Z,rotacao);
    }

    string? Motivo(Terreno t)
    {
        if ((modelo is {} tipo ? Fazenda.PodeMontar(tipo,t) : Fazenda.PodeExpandir(t)) is {} erro) return erro;
        var cam=exterior.OlharExterior;
        var centro=new Vector3(t.X,1.2f,t.Z);
        if (exterior.Dentro || cam.IsPositionBehind(centro) ||
            !cam.GetViewport().GetVisibleRect().HasPoint(cam.UnprojectPosition(centro)))
            return "Olhe para o terreno ou use J para ir ao campo.";
        return modelo is {} maquina ? exterior.ObstaculoMina(maquina,t) : exterior.Obstaculo(t);
    }

    void AtualizarObra()
    {
        var t=AlvoObra();
        previa.Transform=SetorCultivo.Transformar(t).Translated(Vector3.Up*(modelo==null ? 0 : Campo.Altura(t.X,t.Z)));
        var erro=Motivo(t);
        var cor=new Color(erro==null ? "70ef9d" : "ff705d");
        contorno.AlbedoColor=cor;
        vidroObra.AlbedoColor=new Color(cor,modelo==null ? .23f : .42f);
        gradeObra.Text=modelo!=null ? "Encaixe de 1 m" : encaixe ? "X   Encaixe de 25 cm" : "X   Movimento livre";
        situacaoObra.Text=erro ?? (modelo is {} m ? $"Terreno livre   ·   Construir {m.ToString().ToLowerInvariant()}" : emSerie ? "Terreno livre   ·   Construção em série" : "Terreno livre   ·   Construir estufa");
        situacaoObra.AddThemeColorOverride("font_color",cor);
        var b=Fazenda.Bolsa;
        if (modelo is {} tipo)
        {
            var custo=Inventario.Projeto(tipo).Instalacao.Entradas;
            string estoque="";
            foreach (var item in custo) estoque+=(estoque=="" ? "" : " e ")+$"{b.Quantidade(item.Tipo)} {Nome(item.Tipo,b.Quantidade(item.Tipo))}";
            custoObra.Text=$"{tipo}   •   {rotacao*90}°      Custo   {Lista(custo)}       Estoque   {estoque}";
            return;
        }
        custoObra.Text=$"Estufa   •   {rotacao*90}°      Custo   4 tábuas + 3 pedras       Estoque   {b.Quantidade(Insumo.Tabua)} tábuas e {b.Quantidade(Insumo.Pedra)} pedras";
    }

    void ConfirmarObra()
    {
        var t=AlvoObra();
        if (Motivo(t)!=null || (modelo is {} tipo ? Fazenda.Montar(tipo,t) : Fazenda.Expandir(t))!=null) { AtualizarObra(); return; }
        sons.Clicar();
        if(modelo!=null)
        {
            var nova=Fazenda.Industria.Maquinas[^1];
            exterior.AtualizarColeta(Fazenda,false);
            CancelarObra();
            Avisar($"{nova.Tipo} {nova.Id} no lugar.   L   Ligar esteiras     E   Carregar à mão     N   Construir outra",5);
            return;
        }
        if(emSerie && Possiveis>0) { AtualizarObra(); return; }
        CancelarObra();
        Avisar($"Estufa {Fazenda.Linha.Total} construída.   P   Tubos     V   Esteiras     J   Visitar");
    }

    bool TeclaObra(Key tecla)
    {
        switch(tecla)
        {
            case Key.X: encaixe=!encaixe; break;
            case Key.R: rotacao=(rotacao+1)%4; break;
            case Key.J: IrAoLocal(modelo); ajusteDistancia=0; rotacao=modelo==null ? 1 : DeFrente(); break;
            case >= Key.Key1 and <= Key.Key5:
                bool antes=modelo==null;
                Trocar(tecla==Key.Key1 ? null : (Extrator)(tecla-Key.Key2)+(int)Extrator.Perfuratriz);
                emSerie=false;
                if (antes!=(modelo==null)) rotacao=DeFrente();
                break;
            case Key.E: case Key.Enter: ConfirmarObra(); return true;
            case Key.N: CancelarObra(); return true;
            case Key.Escape: return false;
            default: return true;
        }
        AtualizarObra();
        return true;
    }
}
