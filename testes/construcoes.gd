extends "solar.gd"

# Galpão de vidro, torre de cultivo, trigo, moinho e mesa dos Mochis, usados como na partida.
# Casos: galpao, trigo e mesa. Com --fixed-fps 20.

const GALPAO=Vector2(-44,-4)
# Vista de cima, o galpão nasce com a porta voltada para o sul. Estas são as vagas dele no terreno.
const VAGAS=[Vector2(-38,-7),Vector2(-42,-7),Vector2(-46,-7),Vector2(-50,-7),Vector2(-40,-1),Vector2(-48,-1)]
const DENTRO=["Forno","Forno","Montadora","Padaria","Montadora","Padaria"]

func iniciar():
    var args=await preparar()
    await clicar("Explorar fazenda")
    await salvar()
    await regravar(func(f):
        f.Bolsa.Construida=true
        f.Bolsa.Itens={"Tabua":120,"Pedra":80,"Ferro":90,"Vidro":60,"Componente":12})
    if "trigo" in args: await testar_trigo()
    elif "mesa" in args: await testar_mesa()
    else: await testar_galpao()

# As duas faixas de mensagem têm um rótulo só.
func faixa(nome):
    return comando(nome).find_children("*","Label",true,false)[0].text

func dica():
    return faixa("Dica")

func aviso():
    return faixa("Aviso")

# Um ponto do terreno visto de cima, fora dos painéis.
func chao(p):
    var tela=root.get_camera_3d().unproject_position(Vector3(p.x,0,p.y))
    conferir(livre(tela),"Terreno coberto "+str(p))
    return tela

func sobre(p):
    apontar(chao(p))
    await esperar()

# Pela grade, qualquer peça se posiciona vista de cima.
func obras(peca):
    if not do_alto():
        tecla(KEY_B)
        await parada()
    await abrir_rede(KEY_N)
    await escolher(peca)
    await parada()

func construir(peca,p):
    await escolher(peca)
    await parada()
    await sobre(p)
    clique(chao(p))
    await esperar()

func botao_esquerdo(p,estado):
    var e=InputEventMouseButton.new()
    e.button_index=MOUSE_BUTTON_LEFT
    e.position=p
    e.pressed=estado
    root.push_input(e,true)

func arrastar(de,para):
    await sobre(de)
    botao_esquerdo(chao(de),true)
    apontar(chao(para),chao(para)-chao(de),MOUSE_BUTTON_MASK_LEFT)
    await esperar()
    botao_esquerdo(chao(para),false)
    await esperar()

# A mensagem de uma construção fica três segundos antes de a dica do cursor voltar.
func sem_aviso():
    await esperar(65)

func do_alto():
    return root.get_camera_3d().name=="GradeSolar"

func interacao():
    var cartao=jogo.get_node("Casa/Fazenda/HudPasseio/Interacao")
    return cartao.get_node("Nome").text if cartao.visible else ""

# O jogador fica a dois metros e meio do ponto, de frente para ele.
func diante(p,angulo,distancia=2.5):
    var a=deg_to_rad(angulo)
    andar_ate(p-distancia*Vector2(-sin(a),-cos(a)),angulo,-14)
    await esperar()

func testar_galpao():
    var casa=jogo.get_node("Casa/Exterior")
    # Grande demais para posicionar a pé. A escolha abre a vista de cima e Esc volta ao passeio.
    tecla(KEY_N)
    await escolher("Estufa")
    await legivel("Cultivo a pé")
    await escolher("Forno")
    await legivel("Indústria a pé")
    await escolher("Galpao")
    await parada()
    conferir(do_alto() and comando("BarraObras").visible,"O galpão deveria abrir a vista de cima")
    tecla(KEY_ESCAPE)
    await esperar()
    conferir(not paused and root.get_camera_3d().name=="Olhar","Esc não voltou ao passeio")
    tecla(KEY_N)
    await escolher("Galpao")
    await parada()
    await foto("galpao-previa")
    # A padaria só existe dentro de um galpão.
    await escolher("Padaria")
    await parada()
    await sobre(GALPAO)
    conferir("galpão" in dica(),"Padaria ao ar livre sem explicação: "+dica())
    clique(chao(GALPAO))
    await construir("Galpao",GALPAO)
    for i in 6: await construir(DENTRO[i],VAGAS[i])
    await foto("galpao-cheio")
    await legivel("Galpão cheio")
    # As seis vagas estão em uso e o prédio só sai depois das máquinas.
    await sobre(VAGAS[0])
    await sem_aviso()
    conferir("Forno 2" in dica(),"Vaga ocupada: "+dica())
    clique(chao(VAGAS[0]))
    await sobre(GALPAO)
    conferir("Galpão 1" in dica() and "retire antes" in dica(),"Dica do galpão ocupado: "+dica())
    tecla(KEY_DELETE)
    await esperar()
    conferir("Desmonte antes" in dica(),"Demolição sem recusa: "+dica())
    var f=await na_gravacao()
    var i=f.Industria
    var b=f.Bolsa.Itens
    conferir(i.Galpoes.size()==1 and i.Galpoes[0].Local=={"X":-44.0,"Z":-4.0,"Giro":2.0} and i.Maquinas.size()==6,"Galpão montado "+str(i.Galpoes)+str(i.Maquinas.size()))
    conferir(i.Maquinas.all(func(m): return m.Galpao==i.Galpoes[0].Id),"Máquinas fora das vagas")
    conferir(b.Tabua==96 and b.Pedra==48 and b.Ferro==70 and b.Vidro==48,"Custo do galpão cheio "+str(b))
    # Uma máquina sai e volta sem custo.
    await obras("Padaria")
    await sobre(VAGAS[5])
    tecla(KEY_DELETE)
    await esperar()
    clique(chao(VAGAS[5]))
    await esperar()
    f=await na_gravacao()
    conferir(f.Industria.Maquinas.size()==6 and f.Bolsa.Itens==b,"Trocar de ideia custou material "+str(b)+str(f.Bolsa.Itens))
    # M passa pela extração, pela mina e chega à porta do galpão. A entrada é livre.
    tecla(KEY_B)
    await esperar()
    for n in 3: tecla(KEY_M)
    await esperar()
    conferir(casa.NoGalpao==f.Industria.Galpoes[0].Id,"M não chegou ao galpão")
    await legivel("Porta do galpão")
    await mover(KEY_W,func(): return root.get_camera_3d().position.z < -4.6)
    await foto("galpao-dentro")
    # Q troca o forno para vidro. O balcão recebe de uma vez o que a ponte vai distribuir.
    await diante(VAGAS[1],0)
    conferir(interacao()=="Forno 3","Ficha do forno: "+interacao())
    tecla(KEY_Q)
    await salvar()
    await abastecer({"Minerio":16,"Areia":8,"Farinha":16})
    await diante(Vector2(-51,-.7),180)
    conferir(interacao()=="Galpão 1","Ficha do balcão de chegada: "+interacao())
    await legivel("Balcão de chegada")
    tecla(KEY_E)
    await esperar()
    conferir("40 itens colocados no balcão" in aviso(),"Abastecimento: "+aviso())
    tecla(KEY_R)
    await esperar(700)
    await foto("ponte-rolante")
    tecla(KEY_SPACE)
    f=await salvar()
    await clicar("Voltar ao menu")
    await clicar("Continuar")
    var reaberta=await salvar()
    conferir(reaberta.Industria==f.Industria,"Galpão depois de reabrir")
    await clicar("Retomar")
    var pronto=f.Industria.Galpoes[0].Estoque
    conferir(pronto.get("Pao",0)>=4 and pronto.get("Componente",0)>=1,"A ponte não entregou "+str(pronto))
    await diante(Vector2(-37,-.7),180)
    tecla(KEY_E)
    await esperar()
    var depois=await salvar()
    conferir(depois.Bolsa.Itens.get("Pao",0)==pronto.Pao and depois.Bolsa.Itens.Componente==12+pronto.Componente,"Recolher no balcão "+str(depois.Bolsa.Itens))
    await terminar("Galpão OK, seis vagas, recusas, passeio por dentro, ponte rolante e retomada. Pães %d • componentes %d" % [pronto.Pao,pronto.Componente])

func testar_trigo():
    # A torre de cultivo usa o que sobra da grade.
    tecla(KEY_B)
    await parada()
    await ferramenta("Painel")
    await terreno(11)
    tecla(KEY_B)
    await esperar()
    tecla(KEY_N)
    # Um arrasto planta. O gesto que não cabe explica o motivo e não prende o canto.
    await escolher("Trigo")
    await parada()
    await foto("campo-vazio")
    await arrastar(Vector2(-46,-22),Vector2(-34,-14))
    await sobre(Vector2(-40,-18))
    await sem_aviso()
    conferir("Campo de trigo" in dica(),"O arrasto não plantou: "+dica())
    await arrastar(Vector2(-38,-18),Vector2(-28,-10))
    conferir("perto" in dica(),"Campo sobre outro: "+dica())
    # Dois cliques também servem, e R muda o canto da saída entre eles.
    await sobre(Vector2(-30,-22))
    clique(chao(Vector2(-30,-22)))
    await sobre(Vector2(-22,-16))
    await foto("campo-medida")
    await legivel("Medida do campo")
    tecla(KEY_R)
    await esperar()
    clique(chao(Vector2(-22,-16)))
    await esperar()
    var f=await na_gravacao()
    var l=f.Industria.Lavouras
    conferir(l.size()==2 and l[0].X==-46 and l[0].Z==-22 and l[0].Largura==12 and l[0].Fundura==8 and l[1].Largura==8 and l[1].Fundura==6,"Campos "+str(l))
    conferir(f.Bolsa.Itens.Ferro==90-8 and f.Bolsa.Itens.Tabua==120-12-6,"Custo dos campos "+str(f.Bolsa.Itens))
    # Del devolve tudo. No lugar entram o silo e a torre.
    await obras("Silo")
    await sobre(Vector2(-26,-19))
    tecla(KEY_DELETE)
    await esperar()
    await construir("Silo",Vector2(-26,-11))
    await construir("Torre",Vector2(-30,-3))
    await foto("silo-e-torre")
    await legivel("Cultivo construído")
    f=await na_gravacao()
    conferir(f.Industria.Lavouras.size()==1 and f.Industria.Maquinas.size()==2 and f.Industria.Maquinas.all(func(m): return m.Local.Giro==2),"Silo e torre "+str(f.Industria.Maquinas))
    # Do campo ao silo, do silo ao moinho, e a farinha até a bancada. A torre serve a mesa.
    var porta=Vector2(-33,-14)
    conferir(f.Industria.Lavouras[0].Canto==0,"A saída deveria ficar do lado do moinho")
    tecla(KEY_B)
    await esperar()
    await abrir_rede(KEY_L)
    await legivel("Esteiras do cultivo")
    await esteira_mina([porta,Vector2(-33,-9),Vector2(-27,-9)])
    await esteira_mina([Vector2(-25,-9),Vector2(-20,-9),Vector2(-20,-8),Vector2(-16,-8)])
    await esteira_mina([Vector2(-16,-6),Vector2(-19,-6),Vector2(-19,9),Vector2(-9,9),Vector2(-9,11),Vector2(-6,11)])
    await esteira_mina([Vector2(-30,-1),Vector2(-30,14),Vector2(-21,14),Vector2(-21,7),Vector2(3,7),Vector2(3,0)])
    await foto("esteiras")
    tecla(KEY_ESCAPE)
    await esperar()
    tecla(KEY_R)
    await esperar(1000)
    await foto("colheita")
    tecla(KEY_SPACE)
    f=await salvar()
    await clicar("Voltar ao menu")
    await clicar("Continuar")
    var reaberta=await salvar()
    conferir(reaberta.Industria==f.Industria and reaberta.Mesa==f.Mesa,"Cultivo depois de reabrir")
    await clicar("Retomar")
    var farinha=f.Bolsa.Itens.get("Farinha",0)
    conferir(f.Industria.Canos.size()==116,"Traçado do cultivo "+str(f.Industria.Canos.size()))
    conferir(farinha>=6,"A farinha não chegou à bancada "+str(f.Bolsa.Itens))
    conferir(f.Mesa.Comida.get("Morango",0)>0 or f.Mesa.Lanches>0,"Os morangos da torre não chegaram à mesa "+str(f.Mesa))
    # Cada construção explica o próprio estado a quem chega perto.
    for alvo in [["Campo de 12 por 8 m",porta,0,2.5],["Silo 3",Vector2(-26,-11),0,3.3],["Torre de cultivo 4",Vector2(-30,-3),0,3.4],["Moinho",Vector2(-15.4,-7),-90,2.8]]:
        await diante(alvo[1],alvo[2],alvo[3])
        conferir(interacao()==alvo[0],"Ficha de "+alvo[0]+": "+interacao())
        await legivel("Ficha de "+alvo[0])
        await foto("ficha-"+alvo[0].to_lower().replace(" ","-"))
    # À mão, o silo devolve o trigo e o moinho recebe.
    var guardado=f.Industria.Maquinas[0].Saida
    await diante(Vector2(-26,-11),0,3.3)
    tecla(KEY_E)
    await esperar()
    conferir(guardado==0 or "trigo" in aviso(),"Trigo do silo: "+aviso())
    f=await salvar()
    conferir(f.Industria.Maquinas[0].Saida==0 and f.Bolsa.Itens.get("Trigo",0)==guardado,"O silo não esvaziou "+str(f.Industria.Maquinas[0]))
    await terminar("Trigo OK, campo por arrasto e por cliques, silo, torre com a sobra da grade e %d farinhas na bancada" % farinha)

func testar_mesa():
    # Menos de quatro porções não chama ninguém.
    await salvar()
    await abastecer({"Morango":3})
    andar_ate(Vector2(3.2,1.4),0,-20)
    await esperar()
    conferir(interacao()=="Mesa dos Mochis","Ficha da portinhola: "+interacao())
    await legivel("Portinhola da mesa")
    tecla(KEY_E)
    await esperar()
    conferir("3 porções" in aviso(),"Servir pela portinhola: "+aviso())
    await esperar(120)
    var f=await salvar()
    conferir(f.Mesa.Lanches==0 and not f.Mesa.Servindo and f.Mesa.Comida.Morango==3 and f.Bolsa.Itens.Morango==0,"Mesa com três porções "+str(f.Mesa))
    # Quatro de cada em um lanche só cumprem três metas.
    var creditos=f.Creditos
    var ideias=f.Pesquisa.Inspiracao
    await abastecer({"Morango":1,"Pao":4,"Torta":4})
    andar_ate(Vector2(4.15,-4.5),180,-30)
    await esperar()
    conferir(interacao()=="Mesa dos Mochis","Ficha da mesa: "+interacao())
    await legivel("Mesa por dentro")
    tecla(KEY_E)
    await esperar(4)
    await foto("mesa-posta")
    await esperar(150)
    await foto("lanche")
    conferir("Lanche completo" in aviso() and "+240" in aviso(),"Aviso das metas: "+aviso())
    await legivel("Metas cumpridas")
    # A partida fechada no meio do lanche continua do mesmo ponto.
    tecla(KEY_SPACE)
    f=await salvar()
    conferir(f.Mesa.Servindo and f.Mesa.Lanches==1,"O lanche não começou "+str(f.Mesa))
    await clicar("Voltar ao menu")
    await clicar("Continuar")
    var reaberta=await salvar()
    conferir(reaberta.Mesa==f.Mesa,"Lanche depois de reabrir")
    await clicar("Retomar")
    tecla(KEY_SPACE)
    await esperar(260)
    f=await salvar()
    conferir(not f.Mesa.Servindo and f.Mesa.Feitas==3 and f.Mesa.Comida.values().all(func(n): return n==0),"Fim do lanche "+str(f.Mesa))
    conferir(f.Creditos==creditos+240 and f.Pesquisa.Inspiracao==ideias+28,"Prêmios do lanche %s créditos e %s de inspiração" % [f.Creditos-creditos,f.Pesquisa.Inspiracao-ideias])
    await terminar("Mesa OK, serve pela portinhola e por dentro, três metas em um lanche e retomada")
