# ADR 031 · Nadar no lago é um passeio, sem regra de fazenda

**Status** — Aceito na V0.32. Muda o corpo do jogador e o lago do [ADR 021](021-cenario-continuo.md), e abafa o que vem de cima pelas pistas do [ADR 029](029-som.md). [System Design](../arquitetura/system-design.md) · [Fluxo](../arquitetura/fluxo-de-dados.md#v032--da-margem-ao-fundo)

## Contexto e hipótese

Até a V0.31, o lago era um disco opaco, e a caminhada parava na margem como em uma parede. O desenvolvedor pediu para nadar nele. A hipótese é que entrar na água andando, sem botão e sem aviso, transforme um enfeite em um lugar de descanso ao lado da linha de produção.

O critério é entrar por qualquer trecho livre da margem, nadar, mergulhar e sair sem salto da câmera e sem ficar preso. A altura dos olhos precisa ser a mesma em qualquer taxa de quadros. Nadar não pode mudar nada na fazenda.

## Alternativas e custos

**Como entrar**

- Uma tecla para entrar e outra para sair evitaria cair na água sem querer. Seriam dois comandos novos para algo que o corpo já sabe fazer.
- Um píer com escada marcaria o lugar. Ocuparia um lago de 12 por 9 m e deixaria o resto da margem fechado.
- Andar para dentro da água não pede instrução. O terreno precisa de um fundo de verdade, e o corpo, de uma passagem suave entre pisar e boiar.

**Como descer**

- Mergulhar para onde a câmera aponta é comum em outros jogos. Quem olha para um peixe afundaria sem pedir.
- Segurar **C** desce e soltar devolve à tona. É a mesma tecla de se abaixar, com o mesmo sentido.

**Quanto custa ficar embaixo**

- Fôlego limitado criaria tensão e uma barra na tela. O jogo não tem perigo em nenhum outro lugar.
- Sem limite, o fundo é só para olhar.

## Decisão e justificativa

**O corpo é uma regra pura.** [Nado](../../game/Lar/Nado.cs) recebe a altura do chão e devolve a altura dos olhos e o ritmo. A água fica em −0,22 m e o meio do lago tem 2,2 m de fundura. Quem boia fica com os olhos 26 cm acima da superfície. A descida e a subida usam uma mola resolvida de forma exata para o passo inteiro, por isso o mergulho é igual a 5 e a 144 quadros por segundo. O fundo empurra para cima quem nada rente a ele até a margem.

**Nadar é mais lento que andar.** O ritmo cai aos poucos com a fundura, até 58% do passo. São 1,9 m/s, e **Shift** continua acelerando.

**A água é feita para ser vista dos dois lados.** [Lagoa](../../game/Lar/Lagoa.cs) monta a superfície transparente, o leito com luz ondulante, plantas, nove peixes que fogem de quem chega perto, folhas que saem da frente e bolhas. Por baixo, a neblina do [Clima](../../game/Lar/Clima.cs) fecha a vista em 13 m. Tudo é visual, e nada disso entra na partida.

**A chegada mostra que se pode entrar.** Uma prainha com guarda-sol, toalha, boia e uma placa com o desenho de quem nada fica no fim da trilha da casa. As pedras que fechavam a trilha foram para o lado. O número delas não mudou, porque está nas partidas salvas.

**O lago continua fora das obras.** Nenhuma construção, tubo ou esteira entra nele. A água dos Mochis vem do poço, como antes.

**A partida volta ao mesmo ponto.** A gravação guarda a profundidade de quem mergulha. A V0.31 ignora esse campo e leva para o quintal quem estava na água.

## Consequências

- O terreno do lago desceu 1,65 m no centro. A margem não mudou, e nenhuma obra antiga muda de altura.
- Quem corre distraído entra na água. A saída é andar até a margem, e não há perda.
- O passeio antigo, fora da fazenda contínua, mantém o disco opaco e a margem fechada.
- Nadar é a vista mais cara do jogo. Em 1920 × 1080, fica perto do limite de 60 quadros por segundo no M1.

## Evidências

- Os testes em C# conferem o perfil do fundo, a flutuação, o mergulho, a subida, a saída rente ao fundo e a retomada a 5, 15, 30, 60 e 144 quadros por segundo.
- O roteiro `lago` entra pela trilha, nada a 1,9 m/s, mergulha a 1,8 m, grava e reabre no fundo, sobe e sai pela praia.
- De 48 direções, 31 permitem entrar e 39 permitem sair. As outras têm pedras ou árvores na margem. A boca da trilha está toda livre.
- Em uma janela de 1920 × 1018, nadar levou de 15,6 a 15,8 ms por quadro. A primeira versão do leito levava 16,7 ms, acima do limite. O shader passou a consultar quatro células de luz em vez de nove, com no máximo 0,12% dos pixels visivelmente diferentes.
- As medições completas estão no [protocolo](../arquitetura/performance.md#v032--feira-e-lago).

Os testes não dizem se nadar é gostoso nem se alguém descobre o mergulho sem a dica do painel. Falta uma pessoa jogar.

## Quando rever

Rever a tecla se jogadores não descobrirem o mergulho. Rever a água se a placa de vídeo mínima do jogo for mais fraca que a do M1. Abrir uma decisão nova se o lago passar a dar peixes, itens ou espaço para obras, porque ele deixaria de ser só passeio. Rever a entrada livre se quedas sem querer incomodarem.
