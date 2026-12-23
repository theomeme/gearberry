using Godot;
using System.Collections.Generic;
using static Godot.Mathf;

namespace Gearberry;

public enum Camada { Agua, Coleta, Mina }

// O desenho usa o plano XZ da fazenda. As junções encaixam em metros inteiros.
public sealed partial class MapaTubos : Control
{
    Fazenda fazenda=null!;
    Font fonte=null!;
    Label dica=null!, resumo=null!;
    Vector2 centro, mouse;
    float escala;
    bool vertical, arrastando;
    Junta? inicio;
    readonly HashSet<Junta> terminais=new();
    readonly Stack<(List<Cano> trechos,bool apagar)> historico=new();
    static readonly Color agua=new("65dce3"), seco=new("ff9f79"), ouro=new("ffce77"), texto=new("fff3d2"), fundo=new("163c36");
    public Camada Camada { get; private set; }
    bool Esteiras => Camada==Camada.Coleta;
    bool Mina => Camada==Camada.Mina;
    RedeCampo Rede => Mina ? fazenda.Industria : Esteiras ? fazenda.Esteiras : fazenda.Tubos;
    Color Ativa => Camada!=Camada.Agua ? new Color("9ee49b") : agua;
    Vector2 Tela(Junta p) => Tela(new Vector2(p.X,p.Z));
    Vector2 Tela(Vector2 p) => Size/2+(p-centro)*escala;
    Vector2 Mundo(Vector2 p) => centro+(p-Size/2)/escala;

    public void Abrir(Fazenda f,Font letra,Label ajuda,Label estado,Camada camada,System.Func<Junta,bool> passagem)
    {
        fazenda=f;
        Camada=camada;
        passa=passagem;
        fonte=letra;
        dica=ajuda;
        resumo=estado;
        inicio=null;
        historico.Clear();
        arrastando=vertical=false;
        terminais.Clear();
        terminais.Add(Rede.Raiz);
        if(!Mina) for(int i=0;i<f.Linha.Total;i++) terminais.Add(Rede.Porta(f.Linha,i));
        PrepararMina();
        Enquadrar();
        mouse=GetLocalMousePosition();
        Atualizar();
    }

    void Enquadrar()
    {
        var min=Mina ? new Vector2(-19,5) : new(-29,-4);
        var max=Mina ? new Vector2(-3,18) : new(9,12);
        void Incluir(Junta j)
        {
            min=new(Min(min.X,j.X),Min(min.Y,j.Z));
            max=new(Max(max.X,j.X),Max(max.Y,j.Z));
        }
        foreach(var j in terminais) Incluir(j);
        foreach(var c in Rede.Canos) { Incluir(c.A); Incluir(c.B); }
        centro=(min+max)/2;
        escala=Min(Mina ? 26 : 20,Min((Size.X-110)/(max.X-min.X),(Size.Y-100)/(max.Y-min.Y)));
    }

    Junta Alvo()
    {
        var p=Mundo(mouse);
        foreach(var j in terminais)
            if(Tela(j).DistanceTo(mouse)<Min(16,escala*.78f)) return j;
        return new(RoundToInt(p.X),RoundToInt(p.Y));
    }

    Cano? SobMouse()
    {
        float melhor=Min(10,escala*.48f);
        Cano? escolhido=null;
        foreach(var c in Rede.Canos)
        {
            var q=Geometry2D.GetClosestPointToSegment(mouse,Tela(c.A),Tela(c.B));
            float d=mouse.DistanceTo(q);
            if(d<melhor) { melhor=d; escolhido=c; }
        }
        return escolhido;
    }

    void Alterar(List<Cano> partes,bool apagar)
    {
        var feitos=Rede.Editar(partes,apagar);
        if(feitos.Count>0) historico.Push((feitos,apagar));
    }

    public void Comando(Key tecla)
    {
        if(Mina) { ComandoMina(tecla); return; }
        switch(tecla)
        {
            case Key.Q when Esteiras: fazenda.Horta.AlternarDestino(); break;
            case Key.R: vertical=!vertical; break;
            case Key.F: Enquadrar(); break;
            case Key.Z:
                inicio=null;
                if(historico.TryPop(out var ultima)) Rede.Editar(ultima.trechos,!ultima.apagar);
                break;
            case Key.Delete: case Key.Backspace:
                if(SobMouse() is {} cano) Alterar(Rede.Trecho(cano,terminais),true);
                inicio=null;
                break;
        }
        Atualizar();
    }

    public override void _GuiInput(InputEvent evento)
    {
        if(evento is InputEventMouseMotion m)
        {
            mouse=m.Position;
            if(arrastando && (m.ButtonMask & MouseButtonMask.Middle)!=0) centro-=m.Relative/escala;
            QueueRedraw();
        }
        if(evento is not InputEventMouseButton b) return;
        mouse=b.Position;
        if(b.ButtonIndex==MouseButton.Middle) arrastando=b.Pressed;
        if(!b.Pressed) return;
        if(b.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
        {
            var antes=Mundo(mouse);
            escala=Clamp(escala*(b.ButtonIndex==MouseButton.WheelUp ? 1.25f : .8f),4,50);
            centro+=antes-Mundo(mouse);
        }
        else if(b.ButtonIndex==MouseButton.Right)
        {
            if(inicio==null && Mina) RemoverMina();
            else if(inicio==null && SobMouse() is {} cano) Alterar(Rede.Trecho(cano,terminais),true);
            inicio=null;
        }
        else if(b.ButtonIndex==MouseButton.Left)
        {
            var p=Alvo();
            if(!p.Valida()) return;
            if(Mina) CliqueMina(p);
            else if(inicio is {} de)
            {
                Alterar(RedeCampo.Tracar(de,p,vertical),false);
                inicio=terminais.Contains(p) || p==de ? null : p;
            }
            else inicio=p;
        }
        Atualizar();
        AcceptEvent();
    }

    public void AtualizarResumo()
    {
        if(Mina) { ResumirMina(); QueueRedraw(); return; }
        var h=fazenda.Horta;
        string bomba=!h.BombaLigada ? "Bomba desligada" : fazenda.Chuva ? "Sem sol" : "Bomba ligada";
        if(Esteiras)
        {
            int paradas=0;
            foreach(var caixa in fazenda.Linha.EmTransito)
                if(caixa.Posicao is not {} p || Rede.Distancia(p)<0) paradas++;
            bomba=h.EnviarRede ? "Destino • Celeiro" : "Destino • Venda";
            if(fazenda.Linha.NaFila>0) bomba+=$"   •   Fila {fazenda.Linha.NaFila}";
            if(paradas>0) bomba+=paradas==1 ? "   •   1 retida" : $"   •   {paradas} retidas";
        }
        resumo.Text=$"{bomba}    •    {ligadas}/{fazenda.Linha.Total} conectadas    •    {Rede.Canos.Count} m";
    }

    int ligadas;
    void Atualizar()
    {
        if(Mina) { AjudarMina(); ResumirMina(); QueueRedraw(); return; }
        ligadas=0;
        for(int i=0;i<fazenda.Linha.Total;i++)
            if(Rede.Ligada(fazenda.Linha,i)) ligadas++;
        AtualizarResumo();
        if(Esteiras)
            dica.Text=inicio!=null ? "Marque curvas e termine na doca ou em uma saída numerada.   R   Inverter curva    •    Botão direito   Soltar ponta" :
                "Ligue a saída numerada à doca. Cruzamentos criam distribuidores.    Q   Venda / Celeiro    •    Botão direito   Remover trecho";
        else dica.Text=inicio!=null ? "Clique para fixar a curva ou terminar na entrada numerada.    R   Inverter curva    •    Botão direito   Soltar ponta" :
            Rede.Canos.Count==0 ? "Clique no poço, marque as curvas e termine na entrada 1. Os tubos são gratuitos." :
            "Clique em um tubo para criar um ramal.    Botão direito   Remover trecho    •    Z   Desfazer";
        QueueRedraw();
    }

    void Linha(Vector2 a,Vector2 b,Color cor,float largura) => DrawLine(a,b,cor,largura,true);
    void Rotulo(Vector2 p,string s,Color cor,int tamanho=15)
    {
        var tam=fonte.GetStringSize(s,fontSize:tamanho);
        DrawString(fonte,p+new Vector2(-tam.X/2,tamanho*.35f),s,HorizontalAlignment.Left,-1,tamanho,cor);
    }

    void Edificio(float x,float z,float w,float h,string nome)
    {
        var centroTela=Tela(new Vector2(x,z));
        var ret=new Rect2(centroTela-new Vector2(w,h)*escala/2,new Vector2(w,h)*escala);
        DrawRect(ret,new Color("31594b"));
        DrawRect(ret,new Color("527c65"),false,1);
        if(escala>=14) Rotulo(centroTela,nome,new Color("afc9b0"),13);
    }

    public override void _Draw()
    {
        if(fazenda==null) return;
        DrawRect(new(Vector2.Zero,Size),fundo);
        var canto=Mundo(Vector2.Zero);
        var fim=Mundo(Size);
        for(int x=Max(-164,FloorToInt(canto.X));x<=Min(22,fim.X);x++)
            Linha(Tela(new Junta(x,-29)),Tela(new Junta(x,18)),new Color(x%5==0?"30574d":"22483e"),1);
        for(int z=Max(-29,FloorToInt(canto.Y));z<=Min(18,fim.Y);z++)
            Linha(Tela(new Junta(-164,z)),Tela(new Junta(22,z)),new Color(z%5==0?"30574d":"22483e"),1);
        Edificio(0,-5,13,7,"Casa");
        Edificio(0,-19,20,14,"Grade");
        Edificio(-13,-5,5,4,"Torre");
        Edificio(16,-6,8,8,"Celeiro");
        Edificio(-4.5f,10,4,1.7f,Mina ? "" : "Bancada");
        Edificio(-11.55f,14.6f,9.5f,6.4f,Mina ? "" : "Mina");
        if(Mina) DesenharTerreno(canto,fim);
        for(int i=0;i<fazenda.Linha.Total;i++)
        {
            var p=i==0 ? new Terreno(-15.9f,2.65f,0) : fazenda.Linha.Local(i-1);
            var meio=Tela(new Vector2(p.X,p.Z));
            var cor=Mina ? new Color("527c65") : Rede.Ligada(fazenda.Linha,i) ? Ativa : seco;
            DrawSetTransform(meio,-p.Giro*Pi/2,Vector2.One*escala);
            var box=new Rect2(-1.9f,-2,3.8f,4);
            DrawRect(box,new Color("376653"));
            DrawRect(box,cor,false,.1f);
            foreach(float lado in new[]{-1f,1f}) DrawRect(new Rect2(lado*1.18f-.42f,-1.58f,.84f,3.16f),new Color("779852"));
            DrawRect(new Rect2(-.5f,1.88f,1,.3f),texto);
            DrawSetTransform(Vector2.Zero,0,Vector2.One);
            if(escala>=14) Rotulo(meio+(Esteiras && p.Giro==2 ? Vector2.Down : Vector2.Up)*(2*escala+16),i==0?"Estufa principal":$"Estufa {i+1}",texto);
        }
        float largura=Clamp(escala*.36f,3,10);
        HashSet<Junta> pontos=new();
        foreach(var c in Rede.Canos)
        {
            var a=Tela(c.A);
            var b=Tela(c.B);
            var cor=Rede.Distancia(c.A)>=0 ? Ativa : seco;
            Linha(a,b,cor,largura);
            pontos.Add(c.A); pontos.Add(c.B);
        }
        foreach(var j in pontos)
        {
            int grau=Rede.Grau(j);
            if(grau>=3) DrawCircle(Tela(j),largura,ouro);
            else DrawCircle(Tela(j),largura*.5f,Rede.Distancia(j)>=0?Ativa:seco);
        }
        if(Mina) DesenharSentidos();
        if(Esteiras)
        {
            foreach(var j in pontos)
            {
                int d=Rede.Distancia(j);
                if(d<=0 || (Rede.Grau(j)<3 && (escala<10 || d%4!=0))) continue;
                var p=Tela(j);
                var v=(Tela(Rede.Proxima(j))-p).Normalized();
                var lado=v.Orthogonal()*Min(4,escala*.23f);
                Linha(p-lado-v*3,p+v*2,fundo,2);
                Linha(p+lado-v*3,p+v*2,fundo,2);
            }
        }
        if(new Rect2(Vector2.Zero,Size).HasPoint(mouse) && Alvo().Valida())
        {
            var alvo=Alvo();
            var cor=ouro;
            if(inicio is {} de)
            {
                if(Mina && Bloqueado(de,alvo)) cor=seco;
                if(elevando && !new Elevada(de,alvo).Valida()) cor=seco;
                var curva=vertical ? de with {Z=alvo.Z} : de with {X=alvo.X};
                if(elevando) Ponte(de,alvo,cor);
                else
                {
                    Linha(Tela(de),Tela(curva),cor,largura);
                    Linha(Tela(curva),Tela(alvo),cor,largura);
                }
                DrawCircle(Tela(de),largura+4,ouro,false,2);
            }
            else if(Mina && PonteSobMouse() is {} ponte) Ponte(ponte.De,ponte.Para,ouro);
            else if(SobMouse() is {} cano)
                foreach(var c in Rede.Trecho(cano,terminais)) Linha(Tela(c.A),Tela(c.B),ouro,largura);
            DrawCircle(Tela(alvo),largura+5,texto,false,2);
        }
        if(Mina) DesenharPortas();
        else for(int i=0;i<fazenda.Linha.Total;i++)
        {
            var p=Tela(Rede.Porta(fazenda.Linha,i));
            var cor=Rede.Ligada(fazenda.Linha,i) ? Ativa : seco;
            float r=Clamp(escala*.77f,6,16);
            DrawCircle(p,r+2,fundo);
            DrawCircle(p,r,cor);
            if(escala>=12) Rotulo(p,(i+1).ToString(),fundo,i<99?14:11);
        }
        var poco=Tela(Rede.Raiz);
        DrawCircle(poco,18,fundo);
        DrawCircle(poco,15,Ativa);
        DrawCircle(poco,8,fundo);
        Rotulo(poco+Vector2.Up*29,Mina ? "BANCADA" : Esteiras ? "DOCA" : "POÇO",texto);
        if(inicio is {} origem) DrawCircle(Tela(origem),20,ouro,false,2);
    }
}
