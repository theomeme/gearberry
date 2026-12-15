# Devlog 01 · Uma maçã debaixo dos meus pés

**Pergunta do episódio** — Consigo acompanhar uma maçã passando sob a varanda e ainda sentir que estou andando sobre vidro?

**Abertura sugerida** — “Eu queria construir uma fazenda onde até o caminho da comida dos meus pets fosse divertido de assistir. Hoje vou testar isso com uma maçã e um pedaço de chão.”

## Preparação no Mac

1. Usar o [Godot 4.8 para macOS](https://godotengine.org/download/macos/) na opção **.NET – Apple Silicon**, com o [SDK .NET 10 para macOS Arm64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0). O [guia de C# do Godot](https://docs.godotengine.org/en/stable/tutorials/scripting/c_sharp/c_sharp_basics.html) explica por que a compilação precisa do SDK.
2. Abrir o [GNU Emacs](https://www.gnu.org/software/emacs/download.html). Se quiser manter os movimentos do Vim, experimentar [Evil](https://github.com/emacs-evil/evil). Vale começar só com navegação, edição e gravação de arquivos.
3. No Godot, criar um projeto, salvar uma cena 3D e anexar o primeiro script C# a um nó. Isso gera os arquivos de projeto e solução. Deixar o Godot aberto.
4. No Emacs, usar `C-x C-f` para abrir o arquivo `.cs`, editar, salvar com `C-x C-s` e voltar ao Godot para executar a cena com `F6`. A tecla `C` nos atalhos do Emacs significa Control. Evitar editar o mesmo arquivo nos dois programas ao mesmo tempo.
5. Para verificar a compilação separadamente, abrir o terminal na pasta do `.csproj` e executar os comandos abaixo. A lista deve incluir um SDK 10.x e a compilação deve terminar sem erros.

```sh
dotnet --list-sdks
dotnet build
```

### Quando quiser autocompletar

Uma combinação possível é Emacs 30.1 ou superior, Eglot, [eglot-csharp](https://github.com/razzmatazz/eglot-csharp#installation) e [csharp-ls 0.28.0](https://www.nuget.org/packages/csharp-ls/0.28.0). A versão foi escolhida para rodar com .NET 10. A [0.29.0](https://www.nuget.org/packages/csharp-ls/0.29.0) exige SDK 11.

```sh
dotnet tool install --global csharp-ls --version 0.28.0
```

Esse comando instala o servidor de linguagem. Para conectá-lo ao editor, seguir a seção de instalação do eglot-csharp conforme a configuração do Emacs. Abrir o script do projeto e executar `M-x eglot-csharp-mode` se a integração estiver inativa. No Mac, `Esc` seguido de `x` também abre o campo de comandos. Testar as sugestões dentro de um método do script digitando `GD.` e chamando `M-x completion-at-point`. Apagar o trecho de teste.

O menu de editores C# do Godot não lista o Emacs. Abrir o arquivo diretamente no Emacs permite trabalhar sem personalizar esse menu.

## Exercício de programação

Criar uma cena com uma câmera fixa na altura dos olhos, um trecho de piso, uma faixa escura abaixo dele e uma esfera vermelha no lugar da maçã. O primeiro script deve deslocar a fruta entre dois pontos em velocidade constante. Quando sair do campo de visão, ela pode voltar ao início.

**Conceitos para discutir antes de escrever o script**

- Qual eixo da cena acompanha a esteira? Onde ficam o início e o fim em relação a ela?
- Se a velocidade é dada em metros por segundo, quanto a maçã deve andar em um quadro que durou 0,016 segundo?
- Para o primeiro teste, quem controla a posição da maçã? O que mudaria se a esteira precisasse parar com três frutas em cima?

**Experimento visual** — Gravar a mesma tomada com piso opaco, com um vão aberto e com vidro emoldurado. Manter a câmera fixa. Ajustar uma variável de cada vez, começando pela moldura ou pelo brilho do material. Ver se o vidro continua legível quando a fruta sai de quadro.

**Critério de conclusão** — A maçã é fácil de acompanhar, o jogador identifica uma superfície sólida e o percurso parece ter a mesma velocidade em taxas de quadros diferentes. A caminhada, a movimentação de vários itens e o pet podem entrar em episódios posteriores.

## Plano de gravação

No Mac, usar [Shift + Command + 5](https://support.apple.com/pt-br/102618) para selecionar a área da tela e escolher o microfone em Opções. Fazer um teste curto e ouvir a gravação antes da sessão. Se for gravar os sons internos do jogo, verificar separadamente se eles aparecem no clipe.

| Tomada | Imagem a guardar | Pergunta para a narração |
| --- | --- | --- |
| Antes | Cena simples com o piso opaco | Por que quero enxergar o que passa aqui embaixo? |
| Implementação | Um trecho curto da edição no Emacs e a primeira execução no Godot | Como transformar velocidade em deslocamento? |
| Descoberta | Duas tentativas no mesmo enquadramento | Em qual delas o piso parece um buraco? |
| Resultado | Dez segundos da fruta passando sob o vidro, sem o editor na tela | Para onde essa maçã deveria ir agora? |

### Registro após gravar

- O que consegui implementar?
- O que me surpreendeu ao assistir?
- Que decisão de arquitetura quero revisar?
- Qual clipe mostra melhor a diferença?
- O que vou tentar no próximo episódio?
