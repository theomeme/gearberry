"""Gera uma fonte nova do banco do pomar no Blender, em metros."""
from math import cos, sin, pi, tau, exp
from pathlib import Path
import sys

import bpy
import numpy as np
from mathutils import Quaternion, Vector

saida = Path(sys.argv[sys.argv.index("--") + 1]).resolve()
if not bpy.app.background or saida.suffix != ".blend" or saida.exists():
    raise RuntimeError("Escolha um novo arquivo .blend e use --background.")

bpy.ops.wm.read_factory_settings(use_empty=True)
cena = bpy.context.scene
cena.name = "Gearberry • Banco do pomar"
cena.unit_settings.system = 'METRIC'

sys.path.insert(0, str(Path(__file__).resolve().parent))
from marcenaria import (bloco, carvalho, colecao, cordao, malha,
                        nogueira, puxador, superficie)


base = colecao("01 • Caixa de carvalho")
bloco(base, "Rodapé recuado", nogueira, (0,0,.036), (2.35,.68,.072), .011)
bloco(base, "Travessa", carvalho, (0,0,.075), (2.46,.763,.052), .011)
bloco(base, "Fundo", nogueira, (0,.354,.22), (2.39,.03,.263))
for x in (-1.188,0,1.188):
    bloco(base, "Montante", carvalho, (x,0,.222), (.070,.763,.263), .008)
bloco(base, "Filete", nogueira, (0,0,.355), (2.45,.77,.024))
bloco(base, "Tampo", carvalho, (0,0,.387), (2.49,.79,.053), .014)

for lado, nome in [(-1,"02 • Gaveta esquerda"), (1,"03 • Gaveta direita")]:
    grupo = colecao(nome)
    x = lado*.594
    frente = bloco(grupo, "Frente", carvalho, (x,-.36,.221), (1.098,.032,.234), .009)
    bloco(grupo, "Base", carvalho, (x,-.018,.125), (1.07,.65,.022))
    bloco(grupo, "Traseira", carvalho, (x,.297,.223), (1.07,.02,.18))
    for borda in (-1,1):
        bloco(grupo, "Lateral", carvalho, (x+borda*.525,-.028,.223), (.02,.63,.18))
    bloco(grupo, "Rebaixo", nogueira, (x,-.376,.221), (1.028,.006,.179), .002)
    bloco(grupo, "Painel", carvalho, (x,-.381,.221), (1.018,.016,.169), .007)
    puxador(grupo, lado*.552)
    for parte in grupo.objects:
        if parte != frente:
            parte.parent = frente
            parte.location -= frente.location


def cor(nome, rgb):
    mat = bpy.data.materials.new(nome)
    mat.diffuse_color = (*rgb, 1)
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = mat.diffuse_color
    bsdf.inputs["Roughness"].default_value = .88
    return mat


def mapa(nome, rgb, normal=False):
    h,w,_ = rgb.shape
    img = bpy.data.images.new(nome, width=w, height=h, alpha=False)
    if normal:
        img.colorspace_settings.name = "Non-Color"
    rgba = np.ones((h,w,4), np.float32)
    rgba[:,:,:3] = np.clip(rgb,0,1)
    img.pixels.foreach_set(rgba.ravel())
    img.update()
    img.pack()
    return img


v,u = np.mgrid[:512,:512]/512
rng = np.random.default_rng(318)
urdume = np.sin(80*tau*u)
trama = np.sin(80*tau*v)
fio = .45*(urdume+trama) + np.sin(40*tau*u)*np.sin(40*tau*v)*(urdume-trama)
ruido = rng.normal(0,.1,u.shape)
dy,dx = np.gradient(fio+ruido)
vetor = np.stack((-.39*dx,-.39*dy,np.ones_like(u)), axis=-1)
relevo = mapa("Sarja • relevo", .5+.5*vetor/np.linalg.norm(vetor,axis=-1,keepdims=True), True)


def tecido(nome, rgb):
    mat = cor(nome, (.4,.35,.2))
    arvore = mat.node_tree
    bsdf = arvore.nodes.get("Principled BSDF")
    luz = 1 + .077*fio + .48*ruido + rng.normal(0,.025,(512,1)) + rng.normal(0,.025,(1,512))
    textura = mapa(nome, luz[:,:,None]*rgb)
    for imagem, y in ((textura,260),(relevo,-90)):
        tex = arvore.nodes.new("ShaderNodeTexImage")
        tex.image = imagem
        tex.location = (-740,y)
        if imagem == relevo:
            no = arvore.nodes.new("ShaderNodeNormalMap")
            no.location = (-400,y)
            arvore.links.new(tex.outputs["Color"], no.inputs["Color"])
            arvore.links.new(no.outputs["Normal"], bsdf.inputs["Normal"])
        else:
            arvore.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    return mat


def bordado():
    rgb = np.full((*u.shape,3), [.89,.79,.615])
    verde = [.32,.394,.217]
    ramo = .526-.085*v+.035*np.sin(v*6)
    rgb[(abs(u-ramo)<.006)&(v>.17)&(v<.748)] = verde
    for x,y,angulo,comp in ((.52,.39,2.55,.274),(.487,.50,.60,.236),(.455,.635,2.28,.18)):
        a = ((u-x)*cos(angulo)+(v-y)*sin(angulo))/comp
        b = ((v-y)*cos(angulo)-(u-x)*sin(angulo))/comp
        b += .06*np.sin(pi*a)
        folha = (a>0)&(a<1)&(abs(b)<.24*np.sin(pi*a))
        ponto = .92+.12*np.sin(tau*22*(a-.67*abs(b)))+.16*(b>0)
        rgb[folha] = ponto[folha,None]*verde
        rgb[folha&(abs(b)<.014)&(a<.8)] = [.68,.66,.36]
    for x,y in ((.437,.747),(.511,.731),(.492,.806)):
        r = np.hypot(x-u,y-v)
        rgb[r<.037] = [.68,.25,.15]
        rgb[np.hypot(x-u-.01,y-v+.012)<.008] = [.98,.67,.36]
    return tecido("Linho • ramo do pomar", rgb)


def espinha_de_peixe():
    a = abs(u-.5)
    zigue = abs((u*13)%1-.5)
    ponto = np.cos(tau*(v*70+zigue*2)) > .18
    faixa = abs((v*6)%1-.5)
    claro = (faixa<.035)|((faixa>.082)&(faixa<.11))|(a>.476)|((a>.443)&(a<.451))
    tom = .105 + .25*ponto + .41*claro
    return tecido("Lã • telha e aveia", [.644,.245,.16]+tom[:,:,None]*[.31,.574,.504])


musgo = tecido("Sarja • musgo", [.538,.559,.338])
salvia = tecido("Sarja • sálvia", [.38,.435,.255])
linho = bordado()
manta = espinha_de_peixe()
cru = cor("Fio de algodão cru", (.767,.589,.356))
vivo = cor("Debrum oliva", (.175,.183,.072))
estofado = colecao("04 • Assento e almofadas")


def assento():
    # Cada volta contorna os quatro cantos. A costura acompanha o estofado.
    def volta(r,z):
        pontos = []
        for k,(x,y) in enumerate(((1,1),(-1,1),(-1,-1),(1,-1))):
            for i in range(9):
                a = (k+i/8)*pi/2
                pontos.append((x*1.126+r*cos(a), y*.281+r*sin(a), z))
        return pontos

    aneis = [volta(r,z) for r,z in ((.055,.409),(.08,.415),(.095,.434),(.101,.467),
                                    (.102,.506),(.10,.548),(.09,.576),(.069,.593),(.04,.6))]
    n = len(aneis[0])
    faces = [(i+n*j,(i+1)%n+n*j,(i+1)%n+n*(j+1),i+n*(j+1))
             for j in range(len(aneis)-1) for i in range(n)]
    faces.extend([tuple(reversed(range(n))),tuple(range(8*n,9*n))])
    obj = malha(estofado,"Assento",musgo,sum(aneis,[]),faces)
    uv = obj.data.uv_layers.new()
    for pol in obj.data.polygons:
        eixo = max(range(3),key=lambda i: abs(pol.normal[i]))
        for idx in pol.loop_indices:
            x,y,z = obj.data.vertices[obj.data.loops[idx].vertex_index].co
            uv.data[idx].uv = ((y if eixo==0 else x)*1.7, (y if eixo==2 else z)*1.7)
    triangulos = obj.modifiers.new("Triangular as tampas na exportação", 'TRIANGULATE')
    triangulos.min_vertices = 5
    cordao(estofado,"Vivos do assento",vivo,[volta(.10,.554),volta(.098,.446)],.0045,True).parent = obj


def almofada(nome, mat, centro, largura, altura, angulos):
    def ponto(u,v,sinal):
        x,z = 2*u-1, 2*v-1
        volume = max(0,(1-x*x)*(1-z*z))**.46
        vincos = .007*sin(22*z+5*x)*x**6 + .009*cos(19*x-3*z)*z**6
        for a,b in ((-.67,.4),(-.45,-.21),(.65,-.38),(.87,.46)):
            vincos -= .028*exp(-((x-a+b*(1-abs(z)))*21)**2)*z**4
        d = (.127+vincos*2)*volume
        return (largura*.5*x*(.91+.09*z*z)+.006*sin(8*z+2*x),
                sinal*d+.01*sin(6*x+4*z),
                altura*.5*z*(.91+.09*x*x)+.009*cos(7*x-z)+.004*sin(16*x))

    frente = superficie(estofado,nome,mat,54,40,lambda u,v:ponto(u,v,-1))
    frente.location, frente.rotation_euler = centro,angulos
    costas = superficie(estofado,"Costas • "+nome,mat,36,32,lambda u,v:ponto(u,v,1),True)
    costas.parent = frente
    costura = []
    for a,b,c,d in ((0,0,1,0),(1,0,1,1),(1,1,0,1),(0,1,0,0)):
        costura.extend(ponto(a+(c-a)*i/54,b+(d-b)*i/54,0) for i in range(54))
    cordao(estofado,"Vivo • "+nome,cru if mat==linho else vivo,[costura],.005,True).parent = frente


assento()
almofada("Almofada de apoio",salvia,(-.886,.19,.843),.585,.574,(-.362,-.105,.104))
almofada("Almofada bordada",linho,(-.626,-.095,.78),.527,.461,(-.326,.071,-.138))

tecelagem = colecao("05 • Manta e franjas")


def dobra(u,v):
    # Distância ao longo do tecido. A volta de 90° segue o raio do assento.
    s = v*(.91+.114*u+.017*sin(9*u+.55))
    x = .533+.663*u+.202*(1-u)*sin(1.33*v)+.009*cos(13*v+u)
    fase = tau*(3.35*u+.23*sin(5*v+2*u)+.093*cos(13*u))
    prega = .015*sin(fase)+.005*cos(fase*2.3+4*v)+.006*sin(15*u-5*v)
    r = .120+prega
    if s < .55:
        y = .255-s
        z = .514+r+.056*exp(-((s-.105-.064*cos(8*u))/.051)**2)
        z += .034*cos(26*s+8*u)*exp(-s*5)
        apoio = min(1, u*14, (1-u)*14, s*19, (.55-s)*6)
        z = .606 + max(.001,z-.606)*apoio + (.514+r-.606)*max(0,1-(.55-s)*6)
    else:
        arco = min((s-.55)/.101,pi/2)
        y = -.295-(r+.012)*sin(arco)
        z = .514+r*cos(arco)-max(0,s-.55-.101*pi/2)
    return Vector((x,y,z))


pano = superficie(tecelagem,"Manta",manta,68,92,dobra,True)
bainha = pano.modifiers.new("Bainha", 'SOLIDIFY')
bainha.thickness = .006
cordao(tecelagem,"Debrum da manta",cru,
       [[dobra(lado,i/92) for i in range(93)] for lado in (0,1)],.003).parent = pano
franjas = []
for i in range(39):
    t = (i+.5)/39
    inicio = dobra(t,1)
    comprimento = .117+rng.uniform(-.015,.012)
    for lado in (-1,1):
        caminho = []
        for j in range(11):
            f = j/10
            x = lado*(.002*cos(14*f)+.003*f)+.008*f*sin(i*3+f)
            caminho.append(inicio+Vector((x,-.006*sin(pi*f)-.003*lado*sin(f*13),-f*comprimento)))
        franjas.append(caminho)
cordao(tecelagem,"Franjas torcidas",cru,franjas,.00275).parent = pano

for area in bpy.context.screen.areas:
    if area.type == 'VIEW_3D':
        vista = area.spaces.active
        vista.region_3d.view_rotation = Quaternion((0,0,1),.25) @ Quaternion((1,0,0),1.24)
        vista.region_3d.view_location = (0,0,.51)
        vista.region_3d.view_distance = 3.85
        vista.region_3d.view_perspective = 'ORTHO'
        vista.shading.type = 'MATERIAL'
        vista.overlay.show_overlays = False
bpy.ops.wm.save_as_mainfile(filepath=str(saida),compress=True)
