"""Monta o ícone de habilidade (decisão #88): fundo com brilho na cor da classe, o render do Blender por cima
e um brilho suave (bloom) em volta das partes que emitem luz. Uso: icon_compose.py raw.png CLASSE saida.png"""
import random
import sys

from PIL import Image, ImageChops, ImageDraw, ImageFilter

TINT = {
    "DK": (150, 32, 24), "DW": (62, 44, 160), "FE": (36, 120, 44),
    "MG": (20, 112, 120), "DL": (110, 36, 140),
}
SIZE = 256
FINAL = 96


def background(cls):
    tint = TINT[cls]
    bg = Image.new("RGB", (SIZE, SIZE))
    px = bg.load()
    rnd = random.Random(hash(cls) & 0xFFFF)
    c = SIZE / 2
    for y in range(SIZE):
        for x in range(SIZE):
            d = (((x - c) ** 2 + (y - c * 0.92) ** 2) ** 0.5) / (SIZE * 0.72)
            k = max(0.0, 1 - d) ** 1.7
            n = rnd.uniform(-6, 6)
            px[x, y] = tuple(int(min(255, max(0, 8 + t * k * 0.85 + n))) for t in tint)
    return bg


def compose(raw_path, cls, out_path):
    raw = Image.open(raw_path).convert("RGBA").resize((SIZE, SIZE), Image.LANCZOS)
    bg = background(cls).convert("RGBA")

    # Bloom: as partes claras do render, borradas, somadas ao fundo.
    rgb = raw.convert("RGB")
    alpha = raw.split()[3]
    lit = ImageChops.multiply(rgb, Image.merge("RGB", (alpha, alpha, alpha)))
    bright = lit.point(lambda v: max(0, v - 60) * 1.6)
    bloom = bright.filter(ImageFilter.GaussianBlur(12))
    bloom2 = bright.filter(ImageFilter.GaussianBlur(4))
    base = ImageChops.add(bg.convert("RGB"), bloom)
    base = ImageChops.add(base, bloom2.point(lambda v: v * 0.6))
    out = Image.alpha_composite(base.convert("RGBA"), raw)

    # Vinheta e borda escura fininha (a barra desenha a moldura colorida por cima).
    vign = Image.new("L", (SIZE, SIZE), 0)
    d = ImageDraw.Draw(vign)
    for i in range(18):
        d.rectangle([i, i, SIZE - 1 - i, SIZE - 1 - i], outline=int(150 * (1 - i / 18) ** 2))
    dark = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 255))
    out = Image.composite(dark, out, vign)
    out.convert("RGB").resize((FINAL, FINAL), Image.LANCZOS).save(out_path)


if __name__ == "__main__":
    compose(sys.argv[1], sys.argv[2], sys.argv[3])
