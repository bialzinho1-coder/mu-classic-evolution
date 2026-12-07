# Blender headless: fotografa de frente todos os .glb de uma pasta, endireitados pelos eixos próprios, e mede cada um.
# uso: blender -b --factory-startup --python fotos_todas.py -- <pasta de entrada> <pasta de saída>
import bpy, bmesh, sys, os, json, glob
import numpy as np
from mathutils import Matrix, Vector
a = sys.argv[sys.argv.index("--") + 1:]
src, out = a[0], a[1]
os.makedirs(out, exist_ok=True)
rel = {}
for f in sorted(glob.glob(os.path.join(src, "*.glb"))):
    nome = os.path.splitext(os.path.basename(f))[0]
    try:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.gltf(filepath=f)
        ms = [o for o in bpy.context.scene.objects if o.type == 'MESH']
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
        c = P.mean(axis=0)
        w, V = np.linalg.eigh(np.cov((P - c).T))
        V = V[:, np.argsort(w)[::-1]]
        M = np.stack([V[:, 1], V[:, 2], V[:, 0]], axis=1)     # X = largura, Y = fino, Z = comprimento
        if np.linalg.det(M) < 0:
            M[:, 1] *= -1
        Q = (P - c) @ M
        L = np.ptp(Q[:, 2]); t = (Q[:, 2] - Q[:, 2].min()) / L
        def lf(lo, hi):
            m = (t >= lo) & (t < hi)
            return np.ptp(Q[m, 0]) if m.sum() > 5 else 9e9
        if min(lf(.78, .85), lf(.85, .92)) < min(lf(.08, .15), lf(.15, .22)):
            Q[:, 2] *= -1; Q[:, 0] *= -1
        Q[:, 2] -= (Q[:, 2].max() + Q[:, 2].min()) / 2
        Q[:, 0] -= (Q[:, 0].max() + Q[:, 0].min()) / 2
        Q /= L
        for v, q in zip(me.vertices, Q):
            v.co = q
        me.update()
        bm = bmesh.new(); bm.from_mesh(me); bm.verts.ensure_lookup_table()
        visto = set(); ilhas = 0; pequenas = 0
        for v in bm.verts:
            if v.index in visto:
                continue
            pilha = [v]; visto.add(v.index); n = 0
            while pilha:
                x = pilha.pop(); n += 1
                for e in x.link_edges:
                    y = e.other_vert(x)
                    if y.index not in visto:
                        visto.add(y.index); pilha.append(y)
            ilhas += 1
            pequenas += n < 60
        bm.free()
        meio = (np.abs(Q[:, 2]) < 0.45)
        rel[nome] = dict(faces=len(me.polygons), ilhas=ilhas, ilhas_pequenas=int(pequenas),
                         largura=round(float(np.ptp(Q[:, 0])), 3), espessura=round(float(np.ptp(Q[:, 1])), 3),
                         espessura_p98=round(float(np.percentile(Q[meio, 1], 98) - np.percentile(Q[meio, 1], 2)), 3))
        sc = bpy.context.scene
        sc.render.engine = 'BLENDER_WORKBENCH'
        sh = sc.display.shading
        sh.light = 'STUDIO'; sh.color_type = 'TEXTURE'; sh.show_shadows = False; sh.show_cavity = True
        sc.render.resolution_x = 520; sc.render.resolution_y = 900
        wd = bpy.data.worlds.new("w"); sc.world = wd; wd.color = (0.42, 0.42, 0.44)
        sc.view_settings.view_transform = 'Standard'
        cd = bpy.data.cameras.new("c"); cd.type = 'ORTHO'; cd.ortho_scale = 1.08; cd.clip_end = 100
        cam = bpy.data.objects.new("c", cd); sc.collection.objects.link(cam); sc.camera = cam
        for lado, sinal in (("frente", -1), ("costas", 1)):
            z = Vector((0, sinal, 0)); up = Vector((0, 0, 1)); x = up.cross(z).normalized(); y = z.cross(x)
            m = Matrix((x, y, z)).transposed().to_4x4(); m.translation = z * 5
            cam.matrix_world = m
            sc.render.filepath = os.path.join(out, "%s_%s.png" % (nome, lado))
            bpy.ops.render.render(write_still=True)
        # de lado (mostra a espessura)
        z = Vector((1, 0, 0)); up = Vector((0, 0, 1)); x = up.cross(z).normalized(); y = z.cross(x)
        m = Matrix((x, y, z)).transposed().to_4x4(); m.translation = z * 5
        cam.matrix_world = m
        sc.render.resolution_x = 200
        sc.render.filepath = os.path.join(out, "%s_lado.png" % nome)
        bpy.ops.render.render(write_still=True)
    except Exception as e:
        rel[nome] = dict(erro=repr(e))
    open(os.path.join(out, "medidas.json"), "w", encoding="utf-8").write(json.dumps(rel, indent=1, ensure_ascii=False))
open(os.path.join(out, "FIM.txt"), "w").write("ok")
