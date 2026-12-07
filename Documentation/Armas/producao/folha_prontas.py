# -*- coding: utf-8 -*-
"""Folha de conferência das armas prontas, sem Blender: lê cada .glb (saída de preparar_armas.py, sem compressão),
desenha os triângulos com a cor da textura (vista ortográfica, luz simples) de FRENTE e DE LADO, todas na MESMA ESCALA
(PXM pixels por metro) e com a MÃO NA MESMA ALTURA (linha vermelha). Régua a cada 0,5 m à esquerda.
uso: python folha_prontas.py <pasta com .glb> <tabela_preparo.json> <relatorio_preparo.json> <saida.jpg> [nome ...]
     python folha_prontas.py --uma <arquivo.glb> <saida.png> [fator_escurecer]   (só a frente de uma arma, maior)
"""
import io, json, struct, sys, os
import numpy as np
from PIL import Image, ImageDraw, ImageFont

UN = 0.5277771950702763 * 1.8
MAO_Y = -0.40 * UN
CT = {5120: np.int8, 5121: np.uint8, 5122: np.int16, 5123: np.uint16, 5125: np.uint32, 5126: np.float32}
NC = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}


def ler_glb(path):
    raw = open(path, "rb").read()
    jl = struct.unpack("<I", raw[12:16])[0]
    d = json.loads(raw[20:20 + jl])
    bl = struct.unpack("<I", raw[20 + jl:24 + jl])[0]
    blob = raw[28 + jl:28 + jl + bl]

    def acc(i):
        a = d["accessors"][i]; v = d["bufferViews"][a["bufferView"]]
        off = v.get("byteOffset", 0) + a.get("byteOffset", 0)
        n = NC[a["type"]]; dt = np.dtype(CT[a["componentType"]])
        stride = v.get("byteStride", 0) or dt.itemsize * n
        arr = np.ndarray((a["count"], n), dt, blob, off, (stride, dt.itemsize)).astype(np.float64)
        if a.get("normalized"):
            arr /= np.iinfo(CT[a["componentType"]]).max
        return arr
    V, UV, F, tex, fator = [], [], [], None, [1, 1, 1, 1]
    base = 0
    for m in d["meshes"]:
        for p in m["primitives"]:
            pos = acc(p["attributes"]["POSITION"]); V.append(pos)
            UV.append(acc(p["attributes"]["TEXCOORD_0"]) if "TEXCOORD_0" in p["attributes"] else np.zeros((len(pos), 2)))
            F.append(acc(p["indices"]).astype(np.int64).reshape(-1, 3) + base); base += len(pos)
            mat = d["materials"][p["material"]]["pbrMetallicRoughness"]
            fator = mat.get("baseColorFactor", fator)
            if tex is None and "baseColorTexture" in mat:
                im = d["images"][d["textures"][mat["baseColorTexture"]["index"]]["source"]]
                v = d["bufferViews"][im["bufferView"]]
                tex = Image.open(io.BytesIO(blob[v.get("byteOffset", 0):v.get("byteOffset", 0) + v["byteLength"]])).convert("RGB")
    # o nó pode ter transformação; o exportador do Blender põe a malha no nó com escala 1 (conferido no relatório de medidas)
    return np.vstack(V), np.vstack(UV), np.vstack(F), tex, fator


def desenhar(V, UV, F, tex, fator, vista, pxm, larg_m, z_baixo, z_alto, escurecer=None):
    """vista 'frente': olha ao longo de X (vê largura Z e comprimento Y); 'lado': olha ao longo de Z (vê espessura X)."""
    if escurecer is None:
        escurecer = fator[0]
    escurecer = escurecer ** (1 / 2.2)     # o fator do glTF é linear; a textura aqui é sRGB
    W, H = int(larg_m * pxm), int((z_alto - z_baixo) * pxm)
    img = Image.new("RGB", (W, H), (106, 106, 112))
    dr = ImageDraw.Draw(img)
    P = V * UN
    h = P[:, 1]
    if vista == "frente":
        u, prof = P[:, 2], P[:, 0]
    else:
        u, prof = P[:, 0], -P[:, 2]
    X = W / 2 + u * pxm; Y = (z_alto - h) * pxm
    T = P[F]
    n = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]); nn = np.linalg.norm(n, axis=1) + 1e-12; n /= nn[:, None]
    olho = np.array([1, 0, 0]) if vista == "frente" else np.array([0, 0, -1])
    luz = olho * 0.8 + np.array([0, 0.6, 0]); luz = luz / np.linalg.norm(luz)
    sh = 0.35 + 0.65 * np.abs(n @ luz)
    tw, th = tex.size if tex else (1, 1)
    tx = np.asarray(tex) if tex else None
    uvc = UV[F].mean(axis=1)
    ordem = np.argsort(prof[F].mean(axis=1))[::-1] if vista == "frente" else np.argsort(prof[F].mean(axis=1))[::-1]
    # pinta do mais longe para o mais perto (o olho da frente está em -X: longe = X maior)
    if vista == "frente":
        ordem = np.argsort(-prof[F].mean(axis=1))
    else:
        ordem = np.argsort(-prof[F].mean(axis=1))
    for i in ordem:
        if tx is not None:
            uu = int(np.clip(uvc[i, 0] % 1.0 * tw, 0, tw - 1)); vv = int(np.clip(uvc[i, 1] % 1.0 * th, 0, th - 1))
            c = tx[vv, uu].astype(float)
        else:
            c = np.array([200.0, 200, 200])
        c = np.clip(c * sh[i] * escurecer, 0, 255).astype(int)
        a, b, d = F[i]
        dr.polygon([(X[a], Y[a]), (X[b], Y[b]), (X[d], Y[d])], fill=tuple(c))
    return img


def fonte(n):
    try:
        return ImageFont.truetype("arial.ttf", n)
    except Exception:
        return ImageFont.load_default()


def principal_uma():
    V, UV, F, tex, fator = ler_glb(sys.argv[2])
    k = float(sys.argv[4]) if len(sys.argv) > 4 else None
    zb, za = V[:, 1].min() * UN - 0.03, V[:, 1].max() * UN + 0.03
    lm = max(0.3, 2 * np.abs(V[:, 2]).max() * UN + 0.1)
    desenhar(V, UV, F, tex, fator, "frente", 500, lm, zb, za, k).save(sys.argv[3])


def principal_folha():
    pasta, tab, relp, saida = sys.argv[1:5]
    nomes = sys.argv[5:]
    T = {w["arquivo"]: w for w in json.load(open(tab, encoding="utf-8"))["armas"]}
    R = json.load(open(relp, encoding="utf-8"))
    if not nomes:
        nomes = [w for w in T]
    PXM = 260
    ZB, ZA = -1.45, 1.15
    f1, f2 = fonte(20), fonte(16)
    cel = []
    for nm in nomes:
        V, UV, F, tex, fator = ler_glb(os.path.join(pasta, nm + ".glb"))
        lm = max(0.32, 2 * np.abs(V[:, 2]).max() * UN + 0.08)
        fr = desenhar(V, UV, F, tex, fator, "frente", PXM, lm, ZB, ZA)
        la = desenhar(V, UV, F, tex, fator, "lado", PXM, 0.22, ZB, ZA)
        w = fr.width + la.width + 6
        c = Image.new("RGB", (max(w, 210), fr.height + 70), (24, 24, 26))
        c.paste(fr, (0, 70)); c.paste(la, (fr.width + 6, 70))
        d = ImageDraw.Draw(c)
        ym = 70 + (ZA - MAO_Y) * PXM
        d.line([(0, ym), (c.width, ym)], fill=(230, 40, 40), width=2)
        yc = 70 + ZA * PXM
        d.line([(0, yc), (8, yc)], fill=(255, 255, 255), width=1)
        r, t = R.get(nm, {}), T[nm]
        d.text((4, 2), "%s  %s" % (nm, t["codigo"]), fill=(255, 220, 120), font=f1)
        d.text((4, 25), t["arma"][:26], fill=(230, 230, 230), font=f2)
        d.text((4, 45), "%.2f m | %s | %s" % (r.get("comprimento_m", 0), "2 mãos" if t["maos"] == 2 else "1 mão", t["familia"]), fill=(200, 200, 200), font=f2)
        cel.append(c)
    # régua
    reg = Image.new("RGB", (60, cel[0].height), (24, 24, 26))
    d = ImageDraw.Draw(reg)
    for k in range(int(ZB * 2), int(ZA * 2) + 1):
        m = k / 2; y = 70 + (ZA - m) * PXM
        d.line([(40, y), (60, y)], fill=(255, 255, 255), width=2)
        d.text((2, y - 9), "%+.1f" % m, fill=(255, 255, 255), font=f2)
    d.text((2, 70 + (ZA - MAO_Y) * PXM + 4), "mão", fill=(230, 60, 60), font=f2)
    por_linha = 11
    linhas = [cel[i:i + por_linha] for i in range(0, len(cel), por_linha)]
    Wt = max(60 + sum(c.width + 8 for c in l) for l in linhas)
    Ht = sum(c.height + 10 for c in [l[0] for l in linhas])
    folha = Image.new("RGB", (Wt, Ht), (10, 10, 12))
    y = 0
    for l in linhas:
        folha.paste(reg, (0, y)); x = 62
        for c in l:
            folha.paste(c, (x, y)); x += c.width + 8
        y += l[0].height + 10
    folha.save(saida, quality=90)
    print(saida, folha.size)


if __name__ == "__main__":
    if sys.argv[1] == "--uma":
        principal_uma()
    else:
        principal_folha()
