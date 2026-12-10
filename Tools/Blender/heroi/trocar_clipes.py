# -*- coding: utf-8 -*-
"""Troca so alguns clipes de um heroi .glb, sem regravar mais nada (2026-12-09, caminhada).

    python trocar_clipes.py <entrada.glb> <saida.glb> --clipes=Walk,Walk2H,WalkDual [--json=resumo.json]
    python trocar_clipes.py <a.glb> <b.glb> --conferir [--trocados=Walk,Walk2H,WalkDual]

Por que nao o gerar.py: o hero_knight.glb do jogo nao e uma saida pura do gerar.py (os clipes 2H da rodada 3 entraram
depois, por gerar_2h.py), e o gerar.py regrava todas as animacoes e o no da arma. Aqui a entrada e o PROPRIO arquivo
do jogo: o JSON e os dados sao mantidos, so as animacoes pedidas ganham dados novos (no mesmo lugar da lista, com o
mesmo nome) e os dados antigos delas saem do buffer. A pegada (mao direita, mao esquerda, duas maos) e calculada como o
gerar.py calcula, so para a cinematica inversa; o no da arma do arquivo NAO e reescrito (o resumo diz quanto a pegada
recalculada difere dele).

--conferir compara dois arquivos: malhas, pele, imagens, materiais, nos (JSON) e todos os clipes que nao estao em
--trocados (valores decodificados, chave a chave). Diz a maior diferenca de cada coisa.
"""
import copy
import json
import sys

import numpy as np

import gerar
import movimentos
import pegada
from glb import Glb, Skeleton
from rig import Rig


def rig_for(g):
    sk = Skeleton(g)
    P, J, W, dom = gerar.body_verts(g, sk)
    feet = {s: P[np.isin(dom, [s + "Foot", s + "ToeBase", s + "Toe_End"])] for s in ("Left", "Right")}
    rig = Rig(sk, feet)
    node = g.find_nodes("Weapon_")[0]
    shape = pegada.weapon_shape(g.mesh_data(node)[0])
    hand = sk.index["RightHand"]
    scale = float(np.linalg.norm((sk.bind_world[hand] @ g.node_local(node))[:3, 0]))
    hv = P[np.array([n.startswith("RightHand") for n in dom])]
    fit = pegada.fit(rig, shape, scale, hv, log=None)
    local = np.linalg.inv(sk.bind_world[hand]) @ fit["world"]
    diff = float(np.abs(local - g.node_local(node)).max())
    rig.set_grip(fit["blade0"], rig.arm["Right"]["fh"], fit["curls"])
    gerar.extra_grips(g, sk, rig, shape, scale, {}, fit, P, dom, lambda *a: None)
    return sk, rig, diff


def solve_clip(sk, rig, spec):
    """O mesmo laco do gerar.build para um clipe de movimentos.CLIPS."""
    times = movimentos.frames(spec["length"])
    rig.warn = []
    rig.begin_clip()
    Q = np.zeros((len(times), len(sk.nodes), 4))
    T = np.zeros((len(times), 3))
    miss = []
    for k, t in enumerate(times):
        pose = (spec["pose"](t, leg_len=rig.leg_len, rig=rig) if spec.get("rig") else spec["pose"](t, leg_len=rig.leg_len)) if spec.get("gait") else spec["pose"](t)
        rig.two_hand_miss = 0.0
        D, hp = rig.solve(pose)
        miss.append(rig.two_hand_miss * 180.0)
        Q[k], T[k] = rig.locals(D, hp)
    if spec.get("loop"):
        Q[-1], T[-1] = Q[0], T[0]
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


def swap_animations(g, clips):
    """clips: {nome: (tempos, faixas)}. Cada animacao com esse nome ganha samplers novos (mesmo indice, mesmo nome);
    depois o buffer e refeito sem os accessors e bufferViews que ninguem mais usa. A ordem e o conteudo de todos os
    outros accessors e bufferViews ficam iguais (so os indices e offsets sao renumerados)."""
    doc = g.doc
    blob = bytearray(g.bin)

    def add(arr, kind):
        arr = np.ascontiguousarray(arr, dtype=np.float32)
        while len(blob) % 4:
            blob.append(0)
        doc["bufferViews"].append({"buffer": 0, "byteOffset": len(blob), "byteLength": arr.nbytes})
        blob.extend(arr.tobytes())
        a = {"bufferView": len(doc["bufferViews"]) - 1, "componentType": 5126, "count": int(arr.shape[0]), "type": kind}
        if kind == "SCALAR":
            a["min"] = [float(arr.min())]
            a["max"] = [float(arr.max())]
        doc["accessors"].append(a)
        return len(doc["accessors"]) - 1

    done = set()
    old = set()
    for a in doc["animations"]:
        if a["name"] not in clips:
            continue
        for s in a["samplers"]:
            old.update((s["input"], s["output"]))
        times, tracks = clips[a["name"]]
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
        a["samplers"], a["channels"] = samplers, channels
        done.add(a["name"])
    missing = set(clips) - done
    assert not missing, "clipes que nao existem no arquivo de entrada: %s" % sorted(missing)
    g.bin = bytes(blob)
    _compact(g, old)


def _compact(g, old):
    """Tira do buffer os accessors das animacoes trocadas (old) que nada mais usa, e os bufferViews so deles; todo o
    resto fica, na mesma ordem (inclusive o que ja estava sem uso no arquivo de entrada)."""
    doc = g.doc
    used_acc = set()
    for m in doc.get("meshes", []):
        for p in m["primitives"]:
            used_acc.update(p["attributes"].values())
            if "indices" in p:
                used_acc.add(p["indices"])
            for tg in p.get("targets", []):
                used_acc.update(tg.values())
    for s in doc.get("skins", []):
        if "inverseBindMatrices" in s:
            used_acc.add(s["inverseBindMatrices"])
    for a in doc.get("animations", []):
        for s in a["samplers"]:
            used_acc.update((s["input"], s["output"]))
    drop = set(old) - used_acc
    keep_acc = [i for i in range(len(doc["accessors"])) if i not in drop]
    acc_map = {old: new for new, old in enumerate(keep_acc)}
    drop_view = {doc["accessors"][i]["bufferView"] for i in drop} - {doc["accessors"][i]["bufferView"] for i in keep_acc if "bufferView" in doc["accessors"][i]}
    drop_view -= {im["bufferView"] for im in doc.get("images", []) if "bufferView" in im}
    keep_view = [i for i in range(len(doc["bufferViews"])) if i not in drop_view]
    view_map = {old: new for new, old in enumerate(keep_view)}
    blob = bytearray()
    views = []
    for old in keep_view:
        v = dict(doc["bufferViews"][old])
        align = 4
        while len(blob) % align:
            blob.append(0)
        start = v.get("byteOffset", 0)
        blob += g.bin[start:start + v["byteLength"]]
        v["byteOffset"] = len(blob) - v["byteLength"]
        views.append(v)
    accs = []
    for old in keep_acc:
        a = dict(doc["accessors"][old])
        if "bufferView" in a:
            a["bufferView"] = view_map[a["bufferView"]]
        accs.append(a)
    for m in doc.get("meshes", []):
        for p in m["primitives"]:
            p["attributes"] = {k: acc_map[v] for k, v in p["attributes"].items()}
            if "indices" in p:
                p["indices"] = acc_map[p["indices"]]
            for tg in p.get("targets", []):
                for k in tg:
                    tg[k] = acc_map[tg[k]]
    for s in doc.get("skins", []):
        if "inverseBindMatrices" in s:
            s["inverseBindMatrices"] = acc_map[s["inverseBindMatrices"]]
    for a in doc.get("animations", []):
        for s in a["samplers"]:
            s["input"], s["output"] = acc_map[s["input"]], acc_map[s["output"]]
    for im in doc.get("images", []):
        if "bufferView" in im:
            im["bufferView"] = view_map[im["bufferView"]]
    while len(blob) % 4:
        blob.append(0)
    doc["accessors"], doc["bufferViews"] = accs, views
    assert len(doc["buffers"]) == 1 and "uri" not in doc["buffers"][0]
    doc["buffers"][0]["byteLength"] = len(blob)
    g.bin = bytes(blob)


# ------------------------------------------------------------------------------------------------ conferencia
def _strip(doc):
    """JSON sem o que muda so por renumerar o buffer (accessors, bufferViews, buffers, animacoes)."""
    d = copy.deepcopy(doc)
    for k in ("accessors", "bufferViews", "buffers", "animations"):
        d.pop(k, None)
    for m in d.get("meshes", []):                  # os indices sao conferidos pelo conteudo (byte a byte) a parte
        for p in m["primitives"]:
            p["attributes"] = {k: "acc" for k in p["attributes"]}
            if "indices" in p:
                p["indices"] = "acc"
            p["targets"] = [{k: "acc" for k in tg} for tg in p.get("targets", [])]
    for s in d.get("skins", []):
        if "inverseBindMatrices" in s:
            s["inverseBindMatrices"] = "acc"
    for im in d.get("images", []):
        if "bufferView" in im:
            im["bufferView"] = "view"
    return d


def _acc_bytes(g, i):
    a = g.doc["accessors"][i]
    v = g.doc["bufferViews"][a["bufferView"]]
    meta = {k: a[k] for k in a if k not in ("bufferView", "byteOffset")}
    vmeta = {k: v[k] for k in v if k not in ("byteOffset", "buffer")}
    start = v.get("byteOffset", 0)
    return json.dumps([meta, vmeta, a.get("byteOffset", 0)], sort_keys=True), g.bin[start:start + v["byteLength"]]


def conferir(pa, pb, swapped):
    A, B = Glb(pa), Glb(pb)
    out = {}
    out["json_sem_buffer_e_animacoes_igual"] = _strip(A.doc) == _strip(B.doc)
    # malhas e pele: cada accessor usado por malha ou pele, byte a byte
    def mesh_accs(g):
        r = []
        for m in g.doc["meshes"]:
            for p in m["primitives"]:
                r += [p["attributes"][k] for k in sorted(p["attributes"])] + ([p["indices"]] if "indices" in p else [])
                for tg in p.get("targets", []):
                    r += [tg[k] for k in sorted(tg)]
        r += [s["inverseBindMatrices"] for s in g.doc.get("skins", []) if "inverseBindMatrices" in s]
        return r
    ma, mb = mesh_accs(A), mesh_accs(B)
    out["accessors_de_malha_e_pele"] = len(ma)
    out["malha_e_pele_byte_a_byte_iguais"] = len(ma) == len(mb) and all(_acc_bytes(A, i) == _acc_bytes(B, j) for i, j in zip(ma, mb))
    def imgs(g):
        r = []
        for im in g.doc.get("images", []):
            v = g.doc["bufferViews"][im["bufferView"]]
            s = v.get("byteOffset", 0)
            r.append(g.bin[s:s + v["byteLength"]])
        return r
    ia, ib = imgs(A), imgs(B)
    out["imagens"] = len(ia)
    out["imagens_byte_a_byte_iguais"] = ia == ib
    na = [a["name"] for a in A.doc["animations"]]
    nb = [a["name"] for a in B.doc["animations"]]
    out["mesma_lista_de_clipes_na_mesma_ordem"] = na == nb
    ca, cb = A.clips(), B.clips()
    worst, same = 0.0, []
    for name in na:
        if name in swapped:
            continue
        x, y = ca[name], cb.get(name)
        ok = y is not None and set(x) == set(y) and all(set(x[n]) == set(y[n]) for n in x)
        d = 0.0
        if ok:
            for n in x:
                for p in x[n]:
                    ta, va, ia_ = x[n][p]
                    tb, vb, ib_ = y[n][p]
                    if ia_ != ib_ or ta.shape != tb.shape or va.shape != vb.shape:
                        ok = False
                        break
                    d = max(d, float(np.abs(ta - tb).max()), float(np.abs(va - vb).max()))
        if not ok:
            d = float("inf")
        worst = max(worst, d)
        same.append((name, d))
    out["clipes_nao_trocados"] = len(same)
    out["clipes_nao_trocados_maior_diferenca"] = worst
    out["clipes_nao_trocados_diferentes"] = [n for n, d in same if d > 0]
    return out


def main():
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    opts = {a.split("=")[0]: (a.split("=", 1)[1] if "=" in a else True) for a in sys.argv[1:] if a.startswith("--")}
    if "--conferir" in opts:
        sw = set(str(opts.get("--trocados", "Walk,Walk2H,WalkDual")).split(","))
        print(json.dumps(conferir(args[0], args[1], sw), indent=1, ensure_ascii=False))
        return
    src, dst = args[0], args[1]
    assert "client/assets" not in dst.replace("\\", "/").lower(), "este script nao grava no jogo"
    names = str(opts["--clipes"]).split(",")
    g = Glb(src)
    sk, rig, node_diff = rig_for(Glb(src))
    res = {"no_da_arma_recalculado_vs_arquivo": node_diff, "clipes": {}}
    print("pegada da mao direita recalculada x no Weapon_ do arquivo: maior diferenca %.2g" % node_diff)
    clips = {}
    for name in names:
        times, tracks, info = solve_clip(sk, rig, movimentos.CLIPS[name])
        clips[name] = (times, tracks)
        res["clipes"][name] = info
        print("clipe %-9s %.3f s, %d chaves; punho cedeu ate %.1f graus em %d quadros; esquerda cedeu ate %.1f; mao esquerda "
              "fora do cabo ate %.2f cm" % (name, info["duracao"], info["quadros"], info["punho_cedeu_max"], info["punho_cedeu_quadros"],
                                            info["esquerda_cedeu_max"], info["mao_esquerda_fora_do_cabo_cm"]))
    swap_animations(g, clips)
    g.save(dst)
    print("gravado:", dst)
    if "--json" in opts:
        json.dump(res, open(opts["--json"], "w", encoding="utf-8"), indent=1, default=float)


if __name__ == "__main__":
    main()
