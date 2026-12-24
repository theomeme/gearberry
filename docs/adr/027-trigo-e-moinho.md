# ADR 027 · Trigo plantado por área, silo e moinho

**Status** — Aceito na V0.30. Usa as esteiras do [ADR 018](018-industria-modular.md) e as obras do [ADR 022](022-vista-aerea.md). Dá uma função de produção ao moinho do [ADR 008](008-central-da-torre.md). [System Design](../arquitetura/system-design.md)

## Contexto e hipótese

Toda cultura da V0.29 vinha em unidades iguais. Ampliar significava repetir estufas. As pás do moinho giravam sem mover nada. A hipótese é que escolher o tamanho de um campo e ver uma máquina colher tudo de uma passada dê outro ritmo à fazenda, com safras em ondas, e faça o jogador pensar em estoque. O critério é plantar com um gesto, colher sem ajuda, andar no meio do trigo e usar toda a safra no moinho.

## Alternativas e custos

- Plantar célula por célula daria controle fino. Pediria dezenas de cliques e um objeto para cada planta.
- Um trator para vários campos seria bonito de ver. Exigiria rotas, desvios e prioridade entre campos.
- Colher a pé manteria o contato com a terra. Um campo grande viraria obrigação.
- Um retângulo com pórtico sobre trilhos usa um relógio só. Cada campo tem a sua máquina e não divide trabalho com o vizinho.

## Decisão e justificativa

[Lavoura](../../game/Lar/Lavoura.cs) mede de 5 por 5 a 16 por 12 metros, com até doze campos na fazenda. O jogador [arrasta de um canto ao outro](../v0.30-arrasto.png) ou marca os dois cantos com cliques. O custo é de uma tábua a cada 8 m² e quatro ferros. A saída fica no canto mais perto de um silo ou do moinho, e **R** escolhe outro.

O trigo leva 45 segundos para amadurecer e cresce no dobro do ritmo durante a chuva. O [pórtico](../v0.30-campo.png) colhe um metro por segundo, com um grão a cada 4 m². A caçamba guarda 12. Quando ela enche, o pórtico para no lugar e espera a esteira. A colheita seguinte volta pelo outro lado.

O silo custa 6 tábuas e 4 ferros e guarda 60 grãos entre uma safra e outra. O [moinho](../v0.30-moinho.png) já faz parte da fazenda e não custa nada. Um anexo de madeira recebe 6 trigos e devolve 3 farinhas a cada 12 segundos. As pás giram mais depressa enquanto ele trabalha.

O silo e o moinho seguem o padrão das outras máquinas. **E** no moinho recolhe e abastece. No silo só recolhe, porque o grão devolvido voltaria para as mãos no toque seguinte.

## Consequências

O tamanho do campo tem um ponto a partir do qual a esteira manda. Na simulação, com a saída livre, 5 por 5 rendeu 8,1 trigos por minuto, 8 por 6 rendeu 15 e 12 por 8 rendeu 27,9. O maior, de 16 por 12, chegou a 37,6 e passou 27% do tempo à espera da caçamba. O moinho usa 30 por minuto.

O silo não aumenta a safra. Ele guarda o que o moinho não consegue usar durante a colheita e entrega depois.

O jogador atravessa o campo, e as hastes se abrem em volta dele. Só a caçamba segura a passagem.

## Evidências

- Os testes em C# rodam a 5, 15, 60 e 144 passos por segundo. Cobrem medidas, custo, chuva, caçamba cheia, colheita à mão, os quatro cantos de saída, silo cheio e gravação no meio da passagem. Um campo de 12 por 8 com silo rendeu 66 farinhas em 400 segundos.
- O roteiro `trigo` planta por arrasto e por cliques, recusa um campo sobre outro, desmonta sem perda e leva o trigo ao silo, ao moinho e à bancada por 116 metros de esteira.
- O teste `cenario` anda pela área e compara o que se vê com o que bloqueia.

## Quando rever

Rever o limite da caçamba se jogadores fizerem só campos pequenos. Rever a colheita se quiserem uma máquina para vários campos. Acrescentar outra cultura de área apenas se ela tiver um uso que o trigo não atende.
