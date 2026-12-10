# -*- coding: utf-8 -*-
"""Tira o peso dos ossos da perna do OUTRO lado (2026-12-10), sem Blender.

REPROVADO pelas medidas de 2026-12-10: NAO usar no heroi do jogo. Na calca do conjunto 1 os vertices com peso da outra
perna sao placas que cruzam o meio, nao a coxa; cortar o peso por lado parte as placas (estiramento de 2,25x para 4,89x no
Walk). Fica como registro da tentativa e como conferidor (--conferir). Numeros em
Documentation/Reports/2026-12-10_pesos_calca/MEDIDAS.md.

    python limpar_pesos.py <entrada.glb> <saida.glb> [--de=1.0] [--ate=2.5] [--malhas=Set1_Pants.005,Body_Pants] [--json=resumo.json]
    python limpar_pesos.py <a.glb> <b.glb> --conferir

No arquivo, Z e o lado do heroi (esquerda = Z negativo), em metros do modelo (o modelo tem ~1 m; o jogo o escala por 1,8).
Em cada malha com pele, num vertice a |z| cm do meio, o peso dos ossos de perna do lado errado (UpLeg, Leg, Foot, ToeBase,
Toe_End) passa para o osso de mesmo nome do lado certo na fracao
    f = 0 ate --de cm do meio, sobe em linha ate 1 em --ate cm (por padrao 1,0 e 2,5 cm do modelo).
Um osso nao fica em duas casas do mesmo vertice: o peso vai para a casa que ja tem o osso certo; se nao houver, para uma
casa vazia; se nao houver casa vazia, a propria casa troca de osso (o peso todo muda de lado; o resumo conta esses casos).
A soma dos pesos do vertice nao muda. Sem --malhas, todas as malhas com pele. --para=quadril manda o peso errado para
o osso Hips em vez do osso do lado certo (tambem reprovado).

So os bytes de JOINTS_0 e WEIGHTS_0 mudam, no mesmo lugar: o JSON (nos, materiais, clipes, accessors) e todo o resto do
buffer ficam iguais byte a byte. --conferir prova isso entre dois arquivos.
"""
import json
import sys

import numpy as np

from glb import Glb

LEG = ("UpLeg", "Leg", "Foot", "ToeBase", "Toe_End")


def _view(g, acc_index):
    """(offset do primeiro elemento, passo entre elementos) de um accessor no buffer."""
    a = g.doc["accessors"][acc_index]
    v = g.doc["bufferViews"][a["bufferView"]]
    item = {5121: 1, 5123: 2, 5126: 4}[a["componentType"]] * 4
    return v.get("byteOffset", 0) + a.get("byteOffset", 0), v.get("byteStride", 0) or item, a


def _read(blob, start, stride, count, dtype):
    return np.array([np.frombuffer(blob, dtype, 4, start + k * stride) for k in range(count)])


def _write(blob, start, stride, arr, dtype):
    for k, row in enumerate(np.asarray(arr, dtype)):
        b = row.tobytes()
        blob[start + k * stride:start + k * stride + len(b)] = b


def clean(g, lo_cm=1.0, hi_cm=2.5, only=None, to_hips=False):
    blob = bytearray(g.bin)
    res = {"de_cm": lo_cm, "ate_cm": hi_cm, "para": "Hips" if to_hips else "mesmo osso do lado certo", "malhas": {}}
    lo, hi = lo_cm / 100.0, hi_cm / 100.0
    for nd in g.doc["nodes"]:
        if "mesh" not in nd or "skin" not in nd or (only and nd["name"] not in only):
            continue
        names = [g.doc["nodes"][j].get("name", "").split(":")[-1] for j in g.doc["skins"][nd["skin"]]["joints"]]   # sem "mixamorig:"
        idx = {n: i for i, n in enumerate(names)}
        side = {}                                            # junta -> (lado, junta do mesmo nome do outro lado)
        for b in LEG:
            if "Left" + b in idx and "Right" + b in idx:
                side[idx["Left" + b]] = ("L", idx["Right" + b])
                side[idx["Right" + b]] = ("R", idx["Left" + b])
        st = {"vertices": 0, "mexidos": 0, "peso_movido": 0.0, "casa_trocada_inteira": 0, "casa_vazia_usada": 0}
        for prim in g.doc["meshes"][nd["mesh"]]["primitives"]:
            at = prim["attributes"]
            if "JOINTS_0" not in at:
                continue
            P = g.accessor(at["POSITION"])
            js, jstep, ja = _view(g, at["JOINTS_0"])
            ws, wstep, wa = _view(g, at["WEIGHTS_0"])
            assert ja["componentType"] == 5121 and wa["componentType"] == 5126, "so JOINTS u8 e WEIGHTS float"
            J = _read(g.bin, js, jstep, ja["count"], np.uint8).astype(int)
            W = _read(g.bin, ws, wstep, wa["count"], np.float32).astype(np.float64)
            J2, W2 = J.copy(), W.copy()
            st["vertices"] += len(P)
            for v in range(len(P)):
                z = P[v, 2]
                f = min(max((abs(z) - lo) / (hi - lo), 0.0), 1.0)
                if f <= 0.0:
                    continue
                here = "L" if z < 0 else "R"
                moved = False
                for k in range(4):
                    j, w = J2[v, k], W2[v, k]
                    if w <= 0 or j not in side or side[j][0] == here:
                        continue
                    amt = w * f
                    target = idx["Hips"] if to_hips else side[j][1]
                    slots = [q for q in range(4) if J2[v, q] == target and W2[v, q] > 0]
                    if slots:
                        W2[v, slots[0]] += amt
                        W2[v, k] -= amt
                    elif f >= 1.0:
                        J2[v, k] = target                    # o peso todo muda de lado: a casa troca de osso
                    else:
                        free = [q for q in range(4) if W2[v, q] <= 0]
                        if free:
                            J2[v, free[0]], W2[v, free[0]] = target, amt
                            W2[v, k] -= amt
                            st["casa_vazia_usada"] += 1
                        else:
                            J2[v, k] = target
                            st["casa_trocada_inteira"] += 1
                            amt = w
                    st["peso_movido"] += float(amt)
                    moved = True
                if moved:
                    st["mexidos"] += 1
                    # um osso numa casa so (com peso); casas zeradas ficam com o osso da casa 0 e peso 0 (como no arquivo)
                    seen = {}
                    for k in range(4):
                        if W2[v, k] <= 0:
                            continue
                        if J2[v, k] in seen:
                            W2[v, seen[J2[v, k]]] += W2[v, k]
                            W2[v, k] = 0.0
                        else:
                            seen[J2[v, k]] = k
                    s0, s1 = W[v].sum(), W2[v].sum()
                    W2[v] *= s0 / s1
            _write(blob, js, jstep, J2, np.uint8)
            _write(blob, ws, wstep, W2, np.float32)
        res["malhas"][nd["name"]] = st
    g.bin = bytes(blob)
    return res


def conferir(pa, pb):
    A, B = Glb(pa), Glb(pb)
    out = {"json_igual": A.doc == B.doc, "buffer_mesmo_tamanho": len(A.bin) == len(B.bin)}
    allowed = np.zeros(len(A.bin), bool)
    for nd in A.doc["nodes"]:
        if "mesh" not in nd or "skin" not in nd:
            continue
        for prim in A.doc["meshes"][nd["mesh"]]["primitives"]:
            for key in ("JOINTS_0", "WEIGHTS_0"):
                if key in prim["attributes"]:
                    s, step, a = _view(A, prim["attributes"][key])
                    n = {5121: 1, 5123: 2, 5126: 4}[a["componentType"]] * 4
                    for k in range(a["count"]):
                        allowed[s + k * step:s + k * step + n] = True
    a8, b8 = np.frombuffer(A.bin, np.uint8), np.frombuffer(B.bin, np.uint8)
    diff = a8 != b8
    out["bytes_diferentes"] = int(diff.sum())
    out["bytes_diferentes_fora_de_JOINTS_WEIGHTS"] = int((diff & ~allowed).sum())
    # pesos: soma 1, sem osso repetido com peso
    worst, dup = 0.0, 0
    for nd in B.doc["nodes"]:
        if "mesh" not in nd or "skin" not in nd:
            continue
        for prim in B.doc["meshes"][nd["mesh"]]["primitives"]:
            at = prim["attributes"]
            if "JOINTS_0" not in at:
                continue
            J = B.accessor(at["JOINTS_0"]).astype(int)
            W = B.accessor(at["WEIGHTS_0"])
            worst = max(worst, float(np.abs(W.sum(1) - 1).max()))
            for v in range(len(J)):
                js = J[v][W[v] > 0]
                dup += len(js) != len(set(js.tolist()))
            out["peso_negativo"] = out.get("peso_negativo", False) or bool((W < 0).any())
    out["soma_dos_pesos_maior_desvio_de_1"] = worst
    out["vertices_com_osso_repetido"] = dup
    return out


def main():
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    opts = {a.split("=")[0]: (a.split("=", 1)[1] if "=" in a else True) for a in sys.argv[1:] if a.startswith("--")}
    if "--conferir" in opts:
        print(json.dumps(conferir(args[0], args[1]), indent=1, ensure_ascii=False))
        return
    src, dst = args[0], args[1]
    assert "client/assets" not in dst.replace("\\", "/").lower(), "este script nao grava no jogo"
    assert src.replace("\\", "/").lower() != dst.replace("\\", "/").lower(), "nao sobrescreva a entrada"
    g = Glb(src)
    only = set(str(opts["--malhas"]).split(",")) if "--malhas" in opts else None
    res = clean(g, float(opts.get("--de", 1.0)), float(opts.get("--ate", 2.5)), only, opts.get("--para") == "quadril")
    g.save(dst)
    for n, st in res["malhas"].items():
        if st["mexidos"]:
            print("%-16s %5d vertices mexidos de %5d; peso movido %.1f; casa vazia usada %d; casa trocada inteira %d"
                  % (n, st["mexidos"], st["vertices"], st["peso_movido"], st["casa_vazia_usada"], st["casa_trocada_inteira"]))
    print("gravado:", dst)
    if "--json" in opts:
        json.dump(res, open(opts["--json"], "w", encoding="utf-8"), indent=1)


if __name__ == "__main__":
    main()
