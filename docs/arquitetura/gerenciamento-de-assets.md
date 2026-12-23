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

**Criações do projeto.** Os personagens usam [Mochis.glb](../../game/Modelos/Mochis.glb). O chalé, os emblemas solares, a pata, a rampa e o trenzinho são peças próprias. As quatro imagens do [menu](../../game/Capas) são capturas da V0.10. A [nova planta](renderizacao.md) reutiliza o Furniture Kit sem novos downloads. Os GLBs históricos Banco, Janela e Cozinha permanecem no diretório. A presença de um arquivo na pasta por si só não indica uso na cena atual.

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
