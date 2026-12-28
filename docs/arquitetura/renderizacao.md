# Renderização e passagem pela porta

[System Design](system-design.md) · [ADR 005](../adr/005-casa-no-terreno.md) · [Medições](../desempenho-v0.14.md)

O [projeto](../../game/project.godot) usa Forward+, Metal no macOS, MSAA 2× e área de referência de 1280 × 720. A construção usa uma câmera em perspectiva vista de cima. A pé, outra câmera percorre todo o cenário.

## Uma planta em escala comum

```mermaid
flowchart LR
    F <--> K[Clareira e bancada]
    K <--> EX[Serraria e pedreira]
    K <--> PR[Porteira] <--> PF[Pátio da feira]
    F <-->|trilha da casa| LA[Lago]
    F[Portão] <--> P[Alpendre]
    A[Ala oeste] <--> E
    E -->|esteiras elevadas| B[Celeiro] --> D[Distribuidor] --> G
    F <--> E[Estufa] <--> T[Torre do moinho]
    P <-->|porta de correr| C[Sala e cozinha]
    C <-->|arco| M[Sala dos Mochis]
    C <--> V[Varanda]
    F <-->|caminho lateral| G[Grade de produção]
    V <-->|saída para o quintal| G
```

- [Ambientes](../../game/Lar/Ambientes.cs) posiciona o chalé em (-1,8 m, 0,035 m, -4,65 m). O pequeno desnível do piso evita sobreposição com a grama. A porta está em X = 0 e Z = -0,65 m no mundo. Os vãos das janelas mostram a própria fazenda.
- [Passeio](../../game/Lar/Passeio.cs) aplica o movimento no plano XZ e consulta os obstáculos do terreno e da planta. A posição local é a posição da câmera menos a origem do chalé. Os olhos ficam a 1,55 m do terreno em pé e 0,78 m ao abaixar. Dentro do lago, quem define essa altura é o [Nado](#v032--um-lago-visto-dos-dois-lados). Atravessar preserva altura, orientação, campo de visão e câmera.
- [PortaDaFazenda](../../game/Lar/PortaDaFazenda.cs) desliza duas folhas por proximidade em ambos os sentidos. A passagem é um vão na colisão da parede. As folhas são visuais. O arco e a varanda usam o mesmo sistema de movimento. Desde a V0.29, a [planta](../../game/Lar/PlantaBaixa.cs) mantém porta, sala, varanda e quintal no mesmo eixo.

## Custo e validação

[Campo](../../game/Lar/Campo.cs) gera o terreno. Passeio agrupa vegetação repetida com MultiMesh. Há um sol e um ambiente compartilhado com a grade. Luzes locais sem sombras iluminam o interior. A V0.14 elimina o SubViewport da porta. A geometria externa pode contribuir para o custo de quadros internos mesmo com a porta fechada.

O [teste de percurso](../../testes/solar.gd) verifica o movimento, a câmera, as gravações e as entregas. O [teste de travessia](../../testes/travessia.gd) mede a entrada com janela. Para inspeção visual, chegue de lado, recue, tente agachado e observe o alinhamento dos objetos pelas janelas. A [solução anterior](../adr/004-integracao-interior-exterior.md) permanece registrada.

## Automação visível da V0.15

[HortaSolar](../../game/Lar/HortaSolar.cs) monta as peças uma vez. O estado da [irrigação](fluxo-de-dados.md) determina quais aparecem. A carga percorre o tubo pela distância acumulada dos segmentos. A fração ainda não simulada suaviza o deslocamento. A cada colheita o carrinho inverte o sentido. A altura da água indica a reserva. O painel e as placas informam o estado da linha. A faixa junto à cerca e o corredor central da estufa ficam livres para o jogador.

## Fachada do celeiro na V0.16

[Expedicao](../../game/Lar/Expedicao.cs) monta duas prateleiras e a esteira no mesmo terreno. Durante uma saída, uma caixa sai da prateleira e aparece na esteira até o débito. A direção indica o destino atual. O painel da grade mostra o saldo. As placas laterais contam brotos entregues a cada tipo de máquina. O percurso entre prédios é lógico.

## Terminal da V0.17

O [terminal](../../game/Lar/Terminal.cs) ocupa a frente do moinho. As três luzes correspondem às regras ligadas e a barra acompanha o estoque. Ao abrir o painel, Passeio suspende movimento e rotação e libera o cursor. E fecha a central e recupera a câmera. O comando de interação revela a interface quando oculta e explica a etapa pendente na estufa.

## Ala oeste e esteiras da V0.18

[SetorCultivo](../../game/Lar/SetorCultivo.cs) calcula as posições por índice, em colunas de dez módulos. A colisão consulta a célula próxima. MultiMesh agrupa peças repetidas. Os frutos usam a fase de cada ciclo. [Esteiras](../../game/Lar/Esteiras.cs) interpola as caixas entre a origem, o coletor, o celeiro e a máquina. A grade compartilha um ramal por fileira ocupada e reconstrói os ramais quando o conjunto de destinos muda. Os trajetos são predefinidos e a velocidade visual varia com a distância.

## Clareira da V0.19

[Coleta](../../game/Lar/Coleta.cs) alterna a visibilidade entre marcação e bancada, árvore e toco, rocha e fragmentos. Os obstáculos mantêm o espaço de reposição. Na V0.19, a estação rural tinha prioridade. A V0.21 mantém o raio de 2,26 m da bancada e das fontes e considera a direção da câmera. O inventário libera o cursor e bloqueia a caminhada.

## Máquinas da V0.20

[Extracao](../../game/Lar/Extracao.cs) posiciona duas bases fixas ao sul da bancada. O disco gira, o pistão sobe e desce e a barra verde indica a fração de ciclo de cada máquina. A tecla M no passeio enquadra os postos e o estoque. Na V0.21, E atua no alvo marcado.

## HUD de passeio da V0.21

A mira branca indica o centro da tela. O ponto dourado segue a projeção do ponto de uso. Uma linha liga o ponto ao cartão, que muda de lado quando falta espaço. Objetivo e materiais ficam no alto, atalhos e ritmo na base. A mensagem temporária ocupa uma faixa acima dos atalhos.

O HUD ignora o mouse. A grade, o inventário e a torre ocultam o conjunto. Tab alterna a camada. O foco é recalculado ao caminhar, girar ou acionar E ou Q. [Critérios de seleção e limitações](../adr/012-foco.md).

## Estufa compartilhada da V0.22

A prévia usa a armação e as placas de vidro de Jardim. O modelo final inclui também os canteiros, aspersores, plantas e coletor de HortaSolar. A ligação do tanque principal permanece no poço. SetorCultivo agrupa as partes por malha, material e movimento e reaplica a posição e a rotação de cada módulo. A geometria fixa muda quando o conjunto de módulos muda. As partes móveis acompanham os passos da simulação.

O corredor usa coordenadas locais para girar a colisão junto com o modelo. J percorre o eixo da entrada até encontrar uma barreira ou chegar a 4,5 m do centro. Os ramais elevados conectam as posições confirmadas ao eixo de coleta em X = −20 m. A origem de cada caixa acompanha o módulo. Ver [ADR 013](../adr/013-posicionamento.md).

## V0.23 · Tubulações no terreno

Desde a V0.29 o traçado aparece sobre o próprio terreno, conforme o [ADR 022](../adr/022-vista-aerea.md). O texto abaixo descreve o mapa plano anterior. O [mapa](../v0.23-ramais.png) projeta XZ, marca a porta e a entrada de água e mostra a curva antes do clique. O jogador continua no lugar enquanto o painel recebe o mouse. [TubosCampo](../../game/Lar/TubosCampo.cs) substitui o tubo elevado por cilindros junto ao terreno. Agrupa malhas por acabamento e atualiza a geometria ao trocar de rede, editar segmentos ou construir estufas. Os pulsos seguem a distância ao poço em quatro grupos alternados. Sinalizam bombeamento na rede inteira, inclusive nas pontas abertas ligadas ao tronco. Não medem a entrega de cada lote. Ver [ADR 014](../adr/014-tubulacoes.md).

## V0.24 · Esteiras e água visível

[Esteiras](../../game/Lar/Esteiras.cs) agrupa trechos, peças isoladas, distribuidores, bases e suportes em MultiMesh. A edição descarta trajetos em memória. A caixa percorre o caminho da origem à doca em seis segundos ativos, reaparecendo na origem se isolada. [SetorCultivo](../../game/Lar/SetorCultivo.cs) replica o tanque principal a 63% da largura original para caber entre estufas a 5,5 m. O pivô da água permanece na base. Só a altura e o centro da coluna mudam com a reserva. A prévia e a colisão acompanham o lado da porta. Ver [ADR 015](../adr/015-esteiras.md).

## V0.25 · Movimento das esteiras

As faixas ativas formam um MultiMesh com o shader [Correia](../../game/Lar/Correia.gdshader), orientado no sentido da doca. Um único deslocamento, calculado com o tempo da fazenda, move todas as setas e respeita pausa e aceleração. Cada distribuidor ativo tem duas barras giratórias em outro MultiMesh. As caixas interpolam entre a junta anterior e a atual, a no máximo um metro por passo. Caixas paradas ou sem rota mostram uma base coral. A saída do celeiro usa um segundo material, que só anda durante uma entrega. Ver [fila](../v0.25-fila.png) e [ADR 016](../adr/016-fila-fisica.md).

## V0.26 · Pátio da mina

Os postos usam uma fundação profunda para acompanhar a encosta e giram para o centro do pátio. Broca, roda da draga e prensa seguem o progresso do lote. A boca do forno só acende durante a fusão, e a pilha ao lado mostra lingotes ou chapas conforme a receita. Os motores aparecem em todos os postos após a melhoria. A placa informa o insumo em falta. Na mina, o HUD troca madeira, pedra, tábuas e créditos pelos materiais do pátio. Ver [mina](../v0.26-mina.png), [forno](../v0.26-forno.png) e [motores](../v0.26-motores.png).

## V0.27 · Indústria no terreno

[Mina](../../game/Lar/Mina.cs) monta um modelo por máquina e o remove ao desmontar. A prévia usa o mesmo modelo com um material translúcido e nomeia entrada e saída. As [esteiras](../v0.27-linha.png) ficam a 60 cm do chão e se inclinam com o terreno. Faixas, trilhos, colunas e itens usam MultiMesh. A estrutura só é refeita quando o traçado muda, e a posição dos itens é interpolada entre as juntas a cada quadro. Um item parado recebe uma base coral. O [editor](../v0.27-mapa.png) escurece os metros ocupados e mostra sentido, portas e itens. Ver [ADR 018](../adr/018-industria-modular.md).

## V0.28 · Separadores e piso de vidro

O portal do [separador](../v0.28-separador.png) mostra em cima o próprio item escolhido, com o mesmo MultiMesh dos itens em viagem. Na [elevada](../v0.28-cruzamento.png), a correia sobe de 60 cm para 1,40 m no primeiro metro e desce no último. O piso transparente fica a 2,20 m e a escada passa pelos lados da correia. Os apoios ficam entre dois metros inteiros, para não tocar a linha de baixo. A altura da câmera segue a escada, e os corrimãos limitam o passeio ao [vidro](../v0.28-vidro.png). Vidro, estrutura e portais somam três MultiMesh, refeitos apenas quando o traçado muda. Ver [ADR 019](../adr/019-pesquisa.md).

## V0.29 · Horizonte e tempo

A malha de [Campo](../../game/Lar/Campo.cs) cobre a área de passeio. [Paisagem](../../game/Lar/Paisagem.cs) começa por baixo da borda e sobe em anéis facetados até 300 m, seguidos por duas serras. Árvores, casas e estrada se apoiam na malha facetada, e não na função de altura, para não flutuar. Colinas, vegetação, casas e nuvens não projetam sombra. A vegetação usa um MultiMesh por setor de 95 m.

[Clima](../../game/Lar/Clima.cs) é o único lugar que altera céu, neblina, luz e chuva. A neblina depende da distância e deixa as sombras próximas nítidas. A chuva usa 3.200 gotas em volta da câmera e um mapa das áreas cobertas. O [antes e depois](../v0.29-fundo.png) mostra o resultado. Ver [ADR 021](../adr/021-cenario-continuo.md).

## V0.29 · Vista de cima

[VistaAerea](../../game/Lar/VistaAerea.cs) usa um campo de 34° e fica entre 9 e 215 m do ponto observado. Ao abrir, ela sai da posição do jogador. O telhado, a chaminé e os toldos ficam em grupos que somem nessa vista, e a casa mostra os cômodos. A neblina começa depois da distância da câmera. Um único mapa de sombras substitui as quatro divisões, porque tudo está quase à mesma distância.

As [redes](../v0.29-agua.png) são desenhadas em 2D na posição projetada de cada peça, com a altura real do tubo ou da esteira. O shader [Grade](../../game/Lar/Grade.gdshader) marca os metros no chão. Na mina, também escurece os lugares ocupados. Ver [ADR 022](../adr/022-vista-aerea.md).

## V0.29 · Água e luz na casa

O [registro](../v0.29-registro.png) fica na fachada, o cano de vidro corre sob as vigas e a porção em movimento segue o percurso da simulação. A [tigela](../v0.29-tigela.png) e o medidor sobem com o nível. A pose de cada Mochi vem do relógio do bebedouro, por isso a cena continua do mesmo ponto após uma pausa. Ver [ADR 023](../adr/023-agua-na-casa.md).

As luzes locais não têm sombra e atravessam paredes. As três lâmpadas externas se apagam quando o jogador entra em um cômodo e voltam na varanda e no quintal.

## V0.29 · Custo do quadro

O cenário pode ser desenhado com menos pixels e ampliado por FSR. A interface fica sempre na resolução da tela. O [menu](../../game/Lar/Menu.cs) usa a resolução da janela em tamanhos próximos ou menores que 1920 × 1080 e reduz a escala nos maiores. O gramado não projeta sombra, porque a malha inteira seria redesenhada em cada divisão do mapa. As construções e árvores próximas continuam projetando sombra sobre ele. Ver [ADR 024](../adr/024-nitidez.md) e as [medições](performance.md#v029--cenário-vista-aérea-e-água-da-casa).

## V0.30 · Prédios em poucas peças

Um [galpão](../v0.30-galpao.png) é feito de cerca de cem peças. [Molde](../../game/Lar/Molde.cs) funde as que não se movem em uma malha só, com a cor nos vértices, e separa pintura, vidro e luz. O prédio custa três desenhos. A ponte, o carrinho, o gancho e a carga continuam separados e seguem o instante contínuo da viagem, para não andar aos saltos de 0,25 s.

O vidro não projeta sombra, e a estrutura projeta. O telhado do galpão entra na lista de áreas cobertas do shader [Chuva](../../game/Lar/Chuva.gdshader), que passou de quatro para até dez. Por isso [não chove lá dentro](../v0.30-dentro.png). O mato some sob cada obra e volta quando ela é desmontada.

A [torre](../v0.30-torre.png) mostra o lote em cada andar. As folhas crescem primeiro, e os morangos aparecem no último terço. Todas as torres usam o mesmo material de luz, porque recebem a mesma parte da energia.

## V0.30 · Um campo sem milhares de nós

Cada [campo](../v0.30-campo.png) é um MultiMesh de feixes, com seis hastes e cinco espigas em meio metro quadrado. O shader [Trigo](../../game/Lar/Trigo.gdshader) recebe três valores por campo, crescimento, posição do pórtico e lado já cortado, e calcula altura, cor e corte na placa de vídeo. Nada é refeito enquanto o trigo cresce ou é colhido. As hastes balançam com o vento e se afastam de quem caminha.

As hastes são planas e aparecem dos dois lados. O motor inverte a normal do verso, e as espigas ficavam pardas vistas de baixo. O shader desfaz essa inversão, e os dois lados recebem a mesma luz.

## V0.30 · Obras, vagas e fotos

A prévia do galpão usa a mesma malha do prédio pronto, com a estrutura em verde ou vermelho e o vidro mais claro. As [vagas livres](../v0.30-vagas.png) acendem por cima do telhado quando a peça escolhida cabe nelas. Durante o [arraste](../v0.30-arrasto.png) de um campo, a área e a medida acompanham o cursor.

As fotos dos cartões e do inventário são tiradas dos próprios modelos ao abrir o jogo, uma por quadro, atrás do menu. Um estúdio só serve às dez peças e é descartado no fim. Na primeira versão, cada cartão mantinha a sua cena com suavização, e a memória de vídeo subiu de 369 para mais de 510 MiB. Com o estúdio único, ela fica em 353 MiB na mesma partida.

Abrir a camada de esteiras consulta milhares de pontos do terreno. As colisões agora ficam separadas em faixas de 4 m, e a consulta lê as construções uma vez só. O resultado é o mesmo, ponto a ponto, e a abertura com a fazenda completa caiu de 91 para 36 ms. As [medições](performance.md#v030--galpão-torre-trigo-e-mesa) comparam as duas versões.

## V0.32 · Pátio da feira

[Praca](../../game/Lar/Praca.cs) aplaina o terreno depois da cerca dentro da mesma função de altura de [Campo](../../game/Lar/Campo.cs). A malha, a colisão, o mato e os objetos leem a mesma superfície, e nada muda do lado de dentro. As árvores que cairiam no pátio ou na estrada somem, mas o número de cada uma continua reservado para as partidas salvas.

A [barraca](../v0.32-feira.png), os roletes e a carroça são malhas únicas feitas por [Molde](../../game/Lar/Molde.cs). As lousas mostram figura e conta de cada produto, e a barra amarela é o prazo da gorjeta. Os fregueses copiam o modelo do Mochi branco e recebem outra tinta no material, que multiplica a textura e conserva a sombra da barriga. A posição de cada um sai do relógio dele, sobre um caminho de pontos entre a carroça e o balcão.

O toldo entrou na lista de áreas cobertas da [chuva](../../game/Lar/Chuva.gdshader), que passou de dez para onze. De cima, a porta da feira aparece como uma entrada **E** na [camada de esteiras](../v0.32-esteira.png).

## V0.32 · Um lago visto dos dois lados

O disco opaco virou quatro camadas: terreno escavado, leito, superfície e o que vive entre eles. O vértice da superfície já traz a fundura da água naquele ponto. Por isso o shader [Agua](../../game/Lar/Agua.gdshader) escurece e fica opaco com a distância sem ler a imagem nem a profundidade do quadro. Por cima, ele desenha ondas, brilhos, a beira branca, gotas de chuva e as marolas de quem nada. Por baixo, mostra o céu em uma janela sobre a cabeça.

A luz que ondula no fundo é calculada em [Leito](../../game/Lar/Leito.gdshader) por duas malhas de células que se cruzam. Bastam as quatro células em volta de cada ponto. Plantas e peixes são dois MultiMesh com o mesmo shader de balanço, [Corrente](../../game/Lar/Corrente.gdshader). Folhas e boia saem da frente de quem nada, e os peixes fogem.

Com os olhos abaixo da superfície, o [Clima](../../game/Lar/Clima.cs) troca a neblina por uma que fecha em 13 m, esconde a chuva e colore o céu. Um véu em 2D, o shader [Mergulho](../../game/Lar/Mergulho.gdshader), traz faixas de luz do alto e fecha as bordas da vista. O [antes e depois](../v0.32-antes.png) compara o lago e a porteira nas duas versões, e as fotos mostram o [nado](../v0.32-nado.png) e o [mergulho](../v0.32-mergulho.png). As [medições](performance.md#v032--feira-e-lago) trazem o custo de cada vista.

## V0.33 · Enfeites, loja e chafariz

Cada enfeite é uma malha única feita por [Molde](../../game/Lar/Molde.cs), com a cor nos vértices. A água do chafariz, o vidro do lampião e o dourado da estátua ficam em uma segunda malha, com material próprio. No terreno, [Enfeites](../../game/Lar/Enfeites.cs) usa um MultiMesh por tipo e por faixa de 32 m, e a câmera descarta as faixas que não vê. O [carrinho](../v0.33-loja.png), a [vitrine](../v0.33-vitrine.png), as fichas e a prévia reaproveitam as mesmas malhas em outra escala.

A água corre em [Chafariz](../../game/Lar/Chafariz.gdshader) com o tempo da fazenda, então **Espaço** também a para. Os fios têm um pouco de luz própria, porque pareciam canos no lado da sombra.

Os [lampiões](../v0.33-chuva.png) acendem com a transição da chuva. O vidro de todos brilha, e só os oito mais próximos de quem olha têm uma luz de verdade. Na vista aérea, conta o centro da tela. O toldo da loja entrou nas áreas cobertas da [chuva](../../game/Lar/Chuva.gdshader), que passaram de onze para doze.

O mato some embaixo dos enfeites e volta quando eles saem. Cada tufo consulta só as peças do seu trecho de 4 m, e só os que mudam são reescritos. Antes, cada um dos 10.654 tufos era comparado com todas as peças, e colocar uma pedra em um jardim cheio travava um quadro. As [medições](performance.md#v033--loja-de-enfeites) trazem os números, e o [antes e depois](../v0.33-antes.png) compara o pátio e a frente da casa nas duas versões.
