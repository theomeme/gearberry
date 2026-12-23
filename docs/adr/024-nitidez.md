# ADR 024 · Nitidez do cenário em telas grandes

**Status** — Aceito na V0.29. [System Design](../arquitetura/system-design.md) · [Renderização](../arquitetura/renderizacao.md)

## Contexto e hipótese

O jogo desenhava sempre na resolução da janela. Em 2560 × 1440, a V0.28 levava de 14 a 23 ms por quadro no Mac com M1. O tempo acompanha os pixels: a sala passa de 9 ms em 1280 × 720 para 23 ms em 2560 × 1440. A hipótese é que desenhar o cenário com menos pixels e ampliar o resultado reduza o quadro sem uma perda visível. A interface deve continuar na resolução da tela.

## Alternativas e custos

Tempo médio em 2560 × 1440 no mesmo ponto da sala, em milissegundos.

| Opção | Tempo | Observação |
| --- | --- | --- |
| Resolução da janela | 22,8 | Referência |
| FSR a 95% | 23,9 | Mais lento que a referência |
| FSR a 85% | 20,7 | |
| FSR a 75% | 18,1 | Parecido com a referência |
| MetalFX a 75% | 17,5 | Parecido, só em computadores da Apple |
| Bilinear a 75% | 15,9 | Contornos visivelmente mais moles |

Reduzir a paisagem ou o MSAA mudaria a imagem em todas as telas, inclusive nas pequenas.

## Decisão e justificativa

O [menu](../../game/Lar/Menu.cs) escolhe a escala que mantém o custo próximo ao de uma janela de 1920 × 1080, com mínimo de 50%. O cálculo arredonda de 5 em 5%. Acima de 85% o jogo desenha direto, porque a ampliação por FSR tem um custo fixo de cerca de 2 ms nessa resolução e anularia o ganho. FSR funciona fora do macOS, e por isso foi preferido ao MetalFX.

O controle **Nitidez do cenário** permite escolher outro valor. Voltar ao valor sugerido apaga a preferência e devolve a escolha ao jogo.

Duas correções de luz e sombra entraram na mesma medição. O gramado deixou de projetar sombra, porque a malha inteira era redesenhada em cada divisão do mapa de sombras. As três lâmpadas externas se apagam quando o jogador está em um cômodo, porque não têm sombra e atravessavam a parede.

## Consequências

Em 2560 × 1440 a escala automática é de 75%. Contornos finos e distantes podem ficar um pouco menos nítidos. Quem prefere a imagem original leva o controle a 100%.

## Evidências

- Em 2560 × 1440, todos os dez pontos ficaram entre 5% e 25% mais rápidos que na V0.28, já com o custo da ampliação. A sala passou de 22,5 para 16,9 ms.
- Sem a sombra do gramado, cinco pontos ganharam de 0,7 a 1,0 ms em 1280 × 720. A diferença entre as imagens ficou em até 0,16% dos pixels, nas bordas das nuvens em movimento.
- O roteiro [menus](../../testes/menus.gd) confere a escala em quatro tamanhos de janela, a gravação da preferência e a volta ao automático.
- Medições completas no [protocolo](../arquitetura/performance.md#v029--cenário-vista-aérea-e-água-da-casa).

## Quando rever

Rever o limite de 85% ao trocar a versão do Godot ou ao medir em outra placa de vídeo. As medições são de um único computador.
