# -*- coding: utf-8 -*-
"""Folha das fotos DENTRO DO JOGO (saída de C:/tmp/armas_teste/jogo_armas.gd): uma linha por arma com
parado de perto, golpe (alto e fim) e andando.
uso: python folha_jogo.py <pasta das fotos> <saida.jpg> <tabela_preparo.json> nome [nome ...]"""
import sys, os, json
from PIL import Image, ImageDraw, ImageFont

pasta, saida, tab = sys.argv[1:4]
nomes = sys.argv[4:]
T = {w["arquivo"]: w for w in json.load(open(tab, encoding="utf-8"))["armas"]}
f = ImageFont.truetype("arial.ttf", 20)
TOM = [("3_perto.jpg", (100, 80, 800, 780)), ("golpe_perto/0006.jpg", (100, 0, 800, 700)),
       ("golpe_perto/0014.jpg", (100, 80, 800, 780)), ("golpe_perto/0039.jpg", (100, 80, 800, 780)),
       ("andando/0040.jpg", (0, 0, 640, 480))]
ALT = 330
linhas = []
for n in nomes:
    ims = []
    for t, cx in TOM:
        p = os.path.join(pasta, n + "_" + t)
        if not os.path.exists(p):
            continue
        im = Image.open(p).convert("RGB").crop(cx)
        ims.append(im.resize((int(im.width * ALT / im.height), ALT)))
    l = Image.new("RGB", (sum(i.width + 4 for i in ims), ALT + 28), (15, 15, 18))
    x = 0
    for i in ims:
        l.paste(i, (x, 28)); x += i.width + 4
    w = T.get(n, {})
    ImageDraw.Draw(l).text((6, 3), "%s  %s  %s  (%s, %s m)" % (n, w.get("codigo", ""), w.get("arma", ""), "2 mãos" if w.get("maos") == 2 else "1 mão", w.get("comprimento_m", "")), fill=(255, 220, 120), font=f)
    linhas.append(l)
W = max(l.width for l in linhas)
o = Image.new("RGB", (W, sum(l.height + 4 for l in linhas)), (0, 0, 0))
y = 0
for l in linhas:
    o.paste(l, (0, y)); y += l.height + 4
o.save(saida, quality=86)
print(saida, o.size)
