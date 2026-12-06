# -*- coding: utf-8 -*-
"""Bigorna de trabalho do ferreiro (rodada 167): feita no Blender por script, sem credito.

    blender -b --factory-startup --python Tools/Lorencia/gerar_bigorna.py -- <log> <saida.glb>
    python Tools/Lorencia/regravar_texturas_glb.py <saida.glb>      (o JPEG que o Blender grava nao abre no Godot)

Por que nao a bigorna da Tripo guardada em C:\\tmp\\lorencia_tripo\\objetos: ela e a mesma que ja esta fundida no
galpao, um tile ao norte, e na altura de trabalho (0,92 m) tem 0,44 m de largura; entre o poste do toldo e a borda
do tile bloqueado (115, 142) sobram 0,30 m. Esta e estreita (cepo de 0,29 m) e tem o topo na altura em que o
martelo do Hanzo bate e a mao esquerda dele alcanca a peca.
Medidas: cepo de madeira de 0,53 m, bigorna de ferro com a mesa a 0,95 m (0,16 x 0,36 m), chifre para o norte
(-Z do Godot, +Y do Blender). A origem fica no chao, no centro do cepo; o centro da mesa fica em (0; 0,95; 0).
Pintura: os azulejos do kit (lor_kit_madeira e lor_kit_ferro, CC0, ja registrados em Documentation/TERCEIROS.md).
"""
import sys, os, math, traceback
import bpy, bmesh
from mathutils import Vector

ARGS = sys.argv[sys.argv.index("--") + 1:]
LOG, DST = ARGS[0], ARGS[1]
LINES = []
HERE = os.path.dirname(os.path.abspath(__file__))
TEX = os.path.join(HERE, "..", "..", "Client", "Assets", "Environment", "Lorencia", "Kit", "texturas")
TOP = 0.95
S = TOP - 0.92           # o cepo cresce o que a mesa sobe: a bigorna em si nao muda


def out(*a):
    t = " ".join(str(x) for x in a); print(t); LINES.append(t)


def material(name, prefix, tint=(1, 1, 1), brighten=1.0, metallic=None):
    """Material com os azulejos do kit. brighten clareia a cor (o ferro do kit e quase preto e a bigorna fica debaixo
    do telhado, na sombra); metallic troca o metal do azulejo por um valor fixo (metal puro na sombra reflete preto)."""
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    def img(suffix, color):
        node = nt.nodes.new("ShaderNodeTexImage")
        node.image = bpy.data.images.load(os.path.join(TEX, "%s_%s" % (prefix, suffix)))
        if not color:
            node.image.colorspace_settings.name = "Non-Color"
        return node
    cor = img("cor.jpg", True)
    if brighten != 1.0:
        import numpy as np
        px = np.array(cor.image.pixels[:], dtype=np.float32).reshape(-1, 4)
        px[:, :3] = np.clip(px[:, :3] * brighten, 0.0, 1.0)
        cor.image.pixels.foreach_set(px.ravel())
        cor.image.filepath_raw = os.path.join(os.path.dirname(DST), name + "_cor.png")
        cor.image.file_format = "PNG"
        cor.image.save()
    if tint != (1, 1, 1):
        mix = nt.nodes.new("ShaderNodeMix"); mix.data_type = "RGBA"; mix.blend_type = "MULTIPLY"
        mix.inputs[0].default_value = 1.0
        nt.links.new(cor.outputs["Color"], mix.inputs[6]); mix.inputs[7].default_value = (tint[0], tint[1], tint[2], 1)
        nt.links.new(mix.outputs[2], bsdf.inputs["Base Color"])
    else:
        nt.links.new(cor.outputs["Color"], bsdf.inputs["Base Color"])
    orm = img("orm.jpg", False)
    sep = nt.nodes.new("ShaderNodeSeparateColor")
    nt.links.new(orm.outputs["Color"], sep.inputs[0])
    nt.links.new(sep.outputs[1], bsdf.inputs["Roughness"])
    if metallic is None:
        nt.links.new(sep.outputs[2], bsdf.inputs["Metallic"])
    else:
        bsdf.inputs["Metallic"].default_value = metallic
    nrm = img("normal.png", False)
    nm = nt.nodes.new("ShaderNodeNormalMap")
    nt.links.new(nrm.outputs["Color"], nm.inputs["Color"])
    nt.links.new(nm.outputs["Normal"], bsdf.inputs["Normal"])
    return mat


def loft(bm, rings, mat, cap_start=True, cap_end=True):
    """Une aneis de pontos (mesmo numero em cada um) com faces de quatro lados e tampa as pontas."""
    vs = [[bm.verts.new(p) for p in ring] for ring in rings]
    n = len(rings[0])
    faces = []
    for a, b in zip(vs[:-1], vs[1:]):
        for i in range(n):
            faces.append(bm.faces.new((a[i], a[(i + 1) % n], b[(i + 1) % n], b[i])))
    if cap_start:
        faces.append(bm.faces.new(list(reversed(vs[0]))))
    if cap_end:
        faces.append(bm.faces.new(vs[-1]))
    for f in faces:
        f.material_index = mat
    return faces


def rect(x, y0, y1, z):
    return [Vector((-x, y0, z)), Vector((x, y0, z)), Vector((x, y1, z)), Vector((-x, y1, z))]


def circle(r, z, n=10, y=0.0, rz=None, axis="z"):
    pts = []
    for i in range(n):
        a = 2 * math.pi * i / n + math.pi / n
        if axis == "z":
            pts.append(Vector((r * math.cos(a), r * math.sin(a), z)))
        else:   # anel no plano xz, em y
            pts.append(Vector((r * math.cos(a), y, z + (rz or r) * math.sin(a))))
    return pts


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    wood = material("lor_bigorna_cepo", "lor_kit_madeira", (0.85, 0.72, 0.6))
    iron = material("lor_bigorna_ferro", "lor_kit_ferro", brighten=2.6, metallic=0.3)
    bm = bmesh.new()
    W, I = 0, 1
    # cepo: dez lados, um pouco mais largo embaixo, com duas cintas de ferro
    loft(bm, [circle(0.146, 0.0), circle(0.143, 0.20), circle(0.140, 0.50 + S)], W)
    for z in (0.10, 0.38):
        loft(bm, [circle(0.151, z), circle(0.151, z + 0.045)], I, cap_start=True, cap_end=True)
    # bigorna: pes, cintura, corpo e mesa (chifre para +Y)
    loft(bm, [rect(0.105, -0.14, 0.14, 0.50 + S), rect(0.105, -0.14, 0.14, 0.545 + S), rect(0.062, -0.085, 0.085, 0.60 + S),
              rect(0.055, -0.075, 0.075, 0.73 + S), rect(0.078, -0.17, 0.165, 0.80 + S), rect(0.080, -0.18, 0.18, 0.83 + S),
              rect(0.080, -0.18, 0.18, TOP)], I)
    # chifre: cone achatado que sai da face norte, com a linha de cima quase na altura da mesa
    horn = []
    for k, (y, r, rz, zc) in enumerate(((0.175, 0.072, 0.052, 0.855), (0.24, 0.058, 0.044, 0.866), (0.31, 0.036, 0.029, 0.882), (0.37, 0.012, 0.010, 0.900))):
        horn.append([Vector((p.x, y, p.z)) for p in circle(r, zc + S, n=8, y=y, rz=rz, axis="y")])
    loft(bm, horn, I)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    # pintura por projecao em caixa: 1 m de madeira = 1 azulejo; ferro = 2 azulejos por metro
    uv = bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        n = f.normal
        scale = 1.0 if f.material_index == W else 2.0
        ax = max(range(3), key=lambda i: abs(n[i]))
        for l in f.loops:
            p = l.vert.co
            if f.material_index == W and ax != 2:      # lado do cepo: enrola em volta, o veio fica em pe
                a = math.atan2(p.y, p.x)
                l[uv].uv = (a / (2 * math.pi) * 1.0, p.z * scale)
            else:
                u, v = [(p.y, p.z), (p.x, p.z), (p.x, p.y)][ax]
                l[uv].uv = (u * scale, v * scale)
    # costura do enrolamento: corrige as faces que atravessam o -pi/pi
    for f in bm.faces:
        us = [l[uv].uv.x for l in f.loops]
        if max(us) - min(us) > 0.5:
            for l in f.loops:
                if l[uv].uv.x < 0:
                    l[uv].uv.x += 1.0
    bmesh.ops.triangulate(bm, faces=bm.faces)
    me = bpy.data.meshes.new("lor_bigorna")
    bm.to_mesh(me)
    tris = len(bm.faces)
    bm.free()
    me.materials.append(wood); me.materials.append(iron)
    ob = bpy.data.objects.new("lor_bigorna", me)
    bpy.context.scene.collection.objects.link(ob)
    bpy.context.view_layer.objects.active = ob
    ob.select_set(True)
    for p in me.polygons:
        p.use_smooth = True
    try:
        bpy.ops.object.shade_auto_smooth(angle=math.radians(40))
    except Exception:
        bpy.ops.object.shade_smooth_by_angle(angle=math.radians(40))
    lo = [min(v.co[i] for v in me.vertices) for i in range(3)]
    hi = [max(v.co[i] for v in me.vertices) for i in range(3)]
    out("lor_bigorna: %d triangulos; x %.3f..%.3f (leste-oeste), y %.3f..%.3f (sul..norte), altura %.3f" % (tris, lo[0], hi[0], lo[1], hi[1], hi[2]))
    bpy.ops.export_scene.gltf(filepath=DST, export_format="GLB", export_yup=True, export_apply=True, export_image_format="AUTO", use_selection=True)
    out("gravado", DST)


try:
    main()
except Exception:
    out("ERRO:\n" + traceback.format_exc())
finally:
    open(LOG, "w", encoding="utf-8").write("\n".join(LINES) + "\n")
    open(LOG + ".fim", "w").write("ok")
