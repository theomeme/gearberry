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
    destino = args[0] if args.size() else ProjectSettings.globalize_path("res://../.tools/cozinha")
    DirAccess.make_dir_recursive_absolute(destino)
    root.size = Vector2i(1280,720)
    var casa = load("res://Lar/Casa.tscn").instantiate()
    root.add_child(casa)
    var bancada = casa.get_node_or_null("Chale/Cozinha")
    if not bancada or not bancada.has_node("kitchenSink") or not bancada.has_node("kitchenFridge") or not bancada.has_node("kitchenStove"):
        push_error("Faltou o modelo da bancada.")
        quit(1)
        return
    var limites = AABB()
    for parte in bancada.find_children("*", "MeshInstance3D", true, false):
        var caixa = casa.get_node("Chale").global_transform.affine_inverse() * parte.global_transform *  parte.get_aabb()
        limites = limites.merge(caixa) if limites.has_volume() else caixa
    print("Limites da cozinha ", limites)
    if abs(limites.position.y) > .01 or limites.end.x > -3.33 or limites.position.z < -3.91 or limites.end.z > .84 or limites.size.z < 4.3 or limites.end.y < 1.5:
        push_error("Confira o apoio, a passagem e a altura da bica.")
        quit(1)
        return
    camera = root.get_camera_3d()
    tocar(KEY_TAB)
    await esperar(10)
    await andar(KEY_W, 28)
    await andar(KEY_A, 6)
    await andar(KEY_LEFT, 13)
    await andar(KEY_DOWN, 2)
    await esperar(6)
    await capturar("jogador")
    await andar(KEY_W, 10)
    await esperar(5)
    await capturar("perto")
    var vista = Camera3D.new()
    root.add_child(vista)
    vista.make_current()
    for v in [
        ["cozinha", Vector3(-.77,1.62,-.46), Vector3(-4,.83,-1.32),40],
        ["pia", Vector3(-2.73,1.91,-.55), Vector3(-4,1.04,-1.34),42],
        ["conjunto", Vector3(-.20,1.43,.49), Vector3(-3.13,1.04,-2.47),54],
        ["frente", Vector3(-.9,1.19,-1.55), Vector3(-4,.82,-1.55),42]
    ]:
        vista.fov = v[3]
        vista.look_at_from_position(casa.get_node("Chale").to_global(v[1]),casa.get_node("Chale").to_global(v[2]))
        await esperar(9)
        await capturar(v[0])
    print("Cozinha OK  ",destino)
    quit()
