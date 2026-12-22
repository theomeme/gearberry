# V0.14 · Atravessar a casa no mesmo terreno

[ADR 005](adr/005-casa-no-terreno.md) · [Protocolo](arquitetura/performance.md) · [Referência da V0.13](desempenho-v0.13.md)

**Hipótese.** Uma única câmera e uma abertura real eliminariam a troca de perspectiva e reduziriam as chamadas de desenho durante a entrada. Para aceitar a mudança, exigimos ida e volta sem salto de posição ou troca de câmera, gravação com retomada e entregas em andamento. O ganho de tempo de quadro foi avaliado separadamente.

## Travessia em movimento

Godot 4.8 .NET, Apple M1, Metal, Forward+, 1280 × 720. A [medição](../testes/travessia.gd) começa em Z próximo de 2,4 m e termina cerca de dois metros dentro da casa. Cada versão segue o eixo da própria porta com W, após 45 quadros iniciais e a caminhada de aproximação. A posição da câmera, a velocidade interna e o cenário mudaram entre versões. A rota é equivalente em intenção e não idêntica em distância ou duração.

| Versão | Quadros | Média em ms | P95 em ms | Chamadas por quadro | Trocou câmera |
| --- | ---: | ---: | ---: | ---: | --- |
| V0.13, execução inicial | 70 | 49,75 | 79,25 | 1.324 | Sim |
| V0.13, repetição 1 | 85 | 20,00 | 18,72 | 1.373 | Sim |
| V0.13, repetição 2 | 93 | 16,83 | 17,40 | 1.450 | Sim |
| V0.14 final, execução 1 | 94 | 16,66 | 16,92 | 951 | Não |
| V0.14 final, execução 2 | 94 | 16,66 | 17,94 | 950 | Não |

Nas duas repetições da V0.13 e nas duas medições finais da V0.14, a média das chamadas caiu de 1.411,5 para 950,5, cerca de **33%**. A primeira execução antiga foi muito mais lenta. A causa dessa variação não foi isolada. O P95 das versões se sobrepõe nas repetições. Não há evidência suficiente para prometer um ganho de FPS em todas as máquinas.

## Vistas fixas da V0.14

O [teste de vistas](../testes/desempenho.gd) mediu 120 intervalos após 35 quadros de aquecimento, com F3 fechado. A memória de vídeo estimada pelo Godot foi de 352,5 MiB nas três vistas.

| Vista | FPS | Média em ms | P95 em ms | Chamadas por quadro |
| --- | ---: | ---: | ---: | ---: |
| [Casa](v0.14-casa.png) | 59,99 | 16,67 | 16,99 | 705 |
| [Mochis](v0.14-mochis.png) | 60,00 | 16,67 | 17,36 | 1.563 |
| [Entrada](v0.14-entrada.png) | 60,01 | 16,67 | 16,84 | 1.314 |

O [relatório anterior](desempenho-v0.13.md) registrou 531, 590 e 891 chamadas nessas vistas. A câmera e o enquadramento mudaram. Agora o terreno, as salas e os móveis coexistem. As chamadas aumentaram nas vistas fixas, com destaque para os Mochis. A próxima investigação é medir o custo da geometria oculta e da rede cheia.

## Como repetir

Rode um comando por vez, sem outras instâncias abertas e sem taxa fixa para medir desempenho.

```sh
./Jogar.command --versao V0.13 --position 60,60 --script "$PWD/testes/travessia.gd"
./Jogar.command --versao V0.14 --position 60,60 --script "$PWD/testes/travessia.gd"
./Jogar.command --versao V0.14 --position 60,60 --script "$PWD/testes/desempenho.gd" -- "$PWD/.tools/med14"
```

O [teste funcional](../testes/solar.gd) usa taxa fixa. Na V0.14, ele verificou [entrada](v0.14-abrindo.png), gravação na soleira, [arco](v0.14-arco.png), gravação e retomada nos Mochis e [saída](v0.14-saindo.png). A água passou de duas para quatro entregas. O teste automatizado não mede o conforto de quem joga.
