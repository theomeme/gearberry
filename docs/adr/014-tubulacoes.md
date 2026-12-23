# ADR 014 · Tubulações editáveis e alcance do poço

**Status** — Aceito na V0.23. Substitui a adutora fixa do [ADR 006](006-irrigacao-no-mapa.md) e a ligação automática descrita no [ADR 013](013-posicionamento.md). O mapa plano foi substituído pelo [ADR 022](022-vista-aerea.md) na V0.29, e a rede ganhou a casa como destino no [ADR 023](023-agua-na-casa.md). [System Design](../arquitetura/system-design.md)

## Contexto e hipótese

Na V0.22 o jogador podia escolher o lugar da estufa, mas a água chegava sozinha. Esperamos que o jogador consiga compartilhar uma linha e diagnosticar uma falha pelo mapa. Para aceitar a mecânica, duas estufas precisam produzir simultaneamente e a interrupção de um ramal deve preservar a outra inclusive após salvar.

## Alternativas e custos

- Uma polilinha por estufa simplifica o desenho, mas duplica trechos compartilhados e torna o corte ambíguo.
- Tubos livres em 3D permitem pontes e cruzamentos independentes. Exigem encaixes espaciais, controle de altura e resolução de colisões.
- Uma rede ortogonal no terreno limita os ângulos e une cruzamentos. Permite editar com dois cliques e consultar o alcance de todas as entradas de uma vez.

## Decisão e justificativa

Usar a rede ortogonal de [Tubulacao](../../game/Lar/Tubulacao.cs), separada da grade de máquinas. Cada metro é uma aresta sem direção, com extremos em ordem fixa para deduplicar sobreposições. A entrada da principal fica no tanque. As demais acompanham a posição e o giro do canteiro direito. A cada revisão, a primeira consulta executa uma busca em largura a partir do poço. Guardar as distâncias permite atender circuitos e animar o sentido da água sem procurar um caminho por estufa a cada passo.

O corte segue a reta até uma curva, ponta, junção ou terminal. Desfazer inverte só os metros alterados pelo comando. Os [dados da partida](../arquitetura/persistencia.md) preservam trechos secos para religação.

## Consequências

Cada entrada alcançável mantém o ciclo de oito segundos da V0.22. Os tubos são gratuitos, atravessam estruturas e não bloqueiam a caminhada. O tamanho da rede e a quantidade de estufas não reduzem a vazão. Ao perder conexão, o próximo passo ativo descarta o progresso de transporte e conserva a reserva e o cultivo.

## Evidências e revisão

Os [testes C#](../../testes/Program.cs) cobrem corte, circuito, duplicação, migração e retomada. O [percurso no Godot](../../testes/solar.gd) liga uma segunda estufa girada, salva e desfaz um corte. Ver [validação](../arquitetura/performance.md). Reavaliar com jogadores se cruzamentos gerarem ligações indesejadas ou se faltar incentivo para escolher rotas curtas. Medir o custo do desenho em redes densas antes de ampliar os limites.
