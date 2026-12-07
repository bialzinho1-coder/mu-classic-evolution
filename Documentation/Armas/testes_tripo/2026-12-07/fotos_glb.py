# Blender headless: importa um .glb, mede e fotografa de 4 lados.
# uso: blender -b --factory-startup --python fotos_glb.py -- <entrada.glb> <prefixo_saida>
import bpy, sys, math, json
from mathutils import Vector

args = sys.argv[sys.argv.index("--") + 1:]
src, out = args[0], args[1]

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=src)
meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']

# medidas
pts = []
faces = verts = 0
for o in meshes:
    me = o.data
    faces += len(me.polygons)
    verts += len(me.vertices)
    pts += [o.matrix_world @ v.co for v in me.vertices]
mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
dim = mx - mn
cen = (mn + mx) / 2

# ilhas soltas (pedaços desligados)
import bmesh
ilhas = 0
pequenas = 0
for o in meshes:
    bm = bmesh.new(); bm.from_mesh(o.data); bm.verts.ensure_lookup_table()
    vistos = set()
    for v in bm.verts:
        if v.index in vistos:
            continue
        pilha = [v]; vistos.add(v.index); n = 0
        while pilha:
            a = pilha.pop(); n += 1
            for e in a.link_edges:
                b = e.other_vert(a)
                if b.index not in vistos:
                    vistos.add(b.index); pilha.append(b)
        ilhas += 1
        if n < 50:
            pequenas += 1
    bm.free()

texs = []
for img in bpy.data.images:
    if img.size[0] > 0:
        texs.append([img.name, img.size[0], img.size[1]])

rel = dict(arquivo=src, malhas=len(meshes), faces=faces, vertices=verts,
           dim=[round(dim.x, 4), round(dim.y, 4), round(dim.z, 4)],
           ilhas=ilhas, ilhas_pequenas=pequenas, texturas=texs,
           materiais=[m.name for m in bpy.data.materials])
# espessura: menor dimensão sobre a maior
d = sorted([dim.x, dim.y, dim.z])
rel["espessura_sobre_comprimento"] = round(d[0] / d[2], 4)
rel["largura_sobre_comprimento"] = round(d[1] / d[2], 4)
open(out + "_medidas.json", "w", encoding="utf-8").write(json.dumps(rel, indent=1, ensure_ascii=False))
print("MEDIDAS", json.dumps(rel, ensure_ascii=False))

# cena de foto
sc = bpy.context.scene
sc.render.engine = 'BLENDER_WORKBENCH'
sh = sc.display.shading
sh.light = 'STUDIO'
sh.color_type = 'TEXTURE'
sh.show_shadows = False
sh.show_cavity = True
sc.render.resolution_x = 900
sc.render.resolution_y = 900
sc.render.film_transparent = False
w = bpy.data.worlds.new("w"); sc.world = w
w.color = (0.55, 0.55, 0.57)
sc.view_settings.view_transform = 'Standard'

cam_d = bpy.data.cameras.new("c"); cam_d.type = 'ORTHO'
cam = bpy.data.objects.new("c", cam_d); sc.collection.objects.link(cam); sc.camera = cam
R = max(dim) * 0.62
cam_d.ortho_scale = max(dim) * 1.12
cam_d.clip_end = 1000

# eixo fino = direção de "frente" da lâmina
eixos = [Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1))]
ordem = sorted(range(3), key=lambda i: dim[i])
fino, medio, longo = eixos[ordem[0]], eixos[ordem[1]], eixos[ordem[2]]

def foto(nome, direcao):
    direcao = direcao.normalized()
    cam.location = cen + direcao * (R * 6)
    up = longo
    if abs(direcao.dot(up)) > 0.95:
        up = medio
    z = direcao
    x = up.cross(z).normalized()
    y = z.cross(x).normalized()
    from mathutils import Matrix
    m = Matrix((x, y, z)).transposed().to_4x4()
    m.translation = cam.location
    cam.matrix_world = m
    sc.render.filepath = f"{out}_{nome}.png"
    bpy.ops.render.render(write_still=True)

foto("1_frente", fino)
foto("2_tres_quartos", fino + medio * 0.9)
foto("3_de_lado", medio)
foto("4_costas", -fino)
print("FOTOS OK")
