# -*- coding: utf-8 -*-
"""Leva a pintura do baú para perto da imagem aprovada: madeira quase preta e latão envelhecido, sem brilho de ouro.

    python Tools/Lorencia/envelhecer_bau_glb.py <entrada.glb> <saida.glb>

Decisão #165 (parecer do crítico, M-3): o baú saiu do gerador com tábua marrom e ouro amarelo brilhante; a imagem do
Diretor tem madeira escura e ferragem de latão claro e fosco. Só as texturas mudam; a malha fica igual. Rodar sempre a
partir do arquivo que saiu do gerador (o ajuste não é para ser aplicado duas vezes).
"""
import io, json, struct, sys
import numpy as np
from PIL import Image


def load(path):
    raw = open(path, "rb").read()
    n = struct.unpack("<I", raw[12:16])[0]
    doc = json.loads(raw[20:20 + n])
    start = 20 + n
    m = struct.unpack("<I", raw[start:start + 4])[0]
    blob = raw[start + 8:start + 8 + m]
    parts = [blob[v.get("byteOffset", 0):v.get("byteOffset", 0) + v["byteLength"]] for v in doc["bufferViews"]]
    return doc, parts


def save(path, doc, parts):
    body = bytearray()
    for v, part in zip(doc["bufferViews"], parts):
        body += b"\0" * (-len(body) % 4)
        v["byteOffset"], v["byteLength"] = len(body), len(part)
        body += part
    body += b"\0" * (-len(body) % 4)
    doc["buffers"][0]["byteLength"] = len(body)
    head = json.dumps(doc, ensure_ascii=False, separators=(",", ":")).encode("utf-8")
    head += b" " * (-len(head) % 4)
    with open(path, "wb") as f:
        f.write(struct.pack("<4sII", b"glTF", 2, 28 + len(head) + len(body)))
        f.write(struct.pack("<I4s", len(head), b"JSON")); f.write(head)
        f.write(struct.pack("<I4s", len(body), b"BIN\0")); f.write(body)


def encode(picture, mime):
    out = io.BytesIO()
    if mime == "image/jpeg":
        picture.convert("RGB").save(out, "JPEG", quality=92)
    else:
        picture.save(out, "PNG")
    return out.getvalue()


def main(src, dst):
    doc, parts = load(src)
    colour, orm = set(), set()
    for mat in doc.get("materials", []):
        pbr = mat.get("pbrMetallicRoughness", {})
        if "baseColorTexture" in pbr:
            colour.add(doc["textures"][pbr["baseColorTexture"]["index"]]["source"])
        if "metallicRoughnessTexture" in pbr:
            orm.add(doc["textures"][pbr["metallicRoughnessTexture"]["index"]]["source"])
    metal_mask = None
    for i in colour:
        image = doc["images"][i]
        picture = Image.open(io.BytesIO(parts[image["bufferView"]])).convert("RGB")
        rgb = np.asarray(picture, dtype=np.float32) / 255.0
        hi, lo = rgb.max(axis=2), rgb.min(axis=2)
        sat = np.where(hi > 1e-4, (hi - lo) / np.maximum(hi, 1e-4), 0.0)
        # Ferragem: amarelo forte e claro (vermelho >= verde > azul, saturado). O resto é madeira e sombra.
        yellow = np.clip((rgb[..., 0] - rgb[..., 2]) * 3.0, 0, 1) * np.clip((rgb[..., 1] - rgb[..., 2]) * 5.0, 0, 1)
        metal = np.clip((sat - 0.42) / 0.2, 0, 1) * np.clip((hi - 0.32) / 0.2, 0, 1) * np.clip(yellow * 2.0, 0, 1)
        metal = metal[..., None]
        luma = (rgb * np.array([0.299, 0.587, 0.114])).sum(axis=2, keepdims=True)
        brass = (luma * 0.62 + rgb * 0.38) * np.array([0.98, 0.93, 0.78]) * 0.92   # latão claro e fosco
        wood = (luma * 0.45 + rgb * 0.55) * np.array([0.44, 0.40, 0.38])           # madeira quase preta
        out = np.clip(metal * brass + (1 - metal) * wood, 0, 1)
        parts[image["bufferView"]] = encode(Image.fromarray((out * 255 + 0.5).astype(np.uint8)), image.get("mimeType", "image/png"))
        metal_mask = metal[..., 0]
    for i in orm:
        image = doc["images"][i]
        picture = Image.open(io.BytesIO(parts[image["bufferView"]])).convert("RGB")
        data = np.asarray(picture, dtype=np.float32).copy()
        data[..., 1] = np.maximum(data[..., 1], 150.0)   # aspereza: nada espelhado
        data[..., 2] = data[..., 2] * 0.55               # metal: menos reflexo do céu
        parts[image["bufferView"]] = encode(Image.fromarray(np.clip(data, 0, 255).astype(np.uint8)), image.get("mimeType", "image/png"))
    save(dst, doc, parts)
    print("envelhecer: %s -> %s (%d textura(s) de cor, %d de metal%s)" % (
        src, dst, len(colour), len(orm), "" if metal_mask is None else "; ferragem em %.0f%% da pintura" % (metal_mask.mean() * 100)))


if __name__ == "__main__":
    if len(sys.argv) != 3:
        sys.exit(__doc__)
    main(sys.argv[1], sys.argv[2])
