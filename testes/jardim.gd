extends SceneTree

func _initialize():
    testar.call_deferred()

func foto(nome):
    for i in 8:
        await process_frame
    if DisplayServer.get_name() != "headless":
        await RenderingServer.frame_post_draw
        root.get_texture().get_image().save_png("/tmp/gear09-" + nome + ".png")

func tecla(codigo):
    var e = InputEventKey.new()
    e.keycode = codigo
    e.pressed = true
    Input.parse_input_event(e)
    await process_frame
    e.pressed = false
    Input.parse_input_event(e)
    await process_frame

func testar():
    change_scene_to_file("res://Lar/Jogo.tscn")
    await foto("menu")
    for nome in ["Outros modos", "Jardim de verão"]:
        for b in current_scene.find_children("*", "Button", true, false):
            if b.text == nome and not b.is_queued_for_deletion():
                b.pressed.emit()
                break
        await process_frame
    await foto("legenda")
    if not current_scene.has_node("NatureKit"):
        quit(1)
        return
    await tecla(KEY_TAB)
    await foto("jardim")
    await tecla(KEY_B)
    await foto("sem")
    if current_scene.get_node("NatureKit").visible:
        quit(1)
        return
    await tecla(KEY_B)
    await tecla(KEY_2)
    await foto("pets")
    await tecla(KEY_3)
    await foto("alto")
    await tecla(KEY_ESCAPE)
    await foto("volta")
    quit(0 if paused and current_scene.has_node("Menu") else 1)
