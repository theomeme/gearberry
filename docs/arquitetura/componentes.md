# Componentes e bibliotecas

[System Design](system-design.md) · [ADR 001](../adr/001-godot-csharp.md)

## O que roda

| Dependência | Uso no projeto | Fonte local |
| --- | --- | --- |
| Godot 4.8 .NET e API Godot em C# | Nós, cenas, entrada, áudio, interface, câmeras, shaders e renderização. A ampliação por FSR vem do próprio motor | [project.godot](../../game/project.godot) |
| Godot.NET.Sdk 4.8.0 e .NET 10 | Compilação do projeto C# para net10.0 | [FazendaPets.csproj](../../game/FazendaPets.csproj) |
| Bibliotecas padrão .NET | System.Collections.Generic e LINQ para a rede, System.Text.Json e System.IO para a partida | [Energia.cs](../../game/Lar/Energia.cs) e [Partida.cs](../../game/Lar/Partida.cs) |
| GDScript do Godot | Painel global F3 e testes que dirigem a cena | [Desempenho.gd](../../game/Desempenho.gd) e [testes](../../testes) |
| Kenney, Quaternius e KayKit | Coleções de modelos locais CC0, com procedência por arquivo | [Inventário de assets](gerenciamento-de-assets.md) |
| Oficina de sons, em C# com a biblioteca padrão | Gera os WAVs do jogo antes de ele rodar. Não acompanha o jogo e não declara pacotes | [Sons.csproj](../../sons/Sons.csproj) e [guia](../../sons/README.md) |

O projeto do jogo não declara pacotes adicionais via `PackageReference`. O [lançador macOS](../../Jogar.command) usa zsh, dotnet e Godot, além de unzip para versões arquivadas. Python 3 executa o [arquivador](../../versoes/salvar.py). Mermaid serve à documentação.

## Cena principal

```mermaid
flowchart TD
    R[Raiz do Godot] --> A[Desempenho - autoload]
    R --> J[Jogo]
    J --> C[Casa]
    J --> K[Capa - Camera3D]
    J --> M[Menu - CanvasLayer]
    C --> P[Exterior - Passeio]
    P --> W[Carpintaria e fontes]
    P --> PV[PreviaEstufa]
    D --> PO[Posicionamento]
    D --> TU[Editor de redes] --> MT[MapaTubos - água, coleta e mina]
    H1 --> AD[Adutora - MultiMesh]
    P --> EX[Serraria e Pedreira]
    P --> MI[Máquinas da mina - uma por instância]
    P --> EM[EsteirasMina - MultiMesh]
    P --> GA[Galpões - malha única e ponte]
    P --> CT2[Campos de trigo - MultiMesh e pórtico]
    P --> AN[Anexo do moinho]
    D --> N[Inventario - painel]
    D --> HUD[HudPasseio] --> E[Interacao - cartão]
    P --> O[Olhar - Camera3D]
    P --> H1[HortaSolar]
    H1 --> T[Terminal]
    H1 --> AL[AlaOeste - MultiMesh] --> AQ[AguaReservatorios]
    H1 --> L[Logistica - esteiras e ramais]
    C --> D[Fazenda - CanvasLayer] --> CT[Central - painel]
    H1 --> B[Celeiro] --> X[Expedicao]
    C --> H[Chale]
    C --> S[SalaDosPets]
    C --> Q[QuintalSolar]
    C --> V[GradeSolar - Camera3D da vista aérea]
    P --> PG[Paisagem - colinas, vegetação, casas e nuvens]
    P --> PD[Mato - MultiMesh]
    P --> CV[Chuva - MultiMesh]
    P --> FE[Feira - barraca, lousas e fregueses]
    P --> LJ[Loja - carrinho, miniaturas e quem atende]
    P --> JD[Jardim - um MultiMesh por enfeite e faixa]
    P --> LG[Lagoa - água, leito, plantas e peixes]
    S --> AC[Registro, cano de vidro e tigela]
    S --> MS[Mesa e portinhola]
    D --> CO[Comandos - painel F1]
    D --> VT[Vitrine - painel da loja]
    C --> SO[Som - fundos, vozes, toques e sinais]
    SO --> OV[Ouvinte - AudioListener3D]
```

Árvore parcial. [Jogo.tscn](../../game/Lar/Jogo.tscn) instancia [Casa.tscn](../../game/Lar/Casa.tscn). [Casa.cs](../../game/Lar/Casa.cs) monta os filhos em execução. Para inspecioná-los, abra a árvore **Remota** com o jogo rodando.

| Componente | Responsabilidade e limite |
| --- | --- |
| [Menu](../../game/Lar/Menu.cs) e [PainelMenu](../../game/Lar/PainelMenu.cs) | Menu, pausa, preferências e partida. O menu continua processando com a árvore pausada. Também escolhe a escala do cenário. [ADR 024](../adr/024-nitidez.md). |
| Casa | Coordena entrada, montagem do chalé, porta, atualização dos pets e captura da sessão. |
| [VistaAerea](../../game/Lar/VistaAerea.cs) | Câmera única da construção. Converte tela em terreno, enquadra, gira e aproxima. [PainelConstrucao](../../game/Lar/PainelConstrucao.cs) monta a interface em volta dela. [ADR 022](../adr/022-vista-aerea.md). |
| [PlantaBaixa](../../game/Lar/PlantaBaixa.cs) | Pisos e móveis da casa em C# puro. Passeio, Partida e testes consultam a mesma planta. [ADR 020](../adr/020-planta-da-casa.md). |
| [Paisagem](../../game/Lar/Paisagem.cs), [Prado](../../game/Lar/Prado.cs) e [Clima](../../game/Lar/Clima.cs) | Horizonte, mato e tempo. Só desenham. A chuva vem da Fazenda. [ADR 021](../adr/021-cenario-continuo.md). |
| [Bebedouro](../../game/Lar/Bebedouro.cs) | Tigela, percurso da água e rodízio em C# puro. [ADR 023](../adr/023-agua-na-casa.md). |
| [Posicionamento](../../game/Lar/Posicionamento.cs) | Passeio consulta o espaço e DemoSolar controla prévia e confirmação. Terreno em Logistica.cs guarda a posição e a orientação. [Obstaculos](../../game/Lar/Obstaculos.cs) diz o que o terreno permite, e [Area](../../game/Lar/Area.cs) compara retângulos em C# puro. [ADR 013](../adr/013-posicionamento.md). |
| [Galpao](../../game/Lar/Galpao.cs) | Vagas, balcão e ponte rolante em C# puro. [Pavilhao](../../game/Lar/Pavilhao.cs) desenha o prédio, a carga e as passagens. [ADR 025](../adr/025-galpao-de-vidro.md). |
| [Lavoura](../../game/Lar/Lavoura.cs) | Crescimento, colheita e caçamba em C# puro. [Plantio](../../game/Lar/Plantio.cs) desenha o campo, o pórtico e o anexo do moinho. [ADR 027](../adr/027-trigo-e-moinho.md). |
| [Verticais](../../game/Lar/Verticais.cs) | Aparência da torre de cultivo e do silo. As regras ficam em Industria e a energia vem de Fazenda. [ADR 026](../adr/026-torre-de-cultivo.md). |
| [Mesa](../../game/Lar/Mesa.cs) | Comida, horário do lanche e metas em C# puro. [MesaDosMochis](../../game/Lar/MesaDosMochis.cs) desenha a mesa e conduz os quatro Mochis. [ADR 028](../adr/028-mesa-dos-mochis.md). |
| [Feira](../../game/Lar/Feira.cs) | Pedidos, banca, prazo, pagamento e desistência em C# puro. [Barraca](../../game/Lar/Barraca.cs) desenha a banca, as lousas e os Mochis da vila. [Praca](../../game/Lar/Praca.cs) define o terreno e o espaço do pátio, e [PainelFeira](../../game/Lar/PainelFeira.cs) mostra as encomendas. [ADR 030](../adr/030-feira.md). |
| [Decoracao](../../game/Lar/Decoracao.cs) | Preços, medidas, estoque e lugar de cada enfeite em C# puro. [Loja](../../game/Lar/Loja.cs) desenha o carrinho, e [PainelLoja](../../game/Lar/PainelLoja.cs) vende e aceita de volta. [Enfeites](../../game/Lar/Enfeites.cs) desenha o jardim, e [Jardinagem](../../game/Lar/Jardinagem.cs) coloca, move e guarda. [ADR 032](../adr/032-loja-de-enfeites.md). |
| [Nado](../../game/Lar/Nado.cs) | Fundo do lago, altura dos olhos e ritmo de quem está na água, em C# puro. [Banho](../../game/Lar/Banho.cs) liga essa regra ao Passeio, e [Lagoa](../../game/Lar/Lagoa.cs) desenha o lago. [ADR 031](../adr/031-lago-nadavel.md). |
| [Foco](../../game/Lar/Foco.cs) e [HudPasseio](../../game/Lar/HudPasseio.cs) | Passeio resolve o alvo. DemoSolar apresenta os comandos e o estado em uma camada de interface. [ADR 012](../adr/012-foco.md). |
| [Escuta](../../game/Lar/Escuta.cs), [Ambiencia](../../game/Lar/Ambiencia.cs) e [Mistura](../../game/Lar/Mistura.cs) | O que se ouve, onde e em que volume, em C# puro. Leem a Fazenda e não a alteram. [SomDaFazenda](../../game/Lar/SomDaFazenda.cs) toca o resultado, e [Ouvido](../../game/Lar/Ouvido.cs) informa o piso, o céu e o lugar das máquinas fixas. [ADR 029](../adr/029-som.md). |
| [DemoSolar](../../game/Lar/DemoSolar.cs) | Classe C# que liga a interface à Fazenda e atualiza [QuintalSolar](../../game/Lar/QuintalSolar.cs), responsável pela representação da grade. |
| [Central](../../game/Lar/Central.cs) | Regras em C# puro. [PainelTorre](../../game/Lar/PainelTorre.cs) integra comandos e monitor na classe DemoSolar. [Terminal](../../game/Lar/Terminal.cs) exibe as luzes e o estoque. [ADR 008](../adr/008-central-da-torre.md). |
| [Inventario](../../game/Lar/Inventario.cs) | Receitas, saldos, prazos e ciclos em C# puro. [Extracao](../../game/Lar/Extracao.cs) representa os postos do [ADR 011](../adr/011-extracao.md). [Coleta](../../game/Lar/Coleta.cs) registra as fontes e mostra a reposição. [PainelInventario](../../game/Lar/PainelInventario.cs) apresenta as ações. [ADR 010](../adr/010-materiais.md). |
| [Logistica](../../game/Lar/Logistica.cs) | Ciclos, seleção de origem e reservas. [Esteiras](../../game/Lar/Esteiras.cs) e [SetorCultivo](../../game/Lar/SetorCultivo.cs) desenham o mundo. [PainelLogistica](../../game/Lar/PainelLogistica.cs) integra a torre. [ADR 009](../adr/009-logistica-modular.md). |
| [Celeiro](../../game/Lar/Celeiro.cs) | Estoque, espera e alternância em C# puro. [Expedicao](../../game/Lar/Expedicao.cs) representa a saída na fachada. [ADR 007](../adr/007-celeiro.md). |
| [Irrigacao](../../game/Lar/Irrigacao.cs) | Simulação em C# da montagem, transporte, reserva e ciclo da estufa. [HortaSolar](../../game/Lar/HortaSolar.cs) desenha o estado no mapa. [ADR 006](../adr/006-irrigacao-no-mapa.md). |
| [Fazenda](../../game/Lar/Energia.cs) | Regras de energia, máquinas, ligações, entregas, créditos e pedidos. Pode ser exercitada fora do Godot. |
| [Passeio](../../game/Lar/Passeio.cs) | Herda de [Jardim](../../game/Lar/Jardim.cs). Controla a câmera de caminhada e os obstáculos de toda a fazenda, incluindo os cômodos. [Campo](../../game/Lar/Campo.cs) constrói o terreno. |
| [SalaDosPets](../../game/Lar/SalaDosPets.cs) | Usa [Rotina](../../game/Lar/Rotina.cs) para o ciclo de alimentação e [Pet](../../game/Lar/Pet.cs) para representar os Mochis. [AguaDaCasa](../../game/Lar/AguaDaCasa.cs) mostra a água chegando e [Trajeto](../../game/Lar/Trajeto.cs) calcula a ida de cada Mochi à tigela. |

**Ponto de atenção.** A classe Casa conhece vários sistemas. Ao mudar uma receita, comece por Fazenda e pelos testes de domínio. Ao mudar a aparência de um tubo da grade, comece por QuintalSolar. Isso mantém as regras testáveis sem abrir uma janela.

## Rede de irrigação da V0.23

[MapaTubos](../../game/Lar/MapaTubos.cs) usa Control e a API de desenho do Godot. [Tubulacao](../../game/Lar/Tubulacao.cs) usa coleções do .NET e independe da cena. [TubosCampo](../../game/Lar/TubosCampo.cs) usa primitivas e MultiMesh do Godot. As dependências e as bibliotecas de modelos permanecem as mesmas. Ver [ADR 014](../adr/014-tubulacoes.md).

## Esteiras da V0.24

[MapaTubos](../../game/Lar/MapaTubos.cs) controla dois modos. [RedeCampo](../../game/Lar/Tubulacao.cs) reúne traçado, corte e busca. [RedeEsteiras](../../game/Lar/Logistica.cs) define a doca e as saídas. [Esteiras](../../game/Lar/Esteiras.cs) interpola as caixas e [SetorCultivo](../../game/Lar/SetorCultivo.cs) exibe a reserva de cada módulo. Sem novas dependências. Ver [ADR 015](../adr/015-esteiras.md).

## Fila física da V0.25

[Logistica](../../game/Lar/Logistica.cs) decide a posição de cada caixa em C# puro. [Esteiras](../../game/Lar/Esteiras.cs) desenha faixas, rotores, caixas e alertas. O shader próprio [Correia](../../game/Lar/Correia.gdshader) move a superfície. Sem novas dependências. Ver [ADR 016](../adr/016-fila-fisica.md).

## Mina da V0.26

Descreve a versão arquivada. Os postos fixos da mina deram lugar à indústria da V0.27, abaixo.

[Inventario](../../game/Lar/Inventario.cs) guarda materiais, receitas e as seis máquinas. [Extracao](../../game/Lar/Extracao.cs) monta a base comum dos postos e atualiza o movimento. [Mina](../../game/Lar/Mina.cs) desenha as quatro máquinas novas e define o pátio. [PainelInventario](../../game/Lar/PainelInventario.cs) divide a bancada em carpintaria e mineração. Sem novas dependências. Ver [ADR 017](../adr/017-mineracao.md).

## Indústria da V0.27

[Industria](../../game/Lar/Industria.cs) contém máquinas, rede com sentido e itens em C# puro. Ela herda o traçado de `RedeCampo`, em [Tubulacao](../../game/Lar/Tubulacao.cs). [Inventario](../../game/Lar/Inventario.cs) mantém receitas, custos, serraria e pedreira. [Mina](../../game/Lar/Mina.cs) cria e remove os modelos conforme a lista de máquinas e verifica os obstáculos. [EsteirasMina](../../game/Lar/EsteirasMina.cs) desenha as faixas e cada item. [Posicionamento](../../game/Lar/Posicionamento.cs) atende estufas e máquinas, e [MapaMina](../../game/Lar/MapaMina.cs) acrescenta a camada **L** ao editor de tubos e esteiras. Sem novas dependências. Ver [ADR 018](../adr/018-industria-modular.md).

## Pesquisa da V0.28

[Pesquisa](../../game/Lar/Pesquisa.cs) contém custos, ordem e efeitos ligáveis em C# puro. `Fazenda` soma a inspiração nas entregas e debita os dois custos. [Industria](../../game/Lar/Industria.cs) ganha separadores e esteiras elevadas como um segundo nível da mesma rede. [PainelPesquisa](../../game/Lar/PainelPesquisa.cs) acrescenta a página **U** à central da torre. [PonteMina](../../game/Lar/PonteMina.cs) define as medidas da elevada, a subida e os limites do passeio, e [EsteirasMina](../../game/Lar/EsteirasMina.cs) a desenha. Sem novas dependências. Ver [ADR 019](../adr/019-pesquisa.md).

## Cenário, vista aérea e água da V0.29

- **Construção.** [DemoSolar](../../game/Lar/DemoSolar.cs) recebe teclado e mouse e repassa os gestos a [VistaAerea](../../game/Lar/VistaAerea.cs). [MapaTubos](../../game/Lar/MapaTubos.cs) e [MapaMina](../../game/Lar/MapaMina.cs) desenham os trechos na posição real das peças. [PainelTubos](../../game/Lar/PainelTubos.cs) abre cada rede e [Posicionamento](../../game/Lar/Posicionamento.cs) atende obras a pé e vistas de cima. O shader próprio [Grade](../../game/Lar/Grade.gdshader) mostra os metros no terreno.
- **Interface.** [Icones](../../game/Lar/Icones.cs) contém os desenhos em SVG no próprio código. [Comandos](../../game/Lar/Comandos.cs) reúne as teclas em um painel usado na fazenda e no menu.
- **Cenário.** [Passeio](../../game/Lar/Passeio.cs) cria [Paisagem](../../game/Lar/Paisagem.cs), [Prado](../../game/Lar/Prado.cs) e [Clima](../../game/Lar/Clima.cs). Os shaders próprios [Ceu](../../game/Lar/Ceu.gdshader), [Nuvens](../../game/Lar/Nuvens.gdshader) e [Chuva](../../game/Lar/Chuva.gdshader) recebem a mesma transição de tempo.
- **Casa.** [PlantaBaixa](../../game/Lar/PlantaBaixa.cs) decide por onde se passa. [Bebedouro](../../game/Lar/Bebedouro.cs) decide quando a água chega e quem bebe. [AguaDaCasa](../../game/Lar/AguaDaCasa.cs) e [Trajeto](../../game/Lar/Trajeto.cs) mostram o resultado.
- **Testes.** [cenario.gd](../../testes/cenario.gd) percorre a varanda e compara o que se vê com o que bloqueia. Os roteiros `aerea`, `agua` e `carinho` ficam em [solar.gd](../../testes/solar.gd).

Sem novas dependências. Ver os ADRs [020](../adr/020-planta-da-casa.md), [021](../adr/021-cenario-continuo.md), [022](../adr/022-vista-aerea.md), [023](../adr/023-agua-na-casa.md) e [024](../adr/024-nitidez.md).

## Galpão, torre, trigo e mesa da V0.30

- **Regras.** [Galpao](../../game/Lar/Galpao.cs), [Lavoura](../../game/Lar/Lavoura.cs) e [Mesa](../../game/Lar/Mesa.cs) não conhecem o Godot. [Industria](../../game/Lar/Industria.cs) guarda galpões e campos ao lado das máquinas, decide o espaço de cada obra e leva os itens até as portas. [Inventario](../../game/Lar/Inventario.cs) reúne custos e receitas em uma tabela só, com a segunda receita do forno e da padaria. [Fazenda](../../game/Lar/Energia.cs) cobra, devolve e calcula a sobra de energia.
- **Modelos.** [Molde](../../game/Lar/Molde.cs) funde as peças paradas de um modelo em uma malha com a cor de cada peça nos vértices. O galpão, a torre, o silo e o pórtico passam por ele. O shader próprio [Trigo](../../game/Lar/Trigo.gdshader) faz crescer, amadurecer, balançar e cortar as hastes sem refazer a malha.
- **Construção.** [Posicionamento](../../game/Lar/Posicionamento.cs) trata dez peças em duas páginas, o arraste do campo e as vagas do galpão. [PainelConstrucao](../../game/Lar/PainelConstrucao.cs) fotografa os modelos para os cartões ao abrir o jogo.
- **Passeio.** [Visitas](../../game/Lar/Visitas.cs) contém os atalhos e define quando o HUD mostra galpão ou cultivo. **M** passa pela extração, pela mina e pela porta de cada galpão.
- **Testes.** [construcoes.gd](../../testes/construcoes.gd) tem os roteiros `galpao`, `trigo` e `mesa`. A parte `construcoes` de [cenario.gd](../../testes/cenario.gd) compara o que se vê com o que bloqueia em volta das obras novas.

Sem novas dependências. Ver os ADRs [025](../adr/025-galpao-de-vidro.md), [026](../adr/026-torre-de-cultivo.md), [027](../adr/027-trigo-e-moinho.md) e [028](../adr/028-mesa-dos-mochis.md).

## Som da V0.31

- **Regras.** [Escuta](../../game/Lar/Escuta.cs) compara a Fazenda com o quadro anterior e devolve toques e sons contínuos. `Elenco`, no mesmo arquivo, escolhe as 14 fontes mais fortes. [Ambiencia](../../game/Lar/Ambiencia.cs) decide onde o jogador está, o fundo de cada lugar, o que a natureza faz e o ritmo dos passos. Nenhuma delas conhece o Godot.
- **Mesa.** [Mistura](../../game/Lar/Mistura.cs) lista os 101 sons com arquivo, volume, alcance e pista. Para mudar o volume de um som, comece por ela.
- **Saída.** [SomDaFazenda](../../game/Lar/SomDaFazenda.cs) é um nó de Casa com 7 camadas de fundo, 14 vozes contínuas e 6 de reserva para as que estão sumindo, 14 toques no mundo e 5 sinais. As [pistas](../../game/default_bus_layout.tres) do Godot têm os volumes, os filtros das paredes e um limitador em −1 dB.
- **Comandos.** Os painéis chamam `Sinal` para um aviso e `Agir` para um gesto no mundo. Se um comando pede mais de um, toca o de maior peso. Os botões respondem sozinhos, inclusive os de telas criadas depois.
- **Arquivos.** A [oficina](../../sons/README.md) grava os WAVs em [game/Sons](../../game/Sons), e o Godot os compacta ao importar. O [lançador](../../Jogar.command) importa os que faltarem.
- **Testes.** [som.gd](../../testes/som.gd) tem os roteiros `menu`, `comandos`, `maquinas` e `mundo`. Sem nome, ele roda os quatro e exige que todos os sons da mesa tenham tocado.

[Sons.cs](../../game/Sons.cs) continua só nas cenas históricas. Sem novas dependências no jogo. Ver o [ADR 029](../adr/029-som.md).

## Feira e lago da V0.32

- **Regras.** [Feira](../../game/Lar/Feira.cs) e [Nado](../../game/Lar/Nado.cs) não conhecem o Godot. [Industria](../../game/Lar/Industria.cs) leva os itens até a porta da feira, como faz com a mesa, e guarda na bancada o que não couber. [Fazenda](../../game/Lar/Energia.cs) avança a feira no passo fixo e soma os créditos.
- **Pátio.** [Praca](../../game/Lar/Praca.cs) nivela o terreno depois da porteira e diz por onde se anda. [Barraca](../../game/Lar/Barraca.cs) monta a construção e põe cada freguês no lugar que o relógio dele indica. Por isso a cena continua do mesmo ponto depois de uma pausa ou de reabrir a partida.
- **Interface.** [PainelFeira](../../game/Lar/PainelFeira.cs) abre com **O**. O cartão de **E** no balcão, o bloco do HUD e o botão **Ir à feira** usam o mesmo estado. A vista aérea mostra a entrada da feira na camada **L**.
- **Água.** [Banho](../../game/Lar/Banho.cs) é a parte do Passeio que trata o jogador dentro do lago. [Lagoa](../../game/Lar/Lagoa.cs) usa quatro shaders próprios: [Agua](../../game/Lar/Agua.gdshader) para a superfície vista dos dois lados, [Leito](../../game/Lar/Leito.gdshader) para o fundo com luz ondulante, [Corrente](../../game/Lar/Corrente.gdshader) para o balanço de plantas e peixes e [Mergulho](../../game/Lar/Mergulho.gdshader) para o véu sobre a vista.
- **Som.** [Mistura](../../game/Lar/Mistura.cs) passou a 116 sons, com 15 novos. `SomDaFazenda` ganhou uma oitava camada de fundo, para quem está debaixo da água.
- **Testes.** [feira.gd](../../testes/feira.gd) tem os roteiros `feira` e `lago`. [som.gd](../../testes/som.gd) ganhou roteiros com os mesmos nomes, e a parte `colisao` de [cenario.gd](../../testes/cenario.gd) mede o pátio.

Sem novas dependências. Ver os ADRs [030](../adr/030-feira.md) e [031](../adr/031-lago-nadavel.md).

## Loja de enfeites da V0.33

- **Regras.** [Decoracao](../../game/Lar/Decoracao.cs) não conhece o Godot. Tem os preços, as medidas de cada enfeite, o estoque e o que está no terreno. [Fazenda](../../game/Lar/Energia.cs) compra, devolve, coloca e recolhe. [Industria](../../game/Lar/Industria.cs) recusa um enfeite em portas e esteiras, e recusa obras sobre um enfeite.
- **Loja.** [Loja](../../game/Lar/Loja.cs) é a parte do Passeio que monta o carrinho, as miniaturas com preço e quem atende. [PainelLoja](../../game/Lar/PainelLoja.cs) é a vitrine aberta com **E**. O cartão de foco e a vista 19 levam ao mesmo balcão.
- **Modelos.** [Enfeites](../../game/Lar/Enfeites.cs) monta as oito peças e as coloca no terreno. A loja, as fichas das obras e a prévia usam as mesmas malhas. O shader próprio [Chafariz](../../game/Lar/Chafariz.gdshader) move a água com o relógio da fazenda.
- **Construção.** [Jardinagem](../../game/Lar/Jardinagem.cs) é a página de enfeites: colocar, levantar, arrastar, fazer filas e guardar. A mira, a prévia e a barra continuam em [Posicionamento](../../game/Lar/Posicionamento.cs) e [PainelConstrucao](../../game/Lar/PainelConstrucao.cs). [Obstaculos](../../game/Lar/Obstaculos.cs) confere árvores, água, inclinação e estruturas.
- **Som.** [Escuta](../../game/Lar/Escuta.cs) trata cada chafariz como uma fonte contínua, com a água de um tubo que já existia. Nenhum som novo foi criado.
- **Testes.** [loja.gd](../../testes/loja.gd) tem os roteiros `compra`, `enfeites`, `esteiras` e `chuva`. [som.gd](../../testes/som.gd) ganhou o roteiro `loja`, e a parte `enfeites` de [cenario.gd](../../testes/cenario.gd) caminha até o balcão e mede a colisão das oito peças.

Sem novas dependências. Ver o [ADR 032](../adr/032-loja-de-enfeites.md).
