# -*- coding: utf-8 -*-
# Monta o .glb final de um NPC a partir do .glb exportado da Tripo (malha + rig Mixamo + animação parada embutida).
# Uso (Blender sem janela; veja rodar.ps1 nesta pasta):
#   blender -b --factory-startup --python montar_npc.py -- <log> <entrada.glb> <saida.glb> <Nome> <altura_m> [giro=Osso:Eixo:graus] [dedos=Right|Left]
# Faz: frente para +Z do jogo (-Y do Blender); altura pedida medida no Idle, da sola ao topo da cabeça; sola no chão
# no Idle; o vaivém do quadril centrado no lugar do NPC; uma só ação "Idle" começando no quadro 0; material fosco com
# uma textura de cor em WEBP (o padrão de hanzo.glb e pasi.glb); e mede postura e deslize.
# giro=RightHand:Y:40 soma um giro constante ao osso em todos os quadros (eixo do próprio osso), para afastar do corpo
# o que a mão segura. dedos=Right tira a animação dos dedos dessa mão: eles ficam como foram modelados, fechados no
# cabo (o parado da Tripo abre a mão e o objeto fica solto). Os nós de material são achados pelo tipo.
import sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from comum import *
import bpy
from mathutils import Vector, Matrix, Quaternion

def skinned(sc):
    return [o for o in sc.objects if o.type == "MESH" and o.find_armature() is not None]

def bounds_eval(sc):
    dg = bpy.context.evaluated_depsgraph_get()
    lo = Vector((9e9,)*3); hi = Vector((-9e9,)*3)
    for o in skinned(sc):
        e = o.evaluated_get(dg); me = e.to_mesh()
        for v in me.vertices:
            p = e.matrix_world @ v.co
            for i in range(3):
                lo[i] = min(lo[i], p[i]); hi[i] = max(hi[i], p[i])
        e.to_mesh_clear()
    return lo, hi

def rest(arm):
    saved = None
    if arm.animation_data:
        saved = arm.animation_data.action
        arm.animation_data.action = None
    for pb in arm.pose.bones:
        pb.location = (0,0,0); pb.rotation_quaternion = (1,0,0,0); pb.rotation_euler = (0,0,0); pb.scale = (1,1,1)
    bpy.context.view_layer.update()
    return saved

def set_action(arm, act):
    if not arm.animation_data: arm.animation_data_create()
    arm.animation_data.action = act
    try:
        if act is not None and act.slots: arm.animation_data.action_slot = act.slots[0]
    except Exception as e:
        out("  aviso slot:", e)

def wpos(arm, name, tail=False):
    pb = arm.pose.bones[name]
    return arm.matrix_world @ (pb.tail if tail else pb.head)

def fcurves_of(act):
    res = []
    try:
        for layer in act.layers:
            for strip in layer.strips:
                for slot in act.slots:
                    cb = strip.channelbag(slot)
                    if cb: res.extend([(cb, fc) for fc in cb.fcurves])
    except Exception:
        res = [(None, fc) for fc in act.fcurves]
    return res

def main():
    src, dst, name, height = ARGS[1], ARGS[2], ARGS[3], float(ARGS[4])
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=src)
    sc = bpy.context.scene
    out("blender", bpy.app.version_string, "fps", sc.render.fps, "entrada", os.path.basename(src), os.path.getsize(src))
    arm = next(o for o in sc.objects if o.type == "ARMATURE")
    meshes = skinned(sc)
    out("objetos:", [(o.name, o.type) for o in sc.objects])
    names = [b.name for b in arm.data.bones]
    out("ossos", len(names), "mixamorig:", sum(1 for n in names if n.startswith("mixamorig:")), "outros", [n for n in names if not n.startswith("mixamorig:")][:10])
    acts = list(bpy.data.actions)
    out("ações na entrada:", [(a.name, tuple(a.frame_range)) for a in acts])

    # junta malhas com pele num objeto só, se vier mais de uma
    if len(meshes) > 1:
        bpy.ops.object.select_all(action="DESELECT")
        for m in meshes: m.select_set(True)
        bpy.context.view_layer.objects.active = meshes[0]
        bpy.ops.object.join()
        meshes = skinned(sc)
    mesh = meshes[0]
    # tira qualquer pai acima do esqueleto, mantendo a transformação
    if arm.parent is not None:
        mw = arm.matrix_world.copy(); arm.parent = None; arm.matrix_world = mw
    act = acts[0] if acts else None
    saved = rest(arm)

    # --- frente: dedos do pé para -Y do Blender (= +Z do jogo)
    def toe_dir():
        d = Vector((0,0,0))
        for s in ("Left", "Right"):
            d += wpos(arm, "mixamorig:%sToeBase" % s) - wpos(arm, "mixamorig:%sFoot" % s)
        d.z = 0
        return d.normalized()
    d = toe_dir()
    ang = -math.pi / 2 - math.atan2(d.y, d.x)   # giro em torno de Z que leva os dedos para -Y
    out("frente antes: dedos apontam (%.2f, %.2f); giro aplicado %.1f graus" % (d.x, d.y, math.degrees(ang)))
    arm.matrix_world = Matrix.Rotation(ang, 4, "Z") @ arm.matrix_world
    bpy.context.view_layer.update()
    d = toe_dir()
    lh = wpos(arm, "mixamorig:LeftHand"); rh = wpos(arm, "mixamorig:RightHand")
    out("frente depois: dedos (%.2f, %.2f)  mão esquerda x=%.2f  direita x=%.2f (esquerda deve ser +x)" % (d.x, d.y, lh.x, rh.x))

    # --- altura, pés no chão, centro
    lo, hi = bounds_eval(sc)
    # altura = do chão ao topo da cabeça (vértices presos à cabeça), não ao que estiver preso nas costas
    gi = {g.name: g.index for g in mesh.vertex_groups}
    head_ids = {gi[n] for n in ("mixamorig:Head", "mixamorig:HeadTop_End") if n in gi}
    top = -9e9
    for v in mesh.data.vertices:
        w = sum(g.weight for g in v.groups if g.group in head_ids)
        if w >= 0.5: top = max(top, (mesh.matrix_world @ v.co).z)
    out("topo da cabeça %.3f  topo da caixa %.3f  (antes da escala; diferença = coisa mais alta que a cabeça)" % (top, hi.z))
    k = height / (top - lo.z)
    arm.matrix_world = Matrix.Scale(k, 4) @ arm.matrix_world
    bpy.context.view_layer.update()
    lo, hi = bounds_eval(sc)
    hips = wpos(arm, "mixamorig:Hips")
    arm.matrix_world = Matrix.Translation((-hips.x, -hips.y, -lo.z)) @ arm.matrix_world
    bpy.context.view_layer.update()
    lo, hi = bounds_eval(sc)
    out("escala aplicada %.4f -> repouso lo %s hi %s  altura até o topo da cabeça %.3f  (caixa inteira %.3f)" % (k, tuple(round(v,3) for v in lo), tuple(round(v,3) for v in hi), height, hi.z - lo.z))

    # --- animação
    if act is None:
        raise RuntimeError("a entrada não tem animação: exporte da Tripo com a animação parada embutida")
    act.name = "Idle"
    for a in list(bpy.data.actions):
        if a != act: bpy.data.actions.remove(a)
    # curvas do objeto inteiro (posição/rotação/escala do esqueleto) desfariam giro e escala: fora
    removed = 0
    for cb, fc in fcurves_of(act):
        if not fc.data_path.startswith("pose.bones"):
            (cb.fcurves if cb else act.fcurves).remove(fc); removed += 1
    out("curvas fora dos ossos removidas:", removed)
    set_action(arm, act)
    # começa no quadro 0: senão o glTF ganha um quadro parado no início e o loop dá um soluço de 1/24 s
    shift = act.frame_range[0]
    if abs(shift) > 1e-6:
        for cb, fc in fcurves_of(act):
            for kp in fc.keyframe_points:
                kp.co.x -= shift; kp.handle_left.x -= shift; kp.handle_right.x -= shift
            fc.update()
    f0, f1 = int(round(act.frame_range[0])), int(round(act.frame_range[1]))
    sc.frame_start, sc.frame_end = f0, f1

    # --- mão que segura objeto: dedos ficam na pose modelada
    for side in [a[6:] for a in ARGS[5:] if a.startswith("dedos=")]:
        n = 0
        for cb, fc in fcurves_of(act):
            if fc.data_path.startswith('pose.bones["mixamorig:%sHand' % side) and not fc.data_path.startswith('pose.bones["mixamorig:%sHand"]' % side):
                (cb.fcurves if cb else act.fcurves).remove(fc); n += 1
        for pb in arm.pose.bones:
            if pb.name.startswith("mixamorig:%sHand" % side) and pb.name != "mixamorig:%sHand" % side:
                pb.location = (0, 0, 0); pb.rotation_quaternion = (1, 0, 0, 0); pb.scale = (1, 1, 1)
        out("dedos da mão %s sem animação (pose modelada): %d curvas removidas" % (side, n))

    # --- giros constantes pedidos (ex.: punho que segura um objeto atravessando a perna)
    for spec in [a[5:] for a in ARGS[5:] if a.startswith("giro=")]:
        bone, axis, deg = spec.split(":")
        delta = Quaternion({"X": Vector((1, 0, 0)), "Y": Vector((0, 1, 0)), "Z": Vector((0, 0, 1))}[axis], math.radians(float(deg)))
        path = 'pose.bones["mixamorig:%s"].rotation_quaternion' % bone
        curves = {fc.array_index: (cb, fc) for cb, fc in fcurves_of(act) if fc.data_path == path}
        if len(curves) != 4:
            raise RuntimeError("giro: o osso %s não tem as 4 curvas de rotação" % bone)
        vals = [(Quaternion([curves[i][1].evaluate(f) for i in range(4)]) @ delta) for f in range(f0, f1 + 1)]
        for i in range(4):
            fc = curves[i][1]
            while len(fc.keyframe_points): fc.keyframe_points.remove(fc.keyframe_points[0], fast=True)
            fc.keyframe_points.add(len(vals))
            for n, q in enumerate(vals):
                kp = fc.keyframe_points[n]; kp.co = (f0 + n, q[i]); kp.interpolation = "LINEAR"
            fc.update()
        out("giro constante de %s graus no eixo %s do osso %s, em %d quadros" % (deg, axis, bone, len(vals)))

    # --- altura e chão medidos no Idle (em pé de verdade), não na pose de repouso de braços abertos
    def idle_extents():
        zs = []; hs = []
        dgl = None
        for f in range(f0, f1 + 1, max(1, (f1 - f0) // 30)):
            sc.frame_set(f)
            dg = bpy.context.evaluated_depsgraph_get()
            e = mesh.evaluated_get(dg); me = e.to_mesh()
            zmin = 9e9; htop = -9e9
            for v in me.vertices:
                z = (e.matrix_world @ v.co).z
                if z < zmin: zmin = z
                if v.index in head_verts and z > htop: htop = z
            e.to_mesh_clear()
            zs.append(zmin); hs.append(htop - zmin)
        zs.sort(); hs.sort()
        return zs[len(zs) // 2], hs[len(hs) // 2], zs[0]
    head_verts = set()
    for v in mesh.data.vertices:
        if sum(g.weight for g in v.groups if g.group in head_ids) >= 0.5: head_verts.add(v.index)
    sole, tall, lowest = idle_extents()
    k2 = height / tall
    arm.matrix_world = Matrix.Scale(k2, 4) @ arm.matrix_world
    bpy.context.view_layer.update()
    sole, tall, lowest = idle_extents()
    arm.matrix_world = Matrix.Translation((0, 0, -sole)) @ arm.matrix_world
    bpy.context.view_layer.update()
    sole, tall, lowest = idle_extents()
    out("no Idle: escala corrigida por %.4f; altura da sola ao topo da cabeça %.3f m (mediana); sola em z=%.3f (mediana), ponto mais baixo de todos z=%.3f" % (k2, tall, sole, lowest))
    out("Idle: quadros %d..%d  duração %.2fs" % (f0, f1, (f1 - f0) / sc.render.fps))

    # --- centra o Idle no lugar do NPC: o meio do vaivém do quadril fica em x=0, y=0 (antes ele ia só para um lado)
    hmin = Vector((9e9, 9e9)); hmax = Vector((-9e9, -9e9))
    for f in range(f0, f1 + 1, max(1, (f1 - f0) // 96)):
        sc.frame_set(f)
        p = wpos(arm, "mixamorig:Hips")
        hmin.x = min(hmin.x, p.x); hmin.y = min(hmin.y, p.y); hmax.x = max(hmax.x, p.x); hmax.y = max(hmax.y, p.y)
    cx, cy = (hmin.x + hmax.x) / 2, (hmin.y + hmax.y) / 2
    arm.matrix_world = Matrix.Translation((-cx, -cy, 0)) @ arm.matrix_world
    bpy.context.view_layer.update()
    out("centro do vaivém do quadril estava em (%.3f, %.3f); esqueleto deslocado para ficar em (0, 0)" % (cx, cy))

    # --- medidas de postura e deslize ao longo do Idle
    step = max(1, (f1 - f0) // 24)
    frames = list(range(f0, f1 + 1, step))
    if frames[-1] != f1: frames.append(f1)
    rng = {}
    def track(key, p):
        r = rng.setdefault(key, [Vector((9e9,)*3), Vector((-9e9,)*3)])
        for i in range(3):
            r[0][i] = min(r[0][i], p[i]); r[1][i] = max(r[1][i], p[i])
    knee_min = {"Left": 999, "Right": 999}; knee_max = {"Left": -999, "Right": -999}; knee_back = 0
    wrist_max = {"Left": 0, "Right": 0}
    first = {}; last = {}
    blo = Vector((9e9,)*3); bhi = Vector((-9e9,)*3)
    for f in frames:
        sc.frame_set(f)
        for n in ("Hips", "Head", "LeftFoot", "RightFoot", "LeftToeBase", "RightToeBase", "LeftHand", "RightHand"):
            p = wpos(arm, "mixamorig:" + n); track(n, p)
            if f == f0: first[n] = p.copy()
            last[n] = p.copy()
        for s in ("Left", "Right"):
            hip = wpos(arm, "mixamorig:%sUpLeg" % s); knee = wpos(arm, "mixamorig:%sLeg" % s); ank = wpos(arm, "mixamorig:%sFoot" % s)
            a = (hip - knee).angle(ank - knee)
            flex = 180 - math.degrees(a)
            knee_min[s] = min(knee_min[s], flex); knee_max[s] = max(knee_max[s], flex)
            # joelho atrás da linha quadril-tornozelo (frente = -Y) com dobra relevante = hiperextensão
            t = (knee.z - ank.z) / max(1e-6, (hip.z - ank.z)); line_y = ank.y + (hip.y - ank.y) * t
            if knee.y > line_y + 0.01 * height and flex > 4: knee_back += 1
            fa = wpos(arm, "mixamorig:%sHand" % s) - wpos(arm, "mixamorig:%sForeArm" % s)
            hd = wpos(arm, "mixamorig:%sHandMiddle1" % s) - wpos(arm, "mixamorig:%sHand" % s)
            wrist_max[s] = max(wrist_max[s], math.degrees(fa.angle(hd)))
        lo, hi = bounds_eval(sc)
        for i in range(3):
            blo[i] = min(blo[i], lo[i]); bhi[i] = max(bhi[i], hi[i])
    for n, r in rng.items():
        out("  %-13s min %s max %s  amplitude xy %.3f m" % (n, tuple(round(v,3) for v in r[0]), tuple(round(v,3) for v in r[1]), math.hypot(r[1].x - r[0].x, r[1].y - r[0].y)))
    out("  fecha o loop: quadril primeiro-último %.4f m, cabeça %.4f m" % ((first["Hips"] - last["Hips"]).length, (first["Head"] - last["Head"]).length))
    out("  joelho (flexão em graus) esq %.1f..%.1f  dir %.1f..%.1f  quadros com joelho para trás: %d de %d" % (knee_min["Left"], knee_max["Left"], knee_min["Right"], knee_max["Right"], knee_back, 2 * len(frames)))
    out("  punho (desvio máximo mão x antebraço, graus) esq %.1f  dir %.1f" % (wrist_max["Left"], wrist_max["Right"]))
    out("  caixa no Idle lo %s hi %s" % (tuple(round(v,3) for v in blo), tuple(round(v,3) for v in bhi)))
    sc.frame_set(f0)

    # --- nomes e material no padrão
    arm.name = name + "Skeleton"; arm.data.name = name + "Skeleton"
    mesh.name = name; mesh.data.name = name
    mesh.data.calc_loop_triangles()
    out("malha: vértices %d  triângulos %d  materiais %d" % (len(mesh.data.vertices), len(mesh.data.loop_triangles), len(mesh.data.materials)))
    for m in mesh.data.materials:
        nt = m.node_tree
        bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
        tex = None
        if bsdf.inputs["Base Color"].is_linked:
            n = bsdf.inputs["Base Color"].links[0].from_node
            while n is not None and n.type != "TEX_IMAGE":
                n = next((i.links[0].from_node for i in n.inputs if i.is_linked), None)
            tex = n
        for inp in ("Metallic", "Roughness", "Normal", "Emission Color", "Alpha"):
            s = bsdf.inputs.get(inp)
            if s is None: continue
            for l in list(s.links): nt.links.remove(l)
        bsdf.inputs["Metallic"].default_value = 0.0
        bsdf.inputs["Roughness"].default_value = 0.9
        m.blend_method = "OPAQUE" if hasattr(m, "blend_method") else m.blend_method
        if tex is not None and tex.image is not None:
            img = tex.image
            out("  textura de cor:", img.name, tuple(img.size), img.file_format)
            if max(img.size) > 2048:
                img.scale(2048, 2048); out("  reduzida para 2048")
            img.name = "Color"
            for l in list(bsdf.inputs["Base Color"].links): nt.links.remove(l)
            nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
        else:
            out("  AVISO: material sem textura de cor ligada")
        for n in list(nt.nodes):
            if n.type == "TEX_IMAGE" and (tex is None or n.name != tex.name): nt.nodes.remove(n)

    # --- exporta só o esqueleto e a malha
    bpy.ops.object.select_all(action="DESELECT")
    arm.select_set(True); mesh.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.export_scene.gltf(filepath=dst, export_format="GLB", use_selection=True, export_yup=True,
        export_image_format="WEBP", export_image_quality=90, export_animations=True, export_animation_mode="ACTIONS",
        export_skins=True, export_morph=False, export_apply=False, export_force_sampling=True, export_frame_range=False,
        export_optimize_animation_size=True, export_anim_single_armature=True)
    out("gravado", dst, os.path.getsize(dst), "bytes")
run(main)
