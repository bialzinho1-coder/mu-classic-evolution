# -*- coding: utf-8 -*-
"""Grava as animacoes novas num heroi .glb (rodada 168). Nao usa Blender: so as animacoes e o encaixe da arma mudam;
malhas, pele, materiais e texturas sao copiados sem tocar.

    python gerar.py <entrada.glb> <saida.glb> [opcoes]

    --clipes=Idle,Walk,...   quais clipes escrever (padrao: todos os de movimentos.CLIPS)
    --base                   so o conjunto base (Idle, Walk, Run, Hit, Death): e o que vale para qualquer classe
    --manter                 os clipes do arquivo que nao forem reescritos continuam la (reamostrados a 30 q/s);
                             sem isso, so ficam os clipes escritos agora
    --sem-pegada             nao mexe no encaixe da arma nem fecha a mao nela (a mao direita fica como a esquerda)
    --pegada                 com --base: refaz o encaixe mesmo assim (os golpes antigos do arquivo vao ficar com a
                             arma torta: so use junto com golpes novos)
    --diagonal=G --escala-arma=F --dedo=M --assento=F --recuo=F --ao-longo=F --polegar=G,G,G --polegar-fora=F,F,F
                             ajustes da pegada (ver pegada.fit)
    --json=arquivo           grava o resumo (pegada, avisos de punho por clipe)

Sempre parta do ORIGINAL guardado (C:/tmp/heroi168/original), nunca de um arquivo ja regravado: o encaixe da arma e
calculado sobre o que estiver no arquivo.
Para trocar so alguns clipes do heroi do jogo sem regravar o resto (ele tem clipes que nao saem daqui: Buff2H,
SkillSpin2H, Hit2H, Death2H), use trocar_clipes.py.
"""
import json
import sys

import numpy as np

import movimentos
import pegada
from glb import Glb, Skeleton, mat_to_quat
from rig import Rig

BASE = ("Idle", "Walk", "Run", "Hit", "Death")


def body_verts(g, sk):
    nodes = [i for i, nd in enumerate(g.doc["nodes"]) if "mesh" in nd and "skin" in nd]
    body = [i for i in nodes if g.doc["nodes"][i]["name"].startswith("Body_")]
    if not body:
        body = [i for i in nodes if g.doc["nodes"][i]["name"].startswith("Set0_")] or nodes
    P, J, W = [], [], []
    for n in body:
        p, j, w = g.mesh_data(n)
        P.append(p); J.append(j); W.append(w)
    P, J, W = np.concatenate(P), np.concatenate(J), np.concatenate(W)
    name = np.array(sk.names)[J[np.arange(len(J)), W.argmax(1)]]
    return P, J, W, name


# Pegadas que nao ficam no arquivo (a arma da mao esquerda e o espadao sao presos pelo jogo, em tempo de execucao;
# um no de arma a mais no .glb apareceria como uma espada a mais em quem ja tem o jogo aberto).
TWO_HAND_RADIUS_CM = 2.8        # raio do cabo do espadao no jogo (Espada Gigante lote3_12: cabo de 5,6 cm de grossura)
# pegada propria da mao esquerda no espadao (nao o espelho da direita): o cabo cruza a palma mais reto (25 graus em vez
# de 42), porque essa mao fica embaixo, do lado do pomo, empurrando o cabo de lado; assim o punho esquerdo fica quase reto
# em pe, andando e correndo (7 a 16 graus, contra 35 a 40 no espelho) e a torcao do antebraco cabe na regra de bracos.py
TWO_HAND_LEFT_DIAGONAL = 25.0
# e o cabo um pouco mais para fora da palma e para o lado do punho (seat/back) e as pontas apertando mais (tip_in): com o
# encaixe da direita, os dedos da esquerda ficavam esticados (o primeiro no do indicador e do minimo no limite de -30)
TWO_HAND_LEFT_FIT = dict(diagonal=TWO_HAND_LEFT_DIAGONAL, seat=1.2, back=0.3, tip_in=0.3)
TWO_HAND_SPACE_CM = 0.6         # folga entre as duas maos no cabo
PREPARED_GRIP_Y = -0.40         # meio da mao no quadro das armas prontas (preparar_armas.py)


def _local_of(sk, bone, world):
    local = np.linalg.inv(sk.bind_world[sk.index[bone]]) @ world
    s = float(np.linalg.norm(local[:3, 0]))
    return {"osso": bone, "matriz": [[float(x) for x in row] for row in local],
            "translation": [float(x) for x in local[:3, 3]], "rotation": [float(x) for x in mat_to_quat(local[:3, :3] / s)], "scale": [s, s, s]}


def hand_span(rig, fit, hand_verts):
    """Quanto do cabo uma mao fechada cobre (modelo): a faixa, ao longo do cabo, da pele da mao (no descanso, com o
    cabo encaixado) que fica a menos de raio + 2,5 dedos do eixo do cabo: palma, calcanhar da mao e dedos. Como o
    cabo cruza a palma na diagonal, isso passa da largura dos nos dos dedos."""
    b, c = fit["blade0"], fit["center"]
    d = hand_verts - c
    t = d @ b
    rad = np.linalg.norm(d - np.outer(t, b), axis=1)
    near = t[rad < fit["info"]["radius"] + 2.5 * fit["info"]["finger"]]
    return float(near.max() - near.min()), float(near.min()), float(near.max())


def extra_grips(g, sk, rig, shape, scale, kw, fitR, P, dom, log):
    """Mao esquerda (espelho da direita) e pegada de duas maos. Nada disso muda o arquivo nem os clipes antigos."""
    cm = 180.0                                          # modelo (1 m) -> cm do jogo
    fitL = pegada.fit(rig, shape, scale, None, log=None, side="Left", **kw)
    rig.set_grip_left(fitL["blade0"], fitL["curls"])
    # espadao: o mesmo encaixe, num cabo mais grosso; a mao direita fica do lado da guarda e a esquerda do lado do pomo
    span, lo, hi = hand_span(rig, fitR, P[np.array([n.startswith("RightHand") for n in dom])])
    spanL = hand_span(rig, fitL, P[np.array([n.startswith("LeftHand") for n in dom])])[0]
    gap = 0.5 * (span + spanL) + TWO_HAND_SPACE_CM / cm
    unit_m = scale                                      # 1 unidade da arma = scale (modelo)
    yR = PREPARED_GRIP_Y + 0.5 * gap / unit_m
    tR = (yR - float(shape["origin"][1])) / float(shape["axis"][1])
    s2 = dict(shape, grip_radius=TWO_HAND_RADIUS_CM / cm / unit_m, grip=(tR, tR))
    tL = (yR - gap / unit_m - float(shape["origin"][1])) / float(shape["axis"][1])
    s2L = dict(s2, grip=(tL, tL))
    f2R = pegada.fit(rig, s2, scale, None, log=None, **kw)
    f2L = pegada.fit(rig, s2L, scale, None, log=None, side="Left", **dict(kw, **TWO_HAND_LEFT_FIT))
    rig.set_two_hand(f2R, f2L, gap)
    need = gap + 0.5 * (span + spanL)
    log("pegada esquerda: espelho da direita (lamina a %.0f graus do rumo da mao); duas maos: cada mao cobre %.1f cm do cabo, "
        "meios das maos a %.1f cm, cabo minimo %.1f cm (raio %.1f cm); mao esquerda no espadao com pegada propria (cabo a %.0f graus "
        "na palma)" % (fitL["info"]["beta"], span * cm, gap * cm, need * cm, TWO_HAND_RADIUS_CM, TWO_HAND_LEFT_DIAGONAL))
    return {
        "_leia": "Encaixe de arma por tipo de pegada no hero_knight.glb (gerar.py). 'matriz' = transformacao local (4x4, linhas; "
                 "a mesma coisa em translation/rotation(x,y,z,w)/scale) de um no de arma preso ao osso 'osso', no espaco do proprio osso "
                 "(o mesmo espaco do no Weapon_* do arquivo, que e filho do osso da mao direita). O no recebe a malha da arma no quadro "
                 "das armas prontas (comprimento em Y, pomo em -Y, meio da mao em y = -0,40). uma_mao_direita = o no Weapon_* do "
                 "arquivo; uma_mao_esquerda = o espelho dela na mao esquerda (clipes Dual); duas_maos_direita = o espadao na mao "
                 "direita, deslocado ao longo do cabo para a mao direita ficar do lado da guarda e a esquerda caber abaixo dela "
                 "(clipes 2H; a mao esquerda NAO segura um no: os clipes 2H levam a mao esquerda ate o cabo da arma da direita); "
                 "duas_maos_esquerda = a pegada propria da mao esquerda no cabo do espadao (nao e o espelho da direita: o cabo cruza a "
                 "palma a 25 graus em vez de 42), do lado do pomo; e a pegada que os clipes 2H usam para a mao esquerda e serve "
                 "para prender o espadao a mao esquerda se um dia for preciso.",
        "uma_mao_direita": dict(_local_of(sk, "RightHand", fitR["world"]), cabo_raio_cm=float(fitR["info"]["radius"] * cm)),
        "uma_mao_esquerda": dict(_local_of(sk, "LeftHand", fitL["world"]), cabo_raio_cm=float(fitL["info"]["radius"] * cm)),
        "duas_maos_direita": dict(_local_of(sk, "RightHand", f2R["world"]), cabo_raio_cm=TWO_HAND_RADIUS_CM),
        "duas_maos_esquerda": dict(_local_of(sk, "LeftHand", f2L["world"]), cabo_raio_cm=TWO_HAND_RADIUS_CM),
        "duas_maos": {"mao_cobre_cm": float(span * cm), "mao_esquerda_cobre_cm": float(spanL * cm),
                      "mao_direita_do_meio_ate_cm": [float(lo * cm), float(hi * cm)], "entre_meios_das_maos_cm": float(gap * cm), "cabo_minimo_cm": float(need * cm),
                      "mao_direita_y": float(yR), "mao_esquerda_y": float(yR - gap / unit_m),
                      "nota": "y = no quadro das armas prontas (1 unidade = %.3f m do jogo)" % (unit_m * 1.8)},
        "nos_do_arquivo": {"RightHand": g.doc["nodes"][sk.nodes[sk.index["RightHand"]]]["name"], "LeftHand": g.doc["nodes"][sk.nodes[sk.index["LeftHand"]]]["name"]},
    }


def build(src, opts, log=print):
    g = Glb(src)
    sk = Skeleton(g)
    P, J, W, dom = body_verts(g, sk)
    feet = {s: P[np.isin(dom, [s + "Foot", s + "ToeBase", s + "Toe_End"])] for s in ("Left", "Right")}
    rig = Rig(sk, feet)
    summary = {"arquivo": src}
    wn = g.find_nodes("Weapon_")
    par = g.parents()
    armed = False
    # Com --base os golpes antigos do arquivo continuam la, e eles foram feitos para o encaixe antigo da arma: por isso
    # o encaixe so e refeito quando todos os clipes sao escritos agora (ou se pedirem com --pegada).
    refit = "--sem-pegada" not in opts and ("--base" not in opts or "--pegada" in opts)
    shape = None
    if wn and refit and sk.names[sk.nodes.index(par[wn[0]])] == "RightHand":
        try:
            shape = pegada.weapon_shape(g.mesh_data(wn[0])[0])
        except ValueError as err:
            log("arma %s: %s (so espada com guarda por enquanto); o encaixe fica como esta" % (g.doc["nodes"][wn[0]]["name"], err))
    if shape is not None:
        node = wn[0]
        hand = sk.index["RightHand"]
        old = sk.bind_world[hand] @ g.node_local(node)
        scale = float(np.linalg.norm(old[:3, 0])) * float(opts.get("--escala-arma", 1.0))
        hv = P[np.array([n.startswith("RightHand") for n in dom])]
        kw = {}
        for opt, key in (("--diagonal", "diagonal"), ("--dedo", "finger"), ("--assento", "seat"), ("--recuo", "back"),
                         ("--ao-longo", "along"), ("--polegar", "thumb_at"), ("--polegar-fora", "thumb_out")):
            if opt in opts:
                v = [float(x) for x in str(opts[opt]).split(",")]
                kw[key] = tuple(v) if key.startswith("thumb") else v[0]
        fit = pegada.fit(rig, shape, scale, hv, log=log, **kw)
        local = np.linalg.inv(sk.bind_world[hand]) @ fit["world"]
        s = float(np.linalg.norm(local[:3, 0]))
        nd = g.doc["nodes"][node]
        nd.pop("matrix", None)
        nd["translation"] = [float(x) for x in local[:3, 3]]
        nd["rotation"] = [float(x) for x in mat_to_quat(local[:3, :3] / s)]
        nd["scale"] = [s, s, s]
        rig.set_grip(fit["blade0"], rig.arm["Right"]["fh"], fit["curls"])
        summary["pegada"] = {k: (v if not isinstance(v, np.ndarray) else v.tolist()) for k, v in fit["info"].items()}
        summary["pegadas"] = extra_grips(g, sk, rig, shape, scale, kw, fit, P, dom, log)
        armed = True
    elif wn:
        log("arma %s: fica como esta (presa a %s)" % (g.doc["nodes"][wn[0]]["name"], sk.names[sk.nodes.index(par[wn[0]])]))
    want = opts["--clipes"].split(",") if "--clipes" in opts else (list(BASE) if "--base" in opts else list(movimentos.CLIPS))
    old = g.clips()
    order = list(old) + [c for c in want if c not in old]
    clips = []
    hips = sk.nodes[sk.index["Hips"]]
    for name in order:
        if name in want and name in movimentos.CLIPS:
            spec = movimentos.CLIPS[name]
            times = movimentos.frames(spec["length"])
            rig.warn = []
            rig.begin_clip()
            Q = np.zeros((len(times), len(sk.nodes), 4))
            T = np.zeros((len(times), 3))
            miss = []
            for k, t in enumerate(times):
                pose = (spec["pose"](t, leg_len=rig.leg_len, rig=rig) if spec.get("rig") else spec["pose"](t, leg_len=rig.leg_len)) if spec.get("gait") else spec["pose"](t)
                if not armed:
                    pose.pop("blade", None)
                    pose.pop("bladeL", None)
                rig.two_hand_miss = 0.0
                D, hp = rig.solve(pose)
                miss.append(rig.two_hand_miss * 180.0)
                Q[k], T[k] = rig.locals(D, hp)
            if spec.get("loop"):
                Q[-1], T[-1] = Q[0], T[0]
            for j in range(Q.shape[1]):                   # o mesmo giro tem dois quaternions: nao deixar trocar de sinal
                for k in range(1, len(times)):
                    if np.dot(Q[k, j], Q[k - 1, j]) < 0:
                        Q[k, j] = -Q[k, j]
            tracks = {sk.nodes[j]: {"rotation": Q[:, j]} for j in range(Q.shape[1])}
            tracks[hips]["translation"] = T
            clips.append((name, times, tracks))
            summary.setdefault("clipes", {})[name] = {"duracao": times[-1], "punho_cedeu_max": max(rig.warn) if rig.warn else 0.0,
                                                      "punho_cedeu_quadros": len(rig.warn)}
            if rig.warn_left or max(miss) > 0:
                summary["clipes"][name].update(esquerda_cedeu_max=max(rig.warn_left) if rig.warn_left else 0.0, esquerda_cedeu_quadros=len(rig.warn_left),
                                               mao_esquerda_fora_do_cabo_cm=max(miss))
            log("clipe %-11s %.3f s, %d quadros%s%s%s" % (name, times[-1], len(times),
                                                     "" if not rig.warn else "; a lamina cedeu ate %.0f graus em %d quadros (punho no limite)" % (max(rig.warn), len(rig.warn)),
                                                     "" if not rig.warn_left else "; a lamina ESQUERDA cedeu ate %.0f graus em %d quadros" % (max(rig.warn_left), len(rig.warn_left)),
                                                     "" if max(miss) < 0.05 else "; a mao esquerda nao alcancou o cabo por ate %.1f cm" % max(miss)))
        elif name in old and "--manter" in opts:
            clip = old[name]
            length = max(tr[p][0][-1] for tr in clip.values() for p in tr)
            times = movimentos.frames(length)
            tracks = {}
            for j, node in enumerate(sk.nodes):
                if node not in clip:
                    continue
                tr = {}
                for path in ("rotation", "translation"):
                    if path in clip[node]:
                        ts, vs, interp = clip[node][path]
                        vals = []
                        for t in times:
                            if len(ts) == 1 or t <= ts[0]:
                                v = vs[0]
                            elif t >= ts[-1]:
                                v = vs[-1]
                            else:
                                i = int(np.searchsorted(ts, t, side="right") - 1)
                                f = 0.0 if interp == "STEP" else (t - ts[i]) / (ts[i + 1] - ts[i])
                                a, b = vs[i], vs[i + 1]
                                if path == "rotation" and np.dot(a, b) < 0:
                                    b = -b
                                v = a + (b - a) * f
                                if path == "rotation":
                                    v = v / np.linalg.norm(v)
                            vals.append(v)
                        tr[path] = np.array(vals)
                tracks[node] = tr
            clips.append((name, times, tracks))
            log("clipe %-11s mantido (%.3f s)" % (name, length))
    g.replace_animations(clips)
    g.rig = rig
    return g, summary


def main():
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    opts = {a.split("=")[0]: (a.split("=", 1)[1] if "=" in a else True) for a in sys.argv[1:] if a.startswith("--")}
    g, summary = build(args[0], opts)
    g.save(args[1])
    print("gravado:", args[1])
    if "--json" in opts:
        json.dump(summary, open(opts["--json"], "w", encoding="utf-8"), indent=1, default=float)
    if "--pegadas" in opts and "pegadas" in summary:
        json.dump(summary["pegadas"], open(opts["--pegadas"], "w", encoding="utf-8"), indent=1, default=float)


if __name__ == "__main__":
    main()
