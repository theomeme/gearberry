# Da construção à tigela

[System Design](system-design.md) · [Componentes](componentes.md)

**Exemplo jogável.** Na grade de 10 × 7, instale um painel e uma bomba. Selecione a bomba, pressione **L** e clique no abrigo. Pressione **B** para caminhar. Com energia e a conexão ativa, acompanhe a contagem de água e a tigela na sala dos Mochis. O poço também enche essa tigela, como mostra a [seção da V0.29](#v029--da-rede-à-tigela).

```mermaid
sequenceDiagram
    participant C as Casa
    participant D as DemoSolar
    participant F as Fazenda
    participant R as Central
    participant L as Logistica
    participant H as Irrigacao
    participant B as Celeiro
    participant W as Bebedouro
    participant Q as QuintalSolar
    participant S as SalaDosPets
    C->>D: Clique ou tecla na grade
    D->>F: Instalar ou Ligar
    F-->>D: Sucesso ou motivo da recusa
    loop Quadro com demo ativa
        C->>D: Avancar(dt)
        opt Produção em andamento
            D->>F: Avancar(dt vezes ritmo)
            F->>R: Avaliar reserva da bateria
            F->>F: Avançar a indústria com a sobra de energia
            F->>L: Passo de 0,25 s e chuva
            L->>B: Descarregar na doca se houver vaga
            L->>H: Avançar cada módulo em rodízio
            opt Colheita pronta
                H->>F: Vender ou guardar broto
                opt Envio ativado
                    F->>L: Reservar vaga e registrar origem e instante
                end
                F-->>H: Aceitar ou aguardar espaço
            end
            F->>W: Avançar percurso e vez de beber
            F->>F: Produção e distribuição pelos tubos
            F->>R: Atualizar entregas em 60 s e obter prioridade
            F->>B: Avançar viagem de 4 s ao destino
            F->>F: Conferir pedido
        end
        D->>Q: Atualizar com estado e seleção
        C->>S: Atualizar com tempo escalado e Fazenda
        S->>W: Ler porções e vez
        S->>S: Comparar contadores e animar
    end
```

## Dois relógios

[Casa._Process](../../game/Lar/Casa.cs) recebe o tempo do quadro. [DemoSolar](../../game/Lar/DemoSolar.cs) aplica o ritmo 1× ou 3×. [Fazenda.Avancar](../../game/Lar/Energia.cs) acumula a fração restante e consome passos de **0,25 segundo simulado**. Um quadro pode executar zero ou vários passos. Por exemplo, com acumulador vazio, 0,1 s a 3× gera um passo e deixa 0,05 s.

Em cada passo, a rede calcula a demanda e a geração, usa a energia disponível, avança as máquinas aptas, distribui as saídas e verifica o pedido. A chuva interrompe a geração solar. Baterias podem sustentar a produção. A animação dos tubos representa o fluxo calculado.

## O que o jogador vê

- [SalaDosPets.Receber](../../game/Lar/SalaDosPets.cs) compara os totais de refeições e brinquedos com o estado local. Desde a V0.29, a água da tigela vem do Bebedouro. A ração inicia o ciclo quando ele está livre. O brinquedo depende do intervalo entre jogadas. Várias entregas podem resultar em uma única reação visível.
- **B** muda a interação. **Espaço** zera o ritmo da produção e do ciclo integrado. **Esc** fecha o que estiver aberto por cima do jogo. Sem nada aberto, pausa a árvore e mostra o menu. Atravessar a porta preserva a rede e a câmera de caminhada, conforme o [ADR 005](../adr/005-casa-no-terreno.md).
- **Passear pela casa** permite uma rotina independente. Sair pela porta inicia uma nova fazenda nesse modo. Para recuperar uma rede gravada, use [Continuar](persistencia.md).

Para conferir a cadeia completa, use os testes de campanha e travessia do [protocolo de validação](performance.md).

## Poço e estufa no mapa

[ADR 006](../adr/006-irrigacao-no-mapa.md) · [Irrigacao](../../game/Lar/Irrigacao.cs)

```mermaid
flowchart LR
    P[Painel solar] --> B[Bomba do poço]
    M[Mapa de tubulações] --> G[Rede editável]
    B --> G
    G --> Q{Entrada alcançável?}
    Q -->|Sim| T[4 s de bombeamento]
    Q -->|Não| S[Usar apenas reserva local]
    T -->|4 s de viagem| A[Reserva até 3 águas]
    A -->|1 água| E[Estufa de vidro]
    E -->|2 s de rega e 6 s de crescimento| C[Coletor]
    C -->|2 s| D{Destino}
    D -->|Venda| V[1 crédito]
    D -->|Celeiro| Rota{Há caminho e saída livre?}
    Rota -->|Sem caminho| Espera[Aguardar no coletor]
    Rota -->|Celeiro e esteira somam 12| Excedente{Vender excedente?}
    Excedente -->|Sim| V
    Excedente -->|Não| X
    Rota -->|Sim| X[Embarcar na esteira]
    X -->|4 m/s, fila se não houver vaga| L[Celeiro até 12 brotos]
    X -->|Corte sem alternativa| Retida[Manter a caixa]
    Retida -->|Reconexão| Fluxo[Retomar viagem]
    Fluxo -->|Metros restantes| L
    L -->|1 broto a cada 4 s| J{Vez e vaga}
    R[Preferência e regras da torre] --> J
    J --> K[Cozinha]
    J --> O[Oficina]
```

A chuva e o desligamento da bomba afetam toda a rede. Pausa local e tanque cheio suspendem a admissão daquela estufa. O [ADR 014](../adr/014-tubulacoes.md) descreve como os ramais compartilham o poço. A estufa consome uma unidade ao iniciar um lote. Sem coletor, o cultivo maduro aguarda instalação. Com o celeiro cheio, as caixas formam fila na esteira. O lote só permanece no coletor quando a saída está ocupada ou a rede atingiu 64 caixas.

Por padrão, o [celeiro](../adr/007-celeiro.md) alterna cozinha e oficina. Se o tipo preferido estiver indisponível, o outro recebe. Dentro de cada tipo, vence a máquina ativa com menos brotos, abaixo do limite de seis. Em empate vale a ordem de instalação. Sem vaga, a carga aguarda no estoque. A viagem dura quatro segundos e pode ser cancelada se o destino deixar de aceitar brotos. A transferência debita uma unidade e incrementa a entrada no mesmo passo, depois dos tubos e antes de conferir o pedido. A nova entrada só afeta a demanda de energia do passo seguinte. A entrega de brotos não conta como ração, brinquedo ou água no abrigo.

## Ordem das regras a partir da V0.17

A [torre](../adr/008-central-da-torre.md) avalia a reserva antes da demanda. Com a venda de excedentes ligada, a estufa só embarca se a soma de estoque e caixas na esteira for menor que 12, e vende o restante. Sem essa regra, o embarque depende apenas da esteira. A grade usa os tubos antes do celeiro. A torre descarta horários de entrega com idade de 60 s ou mais e resolve a preferência conforme a meta. A pausa manual do celeiro bloqueia o despacho. Oficinas suspensas não recebem, produzem ou despacham. A mesma seleção de destino orienta a esteira e o painel.

## Coleta e distribuição da V0.18

Até a V0.24 cada embarque reservava uma vaga. Desde a V0.25 a vaga é ocupada na doca e a esteira guarda até 64 caixas. Em partidas novas, brotos enviados = cargas de entrada + estoque + entregas à cozinha + entregas à oficina. A caixa de saída continua no saldo até chegar. As prateleiras descontam a caixa visível em viagem.

- Preferencial atende o tipo escolhido enquanto houver vaga e usa o outro em caso de bloqueio. Alternar reveza os dois.
- Proporcional prefere o outro tipo a cada quinta entrega. A razão 80/20 vale com uma preferência fixa e os dois tipos livres.
- Exclusiva espera pelo tipo selecionado. Selecione cozinha ou oficina para ativar a restrição.
- Inteligente compara as entradas divididas pelos brotos por receita, dois na cozinha e três na oficina. Em empate, usa a preferência.
- A meta de rações assume a preferência da cozinha para novos embarques enquanto houver déficit. A proteção de bateria torna oficinas indisponíveis. Pausa no celeiro congela a saída, sem interromper o recebimento.

## V0.19 · Coleta e bancada

[ADR 010](../adr/010-materiais.md) · [Gravação dos materiais](persistencia.md)

```mermaid
flowchart LR
    A[Árvore] -->|8 madeiras| I[Inventário]
    R[Rocha] -->|5 pedras| I
    I -->|4 madeiras e 2 pedras| B[Bancada]
    B -->|2 madeiras rendem 2 tábuas| I
    B --> F[Expandir]
    G[Logística em lote] --> F
    F --> V{Kit montado e espaço na ala?}
    V -->|Sim| D{4 tábuas e 3 pedras por módulo?}
    D -->|Sim| M[Debitar lote e instalar módulos]
    V -->|Não| X[Preservar saldo]
    D -->|Não| X
```

Cada ponto fica indisponível por 30 segundos de simulação após a coleta. O jogador pode buscar outro ponto durante a espera. A expansão em lote também exige a bancada construída.

## V0.20 · Extração automática

[ADR 011](../adr/011-extracao.md) · [Estado salvo](persistencia.md)

```mermaid
flowchart LR
    I[Inventário] -->|2 tábuas e 1 pedra uma vez| S[Serraria]
    I -->|2 tábuas e 2 pedras uma vez| P[Pedreira]
    F[Relógio da fazenda] -->|se ligada| S
    F -->|se ligada| P
    S -->|4 tábuas a cada 12 s| I
    P -->|3 pedras a cada 12 s| I
    I -->|comando do jogador| A[Expandir ala oeste]
```

Cada instalação exige bancada. Uma pausa local mantém a fração de ciclo já cumprida. Os lotes entram no inventário sem passar pelo celeiro. A serragem manual continua disponível.

## V0.21 · Da mira ao comando

```mermaid
flowchart TD
    C[Câmera e posição] --> P[Passeio.Mirar]
    F[Estado da fazenda] --> P
    P --> V{Alvo no alcance e no enquadramento?}
    V -->|Não| N[Ocultar cartão e orientar ao apertar E]
    V -->|Sim| A[Selecionar por direção e distância]
    A --> H[Mostrar alvo e ação no HUD]
    A -->|E ou Q| D[DemoSolar.Interagir]
    D -->|Abrir interface| U[Inventário, torre ou logística]
    D -->|Aplicar regra| F
    F --> H
```

O [ADR 012](../adr/012-foco.md) trata do passeio na fazenda. A porta continua automática e o modo de construção mantém seus comandos.

## V0.22 · Posicionamento

```mermaid
flowchart TD
    A[Passeio, bancada ou logística] --> B[Prévia]
    B --> C[Câmera, distância, giro e encaixe]
    C --> D{Kit, materiais e terreno válidos?}
    D -->|Não| E[Vermelho e motivo]
    E --> B
    D -->|Sim| F[Verde e entrada indicada]
    F -->|Clique ou E| G[Revalidar posição e custo]
    G -->|Bloqueio| E
    G -->|Sucesso| H[Consumir materiais e registrar módulo]
    H --> I[Modelo, colisão, foco e esteiras]
    H -->|Em série com saldo| B
    B -->|Esc ou botão direito| J[Cancelar sem cobrar]
```

A origem de transporte continua sendo o número do módulo. A posição física vem do campo Local. O [ADR 013](../adr/013-posicionamento.md) descreve a leitura dos módulos antigos.

## V0.24 · Coleta manual

O [ADR 015](../adr/015-esteiras.md) aplica o alcance da doca antes da reserva. A venda direta ignora a rede. Cada distribuidor aponta para um vizinho um metro mais próximo da doca. Uma edição invalida os caminhos visuais. A caixa mantém sua fração de viagem e segue o novo trajeto disponível. Uma origem isolada congela apenas as suas cargas. O estoque de água exibido ao lado de cada estufa vem de Irrigacao.Agua, já descontada a água consumida pelo cultivo atual.

## V0.25 · Fila até a doca

```mermaid
flowchart TD
    A[Colheita pronta] --> B{Rota, saída livre e menos de 64 caixas?}
    B -->|Não| C[Aguardar na estufa]
    B -->|Sim| D[Ocupar a junta da saída]
    D --> E{Chegou à doca?}
    E -->|Não| F{Próximo metro livre?}
    F -->|Sim| G[Avançar 1 m em 0,25 s]
    F -->|Não| H[Marcar como parada]
    G --> E
    H --> E
    E -->|Sim| I{Vaga no celeiro?}
    I -->|Sim| J[Depositar]
    I -->|Não| H
```

A fila é processada da doca para as estufas. Quando uma vaga abre, todas as caixas encostadas avançam no mesmo passo. O [ADR 016](../adr/016-fila-fisica.md) substitui a reserva descrita na V0.24.

## V0.26 · Do minério à melhoria

```mermaid
flowchart LR
    P[Perfuratriz] -->|2 minérios| F{Receita do forno}
    D[Draga] -->|2 areias| F
    F -->|Ferro| Fe[2 ferros]
    F -->|Vidro| V[2 vidros]
    Fe -->|2 ferros| M[Montadora]
    V -->|1 vidro| M
    M --> C[1 componente]
    C -->|3, mais 4 ferros| S[Saída rápida do celeiro]
    C -->|3, mais 4 vidros| R[Motores reforçados]
    R -->|ritmo em dobro| P
    R --> D
    S -->|1 broto a cada 2 s| G[Cozinha e oficina]
```

Na V0.26, cada seta entre máquinas passava pelo inventário. As receitas continuam iguais na V0.27, com o transporte descrito abaixo. As extratoras são processadas antes do forno e da montadora no mesmo passo. Um lote só debita os insumos ao terminar. O [ADR 017](../adr/017-mineracao.md) registra custos e alternativas.

## V0.27 · Para onde vai cada item

```mermaid
flowchart TD
    A[Máquina termina um lote] --> B{Junta da saída livre?}
    B -->|Não| C[Guardar até dois lotes e parar]
    B -->|Sim| D[Colocar um item na esteira]
    D --> E{A entrada desta junta aceita?}
    E -->|Sim| O[Entregar à máquina]
    E -->|Não| P{Há máquina adiante que usa o tipo?}
    P -->|Sim| F[Escolher um trecho até ela]
    P -->|Não| G{A linha chega à bancada?}
    G -->|Sim| H[Seguir para o inventário]
    G -->|Não| I[Esperar no lugar]
    F --> J{Próxima junta livre?}
    H --> J
    J -->|Sim| K[Avançar 1 metro por segundo]
    J -->|Não| I
    K --> E
    I --> E
    L[E na máquina] -->|recolhe e abastece| M[Inventário]
    N[Remover trecho ou desmontar] -->|devolve| M
    H --> M
```

A decisão se repete a cada metro. Diante de uma entrada cheia, o item segue para outra máquina ou para a bancada, se a linha continuar. Se o trecho até a máquina estiver ocupado, ele também tenta o da bancada. Nas bifurcações os itens alternam os lados. Uma fila com espaço à frente avança inteira no mesmo passo. O limite é de 160 itens em viagem. O [ADR 018](../adr/018-industria-modular.md) registra custos e alternativas.

## V0.28 · De onde vêm os dois custos

```mermaid
flowchart LR
    B[Brotos] --> K[Cozinha]
    B --> O[Oficina]
    K -->|ração, +2| A[Abrigo dos Mochis]
    O -->|brinquedo, +3| A
    O -->|mecânico, +9| A
    A --> I[Inspiração]
    M[Montadora] --> C[Componentes]
    B -->|12 vendidos no posto de troca| C
    C -->|1 por brinquedo mecânico| O
    I --> P{Descoberta na torre}
    C --> P
    P --> F[Fazenda: saída rápida e posto de troca]
    P --> D[Indústria: motores e separador]
    P --> H[Mochis: brinquedo mecânico e esteira elevada]
```

A inspiração é somada quando a entrega chega ao abrigo. O brinquedo mecânico debita o componente ao ficar pronto. Com o posto de troca ligado, a venda de brotos deixa de render créditos.

Na mina, a busca de caminho considera o chão e as elevadas. Um trecho com separador só entra na rota do item marcado, e as outras saídas da mesma junta deixam de servir a esse item. Na subida, o item disputa a vez com as saídas do chão. O [ADR 019](../adr/019-pesquisa.md) registra custos e alternativas.

## V0.29 · Da rede à tigela

```mermaid
flowchart TD
    P[Poço com a bomba ligada] --> R{Tubos chegam ao registro da casa?}
    R -->|Não| V[Esvaziar o cano]
    R -->|Sim| T{Chove ou a tigela está cheia?}
    T -->|Sim| E[Aguardar com a porção no lugar]
    T -->|Não| A[8 s de percurso]
    G[Bomba da grade ligada ao abrigo] -->|1 porção por entrega| B
    A --> B[Tigela com até 4 porções]
    B --> S{Há água e passaram 20 s?}
    S -->|Não| D[Mochis em seus lugares]
    S -->|Sim| M[O Mochi da vez bebe 1 porção]
    M --> O{Os cinco beberam?}
    O -->|Sim| I[1 de inspiração]
    O -->|Não| B
    I --> B
```

A ordem é amarelo, azul, preto, branco e cinza. O Mochi da vez sai antes, para o gole coincidir com os 20 segundos. Com a tigela vazia o relógio para em 11 segundos, o tempo em que a visita começaria. A água entregue pela grade também conta para os pedidos, e a do poço não. Quando a tigela está cheia, a entrega da grade conta e a porção se perde. O [ADR 023](../adr/023-agua-na-casa.md) registra custos e alternativas.

## V0.29 · Comandos vistos de cima

```mermaid
flowchart LR
    U[Mouse e teclado] --> D[DemoSolar]
    D -->|roda, arraste, WASD, E e F| V[VistaAerea]
    D -->|clique| C{Camada aberta}
    V -->|tela para terreno| C
    C -->|Grade| F[Instalar, mover ou ligar]
    C -->|Obras| O[Validar e construir]
    C -->|Água, Coleta ou Mina| R[Traçar, remover ou desfazer]
    F --> Z[Fazenda]
    O --> Z
    R --> Z
    Z -->|estado| P[Painéis e peças no terreno]
```

A câmera não altera a simulação. As camadas abertas a pé voltam ao passeio, e as abertas pela grade voltam à grade. O desfazer vale enquanto a camada estiver aberta. Ver [ADR 022](../adr/022-vista-aerea.md).

## V0.30 · Do campo à mesa

```mermaid
flowchart LR
    C[Campo de trigo] -->|1 grão a cada 4 m²| CA[Caçamba, até 12]
    CA --> SI[Silo, até 60]
    SI --> MO[Moinho]
    CA -->|sem silo no caminho| MO
    MO -->|6 trigos viram 3 farinhas| G[Galpão]
    T[Torre de cultivo] -->|4 morangos a cada 24 s| G
    G --> PA[Padaria]
    PA -->|2 farinhas viram 2 pães| ME[Mesa dos Mochis]
    PA -->|2 farinhas e 2 morangos viram 2 tortas| ME
    T -->|esteira própria| ME
    ME -->|1, 2 ou 4 por porção| I[Inspiração]
    ME -->|quatro metas| CR[Créditos]
    CH[Chuva] -->|dobra o crescimento| C
    CH -->|interrompe os painéis| T
```

Todas as setas entre construções são esteiras da indústria, com as regras da [V0.27](#v027--para-onde-vai-cada-item). O jogador também pode levar cada item com **E**. Um galpão com padaria de torta fica com todos os morangos que recebe. Para servir morangos, uma torre alimenta a mesa por uma linha própria. Desde a V0.32, a mesma linha também pode terminar na [feira](#v032--da-linha-ao-freguês).

## V0.30 · Dentro do galpão

```mermaid
flowchart TD
    E[Item na porta de entrada] --> U{Alguma máquina de dentro usa?}
    U -->|Não| R[Não há rota para esta porta]
    U -->|Sim| B{Há lugar no balcão?}
    B -->|Sim, até 16 do tipo| BA[Balcão]
    B -->|Não| N[Inventário]
    BA --> P{Ponte livre}
    P -->|1| A[Recolher onde acabou de abastecer]
    P -->|2| F[Abastecer quem parou sem material]
    P -->|3| S[Esvaziar quem parou com a saída cheia]
    P -->|4| M[Completar entradas e recolher lotes prontos]
    A --> V[Viagem com até 8 itens]
    F --> V
    S --> V
    M --> V
    V --> D{Outra máquina de dentro usa o produto?}
    D -->|Sim| K[Reter 8 e soltar a sobra]
    D -->|Não| X[Porta de saída]
    K --> X
```

A ponte faz uma viagem por vez. O item sai da origem quando o gancho sobe e chega quando ele desce. Se a máquina de destino mudar de receita ou sair do lugar durante a viagem, a carga fica no balcão. O tempo de viagem depende da distância entre os dois pontos. O [ADR 025](../adr/025-galpao-de-vidro.md) registra custos e alternativas.

## V0.30 · Energia da torre e hora do lanche

A cada passo, a grade calcula geração e consumo e enche as baterias. A parte que não coube seria perdida. As torres que podem produzir dividem essa parte, com o teto de 4 por segundo para cada uma. Com metade da energia, o ciclo de 24 segundos leva 48. O cálculo acontece depois do consumo, por isso a torre não muda o resultado das outras máquinas. Ver [ADR 026](../adr/026-torre-de-cultivo.md).

```mermaid
flowchart TD
    T{60 s desde o último lanche e 4 porções na mesa?} -->|Não| O[Mochis em seus lugares]
    T -->|Sim| W{Alguém foi beber?}
    W -->|Sim| O
    W -->|Não| I[7 s até a mesa]
    I --> C[Contar porções e conferir as metas]
    C --> R[5 s de refeição, porção por porção]
    R --> V[6 s de volta]
    V --> O
```

Comida que chega durante o lanche fica para o seguinte. Uma mesa bem servida pode cumprir mais de uma meta de uma vez. A sede dos Mochis espera o lanche terminar, e o relógio da água continua de onde parou. Ver [ADR 028](../adr/028-mesa-dos-mochis.md).

## V0.31 · Do acontecimento ao som

```mermaid
flowchart LR
    P[Passeio] -->|lugar, céu e piso| AM[Ambiencia e Pegadas]
    F[Fazenda] -->|estado do quadro| ES[Escuta]
    D[Painéis e editores] -->|resultado do comando| CO[Sinal ou Agir]
    AM -->|cômodo e tempo| FU[Fundos, 8 camadas]
    AM -->|pássaro, trovão, passo| TO[Toques no mundo, 14 saídas]
    ES -->|lote, item, colheita| TO
    ES -->|motor ligado| EL[Elenco, 14 vozes]
    ES -->|conquista ou venda| SI[Sinais, só o mais importante]
    CO -->|gesto| TO
    CO -->|aviso| SI
    FU --> PI[Pistas, filtros e volumes]
    TO --> PI
    EL --> PI
    SI --> PI
```

[Mistura](../../game/Lar/Mistura.cs) diz o volume, o alcance e a pista de cada som, e todas as saídas a consultam. A Escuta guarda só o que precisa para notar uma diferença, como o progresso de cada máquina. Se o progresso volta a zero, um lote terminou. Se a entrada cresce, um item chegou. Nada disso é gravado, e a Fazenda não sabe que alguém a ouve.

Três regras evitam barulho sem motivo.

- Uma partida recém-aberta não conta o que já tinha acontecido. O mesmo vale para uma máquina que volta ao alcance do jogador.
- Um material colocado à mão toca só o gesto, e não também a chegada do item.
- O que se repete demais, como a colheita de uma fazenda grande, perde até 10 dB e recupera o volume com o silêncio.

## V0.31 · Pistas e volumes

```mermaid
flowchart LR
    VE[Vento, grilos, chuva, pássaros e lago] --> AR[Ar - filtro] --> AB[Ambiente - volume]
    CO[Telhado, vidro e cômodos] --> AB
    MQ[Máquinas e transporte] --> FO[Fora - filtro] --> EF[Efeitos - volume]
    MO[Mochis e lanche] --> DE[Dentro - filtro] --> EF
    JO[Passos, porta, coleta e obras] --> EF
    BO[Botões e avisos] --> IN[Interface] --> EF
    AB --> MA[Master - volume geral e limitador]
    EF --> MA
```

| Onde se está | O que vem de fora | O que soa na casa | Fundo próprio |
| --- | --- | --- | --- |
| Campo | Aberto | Abafado, ou em parte com a porta aberta | Vento, grilos e chuva |
| Varanda | Aberto, com menos chuva | Abafado, ou em parte com a porta aberta | Chuva no telhado, mais baixa |
| Casa | Abafado, ou em parte com a porta aberta | Aberto | Cômodo e chuva no telhado |
| Estufa e galpão | Um pouco abafado | Abafado | Estufa e chuva no vidro |
| Vista aérea | Aberto, com mais vento e menos grilos | Aberto, porque o telhado some | Vento e chuva |
| Dentro do lago, desde a V0.32 | Abafado | Abafado | Água |

Uma parede fechada tira 8 dB e corta os agudos acima de 700 Hz. A passagem entre dois lugares leva 0,6 s, e a entrada na água, 0,16 s. **Espaço** cala as máquinas e conserva o campo. No menu de pausa, o campo baixa para 60%. O ritmo 3× sobe o tom dos motores em 12%, e a descoberta dos motores, em mais 6%. Ver o [ADR 029](../adr/029-som.md).

## V0.32 · Da linha ao freguês

```mermaid
flowchart TD
    ES[Esteira da indústria] --> PO{Porta da feira}
    PO -->|cabe, até 12 do tipo| BA[Banca]
    PO -->|não cabe| IN[Inventário]
    VI[Freguês sai da vila com um pedido] -->|12 s de estrada| BL[Lugar no balcão]
    BL --> CE[Cesta]
    BA -->|um item a cada 0,5 s| CE
    IN -->|E no balcão ou botão do painel| CE
    CE -->|completa no prazo| GO[Valor e gorjeta]
    CE -->|completa depois do prazo| VA[Só o valor]
    CE -->|120 s depois do prazo, ou Dispensar| SP[Vai embora sem pagar]
    SP -->|itens da cesta| IN
    GO --> CR[Créditos]
    VA --> CR
    CR -->|3 e 8 entregas| LU[Mais um lugar no balcão]
```

A feira avança no mesmo passo de 0,25 s da fazenda, depois da mesa. Nada acontece antes da primeira farinha, morango, pão ou torta. Os itens vão primeiro para quem chegou antes, tanto pela esteira quanto à mão.

Um lugar só recebe outro pedido depois que o freguês anterior chega em casa. São 12 segundos de volta, 20 de intervalo e mais 12 de ida. Com o balcão cheio, o intervalo não corre.

O pedido sai de um sorteio que depende do número dele, do tamanho do balcão e do que as máquinas da fazenda produzem naquele momento. Montar a primeira padaria muda os pedidos seguintes, e não os que já estão no balcão. Ver o [ADR 030](../adr/030-feira.md).

## V0.32 · Da margem ao fundo

```mermaid
flowchart LR
    CH[Altura do chão] --> NA[Nado]
    TC[Tecla C] --> NA
    NA -->|altura dos olhos| CA[Câmera]
    NA -->|ritmo| PA[Passo do jogador]
    NA -->|praia, vau, nadando ou mergulho| ON{Onde está}
    ON --> HU[Dicas do HUD]
    ON --> LA[Lagoa - marolas, peixes e bolhas]
    ON -->|mergulho| CL[Clima - neblina da água]
    ON -->|mergulho| SO[Som - fundo e filtros]
    CA -->|lugar e profundidade| GR[Partida]
```

| Onde se está | Quando | Altura dos olhos | Ritmo do passo |
| --- | --- | --- | --- |
| Praia | Na areia da margem | 1,55 m acima do chão | 100% |
| Vau | De 8 cm a 1,3 m de água | 1,55 m acima do chão | Cai aos poucos |
| Nadando | Onde não dá pé | 26 cm acima da água | 58% |
| Mergulho | Com **C** presa | Até 45 cm do fundo | 58% |

O passeio informa a altura do chão, e `Nado` devolve o resto. Nenhuma seta volta para a Fazenda. A simulação continua no mesmo ritmo enquanto o jogador nada, e **Espaço** também para o tempo dentro da água. Ver o [ADR 031](../adr/031-lago-nadavel.md).

## V0.33 · Do crédito ao jardim

```mermaid
flowchart LR
    CR[Créditos] -->|comprar na loja| ES[Estoque]
    ES -->|devolver pelo mesmo preço| CR
    ES -->|colocar, de cima ou a pé| TE[Terreno]
    TE -->|levantar ou guardar| ES
    OB[Portas, obras e esteiras] -->|recusam o lugar| TE
    TE -->|recusa obra e desvia esteira| OB
    TE --> CE[Modelos, colisão e mato]
    CH[Chuva] -->|acende os lampiões| CE
    TE -->|chafariz| SO[Som]
```

Comprar, devolver, colocar e guardar são ações do jogador. Nada disso anda com o relógio, gasta energia ou muda uma receita. Por isso, a mesma fazenda produz o mesmo com e sem jardim.

| | Pedras | Cerca, vaso, banco, chafariz e estátua | Lampião e arco |
| --- | --- | --- | --- |
| Quem caminha | Pisa em cima | Contorna | Contorna, ou passa por dentro do arco |
| Esteira da indústria | Passa por cima | Contorna | Contorna, ou passa por dentro do arco |
| Esteira da coleta, no alto | Passa por cima | Passa por cima | Contorna |
| Porta de uma obra ou estufa | Podem ficar na frente | Recusa o lugar | Recusa o lugar |
| Obra nova | Recusa o lugar | Recusa o lugar | Recusa o lugar |

O lugar passa por três perguntas, nesta ordem. [Decoracao](../../game/Lar/Decoracao.cs) confere o limite da fazenda e os outros enfeites. [Industria](../../game/Lar/Industria.cs) e [Fazenda](../../game/Lar/Energia.cs) conferem obras, portas, esteiras e estufas. [Obstaculos](../../game/Lar/Obstaculos.cs) confere o que só a cena conhece, como árvores, água, inclinação e o próprio jogador. A primeira recusa vira a dica na tela. Ver o [ADR 032](../adr/032-loja-de-enfeites.md).
