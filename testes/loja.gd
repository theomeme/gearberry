extends "construcoes.gd"

# A loja da feira e a página de enfeites das obras, usadas como na partida.
# Casos: compra, enfeites, esteiras e chuva. Com --fixed-fps 20.

const NOMES=["Pedras","Cerca","Vaso","Banco","Lampiao","Arco","Chafariz","Estatua"]

func iniciar():
    var args=await preparar()
    await clicar("Explorar fazenda")
    if "enfeites" in args: await testar_enfeites()
    elif "esteiras" in args: await testar_desvios()
    elif "chuva" in args: await testar_chuva()
    else: await testar_compra()

func olhos(): return root.get_camera_3d().global_position

func vitrine(): return comando("Vitrine")

# A única linha do painel que quebra em duas é a dica, onde também aparecem as respostas.
func resposta():
    for texto in vitrine().find_children("*","Label",true,false): if texto.autowrap_mode!=TextServer.AUTOWRAP_OFF: return texto.text
    return ""

func estocar(estoque,postos=[],creditos=0):
    await salvar()
    await regravar(func(f):
        f.Creditos=creditos
        f.Decoracao={"Estoque":estoque,"Postos":postos})
    conferir(not paused,"A fazenda com enfeites não abriu")

func adorno(tipo,x,z,giro=0): return {"Tipo":NOMES.find(tipo),"Local":{"X":x,"Z":z,"Giro":giro}}

# Os enfeites gravados de um tipo, como pontos do terreno.
func pontos(d,tipo): return d.Postos.filter(func(a): return a.Tipo==NOMES.find(tipo)).map(func(a): return Vector2(a.Local.X,a.Local.Z))

func guardados(d,tipo): return int(d.Estoque.get(tipo,0))

# Abre as obras de cima na ficha do enfeite.
func enfeitar(tipo):
    if not do_alto():
        tecla(KEY_B)
        await parada()
    if not comando("BarraObras").is_visible_in_tree(): await abrir_rede(KEY_N)
    await escolher(tipo)
    await parada()

func por(p):
    await sobre(p)
    clique(chao(p))
    await esperar()

# O cursor percorre o caminho em alguns quadros, com o botão apertado.
func riscar(caminho,quadros=6):
    await sobre(caminho[0])
    botao_esquerdo(chao(caminho[0]),true)
    await esperar(1)
    for i in caminho.size()-1:
        for k in quadros:
            var p=caminho[i].lerp(caminho[i+1],(k+1.0)/quadros)
            apontar(chao(p),Vector2.ONE,MOUSE_BUTTON_MASK_LEFT)
            await esperar(1)
    botao_esquerdo(chao(caminho[-1]),false)
    await esperar()

func testar_compra():
    andar_ate(Vector2(-.1,23.1),-90,-9)
    await esperar()
    conferir(interacao()=="Loja de enfeites","A loja não entrou em foco: "+interacao())
    await legivel("Ficha da loja")
    tecla(KEY_E)
    await esperar()
    conferir(vitrine().is_visible_in_tree() and not jogo.get_node("Casa/Fazenda/HudPasseio").is_visible_in_tree(),"E não abriu a loja")
    await legivel("Loja sem compras")
    await foto("loja")
    # A partida começa com 45 créditos: um vaso pela tecla, uma pedra pelo botão e cinco cercas com Shift.
    tecla(KEY_3)
    await esperar()
    conferir("Vaso de flores: 1 no estoque" in resposta(),"Compra pela tecla: "+resposta())
    await ferramenta("ComprarPedras")
    segurar(KEY_SHIFT,true)
    await ferramenta("ComprarCerca")
    segurar(KEY_SHIFT,false)
    conferir("Cerca branca: 5 no estoque" in resposta(),"Compra de cinco: "+resposta())
    await legivel("Loja com compras")
    # Falta crédito para tudo. O botão diz quanto, e a tecla também.
    conferir(comando("ComprarEstatua").disabled and comando("ComprarEstatua").text=="Faltam 249 cr","Botão sem créditos: "+comando("ComprarEstatua").text)
    tecla(KEY_8)
    await esperar()
    conferir("Faltam 249 créditos" in resposta(),"Compra sem créditos: "+resposta())
    await legivel("Loja sem créditos")
    var f=await salvar("Vitrine")
    conferir(f.Creditos==1 and f.Decoracao.Postos.is_empty() and guardados(f.Decoracao,"Vaso")==1 and guardados(f.Decoracao,"Pedras")==1 and guardados(f.Decoracao,"Cerca")==5,
        "Depois das compras: %s créditos e %s" % [f.Creditos,f.Decoracao])
    await clicar("Voltar ao menu")
    await clicar("Continuar")
    conferir(interacao()=="Loja de enfeites","A partida não voltou à loja")
    # A devolução paga o mesmo preço. Com Shift, leva o que houver até cinco.
    tecla(KEY_E)
    await esperar()
    await ferramenta("DevolverCerca")
    conferir("+6 créditos" in resposta(),"Devolução: "+resposta())
    segurar(KEY_SHIFT,true)
    await ferramenta("DevolverCerca")
    segurar(KEY_SHIFT,false)
    conferir("+24 créditos" in resposta() and comando("DevolverCerca").disabled,"Devolução de quatro: "+resposta())
    # O leva aos pedidos, e N, ao terreno, com o que houver no estoque.
    tecla(KEY_O)
    await esperar()
    conferir(comando("Encomendas").is_visible_in_tree() and not vitrine().is_visible_in_tree(),"O não trocou a loja pelos pedidos")
    tecla(KEY_O)
    await esperar()
    tecla(KEY_E)
    await esperar()
    tecla(KEY_3)
    await clicar("N   Colocar na fazenda")
    await parada()
    conferir(do_alto() and not vitrine().is_visible_in_tree() and "Vaso de flores: 2 no estoque" in dica(),"N não levou o vaso ao terreno: "+dica())
    tecla(KEY_7)
    await esperar()
    conferir("120 créditos na loja" in dica(),"Chafariz sem estoque: "+dica())
    tecla(KEY_O)
    await esperar()
    conferir(not do_alto() and vitrine().is_visible_in_tree() and olhos().z>22,"O não voltou à loja em "+str(olhos()))
    f=await salvar("Vitrine")
    conferir(f.Creditos==21 and guardados(f.Decoracao,"Vaso")==2 and guardados(f.Decoracao,"Cerca")==0,"Depois das devoluções: %s créditos e %s" % [f.Creditos,f.Decoracao])
    # Longe do balcão, mas ainda no pátio, N também leva à vista de cima. Sem chafariz no estoque, a mão fica com o primeiro que houver.
    await clicar("Retomar")
    andar_ate(Vector2(-1,21),0,0)
    await esperar()
    conferir(interacao()!="Loja de enfeites","O jogador deveria estar de costas para a loja")
    tecla(KEY_N)
    await parada()
    conferir(do_alto() and "Pedras de caminho: 1 no estoque" in dica(),"N no pátio: "+dica())
    tecla(KEY_O)
    await esperar()
    await salvar("Vitrine")
    # O limite conta tudo o que foi comprado.
    await clicar("Retomar")
    await estocar({"Pedras":396},[adorno("Vaso",3,9),adorno("Vaso",3,11)],5000)
    tecla(KEY_E)
    await esperar()
    segurar(KEY_SHIFT,true)
    tecla(KEY_1)
    segurar(KEY_SHIFT,false)
    await esperar()
    conferir("Limite de 400" in resposta(),"Cinco além do limite: "+resposta())
    tecla(KEY_1); tecla(KEY_1); tecla(KEY_1)
    await esperar()
    conferir("Limite de 400" in resposta() and comando("ComprarPedras").text=="Limite atingido","Limite: "+resposta())
    await legivel("Loja no limite")
    f=await salvar("Vitrine")
    conferir(f.Creditos==4992 and guardados(f.Decoracao,"Pedras")==398,"No limite: %s créditos e %s" % [f.Creditos,f.Decoracao.Estoque])
    await terminar("Loja OK, compra por tecla, botão e Shift, falta de créditos, devolução, pedidos, terreno e limite")

func testar_enfeites():
    await estocar({"Pedras":40,"Cerca":20,"Vaso":3,"Banco":2,"Lampiao":2,"Arco":1,"Chafariz":1,"Estatua":1})
    # A pé. Q dá a volta nas três páginas, e a prévia continua aberta enquanto houver outro vaso.
    andar_ate(Vector2(3,12),0,-24)
    await esperar()
    tecla(KEY_N)
    await escolher("Vaso")
    await legivel("Enfeites a pé")
    conferir("Colocar vaso de flores" in situacao(),"Prévia a pé: "+situacao())
    await foto("a-pe")
    tecla(KEY_E)
    await esperar()
    conferir(jogo.get_node("Casa/Fazenda/Posicionamento").visible and "Já há um enfeite" in situacao() and "Guardar" in situacao(),"Depois do primeiro vaso: "+situacao())
    tecla(KEY_DELETE)
    await esperar()
    conferir("Colocar vaso" in situacao(),"Del não guardou o vaso: "+situacao())
    tecla(KEY_E)
    await escolher("Chafariz")
    andar_ate(Vector2(3.5,13.5),0,-24)
    await esperar()
    andar_ate(Vector2(-3.5,14),0,-24)
    await esperar()
    var f=await na_gravacao()
    conferir(pontos(f.Decoracao,"Vaso").size()==1 and guardados(f.Decoracao,"Vaso")==2 and f.Creditos==0,"Vaso a pé "+str(f.Decoracao))

    # De cima, no campo aberto do oeste, com tudo no estoque de novo.
    await estocar({"Pedras":40,"Cerca":20,"Vaso":3,"Banco":2,"Lampiao":2,"Arco":1,"Chafariz":1,"Estatua":1},[adorno("Vaso",-45,-2)])
    await enfeitar("Chafariz")
    await legivel("Enfeites de cima")
    await por(Vector2(-45,-6))
    conferir("Chafariz" in dica() and "Clique para mover" in dica(),"O chafariz não ficou no lugar: "+dica())
    await sobre(Vector2(-41,-6))
    conferir("120 créditos na loja" in dica(),"Chafariz depois do último: "+dica())
    # Uma fila de cercas sai reta, mesmo com o cursor torto, e as pontas se encontram.
    await escolher("Cerca")
    await riscar([Vector2(-52,1),Vector2(-46,1.6),Vector2(-42,.6)])
    # Uma trilha de pedras segue o caminho do cursor.
    await escolher("Pedras")
    await riscar([Vector2(-52,-1),Vector2(-49,-1),Vector2(-49,-9)],10)
    await foto("filas")
    f=await na_gravacao()
    var cercas=pontos(f.Decoracao,"Cerca")
    conferir(cercas==[Vector2(-52,1),Vector2(-50,1),Vector2(-48,1),Vector2(-46,1),Vector2(-44,1),Vector2(-42,1)],"Fila de cercas "+str(cercas))
    var trilha=pontos(f.Decoracao,"Pedras")
    conferir(trilha.size()==12 and trilha[0]==Vector2(-52,-1) and trilha[-1]==Vector2(-49,-9),"Trilha "+str(trilha))
    conferir(guardados(f.Decoracao,"Cerca")==14 and guardados(f.Decoracao,"Pedras")==28 and guardados(f.Decoracao,"Chafariz")==0,"Estoque depois das filas "+str(f.Decoracao.Estoque))
    # Um clique levanta e outro solta. Arrastar faz os dois de uma vez, e R gira.
    await enfeitar("Banco")
    var virado=int((await na_mao()).y)
    await por(Vector2(-45,-2))
    conferir("Vaso de flores: 4 no estoque" in dica(),"O vaso não veio para a mão: "+dica())
    await por(Vector2(-41,-4))
    # No meio do arraste, a dica fala do lugar novo.
    await sobre(Vector2(-45,-6))
    botao_esquerdo(chao(Vector2(-45,-6)),true)
    apontar(chao(Vector2(-38,-8)),Vector2.ONE,MOUSE_BUTTON_MASK_LEFT)
    await esperar()
    conferir("Chafariz" in dica() and "Solte para deixar aqui" in dica(),"Dica do arraste: "+dica())
    botao_esquerdo(chao(Vector2(-38,-8)),false)
    await esperar()
    await escolher("Banco")
    tecla(KEY_R)
    await por(Vector2(-45,-9))
    f=await na_gravacao()
    var d=f.Decoracao
    conferir(pontos(d,"Vaso")==[Vector2(-41,-4)] and pontos(d,"Chafariz")==[Vector2(-38,-8)],"Mudança de lugar "+str(d.Postos))
    var banco=d.Postos.filter(func(a): return a.Tipo==3)
    conferir(banco.size()==1 and int(banco[0].Local.Giro)==posmod(virado+1,4),"Banco girado %s, antes %d" % [banco,virado])
    # Del guarda, em qualquer página, e uma obra não cobre enfeite.
    await enfeitar("Vaso")
    await sobre(Vector2(-41,-4))
    tecla(KEY_DELETE)
    await esperar()
    conferir("Vaso de flores de volta ao estoque" in dica(),"Del não guardou: "+dica())
    await escolher("Trigo")
    await parada()
    await enquadrar_oeste()
    await sem_aviso()
    await sobre(Vector2(-45,-9))
    conferir("Banco de jardim" in dica() and "Guardar" in dica(),"Obra sobre um enfeite: "+dica())
    tecla(KEY_DELETE)
    await esperar()
    f=await na_gravacao()
    conferir(guardados(f.Decoracao,"Banco")==2 and guardados(f.Decoracao,"Vaso")==4 and f.Decoracao.Postos.size()==19,"Guardados com Del "+str(f.Decoracao.Estoque))

    # Onde não cabe, a dica diz por quê.
    await estocar(f.Decoracao.Estoque,[adorno("Chafariz",3,9.5)])
    await enfeitar("Vaso")
    for caso in [[Vector2(-4,3),"estrutura"],[Vector2(12,11),"seco"],[Vector2(-7.2,10.2),"árvore"],[Vector2(0,16.5),"passagem"],[Vector2(3,9.5),"Clique para mover"],[Vector2(5,18),"limites"]]:
        await sobre(caso[0])
        conferir(caso[1] in dica(),"Enfeite em %s: %s" % [caso[0],dica()])
    # Ninguém atravessa o chafariz, e as pedras ficam embaixo dos pés.
    tecla(KEY_ESCAPE)
    tecla(KEY_B)
    await esperar()
    conferir(not do_alto(),"Esc e B não voltaram ao passeio")
    andar_ate(Vector2(3,13),0,-10)
    await esperar()
    segurar(KEY_W,true)
    await esperar(50)
    segurar(KEY_W,false)
    conferir(abs(olhos().z-10.94)<.08,"O jogador parou a %.2f do chafariz" % (olhos().z-9.5))
    # Uma gravação da V0.32 não traz os enfeites.
    await salvar()
    await regravar(func(g): g.erase("Decoracao"))
    conferir(not paused,"A gravação sem enfeites não abriu")
    f=await salvar()
    conferir(f.Decoracao.Postos.is_empty() and f.Decoracao.Estoque.is_empty(),"A gravação antiga ganhou enfeites")
    await terminar("Enfeites OK, a pé e de cima, filas, mudança de lugar, giro, Del, recusas, colisão e gravação antiga")

# Posição e giro da prévia.
func na_mao():
    var previa=jogo.get_node("Casa/Exterior/PreviaEstufa")
    return Vector2(0,posmod(roundi(previa.rotation.y/(PI/2)),4))

func enquadrar_oeste():
    for i in 60:
        if livre(root.get_camera_3d().unproject_position(Vector3(-45,0,-9))) : return
        segurar(KEY_A,true)
        await esperar(2)
        segurar(KEY_A,false)
    await parada()

# Uma esteira passa por cima das pedras e contorna o resto. A da coleta, no alto, só desvia do lampião e do arco.
func testar_desvios():
    await estocar({"Vaso":1,"Pedras":1,"Lampiao":1},[adorno("Pedras",-12,12),adorno("Vaso",-12,14),adorno("Vaso",-9,6),adorno("Lampiao",-9,3)])
    # A rede das máquinas só abre com alguma instalada, e a da coleta, com a estufa pronta.
    await salvar()
    await regravar(func(g):
        g.Horta.Etapa=5
        g.Bolsa.Construida=true
        g.Industria.ProximoId=3
        g.Industria.Maquinas=[{"Id":2,"Tipo":3,"Local":{"X":-13,"Z":16,"Giro":0},"Vidro":false,"Progresso":0,"Saida":0,"Entrada":{}}])
    var chapas=func(f,a,b): return f.Industria.Canos.filter(func(c): return Rect2(a,b-a).grow(.1).has_point(Vector2(c.A.X,c.A.Z)) and Rect2(a,b-a).grow(.1).has_point(Vector2(c.B.X,c.B.Z))).size()
    await abrir_rede(KEY_L)
    await legivel("Esteiras e enfeites")
    clique(ponto_rede(-14,14))
    clique(ponto_rede(-10,14))
    await esperar(1)
    conferir("Há algo no caminho" in dica(),"A esteira atravessou o vaso: "+dica())
    tecla(KEY_ESCAPE)
    await abrir_rede(KEY_L)
    await esteira_mina([Vector2(-14,12),Vector2(-10,12)])
    await foto("esteiras")
    var f=await na_gravacao()
    conferir(chapas.call(f,Vector2(-14,14),Vector2(-10,14))==0 and chapas.call(f,Vector2(-14,12),Vector2(-10,12))==4,"Esteiras baixas "+str(f.Industria.Canos))
    # Sobre a esteira, só as pedras cabem.
    await enfeitar("Vaso")
    await sobre(Vector2(-11,12))
    conferir("esteira" in dica(),"O vaso coube na esteira: "+dica())
    await escolher("Pedras")
    await por(Vector2(-10.5,11.5))
    conferir("Clique para mover" in dica() or "Pedras" in dica(),"As pedras não couberam: "+dica())
    # A esteira da coleta passa por cima do vaso e desvia do lampião.
    await abrir_rede(KEY_V)
    clique(ponto_rede(-12,6))
    clique(ponto_rede(-6,6))
    await esperar(1)
    conferir(not "Há algo no caminho" in dica(),"O vaso barrou a esteira alta: "+dica())
    tecla(KEY_ESCAPE)
    await abrir_rede(KEY_V)
    clique(ponto_rede(-12,3))
    clique(ponto_rede(-6,3))
    await esperar(1)
    conferir("Há algo no caminho" in dica(),"A esteira alta atravessou o lampião: "+dica())
    await foto("coleta")
    f=await na_gravacao()
    conferir(chapas.call({"Industria":f.Esteiras},Vector2(-12,6),Vector2(-6,6))==6 and chapas.call({"Industria":f.Esteiras},Vector2(-12,3),Vector2(-6,3))==0,"Esteiras altas "+str(f.Esteiras.Canos))
    conferir(pontos(f.Decoracao,"Pedras").size()==2 and pontos(f.Decoracao,"Vaso").size()==2,"Enfeites "+str(f.Decoracao.Postos))
    await terminar("Desvios OK, esteiras baixas e altas, pedras, vaso e lampião")

func testar_chuva():
    await estocar({},[adorno("Lampiao",2.5,12),adorno("Lampiao",-2.5,12),adorno("Vaso",3,10)])
    var luzes=func(): return jogo.get_node("Casa/Exterior").find_children("*","OmniLight3D",true,false).filter(func(l): return l.is_visible_in_tree() and l.light_energy>0 and Vector2(l.global_position.x,l.global_position.z).distance_to(Vector2(2.5,12))<.6)
    andar_ate(Vector2(0,15),0,-4)
    await esperar()
    conferir(luzes.call().is_empty(),"O lampião deveria estar apagado no sol")
    await foto("sol")
    await salvar()
    await regravar(func(f): f.Tempo=84)
    await esperar(20)
    conferir(luzes.call().size()==1,"O lampião não acendeu na chuva")
    await foto("chuva")
    await terminar("Chuva OK, lampiões acesos")
