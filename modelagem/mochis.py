"""Gera uma nova fonte editável da família de Mochis em metros. Frente em -Y."""
from math import cos, sin, pi, tau, sqrt
from pathlib import Path
import sys

import bpy
import bmesh
from mathutils import Vector, Quaternion
import numpy as np

saida = Path(sys.argv[sys.argv.index("--")+1]).resolve()
if not bpy.app.background or saida.suffix != ".blend" or saida.exists():
    raise RuntimeError("Use --background e escolha um novo arquivo .blend.")

bpy.ops.wm.read_factory_settings(use_empty=True)
cena = bpy.context.scene
cena.name = "Gearberry • Mochis"
cena.unit_settings.system = "METRIC"

# Corpo, interior da orelha, ponta e pés. Pranchas 16 (A) e 18 (G).
paleta = {
    "Branco":  ("fff5ef", "ffb4a5", "ec8177", "bd7042"),
    "Amarelo": ("ffe9b8", "ffcf72", "e9a642", "bd7042"),
    "Cinza":   ("d4ced0", "c7c2c2", "a59a96", "bd7042"),
    "Azul":    ("bbdeff", "96c5ef", "689acc", "bd7042"),
    "Preto":   ("392f3c", "362533", "ffead1", "ffead1"),
}


def rgb(hexadecimal):
    return np.array(list(bytes.fromhex(hexadecimal)))/255


def material(nome, tom, textura=None):
    m = bpy.data.materials.new(nome)
    m.diffuse_color = (*((rgb(tom)+.055)/1.055)**2.4,1)
    bsdf = m.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = m.diffuse_color
    bsdf.inputs["Roughness"].default_value = .69
    if textura is not None:
        h,w,_ = textura.shape
        img = bpy.data.images.new(nome, width=w, height=h, alpha=False)
        pixels = np.ones((h,w,4),np.float32)
        pixels[:,:,:3] = np.clip(textura,0,1)
        img.pixels.foreach_set(pixels.ravel())
        img.update()
        img.pack()
        no = m.node_tree.nodes.new("ShaderNodeTexImage")
        no.image = img
        no.location = (-510,280)
        no.extension = 'EXTEND'
        m.node_tree.links.new(no.outputs["Color"],bsdf.inputs["Base Color"])
    return m


def mistura(a,b,peso):
    t = np.clip(peso,0,1)[:,:,None]
    return a+(b-a)*t*t*(3-2*t)


def pinturas(cor):
    pele,miolo,ponta,pes = paleta[cor]
    base = rgb(pele)
    v,u = np.mgrid[0:1:256j,0:1:512j]
    # O eixo central do mapa passa entre os olhos.
    angulo = (u-.5)*tau
    altura = np.sin((v-.5)*pi)
    r = np.hypot(angulo/1.15,(altura+.78)/.63)
    if cor == "Preto":
        # A mancha começa redonda no peito e envolve toda a base do corpo.
        limite = -.18 - .49*(1-np.cos(angulo)) - .24*(1-np.cos(angulo))**2
        tinta = mistura(base,rgb("ffe9d3"),(np.maximum(limite,-.955)-altura+.014)*34)
    else:
        tinta = mistura(base,rgb("fff7eb"),(1.23-r)*.40)
    corpo = material("Barriga • "+cor,pele,tinta)
    t,a = np.mgrid[0:1:256j,0:1:128j]
    faixa = np.cos(a*tau)
    dentro = mistura(base,rgb(miolo),(faixa-.29)*2.85*t**.55)
    borda = mistura(dentro,rgb(ponta),(t-(.68 if cor=="Preto" else .52)) *
                     (9 if cor=="Preto" else 1.99))
    orelha = material("Pétala • "+cor,pele,borda)
    return corpo,orelha,material("Braços • "+cor,pele),material("Pés • "+cor,pes)


def grupo(nome, pai, origem):
    obj = bpy.data.objects.new(nome,None)
    obj.empty_display_size = .035
    colecao.objects.link(obj)
    obj.parent = pai
    obj.location = origem
    return obj


def superficie(nome, pai, mat, ponto, n=24, m=16, origem=(0,0,0)):
    # A malha é desenhada em coordenadas da peça. A origem define o pivô animado.
    uvs = [(i/n,j/m) for j in range(m+1) for i in range(n+1)]
    verts = [Vector(ponto(u,v))-Vector(origem) for u,v in uvs]
    faces = []
    for j in range(m):
        for i in range(n):
            k = j*(n+1)+i
            faces.append((k,k+1,k+n+2,k+n+1))
    mesh = bpy.data.meshes.new(nome)
    mesh.from_pydata(verts,[],faces)
    if mat.node_tree.nodes.get("Image Texture"):
        uv = mesh.uv_layers.new()
        for i,loop in enumerate(mesh.loops):
            uv.data[i].uv = uvs[loop.vertex_index]
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=.00001)
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:])
    bm.to_mesh(mesh)
    bm.free()
    mesh.shade_smooth()
    mesh.materials.append(mat)
    obj = bpy.data.objects.new(nome,mesh)
    colecao.objects.link(obj)
    obj.parent = pai
    obj.location = origem
    while pai != raiz:
        obj.location -= pai.location
        pai = pai.parent
    return obj


def corpo(u,v):
    a = (u-.5)*tau
    b = (v-.5)*pi
    r = cos(b)*(1-.162*sin(b))
    return (.302*r*sin(a),-.279*r*cos(a),.424+.356*sin(b))


def rosto(x,z):
    h = (z-.424)/.356
    return -.279*sqrt((1-h*h)*(1-.162*h)**2-(x/.302)**2)


def membro(nome,pai,mat,inicio,fim,raio,achatamento=1):
    a,b = Vector(inicio),Vector(fim)
    eixo = (b-a).normalized()
    normal = eixo.cross(Vector((0,1,0))).normalized()
    lateral = normal.cross(eixo)
    def ponto(u,v):
        t = .5-.5*cos(pi*v)
        r = raio*sin(pi*v)*(1.14-.28*t)
        return a.lerp(b,t)+r*(normal*cos(tau*u)*achatamento+lateral*sin(tau*u))
    return superficie(nome,pai,mat,ponto,24,18,inicio)


def traco(nome,pai,mat,caminho,espessura,n=22):
    def ponto(u,v):
        centro = Vector(caminho(v))
        eixo = (Vector(caminho(min(1,v+.001)))-Vector(caminho(max(0,v-.001)))).normalized()
        normal = eixo.cross(Vector((0,1,0))).normalized()
        r = espessura*sin(v*pi)**.34
        return centro+r*(normal*cos(tau*u)+eixo.cross(normal)*sin(tau*u))
    return superficie(nome,pai,mat,ponto,10,n,caminho(.5))


def expressao(pai,escura):
    tinta = marfim if escura else cafe
    for lado in (-1,1):
        def olho(t):
            x = lado*(.067+.124*t)
            z = .536+.025*(1-(2*t-1)**2)-.004*t
            return (x,rosto(x,z)-.002,z)
        traco("Olho",pai,tinta,olho,.0086)
        for i in range(2):
            def gota(u,v):
                r = (.012-.003*i)*sin(pi*v)**.75*(1.4-.96*v)
                x = lado*(.164+.031*i+.01*v+r*cos(tau*u))
                z = .45+.015*i+(.042-.009*i)*v
                return x,rosto(x,z)-.001+r*.38*sin(tau*u),z
            superficie("Sarda",pai,damasco if escura else coral,gota,16,12,
                       (.18*lado,-.215,.48))
    def boca(t):
        x = .136*(t-.5)
        z = .486+.011*(2*t-1)**6+.0025*cos(tau*(2*t-1))
        return x,rosto(x,z)-.002,z
    traco("Sorriso",pai,tinta,boca,.008,32)


def petala(nome,pai,mat,lado):
    def ponto(u,t):
        # Curva de uma pétala virada para fora, com a borda dobrada para a frente.
        a = tau*u
        x = .095+.51*t-.041*t*t
        z = .744-.222*t-.585*t*t+.335*t**3+.019*sin(3*pi*t)
        largura = .078*sin(pi*t)**.78*(.90+.26*t)
        faixa = largura*sin(a)
        y = -.065-.027*sin(pi*t)-.031*t-.48*largura*cos(a)
        y += largura*(.60-.88*t)*sin(a)-.051*sin(pi*t)*sin(a)**2
        y += .021*sin(pi*t)*max(0,cos(a))**5
        return (lado*(x+.75*faixa),y,z+.79*faixa)
    return superficie(nome,pai,mat,ponto,32,40,(lado*.122,-.065,.712))


def broto(pai,cor):
    g = grupo("Broto"+cor,pai,(0,0,.348))
    def haste(t):
        return (.003*sin(t*pi),-.006*t,.759+.119*t)
    traco("Haste",g,caule,haste,.011)
    for lado in (-1,1):
        def folha(u,t):
            a = tau*u
            largura = sin(pi*t)**.81
            y = sin(a)*largura
            x = .218*t+.018*t*t
            z = .842+.239*t-.099*t*t+.015*sin(pi*t)
            return (lado*(x-.031*y),-.062*y-.015*t,
                    z+.058*y+.009*cos(a)*largura+.024*abs(y))
        superficie("Folha",g,verde,folha,24,24,(0,0,.842))
        def veio(t):
            return folha(0,t)
        traco("Nervura",g,lima,veio,.0036)
        traco("Nervura inferior",g,lima,lambda t: folha(.5,t),.0025)


cafe = material("Café","312024")
marfim = material("Baunilha","fff0d2")
damasco = material("Damasco","ffac82")
coral = material("Tangerina","ff702e")
caule = material("Caule","6d841d")
lima = material("Nervura","c0d555")
v,u = np.mgrid[0:1:128j,0:1:128j]
fibra = .055*np.cos(34*v-4.4*np.abs(np.sin(tau*u)))**5
verde = material("Broto","98bb26",mistura(rgb("78971a"),rgb("cbef41"),
                 .18+.75*v+fibra+.14*np.sin(tau*u)))

for i,cor in enumerate(paleta):
    colecao = bpy.data.collections.new(cor)
    cena.collection.children.link(colecao)
    raiz = grupo(cor,None,((i-2)*1.23,0,0))
    pele,orelha,braco,pe = pinturas(cor)
    tronco = superficie("Corpo"+cor,raiz,pele,corpo,64,44,(0,0,.424))
    expressao(tronco,cor=="Preto")
    broto(tronco,cor)
    for lado,sigla in [(-1,"E"),(1,"D")]:
        petala("Orelha"+sigla+cor,tronco,orelha,lado)
        membro("Braco"+sigla+cor,tronco,braco,(lado*.222,-.112,.422),
               (lado*.327,-.18,.247),.060,.89)
        membro("Pe"+sigla+cor,raiz,pe,(lado*.084,.01,.147),
               (lado*.311,-.082,.012),.085,.65)

for area in bpy.context.screen.areas:
    if area.type == 'VIEW_3D':
        vista = area.spaces.active
        vista.region_3d.view_rotation = Quaternion((1,0,0),pi/2)
        vista.region_3d.view_location = (0,0,.5)
        vista.region_3d.view_distance = 8.95
        vista.region_3d.view_perspective = 'ORTHO'
        vista.shading.type = 'MATERIAL'
        vista.overlay.show_overlays = False

bpy.ops.wm.save_as_mainfile(filepath=str(saida),compress=True)
