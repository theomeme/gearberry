# ADR 003 · Direção low poly nos interiores

**Status** — Aceito na V0.13. Aplicado ao horizonte e ao clima pelo [ADR 021](021-cenario-continuo.md) na V0.29. [System Design](../arquitetura/system-design.md)

## Contexto e alternativas

Na V0.12, a casa e a sala dos Mochis apresentavam quadros mais lentos que a entrada. Manter os modelos e mudar apenas a iluminação facilitaria isolar uma causa. Simplificar o conjunto permitiria verificar também a coerência visual com a fazenda.

## Decisão e motivo

Adotar o Furniture Kit, simplificar peças próprias e materiais, reduzir a oclusão ambiente e manter sombras solares com luzes locais sem sombras. Preservar personagens e sinais funcionais, como o alimentador. O objetivo é aproximar o custo das salas ao da entrada e manter a leitura das interações.

## Consequências e evidência

No [teste no M1](../desempenho-v0.13.md), o quadro médio da casa caiu de 37,89 para 16,91 ms. Nos Mochis caiu de 40,33 para 16,77 ms. A entrada ficou em 16,67 ms. O [percurso funcional](../arquitetura/performance.md) passou. A mudança conjunta impede atribuir o ganho a um único kit ou efeito.

**Reavaliar** se a leitura dos objetos piorar ou se o P95 aumentar de forma repetida em vistas comparáveis. Medir a travessia separadamente.
