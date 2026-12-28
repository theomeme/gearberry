# ADR 030 · A feira da porteira compra o que a fazenda faz

**Status** — Aceito na V0.32. Dá um segundo destino à cadeia do [ADR 028](028-mesa-dos-mochis.md) e abre ao passeio um trecho do fundo do [ADR 021](021-cenario-continuo.md). Preços, prazos e paciência são hipóteses. A loja que este registro deixou para depois chegou na V0.33, no [ADR 032](032-loja-de-enfeites.md). [System Design](../arquitetura/system-design.md) · [Fluxo](../arquitetura/fluxo-de-dados.md#v032--da-linha-ao-freguês)

## Contexto e hipótese

Na V0.30, pães, tortas e morangos só iam para a mesa dos Mochis. Depois das quatro metas, produzir mais não mudava nada. O desenvolvedor pediu a feira para a V0.32. A hipótese é que pedidos com prazo e pagamento deem motivo para ampliar a linha e decidir o que vai para a mesa e o que vai para fora.

O critério é abastecer a feira por esteira e à mão, ver o freguês chegar, receber e pagar, e não perder nenhum item no caminho. Os dez pedidos da grade e as metas da mesa não podem mudar.

## Alternativas e custos

**Como vender**

- Uma caixa que paga por qualquer comida seria simples. Bastaria produzir sempre a mais cara.
- Um painel de encomendas dispensaria um lugar novo. A comida sumiria em uma lista, e este é um jogo de ver a produção passar.
- Fregueses no balcão mostram o pedido, a espera e a entrega. Exigem terreno, colisão, caminho e animação.

**O que fazer com um pedido que ninguém atende**

- Cobrar créditos castigaria quem ainda monta a linha.
- Esperar para sempre fecharia o balcão com um pedido difícil.
- Tirar só a gorjeta e, bem depois, liberar o lugar custa pouco ao jogador e mantém a feira andando.

## Decisão e justificativa

[Feira](../../game/Lar/Feira.cs) é C# puro e avança no passo fixo da fazenda. Ela abre quando a fazenda produz a primeira farinha, morango, pão ou torta. Uma torre ou um campo de trigo já basta.

| Produto | Preço | Preparo no prazo |
| --- | --- | --- |
| Farinha | 1 crédito | 4 s por unidade |
| Morango | 2 créditos | 8 s por unidade |
| Pão | 4 créditos | 8 s por unidade |
| Torta | 8 créditos | 10 s por unidade |

- **Preço.** Cada comida vale o dobro da inspiração que daria na mesa. A farinha vale pouco porque é só o começo da cadeia.
- **Pedido.** Os fregueses só pedem o que a fazenda sabe fazer. Pelo menos metade dos pedidos quer o produto mais trabalhoso. Com uma padaria pronta, ninguém pede farinha, porque o moinho é um só e a encomenda disputaria com o pão.
- **Prazo.** São 45 segundos mais o preparo. Dentro dele, o freguês deixa uma gorjeta de metade do valor. Depois, paga o valor normal por mais 120 segundos e então desiste.
- **Desistência.** O que já estava na cesta volta para o inventário. O botão **Dispensar** faz o mesmo na hora, e ninguém é cobrado.
- **Balcão.** Começa com um lugar. O segundo abre depois de três entregas e o terceiro depois de oito. Os pedidos crescem junto com o balcão.
- **Repetição.** O sorteio depende só do número do pedido, do tamanho do balcão e do que a fazenda faz. A mesma fazenda recebe os mesmos fregueses em qualquer taxa de quadros e depois de reabrir a partida.

**A esteira chega à porteira.** A entrada fica em (−1, 17). A banca guarda 12 de cada produto e passa um item por vez para as cestas, na ordem de chegada. O que não couber vai para o inventário, como na mesa. Quem prefere entregar à mão usa **E** no balcão ou o botão do [painel](../v0.32-encomendas.png), e os itens seguem a mesma ordem.

**Um pátio do lado de fora.** [Praca](../../game/Lar/Praca.cs) nivela uma área de 10,5 por 8,2 m depois da porteira, com terra batida, cerca e colisão. A porteira fica aberta, e os fregueses entram por uma cancela na estrada. [Barraca](../../game/Lar/Barraca.cs) monta a banca, as lousas com cada pedido e os Mochis da vila. O pátio aparece na mesma [vista aérea](../v0.32-esteira.png) das outras redes, sem outra câmera, e não aceita construções.

**Mochis da vila só pela cor.** Os fregueses usam cores que não existem entre os cinco da casa. Eles não têm nome, como os demais.

**Sem loja de decoração.** Ela continua como ideia no [roadmap](../roadmap.md). Primeiro é preciso saber se atender pedidos agrada.

## Consequências

- A mesa e a feira disputam a mesma comida. Um separador, uma segunda torre ou uma esteira própria resolve, e essa escolha é o quebra-cabeça da versão.
- Os créditos voltam a entrar depois do décimo pedido. Eles compram o mesmo que antes, porque nada novo foi criado para gastá-los.
- A fazenda ganhou um limite que não é um retângulo. O passeio, a gravação e a vista aérea tratam o pátio como um trecho depois da cerca.
- Gravar na V0.31 descarta a feira. A banca e os pedidos em andamento se perdem, e os créditos ficam.

## Evidências

- Os testes em C# rodam a 5, 15, 30, 60 e 144 passos por segundo e chegam à mesma feira. Cobrem chegada, entrega parcial, gorjeta, atraso, dispensa, desistência, balcão cheio, sobra e gravação no meio de um pedido. Dezessete gravações adulteradas são recusadas.
- Em 600 segundos de morangos com dispensas no caminho, a soma entre esteira, banca, cestas e inventário bateu em todos os passos.
- O roteiro `feira` usa mouse e teclado na partida real. Ele traça a esteira até a porteira, entrega à mão, recebe a gorjeta, dispensa um freguês e reabre a partida dentro do pátio.
- Esse roteiro achou um defeito que os testes de regra não veem. A colisão dos roletes invadia em 4 cm o metro da porta, e o editor recusava qualquer esteira até a feira. A colisão foi corrigida, e o roteiro passou a traçar a esteira até a porteira em toda execução.
- Um campo, uma torre e duas padarias, em 1.500 segundos, entregaram 7 de 14 pedidos sem ninguém na feira, com 524 créditos. Com uma visita por minuto, foram 11 de 19 pedidos e 950 créditos. Nos dois casos sobraram pães e tortas, e o que faltou foi morango.
- Em 9,6 por 6,8 m de pátio, o teste de colisão mediu 0,7 m² de parede invisível e nenhum objeto atravessável.
- Os tempos de quadro estão no [protocolo](../arquitetura/performance.md#v032--feira-e-lago).

Nada disso diz se os preços motivam ou se o prazo aflige. Falta uma pessoa jogar.

## Quando rever

Rever os preços se a venda fizer o jogador abandonar a mesa, ou se os créditos se acumularem sem uso. Rever o prazo se a gorjeta quase nunca vier com uma linha bem montada. Rever o balcão se três fregueses parecerem poucos em uma fazenda grande. Reabrir a decisão sobre a loja quando houver o que comprar.
