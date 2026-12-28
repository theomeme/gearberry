# Gerenciamento de assets

[System Design](system-design.md) · [ADR 002](../adr/002-assets-prontos.md) · [ADR 003](../adr/003-direcao-low-poly.md)

## Bibliotecas visuais da V0.20

Os modelos de terceiros listados aqui usam **CC0 1.0**. São arquivos GLB locais em [game/Modelos](../../game/Modelos). Os registros de origem abaixo incluem os links dos autores e, quando aplicável, os espelhos de distribuição.

| Autor e pacote | Conteúdo incorporado | Uso e procedência |
| --- | --- | --- |
| Kenney · Factory Kit 3.0 | Esteiras, junção, máquina e caixa | [Arquivos e adaptações](../../game/Modelos/Factory/README.md) · [CC0](../../game/Modelos/Factory/License.txt) |
| Kenney · Nature Kit | 4 modelos de árvores e pedras, com reutilização na [coleta](../../game/Lar/Coleta.cs) | [Origem](../../game/Modelos/NatureKit.md) · [Jardim](../../game/Lar/Jardim.cs) |
| Quaternius · Barn e Crops | Celeiro e canteiros | [Origem de cada modelo](../../game/Modelos/Fazenda.md) · [Passeio](../../game/Lar/Passeio.cs) |
| Kay Lousberg · KayKit Medieval Hexagon | Moinho, poço e nuvens | [Conversão para GLB](../../game/Modelos/Fazenda.md) · [Licença](../../game/Modelos/KayKit-LICENSE.txt) |
| Kenney · Furniture Kit 2.0 | 26 modelos para a casa e a sala dos Mochis | [Origem](../../game/Modelos/Kenney/README.md) · [Licença](../../game/Modelos/Kenney/License.txt) · [Mobiliario](../../game/Lar/Mobiliario.cs) |

**Criações do projeto.** Os personagens usam [Mochis.glb](../../game/Modelos/Mochis.glb). O chalé, os emblemas solares, a pata, a rampa e o trenzinho são peças próprias. As seis imagens do [menu](../../game/Capas) são capturas da V0.30. As cinco da V0.29 estão no [ZIP dessa versão](../../versoes/V0.29.zip). As quatro da V0.10 continuam na pasta como histórico, sem uso no jogo. A [nova planta](renderizacao.md) reutiliza o Furniture Kit sem novos downloads. Os GLBs históricos Banco, Janela e Cozinha permanecem no diretório. A presença de um arquivo na pasta por si só não indica uso na cena atual.

A V0.15 reutiliza o poço do KayKit e os canteiros de Quaternius. [HortaSolar](../../game/Lar/HortaSolar.cs) usa as primitivas do projeto para bomba, painel, adutora, tanque, aspersores, coletor e plantas. A estufa de [Jardim](../../game/Lar/Jardim.cs) ganhou entrada no passeio integrado. Nenhum pacote novo.

## Como avaliar uma nova peça

1. Registre autor, pacote, versão disponível, URL, licença e arquivos escolhidos. Guarde os avisos de licença. Confirme permissão de redistribuição no ZIP antes de incorporar a peça. Mantenha [referências visuais](../referencias) separadas.
2. Importe apenas os modelos e texturas necessários. Confira a importação no Godot. Em Mobiliario, os limites da malha (AABB) orientam o alinhamento ao chão e a escala. As cores são ajustadas por instância.
3. Compare com uma peça próxima na altura dos olhos. Verifique paleta, proporção, contato com o piso, leitura da passagem e colisão. Os obstáculos de movimentação precisam acompanhar a geometria visual.
4. Repita a rota e o [teste de desempenho](performance.md). Se piorar, isole geometria, materiais ou sombras antes de concluir o motivo. Atualize este inventário e o registro de origem junto com os arquivos.

Na V0.16, [Expedicao](../../game/Lar/Expedicao.cs) acrescenta prateleiras, caixas e esteira com primitivas locais ao [celeiro de Quaternius](../../game/Modelos/Fazenda.md). O modelo e as dependências permanecem iguais.

A V0.17 reutiliza o moinho do KayKit e acrescenta o [terminal](../../game/Lar/Terminal.cs) com primitivas do projeto, sem novos pacotes ou alterações nos GLBs.

Na V0.20, a equipe do projeto criou os dois postos em [Extracao.cs](../../game/Lar/Extracao.cs) com formas de [Oficina.cs](../../game/Lar/Oficina.cs). A entrega preserva as bibliotecas e licenças externas existentes.

## V0.24 · Reuso

O [Factory Kit 3.0](../../game/Modelos/Factory/README.md) de Kenney fornece retas e distribuidores da coleta manual. Os tanques usam as primitivas e os materiais de HortaSolar. Nenhum novo arquivo de modelo ou textura foi importado.

## V0.25 · Reuso

A faixa animada é um shader do projeto e os rotores e alertas são primitivas locais. As caixas, retas e distribuidores continuam vindo do [Factory Kit 3.0](../../game/Modelos/Factory/README.md). Nenhum novo arquivo de modelo ou textura foi importado.

## V0.26 · Máquinas da mina

A equipe do projeto criou perfuratriz, draga, forno, montadora e motores em [Mina.cs](../../game/Lar/Mina.cs) com as formas de [Oficina.cs](../../game/Lar/Oficina.cs). Nenhum novo arquivo de modelo ou textura foi importado.

## V0.27 · Esteiras e entrada do inventário

As esteiras da mina reutilizam `conveyor-long-sides.glb`, do pacote Factory já registrado acima, e o shader próprio [Correia](../../game/Lar/Correia.gdshader). Portas, funil da bancada, marcos da jazida e itens usam primitivas do projeto. Nenhum novo arquivo de modelo ou textura foi importado.

## V0.28 · Portais e esteira elevada

Portais do separador, escada, corrimãos e piso de vidro usam primitivas do projeto. A correia elevada reutiliza `conveyor-long-sides.glb` e o shader próprio [Correia](../../game/Lar/Correia.gdshader). Nenhum novo arquivo de modelo ou textura foi importado.

## V0.29 · Paisagem, clima e ícones

Nenhum novo arquivo de modelo ou textura de terceiros foi importado.

| Conteúdo | Origem | Arquivos |
| --- | --- | --- |
| Colinas, serras, casas, estrada, cerca e porteira | Malhas criadas pelo projeto | [Paisagem.cs](../../game/Lar/Paisagem.cs) |
| Bosques, pomares e ciprestes | `tree_oak.glb` e `tree_pine.glb`, do [Nature Kit](../../game/Modelos/NatureKit.md), com cor por instância | [Paisagem.cs](../../game/Lar/Paisagem.cs) |
| Moinhos distantes e nuvens | `building_windmill_red.glb` e `cloud_big.glb`, do [KayKit](../../game/Modelos/Fazenda.md) | [Paisagem.cs](../../game/Lar/Paisagem.cs) |
| Mato e flores | Malhas criadas pelo projeto | [Prado.cs](../../game/Lar/Prado.cs) |
| Céu, nuvens, chuva e grade do terreno | Shaders do projeto | [Ceu](../../game/Lar/Ceu.gdshader), [Nuvens](../../game/Lar/Nuvens.gdshader), [Chuva](../../game/Lar/Chuva.gdshader) e [Grade](../../game/Lar/Grade.gdshader) |
| Ícones da interface | SVG desenhado pelo projeto, no próprio código | [Icones.cs](../../game/Lar/Icones.cs) |
| Registro, cano, medidor e jato da casa | Primitivas do projeto | [AguaDaCasa.cs](../../game/Lar/AguaDaCasa.cs) |
| Fotos do menu | Capturas do jogo em 1920 × 1080 | Substituídas na V0.30, abaixo |

Os GLBs permanecem intactos. As cópias com cor própria existem apenas na memória. Se o cenário mudar de forma visível, refaça as fotos do menu a partir da versão nova.

## V0.30 · Galpão, cultivo e mesa

Nenhum novo arquivo de modelo ou textura de terceiros foi importado.

| Conteúdo | Origem | Arquivos |
| --- | --- | --- |
| Galpão, ponte rolante, balcões e vasos | Primitivas do projeto, fundidas em uma malha | [Pavilhao.cs](../../game/Lar/Pavilhao.cs) e [Molde.cs](../../game/Lar/Molde.cs) |
| Torre de cultivo e silo | Primitivas do projeto | [Verticais.cs](../../game/Lar/Verticais.cs) |
| Trigo, trilhos, pórtico e anexo do moinho | Malhas e shader do projeto | [Plantio.cs](../../game/Lar/Plantio.cs) e [Trigo](../../game/Lar/Trigo.gdshader) |
| Padaria | Primitivas do projeto | [Mina.cs](../../game/Lar/Mina.cs) |
| Mesa, portinhola, roletes, pães, tortas e morangos | Primitivas do projeto | [MesaDosMochis.cs](../../game/Lar/MesaDosMochis.cs) e [EsteirasMina.cs](../../game/Lar/EsteirasMina.cs) |
| Esteiras | `conveyor-long-sides.glb`, do pacote Factory já registrado acima | [EsteirasMina.cs](../../game/Lar/EsteirasMina.cs) |
| Ícones novos | SVG desenhado pelo projeto | [Icones.cs](../../game/Lar/Icones.cs) |
| Fotos do menu | Capturas do jogo em 1920 × 1080 | [entrada](../../game/Capas/v0.30-entrada.png), [galpão](../../game/Capas/v0.30-galpao.png), [mochis](../../game/Capas/v0.30-mochis.png), [campo](../../game/Capas/v0.30-campo.png) e [moinho](../../game/Capas/v0.30-moinho.png). A do lago foi trocada na V0.32, abaixo |

O moinho do [KayKit](../../game/Modelos/Fazenda.md) continua intacto. O anexo é uma peça própria encostada nele.

## V0.31 · Sons

São 157 arquivos WAV em [game/Sons](../../game/Sons), com 11,7 MiB. O próprio projeto os criou por código, sem gravações, amostras ou pacotes de terceiros. Não há licença externa a registrar. O som de cada linha sai do arquivo indicado, e [pedido.txt](../../sons/pedido.txt) descreve um por um.

| Família | Conteúdo | Arquivos | Fonte |
| --- | --- | --- | --- |
| Ambiente | Vento, rajadas, seis pássaros, grilos, sapos, lago, chuva no campo, no telhado e no vidro, trovões, casa e estufa | 23 | [Ambiente.cs](../../sons/Ambiente.cs) |
| Máquinas | Motores, batidas, baldes, prensa, pás do moinho, fim de lote e encomenda | 28 | [Maquinas.cs](../../sons/Maquinas.cs) |
| Transporte | Esteira, itens, separador, ponte rolante, pórtico, grãos, água, colheita e caixas | 19 | [Transporte.cs](../../sons/Transporte.cs) |
| Jogador | Passos em cinco pisos, porta, ferramentas, obras, interruptores e sinais da interface | 49 | [Jogador.cs](../../sons/Jogador.cs) |
| Mochis | Vozes, comida, água, brinquedos, sino do lanche e conquistas | 38 | [Mochis.cs](../../sons/Mochis.cs) |

Regra para um som novo:

1. Descreva em `pedido.txt` o que se deve ouvir, com a classe e a duração.
2. Escreva a receita na família dele e rode `./sons/gerar.command`. A última linha precisa dizer `0 fora`.
3. Ouça na [página de escuta](../../sons/ouvir.html). A medida só pega defeitos técnicos.
4. Guarde o WAV e o `.import` que o Godot cria ao lado dele. O `.import` traz a compactação escolhida.

Se um dia uma gravação de terceiros entrar, registre autor, origem e licença nesta seção, como nos modelos. A [folha de ondas](../v0.31-sons.png) mostra oito exemplos, com o espectro de cada um. A foto de [Ajustes](../v0.31-ajustes.png) é uma captura do jogo.

## V0.32 · Feira e lago

Nenhum novo arquivo de modelo, textura ou som de terceiros foi importado.

| Conteúdo | Origem | Arquivos |
| --- | --- | --- |
| Barraca, lousas, roletes, carroça, cesta e bandeirinhas | Primitivas do projeto, fundidas em poucas malhas | [Barraca.cs](../../game/Lar/Barraca.cs) e [Molde.cs](../../game/Lar/Molde.cs) |
| Mochis da vila | Cópia em memória do Mochi branco de `Mochis.glb`, com outra tinta. O arquivo do modelo não muda | [Barraca.cs](../../game/Lar/Barraca.cs) |
| Terreno do pátio e cerca | Malhas criadas pelo projeto | [Praca.cs](../../game/Lar/Praca.cs) e [Paisagem.cs](../../game/Lar/Paisagem.cs) |
| Lago, plantas, peixes, bolhas, folhas e prainha | Malhas criadas pelo projeto | [Lagoa.cs](../../game/Lar/Lagoa.cs) |
| Superfície, fundo, balanço e véu da água | Shaders do projeto | [Agua](../../game/Lar/Agua.gdshader), [Leito](../../game/Lar/Leito.gdshader), [Corrente](../../game/Lar/Corrente.gdshader) e [Mergulho](../../game/Lar/Mergulho.gdshader) |
| Ícone da feira | SVG desenhado pelo projeto | [Icones.cs](../../game/Lar/Icones.cs) |
| Sons da feira e da água | Gerados por código, como os da V0.31 | [Feira.cs](../../sons/Feira.cs) e [Agua.cs](../../sons/Agua.cs) |
| Fotos do menu | Capturas do jogo em 1920 × 1080 | [feira](../../game/Capas/v0.32-feira.png) e [lago](../../game/Capas/v0.32-lago.png), que substitui a da V0.30 |

São 29 WAVs novos, 11 da feira e 18 da água. A pasta [game/Sons](../../game/Sons) passou a ter 186 arquivos, com 12,7 MiB. Os 157 da V0.31, já aprovados, continuam iguais byte a byte. Os novos foram medidos, e ninguém os ouviu ainda.

## V0.33 · Loja de enfeites

Nenhum novo arquivo de modelo, textura ou som de terceiros foi importado.

| Conteúdo | Origem | Arquivos |
| --- | --- | --- |
| Pedras, cerca, vaso, banco, lampião, arco, chafariz e estátua | Primitivas do projeto, fundidas em uma ou duas malhas por peça | [Enfeites.cs](../../game/Lar/Enfeites.cs) e [Molde.cs](../../game/Lar/Molde.cs) |
| Carrinho, etiquetas e placa | Primitivas do projeto | [Loja.cs](../../game/Lar/Loja.cs) |
| Mochi que atende | Cópia em memória do Mochi branco de `Mochis.glb`, com outra tinta e um chapéu de palha. O arquivo do modelo não muda | [Loja.cs](../../game/Lar/Loja.cs) e [Barraca.cs](../../game/Lar/Barraca.cs) |
| Água do chafariz | Shader do projeto | [Chafariz](../../game/Lar/Chafariz.gdshader) |
| Ícone da página de enfeites | SVG desenhado pelo projeto | [Icones.cs](../../game/Lar/Icones.cs) |
| Fotos das fichas e da vitrine | Tiradas dos próprios modelos ao abrir o jogo | [PainelConstrucao.cs](../../game/Lar/PainelConstrucao.cs) |

A água do chafariz toca `agua_tubo`, que já existia. A pasta [game/Sons](../../game/Sons) continua com 186 arquivos. As fotos do menu também não mudaram, porque a da feira olha para o outro lado do pátio.
