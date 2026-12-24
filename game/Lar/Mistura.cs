using System;
using System.Collections.Generic;

namespace Gearberry;

// Por onde o som passa até a saída. As paredes abafam Ar e Fora para quem está na casa, e Dentro para quem está no quintal.
public enum Pista { Ar, Ambiente, Fora, Dentro, Efeitos, Interface }

// Um som do jogo. Os arquivos já saem de sons/ nivelados pela classe: fundos em −28 dB, máquinas em −23
// e toques em −16. Db é o que muda a partir daí.
public sealed class Som
{
    public required string Nome { get; init; }
    public required int Numero { get; init; }
    public required Pista Pista { get; init; }
    public float Db { get; init; }
    // Arquivos nome1, nome2 e assim por diante. Zero é um arquivo só, sem número.
    public int Variacoes { get; init; }
    public bool Repete { get; init; }
    // Metros com o volume cheio e metros em que o som some. Um fundo e um sinal não têm lugar no mundo.
    public float Perto { get; init; }
    public float Longe { get; init; }
    // Quanto o tom muda de um toque para o outro e os segundos entre dois toques.
    public float Solto { get; init; }
    public float Pausa { get; init; }
    // Acontece sem parar em uma fazenda grande. Repetido, perde volume.
    public bool Cansa { get; init; }
    // Um comando pode pedir mais de um sinal. Só o de maior peso toca.
    public int Peso { get; init; }

    public int Arquivos => Math.Max(1, Variacoes);
    public string Arquivo(int i) => Variacoes == 0 ? Nome : Nome + (i + 1);

    // Perde 6 dB a cada dobro da distância e chega ao silêncio no fim do alcance.
    public float Ganho(float metros)
    {
        if (metros <= Perto) return 1;
        if (metros >= Longe) return 0;
        float fim = Math.Min(1, 2.5f * (Longe - metros) / (Longe - Perto));
        return Perto / metros * fim * fim * (3 - 2 * fim);
    }
}

// A mesa de som do jogo: todos os sons, com volume, alcance e pista.
public static class Mistura
{
    static readonly List<Som> todos = [];
    public static IReadOnlyList<Som> Todos => todos;

    static Som Por(Som som) { todos.Add(som); return som; }
    static Som Fundo(string nome, Pista pista, float db) => Por(new() { Nome = nome, Numero = todos.Count, Pista = pista, Db = db, Repete = true });
    static Som Motor(string nome, float db, float perto, float longe, Pista pista = Pista.Fora) =>
        Por(new() { Nome = nome, Numero = todos.Count, Pista = pista, Db = db, Perto = perto, Longe = longe, Repete = true });
    static Som Golpe(string nome, int variacoes, float db, float perto, float longe, Pista pista = Pista.Fora, float solto = .03f, float pausa = .05f, bool cansa = false) =>
        Por(new() { Nome = nome, Numero = todos.Count, Pista = pista, Variacoes = variacoes, Db = db, Perto = perto, Longe = longe, Solto = solto, Pausa = pausa, Cansa = cansa });
    static Som Sinal(string nome, float db, int peso, float pausa = .05f, float solto = 0, bool cansa = false) =>
        Por(new() { Nome = nome, Numero = todos.Count, Pista = Pista.Interface, Db = db, Peso = peso, Pausa = pausa, Solto = solto, Cansa = cansa });

    // --- Natureza e fundos ---
    public static readonly Som Vento = Fundo("vento", Pista.Ar, -5);
    public static readonly Som Insetos = Fundo("insetos", Pista.Ar, -10);
    public static readonly Som Chuva = Fundo("chuva", Pista.Ar, -1);
    public static readonly Som ChuvaNoTelhado = Fundo("chuva_telhado", Pista.Ambiente, -5);
    public static readonly Som ChuvaNoVidro = Fundo("chuva_vidro", Pista.Ambiente, -5);
    public static readonly Som DentroDeCasa = Fundo("casa", Pista.Ambiente, -9);
    public static readonly Som DentroDaEstufa = Fundo("estufa", Pista.Ambiente, -7);
    public static readonly Som Submerso = Fundo("submerso", Pista.Ambiente, -2);
    public static readonly Som Lago = Motor("lago", -5, 3, 24, Pista.Ar);
    public static readonly Som Rajada = Golpe("rajada", 3, -11, 12, 40, Pista.Ar);
    public static readonly Som Passaro = Golpe("passaro", 5, -12, 10, 52, Pista.Ar, .02f);
    public static readonly Som Corruira = Golpe("passaro6", 0, -15, 10, 52, Pista.Ar, .02f);
    public static readonly Som Sapo = Golpe("sapo", 2, -10, 4, 28, Pista.Ar, .08f);
    public static readonly Som TrovaoLonge = Golpe("trovao1", 0, -4, 60, 200, Pista.Ar);
    public static readonly Som TrovaoPerto = Golpe("trovao2", 0, -2, 60, 200, Pista.Ar);
    public static readonly Som Estalo = Golpe("estalo", 2, -12, 5, 16, Pista.Ambiente, .06f);

    // --- Máquinas ---
    public static readonly Som Bomba = Motor("bomba", -5, 2.4f, 26);
    public static readonly Som Cozinha = Motor("cozinha", -5, 1.8f, 14);
    public static readonly Som Oficina = Motor("oficina", -5, 1.8f, 14);
    public static readonly Som Serraria = Motor("serraria", -5, 3, 40);
    public static readonly Som Pedreira = Motor("pedreira", -3, 2.8f, 32);
    public static readonly Som Batida = Golpe("batida", 3, -5, 2.8f, 38);
    public static readonly Som Perfuratriz = Motor("perfuratriz", -3, 2.8f, 34);
    public static readonly Som Draga = Motor("draga", -3, 2.6f, 30);
    public static readonly Som Balde = Golpe("balde", 3, -7, 2.4f, 24, solto: .05f, pausa: .16f);
    public static readonly Som Forno = Motor("forno", -4, 2.4f, 24);
    public static readonly Som Padaria = Motor("padaria", -5, 2.2f, 18);
    public static readonly Som Montadora = Motor("montadora", -3, 2.2f, 22);
    public static readonly Som Prensa = Golpe("prensa", 3, -6, 2.4f, 28);
    public static readonly Som Torre = Motor("torre", -8, 2, 15);
    public static readonly Som Moinho = Motor("moinho", -5, 2.4f, 22);
    public static readonly Som Pa = Golpe("pa", 3, -9, 5, 32);
    public static readonly Som Lote = Golpe("lote", 3, -9, 2, 18, solto: 0, pausa: .3f, cansa: true);
    public static readonly Som Encomenda = Golpe("encomenda", 0, -5, 2.4f, 24, pausa: 1, cansa: true);

    // --- Transporte ---
    public static readonly Som Esteira = Motor("esteira", -11, 1.6f, 13);
    public static readonly Som Item = Golpe("item", 3, -8, 1.8f, 13, solto: .06f, pausa: .1f, cansa: true);
    public static readonly Som Separador = Golpe("separador", 0, -7, 1.8f, 13, pausa: .2f, cansa: true);
    public static readonly Som Ponte = Motor("ponte", -5, 3, 28);
    public static readonly Som GanchoPega = Golpe("gancho_pega", 0, -5, 3, 26, cansa: true);
    public static readonly Som GanchoSolta = Golpe("gancho_solta", 0, -2, 3, 26, cansa: true);
    public static readonly Som Portico = Motor("portico", -5, 3, 34);
    public static readonly Som Graos = Golpe("graos", 0, -8, 2.2f, 20, pausa: 2.2f, cansa: true);
    public static readonly Som AguaNoCano = Motor("agua_tubo", -6, 1.2f, 8);
    public static readonly Som Tubo = Golpe("tubo", 0, -6, 2, 15, solto: .06f, pausa: .25f, cansa: true);
    public static readonly Som Aspersor = Motor("aspersor", -6, 2, 15);
    public static readonly Som Colheita = Golpe("colheita", 3, -1, 2, 17, solto: .05f, pausa: .12f, cansa: true);
    public static readonly Som Caixa = Golpe("caixa", 2, -2, 2.2f, 20, pausa: .3f, cansa: true);
    public static readonly Som Processador = Motor("processador", -8, 1.8f, 11);

    // --- Feira ---
    public static readonly Som Sineta = Golpe("sineta", 0, -5, 4, 34, pausa: 1);
    public static readonly Som Cesta = Golpe("cesta", 3, -5, 2.2f, 18, solto: .06f, pausa: .1f);
    public static readonly Som Roletes = Golpe("roletes", 0, -9, 2.4f, 18, pausa: .9f, cansa: true);
    public static readonly Som FreguesOi = Golpe("fregues_oi", 2, -7, 2.4f, 16, solto: .05f, pausa: .3f);
    public static readonly Som FreguesFeliz = Golpe("fregues_feliz", 2, -6, 2.4f, 18, solto: .05f, pausa: .3f);
    public static readonly Som FreguesTriste = Golpe("fregues_triste", 0, -7, 2.4f, 16, solto: .05f, pausa: .3f);

    // --- Jogador ---
    public static readonly Som PassoNaGrama = Golpe("passo_grama", 5, -9, 2, 12, Pista.Efeitos, .06f);
    public static readonly Som PassoNaTerra = Golpe("passo_terra", 5, -9, 2, 12, Pista.Efeitos, .06f);
    public static readonly Som PassoNaMadeira = Golpe("passo_madeira", 5, -9, 2, 12, Pista.Efeitos, .06f);
    public static readonly Som PassoNaPedra = Golpe("passo_pedra", 4, -10, 2, 12, Pista.Efeitos, .06f);
    public static readonly Som PassoNoVidro = Golpe("passo_vidro", 4, -10, 2, 12, Pista.Efeitos, .06f);
    public static readonly Som PassoNaAgua = Golpe("passo_agua", 4, -9, 2, 12, Pista.Efeitos, .06f);
    public static readonly Som Bracada = Golpe("bracada", 4, -8, 2, 12, Pista.Efeitos, .06f);
    public static readonly Som BracadaFunda = Golpe("bracada_funda", 3, -7, 2, 12, Pista.Efeitos, .06f);
    public static readonly Som EntrarNaAgua = Golpe("entrar_na_agua", 0, -6, 3, 16, Pista.Efeitos, .04f, 1.5f);
    public static readonly Som Mergulhar = Golpe("mergulhar", 0, -4, 3, 16, Pista.Efeitos, .03f, .4f);
    public static readonly Som Emergir = Golpe("emergir", 0, -5, 3, 16, Pista.Efeitos, .03f, .4f);
    public static readonly Som Bolhas = Golpe("bolhas", 3, -12, 2, 10, Pista.Efeitos, .08f);
    public static readonly Som PortaAbre = Golpe("porta_abre", 0, -8, 3, 16, Pista.Efeitos, pausa: .25f);
    public static readonly Som PortaFecha = Golpe("porta_fecha", 0, -4, 3, 16, Pista.Efeitos, pausa: .25f);
    public static readonly Som Machado = Golpe("machado", 3, 0, 6, 40, Pista.Efeitos);
    public static readonly Som Picareta = Golpe("picareta", 3, 0, 6, 40, Pista.Efeitos);
    public static readonly Som Pegar = Golpe("pegar", 3, -3, 6, 40, Pista.Efeitos, 0);
    public static readonly Som Colocar = Golpe("colocar", 3, -2, 6, 40, Pista.Efeitos);
    // Obras pedidas do alto soam no lugar, mas quem pediu sempre as ouve.
    public static readonly Som Construir = Golpe("construir", 0, -4, 60, 200, Pista.Efeitos, 0);
    public static readonly Som ConstruirGrande = Golpe("construir_grande", 0, -2, 60, 200, Pista.Efeitos, 0);
    public static readonly Som Desmontar = Golpe("desmontar", 0, -3, 60, 200, Pista.Efeitos, 0);
    public static readonly Som Plantar = Golpe("plantar", 0, -3, 60, 200, Pista.Efeitos);
    public static readonly Som LigarEsteira = Golpe("ligar_esteira", 0, -2, 60, 200, Pista.Efeitos);
    public static readonly Som LigarTubo = Golpe("ligar_tubo", 0, -2, 60, 200, Pista.Efeitos);
    public static readonly Som Liga = Golpe("interruptor_liga", 0, -4, 60, 200, Pista.Efeitos, 0);
    public static readonly Som Desliga = Golpe("interruptor_desliga", 0, -4, 60, 200, Pista.Efeitos, 0);
    public static readonly Som Girar = Sinal("girar", -5, 3);
    public static readonly Som Arrasto = Sinal("arrasto", -12, 0, .06f, .08f);

    // --- Mochis ---
    public static readonly Som MochiOi = Golpe("mochi_oi", 2, -6, 2.2f, 13, Pista.Dentro, .03f);
    public static readonly Som MochiFeliz = Golpe("mochi_feliz", 2, -5, 2.4f, 15, Pista.Dentro, .03f, .3f);
    public static readonly Som MochiChama = Golpe("mochi_chama", 2, -8, 2.2f, 12, Pista.Dentro, .04f);
    public static readonly Som MochiDorme = Golpe("mochi_dorme", 0, -13, 1.2f, 6, Pista.Dentro, .02f, 1);
    public static readonly Som MochiPulo = Golpe("mochi_pulo", 0, -5, 2.2f, 12, Pista.Dentro, .08f);
    public static readonly Som Comer = Golpe("comer", 2, -6, 1.8f, 11, Pista.Dentro, .06f);
    public static readonly Som Beber = Golpe("beber", 2, -6, 1.8f, 10, Pista.Dentro, .05f);
    public static readonly Som Novelo = Golpe("novelo1", 0, -4, 2.2f, 12, Pista.Dentro, .04f);
    public static readonly Som NoveloFraco = Golpe("novelo2", 0, -8, 2.2f, 12, Pista.Dentro, .06f);
    public static readonly Som Racao = Golpe("racao", 0, -6, 2.2f, 13, Pista.Dentro);
    public static readonly Som Gota = Golpe("gota", 3, -6, 1.6f, 9, Pista.Dentro, .06f);
    public static readonly Som Prato = Golpe("prato", 0, -3, 2.2f, 13, Pista.Dentro, .04f, .2f);
    public static readonly Som Sino = Golpe("sino", 0, -4, 3.5f, 26, Pista.Dentro, 0, 4);

    // --- Sinais, do mais leve ao mais pesado ---
    public static readonly Som Foco = Sinal("foco", -12, 0, .06f);
    public static readonly Som Toque = Sinal("toque", -6, 1);
    public static readonly Som Aba = Sinal("aba", -7, 2);
    public static readonly Som Abrir = Sinal("abrir", -5, 3);
    public static readonly Som Fechar = Sinal("fechar", -6, 3);
    public static readonly Som VistaSobe = Sinal("vista_sobe", -9, 3);
    public static readonly Som VistaDesce = Sinal("vista_desce", -9, 3);
    public static readonly Som Ritmo1 = Sinal("ritmo1", -5, 4);
    public static readonly Som Ritmo3 = Sinal("ritmo3", -5, 4);
    public static readonly Som Pausar = Sinal("pausa", -6, 4);
    public static readonly Som Retomar = Sinal("retoma", -6, 4);
    public static readonly Som Desfazer = Sinal("desfazer", -7, 4);
    public static readonly Som Recusa = Sinal("recusa", -4, 5, .15f);
    public static readonly Som Credito = Sinal("credito", -8, 5, 2.5f, cansa: true);
    public static readonly Som Inspiracao = Sinal("inspiracao", -7, 6, 1);
    public static readonly Som Venda = Sinal("venda", -4, 6, .5f);
    public static readonly Som Salvo = Sinal("salvo", -5, 6);
    public static readonly Som Meta = Sinal("meta", -3, 7);
    public static readonly Som Descoberta = Sinal("descoberta", -2, 8);
    public static readonly Som Objetivo = Sinal("objetivo", -2, 9);
    public static readonly Som Comeco = Sinal("comeco", -3, 10);

    static readonly Som?[] motores = [Serraria, Pedreira, Perfuratriz, Draga, Forno, Montadora, Torre, null, Moinho, Padaria];
    // O som contínuo de uma máquina ligada. O silo não tem motor.
    public static Som? Trabalho(Extrator tipo) => motores[(int)tipo];
    // O golpe que acompanha a animação e quantas vezes ele cai em um lote.
    public static (Som Golpe, int Vezes)? Batidas(Extrator tipo) => tipo switch
    {
        Extrator.Pedreira => (Batida, 12),
        Extrator.Montadora => (Prensa, 8),
        Extrator.Draga => (Balde, 24),
        _ => null
    };
}

// O que toca muito cansa. Cada repetição próxima abaixa o som, e o silêncio devolve o volume.
public struct Habito
{
    const float Memoria = 14, Livres = 2.5f, PorVez = 1.6f, Maximo = 10;
    float vezes;
    public readonly float Db => -Math.Clamp((vezes - Livres) * PorVez, 0, Maximo);
    public void Passar(float dt) => vezes *= MathF.Exp(-dt / Memoria);
    public void Tocar() => vezes++;
}
