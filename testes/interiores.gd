# Use --fixed-fps 15. A pasta para as capturas vem depois de --.
extends SceneTree

var destino: String
var camera: Camera3D

func _initialize():
    iniciar.call_deferred()

func pressionar(tecla, estado):
    var evento = InputEventKey.new()
    evento.physical_keycode = tecla
    evento.keycode = tecla
    evento.pressed = estado
    Input.parse_input_event(evento)
    Input.flush_buffered_events()

func tocar(tecla):
    pressionar(tecla, true)
    pressionar(tecla, false)

func esperar(quadros):
    for i in quadros:
        await process_frame

func andar(tecla, quadros):
    pressionar(tecla, true)
    await esperar(quadros)
    pressionar(tecla, false)

func capturar(nome):
    if DisplayServer.get_name() == "headless":
        return
    await RenderingServer.frame_post_draw
    var resultado = root.get_texture().get_image().save_png(destino.path_join(nome + ".png"))
    if resultado != OK:
        push_error("Não foi possível salvar " + nome)
        quit(1)

func iniciar():
    var args = OS.get_cmdline_user_args()
    destino = args[0] if args.size() else ProjectSettings.globalize_path("res://../.tools/interiores")
    DirAccess.make_dir_recursive_absolute(destino)
    root.size = Vector2i(1280, 720)
    var casa = load("res://Lar/Casa.tscn").instantiate()
    root.add_child(casa)
    camera = root.get_camera_3d()
    var chale = casa.get_node("Chale")
    tocar(KEY_TAB)
    await esperar(13)
    await capturar("casa")
    tocar(KEY_2)
    await esperar(5)
    await capturar("pets")
    tocar(KEY_F)
    await esperar(6)
    await capturar("brincadeira")
    tocar(KEY_3)
    await esperar(3)
    await capturar("varanda")
    # A varanda olha para o quintal. De costas, a passagem volta para a sala.
    await andar(KEY_S, 17)
    if chale.to_local(camera.global_position).z <= -3.6:
        push_error("A passagem da varanda está bloqueada.")
        quit(1)
        return
    tocar(KEY_1)
    await andar(KEY_RIGHT, 3)
    await andar(KEY_W, 15)
    await andar(KEY_D, 26)
    if chale.to_local(camera.global_position).x <= 4.9:
        push_error("A passagem para a sala dos pets está bloqueada.")
        quit(1)
        return
    tocar(KEY_2)
    await esperar(5)
    await capturar("entrega")
    await esperar(48)
    await capturar("lanche")
    tocar(KEY_C)
    await esperar(36)
    await capturar("agua")
    if camera.position.y > .8:
        push_error("A câmera não abaixou.")
        quit(1)
        return
    tocar(KEY_1)
    await andar(KEY_RIGHT, 3)
    await andar(KEY_W, 7)
    await andar(KEY_D, 34)
    if chale.to_local(camera.global_position).x > 4.4 or chale.to_local(camera.global_position).x < 3.7:
        push_error("A câmera atravessou a parede.")
        quit(1)
        return
    tocar(KEY_2)
    await esperar(32)
    tocar(KEY_E)
    tocar(KEY_TAB)
    await esperar(4)
    await capturar("pausa")
    casa.queue_free()
    await esperar(3)
    if DisplayServer.get_name() == "headless":
        OS.delay_msec(400)
        await esperar(3)
    print("Interiores OK  ", destino)
    quit()
