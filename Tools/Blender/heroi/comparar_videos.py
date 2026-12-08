# -*- coding: utf-8 -*-
"""Folha de comparacao: quadro do video de referencia do Diretor (so referencia visual, fica FORA do git) ao lado do
quadro do nosso jogo, uma linha por pose.

    python comparar_videos.py <saida.jpg> <titulo> "ref.jpg|corte_ref|nosso.jpg|corte_nosso|legenda[|perto.jpg|corte_perto[|legenda_3a]]" ...

corte = x0,y0,x1,y1 (pixels da imagem) ou "-" para a imagem inteira. Cada lado e reduzido para a mesma altura.
A terceira coluna (opcional) e o mesmo instante filmado de perto; a segunda e sempre a camera do jogo na distancia
normal, a mesma do video.
"""
import sys

from PIL import Image, ImageDraw

from folha import font

H = 420


def load(path, box):
    im = Image.open(path).convert("RGB")
    if box != "-":
        im = im.crop(tuple(int(v) for v in box.split(",")))
    return im.resize((max(1, int(im.width * H / im.height)), H))


def main():
    out, title, rows = sys.argv[1], sys.argv[2], sys.argv[3:]
    lines = []
    for r in rows:
        f = r.split("|")
        ref, rbox, ours, obox, label = f[:5]
        near = load(f[5], f[6]) if len(f) >= 7 else None
        lines.append((load(ref, rbox), load(ours, obox), label, near, f[7] if len(f) >= 8 else "nosso jogo (de perto)"))
    wl = max(a.width for a, _, _, _, _ in lines)
    wr = max(b.width for _, b, _, _, _ in lines)
    wn = max([n.width for _, _, _, n, _ in lines if n is not None] or [0])
    sheet = Image.new("RGB", (wl + wr + (wn + 10 if wn else 0) + 30, 40 + len(lines) * (H + 34)), (24, 26, 30))
    d = ImageDraw.Draw(sheet)
    d.text((10, 8), title, fill=(240, 230, 190), font=font(20))
    for i, (a, b, label, n, nlabel) in enumerate(lines):
        y = 40 + i * (H + 34)
        d.text((10, y), label, fill=(255, 240, 160), font=font(16))
        d.text((wl + 20, y), "nosso jogo (camera do jogo, distancia normal)", fill=(200, 220, 255), font=font(14))
        sheet.paste(a, (10, y + 24))
        sheet.paste(b, (wl + 20, y + 24))
        if n is not None:
            d.text((wl + wr + 30, y), nlabel, fill=(200, 220, 255), font=font(14))
            sheet.paste(n, (wl + wr + 30, y + 24))
    sheet.save(out, quality=88)
    print("feito:", out)


if __name__ == "__main__":
    main()
