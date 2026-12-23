# Renderização e passagem pela porta

[System Design](system-design.md) · [ADR 005](../adr/005-casa-no-terreno.md) · [Medições](../desempenho-v0.14.md)

O [projeto](../../game/project.godot) usa Forward+, Metal no macOS, MSAA 2× e área de referência de 1280 × 720. A grade mantém a câmera ortográfica. A pé, uma câmera percorre todo o cenário.

## Uma planta em escala comum

```mermaid
flowchart LR
    F <--> K[Clareira e bancada]
    K <--> EX[Serraria e pedreira]
    F[Portão] <--> P[Alpendre]
    A[Ala oeste] <--> E
    E -->|esteiras elevadas| B[Celeiro] --> D[Distribuidor] --> G
    F <--> E[Estufa] <--> T[Torre do moinho]
    P <-->|porta de correr| C[Sala e cozinha]
    C <-->|arco| M[Sala dos Mochis]
    C <--> V[Varanda]
    F <-->|caminho lateral| G[Grade de produção]
    V -. vista .-> G
```

- [Ambientes](../../game/Lar/Ambientes.cs) posiciona o chalé em (-1,8 m, 0,035 m, -4,65 m). O pequeno desnível do piso evita sobreposição com a grama. A porta está em X = 0 e Z = -0,65 m no mundo. Os vãos das janelas mostram a própria fazenda.
- [Passeio](../../game/Lar/Passeio.cs) aplica o movimento no plano XZ e consulta os obstáculos do terreno e da planta. A posição local é a posição da câmera menos a origem do chalé. Os olhos ficam a 1,55 m do terreno em pé e 0,78 m ao abaixar. Atravessar preserva altura, orientação, campo de visão e câmera.
- [PortaDaFazenda](../../game/Lar/PortaDaFazenda.cs) desliza duas folhas por proximidade em ambos os sentidos. A passagem é um vão na colisão da parede. As folhas são visuais. O arco e a varanda usam o mesmo sistema de movimento.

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

[Coleta](../../game/Lar/Coleta.cs) alterna a visibilidade entre marcação e bancada, árvore e toco, rocha e fragmentos. Os obstáculos mantêm o espaço de reposição. No passeio, a estação rural tem prioridade. Entre bancada e fontes vale a mais próxima dentro de 2,26 m no plano XZ. O inventário libera o cursor e bloqueia a caminhada.

## Máquinas da V0.20

[Extracao](../../game/Lar/Extracao.cs) posiciona duas bases fixas ao sul da bancada. O disco gira, o pistão sobe e desce e a barra verde indica a fração de ciclo de cada máquina. A tecla M no passeio enquadra os postos e o estoque. E atua no alvo mais próximo.
