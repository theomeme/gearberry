extends SceneTree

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

func terreno(i):
    var p = Vector3((i % 10 - 4.5) * 2.05, .05, -25.65 + floor(i / 10.0) * 2.05)
    var c = root.get_camera_3d()
    conferir(c.name == "GradeSolar", "A grade deveria estar ativa")
    var tela = c.unproject_position(p)
    conferir(tela.x > 247 and tela.x < 1033 and tela.y > 100 and tela.y < 645, "Célula sob a interface")
    clique(tela)
    await esperar(2)

func ferramenta(nome):
    var b = jogo.get_node("Casa/Fazenda").find_child(nome, true, false)
    conferir(b is Button and b.is_visible_in_tree() and not b.disabled, "Comando indisponível " + nome)
    if not b: return
    clique(b.get_global_rect().get_center())
    await esperar()

func ligar(origem, destino):
    await terreno(origem)
    tecla(KEY_L)
    await terreno(destino)

func salvar():
    tecla(KEY_ESCAPE)
    await esperar()
    conferir(paused, "Esc não pausou")
    await clicar("Salvar")
    var arquivo = pasta.path_join("partida08.json")
    conferir(FileAccess.file_exists(arquivo), "Falha ao gravar a fazenda")
    var dados = JSON.parse_string(FileAccess.get_file_as_string(arquivo))
    return dados.Solar.Fazenda

func iniciar():
    root.size = Vector2i(1280,720)
    var args = OS.get_cmdline_user_args()
    fotos = args[0] if args.size() else ""
    if fotos: DirAccess.make_dir_recursive_absolute(fotos)
    pasta = OS.get_temp_dir().path_join("gearberry-fazenda-" + str(Time.get_ticks_usec()))
    DirAccess.make_dir_recursive_absolute(pasta)
    await abrir()
    if "caminho" in args:
        await caminho_da_horta()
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
    await foto("menu")
    var fundo = jogo.get_node("Menu").find_child("Fundo", true, false)
    for nome in ["entrada", "moinho", "celeiro", "lago", "entrada"]:
        conferir(nome in fundo.texture.resource_path, "Foto do menu incorreta " + nome)
        if nome != "entrada": await foto("menu-" + nome)
        fundo.get_parent()._process(6.0)
    await clicar("Jogar demo")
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
    conferir(f.Agua >= 6 and f.Etapa == 1, "A bomba não abasteceu o abrigo")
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
    conferir(jogo.find_children("*","SubViewport",true,false).is_empty(), "Vista auxiliar ainda presente")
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
    tecla(KEY_SPACE)
    tecla(KEY_Q)
    tecla(KEY_R)
    tecla(KEY_B)
    await esperar(100)
    tecla(KEY_B)
    tecla(KEY_0)
    await esperar()
    var armazenada = await salvar()
    conferir(armazenada.Celeiro.Estoque == 1 and armazenada.Horta.EnviarRede and armazenada.Horta.Colheitas == 2, "Perda de broto sem destino na grade")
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

func caminho_da_horta():
    await clicar("Explorar fazenda")
    var camera = root.get_camera_3d()
    await mover(KEY_W, func(): return camera.position.z <= 5.26)
    await mover(KEY_D, func(): return camera.position.x >= 4.1)
    for i in 3:
        tecla(KEY_E)
        await esperar()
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
    tecla(KEY_0)
    for i in 2: tecla(KEY_E)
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
    await esperar(750)
    await foto("estoque")
    var f = await salvar()
    conferir(f.Celeiro.Estoque == 12 and not f.Celeiro.Automatico and f.Horta.Cultivo == 10, "Estoque ou pausa")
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
    conferir(c.ParaOficina + c.ParaCozinha + c.Estoque == fim.Horta.Enviados, "Balanço incorreto")
    print("Celeiro ", c, " • rações ", fim.Refeicoes, " • brinquedos ", fim.Brinquedos)
    jogo.queue_free()
    await esperar()
    if DisplayServer.get_name() == "headless":
        OS.delay_msec(400)
        await esperar()
    DirAccess.remove_absolute(pasta.path_join("partida08.json"))
    DirAccess.remove_absolute(pasta)
    quit(1 if falhou else 0)

func testar_torre():
    await clicar("Explorar fazenda")
    var interface = jogo.get_node("Casa/Fazenda")
    var painel = interface.get_node("Central")
    var dica = interface.get_node("Controles").get_child(0)
    tecla(KEY_0)
    tecla(KEY_E)
    await esperar()
    conferir("Falta ligar o poço" in dica.text, "E não explicou a falta de água")
    await foto("orientacao")
    tecla(KEY_9)
    for i in 3: tecla(KEY_E)
    tecla(KEY_0)
    for i in 2: tecla(KEY_E)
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
    var f = await salvar()
    conferir(f.Central.Preferencia == 2 and f.Central.Meta == 1 and f.Central.Reserva == 35, "Ajustes da central")
    conferir(f.Central.VenderExcedente and f.Central.GarantirRacoes and f.Central.PouparEnergia and f.Celeiro.Estoque > 0, "Regras ou rota inativas")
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
    var fim = await salvar()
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
