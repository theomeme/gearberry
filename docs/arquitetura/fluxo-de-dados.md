# Da construção à tigela

[System Design](system-design.md) · [Componentes](componentes.md)

**Exemplo jogável.** Na grade de 10 × 7, instale um painel e uma bomba. Selecione a bomba, pressione **L** e clique no abrigo. Pressione **B** para caminhar. Com energia e a conexão ativa, acompanhe a contagem de água e o bebedouro.

```mermaid
sequenceDiagram
    participant C as Casa
    participant D as DemoSolar
    participant F as Fazenda
    participant Q as QuintalSolar
    participant S as SalaDosPets
    C->>D: Clique ou tecla na grade
    D->>F: Instalar ou Ligar
    F-->>D: Sucesso ou motivo da recusa
    loop Quadro com demo ativa
        C->>D: Avancar(dt)
        opt Produção em andamento
            D->>F: Avancar(dt vezes ritmo)
            F->>F: Energia, produção, distribuição e pedidos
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
