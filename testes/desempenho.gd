extends SceneTree

func _initialize():
    medir.call_deferred()
    vigiar.call_deferred()

# Uma janela coberta por outra não desenha, e a medição ficaria esperando para sempre.
func vigiar():
    while true:
        await create_timer(1,true,false,true).timeout
        if DisplayServer.get_name() != "headless" and not DisplayServer.window_can_draw():
            push_error("A janela ficou coberta. Deixe o jogo visível e repita a medição.")
            quit(1)
            return

func tecla(codigo):
    for estado in [true,false]:
        var evento := InputEventKey.new()
        evento.pressed = estado
        evento.keycode = codigo
        Input.parse_input_event(evento)
        Input.flush_buffered_events()

func medir():
    if DisplayServer.get_name() == "headless":
        push_error("A comparação exige renderização com janela.")
        quit(1)
        return
    root.size = Vector2i(1280,720)
    var pasta = OS.get_cmdline_user_args()[0]
    DirAccess.make_dir_recursive_absolute(pasta)
    var jogo = load("res://Lar/Jogo.tscn").instantiate()
    jogo.get_node("Menu").Pasta = pasta
    root.add_child(jogo)
    for i in 10: await process_frame
    for b in jogo.find_children("*","Button",true,false):
        if b.text == "Explorar fazenda":
            b.pressed.emit()
            break
    for i in 10: await process_frame
    tecla(KEY_TAB)
    var painel = root.get_node_or_null("Desempenho")
    if not painel or paused:
        push_error("Faltou o painel ou o passeio")
        quit(1)
        return
    for vista in [["casa",KEY_7],["mochis",KEY_6],["entrada",KEY_1]]:
        tecla(vista[1])
        for i in 35: await RenderingServer.frame_post_draw
        var amostras: Array[float] = []
        var chamadas := 0.0
        var primitivas := 0.0
        var t = Time.get_ticks_usec()
        for i in 120:
            await RenderingServer.frame_post_draw
            var fim = Time.get_ticks_usec()
            amostras.append((fim-t)/1000.0)
            t = fim
            chamadas += Performance.get_monitor(Performance.RENDER_TOTAL_DRAW_CALLS_IN_FRAME)
            primitivas += Performance.get_monitor(Performance.RENDER_TOTAL_PRIMITIVES_IN_FRAME)
        amostras.sort()
        var media = amostras.reduce(func(a,b):return a+b,0.0)/120
        print("MEDIDA %s %.2f FPS / %.2f ms / P95 %.2f ms / %.0f chamadas / %.0f primitivas / %.1f MiB" % [vista[0],1000/media,media,amostras[113],chamadas/120,primitivas/120,Performance.get_monitor(Performance.RENDER_VIDEO_MEM_USED)/1048576])
        await RenderingServer.frame_post_draw
        root.get_texture().get_image().save_png(pasta.path_join(vista[0]+".png"))
        tecla(KEY_F3)
        for i in 128: await RenderingServer.frame_post_draw
        if not painel.visible or painel.detalhes.text.is_empty():
            push_error("F3 não exibiu as métricas")
            quit(1)
            return
        await RenderingServer.frame_post_draw
        root.get_texture().get_image().save_png(pasta.path_join(vista[0]+"-f3.png"))
        tecla(KEY_F3)
        if painel.visible:
            quit(1)
            return
    var olhar = jogo.get_node_or_null("Casa/Olhar")
    var nova = olhar == null
    if nova: olhar = jogo.get_node("Casa/Exterior/Olhar")
    tecla(KEY_7)
    await process_frame
    jogo.get_node("Casa").set_process(false)
    olhar.get_parent().set_physics_process(false)
    olhar.position = Vector3(-.25,1.59,.35) + (Vector3(-1.8,.035,-4.65) if nova else Vector3.ZERO)
    olhar.rotation_degrees = Vector3(-9,62,0)
    tecla(KEY_TAB)
    for i in 6: await RenderingServer.frame_post_draw
    root.get_texture().get_image().save_png(pasta.path_join("cozinha.png"))
    print("Fim da comparação")
    quit()
