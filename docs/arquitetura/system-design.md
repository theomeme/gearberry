# System Design do Gearberry

**Referência jogável · V0.33** — [Visão do jogo](../visao-do-jogo.md) · [Como executar](../../README.md) · [Versões arquivadas](../../versoes/README.md)

A pergunta central é se o jogador consegue construir uma rede, caminhar até o abrigo e reconhecer o efeito da produção nos Mochis. A arquitetura mantém uma única fazenda por partida ativa. Uma câmera acompanha o passeio da entrada aos Mochis enquanto a produção continua. Outra, vista de cima, serve a toda construção. O jogo é local e para um jogador.

```mermaid
flowchart LR
    U[Jogador] --> M[Menu]
    M -->|inicia ou retoma| C[Casa]
    C --> D[DemoSolar]
    D -->|comandos e tempo| F[Fazenda]
    D -->|posição, giro ou arraste| OB[Prévia de estufa, máquina, galpão, campo ou enfeite]
    OB -->|confirmação válida| F
    P -->|foco por alcance e direção| D
    D -->|alvo e estado| HUD[HUD de passeio]
    HUD -->|ação disponível| U
    F -->|coleta e receitas| N[Inventário]
    N -->|ciclos| EX[Serraria e pedreira]
    EX -->|lotes| N
    F --> IN[Industria]
    N -->|custo e carga manual| IN
    IN -->|sobra, componentes e devoluções| N
    IN -->|máquinas e itens| EM[Mina e EsteirasMina]
    IN -->|itens no balcão| GP[Galpao - vagas e ponte rolante]
    GP -->|produtos| IN
    LV[Lavoura - trigo e pórtico] -->|trigo| IN
    F -->|chuva| LV
    F -->|sobra de energia| IN
    IN -->|morango, pão e torta| ME[Mesa]
    ME -->|lanche servido| PQ
    ME -->|horário do lanche| S
    IN -->|farinha, morango, pão e torta| FE[Feira - pedidos, banca e gorjeta]
    N -->|entrega à mão| FE
    FE -->|sobra e cestas devolvidas| N
    FE -->|créditos| F
    FE -->|fregueses e lousas| BQ[Barraca, Praca e PainelFeira]
    BQ -->|dispensar ou entregar| FE
    F -->|créditos| DE[Decoracao - estoque e terreno]
    DE -->|devolução pelo mesmo preço| F
    D -->|comprar e devolver| LJ[Loja e PainelLoja]
    LJ --> DE
    OB -->|enfeite no lugar| DE
    DE -->|lugares ocupados| OB
    DE -->|modelos, colisão e mato| P
    GP --> PV[Pavilhao, Plantio e Verticais]
    LV --> PV
    N -->|materiais disponíveis| D
    F -->|entregas geram inspiração| PQ[Pesquisa]
    N -->|componentes| PQ
    D -->|escolha na torre| PQ
    PQ -->|saída rápida| B
    PQ -->|motores| N
    PQ -->|separador e esteira elevada| IN
    F -->|passos de tempo| L[Logistica]
    D -->|P, V ou L| MP[Editor de redes]
    D -->|enquadramento e gestos| VA[VistaAerea]
    VA -->|ponto do terreno| MP
    VA -->|ponto do terreno| OB
    MP -->|trechos com sentido| IN
    MP -->|curvas e distribuidores| EC[RedeEsteiras]
    F --> EC
    EC -->|alcance da doca| L
    EC -->|trajeto das caixas| E
    MP -->|traçado e corte| TB[Tubulacao]
    F --> TB
    TB -->|alcance do poço| I[Irrigacao]
    TB --> TC[TubosCampo]
    TB -->|alcance da casa| BB[Bebedouro]
    F -->|tempo, chuva e água do abrigo| BB
    BB -->|rodada completa| PQ
    BB -->|porções e vez de beber| S
    L -->|até 200 ciclos| I
    L -->|cargas e módulos| E[Esteiras e SetorCultivo]
    L -->|entrega na doca se houver vaga| B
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
    P -->|passagem livre| PB[PlantaBaixa]
    A -->|posição válida| PB
    F -->|chuva| CL[Clima]
    P --> PG[Paisagem e Prado]
    P -->|chão e tecla C| NA[Nado - corpo na água]
    NA -->|altura dos olhos e ritmo| O
    P --> LG[Lagoa - água, leito e peixes]
    C --> H[Chalé no terreno]
    C -->|captura| A[Partida]
    A -->|restaura| C
    M -->|ler ou salvar| A
    F -->|estado, só para leitura| SO[Som - Escuta, Ambiencia e saída]
    P -->|lugar, piso e passos| SO
    D -->|comando aceito ou recusado| SO
    S -->|falas dos Mochis| SO
    M -->|três volumes| SO
    SO --> U
```

As setas indicam responsabilidade e circulação dos dados. Por exemplo, quem passa a fazenda para a sala é Casa. A simulação desconhece as câmeras, os modelos 3D e o som.

## Direção de construção

Na V0.22 a posição de cada nova estufa é independente da ordem de produção. A prévia e a confirmação usam as mesmas verificações de espaço. Na V0.23 o jogador traça os tubos até as entradas orientadas das estufas. Na V0.24 o editor também define os trajetos até o celeiro. Cada estufa mostra a própria reserva lateral. Na V0.25 as caixas ocupam espaço na esteira e formam fila quando o celeiro enche. Na V0.26 a mina produz componentes para acelerar o celeiro ou as máquinas. Na V0.27 as máquinas da mina podem ser repetidas, posicionadas e ligadas por esteiras com sentido. Na V0.28 as entregas aos Mochis e os componentes pagam descobertas na torre. Na V0.29 uma vista aérea única serve a toda construção, a varanda leva ao quintal e o poço abastece a tigela dos Mochis. Na V0.30 a mesma rede da indústria liga campos de trigo, moinho, torres de cultivo e galpões de vidro à mesa dos Mochis. Na V0.31 cada máquina, ambiente e comando ganha som, e nenhuma regra muda. Na V0.32 as esteiras também chegam a uma feira do lado de fora da porteira, em que Mochis da vila pagam por encomendas, e o lago passa a ser nadável. Na V0.33 os créditos compram enfeites em uma loja ao lado da feira, colocados pela mesma vista de cima. Consulte o [roadmap](../roadmap.md).

## Onde começar uma mudança

| Pergunta | Guia | Decisão |
| --- | --- | --- |
| Onde termina a cena e começa a regra de jogo? | [Componentes e bibliotecas](componentes.md) | [001 · Godot e C#](../adr/001-godot-csharp.md) |
| Como o jogo decide o que se ouve? | [Fluxo](fluxo-de-dados.md#v031--do-acontecimento-ao-som) e [oficina de sons](../../sons/README.md) | [029 · Som](../adr/029-som.md) |
| Como várias máquinas dividem um galpão? | [Fluxo](fluxo-de-dados.md) e [renderização](renderizacao.md) | [025 · Galpão de vidro](../adr/025-galpao-de-vidro.md) |
| De onde vem a energia da torre de cultivo? | [Fluxo](fluxo-de-dados.md) | [026 · Torre de cultivo](../adr/026-torre-de-cultivo.md) |
| Como o trigo cresce, é colhido e vira farinha? | [Fluxo](fluxo-de-dados.md) e [gravação](persistencia.md) | [027 · Trigo e moinho](../adr/027-trigo-e-moinho.md) |
| Como a comida chega aos Mochis? | [Fluxo](fluxo-de-dados.md) e [gravação](persistencia.md) | [028 · Mesa dos Mochis](../adr/028-mesa-dos-mochis.md) |
| Quem compra a produção e quanto paga? | [Fluxo](fluxo-de-dados.md#v032--da-linha-ao-freguês) e [gravação](persistencia.md) | [030 · Feira da porteira](../adr/030-feira.md) |
| Em que se gastam os créditos e onde um enfeite cabe? | [Fluxo](fluxo-de-dados.md#v033--do-crédito-ao-jardim) e [gravação](persistencia.md#v033--enfeites) | [032 · Loja de enfeites](../adr/032-loja-de-enfeites.md) |
| Como o jogador entra na água, nada e mergulha? | [Fluxo](fluxo-de-dados.md#v032--da-margem-ao-fundo) e [renderização](renderizacao.md) | [031 · Lago nadável](../adr/031-lago-nadavel.md) |
| Como construir visto de cima? | [Fluxo](fluxo-de-dados.md) e [renderização](renderizacao.md) | [022 · Vista aérea](../adr/022-vista-aerea.md) |
| Como a água do poço chega aos Mochis? | [Fluxo](fluxo-de-dados.md) e [gravação](persistencia.md) | [023 · Água na casa](../adr/023-agua-na-casa.md) |
| Por onde se anda dentro da casa? | [Renderização](renderizacao.md) e [gravação](persistencia.md) | [020 · Planta da casa](../adr/020-planta-da-casa.md) |
| Como o horizonte, o céu e a chuva são montados? | [Renderização](renderizacao.md) e [assets](gerenciamento-de-assets.md) | [021 · Cenário contínuo](../adr/021-cenario-continuo.md) |
| Como manter a fluidez em telas grandes? | [Renderização](renderizacao.md) e [desempenho](performance.md) | [024 · Nitidez](../adr/024-nitidez.md) |
| Como o jogador libera novas peças? | [Fluxo](fluxo-de-dados.md) e [gravação](persistencia.md) | [019 · Pesquisa](../adr/019-pesquisa.md) |
| Como as máquinas se ligam e para onde vai cada item? | [Fluxo](fluxo-de-dados.md) e [gravação](persistencia.md) | [018 · Indústria modular](../adr/018-industria-modular.md) |
| Como a mina produz e o que ela melhora? | [Fluxo](fluxo-de-dados.md) e [gravação](persistencia.md) | [017 · Mineração](../adr/017-mineracao.md) |
| Como a fila se forma e anda? | [Fluxo](fluxo-de-dados.md) e [renderização](renderizacao.md) | [016 · Fila física](../adr/016-fila-fisica.md) |
| Como rotear caixas e recuperar cargas? | [Fluxo](fluxo-de-dados.md) e [gravação](persistencia.md) | [015 · Esteiras](../adr/015-esteiras.md) |
| Como ligar várias estufas ao poço? | [Fluxo](fluxo-de-dados.md) e [gravação](persistencia.md) | [014 · Tubulações](../adr/014-tubulacoes.md) |
| Como posicionar e girar estufas? | [Renderização](renderizacao.md) e [persistência](persistencia.md) | [013 · Posicionamento](../adr/013-posicionamento.md) |
| Como decidir o alvo de E? | [Renderização](renderizacao.md) e [fluxo](fluxo-de-dados.md) | [012 · Foco e interação](../adr/012-foco.md) |
| Como automatizar os materiais? | [Fluxo de dados](fluxo-de-dados.md) | [011 · Extração](../adr/011-extracao.md) |
| Como coletar materiais e construir? | [Fluxo de dados](fluxo-de-dados.md) | [010 · Materiais](../adr/010-materiais.md) |
| Como expandir e acompanhar as caixas? | [Fluxo de dados](fluxo-de-dados.md) | [009 · Logística modular](../adr/009-logistica-modular.md) |
| O que controla as prioridades? | [Fluxo de dados](fluxo-de-dados.md) | [008 · Central](../adr/008-central-da-torre.md) |
| Como a colheita chega à grade? | [Fluxo de dados](fluxo-de-dados.md) | [007 · Celeiro](../adr/007-celeiro.md) |
| Como a estufa do mapa fornece brotos? | [Fluxo de dados](fluxo-de-dados.md) | [006 · Irrigação no mapa](../adr/006-irrigacao-no-mapa.md) |
| Como uma entrega chega ao Mochi? | [Fluxo de dados](fluxo-de-dados.md) | [004 · Integração](../adr/004-integracao-interior-exterior.md) |
| Como atravessamos a porta? | [Renderização](renderizacao.md) | [005 · Casa no terreno](../adr/005-casa-no-terreno.md) |
| De onde vêm os modelos e os sons e como incorporar outro? | [Gerenciamento de assets](gerenciamento-de-assets.md) | [002 · Assets prontos](../adr/002-assets-prontos.md) |
| O que sobrevive ao sair? | [Persistência](persistencia.md) | [Fluxo de retomada](persistencia.md#retomada) |
| Como saber se melhorou? | [Validação e desempenho](performance.md) | [003 · Direção low poly](../adr/003-direcao-low-poly.md) |

## Como decidir se estamos no caminho certo

1. **Antes de mudar**, escreva o efeito esperado para o jogador, escolha uma versão de referência e diga que resultado faria você rever a mudança.
2. **Durante o experimento**, altere uma variável por vez quando precisar explicar a causa. Compare a mesma rota, partida e configuração. Verifique as regras em C# e repita o trajeto no Godot.
3. **Antes de aceitar**, confira o efeito visível, as regressões e a evidência adequada à pergunta. Um teste automatizado confirma que o caminho funciona. Para saber se alguém o encontra, observe uma pessoa jogando sem dicas.
4. **Ao registrar**, ligue a decisão ao teste, ao resultado e aos limites. Se o benefício ainda for incerto, mantenha a hipótese aberta. Os ADRs registram o contexto e o custo das decisões.

**Exemplo aplicado.** Na V0.14, o teste verifica continuidade de câmera, gravação, entregas e retorno. A [medição da travessia](../desempenho-v0.14.md) separa o custo em movimento das vistas fixas. Ainda falta observar se um novo jogador encontra a produção e entende as entregas sem dicas.
