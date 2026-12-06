#!/usr/bin/env python3
"""Decisão #167: gera o terreno de Lorencia a partir da planta (bloqueio.json): o relevo do fosso, a máscara do chão,
o mato, as folhas caídas e as pedras.

A colisão não muda: continua sendo a da grade (DEC-156). Isto é só desenho.
  - Fora do fosso o chão fica exatamente na altura zero (o herói anda no plano).
  - O fosso deixa de ter parede em degrau: a margem desce em rampa até o leito, e os cantos em escada são arredondados
    (só se acrescenta terra por dentro do fosso; nenhum tile livre perde chão).
  - Massa bloqueada do campo que não chega a ser fosso (ilha pequena, faixa fina, braço longe da água) não vira
    buraco nem fica como grama: ganha pedras, ou cerca quando é uma linha reta (objeto com altura em tile bloqueado).
    A conferência no fim recusa tile bloqueado do entorno sem água, margem ou objeto ("parede invisível").
  - As estradas de terra desviam das árvores e acabam antes da primeira que não dá para desviar.
  - Mato (tufos de até 0,48 m, alguns com flor) só na grama de fora; folhas caídas em volta dos troncos. São forração:
    não têm colisão e o herói passa por cima, como a grama do MU.

Saída em Client/Assets/Environment/Lorencia/Terreno/:
  lor_terreno.glb            malhas "terreno" (chão e fosso) e "rocha" (uma pedra, repetida pelo carregador)
  lor_terreno_mascara.png    1.024 px, 4 px por tile, a linha 0 é o tile_y 0: R calçamento, G terra, B variação, A desgaste
  lor_terreno_mato.bin       os lotes de cópias (MultiMesh) em float32: 12 de transformação + 4 de dados por cópia
  lor_terreno.json           o índice dos lotes e os números usados
e, em lugares/campo.json, as cercas do campo (peças do kit de móveis), lidas como qualquer outro lugar.

Uso: python Tools/Lorencia/gerar_terreno.py
"""
import json
import math
import os
import struct

import numpy as np
from PIL import Image, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
LOR = os.path.join(ROOT, "Client", "Assets", "Environment", "Lorencia")
OUT = os.path.join(LOR, "Terreno")

N = 256            # tiles por lado
TILE = 0.96
HALF = 122.88
S = 4              # pontos da máscara por tile
DEPTH = 2.7        # fundo do fosso (m abaixo do chão); a água fica em -1,6 (WATER_Y do carregador)
BANK = (0.15, 2.3) # a rampa da margem, em tiles a partir da borda do tile livre
MARGIN = 6         # tiles de malha fina além da janela da planta
CHUNK = 24.576     # lado de um lote de mato (m): 10 por lado do mapa
SKIRT = 60.0       # quanto o chão liso passa da borda do mapa (m)


def fbm(size, seed, beta=2.4, low=1.0):
    rng = np.random.default_rng(seed)
    fx = np.fft.fftfreq(size)[:, None] * size
    fy = np.fft.fftfreq(size)[None, :] * size
    f = np.sqrt(fx * fx + fy * fy)
    f[0, 0] = 1.0
    amp = 1.0 / np.power(np.maximum(f, low), beta / 2.0 + 0.5)
    amp[0, 0] = 0.0
    field = np.real(np.fft.ifft2(amp * np.exp(1j * rng.uniform(0, 2 * math.pi, (size, size)))))
    field -= field.min()
    return (field / field.max()).astype(np.float32)


def smoothstep(a, b, x):
    t = np.clip((x - a) / (b - a), 0.0, 1.0)
    return t * t * (3 - 2 * t)


def rect_mask(rects):
    m = np.zeros((N, N), dtype=bool)
    for r in rects:
        m[int(r[1]):int(r[3]) + 1, int(r[0]):int(r[2]) + 1] = True
    return m


def up(mask):
    return np.kron(mask.astype(np.uint8), np.ones((S, S), dtype=np.uint8)).astype(bool)


def blur(arr, sigma):
    img = Image.fromarray((np.clip(arr, 0, 1) * 255).astype(np.uint8), "L").filter(ImageFilter.GaussianBlur(sigma))
    return np.asarray(img, dtype=np.float32) / 255.0


def distance_to(mask, radius):
    """Distância (em pontos) de cada ponto ao ponto verdadeiro mais próximo, até 'radius'."""
    h, w = mask.shape
    best = np.full((h, w), float(radius), dtype=np.float32)
    best[mask] = 0.0
    pad = np.pad(mask, radius, constant_values=False)
    for dy in range(-radius, radius + 1):
        for dx in range(-radius, radius + 1):
            d = math.hypot(dx, dy)
            if d == 0 or d > radius:
                continue
            shifted = pad[radius + dy:radius + dy + h, radius + dx:radius + dx + w]
            np.minimum(best, np.where(shifted, d, radius), out=best)
    return best


def components(mask):
    """Rótulos das ilhas (vizinhança de 4) e o tamanho de cada uma."""
    label = np.zeros(mask.shape, dtype=np.int32)
    sizes = [0]
    for y, x in zip(*np.nonzero(mask)):
        if label[y, x]:
            continue
        sizes.append(0)
        stack = [(y, x)]
        label[y, x] = len(sizes) - 1
        while stack:
            cy, cx = stack.pop()
            sizes[-1] += 1
            for ny, nx in ((cy + 1, cx), (cy - 1, cx), (cy, cx + 1), (cy, cx - 1)):
                if 0 <= ny < N and 0 <= nx < N and mask[ny, nx] and not label[ny, nx]:
                    label[ny, nx] = len(sizes) - 1
                    stack.append((ny, nx))
    return label, sizes


def world(tx, ty):
    return tx * TILE - HALF, -(ty * TILE - HALF)


# ---------------------------------------------------------------------------------------------------------------------
def boulder():
    """Uma pedra: esfera de triângulos amassada por ondas, mais larga que alta, com a base enterrada."""
    t = (1 + 5 ** 0.5) / 2
    verts = [(-1, t, 0), (1, t, 0), (-1, -t, 0), (1, -t, 0), (0, -1, t), (0, 1, t), (0, -1, -t), (0, 1, -t),
             (t, 0, -1), (t, 0, 1), (-t, 0, -1), (-t, 0, 1)]
    faces = [(0, 11, 5), (0, 5, 1), (0, 1, 7), (0, 7, 10), (0, 10, 11), (1, 5, 9), (5, 11, 4), (11, 10, 2), (10, 7, 6),
             (7, 1, 8), (3, 9, 4), (3, 4, 2), (3, 2, 6), (3, 6, 8), (3, 8, 9), (4, 9, 5), (2, 4, 11), (6, 2, 10),
             (8, 6, 7), (9, 8, 1)]
    verts = [np.array(v, dtype=np.float64) / np.linalg.norm(v) for v in verts]
    for _ in range(2):
        cache = {}
        new_faces = []

        def mid(a, b):
            key = (min(a, b), max(a, b))
            if key not in cache:
                m = verts[a] + verts[b]
                verts.append(m / np.linalg.norm(m))
                cache[key] = len(verts) - 1
            return cache[key]

        for (a, b, c) in faces:
            ab, bc, ca = mid(a, b), mid(b, c), mid(c, a)
            new_faces += [(a, ab, ca), (b, bc, ab), (c, ca, bc), (ab, bc, ca)]
        faces = new_faces
    p = np.array(verts)
    lump = (1.0 + 0.16 * np.sin(p[:, 0] * 3.1 + 0.4) * np.cos(p[:, 2] * 2.7 + 1.3) + 0.12 * np.sin(p[:, 1] * 4.3 + p[:, 0] * 2.2)
            + 0.07 * np.cos(p[:, 2] * 6.1 + p[:, 1] * 3.3))
    p = p * lump[:, None] * 0.42
    p[:, 1] = p[:, 1] * 0.72 + 0.12          # mais larga que alta; a base fica 0,18 m abaixo do chão
    p[:, 1] = np.maximum(p[:, 1], -0.12)
    f = np.array(faces, dtype=np.uint32)
    normals = np.zeros_like(p)
    fn = np.cross(p[f[:, 1]] - p[f[:, 0]], p[f[:, 2]] - p[f[:, 0]])
    for k in range(3):
        np.add.at(normals, f[:, k], fn)
    normals /= np.linalg.norm(normals, axis=1)[:, None]
    return p.astype(np.float32), normals.astype(np.float32), f


def write_glb(path, meshes):
    """meshes: lista de (nome, posições float32 Nx3, normais Nx3, índices uint32 Mx3)."""
    blob = bytearray()
    views, accessors, mesh_list, nodes = [], [], [], []

    def add(data, target, comp, kind, count, bounds=None):
        while len(blob) % 4:
            blob.append(0)
        views.append({"buffer": 0, "byteOffset": len(blob), "byteLength": len(data), "target": target})
        blob.extend(data)
        acc = {"bufferView": len(views) - 1, "componentType": comp, "count": count, "type": kind}
        if bounds:
            acc["min"], acc["max"] = bounds
        accessors.append(acc)
        return len(accessors) - 1

    for (name, pos, nor, idx) in meshes:
        a_pos = add(pos.tobytes(), 34962, 5126, "VEC3", len(pos), (pos.min(axis=0).tolist(), pos.max(axis=0).tolist()))
        a_nor = add(nor.tobytes(), 34962, 5126, "VEC3", len(nor))
        a_idx = add(idx.astype(np.uint32).tobytes(), 34963, 5125, "SCALAR", idx.size)
        mesh_list.append({"name": name, "primitives": [{"attributes": {"POSITION": a_pos, "NORMAL": a_nor}, "indices": a_idx}]})
        nodes.append({"name": name, "mesh": len(mesh_list) - 1})
    doc = {"asset": {"version": "2.0", "generator": "Tools/Lorencia/gerar_terreno.py"}, "scene": 0,
           "scenes": [{"nodes": list(range(len(nodes)))}], "nodes": nodes, "meshes": mesh_list,
           "accessors": accessors, "bufferViews": views, "buffers": [{"byteLength": len(blob)}]}
    text = json.dumps(doc, separators=(",", ":")).encode("utf-8")
    text += b" " * (-len(text) % 4)
    while len(blob) % 4:
        blob.append(0)
    with open(path, "wb") as f:
        f.write(struct.pack("<III", 0x46546C67, 2, 12 + 8 + len(text) + 8 + len(blob)))
        f.write(struct.pack("<II", len(text), 0x4E4F534A))
        f.write(text)
        f.write(struct.pack("<II", len(blob), 0x004E4942))
        f.write(blob)


def batches(points, chunk=CHUNK):
    """points: lista de (x, z, 12 floats de base+origem relativa..., 4 de dados). Agrupa por quadrado do mapa.
    Cada ponto é (x, y, z, giro em rad, escala, d0, d1, d2, d3). Devolve (índice, dados float32)."""
    groups = {}
    for p in points:
        key = (int((p[0] + HALF) // chunk), int((p[2] + HALF) // chunk))
        groups.setdefault(key, []).append(p)
    index, data = [], []
    offset = 0
    for key in sorted(groups):
        cx = (key[0] + 0.5) * chunk - HALF
        cz = (key[1] + 0.5) * chunk - HALF
        rows = []
        for item in groups[key]:
            (x, y, z, yaw, scale, d0, d1, d2, d3) = item[:9]
            tall = item[9] if len(item) > 9 else scale      # as pedras têm altura própria
            c, s = math.cos(yaw) * scale, math.sin(yaw) * scale
            # base girada em Y: colunas X = (c, 0, -s), Y = (0, altura, 0), Z = (s, 0, c); o buffer vai por linhas
            rows += [c, 0.0, s, x - cx, 0.0, tall, 0.0, y, -s, 0.0, c, z - cz, d0, d1, d2, d3]
        index.append({"centro": [round(cx, 3), round(cz, 3)], "n": len(groups[key]), "inicio": offset})
        offset += len(rows)
        data += rows
    return index, data


def main():
    os.makedirs(OUT, exist_ok=True)
    plan = json.load(open(os.path.join(LOR, "bloqueio.json"), encoding="utf-8"))
    ring = json.load(open(os.path.join(LOR, "muralha.json"), encoding="utf-8"))
    trees = json.load(open(os.path.join(LOR, "arvores.json"), encoding="utf-8"))
    win = [int(v) for v in plan["janela"]]

    moat = rect_mask([v["tiles"] for v in plan["volumes"] if v["tipo"] == "entorno"])
    solid = rect_mask([v["tiles"] for v in plan["volumes"] if v["tipo"] != "entorno"])
    paved = rect_mask(plan["chao_cidade"])
    holes = rect_mask(ring.get("sem_chao", []))

    holes_px = up(holes)
    bed = fbm(N * S, 7, 2.6)

    def relief(dig_tiles):
        dig_px_ = up(dig_tiles)
        land_ = ~dig_px_
        rounded = (blur(land_.astype(np.float32), 3.0) > 0.5) & ~holes_px
        land2_ = land_ | rounded
        d_tiles = distance_to(land2_, 4 * S) / float(S)
        slope = smoothstep(BANK[0], BANK[1], d_tiles)
        h = -DEPTH * slope + (bed - 0.5) * 0.5 * slope
        h[land2_] = 0.0
        return land_, land2_, h

    def per_tile(h):
        return h.reshape(N, S, N, S).transpose(0, 2, 1, 3).reshape(N, N, S * S)

    # O que é fosso e o que é obstáculo do campo. Fosso é a massa bloqueada que de fato vira água ou margem funda.
    # O resto (ilha pequena, faixa de um tile que o arredondamento encheria, braço a mais de 3 tiles da água aberta)
    # ficaria como grama com colisão, a "parede invisível" que o crítico achou: vira pedra ou cerca.
    label, sizes = components(moat)
    field = np.zeros((N, N), dtype=bool)
    for i in range(1, len(sizes)):
        if sizes[i] <= 3:
            field |= label == i
    def far_from_water(h):
        """Tiles a mais de 2,9 tiles da água aberta (corpo d'água de 8 tiles ou mais; fio d'água não conta)."""
        wet = (per_tile(h) < -1.6).mean(axis=-1) >= 0.25
        wl, ws = components(wet)
        open_water = np.zeros((N, N), dtype=bool)
        for i in range(1, len(ws)):
            if ws[i] >= 8:
                open_water |= wl == i
        return distance_to(open_water, 5) > 2.9

    def flat(h, limit=-0.05):
        """Tiles em que a escavação não chegou: o chão ficou plano, na altura da grama (parecer do crítico, M-14)."""
        return per_tile(h).mean(axis=-1) > limit

    for _ in range(12):
        dig = (moat & ~field) | holes
        land, land2, height = relief(dig)
        more = moat & ~field & ~holes & (far_from_water(height) | flat(height))
        if not more.any():
            break
        field |= more
    dig = (moat & ~field) | holes
    land, land2, height = relief(dig)
    if os.environ.get("LOR_DEPURA_TILES"):   # ex.: LOR_DEPURA_TILES="96,117;174,121" mostra a vizinhança e sai
        tiles_h = per_tile(height)
        for pair in os.environ["LOR_DEPURA_TILES"].split(";"):
            cx, cy = (int(v) for v in pair.split(","))
            print("tile", cx, cy)
            for y in range(cy + 3, cy - 4, -1):
                print("  %3d " % y + " ".join("%s%s%5.2f/%3d%%" % (
                    "M" if moat[y, x] else ".", "c" if field[y, x] else ("f" if dig[y, x] else "."),
                    tiles_h[y, x].mean(), round(100 * (tiles_h[y, x] < -0.3).mean())) for x in range(cx - 3, cx + 4)))
        raise SystemExit(0)
    height[holes_px] = np.minimum(height[holes_px], -0.35)   # debaixo das pontes o chão nunca encosta no piso delas
    dig_px = up(dig)

    # Linha reta de 3 ou mais tiles, com um tile de largura: cerca. O resto: pedras.
    fence_h = np.zeros((N, N), dtype=bool)
    fence_v = np.zeros((N, N), dtype=bool)
    for y in range(1, N - 1):
        x = 0
        while x < N:
            if field[y, x]:
                x1 = x
                while x1 + 1 < N and field[y, x1 + 1]:
                    x1 += 1
                if x1 - x + 1 >= 3:
                    for k in range(x, x1 + 1):
                        if not field[y - 1, k] and not field[y + 1, k]:
                            fence_h[y, k] = True
                x = x1 + 1
            else:
                x += 1
    for x in range(1, N - 1):
        y = 0
        while y < N:
            if field[y, x]:
                y1 = y
                while y1 + 1 < N and field[y1 + 1, x]:
                    y1 += 1
                if y1 - y + 1 >= 3:
                    for k in range(y, y1 + 1):
                        if not field[k, x - 1] and not field[k, x + 1] and not fence_h[k, x]:
                            fence_v[k, x] = True
                y = y1 + 1
            else:
                y += 1
    # trecho de cerca de 1 ou 2 tiles (sobrou entre pedras) volta a ser pedra
    for grid, axis in ((fence_h, 1), (fence_v, 0)):
        gl, gs = components(grid)
        for i in range(1, len(gs)):
            if gs[i] < 3:
                grid[gl == i] = False
    # Tile da beira do fosso em que a rampa mal começa (média acima de -0,09 m): parece grama e é bloqueado. Ganha
    # pedra por cima, sem deixar de ser fosso: mudar o relevo ali faria o vizinho ficar raso também, em cascata.
    bank_rocks = moat & ~field & ~holes & flat(height, -0.09)
    rock_tiles = (field & ~fence_h & ~fence_v) | bank_rocks

    # malha: um vértice a cada meio tile, na região da planta mais uma margem
    rx0, ry0 = max(0, win[0] - MARGIN), max(0, win[1] - MARGIN)
    rx1, ry1 = min(N, win[2] + 1 + MARGIN), min(N, win[3] + 1 + MARGIN)
    step = S // 2
    gx = np.arange(rx0 * S, rx1 * S + 1, step)
    gy = np.arange(ry0 * S, ry1 * S + 1, step)
    padded = np.pad(height, 1, mode="edge")
    # altura no canto do ponto = a maior das quatro células em volta (terra firme vence: a borda do tile fica em zero)
    corner = np.maximum(np.maximum(padded[:-1, :-1], padded[1:, :-1]), np.maximum(padded[:-1, 1:], padded[1:, 1:]))
    hv = corner[np.ix_(gy, gx)].astype(np.float32)
    cell = TILE / S * step
    px = gx.astype(np.float32) / S * TILE - HALF
    pz = -(gy.astype(np.float32) / S * TILE - HALF)
    xx, zz = np.meshgrid(px, pz)
    pos = np.stack([xx, hv, zz], axis=-1).reshape(-1, 3).astype(np.float32)
    dhx = np.gradient(hv, cell, axis=1)
    dhz = -np.gradient(hv, cell, axis=0)       # z cresce para o sul, e a linha da grade cresce para o norte
    nor = np.stack([-dhx, np.ones_like(hv), -dhz], axis=-1)
    nor /= np.linalg.norm(nor, axis=-1, keepdims=True)
    nor = nor.reshape(-1, 3).astype(np.float32)
    cols, rows = len(gx), len(gy)
    a = (np.arange(rows - 1)[:, None] * cols + np.arange(cols - 1)[None, :]).reshape(-1)   # (x0, z do sul... linha j)
    b = a + 1
    c = a + cols + 1
    d = a + cols
    # linha j+1 fica ao norte (z menor). Visto de cima, anti-horário: a, b, c e a, c, d.
    idx = np.concatenate([np.stack([a, b, c], axis=1), np.stack([a, c, d], axis=1)]).astype(np.uint32)

    # o chão liso do resto do mapa: quatro faixas em volta da região
    x0, x1 = float(px[0]), float(px[-1])
    z_s, z_n = float(pz[0]), float(pz[-1])
    lo, hi = -HALF - SKIRT, HALF + SKIRT
    extra_pos, extra_idx = [], []

    def quad(xa, xb, za, zb):   # za é o sul (z maior)
        base = len(pos) + len(extra_pos)
        extra_pos.extend([(xa, 0.0, za), (xb, 0.0, za), (xb, 0.0, zb), (xa, 0.0, zb)])
        extra_idx.extend([(base, base + 1, base + 2), (base, base + 2, base + 3)])

    quad(lo, x0, hi, lo)
    quad(x1, hi, hi, lo)
    quad(x0, x1, hi, z_s)
    quad(x0, x1, z_n, lo)
    pos = np.concatenate([pos, np.array(extra_pos, dtype=np.float32)])
    nor = np.concatenate([nor, np.tile(np.array([[0, 1, 0]], dtype=np.float32), (len(extra_pos), 1))])
    idx = np.concatenate([idx, np.array(extra_idx, dtype=np.uint32)])

    rock_pos, rock_nor, rock_idx = boulder()
    write_glb(os.path.join(OUT, "lor_terreno.glb"), [("terreno", pos, nor, idx), ("rocha", rock_pos, rock_nor, rock_idx)])

    # ---- máscara ------------------------------------------------------------------------------------------------
    size = N * S
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32)
    tx = (xx + 0.5) / S
    ty = (yy + 0.5) / S
    paved_px = blur(up(paved).astype(np.float32), 1.3)

    # Estradas de terra: saem das quatro pontes com um vaivém leve. Cada uma escolhe o vaivém que passa mais longe das
    # árvores e da massa bloqueada, e acaba antes do primeiro obstáculo que não dá para desviar (ou na borda do mapa).
    tree_pts = np.array([[float(t[1]), float(t[2])] for t in trees["arvores"]], dtype=np.float32)
    by, bx = np.nonzero(solid | field)
    block_pts = np.stack([bx + 0.5, by + 0.5], axis=1).astype(np.float32)
    obstacles = np.concatenate([tree_pts, block_pts])
    clearance = np.concatenate([np.full(len(tree_pts), 3.0), np.full(len(block_pts), 2.0)]).astype(np.float32)

    def road(horizontal, center, start, outward):
        along_o = obstacles[:, 0] if horizontal else obstacles[:, 1]
        across_o = obstacles[:, 1] if horizontal else obstacles[:, 0]
        far_o = (start - along_o) * outward
        limit = (start if outward > 0 else N - start) - 2.0          # até a borda do mapa

        def middle(along, far, amp, phase):
            return center + np.clip(far / 14.0, 0, 1) * (amp * np.sin(along * 0.105 + phase) + 0.45 * amp * np.sin(along * 0.23 + 1.7 + phase))

        best = (-1.0, 2.4, 0.0)
        for amp in (2.4, 1.6, 3.2, 0.8):
            for phase in np.arange(0.0, 6.28, 0.26):
                hit = (far_o > 1.0) & (np.abs(across_o - middle(along_o, far_o, amp, phase)) < clearance)
                reach = float(far_o[hit].min()) if hit.any() else limit
                if reach > best[0] + 0.5:
                    best = (reach, amp, float(phase))
        reach, amp, phase = best
        along = tx if horizontal else ty
        across = ty if horizontal else tx
        far = (start - along) * outward
        half = 1.75 - 0.35 * np.clip(far / 60.0, 0, 1)
        r = 1.0 - smoothstep(half - 0.5, half + 0.6, np.abs(across - middle(along, far, amp, phase)))
        fade = 1.0 - smoothstep(min(reach, limit) - 9.0, min(reach, limit) - 3.0, far)
        print("estrada %s: vai %.0f tiles (vaivém %.1f)" % ("leste-oeste" if horizontal else "norte-sul", min(reach, limit), amp))
        return r * fade * (far > -3.0)

    roads = np.maximum.reduce([
        road(False, 134.0, 91.0, 1.0),        # sul
        road(False, 134.0, 164.0, -1.0),      # norte
        road(True, 128.0, 98.0, 1.0),         # oeste
        road(True, 127.4, 170.0, -1.0),       # leste (ao sul da saída há pedras: a estrada encosta no norte)
    ])
    patch_noise = fbm(size, 21, 2.9, low=3.0)
    patches = smoothstep(0.66, 0.74, patch_noise)
    trunk = np.zeros((size, size), dtype=np.float32)            # terra batida no pé das árvores
    for t in trees["arvores"]:
        cx, cy = float(t[1]) * S, float(t[2]) * S
        r = 5
        x_lo, x_hi = int(max(0, cx - r)), int(min(size, cx + r + 1))
        y_lo, y_hi = int(max(0, cy - r)), int(min(size, cy + r + 1))
        sub = np.hypot(xx[y_lo:y_hi, x_lo:x_hi] - cx, yy[y_lo:y_hi, x_lo:x_hi] - cy)
        trunk[y_lo:y_hi, x_lo:x_hi] = np.maximum(trunk[y_lo:y_hi, x_lo:x_hi], 1.0 - smoothstep(1.5, 4.5, sub))
    dirt = np.clip(np.maximum(roads, np.maximum(patches * 0.9, trunk * 0.7)), 0, 1)
    tone = fbm(size, 22, 3.0)
    solid_px = up(solid)
    wear = (1.0 - smoothstep(0.0, 1.3 * S, distance_to(solid_px, 2 * S))) * (0.45 + 0.55 * fbm(size, 23, 2.2))
    wear[solid_px] = 0.6
    mask = np.stack([paved_px, dirt, tone, np.clip(wear, 0, 1)], axis=-1)
    Image.fromarray((np.clip(mask, 0, 1) * 255).astype(np.uint8), "RGBA").save(os.path.join(OUT, "lor_terreno_mascara.png"))

    # ---- mato, folhas e pedras ----------------------------------------------------------------------------------
    rng = np.random.default_rng(167)
    clump = fbm(size, 31, 2.4, low=2.0)
    tree_xy = np.array([[float(t[1]), float(t[2])] for t in trees["arvores"]], dtype=np.float32)
    tree_cell = {}
    for i, (x, y) in enumerate(tree_xy):
        tree_cell.setdefault((int(x), int(y)), []).append(i)

    def near_trunk(x, y, radius):
        for cy in (int(y) - 1, int(y), int(y) + 1):
            for cx in (int(x) - 1, int(x), int(x) + 1):
                for i in tree_cell.get((cx, cy), []):
                    if math.hypot(tree_xy[i][0] - x, tree_xy[i][1] - y) < radius:
                        return True
        return False

    near_bridge = distance_to(holes, 2) < 1.5             # os postes das pontas das pontes
    not_ground = dig | solid | field | paved | near_bridge   # onde não nasce mato
    spacing = 0.6 / TILE                                 # um candidato a cada 0,6 m
    tufts = []
    for gy_ in np.arange(0.5, N - 0.5, spacing):
        for gx_ in np.arange(0.5, N - 0.5, spacing):
            x = gx_ + rng.uniform(-0.45, 0.45) * spacing
            y = gy_ + rng.uniform(-0.45, 0.45) * spacing
            ix, iy = int(x), int(y)
            if ix < 0 or iy < 0 or ix >= N or iy >= N or not_ground[iy, ix]:
                continue
            px_, py_ = min(size - 1, int(x * S)), min(size - 1, int(y * S))
            if paved_px[py_, px_] > 0.08 or land2[py_, px_] != land[py_, px_]:
                continue
            chance = float(smoothstep(0.3, 0.62, clump[py_, px_])) * (1.0 - float(dirt[py_, px_])) ** 2
            if rng.random() > 0.12 + chance * 0.8 or near_trunk(x, y, 0.5):
                continue
            wx, wz = world(x, y)
            flower = rng.random() < 0.07
            variant = 3 if flower else int(rng.integers(0, 3))
            tufts.append((wx, 0.0, wz, rng.uniform(0, math.pi), rng.uniform(0.8, 1.28), float(variant),
                          rng.uniform(0.82, 1.12), rng.uniform(0, 6.28), 0.0))

    fallen = []
    kinds = trees["tipos"]
    for t in trees["arvores"]:
        name = kinds[int(t[0])]["nome"]
        count = 0 if name.endswith("_b") else int(rng.integers(5, 10))   # o pinheiro não solta folha larga
        for _ in range(count):
            ang = rng.uniform(0, 2 * math.pi)
            dist = rng.uniform(0.5, 2.9) * float(t[4])
            x = float(t[1]) + math.cos(ang) * dist / TILE
            y = float(t[2]) + math.sin(ang) * dist / TILE
            ix, iy = int(x), int(y)
            if ix < 0 or iy < 0 or ix >= N or iy >= N or dig[iy, ix] or solid[iy, ix] or field[iy, ix]:
                continue
            wx, wz = world(x, y)
            fallen.append((wx, 0.012 + rng.uniform(0, 0.01), wz, rng.uniform(0, 2 * math.pi), rng.uniform(0.7, 1.3),
                           float(rng.integers(0, 4)), rng.uniform(0.8, 1.1), 0.0, 0.0))

    # folhas que boiam: em grupos, na água rasa perto da margem, nunca debaixo de ponte
    floating = []
    px_m = TILE / S
    for _ in range(26000):
        x = rng.uniform(rx0, rx1)
        y = rng.uniform(ry0, ry1)
        px_, py_ = int(x * S), int(y * S)
        if px_ >= size or py_ >= size or holes_px[py_, px_] or not (-2.45 < height[py_, px_] < -1.85):
            continue
        if clump[(py_ * 3) % size, (px_ * 3) % size] < 0.52 or rng.random() < 0.2:
            continue
        wx, wz = world(x, y)
        flower = rng.random() < 0.14
        floating.append((wx, -1.6 + 0.02, wz, rng.uniform(0, 2 * math.pi), rng.uniform(0.7, 1.25),
                         1.0 if flower else float(rng.choice([0, 2, 3])), rng.uniform(0.85, 1.1), 0.0, 0.0))

    # Pedras: uma por tile bloqueado do campo, do tamanho do tile (0,42 m de raio com até 1,23 de inchaço: até 1,1 de
    # escala cabe com 0,10 m de sobra), mais alta que larga não; onde há um bloco de 2 x 2 entra uma pedra grande no
    # meio dos quatro. Pedra de campo de 0,6 a 1,4 m de altura (direção de arte: 0,6 a 2,5 m).
    rocks = []
    big_done = np.zeros((N, N), dtype=bool)
    for ty_, tx_ in zip(*np.nonzero(rock_tiles)):
        if (ty_ + 1 < N and tx_ + 1 < N and rock_tiles[ty_ + 1, tx_] and rock_tiles[ty_, tx_ + 1] and rock_tiles[ty_ + 1, tx_ + 1]
                and not big_done[ty_:ty_ + 2, tx_:tx_ + 2].any()):
            big_done[ty_:ty_ + 2, tx_:tx_ + 2] = True
            wx, wz = world(tx_ + 1.0, ty_ + 1.0)
            scale = rng.uniform(1.6, 1.85)
            rocks.append((wx, 0.0, wz, rng.uniform(0, 6.28), scale, 0.0, 0.0, 0.0, 0.0, scale * rng.uniform(1.35, 1.75)))
    for ty_, tx_ in zip(*np.nonzero(rock_tiles)):
        wx, wz = world(tx_ + 0.5, ty_ + 0.5)
        if big_done[ty_, tx_]:
            # em volta da pedra grande, só pedras pequenas no canto de fora do tile
            for _ in range(2):
                ang = rng.uniform(0, 6.28)
                scale = rng.uniform(0.35, 0.6)
                rocks.append((wx + math.cos(ang) * 0.22, 0.0, wz + math.sin(ang) * 0.22, rng.uniform(0, 6.28), scale,
                              0.0, 0.0, 0.0, 0.0, scale * rng.uniform(1.1, 1.6)))
            continue
        scale = rng.uniform(0.92, 1.08)
        rocks.append((wx + rng.uniform(-0.03, 0.03), 0.0, wz + rng.uniform(-0.03, 0.03), rng.uniform(0, 6.28), scale,
                      0.0, 0.0, 0.0, 0.0, scale * rng.uniform(1.4, 2.4)))
        for _ in range(int(rng.integers(1, 3))):
            ang = rng.uniform(0, 6.28)
            scale = rng.uniform(0.3, 0.5)
            rocks.append((wx + math.cos(ang) * 0.3, 0.0, wz + math.sin(ang) * 0.3, rng.uniform(0, 6.28), scale,
                          0.0, 0.0, 0.0, 0.0, scale * rng.uniform(1.0, 1.5)))

    # Cercas do campo: um módulo do kit por tile da linha e um poste em cada ponta. Vão para lugares/campo.json.
    fences = []
    for grid, turn in ((fence_h, 0), (fence_v, 90)):
        gl, gs = components(grid)
        for i in range(1, len(gs)):
            ys, xs = np.nonzero(gl == i)
            for y, x in zip(ys, xs):
                fences.append({"kit": "cerca", "tile": [float(x) + 0.5, float(y) + 0.5], "giro": turn})
            if turn == 0:
                fences.append({"kit": "cerca_poste", "tile": [float(xs.min()) + 0.12, float(ys[0]) + 0.5]})
                fences.append({"kit": "cerca_poste", "tile": [float(xs.max()) + 0.88, float(ys[0]) + 0.5]})
            else:
                fences.append({"kit": "cerca_poste", "tile": [float(xs[0]) + 0.5, float(ys.min()) + 0.12]})
                fences.append({"kit": "cerca_poste", "tile": [float(xs[0]) + 0.5, float(ys.max()) + 0.88]})
    place = {
        "versao": 1, "lugar": "campo",
        "origem": "Gerado por Tools/Lorencia/gerar_terreno.py (decisão #167). Não editar à mão. Cercas nas linhas retas de massa bloqueada do campo que não são fosso: a colisão é a da grade e isto é o desenho dela.",
        "objetos": fences,
    }
    text = json.dumps(place, ensure_ascii=False, indent=1)
    text = text.replace("[\n    ", "[").replace(",\n    ", ", ").replace("\n   ]", "]")     # "tile" numa linha só
    with open(os.path.join(LOR, "lugares", "campo.json"), "w", encoding="utf-8", newline="\n") as f:
        f.write(text + "\n")

    data = []
    index = {}
    for key, pts in (("tufos", tufts), ("folhas", fallen), ("boiando", floating), ("rochas", rocks)):
        entries, values = batches(pts)
        for e in entries:
            e["inicio"] += len(data)
        index[key] = entries
        data += values
    np.array(data, dtype=np.float32).tofile(os.path.join(OUT, "lor_terreno_mato.bin"))

    meta = {
        "versao": 1,
        "origem": "Gerado por Tools/Lorencia/gerar_terreno.py a partir de bloqueio.json, muralha.json e arvores.json (decisão #167). Não editar à mão.",
        "regiao_tiles": [rx0, ry0, rx1, ry1], "fundo_m": DEPTH, "rampa_tiles": list(BANK),
        "floats_por_copia": 16, "lado_do_lote_m": CHUNK,
        "contagem": {"tufos": len(tufts), "folhas": len(fallen), "boiando": len(floating), "rochas": len(rocks), "tiles_de_rocha": int(rock_tiles.sum()), "tiles_de_cerca": int((fence_h | fence_v).sum())},
        "lotes": index,
    }
    json.dump(meta, open(os.path.join(OUT, "lor_terreno.json"), "w", encoding="utf-8"), ensure_ascii=False, separators=(",", ":"))

    # ---- a foto de cima do mapa, para o minimapa e o mapa grande do jogo (Tab) --------------------------------------
    # Desenho esquemático feito dos mesmos dados do chão: 4 px por tile, a linha 0 é o tile_y 0 (o jogo gira com a
    # câmera). Não é foto do cenário: é planta colorida, para o jogador achar ponte, portão, estrada e fosso.
    grass = np.array([58, 88, 52], dtype=np.float32) * (0.9 + 0.2 * tone[..., None])
    pic = grass.copy()
    pic += (np.array([126, 102, 70], dtype=np.float32) - pic) * np.clip(dirt, 0, 1)[..., None] * 0.9
    pic += (np.array([118, 114, 106], dtype=np.float32) - pic) * np.clip(paved_px, 0, 1)[..., None]
    bank = smoothstep(-0.25, -1.2, height)[..., None]                 # a rampa do fosso escurece até a água
    pic += (np.array([84, 80, 70], dtype=np.float32) - pic) * bank
    water = height < -1.6
    pic[water] = np.array([44, 96, 142], dtype=np.float32) * (0.92 + 0.16 * tone[water][..., None])
    pic[holes_px] = (136, 124, 104)                                  # o piso das pontes
    kinds = {"construcao": (92, 78, 62), "muralha": (156, 150, 140), "parapeito": (146, 140, 130), "peca": (132, 126, 116), "fonte": (70, 130, 170)}
    for v in plan["volumes"]:
        if v["tipo"] not in kinds:
            continue
        x0, y0, x1, y1 = (int(c) for c in v["tiles"])
        pic[y0 * S:(y1 + 1) * S, x0 * S:(x1 + 1) * S] = kinds[v["tipo"]]
    solid_edge = up(solid) & (distance_to(~up(solid), 3) <= 1.0)       # contorno escuro de casa e muralha
    pic[solid_edge] *= 0.55
    for grid in (fence_h, fence_v):
        pic[up(grid) & (distance_to(~up(grid), 3) > 1.0)] = (86, 62, 40)
    picture = Image.fromarray(np.clip(pic, 0, 255).astype(np.uint8), "RGB")
    from PIL import ImageDraw
    pen = ImageDraw.Draw(picture)
    for r in rocks:
        px, py = (r[0] + HALF) / TILE * S, (-r[2] + HALF) / TILE * S
        rad = max(1.2, r[4] * 1.6)
        pen.ellipse([px - rad, py - rad, px + rad, py + rad], fill=(128, 126, 120), outline=(70, 68, 64))
    for t in trees["arvores"]:
        px, py = float(t[1]) * S, float(t[2]) * S
        rad = 3.2 * float(t[4])
        pen.ellipse([px - rad, py - rad, px + rad, py + rad], fill=(30, 58, 32), outline=(20, 40, 22))
        pen.ellipse([px - rad * 0.45, py - rad * 0.45, px + rad * 0.45, py + rad * 0.45], fill=(46, 80, 44))
    map_path = os.path.join(ROOT, "Client", "Assets", "Maps", "lorencia_nova_map.png")
    picture.save(map_path)
    print("%-26s %6.0f KB (foto de cima para o minimapa)" % (os.path.basename(map_path), os.path.getsize(map_path) / 1024.0))

    # conferência: nenhum tile livre perdeu chão; o que sobe do chão está em tile bloqueado
    free = ~(dig | solid | field)
    # parede invisível: tile bloqueado do entorno longe de qualquer água e sem pedra nem cerca
    bare = moat & ~holes & ~field & ~bank_rocks & (far_from_water(height) | flat(height, -0.09))
    print("tiles bloqueados do campo: %d com pedra, %d com cerca; sem desenho: %d (tem de ser 0)" % (
        int(rock_tiles.sum()), int((fence_h | fence_v).sum()), int(bare.sum())))
    lowest_free = float(height[up(free)].min())
    print("malha: %d vértices, %d triângulos; região %s" % (len(pos), len(idx), [rx0, ry0, rx1, ry1]))
    print("altura mínima em tile livre: %.3f m (tem de ser 0)" % lowest_free)
    print("água (abaixo de -1,6 m): %.0f m2; fundo mais baixo %.2f m" % ((height < -1.6).sum() * (TILE / S) ** 2, float(height.min())))
    print("tufos %d, folhas %d, boiando %d, rochas %d em %d tiles; terra em %.1f%% do campo" % (
        len(tufts), len(fallen), len(floating), len(rocks), int(rock_tiles.sum()), 100.0 * float((dirt > 0.5)[up(~not_ground)].mean())))
    for name in ("lor_terreno.glb", "lor_terreno_mascara.png", "lor_terreno_mato.bin", "lor_terreno.json"):
        print("%-26s %6.0f KB" % (name, os.path.getsize(os.path.join(OUT, name)) / 1024.0))
    if lowest_free < -1e-6:
        raise SystemExit("ERRO: tile livre com chão abaixo de zero")
    if bare.any():
        raise SystemExit("ERRO: tile bloqueado sem desenho (parede invisível): %s" % [(int(x), int(y)) for y, x in zip(*np.nonzero(bare))][:20])


if __name__ == "__main__":
    main()
