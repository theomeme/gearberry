using Godot;
using System.Collections.Generic;
using static Godot.Mathf;

namespace Gearberry;

public enum Camada { Agua, Coleta, Mina }

// O traçado aparece sobre a fazenda, na altura das peças. As junções encaixam em metros inteiros.
public sealed partial class MapaTubos : Control
{
    enum Ferramenta { Tracar, Remover, Separar }

    Fazenda fazenda=null!;
    Font fonte=null!;
    VistaAerea vista=null!;
    ShaderMaterial linhas=null!;
    Label resumo=null!;
    System.Action<string> dizer=null!;
    System.Action<Som> soar=null!;
    Vector2 mouse;
    bool vertical, sobre;
    Ferramenta ferramenta;
    Junta? inicio;
    readonly HashSet<Junta> terminais=new();
    readonly Stack<(List<Cano> trechos,bool apagar)> historico=new();
    readonly List<Vector2> ligados=new(), soltos=new();
    // Galpões, campos, torres, silos, arcos e lampiões ocupam a altura das esteiras da coleta.
    readonly List<Area> altas=new();
    static readonly Color agua=new("4fc9ee"), seco=new("ff8a66"), ouro=new("ffce77"), texto=new("fff3d2"), fundo=new("14332f");
    public Camada Camada { get; private set; }
    bool Esteiras => Camada==Camada.Coleta;
    bool Mina => Camada==Camada.Mina;
    RedeCampo Rede => Mina ? fazenda.Industria : Esteiras ? fazenda.Esteiras : fazenda.Tubos;
    Color Ativa => Camada!=Camada.Agua ? new Color("9ee49b") : agua;
    float Escala => vista.Escala;

    // Cada rede fica na altura em que foi construída.
    float Cota(Vector2 p) => Camada switch
    {
        Camada.Agua => Campo.Altura(p.X,p.Y)+TubosCampo.Altura,
        Camada.Coleta => global::Gearberry.Esteiras.Altura,
        _ => Campo.Altura(p.X,p.Y)+EsteirasMina.Altura
    };
    Vector2 Tela(Vector2 p) => vista.Tela(new(p.X,Cota(p),p.Y));
    Vector2 Tela(Junta p) => Tela(new Vector2(p.X,p.Z));
    Vector2 Mundo(Vector2 p) => vista.Chao(p,Cota);
    // Os testes clicam no mesmo ponto que o jogador vê.
    public Vector2 PontoNaTela(float x,float z) => Tela(new Vector2(x,z));

    public void Montar(VistaAerea camera,ShaderMaterial grade,Font letra,Label estado,System.Action<string> aviso,System.Action<Som> som)
    {
        vista=camera;
        linhas=grade;
        fonte=letra;
        resumo=estado;
        dizer=aviso;
        soar=som;
    }

    public void Abrir(Fazenda f,Camada camada,System.Predicate<Junta> passagem)
    {
        fazenda=f;
        Camada=camada;
        passa=passagem;
        inicio=null;
        historico.Clear();
        vertical=false;
        ferramenta=Ferramenta.Tracar;
        terminais.Clear();
        terminais.Add(Rede.Raiz);
        if(!Mina) for(int i=0;i<f.Linha.Total;i++) terminais.Add(Rede.Porta(f.Linha,i));
        if(camada==Camada.Agua) terminais.Add(Tubulacao.Casa);
        altas.Clear();
        foreach(var obra in f.Industria.Obras()) if(Esteiras && obra.Alta) altas.Add(obra.Planta);
        foreach(var a in f.Decoracao.Postos) if(Esteiras && a.Alto) altas.Add(a.Arredores);
        PrepararMina();
        linhas.SetShaderParameter("plano",Esteiras ? 1f : 0f);
        linhas.SetShaderParameter("elevacao",Esteiras ? global::Gearberry.Esteiras.Altura : Mina ? EsteirasMina.Altura : TubosCampo.Altura);
        linhas.SetShaderParameter("mostrar_ocupado",Mina);
        mouse=GetLocalMousePosition();
        Atualizar();
    }

    public void Enquadrar(Rect2 livre)
    {
        var min=Mina ? new Vector2(-18,6) : Esteiras ? new(-19,-10) : new(-20,-2);
        var max=Mina ? new Vector2(-3,18) : Esteiras ? new(17,8) : new(10,9);
        void Incluir(Junta j)
        {
            min=new(Min(min.X,j.X),Min(min.Y,j.Z));
            max=new(Max(max.X,j.X),Max(max.Y,j.Z));
        }
        foreach(var j in Mina ? EmUso() : terminais) Incluir(j);
        foreach(var c in Rede.Canos) { Incluir(c.A); Incluir(c.B); }
        // As placas das estufas ocupam o espaço acima delas.
        vista.Enquadrar(new Rect2(min,max-min).GrowIndividual(2,3.5f,2,1),livre,Esteiras ? 66 : 63,Esteiras ? global::Gearberry.Esteiras.Altura : 0);
    }

    Junta Alvo()
    {
        var p=Mundo(mouse);
        foreach(var j in terminais)
            if(Tela(j).DistanceTo(mouse)<Min(18,Escala*.78f)) return j;
        return new(RoundToInt(p.X),RoundToInt(p.Y));
    }

    Cano? SobMouse()
    {
        float melhor=Min(13,Escala*.5f);
        Cano? escolhido=null;
        // Só os trechos próximos do cursor precisam ser projetados.
        var perto=Mundo(mouse);
        foreach(var c in Rede.Canos)
        {
            if(Abs(c.A.X-perto.X)>3 || Abs(c.A.Z-perto.Y)>3) continue;
            var q=Geometry2D.GetClosestPointToSegment(mouse,Tela(c.A),Tela(c.B));
            float d=mouse.DistanceTo(q);
            if(d<melhor) { melhor=d; escolhido=c; }
        }
        return escolhido;
    }

    void Alterar(List<Cano> partes,bool apagar)
    {
        var feitos=Rede.Editar(partes,apagar);
        if(feitos.Count==0) return;
        historico.Push((feitos,apagar));
        soar(apagar ? Mistura.Desmontar : Esteiras ? Mistura.LigarEsteira : Mistura.LigarTubo);
    }

    void Recusar(string motivo)
    {
        aviso=motivo;
        soar(Mistura.Recusa);
    }

    bool Impedido(Junta de,Junta para) => Mina ? Bloqueado(de,para) :
        altas.Count>0 && Industria.Passos(de,para,vertical).Exists(p=>altas.Exists(a=>a.Tem(p.para) || a.Tem(p.de)));

    // Um botão da barra não tem peça sob o cursor. Ele escolhe a ferramenta para o próximo clique.
    public void Acionar(Key tecla)
    {
        mouse=new(-9999,-9999);
        Comando(tecla);
    }

    // O que cada cartão da barra mostra: escolhido, complemento e liberado.
    public (bool Escolhida,string Texto,bool Liberada) Estado(Key tecla) => tecla switch
    {
        Key.None => (ferramenta==Ferramenta.Tracar && !elevando,"clique",true),
        Key.R => (false,vertical ? "norte e sul" : "leste e oeste",true),
        Key.Delete => (ferramenta==Ferramenta.Remover,"ou direito",true),
        Key.Z => (false,(Mina ? copias.Count : historico.Count) is > 0 and var n ? n==1 ? "1 passo" : $"{n} passos" : "nada ainda",(Mina ? copias.Count : historico.Count)>0),
        Key.Q => (false,fazenda.Horta.EnviarRede ? "celeiro" : "venda",true),
        Key.X => fazenda.Pesquisa.Tem(Descoberta.EsteiraElevada) ? (elevando,"cruza linhas",true) : (false,"pesquisa",false),
        Key.C => fazenda.Pesquisa.Tem(Descoberta.Separador) ? (ferramenta==Ferramenta.Separar,"por item",true) : (false,"pesquisa",false),
        _ => default
    };

    void Escolher(Ferramenta nova)
    {
        ferramenta=ferramenta==nova ? Ferramenta.Tracar : nova;
        elevando=false;
        inicio=null;
        soar(Mistura.Aba);
    }

    void Remover()
    {
        if(Mina) RemoverMina();
        else if(SobMouse() is {} cano) Alterar(Rede.Trecho(cano,terminais),true);
        inicio=null;
    }

    public void Comando(Key tecla)
    {
        aviso="";
        switch(tecla)
        {
            case Key.None: ferramenta=Ferramenta.Tracar; elevando=false; inicio=null; soar(Mistura.Aba); break;
            case Key.R: vertical=!vertical; soar(Mistura.Girar); break;
            case Key.Q when Esteiras: fazenda.Horta.AlternarDestino(); soar(fazenda.Horta.EnviarRede ? Mistura.Liga : Mistura.Desliga); break;
            case Key.Delete: case Key.Backspace:
                if(SobMouse()==null && (!Mina || PonteSobMouse()==null)) Escolher(Ferramenta.Remover); else Remover();
                break;
            case Key.C when Mina: Separar(); break;
            case Key.X when Mina: AlternarPonte(); break;
            case Key.Z:
                inicio=null;
                soar((Mina ? copias.Count : historico.Count)>0 ? Mistura.Desfazer : Mistura.Recusa);
                if(Mina) DesfazerMina();
                else if(historico.TryPop(out var ultima)) Rede.Editar(ultima.trechos,!ultima.apagar);
                break;
        }
        Atualizar();
    }

    public override void _Notification(int aviso)
    {
        if(aviso==NotificationMouseEnter) sobre=true;
        else if(aviso==NotificationMouseExit) { sobre=false; QueueRedraw(); }
    }

    public override void _GuiInput(InputEvent evento)
    {
        if(evento is InputEventMouseMotion m)
        {
            mouse=m.Position;
            linhas.SetShaderParameter("cursor",Mundo(mouse));
            QueueRedraw();
        }
        if(vista.Gesto(evento)) { AcceptEvent(); return; }
        if(evento is not InputEventMouseButton { Pressed: true } b) return;
        mouse=b.Position;
        aviso="";
        if(b.ButtonIndex==MouseButton.Right)
        {
            // Primeiro solta a ponta, depois a ferramenta, e só então remove uma peça.
            if(inicio!=null) { inicio=null; soar(Mistura.Toque); }
            else if(ferramenta!=Ferramenta.Tracar || elevando) { ferramenta=Ferramenta.Tracar; elevando=false; soar(Mistura.Aba); }
            else Remover();
        }
        else if(b.ButtonIndex==MouseButton.Left)
        {
            var p=Alvo();
            if(ferramenta==Ferramenta.Remover) Remover();
            else if(ferramenta==Ferramenta.Separar) Separar();
            else if(!p.Valida()) return;
            else if(Mina) CliqueMina(p);
            else if(inicio is {} de)
            {
                if(Impedido(de,p)) Recusar("Há algo no caminho.   R   Inverte a curva. Você também pode marcar mais curvas.");
                else Alterar(RedeCampo.Tracar(de,p,vertical),false);
                if(aviso=="") inicio=terminais.Contains(p) || p==de ? null : p;
            }
            else { inicio=p; soar(Mistura.Toque); }
        }
        Atualizar();
        AcceptEvent();
    }

    public void AtualizarResumo()
    {
        QueueRedraw();
        if(Mina) { ResumirMina(); return; }
        var h=fazenda.Horta;
        string bomba=!h.BombaLigada ? "Bomba desligada" : fazenda.Chuva ? "Sem sol" : "Bomba ligada";
        if(Esteiras)
        {
            int paradas=0;
            foreach(var caixa in fazenda.Linha.EmTransito)
                if(caixa.Posicao is not {} p || Rede.Distancia(p)<0) paradas++;
            bomba=h.EnviarRede ? "Destino celeiro" : "Destino venda";
            if(fazenda.Linha.NaFila>0) bomba+=$"   •   Fila {fazenda.Linha.NaFila}";
            if(paradas>0) bomba+=paradas==1 ? "   •   1 retida" : $"   •   {paradas} retidas";
        }
        else bomba+=Bebedouro.Ligado(fazenda) ? "   •   Casa ligada" : Bebedouro.PelaGrade(fazenda) ? "   •   Casa pela grade" : "   •   Casa sem água";
        resumo.Text=$"{ligadas}/{fazenda.Linha.Total} estufas ligadas   •   {Rede.Canos.Count} metros\n{bomba}";
    }

    int ligadas;
    void Atualizar()
    {
        ligadas=0;
        if(!Mina) for(int i=0;i<fazenda.Linha.Total;i++)
            if(Rede.Ligada(fazenda.Linha,i)) ligadas++;
        AtualizarResumo();
        dizer(aviso!="" ? aviso : ferramenta==Ferramenta.Remover ? "Clique no trecho que deseja remover.   •   Botão direito volta a traçar" :
            Mina ? AjudaMina() : inicio!=null ?
            Esteiras ? "Marque as curvas e termine na doca ou em uma saída numerada.   •   Botão direito solta a ponta" :
                "Marque as curvas e termine em uma entrada numerada ou na casa.   •   Botão direito solta a ponta" :
            Esteiras ? "Ligue a saída numerada à doca. Os cruzamentos criam distribuidores." :
            Rede.Canos.Count==0 ? "Clique no poço, marque as curvas e termine na entrada 1. Os tubos são gratuitos." :
            !Bebedouro.Ligado(fazenda) && !Bebedouro.PelaGrade(fazenda) ? "Leve um ramal até a casa para os Mochis beberem.   •   Clique em um tubo para começar" :
            "Clique em um tubo para criar um ramal.   •   Botão direito remove o trecho");
    }

    void Linha(Vector2 a,Vector2 b,Color cor,float largura) => DrawLine(a,b,cor,largura,true);

    // O contorno escuro mantém a leitura sobre grama, telhado ou água.
    void Rotulo(Vector2 p,string s,Color cor,int tamanho=15,bool contorno=true)
    {
        var tam=fonte.GetStringSize(s,fontSize:tamanho);
        var canto=p+new Vector2(-tam.X/2,tamanho*.35f);
        if(contorno) DrawStringOutline(fonte,canto,s,HorizontalAlignment.Left,-1,tamanho,6,new Color(fundo,.86f));
        DrawString(fonte,canto,s,HorizontalAlignment.Left,-1,tamanho,cor);
    }

    void Seta(Vector2 p,Vector2 v)
    {
        var lado=v.Orthogonal()*Min(4,Escala*.2f);
        Linha(p-lado-v*3,p+v*2,fundo,2);
        Linha(p+lado-v*3,p+v*2,fundo,2);
    }

    void Marco(Vector2 p,float raio,Color cor,string letra,int tamanho)
    {
        DrawCircle(p,raio+2,fundo,true,-1,true);
        DrawCircle(p,raio,cor,true,-1,true);
        if(Escala>=9) Rotulo(p,letra,fundo,tamanho,false);
    }

    bool Visivel(Vector2 p,float margem=60) => p.X>-margem && p.Y>-margem && p.X<Size.X+margem && p.Y<Size.Y+margem;

    // As esteiras passam por cima dos canos. Na camada de água, só o caminho delas aparece.
    void DesenharEsteiras()
    {
        ligados.Clear();
        foreach(var c in fazenda.Esteiras.Canos)
        {
            ligados.Add(vista.Tela(new(c.A.X,global::Gearberry.Esteiras.Altura,c.A.Z)));
            ligados.Add(vista.Tela(new(c.B.X,global::Gearberry.Esteiras.Altura,c.B.Z)));
        }
        if(ligados.Count>0) DrawMultiline(ligados.ToArray(),new Color("6d5f93",.42f),Clamp(Escala*.5f,2,16),true);
    }

    void DesenharEstufas()
    {
        for(int i=0;i<fazenda.Linha.Total;i++)
        {
            var t=i==0 ? new Terreno(-15.9f,2.65f,0) : fazenda.Linha.Local(i-1);
            var meio=vista.Tela(new(t.X,0,t.Z));
            if(!Visivel(meio,120)) continue;
            var cor=Rede.Ligada(fazenda.Linha,i) ? Ativa : seco;
            var base3=SetorCultivo.Transformar(t);
            Vector2 Canto(float x,float z) => vista.Tela(base3*new Vector3(x,.08f,z));
            Vector2[] borda=[Canto(-2.05f,-2.05f),Canto(2.05f,-2.05f),Canto(2.05f,2.05f),Canto(-2.05f,2.05f),Canto(-2.05f,-2.05f)];
            DrawPolyline(borda,new Color(fundo,.5f),5,true);
            DrawPolyline(borda,cor,2.5f,true);
            if(Escala>=15) Rotulo(vista.Tela(new(t.X,3.2f,t.Z)),i==0 ? "Estufa principal" : $"Estufa {i+1}",texto,14);
        }
    }

    void DesenharRede(float largura)
    {
        ligados.Clear();
        soltos.Clear();
        HashSet<Junta> pontos=new();
        foreach(var c in Rede.Canos)
        {
            Vector2 a=Tela(c.A), b=Tela(c.B);
            pontos.Add(c.A);
            pontos.Add(c.B);
            if(!Visivel(a) && !Visivel(b)) continue;
            var lista=Rede.Distancia(c.A)>=0 ? ligados : soltos;
            lista.Add(a);
            lista.Add(b);
        }
        // De perto, a esteira real aparece por baixo da cor e mostra a carga.
        float alfa=Camada==Camada.Agua ? 1 : Clamp(1.5f-Escala*.05f,.42f,1);
        foreach(var (lista,cor) in new[]{(soltos,seco),(ligados,Ativa)})
        {
            if(lista.Count==0) continue;
            var partes=lista.ToArray();
            if(alfa>.8f) DrawMultiline(partes,new Color(fundo,.62f),largura+3.5f);
            DrawMultiline(partes,new Color(cor,alfa),largura);
        }
        foreach(var j in pontos)
        {
            int grau=Rede.Grau(j);
            var p=Tela(j);
            if(!Visivel(p)) continue;
            bool reta=grau==2 && (Rede.Canos.Contains(Cano.Entre(j,j+new Junta(1,0)))==Rede.Canos.Contains(Cano.Entre(j,j-new Junta(1,0))));
            if(grau>=3) DrawCircle(p,largura*1.05f,ouro,true,-1,true);
            else if(!reta) DrawCircle(p,largura*.5f,Rede.Distancia(j)>=0 ? Ativa : seco,true,-1,true);
            if(!Esteiras) continue;
            int d=Rede.Distancia(j);
            if(d>0 && (grau>=3 || Escala>=10 && d%4==0)) Seta(p,(Tela(Rede.Proxima(j))-p).Normalized());
        }
    }

    void DesenharPrevia(float largura)
    {
        if(!sobre || !Alvo().Valida()) return;
        var alvo=Alvo();
        var cor=ouro;
        if(ferramenta==Ferramenta.Tracar && inicio is {} de)
        {
            if(Impedido(de,alvo)) cor=seco;
            if(elevando && !new Elevada(de,alvo).Valida()) cor=seco;
            if(elevando) Ponte(de,alvo,cor);
            else
            {
                // A prévia acompanha o relevo metro a metro.
                var p=Tela(de);
                foreach(var (_,para) in Industria.Passos(de,alvo,vertical))
                {
                    var q=Tela(para);
                    Linha(p,q,new Color(fundo,.6f),largura+3.5f);
                    Linha(p,q,cor,largura);
                    p=q;
                }
            }
            DrawCircle(Tela(de),largura+4,ouro,false,2,true);
        }
        else if(Mina && PonteSobMouse() is {} ponte) Ponte(ponte.De,ponte.Para,ferramenta==Ferramenta.Remover ? seco : ouro);
        else if(SobMouse() is {} cano)
            foreach(var c in ferramenta==Ferramenta.Separar ? [cano] : Rede.Trecho(cano,terminais))
                Linha(Tela(c.A),Tela(c.B),ferramenta==Ferramenta.Remover ? seco : ouro,largura+1);
        if(ferramenta==Ferramenta.Tracar) DrawCircle(Tela(alvo),largura+5,texto,false,2,true);
    }

    public override void _Draw()
    {
        if(fazenda==null) return;
        float largura=Clamp(Escala*(Camada==Camada.Agua ? .24f : .36f),2.5f,12);
        if(Camada==Camada.Agua) DesenharEsteiras();
        if(!Mina) DesenharEstufas();
        DesenharRede(largura);
        if(Mina) DesenharSentidos();
        DesenharPrevia(largura);
        if(Mina) DesenharPortas();
        else for(int i=0;i<fazenda.Linha.Total;i++)
        {
            var p=Tela(Rede.Porta(fazenda.Linha,i));
            if(Visivel(p)) Marco(p,Clamp(Escala*.6f,5,14),Rede.Ligada(fazenda.Linha,i) ? Ativa : seco,(i+1).ToString(),i<99 ? 14 : 11);
        }
        if(Camada==Camada.Agua)
        {
            var casa=Tela(Tubulacao.Casa);
            Marco(casa,Clamp(Escala*.6f,6,14),Bebedouro.Ligado(fazenda) ? Ativa : seco,"C",14);
            Rotulo(casa+Vector2.Down*28,"CASA",texto,14);
        }
        var raiz=Tela(Rede.Raiz);
        DrawCircle(raiz,15,fundo,true,-1,true);
        DrawCircle(raiz,12.5f,Ativa,true,-1,true);
        DrawCircle(raiz,6.5f,fundo,true,-1,true);
        Rotulo(raiz+Vector2.Down*28,Mina ? "BANCADA" : Esteiras ? "DOCA" : "POÇO",texto,14);
        if(inicio is {} origem) DrawCircle(Tela(origem),19,ouro,false,2,true);
    }
}
