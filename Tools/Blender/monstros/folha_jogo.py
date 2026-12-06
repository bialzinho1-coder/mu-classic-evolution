"""Monta folhas com as fotos tiradas dentro do jogo por fotos_monstros.gd (rodada 167).

  python folha_jogo.py clipes <pasta> <prefixo> <saida.jpg> <x0,y0,x1,y1> [escala] [titulo]
      uma linha por clipe (Idle, Walk, Attack, Death) com os quadros <prefixo>_<Clipe>_<n>_<ms>.jpg, recortados
  python folha_jogo.py fila <saida.jpg> <x0,y0,x1,y1> <escala> <titulo> <foto>[=legenda] ...
      uma fila (quebra a cada 4 ou 6) com as fotos dadas, recortadas
  O recorte "c:LxA" centra no meio da tela (ou em "c:LxA@x,y").
"""
import glob
import os
import re
import sys

from PIL import Image, ImageDraw, ImageFont

CLIPS = ["Idle", "Walk", "Attack", "Death"]


def font(size):
    for name in ("arialbd.ttf", "arial.ttf", "DejaVuSans-Bold.ttf"):
        try:
            return ImageFont.truetype(name, size)
        except OSError:
            pass
    return ImageFont.load_default()


def box_of(text, size=(1600, 900)):
    if text.startswith("c:"):
        dims, _, at = text[2:].partition("@")
        w, h = (int(v) for v in dims.split("x"))
        cx, cy = (int(v) for v in at.split(",")) if at else (size[0] // 2, size[1] // 2)
        return (cx - w // 2, cy - h // 2, cx + w // 2, cy + h // 2)
    return tuple(int(v) for v in text.split(","))


def cell(path, box, scale, caption):
    im = Image.open(path).convert("RGB").crop(box)
    im = im.resize((int(im.width * scale), int(im.height * scale)), Image.LANCZOS)
    d = ImageDraw.Draw(im)
    f = font(max(13, int(18 * min(1.0, scale * 1.6))))
    w = d.textlength(caption, font=f)
    d.rectangle((0, 0, w + 10, f.size + 8), fill=(0, 0, 0))
    d.text((5, 3), caption, fill=(255, 235, 150), font=f)
    return im


def sheet(rows, out, title):
    """rows: lista de listas de imagens."""
    gap = 4
    head = 34 if title else 0
    width = max(sum(im.width + gap for im in row) for row in rows) + gap
    height = head + sum(max(im.height for im in row) + gap for row in rows) + gap
    page = Image.new("RGB", (width, height), (24, 24, 28))
    d = ImageDraw.Draw(page)
    if title:
        d.text((8, 6), title, fill=(255, 255, 255), font=font(20))
    y = head + gap
    for row in rows:
        x = gap
        for im in row:
            page.paste(im, (x, y))
            x += im.width + gap
        y += max(im.height for im in row) + gap
    page.save(out, quality=90)
    print("folha:", out, page.size)


def main():
    mode = sys.argv[1]
    if mode == "clipes":
        folder, prefix, out, box = sys.argv[2:6]
        scale = float(sys.argv[6]) if len(sys.argv) > 6 else 0.5
        title = sys.argv[7] if len(sys.argv) > 7 else ""
        rows = []
        for clip in CLIPS:
            files = sorted(glob.glob(os.path.join(folder, "%s_%s_*.jpg" % (prefix, clip))),
                           key=lambda p: int(re.search(r"_(\d+)_(\d+)\.jpg$", p).group(1)))
            if not files:
                continue
            row = []
            for p in files:
                ms = int(re.search(r"_(\d+)\.jpg$", p).group(1))
                row.append(cell(p, box_of(box), scale, "%s %.2f s" % (clip, ms / 1000.0)))
            rows.append(row)
        sheet(rows, out, title)
    elif mode == "fila":
        out, box, scale, title = sys.argv[2], sys.argv[3], float(sys.argv[4]), sys.argv[5]
        per_row = 6
        items = sys.argv[6:]
        if items and items[0].startswith("por_linha="):
            per_row = int(items[0].split("=")[1])
            items = items[1:]
        cells = []
        for item in items:
            path, _, caption = item.partition("=")
            b = box
            if "|" in path:                       # foto|recorte próprio
                path, b = path.split("|")
            cells.append(cell(path, box_of(b), scale, caption or os.path.splitext(os.path.basename(path))[0]))
        sheet([cells[i:i + per_row] for i in range(0, len(cells), per_row)], out, title)


if __name__ == "__main__":
    main()
