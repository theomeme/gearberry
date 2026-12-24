# ADR 021 · Horizonte, clima e prado construídos por código

**Status** — Aceito na V0.29. Revisto em parte na V0.32, que abriu ao passeio o trecho depois da porteira e o lago. Ver [ADR 030](030-feira.md) e [ADR 031](031-lago-nadavel.md). Aplica ao exterior a direção do [ADR 003](003-direcao-low-poly.md). [System Design](../arquitetura/system-design.md)

## Contexto e hipótese

O jogador pediu para repensar o fundo. Na V0.28 as colinas eram esferas lisas, a ala oeste terminava em um campo vazio e as nuvens formavam um anel a 42 m, com aparência de pedras. A neblina clareava até as sombras próximas. A chuva caía apenas sobre a grade. A hipótese é que um horizonte fechado, com as mesmas formas facetadas da fazenda, faça o lugar parecer habitado sem aumentar o tempo de quadro em mais de 10%.

## Alternativas e custos

- Uma imagem de céu com montanhas teria custo quase nulo. Não daria profundidade nem combinaria com o low poly, e exigiria outra imagem para a chuva.
- Peças de um pacote low poly economizariam modelagem. Repetiriam formas visíveis da ala de 180 m e trariam outra licença para acompanhar.
- Mais neblina esconderia a borda. As cores perto do jogador continuariam lavadas.
- Terreno e paisagem por código usam a paleta e os modelos existentes. A construção acrescenta cerca de 0,2 s à abertura.

## Decisão e justificativa

[Paisagem](../../game/Lar/Paisagem.cs) cria colinas facetadas até 300 m da cerca, duas serras, bosques, pomares em fileiras, ciprestes, casas, três moinhos e a estrada da porteira. Nada disso tem colisão. Só a cerca e a porteira projetam sombra. A vegetação é dividida em setores de 95 m para a câmera descartar o que está fora da vista. A cerca mostra onde o passeio termina.

[Clima](../../game/Lar/Clima.cs) reúne céu, neblina, luz e chuva. A simulação informa apenas se chove. A neblina começa a 70 m com sol e a 6 m com chuva. As 3.200 gotas acompanham a câmera e respeitam as áreas cobertas. A mudança de tempo leva 1,8 s, e uma partida aberta começa com o céu certo.

[Prado](../../game/Lar/Prado.cs) troca as folhas soltas por tufos e flores com a luz do gramado. O mato some sob uma estufa nova e volta quando ela muda de lugar.

Os sorteios das nuvens e colinas antigas continuam no código. Árvores e rochas têm número nas partidas salvas, e retirar um sorteio mudaria todas de lugar.

## Consequências

O alcance da câmera passou de 125 m para 820 m. O ponto mais distante agora existe em todas as direções, e qualquer objeto alto precisa ser conferido contra a serra. A paisagem é igual em todas as partidas.

## Evidências

- O [antes e depois](../v0.29-fundo.png) usa a mesma câmera e uma partida nova. A [chuva](../v0.29-chuva.png) escurece o céu e as nuvens.
- Em 1280 × 720, os dez pontos medidos ficaram entre 10% mais rápidos e 7% mais lentos que na V0.28. Em 1920 × 1080, o celeiro ficou 14% mais lento, com 11,8 ms. A sala passou de 2,27 para 0,80 milhão de primitivas.
- A abertura do jogo passou de cerca de 0,7 s para 0,9 s em três execuções alternadas.
- Resultados completos no [protocolo](../arquitetura/performance.md#v029--cenário-vista-aérea-e-água-da-casa).

## Quando rever

Rever se uma região do fundo virar área explorável, porque ela precisará de colisão e de um terreno próprio. Rever se houver ciclo de dia e noite.
