# Gearberry · Fazenda, automação e pets

*Visão de jogo · 0.3 · Documento de trabalho*

Você automatiza uma fazenda para cuidar dos seus pets. Conecta máquinas, observa o fluxo de recursos e ajusta o sistema quando algo para de funcionar. Parte do prazer é poder largar as ferramentas, encostar na varanda e acompanhar o caminho de um fruto do pomar até o bichinho que veio buscá-lo.

## Decisões de design

| Tema | Direção escolhida |
| --- | --- |
| Mecânica principal | Automatizar a produção e a distribuição de recursos. As necessidades dos pets dão ao jogador motivos para construir e melhorar os sistemas da fazenda. |
| Organização da fazenda | Dar liberdade para montar uma fazenda bonita de observar. Vale escolher uma rota mais longa se ela deixar a fruta e o pet à vista da varanda. |
| Mundo | Uma fazenda central conecta diferentes regiões exploráveis. |
| Jogador | Experiência individual. A partir da V6, a construção usa uma câmera em terceira pessoa sobre a grade. Durante a produção, o jogador pode caminhar em primeira pessoa. |
| Recursos | Cultivar, cortar madeira, minerar, processar materiais e automatizar a extração ao longo do jogo. |
| Máquinas | Instalar unidades prontas e conectar suas entradas e saídas. A complexidade vem de combinar máquinas, organizar o fluxo e programar regras. |
| Controle | Evoluir até sensores, prioridades, condições e lógica programável. |
| Pets | Uma espécie original, com variações de cor e personalidade. Há três formas de conhecer novos pets — adoção, exploração e criação de ambientes que os atraiam. |
| Ambiente | Fazenda rural com tecnologia. A influência steampunk continua em avaliação. |
| Construção | O jogador pode instalar vidro para acompanhar a produção de fora. Movimento e som ajudam a entender o que acontece. |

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

## Ideia para testar — a varanda do pomar

Você constrói uma oficina ao lado da casa. Uma esteira passa sob o piso da varanda, sobe junto à janela e entrega maçãs a um dosador. Um pet escuta a primeira maçã cair na tigela e vem da grama. Com o tempo, ele aprende a esperar junto ao vidro quando ouve o motor.

O jogador escolhe quais trechos deixar visíveis. Pode expor toda a linha em uma estufa, abrir uma única janela na parede de pedra ou instalar um piso de vidro sobre uma bifurcação. Um projeto compacto e outro feito para observação podem ter a mesma capacidade de produção.

### Experimento jogável · Transporte de maçãs

A V1 leva a maçã sob o piso. Na V2, ela sobe por um tubo de vidro, percorre a varanda a 1,40 m de altura e desce até a tigela. Esses dois percursos fixos usam a mesma câmera inicial.

Na V3 o jogador monta o trajeto entre o depósito e a tigela. A câmera mostra a varanda de cima durante a montagem e volta à primeira pessoa para o teste. Cada novo trecho se liga à ponta do anterior. As curvas e os suportes se ajustam automaticamente. A velocidade da fruta permanece constante até a descida final. Na V4 o jogador pode caminhar durante a montagem e escolher a altura de cada trecho em primeira pessoa. O protótipo oferece três alturas de eixo, 1,40 m, 2,40 m e 3,40 m. Os trechos elevados liberam a passagem entre os suportes. As versões compartilham as regras de alimentação. Cada versão guarda seu próprio histórico de montagens testadas.

**V5 · Posicionamento em primeira pessoa.** Neste experimento o jogador instala um depósito e um alimentador na varanda ou no gramado. A saída ocupa uma casa vizinha ao depósito e gira em passos de 90°. A tigela determina onde o Pingo espera e recebe a comida. A grade de 8 × 7 casas e as três alturas são limites deste protótipo. Mudar a instalação exige traçar os tubos de novo.

**Resultado verificado.** Com o depósito girado e a tigela deslocada, três maçãs chegaram à nova posição por um percurso com curvas e três alturas. Cancelar o reposicionamento preservou o traçado. Ao reabrir a V5, a montagem salva voltou com as máquinas e os tubos.

### V6 · Uma linha de produção na grade

**Decisão para o protótipo.** A dificuldade relatada na V5 foi posicionar máquinas e encaixar tubos em primeira pessoa. A edição passa para uma câmera ortográfica inclinada. O jogador arrasta uma máquina e a linha se ajusta. Dois cliques ligam estações consecutivas. Uma casa de passagem opcional dá controle sobre o desenho da rota.

**Regras experimentais.** A macieira fornece seis maçãs. O coletor automático abastece um depósito de três lugares. O processador usa duas maçãs por porção e o alimentador serve o Pingo. O tubo percorre cada casa mais rápido que a esteira, mas subir e descer leva tempo. A linha admite uma unidade de cada estação, com a ordem fixa. O tipo de transporte e a altura são definidos por ligação.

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

**Verificado.** A montagem pronta serviu 13 refeições em dois minutos simulados a 15, 60 e 144 FPS. Ao retirar uma das linhas, a outra encheu seus dois lugares na varanda e o pet esperou. No Godot, foi possível montar a linha de água, entrar pela porta e observar o Pingo da janela.

**Hipótese e tomada para o devlog.** O jogador identifica o que falta ao pet pela janela? Grave a tigela com comida e o bebedouro vazio. Corte para a ligação da caixa na grade e volte à janela para mostrar a primeira refeição.

### Encerramento da prototipagem

A V8 encerra esta fase. A experiência que queremos preservar é montar uma rede de produção no quintal, acompanhar as entregas pela janela e voltar à grade para ajustar o que estiver faltando ao pet.

**Decisões.** A automação orienta o jogo. O jogador constrói na grade em terceira pessoa e observa a fazenda em primeira pessoa. As árvores nativas influenciam o traçado das linhas.

**Limites dos testes.** A V8 mostrou que as duas linhas podem abastecer a mesma varanda e que o sistema espera quando falta um recurso. A receita única para as três frutas, o consumo simultâneo de comida e água e as taxas de produção continuam experimentais.

### Comparações anteriores

**Tomada para o devlog.** Mostre a V4 com a saída fixa. Corte para a V5, gire o depósito, coloque a tigela em outra fileira e acompanhe a primeira maçã até o Pingo. Observe se a escolha do lugar ajuda a manter o pet e a fruta no mesmo enquadramento.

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
