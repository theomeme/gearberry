extends SceneTree

func _initialize():
    iniciar.call_deferred()

func tecla(k, pressionada):
    var evento = InputEventKey.new()
    evento.physical_keycode = k
    evento.keycode = k
    evento.pressed = pressionada
    Input.parse_input_event(evento)
    Input.flush_buffered_events()

func iniciar():
    root.size = Vector2i(1280,720)
    var jogo = load("res://Lar/Jogo.tscn").instantiate()
    jogo.get_node("Menu").Pasta = OS.get_temp_dir().path_join("gear-travessia-"+str(Time.get_ticks_usec()))
    root.add_child(jogo)
    for i in 10: await process_frame
    for b in jogo.find_children("*","Button",true,false):
        if b.text == "Explorar fazenda":
            b.pressed.emit()
            break
    var camera = root.get_camera_3d()
    var antiga = jogo.has_node("Casa/Olhar")
    for i in 45: await RenderingServer.frame_post_draw
    tecla(KEY_W,true)
    for i in 300:
        await RenderingServer.frame_post_draw
        if camera.position.z < 5.15: break
    if antiga:
        tecla(KEY_W,false)
        tecla(KEY_D,true)
        for i in 150:
            await RenderingServer.frame_post_draw
            if camera.position.x >= 3.4: break
        tecla(KEY_D,false)
        tecla(KEY_W,true)
    for i in 150:
        await RenderingServer.frame_post_draw
        if camera.position.z <= 2.4: break
    var tempos = []
    var t = Time.get_ticks_usec()
    var trocou = false
    var chamadas = 0.0
    for i in 300:
        await RenderingServer.frame_post_draw
        var fim = Time.get_ticks_usec()
        tempos.append((fim-t)/1000.0)
        t = fim
        chamadas += Performance.get_monitor(Performance.RENDER_TOTAL_DRAW_CALLS_IN_FRAME)
        trocou = trocou or root.get_camera_3d() != camera
        if (antiga and trocou and root.get_camera_3d().position.z < 1.0) or (not antiga and camera.position.z < -2.65):
            break
    tecla(KEY_W,false)
    tempos.sort()
    var n = tempos.size()
    print("TRAVESSIA quadros=", n, " media=", snapped(tempos.reduce(func(a,b):return a+b)/n,.01), " P95=", tempos[ceili(.95*n)-1], " chamadas=", roundi(chamadas/n), " trocou=",trocou," fim=",root.get_camera_3d().position)
    quit(1 if n==300 or trocou != antiga else 0)
