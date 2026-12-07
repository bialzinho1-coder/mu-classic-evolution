# -*- coding: utf-8 -*-
"""Folha do punho de perto, ANTES e DEPOIS, para conferir onde a mão pega (sem Blender).
Para cada arma: frente e lado da versão antiga e da nova, recortadas 0,30 m abaixo e acima do meio da mão, todas na mesma
escala. Linha vermelha = meio da mão; amarelas = 5 cm acima e abaixo (a largura de uma mão fechada).
uso: python folha_pegada.py <pasta antes> <pasta depois> <tabela_preparo.json> <saida.jpg> nome [nome ...]
"""
import json, os, sys
import numpy as np
from PIL import Image, ImageDraw
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from folha_prontas import ler_glb, desenhar, fonte, UN, MAO_Y

PXM = 900
MEIA = 0.30


def painel(glb, titulo):
    V, UV, F, tex, fator = ler_glb(glb)
    zb, za = MAO_Y - MEIA, MAO_Y + MEIA
    fr = desenhar(V, UV, F, tex, fator, "frente", PXM, 0.42, zb, za, 0.45)
    la = desenhar(V, UV, F, tex, fator, "lado", PXM, 0.16, zb, za, 0.45)
    c = Image.new("RGB", (fr.width + la.width + 6, fr.height + 34), (24, 24, 26))
    c.paste(fr, (0, 34)); c.paste(la, (fr.width + 6, 34))
    d = ImageDraw.Draw(c)
    for dy, cor in ((0, (235, 30, 30)), (0.05, (255, 205, 0)), (-0.05, (255, 205, 0))):
        y = 34 + (za - (MAO_Y + dy)) * PXM
        d.line([(0, y), (c.width, y)], fill=cor, width=2)
    d.text((6, 6), titulo, fill=(255, 220, 120), font=fonte(20))
    return c


def main():
    antes, depois, tab, saida = sys.argv[1:5]
    T = {w["arquivo"]: w for w in json.load(open(tab, encoding="utf-8"))["armas"]}
    linhas = []
    for nm in sys.argv[5:]:
        a = painel(os.path.join(antes, nm + ".glb"), "%s %s - ANTES" % (nm, T[nm]["arma"]))
        b = painel(os.path.join(depois, nm + ".glb"), "DEPOIS (pegada %s)" % T[nm]["pegada"])
        l = Image.new("RGB", (a.width + b.width + 30, a.height), (10, 10, 12))
        l.paste(a, (0, 0)); l.paste(b, (a.width + 30, 0))
        linhas.append(l)
    W = max(l.width for l in linhas); H = sum(l.height + 12 for l in linhas) + 40
    f = Image.new("RGB", (W, H), (10, 10, 12))
    ImageDraw.Draw(f).text((8, 8), "Punho de perto: vermelho = meio da mão; amarelo = 5 cm acima e abaixo. Frente | lado.",
                           fill=(230, 230, 230), font=fonte(22))
    y = 40
    for l in linhas:
        f.paste(l, (0, y)); y += l.height + 12
    f.save(saida, quality=90)
    print(saida, f.size)


if __name__ == "__main__":
    main()
