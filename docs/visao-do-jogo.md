# Gearberry · Fazenda, automação e pets

*Visão de jogo · 0.5 · Documento de trabalho*

Você automatiza uma fazenda para cuidar dos seus pets. Conecta máquinas, observa o fluxo de recursos e ajusta o sistema quando algo para de funcionar. Parte do prazer é poder largar as ferramentas, encostar na varanda e acompanhar o caminho de um fruto do pomar até o bichinho que veio buscá-lo.

## Decisões de design

| Tema | Direção escolhida |
| --- | --- |
| Mecânica principal | Automatizar a produção e a distribuição de recursos. As necessidades dos pets dão ao jogador motivos para construir e melhorar os sistemas da fazenda. |
| Organização da fazenda | Dar liberdade para montar uma fazenda bonita de observar. Vale escolher uma rota mais longa se ela deixar a fruta e o pet à vista da varanda. |
| Mundo | Uma fazenda central conecta diferentes regiões exploráveis. O pátio da feira, na V0.32, é a primeira área de passeio fora da cerca. |
| Jogador | Experiência individual. A construção usa uma câmera vista de cima desde a V6. Na V0.29, essa câmera passou a atender a grade, as obras e as redes. O desenvolvedor aprovou essa vista, e construções novas entram nela, sem outra câmera nem mapa plano. Durante a produção, o jogador pode caminhar em primeira pessoa. |
| Recursos | Cultivar, cortar madeira, minerar, processar materiais e automatizar a extração ao longo do jogo. |
| Máquinas | Instalar unidades prontas e conectar suas entradas e saídas. A complexidade vem de combinar máquinas, organizar o fluxo e programar regras. |
| Controle | Evoluir até sensores, prioridades, condições e lógica programável. |
| Pets | Os Mochis são uma espécie original, com variações de cor e personalidade. Há três formas de conhecer novos Mochis — adoção, exploração e criação de ambientes que os atraiam. |
| Ambiente | Fazenda rural com tecnologia. A influência steampunk continua em avaliação. |
| Construção | O jogador pode instalar vidro para acompanhar a produção de fora. Na V0.30, essa ideia virou um prédio inteiro, em que se entra a pé. Movimento e som ajudam a entender o que acontece. Desde a V0.31, cada máquina, comando e ambiente tem o próprio som. |

**Identificação dos Mochis.** Os Mochis não têm nomes individuais. Use “Mochi” no singular e “Mochis” no plural. Quando for preciso distingui-los, use apenas a cor, como em “Mochi azul” ou “Mochi preto”.

**Paleta dos Mochis.** A linha A da [prancha 16](arte-conceitual/16-mochis-paletas.png) foi aprovada para branco, amarelo, cinza e azul. Para o Mochi preto, a opção preferida é a **G** da [prancha 18](arte-conceitual/18-mochi-preto.png), com barriga, pés e pontas das orelhas em creme. A forma dos Mochis continua em estudo.

## V0.8 · A fazenda dos Mochis

**Decisão de design.** O jogador descreveu o desafio da V0.7 como um quebra-cabeça de ligar pontos. Na V0.8 ele mantém uma fazenda entre pedidos. A energia é compartilhada. Os tubos ligam máquinas diretamente, podem se cruzar e acompanham a máquina quando ela muda de lugar. Cada entrega tem um destino e um único ramal recebe a unidade. O jogador escolhe entre rodízio e prioridade.

**Experimento.** A água pode ir ao abrigo ou à estufa. A cozinha e a oficina disputam os brotos para produzir ração e brinquedos. A bateria armazena o excedente solar. As entregas acionam a água na tigela, o lanche do Mochi branco e a brincadeira do amarelo. Quando chegam várias unidades durante uma animação, o contador registra todas e a sala agrupa as entregas. O passeio livre continua com sua rotina independente.

**Progressão.** Dez pedidos dão créditos. Os três primeiros liberam máquinas e melhorias. Os seguintes exigem uma quantidade por pedido e um mínimo de entregas nos últimos 60 segundos desse pedido. Os custos, a chuva e as metas são parâmetros de teste. A fazenda permanece disponível depois do último pedido.

**Hipótese.** O jogador vai querer gastar de 20 a 30 minutos ampliando a produção. O [roteiro de playtest](playtests/fazenda.md) separa decisões sobre a rede, observação e espera. O tempo simulado dos testes automatizados não mede diversão nem duração real de uma partida.

**Verificado no Mac.** O percurso de [teste da simulação](../testes/Program.cs) terminou em 1.234,25 segundos simulados. Em cópias dessa rede, esperar oito minutos sem a expansão prevista não bastou para passar em nenhum dos sete últimos pedidos. O [roteiro de interface](../testes/solar.gd) concluiu os dez pedidos no Godot em outra disposição com 13 máquinas, incluindo o abrigo. O teste também conferiu a pausa com velocidade de 3×, a retomada e a entrega de ração na sala.

## V0.7 · A primeira luz

**Prioridade.** Testar se montar, observar e melhorar a automação dá vontade de continuar. Manter a casa e os cinco Mochis. Usar formas low poly para as máquinas novas, com cores e materiais do Jardim Solar. Retomar o refinamento visual depois de observar jogadores.

**Escolhas da demo.** A [rede elétrica](v0.7-rede.png) ocupa uma grade de 5 × 4 no quintal. Peças vizinhas se conectam pelos lados. Os cabos estendem o alcance da bateria. A tarde de carga dura cinco segundos. O primeiro desafio permite um coletor e o segundo exige duas áreas ensolaradas. Os valores de luz, a duração e o número de peças são experimentais.

**Cuidados.** A carga da luminária é independente da energia do processador. Depois de três segundos de luz na chuva, o [amarelo brincando](v0.7-luz.png) envia um pulso que reduz o consumo da primeira porção de 10 para 9. A segunda consome 10. A fábrica prepara as mesmas duas porções aos 25 e 30 segundos da manhã mesmo quando o abrigo está desligado. As porções seguem pelo tubo uma de cada vez. A chuva e o comportamento do amarelo são programados para este ensaio.

**Verificado no Godot no Mac.** O teste cobriu uma conexão interrompida, uma reserva parcial, ajustes na grade, pausa, gravação, retomada e a conclusão dos dois desafios. O teste da simulação também cobre uma manhã sem o amarelo. Ainda falta observar se as pessoas querem tentar outra disposição depois de atingir o objetivo. Consulte o [roteiro de teste](playtests/primeira-luz.md).

## Direção artística em estudo

A pré-produção começa com uma pergunta. Como fazer uma máquina pertencer à fazenda e ainda mostrar, de longe, o que ela faz?

**Direção escolhida para explorar.** Combinar a fazenda steampunk (B) com a tecnologia estilizada (C). A proporção entre as duas influências está em aberto. As imagens e observações estão reunidas no [caderno de referências](referencias/README.md).

**Primeiro estudo visual.** A [galeria do pomar](arte-conceitual/README.md) reúne três ilustrações em enquadramentos semelhantes. Oficina de Cobre destaca as engrenagens, Pomar de Âmbar combina o metal pintado com o cobre e Jardim Solar explora carcaças curvas e vegetação no telhado. O estilo final continua em aberto.

**Segunda rodada.** O [Jardim Solar em primeira pessoa](arte-conceitual/04-jardim-solar-primeira-pessoa.png), com cores menos saturadas e máquinas mais complexas, agradou mais que a versão original. O estudo 04 passa a ser a referência para as próximas comparações. O grau de realismo e a aparência do Mochi continuam em avaliação.

**Estudo de escala.** A [fazenda expandida](arte-conceitual/05-jardim-solar-fazenda-expandida.png) explora o uso de patamares para separar fileiras de máquinas e de tubos elevados para liberar a passagem. O estudo 04 continua sendo a referência de materiais e proporções.

**Interface em estudo.** O [modo de construção em terceira pessoa](arte-conceitual/06-jardim-solar-modo-construcao.png) limita a grade à área em edição. A prévia destaca o tubo elevado e sua projeção no chão. O seletor de altura fica junto à barra de ferramentas. A legibilidade desses elementos sobre o gramado ainda precisa ser testada no jogo.

**A testar no jogo.** Na grade, tentar identificar o coletor e a direção da saída. Pela janela, verificar se dá para seguir a maçã até o Mochi. Em uma fazenda maior, tentar identificar uma máquina parada na segunda fileira a partir do caminho. As ilustrações simplificam as conexões da V8.

**Interior em estudo.** Na [casa do Jardim Solar](arte-conceitual/07-jardim-solar-interior.png), uma bancada de oficina divide espaço com a cozinha. A janela dá vista para o processador e a porta abre para a varanda do Mochi. O monitor na bancada é uma proposta visual para consultar a rede. Sua função ainda está em aberto.

**Espaço dos pets.** O [estudo 09](arte-conceitual/09-jardim-solar-espaco-dos-pets.png) é a referência visual preferida para esse ambiente. A cena reúne alimentação, descanso e brincadeira. A V0 leva essa divisão de atividades para o jogo.

**Sala de controle.** Do [estudo 08](arte-conceitual/08-jardim-solar-sala-de-controle.png), preservar apenas a janela panorâmica como referência visual. Repensar os displays e as informações que o jogador consegue acompanhar.

**Hipótese para o próximo estudo.** Usar a janela para localizar máquinas e as telas para mostrar o que é difícil perceber de longe. Testar se o jogador consegue distinguir uma linha parada por falta de fruta de outra que aguarda espaço na tigela.

### V0 · Interior jogável

**Escopo do estudo.** A cozinha e a oficina compartilham o salão da casa. Um arco dá acesso à sala dos pets. O [processador visto pela janela](v0-casa.png) envia porções por um tubo fixo. Na [sala dos pets](v0-pets.png), o Mochi laranja come e bebe, o Mochi amarelo persegue um novelo e o Mochi cinza dorme. As animações seguem uma sequência programada. A rede editável continua na V8.

**Verificado.** O percurso a pé liga os cômodos e a varanda. A entrega leva oito segundos e o ciclo inteiro, dezesseis. Desligar o tubo interrompe a porção em trânsito. Quando a porção já chegou, Mochi termina a refeição antes de esperar a próxima.

**Hipótese a avaliar.** Uma pessoa que entra pela primeira vez consegue encontrar a sala e associar o processador à tigela sem usar o atalho ou ler o painel? Observar onde ela perde a porção de vista. As proporções, os materiais e os tempos da V0 são provisórios.

### V0.1 · Luz e materiais no Godot

**Escopo.** O estudo mantém a planta, os modelos e a rotina dos pets. A [vista da casa](v0.1-casa.png) inclui a mesa em primeiro plano. A [vista da sala](v0.1-pets.png) mostra o tubo, o tapete e o nicho. A câmera baixa aos poucos quando o jogador se aproxima da passagem.

**Técnica.** O sol projeta uma máscara de folhas sobre os cômodos. Essa máscara só afeta as sombras. A iluminação indireta e a refração do vidro usam a imagem da câmera. Ao virar o rosto, uma superfície fora do quadro deixa de contribuir para esses efeitos. Os veios, o reboco, a trama e o metal usam texturas procedurais.

**Verificado.** No Godot, o passeio chega da varanda à casa e atravessa o arco da sala. As capturas mostram Mochi junto das duas tigelas em momentos distintos. O contorno dos pets e a forma dos móveis continuam os da V0.

**Em avaliação.** Ao entrar sem o painel, dá para seguir a porção até a tigela? Compare as duas versões com a tecla **2**. Observe o brilho do vidro ao abaixar a câmera com **C**.

### V0.2 · Janela do pomar

**Decisão para este estudo.** A primeira peça externa é uma janela fixa. O [aro de carvalho](v0.2-janela.png) acompanha o vão circular de 2,60 m da parede. A vidraça deixa o tubo à vista. Os filetes de latão e o [emblema de fruta e folhas](v0.2-detalhe.png) aparecem também [na varanda](v0.2-varanda.png).

**Fluxo.** O Blender guarda a fonte editável e as texturas. O GLB exportado fica em `game/Modelos/`. A origem do modelo coincide com o centro do vão. O Godot monta a peça em escala unitária. A parede e o banco continuam no jogo.

**Verificado.** A importação manteve a escala, a orientação, os mapas de cor e de relevo da madeira e a transparência. O primeiro teste revelou reboco no topo da abertura. O ajuste na altura da fachada liberou o arco nas vistas da cozinha e da varanda.

**A avaliar com o jogador.** A moldura inteira continua legível da entrada? O reflexo no vidro permite acompanhar uma entrega?

### V0.3 · Banco da janela

**Decisão para este estudo.** O [banco](v0.3-banco.png) repete o carvalho e o latão da janela. Duas gavetas com puxadores em concha ocupam a base. O ramo bordado na almofada clara retoma o motivo do pomar. À direita, a manta de lã cai ao lado do puxador. O centro do assento fica livre. As gavetas ficam fechadas e as dobras são fixas.

**Verificado.** O Godot importou os mapas de cor e relevo da madeira e dos quatro tecidos. Nas vistas frontal e oblíqua, os dois puxadores ficam visíveis e as franjas ficam acima do piso. As passagens da varanda e da sala dos pets continuam livres.

**A avaliar com o jogador.** Da entrada, o olhar segue até a fruta no tubo? Com a câmera baixa, dá para distinguir o [linho da almofada](v0.3-bordado.png) da [lã da manta](v0.3-manta.png)?

### V0.4 · Menus e retomada

**Decisão para este estudo.** A [tela inicial](v0.4-inicio.png) mostra o Mochi junto das tigelas. O passeio começa com **New Game** ou **Continue**. A [pausa](v0.4-pausa.png) congela a cena inteira e libera o cursor. A tecla **E** continua controlando só o tubo.

**Gravação manual.** Uma partida nova preserva a gravação anterior até o jogador confirmar a substituição. Volume e sensibilidade do mouse ficam em um arquivo separado, comum às partidas.

**Verificado.** Durante a pausa, a câmera e o novelo ficaram parados mesmo com a tela de ajustes aberta. Depois de reabrir a cena, **Continue** recuperou a câmera baixa na sala dos pets, o tubo desligado e a contagem de refeições. Uma gravação corrompida deixou **Continue** indisponível.

**Ideia para o menu inicial.** Quando a automação estiver mais desenvolvida, testar capturas das linhas de produção como fundos adicionais à cena do Mochi. Escolher enquadramentos em que dê para seguir a fruta pelas máquinas até a tigela, com os botões à vista.

### V0.5 · Bancada da cozinha

**Direção do estudo.** Seguir a [arte 07](arte-conceitual/07-jardim-solar-interior.png) na bancada à esquerda da janela. O [conjunto](v0.5-conjunto.png) combina carvalho, pintura verde-sálvia e puxadores de latão. A [cuba de cerâmica](v0.5-pia.png) tem a frente exposta. A torneira de cobre tem dois registros. O estudo é visual, com portas e gavetas fechadas e sem fluxo de água.

**Verificado.** A bancada deixa espaço para [chegar à pia](v0.5-jogador.png). No primeiro enquadramento, a curva da bica se confundia com a madeira da janela. Deslocamos o misturador para a esquerda e conferimos a cena de perto e durante a aproximação.

**Em avaliação.** A cor dos armários e o brilho das ferragens combinam com o banco sem desviar a atenção da fruta no tubo?

### V0.6 · Cinco Mochis na sala

**Estudo de forma.** Os [cinco modelos no Godot](v0.6-mochis.png) usam a paleta das pranchas 16 e 18. Compartilham o corpo arredondado, as orelhas longas com pontas afiladas, o broto de duas folhas e as marcas nas bochechas. A respiração e os saltos movimentam as orelhas e o broto.

**Verificado.** Na [entrada da sala](v0.6-sala.png), o branco espera de frente para o jogador e se vira para comer e beber. O amarelo segue o novelo. O azul fica no banco. Nos [nichos](v0.6-nichos.png), o preto observa e o cinza descansa.

**Em avaliação.** A luz quente clareia o cinza no nicho. É fácil distingui-lo do branco à distância? As orelhas e a expressão funcionam [na altura dos Mochis](v0.6-jogador.png)?

### Carcaças translúcidas

**Hipótese visual.** Em algumas máquinas complexas, experimentar carcaças translúcidas que revelem o movimento das peças internas. As [referências 13 e 14](referencias/README.md#máquinas) sugerem dois tratamentos, uma cobertura inteira ou faixas localizadas.

**Estudo proposto.** Comparar o mesmo processador com tampa opaca e tampa translúcida. Manter uma janela transparente para acompanhar a fruta e um fundo opaco atrás do visor. Em primeira pessoa, dá para perceber quando as pás param? Na grade, ainda dá para distinguir a entrada da saída?

### Visor das máquinas

**Direção para a arte.** Integrar à própria máquina um visor de produção e eficiência. As [referências 06 e 07](referencias/README.md#máquinas) mostram duas posições possíveis.

**Hipótese de medição.** Para o coletor, experimentar a quantidade de frutas entregues nos últimos 60 segundos simulados dividida pela capacidade nominal no mesmo período. Com a capacidade da V7, 24 frutas entregues de 30 possíveis dariam 80%. Esse percentual mede o aproveitamento da capacidade. Mostrar o estado atual, como “Saída cheia”, ajuda a explicar por que a produção caiu. O cálculo e a posição do visor ainda precisam de teste.

## Quatro prioridades para a automação visível

| Construção | O que vale a pena ver em primeira pessoa |
| --- | --- |
| Piso de vidro sobre a esteira | Uma maçã passa sob os pés do jogador. O pet atravessa a varanda atrás dela. |
| Elevador de itens transparente | A mesma maçã reaparece à altura dos olhos e segue até a tigela. |
| Tubulação transparente | Quando a válvula abre, dá para seguir a água do reservatório ao irrigador. |
| Reservatório com nível visível | Da varanda, o jogador enxerga quanto ainda pode irrigar antes de buscar água. |

**Hipótese para testar.** O jogador consegue entender para onde vai um recurso e onde ele parou só de caminhar pela fazenda? Começar com a fruta. Testar a água em uma etapa separada.

## Referências e o que investigar

- **HomeGrown e os devlogs do ThinMatrix** — como desenvolver e mostrar uma pequena melhoria jogável por vez.
- **Slime Rancher 2** — como perceber a personalidade de uma criatura ao encontrá-la em primeira pessoa.
- **Satisfactory** — como seguir o percurso de um item e identificar um gargalo caminhando pela instalação.
- **Puffles de Club Penguin** — como criar apego e variedade com uma forma corporal compartilhada.
- **Palworld** — até onde os pets poderiam participar espontaneamente da rotina produtiva.
- **Construções de Minecraft** — como desenhar tanto o mecanismo quanto o edifício de onde se observa seu funcionamento.

### Referência para o trailer

Em [This is Create. (2025), de Mysda](https://www.youtube.com/watch?v=tz5maMNgWqE), a câmera parte de uma alavanca e logo revela uma plantação cercada de máquinas. Vale estudar como o movimento da câmera liga os ambientes e como os sons dos mecanismos se misturam à música.

**Ideia para testar em Gearberry.** Acompanhar uma maçã do pomar até o processador. Abrir o plano para revelar a fazenda em movimento e reencontrar a porção no tubo pela janela redonda. A música faz uma pausa. Ouvimos a comida cair na tigela e o Mochi mastigar.

**Primeiro teste com a V0.4.** Gravar a passagem da porção pela janela e a chegada à tigela com a interface oculta. Mostrar as duas tomadas em sequência, sem som. Quem assiste consegue seguir a mesma entrega até o Mochi?

## Ideia para testar — a varanda do pomar

Você constrói uma oficina ao lado da casa. Uma esteira passa sob o piso da varanda, sobe junto à janela e entrega maçãs a um dosador. Um pet escuta a primeira maçã cair na tigela e vem da grama. Com o tempo, ele aprende a esperar junto ao vidro quando ouve o motor.

O jogador escolhe quais trechos deixar visíveis. Pode expor toda a linha em uma estufa, abrir uma única janela na parede de pedra ou instalar um piso de vidro sobre uma bifurcação. Um projeto compacto e outro feito para observação podem ter a mesma capacidade de produção.

### Experimento jogável · Transporte de maçãs

A V1 leva a maçã sob o piso. Na V2, ela sobe por um tubo de vidro, percorre a varanda a 1,40 m de altura e desce até a tigela. Esses dois percursos fixos usam a mesma câmera inicial.

Na V3 o jogador monta o trajeto entre o depósito e a tigela. A câmera mostra a varanda de cima durante a montagem e volta à primeira pessoa para o teste. Cada novo trecho se liga à ponta do anterior. As curvas e os suportes se ajustam automaticamente. A velocidade da fruta permanece constante até a descida final. Na V4 o jogador pode caminhar durante a montagem e escolher a altura de cada trecho em primeira pessoa. O protótipo oferece três alturas de eixo, 1,40 m, 2,40 m e 3,40 m. Os trechos elevados liberam a passagem entre os suportes. As versões compartilham as regras de alimentação. Cada versão guarda seu próprio histórico de montagens testadas.

**V5 · Posicionamento em primeira pessoa.** Neste experimento o jogador instala um depósito e um alimentador na varanda ou no gramado. A saída ocupa uma casa vizinha ao depósito e gira em passos de 90°. A tigela determina onde o Mochi espera e recebe a comida. A grade de 8 × 7 casas e as três alturas são limites deste protótipo. Mudar a instalação exige traçar os tubos de novo.

**Resultado verificado.** Com o depósito girado e a tigela deslocada, três maçãs chegaram à nova posição por um percurso com curvas e três alturas. Cancelar o reposicionamento preservou o traçado. Ao reabrir a V5, a montagem salva voltou com as máquinas e os tubos.

### V6 · Uma linha de produção na grade

**Decisão para o protótipo.** A dificuldade relatada na V5 foi posicionar máquinas e encaixar tubos em primeira pessoa. A edição passa para uma câmera ortográfica inclinada. O jogador arrasta uma máquina e a linha se ajusta. Dois cliques ligam estações consecutivas. Uma casa de passagem opcional dá controle sobre o desenho da rota.

**Regras experimentais.** A macieira fornece seis maçãs. O coletor automático abastece um depósito de três lugares. O processador usa duas maçãs por porção e o alimentador serve o Mochi. O tubo percorre cada casa mais rápido que a esteira, mas subir e descer leva tempo. A linha admite uma unidade de cada estação, com a ordem fixa. O tipo de transporte e a altura são definidos por ligação.

**Resultado verificado.** A rodada de teste produziu três porções sem perda nem duplicação de maçãs. A edição aceitou arraste, desvio e a remoção de um tubo elevado. A montagem salva reabriu com o depósito na nova posição.

**Hipótese em aberto.** A vista de cima e o cálculo automático do percurso podem diminuir o número de tentativas para conectar máquinas e deixar mais tempo para pensar no fluxo de recursos. Falta comparar a sensação de montar nos dois modos.

**Tomada para o devlog.** Grave uma ligação na V5, corte para os dois cliques na V6 e mova o depósito com a linha pronta. Mostre o estoque e as pás do processador em funcionamento. Use C para acompanhar a chegada da porção em primeira pessoa.

### V7 · Pomar livre

**Direção escolhida.** A edição em grade foi preferida à construção em primeira pessoa da V5. Manter a vista de cima ao expandir a fábrica e reservar a primeira pessoa para percorrer a instalação e acompanhar os pets.

**Experimento de expansão.** A grade começa vazia. O jogador escolhe quantas unidades instalar, onde posicioná-las e como distribuir os recursos entre elas. A cadeia continua sendo macieira → coletor → depósito → processador → alimentador. As saídas alternam entre destinos disponíveis. Quem aguarda há mais tempo ganha prioridade quando se abre espaço numa entrada compartilhada.

**Proporção para testar.** Uma árvore produz até 60 maçãs por minuto. Dois coletores e quatro depósitos conseguem escoar essa quantidade. Dois processadores consomem duas maçãs por porção e dois alimentadores servem até 30 porções por minuto no total. O jogador pode testar linhas parciais e deixar capacidade ociosa. O limite teórico depende das conexões existentes. A produção observada também depende dos estoques, das reservas de entrada e do tempo em trânsito.

**Origem das macieiras.** A primeira árvore é um recurso natural fixo na borda do terreno. Na V7, o jogador planta mudas adicionais de graça e elas produzem imediatamente. A economia continua em aberto.

| Alternativa futura | O que permite testar | Custo para o jogador |
| --- | --- | --- |
| Procurar macieiras nativas | Adaptar a fábrica à geografia e explorar o mundo | Transportar frutas por distâncias maiores |
| Plantar uma muda obtida da colheita | Escolher a posição da árvore e reinvestir na expansão | Reservar frutos e esperar a árvore crescer |
| Comprar mudas no mercado | Antecipar uma expansão com a renda da fazenda | Gastar moedas e depender de uma fonte de renda |

**Hipótese em aberto.** Começar com uma macieira nativa e usar parte da primeira colheita para plantar outra pode criar uma escolha entre alimentar pets agora e expandir depois. Um mercado poderia oferecer uma segunda via de aquisição se o tempo de cultivo se mostrar frustrante. O custo em frutas, o tempo de espera e o mercado ainda não foram implementados.

**Verificado.** O exemplo de uma macieira, dois coletores, quatro depósitos, dois processadores e dois alimentadores atingiu 30 porções nos últimos 60 segundos simulados. Os testes em 15, 60 e 144 FPS conservaram as maçãs. Em outra montagem, dois coletores enviaram 24 e 23 maçãs para um único depósito durante três minutos simulados.

**Tomada para o devlog.** Grave a grade livre e faça dois ramais saírem da árvore. Corte para o exemplo funcionando com os contadores à vista. Entre em primeira pessoa com C e use Tab para mostrar a última curva e o pet comendo.

### V8 · Casa e pomar

**Decisão.** As árvores frutíferas são recursos nativos. O jogador adapta as linhas de automação ao terreno. A produção fica no quintal e a casa dá vista para a entrega de comida e água na varanda. A edição continua na grade e o passeio em primeira pessoa.

**Experimento.** A macieira, a pereira e a laranjeira têm posição fixa e rendimento igual. Depois da coleta, as frutas têm o mesmo uso. O poço bombeia água por tubos até uma caixa com quatro lugares. Um segundo tubo abastece o bebedouro. Cada pet espera por uma porção e uma dose de água para fazer uma refeição. A primeira abertura traz uma montagem pronta. X permite reconstruí-la.

**Verificado.** A montagem pronta serviu 13 refeições em dois minutos simulados a 15, 60 e 144 FPS. Ao retirar uma das linhas, a outra encheu seus dois lugares na varanda e o pet esperou. No Godot, foi possível montar a linha de água, entrar pela porta e observar o Mochi da janela.

**Hipótese e tomada para o devlog.** O jogador identifica o que falta ao pet pela janela? Grave a tigela com comida e o bebedouro vazio. Corte para a ligação da caixa na grade e volte à janela para mostrar a primeira refeição.

### Encerramento da prototipagem

A V8 encerra esta fase. A experiência que queremos preservar é montar uma rede de produção no quintal, acompanhar as entregas pela janela e voltar à grade para ajustar o que estiver faltando ao pet.

**Decisões.** A automação orienta o jogo. O jogador constrói na grade em terceira pessoa e observa a fazenda em primeira pessoa. As árvores nativas influenciam o traçado das linhas.

**Limites dos testes.** A V8 mostrou que as duas linhas podem abastecer a mesma varanda e que o sistema espera quando falta um recurso. A receita única para as três frutas, o consumo simultâneo de comida e água e as taxas de produção continuam experimentais.

### Comparações anteriores

**Tomada para o devlog.** Mostre a V4 com a saída fixa. Corte para a V5, gire o depósito, coloque a tigela em outra fileira e acompanhe a primeira maçã até o Mochi. Observe se a escolha do lugar ajuda a manter o pet e a fruta no mesmo enquadramento.

**Experimento para o devlog.** Monte o mesmo caminho reto nas duas câmeras. Depois eleve o trecho central na V4. Compare a facilidade de acertar os encaixes, passar por baixo do tubo e acompanhar a fruta até a tigela.

**Hipótese em aberto.** O tubo pode facilitar a leitura das conexões entre máquinas, mas também pode encobrir o pet ou atrapalhar a circulação. Comparar uma rota direta e um desvio, observando como cada montagem afeta a circulação e a vista da varanda.

### O que o jogador consegue perceber?

| Situação | O que se vê | O que se ouve |
| --- | --- | --- |
| Falta de fruta | Entrada vazia e dosador em repouso | O ritmo do motor cessa |
| Entrega | Uma maçã avança e a portinhola gira | Clique da trava e batida na tigela |
| Tigela cheia | A maçã seguinte aguarda atrás da portinhola | A última entrega termina com dois cliques |
| O pet comeu | Abre-se espaço e a fila volta a andar | O motor retoma o ritmo |

**Teste de experiência** — Depois de ver uma entrega, o jogador consegue explicar por que a próxima maçã parou e prever quando ela vai avançar? Ele encontra um lugar de onde gosta de observar o pet e a máquina ao mesmo tempo?

## Primeiro protótipo proposto

Cada etapa deve funcionar sozinha e deixar algo que se possa jogar ou observar.

1. **Encontrar a escala.** Observar uma maçã passar sob um painel de vidro na varanda. Experimentar a altura da câmera e a distância entre a esteira e o piso. Depois, caminhar pelo quintal e testar a visão com um pet provisório ao lado.
2. **Fazer uma entrega manual.** Acionar uma alavanca e seguir uma única maçã até a tigela. Usar formas simples e um percurso fixo.
3. **Dar uma escolha ao pet.** Fazer o pet se aproximar quando tem fome, comer e voltar ao seu lugar favorito. Observar se o jogador entende a mudança de comportamento.
4. **Fechar o ciclo.** Repor a fruta quando houver espaço. Testar a tigela cheia, a entrada vazia e a retomada sem perder ou duplicar itens.
5. **Dar controle ao jogador.** Permitir mover a tigela, encaixar uma seção de transporte e trocar uma parede opaca por vidro. Só então ligar a entrada a uma plantação simples.

### Primeira conversa de arquitetura

Quem sabe se cabe mais uma maçã? Uma hipótese é deixar a tigela conhecer sua capacidade, o dosador decidir quando oferecer a fruta e o pet decidir quando comer. A animação e o áudio acompanham a transferência. Para avaliar a divisão, prever o que acontece se a tigela encher durante o percurso ou se o jogador virar de costas.

## Desenvolvimento e devlogs

**Tecnologia escolhida** — Godot 4 com C#. Vamos experimentar o Emacs como editor de código em paralelo ao Godot.

O desenvolvedor escreve o código. O assistente discute alternativas, ensina conceitos conforme surgem, revisa escolhas e ajuda a investigar erros. A cada etapa, gravar o ponto de partida, uma tentativa e o resultado jogável. Registrar a descoberta e a dúvida que leva ao episódio seguinte.

[Ambiente de trabalho e roteiro do primeiro devlog](devlogs/devlog-01.md)

## Ainda em aberto

- Espaçamento dos encaixes e facilidade de identificar gargalos durante o passeio.
- Estilo das máquinas, grau de influência steampunk e aparência dos pets.
- Participação dos pets na produção e forma de programar as máquinas.

## V0.9 · Experimento de paisagem

O Jardim de verão combina árvores e pedras CC0 do Kenney com a casa rural e os cinco Mochis do Gearberry. A horta, a estufa, as flores e a cerca usam formas do projeto. A hipótese é que a vegetação pronta dê profundidade ao cenário sem tirar o foco dos Mochis. Compare com B nas três vistas. O teste não mede economia de tempo nem define o estilo final da fazenda.

## Assets de cenário

Na comparação da V0.9, o desenvolvedor preferiu o jardim com a vegetação e as pedras do Nature Kit. Para a maior parte do cenário, procurar primeiro modelos prontos que combinem com o Jardim Solar. Conferir a licença e registrar a origem de cada pacote. Antes de modelar do zero, testar se ajustes de escala, cor e material resolvem a necessidade. Preservar os Mochis originais e avaliar a legibilidade das máquinas na grade e durante o passeio.

## V0.10 · Passeio na fazenda

O jardim agora serve como referência para uma área de exploração externa em primeira pessoa. O moinho à esquerda, o celeiro à direita e o lago perto da estrada ajudam a orientar o passeio. Os edifícios ficam fechados. A automação continua em uma cena separada.

O teste no Godot verificou o deslocamento pelo portão até os Mochis, as paradas diante do moinho, do celeiro e da margem, a rotação da câmera e o retorno ao menu. Resta observar se um jogador encontra os três destinos sem usar os atalhos.

## V0.11 · Uma fazenda para construir e observar

A área de produção ocupa uma clareira atrás da casa. Construção e passeio compartilham a mesma rede, inclusive o estado das cargas, a chuva e o progresso dos pedidos. O jogador pode seguir o caminho ao lado da casa ou usar 5 para observar a rede. Os interiores continuam acessíveis por atalhos. A entrada, o moinho, o celeiro e o lago também aparecem em fotos rotativas no menu.

Nos testes do Godot, a rede completou dez pedidos, entregou ração durante o passeio e recuperou a posição salva junto ao abrigo. A gravação de teste sem posição externa também carregou. Ainda falta observar se jogadores encontram a área de produção a pé sem usar o atalho.

## V0.12 · A casa como passagem

A porta verde liga a fachada à sala principal. Ela abre por proximidade e mostra o ambiente de destino enquanto o jogador caminha. O arco à direita da entrada leva aos Mochis. A porta com a placa Fazenda leva de volta ao caminho externo. Os números continuam disponíveis para comparar vistas.

O interior e o exterior têm escalas diferentes. Uma câmera auxiliar renderiza a vista pela porta, e a travessia transfere a direção do olhar e a posição lateral para a câmera de destino. O sofá passou para a parede sob o quadro e o Mochi preto saiu da soleira. A passagem não interrompe a simulação.

No teste do Godot, o jogador percorreu o trajeto sem atalhos de câmera, salvou na sala dos Mochis, retomou ali e voltou à fazenda. A contagem de água passou de duas para cinco entregas. Os dez pedidos também passaram no teste da campanha.

## V0.13 · Interiores low poly

A casa e a sala dos Mochis adotam o Furniture Kit de Kenney com cores do Jardim Solar. Mantivemos os Mochis originais, a janela redonda, a pata, o alimentador funcional e as portas. A estrutura existente foi simplificada. A iluminação usa sombras do sol, luzes locais sem sombras e oclusão ambiente reduzida. O painel F3 permite comparar versões.

O [teste em três vistas](desempenho-v0.13.md) indicou tempos de quadro menores nas duas salas e desempenho semelhante na entrada. A comparação combina mudanças de modelos, materiais e iluminação. O custo individual de cada mudança não foi isolado.

## V0.14 · A casa faz parte da fazenda

A câmera atravessa a porta de correr sem trocar de posição entre cenários. A varanda tem vista para a produção e o arco mantém a sala dos Mochis à direita. A nova estrutura usa duas alas, alpendre, janelas com floreiras e emblemas solares. O mobiliário continua usando o Furniture Kit. O celeiro e a estufa mudaram de lugar para liberar a planta. Os cinco Mochis ficam na sala, sem cópias decorativas na entrada da partida integrada.

O [teste da passagem](desempenho-v0.14.md) confirmou a continuidade da câmera e da produção. Ainda falta observar se alguém encontra a grade pelo caminho lateral sem usar atalhos. A [decisão técnica](adr/005-casa-no-terreno.md) registra os custos de manter o conjunto no mesmo terreno.

## V0.15 · Primeira colheita fora da grade

O jogador instala bomba, painel dedicado e tubo no poço do KayKit. Depois, instala aspersores e coletor na estufa de vidro. A faixa junto à cerca permite seguir a água até o reservatório e entrar no corredor dos canteiros. A tubulação tem trajeto fixo e deixa o portão livre.

O kit inicial é gratuito. A venda automática rende um crédito por lote. Como alternativa, a estufa entrega o broto diretamente a uma cozinha ou oficina da grade. Sem espaço disponível na rede, a colheita fica retida. A [decisão de arquitetura](adr/006-irrigacao-no-mapa.md) registra o custo dessa simplificação.

O [teste a pé](arquitetura/performance.md) concluiu a primeira venda sem atalhos. A hipótese para o próximo playtest é que o jogador consiga identificar a falta de sol, o tanque cheio e a ausência de destino pela observação da linha e do painel.

## V0.16 · Celeiro

A estufa pode vender ou abastecer um estoque de 12 brotos fora da grade. O jogador vê os caixotes e a direção de saída ao caminhar pelo celeiro. Pode pausar a distribuição para acumular uma reserva. A cozinha e a oficina da grade dividem as entregas automaticamente. A hipótese a observar é se o jogador reconhece por que a esteira parou e consegue fazê-la voltar a funcionar. Veja o [ADR 007](adr/007-celeiro.md).

## V0.17 · Torre do moinho

O jogador acompanha a fazenda e escolhe prioridades e condições na torre. A simulação segue enquanto ele configura a central. A preferência efetiva e a próxima entrega aparecem juntas. A [decisão](adr/008-central-da-torre.md) usa as refeições entregues no último minuto simulado para orientar a cozinha. O próximo teste com jogadores deve observar se conseguem identificar uma oficina suspensa e concluir a montagem começando pela estufa.

## V0.18 · Escala e logística

A expansão ocupa fileiras no oeste da fazenda, com compra por créditos e pausa individual. A produção pode chegar a 200 estufas enquanto a saída do celeiro mantém vazão fixa. O [ADR 009](adr/009-logistica-modular.md) registra os custos dessa escolha. No próximo teste, observar se o jogador consegue explicar o acúmulo e decidir entre pausar estufas, mudar o destino e vender excedentes.

## V0.19 · Construção com materiais

O jogador coleta madeira e pedra em primeira pessoa, monta a bancada e transforma madeira em tábuas. Cada estufa adicional na ala oeste consome quatro tábuas e três pedras. Esses valores são provisórios. O kit inicial continua gratuito. O crédito das vendas continua disponível para a grade. A extração automática é uma hipótese do [roadmap](roadmap.md).

## V0.20 · Produzir para expandir

Depois de construir a bancada, a primeira coleta permite escolher entre uma estufa imediata e duas máquinas permanentes. Em conjunto elas repõem o custo de uma estufa a cada 12 segundos de simulação. O jogador decide quando gastar o estoque. O ritmo é provisório. Ver [ADR 011](adr/011-extracao.md).

## V0.21 · Interagir antes de expandir

O jogador vê qual objeto receberá E e qual ação está disponível. Ao mudar o olhar, pode escolher entre vizinhos sem sair do lugar. O [ADR 012](adr/012-foco.md) registra os critérios. A próxima prioridade é escolher o terreno da estufa, depois os caminhos da água e das cargas. O [roadmap](roadmap.md) mantém a indústria e as ideias de evolução dos Mochis.

## V0.22 · Planejamento do terreno

A estufa principal serve de modelo para as adicionais. Antes de gastar materiais, o jogador vê onde ficará a porta e decide como deixar espaço para circulação. Cada clique confirma uma obra, inclusive em série. Posição e orientação permanecem na partida. A irrigação manual é a próxima hipótese do [roadmap](roadmap.md). Ver [ADR 013](adr/013-posicionamento.md).

## V0.23 · Um poço para várias estufas

A água só entra em uma estufa se houver um caminho contínuo até o poço. O jogador pode compartilhar o tronco, cortar ramais e criar circuitos com rotas alternativas. Uma estufa isolada consome a água que já recebeu. A hipótese é que o [mapa](v0.23-ramais.png) e os pulsos no terreno ajudem a diagnosticar interrupções. Falta observar esse diagnóstico sem dicas. Ver [ADR 014](adr/014-tubulacoes.md).

## V0.24 · Colheita em rede

O jogador escolhe o trajeto entre cada coletor e o celeiro. Cruzamentos criam distribuidores. Uma rota interrompida conserva a carga e a vaga. O reservatório ao lado de cada estufa mostra as unidades disponíveis para o próximo cultivo. A hipótese é que o jogador consiga diferenciar falta de água de uma coleta interrompida durante o passeio. Ver [ADR 015](adr/015-esteiras.md).

## V0.25 · Ler a produção nas esteiras

As caixas andam a 4 m/s e ocupam um metro cada. Com o celeiro cheio, a fila cresce da doca em direção às estufas. A hipótese é que o jogador perceba o gargalo caminhando pela fazenda e decida entre abrir consumo, pausar estufas ou vender excedentes. Falta observar isso com jogadores. Ver [ADR 016](adr/016-fila-fisica.md).

## V0.26 · Escolher o que o forno produz

A mina transforma minério e areia em componentes. Um único forno alterna entre ferro e vidro, e os componentes pagam uma saída mais rápida do celeiro ou motores para as máquinas. A hipótese é que o jogador escolha conforme o gargalo que vê na fazenda, seja a fila de brotos ou a falta de materiais. Falta observar isso com jogadores e avaliar o ritmo de 12 segundos por lote. Ver [ADR 017](adr/017-mineracao.md).

## V0.27 · Desenhar a própria linha

O jogador escolhe o lugar das máquinas da mina, repete as que precisar e traça as esteiras entre elas. A hipótese é que decidir o traçado e achar o gargalo interessa mais que melhorar postos fixos. Os testes confirmam que dobrar a perfuratriz e o forno quase dobra o ferro e que dobrar só a perfuratriz não ajuda. Falta observar se jogadores percebem isso olhando a linha e se terminam o traçado na bancada sem ajuda. Ver [ADR 018](adr/018-industria-modular.md).

## V0.28 · Pesquisar com a ajuda dos Mochis

**Decisão.** Cada descoberta tem dois custos, pagos na torre do moinho. A inspiração vem das entregas aos Mochis e os componentes vêm da mina. Todas podem ser obtidas em uma partida e a segunda de cada ramo exige a primeira. Nada disponível até a V0.27 volta a ficar bloqueado. Ver [ADR 019](adr/019-pesquisa.md).

| Ramo | Descoberta | Inspiração | Componentes | O que muda |
| --- | --- | --- | --- | --- |
| Fazenda | Saída rápida, já existente | 30 | 5 | O celeiro envia um broto a cada dois segundos |
| Fazenda | Posto de troca | 90 | 15 | 12 brotos vendidos viram 1 componente, em vez de créditos |
| Indústria | Motores reforçados, já existentes | 15 | 10 | As máquinas trabalham em dobro |
| Indústria | Separador | 45 | 30 | O jogador escolhe que item segue para cada lado |
| Mochis | Brinquedo mecânico | 30 | 10 | 3 brotos e 1 componente rendem 9 de inspiração |
| Mochis | Esteira elevada com piso de vidro | 60 | 20 | Linhas se cruzam e a carga passa sob os pés |

**Inspiração.** Uma ração rende 2 e um brinquedo rende 3, o mesmo que os brotos gastos em cada um. Partidas anteriores recebem até 60 pelas entregas já feitas.

**Hipótese aberta.** Equilibrar as duas fontes faz jogadores escolherem ordens diferentes e saberem explicar a escolha. Os testes confirmam as regras e os efeitos, sem responder a essa pergunta. Pergunte a cada pessoa por que comprou a primeira descoberta e o que pretende comprar depois.

**Ideia descartada.** Ampliar o celeiro de 12 para 36 vagas mudaria pouco. A chuva dura 20 segundos e o estoque atual já cobre 24 com a saída rápida.

**Limite conhecido.** Depois das seis descobertas, a inspiração fica sem uso até uma próxima leva.

## V0.29 · Olhar para a fazenda inteira

**Pedido do desenvolvedor.** Repensar o fundo e a visão da grade, destravar a sacada, levar a água do poço aos Mochis e revisar o restante do jogo.

**Decisões.**

- O fundo é um lugar habitado, com colinas, pomares, casas e serra nas mesmas formas facetadas da fazenda. Uma cerca mostra onde o passeio termina. Ver [ADR 021](adr/021-cenario-continuo.md).
- Toda construção usa a mesma vista aérea, sobre a fazenda real. O mapa plano deixou de existir. Ver [ADR 022](adr/022-vista-aerea.md).
- A varanda é uma passagem para o quintal, no mesmo eixo da porta da frente. Ver [ADR 020](adr/020-planta-da-casa.md).
- A água da casa depende de um ramal que o jogador traça. Os cinco Mochis bebem em rodízio, e nada no jogo obriga a construir o ramal. Ver [ADR 023](adr/023-agua-na-casa.md).
- Fazer carinho em um Mochi é só carinho. Não rende nada e não fica gravado.

**Hipóteses abertas.** Ver as redes sobre as construções reais ajuda a achar uma ligação interrompida. Acompanhar a água até a tigela dá vontade de cuidar dos Mochis. Um ponto de inspiração por rodada é um agrado, sem mudar a ordem das descobertas.

**Verificado.** O percurso da frente da casa ao quintal funciona nos dois sentidos. As 70 células da grade respondem ao clique nos quatro giros. A água chega em oito segundos e os cinco bebem na ordem prevista. Partidas antigas abrem. Os números estão no [protocolo](arquitetura/performance.md#v029--cenário-vista-aérea-e-água-da-casa).

**Ideias descartadas.** Uma imagem de céu com montanhas não daria profundidade ao passeio. Ligar a água sozinha ao instalar a bomba tiraria do jogador a parte que ele constrói.

**Tomada para o devlog.** Na V0.28 e na V0.29, comece na entrada e segure **W** até parar. Na primeira, a caminhada termina no guarda-corpo. Na segunda, chega à grade. Depois abra a água com **P** nas duas versões e trace um ramal.

## V0.30 · Outras formas de fazer uma fazenda

**Pedido do desenvolvedor.** Manter a vista aérea, que ficou boa, e explorar outras construções e outras formas de criar fazendas e indústrias. Das propostas, ele escolheu o galpão de vidro, a torre de cultivo e o trigo com moinho. O pomar ficou fora desta versão.

**Decisões.**

- Cada construção muda uma coisa diferente na fazenda. O galpão junta máquinas, a torre economiza terreno e o campo trabalha por área. Ver os ADRs [025](adr/025-galpao-de-vidro.md), [026](adr/026-torre-de-cultivo.md) e [027](adr/027-trigo-e-moinho.md).
- As três formam uma cadeia só. O trigo vira farinha, a torre dá morangos, a padaria do galpão faz pão e torta, e tudo termina na mesa dos Mochis. Ver [ADR 028](adr/028-mesa-dos-mochis.md).
- O moinho que já existia passou a moer. Nenhum prédio novo repete essa função.
- A torre nunca disputa energia com as máquinas que cuidam dos Mochis.
- Desmontar devolve tudo, como nas máquinas da mina. Experimentar uma disposição não tem custo.

**Hipóteses abertas.** Escolher quais máquinas dividem um galpão é mais interessante que traçar esteiras entre elas. Uma safra que chega em ondas leva o jogador a pensar em estoque. Ver os Mochis comerem juntos dá vontade de completar o cardápio. As quatro metas bastam para apresentar as construções sem um tutorial.

**Verificado.** As seis vagas aceitam as três máquinas, e a ponte conserva todos os materiais. O trigo chega à farinha e a farinha chega ao pão só com esteiras. O lanche reúne quatro Mochis, e nenhum pedido antigo mudou. Partidas da V0.29 abrem. Os números estão no [protocolo](arquitetura/performance.md#v030--galpão-torre-trigo-e-mesa). Falta observar uma pessoa jogando.

**Ideias descartadas.** Uma segunda grade só para o galpão repetiria a câmera que o desenvolvedor pediu para manter única. Um trator para vários campos pediria rotas e desvios antes de saber se o trigo agrada. Cobrar energia das torres junto com a grade poderia parar a cozinha em um dia de chuva.

**Tomada para o devlog.** Na V0.29, use **2**, dê a volta pela esquerda do moinho e mostre as pás girando sem função. Na V0.30, faça o mesmo caminho com o trigo entrando no anexo. Siga a farinha pela esteira até o galpão, entre pela porta com a ponte rolante passando e corte para os Mochis à mesa.

## V0.31 · Ouvir a fazenda

**Pedido do desenvolvedor.** Fazer o som ambiente do jogo e os demais efeitos sonoros.

**Decisões.**

- O som conta o que acontece. Um motor só soa enquanto a máquina trabalha, e o fim de um lote tem o próprio toque. Ver [ADR 029](adr/029-som.md).
- Os materiais são os da fazenda: madeira, latão, cobre, pedra, vidro, água e terra. Os agudos são contidos, porque o jogador passa horas ali.
- Todas as notas são da mesma escala. Muitas máquinas juntas formam um acorde.
- Os Mochis têm voz, sem palavras. Eles chamam, agradecem, bebem, comem e dormem.
- A casa abafa o quintal. Com a porta aberta, parte dele entra.
- O próprio projeto cria os sons por código. Nenhuma gravação ou pacote foi usado.
- Não há música nesta versão.

**Hipóteses abertas.** O jogador percebe pelo ouvido que uma máquina parou. O campo dá vontade de caminhar sem pressa. Os sons que mais se repetem não cansam depois de meia hora. Sons sintetizados combinam com o visual facetado e não soam falsos.

**Verificado.** Os 101 sons tocam com a ação certa, a contagem é a mesma de 5 a 144 quadros por segundo e ouvir a fazenda não muda o que ela produz. Os volumes foram medidos na saída do jogo em 14 cenas. Os números estão no [protocolo](arquitetura/performance.md#v031--som). O desenvolvedor aprovou os sons em 24/12/2026. Falta observar outros jogadores.

**Ideias descartadas.** Pacotes de sons prontos juntariam timbres de muitas origens e não teriam nada para os Mochis. Deixar todas as máquinas soarem ao mesmo tempo viraria um muro de ruído em uma fazenda de 200 estufas, então tocam só as 14 fontes mais fortes. Bipes para avisar que uma máquina parou dariam a sensação de alarme em um jogo calmo.

**Tomada para o devlog.** Na V0.30, saia da entrada, passe pela clareira e entre na casa com chuva, sem falar nada. Repita o mesmo percurso na V0.31. Mostre as duas tomadas lado a lado, primeiro sem som e depois com ele. Para explicar como foi feito, mostre a [folha de ondas](v0.31-sons.png) enquanto cada som toca.

## V0.32 · Vender na porteira e nadar no lago

**Pedido do desenvolvedor.** Fazer a feira e deixar o lago da fazenda nadável.

**Decisões.**

- Vender é atender alguém. Mochis da vila chegam com uma cesta e pedem só o que a fazenda já sabe fazer. Ver [ADR 030](adr/030-feira.md).
- O atraso custa a gorjeta e nada mais. Ninguém perde créditos, e a comida da cesta de quem desiste volta para o inventário.
- A feira fica do lado de fora da porteira. A esteira chega até lá, e a vista aérea continua uma só.
- A mesa dos Mochis não mudou. O jogador decide quanto vai para dentro de casa e quanto vai para fora.
- Os fregueses seguem a regra dos outros Mochis. Eles não têm nome e se distinguem só pela cor.
- Nadar é passeio. Entra-se andando, **C** mergulha, e não há fôlego, perigo nem prêmio. Ver [ADR 031](adr/031-lago-nadavel.md).

**Hipóteses abertas.** Pedidos com prazo dão motivo para ampliar a linha, sem pressa demais. Escolher entre a mesa e a feira é uma decisão interessante. Os preços fazem a torta valer o trabalho. Um lago em que se pode entrar dá vontade de parar um pouco ao lado da produção.

**Verificado.** A feira é a mesma de 5 a 144 quadros por segundo, e nenhum item se perde entre a esteira, a banca, a cesta e o inventário. Um campo, uma torre e duas padarias renderam 524 créditos em 25 minutos simulados sem ninguém na feira, e 950 com uma visita por minuto. O percurso real vai da margem ao fundo do lago e volta. Partidas da V0.31 abrem. Os números estão no [protocolo](arquitetura/performance.md#v032--feira-e-lago). Falta observar uma pessoa jogando.

**Ideias descartadas.** Uma caixa que compra qualquer coisa dispensaria o pedido, e bastaria produzir sempre a comida mais cara. Fôlego limitado traria uma barra na tela e um perigo que o jogo não tem em outro lugar. Um píer com escada deixaria o resto da margem fechado. A loja de decoração espera a resposta sobre a feira.

**Tomada para o devlog.** Na V0.31, pressione **4** e segure **W**. A caminhada para na margem. Na V0.32, faça o mesmo sem cortar, e mergulhe com **C** quando a água cobrir a vista. Depois, nas duas versões, pressione **1**, dê meia-volta e ande até a porteira, fechada na primeira e com a feira na segunda. Para fechar, siga uma torta do galpão até a cesta de um freguês. O [antes e depois](v0.32-antes.png) serve de miniatura.

## V0.33 · Um jardim com os créditos da feira

**Pedido do desenvolvedor.** Dar usos aos créditos, com decoração, sementes e terrenos novos, e começar por uma loja de decoração na própria feira.

| Parte | Situação | Motivo |
| --- | --- | --- |
| Loja de decoração na feira | Pedida pelo desenvolvedor | É pequena, aparece bem no devlog e não mexe no equilíbrio da produção |
| Terrenos novos | Para depois, a pedido do desenvolvedor | Mudam mais o jogo |
| Sementes | Em aberto | Citadas como uso de créditos, sem versão definida |
| Carrinho, Mochi que atende e modelo de cada enfeite | Em aberto | Propostas desta versão, ainda sem a opinião do desenvolvedor |
| Preços, devolução integral e comandos | Em aberto | Propostas desta versão, ainda sem a opinião do desenvolvedor |

**Decisões.**

- Enfeite é só enfeite. Ele não produz, não gasta e não dá bônus. Ver [ADR 032](adr/032-loja-de-enfeites.md).
- A loja aceita de volta pelo mesmo preço. Montar um jardim não atrasa a próxima máquina.
- Comprar pede uma visita à feira. Colocar usa a vista aérea aprovada na V0.29, sem outra câmera.
- Um enfeite cabe em quase todo lugar seco da fazenda, até na trilha da casa, mas não fecha portas, passagens nem esteiras.
- O Mochi que atende segue a regra dos outros. Ele não tem nome e se distingue pela cor.

**Hipóteses abertas.** Escolher e montar um jardim dá destino aos créditos depois do décimo pedido. O jogador volta à feira por vontade própria. A estátua, a peça mais cara, dá um objetivo longo. Um jardim agrada mesmo sem mudar nada na produção.

**Verificado.** Nenhum crédito ou enfeite se perde entre a loja, o estoque, o terreno e a gravação. A fazenda produz o mesmo com e sem jardim. Da entrada se vai a pé até o balcão. Partidas da V0.32 abrem. Os números estão no [protocolo](arquitetura/performance.md#v033--loja-de-enfeites). Falta observar uma pessoa jogando.

**Ideias descartadas.** Lugares marcados para cada peça deixariam todas as fazendas iguais. Enfeites que rendem inspiração ou atraem fregueses fariam do jardim mais uma máquina, com uma disposição certa. Perder parte do preço ao devolver castigaria quem experimenta.

**Tomada para o devlog.** Use uma partida que já tenha créditos da feira. Na V0.32, pressione **1**, dê meia-volta e ande até o pátio da feira, com os créditos à vista e nada para comprar. Repita na V0.33 e termine no carrinho. Compre um arco e algumas cercas, vá para a vista de cima com **N**, trace a fila com um arrasto e volte a pé por dentro do arco. Para fechar, filme os lampiões acendendo na chuva. O [antes e depois](v0.33-antes.png) serve de miniatura.
