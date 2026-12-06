# -*- coding: utf-8 -*-
"""Gera a colisão das peças do piloto de Lorencia e mede o encaixe de cada modelo nela (pipeline, seção 3, item 8).

    python Tools/Lorencia/gerar_colisao.py [pasta para os desenhos]

A colisão **segue a grade do mapa**, não a casca do modelo: cada peça fica com as caixas cheias dos volumes do
bloqueio que ela substitui (bloqueio.json, tirado da grade de terreno), passadas para o espaço do modelo. Grava
<peça>.colisao.json ao lado do GLB: caixas [x0, z0, x1, z1] em metros (x leste, z sul), do chão até "altura".
Quem lê é Client/Tools/lorencia_piloto.gd.

Depois mede o que se vê contra o que bloqueia, pela planta, na faixa de altura em que o herói esbarra (0,2 a 1,6 m
acima do piso): quanto da área bloqueada tem modelo por cima, e quanto do modelo fica em tile livre (o herói
atravessaria o que está vendo). Com a pasta, grava um desenho por peça: cinza = modelo, vermelho = colisão,
laranja = modelo em tile livre.
"""
import json, math, os, struct, sys
from PIL import Image, ImageDraw

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
ENV = os.path.join(REPO, "Client", "Assets", "Environment", "Lorencia")
TILE = 0.96
WALL = 1.8          # altura da colisão (m): a faixa que o gerador da grade de paredes do servidor testa
CELL = 0.12         # tamanho do quadradinho da medição (m): um oitavo de tile
BAND = (0.2, 1.6)   # faixa de altura medida, acima do piso em que o herói anda


def res(path):
    return os.path.join(REPO, "Client", path.replace("res://", "").replace("/", os.sep))


def footprint(glb, floor):
    """Quadradinhos da planta em que há modelo na faixa de altura, e a caixa do modelo em x e z."""
    raw = open(glb, "rb").read()
    jlen = struct.unpack("<I", raw[12:16])[0]
    doc = json.loads(raw[20:20 + jlen])
    blob = raw[28 + jlen:]
    cells, lo, hi = set(), [1e9, 1e9], [-1e9, -1e9]
    y0, y1 = floor + BAND[0], floor + BAND[1]
    for mesh in doc["meshes"]:
        for prim in mesh["primitives"]:
            a = doc["accessors"][prim["attributes"]["POSITION"]]
            v = doc["bufferViews"][a["bufferView"]]
            off = v.get("byteOffset", 0) + a.get("byteOffset", 0)
            stride = v.get("byteStride", 0) or 12
            pos = [struct.unpack_from("<fff", blob, off + k * stride) for k in range(a["count"])]
            ia = doc["accessors"][prim["indices"]]
            iv = doc["bufferViews"][ia["bufferView"]]
            fmt = {5123: "<H", 5125: "<I"}[ia["componentType"]]
            ioff = iv.get("byteOffset", 0) + ia.get("byteOffset", 0)
            idx = [struct.unpack_from(fmt, blob, ioff + k * struct.calcsize(fmt))[0] for k in range(ia["count"])]
            for k in range(0, len(idx), 3):
                p, q, r = pos[idx[k]], pos[idx[k + 1]], pos[idx[k + 2]]
                for c in (p, q, r):
                    lo[0], lo[1] = min(lo[0], c[0]), min(lo[1], c[2])
                    hi[0], hi[1] = max(hi[0], c[0]), max(hi[1], c[2])
                if max(p[1], q[1], r[1]) < y0 or min(p[1], q[1], r[1]) > y1:
                    continue
                longest = max(math.dist(p, q), math.dist(q, r), math.dist(r, p))
                n = max(1, int(longest / (CELL * 0.5)) + 1)
                for i in range(n + 1):
                    for j in range(n + 1 - i):
                        u, w = i / float(n), j / float(n)
                        t = 1.0 - u - w
                        y = p[1] * u + q[1] * w + r[1] * t
                        if y0 <= y <= y1:
                            cells.add((int(math.floor((p[0] * u + q[0] * w + r[0] * t) / CELL)),
                                       int(math.floor((p[2] * u + q[2] * w + r[2] * t) / CELL))))
    return cells, lo, hi


def merge(boxes):
    """Junta caixas que, somadas, dão um retângulo só (mesma largura e encostadas, ou uma dentro da outra)."""
    boxes = list(boxes)
    again = True
    while again:
        again = False
        for i in range(len(boxes)):
            for j in range(i + 1, len(boxes)):
                a, b = boxes[i], boxes[j]
                if a[0] == b[0] and a[2] == b[2] and a[1] <= b[3] + 0.011 and b[1] <= a[3] + 0.011:
                    boxes[i] = (a[0], min(a[1], b[1]), a[2], max(a[3], b[3]))
                elif a[1] == b[1] and a[3] == b[3] and a[0] <= b[2] + 0.011 and b[0] <= a[2] + 0.011:
                    boxes[i] = (min(a[0], b[0]), a[1], max(a[2], b[2]), a[3])
                else:
                    continue
                del boxes[j]
                again = True
                break
            if again:
                break
    return sorted(boxes)


def main():
    out_dir = sys.argv[1] if len(sys.argv) > 1 else None
    layout = json.load(open(os.path.join(ENV, "piloto.json"), encoding="utf-8"))
    block = json.load(open(os.path.join(ENV, "bloqueio.json"), encoding="utf-8"))
    skip = set(layout.get("sem_volumes", []))
    holes = layout.get("sem_chao", [])

    def replaced(v):
        t = v["tiles"]
        return v["tipo"] != "entorno" and (v["id"] in skip or any(h[0] <= t[0] and h[1] <= t[1] and t[2] <= h[2] and t[3] <= h[3] for h in holes))

    volumes = [v["tiles"] for v in block["volumes"] if replaced(v)]
    closed = set()          # todo tile em que não se anda, de qualquer volume (muralha, casa, fosso...)
    for v in block["volumes"]:
        for ty in range(int(v["tiles"][1]), int(v["tiles"][3]) + 1):
            for tx in range(int(v["tiles"][0]), int(v["tiles"][2]) + 1):
                closed.add((tx, ty))
    by_file = {}
    for p in layout["pecas"]:
        assert float(p.get("giro", 0)) == 0.0, "peça girada: falta girar as caixas"
        by_file.setdefault(p["arquivo"], []).append(p)

    for arquivo, pieces in by_file.items():
        glb = res(arquivo)
        name = os.path.splitext(os.path.basename(glb))[0]
        floor = -float(pieces[0].get("y", 0.0))        # o piso em que o herói anda, na altura do modelo
        if floor > 0.0:
            floor = round(floor, 2)                      # a ponte: o piso fica na altura zero do mundo
        cells, lo, hi = footprint(glb, floor)
        boxes = set()
        for p in pieces:
            tx, ty = float(p["tile"][0]), float(p["tile"][1])
            # o pedaço do mapa que é desta peça: a caixa do modelo, cortada a meio caminho da vizinha do mesmo arquivo
            # (um tile de folga em volta: a peça pode estar deslocada em relação aos volumes que substitui)
            x0, x1 = tx + lo[0] / TILE - 1.0, tx + hi[0] / TILE + 1.0
            ya, yb = ty - hi[1] / TILE - 1.0, ty - lo[1] / TILE + 1.0
            for other in pieces:
                if other is p:
                    continue
                ox, oy = float(other["tile"][0]), float(other["tile"][1])
                if abs(ox - tx) < 0.01 and abs(oy - ty) < (yb - ya) * 1.1:
                    if oy > ty:
                        yb = min(yb, (ty + oy) / 2.0)
                    else:
                        ya = max(ya, (ty + oy) / 2.0)
            for t in volumes:
                bx0, bx1 = max(x0, t[0]), min(x1, t[2] + 1)
                by0, by1 = max(ya, t[1]), min(yb, t[3] + 1)
                if bx1 - bx0 > 0.05 and by1 - by0 > 0.05:
                    # tile -> modelo: x = (tx' - tx) * TILE; z = -(ty' - ty) * TILE
                    boxes.add((round((bx0 - tx) * TILE, 2), round(-(by1 - ty) * TILE, 2),
                               round((bx1 - tx) * TILE, 2), round(-(by0 - ty) * TILE, 2)))
        boxes = merge(boxes)
        side = os.path.splitext(glb)[0] + ".colisao.json"
        with open(side, "w", encoding="utf-8", newline="\n") as f:
            json.dump({"versao": 1,
                       "origem": "Caixas cheias dos volumes do bloqueio que a peça substitui (a colisão segue a grade do mapa). "
                                 "Gerado por Tools/Lorencia/gerar_colisao.py; não editar à mão.",
                       "altura": WALL, "piso": floor, "caixas": [list(b) for b in boxes]}, f, ensure_ascii=False, indent=1)
            f.write("\n")

        tx0, ty0 = float(pieces[0]["tile"][0]), float(pieces[0]["tile"][1])

        def blocked(cx, cz):
            x, z = (cx + 0.5) * CELL, (cz + 0.5) * CELL
            if any(b[0] <= x <= b[2] and b[1] <= z <= b[3] for b in boxes):
                return True
            return (int(math.floor(tx0 + x / TILE)), int(math.floor(ty0 - z / TILE))) in closed    # fosso, muralha...

        area = CELL * CELL
        outside = [c for c in cells if not blocked(*c)]
        box_cells = set()
        for b in boxes:
            for cx in range(int(math.floor(b[0] / CELL)), int(math.ceil(b[2] / CELL))):
                for cz in range(int(math.floor(b[1] / CELL)), int(math.ceil(b[3] / CELL))):
                    box_cells.add((cx, cz))
        far = 0.0
        for c in outside:
            x, z = (c[0] + 0.5) * CELL, (c[1] + 0.5) * CELL
            far = max(far, min(math.hypot(max(b[0] - x, 0.0, x - b[2]), max(b[1] - z, 0.0, z - b[3])) for b in boxes))
        print("%s: %d caixas | área bloqueada %.1f m2, com modelo por cima %.0f%% | modelo em tile livre %.1f m2 (até %.2f m para fora) -> %s" % (
            name, len(boxes), len(box_cells) * area, 100.0 * len(box_cells & cells) / max(1, len(box_cells)),
            len(outside) * area, far, os.path.relpath(side, REPO)))

        if out_dir:
            os.makedirs(out_dir, exist_ok=True)
            px = 6                                       # pixels por quadradinho: 48 por tile
            x_lo = int(math.floor(min(lo[0], min(b[0] for b in boxes)) / CELL)) - 8
            x_hi = int(math.ceil(max(hi[0], max(b[2] for b in boxes)) / CELL)) + 8
            z_lo = int(math.floor(min(lo[1], min(b[1] for b in boxes)) / CELL)) - 8
            z_hi = int(math.ceil(max(hi[1], max(b[3] for b in boxes)) / CELL)) + 8
            img = Image.new("RGB", ((x_hi - x_lo) * px, (z_hi - z_lo) * px), (236, 232, 222))
            d = ImageDraw.Draw(img, "RGBA")
            for cx, cz in box_cells:
                d.rectangle([(cx - x_lo) * px, (cz - z_lo) * px, (cx - x_lo + 1) * px - 1, (cz - z_lo + 1) * px - 1], fill=(214, 60, 50, 90))
            for cx, cz in cells:
                color = (70, 70, 70, 255) if blocked(cx, cz) else (240, 140, 20, 255)
                d.rectangle([(cx - x_lo) * px + 1, (cz - z_lo) * px + 1, (cx - x_lo + 1) * px - 2, (cz - z_lo + 1) * px - 2], fill=color)
            # a grade de tiles do mapa (o tile da peça pode ser quebrado: a grade não passa pelo zero do modelo)
            tx, ty = float(pieces[0]["tile"][0]), float(pieces[0]["tile"][1])
            for gx in range(int(tx + x_lo * CELL / TILE) - 1, int(tx + x_hi * CELL / TILE) + 2):
                X = ((gx - tx) * TILE / CELL - x_lo) * px
                d.line([X, 0, X, img.size[1]], fill=(0, 0, 0, 60))
                d.text((X + 3, 3), str(gx), fill=(0, 0, 0, 200))
            for gy in range(int(ty - z_hi * CELL / TILE) - 1, int(ty - z_lo * CELL / TILE) + 2):
                Z = (-(gy - ty) * TILE / CELL - z_lo) * px
                d.line([0, Z, img.size[0], Z], fill=(0, 0, 0, 60))
                d.text((3, Z - 12), str(gy), fill=(0, 0, 0, 200))
            for b in boxes:
                d.rectangle([(b[0] / CELL - x_lo) * px, (b[1] / CELL - z_lo) * px, (b[2] / CELL - x_lo) * px, (b[3] / CELL - z_lo) * px], outline=(190, 30, 30, 255), width=2)
            img.save(os.path.join(out_dir, name + "_colisao.png"))


if __name__ == "__main__":
    main()
