# -*- coding: utf-8 -*-
"""Mede um heroi .glb clipe a clipe, sem Blender (rodada 168).

    python medir.py <heroi.glb> [--json saida.json] [--clipes Idle,Walk,...] [--quadros]

Tudo sai em medidas do JOGO (o modelo tem 1 m e o jogo usa 1,8 m): centimetros e graus.
  joelho      angulo quadril-joelho-tornozelo (180 = perna reta) e para onde o joelho dobra (frente +)
  cotovelo    angulo ombro-cotovelo-punho
  braco       abertura: angulo do braco com a vertical, visto de frente (para fora +)
  punho       dobra da mao em relacao ao antebraco: angulo entre o eixo do antebraco e o rumo punho->no do dedo medio
              (no descanso do Dark Knight ja sao 5,7 e 7,7 graus). A torcao do antebraco nao entra nesta conta.
  tronco      inclinacao quadril->pescoco (para a frente +), tomando o descanso do modelo como em pe reto
  olhar       inclinacao do rosto (para baixo -), tomando o descanso do modelo como olhar reto
  pes         altura da sola (ponto mais baixo da malha de cada pe) e quanto o pe anda enquanto esta no chao
  passo       andar/correr: velocidade com que o pe de apoio vai para tras x a velocidade que o jogo espera do clipe
  arma        inclinacao da lamina (para baixo -), distancia do eixo do cabo ao centro da palma, quanto da volta do
              cabo a mao cobre e se algum vertice da mao entra no cabo
"""
import json
import sys

import numpy as np

from glb import Glb, Skeleton
from pegada import weapon_shape

SCALE = 1.8          # o jogo escala o modelo de 1 m para 1,8 m
FPS = 30
RUN_CLIP_SPEED, WALK_CLIP_SPEED = 4.5, 2.2       # o que o jogo conta para o hero_knight.glb (Game.Players.cs, ClipSpeedsOf; m/s no tamanho do jogo)
UP = np.array([0.0, 1.0, 0.0])
FWD = np.array([1.0, 0.0, 0.0])
RIGHT = np.array([0.0, 0.0, 1.0])


def unit(v):
    n = np.linalg.norm(v)
    return v / n if n > 1e-12 else v


def angle(a, b):
    return float(np.degrees(np.arccos(np.clip(np.dot(unit(a), unit(b)), -1, 1))))


class Hero:
    def __init__(self, path):
        self.g = Glb(path)
        self.sk = Skeleton(self.g)
        self.clips = self.g.clips()
        sk = self.sk
        # malhas com pele, juntas num conjunto so (o corpo-base se houver, senao o set 0)
        nodes = [i for i, nd in enumerate(self.g.doc["nodes"]) if "mesh" in nd and "skin" in nd]
        body = [i for i in nodes if self.g.doc["nodes"][i]["name"].startswith("Body_")]
        if not body:
            body = [i for i in nodes if self.g.doc["nodes"][i]["name"].startswith("Set0_")] or nodes
        P, J, W = [], [], []
        for n in body:
            p, j, w = self.g.mesh_data(n)
            P.append(p); J.append(j); W.append(w)
        self.P, self.J, self.W = np.concatenate(P), np.concatenate(J), np.concatenate(W)
        dom = self.J[np.arange(len(self.J)), self.W.argmax(1)]
        name = np.array(sk.names)[dom]
        self.foot_mask = {s: np.isin(name, [s + "Foot", s + "ToeBase", s + "Toe_End"]) for s in ("Left", "Right")}
        self.hand_mask = {s: np.array([n.startswith(s + "Hand") for n in name]) for s in ("Left", "Right")}
        rest = sk.bind_world
        self.rest = rest
        self.head_fwd_local = rest[sk.index["Head"], :3, :3].T @ FWD
        self.rest_wrist = {s: self._wrist(rest, s) for s in ("Left", "Right")}
        sp = sk.pos(rest, "Neck") - sk.pos(rest, "Hips")
        self.rest_trunk = float(np.degrees(np.arctan2(sp[0], sp[1])))     # a coluna do modelo em pe (descanso) conta como 0
        self.weapon = None
        wn = self.g.find_nodes("Weapon_")
        if wn:
            try:
                self.weapon = self._weapon(wn[0])
            except ValueError:            # cajado, cetro, arco: sem guarda, as medidas de pegada ficam de fora
                self.weapon = None

    # -------------------------------------------------------------- arma
    def _weapon(self, node):
        par = self.g.parents()
        bone = par.get(node)
        local = self.g.node_local(node)
        P, _, _ = self.g.mesh_data(node)
        w = weapon_shape(P)
        w.update(node=node, bone=self.sk.nodes.index(bone), local=local)
        return w

    def weapon_world(self, world):
        w = self.weapon
        M = world[w["bone"]] @ w["local"]
        o = M[:3, :3] @ w["origin"] + M[:3, 3]
        ax = M[:3, :3] @ w["axis"]
        s = np.linalg.norm(ax)
        return o, ax / s, s

    # -------------------------------------------------------------- medidas de um quadro
    def _wrist(self, world, s):
        sk = self.sk
        fore = sk.pos(world, s + "Hand") - sk.pos(world, s + "ForeArm")
        hand = sk.pos(world, s + "HandMiddle1") - sk.pos(world, s + "Hand")
        return unit(fore), unit(hand)

    def frame(self, world, skinned=None):
        sk = self.sk
        p = lambda n: sk.pos(world, n)
        m = {}
        hips = p("Hips")
        body_fwd = unit((world[sk.index["Hips"], :3, :3] @ (self.rest[sk.index["Hips"], :3, :3].T @ FWD)) * np.array([1, 0, 1]))
        body_right = unit(np.cross(body_fwd, UP))
        m["hips_y"] = hips[1] * SCALE * 100
        for s, sign in (("Left", -1.0), ("Right", 1.0)):
            hip, knee, ank = p(s + "UpLeg"), p(s + "Leg"), p(s + "Foot")
            m["joelho_" + s] = angle(hip - knee, ank - knee)
            mid = hip + (ank - hip) * np.dot(knee - hip, ank - hip) / max(np.dot(ank - hip, ank - hip), 1e-9)
            m["joelho_frente_" + s] = float(np.dot(knee - mid, body_fwd)) * SCALE * 100
            sh, el, wr = p(s + "Arm"), p(s + "ForeArm"), p(s + "Hand")
            m["cotovelo_" + s] = angle(sh - el, wr - el)
            d = unit(el - sh)
            out = np.dot(d, body_right) * sign
            m["braco_" + s] = float(np.degrees(np.arctan2(out, -d[1])))
            m["braco_frente_" + s] = float(np.degrees(np.arctan2(np.dot(d, body_fwd), -d[1])))
            f, h = self._wrist(world, s)
            # dobra do punho descontando a do descanso: gira a mao do descanso junto com o antebraco e compara
            fr, hr = self.rest_wrist[s]
            R = world[sk.index[s + "ForeArm"], :3, :3] @ self.rest[sk.index[s + "ForeArm"], :3, :3].T
            R = R / np.cbrt(np.linalg.det(R))
            m["punho_rel_" + s] = angle(R @ hr, h)       # medida antiga: mistura a torcao do antebraco na conta
            m["punho_" + s] = angle(f, h)
            m["tornozelo_y_" + s] = ank[1] * SCALE * 100
            m["pe_x_" + s], m["pe_z_" + s] = ank[0] * SCALE * 100, ank[2] * SCALE * 100
            m["dedo_x_" + s] = p(s + "ToeBase")[0] * SCALE * 100
            m["dedo_y_" + s] = p(s + "ToeBase")[1] * SCALE * 100
            if skinned is not None:
                m["sola_" + s] = float(skinned[self.foot_mask[s]][:, 1].min()) * SCALE * 100
        m["pes_dist"] = float(np.linalg.norm((p("LeftFoot") - p("RightFoot")) * np.array([1, 0, 1]))) * SCALE * 100
        spine = p("Neck") - hips
        m["tronco"] = float(np.degrees(np.arctan2(np.dot(spine, body_fwd), spine[1]))) - self.rest_trunk
        m["tronco_lado"] = float(np.degrees(np.arctan2(np.dot(spine, body_right), spine[1])))
        look = world[sk.index["Head"], :3, :3] @ self.head_fwd_local
        look = unit(look)
        m["olhar"] = float(np.degrees(np.arcsin(np.clip(look[1], -1, 1))))
        m["olhar_lado"] = float(np.degrees(np.arctan2(np.dot(look, body_right), np.dot(look, body_fwd))))
        if self.weapon is not None:
            o, ax, s = self.weapon_world(world)
            w = self.weapon
            m["lamina"] = float(np.degrees(np.arcsin(np.clip(ax[1], -1, 1))))
            m["lamina_antebraco"] = angle(ax, unit(p("RightHand") - p("RightForeArm")))
            tip = o + ax * w["tip"] * s
            m["ponta_y"] = tip[1] * SCALE * 100
            m["ponta_x"], m["ponta_z"] = tip[0] * SCALE * 100, tip[2] * SCALE * 100
            g0, g1 = o + ax * w["grip"][0] * s, o + ax * w["grip"][1] * s
            palm = 0.5 * (p("RightHand") + p("RightHandMiddle1"))
            q = palm - g0
            along = np.dot(q, ax)
            m["cabo_palma"] = float(np.linalg.norm(q - ax * along)) * SCALE * 100          # eixo do cabo ao centro da palma
            m["cabo_ao_longo"] = float((along / max(np.linalg.norm(g1 - g0), 1e-9)))         # 0 = pomo, 1 = guarda
            if skinned is not None:
                hv = skinned[self.hand_mask["Right"]]
                rel = hv - g0
                al = rel @ ax
                rad = rel - np.outer(al, ax)
                dist = np.linalg.norm(rad, axis=1)
                inside = (al > -0.004) & (al < np.linalg.norm(g1 - g0) + 0.004)
                gr = w["grip_radius"] * s
                m["mao_dentro_cabo"] = float(max(0.0, gr - dist[inside].min())) * SCALE * 100 if inside.any() else 0.0
                near = inside & (dist < gr + 0.014)
                if near.sum() >= 3:
                    e1 = unit(np.cross(ax, UP if abs(ax[1]) < 0.9 else FWD))
                    e2 = np.cross(ax, e1)
                    ang = np.degrees(np.arctan2(rad[near] @ e2, rad[near] @ e1))
                    bins = np.zeros(36, bool)
                    bins[((ang + 180) // 10).astype(int) % 36] = True
                    m["mao_volta"] = float(bins.sum() * 10)
                else:
                    m["mao_volta"] = 0.0
        return m

    def clip_frames(self, name, fps=FPS, skin=True):
        clip = self.clips[name]
        length = max(tr[path][0][-1] for tr in clip.values() for path in tr)
        n = int(round(length * fps))
        rows = []
        for k in range(n + 1):
            t = min(k / fps, length)
            world = self.sk.fk(self.sk.sample(clip, t))
            sv = self.sk.skin(world, self.P, self.J, self.W) if skin else None
            row = self.frame(world, sv)
            row["t"] = t
            rows.append(row)
        return length, rows


def stance_stats(rows, length, loop):
    """Pe no chao: quanto anda no plano enquanto apoia e com que velocidade vai para tras (clipes de andar)."""
    out = {}
    dt = rows[1]["t"] - rows[0]["t"]
    for s in ("Left", "Right"):
        sole = np.array([r.get("sola_" + s, r["tornozelo_y_" + s]) for r in rows])
        toe = np.array([r["dedo_y_" + s] for r in rows])
        ank = np.array([r["tornozelo_y_" + s] for r in rows])
        x = np.array([r["pe_x_" + s] for r in rows]); z = np.array([r["pe_z_" + s] for r in rows])
        tx = np.array([r["dedo_x_" + s] for r in rows])
        ground = (sole < sole.min() + 1.5) & ((ank < ank.min() + 3.0) | (toe < toe.min() + 1.5))
        d = np.hypot(np.diff(x), np.diff(z))
        both = ground[1:] & ground[:-1]
        out["apoio_quadros_" + s] = int(ground.sum())
        out["desliza_" + s] = float(d[both].sum())                      # cm andados com o pe no chao
        # a junta dos dedos e o ponto que fica parado no chao do meio do apoio ate o pe sair (o calcanhar ja pode ter
        # subido): e nela que se mede a velocidade do apoio. Enquanto so o calcanhar toca, ela ainda esta no ar.
        flat = toe < toe.min() + 0.5
        bf = flat[1:] & flat[:-1]
        v = -np.diff(tx)[bf] / dt / 100
        out["vel_apoio_" + s] = float(v.mean()) if bf.sum() >= 2 else float("nan")
        out["vel_apoio_min_max_" + s] = (float(v.min()), float(v.max())) if bf.sum() >= 2 else (float("nan"),) * 2
        out["sola_min_" + s], out["sola_max_" + s] = float(sole.min()), float(sole.max())
        out["passo_x_" + s] = float(x.max() - x.min())
    return out


def summarize(hero, name, per_frame=False):
    length, rows = hero.clip_frames(name)
    loop = name in ("Idle", "Walk", "Run")
    keys = [k for k in rows[0] if k != "t"]
    stat = {k: (float(np.min([r[k] for r in rows])), float(np.mean([r[k] for r in rows])), float(np.max([r[k] for r in rows]))) for k in keys}
    st = stance_stats(rows, length, loop)
    res = {"duracao": length, "quadros": len(rows), "primeiro": rows[0], "ultimo": rows[-1], "faixa": stat, "apoio": st}
    if per_frame:
        res["linhas"] = rows
    return res


def show(name, r):
    f = r["faixa"]
    rng = lambda k: "%6.1f %6.1f %6.1f" % f[k] if k in f else "   -      -      -  "
    print("== %-11s %.3f s, %d quadros" % (name, r["duracao"], r["quadros"]))
    print("   (min med max)   joelho E %s | D %s   dobra p/ frente (cm, min) E %.1f D %.1f" % (rng("joelho_Left"), rng("joelho_Right"), f["joelho_frente_Left"][0], f["joelho_frente_Right"][0]))
    print("                   cotovelo E %s | D %s" % (rng("cotovelo_Left"), rng("cotovelo_Right")))
    print("                   braco fora E %s | D %s   p/ frente E %s | D %s" % (rng("braco_Left"), rng("braco_Right"), rng("braco_frente_Left"), rng("braco_frente_Right")))
    print("                   punho E %s | D %s" % (rng("punho_Left"), rng("punho_Right")))
    print("                   tronco %s   olhar %s   quadril (cm) %s   pes afastados (cm) %s" % (rng("tronco"), rng("olhar"), rng("hips_y"), rng("pes_dist")))
    a = r["apoio"]
    print("                   sola (cm) E %.1f..%.1f D %.1f..%.1f   pe no chao: E %d q, anda %.1f cm | D %d q, anda %.1f cm" % (
        a["sola_min_Left"], a["sola_max_Left"], a["sola_min_Right"], a["sola_max_Right"], a["apoio_quadros_Left"], a["desliza_Left"], a["apoio_quadros_Right"], a["desliza_Right"]))
    if name in ("Walk", "Run"):
        want = WALK_CLIP_SPEED if name == "Walk" else RUN_CLIP_SPEED
        print("                   pe de apoio vai para tras a E %.2f D %.2f m/s (faixa E %.2f..%.2f, D %.2f..%.2f); o jogo conta com %.2f m/s -> desliza %.0f%% / %.0f%%" % (
            a["vel_apoio_Left"], a["vel_apoio_Right"], *a["vel_apoio_min_max_Left"], *a["vel_apoio_min_max_Right"], want,
            100 * (a["vel_apoio_Left"] / want - 1), 100 * (a["vel_apoio_Right"] / want - 1)))
    if "lamina" in f:
        print("                   lamina %s (graus, baixo -)   lamina x antebraco %s   ponta a %s cm do chao" % (rng("lamina"), rng("lamina_antebraco"), rng("ponta_y")))
        print("                   cabo ao centro da palma %s cm, posicao no cabo %.2f (0 pomo, 1 guarda)   mao cobre %s graus da volta   mao dentro do cabo ate %.2f cm" % (
            rng("cabo_palma"), f["cabo_ao_longo"][1], rng("mao_volta") if "mao_volta" in f else "-", f["mao_dentro_cabo"][2] if "mao_dentro_cabo" in f else -1))


def main():
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    opts = {a.split("=")[0]: (a.split("=", 1)[1] if "=" in a else True) for a in sys.argv[1:] if a.startswith("--")}
    hero = Hero(args[0])
    names = opts["--clipes"].split(",") if "--clipes" in opts else list(hero.clips)
    if hero.weapon:
        w = hero.weapon
        sc = np.linalg.norm(w["local"][:3, 0])
        print("arma: no %s preso a %s; comprimento %.1f cm, empunhadura %.1f cm de comprimento e %.2f cm de raio (medidas do jogo)" % (
            hero.g.doc["nodes"][w["node"]]["name"], hero.sk.names[w["bone"]], (w["tip"] - w["pommel"]) * sc * SCALE * 100,
            (w["grip"][1] - w["grip"][0]) * sc * SCALE * 100, w["grip_radius"] * sc * SCALE * 100))
    rw = hero.sk.bind_world
    print("descanso: punho (mao x antebraco) E %.1f D %.1f graus" % (angle(*hero.rest_wrist["Left"]), angle(*hero.rest_wrist["Right"])))
    allr = {}
    for n in names:
        if n not in hero.clips:
            continue
        r = summarize(hero, n, per_frame="--quadros" in opts)
        show(n, r)
        allr[n] = r
    if "--json" in opts:
        json.dump(allr, open(opts["--json"], "w", encoding="utf-8"), indent=1, default=lambda o: float(o))


if __name__ == "__main__":
    main()
