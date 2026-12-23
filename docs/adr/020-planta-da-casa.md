# ADR 020 · Planta da casa em regra pura e saída pela varanda

**Status** — Aceito na V0.29. Estende o [ADR 005](005-casa-no-terreno.md) com a passagem dos fundos. [System Design](../arquitetura/system-design.md)

## Contexto e hipótese

O jogador relatou que a sacada travava. Na V0.28 ela terminava em um guarda-corpo fechado, o processador ocupava o piso e o tubo de comida cruzava a vista na altura dos olhos. Dentro da casa, os obstáculos eram retângulos escritos à mão, maiores ou menores que os móveis. A hipótese é que uma planta com o contorno real das peças elimine as paradas sem motivo. O critério é atravessar da porta da frente ao quintal e voltar, e reduzir tanto a parede invisível quanto o trecho em que se atravessa um móvel.

## Alternativas e custos

- Ajustar os retângulos antigos resolveria os pontos relatados. Cada móvel novo repetiria o problema.
- Corpos de física e um personagem com cápsula acompanhariam as malhas. O passeio, a gravação e os testes passariam a depender da cena.
- Uma planta em metros, sem Godot, serve ao passeio, à gravação e aos testes. Quem muda um móvel precisa atualizar o contorno.

## Decisão e justificativa

[PlantaBaixa](../../game/Lar/PlantaBaixa.cs) descreve sete áreas de piso, treze móveis retangulares e oito peças redondas. A folga é de 27 cm nos móveis e de 20 cm nas peças redondas. A porta da frente, a sala, a varanda e o quintal ficam no mesmo eixo. O guarda-corpo ganhou uma saída de 1,8 m entre dois postes. O processador foi para o gramado e o tubo de comida sobe até o beiral.

Uma partida gravada onde agora existe um móvel reaparece no ponto livre mais próximo. A mesma busca vale para o exterior. O jogador contorna os Mochis, e um Mochi que chega perto não o prende.

No quintal, árvores, moinho, floreiras e máquinas ganharam contornos medidos. Lugares reservados para construções futuras só impedem obras, sem parar quem caminha.

## Consequências

Mudar um móvel em [Mobiliario](../../game/Lar/Mobiliario.cs) ou [SalaDosPets](../../game/Lar/SalaDosPets.cs) exige atualizar a planta. O roteiro `cenario` acusa a diferença. A saída da varanda dá um segundo caminho até a grade de produção.

## Evidências

| Área medida | V0.28 | V0.29 |
| --- | --- | --- |
| Casa · parede invisível | 3,5 m² | 0,7 m² |
| Casa · atravessa objeto | 4,6 m² | 0,5 m² |
| Fazenda · parede invisível | 40,8 m² | 16,3 m² |
| Fazenda · atravessa objeto | 14,5 m² | 5,5 m² |

- O roteiro [cenario](../../testes/cenario.gd) caminha da frente da casa ao quintal, volta, testa o guarda-corpo e compara o que se vê com o lugar por onde se passa. Nenhuma área ficou isolada.
- Os testes em C# partem da porta da frente e alcançam sala, cozinha, quarto dos Mochis, varanda e quintal. Também varrem mais de 10 mil posições que a V0.28 podia gravar. Em todas há um ponto livre a menos de 1,7 m.
- [Vista da varanda](../v0.29-varanda.png) e [protocolo](../arquitetura/performance.md#v029--cenário-vista-aérea-e-água-da-casa).

## Quando rever

Rever se a casa puder ser reformada pelo jogador ou se os móveis mudarem de lugar durante a partida. Considerar física se houver degraus, objetos empurráveis ou mais personagens no mesmo espaço.
