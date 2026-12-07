# Blender headless: fotografa os escudos de frente, de três quartos, de costas e de lado, e mede.
# uso: blender -b --factory-startup --python fotos_escudos.py -- <pasta de entrada> <pasta de saída> [--pronto] [nome ...]
#
# Sem --pronto (brutos do Tripo): não endireita nada; o modelo é só centrado e com a altura igual a 1. No bruto a FACE do
#   escudo aponta para +X do Blender (o eixo fino é o X; conferido contra os desenhos, ver tabela_preparo.json), por isso
#   "frente" olha de +X, "costas" de -X e "lado" de -Y. (A primeira versão olhava de -Y/+Y/+X e trocava os rótulos.)
#   Mede tamanho, pedaços e arestas abertas com os vértices SOLDADOS pela posição (sem soldar, as costuras de UV do glTF
#   contam como bordas e pedaços que não existem). Grava medidas.json.
# Com --pronto (saída de preparar_escudos.py, frente para +Z do glTF = -Y do Blender): TODOS NA MESMA ESCALA (400 pixels
#   por metro, quadro de 1,1 m) e com a ORIGEM do arquivo no centro da imagem em frente, costas e lado.
import bpy, sys, os, json, glob, math
import numpy as np
from mathutils import Matrix, Vector

a = sys.argv[sys.argv.index("--") + 1:]
src, out = a[0], a[1]
pronto = "--pronto" in a
so = set(x for x in a[2:] if not x.startswith("--"))
os.makedirs(out, exist_ok=True)
if pronto:
    VISTAS = (("frente", Vector((0, -1, 0))), ("quartos", Vector((0.62, -0.74, 0.26)).normalized()),
              ("costas", Vector((0, 1, 0))), ("lado", Vector((1, 0, 0))))
else:
    VISTAS = (("frente", Vector((1, 0, 0))), ("quartos", Vector((0.74, 0.62, 0.26)).normalized()),
              ("costas", Vector((-1, 0, 0))), ("lado", Vector((0, -1, 0))))


def medir(me):
    me.calc_loop_triangles()
    P = np.array([tuple(v.co) for v in me.vertices])
    F = np.array([tuple(t.vertices) for t in me.loop_triangles], dtype=np.int64)
    eps = np.ptp(P, axis=0).max() * 1e-5
    _, inv = np.unique(np.round(P / eps).astype(np.int64), axis=0, return_inverse=True); inv = inv.ravel()
    Fw = inv[F]; nv = int(inv.max()) + 1
    pai = np.arange(nv)
    def raiz(i):
        while pai[i] != i:
            pai[i] = pai[pai[i]]; i = pai[i]
        return i
    for x, y in np.vstack([Fw[:, [0, 1]], Fw[:, [1, 2]]]):
        rx, ry = raiz(x), raiz(y)
        if rx != ry:
            pai[rx] = ry
    ped = len(np.unique([raiz(i) for i in np.unique(Fw)]))
    E = np.sort(np.vstack([Fw[:, [0, 1]], Fw[:, [1, 2]], Fw[:, [2, 0]]]), axis=1)
    _, ec = np.unique(E, axis=0, return_counts=True)
    return len(F), int((ec == 1).sum()), int(ped)


rel = {}
for f in sorted(glob.glob(os.path.join(src, "*.glb"))):
    nome = os.path.splitext(os.path.basename(f))[0]
    if so and nome not in so:
        continue
    try:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.gltf(filepath=f)
        ms = [o for o in bpy.context.scene.objects if o.type == 'MESH']
        sc = bpy.context.scene
        if not pronto:
            bpy.ops.object.select_all(action='DESELECT')
            for o in ms:
                o.select_set(True)
            bpy.context.view_layer.objects.active = ms[0]
            if len(ms) > 1:
                bpy.ops.object.join()
            ob = bpy.context.view_layer.objects.active
            ob.parent = None
            bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
            me = ob.data
            P = np.array([tuple(v.co) for v in me.vertices])
            lo, hi = P.min(axis=0), P.max(axis=0)
            tam = hi - lo
            alto = float(tam[2])
            Q = (P - (lo + hi) / 2) / alto
            for v, q in zip(me.vertices, Q):
                v.co = q
            me.update()
            nt, ab, ped = medir(me)
            # no bruto: X = espessura (eixo fino), Y = largura, Z = altura
            rel[nome] = dict(triangulos=nt, pedacos_soldado=ped, arestas_abertas_soldado=ab,
                             tamanho_no_arquivo_xyz=[round(float(x), 3) for x in tam],
                             largura_sobre_altura=round(float(tam[1] / alto), 3),
                             espessura_sobre_altura=round(float(tam[0] / alto), 3), materiais=len(me.materials))
            esc = 1.5
        else:
            esc = 1.1
        sh = sc.display.shading
        sc.render.engine = 'BLENDER_WORKBENCH'
        sh.light = 'STUDIO'; sh.color_type = 'TEXTURE'; sh.show_shadows = False; sh.show_cavity = True
        wd = bpy.data.worlds.new("w"); sc.world = wd; wd.color = (0.42, 0.42, 0.44)
        sc.view_settings.view_transform = 'Standard'
        cd = bpy.data.cameras.new("c"); cd.type = 'ORTHO'; cd.ortho_scale = esc; cd.clip_end = 100
        cam = bpy.data.objects.new("c", cd); sc.collection.objects.link(cam); sc.camera = cam
        sc.render.resolution_x = sc.render.resolution_y = 440 if pronto else 640
        for lado, z in VISTAS:
            up = Vector((0, 0, 1)); x = up.cross(z).normalized(); y = z.cross(x)
            m = Matrix((x, y, z)).transposed().to_4x4(); m.translation = z * 5
            cam.matrix_world = m
            sc.render.filepath = os.path.join(out, "%s_%s.png" % (nome, lado))
            bpy.ops.render.render(write_still=True)
    except Exception as e:
        rel[nome] = dict(erro=repr(e))
    if not pronto:
        open(os.path.join(out, "medidas.json"), "w", encoding="utf-8").write(json.dumps(rel, indent=1, ensure_ascii=False))
open(os.path.join(out, "FIM.txt"), "w").write("ok")
