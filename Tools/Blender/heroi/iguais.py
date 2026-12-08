# -*- coding: utf-8 -*-
"""Prova com numeros que os clipes antigos do heroi nao mudaram e que os conjuntos por arma so mexem nos bracos.

    python iguais.py <antes.glb> <depois.glb> [--json saida.json]

1. Clipes que existem nos dois arquivos: compara canal a canal (todos os ossos, clavicula inclusive: no, caminho,
   tempos e valores) e diz a maior diferenca; num clipe que mudou, diz quais ossos mudaram e quanto.
2. IdleX/WalkX/RunX (X = Dual, 2H) contra Idle/Walk/Run do mesmo arquivo: maior diferenca nos giros e na posicao dos
   ossos de pernas, quadril, coluna, pescoco e cabeca (devem ser iguais: so bracos, maos e dedos mudam) e, a parte,
   nas claviculas.
"""
import json
import sys

import numpy as np

from glb import Glb

BODY = ("Hips", "Spine", "Spine1", "Spine2", "Neck", "Head", "LeftUpLeg", "LeftLeg", "LeftFoot", "LeftToeBase",
        "RightUpLeg", "RightLeg", "RightFoot", "RightToeBase")


def names(g):
    return {i: n.get("name", "") for i, n in enumerate(g.doc["nodes"])}


def compare_clip(ca, cb, na, nb):
    """Maior diferenca entre dois clipes (casando os nos pelo nome). None se a estrutura difere."""
    ka = {(na[n], p) for n, d in ca.items() for p in d}
    kb = {(nb[n], p) for n, d in cb.items() for p in d}
    if ka != kb:
        return None, sorted(ka ^ kb)[:6]
    ia = {na[n]: n for n in ca}
    ib = {nb[n]: n for n in cb}
    worst = 0.0
    per = {}
    for name, path in ka:
        ta, va, ma = ca[ia[name]][path]
        tb, vb, mb = cb[ib[name]][path]
        if ma != mb or ta.shape != tb.shape or va.shape != vb.shape:
            # canal parado num arquivo (1 chave) e animado no outro: compara pelos valores nos mesmos instantes
            if va.ndim != vb.ndim or va.shape[1:] != vb.shape[1:]:
                return None, [(name, path, "forma")]
            ts = np.union1d(ta, tb)
            sa = np.stack([np.interp(ts, ta, va[:, k]) for k in range(va.shape[1])], 1)
            sb = np.stack([np.interp(ts, tb, vb[:, k]) for k in range(vb.shape[1])], 1)
            dd = np.abs(sa - sb).max(1)
            if path == "rotation":
                dd = np.minimum(dd, np.abs(sa + sb).max(1))
            d = float(dd.max())
            if d > 0:
                per[name.split(":")[-1] + "." + path] = d
            worst = max(worst, d)
            continue
        dv = np.abs(va - vb).max(1) if va.ndim > 1 else np.abs(va - vb)
        if path == "rotation":           # q e -q sao o mesmo giro
            dv = np.minimum(dv, np.abs(va + vb).max(1))
        d = max(float(np.abs(ta - tb).max()), float(dv.max()))
        if d > 0:
            per[name.split(":")[-1] + "." + path] = d
        worst = max(worst, d)
    compare_clip.per = per
    return worst, []


CLAV = ("LeftShoulder", "RightShoulder")


def body_diff(clip_a, clip_b, nm, bones=BODY):
    """Maior diferenca nos ossos do corpo entre dois clipes (mesmos tempos esperados)."""
    out = {}
    byname = {}
    for n in set(clip_a) | set(clip_b):
        short = nm[n].split(":")[-1]
        if short in bones:
            byname[short] = n
    worst = 0.0
    for short, n in sorted(byname.items()):
        for path in ("rotation", "translation"):
            if path not in clip_a.get(n, {}) and path not in clip_b.get(n, {}):
                continue
            if path not in clip_a.get(n, {}) or path not in clip_b.get(n, {}):
                out[short + "." + path] = "so num dos clipes"
                worst = float("inf")
                continue
            ta, va, _ = clip_a[n][path]
            tb, vb, _ = clip_b[n][path]
            if ta.shape != tb.shape:         # canal parado num clipe e animado no outro: mesmos instantes
                ts = np.union1d(ta, tb)
                va = np.stack([np.interp(ts, ta, va[:, k]) for k in range(va.shape[1])], 1)
                vb = np.stack([np.interp(ts, tb, vb[:, k]) for k in range(vb.shape[1])], 1)
            d = va - vb
            if path == "rotation":           # q e -q sao o mesmo giro
                d = np.minimum(np.abs(va - vb).max(axis=1), np.abs(va + vb).max(axis=1))
            m = float(np.abs(d).max())
            out[short + "." + path] = m
            worst = max(worst, m)
    return worst, out


def main():
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    opts = {a.split("=")[0]: (a.split("=", 1)[1] if "=" in a else True) for a in sys.argv[1:] if a.startswith("--")}
    ga, gb = Glb(args[0]), Glb(args[1])
    ca, cb = ga.clips(), gb.clips()
    na, nb = names(ga), names(gb)
    res = {"antes": args[0], "depois": args[1], "clipes_antigos": {}, "corpo_dos_conjuntos": {}}
    ok = True
    print("clipes antigos (mesmo nome nos dois arquivos):")
    for name in sorted(ca):
        if name not in cb:
            print("  %-12s SUMIU" % name)
            res["clipes_antigos"][name] = "sumiu"
            ok = False
            continue
        w, bad = compare_clip(ca[name], cb[name], na, nb)
        canais = sum(len(d) for d in ca[name].values())
        if w is None:
            print("  %-12s ESTRUTURA DIFERENTE %s" % (name, bad))
            res["clipes_antigos"][name] = {"estrutura_diferente": [list(map(str, b)) for b in bad]}
            ok = False
        else:
            print("  %-12s %3d canais, maior diferenca %.3g" % (name, canais, w))
            res["clipes_antigos"][name] = {"canais": canais, "maior_diferenca": w, "por_canal": dict(compare_clip.per)}
            if w > 0 and "--ossos" in opts:
                per = compare_clip.per
                print("      %d canais mudaram: %s" % (len(per), ", ".join("%s %.3g" % kv for kv in sorted(per.items(), key=lambda kv: -kv[1]))))
            ok = ok and w == 0.0
    novos = sorted(set(cb) - set(ca))
    res["clipes_novos"] = novos
    print("clipes novos:", ", ".join(novos))
    print("corpo (pernas, quadril, coluna, cabeca) dos conjuntos contra o clipe base:")
    for base in ("Idle", "Walk", "Run"):
        for suf in ("Dual", "2H"):
            name = base + suf
            if name not in cb:
                continue
            w, det = body_diff(cb[base], cb[name], nb)
            wc, detc = body_diff(cb[base], cb[name], nb, CLAV)
            print("  %-8s x %-5s maior diferenca %.3g (claviculas %.3g)" % (name, base, w, wc))
            if w > 0 and "--ossos" in opts:
                print("      " + ", ".join("%s %.3g" % kv for kv in sorted(det.items(), key=lambda kv: -float(kv[1])) if float(kv[1]) > 0))
            res["corpo_dos_conjuntos"][name] = {"base": base, "maior_diferenca": w, "por_canal": det, "claviculas": wc, "claviculas_por_canal": detc}
    res["veredito"] = "iguais" if ok else "DIFERENTES"
    print("VEREDITO clipes antigos:", res["veredito"])
    if "--json" in opts:
        json.dump(res, open(opts["--json"], "w", encoding="utf-8"), indent=1, ensure_ascii=False)


if __name__ == "__main__":
    main()
