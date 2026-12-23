# ADR 013 · Posição, rotação e modelo compartilhado das estufas

**Status** — A coleta automática por trajetos fixos foi substituída pelo [ADR 015](015-esteiras.md) na V0.24. A ligação automática da água foi substituída pelo [ADR 014](014-tubulacoes.md) na V0.23. Aceito na V0.22. Substitui a disposição automática do [ADR 009](009-logistica-modular.md), a compra em lote do [ADR 010](010-materiais.md) e a busca por células do [ADR 012](012-foco.md). Estendido na V0.29 pelo [ADR 022](022-vista-aerea.md), que também posiciona obras vistas de cima. [System Design](../arquitetura/system-design.md)

## Contexto e hipótese

Na V0.21 a ordem na fila também determinava a posição. Os módulos menores tinham paredes sólidas e não ofereciam o corredor da estufa principal. A hipótese é que uma prévia com a porta indicada permita planejar o acesso. O teste exige confirmar duas orientações, bloquear a sobreposição sem cobrar, retomar a partida, entrar pela porta escolhida e pausar só a estufa visitada.

## Alternativas e custos

- Aumentar o espaçamento das fileiras manteria a consulta por célula, com pouca liberdade de desenho.
- Copiar a cena completa por estufa simplificaria a aparência, mas multiplicaria nós, materiais e atualizações.
- Agrupar partes por malha, material e tipo de movimento mantém um modelo comum. Exige recalcular as transformações das partes móveis e cuidar da transparência do vidro em escala.

## Decisão e justificativa

Cada novo módulo guarda X, Z e um giro de zero a três quartos de volta. A posição pertence ao módulo, e o índice identifica a origem na logística. O jogador controla a prévia com a câmera, pode alternar o encaixe de 25 cm e confirma uma unidade de cada vez. A seleção em série mantém a ferramenta aberta.

[Posicionamento](../../game/Lar/Posicionamento.cs) consulta obstáculos da cena, relevo e posição do personagem. [Fazenda](../../game/Lar/Energia.cs) verifica o kit, o limite, as coordenadas, o espaço entre estufas e os materiais de novo ao confirmar. Cada implantação consome quatro tábuas e três pedras. A margem de 5,5 m entre centros em pelo menos um dos eixos deixa espaço para caminhar entre as estufas.

[SetorCultivo](../../game/Lar/SetorCultivo.cs) lê a estufa principal durante a montagem e agrupa sua geometria em MultiMesh. A mesma transformação orienta o corredor, a porta e os pontos de interação. A busca verifica distância antes de projetar os alvos. O limite atual é de 199 módulos extras. A coleta usa esteiras aéreas automáticas e conserva o tempo de viagem de seis segundos. A distribuição de água continua automática.

## Consequências, evidências e revisão

Módulos antigos sem coordenadas aparecem em fileiras de oito, com espaçamento de 5,6 m e a mesma ordem de produção. O campo foi ampliado para oeste. A prévia não entra no save. Ver [persistência](../arquitetura/persistencia.md) e [testes](../arquitetura/performance.md).

Rever o custo de seleção e renderização se o limite crescer. O teste de obstáculos usa a planta do cenário, sem verificar oclusão completa por malhas. Rever os trajetos automáticos quando o jogador puder traçar tubos e esteiras. A edição de uma estufa já confirmada fica fora desta entrega.
