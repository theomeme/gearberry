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
    var janela = casa.get_node_or_null("Varanda/Janela")
    if janela == null:
        return falha("A fachada não recebeu a janela redonda.")
    var centro = Vector3(-1.35, 1.72, -4)
    var caixa = AABB(centro, Vector3.ZERO)
    for malha in janela.find_children("*", "MeshInstance3D", true, false):
        var parte = malha.global_transform * malha.get_aabb()
        if parte.has_point(centro):
            return falha("Uma peça bloqueia a vista pelo centro da janela.")
        caixa = caixa.merge(parte)
    print("Moldura em metros ", caixa)
    if janela.global_position.distance_to(centro) > .01 or abs(caixa.size.x-2.84) > .06 or abs(caixa.size.y-2.84) > .06:
        return falha("Confira o diâmetro e o centro do aro.")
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
        camera.look_at_from_position(vista[1], vista[2])
        for i in 10:
            await process_frame
        await RenderingServer.frame_post_draw
        var imagem = root.get_texture().get_image()
        if imagem.save_png(pasta.path_join(vista[0]+".png")) != OK:
            return falha("Falha ao gravar a vista " + vista[0])
    print("Janela OK  ", pasta)
    quit()
