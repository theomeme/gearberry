# ADR 022 · Uma vista aérea para construir tudo

**Status** — Aceito na V0.29. Substitui a câmera ortográfica própria da grade, mantida pelo [ADR 005](005-casa-no-terreno.md), e o mapa plano de tela cheia do [ADR 014](014-tubulacoes.md), usado também pelos ADRs [015](015-esteiras.md) e [018](018-industria-modular.md). Acrescenta obras vistas de cima ao [ADR 013](013-posicionamento.md). O desenvolvedor aprovou essa vista depois de jogar a V0.29, e construções novas entram nela. [System Design](../arquitetura/system-design.md)

## Contexto e hipótese

O jogador pediu para repensar a visão de grid. Na V0.28 a grade tinha uma câmera ortográfica fixa e painéis que cobriam 44% da tela. Água, coleta e mina abriam um desenho plano, com símbolos no lugar das construções. Estufas e máquinas só podiam ser posicionadas a pé. Eram três jeitos diferentes de olhar para a mesma fazenda. A hipótese é que uma câmera só, sobre a fazenda real, torne as ligações mais fáceis de entender. O critério técnico é cobrir bem menos da tela e deixar as 70 células da grade clicáveis.

## Alternativas e custos

- Redesenhar os painéis e manter as três vistas custaria menos. O jogador continuaria traduzindo o mapa para o terreno.
- Uma câmera ortográfica única mantém medidas constantes na tela. Achata a fazenda e perde a referência do horizonte.
- Construir apenas a pé preserva a imersão. Redes longas exigem caminhar dezenas de metros a cada ajuste.
- Uma câmera em perspectiva com campo de visão estreito mostra volume com pouca distorção. Toda conta de clique precisa considerar a altura do terreno.

## Decisão e justificativa

[VistaAerea](../../game/Lar/VistaAerea.cs) mantém uma câmera com campo de 34° entre 9 e 215 m do terreno. Ela enquadra a área escolhida na parte livre da tela, gira em quartos de volta e aproxima do ponto sob o cursor. As cinco camadas compartilham essa câmera.

| Camada | Tecla | O que muda |
| --- | --- | --- |
| Grade | B | Máquinas e ligações da produção |
| Obras | N | Estufas e máquinas da mina, com a prévia sob o cursor |
| Água | P | Tubos do poço às estufas e à casa |
| Coleta | V | Esteiras das estufas à doca |
| Mina | L | Esteiras das máquinas à bancada |

WASD ou o botão do meio movem, a roda aproxima, E gira e F centraliza. Na camada aberta, o telhado da casa some e mostra os cômodos. As redes são desenhadas sobre as peças reais. As regras de traçar, remover, desfazer e validar continuam nos mesmos arquivos de simulação.

**Na V0.30.** Obras ganhou duas páginas, Cultivo e Indústria, trocadas com **Q**. Cada peça tem um cartão com foto e quantas o inventário permite. Um [campo de trigo](027-trigo-e-moinho.md) se planta com um arrasto, e as vagas livres de um [galpão](025-galpao-de-vidro.md) acendem quando a peça escolhida cabe nelas. A camada **L** passou a se chamar Esteiras, porque atende também o cultivo e a mesa dos Mochis.

**Na V0.33.** Obras ganhou a terceira página, Enfeites, com oito fichas. Pedras e cercas se colocam em fila com um arrasto, e um clique em um enfeite o levanta para mudar de lugar. Ver o [ADR 032](032-loja-de-enfeites.md).

Os ícones são desenhados em [Icones](../../game/Lar/Icones.cs). A tecla F1 abre a lista de [comandos](../v0.29-comandos.png). Esc fecha primeiro o que estiver por cima.

## Consequências

P e L têm duas funções na grade. Com uma máquina selecionada, pausam a máquina e criam uma ligação. Sem seleção, abrem as redes de água e da mina. Quem conhece a V0.28 precisa reaprender a tela, e isso ainda não foi observado com outras pessoas.

Com 200 estufas, as camadas de água e de coleta levam cerca de 17 ms por quadro. Desenhar todas as etiquetas e trechos continua sendo o maior custo da vista.

## Evidências

- Painéis em 22% da tela, ou 29% com a ficha de uma máquina. O roteiro `aerea` clica nas 70 células em cada quarto de volta, testa roda, arraste, enquadramento e o retorno à grade ou ao passeio.
- Os roteiros `tubos`, `coleta`, `linha` e `pesquisa` traçam e removem redes pela câmera nova. Uma partida gravada durante as obras reabre igual.
- [Grade](../v0.29-grade.png), [água](../v0.29-agua.png), [mina](../v0.29-mina.png) e [obras](../v0.29-obras.png).
- Tempos por camada no [protocolo](../arquitetura/performance.md#v029--cenário-vista-aérea-e-água-da-casa).

## Quando rever

Rever a inclinação e as teclas se jogadores errarem o clique em terreno inclinado ou não descobrirem as camadas. Agrupar etiquetas distantes se uma fazenda real passar de 100 estufas.
