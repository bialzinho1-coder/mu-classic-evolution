# -*- coding: utf-8 -*-
"""Ajuste de cor das armas do Tripo: põe baseColorFactor = [k, k, k, 1] em todos os materiais de um .glb, no lugar.

    python escurecer_glb.py <arquivo.glb> <k> [saida.glb]

Por quê: a textura do Tripo traz a luz pintada e o material vem fosco e não metálico (metallic 0, roughness 0,9), então a
arma sai bem mais clara que a armadura escura do herói (medido: luminância média da textura das 33 armas 0,20; corpo DK2
0,075 e bronze 0,059). O fator multiplica a cor da textura no Godot, igual em toda a arma.
É reversível e absoluto: o valor gravado SUBSTITUI o anterior (k = 1 volta ao original; rodar duas vezes com 0,6 dá 0,6,
não 0,36). Não mexe na textura nem na malha.
"""
import json, struct, sys


def main():
    src = sys.argv[1]; k = float(sys.argv[2]); dst = sys.argv[3] if len(sys.argv) > 3 else src
    raw = open(src, "rb").read()
    assert raw[:4] == b"glTF"
    jl = struct.unpack("<I", raw[12:16])[0]
    doc = json.loads(raw[20:20 + jl])
    resto = raw[20 + jl:]
    for m in doc.get("materials", []):
        pbr = m.setdefault("pbrMetallicRoughness", {})
        if k == 1.0:
            pbr.pop("baseColorFactor", None)
        else:
            pbr["baseColorFactor"] = [k, k, k, 1.0]
    j = json.dumps(doc, separators=(",", ":")).encode("utf-8")
    j += b" " * ((4 - len(j) % 4) % 4)
    total = 12 + 8 + len(j) + len(resto)
    out = raw[:4] + struct.pack("<I", 2) + struct.pack("<I", total) + struct.pack("<I", len(j)) + b"JSON" + j + resto
    open(dst, "wb").write(out)
    print(dst, "baseColorFactor", k)


if __name__ == "__main__":
    main()
