# -*- coding: utf-8 -*-
"""Deixa plano o piso em que o herói anda dentro de uma peça (pipeline: o chão do jogo é plano, na altura zero).

    python Tools/Lorencia/aplainar_piso_glb.py <entrada.glb> <saida.glb> --faixa X0,X1 --piso H [--ate 0.45] [--teto T]
                                               [--medir Z0,Z1]

Por quê: o gerador de modelos faz ponte com lombada e pátio em rampa. No jogo o herói anda num plano; onde o piso do
modelo sobe, o pé dele afunda na pedra. Aqui o piso é medido ao longo do comprimento da peça (eixo z), dentro da
faixa de largura --faixa (x, em metros, onde não há parede), e tudo o que está naquele trecho desce o quanto o piso
passa de --piso. O que está acima do piso desce cada vez menos, até não descer nada na altura --teto: telhado e
topo de torre não saem do lugar; parapeito, cerca e porta encolhem alguns centímetros.
--medir limita o trecho de z em que o piso é medido (fora dele vale a medida da ponta mais próxima): serve quando
há móvel ou muro em cima do piso num dos lados.
Só desce: onde o piso do modelo está abaixo de --piso, nada muda. As imagens e o resto do arquivo não mudam.
"""
import argparse, json, math, struct

BIN = 0.08        # passo da medida ao longo de z (m)
COL = 0.16        # passo da medida ao longo de x (m)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("entrada")
    ap.add_argument("saida")
    ap.add_argument("--faixa", required=True, help="x0,x1 (m): a largura livre do piso, onde ele é medido")
    ap.add_argument("--piso", type=float, required=True, help="altura (m, no modelo) em que o piso deve ficar")
    ap.add_argument("--ate", type=float, default=0.45, help="quanto acima de --piso ainda conta como piso (m)")
    ap.add_argument("--teto", type=float, default=None, help="altura (m) a partir da qual nada desce; padrão: piso + 1,8")
    ap.add_argument("--medir", default=None, help="z0,z1 (m): trecho em que o piso é medido; fora dele vale a ponta")
    args = ap.parse_args()
    span = [float(v) for v in args.medir.split(",")] if args.medir else [-1e9, 1e9]
    x0, x1 = [float(v) for v in args.faixa.split(",")]
    roof = args.teto if args.teto is not None else args.piso + 1.8

    raw = open(args.entrada, "rb").read()
    assert raw[:4] == b"glTF", "não é um GLB"
    jlen = struct.unpack("<I", raw[12:16])[0]
    doc = json.loads(raw[20:20 + jlen])
    blen = struct.unpack("<I", raw[20 + jlen:24 + jlen])[0]
    blob = bytearray(raw[28 + jlen:28 + jlen + blen])

    prims = []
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
            prims.append((a, off, stride, pos, idx))

    # o piso: em cada trecho de z, a superfície mais alta até --ate acima do piso, coluna por coluna de x
    limit = args.piso + args.ate
    top = {}
    for a, off, stride, pos, idx in prims:
        for k in range(0, len(idx), 3):
            p, q, r = pos[idx[k]], pos[idx[k + 1]], pos[idx[k + 2]]
            if min(p[1], q[1], r[1]) > limit or max(p[0], q[0], r[0]) < x0 or min(p[0], q[0], r[0]) > x1:
                continue
            n = max(1, int(max(math.dist(p, q), math.dist(q, r), math.dist(r, p)) / (BIN * 0.5)) + 1)
            for i in range(n + 1):
                for j in range(n + 1 - i):
                    u, w = i / float(n), j / float(n)
                    t = 1.0 - u - w
                    x, y = p[0] * u + q[0] * w + r[0] * t, p[1] * u + q[1] * w + r[1] * t
                    z = p[2] * u + q[2] * w + r[2] * t
                    if x0 <= x <= x1 and args.piso - 0.3 <= y <= limit and span[0] <= z <= span[1]:
                        c = (int(math.floor(z / BIN)), int(math.floor(x / COL)))
                        top[c] = max(top.get(c, -1e9), y)
    rows = {}
    for (cz, cx), y in top.items():
        rows.setdefault(cz, []).append(y)
    assert rows, "nenhum piso achado na faixa"
    floor = {}
    for cz, ys in rows.items():
        ys.sort()
        floor[cz] = max(args.piso, ys[len(ys) // 4])       # o quarto de baixo: parede e pé de móvel não contam
    z_lo, z_hi = min(floor), max(floor)
    for cz in range(z_lo, z_hi + 1):                        # buraco na medida: vale o vizinho
        if cz not in floor:
            floor[cz] = floor[cz - 1]
    smooth = {cz: sum(floor[min(z_hi, max(z_lo, cz + d))] for d in (-2, -1, 0, 1, 2)) / 5.0 for cz in range(z_lo, z_hi + 1)}

    def floor_at(z):
        f = z / BIN - 0.5
        a = int(math.floor(f))
        t = f - a
        a0, a1 = min(z_hi, max(z_lo, a)), min(z_hi, max(z_lo, a + 1))
        return smooth[a0] + (smooth[a1] - smooth[a0]) * t

    moved, most = 0, 0.0
    for a, off, stride, pos, idx in prims:
        out = []
        for x, y, z in pos:
            f = floor_at(z)
            drop = f - args.piso
            if drop > 0.002 and y < roof:
                weight = 1.0 if y <= f else 1.0 - (y - f) / (roof - f)
                y -= drop * weight
                moved += 1
                most = max(most, drop * weight)
            out.append((x, y, z))
        for k, q in enumerate(out):
            struct.pack_into("<fff", blob, off + k * stride, *q)
        a["min"] = [min(q[i] for q in out) for i in range(3)]
        a["max"] = [max(q[i] for q in out) for i in range(3)]

    text = json.dumps(doc, separators=(",", ":")).encode("utf-8")
    text += b" " * (-len(text) % 4)
    total = 12 + 8 + len(text) + 8 + len(blob)
    with open(args.saida, "wb") as f:
        f.write(b"glTF" + struct.pack("<II", 2, total))
        f.write(struct.pack("<I", len(text)) + b"JSON" + text)
        f.write(struct.pack("<I", len(blob)) + b"BIN\x00" + bytes(blob))
    profile = " ".join("%.2f" % (smooth[cz] - args.piso) for cz in range(z_lo, z_hi + 1, 4))
    print("%s: piso mais alto estava %.2f m acima de %.2f | %d pontos desceram (o que mais desceu: %.2f m)" % (
        args.saida, max(smooth.values()) - args.piso, args.piso, moved, most))
    print("  quanto o piso passava, de %.2f a %.2f m em z, a cada %.2f m: %s" % (z_lo * BIN, z_hi * BIN, BIN * 4, profile))


main()
