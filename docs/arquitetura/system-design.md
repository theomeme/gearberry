# System Design do Gearberry

**Referência jogável · V0.20** — [Visão do jogo](../visao-do-jogo.md) · [Como executar](../../README.md) · [Versões arquivadas](../../versoes/README.md)

A pergunta central é se o jogador consegue construir uma rede, caminhar até o abrigo e reconhecer o efeito da produção nos Mochis. A arquitetura mantém uma única fazenda por partida ativa. Uma câmera acompanha o passeio da entrada aos Mochis enquanto a produção continua. O jogo é local e para um jogador.

```mermaid
flowchart LR
    U[Jogador] --> M[Menu]
    M -->|inicia ou retoma| C[Casa]
    C --> D[DemoSolar]
    D -->|comandos e tempo| F[Fazenda]
    P -->|fonte próxima| D
    F -->|coleta e receitas| N[Inventário]
    N -->|ciclos independentes| EX[Serraria e pedreira]
    EX -->|lotes| N
    N -->|materiais disponíveis| D
    F -->|passos de tempo| L[Logistica]
    L -->|até 200 ciclos| I[Irrigacao]
    L -->|cargas e módulos| E[Esteiras e SetorCultivo]
    L -->|entrega após viagem| B
    D -->|terminal e painel| R[Central]
    F -->|avalia regras| R
    R -->|preferência e disponibilidade| B
    F -->|depósito e distribuição| B[Celeiro]
    B -->|estado| X[Expedicao]
    I -->|estado| T[HortaSolar]
    F -->|estado| Q[QuintalSolar]
    F -->|entregas| S[SalaDosPets]
    C --> P[Passeio]
    P --> O[Câmera de caminhada]
    C --> H[Chalé no terreno]
    C -->|captura| A[Partida]
    A -->|restaura| C
    M -->|ler ou salvar| A
```

As setas indicam responsabilidade e circulação dos dados. Por exemplo, quem passa a fazenda para a sala é Casa. A simulação desconhece as câmeras e os modelos 3D.

## Onde começar uma mudança

| Pergunta | Guia | Decisão |
| --- | --- | --- |
| Onde termina a cena e começa a regra de jogo? | [Componentes e bibliotecas](componentes.md) | [001 · Godot e C#](../adr/001-godot-csharp.md) |
| Como automatizar os materiais? | [Fluxo de dados](fluxo-de-dados.md) | [011 · Extração](../adr/011-extracao.md) |
| Como coletar materiais e construir? | [Fluxo de dados](fluxo-de-dados.md) | [010 · Materiais](../adr/010-materiais.md) |
| Como expandir e acompanhar as caixas? | [Fluxo de dados](fluxo-de-dados.md) | [009 · Logística modular](../adr/009-logistica-modular.md) |
| O que controla as prioridades? | [Fluxo de dados](fluxo-de-dados.md) | [008 · Central](../adr/008-central-da-torre.md) |
| Como a colheita chega à grade? | [Fluxo de dados](fluxo-de-dados.md) | [007 · Celeiro](../adr/007-celeiro.md) |
| Como a estufa do mapa fornece brotos? | [Fluxo de dados](fluxo-de-dados.md) | [006 · Irrigação no mapa](../adr/006-irrigacao-no-mapa.md) |
| Como uma entrega chega ao Mochi? | [Fluxo de dados](fluxo-de-dados.md) | [004 · Integração](../adr/004-integracao-interior-exterior.md) |
| Como atravessamos a porta? | [Renderização](renderizacao.md) | [005 · Casa no terreno](../adr/005-casa-no-terreno.md) |
| De onde vêm os modelos e como incorporar outro? | [Gerenciamento de assets](gerenciamento-de-assets.md) | [002 · Assets prontos](../adr/002-assets-prontos.md) |
| O que sobrevive ao sair? | [Persistência](persistencia.md) | [Fluxo de retomada](persistencia.md#retomada) |
| Como saber se melhorou? | [Validação e desempenho](performance.md) | [003 · Direção low poly](../adr/003-direcao-low-poly.md) |

## Como decidir se estamos no caminho certo

1. **Antes de mudar**, escreva o efeito esperado para o jogador, escolha uma versão de referência e diga que resultado faria você rever a mudança.
2. **Durante o experimento**, altere uma variável por vez quando precisar explicar a causa. Compare a mesma rota, partida e configuração. Verifique as regras em C# e repita o trajeto no Godot.
3. **Antes de aceitar**, confira o efeito visível, as regressões e a evidência adequada à pergunta. Um teste automatizado confirma que o caminho funciona. Para saber se alguém o encontra, observe uma pessoa jogando sem dicas.
4. **Ao registrar**, ligue a decisão ao teste, ao resultado e aos limites. Se o benefício ainda for incerto, mantenha a hipótese aberta. Os ADRs registram o contexto e o custo das decisões.

**Exemplo aplicado.** Na V0.14, o teste verifica continuidade de câmera, gravação, entregas e retorno. A [medição da travessia](../desempenho-v0.14.md) separa o custo em movimento das vistas fixas. Ainda falta observar se um novo jogador encontra a produção e entende as entregas sem dicas.
