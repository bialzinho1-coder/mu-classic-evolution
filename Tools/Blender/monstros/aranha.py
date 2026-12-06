# -*- coding: utf-8 -*-
"""Aranha (Spider): refaz Idle, Walk, Attack e Death no esqueleto de 70 ossos que veio da Tripo (rodada 167).

    powershell -ExecutionPolicy Bypass -File rodar.ps1 aranha.py <spider_original.glb> <saida.glb> <pasta de fotos> [--sem-fotos]

Parte sempre do modelo original (Tools/Blender/monstros/originais/spider.glb, md5 ff4c3cde46886af422405752f00cfb38),
nunca do .glb ja regravado. Roda num Blender a parte, sem janela.

O que havia: um unico clipe "Walk" de 2,6 s da Tripo (o "parado" do jogo era esse andar a 15% da velocidade; o
ataque e a morte eram um empurrao e um tombo feitos por codigo). O que este script grava:

  Idle   2,0 s  lacao. Os oito pes presos no chao; o corpo respira, o abdome pulsa, os palpos mexem e as duas
                pernas da frente batem no chao uma vez cada.
  Walk   20 quadros (0,667 s) lacao. Passo alternado de quatro em quatro (E1 D2 E3 D4 / D1 E2 D3 E4). O osso Root
                avanca 0,833 m no clipe, em linha reta: o cliente tira esse avanco (Monster.WalkInPlace) e usa a
                velocidade (1,25 m/s) para acertar o ritmo das pernas com a velocidade real. Pe de apoio parado no mundo.
  Attack 1,0 s  recua e ergue as duas pernas da frente (0 a 0,23 s), da o bote (0,23 a 0,333 s), SEGURA a pose
                (0,333 a 0,60 s) e volta. O golpe acerta em STRIKE_FRAME / 30 s: e o numero que o cliente usa.
  Death  1,3 s  leva o tranco, cai de barriga, tomba de lado e encolhe as pernas (com um ultimo espasmo).

As pernas sao resolvidas por IK de dois segmentos (coxa e resto da perna) sobre a pose de descanso, quadro a quadro,
e gravadas como rotacao de osso (sem restricoes no arquivo). No mundo do Blender: frente = -Y, cima = +Z.
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from comum import *
import numpy as np

# pernas de andar, da frente para tras; E = +X (esquerda do bicho), D = -X
LEGS = {
    "E1": ["bone_3", "bone_4", "bone_5", "bone_6", "bone_7"],
    "E2": ["bone_8", "bone_9", "bone_10", "bone_11", "bone_12"],
    "E3": ["tripo::1_Left_Limb_2", "tripo::1_Left_Limb_3", "tripo::1_Left_Limb_4", "tripo::1_Left_Limb_5", "tripo::1_Left_Limb_6"],
    "E4": ["bone_18", "bone_19", "bone_20", "bone_21", "bone_22"],
    "D1": ["bone_42", "bone_43", "bone_44", "bone_45", "bone_46"],
    "D2": ["bone_37", "bone_38", "bone_39", "bone_40", "bone_41"],
    "D3": ["bone_32", "bone_33", "bone_34", "bone_35", "bone_36"],
    "D4": ["bone_27", "bone_28", "bone_29", "bone_30", "bone_31"],
}
ROOT = "tripo::Root"
ABDOMEN = "tripo::Spine_0"
PALPS = {"E": "bone_55", "D": "bone_47"}          # palpos (4 ossos cada)
FANGS = {"E": "bone_53", "D": "bone_51"}          # queliceras (2 ossos cada)
# o par de pernas erguidas la atras: a da direita tem duas cadeias que dividem os mesmos vertices
REAR = {"E": ["bone_63"], "D": ["tripo::0_Left_Limb_0", "bone_23"]}
BODY_BONES = ("tripo::1_Left_Limb_0", "tripo::Spine_0", "tripo::Spine_1", "tripo::Spine_2")

GROUND = 0.012                     # altura do ponto de apoio do pe (m)
WALK_FRAMES, WALK_SPEED = 20, 1.25  # quadros do ciclo e velocidade do clipe (m/s no mundo)
DUTY = 0.56                        # fracao do ciclo com o pe no chao
STEP_HEIGHT = 0.13
IDLE_FRAMES, ATTACK_FRAMES, DEATH_FRAMES = 60, 30, 39
STRIKE_FRAME = 10                  # quadro em que o bote acerta (0,333 s)
X, Y, Z = Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1))
FWD = Vector((0, -1, 0))


def T(v): return Matrix.Translation(Vector(v))
def R(axis, deg): return Matrix.Rotation(math.radians(deg), 4, axis)
def about(p, m): return T(p) @ m @ T(-Vector(p))
def smooth(u):
    u = min(1.0, max(0.0, u))
    return u * u * (3 - 2 * u)
def span(f, a, b): return smooth((f - a) / float(b - a))
def lerp(a, b, u): return a + (b - a) * u


class Rig:
    def __init__(self, arm, ob):
        self.arm, self.A = arm, arm.matrix_world.copy()
        self.Ai = self.A.inverted()
        self.restA = {b.name: b.matrix_local.copy() for b in arm.data.bones}
        self.parent = {b.name: (b.parent.name if b.parent else None) for b in arm.data.bones}
        self.names = [b.name for b in arm.data.bones]          # ja vem em ordem de hierarquia
        self.kids = {n: [] for n in self.names}
        for n in self.names:
            if self.parent[n]:
                self.kids[self.parent[n]].append(n)
        self.rest = {n: self.A @ self.restA[n] for n in self.names}
        self._tree = {}
        # ponto de apoio de cada pe: o vertice mais baixo entre os dominados pelo ultimo osso da perna
        W = ob.matrix_world
        gname = {g.index: g.name for g in ob.vertex_groups}
        dom, self.owner = {}, []
        for v in ob.data.vertices:
            g = max(v.groups, key=lambda x: x.weight) if v.groups else None
            self.owner.append(gname[g.group] if g else "-")
            if g:
                dom.setdefault(gname[g.group], []).append(W @ v.co)
        self.dom = dom
        self.foot_local, self.home = {}, {}
        for leg, bones in LEGS.items():
            p = min(dom[bones[-1]], key=lambda q: q.z)
            self.foot_local[leg] = self.rest[bones[-1]].inverted() @ p
            self.home[leg] = Vector((p.x, p.y, GROUND))
        self.belly = min(q.z for n in BODY_BONES for q in dom.get(n, []))
        # amostra da malha dos palpos e das queliceras (caido, o corpo encosta no chao e eles tem de dobrar para a frente)
        self.mouth_local = {}
        for root in list(PALPS.values()) + list(FANGS.values()):
            inv = self.rest[root].inverted()
            pts = [q for n in self.tree(root) for q in dom.get(n, [])]
            self.mouth_local[root] = [inv @ q for q in pts[::5]]
        # amostra da malha das duas pernas erguidas de tras (para elas nao atravessarem o chao quando caem)
        self.rear_local = {}
        for side, roots in REAR.items():
            names = set(x for r in roots for x in self.tree(r))
            inv = self.rest[roots[0]].inverted()
            pts = [q for n in names for q in dom.get(n, [])]
            self.rear_local[side] = [inv @ q for q in pts[::6]]
        self.center = Vector((0.0, -0.05, 0.50))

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

    def turn(self, M, n, axis, deg, pivot=None):
        p = M[n].translation.copy() if pivot is None else Vector(pivot)
        self.move(M, n, about(p, R(axis, deg)))

    def foot(self, M, leg): return M[LEGS[leg][-1]] @ self.foot_local[leg]

    def ik(self, M, leg, G, knee_up=0.0):
        """Leva o pe ate G: gira a perna no quadril (em torno de Z), dobra no joelho e aponta. Devolve o que faltou (m)."""
        b = LEGS[leg]
        G = Vector(G)
        H = M[b[0]].translation.copy()
        t = self.foot(M, leg)
        a, g = (t - H), (G - H)
        if a.xy.length > 1e-4 and g.xy.length > 1e-4:
            self.turn(M, b[0], Z, math.degrees(math.atan2(g.y, g.x) - math.atan2(a.y, a.x)))
        K = M[b[1]].translation.copy()
        t = self.foot(M, leg)
        l1, l2 = (K - H).length, (t - K).length
        d = min(max((G - H).length, abs(l1 - l2) + 1e-3), l1 + l2 - 1e-3)
        want = math.acos(max(-1.0, min(1.0, (l1 * l1 + l2 * l2 - d * d) / (2 * l1 * l2))))
        have = (H - K).angle(t - K)
        n = (H - K).cross(t - K)
        if n.length > 1e-6:
            n.normalize()
            self.move(M, b[1], about(K, Matrix.Rotation(want - have, 4, n)))
        t = self.foot(M, leg)
        q = (t - H).rotation_difference(G - H)
        self.move(M, b[0], about(H, q.to_matrix().to_4x4()))
        if knee_up > 0:
            # gira a perna em torno da linha quadril-pe ate o joelho ficar o mais alto possivel (encolhida, ela podia virar para baixo)
            t = self.foot(M, leg)
            axis = (t - H)
            if axis.length > 1e-4:
                axis.normalize()
                k = M[b[1]].translation - H
                kp, zp = k - axis * k.dot(axis), Z - axis * Z.dot(axis)
                if kp.length > 1e-4 and zp.length > 1e-4:
                    ang = math.atan2(axis.dot(kp.cross(zp)), kp.dot(zp))
                    self.move(M, b[0], about(H, Matrix.Rotation(ang * min(1.0, knee_up), 4, axis)))
        return (self.foot(M, leg) - G).length

    def curl(self, M, leg, degs):
        """Dobra a perna para dentro, junta por junta (graus em cada uma, da coxa para a ponta)."""
        b = LEGS[leg]
        for i, deg in enumerate(degs):
            if abs(deg) < 1e-4:
                continue
            H = M[b[0]].translation
            t = self.foot(M, leg)
            side = Z.cross(Vector((t.x - H.x, t.y - H.y, 0)).normalized())   # eixo que desce a ponta e traz para dentro
            self.turn(M, b[i], side, deg)

    def clear(self, M, leg, floor):
        """Levanta a perna no quadril ate nenhuma junta ficar abaixo de floor (a perna encolhida vira um gancho)."""
        b = LEGS[leg]
        for _ in range(8):
            H = M[b[0]].translation.copy()
            pts = [M[n].translation for n in b[1:]] + [self.foot(M, leg)]
            low = min(pts, key=lambda q: q.z)
            if low.z >= floor:
                return
            flat = Vector((low.x - H.x, low.y - H.y, 0))
            if flat.length < 0.03:
                return
            side = Z.cross(flat.normalized())
            self.turn(M, b[0], side, -math.degrees(math.asin(min(1.0, (floor - low.z) / flat.length))) - 0.5)

    def basis(self, M, n):
        P = self.Ai @ M[n]
        p = self.parent[n]
        if p is None:
            return self.restA[n].inverted() @ P
        return (self.restA[p].inverted() @ self.restA[n]).inverted() @ ((self.Ai @ M[p]).inverted() @ P)


# ----------------------------------------------------------------------------------------------- poses

def body(rig, M, dx=0.0, fwd=0.0, up=0.0, nose_up=0.0, yaw=0.0, roll=0.0):
    """Move o corpo inteiro: fwd para a frente (m), up, nariz para cima (graus), giro e rolagem."""
    c = rig.center
    D = T(Vector((dx, 0, up)) + FWD * fwd) @ about(c, R(Z, yaw) @ R(Y, roll) @ R(X, -nose_up))
    rig.move(M, ROOT, D)
    return D


def extras(rig, M, abdomen=0.0, palp_e=0.0, palp_d=0.0, fangs=0.0, rear=0.0, rear_spread=0.0, rear_floor=None, mouth_floor=None):
    """Abdome para cima (graus), palpos para a frente, queliceras abrindo, pernas de tras erguidas subindo."""
    Dr = rig.Droot.to_3x3()
    ax = (Dr @ X).normalized()
    if abdomen:
        rig.turn(M, ABDOMEN, ax, abdomen)
    for side, deg in (("E", palp_e), ("D", palp_d)):
        if deg:
            rig.turn(M, PALPS[side], ax, deg)
    if fangs:
        for side, s in (("E", 1), ("D", -1)):
            rig.turn(M, FANGS[side], (Dr @ Y).normalized(), fangs * s)
            rig.turn(M, FANGS[side], ax, fangs * 0.6)
    if mouth_floor is not None:
        for root, pts in rig.mouth_local.items():
            for _ in range(45):
                if min((M[root] @ q).z for q in pts) >= mouth_floor:
                    break
                rig.turn(M, root, ax, -2.0)
    for side, s in (("E", 1), ("D", -1)):
        piv = M[REAR[side][0]].translation.copy()
        deg = rear
        if rear_floor is not None and rear < 0:
            # a ponta da perna (o ultimo osso da cadeia) nao pode passar do chao: limita o quanto ela desce
            pts = [M[REAR[side][0]] @ q for q in rig.rear_local[side]]
            k = 0
            while k < -rear:
                D = about(piv, R(ax, -(k + 1)))
                if min((D @ q).z for q in pts) < rear_floor:
                    break
                k += 1
            deg = max(rear, -float(k))
        for n in REAR[side]:
            if deg:
                rig.turn(M, n, ax, deg, pivot=piv)
            if rear_spread:
                rig.turn(M, n, (Dr @ Z).normalized(), rear_spread * s, pivot=piv)


def pose_idle(rig, f):
    u = f / float(IDLE_FRAMES)
    w = 2 * math.pi * u
    M = rig.pose()
    rig.Droot = body(rig, M, up=-0.012 + 0.014 * math.sin(w), nose_up=0.9 * math.sin(w + 0.6), roll=0.5 * math.sin(w * 2))
    extras(rig, M, abdomen=2.4 * math.sin(w * 2 + 0.4), palp_e=7 * math.sin(w * 3), palp_d=7 * math.sin(w * 3 + 2.1),
           fangs=2.5 + 2.5 * math.sin(w * 2), rear=2.5 * math.sin(w + 1.0), rear_spread=1.5 * math.sin(w * 2))
    miss = 0.0
    for leg in LEGS:
        g = rig.home[leg].copy()
        for name, a, b in (("E1", 0.18, 0.40), ("D1", 0.62, 0.84)):      # cada perna da frente bate no chao uma vez
            if leg == name and a < u < b:
                k = (u - a) / (b - a)
                g = g + Z * 0.085 * math.sin(math.pi * k) ** 2 + FWD * 0.03 * math.sin(math.pi * k)
        miss = max(miss, rig.ik(M, leg, g))
    return M, miss


PHASE = {"E1": 0.00, "D2": 0.04, "E3": 0.08, "D4": 0.12, "D1": 0.50, "E2": 0.54, "D3": 0.58, "E4": 0.62}


def walk_foot(rig, leg, u):
    """Posicao do pe no mundo no instante u do ciclo (0..1), com o corpo andando a WALK_SPEED. Devolve (ponto, apoiado)."""
    period = WALK_FRAMES / float(FPS)
    stride = WALK_SPEED * period                     # o que o corpo anda num ciclo
    p = (u + PHASE[leg]) % 1.0
    # o pe toca o chao em p = 0, com o corpo em (u - p) do ciclo, meio passo de apoio a frente da posicao de descanso
    touch = rig.home[leg] + FWD * (stride * (u - p) + stride * DUTY * 0.5)
    if p < DUTY:
        return touch, True
    k = (p - DUTY) / (1.0 - DUTY)
    return touch + FWD * stride * smooth(k) + Z * STEP_HEIGHT * math.sin(math.pi * k) ** 1.5, False


def pose_walk(rig, f, sub=0.0):
    u = (f + sub) / float(WALK_FRAMES)
    w = 2 * math.pi * u
    stride = WALK_SPEED * WALK_FRAMES / float(FPS)
    M = rig.pose()
    rig.Droot = body(rig, M, fwd=stride * u, up=-0.02 + 0.010 * math.cos(w * 2), nose_up=-2.0 + 0.8 * math.sin(w * 2 + 0.5),
                     yaw=1.8 * math.sin(w), roll=1.6 * math.sin(w + 1.2))
    extras(rig, M, abdomen=2.5 * math.sin(w * 2 + 1.0), palp_e=5 * math.sin(w * 2), palp_d=5 * math.sin(w * 2 + math.pi),
           fangs=2.0, rear=3 * math.sin(w * 2), rear_spread=2 * math.sin(w))
    miss = 0.0
    for leg in LEGS:
        g, _ = walk_foot(rig, leg, u)
        miss = max(miss, rig.ik(M, leg, g))
    return M, miss


def key(table, f):
    """Valor de uma tabela [(quadro, valor)] no quadro f, com entrada e saida suaves entre as chaves."""
    if f <= table[0][0]:
        return table[0][1]
    for (fa, va), (fb, vb) in zip(table, table[1:]):
        if f <= fb:
            return lerp(va, vb, span(f, fa, fb))
    return table[-1][1]


def pose_attack(rig, f):
    S = STRIKE_FRAME
    back = key([(0, 0), (S - 3, -0.12), (S, 0.28), (S + 2, 0.31), (S + 8, 0.29), (ATTACK_FRAMES, 0)], f)
    up = key([(0, -0.012), (S - 3, 0.07), (S, -0.065), (S + 8, -0.06), (ATTACK_FRAMES, -0.012)], f)
    nose = key([(0, 0), (S - 3, 15), (S, -9), (S + 8, -8), (ATTACK_FRAMES, 0)], f)
    lift = key([(0, 0), (S - 3, 1), (S, 0), (ATTACK_FRAMES, 0)], f)          # pernas da frente no alto
    reach = key([(0, 0), (S - 3, 0.02), (S, 0.27), (S + 8, 0.26), (ATTACK_FRAMES, 0)], f)
    bite = key([(0, 2.5), (S - 3, 20), (S, -6), (S + 8, -5), (ATTACK_FRAMES, 2.5)], f)
    palp = key([(0, 0), (S - 3, 28), (S, -14), (S + 8, -12), (ATTACK_FRAMES, 0)], f)
    M = rig.pose()
    rig.Droot = body(rig, M, fwd=back, up=up, nose_up=nose)
    extras(rig, M, abdomen=key([(0, 0), (S - 3, -7), (S, 9), (S + 8, 7), (ATTACK_FRAMES, 0)], f), palp_e=palp, palp_d=palp, fangs=bite,
           rear=key([(0, 0), (S - 3, 8), (S, -6), (ATTACK_FRAMES, 0)], f))
    miss = 0.0
    for leg in LEGS:
        g = rig.home[leg].copy()
        if leg in ("E1", "D1"):
            side = 1 if leg == "E1" else -1
            g = g + FWD * reach + Z * 0.50 * lift + X * side * 0.10 * lift + FWD * 0.05 * lift
            if f >= S and f < S + 9:
                g.z = GROUND
        elif leg in ("E2", "D2"):
            g = g + Z * 0.0
        miss = max(miss, rig.ik(M, leg, g))
    return M, miss


def pose_death(rig, f):
    drop = rig.belly - 0.03
    up = key([(0, -0.012), (4, 0.11), (12, -drop), (15, -drop + 0.035), (18, -drop), (DEATH_FRAMES, -drop)], f)
    back = key([(0, 0), (4, -0.10), (14, -0.16), (DEATH_FRAMES, -0.16)], f)
    nose = key([(0, 0), (4, 13), (12, -3), (DEATH_FRAMES, 0)], f)
    roll = key([(0, 0), (4, -3), (12, 4), (26, 10), (DEATH_FRAMES, 11)], f)
    yaw = key([(0, 0), (12, 6), (DEATH_FRAMES, 11)], f)
    M = rig.pose()
    rig.Droot = body(rig, M, fwd=back, up=up, nose_up=nose, roll=roll, yaw=yaw)
    slack = key([(0, 0), (4, 0), (14, 1), (DEATH_FRAMES, 1)], f)
    extras(rig, M, abdomen=-20 * slack + 4 * key([(0, 0), (4, 1), (9, 0)], f), palp_e=-18 * slack, palp_d=-24 * slack,
           fangs=-6 * slack + 14 * key([(0, 0), (4, 1), (10, 0)], f),
           rear=key([(0, 0), (4, 12), (16, -60), (20, -52), (24, -60), (DEATH_FRAMES, -60)], f),
           rear_spread=key([(0, 0), (4, 6), (20, -10), (DEATH_FRAMES, -10)], f), rear_floor=0.05, mouth_floor=0.02)
    miss = 0.0
    order = ["E1", "D1", "E2", "D2", "E3", "D3", "E4", "D4"]
    for i, leg in enumerate(order):
        d = (i // 2) * 1.2 + (i % 2) * 0.6            # cada perna encolhe um pouco depois da outra
        c = key([(0, 0), (5 + d, 0), (19 + d, 1.0), (25 + d, 0.84), (30 + d, 1.0), (DEATH_FRAMES, 1.0)], f)
        splay = key([(0, 0), (4, 1), (9, 0)], f)      # no tranco as pernas se abrem
        rig.curl(M, leg, [0, 0, 40 * c, 46 * c, 34 * c])
        H = M[LEGS[leg][0]].translation
        out_dir = Vector((rig.home[leg].x - H.x, rig.home[leg].y - H.y, 0)).normalized()
        tuck = Vector((H.x, H.y, 0)) + out_dir * 0.27 + Z * (GROUND + 0.16)
        g = rig.home[leg].lerp(tuck, c) + out_dir * 0.07 * splay + Z * 0.05 * splay
        rig.ik(M, leg, g, knee_up=smooth(c * 3))       # encolhida, a perna nao precisa mais alcancar o alvo
        rig.clear(M, leg, 0.035)
    return M, miss


# ----------------------------------------------------------------------------------------------- gravar e medir

def bake(arm, rig, name, frames, pose_fn):
    act = bpy.data.actions.new(name)
    use_action(arm, act)
    prev, worst, poses = {}, 0.0, []
    for pb in arm.pose.bones:
        pb.rotation_mode = "QUATERNION"
    for f in range(frames + 1):
        M, miss = pose_fn(rig, f)
        worst = max(worst, miss)
        poses.append(M)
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
    out("%s: %d quadros (%.3f s); o que faltou para o pe alcancar o alvo, no pior quadro: %.4f m" % (name, frames, frames / float(FPS), worst))
    return act, poses


def feet_now(arm, rig):
    res = {}
    for leg, b in LEGS.items():
        res[leg] = rig.A @ arm.pose.bones[b[-1]].matrix @ (rig.restA[b[-1]].inverted() @ (rig.Ai @ (rig.rest[b[-1]] @ rig.foot_local[leg])))
    return res


def measure(sc, arm, ob, rig, acts):
    stride = WALK_SPEED * WALK_FRAMES / float(FPS)
    # --- Walk: o pe de apoio tem de ficar parado no mundo (o Root leva o corpo para a frente dentro do clipe)
    use_action(arm, acts["Walk"])
    slip = {leg: 0.0 for leg in LEGS}
    lift = {leg: 0.0 for leg in LEGS}
    ground = {leg: 0 for leg in LEGS}
    low = 9.0
    for h in range(WALK_FRAMES * 2 + 1):                 # de meio em meio quadro: mede tambem a interpolacao
        f, sub = h // 2, (h % 2) * 0.5
        sc.frame_set(f, subframe=sub)
        u = (f + sub) / float(WALK_FRAMES)
        feet = feet_now(arm, rig)
        for leg in LEGS:
            g, planted = walk_foot(rig, leg, u)
            p = (u + PHASE[leg]) % 1.0
            if planted and 0.02 < p < DUTY - 0.02:
                slip[leg] = max(slip[leg], (feet[leg] - g).length)
                if sub == 0:
                    ground[leg] += 1
            lift[leg] = max(lift[leg], feet[leg].z)
            low = min(low, feet[leg].z)
    out("Walk: velocidade do clipe %.3f m/s (avanco de %.4f m em %.4f s); passo de apoio %.3f m; pe no chao %.0f%% do ciclo" % (
        WALK_SPEED, stride, WALK_FRAMES / float(FPS), stride * DUTY, DUTY * 100))
    for leg in LEGS:
        out("  perna %s: escorrega no apoio %.4f m (medido de meio em meio quadro); sobe %.3f m no passo; quadros no chao %d de %d" % (
            leg, slip[leg], lift[leg], ground[leg], WALK_FRAMES))
    count = []
    for f in range(WALK_FRAMES):
        u = f / float(WALK_FRAMES)
        count.append(sum(1 for leg in LEGS if walk_foot(rig, leg, u)[1]))
    out("  pes apoiados por quadro: minimo %d, maximo %d" % (min(count), max(count)))
    # --- lacos e chao
    for name, frames in (("Idle", IDLE_FRAMES), ("Walk", WALK_FRAMES), ("Attack", ATTACK_FRAMES), ("Death", DEATH_FRAMES)):
        use_action(arm, acts[name])
        sc.frame_set(0)
        a = {pb.name: pb.matrix.copy() for pb in arm.pose.bones}
        sc.frame_set(frames)
        gap = 0.0
        shift = (rig.Ai.to_3x3() @ (FWD * stride)) if name == "Walk" else Vector((0, 0, 0))
        for pb in arm.pose.bones:
            m = pb.matrix.copy(); m.translation -= shift
            gap = max(gap, max(abs(m[i][j] - a[pb.name][i][j]) for i in range(3) for j in range(4)))
        lows, slide = [], 0.0
        home = None
        who = (9.0, "-", 0)
        for f in range(frames + 1):
            pts = mesh_points(ob, sc, f)
            k = min(range(len(pts)), key=lambda i: pts[i].z)
            lows.append(pts[k].z)
            if pts[k].z < who[0]:
                who = (pts[k].z, rig.owner[k], f)
            if name in ("Idle", "Attack"):
                feet = feet_now(arm, rig)
                if home is None:
                    home = feet
                for leg in LEGS:
                    if leg in ("E1", "D1"):
                        continue
                    slide = max(slide, (feet[leg] - home[leg]).length)
        extra = ""
        if name in ("Idle", "Attack"):
            extra = "; pes de apoio (seis pernas de tras) saem do lugar no maximo %.4f m" % slide
        out("%s: ultimo quadro contra o primeiro %.5f (%s); ponto mais baixo da malha no clipe %.3f m (quadro %d, osso %s)%s" % (
            name, gap, "laco fecha" if name in ("Idle", "Walk") else "volta ao parado" if name == "Attack" else "fica caido", min(lows), who[2], who[1], extra))
    # --- Attack: o instante do golpe
    use_action(arm, acts["Attack"])
    reach = []
    for f in range(ATTACK_FRAMES + 1):
        sc.frame_set(f)
        feet = feet_now(arm, rig)
        head = rig.A @ arm.pose.bones[FANGS["E"]].matrix.translation
        reach.append((f, -head.y, head.z, feet["E1"].z, -feet["E1"].y))
    y0 = reach[0][1]
    far = max(reach, key=lambda r: r[1])
    out("Attack: quelicera avanca %.3f m (maximo no quadro %d = %.3f s); no quadro do golpe (%d = %.3f s) ja avancou %.3f m; perna da frente no alto %.3f m (quadro %d)" % (
        far[1] - y0, far[0], far[0] / float(FPS), STRIKE_FRAME, STRIKE_FRAME / float(FPS), reach[STRIKE_FRAME][1] - y0,
        max(r[3] for r in reach), max(reach, key=lambda r: r[3])[0]))
    hold = [r for r in reach if STRIKE_FRAME <= r[0] <= STRIKE_FRAME + 8]
    out("Attack: pose segura do quadro %d ao %d (%.3f s): a quelicera mexe %.3f m nesse trecho" % (
        STRIKE_FRAME, STRIKE_FRAME + 8, 8 / float(FPS), max(r[1] for r in hold) - min(r[1] for r in hold)))
    # --- Death: quanto encolheu
    use_action(arm, acts["Death"])
    for f in (0, DEATH_FRAMES):
        sc.frame_set(f)
        feet = feet_now(arm, rig)
        c = rig.A @ arm.pose.bones["tripo::1_Left_Limb_0"].matrix.translation
        span_x = max(p.x for p in feet.values()) - min(p.x for p in feet.values())
        span_y = max(p.y for p in feet.values()) - min(p.y for p in feet.values())
        out("Death quadro %d: corpo a %.3f m do chao; pes ocupam %.2f x %.2f m" % (f, c.z, span_x, span_y))


def photos(sc, cam, arm, acts, shots):
    views = (("jogo", Vector((2.3, -2.6, 2.9)), 26), ("lado", Vector((4.2, -0.2, 0.75)), 26), ("cima", Vector((0.0, -0.05, 5.2)), 26))
    plan = (("Idle", (0, 12, 18, 30, 42, 48)), ("Walk", (0, 3, 6, 10, 13, 16)), ("Attack", (0, 4, 7, 10, 14, 22)), ("Death", (0, 4, 10, 16, 24, 39)))
    stride = WALK_SPEED * WALK_FRAMES / float(FPS)
    for name, frames in plan:
        use_action(arm, acts[name])
        for f in frames:
            sc.frame_set(f)
            c = Vector((0, -0.05, 0.45))
            if name == "Walk":
                c = c + FWD * stride * f / float(WALK_FRAMES)       # a camera acompanha, o chao quadriculado fica
            for vname, pos, fov in views:
                shoot(sc, cam, os.path.join(shots, "aranha_%s_%02d_%s.jpg" % (name, f, vname)), c + pos - Vector((0, -0.05, 0.45)), c, fov=fov)


def main():
    src, dst, shots = ARGS[1], ARGS[2], ARGS[3]
    sc, arm, ob = load(src)
    for a in list(bpy.data.actions):
        out("clipe antigo descartado: %s (%.3f s)" % (a.name, (a.frame_range[1] - a.frame_range[0]) / float(FPS)))
        bpy.data.actions.remove(a)
    rig = Rig(arm, ob)
    out("pes em descanso: " + ", ".join("%s %s" % (k, r3(v)) for k, v in rig.home.items()))
    out("barriga a %.3f m do chao" % rig.belly)
    acts = {}
    for name, frames, fn in (("Idle", IDLE_FRAMES, pose_idle), ("Walk", WALK_FRAMES, pose_walk), ("Attack", ATTACK_FRAMES, pose_attack), ("Death", DEATH_FRAMES, pose_death)):
        acts[name], _ = bake(arm, rig, name, frames, lambda r, f, fn=fn: fn(r, f))
    measure(sc, arm, ob, rig, acts)
    cam, extra = setup_render(sc, (460, 460))
    if "--sem-fotos" not in ARGS:
        photos(sc, cam, arm, acts, shots)
    use_action(arm, acts["Idle"])
    export(arm, dst, [acts[n] for n in ("Idle", "Walk", "Attack", "Death")], extra)
    a, b = glb_summary(src), glb_summary(dst)
    out("textura: %s -> %s: %s" % (a[0], b[0], "igual" if a[0] == b[0] else "MUDOU: devolva a imagem original antes de usar"))
    out("clipes no arquivo: %s; ossos na pele: %s" % (b[1], b[2]))
    out("NUMEROS PARA O CLIENTE: golpe do Attack em %.3f s; Walk a %.3f m/s (o cliente mede sozinho pelo avanco do Root)" % (STRIKE_FRAME / float(FPS), WALK_SPEED))
    # o que o conferidor de dentro do jogo (fotos_monstros.gd) precisa para medir o pe no chao com o Godot
    data = {"fps": FPS, "walk_frames": WALK_FRAMES, "walk_speed": WALK_SPEED, "duty": DUTY, "phase": PHASE, "strike": STRIKE_FRAME / float(FPS),
            "legs": {leg: {"bone": LEGS[leg][-1], "local": list(rig.restA[LEGS[leg][-1]].inverted() @ (rig.Ai @ (rig.rest[LEGS[leg][-1]] @ rig.foot_local[leg]))),
                           "home": list(rig.home[leg])} for leg in LEGS}}
    with open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "aranha_medidas.json"), "w", encoding="utf-8") as fh:
        json.dump(data, fh, indent=1)


run(main)
