# ADR 016 · Fila física nas esteiras

**Status** — Aceito na V0.25. Substitui a reserva de vaga e a viagem de seis segundos do [ADR 015](015-esteiras.md). O traçado, a busca e os distribuidores daquele registro continuam válidos. [System Design](../arquitetura/system-design.md)

## Contexto e hipótese

Na V0.24 cada caixa reservava uma vaga do celeiro antes de sair da estufa. Com o celeiro cheio, nada embarcava e a esteira ficava vazia. A viagem durava seis segundos em qualquer distância. Esperamos que o jogador entenda a produção observando as esteiras, sem abrir painéis. O critério é encher o celeiro, ver a fila crescer a partir da doca, abrir uma vaga e conferir a retomada sem perder nem duplicar brotos.

## Alternativas e custos

- Manter a reserva e desenhar uma fila fictícia custaria pouco, mas a imagem contradiria o estoque.
- Simular posições contínuas e colisões daria movimento mais livre. Exigiria tratar ultrapassagem, junções e diferenças entre taxas de quadros.
- Ocupar um metro por caixa em passos fixos reutiliza os segmentos da rede e facilita a conferência. As caixas andam no ritmo da simulação e a câmera interpola entre dois metros.

## Decisão e justificativa

Cada [Carga](../../game/Lar/Logistica.cs) guarda a junta que ocupa. A cada 0,25 s ela avança um metro, o que resulta em 4 m/s. Duas caixas nunca ocupam a mesma junta. A simulação processa primeiro quem está mais perto da doca, para que a fila inteira ande no mesmo passo. Com distâncias iguais em uma junção, passa a caixa que embarcou antes.

A vaga do celeiro só é ocupada na entrega. Uma caixa sem espaço à frente fica marcada como parada, estado que também é gravado. A rede aceita até 64 caixas. Com a venda de excedentes ligada na torre, o embarque continua limitado pelas vagas livres e o restante é vendido.

A superfície e os distribuidores usam o relógio da fazenda, portanto acompanham pausa e aceleração. A faixa continua correndo sob as caixas paradas, como uma esteira que desliza. O alerta de congestionamento vem da base coral de cada caixa, da placa ao lado da doca e do contador no HUD.

## Consequências

O tempo de coleta depende do traçado. Rotas longas demoram mais e guardam mais caixas. Um corte sob uma caixa a devolve à saída da estufa quando a rota for refeita. O limite de 64 caixas pode encher antes da extensão física em redes grandes. A partir daí as estufas aguardam, como antes.

## Evidências e revisão

[Testes de domínio](../../testes/Program.cs) conferem velocidade em rotas curta e longa, ocupação exclusiva, saldo a cada quadro, retomada e migração. O [percurso no Godot](../../testes/solar.gd) confere a animação, a pausa e a gravação da fila. Ver [validação](../arquitetura/performance.md). Rever a decisão se jogadores estranharem a faixa em movimento sob a fila, se precisarem de prioridades por entrada ou se o limite de 64 caixas for percebido como defeito.
