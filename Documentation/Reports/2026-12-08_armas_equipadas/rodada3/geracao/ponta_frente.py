# -*- coding: utf-8 -*-
"""Ponta da arma por quadro (frente, altura, velocidade) num clipe, com a arma presa como o jogo prende.
    python ponta_frente.py <heroi.glb> <pegadas.json> <clipe> [pegada=duas_maos_direita] [arma=lote3_12]"""
import json, sys
import numpy as np
sys.path.insert(0, "C:/MUClassicEvolution/Tools/Blender/heroi")
import medir_armas as ma
hero = ma.Armed(sys.argv[1], json.load(open(sys.argv[2], encoding="utf-8")))
clip = sys.argv[3]
key = sys.argv[4] if len(sys.argv) > 4 else "duas_maos_direita"
wpn = ma.Weapon(ma.PRONTAS + (sys.argv[5] if len(sys.argv) > 5 else "lote3_12") + ".glb")
prev = None
rows = []
for t, length, W in ma.frames(hero, clip):
    M = hero.weapon_frame(W, key)
    b = hero.blade(W, M, wpn)
    v = 0.0 if prev is None else float(np.linalg.norm(b["ponta"] - prev)) * ma.CM * 30 / 100
    prev = b["ponta"]
    rows.append((t, t / length, b["ponta_frente_cm"], b["ponta_y_cm"], b["lamina"], v))
    print("t %.3f  frac %.3f  frente %6.1f cm  altura %6.1f cm  lamina %6.1f  vel %5.2f m/s" % rows[-1])
k = int(np.argmax([r[2] for r in rows[: int(len(rows) * 0.6)]]))
kv = int(np.argmax([r[5] for r in rows]))
print("ponta mais a frente: t %.3f (frac %.3f); mais rapida: t %.3f (frac %.3f)" % (rows[k][0], rows[k][1], rows[kv][0], rows[kv][1]))
