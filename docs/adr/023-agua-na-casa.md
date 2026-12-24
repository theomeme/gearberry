# ADR 023 · Água do poço na casa e rodízio dos Mochis

**Status** — Aceito na V0.29. Acrescenta um destino à rede do [ADR 014](014-tubulacoes.md) e uma fonte de inspiração ao [ADR 019](019-pesquisa.md). Desde a V0.30, a sede espera o lanche do [ADR 028](028-mesa-dos-mochis.md) terminar. [System Design](../arquitetura/system-design.md)

## Contexto e hipótese

O jogador pediu que o poço chegasse à casa para os Mochis beberem. Na V0.28 a tigela só aparecia cheia por oito segundos quando a bomba da grade entregava água ao abrigo, e apenas o Mochi branco chegava perto dela. A hipótese é que ver o resultado de um tubo na sala aproxime a construção do cuidado com os Mochis. O critério é ligar o ramal com a ferramenta que já existe, acompanhar a água até a tigela e ver os cinco beberem.

## Alternativas e custos

- Ligar a casa automaticamente ao instalar a bomba não pediria nada do jogador. Também não haveria o que construir.
- Um tanque próprio com compra na bancada criaria outra etapa. A rede de tubos já ensina a mesma ideia.
- Sede individual para cada Mochi daria mais personalidade. Exigiria cinco estados, prioridades e uma forma de explicar cada um.
- Uma tigela compartilhada com rodízio fixo usa quatro campos na gravação. Todos bebem com a mesma frequência.

## Decisão e justificativa

[Bebedouro](../../game/Lar/Bebedouro.cs) guarda até quatro porções. A casa conta como abastecida quando os tubos ligam o poço ao registro da fachada, em (8, 0). Cada porção leva oito segundos para chegar, o mesmo tempo das estufas. A chuva e a bomba desligada interrompem o envio. A bomba da grade continua enchendo a mesma tigela pelo abrigo.

Um Mochi bebe a cada 20 segundos, na ordem amarelo, azul, preto, branco e cinza. Com a tigela vazia ninguém sai do lugar. Uma rodada completa rende um ponto de inspiração.

[AguaDaCasa](../../game/Lar/AguaDaCasa.cs) mostra o [registro](../v0.29-registro.png), o cano de vidro sob as vigas, a porção em movimento, o jato e o medidor. [Trajeto](../../game/Lar/Trajeto.cs) calcula a pose de cada Mochi pelo relógio do bebedouro. Pausar, acelerar ou reabrir a partida continua a cena do mesmo ponto. A refeição do branco tem preferência.

**Hipótese de equilíbrio.** Um ponto por rodada equivale a um a cada 100 segundos, bem abaixo da ração e dos brinquedos. O valor não foi observado com jogadores.

## Consequências

O ramal é opcional e nada no jogo exige água na casa. Partidas da V0.28 começam com a tigela vazia. A contagem de água do abrigo não muda, porque a água do poço não passa por ela.

## Evidências

- Os testes em C# rodam a 5, 15, 60 e 144 passos por segundo. Cobrem o percurso, o corte do ramal, a chuva, a bomba desligada, a rodada completa, a gravação no meio da ida, a tigela cheia pela grade e sete gravações inválidas.
- O roteiro `agua` traça o ramal a partir da casa, espera a água, acompanha os Mochis até a [tigela](../v0.29-tigela.png), reabre a partida e corta o cano.
- O carinho com E funciona nos cinco Mochis e não altera a partida, conferido no roteiro `carinho`.

## Quando rever

Rever o prêmio se ele mudar a ordem das descobertas ou passar despercebido. Trocar o rodízio por necessidades individuais quando houver mais de uma ação que um Mochi possa escolher.
