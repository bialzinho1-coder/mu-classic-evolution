# -*- coding: utf-8 -*-
"""Folha de quadros: junta as fotos de fotos_heroi.gd (4 vistas por imagem) numa folha so, uma linha por vista.

    python folha.py <saida.jpg> <pasta> <nome da tomada> [--vistas=0,1,2] [--corte=LARGURA,ALTURA] [--cada=N]
                    [--titulo=texto] [--largura=PX] [--centro=X,Y]

As vistas sao os quadrantes da imagem (0 em cima a esquerda, 1 em cima a direita, 2 embaixo a esquerda, 3 embaixo a
direita), na ordem pedida ao fotografo. O corte e tirado do meio de cada quadrante.
"""
import glob
import os
import sys

from PIL import Image, ImageDraw, ImageFont


def font(size):
    for name in ("arial.ttf", "DejaVuSans.ttf"):
        try:
            return ImageFont.truetype(name, size)
        except OSError:
            pass
    return ImageFont.load_default()


def sheet(out, folder, take, views=(0, 1), crop=(260, 380), every=1, title=None, width=None, center=None, labels=None):
    files = sorted(glob.glob(os.path.join(folder, take + "_[0-9][0-9][0-9].png")))[::every]
    if not files:
        raise SystemExit("sem fotos de %s em %s" % (take, folder))
    first = Image.open(files[0])
    qw, qh = first.size[0] // 2, first.size[1] // 2
    cw, ch = min(crop[0], qw), min(crop[1], qh)
    head = 30 if title else 0
    W, H = cw * len(files), ch * len(views) + head
    im = Image.new("RGB", (W, H), (24, 26, 30))
    for c, f in enumerate(files):
        src = Image.open(f).convert("RGB")
        for r, v in enumerate(views):
            ox, oy = (v % 2) * qw, (v // 2) * qh
            cx, cy = (center[r] if center and center[r] else (qw // 2, qh // 2 + 15))
            x0 = min(max(ox + cx - cw // 2, ox), ox + qw - cw)
            y0 = min(max(oy + cy - ch // 2, oy), oy + qh - ch)
            im.paste(src.crop((x0, y0, x0 + cw, y0 + ch)), (c * cw, head + r * ch))
    d = ImageDraw.Draw(im)
    if title:
        d.text((8, 5), title, fill=(240, 230, 190), font=font(18))
    if labels:
        for c, lab in enumerate(labels[:len(files)]):
            d.text((c * cw + 6, head + 4), lab, fill=(255, 240, 160), font=font(14))
    if width and W > width:
        im = im.resize((width, int(H * width / W)), Image.LANCZOS)
    im.save(out, quality=88)
    return out


def main():
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    opts = {a.split("=")[0]: a.split("=", 1)[1] for a in sys.argv[1:] if a.startswith("--") and "=" in a}
    views = tuple(int(x) for x in opts.get("--vistas", "0,1").split(","))
    crop = tuple(int(x) for x in opts.get("--corte", "260,380").split(","))
    center = None
    if "--centro" in opts:
        c = [int(x) for x in opts["--centro"].split(",")]
        center = [(c[0], c[1])] * len(views)
    print(sheet(args[0], args[1], args[2], views, crop, int(opts.get("--cada", 1)), opts.get("--titulo"),
                int(opts["--largura"]) if "--largura" in opts else None, center))


if __name__ == "__main__":
    main()
