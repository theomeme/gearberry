extends "solar.gd"

# Escuta as saídas de som e confere o que cada tela, comando, máquina e cômodo toca.
# Casos: menu, comandos, maquinas, mundo, feira, loja e lago. Sem nome, roda os sete e cobra o catálogo inteiro. Com --fixed-fps 20.

# Um número no fim do arquivo é uma variação do mesmo som. Estes são sons próprios.
const PROPRIOS=["trovao1","trovao2","passaro6","novelo1","novelo2","ritmo1","ritmo3"]

static func nome_de(arquivo):
    var n=arquivo.resource_path.get_file().get_basename()
    return n if n in PROPRIOS else n.rstrip("0123456789")

# Cada toque cria uma reprodução nova. É ela que conta, e a saída fica livre em seguida.
class Microfone extends Node:
    var som
    var dono
    var antes={}
    var toques=[]
    var ouvidos={}

    func _ready(): process_mode=Node.PROCESS_MODE_ALWAYS

    func _process(_dt):
        if not is_instance_valid(som): return
        for p in som.get_children():
            if not p.has_method("has_stream_playback") or not p.has_stream_playback(): continue
            var id=p.get_stream_playback().get_instance_id()
            if antes.get(p.name)==id: continue
            antes[p.name]=id
            var n=dono.nome_de(p.stream)
            ouvidos[n]=true
            if p.name.begins_with("Motor") or p.name.begins_with("Fundo"): continue
            toques.append({nome=n,db=p.volume_db,pista=p.bus,onde=p.position if p is AudioStreamPlayer3D else null})
            if p is AudioStreamPlayer3D: p.stop()

var microfone=Microfone.new()

func iniciar():
    microfone.dono=self
    root.add_child(microfone)
    var args=await preparar()
    var casos=["menu","comandos","maquinas","mundo","feira","loja","lago"]
    var pedidos=casos.filter(func(c): return c in args)
    for caso in casos if pedidos.is_empty() else pedidos:
        await call("ouvir_"+caso)
        await recomecar()
        if falhou: break
    if not falhou and pedidos.is_empty(): cobrar_catalogo()
    await terminar("Som OK, %d sons do catálogo tocados em %s" % [microfone.ouvidos.size(),", ".join(casos if pedidos.is_empty() else pedidos)])

func abrir():
    jogo=load(ProjectSettings.get_setting("application/run/main_scene")).instantiate()
    jogo.get_node("Menu").Pasta=pasta
    root.add_child(jogo)
    microfone.antes.clear()
    microfone.toques.clear()
    microfone.som=jogo.get_node("Casa/Som")
    await esperar(8)

# Cada caso começa em um jogo recém-aberto, sem gravação.
func recomecar():
    jogo.free()
    for arquivo in ["partida08.json","preferencias.cfg"]: DirAccess.remove_absolute(pasta.path_join(arquivo))
    paused=false
    await abrir()

func cobrar_catalogo():
    var faltam={}
    for arquivo in DirAccess.get_files_at("res://Sons"):
        if not arquivo.ends_with(".wav.import"): continue
        var n=arquivo.trim_suffix(".wav.import")
        if not n in PROPRIOS: n=n.rstrip("0123456789")
        if not microfone.ouvidos.has(n): faltam[n]=true
    conferir(faltam.is_empty(),"Nada no jogo toca "+", ".join(faltam.keys()))

# --- Escuta ---

# Sons que o campo e as máquinas fazem por conta própria não respondem a um comando.
func resposta(certos):
    var nomes=[]
    for t in microfone.toques:
        var comando=t.pista in ["Efeitos","Interface"] and not t.nome.begins_with("passo_") and not t.nome.begins_with("porta_")
        if comando or t.nome in certos: nomes.append(t.nome)
    nomes.sort()
    return nomes

# Faz uma coisa e confere os sons que responderam a ela, nem mais nem menos.
func responde(motivo,acao,esperados,quadros=4):
    microfone.toques.clear()
    await acao.call()
    await esperar(quadros)
    var certos=[esperados] if esperados is String else esperados.duplicate()
    var ouvidos=resposta(certos)
    certos.sort()
    conferir(ouvidos==certos,"%s tocou %s em vez de %s" % [motivo,ouvidos,certos])

func aperta(codigo,motivo,esperados,quadros=4):
    await responde(motivo,func(): tecla(codigo),esperados,quadros)

# As saídas que tocam sem parar, com o volume de cada uma.
func soando():
    var vozes={}
    for p in microfone.som.get_children():
        if (p.name.begins_with("Motor") or p.name.begins_with("Fundo")) and p.playing: vozes[nome_de(p.stream)]=max(p.volume_db,vozes.get(nome_de(p.stream),-99.0))
    return vozes

func ate(condicao,motivo,quadros=600):
    for i in quadros:
        if condicao.call(): return
        await process_frame
    conferir(false,motivo+" "+str(soando().keys())+str(microfone.toques.map(func(t): return t.nome)))

func tocou(nome): return microfone.toques.any(func(t): return t.nome==nome)
func vezes(nome): return microfone.toques.filter(func(t): return t.nome==nome).size()

func parede(pista):
    var i=AudioServer.get_bus_index(pista)
    return AudioServer.get_bus_effect(i,0).cutoff_hz

# --- Menu ---

func ouvir_menu():
    # As pistas vêm do arquivo do projeto. Sem elas, cada saída cairia na principal.
    var pistas={"Ambiente":"Master","Ar":"Ambiente","Efeitos":"Master","Fora":"Efeitos","Dentro":"Efeitos","Interface":"Efeitos"}
    for p in pistas:
        var i=AudioServer.get_bus_index(p)
        conferir(i>0 and AudioServer.get_bus_send(i)==pistas[p],"Pista "+p)
    conferir(AudioServer.get_bus_effect(0,0) is AudioEffectHardLimiter,"A saída principal deveria ter um limitador")
    var fundo=soando()
    conferir(fundo.has("vento") and fundo.has("insetos") and fundo.has("lago") and not fundo.has("chuva") and not fundo.has("casa"),"Campo atrás do menu "+str(fundo))
    conferir(microfone.toques.is_empty(),"Abrir o jogo tocou "+str(microfone.toques))
    await responde("Passar sobre um botão",func(): apontar(botao("Comandos").get_global_rect().get_center()),"foco")
    await responde("Escolher um botão",func(): await clicar("Comandos"),"toque")
    await aperta(KEY_ESCAPE,"Voltar com Esc","fechar")
    await responde("Começar",func(): await clicar("Explorar fazenda"),"comeco")
    await aperta(KEY_ESCAPE,"Pausar","pausa")
    await responde("Salvar",func(): await clicar("Salvar"),"salvo")
    await clicar("Ajustes")
    var barras=jogo.find_children("*","HSlider",true,false)
    await responde("Mover uma barra",func(): barras[3].value+=5,"foco")
    await responde("Mudar os efeitos",func(): barras[2].value-=5,"toque")
    barras[2].value+=5
    await aperta(KEY_ESCAPE,"Sair dos ajustes","fechar")
    await aperta(KEY_ESCAPE,"Retomar","retoma")
    await aperta(KEY_F1,"Abrir os comandos","abrir")
    await aperta(KEY_F1,"Fechar os comandos","fechar")
    # O teclado também conta. A primeira escolha de uma tela nova, não.
    await aperta(KEY_ESCAPE,"Pausar de novo","pausa")
    await aperta(KEY_DOWN,"Descer com a seta","foco")

# --- Comandos ---

func ouvir_comandos():
    await clicar("Explorar fazenda")
    await ouvir_grade()
    await ouvir_mochila()
    await ouvir_torre()
    await ouvir_obras()
    await ouvir_redes()

func ouvir_grade():
    await aperta(KEY_B,"Subir para a grade","vista_sobe")
    await parada()
    await responde("Escolher o painel",func(): await ferramenta("Painel"),"toque")
    await responde("Construir",func(): await terreno(11),"construir")
    await ferramenta("Bomba")
    await terreno(31)
    await responde("Preparar uma ligação",func(): await ferramenta("Ligar"),"toque")
    await responde("Ligar sem destino",func(): await terreno(33),"recusa")
    await responde("Ligar duas máquinas",func(): await terreno(54),"ligar_tubo")
    await responde("Escolher a máquina",func(): await terreno(31),"toque")
    await aperta(KEY_P,"Pausar a máquina","interruptor_desliga")
    await aperta(KEY_P,"Religar a máquina","interruptor_liga")
    await aperta(KEY_M,"Pegar a máquina","toque")
    await responde("Mudar de lugar",func(): await terreno(33),"colocar")
    await aperta(KEY_U,"Melhorar sem créditos","recusa")
    await responde("Cumprir o primeiro pedido",func(): await ate(func(): return tocou("objetivo"),"Nenhum pedido cumprido",900),"objetivo")
    await aperta(KEY_DELETE,"Desmontar","desmontar")
    await aperta(KEY_DELETE,"Desmontar sem escolher","recusa")
    await aperta(KEY_SPACE,"Parar o tempo","pausa")
    await aperta(KEY_SPACE,"Voltar o tempo","retoma")
    await aperta(KEY_R,"Acelerar","ritmo3")
    await aperta(KEY_R,"Ritmo normal","ritmo1")
    await aperta(KEY_E,"Girar a vista","girar")
    await parada()
    for i in 3: tecla(KEY_E)
    await parada()
    await aperta(KEY_F,"Enquadrar","toque")
    await aperta(KEY_L,"Mina sem máquinas","recusa")
    await aperta(KEY_B,"Descer da grade","vista_desce")

func ouvir_mochila():
    andar_ate(Vector2(0,-14.4),0,0)
    await esperar()
    await aperta(KEY_E,"Usar o vazio","recusa")
    await aperta(KEY_1,"Ir para outro lugar","aba")
    tecla(KEY_1)
    await mover(KEY_A,func(): return root.get_camera_3d().position.x < -1.6)
    await aperta(KEY_E,"Quebrar pedra",["picareta","pegar"],10)
    await aperta(KEY_E,"Quebrar de novo","recusa",10)
    await mover(KEY_A,func(): return root.get_camera_3d().position.x < -6.85)
    await aperta(KEY_E,"Cortar madeira",["machado","pegar"],10)
    await salvar()
    await abastecer({"Madeira":40,"Pedra":60,"Tabua":4})
    tecla(KEY_H)
    await esperar()
    await aperta(KEY_E,"Abrir a bancada","abrir")
    await responde("Construir a bancada",func(): await ferramenta("ConstruirBancada"),"construir")
    await responde("Serrar",func(): await ferramenta("Serrar"),["machado","pegar"],10)
    await responde("Instalar a serraria",func(): await ferramenta("Serraria"),"construir")
    await responde("Desligar a serraria",func(): await ferramenta("Serraria"),"interruptor_desliga")
    await responde("Ligar a serraria",func(): await ferramenta("Serraria"),"interruptor_liga")
    await responde("Trocar de página",func(): await ferramenta("AbaMina"),"aba")
    await aperta(KEY_I,"Fechar o inventário","fechar")
    await aperta(KEY_I,"Abrir o inventário","abrir")
    tecla(KEY_I)

func ouvir_torre():
    tecla(KEY_T)
    await esperar()
    await aperta(KEY_E,"Abrir a torre","abrir")
    await aperta(KEY_1,"Escolher uma regra","toque")
    await aperta(KEY_G,"Abrir a logística","aba")
    await aperta(KEY_U,"Abrir a pesquisa","aba")
    await aperta(KEY_E,"Fechar a torre","fechar")
    await salvar()
    await abastecer({"Componente":200},400)
    tecla(KEY_U)
    await esperar()
    await responde("Descobrir",func(): await ferramenta("DescobrirSaidaRapida"),"descoberta")
    for nome in ["PostoTroca","Motores","Separador","BrinquedoMecanico","EsteiraElevada"]: await ferramenta("Descobrir"+nome)
    await responde("Desligar a troca",func(): await ferramenta("DescobrirPostoTroca"),"interruptor_desliga")
    await responde("Ligar a troca",func(): await ferramenta("DescobrirPostoTroca"),"interruptor_liga")
    tecla(KEY_E)
    # Poço e estufa: cada etapa é uma obra e, no fim, sobra o interruptor.
    tecla(KEY_0)
    await esperar()
    await aperta(KEY_E,"Estufa sem poço","recusa")
    tecla(KEY_9)
    await esperar()
    for i in 3: await aperta(KEY_E,"Etapa %d do poço" % i,"construir")
    await aperta(KEY_E,"Desligar o poço","interruptor_desliga")
    await aperta(KEY_E,"Ligar o poço","interruptor_liga")
    tecla(KEY_0)
    await esperar()
    for i in 2: await aperta(KEY_E,"Etapa %d da estufa" % i,"construir")
    await aperta(KEY_E,"Desligar a estufa","interruptor_desliga")
    await aperta(KEY_E,"Ligar a estufa","interruptor_liga")
    await aperta(KEY_Q,"Mudar o destino","interruptor_liga")

func ouvir_obras():
    await regravar_com(func(f):
        f.Bolsa.Itens={"Tabua":400,"Pedra":300,"Ferro":200,"Vidro":200,"Componente":60,"Minerio":40,"Areia":40,"Morango":8}
        f.Creditos=5000)
    # A pé, com a prévia à frente do jogador.
    andar_ate(Vector2(-10,20),0,-20)
    await esperar()
    await aperta(KEY_N,"Abrir as obras","abrir")
    await aperta(KEY_Q,"Mudar a página das obras","aba")
    await aperta(KEY_1,"Escolher a peça","aba")
    await aperta(KEY_R,"Girar a peça","girar")
    await aperta(KEY_ESCAPE,"Fechar as obras","fechar")
    await posicionar("Perfuratriz",-10,16,180)
    await aperta(KEY_E,"Construir a pé","construir")
    andar_ate(Vector2(-10,13.9),180,-8)
    await esperar()
    await aperta(KEY_BACKSPACE,"Desmontar a pé","desmontar")
    await posicionar("Perfuratriz",-10,16,180)
    tecla(KEY_E)
    await posicionar("Forno",-15,13,90)
    tecla(KEY_E)
    andar_ate(Vector2(-12.9,13),90,-8)
    await esperar()
    await aperta(KEY_E,"Abastecer","colocar")
    await aperta(KEY_Q,"Trocar a receita","girar")
    andar_ate(Vector2(-10,13.9),180,-8)
    await esperar()
    await aperta(KEY_Q,"Receita única","recusa")
    # Do alto, a obra soa onde está o cursor.
    tecla(KEY_B)
    await parada()
    await aperta(KEY_N,"Obras do alto","aba")
    await parada()
    await escolher("Galpao")
    await parada()
    await responde("Construir o galpão",func(): clique(chao(Vector2(-44,-4))),"construir_grande")
    conferir(microfone.toques.any(func(t): return t.nome=="construir_grande" and Vector2(t.onde.x,t.onde.z).distance_to(Vector2(-44,-4))<.1),"A obra soou longe do galpão")
    await responde("Construir em cima",func(): clique(chao(Vector2(-44,-4))),"recusa")
    await escolher("Trigo")
    await parada()
    await responde("Marcar o canto do campo",func(): await sobre(Vector2(-46,-22)); clique(chao(Vector2(-46,-22))),"toque")
    await responde("Medir o campo",func(): apontar(chao(Vector2(-40,-16))),"arrasto")
    await responde("Plantar",func(): await sobre(Vector2(-34,-14)); microfone.toques.clear(); clique(chao(Vector2(-34,-14))),"plantar")
    await responde("Desmontar sem alvo",func(): await sobre(Vector2(-28,-14)); microfone.toques.clear(); tecla(KEY_DELETE),"recusa")
    await responde("Arrancar o campo",func(): await sobre(Vector2(-40,-18)); microfone.toques.clear(); tecla(KEY_DELETE),"desmontar")
    await aperta(KEY_ESCAPE,"Voltar das obras para a grade","aba")
    if do_alto(): tecla(KEY_B)
    await esperar()

func ouvir_redes():
    await abrir_rede(KEY_P)
    await responde("Começar um cano",func(): clique(ponto_rede(5,4)),"toque")
    await responde("Assentar um cano",func(): clique(ponto_rede(5,7)),"ligar_tubo")
    clique(ponto_rede(5,7),MOUSE_BUTTON_RIGHT)
    await aperta(KEY_Z,"Desfazer","desfazer")
    await aperta(KEY_Z,"Desfazer o nada","recusa")
    await aperta(KEY_R,"Inverter a curva","girar")
    await aperta(KEY_V,"Trocar de rede","aba")
    await parada()
    clique(ponto_rede(-15,5))
    await responde("Assentar uma esteira",func(): clique(ponto_rede(15,-1)),"ligar_esteira")
    await aperta(KEY_L,"Ir às esteiras da mina","aba")
    await parada()
    await responde("Começar sobre uma máquina",func(): clique(ponto_rede(-10,16)),"recusa")
    clique(ponto_rede(-11,15))
    await responde("Assentar na mina",func(): clique(ponto_rede(-14,15)),"ligar_esteira")
    await esteira_mina([Vector2(-14,15),Vector2(-14,14)])
    await aperta(KEY_X,"Ferramenta da esteira elevada","aba")
    await aperta(KEY_C,"Ferramenta do separador","aba")
    await responde("Escolher o que passa",func(): clique(ponto_rede(-12,15)),"separador")
    await aperta(KEY_L,"Fechar as esteiras","vista_desce")

# --- Auxiliares dos comandos ---

func do_alto(): return root.get_camera_3d().name=="GradeSolar"

func chao(p):
    var tela=root.get_camera_3d().unproject_position(Vector3(p.x,0,p.y))
    conferir(livre(tela),"Terreno coberto "+str(p))
    return tela

func sobre(p):
    apontar(chao(p))
    await esperar()

func regravar_com(mudar):
    await salvar()
    await regravar(mudar)

# --- Máquinas ---

func maquina(id,tipo,x,z,giro,entrada={},galpao=0):
    var m={"Id":id,"Tipo":tipo,"Local":{"X":x,"Z":z,"Giro":giro},"Vidro":false,"Progresso":0,"Saida":0,"Entrada":entrada}
    if galpao: m.Galpao=galpao
    return m

func na_grade(id,celula,tipo,entrada=0):
    return {"Id":id,"Celula":celula,"Tipo":tipo,"Ativa":true,"Nivel":1,"Progresso":0,"Entrada":entrada,"Saida":0,"UltimoDestino":0,"Mecanicos":0}

func tubo(de,para,recurso): return {"Origem":de,"Destino":para,"Recurso":recurso,"Prioritaria":false,"Fluxo":0}

# Uma de cada, todas com o que precisam para trabalhar.
func montar_tudo(f):
    f.Etapa=10
    f.Tempo=100
    f.Creditos=5000
    f.Bolsa.Construida=true
    for nome in ["Serraria","Pedreira"]: f.Bolsa[nome]={"Instalada":true,"Ligada":true,"Progresso":0}
    f.Industria.ProximoId=30
    f.Industria.Moinho.Entrada={"Trigo":9}
    f.Industria.Galpoes=[{"Id":5,"Local":{"X":-44,"Z":-4,"Giro":2},"Estoque":{"Farinha":16,"Minerio":16},"Ponte":null,"Parada":7,"Uso":0,"UltimaVaga":5,"UltimaSaida":11}]
    f.Industria.Lavouras=[{"Id":6,"X":-46,"Z":-22,"Largura":12,"Fundura":8,"Canto":0,"Crescimento":45,"Colhido":0,"Volta":false,"Saida":0}]
    f.Industria.Maquinas=[
        maquina(1,2,-10,16,0),maquina(2,3,-13,16,0),
        maquina(3,4,-15,13,3,{"Minerio":4}),maquina(4,5,-8,13,1,{"Ferro":4,"Vidro":2}),
        maquina(7,6,-30,-3,2),maquina(8,7,-26,-11,2),
        maquina(9,4,-38,-7,2,{},5),maquina(10,9,-42,-7,2,{},5)]
    f.ProximoId=30
    f.Maquinas=f.Maquinas.slice(0,1)+[na_grade(2,10,1),na_grade(3,11,1),na_grade(4,12,1),na_grade(5,13,1),
        na_grade(6,31,3),na_grade(7,33,4),na_grade(8,35,5,6),na_grade(9,37,6,6)]
    f.Ligacoes=[tubo(6,7,0),tubo(7,8,1),tubo(7,9,1),tubo(8,1,2),tubo(9,1,3)]

# Pula para o começo do próximo dia de sol. As contagens do último minuto ficam para trás.
func amanhecer(f):
    f.Tempo=ceil(f.Tempo/100)*100
    for lista in [f.RacoesRecentes,f.BrinquedosRecentes,f.Central.Entregas]: lista.clear()

# Onde parar, o que soa sem parar e o que bate enquanto alguém espera ali.
const PARADAS=[
    ["o moinho",Vector2(-17,-6),["moinho"],["pa","lote"]],
    ["a montadora",Vector2(-10.2,12.6),["montadora"],["prensa","lote"]],
    ["a torre de cultivo",Vector2(-30,.6),["torre"],["colheita"]],
    ["a grade",Vector2(.5,-17),["cozinha","oficina"],["tubo","lote"]],
    ["a clareira",Vector2(-4.5,13.9),["serraria","pedreira"],["batida","lote"]],
    ["a extração",Vector2(-11.5,13.9),["perfuratriz","draga","esteira"],["balde","lote"]],
    ["o forno",Vector2(-12.6,13),["forno"],["item","lote"]],
    ["o campo",Vector2(-36,-12.4),["portico"],["graos"]],
    ["o galpão",Vector2(-42,-3),["padaria","forno","ponte"],["gancho_pega","gancho_solta","lote"]]]

func ouvir_maquinas():
    await clicar("Explorar fazenda")
    await regravar_com(montar_tudo)
    conferir(not paused,"A fazenda do teste não abriu")
    tecla(KEY_SPACE)
    # Da extração à bancada, e do campo ao moinho pelo silo.
    await abrir_rede(KEY_L)
    for linha in [[Vector2(-11,15),Vector2(-14,15)],[Vector2(-14,14),Vector2(-14,15)],[Vector2(-14,14),Vector2(-14,12)],[Vector2(-14,12),Vector2(-9,12)],
        [Vector2(-9,12),Vector2(-9,11),Vector2(-6,11)],[Vector2(-9,14),Vector2(-9,12)],
        [Vector2(-33,-14),Vector2(-33,-9),Vector2(-27,-9)],[Vector2(-25,-9),Vector2(-20,-9),Vector2(-20,-8),Vector2(-16,-8)]]: await esteira_mina(linha)
    tecla(KEY_ESCAPE)
    await esperar()
    tecla(KEY_SPACE)
    for p in PARADAS:
        andar_ate(p[1],0,0)
        microfone.toques.clear()
        for nome in p[2]: await ate(func(): return soando().has(nome),"Em "+p[0]+" não soa "+nome+":")
        for nome in p[3]: await ate(func(): return tocou(nome),"Em "+p[0]+" não bate "+nome+":",900)
    await ouvir_tempo()
    await ouvir_estufas()

# O tempo parado cala as máquinas e deixa o campo. O ritmo rápido sobe o tom delas.
func ouvir_tempo():
    andar_ate(Vector2(-4.5,13.9),0,0)
    await ate(func(): return soando().has("pedreira") and soando().has("serraria"),"A clareira se calou")
    var campo=soando()
    tecla(KEY_SPACE)
    await esperar(15)
    var resto=soando().keys().filter(func(n): return n!="lago" and n!="vento" and n!="insetos" and n!="chuva")
    conferir(resto.is_empty(),"Com o tempo parado ainda soam "+str(resto))
    microfone.toques.clear()
    await esperar(90)
    conferir(not ["batida","balde","lote","item","graos"].any(tocou),"Com o tempo parado algo trabalhou "+str(microfone.toques))
    conferir(soando().has("vento"),"O vento parou com o tempo")
    tecla(KEY_SPACE)
    await ate(func(): return soando().has("pedreira"),"A pedreira não voltou")
    var normal=tom_de("pedreira")
    tecla(KEY_R)
    await esperar(3)
    conferir(is_equal_approx(tom_de("pedreira"),normal*1.12),"Tom no ritmo rápido "+str([normal,tom_de("pedreira")]))
    tecla(KEY_R)
    # Longe, a mesma máquina soa mais baixo e, depois do alcance, some.
    await esperar(12)
    var perto=soando().pedreira
    andar_ate(Vector2(-6,4.4),0,0)
    await esperar(12)
    conferir(perto-soando().pedreira>8,"A pedreira deveria baixar com a distância "+str([perto,soando().pedreira]))
    andar_ate(Vector2(0,-19),0,0)
    await esperar(12)
    conferir(not soando().has("pedreira"),"A pedreira passou do alcance")
    # Com o jogo pausado, sobra só o campo, mais baixo.
    await esperar(12)
    var solto=soando().vento
    tecla(KEY_ESCAPE)
    await esperar(15)
    conferir(solto-soando().vento>3 and not soando().keys().any(func(n): return n in ["cozinha","oficina","bomba"]),"Jogo pausado "+str(soando()))
    tecla(KEY_ESCAPE)
    await esperar(15)

func tom_de(nome):
    for p in microfone.som.get_children():
        if p.name.begins_with("Motor") and p.playing and nome_de(p.stream)==nome: return p.pitch_scale
    return 0.0

# Poço, estufas, coleta e celeiro, montados como na partida.
func ouvir_estufas():
    await regravar_com(func(f):
        amanhecer(f)
        f.Horta.merge({"Etapa":5,"BombaLigada":true,"CultivoLigado":true,"EnviarRede":true,"Agua":3},true)
        f.Celeiro.Estoque=0)
    conferir(not paused,"A horta do teste não abriu")
    await conectar_principal()
    await ligar_esteira()
    for p in [["o poço",Vector2(3.4,5.3),["bomba","agua_tubo"],[]],
        ["a estufa",Vector2(-15.9,7),["aspersor"],["colheita"]],
        ["o celeiro",Vector2(13.6,.6),["esteira"],["caixa"]],
        ["o distribuidor",Vector2(8.7,-9.95),[],["encomenda"]]]:
        andar_ate(p[1],0,0)
        microfone.toques.clear()
        for nome in p[2]: await ate(func(): return soando().has(nome),"Perto de "+p[0]+" não soa "+nome+":")
        for nome in p[3]: await ate(func(): return tocou(nome),"Perto de "+p[0]+" não bate "+nome+":",900)
    # Vendida na hora, a colheita rende créditos.
    tecla(KEY_0)
    await esperar()
    tecla(KEY_Q)
    microfone.toques.clear()
    await ate(func(): return tocou("credito"),"A venda não deu sinal",900)

# --- Mundo ---

func ouvir_mundo():
    await clicar("Explorar fazenda")
    await ouvir_pisos()
    await ouvir_paredes()
    await ouvir_natureza()
    await ouvir_mochis()

func lugar(): return Vector2(root.get_camera_3d().position.x,root.get_camera_3d().position.z)

# Anda de verdade e conta os passos. O ritmo vem da distância.
func caminhar(de,angulo,segundos,correndo=false):
    andar_ate(de,angulo,0)
    await esperar(8)
    microfone.toques.clear()
    var antes=lugar()
    segurar(KEY_W,true)
    if correndo: segurar(KEY_SHIFT,true)
    await esperar(int(segundos*20))
    segurar(KEY_SHIFT,false)
    segurar(KEY_W,false)
    await esperar(4)
    return antes.distance_to(lugar())

func passos():
    var conta={}
    for t in microfone.toques:
        if t.nome.begins_with("passo_"): conta[t.nome]=conta.get(t.nome,0)+1
    return conta

func ouvir_pisos():
    await regravar_com(func(f):
        montar_tudo(f)
        f.Pesquisa.Feitas=[4,5]
        f.Industria.Elevadas=[{"De":{"X":-28,"Z":14},"Para":{"X":-28,"Z":4}}])
    conferir(not paused,"A fazenda dos pisos não abriu")
    for p in [["a trilha",Vector2(0,11),0,"passo_terra"],["a grama",Vector2(-24,8),0,"passo_grama"],["a sala",Vector2(0,-2),0,"passo_madeira"],
        ["o galpão",Vector2(-39,-4),90,"passo_pedra"],["o vidro da esteira elevada",Vector2(-28,11),0,"passo_vidro"]]:
        # No vidro só se chega pela escada.
        if p[3]=="passo_vidro":
            andar_ate(Vector2(p[1].x,14.6),0,0)
            await mover(KEY_W,func(): return lugar().y<12)
        var metros=await caminhar(p[1],p[2],1)
        var conta=passos()
        conferir(conta.keys()==[p[3]],"Sobre "+p[0]+" os passos soam "+str(conta))
        conferir(metros>2.5 and abs(conta.get(p[3],0)-metros/1.25)<=1,"Sobre %s, %d passos em %.1f m" % [p[0],conta.get(p[3],0),metros])
    var corrida=await caminhar(Vector2(-24,14),0,2,true)
    conferir(corrida>9 and abs(passos().get("passo_grama",0)-corrida/1.75)<=1,"Correndo, %s em %.1f m" % [passos(),corrida])
    # Um atalho não é uma caminhada.
    microfone.toques.clear()
    for k in [KEY_1,KEY_9,KEY_H,KEY_M]:
        tecla(k)
        await esperar()
    conferir(passos().is_empty(),"Os atalhos deram passos "+str(passos()))

func ouvir_paredes():
    andar_ate(Vector2(0,3.6),0,0)
    await esperar(20)
    conferir(parede("Ar")>17000 and parede("Fora")>17000 and parede("Dentro")<1000,"No quintal, a casa deveria soar abafada")
    microfone.toques.clear()
    await mover(KEY_W,func(): return lugar().y < -.9)
    conferir(tocou("porta_abre"),"A porta abriu calada")
    var aberta=parede("Ar")
    await mover(KEY_W,func(): return lugar().y < -6)
    await ate(func(): return tocou("porta_fecha"),"A porta fechou calada:")
    await esperar(30)
    conferir(parede("Ar")<1000 and parede("Ar")<aberta and parede("Dentro")>17000,"Na sala, o quintal deveria soar abafado "+str([parede("Ar"),aberta]))
    conferir(soando().has("casa"),"A casa vazia não tem fundo")
    microfone.toques.clear()
    await ate(func(): return tocou("estalo"),"A casa não estala:",900)
    andar_ate(Vector2(-15.9,2.65),0,0)
    await esperar(20)
    conferir(soando().has("estufa") and not soando().has("casa") and parede("Ar")<12000 and parede("Ar")>5000,"Dentro da estufa "+str([soando().keys(),parede("Ar")]))
    # Do alto não há paredes, e o ponto de escuta acompanha a câmera.
    tecla(KEY_B)
    await parada()
    await esperar(20)
    conferir(parede("Ar")>17000 and parede("Dentro")>17000,"A vista aérea não tem paredes")
    tecla(KEY_B)
    await esperar()

func ouvir_natureza():
    andar_ate(Vector2(8,14.2),-60,0)
    microfone.toques.clear()
    await ate(func(): return soando().has("lago"),"O lago está mudo:")
    for nome in ["rajada","sapo","passaro","passaro6"]: await ate(func(): return tocou(nome),"O campo não tem "+nome+":",4000)
    # Os insetos se calam, a chuva toma o campo e cada teto responde do seu jeito.
    await regravar_com(func(f):
        amanhecer(f)
        f.Tempo+=79)
    conferir(not paused,"O dia de chuva não abriu")
    andar_ate(Vector2(0,11),0,0)
    await ate(func(): return soando().has("chuva") and not soando().has("insetos"),"A chuva não chegou:",200)
    tecla(KEY_SPACE)
    microfone.toques.clear()
    for nome in ["trovao1","trovao2"]: await ate(func(): return tocou(nome),"A chuva não tem "+nome+":",6000)
    conferir(not tocou("passaro") and not tocou("passaro6"),"Pássaro cantando na chuva")
    andar_ate(Vector2(0,-6),0,0)
    await esperar(20)
    conferir(soando().has("chuva_telhado") and not soando().has("chuva_vidro"),"Chuva no telhado "+str(soando().keys()))
    for p in [Vector2(-15.9,2.65),Vector2(-42,-3)]:
        andar_ate(p,0,0)
        await esperar(20)
        conferir(soando().has("chuva_vidro") and not soando().has("chuva_telhado"),"Chuva no vidro "+str(soando().keys()))
    tecla(KEY_SPACE)

func ouvir_mochis():
    await regravar_com(func(f):
        amanhecer(f)
        f.Horta.merge({"Etapa":5,"BombaLigada":true,"CultivoLigado":true,"EnviarRede":true,"Agua":3},true)
        f.Bolsa.Itens={"Morango":4,"Pao":4,"Torta":4})
    conferir(not paused,"A casa dos Mochis não abriu")
    await abrir_rede(KEY_P)
    clique(ponto_rede(5,4))
    clique(ponto_rede(8,0))
    tecla(KEY_P)
    andar_ate(Vector2(0,-4),0,0)
    await esperar(20)
    microfone.toques.clear()
    andar_ate(Vector2(6.3,-5.9),8,-14)
    await ate(func(): return tocou("mochi_oi"),"Ninguém recebeu o jogador:",40)
    await ate(func(): return tocou("mochi_dorme"),"Ninguém ressona:",200)
    await responde("Jogar a bolinha",func(): tecla(KEY_F),["novelo1","novelo2","novelo2","novelo2"],40)
    var preto=jogo.get_node("Casa/SalaDosPets/Mochis/Preto").global_position
    var recuo=(Vector3(5.6,preto.y,-4.4)-preto).normalized()*1.7
    andar_ate(Vector2(preto.x+recuo.x,preto.z+recuo.z),rad_to_deg(atan2(recuo.x,recuo.z)),rad_to_deg(atan2(preto.y-1.035,1.7)))
    await esperar(4)
    await responde("Fazer carinho",func(): tecla(KEY_E),["mochi_feliz","mochi_pulo","mochi_pulo"],40)
    for nome in ["gota","beber","racao","comer","mochi_chama"]: await ate(func(): return tocou(nome),"Na sala dos Mochis não há "+nome+":",2400)
    # O lanche: pratos, sino, mordidas e pulos. As metas e a inspiração são sinais.
    andar_ate(Vector2(4.15,-4.5),180,-30)
    await esperar()
    microfone.toques.clear()
    tecla(KEY_E)
    for nome in ["colocar","prato","sino","meta","comer","mochi_pulo","mochi_feliz","inspiracao"]: await ate(func(): return tocou(nome),"O lanche não tem "+nome+":",900)
    # Sem fazenda, a casa começa com o processador de ração ligado. Da varanda ele já se ouve.
    tecla(KEY_ESCAPE)
    await esperar()
    await clicar("Salvar")
    await clicar("Voltar ao menu")
    await clicar("Outros modos")
    await clicar("Passear pela casa")
    andar_ate(Vector2(-4,-10),0,0)
    await ate(func(): return soando().has("processador"),"O processador está mudo:",60)
    await aperta(KEY_E,"Desligar o processador","interruptor_desliga",20)
    conferir(not soando().has("processador"),"O processador desligado ainda soa")
    await aperta(KEY_E,"Ligar o processador","interruptor_liga",20)
    conferir(soando().has("processador"),"O processador ligado está mudo")

# --- Feira ---

func freguesa(numero,tipo,pede,relogio): return {"Numero":numero,"Lugar":0,"Itens":[{"Tipo":tipo,"Pede":pede,"Tem":0}],"Relogio":relogio,"Saida":null,"Pago":0}

func ouvir_feira():
    await clicar("Explorar fazenda")
    # Um freguês a dois segundos do balcão, seis pães no bolso e três morangos na esteira que vai até a porta.
    await regravar_com(func(f):
        montar_tudo(f)
        f.Bolsa.Itens={"Pao":6}
        f.Industria.Canos=range(8,17).map(func(z): return {"A":{"X":-1,"Z":z},"B":{"X":-1,"Z":z+1}})
        f.Industria.Volumes=[8,10,12].map(func(z): return {"Tipo":8,"Posicao":{"X":-1,"Z":z},"Alto":false,"Parada":false})
        f.Feira={"Banca":{},"Fregueses":[freguesa(1,11,6,10)],"Aberta":true,"Espera":20,"Vez":0,"Pedidos":1,"Entregas":0,"NoPrazo":0,"Ganho":0})
    conferir(not paused,"A feira do teste não abriu")
    await aperta(KEY_O,"Abrir as encomendas","abrir")
    await responde("Ir à feira",func(): clique(comando("IrFeira").get_global_rect().get_center()),"fechar")
    microfone.toques.clear()
    await ate(func(): return tocou("sineta"),"O freguês chegou calado:",80)
    conferir(not tocou("fregues_oi"),"A voz deveria vir depois da sineta")
    await ate(func(): return tocou("fregues_oi"),"O freguês não cumprimentou:",30)
    await ate(func(): return vezes("roletes")==3,"Os morangos chegaram calados:",200)
    # A cesta cheia: o gesto, as moedas, a palha e o agradecimento, nessa ordem.
    await responde("Entregar a encomenda",func(): tecla(KEY_E),["colocar","venda","cesta","fregues_feliz"],24)
    var ordem=microfone.toques.map(func(t): return t.nome).filter(func(n): return n in ["colocar","venda","cesta","fregues_feliz"])
    conferir(ordem.find("cesta")>ordem.find("colocar") and ordem.find("fregues_feliz")>ordem.find("cesta"),"Fora de ordem "+str(ordem))
    conferir(microfone.toques.filter(func(t): return t.nome=="venda").all(func(t): return t.onde==null),"As moedas são um aviso, sem lugar no mundo")
    await aperta(KEY_E,"Entregar sem ninguém no balcão","recusa")
    # O próximo desiste quando é dispensado.
    await regravar_com(func(f): f.Feira.Fregueses=[freguesa(2,11,6,30)]; f.Feira.Pedidos=2)
    conferir(not paused,"O segundo freguês não abriu")
    tecla(KEY_O)
    await esperar()
    await responde("Dispensar",func(): clique(comando("Dispensar").get_global_rect().get_center()),["toque","fregues_triste"],8)
    await aperta(KEY_O,"Fechar as encomendas","fechar")

# --- Loja de enfeites ---

func ouvir_loja():
    await clicar("Explorar fazenda")
    await regravar_com(func(f):
        f.Creditos=16
        f.Decoracao={"Estoque":{"Cerca":6,"Chafariz":1},"Postos":[]})
    conferir(not paused,"A fazenda com enfeites não abriu")
    andar_ate(Vector2(-.1,23.1),-90,-9)
    await esperar()
    await aperta(KEY_E,"Abrir a loja","abrir")
    # O gesto vem antes da voz de quem atende.
    await responde("Comprar um vaso",func(): tecla(KEY_3),["pegar","fregues_feliz"],10)
    conferir(microfone.toques[0].nome=="pegar","A compra deveria começar pelo gesto")
    await aperta(KEY_8,"Comprar sem créditos","recusa")
    await responde("Devolver o vaso",func(): clique(comando("DevolverVaso").get_global_rect().get_center()),"colocar")
    await aperta(KEY_O,"Trocar a loja pelos pedidos","abrir")
    await aperta(KEY_O,"Fechar os pedidos","fechar")
    tecla(KEY_E)
    await esperar()
    # Como ao sair do inventário, o painel que fecha soa mais alto que a troca de vista.
    await aperta(KEY_N,"Levar os enfeites para a fazenda","fechar")
    # Vista de cima, no jardim entre a casa e a porteira.
    await parada()
    await escolher("Chafariz")
    await parada()
    var chao=func(p): return root.get_camera_3d().unproject_position(Vector3(p.x,0,p.y))
    var no_chao=func(p):
        conferir(livre(chao.call(p)),"Terreno coberto "+str(p))
        apontar(chao.call(p))
        await esperar()
        clique(chao.call(p))
    await responde("Colocar o chafariz",func(): await no_chao.call(Vector2(3,10)),"construir")
    await responde("Levantar o chafariz",func(): await no_chao.call(Vector2(3,10)),"pegar")
    await responde("Colocar o chafariz de novo",func(): await no_chao.call(Vector2(3.5,10)),"construir")
    await responde("Clicar na água do lago",func(): await no_chao.call(Vector2(12,11)),"recusa")
    await escolher("Cerca")
    await responde("Colocar uma cerca",func(): await no_chao.call(Vector2(0,13)),"colocar")
    await aperta(KEY_R,"Girar um enfeite","girar")
    apontar(chao.call(Vector2(0,13)))
    await esperar()
    await aperta(KEY_DELETE,"Guardar a cerca","pegar")
    await responde("Apontar para o vazio",func(): apontar(chao.call(Vector2(-4,13))); await esperar(); tecla(KEY_DELETE),"recusa")
    await aperta(KEY_O,"Voltar à loja","abrir")
    # A água do chafariz se ouve de perto e para com a fazenda.
    tecla(KEY_ESCAPE)
    await esperar()
    andar_ate(Vector2(3.5,12.2),0,-10)
    await ate(func(): return soando().has("agua_tubo"),"O chafariz está mudo:",40)
    tecla(KEY_SPACE)
    await ate(func(): return not soando().has("agua_tubo"),"O chafariz parado continua soando:",40)
    tecla(KEY_SPACE)
    await ate(func(): return soando().has("agua_tubo"),"O chafariz não voltou a soar:",40)
    andar_ate(Vector2(-14,12),0,0)
    await ate(func(): return not soando().has("agua_tubo"),"O chafariz se ouve de longe:",40)

# --- Lago ---

func ouvir_lago():
    await clicar("Explorar fazenda")
    # Pela trilha da casa, que termina na água.
    andar_ate(Vector2(5.5,8.8),-106,0)
    await esperar(20)
    var ar=parede("Ar")
    microfone.toques.clear()
    # Da margem ao meio, a água molha os pés e depois sustenta o corpo.
    segurar(KEY_W,true)
    await ate(func(): return tocou("passo_agua"),"Os pés entram na água calados:",80)
    conferir(not tocou("bracada") and not tocou("entrar_na_agua"),"Nadou com água na canela")
    await ate(func(): return tocou("entrar_na_agua"),"O corpo entra na água calado:",160)
    await ate(func(): return vezes("bracada")>=2,"Quem nada não se ouve:",120)
    segurar(KEY_W,false)
    await esperar(8)
    conferir(vezes("entrar_na_agua")==1 and not soando().has("submerso") and parede("Ar")>17000,"Na superfície, o campo continua aberto")
    microfone.toques.clear()
    await esperar(40)
    conferir(not tocou("bracada") and not tocou("bolhas"),"Boiar parado não dá braçadas")
    # C fecha a água sobre a cabeça. Tudo o que vem de cima fica abafado.
    segurar(KEY_C,true)
    await ate(func(): return tocou("mergulhar"),"O mergulho está mudo:",60)
    await esperar(12)
    conferir(soando().has("submerso") and max(parede("Ar"),parede("Fora"),parede("Dentro"))<1000,"Debaixo d'água "+str([soando().keys(),parede("Ar"),parede("Fora"),parede("Dentro")]))
    await ate(func(): return tocou("bolhas"),"O fôlego não faz bolhas:",120)
    segurar(KEY_W,true)
    await ate(func(): return tocou("bracada_funda"),"Quem nada no fundo não se ouve:",80)
    segurar(KEY_W,false)
    conferir(not tocou("bracada") and vezes("mergulhar")==1,"Braçada de superfície no fundo")
    segurar(KEY_C,false)
    await ate(func(): return tocou("emergir"),"A volta à tona está muda:",120)
    await esperar(12)
    conferir(not soando().has("submerso") and parede("Ar")==ar,"De volta à tona "+str([soando().keys(),parede("Ar"),ar]))
    # Um atalho tira o jogador da água sem respingo.
    microfone.toques.clear()
    tecla(KEY_1)
    await esperar(6)
    conferir(not tocou("emergir") and not tocou("entrar_na_agua") and not tocou("passo_agua"),"O atalho respingou "+str(microfone.toques))
