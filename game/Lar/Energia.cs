using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace Gearberry;

public enum Tipo { Abrigo, Painel, Bateria, Bomba, Estufa, Cozinha, Oficina }
public enum Recurso { Agua, Broto, Racao, Brinquedo }

public sealed class Maquina
{
    public int Id { get; init; }
    [JsonInclude] public int Celula { get; internal set; }
    public Tipo Tipo { get; init; }
    [JsonInclude] public bool Ativa { get; internal set; } = true;
    [JsonInclude] public int Nivel { get; internal set; } = 1;
    [JsonInclude] public double Progresso { get; internal set; }
    [JsonInclude] internal int Entrada { get; set; }
    [JsonInclude] internal int Saida { get; set; }
    [JsonInclude] internal int UltimoDestino { get; set; }
    // Parte da saída da oficina que levou um componente.
    [JsonInclude] internal int Mecanicos { get; set; }
}

public sealed class Ligacao
{
    public int Origem { get; init; }
    public int Destino { get; init; }
    public Recurso Recurso { get; init; }
    [JsonInclude] public bool Prioritaria { get; internal set; }
    [JsonInclude] public double Fluxo { get; internal set; }
}

public sealed class Fazenda : IJsonOnDeserialized
{
    RedeEsteiras? esteiras;
    public RedeEsteiras Esteiras { get => esteiras ??= new(); init => esteiras=value ?? throw new System.Text.Json.JsonException(); }
    Tubulacao? tubos;
    public Tubulacao Tubos { get => tubos ??= new(); init => tubos=value ?? throw new System.Text.Json.JsonException(); }

    Bebedouro? bebedouro;
    public Bebedouro Bebedouro { get => bebedouro ??= new(); init => bebedouro=value ?? throw new System.Text.Json.JsonException(); }
    Industria? industria;
    public Industria Industria { get => industria ??= new(); init => industria=value ?? throw new System.Text.Json.JsonException(); }
    Mesa? mesa;
    public Mesa Mesa { get => mesa ??= new(); init => mesa=value ?? throw new System.Text.Json.JsonException(); }
    Feira? feira;
    public Feira Feira { get => feira ??= new(); init => feira=value ?? throw new System.Text.Json.JsonException(); }
    Decoracao? decoracao;
    public Decoracao Decoracao { get => decoracao ??= new(); init => decoracao=value ?? throw new System.Text.Json.JsonException(); }

    void IJsonOnDeserialized.OnDeserialized()
    {
        if(industria==null && Bolsa!=null) Industria.Importar(Bolsa);
        if(pesquisa==null && Bolsa!=null && Celeiro!=null) Pesquisa.Importar(Refeicoes,Brinquedos,Celeiro.Rapido,Bolsa.Motores);
        // Ausência indica uma partida anterior. Uma rede vazia explícita deve permanecer vazia.
        if(tubos==null && Horta is { Etapa: >= MontagemRural.Aspersores } &&
            Linha?.Modulos is { Count: < Logistica.Maximo } && Linha.Modulos.TrueForAll(m=>m!=null))
            Tubos.Importar(Linha);
        if(esteiras==null && Horta is { Etapa: MontagemRural.Completa } &&
            Linha?.Modulos is { Count: < Logistica.Maximo } && Linha.Modulos.TrueForAll(m=>m!=null))
            Esteiras.Importar(Linha);
        if(Linha?.Modulos is { Count: < Logistica.Maximo } && Linha.Modulos.TrueForAll(m=>m!=null))
            Linha.Migrar(this);
    }

    public const int Colunas = 10, Linhas = 7;
    internal const int LimiteEntrada = 6;
    const int LimiteSaida = 3;
    const double Passo = 1.0 / Logistica.MetrosPorSegundo;

    record Modelo(string Nome, string Receita, int Custo, int Etapa, Recurso? Entrada = null,
        int Quantidade = 0, Recurso? Saida = null, int Segundos = 0);

    static readonly Dictionary<Tipo, Modelo> Catalogo = new()
    {
        [Tipo.Abrigo] = new("Abrigo", "Recebe água, ração e brinquedos", 0, 0),
        [Tipo.Painel] = new("Painel", "+4 energia/s com sol", 20, 0),
        [Tipo.Bateria] = new("Bateria", "Guarda 100 de energia", 20, 1),
        [Tipo.Bomba] = new("Bomba", "1 água a cada 4 s", 15, 0, Saida: Recurso.Agua, Segundos: 4),
        [Tipo.Estufa] = new("Estufa", "1 água → 1 broto em 6 s", 20, 1, Recurso.Agua, 1, Recurso.Broto, 6),
        [Tipo.Cozinha] = new("Cozinha", "2 brotos → 1 ração em 10 s", 25, 1, Recurso.Broto, 2, Recurso.Racao, 10),
        [Tipo.Oficina] = new("Oficina", "3 brotos → 1 brinquedo em 12 s", 25, 2, Recurso.Broto, 3, Recurso.Brinquedo, 12)
    };

    record Pedido(string Nome, int Agua, int Racoes, int Brinquedos, int RacoesMin, int BrinquedosMin,
        int Premio, string Dica);

    static readonly Pedido[] Pedidos =
    [
        new("Água para o abrigo", 6, 0, 0, 0, 0, 65, "Instale painel e bomba. Ligue a bomba ao abrigo."),
        new("Primeira refeição", 0, 6, 0, 0, 0, 65, "Ligue bomba → estufa → cozinha → abrigo."),
        new("Hora de brincar", 0, 4, 4, 0, 0, 100, "Divida os brotos entre cozinha e oficina."),
        new("Mesa para dois", 0, 14, 8, 6, 4, 80, "Amplie as estufas e a água. Veja os últimos 60 s."),
        new("Café reforçado", 0, 22, 10, 9, 4, 80, "Aumente o nível da cozinha e priorize os brotos."),
        new("Brinquedoteca", 0, 16, 21, 7, 8, 85, "Dê mais brotos às oficinas e aumente a produção."),
        new("Piquenique", 0, 27, 22, 12, 8, 85, "Alimente a cozinha e guarde energia para a chuva."),
        new("Banquete", 0, 35, 24, 13, 9, 90, "Mais cozinhas precisam de mais brotos e água."),
        new("Feira de brinquedos", 0, 30, 36, 11, 13, 100, "Reparta os brotos e amplie as oficinas."),
        new("Festa dos Mochis", 0, 46, 38, 16, 14, 120, "Equilibre os dois pedidos nos últimos 60 s.")
    ];

    public Inventario Bolsa { get; init; } = new();
    public Logistica Linha { get; init; } = new();
    public string? PodeExpandir(Terreno local)
    {
        if (Horta.Etapa != MontagemRural.Completa) return "Monte o poço e a estufa primeiro.";
        if (Linha.Total>=Logistica.Maximo) return "Limite de 200 estufas atingido.";
        if (!local.Valido()) return "Fora dos limites da fazenda.";
        if (!Linha.Cabe(local)) return "Muito perto de outra estufa.";
        if (!Industria.Livre(local)) return "Há uma máquina ou esteira neste lugar.";
        if (Decoracao.Ocupa(Estufa(local))) return HaEnfeite;
        if (!Bolsa.Construida) return "Construa a bancada com H e E.";
        if (Bolsa.Lotes(Inventario.Estufa)==0) return "Faltam tábuas ou pedras.";
        return null;
    }

    public string? Expandir(Terreno local)
    {
        if (PodeExpandir(local) is {} motivo) return motivo;
        if (Bolsa.GastarEstufas(1) is { } erro) return erro;
        var modulo = new Irrigacao { Local=local };
        for (int j = 0; j < 3; j++) modulo.UsarPoco();
        modulo.UsarEstufa();
        modulo.UsarEstufa();
        Linha.Modulos.Add(modulo);
        return null;
    }

    const string HaEnfeite = "Há um enfeite neste lugar.";
    static Area Estufa(Terreno local) => Area.Em(local.X,local.Z,2.45f,2.45f);

    // Estufas, enfeites e esteiras altas também ocupam lugar. Os canos passam por baixo do piso.
    string? Vizinhanca(Obra nova)
    {
        for (int i=0;i<Linha.Modulos.Count;i++)
        {
            var estufa=Estufa(Linha.Local(i));
            if (estufa.Cruza(nova.Planta) || Array.Exists(nova.Portas,p=>estufa.Tem(p))) return "Muito perto de uma estufa.";
        }
        if (Decoracao.Ocupa(nova.Planta,nova.Portas)) return HaEnfeite;
        if (nova.Alta) foreach (var c in Esteiras.Canos)
            if (nova.Planta.Tem(c.A) || nova.Planta.Tem(c.B)) return "Uma esteira da fazenda passa por cima daqui.";
        return null;
    }

    const string SemBancada = "Construa a bancada com H e E.";

    public string? PodeMontar(Extrator tipo,Terreno local)
    {
        if (!Bolsa.Construida) return SemBancada;
        if (Industria.PodeMontar(tipo,local) is {} erro) return erro;
        if (Industria.VagaEm(local.X,local.Z)==null && Vizinhanca(new MaquinaMina { Tipo=tipo,Local=local }.Obra) is {} vizinho) return vizinho;
        return Bolsa.Lotes(Inventario.Projeto(tipo).Instalacao)==0 ? "Faltam materiais para esta máquina." : null;
    }

    public string? Montar(Extrator tipo,Terreno local)
    {
        if ((PodeMontar(tipo,local) ?? Bolsa.Pagar(Inventario.Projeto(tipo).Instalacao)) is {} erro) return erro;
        Industria.Montar(tipo,local);
        return null;
    }

    // Desmontar devolve o custo, os insumos e a produção guardada. Mudar de ideia não custa nada.
    public string? Desmontar(int id)
    {
        if (Industria.PorId(id) is not {} m) return "Máquina inexistente.";
        Bolsa.Devolver(Inventario.Projeto(m.Tipo).Instalacao);
        Esvaziar(m);
        Bolsa.Guardar(m.Produto.Tipo,m.Saida);
        Industria.Desmontar(m);
        Industria.Recolher(Bolsa);
        return null;
    }

    public string? PodeErguer(Terreno local)
    {
        if (!Bolsa.Construida) return SemBancada;
        if (Industria.PodeErguer(local) is {} erro) return erro;
        return Vizinhanca(new Galpao { Local=local }.Obra) ?? (Bolsa.Lotes(Inventario.Galpao)==0 ? "Faltam materiais para o galpão." : null);
    }

    public string? Erguer(Terreno local)
    {
        if ((PodeErguer(local) ?? Bolsa.Pagar(Inventario.Galpao)) is {} erro) return erro;
        Industria.Erguer(local);
        return null;
    }

    // O que estava no balcão e no gancho volta para o inventário.
    public string? Demolir(int id)
    {
        if (Industria.GalpaoPorId(id) is not {} g) return "Galpão inexistente.";
        if (Industria.Maquinas.Exists(m=>m.Galpao==id)) return "Desmonte antes as máquinas de dentro.";
        Bolsa.Devolver(Inventario.Galpao);
        foreach (var (tipo,n) in g.Estoque) Bolsa.Guardar(tipo,n);
        if (g.Ponte is { Carga: >0 } v) Bolsa.Guardar(v.Tipo,v.Carga);
        Industria.Demolir(g);
        Industria.Recolher(Bolsa);
        return null;
    }

    public string? PodePlantar(Lavoura nova)
    {
        if (!Bolsa.Construida) return SemBancada;
        if ((Industria.PodePlantar(nova) ?? Vizinhanca(nova.Obra)) is {} erro) return erro;
        return Bolsa.Lotes(nova.Custo)==0 ? "Faltam materiais para este campo." : null;
    }

    public string? Plantar(Lavoura nova)
    {
        if ((PodePlantar(nova) ?? Bolsa.Pagar(nova.Custo)) is {} erro) return erro;
        Industria.Plantar(nova);
        return null;
    }

    public string? Arrancar(int id)
    {
        if (Industria.LavouraPorId(id) is not {} l) return "Campo inexistente.";
        Bolsa.Devolver(l.Custo);
        Bolsa.Guardar(Insumo.Trigo,l.Saida);
        Industria.Arrancar(l);
        Industria.Recolher(Bolsa);
        return null;
    }

    // Leva para o inventário o que o pórtico já guardou.
    public int Colher(int id)
    {
        if (Industria.LavouraPorId(id) is not {} l || !Bolsa.Guardar(Insumo.Trigo,l.Saida)) return 0;
        int n=l.Saida;
        l.Saida=0;
        return n;
    }

    // Quanto do inventário ainda cabe na mesa dos Mochis.
    public int PodeServir()
    {
        int n=0;
        foreach (var tipo in Mesa.Cardapio) n+=Math.Min(Mesa.Limite-Mesa.Quantidade(tipo),Bolsa.Quantidade(tipo));
        return n;
    }

    public int Servir()
    {
        int n=0;
        foreach (var tipo in Mesa.Cardapio)
            while (Bolsa.Quantidade(tipo)>0 && Mesa.Receber(tipo)) { Bolsa.Retirar(tipo,1); n++; }
        return n;
    }

    // Quanto do inventário completa as cestas de quem espera na feira.
    public int PodeEntregar() => Feira.Bens.Sum(tipo=>Math.Min(Feira.Falta(tipo),Bolsa.Quantidade(tipo)));
    public int Entregar() => Feira.Entregar(this);
    public string? Dispensar(int numero) => Feira.Dispensar(numero,Bolsa);

    // --- Enfeites ---

    public string? PodeComprar(Enfeite tipo,int quantos=1) =>
        Decoracao.Total+quantos>Decoracao.Maximo ? $"Limite de {Decoracao.Maximo} enfeites atingido." :
        Creditos<quantos*Adorno.Preco(tipo) ? "Créditos insuficientes." : null;

    public string? Comprar(Enfeite tipo,int quantos=1)
    {
        if (PodeComprar(tipo,quantos) is {} erro) return erro;
        Creditos-=quantos*Adorno.Preco(tipo);
        Decoracao.Somar(tipo,quantos);
        return null;
    }

    // A loja aceita de volta pelo mesmo preço, para um enfeite nunca deixar a produção sem créditos.
    public string? Devolver(Enfeite tipo,int quantos=1)
    {
        if (Decoracao.Quantidade(tipo)<quantos) return "Nenhum no estoque.";
        Creditos+=quantos*Adorno.Preco(tipo);
        Decoracao.Somar(tipo,-quantos);
        return null;
    }

    public string? PodeEnfeitar(Adorno novo)
    {
        if (Decoracao.Quantidade(novo.Tipo)==0) return "Nenhum no estoque. A loja fica na feira.";
        if ((Decoracao.Espaco(novo) ?? Industria.Espaco(novo)) is {} erro) return erro;
        for (int i=0;i<Linha.Modulos.Count;i++)
        {
            var t=Linha.Local(i);
            if (Estufa(t).Cruza(novo.Planta)) return "Muito perto de uma estufa.";
            var porta=Area.Girar(0,3,t.Giro);
            if (novo.Esbarra(t.X+porta.X,t.Z+porta.Z,.5f)) return "Deixe livre a porta da estufa.";
        }
        if (novo.Alto && Esteiras.Canos.Any(c=>novo.Arredores.Tem(c.A) || novo.Arredores.Tem(c.B))) return "Uma esteira da fazenda passa por cima daqui.";
        return null;
    }

    public string? Enfeitar(Adorno novo)
    {
        if (PodeEnfeitar(novo) is {} erro) return erro;
        Decoracao.Por(novo);
        return null;
    }

    // Do terreno para o estoque, sem custo.
    public string? Recolher(Adorno posto) => Decoracao.Tirar(posto) ? null : "Nenhum enfeite neste lugar.";

    void Esvaziar(MaquinaMina m)
    {
        foreach (var (tipo,n) in m.Entrada) Bolsa.Guardar(tipo,n);
        m.Entrada.Clear();
    }

    // Trocar a receita conserva o progresso e devolve o que estava guardado.
    public string? TrocarReceita(int id)
    {
        if (Industria.PorId(id) is not { TemOutraReceita: true } m) return "Esta máquina tem uma receita só.";
        Esvaziar(m);
        Bolsa.Guardar(m.Produto.Tipo,m.Saida);
        m.Saida=0;
        m.Segunda=!m.Segunda;
        Industria.MudouReceita();
        return null;
    }

    // O que E faria agora: recolher a saída e completar as entradas com o inventário.
    // Do silo, E só retira. O trigo devolvido voltaria para as mãos no toque seguinte.
    public (int recolher,int abastecer) Manual(MaquinaMina m)
    {
        int n=0;
        if (!m.Armazena) foreach (var item in m.Lote.Entradas) n+=Math.Min(m.Limite(item.Tipo)-m.Guardado(item.Tipo),Bolsa.Quantidade(item.Tipo));
        return (m.Saida,n);
    }

    public (int recolher,int abastecer) Atender(int id) => Industria.PorId(id) is {} m ? Atender(m) : default;
    public (int recolher,int abastecer) Atender(MaquinaMina m)
    {
        var feito=Manual(m);
        if (Bolsa.Guardar(m.Produto.Tipo,m.Saida)) m.Saida=0;
        if (!m.Armazena) foreach (var item in m.Lote.Entradas)
            while (Bolsa.Quantidade(item.Tipo)>0 && m.Receber(item.Tipo)) Bolsa.Retirar(item.Tipo,1);
        return feito;
    }

    // No balcão do galpão, E leva os produtos prontos e traz matéria-prima para a ponte.
    public (int recolher,int abastecer) Manual(Galpao g)
    {
        var dentro=Industria.Dentro(g);
        int sai=0, entra=0;
        foreach (var tipo in Enum.GetValues<Insumo>())
        {
            sai+=g.Sobra(dentro,tipo);
            entra+=Math.Min(g.Cabe(dentro,tipo),Bolsa.Quantidade(tipo));
        }
        return (sai,entra);
    }

    public (int recolher,int abastecer) Atender(Galpao g)
    {
        var feito=Manual(g);
        var dentro=Industria.Dentro(g);
        foreach (var tipo in Enum.GetValues<Insumo>())
        {
            int sai=g.Sobra(dentro,tipo), entra=Math.Min(g.Cabe(dentro,tipo),Bolsa.Quantidade(tipo));
            if (sai>0 && Bolsa.Guardar(tipo,sai)) g.Tirar(tipo,sai);
            if (entra<=0) continue;
            Bolsa.Retirar(tipo,entra);
            g.Guardar(tipo,entra);
        }
        return feito;
    }

    public int RecolherVolumes() => Industria.Recolher(Bolsa);

    public Central Central { get; init; } = new();
    public Celeiro Celeiro { get; init; } = new();
    Pesquisa? pesquisa;
    public Pesquisa Pesquisa { get => pesquisa ??= new(); init => pesquisa=value ?? throw new System.Text.Json.JsonException(); }

    public string? PodePesquisar(Descoberta d)
    {
        var p=Pesquisa.Projeto(d);
        if (Pesquisa.Tem(d)) return "Descoberta concluída.";
        if (Pesquisa.Requer(d) is {} antes && !Pesquisa.Tem(antes)) return $"Requer {Pesquisa.Projeto(antes).Nome.ToLowerInvariant()}.";
        int ideias=p.Inspiracao-Pesquisa.Inspiracao, pecas=p.Componentes-Bolsa.Quantidade(Insumo.Componente);
        if (ideias<=0 && pecas<=0) return null;
        string falta=ideias>0 ? $"{ideias} de inspiração" : "";
        if (pecas>0) falta+=(falta=="" ? "" : " e ")+$"{pecas} componente{(pecas==1 ? "" : "s")}";
        return $"Falta {falta}.";
    }

    public string? Pesquisar(Descoberta d)
    {
        if (PodePesquisar(d) is {} erro) return erro;
        Bolsa.Retirar(Insumo.Componente,Pesquisa.Projeto(d).Componentes);
        Pesquisa.Concluir(d);
        if (d==Descoberta.SaidaRapida) Celeiro.Acelerar();
        if (d==Descoberta.Motores) Bolsa.Motorizar();
        return null;
    }

    public Irrigacao Horta { get; init; } = new();
    public List<Maquina> Maquinas { get; init; } = [new() { Id = 1, Tipo = Tipo.Abrigo, Celula = 54 }];
    public List<Ligacao> Ligacoes { get; init; } = [];
    [JsonInclude] public int Creditos { get; private set; } = 45;
    [JsonInclude] public int Etapa { get; private set; }
    [JsonInclude] public int Agua { get; private set; }
    [JsonInclude] public int Refeicoes { get; private set; }
    [JsonInclude] public int Brinquedos { get; private set; }
    [JsonInclude] public double Tempo { get; private set; }
    [JsonInclude] public double Energia { get; private set; }
    [JsonInclude] internal int ProximoId { get; set; } = 2;
    [JsonInclude] internal double Fracao { get; set; }
    [JsonInclude] internal int RacoesPedido { get; set; }
    [JsonInclude] internal int BrinquedosPedido { get; set; }
    [JsonInclude] internal List<double> RacoesRecentes { get; set; } = [];
    [JsonInclude] internal List<double> BrinquedosRecentes { get; set; } = [];

    [JsonIgnore] public bool Chuva => Tempo % 100 >= 80;
    [JsonIgnore] public bool Concluida => Etapa == Pedidos.Length;
    [JsonIgnore] public double Capacidade => 100 * Unidades(Tipo.Bateria);
    [JsonIgnore] public double Geracao => Chuva ? 0 : 4 * Unidades(Tipo.Painel);
    [JsonIgnore] public double Consumo => Demanda(Central.SuspenderOficinas(this));
    double Demanda(bool suspender) => Maquinas.Where(m => PodeProduzir(m, suspender)).Sum(m => m.Nivel);
    // A meta de refeições continua acima das políticas do distribuidor.
    Divisao Politica => Central.FaltamRacoes() ? Divisao.Preferencia : Linha.Modo;
    public Maquina? ProximaEntrega() => Celeiro.Destino(Maquinas, Central.Efetiva(), Central.SuspenderOficinas(this), Politica);
    int Unidades(Tipo tipo) => Maquinas.Where(m => m.Ativa && m.Tipo == tipo).Sum(m => m.Nivel);

    Pedido Atual => Pedidos[Etapa];
    [JsonIgnore] public string Objetivo => Concluida ? "Festa completa!" : Atual.Nome;
    [JsonIgnore] public string Dica => !Concluida ? Atual.Dica : Mesa.Proxima is {} meta ? $"{meta.Nome}: {meta.Dica}" :
        Feira.Aberta && Feira.ParaOutroLugar == 0 && Decoracao.Total == 0 ? "Gaste os créditos na loja de enfeites, ao lado da barraca da feira." : Feira.Dica;
    [JsonIgnore] public int Premio => Concluida ? 0 : Atual.Premio;
    [JsonIgnore] public string Libera => Etapa switch
    {
        0 => "estufa, cozinha e bateria",
        1 => "oficina",
        2 => "melhorias",
        _ => ""
    };
    [JsonIgnore] public string Recompensa => Concluida ? "Todos os pedidos entregues" :
        $"+{Premio} créditos" + (Libera == "" ? "" : $" · {Libera}");

    [JsonIgnore] public string Progresso
    {
        get
        {
            if (Concluida) return $"{Refeicoes} rações · {Brinquedos} brinquedos";
            if (Etapa == 0) return $"{Agua}/{Atual.Agua} águas";
            string texto = $"{RacoesPedido}/{Atual.Racoes} rações";
            if (Atual.Brinquedos > 0) texto += $" · {BrinquedosPedido}/{Atual.Brinquedos} brinquedos";
            if (Atual.RacoesMin > 0)
                texto += $"\n60 s · {RacoesRecentes.Count}/{Atual.RacoesMin} rações · {BrinquedosRecentes.Count}/{Atual.BrinquedosMin} brinquedos";
            return texto;
        }
    }

    public static string Nome(Tipo tipo) => Catalogo[tipo].Nome;
    public static string Receita(Tipo tipo) => Catalogo[tipo].Receita;
    public static int Custo(Tipo tipo) => Catalogo[tipo].Custo;
    public bool Liberada(Tipo tipo) => Catalogo.TryGetValue(tipo, out var modelo) && Etapa >= modelo.Etapa;
    public Maquina? Em(int celula) => Maquinas.Find(m => m.Celula == celula);
    internal Maquina? PorId(int id) => Maquinas.Find(m => m.Id == id);
    static bool NoMapa(int celula) => celula >= 0 && celula < Linhas * Colunas;

    public string? Instalar(Tipo tipo, int celula)
    {
        if (!Liberada(tipo) || tipo == Tipo.Abrigo) return "Máquina indisponível.";
        if (!NoMapa(celula) || Em(celula) != null) return "Escolha um espaço livre.";
        if (Creditos < Custo(tipo)) return "Créditos insuficientes.";
        Maquinas.Add(new() { Id = ProximoId++, Tipo = tipo, Celula = celula });
        Creditos -= Custo(tipo);
        return null;
    }

    public string? Mover(int id, int celula)
    {
        if (PorId(id) is not {} m) return "Selecione uma máquina.";
        if (!NoMapa(celula) || Em(celula) is {} outra && outra != m) return "Escolha um espaço livre.";
        m.Celula = celula;
        return null;
    }

    public string? Remover(int id)
    {
        if (PorId(id) is not {} m || m.Tipo == Tipo.Abrigo) return "O abrigo fica na fazenda.";
        Ligacoes.RemoveAll(l => l.Origem == id || l.Destino == id);
        Celeiro.Cancelar(id);
        Maquinas.Remove(m);
        Creditos += m.Nivel * Custo(m.Tipo);
        Energia = Math.Min(Energia, Capacidade);
        return null;
    }

    public string? Alternar(int id)
    {
        if (PorId(id) is not {} m || m.Tipo == Tipo.Abrigo) return "O abrigo fica sempre ativo.";
        m.Ativa = !m.Ativa;
        Energia = Math.Min(Energia, Capacidade);
        return null;
    }

    public int CustoMelhoria(Maquina m) => Etapa >= 3 && m.Nivel < 3 ? Custo(m.Tipo) : 0;

    public string? Melhorar(int id)
    {
        if (PorId(id) is not {} m || CustoMelhoria(m) == 0) return "Melhoria indisponível.";
        if (Creditos < CustoMelhoria(m)) return "Créditos insuficientes.";
        Creditos -= CustoMelhoria(m);
        m.Nivel++;
        return null;
    }

    public bool Compativel(int origem, int destino) =>
        PorId(origem) is {} de && PorId(destino) is {} para && Catalogo[de.Tipo].Saida is {} recurso &&
        (para.Tipo == Tipo.Abrigo ? recurso != Recurso.Broto : Catalogo[para.Tipo].Entrada == recurso);

    Ligacao? Canal(int origem, int destino) => Ligacoes.Find(l => l.Origem == origem && l.Destino == destino);

    public string? Ligar(int origem, int destino)
    {
        if (!Compativel(origem, destino)) return "Entrada incompatível com a saída.";
        if (Canal(origem, destino) != null) return "Já existe uma ligação.";
        Ligacoes.Add(new() { Origem = origem, Destino = destino, Recurso = Catalogo[PorId(origem)!.Tipo].Saida!.Value });
        return null;
    }

    public string? Desligar(int origem, int destino)
    {
        if (Canal(origem, destino) is not {} l) return "Ligação inexistente.";
        Ligacoes.Remove(l);
        return null;
    }

    public string? Priorizar(int origem, int destino)
    {
        if (Canal(origem, destino) is not {} l) return "Ligação inexistente.";
        l.Prioritaria = !l.Prioritaria;
        return null;
    }

    internal bool PodeProduzir(Maquina m) => PodeProduzir(m, Central.SuspenderOficinas(this));
    static bool PodeProduzir(Maquina m, bool suspender) => m.Ativa &&
        !(suspender && m.Tipo == Tipo.Oficina) && m.Saida < LimiteSaida &&
        Catalogo[m.Tipo] is { Segundos: > 0 } modelo && m.Entrada >= modelo.Quantidade;

    public string Situacao(Maquina m)
    {
        if (!m.Ativa) return "Desligada";
        if (m.Tipo == Tipo.Oficina && Central.SuspenderOficinas(this)) return "Pausa da torre";
        if (m.Tipo == Tipo.Abrigo) return "Recebendo entregas";
        if (m.Tipo == Tipo.Painel) return Chuva ? "Sem sol" : $"Gerando {4 * m.Nivel}/s";
        if (m.Tipo == Tipo.Bateria) return Energia == Capacidade ? "Cheia" :
            Geracao > Consumo ? "Carregando" : Energia == 0 ? "Vazia" : Geracao < Consumo ? "Fornecendo energia" : "Em reserva";
        if (m.Saida == LimiteSaida) return "Saída cheia";
        if (!PodeProduzir(m)) return m.Tipo == Tipo.Estufa ? "Falta água" : "Faltam brotos";
        if (Energia == 0 && Geracao < Consumo) return Geracao == 0 ? "Sem energia" : "Pouca energia";
        return "Produzindo";
    }

    public string Estoque(Maquina m) => m.Tipo switch
    {
        Tipo.Painel => $"+{4 * m.Nivel}/s ao sol",
        Tipo.Bateria => $"Reserva total {Energia:0}/{Capacidade:0}",
        Tipo.Abrigo => $"{Agua} águas · {Refeicoes} rações",
        Tipo.Bomba => $"Água {m.Saida}/{LimiteSaida}",
        _ => $"{(m.Tipo == Tipo.Estufa ? "Água" : "Brotos")} {m.Entrada}/{LimiteEntrada} · Saída {m.Saida}/{LimiteSaida}"
    };

    public void Avancar(double dt)
    {
        if (!double.IsFinite(dt) || dt <= 0) return;
        Fracao += dt;
        while (Fracao >= Passo - 1e-9)
        {
            Fracao = Math.Max(0, Fracao - Passo);
            // A carga pode cruzar o limite neste passo. Demanda e produção usam a mesma decisão.
            bool suspender = Central.SuspenderOficinas(this);
            double demanda = Demanda(suspender);
            double disponivel = Energia + Passo * Geracao;
            double usado = Math.Min(disponivel, demanda * Passo);
            Energia = Math.Min(Capacidade, disponivel - usado);
            // O que não coube nas baterias se perderia. As torres de cultivo vivem dessa parte.
            double sobra = disponivel - usado - Energia;
            bool chuva = Chuva;
            Tempo += Passo;
            Bolsa.Avancar(Passo);
            Industria.Avancar(this, Passo, sobra, chuva);
            Linha.Avancar(this, Passo, chuva);
            if (Bebedouro.Avancar(Passo, chuva, this)) Pesquisa.Inspirar(Pesquisa.PorRodada);
            Pesquisa.Inspirar(Mesa.Avancar(Passo, this));
            Feira.Avancar(Passo, this);
            foreach (var l in Ligacoes) l.Fluxo = Math.Max(0, l.Fluxo - Passo);
            foreach (var m in Maquinas)
            {
                if (!PodeProduzir(m, suspender)) continue;
                var modelo = Catalogo[m.Tipo];
                m.Progresso += usado / demanda * m.Nivel / modelo.Segundos;
                if (m.Progresso < 1 - 1e-9) continue;
                m.Progresso = Math.Max(0, m.Progresso - 1);
                m.Entrada -= modelo.Quantidade;
                m.Saida++;
                // Sem componentes a oficina continua com o brinquedo comum.
                if (m.Tipo == Tipo.Oficina && Pesquisa.Mecanicos && Bolsa.Quantidade(Insumo.Componente) > 0)
                {
                    Bolsa.Retirar(Insumo.Componente, 1);
                    m.Mecanicos++;
                }
            }
            foreach (var m in Maquinas)
                if (m.Ativa && m.Saida > 0 && !(suspender && m.Tipo == Tipo.Oficina)) Distribuir(m, suspender);
            Central.Entregas.RemoveAll(t => t <= Tempo - 60);
            Celeiro.Avancar(Passo, Maquinas, Central.Efetiva(), suspender, Politica);
            ConferirPedido();
        }
    }

    internal DestinoBroto ReceberBroto(bool enviarRede, int origem)
    {
        if (enviarRede)
        {
            if (!Esteiras.Ligada(Linha,origem)) return DestinoBroto.Aguardar;
            if (!Central.VenderExcedente || Celeiro.Estoque + Linha.EmTransito.Count < Celeiro.Capacidade)
                return Linha.Embarcar(this, origem) ? DestinoBroto.Celeiro : DestinoBroto.Aguardar;
            Central.Vendidos++;
        }
        if (!Pesquisa.Trocar) Creditos++;
        else if (Pesquisa.ReceberBroto()) Bolsa.Guardar(Insumo.Componente, 1);
        return DestinoBroto.Venda;
    }

    void Distribuir(Maquina m, bool suspender)
    {
        Ligacao? melhor = null;
        int distancia = int.MaxValue;
        foreach (var l in Ligacoes)
        {
            if (l.Origem != m.Id || PorId(l.Destino) is not { Ativa: true, Entrada: < LimiteEntrada } alvo ||
                suspender && alvo.Tipo == Tipo.Oficina) continue;
            int ordemCircular = l.Destino > m.UltimoDestino ? l.Destino - m.UltimoDestino :
                ProximoId - m.UltimoDestino + l.Destino;
            if (melhor == null || l.Prioritaria && !melhor.Prioritaria ||
                l.Prioritaria == melhor.Prioritaria && ordemCircular < distancia)
            {
                melhor = l;
                distancia = ordemCircular;
            }
        }
        if (melhor == null) return;
        m.Saida--;
        m.UltimoDestino = melhor.Destino;
        melhor.Fluxo = 1;
        var destino = PorId(melhor.Destino)!;
        if (destino.Tipo != Tipo.Abrigo) destino.Entrada++;
        else if (melhor.Recurso == Recurso.Agua)
        {
            Agua++;
            Bebedouro.Receber();
        }
        else if (melhor.Recurso == Recurso.Racao)
        {
            Refeicoes++;
            Pesquisa.Inspirar(Pesquisa.PorRacao);
            RacoesPedido++;
            RacoesRecentes.Add(Tempo);
            Central.Entregas.Add(Tempo);
        }
        else
        {
            Brinquedos++;
            Pesquisa.Inspirar(m.Mecanicos > 0 ? Pesquisa.PorMecanico : Pesquisa.PorBrinquedo);
            if (m.Mecanicos > 0) m.Mecanicos--;
            BrinquedosPedido++;
            BrinquedosRecentes.Add(Tempo);
        }
    }

    internal void Premiar(int creditos) => Creditos += creditos;

    void ConferirPedido()
    {
        RacoesRecentes.RemoveAll(t => t <= Tempo - 60);
        BrinquedosRecentes.RemoveAll(t => t <= Tempo - 60);
        if (Concluida || Agua < Atual.Agua || RacoesPedido < Atual.Racoes || BrinquedosPedido < Atual.Brinquedos ||
            RacoesRecentes.Count < Atual.RacoesMin || BrinquedosRecentes.Count < Atual.BrinquedosMin) return;
        Creditos += Atual.Premio;
        Etapa++;
        RacoesPedido = BrinquedosPedido = 0;
        RacoesRecentes.Clear();
        BrinquedosRecentes.Clear();
    }

    [JsonIgnore] public bool Valida =>
        Esteiras.Valida() && Tubos.Valida() && Bebedouro.Valido && Mesa.Valida && Feira.Valida && Decoracao.Valida && Bolsa != null && Bolsa.Valido(Tempo) && Industria.Valida(Bolsa.Construida) && Celeiro != null && Pesquisa.Valida(Celeiro.Rapido, Bolsa.Motores) &&
        (Industria.Filtros.Count == 0 || Pesquisa.Tem(Descoberta.Separador)) && (Industria.Elevadas.Count == 0 || Pesquisa.Tem(Descoberta.EsteiraElevada)) &&
        Horta is { Valida: true } && Central != null && Central.Valida(Horta, Tempo, Refeicoes) && Linha != null && Linha.Valida(this) &&
        Etapa >= 0 && Etapa <= Pedidos.Length && Creditos >= 0 && Agua >= 0 && Refeicoes >= 0 && Brinquedos >= 0 &&
        Tempo >= 0 && double.IsFinite(Tempo) && Fracao is >= 0 and < Passo &&
        Maquinas is { Count: > 0 and <= Colunas * Linhas } && Ligacoes != null &&
        Maquinas.All(m => m != null && m.Id >= 1 && m.Id < ProximoId && NoMapa(m.Celula) && Liberada(m.Tipo) &&
            (m.Id == 1 ? m.Tipo == Tipo.Abrigo && m.Ativa && m.Nivel == 1 : m.Tipo != Tipo.Abrigo) &&
            m.Nivel is >= 1 and <= 3 && (Etapa >= 3 || m.Nivel == 1) && m.Progresso is >= 0 and < 1 &&
            m.Entrada is >= 0 and <= LimiteEntrada && m.Saida is >= 0 and <= LimiteSaida &&
            m.Mecanicos >= 0 && m.Mecanicos <= (m.Tipo == Tipo.Oficina ? m.Saida : 0)) &&
        (Celeiro.Alvo == 0 || Celeiro.Estoque > 0 && PorId(Celeiro.Alvo)?.Tipo is Tipo.Cozinha or Tipo.Oficina) &&
        PorId(1) != null && Maquinas.DistinctBy(m => m.Id).Count() == Maquinas.Count &&
        Maquinas.DistinctBy(m => m.Celula).Count() == Maquinas.Count && Energia >= 0 && Energia <= Capacidade &&
        Ligacoes.All(l => l != null && Compativel(l.Origem, l.Destino) &&
            l.Recurso == Catalogo[PorId(l.Origem)!.Tipo].Saida && l.Fluxo is >= 0 and <= 1) &&
        Ligacoes.DistinctBy(l => (l.Origem, l.Destino)).Count() == Ligacoes.Count &&
        RacoesPedido >= 0 && RacoesPedido <= Refeicoes && BrinquedosPedido >= 0 && BrinquedosPedido <= Brinquedos &&
        RacoesRecentes != null && BrinquedosRecentes != null &&
        RacoesRecentes.All(t => t > Tempo - 60 && t <= Tempo) && BrinquedosRecentes.All(t => t > Tempo - 60 && t <= Tempo);
}
