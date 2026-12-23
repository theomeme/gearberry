# ADR 015 · Roteamento das esteiras e reserva de cargas

**Status** — Aceito na V0.24. A reserva de vaga e a viagem de seis segundos foram substituídas pelo [ADR 016](016-fila-fisica.md) na V0.25. Substitui a coleta por fileiras do [ADR 009](009-logistica-modular.md) e o traçado automático descrito no [ADR 013](013-posicionamento.md). Reutiliza o editor do [ADR 014](014-tubulacoes.md), com a vista do [ADR 022](022-vista-aerea.md) desde a V0.29. [System Design](../arquitetura/system-design.md)

## Contexto e hipótese

Na V0.23 o jogador escolhia o caminho da água, mas as esteiras apareciam prontas. Esperamos que o mesmo gesto permita unir várias saídas ao celeiro. O critério é desligar um ramal com duas caixas em viagem, entregar apenas a que tem caminho e recuperar a outra uma única vez depois de salvar e religar.

## Alternativas e custos

- Criar uma lista de pontos por estufa facilita a animação individual, mas dificulta compartilhar, cortar e reencaminhar trechos.
- Simular posição, velocidade e ocupação por metro permitiria filas físicas. Exigiria regras de colisão e novas informações na partida.
- Compartilhar a lógica de edição e calcular a direção a partir da doca conserva o tempo de coleta e o limite do celeiro. Uma mudança de caminho pode deslocar visualmente a caixa.

## Decisão e justificativa

[Cada rede](../../game/Lar/Tubulacao.cs) guarda seus próprios segmentos. A água parte do poço. A coleta usa a busca em largura a partir da doca para definir o próximo passo de cada ponto em direção ao celeiro. A primeira visita decide os empates pela ordem fixa dos vizinhos. A distância diminui a cada passo, inclusive em circuitos. Uma junção de três ou quatro direções cria um distribuidor. O jogador controla os trechos. A saída é automática.

A [logística](../../game/Lar/Logistica.cs) só aceita um embarque ao celeiro quando há rota e vaga. Uma caixa desconectada preserva a vaga e acumula tempo de espera. A simulação examina cada carga independentemente. Ao religar, aplica o progresso restante à rota atual. Manter seis segundos de viagem ativa permite comparar o balanço com a versão anterior. Venda direta e distribuição da torre continuam independentes do desenho.

## Consequências

Uma reserva retida pode ocupar o celeiro até o jogador refazer a conexão. A caixa aparece na origem durante a interrupção. As esteiras elevadas e os suportes são visuais, podem atravessar elementos da cena e não bloqueiam o jogador. Não há custo por metro. Os reservatórios leem o estoque individual já existente e não alteram o balanço.

## Evidências e revisão

[Testes de domínio](../../testes/Program.cs) e [percurso no Godot](../../testes/solar.gd) exercitam bifurcação, retenção, retomada e balanço. Ver [validação](../arquitetura/performance.md). Rever a decisão se jogadores precisarem de prioridades por entrada, se o salto de posição gerar confusão ou se a distância precisar influenciar a produção.
