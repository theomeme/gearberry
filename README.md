# Gearberry

Em **Gearberry**, você automatiza uma fazenda para cuidar dos **Mochis**, bichinhos com um broto na cabeça. Conecte máquinas na grade, ajuste a produção e passeie pela fazenda em primeira pessoa para ver a ração chegar à tigela do Mochi.

Jogo para um jogador, em desenvolvimento com Godot 4 e C#. Para rodar em outra máquina, instale o [Godot .NET e o SDK .NET](docs/devlogs/devlog-01.md), importe [game/project.godot](game/project.godot) no editor, compile e pressione **F5**.

O [roadmap](docs/roadmap.md) separa os marcos jogáveis das propostas para as próximas versões.

## Arquitetura e decisões

O [System Design](docs/arquitetura/system-design.md) reúne os diagramas Mermaid e os registros de decisão arquitetural (ADRs). Consulte as [bibliotecas de código](docs/arquitetura/componentes.md), os [modelos, sons e licenças](docs/arquitetura/gerenciamento-de-assets.md) e o [protocolo de validação](docs/arquitetura/performance.md) para comparar mudanças.

## V0.33 · Loja de enfeites

Execute `./Jogar.command` e escolha **Explorar fazenda** ou continue uma partida. O [antes e depois](docs/v0.33-antes.png) compara o pátio da feira e a frente da casa com os da V0.32.

**Na loja**

1. Saia pela porteira, no lado oposto ao da casa. O [carrinho de enfeites](docs/v0.33-loja.png) fica à esquerda, em frente à barraca da feira, e está sempre aberto.
2. Use **E** no balcão para abrir a [vitrine](docs/v0.33-vitrine.png). **1–8** compram, e com **Shift** vão cinco de uma vez. Os 45 créditos do começo pagam um vaso, uma pedra e cinco cercas.
3. O botão **Devolver** paga o mesmo preço da compra. Os enfeites não mudam a produção.

**No jardim**

1. Na loja, pressione **N** para ir à vista de cima com uma peça na mão. Longe dela, use **B**, **N** e depois **Q** até a página [Enfeites](docs/v0.33-enfeites.png).
2. Clique para colocar e use **R** para girar. Com pedras ou cercas, arraste para fazer uma fila.
3. Clique em um enfeite para levantá-lo e clique outra vez no lugar novo, ou arraste de um ponto ao outro. **Delete** guarda a peça no estoque, sem custo.
4. A pé, **N** mostra a prévia à sua frente e **E** coloca. Passe por dentro do [arco](docs/v0.33-jardim.png), ouça o chafariz de perto e espere a [chuva](docs/v0.33-chuva.png) acender os lampiões.

A dica na tela diz por que uma peça não cabe. Portas, passagens e esteiras ficam livres. Só as pedras podem ficar no caminho, embaixo dos pés, das esteiras e dos outros enfeites. **O**, na vista de obras, leva de volta à loja.

Partidas da V0.32 continuam valendo. Ninguém jogou esta versão ainda, e os preços saíram de contas.

## V0.32 · Feira da porteira e lago para nadar

Execute `./Jogar.command --versao V0.32` e escolha **Explorar fazenda** ou continue uma partida. O [antes e depois](docs/v0.32-antes.png) compara a porteira e o lago com os da V0.31.

**No lago**

1. Pressione **4** e segure **W**. A água sobe pelo corpo até você [boiar](docs/v0.32-nado.png). A pé, siga a trilha à direita da casa até a placa.
2. Segure **C** para [mergulhar](docs/v0.32-mergulho.png) e solte para voltar à superfície. Não há limite de fôlego. **Shift** nada mais rápido.

**Na feira**

1. Saia pela porteira, no lado oposto ao da casa, ou pressione **O** e depois **F**. A feira abre com a primeira farinha, morango, pão ou torta da fazenda, conforme o guia da V0.30 abaixo.
2. Um Mochi da vila chega com uma cesta. A lousa acima dele e o [painel de encomendas](docs/v0.32-encomendas.png), em **O**, mostram o que falta e quanto tempo resta para a gorjeta.
3. Para entregar à mão, recolha os produtos nas máquinas e use **E** no [balcão](docs/v0.32-feira.png).
4. Para entregar sozinho, pressione **L** e termine uma esteira na entrada **E** [da porteira](docs/v0.32-esteira.png). A barraca guarda 12 de cada produto, e a sobra vai para o inventário.
5. Com três entregas, abre outro lugar no balcão. Com oito, o terceiro.

O atraso custa só a gorjeta, que é metade do valor. Quem espera demais vai embora sem pagar, e o que estava na cesta volta para o inventário. O botão **Dispensar** faz isso na hora.

Partidas da V0.31 continuam valendo. Os 29 sons novos foram medidos, mas ninguém os ouviu ainda. Eles estão no fim da [página de escuta](sons/ouvir.html), nos grupos Feira e Água.

## V0.31 · Som da fazenda

Execute `./Jogar.command --versao V0.31` e escolha **Explorar fazenda** ou continue uma partida. Fones ajudam, porque cada som vem do lado certo.

1. **Campo.** Fique parado na entrada por um minuto. Há vento, grilos, rajadas e pássaros que cantam das árvores que você corta. No lago, a água e os sapos.
2. **Passos.** Ande pela trilha, pela grama e pela sala, e depois corra com **Shift**. O galpão e o piso de vidro da esteira elevada têm os próprios passos.
3. **Máquinas.** Chegue perto da bomba, da clareira, da mina ou do moinho. Cada máquina tem o próprio motor, que para quando ela espera por material. O fim de um lote também soa.
4. **Casa.** Na chuva, atravesse a porta verde. O quintal fica abafado e a chuva passa para o telhado. Sob o vidro da estufa ou do galpão, ela muda de novo.
5. **Comandos.** Construir, plantar, ligar, girar, desmontar e errar soam diferentes. Uma obra feita do alto soa no lugar dela.
6. **Volumes.** Em [Ajustes](docs/v0.31-ajustes.png), **Ambiente** controla campo, chuva e cômodos. **Efeitos** controla máquinas, passos, Mochis e botões. O volume geral vale para tudo.

**Espaço** para as máquinas e deixa o campo soando. Com **R**, os motores sobem um pouco de tom. O jogo ainda não tem música.

Para ouvir os arquivos fora do jogo e marcar os que não agradarem, abra [sons/ouvir.html](sons/ouvir.html) no navegador. O [guia dos sons](sons/README.md) explica como refazer um deles. Partidas da V0.30 continuam valendo, sem nenhuma mudança.

## V0.30 · Galpão de vidro, torre de cultivo, trigo e moinho

Execute `./Jogar.command --versao V0.30` e escolha **Explorar fazenda** ou continue uma partida. **F1** mostra [todos os comandos](docs/v0.30-comandos.png). Os materiais vêm da mina, conforme o guia da V0.27 abaixo.

1. Pressione **B** e depois **N** para abrir as [obras](docs/v0.30-obras.png). **Q** alterna entre Cultivo e Indústria, e **1–6** escolhem a peça. O cartão mostra quantas o inventário permite.
2. **Trigo.** Escolha o campo e [arraste de um canto ao outro](docs/v0.30-arrasto.png). Ele cresce em 45 segundos, ou na metade do tempo com chuva, e o [pórtico](docs/v0.30-campo.png) colhe tudo de uma passada.
3. **Moinho.** Pressione **L** e ligue a saída do campo à entrada do [moinho](docs/v0.30-moinho.png). Seis trigos viram três farinhas. Um silo no caminho guarda até 60 grãos entre as safras.
4. **Galpão.** Em Indústria, posicione o [galpão de vidro](docs/v0.30-galpao.png). Escolha forno, montadora ou padaria e clique em uma [vaga acesa](docs/v0.30-vagas.png). As esteiras chegam a um balcão e saem pelo outro. Entre a pé e veja a [ponte rolante](docs/v0.30-dentro.png) levar as peças.
5. **Torre.** A [torre de cultivo](docs/v0.30-torre.png) usa a energia que sobra na grade. Com um painel de folga e as baterias cheias, ela dá quatro morangos a cada 24 segundos.
6. **Mesa.** Leve pães, tortas e morangos até a portinhola na frente da casa, à direita da porta. Com quatro porções, os Mochis se sentam para o [lanche](docs/v0.30-lanche.png). São quatro metas, a primeira paga 60 créditos.

Sem esteiras, **E** recolhe e abastece qualquer construção, inclusive a mesa. **Delete** desmonta e devolve tudo. O [inventário](docs/v0.30-inventario.png) ganhou a aba Cultivo, e a [camada de esteiras](docs/v0.30-esteiras.png) mostra a linha inteira.

Partidas da V0.29 continuam valendo e recebem o anexo do moinho e a mesa vazia. O limite de máquinas da indústria passou de 40 para 60.

## V0.29 · Cenário, vista aérea e água para os Mochis

Execute `./Jogar.command --versao V0.29` e escolha **Explorar fazenda** ou continue uma partida. **F1** mostra [todos os comandos](docs/v0.29-comandos.png).

1. Caminhe em linha reta da entrada à porta verde. A sala, a [varanda](docs/v0.29-varanda.png) e o quintal ficam no mesmo eixo, e a varanda agora tem saída.
2. Pressione **B** para ver a [grade de cima](docs/v0.29-grade.png). Na mesma câmera, **N** abre as [obras](docs/v0.29-obras.png), **P** a [água](docs/v0.29-agua.png), **V** a coleta e **L** a [mina](docs/v0.29-mina.png). **WASD** move, a roda aproxima, **E** gira e **F** centraliza.
3. Monte a bomba do poço com **9** e três toques em **E**. Em **P**, clique no poço ou em um tubo azul e termine na **casa**. A água leva oito segundos até a [tigela](docs/v0.29-tigela.png).
4. Visite os Mochis com **6**. A cada 20 segundos um deles vai beber. Quando os cinco terminam a rodada, você ganha um ponto de inspiração. Olhe para um Mochi e use **E** para fazer carinho.
5. Espere a [chuva](docs/v0.29-chuva.png). Ela acompanha você pela fazenda e não entra na casa.

O ramal da casa é opcional. Em janelas grandes, como 2560 × 1440, o jogo desenha o cenário com menos pixels e mantém a interface nítida. Para escolher outro valor, use **Nitidez do cenário** em **Ajustes**. Partidas da V0.28 continuam valendo.

## V0.28 · Pesquisa na torre

Execute `./Jogar.command --versao V0.28` e escolha **Explorar fazenda** ou continue uma partida. As descobertas compradas na V0.27 continuam valendo.

1. Entregue rações e brinquedos aos Mochis. Cada ração rende 2 de **inspiração** e cada brinquedo rende 3. O total aparece no canto superior direito e fica dourado quando uma descoberta está ao alcance.
2. Produza **componentes** na mina, conforme o guia da V0.27 abaixo.
3. Pressione **U** para abrir a [pesquisa](docs/v0.28-pesquisa.png) na torre do moinho. São três ramos com duas descobertas cada, e a segunda exige a primeira.
4. Com o **separador**, abra o editor da mina com **L**, aponte para uma esteira e use **C** para escolher o item. Ele só passa por ali, e os outros seguem pela [outra saída](docs/v0.28-separador.png).
5. Com a **esteira elevada**, use **X** no editor e marque a subida e a descida, de 4 a 12 metros em linha reta. Ela passa [por cima das outras](docs/v0.28-cruzamento.png). Suba pela escada para ver a carga [sob o piso de vidro](docs/v0.28-vidro.png).

O posto de troca e o brinquedo mecânico podem ser desligados no mesmo painel.

## V0.27 · Indústria modular

Execute `./Jogar.command --versao V0.27` e escolha **Explorar fazenda**. Colete madeira e pedra, monte a bancada com **H** e **E** e junte 10 tábuas e 14 pedras. A serraria e a pedreira da V0.20 ajudam.

1. Pressione **M** duas vezes para ir à jazida e **N** para construir. **1–5** escolhem estufa, perfuratriz, draga, forno ou montadora. **R** gira e **E** confirma. A [prévia](docs/v0.27-previa.png) mostra entrada e saída, e o vermelho [explica o bloqueio](docs/v0.27-ocupada.png). Perfuratriz e draga precisam ficar na jazida.
2. Sem esteiras, olhe para uma máquina e use **E** para recolher o produto e [abastecer com o inventário](docs/v0.27-forno.png). **Q** alterna o forno entre ferro e vidro. **Delete** ou **Backspace** desmonta e devolve tudo.
3. Pressione **L** e ligue uma saída **S** a uma entrada **E**. Clique para marcar curvas. As [setas](docs/v0.27-mapa.png) mostram o sentido. **Z** desfaz e o botão direito remove um trecho.
4. Termine a linha na **bancada**. O que as máquinas não aceitam [segue para o inventário](docs/v0.27-linha.png). Sem essa saída, a sobra para a esteira.
5. Com quatro ferros e quatro tábuas, construa a montadora. Para produzir mais, repita a perfuratriz e o forno.

As esteiras são gratuitas e o limite é de 40 máquinas. Partidas da V0.26 mantêm as máquinas no lugar e recebem uma linha pronta.

## V0.26 · Mineração

Execute `./Jogar.command --versao V0.26` e escolha **Explorar fazenda**. Colete madeira e pedra, monte a bancada com **H** e **E** e, se quiser produzir sem coletar, instale a serraria e a pedreira conforme o guia da V0.20.

1. Pressione **M** para a extração e **M** de novo para o [pátio da mina](docs/v0.26-patio.png). Olhe para uma fundação e use **E** para construir. A bancada também constrói, em **Mineração**.
2. Instale a perfuratriz, a draga e o forno. Juntos custam 10 tábuas e 14 pedras.
3. Olhe para o [forno](docs/v0.26-forno.png) e use **Q** para alternar entre ferro e vidro. Ele faz um de cada vez.
4. Com quatro ferros e quatro tábuas, construa a montadora. Dois ferros e um vidro rendem um componente. A placa avisa quando [falta um insumo](docs/v0.26-motores.png).
5. Na bancada, escolha a [melhoria](docs/v0.26-melhorias.png). A saída rápida envia um broto do celeiro a cada dois segundos. Os motores dobram o ritmo da extração e da mina.

Cada lote leva 12 segundos. Sem insumos, a máquina espera e conserva o ciclo. Partidas anteriores continuam e recebem o pátio vazio.

## V0.25 · Esteiras em movimento

Execute `./Jogar.command --versao V0.25` e escolha **Explorar fazenda**. Monte o poço, a estufa e a esteira conforme o guia da V0.24 abaixo e escolha **Celeiro** como destino.

1. Use **1** para ver as [caixas andando](docs/v0.25-transporte.png). As setas da faixa e as barras dos distribuidores acompanham a pausa com **Espaço** e o ritmo de **R**.
2. Deixe o celeiro chegar a 12/12, sem cozinha nem oficina na grade. A [fila](docs/v0.25-fila.png) cresce a partir da doca. O HUD e a [placa ao lado do celeiro](docs/v0.25-doca.png) mostram quantas caixas aguardam.
3. Ligue uma cozinha com água na grade em **B**. Cada vaga aberta faz a fila andar.

As caixas andam a 4 m/s, com um metro para cada uma, e a rede comporta até 64. Rotas longas demoram mais. Partidas da V0.24 conservam as caixas em viagem.

## V0.24 · Esteiras e reservatórios

Execute `./Jogar.command --versao V0.24` e escolha **Explorar fazenda**. Numa partida nova, monte o poço com **9** e três toques em **E**. Abra **P**, clique no poço e na entrada **1**, feche com **P**. Use **0** e dois toques em **E** para instalar os aspersores e o coletor.

1. Pressione **V** durante o passeio. Clique na saída **1**, marque as curvas e termine na **doca** do celeiro. **R** inverte a próxima curva.
2. Confira o destino no cabeçalho. Use **Q** no mapa para trocar **Venda** por **Celeiro**. A escolha vale para toda a fazenda.
3. Ligue as demais estufas ao poço com **P**. Em **V**, clique em uma esteira e termine na saída da outra estufa. A [junção amarela](docs/v0.24-esteiras.png) funciona como distribuidor. As setas mostram o caminho mais curto até a doca.
4. O botão direito solta a ponta ou remove um trecho destacado. **Z** desfaz no editor atual. Uma [rota isolada](docs/v0.24-interrupcao.png) aparece em coral. A caixa conserva a vaga e retoma a viagem quando a saída volta a alcançar o celeiro.
5. Feche com **V** ou **Esc** para [acompanhar as caixas](docs/v0.24-transporte.png). **J** visita a última estufa. Veja o nível azul no [reservatório lateral](docs/v0.24-tanque.png). Para vê-lo encher, pause o cultivo com **0** e **E** e mantenha a bomba ligada no sol.

As esteiras são gratuitas. A viagem leva seis segundos ativos, independentemente da extensão. Partidas anteriores com o coletor instalado recebem rotas editáveis. A torre ainda controla a distribuição do celeiro para as máquinas.

## V0.23 · Desenhe a rede de irrigação

Execute `./Jogar.command --versao V0.23` e escolha **Explorar fazenda**.

1. Vá ao poço com **9** e use **E** três vezes. Abra o mapa com **P** durante o passeio.
2. Clique no poço, nos pontos de passagem e na entrada **1**. **R** inverte a curva antes de confirmar o próximo trecho. Feche com **P** ou **Esc**. Use **0** e **E** duas vezes para montar os aspersores e o coletor.
3. Construa outra estufa conforme o guia abaixo. Abra **P**, clique em qualquer ponto do tubo azul e termine na entrada **2**. Confira [as duas ligadas](docs/v0.23-ramais.png) e [a água no terreno](docs/v0.23-campo.png).
4. O botão direito solta a ponta em edição. Com a ponta solta, o botão direito sobre um tubo remove o trecho destacado. Observe [o ramal isolado](docs/v0.23-corte.png). **Z** desfaz a última edição enquanto o mapa estiver aberto. Use a roda para ampliar, o botão do meio para arrastar e **F** para enquadrar a rede.

Cruzamentos unem os tubos. Azul indica conexão ao poço, mesmo durante chuva ou pausa da bomba. Coral indica isolamento. Tubos são gratuitos e podem atravessar construções. Cada estufa conectada recebe uma unidade a cada oito segundos de bombeamento até encher sua reserva. Partidas antigas com a bomba instalada recebem uma rede inicial editável.

## V0.22 · Escolha o lugar da estufa

Execute `./Jogar.command --versao V0.22` e escolha **Explorar fazenda**. Cada expansão requer o kit do poço e da estufa principal, a bancada, 4 tábuas e 3 pedras. Para obter o primeiro lote, monte o kit com **9** e três toques em **E**, depois **0** e dois toques em **E**. Use **H**, colete na árvore e na rocha com **E** e volte com **H**. Abra a bancada com **E**, construa-a e escolha **Serrar tudo**.

1. Escolha **Posicionar estufa** na bancada ou use **N** durante o passeio. **J** leva ao campo aberto enquanto a prévia estiver ativa.
2. Ande com **WASD**, aponte com a câmera e ajuste a distância com a roda do mouse. **R** gira a [entrada](docs/v0.22-girada.png) em 90°. **X** alterna entre encaixe de 25 cm e movimento livre.
3. A [prévia verde](docs/v0.22-livre.png) permite confirmar com clique esquerdo ou **E**. O [vermelho](docs/v0.22-ocupado.png) explica o bloqueio. Clique direito ou **Esc** cancela sem gastar materiais.
4. Para construir várias, use **G** e escolha **Em série**. Confirme cada posição. Ao terminar, **J** visita a [última porta](docs/v0.22-construida.png). Entre pelo [corredor](docs/v0.22-dentro-extra.png) e use **E** para pausar o cultivo local.

As estufas antigas foram espaçadas para acomodar o modelo maior. O jogador ainda não pode deslocar uma estufa confirmada. A irrigação e as esteiras seguem automáticas.

## V0.21 · Interações em primeira pessoa

Execute `./Jogar.command --versao V0.21` e escolha **Explorar fazenda**. Aproxime-se e olhe para o objeto. A mira branca fica no centro. O ponto dourado indica o alvo e o cartão mostra o que **E** fará.

1. Vá ao [poço](docs/v0.21-poco.png) com **9**. Vire de costas e pressione **E**. [Sem o marcador](docs/v0.21-costas.png), a bomba continua por instalar. Volte a olhar para o poço e use **E** três vezes, acompanhando cada etapa.
2. Use **0** e pressione **E** duas vezes. Observe a [estufa](docs/v0.21-estufa.png) crescer. **Q** alterna o destino da colheita ao mirar na estufa principal ou no celeiro.
3. Aproxime-se do espaço entre a rocha e a bancada. Gire a câmera para escolher o alvo. **I** abre o inventário, **H** visita a bancada, **M** mostra a extração, **G** abre a logística e **B** alterna a grade. **Tab** oculta ou restaura o HUD.

O [roadmap](docs/roadmap.md) prioriza a escolha do terreno e dos trajetos antes da indústria. Nesta versão, os locais de expansão e as rotas ainda são predefinidos.

## V0.20 · Serraria e pedreira

Execute `./Jogar.command --versao V0.20` e escolha **Explorar fazenda**.

1. Use **H** para ir à clareira. Colete com **E** na árvore à esquerda e na rocha à direita. Volte com **H**, abra a bancada com **E**, construa a bancada e escolha **Serrar tudo**.
2. Na [bancada](docs/v0.20-bancada.png), invista as 4 tábuas e 3 pedras nas duas máquinas. A serraria custa 2 tábuas e 1 pedra. A pedreira custa 2 tábuas e 2 pedras. Também é possível construir com **E** junto a cada posto.
3. Use **M** a pé para ver a [extração](docs/v0.20-extracao.png). A cada 12 segundos de simulação a serraria entrega 4 tábuas e a pedreira entrega 3 pedras. Pause ou retome uma delas com **E** de perto ou pelo [inventário](docs/v0.20-controle.png) com **I**.
4. Monte o kit gratuito com **9** e três toques em **E**, depois **0** e dois toques em **E**. Use **G** para aplicar os materiais em novas estufas e **J** para visitar a ala oeste. Na grade, **M** continua movendo peças.

## V0.19 · Da coleta à segunda estufa

Execute `./Jogar.command --versao V0.19` e escolha **Explorar fazenda**.

1. Ande à esquerda do ponto de partida ou use **H** para chegar à clareira. Aproxime-se da árvore à esquerda e da rocha à direita. Use **E** em cada uma para obter 8 madeiras e 5 pedras. **I** mostra o inventário. Cada fonte se recupera em 30 segundos de simulação.
2. Volte ao centro da clareira. Use **E**, escolha **Construir bancada** (4 madeiras e 2 pedras) e **Serrar tudo**. Sobram 4 tábuas e 3 pedras. Feche com **I**. [Ver a bancada](docs/v0.19-clareira.png).
3. Monte o kit gratuito se necessário. Use **9** e três toques em **E** no poço, depois **0** e dois toques em **E** na estufa.
4. Volte com **H**, pressione **E** e escolha [Construir estufa](docs/v0.19-receita.png). Use **I** e **J** para visitar a [nova estufa](docs/v0.19-segunda.png). **G** permite construir em lote até 200 estufas no total. A grade mantém os preços em créditos.

## V0.18 · Logística e expansão da fazenda

Execute `./Jogar.command --versao V0.18` e escolha **Explorar fazenda**.

1. Monte o poço com **9** e três toques em **E**, depois a estufa com **0** e dois toques em **E**.
2. Abra **G** ou escolha **Logística** na torre. Compre uma estufa por 20 créditos, dez por 200 ou o máximo permitido pelo saldo. O limite de 200 inclui a original. Em uma partida nova, os 45 créditos compram dois módulos. Deixe no modo venda para reinvestir a renda.
3. Use **J** para visitar a [ala oeste](docs/v0.18-ala.png). Ande entre as fileiras e use **E** para pausar só a estufa próxima. A bomba do poço e o cultivo da estufa original controlam o conjunto.
4. Com **Q** na estufa original ou pelo botão de rota em **G**, envie a colheita ao celeiro. Escolha **Ver coleta** para acompanhar as [caixas](docs/v0.18-esteira.png). **K** mostra o [distribuidor](docs/v0.18-ramal.png). As esteiras aparecem no passeio e ficam ocultas durante a edição da grade.
5. Construa painel e bomba na grade e ligue a bomba ao abrigo com **L**. Após seis águas, instale a cozinha e ligue sua saída ao abrigo. Depois de seis rações faça o mesmo com a oficina. Os ramais de entrada são automáticos.
6. Em **G**, selecione um destino e clique no modo para alternar entre preferência, proporção de 80/20, exclusividade e menor reserva de receitas. A meta de ração da torre pode sobrepor a escolha. A opção Alternar faz rodízio quando há vagas.

O [painel](docs/v0.18-linha.png) conta módulos em espera, caixas em trânsito e estoque. A torre pode vender excedentes quando as 12 vagas estão ocupadas ou reservadas. As rotas seguem posições predefinidas. Para o devlog, filme a primeira compra e depois o corredor com a ala cheia. Veja a [medição de escala](docs/arquitetura/performance.md).

## V0.17 · Central da fazenda

Execute `./Jogar.command --versao V0.17` e escolha **Explorar fazenda**. Caminhe até a [torre do moinho](docs/v0.17-moinho.png), ao lado da estufa, ou pressione **T**. **E** abre e fecha a [central](docs/v0.17-central.png). A produção continua com o painel aberto. **Máquinas** mostra [estado, estoque e ciclo](docs/v0.17-monitor.png) da grade. **B** abre a construção.

| Controle na central | Efeito |
| --- | --- |
| 1, 2 ou 3 | Alternar entregas do celeiro, preferir cozinha ou preferir oficina. Sem vaga, tenta o outro tipo. |
| 4 | Vender cada broto excedente por um crédito quando o celeiro estiver cheio. |
| 5 | Preferir a cozinha se as entregas de ração nos últimos 60 segundos estiverem abaixo da meta. Clique para escolher 1, 3 ou 5. |
| 6 | Pausar as oficinas abaixo da reserva de bateria. Clique para escolher 20%, 35% ou 50%. |

Para testar a venda, use **9** e **E** três vezes no poço, depois **0** e **E** duas vezes na estufa. Pressione **Q** para enviar ao celeiro. Use **T**, **E**, **4** e **R**. Sem máquinas consumidoras, observe o estoque chegar a 12 e os créditos subirem. As regras começam desligadas. O botão de rota troca o destino das próximas colheitas.

Para gravar o antes e depois, pressione **E** na estufa antes de montar o poço nas duas versões. A V0.17 mostra [o pré-requisito e o próximo comando](docs/v0.17-orientacao.png).

## V0.16 · Celeiro automático

Execute `./Jogar.command --versao V0.16` e escolha **Explorar fazenda**.

1. Use **9** e pressione **E** três vezes no poço. Use **0** e pressione **E** duas vezes na estufa. Pressione **Q** para mandar as próximas colheitas ao celeiro.
2. Caminhe até o celeiro vermelho à direita da casa ou use **3**. Observe os [caixotes](docs/v0.16-estoque.png). **E** pausa ou retoma só as saídas. **Q** alterna o destino das próximas colheitas e preserva a reserva.
3. Use **B** para abrir a grade. Instale painel e bomba. Selecione a bomba, pressione **L** e clique no abrigo. Após seis águas, instale uma cozinha e ligue sua saída ao abrigo. Após seis rações, faça o mesmo com a oficina.
4. Volte com **B** e use **3** para ver a [esteira](docs/v0.16-envio.png). Cada máquina ativa com vaga recebe brotos automaticamente, sem tubo de entrada. A cozinha usa dois por ração e a oficina três por brinquedo. **R** acelera o tempo.

Para o devlog, compare o coletor parado sem cozinha na V0.15 com as prateleiras enchendo na V0.16. Depois mostre a primeira entrega.

## V0.15 · Primeira colheita

Execute `./Jogar.command --versao V0.15` e escolha **Explorar fazenda**. O kit é gratuito e funciona fora da grade.

1. Passe pelo portão e vire à direita. Perto do [poço](docs/v0.15-ligado.png), pressione **E** três vezes para instalar bomba, painel solar e tubo.
2. Siga a [tubulação elevada](docs/v0.15-adutora.png) junto à cerca até a estufa de vidro perto do moinho. Pressione **E** duas vezes para instalar aspersores e coletor. Você pode entrar pelo meio dos canteiros.
3. Observe a [irrigação](docs/v0.15-dentro.png), o [crescimento](docs/v0.15-cultivo.png) e a [colheita](docs/v0.15-coletor.png). Cada venda dá um crédito. A bomba solar para na chuva e quando a reserva de três águas está cheia.
4. Na estufa, **Q** alterna entre venda e envio direto para a cozinha ou oficina da grade. Sem destino livre, o coletor espera. Pressione **Q** novamente para vender o lote.

**9** leva ao poço e **0** à estufa. Depois da montagem, **E** pausa ou retoma a instalação próxima. **B** abre a grade, **Espaço** pausa a produção geral, **R** alterna 1× e 3× e **Tab** esconde a interface. Para o devlog, compare o poço da V0.14 com a bomba girando e acompanhe uma carga até a estufa.

## V0.14 · Casa no terreno da fazenda

Execute `./Jogar.command --versao V0.14` e escolha **Explorar fazenda**. Siga em frente pelo portão e atravesse a [porta verde](docs/v0.14-abrindo.png). À direita, o [arco](docs/v0.14-arco.png) leva aos Mochis. Em frente fica a varanda com vista para a produção. A placa Fazenda indica a [saída](docs/v0.14-saindo.png). Use **B** para construir, **Tab** para esconder os controles e **F3** para medir.

![Chalé do Jardim Solar no terreno](docs/v0.14-entrada.png)

A [casa](docs/v0.14-casa.png) e a [sala dos Mochis](docs/v0.14-mochis.png) compartilham o terreno e a câmera da fazenda. A [comparação com a V0.13](docs/desempenho-v0.14.md) mostra menos chamadas de desenho na travessia e mais nas vistas fixas. Para o devlog, filme a entrada e recue pela mesma porta nas duas versões, com uma máquina ligada ao abrigo.

## V0.13 · Casa e sala dos Mochis em low poly

Execute `./Jogar.command --versao V0.13` e escolha **Explorar fazenda**. Entre pela porta ou pressione **7** para a casa e **6** para os Mochis. **F3** mostra e oculta o painel. Se o macOS interceptar a tecla, use **Fn + F3**. Para repetir no interior antigo, execute `./Jogar.command --versao V0.12` na raiz atual. O atalho instala o painel apenas na cópia local de execução dessa versão.

![Sala dos Mochis com móveis do Furniture Kit](docs/v0.13-mochis.png)

A [cozinha](docs/v0.13-cozinha.png), os móveis, as camas e a decoração usam [26 modelos de Kenney](game/Modelos/Kenney/README.md). Foram mantidos os cinco Mochis, a alimentação, o novelo, a passagem automática e os pedidos. A janela redonda ganhou uma moldura de baixa contagem de polígonos.

No teste de 1280 × 720 no Mac M1, a casa passou de 26,4 para 59,1 FPS e a sala dos Mochis de 24,8 para 59,6 FPS. Veja a [comparação com o método, os tempos de quadro e as capturas](docs/desempenho-v0.13.md). Para o devlog, grave alguns segundos nas vistas 7 e 6 de cada versão com F3 aberto e aguarde 120 quadros antes de comparar.

## V0.12 · Da fazenda à sala dos Mochis

Execute `./Jogar.command --versao V0.12` e escolha **Explorar fazenda**. Atravesse a abertura da cerca e siga o caminho até a [porta verde com a placa Casa](docs/v0.12-fachada.png). Caminhe pelo meio quando as folhas se abrirem. Na sala principal, vire à direita e atravesse o [arco dos Mochis](docs/v0.12-arco.png). Para voltar, passe de novo pelo arco e siga à esquerda até a [porta Fazenda](docs/v0.12-saindo.png). A passagem é automática nos dois sentidos. A varanda continua acessível pelo arco ao lado da janela redonda.

![A casa vista pela porta aberta](docs/v0.12-abrindo.png)

A grade, os pedidos e as gravações da V0.11 continuam disponíveis. **B** alterna com a construção. Os atalhos numéricos são opcionais. Se começar por **Passear pela casa**, sair pela porta verde inicia uma nova fazenda. Escolha **Continuar** no menu para recuperar uma rede salva.

Para o devlog, grave a caminhada desde a cerca até o arco com **Tab** para ocultar os controles. Na volta, mostre o contador de entregas. Para repetir o teste de ida, gravação, retomada e saída, use `./Jogar.command --script "$PWD/testes/solar.gd" --fixed-fps 20 -- "$PWD/.tools/v012" porta`.

## V0.11 · Construir e passear

Para comparar com a V0.11, execute `./Jogar.command --versao V0.11`. O [menu](docs/v0.11-menu.png) alterna as quatro fotos da V0.10 a cada seis segundos. **Jogar demo** inicia uma partida na grade de 10 × 7 atrás da casa. **Explorar fazenda** inicia a mesma proposta a pé na entrada. Use **Continuar** para recuperar a partida salva.

1. Na grade, instale um painel e uma bomba. Selecione a bomba, pressione **L** e clique no abrigo.
2. Pressione **B** para passear enquanto a água circula. Use **WASD**, mouse, **Shift** para correr e **C** para se abaixar. **Tab** oculta a interface.
3. Durante o passeio, **1–4** levam à entrada, ao moinho, ao celeiro e ao lago. **5** leva à rede de máquinas, **6** à sala dos Mochis, **7** à casa e **8** à varanda. No exterior, o caminho à direita da casa também chega à grade.
4. Volte com **B** e use os créditos das entregas para ampliar a rede. **Espaço** pausa a produção e **R** alterna a velocidade. Para salvar, pressione **Esc** e escolha **Salvar**.

![Passeio pela rede em funcionamento](docs/v0.11-passeio.png)

O arquivo `user://partida08.json` é compartilhado com a V0.8. Salvar substitui a partida anterior. A V0.11 acrescenta a posição e o ângulo do passeio. Se uma máquina ocupar o local do jogador durante a edição, ele volta ao acesso da rede.

Para o devlog, grave a [montagem na grade](docs/v0.11-ramais.png), pressione B e Tab e acompanhe [uma entrega a pé](docs/v0.11-maquinas.png). Use 6 para mostrar a tigela.

## V0.10 · Passeio na fazenda

Na cópia anterior, execute `./Jogar.command --versao V0.10` e escolha **Explorar fazenda**. Use **WASD** para andar, **mouse** para olhar, **Shift** para correr e **C** para se abaixar. **Tab** oculta os controles e **Esc** retorna ao menu.

![Vista da entrada](docs/v0.10-entrada.png)

As teclas **1** (entrada), **2** ([moinho](docs/v0.10-moinho.png)), **3** ([celeiro](docs/v0.10-celeiro.png)) e **4** ([lago](docs/v0.10-lago.png)) levam a pontos de partida para continuar a pé. O passeio é externo e separado de **Jogar demo**, que mantém a automação e a gravação da V0.8. Os [modelos gratuitos](game/Modelos/Fazenda.md) estão incluídos.

Para o devlog, grave a entrada na vista 1 do Jardim de verão. Depois, escolha Explorar fazenda, esconda a legenda e atravesse o portão até os Mochis. O teste `./Jogar.command --script "$PWD/testes/passeio.gd"` percorre os quatro trajetos e volta ao menu.

## V0.9 · Jardim de verão

A comparação visual da V0.9 levou à decisão de procurar [assets prontos para os cenários](docs/visao-do-jogo.md#assets-de-cenário) antes de modelar novas peças.

Execute `./Jogar.command --versao V0.9` e escolha **Jardim de verão**. Use **1** para a vista geral, **2** para os Mochis e **3** para a vista aérea. **B** alterna as árvores e pedras do [Nature Kit](game/Modelos/NatureKit.md). **Tab** oculta os controles e **Esc** volta ao menu. A cena é um estudo visual separado, sem construção ou movimentação livre. **Jogar demo** continua abrindo a fazenda da V0.8 e usa a mesma gravação.

![Jardim de verão](docs/v0.9-jardim.png)

Compare a [mesma vista sem o kit](docs/v0.9-sem.png) e o [detalhe dos Mochis](docs/v0.9-pets.png). Para o devlog, grave alguns segundos na vista 1, oculte a legenda e pressione B sem trocar de câmera.

## Demo V0.8 · A fazenda dos Mochis

**No Mac**, execute `./Jogar.command --versao V0.8` para usar os comandos desta seção.

**No Windows x64**, extraia o [pacote completo da V0.8](https://github.com/theomeme/gearberry/releases/download/demos-windows/Gearberry-V0.8-Windows-x64.zip). Abra `Gearberry.exe` na pasta extraída. O pacote inclui o runtime .NET.

Escolha **Jogar demo**. Você começa com um abrigo e 45 créditos numa grade de 10 × 7. A fazenda continua funcionando enquanto você constrói ou visita a casa. Cada pedido concluído rende créditos. A mesma rede segue para o próximo pedido.

![Uma estufa divide os brotos entre a cozinha e a oficina](docs/v0.8-rede.png)

### Primeiras entregas

1. Instale um painel e uma bomba onde quiser. O painel alimenta toda a fazenda.
2. Selecione a bomba, use **Ligar** e clique no abrigo. Após seis entregas de água, a loja libera a estufa, a cozinha e a bateria.
3. Ligue outra saída da bomba à estufa. Envie os brotos à cozinha e ligue a cozinha ao abrigo. O visor de cada máquina mostra o estoque e a causa de uma parada.
4. Ao liberar a oficina, divida os brotos entre ração e brinquedos. Use **Priorizar** para atender uma saída primeiro. Desative a prioridade para voltar ao rodízio.
5. A partir do quarto pedido, confira as duas linhas do objetivo. Alcance o total do pedido e as quantidades exigidas nos últimos 60 segundos. Se a produção cair, verifique a reserva para a chuva, os estoques e a distribuição de brotos.

| Ação | Comando |
| --- | --- |
| Instalar | Escolha na loja ou use **1** painel, **2** bomba, **3** bateria, **4** estufa, **5** cozinha, **6** oficina. Clique no terreno. |
| Reorganizar | Selecione uma máquina. Use **M** para movê-la com os tubos, **P** para desligá-la ou **U** para melhorá-la. **Delete** devolve o custo e remove os tubos da máquina. |
| Conectar | Use **L** e clique no destino. Repita para abrir um ramal. Use **Desligar** na lista de saídas para retirar um tubo. O botão direito cancela a ferramenta. |
| Tempo | **Espaço** pausa a produção enquanto você constrói. **R** alterna entre 1× e 3×. |
| Observar | **B** alterna entre a grade e o passeio. Use **WASD** para andar, clique para olhar, **1** para a casa, **2** para os Mochis e **3** para a varanda. |
| Salvar | **Esc** abre o menu. Use **Salvar** e depois **Continuar**. A V0.8 grava em `user://partida08.json` e preserva a gravação da V0.7. |

### Testar a demo atual

A meta de 20 a 30 minutos ainda precisa de [teste com jogadores](docs/playtests/fazenda.md). O [guia do pacote](docs/playtests/LEIA-ME-v08.txt) deixa a estratégia em aberto.

Com o SDK .NET no PATH, execute `dotnet run --project testes` para verificar os pedidos e os limites de produção. No Mac, rode os comandos abaixo na raiz. Eles usam gravações temporárias.

```sh
./Jogar.command --script "$PWD/testes/solar.gd" --fixed-fps 10 -- "$PWD/.tools/v011/capturas"
./Jogar.command --headless --script "$PWD/testes/solar.gd" --fixed-fps 10 -- "$PWD/.tools/v011/campanha" campanha
```

O primeiro teste usa os botões da loja, move uma bomba, prioriza um ramal, recarrega a partida e confere a refeição na tigela. O segundo percorre os dez pedidos. As [receitas e os pedidos](game/Lar/Energia.cs), a [interface](game/Lar/DemoSolar.cs) e o [quintal 3D](game/Lar/QuintalSolar.cs) compartilham o estado da fazenda.

## Demo anterior · V0.7

Execute `./Jogar.command --versao V0.7` ou use o [pacote para Windows](https://github.com/theomeme/gearberry/releases/download/demos-windows/Gearberry-V0.7-Windows-x64.zip). A [montagem solar](docs/v0.7-grade.png) tem dois desafios com chuva. Veja o [roteiro original](docs/playtests/primeira-luz.md).

## Passeio livre · Jardim Solar · V0.6

A V0.8 preserva o passeio em **Passear pela casa**. Os nomes em inglês abaixo são os da versão arquivada, disponível com `./Jogar.command --versao V0.6`.

Abra [Jogar.command](Jogar.command) no Mac ou execute `./Jogar.command`. Na primeira execução, o Godot importa a janela redonda, o banco, a bancada da cozinha e os cinco Mochis. Você só precisa do Blender para editar os modelos. A casa e a sala dos pets formam um espaço contínuo. A varanda é o limite do passeio. A instalação de comida e água é fixa e começa a funcionar ao entrar na partida.

![Menu inicial com o Mochi branco no tapete e o preto no nicho](docs/v0.6-inicio.png)

Escolha **New Game** para começar na casa ou **Continue** para retomar a última gravação. Use o mouse ou as setas e **Enter**. Sem uma gravação válida, **Continue** fica desativado.

Pressione **Esc** para abrir o [menu de pausa](docs/v0.4-pausa.png). **Resume** ou **Esc** retoma a partida. **Save** grava em `user://partida.json`. Há uma única gravação manual. Ao salvar pela primeira vez em uma partida nova, confirme se quiser substituir a anterior. **Quit to Menu** volta à tela inicial. **Quit to Desktop** fecha o jogo. Ambas as opções pedem confirmação se houver progresso sem salvar.

Nos dois menus, [Settings](docs/v0.4-ajustes.png) ajusta o volume geral e a sensibilidade do mouse. **Back** ou **Esc** guarda os ajustes em `user://preferencias.cfg`.

Para o devlog, compare a entrada direta da V0.3 com a abertura da V0.4. Na sala dos pets, lance o novelo e pause no meio do salto. Use **Save**, **Quit to Menu** e **Continue** para mostrar a retomada.

![Banco de carvalho sob a janela do pomar](docs/v0.3-banco.png)

Caminhe até o centro do tapete e vire à direita para entrar na sala dos pets. Para acompanhar uma entrega, observe o tubo do lado de fora pela janela redonda e pressione **2** quando a comida passar pela porta. O Mochi branco come e bebe. O amarelo persegue o novelo. O azul observa do banco e o preto acompanha a sala do nicho ao lado do cinza, que dorme.

![Os cinco Mochis vistos da entrada da sala](docs/v0.6-sala.png)

| Controle | Ação nos interiores |
| --- | --- |
| WASD e Shift | Caminhar e correr |
| Clique e mouse, ou setas | Olhar ao redor |
| Esc | Pausar e liberar o cursor ou voltar ao jogo |
| 1 / 2 / 3 | Ir para a casa, a sala dos pets ou a varanda |
| C | Abaixar ou levantar a câmera |
| E | Pausar ou retomar o tubo. Uma refeição já entregue continua disponível |
| F | Lançar o novelo para o Mochi amarelo. Espere o Mochi chegar antes de lançar de novo |
| Tab | Ocultar ou mostrar a interface |

Para o devlog, grave cinco segundos com **1** e **Tab** na [V0.2](docs/v0.2-banco.png) e repita na [V0.3](docs/v0.3-banco.png). Caminhe até o banco, abaixe a câmera com **C** e passe do [bordado](docs/v0.3-bordado.png) para as [franjas](docs/v0.3-manta.png).

### Mochis · V0.6

![Modelos do Godot sob a mesma luz, do branco ao preto](docs/v0.6-mochis.png)

Para o devlog, compare a [V0.5](docs/v0.5-sala.png) com a [V0.6](docs/v0.6-sala.png). Em cada versão, escolha **New Game**, pressione **2** e **Tab** e grave alguns segundos. Lance o novelo com **F**. Aproxime-se das tigelas e use **C** para ver o [Mochi branco de perto](docs/v0.6-jogador.png).

1. Abra [Mochis.blend](modelagem/Mochis.blend). Cada cor tem uma coleção. Para experimentar, altere a cor base do material **Tangerina** nas bochechas e salve.
2. Preserve os nomes, a hierarquia e os pivôs das peças. O [código de animação](game/Lar/Pet.cs) move corpo, broto, orelhas, braços e pés a partir desses pontos.
3. Execute [ExportarMochis.command](modelagem/ExportarMochis.command) para atualizar [Mochis.glb](game/Modelos/Mochis.glb). Abra [Jogar.command](Jogar.command) para ver o resultado. O [gerador](modelagem/mochis.py) serve para recriar a fonte em outro arquivo.

Para conferir a escala e as rotinas, execute `./Jogar.command --script "$PWD/testes/mochis.gd" --fixed-fps 15`. Para comparar as cinco cores sob a mesma luz, use `./Jogar.command --script "$PWD/testes/paleta.gd" --fixed-fps 15`. As capturas ficam em `.tools/mochis/`.

### Bancada da cozinha · V0.5

![Armários pintados e pia de cerâmica à esquerda da janela](docs/v0.5-cozinha.png)

Em **New Game**, caminhe até o tapete e vire à esquerda. Para o devlog, grave a aproximação da pia na [V0.4](docs/v0.4-cozinha.png) e repita na [V0.5](docs/v0.5-cozinha.png). Feche com um detalhe da [torneira e do ralo](docs/v0.5-pia.png).

1. Abra [Cozinha.blend](modelagem/Cozinha.blend). A bancada, os armários, as gavetas, a cuba, a torneira e os acessórios têm coleções próprias. O fogão e a chaleira continuam na cena do Godot.
2. Para testar, selecione uma frente **Gaveta** e mova em **G**, **Y**, **-0.15**, **Enter**. O puxador e a caixa acompanham a frente. Salve com **Cmd + S**.
3. Execute [ExportarCozinha.command](modelagem/ExportarCozinha.command) para atualizar [Cozinha.glb](game/Modelos/Cozinha.glb). Abra [Jogar.command](Jogar.command) para ver a mudança.

Para repetir o teste, execute `./Jogar.command --script "$PWD/testes/cozinha.gd" --fixed-fps 15`. As capturas ficam em `.tools/cozinha/`. Os geradores do banco e da cozinha compartilham [marcenaria.py](modelagem/marcenaria.py).

### Editar o banco no Mac

1. Abra [Banco.blend](modelagem/Banco.blend). As coleções separam a caixa, as duas gavetas, o estofado e a manta. Os mapas de cor e relevo estão no arquivo.
2. Para um teste, selecione o objeto **Almofada bordada** e use **G**, **X** para movê-lo um pouco para a direita. O verso e a costura acompanham a frente. Salve com **Cmd + S**.
3. Execute [ExportarBanco.command](modelagem/ExportarBanco.command) e abra [Jogar.command](Jogar.command). O Godot atualiza [Banco.glb](game/Modelos/Banco.glb) na casa. A V0.3 arquivada preserva a posição original.

O [gerador do banco](modelagem/banco.py) cria uma nova fonte a partir dos acabamentos de Janela.blend. Para experimentar, use o comando de geração da janela abaixo com `modelagem/banco.py` e um nome de saída novo. Para exportar edições manuais, use apenas o atalho do passo 3.

Para testar a escala, o encaixe e os materiais, execute `./Jogar.command --script "$PWD/testes/banco.gd" --fixed-fps 15`. Confira as cinco vistas em `.tools/banco/`.

### Editar a janela no Mac

1. Abra [Janela.blend](modelagem/Janela.blend) no Blender. A coleção Caixilho contém o batente e a vidraça. Cozinha e Varanda separam os dois lados da moldura.
2. Edite uma peça e salve com **Cmd + S**. Para testar, altere a cor do material Esmalte de maçã. Mantenha o centro da janela na origem, em metros.
3. Execute [Exportar.command](modelagem/Exportar.command). O atalho lê a última versão salva e atualiza [Janela.glb](game/Modelos/Janela.glb).
4. Volte a abrir `./Jogar.command` na raiz do projeto. A cópia arquivada conserva o visual original.

O arquivo Blender já contém os mapas de cor e relevo. Para recriar o modelo inicial em outro arquivo, execute `/Applications/Blender.app/Contents/MacOS/Blender --background --factory-startup --python-exit-code 1 --python modelagem/janela.py -- "$PWD/.tools/Estudo.blend"`. O gerador recusa sobrescrever um arquivo existente.

Para conferir a importação, execute `./Jogar.command --script "$PWD/testes/janela.gd" --fixed-fps 15`. O teste verifica as dimensões da moldura, o centro do conjunto e os materiais. Ele salva as três vistas em `.tools/janela/`.

### Comparar as versões

| Ambiente | V0 | V0.1 |
| --- | --- | --- |
| Casa | [Janela e bancada](docs/v0-casa.png) | [Luz sobre as tábuas](docs/v0.1-casa.png) |
| Sala dos pets | [Tigelas na entrada](docs/v0-pets.png) | [Entrega à esquerda do tapete](docs/v0.1-pets.png) |

Use `./Jogar.command --editor` para abrir o Godot. [Jogo.tscn](game/Lar/Jogo.tscn) é a cena inicial e inclui [Casa.tscn](game/Lar/Casa.tscn). O C# cria os ambientes quando o jogo roda. O estudo não lê nem altera as montagens salvas da V8.

## Protótipos anteriores · Casa e pomar · V8

Para construir na grade, execute `./Jogar.command --versao V8` ou rode [Varanda.tscn](game/Varanda.tscn) com **F6** no editor. Os controles a seguir são dos protótipos originais.

Na primeira abertura, as duas linhas já chegam à varanda. Pressione **E** para iniciar, **C** para passear e **V** para ver a entrega pela janela. **R** acelera a simulação. Para entrar na casa a pé, use **WASD** e siga a trilha até a porta. Clique para olhar ao redor e use **Tab** para ocultar a interface.

![Quintal da V8 com as duas linhas ligadas à varanda](docs/casa-grade.png)

| Linha | Percurso | Regra da V8 |
| --- | --- | --- |
| Comida | Árvore → coletor → depósito → processador → tigela | Duas frutas rendem uma porção. Use esteiras ou tubos. |
| Água | Poço → caixa d’água → tigela | A caixa guarda quatro doses. A água circula apenas em tubos com aros azuis. |

O Mochi consome uma porção e uma dose de água por refeição. As tigelas guardam até duas unidades de cada recurso. Para testar a espera, volte à grade com **B**, clique com o botão direito no tubo azul entre a caixa e a varanda e inicie com **E**. Observe a comida acumulada. Use **B**, **Z** e **E** para comparar com a linha completa. Cada edição reinicia a simulação.

![Mochi e as duas tigelas vistos da janela da casa](docs/casa-janela.png)

**X** limpa o quintal e preserva a casa, a tigela da varanda e as árvores nativas. Pode ligar qualquer uma das três ao coletor. Depois da coleta, maçãs, peras e laranjas compartilham o mesmo estoque e a mesma receita. Instale as máquinas do lado de fora, mova com **M** ou arrastando e conecte com **T** para tubos ou **F** para esteiras. **G** recupera o exemplo. **S** salva e **H** percorre as montagens. Iniciar também salva a planta em `user://montagens/V8`. A última planta gravada volta ao abrir o jogo.

## Pomar livre · V7

Use **7** para comparar com a V7 e **8** para voltar à casa. Na primeira abertura da V7, as 104 casas estão livres. A macieira nativa fica à esquerda do terreno. Para ver uma linha completa em ação, use **G** para carregar o exemplo, **E** para iniciar e **C** para passear. Use **B** e **Z** para voltar à montagem anterior. **X** limpa a grade.

![Primeira abertura da V7 com a grade livre e uma macieira na borda](docs/rede-vazia.png)

### Construir do zero

1. Escolha uma peça na barra e clique em casas livres para instalar quantas couberem. Experimente colocar dois coletores perto da árvore. Cada alimentador recebe um pet e precisa de uma casa livre atrás da tigela.
2. Selecione **Tubo** ou **Esteira**, clique na macieira e depois em um coletor. Segure **Shift** ao clicar no destino para criar outro ramal a partir da mesma origem. Você também pode arrastar de uma estação até a outra.
3. Ligue os coletores aos depósitos, os depósitos aos processadores e estes aos alimentadores. Várias origens podem abastecer o mesmo destino. Se quiser um desvio, marque uma casa livre entre os dois cliques.
4. Use **E** para observar a produção contínua. Até uma rede incompleta pode ser testada. Sem saída, o estoque aumenta até as máquinas precisarem esperar.

![Exemplo opcional com uma macieira e duas linhas de produção](docs/rede-exemplo.png)

| Controle | Na grade |
| --- | --- |
| M ou arrastar | Mover uma peça e recalcular as rotas. A macieira nativa é fixa |
| F / T | Selecionar esteira ou tubo. Reconectar o mesmo par troca o transporte |
| Q / R | Trocar a altura do tubo entre 0,95 m, 1,55 m e 2,55 m |
| Remover ou Delete | Clicar na máquina ou na ligação que será retirada |
| Clique direito / Esc | Remover o trajeto apontado ou cancelar a seleção |
| Z / Y | Desfazer e refazer |
| S / H | Salvar mesmo um projeto parcial e percorrer as montagens salvas |
| G / X | Carregar o exemplo ou começar uma fazenda vazia. Z recupera o projeto anterior |
| 1 a 8 | Comparar os protótipos |

### Observar e expandir

**E** ou **Espaço** pausa e retoma. **R** alterna entre 1×, 2× e 4×. **C** alterna entre a vista de cima e [o passeio em primeira pessoa](docs/rede-passeio.png). Use **V** no passeio para visitar os alimentadores e a vista panorâmica. Ande com **WASD** e segure **Shift** para correr. Clique para olhar com o mouse ou use as setas. **Esc** libera o mouse e **Tab** oculta a interface.

**B** volta à grade. A simulação fica pausada e pode ser retomada se a montagem permanecer igual. Alterar a fábrica inicia uma nova medição com estoques vazios. Ao iniciar a produção, a V7 salva a montagem se houver peças instaladas. Ela reabre o último projeto gravado em `user://montagens/V7`. O histórico guarda os projetos, sem o estoque nem os contadores de produção.

### Ler o potencial da rede

O painel calcula o limite teórico pelas conexões e capacidades. Compare esse valor com o total de porções servidas nos últimos 60 segundos simulados. Dê tempo para as cargas chegarem aos alimentadores antes de comparar duas fábricas.

| Estação | Capacidade por unidade | Exemplo por macieira |
| --- | --- | --- |
| Macieira | 60 maçãs/min | 1 |
| Coletor | 30 maçãs/min | 2 |
| Depósito | 15 maçãs/min, 4 lugares | 4 |
| Processador | 15 porções/min, 2 maçãs por porção | 2 |
| Alimentador | 15 porções/min | 2 |

A proporção é opcional. Cada conexão admite um desvio e uma altura. As rotas contornam os trajetos existentes, sem cruzamentos. As mudas adicionais são gratuitas neste experimento.

## Pomar do Mochi · V6

Pressione **6** para abrir a versão anterior.

![Grade com a última ligação por fazer](docs/pomar-grade.png)

**Primeira partida.** Três das quatro conexões já estão prontas. Clique no **Processador (4)**, depois no **Alimentador (5)** e pressione **E**. A câmera continua de cima durante a produção. Use **C** para passear em primeira pessoa e **B** para voltar à edição na grade.

**Macieira → Coletor automático → Depósito → Processador → Alimentador → Mochi**

A macieira fornece seis maçãs. O coletor envia uma de cada vez ao depósito, que guarda até três. O processador consome duas maçãs para produzir uma porção. Cada ligação carrega um item e espera quando o destino está cheio. O Mochi come uma porção de cada vez até completar três. Acompanhe os contadores de [uma rodada em andamento](docs/pomar-producao.png).

### Construir na grade

| Controle | Ação |
| --- | --- |
| Arrastar até uma casa livre | Mover a máquina e recalcular as conexões. A tigela precisa de uma casa livre atrás dela para o Mochi |
| M | Mover com dois cliques, primeiro na máquina e depois na casa de destino |
| F / T | Escolher esteira ou tubo. Clique nas duas máquinas consecutivas ou arraste de uma até a outra |
| Clique numa casa livre entre os dois cliques | Marcar um desvio opcional. Clique de novo na mesma casa para desmarcar |
| Q / R | Escolher uma das três alturas do tubo. Para mudar uma ligação existente, ligue o mesmo par de novo |
| Clique direito / Esc | Remover uma ligação pelo traçado ou cancelar a seleção |
| Z / Y | Desfazer ou refazer |
| X / A | Limpar as conexões ou completar as que faltam com o transporte escolhido |
| E / H | Salvar e iniciar a linha completa ou percorrer as montagens salvas da V6 |

A grade tem 11 × 6 casas. A ordem das cinco estações é fixa. Cada ligação aceita um desvio e uma altura de tubo (0,95 m, 1,55 m ou 2,55 m). A rota contorna máquinas, o lugar do Mochi e outros trajetos. Nesta versão, duas linhas não podem ocupar a mesma casa, mesmo em alturas diferentes.

### Durante a produção

**E** ou **Espaço** pausa e retoma. **F** chama o Mochi, **Tab** oculta o painel e **R** recomeça. Em primeira pessoa, use **WASD**, clique para olhar e aperte **Esc** para soltar o mouse. **C** volta à vista de cima. **B** encerra a rodada para editar, mantendo a montagem. A próxima produção começa do zero.

A V6 reabre a última montagem iniciada. O histórico em `user://montagens/V6` guarda posições, transportes, alturas e desvios. Rascunhos e o progresso da rodada ficam fora do histórico.

## Versões anteriores · Lanche do Mochi

Use as teclas **1 a 8** para comparar os modos. Para executar o código arquivado de cada marco, consulte [Versões para comparação](versoes/README.md).

![Na V5, o depósito já foi girado e o jogador escolhe onde pôr o alimentador](docs/varanda-maquinas.png)

A **V5** abre em primeira pessoa. Na primeira partida, você escolhe onde instalar um depósito de maçãs e um alimentador na grade de 8 × 7 casas da varanda e do gramado.

1. **Depósito.** Aponte para o chão ou use as setas. **R** gira a saída amarela em 90°. Clique no ponto desejado ou pressione **E** para confirmar.
2. **Alimentador.** Escolha o lugar da tigela. O espaço amarelo atrás dela fica para o Mochi. Vermelho indica que falta espaço. **Z** volta ao depósito.
3. **[Tubos](docs/varanda-conexoes.png).** Clique nos sinais **+** verdes a partir da saída. Use **Q** e **R** para escolher a altura de cada trecho. A descida até a tigela é automática. Quando conectar, pressione **E** para salvar e alimentar o Mochi com três maçãs.

**Primeiro teste pelo teclado.** Na primeira abertura, sem mover o mouse, pressione **E E** para aceitar as duas posições sugeridas. Depois use **→ R → R → Q Q → E**. O tubo passa por 1,40 m, 2,40 m e 3,40 m antes de voltar a 1,40 m.

**Para mudar a fazenda**, pressione **M** ao montar tubos ou durante a rodada. Confirmar uma mudança de posição ou direção inicia um traçado vazio. **Esc** cancela o reposicionamento. As montagens já testadas ficam disponíveis em **H**.

### Na montagem dos tubos das versões 3 a 5

| Controle | Ação |
|---|---|
| Clique nos pontos verdes ou setas | Encaixar o próximo trecho. As setas seguem a orientação da planta |
| Q / R, roda do mouse ou botões de altura | Baixar ou subir o próximo trecho na V4 e na V5 |
| W A S D e arrastar com o botão direito | Andar e olhar ao redor enquanto monta na V4 e na V5 |
| Z ou Backspace / Y | Desfazer / refazer. Na V3, o botão direito também desfaz |
| X | Limpar o traçado atual |
| E, Enter ou Testar tubo | Aplicar o percurso conectado, salvar e iniciar outra rodada |
| H | Alternar entre as montagens testadas da versão atual e o rascunho |
| Esc | Descartar a edição e voltar à rodada anterior. Na abertura, voltar à V2 |

Na V3 e na V4, a saída do depósito e a tigela são fixas. Na V5, o depósito ocupa uma casa e a saída ocupa uma casa vizinha. A mesma coluna não pode ser ocupada duas vezes, mesmo em níveis diferentes. A coluna do Mochi fica reservada.

### Comparar versões

Use **1** para a [esteira](docs/varanda-jogavel.png), **2** para o [tubo fixo](docs/varanda-tubo.png), **3** para [montar de cima](docs/varanda-montagem.png), **4** para [montar tubos em primeira pessoa](docs/varanda-altura.png) e **5** para posicionar as máquinas e montar os tubos. Trocar de versão durante a edição descarta o rascunho. Para preservá-lo, complete o trajeto e pressione **E** antes de trocar.

Na V3, a rota tem altura fixa de 1,40 m. Para testar um desvio, pressione **→ ↓ → → ↑ →** e depois **E**. Use **B** para editar e **X** para limpar.

Cada versão guarda seu histórico em uma pasta própria dentro de `user://montagens/` nos dados do Godot. A V5 grava as duas posições e a direção da saída junto com o trajeto. Ao voltar à montagem, a última rota testada aparece pronta para editar. Repetir a mesma rota consecutivamente não cria outra cópia. O histórico guarda o traçado, sem a posição do jogador ou a contagem de maçãs.

Para executar o código arquivado de outro marco, consulte [Versões para comparação](versoes/README.md).

### Durante a rodada nas versões 1 a 5

| Tecla | Ação |
| --- | --- |
| W A S D | Andar pela varanda e pelo entorno imediato |
| Clique esquerdo e movimento do mouse ou setas | Olhar ao redor |
| Esc | Liberar o mouse |
| E | Ligar ou desligar o transporte |
| B | Editar a montagem da versão atual. Nas versões fixas, abrir a V5 |
| M | Reposicionar as máquinas da V5 |
| V | Percorrer as versões. Se faltar um trajeto, abrir a montagem |
| F | Chamar o Mochi para a tigela |
| G | Na V1, alternar entre vidro, madeira e vão aberto |
| Tab | Ocultar ou mostrar o painel |
| R | Reiniciar a rodada e a câmera, mantendo a versão e o piso escolhidos |

A tigela aceita uma maçã por vez. Na V2 e na V3, contorne os tubos para caminhar até o outro lado. Na V1, a cobertura é apenas visual e o jogador pode andar sobre o vão. O nome Mochi e a meta de três maçãs são provisórios.

## Onde paramos

**Estado atual.** A V0.29 refez o fundo, reuniu toda a construção em uma vista aérea, abriu a varanda para o quintal e levou a água do poço aos Mochis. Os testes automatizados cobrem regras, percursos e gravações antigas. Falta observar jogadores. O [roadmap](docs/roadmap.md) traz as perguntas da próxima etapa.

**Fazenda contínua.** A V0.8 substitui a montagem solar por pedidos que exigem controlar a produção e expandir a rede. O teste automatizado no Godot concluiu os dez pedidos. A duração com jogadores e a execução no Windows continuam pendentes.

**Teste de jogabilidade anterior.** A V0.7 usa máquinas low poly para testar a montagem e o [efeito da luz sobre o Mochi](docs/v0.7-luz.png). A exportação para Windows x64 foi gerada no Mac. A execução em Windows e o teste com amigos continuam pendentes.

**Pré-produção anterior.** A V0.6 traz os [cinco Mochis](docs/v0.6-mochis.png) para a sala dos pets. A V0.5 integra a [bancada da cozinha](docs/v0.5-conjunto.png) à casa. A V0.4 acrescenta os menus, as preferências e a gravação manual do passeio. A V0.3 acrescenta o banco à [janela da V0.2](docs/v0.2-janela.png). O [conjunto na casa](docs/v0.3-conjunto.png) permite avaliar a leitura dos tecidos e da madeira em primeira pessoa. Falta avaliar a escala da casa e a leitura do tubo com quem joga. O [Jardim Solar em primeira pessoa](docs/arte-conceitual/04-jardim-solar-primeira-pessoa.png) é a referência visual preferida até aqui. Os estudos da fazenda expandida exploram o [passeio em primeira pessoa](docs/arte-conceitual/05-jardim-solar-fazenda-expandida.png) e a [construção em terceira pessoa](docs/arte-conceitual/06-jardim-solar-modo-construcao.png). A [galeria](docs/arte-conceitual/README.md) registra a evolução do estudo. O [comparador local](docs/arte-conceitual/comparar.html) preserva as três propostas iniciais nas teclas **1**, **2** e **3**.

Entre os interiores, o [espaço dos pets](docs/arte-conceitual/09-jardim-solar-espaco-dos-pets.png) é a referência preferida. Da [sala de controle](docs/arte-conceitual/08-jardim-solar-sala-de-controle.png), manter a janela panorâmica e repensar as telas e o monitoramento. A [cozinha com oficina](docs/arte-conceitual/07-jardim-solar-interior.png) segue em estudo.

O estudo de [máquinas](docs/referencias/README.md#máquinas) inclui um [visor de produção e eficiência](docs/visao-do-jogo.md#visor-das-máquinas) e a possibilidade de usar [carcaças translúcidas](docs/visao-do-jogo.md#carcaças-translúcidas) para observar os mecanismos internos.

**Prototipagem concluída na V8.** A automação é a mecânica principal. O jogador monta as linhas na grade e passeia em primeira pessoa para acompanhar as entregas aos pets. As [oito versões](versoes/README.md) ficam disponíveis para comparação. A [visão do jogo](docs/visao-do-jogo.md#encerramento-da-prototipagem) registra as decisões e as questões em aberto.

**Devlog 00 · Preparar o ambiente.** As oito versões do protótipo já rodam no Mac. O roteiro de aprendizado continua disponível para refazer o experimento em etapas.

- [x] Escolher Godot 4 com C# e organizar o planejamento.
- [x] Instalar o GNU Emacs 31.1 no Mac, abrir a janela gráfica e testar a leitura deste arquivo no terminal com `emacs -nw`.
- [x] Executar o Godot 4.8 .NET com o SDK .NET 10.0.405 para Apple Silicon na pasta local `.tools/`, ignorada pelo Git.
- [x] Criar o projeto em `game/`, compilar e executar a cena da varanda com C#.
- [x] Testar a alimentação automática, a espera pela tigela, a retomada, o chamado e o reinício.
- [x] Testar a troca entre tubo e esteira durante a rodada e as três entregas na V2.
- [x] Montar e testar uma rota direta e outra com desvio na V3. Testar a edição, o cancelamento e a entrega de três maçãs.
- [x] Testar a V4 com três alturas, uma entrega de três maçãs, a passagem sob os tubos altos e a reabertura do histórico.
- [x] Testar na V5 o giro do depósito, o posicionamento da tigela, o cancelamento, a entrega de três maçãs e a reabertura da montagem.
- [x] Testar a V6 com arraste, conexão por dois cliques, desvio, remoção de tubo alto, troca de câmera, histórico e produção de três porções a partir de seis maçãs.
- [x] Testar a grade vazia da V7, ramais, entradas compartilhadas, edição, histórico e passeio. Verificar 30 porções/min no exemplo após a estabilização.
- [x] Testar a V8 com as duas linhas, falta de cada recurso, entrada da casa, vista pela janela e histórico separado.
- [ ] Experimentar a edição de um script no Emacs e gravar a mudança no jogo.

**Comparação para o Devlog 01.** Na V2, use **Tab** para tirar o painel e **R** para voltar à câmera inicial. Grave uma entrega com **E**. Troque de versão com **V**, reinicie e grave a mesma entrega. Em qual delas dá para acompanhar a fruta e ver o Mochi sem mover a câmera? Na V1, use **G** para comparar as três coberturas do roteiro original.

## Código e testes

Na V0.4, [Menu.cs](game/Lar/Menu.cs) pausa a árvore de cenas e continua recebendo comandos. [Partida.cs](game/Lar/Partida.cs) guarda a câmera, o painel, o ciclo de alimentação e as animações dos pets. Para testar os menus com uma gravação temporária e gerar capturas, execute na raiz.

```sh
./Jogar.command --script "$PWD/testes/menus.gd" --fixed-fps 15 -- "$PWD/.tools/menus"
```

Para incluir uma refeição completa no teste, execute `./Jogar.command --headless --script "$PWD/testes/menus.gd" --fixed-fps 15`.

[Mobiliario.cs](game/Lar/Mobiliario.cs) posiciona o banco sob a janela que [Ambientes.cs](game/Lar/Ambientes.cs) instala na parede. O [exportador](modelagem/exportar.py) lê a última versão salva do modelo escolhido no Blender e gera o GLB para o Godot .NET local.

Na V0.1, [Oficina.cs](game/Lar/Oficina.cs) compartilha materiais por identificador. O [shader de acabamento](game/Lar/Acabamento.gdshader) calcula a textura e o relevo em cada superfície. Os shaders de [vidro](game/Lar/Vidro.gdshader) e [folhagem](game/Lar/Folhas.gdshader) tratam a transparência e as sombras. A iluminação indireta usa o que a câmera vê na tela.

Para repetir o passeio de teste no Mac, execute na raiz do projeto.

```sh
./Jogar.command --script "$PWD/testes/interiores.gd" --fixed-fps 15 -- "$PWD/.tools/interiores"
```

O roteiro abre as duas salas, atravessa a varanda e verifica a passagem, a parede e a altura da câmera. Veja as capturas em `.tools/interiores/`. A taxa fixa controla o tempo da simulação durante o teste.

Na V0, [Casa.cs](game/Lar/Casa.cs) recebe os comandos e controla a câmera. [Ambientes.cs](game/Lar/Ambientes.cs) e [Mobiliario.cs](game/Lar/Mobiliario.cs) constroem o espaço. [Rotina.cs](game/Lar/Rotina.cs) controla o tempo da entrega e o consumo. [SalaDosPets.cs](game/Lar/SalaDosPets.cs) posiciona a comida no tubo e coordena as animações. A pausa e a retomada foram testadas a 30, 60 e 120 FPS simulados. Em cada taxa, o ciclo contínuo completou dez refeições em 160 segundos.

Na V8, [CasaRural.cs](game/CasaRural.cs) constrói a casa e limita a caminhada junto às paredes. A área reservada na grade fica em `Rede.AreaCasa`. [Fluxo.cs](game/Fluxo.cs) separa as reservas de comida e água na tigela. No exemplo, os testes registraram 13 refeições em 120 segundos simulados a 15, 60 e 144 FPS, sem perda ou duplicação de água.

Na V7, [Rede.cs](game/Rede.cs) representa cada máquina como um vértice e cada conexão como uma aresta direcionada. A busca em largura traça os caminhos pela grade. O fluxo máximo calcula o potencial da montagem. [Fluxo.cs](game/Fluxo.cs) simula os estoques, as reservas e o rodízio entre destinos em passos de 1/30 s. [PainelRede.cs](game/PainelRede.cs) trata os comandos e [CenarioRede.cs](game/CenarioRede.cs) apresenta o resultado em 3D.

Na V6, [Linha.cs](game/Linha.cs) separa a planta da simulação. A busca em largura percorre casas vizinhas para encontrar uma rota. [PainelLinha.cs](game/PainelLinha.cs) converte o clique na tela em uma casa, valida a operação e mantém o histórico de edição. [Fazenda.cs](game/Fazenda.cs) posiciona os modelos. [Transporte.cs](game/Transporte.cs) usa uma curva do Godot para guiar cada carga.

Os testes da V6 contam maçãs em trânsito, em estoque, em preparo e já transformadas, quadro a quadro a 15, 60 e 144 FPS. Também verificam ocupação da grade, desvios e gravação da planta.

Na V5, [PainelMaquinas.cs](game/PainelMaquinas.cs) projeta o cursor no chão e escolhe a casa mais próxima. O tipo `Instalacao` define a saída, o destino e o espaço do Mochi.

Para entender a montagem, comece por [Montagem.cs](game/Montagem.cs). A regra de encaixe depende somente dos pontos da grade. [CaminhoTubo.cs](game/CaminhoTubo.cs) converte esses pontos em retas e curvas de 90 graus no mundo 3D. A distância de cada trecho determina quanto tempo a fruta leva para percorrê-lo.

Para entender a alimentação, comece por [Lanche.cs](game/Lanche.cs). A cada quadro, [Varanda.cs](game/Varanda.cs) passa o tempo decorrido a `Avancar`. [Alimentador.cs](game/Alimentador.cs) aplica o resultado ao percurso escolhido. [Tubo.cs](game/Tubo.cs) usa a mesma curva para construir o vidro e guiar as maçãs. [Esteira.cs](game/Esteira.cs) mantém o caminho sob o piso. [O script de animação](game/Pingo.cs) anima o pet em todas as versões.

Na raiz do projeto, rode `.tools/dotnet/dotnet run --project testes` para testar as regras sem abrir o Godot. O teste cobre também as posições das máquinas, a rotação da saída, as alturas e a recuperação das montagens. Ele simula passos de tempo de 15, 30, 60, 120 e 144 FPS e verifica se três maçãs chegam e são consumidas sem perdas ou duplicação. Também verifica os encaixes inválidos, desfazer e refazer, a velocidade em percursos mais longos e a pausa do motor durante o transporte e a entrega.

Em outra máquina, instale Godot 4.8 .NET e SDK .NET 10 seguindo o [roteiro de ambiente](docs/devlogs/devlog-01.md). Importe [game/project.godot](game/project.godot) no editor, compile e execute com F5. A pasta de ferramentas local não acompanha o repositório.

## Guia de leitura

- [Visão do jogo](docs/visao-do-jogo.md) — decisões, referências, prioridades e perguntas abertas.
- [Ambiente e roteiro do Devlog 01](docs/devlogs/devlog-01.md) — preparação, exercício e tomadas.
- [Orientações de mentoria](AGENTS.md) — o desenvolvedor programa e o Codex ajuda com arquitetura, aprendizado e revisão.

## Referências visuais

Cole os links no [caderno de referências](docs/referencias/README.md). As capturas de estudo em PNG ficam em `docs/referencias/` apenas na máquina de desenvolvimento.

| Imagem | O que observar |
| --- | --- |
| Pets em um espaço compartilhado | Como cor e comportamento diferenciam criaturas de uma mesma espécie. |
| Estrutura de vidro | Como seguir o caminho de um recurso enquanto o mecanismo está fechado. |
| Oficina integrada à construção | Como combinar produção, paisagismo e arquitetura rural. |
