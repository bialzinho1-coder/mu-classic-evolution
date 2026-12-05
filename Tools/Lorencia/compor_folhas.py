# -*- coding: utf-8 -*-
"""Monta as imagens de galho com folhas que vão nas placas da copa das árvores (decisão #150).

    python Tools/Lorencia/compor_folhas.py <pasta de saída>

Lê as imagens de folha de Tools/Lorencia/folhas_cc0/ (Poly Haven, licença CC0; ver ORIGEM.md nessa pasta) e grava:
  - lor_folhas_larga.png     quatro tufos de folha larga, em grade 2 x 2 (cada um 512 x 512);
  - lor_folhas_pinheiro.png  dois galhos de pinheiro lado a lado (cada um 512 x 1024, o pé do galho embaixo).
As duas saem com transparência. Quem usa é Tools/Lorencia/folhagem_glb.py, que conhece essa divisão.
O resultado é sempre o mesmo: a sorte tem semente fixa.
"""
import math, os, random, sys
from PIL import Image, ImageDraw, ImageEnhance

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, "folhas_cc0")


def sprites(diff_name, alpha_name, box, min_area):
    """Recorta cada folha (ou raminho) da folha de origem: as manchas ligadas da máscara, dentro de box."""
    diff = Image.open(os.path.join(SRC, diff_name)).convert("RGB")
    alpha = Image.open(os.path.join(SRC, alpha_name))
    if alpha.mode.startswith("I"):          # máscara de 16 bits
        alpha = alpha.point(lambda v: v / 256.0).convert("L")
    else:
        alpha = alpha.convert("L")
    w, h = alpha.size
    a = alpha.load()
    seen = bytearray(w * h)
    out = []
    x0, y0, x1, y1 = box
    for sy in range(y0, y1, 3):
        for sx in range(x0, x1, 3):
            if seen[sy * w + sx] or a[sx, sy] < 128:
                continue
            stack = [(sx, sy)]
            seen[sy * w + sx] = 1
            xs, ys, n = [sx, sx], [sy, sy], 0
            while stack:
                x, y = stack.pop()
                n += 1
                xs[0], xs[1] = min(xs[0], x), max(xs[1], x)
                ys[0], ys[1] = min(ys[0], y), max(ys[1], y)
                for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                    if 0 <= nx < w and 0 <= ny < h and not seen[ny * w + nx] and a[nx, ny] >= 128:
                        seen[ny * w + nx] = 1
                        stack.append((nx, ny))
            inside = xs[0] >= x0 and xs[1] < x1 and ys[0] >= y0 and ys[1] < y1
            if n >= min_area and inside:
                crop = (xs[0] - 2, ys[0] - 2, xs[1] + 3, ys[1] + 3)
                piece = diff.crop(crop).convert("RGBA")
                piece.putalpha(alpha.crop(crop))
                out.append(piece)
    return out


def stamp(canvas, sprite, at, angle, length, bright, tint=(1.0, 1.0, 1.0)):
    """Cola a peça com o pé (meio da borda de baixo) em `at`, apontando para `angle` (0 = para cima, horário)."""
    scale = length / sprite.height
    piece = sprite.resize((max(2, int(sprite.width * scale)), max(2, int(sprite.height * scale))), Image.LANCZOS)
    r, g, b, a = piece.split()
    r = r.point(lambda v: min(255, v * bright * tint[0]))
    g = g.point(lambda v: min(255, v * bright * tint[1]))
    b = b.point(lambda v: min(255, v * bright * tint[2]))
    piece = Image.merge("RGBA", (r, g, b, a))
    # gira em torno do pé: põe a peça num quadro em que o pé é o centro
    side = int(2 * math.hypot(piece.width / 2.0, piece.height)) + 4
    frame = Image.new("RGBA", (side, side), (0, 0, 0, 0))
    frame.paste(piece, (side // 2 - piece.width // 2, side // 2 - piece.height))
    frame = frame.rotate(-angle, resample=Image.BICUBIC)
    canvas.alpha_composite(frame, (int(at[0] - side // 2), int(at[1] - side // 2)))


def pad_color(img):
    """Pinta de verde médio o que é transparente: sem isso a borda das folhas escurece de longe."""
    small = img.resize((64, 64), Image.BOX)
    tot, n = [0, 0, 0], 0
    for r, g, b, a in small.get_flattened_data() if hasattr(small, 'get_flattened_data') else small.getdata():
        if a > 40:
            tot[0] += r
            tot[1] += g
            tot[2] += b
            n += 1
    mean = tuple(int(c / max(1, n)) for c in tot)
    base = Image.new("RGBA", img.size, mean + (0,))
    r, g, b, a = img.split()
    solid = Image.merge("RGB", (r, g, b))
    base.paste(solid, (0, 0), a.point(lambda v: 255 if v > 8 else 0))
    base.putalpha(a)
    return base


def broadleaf(out_dir):
    leaves = sprites("island_tree_02_leaves_diff_1k.jpg", "island_tree_02_leaves_alpha_1k.png", (0, 0, 1024, 1024), 4000)
    assert len(leaves) >= 6, "esperava as folhas soltas da imagem de origem"
    atlas = Image.new("RGBA", (1024, 1024), (0, 0, 0, 0))
    rng = random.Random(150)
    for tile in range(4):
        canvas = Image.new("RGBA", (640, 640), (0, 0, 0, 0))   # folga para a folha não ser cortada ao girar
        cx, cy = 320, 320
        draw = ImageDraw.Draw(canvas)
        arms = [rng.uniform(0, 360) for _ in range(5)]
        for arm in arms:                                       # os raminhos por baixo das folhas
            rad = math.radians(arm)
            draw.line([(cx, cy), (cx + math.sin(rad) * 170, cy - math.cos(rad) * 170)], fill=(58, 44, 30, 255), width=4)
        # de trás para a frente: escuras e grandes primeiro, claras por cima
        for layer, (count, bright, reach) in enumerate(((36, 0.42, 205), (36, 0.62, 190), (32, 0.86, 170))):
            for _ in range(count):
                arm = rng.choice(arms) + rng.uniform(-38, 38)
                dist = reach * math.sqrt(rng.uniform(0.02, 1.0))
                rad = math.radians(arm)
                at = (cx + math.sin(rad) * dist * 0.72, cy - math.cos(rad) * dist * 0.72)
                yellow = rng.uniform(0.0, 0.16) if layer == 2 else rng.uniform(0.0, 0.05)
                stamp(canvas, rng.choice(leaves), at, arm + rng.uniform(-45, 45), rng.uniform(62, 98),
                      bright * rng.uniform(0.88, 1.12), (0.86 + yellow, 1.0 + yellow * 0.4, 0.8))
        canvas = canvas.crop((64, 64, 576, 576))
        atlas.paste(canvas, ((tile % 2) * 512, (tile // 2) * 512))
    path = os.path.join(out_dir, "lor_folhas_larga.png")
    pad_color(atlas).save(path)
    return path


def pine(out_dir):
    twigs = sprites("fir_tree_01_twig_diff_1k.jpg", "fir_tree_01_twig_alpha_1k.png", (170, 20, 1010, 890), 1500)
    assert len(twigs) >= 5, "esperava os raminhos da imagem de origem"
    big = [t for t in twigs if t.height > 200] or twigs
    atlas = Image.new("RGBA", (1024, 1024), (0, 0, 0, 0))
    rng = random.Random(151)
    for tile in range(2):
        canvas = Image.new("RGBA", (512, 1024), (0, 0, 0, 0))
        draw = ImageDraw.Draw(canvas)
        foot, tip = (256, 1016), (256, 70)
        draw.line([foot, (256, 300)], fill=(52, 38, 26, 255), width=7)
        draw.line([(256, 300), tip], fill=(52, 38, 26, 255), width=4)
        steps = 13
        for bright, shift, grow in ((0.5, 0, 1.12), (0.82, 18, 1.0)):   # camada escura por baixo, clara por cima
            for i in range(steps):
                t = i / float(steps - 1)
                y = foot[1] - 40 - shift - t * (foot[1] - tip[1] - 70)
                length = (262 - 150 * t) * grow
                for side in (-1, 1):
                    stamp(canvas, rng.choice(big), (256, y), side * rng.uniform(46, 62), length * rng.uniform(0.85, 1.05),
                          bright * rng.uniform(0.88, 1.1), (1.02, 0.94, 0.78))
            stamp(canvas, rng.choice(big), (256, tip[1] + 150), rng.uniform(-6, 6), 190 * grow, bright, (1.02, 0.94, 0.78))
        atlas.paste(canvas, (tile * 512, 0))
    path = os.path.join(out_dir, "lor_folhas_pinheiro.png")
    pad_color(atlas).save(path)
    return path


if __name__ == "__main__":
    target = sys.argv[1]
    os.makedirs(target, exist_ok=True)
    for made in (broadleaf(target), pine(target)):
        print("gravado:", made, Image.open(made).size)
