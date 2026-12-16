# Gearberry

Em **Gearberry**, você automatiza uma fazenda para cuidar dos seus pets. Conecte máquinas na grade, ajuste a produção e passeie pela fazenda em primeira pessoa para acompanhar uma fruta do pomar até a tigela do Pingo.

Jogo para um jogador, em desenvolvimento com Godot 4 e C#. Para rodar em outra máquina, instale o [Godot .NET e o SDK .NET](docs/devlogs/devlog-01.md), importe [game/project.godot](game/project.godot) no editor, compile e pressione **F5**.

## Jogar · Casa e pomar · V8

No Mac deste projeto, abra [Jogar.command](Jogar.command) ou execute `./Jogar.command`. O atalho compila o jogo e abre o editor da fazenda. Para abrir o editor do Godot, use `./Jogar.command --editor`. O C# constrói a fazenda quando a cena [Varanda.tscn](game/Varanda.tscn) roda com F6.

Na primeira abertura, as duas linhas já chegam à varanda. Pressione **E** para iniciar, **C** para passear e **V** para ver a entrega pela janela. **R** acelera a simulação. Para entrar na casa a pé, use **WASD** e siga a trilha até a porta. Clique para olhar ao redor e use **Tab** para ocultar a interface.

![Quintal da V8 com as duas linhas ligadas à varanda](docs/casa-grade.png)

| Linha | Percurso | Regra da V8 |
| --- | --- | --- |
| Comida | Árvore → coletor → depósito → processador → tigela | Duas frutas rendem uma porção. Use esteiras ou tubos. |
| Água | Poço → caixa d’água → tigela | A caixa guarda quatro doses. A água circula apenas em tubos com aros azuis. |

O Pingo consome uma porção e uma dose de água por refeição. As tigelas guardam até duas unidades de cada recurso. Para testar a espera, volte à grade com **B**, clique com o botão direito no tubo azul entre a caixa e a varanda e inicie com **E**. Observe a comida acumulada. Use **B**, **Z** e **E** para comparar com a linha completa. Cada edição reinicia a simulação.

![Pingo e as duas tigelas vistos da janela da casa](docs/casa-janela.png)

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

## Pomar do Pingo · V6

Pressione **6** para abrir a versão anterior.

![Grade com a última ligação por fazer](docs/pomar-grade.png)

**Primeira partida.** Três das quatro conexões já estão prontas. Clique no **Processador (4)**, depois no **Alimentador (5)** e pressione **E**. A câmera continua de cima durante a produção. Use **C** para passear em primeira pessoa e **B** para voltar à edição na grade.

**Macieira → Coletor automático → Depósito → Processador → Alimentador → Pingo**

A macieira fornece seis maçãs. O coletor envia uma de cada vez ao depósito, que guarda até três. O processador consome duas maçãs para produzir uma porção. Cada ligação carrega um item e espera quando o destino está cheio. O Pingo come uma porção de cada vez até completar três. Acompanhe os contadores de [uma rodada em andamento](docs/pomar-producao.png).

### Construir na grade

| Controle | Ação |
| --- | --- |
| Arrastar até uma casa livre | Mover a máquina e recalcular as conexões. A tigela precisa de uma casa livre atrás dela para o Pingo |
| M | Mover com dois cliques, primeiro na máquina e depois na casa de destino |
| F / T | Escolher esteira ou tubo. Clique nas duas máquinas consecutivas ou arraste de uma até a outra |
| Clique numa casa livre entre os dois cliques | Marcar um desvio opcional. Clique de novo na mesma casa para desmarcar |
| Q / R | Escolher uma das três alturas do tubo. Para mudar uma ligação existente, ligue o mesmo par de novo |
| Clique direito / Esc | Remover uma ligação pelo traçado ou cancelar a seleção |
| Z / Y | Desfazer ou refazer |
| X / A | Limpar as conexões ou completar as que faltam com o transporte escolhido |
| E / H | Salvar e iniciar a linha completa ou percorrer as montagens salvas da V6 |

A grade tem 11 × 6 casas. A ordem das cinco estações é fixa. Cada ligação aceita um desvio e uma altura de tubo (0,95 m, 1,55 m ou 2,55 m). A rota contorna máquinas, o lugar do Pingo e outros trajetos. Nesta versão, duas linhas não podem ocupar a mesma casa, mesmo em alturas diferentes.

### Durante a produção

**E** ou **Espaço** pausa e retoma. **F** chama o Pingo, **Tab** oculta o painel e **R** recomeça. Em primeira pessoa, use **WASD**, clique para olhar e aperte **Esc** para soltar o mouse. **C** volta à vista de cima. **B** encerra a rodada para editar, mantendo a montagem. A próxima produção começa do zero.

A V6 reabre a última montagem iniciada. O histórico em `user://montagens/V6` guarda posições, transportes, alturas e desvios. Rascunhos e o progresso da rodada ficam fora do histórico.

## Versões anteriores · Lanche do Pingo

Use as teclas **1 a 8** para comparar os modos. Para executar o código arquivado de cada marco, consulte [Versões para comparação](versoes/README.md).

![Na V5, o depósito já foi girado e o jogador escolhe onde pôr o alimentador](docs/varanda-maquinas.png)

A **V5** abre em primeira pessoa. Na primeira partida, você escolhe onde instalar um depósito de maçãs e um alimentador na grade de 8 × 7 casas da varanda e do gramado.

1. **Depósito.** Aponte para o chão ou use as setas. **R** gira a saída amarela em 90°. Clique no ponto desejado ou pressione **E** para confirmar.
2. **Alimentador.** Escolha o lugar da tigela. O espaço amarelo atrás dela fica para o Pingo. Vermelho indica que falta espaço. **Z** volta ao depósito.
3. **[Tubos](docs/varanda-conexoes.png).** Clique nos sinais **+** verdes a partir da saída. Use **Q** e **R** para escolher a altura de cada trecho. A descida até a tigela é automática. Quando conectar, pressione **E** para salvar e alimentar o Pingo com três maçãs.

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

Na V3 e na V4, a saída do depósito e a tigela são fixas. Na V5, o depósito ocupa uma casa e a saída ocupa uma casa vizinha. A mesma coluna não pode ser ocupada duas vezes, mesmo em níveis diferentes. A coluna do Pingo fica reservada.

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
| F | Chamar o Pingo para a tigela |
| G | Na V1, alternar entre vidro, madeira e vão aberto |
| Tab | Ocultar ou mostrar o painel |
| R | Reiniciar a rodada e a câmera, mantendo a versão e o piso escolhidos |

A tigela aceita uma maçã por vez. Na V2 e na V3, contorne os tubos para caminhar até o outro lado. Na V1, a cobertura é apenas visual e o jogador pode andar sobre o vão. O nome Pingo e a meta de três maçãs são provisórios.

## Onde paramos

**Direção da V8.** A casa é o ponto de observação das duas linhas do quintal. A automação continua sendo a mecânica principal. Ao montar o sistema, o jogador pode escolher um trajeto que deixe a fazenda bonita de observar e facilite acompanhar cada entrega.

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

**Próximo experimento · Devlog 01.** Na V2, use **Tab** para tirar o painel e **R** para voltar à câmera inicial. Grave uma entrega com **E**. Troque de versão com **V**, reinicie e grave a mesma entrega. Em qual delas dá para acompanhar a fruta e ver o Pingo sem mover a câmera? Na V1, use **G** para comparar as três coberturas do roteiro original.

## Código e testes

Na V8, [CasaRural.cs](game/CasaRural.cs) constrói a casa e limita a caminhada junto às paredes. A área reservada na grade fica em `Rede.AreaCasa`. [Fluxo.cs](game/Fluxo.cs) separa as reservas de comida e água na tigela. No exemplo, os testes registraram 13 refeições em 120 segundos simulados a 15, 60 e 144 FPS, sem perda ou duplicação de água.

Na V7, [Rede.cs](game/Rede.cs) representa cada máquina como um vértice e cada conexão como uma aresta direcionada. A busca em largura traça os caminhos pela grade. O fluxo máximo calcula o potencial da montagem. [Fluxo.cs](game/Fluxo.cs) simula os estoques, as reservas e o rodízio entre destinos em passos de 1/30 s. [PainelRede.cs](game/PainelRede.cs) trata os comandos e [CenarioRede.cs](game/CenarioRede.cs) apresenta o resultado em 3D.

Na V6, [Linha.cs](game/Linha.cs) separa a planta da simulação. A busca em largura percorre casas vizinhas para encontrar uma rota. [PainelLinha.cs](game/PainelLinha.cs) converte o clique na tela em uma casa, valida a operação e mantém o histórico de edição. [Fazenda.cs](game/Fazenda.cs) posiciona os modelos. [Transporte.cs](game/Transporte.cs) usa uma curva do Godot para guiar cada carga.

Os testes da V6 contam maçãs em trânsito, em estoque, em preparo e já transformadas, quadro a quadro a 15, 60 e 144 FPS. Também verificam ocupação da grade, desvios e gravação da planta.

Na V5, [PainelMaquinas.cs](game/PainelMaquinas.cs) projeta o cursor no chão e escolhe a casa mais próxima. O tipo `Instalacao` define a saída, o destino e o espaço do Pingo.

Para entender a montagem, comece por [Montagem.cs](game/Montagem.cs). A regra de encaixe depende somente dos pontos da grade. [CaminhoTubo.cs](game/CaminhoTubo.cs) converte esses pontos em retas e curvas de 90 graus no mundo 3D. A distância de cada trecho determina quanto tempo a fruta leva para percorrê-lo.

Para entender a alimentação, comece por [Lanche.cs](game/Lanche.cs). A cada quadro, [Varanda.cs](game/Varanda.cs) passa o tempo decorrido a `Avancar`. [Alimentador.cs](game/Alimentador.cs) aplica o resultado ao percurso escolhido. [Tubo.cs](game/Tubo.cs) usa a mesma curva para construir o vidro e guiar as maçãs. [Esteira.cs](game/Esteira.cs) mantém o caminho sob o piso. [Pingo.cs](game/Pingo.cs) anima o pet em todas as versões.

Na raiz do projeto, rode `.tools/dotnet/dotnet run --project testes` para testar as regras sem abrir o Godot. O teste cobre também as posições das máquinas, a rotação da saída, as alturas e a recuperação das montagens. Ele simula passos de tempo de 15, 30, 60, 120 e 144 FPS e verifica se três maçãs chegam e são consumidas sem perdas ou duplicação. Também verifica os encaixes inválidos, desfazer e refazer, a velocidade em percursos mais longos e a pausa do motor durante o transporte e a entrega.

Em outra máquina, instale Godot 4.8 .NET e SDK .NET 10 seguindo o [roteiro de ambiente](docs/devlogs/devlog-01.md). Importe [game/project.godot](game/project.godot) no editor, compile e execute com F5. A pasta de ferramentas local não acompanha o repositório.

## Guia de leitura

- [Visão do jogo](docs/visao-do-jogo.md) — decisões, referências, prioridades e perguntas abertas.
- [Ambiente e roteiro do Devlog 01](docs/devlogs/devlog-01.md) — preparação, exercício e tomadas.
- [Orientações de mentoria](AGENTS.md) — o desenvolvedor programa e o Codex ajuda com arquitetura, aprendizado e revisão.

## Referências visuais

As imagens de estudo ficam em `docs/referencias/` apenas na máquina de desenvolvimento.

| Imagem | O que observar |
| --- | --- |
| Pets em um espaço compartilhado | Como cor e comportamento diferenciam criaturas de uma mesma espécie. |
| Estrutura de vidro | Como seguir o caminho de um recurso enquanto o mecanismo está fechado. |
| Oficina integrada à construção | Como combinar produção, paisagismo e arquitetura rural. |

As ilustrações originais do jogo ficam em [docs/concept-arts/](docs/concept-arts/README.md), com a direção de arte atual (v2) e a anterior (v1).
