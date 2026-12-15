using System;
using System.Collections.Generic;
using System.Linq;

// O intervalo fixo evita perder produção ao variar a taxa de quadros.
public sealed class Fluxo
{
    public const int Hz = 30;
    // Macieira, coletor e depósito em maçãs/min, demais em porções/min.
    public static readonly int[] Ritmo = { 60, 30, 15, 15, 15 };
    public sealed class Posto
    {
        public readonly Estacao Unidade;
        public readonly List<int> Saidas = new();
        public readonly int Ciclo, Lote, Capacidade;
        public int Estoque, Reservas, Prontas, Decorrido, Proximo, Total;
        public int Ocupadas => Estoque + Reservas + (Unidade.Tipo == 2 ? Prontas : 0);
        public bool Bloqueado => Prontas > 0;
        public float Progresso => (float)Decorrido / Ciclo;
        public Posto(Estacao u)
        {
            Unidade = u;
            Lote = u.Tipo switch { 0 => 0, 3 => 2, _ => 1 };
            Ciclo = Hz * 60 / Ritmo[u.Tipo];
            Capacidade = u.Tipo switch { 2 => 4, 3 => 6, 4 => 2, _ => 3 };
        }
    }
    public sealed class Ramo
    {
        public readonly Posto Destino;
        public readonly int Duracao;
        public readonly Queue<int> Chegadas = new();
        public int Enviadas;
        public Ramo(Posto destino, int tempo) { Destino = destino; Duracao = tempo; }
    }

    public readonly Dictionary<int, Posto> Postos;
    public readonly Ramo[] Ramos;
    public int Agora { get; private set; }
    public int Macas { get; private set; }
    public int Servidas { get; private set; }
    public int UltimoMinuto => _refeicoes.Count;
    public float Tempo => Agora / (float)Hz;
    private readonly Queue<int> _refeicoes = new();
    private readonly List<Posto> _espera = new();
    private double _resto;
    public Fluxo(Rede rede)
    {
        if (!rede.Tracar(out var rotas, out var erro)) throw new ArgumentException(erro);
        Postos = rede.Unidades.ToDictionary(u => u.Casa, u => new Posto(u));
        Ramos = new Ramo[rede.Canais.Length];
        for (int i = 0; i < Ramos.Length; i++)
        {
            var c = rede.Canais[i];
            Postos[c.De].Saidas.Add(i);
            int tempo = (rotas[i].Length - 1) * (c.Tipo == 1 ? 14 : 9) + Math.Max(0, c.Tipo - 2) * 12;
            Ramos[i] = new Ramo(Postos[c.Para], tempo);
        }
    }
    public void Avancar(double dt)
    {
        _resto += dt * Hz;
        while (_resto >= 1) { Passo(); _resto--; }
    }

    private void Passo()
    {
        Agora++;
        while (_refeicoes.TryPeek(out int instante) && instante <= Agora - 60 * Hz) _refeicoes.Dequeue();
        foreach (var r in Ramos)
        {
            while (r.Chegadas.TryPeek(out int chegada) && chegada <= Agora)
            {
                r.Chegadas.Dequeue();
                r.Destino.Reservas--;
                r.Destino.Estoque++;
            }
        }
        foreach (var p in Postos.Values)
        {
            if (p.Prontas == 0 && p.Estoque >= p.Lote && ++p.Decorrido >= p.Ciclo)
            {
                p.Estoque -= p.Lote;
                p.Decorrido = 0;
                p.Total++;
                if (p.Unidade.Tipo == 0) Macas++;
                if (p.Unidade.Tipo == 4) { Servidas++; _refeicoes.Enqueue(Agora); }
                else { p.Prontas++; _espera.Add(p); }
            }
        }
        // Quem ficou esperando tem prioridade quando duas origens usam o mesmo destino.
        for (int k = 0; k < _espera.Count; k++)
        {
            var p = _espera[k];
            // Rodízio entre saídas, pulando destinos cheios. A reserva impede
            // que duas cargas a caminho disputem o último espaço do depósito.
            for (int j = 0; j < p.Saidas.Count; j++)
            {
                int indice = (p.Proximo + j) % p.Saidas.Count;
                var r = Ramos[p.Saidas[indice]];
                if (r.Destino.Ocupadas >= r.Destino.Capacidade) continue;
                p.Prontas--;
                _espera.RemoveAt(k--);
                r.Destino.Reservas++;
                r.Chegadas.Enqueue(Agora + r.Duracao);
                r.Enviadas++;
                p.Proximo = (indice + 1) % p.Saidas.Count;
                break;
            }
        }
    }
}
