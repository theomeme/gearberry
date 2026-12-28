# Roadmap do Gearberry

[Como jogar](../README.md) · [Visão do jogo](visao-do-jogo.md) · [System Design](arquitetura/system-design.md) · [Versões jogáveis](../versoes/README.md)

O objetivo é fazer a fazenda produzir os recursos necessários para sua própria expansão. Ao fechar uma versão, atualizar aqui o marco entregue e conferir a próxima hipótese. As propostas não têm data ou escopo fechado.

## Marcos

| Versão | Estado | O que o jogador consegue fazer |
| --- | --- | --- |
| V0.15 | Entregue | Montar o poço e irrigar a estufa do mapa. |
| V0.16 | Entregue | Armazenar brotos e abastecer a cozinha e a oficina. |
| V0.17 | Entregue | Ajustar prioridades e regras na torre do moinho. |
| V0.18 | Entregue | Acompanhar as esteiras e ampliar a ala oeste até 200 estufas. |
| V0.19 | Entregue | Coletar madeira e pedra a pé, construir uma bancada, fabricar tábuas e ampliar a ala com materiais. |
| V0.20 | Entregue | Instalar a serraria e a pedreira, controlar a produção e usar os materiais para ampliar a ala oeste. |
| V0.21 | Entregue | Escolher o alvo com a câmera e conferir a ação de E, o estado e o progresso no HUD. |
| V0.22 | Entregue | Posicionar estufas com o modelo da principal, girar a entrada, alternar o encaixe e confirmar cada local. |
| V0.23 | Entregue | Traçar curvas e ramais, ver a água no terreno, cortar e desfazer ligações e identificar estufas isoladas. |
| V0.24 | Entregue | Ligar estufas ao celeiro com esteiras e distribuidores, recuperar caixas após um corte e conferir o tanque de cada estufa. |
| V0.25 | Entregue | Ver as caixas andarem em esteiras animadas, a fila se formar com o celeiro cheio e a retomada ao abrir uma vaga. |
| V0.26 | Entregue | Extrair minério e areia, alternar o forno entre ferro e vidro, montar componentes e escolher uma melhoria. |
| V0.27 | Entregue | Posicionar várias máquinas da mina, ligá-las por esteiras com sentido e desmontar sem perder materiais. |
| V0.28 | Entregue | Gastar inspiração dos Mochis e componentes em seis descobertas, separar itens e cruzar esteiras por um piso de vidro. |
| V0.29 | Entregue | Construir tudo por uma vista aérea, sair da varanda para o quintal, levar a água do poço aos Mochis e ver um horizonte completo com sol e chuva. |
| V0.30 | Entregue | Plantar trigo por área e moer no moinho, montar máquinas dentro de um galpão de vidro, colher morangos em uma torre e servir o lanche dos Mochis. |
| V0.31 | Entregue | Ouvir o campo, a chuva, os passos, cada máquina e a resposta de cada comando, com volumes separados para ambiente e efeitos. |
| V0.32 | Entregue | Vender farinha, morangos, pães e tortas a Mochis da vila, por esteira ou à mão, em uma feira depois da porteira. Nadar e mergulhar no lago. |
| V0.33 | Entregue | Gastar créditos em oito enfeites na loja da feira, montar um jardim pela vista de cima ou a pé e devolver as peças pelo mesmo preço. |

## Próximos experimentos

O desenvolvedor aprovou os sons da V0.31 em 24/12/2026, sem pedir ajustes.

**Primeiro passo.** O desenvolvedor joga a V0.33 com fones, da feira ao jardim. Os 29 sons da feira e da água foram medidos, e ninguém os ouviu. Preços, gorjeta e prazos da feira e preços dos enfeites saíram de contas e de simulação, e não de uma partida.

Depois, observar duas ou três partidas antes de definir a próxima versão. A V0.33 deixa cinco perguntas para essas sessões.

1. A pessoa encontra a loja sozinha? Compra antes de terminar os pedidos ou só quando sobram créditos?
2. Ela monta um jardim ou compra uma peça de cada e para?
3. Ela devolve enfeites para pagar máquinas?
4. Ela espera que os Mochis usem o jardim?
5. Depois do jardim, os créditos continuam sobrando? A resposta indica quando vale começar sementes e terrenos.

A V0.32 deixa outras cinco.

1. A pessoa descobre sozinha que pode sair pela porteira e entrar no lago? Descobre que **C** mergulha?
2. Ela liga uma esteira à feira ou leva tudo à mão?
3. Com a feira aberta, ela continua servindo a mesa dos Mochis?
4. O prazo da gorjeta dá vontade de melhorar a linha ou aflige?
5. Em que ela gasta os créditos que a feira rende?

A V0.31 deixa outras três.

1. Enquanto constrói pela vista aérea, a pessoa percebe pelo som que uma máquina parou?
2. Depois de meia hora, algum som cansa? Ela baixa algum dos volumes?
3. Ela sente falta de música?

A V0.30 deixa outras cinco.

1. A pessoa entende que o trigo, o moinho, a padaria e a mesa formam uma linha só? Em que ponto ela para?
2. Ela percebe que a torre de cultivo depende dos painéis da grade?
3. Ela mistura máquinas no galpão ou repete a mesma? Entra nele a pé por vontade própria?
4. Ela consegue servir morangos, pães e tortas no mesmo lanche? Um galpão que faz tortas fica com todos os morangos que recebe.
5. Ela descobre as abas da vista aérea sem ajuda? Essa pergunta vem da V0.29.

As perguntas da V0.29 sobre a água da casa, a varanda e a primeira descoberta também seguem sem resposta. O resultado das sessões indica se vale rever custos, explicar melhor uma das etapas ou seguir para outra ideia da lista abaixo.

## Ideias sem versão definida

- Uma segunda leva de descobertas, para dar uso à inspiração depois das seis primeiras. Ficou mais importante na V0.30, porque os lanches também rendem inspiração.
- Trilha sonora. Ficou fora da V0.31 de propósito, para saber antes se os sons bastam. Uma opção é uma trilha que cresce com a fazenda e se cala quando alguém caminha.
- Vozes diferentes para cada Mochi. Hoje os cinco dividem as mesmas falas.
- Pomar com árvores plantadas pelo jogador e colheita própria. Fez parte das propostas da V0.30 e ficou para depois.
- Necessidades individuais e evolução dos Mochis. O rodízio de água da V0.29 e o lanche da V0.30 são iguais para todos. Um prato preferido por Mochi seria o próximo passo.
- Projetos reutilizáveis e construção automatizada.
- Terrenos e sementes como outros usos de créditos. A decoração chegou na V0.33. O desenvolvedor deixou os terrenos para depois, porque mudam mais o jogo.
- Algo para fazer no lago, como pescar ou levar um Mochi para nadar. Na V0.32 ele é só passeio.

Rever preços, receitas e vazão do celeiro após observar jogadores. A [arquitetura atual](arquitetura/system-design.md) mantém automáticas as saídas do celeiro para a grade.
