# Modelos do passeio da V0.10

Os modelos abaixo usam [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/). O jogo carrega as cópias locais.

| Arquivo | Autor e origem | Uso |
| --- | --- | --- |
| Barn.glb | Quaternius, [Barn](https://poly.pizza/m/vSqQNA7ez6) | Celeiro |
| Crops.glb | Quaternius, [Crops](https://poly.pizza/m/Ro6K0Yg7mx) | Canteiros |
| building_windmill_red.glb | Kay Lousberg, [KayKit Medieval Hexagon](https://github.com/KayKit-Game-Assets/KayKit-Medieval-Hexagon-Pack-1.0) | Moinho com pás animadas no Godot |
| building_well_red.glb | Kay Lousberg, mesmo pacote | Poço |
| cloud_big.glb | Kay Lousberg, mesmo pacote | Nuvens |

O glTF do KayKit foi empacotado com o binário e a textura original no GLB. Consulte a [licença do autor](KayKit-LICENSE.txt). As árvores e as pedras vêm do [Nature Kit](NatureKit.md).

Na V0.15, [Passeio](../Lar/Passeio.cs) mantém o poço do KayKit e recua os canteiros Crops para liberar a caminhada junto à cerca. [HortaSolar](../Lar/HortaSolar.cs) acrescenta peças próprias à cena sem alterar os GLBs.

Na V0.16, [Expedicao](../Lar/Expedicao.cs) posiciona peças originais de madeira e uma esteira diante de Barn. O arquivo de Quaternius permanece intacto.

Na V0.17, [Terminal](../Lar/Terminal.cs) adiciona um console original junto à base de building_windmill_red.glb, do KayKit. O GLB permanece intacto.

Na V0.29, [Paisagem](../Lar/Paisagem.cs) repete building_windmill_red.glb nos moinhos distantes e cloud_big.glb nas nuvens levadas pelo vento. Os GLBs permanecem intactos.
