# -*- coding: utf-8 -*-
"""Etapa 5 do padrão de arte (decisão #143): ajusta um modelo gerado para a medida da planta.

    blender -b --factory-startup --python Tools/Lorencia/ajustar_prop.py -- <entrada.glb> <saida.glb> [opções]

Opções:
    --giro GRAUS        gira em torno do eixo vertical antes de medir (0, 90, 180, 270)
    --largura M         medida final no eixo X do Blender (leste-oeste do mapa), em metros
    --fundo M           medida final no eixo Y do Blender (norte-sul do mapa); sem isto, a escala é uniforme
    --altura M          medida final no eixo Z; sem isto, segue a escala horizontal.
                        Só a altura, sem largura nem fundo: escala igual nos três eixos (árvores).
                        Só o fundo, sem largura nem altura: idem
    --textura PX        reduz as texturas para no máximo PX de lado
    --alinhar           antes de tudo, endireita a peça: gira até 15 graus para a base ficar reta com os eixos
    --cortar-oeste F    depois do giro, corta fora uma faixa desse lado (F = fração da medida da peça nesse eixo;
    --cortar-leste F    0.06 = 6%). Serve para tirar a grade ou a mureta do lado que encosta numa parede.
    --cortar-sul F      O corte fica aberto: é a face que encosta na parede.
    --cortar-norte F
    --so-medir          só imprime as medidas, não grava nada

O relatório é impresso e também gravado em <entrada.glb>.relatorio.txt.
Roda num Blender à parte, em segundo plano: não toca na sessão aberta do Diretor.
A peça sai com a base no chão e o centro da planta na origem.
"""
import sys
import traceback
import bpy
import bmesh
from mathutils import Matrix, Vector
from math import radians, cos, sin

LOG = []


def out(text):
    print(text)
    LOG.append(text)


def args():
    a = sys.argv[sys.argv.index("--") + 1:]
    opt = {"giro": 0.0, "largura": None, "fundo": None, "altura": None, "textura": None, "so_medir": False,
           "alinhar": False, "cortar-oeste": 0.0, "cortar-leste": 0.0, "cortar-sul": 0.0, "cortar-norte": 0.0}
    pos = []
    i = 0
    while i < len(a):
        if a[i] == "--so-medir":
            opt["so_medir"] = True
        elif a[i] == "--alinhar":
            opt["alinhar"] = True
        elif a[i].startswith("--"):
            opt[a[i][2:]] = float(a[i + 1])
            i += 1
        else:
            pos.append(a[i])
        i += 1
    return pos, opt


def bounds(objs):
    lo = Vector((1e9, 1e9, 1e9))
    hi = Vector((-1e9, -1e9, -1e9))
    for o in objs:
        for v in o.data.vertices:
            w = o.matrix_world @ v.co
            lo = Vector((min(lo.x, w.x), min(lo.y, w.y), min(lo.z, w.z)))
            hi = Vector((max(hi.x, w.x), max(hi.y, w.y), max(hi.z, w.z)))
    return lo, hi


def straighten(objs):
    """Ângulo, em graus, que deixa a base da peça reta com os eixos (menor caixa em volta do pé da peça)."""
    lo, hi = bounds(objs)
    foot = [o.matrix_world @ v.co for o in objs for v in o.data.vertices]
    foot = [(w.x, w.y) for w in foot if w.z < lo.z + 0.12 * (hi.z - lo.z)]
    best = (1e18, 0.0)
    for step in range(-60, 61):
        deg = step * 0.25
        c, s = cos(radians(deg)), sin(radians(deg))
        xs = [x * c - y * s for x, y in foot]
        ys = [x * s + y * c for x, y in foot]
        area = (max(xs) - min(xs)) * (max(ys) - min(ys))
        if area < best[0]:
            best = (area, deg)
    return best[1]


def cut(objs, opt):
    """Corta fora uma faixa de cada lado pedido. Os planos são medidos na caixa da peça antes do corte."""
    lo, hi = bounds(objs)
    size = hi - lo
    planes = []   # ponto do plano e normal apontando para o lado que sai
    if opt["cortar-oeste"]:
        planes.append((Vector((lo.x + opt["cortar-oeste"] * size.x, 0, 0)), Vector((-1, 0, 0))))
    if opt["cortar-leste"]:
        planes.append((Vector((hi.x - opt["cortar-leste"] * size.x, 0, 0)), Vector((1, 0, 0))))
    if opt["cortar-sul"]:
        planes.append((Vector((0, lo.y + opt["cortar-sul"] * size.y, 0)), Vector((0, -1, 0))))
    if opt["cortar-norte"]:
        planes.append((Vector((0, hi.y - opt["cortar-norte"] * size.y, 0)), Vector((0, 1, 0))))
    for o in objs:
        inv = o.matrix_world.inverted()
        bm = bmesh.new()
        bm.from_mesh(o.data)
        for co, no in planes:
            bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], dist=1e-6,
                                   plane_co=inv @ co, plane_no=(inv.to_3x3().transposed().inverted() @ no).normalized(),
                                   clear_outer=True, clear_inner=False)
        bm.to_mesh(o.data)
        bm.free()
        o.data.update()
    return len(planes)


def report(tag, objs):
    lo, hi = bounds(objs)
    size = hi - lo
    tris = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in objs)
    mats = {m.name for o in objs for m in o.data.materials if m}
    imgs = {(i.name, i.size[0], i.size[1]) for i in bpy.data.images if i.size[0] > 0}
    out("%s: objetos=%d triangulos=%d materiais=%d medidas X=%.2f Y=%.2f Z=%.2f base_z=%.3f" % (
        tag, len(objs), tris, len(mats), size.x, size.y, size.z, lo.z))
    out("%s: texturas=%s" % (tag, sorted(imgs)))
    # altura do que há no miolo da planta, acima da base (o piso de uma ponte, a água de uma fonte)
    mid = (lo + hi) / 2.0
    top = [w.z for o in objs for w in (o.matrix_world @ v.co for v in o.data.vertices)
           if abs(w.x - mid.x) < 0.15 * size.x and abs(w.y - mid.y) < 0.15 * size.y]
    if top:
        out("%s: miolo da planta de %.3f a %.3f acima da base" % (tag, min(top) - lo.z, max(top) - lo.z))
    return lo, hi


def main():
    pos, opt = args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=pos[0])
    objs = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    report("entrada", objs)
    if opt["so_medir"]:
        return

    # tira a hierarquia, mantendo a posição no mundo
    for o in objs:
        world = o.matrix_world.copy()
        o.parent = None
        o.matrix_world = world
    bpy.context.view_layer.update()
    if opt["alinhar"]:
        deg = straighten(objs)
        rot = Matrix.Rotation(radians(deg), 4, "Z")
        for o in objs:
            o.matrix_world = rot @ o.matrix_world
        bpy.context.view_layer.update()
        out("alinhado: %.2f graus" % deg)
    if opt["giro"]:
        rot = Matrix.Rotation(radians(opt["giro"]), 4, "Z")
        for o in objs:
            o.matrix_world = rot @ o.matrix_world
    bpy.context.view_layer.update()
    n = cut(objs, opt)
    if n:
        out("cortes feitos: %d" % n)

    lo, hi = bounds(objs)
    size = hi - lo
    if opt["altura"] and not opt["largura"] and not opt["fundo"]:
        sx = sy = sz = opt["altura"] / size.z   # só a altura: escala igual nos três eixos (árvores)
    elif opt["fundo"] and not opt["largura"] and not opt["altura"]:
        sx = sy = sz = opt["fundo"] / size.y    # só o fundo: escala igual nos três eixos
    else:
        sx = (opt["largura"] / size.x) if opt["largura"] else 1.0
        sy = (opt["fundo"] / size.y) if opt["fundo"] else sx
        sz = (opt["altura"] / size.z) if opt["altura"] else (sx + sy) / 2.0
    center = Vector(((lo.x + hi.x) / 2.0, (lo.y + hi.y) / 2.0, lo.z))
    fix = Matrix.Diagonal((sx, sy, sz, 1.0)) @ Matrix.Translation(-center)
    for o in objs:
        o.matrix_world = fix @ o.matrix_world
    bpy.context.view_layer.update()
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    out("escala aplicada: X=%.4f Y=%.4f Z=%.4f" % (sx, sy, sz))

    if opt["textura"]:
        limit = int(opt["textura"])
        for img in bpy.data.images:
            if img.size[0] > limit or img.size[1] > limit:
                k = limit / float(max(img.size[0], img.size[1]))
                img.scale(max(1, int(img.size[0] * k)), max(1, int(img.size[1] * k)))

    # As texturas saem em PNG: o JPEG que o Blender regrava depois de reduzir a textura não abriu no Godot 4.7.
    for img in bpy.data.images:
        if img.size[0] > 0:
            img.file_format = "PNG"

    # tira os nós vazios que sobraram da importação
    for o in list(bpy.context.scene.objects):
        if o.type != "MESH":
            bpy.data.objects.remove(o)
    report("saida", objs)
    bpy.ops.export_scene.gltf(filepath=pos[1], export_format="GLB", export_yup=True, export_apply=True,
                              export_image_format="AUTO")
    out("gravado: %s" % pos[1])


# O Blender da loja do Windows roda pelo lançador, que não devolve a saída: o relatório vai para um arquivo.
try:
    main()
except Exception:
    out(traceback.format_exc())
finally:
    _pos, _ = args()
    with open(_pos[0] + ".relatorio.txt", "w", encoding="utf-8") as f:
        f.write(chr(10).join(LOG) + chr(10))
