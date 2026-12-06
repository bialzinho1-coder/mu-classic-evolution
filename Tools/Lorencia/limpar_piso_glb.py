# -*- coding: utf-8 -*-
"""Apaga do piso de uma peça a sombra pintada de um objeto que mudou de lugar (decisão #164).

    python Tools/Lorencia/limpar_piso_glb.py <peça.glb> --caixa x0,z0,x1,z1 --de dx,dz [--borda 0.25] [--piso A,B] [--conferir]

O modelo gerado traz, pintada no piso, a sombra de cada objeto. Quando o objeto muda de lugar
(mover_partes_glb.py), a sombra fica para trás. Aqui o pedaço de piso dentro da caixa (metros, no espaço da peça:
x leste, z sul) recebe a pintura de outro pedaço do mesmo piso, que fica dx,dz adiante e está limpo. A troca some
aos poucos numa faixa de "borda" metros, para não deixar marca de recorte.

Só a imagem de cor muda; a malha não. O piso são os triângulos virados para cima na altura A..B (sem --piso, a
altura em que há mais piso). Pode rodar mais de uma vez, uma caixa por vez; cada uso fica anotado em asset.extras.
"""
import argparse, io, json, struct, sys
import numpy as np
from PIL import Image

MARK = "lorencia_piso_limpo"


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    ap = argparse.ArgumentParser()
    ap.add_argument("glb")
    ap.add_argument("--caixa", required=True)
    ap.add_argument("--de", required=True, help="dx,dz: de onde vem a pintura limpa, a partir de cada ponto da caixa (m)")
    ap.add_argument("--borda", type=float, default=0.25)
    ap.add_argument("--piso", help="altura mínima e máxima do piso (m)")
    ap.add_argument("--conferir", action="store_true")
    a = ap.parse_args()
    x0, z0, x1, z1 = [float(v) for v in a.caixa.split(",")]
    dx, dz = [float(v) for v in a.de.split(",")]

    raw = open(a.glb, "rb").read()
    assert raw[:4] == b"glTF", a.glb
    jlen = struct.unpack("<I", raw[12:16])[0]
    doc = json.loads(raw[20:20 + jlen])
    blen = struct.unpack("<I", raw[20 + jlen:24 + jlen])[0]
    blob = raw[28 + jlen:28 + jlen + blen]
    prims = [p for m in doc["meshes"] for p in m["primitives"]]
    assert len(prims) == 1, "esperava uma malha só"
    prim = prims[0]

    def read(i, dt, n):
        acc = doc["accessors"][i]
        view = doc["bufferViews"][acc["bufferView"]]
        assert not view.get("byteStride"), "arquivo em formato inesperado"
        off = view.get("byteOffset", 0) + acc.get("byteOffset", 0)
        return np.frombuffer(blob[off:off + acc["count"] * n * np.dtype(dt).itemsize], dt).reshape(-1, n)

    pos = read(prim["attributes"]["POSITION"], "<f4", 3).astype(np.float64)
    uv = read(prim["attributes"]["TEXCOORD_0"], "<f4", 2).astype(np.float64)
    ia = doc["accessors"][prim["indices"]]
    idx = read(prim["indices"], {5123: "<u2", 5125: "<u4"}[ia["componentType"]], 1).astype(np.int64).reshape(-1, 3)
    pa, pb, pc = pos[idx[:, 0]], pos[idx[:, 1]], pos[idx[:, 2]]
    nrm = np.cross(pb - pa, pc - pa)
    size = np.linalg.norm(nrm, axis=1) + 1e-12
    cy = (pa[:, 1] + pb[:, 1] + pc[:, 1]) / 3.0
    flat = nrm[:, 1] / size > 0.95
    if a.piso:
        lo, hi = [float(v) for v in a.piso.split(",")]
    else:
        m = flat & (cy < 1.0)
        order = np.argsort(cy[m])
        acc_area = np.cumsum(size[m][order])
        mid = cy[m][order][np.searchsorted(acc_area, 0.5 * acc_area[-1])]
        lo, hi = mid - 0.06, mid + 0.06
    floor = idx[flat & (cy >= lo) & (cy <= hi)]
    print("piso: %d triângulos entre %.2f e %.2f m de altura" % (len(floor), lo, hi))

    tex = doc["textures"][doc["materials"][prim["material"]]["pbrMetallicRoughness"]["baseColorTexture"]["index"]]
    image = doc["images"][tex["source"]]
    view = doc["bufferViews"][image["bufferView"]]
    start = view.get("byteOffset", 0)
    src = Image.open(io.BytesIO(blob[start:start + view["byteLength"]]))
    kind = src.format
    old = np.asarray(src.convert("RGB")).astype(np.float64)
    new = old.copy()
    h, w = old.shape[:2]

    def bary(px, py, t):
        """Pesos dos três cantos do triângulo t (3 × 2) nos pontos px, py."""
        d = (t[1, 1] - t[2, 1]) * (t[0, 0] - t[2, 0]) + (t[2, 0] - t[1, 0]) * (t[0, 1] - t[2, 1])
        if abs(d) < 1e-12:
            return None
        u = ((t[1, 1] - t[2, 1]) * (px - t[2, 0]) + (t[2, 0] - t[1, 0]) * (py - t[2, 1])) / d
        v = ((t[2, 1] - t[0, 1]) * (px - t[2, 0]) + (t[0, 0] - t[2, 0]) * (py - t[2, 1])) / d
        return u, v, 1.0 - u - v

    def sample(su, sv):
        fx = np.clip(su * w - 0.5, 0, w - 1.001)
        fy = np.clip(sv * h - 0.5, 0, h - 1.001)
        ix, iy = fx.astype(int), fy.astype(int)
        tx, ty = (fx - ix)[:, None], (fy - iy)[:, None]
        return (old[iy, ix] * (1 - tx) * (1 - ty) + old[iy, ix + 1] * tx * (1 - ty)
                + old[iy + 1, ix] * (1 - tx) * ty + old[iy + 1, ix + 1] * tx * ty)

    changed = 0
    for t in floor:
        tp = uv[t] * [w, h]
        xz = pos[t][:, [0, 2]]
        if xz[:, 0].max() < x0 or xz[:, 0].min() > x1 or xz[:, 1].max() < z0 or xz[:, 1].min() > z1:
            continue
        bx0, bx1 = max(0, int(tp[:, 0].min()) - 2), min(w, int(tp[:, 0].max()) + 3)
        by0, by1 = max(0, int(tp[:, 1].min()) - 2), min(h, int(tp[:, 1].max()) + 3)
        gx, gy = np.meshgrid(np.arange(bx0, bx1) + 0.5, np.arange(by0, by1) + 0.5)
        got = bary(gx.ravel(), gy.ravel(), tp)
        if got is None:
            continue
        b0, b1, b2 = got
        area2 = abs((tp[1, 0] - tp[0, 0]) * (tp[2, 1] - tp[0, 1]) - (tp[2, 0] - tp[0, 0]) * (tp[1, 1] - tp[0, 1]))
        longest = max(np.linalg.norm(tp[i] - tp[j]) for i, j in ((0, 1), (1, 2), (2, 0)))
        tol = 2.0 / max(area2 / longest, 1e-6)          # dois pixels de folga em volta, por causa do filtro da imagem
        keep = (b0 >= -tol) & (b1 >= -tol) & (b2 >= -tol)
        wx = b0 * xz[0, 0] + b1 * xz[1, 0] + b2 * xz[2, 0]
        wz = b0 * xz[0, 1] + b1 * xz[1, 1] + b2 * xz[2, 1]
        wgt = np.clip(np.minimum.reduce([wx - x0, x1 - wx, wz - z0, z1 - wz]) / max(a.borda, 1e-6), 0.0, 1.0)
        keep &= wgt > 0
        if not keep.any():
            continue
        sx, sz = wx[keep] + dx, wz[keep] + dz
        su = np.full(len(sx), np.nan)
        sv = np.full(len(sx), np.nan)
        for s in floor:                                   # em que triângulo do piso cai o ponto de origem
            got = bary(sx, sz, pos[s][:, [0, 2]])
            if got is None:
                continue
            c0, c1, c2 = got
            hit = (c0 >= -1e-4) & (c1 >= -1e-4) & (c2 >= -1e-4) & np.isnan(su)
            su[hit] = c0[hit] * uv[s[0], 0] + c1[hit] * uv[s[1], 0] + c2[hit] * uv[s[2], 0]
            sv[hit] = c0[hit] * uv[s[0], 1] + c1[hit] * uv[s[1], 1] + c2[hit] * uv[s[2], 1]
        ok = ~np.isnan(su)
        py = gy.ravel()[keep][ok].astype(int)
        px = gx.ravel()[keep][ok].astype(int)
        k = wgt[keep][ok][:, None]
        new[py, px] = old[py, px] * (1 - k) + sample(su[ok], sv[ok]) * k
        changed += int(ok.sum())
    print("pontos da imagem trocados: %d (imagem de %d × %d)" % (changed, w, h))
    if a.conferir or not changed:
        return

    buf = io.BytesIO()
    out_img = Image.fromarray(np.clip(new + 0.5, 0, 255).astype(np.uint8))
    if kind == "JPEG":
        out_img.save(buf, "JPEG", quality=92, subsampling=0)
    else:
        out_img.save(buf, "PNG")
    target = doc["images"][tex["source"]]["bufferView"]
    out = bytearray()
    for n, v in enumerate(doc["bufferViews"]):
        off = v.get("byteOffset", 0)
        chunk = buf.getvalue() if n == target else blob[off:off + v["byteLength"]]
        out += b"\x00" * (-len(out) % 4)
        v["byteOffset"] = len(out)
        v["byteLength"] = len(chunk)
        out += chunk
    out += b"\x00" * (-len(out) % 4)
    doc["buffers"][0]["byteLength"] = len(out)
    doc["asset"].setdefault("extras", {}).setdefault(MARK, []).append({"caixa": [x0, z0, x1, z1], "de": [dx, dz], "borda": a.borda})
    text = json.dumps(doc, separators=(",", ":"), ensure_ascii=True).encode("ascii")
    text += b" " * (-len(text) % 4)
    body = struct.pack("<I4s", len(text), b"JSON") + text + struct.pack("<I4s", len(out), b"BIN\x00") + bytes(out)
    open(a.glb, "wb").write(struct.pack("<4sII", b"glTF", 2, 12 + len(body)) + body)
    print("gravado:", a.glb)


main()
