extends SceneTree
# Percurso e contorno do cenário. Uso com janela, a partir de game/:
#   --script ../testes/cenario.gd --fixed-fps 30 -- <pasta> [sacada] [colisao] [construcoes] [enfeites]
# Sem nomes, executa tudo. O mapa de colisão precisa da janela para desenhar as formas.
const CASA = Vector2(-1.8,-4.65)
var pasta: String
var gravacao: String
var jogo: Node
var exterior: Node
var camera: Camera3D
var falhas = 0

# O mouse de quem usa o computador não pode desviar o percurso.
class SemMouse extends Node:
    func _input(evento):
        if evento is InputEventMouse: get_viewport().set_input_as_handled()

func _initialize(): iniciar.call_deferred()

func esperar(n=3):
    for i in n: await process_frame

func conferir(certo,motivo):
    if certo: return
    falhas += 1
    push_error(motivo)

func tecla(codigo,estado):
    var e = InputEventKey.new()
    e.keycode = codigo
    e.physical_keycode = codigo
    e.pressed = estado
    Input.parse_input_event(e)
    Input.flush_buffered_events()

func tocar(codigo):
    tecla(codigo,true)
    tecla(codigo,false)
    await esperar()

func foto(nome):
    if DisplayServer.get_name() == "headless": return
    await esperar(2)
    await RenderingServer.frame_post_draw
    root.get_texture().get_image().save_png(pasta.path_join(nome+".png"))

func lugar(): return Vector2(camera.position.x,camera.position.z)

# Anda de verdade até o destino, corrigindo só a direção do olhar.
func andar(destino,nome,limite=9.0):
    var de = lugar()
    var angulo = rad_to_deg(atan2(-(destino.x-de.x),-(destino.y-de.y)))
    exterior.Visitar(de-CASA,angulo,-3)
    if DisplayServer.get_name() != "headless": Input.mouse_mode = Input.MOUSE_MODE_CAPTURED
    tecla(KEY_W,true)
    var antes = de.distance_to(destino)
    for i in int(limite*30):
        await process_frame
        var falta = lugar().distance_to(destino)
        if falta < .22 or falta > antes+.05: break
        antes = min(antes,falta)
    tecla(KEY_W,false)
    await esperar(1)
    conferir(lugar().distance_to(destino) < .4,"Caminho bloqueado até "+nome+", parou em "+str(lugar()))

func iniciar():
    var args = OS.get_cmdline_user_args()
    pasta = args[0]
    DirAccess.make_dir_recursive_absolute(pasta)
    root.size = Vector2i(1280,720)
    jogo = load("res://Lar/Jogo.tscn").instantiate()
    # A partida do teste fica longe das fotos e das partidas de quem joga.
    gravacao = OS.get_temp_dir().path_join("gearberry-cenario-"+str(Time.get_ticks_usec()))
    DirAccess.make_dir_recursive_absolute(gravacao)
    jogo.get_node("Menu").Pasta = gravacao
    root.add_child(jogo)
    root.add_child(SemMouse.new())
    await esperar(8)
    for b in jogo.find_children("*","Button",true,false):
        if b.text == "Explorar fazenda": b.pressed.emit()
    await esperar(6)
    exterior = jogo.get_node("Casa/Exterior")
    camera = exterior.get_node("Olhar")
    var partes = args.slice(1)
    if partes.is_empty(): partes = ["sacada","colisao","construcoes","enfeites"]
    for parte in partes: await call(parte)
    jogo.queue_free()
    await esperar()
    OS.delay_msec(400)
    await esperar()
    DirAccess.remove_absolute(gravacao.path_join("partida08.json"))
    DirAccess.remove_absolute(gravacao)
    if falhas == 0: print("Cenário OK  ",partes)
    quit(1 if falhas else 0)

# Da frente da casa ao quintal, pela sala e pela varanda, e de volta.
func sacada():
    exterior.Visitar(Vector2(0,1.4)-CASA,0,0)
    for p in [["a sala",0,-4],["a varanda",0,-9.8],["o quintal",0,-11.9],["a grade",0,-14.4],["o caminho",0,-11.9],
        ["o processador",-7.4,-12.1],["o lado da casa",-9.4,-10.6],["o caminho",-7.4,-12.1],["o fim do caminho",9.5,-11.9],["a saída",0,-11.9],
        ["a varanda",0,-9.8],["o canto da varanda",1.8,-9.9],["a varanda",0,-9.8],["a sala",0,-4],["a porta da frente",0,1.4]]:
        await andar(Vector2(p[1],p[2]),p[0])
        if p[0] == "a varanda" or p[0] == "o quintal": await foto(p[0].replace(" ","-"))
    # O guarda-corpo continua segurando fora da saída.
    exterior.Visitar(Vector2(-3,-9.9)-CASA,0,0)
    tecla(KEY_W,true)
    await esperar(40)
    tecla(KEY_W,false)
    conferir(camera.position.z > -11.2,"O passeio atravessou o guarda-corpo")
    conferir(exterior.Dentro,"A varanda deveria contar como casa")

const FORMAS = """
shader_type spatial;
render_mode unshaded, cull_disabled, fog_disabled, shadows_disabled;
uniform bool chao = false;
uniform sampler2D alturas : filter_linear, repeat_disable;
uniform vec4 area;
void fragment() {
    vec3 p = (INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz;
    float base = texture(alturas, (p.xz - area.xy) / area.zw).r * 10.0 - 2.0;
    // Uma face vista por dentro indica o interior de um volume cortado na altura dos olhos.
    float cheio = !FRONT_FACING || p.y - base > .35 ? 1.0 : 0.0;
    ALBEDO = chao ? vec3((p.y + 2.0) / 10.0) : vec3(cheio);
    // A base das paredes encosta no piso. Sem esta folga, um ou outro aparece por sorteio.
    DEPTH = FRAGCOORD.z + (FRONT_FACING ? 0.0 : .0001);
}
"""

# Compara o que se vê entre 35 cm e a altura dos olhos com o lugar por onde se passa.
func colisao():
    await comparar("casa",Rect2(-7.5,-12.5,19.5,13),24,Vector2(0,-4.4),1.2,.6)
    await comparar("fazenda",Rect2(-23.9,-28.9,45.8,46.8),14,Vector2(0,-4.4),30.0,6.0)
    # Só o lado de dentro da cerca do pátio, que faz parte da paisagem escondida.
    await comparar("feira",Rect2(-7.15,18.95,9.6,6.8),24,Vector2(.4,21),1.0,.4)

func comparar(nome,area,px,dentro,invisivel,atravessa):
    if DisplayServer.get_name() == "headless": return
    var medida = await medir(nome,area,px,dentro)
    # Um erro no meio da medição devolve nulo e não encerra o teste sozinho.
    conferir(medida != null,"A medição de "+nome+" não terminou")
    if medida == null: return
    print("%s  parede invisível %.1f m²  atravessa objeto %.1f m²  isolada %.1f m²" % [nome,medida[0],medida[1],medida[2]])
    conferir(medida[0] <= invisivel,"Parede invisível demais em "+nome)
    conferir(medida[1] <= atravessa,"Objetos sem contorno em "+nome)
    conferir(medida[2] < .5,"Área sem saída em "+nome)

func apertar(texto):
    for b in jogo.find_children("*","Button",true,false):
        if b.text == texto and b.is_visible_in_tree(): b.pressed.emit()
    await esperar(4)

# Um galpão cheio, um campo, um silo e uma torre, escritos na gravação. A busca parte do corredor do galpão.
func construcoes():
    await tocar(KEY_ESCAPE)
    await apertar("Salvar")
    var arquivo = gravacao.path_join("partida08.json")
    var maquinas = []
    var vagas = [[4,-38,-7,2],[4,-42,-7,2],[5,-46,-7,2],[9,-50,-7,2],[5,-40,-1,0],[9,-48,-1,0]]
    for i in vagas.size():
        var v = vagas[i]
        maquinas.append('{"Id":%d,"Tipo":%d,"Local":{"X":%d,"Z":%d,"Giro":%d},"Galpao":1}' % [i+2,v[0],v[1],v[2],v[3]])
    maquinas.append('{"Id":8,"Tipo":7,"Local":{"X":-28,"Z":-18,"Giro":2}}')
    maquinas.append('{"Id":9,"Tipo":6,"Local":{"X":-28,"Z":-8,"Giro":2}}')
    var texto = FileAccess.get_file_as_string(arquivo).replace('"Construida":false','"Construida":true')
    texto = texto.replace('"Industria":{"Maquinas":[],"Galpoes":[],"Lavouras":[]','"Industria":{"Maquinas":[%s],"Galpoes":[{"Id":1,"Local":{"X":-44,"Z":-4,"Giro":2}}],"Lavouras":[{"Id":10,"X":-48,"Z":-24,"Largura":12,"Fundura":8,"Canto":0}]' % ",".join(maquinas))
    var antigo = RegEx.create_from_string('("Industria":[{].*?"ProximoId":)\\d+')
    texto = antigo.sub(texto,"${1}11")
    var arq = FileAccess.open(arquivo,FileAccess.WRITE)
    arq.store_string(texto)
    arq.close()
    await apertar("Voltar ao menu")
    await apertar("Continuar")
    exterior.Visitar(Vector2(-44,3)-CASA,0,0)
    # A porta do galpão, o corredor entre as máquinas e a volta por outro lado.
    for p in [["o corredor do galpão",-44,-4],["o balcão de chegada",-51,-3.6],["o balcão de saída",-37,-3.6],["o corredor do galpão",-44,-4],["a calçada",-44,3]]:
        await andar(Vector2(p[1],p[2]),p[0])
    conferir(exterior.NoGalpao == 1,"O galpão não apareceu na partida")
    exterior.Visitar(Vector2(-31,3.4)-CASA,48,2)
    await foto("construcoes")
    # Restam as bandejas das máquinas e a calha do campo, que se atravessam como as esteiras.
    await comparar("construcoes",Rect2(-56,-28,34,32),14,Vector2(-44,-4),3.0,3.5)

# A caminhada da entrada até a loja, pela porteira. Depois, os oito enfeites, de frente e de lado, escritos na gravação.
func enfeites():
    exterior.Visitar(Vector2(0,15)-CASA,180,0)
    for p in [["o pátio",.7,19.5],["o balcão da loja",.7,23.4],["a volta ao pátio",.7,19.5],["a entrada",0,15]]: await andar(Vector2(p[1],p[2]),p[0])
    await tocar(KEY_ESCAPE)
    await apertar("Salvar")
    var arquivo = gravacao.path_join("partida08.json")
    var postos = []
    for tipo in 8:
        for giro in 2: postos.append('{"Tipo":%d,"Local":{"X":%d,"Z":%d,"Giro":%d}}' % [tipo,-60+3*tipo,5*giro-1,giro])
    var antes = '"Decoracao":{"Estoque":{},"Postos":[]}'
    var texto = FileAccess.get_file_as_string(arquivo)
    conferir(antes in texto,"A gravação mudou de formato")
    var arq = FileAccess.open(arquivo,FileAccess.WRITE)
    arq.store_string(texto.replace(antes,'"Decoracao":{"Estoque":{},"Postos":[%s]}' % ",".join(postos)))
    arq.close()
    await apertar("Voltar ao menu")
    await apertar("Continuar")
    exterior.Visitar(Vector2(-49.5,8.6)-CASA,0,-8)
    await foto("enfeites")
    # Os vasinhos do lampião ficam na altura do ombro, e as pedras, embaixo dos pés.
    await comparar("enfeites",Rect2(-62,-4,26,11),24,Vector2(-49.5,1.5),.2,.2)

func medir(nome,area,px,dentro):
    var w = int(area.size.x*px)
    var h = int(area.size.y*px)
    var vista = SubViewport.new()
    vista.size = Vector2i(w,h)
    vista.use_hdr_2d = true
    vista.world_3d = root.world_3d
    vista.render_target_update_mode = SubViewport.UPDATE_ALWAYS
    root.add_child(vista)
    var alto = Camera3D.new()
    alto.projection = Camera3D.PROJECTION_ORTHOGONAL
    alto.size = area.size.y
    alto.near = .01
    alto.far = 60
    alto.environment = Environment.new()
    alto.environment.background_mode = Environment.BG_COLOR
    alto.environment.background_color = Color.BLACK
    vista.add_child(alto)
    alto.rotation_degrees = Vector3(-90,0,0)
    alto.make_current()
    var shader = Shader.new()
    shader.code = FORMAS
    var tinta = ShaderMaterial.new()
    tinta.shader = shader
    tinta.set_shader_parameter("area",Vector4(area.position.x,area.position.y,area.size.x,area.size.y))
    # O pórtico do campo se move e não prende quem está no trigo.
    # Capim, trigo, flores, paisagem distante e Mochis não seguram o passeio. O jogador contorna os Mochis.
    var soltos = [exterior.get_node_or_null("Paisagem"),jogo.get_node("Casa/SalaDosPets/Mochis"),jogo.get_node("Casa/SalaDosPets/Novelo")]
    var escondidos = []
    var formas = []
    for m in jogo.find_children("*","GeometryInstance3D",true,false):
        # O estúdio das miniaturas vive em outro mundo e some nos primeiros quadros.
        if not m.is_visible_in_tree() or m.get_world_3d() != root.world_3d: continue
        var solto = str(m.name).begins_with("Mato") or m.name == "Trigo" or m.get_parent().name in ["Portico","Molinete"]
        for g in soltos: solto = solto or g != null and g.is_ancestor_of(m)
        # Quem nada atravessa a água, as folhas, as plantas e o que há no fundo. A prainha segura o passo.
        var lagoa = exterior.get_node_or_null("Lagoa")
        if lagoa != null and lagoa.is_ancestor_of(m): solto = m.name != "Prainha"
        if solto:
            escondidos.append(m)
            m.visible = false
        else: formas.append(m)
    var terreno = exterior.get_node_or_null("Chao")
    if terreno == null: # Nome anterior à V0.29.
        for m in formas:
            if m is MeshInstance3D and m.mesh is ArrayMesh and m.get_parent() == exterior and m.get_aabb().size.x > 200: terreno = m
    conferir(terreno != null,"Terreno não encontrado")
    var centro = area.get_center()
    var originais = {}
    for m in formas:
        originais[m] = m.material_override
        m.material_override = tinta
        if m != terreno: m.visible = false
    tinta.set_shader_parameter("chao",true)
    alto.position = Vector3(centro.x,40,centro.y)
    await esperar(3)
    await RenderingServer.frame_post_draw
    var alturas = ImageTexture.create_from_image(vista.get_texture().get_image())
    tinta.set_shader_parameter("alturas",alturas)
    tinta.set_shader_parameter("chao",false)
    for m in formas:
        m.visible = true
    # Fora das encostas, o corte fica na altura dos olhos.
    alto.position.y = 1.6 if nome == "casa" else 1.75
    await esperar(3)
    await RenderingServer.frame_post_draw
    var plano = vista.get_texture().get_image()
    alto.position.y = 4.2
    await esperar(3)
    await RenderingServer.frame_post_draw
    var encosta = vista.get_texture().get_image()
    var chao = alturas.get_image()
    for m in formas: m.material_override = originais[m]
    for m in escondidos: m.visible = true
    vista.queue_free()
    var cheio = PackedByteArray()
    var livre = PackedByteArray()
    cheio.resize(w*h)
    livre.resize(w*h)
    for j in h:
        for i in w:
            var base = chao.get_pixel(i,j).r*10-2
            var p = area.position+Vector2(i+.5,j+.5)/px
            # O celeiro é uma casca fechada, com paredes sem espessura vistas de cima.
            var celeiro = (p-Vector2(16,-6)).rotated(-.13)
            cheio[j*w+i] = 1 if abs(celeiro.x) < 3.6 and abs(celeiro.y) < 4.1 or (encosta if base > 1.4 else plano).get_pixel(i,j).r > .5 else 0
            livre[j*w+i] = 1 if exterior.Livre(p) else 0
    var perto = cheio.duplicate()
    var onda = []
    for k in w*h: if cheio[k]: onda.append(k)
    for passo in int(.46*px):
        var nova = []
        for k in onda:
            var i = k%w
            for q in [k-1 if i > 0 else -1,k+1 if i < w-1 else -1,k-w,k+w]:
                if q >= 0 and q < w*h and not perto[q]:
                    perto[q] = 1
                    nova.append(q)
        onda = nova
    var visto = PackedByteArray()
    visto.resize(w*h)
    var inicio = (dentro-area.position)*px
    var fila = [int(inicio.y)*w+int(inicio.x)]
    visto[fila[0]] = 1
    var n = 0
    while n < fila.size():
        var k = fila[n]
        n += 1
        var i = k%w
        for q in [k-1 if i > 0 else -1,k+1 if i < w-1 else -1,k-w,k+w]:
            if q >= 0 and q < w*h and livre[q] and not visto[q]:
                visto[q] = 1
                fila.append(q)
    # Só incomoda a parede invisível alcançável pela vista. O miolo de uma construção fechada não conta.
    var exposto = visto.duplicate()
    n = 0
    while n < fila.size():
        var k = fila[n]
        n += 1
        var i = k%w
        for q in [k-1 if i > 0 else -1,k+1 if i < w-1 else -1,k-w,k+w]:
            if q >= 0 and q < w*h and not livre[q] and not cheio[q] and not exposto[q]:
                exposto[q] = 1
                fila.append(q)
    var mapa = Image.create(w,h,false,Image.FORMAT_RGB8)
    var soma = [0,0,0]
    for k in w*h:
        var cor = Color("2c4a3a") if livre[k] else Color("6b6b6b")
        if cheio[k]: cor = Color("d8c9a0")
        if exposto[k] and not livre[k] and not perto[k]:
            cor = Color("e0483a")
            soma[0] += 1
        elif livre[k] and cheio[k]:
            cor = Color("ffd23a")
            soma[1] += 1
        elif livre[k] and not visto[k]:
            cor = Color("3a5fd0")
            soma[2] += 1
        mapa.set_pixel(k%w,k/w,cor)
    mapa.save_png(pasta.path_join("colisao-"+nome+".png"))
    return soma.map(func(v): return v/float(px*px))
