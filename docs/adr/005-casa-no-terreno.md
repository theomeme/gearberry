# ADR 005 · Construir a casa no terreno da fazenda

**Status** — Aceito na V0.14. Substitui a passagem por câmera auxiliar do [ADR 004](004-integracao-interior-exterior.md). A rede compartilhada continua em vigor. A vista própria da grade foi substituída pelo [ADR 022](022-vista-aerea.md) na V0.29. A planta foi estendida pelo [ADR 020](020-planta-da-casa.md), com a saída pela varanda. [System Design](../arquitetura/system-design.md)

## Contexto e hipótese

Na V0.13, o jogador percebeu uma mudança de plano na soleira. A fachada e os cômodos tinham escalas diferentes. A vista auxiliar e a transferência de pose podiam causar descontinuidade e aumentar o trabalho de desenho. O objetivo foi cruzar nos dois sentidos sem mudar de câmera, manter a produção e medir o custo.

## Alternativas e decisão

Ajustar a projeção manteria a duplicação de vistas. Carregar outra cena exigiria uma transição e a restauração da pose. Escolhemos reconstruir a estrutura em uma planta contínua, com o custo de realocar construções, recalibrar colisões e exibir os dois ambientes juntos.

[Ambientes](../../game/Lar/Ambientes.cs) monta o chalé, com mobiliário do Furniture Kit, no mesmo espaço da fazenda. [Passeio](../../game/Lar/Passeio.cs) conduz a câmera em primeira pessoa. A grade continua usando sua vista própria. A localização antiga dos cômodos é convertida na [retomada](../arquitetura/persistencia.md).

## Evidências e limites

O [percurso](../../testes/solar.gd) passou pela sala dos Mochis e voltou com a mesma câmera e entregas em andamento. A [comparação](../desempenho-v0.14.md) mostrou menos chamadas de desenho na entrada em movimento. As vistas fixas internas podem desenhar mais geometria. O custo depende da direção do olhar.

**Reavaliar** se houver picos repetidos em redes grandes. Medir primeiro o que fica oculto pelas paredes e considerar oclusão estática antes de dividir o mundo.
