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

func falhar(motivo):
    push_error(motivo)
    quit(1)

func iniciar():
    var args = OS.get_cmdline_user_args()
    destino = args[0] if args.size() else ProjectSettings.globalize_path("res://../.tools/mochis")
    DirAccess.make_dir_recursive_absolute(destino)
    root.size = Vector2i(1440,810)
    var casa = load("res://Lar/Casa.tscn").instantiate()
    root.add_child(casa)
    var sala = casa.get_node("SalaDosPets")
    var grupo = sala.get_node_or_null("Mochis")
    if not grupo or grupo.get_child_count() != 5:
        return falhar("Faltam Mochis na sala.")
    for cor in ["Branco","Amarelo","Cinza","Azul","Preto"]:
        var pet = grupo.get_node_or_null(cor)
        if not pet or not pet.is_visible_in_tree():
            return falhar("Mochi ausente ou oculto " + cor)
        var caixa = AABB()
        for m in pet.find_children("*", "MeshInstance3D", true, false):
            var limites = pet.global_transform.affine_inverse() * m.global_transform * m.get_aabb()
            caixa = caixa.merge(limites) if caixa.has_volume() else limites
        print(cor, " ", caixa)
        if caixa.size.x < .95 or caixa.size.x > 1.45 or caixa.end.y < .84 or caixa.end.y > 1.21:
            return falhar("Confira a escala de " + cor)
    camera = root.get_camera_3d()
    tocar(KEY_TAB)
    tocar(KEY_2)
    await esperar(8)
    await capturar("sala")
    await andar(KEY_W,8)
    await andar(KEY_LEFT,4)
    tocar(KEY_C)
    await esperar(6)
    await capturar("jogador")
    var vista = Camera3D.new()
    sala.add_child(vista)
    vista.make_current()
    for v in [
        ["branco", Vector3(-1.86,.72,2.22),Vector3(-1.25,.54,.24),36],
        ["azul",Vector3(-2.15,1.43,-.68),Vector3(-3.42,1.09,-2.39),36],
        ["nichos",Vector3(.24,1.57,-1.34),Vector3(3.14,1.57,-1.42),45],
        ["preto",Vector3(1.47,1.66,-1.99),Vector3(3.14,1.58,-2.38),39],
        ["amarelo",Vector3(1.44,.66,2.86),Vector3(1.79,.52,.81),36]
    ]:
        vista.fov = v[3]
        vista.look_at_from_position(sala.to_global(v[1]),sala.to_global(v[2]))
        await esperar(8)
        await capturar(v[0])
    var amarelo = grupo.get_node("Amarelo")
    var inicial = amarelo.position
    tocar(KEY_F)
    vista.look_at_from_position(sala.to_global(Vector3(1.05,.59,3.36)),sala.to_global(Vector3(1.05,.49,.75)))
    await esperar(19)
    await capturar("salto")
    if amarelo.position.distance_to(inicial) < .4:
        return falhar("O Mochi amarelo não acompanhou o novelo.")
    var branco = grupo.get_node("Branco")
    vista.look_at_from_position(sala.to_global(Vector3(-2.78,1.05,3.24)),sala.to_global(Vector3(-2.70,.51,.50)))
    await esperar(66)
    await capturar("comida")
    if branco.position.x > -2.35 or abs(branco.position.z-.24) > .1:
        return falhar("O Mochi branco não chegou à comida.")
    await esperar(46)
    await capturar("agua")
    if abs(branco.position.z-1.05) > .1:
        return falhar("O Mochi branco não chegou à água.")
    casa.queue_free()
    await esperar(3)
    if DisplayServer.get_name() == "headless":
        OS.delay_msec(400)
        await esperar(3)
    print("Mochis OK  ",destino)
    quit()
