# Persistência local

[System Design](system-design.md) · [Fluxo de dados](fluxo-de-dados.md)

[Menu](../../game/Lar/Menu.cs) usa por padrão `user://partida08.json` para uma partida e `user://preferencias.cfg` para ajustes via ConfigFile. O nome do JSON foi mantido desde a V0.8. Versões que compartilham essa pasta e nome podem sobrescrever a mesma partida. Use as pastas isoladas dos testes para comparar versões.

```mermaid
flowchart TD
    P[Partida] --> C[Pose interna, agachamento e painel]
    P --> E[EstadoDosPets]
    E --> R[Rotina, contadores e animações]
    P -. opcional .-> S[EstadoSolar]
    S --> F[Fazenda]
    F -. opcional .-> BB[Bebedouro - água, goles, transporte e espera]
    F -. opcional .-> I[Bolsa - materiais, bancada e reposições]
    I -. opcional .-> EX[Serraria e Pedreira - instalação, atividade e progresso]
    F -. opcional .-> IN[Industria - máquinas, esteiras e itens]
    IN -. opcional .-> GA[Galpoes - lugar, balcão e viagem da ponte]
    IN -. opcional .-> LA[Lavouras - medidas, crescimento e caçamba]
    IN -. opcional .-> MO2[Moinho - insumos, progresso e farinha]
    F -. opcional .-> ME[Mesa - comida, lanche e metas]
    F -. opcional .-> FE[Feira - banca, fregueses e contas]
    F -. opcional .-> DE[Decoracao - estoque e lugares]
    F -. opcional .-> PQ[Pesquisa - inspiração e descobertas]
    F --> H[Horta - Irrigacao]
    F -. opcional em versões antigas .-> TB[Tubos - segmentos A e B em XZ]
    F -. opcional .-> T[Central - regras, limites, excedentes e histórico]
    F -. opcional .-> L[Linha - módulos, modo, fila e vez]
    L --> MO[Módulos de cultivo]
    MO -. opcional .-> LOC[Local - X, Z e giro]
    F -. opcional em versões antigas .-> RE[Esteiras - segmentos A e B]
    L --> X[Origem, instante e espera de cada embarque]
    F --> D[Celeiro - estoque, espera, modo, vez e totais]
    S --> G[Grade, ritmo e pausa]
    S -. opcional .-> A[Caminhada]
    A --> B[Pose no mundo, indicador de interior, metros além da cerca e profundidade]
```

## Gravação

[Casa.Capturar](../../game/Lar/Casa.cs) reúne a sessão. [Partida.Salvar](../../game/Lar/Partida.cs) valida o estado, serializa com System.Text.Json, escreve um arquivo `.tmp` e o move sobre o destino. Estado inválido ou falha tratada de escrita retorna falso. O temporário reduz a exposição a escritas incompletas. Não há histórico automático de partidas nesse fluxo.

Na V0.14, Caminhada contém X e Z no mundo e ângulos em radianos. Para manter o formato da V0.13, Partida ainda registra a pose interna em coordenadas do chalé e graus. No exterior, esse campo recebe uma pose interna de reserva. Com Interior verdadeiro ou no passeio independente, Casa recompõe a posição global a partir da pose local. Desde a V0.29, uma posição bloqueada leva ao ponto livre mais próximo em até 4 m. Sem um ponto assim, o jogo usa a vista 5.

Na V0.15, Fazenda.Horta guarda a montagem, a opção de venda ou envio, os interruptores, a água, o transporte, o cultivo e os totais de colheitas e entregas. A ausência desse campo cria um kit novo. O teste C# removeu o campo e também rejeitou uma reserva acima do limite. Uma versão antiga pode perder esses dados ao salvar por cima da partida.

Na V0.16, uma partida sem [Celeiro](../../game/Lar/Celeiro.cs) recebe estoque vazio e distribuição ligada. EnviarRede passa a alimentar o celeiro. Entregas antigas já chegaram às máquinas, por isso a soma de estoque e saídas pode ser menor que Horta.Enviados. A leitura rejeita soma maior, estoque fora de 0 a 12 e espera fora de 0 a 2 segundos.

## Retomada

**Continuar** usa a partida lida pelo menu. A leitura rejeita propriedades duplicadas, verifica posição livre, limites de câmera, rotina, ritmo e [validade da fazenda](../../game/Lar/Energia.cs). A posição interna é conferida na [planta da casa](../../game/Lar/PlantaBaixa.cs). Quem estava onde agora há um móvel reaparece ao lado dele. Dados inválidos ou falha tratada de leitura resultam em ausência de partida utilizável.

**Compatibilidade verificada.** O [teste solar](../../testes/solar.gd) remove o campo Passeio de uma gravação, retoma a rede e continua jogando. O caso porta salva na sala dos Mochis, retoma e volta ao exterior. A cobertura é parcial. Para alterar o formato, teste uma gravação anterior, uma atual e dados inválidos em pasta isolada. Registre campos opcionais, valores padrão e qualquer migração necessária.

## V0.17 · Central

Sem o campo Central, o jogo alterna destinos, começa com histórico vazio, meta de cinco rações e reserva de 20%. As três regras começam desligadas. A validação confere enumeração, limites, vendas e janela temporal. A preferência efetiva é recalculada. Ao retomar, o painel fica fechado e o passeio recupera o controle da câmera.

## V0.18 · Viagens

Sem Linha, a partida recebe uma linha sem módulos adicionais nem cargas. A espera antiga sem destino atribuído reinicia na próxima saída. A nova posição X mínima é −95 m. A leitura valida a quantidade de módulos, a origem das caixas, a ordem dos instantes, o intervalo de viagem, as reservas e o ID de saída. A pausa individual é salva em cada módulo. O carregamento reconstrói as malhas e as posições das caixas a partir da simulação.

## V0.19 · Inventário

Na ausência de `Fazenda.Bolsa`, o jogo mantém os módulos existentes e inicia com inventário vazio e bancada por construir. A bolsa registra `Itens`, `Construida` e `Retorno` por ponto, em segundos de simulação. Rejeitam-se quantidades negativas, tipos desconhecidos e prazos além de 30 segundos no futuro. Os pontos 0 e 1 ficam na clareira, 100 a 139 no lago e 200 em diante no bosque. O painel aberto é transitório.

## V0.20 · Produção

Cada posto em `Fazenda.Bolsa` guarda `Instalada`, `Ligada` e `Progresso` em segundos no intervalo [0, 12). Um posto instalado exige bancada. Um posto ausente na gravação começa desligado, sem instalação nem progresso. Os itens da V0.19 continuam disponíveis. O tempo fora do jogo não gera lotes.

## V0.22 · Implantação

`Linha.Modulos[i].Local` contém X e Z em metros e Giro entre 0 e 3. O save valida limites, orientação e distância entre módulos. A cena verifica o terreno no momento de construir. A área de caminhada chega a X = −164 m. O marcador, o modo em série e as escolhas ainda não confirmadas são transitórios.

Sem Local, a função Terreno.Legado calcula posições pelo índice com oito módulos por coluna e passo de 5,6 m. A ordem mantém pausas, ciclos e referências das cargas. Caso o personagem esteja dentro de um obstáculo após a migração, o passeio usa sua vista de segurança.

## V0.23 · Rede editável

`Fazenda.Tubos.Canos` guarda segmentos ortogonais unitários, inclusive os isolados. A validação confere a ordem das extremidades e os limites. Uma coleção vazia preserva a remoção completa. Se faltar o campo Tubos e a bomba estiver instalada, a leitura cria um tronco em Z = 6 com derivações para as entradas existentes. A posição e o giro definem cada entrada. O alcance é recalculado após carregar. A prévia e o histórico de desfazer terminam ao fechar o painel. Ver [ADR 014](../adr/014-tubulacoes.md).

## V0.24 · Rotas de coleta

`Fazenda.Esteiras` usa o formato de segmentos unitários de Tubos em coleção independente. Ausência do campo em uma partida com coletor gera um tronco em Z = 5 e conexões para as saídas existentes. Uma rede explicitamente vazia permanece vazia. `Carga.Espera` começa em zero nas versões antigas. A validação exige tempo ativo entre zero inclusive e seis segundos exclusive. O nível do tanque é derivado de Agua. Ver [ADR 015](../adr/015-esteiras.md).

## V0.25 · Posição das caixas

`Carga.Posicao` guarda X e Z da junta ocupada e `Carga.Parada` indica fila. A validação recusa duas caixas na mesma junta, posições fora do terreno, mais de 64 caixas e uma espera maior que o tempo desde o embarque. A regra de seis segundos da V0.24 deixou de valer. Uma partida sem `Posicao` converte a fração já percorrida em metros da rota atual e recua a caixa até uma junta livre em caso de disputa. Sem rota, a caixa volta à saída da estufa quando a ligação for refeita. Ver [ADR 016](../adr/016-fila-fisica.md).

## V0.26 · Mina e melhorias

`Fazenda.Bolsa` ganha `Perfuratriz`, `Draga`, `Forno` e `Montadora` no formato das máquinas da V0.20, além de `FundirVidro` e `Motores`. `Itens` aceita `Minerio`, `Areia`, `Ferro`, `Vidro` e `Componente`. `Celeiro.Rapido` reduz o intervalo de saída. Campos ausentes começam desligados e sem estoque. Ao instalar a saída rápida, a espera da caixa em viagem é dividida por dois para manter a posição. Os números das duas árvores removidas não são reutilizados. Ver [ADR 017](../adr/017-mineracao.md).

## V0.27 · Máquinas e esteiras da mina

`Fazenda.Industria` guarda `Maquinas`, `Canos`, `Invertidos`, `Volumes` e `ProximoId`. Cada máquina leva número, tipo, posição, giro, receita, progresso, insumos e produto. `Canos` usa o formato de segmentos de Tubos, e `Invertidos` lista os que correm no sentido contrário. Cada item registra tipo, junta atual e junta anterior. A validação recusa máquinas sobrepostas, extração fora da jazida, números repetidos, dois itens na mesma junta e reservas acima do limite.

Uma partida da V0.26 converte cada máquina instalada para o mesmo lugar, com receita e progresso, e recebe uma linha que passa pelas entradas e termina na bancada. Os campos `Perfuratriz`, `Draga`, `Forno`, `Montadora` e `FundirVidro` são lidos uma vez e deixam de ser gravados. Salvar na V0.26 descarta as máquinas novas. Ver [ADR 018](../adr/018-industria-modular.md).

## V0.28 · Descobertas

`Fazenda.Pesquisa` guarda `Inspiracao`, `Feitas`, `Trocar`, `Mecanicos` e `Brotos`, a contagem do posto de troca. Cada oficina registra em `Mecanicos` quantos brinquedos prontos levaram componente. `Industria` ganha `Filtros`, com trecho e item, e `Elevadas`, com início e fim no sentido da carga. O item suspenso leva `Alto`. A validação recusa uma segunda descoberta sem a primeira, melhorias sem a descoberta correspondente, separador ou elevada sem pesquisa e dois itens no mesmo metro do mesmo nível.

Uma partida sem `Pesquisa` recebe as descobertas das melhorias já compradas e inspiração pelas entregas antigas, até 60. Salvar na V0.27 descarta pesquisa, separadores e elevadas. Ver [ADR 019](../adr/019-pesquisa.md).

## V0.29 · Água da casa e preferências

`Fazenda.Bebedouro` guarda `Agua`, `Goles`, `Transporte` e `Espera`. A vez de beber sai do resto da divisão de `Goles` por cinco. A validação recusa água fora de 0 a 4, goles negativos, percurso fora de 0 a 8 segundos, espera de 20 segundos ou mais e uma visita em andamento com a tigela vazia. O ramal da casa usa os segmentos de `Fazenda.Tubos` e não tem campo próprio.

Sem `Bebedouro`, a partida começa com a tigela vazia. `EstadoDosPets` perdeu `Agua` e `Jato`, que só controlavam a animação antiga. Uma partida da V0.29 abre na V0.28, que devolve à sala quem parou na nova saída da varanda. Salvar por lá descarta a tigela. Ver [ADR 023](../adr/023-agua-na-casa.md).

O carinho nos Mochis e a pose da câmera aérea são transitórios. A preferência `nitidez`, na seção `jogo` de `user://preferencias.cfg`, só existe quando o jogador escolhe um valor diferente do sugerido. Ver [ADR 024](../adr/024-nitidez.md).

## V0.30 · Galpões, campos, moinho e mesa

`Fazenda.Industria` ganha três campos. Os que faltam em uma partida antiga começam vazios.

| Campo | O que guarda |
| --- | --- |
| `Galpoes` | `Id`, `Local`, `Estoque` do balcão, `Parada` e `Uso` da ponte, a última vaga atendida e o último item enviado. `Ponte` guarda a viagem em andamento, com origem, destino, item, carga e tempo |
| `Lavouras` | `Id`, canto noroeste em `X` e `Z`, `Largura`, `Fundura`, `Canto` da saída, `Crescimento`, `Colhido` em metros, `Volta` e `Saida`, a caçamba |
| `Moinho` | Uma máquina no formato das outras, com `Id` 0 e lugar fixo |

`Fazenda.Mesa` guarda `Comida`, `Espera`, `Servindo`, `Relogio`, `Porcoes`, `Comidas`, `Lanches` e `Feitas`, a quantidade de metas cumpridas. Uma máquina dentro de um galpão leva o número dele em `Galpao`. O campo `Vidro` das máquinas continua com esse nome no arquivo e passou a indicar a segunda receita, do forno ou da padaria. `Itens` aceita `Morango`, `Trigo`, `Farinha`, `Pao` e `Torta`. Os tipos de máquina são gravados pelo número, por isso os novos entram no fim da lista.

A validação recusa galpões, campos e máquinas sobrepostos, máquina fora de uma vaga do seu galpão, padaria ao ar livre, moinho em outro lugar, campo fora das medidas, caçamba acima de 12, viagem com mais de oito itens e refeição com mais porções que a mesa. A luz das torres é recalculada no primeiro passo e não fica gravada.

Uma partida da V0.29 abre com o moinho parado, a mesa vazia e as máquinas nos mesmos lugares. No sentido contrário, a V0.29 recusa uma partida com itens ou máquinas novas e deixa o arquivo como está. Sem eles, ela abre, e salvar por lá descarta galpões, campos, moinho e mesa. Ver os ADRs [025](../adr/025-galpao-de-vidro.md), [026](../adr/026-torre-de-cultivo.md), [027](../adr/027-trigo-e-moinho.md) e [028](../adr/028-mesa-dos-mochis.md).

## V0.31 · Volumes

O formato da partida não mudou. As classes que ela grava são as mesmas da V0.30, e o som não guarda nada sobre a fazenda.

`user://preferencias.cfg` ganha duas chaves na seção `jogo`, ao lado de `volume`, `mouse` e `nitidez`.

| Chave | Valores | O que controla |
| --- | --- | --- |
| `ambiente` | 0 a 100, com 100 na primeira vez | Campo, chuva e cômodos |
| `efeitos` | 0 a 100, com 100 na primeira vez | Máquinas, passos, Mochis e botões |

`volume` continua como volume geral e vale para os dois. Um valor fora da faixa ou de outro tipo volta para dentro dela. A V0.30 lê o mesmo arquivo e conserva as chaves que não conhece. Ver o [ADR 029](../adr/029-som.md).

## V0.32 · Feira, pátio e mergulho

`Fazenda.Feira` é um campo novo. Uma partida sem ele recebe uma feira fechada, que abre sozinha se a fazenda já produz algo que ela compra.

| Campo | O que guarda |
| --- | --- |
| `Banca` | Quantidade de cada produto, de 0 a 12 |
| `Fregueses` | Até três, cada um com `Numero`, `Lugar`, `Itens`, `Relogio` desde a saída da vila, `Saida` do balcão e `Pago` |
| `Itens` de um freguês | `Tipo`, `Pede` e `Tem`, o que já está na cesta |
| `Aberta`, `Espera` e `Vez` | Se a feira começou e quanto falta para o próximo freguês e para o próximo item |
| `Pedidos`, `Entregas`, `NoPrazo` e `Ganho` | Contas da feira. `Entregas` decide quantos lugares o balcão tem |

A validação recusa produto que a feira não vende, banca ou cesta acima do limite, mais entregas que pedidos, freguês com número futuro ou repetido, dois no mesmo lugar, pagamento sem saída e saída no futuro. Itens que ainda rolam até a banca, moedas e o painel aberto são transitórios.

`Solar.Passeio` ganha dois números, com zero quando faltam. `Alem` conta os metros depois da cerca, e o `Z` gravado para em 18, que é o limite das versões anteriores. `Fundo` guarda a descida de quem mergulha. A leitura aceita até 8 m além da cerca e até 3 m de descida.

**Ida e volta com a V0.31.** A mesma partida foi aberta na V0.32, gravada, aberta e gravada na V0.31 e aberta de novo na V0.32. Máquinas, campo, 98 peças de esteira, itens e créditos continuaram iguais. A V0.31 põe quem estava no lago no quintal e quem estava no pátio junto à cerca. Gravar por lá descarta `Feira`, `Alem` e `Fundo`, então a banca e os pedidos em andamento se perdem, e a feira recomeça com um lugar no balcão. Os créditos ganhos ficam. Ver os ADRs [030](../adr/030-feira.md) e [031](../adr/031-lago-nadavel.md).

## V0.33 · Enfeites

`Fazenda.Decoracao` é um campo novo. Uma partida sem ele recebe uma loja sem nada comprado.

| Campo | O que guarda |
| --- | --- |
| `Estoque` | Quantidade de cada enfeite comprado e ainda não colocado, pelo nome |
| `Postos` | Cada enfeite no terreno, com `Tipo`, pelo número, e `Local`, com `X`, `Z` e `Giro` |

```json
"Decoracao": { "Estoque": { "Vaso": 3 }, "Postos": [{ "Tipo": 1, "Local": { "X": -40, "Z": 0, "Giro": 0 } }] }
```

Um enfeite novo entra no fim da lista em [Decoracao](../../game/Lar/Decoracao.cs), para os números antigos continuarem valendo. A validação recusa quantidade negativa, mais de 400 somando os dois campos, tipo desconhecido, posição fora do encaixe de meio metro ou da fazenda, giro inválido e dois enfeites no mesmo lugar. O enfeite na mão e a página aberta são transitórios.

**Ida e volta com a V0.32.** A mesma partida foi gravada na V0.33 com 19 enfeites no terreno e cinco no estoque, aberta e gravada na V0.32 e aberta de novo na V0.33. Máquinas, galpão, campo, itens, grade, ligações e créditos continuaram iguais. Gravar na V0.32 descarta os enfeites e os créditos gastos neles. Para recuperar os créditos antes, guarde as peças e devolva-as na loja. Ver o [ADR 032](../adr/032-loja-de-enfeites.md).
