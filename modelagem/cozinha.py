"""Gera uma fonte nova do móvel da cozinha no Blender, em metros."""
from math import cos, sin, pi, tau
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
cena.name = "Gearberry • Cozinha"
cena.unit_settings.system = 'METRIC'

sys.path.insert(0, str(Path(__file__).resolve().parent))
from marcenaria import (bloco, carvalho, colecao, cordao, latao, malha,
                        nogueira, puxador)


def acabamento(nome, rgb, metal=0, aspereza=.5):
    mat = bpy.data.materials.new(nome)
    mat.diffuse_color = (*rgb, 1)
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = mat.diffuse_color
    bsdf.inputs["Metallic"].default_value = metal
    bsdf.inputs["Roughness"].default_value = aspereza
    return mat


def pintura():
    mat = carvalho.copy()
    mat.name = "Sálvia • pintura sobre carvalho"
    mat["pintura"] = True
    tex = next(n for n in mat.node_tree.nodes if n.type == 'TEX_IMAGE' and n.image.name=="Carvalho")
    img = tex.image.copy()
    img.name = "Sálvia"
    pixels = np.array(img.pixels[:], dtype=np.float32).reshape(-1,4)
    veio = pixels[:,0:1]-.55
    pixels[:,:3] = [.447,.508,.384]+veio*[.37,.32,.27]
    img.pixels.foreach_set(pixels.ravel())
    img.update()
    img.pack()
    tex.image = img
    return mat


verde = pintura()
cobre = acabamento("Cobre escovado", (.83,.314,.123), .73,.235)
creme = acabamento("Grés • marfim", (.92,.82,.648), 0,.23)
escuro = acabamento("Ferro brunido", (.056,.045,.038), .45,.43)
fundo = acabamento("Sombra", (.014,.01,.005))
base = colecao("01 • Estrutura e tampo")
portas = colecao("02 • Armários")
gavetas = colecao("03 • Gavetas")
pia = colecao("04 • Cuba de fazenda")
metal = colecao("05 • Misturador de ponte")


def torno(grupo, nome, mat, origem, perfil, eixo=(0,0,1), lados=32):
    pontos = [(r*cos(tau*i/lados),r*sin(tau*i/lados),z)
              for z,r in perfil for i in range(lados)]
    faces = []
    for j in range(len(perfil)-1):
        for i in range(lados):
            a,b = j*lados+i,j*lados+(i+1)%lados
            faces.append((a,b,b+lados,a+lados))
    faces += [tuple(reversed(range(lados))),tuple(range(len(pontos)-lados,len(pontos)))]
    obj = malha(grupo,nome,mat,pontos,faces)
    for pol in obj.data.polygons[-2:]:
        pol.use_smooth = False
    obj.modifiers.new("Tampas", 'TRIANGULATE').min_vertices = 5
    obj.location = origem
    obj.rotation_euler = Vector(eixo).to_track_quat('Z','Y').to_euler()
    return obj


def painel(x,z,w,h,macaneta):
    grupo = portas if macaneta else gavetas
    partes = set(grupo.objects)
    frente = bloco(grupo,"Porta" if macaneta else "Gaveta",verde,(x,-.36,z),(w,.032,h))
    for lado in (-1,1):
        bloco(grupo,"Montante",verde,(x+lado*(w-.05)/2,-.381,z),(.05,.017,h),.004)
        bloco(grupo,"Travessa",verde,(x,-.381,z+lado*(h-.05)/2),(w-.1,.017,.05),.004)
    bloco(grupo,"Almofada",verde,(x,-.377,z),(w-.111,.016,h-.111),.007)
    if macaneta:
        torno(grupo,"Botão",latao,(x+macaneta*(w/2-.042),-.387,z+h/2-.057),
              [(0,.023),(.004,.023),(.009,.012),(.024,.01),(.029,.021),
               (.04,.026),(.051,.022),(.057,.01),(.058,.004)],(0,-1,0))
        for dz in (-.31,.31):
            torno(grupo,"Dobradiça",cobre,(x-macaneta*w/2,-.384,z+dz*h),
                  [(-.035,.008),(-.03,.011),(.03,.011),(.035,.008)])
    else:
        bloco(grupo,"Roseta",nogueira,(x,-.388,z),(.205,.01,.04),.004)
        puxador(grupo,x,z)
        bloco(grupo,"Fundo",carvalho,(x,-.025,z-h/2+.025),(w-.04,.64,.02))
        for lado in (-1,1):
            bloco(grupo,"Lateral",carvalho,(x+lado*(w/2-.03),-.025,z),(.02,.64,h-.045))
        bloco(grupo,"Traseira",carvalho,(x,.285,z),(w-.08,.02,h-.045))
    for parte in set(grupo.objects)-partes-{frente}:
        parte.parent = frente
        parte.location -= frente.location


bloco(base,"Rodapé",nogueira,(0,0,.056),(4.02,.667,.112))
bloco(base,"Soleira",verde,(0,0,.112),(4.08,.777,.052))
bloco(base,"Costas",nogueira,(0,.371,.49),(4.08,.042,.78))
for x in (-2.017,-1.36,-.699,.279,.737,1.827,2.02):
    bloco(base,"Divisória",verde,(x,0,.49),(.041,.773,.755))
for a,b in [(-2.085,-.69),(.27,.76),(1.8,2.085)]:
    bloco(base,"Tampo de carvalho",carvalho,((a+b)/2,0,.9),(b-a,.9,.08),.012)
bloco(base,"Apoio da torneira",carvalho,(-.21,.329,.9),(.96,.242,.08),.006)
bloco(base,"Espelho",carvalho,(0,.42,.992),(4.16,.054,.11),.008)
bloco(base,"Nicho do fogão",escuro,(1.28,0,.509),(1.04,.851,.816))
bloco(base,"Acabamento lateral",verde,(1.923,0,.487),(.178,.754,.75))
for x,w in [(-1.678,.615),(-1.03,.613),(.505,.408)]:
    painel(x,.756,w,.193,0)
    if x < -1.4:
        painel(x,.397,w,.503,1)
    else:
        painel(x,.52,w,.245,0)
        painel(x,.266,w,.241,0)
for lado in (-1,1):
    painel(-.21+lado*.233,.38,.457,.466,-lado)
bloco(base,"Apoio da cuba",verde,(-.21,0,.649),(.966,.78,.056))


def cuba():
    # Seção contínua do avental externo até o fundo côncavo.
    perfil = [(.423,.30,.046,.674),(.46,.335,.062,.681),(.477,.35,.066,.708),
              (.477,.35,.065,.93),(.474,.348,.066,.948),(.465,.339,.066,.959),
              (.432,.306,.078,.959),(.417,.291,.08,.951),(.412,.286,.081,.932),
              (.394,.268,.089,.772),(.382,.256,.094,.75),(.357,.231,.097,.736),
              (.312,.202,.109,.731),(.10,.10,.099,.718),(.052,.052,.051,.714)]
    pontos,faces = [],[]
    n = 52
    for w,d,r,z in perfil:
        for k,(sx,sy) in enumerate(((1,1),(-1,1),(-1,-1),(1,-1))):
            for i in range(13):
                a = pi/2*(k+i/12)
                pontos.append((-.21+sx*(w-r)+r*cos(a),-.14+sy*(d-r)+r*sin(a),z))
    for j in range(len(perfil)-1):
        for i in range(n):
            a,b = j*n+i,j*n+(i+1)%n
            faces.append((a,b,b+n,a+n))
    faces += [tuple(reversed(range(n))),tuple(range(len(pontos)-n,len(pontos)))]
    obj = malha(pia,"Cuba",creme,pontos,faces)
    obj.modifiers.new("Triangular tampas",'TRIANGULATE').min_vertices = 5
    torno(pia,"Válvula",latao,(-.21,-.14,.714),[(0,.059),(.003,.059),(.006,.054),(.006,.042),(.002,.041)])
    torno(pia,"Cesto",escuro,(-.21,-.14,.716),[(0,.041),(.002,.041)])
    for i in range(6):
        a = i*tau/6
        bloco(pia,"Grelha",latao,(-.21+.022*cos(a),-.14+.022*sin(a),.719),
              (.042,.006,.004),.001).rotation_euler.z = a
    torno(pia,"Centro",latao,(-.21,-.14,.719),[(0,.012),(.005,.01)])


cuba()

# Ponte e registros em cruz com pastilhas de porcelana.
y = .304
for lado in (-1,1):
    x = -.21+lado*.175
    torno(metal,"Registro",cobre,(x,y,.94),
          [(0,.046),(.009,.046),(.017,.039),(.021,.027),(.066,.022),
           (.08,.035),(.098,.038),(.12,.029),(.144,.018),(.16,.018),(.163,.026),(.17,.026)])
    for eixo in ((1,0,0),(0,1,0)):
        torno(metal,"Cruzeta",cobre,(x,y,1.135),
              [(-.069,.005),(-.064,.012),(-.055,.013),(-.042,.008),(.042,.008),
               (.055,.013),(.064,.012),(.069,.005)],eixo)
    torno(metal,"Volante",latao,(x,y,1.108),[(0,.014),(.027,.022),(.04,.02)])
    torno(metal,"Porcelana",creme,(x,y,1.148),[(0,.015),(.004,.015),(.006,.01)])

torno(metal,"Ponte",cobre,(-.21,y,1.037),
      [(-.174,.02),(-.135,.02),(-.133,.027),(-.121,.027),(-.116,.018),
       (.116,.018),(.121,.027),(.133,.027),(.135,.02),(.174,.02)],(1,0,0))
torno(metal,"Coluna",cobre,(-.21,y,.94),
      [(0,.04),(.008,.04),(.015,.032),(.054,.024),(.068,.039),(.118,.04),
       (.14,.03),(.15,.024),(.167,.034),(.18,.034),(.188,.024),(.21,.023)])
arco = [(-.21,y,1.14)]+[(-.21,y-.19+.19*cos(i*pi/48),1.328+.19*sin(i*pi/48)) for i in range(49)]
bica = cordao(metal,"Bica curva",cobre,[arco],.021)
bica.data.bevel_resolution = 5
torno(metal,"Arejador",cobre,(-.21,y-.38,1.328),
      [(-.061,.031),(-.052,.031),(-.044,.027),(-.019,.025),(-.012,.029),(-.006,.029),(.006,.021)])
torno(metal,"Saída",escuro,(-.21,y-.38,1.266),[(0,.023),(.003,.023)])

for peca in metal.objects:
    peca.location.x -= .105

detalhes = colecao("06 • Acessórios do tampo")
torno(detalhes,"Saboneteira",creme,(.387,.191,.94),
      [(0,.06),(.012,.073),(.163,.073),(.184,.067),(.193,.04),(.196,.024)])
torno(detalhes,"Bomba",latao,(.387,.191,1.136),
      [(0,.031),(.021,.031),(.022,.012),(.059,.012),(.06,.021),(.071,.021)])
cordao(detalhes,"Dosador",escuro,[[(.387,.191,1.2),(.319,.174,1.2),(.307,.17,1.189)]],.008)
torno(detalhes,"Faixa",verde,(.387,.191,1.038),[(0,.0748),(.011,.0748)])

# A borda torneada deixa as frutas visíveis da entrada.
torno(detalhes,"Fruteira",nogueira,(-1.136,-.095,.94),
      [(0,.103),(.017,.115),(.025,.11),(.048,.159),(.105,.209),
       (.142,.224),(.149,.222),(.15,.21),(.103,.193),(.05,.132),(.043,.075)])
cordao(detalhes,"Aro",latao,[[(-1.136+.222*cos(i*tau/64),-.095+.222*sin(i*tau/64),1.077) for i in range(64)]],.003,True)
vermelho = acabamento("Maçã • rubi",(.51,.038,.015),0,.34)
ouro = acabamento("Maçã • dourada",(.78,.322,.035),0,.37)
for i,(x,y,z) in enumerate([(-.107,0,.118),(.012,.096,.13),(.099,-.044,.128),
                              (-.035,-.104,.13),(-.017,.005,.223)]):
    fruta = torno(detalhes,"Maçã",ouro if i in (0,2) else vermelho,
                  (-1.136+x,-.095+y,.94+z),
                  [(-.058,.009),(-.064,.032),(-.054,.051),(-.015,.068),
                   (.018,.074),(.045,.067),(.063,.045),(.06,.029),(.044,.008)],lados=24)
    fruta.rotation_euler.y = .33*cos(i*3)
    haste = torno(detalhes,"Talo",nogueira,(0,0,.041),[(0,.005),(.044,.004)],(.18,0,1),10)
    haste.parent = fruta

for area in bpy.context.screen.areas:
    if area.type == 'VIEW_3D':
        vista = area.spaces.active
        vista.region_3d.view_rotation = Quaternion((0,0,1),.25) @ Quaternion((1,0,0),1.21)
        vista.region_3d.view_location = (0,0,.74)
        vista.region_3d.view_distance = 6.2
        vista.region_3d.view_perspective = 'ORTHO'
        vista.shading.type = 'MATERIAL'
        vista.overlay.show_overlays = False
bpy.ops.wm.save_as_mainfile(filepath=str(saida),compress=True)
