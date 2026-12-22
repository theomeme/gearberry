# ADR 004 · Integrar interior e exterior na mesma partida

**Status** — A travessia foi substituída pelo [ADR 005](005-casa-no-terreno.md). A rede compartilhada permanece aceita. Rede compartilhada na V0.11 e porta na V0.12, mantidas na V0.13. [System Design](../arquitetura/system-design.md)

## Contexto e alternativas

A fachada e as salas têm escalas diferentes. Usar apenas atalhos limita a exploração. Encaixar a casa fisicamente na fachada exigiria refazer proporções. Carregar uma cena independente exigiria coordenar a continuidade da simulação e a transferência do jogador.

## Decisão e motivo

Manter a Fazenda ativa durante o passeio. Usar uma [vista auxiliar pela porta](../arquitetura/renderizacao.md) e transferir a pose entre câmeras ao cruzar a soleira. O arco dos Mochis é uma passagem interna. A [gravação](../arquitetura/persistencia.md) inclui o ambiente de retomada.

## Consequências e evidência

Os dois ambientes coexistem e a abertura exige uma segunda vista. A posição das portas, as máscaras de luz e os limites de movimento precisam permanecer alinhados. No [teste porta](../arquitetura/performance.md), a partida retomou nos Mochis e o jogador voltou à fazenda com cinco entregas de água, ante duas no início.

**Reavaliar** se a passagem gerar picos de tempo de quadro ou se novas salas tornarem cara a manutenção simultânea dos ambientes. As medições estáticas atuais não cobrem esse custo.
