# -*- coding: utf-8 -*-
"""Pegada da arma: onde o cabo assenta na mao direita e como os dedos fecham em volta dele (rodada 168).

A arma e um no solto preso ao osso da mao. Aqui se calcula, para o esqueleto e a arma que vierem:
  * o encaixe: o cabo atravessa a palma na diagonal (do calcanhar da mao, lado do mindinho, ate a base do indicador),
    encostado na palma, com a guarda logo depois do indicador. A lamina sai pelo lado do polegar e o fio fica no rumo
    dos nos dos dedos, como se segura uma espada. Quem aponta a arma e este encaixe e o antebraco, nunca o punho;
  * os dedos: cada falange gira ate encostar no cabo (capsula contra cilindro), o polegar fecha pelo outro lado.
Tudo e medido no descanso do modelo; o resultado sao giros fixos dos dedos em relacao a mao e a matriz local da arma.
"""
import numpy as np

from rig import unit, rot, angle, FINGERS


def weapon_shape(P):
    """Eixo e trechos da arma a partir dos vertices (no espaco local dela): pomo, empunhadura, guarda, ponta."""
    c = P.mean(0)
    _, _, vt = np.linalg.svd(P - c, full_matrices=False)
    ax = vt[0]
    t = (P - c) @ ax
    r = np.linalg.norm((P - c) - np.outer(t, ax), axis=1)
    N = 80

    def profile(t):
        edges = np.linspace(t.min(), t.max(), N + 1)
        w = np.array([r[(t >= a) & (t <= b)].max() if ((t >= a) & (t <= b)).any() else 0.0 for a, b in zip(edges[:-1], edges[1:])])
        return edges, w

    edges, w = profile(t)
    # a guarda e a fatia mais larga na metade do cabo; a lamina e o lado comprido
    k = int(w.argmax())
    guard = 0.5 * (edges[k] + edges[k + 1])
    if (t.max() - guard) < (guard - t.min()):
        ax, t = -ax, -t
        edges, w = profile(t)
        k = int(w.argmax())
        guard = 0.5 * (edges[k] + edges[k + 1])
    wide = w[k]
    i = k
    while i >= 0 and w[i] > 0.45 * wide:          # sai da guarda no rumo do pomo
        i -= 1
    run = []
    while i >= 0 and w[i] > 0:
        run.append(i)
        i -= 1
    if not run:
        raise ValueError("nao achei o cabo da arma")
    near = run[:max(2, len(run) // 2)]              # metade encostada na guarda: e a empunhadura
    rmin = min(w[j] for j in near)
    grip = []
    for j in run:
        if w[j] <= rmin * 1.15:
            grip.append(j)
        elif grip:
            break
    g0, g1 = edges[min(grip)], edges[max(grip) + 1]
    sel = (t >= g0) & (t <= g1)
    # o eixo "largo" da lamina (onde ficam os fios)
    blade = t > guard + 0.1 * (t.max() - guard)
    q = (P - c)[blade]
    q = q - np.outer(q @ ax, ax)
    _, _, v2 = np.linalg.svd(q, full_matrices=False)
    return {"origin": c, "axis": ax, "edge": v2[0], "grip": (float(g0), float(g1)), "grip_radius": float(np.percentile(r[sel], 85)),
            "tip": float(t.max()), "pommel": float(t.min()), "guard": float(guard), "guard_start": float(edges[max(grip) + 1])}


def seg_line_dist(a, b, c, d):
    """Menor distancia do segmento ab ate a reta que passa em c com direcao d."""
    a2 = (a - c) - d * np.dot(a - c, d)
    b2 = (b - c) - d * np.dot(b - c, d)
    ab = b2 - a2
    L = np.dot(ab, ab)
    s = 0.0 if L < 1e-12 else np.clip(-np.dot(a2, ab) / L, 0, 1)
    return float(np.linalg.norm(a2 + ab * s))


def wrap(points, axis, cyl_c, cyl_d, radius, limits):
    """Fecha uma cadeia de falanges em volta do cilindro. points: juntas no descanso (base ... ponta).
    limits: [(aberto, fechado)] graus por falange. Devolve os angulos e as juntas ja fechadas."""
    pts = [np.array(p, float) for p in points]
    angles = []
    for k in range(len(pts) - 1):
        lo, hi = limits[k]
        best = hi
        for th in np.arange(lo, hi + 0.01, 1.0):
            tip = pts[k] + rot(axis, th) @ (pts[k + 1] - pts[k])
            start = pts[k] if k == 0 else tip          # primeira falange: encosta de lado; as seguintes: a ponta chega ao cabo
            if seg_line_dist(start, tip, cyl_c, cyl_d) <= (radius[k] if isinstance(radius, (tuple, list)) else radius):
                best = th
                break
        R = rot(axis, best)
        for j in range(k + 1, len(pts)):
            pts[j] = pts[k] + R @ (pts[j] - pts[k])
        angles.append(float(best))
    return angles, pts


def fit(rig, shape, weapon_scale, hand_verts=None, diagonal=42.0, finger=None, seat=0.98, back=0.15, along=0.5,
        thumb_at=(165.0, 125.0, 90.0), thumb_out=(1.0, 1.3, 2.2), tip_in=0.6, log=None, side="Right"):
    """Encaixa a arma na mao direita do rig. shape: weapon_shape(); weapon_scale: escala do no da arma (no mundo).
    diagonal: graus que o cabo cruza a palma (0 = punho de martelo); finger: meia espessura do dedo (m do modelo);
    seat/back: onde o eixo do cabo fica em relacao a linha dos nos dos dedos (em raios cabo+dedo): para fora da palma e
    para o lado do punho; thumb_at: em que ponto da volta do cabo o polegar pousa (graus; 90 = lado de fora da palma,
    180 = lado do punho), um por falange; thumb_out: a que distancia do cabo (em espessuras de dedo); tip_in: quanto
    as falanges da ponta dos dedos apertam (1 = so encostam). side: "Right" ou "Left" (a mao esquerda e o espelho: os
    dedos fecham girando no sentido contrario). Devolve 'world' (matriz 4x4 da arma no mundo do descanso), 'blade0',
    'edge0' (rumo do fio), 'curls', 'info', 'center' (eixo do cabo no meio da mao)."""
    from rig import swing
    ar = rig.arm[side]
    f, a, n = ar["fh"], ar["ah"], ar["nh"]
    wa = a if side == "Right" else -a                            # eixo em que os dedos fecham
    H = rig.rest(side + "Hand")
    P = lambda nm: rig.rest(side + "Hand" + nm)
    size = np.linalg.norm(P("Middle1") - H)                      # tamanho da mao (punho ate o no do dedo medio)
    r = shape["grip_radius"] * weapon_scale
    if finger is None:
        finger = 0.075 * size
    d = np.radians(diagonal)
    b = unit(np.cos(d) * a + np.sin(d) * f)                      # lamina: lado do polegar, puxando para os dedos
    e = unit(np.cos(d) * f - np.sin(d) * a)                      # fio: no rumo dos nos dos dedos
    R = r + finger
    knuck = 0.25 * sum(P(k + "1") for k in FINGERS)              # meio da linha dos nos
    # eixo do cabo: no canto entre a palma e a primeira falange, logo acima (lado de fora da palma) da linha dos nos
    c = knuck + n * (R * seat) - e * (R * back)
    # dedos
    curls, info = {}, {}
    for k in FINGERS:
        pts = [P(k + str(i)) for i in range(1, 5)]
        ang, _ = wrap(pts, wa, c, b, (R, r + finger * tip_in, r + finger * tip_in), [(-30, 95), (0, 110), (0, 95)])
        acc = np.eye(3)
        for i, th in enumerate(ang):
            acc = rot(wa, th) @ acc
            curls["%sHand%s%d" % (side, k, i + 1)] = acc.copy()
        curls["%sHand%s4" % (side, k)] = acc.copy()
        info[k] = ang
    # polegar: fecha pelo outro lado, em diagonal no rumo da ponta do indicador. Cada falange vai ate um ponto da volta
    # do cabo (angulo medido do fio para o lado de fora da palma): a primeira pousa no cabo, as duas ultimas passam por
    # cima da ponta dos dedos
    tp = [P("Thumb" + str(i)) for i in range(1, 5)]
    cur = tp[0].copy()
    acc = np.eye(3)
    tang = []
    for i in range(3):
        L = np.linalg.norm(tp[i + 1] - tp[i])
        ta = np.radians(thumb_at[i])
        q = c + (e * np.cos(ta) + n * np.sin(ta)) * (r + finger * thumb_out[i])       # ponto na volta, no plano do eixo
        ax_cur = np.dot(cur - c, b)
        flat = q - (cur - b * ax_cur)                                                   # caminho no plano atravessado
        dflat = np.linalg.norm(flat)
        adv = np.sqrt(max(L * L - dflat * dflat, 0.0))
        want = unit(flat + b * adv) if dflat <= L else unit(flat + b * (0.25 * L))
        S = swing(acc @ (tp[i + 1] - tp[i]), want)
        acc = S @ acc
        curls["%sHandThumb%d" % (side, i + 1)] = acc.copy()
        tang.append(angle(tp[i + 1] - tp[i], want))
        cur = cur + want * L
    curls["%sHandThumb4" % side] = acc.copy()
    info["Thumb"] = tang
    # matriz da arma no mundo do descanso: Y dela = lamina, o eixo largo = fio, o meio do cabo no meio dos quatro dedos
    ax, ed = shape["axis"], shape["edge"]
    ed = unit(ed - ax * np.dot(ed, ax))
    third = np.cross(ax, ed)
    L = np.column_stack([ax, ed, third])                         # eixos da arma (local)
    Wd = np.column_stack([b, e, np.cross(b, e)])                 # onde eles devem ficar (mundo)
    Rw = Wd @ L.T
    g0, g1 = shape["grip"]
    grip_mid_local = shape["origin"] + ax * (g0 + (g1 - g0) * along)
    M = np.eye(4)
    M[:3, :3] = Rw * weapon_scale
    M[:3, 3] = c - (Rw * weapon_scale) @ grip_mid_local
    info.update(finger=finger, radius=r, size=size, grip_len=(g1 - g0) * weapon_scale, beta=angle(b, f), diagonal=diagonal)
    if log:
        log("pegada: mao %.1f cm, dedo %.2f cm, raio do cabo %.2f cm, empunhadura %.1f cm; cabo cruza a palma a %.0f graus (lamina a %.0f graus do rumo da mao); dedos %s" % (
            size * 180, finger * 180, r * 180, info["grip_len"] * 180, diagonal, info["beta"],
            {k: [round(x) for x in v] for k, v in info.items() if k in FINGERS + ("Thumb",)}))
    return {"world": M, "blade0": b, "edge0": e, "curls": curls, "info": info, "center": c}
