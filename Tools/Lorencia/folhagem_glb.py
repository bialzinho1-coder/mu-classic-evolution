# -*- coding: utf-8 -*-
"""Troca a copa de uma árvore gerada por placas de galho com folhas (decisão #150).

    python Tools/Lorencia/folhagem_glb.py <entrada.glb> <saida.glb> --tipo larga|pinheiro --folhas <imagem.png>
                                          --corte M [--tronco M] [--afinar F] [--tufos N] [--copa L,A] [--semente N]

Por quê: o gerador de modelos faz malha fechada, e folhagem fina vira poucas folhas grandes e chapadas. Aqui o
tronco e os galhos grossos do modelo ficam; os triângulos de folha, acima da altura --corte, saem; no lugar entram
placas finas com a imagem de um galho com folhas (transparente em volta), que é como os jogos fazem copa de árvore.

  larga     a copa segue a forma da copa antiga: um tufo de placas em cada ponto dela, mais um miolo escuro.
  pinheiro  galhos em andares em volta do tronco, compridos e caídos embaixo, curtos em cima. Do modelo gerado só
            fica a raiz: o tronco dele é uma casca aberta, misturada com pedaços de copa, e ao esticar vira tábuas
            soltas (defeito visto pelo Diretor, decisão #153). O tronco é refeito inteiro, fechado, da raiz à ponta,
            com uma casca desenhada aqui mesmo nas cores de madeira do modelo.

A imagem das folhas vem de Tools/Lorencia/compor_folhas.py (larga: 4 tufos em grade 2 x 2; pinheiro: 2 galhos lado a
lado, pé embaixo). A entrada é o modelo já ajustado pelo ajustar_prop (altura final, base no chão). x leste, y altura.
Cada placa é gravada com as duas faces e a mesma direção de luz nas duas, apontando para fora e para cima da copa:
assim a copa clareia em cima e escurece embaixo como um volume só, em vez de cada placa brilhar para um lado.
"""
import argparse, colorsys, io, json, math, random, struct
from PIL import Image

WOOD_HUE = 50.0      # matiz (graus) abaixo disto é madeira; acima, folha ou musgo
FOOT = 0.7           # até esta altura (m) é raiz: não estica quando o tronco é alongado
ROOT_TOP = 0.5       # pinheiro: do modelo gerado só fica a raiz, até esta altura (m); o tronco é refeito
UP = (0.0, 1.0, 0.0)


def add(a, b):
    return (a[0] + b[0], a[1] + b[1], a[2] + b[2])


def sub(a, b):
    return (a[0] - b[0], a[1] - b[1], a[2] - b[2])


def mul(a, k):
    return (a[0] * k, a[1] * k, a[2] * k)


def cross(a, b):
    return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])


def unit(a):
    n = math.sqrt(a[0] * a[0] + a[1] * a[1] + a[2] * a[2]) or 1.0
    return (a[0] / n, a[1] / n, a[2] / n)


def dist2(a, b):
    return (a[0] - b[0]) ** 2 + (a[1] - b[1]) ** 2 + (a[2] - b[2]) ** 2


class Cards:
    """As placas: vértices, direção de luz, posição na imagem, cor e triângulos."""

    def __init__(self):
        self.pos, self.nor, self.uv, self.col, self.idx = [], [], [], [], []

    def quad(self, corners, rect, normal, shade):
        """corners: pé-esquerda, pé-direita, ponta-direita, ponta-esquerda. rect: (u0, v0, u1, v1), pé em v1."""
        base = len(self.pos)
        u0, v0, u1, v1 = rect
        for p, t in zip(corners, ((u0, v1), (u1, v1), (u1, v0), (u0, v0))):
            self.pos.append(p)
            self.nor.append(normal)
            self.uv.append(t)
            self.col.append((shade, shade, shade, 1.0))
        self.idx += [base, base + 1, base + 2, base, base + 2, base + 3,      # frente
                     base, base + 2, base + 1, base, base + 3, base + 2]      # verso


def broadleaf(leaf_points, rng, tufts, scale):
    """Um tufo de duas placas cruzadas em cada ponto da copa antiga, e um miolo escuro para ela não ficar oca."""
    cards = Cards()
    ys = [p[1] for p in leaf_points]
    y_min, y_max = min(ys), max(ys)
    # a saia da copa (o quinto de baixo) fica sem folha: é o que deixa o tronco e os galhos à mostra
    leaf_points = [p for p in leaf_points if p[1] >= y_min + (y_max - y_min) * 0.2] or leaf_points
    center = (sum(p[0] for p in leaf_points) / len(leaf_points), y_min + (y_max - y_min) * 0.5,
              sum(p[2] for p in leaf_points) / len(leaf_points))
    # pontos bem espalhados pela copa: sempre o mais longe dos já escolhidos
    chosen = [leaf_points[rng.randrange(len(leaf_points))]]
    far = [dist2(p, chosen[0]) for p in leaf_points]
    while len(chosen) < min(tufts, len(leaf_points)):
        k = max(range(len(leaf_points)), key=far.__getitem__)
        chosen.append(leaf_points[k])
        far = [min(f, dist2(p, leaf_points[k])) for f, p in zip(far, leaf_points)]

    def tuft(at, out, size, shade):
        normal = unit(add(mul(out, 0.75), mul(UP, 0.6)))
        side = unit(cross(out, UP if abs(out[1]) < 0.9 else (1.0, 0.0, 0.0)))
        other = cross(out, side)
        spin = rng.uniform(0, math.tau)
        u = add(mul(side, math.cos(spin)), mul(other, math.sin(spin)))
        v = cross(out, u)
        h = size / 2.0
        for a, b in ((u, v), (out, u)):       # uma deitada na superfície da copa, outra atravessando-a
            tile = rng.randrange(4)
            rect = ((tile % 2) * 0.5, (tile // 2) * 0.5, (tile % 2) * 0.5 + 0.5, (tile // 2) * 0.5 + 0.5)
            cards.quad([add(at, add(mul(a, -h), mul(b, -h))), add(at, add(mul(a, h), mul(b, -h))),
                        add(at, add(mul(a, h), mul(b, h))), add(at, add(mul(a, -h), mul(b, h)))], rect, normal, shade)

    for p in chosen:
        out = unit(sub(p, center))
        height = (p[1] - y_min) / max(0.01, y_max - y_min)
        tuft(sub(p, mul(out, 0.3 * scale)), out, rng.uniform(1.7, 2.3) * scale, min(1.0, 0.62 + 0.38 * height + rng.uniform(-0.06, 0.06)))
    for _ in range(max(4, tufts // 4)):
        p = chosen[rng.randrange(len(chosen))]
        out = unit(sub(p, center))
        at = add(center, mul(sub(p, center), rng.uniform(0.35, 0.6)))
        tuft(at, out, rng.uniform(2.0, 2.6) * scale, rng.uniform(0.38, 0.5))
    return cards


def pine(axis, low, top, reach, rng):
    """Galhos em andares: cada um é uma placa quase deitada e outra em pé, do tronco para fora."""
    cards = Cards()
    start = low + 0.15
    end = top - 0.9
    tiers = int((end - start) / 0.36) + 1
    turn = rng.uniform(0, 360)
    for tier in range(tiers):
        t = tier / float(max(1, tiers - 1))
        y = start + (end - start) * t
        length = 0.55 + (reach - 0.55) * (1.0 - t) ** 0.9
        # os primeiros andares são ralos (aparece o tronco); o meio é cheio; a ponta afina
        count = 3 + int(t / 0.25 * 4) if t < 0.25 else int(round(7.5 - 3.5 * (t - 0.25) / 0.75))
        turn += 360.0 / count / 2.0 + rng.uniform(-8, 8)
        for i in range(count):
            az = math.radians(turn + i * 360.0 / count + rng.uniform(-9, 9))
            pitch = math.radians(-24 + 32 * t + rng.uniform(-5, 5))      # embaixo caem, em cima sobem um pouco
            flat = (math.cos(az), 0.0, math.sin(az))
            d = (flat[0] * math.cos(pitch), math.sin(pitch), flat[2] * math.cos(pitch))
            foot = (axis[0], y + rng.uniform(-0.1, 0.1), axis[1])
            reach_here = length * rng.uniform(0.86, 1.08)
            tip = add(foot, mul(d, reach_here))
            side = unit(cross(d, UP))
            rise = cross(side, d)
            normal = unit(add(mul(UP, 0.85), mul(flat, 0.5)))
            shade = min(1.0, 0.6 + 0.4 * t + rng.uniform(-0.07, 0.07))
            for across, width in ((side, reach_here * 0.55), (rise, reach_here * 0.38)):
                tile = rng.randrange(2)
                w = mul(across, width / 2.0)
                cards.quad([sub(foot, w), add(foot, w), add(tip, w), sub(tip, w)], (tile * 0.5, 0.0, tile * 0.5 + 0.5, 1.0), normal, shade)
    # a ponta: três placas em pé, cruzadas
    foot = (axis[0], top - 1.45, axis[1])
    tip = (axis[0], top + 0.05, axis[1])
    for k in range(3):
        az = math.radians(turn + k * 60.0)
        w = mul((math.cos(az), 0.0, math.sin(az)), 0.42)
        tile = rng.randrange(2)
        cards.quad([sub(foot, w), add(foot, w), add(tip, w), sub(tip, w)], (tile * 0.5, 0.0, tile * 0.5 + 0.5, 1.0), UP, 1.0)
    return cards


def bark_image(colors, rng):
    """Casca de árvore desenhada por conta: veios compridos na vertical, nas cores de madeira do modelo.
    Emenda dos dois lados (dá a volta no tronco) e em cima e embaixo (repete ao longo dele)."""
    size = 128
    ranked = sorted(colors, key=sum) or [(0.2, 0.15, 0.1), (0.4, 0.32, 0.24)]
    q = max(1, len(ranked) // 4)
    dark = [sum(c[i] for c in ranked[:q]) / q for i in range(3)]
    light = [sum(c[i] for c in ranked[-q:]) / q for i in range(3)]

    def layer(nx, ny):
        grid = [[rng.random() for _ in range(nx)] for _ in range(ny)]

        def at(x, y):
            fx, fy = x * nx / float(size), y * ny / float(size)
            x0, y0 = int(fx) % nx, int(fy) % ny
            x1, y1 = (x0 + 1) % nx, (y0 + 1) % ny
            tx, ty = fx - int(fx), fy - int(fy)
            tx, ty = tx * tx * (3 - 2 * tx), ty * ty * (3 - 2 * ty)
            top = grid[y0][x0] + (grid[y0][x1] - grid[y0][x0]) * tx
            low = grid[y1][x0] + (grid[y1][x1] - grid[y1][x0]) * tx
            return top + (low - top) * ty
        return at

    streak, mid, fine = layer(14, 2), layer(28, 6), layer(48, 20)
    img = Image.new("RGB", (size, size))
    out = img.load()
    for y in range(size):
        for x in range(size):
            v = 0.55 * streak(x, y) + 0.3 * mid(x, y) + 0.15 * fine(x, y)
            v = min(1.0, max(0.0, (v - 0.25) / 0.5)) ** 1.4          # sulcos escuros, cristas claras
            out[x, y] = tuple(min(255, int(255 * (dark[i] * 0.9 + (light[i] * 1.35 - dark[i] * 0.9) * v))) for i in range(3))
    data = io.BytesIO()
    img.save(data, "PNG")
    return data.getvalue()


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("entrada")
    ap.add_argument("saida")
    ap.add_argument("--tipo", required=True, choices=["larga", "pinheiro"])
    ap.add_argument("--folhas", required=True)
    ap.add_argument("--corte", type=float, required=True, help="altura (m) acima da qual a folha antiga sai")
    ap.add_argument("--tronco", type=float, default=None,
                    help="estica o tronco para a copa começar nesta altura (m); sem isto, começa no corte")
    ap.add_argument("--afinar", type=float, default=1.0,
                    help="com --tronco: quanto da grossura do tronco e da raiz sobra (1 = igual, 0.5 = metade)")
    ap.add_argument("--tufos", type=int, default=120, help="larga: quantos tufos de folha na copa")
    ap.add_argument("--copa", default="1,1",
                    help="larga: largura,altura da copa em relação à do modelo (0.6,0.7 = copa mais estreita e mais baixa)")
    ap.add_argument("--semente", type=int, default=7)
    args = ap.parse_args()
    rng = random.Random(args.semente)

    raw = open(args.entrada, "rb").read()
    assert raw[:4] == b"glTF", "não é um GLB"
    jlen = struct.unpack("<I", raw[12:16])[0]
    doc = json.loads(raw[20:20 + jlen])
    blen = struct.unpack("<I", raw[20 + jlen:24 + jlen])[0]
    blob = bytearray(raw[28 + jlen:28 + jlen + blen])
    assert len(doc["meshes"]) == 1 and len(doc["meshes"][0]["primitives"]) == 1, "esperava o modelo como veio do ajustar_prop"
    prim = doc["meshes"][0]["primitives"][0]

    def where(i):
        a = doc["accessors"][i]
        v = doc["bufferViews"][a["bufferView"]]
        return a, v.get("byteOffset", 0) + a.get("byteOffset", 0), v.get("byteStride", 0)

    def read(i, fmt):
        a, off, stride = where(i)
        stride = stride or struct.calcsize(fmt)
        return [struct.unpack_from(fmt, blob, off + k * stride) for k in range(a["count"])]

    pos = read(prim["attributes"]["POSITION"], "<fff")
    uvs = read(prim["attributes"]["TEXCOORD_0"], "<ff")
    mat = doc["materials"][prim["material"]]
    tex = doc["textures"][mat["pbrMetallicRoughness"]["baseColorTexture"]["index"]]
    view = doc["bufferViews"][doc["images"][tex["source"]]["bufferView"]]
    start = view.get("byteOffset", 0)
    img = Image.open(io.BytesIO(bytes(blob[start:start + view["byteLength"]]))).convert("RGB")
    w, h = img.size
    px = img.load()

    def color_at(u, t):
        return px[min(w - 1, max(0, int((u % 1.0) * w))), min(h - 1, max(0, int((t % 1.0) * h)))]

    a, off, stride = where(prim["indices"])
    fmt = {5123: "<H", 5125: "<I"}[a["componentType"]]
    size = struct.calcsize(fmt)
    idx = [struct.unpack_from(fmt, blob, off + k * size)[0] for k in range(a["count"])]

    # o tronco fica no meio do que é madeira logo abaixo do corte
    trunk = [pos[v] for v in set(idx) if args.corte - 0.9 <= pos[v][1] <= args.corte - 0.2] or pos
    axis = (sum(p[0] for p in trunk) / len(trunk), sum(p[2] for p in trunk) / len(trunk))

    keep, leaf_points, bark, reach = [], [], [], 0.0
    for k in range(0, len(idx), 3):
        tri = idx[k:k + 3]
        mid = [sum(pos[v][i] for v in tri) / 3.0 for i in range(3)]
        cs = [color_at(sum(wt[j] * uvs[tri[j]][0] for j in range(3)), sum(wt[j] * uvs[tri[j]][1] for j in range(3)))
              for wt in ((1 / 3, 1 / 3, 1 / 3), (0.6, 0.2, 0.2), (0.2, 0.6, 0.2), (0.2, 0.2, 0.6))]
        c = [sum(x[i] for x in cs) / len(cs) / 255.0 for i in range(3)]
        hue = colorsys.rgb_to_hsv(*c)[0] * 360.0
        radius = math.hypot(mid[0] - axis[0], mid[2] - axis[1])
        wood = hue < WOOD_HUE
        if args.tipo == "pinheiro":
            if mid[1] > args.corte:
                leaf_points.append(tuple(mid))
                reach = max(reach, radius)
            if wood and mid[1] < args.corte:
                bark.append(c)
                if max(pos[v][1] for v in tri) <= ROOT_TOP:
                    keep.extend(tri)                 # só a raiz fica
        elif mid[1] > args.corte and not wood:
            leaf_points.append(tuple(mid))
            reach = max(reach, radius)
        else:
            keep.extend(tri)
    assert leaf_points, "nenhuma folha achada acima do corte"
    def median_radius(lo, hi, among):
        rs = sorted(math.hypot(pos[v][0] - axis[0], pos[v][2] - axis[1]) for v in among if lo <= pos[v][1] <= hi)
        return rs[len(rs) // 2] if rs else None

    girth = (median_radius(args.corte - 0.5, args.corte, set(idx)) or 0.25) * args.afinar    # raio do tronco no corte
    flare = (median_radius(ROOT_TOP - 0.15, ROOT_TOP, set(keep)) or girth * 1.6) * args.afinar  # e no alto da raiz
    top = max(p[1] for p in pos)
    start_at = args.tronco if args.tronco else args.corte
    crown_w, crown_h = [float(x) for x in args.copa.split(",")]
    if start_at > args.corte or (crown_w, crown_h) != (1.0, 1.0):
        # O tronco estica do fim da raiz (FOOT) até o corte; o que está acima do corte só sobe junto.
        grow = (start_at - FOOT) / (args.corte - FOOT)
        lift = start_at - args.corte

        def raised(y):
            if y <= args.corte:
                return y if y <= FOOT else FOOT + (y - FOOT) * grow
            return start_at + (y - args.corte) * (crown_h if args.tipo == "larga" else 1.0)

        pa, poff, pstride = where(prim["attributes"]["POSITION"])
        pstride = pstride or 12
        # O tronco gerado é grosso demais para ficar comprido: tronco e raiz encolhem para o eixo (--afinar), e no
        # pinheiro o tronco ainda afina um quarto da raiz até o corte (lá nada do modelo fica acima do corte).
        taper = 0.25 if args.tipo == "pinheiro" else 0.0

        def slim(y):
            trunk_k = args.afinar * (1.0 - taper * min(1.0, max(0.0, (y - FOOT) / (args.corte - FOOT))))
            if y <= args.corte or args.tipo != "larga":
                return trunk_k
            blend = min(1.0, (y - args.corte) / 0.8)       # os galhos passam da grossura do tronco à largura da copa
            return trunk_k + (crown_w - trunk_k) * blend

        pos = [(axis[0] + (q[0] - axis[0]) * slim(q[1]), raised(q[1]), axis[1] + (q[2] - axis[1]) * slim(q[1])) for q in pos]
        for k, q in enumerate(pos):
            struct.pack_into("<fff", blob, poff + k * pstride, *q)
        pa["min"] = [min(q[i] for q in pos) for i in range(3)]
        pa["max"] = [max(q[i] for q in pos) for i in range(3)]
        if args.tipo == "larga":   # a copa da folha larga sobe com os galhos; o pinheiro mantém a altura total
            leaf_points = [(axis[0] + (q[0] - axis[0]) * crown_w, start_at + (q[1] - args.corte) * crown_h,
                            axis[1] + (q[2] - axis[1]) * crown_w) for q in leaf_points]
            top = start_at + (top - args.corte) * crown_h
            reach *= crown_w
        else:
            leaf_points = [(q[0], q[1] + lift, q[2]) for q in leaf_points]
    for k, v in enumerate(keep):
        struct.pack_into(fmt, blob, off + k * size, v)
    a["count"] = len(keep)

    cards = broadleaf(leaf_points, rng, args.tufos, min(1.0, (crown_w + 1.0) / 2.0)) if args.tipo == "larga" else pine(axis, start_at, top, reach, rng)

    def push(data, target=None):
        while len(blob) % 4:
            blob.append(0)
        v = {"buffer": 0, "byteOffset": len(blob), "byteLength": len(data)}
        if target:
            v["target"] = target
        blob.extend(data)
        doc["bufferViews"].append(v)
        return len(doc["bufferViews"]) - 1

    def accessor(rows, fmt_row, ctype, kind, target, bounds=False):
        data = b"".join(struct.pack(fmt_row, *r) if isinstance(r, tuple) else struct.pack(fmt_row, r) for r in rows)
        acc = {"bufferView": push(data, target), "componentType": ctype, "count": len(rows), "type": kind}
        if bounds:
            acc["min"] = [min(r[i] for r in rows) for i in range(3)]
            acc["max"] = [max(r[i] for r in rows) for i in range(3)]
        doc["accessors"].append(acc)
        return len(doc["accessors"]) - 1

    def primitive(p, n, t, i, material, colors=None):
        attrs = {"POSITION": accessor(p, "<fff", 5126, "VEC3", 34962, True), "NORMAL": accessor(n, "<fff", 5126, "VEC3", 34962),
                 "TEXCOORD_0": accessor(t, "<ff", 5126, "VEC2", 34962)}
        if colors:
            attrs["COLOR_0"] = accessor(colors, "<ffff", 5126, "VEC4", 34962)
        doc["meshes"][0]["primitives"].append({"attributes": attrs, "indices": accessor(i, "<H", 5123, "SCALAR", 34963),
                                               "material": material, "mode": 4})

    # a imagem das folhas entra no arquivo, com um material que recorta pelo transparente
    png = open(args.folhas, "rb").read()
    doc["images"].append({"bufferView": push(png), "mimeType": "image/png", "name": "lor_folhas_" + args.tipo})
    doc.setdefault("samplers", []).append({"magFilter": 9729, "minFilter": 9987, "wrapS": 33071, "wrapT": 33071})
    doc["textures"].append({"source": len(doc["images"]) - 1, "sampler": len(doc["samplers"]) - 1})
    doc["materials"].append({"name": "lor_folhas_" + args.tipo, "alphaMode": "MASK", "alphaCutoff": 0.45, "doubleSided": False,
                             "pbrMetallicRoughness": {"baseColorTexture": {"index": len(doc["textures"]) - 1},
                                                      "metallicFactor": 0.0, "roughnessFactor": 0.9}})
    assert len(cards.pos) < 65536
    primitive(cards.pos, cards.nor, cards.uv, cards.idx, len(doc["materials"]) - 1, cards.col)

    extra = 0
    if args.tipo == "pinheiro":
        # o tronco inteiro, fechado: oito lados, grosso onde sai da raiz, afinando até a ponta
        doc["images"].append({"bufferView": push(bark_image(bark, rng)), "mimeType": "image/png", "name": "lor_casca_pinheiro"})
        doc["samplers"].append({"magFilter": 9729, "minFilter": 9987, "wrapS": 10497, "wrapT": 10497})
        doc["textures"].append({"source": len(doc["images"]) - 1, "sampler": len(doc["samplers"]) - 1})
        doc["materials"].append({"name": "lor_casca_pinheiro", "doubleSided": False,
                                 "pbrMetallicRoughness": {"baseColorTexture": {"index": len(doc["textures"]) - 1},
                                                          "metallicFactor": 0.0, "roughnessFactor": 0.95}})
        sides = 8
        rings = ((0.1, flare), (ROOT_TOP + 0.3, girth * 1.12), (start_at, girth * 0.85), (top - 0.3, 0.025))
        p, n, t, i = [], [], [], []
        for y, r in rings:
            for s in range(sides + 1):                   # o primeiro ponto repete no fim: a casca emenda ali
                ang = s * math.tau / sides
                p.append((axis[0] + math.cos(ang) * r, y, axis[1] + math.sin(ang) * r))
                n.append((math.cos(ang), 0.0, math.sin(ang)))
                t.append((2.0 * s / sides, -y / 1.6))
        for ring in range(len(rings) - 1):
            for s in range(sides):
                b = ring * (sides + 1) + s
                c, d, e = b + 1, b + sides + 1, b + sides + 2
                i += [b, d, c, c, d, e]
        primitive(p, n, t, i, len(doc["materials"]) - 1)
        extra = len(i) // 3

    while len(blob) % 4:
        blob.append(0)
    doc["buffers"][0]["byteLength"] = len(blob)
    text = json.dumps(doc, separators=(",", ":")).encode("utf-8")
    text += b" " * (-len(text) % 4)
    total = 12 + 8 + len(text) + 8 + len(blob)
    with open(args.saida, "wb") as f:
        f.write(b"glTF" + struct.pack("<II", 2, total))
        f.write(struct.pack("<I", len(text)) + b"JSON" + text)
        f.write(struct.pack("<I", len(blob)) + b"BIN\x00" + bytes(blob))
    print("%s: altura=%.2f m | raio da copa=%.2f m | folha antiga tirada=%d triangulos | tronco=%d | placas=%d (%d triangulos) | total=%d | %d bytes" % (
        args.saida, top, reach, len(leaf_points), len(keep) // 3 + extra, len(cards.pos) // 4, len(cards.idx) // 3,
        len(keep) // 3 + extra + len(cards.idx) // 3, total))


main()
