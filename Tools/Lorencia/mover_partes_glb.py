# -*- coding: utf-8 -*-
"""Muda de lugar, gira ou copia as partes soltas de uma peça (caixote, barril, bigorna) (decisão #164).

    python Tools/Lorencia/mover_partes_glb.py <peça.glb> --listar x0,z0,x1,z1
    python Tools/Lorencia/mover_partes_glb.py <peça.glb> --op "x0,z0,x1,z1:dx,dz[:giro[:copia]]" [--op ...] [--conferir]

Para quando um objeto do modelo cai em tile livre (o herói atravessaria o que vê) ou quando a grade bloqueia um
lugar em que o modelo não tem nada (o herói esbarraria no que não vê). A colisão segue sempre a grade (DEC-156):
aqui é o modelo que se ajeita.

O modelo gerado vem em partes soltas: cada objeto é uma "ilha" de triângulos que não toca nas outras. Uma operação
pega as ilhas que ficam **inteiras** dentro da caixa x0,z0,x1,z1 (metros, no espaço da peça: x leste, z sul; o piso
e as paredes, que passam da caixa, ficam de fora) e as desloca dx,dz. Com giro (90, 180 ou 270), gira antes o
conjunto em torno do centro dele. Com "copia", o original fica onde está e o que se desloca é uma cópia.

Não cria desenho novo: os triângulos, as imagens e os materiais são os do modelo. As operações valem na ordem dada,
todas sobre a peça como ela chegou. Grava o que fez em asset.extras do arquivo e se recusa a rodar de novo na mesma
peça. Rode depois de reduzir os triângulos e antes de tirar_fogo_glb.py.
"""
import argparse, json, struct, sys
import numpy as np

MARK = "lorencia_partes"
FMT = {5120: "i1", 5121: "u1", 5122: "<i2", 5123: "<u2", 5125: "<u4", 5126: "<f4"}
WIDTH = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}
TOL = 0.02          # folga da caixa (m)


def islands(pos, idx):
    """Número da ilha de cada vértice. Vértices na mesma posição contam como um só (a costura da imagem os duplica)."""
    _, inv = np.unique(np.round(pos / 0.002).astype(np.int64), axis=0, return_inverse=True)
    inv = inv.reshape(-1)
    parent = list(range(int(inv.max()) + 1))

    def find(a):
        while parent[a] != a:
            parent[a] = parent[parent[a]]
            a = parent[a]
        return a
    for t in inv[idx].tolist():
        a = find(t[0])
        parent[find(t[1])] = a
        parent[find(t[2])] = a
    return np.array([find(i) for i in range(len(parent))])[inv]


def parse_op(text):
    part = text.split(":")
    assert 2 <= len(part) <= 4, text
    box = [float(v) for v in part[0].split(",")]
    move = [float(v) for v in part[1].split(",")]
    turn = int(part[2]) if len(part) > 2 and part[2] else 0
    assert len(box) == 4 and len(move) == 2 and turn in (0, 90, 180, 270), text
    return {"caixa": box, "desloca": move, "giro": turn, "copia": len(part) > 3 and part[3] == "copia"}


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    ap = argparse.ArgumentParser()
    ap.add_argument("glb")
    ap.add_argument("--listar", help="só mostra as ilhas inteiras dentro da caixa x0,z0,x1,z1")
    ap.add_argument("--op", action="append", default=[])
    ap.add_argument("--conferir", action="store_true")
    a = ap.parse_args()

    raw = open(a.glb, "rb").read()
    assert raw[:4] == b"glTF", a.glb
    jlen = struct.unpack("<I", raw[12:16])[0]
    doc = json.loads(raw[20:20 + jlen])
    blen = struct.unpack("<I", raw[20 + jlen:24 + jlen])[0]
    blob = raw[28 + jlen:28 + jlen + blen]
    if doc["asset"].get("extras", {}).get(MARK) and not a.listar:
        print("Esta peça já teve partes mudadas de lugar. Para refazer, recupere o arquivo anterior.")
        sys.exit(1)
    prims = [p for m in doc["meshes"] for p in m["primitives"]]
    assert len(prims) == 1, "esperava uma malha só (%d)" % len(prims)
    prim = prims[0]
    users = {}
    for acc in doc["accessors"]:
        users[acc["bufferView"]] = users.get(acc["bufferView"], 0) + 1

    def read(i):
        acc = doc["accessors"][i]
        view = doc["bufferViews"][acc["bufferView"]]
        assert users[acc["bufferView"]] == 1 and not acc.get("byteOffset") and not view.get("byteStride"), "arquivo em formato inesperado"
        off = view.get("byteOffset", 0)
        n = WIDTH[acc["type"]]
        dt = np.dtype(FMT[acc["componentType"]])
        return np.frombuffer(blob[off:off + acc["count"] * n * dt.itemsize], dt).reshape(-1, n).copy()

    attr = {k: read(i) for k, i in prim["attributes"].items()}
    idx = read(prim["indices"]).astype(np.int64).reshape(-1, 3)
    pos = attr["POSITION"]
    isl = islands(pos, idx)
    ids = np.unique(isl)
    lo = np.array([pos[isl == i].min(0) for i in ids])
    hi = np.array([pos[isl == i].max(0) for i in ids])
    tris = np.array([(isl[idx[:, 0]] == i).sum() for i in ids])

    def inside(box):
        x0, z0, x1, z1 = box
        return (lo[:, 0] >= x0 - TOL) & (hi[:, 0] <= x1 + TOL) & (lo[:, 2] >= z0 - TOL) & (hi[:, 2] <= z1 + TOL)

    if a.listar:
        m = inside([float(v) for v in a.listar.split(",")])
        for k in np.argsort(-tris * m):
            if m[k]:
                print("%5d tri  x %6.2f..%6.2f  z %6.2f..%6.2f  altura %5.2f..%5.2f" % (tris[k], lo[k, 0], hi[k, 0], lo[k, 2], hi[k, 2], lo[k, 1], hi[k, 1]))
        print("%d ilhas, %d triângulos" % (m.sum(), tris[m].sum()))
        return

    ops = [parse_op(t) for t in a.op]
    assert ops, "falta --op"
    extra = {k: [] for k in attr}
    extra_idx = []
    total = len(pos)
    edits = []          # (vértices, novo valor de cada atributo), aplicados no fim: toda operação lê a peça como chegou
    for op in ops:
        m = inside(op["caixa"])
        if not m.any():
            print("nada inteiro dentro da caixa %s" % op["caixa"])
            sys.exit(1)
        vsel = np.isin(isl, ids[m])
        vid = np.nonzero(vsel)[0]
        new = {k: v[vid].copy() for k, v in attr.items()}
        p = new["POSITION"]
        cx, cz = (p[:, 0].min() + p[:, 0].max()) / 2.0, (p[:, 2].min() + p[:, 2].max()) / 2.0
        for _ in range(op["giro"] // 90):          # um quarto de volta: (x, z) -> (z, -x), em torno do centro
            for k in ("POSITION", "NORMAL", "TANGENT"):
                if k in new:
                    v = new[k]
                    c = (cx, cz) if k == "POSITION" else (0.0, 0.0)
                    x, z = v[:, 0] - c[0], v[:, 2] - c[1]
                    v[:, 0], v[:, 2] = c[0] + z, c[1] - x
        p[:, 0] += op["desloca"][0]
        p[:, 2] += op["desloca"][1]
        print("%s: %d ilhas, %d triângulos, de x %.2f..%.2f z %.2f..%.2f para x %.2f..%.2f z %.2f..%.2f%s" % (
            "copia" if op["copia"] else "muda", m.sum(), tris[m].sum(), pos[vid][:, 0].min(), pos[vid][:, 0].max(),
            pos[vid][:, 2].min(), pos[vid][:, 2].max(), p[:, 0].min(), p[:, 0].max(), p[:, 2].min(), p[:, 2].max(),
            ", girado %d" % op["giro"] if op["giro"] else ""))
        if op["copia"]:
            remap = np.full(len(pos), -1, np.int64)
            remap[vid] = total + np.arange(len(vid))
            total += len(vid)
            extra_idx.append(remap[idx[vsel[idx[:, 0]]]])
            for k in attr:
                extra[k].append(new[k])
        else:
            edits.append((vid, new))
    for vid, new in edits:
        for k in attr:
            attr[k][vid] = new[k]
    for k in attr:
        if extra[k]:
            attr[k] = np.concatenate([attr[k]] + extra[k])
    if extra_idx:
        idx = np.concatenate([idx] + extra_idx)
    print("total: %d triângulos, %d vértices" % (len(idx), len(attr["POSITION"])))
    if a.conferir:
        return

    # regrava o arquivo: as vistas da malha com os dados novos, as outras (imagens) como estavam
    data = {}
    for k, i in prim["attributes"].items():
        acc = doc["accessors"][i]
        acc["count"] = int(len(attr[k]))
        if k == "POSITION":
            acc["min"] = [float(v) for v in attr[k].min(0)]
            acc["max"] = [float(v) for v in attr[k].max(0)]
        data[acc["bufferView"]] = attr[k].astype(FMT[acc["componentType"]]).tobytes()
    acc = doc["accessors"][prim["indices"]]
    if idx.max() > 65535:
        acc["componentType"] = 5125
    acc["count"] = int(idx.size)
    acc.pop("min", None)
    acc.pop("max", None)
    data[acc["bufferView"]] = idx.reshape(-1).astype(FMT[acc["componentType"]]).tobytes()
    out = bytearray()
    for n, view in enumerate(doc["bufferViews"]):
        chunk = data.get(n)
        if chunk is None:
            off = view.get("byteOffset", 0)
            chunk = blob[off:off + view["byteLength"]]
        out += b"\x00" * (-len(out) % 4)
        view["byteOffset"] = len(out)
        view["byteLength"] = len(chunk)
        out += chunk
    out += b"\x00" * (-len(out) % 4)
    doc["buffers"][0]["byteLength"] = len(out)
    doc["asset"].setdefault("extras", {})[MARK] = ops
    text = json.dumps(doc, separators=(",", ":"), ensure_ascii=True).encode("ascii")
    text += b" " * (-len(text) % 4)
    body = struct.pack("<I4s", len(text), b"JSON") + text + struct.pack("<I4s", len(out), b"BIN\x00") + bytes(out)
    open(a.glb, "wb").write(struct.pack("<4sII", b"glTF", 2, 12 + len(body)) + body)
    print("gravado:", a.glb)


main()
