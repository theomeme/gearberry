# ADR 025 · Galpão de vidro com vagas e ponte rolante

**Status** — Aceito na V0.30. Estende as máquinas e esteiras do [ADR 018](018-industria-modular.md) e as obras do [ADR 022](022-vista-aerea.md). [System Design](../arquitetura/system-design.md)

## Contexto e hipótese

O jogador aprovou a vista aérea e pediu outras construções e outras formas de montar fazendas e indústrias. Das propostas, escolheu o galpão de vidro, a [torre de cultivo](026-torre-de-cultivo.md) e o [trigo com moinho](027-trigo-e-moinho.md). Até a V0.29 toda máquina ficava no gramado, e cada porta pedia um trecho de esteira.

A hipótese é que um prédio com duas portas e transporte próprio troque a pergunta "por onde passa a esteira" por "quais máquinas trabalham juntas". O critério é montar uma cadeia inteira com uma entrada e uma saída, entrar a pé sem travar, ver a linha de fora e não perder nem duplicar materiais.

## Alternativas e custos

- Uma cobertura sobre máquinas comuns seria só decoração. O traçado continuaria igual.
- Esteiras traçadas pelo jogador dentro do prédio dariam mais controle. Exigiriam um editor em espaço apertado, sob o telhado.
- Um interior em outra cena permitiria prédios maiores. Quebraria o passeio contínuo do [ADR 005](005-casa-no-terreno.md) e esconderia a produção de quem passa por fora.
- Vagas fixas atendidas por uma ponte rolante deixam uma escolha só, a das máquinas. O jogador não decide a ordem das viagens, e a ponte vira um limite que precisa aparecer na tela.

## Decisão e justificativa

[Galpao](../../game/Lar/Galpao.cs) ocupa 18 por 10 metros, custa 12 tábuas, 12 vidros e 8 ferros e tem [seis vagas](../v0.30-vagas.png). Cabem até seis galpões na fazenda. Forno e montadora podem ficar dentro ou fora. A padaria só existe dentro, para o galpão ter um produto próprio. Ela faz dois pães com duas farinhas ou, na segunda receita, duas tortas com duas farinhas e dois morangos.

As esteiras chegam a um balcão na frente e saem pelo outro. Lá dentro, a [ponte rolante](../v0.30-dentro.png) leva até oito itens por viagem, a 7 m/s no comprimento e 5 m/s na largura. Ela atende primeiro quem parou sem material e depois quem parou com a saída cheia. Ao abastecer uma máquina, aproveita a parada e recolhe o que estiver pronto. Um produto que outra máquina usa vai direto de uma para a outra.

O balcão guarda até 16 itens de cada tipo. Do que é feito e usado ali dentro, ele retém oito e solta a sobra. O que chega e não cabe mais vai para o inventário, porque uma linha mista travaria no primeiro item sem lugar. A mesma regra vale para a [mesa dos Mochis](028-mesa-dos-mochis.md).

**E** no balcão recolhe os produtos e completa a matéria-prima com o inventário. Para desmontar o prédio é preciso retirar as máquinas. Tudo volta ao inventário, inclusive a carga do gancho.

## Consequências

O HUD mostra a ocupação da ponte, em média de 20 segundos. Perto de 100%, ela é o limite e a saída é um segundo galpão ou outra mistura de máquinas. Os motores reforçados dobram o ritmo da ponte e das máquinas. A esteira continua em um item por segundo, e seis padarias com motores ficam cerca de metade do tempo à espera de farinha.

O prédio é alto. Ele não cabe sob uma esteira da coleta e pede um desnível menor que o das máquinas soltas. Fica grande demais para posicionar a pé, então a escolha abre a vista de cima.

O limite da indústria subiu de 40 para 60 máquinas, contando as dos galpões.

## Evidências

- Os testes em C# rodam a 5, 15, 60 e 144 passos por segundo. Cobrem custo, espaço, vagas nos quatro giros, conservação de materiais em 300 segundos, máquina retirada durante uma viagem e partida reaberta a cada 7 segundos. Um galpão com quatro máquinas fez 14 componentes em 300 segundos, com e sem reabrir a partida.
- O roteiro `galpao` monta as seis vagas com o mouse, confere as recusas, entra a pé, abastece o balcão, acompanha a ponte e reabre a partida igual. Em 105 segundos saíram 16 pães e 4 componentes.
- Na simulação de equilíbrio, seis padarias no ritmo normal trabalharam entre 98% e 99% do tempo. Com dois fornos de ferro, um de vidro, duas montadoras e uma padaria, a menos ocupada ficou em 75%.
- [De fora](../v0.30-galpao.png), [por dentro](../v0.30-dentro.png) e [visto de cima](../v0.30-vagas.png). Custo por quadro no [protocolo](../arquitetura/performance.md#v030--galpão-torre-trigo-e-mesa).

## Quando rever

Rever a ordem automática da ponte se jogadores quiserem dar prioridade a uma máquina. Rever o lugar da padaria se o preço do galpão impedir alguém de chegar ao primeiro pão. Oferecer outro tamanho se seis vagas forem quase sempre poucas ou demais.
