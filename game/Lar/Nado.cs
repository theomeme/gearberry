using System;

namespace Gearberry;

// O corpo do jogador na água. A altura do chão vem de fora e a superfície é plana.
public sealed class Nado
{
    // Altura da água, dos olhos acima dela, de quem se abaixa e de quem chega ao fundo.
    public const double Nivel=-.22, Tona=.26, Abaixado=.78, Rente=.45;
    // Rapidez da descida e da subida, em 1/s.
    const double Fundura=2.4, Beira=6;

    public double Altura { get; init; } = 1.55;
    // Metros entre os olhos e a altura de quem caminha ou boia.
    public double Descida { get; private set; }
    double impulso;
    // Ligado de quando o jogador mergulha até ele voltar a pisar no raso.
    bool solto;

    static double Suave(double de,double ate,double v)
    {
        double u=Math.Clamp((v-de)/(ate-de),0,1);
        return u*u*(3-2*u);
    }

    // Perfil do fundo. O raio 1 é a margem, e fora dela o terreno não muda.
    public static double Leito(double raio) => -.8*(1-Suave(.75,1.12,raio))-1.65*(1-Suave(.35,1,raio));

    public static double Agua(double chao) => Math.Max(0,Nivel-chao);
    // Andar com água na cintura cansa. Nadar rende pouco mais da metade do passo.
    public static double Ritmo(double chao) => 1-.42*Suave(.08,1.2,Agua(chao));

    double Boia(double chao) => Math.Max(chao+Altura,Nivel+Tona);
    // De 0, com os pés no chão, a 1, quando só a água sustenta o corpo.
    public double Flutua(double chao) => Suave(0,.3,Nivel+Tona-chao-Altura);
    public double Olhos(double chao) => Boia(chao)-Descida;
    public bool Submerso(double chao) => Olhos(chao)<Nivel;
    // Onde se abaixar já põe os olhos dentro da água.
    static bool Raso(double chao) => chao+Abaixado>=Nivel+.1;

    // Para continuar uma partida do mesmo ponto.
    public void Restaurar(double chao,double descida)
    {
        Descida=Raso(chao) ? 0 : Math.Clamp(descida,0,Boia(chao)-chao-Rente);
        impulso=0;
        solto=Descida>0;
    }

    public void Avancar(double dt,double chao,bool baixar)
    {
        bool raso=Raso(chao);
        double alvo=baixar ? Boia(chao)-chao-(raso ? Abaixado : Rente) : 0;
        solto|=!raso;
        if (!solto)
        {
            Descida=alvo;
            return;
        }
        // Mola criticamente amortecida, resolvida de forma exata para o passo inteiro.
        double mola=raso ? Beira : Fundura, desvio=Descida-alvo, soma=(impulso+mola*desvio)*dt, queda=Math.Exp(-mola*dt);
        impulso=(impulso-mola*soma)*queda;
        Descida=alvo+(desvio+soma)*queda;
        // O fundo sobe com a margem e empurra quem nada rente a ele.
        double limite=Boia(chao)-chao-Rente;
        if (Descida>limite || Descida<0)
        {
            Descida=Math.Clamp(Descida,0,limite);
            impulso=0;
        }
        if (raso && Math.Abs(Descida-alvo)<.01) solto=false;
    }
}
