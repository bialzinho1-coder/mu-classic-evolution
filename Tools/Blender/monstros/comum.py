# -*- coding: utf-8 -*-
"""Pecas comuns dos scripts de monstro (rodada 167): log, fotos, acoes, exportacao e medidas.

Cada script roda num Blender a parte, sem janela (Tools/Blender/monstros/rodar.ps1), e nunca toca no .blend do projeto.
"""
import sys, os, math, json, struct, hashlib, traceback
import bpy
from mathutils import Vector, Matrix, Quaternion

ARGS = sys.argv[sys.argv.index("--") + 1:]
LOG = ARGS[0]
LINES = []
FPS = 30


def out(*a):
    t = " ".join(str(x) for x in a)
    print(t)
    LINES.append(t)


def run(main):
    try:
        main()
    except Exception:
        out("ERRO:\n" + traceback.format_exc())
    finally:
        open(LOG, "w", encoding="utf-8").write("\n".join(LINES) + "\n")
        open(LOG + ".fim", "w").write("ok")


def r3(v):
    return "(%.3f, %.3f, %.3f)" % (v[0], v[1], v[2])


def load(path):
    """Abre o .glb numa cena vazia e devolve (cena, armadura, malha)."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=path)
    sc = bpy.context.scene
    sc.render.fps = FPS
    for o in list(sc.objects):
        if o.type == "MESH" and not o.vertex_groups:
            bpy.data.objects.remove(o)      # a esfera que o importador cria para desenhar os ossos
    arm = next(o for o in sc.objects if o.type == "ARMATURE")
    ob = next(o for o in sc.objects if o.type == "MESH")
    return sc, arm, ob


def setup_render(sc, res=(640, 640)):
    sc.render.engine = "BLENDER_EEVEE"
    sc.render.resolution_x, sc.render.resolution_y = res
    sc.render.image_settings.file_format = "JPEG"
    sc.render.image_settings.quality = 88
    w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True
    bg = next(n for n in w.node_tree.nodes if n.type == "BACKGROUND")
    bg.inputs[0].default_value = (0.55, 0.57, 0.6, 1); bg.inputs[1].default_value = 1.1
    sun = bpy.data.objects.new("sol", bpy.data.lights.new("sol", "SUN")); sc.collection.objects.link(sun)
    sun.data.energy = 2.8; sun.rotation_euler = (math.radians(50), 0, math.radians(-30))
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam)
    sc.camera = cam
    # chao quadriculado de 0,5 m, para ver o pe escorregar ou afundar
    me = bpy.data.meshes.new("chao")
    n = 8
    verts, faces, cols = [], [], []
    for i in range(-n, n):
        for j in range(-n, n):
            b = len(verts)
            verts += [(i * .5, j * .5, 0), (i * .5 + .5, j * .5, 0), (i * .5 + .5, j * .5 + .5, 0), (i * .5, j * .5 + .5, 0)]
            faces.append((b, b + 1, b + 2, b + 3)); cols.append((i + j) % 2)
    me.from_pydata(verts, [], faces)
    ma, mb = bpy.data.materials.new("chao_a"), bpy.data.materials.new("chao_b")
    for m, c in ((ma, (0.30, 0.33, 0.28, 1)), (mb, (0.42, 0.45, 0.38, 1))):
        m.use_nodes = True
        next(x for x in m.node_tree.nodes if x.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = c
    me.materials.append(ma); me.materials.append(mb)
    for p, c in zip(me.polygons, cols):
        p.material_index = c
    floor = bpy.data.objects.new("chao", me); sc.collection.objects.link(floor)
    return cam, [cam, sun, floor]


def shoot(sc, cam, path, pos, target, fov=30):
    cam.location = pos
    cam.rotation_euler = (Vector(target) - Vector(pos)).to_track_quat('-Z', 'Y').to_euler()
    cam.data.sensor_fit = "VERTICAL"; cam.data.angle_y = math.radians(fov)
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)


def use_action(arm, act):
    if arm.animation_data is None:
        arm.animation_data_create()
    ad = arm.animation_data
    ad.action = act
    if act is not None and hasattr(ad, "action_slot") and ad.action_slot is None and len(act.slots):
        ad.action_slot = act.slots[0]


def mesh_points(ob, sc, frame=None):
    """Vertices da malha deformada, no mundo (lista de Vector)."""
    if frame is not None:
        sc.frame_set(frame)
    dg = bpy.context.evaluated_depsgraph_get()
    eo = ob.evaluated_get(dg)
    me = eo.to_mesh()
    W = ob.matrix_world
    pts = [W @ v.co for v in me.vertices]
    eo.to_mesh_clear()
    return pts


def export(arm, dst, actions, extra):
    """Grava o .glb com um clipe por acao (na ordem dada)."""
    for o in extra:
        if o.name in bpy.data.objects:
            bpy.data.objects.remove(o)
    ad = arm.animation_data
    ad.action = None
    for tr in list(ad.nla_tracks):
        ad.nla_tracks.remove(tr)
    for act in actions:
        tr = ad.nla_tracks.new(); tr.name = act.name
        st = tr.strips.new(act.name, int(act.frame_range[0]), act)
        st.name = act.name
    for pb in arm.pose.bones:
        pb.matrix_basis = Matrix.Identity(4)
    want = dict(filepath=dst, export_format="GLB", export_yup=True, export_animations=True, export_animation_mode="ACTIONS",
                export_force_sampling=True, export_frame_range=False, export_anim_slide_to_zero=True,
                export_optimize_animation_size=False, export_image_format="AUTO", export_skins=True, use_selection=False,
                export_def_bones=False, export_anim_single_armature=True, export_reset_pose_bones=True, export_cameras=False, export_lights=False)
    known = set(bpy.ops.export_scene.gltf.get_rna_type().properties.keys())
    bpy.ops.export_scene.gltf(**{k: v for k, v in want.items() if k in known})
    out("exportado: %s (%d bytes); opcoes ignoradas: %s" % (dst, os.path.getsize(dst), sorted(set(want) - known)))


def glb_summary(path):
    raw = open(path, "rb").read()
    n = struct.unpack("<I", raw[12:16])[0]
    doc = json.loads(raw[20:20 + n])
    img = None
    if doc.get("images"):
        v = doc["bufferViews"][doc["images"][0]["bufferView"]]
        start = 28 + n + v.get("byteOffset", 0)
        img = (doc["images"][0].get("mimeType"), hashlib.md5(raw[start:start + v["byteLength"]]).hexdigest())
    acc = doc["accessors"]
    anims = []
    for a in doc.get("animations", []):
        anims.append((a["name"], len(a["channels"]), round(max(acc[s["input"]]["max"][0] for s in a["samplers"]), 4)))
    return img, anims, [len(s["joints"]) for s in doc.get("skins", [])]
