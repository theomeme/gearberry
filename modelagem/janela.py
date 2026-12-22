"""Constrói uma nova fonte da janela. Execute pelo Blender em segundo plano."""
from math import cos, sin, pi, tau
from pathlib import Path
import sys

import bpy
import bmesh
import numpy as np
from mathutils import Quaternion, Vector

saida = Path(sys.argv[sys.argv.index("--") + 1]).resolve()
if not bpy.app.background or saida.suffix != ".blend" or saida.exists():
    raise RuntimeError("Escolha um novo arquivo .blend e use --background.")

bpy.ops.wm.read_factory_settings(use_empty=True)
cena = bpy.context.scene
cena.name = "Gearberry • Janela do pomar"
cena.unit_settings.system = 'METRIC'


def material(nome, rgb, metal=0, aspereza=0.5):
    mat = bpy.data.materials.new(nome)
    mat.use_backface_culling = True
    mat.diffuse_color = (*rgb, 1)
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = mat.diffuse_color
    bsdf.inputs["Metallic"].default_value = metal
    bsdf.inputs["Roughness"].default_value = aspereza
    return mat


def carvalho():
    mat = material("Carvalho • mel e canela", (.35, .13, .045), aspereza=.52)
    rng = np.random.default_rng(712)
    h, w = 512, 1024
    y, x = np.mgrid[:h, :w] / np.array([h, w])[:, None, None]

    def ruido(u, v, colunas, linhas):
        grade = rng.uniform(-1, 1, (linhas, colunas))
        a, b = u * colunas, v * linhas
        i, j = np.floor(a).astype(int), np.floor(b).astype(int)
        f, g = a - i, b - j
        f, g = f*f*(3-2*f), g*g*(3-2*g)
        def faixa(k):
            return (1-f)*grade[k % linhas, i % colunas] + f*grade[k % linhas, (i+1) % colunas]
        return (1-g)*faixa(j) + g*faixa(j+1)

    curva = y + .033*ruido(x,y,3,6) + .009*ruido(x,y,7,12)
    anel = np.sin(tau*(curva*31 + .19*ruido(x,curva,4,50)))
    fibra = ruido(x,curva,10,171)
    poro = ruido(x,curva,80,312)
    relevo = .19*anel + .56*fibra + .25*poro
    tom = .56 + .21*ruido(x,y,3,8) + .29*relevo - .2*np.maximum(anel,0)**8
    tom += rng.normal(0,.032,(h,w))
    pixels = np.ones((h,w,4), dtype=np.float32)
    pixels[:,:,:3] = np.clip(np.array([.28,.105,.036]) +
                              tom[:,:,None] * [.52,.42,.25], 0, 1)
    arvore = mat.node_tree
    bsdf = arvore.nodes.get("Principled BSDF")

    def mapa(nome, dados, normal=False):
        imagem = bpy.data.images.new(nome, width=w, height=h, alpha=False)
        if normal:
            imagem.colorspace_settings.name = "Non-Color"
        imagem.pixels.foreach_set(dados.ravel())
        imagem.update()
        imagem.pack()
        tex = arvore.nodes.new('ShaderNodeTexImage')
        tex.image = imagem
        tex.location = (-720, -290 if normal else 230)
        return tex.outputs["Color"]

    arvore.links.new(mapa("Carvalho", pixels), bsdf.inputs["Base Color"])
    dy, dx = np.gradient(relevo)
    normal = np.stack((-dx*.55, -dy*.8, np.ones_like(dx)),axis=-1)
    pixels[:,:,:3] = .5 + .5*normal / np.linalg.norm(normal,axis=-1,keepdims=True)
    no = arvore.nodes.new("ShaderNodeNormalMap")
    no.location = (-400,-230)
    arvore.links.new(mapa("Carvalho_relevo", pixels, True), no.inputs["Color"])
    arvore.links.new(no.outputs["Normal"], bsdf.inputs["Normal"])
    return mat


madeira = carvalho()
nogueira = material("Nogueira escura", (.091,.035,.013))
latao = material("Latão acetinado", (.79,.43,.128), .74, .31)
bronze = material("Bronze envelhecido", (.25,.103,.037), .64, .41)
verde = material("Esmalte verde", (.065,.225,.108), .26, .28)
fruto = material("Esmalte de maçã", (.53,.057,.022), .24, .26)


def colecao(nome):
    grupo = bpy.data.collections.new(nome)
    cena.collection.children.link(grupo)
    return grupo


def malha(grupo, nome, mat, vertices, faces, uvs=None, arredondar=0):
    dados = bpy.data.meshes.new(nome)
    dados.from_pydata(vertices, [], faces)
    dados.update()
    obj = bpy.data.objects.new(nome, dados)
    grupo.objects.link(obj)
    dados.materials.append(mat)
    if uvs:
        mapa = dados.uv_layers.new()
        for i, loop in enumerate(dados.loops):
            mapa.data[i].uv = uvs[loop.vertex_index]
    bm = bmesh.new()
    bm.from_mesh(dados)
    bmesh.ops.remove_doubles(bm, verts=list(bm.verts), dist=0.00001)
    bm.to_mesh(dados)
    bm.free()
    if arredondar:
        borda = obj.modifiers.new("Bordas torneadas", "BEVEL")
        borda.width = arredondar
        borda.segments = 2
        borda.harden_normals = True
        borda.angle_limit = .32
        obj.modifiers.new("Normais", "WEIGHTED_NORMAL")
    return obj


def aro(grupo, nome, mat, perfil, face=1, partes=1, folga=0, centro=(0,0), passos=96):
    vertices, faces, uvs = [], [], []
    n = len(perfil)
    for q in range(partes):
        inicio = len(vertices)
        angulo = tau / partes
        for i in range(passos+1):
            a = q*angulo + folga + (angulo-2*folga)*i/passos
            for j,(r,d) in enumerate(perfil):
                vertices.append((centro[0]+r*cos(a), -face*d, centro[1]+r*sin(a)))
                uvs.append((i/passos + .23*q, (r+d)*1.74 + .331*q))
                if i == passos:
                    continue
                p = inicio + i*n
                k = (j+1) % n
                faces.append((p+j, p+j+n, p+k+n, p+k))
        if folga:
            faces.extend([tuple(inicio+j for j in range(n)),
                          tuple(inicio+passos*n+j for j in reversed(range(n)))])
    if face < 0:
        faces = [tuple(reversed(f)) for f in faces]
    obj = malha(grupo, nome, mat, vertices, faces, uvs if mat == madeira else None)
    for poligono in obj.data.polygons:
        poligono.use_smooth = len(poligono.vertices) == 4
    for aresta in obj.data.edges:
        a, b = [obj.data.vertices[k].co for k in aresta.vertices]
        if abs(a.y - b.y) < 1e-6 and abs(a.length - b.length) < 1e-5:
            aresta.use_edge_sharp = True
    if folga:
        obj.modifiers.new("Triangular tampas", "TRIANGULATE").min_vertices = 5
    return obj


def moldura(grupo, nome, mat, raio, largura, inicio, fim, face, bisel=0):
    a,b = raio-largura/2,raio+largura/2
    perfil = [(a+bisel,inicio), (b-bisel,inicio), (b,inicio+bisel),
              (b,fim-bisel), (b-bisel,fim), (a+bisel,fim),
              (a,fim-bisel), (a,inicio+bisel)]
    aro(grupo,nome,mat,perfil,face)


def botao(grupo, nome, mat, centro, raios, giro=0):
    vertices, faces = [], []
    for j in range(7):
        b = pi*j/6
        for i in range(12):
            a = tau*i/12
            x = raios[0]*sin(b)*cos(a)
            z = raios[2]*sin(b)*sin(a)
            vertices.append((centro[0]+x*cos(giro)-z*sin(giro),centro[1]-raios[1]*cos(b),
                             centro[2]+x*sin(giro)+z*cos(giro)))
            if j < 6:
                p = 12*j+i
                k = 12*j+(i+1)%12
                if j == 0:
                    faces.append((p,p+12,k+12))
                elif j == 5:
                    faces.append((p,p+12,k))
                else:
                    faces.append((p,p+12,k+12,k))
    obj = malha(grupo,nome,mat,vertices,faces)
    for f in obj.data.polygons:
        f.use_smooth = True


caixilho = colecao("01 • Caixilho")
vidro = material("Vidro claro", (.61,.84,.87), aspereza=.15)
vidro.use_backface_culling = False
vidro.surface_render_method = 'BLENDED'
vidro.node_tree.nodes.get("Principled BSDF").inputs["Alpha"].default_value = .055
vidro.diffuse_color = (.61,.84,.87,.055)
disco = [(1.183*cos(tau*i/96),0,1.183*sin(tau*i/96)) for i in range(96)]
malha(caixilho, "Vidraça", vidro, disco, [tuple(range(96))])
moldura(caixilho,"Batente",madeira,1.242,.106,-.122,.122,1,.006)
moldura(caixilho,"Friso interno",bronze,1.185,.016,-.021,.021,1,.004)
for face,nome in [(1,"02 • Cozinha"),(-1,"03 • Varanda")]:
    grupo = colecao(nome)
    moldura(grupo,"Base de nogueira",nogueira,1.338,.30,.086,.119,face,.006)
    perfil = [(1.207,.108),(1.467,.108),(1.467,.138),(1.457,.149),
              (1.427,.152),(1.41,.168),(1.394,.176),(1.283,.176),
              (1.269,.16),(1.251,.16),(1.232,.14),(1.207,.14)]
    aro(grupo,"Aduelas",madeira,perfil,face,partes=12,folga=.0017,passos=10)
    moldura(grupo,"Aro exterior",bronze,1.471,.022,.109,.146,face,.005)
    moldura(grupo,"Filete externo",latao,1.424,.014,.143,.162,face,.004)
    moldura(grupo,"Filete interno",latao,1.259,.016,.152,.167,face,.003)
    moldura(grupo,"Borda da luz",nogueira,1.208,.036,.107,.151,face,.006)
    for i in range(0,12,2):
        a = tau*i/12
        pontos = [(1.272,-.028),(1.288,-.041),(1.39,-.041),(1.406,-.028),
                  (1.406,.028),(1.39,.041),(1.288,.041),(1.272,.028)]
        vertices = [(r*cos(a)-t*sin(a),-face*d,r*sin(a)+t*cos(a))
                    for d in (.165,.185) for r,t in pontos]
        faces = [tuple(reversed(range(8))),tuple(range(8,16))]
        faces.extend((j,(j+1)%8,8+(j+1)%8,8+j) for j in range(8))
        if face<0:
            faces = [tuple(reversed(f)) for f in faces]
        malha(grupo,"Cinta",bronze,vertices,faces,arredondar=.004)
        for r in (1.298,1.38):
            botao(grupo,"Rebite",latao,(r*cos(a),-face*.185,r*sin(a)),(.014,.009,.014))
    for s in (-1,1):
        r = 1.348
        botao(grupo,"Folha dourada",latao,(s*.061,-face*.183,r+.021),(.054,.015,.027),s*.48)
        botao(grupo,"Folha verde",verde,(s*.061,-face*.191,r+.021),(.047,.013,.020),s*.48)
    botao(grupo,"Berço",latao,(0,-face*.184,1.315),(.046,.02,.044))
    botao(grupo,"Maçã",fruto,(0,-face*.193,1.315),(.038,.021,.036))

for obj in cena.objects:
    if obj.type == 'MESH':
        centro = sum((v.co for v in obj.data.vertices), Vector()) / len(obj.data.vertices)
        for vertice in obj.data.vertices:
            vertice.co -= centro
        obj.location = centro
        obj.data.update()

bpy.context.preferences.filepaths.save_version = 0
for area in bpy.context.screen.areas:
    if area.type == "VIEW_3D":
        vista = area.spaces.active
        vista.region_3d.view_rotation = Quaternion((1,0,0),pi/2)
        vista.region_3d.view_distance = 5
        vista.region_3d.view_perspective = 'ORTHO'
        vista.shading.type = 'MATERIAL'
        vista.shading.show_cavity = True
        vista.shading.show_object_outline = False
        vista.overlay.show_overlays = False
bpy.ops.wm.save_as_mainfile(filepath=str(saida), compress=True)
