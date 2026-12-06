# -*- coding: utf-8 -*-
"""Estudo de um monstro antes de refazer a animacao: ossos, pesos, clipes e fotos quadro a quadro.

    rodar.ps1 estudo.py <modelo.glb> <pasta de fotos> <prefixo>
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from comum import *


def main():
    src, shots, prefix = ARGS[1], ARGS[2], ARGS[3]
    sc, arm, ob = load(src)
    out("armadura %s: mundo loc %s rot %s escala %s" % (arm.name, r3(arm.matrix_world.translation), r3(arm.matrix_world.to_euler()), r3(arm.matrix_world.to_scale())))
    out("malha %s: %d vertices, %d faces, pai %s" % (ob.name, len(ob.data.vertices), len(ob.data.polygons), ob.parent.name if ob.parent else None))
    pts = mesh_points(ob, sc)
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    out("malha no mundo: de %s a %s" % (r3(lo), r3(hi)))
    A = arm.matrix_world
    count = {g.index: 0 for g in ob.vertex_groups}
    for v in ob.data.vertices:
        for g in v.groups:
            if g.weight > 0.3:
                count[g.group] += 1
    gname = {g.name: count[g.index] for g in ob.vertex_groups}
    for b in arm.data.bones:
        out("osso %-24s pai %-24s cabeca %s ponta %s verts %d" % (b.name, b.parent.name if b.parent else "-", r3(A @ b.head_local), r3(A @ b.tail_local), gname.get(b.name, -1)))
    acts = list(bpy.data.actions)
    out("acoes: %s" % [(a.name, tuple(a.frame_range)) for a in acts])
    cam, extra = setup_render(sc, (520, 520))
    c = (lo + hi) / 2
    size = max(hi.x - lo.x, hi.y - lo.y, hi.z - lo.z)
    views = (("cima", c + Vector((0, -0.01, size * 3.2)), c), ("lado", c + Vector((size * 3.2, 0, size * 0.3)), c), ("frente", c + Vector((0, -size * 3.2, size * 0.5)), c),
             ("jogo", c + Vector((0.55, -0.62, 0.56)).normalized() * size * 3.4, c))
    arm.data.pose_position = "REST"
    for name, pos, tgt in views:
        shoot(sc, cam, os.path.join(shots, "%s_rest_%s.jpg" % (prefix, name)), pos, tgt)
    arm.data.pose_position = "POSE"
    for act in acts:
        use_action(arm, act)
        f0, f1 = int(act.frame_range[0]), int(act.frame_range[1])
        for k in range(6):
            f = f0 + (f1 - f0) * k // 6
            sc.frame_set(f)
            for name, pos, tgt in (views[0], views[1]):
                shoot(sc, cam, os.path.join(shots, "%s_%s_%03d_%s.jpg" % (prefix, act.name, f, name)), pos, tgt)
        # quanto cada osso mexe no clipe (ponta no mundo)
        move = {}
        for f in range(f0, f1 + 1):
            sc.frame_set(f)
            for pb in arm.pose.bones:
                p = A @ pb.tail
                a = move.setdefault(pb.name, [p.copy(), p.copy(), p.copy(), None])
                a[0] = Vector((min(a[0][i], p[i]) for i in range(3))); a[1] = Vector((max(a[1][i], p[i]) for i in range(3)))
                a[3] = p.copy()
        for n, a in move.items():
            out("clipe %s osso %-24s amplitude %s  inicio-fim %s" % (act.name, n, r3(a[1] - a[0]), r3(a[3] - a[2])))


run(main)
