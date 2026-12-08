# -*- coding: utf-8 -*-
"""Medidas dos conjuntos de clipes por tipo de arma (Dual e 2H) do heroi, com as armas prontas presas como o jogo prende.

    python medir_armas.py <heroi.glb> <pegadas.json> [--dual=lote3_06] [--doismaos=lote3_12] [--json=saida.json]

Em medidas do JOGO (modelo x1,8; cm e graus). Usa medir.Hero para joelho, cotovelo, ombro (abertura e para a frente),
punho, tronco, olhar e apoio dos pes; aqui entram as armas:
  - Dual: arma pronta na mao direita com a matriz uma_mao_direita e na esquerda com uma_mao_esquerda (pegadas.json);
  - 2H: o espadao na mao direita com duas_maos_direita; a esquerda segura o cabo da mesma arma.
Por mao: distancia do eixo do cabo ao centro da palma, onde a palma fica ao longo do cabo (y no quadro das armas
prontas; o cabo vai do pomo ate a guarda), quanto a pele da mao entra no cabo. Por arma: inclinacao da lamina
(baixo -), para onde aponta (graus em volta do corpo: 0 = frente, + = para a direita do heroi), altura da ponta.
Lamina ao corpo: menor distancia do eixo da lamina da arma de prova (as duas maos no Dual) ao corpo sem maos e antebracos.
Golpes: o instante em que a lamina cruza o alvo e a fracao do clipe (o jogo marca o impacto aos 32%).
Andar/correr: quanto o pe de apoio anda no chao e a velocidade do apoio contra a velocidade do jogo (2,2 e 4,5 m/s).
"""
import json
import sys

import numpy as np

from glb import Glb
from medir import Hero, SCALE, FWD, angle, unit, stance_stats, WALK_CLIP_SPEED, RUN_CLIP_SPEED

CM = SCALE * 100
PRONTAS = "C:/MUClassicEvolution/Documentation/Armas/producao/prontas/"
SETS = {"Dual": ("IdleDual", "WalkDual", "RunDual", "AttackDual", "AttackDual2"),
        "2H": ("Idle2H", "Walk2H", "Run2H", "Attack2H", "Attack2H2")}
# como a lamina cruza o alvo em cada golpe: "desce" = a lamina passa pela horizontal descendo; "varre" = a lamina passa
# pela frente do corpo girando no chao; "estoca" = a ponta chega o mais longe para a frente
CROSS = {"AttackDual": "desce", "AttackDual2": "estoca", "Attack2H": "desce", "Attack2H2": "varre"}


def matrix(m):
    return np.array(m, float).reshape(4, 4)


class Weapon:
    """Arma pronta: vertices no quadro dela (Y = comprimento, pomo em -Y) e o trecho do cabo."""

    def __init__(self, path):
        g = Glb(path)
        P = []
        for i, nd in enumerate(g.doc["nodes"]):
            if "mesh" in nd:
                p, _, _ = g.mesh_data(i)
                M = g.node_world(i)
                P.append(p @ M[:3, :3].T + M[:3, 3])
        self.P = np.concatenate(P)
        y = self.P[:, 1]
        self.tip = float(y.max())
        self.pommel = float(y.min())
        # perfil de 1 em 1 cm do quadro (0,95 cm do jogo): raio (90% dos vertices) em volta do eixo do cabo. O cabo e o
        # trecho continuo em volta do meio da mao (y = -0,40) com raio ate 1,25x o raio ali; o raio do cabo e a mediana.
        sel0 = np.abs(y + 0.40) < 0.06
        self.axis_xz = self.P[sel0][:, [0, 2]].mean(0)
        edges = np.arange(self.pommel, self.tip + 0.01, 0.01)
        mids = 0.5 * (edges[:-1] + edges[1:])
        rad = np.zeros(len(mids))
        for k, (a, b) in enumerate(zip(edges[:-1], edges[1:])):
            s = self.P[(y >= a) & (y < b)]
            if len(s):
                rad[k] = float(np.percentile(np.linalg.norm(s[:, [0, 2]] - self.axis_xz, axis=1), 90))
        k0 = int(np.argmin(np.abs(mids + 0.40)))
        ref = np.median(rad[max(0, k0 - 3): k0 + 4])
        i = k0
        while i > 0 and 0 < rad[i - 1] <= 1.25 * ref:
            i -= 1
        j = k0
        while j < len(mids) - 1 and 0 < rad[j + 1] <= 1.25 * ref:
            j += 1
        self.grip = (float(edges[i]), float(edges[j + 1]))
        self.grip_radius = float(np.median(rad[i: j + 1]))
        self.guard = float(mids[j + 1 + int(np.argmax(rad[j + 1: j + 40]))]) if j + 1 < len(mids) else self.tip


class Armed(Hero):
    def __init__(self, path, peg):
        super().__init__(path)
        self.peg = peg
        self.hand_bone = {s: self.sk.index[s + "Hand"] for s in ("Left", "Right")}
        nodes = [i for i, nd in enumerate(self.g.doc["nodes"]) if "mesh" in nd and "skin" in nd]
        body = [i for i in nodes if self.g.doc["nodes"][i]["name"].startswith("Body_")] or nodes
        dom = self.J[np.arange(len(self.J)), self.W.argmax(1)]
        name = np.array(self.sk.names)[dom]
        self.palm_mask = {s: np.array([n.startswith(s + "Hand") for n in name]) for s in ("Left", "Right")}

    def weapon_frame(self, world, key):
        p = self.peg[key]
        side = "Left" if p["osso"].startswith("Left") else "Right"
        return world[self.hand_bone[side]] @ matrix(p["matriz"])

    def hand_on(self, world, skinned, M, wpn, side):
        """Mao 'side' no cabo da arma de quadro M: distancia eixo-palma, y da palma no quadro da arma, pele dentro."""
        Mi = np.linalg.inv(M)
        sc = float(np.linalg.norm(M[:3, 0]))
        palm = 0.5 * (self.sk.pos(world, side + "Hand") + self.sk.pos(world, side + "HandMiddle1"))
        q = Mi[:3, :3] @ palm + Mi[:3, 3]
        d = float(np.hypot(q[0] - wpn.axis_xz[0], q[2] - wpn.axis_xz[1])) * sc * CM
        hv = skinned[self.palm_mask[side]] @ Mi[:3, :3].T + Mi[:3, 3]
        ins = (hv[:, 1] >= wpn.grip[0]) & (hv[:, 1] <= wpn.grip[1])
        r = np.hypot(hv[:, 0] - wpn.axis_xz[0], hv[:, 2] - wpn.axis_xz[1])
        pen = float(max(0.0, wpn.grip_radius - r[ins].min())) * sc * CM if ins.any() else 0.0
        return {"cabo_palma_cm": d, "palma_y": float(q[1]), "pele_dentro_do_cabo_cm": pen,
                "palma_no_cabo": bool(wpn.grip[0] - 0.02 <= q[1] <= wpn.grip[1] + 0.02)}

    def blade(self, world, M, wpn):
        o = M[:3, 3]
        ax = unit(M[:3, :3] @ np.array([0.0, 1.0, 0.0]))
        tip = M[:3, :3] @ np.array([wpn.axis_xz[0], wpn.tip, wpn.axis_xz[1]]) + o
        hips = world[self.sk.index["Hips"], :3, :3] @ (self.rest[self.sk.index["Hips"], :3, :3].T @ FWD)
        fwd = unit(hips * np.array([1, 0, 1]))
        right = unit(np.cross(fwd, np.array([0, 1.0, 0])))
        return {"lamina": float(np.degrees(np.arcsin(np.clip(ax[1], -1, 1)))),
                "lamina_rumo": float(np.degrees(np.arctan2(np.dot(ax, right), np.dot(ax, fwd)))),
                "ponta_y_cm": float(tip[1] * CM), "ponta_frente_cm": float(np.dot(tip, fwd) * CM),
                "eixo": ax, "ponta": tip}

    def blade_gap(self, sv, M, wpn):
        """Menor distancia (cm) do eixo da lamina da arma de prova (da guarda a ponta) ao corpo (sem maos e antebracos)."""
        if not hasattr(self, "_trunk_mask"):
            nm = np.array(self.sk.names)[self.J[np.arange(len(self.J)), self.W.argmax(1)]]
            self._trunk_mask = ~np.array([("Hand" in n) or ("ForeArm" in n) for n in nm])
        ys = np.linspace(wpn.guard, wpn.tip, 40)
        loc = np.stack([np.full_like(ys, wpn.axis_xz[0]), ys, np.full_like(ys, wpn.axis_xz[1])], 1)
        P = loc @ M[:3, :3].T + M[:3, 3]
        B = sv[self._trunk_mask][::3]
        return float(np.linalg.norm(P[:, None, :] - B[None, :, :], axis=2).min()) * CM

    def sideways(self, world):
        """Vista de cima: distancia lateral (cm) de cada mao e de cada ombro ao centro do quadril, medida de lado ao rumo
        do heroi (a frente do personagem, para onde ele anda; nao gira com o balanco do quadril na corrida)."""
        fwd = unit(np.asarray(FWD, float) * np.array([1, 0, 1]))
        right = unit(np.cross(fwd, np.array([0, 1.0, 0])))
        c = self.sk.pos(world, "Hips")
        out = {}
        for side, key in (("D", "Right"), ("E", "Left")):
            out["mao_" + side] = abs(float(np.dot(self.sk.pos(world, key + "Hand") - c, right))) * CM
            out["ombro_" + side] = abs(float(np.dot(self.sk.pos(world, key + "Arm") - c, right))) * CM
            out["mao_altura_" + side] = float(self.sk.pos(world, key + "Hand")[1]) * CM
        out["quadril_altura"] = float(c[1]) * CM
        return out


def frames(hero, name, fps=30):
    clip = hero.clips[name]
    length = max(tr[path][0][-1] for tr in clip.values() for path in tr)
    n = int(round(length * fps))
    for k in range(n + 1):
        t = min(k / fps, length)
        W = hero.sk.fk(hero.sk.sample(clip, t))
        yield t, length, W


def measure(hero, kind, wpn, name):
    rows = []
    for t, length, W in frames(hero, name):
        sv = hero.sk.skin(W, hero.P, hero.J, hero.W)
        r = {k: v for k, v in hero.frame(W, sv).items() if not k.startswith(("lamina", "ponta", "cabo", "mao_"))}
        r["t"] = t
        if kind == "Dual":
            MR = hero.weapon_frame(W, "uma_mao_direita")
            ML = hero.weapon_frame(W, "uma_mao_esquerda")
            r["mao_D"] = hero.hand_on(W, sv, MR, wpn, "Right")
            r["mao_E"] = hero.hand_on(W, sv, ML, wpn, "Left")
            r["arma_D"] = hero.blade(W, MR, wpn)
            r["arma_E"] = hero.blade(W, ML, wpn)
            r["arma_D"]["lamina_corpo_cm"] = hero.blade_gap(sv, MR, wpn)
            r["arma_E"]["lamina_corpo_cm"] = hero.blade_gap(sv, ML, wpn)
        else:
            MR = hero.weapon_frame(W, "duas_maos_direita")
            r["mao_D"] = hero.hand_on(W, sv, MR, wpn, "Right")
            r["mao_E"] = hero.hand_on(W, sv, MR, wpn, "Left")
            r["arma_D"] = hero.blade(W, MR, wpn)
            r["arma_D"]["lamina_corpo_cm"] = hero.blade_gap(sv, MR, wpn)
        r["lado"] = hero.sideways(W)
        rows.append(r)
    return length, rows


def rng(rows, f):
    v = np.array([f(r) for r in rows], float)
    return [round(float(v.min()), 2), round(float(v.mean()), 2), round(float(v.max()), 2)]


def crossing(rows, how, length):
    """Instante (s e fracao do clipe) em que a lamina da direita cruza o alvo."""
    ts = np.array([r["t"] for r in rows])
    if how == "estoca":
        f = np.array([r["arma_D"]["ponta_frente_cm"] for r in rows])
        k = int(np.argmax(f[: int(len(f) * 0.6)]))
        return float(ts[k]), float(ts[k] / length), "ponta mais para a frente: %.0f cm" % f[k]
    if how == "desce":
        a = np.array([r["arma_D"]["lamina"] for r in rows])
        for k in range(1, len(a)):
            if a[k - 1] > 0 >= a[k]:
                t = ts[k - 1] + (ts[k] - ts[k - 1]) * a[k - 1] / (a[k - 1] - a[k])
                return float(t), float(t / length), "lamina passa pela horizontal descendo"
        return None, None, "a lamina nao passa pela horizontal"
    a = np.array([r["arma_D"]["lamina_rumo"] for r in rows])        # varre: da direita (+) para a esquerda (-)
    for k in range(1, len(a)):
        if a[k - 1] > 0 >= a[k] and abs(a[k - 1] - a[k]) < 90:
            t = ts[k - 1] + (ts[k] - ts[k - 1]) * a[k - 1] / (a[k - 1] - a[k])
            return float(t), float(t / length), "lamina passa pela frente do corpo, da direita para a esquerda"
    return None, None, "a lamina nao passa pela frente"


def summarize(hero, kind, wpn, name):
    length, rows = measure(hero, kind, wpn, name)
    s = {"duracao_s": length, "quadros": len(rows)}
    for side, key in (("E", "Left"), ("D", "Right")):
        s["joelho_" + side] = rng(rows, lambda r: r["joelho_" + key])
        s["cotovelo_" + side] = rng(rows, lambda r: r["cotovelo_" + key])
        s["ombro_abertura_" + side] = rng(rows, lambda r: r["braco_" + key])
        s["ombro_frente_" + side] = rng(rows, lambda r: r["braco_frente_" + key])
        s["punho_" + side] = rng(rows, lambda r: r["punho_" + key])
        s["cabo_palma_cm_" + side] = rng(rows, lambda r: r["mao_" + side]["cabo_palma_cm"])
        s["palma_y_no_cabo_" + side] = rng(rows, lambda r: r["mao_" + side]["palma_y"])
        s["pele_dentro_do_cabo_cm_" + side] = rng(rows, lambda r: r["mao_" + side]["pele_dentro_do_cabo_cm"])
        s["quadros_com_palma_fora_do_cabo_" + side] = int(sum(not r["mao_" + side]["palma_no_cabo"] for r in rows))
    for w in ("arma_D", "arma_E"):
        if w in rows[0]:
            s["lamina_graus_" + w] = rng(rows, lambda r: r[w]["lamina"])
            s["lamina_rumo_graus_" + w] = rng(rows, lambda r: r[w]["lamina_rumo"])
            s["ponta_altura_cm_" + w] = rng(rows, lambda r: r[w]["ponta_y_cm"])
            s["lamina_ao_corpo_cm_" + w] = rng(rows, lambda r: r[w]["lamina_corpo_cm"])
    for side in ("D", "E"):
        s["mao_ao_centro_do_quadril_lateral_cm_" + side] = rng(rows, lambda r: r["lado"]["mao_" + side])
        s["mao_alem_da_linha_do_ombro_cm_" + side] = rng(rows, lambda r: r["lado"]["mao_" + side] - r["lado"]["ombro_" + side])
        s["mao_altura_cm_" + side] = rng(rows, lambda r: r["lado"]["mao_altura_" + side])
    s["quadril_altura_cm"] = rng(rows, lambda r: r["lado"]["quadril_altura"])
    if name == "RunDual":                 # vista de cima: quanto a lamina abre do rumo do heroi, para tras (0 = reta para tras)
        f0 = unit(np.asarray(FWD, float) * np.array([1, 0, 1]))
        r0 = unit(np.cross(f0, np.array([0, 1.0, 0])))
        for w in ("arma_D", "arma_E"):
            if w in rows[0]:
                s["lamina_abre_do_rumo_para_tras_graus_" + w] = rng(rows, lambda r: 180.0 - abs(float(np.degrees(np.arctan2(
                    np.dot(r[w]["eixo"], r0), np.dot(r[w]["eixo"], f0))))))
    s["tronco"] = rng(rows, lambda r: r["tronco"])
    s["olhar"] = rng(rows, lambda r: r["olhar"])
    if name.startswith(("Walk", "Run")):
        st = stance_stats(rows, length, True)
        want = WALK_CLIP_SPEED if name.startswith("Walk") else RUN_CLIP_SPEED
        s["pe_no_chao"] = {k: (v if not isinstance(v, tuple) else list(v)) for k, v in st.items()}
        s["velocidade_do_jogo_m_s"] = want
        s["desliza_pct"] = [round(100 * (st["vel_apoio_" + k] / want - 1), 1) for k in ("Left", "Right")]
    if name in CROSS:
        t, frac, how = crossing(rows, CROSS[name], length)
        s["cruza_alvo"] = {"t_s": t, "fracao": frac, "como": how, "impacto_do_jogo": 0.32}
        n = len(rows)
        tail = rows[int(0.42 * (n - 1)): int(0.68 * (n - 1)) + 1]     # trecho segurado
        s["segura_0_42_a_0_68"] = {"lamina_D_varia_graus": round(float(np.ptp([r["arma_D"]["lamina"] for r in tail])), 2),
                                  "ponta_D_anda_cm": round(float(max(np.linalg.norm(a["arma_D"]["ponta"] - b["arma_D"]["ponta"]) for a in tail for b in tail) * CM), 2)}
        for w in ("arma_D", "arma_E"):           # para onde as laminas ficam na pose segurada
            if w in tail[0]:
                s["segura_0_42_a_0_68"].update({
                    "lamina_graus_" + w: rng(tail, lambda r: r[w]["lamina"]),
                    "lamina_rumo_graus_" + w: rng(tail, lambda r: r[w]["lamina_rumo"]),
                    "ponta_altura_cm_" + w: rng(tail, lambda r: r[w]["ponta_y_cm"]),
                    "ponta_frente_cm_" + w: rng(tail, lambda r: r[w]["ponta_frente_cm"])})
        if "arma_E" in tail[0]:
            s["segura_0_42_a_0_68"]["angulo_entre_as_laminas_graus"] = rng(
                tail, lambda r: angle(r["arma_D"]["eixo"], r["arma_E"]["eixo"]))
    if name.startswith("Idle"):
        s["parado_t0"] = {"lamina_D": rows[0]["arma_D"]["lamina"], "lamina_rumo_D": rows[0]["arma_D"]["lamina_rumo"]}
        if "arma_E" in rows[0]:
            s["parado_t0"].update(lamina_E=rows[0]["arma_E"]["lamina"], lamina_rumo_E=rows[0]["arma_E"]["lamina_rumo"])
    return s, rows


def show(name, s):
    print("== %-11s %.3f s" % (name, s["duracao_s"]))
    for k, v in s.items():
        if k in ("duracao_s", "quadros"):
            continue
        print("   %-34s %s" % (k, v))


def main():
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    opts = {a.split("=")[0]: (a.split("=", 1)[1] if "=" in a else True) for a in sys.argv[1:] if a.startswith("--")}
    peg = json.load(open(args[1], encoding="utf-8"))
    hero = Armed(args[0], peg)
    out = {"heroi": args[0], "pegadas": args[1], "escala": "jogo (modelo x1,8), cm e graus", "conjuntos": {}}
    for kind, wname in (("Dual", opts.get("--dual", "lote3_06")), ("2H", opts.get("--doismaos", "lote3_12"))):
        wpn = Weapon(PRONTAS + wname + ".glb")
        sc = float(np.linalg.norm(matrix(peg["uma_mao_direita"]["matriz"])[:3, 0]))
        info = {"arma": wname, "comprimento_cm": (wpn.tip - wpn.pommel) * sc * CM, "cabo_y": wpn.grip,
                "cabo_cm": (wpn.grip[1] - wpn.grip[0]) * sc * CM, "cabo_raio_cm": wpn.grip_radius * sc * CM, "guarda_y": wpn.guard}
        print("%s: %s comprimento %.1f cm, cabo y %.3f..%.3f (%.1f cm), raio do cabo %.2f cm" % (
            kind, wname, info["comprimento_cm"], wpn.grip[0], wpn.grip[1], info["cabo_cm"], info["cabo_raio_cm"]))
        clips = {}
        for name in SETS[kind]:
            if name not in hero.clips:
                print("   sem clipe", name)
                continue
            s, _ = summarize(hero, kind, wpn, name)
            show(name, s)
            clips[name] = s
        out["conjuntos"][kind] = {"arma": info, "clipes": clips}
    if "--json" in opts:
        json.dump(out, open(opts["--json"], "w", encoding="utf-8"), indent=1, ensure_ascii=False,
                  default=lambda o: o.tolist() if hasattr(o, "tolist") else float(o))


if __name__ == "__main__":
    main()
