# ADR 006 · Instalações de produção fora da grade

**Status** — A ligação automática da água foi substituída pelo [ADR 014](014-tubulacoes.md) na V0.23. Aceito na V0.15. A entrega direta foi substituída pelo [ADR 007](007-celeiro.md) na V0.16. Complementa o [ADR 005](005-casa-no-terreno.md). [System Design](../arquitetura/system-design.md)

## Contexto e hipótese

Na V0.14, a estufa de vidro e o poço eram decorativos. A hipótese é que montar uma linha nesses lugares e seguir a água caminhando ajude o jogador a entender por que as plantas crescem e de onde vêm os brotos. O critério funcional é completar uma colheita a pé sem ocupar uma célula ou interromper a campanha.

## Alternativas e decisão

Estender a grade exigiria adaptar a câmera e a ocupação de todo o mapa. Tubos livres exigiriam edição de curvas, suportes e colisões. Para testar a ideia, escolhemos uma rota fixa elevada e cinco instalações por proximidade. O jogador controla a bomba, o cultivo e o destino da colheita.

[Fazenda](../../game/Lar/Energia.cs) mantém uma [Irrigacao](../../game/Lar/Irrigacao.cs) no mesmo relógio da produção existente. O painel solar do kit é dedicado e gratuito para permitir começar a pé com os 45 créditos intactos. A reserva é de água. A chuva interrompe a bomba e o transporte. Plantas já abastecidas continuam crescendo.

## Consequências e evidências

A linha usa o mesmo salvamento, pausa e ritmo da grade. A venda gera um crédito por lote. A entrega direta usa o estoque de entrada de uma cozinha ou oficina ativa com espaço. A conexão até a grade é lógica. O tubo visível corresponde apenas ao percurso da água.

Os [testes](../arquitetura/performance.md) separam regras, percurso e representação gráfica. Ainda precisamos observar se o kit gratuito facilita demais a campanha e se um jogador encontra a estufa sem usar atalhos. Reavaliar a rota fixa quando houver múltiplas origens e destinos no mapa ou quando o jogador precisar escolher o trajeto.
