# ADR 009 · Estufas modulares e transporte com reserva

**Status** — A coleta automática por trajetos fixos foi substituída pelo [ADR 015](015-esteiras.md) na V0.24. A reserva de vaga e o tempo fixo foram substituídos pelo [ADR 016](016-fila-fisica.md) na V0.25. Aceito na V0.18. Disposição automática substituída pelo [ADR 013](013-posicionamento.md) na V0.22. Preço da expansão substituído pelo [ADR 010](010-materiais.md) na V0.19. Substitui o despacho instantâneo do [ADR 007](007-celeiro.md) e complementa o [ADR 008](008-central-da-torre.md). [System Design](../arquitetura/system-design.md)

## Contexto e hipótese

Na V0.17 só uma estufa rural abastece o celeiro. A grade tem 70 células. Queremos ampliar o cultivo até 200 estufas, reconhecer o trajeto em primeira pessoa e identificar o ponto de acúmulo quando falta vazão.

## Alternativas e custos

- Aumentar a grade exigiria refazer câmera, seleção e endereçamento dos saves.
- Multiplicar a produção de uma estufa custaria pouco, mas impediria pausar e observar módulos individuais.
- Fileiras predefinidas permitem agrupar as malhas e compartilhar esteiras. O custo é restringir o posicionamento e a edição do traçado.

## Decisão e justificativa

A [linha](../../game/Lar/Logistica.cs) adiciona até 199 módulos à estufa inicial. Cada um custa 20 créditos, como a estufa da grade, e tem água, bomba solar, coletor, progresso e pausa próprios. A estufa principal mantém os totais, o destino e os comandos gerais. O jogador pode comprar em lotes. O terreno cresce em ordem fixa para calcular posições e colisões sem procurar 199 nós.

A coleta reveza o primeiro módulo atendido, permite um embarque por meio segundo e reserva uma das 12 vagas por seis segundos. A carga registra origem e instante simulado. No sentido de saída o estoque inclui o broto em viagem até a chegada em quatro segundos. O destino fica fixo pelo ID enquanto estiver disponível. Perda de vaga ou remoção cancela a viagem sem debitar o broto. Mudanças de prioridade afetam o próximo embarque. A meta de rações da torre precede a política escolhida.

A simulação decide as transferências. A câmera apenas interpola as posições nos segmentos. O tempo de viagem fixo facilita prever a capacidade e faz caixas distantes se moverem mais rápido. A entrega final ao abrigo continua pelos tubos da grade.

## Consequências e evidências

A vazão de saída é de 15 brotos por minuto simulado. A ala pode produzir muito mais. O jogador vê coletores em espera e pode vender excedentes. A venda direta de todas as estufas facilita acumular créditos. O [protocolo](../arquitetura/performance.md) registra financiamento por produção, conservação, save em trânsito, tempo de quadro e limites da medição.

Rever o preço e a vazão depois de observar jogadores. Reavaliar os tempos fixos quando a distância passar a fazer parte do custo. Um editor livre ou vários silos exigirão outra estratégia de rotas.
