# Regras de arquitetura · Gearberry

Lidas pelo PR Guard a cada PR, sempre da branch `main`. `MUST` quebrado bloqueia o merge. `SHOULD` quebrado vira aviso.

**Modo mentoria.** Este projeto é de aprendizado (veja [AGENTS.md](AGENTS.md)). No campo `fix` de cada achado, dê uma pista ou a pergunta certa, não o código pronto. Explique o conceito de engine envolvido quando ajudar.

## Lógica separada da engine

- **ARQ-001 (MUST)** A lógica de simulação fica em arquivos sem `using Godot`: hoje `Fluxo.cs`, `Historico.cs`, `Lanche.cs`, `Linha.cs`, `Montagem.cs` e `Rede.cs`. Esses arquivos não podem passar a depender de Godot.
- **ARQ-002 (MUST)** Arquivo novo de lógica pura entra em `testes/Testes.csproj` como `<Compile Include="../game/...">`.
- **ARQ-003 (SHOULD)** Regra de jogo nova (alimentação, estoque, receitas, fluxo) mora num arquivo de lógica pura. Os arquivos com Godot (`Painel*.cs`, cenas, `Varanda.cs`) desenham e repassam entrada, sem decidir a regra.
- **ARQ-004 (MUST)** Movimento e simulação usam o `delta` do quadro e dão o mesmo resultado em qualquer FPS. `testes/Program.cs` já cobre 15 a 144 FPS. Lógica nova que depende de tempo ganha um caso lá.

## Versões

- **ARQ-010 (MUST)** Os arquivos `versoes/V*.zip` já existentes nunca são alterados nem apagados.
- **ARQ-011 (SHOULD)** Versão nova arquivada também atualiza `versoes/README.md`.

## Documentação

- **ARQ-020 (SHOULD)** Marco concluído ou decisão nova atualiza o `README.md` (estado) ou `docs/visao-do-jogo.md` (decisão). Só o que foi verificado.
- **ARQ-021 (SHOULD)** Imagens de referência ficam em `docs/referencias/`, separadas dos assets do jogo.
