# -*- coding: utf-8 -*-
"""Prova de que <depois.glb> e <antes.glb> mais animacoes no fim, e nada mais.

    python so_acrescentou.py <antes.glb> <depois.glb>

Confere: todas as chaves do JSON fora animations/accessors/bufferViews/buffers identicas (nos, malhas, peles,
materiais, imagens, texturas...); os accessors e bufferViews antigos identicos e na mesma posicao; o buffer antigo
identico byte a byte no comeco do novo; as animacoes antigas identicas, na mesma ordem; e diz o que foi acrescentado.
Depois disso, pesos, malhas (o rosto inclusive), esqueleto e clipes antigos sao os mesmos bytes.
"""
import hashlib
import sys

sys.path.insert(0, "C:/MUClassicEvolution/Tools/Blender/heroi")
from glb import Glb                                            # noqa: E402


def main():
    a, b = Glb(sys.argv[1]), Glb(sys.argv[2])
    ok = True
    for k in sorted(set(a.doc) | set(b.doc)):
        if k in ("animations", "accessors", "bufferViews", "buffers"):
            continue
        same = a.doc.get(k) == b.doc.get(k)
        ok &= same
        print("%-12s %s" % (k, "igual" if same else "DIFERENTE"))
    for k in ("accessors", "bufferViews", "animations"):
        n = len(a.doc.get(k, []))
        same = a.doc.get(k, [])[:n] == b.doc.get(k, [])[:n]
        ok &= same
        print("%-12s %d antigos %s; %d acrescentados" % (k, n, "iguais" if same else "DIFERENTES", len(b.doc.get(k, [])) - n))
    n = len(a.bin)
    same = b.bin[:n] == a.bin
    ok &= same
    print("buffer       %d bytes antigos %s (md5 %s); %d bytes acrescentados" % (
        n, "iguais byte a byte" if same else "DIFERENTES", hashlib.md5(a.bin).hexdigest(), len(b.bin) - n))
    print("animacoes novas:", ", ".join(x["name"] for x in b.doc["animations"][len(a.doc.get("animations", [])):]))
    print("VEREDITO:", "so acrescentou" if ok else "MUDOU ALGO ANTIGO")
    sys.exit(0 if ok else 1)


if __name__ == "__main__":
    main()
