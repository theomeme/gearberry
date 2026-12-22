# Comparação dos interiores no Apple M1

No Godot 4.8 .NET, Forward+ e Metal, a maior diferença apareceu na sala dos Mochis. O quadro médio caiu de 40,33 para 16,77 ms. A referência de 60 FPS corresponde a 16,67 ms. As duas vistas internas ficaram próximas dela na V0.13, com alguns quadros mais lentos.

| Vista | Versão | FPS | Média em ms | P95 em ms | Draw calls | Primitivas | Vídeo em MiB |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| [Casa](v0.12-casa-f3.png) | V0.12 | 26,39 | 37,89 | 45,33 | 1.395 | 2.532.755 | 480,5 |
| [Casa](v0.13-casa-f3.png) | V0.13 | 59,13 | 16,91 | 18,49 | 531 | 283.406 | 352,5 |
| [Mochis](v0.12-mochis-f3.png) | V0.12 | 24,79 | 40,33 | 47,33 | 1.134 | 1.843.760 | 480,5 |
| [Mochis](v0.13-mochis-f3.png) | V0.13 | 59,62 | 16,77 | 19,77 | 590 | 199.776 | 352,5 |
| Entrada | V0.12 | 60,00 | 16,67 | 16,83 | 891 | 3.698.111 | 480,5 |
| Entrada | V0.13 | 59,99 | 16,67 | 16,98 | 891 | 3.698.112 | 352,5 |

## Como ler

- **P95** é o tempo em que 95% dos quadros terminaram. Quanto menor, melhor.
- **Draw calls** são chamadas de desenho por quadro. O [monitor do Godot](https://docs.godotengine.org/en/stable/classes/class_performance.html) também informa primitivas, incluindo passes de sombra e profundidade. A contagem pode incluir o mesmo triângulo várias vezes.
- **Memória de vídeo** é a estimativa do Godot para o jogo inteiro. O painel mostra “indisponível” quando o sistema não informa o valor.
- As capturas com F3 mostram outra janela de amostragem. Os números da tabela foram medidos com F3 fechado.

## Repetir

Feche outras instâncias do jogo. Rode um comando de cada vez na raiz do projeto, mantendo a janela visível. O teste usa uma pasta de preferências separada e não salva no progresso pessoal.

```sh
./Jogar.command --versao V0.12 --position 60,60 --script "$PWD/testes/desempenho.gd" -- "$PWD/.tools/medidas12"
./Jogar.command --versao V0.13 --position 60,60 --script "$PWD/testes/desempenho.gd" -- "$PWD/.tools/medidas13"
```

O [teste](../testes/desempenho.gd) usa uma janela de 1280 × 720. Em cada vista, aguarda 35 quadros de aquecimento e mede 120 intervalos entre quadros renderizados. Depois, abre o painel, verifica as métricas, registra a imagem e fecha o painel. Não use taxa de quadros fixa. Os resultados representam uma execução por versão nas vistas paradas. Não medem a passagem pela porta, uma fazenda cheia ou o custo isolado dos móveis.
