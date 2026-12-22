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
    var janela = casa.get_node("Chale/Fundos")
    var centro = janela.to_global(Vector3(-1.35, 1.72, 0))
    var pontos = 0
    for x in [-.65, .65]:
        for y in [-.26,.56]:
            var ponto = centro + Vector3(x,y,0)
            for malha in janela.find_children("*", "MeshInstance3D", true, false):
                var parte = malha.global_transform * malha.get_aabb()
                if parte.has_point(ponto):
                    return falha("Janela da varanda obstruída")
            pontos += 1
    if janela.get_child_count() < 10:
        return falha("Faltam as molduras da janela")
    print("Janela com vista livre em ", pontos, " painéis")
    if DisplayServer.get_name() == "headless":
        quit()
        return
    var args = OS.get_cmdline_user_args()
    var pasta = args[0] if args.size() else ProjectSettings.globalize_path("res://../.tools/janela")
    DirAccess.make_dir_recursive_absolute(pasta)
    for filho in casa.get_children():
        if filho is CanvasLayer:
            filho.hide()
    var camera = Camera3D.new()
    root.add_child(camera)
    camera.make_current()
    for vista in [
        ["interior", Vector3(-.62, 1.66, -.49), centro, 53.0],
        ["varanda", Vector3(-1.55, 1.58, -6.3), centro, 77.0],
        ["detalhe", Vector3(-.81, 2.35, -2.86), centro + Vector3(0, 1.23, 0), 42.0]
    ]:
        camera.fov = vista[3]
        camera.look_at_from_position(casa.get_node("Chale").to_global(vista[1]), vista[2])
        for i in 10:
            await process_frame
        await RenderingServer.frame_post_draw
        var imagem = root.get_texture().get_image()
        if imagem.save_png(pasta.path_join(vista[0]+".png")) != OK:
            return falha("Falha ao gravar a vista " + vista[0])
    print("Janela OK  ", pasta)
    quit()
