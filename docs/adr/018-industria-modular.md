# ADR 018 · Máquinas livres e esteiras com sentido

**Status** — Aceito na V0.27. Substitui os postos fixos da mina no [ADR 017](017-mineracao.md) e reutiliza a rede do [ADR 014](014-tubulacoes.md) e a fila do [ADR 016](016-fila-fisica.md). Estendido na V0.28 pelo [ADR 019](019-pesquisa.md), com separador e esteira elevada. O editor usa a vista do [ADR 022](022-vista-aerea.md) desde a V0.29. Na V0.30, o limite passou de 40 para 60 máquinas, e a rede atende também os galpões do [ADR 025](025-galpao-de-vidro.md), as torres do [ADR 026](026-torre-de-cultivo.md), os campos do [ADR 027](027-trigo-e-moinho.md) e a mesa do [ADR 028](028-mesa-dos-mochis.md). [System Design](../arquitetura/system-design.md)

## Contexto e hipótese

Na V0.26 cada máquina da mina era única, tinha lugar marcado e trocava materiais pelo inventário. Ampliar a produção dependia só da melhoria de motores. A hipótese é que posicionar e ligar várias máquinas torna a produção mais interessante que ampliar postos fixos. O critério é montar minério, ferro, vidro e componente apenas com esteiras, repetir um par de máquinas e ver a produção subir, sem perder nem duplicar materiais.

## Alternativas e custos

- Várias máquinas com entrega direta ao inventário seriam simples de programar. O lugar de cada uma não teria consequência.
- Ampliar a rede das estufas para vários tipos de carga evitaria outra camada. Misturaria brotos e minérios, e a rede atual só conhece um destino.
- Braços ou separadores por item dariam controle fino. Exigiriam mais peças e regras antes de saber se o jogador gosta de traçar linhas.
- Um sentido por trecho e escolha automática de destino por item usam o editor existente. Uma linha sem fim livre pode entupir.

## Decisão e justificativa

[Industria](../../game/Lar/Industria.cs) guarda até 40 máquinas, a rede com sentido e até 160 itens em viagem. Perfuratriz e draga só funcionam na jazida, a oeste da pedreira. Forno e montadora aceitam qualquer terreno livre. Todas encaixam em metros inteiros e giram em passos de 90°. Custos, receitas e o ciclo de 12 segundos são os do ADR 017. Serraria e pedreira continuam fixas e com entrega direta.

Cada máquina tem portas na frente. A saída é amarela, a entrada é verde, e a montadora tem uma segunda entrada lateral. Ela reserva dois lotes de insumos e dois de produto e para quando a saída enche. Trocar a receita do forno devolve ao inventário o que havia nele.

As esteiras andam um metro por segundo, no sentido do traçado, e cada item ocupa um metro. O item segue por um trecho que leve a uma máquina que usa o seu tipo e alterna os lados nas bifurcações. Máquinas têm preferência. O que elas não aceitam ou não comportam continua até a entrada do inventário, ao lado da bancada. Redesenhar um trecho ao contrário inverte o sentido. Remover um trecho devolve a carga ao inventário.

**E** recolhe o produto e abastece a máquina com o inventário, para produzir antes de traçar a primeira linha. **Delete** ou **Backspace** desmonta e devolve custo, insumos e produto. Sem perda, errar o lugar não custa nada.

## Consequências

O jogador precisa terminar a linha na bancada. Sem essa saída, a sobra ocupa a esteira e bloqueia o material que falta. Esse aprendizado depende do editor, do guia e dos itens parados em coral. Dobrar só a perfuratriz não aumenta os componentes, porque o forno já é o limite.

As esteiras são gratuitas, não se cruzam em níveis diferentes e o jogador passa através delas. Os componentes continuam sem uso depois das duas melhorias. Uma máquina confirmada só muda de lugar se for desmontada.

O encerramento voltou a falhar durante a validação. A coleta de lixo do C# podia começar enquanto o Godot terminava. [Jardim](../../game/Lar/Jardim.cs) agora conclui essa coleta ao sair da cena.

## Evidências e revisão

[Testes de domínio](../../testes/Program.cs) e o percurso `mina` no [Godot](../../testes/solar.gd) cobrem posicionamento, traçado, preferência, devolução, gravação e migração. Ver [validação](../arquitetura/performance.md). Rever a decisão se jogadores entupirem a linha sem entender o motivo, se pedirem separadores por item, se abastecerem tudo à mão ou se construírem apenas uma máquina de cada.
