extends SceneTree

const ORIGEM = Vector2(-1.8,-4.65) # Ambientes.Origem no plano XZ
var pasta: String
var fotos: String
var jogo: Node

func _initialize():
    iniciar.call_deferred()

var falhou = false

func conferir(ok, motivo):
    if not ok:
        falhou = true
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
    var visiveis = []
    for b in jogo.find_children("*", "Button", true, false):
        if not b.is_visible_in_tree(): continue
        if b.text == texto: return b
        visiveis.append(b.text)
    conferir(false, "Botão ausente %s entre %s" % [texto, visiveis])
    return null

func clicar(texto):
    var b = botao(texto)
    if not b: return
    clique(b.get_global_rect().get_center())
    await esperar()

func clique(centro,botao=MOUSE_BUTTON_LEFT):
    for estado in [true, false]:
        var evento = InputEventMouseButton.new()
        evento.button_index = botao
        evento.position = centro
        evento.pressed = estado
        root.push_input(evento, true)

func foto(nome):
    if DisplayServer.get_name() == "headless" or fotos.is_empty():
        return
    await RenderingServer.frame_post_draw
    conferir(root.get_texture().get_image().save_png(fotos.path_join(nome + ".png")) == OK, "Captura " + nome)

# A grade como começo fica na tela de outros modos.
func jogar_demo():
    await clicar("Outros modos")
    await clicar("Jogar demo")

func abrir():
    jogo = load(ProjectSettings.get_setting("application/run/main_scene")).instantiate()
    jogo.get_node("Menu").Pasta = pasta
    root.add_child(jogo)
    await esperar(8)

# A câmera aérea alcança a posição pedida em poucos quadros.
func parada():
    var antes = null
    for i in 120:
        await process_frame
        var agora = root.get_camera_3d().global_transform
        if agora == antes: return
        antes = agora
    conferir(false, "A câmera aérea não parou")

# O ponto precisa estar na tela e fora dos painéis.
func livre(tela):
    if not root.get_visible_rect().has_point(tela): return false
    for painel in jogo.get_node("Casa/Fazenda").get_children():
        if painel is Control and painel.is_visible_in_tree() and painel.mouse_filter == Control.MOUSE_FILTER_STOP and painel.get_global_rect().has_point(tela): return false
    return true

func terreno(i):
    var p = Vector3((i % 10 - 4.5) * 2.05, .05, -25.65 + floor(i / 10.0) * 2.05)
    var c = root.get_camera_3d()
    conferir(c.name == "GradeSolar", "A grade deveria estar ativa")
    await parada()
    var tela = c.unproject_position(p)
    conferir(livre(tela), "Célula sob a interface " + str(i))
    clique(tela)
    await esperar(2)

func ferramenta(nome):
    var b = comando(nome)
    conferir(b is Button and b.is_visible_in_tree() and not b.disabled, "Comando indisponível " + nome)
    if not b: return
    clique(b.get_global_rect().get_center())
    await esperar()

# As miniaturas da barra têm modelos com o mesmo nome dos botões.
func comando(nome):
    for no in jogo.get_node("Casa/Fazenda").find_children(nome, "Control", true, false): return no
    return null

func ligar(origem, destino):
    await terreno(origem)
    tecla(KEY_L)
    await terreno(destino)

# Com um painel na tela, o primeiro Esc fecha só ele.
func salvar(painel = ""):
    if painel:
        var aberto = jogo.get_node("Casa/Fazenda/"+painel)
        conferir(aberto.is_visible_in_tree(), painel + " deveria estar aberto")
        tecla(KEY_ESCAPE)
        await esperar()
        conferir(not paused and not aberto.is_visible_in_tree(), "Esc não fechou " + painel)
    tecla(KEY_ESCAPE)
    await esperar()
    conferir(paused, "Esc não pausou")
    await clicar("Salvar")
    var arquivo = pasta.path_join("partida08.json")
    conferir(FileAccess.file_exists(arquivo), "Falha ao gravar a fazenda")
    var dados = JSON.parse_string(FileAccess.get_file_as_string(arquivo))
    return dados.Solar.Fazenda

func preparar():
    root.size = Vector2i(1280,720)
    var args = OS.get_cmdline_user_args()
    fotos = args[0] if args.size() else ""
    if fotos: DirAccess.make_dir_recursive_absolute(fotos)
    # O número do processo separa a pasta das que um teste interrompido deixou para trás.
    pasta = OS.get_temp_dir().path_join("gearberry-fazenda-%d-%d" % [OS.get_process_id(), Time.get_ticks_usec()])
    DirAccess.make_dir_recursive_absolute(pasta)
    await abrir()
    return args

func terminar(mensagem):
    if not falhou: print(mensagem)
    jogo.queue_free()
    await esperar()
    if DisplayServer.get_name()=="headless":
        OS.delay_msec(400)
        await esperar()
    for arquivo in ["partida08.json","preferencias.cfg"]: DirAccess.remove_absolute(pasta.path_join(arquivo))
    DirAccess.remove_absolute(pasta)
    quit(1 if falhou else 0)

func iniciar():
    var args = await preparar()
    if "hud" in args:
        await testar_hud()
        return
    if "caminho" in args:
        await caminho_da_horta()
        return
    if "aerea" in args:
        await testar_aerea()
        return
    if "textos" in args:
        await testar_textos()
        return
    if "escala" in args:
        await medir_escala()
        return
    if "tubos" in args or "esteiras" in args:
        await testar_coleta(false,true,"esteiras" in args)
        return
    if "coleta" in args or "extracao" in args:
        await testar_coleta("extracao" in args)
        return
    if "pesquisa" in args:
        await testar_pesquisa()
        return
    if "mina" in args:
        await testar_mina()
        return
    if "linha" in args:
        await testar_linha()
        return
    if "torre" in args:
        await testar_torre()
        return
    if "celeiro" in args:
        await testar_celeiro()
        return
    if "horta" in args:
        await testar_horta()
        return
    if "porta" in args:
        await visitar_casa()
        return
    if "agua" in args:
        await testar_agua()
        return
    if "carinho" in args:
        await testar_carinho()
        return
    await foto("menu")
    var fundo = jogo.get_node("Menu").find_child("Fundo", true, false)
    for nome in ["entrada", "feira", "galpao", "mochis", "lago", "campo", "moinho", "entrada"]:
        conferir(nome in fundo.texture.resource_path, "Foto do menu incorreta " + nome)
        if nome != "entrada": await foto("menu-" + nome)
        fundo.get_parent()._process(6.0)
    await jogar_demo()
    await esperar(6)
    await foto("grade")
    await ferramenta("Painel")
    await terreno(11)
    await ferramenta("Bomba")
    await terreno(31)
    await ferramenta("Ligar")
    await terreno(54)
    await esperar(260)
    var f = await salvar()
    conferir(f.Agua >= 6 and f.Etapa == 1, "A bomba não abasteceu o abrigo, água %s e etapa %s" % [f.Agua, f.Etapa])
    conferir(f.Maquinas.size() == 3 and f.Ligacoes.size() == 1, "Montagem inicial incorreta")
    # A V0.8 não gravava a posição da câmera externa.
    var caminho = pasta.path_join("partida08.json")
    var dados = FileAccess.get_file_as_string(caminho)
    var membro = RegEx.new()
    membro.compile(',"Passeio":[{][^}]*[}]')
    var antiga = membro.sub(dados, "")
    conferir(antiga != dados, "Posição externa ausente na gravação")
    var arquivo = FileAccess.open(caminho, FileAccess.WRITE)
    arquivo.store_string(antiga)
    arquivo.close()
    await clicar("Voltar ao menu")
    await clicar("Continuar")
    await esperar()
    tecla(KEY_SPACE)
    await terreno(31)
    await ferramenta("Mover")
    await terreno(41)
    tecla(KEY_4)
    await terreno(23)
    tecla(KEY_5)
    await terreno(26)
    tecla(KEY_3)
    await terreno(18)
    await ligar(41, 23)
    await ferramenta("Priorizar4")
    await ligar(23, 26)
    await ligar(26, 54)
    await terreno(41)
    tecla(KEY_R)
    await foto("ramais")
    var rede = await salvar()
    conferir(rede.Tempo < f.Tempo + 2, "A simulação avançou durante a pausa")
    conferir(rede.Maquinas.size() == 6 and rede.Maquinas[2].Celula == 41, "Não moveu a bomba")
    conferir(rede.Ligacoes.size() == 4 and rede.Ligacoes[1].Prioritaria, "Perdeu tubo ou prioridade")
    await clicar("Voltar ao menu")
    jogo.free()
    await abrir()
    await clicar("Continuar")
    var ritmo = jogo.get_node("Casa/Fazenda/Controles/Ritmo")
    conferir("3×" in ritmo.text, "A gravação pausada perdeu a velocidade escolhida")
    tecla(KEY_SPACE)
    await esperar(115)
    tecla(KEY_B)
    await esperar()
    var olhar = jogo.get_node("Casa/Exterior/Olhar")
    conferir(root.get_camera_3d() == olhar, "Câmera do exterior inativa")
    conferir(jogo.get_node("Casa/QuintalSolar").is_visible_in_tree(), "Grade sumiu no passeio")
    await foto("passeio")
    tecla(KEY_TAB)
    await esperar()
    await foto("maquinas")
    tecla(KEY_TAB)
    var andar = InputEventKey.new()
    andar.physical_keycode = KEY_W
    andar.keycode = KEY_W
    andar.pressed = true
    Input.parse_input_event(andar.duplicate())
    Input.flush_buffered_events()
    for i in 130:
        olhar.get_parent()._physics_process(1.0/60)
    andar.pressed = false
    Input.parse_input_event(andar.duplicate())
    Input.flush_buffered_events()
    await esperar()
    print("Posição diante do abrigo ", olhar.position)
    conferir(olhar.position.z < -13 and olhar.position.z > -14.56, "Não parou diante do abrigo")
    var parada = olhar.position
    var no_campo = await salvar()
    conferir(no_campo.Refeicoes > 0, "Sem entregas no exterior")
    await clicar("Voltar ao menu")
    await clicar("Continuar")
    conferir(root.get_camera_3d() == olhar and olhar.position.is_equal_approx(parada), "Passeio perdido ao recarregar")
    tecla(KEY_3)
    await esperar()
    conferir(root.get_camera_3d().name == "Olhar", "Não abriu a fazenda")
    await foto("celeiro")
    tecla(KEY_6)
    var alimentador = jogo.get_node("Casa/SalaDosPets/Alimentador")
    var servido = false
    for i in 160:
        await esperar(1)
        if not servido and alimentador.get_node("Porção").is_visible_in_tree():
            servido = true
            await foto("mochis")
    conferir(servido, "Nenhuma refeição chegou à tigela")
    tecla(KEY_B)
    await esperar(145)
    var avancada = await salvar()
    conferir(avancada.Refeicoes >= 6 and avancada.Etapa >= 2, "Sem produção durante o passeio")
    await clicar("Retomar")
    await ferramenta("Oficina")
    await terreno(46)
    await ligar(23, 46)
    await ligar(46, 54)
    await esperar(210)
    await terreno(23)
    await foto("rede")
    var fim = await salvar()
    conferir(fim.Brinquedos > 0 and fim.Refeicoes > avancada.Refeicoes, "Distribuição dos brotos falhou")
    await clicar("Retomar")
    if "campanha" in args:
        await campanha()
    else:
        await terreno(23)
        await ferramenta("Desligar7")
        await terreno(46)
        tecla(KEY_DELETE)
        await esperar()
        var depois = await salvar()
        conferir(depois.Maquinas.size() == 6 and depois.Ligacoes.size() == 4, "Remoção deixou tubos órfãos")
        conferir(depois.Creditos >= fim.Creditos + 25, "Não devolveu créditos")
    await clicar("Voltar ao menu")
    jogo.queue_free()
    await esperar()
    if DisplayServer.get_name() == "headless":
        OS.delay_msec(400)
        await esperar()
    if DisplayServer.get_name() == "headless":
        OS.delay_msec(400)
        await esperar()
    DirAccess.remove_absolute(pasta.path_join("partida08.json"))
    DirAccess.remove_absolute(pasta)
    if not falhou:
        print("Fazenda OK com ", fim.Agua, " águas, ", fim.Refeicoes, " rações, ", fim.Brinquedos, " brinquedos")
    quit(1 if falhou else 0)

func aguardar_pedido(nome):
    for tentativa in 160:
        for l in jogo.get_node("Casa/Fazenda/Pedido").find_children("*", "Label", true, false):
            if nome in l.text:
                print("Pedido na tela: ", l.text)
                return
        await esperar(6)
    conferir(false, "Não chegou a " + nome)

func subir(i):
    await terreno(i)
    await ferramenta("Melhorar")

func instalar(atalho, i):
    tecla(atalho)
    await terreno(i)

func campanha():
    await aguardar_pedido("Mesa para dois")
    await terreno(23)
    await ferramenta("Desligar7")
    await terreno(41)
    await ferramenta("Desligar1")
    await instalar(KEY_2, 38)
    await instalar(KEY_4, 37)
    await ligar(38, 37)
    await ligar(37, 46)
    for i in [23, 37, 11, 11, 18]:
        await subir(i)
    await aguardar_pedido("Café reforçado")
    await subir(41)
    await subir(26)
    await aguardar_pedido("Brinquedoteca")
    await instalar(KEY_1, 12)
    for i in [18, 38, 37, 46]:
        await subir(i)
    await aguardar_pedido("Piquenique")
    await subir(23)
    await aguardar_pedido("Banquete")
    await subir(12)
    await subir(26)
    await aguardar_pedido("Feira de brinquedos")
    await subir(38)
    await subir(46)
    await instalar(KEY_4, 48)
    await subir(48)
    await ligar(38, 48)
    await ligar(48, 46)
    await subir(12)
    await instalar(KEY_3, 17)
    await aguardar_pedido("Festa dos Mochis")
    await subir(41)
    await instalar(KEY_4, 32)
    await ligar(41, 32)
    await ligar(32, 26)
    await esperar(130)
    await foto("festa")
    await aguardar_pedido("Festa completa")
    var dados = await salvar()
    conferir(dados.Etapa == 10, "Não completou os dez pedidos")
    print("Campanha OK, ", dados.Tempo, " segundos simulados, ", dados.Maquinas.size(), " máquinas.")

func mover(codigo, destino):
    for estado in [true, false]:
        var e = InputEventKey.new()
        e.physical_keycode = codigo
        e.keycode = codigo
        e.pressed = estado
        Input.parse_input_event(e)
        Input.flush_buffered_events()
        if estado:
            var camera = root.get_camera_3d()
            var anterior = camera.global_position
            for i in 180:
                await process_frame
                conferir(camera.current and anterior.distance_to(camera.global_position) < .65, "Salto durante a caminhada")
                anterior = camera.global_position
                if destino.call(): break
            conferir(destino.call(), "Percurso bloqueado em " + str(root.get_camera_3d().position))
    await esperar(2)

func visitar_casa():
    await clicar("Explorar fazenda")
    var fora = jogo.get_node("Casa/Exterior/Olhar")
    # As miniaturas da barra têm mundo próprio e desenham uma vez. Nenhuma outra vista repete a fazenda.
    for vista in jogo.find_children("*","SubViewport",true,false):
        conferir(vista.own_world_3d and vista.render_target_update_mode != SubViewport.UPDATE_ALWAYS, "Vista auxiliar ainda presente")
    tecla(KEY_B)
    await esperar()
    await ferramenta("Painel")
    await terreno(11)
    await ferramenta("Bomba")
    await terreno(31)
    await ferramenta("Ligar")
    await terreno(54)
    tecla(KEY_B)
    await esperar()
    await mover(KEY_W, func(): return fora.position.z <= 5.15)
    await mover(KEY_W, func(): return fora.position.z <= 2.6)
    await foto("fachada")
    await mover(KEY_W, func(): return fora.position.z <= .85)
    await esperar(6)
    await foto("abrindo")
    await mover(KEY_W, func(): return fora.position.z <= -.69)
    conferir(abs(fora.position.y - 1.55) < .01, "Altura mudou na soleira")
    var soleira = fora.global_position
    await salvar()
    await clicar("Retomar")
    conferir(fora.global_position.distance_to(soleira) < .01, "Salto ao retomar na porta")
    await mover(KEY_W, func(): return fora.position.z <= -1.5)
    conferir(fora.current and abs(fora.position.x) < .1, "Descontinuidade na entrada")
    await foto("entrada")
    await mover(KEY_W, func(): return fora.position.z <= -4.56)
    await mover(KEY_RIGHT, func(): return fora.rotation_degrees.y <= -89)
    await foto("arco")
    await mover(KEY_W, func(): return fora.position.x >= 4.45)
    await foto("visita")
    var posicao = fora.global_position
    var antes = await salvar()
    await clicar("Voltar ao menu")
    await clicar("Continuar")
    conferir(fora.current and fora.global_position.distance_to(posicao) < .01, "Não retomou a sala dos Mochis")
    await mover(KEY_S, func(): return fora.position.x <= .08)
    await mover(KEY_RIGHT, func(): return abs(fora.rotation_degrees.y) >= 178)
    await foto("saida")
    await mover(KEY_W, func(): return fora.position.z >= -2.1)
    await esperar(6)
    await foto("saindo")
    await mover(KEY_W, func(): return fora.position.z > .25)
    await foto("volta")
    conferir(fora.current and abs(fora.position.x)<.75, "Não voltou à soleira")
    await mover(KEY_W, func(): return fora.position.z > 2)
    await esperar(85)
    var depois = await salvar()
    conferir(depois.Agua > antes.Agua and depois.Maquinas.size()==3 and depois.Ligacoes.size()==1, "Produção interrompida")
    await clicar("Voltar ao menu")
    jogo.queue_free()
    await esperar()
    if DisplayServer.get_name() == "headless":
        OS.delay_msec(400)
        await esperar()
    if DisplayServer.get_name() == "headless":
        OS.delay_msec(400)
        await esperar()
    DirAccess.remove_absolute(pasta.path_join("partida08.json"))
    DirAccess.remove_absolute(pasta)
    if not falhou: print("Porta OK. Fazenda, casa, Mochis, casa, fazenda. Água: ", antes.Agua, " -> ", depois.Agua)
    quit(1 if falhou else 0)

# Com --fixed-fps 20. As fotos não participam das verificações da simulação.
func testar_horta():
    await clicar("Explorar fazenda")
    var camera = jogo.get_node("Casa/Exterior/Olhar")
    var horta = jogo.get_node("Casa/Exterior/HortaSolar")
    var gotas = horta.get_node("Cultivo/Aspersores/Gotas")
    var coletor = horta.get_node("Cultivo/Coletor")
    tecla(KEY_E)
    await esperar()
    conferir(not horta.get_node("Bomba").visible, "Instalação à distância")
    tecla(KEY_0)
    tecla(KEY_E)
    conferir(not coletor.visible, "Cultivo instalado sem poço")
    tecla(KEY_9)
    await esperar(4)
    await foto("poco")
    for i in 3:
        tecla(KEY_E)
        await esperar(3)
    await conectar_principal()
    conferir(horta.get_node("Bomba").visible and horta.get_node("PainelSolar").visible and horta.get_node("Adutora").visible, "Poço incompleto")
    await foto("ligado")
    tecla(KEY_1)
    await esperar(95)
    conferir(horta.get_node("Adutora/Agua").is_visible_in_tree(), "Água ausente no tubo")
    await foto("adutora")
    tecla(KEY_0)
    tecla(KEY_E)
    tecla(KEY_E)
    await esperar(4)
    conferir(coletor.visible, "Coletor ausente")
    for i in 180:
        if gotas.is_visible_in_tree(): break
        await process_frame
    conferir(gotas.is_visible_in_tree(), "Sem irrigação")
    await esperar(8)
    await foto("irrigacao")
    await mover(KEY_W, func(): return camera.position.z <= 4.28)
    await foto("dentro")
    tecla(KEY_0)
    await esperar(92)
    await foto("cultivo")
    for i in 100:
        if coletor.position.z > -.5: break
        await process_frame
    conferir(coletor.position.z > -.5, "Coletor não se moveu")
    await foto("coletor")
    await esperar(33)
    tecla(KEY_SPACE)
    var antes = await salvar()
    conferir(antes.Horta.Colheitas == 1 and antes.Creditos == 46 and antes.Maquinas.size() == 1, "Primeiro lote ou saldo incorreto")
    await clicar("Voltar ao menu")
    await clicar("Continuar")
    await esperar(20)
    var depois = await salvar()
    conferir(antes.Horta == depois.Horta, "Pausa ou gravação perdeu a irrigação")
    await clicar("Retomar")
    await ligar_esteira()
    tecla(KEY_SPACE)
    tecla(KEY_Q)
    tecla(KEY_R)
    tecla(KEY_B)
    await esperar(100)
    tecla(KEY_B)
    tecla(KEY_0)
    await esperar()
    var armazenada = await salvar()
    conferir(armazenada.Celeiro.Estoque + armazenada.Linha.EmTransito.size() == 1 and armazenada.Horta.EnviarRede and armazenada.Horta.Colheitas == 2, "Perda de broto sem destino na grade")
    await clicar("Retomar")
    tecla(KEY_Q)
    tecla(KEY_6)
    await esperar(95)
    var fim = await salvar()
    conferir(fim.Horta.Colheitas >= 3 and fim.Creditos == 45 + fim.Horta.Colheitas - fim.Horta.Enviados, "Colheita interrompida na casa")
    jogo.queue_free()
    await esperar()
    if DisplayServer.get_name() == "headless":
        OS.delay_msec(400)
        await esperar()
    DirAccess.remove_absolute(pasta.path_join("partida08.json"))
    DirAccess.remove_absolute(pasta)
    if not falhou: print("Horta OK. Lotes ", fim.Horta.Colheitas, " • créditos ", fim.Creditos)
    quit(1 if falhou else 0)

# O ramal traçado de dentro da casa leva a água do poço até os Mochis. Com --fixed-fps 20.
func testar_carinho():
    await clicar("Explorar fazenda")
    tecla(KEY_SPACE)
    var exterior = jogo.get_node("Casa/Exterior")
    var sala = jogo.get_node("Casa/SalaDosPets")
    var cartao = jogo.get_node("Casa/Fazenda/HudPasseio/Interacao")
    var coracoes = sala.find_children("Coracao*", "Sprite3D", true, false)
    conferir(coracoes.size() == 3, "Corações ausentes")
    exterior.Visitar(Vector2(6.3, -5.9) - ORIGEM, 8, -14)
    await esperar(4)
    var antes = await salvar()
    await clicar("Retomar")
    for cor in ["Amarelo", "Azul", "Preto", "Branco", "Cinza"]:
        var mochi = sala.get_node("Mochis/" + cor)
        var p = mochi.global_position
        var recuo = (Vector3(5.6, p.y, -4.4) - p).normalized() * 1.7
        exterior.Visitar(Vector2(p.x + recuo.x, p.z + recuo.z) - ORIGEM, rad_to_deg(atan2(recuo.x, recuo.z)), rad_to_deg(atan2(p.y - 1.035, 1.7)))
        await esperar(4)
        conferir(cartao.visible and cartao.get_node("Nome").text == "Mochi " + cor.to_lower() and cartao.get_node("Acao").text == "Fazer carinho", "Cartão do Mochi " + cor)
        # Com o tempo parado, a pose de descanso não muda.
        var pose = mochi.transform
        tecla(KEY_E)
        await esperar(10)
        conferir(coracoes.any(func(c): return c.visible) and not mochi.transform.is_equal_approx(pose), "Sem reação " + cor)
        await foto("carinho-" + cor.to_lower())
        await esperar(40)
        conferir(not coracoes.any(func(c): return c.visible) and mochi.transform.is_equal_approx(pose), "Reação não terminou " + cor)
    var depois = await salvar()
    conferir(depois == antes, "O carinho mudou a partida")
    if not falhou: print("Carinho OK nos cinco Mochis, sem mudar a partida")
    jogo.queue_free()
    await esperar()
    OS.delay_msec(400)
    await esperar()
    DirAccess.remove_absolute(pasta.path_join("partida08.json"))
    DirAccess.remove_absolute(pasta)
    quit(1 if falhou else 0)

func testar_agua():
    await clicar("Explorar fazenda")
    var exterior = jogo.get_node("Casa/Exterior")
    var olhar = exterior.get_node("Olhar")
    var alimentador = jogo.get_node("Casa/SalaDosPets/Alimentador")
    var tigela = alimentador.get_node("Água")
    var fio = alimentador.get_node("Fio")
    var amarelo = jogo.get_node("Casa/SalaDosPets/Mochis/Amarelo")
    var cartao = jogo.get_node("Casa/Fazenda/HudPasseio/Interacao")
    tecla(KEY_9)
    await esperar(4)
    for i in 3:
        tecla(KEY_E)
        await esperar(3)
    # De frente para a tigela, a menos de dois metros.
    exterior.Visitar(Vector2(6.3, -5.9) - ORIGEM, 8, -14)
    await esperar(4)
    conferir(cartao.visible and cartao.get_node("Nome").text == "Água dos Mochis" and cartao.get_node("Acao").text == "Ligar ao poço", "Cartão da tigela")
    conferir(not tigela.visible and not fio.visible, "Tigela cheia sem tubo")
    await foto("agua-sem-tubo")
    var lugar = olhar.global_transform
    tecla(KEY_E)
    await parada()
    conferir(jogo.get_node("Casa/Fazenda/Tubulacao/Mapa").is_visible_in_tree(), "E não abriu a rede de água")
    await foto("agua-camada")
    clique(ponto_rede(5, 4))
    clique(ponto_rede(8, 0))
    await esperar(2)
    await foto("agua-ligada")
    tecla(KEY_P)
    await esperar(4)
    conferir(olhar.current and olhar.global_transform == lugar and fio.visible, "Não voltou para a frente da tigela")
    conferir(cartao.get_node("Acao").text == "Ver a tubulação", "Cartão depois da ligação")
    var casa = amarelo.position
    var espera = 0
    while not tigela.visible and espera < 200:
        espera += 1
        await process_frame
    # O tubo leva 8 s. A partida gasta mais um pouco no traçado.
    conferir(espera > 100 and espera < 170, "Tempo da água até a tigela " + str(espera))
    await esperar(8)
    await foto("agua-tigela")
    var perto = 0
    while Vector2(amarelo.position.x + 2.84, amarelo.position.z - 1.7).length() > .05 and perto < 260:
        perto += 1
        await process_frame
    conferir(perto > 40 and perto < 200, "Amarelo não foi beber " + str(perto))
    await foto("agua-bebendo")
    tecla(KEY_SPACE)
    await esperar(2)
    var pose = amarelo.transform
    var antes = await salvar()
    conferir(antes.Bebedouro.Goles == 0 and antes.Bebedouro.Agua >= 1, "Tigela gravada antes do gole")
    await clicar("Voltar ao menu")
    await clicar("Continuar")
    await esperar(3)
    conferir(amarelo.position.distance_to(pose.origin) < .02 and tigela.visible, "A visita recomeçou ao abrir a partida")
    tecla(KEY_SPACE)
    await esperar(140)
    var depois = await salvar()
    conferir(depois.Bebedouro.Goles == 1 and amarelo.position.distance_to(casa) < .05, "Amarelo não voltou para o tapete")
    await clicar("Retomar")
    # Sem o ramal, o que sobrou na tigela acaba e ninguém mais sai do lugar.
    await abrir_rede(KEY_P)
    clique(ponto_rede(8, 0), MOUSE_BUTTON_RIGHT)
    var ligada = fio.visible
    await esperar(2)
    tecla(KEY_P)
    await esperar(3)
    conferir(ligada and not fio.visible and cartao.get_node("Acao").text == "Ligar ao poço", "Ramal removido")
    tecla(KEY_R)
    await esperar(560)
    var seca = await salvar()
    conferir(seca.Bebedouro.Agua == 0 and seca.Bebedouro.Transporte == 0 and seca.Bebedouro.Goles >= 2 and not tigela.visible, "Tigela sem reposição")
    jogo.queue_free()
    await esperar()
    if DisplayServer.get_name() == "headless":
        OS.delay_msec(400)
        await esperar()
    DirAccess.remove_absolute(pasta.path_join("partida08.json"))
    DirAccess.remove_absolute(pasta)
    if not falhou: print("Água OK. Goles ", seca.Bebedouro.Goles, " • primeira porção em ", espera / 20.0, " s")
    quit(1 if falhou else 0)

func caminho_da_horta():
    await clicar("Explorar fazenda")
    var camera = root.get_camera_3d()
    await mover(KEY_W, func(): return camera.position.z <= 5.26)
    await mover(KEY_D, func(): return camera.position.x >= 4.1)
    for i in 3:
        tecla(KEY_E)
        await esperar()
    await conectar_principal()
    await mover(KEY_A, func(): return camera.position.x <= -15.82)
    for i in 2:
        tecla(KEY_E)
        await esperar()
    await mover(KEY_W, func(): return camera.position.z < 3)
    await esperar(265)
    var dados = await salvar()
    conferir(dados.Horta.Colheitas >= 1 and dados.Creditos > 45, "Percurso não entregou a primeira colheita")
    jogo.queue_free()
    await esperar()
    if DisplayServer.get_name() == "headless":
        OS.delay_msec(400)
        await esperar()
    DirAccess.remove_absolute(pasta.path_join("partida08.json"))
    DirAccess.remove_absolute(pasta)
    if not falhou: print("Percurso a pé OK. Colheitas ", dados.Horta.Colheitas)
    quit(1 if falhou else 0)

func testar_celeiro():
    await clicar("Explorar fazenda")
    tecla(KEY_9)
    for i in 3: tecla(KEY_E)
    await conectar_principal()
    tecla(KEY_0)
    for i in 2: tecla(KEY_E)
    await ligar_esteira()
    tecla(KEY_Q)
    tecla(KEY_R)
    tecla(KEY_3)
    tecla(KEY_E)
    await esperar(6)
    await foto("vazio")
    tecla(KEY_B)
    await esperar()
    await ferramenta("Painel")
    await terreno(11)
    await ferramenta("Bomba")
    await terreno(31)
    await ferramenta("Ligar")
    await terreno(54)
    await esperar(200)
    await foto("grade-celeiro")
    tecla(KEY_5)
    await terreno(26)
    await ligar(26, 54)
    tecla(KEY_B)
    tecla(KEY_3)
    await esperar(1050)
    await foto("estoque")
    var f = await salvar()
    conferir(f.Celeiro.Estoque == 12 and not f.Celeiro.Automatico and f.Linha.EmTransito.size()>=3 and f.Horta.Enviados==12+f.Linha.EmTransito.size(), "Estoque ou fila")
    await clicar("Voltar ao menu")
    await clicar("Continuar")
    await esperar()
    var cais = jogo.get_node("Casa/Exterior/HortaSolar/Celeiro/Expedicao")
    conferir(cais.get_node("Caixote").is_visible_in_tree(), "Caixote ausente")
    tecla(KEY_E)
    await esperar(10)
    conferir(cais.get_node("Caixote").visible, "Estoque desapareceu durante o envio")
    await foto("envio")
    await esperar(910)
    tecla(KEY_B)
    await esperar()
    tecla(KEY_6)
    await terreno(28)
    await ligar(28, 54)
    tecla(KEY_B)
    tecla(KEY_3)
    await esperar(820)
    await foto("entregas")
    var fim = await salvar()
    var c = fim.Celeiro
    conferir(fim.Refeicoes > 6 and fim.Brinquedos > 0, "Faltou ração ou brinquedo no abrigo")
    conferir(c.ParaOficina + c.ParaCozinha + c.Estoque + fim.Linha.EmTransito.size() == fim.Horta.Enviados, "Balanço incorreto")
    print("Celeiro ", c, " • rações ", fim.Refeicoes, " • brinquedos ", fim.Brinquedos)
    jogo.queue_free()
    await esperar()
    if DisplayServer.get_name() == "headless":
        OS.delay_msec(400)
        await esperar()
    DirAccess.remove_absolute(pasta.path_join("partida08.json"))
    DirAccess.remove_absolute(pasta)
    quit(1 if falhou else 0)

func testar_hud():
    await clicar("Explorar fazenda")
    var camada=jogo.get_node("Casa/Fazenda")
    var hud=camada.get_node("HudPasseio")
    var cartao=hud.get_node("Interacao")
    var acao=cartao.get_node("Acao")
    var nome=cartao.get_node("Nome")
    var cam=root.get_camera_3d()
    await esperar()
    conferir(hud.is_visible_in_tree() and not cartao.visible, "Alvo fora do alcance")
    await foto("inicio")
    await mover(KEY_A, func(): return cam.position.x < -3.06)
    await mover(KEY_RIGHT, func(): return cam.rotation.y < -.58)
    conferir(cartao.visible and nome.text=="Rocha","Mira entre rocha e bancada")
    await mover(KEY_LEFT, func(): return cam.rotation.y > .6)
    conferir(cartao.visible and nome.text=="Bancada","Mudança de alvo sem deslocamento")
    tecla(KEY_E)
    await esperar()
    conferir(camada.get_node("Inventario").visible,"E não corresponde ao alvo selecionado")
    tecla(KEY_I)
    tecla(KEY_9)
    await esperar()
    conferir(cartao.visible and nome.text=="Poço de água" and acao.text=="Instalar bomba","Foco no poço")
    await foto("poco")
    tecla(KEY_SPACE)
    await mover(KEY_LEFT, func(): return cam.rotation.y > 1.9)
    conferir(not cartao.visible,"Poço atrás da câmera")
    tecla(KEY_E)
    await esperar()
    await foto("costas")
    tecla(KEY_9)
    await esperar()
    conferir(acao.text=="Instalar bomba","E de costas alterou o poço")
    tecla(KEY_SPACE)
    for texto in ["Montar painel solar","Ativar bomba","Desligar bomba"]:
        tecla(KEY_E)
        await esperar()
        conferir(acao.text==texto,"Etapa não atualizou para "+texto)
    await conectar_principal()
    tecla(KEY_0)
    for i in 2: tecla(KEY_E)
    await esperar(240)
    await foto("estufa")
    conferir(acao.text=="Pausar todo o cultivo","Comando da estufa")
    tecla(KEY_3)
    await esperar()
    await foto("celeiro")
    conferir(cartao.visible and nome.text=="Celeiro","Alvo do celeiro")
    tecla(KEY_T)
    await esperar()
    await foto("torre")
    tecla(KEY_E)
    await esperar()
    conferir(not hud.is_visible_in_tree() and camada.get_node("Central").visible,"HUD sobre torre")
    tecla(KEY_E)
    tecla(KEY_H)
    await esperar()
    await foto("bancada")
    conferir(nome.text=="Bancada" and cartao.visible,"Bancada sem foco")
    tecla(KEY_I)
    await esperar()
    conferir(not hud.visible,"HUD sobre inventário")
    conferir(comando("ConstruirBancada").text=="Faltam 4 madeiras","O botão desligado não diz o que falta")
    # Esc fecha o que está por cima. Só depois abre a pausa.
    tecla(KEY_ESCAPE)
    await esperar()
    conferir(not paused and hud.visible and not camada.get_node("Inventario").visible,"Esc não fechou o inventário")
    tecla(KEY_G)
    await esperar()
    tecla(KEY_ESCAPE)
    await esperar()
    conferir(not paused and hud.visible and not camada.get_node("Central").visible,"Esc não fechou a central")
    tecla(KEY_F1)
    await esperar()
    var quadro=camada.get_node("Comandos")
    var antes=cam.position
    conferir(quadro.is_visible_in_tree() and not hud.visible,"F1 não abriu os comandos")
    await foto("comandos")
    tecla(KEY_B)
    tecla(KEY_I)
    await mover(KEY_W, func(): return Engine.get_process_frames()%20==0)
    conferir(quadro.visible and cam.position==antes and cam==root.get_camera_3d() and not camada.get_node("Inventario").visible,"Teclas atravessaram o quadro de comandos")
    tecla(KEY_ESCAPE)
    await esperar()
    conferir(not paused and hud.visible and not quadro.visible,"Esc não fechou os comandos")
    tecla(KEY_B)
    await esperar()
    conferir(not hud.visible and camada.get_node("Controles").visible,"HUD sobre grade")
    tecla(KEY_F1)
    await esperar()
    conferir(quadro.is_visible_in_tree(),"F1 não abriu sobre a grade")
    tecla(KEY_F1)
    await esperar()
    conferir(not quadro.visible and camada.get_node("Controles").visible,"F1 não voltou à grade")
    tecla(KEY_B)
    await esperar()
    tecla(KEY_TAB)
    await esperar()
    conferir(not hud.is_visible_in_tree(),"Tab não ocultou")
    tecla(KEY_TAB)
    await esperar()
    conferir(hud.is_visible_in_tree(),"Tab não restaurou")
    if not falhou: print("HUD OK, direção, alcance, pausa, ações e troca de telas")
    jogo.queue_free()
    await esperar()
    if DisplayServer.get_name()=="headless":
        OS.delay_msec(400)
        await esperar()
    DirAccess.remove_absolute(pasta)
    quit(1 if falhou else 0)

func testar_torre():
    await clicar("Explorar fazenda")
    var interface = jogo.get_node("Casa/Fazenda")
    var painel = interface.get_node("Central")
    var dica = interface.get_node("HudPasseio/Aviso").get_child(0)
    tecla(KEY_0)
    tecla(KEY_E)
    await esperar()
    conferir("Falta ligar o poço" in dica.text, "E não explicou a falta de água")
    await foto("orientacao")
    tecla(KEY_9)
    for i in 3: tecla(KEY_E)
    await conectar_principal()
    tecla(KEY_0)
    for i in 2: tecla(KEY_E)
    await ligar_esteira()
    tecla(KEY_B)
    await esperar()
    await ferramenta("Painel")
    await terreno(11)
    await ferramenta("Bomba")
    await terreno(31)
    tecla(KEY_B)
    tecla(KEY_T)
    await esperar(4)
    await foto("moinho")
    tecla(KEY_E)
    await esperar()
    conferir(painel.is_visible_in_tree(), "Central não abriu")
    if DisplayServer.get_name() != "headless":
        conferir(Input.mouse_mode == Input.MOUSE_MODE_VISIBLE, "Cursor preso na torre")
    await ferramenta("Prioridade2")
    await ferramenta("Regra0")
    await ferramenta("Regra1")
    await ferramenta("Regra2")
    await ferramenta("MetaTorre")
    await ferramenta("LimiteTorre")
    await ferramenta("RotaTorre")
    tecla(KEY_R)
    await esperar(140)
    await foto("central")
    await ferramenta("MaquinasTorre")
    await foto("monitor")
    await ferramenta("MaquinasTorre")
    var f = await salvar("Central")
    conferir(f.Central.Preferencia == 2 and f.Central.Meta == 1 and f.Central.Reserva == 35, "Ajustes da central")
    conferir(f.Central.VenderExcedente and f.Central.GarantirRacoes and f.Central.PouparEnergia and f.Celeiro.Estoque + f.Linha.EmTransito.size() > 0, "Regras ou rota inativas")
    await clicar("Voltar ao menu")
    await clicar("Continuar")
    await esperar()
    conferir(not painel.visible, "Painel travado ao retomar")
    tecla(KEY_E)
    await esperar()
    conferir(painel.visible and painel.get_node("Regra1").button_pressed, "Perdeu regra ou posição")
    await ferramenta("FecharTorre")
    conferir(not painel.visible, "Fechar não funcionou")
    if DisplayServer.get_name() != "headless":
        conferir(Input.mouse_mode == Input.MOUSE_MODE_CAPTURED, "Mouse não retornou ao passeio")
    tecla(KEY_E)
    tecla(KEY_E)
    tecla(KEY_3)
    await esperar(950)
    tecla(KEY_T)
    tecla(KEY_E)
    await esperar()
    await foto("excedente")
    var fim = await salvar("Central")
    conferir(fim.Celeiro.Estoque == 12 and fim.Central.Vendidos > 0 and fim.Creditos == f.Creditos + fim.Central.Vendidos, "Venda de excedentes")
    if not falhou: print("Torre OK ", fim.Central)
    jogo.queue_free()
    await esperar()
    if DisplayServer.get_name() == "headless":
        OS.delay_msec(400)
        await esperar()
    DirAccess.remove_absolute(pasta.path_join("partida08.json"))
    DirAccess.remove_absolute(pasta)
    quit(1 if falhou else 0)

func celula(i):
    return root.get_camera_3d().unproject_position(Vector3((i % 10 - 4.5) * 2.05, .05, -25.65 + floor(i / 10.0) * 2.05))

func apontar(p,relativo=Vector2.ZERO,botoes=0):
    var e=InputEventMouseMotion.new()
    e.position=p
    e.relative=relativo
    e.button_mask=botoes
    root.push_input(e,true)

func rolar(p,para,vezes):
    for i in vezes:
        var e=InputEventMouseButton.new()
        e.button_index=para
        e.position=p
        e.pressed=true
        root.push_input(e,true)
    await parada()

func cobertura():
    var total=0
    var coberto=0
    for x in range(5,1280,10):
        for y in range(5,720,10):
            total+=1
            if not livre(Vector2(x,y)): coberto+=1
    return float(coberto)/total

func grade_livre(situacao):
    for i in 70: conferir(livre(celula(i)),"Célula %d coberta com %s" % [i,situacao])

func enquadrada(cantos):
    return celula(0).distance_to(cantos[0])<1 and celula(69).distance_to(cantos[1])<1

# Uma câmera para a grade, as redes e as obras: enquadramento, giro, zoom, arrasto e retorno.
func testar_aerea():
    await jogar_demo()
    await parada()
    grade_livre("a grade aberta")
    var vazia=cobertura()
    var inicio=[celula(0),celula(69)]
    # A cada quarto de volta, a grade continua inteira e o clique cai na célula apontada.
    for i in 4:
        tecla(KEY_E)
        await parada()
        grade_livre("a câmera girada")
        if i==0: await ferramenta("Painel")
        else:
            await terreno([12,37,51][i-1])
            await ferramenta("Mover")
        await terreno([12,37,51,28][i])
    var f=await salvar()
    conferir(f.Maquinas.size()==2 and f.Maquinas[1].Celula==28,"Cliques com a câmera girada "+str(f.Maquinas))
    await clicar("Retomar")
    conferir(enquadrada(inicio),"Quatro giros deveriam voltar ao início")
    # Com a ficha de uma máquina aberta, todas as células continuam ao alcance.
    await terreno(54)
    conferir(comando("Detalhes").visible,"Ficha da máquina ausente")
    grade_livre("a ficha aberta")
    var cheia=cobertura()
    conferir(vazia<.25 and cheia<.33,"Interface grande demais %s %s" % [vazia,cheia])
    # A roda aproxima do ponto apontado. O botão do meio arrasta o terreno junto com o cursor.
    var alvo=celula(23)
    await rolar(alvo,MOUSE_BUTTON_WHEEL_UP,5)
    conferir(alvo.distance_to(celula(23))<12,"O zoom fugiu do cursor "+str(celula(23)-alvo))
    var largura=celula(24).x-celula(23).x
    apontar(alvo+Vector2(90,40),Vector2(90,40),MOUSE_BUTTON_MASK_MIDDLE)
    await parada()
    conferir((alvo+Vector2(90,40)).distance_to(celula(23))<14,"O arrasto não acompanhou o cursor "+str(celula(23)-alvo))
    var solta=root.get_camera_3d().global_transform
    f=await salvar()
    await clicar("Retomar")
    conferir(root.get_camera_3d().global_transform==solta,"A pausa moveu a câmera")
    tecla(KEY_F)
    await parada()
    conferir(enquadrada(inicio) and largura>1.8*(celula(24).x-celula(23).x),"F não voltou ao enquadramento")
    tecla(KEY_B)
    await esperar()
    conferir(root.get_camera_3d().name=="Olhar","B não voltou ao passeio")
    # As redes abertas a pé voltam ao passeio. As abertas pela grade voltam à grade.
    tecla(KEY_9)
    for i in 3: tecla(KEY_E)
    tecla(KEY_0)
    for i in 2: tecla(KEY_E)
    await esperar()
    for codigo in [KEY_P,KEY_V]:
        await abrir_rede(codigo)
        conferir(root.get_camera_3d().name=="GradeSolar" and jogo.get_node("Casa/Fazenda/Tubulacao").visible,"Rede fechada")
        tecla(KEY_ESCAPE)
        await esperar()
        conferir(not paused and root.get_camera_3d().name=="Olhar","A rede não voltou ao passeio")
    tecla(KEY_B)
    await parada()
    # Com uma máquina escolhida, P pausa. O botão direito solta a escolha e P volta a abrir a água.
    clique(celula(40),MOUSE_BUTTON_RIGHT)
    for codigo in [KEY_P,KEY_V,KEY_N]:
        await abrir_rede(codigo)
        conferir(root.get_camera_3d().name=="GradeSolar" and not comando("Loja").visible,"Camada não abriu pela grade")
        tecla(KEY_ESCAPE)
        await esperar()
        conferir(not paused and comando("Loja").visible,"A camada não voltou à grade")
    # Obras vistas de cima, com material reescrito na gravação.
    await salvar()
    var arquivo=pasta.path_join("partida08.json")
    var texto=FileAccess.get_file_as_string(arquivo).replace('"Construida":false','"Construida":true').replace('"Itens":{}','"Itens":{"Tabua":8,"Pedra":6}')
    var arq=FileAccess.open(arquivo,FileAccess.WRITE)
    arq.store_string(texto)
    arq.close()
    await clicar("Voltar ao menu")
    await clicar("Continuar")
    conferir(root.get_camera_3d().name=="GradeSolar","A partida gravada na grade deveria abrir nela")
    await abrir_rede(KEY_N)
    var previa=jogo.get_node("Casa/Exterior/PreviaEstufa")
    for ponto in [Vector2(-25,2),Vector2(-25,8)]:
        var tela=root.get_camera_3d().unproject_position(Vector3(ponto.x,0,ponto.y))
        conferir(livre(tela),"Terreno da obra coberto")
        apontar(tela)
        await esperar()
        conferir(previa.visible and Vector2(previa.position.x,previa.position.z)==ponto,"A prévia não seguiu o cursor "+str(previa.position))
        clique(tela)
        await esperar()
        clique(tela)
        await esperar()
    tecla(KEY_ESCAPE)
    await esperar()
    f=await salvar()
    conferir(f.Linha.Modulos.size()==2 and f.Bolsa.Itens.Tabua==0 and f.Linha.Modulos[1].Local.Z==8,"Estufas pela vista aérea "+str(f.Linha.Modulos))
    if not falhou: print("Vista aérea OK, 70 células livres, interface em %d%% da tela e %d%% com a ficha" % [roundi(vazia*100),roundi(cheia*100)])
    jogo.queue_free()
    await esperar()
    if DisplayServer.get_name()=="headless":
        OS.delay_msec(400)
        await esperar()
    DirAccess.remove_absolute(arquivo)
    DirAccess.remove_absolute(pasta)
    quit(1 if falhou else 0)

# As letras contam sem a folga da linha. Botões e ícones contam inteiros.
func contorno(c):
    if not c is Label: return c.get_global_rect()
    var r=Rect2()
    for i in c.text.length():
        var letra=c.get_character_bounds(i)
        if letra.size.x>0: r=r.merge(letra) if r.size.x>0 else letra
    r.position+=c.global_position
    return r.grow_individual(0,-4,0,-4)

var telas=0

# Nenhum texto, ícone ou botão cobre o vizinho, sai do painel ou sai da tela.
func legivel(onde):
    await esperar(2)
    telas+=1
    var tela=root.get_visible_rect().grow(1)
    for pai in jogo.find_children("*","Control",true,false):
        if not pai.is_visible_in_tree(): continue
        var area=pai.get_global_rect().grow(1) if pai is Panel or pai is BaseButton else tela
        var vizinhos=[]
        for c in pai.get_children():
            if not (c is Label or c is BaseButton or c is TextureRect) or not c.is_visible_in_tree(): continue
            if c is Label and c.text.strip_edges()=="": continue
            # Fundos e retratos dos modelos podem ficar atrás do texto.
            if c is TextureRect and (c.name=="Foto" or c.size.x>130): continue
            var nome=c.text if "text" in c and c.text else str(c.name)
            var r=contorno(c)
            conferir(area.encloses(r) and tela.encloses(r),"%s: '%s' saiu do lugar" % [onde,nome])
            if c is Label: conferir(r.size.x<=c.size.x+1 if c.autowrap_mode==TextServer.AUTOWRAP_OFF else c.get_visible_line_count()==c.get_line_count(),"%s: '%s' aparece cortado" % [onde,nome])
            for v in vizinhos:
                var x=r.intersection(v[1])
                conferir(x.size.x<2 or x.size.y<2,"%s: '%s' e '%s' se cobrem" % [onde,v[0],nome])
            vizinhos.append([nome,r])

# Percorre o menu, o passeio, os painéis, os pedidos, as fichas e as camadas.
func testar_textos():
    await legivel("Menu")
    for nome in ["Outros modos","Comandos","Ajustes"]:
        await clicar(nome)
        await legivel(nome)
        tecla(KEY_ESCAPE)
        await esperar()
    await clicar("Explorar fazenda")
    for lugar in [KEY_1,KEY_2,KEY_3,KEY_4,KEY_6,KEY_7,KEY_8,KEY_9,KEY_0,KEY_J,KEY_H,KEY_M,KEY_M]:
        tecla(lugar)
        await legivel("Passeio "+OS.get_keycode_string(lugar))
    for painel in [KEY_I,KEY_U,KEY_G,KEY_F1]:
        tecla(painel)
        await esperar()
        conferir(not jogo.get_node("Casa/Fazenda/HudPasseio").is_visible_in_tree(),"Painel fechado")
        await legivel("Painel "+OS.get_keycode_string(painel))
        if painel==KEY_I:
            for aba in ["AbaMina","AbaCultivo","AbaBase"]:
                await ferramenta(aba)
                await legivel("Inventário "+aba)
        tecla(KEY_ESCAPE)
        await esperar()
    tecla(KEY_9)
    for i in 3: tecla(KEY_E)
    tecla(KEY_0)
    for i in 2: tecla(KEY_E)
    await legivel("Estufa montada")
    tecla(KEY_B)
    # Os dez pedidos e a festa concluída, com nomes e prêmios de tamanhos diferentes.
    for etapa in 11:
        await salvar()
        await regravar(func(f):
            f.Etapa=etapa
            f.Creditos=5000
            f.Bolsa.Construida=true
            for item in ["Madeira","Tabua","Pedra","Ferro"]: f.Bolsa.Itens[item]=400)
        await legivel("Pedido %d" % (etapa+1))
    # Uma peça de cada, com duas saídas na bomba.
    var pecas=["Painel","Bomba","Bateria","Estufa","Cozinha","Oficina"]
    for i in 6:
        await ferramenta(pecas[i])
        await legivel("Loja "+pecas[i])
        await terreno(21+i)
    await ligar(22,54)
    await ligar(22,24)
    for i in 6:
        clique(celula(0),MOUSE_BUTTON_RIGHT)
        await terreno(21+i)
        conferir(comando("Detalhes").is_visible_in_tree(),"Ficha ausente "+pecas[i])
        await legivel("Ficha "+pecas[i])
    clique(celula(0),MOUSE_BUTTON_RIGHT)
    await abrir_rede(KEY_N)
    for peca in PAGINAS[0]+PAGINAS[1]+PAGINAS[2]:
        await escolher(peca)
        await parada()
        await legivel("Obra "+peca)
        # O forno fica no pátio e libera a camada das esteiras.
        if peca=="Forno":
            var patio=root.get_camera_3d().unproject_position(Vector3(-15,0,13))
            conferir(livre(patio),"Pátio coberto")
            clique(patio)
    tecla(KEY_ESCAPE)
    await esperar()
    for camada in [KEY_P,KEY_V,KEY_L]:
        await abrir_rede(camada)
        conferir(jogo.get_node("Casa/Fazenda/Tubulacao").visible,"Camada fechada "+OS.get_keycode_string(camada))
        for modo in [KEY_R,KEY_DELETE,KEY_C,KEY_X]:
            tecla(modo)
            await legivel("Camada %s com %s" % [OS.get_keycode_string(camada),OS.get_keycode_string(modo)])
        tecla(KEY_ESCAPE)
        await esperar()
    tecla(KEY_ESCAPE)
    await legivel("Pausa")
    for nome in ["Comandos","Ajustes"]:
        await clicar(nome)
        await legivel("Pausa e "+nome)
        tecla(KEY_ESCAPE)
        await esperar()
    await terminar("Textos OK em %d telas, sem sobreposição e dentro dos painéis" % telas)

# Onde um metro inteiro do terreno aparece na camada aberta.
func ponto_rede(x,z):
    var mapa=jogo.get_node("Casa/Fazenda/Tubulacao/Mapa")
    conferir(mapa.is_visible_in_tree(),"Mapa fechado")
    var p=mapa.PontoNaTela(x,z)
    conferir(livre(p),"Ponto sob a interface "+str(Vector2(x,z)))
    return p

func abrir_rede(codigo):
    tecla(codigo)
    await parada()

func conectar_principal():
    await abrir_rede(KEY_P)
    clique(ponto_rede(5,4))
    clique(ponto_rede(5,7))
    clique(ponto_rede(-13,7))
    clique(ponto_rede(-13,4))
    tecla(KEY_P)
    await esperar(1)

func ligar_esteira():
    await abrir_rede(KEY_V)
    clique(ponto_rede(-15,5))
    clique(ponto_rede(15,-1))
    tecla(KEY_V)
    await esperar(1)

func testar_esteiras():
    await clicar("Retomar")
    tecla(KEY_V)
    await parada()
    clique(ponto_rede(-15,5))
    clique(ponto_rede(15,-1))
    clique(ponto_rede(-8,5))
    tecla(KEY_R)
    clique(ponto_rede(-20,1))
    tecla(KEY_R)
    clique(ponto_rede(-28,5))
    tecla(KEY_Q)
    await esperar()
    await foto("esteiras")
    tecla(KEY_V)
    tecla(KEY_1)
    await esperar(100)
    await foto("transporte")
    var rede=jogo.get_node("Casa/Exterior/HortaSolar/Logistica/Coleta")
    conferir(rede.get_node("Distribuidores").multimesh.instance_count==1,"Distribuidor ausente")
    var ativo=await salvar()
    conferir(ativo.Linha.EmTransito.size()==2 and ativo.Esteiras.Canos.size()==64,"Duas caixas em viagem")
    await clicar("Retomar")
    # Isole as duas caixas já despachadas do próximo ciclo de produção.
    tecla(KEY_0)
    tecla(KEY_E)
    tecla(KEY_V)
    await parada()
    clique(ponto_rede(-8,3),MOUSE_BUTTON_RIGHT)
    await esperar()
    await foto("interrupcao")
    tecla(KEY_V)
    await esperar(170)
    var corte=await salvar()
    print("Corte ",corte.Celeiro.Estoque,corte.Linha.EmTransito)
    conferir(corte.Celeiro.Estoque==1 and corte.Linha.EmTransito.size()==1 and corte.Linha.EmTransito[0].Espera>6,"Perda no corte")
    await clicar("Voltar ao menu")
    await clicar("Continuar")
    tecla(KEY_V)
    await parada()
    clique(ponto_rede(-8,5))
    clique(ponto_rede(-8,1))
    tecla(KEY_V)
    await esperar(490)
    tecla(KEY_J)
    await esperar()
    tecla(KEY_TAB)
    await esperar()
    await mover(KEY_D,func():return root.get_camera_3d().position.x < -29.6)
    await foto("tanque")
    var nivel=jogo.get_node("Casa/Exterior/HortaSolar/AlaOeste/AguaReservatorios").multimesh
    var fim=await salvar()
    print("Estoque ",fim.Celeiro.Estoque," água ",fim.Linha.Modulos[0].Agua)
    conferir(fim.Celeiro.Estoque==2 and fim.Celeiro.Estoque==fim.Horta.Enviados and fim.Linha.EmTransito.is_empty(),"Entrega após retomar")
    conferir(fim.Linha.Modulos[0].Agua==3 and nivel.visible_instance_count==1,"Reservatório do módulo")
    if DisplayServer.get_name()!="headless":
        conferir(nivel.get_instance_transform(0).basis.y.length()>1.3,"Altura visual do tanque")
    if not falhou: print("Esteiras OK, distribuidor, corte em trânsito, retomada e tanque cheio")
    await clicar("Retomar")
    tecla(KEY_TAB)
    tecla(KEY_0)
    tecla(KEY_E)
    tecla(KEY_R)
    tecla(KEY_3)
    await esperar(790)
    tecla(KEY_R)
    await esperar()
    await foto("fila-doca")
    tecla(KEY_1)
    await esperar()
    var olhar = InputEventMouseMotion.new()
    olhar.relative = Vector2(330,-20)
    Input.parse_input_event(olhar)
    Input.flush_buffered_events()
    await esperar()
    await foto("fila")
    var cargas=jogo.get_node("Casa/Exterior/HortaSolar/Logistica/Coleta")
    var faixa=cargas.get_node("Correias").material_override
    var fase=faixa.get_shader_parameter("deslocamento")
    var giro=cargas.get_node("Rotores").multimesh
    var inicial=giro.get_instance_transform(0)
    await esperar(2)
    conferir(fase!=faixa.get_shader_parameter("deslocamento"),"Correia imóvel")
    if DisplayServer.get_name()!="headless":
        conferir(inicial!=giro.get_instance_transform(0),"Distribuidor imóvel")
    tecla(KEY_SPACE)
    await esperar()
    fase=faixa.get_shader_parameter("deslocamento")
    await esperar(2)
    conferir(fase==faixa.get_shader_parameter("deslocamento"),"Correia em movimento durante pausa")
    var cheio=await salvar()
    var posicoes=[]
    for item in cheio.Linha.EmTransito:
        conferir(item.Posicao not in posicoes,"Dois itens ocupando a mesma posição")
        posicoes.append(item.Posicao)
    conferir(cheio.Celeiro.Estoque==12 and posicoes.size()>=5 and cheio.Horta.Enviados==12+posicoes.size(),"Fila ausente")
    print("Fila OK ",posicoes.size()," brotos em posições distintas, celeiro 12/12")
    await clicar("Voltar ao menu")
    await clicar("Continuar")
    var reaberto=await salvar()
    conferir(reaberto.Linha==cheio.Linha,"A fila mudou ao reabrir em pausa")

func testar_ramais(f,esteiras):
    var local=f.Linha.Modulos[0].Local
    conferir(local.Giro==2 and f.Tubos.Canos.size()==24,"Ligação principal")
    await clicar("Retomar")
    tecla(KEY_P)
    await parada()
    clique(ponto_rede(-8,7))
    tecla(KEY_R)
    clique(ponto_rede(-20,11))
    tecla(KEY_R)
    clique(ponto_rede(roundi(local.X-1.3),roundi(local.Z-1.3)))
    await esperar()
    await foto("ramais")
    tecla(KEY_ESCAPE)
    await esperar()
    conferir(not paused,"Esc pausou com mapa aberto")
    tecla(KEY_1)
    await esperar(35)
    await foto("campo")
    await esperar(230)
    var ativo=await salvar()
    conferir(ativo.Linha.Modulos[0].Cultivo>0 and ativo.Horta.Cultivo>0,"Duas estufas sem irrigação")
    if esteiras:
        await testar_esteiras()
        return
    await clicar("Voltar ao menu")
    await clicar("Continuar")
    tecla(KEY_P)
    await parada()
    clique(ponto_rede(-8,9),MOUSE_BUTTON_RIGHT)
    await esperar()
    await foto("corte")
    tecla(KEY_Z)
    tecla(KEY_P)
    var igual=await salvar()
    conferir(igual.Tubos.Canos.size()==ativo.Tubos.Canos.size(),"Desfazer o corte")
    await clicar("Retomar")
    tecla(KEY_P)
    await parada()
    clique(ponto_rede(-8,9),MOUSE_BUTTON_RIGHT)
    tecla(KEY_P)
    await esperar(370)
    var corte=await salvar()
    var extra=corte.Linha.Modulos[0]
    conferir(corte.Tubos.Canos.size()==ativo.Tubos.Canos.size()-4 and extra.Transporte==0 and extra.Cultivo==0 and corte.Horta.Colheitas>ativo.Horta.Colheitas,"Corte do ramal")
    if not falhou: print("Tubulação OK, curva, ramal, retomada, desfazer e corte isolado")

func testar_coleta(automatica,testar_rede=false,esteiras=false):
    await clicar("Explorar fazenda")
    tecla(KEY_I)
    await esperar()
    await foto("inventario")
    conferir(jogo.get_node("Casa/Fazenda").find_child("ConstruirBancada",true,false).disabled,"Bancada à distância")
    tecla(KEY_I)
    await mover(KEY_A, func(): return root.get_camera_3d().position.x < -1.6)
    await foto("pedra")
    tecla(KEY_E)
    tecla(KEY_E)
    await mover(KEY_A, func(): return root.get_camera_3d().position.x < -6.85)
    tecla(KEY_E)
    await mover(KEY_D, func(): return root.get_camera_3d().position.x > -4.6)
    tecla(KEY_E)
    await esperar()
    await ferramenta("ConstruirBancada")
    await ferramenta("SerrarTudo")
    await foto("bancada")
    if automatica:
        await ferramenta("Serraria")
        await ferramenta("Pedreira")
        tecla(KEY_M)
        await esperar(42)
        await foto("extracao")
        tecla(KEY_I)
        await esperar()
        await ferramenta("Pedreira")
        await foto("controle")
    tecla(KEY_I)
    var f = await salvar()
    if automatica:
        conferir(f.Bolsa.Itens.Tabua==0 and f.Bolsa.Itens.Pedra==0 and f.Bolsa.Serraria.Ligada and not f.Bolsa.Pedreira.Ligada and f.Bolsa.Pedreira.Progresso>0,"Instalação e pausa")
    else:
        conferir(f.Bolsa.Construida and f.Bolsa.Itens.Tabua==4 and f.Bolsa.Itens.Pedra==3,"Coleta ou bancada")
    await clicar("Voltar ao menu")
    await clicar("Continuar")
    tecla(KEY_9)
    for i in 3: tecla(KEY_E)
    await conectar_principal()
    tecla(KEY_0)
    for i in 2: tecla(KEY_E)
    if automatica:
        tecla(KEY_M)
        await mover(KEY_D, func(): return root.get_camera_3d().position.x < -5.85)
        await mover(KEY_W, func(): return root.get_camera_3d().position.z > 14.15)
        tecla(KEY_E)
        await esperar(245)
        var gerado=await salvar()
        conferir(gerado.Bolsa.Itens.Tabua==4 and gerado.Bolsa.Itens.Pedra==3,"Produção automática")
        await clicar("Retomar")
    tecla(KEY_H)
    await esperar()
    await foto("clareira")
    tecla(KEY_E)
    await esperar()
    await foto("receita")
    await ferramenta("ConstruirEstufa")
    var previa=jogo.get_node("Casa/Exterior/PreviaEstufa")
    conferir(previa.visible,"Sem prévia da bancada")
    tecla(KEY_R)
    await esperar()
    await foto("previa")
    clique(root.size/2)
    await esperar()
    conferir(not previa.visible,"Confirmação por clique")
    tecla(KEY_J)
    await esperar()
    await foto("segunda")
    var fim=await salvar()
    conferir(fim.Linha.Modulos.size()==1 and (fim.Creditos>=45 if automatica else fim.Creditos==45) and fim.Bolsa.Itens.Tabua==0 and fim.Bolsa.Itens.Pedra==0,"Expansão por materiais")
    if testar_rede: await testar_ramais(fim,esteiras)
    if automatica and not falhou: print("Extração OK, partida retomada, duas máquinas e estufa com materiais produzidos")
    if not falhou: print("Coleta OK, bancada, retomada e segunda estufa sem gastar créditos")
    jogo.queue_free()
    await esperar()
    if esteiras or DisplayServer.get_name()=="headless":
        OS.delay_msec(400)
        await esperar()
    DirAccess.remove_absolute(pasta.path_join("partida08.json"))
    DirAccess.remove_absolute(pasta)
    quit(1 if falhou else 0)

# Simula uma gravação anterior à V0.22 com 199 módulos sem coordenadas.
func carregar_legado(arquivo):
    var texto=FileAccess.get_file_as_string(arquivo)
    texto=texto.replace('"Esteiras":','"IgnorarEsteiras":')
    texto=texto.replace('"Tubos":','"IgnorarTubos":')
    var inicio=texto.find('"Modulos":[')+len('"Modulos":[')
    var fim=texto.find("]",inicio)
    var modulo='{"Etapa":5,"BombaLigada":true,"CultivoLigado":true,"EnviarRede":true}'
    var arq=FileAccess.open(arquivo,FileAccess.WRITE)
    arq.store_string(texto.left(inicio)+(modulo+",").repeat(198)+modulo+texto.substr(fim))
    arq.close()
    await clicar("Voltar ao menu")
    await clicar("Continuar")

func testar_linha():
    await clicar("Explorar fazenda")
    await salvar()
    var inicial = pasta.path_join("partida08.json")
    var estoque = FileAccess.get_file_as_string(inicial).replace('"Construida":false','"Construida":true').replace('"Itens":{}','"Itens":{"Tabua":8,"Pedra":6}')
    var arquivo_inicial = FileAccess.open(inicial, FileAccess.WRITE)
    arquivo_inicial.store_string(estoque)
    arquivo_inicial.close()
    await clicar("Voltar ao menu")
    await clicar("Continuar")
    tecla(KEY_9)
    for i in 3: tecla(KEY_E)
    await conectar_principal()
    tecla(KEY_0)
    for i in 2: tecla(KEY_E)
    tecla(KEY_G)
    await esperar()
    await ferramenta("MaisUma")
    var previa=jogo.get_node("Casa/Exterior/PreviaEstufa")
    var painel=jogo.get_node("Casa/Fazenda/Posicionamento")
    conferir(previa.visible and painel.visible,"Prévia não abriu")
    tecla(KEY_ESCAPE)
    await esperar()
    conferir(not paused and not previa.visible,"Esc não cancelou a obra")
    tecla(KEY_N)
    tecla(KEY_J)
    await esperar()
    var antes=previa.position
    tecla(KEY_X)
    await esperar()
    conferir(antes.distance_to(previa.position)>.001,"Encaixe não mudou")
    tecla(KEY_X)
    for i in 4: tecla(KEY_R)
    await esperar()
    conferir(previa.position==antes,"Rotação deslocou a prévia")
    await foto("livre")
    var cancelar=InputEventMouseButton.new()
    cancelar.button_index=MOUSE_BUTTON_RIGHT
    cancelar.pressed=true
    root.push_input(cancelar,true)
    cancelar.pressed=false
    root.push_input(cancelar,true)
    await esperar()
    conferir(not previa.visible,"Botão direito não cancelou")
    tecla(KEY_G)
    await esperar()
    await ferramenta("Maximo")
    tecla(KEY_J)
    await esperar()
    var primeira=previa.position
    tecla(KEY_E)
    await esperar()
    conferir(previa.visible and "perto" in painel.get_node("Situacao").text,"Colisão ao repetir construção")
    await foto("ocupado")
    tecla(KEY_E)
    await mover(KEY_D,func():return root.get_camera_3d().position.z < .8)
    tecla(KEY_R)
    await esperar()
    var segunda=previa.position
    await foto("girada")
    tecla(KEY_E)
    await esperar()
    conferir(not previa.visible,"Série não encerrou")
    tecla(KEY_J)
    await esperar()
    await foto("construida")
    var principal=jogo.get_node("Casa/Exterior/Estufa")
    var lotes=jogo.get_node("Casa/Exterior/HortaSolar/AlaOeste").find_children("*","MultiMeshInstance3D",false,false)
    var estrutura=principal.find_children("*","MeshInstance3D",false,false)
    for parte in estrutura:
        var repeticoes=0
        for outra in estrutura:
            if outra.material_override==parte.material_override: repeticoes+=1
        var igual=false
        for lote in lotes:
            if lote.multimesh.mesh==parte.mesh and lote.material_override==parte.material_override and lote.multimesh.visible_instance_count==2*repeticoes:
                igual=true
        conferir(igual,"Modelo da principal divergente")
    tecla(KEY_G)
    await esperar()
    await ferramenta("Preferir1")
    await ferramenta("ModoLinha")
    await ferramenta("EnviarLinha")
    await foto("compra")
    var f = await salvar("Central")
    conferir(f.Linha.Modulos.size()==2 and f.Creditos==45 and f.Linha.Modo==1,"Compra ou modo")
    var locais=f.Linha.Modulos
    conferir(locais[0].Local.X==primeira.x and locais[0].Local.Z==primeira.z and locais[0].Local.Giro==1,"Primeira posição")
    conferir(locais[1].Local.X==segunda.x and locais[1].Local.Z==segunda.z and locais[1].Local.Giro==2,"Segunda posição")
    conferir(f.Bolsa.Itens.Pedra==0 and f.Bolsa.Itens.Tabua==0,"Custo por confirmação")
    await clicar("Voltar ao menu")
    await clicar("Continuar")
    tecla(KEY_J)
    await esperar()
    await mover(KEY_W,func():return root.get_camera_3d().position.z>segunda.z-.6)
    await foto("dentro-extra")
    tecla(KEY_E)
    var retomado=await salvar()
    conferir(retomado.Linha.Modulos[1].PausaLocal and retomado.Linha.Modulos[1].Local==locais[1].Local,"Entrada, foco e retomada da estufa girada")
    var arquivo=pasta.path_join("partida08.json")
    await carregar_legado(arquivo)
    tecla(KEY_G)
    await esperar()
    await foto("linha")
    await ferramenta("VisitarAla")
    await esperar(8)
    await foto("ala")
    var campo = jogo.get_node("Casa/Exterior/HortaSolar/AlaOeste")
    conferir(campo.find_children("*","MultiMeshInstance3D",false,false)[0].multimesh.visible_instance_count >= 199,"Módulos invisíveis")
    await mover(KEY_W, func(): return root.get_camera_3d().position.z < -17.8)
    tecla(KEY_E)
    await esperar()
    await foto("modulo")
    var individual = await salvar()
    conferir(individual.Linha.Modulos[198].PausaLocal, "Pausa local da última estufa")
    await clicar("Retomar")
    tecla(KEY_E)
    tecla(KEY_R)
    await esperar(119)
    tecla(KEY_G)
    await esperar()
    await ferramenta("VisitarEntrada")
    await esperar(3)
    await foto("esteira")
    tecla(KEY_SPACE)
    var lote = await salvar()
    conferir(lote.Linha.Modulos.size()==199 and lote.Creditos==45 and lote.Linha.EmTransito.size()>0, "Cargas ausentes")
    await clicar("Voltar ao menu")
    await clicar("Continuar")
    var retomada = await salvar()
    conferir(lote.Linha == retomada.Linha, "Perdeu módulos ou cargas")
    await clicar("Retomar")
    tecla(KEY_SPACE)
    await esperar(200)
    tecla(KEY_K)
    await esperar()
    await foto("distribuidor")
    tecla(KEY_E)
    await esperar()
    await foto("bloqueio")
    var final = await salvar("Central")
    conferir(final.Celeiro.Estoque==12 and final.Horta.Enviados==12+final.Linha.EmTransito.size() and final.Linha.EmTransito.size()>0,"Fila ou saldo incorreto")
    await clicar("Retomar")
    tecla(KEY_B)
    await esperar()
    await ferramenta("Painel")
    await terreno(11)
    await ferramenta("Bomba")
    await terreno(31)
    await ferramenta("Ligar")
    await terreno(54)
    await esperar(420)
    tecla(KEY_5)
    await terreno(26)
    await ligar(26,54)
    tecla(KEY_B)
    tecla(KEY_K)
    await esperar(8)
    await foto("ramal")
    await esperar(240)
    var entregue = await salvar()
    conferir(entregue.Celeiro.ParaCozinha > 1 and entregue.Refeicoes > 0, "O ramal não abasteceu a cozinha")
    conferir(entregue.Celeiro.Estoque + entregue.Linha.EmTransito.size() + entregue.Celeiro.ParaCozinha == entregue.Horta.Enviados, "Perda na linha completa")
    if not falhou: print("Linha OK, 200 estufas, ",lote.Linha.EmTransito.size()," cargas salvas e ",final.Celeiro.Estoque," entregas")
    jogo.queue_free()
    await esperar()
    if DisplayServer.get_name() == "headless":
        OS.delay_msec(400)
        await esperar()
    DirAccess.remove_absolute(arquivo)
    DirAccess.remove_absolute(pasta)
    quit(1 if falhou else 0)

func medir_escala():
    conferir(DisplayServer.get_name() != "headless", "Escala requer janela")
    await clicar("Explorar fazenda")
    tecla(KEY_9)
    for i in 3: tecla(KEY_E)
    await conectar_principal()
    tecla(KEY_0)
    for i in 2: tecla(KEY_E)
    await ligar_esteira()
    tecla(KEY_Q)
    await salvar()
    var arquivo = pasta.path_join("partida08.json")
    var texto = FileAccess.get_file_as_string(arquivo).replace('"Construida":false','"Construida":true').replace('"Itens":{}','"Itens":{"Tabua":796,"Pedra":597}')
    var arq = FileAccess.open(arquivo, FileAccess.WRITE)
    arq.store_string(texto)
    arq.close()
    await clicar("Voltar ao menu")
    await clicar("Continuar")
    tecla(KEY_J)
    for n in [1,200]:
        if n==200:
            await salvar()
            await carregar_legado(arquivo)
            # Continuar preserva a câmera da primeira medição.
        for i in 60: await RenderingServer.frame_post_draw
        var tempos = []
        var chamadas = 0.0
        var t = Time.get_ticks_usec()
        for i in 180:
            await RenderingServer.frame_post_draw
            var agora = Time.get_ticks_usec()
            tempos.append((agora-t)/1000.0)
            t = agora
            chamadas += Performance.get_monitor(Performance.RENDER_TOTAL_DRAW_CALLS_IN_FRAME)
        tempos.sort()
        print("ESCALA ",n," média ms ",snapped(tempos.reduce(func(a,b):return a+b)/180,.01)," p95 ",tempos[170]," chamadas ",roundi(chamadas/180))
        await foto("escala-"+str(n))
    var dados = await salvar()
    conferir(dados.Linha.Modulos.size()==199,"Não atingiu 200 estufas")
    jogo.queue_free()
    await esperar()
    DirAccess.remove_absolute(arquivo)
    DirAccess.remove_absolute(pasta)
    quit(1 if falhou else 0)

# Reescreve o estoque da gravação para chegar logo às decisões da mina.
func abastecer(itens,inspiracao=-1):
    await regravar(func(f):
        for nome in itens: f.Bolsa.Itens[nome]=itens[nome]
        if inspiracao>=0: f.Pesquisa.Inspiracao=inspiracao)

# Altera a fazenda na gravação e abre a partida de novo.
func regravar(mudar):
    var arquivo=pasta.path_join("partida08.json")
    var dados=JSON.parse_string(FileAccess.get_file_as_string(arquivo))
    mudar.call(dados.Solar.Fazenda)
    var texto=JSON.stringify(dados)
    # O Godot lê todo número como real. Os campos inteiros do C# exigem o formato original.
    var padrao=RegEx.create_from_string("(-?\\d+)\\.0(?=[,}\\]])")
    var arq=FileAccess.open(arquivo,FileAccess.WRITE)
    arq.store_string(padrao.sub(texto,"$1",true))
    arq.close()
    await clicar("Voltar ao menu")
    await clicar("Continuar")

# As fichas de cada página, na ordem das teclas numéricas.
const PAGINAS=[["Estufa","Torre","Trigo","Silo"],["Perfuratriz","Draga","Forno","Montadora","Padaria","Galpao"],
    ["Pedras","Cerca","Vaso","Banco","Lampiao","Arco","Chafariz","Estatua"]]

# Q passa para a página seguinte, e da última volta à primeira.
func escolher(peca):
    var ape=jogo.get_node("Casa/Fazenda/Posicionamento")
    var pagina=0
    var aberta=0
    while not peca in PAGINAS[pagina]: pagina+=1
    while not (PAGINAS[aberta][0] in ape.get_node("Pecas").text if ape.visible else comando("Obra"+PAGINAS[aberta][0]).visible): aberta+=1
    for i in posmod(pagina-aberta,PAGINAS.size()): tecla(KEY_Q)
    tecla(KEY_1+PAGINAS[pagina].find(peca))
    await esperar()

# Uma máquina a quatro metros do jogador, de frente para ele.
func posicionar(peca,x,z,angulo):
    var de=Vector2(x,z)-4*Vector2(-sin(deg_to_rad(angulo)),-cos(deg_to_rad(angulo)))
    andar_ate(de,angulo,-20)
    await esperar()
    tecla(KEY_N)
    await esperar()
    await escolher(peca)
    var previa=jogo.get_node("Casa/Exterior/PreviaEstufa")
    var cam=root.get_camera_3d()
    # Ajuste fino com o olhar até a prévia encaixar no metro pretendido.
    for vertical in range(-34,-8):
        if previa.position.x==x and previa.position.z==z: break
        andar_ate(de,angulo,vertical)
        await esperar(1)
    conferir(previa.visible and previa.position.x==x and previa.position.z==z,"Prévia fora do lugar "+str(previa.position)+str(cam.position))

func andar_ate(p,angulo,vertical):
    jogo.get_node("Casa/Exterior").Visitar(p-ORIGEM,angulo,vertical)

func situacao():
    return jogo.get_node("Casa/Fazenda/Posicionamento/Situacao").text

func esteira_mina(pontos):
    for p in pontos:
        clique(ponto_rede(p.x,p.y))
        await esperar(1)

func testar_mina():
    await clicar("Explorar fazenda")
    tecla(KEY_M)
    await esperar()
    tecla(KEY_M)
    await esperar()
    await foto("vazia")
    tecla(KEY_L)
    await esperar()
    conferir(not jogo.get_node("Casa/Fazenda/Tubulacao").visible,"Editor sem máquinas")
    # Bancada pronta por coleta, como no percurso normal.
    tecla(KEY_1)
    await mover(KEY_A, func(): return root.get_camera_3d().position.x < -1.6)
    tecla(KEY_E)
    await mover(KEY_A, func(): return root.get_camera_3d().position.x < -6.85)
    tecla(KEY_E)
    tecla(KEY_H)
    await esperar()
    tecla(KEY_E)
    await esperar()
    await ferramenta("ConstruirBancada")
    tecla(KEY_I)
    await salvar()
    await abastecer({"Tabua":40,"Pedra":60,"Ferro":4})
    tecla(KEY_H)
    await esperar()
    await foto("bancada")
    tecla(KEY_E)
    await esperar()
    await ferramenta("AbaMina")
    await foto("painel")
    # O botão do painel leva à mina com a prévia escolhida.
    await ferramenta("Perfuratriz")
    conferir(jogo.get_node("Casa/Exterior/PreviaEstufa").visible,"Painel não abriu a prévia")
    tecla(KEY_ESCAPE)
    await esperar()
    await posicionar("Perfuratriz",-10,16,180)
    await foto("previa")
    tecla(KEY_E)
    await esperar()
    # O mesmo lugar fica ocupado.
    await posicionar("Draga",-12,16,180)
    conferir("perto" in situacao(),"Conflito sem aviso "+situacao())
    await foto("ocupada")
    tecla(KEY_ESCAPE)
    await posicionar("Draga",-13,16,180)
    tecla(KEY_E)
    await posicionar("Forno",-15,13,90)
    await foto("previa-forno")
    tecla(KEY_E)
    await posicionar("Montadora",-8,13,-90)
    tecla(KEY_E)
    await esperar()
    var f=await salvar()
    conferir(f.Industria.Maquinas.size()==4 and f.Bolsa.Itens.Ferro==0 and f.Bolsa.Itens.Tabua==26,"Quatro máquinas")
    conferir(f.Industria.Maquinas[2].Local.Giro==3 and f.Industria.Maquinas[3].Local.Giro==1,"Máquinas voltadas para o jogador")
    await clicar("Retomar")
    # À mão: recolher o minério e abastecer o forno, sem nenhuma esteira.
    await esperar(260)
    andar_ate(Vector2(-10,13.9),180,-8)
    await esperar()
    await foto("recolher")
    tecla(KEY_E)
    await esperar()
    andar_ate(Vector2(-12.9,13),90,-8)
    await esperar()
    await foto("abastecer")
    tecla(KEY_E)
    await esperar(5)
    f=await salvar()
    conferir(f.Industria.Maquinas[2].Entrada.get("Minerio",0)>=2 and f.Industria.Canos.is_empty(),"Abastecimento manual")
    await clicar("Retomar")
    # Uma linha que passa pelas entradas e termina na bancada.
    tecla(KEY_L)
    await parada()
    await foto("mapa-vazio")
    # Atravessar uma máquina é recusado.
    clique(ponto_rede(-11,15))
    clique(ponto_rede(-11,18))
    await esperar()
    await foto("mapa-bloqueado")
    clique(ponto_rede(-11,18),MOUSE_BUTTON_RIGHT)
    await esteira_mina([Vector2(-11,15),Vector2(-14,15)])
    # Desenhar da entrada para a saída também funciona.
    await esteira_mina([Vector2(-14,14),Vector2(-14,15)])
    await esteira_mina([Vector2(-14,14),Vector2(-14,12)])
    await esteira_mina([Vector2(-14,12),Vector2(-9,12)])
    await esteira_mina([Vector2(-9,12),Vector2(-9,11),Vector2(-6,11)])
    await esteira_mina([Vector2(-9,14),Vector2(-9,12)])
    await foto("mapa")
    tecla(KEY_Z)
    await esperar()
    await esteira_mina([Vector2(-9,14),Vector2(-9,12)])
    tecla(KEY_L)
    tecla(KEY_M)
    tecla(KEY_M)
    await esperar(330)
    await foto("linha")
    f=await salvar()
    conferir(f.Industria.Canos.size()==17 and f.Industria.Volumes.size()>0,"Traçado "+str(f.Industria.Canos.size()))
    conferir(f.Bolsa.Itens.get("Areia",0)>0,"A sobra não chegou à bancada")
    await clicar("Retomar")
    andar_ate(Vector2(-12.4,13.6),90,-12)
    await esperar()
    await foto("ferro")
    tecla(KEY_Q)
    await esperar(6)
    await foto("vidro")
    f=await salvar()
    conferir(f.Industria.Maquinas[2].Vidro,"Receita do forno")
    await clicar("Retomar")
    tecla(KEY_R)
    await esperar(260)
    tecla(KEY_Q)
    await esperar(260)
    tecla(KEY_R)
    f=await salvar()
    conferir(f.Bolsa.Itens.get("Componente",0)>=1,"Nenhum componente pela linha")
    await clicar("Retomar")
    andar_ate(Vector2(-7.2,12.4),0,-12)
    await esperar()
    await foto("chegada")
    # As melhorias da bancada agora levam à pesquisa da torre.
    await salvar()
    await abastecer({"Componente":12},45)
    tecla(KEY_H)
    await esperar()
    tecla(KEY_E)
    await esperar()
    await ferramenta("AbaMina")
    await foto("bancada-pesquisa")
    await ferramenta("IrPesquisa")
    await ferramenta("DescobrirMotores")
    conferir(comando("DescobrirSaidaRapida").disabled,"As descobertas deveriam disputar componentes")
    await foto("melhoria")
    tecla(KEY_M)
    await esperar(80)
    await foto("motores")
    # Com o tempo parado, a gravação precisa ser idêntica.
    tecla(KEY_SPACE)
    var fim=await salvar()
    await clicar("Voltar ao menu")
    await clicar("Continuar")
    var reaberta=await salvar()
    conferir(reaberta.Industria==fim.Industria and reaberta.Bolsa.Motores,"Mina após reabrir")
    await clicar("Retomar")
    # Desmontar devolve o custo.
    andar_ate(Vector2(-10,13.9),180,-8)
    await esperar()
    tecla(KEY_BACKSPACE)
    await esperar()
    f=await salvar()
    conferir(f.Industria.Maquinas.size()==3 and f.Bolsa.Itens.Tabua==fim.Bolsa.Itens.Tabua+4,"Desmontagem")
    if not falhou: print("Mina OK, quatro máquinas, linha com sentido, carga manual, melhoria e retomada")
    jogo.queue_free()
    await esperar()
    OS.delay_msec(400)
    await esperar()
    DirAccess.remove_absolute(pasta.path_join("partida08.json"))
    DirAccess.remove_absolute(pasta)
    quit(1 if falhou else 0)

# Pesquisa na torre, separador e esteira elevada.
func testar_pesquisa():
    await clicar("Explorar fazenda")
    tecla(KEY_U)
    await esperar()
    conferir(comando("Pesquisa").visible,"U não abriu a pesquisa")
    for nome in ["SaidaRapida","PostoTroca","Motores","Separador","BrinquedoMecanico","EsteiraElevada"]:
        conferir(comando("Descobrir"+nome).disabled,"Descoberta sem custo "+nome)
    await foto("vazia")
    tecla(KEY_U)
    await esperar()
    conferir(not comando("Pesquisa").visible and comando("Central").visible,"U não voltou às regras")
    await foto("regras")
    tecla(KEY_E)
    # Bancada por coleta, como no percurso normal.
    tecla(KEY_1)
    await mover(KEY_A, func(): return root.get_camera_3d().position.x < -1.6)
    tecla(KEY_E)
    await mover(KEY_A, func(): return root.get_camera_3d().position.x < -6.85)
    tecla(KEY_E)
    tecla(KEY_H)
    await esperar()
    tecla(KEY_E)
    await esperar()
    await ferramenta("ConstruirBancada")
    tecla(KEY_I)
    await salvar()
    await abastecer({"Tabua":40,"Pedra":60,"Componente":40},90)
    tecla(KEY_M)
    tecla(KEY_M)
    await posicionar("Perfuratriz",-10,16,180)
    tecla(KEY_E)
    await posicionar("Draga",-13,16,180)
    tecla(KEY_E)
    await esperar()
    # As ferramentas aparecem no editor antes da pesquisa, com a orientação de onde liberar.
    tecla(KEY_L)
    await parada()
    await esteira_mina([Vector2(-11,15),Vector2(-14,15)])
    await esteira_mina([Vector2(-14,15),Vector2(-14,12)])
    clique(ponto_rede(-14,12),MOUSE_BUTTON_RIGHT)
    tecla(KEY_X)
    await esperar()
    await foto("editor-bloqueado")
    tecla(KEY_L)
    # Duas escolhas possíveis e só uma paga.
    tecla(KEY_T)
    await esperar()
    await foto("torre")
    tecla(KEY_U)
    await esperar()
    await foto("escolha")
    conferir(not comando("DescobrirSaidaRapida").disabled and not comando("DescobrirMotores").disabled and comando("DescobrirEsteiraElevada").disabled,"Escolhas iniciais")
    await ferramenta("DescobrirMotores")
    await ferramenta("DescobrirSeparador")
    var f=await salvar("Central")
    conferir(f.Pesquisa.Feitas.size()==2 and f.Pesquisa.Inspiracao==30 and f.Bolsa.Itens.Componente==0,"Débito da pesquisa "+str(f.Pesquisa))
    await clicar("Retomar")
    tecla(KEY_U)
    await esperar()
    await foto("duas")
    await salvar("Central")
    await abastecer({"Componente":60},500)
    tecla(KEY_U)
    await esperar()
    for nome in ["SaidaRapida","PostoTroca","BrinquedoMecanico","EsteiraElevada"]: await ferramenta("Descobrir"+nome)
    await foto("completa")
    await ferramenta("DescobrirPostoTroca")
    f=await salvar("Central")
    conferir(f.Pesquisa.Feitas.size()==6 and not f.Pesquisa.Trocar and f.Pesquisa.Mecanicos and f.Celeiro.Rapido and f.Bolsa.Motores,"Árvore completa "+str(f.Pesquisa))
    await clicar("Retomar")
    # A areia fica no chão e o minério passa por cima, até a mesma bancada.
    tecla(KEY_L)
    await parada()
    await esteira_mina([Vector2(-14,12),Vector2(-16,12),Vector2(-16,9),Vector2(-9,9),Vector2(-9,11),Vector2(-6,11)])
    tecla(KEY_X)
    await esteira_mina([Vector2(-14,12)])
    await foto("mapa-elevada")
    clique(ponto_rede(-14,10))
    await esperar()
    f=await na_gravacao()
    conferir(f.Industria.Elevadas.is_empty(),"Elevada curta demais")
    tecla(KEY_L)
    await parada()
    tecla(KEY_X)
    await esteira_mina([Vector2(-14,12),Vector2(-14,7),Vector2(-9,7),Vector2(-9,9)])
    mirar_mapa(-14.5,12)
    tecla(KEY_C)
    tecla(KEY_C)
    await esperar()
    await foto("mapa")
    tecla(KEY_L)
    tecla(KEY_R)
    await esperar(300)
    tecla(KEY_R)
    andar_ate(Vector2(-10.6,7.2),128,-14)
    await esperar()
    await foto("cruzamento")
    andar_ate(Vector2(-17.6,13.6),-55,-14)
    await esperar()
    await foto("separador")
    f=await salvar()
    var rede=f.Industria
    conferir(rede.Elevadas.size()==1 and rede.Filtros.size()==1 and rede.Filtros[0].Tipo==4,"Separador e elevada "+str(rede.Filtros)+str(rede.Elevadas))
    conferir(f.Bolsa.Itens.get("Areia",0)>0 and f.Bolsa.Itens.get("Minerio",0)>0,"As duas linhas deveriam chegar à bancada")
    for v in rede.Volumes:
        if int(v.Posicao.Z)==9 and int(v.Posicao.X)<-9 and not v.Alto: conferir(v.Tipo==4,"Minério na linha da areia")
        if v.Alto: conferir(v.Tipo==3,"Areia na esteira elevada")
    await clicar("Retomar")
    # Subir pela ponta, andar no vidro e não atravessar por baixo.
    var cam=root.get_camera_3d()
    andar_ate(Vector2(-14,12.6),0,-30)
    await esperar()
    var baixo=cam.position.y
    await foto("escada")
    await mover(KEY_W,func(): return cam.position.z<9.6)
    conferir(cam.position.y>baixo+1.7,"O passeio não subiu "+str(cam.position.y-baixo))
    andar_ate(Vector2(-14,9.7),0,-62)
    await esperar()
    for i in 5:
        await foto("vidro-"+str(i))
        await esperar(9)
    segurar(KEY_D,true)
    await esperar(30)
    segurar(KEY_D,false)
    conferir(cam.position.x<-13.5 and cam.position.y>baixo+1.7,"O corrimão não segurou "+str(cam.position))
    andar_ate(Vector2(-14,9.7),0,-20)
    await mover(KEY_W,func(): return cam.position.z<6.6)
    conferir(cam.position.y<baixo+.4,"O passeio não desceu")
    andar_ate(Vector2(-12.4,9.7),90,0)
    segurar(KEY_W,true)
    await esperar(40)
    segurar(KEY_W,false)
    conferir(cam.position.x>-13.5,"O passeio atravessou a estrutura "+str(cam.position))
    # Reabrir conserva tudo com o tempo parado.
    tecla(KEY_SPACE)
    var fim=await salvar()
    await clicar("Voltar ao menu")
    await clicar("Continuar")
    var reaberta=await salvar()
    conferir(reaberta.Industria==fim.Industria and reaberta.Pesquisa==fim.Pesquisa,"Pesquisa após reabrir")
    await clicar("Retomar")
    # Retirar a ponte devolve a carga.
    tecla(KEY_L)
    await parada()
    clique(ponto_rede(-14,10),MOUSE_BUTTON_RIGHT)
    await esperar()
    f=await na_gravacao()
    conferir(f.Industria.Elevadas.is_empty(),"Ponte não removida")
    if not falhou: print("Pesquisa OK, seis descobertas, separador, esteira elevada, passeio no vidro e retomada")
    jogo.queue_free()
    await esperar()
    OS.delay_msec(400)
    await esperar()
    DirAccess.remove_absolute(pasta.path_join("partida08.json"))
    DirAccess.remove_absolute(pasta)
    quit(1 if falhou else 0)

# Fecha o editor, grava e volta ao passeio.
func na_gravacao():
    tecla(KEY_ESCAPE)
    await esperar()
    var f=await salvar()
    await clicar("Retomar")
    return f

func mirar_mapa(x,z):
    var e=InputEventMouseMotion.new()
    e.position=ponto_rede(x,z)
    root.push_input(e,true)

func segurar(codigo,estado):
    var e=InputEventKey.new()
    e.physical_keycode=codigo
    e.keycode=codigo
    e.pressed=estado
    Input.parse_input_event(e)
    Input.flush_buffered_events()
