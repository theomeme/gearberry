extends "solar.gd"

# A feira da porteira e o lago, usados como na partida. Casos: feira e lago. Com --fixed-fps 20.

const MORANGO=8
const PAO=11

func iniciar():
    var args=await preparar()
    await clicar("Explorar fazenda")
    if "lago" in args: await testar_lago()
    else: await testar_feira()

func olhos(): return root.get_camera_3d().global_position

func hud(bloco,qual=0):
    var textos=jogo.get_node("Casa/Fazenda/HudPasseio/"+bloco).find_children("*","Label",true,false)
    return textos[qual].text if jogo.get_node("Casa/Fazenda/HudPasseio/"+bloco).visible else ""

# A gravação inteira, com o lugar do jogador. Volta ao jogo em seguida.
func gravado():
    await salvar()
    var dados=JSON.parse_string(FileAccess.get_file_as_string(pasta.path_join("partida08.json")))
    await clicar("Retomar")
    return dados.Solar

func reabrir():
    await clicar("Voltar ao menu")
    await clicar("Continuar")

# Anda para a frente por alguns quadros, mesmo que algo esteja no caminho.
func insistir(quadros):
    segurar(KEY_W,true)
    await esperar(quadros)
    segurar(KEY_W,false)
    await esperar()

# A única linha do painel que quebra em duas é a dica, onde também aparecem as respostas.
func dica():
    for texto in comando("Encomendas").find_children("*","Label",true,false): if texto.autowrap_mode!=TextServer.AUTOWRAP_OFF: return texto.text
    return ""

func freguesa(numero,itens,relogio,lugar=0):
    return {"Numero":numero,"Lugar":lugar,"Itens":itens.map(func(i): return {"Tipo":i[0],"Pede":i[1],"Tem":0}),"Relogio":relogio,"Saida":null,"Pago":0}

func item(tipo,z): return {"Tipo":tipo,"Posicao":{"X":-1,"Z":z},"Alto":false,"Parada":false}

func testar_feira():
    # Antes de haver comida para vender, a barraca explica o que falta.
    await legivel("Passeio")
    tecla(KEY_O)
    await esperar()
    var quadro=comando("Encomendas")
    conferir(quadro.is_visible_in_tree() and comando("Entregar").disabled and not comando("Dispensar").is_visible_in_tree(),"A feira fechada aceita entrega")
    await legivel("Feira fechada")
    await salvar("Encomendas")
    # Uma torre produz morangos, um freguês está a caminho com um pedido de pães e outro de morangos.
    await regravar(func(f):
        f.Bolsa.Itens={"Pao":5}
        f.Bolsa.Construida=true
        f.Industria.ProximoId=3
        f.Industria.Maquinas=[{"Id":1,"Tipo":6,"Local":{"X":-30,"Z":-3,"Giro":2},"Vidro":false,"Progresso":0,"Saida":0,"Entrada":{}}]
        f.Feira={"Banca":{},"Fregueses":[freguesa(4,[[PAO,4],[MORANGO,2]],6)],"Aberta":true,"Espera":20,"Vez":0,"Pedidos":4,"Entregas":3,"NoPrazo":2,"Ganho":60})
    conferir(not paused,"A feira do teste não abriu")
    # A esteira é traçada de cima até a porta da barraca, como em qualquer máquina.
    tecla(KEY_SPACE)
    tecla(KEY_B)
    await parada()
    await abrir_rede(KEY_L)
    for p in [Vector2(0,10),Vector2(0,12),Vector2(-1,12),Vector2(-1,17)]:
        clique(ponto_rede(p.x,p.y))
        await esperar(1)
    await legivel("Esteira até a feira")
    tecla(KEY_ESCAPE)
    await parada()
    tecla(KEY_B)
    await esperar()
    conferir(root.get_camera_3d().name=="Olhar","B não voltou ao passeio")
    await salvar()
    await regravar(func(f):
        conferir(f.Industria.Canos.size()==8,"A esteira até a porteira não ficou pronta "+str(f.Industria.Canos))
        f.Industria.Volumes=[item(MORANGO,12),item(MORANGO,14)])
    conferir(not paused,"A partida com a esteira não abriu")
    # O portão da fazenda está aberto. Quem sai por ele chega à barraca sem salto.
    andar_ate(Vector2(1,14),180,-4)
    await esperar()
    conferir(hud("Objetivo")!="Feira da porteira","A feira começa antes da porteira")
    var antes=olhos()
    await mover(KEY_W,func(): return olhos().z>21)
    conferir(olhos().z>21 and olhos().x>.3 and hud("Objetivo")=="Feira da porteira","Do outro lado da porteira "+str(olhos()))
    # O pátio tem fim, e a cerca segura quem insiste.
    await insistir(40)
    conferir(olhos().z>25 and olhos().z<26,"O jogador saiu do pátio "+str(olhos()))
    tecla(KEY_SPACE)
    tecla(KEY_O)
    await esperar()
    await clicar("F   Ir à feira")
    conferir(not quadro.is_visible_in_tree() and olhos().z>20 and olhos().z<22,"F deveria levar ao balcão")
    var chegou=func(): return "/4 pães" in hud("Interacao",1)
    for i in 200:
        if chegou.call(): break
        await process_frame
    conferir(chegou.call(),"O freguês não chegou ao balcão: "+hud("Interacao",1))
    await legivel("Freguês no balcão")
    # Os dois morangos vêm sozinhos pela esteira. Os pães saem das mãos do jogador.
    for i in 400:
        if "2/2 morangos" in hud("Interacao",1): break
        await process_frame
    conferir("0/4 pães" in hud("Interacao",1) and "2/2 morangos" in hud("Interacao",1),"Cesta com a esteira: "+hud("Interacao",1))
    tecla(KEY_O)
    await legivel("Encomendas")
    tecla(KEY_O)
    await esperar()
    var creditos=(await gravado()).Fazenda.Creditos
    tecla(KEY_E)
    await esperar()
    # Quatro pães e dois morangos valem 20, e a gorjeta é metade.
    conferir("+30 créditos" in hud("Aviso"),"Aviso da venda: "+hud("Aviso"))
    var solar=await gravado()
    var f=solar.Fazenda
    conferir(f.Creditos==creditos+30 and f.Bolsa.Itens.Pao==1 and f.Feira.Entregas==4 and f.Feira.NoPrazo==3 and f.Feira.Ganho==90,"Venda "+str(f.Feira))
    # A partida guarda quem está fora da cerca, com um Z que as versões anteriores também aceitam.
    var p=solar.Passeio
    conferir(p.Z==18 and p.Alem>2 and p.Alem<4 and p.Fundo==0,"Lugar gravado "+str(p))
    antes=olhos()
    await salvar()
    await regravar(func(g):
        g.Feira.Fregueses=[freguesa(5,[[PAO,3]],30),freguesa(6,[[PAO,2]],2,1)]
        g.Feira.Pedidos=6)
    conferir(not paused and olhos().distance_to(antes)<.02,"A partida reabriu em %s, não em %s" % [olhos(),antes])
    # Entrega parcial, e a cesta devolvida quando o freguês é dispensado.
    tecla(KEY_E)
    await esperar()
    tecla(KEY_O)
    await esperar()
    conferir(comando("Entregar").disabled,"Entrega sem nada no inventário")
    await legivel("Dois fregueses")
    clique(comando("Dispensar").get_global_rect().get_center())
    # A fazenda continua a produzir, e a resposta precisa ficar tempo bastante para ser lida.
    await esperar(50)
    conferir("1 item da cesta voltou para o inventário" in dica(),"A resposta sumiu do painel: "+dica())
    await legivel("Freguês dispensado")
    await esperar(50)
    conferir(not "voltou" in dica(),"A resposta não deu lugar à dica: "+dica())
    tecla(KEY_ESCAPE)
    await esperar()
    conferir(not paused and not quadro.is_visible_in_tree(),"Esc não fechou as encomendas")
    f=(await gravado()).Fazenda
    conferir(f.Bolsa.Itens.Pao==1 and f.Feira.Fregueses[0].Saida!=null and f.Feira.Fregueses[0].Pago==0 and f.Feira.Entregas==4,"Dispensa "+str(f.Feira.Fregueses))
    # Ninguém atravessa um freguês.
    var quem=jogo.get_node("Casa/Exterior/Feira/Freguês2").get_child(0)
    for i in 260:
        if quem.is_visible_in_tree() and quem.global_position.x<-2.4: break
        await process_frame
    await esperar(20)
    conferir(quem.is_visible_in_tree() and quem.global_position.x<-2.4,"O segundo freguês não chegou "+str(quem.global_position))
    var alvo=Vector2(quem.global_position.x,quem.global_position.z)
    andar_ate(alvo+Vector2(1.6,0),90,-20)
    await esperar()
    await insistir(40)
    conferir(Vector2(olhos().x,olhos().z).distance_to(alvo)>.45,"O jogador atravessou o freguês")
    await terminar("Feira OK, esteira até a porteira, entrega na mão, gorjeta, dispensa e retomada no pátio")

func altura_dos_olhos(): return olhos().y

func testar_lago():
    # Pela trilha da casa: a água sobe pelo corpo até ele boiar.
    andar_ate(Vector2(5.5,8.8),-106,0)
    await esperar()
    conferir(abs(altura_dos_olhos()-1.55)<.05 and hud("Objetivo")!="Lago da fazenda","Antes da margem")
    segurar(KEY_W,true)
    var vistos=[]
    var anterior=olhos()
    var passos=[]
    for i in 90:
        await process_frame
        var agora=olhos()
        conferir(agora.y>-.21 and abs(agora.y-anterior.y)<.2,"Os olhos saltaram ou afundaram sem mergulhar "+str(agora))
        passos.append(Vector2(agora.x-anterior.x,agora.z-anterior.z).length()*20)
        anterior=agora
        var linha=hud("Objetivo",1)
        if hud("Objetivo")=="Lago da fazenda" and not linha in vistos: vistos.append(linha)
        if agora.x>13: break
    segurar(KEY_W,false)
    conferir(vistos==["Entre na água para nadar","Ainda dá pé. O fundo desce para o meio","Segure C para ver o fundo"],"Etapas da entrada "+str(vistos))
    conferir(passos.max()>3.1 and passos[-2]>1.6 and passos[-2]<2.2,"Nadar deveria render pouco mais da metade do passo: %.2f e %.2f m/s" % [passos.max(),passos[-2]])
    await esperar(10)
    conferir(abs(altura_dos_olhos()-.04)<.02,"Boiando a "+str(altura_dos_olhos()))
    await legivel("Lago")
    # De cima, o marcador do jogador fica sobre a água.
    var lugar=olhos()
    tecla(KEY_B)
    await parada()
    var voce=jogo.find_child("Voce",true,false)
    conferir(voce.is_visible_in_tree() and absf(voce.global_position.y+.22)<.05,"O marcador não ficou na tona "+str(voce.global_position))
    tecla(KEY_B)
    await esperar()
    conferir(olhos().distance_to(lugar)<.05,"A vista de cima tirou o jogador do lugar")
    # C leva ao fundo sem limite de fôlego, e soltar traz de volta.
    segurar(KEY_C,true)
    await esperar(60)
    var fundo=altura_dos_olhos()
    conferir(fundo<-1.7 and hud("Objetivo",1)=="Solte C para voltar à superfície","Mergulho até "+str(fundo))
    conferir(root.get_camera_3d().environment.fog_enabled and jogo.get_node("Casa/Exterior/Lagoa/Mergulho").visible,"Debaixo da água deveria haver névoa e véu")
    await legivel("Mergulho")
    await esperar(600)
    conferir(abs(altura_dos_olhos()-fundo)<.05,"Meio minuto embaixo deveria ser possível")
    # A partida guarda a profundidade. Reaberta, começa no mesmo ponto e sobe se C não estiver presa.
    segurar(KEY_C,false)
    segurar(KEY_C,true)
    var solar=await gravado()
    conferir(solar.Passeio.Fundo>1.5 and solar.Passeio.Alem==0,"Mergulho gravado "+str(solar.Passeio))
    segurar(KEY_C,false)
    lugar=olhos()
    await salvar()
    await clicar("Voltar ao menu")
    await clicar("Continuar")
    conferir(Vector2(olhos().x,olhos().z).distance_to(Vector2(lugar.x,lugar.z))<.05 and altura_dos_olhos()<-1,"Reaberta em %s, gravada em %s" % [olhos(),lugar])
    await esperar(90)
    conferir(abs(altura_dos_olhos()-.04)<.02,"A volta à tona parou em "+str(altura_dos_olhos()))
    # Uma gravação da V0.31 não traz os campos novos.
    await salvar()
    var arquivo=pasta.path_join("partida08.json")
    var texto=FileAccess.get_file_as_string(arquivo)
    for campo in ["Alem","Fundo"]: texto=RegEx.create_from_string(",\"%s\":-?[0-9.eE+-]+" % campo).sub(texto,"")
    conferir(not "\"Alem\"" in texto and not "\"Fundo\"" in texto,"Campos novos na gravação antiga")
    var arq=FileAccess.open(arquivo,FileAccess.WRITE)
    arq.store_string(texto)
    arq.close()
    await reabrir()
    conferir(not paused and abs(altura_dos_olhos()-.04)<.02,"Partida sem os campos novos em "+str(olhos()))
    # Do meio para a praia do norte, o fundo sobe e o corpo volta a andar.
    andar_ate(Vector2(13,10.5),0,0)
    await mover(KEY_W,func(): return olhos().z<5)
    await esperar(5)
    conferir(olhos().z<5 and abs(altura_dos_olhos()-1.55)<.1 and hud("Objetivo")!="Lago da fazenda","Saída pela praia em "+str(olhos()))
    # Os atalhos tiram da água de uma vez, e Espaço continua parando o tempo.
    andar_ate(Vector2(13,11),0,0)
    await esperar()
    conferir(altura_dos_olhos()<.1,"O atalho deveria começar boiando")
    tecla(KEY_1)
    await esperar()
    conferir(altura_dos_olhos()>1.4,"O atalho levou os olhos da água para a terra")
    await terminar("Lago OK, entrada pela trilha, nado a %.1f m/s, mergulho a %.1f m, retomada no fundo e saída pela praia" % [passos[-2],-.22-fundo])
