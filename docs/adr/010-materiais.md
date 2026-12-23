# ADR 010 · Materiais para construir estufas

**Status** — Aceito na V0.19. Compra em lote substituída pelo [ADR 013](013-posicionamento.md) na V0.22. Substitui o custo em créditos da ala oeste do [ADR 009](009-logistica-modular.md). [System Design](../arquitetura/system-design.md)

## Contexto e hipótese

Na V0.18 o saldo inicial de 45 créditos permite ampliar duas vezes a ala oeste antes da primeira colheita. Queremos que a expansão dê uma finalidade à exploração e, em uma etapa futura, à produção automática de materiais. O primeiro teste consiste em instalar uma estufa adicional com uma árvore e uma rocha, mantendo o saldo inicial.

## Alternativas e custos

- Manter o preço de 20 créditos mantém a venda como caminho de expansão e permite ignorar a coleta.
- Cobrar materiais e créditos exige equilibrar dois custos e disputa o saldo da grade.
- Usar materiais no oeste exige inventário persistente, indicação de receitas e fontes renováveis. Escolhemos essa opção para testar o ciclo de construção isoladamente.

## Decisão e justificativa

[Fazenda](../../game/Lar/Energia.cs) possui um [inventário](../../game/Lar/Inventario.cs) com receitas em C# puro. A bancada é permanente e fica na clareira. O jogador serra madeira ali. Bancada e torre chamam a mesma expansão, que valida o kit, o limite de 200 e o lote inteiro antes do consumo. O poço e a estufa original mantêm o kit gratuito. A grade continua com créditos.

O tempo da fazenda controla cada reposição. Isso preserva o efeito da pausa, da aceleração e da retomada. A posição de cada fonte pertence à cena. O save conserva seu identificador e o instante de retorno.

## Consequências, evidências e revisão

O jogador pode obter a segunda estufa sem esperar pela venda. A coleta manual tende a ficar repetitiva em escala. O teste de 200 usa estoque preparado. O [protocolo](../arquitetura/performance.md) registra o percurso de uma partida nova e os limites da evidência.

Reavaliar receitas e reposição ao observar jogadores e antes de ligar uma serraria automática ao inventário. Preservar os identificadores de coleta ou migrá-los se o mapa mudar.
