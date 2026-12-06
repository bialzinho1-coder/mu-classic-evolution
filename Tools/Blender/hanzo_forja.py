# -*- coding: utf-8 -*-
"""Hanzo, o ferreiro: conserta a malha do modelo e cria a animacao de forja "Work" (rodada 167).

    blender -b --factory-startup --python Tools/Blender/hanzo_forja.py -- <log> <hanzo_original.glb> <saida.glb> <pasta de fotos> [bigorna.glb] [opcoes]

    opcoes: --quadro=N (um ou mais: quadros fotografados; sem isso 0, 6 e 66)   --idle (fotografa tambem o Idle)
            --sem-fotos   --estudo (so lista como cada face do martelo bateria e fotografa a pose de descanso)

Roda num Blender a parte, sem janela (nao toca na sessao aberta do Diretor nem em lorencia_and_hero.blend). No Windows o
Blender da loja nao abre pelo .exe: use blender-launcher.exe com Start-Process, como em Tools/Lorencia/reduzir_prop.ps1,
e leia o <log> que este script grava. Parte sempre do modelo original da Tripo (md5 3bff703ca5f6bc3a0c2f263d43cab944,
guardado em C:/tmp/lorencia_tripo/hanzo_forja/hanzo_original.glb), nunca do .glb ja regravado.
O que faz:
  1. Cirurgia. O modelo veio com um TERCEIRO braco: alem dos dois bracos em T, um braco direito parado ao lado do
     corpo, com o punho fechado e o martelo, fundido no ombro e pesado na perna. No Idle ele ficava escondido atras
     do braco animado; em qualquer outro movimento apareceria. O script corta esse braco, tampa o corte, tira a mao
     direita aberta e poe o punho com o martelo (os mesmos da Tripo) na ponta do braco de verdade, preso ao osso
     da mao.
  2. Lamina em brasa: malha simples presa a um osso novo ("Lamina", filho da mao esquerda). No Idle o osso fica
     com escala quase zero (a lamina some); no Work, escala 1. O cliente tambem esconde a malha de quem nao trabalha.
  3. Animacao "Work" (4,0 s, 24 quadros por segundo): tres batidas (quadros 6, 24 e 42 = 0,25 s, 1,00 s e 1,75 s),
     pausa em que ele levanta e vira a peca, e recomeca. As poses sao calculadas aqui (classe Rig): pes presos por IK
     o ciclo inteiro, mao esquerda presa na espiga, braco direito achado para o martelo cair de face na peca.
  4. Mede (folga martelo-lamina, pes, joelhos, punhos, cabeca), fotografa e exporta o .glb com Idle e Work.
A textura nao precisa de conserto: o Blender 5.3 devolve o WebP original byte a byte (o script confere e avisa).
Quem usa os numeros daqui: a tabela Works da classe Npc (Client/Scripts/Game.Economy.cs) e a bigorna em
Client/Assets/Environment/Lorencia/lugares/ferraria.json (feita por Tools/Lorencia/gerar_bigorna.py).
"""
import sys, os, math, json, traceback
import bpy, bmesh
import numpy as np
from mathutils import Vector, Matrix, Quaternion

ARGS = sys.argv[sys.argv.index("--") + 1:]
LOG = ARGS[0]
LINES = []


def out(*a):
    t = " ".join(str(x) for x in a)
    print(t)
    LINES.append(t)


def r3(v):
    return "(%.3f, %.3f, %.3f)" % (v[0], v[1], v[2])


# ----------------------------------------------------------------------------------------------- cirurgia

Z_CUT = 1.315          # altura (m, mundo) do corte do braco parado: acima de 1,32 ele ja esta fundido na axila
X_WRIST = -0.745       # onde acaba o bracal do braco em T e comeca a mao (x do mundo, lado direito = x negativo)


def weights_of(ob, bm):
    dl = bm.verts.layers.deform.verify()
    names = {g.index: g.name.replace("mixamorig:", "") for g in ob.vertex_groups}
    return dl, names


def islands_of(bm):
    seen, comps = set(), []
    for v in bm.verts:
        if v.index in seen:
            continue
        stack, comp = [v], []
        seen.add(v.index)
        while stack:
            u = stack.pop()
            comp.append(u)
            for e in u.link_edges:
                w = e.other_vert(u)
                if w.index not in seen:
                    seen.add(w.index)
                    stack.append(w)
        comps.append(comp)
    comps.sort(key=len, reverse=True)
    return comps


def dominant(comp, dl, names):
    tot = {}
    for v in comp:
        for g, w in v[dl].items():
            tot[names[g]] = tot.get(names[g], 0.0) + w
    s = sum(tot.values()) or 1.0
    return sorted(((w / s, n) for n, w in tot.items()), reverse=True)


def surgery(arm, ob):
    me = ob.data
    W = ob.matrix_world.copy()
    Wi = W.inverted()
    bm = bmesh.new()
    bm.from_mesh(me)
    n0 = len(bm.verts)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bm.verts.ensure_lookup_table(); bm.verts.index_update()
    dl, names = weights_of(ob, bm)
    gid = {n: i for i, n in names.items()}
    out("cirurgia: %d vertices, %d depois de soldar" % (n0, len(bm.verts)))

    comps = islands_of(bm)
    main = comps[0]
    fist = hammer = hand_r = None
    for c in comps[1:]:
        dom = dominant(c, dl, names)
        ps = [W @ v.co for v in c]
        lo = Vector((min(p.x for p in ps), min(p.y for p in ps), min(p.z for p in ps)))
        hi = Vector((max(p.x for p in ps), max(p.y for p in ps), max(p.z for p in ps)))
        if dom[0][1] == "RightUpLeg" and dom[0][0] > 0.99 and lo.x < -0.36 and hi.z < 1.0 and len(c) > 150:
            if hi.y - lo.y > 0.4:
                hammer = c
            else:
                fist = c
        if lo.x < -0.95 and any(n.startswith("RightHand") for _, n in dom[:3]):
            hand_r = c
    assert fist and hammer and hand_r, "nao achei punho, martelo ou mao direita"
    out("ilhas: principal %d, punho parado %d, martelo %d, mao direita aberta %d" % (len(main), len(fist), len(hammer), len(hand_r)))

    # --- medidas do braco parado, antes de cortar: eixo do antebraco parado e centro do pulso
    def border_center(comp):
        pts = [W @ e.verts[k].co for v in comp for e in v.link_edges if len(e.link_faces) == 1 for k in (0, 1)]
        return sum(pts, Vector()) / len(pts) if pts else None
    wrist_s = border_center(fist)
    def slab_center(zc):
        ps = [W @ v.co for v in main if (W @ v.co).x < -0.30 and abs((W @ v.co).z - zc) < 0.02 and (W @ v.co).z < 1.30]
        return Vector(((min(p.x for p in ps) + max(p.x for p in ps)) / 2, (min(p.y for p in ps) + max(p.y for p in ps)) / 2, zc))
    elbow_s = (slab_center(1.12) + slab_center(1.16)) / 2
    fore_s = (wrist_s - elbow_s).normalized()
    out("braco parado: cotovelo %s pulso %s eixo %s" % (r3(elbow_s), r3(wrist_s), r3(fore_s)))

    # --- 1. corta o braco parado na ilha principal
    main_set = set(main)
    region_faces = set()
    for v in main:
        p = W @ v.co
        if -0.62 < p.x < -0.12 and p.z < 1.42:
            region_faces.update(v.link_faces)
    region_faces = [f for f in region_faces if all((-0.66 < (W @ u.co).x < -0.10) for u in f.verts)]
    geom = set(region_faces)
    for f in region_faces:
        geom.update(f.edges); geom.update(f.verts)
    plane_co = Wi @ Vector((0, 0, Z_CUT))
    plane_no = (Wi.to_3x3() @ Vector((0, 0, 1))).normalized()
    bmesh.ops.bisect_plane(bm, geom=list(geom), dist=1e-6, plane_co=plane_co, plane_no=plane_no, clear_inner=False, clear_outer=False)
    bm.verts.ensure_lookup_table(); bm.verts.index_update()
    zc = Z_CUT
    seeds = [v for v in bm.verts if v.is_valid and (W @ v.co).x < -0.34 and 0.98 < (W @ v.co).z < 1.10 and v not in set(fist) and v not in set(hammer)]
    seeds = [v for v in seeds if dominant([v], dl, names)[0][1] in ("RightArm", "RightForeArm", "RightShoulder")]
    assert seeds, "sem semente no braco parado"
    seen = set(seeds)
    stack = list(seeds)
    while stack:
        u = stack.pop()
        for e in u.link_edges:
            w = e.other_vert(u)
            if w in seen:
                continue
            if (W @ w.co).z <= zc + 1e-4:
                seen.add(w)
                stack.append(w)
    ps = [W @ v.co for v in seen]
    out("braco parado: %d vertices, x %.3f..%.3f y %.3f..%.3f z %.3f..%.3f" % (len(seen), min(p.x for p in ps), max(p.x for p in ps), min(p.y for p in ps), max(p.y for p in ps), min(p.z for p in ps), max(p.z for p in ps)))
    assert max(p.x for p in ps) < -0.20 and len(seen) < 900, "o corte vazou para o tronco"
    ring = [v for v in seen if abs((W @ v.co).z - zc) <= 1e-4]
    kill = [v for v in seen if (W @ v.co).z < zc - 1e-4]
    rp = [W @ v.co for v in ring]
    out("anel do corte: %d vertices, x %.3f..%.3f y %.3f..%.3f" % (len(ring), min(p.x for p in rp), max(p.x for p in rp), min(p.y for p in rp), max(p.y for p in rp)))
    bmesh.ops.delete(bm, geom=kill, context="VERTS")
    # tampa: as arestas de borda do anel
    uv = bm.loops.layers.uv.active
    ring = [v for v in ring if v.is_valid]
    edges = [e for v in ring for e in v.link_edges if len(e.link_faces) == 1 and e.other_vert(v) in set(ring)]
    edges = list(set(edges))
    before = set(bm.faces)
    res = bmesh.ops.holes_fill(bm, edges=edges, sides=0)
    cap = [f for f in bm.faces if f not in before]
    # cor da tampa: a pele do lado de fora do braco (o vertice do anel de x mais negativo)
    skin_v = min(ring, key=lambda v: (W @ v.co).x)
    skin_uv = next(l[uv].uv.copy() for l in skin_v.link_loops if l.face not in cap)
    for f in cap:
        f.smooth = True
        for l in f.loops:
            l[uv].uv = skin_uv
    bmesh.ops.triangulate(bm, faces=cap)
    # o corte fica 4 cm abaixo do braco: o anel e encolhido e sobe, para sobrar um calombo pequeno e nao um toco
    cen = sum((W @ v.co for v in ring), Vector()) / len(ring)
    for v in ring:
        p = W @ v.co
        q = cen + (p - cen) * 0.30
        q.z = Z_CUT + 0.022
        v.co = Wi @ q
    out("tampa do corte: %d arestas, %d faces; centro %s" % (len(edges), len(cap), r3(cen)))

    # --- 2. tira a mao direita aberta e o toco do pulso que ficava dentro dela
    hand_r = [v for v in hand_r if v.is_valid]
    bmesh.ops.delete(bm, geom=hand_r, context="VERTS")
    stub = [v for v in bm.verts if v.is_valid and (W @ v.co).x < X_WRIST - 0.005 and v not in set(fist) and v not in set(hammer)]
    if stub:
        sp = [W @ v.co for v in stub]
        out("toco depois do pulso: %d vertices, x %.3f..%.3f, pesos %s" % (len(stub), min(p.x for p in sp), max(p.x for p in sp), dominant(stub, dl, names)[:3]))

    # --- 3. leva o punho e o martelo para a ponta do braco em T e prende no osso da mao
    A = arm.matrix_world
    bone_f = arm.data.bones["mixamorig:RightForeArm"]
    bone_h = arm.data.bones["mixamorig:RightHand"]
    fore_t = ((A @ bone_h.head_local) - (A @ bone_f.head_local)).normalized()
    # centro geometrico do antebraco em T na boca do bracal
    ps = [W @ v.co for v in bm.verts if v.is_valid and abs((W @ v.co).x - (X_WRIST + 0.02)) < 0.02 and (W @ v.co).z > 1.3]
    wrist_t = Vector((X_WRIST, (min(p.y for p in ps) + max(p.y for p in ps)) / 2, (min(p.z for p in ps) + max(p.z for p in ps)) / 2))
    out("braco em T: eixo do antebraco %s, boca do bracal %s (osso da mao em %s)" % (r3(fore_t), r3(wrist_t), r3(A @ bone_h.head_local)))
    R = fore_s.rotation_difference(fore_t).to_matrix()
    tuck = 0.012  # o pulso entra um pouco no bracal
    T = Matrix.Translation(wrist_t - fore_t * tuck) @ R.to_4x4() @ Matrix.Translation(-wrist_s)
    L = Wi @ T @ W
    moved = [v for v in fist if v.is_valid] + [v for v in hammer if v.is_valid]
    hid = gid["RightHand"]
    for v in moved:
        v.co = L @ v.co
        v[dl].clear()
        v[dl][hid] = 1.0
    bm.normal_update()
    info = {"fist": [v.index for v in fist if v.is_valid], "hammer": [v.index for v in hammer if v.is_valid]}
    bm.verts.index_update()
    info = {"fist": [v.index for v in fist if v.is_valid], "hammer": [v.index for v in hammer if v.is_valid]}
    bm.to_mesh(me)
    bm.free()
    me.update()
    return info


# ----------------------------------------------------------------------------------------------- esqueleto

PX = "mixamorig:"
FPS = 24
LAST = 96                      # o Work vai do quadro 0 ao 96 (4,0 s); o 96 e igual ao 0
HIT_FRAMES = (6, 24, 42)       # 0,25 s, 1,00 s e 1,75 s: os instantes das faiscas no cliente
ANVIL_TOP = 0.95               # altura da mesa da bigorna (Tools/Lorencia/gerar_bigorna.py)
BLADE_T = 0.014                # espessura da lamina
# Ponto da batida no espaco do personagem (Blender: frente = -Y, esquerda = +X, cima = +Z), em metros.
STRIKE = Vector((0.0, -0.43, ANVIL_TOP + BLADE_T))
ANVIL_FACE = Vector((0.0, -0.51, ANVIL_TOP))     # centro da mesa da bigorna
ANVIL_YAW = -14.0              # a bigorna fica norte-sul e ele olha 14 graus a oeste do norte (so para as fotos daqui)
BLADE_ANG = math.radians(35)   # a lamina sai da mao esquerda para a direita dele, 35 graus para a frente
BLADE_HIT_X = 0.32             # distancia do meio da pegada ate o ponto da lamina que recebe a batida
GRIP_SKEW = 20.0               # a espiga fica na linha dos nos dos dedos, 20 graus enviesada, como numa mao fechada
HIT_FACE = 2                   # a face da cabeca do martelo que bate (a larga, perpendicular ao cabo)
POLE_R = (-0.6, 0.7, -0.5)     # para onde aponta o cotovelo direito (para fora, para tras e para baixo)
POLE_L = (0.6, 0.6, -0.5)


def Rx(deg): return Matrix.Rotation(math.radians(deg), 3, "X")
def Ry(deg): return Matrix.Rotation(math.radians(deg), 3, "Y")
def Rz(deg): return Matrix.Rotation(math.radians(deg), 3, "Z")
def T(v): return Matrix.Translation(v)


def frame3(d, h):
    """Base ortonormal com a primeira coluna em d e a segunda no plano de d e h."""
    d = d.normalized()
    h = (h - d * h.dot(d)).normalized()
    return Matrix((d, h, d.cross(h))).transposed()


class Rig:
    """Conta as poses fora do Blender: cada pose e um dicionario osso -> matriz 4x4 no espaco da armadura."""

    def __init__(self, arm):
        self.arm = arm
        self.A = arm.matrix_world.copy()
        self.Ai = self.A.inverted()
        self.Ar = self.A.to_quaternion().to_matrix()
        self.Ari = self.Ar.inverted()
        self.scale = self.A.to_scale()[0]
        bones = arm.data.bones
        def depth(b):
            n = 0
            while b.parent:
                b = b.parent; n += 1
            return n
        self.names = [b.name for b in sorted(bones, key=depth)]
        self.parent = {b.name: (b.parent.name if b.parent else None) for b in bones}
        self.rest = {b.name: b.matrix_local.copy() for b in bones}
        self.rest3 = {n: m.to_3x3() for n, m in self.rest.items()}
        self.rel = {n: (self.rest[self.parent[n]].inverted() @ self.rest[n]) if self.parent[n] else self.rest[n].copy() for n in self.names}

    # mundo <-> armadura
    def pa(self, p): return self.Ai @ Vector(p)
    def pw(self, p): return self.A @ Vector(p)
    def va(self, v): return (self.Ai.to_3x3() @ Vector(v))
    def ra(self, R): return self.Ari @ R @ self.Ar            # rotacao do mundo vista na armadura
    def da(self, D): return self.Ai @ D @ self.A              # movimento rigido do mundo visto na armadura
    def head_w(self, M, name): return self.A @ M[name].translation

    def fk(self, M, name, basis=None):
        par = self.parent[name]
        base = (M[par] @ self.rel[name]) if par else self.rest[name].copy()
        M[name] = base @ basis if basis is not None else base

    def turn(self, M, name, Rw):
        """Gira o osso em torno da propria cabeca por uma rotacao escrita nos eixos do mundo."""
        h = M[name].translation.copy()
        M[name] = T(h) @ self.ra(Rw).to_4x4() @ T(-h) @ M[name]

    def ik(self, M, upper, lower, end, target, pole, end3=None, hinge=None):
        """Dois ossos: target e pole na armadura. Devolve quanto faltou para alcancar (0 se alcancou)."""
        par = self.parent[upper]
        p0 = (M[par] @ self.rel[upper]).translation.copy()
        v1 = self.rest[lower].translation - self.rest[upper].translation
        v2 = self.rest[end].translation - self.rest[lower].translation
        l1, l2 = v1.length, v2.length
        h0 = hinge if hinge is not None else v1.cross(v2)
        d = Vector(target) - p0
        dist = d.length
        reach = (l1 + l2) * 0.9995
        miss = max(0.0, dist - reach)
        dc = min(max(dist, abs(l1 - l2) * 1.001), reach)
        u = d.normalized()
        a = (l1 * l1 - l2 * l2 + dc * dc) / (2 * dc)
        hh = math.sqrt(max(l1 * l1 - a * a, 0.0))
        w = Vector(pole) - u * Vector(pole).dot(u)
        w.normalize()
        p1 = p0 + u * a + w * hh
        p2 = p0 + u * dc
        d1, d2 = (p1 - p0).normalized(), (p2 - p1).normalized()
        n = d1.cross(d2).normalized()
        R1 = frame3(d1, n) @ frame3(v1, h0).transposed()
        R2 = frame3(d2, n) @ frame3(v2, h0).transposed()
        M[upper] = T(p0) @ (R1 @ self.rest3[upper]).to_4x4()
        M[lower] = T(p1) @ (R2 @ self.rest3[lower]).to_4x4()
        M[end] = T(p2) @ (end3 if end3 is not None else R2 @ self.rest3[end]).to_4x4()
        return miss * self.scale

    def basis(self, M, name):
        par = self.parent[name]
        base = (M[par] @ self.rel[name]) if par else self.rest[name]
        return base.inverted() @ M[name]

    def curl(self, name, axis_w, deg):
        """Matriz de base (4x4) que dobra o osso em torno de um eixo do mundo, medido na pose de descanso."""
        R = self.ra(Matrix.Rotation(math.radians(deg), 3, Vector(axis_w)))
        return (self.rest3[name].inverted() @ R @ self.rest3[name]).to_4x4()


# ----------------------------------------------------------------------------------------------- martelo e lamina

def hammer_frames(ob, info):
    """Mede o martelo ja no lugar (pose de descanso, mundo): a cabeca como caixa e as seis faces dela."""
    me = ob.data
    W = ob.matrix_world
    P = np.array([W @ me.vertices[i].co for i in info["hammer"]])
    c = P.mean(0)
    _, _, vt = np.linalg.svd(P - c, full_matrices=False)
    t = (P - c) @ vt[0]
    rad = np.linalg.norm((P - c) - np.outer(t, vt[0]), axis=1)
    # a cabeca e a ponta grossa: orienta o eixo para ela
    if rad[t > 0].max() > rad[t < 0].max():
        t = -t
    order = np.argsort(t)
    edges = np.arange(t.min(), t.max() + 0.02, 0.02)
    head_end = t.min()
    for a in edges:
        m = (t >= a) & (t < a + 0.02)
        if m.sum() >= 3 and rad[m].max() < 0.06:
            break
        head_end = a + 0.02
    head = P[t < head_end]
    handle = P[t >= head_end]
    hc = head.mean(0)
    _, _, hv = np.linalg.svd(head - hc, full_matrices=False)
    lo = ((head - hc) @ hv.T).min(0); hi = ((head - hc) @ hv.T).max(0)
    center = hc + ((lo + hi) / 2) @ hv
    half = (hi - lo) / 2
    hcen = handle.mean(0)
    _, _, gv = np.linalg.svd(handle - hcen, full_matrices=False)
    grip = gv[0] if np.dot(gv[0], center - hcen) > 0 else -gv[0]       # do cabo para a cabeca
    out("martelo: cabeca %d v, centro %s, meias-medidas %s" % (len(head), np.round(center, 3), np.round(half, 3)))
    out("martelo: eixos da cabeca %s" % np.round(hv, 2).tolist())
    out("martelo: cabo %d v, de %s, direcao (cabo->cabeca) %s" % (len(handle), np.round(hcen, 3), np.round(grip, 2)))
    faces = []
    for i in range(3):
        for sgn in (1, -1):
            n = hv[i] * sgn
            faces.append({"centro": Vector(center + n * half[i]), "normal": Vector(n), "area": 4 * half[(i + 1) % 3] * half[(i + 2) % 3],
                          "lados": (half[(i + 1) % 3], half[(i + 2) % 3]), "eixo": i, "sinal": sgn})
    return {"centro": Vector(center), "eixos": hv, "meias": half, "cabo": Vector(grip), "faces": faces, "cabeca_pts": head}


def make_blade(rig, arm):
    """A lamina em brasa: malha simples, presa ao osso novo "Lamina" (filho da mao esquerda)."""
    A, Ai = rig.A, rig.Ai
    hand = rig.pw(rig.rest[PX + "LeftHand"].translation)
    # centro da pegada, embaixo da palma (mao em T: dedos para +X, palma para baixo, polegar para -Y)
    # A mao segura como quem segura a alca de uma mala: braco para baixo, punho fechado, a lamina saindo do lado do
    # polegar. Por isso o "de cima" da lamina (zdir) aponta para o pulso: com o braco pendurado, isso e o alto.
    grip = hand + Vector((0.076, -0.008, -0.030))
    xdir = Vector((math.sin(math.radians(GRIP_SKEW)), -math.cos(math.radians(GRIP_SKEW)), 0.0)).normalized()   # do mindinho para o polegar, enviesado como numa pegada de verdade
    zdir = (Vector((-1.0, 0, 0)) - xdir * Vector((-1.0, 0, 0)).dot(xdir)).normalized()
    ydir = zdir.cross(xdir).normalized()
    F = Matrix((xdir, ydir, zdir)).transposed().to_4x4()
    F.translation = grip
    # osso
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode="EDIT")
    eb = arm.data.edit_bones.new("Lamina")
    eb.parent = arm.data.edit_bones[PX + "LeftHand"]
    eb.head = Ai @ grip
    eb.tail = Ai @ (grip + xdir * 0.25)
    eb.use_deform = True
    bpy.ops.object.mode_set(mode="OBJECT")
    # malha (no referencial da lamina: x = ponta, y = largura, z = espessura; origem no meio da pegada)
    bm = bmesh.new()
    STEEL, WARM, HOT = 0, 1, 2
    def section(x, w, t):
        return [Vector((x, -w / 2, 0)), Vector((x, -w / 4, t / 2)), Vector((x, w / 4, t / 2)), Vector((x, w / 2, 0)), Vector((x, w / 4, -t / 2)), Vector((x, -w / 4, -t / 2))]
    def loft(rings, mat, cap0=False, cap1=False):
        vs = [[bm.verts.new(p) for p in r] for r in rings]
        n = len(rings[0])
        for a, b in zip(vs[:-1], vs[1:]):
            for i in range(n):
                bm.faces.new((a[i], a[(i + 1) % n], b[(i + 1) % n], b[i])).material_index = mat
        if cap0: bm.faces.new(list(reversed(vs[0]))).material_index = mat
        if cap1: bm.faces.new(vs[-1]).material_index = mat
    def ring(x, r, n=8):
        return [Vector((x, r * math.cos(2 * math.pi * i / n), r * math.sin(2 * math.pi * i / n))) for i in range(n)]
    loft([ring(-0.075, 0.019), ring(-0.06, 0.017), ring(0.07, 0.017), ring(0.085, 0.021)], STEEL, cap0=True, cap1=True)   # espiga enrolada em couro
    t = BLADE_T
    loft([section(0.085, 0.060, t), section(0.13, 0.058, t)], STEEL, cap0=True)
    loft([section(0.13, 0.058, t), section(0.21, 0.057, t)], WARM)
    loft([section(0.21, 0.057, t), section(0.50, 0.053, t), section(0.74, 0.048, t), section(0.82, 0.030, t * 0.8), section(0.86, 0.004, t * 0.4)], HOT, cap1=True)   # lamina de espada: 0,86 m, a ponta passa da bigorna e aparece para a camera
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    M = Ai @ F
    for v in bm.verts:
        v.co = M @ v.co
    me = bpy.data.meshes.new("Lamina")
    bm.to_mesh(me); bm.free()
    def mat(name, base, emit=None, strength=0.0, rough=0.6, metal=0.0):
        m = bpy.data.materials.new(name); m.use_nodes = True
        b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        b.inputs["Base Color"].default_value = (*base, 1); b.inputs["Roughness"].default_value = rough; b.inputs["Metallic"].default_value = metal
        if emit:
            b.inputs["Emission Color"].default_value = (*emit, 1); b.inputs["Emission Strength"].default_value = strength
        return m
    me.materials.append(mat("lamina_espiga", (0.07, 0.05, 0.04), rough=0.8))
    me.materials.append(mat("lamina_quente", (0.35, 0.05, 0.02), emit=(1.0, 0.10, 0.01), strength=0.9, rough=0.5, metal=0.4))
    me.materials.append(mat("lamina_brasa", (0.95, 0.30, 0.05), emit=(1.0, 0.28, 0.03), strength=1.8, rough=0.5))
    for p in me.polygons:
        p.use_smooth = False
    blade = bpy.data.objects.new("Lamina", me)
    bpy.context.scene.collection.objects.link(blade)
    blade.parent = arm
    blade.matrix_parent_inverse = Matrix.Identity(4)
    g = blade.vertex_groups.new(name="Lamina")
    g.add(list(range(len(me.vertices))), 1.0, "REPLACE")
    mod = blade.modifiers.new("Armature", "ARMATURE"); mod.object = arm
    return blade, F


# ----------------------------------------------------------------------------------------------- poses

# Corpo em cada pose-chave (graus e metros, eixos do mundo: inclinar para a frente = positivo; girar para a esquerda = positivo).
BODY = {
    "TOP":  dict(lean=10.0, twist=-11.0, side=-2.0, drop=0.000, fwd=0.000, neck=6.0, head=10.0, head_yaw=4.0, clav=16.0),
    "HIT":  dict(lean=16.0, twist=4.0, side=1.5, drop=-0.006, fwd=-0.025, neck=4.0, head=2.0, head_yaw=-2.0, clav=-4.0),
    "REST": dict(lean=11.0, twist=2.0, side=0.0, drop=0.000, fwd=-0.010, neck=9.0, head=13.0, head_yaw=8.0, clav=0.0),
}
# Braco direito fora da batida: parte da pose da batida e so mexe ombro e cotovelo (levantar o braco para a frente,
# abrir para fora, girar no proprio eixo, dobrar o cotovelo); o punho fica como na batida. Os quatro angulos sao
# procurados para o martelo chegar onde se quer: (centro da cabeca do martelo, direcao do cabo), espaco do personagem.
ARM = {}
ARM_TARGET = {
    "TOP":  (Vector((-0.36, 0.02, 1.84)), Vector((-0.06, 0.32, 0.94))),      # no alto, acima do ombro direito
    "REST": (Vector((-0.34, -0.30, 1.14)), Vector((0.35, -0.90, -0.25))),    # na pausa, baixo e ao lado, fora do caminho da lamina
}
RNAMES = [PX + "RightArm", PX + "RightForeArm", PX + "RightHand"]
# (quadro, pose, como chega nela): "in" acelera ate o fim (a descida do martelo), "out" freia, "io" as duas coisas.
KEYS = [(0, "TOP", "io"), (6, "HIT", "in"), (8, "HIT", "lin"), (17, "TOP", "out"), (18, "TOP", "lin"), (24, "HIT", "in"), (26, "HIT", "lin"),
        (35, "TOP", "out"), (36, "TOP", "lin"), (42, "HIT", "in"), (45, "HIT", "lin"), (57, "REST", "io"), (80, "REST", "lin"), (96, "TOP", "io")]
# A lamina: parada na bigorna; na pausa ele a levanta, vira para olhar e pousa de novo.
BLADE_KEYS = [(0, "HOLD", "lin"), (48, "HOLD", "lin"), (58, "LIFT", "io"), (66, "TURN", "io"), (73, "LIFT", "io"), (84, "HOLD", "io"), (96, "HOLD", "lin")]
BLADE = {
    "HOLD": dict(up=0.0, back=0.0, pitch=0.0, roll=0.0),
    "LIFT": dict(up=0.10, back=0.04, pitch=14.0, roll=0.0),
    "TURN": dict(up=0.11, back=0.05, pitch=16.0, roll=48.0),
}


def ease(u, kind):
    if kind == "in": return u ** 2.4
    if kind == "out": return 1 - (1 - u) ** 2.0
    if kind == "io": return u * u * (3 - 2 * u)
    return u


def span(keys, f):
    for (f0, p0, _), (f1, p1, e) in zip(keys[:-1], keys[1:]):
        if f0 <= f <= f1:
            return p0, p1, ease((f - f0) / float(f1 - f0), e) if f1 > f0 else 1.0
    return keys[-1][1], keys[-1][1], 1.0


def blend(table, keys, f):
    a, b, u = span(keys, f)
    return {k: table[a][k] * (1 - u) + table[b][k] * u for k in table[a]}


def stance(rig):
    """Os pes: um pouco mais juntos que no T, o esquerdo meio passo a frente. Ficam fixos o ciclo inteiro."""
    feet = {}
    for side, dx, dy, yaw in (("Left", -0.045, -0.05, 0.0), ("Right", 0.045, 0.05, 0.0)):
        m = rig.rest[PX + side + "Foot"].copy()
        h = m.translation.copy()
        m = T(h + rig.va((dx, dy, 0))) @ rig.ra(Rz(yaw)).to_4x4() @ T(-h) @ m
        feet[side] = m
    return feet


def body_pose(rig, b, feet):
    M = {}
    rig.fk(M, PX + "Hips")
    M[PX + "Hips"] = T(rig.va((0, b["fwd"], b["drop"]))) @ M[PX + "Hips"]
    rig.turn(M, PX + "Hips", Rz(b["twist"] * 0.25) @ Rx(b["lean"] * 0.22))
    for name, k in (("Spine", 0.22), ("Spine1", 0.26), ("Spine2", 0.30)):
        rig.fk(M, PX + name)
        rig.turn(M, PX + name, Rz(b["twist"] * k) @ Ry(b["side"] * k * 1.3) @ Rx(b["lean"] * k))
    rig.fk(M, PX + "Neck"); rig.turn(M, PX + "Neck", Rx(b["neck"]))
    rig.fk(M, PX + "Head"); rig.turn(M, PX + "Head", Rz(b["head_yaw"]) @ Rx(b["head"]))
    rig.fk(M, PX + "HeadTop_End")
    miss = 0.0
    for side in ("Left", "Right"):
        knee = rig.va((0.25 if side == "Left" else -0.25, -1.0, 0.0))
        miss = max(miss, rig.ik(M, PX + side + "UpLeg", PX + side + "Leg", PX + side + "Foot", feet[side].translation, knee,
                                end3=feet[side].to_3x3(), hinge=rig.va((1, 0, 0))))
        rig.fk(M, PX + side + "ToeBase"); rig.fk(M, PX + side + "Toe_End")
    rig.fk(M, PX + "RightShoulder"); rig.turn(M, PX + "RightShoulder", Ry(-b["clav"]))     # sobe o ombro direito quando o martelo sobe
    rig.fk(M, PX + "LeftShoulder"); rig.turn(M, PX + "LeftShoulder", Rz(-10.0) @ Ry(6.0))   # o ombro esquerdo vai a frente e desce: a mao segura a peca
    return M, miss


def finish(rig, M, extra):
    """Preenche os ossos que faltam (dedos e pontas) pela pose de descanso, com as dobras pedidas."""
    for n in rig.names:
        if n not in M:
            rig.fk(M, n, extra.get(n))


def solve_right(rig, M, D, pole_w):
    """Braco direito para o martelo deslocado por D (movimento rigido do mundo a partir da pose de descanso)."""
    hand = rig.da(D) @ rig.rest[PX + "RightHand"]
    return rig.ik(M, PX + "RightArm", PX + "RightForeArm", PX + "RightHand", hand.translation, rig.va(pole_w), end3=hand.to_3x3())


def solve_left(rig, M, D, pole_w):
    hand = rig.da(D) @ rig.rest[PX + "LeftHand"]
    return rig.ik(M, PX + "LeftArm", PX + "LeftForeArm", PX + "LeftHand", hand.translation, rig.va(pole_w), end3=hand.to_3x3())


def wrist_bend(rig, M, side):
    """Angulo (graus) entre o antebraco e a direcao em que a mao aponta: 0 = punho reto."""
    fore = (M[PX + side + "Hand"].translation - M[PX + side + "ForeArm"].translation).normalized()
    v_rest = (rig.rest[PX + side + "Hand"].translation - rig.rest[PX + side + "ForeArm"].translation).normalized()
    hand_dir = M[PX + side + "Hand"].to_3x3() @ (rig.rest3[PX + side + "Hand"].inverted() @ v_rest)
    return math.degrees(fore.angle(hand_dir))


def align(a, b):
    """Rotacao (3x3) que leva a direcao a ate a direcao b pelo caminho mais curto."""
    return Vector(a).rotation_difference(Vector(b)).to_matrix()


def study_hit(rig, ham, feet):
    """Lista, para cada face da cabeca do martelo, a melhor maneira de bater com ela no ponto da batida."""
    M0, _ = body_pose(rig, BODY["HIT"], feet)
    wrist0 = rig.pw(rig.rest[PX + "RightHand"].translation)
    best = []
    for i, face in enumerate(ham["faces"]):
        R0 = align(face["normal"], (0, 0, -1))
        for psi in range(0, 360, 5):
            R = Rz(psi) @ R0
            D = T(STRIKE) @ R.to_4x4() @ T(-face["centro"])
            M = dict(M0)
            miss = solve_right(rig, M, D, (-0.6, 0.7, -0.5))
            bend = wrist_bend(rig, M, "Right")
            w = D @ wrist0
            el = rig.head_w(M, PX + "RightForeArm")
            score = bend + miss * 2000 + (40 if w.y > -0.12 else 0) + (25 if el.x > -0.16 else 0)
            best.append((score, i, psi, miss, bend, w.copy(), el.copy()))
    best.sort(key=lambda r: r[0])
    seen = {}
    for r in best:
        if r[1] not in seen:
            seen[r[1]] = r
            f = ham["faces"][r[1]]
            out("  face %d (eixo %d, sinal %+d, %.2f x %.2f m): giro %3d, falta %.3f m, punho %5.1f graus, pulso %s, cotovelo %s" % (
                r[1], f["eixo"], f["sinal"], 2 * f["lados"][0], 2 * f["lados"][1], r[2], r[3], r[4], r3(r[5]), r3(r[6])))
    return seen


# ----------------------------------------------------------------------------------------------- fotos

def setup_render(sc, res=(900, 900)):
    sc.render.engine = "BLENDER_EEVEE"
    sc.render.resolution_x, sc.render.resolution_y = res
    sc.render.image_settings.file_format = "JPEG"
    sc.render.image_settings.quality = 90
    if sc.world is None:
        w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True
        bg = next(n for n in w.node_tree.nodes if n.type == "BACKGROUND")
        bg.inputs[0].default_value = (0.55, 0.57, 0.6, 1); bg.inputs[1].default_value = 1.1
        sun = bpy.data.objects.new("sol", bpy.data.lights.new("sol", "SUN")); sc.collection.objects.link(sun)
        sun.data.energy = 2.8; sun.rotation_euler = (math.radians(50), 0, math.radians(-30))
    cam = bpy.data.objects.get("cam")
    if cam is None:
        cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam)
    sc.camera = cam
    return cam


def shoot(sc, cam, path, pos, target, lens=50, fov=None):
    cam.location = pos
    cam.rotation_euler = (Vector(target) - Vector(pos)).to_track_quat('-Z', 'Y').to_euler()
    if fov is not None:
        cam.data.sensor_fit = "VERTICAL"; cam.data.angle_y = math.radians(fov)
    else:
        cam.data.sensor_fit = "AUTO"; cam.data.lens = lens
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)


# ----------------------------------------------------------------------------------------------- animacao

def hit_motion(rig, ham, feet):
    """O martelo na batida: a face HIT_FACE virada para baixo no ponto da batida, no giro que deixa o punho mais reto."""
    face = ham["faces"][HIT_FACE]
    M0, _ = body_pose(rig, BODY["HIT"], feet)
    R0 = align(face["normal"], (0, 0, -1))
    wrist0 = rig.pw(rig.rest[PX + "RightHand"].translation)
    best = None
    for psi in list(range(0, 360, 5)) + [None]:
        cands = [psi] if psi is not None else [best[1] + k for k in range(-4, 5)]
        for p in cands:
            D = T(STRIKE) @ (Rz(p) @ R0).to_4x4() @ T(-face["centro"])
            M = dict(M0)
            miss = solve_right(rig, M, D, POLE_R)
            bend = wrist_bend(rig, M, "Right")
            w = D @ wrist0
            el = rig.head_w(M, RNAMES[1])
            score = bend + miss * 2000 + (40 if w.y > -0.12 else 0) + (25 if el.x > -0.16 else 0)
            if best is None or score < best[0]:
                best = (score, p, miss, bend, D, w.copy(), el.copy())
    out("batida: face %d, giro %d graus, falta %.4f m, punho %.1f graus, pulso %s, cotovelo %s" % (HIT_FACE, best[1], best[2], best[3], r3(best[5]), r3(best[6])))
    return best[4]


def right_keys(rig, feet, D_hit, ham):
    """As tres poses do braco direito, como rotacoes de osso (bases): HIT por IK; TOP e REST a partir dela."""
    M, _ = body_pose(rig, BODY["HIT"], feet)
    solve_right(rig, M, D_hit, POLE_R)
    hit = {n: rig.basis(M, n) for n in RNAMES}
    poses = {"HIT": hit}
    def pose(key, a):
        M, _ = body_pose(rig, BODY[key], feet)
        rig.fk(M, RNAMES[0], hit[RNAMES[0]])
        rig.fk(M, RNAMES[1], hit[RNAMES[1]])
        axis = (rig.head_w(M, RNAMES[1]) - rig.head_w(M, RNAMES[0])).normalized()
        rig.turn(M, RNAMES[0], Ry(a["abd"]) @ Rx(-a["flex"]) @ Matrix.Rotation(math.radians(a["rot"]), 3, axis))
        rig.fk(M, RNAMES[1], hit[RNAMES[1]]); rig.fk(M, RNAMES[2], hit[RNAMES[2]])
        s, e, w = (rig.head_w(M, n) for n in RNAMES)
        hinge = (e - s).cross(w - e).normalized()
        rig.turn(M, RNAMES[1], Matrix.Rotation(math.radians(a["elbow"]), 3, hinge))
        rig.fk(M, RNAMES[2], hit[RNAMES[2]])
        return M

    def hammer_at(M):
        D = rig.A @ M[RNAMES[2]] @ rig.rest[RNAMES[2]].inverted() @ rig.Ai
        return D @ ham["centro"], (D.to_3x3() @ ham["cabo"]).normalized()

    def cost(key, a):
        M = pose(key, a)
        c, g = hammer_at(M)
        s, e, w = (rig.head_w(M, n) for n in RNAMES)
        bend = math.degrees((e - s).angle(w - e))
        return (c - ARM_TARGET[key][0]).length_squared + (0.25 * g.angle(ARM_TARGET[key][1])) ** 2 + (0.01 * max(0.0, bend - 135.0)) ** 2 + (0.01 * max(0.0, 25.0 - bend)) ** 2 + max(0.0, e.x + 0.20) ** 2 * 4.0     # o cotovelo nao cruza para a frente do peito

    import random
    lim = dict(flex=(-40, 130), abd=(-40, 90), rot=(-100, 100), elbow=(-70, 80))
    for key in ARM_TARGET:
        rnd = random.Random(167)
        best = None
        for _ in range(2500):
            a = {k: rnd.uniform(*v) for k, v in lim.items()}
            c = cost(key, a)
            if best is None or c < best[0]:
                best = (c, a)
        step = 12.0
        for _ in range(700):
            a = {k: min(max(v + rnd.gauss(0, step), lim[k][0]), lim[k][1]) for k, v in best[1].items()}
            c = cost(key, a)
            if c < best[0]:
                best = (c, a)
            step = max(step * 0.995, 0.4)
        ARM[key] = best[1]
        out("braco direito %s: %s (custo %.5f)" % (key, {k: round(v, 1) for k, v in best[1].items()}, best[0]))
    for key, a in ARM.items():
        M = pose(key, a)
        poses[key] = {n: rig.basis(M, n) for n in RNAMES}
        c, g = hammer_at(M)
        out("braco direito %s: ombro %s cotovelo %s pulso %s; cabeca do martelo %s, cabo %s" % (key, r3(rig.head_w(M, RNAMES[0])), r3(rig.head_w(M, RNAMES[1])), r3(rig.head_w(M, RNAMES[2])), r3(c), r3(g)))
    return poses


def blade_pose(bl):
    """A lamina no mundo: deitada na bigorna (HOLD) ou levantada e virada na pausa."""
    bdir = Vector((-math.cos(BLADE_ANG), -math.sin(BLADE_ANG), 0.0))
    z = Vector((0, 0, 1.0))
    hold = Matrix((bdir, z.cross(bdir), z)).transposed().to_4x4()
    grip = Vector((STRIKE.x, STRIKE.y, ANVIL_TOP + BLADE_T / 2)) - bdir * BLADE_HIT_X
    hold.translation = grip + Vector((0, 0, bl["up"])) - bdir * bl["back"]
    return hold @ (Ry(-bl["pitch"]) @ Rx(bl["roll"])).to_4x4()


def left_curls(rig):
    """A mao esquerda fechada em volta da espiga."""
    c = {}
    for finger, angs in (("Index", (72, 88, 46)), ("Middle", (76, 90, 48)), ("Ring", (78, 92, 48)), ("Pinky", (80, 92, 48))):
        for i, a in enumerate(angs, 1):
            n = "%sLeftHand%s%d" % (PX, finger, i)
            c[n] = rig.curl(n, (0, 1, 0), a)
    for i, (axis, a) in enumerate((((1, 0, 0.4), 24), ((1, 0, 0), 14), ((1, 0, 0), 16)), 1):
        n = "%sLeftHandThumb%d" % (PX, i)
        c[n] = rig.curl(n, axis, a)
    return c


def build_frames(rig, feet, rkeys, F):
    curls = left_curls(rig)
    Fi = F.inverted()
    frames, worst = [], dict(leg=0.0, left=0.0)
    for f in range(LAST + 1):
        M, miss = body_pose(rig, blend(BODY, KEYS, f), feet)
        worst["leg"] = max(worst["leg"], miss)
        ka, kb, u = span(KEYS, f)
        for n in RNAMES:
            qa, qb = rkeys[ka][n].to_quaternion(), rkeys[kb][n].to_quaternion()
            if qa.dot(qb) < 0:
                qb.negate()
            rig.fk(M, n, qa.slerp(qb, u).to_matrix().to_4x4())
        B = blade_pose(blend(BLADE, BLADE_KEYS, f))
        ml = solve_left(rig, M, B @ Fi, POLE_L)
        if f in (0, 6, 57, 66):
            out("  quadro %d: ombro esq %s pulso esq %s faltou %.4f; pulso dir %s" % (f, r3(rig.head_w(M, PX + "LeftArm")), r3(rig.head_w(M, PX + "LeftHand")), ml, r3(rig.head_w(M, PX + "RightHand"))))
        worst["left"] = max(worst["left"], ml)
        finish(rig, M, curls)
        frames.append(M)
    out("alcance: perna faltou %.4f m, braco esquerdo faltou %.4f m (maximo no ciclo)" % (worst["leg"], worst["left"]))
    return frames


def use_action(arm, act, slot=None):
    ad = arm.animation_data
    ad.action = act
    if act is not None and hasattr(ad, "action_slot"):
        if slot is not None:
            ad.action_slot = slot
        elif ad.action_slot is None and len(act.slots):
            ad.action_slot = act.slots[0]


def key_work(arm, rig, frames):
    act = bpy.data.actions.new("Work")
    use_action(arm, act)
    prev, drift = {}, 0.0
    for pb in arm.pose.bones:
        pb.rotation_mode = "QUATERNION"
    for f, M in enumerate(frames):
        for n in rig.names:
            pb = arm.pose.bones[n]
            loc, q, _ = rig.basis(M, n).decompose()
            if n in prev and prev[n].dot(q) < 0:
                q.negate()
            prev[n] = q.copy()
            pb.rotation_quaternion = q
            pb.keyframe_insert("rotation_quaternion", frame=f)
            if n == PX + "Hips":
                pb.location = loc
                pb.keyframe_insert("location", frame=f)
            else:
                drift = max(drift, loc.length)
            if n == "Lamina":
                pb.scale = (1, 1, 1)
                pb.keyframe_insert("scale", frame=f)
    out("Work: %d quadros gravados; maior translacao de osso fora do quadril %.6f (deve ser zero)" % (len(frames), drift))
    return act


def check_keys(arm, rig, frames, sc):
    worst = 0.0
    for f in (0, 3, 6, 24, 42, 50, 66, 80, 96):
        sc.frame_set(f)
        for n in rig.names:
            a, b = arm.pose.bones[n].matrix, frames[f][n]
            worst = max(worst, max(abs(a[i][j] - b[i][j]) for i in range(3) for j in range(4)))
    out("conferencia: maior diferenca entre a pose gravada e a calculada %.6f" % worst)


def measure(arm, ob, blade, rig, frames, info, ham, sc):
    """Medidas de corpo de gente e da batida, tiradas da malha e dos ossos depois de animados."""
    W = ob.matrix_world
    res = {}
    for f in HIT_FRAMES:
        sc.frame_set(f)
        dg = bpy.context.evaluated_depsgraph_get()
        eo = ob.evaluated_get(dg); me = eo.to_mesh()
        P = np.array([W @ me.vertices[i].co for i in info["hammer"]])
        eo.to_mesh_clear()
        eb = blade.evaluated_get(dg); mb = eb.to_mesh()
        Bp = np.array([blade.matrix_world @ v.co for v in mb.vertices])
        eb.to_mesh_clear()
        zmin = P[:, 2].min()
        near = P[P[:, 2] < zmin + 0.005]
        # altura de cima da lamina debaixo do martelo
        d = np.linalg.norm(Bp[:, :2] - near[:, :2].mean(0), axis=1)
        top = Bp[32:][d[32:] < 0.30][:, 2].max()       # os 32 primeiros vertices sao a espiga
        res[f] = zmin - top
        out("batida no quadro %d (%.2f s): ponto mais baixo do martelo z=%.4f, lamina em cima z=%.4f, folga %.4f m; %d vertices da face a menos de 5 mm, centro deles %s; lamina z %.3f..%.3f" % (
            f, f / FPS, zmin, top, zmin - top, len(near), np.round(near.mean(0), 3), Bp[:, 2].min(), Bp[:, 2].max()))
    feet = {}
    knee = {"Left": [], "Right": []}; kfwd = {"Left": [], "Right": []}
    wr = {"Left": [], "Right": []}; elb = {"Left": [], "Right": []}
    head = []; lean = []
    for f, M in enumerate(frames):
        for side in ("Left", "Right"):
            for part in ("Foot", "ToeBase"):
                feet.setdefault(side + part, []).append(rig.head_w(M, PX + side + part))
            h, k, a = (rig.head_w(M, PX + side + n) for n in ("UpLeg", "Leg", "Foot"))
            knee[side].append(math.degrees((k - h).angle(a - k)))
            kfwd[side].append(((k - h) - (a - h) * ((k - h).dot(a - h) / (a - h).length_squared)).y)
            wr[side].append(wrist_bend(rig, M, side))
            s, e, w = (rig.head_w(M, PX + side + n) for n in ("Arm", "ForeArm", "Hand"))
            elb[side].append(math.degrees((e - s).angle(w - e)))
        up = lambda n: (M[n].to_3x3() @ (rig.rest3[n].inverted() @ rig.va((0, 0, 1)))).normalized()
        head.append(math.degrees(up(PX + "Head").angle(up(PX + "Spine2"))))
        lean.append(math.degrees((rig.Ar @ up(PX + "Spine2")).angle(Vector((0, 0, 1)))))
    for k, pts in feet.items():
        dev = max((p - pts[0]).length for p in pts)
        out("pe %s: maior deslocamento no ciclo %.5f m" % (k, dev))
    for side in ("Left", "Right"):
        out("%s: joelho dobrado %.1f..%.1f graus, joelho para a frente da linha quadril-tornozelo %.3f..%.3f m (negativo = frente); punho %.1f..%.1f graus; cotovelo %.1f..%.1f graus" % (
            side, min(knee[side]), max(knee[side]), min(kfwd[side]), max(kfwd[side]), min(wr[side]), max(wr[side]), min(elb[side]), max(elb[side])))
    out("cabeca em relacao ao peito: %.1f..%.1f graus; tronco fora do prumo: %.1f..%.1f graus" % (min(head), max(head), min(lean), max(lean)))
    return res


GAME_DIR = Vector((-3.348, 5.571, 8.5))      # a camera do jogo vista do Hanzo girado 194 graus (sudeste, 8,5 m acima)


def photos(sc, cam, shots, prefix, frames_list):
    views = (("jogo", Vector((0, -0.25, 1.0)) + GAME_DIR.normalized() * 6.0, (0, -0.25, 1.0), 26),
             ("frente", (0.3, -3.6, 1.25), (0, -0.2, 1.1), 32),
             ("dir", (-3.6, -0.6, 1.3), (0, -0.3, 1.1), 32),
             ("esq", (2.6, -2.4, 1.6), (0, -0.3, 1.05), 32),
             ("mao", (0.50, -1.25, 0.99), (0.26, -0.2, 1.0), 16),
             ("costas", (-1.4, 3.2, 1.9), (0, -0.2, 1.1), 32))
    for f in frames_list:
        sc.frame_set(f)
        for name, pos, tgt, fov in views:
            shoot(sc, cam, os.path.join(shots, "%s_%02d_%s.jpg" % (prefix, f, name)), pos, tgt, fov=fov)


def add_anvil(path):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=path)
    new = [o for o in bpy.data.objects if o not in before]
    root = bpy.data.objects.new("bigorna_fotos", None)
    bpy.context.scene.collection.objects.link(root)
    for o in new:
        if o.parent is None:
            o.parent = root
    root.location = (ANVIL_FACE.x, ANVIL_FACE.y, 0)
    root.rotation_euler = (0, 0, math.radians(180 + ANVIL_YAW))
    return [root] + new


def export(arm, dst, idle, work, extra):
    for o in extra:
        if o.name in bpy.data.objects:
            bpy.data.objects.remove(o)
    ad = arm.animation_data
    use_action(arm, None)
    ad.action = None
    for tr in list(ad.nla_tracks):
        ad.nla_tracks.remove(tr)
    for act in (idle, work):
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


def same_texture(src, dst):
    """A imagem do corpo tem de sair igual a que entrou (o Blender podia regravar e perder qualidade)."""
    import struct, hashlib
    def first_image(path):
        raw = open(path, "rb").read()
        n = struct.unpack("<I", raw[12:16])[0]
        doc = json.loads(raw[20:20 + n])
        v = doc["bufferViews"][doc["images"][0]["bufferView"]]
        start = 28 + n + v.get("byteOffset", 0)
        return doc["images"][0].get("mimeType"), hashlib.md5(raw[start:start + v["byteLength"]]).hexdigest(), [(a["name"], len(a["channels"])) for a in doc.get("animations", [])]
    a, b = first_image(src), first_image(dst)
    out("textura: %s %s -> %s %s: %s" % (a[0], a[1], b[0], b[1], "igual" if a[:2] == b[:2] else "MUDOU: devolva a imagem original antes de usar"))
    out("animacoes no arquivo: %s" % (b[2],))


def main():
    src, dst, shots = ARGS[1], ARGS[2], ARGS[3]
    anvil = next((a for a in ARGS[4:] if a.lower().endswith(".glb")), None)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=src)
    sc = bpy.context.scene
    sc.render.fps = FPS
    for o in list(sc.objects):
        if o.type == "MESH" and not o.vertex_groups:
            bpy.data.objects.remove(o)      # a esfera que o importador cria para desenhar os ossos
    arm = next(o for o in sc.objects if o.type == "ARMATURE")
    ob = next(o for o in sc.objects if o.type == "MESH")
    idle = arm.animation_data.action
    idle_slot = getattr(arm.animation_data, "action_slot", None)
    idle.name = "Idle"
    out("Idle: quadros %s" % (tuple(idle.frame_range),))
    info = surgery(arm, ob)
    blade, blade_frame = make_blade(Rig(arm), arm)
    rig = Rig(arm)
    ham = hammer_frames(ob, info)
    feet = stance(rig)
    cam = setup_render(sc, (760, 760))
    extra = [cam, bpy.data.objects["sol"]]
    if anvil:
        extra += add_anvil(anvil)
    if "--estudo" in ARGS:
        study_hit(rig, ham, feet)
        arm.data.pose_position = "REST"
        for name, pos, tgt in (("frente", (-0.4, -3.2, 1.3), (-0.4, 0, 1.2)), ("baixo", (-1.3, -1.4, 0.3), (-0.5, 0, 1.3)),
                               ("mao_cima", (-0.85, -0.05, 2.6), (-0.85, 0, 1.4)), ("esq_baixo", (0.85, -0.5, 0.7), (0.85, 0.03, 1.42)), ("esq_frente", (0.85, -1.0, 1.45), (0.85, 0, 1.42))):
            shoot(sc, cam, os.path.join(shots, "est_rest_%s.jpg" % name), pos, tgt)
        return
    # a lamina some no Idle (escala quase zero) e aparece no Work
    pb = arm.pose.bones["Lamina"]
    pb.scale = (0.001, 0.001, 0.001)
    for f in (int(idle.frame_range[0]), int(idle.frame_range[1])):
        pb.keyframe_insert("scale", frame=f)
    D_hit = hit_motion(rig, ham, feet)
    rkeys = right_keys(rig, feet, D_hit, ham)
    tries = []
    for sign in (1.0, -1.0):
        BLADE["TURN"]["roll"] = abs(BLADE["TURN"]["roll"]) * sign
        fr = build_frames(rig, feet, rkeys, blade_frame)
        tries.append((max(wrist_bend(rig, M, "Left") for M in fr), sign, fr))
    tries.sort(key=lambda t: t[0])
    BLADE["TURN"]["roll"] = abs(BLADE["TURN"]["roll"]) * tries[0][1]
    frames = tries[0][2]
    out("lamina na pausa: giro de %.0f graus (o outro lado dobraria o punho %.1f graus em vez de %.1f)" % (BLADE["TURN"]["roll"], tries[1][0], tries[0][0]))
    work = key_work(arm, rig, frames)
    sc.frame_start, sc.frame_end = 0, LAST
    check_keys(arm, rig, frames, sc)
    measure(arm, ob, blade, rig, frames, info, ham, sc)
    if "--sem-fotos" not in ARGS:
        which = [int(a.split("=")[1]) for a in ARGS if a.startswith("--quadro=")] or [0, 6, 66]
        photos(sc, cam, shots, "work", which)
        if "--idle" in ARGS:
            use_action(arm, idle, idle_slot)
            photos(sc, cam, shots, "idle", [int(idle.frame_range[0]) + 10])
    use_action(arm, idle, idle_slot)
    export(arm, dst, idle, work, extra)
    same_texture(src, dst)


try:
    main()
except Exception:
    out("ERRO:\n" + traceback.format_exc())
finally:
    open(LOG, "w", encoding="utf-8").write("\n".join(LINES) + "\n")
    open(LOG + ".fim", "w").write("ok")
