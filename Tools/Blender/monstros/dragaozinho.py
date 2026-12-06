# -*- coding: utf-8 -*-
"""Budge Dragon (dragaozinho): esqueleto novo de 21 ossos e Idle, Walk, Attack e Death refeitos (rodada 167).

    powershell -ExecutionPolicy Bypass -File rodar.ps1 dragaozinho.py <budge_dragon_original.glb> <saida.glb> <pasta de fotos> [--estudo] [--sem-fotos]

Parte sempre do modelo original (Tools/Blender/monstros/originais/budge_dragon.glb, md5 deb99a23f43e5679ecd93b69a1b0f415),
nunca do .glb ja regravado. Roda num Blender a parte, sem janela.

O que havia: esqueleto de 3 ossos (corpo e duas asas). O corpo inteiro era um bloco: pescoco, cabeca, cauda, pernas e
bracos nao mexiam, e as asas eram duas placas rigidas. Parte da asa direita (o dedo de baixo) estava presa ao corpo e
ficava para tras na batida. O modelo vem em pe, de asas abertas num plano de frente, e voava assim.

O que este script faz:
  1. Esqueleto novo: Hips, Chest, Neck, Head, Jaw, Tail1..Tail6, WingL1/WingL2, WingR1/WingR2, LegL/FootL, LegR/FootR,
     ArmL, ArmR. Pesos calculados aqui (malha soldada, pesos automaticos do Blender, devolvidos a malha original pela
     posicao do vertice; a boca e separada por regra).
  2. Pose de voo: o corpo inclina para a frente (a asa, que no modelo fica de pe, passa a bater para cima e para
     baixo e aparece aberta para a camera do jogo), a cabeca olha para a frente, as pernas recolhem e a cauda segue atras.
  3. Clipes (30 quadros por segundo):
       Idle   1,2 s  lacao: paira, duas batidas de asa, cauda ondulando, cabeca olhando.
       Walk   0,8 s  lacao: mais inclinado, duas batidas mais fortes, cauda esticada para tras. Sem avanco no clipe.
       Attack 1,0 s  recua e ergue a cabeca de boca aberta (0 a 0,27 s), da o bote mordendo (0,27 a 0,367 s),
                     SEGURA a pose (0,367 a 0,63 s) e volta a pairar. O golpe acerta em STRIKE_FRAME / 30 s.
       Death  1,3 s  leva o tranco, perde as asas, cai de bruços em 0,6 s (o cliente desce o corpo nesse tempo) e fica
                     estendido no chao, de asas abertas. A ultima pose encosta em z = 0 do modelo.
No mundo do Blender: frente = -Y, cima = +Z.
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from comum import *
import bmesh
import numpy as np
from mathutils.kdtree import KDTree

X, Y, Z = Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1))
FWD = Vector((0, -1, 0))

# juntas no mundo (m), tiradas das vistas ortogonais do modelo original; o lado direito e o espelho
J = {
    "hips": (0, -0.54, 0.50), "chest": (0, -0.60, 0.80), "neck": (0, -0.635, 0.97), "head": (0, -0.64, 1.13), "snout": (0, -0.94, 1.11),
    "jaw": (0, -0.68, 1.10), "chin": (0, -0.90, 1.03),
    "shoulder": (0.13, -0.50, 0.92), "wrist": (0.34, -0.50, 1.30), "wingtip": (0.95, -0.50, 1.33),
    "thigh": (0.14, -0.56, 0.60), "ankle": (0.17, -0.64, 0.41), "toes": (0.17, -0.74, 0.26),
    "arm": (0.16, -0.61, 0.79), "hand": (0.25, -0.78, 0.70),
}
# linha do meio da cauda (y, z), da raiz a ponta; o script ajusta o z pela malha
TAIL = [(-0.47, 0.40), (-0.36, 0.23), (-0.17, 0.11), (0.05, 0.075), (0.28, 0.09), (0.52, 0.14), (0.94, 0.33)]


def T(v): return Matrix.Translation(Vector(v))
def R(axis, deg): return Matrix.Rotation(math.radians(deg), 4, axis)
def about(p, m): return T(p) @ m @ T(-Vector(p))
def smooth(u):
    u = min(1.0, max(0.0, u))
    return u * u * (3 - 2 * u)
def lerp(a, b, u): return a + (b - a) * u
def key(table, f):
    if f <= table[0][0]:
        return table[0][1]
    for (fa, va), (fb, vb) in zip(table, table[1:]):
        if f <= fb:
            return lerp(va, vb, smooth((f - fa) / float(fb - fa)))
    return table[-1][1]
def mirror(p): return (-p[0], p[1], p[2])


# ----------------------------------------------------------------------------------------------- esqueleto e pesos

def bone_table(ob):
    """(nome, pai, cabeca, ponta) de cada osso, com a cauda acertada pela malha."""
    P = np.array([ob.matrix_world @ v.co for v in ob.data.vertices])
    tail = []
    for y, z in TAIL:
        s = P[(np.abs(P[:, 0]) < 0.11) & (np.abs(P[:, 1] - y) < 0.035) & (P[:, 2] < z + 0.16) & (P[:, 2] > z - 0.16)]
        zc = float((s[:, 2].min() + np.percentile(s[:, 2], 80)) / 2) if len(s) > 20 and y > -0.30 else z
        tail.append((0.0, y, zc))
    tail[-1] = (0.0, TAIL[-1][0], TAIL[-1][1])
    out("linha da cauda: " + ", ".join("(%.2f, %.3f)" % (p[1], p[2]) for p in tail))
    t = [("Hips", None, J["hips"], J["chest"]), ("Chest", "Hips", J["chest"], J["neck"]), ("Neck", "Chest", J["neck"], J["head"]),
         ("Head", "Neck", J["head"], J["snout"]), ("Jaw", "Head", J["jaw"], J["chin"])]
    for i in range(6):
        t.append(("Tail%d" % (i + 1), "Hips" if i == 0 else "Tail%d" % i, tail[i], tail[i + 1]))
    for side, f in (("L", lambda p: p), ("R", mirror)):
        t += [("Wing%s1" % side, "Chest", f(J["shoulder"]), f(J["wrist"])), ("Wing%s2" % side, "Wing%s1" % side, f(J["wrist"]), f(J["wingtip"])),
              ("Leg%s" % side, "Hips", f(J["thigh"]), f(J["ankle"])), ("Foot%s" % side, "Leg%s" % side, f(J["ankle"]), f(J["toes"])),
              ("Arm%s" % side, "Chest", f(J["arm"]), f(J["hand"]))]
    return t


def rebuild(sc, arm, ob):
    """Troca os 3 ossos antigos pelo esqueleto novo e calcula os pesos. Devolve a tabela de ossos."""
    table = bone_table(ob)
    old = {g.index: g.name for g in ob.vertex_groups}
    old_wing = [max([x.weight for x in v.groups if old[x.group].startswith("Wing")] + [0.0]) for v in ob.data.vertices]
    bpy.context.view_layer.objects.active = arm
    for o in sc.objects:
        o.select_set(o == arm)
    bpy.ops.object.mode_set(mode="EDIT")
    eb = arm.data.edit_bones
    for b in list(eb):
        eb.remove(b)
    Ai = arm.matrix_world.inverted()
    for name, parent, head, tailp in table:
        b = eb.new(name)
        b.head, b.tail = Ai @ Vector(head), Ai @ Vector(tailp)
        if parent:
            b.parent = eb[parent]
    bpy.ops.object.mode_set(mode="OBJECT")
    for g in list(ob.vertex_groups):
        ob.vertex_groups.remove(g)

    # copia soldada da malha (o arquivo vem com as faces soltas nas emendas da textura): os pesos automaticos precisam dela
    work = ob.copy(); work.data = ob.data.copy(); sc.collection.objects.link(work)
    for m in list(work.modifiers):
        work.modifiers.remove(m)
    work.parent = None
    work.matrix_world = ob.matrix_world.copy()
    bm = bmesh.new(); bm.from_mesh(work.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0004)
    bm.to_mesh(work.data); bm.free()
    for o in sc.objects:
        o.select_set(o in (work, arm))
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.parent_set(type="ARMATURE_AUTO")
    wn = {g.index: g.name for g in work.vertex_groups}
    filled = sum(1 for v in work.data.vertices if any(x.weight > 0.001 for x in v.groups))
    out("malha soldada: %d vertices (a original tem %d); com peso automatico: %d" % (len(work.data.vertices), len(ob.data.vertices), filled))
    if filled < len(work.data.vertices) * 0.98:
        raise RuntimeError("os pesos automaticos do Blender nao cobriram a malha")
    Ww = work.matrix_world
    kd = KDTree(len(work.data.vertices))
    for v in work.data.vertices:
        kd.insert(Ww @ v.co, v.index)
    kd.balance()
    groups = {name: ob.vertex_groups.new(name=name) for name, _, _, _ in table}
    W = ob.matrix_world
    worst = 0.0
    weights = []
    for v in ob.data.vertices:
        p = W @ v.co
        _, idx, dist = kd.find(p)
        worst = max(worst, dist)
        ws = {wn[x.group]: x.weight for x in work.data.vertices[idx].groups if x.weight > 0.001}
        weights.append((p, ws))
    out("maior distancia entre um vertice e o seu par na malha soldada: %.5f m" % worst)
    bpy.data.objects.remove(work)
    SEGMENTS[:] = [(n, Vector(h), Vector(t)) for n, _, h, t in table]
    orphans = sum(1 for p, ws in weights if not ws)
    fix_weights(weights)
    out("vertices sem peso automatico, dados ao osso mais perto: %d" % orphans)
    for i, (p, ws) in enumerate(weights):
        top = sorted(ws.items(), key=lambda kv: -kv[1])[:4]          # o Godot usa 4 influencias por vertice
        tot = sum(w for _, w in top) or 1.0
        for n, w in top:
            groups[n].add([i], w / tot, "REPLACE")
    mod = next((m for m in ob.modifiers if m.type == "ARMATURE"), None)
    if mod is None:
        mod = ob.modifiers.new("Armature", "ARMATURE")
    mod.object = arm
    ob.parent = arm
    count = {}
    for p, ws in weights:
        n = max(ws.items(), key=lambda kv: kv[1])[0]
        count[n] = count.get(n, 0) + 1
    out("vertices por osso dominante: " + ", ".join("%s %d" % (n, count.get(n, 0)) for n, _, _, _ in table))
    DOMINANT[:] = [max(ws.items(), key=lambda kv: kv[1])[0] for p, ws in weights]
    left_out = sum(1 for (p, ws), w in zip(weights, old_wing) if w < 0.1 and sum(x for n, x in ws.items() if n.startswith("Wing")) > 0.9)
    out("asa: %d vertices que sao so de asa no esqueleto novo estavam presos ao corpo no antigo (peso de asa abaixo de 10%%)" % left_out)
    return table


SEGMENTS = []          # (nome, cabeca, ponta) no mundo, preenchido em rebuild
WING_FOLD = (0.36, 0.66)   # faixa (distancia ao meio do corpo, m) em que a asa passa do osso de dentro para o de fora
DOMINANT = []          # osso dominante de cada vertice, preenchido em rebuild


def nearest_bone(p):
    side = 1 if p.x >= 0 else -1
    best = min((seg_dist(p, a, b, 0.0), n) for n, a, b in SEGMENTS if not (n[-1] in "LR" or n[-2] in "LR") or (("L" in n[-2:]) == (side > 0)))
    return best[1]


def seg_dist(p, a, b, beyond):
    """Distancia do ponto ao segmento a-b, esticado um pouco alem de b."""
    d = b - a
    t = max(0.0, min(1.0 + beyond / d.length, (p - a).dot(d) / d.length_squared))
    return (p - (a + d * t)).length


def fix_weights(weights):
    """Regras por cima do peso automatico: a boca (maxilar de baixo) e a limpeza de influencias cruzadas."""
    hinge, chin, snout = Vector(J["jaw"]), Vector(J["chin"]), Vector(J["snout"])
    mid = ((chin - hinge).normalized() + (snout - hinge).normalized()).normalized()      # linha do meio da boca aberta
    up = X.cross(mid).normalized()
    if up.z < 0:
        up = -up
    for p, ws in weights:
        head_w = ws.get("Head", 0.0) + ws.get("Jaw", 0.0)
        if head_w > 0.0:
            d = p - hinge
            along, off = d.dot(mid), d.dot(up)
            if along > -0.02 and abs(p.x) < 0.2:
                # abaixo da linha do meio da boca = maxilar; a faixa de mistura cresce perto da dobradica
                band = 0.012 + 0.03 * smooth(1 - along / 0.10)
                j = smooth(0.5 - off / (2 * band)) * smooth((along + 0.02) / 0.06)
            else:
                j = 0.0
            ws["Jaw"], ws["Head"] = head_w * j, head_w * (1 - j)
        # influencias cruzadas que o peso automatico deixa passar entre partes vizinhas
        ax = abs(p.x)
        side = "L" if p.x > 0 else "R"
        f = (lambda q: q) if p.x > 0 else mirror
        wsum = sum(w for n, w in ws.items() if n.startswith("Wing"))
        if wsum > 0:
            # a membrana tem fendas ao longo dos dedos: se cada lado da fenda seguisse um osso, ela rasgava. A divisao entre
            # a parte de dentro (Wing1) e a de fora (Wing2) depende so da distancia ao corpo: a asa dobra como um pano.
            for n in [n for n in ws if n.startswith("Wing")]:
                ws.pop(n)
            t = smooth((ax - WING_FOLD[0]) / (WING_FOLD[1] - WING_FOLD[0]))
            ws["Wing%s1" % side], ws["Wing%s2" % side] = wsum * (1 - t), wsum * t
        if ax > 0.33 and p.z > 0.80:
            # so asa chega tao longe do corpo: tira corpo, braco e perna da membrana
            wing = {n: w for n, w in ws.items() if n.startswith("Wing")}
            if not wing:
                wing = {"Wing%s2" % side: 1.0}
            ws.clear(); ws.update(wing)
        else:
            if not (ax > 0.07 and p.z > 0.72):
                for n in [n for n in ws if n.startswith("Wing")]:
                    ws.pop(n)
            d_arm = seg_dist(p, Vector(f(J["arm"])), Vector(f(J["hand"])), 0.06)
            keep = smooth((0.15 - d_arm) / 0.05)
            if p.y > -0.56 and p.z > 0.86:
                keep = 0.0                                  # atras do ombro e a raiz da asa, nao o braco
            for n in [n for n in ws if n.startswith("Arm")]:
                ws[n] *= keep
            if not (ax > 0.04 and p.z < 0.78 and p.y < -0.33):
                for n in [n for n in ws if n.startswith(("Leg", "Foot"))]:
                    ws.pop(n)
        if ws.get("Head", 0) + ws.get("Jaw", 0) > 0 and seg_dist(p, Vector(J["head"]), Vector(J["snout"]), 0.0) > 0.42:
            ws.pop("Head", None); ws.pop("Jaw", None)
        # lado errado: asa, perna e braco de um lado nao pegam vertice do outro
        for n in list(ws):
            if n[-1:] in ("L",) or n[-2:-1] == "L":
                side = 1
            elif n[-1:] in ("R",) or n[-2:-1] == "R":
                side = -1
            else:
                continue
            if n.startswith(("Wing", "Leg", "Foot", "Arm")) and p.x * side < -0.03:
                ws.pop(n)
        tot = sum(ws.values())
        if tot <= 1e-6:
            ws.clear(); ws[nearest_bone(p)] = 1.0
        else:
            for n in ws:
                ws[n] /= tot


# ----------------------------------------------------------------------------------------------- pose

class Rig:
    def __init__(self, arm):
        self.arm, self.A = arm, arm.matrix_world.copy()
        self.Ai = self.A.inverted()
        self.restA = {b.name: b.matrix_local.copy() for b in arm.data.bones}
        self.parent = {b.name: (b.parent.name if b.parent else None) for b in arm.data.bones}
        self.names = [b.name for b in arm.data.bones]
        self.kids = {n: [] for n in self.names}
        for n in self.names:
            if self.parent[n]:
                self.kids[self.parent[n]].append(n)
        self.rest = {n: self.A @ self.restA[n] for n in self.names}
        self._tree = {}

    def tree(self, n):
        if n not in self._tree:
            res, st = [], [n]
            while st:
                a = st.pop(); res.append(a); st.extend(self.kids[a])
            self._tree[n] = res
        return self._tree[n]

    def pose(self): return {n: m.copy() for n, m in self.rest.items()}

    def move(self, M, n, D):
        for x in self.tree(n):
            M[x] = D @ M[x]

    def turn(self, M, n, axis, deg):
        """Gira o osso (e os filhos) em torno da propria cabeca; o eixo e dado no espaco do corpo (gira junto com o pai)."""
        if abs(deg) < 1e-5:
            return
        p = self.parent[n]
        if p is not None:
            axis = (M[p].to_3x3() @ self.rest[p].to_3x3().inverted() @ Vector(axis)).normalized()
        self.move(M, n, about(M[n].translation.copy(), R(axis, deg)))

    def basis(self, M, n):
        P = self.Ai @ M[n]
        p = self.parent[n]
        if p is None:
            return self.restA[n].inverted() @ P
        return (self.restA[p].inverted() @ self.restA[n]).inverted() @ ((self.Ai @ M[p]).inverted() @ P)


# parametros de pose (graus e metros). Sinais: pitch + = nariz para baixo; neck/head + = olha para baixo; jaw + = abre
# (0 = boca do modelo, ja aberta; -22 = fechada); tail + = sobe; flap + = asa para cima (no voo); sweep + = asa para tras;
# leg + = perna para tras; arm + = braco para tras.
HOVER = dict(pitch=44.0, roll=0.0, yaw=0.0, dy=0.36, dz=0.10, dx=0.0, chest=0.0, neck=-26.0, head=-20.0, head_yaw=0.0, head_roll=0.0, jaw=-14.0,
             tail=(-14.0, -13.0, -12.0, -11.0, -9.0, -7.0), tail_yaw=(0.0, 0.0, 0.0, 0.0, 0.0, 0.0),
             flapL=0.0, flapR=0.0, tipL=0.0, tipR=0.0, sweepL=14.0, sweepR=14.0,
             legL=-18.0, legR=-18.0, footL=22.0, footR=22.0, armL=-6.0, armR=-6.0)


def mix(a, b, u):
    r = {}
    for k in a:
        r[k] = tuple(lerp(x, y, u) for x, y in zip(a[k], b[k])) if isinstance(a[k], tuple) else lerp(a[k], b[k], u)
    return r


def pose_of(rig, p):
    """Monta a pose a partir dos parametros."""
    M = rig.pose()
    hips = Vector(J["hips"])
    rig.move(M, "Hips", T((p["dx"], p["dy"], p["dz"])) @ about(hips, R(Z, p["yaw"]) @ R(Y, p["roll"]) @ R(X, p["pitch"])))
    rig.turn(M, "Chest", X, p["chest"])
    rig.turn(M, "Neck", X, p["neck"])
    rig.turn(M, "Neck", Z, p["head_yaw"] * 0.4)
    rig.turn(M, "Head", X, p["head"])
    rig.turn(M, "Head", Z, p["head_yaw"] * 0.6)
    rig.turn(M, "Head", Y, p["head_roll"])
    rig.turn(M, "Jaw", X, p["jaw"])
    for i in range(6):
        rig.turn(M, "Tail%d" % (i + 1), X, p["tail"][i])
        rig.turn(M, "Tail%d" % (i + 1), Z, p["tail_yaw"][i])
    for side, s in (("L", 1.0), ("R", -1.0)):
        rig.turn(M, "Wing%s1" % side, Y, p["sweep" + side] * s)
        rig.turn(M, "Wing%s1" % side, Z, p["flap" + side] * s)
        rig.turn(M, "Wing%s2" % side, Z, p["tip" + side] * s)
        rig.turn(M, "Leg" + side, X, p["leg" + side])
        rig.turn(M, "Foot" + side, X, p["foot" + side])
        rig.turn(M, "Arm" + side, X, p["arm" + side])
    return M


IDLE_FRAMES, WALK_FRAMES, ATTACK_FRAMES, DEATH_FRAMES = 60, 24, 30, 39
IDLE_BEATS, WALK_BEATS = 4, 2
STRIKE_FRAME = 11          # quadro em que a mordida fecha (0,367 s)
IMPACT_FRAME = 18          # quadro em que o corpo bate no chao (0,6 s: o tempo em que o cliente desce o voador)


def beat(p, ph, up, down, tip, sweep, bob):
    """Uma batida de asa na fase ph (0..1): sobe devagar, desce depressa; a ponta atrasa; o corpo sobe quando a asa desce."""
    w = 2 * math.pi * ph
    a = math.cos(w - 0.35 * math.sin(w))                    # 1 = no alto, -1 = embaixo (a descida e mais rapida)
    flap = (up - down) / 2 + (up + down) / 2 * a
    lag = math.cos(w - 0.35 * math.sin(w) - 1.1)
    for side in "LR":
        p["flap" + side] = flap
        p["tip" + side] = tip * lag
        p["sweep" + side] += sweep * (0.5 + 0.5 * a)        # no alto a asa recolhe um pouco para tras
    p["dz"] += bob * math.sin(w - 0.6)
    p["pitch"] += 1.6 * math.sin(w - 0.6)
    return p


def params_idle(f):
    u = f / float(IDLE_FRAMES)
    w = 2 * math.pi * u
    p = dict(HOVER)
    p = beat(p, (u * IDLE_BEATS) % 1.0, up=30, down=26, tip=14, sweep=6, bob=0.035)
    p["dz"] += 0.02 * math.sin(w)
    p["head_yaw"] = 9 * math.sin(w)
    p["head"] += 3 * math.sin(w * 2 + 0.5)
    p["neck"] += 2.5 * math.sin(w + 1.0)
    p["jaw"] += 4 * math.sin(w * 2)
    p["tail_yaw"] = tuple((3 + 3.2 * i) * math.sin(w - 0.75 * i) for i in range(6))
    p["tail"] = tuple(HOVER["tail"][i] + (1 + 0.8 * i) * math.sin(w * 2 - 0.6 * i) for i in range(6))
    for side, k in (("L", 0.0), ("R", 1.7)):
        p["leg" + side] += 4 * math.sin(w * 2 + k)
        p["arm" + side] += 5 * math.sin(w * 2 + k + 1.0)
    return p


FLY = dict(HOVER, pitch=60.0, dy=0.44, dz=0.06, neck=-34.0, head=-27.0, jaw=-18.0, tail=(-18.0, -17.0, -15.0, -13.0, -10.0, -8.0),
           sweepL=20.0, sweepR=20.0, legL=6.0, legR=6.0, footL=30.0, footR=30.0, armL=14.0, armR=14.0)


def params_walk(f):
    u = f / float(WALK_FRAMES)
    w = 2 * math.pi * u
    p = dict(FLY)
    p = beat(p, (u * WALK_BEATS) % 1.0, up=36, down=32, tip=17, sweep=8, bob=0.045)
    p["roll"] = 2.0 * math.sin(w)
    p["tail_yaw"] = tuple((2 + 2.6 * i) * math.sin(w - 0.8 * i) for i in range(6))
    p["tail"] = tuple(FLY["tail"][i] + (0.8 + 0.7 * i) * math.sin(w * 2 - 0.6 * i) for i in range(6))
    p["head"] += 2 * math.sin(w * 2)
    return p


def keyed(tables, base, f):
    p = dict(base)
    for k, table in tables.items():
        if isinstance(table[0][1], tuple):
            p[k] = tuple(key([(q, v[i]) for q, v in table], f) for i in range(len(table[0][1])))
        else:
            p[k] = key(table, f)
    return p


def params_attack(f):
    S, N = STRIKE_FRAME, ATTACK_FRAMES
    h = params_idle(0)
    t = {
        "pitch": [(0, h["pitch"]), (S - 3, 20), (S, 66), (S + 8, 64), (N, h["pitch"])],
        "dy": [(0, h["dy"]), (S - 3, h["dy"] + 0.20), (S, h["dy"] - 0.36), (S + 2, h["dy"] - 0.39), (S + 8, h["dy"] - 0.37), (N, h["dy"])],
        "dz": [(0, h["dz"]), (S - 3, h["dz"] + 0.12), (S, h["dz"] - 0.16), (S + 8, h["dz"] - 0.15), (N, h["dz"])],
        "neck": [(0, h["neck"]), (S - 3, -44), (S, -6), (S + 8, -8), (N, h["neck"])],
        "head": [(0, h["head"]), (S - 3, -4), (S - 1, -30), (S, -26), (S + 8, -26), (N, h["head"])],
        "jaw": [(0, h["jaw"]), (S - 4, 14), (S - 1, 20), (S, -22), (S + 8, -22), (S + 11, -8), (N, h["jaw"])],
        "head_roll": [(0, 0), (S, 0), (S + 2, 9), (S + 4, -8), (S + 6, 6), (S + 8, 0), (N, 0)],
        "flapL": [(0, h["flapL"]), (S - 3, 46), (S, -34), (S + 8, -30), (N, h["flapL"])],
        "tipL": [(0, h["tipL"]), (S - 3, 6), (S - 1, 20), (S, -6), (S + 3, -14), (S + 8, -8), (N, h["tipL"])],
        "sweepL": [(0, h["sweepL"]), (S - 3, 4), (S, 30), (S + 8, 28), (N, h["sweepL"])],
        "tail": [(0, h["tail"]), (S - 3, (-6, -8, -10, -10, -8, -6)), (S, (-22, -20, -15, -9, -3, 2)), (S + 3, (-17, -17, -16, -14, -11, -9)), (S + 8, (-18, -17, -15, -13, -10, -8)), (N, h["tail"])],
        "tail_yaw": [(0, h["tail_yaw"]), (S - 3, (0, 0, 0, 0, 0, 0)), (N - 6, (0, 0, 0, 0, 0, 0)), (N, h["tail_yaw"])],
        "legL": [(0, h["legL"]), (S - 3, -40), (S, 16), (S + 8, 14), (N, h["legL"])],
        "armL": [(0, h["armL"]), (S - 3, -30), (S, -42), (S + 8, -40), (N, h["armL"])],
        "head_yaw": [(0, h["head_yaw"]), (4, 0), (N - 5, 0), (N, h["head_yaw"])],
    }
    p = keyed(t, h, f)
    for k in ("flap", "tip", "sweep", "leg", "arm"):
        p[k + "R"] = p[k + "L"]
    return p


LYING = {}       # angulos da pose final da morte, achados por settle()


def params_death(f):
    I, N = IMPACT_FRAME, DEATH_FRAMES
    h = params_idle(0)
    g = LYING
    t = {
        "pitch": [(0, h["pitch"]), (5, 14), (I, 90), (N, 90)],
        "roll": [(0, 0), (5, -12), (I - 5, 16), (I, 0), (N, 0)],
        "yaw": [(0, 0), (I, 14), (N, 14)],
        "dy": [(0, h["dy"]), (5, h["dy"] + 0.14), (I, g["dy"]), (N, g["dy"])],
        "dz": [(0, h["dz"]), (5, h["dz"] + 0.10), (I, g["dz"]), (I + 3, g["dz"] + 0.045), (I + 6, g["dz"]), (N, g["dz"])],
        "neck": [(0, h["neck"]), (5, -48), (I - 2, 10), (I, g["neck"] - 14), (I + 4, g["neck"]), (N, g["neck"])],
        "head": [(0, h["head"]), (5, -30), (I - 2, 16), (I, g["head"] - 10), (I + 4, g["head"] - 8), (I + 7, g["head"]), (N, g["head"])],
        "head_roll": [(0, 0), (I, 0), (I + 6, 24), (N, 24)],
        "head_yaw": [(0, 0), (I, 0), (N, 0)],
        "jaw": [(0, h["jaw"]), (4, 22), (I, 6), (I + 5, -10), (N, -10)],
        "flapL": [(0, h["flapL"]), (5, 52), (I - 2, 60), (I + 2, g["flapL"] + 8), (I + 5, g["flapL"]), (N, g["flapL"])],
        "flapR": [(0, h["flapR"]), (5, 40), (I - 2, 66), (I + 3, g["flapR"] + 8), (I + 6, g["flapR"]), (N, g["flapR"])],
        "tipL": [(0, h["tipL"]), (5, -10), (I - 2, 22), (I + 3, g["tipL"] + 10), (I + 7, g["tipL"]), (N, g["tipL"])],
        "tipR": [(0, h["tipR"]), (5, -14), (I - 2, 26), (I + 4, g["tipR"] + 10), (I + 8, g["tipR"]), (N, g["tipR"])],
        "sweepL": [(0, h["sweepL"]), (5, 0), (I, g["sweepL"]), (N, g["sweepL"])],
        "sweepR": [(0, h["sweepR"]), (5, 4), (I, g["sweepR"]), (N, g["sweepR"])],
        "tail": [(0, h["tail"]), (5, (-10, -12, -12, -10, -6, -2)), (I - 3, (-10, -8, -6, -4, -2, 0)), (I + 4, g["tail"]), (N, g["tail"])],
        "tail_yaw": [(0, h["tail_yaw"]), (5, (0, 0, 0, 0, 0, 0)), (I + 3, g["tail_yaw"]), (I + 8, tuple(v * 0.7 for v in g["tail_yaw"])), (I + 13, g["tail_yaw"]), (N, g["tail_yaw"])],
        "legL": [(0, h["legL"]), (5, -44), (I, g["legL"]), (N, g["legL"])],
        "legR": [(0, h["legR"]), (5, -30), (I, g["legR"]), (N, g["legR"])],
        "footL": [(0, h["footL"]), (I, g["footL"]), (N, g["footL"])],
        "footR": [(0, h["footR"]), (I, g["footR"]), (N, g["footR"])],
        "armL": [(0, h["armL"]), (5, -46), (I, g["armL"]), (N, g["armL"])],
        "armR": [(0, h["armR"]), (5, -34), (I, g["armR"]), (N, g["armR"])],
    }
    return keyed(t, h, f)


class Samples:
    """Amostra da malha por osso dominante, para saber onde cada parte fica numa pose (rigida pelo osso dominante)."""
    def __init__(self, rig, ob):
        W = ob.matrix_world
        self.rig = rig
        self.local = {n: [] for n in rig.names}
        for i, v in enumerate(ob.data.vertices):
            if i % 3 == 0:
                n = DOMINANT[i]
                self.local[n].append(rig.rest[n].inverted() @ (W @ v.co))

    def low(self, M, roots):
        z = 9.0
        for r in roots:
            for n in self.rig.tree(r):
                m = M[n]
                for q in self.local[n]:
                    z = min(z, (m @ q).z)
        return z


def settle(rig, samples):
    """A pose final da morte: de brucos no chao, cada parte baixada ate encostar (z = 0 do modelo)."""
    floor = 0.012
    g = dict(params_idle(0), pitch=90.0, roll=0.0, yaw=14.0, dy=0.50, dz=0.0, neck=10.0, head=0.0, head_yaw=0.0, head_roll=24.0, jaw=-10.0,
             tail=(16.0, 14.0, 10.0, 6.0, 4.0, 2.0), tail_yaw=(5.0, 7.0, 9.0, 10.0, 8.0, 6.0), flapL=0.0, flapR=0.0, tipL=0.0, tipR=0.0,
             sweepL=24.0, sweepR=10.0, legL=2.0, legR=10.0, footL=10.0, footR=24.0, armL=-40.0, armR=-24.0)
    torso = ("Hips", "Chest")
    def low_of(names):
        M = pose_of(rig, g)
        z = 9.0
        for n in names:
            for q in samples.local[n]:
                z = min(z, (M[n] @ q).z)
        return z
    g["dz"] = 0.0
    g["dz"] = floor - low_of(torso)
    def drop(param, index, roots, step, limit):
        """Mexe o parametro, passo a passo, ate a parte encostar no chao: sobe se passou do chao, desce se ficou no ar."""
        def get():
            return g[param][index] if index is not None else g[param]
        def put(v):
            if index is None:
                g[param] = v
            else:
                t = list(g[param]); t[index] = v; g[param] = tuple(t)
        def low_at(v):
            put(v)
            return samples.low(pose_of(rig, g), roots)
        start = get()
        v, z = start, low_at(start)
        for _ in range(int(limit / step)):
            za, zb = low_at(v + step), low_at(v - step)
            if z < floor:                                   # passou do chao: vai para o lado que levanta
                nv, nz = (v + step, za) if za > zb else (v - step, zb)
                if nz <= z:
                    break
                v, z = nv, nz
            else:                                           # no ar: vai para o lado que baixa, sem passar do chao
                nv, nz = (v + step, za) if za < zb else (v - step, zb)
                if nz < floor or nz >= z or abs(nv - start) > limit:
                    break
                v, z = nv, nz
        put(v)
    for side in "LR":
        drop("leg" + side, None, ["Leg" + side], 2.0, 40)
        drop("foot" + side, None, ["Foot" + side], 2.0, 40)
        drop("arm" + side, None, ["Arm" + side], 2.0, 40)
    for i in range(6):
        drop("tail", i, ["Tail%d" % (i + 1)], 1.0, 50)
    for i in range(1, 6):                                   # segunda passada: o meio da cauda desce ate deitar
        drop("tail", i, ["Tail%d" % (i + 1)], 1.0, 30)
    drop("neck", None, ["Neck"], 1.0, 60)
    drop("head", None, ["Head"], 1.0, 50)
    for side in "LR":
        drop("flap" + side, None, ["Wing%s1" % side], 1.0, 70)
        drop("tip" + side, None, ["Wing%s2" % side], 1.0, 40)
    LYING.clear(); LYING.update(g)
    out("pose caida: tronco a %.3f m; pescoco %.0f, cabeca %.0f, asas %.0f/%.0f (ponta %.0f/%.0f), pernas %.0f/%.0f, bracos %.0f/%.0f, cauda %s" % (
        g["dz"], g["neck"], g["head"], g["flapL"], g["flapR"], g["tipL"], g["tipR"], g["legL"], g["legR"], g["armL"], g["armR"],
        ", ".join("%.0f" % v for v in g["tail"])))


# ----------------------------------------------------------------------------------------------- gravar, medir, fotos

def bake(arm, rig, name, frames, fn):
    act = bpy.data.actions.new(name)
    use_action(arm, act)
    prev = {}
    for pb in arm.pose.bones:
        pb.rotation_mode = "QUATERNION"
    for f in range(frames + 1):
        M = pose_of(rig, fn(f))
        for n in rig.names:
            pb = arm.pose.bones[n]
            loc, q, _ = rig.basis(M, n).decompose()
            if n in prev and prev[n].dot(q) < 0:
                q.negate()
            prev[n] = q.copy()
            pb.rotation_quaternion = q
            pb.location = loc
            pb.keyframe_insert("rotation_quaternion", frame=f)
            pb.keyframe_insert("location", frame=f)
    out("%s: %d quadros (%.3f s)" % (name, frames, frames / float(FPS)))
    return act


def bone_point(arm, rig, name, tip=True):
    pb = arm.pose.bones[name]
    return rig.A @ (pb.tail if tip else pb.head)


def measure(sc, arm, ob, rig, acts):
    for name, frames in (("Idle", IDLE_FRAMES), ("Walk", WALK_FRAMES), ("Attack", ATTACK_FRAMES), ("Death", DEATH_FRAMES)):
        use_action(arm, acts[name])
        sc.frame_set(0)
        a = {pb.name: pb.matrix.copy() for pb in arm.pose.bones}
        sc.frame_set(frames)
        gap = max(max(abs(pb.matrix[i][j] - a[pb.name][i][j]) for i in range(3) for j in range(4)) for pb in arm.pose.bones)
        tipz, lows, head, tailx = [], [], [], []
        for f in range(frames + 1):
            pts = mesh_points(ob, sc, f)
            lows.append(min(p.z for p in pts))
            tipz.append(bone_point(arm, rig, "WingL2").z - bone_point(arm, rig, "WingL1", False).z)
            head.append(bone_point(arm, rig, "Head"))
            tailx.append(bone_point(arm, rig, "Tail6").x)
        ups = sum(1 for i in range(frames) if tipz[i] >= tipz[i - 1 if i else frames - 1] and tipz[i] > tipz[i + 1])
        out("%s: ultimo quadro contra o primeiro %.5f (%s); ponta da asa sobe e desce %.3f m (%d batidas); ponto mais baixo da malha %.3f m (no modelo; no jogo ele voa 1,1 m acima); ponta da cauda balanca %.3f m" % (
            name, gap, "laco fecha" if name in ("Idle", "Walk") else "volta a pairar" if name == "Attack" else "fica caido",
            max(tipz) - min(tipz), ups, min(lows), max(tailx) - min(tailx)))
        if name == "Attack":
            y0 = -head[0].y
            far = max(range(frames + 1), key=lambda i: -head[i].y)
            out("Attack: focinho avanca %.3f m (maximo no quadro %d = %.3f s) e desce %.3f m; no quadro do golpe (%d = %.3f s) ja avancou %.3f m" % (
                -head[far].y - y0, far, far / float(FPS), head[0].z - min(h.z for h in head), STRIKE_FRAME, STRIKE_FRAME / float(FPS), -head[STRIKE_FRAME].y - y0))
            hold = [head[i] for i in range(STRIKE_FRAME, STRIKE_FRAME + 9)]
            out("Attack: pose segura do quadro %d ao %d (%.3f s): o focinho mexe %.3f m nesse trecho; boca fecha no quadro %d" % (
                STRIKE_FRAME, STRIKE_FRAME + 8, 8 / float(FPS), max((a - b).length for a in hold for b in hold), STRIKE_FRAME))
        if name == "Death":
            out("Death: ponto mais baixo da malha por quadro: " + " ".join("%d:%.2f" % (i, z) for i, z in enumerate(lows) if i % 3 == 0 or i == frames))
            out("Death: do quadro %d (batida no chao) ao fim o ponto mais baixo fica entre %.3f e %.3f m" % (IMPACT_FRAME, min(lows[IMPACT_FRAME:]), max(lows[IMPACT_FRAME:])))
            sc.frame_set(frames)
            pts = mesh_points(ob, sc, frames)
            out("Death: caido ocupa %.2f m de largura (asas), %.2f m de comprimento e %.2f m de altura" % (
                max(p.x for p in pts) - min(p.x for p in pts), max(p.y for p in pts) - min(p.y for p in pts), max(p.z for p in pts)))
    use_action(arm, acts["Idle"])
    pts = mesh_points(ob, sc, 0)
    out("pairando (Idle quadro 0): malha de %s a %s" % (r3([min(p[i] for p in pts) for i in range(3)]), r3([max(p[i] for p in pts) for i in range(3)])))


GAME = Vector((4.6, -4.6, 7.5))      # direcao da camera do jogo (Game.CameraOffset menos 1 m de altura), no mundo do Blender


def photos(sc, cam, arm, acts, shots):
    c = Vector((0, -0.05, 0.75))
    views = (("jogo", GAME * 0.62, 26), ("lado", Vector((5.4, 0.0, 0.3)), 26), ("frente", Vector((0.6, -5.4, 0.9)), 26))
    plan = (("Idle", (0, 4, 8, 11, 15, 30)), ("Walk", (0, 3, 6, 9, 12, 18)), ("Attack", (0, 5, 8, 11, 15, 24)), ("Death", (0, 5, 11, 18, 22, 39)))
    for name, frames in plan:
        use_action(arm, acts[name])
        for f in frames:
            sc.frame_set(f)
            for vname, pos, fov in views:
                shoot(sc, cam, os.path.join(shots, "dragao_%s_%02d_%s.jpg" % (name, f, vname)), c + pos, c, fov=fov)


def study(sc, arm, ob, rig, shots):
    """Fotos de teste dos pesos: cada parte dobrada sozinha."""
    cam, extra = setup_render(sc, (560, 560))
    tests = {
        "descanso": [],
        "pescoco": [("Neck", X, 35), ("Head", X, 25)],
        "boca": [("Jaw", X, 28)],
        "boca_fechada": [("Jaw", X, -22)],
        "cauda": [("Tail1", X, 25), ("Tail2", X, 25), ("Tail3", X, 25), ("Tail4", Z, 25), ("Tail5", Z, 25), ("Tail6", Z, 25)],
        "asas_cima": [("WingL1", Y, -45), ("WingR1", Y, 45)],
        "asas_baixo": [("WingL1", Y, 45), ("WingR1", Y, -45)],
        "asas_frente": [("WingL1", Z, -45), ("WingR1", Z, 45), ("WingL2", Z, -25), ("WingR2", Z, 25)],
        "pernas": [("LegL", X, 45), ("LegR", X, -40), ("FootL", X, 30), ("ArmL", X, 40), ("ArmR", X, -40)],
        "asas_tras": [("WingL1", Z, 45), ("WingR1", Z, -45), ("WingL2", Z, 25), ("WingR2", Z, -25)],
    }
    use_action(arm, None)
    for name, turns in tests.items():
        M = rig.pose()
        for n, ax, deg in turns:
            rig.turn(M, n, ax, deg)
        for n in rig.names:
            arm.pose.bones[n].matrix_basis = rig.basis(M, n)
        bpy.context.view_layer.update()
        c = Vector((0, -0.1, 0.75))
        for vname, pos in (("frente", Vector((1.6, -4.6, 1.3))), ("lado", Vector((5.0, 0.2, 0.9))), ("tras", Vector((-2.0, 4.4, 2.2)))):
            shoot(sc, cam, os.path.join(shots, "dragao_teste_%s_%s.jpg" % (name, vname)), pos, c, fov=26)
    return extra


def main():
    src, dst, shots = ARGS[1], ARGS[2], ARGS[3]
    sc, arm, ob = load(src)
    for a in list(bpy.data.actions):
        out("clipe antigo descartado: %s (quadros %d a %d)" % (a.name, a.frame_range[0], a.frame_range[1]))
        bpy.data.actions.remove(a)
    rebuild(sc, arm, ob)
    rig = Rig(arm)
    if "--estudo" in ARGS:
        study(sc, arm, ob, rig, shots)
        return
    settle(rig, Samples(rig, ob))
    acts = {}
    for name, frames, fn in (("Idle", IDLE_FRAMES, params_idle), ("Walk", WALK_FRAMES, params_walk), ("Attack", ATTACK_FRAMES, params_attack), ("Death", DEATH_FRAMES, params_death)):
        acts[name] = bake(arm, rig, name, frames, fn)
    measure(sc, arm, ob, rig, acts)
    cam, extra = setup_render(sc, (460, 460))
    if "--sem-fotos" not in ARGS:
        photos(sc, cam, arm, acts, shots)
    use_action(arm, acts["Idle"])
    export(arm, dst, [acts[n] for n in ("Idle", "Walk", "Attack", "Death")], extra)
    a, b = glb_summary(src), glb_summary(dst)
    out("textura: %s -> %s: %s" % (a[0], b[0], "igual" if a[0] == b[0] else "MUDOU: devolva a imagem original antes de usar"))
    out("clipes no arquivo: %s; ossos na pele: %s" % (b[1], b[2]))
    out("NUMEROS PARA O CLIENTE: golpe do Attack em %.3f s; na morte o corpo bate no chao em %.3f s e a pose final encosta em z = 0 do modelo" % (
        STRIKE_FRAME / float(FPS), IMPACT_FRAME / float(FPS)))


run(main)
