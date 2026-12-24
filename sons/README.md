# Oficina de sons do Gearberry

[System Design](../docs/arquitetura/system-design.md) · [ADR 029](../docs/adr/029-som.md) · Inventário de assets da [V0.31](../docs/arquitetura/gerenciamento-de-assets.md#v031--sons) e da [V0.32](../docs/arquitetura/gerenciamento-de-assets.md#v032--feira-e-lago)

Todos os sons do jogo saem deste código em C#. Não há gravações, amostras de terceiros nem pacotes. O jogo só usa os WAVs prontos em [game/Sons](../game/Sons).

## Ouvir e gerar

Abra [ouvir.html](ouvir.html) no navegador para tocar os 186 arquivos fora do jogo. Os 29 da V0.32 estão nos grupos da feira e da água, e ainda não foram ouvidos por ninguém. Marque o que incomodar e copie a lista no fim da página. No navegador, um som contínuo pode ter uma pequena falha na emenda. No jogo, ele repete sem pausa.

Regrave tudo e confira a medida de cada som:

```sh
./sons/gerar.command
```

Desenhe a onda e o espectro dos sons que começam com um nome:

```sh
./sons/gerar.command ver sino passo_terra
```

As folhas ficam em `.tools/sons`, com até 16 sons em cada uma. A última linha da medida precisa dizer `0 fora`. A `soma` identifica o conjunto e só muda quando o código muda.

## Criar ou mudar um som

1. Escreva o pedido em [pedido.txt](pedido.txt): nome, classe, duração mínima e máxima, `m` para mono ou `s` para estéreo e uma descrição do que se deve ouvir.
2. Faça o som na família dele: [Ambiente](Ambiente.cs), [Maquinas](Maquinas.cs), [Transporte](Transporte.cs), [Jogador](Jogador.cs), [Mochis](Mochis.cs), [Feira](Feira.cs) ou [Agua](Agua.cs). [Estudio](Estudio.cs) tem as fontes, os filtros, os envelopes e a montagem.
3. Gere, veja a folha e ouça na página.
4. Abra o jogo com `./Jogar.command`, que importa os arquivos novos.
5. Um som novo precisa de uma linha em [Mistura](../game/Lar/Mistura.cs), com volume, alcance e pista, e de algo no jogo que o peça. O teste [som.gd](../testes/som.gd) falha se um arquivo da pasta nunca tocar.

Use só o `Acaso` recebido. O mesmo código precisa gerar os mesmos bytes.

## Caráter

O jogador passa horas na fazenda. O som informa e dá prazer, sem cansar.

- **Curto, redondo e quente.** Sempre um material de verdade: madeira, latão, cobre, pedra, vidro, pano, lã, água, terra ou grão. Nada de bipe puro.
- **Agudos contidos.** O que repete sem parar tem quase nada acima de 5 kHz. Chuva, insetos e pássaros podem passar disso.
- **Uma escala só.** As notas são da pentatônica de dó maior. Os motores ficam em dó ou sol, para várias máquinas juntas formarem um acorde.
- **Variação é o mesmo gesto com outro acaso.** Mudam os tempos, os grãos e a força, e não só o tom.
- **Máquinas têm vida.** O motor respira, a carga muda e um detalhe acontece fora do ritmo.

## Receitas

| Material | Como é feito |
| --- | --- |
| Madeira | Modos em 1 : 2,76 : 5,40 : 8,93, com queda de 0,04 a 0,2 s e os agudos somem primeiro |
| Latão e ferro | Modos sem harmonia, como 1 : 1,58 : 2,24 : 2,92, com queda de 0,2 a 1 s |
| Vidro | Modos altos, de 1,8 a 5 kHz, curtos, com um contato mínimo |
| Pedra | Muitos grãos em poucos milissegundos e um corpo grave |
| Passo | Dois contatos, calcanhar e ponta, com 50 a 90 ms entre eles, e a textura do piso por cima |
| Gota e bolha | Um seno que sobe em 30 a 80 ms. Água que corre é a soma de centenas delas |
| Chuva | Gotas em instantes sorteados sobre um fundo rosa. O telhado e o vidro mudam o corpo de cada uma |
| Fogo | Ruído grave que ondula, com estalos de 1 a 4 ms |
| Vento | Ruído filtrado em que a força e a frequência andam juntas |
| Motor | Dois tons graves quase iguais, um pouco de rolamento e a respiração da carga |
| Pássaro | Um seno com a frequência desenhada nota a nota |
| Voz de Mochi | Um tom de 300 a 800 Hz que desliza por filtros que imitam vogais, com um pouco de sopro |

## O que a régua mede

[Regua](Regua.cs) leva cada arquivo ao nível da classe, escolhe a menor taxa de amostragem que preserva o som e recusa o que sair dos limites. [Prova](Prova.cs) confere as ferramentas da oficina antes de cada geração.

| Classe | Uso | Nível |
| --- | --- | --- |
| Leito | Fundo que repete, como vento e chuva | −28 dB |
| Maquina | Motor que repete | −23 dB |
| Toque, Sinal, Voz e Passagem | Tudo que acontece uma vez | −16 dB, com pico de até −1 dB |

Ela também recusa duração fora do pedido, estalo ou silêncio na emenda de um som que repete, resposta lenta, fim cortado e duas variações iguais. O centro do espectro e a parte acima de 5 kHz aparecem na tabela para comparar. A régua não diz se um som é bonito. Para isso, é preciso ouvir.
