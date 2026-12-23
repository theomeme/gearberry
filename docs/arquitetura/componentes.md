# Componentes e bibliotecas

[System Design](system-design.md) · [ADR 001](../adr/001-godot-csharp.md)

## O que roda

| Dependência | Uso no projeto | Fonte local |
| --- | --- | --- |
| Godot 4.8 .NET e API Godot em C# | Nós, cenas, entrada, áudio, interface, câmeras e renderização | [project.godot](../../game/project.godot) |
| Godot.NET.Sdk 4.8.0 e .NET 10 | Compilação do projeto C# para net10.0 | [FazendaPets.csproj](../../game/FazendaPets.csproj) |
| Bibliotecas padrão .NET | System.Collections.Generic e LINQ para a rede, System.Text.Json e System.IO para a partida | [Energia.cs](../../game/Lar/Energia.cs) e [Partida.cs](../../game/Lar/Partida.cs) |
| GDScript do Godot | Painel global F3 e testes que dirigem a cena | [Desempenho.gd](../../game/Desempenho.gd) e [testes](../../testes) |
| Kenney, Quaternius e KayKit | Coleções de modelos locais CC0, com procedência por arquivo | [Inventário de assets](gerenciamento-de-assets.md) |

O projeto do jogo não declara pacotes adicionais via `PackageReference`. O [lançador macOS](../../Jogar.command) usa zsh, dotnet e Godot, além de unzip para versões arquivadas. Python 3 executa o [arquivador](../../versoes/salvar.py). Mermaid serve à documentação.

## Cena principal

```mermaid
flowchart TD
    R[Raiz do Godot] --> A[Desempenho - autoload]
    R --> J[Jogo]
    J --> C[Casa]
    J --> K[Capa - Camera3D]
    J --> M[Menu - CanvasLayer]
    C --> P[Exterior - Passeio]
    P --> W[Carpintaria e fontes]
    P --> EX[Serraria e Pedreira]
    D --> N[Inventario - painel]
    P --> O[Olhar - Camera3D]
    P --> H1[HortaSolar]
    H1 --> T[Terminal]
    H1 --> AL[AlaOeste - MultiMesh]
    H1 --> L[Logistica - esteiras e ramais]
    C --> D[Fazenda - CanvasLayer] --> CT[Central - painel]
    H1 --> B[Celeiro] --> X[Expedicao]
    C --> H[Chale]
    C --> S[SalaDosPets]
    C --> Q[QuintalSolar]
    Q --> V[GradeSolar - Camera3D]
```

Árvore parcial. [Jogo.tscn](../../game/Lar/Jogo.tscn) instancia [Casa.tscn](../../game/Lar/Casa.tscn). [Casa.cs](../../game/Lar/Casa.cs) monta os filhos em execução. Para inspecioná-los, abra a árvore **Remota** com o jogo rodando.

| Componente | Responsabilidade e limite |
| --- | --- |
| [Menu](../../game/Lar/Menu.cs) e [PainelMenu](../../game/Lar/PainelMenu.cs) | Menu, pausa, preferências e partida. O menu continua processando com a árvore pausada. |
| Casa | Coordena entrada, montagem do chalé, porta, atualização dos pets e captura da sessão. |
| [DemoSolar](../../game/Lar/DemoSolar.cs) | Classe C# que liga a interface à Fazenda e atualiza [QuintalSolar](../../game/Lar/QuintalSolar.cs), responsável pela representação da grade. |
| [Central](../../game/Lar/Central.cs) | Regras em C# puro. [PainelTorre](../../game/Lar/PainelTorre.cs) integra comandos e monitor na classe DemoSolar. [Terminal](../../game/Lar/Terminal.cs) exibe as luzes e o estoque. [ADR 008](../adr/008-central-da-torre.md). |
| [Inventario](../../game/Lar/Inventario.cs) | Receitas, saldos, prazos e ciclos em C# puro. [Extracao](../../game/Lar/Extracao.cs) representa os postos do [ADR 011](../adr/011-extracao.md). [Coleta](../../game/Lar/Coleta.cs) identifica alvos no passeio. [PainelInventario](../../game/Lar/PainelInventario.cs) apresenta as ações. [ADR 010](../adr/010-materiais.md). |
| [Logistica](../../game/Lar/Logistica.cs) | Ciclos, seleção de origem e reservas. [Esteiras](../../game/Lar/Esteiras.cs) e [SetorCultivo](../../game/Lar/SetorCultivo.cs) desenham o mundo. [PainelLogistica](../../game/Lar/PainelLogistica.cs) integra a torre. [ADR 009](../adr/009-logistica-modular.md). |
| [Celeiro](../../game/Lar/Celeiro.cs) | Estoque, espera e alternância em C# puro. [Expedicao](../../game/Lar/Expedicao.cs) representa a saída na fachada. [ADR 007](../adr/007-celeiro.md). |
| [Irrigacao](../../game/Lar/Irrigacao.cs) | Simulação em C# da montagem, transporte, reserva e ciclo da estufa. [HortaSolar](../../game/Lar/HortaSolar.cs) desenha o estado no mapa. [ADR 006](../adr/006-irrigacao-no-mapa.md). |
| [Fazenda](../../game/Lar/Energia.cs) | Regras de energia, máquinas, ligações, entregas, créditos e pedidos. Pode ser exercitada fora do Godot. |
| [Passeio](../../game/Lar/Passeio.cs) | Herda de [Jardim](../../game/Lar/Jardim.cs). Controla a câmera de caminhada e os obstáculos de toda a fazenda, incluindo os cômodos. [Campo](../../game/Lar/Campo.cs) constrói o terreno. |
| [SalaDosPets](../../game/Lar/SalaDosPets.cs) | Usa [Rotina](../../game/Lar/Rotina.cs) para o ciclo de alimentação e [Pet](../../game/Lar/Pet.cs) para representar os Mochis. |

**Ponto de atenção.** A classe Casa conhece vários sistemas. Ao mudar uma receita, comece por Fazenda e pelos testes de domínio. Ao mudar a aparência de um tubo, comece por QuintalSolar. Isso mantém as regras testáveis sem abrir uma janela.
