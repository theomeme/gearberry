# ADR 026 · Torre de cultivo movida pela sobra de energia

**Status** — Aceito na V0.30. Usa a energia da grade e as esteiras do [ADR 018](018-industria-modular.md). [System Design](../arquitetura/system-design.md)

## Contexto e hipótese

Na V0.29 a estufa era a única forma de cultivo. Os componentes da mina serviam para descobertas e para o brinquedo mecânico, e a energia gerada com as baterias cheias se perdia. A hipótese é que uma cultura cara, vertical e sem água dê motivo para continuar produzindo componentes e para instalar painéis além do necessário. O critério é que a torre nunca tire energia das máquinas que cuidam dos Mochis e que o jogador entenda por que ela parou.

## Alternativas e custos

- Ligar a torre ao poço repetiria a estufa com outro desenho.
- Somar a torre à demanda da grade seria simples de explicar. Uma torre a mais poderia parar a cozinha durante a chuva.
- Uma bateria própria daria autonomia. Criaria uma segunda rede elétrica para montar no mapa.
- Usar só o que não coube nas baterias protege a grade. A torre rende pouco em uma fazenda sem folga e depende de um aviso claro.

## Decisão e justificativa

A [torre](../v0.30-torre.png) custa 6 vidros, 4 ferros e 4 componentes e ocupa 3,5 por 3,5 metros, cerca de metade da área de uma estufa. Os quatro andares rendem 4 morangos a cada 24 segundos. A saída usa as esteiras da indústria.

A cada passo, [Fazenda](../../game/Lar/Energia.cs) atende primeiro as máquinas da grade, depois as baterias, e entrega o resto às torres. Cada uma pede 4 de energia por segundo, o que um painel gera ao sol. Quando a sobra não basta, todas recebem a mesma parte e trabalham mais devagar. A luz dos andares acompanha essa parte. Na chuva não há geração, e o lote espera onde parou.

Os motores reforçados não aceleram a torre. O ritmo dela depende só dos painéis.

## Consequências

Uma grade recém-montada mostra "Sem energia de sobra" até as baterias encherem. O jogador precisa relacionar a torre, no campo, com os painéis, no quintal. O roteiro automático faz essa ligação sem dúvidas, mas isso não diz se uma pessoa a percebe.

Os morangos vão para a mesa dos Mochis e para a torta. Ainda não podem ser vendidos.

## Evidências

- Nos testes em C#, duas cópias da mesma fazenda rodaram por 240 segundos, uma delas com três torres. Energia, água, rações e brinquedos foram iguais em todos os quadros.
- Uma torre com um painel recebeu 24 segundos de luz em 24 segundos. Duas torres dividiram a sobra ao meio. Nenhuma cresceu durante a chuva.
- O roteiro `trigo` instala um painel na grade, constrói a torre e leva os morangos até a mesa.

## Quando rever

Rever o preço se jogadores guardarem componentes e nunca construírem a torre. Mostrar a sobra de energia na grade se o aviso da torre não bastar. Reavaliar a regra se painéis em excesso virarem a melhor resposta para tudo.
