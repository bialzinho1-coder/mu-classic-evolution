# -*- coding: utf-8 -*-
"""Folhas "antes x depois" da rodada 168, das fotos de fotos_heroi.gd (mesmas vistas nos dois lados).

    python antes_depois.py <fotos de antes> <fotos de depois> <maos de antes> <maos de depois> <pasta de saida>

As fotos de corpo usam as vistas frente, perfil, tras34, tras34_esq (nessa ordem); as de mao usam mao, mao2, mao3, mao4.
Cada folha de corpo mostra o mesmo clipe de perfil, de frente e de tres quartos de tras pelos dois lados (e a vista de
tras que mostra se o braco abre demais ou vai para tras das costas).
"""
import glob
import os
import sys

from PIL import Image, ImageDraw

from folha import font


def cells(folder, take, view, crop, center):
    out = []
    for f in sorted(glob.glob(os.path.join(folder, take + "_[0-9][0-9][0-9].png"))):
        src = Image.open(f).convert("RGB")
        qw, qh = src.width // 2, src.height // 2
        ox, oy = (view % 2) * qw, (view // 2) * qh
        x0 = min(max(ox + center[0] - crop[0] // 2, ox), ox + qw - crop[0])
        y0 = min(max(oy + center[1] - crop[1] // 2, oy), oy + qh - crop[1])
        out.append(src.crop((x0, y0, x0 + crop[0], y0 + crop[1])))
    return out


def compare(out, title, rows, crop):
    """rows: [(rotulo, [imagens])]"""
    cols = max(len(r[1]) for r in rows)
    W, H = crop[0] * cols, (crop[1] + 22) * len(rows) + 30
    im = Image.new("RGB", (W, H), (24, 26, 30))
    d = ImageDraw.Draw(im)
    d.text((8, 5), title, fill=(240, 230, 190), font=font(18))
    for r, (label, imgs) in enumerate(rows):
        y = 30 + r * (crop[1] + 22)
        d.text((8, y + 2), label, fill=(255, 200, 120) if label.startswith("ANTES") else (150, 230, 150), font=font(15))
        for c, cell in enumerate(imgs):
            im.paste(cell, (c * crop[0], y + 22))
    im.save(out, quality=88)
    print(out)


def main():
    before, after, hand_b, hand_a, dst = sys.argv[1:6]
    os.makedirs(dst, exist_ok=True)
    body, mid = (210, 370), (400, 235)
    names = {"Idle": "Parado", "Walk": "Andar (8 fases do ciclo)", "Run": "Correr (8 fases do ciclo)", "Attack": "Ataque (a cada 0,1 s)",
             "Attack2": "Segundo ataque (a cada 0,1 s)", "SkillSlash": "Corte de reves (a cada 0,1 s)",
             "SkillDown": "Golpe de cima para baixo (a cada 0,1 s)", "SkillThrust": "Estocada (a cada 0,1 s)",
             "SkillUp": "Corte de baixo para cima (a cada 0,125 s)", "SkillSpin": "Giro (a cada 0,115 s)", "Buff": "Erguer a arma (a cada 0,115 s)",
             "Hit": "Levando golpe", "Death": "Morte"}
    for take, name in names.items():
        crop = (420, 300) if take == "Death" else body
        ctr = (330, 270) if take == "Death" else mid
        rows = []
        if not glob.glob(os.path.join(before, take + "_[0-9][0-9][0-9].png")) or not glob.glob(os.path.join(after, take + "_[0-9][0-9][0-9].png")):
            continue
        for view, vname in ((1, "perfil"), (0, "frente"), (2, "tres quartos de tras, lado da arma"), (3, "tres quartos de tras, outro lado")):
            if take == "Death" and view == 3:
                continue
            rows.append(("ANTES - %s" % vname, cells(before, take, view, crop, ctr)))
            rows.append(("DEPOIS - %s" % vname, cells(after, take, view, crop, ctr)))
        compare(os.path.join(dst, "antes_depois_%s.jpg" % take.lower()), name + "  (foto de estudio, mesma camera)", rows, crop)
    for take, name in (("Idle", "parado"), ("Attack", "no ataque"), ("Run", "correndo")):
        if not glob.glob(os.path.join(hand_b, take + "_[0-9][0-9][0-9].png")) or not glob.glob(os.path.join(hand_a, take + "_[0-9][0-9][0-9].png")):
            continue
        rows = [("ANTES - mao e arma, 4 lados", [c for v in range(4) for c in cells(hand_b, take, v, (520, 400), (400, 225))[:1]]),
                ("DEPOIS - mao e arma, 4 lados", [c for v in range(4) for c in cells(hand_a, take, v, (520, 400), (400, 225))[:1]])]
        compare(os.path.join(dst, "antes_depois_mao_%s.jpg" % take.lower()), "Pegada da arma, %s  (de perto)" % name, rows, (520, 400))


if __name__ == "__main__":
    main()
