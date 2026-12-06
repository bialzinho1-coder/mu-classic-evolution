# -*- coding: utf-8 -*-
"""Tira de uma peça um objeto solto (bigorna, carroça, cavalete) e grava num arquivo só dele.

    python Tools/Lorencia/separar_partes_glb.py <peça.glb> <objeto.glb> --caixa x0,z0,x1,z1[,y0,y1] [--caixa ...]
                                                [--menos x0,z0,x1,z1[,y0,y1]] [--textura 512] [--no-lugar] [--conferir]

O cenário de Lorencia se monta com objetos separados, encaixados um a um no lugar (o Diretor, em 2026-12-06):
nada de um modelo só com parede, piso e objetos juntos. Esta ferramenta serve para aproveitar um modelo que já
existe: pega as partes soltas ("ilhas" de triângulos que não tocam nas outras) que ficam **inteiras** dentro de
uma das caixas (metros, no espaço da peça: x leste, z sul, y altura) e fora das caixas de --menos, e grava só elas.

O objeto sai centrado: o meio da planta na origem e a base na altura zero, pronto para ser posto por tile.
A pintura do objeto é recortada da imagem da peça e arrumada numa imagem própria, pequena (no máximo --textura
pontos de lado), para o objeto não carregar a imagem da peça inteira. Não cria desenho novo: os triângulos e a
pintura são os do modelo. A peça de origem não muda.

Com --no-lugar é o contrário: serve para tirar de uma peça grande o que sobra nela (a parede que repete a muralha
da cidade, por exemplo). O que fica continua na posição em que estava e com a imagem inteira da peça.
"""
import argparse, io, json, os, struct, sys
import cv2
import numpy as np
from PIL import Image

FMT = {5120: "i1", 5121: "u1", 5122: "<i2", 5123: "<u2", 5125: "<u4", 5126: "<f4"}
WIDTH = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}
TOL = 0.02          # folga da caixa (m)
PAD = 3             # pontos de pintura guardados em volta de cada recorte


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


def parse_box(text):
    v = [float(x) for x in text.split(",")]
    assert len(v) in (4, 6), text
    return v + [-1e9, 1e9] if len(v) == 4 else v


def pack(sizes, side):
    """Arruma retângulos (largura, altura) em prateleiras num quadrado de lado side. Devolve os cantos, ou None."""
    order = sorted(range(len(sizes)), key=lambda i: -sizes[i][1])
    out = [None] * len(sizes)
    x = y = row = 0
    for i in order:
        w, h = sizes[i]
        if w > side:
            return None
        if x + w > side:
            x, y, row = 0, y + row, 0
        if y + h > side:
            return None
        out[i] = (x, y)
        x += w
        row = max(row, h)
    return out


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    ap = argparse.ArgumentParser()
    ap.add_argument("glb")
    ap.add_argument("saida")
    ap.add_argument("--caixa", action="append", default=[], required=True)
    ap.add_argument("--menos", action="append", default=[])
    ap.add_argument("--textura", type=int, default=512)
    ap.add_argument("--no-lugar", action="store_true", help="não centra o objeto nem recorta a pintura")
    ap.add_argument("--conferir", action="store_true")
    a = ap.parse_args()
    boxes = [parse_box(t) for t in a.caixa]
    minus = [parse_box(t) for t in a.menos]

    raw = open(a.glb, "rb").read()
    assert raw[:4] == b"glTF", a.glb
    jlen = struct.unpack("<I", raw[12:16])[0]
    doc = json.loads(raw[20:20 + jlen])
    blen = struct.unpack("<I", raw[20 + jlen:24 + jlen])[0]
    blob = raw[28 + jlen:28 + jlen + blen]
    prims = [p for m in doc["meshes"] for p in m["primitives"]]
    assert len(prims) == 1, "esperava uma malha só (%d)" % len(prims)
    prim = prims[0]

    def read(i):
        acc = doc["accessors"][i]
        view = doc["bufferViews"][acc["bufferView"]]
        assert not view.get("byteStride"), "arquivo em formato inesperado"
        off = view.get("byteOffset", 0) + acc.get("byteOffset", 0)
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

    def inside(b):
        return ((lo[:, 0] >= b[0] - TOL) & (hi[:, 0] <= b[2] + TOL) & (lo[:, 2] >= b[1] - TOL) & (hi[:, 2] <= b[3] + TOL)
                & (lo[:, 1] >= b[4] - TOL) & (hi[:, 1] <= b[5] + TOL))

    pick = np.zeros(len(ids), bool)
    for b in boxes:
        pick |= inside(b)
    for b in minus:
        pick &= ~inside(b)
    if not pick.any():
        print("nada inteiro dentro das caixas")
        sys.exit(1)
    tri = idx[np.isin(isl[idx[:, 0]], ids[pick])]
    used = np.unique(tri)
    remap = np.full(len(pos), -1, np.int64)
    remap[used] = np.arange(len(used))
    tri = remap[tri]
    attr = {k: v[used] for k, v in attr.items()}
    p = attr["POSITION"].astype(np.float64)
    centre = [(p[:, 0].min() + p[:, 0].max()) / 2.0, p[:, 1].min(), (p[:, 2].min() + p[:, 2].max()) / 2.0]
    if a.no_lugar:
        centre = [0.0, 0.0, 0.0]
    p -= centre
    attr["POSITION"] = p.astype(np.float32)
    size = p.max(0) - p.min(0)
    print("objeto: %d ilhas, %d triângulos, %.2f de largura (x) × %.2f de fundo (z) × %.2f de altura; estava em x %.2f, z %.2f, base %.2f" % (
        pick.sum(), len(tri), size[0], size[2], size[1], centre[0], centre[2], centre[1]))

    # as imagens do material, todas no tamanho da imagem de cor
    mat = json.loads(json.dumps(doc["materials"][prim["material"]]))
    slots = []          # (dicionário que aponta a textura, imagem, formato)
    pbr = mat.get("pbrMetallicRoughness", {})
    for holder in (pbr.get("baseColorTexture"), mat.get("normalTexture"), pbr.get("metallicRoughnessTexture"),
                   mat.get("occlusionTexture"), mat.get("emissiveTexture")):
        if holder is not None:
            assert not holder.get("texCoord"), "esperava um só conjunto de coordenadas de imagem"
            slots.append(holder)
    assert slots and slots[0] is pbr.get("baseColorTexture"), "peça sem imagem de cor"
    loaded = {}
    for holder in slots:
        source = doc["textures"][holder["index"]]["source"]
        if source not in loaded:
            view = doc["bufferViews"][doc["images"][source]["bufferView"]]
            start = view.get("byteOffset", 0)
            im = Image.open(io.BytesIO(blob[start:start + view["byteLength"]]))
            loaded[source] = (im.format, np.asarray(im.convert("RGBA" if "A" in im.getbands() else "RGB")))
    first = doc["textures"][slots[0]["index"]]["source"]
    h, w = loaded[first][1].shape[:2]
    for source, (kind, px) in list(loaded.items()):
        if px.shape[:2] != (h, w):
            loaded[source] = (kind, cv2.resize(px, (w, h), interpolation=cv2.INTER_AREA))

    # os recortes: cada mancha de pintura que o objeto usa, com uma margem
    uv = attr["TEXCOORD_0"].astype(np.float64)
    assert uv.min() > -0.01 and uv.max() < 1.01, "pintura repetida (fora de 0..1): não sei recortar"
    pts = uv * [w, h]
    mask = np.zeros((h, w), np.uint8)
    cv2.fillPoly(mask, [np.round(t).astype(np.int32) for t in pts[tri]], 255)
    for t in pts[tri]:          # triângulo fino demais para o preenchimento: marca as arestas
        cv2.polylines(mask, [np.round(t).astype(np.int32)], True, 255, 1)
    mask = cv2.dilate(mask, np.ones((2 * PAD + 1, 2 * PAD + 1), np.uint8))
    count, label, stats, _ = cv2.connectedComponentsWithStats(mask, connectivity=8)
    vx = np.clip(np.round(pts[:, 0]).astype(int), 0, w - 1)
    vy = np.clip(np.round(pts[:, 1]).astype(int), 0, h - 1)
    vlab = label[vy, vx]
    assert (vlab > 0).all(), "ponto do objeto fora da pintura marcada"
    assert (vlab[tri] == vlab[tri][:, :1]).all(), "triângulo dividido entre dois recortes"
    rects = [(int(s[0]), int(s[1]), int(s[2]), int(s[3])) for s in stats[1:]]
    if a.no_lugar:
        rects = [(0, 0, w, h)]
        vlab[:] = 1
    sizes = [(r[2], r[3]) for r in rects]
    side = int(np.ceil(np.sqrt(sum(sw * sh for sw, sh in sizes))))
    side = max(side, max(sw for sw, _ in sizes))
    while True:
        spot = pack(sizes, side)
        if spot is not None:
            break
        side += max(8, side // 32)
    final = side if a.no_lugar else min(side, a.textura)
    final += -final % 4
    area = sum(sw * sh for sw, sh in sizes)
    print("pintura: %d recortes, %d × %d pontos (%.0f%% usado) tirados de %d × %d; gravada em %d × %d" % (
        len(rects), side, side, 100.0 * area / (side * side), w, h, final, final))
    if a.conferir:
        return
    new_uv = np.empty_like(uv)
    for n, (rx, ry, rw, rh) in enumerate(rects):
        m = vlab == n + 1
        new_uv[m, 0] = (pts[m, 0] - rx + spot[n][0]) / side
        new_uv[m, 1] = (pts[m, 1] - ry + spot[n][1]) / side
    attr["TEXCOORD_0"] = new_uv.astype(np.float32)

    out = bytearray()
    views, accessors, images, textures = [], [], [], []

    def add_view(data, target=None):
        nonlocal out
        out += b"\x00" * (-len(out) % 4)
        v = {"buffer": 0, "byteOffset": len(out), "byteLength": len(data)}
        if target:
            v["target"] = target
        out += data
        views.append(v)
        return len(views) - 1

    made = {}
    for holder in slots:
        source = doc["textures"][holder["index"]]["source"]
        if source not in made:
            kind, px = loaded[source]
            fill = (128, 128, 255) if holder is mat.get("normalTexture") else tuple(int(c) for c in px[mask > 0].mean(0)[:3])
            canvas = np.empty((side, side, px.shape[2]), np.uint8)
            canvas[:, :, :3] = fill
            if px.shape[2] == 4:
                canvas[:, :, 3] = 255
            for n, (rx, ry, rw, rh) in enumerate(rects):
                sx, sy = spot[n]
                canvas[sy:sy + rh, sx:sx + rw] = px[ry:ry + rh, rx:rx + rw]
            if final != side:
                canvas = cv2.resize(canvas, (final, final), interpolation=cv2.INTER_AREA)
            buf = io.BytesIO()
            if kind == "JPEG":
                Image.fromarray(canvas[:, :, :3]).save(buf, "JPEG", quality=92, subsampling=0)
                mime = "image/jpeg"
            else:
                Image.fromarray(canvas).save(buf, "PNG", optimize=True)
                mime = "image/png"
            images.append({"bufferView": add_view(buf.getvalue()), "mimeType": mime})
            textures.append({"sampler": 0, "source": len(images) - 1})
            made[source] = len(textures) - 1
        holder["index"] = made[source]

    attributes = {}
    for k, v in attr.items():
        src = doc["accessors"][prim["attributes"][k]]
        acc = {"bufferView": add_view(v.astype(FMT[src["componentType"]]).tobytes(), 34962), "componentType": src["componentType"],
               "count": int(len(v)), "type": src["type"]}
        if src.get("normalized"):
            acc["normalized"] = True
        if k == "POSITION":
            acc["min"] = [float(x) for x in v.min(0)]
            acc["max"] = [float(x) for x in v.max(0)]
        accessors.append(acc)
        attributes[k] = len(accessors) - 1
    wide = len(used) > 65535
    accessors.append({"bufferView": add_view(tri.reshape(-1).astype("<u4" if wide else "<u2").tobytes(), 34963),
                      "componentType": 5125 if wide else 5123, "count": int(tri.size), "type": "SCALAR"})
    out += b"\x00" * (-len(out) % 4)
    name = os.path.splitext(os.path.basename(a.saida))[0]
    mat["name"] = name
    new = {
        "asset": {"version": "2.0", "generator": "separar_partes_glb.py", "extras": {"lorencia_objeto": {
            "origem": os.path.basename(a.glb), "caixas": boxes, "menos": minus, "estava_em": [round(float(c), 4) for c in centre]}}},
        "scene": 0, "scenes": [{"nodes": [0]}], "nodes": [{"mesh": 0, "name": name}],
        "meshes": [{"name": name, "primitives": [{"attributes": attributes, "indices": len(accessors) - 1, "material": 0}]}],
        "materials": [mat], "textures": textures, "images": images,
        "samplers": [doc["samplers"][doc["textures"][0].get("sampler", 0)]] if doc.get("samplers") else [{}],
        "accessors": accessors, "bufferViews": views, "buffers": [{"byteLength": len(out)}],
    }
    text = json.dumps(new, separators=(",", ":"), ensure_ascii=True).encode("ascii")
    text += b" " * (-len(text) % 4)
    body = struct.pack("<I4s", len(text), b"JSON") + text + struct.pack("<I4s", len(out), b"BIN\x00") + bytes(out)
    open(a.saida, "wb").write(struct.pack("<4sII", b"glTF", 2, 12 + len(body)) + body)
    print("gravado: %s (%d KB)" % (a.saida, (12 + len(body)) // 1024))


main()
