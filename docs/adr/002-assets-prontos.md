# ADR 002 · Reutilizar modelos de cenário

**Status** — Aceito. Experimentos da V0.9 à V0.13. [System Design](../arquitetura/system-design.md)

## Contexto e alternativas

Modelar cada objeto permite controlar a silhueta, mas exige trabalho para cada peça. Importar coleções inteiras aumenta o volume de arquivos e o trabalho de revisão. O jogo precisa de objetos familiares e de personagens reconhecíveis.

## Decisão e motivo

Pesquisar primeiro peças reutilizáveis para cenário e mobiliário. Incorporar apenas os modelos escolhidos, com origem e licença documentadas. Ajustar escala e paleta no Godot. Preservar os Mochis e detalhes próprios. Os [kits incorporados](../arquitetura/gerenciamento-de-assets.md) usam CC0.

## Consequências e evidência

O projeto assume a revisão de escala, colisão, materiais e redistribuição. Compare o jardim [com o kit](../v0.9-jardim.png) e [sem o kit](../v0.9-sem.png). A V0.13 aplica a abordagem aos [interiores](../v0.13-cozinha.png). A economia de horas de modelagem continua sendo uma hipótese. O [ADR 003](003-direcao-low-poly.md) trata do desempenho.

**Reavaliar** uma peça quando a adaptação custar mais que fazê-la ou quando ela prejudicar a identificação de uma interação.
