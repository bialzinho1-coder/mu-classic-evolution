# -*- coding: utf-8 -*-
"""Estica um trecho de uma peça até ela encostar no vizinho (decisão #162).

    python Tools/Lorencia/esticar_glb.py <peça.glb> --x0 3.26 --z0 2.15 --ate 4.512 [--rampa 0.3] [--conferir]

Para quando a ponta de uma cerca ou mureta para antes da parede em que devia encostar. Mexe só nos pontos do
modelo com x >= x0 e z > z0 (metros, no espaço da peça: x leste, z sul): a distância de cada um até z0 é
multiplicada pelo fator que leva a ponta do trecho até "ate". O que fica em z0 não sai do lugar, então o trecho
continua emendado no resto da peça. Entre x0 - rampa e x0 o efeito cresce de zero até inteiro, para o piso não
rasgar na fronteira.

Não cria malha: os triângulos, as imagens e os materiais continuam os mesmos, só a posição dos pontos muda.
Grava o que fez em asset.extras do arquivo e se recusa a esticar duas vezes a mesma peça.
Com --conferir só mostra o que faria.
"""
import argparse, json, struct, sys
import numpy as np

MARK = "lorencia_esticado"


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    ap = argparse.ArgumentParser()
    ap.add_argument("glb")
    ap.add_argument("--x0", type=float, required=True, help="o trecho é o que fica a leste deste x (m)")
    ap.add_argument("--z0", type=float, required=True, help="daqui para o sul o trecho estica; este z não se move (m)")
    ap.add_argument("--ate", type=float, required=True, help="z em que a ponta do trecho passa a ficar (m)")
    ap.add_argument("--rampa", type=float, default=0.3, help="largura da faixa de transição a oeste de x0 (m)")
    ap.add_argument("--conferir", action="store_true")
    a = ap.parse_args()

    raw = open(a.glb, "rb").read()
    assert raw[:4] == b"glTF", a.glb
    jlen = struct.unpack("<I", raw[12:16])[0]
    doc = json.loads(raw[20:20 + jlen])
    blen = struct.unpack("<I", raw[20 + jlen:24 + jlen])[0]
    blob = bytearray(raw[28 + jlen:28 + jlen + blen])
    done = doc["asset"].get("extras", {}).get(MARK)
    if done:
        print("Esta peça já foi esticada (%s). Para refazer, recupere o arquivo anterior." % json.dumps(done))
        sys.exit(1)

    views = []
    for mesh in doc["meshes"]:
        for prim in mesh["primitives"]:
            acc = doc["accessors"][prim["attributes"]["POSITION"]]
            view = doc["bufferViews"][acc["bufferView"]]
            assert acc["componentType"] == 5126 and view.get("byteStride", 12) == 12, "posições em formato inesperado"
            off = view.get("byteOffset", 0) + acc.get("byteOffset", 0)
            views.append((acc, off, np.frombuffer(bytes(blob[off:off + acc["count"] * 12]), "<f4").reshape(-1, 3).copy()))

    def weight(pos):
        w = np.clip((pos[:, 0] - (a.x0 - a.rampa)) / max(a.rampa, 1e-6), 0.0, 1.0)
        return np.where(pos[:, 2] > a.z0, w, 0.0)

    tip = max([float(pos[weight(pos) >= 1.0][:, 2].max()) for _, _, pos in views if (weight(pos) >= 1.0).any()], default=None)
    if tip is None:
        print("Nenhum ponto no trecho pedido.")
        sys.exit(1)
    factor = (a.ate - a.z0) / (tip - a.z0)
    moved = 0
    for acc, off, pos in views:
        w = weight(pos)
        pos[:, 2] += w * (factor - 1.0) * (pos[:, 2] - a.z0)
        moved += int((w > 0).sum())
        if not a.conferir:
            blob[off:off + acc["count"] * 12] = pos.astype("<f4").tobytes()
            acc["min"] = [float(v) for v in pos.min(0)]
            acc["max"] = [float(v) for v in pos.max(0)]
    print("trecho: ponta em z %.3f m -> %.3f m (fator %.3f), %d pontos movidos" % (tip, a.ate, factor, moved))
    if a.conferir:
        return
    doc["asset"].setdefault("extras", {})[MARK] = {"x0": a.x0, "z0": a.z0, "ate": a.ate, "rampa": a.rampa, "fator": round(factor, 4)}
    text = json.dumps(doc, separators=(",", ":"), ensure_ascii=True).encode("ascii")
    text += b" " * (-len(text) % 4)
    body = struct.pack("<I4s", len(text), b"JSON") + text + struct.pack("<I4s", len(blob), b"BIN\x00") + bytes(blob)
    open(a.glb, "wb").write(struct.pack("<4sII", b"glTF", 2, 12 + len(body)) + body)
    print("gravado:", a.glb)


main()
