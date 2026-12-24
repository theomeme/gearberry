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

func passear():
    await clicar("Outros modos")
    await clicar("Passear pela casa")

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

# Muda a janela e confere quantos pontos o cenário usa em cada lado.
func nitidez(tamanho, escala, motivo):
    root.size = tamanho
    await esperar()
    conferir(is_equal_approx(root.scaling_3d_scale, escala), motivo + ": " + str(root.scaling_3d_scale))
    conferir(root.scaling_3d_mode == (Viewport.SCALING_3D_MODE_BILINEAR if escala == 1 else Viewport.SCALING_3D_MODE_FSR), motivo + " com a ampliação errada")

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
    # Sem escolha do jogador, o cenário usa perto de 1920 x 1080 pontos, e só amplia quando compensa.
    await nitidez(Vector2i(1920, 1080), 1, "Janela de 1920 x 1080")
    await nitidez(Vector2i(2560, 1018), 1, "Janela larga e baixa")
    await nitidez(Vector2i(2560, 1440), .75, "Janela de 2560 x 1440")
    await nitidez(Vector2i(1280, 720), 1, "Volta à janela pequena")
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
    # O quadro de comandos e a tela de outros modos voltam com Esc.
    for nome in ["Comandos","Outros modos"]:
        await clicar(nome)
        conferir(jogo.get_node("Menu").find_children("Comandos","Panel",true,false).size() == (1 if nome == "Comandos" else 0), "Quadro de comandos fora da tela dele")
        await foto(nome.to_lower().replace(" ","-"))
        tecla(KEY_ESCAPE)
        await esperar()
        conferir(paused and botao("Explorar fazenda") != null, "Esc não voltou ao começo depois de "+nome)
    await clicar("Ajustes")
    # Volume geral, ambiente, efeitos, mouse e nitidez.
    var barras = jogo.find_children("*", "HSlider", true, false)
    conferir(barras.size() == 5, "Ajustes: " + str(barras.size()))
    var ambiente = AudioServer.get_bus_index("Ambiente")
    var efeitos = AudioServer.get_bus_index("Efeitos")
    barras[0].grab_focus()
    tecla(KEY_LEFT)
    barras[1].grab_focus()
    for i in 10: tecla(KEY_LEFT)
    barras[2].value = 0
    barras[3].grab_focus()
    tecla(KEY_RIGHT)
    barras[4].grab_focus()
    tecla(KEY_LEFT)
    await esperar()
    conferir(is_equal_approx(root.scaling_3d_scale, 1), "Em 95% a ampliação custaria mais do que poupa")
    for i in 3: tecla(KEY_LEFT)
    await esperar()
    conferir(is_equal_approx(root.scaling_3d_scale, .8), "O ajuste de nitidez não valeu na hora")
    await foto("ajustes")
    tecla(KEY_ESCAPE)
    await esperar()
    conferir(AudioServer.get_bus_volume_db(0) < 0, "O volume deveria ter diminuído")
    conferir(is_equal_approx(AudioServer.get_bus_volume_db(ambiente), linear_to_db(.5)) and not AudioServer.is_bus_mute(ambiente), "O ambiente deveria estar pela metade")
    conferir(AudioServer.is_bus_mute(efeitos), "Efeitos em zero deveriam se calar")
    await passear()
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
    await passear()
    conferir(camera.position.x < 0, "New Game não reiniciou a câmera")
    tecla(KEY_ESCAPE)
    await esperar()
    await clicar("Salvar")
    await clicar("Cancelar")
    await clicar("Voltar ao menu")
    await clicar("Voltar ao menu")
    jogo.free()
    for i in [0, ambiente, efeitos]:
        AudioServer.set_bus_volume_db(i, 0)
        AudioServer.set_bus_mute(i, false)
    await abrir()
    conferir(AudioServer.get_bus_volume_db(0) < 0, "O volume não persistiu")
    conferir(is_equal_approx(AudioServer.get_bus_volume_db(ambiente), linear_to_db(.5)) and AudioServer.is_bus_mute(efeitos), "Os volumes do ambiente e dos efeitos não persistiram")
    await clicar("Ajustes")
    barras = jogo.find_children("*", "HSlider", true, false)
    conferir(barras[3].value == 105, "A sensibilidade não persistiu")
    conferir(barras[4].value == 80, "A nitidez não persistiu")
    await nitidez(Vector2i(2560, 1440), .8, "Escolha do jogador em outra janela")
    await nitidez(Vector2i(1280, 720), .8, "Escolha do jogador na janela pequena")
    # De volta ao valor automático, a janela decide de novo.
    barras[4].grab_focus()
    for i in 4: tecla(KEY_RIGHT)
    await nitidez(Vector2i(2560, 1440), .75, "Volta ao automático")
    await nitidez(Vector2i(1280, 720), 1, "Automático na janela pequena")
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
    await passear()
    tecla(KEY_ESCAPE)
    await esperar()
    await clicar("Sair do jogo")
    for nome in ["partida08.json", "preferencias.cfg"]:
        DirAccess.remove_absolute(pasta.path_join(nome))
    DirAccess.remove_absolute(pasta)
    print("Menus OK. Conferindo saída para o desktop.")
    await clicar("Sair do jogo")
    # O som se cala por um décimo de segundo antes de a janela fechar.
    await esperar(60)
    conferir(false, "O jogo permaneceu aberto após confirmar a saída")
