# -*- coding: utf-8 -*-
"""Tira de um GLB as chamas que vieram modeladas como placa parada e anota onde entra o fogo animado.

    python Tools/Lorencia/tirar_fogo_glb.py <arquivo.glb>

Por quê: o modelo gerado traz a chama da tocha como malha pintada, que não se mexe (decisão #148). Aqui os triângulos
cor de fogo saem do arquivo, e o ponto de cada chama vai para <arquivo>.efeitos.json, na chave "fogo"
([x, y, z] no espaço da peça, em metros). O cenário lê esse arquivo e põe ali partículas e uma luz que tremula.
Rode depois do ajustar_prop: o ajuste regrava o GLB inteiro. O arquivo é regravado no lugar.
"""
import io, json, os, struct, sys
from PIL import Image

MIN_CLUSTER = 8      # menos vértices cor de fogo juntos que isto é reflexo pintado na pedra, não chama
LINK = 0.7           # vértices cor de fogo a menos desta distância são da mesma chama (m)


def is_fire(c):
    return c[0] > 170 and c[0] - c[2] > 90 and c[1] > 70


PAD = 0.12           # folga da caixa da chama (m)
REACH = 0.5          # até onde, para os lados da chama achada, um triângulo cor de fogo ainda é dela (m)
BOWL = 1.6           # um braseiro é uma parte solta da malha menor que isto, na planta (m)
# pontos de amostra dentro do triângulo (pesos dos três cantos)
SAMPLES = [(1 / 3, 1 / 3, 1 / 3), (0.6, 0.2, 0.2), (0.2, 0.6, 0.2), (0.2, 0.2, 0.6),
           (0.45, 0.45, 0.1), (0.45, 0.1, 0.45), (0.1, 0.45, 0.45)]


def main():
    path = sys.argv[1]
    raw = open(path, "rb").read()
    assert raw[:4] == b"glTF", "não é um GLB"
    jlen = struct.unpack("<I", raw[12:16])[0]
    doc = json.loads(raw[20:20 + jlen])
    blen = struct.unpack("<I", raw[20 + jlen:24 + jlen])[0]
    blob = bytearray(raw[28 + jlen:28 + jlen + blen])

    def where(i):
        a = doc["accessors"][i]
        v = doc["bufferViews"][a["bufferView"]]
        return a, v.get("byteOffset", 0) + a.get("byteOffset", 0), v.get("byteStride", 0)

    def read(i, fmt):
        a, off, stride = where(i)
        stride = stride or struct.calcsize(fmt)
        return [struct.unpack_from(fmt, blob, off + k * stride) for k in range(a["count"])]

    anchors = []
    removed = 0
    for mesh in doc["meshes"]:
        for prim in mesh["primitives"]:
            pos = read(prim["attributes"]["POSITION"], "<fff")
            uvs = read(prim["attributes"]["TEXCOORD_0"], "<ff")
            mat = doc["materials"][prim["material"]]
            tex = doc["textures"][mat["pbrMetallicRoughness"]["baseColorTexture"]["index"]]
            view = doc["bufferViews"][doc["images"][tex["source"]]["bufferView"]]
            start = view.get("byteOffset", 0)
            img = Image.open(io.BytesIO(bytes(blob[start:start + view["byteLength"]]))).convert("RGB")
            w, h = img.size
            px = img.load()
            hot = [k for k, (u, t) in enumerate(uvs)
                   if is_fire(px[min(w - 1, max(0, int((u % 1.0) * w))), min(h - 1, max(0, int((t % 1.0) * h)))])]

            # junta os vértices cor de fogo em chamas
            group = {}
            clusters = []
            for k in hot:
                if k in group:
                    continue
                stack = [k]
                group[k] = len(clusters)
                members = []
                while stack:
                    cur = stack.pop()
                    members.append(cur)
                    for other in hot:
                        if other not in group and sum((pos[cur][i] - pos[other][i]) ** 2 for i in range(3)) < LINK ** 2:
                            group[other] = len(clusters)
                            stack.append(other)
                clusters.append(members)
            boxes = []
            for members in clusters:
                if len(members) < MIN_CLUSTER:
                    continue
                pts = [pos[k] for k in members]
                low = min(p[1] for p in pts)
                boxes.append(([min(p[i] for p in pts) - PAD for i in range(3)], [max(p[i] for p in pts) + PAD for i in range(3)]))
                boxes[-1][0][1] = low   # para baixo não há folga: ali fica o braseiro

            def color_at(u, t2):
                return px[min(w - 1, max(0, int((u % 1.0) * w))), min(h - 1, max(0, int((t2 % 1.0) * h)))]

            def near_box(v, b):
                lo, hi = boxes[b]
                return lo[1] <= pos[v][1] and all(lo[i] - REACH <= pos[v][i] <= hi[i] + REACH for i in (0, 2))

            a, off, stride = where(prim["indices"])
            fmt = {5123: "<H", 5125: "<I"}[a["componentType"]]
            size = struct.calcsize(fmt)
            idx = [struct.unpack_from(fmt, blob, off + k * size)[0] for k in range(a["count"])]
            keep = []
            for k in range(0, len(idx), 3):
                tri = idx[k:k + 3]
                # Vale a cor do miolo do triângulo, não a dos cantos: a placa grande da chama tem os cantos fora da
                # cor de fogo, e o suporte da tocha tem cantos cor de fogo sem ser chama (tirá-lo abre buraco).
                fire_n = sum(1 for wa, wb, wc in SAMPLES if is_fire(color_at(
                    wa * uvs[tri[0]][0] + wb * uvs[tri[1]][0] + wc * uvs[tri[2]][0],
                    wa * uvs[tri[0]][1] + wb * uvs[tri[1]][1] + wc * uvs[tri[2]][1])))
                near = [b for b in range(len(boxes)) if any(near_box(v, b) for v in tri)]
                if fire_n * 2 > len(SAMPLES) and near:
                    removed += 1
                else:
                    keep.extend(tri)

            # O fogo nasce no meio do braseiro. O braseiro é uma parte solta da malha (não tem triângulo em comum com
            # a ponte), pequena, logo abaixo da chama tirada: fica a maior que atende a isso.
            weld = {}
            wid = [weld.setdefault((round(q[0], 3), round(q[1], 3), round(q[2], 3)), len(weld)) for q in pos]
            parent = list(range(len(weld)))

            def find(x):
                while parent[x] != x:
                    parent[x] = parent[parent[x]]
                    x = parent[x]
                return x

            for k in range(0, len(keep), 3):
                root = find(wid[keep[k]])
                parent[find(wid[keep[k + 1]])] = root
                parent[find(wid[keep[k + 2]])] = root
            parts = {}
            for v in keep:
                parts.setdefault(find(wid[v]), []).append(pos[v])
            for lo, hi in boxes:
                best = None
                for pts in parts.values():
                    plo = [min(q[i] for q in pts) for i in range(3)]
                    phi = [max(q[i] for q in pts) for i in range(3)]
                    small = phi[0] - plo[0] < BOWL and phi[2] - plo[2] < BOWL
                    under = all(plo[i] <= hi[i] and phi[i] >= lo[i] for i in (0, 2)) and lo[1] - 0.2 <= phi[1] <= lo[1] + 0.5
                    if small and under and (best is None or len(pts) > best[0]):
                        best = (len(pts), [(plo[0] + phi[0]) / 2.0, phi[1], (plo[2] + phi[2]) / 2.0])
                at = best[1] if best else [(lo[0] + hi[0]) / 2.0, lo[1], (lo[2] + hi[2]) / 2.0]
                anchors.append([round(c, 3) for c in at])
            for k, v in enumerate(keep):
                struct.pack_into(fmt, blob, off + k * size, v)
            a["count"] = len(keep)

    text = json.dumps(doc, separators=(",", ":")).encode("utf-8")
    text += b" " * (-len(text) % 4)
    total = 12 + 8 + len(text) + 8 + len(blob)
    with open(path, "wb") as f:
        f.write(b"glTF" + struct.pack("<II", 2, total))
        f.write(struct.pack("<I", len(text)) + b"JSON" + text)
        f.write(struct.pack("<I", len(blob)) + b"BIN\x00" + bytes(blob))

    side = os.path.splitext(path)[0] + ".efeitos.json"
    fx = json.load(open(side, encoding="utf-8")) if os.path.exists(side) else {}
    fx["fogo"] = sorted(anchors, key=lambda p: p[2])
    fx["origem"] = "Pontos das chamas achados por Tools/Lorencia/tirar_fogo_glb.py (decisao #148). x leste, y altura, z sul, em metros, no espaco da peca."
    with open(side, "w", encoding="utf-8", newline="\n") as f:
        f.write(json.dumps(fx, ensure_ascii=False, indent=1) + "\n")
    print("%s: %d triangulos de chama tirados, %d chamas -> %s" % (path, removed, len(anchors), side))
    for p in fx["fogo"]:
        print("  chama em", p)


main()
