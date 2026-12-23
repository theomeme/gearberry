# ADR 011 · Extração automática na clareira

**Status** — Aceito na V0.20. Complementa o [ADR 010](010-materiais.md). Estendido pelo [ADR 017](017-mineracao.md) na V0.26, que acrescenta quatro máquinas e receitas com insumos. [System Design](../arquitetura/system-design.md)

## Contexto e hipótese

Na V0.19, cada ampliação consome quatro tábuas e três pedras. A coleta manual se repete a cada expansão. A hipótese é que, depois do investimento inicial, a dupla produza o próximo lote completo sem novas visitas às fontes. Para aceitar, partir de estoque zerado após instalar as duas, salvar durante uma pausa local e construir a segunda estufa com o que foi produzido.

## Alternativas e custos

- Usar máquinas da grade aproveitaria a energia e o transporte existentes, mas exigiria definir conexões para madeira, tábuas e pedras.
- Criar uma cadeia de extração, armazenamento e serragem permitiria observar gargalos, com mais uma máquina e um estoque intermediário.
- Dois postos fixos com entrega direta permitem testar o ritmo de expansão. Essa escolha simplifica o transporte e limita a capacidade a uma unidade de cada tipo.

## Decisão e justificativa

A serraria inclui a coleta de madeira e entrega tábuas prontas. A pedreira entrega pedras. Ambas operam sem combustível e sem consumir o estoque manual. O investimento inicial equivale a uma estufa e cria uma escolha entre ampliar já ou obter um fluxo contínuo.

[Inventario](../../game/Lar/Inventario.cs) separa a receita de instalação do lote periódico. A simulação avança em passos de 0,25 s da fazenda. Cada máquina mantém instalação, atividade e progresso próprios. A vista 3D lê o estado, inclusive a fração de tempo entre passos para suavizar o movimento. O inventário permite controle remoto após a instalação.

## Consequências, evidências e revisão

A pausa local preserva o trabalho em curso e a pausa geral interrompe as duas. O jogador ainda escolhe quando e quantas estufas construir. O [protocolo](../arquitetura/performance.md) registra os testes. Rever os 12 segundos por lote depois de observar o tempo até dez estufas. Reavaliar a entrega direta se surgirem máquinas replicáveis ou rotas de materiais.
