# Blender headless: tira do módulo da ponte (lor_ponte_modulo.glb) os dois braseiros do parapeito leste e monta uma peça
# nova só com eles, virados para o parapeito OESTE, no mesmo espaço da ponte (decisão #177: tochas dos dois lados).
# O módulo da ponte não é alterado. A peça nova entra em muralha.json no mesmo lugar, giro e escala de cada módulo.
# uso: blender -b --factory-startup --python braseiros_da_ponte.py -- <lor_ponte_modulo.glb> <saida.glb> <pasta das fotos> [corte_x] [encosto_x]
#   corte_x: faces com o centro a leste disso (e dentro da faixa de cada braseiro) são braseiro. encosto_x: onde o
#   plano do corte fica depois de virado (a face de fora do parapeito oeste).
# Depois: python Tools/Lorencia/regravar_texturas_glb.py <saida.glb>  (o JPEG do Blender 5.3 não abre no Godot 4.7).
# Eixos do glTF: x leste, y altura, z sul. No Blender: x igual, y = -z do glTF, z = altura.
import bpy, bmesh, sys, os, json, math
from mathutils import Matrix, Vector

a = sys.argv[sys.argv.index("--") + 1:]
src, out, fotos = a[0], a[1], a[2]
CORTE = float(a[3]) if len(a) > 3 else 3.36
ENCOSTO = float(a[4]) if len(a) > 4 else -3.80
FOGOS = [(3.445, 2.752, -2.536), (3.447, 3.02, 2.701)]   # lor_ponte_modulo.efeitos.json
FAIXA = 0.95                                              # meia largura (em z do glTF) de cada braseiro
os.makedirs(fotos, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=src)
ponte = next(o for o in bpy.context.scene.objects if o.type == 'MESH')
bpy.ops.object.select_all(action='DESELECT')
ponte.select_set(True)
bpy.context.view_layer.objects.active = ponte
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

# cópia só com as faces dos braseiros
novo = ponte.copy()
novo.data = ponte.data.copy()
novo.name = "lor_ponte_braseiros_oeste"
bpy.context.scene.collection.objects.link(novo)
bm = bmesh.new()
bm.from_mesh(novo.data)
fora = []
for f in bm.faces:
    c = f.calc_center_median()
    dentro = c.x > CORTE and c.z > 1.2 and any(abs(-c.y - z) < FAIXA for _, _, z in FOGOS)
    if not dentro:
        fora.append(f)
bmesh.ops.delete(bm, geom=fora, context='FACES')
n_faces = len(bm.faces)
caixa = [min(v.co.x for v in bm.verts), max(v.co.x for v in bm.verts), min(v.co.z for v in bm.verts), max(v.co.z for v in bm.verts)]
bm.to_mesh(novo.data)
bm.free()
# vira meia volta em torno do eixo vertical da ponte e encosta no parapeito oeste
novo.matrix_world = Matrix.Translation(Vector((ENCOSTO + CORTE, 0, 0))) @ Matrix.Rotation(math.pi, 4, 'Z')
bpy.ops.object.select_all(action='DESELECT')
novo.select_set(True)
bpy.context.view_layer.objects.active = novo
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
fogos_novos = [[round(-x + ENCOSTO + CORTE, 3), round(y, 3), round(-z, 3)] for x, y, z in FOGOS]

# fotos: de cima, do lado oeste e do lado leste, com a ponte e a peça nova juntas
sc = bpy.context.scene
sc.render.engine = 'BLENDER_WORKBENCH'
sh = sc.display.shading
sh.light = 'STUDIO'; sh.color_type = 'TEXTURE'; sh.show_shadows = False; sh.show_cavity = True
wd = bpy.data.worlds.new("w"); sc.world = wd; wd.color = (0.42, 0.42, 0.44)
sc.view_settings.view_transform = 'Standard'
cd = bpy.data.cameras.new("c"); cd.type = 'ORTHO'; cd.ortho_scale = 10.5; cd.clip_end = 200
cam = bpy.data.objects.new("c", cd); sc.collection.objects.link(cam); sc.camera = cam
sc.render.resolution_x = 1100; sc.render.resolution_y = 800
for nome, z in (("cima", Vector((0, 0, 1))), ("oeste", Vector((-1, 0, 0.35)).normalized()), ("leste", Vector((1, 0, 0.35)).normalized()),
                ("quina", Vector((-0.7, -0.6, 0.55)).normalized())):
    up = Vector((0, 1, 0)) if nome == "cima" else Vector((0, 0, 1))
    x = up.cross(z).normalized(); y = z.cross(x)
    m = Matrix((x, y, z)).transposed().to_4x4(); m.translation = Vector((0, 0, 2.3)) + z * 40
    cam.matrix_world = m
    sc.render.filepath = os.path.join(fotos, "ponte_%s.png" % nome)
    bpy.ops.render.render(write_still=True)

bpy.ops.object.select_all(action='DESELECT')
novo.select_set(True)
bpy.context.view_layer.objects.active = novo
bpy.ops.export_scene.gltf(filepath=out, export_format='GLB', use_selection=True, export_yup=True, export_apply=True)
json.dump(dict(faces=n_faces, corte_x=CORTE, encosto_x=ENCOSTO, caixa_do_corte_x0_x1_alt0_alt1=[round(v, 3) for v in caixa], fogo=fogos_novos),
          open(os.path.join(fotos, "relato.json"), "w", encoding="utf-8"), indent=1)
