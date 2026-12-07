# Blender headless: fotografa as armas prontas (saída de preparar_armas.py) de frente e de lado, TODAS NA MESMA ESCALA,
# com a mão na mesma altura da imagem. 400 pixels por metro; quadro de 1,6 m x 2,6 m (frente) e 0,4 m x 2,6 m (lado).
# uso: blender -b --factory-startup --python fotos_prontas.py -- <pasta com .glb> <pasta de saída> [nome ...]
import bpy, sys, os, glob
from mathutils import Matrix, Vector
a = sys.argv[sys.argv.index("--") + 1:]
src, out = a[0], a[1]
so = set(a[2:])
os.makedirs(out, exist_ok=True)
UN = 0.5277771950702763 * 1.8
PXM = 400
Z_BAIXO, Z_ALTO = -1.45, 1.15          # metros (a mão fica em -0.38 m)
H = Z_ALTO - Z_BAIXO
for f in sorted(glob.glob(os.path.join(src, "*.glb"))):
    nome = os.path.splitext(os.path.basename(f))[0]
    if so and nome not in so:
        continue
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=f)
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_WORKBENCH'
    sh = sc.display.shading
    sh.light = 'STUDIO'; sh.color_type = 'TEXTURE'; sh.show_shadows = False; sh.show_cavity = True
    wd = bpy.data.worlds.new("w"); sc.world = wd; wd.color = (0.42, 0.42, 0.44)
    sc.view_settings.view_transform = 'Standard'
    cd = bpy.data.cameras.new("c"); cd.type = 'ORTHO'; cd.clip_end = 100
    cam = bpy.data.objects.new("c", cd); sc.collection.objects.link(cam); sc.camera = cam
    zc = (Z_ALTO + Z_BAIXO) / 2 / UN
    for lado, eixo, larg in (("frente", Vector((1, 0, 0)), 1.6), ("lado", Vector((0, 1, 0)), 0.4)):
        sc.render.resolution_x = int(larg * PXM); sc.render.resolution_y = int(H * PXM)
        cd.ortho_scale = H / UN                    # a maior dimensão do quadro é a altura
        z = -eixo if lado == "frente" else eixo
        up = Vector((0, 0, 1)); x = up.cross(z).normalized(); y = z.cross(x)
        m = Matrix((x, y, z)).transposed().to_4x4(); m.translation = z * 5 + Vector((0, 0, zc))
        cam.matrix_world = m
        sc.render.filepath = os.path.join(out, "%s_%s.png" % (nome, lado))
        bpy.ops.render.render(write_still=True)
open(os.path.join(out, "FIM.txt"), "w").write("ok")
