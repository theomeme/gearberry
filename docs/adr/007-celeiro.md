# ADR 007 · Estoque entre a estufa e a grade

**Status** — Aceito na V0.16. O despacho instantâneo foi substituído pelo [ADR 009](009-logistica-modular.md) na V0.18. Substitui a entrega direta do [ADR 006](006-irrigacao-no-mapa.md). [System Design](../arquitetura/system-design.md)

## Contexto e hipótese

Na V0.15, a primeira colheita destinada à rede travava o coletor se o jogador ainda não tivesse uma cozinha. A hipótese é que um estoque visível permita começar a produzir antes de construir a grade e explique onde os brotos estão esperando.

## Alternativas e custos

- Manter a entrega direta exige menos estado, mas bloqueia a estufa na primeira falta de espaço.
- Criar rotas físicas editáveis exigiria um editor fora da grade e regras de colisão e transporte.
- Usar o celeiro existente exige salvar um estoque e uma ordem de entrega. Permite testar a logística com o mapa atual.

## Decisão e consequências

[Fazenda](../../game/Lar/Energia.cs) controla um [Celeiro](../../game/Lar/Celeiro.cs) no mesmo passo da irrigação. A capacidade de 12 comporta seis receitas da cozinha ou quatro da oficina. Uma saída a cada dois segundos permite escoar a reserva mais rápido que o ciclo de dez segundos da estufa. O transporte é lógico. A esteira na fachada indica o próximo destino.

O jogador pode manter a venda ou desviar as colheitas para o celeiro. A distribuição alterna tipos com vaga, sem reservar espaço. Os tubos da grade têm precedência no mesmo passo. Um fluxo contínuo da grade pode atrasar a saída do celeiro. O estoque cheio segura a próxima colheita na estufa.

## Evidências e revisão

Os [testes](../arquitetura/performance.md) verificam o balanço de brotos, o retorno após bloqueio e a produção de ração e brinquedos. Reavaliar se os jogadores não encontrarem o comando de envio, se a grade impedir o escoamento por períodos longos ou se surgirem vários cultivos. Ainda falta validar com jogadores se a capacidade e a alternância funcionam bem na campanha.
