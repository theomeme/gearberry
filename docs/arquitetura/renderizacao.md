# Renderização e passagem pela porta

[System Design](system-design.md) · [ADR 004](../adr/004-integracao-interior-exterior.md) · [Medições](performance.md)

O [projeto](../../game/project.godot) usa Forward+, Metal no macOS, MSAA 2× e área de referência de 1280 × 720. A câmera da grade e as câmeras em primeira pessoa exibem a mesma sessão.

## Como a porta funciona

```mermaid
stateDiagram-v2
    [*] --> Fazenda
    Fazenda --> VistaInterna: Aproximar da fachada
    VistaInterna --> Fazenda: Recuar
    VistaInterna --> Casa: Cruzar a soleira
    Casa --> Mochis: Passar pelo arco
    Mochis --> Casa: Voltar pelo arco
    Casa --> VistaExterna: Aproximar da saída
    VistaExterna --> Casa: Recuar
    VistaExterna --> Fazenda: Cruzar a soleira
```

1. [PortaDaFazenda](../../game/Lar/PortaDaFazenda.cs) anima as folhas. Enquanto a abertura está visível, [Casa.SepararAmbientes](../../game/Lar/Casa.cs) desloca o exterior 240 unidades em X no mesmo mundo e ajusta as máscaras dos sóis.
2. O `SubViewport` VistaDaPorta produz uma textura de 528 × 738. A câmera auxiliar vê o interior (1) e o exterior (4), excluindo a porta (2). Isso evita incluir a própria textura na imagem. `JanelaDaPorta` ajusta a projeção conforme altura, distância e desvio lateral.
3. `Atravessar` transfere direção e deslocamento lateral para a câmera de destino. Ao fechar, a atualização da textura é desativada. O arco dos Mochis fica no mesmo interior.

**Teste visual.** Chegue de lado, recue antes de atravessar, tente agachado e faça o percurso inverso. Procure saltos de câmera, objetos duplicados e vazamento de luz. O [teste de travessia](../../testes/solar.gd) verifica o percurso e a retomada. Artefatos visuais exigem inspeção com renderização ativa.

## Custo por ambiente

No exterior, [Campo](../../game/Lar/Campo.cs) gera o terreno e a vegetação repetida usa MultiMesh. No interior, [Ambientes](../../game/Lar/Ambientes.cs) e [Oficina](../../game/Lar/Oficina.cs) combinam peças simples com os [modelos importados](gerenciamento-de-assets.md). A V0.13 mantém sombras direcionais, luzes locais sem sombras e SSAO reduzido. A vista da porta acrescenta trabalho de renderização durante a abertura. O custo dessa passagem ainda precisa de medição própria.
