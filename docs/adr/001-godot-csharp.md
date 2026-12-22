# ADR 001 · Godot .NET e C#

**Status** — Aceito. Registro retrospectivo da arquitetura em uso na V0.13. [System Design](../arquitetura/system-design.md)

## Contexto e alternativas

Precisamos prototipar cenas 3D e testar regras de automação com rapidez. Migrar para Unity exigiria adaptar cenas, entrada e APIs. Concentrar tudo em scripts de cena diminuiria a separação entre a simulação e os testes executáveis com .NET.

## Decisão e motivo

Manter Godot .NET com C# e deixar as regras de Fazenda independentes dos nós. Usar GDScript para os testes que controlam a cena e para o painel F3. Isso permite aproveitar o protótipo e testar a produção sem carregar modelos. A [lista de dependências](../arquitetura/componentes.md) registra as versões.

## Consequências e evidência

O desenvolvimento requer a edição .NET do Godot e o SDK compatível. Mudanças na integração precisam de teste dentro da engine. O [projeto de testes](../../testes/Testes.csproj) compila Energia e Rotina diretamente. Os [testes de domínio e integração](../arquitetura/performance.md) passaram. Não houve comparação de desempenho entre engines.

**Reavaliar** se uma plataforma necessária ficar incompatível com a combinação adotada ou se as regras passarem a exigir a cena para serem testadas.
