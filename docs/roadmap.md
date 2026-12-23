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

## Próximos experimentos

Observar duas ou três partidas antes de definir a próxima versão. A V0.29 deixa quatro perguntas para essas sessões.

1. A pessoa descobre as abas da vista aérea sem ajuda e encontra um tubo ou uma esteira sem ligação?
2. Ela leva a água à casa por vontade própria e percebe os Mochis indo beber?
3. Ela passa pela varanda para chegar à grade?
4. Ela sabe explicar por que comprou a primeira descoberta? Essa pergunta vem da V0.28.

As respostas indicam se vale rever custos, acrescentar uma segunda leva de descobertas ou seguir para outra ideia da lista abaixo.

## Ideias sem versão definida

- Uma segunda leva de descobertas, para dar uso à inspiração depois das seis primeiras.
- Som ambiente para chuva, vento, água e passos. O jogo só tem efeitos de ação.
- Necessidades individuais e evolução dos Mochis. O rodízio de água da V0.29 é um primeiro passo, igual para todos.
- Projetos reutilizáveis e construção automatizada.
- Comércio, terrenos, sementes e decoração como usos de créditos.

Rever preços, receitas e vazão do celeiro após observar jogadores. A [arquitetura atual](arquitetura/system-design.md) mantém automáticas as saídas do celeiro para a grade.
