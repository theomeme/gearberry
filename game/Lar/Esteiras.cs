using Godot;
using System.Collections.Generic;
using static Godot.Mathf;
using static Gearberry.Oficina;

namespace Gearberry;

public sealed class Esteiras
{
    internal const float Altura = 2.24f;
    static readonly Vector3 Porta = new(15,Altura,-1), Saida = new(11.42f,Altura,-1),
        Divisor = new(11.42f,Altura,-11.1f);
    readonly Node3D estrutura, entrada, saida, despacho;
    readonly MultiMesh trechos, distribuidores, bases, isolados, suportes;
    RedeEsteiras? anterior;
    int revisao, estufas;
    readonly MultiMesh correias, rotores;
    readonly List<Vector3> centros=new();
    readonly ShaderMaterial movimento=new() { Shader=GD.Load<Shader>("res://Lar/Correia.gdshader") };
    readonly ShaderMaterial movimentoSaida=new() { Shader=GD.Load<Shader>("res://Lar/Correia.gdshader") };
    readonly Node3D rotorSaida;
    readonly MeshInstance3D[] avisos=new MeshInstance3D[Logistica.LimiteCargas];
    static readonly Vector3 Topo=new(0,.12f,0);
    static readonly BoxMesh Faixa=new() { Size=new(1,.12f,.71f) };
    readonly Label3D placa, coleta;
    readonly Node3D[] volumes = new Node3D[Logistica.LimiteCargas];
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
        if(n==0) return;
        var faixa=new MeshInstance3D { Mesh=Faixa,MaterialOverride=movimentoSaida,Position=(a+b)/2+Topo,
            Scale=new(a.DistanceTo(b),1,1),Rotation=new(0,Atan2(a.Z-b.Z,b.X-a.X),0) };
        pai.AddChild(faixa);
        for (int i=0;i<n;i++)
            Modelo(pai,"conveyor-long-sides",a.Lerp(b,(i+.5f)/n),
                new(a.DistanceTo(b)/(2*n),.55f,.68f),Abs(b.Z-a.Z)>.1f ? Pi/2 : 0);
    }

    Node3D Caixa(Node3D pai)
    {
        var caixa = Grupo(pai,"Broto");
        Modelo(caixa,"box-small",default,new(.98f,.65f,.98f));
        f.Elipsoide(caixa,new(0,.47f,0),new(.55f,.51f,.55f),"ff9128");
        foreach (int s in new[]{-1,1})
            f.Elipsoide(caixa,new(s*.13f,.76f,0),new(.38f,.16f,.22f),"80cb32").RotateZ(.49f*s);
        return caixa;
    }

    public Esteiras(Node3D pai)
    {
        estrutura=Grupo(pai,"Logistica");
        entrada=Grupo(estrutura,"Coleta");
        saida=Grupo(estrutura,"Distribuidor");
        MultiMesh Lote(string nome,Mesh malha,string? cor=null)
        {
            var lote=new MultiMesh { TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,Mesh=malha };
            var grupo=new MultiMeshInstance3D { Name=nome, Multimesh=lote };
            if(cor!=null) grupo.MaterialOverride=f.Material(cor);
            entrada.AddChild(grupo);
            return lote;
        }
        Mesh Malha(string nome)
        {
            var cena=Modelo(entrada,nome,default,Vector3.One);
            var modelo=cena as MeshInstance3D ?? (MeshInstance3D)cena.FindChildren("*","MeshInstance3D",true,false)[0];
            cena.QueueFree();
            return modelo.Mesh;
        }
        var reta=Malha("conveyor-long-sides");
        correias=Lote("Correias",Faixa);
        entrada.GetNode<MultiMeshInstance3D>("Correias").MaterialOverride=movimento;
        rotores=Lote("Rotores",new BoxMesh { Size=new(.94f,.09f,.17f) },"ffb732");
        trechos=Lote("Trechos",reta);
        isolados=Lote("SemRota",reta,"bb6346");
        distribuidores=Lote("Distribuidores",Malha("conveyor-stripe-junction-t"));
        suportes=Lote("Suportes",new BoxMesh(),"276558");
        bases=Lote("Bases",new BoxMesh(),"ec9f32");
        Trecho(saida,Porta,Saida);
        Trecho(saida,Saida,Divisor);
        Modelo(saida,"conveyor-stripe-junction-t",Divisor,new(1,.55f,1));
        Modelo(saida,"machine-window",Divisor+Vector3.Down*1.56f,new(1.05f,1.21f,.9f));
        f.Caixa(saida,Divisor+Vector3.Down*1.9f,new(1.28f,.68f,1.32f),"226458");
        rotorSaida=Grupo(saida,"Rotor",Divisor+Vector3.Up*.19f);
        for(int i=0;i<2;i++)
            f.Caixa(rotorSaida,default,new(.94f,.09f,.17f),"ffb732").RotateY(i*Pi/2);
        placa=HortaSolar.Placa(saida,Divisor+Vector3.Up*1.1f);
        // Ao lado da faixa. Quem olha da doca não perde o aviso atrás da esteira.
        coleta=HortaSolar.Placa(entrada,Porta+new Vector3(-2.15f,.7f,0));
        for(int i=0;i<volumes.Length;i++)
        {
            volumes[i]=Caixa(entrada);
            avisos[i]=f.Caixa(volumes[i],new(0,.025f,0),new(.73f,.085f,.77f),"lff582a");
        }
        despacho=Caixa(saida);
    }

    static Vector3 Local(Junta p) => new(p.X,Altura,p.Z);

    void MontarColeta(RedeEsteiras rede,Logistica linha)
    {
        anterior=rede;
        revisao=rede.Revisao;
        estufas=linha.Total;
        // A esteira passa sobre a estufa sem apoiar no canteiro nem fechar o corredor.
        bool SobreEstufa(Junta p)
        {
            if (Abs(p.X-HortaSolar.Estufa.X)<2.1f && Abs(p.Z-HortaSolar.Estufa.Z)<2.2f) return true;
            for (int i=0;i<linha.Modulos.Count;i++)
            {
                var local=SetorCultivo.Transformar(linha.Local(i)).AffineInverse()*new Vector3(p.X,0,p.Z);
                if (Abs(local.X)<2.1f && Abs(local.Z)<2.2f) return true;
            }
            return false;
        }
        centros.Clear();
        List<Transform3D> faixas=[];
        List<Transform3D> ativos=[], secos=[], juncoes=[], apoios=[], colunas=[];
        HashSet<Junta> pontos=[];
        foreach(var c in rede.Canos)
        {
            pontos.Add(c.A);
            pontos.Add(c.B);
            var centro=(Local(c.A)+Local(c.B))/2;
            var giro=new Basis(Vector3.Up,c.A.X==c.B.X ? Pi/2 : 0);
            var lote=rede.Distancia(c.A)<0 ? secos : ativos;
            if(lote==ativos)
            {
                var d=rede.Distancia(c.A)>rede.Distancia(c.B) ? c.B-c.A : c.A-c.B;
                faixas.Add(new(new Basis(Vector3.Up,Atan2(-d.Z,d.X)),centro+Topo));
            }
            lote.Add(new(giro*Basis.FromScale(new(.5f,.55f,.68f)),centro));
        }
        foreach(var p in pontos)
        {
            int grau=rede.Grau(p);
            var eixo=new Junta(1,0);
            bool reta=grau==2 && (rede.Canos.Contains(new(p,p+eixo))==rede.Canos.Contains(new(p-eixo,p)));
            var centro=Local(p);
            if(!reta || (p.X+p.Z)%6==0)
            {
                float altura=Altura-Campo.Altura(p.X,p.Z);
                if(altura>.1f && !SobreEstufa(p)) colunas.Add(new(Basis.FromScale(new(.12f,altura,.12f)),centro-Vector3.Up*altura/2));
            }
            if(reta) continue;
            apoios.Add(new(Basis.FromScale(new(.83f,.17f,.83f)),centro));
            if(grau<3) continue;
            var d=rede.Proxima(p)-p;
            if(rede.Distancia(p)>=0) centros.Add(centro+Vector3.Up*.19f);
            float angulo=d.X==0 ? Pi/2 : 0;
            juncoes.Add(new(new Basis(Vector3.Up,angulo)*Basis.FromScale(new(.9f,.55f,.9f)),centro+Vector3.Up*.04f));
            apoios.Add(new(Basis.FromScale(new(.92f,.18f,.92f)),centro-Vector3.Up*.12f));
        }
        static void Aplicar(MultiMesh m,List<Transform3D> lista)
        {
            m.InstanceCount=lista.Count;
            for(int i=0;i<lista.Count;i++) m.SetInstanceTransform(i,lista[i]);
        }
        Aplicar(correias,faixas);
        rotores.InstanceCount=centros.Count*2;
        Aplicar(trechos,ativos);
        Aplicar(isolados,secos);
        Aplicar(distribuidores,juncoes);
        Aplicar(bases,apoios);
        Aplicar(suportes,colunas);
    }

    void Animar(Fazenda fazenda)
    {
        double t=fazenda.Tempo+fazenda.Fracao;
        float fase=(float)(t*Logistica.MetrosPorSegundo%1);
        movimento.SetShaderParameter("deslocamento",fase);
        for(int j=0;j<centros.Count;j++)
            for(int i=0;i<2;i++)
                rotores.SetInstanceTransform(2*j+i,new(new Basis(Vector3.Up,(float)(t%2)*Pi+i*Pi/2),centros[j]));
        var b=fazenda.Celeiro;
        float saida=(float)((b.Espera+(b.Automatico && b.Alvo!=0 ? fazenda.Fracao : 0))*4/b.Intervalo);
        movimentoSaida.SetShaderParameter("deslocamento",saida);
        rotorSaida.Rotation=new(0,saida*Pi,0);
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

    // Na camada de água, as esteiras saem da frente e o mapa desenha só o caminho delas.
    public bool Oculta { get; set; }

    public void Atualizar(Fazenda fazenda,bool grade)
    {
        var h=fazenda.Horta;
        var b=fazenda.Celeiro;
        var fila=fazenda.Linha.EmTransito;
        estrutura.Visible=!grade && !Oculta && h.Etapa==MontagemRural.Completa;
        if (!estrutura.Visible) return;
        var rede=fazenda.Esteiras;
        entrada.Visible=rede.Canos.Count>0 || fila.Count>0;
        if(anterior!=rede || revisao!=rede.Revisao || estufas!=fazenda.Linha.Total) MontarColeta(rede,fazenda.Linha);
        AtualizarRamos(fazenda);
        Animar(fazenda);
        int paradas=fazenda.Linha.NaFila;
        coleta.Text=paradas>0 ? $"FILA   ·   {paradas} aguardando" : $"→  CELEIRO   ·   {fila.Count} na esteira";
        coleta.Modulate=new Color(paradas>0 ? "ff9975" : "fff3c6");
        for (int i=0;i<volumes.Length;i++)
        {
            volumes[i].Visible=i<fila.Count;
            if (i>=fila.Count) continue;
            var carga=fila[i];
            var atual=carga.Posicao ?? rede.Porta(fazenda.Linha,carga.Origem);
            var pos=Local(carga.Anterior ?? atual).Lerp(Local(atual),(float)fazenda.Fracao*Logistica.MetrosPorSegundo);
            volumes[i].Position=pos+Vector3.Up*.21f;
            avisos[i].Visible=carga.Parada || rede.Distancia(atual)<0;
        }
        var alvo=fazenda.PorId(b.Alvo);
        despacho.Visible=alvo!=null;
        bool bloqueio=b.Estoque>0 && alvo==null;
        placa.Modulate=new Color(bloqueio ? "ff8976" : "fff3c6");
        placa.Text=!b.Automatico ? "PAUSA   ·   Celeiro" : alvo!=null ? $"→  {alvo.Tipo} #{alvo.Id}" :
            bloqueio ? "SEM VAGA   ·   T  Torre" : "DISTRIBUIDOR";
        if (alvo==null) return;
        float u=(float)((b.Espera+(b.Automatico ? fazenda.Fracao : 0))/b.Intervalo);
        var fim=QuintalSolar.Pos(alvo.Celula) with { Y=Altura };
        var curva=Ramal(alvo);
        // A saída mantém a cadência da torre, com velocidade uniforme ao longo das curvas.
        float entradaX=Porta.DistanceTo(Saida), tronco=Saida.DistanceTo(curva), final=curva.DistanceTo(fim);
        float d=u*(entradaX+tronco+final);
        var local=d<entradaX ? Porta.MoveToward(Saida,d) : d<entradaX+tronco ?
            Saida.MoveToward(curva,d-entradaX) : curva.MoveToward(fim,d-entradaX-tronco);
        despacho.Position=local+Vector3.Up*.21f;
    }
}
