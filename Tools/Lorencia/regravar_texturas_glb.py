# -*- coding: utf-8 -*-
"""Regrava as texturas JPEG de um GLB com o Pillow, sem mexer na malha.

    python Tools/Lorencia/regravar_texturas_glb.py <arquivo.glb> [qualidade]

Por quê: o JPEG que o Blender 5.3 grava ao exportar não abre no Godot 4.7 ("Couldn't load image ... image/jpeg"),
e a peça aparece branca. O mesmo JPEG regravado pelo Pillow abre. O arquivo é regravado no lugar.
"""
import io, json, struct, sys
from PIL import Image


def main():
    path = sys.argv[1]
    quality = int(sys.argv[2]) if len(sys.argv) > 2 else 92
    raw = open(path, "rb").read()
    assert raw[:4] == b"glTF", "não é um GLB"
    jlen = struct.unpack("<I", raw[12:16])[0]
    doc = json.loads(raw[20:20 + jlen])
    blen = struct.unpack("<I", raw[20 + jlen:24 + jlen])[0]
    blob = raw[28 + jlen:28 + jlen + blen]

    views = doc["bufferViews"]
    chunks = [blob[v.get("byteOffset", 0):v.get("byteOffset", 0) + v["byteLength"]] for v in views]
    changed = 0
    for img in doc.get("images", []):
        if img.get("mimeType") != "image/jpeg":
            continue
        i = img["bufferView"]
        out = io.BytesIO()
        Image.open(io.BytesIO(chunks[i])).convert("RGB").save(out, "JPEG", quality=quality, subsampling=0)
        chunks[i] = out.getvalue()
        changed += 1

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
    print("%s: %d texturas regravadas, %d bytes" % (path, changed, total))


main()
