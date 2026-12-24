# ADR 019 · Pesquisa com dois custos

**Status** — Aceito na V0.28. Substitui os custos e o lugar das duas melhorias do [ADR 017](017-mineracao.md). Estende as esteiras do [ADR 018](018-industria-modular.md) e a torre do [ADR 008](008-central-da-torre.md). Desde a V0.29, uma rodada de água na casa também rende inspiração, conforme o [ADR 023](023-agua-na-casa.md). Desde a V0.30, os lanches da mesa também rendem, conforme o [ADR 028](028-mesa-dos-mochis.md). [System Design](../arquitetura/system-design.md)

## Contexto e hipótese

Na V0.27 os componentes perdiam o uso depois das duas melhorias da bancada, e cuidar dos Mochis não mudava o que a fazenda podia construir. A hipótese é que dois custos de origens diferentes façam jogadores escolher ordens diferentes e saber explicar a escolha. O critério técnico é pagar cada descoberta uma única vez, respeitar a ordem dos ramos, gravar o progresso e abrir partidas antigas sem bloquear nada que já funcionava.

## Alternativas e custos

- Pontos por tempo ou por cliques seriam simples. Premiariam a espera, sem relação com a fazenda.
- Só componentes manteria uma moeda. A mina bastaria para tudo, e os Mochis ficariam fora da expansão.
- Escolhas exclusivas dariam mais peso a cada decisão. Um erro cedo custaria a partida inteira.
- Um laboratório próprio daria um lugar à pesquisa. Exigiria outra máquina e outra linha antes de saber se a escolha interessa.
- Dois custos pagos na torre reutilizam a central. O jogador precisa acompanhar duas produções.

## Decisão e justificativa

[Pesquisa](../../game/Lar/Pesquisa.cs) guarda a inspiração e as descobertas. Cada ração entregue rende 2 e cada brinquedo rende 3, o mesmo que os brotos gastos. Os componentes saem do inventário. A segunda descoberta de cada ramo exige a primeira, e todas cabem em uma partida.

| Ramo | Primeira | Custo | Segunda | Custo |
| --- | --- | --- | --- | --- |
| Fazenda | Saída rápida | 30 + 5 | Posto de troca | 90 + 15 |
| Indústria | Motores reforçados | 15 + 10 | Separador | 45 + 30 |
| Mochis | Brinquedo mecânico | 30 + 10 | Esteira elevada | 60 + 20 |

O primeiro número é a inspiração e o segundo são os componentes.

- **Posto de troca.** Doze brotos vendidos viram um componente em vez de doze créditos. O jogador pode desligar.
- **Separador.** O trecho marcado só aceita um item. Na bifurcação, esse item sempre segue pelo trecho marcado. Isso vale para qualquer trecho do chão, sem peça extra.
- **Brinquedo mecânico.** A oficina usa um componente do inventário por brinquedo, que rende 9. Sem componentes ela faz o comum. O jogador pode desligar.
- **Esteira elevada.** Uma reta de 4 a 12 metros sobe, passa sobre as linhas do chão e desce. O item do chão e o suspenso ocupam o mesmo metro sem se misturar. O jogador sobe pela escada e anda no piso de vidro, com a carga sob os pés.

Partidas sem pesquisa mantêm as melhorias compradas como descobertas e recebem inspiração pelas entregas antigas, até 60. O teto permite escolher logo sem entregar a árvore pronta.

## Consequências

Saída rápida e motores deixam de custar ferro e vidro e não são mais comprados na bancada, que agora aponta para a torre. Os motores passam de três para dez componentes. Uma partida da V0.27 que ainda não os tinha paga mais.

A elevada é a única esteira que bloqueia a passagem de quem caminha. Ela precisa de terreno livre embaixo, e duas elevadas não se cruzam. Depois das seis descobertas a inspiração fica sem uso até uma próxima leva.

## Evidências

- Os testes em C# rodam a 5, 15, 60 e 144 passos por segundo. Cobrem débito, ordem, soma da árvore, troca, brinquedo mecânico, separador, cruzamento, devolução, gravação, migração e arquivos incoerentes.
- O roteiro `pesquisa` compra as seis descobertas, desenha a [linha separada](../v0.28-editor.png), sobe no [vidro](../v0.28-vidro.png), confere os corrimãos e reabre a partida.
- Na campanha automatizada as entregas somam 270 de inspiração em cerca de 11 minutos. Uma montadora com dois fornos fez 12 componentes nos primeiros 4 minutos. São ritmos de roteiro, sem as pausas de quem joga.
- Resultados, desempenho e limites estão no [protocolo](../arquitetura/performance.md#v028--pesquisa).

## Quando rever

Rever os custos se jogadores comprarem sempre na mesma ordem ou não souberem explicar a escolha. Rever as fontes se um dos custos sobrar durante a partida inteira. Acrescentar descobertas se a inspiração acumulada causar frustração.
