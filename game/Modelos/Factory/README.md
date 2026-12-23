# Factory Kit 3.0

Modelos de Kenney, obtidos no [pacote oficial](https://kenney.nl/assets/factory-kit) sob [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/). [Licença do pacote](License.txt).

| Arquivo de Models/GLB format | Uso na V0.18 |
| --- | --- |
| conveyor-long-sides.glb | Trechos retos e coleta nas fileiras |
| conveyor-stripe-junction-t.glb | Junção sobre o distribuidor |
| machine-window.glb | Corpo do distribuidor |
| box-small.glb | Caixa com broto |
| Textures/colormap.png | Textura original comum aos quatro GLBs |

[Esteiras](../../Lar/Esteiras.cs) ajusta posição, escala e orientação, reutiliza a malha da esteira nas fileiras e acrescenta brotos, suportes, bocais e placas próprios. [SetorCultivo](../../Lar/SetorCultivo.cs) desenha os módulos com primitivas do projeto. Os GLBs e o mapa de cores estão intactos.

## V0.24 · Coleta editável

[Esteiras](../../Lar/Esteiras.cs) instancia a malha de conveyor-long-sides.glb por metro e a de conveyor-stripe-junction-t.glb nos distribuidores. O tom coral dos segmentos isolados é aplicado em tempo de execução. As caixas usam box-small.glb. Os arquivos CC0 de Kenney permanecem intactos.
