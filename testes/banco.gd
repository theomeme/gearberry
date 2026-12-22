extends SceneTree

func _initialize():
    verificar.call_deferred()

func falha(motivo):
    push_error(motivo)
    quit(1)

func verificar():
    root.size = Vector2i(1280, 720)
    var casa = load("res://Lar/Casa.tscn").instantiate()
    root.add_child(casa)
    var banco = casa.get_node_or_null("Chale/benchCushion")
    if banco == null or banco.get_child(0).scene_file_path != "res://Modelos/Kenney/benchCushion.glb":
        return falha("A casa não recebeu o banco do Furniture Kit.")
    var caixa = AABB()
    var cores = {}
    for malha in banco.find_children("*", "MeshInstance3D", true, false):
        var limites = casa.get_node("Chale").global_transform.affine_inverse() * malha.global_transform *  malha.get_aabb()
        caixa = caixa.merge(limites) if caixa.has_volume() else limites
        for i in malha.mesh.get_surface_count():
            var material = malha.get_active_material(i)
            if material is BaseMaterial3D:
                cores[material.albedo_color] = true
    print("Banco em metros ", caixa, "  cores ", cores.size())
    if abs(caixa.position.y) > .005 or abs(caixa.get_center().x + 1.35) > .01:
        return falha("Confira o apoio no chão e o alinhamento com o centro da janela.")
    if abs(caixa.size.x-2.31) > .01 or abs(caixa.end.y-.78) > .01 or caixa.end.z > -2.76:
        return falha("Confira a escala e o espaço de circulação.")
    if cores.size() < 2:
        return falha("Confira as cores da madeira e do assento.")
    if DisplayServer.get_name() == "headless":
        quit()
        return
    var args = OS.get_cmdline_user_args()
    var pasta = args[0] if args.size() else ProjectSettings.globalize_path("res://../.tools/banco")
    DirAccess.make_dir_recursive_absolute(pasta)
    for filho in casa.get_children():
        if filho is CanvasLayer:
            filho.hide()
    var camera = Camera3D.new()
    root.add_child(camera)
    camera.make_current()
    for vista in [
        ["banco", Vector3(-.58, 1.22, -.74), Vector3(-1.35,.56,-3.395), 38.0],
        ["frente", Vector3(-1.35, .91, -.81), Vector3(-1.35,.53,-3.395), 38.0],
        ["detalhe", Vector3(-1.1, .85, -1.99), Vector3(-.62,.43,-3.12), 40.0],
        ["bordado", Vector3(-1.62, .99, -2.18), Vector3(-2.075,.79,-3.32), 32.0],
        ["conjunto", Vector3(-.85, 1.61, .16), Vector3(-1.35,1.36,-3.56), 52.0]
    ]:
        camera.fov = vista[3]
        camera.look_at_from_position(casa.get_node("Chale").to_global(vista[1]), casa.get_node("Chale").to_global(vista[2]))
        for i in 10:
            await process_frame
        await RenderingServer.frame_post_draw
        if root.get_texture().get_image().save_png(pasta.path_join(vista[0]+".png")) != OK:
            return falha("Falha ao gravar a vista " + vista[0])
    print("Banco OK  ", pasta)
    quit()
