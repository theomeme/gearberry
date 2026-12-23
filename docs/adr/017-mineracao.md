# ADR 017 · Mina, forno compartilhado e melhorias

**Status** — Aceito na V0.26. Estende os postos fixos do [ADR 011](011-extracao.md). Os lugares fixos e a entrega direta das quatro máquinas da mina foram substituídos na V0.27 pelo [ADR 018](018-industria-modular.md). Os custos e o lugar das melhorias foram substituídos na V0.28 pelo [ADR 019](019-pesquisa.md). Custos das máquinas e receitas continuam valendo. [System Design](../arquitetura/system-design.md)

## Contexto e hipótese

Na V0.25 a fila deixou visível que o celeiro distribui menos do que as estufas colhem, mas o jogador não tinha como aumentar essa vazão. Tábuas e pedras serviam apenas para construir. A hipótese é que um recurso processado e disputado crie uma escolha de produção. O critério é produzir ferro e vidro no mesmo forno, montar componentes e gastar o mesmo lote em uma de duas melhorias com efeitos diferentes, preservando tudo ao salvar.

## Alternativas e custos

- Um forno para cada material simplificaria a operação. A escolha se reduziria a esperar.
- Máquinas livres no terreno, ligadas por esteiras, dariam controle sobre o traçado. Exigiriam cargas de vários tipos na rede do [ADR 016](016-fila-fisica.md), entradas por máquina e outro editor.
- Postos fixos com entrega direta reutilizam o ciclo, a gravação e o foco da V0.20. O transporte entre as máquinas fica implícito.

## Decisão e justificativa

[Inventario](../../game/Lar/Inventario.cs) passa a tratar seis máquinas com a mesma regra. Cada lote é uma receita com entradas e saídas a cada 12 segundos.

| Máquina | Custo | Lote |
| --- | --- | --- |
| Perfuratriz | 4 tábuas e 4 pedras | 2 minérios |
| Draga | 4 tábuas e 2 pedras | 2 areias |
| Forno | 2 tábuas e 8 pedras | 2 minérios em 2 ferros, ou 2 areias em 2 vidros |
| Montadora | 4 tábuas e 4 ferros | 2 ferros e 1 vidro em 1 componente |

Os insumos saem do saldo no fim do lote, junto com a entrega. Sem insumos, a máquina espera e conserva o progresso. Não existe material preso em uma máquina pausada. Trocar a receita do forno também conserva o progresso.

As melhorias são permanentes e custam três componentes cada. A **saída rápida**, com mais quatro ferros, reduz o intervalo do celeiro de quatro para dois segundos. Os **motores reforçados**, com mais quatro vidros, dobram o ritmo das seis máquinas. A primeira responde à fila de brotos e a segunda acelera a expansão.

O pátio fica em uma encosta a oeste da pedreira. O declive e duas árvores já impediam estufas ali, portanto as partidas anteriores não têm construções no caminho. As duas árvores deram lugar à mina e seus números continuam reservados.

## Consequências

Os minerais não acabam e as máquinas não consomem energia nem combustível. Depois das duas melhorias, os componentes deixam de ter uso até a próxima versão. A saída rápida ajuda pouco quando cozinha e oficina já estão cheias.

Durante a validação, o processo abortava em parte dos encerramentos por causa de materiais do C# ainda à espera do coletor de lixo. [Oficina](../../game/Lar/Oficina.cs) agora os descarta quando o passeio sai da cena.

## Evidências e revisão

[Testes de domínio](../../testes/Program.cs) e o percurso `mina` no [Godot](../../testes/solar.gd) cobrem custos, falta de insumos, troca de receita, melhorias, gravação e migração. Ver [validação](../arquitetura/performance.md). Rever a decisão se jogadores deixarem o forno em uma única receita, se sempre escolherem a mesma melhoria primeiro ou quando as máquinas puderem ser posicionadas.
