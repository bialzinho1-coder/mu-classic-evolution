# -*- coding: utf-8 -*-
"""Medidas de movimento do heroi (rodada 168, segunda volta), em medidas do JOGO (modelo x1,8; cm e graus).

    python medir2.py <heroi.glb> [--clipes=Idle,Walk,Run,Attack] [--andar=2.2] [--correr=4.5] [--fps=60] [--json=arq]

Completa medir.py com o que o critico cobrou na rodada 168:
  Idle      amplitude (max-min) do peito (Spine2) em altura, do quadril de lado, da ponta da espada (maior distancia
            entre dois quadros), da cabeca para os lados (olhar), do punho esquerdo; estimativa em pixels na camera
            do jogo (cerca de 0,64 px por cm)
  Walk/Run  distancia lateral entre os tornozelos (min..max), giro dos ombros e da bacia (amplitude e o giro do peito
            sobre a bacia), sobe-e-desce da cabeca/peito/ombros, percurso de cada mao no ciclo, correlacao e atraso
            do braco com a perna oposta, inclinacao do tronco (quadril->pescoco), olhar, cadencia (passos/min) na
            velocidade do jogo e escorregao de cada apoio (o pe no chao, com o corpo andando na velocidade do jogo)
  golpes    por quadro: pe da frente (x), tronco (inclinacao), joelhos, altura do quadril, ponta da espada
"""
import json
import sys

import numpy as np

from medir import Hero, SCALE, angle, unit

PX_PER_CM = 0.64
CM = SCALE * 100


def frames(hero, name, fps):
    clip = hero.clips[name]
    length = max(tr[path][0][-1] for tr in clip.values() for path in tr)
    n = int(round(length * fps))
    out = []
    for k in range(n + 1):
        t = min(k / fps, length)
        out.append((t, hero.sk.fk(hero.sk.sample(clip, t))))
    return length, out


def yaw_of(v):
    """Giro (graus, + = para a esquerda) de uma linha esquerda->direita no chao (descanso = +Z)."""
    return float(np.degrees(np.arctan2(v[0], v[2])))


def tip(hero, W):
    o, ax, s = hero.weapon_world(W)
    return o + ax * hero.weapon["tip"] * s


def idle(hero, name, fps):
    sk = hero.sk
    L, F = frames(hero, name, fps)
    p = lambda W, n: sk.pos(W, n) * CM
    chest = np.array([p(W, "Spine2") for _, W in F]); hips = np.array([p(W, "Hips") for _, W in F])
    head = np.array([p(W, "Head") for _, W in F]); sh = np.array([0.5 * (p(W, "LeftArm") + p(W, "RightArm")) for _, W in F])
    tp = np.array([tip(hero, W) * CM for _, W in F]) if hero.weapon else None
    rows = [hero.frame(W) for _, W in F]
    look = np.array([r["olhar_lado"] for r in rows]); lookv = np.array([r["olhar"] for r in rows])
    wl = np.array([r["punho_Left"] for r in rows])
    hl = np.array([p(W, "LeftHand") for _, W in F]); hr = np.array([p(W, "RightHand") for _, W in F])
    def span(a):
        return float(max(np.linalg.norm(a[i] - a[j]) for i in range(0, len(a), 3) for j in range(0, len(a), 3)))
    r = {"peito_altura": float(np.ptp(chest[:, 1])), "ombros_altura": float(np.ptp(sh[:, 1])),
         "quadril_lado": float(np.ptp(hips[:, 2])), "quadril_altura": float(np.ptp(hips[:, 1])),
         "cabeca_lado_cm": float(np.ptp(head[:, 2])), "olhar_lado_graus": float(np.ptp(look)), "olhar_baixo": (float(lookv.min()), float(lookv.max())),
         "ponta_espada": span(tp) if tp is not None else 0.0, "mao_E": span(hl), "mao_D": span(hr),
         "punho_E": (float(wl.min()), float(wl.max())),
         "joelho_E": (float(min(r_["joelho_Left"] for r_ in rows)), float(max(r_["joelho_Left"] for r_ in rows))),
         "joelho_D": (float(min(r_["joelho_Right"] for r_ in rows)), float(max(r_["joelho_Right"] for r_ in rows))),
         "tronco": (float(min(r_["tronco"] for r_ in rows)), float(max(r_["tronco"] for r_ in rows))),
         "pes_dist": float(np.mean([r_["pes_dist"] for r_ in rows]))}
    r["px"] = {k: r[k] * PX_PER_CM for k in ("peito_altura", "quadril_lado", "ponta_espada", "cabeca_lado_cm")}
    return r


def gait(hero, name, fps, speed):
    sk = hero.sk
    L, F = frames(hero, name, fps)
    F = F[:-1]                                   # o ultimo quadro e o primeiro de novo
    n = len(F)
    dt = 1.0 / fps
    p = lambda W, k: sk.pos(W, k) * CM
    A = {k: np.array([p(W, k) for _, W in F]) for k in ("Hips", "Spine2", "Head", "LeftShoulder", "RightShoulder", "LeftArm", "RightArm",
                                                       "LeftUpLeg", "RightUpLeg", "LeftFoot", "RightFoot", "LeftHand", "RightHand",
                                                       "LeftToeBase", "RightToeBase", "Neck")}
    rows = [hero.frame(W) for _, W in F]
    sho = np.array([yaw_of(a) for a in A["RightArm"] - A["LeftArm"]])
    pel = np.array([yaw_of(a) for a in A["RightUpLeg"] - A["LeftUpLeg"]])
    lat = np.abs(A["RightFoot"][:, 2] - A["LeftFoot"][:, 2])
    def path(a):
        d = np.diff(np.vstack([a, a[:1]]), axis=0)
        return float(np.linalg.norm(d, axis=1).sum())
    # braco x perna oposta: mao (a frente do quadril) contra o pe oposto (a frente do quadril)
    def corr(h, f):
        h = h - h.mean(); f = f - f.mean()
        best = max(range(n), key=lambda s: float(np.dot(np.roll(h, -s), f)))
        c0 = float(np.dot(h, f) / (np.linalg.norm(h) * np.linalg.norm(f) + 1e-9))
        lag = best if best <= n // 2 else best - n
        return c0, lag / fps
    cl = corr(A["LeftHand"][:, 0] - A["Hips"][:, 0], A["RightFoot"][:, 0] - A["Hips"][:, 0])
    cr = corr(A["RightHand"][:, 0] - A["Hips"][:, 0], A["LeftFoot"][:, 0] - A["Hips"][:, 0])
    # escorregao: o corpo anda a 'speed' (m/s) no jogo; o pe que esta no chao deve ficar parado no mundo
    slip = {}
    for s in ("Left", "Right"):
        toe = A[s + "ToeBase"]; ank = A[s + "Foot"]
        sole = np.array([r.get("sola_" + s, r["tornozelo_y_" + s]) for r in rows])
        ty = toe[:, 1]
        on = ty < ty.min() + 0.6                  # a junta dos dedos no chao: o pe apoiado
        x = toe[:, 0] + speed * 100 * np.arange(n) * dt
        # trechos contiguos (com volta do ciclo)
        idx = np.where(on)[0]
        runs, cur = [], []
        for i in range(2 * n):
            j = i % n
            if on[j]:
                cur.append(i)
            elif cur:
                runs.append(cur); cur = []
        seen, worst = set(), 0.0
        for rr in runs:
            key = tuple(sorted(set(i % n for i in rr)))
            if key in seen or len(rr) < 2:
                continue
            seen.add(key)
            xs = np.array([toe[i % n, 0] + speed * 100 * i * dt for i in rr])
            zs = np.array([toe[i % n, 2] for i in rr])
            worst = max(worst, float(np.hypot(np.ptp(xs), np.ptp(zs))))
        slip[s] = {"escorrega_cm": worst, "quadros_apoio": int(on.sum())}
    # cadencia no jogo: o jogo toca o clipe a (velocidade real / velocidade do clipe) = 1,0x na velocidade de projeto
    cad = 2 * 60.0 / L
    # voo: quadros em que nenhum pe toca (sola acima de 1,5 cm do minimo)
    sl = np.array([[r["tornozelo_y_Left"], r["tornozelo_y_Right"]] for r in rows])
    toes = np.column_stack([A["LeftToeBase"][:, 1], A["RightToeBase"][:, 1]])
    air = int(np.sum((sl[:, 0] > sl[:, 0].min() + 1.5) & (sl[:, 1] > sl[:, 1].min() + 1.5) & (toes[:, 0] > toes[:, 0].min() + 1.5) & (toes[:, 1] > toes[:, 1].min() + 1.5)))
    r = {"duracao": L, "cadencia_passos_min": cad,
         "tornozelos_lado": (float(lat.min()), float(lat.max())),
         "tornozelos_lado_passagem": float(lat[np.argmin(np.abs(A["RightFoot"][:, 0] - A["LeftFoot"][:, 0]))]),
         "ombros_giro": float(np.ptp(sho)), "bacia_giro": float(np.ptp(pel)), "peito_sobre_bacia": float(np.ptp(sho - pel)),
         "sobe_desce": {k: float(np.ptp(A[k][:, 1])) for k in ("Head", "Spine2", "LeftArm", "RightArm", "Hips")},
         "mao_percurso": {"E": path(A["LeftHand"]), "D": path(A["RightHand"])},
         "braco_perna": {"E": cl, "D": cr},
         "tronco": (float(min(r_["tronco"] for r_ in rows)), float(max(r_["tronco"] for r_ in rows))),
         "olhar": (float(min(r_["olhar"] for r_ in rows)), float(max(r_["olhar"] for r_ in rows))),
         "joelho_E": (float(min(r_["joelho_Left"] for r_ in rows)), float(max(r_["joelho_Left"] for r_ in rows))),
         "punho_D_max": float(max(r_["punho_Right"] for r_ in rows)),
         "lamina": (float(min(r_["lamina"] for r_ in rows)), float(max(r_["lamina"] for r_ in rows))),
         "quadril_lado": float(np.ptp(A["Hips"][:, 2])),
         "quadros_voo": air, "escorregao": slip}
    return r


def action(hero, name, fps):
    sk = hero.sk
    L, F = frames(hero, name, fps)
    out = []
    for t, W in F:
        r = hero.frame(W)
        tp = tip(hero, W) * CM if hero.weapon else np.zeros(3)
        out.append({"t": round(t, 3), "peL_x": r["pe_x_Left"], "peR_x": r["pe_x_Right"], "quadril_x": float(sk.pos(W, "Hips")[0] * CM),
                    "quadril_y": r["hips_y"], "tronco": r["tronco"], "joelhoE": r["joelho_Left"], "joelhoD": r["joelho_Right"],
                    "ponta": [float(x) for x in tp]})
    return {"duracao": L, "quadros": out}


def main():
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    opts = {a.split("=")[0]: (a.split("=", 1)[1] if "=" in a else True) for a in sys.argv[1:] if a.startswith("--")}
    hero = Hero(args[0])
    fps = int(opts.get("--fps", 30))
    names = opts.get("--clipes", "Idle,Walk,Run").split(",")
    res = {}
    for nm in names:
        if nm not in hero.clips:
            continue
        if nm == "Idle":
            r = idle(hero, nm, fps)
            print("== Idle  peito %.2f cm (ombros %.2f) | quadril de lado %.2f, altura %.2f | ponta da espada %.1f | cabeca: olhar %.1f graus, %.1f cm"
                  " | maos E %.1f D %.1f | punho E %.1f..%.1f | joelho E %.1f..%.1f D %.1f..%.1f | tronco %.1f..%.1f | olhar %.1f..%.1f | pes %.1f cm" % (
                      r["peito_altura"], r["ombros_altura"], r["quadril_lado"], r["quadril_altura"], r["ponta_espada"], r["olhar_lado_graus"],
                      r["cabeca_lado_cm"], r["mao_E"], r["mao_D"], *r["punho_E"], *r["joelho_E"], *r["joelho_D"], *r["tronco"], *r["olhar_baixo"], r["pes_dist"]))
            print("        na camera do jogo (px): " + ", ".join("%s %.1f" % kv for kv in r["px"].items()))
        elif nm in ("Walk", "Run"):
            sp = float(opts.get("--andar" if nm == "Walk" else "--correr", 2.2 if nm == "Walk" else 4.5))
            r = gait(hero, nm, fps, sp)
            print("== %s  %.3f s -> %.0f passos/min a 1,0x (%.1f m/s) | tornozelos de lado %.1f..%.1f cm (na passagem %.1f) | voo %d quadros" % (
                nm, r["duracao"], r["cadencia_passos_min"], sp, *r["tornozelos_lado"], r["tornozelos_lado_passagem"], r["quadros_voo"]))
            print("        giro ombros %.1f, bacia %.1f, peito sobre bacia %.1f graus (pico a pico) | quadril de lado %.1f cm" % (
                r["ombros_giro"], r["bacia_giro"], r["peito_sobre_bacia"], r["quadril_lado"]))
            print("        sobe-e-desce " + ", ".join("%s %.1f" % kv for kv in r["sobe_desce"].items()))
            print("        mao percorre E %.1f D %.1f cm | braco x perna oposta: E corr %.2f atraso %.3f s, D corr %.2f atraso %.3f s" % (
                r["mao_percurso"]["E"], r["mao_percurso"]["D"], *r["braco_perna"]["E"], *r["braco_perna"]["D"]))
            print("        tronco %.1f..%.1f | olhar %.1f..%.1f | joelho E %.0f..%.0f | punho D ate %.1f | lamina %.0f..%.0f | escorrega E %.2f cm (%d q) D %.2f cm (%d q)" % (
                *r["tronco"], *r["olhar"], *r["joelho_E"], r["punho_D_max"], *r["lamina"], r["escorregao"]["Left"]["escorrega_cm"],
                r["escorregao"]["Left"]["quadros_apoio"], r["escorregao"]["Right"]["escorrega_cm"], r["escorregao"]["Right"]["quadros_apoio"]))
        else:
            r = action(hero, nm, fps)
            print("== %s %.3f s   t | pe E x | pe D x | quadril x,y | tronco | joelho E,D" % (nm, r["duracao"]))
            for q in r["quadros"]:
                print("    %.3f  %6.1f %6.1f  %6.1f %6.1f  %6.1f  %5.0f %5.0f" % (q["t"], q["peL_x"], q["peR_x"], q["quadril_x"], q["quadril_y"], q["tronco"], q["joelhoE"], q["joelhoD"]))
        res[nm] = r
    if "--json" in opts:
        json.dump(res, open(opts["--json"], "w", encoding="utf-8"), indent=1, default=float)


if __name__ == "__main__":
    main()
