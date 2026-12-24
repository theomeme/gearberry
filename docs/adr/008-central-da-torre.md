# ADR 008 · Regras da torre do moinho

**Status** — Aceito na V0.17. Complementa o [ADR 007](007-celeiro.md). Desde a V0.30, um anexo ao lado da torre mói trigo, conforme o [ADR 027](027-trigo-e-moinho.md). A central não mudou. [System Design](../arquitetura/system-design.md)

## Contexto e hipótese

Na V0.16 a distribuição alternava tipos e o coletor esperava com o celeiro cheio. A tecla E na estufa antes do poço deixava a ação sem explicação. A hipótese é que um terminal no moinho permita perceber por que uma entrega mudou de destino e que uma dica no local ajude o jogador a concluir a montagem.

## Alternativas e custos

Regras livres exigiriam editor, validação de expressões e resolução de conflitos. Gravar as decisões automáticas como interruptores das máquinas perderia a escolha manual do jogador. Três condições predefinidas permitem verificar os conflitos e manter o estado manual. O custo é limitar os gatilhos e as ações disponíveis.

## Decisão e justificativa

A [Central](../../game/Lar/Central.cs) pertence à Fazenda e funciona mesmo com a interface fechada. Todas as regras são opcionais. Com envio ao celeiro e estoque cheio, a venda libera um lote por um crédito. A meta compara as rações entregues nos últimos 60 segundos simulados com 1, 3 ou 5. Os Mochis recebem as refeições direto, por isso a medida é vazão. O histórico próprio da torre atravessa mudanças de pedido.

Se a taxa ficar abaixo da meta, a cozinha ganha preferência sobre a escolha do jogador. A vaga e a disponibilidade continuam obrigatórias. Abaixo de 20%, 35% ou 50% da bateria ativa, a proteção suspende as oficinas, inclusive as entradas e saídas, sem alterar o interruptor manual. Sem bateria ativa a condição fica inativa. Consumo e produção usam a mesma leitura de carga no início do passo.

## Consequências, evidências e revisão

Priorizar continuamente a cozinha pode atrasar brinquedos. Uma carga oscilando junto ao limite pode alternar a suspensão com frequência. Reavaliar a necessidade de uma margem de retomada se isso ocorrer em partidas. O [protocolo](../arquitetura/performance.md) cobre falta de vagas, excedentes, retomada, histórico e energia. Resta observar se um jogador descobre a torre e entende a diferença entre preferência escolhida e efetiva.
