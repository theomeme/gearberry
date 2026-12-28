# Validação e desempenho

[System Design](system-design.md) · [Travessia V0.14](../desempenho-v0.14.md) · [Relatório gráfico V0.12 × V0.13](../desempenho-v0.13.md)

Escolha a verificação pelo risco da mudança. Rode os comandos na raiz, um por vez. O lançador usa as ferramentas locais quando disponíveis. Se o SDK estiver no PATH, o primeiro comando também funciona com `dotnet` no lugar de `.tools/dotnet/dotnet`.

## Regras e integração

```sh
.tools/dotnet/dotnet run --project testes/Testes.csproj
./Jogar.command --headless --script "$PWD/testes/solar.gd" --fixed-fps 10 -- "$(mktemp -d)" campanha
./Jogar.command --headless --script "$PWD/testes/solar.gd" --fixed-fps 20 -- "$(mktemp -d)" porta
```

| Risco | Critério de aceitação | Resultado na revisão da V0.14 |
| --- | --- | --- |
| Regras quebradas | [Testes C#](../../testes/Program.cs) terminam sem falha de asserção | Passaram até Festa dos Mochis |
| Rede interrompida ao trocar de modo | [Campanha](../../testes/solar.gd) retoma gravação sem Passeio, produz durante o passeio e conclui 10 pedidos | Campanha OK com 13 máquinas |
| Perda de posição ou de produção | Caso porta vai até os Mochis sem atalho, salva, retoma e volta com mais água entregue | Porta OK, de 2 para 4 entregas |

Confira o código de saída e as mensagens finais. Os testes de integração usam diretórios temporários. Na revisão, o macOS restringiu a escrita do log do Godot e a consulta de certificados no ambiente isolado. Os dois cenários concluíram com sucesso. O tempo simulado com `--fixed-fps` serve para reproduzir a lógica.

## Percurso com capturas

O [roteiro](../../testes/roteiro.gd) abre o jogo, simula teclado e mouse e salva capturas. O percurso é um texto com passos separados por `;`. Ele usa uma gravação temporária e termina com código 1 se algum passo falhar.

```sh
./Jogar.command --script "$PWD/testes/roteiro.gd" -- "$PWD/.tools/roteiro" "foto:menu;clicar:Explorar fazenda;foto:entrada;olhar:200:0;olhar:-200:0;andar:W:2:5;foto:fazenda;andar:W:3:8;camera:Casa/Exterior/Olhar;foto:casa;tecla:6;foto:mochis"
./Jogar.command --headless --script "$PWD/testes/roteiro.gd" --fixed-fps 60 -- "$(mktemp -d)" "clicar:Explorar fazenda;andar:W:8:20;tecla:8;andar:D:4:2;parado:D:1"
```

O primeiro comando abre uma janela e prende o cursor durante o passeio. O segundo confere uma colisão sem janela. Sem janela, `foto` não salva imagem e `olhar` não confere o giro.

| Passo | Efeito |
| --- | --- |
| `clicar:Texto` | Clica no botão visível com esse texto |
| `tecla:Tab` | Pressiona e solta uma tecla |
| `andar:W+Shift:2:5` | Segura as teclas por 2 s. O último valor, opcional, é a distância mínima em metros |
| `parado:W:1` | Segura a tecla por 1 s e falha se o jogador andar mais de 0,1 m |
| `olhar:200:0` | Move o mouse em pixels e falha se a câmera não girar |
| `camera:Casa/Exterior/Olhar` | Confere a câmera ativa pelo fim do caminho do nó |
| `esperar:1` | Aguarda em segundos |
| `foto:nome` | Salva `NN-nome.png` na pasta indicada |

Escolha o percurso pela mudança:

- **Toda mudança.** Rode os três comandos de regras e integração.
- **Movimento ou colisão.** Percorra o trecho alterado com `andar` e inclua um obstáculo com `parado`.
- **Móvel, parede ou construção.** Rode [cenario.gd](../../testes/cenario.gd) com janela. Ele atravessa a varanda e mede, em metros quadrados, a parede invisível e o trecho em que se atravessa um objeto. A parte `construcoes` repete a medida em volta do galpão, do campo, do silo e das torres. Desde a V0.32, a parte `colisao` também mede o pátio da feira. Desde a V0.33, a parte `enfeites` caminha até a loja e mede as oito peças.
- **Galpão, campo, torre, moinho ou mesa.** Rode os três casos de [construcoes.gd](../../testes/construcoes.gd).
- **Feira, porteira ou pátio.** Rode o caso `feira` de [feira.gd](../../testes/feira.gd). Ele traça uma esteira até a porteira com o mouse e falha se algo bloquear a entrada.
- **Lago, terreno da margem ou altura da câmera.** Rode o caso `lago` do mesmo roteiro.
- **Loja, enfeites ou outra página de obras.** Rode os quatro casos de [loja.gd](../../testes/loja.gd): `compra`, `enfeites`, `esteiras` e `chuva`.
- **Som, comando novo ou máquina nova.** Rode [som.gd](../../testes/som.gd) sem o nome de um caso. Ele falha se um comando ficar mudo, se responder com outro som ou se um arquivo nunca for usado.
- **Visual.** Faça as mesmas capturas antes e depois, em pastas separadas, abra as imagens e compare. Código de saída 0 não avalia a aparência.
- **Desempenho.** Siga a seção abaixo, sem outros testes em paralelo.
- **Fim de uma versão.** Troque `versao` em [project.godot](../../game/project.godot). O menu, os títulos das janelas e o painel F3 leem dali desde a V0.32.

A distância é medida em linha reta entre as posições da câmera. Na V0.14, a câmera permanece a mesma na soleira. Desde a V0.29, a segunda rota atravessa a casa até o quintal, volta à varanda e para no canto do guarda-corpo. O roteiro não avalia som nem sensação de controle.

## Imagem e fluidez

1. Escolha **Explorar fazenda**. Compare **7** na casa, **6** nos Mochis e **1** na entrada como controle. Abra **F3** e espere 120 quadros em cada posição. O [painel](../../game/Desempenho.gd) mede intervalos entre quadros desenhados e consulta os monitores do Godot.
2. Para registrar números, siga os [comandos do relatório](../desempenho-v0.13.md#repetir) com janela visível e sem taxa fixa. O [teste](../../testes/desempenho.gd) aquece por 35 quadros e amostra 120 intervalos com o painel fechado. Mantenha máquina, resolução, versão da engine e câmera comparáveis. Deixe a janela do jogo descoberta. O macOS não desenha uma janela coberta por outra, e cada quadro parece levar 1,5 s. Desde a V0.29, o teste encerra com um aviso nesse caso.
3. Compare a média e o P95 em milissegundos. P95 indica o tempo dentro do qual terminaram 95% dos quadros. Investigue picos mesmo quando a média melhora. Use chamadas de desenho, primitivas e memória como pistas. Se a diferença for pequena, repita as execuções antes de decidir.

**Evidência anterior.** No M1 a 1280 × 720, o P95 caiu de 45,33 para 18,49 ms na casa e de 47,33 para 19,77 ms nos Mochis. A média da entrada ficou em 16,67 ms. A referência de 60 FPS equivale a 16,67 ms por quadro. Ainda houve quadros acima disso. As medições são de uma execução por versão, com câmera parada.

## Experiência do jogador

**Playtest proposto.** Comece na entrada, sem indicar teclas de câmera. Peça à pessoa para encontrar a área de construção, levar água ao abrigo, visitar os Mochis e voltar. Anote onde hesitou, se precisou de ajuda e como percebeu a entrega. Se a pessoa completar a rota sem relacionar a bomba ao bebedouro, reveja o retorno visual da entrega. Registre a observação em [playtests](../playtests).

**Próxima medição sugerida.** Repita o trajeto com a porta abrindo e uma rede em atividade. Separe os resultados em movimento dos obtidos em vistas fixas. Para o devlog, grave a mesma vista com F3 nas duas versões e depois mostre a reação do Mochi.

## Registro mínimo por experimento

Anote versão de referência e candidata, hipótese, critério de aceitação, ambiente, comando ou rota, resultado observado, limitações e decisão. Marque explicitamente o que ficou sem teste. Um resultado inconclusivo pede outra medição antes de atribuir uma causa.

## V0.15 · Da bomba à primeira colheita

Na V0.14, o poço e a estufa do mapa eram decorativos. A V0.15 exige que a primeira venda aconteça sem instalar máquinas na grade. No Mac M1 com Godot 4.8 .NET, estes dois cenários passaram em modo sem janela.

```sh
./Jogar.command --headless --script "$PWD/testes/solar.gd" --fixed-fps 20 -- "$(mktemp -d)" caminho
./Jogar.command --headless --script "$PWD/testes/solar.gd" --fixed-fps 20 -- "$(mktemp -d)" horta
```

- **caminho** caminhou do portão ao poço, montou o kit, atravessou a faixa junto à cerca e entrou na estufa sem atalhos. A gravação registrou uma colheita e saldo acima de 45.
- **horta** verificou a ordem de instalação, a água em trânsito, as gotas, o coletor, a pausa, a retomada e o bloqueio sem destino. Ao final, na casa, havia três colheitas e 48 créditos.
- **Domínio C#** verificou nove lotes em 100 segundos a 5, 15, 60 e 144 FPS simulados, tanque cheio, chuva, venda, entrega à cozinha, retomada e validação de dados. O tempo de quadro inteiro agora alimenta a simulação, inclusive abaixo de 10 FPS.
- **Regressão** passou nos dez pedidos da campanha, nos testes da porta e nos de interiores, menu, passeio, cozinha, banco, janela e Mochis.

Para capturar imagens, remova `--headless` no cenário horta e indique uma pasta para as fotos. A taxa fixa serve à validação funcional. O desempenho gráfico da linha ativa e a facilidade de encontrá-la para quem joga pela primeira vez ainda precisam de avaliação.

### Cursor da V0.15

O [teste de menus](../../testes/menus.gd) reproduziu a captura indevida ao abrir o menu inicial. A restauração da partida agora ocorre ao começar ou retomar o jogo. No Mac M1, o teste com janela passou com o cursor livre no menu, na pausa e na grade, inclusive após retomar a construção, e capturado no passeio. Para repetir, execute `./Jogar.command --versao V0.15 --script "$PWD/testes/menus.gd" --fixed-fps 15`.

## V0.16 · Estoque e entregas

Na V0.15, o coletor precisava de uma máquina livre desde o primeiro envio. O critério da V0.16 é armazenar 12 brotos, bloquear o 13º sem perda e retomar até produzir ração e brinquedo. A campanha deve continuar funcionando sem o celeiro.

```sh
dotnet run --project testes/Testes.csproj
./Jogar.command --headless --fixed-fps 20 --script "$PWD/testes/solar.gd" -- /tmp/gear16 celeiro
./Jogar.command --fixed-fps 20 --script "$PWD/testes/solar.gd" -- /tmp/gear16-fotos celeiro
```

- **Domínio** — Testes em C# a 5, 15, 60 e 144 FPS simulados confirmaram o limite, a retomada e o balanço. Também foram verificados o desempate por carga, a alternância após gravação, entradas cheias, máquinas desligadas, estoque inválido e JSON sem o campo Celeiro.
- **Godot 4.8 .NET no Mac M1** — A campanha completou os dez pedidos. Passaram os roteiros de menu, passeio, horta, porta e caminho a pé. O teste do celeiro usa uma pasta temporária, pausa a distribuição, salva o [estoque cheio](../v0.16-estoque.png), retoma a [saída](../v0.16-envio.png) e instala a oficina depois da cozinha. Com janela e Metal, dos 39 brotos enviados, [32 chegaram à cozinha, seis à oficina e um ficou no celeiro](../v0.16-entregas.png). O abrigo recebeu 15 rações e um brinquedo.
- **Limites** — A taxa fixa controla o tempo simulado. As capturas permitem inspecionar a interface e as caixas. Não houve medição de FPS real, teste com jogadores ou avaliação de equilíbrio de longo prazo.

## V0.17 · Torre e interação

A referência é a V0.16, em que E na estufa sem poço deixava a montagem parada sem explicar o comando. Critérios de aceitação incluem explicar o requisito, acessar o terminal a pé, preservar a seleção manual durante sobreposições automáticas e manter o balanço da colheita.

```sh
dotnet run --project testes/Testes.csproj
./Jogar.command --fixed-fps 20 --script "$PWD/testes/solar.gd" -- /tmp/gear17 torre
./Jogar.command --headless --fixed-fps 60 --script "$PWD/testes/roteiro.gd" -- /tmp/gear17 "clicar:Explorar fazenda;andar:W:1:3;andar:A:3.86:12;andar:W:2.42:7;tecla:E;parado:W:0.4;tecla:E;andar:W:0.35:0.8"
```

- **Domínio** — Vendas e gravação passaram a 5, 15, 60 e 144 FPS simulados. Os testes também cobriram prioridade inválida, ausência do campo Central, expiração da meta, pausa com bateria baixa, retomada e preservação do interruptor manual.
- **Godot 4.8 .NET no Mac M1** — O percurso sem atalhos alcançou a frente do moinho em X −12,51 e Z 0,55. O personagem parou com o painel aberto e voltou a andar ao fechar. A campanha, os menus, a horta, o celeiro e o percurso até os Mochis passaram. A execução isolada sem janela emitiu avisos de acesso aos logs e certificados do macOS.
- **Com janela e Metal** — O roteiro verificou a dica antes de montar o poço, o cursor, a gravação e o retorno ao painel. O [monitor](../v0.17-monitor.png) mostrou a bomba com saída cheia. Com as três regras habilitadas e sem consumidores, a torre registrou três vendas excedentes com 12 brotos armazenados. O teste usou uma pasta temporária.
- **Limites** — O tempo fixo valida a simulação. Ainda faltam medição gráfica em tempo real e observação de jogadores descobrindo o terminal.

## V0.18 · Cultivo e logística

A V0.17 tinha uma estufa rural. Critérios para a V0.18 incluem comprar 199 módulos com renda do jogo, conservar brotos em trânsito ao salvar e retomar, entregar ração no abrigo e medir a mesma vista com 1 e 200 estufas.

```sh
dotnet run --project testes/Testes.csproj
./Jogar.command --fixed-fps 20 --script "$PWD/testes/solar.gd" -- /tmp/gear18 linha
./Jogar.command --script "$PWD/testes/solar.gd" -- /tmp/gear18 escala
```

- **Domínio** — Começando com 45 créditos e reinvestindo vendas a cada 10 s, o teste chegou a 200 estufas em 978 s simulados. O teste inclui uma pausa individual. Uma execução de 600 s simulados com a ala cheia e venda de excedentes levou 28,3 ms em C# sem renderização. Os casos a 5, 15, 60 e 144 FPS verificaram o instante da primeira chegada e as reservas. Foram verificados os modos proporcional, exclusivo e inteligente.
- **Godot 4.8 .NET no Mac M1** — O teste linha usa saldo artificial em pasta temporária para montar a ala rapidamente. Na execução com janela, salvou 11 cargas em trânsito, recuperou as mesmas cargas, encheu o celeiro com 12 unidades e produziu ração com a cozinha da grade. Passaram também a campanha, menus, interiores, passeio, Mochis, horta, porta, caminho, celeiro e torre. As execuções sem janela no ambiente restrito emitiram avisos de logs e certificados do macOS.
- **Medição gráfica** — Metal, Forward+, 1280 × 720, vista J parada, 60 quadros de aquecimento e 180 amostras por configuração. A medição usa o intervalo entre sinais de fim de desenho, sem taxa fixa. A ala recebeu saldo temporário. A grade estava sem consumidores.

| Estufas | Tempo médio | P95 | Chamadas de desenho médias |
| --- | --- | --- | --- |
| 1 | 10,01 ms | 10,228 ms | 62 |
| 200 | 10,00 ms | 10,213 ms | 102 |

A pequena diferença de tempo não permite concluir que a expansão seja gratuita. Há mais chamadas de desenho. Falta medir com muitos consumidores na grade, em movimento e em outras máquinas. Ainda não houve observação de jogadores sobre ritmo e preço.

## V0.19 · Coleta e construção

Referência V0.18, com expansão de 20 créditos. Critério da [decisão de materiais](../adr/010-materiais.md) na V0.19 — uma árvore e uma rocha devem permitir construir a bancada e a segunda estufa, mantendo 45 créditos e conservando o inventário ao salvar.

- macOS, Apple M1, Godot 4.8 .NET e .NET 10. A suíte de [regras](../../testes/Program.cs) confirmou reposição em 30 s simulados, recusa do lote sem débito parcial, retomada e leitura de JSON sem Bolsa. O cenário de escala com materiais preparados manteve 200 estufas e 12.000 vendas de excedentes durante 600 s simulados.
- [Percurso automatizado](../../testes/solar.gd) no modo coleta em janela com Metal, Forward+ e passo fixo de 20 quadros por segundo. A partir da entrada, andar até pedra e árvore, tentar repetir a coleta de pedra, construir a bancada, serrar, salvar, continuar, montar kit, ampliar e visitar. Resultado de 2 estufas, 45 créditos e 0 tábuas e pedras. [Bancada](../v0.19-clareira.png), [receita](../v0.19-receita.png) e [estufa](../v0.19-segunda.png).
- Regressão sem janela passou nos percursos de interiores, menus, passeio, cozinha, banco, janela, Mochis, campanha solar, roteiro, horta, porta, caminho, celeiro, torre, linha e coleta. Em linha, a partida preservou 10 cargas em trânsito e o celeiro recebeu 12 lotes.
- A cópia arquivada passou com `./Jogar.command --versao V0.19 --headless --max-fps 30 --quit-after 1600 --script "$PWD/testes/solar.gd" -- /tmp/gb19zip coleta`. Com `--fixed-fps 20` no lugar do limite em tempo real, o percurso passou com aviso ao sair sobre um AudioStreamWAV e oito reproduções WAV. O aviso não apareceu na execução em tempo real nem na captura em janela.

O passo fixo não mede desempenho gráfico. Faltam medir FPS, observar jogadores encontrando a clareira e avaliar o esforço de coleta manual em escala. Para o devlog, gravar a compra em G da V0.18 e depois o saldo antes e depois de usar a bancada da V0.19.

## V0.20 · Extração automática

Referência V0.19. O [ADR 011](../adr/011-extracao.md) exige construir a segunda estufa sem repetir a coleta depois de instalar os postos.

- macOS em Apple M1, Godot 4.8 .NET e .NET 10. [Testes de regras](../../testes/Program.cs) a 5, 15, 60 e 144 quadros simulados por segundo passaram. Após 6 s, pausar a pedreira, salvar e avançar 12 s deu 4 tábuas, nenhuma pedra e 6 s acumulados na pedreira. Retomar por 6 s e ampliar deixou 4 tábuas e nenhuma pedra. A leitura de uma gravação sem os campos dos postos preservou os materiais.
- [Percurso automatizado](../../testes/solar.gd) em janela com Metal e Forward+. Coletar uma vez em cada fonte, construir a bancada, serrar, instalar ambos os postos e confirmar saldos zerados. Pausar a pedreira pelo inventário, salvar e retomar. Montar o kit, caminhar até a pedreira e religar com E. O estoque alcançou 4 tábuas e 3 pedras. A bancada instalou a segunda estufa e consumiu o lote. [Máquinas](../v0.20-extracao.png) e [controle](../v0.20-controle.png).
- A cópia passou com `./Jogar.command --versao V0.20 --headless --quit-after 1500 --script "$PWD/testes/solar.gd" --fixed-fps 20 -- /tmp/gb20zip extracao`. Regressões sem janela incluíram coleta manual, interiores, campanha, percurso a pé, torre, celeiro e linha de 200 estufas com estoque preparado. Oito diagramas renderizados e links locais verificados.

O teste com passo fixo não mede FPS gráfico. O ritmo de expansão ainda precisa de observação com jogadores. Para o devlog, comparar o inventário parado na V0.19 com o primeiro lote entrando na V0.20.

## V0.21 · Foco e HUD

Referência V0.20, com interação por proximidade. O [ADR 012](../adr/012-foco.md) propõe selecionar pela câmera, confirmar o efeito de E no cartão e preservar o passeio durante a pausa de produção.

- macOS, Apple M1, Godot 4.8 .NET, .NET 10. O [teste hud](../../testes/solar.gd) passou em janela de 1280 × 720 com Metal e Forward+ e na cópia arquivada com `./Jogar.command --versao V0.21 --headless --quit-after 1100 --script "$PWD/testes/solar.gd" --fixed-fps 20 -- /tmp/gb21zip hud`.
- Entre rocha e bancada, a rotação mudou o alvo sem deslocar o personagem. E abriu a bancada. De costas para o poço, com a produção pausada, E preservou a primeira etapa. De frente, o cartão acompanhou a instalação da bomba, do painel e do tubo. O HUD desapareceu ao abrir torre, inventário e grade e respondeu a Tab. Capturas conferidas no [poço](../v0.21-poco.png), [de costas](../v0.21-costas.png) e na [estufa](../v0.21-estufa.png).
- A suíte C# e os roteiros sem janela passaram, incluindo interiores, campanha solar, coleta, extração, caminhada até a estufa, celeiro, torre e logística com 200 estufas e estoque preparado. Nove diagramas Mermaid renderizados.

O passo fixo não mede FPS. A projeção não testa obstrução por todas as malhas. Ainda falta observar a descoberta dos comandos por jogadores e medir o impacto gráfico em escala. Para o devlog, gravar a mesma volta de câmera junto ao poço nas duas versões, com o personagem parado.

## V0.22 · Posicionamento e escala

A V0.21 usava módulos menores em fileiras fixas. O [ADR 013](../adr/013-posicionamento.md) exige reconhecer a estrutura principal, escolher e salvar duas orientações, impedir cobrança em caso de conflito e preservar a produção.

- Ambiente de validação em macOS, Apple M1, Godot 4.8 .NET, SDK .NET 10. A [suíte de domínio](../../testes/Program.cs) passou com poses fora do limite, giros inválidos, conflito, débito por unidade, migração e 200 estufas.
- O [roteiro linha](../../testes/solar.gd) passou em janela e sem janela. Foram testados cancelamento por Esc e botão direito, alternância de encaixe, volta completa, posições a 90° e 180°, recusa de sobreposição e cobrança exata. A armação e o vidro foram comparados pelas referências de malha, material e número de peças. Após salvar e retomar foi possível caminhar pela porta girada e pausar apenas esse módulo. Capturas da [prévia](../v0.22-girada.png), [colisão](../v0.22-ocupado.png) e [interior](../v0.22-dentro-extra.png).
- Uma gravação de teste com 199 módulos sem coordenadas exercitou a migração. A primeira execução revelou que J podia desembarcar na estufa vizinha. Após testar o trajeto desde a porta, a visita e a pausa do último módulo passaram, assim como a entrega de 12 brotos e a conservação de cargas. Também passaram os testes de coleta normal e automática, HUD, caminhada, interiores, torre, celeiro e campanha.

### Medição gráfica

Rodar `./Jogar.command --script "$PWD/testes/solar.gd" -- /tmp/gb22 escala` com a janela ativa. Metal, Forward+, 1280 × 720, mesma câmera voltada para oeste, grade sem consumidores, 60 quadros de aquecimento e 180 intervalos entre desenhos por caso. Uma execução sem taxa fixa.

| Estufas | Média por quadro | P95 | Chamadas médias |
| --- | --- | --- | --- |
| 1 | 10,06 ms | 10,221 ms | 51 |
| 200 | 12,33 ms | 13,288 ms | 127 |

O cenário de escala usa uma gravação preparada e câmera parada. Não mede o custo durante a caminhada nem o tempo para construir 199 estufas manualmente. A posição e a geometria diferem da medição da V0.18. Falta observar jogadores usando os controles. Para o devlog, comparar a expansão automática da V0.21 com a escolha da porta, a confirmação e a entrada em primeira pessoa.

A cópia arquivada passou com `./Jogar.command --versao V0.22 --headless --quit-after 5000 --script "$PWD/testes/solar.gd" --fixed-fps 20 -- /tmp/gb22zip linha`. O roteiro confirmou sete cargas salvas e 12 entregas. Os dez diagramas Mermaid foram renderizados e os links relativos foram conferidos.

## V0.23 · Ramais do poço

**Referência e critério** — A V0.22 ligava todas as estufas automaticamente. A V0.23 deve permitir irrigar duas pelo mesmo tronco, interromper apenas uma e conservar o traçado na retomada.

**Ambiente** — macOS, Apple M1, Godot 4.8 .NET, .NET 10. Execute na raiz com o SDK do projeto.

```sh
.tools/dotnet/dotnet run --project testes/Testes.csproj
./Jogar.command --headless --quit-after 5000 --script "$PWD/testes/solar.gd" --fixed-fps 20 -- /tmp/gear23 tubos
./Jogar.command --headless --quit-after 5000 --script "$PWD/testes/solar.gd" --fixed-fps 20 -- /tmp/gear23 linha
```

**Resultados** — A simulação passou com passos de 5, 15, 60 e 144 quadros por segundo, inclusive com circuito redundante e rede vazia salva. O Godot confirmou o ramal de uma estufa girada, irrigação simultânea, retomada, desfazer e corte isolado. A partida antiga simulada com 200 estufas preservou sete cargas e registrou 12 entregas. Também passaram interiores, menus, passeio, cozinha, banco, janela, Mochis, campanha solar, roteiro, horta, porta, caminho a pé, celeiro, torre, coleta, extração e HUD.

**Inspeção visual** — Com janela a 1280 × 720, Metal Forward+, o cenário `tubos` mostrou [duas conexões](../v0.23-ramais.png), [pulsos no terreno](../v0.23-campo.png) e [uma entrada isolada](../v0.23-corte.png). O ritmo fixo controla o relógio do teste. Faltam medir FPS com o mapa denso aberto e observar se jogadores descobrem os ramais sem ajuda.

A cópia arquivada passou com `./Jogar.command --versao V0.23 --headless --quit-after 3000 --script "$PWD/testes/solar.gd" --fixed-fps 20 -- /tmp/gb23zip tubos`. Os dez diagramas Mermaid foram renderizados e a verificação de 617 links relativos não encontrou arquivos ausentes.

## V0.24 · Coleta editável e tanque de cada estufa

**Referência e critério** — Partir da V0.23, manter a entrega das estufas ainda conectadas e recuperar exatamente uma caixa por reserva interrompida. O tanque da estufa girada deve acompanhar o estoque local.

**Ambiente e reprodução** — macOS em Apple M1, Godot 4.8 .NET e .NET 10. Para capturar imagens, omitir `--headless` e usar uma pasta de saída própria.

```sh
.tools/dotnet/dotnet run --project testes/Testes.csproj
./Jogar.command --headless --quit-after 5000 --script "$PWD/testes/solar.gd" --fixed-fps 20 -- /tmp/gear24 esteiras
./Jogar.command --headless --quit-after 5000 --script "$PWD/testes/solar.gd" --fixed-fps 20 -- /tmp/gear24 linha
```

**Resultados** — Os testes de domínio passaram em 5, 15, 60 e 144 passos de entrada por segundo. O roteiro [esteiras](../../testes/solar.gd) ligou duas saídas em 64 metros com um distribuidor, pausou o cultivo após dois embarques e cortou quatro metros. Uma caixa chegou e outra acumulou sete segundos de espera. Após salvar, reabrir e religar, o saldo foi de duas caixas no celeiro e nenhuma em trânsito. A migração simulada com 200 estufas manteve sete cargas ao salvar e completou 12 entregas. Passaram os roteiros de interiores, menus, passeio, cozinha, banco, janela, Mochis, campanha solar, percurso, horta, porta, caminhada, celeiro, torre, linha, coleta, extração, HUD e tubos.

**Verificação gráfica** — Em 1280 × 720, Metal Forward+, conferir [rede](../v0.24-esteiras.png), [corte](../v0.24-interrupcao.png), [transporte](../v0.24-transporte.png) e [tanque](../v0.24-tanque.png). Com a água em 3/3, o teste gráfico também verificou a altura da malha de água. O teste sem janela verifica a reserva e a contagem de instâncias. A taxa fixa dirige a simulação. Faltam medir FPS em redes densas e observar se jogadores reconhecem uma interrupção sem instruções.

Em uma execução gráfica, o Godot registrou referências C# pendentes ao sair após os testes. O roteiro passou a aguardar 400 ms depois de liberar a cena também com janela. A repetição terminou sem mensagens de erro. A cópia arquivada passou com `./Jogar.command --versao V0.24 --headless --quit-after 5000 --script "$PWD/testes/solar.gd" --fixed-fps 20 -- /tmp/gb24zip esteiras`. Os dez diagramas foram renderizados e a verificação dos links relativos encontrou todos os arquivos.

## V0.25 · Fila física e esteiras animadas

**Referência e critério** — Partir da V0.24, encher o celeiro, formar uma fila a partir da doca e liberar uma vaga sem perder nem duplicar brotos. O tempo de quadro com 200 estufas deve permanecer próximo ao da referência.

**Ambiente e reprodução** — macOS em Apple M1, Godot 4.8 .NET e .NET 10. Para capturar imagens, omitir `--headless` e usar uma pasta de saída própria.

```sh
.tools/dotnet/dotnet run --project testes/Testes.csproj
./Jogar.command --headless --quit-after 6000 --script "$PWD/testes/solar.gd" --fixed-fps 20 -- /tmp/gear25 esteiras
./Jogar.command --script "$PWD/testes/solar.gd" -- /tmp/gear25 escala
```

**Testes automatizados** — Em 5, 15, 60 e 144 passos por segundo, rotas curta e longa mantiveram 4 m/s. Dois ramais convergentes encheram o celeiro, com ocupação exclusiva e saldo conferidos a cada quadro. A fila voltou a andar ao ligar uma cozinha e sobreviveu à gravação. Uma partida sem posições, como na V0.24, manteve todas as caixas. O roteiro `esteiras` formou 14 caixas em posições distintas com o celeiro em 12/12 e confirmou que a faixa anda, para na pausa e reabre igual. O giro dos distribuidores só é conferido com janela.

**Regressão** — Sem janela a 20 FPS passaram linha, celeiro, torre, horta, porta, caminho, coleta, extração, tubos, esteiras, HUD, passeio, cozinha, banco, janela, jardim, travessia e paleta. A campanha passou a 10 FPS. Os roteiros `interiores` e `menus` contam quadros e passaram a 10 FPS, e `mochis` a 14 e 16. Em 20 FPS os três falham, na V0.24 e na V0.25 com os mesmos erros. Convém trocar a contagem de quadros por tempo.

**Medição gráfica** — Cenário `escala` a 1280 × 720, Metal Forward+, 180 quadros por amostra, duas execuções alternadas por versão. A amostra dura cerca de três segundos após a migração. Mede faixas e rotores, sem uma fila cheia.

| Versão | Estufas | Média | P95 | Chamadas |
| --- | --- | --- | --- | --- |
| V0.24 | 1 | 10,01 e 10,01 ms | 10,47 e 10,44 ms | 51 |
| V0.25 | 1 | 10,01 e 10,01 ms | 10,62 e 10,48 ms | 51 |
| V0.24 | 200 | 14,37 e 14,45 ms | 14,57 e 14,77 ms | 177 |
| V0.25 | 200 | 14,50 e 14,49 ms | 14,68 e 14,66 ms | 187 |

**Inspeção visual** — Conferir [transporte](../v0.25-transporte.png), [fila](../v0.25-fila.png) e [placa na doca](../v0.25-doca.png). A primeira captura mostrou a placa coberta pela esteira, e ela passou para o lado. Faltam medir FPS com 64 caixas visíveis e observar se jogadores reconhecem o gargalo sem abrir painéis.

A cópia arquivada passou com `./Jogar.command --versao V0.25 --headless --quit-after 6000 --script "$PWD/testes/solar.gd" --fixed-fps 20 -- /tmp/gb25zip esteiras`. Os onze diagramas Mermaid foram renderizados e os links relativos encontraram todos os arquivos.

## V0.26 · Mina e melhorias

**Referência e critério** — Partir da V0.25, produzir ferro e vidro no mesmo forno, gastar componentes em uma melhoria e preservar tudo ao salvar. Regressões e tempo de quadro devem permanecer próximos aos da referência.

**Ambiente e reprodução** — macOS em Apple M1, Godot 4.8 .NET e .NET 10. Para capturar imagens, omitir `--headless` e usar uma pasta de saída própria.

```sh
.tools/dotnet/dotnet run --project testes/Testes.csproj
./Jogar.command --headless --quit-after 6000 --script "$PWD/testes/solar.gd" --fixed-fps 20 -- /tmp/gear26 mina
```

**Testes automatizados** — Em 5, 15, 60 e 144 passos por segundo, passaram custos, falta de insumos sem débito, troca de receita, gravação no meio do ciclo, disputa pelos componentes, ritmo em dobro e migração de uma partida sem os campos novos. Em 20 segundos com três cozinhas, a saída do celeiro passou de 5 para pelo menos 10 brotos. O roteiro `mina` percorre painel, pátio, forno e melhorias. Ele reescreve o estoque da gravação para chegar às decisões, portanto não mede o tempo de uma partida real.

**Regressão** — Sem janela passaram os 23 roteiros, com `campanha`, `menus` e `interiores` a 10 FPS, `mochis` a 14 e os demais a 20.

**Encerramento** — A primeira versão da mina abortava após o fim do roteiro `extracao`, com erro de mutex, em 12 de 24 execuções. A V0.25 não falhou em 16. Sem a mina também não houve falha. Com o descarte explícito dos materiais ao sair da cena, foram 24 execuções sem falha.

**Medição gráfica** — Cenário `escala` a 1280 × 720, Metal Forward+, duas execuções alternadas. Com 200 estufas, a V0.25 levou 14,52 e 14,53 ms por quadro e a V0.26 levou 14,47 e 14,49 ms, com 187 chamadas nas duas. A câmera desse cenário olha para as estufas. Falta medir o pátio em produção.

**Inspeção visual** — Conferir [pátio vazio](../v0.26-patio.png), [mina](../v0.26-mina.png), [forno](../v0.26-forno.png) e [melhorias](../v0.26-melhorias.png). Falta observar jogadores e o tempo até o primeiro componente em uma partida nova.

A cópia arquivada passou com `./Jogar.command --versao V0.26 --headless --quit-after 6000 --script "$PWD/testes/solar.gd" --fixed-fps 20 -- /tmp/gb26zip mina`. Os doze diagramas Mermaid foram renderizados e os links relativos encontraram todos os arquivos.

## V0.27 · Indústria modular

**Referência e critério** — Partir da V0.26, montar a cadeia do minério ao componente apenas com esteiras, repetir um par de máquinas e ver a produção subir, sem perder nem duplicar materiais. Regressões, encerramento e tempo de quadro devem permanecer próximos aos da referência.

**Ambiente e reprodução** — macOS em Apple M1, Godot 4.8 .NET e .NET 10. Para capturar imagens, omitir `--headless` e usar uma pasta de saída própria.

```sh
.tools/dotnet/dotnet run --project testes/Testes.csproj
./Jogar.command --headless --quit-after 9000 --script "$PWD/testes/solar.gd" --fixed-fps 20 -- /tmp/gear27 mina
```

**Testes automatizados** — Em 5, 15, 60 e 144 passos por segundo, passaram posicionamento, sentido, preferência das máquinas, sobra na bancada, devolução ao cortar e desmontar, gravação e migração. Dobrar a perfuratriz e o forno rendeu pelo menos 1,8 vez mais ferro. Dobrar só a perfuratriz não aumentou os componentes. O roteiro `mina` posiciona quatro máquinas, abastece à mão, recusa um traçado bloqueado, desenha a linha, desfaz, produz um componente, melhora os motores, reabre a partida e desmonta. Ele reescreve o estoque da gravação, portanto não mede o tempo de uma partida real.

**Migração** — Uma partida gravada pela cópia arquivada da V0.26 abriu com as quatro máquinas, os motores e o estoque iguais. A linha criada na conversão continuou produzindo.

**Regressão** — Sem janela passaram os 23 roteiros, com `campanha`, `menus` e `interiores` a 10 FPS, `mochis` a 14 e os demais a 20.

**Encerramento** — O roteiro `jardim` deixou recursos presos ou abortou em 12 de 60 execuções, 4 delas com aborto. A V0.26 não falhou em 60. O coletor de lixo do C# podia começar durante o encerramento do Godot. Com a coleta concluída na saída da cena, foram 64 execuções de `jardim`, 24 de `extracao` e 8 de `mina` sem falha.

**Medição gráfica** — 1280 × 720, Metal Forward+, sem sincronização vertical, uma execução por caso.

| Cena | Versão | Média | P95 | Chamadas |
| --- | --- | --- | --- | --- |
| `escala`, 200 estufas | V0.26 | 14,48 ms | 14,80 ms | 187 |
| `escala`, 200 estufas | V0.27 | 14,46 ms | 14,66 ms | 187 |
| Mina com 4 máquinas | V0.27 | 5,71 ms | 6,17 ms | 320 |
| 40 máquinas e cerca de 150 itens | V0.27 | 7,40 ms | 7,84 ms | 564 |

O último caso usou uma gravação sintética no limite de máquinas, com a maior parte dos itens parada. Falta medir o limite de máquinas junto com 200 estufas.

**Inspeção visual** — Conferir [prévia](../v0.27-previa.png), [bloqueio](../v0.27-ocupada.png), [forno](../v0.27-forno.png), [editor](../v0.27-mapa.png) e [linha](../v0.27-linha.png). A primeira captura mostrou a faixa coberta pelos trilhos, e ela subiu cinco centímetros. Falta observar jogadores, em especial se terminam a linha na bancada.

A cópia arquivada passou com `./Jogar.command --versao V0.27 --headless --quit-after 9000 --script "$PWD/testes/solar.gd" --fixed-fps 20 -- /tmp/gb27zip mina`. Os treze diagramas Mermaid foram renderizados e os links relativos encontraram todos os arquivos.

## V0.28 · Pesquisa

**Referência e critério** — Partir da V0.27, pagar as seis descobertas com os dois custos, separar dois itens, cruzar uma linha por cima da outra e andar sobre ela, sem perder materiais nem bloquear o que já existia. Regressões, encerramento e tempo de quadro devem permanecer próximos aos da referência.

**Ambiente e reprodução** — macOS em Apple M1, Godot 4.8 .NET e .NET 10. Para capturar imagens, omitir `--headless` e usar uma pasta de saída própria.

```sh
.tools/dotnet/dotnet run --project testes/Testes.csproj
./Jogar.command --headless --quit-after 9000 --script "$PWD/testes/solar.gd" --fixed-fps 20 -- /tmp/gear28 pesquisa
```

**Testes automatizados** — Em 5, 15, 60 e 144 passos por segundo, passaram débito único, ordem dos ramos, soma de 270 e 90, inspiração por entrega, troca de 12 brotos, brinquedo mecânico com e sem componentes, separador, cruzamento no mesmo metro, inversão, devolução, gravação, migração e recusa de seis arquivos incoerentes. O roteiro `pesquisa` compra as descobertas pelos botões, desenha a linha, anda sobre o vidro, tenta atravessar a estrutura e reabre a partida. Ele reescreve o estoque e a inspiração da gravação, portanto não mede o tempo de uma partida real.

**Ritmo** — Na campanha automatizada, as entregas somaram 276 de inspiração em 646 segundos simulados. A cadeia com dois fornos fez 12 componentes nos primeiros 240 segundos. A conta inicial de 18 minutos para cada custo superestima o tempo da inspiração em uma grade bem ligada. Falta medir com jogadores.

**Migração** — Gravações feitas pelas cópias da V0.26 e da V0.27 abriram com máquinas, esteiras e estoque iguais. Na da V0.27, os motores comprados viraram descoberta.

**Regressão e encerramento** — Sem janela passaram os 24 roteiros, com `campanha`, `menus` e `interiores` a 10 FPS, `mochis` a 14 e os demais a 20. Em 68 repetições do encerramento, com `extracao` 24, `mina` 8, `pesquisa` 12 e `jardim` 24, não houve falha.

**Medição gráfica** — 1280 × 720, Metal Forward+, sem sincronização vertical, uma execução por caso, no mesmo dia.

| Cena | Versão | Média | P95 | Chamadas |
| --- | --- | --- | --- | --- |
| `escala`, 200 estufas | V0.27 | 15,82 ms | 16,62 ms | 187 |
| `escala`, 200 estufas | V0.28 | 15,09 ms | 15,82 ms | 192 |
| 40 máquinas e cerca de 150 itens | V0.27 | 7,75 ms | 8,55 ms | 555 |
| 40 máquinas e cerca de 150 itens | V0.28 | 7,75 ms | 8,41 ms | 569 |
| O mesmo com 10 elevadas e 21 separadores | V0.28 | 7,69 ms | 8,07 ms | 582 |

As diferenças estão dentro da variação entre execuções. O último caso usou uma gravação sintética, sem itens sobre as elevadas. Uma primeira execução da V0.27 não desenhou quadros e foi repetida.

**Inspeção visual** — Conferir [árvore](../v0.28-pesquisa.png), [editor](../v0.28-editor.png), [separador](../v0.28-separador.png), [cruzamento](../v0.28-cruzamento.png) e [vidro](../v0.28-vidro.png). A primeira captura mostrou o trilho por cima da correia na subida e um vidro opaco demais. Os dois foram ajustados. Falta observar jogadores, em especial a ordem que escolhem e o motivo.

A cópia arquivada passou com `./Jogar.command --versao V0.28 --headless --quit-after 9000 --script "$PWD/testes/solar.gd" --fixed-fps 20 -- /tmp/gb28zip pesquisa`. Os catorze diagramas Mermaid foram renderizados e os links relativos encontraram todos os arquivos.

## V0.29 · Cenário, vista aérea e água da casa

**Referência e critério** — Partir da V0.28 e atravessar a varanda nos dois sentidos, reduzir as paredes invisíveis, fechar o horizonte, cobrir menos da tela durante a construção com as 70 células clicáveis, levar a água do poço até os Mochis e abrir partidas antigas. O tempo de quadro em 1280 × 720 deve ficar em até 10% da referência.

**Ambiente e reprodução** — macOS em Apple M1, Godot 4.8 .NET e .NET 10. O último comando precisa de janela.

```sh
.tools/dotnet/dotnet run --project testes/Testes.csproj
./Jogar.command --headless --quit-after 9000 --script "$PWD/testes/solar.gd" --fixed-fps 20 -- /tmp/gear29 aerea
./Jogar.command --headless --quit-after 9000 --script "$PWD/testes/solar.gd" --fixed-fps 20 -- /tmp/gear29 agua
./Jogar.command --headless --quit-after 9000 --script "$PWD/testes/solar.gd" --fixed-fps 20 -- /tmp/gear29 carinho
./Jogar.command --headless --quit-after 9000 --script "$PWD/testes/solar.gd" --fixed-fps 20 -- /tmp/gear29 textos
./Jogar.command --script "$PWD/testes/cenario.gd" --fixed-fps 30 -- /tmp/gear29
```

**Testes automatizados** — Em 5, 15, 60 e 144 passos por segundo, passaram percurso da água, corte do ramal, chuva, bomba desligada, rodada completa, tigela cheia pela grade, gravação durante a ida, migração e recusa de sete arquivos incoerentes. A planta da casa liga a porta da frente a todos os cômodos e ao quintal, e nenhuma posição que a V0.28 podia gravar ficou presa.

- `aerea` clica nas 70 células em quatro giros e confere roda, arraste, enquadramento, ficha aberta e retorno à grade ou ao passeio. Os painéis cobrem 22% da tela, ou 29% com a ficha. Na V0.28 eram 44%.
- `agua` traça o ramal a partir da casa, espera a porção, acompanha os Mochis, reabre a partida e corta o cano.
- `carinho` percorre os cinco Mochis e confere que a partida não muda.
- `textos` abre 65 telas em 1280 × 720, com os onze estados dos pedidos, e acusa texto cortado, fora do painel ou coberto por um vizinho. Ele encontrou a moeda do prêmio sobre o nome de um pedido. A letra foi reduzida e a repetição passou.
- `cenario` anda da frente da casa ao quintal e volta. As áreas medidas estão no [ADR 020](../adr/020-planta-da-casa.md).
- `menus` confere a escala do cenário em quatro tamanhos de janela e a preferência gravada.

**Migração** — Partidas da V0.28 com 7 e 200 estufas, com chuva e dentro da casa, abriram e voltaram a ser gravadas. As únicas diferenças são a tigela nova e os dois campos de animação removidos. Partidas novas criadas pelas cópias da V0.14, V0.16, V0.18, V0.20, V0.22, V0.24, V0.25, V0.26 e V0.27 também abriram. No sentido contrário, oito partidas gravadas pela V0.29 abriram na V0.28 e só perderam a tigela.

**Medição gráfica** — Metal Forward+, sem sincronização vertical, partida com 7 estufas, versões alternadas no mesmo dia. Média em milissegundos, V0.28 → V0.29, de duas rodadas em 1280 × 720, três em 1920 × 1080 e de duas a quatro em 2560 × 1440. No maior tamanho, a V0.29 usa a escala automática de 75% com FSR.

| Vista | 1280 × 720 | 1920 × 1080 | 2560 × 1440 |
| --- | --- | --- | --- |
| Entrada | 9,2 → 8,6 | 14,4 → 14,0 | 19,7 → 16,4 |
| Sala | 9,1 → 8,5 | 15,3 → 14,6 | 22,5 → 16,9 |
| Mochis | 9,1 → 8,7 | 15,3 → 15,4 | 23,0 → 17,7 |
| Varanda | 8,1 → 8,0 | 13,3 → 13,8 | 19,0 → 15,8 |
| Moinho | 8,6 → 8,7 | 13,6 → 14,1 | 19,7 → 16,5 |
| Celeiro | 6,8 → 7,0 | 10,3 → 11,8 | 14,9 → 14,2 |
| Lago | 6,3 → 5,7 | 9,7 → 9,2 | 13,9 → 11,9 |
| Quintal | 7,1 → 6,7 | 11,6 → 11,5 | 16,9 → 14,0 |
| Mina | 6,9 → 7,2 | 10,3 → 10,8 | 14,6 → 13,3 |
| Ala oeste | 6,7 → 7,2 | 10,8 → 11,7 | 15,8 → 14,1 |

Em 1280 × 720, a diferença vai de −10% a +7%, dentro do critério. Em 1920 × 1080, o celeiro ficou 14% mais lento nas três rodadas. Em 2560 × 1440, sala, Mochis e moinho ainda ficam em torno do limite de 60 quadros por segundo, que é de 16,7 ms.

| Vista de cima em 1280 × 720 | 7 estufas | 200 estufas |
| --- | --- | --- |
| Passeio, para comparar | 8,6 ms | 15,6 ms |
| Grade | 7,5 ms | 9,4 ms |
| Obras | 8,8 ms | 11,9 ms |
| Água | 10,5 ms | 17,2 ms |
| Coleta | 10,9 ms | 16,4 ms |
| Mina | 8,3 ms | 13,1 ms |

A grade antiga ficava entre 6,1 e 7,3 ms. Com 200 estufas, a camada de água teve um quadro isolado de 46 ms. No caso `escala`, 200 estufas levaram 14,6 ms, com P95 de 14,8 ms. A abertura do jogo passou de cerca de 0,7 s para 0,9 s, e a memória de vídeo de 356 para 372 MiB.

**Inspeção visual** — Conferir [fundo](../v0.29-fundo.png), [chuva](../v0.29-chuva.png), [varanda](../v0.29-varanda.png), [grade](../v0.29-grade.png), [obras](../v0.29-obras.png), [água](../v0.29-agua.png), [mina](../v0.29-mina.png), [registro](../v0.29-registro.png), [tigela](../v0.29-tigela.png), [inventário](../v0.29-inventario.png) e [comandos](../v0.29-comandos.png). As capturas mostraram as lâmpadas externas clareando a sala através da parede, corrigidas antes de concluir. O jogo ainda não tem som de chuva, vento ou passos. Falta observar jogadores, em especial se descobrem as camadas da vista aérea e se notam os Mochis indo beber.

**Regressão** — Os testes de domínio e 29 roteiros do Godot passaram sem janela, seis por vez, em 14 segundos. `cenario` e o percurso com teclado e mouse passaram com janela.

A cópia arquivada passou com `./Jogar.command --versao V0.29 --headless --quit-after 9000 --script "$PWD/testes/solar.gd" --fixed-fps 20 -- /tmp/gear29zip agua` e em outros 13 casos de `solar.gd`. Os dezesseis diagramas Mermaid foram renderizados e os links relativos encontraram todos os arquivos.

## V0.30 · Galpão, torre, trigo e mesa

**Referência e critério** — Partir da V0.29. Montar a cadeia do trigo ao pão só com esteiras, atender seis máquinas com uma entrada e uma saída, conservar todos os materiais, não tirar energia da grade, reunir os Mochis no lanche e abrir partidas antigas. Na mesma partida, o tempo de quadro deve ficar em até 5% da V0.29. As vistas novas devem ficar abaixo de 16,7 ms em 1280 × 720, mesmo perto do limite de construções.

**Ambiente e reprodução** — macOS em Apple M1, Godot 4.8 .NET e .NET 10. O último comando precisa de janela.

```sh
.tools/dotnet/dotnet run --project testes/Testes.csproj
./Jogar.command --headless --quit-after 9000 --script "$PWD/testes/construcoes.gd" --fixed-fps 20 -- /tmp/gear30 galpao
./Jogar.command --headless --quit-after 9000 --script "$PWD/testes/construcoes.gd" --fixed-fps 20 -- /tmp/gear30 trigo
./Jogar.command --headless --quit-after 9000 --script "$PWD/testes/construcoes.gd" --fixed-fps 20 -- /tmp/gear30 mesa
./Jogar.command --headless --quit-after 9000 --script "$PWD/testes/solar.gd" --fixed-fps 20 -- /tmp/gear30 textos
./Jogar.command --script "$PWD/testes/cenario.gd" --fixed-fps 30 -- /tmp/gear30 construcoes
```

**Testes automatizados** — Em 5, 15, 60 e 144 passos por segundo, passaram custo e espaço de cada obra, conservação de materiais no galpão, máquina retirada durante uma viagem da ponte, divisão da sobra de energia, medidas do campo, chuva, caçamba e silo cheios, trabalho à mão, lanche, metas e migração. Galpão e moinho produzem o mesmo com a partida reaberta a cada poucos segundos, e o lanche continua do ponto em que foi gravado.

- `galpao` monta as seis vagas com o mouse, confere as recusas, entra a pé, abastece o balcão e reabre a partida igual. Em 105 segundos saíram 16 pães e 4 componentes.
- `trigo` planta por arrasto e por cliques, monta silo e torre e leva o grão à farinha por 116 metros de esteira. Em 150 segundos chegaram 12 farinhas à bancada.
- `mesa` serve à mão, acompanha os quatro Mochis e cumpre três metas em um lanche, com 240 créditos e 28 de inspiração.
- `textos` abre 73 telas e não encontra texto cortado, coberto ou fora do painel.
- `cenario` mediu 2,3 m² de parede invisível e 3,1 m² de trecho atravessável na área das construções, dentro dos limites de 3 e 3,5 m².

**Migração** — Seis partidas gravadas pela V0.28 e pela V0.29, com 7 e 200 estufas, com chuva e dentro da casa, abriram e voltaram a ser gravadas. As diferenças são os campos novos, vazios. Três delas, regravadas pela V0.30 sem as construções, abriram na V0.29. Duas com itens novos foram recusadas por ela, sem alterar o arquivo.

**Medição gráfica** — Metal Forward+, sem sincronização vertical, a mesma partida com 7 estufas nas duas versões, duas rodadas alternadas. Média em milissegundos, V0.29 → V0.30. A segunda coluna desenha 1920 × 1080 pixels em uma janela de 1600 × 900, porque uma janela do tamanho da tela fica coberta e o macOS não a desenha.

| Vista | 1280 × 720 | 1920 × 1080 |
| --- | --- | --- |
| Entrada | 8,9 → 8,8 | 13,7 → 13,6 |
| Sala | 8,9 → 8,7 | 14,3 → 14,2 |
| Mochis | 9,0 → 8,9 | 15,0 → 14,9 |
| Varanda | 8,2 → 8,2 | 13,1 → 13,0 |
| Moinho | 8,9 → 8,8 | 14,5 → 14,6 |
| Celeiro | 7,3 → 7,2 | 11,6 → 11,5 |
| Lago | 5,9 → 5,8 | 9,0 → 9,1 |
| Quintal | 6,9 → 6,9 | 11,3 → 11,3 |
| Mina | 7,2 → 7,1 | 10,5 → 10,5 |
| Ala oeste | 7,4 → 7,4 | 11,4 → 11,4 |

A diferença vai de −1,9% a +0,8%. As vistas novas só existem na V0.30. A fazenda completa tem um galpão cheio, um campo, um silo, duas torres e 7 estufas. A outra coluna tem 6 galpões, 12 campos e 53 máquinas.

| Vista em 1280 × 720 | Fazenda completa | Perto do limite |
| --- | --- | --- |
| Porta do galpão | 8,0 ms | 8,8 ms |
| Dentro do galpão | 7,4 ms | 8,4 ms |
| Campo de trigo | 5,4 ms | 6,7 ms |
| Torres | 8,0 ms | 10,0 ms |
| Panorama | 7,7 ms | 12,3 ms |
| Sala dos Mochis | 8,8 ms | 9,4 ms |
| Grade | 7,8 ms | 8,3 ms |
| Água | 11,4 ms | 12,7 ms |
| Coleta | 11,7 ms | 12,7 ms |
| Esteiras | 12,4 ms | 15,9 ms |
| Obras, com um campo na mão | 7,7 ms | 9,6 ms |
| Obras, com um galpão na mão | 7,9 ms | 9,9 ms |

A camada de esteiras perto do limite é a vista mais cara, com P95 de 16,2 ms.

| Quadro mais longo após a ação | V0.29, 7 estufas | V0.30, fazenda completa | V0.30, perto do limite |
| --- | --- | --- | --- |
| Continuar | 83 ms | 95 ms | 124 ms |
| Abrir a grade | 28 ms | 27 ms | 30 ms |
| Abrir a água | 27 ms | 29 ms | 25 ms |
| Abrir as esteiras | 38 ms | 36 ms | 48 ms |
| Abrir as obras | 10 ms | 16 ms | 18 ms |

Um passo de 0,25 s da simulação custa em média 0,08 ms na fazenda completa e 0,10 ms perto do limite. A memória de vídeo passou de 369 para 353 MiB na mesma partida e chega a 384 MiB com as construções. A abertura do jogo ficou em 0,96 s. A tela de 2560 × 1440 não foi medida nesta versão.

**O que a medição e a revisão mudaram** — A primeira versão das fotos dos cartões usava mais de 510 MiB de memória de vídeo. Abrir as esteiras levava 91 ms, e 153 ms com 200 estufas. As duas causas foram corrigidas, e a consulta nova de colisão deu o mesmo resultado em 8.976 pontos do mapa e 36.848 pontos do terreno, em quatro partidas. Nas capturas, o trigo maduro aparecia pardo visto de baixo e foi corrigido no shader.

**Inspeção visual** — Conferir [galpão](../v0.30-galpao.png), [interior](../v0.30-dentro.png), [vagas](../v0.30-vagas.png), [campo](../v0.30-campo.png), [arraste](../v0.30-arrasto.png), [torre](../v0.30-torre.png), [moinho](../v0.30-moinho.png), [lanche](../v0.30-lanche.png), [esteiras](../v0.30-esteiras.png), [obras](../v0.30-obras.png), [inventário](../v0.30-inventario.png) e [comandos](../v0.30-comandos.png). O jogo ainda não tem som de moinho, ponte ou colheita. Falta observar jogadores, em especial se entendem a cadeia inteira e a energia da torre.

**Regressão** — Os testes de domínio e 32 roteiros do Godot passaram sem janela, seis por vez, em 16 segundos. `cenario` e o percurso com teclado e mouse passaram com janela.

A cópia arquivada passou com `./Jogar.command --versao V0.30 --headless --quit-after 9000 --script "$PWD/testes/construcoes.gd" --fixed-fps 20 -- /tmp/gear30zip galpao`, nos outros dois casos de `construcoes.gd` e em 17 casos de `solar.gd`. Os 19 diagramas Mermaid foram renderizados e os links relativos encontraram todos os arquivos.

## V0.31 · Som

**Referência e critério** — Partir da V0.30, em que o campo, as máquinas e os passos eram mudos. Cada máquina, comando e ambiente deve soar com a própria ação e se calar com ela. A fazenda deve produzir o mesmo com ou sem som, em qualquer taxa de quadros. O campo calmo deve ficar mais baixo que uma ação, e nenhuma cena deve chegar ao limitador. O quadro pode ficar até 5% mais lento com 53 máquinas.

**Ambiente e reprodução** — macOS em Apple M1, Godot 4.8 .NET e .NET 10. Nenhum destes comandos abre janela.

```sh
.tools/dotnet/dotnet run --project testes/Testes.csproj
./Jogar.command --headless --quit-after 60000 --script "$PWD/testes/som.gd" --fixed-fps 20 -- /tmp/gear31
./Jogar.command --headless --quit-after 60000 --script "$PWD/testes/som.gd" --fixed-fps 20 -- /tmp/gear31 maquinas
./sons/gerar.command
```

**Testes automatizados** — Os testes de domínio conferem que os 101 sons e os 157 arquivos se correspondem, que o volume só cai com a distância e que as contagens de batidas, lotes, colheitas, viagens da ponte, mordidas e goles são iguais a 5, 15, 30, 60 e 144 quadros por segundo. A cada segundo, a fazenda é comparada antes e depois de ser ouvida. O roteiro `som.gd` joga pela interface e falha se uma ação tocar um som a mais ou a menos do que o esperado.

- `menu` abre, ajusta, salva e retoma.
- `comandos` passa pela grade, mochila, torre, obras e redes, com as recusas.
- `maquinas` monta uma de cada, liga as esteiras e espera cada motor e cada golpe. Confere também o tempo parado, o ritmo 3×, a distância e o menu de pausa.
- `mundo` anda nos cinco pisos, atravessa a porta com sol e chuva, espera pássaros, sapos e trovões e acompanha um lanche dos Mochis.

O roteiro completo passou em 12 repetições seguidas.

**Volume na saída do jogo** — Gravação da mistura antes do volume geral, com o volume percebido em LUFS. O pico mais alto foi −9,1 dB, na mina, e o limitador só age em −1 dB.

| Cena | Média | Trecho mais alto |
| --- | --- | --- |
| Menu inicial | −29,8 | −27,0 |
| Campo com sol | −30,8 | −28,5 |
| Mina em atividade | −21,2 | −18,6 |
| Mina com o tempo parado | −30,5 | −28,7 |
| Galpão, com a ponte em viagem | −29,4 | −20,8 |
| Vista aérea | −27,9 | −21,3 |
| Andar na grama | −28,0 | −26,8 |
| Andar na trilha | −27,7 | −26,6 |
| Andar na sala | −28,4 | −25,6 |
| Quarto dos Mochis, com bolinha e carinho | −28,2 | −19,5 |
| Chuva no campo, com trovão | −25,9 | −21,4 |
| Chuva na sala | −29,6 | −27,6 |
| Chuva na estufa | −26,5 | −23,0 |
| Beira do lago | −28,5 | −25,8 |

Dentro da casa, a chuva perde de 3 a 6 dB até 1 kHz e de 11 a 13 dB a partir de 2 kHz. A [comparação](../v0.31-paredes.png) mostra o corte. Na estufa, as gotas no vidro devolvem parte dos agudos.

**Medição gráfica** — Metal Forward+, 1920 × 1080, sem sincronização vertical, a mesma partida com 53 máquinas, com o som desligado e ligado em rodadas alternadas.

| Vista | Sem som | Com som |
| --- | --- | --- |
| Entrada | 7,63 ms | 7,31 ms |
| Mina | 7,96 ms | 8,14 ms |
| Galpão | 7,17 ms | 7,18 ms |
| Sala | 7,21 ms | 7,19 ms |
| Celeiro | 11,44 ms | 11,51 ms |
| Vista aérea | 7,05 ms | 7,18 ms |

A diferença vai de −0,32 a +0,18 ms, dentro da variação entre rodadas. Sem janela, a 60 quadros por segundo na mina, o jogo passou de 10,4% para 13,9% de um núcleo. Os 157 arquivos carregam em 34 ms na abertura e ocupam 2,4 MiB depois de importados. Na primeira execução, o lançador importa todos em cerca de três segundos.

**Saída do computador** — Uma execução com janela usou a saída de som do macOS a 48 kHz, com o volume geral em zero para não tocar nada. Havia sinal nas pistas de cada lugar visitado, e o jogo fechou sem recursos presos. As outras medições usaram uma saída simulada.

**Partidas e ajustes** — Uma partida com 53 máquinas foi aberta e salva quatro vezes, alternando V0.31 e V0.30. O formato foi o mesmo em todas. Os volumes de ambiente e efeitos continuaram nos ajustes depois de a V0.30 salvar os dela.

**O que a medição e a revisão mudaram** — As primeiras gravações mostraram o campo vazio tão alto quanto as ações e a mina em −17,6 LUFS. O fundo e os motores baixaram, e cada família foi nivelada na mesa. Duas ferramentas da oficina estavam erradas: a corda dedilhada desafinava, e a medida de densidade ignorava o ataque dos sons. As duas foram corrigidas, e uma prova roda antes de cada geração. Fechar o jogo com sons tocando deixava recursos presos, por isso ele agora se cala antes de sair.

**Inspeção** — As ondas e os espectros dos 157 arquivos foram vistos em folhas como [esta](../v0.31-sons.png), sem falhas nas emendas ou nos cortes. A tela de [Ajustes](../v0.31-ajustes.png) foi fotografada com as cinco barras, a partir do menu inicial e da pausa.

**Limites** — Volume, emenda e duração foram medidos. O desenvolvedor aprovou os sons em 24/12/2026, depois do fechamento da versão. Cansaço em sessões longas e a opinião de outros jogadores ainda não foram observados. Em caixas pequenas, os motores graves podem ficar finos, em especial torre, serraria, oficina e forno. Falta observar se alguém percebe pelo som que uma máquina parou.

**Regressão** — Os testes de domínio e 33 roteiros do Godot passaram sem janela, seis por vez, em 20 segundos. Os arquivos das regras, da partida e do inventário são idênticos aos da V0.30, exceto uma consulta de água que mudou de lugar em [Tubulacao.cs](../../game/Lar/Tubulacao.cs). Por isso a medição de colisões da V0.30 não foi repetida.

A cópia arquivada passou com `./Jogar.command --versao V0.31 --headless --quit-after 60000 --script "$PWD/testes/som.gd" --fixed-fps 20 -- /tmp/gear31zip`, nos três casos de `construcoes.gd` e em 18 casos de `solar.gd`. A oficina gerou os 157 sons outra vez, byte a byte iguais. Os 21 diagramas Mermaid foram renderizados e os links relativos encontraram todos os arquivos.

## V0.32 · Feira e lago

**Referência e critério** — Partir da V0.31, em que a porteira ficava fechada e o lago barrava o passo. Levar comida à feira por esteira e à mão, receber com e sem gorjeta, conservar todos os itens e repetir a mesma feira em qualquer taxa de quadros. Entrar na água, nadar, mergulhar e sair sem salto da câmera. Os dez pedidos da grade e as metas da mesa não mudam. Longe do lago, as vistas que já existiam podem ficar até 5% mais lentas. Todas as vistas novas devem ficar abaixo de 16,7 ms em uma tela de 1920 × 1080.

**Ambiente e reprodução** — macOS em Apple M1, Godot 4.8 .NET e .NET 10. O quinto comando precisa de janela.

```sh
.tools/dotnet/dotnet run --project testes/Testes.csproj
./Jogar.command --headless --quit-after 9000 --script "$PWD/testes/feira.gd" --fixed-fps 20 -- /tmp/gear32 feira
./Jogar.command --headless --quit-after 9000 --script "$PWD/testes/feira.gd" --fixed-fps 20 -- /tmp/gear32 lago
./Jogar.command --headless --quit-after 60000 --script "$PWD/testes/som.gd" --fixed-fps 20 -- /tmp/gear32
./Jogar.command --script "$PWD/testes/cenario.gd" --fixed-fps 30 -- /tmp/gear32 colisao
./sons/gerar.command
```

**Testes automatizados** — A 5, 15, 30, 60 e 144 passos por segundo, passaram a abertura da feira, a chegada, a entrega parcial, a gorjeta, o atraso, a dispensa, a desistência, os três lugares do balcão, a banca cheia, a sobra e a partida reaberta no meio de um pedido. A soma de morangos entre esteira, banca, cestas e inventário bateu em cada um dos 2.400 passos de uma simulação de 600 segundos. Dezessete gravações adulteradas foram recusadas. O nado deu a mesma altura dos olhos nas cinco taxas.

- `feira` traça a esteira até a porteira, entrega à mão, recebe a gorjeta, dispensa um freguês e reabre a partida no pátio.
- `lago` entra pela trilha, nada a 1,9 m/s, mergulha a 1,8 m, fica meio minuto embaixo, reabre a partida no fundo e sai pela praia. Também abre uma partida sem os campos novos.
- `som` confere os 116 sons. Os 29 arquivos novos tocam pela ação certa, e os 157 da V0.31 continuam iguais byte a byte.
- `cenario` mediu no pátio 0,7 m² de parede invisível e nenhum trecho atravessável, com limites de 1 e 0,4 m². As outras áreas ficaram dentro dos limites de antes.

**Economia simulada** — Um campo de 12 por 8, uma torre e duas padarias em um galpão, por 1.500 segundos.

| | Sem ninguém na feira | Com uma visita por minuto |
| --- | --- | --- |
| Pedidos entregues | 7 de 14 | 11 de 19 |
| Entregues no prazo | 6 | 10 |
| Créditos | 524 | 950 |

A primeira entrega saiu aos 212 segundos. Nos dois casos sobraram pães e tortas, e o morango foi o gargalo. Os números descrevem uma linha pequena e não dizem se o ritmo agrada.

**Medição gráfica** — Metal Forward+, janela de 1600 × 900, sem sincronização vertical, a mesma partida com galpão, campo, torre e três fregueses nas duas versões, em rodadas alternadas. Média em milissegundos, V0.31 → V0.32. Com sol foram duas rodadas, e com chuva, uma.

| Vista | Sol | Chuva |
| --- | --- | --- |
| Entrada | 10,8 → 10,9 | 11,1 → 11,1 |
| Porteira | 6,6 → 6,8 | 6,9 → 7,1 |
| Galpão | 6,9 → 7,0 | 7,3 → 7,2 |
| Vista aérea | 8,1 → 8,3 | 8,3 → 8,3 |
| Lago, da trilha | 7,9 → 8,7 | 8,4 → 8,9 |
| Lago, do norte | 7,5 → 8,1 | 7,8 → 8,3 |
| Feira, no balcão | 9,1 | 9,1 |
| Feira, da cancela para a fazenda | 11,5 | 11,7 |
| Nadando no meio do lago | 12,9 | 13,2 |
| Mergulhando no meio do lago | 11,5 | 11,4 |

Longe do lago, a diferença vai de −1% a +4%. Diante dele, a água transparente custa de 6% a 9%. A memória de vídeo passou de 518 para 519 MiB na mesma partida.

Em uma janela de 1920 × 1018, o maior tamanho que a tela de teste não cobre, nadar levou de 15,6 a 15,8 ms, com P95 de até 16,5. O mergulho ficou em 13,9 ms e a entrada entre 13,2 e 13,7. A tela de 2560 × 1440 não foi medida nesta versão.

**Partidas** — A mesma partida passou pela V0.32, pela V0.31 e de novo pela V0.32, gravada em cada uma. Máquinas, campo, esteiras, itens e créditos ficaram iguais. O que se perde ao gravar na V0.31 está na [persistência](persistencia.md#v032--feira-pátio-e-mergulho).

**O que a medição e a revisão mudaram**

- A colisão dos roletes invadia em 4 cm o metro da porta, e o editor recusava qualquer esteira até a feira. Os testes de regra passavam, porque não conhecem a colisão. O roteiro com mouse achou o defeito.
- Nadar levava 16,7 ms em 1920 × 1018. O fundo do lago passou a calcular a luz com quatro células em vez de nove, e no máximo 0,12% dos pixels mudaram de forma visível.
- O pano do guarda-sol ficava na altura da cabeça e foi levantado. Os caixotes vazios e o vaso da barraca ganharam colisão.
- Duas conferências do próprio roteiro passavam sem conferir nada, por procurar o objeto errado. As duas foram refeitas e falham quando deveriam.
- No painel de encomendas, a resposta a **Dispensar** e a **Entregar** sumia em 0,2 s, porque a dica era reescrita a cada passo da fazenda. Agora ela fica quatro segundos, e o caso `feira` confere.
- A página de escuta tinha uma lista fixa de cinco grupos e escondia os 29 arquivos novos. Os grupos agora saem da própria lista de sons, e os 130 itens aparecem.
- O número da versão era repetido em quatro lugares, e o painel F3 ainda dizia V0.31. Agora ele fica só em `project.godot`.

**Inspeção visual** — Conferir o [antes e depois](../v0.32-antes.png), a [feira](../v0.32-feira.png), as [encomendas](../v0.32-encomendas.png), a [esteira](../v0.32-esteira.png), o [nado](../v0.32-nado.png) e o [mergulho](../v0.32-mergulho.png).

**Limites** — Ninguém jogou esta versão ainda. Os sons novos foram medidos e não foram ouvidos. Preços, gorjeta e prazos saíram de contas. As medidas gráficas são de um M1 só, com a câmera parada.

**Regressão** — Os testes de regra e os 35 roteiros sem janela terminaram com código 0. Entre eles estão 19 casos de `solar.gd`, com a campanha e a montagem, os três de `construcoes.gd` e as cenas antigas.

A cópia arquivada passou com `./Jogar.command --versao V0.32 --headless --quit-after 9000 --script "$PWD/testes/feira.gd" --fixed-fps 20 -- /tmp/gear32zip feira`, no caso `lago`, em `som.gd`, nos três casos de `construcoes.gd` e em 19 casos de `solar.gd`. Os 40 arquivos anteriores de `versoes/` continuam com a mesma soma. Os 23 diagramas Mermaid foram renderizados e os 1.437 links relativos encontraram todos os arquivos.

## V0.33 · Loja de enfeites

**Referência e critério** — Partir da V0.32, em que a feira rende créditos e falta em que gastá-los. Comprar, devolver, colocar, mudar de lugar, guardar e reabrir a partida sem perder créditos nem enfeites. A fazenda produz o mesmo com e sem jardim. Nenhum enfeite fecha uma porta, uma passagem ou uma esteira sem dizer por quê. Partidas da V0.32 abrem. Para os tempos de quadro, valem os limites da V0.32: até 5% a mais nas vistas que já existiam e menos de 16,7 ms nas novas. Desta vez, em uma janela de 1600 × 900.

**Ambiente e reprodução** — macOS em Apple M1, Godot 4.8 .NET e .NET 10. O último comando precisa de janela.

```sh
.tools/dotnet/dotnet run --project testes/Testes.csproj
./Jogar.command --headless --quit-after 9000 --script "$PWD/testes/loja.gd" --fixed-fps 20 -- /tmp/gear33 compra
./Jogar.command --headless --quit-after 9000 --script "$PWD/testes/loja.gd" --fixed-fps 20 -- /tmp/gear33 enfeites
./Jogar.command --headless --quit-after 9000 --script "$PWD/testes/loja.gd" --fixed-fps 20 -- /tmp/gear33 esteiras
./Jogar.command --headless --quit-after 9000 --script "$PWD/testes/loja.gd" --fixed-fps 20 -- /tmp/gear33 chuva
./Jogar.command --headless --quit-after 60000 --script "$PWD/testes/som.gd" --fixed-fps 20 -- /tmp/gear33
./Jogar.command --script "$PWD/testes/cenario.gd" --fixed-fps 30 -- /tmp/gear33 enfeites
```

**Testes automatizados** — Em dez mil escolhas ao acaso entre comprar, devolver, colocar e guardar, créditos, estoque e terreno somaram sempre o mesmo valor. Uma fazenda com 140 enfeites terminou igual a outra sem nenhum, a 5, 60 e 144 passos por segundo. Em 600 combinações sorteadas, a esteira e o enfeite se recusaram nos dois sentidos. Treze gravações adulteradas foram recusadas. Os números de produção dos testes anteriores não mudaram.

- `compra` usa teclas, botões e **Shift**, fica sem créditos, devolve, passa pelos pedidos e pelo terreno, volta à loja e chega ao limite de 400.
- `enfeites` coloca a pé e de cima, faz uma fila de cercas e uma trilha de pedras, muda de lugar, gira e guarda. Confere cinco recusas, para diante do chafariz e abre uma partida sem o campo novo.
- `esteiras` passa uma esteira sobre as pedras e outra, da coleta, por cima de um vaso. As duas recusam o que não podem atravessar.
- `chuva` confere o lampião apagado no sol e aceso na chuva.
- `som` ganhou o caso `loja`. Os 116 sons continuam tocando pela ação certa, e nenhum arquivo é novo.
- `cenario` foi da entrada ao balcão da loja e voltou sem atalho. As oito peças, em dois giros, não têm parede invisível nem trecho atravessável. As outras áreas ficaram dentro dos limites de antes.

**Medição gráfica** — Metal Forward+, sem sincronização vertical, a mesma partida sem enfeites nas duas cópias arquivadas, em rodadas alternadas e com a câmera parada. Média em milissegundos de 100 quadros, uma por rodada.

| Vista | V0.32 | V0.33 |
| --- | --- | --- |
| Entrada | 10,8 e 11,7 | 10,8 e 11,0 |
| Porteira, com a loja ao fundo | 6,9 e 7,3 | 7,0 e 7,1 |
| Pátio, diante da loja | 6,7 e 6,5 | 6,9 e 6,8 |
| Galpão | 10,2 e 9,9 | 9,9 e 9,9 |
| Lago, da trilha | 8,2 e 8,0 | 8,0 e 8,0 |
| Campo aberto | 8,2 e 7,7 | 7,7 e 7,7 |
| Obras, na vista aérea | 13,2 e 12,5 | 12,8 e 12,4 |

A média das duas rodadas foi de 3% a menos a 4% a mais. Só no pátio as duas rodadas da V0.33 ficaram acima das duas da V0.32, por cerca de 0,2 ms, que é o custo da loja na tela. Ela acrescenta de 80 a 86 chamadas de desenho quando aparece. A memória de vídeo ficou entre 518 e 519 MiB nas duas versões.

Com 399 enfeites no campo diante da câmera:

| Vista | Sol | Chuva |
| --- | --- | --- |
| Campo aberto | 11,4 | 13,3 |
| Obras, na vista aérea | 13,4 | 13,6 |

O pior P95 foi de 14,0 ms, no campo aberto com chuva.

**Partidas** — A mesma partida passou pela V0.33, pela V0.32 e de novo pela V0.33, gravada em cada uma. O que se perde ao gravar na V0.32 está na [persistência](persistencia.md#v033--enfeites). Com 399 enfeites, o arquivo passou de 5,5 para 28,9 kB.

**O que a medição e a revisão mudaram**

- Colocar uma peça em um jardim de 399 travava um quadro por 53 a 69 ms, porque cada um dos 10.654 tufos de mato era comparado com todas as peças. Agora são 11,6 ms, contra 11,5 de um quadro comum, e os tufos escondidos são os mesmos.
- Passar da loja para os pedidos soava como fechar um painel. O caso `loja` de `som.gd` achou o defeito.
- Os fios de água do chafariz pareciam canos no lado da sombra e ganharam um pouco de luz própria.
- Uma esteira barrada por um vaso dizia que havia uma construção no caminho. A dica agora diz que há algo no caminho.
- A ficha da cozinha cortava o “s” de “10 s” antes desta versão. O caso `textos` agora também confere os textos que quebram em linhas.

**Inspeção visual** — As oito peças foram vistas na cena em jogo, de perto, junto da casa e pela câmera de quem caminha. A água do chafariz corre e para com a fazenda, os lampiões só acendem na chuva e não chove debaixo do toldo da loja. Conferir o [antes e depois](../v0.33-antes.png), a [loja](../v0.33-loja.png), a [vitrine](../v0.33-vitrine.png), as [obras](../v0.33-enfeites.png), o [jardim](../v0.33-jardim.png) e a [chuva](../v0.33-chuva.png).

**Limites** — Ninguém jogou esta versão ainda. Os preços saíram de contas. O som do chafariz já existia, e ninguém o ouviu no jardim. As telas de 1920 × 1080 e 2560 × 1440 não foram medidas nesta versão. As medidas são de um M1 só, com a câmera parada.

**Regressão** — Os testes de regra e os 38 roteiros sem janela terminaram com código 0, três por vez, em 36 segundos. Seis roteiros de cenas antigas às vezes avisam, ao fechar, que ainda havia recursos em uso. Em cinco deles, repetidos seis vezes em cada versão, o aviso saiu em 20 de 30 rodadas da V0.32 e em 20 de 30 da V0.33.

A cópia arquivada passou com `./Jogar.command --versao V0.33 --headless --quit-after 9000 --script "$PWD/testes/loja.gd" --fixed-fps 20 -- /tmp/gear33zip compra`, nos mesmos 38 roteiros e, com janela, nos casos `compra` e `chuva` da loja e na parte `enfeites` do cenário. Os testes de regra também passaram a partir do pacote aberto em uma pasta vazia. Os 41 pacotes anteriores de `versoes/` continuam com a mesma soma. Os 24 diagramas Mermaid foram renderizados e os 1.522 links relativos encontraram todos os arquivos.
