"""Acabamentos, perfis e ferragens do mobiliário da casa."""
from math import cos, sin, pi, tau
from pathlib import Path
import bpy

# Cópias locais dos acabamentos que a marcenaria divide com a janela.
with bpy.data.libraries.load(str(Path(__file__).with_name("Janela.blend"))) as (_, destino):
    destino.materials = ["Carvalho • mel e canela", "Nogueira escura",
                         "Latão acetinado", "Bronze envelhecido"]
carvalho, nogueira, latao, bronze = destino.materials


def colecao(nome):
    grupo = bpy.data.collections.new(nome)
    bpy.context.scene.collection.children.link(grupo)
    return grupo


def malha(grupo, nome, mat, pontos, faces, uvs=None):
    dados = bpy.data.meshes.new(nome)
    dados.from_pydata(pontos, [], faces)
    dados.materials.append(mat)
    obj = bpy.data.objects.new(nome, dados)
    grupo.objects.link(obj)
    if uvs is not None:
        uv = dados.uv_layers.new()
        for i, loop in enumerate(dados.loops):
            uv.data[i].uv = uvs[loop.vertex_index]
    dados.shade_smooth()
    return obj


def superficie(grupo, nome, mat, n, m, ponto, inverter=False):
    uvs = [(i/n, j/m) for j in range(m+1) for i in range(n+1)]
    faces = []
    for j in range(m):
        for i in range(n):
            a = j*(n+1) + i
            face = (a, a+1, a+n+2, a+n+1)
            faces.append(face[::-1] if inverter else face)
    return malha(grupo, nome, mat, [ponto(u,v) for u,v in uvs], faces, uvs)


def cordao(grupo, nome, mat, caminhos, raio, fechado=False):
    curva = bpy.data.curves.new(nome, 'CURVE')
    curva.dimensions = '3D'
    curva.bevel_depth = raio
    curva.bevel_resolution = 1
    curva.use_fill_caps = True
    curva.materials.append(mat)
    for caminho in caminhos:
        linha = curva.splines.new('POLY')
        linha.points.add(len(caminho)-1)
        for p, xyz in zip(linha.points, caminho):
            p.co = (*xyz, 1)
        linha.use_cyclic_u = fechado
    obj = bpy.data.objects.new(nome, curva)
    grupo.objects.link(obj)
    return obj


def bloco(grupo, nome, mat, centro, tamanho, raio=.006):
    x,y,z = (s/2 for s in tamanho)
    pontos = [(i*x,j*y,k*z) for k in (-1,1) for i,j in [(-1,-1),(1,-1),(1,1),(-1,1)]]
    faces = [(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)]
    obj = malha(grupo, nome, mat, pontos, faces)
    obj.location = centro
    if mat == carvalho or mat.get("pintura"):
        uv = obj.data.uv_layers.new()
        for pol in obj.data.polygons:
            eixos = sorted(range(3), key=lambda i: (abs(pol.normal[i]), -tamanho[i]))
            a,b = eixos[:2]
            for i in pol.loop_indices:
                p = pontos[obj.data.loops[i].vertex_index]
                uv.data[i].uv = (p[a]*.87+centro[0]*.38, p[b]*1.7+centro[2]+centro[0]*.23)
    bisel = obj.modifiers.new("Bordas", 'BEVEL')
    bisel.width = raio
    bisel.segments = 3
    bisel.harden_normals = True
    obj.modifiers.new("Planos", 'WEIGHTED_NORMAL')
    return obj


def puxador(grupo, x, z=.231):
    bloco(grupo, "Espelho do puxador", bronze, (x,-.395,z), (.214,.012,.046), .005)
    # Concha aberta por baixo com a borda enrolada para fora.
    def concha(u,v):
        a, b = pi*u, 1.56*v
        return (x+.081*cos(a)*cos(b), -.400-.052*sin(a)*cos(b), z-.018+.065*sin(b))
    peca = superficie(grupo, "Concha", latao, 30, 10, concha, True)
    peca.modifiers.new("Chapa", 'SOLIDIFY').thickness = .003
    cordao(grupo, "Lábio", latao, [[concha(i/40,0) for i in range(41)]], .004)
    for lado in (-1,1):
        def parafuso(u,v):
            return (x+lado*.092+.007*cos(tau*u)*cos(v*1.56),
                    -.401-.004*sin(v*1.56), z+.007*sin(tau*u)*cos(v*1.56))
        superficie(grupo, "Rebite", latao, 12, 4, parafuso)


