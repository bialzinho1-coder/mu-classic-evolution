# -*- coding: utf-8 -*-
"""Fotografa uma face de uma peça paga, de frente e sem perspectiva, para dela recortar uma textura de azulejo.

    python Tools/Lorencia/projetar_textura_glb.py <peça.glb> <prefixo de saída> <direção> [px por unidade] [x0 y0 x1 y1] [--pintura <original.glb>]

--pintura: lê as três imagens de outro arquivo com o mesmo atlas (o original do Tripo, de 2.048 px, que vem com a
malha comprimida e por isso não serve de malha; a peça de Props/ tem a mesma malha e o mesmo atlas, reduzido).

A pintura das peças do Tripo vem em atlas, com cada pedra numa ilha solta: não dá para recortar o atlas. Este
script desenha a malha vista de uma direção (projeção ortográfica, feita aqui mesmo, sem Blender) e grava três
imagens alinhadas: <prefixo>_cor.png, <prefixo>_normal.png e <prefixo>_orm.png, mais <prefixo>_fundo.png
(a profundidade, para ver o relevo). A normal sai no espaço da foto (x = direita, y = cima, z = para a câmera),
que é o espaço tangente de quem usar o recorte numa face plana com u para a direita e v para cima.

Direção: de onde a câmera olha, no espaço do GLB (y para cima). Uma de +x -x +y -y +z -z, ou três números
"dx,dy,dz" (para a água de um telhado: a normal dela). O recorte opcional é em unidades do modelo, no plano da foto
(x para a direita, y para cima, medidos a partir do centro da peça).
Só lê a peça. Crédito: zero.
"""
import io, json, struct, sys
import numpy as np
from PIL import Image


def read_glb(path):
    raw = open(path, "rb").read()
    jlen = struct.unpack("<I", raw[12:16])[0]
    return json.loads(raw[20:20 + jlen]), raw[28 + jlen:]


def acc(doc, blob, i):
    a = doc["accessors"][i]
    v = doc["bufferViews"][a["bufferView"]]
    n = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}[a["type"]]
    dt = {5120: np.int8, 5121: np.uint8, 5122: np.int16, 5123: np.uint16, 5125: np.uint32, 5126: np.float32}[a["componentType"]]
    off = v.get("byteOffset", 0) + a.get("byteOffset", 0)
    stride = v.get("byteStride", 0)
    size = np.dtype(dt).itemsize * n
    if stride and stride != size:
        data = np.frombuffer(blob, np.uint8, stride * a["count"], off).reshape(a["count"], stride)[:, :size].copy()
        arr = data.view(dt).reshape(a["count"], n)
    else:
        arr = np.frombuffer(blob, dt, a["count"] * n, off).reshape(a["count"], n)
    if a.get("normalized"):
        arr = arr.astype(np.float32) / np.iinfo(dt).max
    return arr


def image(doc, blob, tex_index):
    im = doc["images"][doc["textures"][tex_index]["source"]]
    v = doc["bufferViews"][im["bufferView"]]
    s = v.get("byteOffset", 0)
    return np.asarray(Image.open(io.BytesIO(blob[s:s + v["byteLength"]])).convert("RGB"), np.float32) / 255.0


def sample(tex, uv):
    h, w = tex.shape[:2]
    x = (uv[..., 0] % 1.0) * w - 0.5
    y = (uv[..., 1] % 1.0) * h - 0.5
    x0 = np.floor(x).astype(int); y0 = np.floor(y).astype(int)
    fx = (x - x0)[..., None]; fy = (y - y0)[..., None]
    x1 = (x0 + 1) % w; y1 = (y0 + 1) % h; x0 %= w; y0 %= h
    return (tex[y0, x0] * (1 - fx) + tex[y0, x1] * fx) * (1 - fy) + (tex[y1, x0] * (1 - fx) + tex[y1, x1] * fx) * fy


def frame(direction):
    f = np.array(direction, float); f /= np.linalg.norm(f)
    up = np.array([0, 1, 0.0]) if abs(f[1]) < 0.95 else np.array([0, 0, -1.0])
    r = np.cross(up, f); r /= np.linalg.norm(r)
    u = np.cross(f, r)
    return r, u, f


def projetar(src, direction, ppu=1024.0, window=None, paint=None):
    """Devolve (cor RGBA, normal, orm, relevo, janela): matrizes de 0 a 1, alinhadas; janela = (x0, y0, x1, y1)."""
    axes = {"+x": (1, 0, 0), "-x": (-1, 0, 0), "+y": (0, 1, 0), "-y": (0, -1, 0), "+z": (0, 0, 1), "-z": (0, 0, -1)}
    d = direction
    r, u, f = frame(axes[d] if d in axes else ([float(v) for v in d.split(",")] if isinstance(d, str) else d))
    doc, blob = read_glb(src)
    prim = doc["meshes"][0]["primitives"][0]
    P = acc(doc, blob, prim["attributes"]["POSITION"]).astype(np.float64)
    N = acc(doc, blob, prim["attributes"]["NORMAL"]).astype(np.float64)
    UV = acc(doc, blob, prim["attributes"]["TEXCOORD_0"]).astype(np.float64)
    I = acc(doc, blob, prim["indices"]).reshape(-1, 3).astype(np.int64)
    mat = doc["materials"][prim.get("material", 0)]
    tdoc, tblob = read_glb(paint) if paint else (doc, blob)
    tmat = tdoc["materials"][0] if paint else mat
    col = image(tdoc, tblob, tmat["pbrMetallicRoughness"]["baseColorTexture"]["index"])
    orm = image(tdoc, tblob, tmat["pbrMetallicRoughness"]["metallicRoughnessTexture"]["index"])
    nrm = image(tdoc, tblob, tmat["normalTexture"]["index"])

    X, Y, Z = P @ r, P @ u, P @ f
    x0, y0, x1, y1 = window if window else (X.min(), Y.min(), X.max(), Y.max())
    W, H = int(round((x1 - x0) * ppu)), int(round((y1 - y0) * ppu))
    sx = (X - x0) * ppu
    sy = (y1 - Y) * ppu
    depth = np.full((H, W), -1e9, np.float32)
    b_uv = np.zeros((H, W, 2), np.float32); b_n = np.zeros((H, W, 3), np.float32)
    b_t = np.zeros((H, W, 3), np.float32); b_b = np.zeros((H, W, 3), np.float32)
    hit = np.zeros((H, W), bool)
    for a, b, c in I:
        xs = (sx[a], sx[b], sx[c]); ys = (sy[a], sy[b], sy[c])
        ix0, ix1 = max(int(np.floor(min(xs))), 0), min(int(np.ceil(max(xs))) + 1, W)
        iy0, iy1 = max(int(np.floor(min(ys))), 0), min(int(np.ceil(max(ys))) + 1, H)
        if ix0 >= ix1 or iy0 >= iy1:
            continue
        e1, e2 = P[b] - P[a], P[c] - P[a]
        gn = np.cross(e1, e2)
        if gn @ f <= 0:
            continue
        den = (ys[1] - ys[2]) * (xs[0] - xs[2]) + (xs[2] - xs[1]) * (ys[0] - ys[2])
        if abs(den) < 1e-12:
            continue
        gx, gy = np.meshgrid(np.arange(ix0, ix1) + 0.5, np.arange(iy0, iy1) + 0.5)
        w0 = ((ys[1] - ys[2]) * (gx - xs[2]) + (xs[2] - xs[1]) * (gy - ys[2])) / den
        w1 = ((ys[2] - ys[0]) * (gx - xs[2]) + (xs[0] - xs[2]) * (gy - ys[2])) / den
        w2 = 1 - w0 - w1
        z = w0 * Z[a] + w1 * Z[b] + w2 * Z[c]
        sub = depth[iy0:iy1, ix0:ix1]
        m = (w0 >= -1e-4) & (w1 >= -1e-4) & (w2 >= -1e-4) & (z > sub)
        if not m.any():
            continue
        du1, dv1 = UV[b] - UV[a]; du2, dv2 = UV[c] - UV[a]
        dv1, dv2 = -dv1, -dv2                      # glTF: v cresce para baixo; a normal GL quer v para cima
        det = du1 * dv2 - du2 * dv1
        if abs(det) < 1e-14:
            T = e1; B = np.cross(gn, e1)
        else:
            T = (e1 * dv2 - e2 * dv1) / det
            B = (e2 * du1 - e1 * du2) / det
        sub[m] = z[m]
        hit[iy0:iy1, ix0:ix1][m] = True
        w = np.stack([w0, w1, w2], -1)[m]
        b_uv[iy0:iy1, ix0:ix1][m] = w @ UV[[a, b, c]]
        b_n[iy0:iy1, ix0:ix1][m] = w @ N[[a, b, c]]
        b_t[iy0:iy1, ix0:ix1][m] = T
        b_b[iy0:iy1, ix0:ix1][m] = B

    def unit(v):
        return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-12)
    n = unit(b_n)
    t = unit(b_t - n * np.sum(b_t * n, -1, keepdims=True))
    bsign = np.sign(np.sum(np.cross(n, t) * b_b, -1, keepdims=True)); bsign[bsign == 0] = 1
    bt = np.cross(n, t) * bsign
    tn = sample(nrm, b_uv) * 2 - 1
    wn = unit(t * tn[..., :1] + bt * tn[..., 1:2] + n * tn[..., 2:3])
    out_n = np.stack([wn @ r, wn @ u, wn @ f], -1)
    out_n[~hit] = (0, 0, 1)
    c = sample(col, b_uv); c[~hit] = 0
    o = sample(orm, b_uv); o[~hit] = 0
    dz = depth.astype(np.float64); dz[~hit] = Z.min()
    relief = (dz - Z.min()) / max(Z.max() - Z.min(), 1e-9)
    return np.dstack([c, hit.astype(np.float32)]), out_n * 0.5 + 0.5, o, relief, (x0, y0, x1, y1)


def save(arr, path):
    a = np.clip(arr * 255 + 0.5, 0, 255).astype(np.uint8)
    Image.fromarray(a, "RGBA" if a.ndim == 3 and a.shape[2] == 4 else None).save(path)


def main():
    paint = None
    if "--pintura" in sys.argv:
        k = sys.argv.index("--pintura")
        paint = sys.argv[k + 1]
        del sys.argv[k:k + 2]
    src, prefix, d = sys.argv[1], sys.argv[2], sys.argv[3]
    ppu = float(sys.argv[4]) if len(sys.argv) > 4 else 1024.0
    window = [float(v) for v in sys.argv[5:9]] if len(sys.argv) > 8 else None
    c, n, o, relief, win = projetar(src, d, ppu, window, paint)
    save(c, prefix + "_cor.png"); save(n, prefix + "_normal.png"); save(o, prefix + "_orm.png"); save(relief, prefix + "_fundo.png")
    print("%s  %s  %dx%d px  %.0f px por unidade  janela x %.3f..%.3f  y %.3f..%.3f  cobertura %.0f%%" % (
        src, d, c.shape[1], c.shape[0], ppu, win[0], win[2], win[1], win[3], 100.0 * c[..., 3].mean()))


if __name__ == "__main__":
    main()
