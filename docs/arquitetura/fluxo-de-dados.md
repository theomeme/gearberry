# Da construção à tigela

[System Design](system-design.md) · [Componentes](componentes.md)

**Exemplo jogável.** Na grade de 10 × 7, instale um painel e uma bomba. Selecione a bomba, pressione **L** e clique no abrigo. Pressione **B** para caminhar. Com energia e a conexão ativa, acompanhe a contagem de água e o bebedouro.

```mermaid
sequenceDiagram
    participant C as Casa
    participant D as DemoSolar
    participant F as Fazenda
    participant R as Central
    participant H as Irrigacao
    participant B as Celeiro
    participant Q as QuintalSolar
    participant S as SalaDosPets
    C->>D: Clique ou tecla na grade
    D->>F: Instalar ou Ligar
    F-->>D: Sucesso ou motivo da recusa
    loop Quadro com demo ativa
        C->>D: Avancar(dt)
        opt Produção em andamento
            D->>F: Avancar(dt vezes ritmo)
            F->>R: Avaliar reserva da bateria
            F->>H: Passo de 0,25 s e chuva
            opt Colheita pronta
                H->>F: Vender ou guardar broto
                opt Envio ativado
                    F->>B: Depositar se houver espaço
                end
                F-->>H: Aceitar ou aguardar espaço
            end
            F->>F: Produção e distribuição pelos tubos
            F->>R: Atualizar entregas em 60 s e obter prioridade
            F->>B: Distribuir para a próxima máquina livre
            F->>F: Conferir pedido
        end
        D->>Q: Atualizar com estado e seleção
        C->>S: Atualizar com tempo escalado e Fazenda
        S->>S: Comparar contadores e animar
    end
```

## Dois relógios

[Casa._Process](../../game/Lar/Casa.cs) recebe o tempo do quadro. [DemoSolar](../../game/Lar/DemoSolar.cs) aplica o ritmo 1× ou 3×. [Fazenda.Avancar](../../game/Lar/Energia.cs) acumula a fração restante e consome passos de **0,25 segundo simulado**. Um quadro pode executar zero ou vários passos. Por exemplo, com acumulador vazio, 0,1 s a 3× gera um passo e deixa 0,05 s.

Em cada passo, a rede calcula a demanda e a geração, usa a energia disponível, avança as máquinas aptas, distribui as saídas e verifica o pedido. A chuva interrompe a geração solar. Baterias podem sustentar a produção. A animação dos tubos representa o fluxo calculado.

## O que o jogador vê

- [SalaDosPets.Receber](../../game/Lar/SalaDosPets.cs) compara os totais de água, refeições e brinquedos com o estado local. A água reinicia o temporizador do jato. A ração inicia o ciclo quando ele está livre. O brinquedo depende do intervalo entre jogadas. Várias entregas podem resultar em uma única reação visível.
- **B** muda a interação. **Espaço** zera o ritmo da produção e do ciclo integrado. **Esc** pausa a árvore para abrir o menu. Atravessar a porta preserva a rede e a câmera de caminhada, conforme o [ADR 005](../adr/005-casa-no-terreno.md).
- **Passear pela casa** permite uma rotina independente. Sair pela porta inicia uma nova fazenda nesse modo. Para recuperar uma rede gravada, use [Continuar](persistencia.md).

Para conferir a cadeia completa, use os testes de campanha e travessia do [protocolo de validação](performance.md).

## Poço e estufa no mapa

[ADR 006](../adr/006-irrigacao-no-mapa.md) · [Irrigacao](../../game/Lar/Irrigacao.cs)

```mermaid
flowchart LR
    P[Painel solar] --> B[Bomba do poço]
    B -->|4 s de bombeamento| T[Tubo]
    T -->|4 s de viagem| A[Reserva até 3 águas]
    A -->|1 água| E[Estufa de vidro]
    E -->|2 s de rega e 6 s de crescimento| C[Coletor]
    C -->|2 s| D{Destino}
    D -->|Venda| V[1 crédito]
    D -->|Envio| L[Celeiro até 12 brotos]
    L -->|cheio e venda de excedentes ligada| V
    L -->|1 broto a cada 2 s| J{Vez e vaga}
    R[Preferência e regras da torre] --> J
    J --> K[Cozinha]
    J --> O[Oficina]
```

A bomba para com chuva, pausa local ou tanque cheio. A estufa consome uma unidade ao iniciar um lote. Sem coletor, o cultivo maduro aguarda instalação. Com o celeiro cheio, o lote permanece no coletor até a liberação ou a mudança para venda.

Por padrão, o [celeiro](../adr/007-celeiro.md) alterna cozinha e oficina. Se o tipo preferido estiver indisponível, o outro recebe. Dentro de cada tipo, vence a máquina ativa com menos brotos, abaixo do limite de seis. Em empate vale a ordem de instalação. Sem vaga, a espera para em dois segundos. A transferência debita uma unidade e incrementa a entrada no mesmo passo, depois dos tubos e antes de conferir o pedido. A nova entrada só afeta a demanda de energia do passo seguinte. A entrega de brotos não conta como ração, brinquedo ou água no abrigo.

## Ordem das regras na V0.17

A [torre](../adr/008-central-da-torre.md) avalia a reserva antes da demanda. A estufa tenta depositar antes do despacho. Se não couber, a regra de venda pode aceitar o lote sem tocar no estoque. A grade usa os tubos antes do celeiro. A torre descarta horários de entrega com idade de 60 s ou mais e resolve a preferência conforme a meta. A pausa manual do celeiro bloqueia o despacho. Oficinas suspensas não recebem, produzem ou despacham. A mesma seleção de destino orienta a esteira e o painel.
