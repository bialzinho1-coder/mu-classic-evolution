#!/usr/bin/env python3
"""Decisão #167: pinta as texturas do chão de fora de Lorencia, do mato e da água.

Tudo é desenhado aqui, por conta (ruído e pinceladas): nenhuma imagem de terceiros e nada do jogo original.
As texturas repetem sem emenda. Saída em Client/Assets/Environment/Lorencia/Terreno/:

  lor_chao_grama_cor.jpg / _normal.png   grama pintada, 512 px
  lor_chao_terra_cor.jpg / _normal.png   terra batida com pedrinhas, 512 px
  lor_chao_rocha_cor.jpg / _normal.png   rocha natural (margem do fosso e pedras do campo), 512 px
  lor_mato_tufos.png                     4 recortes de 256 px: três tufos de grama e um com flores (com transparência)
  lor_mato_folhas.png                    4 recortes de 128 px: folhas caídas (com transparência)
  lor_agua_plantas.png                   4 recortes de 128 px: folhas que boiam, uma com flor (com transparência)
  lor_agua_ondas.png                     relevo das ondas (mapa de normais), 512 px
  lor_agua_espuma.png                    manchas de espuma (tons de cinza), 256 px

Uso: python Tools/Lorencia/gerar_texturas_chao.py
"""
import math
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, "Client", "Assets", "Environment", "Lorencia", "Terreno")


def fbm(size, seed, beta=2.2, low=1.0):
    """Ruído que repete sem emenda: espectro 1/f^beta filtrado no domínio da frequência. Devolve 0..1."""
    rng = np.random.default_rng(seed)
    fx = np.fft.fftfreq(size)[:, None] * size
    fy = np.fft.fftfreq(size)[None, :] * size
    f = np.sqrt(fx * fx + fy * fy)
    f[0, 0] = 1.0
    amp = 1.0 / np.power(np.maximum(f, low), beta / 2.0 + 0.5)
    amp[0, 0] = 0.0
    phase = rng.uniform(0, 2 * math.pi, (size, size))
    field = np.real(np.fft.ifft2(amp * np.exp(1j * phase)))
    field -= field.min()
    return field / field.max()


def hexc(h):
    h = h.lstrip("#")
    return np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)], dtype=np.float32)


def normal_from_height(height, strength):
    """Mapa de normais (padrão OpenGL, y para cima) de um relevo que repete."""
    dx = (np.roll(height, -1, axis=1) - np.roll(height, 1, axis=1)) * strength
    dy = (np.roll(height, -1, axis=0) - np.roll(height, 1, axis=0)) * strength
    nz = np.ones_like(height)
    length = np.sqrt(dx * dx + dy * dy + nz * nz)
    n = np.stack([-dx / length, dy / length, nz / length], axis=-1)
    return Image.fromarray(np.clip((n * 0.5 + 0.5) * 255, 0, 255).astype(np.uint8), "RGB")


def wrap_draw(size, paint):
    """Desenha numa tela 3x3 e fica com o meio: o que sai por um lado entra pelo outro."""
    big = Image.new("RGBA", (size * 3, size * 3), (0, 0, 0, 0))
    paint(ImageDraw.Draw(big, "RGBA"), size)
    arr = np.asarray(big, dtype=np.float32)
    acc = np.zeros((size, size, 4), dtype=np.float32)
    # compõe as nove cópias por cima umas das outras (alfa normal)
    for j in range(3):
        for i in range(3):
            tile = arr[j * size:(j + 1) * size, i * size:(i + 1) * size]
            a = tile[..., 3:4] / 255.0
            acc[..., :3] = acc[..., :3] * (1 - a) + tile[..., :3] * a
            acc[..., 3:4] = np.maximum(acc[..., 3:4], tile[..., 3:4])
    return acc


def grass(size=512):
    rng = np.random.default_rng(11)
    dark, mid, light = hexc("3F5A2B"), hexc("4D6B33"), hexc("5A7A3A")
    big = fbm(size, 1, 2.6)
    fine = fbm(size, 2, 1.4)
    t = np.clip(big * 0.75 + fine * 0.25, 0, 1)[..., None]
    base = np.where(t < 0.5, dark + (mid - dark) * (t * 2), mid + (light - mid) * (t * 2 - 1))
    # manchas mais secas e mais escuras, grandes
    dry = np.clip(fbm(size, 3, 3.0) * 1.6 - 0.75, 0, 1)[..., None]
    base = base * (1 - dry * 0.35) + hexc("7A7A3E") * dry * 0.35

    def paint(draw, s):
        for _ in range(5200):
            x = rng.uniform(s, 2 * s)
            y = rng.uniform(s, 2 * s)
            length = rng.uniform(7, 17)
            angle = rng.normal(-math.pi / 2, 0.55)
            bend = rng.normal(0, 0.35)
            shade = rng.uniform(0.75, 1.3)
            col = np.clip(mid * shade + rng.normal(0, 6, 3), 0, 255)
            pts = []
            for k in range(5):
                u = k / 4.0
                a = angle + bend * u
                pts.append((x + math.cos(a) * length * u, y + math.sin(a) * length * u))
            for k in range(4):
                tip = k / 3.0
                c = np.clip(col * (0.8 + 0.45 * tip), 0, 255)
                draw.line([pts[k], pts[k + 1]], fill=(int(c[0]), int(c[1]), int(c[2]), 170), width=2 if k < 2 else 1)

    strokes = wrap_draw(size, paint)
    a = strokes[..., 3:4] / 255.0
    color = base * (1 - a) + strokes[..., :3] * a
    height = big * 0.5 + fine * 0.2 + a[..., 0] * 0.5
    grey = color.mean(axis=-1, keepdims=True)
    color = (color * 0.84 + grey * 0.16) * 0.8          # verde fechado, como na direção de arte (#4D6B33), sem brilhar
    img = Image.fromarray(np.clip(color, 0, 255).astype(np.uint8), "RGB").filter(ImageFilter.GaussianBlur(0.6))
    return img, normal_from_height(np.asarray(Image.fromarray((height * 255 / height.max()).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.0)), dtype=np.float32) / 255.0, 3.0)


def dirt(size=512):
    rng = np.random.default_rng(23)
    base_c, dark, light = hexc("6B5A45"), hexc("4E4032"), hexc("84705A")
    big = fbm(size, 5, 2.8)
    fine = fbm(size, 6, 1.2)
    t = np.clip(big * 0.7 + fine * 0.3, 0, 1)[..., None]
    base = np.where(t < 0.5, dark + (base_c - dark) * (t * 2), base_c + (light - base_c) * (t * 2 - 1))
    height = big * 0.6 + fine * 0.25

    stones = []

    def paint(draw, s):
        for _ in range(70):
            x = rng.uniform(s, 2 * s)
            y = rng.uniform(s, 2 * s)
            rx = rng.uniform(2.5, 9)
            ry = rx * rng.uniform(0.6, 1.0)
            tone = rng.uniform(0.8, 1.12)
            c = np.clip(hexc("75695A") * tone, 0, 255)
            draw.ellipse([x - rx + 1.5, y - ry + 2, x + rx + 1.5, y + ry + 2], fill=(30, 24, 18, 80))  # sombra
            draw.ellipse([x - rx, y - ry, x + rx, y + ry], fill=(int(c[0]), int(c[1]), int(c[2]), 255))
            draw.ellipse([x - rx * 0.55, y - ry * 0.7, x + rx * 0.2, y - ry * 0.05],
                         fill=(int(min(255, c[0] * 1.2)), int(min(255, c[1] * 1.2)), int(min(255, c[2] * 1.2)), 70))
            stones.append((x - s, y - s, rx, ry))
        for _ in range(900):  # riscos de terra seca
            x = rng.uniform(s, 2 * s)
            y = rng.uniform(s, 2 * s)
            a = rng.uniform(0, math.pi)
            length = rng.uniform(4, 12)
            draw.line([(x, y), (x + math.cos(a) * length, y + math.sin(a) * length)], fill=(50, 40, 30, 60), width=1)

    over = wrap_draw(size, paint)
    a = over[..., 3:4] / 255.0
    color = base * (1 - a) + over[..., :3] * a
    yy, xx = np.mgrid[0:size, 0:size]
    bump = np.zeros((size, size), dtype=np.float32)
    for (sx, sy, rx, ry) in stones:
        for ox in (-size, 0, size):
            for oy in (-size, 0, size):
                cx, cy = sx + ox, sy + oy
                if cx < -12 or cx > size + 12 or cy < -12 or cy > size + 12:
                    continue
                d = ((xx - cx) / rx) ** 2 + ((yy - cy) / ry) ** 2
                bump = np.maximum(bump, np.clip(1 - d, 0, 1))
    height = height + bump * 0.9
    img = Image.fromarray(np.clip(color, 0, 255).astype(np.uint8), "RGB").filter(ImageFilter.GaussianBlur(0.5))
    return img, normal_from_height(height / height.max(), 4.0)


def rock(size=512):
    """Rocha natural: cinza com veios e manchas, sem junta de alvenaria (margem de fora do fosso e pedras do campo)."""
    big = fbm(size, 81, 2.8)
    fine = fbm(size, 82, 1.6, low=6.0)
    veins = 1.0 - np.abs(fbm(size, 83, 2.2, low=3.0) * 2 - 1)
    cracks = np.clip((veins - 0.9) * 10, 0, 1)
    t = np.clip(big * 0.65 + fine * 0.35, 0, 1)[..., None]
    dark, mid, light = hexc("4F4C46"), hexc("6E6A62"), hexc("8A857B")
    color = np.where(t < 0.5, dark + (mid - dark) * (t * 2), mid + (light - mid) * (t * 2 - 1))
    moss = np.clip(fbm(size, 84, 2.6) * 1.8 - 1.0, 0, 1)[..., None]
    color = color * (1 - moss * 0.45) + hexc("4A5238") * moss * 0.45
    color = color * (1 - cracks[..., None] * 0.22)
    height = big * 0.5 + fine * 0.35 - cracks * 0.4
    height -= height.min()
    img = Image.fromarray(np.clip(color, 0, 255).astype(np.uint8), "RGB").filter(ImageFilter.GaussianBlur(0.5))
    return img, normal_from_height(height / height.max(), 5.0)


def bleed(img, color):
    """Põe a cor média por baixo do que é transparente, para a borda do recorte não escurecer ao longe."""
    arr = np.asarray(img, dtype=np.float32).copy()
    a = arr[..., 3:4] / 255.0
    arr[..., :3] = arr[..., :3] * a + np.array(color, dtype=np.float32) * (1 - a)
    return Image.fromarray(arr.astype(np.uint8), "RGBA")


def blade(draw, x0, y0, angle, length, width, bend, c_base, c_tip, steps=7):
    """Uma folha de grama: faixa que afina e encurva, mais escura no pé e mais clara na ponta."""
    left, right = [], []
    for k in range(steps + 1):
        u = k / steps
        a = angle + bend * u * u
        x = x0 + math.sin(a) * length * u
        y = y0 - math.cos(a) * length * u
        w = width * (1 - u) ** 0.8 * 0.5
        nx, ny = math.cos(a), math.sin(a)
        left.append((x - nx * w, y - ny * w))
        right.append((x + nx * w, y + ny * w))
    for k in range(steps):
        u = (k + 0.5) / steps
        c = c_base + (c_tip - c_base) * u
        draw.polygon([left[k], left[k + 1], right[k + 1], right[k]], fill=(int(c[0]), int(c[1]), int(c[2]), 255))


def tufts(cell=256, ss=4):
    rng = np.random.default_rng(31)
    sheet = Image.new("RGBA", (cell * 2, cell * 2), (0, 0, 0, 0))
    palettes = [
        (hexc("2F4720"), hexc("6E9442")),
        (hexc("33502A"), hexc("7FA04A")),
        (hexc("3A4A22"), hexc("93A556")),
        (hexc("2F4720"), hexc("6E9442")),
    ]
    for index in range(4):
        s = cell * ss
        img = Image.new("RGBA", (s, s), (0, 0, 0, 0))
        draw = ImageDraw.Draw(img, "RGBA")
        c_base, c_tip = palettes[index]
        count = [26, 34, 20, 24][index]
        blades = []
        for _ in range(count):
            angle = rng.normal(0, [0.5, 0.42, 0.7, 0.5][index])
            length = s * rng.uniform(0.45, 0.93) * (1 - abs(angle) * 0.22)
            blades.append((abs(angle), angle, length))
        for (_, angle, length) in sorted(blades, key=lambda b: -b[0]):  # as de fora primeiro, as do meio por cima
            shade = rng.uniform(0.82, 1.18)
            blade(draw, s * 0.5 + rng.normal(0, s * 0.045), s * 0.995, angle, length, s * rng.uniform(0.035, 0.06),
                  rng.normal(0, 0.5), c_base * shade, np.clip(c_tip * shade, 0, 255))
        if index == 3:  # flores miúdas: brancas e amarelas, em cima das folhas
            for _ in range(9):
                fx = s * rng.uniform(0.2, 0.8)
                fy = s * rng.uniform(0.1, 0.55)
                r = s * rng.uniform(0.022, 0.034)
                petal = (238, 232, 214, 255) if rng.random() < 0.6 else (226, 190, 70, 255)
                for k in range(5):
                    a = k * 2 * math.pi / 5
                    draw.ellipse([fx + math.cos(a) * r - r * 0.62, fy + math.sin(a) * r - r * 0.62,
                                  fx + math.cos(a) * r + r * 0.62, fy + math.sin(a) * r + r * 0.62], fill=petal)
                draw.ellipse([fx - r * 0.45, fy - r * 0.45, fx + r * 0.45, fy + r * 0.45], fill=(200, 140, 40, 255))
        small = img.resize((cell, cell), Image.LANCZOS)
        sheet.paste(small, ((index % 2) * cell, (index // 2) * cell))
    return bleed(sheet, (70, 100, 48))


def leaves(cell=128, ss=4):
    rng = np.random.default_rng(47)
    sheet = Image.new("RGBA", (cell * 2, cell * 2), (0, 0, 0, 0))
    tones = [hexc("9A6A2C"), hexc("7B4A23"), hexc("B08A36"), hexc("6E6A2E"), hexc("8C3F22")]
    for index in range(4):
        s = cell * ss
        img = Image.new("RGBA", (s, s), (0, 0, 0, 0))
        draw = ImageDraw.Draw(img, "RGBA")
        for _ in range([3, 5, 4, 2][index]):
            cx = s * rng.uniform(0.25, 0.75)
            cy = s * rng.uniform(0.25, 0.75)
            length = s * rng.uniform(0.2, 0.32)
            width = length * rng.uniform(0.38, 0.55)
            a = rng.uniform(0, 2 * math.pi)
            tone = tones[rng.integers(0, len(tones))] * rng.uniform(0.85, 1.15)
            pts = []
            for k in range(24):
                u = k / 24.0 * 2 * math.pi
                # folha: oval com ponta
                px = math.cos(u) * length * (1.0 + 0.18 * math.cos(u))
                py = math.sin(u) * width * (1.0 - 0.35 * abs(math.cos(u)))
                pts.append((cx + px * math.cos(a) - py * math.sin(a), cy + px * math.sin(a) + py * math.cos(a)))
            draw.polygon(pts, fill=(int(min(255, tone[0])), int(min(255, tone[1])), int(min(255, tone[2])), 255))
            rib = np.clip(tone * 0.6, 0, 255)
            draw.line([(cx - math.cos(a) * length, cy - math.sin(a) * length), (cx + math.cos(a) * length * 1.15, cy + math.sin(a) * length * 1.15)],
                      fill=(int(rib[0]), int(rib[1]), int(rib[2]), 255), width=max(2, ss))
        sheet.paste(img.resize((cell, cell), Image.LANCZOS), ((index % 2) * cell, (index // 2) * cell))
    return bleed(sheet, (125, 88, 44))


def water_plants(cell=128, ss=4):
    """Folhas redondas que boiam (como vitória-régia pequena): uma, uma com flor, e dois grupos."""
    rng = np.random.default_rng(53)
    sheet = Image.new("RGBA", (cell * 2, cell * 2), (0, 0, 0, 0))
    for index in range(4):
        s = cell * ss
        img = Image.new("RGBA", (s, s), (0, 0, 0, 0))
        draw = ImageDraw.Draw(img, "RGBA")
        pads = [[(0.5, 0.5, 0.4)], [(0.5, 0.52, 0.36)], [(0.34, 0.36, 0.25), (0.68, 0.62, 0.27)],
                [(0.3, 0.32, 0.2), (0.7, 0.36, 0.18), (0.5, 0.7, 0.23)]][index]
        for (cx, cy, r) in pads:
            cx, cy, r = cx * s, cy * s, r * s
            cut = rng.uniform(0, 2 * math.pi)
            green = hexc("3E6B3A") * rng.uniform(0.85, 1.15)
            pts = [(cx, cy)]
            for k in range(41):                      # disco com um corte em V, como a folha de verdade
                a = cut + 0.22 + (2 * math.pi - 0.44) * k / 40.0
                wob = 1.0 + 0.03 * math.sin(a * 7)
                pts.append((cx + math.cos(a) * r * wob, cy + math.sin(a) * r * wob))
            draw.polygon(pts, fill=(int(green[0]), int(green[1]), int(green[2]), 255))
            rim = np.clip(green * 0.7, 0, 255)
            draw.line(pts[1:], fill=(int(rim[0]), int(rim[1]), int(rim[2]), 255), width=ss * 2)
            vein = np.clip(green * 1.25, 0, 255)
            for k in range(7):
                a = cut + 0.5 + (2 * math.pi - 1.0) * k / 6.0
                draw.line([(cx, cy), (cx + math.cos(a) * r * 0.85, cy + math.sin(a) * r * 0.85)],
                          fill=(int(vein[0]), int(vein[1]), int(vein[2]), 150), width=ss)
        if index == 1:   # flor clara no meio
            cx, cy = pads[0][0] * s + s * 0.05, pads[0][1] * s - s * 0.04
            for ring, (rad, col) in enumerate([(0.12, (232, 200, 214, 255)), (0.08, (245, 228, 236, 255))]):
                for k in range(8):
                    a = k * math.pi / 4 + ring * 0.4
                    px, py = cx + math.cos(a) * s * rad * 0.6, cy + math.sin(a) * s * rad * 0.6
                    draw.ellipse([px - s * rad * 0.42, py - s * rad * 0.42, px + s * rad * 0.42, py + s * rad * 0.42], fill=col)
            draw.ellipse([cx - s * 0.03, cy - s * 0.03, cx + s * 0.03, cy + s * 0.03], fill=(226, 190, 70, 255))
        sheet.paste(img.resize((cell, cell), Image.LANCZOS), ((index % 2) * cell, (index // 2) * cell))
    return bleed(sheet, (62, 107, 58))


def water(size=512):
    # ondas: duas escalas de ruído, com as cristas afinadas (ridged), para parecer marola e não nuvem
    a = fbm(size, 61, 3.0, low=3.0)
    b = fbm(size, 62, 2.4, low=7.0)
    ridged = 1.0 - np.abs(a * 2 - 1)
    height = ridged * 0.7 + b * 0.3
    return normal_from_height(height, 9.0)


def foam(size=256):
    rng = np.random.default_rng(71)
    pts = rng.uniform(0, size, (70, 2))
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32)
    d1 = np.full((size, size), 1e9, dtype=np.float32)
    d2 = np.full((size, size), 1e9, dtype=np.float32)
    for (px, py) in pts:
        dx = np.abs(xx - px)
        dy = np.abs(yy - py)
        dx = np.minimum(dx, size - dx)
        dy = np.minimum(dy, size - dy)
        d = np.sqrt(dx * dx + dy * dy)
        d2 = np.where(d < d1, d1, np.minimum(d2, d))
        d1 = np.minimum(d1, d)
    edge = np.clip(1.0 - (d2 - d1) / 9.0, 0, 1)          # linhas entre as células: a renda da espuma
    cloud = fbm(size, 72, 2.2)
    v = np.clip(edge * 0.75 + cloud * 0.45 - 0.1, 0, 1)
    return Image.fromarray((v * 255).astype(np.uint8), "L").filter(ImageFilter.GaussianBlur(0.8))


def main():
    os.makedirs(OUT, exist_ok=True)
    g_color, g_normal = grass()
    g_color.save(os.path.join(OUT, "lor_chao_grama_cor.jpg"), quality=90)
    g_normal.save(os.path.join(OUT, "lor_chao_grama_normal.png"))
    d_color, d_normal = dirt()
    d_color.save(os.path.join(OUT, "lor_chao_terra_cor.jpg"), quality=90)
    d_normal.save(os.path.join(OUT, "lor_chao_terra_normal.png"))
    r_color, r_normal = rock()
    r_color.save(os.path.join(OUT, "lor_chao_rocha_cor.jpg"), quality=90)
    r_normal.save(os.path.join(OUT, "lor_chao_rocha_normal.png"))
    tufts().save(os.path.join(OUT, "lor_mato_tufos.png"))
    leaves().save(os.path.join(OUT, "lor_mato_folhas.png"))
    water_plants().save(os.path.join(OUT, "lor_agua_plantas.png"))
    water().save(os.path.join(OUT, "lor_agua_ondas.png"))
    foam().save(os.path.join(OUT, "lor_agua_espuma.png"))
    for name in sorted(os.listdir(OUT)):
        if name.startswith(("lor_chao_", "lor_mato_", "lor_agua_")) and not name.endswith(".import"):
            print("%-28s %6.0f KB" % (name, os.path.getsize(os.path.join(OUT, name)) / 1024.0))


if __name__ == "__main__":
    main()
