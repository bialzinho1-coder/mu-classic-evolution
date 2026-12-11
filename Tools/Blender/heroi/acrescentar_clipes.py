# -*- coding: utf-8 -*-
"""Acrescenta clipes novos a uma COPIA do heroi, sem mexer em mais nada (a receita da rodada 3 das armas, que pos
Buff2H, SkillSpin2H, Hit2H e Death2H: Documentation/Reports/2026-12-08_armas_equipadas/rodada3/geracao/gerar_2h.py).

    python acrescentar_clipes.py <entrada.glb> <saida.glb> --modulo=clipes_2h_hab [--pegadas=hero_knight.pegadas.json]
                                 [--json=resumo.json]

--modulo: o modulo (nesta pasta) com o dicionario CLIPS dos clipes novos (nome -> dict(length, pose[, gait, rig]),
          no formato de movimentos.CLIPS).

Diferente do gerar.py: o arquivo de entrada e copiado byte a byte (JSON e buffer) e os clipes novos entram no FIM
(accessors, bufferViews e animacoes acrescentados). Nada antigo e regravado: nos, pesos, malhas (o rosto novo
inclusive) e clipes ficam identicos. A pegada (mao direita, mao esquerda, duas maos) e calculada como o gerar.py
calcula, so para a cinematica inversa; o no da arma do arquivo NAO e reescrito. Confere a pegada de duas maos
calculada contra a do hero_knight.pegadas.json do projeto.
"""
import importlib
import json
import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gerar                                                   # noqa: E402
import movimentos                                              # noqa: E402
import pegada                                                  # noqa: E402
from glb import Glb, Skeleton                                   # noqa: E402
from rig import Rig                                             # noqa: E402


def rig_for(g, log):
    sk = Skeleton(g)
    P, J, W, dom = gerar.body_verts(g, sk)
    feet = {s: P[np.isin(dom, [s + "Foot", s + "ToeBase", s + "Toe_End"])] for s in ("Left", "Right")}
    rig = Rig(sk, feet)
    wn = g.find_nodes("Weapon_")
    node = wn[0]
    shape = pegada.weapon_shape(g.mesh_data(node)[0])
    hand = sk.index["RightHand"]
    old = sk.bind_world[hand] @ g.node_local(node)
    scale = float(np.linalg.norm(old[:3, 0]))
    hv = P[np.array([n.startswith("RightHand") for n in dom])]
    fit = pegada.fit(rig, shape, scale, hv, log=None)
    # a pegada recalculada tem de cair onde o no da arma ja esta (o arquivo do projeto saiu do gerar.py)
    local = np.linalg.inv(sk.bind_world[hand]) @ fit["world"]
    diff = float(np.abs(local - g.node_local(node)).max())
    rig.set_grip(fit["blade0"], rig.arm["Right"]["fh"], fit["curls"])
    peg = gerar.extra_grips(g, sk, rig, shape, scale, {}, fit, P, dom, lambda *a: None)
    return sk, rig, diff, peg


def solve_clip(sk, rig, spec):
    times = movimentos.frames(spec["length"])
    rig.warn = []
    rig.begin_clip()
    Q = np.zeros((len(times), len(sk.nodes), 4))
    T = np.zeros((len(times), 3))
    miss = []
    for k, t in enumerate(times):
        # andar e correr recebem o comprimento da perna (e o rig, quando pedem), como no gerar.py
        pose = (spec["pose"](t, leg_len=rig.leg_len, rig=rig) if spec.get("rig") else spec["pose"](t, leg_len=rig.leg_len)) if spec.get("gait") else spec["pose"](t)
        rig.two_hand_miss = 0.0
        D, hp = rig.solve(pose)
        miss.append(rig.two_hand_miss * 180.0)
        Q[k], T[k] = rig.locals(D, hp)
    for j in range(Q.shape[1]):
        for k in range(1, len(times)):
            if np.dot(Q[k, j], Q[k - 1, j]) < 0:
                Q[k, j] = -Q[k, j]
    tracks = {sk.nodes[j]: {"rotation": Q[:, j]} for j in range(Q.shape[1])}
    tracks[sk.nodes[sk.index["Hips"]]]["translation"] = T
    info = {"duracao": times[-1], "quadros": len(times), "punho_cedeu_max": max(rig.warn) if rig.warn else 0.0,
            "punho_cedeu_quadros": len(rig.warn), "esquerda_cedeu_max": max(rig.warn_left) if rig.warn_left else 0.0,
            "mao_esquerda_fora_do_cabo_cm": max(miss)}
    return times, tracks, info


def append_animations(g, clips):
    """Acrescenta animacoes no fim do buffer; nada do que ja existe muda de lugar."""
    doc = g.doc
    blob = bytearray(g.bin)
    views, accs = doc["bufferViews"], doc["accessors"]

    def add(arr, kind):
        arr = np.ascontiguousarray(arr, dtype=np.float32)
        while len(blob) % 4:
            blob.append(0)
        views.append({"buffer": 0, "byteOffset": len(blob), "byteLength": arr.nbytes})
        blob.extend(arr.tobytes())
        a = {"bufferView": len(views) - 1, "componentType": 5126, "count": int(arr.shape[0]), "type": kind}
        if kind == "SCALAR":
            a["min"] = [float(arr.min())]
            a["max"] = [float(arr.max())]
        accs.append(a)
        return len(accs) - 1

    names = {a["name"] for a in doc.get("animations", [])}
    for name, times, tracks in clips:
        assert name not in names, "o clipe %s ja existe no arquivo de entrada" % name
        tin = add(np.asarray(times, np.float32), "SCALAR")
        samplers, channels = [], []
        for node, paths in tracks.items():
            for path, values in paths.items():
                values = np.asarray(values, np.float32)
                if np.abs(values - values[0]).max() < 1e-7:
                    t1 = add(np.asarray(times[:1], np.float32), "SCALAR")
                    out = add(values[:1], "VEC4" if path == "rotation" else "VEC3")
                    samplers.append({"input": t1, "output": out, "interpolation": "STEP"})
                else:
                    out = add(values, "VEC4" if path == "rotation" else "VEC3")
                    samplers.append({"input": tin, "output": out, "interpolation": "LINEAR"})
                channels.append({"sampler": len(samplers) - 1, "target": {"node": int(node), "path": path}})
        doc["animations"].append({"name": name, "samplers": samplers, "channels": channels})
    while len(blob) % 4:
        blob.append(0)
    doc["buffers"][0]["byteLength"] = len(blob)
    g.bin = bytes(blob)


def main():
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    opts = {a.split("=")[0]: (a.split("=", 1)[1] if "=" in a else True) for a in sys.argv[1:] if a.startswith("--")}
    src, dst = args[0], args[1]
    assert "client/assets" not in dst.replace("\\", "/").lower(), "este script nao grava no jogo"
    g = Glb(src)
    assert len(g.doc["buffers"]) == 1 and "uri" not in g.doc["buffers"][0]
    sk, rig, node_diff, peg = rig_for(Glb(src), print)
    res = {"entrada": src, "saida": dst, "no_da_arma_recalculado_vs_arquivo": node_diff, "clipes": {}}
    print("pegada da mao direita recalculada x no Weapon_ do arquivo: maior diferenca %.2g" % node_diff)
    if "--pegadas" in opts:
        ref = json.load(open(opts["--pegadas"], encoding="utf-8"))
        for key in ("uma_mao_direita", "duas_maos_direita", "duas_maos_esquerda"):
            d = float(np.abs(np.array(ref[key]["matriz"], float) - np.array(peg[key]["matriz"], float)).max())
            res["pegada_" + key + "_vs_projeto"] = d
            print("pegada %-18s recalculada x pegadas.json do projeto: maior diferenca %.2g" % (key, d))
    clips = []
    mod = importlib.import_module(str(opts["--modulo"]))
    for name, spec in mod.CLIPS.items():
        times, tracks, info = solve_clip(sk, rig, spec)
        clips.append((name, times, tracks))
        res["clipes"][name] = info
        print("clipe %-12s %.3f s, %d quadros; punho cedeu ate %.1f graus em %d quadros; esquerda cedeu ate %.1f; "
              "mao esquerda fora do cabo ate %.2f cm" % (name, info["duracao"], info["quadros"], info["punho_cedeu_max"],
                                                       info["punho_cedeu_quadros"], info["esquerda_cedeu_max"],
                                                       info["mao_esquerda_fora_do_cabo_cm"]))
    append_animations(g, clips)
    g.save(dst)
    print("gravado:", dst)
    if "--json" in opts:
        json.dump(res, open(opts["--json"], "w", encoding="utf-8"), indent=1, default=float)


if __name__ == "__main__":
    main()
