using Godot;
using System.Collections.Generic;
using static Godot.Mathf;
using static Gearberry.Oficina;

namespace Gearberry;

public sealed class Esteiras
{
    const float Altura = 2.24f;
    static readonly Vector3 Entrada = new(-15,Altura,4.84f), Curva = new(15.4f,Altura,4.84f),
        Porta = new(15.4f,Altura,-1.12f), Saida = new(11.42f,Altura,-1.12f),
        Divisor = new(11.42f,Altura,-11.1f);
    readonly Node3D estrutura, entrada, saida, despacho, coletora;
    readonly MultiMesh alimentadores;
    const float Eixo = -20, Desvio = 1.25f;
    readonly Label3D placa, coleta;
    readonly Node3D[] volumes = new Node3D[Celeiro.Capacidade];
    readonly Oficina f = new(simples:true);
    readonly Dictionary<string,PackedScene> modelos = new();
    readonly Dictionary<int,(int celula, Tipo tipo)> destinos = new();
    Node3D? ramais;

    Node3D Modelo(Node3D pai,string nome,Vector3 pos,Vector3 escala,float giro=0)
    {
        if (!modelos.TryGetValue(nome,out var cena))
            modelos[nome] = cena = GD.Load<PackedScene>($"res://Modelos/Factory/{nome}.glb");
        var m = cena.Instantiate<Node3D>();
        pai.AddChild(m);
        m.Position=pos;
        m.Rotation=new(0,giro,0);
        m.Scale=escala;
        return m;
    }

    void Trecho(Node3D pai,Vector3 a,Vector3 b)
    {
        int n = CeilToInt(a.DistanceTo(b)/2.15f);
        for (int i=0;i<n;i++)
            Modelo(pai,"conveyor-long-sides",a.Lerp(b,(i+.5f)/n),
                new(a.DistanceTo(b)/(2*n),.55f,.68f),Abs(b.Z-a.Z)>.1f ? Pi/2 : 0);
    }

    Node3D Caixa(Node3D pai)
    {
        var caixa = Grupo(pai,"Broto");
        Modelo(caixa,"box-small",default,Vector3.One*.86f);
        f.Elipsoide(caixa,new(0,.5f,0),new(.38f,.32f,.38f),"ff9825");
        foreach (int s in new[]{-1,1})
            f.Elipsoide(caixa,new(s*.11f,.68f,0),new(.27f,.12f,.12f),"8bce39").RotateZ(.49f*s);
        return caixa;
    }

    public Esteiras(Node3D pai)
    {
        estrutura=Grupo(pai,"Logistica");
        entrada=Grupo(estrutura,"Coleta");
        saida=Grupo(estrutura,"Distribuidor");
        coletora=Grupo(entrada,"Fileiras");
        Trecho(coletora,new(Eixo,Altura,Entrada.Z),Entrada);
        Trecho(coletora,new(Eixo,Altura,10.25f),new(Eixo,Altura,-23.95f));
        // As fileiras usam a mesma malha importada, sem uma cena Godot por módulo.
        var trecho=Modelo(coletora,"conveyor-long-sides",default,Vector3.One);
        var modelo=trecho as MeshInstance3D ?? (MeshInstance3D)trecho.FindChild("*",true,false);
        alimentadores=new MultiMesh { TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,
            Mesh=modelo.Mesh, InstanceCount=Logistica.Maximo-1, VisibleInstanceCount=0 };
        trecho.QueueFree();
        coletora.AddChild(new MultiMeshInstance3D { Multimesh=alimentadores });
        for (int i=0;i<Logistica.Maximo-1;i++)
        {
            var p=SetorCultivo.Centro(i);
            float largura=i<10 ? Eixo-p.X : 3.6f;
            alimentadores.SetInstanceTransform(i,new(Basis.FromScale(new(largura/2,.55f,.6f)),
                new(p.X+largura/2,Altura,p.Z+Desvio)));
        }
        Trecho(entrada,Entrada+Vector3.Forward*1.65f,Entrada);
        Trecho(entrada,Entrada,Curva);
        Trecho(entrada,Curva,Porta);
        Trecho(saida,Porta,Saida);
        Trecho(saida,Saida,Divisor);
        Modelo(saida,"conveyor-stripe-junction-t",Divisor,new(1,.55f,1));
        Modelo(saida,"machine-window",Divisor+Vector3.Down*1.56f,new(1.05f,1.21f,.9f));
        f.Caixa(saida,Divisor+Vector3.Down*1.9f,new(1.28f,.68f,1.32f),"226458");
        placa=HortaSolar.Placa(saida,Divisor+Vector3.Up*1.1f);
        coleta=HortaSolar.Placa(entrada,new(-11.5f,3.34f,4.84f));
        foreach(float x in new[]{-13.7f,-9f,-5.25f,-1.65f,1.65f,5.25f,9f,15.4f})
        {
            f.Caixa(entrada,new(x,Altura/2,4.84f),new(.11f,Altura,.11f),"276558");
            f.Caixa(entrada,new(x,Altura-.09f,4.84f),new(.22f,.18f,.7f),"e59938");
        }
        for (int i=0;i<volumes.Length;i++) volumes[i]=Caixa(entrada);
        despacho=Caixa(saida);
    }

    static Vector3 Ponto(Vector3 a,Vector3 b,Vector3 c,float t)
    {
        float ab=a.DistanceTo(b), bc=b.DistanceTo(c);
        float d=Clamp(t,0,1)*(ab+bc);
        return d<=ab ? a.Lerp(b,d/ab) : b.Lerp(c,(d-ab)/bc);
    }

    static Vector3 Ramal(Maquina m)
    {
        var p=QuintalSolar.Pos(m.Celula);
        return new(Divisor.X,Altura,p.Z);
    }

    void AtualizarRamos(Fazenda fazenda)
    {
        int total=0;
        bool mudou=false;
        foreach (var m in fazenda.Maquinas)
        {
            if (m.Tipo is not (Tipo.Cozinha or Tipo.Oficina)) continue;
            total++;
            if (!destinos.TryGetValue(m.Id,out var dados) || dados!=(m.Celula,m.Tipo)) mudou=true;
        }
        if (!mudou && destinos.Count==total) return;
        ramais?.QueueFree();
        ramais=Grupo(saida,"Ramais");
        destinos.Clear();

        // Um tronco comum e apenas uma esteira por linha ocupada da grade.
        var linhas=new Dictionary<int,Vector3>();
        float fundo=Divisor.Z;
        foreach (var m in fazenda.Maquinas)
        {
            if (m.Tipo is not (Tipo.Cozinha or Tipo.Oficina)) continue;
            destinos[m.Id]=(m.Celula,m.Tipo);
            var fim=QuintalSolar.Pos(m.Celula) with { Y=Altura };
            int linha=m.Celula/Fazenda.Colunas;
            if (!linhas.TryGetValue(linha,out var atual) || fim.X<atual.X) linhas[linha]=fim;
            fundo=Min(fundo,fim.Z);
            f.Cilindro(ramais,fim+Vector3.Down*.42f,.38f,.84f,m.Tipo==Tipo.Cozinha ? "227e69" : "d57834");
            HortaSolar.Placa(ramais,fim+Vector3.Up*.93f).Text=$"↓  {m.Tipo}  #{m.Id}";
        }
        Trecho(ramais,Divisor,Divisor with { Z=fundo });
        foreach (var fim in linhas.Values) Trecho(ramais,Divisor with { Z=fim.Z },fim);
    }

    public void Atualizar(Fazenda fazenda,bool grade)
    {
        var h=fazenda.Horta;
        var b=fazenda.Celeiro;
        var fila=fazenda.Linha.EmTransito;
        estrutura.Visible=!grade && h.Etapa==MontagemRural.Completa;
        if (!estrutura.Visible) return;
        entrada.Visible=h.EnviarRede || fila.Count>0;


        coletora.Visible=fazenda.Linha.Modulos.Count>0;
        alimentadores.VisibleInstanceCount=fazenda.Linha.Modulos.Count;
        AtualizarRamos(fazenda);
        coleta.Text=$"→  CELEIRO   ·   {fila.Count} em trânsito";
        for (int i=0;i<volumes.Length;i++)
        {
            volumes[i].Visible=i<fila.Count;
            if (i>=fila.Count) continue;
            var carga=fila[i];
            float t=(float)((fazenda.Tempo+fazenda.Fracao-carga.Inicio)/Logistica.Viagem);
            Vector3 pos;
            if (carga.Origem>0 && t<.4f)
            {
                var inicio=SetorCultivo.Centro(carga.Origem-1)+new Vector3(0,Altura,Desvio);
                var meio=new Vector3(Eixo,Altura,Entrada.Z);
                pos=t<.32f ? Ponto(inicio,inicio with { X=Eixo },meio,t/.32f) : meio.Lerp(Entrada,(t-.32f)/.08f);
            }
            else if (t<.4f) pos=Entrada+Vector3.Forward*1.65f*(1-t/.4f);
            else pos=Ponto(Entrada,Curva,Porta,(t-.4f)/.6f);
            volumes[i].Position=pos+Vector3.Up*.16f;
        }
        var alvo=fazenda.PorId(b.Alvo);
        despacho.Visible=alvo!=null;
        bool bloqueio=b.Estoque>0 && alvo==null;
        placa.Modulate=new Color(bloqueio ? "ff8976" : "fff3c6");
        placa.Text=!b.Automatico ? "PAUSA   ·   Celeiro" : alvo!=null ? $"→  {alvo.Tipo} #{alvo.Id}" :
            bloqueio ? "SEM VAGA   ·   T  Torre" : "DISTRIBUIDOR";
        if (alvo==null) return;
        float u=(float)((b.Espera+(b.Automatico ? fazenda.Fracao : 0))/Celeiro.Intervalo);
        var fim=QuintalSolar.Pos(alvo.Celula) with { Y=Altura };
        var curva=Ramal(alvo);
        despacho.Position=(u<.4f ? Ponto(Porta,Saida,Divisor,u/.4f) :
            Ponto(Divisor with { X=curva.X },curva,fim,(u-.4f)/.6f))+Vector3.Up*.16f;
    }
}
