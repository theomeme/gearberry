# ADR 028 · A mesa dos Mochis fecha a cadeia

**Status** — Aceito na V0.30. Acrescenta uma fonte de inspiração ao [ADR 019](019-pesquisa.md) e divide o tempo dos Mochis com a água do [ADR 023](023-agua-na-casa.md). [System Design](../arquitetura/system-design.md)

## Contexto e hipótese

A jogabilidade principal é automatizar a fazenda para cuidar dos Mochis. O [galpão](025-galpao-de-vidro.md), a [torre](026-torre-de-cultivo.md) e o [trigo](027-trigo-e-moinho.md) produzem comida, e ela precisava de um destino dentro da casa. Depois do décimo pedido, a fazenda também ficava sem meta. A hipótese é que ver os Mochis comerem juntos dê sentido à cadeia e que quatro metas curtas ajudem a descobrir cada construção. O critério é levar comida por esteira ou à mão, ver o lanche acontecer e não mudar os dez pedidos.

## Alternativas e custos

- Vender os produtos seria simples. A comida sairia da fazenda sem passar pelos Mochis.
- Trocar a ração da cozinha por pão reaproveitaria a rotina atual. Mudaria o equilíbrio de todos os pedidos.
- Um prato preferido para cada Mochi daria mais personalidade. Exigiria estados e avisos individuais, que ainda não existem.
- Uma mesa para quatro, com qualquer mistura de comida, usa um relógio só. Todos reagem da mesma forma.

## Decisão e justificativa

[Mesa](../../game/Lar/Mesa.cs) recebe morango, pão e torta, até 12 porções de cada. A comida chega por uma portinhola na fachada, em (3, 0), com esteira ou com **E**. A cerca da frente ganhou um segundo portão para a esteira passar.

O lanche começa quando há pelo menos quatro porções e já passaram 60 segundos do anterior. O azul, o amarelo, o cinza e o preto saem do lugar e se sentam à [mesa](../v0.30-lanche.png), e a comida some aos poucos. O branco continua com a ração da cozinha. Ninguém sai para beber durante o lanche, e o lanche espera quem já foi à tigela.

Cada morango rende 1 de inspiração, cada pão 2 e cada torta 4.

| Meta | O que servir em um lanche | Prêmio |
| --- | --- | --- |
| Primeiro lanche | 4 porções quaisquer | 60 créditos |
| Pão quentinho | 4 pães | 80 créditos |
| Lanche completo | 4 morangos, 4 pães e 4 tortas | 100 créditos |
| Mesa farta | 12 de cada | 150 créditos |

A meta seguinte aparece no HUD perto das construções de cultivo e na aba **Cultivo** do inventário. Depois do décimo pedido, ela também ocupa o lugar do pedido na grade.

## Consequências

A mesa é opcional. Partidas antigas começam com ela vazia, e os dez pedidos não mudam.

Um galpão que usa morangos fica com todos os que recebe. Para servir o "Lanche completo", uma das torres precisa alimentar a mesa por fora do galpão. A dica da meta pede quatro de cada, mas não explica esse detalhe.

A inspiração dos lanches se acumula rápido. Seis descobertas custam um total fixo, então o excesso só terá uso com uma nova leva.

## Evidências

- Os testes em C# rodam a 5, 15, 60 e 144 passos por segundo. Cobrem o lanche à espera de quem bebe, a sede à espera do lanche, a gravação no meio da refeição, os prêmios e a sobra que não trava a linha.
- O roteiro `mesa` serve à mão, acompanha os quatro Mochis até a mesa e de volta, cumpre três metas e soma 240 créditos e 28 de inspiração.
- Na simulação de 1.500 segundos, um campo de 12 por 8, uma torre, uma padaria de pão e uma de torta serviram 17,8 porções por lanche. O primeiro pão chegou entre 245 e 300 segundos depois das obras prontas.

## Quando rever

Rever os valores se a mesa tornar a ração e os brinquedos irrelevantes. Rever a dica se jogadores travarem no "Lanche completo". Desde a V0.32, a [feira](030-feira.md) disputa a mesma comida, e vale observar se alguém deixa de servir a mesa. Dar um prato preferido a cada Mochi quando as necessidades individuais entrarem no jogo.
