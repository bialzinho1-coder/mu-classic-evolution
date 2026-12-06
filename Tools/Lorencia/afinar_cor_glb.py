# -*- coding: utf-8 -*-
"""Aproxima a cor de uma peça da cor das outras peças da cidade, sem mexer na malha.

    python Tools/Lorencia/afinar_cor_glb.py <arquivo.glb> --alvo R,G,B [--forca 0.6] [--so-medir]

Por quê: cada modelo sai do gerador com um tom um pouco diferente, mesmo quando as imagens de conceito são da mesma
pedra (decisão #159: a muralha saiu acinzentada, o portão e o canto amarelados). Aqui a textura de cor ganha um
ajuste por canal que leva a cor média dela para perto do alvo. --forca 1 iguala a média; 0.6 vai 60% do caminho,
para o musgo e os detalhes não mudarem de cor. O arquivo é regravado no lugar. Rodar uma vez só por peça, a partir
do arquivo que saiu do ajustar_prop: rodar de novo soma os ajustes.
"""
import io, json, struct, sys
from PIL import Image


def main():
    args = sys.argv[1:]
    path = args[0]
    target = [float(v) for v in args[args.index("--alvo") + 1].split(",")] if "--alvo" in args else None
    force = float(args[args.index("--forca") + 1]) if "--forca" in args else 0.6
    raw = open(path, "rb").read()
    assert raw[:4] == b"glTF", "não é um GLB"
    jlen = struct.unpack("<I", raw[12:16])[0]
    doc = json.loads(raw[20:20 + jlen])
    blen = struct.unpack("<I", raw[20 + jlen:24 + jlen])[0]
    blob = raw[28 + jlen:28 + jlen + blen]
    views = doc["bufferViews"]
    chunks = [blob[v.get("byteOffset", 0):v.get("byteOffset", 0) + v["byteLength"]] for v in views]

    done = set()
    for mat in doc["materials"]:
        tex = mat.get("pbrMetallicRoughness", {}).get("baseColorTexture")
        if tex is None:
            continue
        source = doc["textures"][tex["index"]]["source"]
        if source in done:
            continue
        done.add(source)
        entry = doc["images"][source]
        i = entry["bufferView"]
        img = Image.open(io.BytesIO(chunks[i])).convert("RGB")
        small = img.resize((128, 128))
        px = [small.getpixel((x, y)) for y in range(128) for x in range(128)]
        px = [p for p in px if sum(p) > 60]          # o fundo preto do atlas não entra na média
        mean = [sum(p[c] for p in px) / len(px) for c in range(3)]
        print("%s: cor média %.0f %.0f %.0f" % (path, mean[0], mean[1], mean[2]))
        if target is None or "--so-medir" in args:
            continue
        gain = [1.0 + force * (target[c] / mean[c] - 1.0) for c in range(3)]
        bands = [b.point(lambda v, k=gain[c]: min(255, int(v * k + 0.5))) for c, b in enumerate(img.split())]
        out = io.BytesIO()
        fmt = "PNG" if entry.get("mimeType") == "image/png" else "JPEG"
        Image.merge("RGB", bands).save(out, fmt, **({} if fmt == "PNG" else {"quality": 92, "subsampling": 0}))
        chunks[i] = out.getvalue()
        print("%s: ganho por canal %.2f %.2f %.2f" % (path, gain[0], gain[1], gain[2]))
    if target is None or "--so-medir" in args:
        return

    body = bytearray()
    for v, data in zip(views, chunks):
        while len(body) % 4:
            body.append(0)
        v["byteOffset"] = len(body)
        v["byteLength"] = len(data)
        body += data
    while len(body) % 4:
        body.append(0)
    doc["buffers"][0]["byteLength"] = len(body)
    text = json.dumps(doc, separators=(",", ":")).encode("utf-8")
    text += b" " * (-len(text) % 4)
    total = 12 + 8 + len(text) + 8 + len(body)
    with open(path, "wb") as f:
        f.write(b"glTF" + struct.pack("<II", 2, total))
        f.write(struct.pack("<I", len(text)) + b"JSON" + text)
        f.write(struct.pack("<I", len(body)) + b"BIN\x00" + bytes(body))


if __name__ == "__main__":
    main()
