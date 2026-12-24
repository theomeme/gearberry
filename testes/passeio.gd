extends SceneTree

func _initialize():
    testar.call_deferred()

func foto(nome):
    for i in 8:
        await process_frame
    if DisplayServer.get_name() != "headless":
        await RenderingServer.frame_post_draw
        root.get_texture().get_image().save_png("/tmp/gear10-" + nome + ".png")

func tecla(codigo):
    var e = InputEventKey.new()
    e.keycode = codigo
    e.pressed = true
    Input.parse_input_event(e.duplicate())
    await process_frame
    e.pressed = false
    Input.parse_input_event(e.duplicate())
    await process_frame

func testar():
    change_scene_to_file("res://Lar/Jogo.tscn")
    await foto("menu")
    for b in current_scene.find_children("*", "Button", true, false):
        if b.text == "Explorar fazenda":
            b.pressed.emit()
            break
    await foto("legenda")
    if not current_scene.has_node("Casa/Exterior/Olhar"):
        quit(1)
        return
    await tecla(KEY_TAB)
    for i in 4:
        await tecla(KEY_1+i)
        await foto(str(i+1))
    var camera = current_scene.get_node("Casa/Exterior/Olhar")
    for i in 4:
        await tecla(KEY_1+i)
        var inicio = camera.position
        var e = InputEventKey.new()
        e.keycode = KEY_W
        e.physical_keycode = KEY_W
        e.pressed = true
        Input.parse_input_event(e.duplicate())
        await process_frame
        for j in 300:
            camera.get_parent()._physics_process(1.0/60)
        e.pressed = false
        Input.parse_input_event(e.duplicate())
        await process_frame
        var fim = camera.position
        print(i+1, " ", inicio, " -> ", fim)
        # Na última, o caminho entra no lago e termina a nado, com os olhos rente à água.
        var destinos = [Vector3(0,1.48,-4.75), Vector3(-14.6,1.62,-2.49),
            Vector3(15.19,1.62,-1.82), Vector3(14.59,.04,9.68)]
        if fim.distance_to(destinos[i]) > 0.7:
            push_error("Deslocamento ou colisão incorreta na vista " + str(i+1))
            quit(1)
            return
    var antes = camera.rotation
    var mouse = InputEventMouseMotion.new()
    mouse.relative = Vector2(55, 35)
    Input.parse_input_event(mouse)
    await process_frame
    await process_frame
    if DisplayServer.get_name() != "headless" and camera.rotation == antes:
        push_error("Câmera não respondeu ao mouse")
        quit(1)
        return
    await tecla(KEY_ESCAPE)
    await foto("volta")
    quit(0 if paused and current_scene.has_node("Menu") else 1)
