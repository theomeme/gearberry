extends SceneTree
# Percorre o jogo com teclas simuladas. Uso e passos em docs/arquitetura/performance.md
var jogo: Node
var pasta: String
var gravacao: String
var falhas = 0
var n = 0

func _initialize(): iniciar.call_deferred()

func quadros(q):
    for i in q: await process_frame

func tecla(nome, estado):
    var e = InputEventKey.new()
    e.keycode = OS.find_keycode_from_string(nome)
    e.physical_keycode = e.keycode
    e.pressed = estado
    Input.parse_input_event(e)
    Input.flush_buffered_events()

func falhar(motivo):
    falhas += 1
    print("FALHA ", motivo)

func onde():
    var c = root.get_camera_3d()
    return "sem câmera" if c == null else "%s pos=%.2v giro=%.0f" % [c.get_path(), c.global_position, c.global_rotation_degrees.y]

func foto(nome):
    if DisplayServer.get_name() == "headless": return
    await quadros(4)
    await RenderingServer.frame_post_draw
    n += 1
    if root.get_texture().get_image().save_png(pasta.path_join("%02d-%s.png" % [n, nome])) != OK:
        falhar("captura " + nome)

func passo(t):
    var p = t.strip_edges().split(":")
    match p[0]:
        "clicar":
            for b in jogo.find_children("*", "Button", true, false):
                if b.text == p[1] and b.is_visible_in_tree() and not b.disabled:
                    for s in [true, false]:
                        var e = InputEventMouseButton.new()
                        e.button_index = MOUSE_BUTTON_LEFT
                        e.position = b.get_global_rect().get_center()
                        e.pressed = s
                        root.push_input(e, true)
                    await quadros(8)
                    return
            falhar("botão ausente: " + p[1])
        "tecla":
            tecla(p[1], true)
            await quadros(2)
            tecla(p[1], false)
            await quadros(4)
        "andar":
            var antes = root.get_camera_3d().global_position
            if p.size() < 3:
                falhar("use andar:TECLAS:SEGUNDOS[:METROS]")
                return
            for k in p[1].split("+"): tecla(k, true)
            await create_timer(float(p[2])).timeout
            for k in p[1].split("+"): tecla(k, false)
            await quadros(2)
            var d = antes.distance_to(root.get_camera_3d().global_position)
            print("  andou %.2f m" % d)
            if p.size() > 3 and d < float(p[3]): falhar("andou %.2f, esperado >= %s" % [d, p[3]])
        "olhar":
            var antes = root.get_camera_3d().global_rotation
            var m = InputEventMouseMotion.new()
            m.relative = Vector2(float(p[1]), float(p[2]))
            Input.parse_input_event(m)
            Input.flush_buffered_events()
            await quadros(3)
            if DisplayServer.get_name() != "headless" and antes.is_equal_approx(root.get_camera_3d().global_rotation):
                falhar("a câmera não girou")
        "esperar": await create_timer(float(p[1])).timeout
        "camera":
            if root.get_camera_3d() == null or not str(root.get_camera_3d().get_path()).ends_with(p[1]): falhar("câmera não é " + p[1])
        "parado":
            var antes = root.get_camera_3d().global_position
            tecla(p[1], true)
            await create_timer(float(p[2])).timeout
            tecla(p[1], false)
            await quadros(2)
            var d = antes.distance_to(root.get_camera_3d().global_position)
            if d > .1: falhar("deveria estar bloqueado, andou %.2f m" % d)
        "foto": await foto(p[1])
        _: falhar("passo desconhecido: " + t)

func iniciar():
    root.size = Vector2i(1280, 720)
    var a = OS.get_cmdline_user_args()
    if a.size() < 2:
        printerr("Informe a pasta das fotos e o percurso.")
        quit(1)
        return
    pasta = a[0]
    DirAccess.make_dir_recursive_absolute(pasta)
    # A gravação do jogador fica fora do teste.
    gravacao = OS.get_temp_dir().path_join("gearberry-roteiro-" + str(Time.get_ticks_usec()))
    DirAccess.make_dir_recursive_absolute(gravacao)
    jogo = load(ProjectSettings.get_setting("application/run/main_scene")).instantiate()
    jogo.get_node("Menu").Pasta = gravacao
    root.add_child(jogo)
    await quadros(10)
    for t in a[1].split(";"):
        await passo(t)
        print(t.strip_edges(), " -> ", onde())
    Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
    print("RESULTADO ", "OK" if falhas == 0 else "%d falha(s)" % falhas)
    jogo.queue_free()
    await quadros(3)
    if DisplayServer.get_name() == "headless":
        OS.delay_msec(400)
        await quadros(3)
    for arquivo in DirAccess.get_files_at(gravacao): DirAccess.remove_absolute(gravacao.path_join(arquivo))
    DirAccess.remove_absolute(gravacao)
    quit(1 if falhas else 0)
