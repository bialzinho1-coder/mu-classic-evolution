# -*- coding: utf-8 -*-
"""Mede a calca do heroi por lado (2026-12-10): estiramento das arestas, peso da perna errada e atravessamento da coxa.

    python medir_calca.py <heroi.glb> [--clipes=Walk,Run,Idle,Attack] [--malhas=Set1_Pants.005,Body_Pants] [--json=saida.json]

Unidades do arquivo (modelo de ~1 m; no jogo x1,8). Z e o lado (esquerda = Z negativo), X a frente, Y a altura.
  peso errado   vertices de perna (peso das duas pernas >= 2%) a mais de 1 cm do meio com peso da perna do outro lado
                acima de 5/15/30% (a mesma conta de Tools/Bancada/testes/validar_esqueleto.mjs)
  arestas       todas as arestas unicas dos triangulos; lado E/D quando as duas pontas estao a mais de 1 cm do meio do
                mesmo lado, "meio" nas outras; razao comprimento no quadro / no descanso; "fora" se > 1,5x ou < 0,6x;
                24 quadros por clipe em t = q*T/24. Diz o maximo, o pior quadro (o de mais arestas fora) e quantas.
  atravessa     a coxa passando para fora dos paineis da frente e de tras (ver crossing): a coxa e a casca justa da
                propria Set1_Pants (vertices a menos de 1 cm da Body_Pants no descanso, e o que aparece no jogo) e,
                como conferencia, a Body_Pants (que o jogo esconde quando a calca do conjunto esta vestida).
                Em cm do modelo; negativo = folga. Diz o maximo, o quadro e em quantos quadros passa de 0,5 cm.
"""
import json
import sys

import numpy as np

import corrigir_calca
from glb import Glb, Skeleton

LEG = ("UpLeg", "Leg", "Foot", "ToeBase", "Toe_End")
N_FRAMES = 24


def mesh(g, name):
    n = g.node_index(name)
    P, J, W = g.mesh_data(n)
    out, off = [], 0
    for p in g.doc["meshes"][g.doc["nodes"][n]["mesh"]]["primitives"]:
        out.append(g.accessor(p["indices"])[:, 0].astype(int) + off)
        off += g.doc["accessors"][p["attributes"]["POSITION"]]["count"]
    T = np.concatenate(out).reshape(-1, 3)
    E = np.unique(np.sort(np.concatenate([T[:, [0, 1]], T[:, [1, 2]], T[:, [2, 0]]]), 1), axis=0)
    return P, J, W, E


def wrong_leg(sk, P, J, W):
    iL = [sk.index["Left" + b] for b in LEG]
    iR = [sk.index["Right" + b] for b in LEG]
    wL = sum(np.where(np.isin(J[:, k], iL), W[:, k], 0) for k in range(4))
    wR = sum(np.where(np.isin(J[:, k], iR), W[:, k], 0) for k in range(4))
    z = P[:, 2]
    ok = (wL + wR >= 0.02) & (np.abs(z) >= 0.01)
    wrong = np.where(z < 0, wR, wL)
    return {s: [int((ok & side & (wrong > t)).sum()) for t in (0.05, 0.15, 0.30)]
            for s, side in (("E", z < 0), ("D", z > 0))}


def frames_of(g, sk, clip):
    c = g.clips()[clip]
    T = max(tr[p][0][-1] for tr in c.values() for p in tr)
    return [sk.fk(sk.sample(c, T * q / N_FRAMES)) for q in range(N_FRAMES)]


def stretch(sk, P, J, W, E, worlds):
    l0 = np.linalg.norm(P[E[:, 0]] - P[E[:, 1]], axis=1)
    keep = l0 > 1e-5
    E, l0 = E[keep], l0[keep]
    za, zb = P[E[:, 0], 2], P[E[:, 1], 2]
    groups = {"E": (za < -0.01) & (zb < -0.01), "D": (za > 0.01) & (zb > 0.01)}
    groups["meio"] = ~(groups["E"] | groups["D"])
    res = {k: {"max": 1.0, "min": 1.0, "pior_quadro": 0, "fora_no_pior": 0} for k in groups}
    for q, w in enumerate(worlds):
        Q = sk.skin(w, P, J, W)
        r = np.linalg.norm(Q[E[:, 0]] - Q[E[:, 1]], axis=1) / l0
        for k, m in groups.items():
            o = res[k]
            o["max"] = max(o["max"], float(r[m].max()))
            o["min"] = min(o["min"], float(r[m].min()))
            n = int(((r[m] > 1.5) | (r[m] < 0.6)).sum())
            if n > o["fora_no_pior"]:
                o["fora_no_pior"], o["pior_quadro"] = n, q
    return res


def crossing(sk, set1, inner, panel, worlds, win=0.012):
    """Quanto uma malha de dentro (a coxa) passa para fora dos paineis da frente e de tras, por lado, em cm.

    Painel = corrigir_calca.panels (so geometria de descanso). Para cada
    vertice de dentro com x de descanso > 0 (frente da coxa), os vertices do painel da frente com a mesma altura e o
    mesmo lado no quadro (+-1,2 cm em Y e em Z); atravessa = x da coxa - o x mais a frente desse painel (> 0 = a coxa
    aparece na frente do painel). Atras, o mesmo com o painel de tras e o sinal trocado. Sem painel na janela, nao conta."""
    Ps, Js, Ws = set1
    Pi, Ji, Wi = inner
    sel = (Pi[:, 1] > 0.30) & (Pi[:, 1] < 0.60) & (np.abs(Pi[:, 2]) > 0.01) & (np.abs(Pi[:, 2]) < 0.12)
    front_i = Pi[sel][:, 0] > 0
    side_i = np.where(Pi[sel][:, 2] < 0, "E", "D")
    front_p = Ps[panel][:, 0] > 0
    res = {s: {"max_cm": -99.0, "pior_quadro": 0, "quadros_acima_0_5cm": 0} for s in ("E", "D")}
    for q, w in enumerate(worlds):
        S = sk.skin(w, Ps[panel], Js[panel], Ws[panel])
        B = sk.skin(w, Pi[sel], Ji[sel], Wi[sel])
        worst = {"E": -99.0, "D": -99.0}
        for a in range(0, len(B), 300):
            b = B[a:a + 300]
            near = (np.abs(S[None, :, 1] - b[:, None, 1]) < win) & (np.abs(S[None, :, 2] - b[:, None, 2]) < win)
            fr = front_i[a:a + 300]
            outer_f = np.where(near & front_p[None], S[None, :, 0], -np.inf).max(1)
            outer_b = np.where(near & ~front_p[None], S[None, :, 0], np.inf).min(1)
            pen = np.where(fr, b[:, 0] - outer_f, outer_b - b[:, 0])
            pen = np.where(np.isfinite(pen), pen, -99.0)
            for s in ("E", "D"):
                m = side_i[a:a + 300] == s
                if m.any():
                    worst[s] = max(worst[s], float(pen[m].max()) * 100)
        for s in ("E", "D"):
            if worst[s] > res[s]["max_cm"]:
                res[s]["max_cm"], res[s]["pior_quadro"] = worst[s], q
            res[s]["quadros_acima_0_5cm"] += worst[s] > 0.5
    return res


def main():
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    opts = {a.split("=")[0]: (a.split("=", 1)[1] if "=" in a else True) for a in sys.argv[1:] if a.startswith("--")}
    g = Glb(args[0])
    sk = Skeleton(g)
    clips = str(opts.get("--clipes", "Walk,Run,Idle,Attack")).split(",")
    names = str(opts.get("--malhas", "Set1_Pants.005,Body_Pants")).split(",")
    data = {n: mesh(g, n) for n in names}
    panel, dist = corrigir_calca.panels(g)
    out = {"peso_errado": {n: wrong_leg(sk, *data[n][:3]) for n in names}, "clipes": {}}
    for n in names:
        print("%-15s peso da perna errada >5/15/30%%: E %s D %s" % (n, out["peso_errado"][n]["E"], out["peso_errado"][n]["D"]))
    for c in clips:
        worlds = frames_of(g, sk, c)
        oc = out["clipes"][c] = {}
        for n in names:
            oc[n] = stretch(sk, *data[n], worlds)
            print("%-7s %-15s " % (c, n) + " | ".join("%s: max %.2fx min %.2fx, pior quadro %d com %d fora" % (k, v["max"], v["min"], v["pior_quadro"], v["fora_no_pior"]) for k, v in oc[n].items()))
        if "Set1_Pants.005" in data and "Body_Pants" in data:
            Ps, Js, Ws = data["Set1_Pants.005"][:3]
            tube = dist < 0.010
            for nome, inner in (("casca justa da Set1", (Ps[tube], Js[tube], Ws[tube])), ("Body_Pants", data["Body_Pants"][:3])):
                r = oc.setdefault("atravessa", {})[nome] = crossing(sk, (Ps, Js, Ws), inner, panel, worlds)
                print("%-7s atravessa %-19s: " % (c, nome) + " | ".join("%s max %+.2f cm (quadro %d), %d quadros > 0,5 cm" % (s, v["max_cm"], v["pior_quadro"], v["quadros_acima_0_5cm"]) for s, v in r.items()))
    if "--json" in opts:
        json.dump(out, open(opts["--json"], "w", encoding="utf-8"), indent=1)


if __name__ == "__main__":
    main()
