extends SceneTree

var pasta: String
var fotos: String
var jogo: Node

func _initialize():
    iniciar.call_deferred()

func conferir(ok, motivo):
    if not ok:
        push_error(motivo)
        quit(1)

func esperar(quadros = 3):
    for i in quadros:
        await process_frame

func tecla(codigo):
    for estado in [true, false]:
        var evento = InputEventKey.new()
        evento.keycode = codigo
        evento.pressed = estado
        Input.parse_input_event(evento)
        Input.flush_buffered_events()

func botao(texto):
    for b in jogo.find_children("*", "Button", true, false):
        if b.text == texto and b.is_visible_in_tree():
            return b
    conferir(false, "Botão ausente " + texto)
    return null

func clicar(texto):
    var b = botao(texto)
    if not b: return
    clique(b.get_global_rect().get_center())
    await esperar()

func clique(centro):
    for estado in [true, false]:
        var evento = InputEventMouseButton.new()
        evento.button_index = MOUSE_BUTTON_LEFT
        evento.position = centro
        evento.pressed = estado
        root.push_input(evento, true)

func foto(nome):
    if DisplayServer.get_name() == "headless" or fotos.is_empty():
        return
    await RenderingServer.frame_post_draw
    conferir(root.get_texture().get_image().save_png(fotos.path_join(nome + ".png")) == OK, "Captura " + nome)

func abrir():
    jogo = load(ProjectSettings.get_setting("application/run/main_scene")).instantiate()
    jogo.get_node("Menu").Pasta = pasta
    root.add_child(jogo)
    await esperar(8)
    if DisplayServer.get_name() != "headless":
        conferir(Input.mouse_mode == Input.MOUSE_MODE_VISIBLE, "Menu inicial capturou o cursor")

func iniciar():
    root.size = Vector2i(1280, 720)
    var args = OS.get_cmdline_user_args()
    fotos = args[0] if args.size() else ""
    if fotos: DirAccess.make_dir_recursive_absolute(fotos)
    pasta = OS.get_temp_dir().path_join("gearberry-" + str(OS.get_process_id()) + "-" + str(Time.get_ticks_usec()))
    conferir(DirAccess.make_dir_absolute(pasta) == OK, "Pasta temporária")
    await abrir()
    conferir(paused and botao("Continuar").disabled, "Continue deve iniciar desabilitado")
    await foto("inicio")
    if DisplayServer.get_name() != "headless":
        await clicar("Explorar fazenda")
        conferir(Input.mouse_mode == Input.MOUSE_MODE_CAPTURED, "Passeio sem controle da câmera")
        tecla(KEY_B)
        await esperar()
        conferir(Input.mouse_mode == Input.MOUSE_MODE_VISIBLE, "Grade capturou o cursor")
        tecla(KEY_ESCAPE)
        await esperar()
        await clicar("Retomar")
        conferir(Input.mouse_mode == Input.MOUSE_MODE_VISIBLE, "Retomar a grade capturou o cursor")
        tecla(KEY_B)
        await esperar()
        conferir(Input.mouse_mode == Input.MOUSE_MODE_CAPTURED, "Volta ao passeio sem captura")
        tecla(KEY_ESCAPE)
        await esperar()
        await clicar("Voltar ao menu")
        await clicar("Voltar ao menu")
        conferir(paused and Input.mouse_mode == Input.MOUSE_MODE_VISIBLE, "Retorno ao menu capturou o cursor")
    await clicar("Ajustes")
    var barras = jogo.find_children("*", "HSlider", true, false)
    barras[0].grab_focus()
    tecla(KEY_LEFT)
    barras[1].grab_focus()
    tecla(KEY_RIGHT)
    await esperar()
    await foto("ajustes")
    tecla(KEY_ESCAPE)
    await esperar()
    conferir(AudioServer.get_bus_volume_db(0) < 0, "O volume deveria ter diminuído")
    await clicar("Passear pela casa")
    await esperar()
    conferir(not paused, "O passeio não iniciou")
    if DisplayServer.get_name() != "headless":
        clique(Vector2(625, 340))
        conferir(Input.mouse_mode == Input.MOUSE_MODE_CAPTURED, "O clique não capturou o mouse")
        tecla(KEY_ESCAPE)
        await esperar()
        conferir(paused and Input.mouse_mode == Input.MOUSE_MODE_VISIBLE, "Esc não liberou o mouse")
        tecla(KEY_ESCAPE)
        await esperar()
        conferir(not paused and Input.mouse_mode == Input.MOUSE_MODE_CAPTURED, "Esc não retomou a câmera")
    tecla(KEY_2)
    tecla(KEY_C)
    await esperar(250 if DisplayServer.get_name() == "headless" else 12)
    tecla(KEY_E)
    tecla(KEY_F)
    await esperar(4)
    var camera = root.get_camera_3d()
    var posicao = camera.transform
    var novelo = jogo.get_node("Casa/SalaDosPets/Novelo")
    conferir(posicao.origin.x > 2.5 and posicao.origin.y < .8, "Não chegou à sala dos pets")
    await foto("jogo")
    var bola = novelo.transform
    tecla(KEY_ESCAPE)
    await esperar()
    conferir(paused and Input.mouse_mode == Input.MOUSE_MODE_VISIBLE, "Pausa sem cursor")
    await foto("pausa")
    tecla(KEY_1)
    tecla(KEY_E)
    await clicar("Ajustes")
    await clicar("Voltar")
    conferir(paused and camera.transform == posicao and novelo.transform == bola, "O jogo avançou durante a pausa")
    await clicar("Voltar ao menu")
    await foto("confirmar")
    tecla(KEY_ESCAPE)
    await esperar()
    var temporario = pasta.path_join("partida08.json.tmp")
    conferir(DirAccess.make_dir_absolute(temporario) == OK, "Falha ao simular disco indisponível")
    await clicar("Salvar")
    conferir(paused and not FileAccess.file_exists(pasta.path_join("partida08.json")), "Falha de escrita ignorada")
    DirAccess.remove_absolute(temporario)
    await clicar("Salvar")
    await foto("salvo")
    conferir(FileAccess.file_exists(pasta.path_join("partida08.json")), "Save não gravou")
    await clicar("Voltar ao menu")
    conferir(paused and not botao("Continuar").disabled, "Gravação não encontrada")
    await foto("continuar")
    await clicar("Passear pela casa")
    conferir(camera.position.x < 0, "New Game não reiniciou a câmera")
    tecla(KEY_ESCAPE)
    await esperar()
    await clicar("Salvar")
    await clicar("Cancelar")
    await clicar("Voltar ao menu")
    await clicar("Voltar ao menu")
    jogo.free()
    AudioServer.set_bus_volume_db(0, 0)
    await abrir()
    conferir(AudioServer.get_bus_volume_db(0) < 0, "O volume não persistiu")
    await clicar("Ajustes")
    barras = jogo.find_children("*", "HSlider", true, false)
    conferir(barras[1].value == 105, "A sensibilidade não persistiu")
    await clicar("Voltar")
    await clicar("Continuar")
    camera = root.get_camera_3d()
    conferir(camera.transform.is_equal_approx(posicao), "Continue não recuperou a câmera")
    var pausado = false
    var refeicao = false
    for label in jogo.get_node("Casa").find_children("*", "Label", true, false):
        if "Tubo pausado" in label.text: pausado = true
        if "Refeições  1" in label.text: refeicao = true
    if DisplayServer.get_name() == "headless":
        conferir(refeicao, "Continue perdeu a primeira refeição")
    conferir(pausado, "Continue não recuperou o tubo")
    tecla(KEY_ESCAPE)
    await esperar()
    await clicar("Retomar")
    conferir(not paused, "Resume não voltou ao jogo")
    tecla(KEY_ESCAPE)
    await esperar()
    await clicar("Sair do jogo")
    await clicar("Cancelar")
    await clicar("Salvar")
    await clicar("Voltar ao menu")
    var arquivo = FileAccess.open(pasta.path_join("partida08.json"), FileAccess.WRITE)
    arquivo.store_string("{")
    arquivo.close()
    jogo.free()
    await abrir()
    conferir(botao("Continuar").disabled, "Arquivo corrompido liberou Continue")
    await clicar("Passear pela casa")
    tecla(KEY_ESCAPE)
    await esperar()
    await clicar("Sair do jogo")
    for nome in ["partida08.json", "preferencias.cfg"]:
        DirAccess.remove_absolute(pasta.path_join(nome))
    DirAccess.remove_absolute(pasta)
    print("Menus OK. Conferindo saída para o desktop.")
    await clicar("Sair do jogo")
    conferir(false, "O jogo permaneceu aberto após confirmar a saída")
