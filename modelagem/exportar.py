"""Exporta o modelo salvo no Blender, inclusive edições manuais."""
from pathlib import Path
import bpy

pasta = Path(__file__).resolve().parent
fonte = Path(bpy.data.filepath).resolve()
if fonte.parent != pasta or fonte.suffix != ".blend":
    raise RuntimeError("Abra um arquivo .blend salvo em modelagem/ para exportar.")
destino = pasta.parent / "game/Modelos" / f"{fonte.stem}.glb"
destino.parent.mkdir(parents=True, exist_ok=True)
temporario = destino.with_name(f".{destino.stem}.tmp.glb")
resultado = bpy.ops.export_scene.gltf(
    filepath=str(temporario), export_format='GLB', export_yup=True,
    export_apply=True, export_animations=False, export_cameras=False, export_lights=False,
    export_image_format='AUTO', export_tangents=True)
if resultado != {'FINISHED'}:
    raise RuntimeError(f"Falha na exportação de {fonte.name}")
temporario.replace(destino)
print(destino)
