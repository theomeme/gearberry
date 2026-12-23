# ADR 012 · Foco e interação em primeira pessoa

**Status** — Aceito na V0.21. Busca por células substituída pelo [ADR 013](013-posicionamento.md) na V0.22. [System Design](../arquitetura/system-design.md) · [Fluxo](../arquitetura/fluxo-de-dados.md)

## Contexto e hipótese

Na V0.20, dois objetos próximos disputavam E por distância e ordem de avaliação. Ao virar a câmera, o jogador ainda podia acionar uma máquina atrás dele. A hipótese é que um marcador com a ação explícita permita prever o efeito de E. O teste exige selecionar rocha e bancada do mesmo ponto, impedir a instalação da bomba de costas e atualizar o cartão a cada etapa.

## Alternativas e custos

- Manter a proximidade como critério único custa pouco, mas não distingue a intenção entre vizinhos.
- Usar RayCast3D com colisores permitiria testar a primeira superfície atingida. O passeio atual usa círculos e retângulos para movimento, e as peças do setor compartilham MultiMesh. Essa abordagem exige criar e manter formas físicas adequadas aos objetos e às barreiras.
- Projetar pontos de uso na câmera aproveita as posições da cena e permite alguma tolerância na mira. É necessário calibrar as alturas e o alcance. A projeção sozinha não detecta obstáculos intermediários.

## Decisão e justificativa

[Passeio.Mirar](../../game/Lar/Foco.cs) avalia pontos à frente do jogador, no alcance e dentro da tela. Escolhe a menor soma entre o desvio angular ao quadrado na projeção e 0,07 vezes a distância horizontal ao quadrado. O peso é experimental. Poço e estufa principal têm dois pontos de uso cada. A ala oeste consulta no máximo nove células vizinhas, aproveitando o espaçamento atual.

[HudPasseio](../../game/Lar/HudPasseio.cs) lê o foco e os estados da fazenda. [Interagir](../../game/Lar/PainelTorre.cs) recalcula o mesmo foco ao receber E ou Q. A mira continua respondendo durante a pausa de produção. O domínio controla custos e ciclos. A interface conserva apenas estado transitório.

## Consequências e evidências

A grade, a torre e o inventário preservam os controles próprios. A tecla F continua lançando a bolinha. A partida mantém o formato da V0.20. O [protocolo de validação](../arquitetura/performance.md) registra o roteiro, os resultados e o que ainda requer observação.

## Condições de revisão

Reavaliar o teste de obstrução com o posicionamento livre. Se uma parede ou estrutura permitir interação indevida através dela, considerar colisores de seleção ou teste de interseção com as barreiras. A consulta de vizinhos depende da organização em fileiras e deve ser revista quando os módulos puderem ocupar posições arbitrárias.
