# -*- coding: utf-8 -*-
"""Rosto do Dark Knight numa ilha UV propria (2026-12-08). Sem Blender: Python + numpy + Pillow.

Por que: no .glb do jogo a pele do rosto esta espalhada em ~160 ilhas UV minusculas (mediana de 2 triangulos e
~14x14 texels cada) de um atlas de 2048 px, a ~13 texels/cm. O retrato da folha de conceito foi projetado nesse atlas
em 4096 (decisao #127) e perdeu metade da resolucao na exportacao para 2048; as ilhas pequenas misturam cores vizinhas
do atlas nos mipmaps e nos blocos 4x4 da compressao S3TC, e so a frente do rosto tem 162 arestas de costura.

O que faz: os triangulos da frente do rosto (de frente para +X, visiveis de frente) saem da primitiva do Body_Helm e
viram uma primitiva nova, com UV plana e continua (projecao de frente) numa textura so do rosto (1024 px) e material
proprio. A cor dessa textura e:
  - o retrato da folha (portrait2x.png), alinhado pelos mesmos olhos/nariz/boca da projecao aprovada na #127, onde a
    pele esta de frente (peso pelo angulo, sem esticar nas laterais) e fora do cabelo da malha;
  - no resto, e sempre nas bordas da ilha, a cor que o atlas do proprio .glb tem naquele ponto da superficie, entao a emenda com
    o resto da cabeca nao muda de cor;
  - margem de 16 px replicada em volta da ilha, para os mipmaps nao puxarem cor de fora.
O mapa de normais do Tripo nao vai para o rosto (o relevo vem da malha) e o ORM vira constante: rugosidade = a media da
pele no ORM do atlas, metal 0.

Nada mais muda: nos, ossos, pesos, animacoes, as outras malhas e texturas ficam como estao; os vertices da primitiva
nova sao copias exatas (posicao, normal, juntas, pesos) dos da cabeca.

Uso:
  python rosto.py <entrada.glb> <saida.glb> [--retrato=ref/retrato_dk.png] [--atlas=<png>] [--previa=<pasta>]
  (atlas: sem ele, a textura de cor do proprio .glb; retrato: o recorte do retrato da folha de conceito do Diretor)
"""
import io
import os
import sys

import numpy as np
from PIL import Image, ImageFilter

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from glb import Glb  # noqa: E402

# Projecao do retrato aprovada na #127 (bloco dk2_face do .blend), passada para o espaco do glTF (frente +X, cima +Y,
# direita do heroi +Z; no Blender y = -z): u = (-z - YC)/SX + U0 ; v = V_EYES + (Z_EYES - y)/SZ  (px de portrait2x.png)
SX, SZ, U0, V_EYES, YC, Z_EYES = 0.000207, 0.000224, 309.5, 327.0, -0.00125, 0.92075
GAIN = np.array([1.04, 1.10, 1.22])          # o mesmo ganho de cor da #127 (retrato -> tom da pele do atlas)
# mascara do retrato (px do retrato): rosto inteiro, das sobrancelhas ao queixo, com borda suave
HALF_W, CHIN_W, JAW_V0, V_TOP, V_BOT, FEATHER = 128.0, 70.0, 430.0, 262.0, 528.0, 30.0
# cabelo da malha na frente do rosto: texel escuro no atlas na testa (acima das sobrancelhas), fora das caixas dos olhos e sobrancelhas
HAIR_MAX, HAIR_V, EYE_H, EYE_DU, EYE_W, V_BROW, BROW_H = 0.30, 300.0, 22.0, 72.0, 44.0, 298.0, 16.0

STRAND_SKIN = 0.45   # rodada 3: retrato mais claro que isto sobre atlas escuro = mecha 3D sobre pele pintada
TONE_SCALE, KNEE = 1.0, 0.80  # brilho do retrato: escala e joelho (acima dele o claro cresce a 35%)

ROUGHNESS = 0.70        # rodada 2: 0,80 deixava o rosto fosco ao lado do pescoco (0,62 no ORM); 0,70 fica entre os dois
TONE_BLUR = 28          # px da textura nova (~0,5 cm de raio, 1,5 cm de alcance)
# rodada 2: tom igualado em 3D (as ilhas ficam separadas na textura, mas encostadas na malha)
EQ_SIGMA_CM = float(os.environ.get("ROSTO_SIGMA", 1.0))       # alcance do tom de baixa frequencia (gaussiana em 3D, cm)
EQ_CELL_CM = 0.25       # grade 3D do borrado (cm)
EQ_FADE_CM = (0.15, 1.2)   # a correcao vai de 0 (encostado na cabeca antiga, cor igual a dela) a inteira (cm)
EQ_FADE_SMALL_CM = (0.05, 0.4)   # o mesmo, junto das pecas pequenas da cabeca antiga (canto do olho, narina, boca)
SKIN_PULL = float(os.environ.get("ROSTO_PULL", 0.85))        # quanto o tom da pele (cor, nao luz) vai para o da pele do retrato: tira a mancha vermelha
LUM_PULL = float(os.environ.get("ROSTO_LUZ", 0.35))   # quanto da luz pintada no retrato (nariz claro, bochecha escura) sai: a luz do jogo ja faz isso
SKIN_LUM = (0.22, 0.38)
SEAM_MM = (0.5, 4.0, 1.2)
CHROMA_P = 90                 # rodada 3: matiz da pele nova ate o p90 do desvio da pele antiga
BORDER_MM = (0.4, 3.0, 2.0)   # rodada 3: borda com a pele antiga: inteira ate 0,4 mm, nada a partir de 3 mm; caixa 2 mm   # emenda entre ilhas novas: mistura inteira ate 0,5 mm, nada a partir de 4 mm; caixa de 1,2 mm  # luminancia: abaixo e cabelo/olho/sobrancelha (nao muda de cor), acima e pele
PAD = 16
HEIGHT_M = 1.8       # o jogo poe o heroi (1 unidade de malha) com 1,8 m


def smooth(e0, e1, x):
    t = np.clip((x - e0) / (e1 - e0), 0, 1)
    return t * t * (3 - 2 * t)


def bilinear(img, x, y):
    h, w = img.shape[:2]
    x = np.clip(x - 0.5, 0, w - 1.001)
    y = np.clip(y - 0.5, 0, h - 1.001)
    x0 = np.floor(x).astype(int)
    y0 = np.floor(y).astype(int)
    fx = (x - x0)[..., None]
    fy = (y - y0)[..., None]
    return ((img[y0, x0] * (1 - fx) + img[y0, x0 + 1] * fx) * (1 - fy)
            + (img[y0 + 1, x0] * (1 - fx) + img[y0 + 1, x0 + 1] * fx) * fy)


def raster(tri, w, h, grow=0.0):
    """Texels dentro de um triangulo (coordenadas de pixel): (px, py, baricentricas). grow: px a mais na borda."""
    (ax, ay), (bx, by), (cx, cy) = tri
    x0, x1 = max(int(np.floor(min(ax, bx, cx) - grow)), 0), min(int(np.ceil(max(ax, bx, cx) + grow)), w - 1)
    y0, y1 = max(int(np.floor(min(ay, by, cy) - grow)), 0), min(int(np.ceil(max(ay, by, cy) + grow)), h - 1)
    if x1 < x0 or y1 < y0:
        return None
    gx, gy = np.meshgrid(np.arange(x0, x1 + 1) + 0.5, np.arange(y0, y1 + 1) + 0.5)
    den = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy)
    if abs(den) < 1e-12:
        return None
    w0 = ((by - cy) * (gx - cx) + (cx - bx) * (gy - cy)) / den
    w1 = ((cy - ay) * (gx - cx) + (ax - cx) * (gy - cy)) / den
    w2 = 1 - w0 - w1
    if grow > 0:
        e = [np.hypot(bx - cx, by - cy), np.hypot(cx - ax, cy - ay), np.hypot(ax - bx, ay - by)]
        a2 = abs(den)
        dmin = np.minimum(np.minimum(w0 * a2 / max(e[0], 1e-9), w1 * a2 / max(e[1], 1e-9)), w2 * a2 / max(e[2], 1e-9))
        inside = dmin >= -grow
    else:
        inside = (w0 >= -1e-6) & (w1 >= -1e-6) & (w2 >= -1e-6)
    if not inside.any():
        return None
    return gx[inside].astype(int), gy[inside].astype(int), np.stack([w0[inside], w1[inside], w2[inside]], 1)


def welded_ids(P):
    key = {}
    return np.array([key.setdefault(tuple(np.round(p, 6)), len(key)) for p in P])


# Ilhas novas: (nome, eixo de onde se olha, sinal, retangulo na textura em px [x, y, largura, altura])
ISLANDS = (("frente", 0, +1, (0, 0, 1024, 1024)),
           ("lado_direito", 2, +1, (1024, 0, 768, 768)),       # direita do heroi = +Z; rodada 2: 512 -> 768 px
           ("lado_esquerdo", 2, -1, (1024, 768, 768, 768)),
           ("queixo", 1, -1, (0, 1024, 512, 512)))             # por baixo do queixo, visto de baixo
TEX_W, TEX_H = 2048, 1536


def plane(axis):
    """Coordenadas (horizontal, vertical) da imagem para quem olha pelo eixo: frente (z, y), lado (x, y), baixo (z, x)."""
    return {0: (2, 1), 2: (0, 1), 1: (2, 0)}[axis]


def components(P, I, sel):
    """Triangulos selecionados agrupados em pecas ligadas (por vertice na mesma posicao)."""
    vid = welded_ids(P)
    par = {}

    def f(a):
        while par.setdefault(a, a) != a:
            par[a] = par[par[a]]
            a = par[a]
        return a
    for t in np.nonzero(sel)[0]:
        a, b, c = vid[I[t]]
        par[f(b)] = f(a)
        par[f(c)] = f(a)
    groups = {}
    for t in np.nonzero(sel)[0]:
        groups.setdefault(f(vid[I[t][0]]), []).append(t)
    return vid, sorted(groups.values(), key=len, reverse=True)


def visible_from(P, I, cand, axis, sign):
    """Quais triangulos candidatos sao os primeiros vistos de fora pelo eixo (buffer de profundidade da cabeca)."""
    tv = P[I]
    cen = tv.mean(1)
    h, vv = plane(axis)
    R = 1400
    box = {0: (-0.08, 0.08), 1: (0.80, 1.02), 2: (-0.08, 0.08)}

    def to_px(p):
        (lo, hi), (vlo, vhi) = box[h], box[vv]
        return np.stack([(p[..., h] - lo) / (hi - lo) * R, (vhi - p[..., vv]) / (vhi - vlo) * R], -1)

    depth = np.full((R, R), -9.0)
    for t in range(len(I)):
        r = raster(to_px(tv[t]), R, R)
        if r is not None:
            px, py, bw = r
            np.maximum.at(depth, (py, px), sign * (bw @ tv[t][:, axis]))
    vis = np.zeros(len(I), bool)
    for t in np.nonzero(cand)[0]:
        c = to_px(cen[t])
        x, y = int(np.clip(c[0], 0, R - 1)), int(np.clip(c[1], 0, R - 1))
        vis[t] = abs(depth[y, x] - sign * cen[t, axis]) < 0.0012
    return vis


def select_islands(P, I):
    """Frente do rosto (de frente para +X) e as duas bochechas/tempora ate a orelha (de lado). Uma peca por ilha."""
    tv = P[I]
    cen = tv.mean(1)
    n = np.cross(tv[:, 1] - tv[:, 0], tv[:, 2] - tv[:, 0])
    n = n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12)
    zc = -YC
    head = (cen[:, 1] > 0.874) & (cen[:, 1] < 0.950)
    front = head & (np.abs(cen[:, 2] - zc) < 0.044) & (n[:, 0] > 0.12)
    front &= visible_from(P, I, front, 0, +1)
    vid, groups = components(P, I, front)
    masks = []
    taken = np.zeros(len(I), bool)
    m = np.zeros(len(I), bool)
    m[groups[0]] = True
    inner = set(vid[I[m]].ravel())
    for t in np.nonzero(~m & (n[:, 0] > 0.2) & head)[0]:          # sem buraco: as tres pontas na ilha
        if all(v in inner for v in vid[I[t]]):
            m[t] = True
    masks.append(m)
    taken |= m
    for sign in (+1, -1):
        side = (head & ~taken & (cen[:, 1] < 0.935) & (sign * (cen[:, 2] - zc) > 0.022) & (sign * n[:, 2] > 0.30)
                & (cen[:, 0] > -0.004))
        side &= visible_from(P, I, side, 2, sign)
        _, groups = components(P, I, side)
        m = np.zeros(len(I), bool)
        if groups:
            m[groups[0]] = True
        masks.append(m)
        taken |= m
    # por baixo do queixo e da mandibula: o atlas tem ali uma sombra escura pintada que no jogo parecia barba suja
    chin = ((cen[:, 1] > 0.858) & (cen[:, 1] < 0.905) & (np.abs(cen[:, 2] - zc) < 0.046) & (n[:, 1] < -0.30)
            & (cen[:, 0] > -0.006) & ~taken)
    chin &= visible_from(P, I, chin, 1, -1)
    _, groups = components(P, I, chin)
    m = np.zeros(len(I), bool)
    if groups:
        m[groups[0]] = True
    masks.append(m)
    return masks, n


def tone(c):
    """Cor do retrato no tom da pele do atlas (ganho da #127) e com o brilho pintado nele amaciado: a luz do jogo ja
    clareia a testa e o nariz, e o brilho do retrato somado a ela estourava em branco."""
    c = c * GAIN * TONE_SCALE
    return np.where(c > KNEE, KNEE + (c - KNEE) * 0.35, c).clip(0, 1)


def portrait_alpha(u, v, base, port=None):
    """Quanto do retrato entra (0..1) em cada texel: mascara do rosto e protecao do cabelo da malha."""
    du = np.abs(u - U0)
    half = np.where(v > JAW_V0, HALF_W - (HALF_W - CHIN_W) * np.clip((v - JAW_V0) / (V_BOT - JAW_V0), 0, 1), HALF_W)
    a = (1 - smooth(half - FEATHER, half, du)) * smooth(V_TOP - FEATHER, V_TOP, v) * (1 - smooth(V_BOT - FEATHER, V_BOT, v))
    dark = base.max(-1) < HAIR_MAX
    in_eye = (np.abs(v - V_EYES) < EYE_H) & (np.abs(du - EYE_DU) < EYE_W)
    in_brow = (np.abs(v - V_BROW) < BROW_H) & (np.abs(du - EYE_DU) < EYE_W * 1.25)
    hair = dark & (v < HAIR_V) & ~(in_eye | in_brow)
    if port is not None:
        # rodada 3: mecha de cabelo da malha que desce sobre a sobrancelha (abaixo de HAIR_V) onde o retrato tem pele:
        # atlas escuro (cabelo em 3D) e retrato claro no mesmo ponto = fica o cabelo (antes saia uma mecha cor de pele)
        hair |= dark & (port @ np.array([0.299, 0.587, 0.114]) > STRAND_SKIN) & (v < V_EYES + 10) & ~in_eye
    return np.where(hair, 0.0, a)


def blur_masked(img, mask, radius):
    """Media gaussiana so dos texels da mascara (fora dela nao puxa cor)."""
    out = np.zeros_like(img)
    w = np.asarray(Image.fromarray((mask * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(radius))).astype(np.float64) / 255.0
    for k in range(3):
        ch = np.asarray(Image.fromarray((img[..., k] * mask * 255).clip(0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(radius))).astype(np.float64) / 255.0
        out[..., k] = ch / np.maximum(w, 1e-3)
    return out


def erode_distance(mask, steps):
    """Distancia (em px, ate steps) de cada texel da mascara ate a borda dela (vizinhanca de 8)."""
    dist = np.zeros(mask.shape)
    cur = mask.copy()
    for k in range(steps):
        m = cur.copy()
        m[1:] &= cur[:-1]
        m[:-1] &= cur[1:]
        m[:, 1:] &= cur[:, :-1]
        m[:, :-1] &= cur[:, 1:]
        m[1:, 1:] &= cur[:-1, :-1]
        m[:-1, :-1] &= cur[1:, 1:]
        m[1:, :-1] &= cur[:-1, 1:]
        m[:-1, 1:] &= cur[1:, :-1]
        dist[cur] += 1
        cur = m
    return dist


def dilate(col, filled, steps):
    """Repete a cor da borda da ilha para fora (margem para os mipmaps)."""
    col = col.copy()
    filled = filled.copy()
    for _ in range(steps):
        acc = np.zeros_like(col)
        cnt = np.zeros(filled.shape)
        for dy in (-1, 0, 1):
            for dx in (-1, 0, 1):
                if dx == 0 and dy == 0:
                    continue
                f = np.roll(np.roll(filled, dy, 0), dx, 1)
                c = np.roll(np.roll(col, dy, 0), dx, 1)
                acc[f] += c[f]
                cnt[f] += 1
        new = (cnt > 0) & ~filled
        col[new] = acc[new] / cnt[new][:, None]
        filled |= new
    return col, filled


class Grid3D:
    """Grade 3D para borrar cor sobre a superficie da malha (gaussiana separavel), sem depender de UV."""

    def __init__(self, lo, hi, cell):
        self.lo, self.cell = np.asarray(lo, float), cell
        self.shape = tuple(int(np.ceil((h - l) / cell)) + 2 for l, h in zip(lo, hi))

    def blur(self, pts, val, wgt, sigma):
        """Media gaussiana (raio sigma, unidades da malha) de val com peso wgt, devolvida em pts."""
        n = val.shape[1]
        acc = np.zeros(self.shape + (n + 1,))
        ijk = np.clip(np.round((pts - self.lo) / self.cell).astype(int), 0, np.array(self.shape) - 1)
        flat = np.ravel_multi_index(ijk.T, self.shape)
        for k in range(n):
            acc[..., k].flat[:] += np.bincount(flat, val[:, k] * wgt, acc[..., 0].size)
        acc[..., n].flat[:] += np.bincount(flat, wgt, acc[..., 0].size)
        r = int(np.ceil(3 * sigma / self.cell))
        ker = np.exp(-0.5 * (np.arange(-r, r + 1) * self.cell / sigma) ** 2)
        for ax in range(3):
            out = np.zeros_like(acc)
            L = acc.shape[ax]
            for o, kw in zip(range(-r, r + 1), ker):
                src = [slice(None)] * 4
                dst = [slice(None)] * 4
                src[ax] = slice(max(0, o), L + min(0, o))
                dst[ax] = slice(max(0, -o), L - max(0, o))
                out[tuple(dst)] += kw * acc[tuple(src)]
            acc = out
        # leitura trilinear
        f = (pts - self.lo) / self.cell
        i0 = np.clip(np.floor(f).astype(int), 0, np.array(self.shape) - 2)
        t = np.clip(f - i0, 0, 1)
        res = np.zeros((len(pts), n + 1))
        for dx in (0, 1):
            for dy in (0, 1):
                for dz in (0, 1):
                    w = (t[:, 0] if dx else 1 - t[:, 0]) * (t[:, 1] if dy else 1 - t[:, 1]) * (t[:, 2] if dz else 1 - t[:, 2])
                    res += w[:, None] * acc[i0[:, 0] + dx, i0[:, 1] + dy, i0[:, 2] + dz]
        return res[:, :n] / np.maximum(res[:, n:], 1e-9), res[:, n]


def surface_samples(P, UV, I, tris, atlas, spacing, rng):
    """Pontos espalhados sobre os triangulos dados (um a cada ~spacing), com a cor do atlas antigo neles."""
    a, b, c = P[I[tris, 0]], P[I[tris, 1]], P[I[tris, 2]]
    area = 0.5 * np.linalg.norm(np.cross(b - a, c - a), axis=1)
    cnt = np.maximum(1, np.round(area / spacing ** 2).astype(int))
    tid = np.repeat(np.arange(len(tris)), cnt)
    r1, r2 = rng.random(len(tid)), rng.random(len(tid))
    flip = r1 + r2 > 1
    r1[flip], r2[flip] = 1 - r1[flip], 1 - r2[flip]
    w = np.stack([1 - r1 - r2, r1, r2], 1)
    tt = I[tris[tid]]
    pos = np.einsum("nk,nkd->nd", w, P[tt])
    uv = np.einsum("nk,nkd->nd", w, UV[tt])
    AH, AW = atlas.shape[:2]
    return pos, bilinear(atlas, uv[:, 0] * AW, uv[:, 1] * AH)


def local_mean(pts, cols, query, cell, with_count=False):
    """Media das cores em volta de cada ponto de consulta: caixas de 'cell' em 3D, vizinhanca 3x3x3 (~3 cells)."""
    key = lambda ijk: (ijk[:, 0] * 4096 + ijk[:, 1]) * 4096 + ijk[:, 2]
    lo = np.minimum(pts.min(0), query.min(0)) - 2 * cell
    ip = np.floor((pts - lo) / cell).astype(np.int64)
    uk, inv = np.unique(key(ip), return_inverse=True)
    sums = np.stack([np.bincount(inv, cols[:, k], len(uk)) for k in range(cols.shape[1])], 1)
    cnt = np.bincount(inv, minlength=len(uk)).astype(float)
    iq = np.floor((query - lo) / cell).astype(np.int64)
    acc = np.zeros((len(query), cols.shape[1]))
    n = np.zeros(len(query))
    for dx in (-1, 0, 1):
        for dy in (-1, 0, 1):
            for dz in (-1, 0, 1):
                kq = key(iq + [dx, dy, dz])
                pos = np.clip(np.searchsorted(uk, kq), 0, len(uk) - 1)
                hit = uk[pos] == kq
                acc[hit] += sums[pos[hit]]
                n[hit] += cnt[pos[hit]]
    mean = acc / np.maximum(n, 1)[:, None]
    return (mean, n) if with_count else mean


def nearest_dist(src, query, cell, kmax=48):
    """Distancia de cada ponto de consulta ao ponto de 'src' mais perto, procurando so nas 27 caixas de 'cell' em
    volta (alem disso devolve inf)."""
    key = lambda ijk: (ijk[:, 0] * 4096 + ijk[:, 1]) * 4096 + ijk[:, 2]
    lo = np.minimum(src.min(0), query.min(0)) - 2 * cell
    ks = key(np.floor((src - lo) / cell).astype(np.int64))
    order = np.argsort(ks)
    ks, srt = ks[order], src[order]
    uk, first, cnt = np.unique(ks, return_index=True, return_counts=True)
    iq = np.floor((query - lo) / cell).astype(np.int64)
    best = np.full(len(query), np.inf)
    for dx in (-1, 0, 1):
        for dy in (-1, 0, 1):
            for dz in (-1, 0, 1):
                kq = key(iq + [dx, dy, dz])
                pos = np.clip(np.searchsorted(uk, kq), 0, len(uk) - 1)
                hit = uk[pos] == kq
                for j in range(kmax):
                    ok = hit & (cnt[pos] > j)
                    if not ok.any():
                        break
                    d = np.linalg.norm(query[ok] - srt[first[pos[ok]] + j], axis=1)
                    best[ok] = np.minimum(best[ok], d)
    return best


def lum(c):
    return c @ np.array([0.299, 0.587, 0.114])


def image_of(g, name):
    for im in g.doc["images"]:
        if im.get("name") == name:
            v = g.doc["bufferViews"][im["bufferView"]]
            return Image.open(io.BytesIO(g.bin[v.get("byteOffset", 0):v.get("byteOffset", 0) + v["byteLength"]]))
    raise KeyError(name)


def equalize(col, filled, posmap, islmap, alpha, P, UV, I, face, atlas, masks, log=print):
    """Rodada 2: tom de baixa frequencia igual dos dois lados de toda emenda entre ilhas novas, e pele num tom so.
    As ilhas (frente, lados, queixo) ficam separadas na textura, entao o borrado e feito em 3D, na superficie:
      1) cor = cor + (tom em volta, de todas as ilhas e da cabeca antiga) - (tom em volta so da propria ilha):
         na emenda frente x lado os dois lados ficam com o mesmo tom, e o detalhe (olho, poro, cabelo) fica;
      2) na pele, a cor (nao a luz) de baixa frequencia vai SKIN_PULL do caminho para a da pele do retrato: some a
         mancha avermelhada da bochecha e o nariz rosado de perfil.
    As duas correcoes vao a zero encostado na cabeca antiga (EQ_FADE_CM), onde a cor continua exatamente a do atlas."""
    u = 1.0 / (HEIGHT_M * 100)                                   # 1 cm em unidades da malha
    ys, xs = np.nonzero(filled)
    pts, c0, isl = posmap[ys, xs], col[ys, xs], islmap[ys, xs]
    # pontos da cabeca antiga ate 3 cm do rosto, com a cor do atlas
    keep = np.nonzero(~face)[0]
    lo, hi = pts.min(0) - 3 * u, pts.max(0) + 3 * u
    cen = P[I[keep]].mean(1)
    near = keep[np.all((cen > lo) & (cen < hi), 1)]
    rng = np.random.default_rng(7)
    opos, ocol = surface_samples(P, UV, I, near, atlas, 0.12 * u, rng)
    grid = Grid3D(lo - 4 * u, hi + 4 * u, EQ_CELL_CM * u)
    sig = EQ_SIGMA_CM * u
    # peso de cada ponto ~ a area que ele cobre na malha (texel novo: area do rosto / texels; amostra antiga: spacing^2)
    tri_all = np.nonzero(face)[0]
    a, b, c = P[I[tri_all, 0]], P[I[tri_all, 1]], P[I[tri_all, 2]]
    total_area = 0.5 * np.linalg.norm(np.cross(b - a, c - a), axis=1).sum()
    # so a pele entra no tom e so a pele e corrigida: o cabelo fica por cima da pele a menos de 1 cm e nao pode clarear
    sk0 = smooth(SKIN_LUM[0], SKIN_LUM[1], lum(c0))
    sko = smooth(SKIN_LUM[0], SKIN_LUM[1], lum(ocol))
    w_new = np.full(len(pts), total_area / len(pts))
    allp = np.concatenate([pts, opos])
    allc = np.concatenate([c0, ocol])
    allw = np.concatenate([w_new * sk0, np.full(len(opos), (0.12 * u) ** 2) * sko])
    lf_all, cov_all = grid.blur(allp, allc, allw, sig)
    lf_all, cov_all = lf_all[: len(pts)], cov_all[: len(pts)]
    lf_own = np.zeros_like(c0)
    cov_own = np.zeros(len(pts))
    for k in np.unique(isl):
        sel = isl == k
        lf_own[sel], cov_own[sel] = grid.blur(pts[sel], c0[sel], w_new[sel] * sk0[sel], sig)
    # sem pele bastante em volta (so cabelo/olho), nada muda
    full_cov = np.percentile(cov_all[sk0 > 0.99], 50)
    trust = smooth(0.05, 0.25, np.minimum(cov_all, cov_own) / max(full_cov, 1e-12))
    # emenda que tem de continuar exata: so com a pele visivel da parte principal da cabeca antiga (nao com o
    # cabelo por cima da testa nem com os triangulos escondidos da narina e da boca)
    wid = welded_ids(P)
    groups = components(P, I, ~face)[1]
    AH, AW = atlas.shape[:2]
    old_skin = lum(bilinear(atlas, UV[:, 0] * AW, UV[:, 1] * AH)) > 0.30          # cor do atlas em cada vertice
    new_w = np.unique(wid[I[face]])
    fade = np.ones(len(pts))
    n_hard = []
    # pecas grandes da cabeca antiga (cabeca, franja): correcao inteira so a EQ_FADE_CM da emenda com a pele delas;
    # pecas pequenas (canto do olho, narina, boca, um pedaco do queixo): a mesma emenda exata, com volta mais curta
    for big in (True, False):
        tris = [np.asarray(gr) for gr in groups if (len(gr) >= 50) == big]
        if not tris:
            continue
        tris = np.concatenate(tris)
        vs = np.unique(I[tris])
        vs = vs[old_skin[vs]]
        hard = np.isin(wid, np.intersect1d(np.unique(wid[vs]), new_w))
        bpos = np.unique(P[hard], axis=0)
        n_hard.append(len(bpos))
        if not len(bpos):
            continue
        dist = np.full(len(pts), np.inf)
        for s0 in range(0, len(pts), 20000):
            dist[s0:s0 + 20000] = np.linalg.norm(pts[s0:s0 + 20000, None, :] - bpos[None], axis=2).min(1)
        r0, r1 = EQ_FADE_CM if big else EQ_FADE_SMALL_CM
        fade *= smooth(r0 * u, r1 * u, dist)
    bpos = np.zeros(sum(n_hard))
    fade = (fade * trust * sk0)[:, None]
    c1 = np.clip(c0 + (lf_all - lf_own) * fade, 0, 1)
    # pele: cor de baixa frequencia para a da pele do retrato (mesma luminancia)
    skin_px = (alpha[ys, xs] > 0.8) & (lum(c0) > SKIN_LUM[1])
    target = np.median(c0[skin_px] / np.maximum(lum(c0[skin_px]), 1e-3)[:, None], axis=0)
    lf1 = lf_all * fade + lf_own * (1 - fade)                     # o tom em volta, ja igualado
    skin_lum = np.median(lum(c0[skin_px]))
    want = (lum(lf1) * (1 - LUM_PULL) + skin_lum * LUM_PULL)[:, None] * target
    w = SKIN_PULL * fade
    c2 = np.clip(c1 * (1 + w * (want / np.maximum(lf1, 1e-3) - 1)), 0, 1)
    # 3) emenda entre ilhas novas: nos ultimos mm de cada lado, a cor vai para a media local das duas (~3 mm em 3D),
    # que e a mesma dos dois lados: some o degrau de cor em forma de triangulo na bochecha e no nariz de perfil
    edge_isl = {}
    for k_isl, mk in enumerate(masks):
        for t in np.nonzero(mk)[0]:
            for a_, b_ in ((0, 1), (1, 2), (2, 0)):
                e = tuple(sorted((int(wid[I[t, a_]]), int(wid[I[t, b_]]))))
                edge_isl.setdefault(e, set()).add(k_isl)
    first = {}
    for v in range(len(P)):
        first.setdefault(int(wid[v]), v)
    inner = [e for e, ks in edge_isl.items() if len(ks) > 1]
    if inner:
        tt = np.linspace(0, 1, 9)[:, None]
        spts = np.concatenate([P[first[a_]] * (1 - tt) + P[first[b_]] * tt for a_, b_ in inner])
        dist_in = np.full(len(pts), np.inf)
        for s0 in range(0, len(pts), 20000):
            dist_in[s0:s0 + 20000] = np.linalg.norm(pts[s0:s0 + 20000, None, :] - spts[None], axis=2).min(1)
        wb = (1 - smooth(SEAM_MM[0] * u / 10, SEAM_MM[1] * u / 10, dist_in))[:, None]
        near_b = wb[:, 0] > 0
        lm = local_mean(pts, c2, pts[near_b], SEAM_MM[2] * u / 10)
        c2[near_b] = c2[near_b] * (1 - wb[near_b]) + lm * wb[near_b]
        log("emenda entre ilhas: %d arestas, %d texels misturados ate %.0f mm" % (len(inner), int(near_b.sum()), SEAM_MM[1]))
    # 4) rodada 3: a BORDA com a pele antiga. Numa faixa de BORDER_MM em 3D, a cor da pele nova vai para a da pele
    # antiga logo ao lado (media local das amostras do atlas antigo), inteira encostada nela: a emenda nova x antiga
    # deixa de ter degrau. So pele (o cabelo por cima continua o dele).
    osk = sko > 0.5
    if osk.any():
        cell = BORDER_MM[1] * u / 10 / 2
        d_old = nearest_dist(opos[osk], pts, cell)
        wb4 = ((1 - smooth(BORDER_MM[0] * u / 10, BORDER_MM[1] * u / 10, d_old)) * sk0)[:, None]
        near4 = wb4[:, 0] > 0.001
        tgt, cnt4 = local_mean(opos[osk], ocol[osk], pts[near4], BORDER_MM[2] * u / 10, with_count=True)
        w4 = wb4[near4] * (cnt4 > 0)[:, None]   # sem amostra antiga perto = nao mexe (antes saia preto)
        c2[near4] = c2[near4] * (1 - w4) + tgt * w4
        log("borda com a pele antiga: %d texels misturados ate %.1f mm" % (int(near4.sum()), BORDER_MM[1]))
    # 5) rodada 3: a cor (sem a luz) da pele nova nao sai do leque da pele antiga. O nariz vermelho de perfil e a
    # faixa arroxeada do nariz a boca eram matiz fora do que a pele antiga tem; a luminancia (a forma pintada) fica.
    if osk.any():
        def chroma(c):
            return c / np.maximum(c.sum(1, keepdims=True), 1e-6)
        och = chroma(ocol[osk])
        oref = np.median(och, 0)
        lim = np.percentile(np.linalg.norm(och - oref, axis=1), CHROMA_P)
        ch = chroma(c2)
        dev = ch - oref
        n5 = np.linalg.norm(dev, axis=1)
        k = np.where(n5 > lim, lim / np.maximum(n5, 1e-9), 1.0)
        k = 1 - (1 - k) * sk0          # so na pele
        ch2 = oref + dev * k[:, None]
        c5 = ch2 * c2.sum(1, keepdims=True)
        moved = (k < 0.999)
        c2 = np.clip(c5, 0, None)
        log("matiz limitado ao da pele antiga (p%d = %.4f): %d texels" % (CHROMA_P, lim, int(moved.sum())))
    out = col.copy()
    out[ys, xs] = c2
    if os.environ.get("ROSTO_DEPURA"):
        for nm, arr in (("delta1", c1 - c0), ("delta2", c2 - c1)):
            im = np.full(col.shape, 0.5)
            im[ys, xs] = 0.5 + 2 * arr
            Image.fromarray((im.clip(0, 1) * 255).astype(np.uint8)).save(os.path.join(os.environ["ROSTO_DEPURA"], nm + ".png"))
        im = np.zeros(col.shape[:2]); im[ys, xs] = fade[:, 0]
        Image.fromarray((im * 255).astype(np.uint8)).save(os.path.join(os.environ["ROSTO_DEPURA"], "fade.png"))
    log("tom igualado em 3D: %d texels, %d pontos da cabeca antiga, %d vertices na emenda exata com ela; pele alvo %s"
        " (luminancia %.2f, puxada %.2f; cor puxada %.2f; alcance %.1f cm)"
        % (len(pts), len(opos), len(bpos), np.round(target * 100) / 100, skin_lum, LUM_PULL, SKIN_PULL, EQ_SIGMA_CM))
    return out


def build(src, dst, atlas_path, portrait_path, preview=None, log=print):
    g = Glb(src)
    d = g.doc
    ni = g.node_index("Body_Helm")
    mesh = d["meshes"][d["nodes"][ni]["mesh"]]
    assert len(mesh["primitives"]) == 1, "o Body_Helm ja tem mais de uma primitiva (rosto ja separado?)"
    prim = mesh["primitives"][0]
    at = prim["attributes"]
    P = g.accessor(at["POSITION"])
    N = g.accessor(at["NORMAL"])
    UV = g.accessor(at["TEXCOORD_0"])
    I = g.accessor(prim["indices"]).astype(np.int64).reshape(-1, 3)
    masks, tri_n = select_islands(P, I)
    face = np.zeros(len(I), bool)
    for m in masks:
        face |= m
    fv = np.unique(I[face])
    log("rosto: %d de %d triangulos do Body_Helm vao para as ilhas novas (%s)" % (
        face.sum(), len(I), ", ".join("%s %d" % (isl[0], m.sum()) for isl, m in zip(ISLANDS, masks))))

    # ---- uma UV plana por ilha, cada uma no seu retangulo da textura; os vertices de cada ilha sao copias proprias
    atlas_img = Image.open(atlas_path) if atlas_path else image_of(g, "dk2_color_face")   # o atlas do proprio .glb
    atlas = np.asarray(atlas_img.convert("RGB")).astype(np.float64) / 255.0
    AH, AW = atlas.shape[:2]
    # o atlas "limpo": mediana 9x9 (tira os riscos escuros finos das costuras antigas), usada longe das bordas
    atlas_med = np.asarray(atlas_img.convert("RGB").filter(ImageFilter.MedianFilter(9))).astype(np.float64) / 255.0
    portrait = np.asarray(Image.open(portrait_path).convert("RGB")).astype(np.float64) / 255.0
    base = np.zeros((TEX_H, TEX_W, 3))
    clean = np.zeros((TEX_H, TEX_W, 3))
    port = np.zeros((TEX_H, TEX_W, 3))
    alpha = np.zeros((TEX_H, TEX_W))
    filled = np.zeros((TEX_H, TEX_W), bool)
    chinmask = np.zeros((TEX_H, TEX_W), bool)
    posmap = np.zeros((TEX_H, TEX_W, 3))
    islmap = np.full((TEX_H, TEX_W), -1)
    parts = []                                    # (indices dos vertices de origem, uv novas, triangulos remapeados)
    for k_isl, ((name, axis, sign, (rx, ry, rw, rh)), m) in enumerate(zip(ISLANDS, masks)):
        if not m.any():
            continue
        tris = I[m]
        vs = np.unique(tris)
        ha, va = plane(axis)
        hcoord, vcoord = P[vs, ha], P[vs, va]
        hs = -1.0 if axis != 2 else float(sign)    # frente: a direita do heroi fica a esquerda, como no retrato
        span = max(hcoord.max() - hcoord.min(), vcoord.max() - vcoord.min())
        scale = (min(rw, rh) - 2 * (PAD + 8)) / span                 # px por unidade da malha
        hc, yc = (hcoord.max() + hcoord.min()) / 2, (vcoord.max() + vcoord.min()) / 2

        def to_px(p, ha=ha, va=va, hs=hs, scale=scale, hc=hc, yc=yc, rx=rx, ry=ry, rw=rw, rh=rh):
            return np.stack([rx + rw / 2 + hs * (p[..., ha] - hc) * scale, ry + rh / 2 - (p[..., va] - yc) * scale], -1)

        uvpx = to_px(P[vs])
        remap = {int(v): k for k, v in enumerate(vs)}
        parts.append((vs, uvpx / [TEX_W, TEX_H], np.vectorize(remap.get)(tris)))
        log("ilha %s: %d triangulos, %.1f texels/cm (no atlas do jogo: ~13)" % (name, m.sum(), scale / (HEIGHT_M * 100)))
        for t in np.nonzero(m)[0]:
            r = raster(to_px(P[I[t]]), TEX_W, TEX_H, grow=1.0)
            if r is None:
                continue
            px, py, bw = r
            ok = (px >= rx) & (px < rx + rw) & (py >= ry) & (py < ry + rh)
            px, py, bw = px[ok], py[ok], bw[ok]
            pos = bw @ P[I[t]]
            nrm = bw @ N[I[t]]
            nrm /= np.maximum(np.linalg.norm(nrm, axis=1, keepdims=True), 1e-12)
            auv = bw @ UV[I[t]]
            b = bilinear(atlas, auv[:, 0] * AW, auv[:, 1] * AH)
            c = bilinear(atlas_med, auv[:, 0] * AW, auv[:, 1] * AH)
            u = (-pos[:, 2] - YC) / SX + U0
            v = V_EYES + (Z_EYES - pos[:, 1]) / SZ
            sp = tone(bilinear(portrait, u, v))
            a = portrait_alpha(u, v, b, sp) * smooth(0.12, 0.42, nrm[:, 0]) if axis == 0 else np.zeros(len(px))
            new = ~filled[py, px]
            if axis == 1:
                chinmask[py[new], px[new]] = True
            base[py[new], px[new]] = b[new]
            clean[py[new], px[new]] = c[new]
            port[py[new], px[new]] = sp[new]
            alpha[py[new], px[new]] = a[new]
            filled[py[new], px[new]] = True
            posmap[py[new], px[new]] = pos[new]
            islmap[py[new], px[new]] = k_isl
    # longe da borda o atlas limpo; nos ultimos px da ilha a cor e exatamente a do atlas (a mesma do vizinho na cabeca)
    dist = erode_distance(filled, 14)
    keep = smooth(3.0, 12.0, dist)[..., None]
    base = base * (1 - keep) + clean * keep
    alpha *= smooth(1.0, 10.0, dist)
    # o retrato traz a luz da pintura (testa e nariz muito claros); fica o detalhe dele com o tom de baixa frequencia do
    # atlas: cor = retrato x (atlas borrado / retrato borrado), raio ~1,5 cm, razao limitada
    m = filled.astype(np.float64)
    ratio = blur_masked(base, m, TONE_BLUR) / np.maximum(blur_masked(port, m, TONE_BLUR), 1e-3)
    port = np.clip(port * np.clip(ratio, 0.55, 1.25), 0, 1)
    col = base * (1 - alpha[..., None]) + port * alpha[..., None]
    # queixo: o detalhe do atlas limpo com o tom da pele do rosto do retrato (a luz do jogo ja escurece por baixo)
    if chinmask.any():
        skin = np.median(port[alpha > 0.8], axis=0)
        cm = chinmask.astype(np.float64)
        chin_col = np.clip(clean * (skin / np.maximum(blur_masked(clean, cm, TONE_BLUR), 1e-3)), 0, 1)
        a2 = (chinmask * smooth(1.0, 12.0, dist))[..., None]
        col = col * (1 - a2) + chin_col * a2
        log("queixo: pele no tom do rosto %s (0-255)" % (np.round(skin * 255).astype(int).tolist()))
    col = equalize(col, filled, posmap, islmap, alpha, P, UV, I, face, atlas, masks, log)
    col, full = dilate(col, filled, PAD)
    col[~full] = col[filled].mean(0)
    log("retrato: peso > 0,5 em %.0f%% das ilhas; peso medio %.2f" % (100 * (alpha[filled] > 0.5).mean(), alpha[filled].mean()))

    # ---- rugosidade: sem o mapa de normais do Tripo a pele lisa brilhava demais na testa e no nariz com a do atlas
    # (mediana ~0,62 no rosto); fica fosca como pele
    orm = np.asarray(image_of(g, "DK2_ORM").convert("RGB")).astype(np.float64) / 255.0
    atlas_rough = float(np.median(bilinear(orm, UV[fv, 0] * orm.shape[1], UV[fv, 1] * orm.shape[0])[:, 1]))
    rough = ROUGHNESS
    log("rugosidade: atlas %.3f no rosto -> %.2f na ilha nova; metal 0" % (atlas_rough, rough))

    face_img = Image.fromarray(np.clip(col * 255 + 0.5, 0, 255).astype(np.uint8))
    if preview:
        os.makedirs(preview, exist_ok=True)
        face_img.save(os.path.join(preview, "rosto_textura.png"))
        Image.fromarray((alpha * 255).astype(np.uint8)).save(os.path.join(preview, "rosto_peso_retrato.png"))
        Image.fromarray(np.clip(base * 255, 0, 255).astype(np.uint8)).save(os.path.join(preview, "rosto_so_atlas.png"))
    buf = io.BytesIO()
    face_img.save(buf, "WEBP", quality=95, method=6)
    webp = buf.getvalue()

    # ---- grava: o .glb e copiado e so ganha dados no fim do buffer
    blob = bytearray(g.bin)

    def add_view(data):
        while len(blob) % 4:
            blob.append(0)
        d["bufferViews"].append({"buffer": 0, "byteOffset": len(blob), "byteLength": len(data)})
        blob.extend(data)
        return len(d["bufferViews"]) - 1

    def add_acc(arr, ctype, kind, minmax=False, normalized=False):
        arr = np.ascontiguousarray(arr)
        a = {"bufferView": add_view(arr.tobytes()), "componentType": ctype, "count": int(arr.shape[0]), "type": kind}
        if minmax:
            a["min"] = [float(x) for x in arr.min(0)]
            a["max"] = [float(x) for x in arr.max(0)]
        if normalized:
            a["normalized"] = True
        d["accessors"].append(a)
        return len(d["accessors"]) - 1

    def raw(acc_index):
        a = d["accessors"][acc_index]
        v = d["bufferViews"][a["bufferView"]]
        dt = {5121: np.uint8, 5123: np.uint16, 5125: np.uint32, 5126: np.float32, 5120: np.int8, 5122: np.int16}[a["componentType"]]
        nc = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}[a["type"]]
        start = v.get("byteOffset", 0) + a.get("byteOffset", 0)
        stride = v.get("byteStride", 0)
        if stride and stride != np.dtype(dt).itemsize * nc:          # dados intercalados: linha por linha
            return np.array([np.frombuffer(g.bin, dt, nc, start + k * stride) for k in range(a["count"])])
        return np.frombuffer(g.bin, dt, a["count"] * nc, start).reshape(a["count"], nc)

    old_idx = d["accessors"][prim["indices"]]
    idt = {5121: np.uint8, 5123: np.uint16, 5125: np.uint32}[old_idx["componentType"]]
    keep = I[~face].ravel().astype(idt)
    prim["indices"] = add_acc(keep.reshape(-1, 1), old_idx["componentType"], "SCALAR")
    d["accessors"][prim["indices"]]["count"] = int(keep.size)
    src_v = np.concatenate([pv for pv, _, _ in parts])
    new_uv = np.concatenate([pu for _, pu, _ in parts])
    tri_new, off = [], 0
    for pv, _, pt in parts:
        tri_new.append(pt + off)
        off += len(pv)
    fidx = np.concatenate(tri_new).ravel().astype(np.uint32 if len(src_v) > 65535 else np.uint16)
    newattr = {}
    for name, acc in at.items():
        a = d["accessors"][acc]
        if name == "TEXCOORD_0":
            newattr[name] = add_acc(new_uv.astype(np.float32), 5126, "VEC2")
        else:
            newattr[name] = add_acc(raw(acc)[src_v], a["componentType"], a["type"], minmax=(name == "POSITION"),
                                    normalized=a.get("normalized", False))
    iacc = add_acc(fidx.reshape(-1, 1), 5125 if fidx.dtype == np.uint32 else 5123, "SCALAR")
    d["accessors"][iacc]["count"] = int(fidx.size)
    d["images"].append({"name": "dk2_rosto", "mimeType": "image/webp", "bufferView": add_view(webp)})
    d["textures"].append({"sampler": 0, "extensions": {"EXT_texture_webp": {"source": len(d["images"]) - 1}}})
    d["materials"].append({"name": "DK2_Face_Mat", "pbrMetallicRoughness": {
        "baseColorTexture": {"index": len(d["textures"]) - 1}, "metallicFactor": 0.0, "roughnessFactor": round(rough, 3)}})
    newprim = {"attributes": newattr, "indices": iacc, "material": len(d["materials"]) - 1}
    if "mode" in prim:
        newprim["mode"] = prim["mode"]
    mesh["primitives"].append(newprim)
    while len(blob) % 4:
        blob.append(0)
    d["buffers"] = [{"byteLength": len(blob)}]
    g.bin = bytes(blob)
    g.save(dst)
    log("gravado %s (%.2f MB; textura do rosto %d KB)" % (dst, os.path.getsize(dst) / 1e6, len(webp) // 1024))


def main():
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    opts = dict(a[2:].split("=", 1) for a in sys.argv[1:] if a.startswith("--") and "=" in a)
    if len(args) < 2:
        print(__doc__)
        sys.exit(1)
    here = os.path.dirname(os.path.abspath(__file__))
    build(args[0], args[1], opts.get("atlas"), opts.get("retrato", os.path.join(here, "ref", "retrato_dk.png")),
          preview=opts.get("previa"))


if __name__ == "__main__":
    main()
