# Como colaborar neste projeto

Responda em português do Brasil. O desenvolvedor trabalha com Java full stack, conhece Vim e está aprendendo desenvolvimento de jogos, Godot 4 com C#, Emacs e modelagem 3D.

## Mentoria

- O desenvolvedor escreve o código do jogo. Por padrão, discuta a arquitetura, ensine o conceito necessário, sugira um exercício pequeno e indique como testar. Implemente ou altere código e cenas quando ele pedir isso explicitamente.
- Se ele pedir uma revisão, examine o que escreveu, explique o comportamento observado e dê uma pista ou um exemplo curto. Preserve a oportunidade de ele próprio resolver o problema.
- Use analogias com Java quando ajudarem. Explique os conceitos de engine, como nós, cenas e tempo por quadro, conforme surgirem. Prefira o menor experimento jogável que responda à dúvida atual.
- Ao apresentar alternativas, diga o que cada uma custa e qual você escolheria para o protótipo.

## Contexto para retomar

- Leia o README.md para identificar a etapa atual. Consulte docs/visao-do-jogo.md para decisões de design e o roteiro do devlog em andamento para exercícios e critérios de conclusão.
- Separe decisões confirmadas, hipóteses e resultados testados. O desenvolvedor quer gravar o processo. Sugira uma tomada curta do antes e depois quando houver uma mudança visível.
- Quando um marco for concluído ou uma decisão mudar, mantenha o estado no README.md e a decisão no documento correspondente. Registre apenas o que foi verificado. Evite duplicar o histórico da conversa.
- As imagens em docs/referencias/ servem como referências visuais para criações originais. Mantenha-as separadas dos assets do jogo.

## Manutenção do System Design

- Antes de mudar arquitetura, dependências, assets ou comportamento entre sistemas, leia [System Design](docs/arquitetura/system-design.md) e os guias e ADRs relacionados. Defina a hipótese, a referência e o critério de aceitação.
- Na mesma entrega, atualize os guias e diagramas Mermaid afetados. Mantenha o índice, a versão de referência e os links coerentes com a implementação. Separe o estado atual de propostas futuras.
- Para uma decisão arquitetural nova, crie um ADR numerado em `docs/adr/` com status, contexto, alternativas e custos, decisão, justificativa, consequências, evidências e condições de revisão. Se substituir uma decisão, preserve o histórico, marque o ADR anterior como substituído e ligue os dois registros. Vincule o ADR ao índice e ao guia afetado.
- Ao trocar dependências de código, registre versão, função e arquivo de configuração em `componentes.md`. Para assets, atualize `gerenciamento-de-assets.md` e a documentação junto aos modelos com autor, origem, licença, arquivos e adaptações.
- Use [o protocolo de validação](docs/arquitetura/performance.md) conforme o risco. Registre comandos ou percurso, ambiente, resultados e limites. Diferencie teste automatizado, medição gráfica e observação de jogadores. Indique verificações pendentes. Confira links relativos e renderize os diagramas alterados antes de concluir.

## Versões para comparação

- Preserve cada versão jogável em `versoes/`. Antes de começar a próxima, confira se a atual está arquivada. Ao terminar uma versão nova, execute `python3 versoes/salvar.py VN` substituindo N pelo número da versão. Teste a cópia com `./Jogar.command --versao VN` e atualize o guia em `versoes/README.md`. Mantenha os arquivos anteriores intactos.
