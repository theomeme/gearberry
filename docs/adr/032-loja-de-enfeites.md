# ADR 032 · Os créditos da feira compram enfeites

**Status** — Aceito na V0.33. Abre a loja que o [ADR 030](030-feira.md) deixou para depois e acrescenta uma página às obras do [ADR 022](022-vista-aerea.md). A loja na feira, antes de sementes e terrenos, veio do pedido do desenvolvedor. Itens, preços e devolução são hipóteses. [System Design](../arquitetura/system-design.md) · [Fluxo](../arquitetura/fluxo-de-dados.md#v033--do-crédito-ao-jardim)

## Contexto e hipótese

Na V0.32, a feira paga por pedidos sem fim, e os créditos compram o mesmo que antes dela. Em 25 minutos simulados entraram 524 créditos sem ninguém no balcão e 950 com uma visita por minuto. O desenvolvedor pediu usos para eles, a começar por uma loja de decoração na própria feira. Ela é pequena, aparece bem no devlog e não mexe no equilíbrio da produção. Sementes e terrenos ficam para depois.

A hipótese é que um jardim escolhido e montado pelo jogador dê destino aos créditos depois do décimo pedido e motivo para voltar à feira.

O critério é comprar, devolver, colocar, mudar de lugar, guardar e reabrir a partida sem perder créditos nem enfeites. A produção tem de ser idêntica com e sem jardim. Um enfeite não pode fechar uma porta ou uma esteira sem aviso, e partidas da V0.32 precisam abrir.

## Alternativas e custos

**Onde comprar**

- Cobrar na barra de obras, como uma máquina, pouparia a caminhada. A feira continuaria a ser só um balcão de entrega.
- Uma página no painel de encomendas dispensaria um lugar novo. Os enfeites virariam fotos em uma lista, sem tamanho.
- Um carrinho no pátio mostra as peças com o preço ao lado e fica no caminho de quem entrega. Exige modelo, colisão e alguém para atender. A compra vai para um estoque, para ninguém voltar lá a cada peça.

**O que acontece com o preço**

- Perder os créditos ao remover tornaria cada escolha definitiva, e quem erra um jardim pagaria duas vezes.
- Devolver uma parte criaria uma conta a cada mudança, sem decisão interessante por trás.
- Devolver tudo não afeta a economia, porque o enfeite não produz. Os créditos voltam inteiros quando a fazenda precisar de uma máquina.

**Onde colocar**

- Lugares marcados garantiriam um jardim arrumado e nada no caminho. Todas as fazendas ficariam iguais.
- Posição e ângulo livres pediriam mira fina, e uma cerca dificilmente encontraria a outra.
- Encaixe de meio metro com quatro giros faz as cercas se encostarem e mantém a colisão simples.

## Decisão e justificativa

[Decoracao](../../game/Lar/Decoracao.cs) é C# puro. Guarda o que está no estoque e o que está no terreno, e nada nela depende do tempo.

| Enfeite | Preço | O que tem de próprio |
| --- | --- | --- |
| Pedras de caminho | 4 créditos | Ficam embaixo dos pés, das esteiras e dos outros enfeites |
| Cerca branca | 6 créditos | Tem 2 m e encosta na vizinha em linha, em canto ou em T |
| Vaso de flores | 10 créditos | |
| Banco de jardim | 20 créditos | |
| Lampião | 25 créditos | Acende na chuva |
| Arco de flores | 45 créditos | Dá passagem entre os pés |
| Chafariz | 120 créditos | A água corre e se ouve de perto |
| Estátua de Mochi | 250 créditos | |

- **Preço.** Um de cada soma 480 créditos, perto do que a feira da V0.32 rendeu sozinha em 25 minutos simulados. O [jardim das fotos](../v0.33-jardim.png), com 17 peças, custa 577.
- **Devolução.** A loja aceita de volta pelo mesmo preço. Quem gastar os 45 créditos iniciais em um banco e quatro cercas recupera tudo e ainda monta a primeira máquina.
- **Sem bônus.** Um enfeite não dá inspiração, não atrai fregueses e não muda o humor dos Mochis. Um bônus faria do jardim mais uma máquina, com uma disposição certa.
- **Sempre aberta.** A loja atende antes do primeiro pedido da feira. Quem chega cedo encontra o carrinho e as peças baratas.
- **Limite.** São 400 enfeites, somados estoque e terreno. Assim, guardar uma peça sempre cabe no estoque.

**A loja fica à esquerda de quem sai.** O [carrinho](../v0.33-loja.png) mostra miniaturas dos próprios modelos, e um Mochi cor de ameixa atende. Como os outros, ele não tem nome. **E** abre a [vitrine](../v0.33-vitrine.png), onde **1–8** compram e **Shift** leva cinco de uma vez.

**Colocar usa a mesma vista de cima.** Os enfeites são a [terceira página](../v0.33-enfeites.png) das obras. Um clique coloca, e um clique em um enfeite o levanta. Arrastar muda de lugar, ou faz uma fila com pedras e cercas. **R** gira, e **Del** guarda sem custo em qualquer página das obras. Também dá para colocar a pé, com **N** e **E**.

**Um enfeite não fecha o que já funciona.** As portas da casa, das obras e das estufas, a porteira e as esteiras recusam o lugar, com o motivo na tela. A regra vale nos dois sentidos, então uma esteira nova também contorna o enfeite. As esteiras baixas passam sobre as pedras e por dentro do arco. As da coleta, no alto, só desviam do lampião e do arco.

## Consequências

- Os créditos ganham um destino opcional. Quem não gosta de decorar continua com o saldo parado, e sementes e terrenos seguem no [roadmap](../roadmap.md).
- **Q** passa a dar a volta em três páginas de obras, e a página de enfeites tem oito fichas em vez de seis.
- Uma obra nova recusa o lugar de um enfeite. O jogador precisa guardá-lo antes.
- Depois do décimo pedido, das metas da mesa e do terceiro lugar no balcão, o objetivo na tela aponta para a loja até a primeira compra.
- Gravar na V0.32 descarta os enfeites e os créditos gastos neles.

## Evidências

- Os testes em C# fizeram dez mil escolhas ao acaso entre comprar, devolver, colocar e guardar. Em todas, créditos, estoque e terreno somaram o mesmo valor.
- Uma fazenda com 140 enfeites produziu o mesmo que outra sem nenhum, a 5, 60 e 144 passos por segundo. Os números de produção dos testes anteriores não mudaram.
- Em 600 combinações sorteadas de esteira e enfeite, a recusa foi a mesma nos dois sentidos. Treze gravações adulteradas foram recusadas.
- O roteiro `loja` compra por tecla e botão, devolve, coloca a pé e de cima, faz filas, muda de lugar, gira e guarda. Também confere as recusas, as esteiras e os lampiões na chuva.
- O teste de colisão mediu os oito modelos em dois giros, sem parede invisível nem objeto atravessável. Uma caminhada da entrada até o balcão da loja terminou sem atalho.
- A primeira medição com o jardim cheio achou um defeito. Colocar uma peça comparava cada tufo de capim com todos os enfeites e travava um quadro por 53 a 69 ms. Agora são 12 ms, o tempo de um quadro comum.
- Os tempos de quadro estão no [protocolo](../arquitetura/performance.md#v033--loja-de-enfeites).

Nada disso diz se alguém quer decorar, nem se os preços pesam. Falta uma pessoa jogar.

## Quando rever

Rever os preços se os créditos continuarem sobrando ou se ninguém passar das peças baratas. Rever a devolução integral se ela tirar o peso da escolha. Rever a falta de bônus se os jogadores esperarem que os Mochis usem o jardim. Rever o limite se alguém chegar perto de 400. Se ninguém comprar, sementes e terrenos respondem melhor à pergunta sobre os créditos.
