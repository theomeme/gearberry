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
    F -. opcional .-> I[Bolsa - materiais, bancada e reposições]
    I -. opcional .-> EX[Serraria e Pedreira - instalação, atividade e progresso]
    F --> H[Horta - Irrigacao]
    F -. opcional .-> T[Central - regras, limites, excedentes e histórico]
    F -. opcional .-> L[Linha - módulos, modo, fila e vez]
    L --> X[Origem e instante de cada embarque]
    F --> D[Celeiro - estoque, espera, modo, vez e totais]
    S --> G[Grade, ritmo e pausa]
    S -. opcional .-> A[Caminhada]
    A --> B[Pose no mundo e indicador de interior]
```

## Gravação

[Casa.Capturar](../../game/Lar/Casa.cs) reúne a sessão. [Partida.Salvar](../../game/Lar/Partida.cs) valida o estado, serializa com System.Text.Json, escreve um arquivo `.tmp` e o move sobre o destino. Estado inválido ou falha tratada de escrita retorna falso. O temporário reduz a exposição a escritas incompletas. Não há histórico automático de partidas nesse fluxo.

Na V0.14, Caminhada contém X e Z no mundo e ângulos em radianos. Para manter o formato da V0.13, Partida ainda registra a pose interna em coordenadas do chalé e graus. No exterior, esse campo recebe uma pose interna de reserva. Com Interior verdadeiro ou no passeio independente, Casa recompõe a posição global a partir da pose local. Uma posição externa bloqueada após a reforma usa a vista 5.

Na V0.15, Fazenda.Horta guarda a montagem, a opção de venda ou envio, os interruptores, a água, o transporte, o cultivo e os totais de colheitas e entregas. A ausência desse campo cria um kit novo. O teste C# removeu o campo e também rejeitou uma reserva acima do limite. Uma versão antiga pode perder esses dados ao salvar por cima da partida.

Na V0.16, uma partida sem [Celeiro](../../game/Lar/Celeiro.cs) recebe estoque vazio e distribuição ligada. EnviarRede passa a alimentar o celeiro. Entregas antigas já chegaram às máquinas, por isso a soma de estoque e saídas pode ser menor que Horta.Enviados. A leitura rejeita soma maior, estoque fora de 0 a 12 e espera fora de 0 a 2 segundos.

## Retomada

**Continuar** usa a partida lida pelo menu. A leitura rejeita propriedades duplicadas, verifica posição livre, limites de câmera, rotina, ritmo e [validade da fazenda](../../game/Lar/Energia.cs). Uma correção específica reposiciona o jogador na região afetada pela mudança do sofá. Dados inválidos ou falha tratada de leitura resultam em ausência de partida utilizável.

**Compatibilidade verificada.** O [teste solar](../../testes/solar.gd) remove o campo Passeio de uma gravação, retoma a rede e continua jogando. O caso porta salva na sala dos Mochis, retoma e volta ao exterior. A cobertura é parcial. Para alterar o formato, teste uma gravação anterior, uma atual e dados inválidos em pasta isolada. Registre campos opcionais, valores padrão e qualquer migração necessária.

## V0.17 · Central

Sem o campo Central, o jogo alterna destinos, começa com histórico vazio, meta de cinco rações e reserva de 20%. As três regras começam desligadas. A validação confere enumeração, limites, vendas e janela temporal. A preferência efetiva é recalculada. Ao retomar, o painel fica fechado e o passeio recupera o controle da câmera.

## V0.18 · Viagens

Sem Linha, a partida recebe uma linha sem módulos adicionais nem cargas. A espera antiga sem destino atribuído reinicia na próxima saída. A nova posição X mínima é −95 m. A leitura valida a quantidade de módulos, a origem das caixas, a ordem dos instantes, o intervalo de viagem, as reservas e o ID de saída. A pausa individual é salva em cada módulo. O carregamento reconstrói as malhas e as posições das caixas a partir da simulação.

## V0.19 · Inventário

Na ausência de `Fazenda.Bolsa`, o jogo mantém os módulos existentes e inicia com inventário vazio e bancada por construir. A bolsa registra `Itens`, `Construida` e `Retorno` por ponto, em segundos de simulação. Rejeitam-se quantidades negativas, tipos desconhecidos e prazos além de 30 segundos no futuro. Os pontos 0 e 1 ficam na clareira, 100 a 139 no lago e 200 em diante no bosque. O painel aberto é transitório.

## V0.20 · Produção

Cada posto em `Fazenda.Bolsa` guarda `Instalada`, `Ligada` e `Progresso` em segundos no intervalo [0, 12). Um posto instalado exige bancada. Um posto ausente na gravação começa desligado, sem instalação nem progresso. Os itens da V0.19 continuam disponíveis. O tempo fora do jogo não gera lotes.
