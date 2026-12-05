# -*- coding: utf-8 -*-
"""Desenha as plantas de Lorencia a partir dos arquivos de dados em Documentation/Lorencia/dados/*.json.

    python Tools/Lorencia/gerar_plantas.py

Cada arquivo de dados gera duas imagens em Documentation/Lorencia/plantas/: o mapa inteiro (256 x 256 tiles)
e a cidade ampliada. As coordenadas são tiles do mapa do jogo (1 tile = 8 unidades lógicas = 0,96 m), as mesmas
do servidor (MapCatalog.FromTile). O norte (y maior) fica em cima. Nada aqui altera o jogo: é só desenho.
A planta "2" pinta por cima a grade de terreno do original, lida de Research/OpenMU (se a pasta existir).
"""
import base64, glob, json, os, re
from PIL import Image, ImageDraw, ImageFont

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
DATA = os.path.join(REPO, "Documentation", "Lorencia", "dados")
OUT = os.path.join(REPO, "Documentation", "Lorencia", "plantas")
GRID_SRC = os.path.join(REPO, "Server", "src", "MuClassicEvolution.Server.Persistence", "MapObstacles.Data.cs")
# Grade de terreno que o OpenMU (MIT) traz no seu repositorio. Fica fora do nosso repositorio (Research/ nao e versionado):
# a planta de referencia e desenhada a partir dela na hora, sem copiar o arquivo.
REF_SRC = os.path.join(REPO, "Research", "OpenMU", "src", "Persistence", "Initialization", "Resources", "Terrain1.att")

COLORS = {
    "grama": (196, 214, 170), "cidade": (214, 208, 196), "praca": (188, 184, 176), "nascimento": (255, 244, 170),
    "monstros": (232, 196, 150), "cemiterio": (176, 170, 160), "saida": (255, 120, 60), "agua": (120, 170, 210),
    "estrada": (176, 148, 110), "rua": (150, 146, 140), "muro": (90, 86, 82), "cerca": (120, 84, 50),
    "construcao": (176, 92, 70), "construcao_nova": (70, 120, 176), "especial": (140, 80, 150),
    "npc": (20, 90, 200), "guarda": (200, 30, 30), "vegetacao": (60, 130, 60), "pedra": (120, 120, 120),
    "objeto": (120, 60, 160), "piloto": (230, 20, 140), "parede": (60, 60, 60),
    "massa": (96, 122, 128), "seguro": (236, 228, 200), "ponte": (170, 150, 120), "duvida": (240, 150, 40),
}
STATUS_OUTLINE = {"confirmado": (20, 20, 20), "interpretacao": (200, 110, 0), "hipotese": (200, 110, 0), "proprio": (90, 90, 200)}


def font(size):
    for name in ("arial.ttf", "DejaVuSans.ttf"):
        try:
            return ImageFont.truetype(name, size)
        except OSError:
            pass
    return ImageFont.load_default()


def wall_grid():
    """Grade de paredes de Lorencia que o servidor usa (512 x 512 células de meio tile)."""
    with open(GRID_SRC, encoding="utf-8") as f:
        found = re.search(r'\[1\]\s*=\s*"([A-Za-z0-9+/=]+)"', f.read())
    return base64.b64decode(found.group(1)) if found else None


def reference_grid():
    """Atributos do terreno original (256 x 256): bit 1 = zona segura, bit 4 = sem passagem. None se a pasta nao existir."""
    if not os.path.exists(REF_SRC):
        return None
    with open(REF_SRC, "rb") as f:
        return f.read()[3:]


def draw(data, view, scale, path, grid, ref=None):
    x0, y0, x1, y1 = view
    margin, top, legend_w = 46, 40, 360
    w, h = int((x1 - x0) * scale), int((y1 - y0) * scale)
    small, normal, big = font(12), font(14), font(20)
    labels = scale >= 6

    # O mapa é desenhado numa imagem própria: o que passa da vista é cortado e não invade a legenda.
    plan = Image.new("RGB", (w, h), COLORS["grama"])
    d = ImageDraw.Draw(plan, "RGBA")

    def px(tx, ty):
        return (tx - x0) * scale, (y1 - ty) * scale

    def rect(t, fill, outline=None, width=1):
        ax, ay = px(t[0], t[3] + 1)
        bx, by = px(t[2] + 1, t[1])
        d.rectangle([ax, ay, bx, by], fill=fill, outline=outline, width=width)

    only_walls = data.get("grade_original") == "obstaculos"
    if ref is not None and data.get("grade_original") and not only_walls:
        for ty in range(int(y0), int(y1)):
            for tx in range(int(x0), int(x1)):
                a = ref[ty * 256 + tx]
                kind = None if a == 0 else "seguro" if a == 1 else "muro" if a & 1 else "massa"
                if kind and (only_walls is False or kind == "muro"):
                    ax, ay = px(tx, ty + 1)
                    d.rectangle([ax, ay, ax + scale - 1, ay + scale - 1], fill=COLORS[kind] + (255,))

    for g in data.get("poligonos", []):
        d.polygon([px(p[0], p[1]) for p in g["pontos"]], fill=COLORS[g["tipo"]] + (g.get("alfa", 255),), outline=(70, 70, 70, 255))

    late = ("nascimento", "piloto")
    walls_after_areas = ref is not None and only_walls
    for a in data.get("areas", []):
        if a["tipo"] in late:
            continue
        c = COLORS[a["tipo"]]
        alpha = a.get("alfa", 255 if a["tipo"] in ("cidade", "praca", "cemiterio", "agua") else 130)
        rect(a["tiles"], c + (alpha,), outline=(80, 80, 80, 200) if a.get("contorno", True) else None)
    for c in data.get("circulos", []):
        if c["tipo"] == "agua":
            continue
        cx, cy = px(c["centro"][0] + 0.5, c["centro"][1] + 0.5)
        r = c["raio_tiles"] * scale
        d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=COLORS[c["tipo"]] + (255,), outline=(70, 70, 70, 255))
    for l in data.get("linhas", []):
        pts = [px(p[0] + 0.5, p[1] + 0.5) for p in l["pontos"]]
        d.line(pts, fill=COLORS[l["tipo"]] + (255,), width=max(1, int(l.get("largura_tiles", 1) * scale)), joint="curve")
    for a in data.get("areas", []):
        if a["tipo"] in late:
            rect(a["tiles"], COLORS[a["tipo"]] + (90,), outline=COLORS[a["tipo"]] + (255,) if a["tipo"] == "piloto" else (150, 130, 0, 255), width=2)

    if walls_after_areas:  # só os obstáculos em zona segura (muralha, prédios, objetos), por cima do chão proposto
        for ty in range(int(y0), int(y1)):
            for tx in range(int(x0), int(x1)):
                if ref[ty * 256 + tx] & 5 == 5:
                    ax, ay = px(tx, ty + 1)
                    d.rectangle([ax, ay, ax + scale - 1, ay + scale - 1], fill=COLORS["muro"] + (255,))

    if grid is not None and data.get("mostrar_paredes"):
        cell = scale / 2
        for gy in range(512):
            for gx in range(512):
                i = gy * 512 + gx
                if (grid[i >> 3] >> (i & 7)) & 1:
                    tx, ty = gx / 2, gy / 2
                    if x0 <= tx < x1 and y0 <= ty < y1:
                        ax, ay = px(tx, ty + 0.5)
                        d.rectangle([ax, ay, ax + cell, ay + cell], fill=COLORS["parede"] + (150,))

    for c in data.get("circulos", []):
        if c["tipo"] != "agua":
            continue
        cx, cy = px(c["centro"][0] + 0.5, c["centro"][1] + 0.5)
        r = c["raio_tiles"] * scale
        d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=COLORS["agua"] + (230,), outline=(40, 70, 110, 255), width=2)

    for b in data.get("construcoes", []):
        cx, cy = b["centro"]
        bw, bd = b["tamanho"]
        ax, ay = px(cx + 0.5 - bw / 2, cy + 0.5 + bd / 2)
        bx, by = px(cx + 0.5 + bw / 2, cy + 0.5 - bd / 2)
        hollow = b.get("vazado", False)
        edge = COLORS[b["tipo"]] if "tipo" in b else (200, 20, 20)
        d.rectangle([ax, ay, bx, by], fill=None if hollow else COLORS[b.get("tipo", "construcao")] + (235,),
                    outline=edge if hollow else STATUS_OUTLINE.get(b.get("status", "confirmado")), width=3 if hollow else 2)
        if labels:
            tw = d.textlength(b["id"], font=normal)
            mx, my = (ax + bx) / 2, (ay + by) / 2
            if hollow:
                d.rectangle([mx - tw / 2 - 2, my - 9, mx + tw / 2 + 2, my + 9], fill=(255, 255, 255, 215))
            d.text((mx, my), b["id"], font=normal, fill=edge if hollow else (255, 255, 255), anchor="mm")
    for p in data.get("pontos", []):
        cx, cy = px(p["tile"][0] + 0.5, p["tile"][1] + 0.5)
        r = 5 if labels else 3
        color = COLORS[p["tipo"]]
        shape = d.rectangle if p["tipo"] in ("guarda", "objeto", "piloto") else d.ellipse
        shape([cx - r, cy - r, cx + r, cy + r], fill=color + (255,), outline=(255, 255, 255, 255))
        if labels or p.get("sempre"):
            tw = d.textlength(p["nome"], font=small)
            tx = cx + r + 3 if cx + r + 3 + tw < w else cx - r - 3 - tw
            d.rectangle([tx - 1, cy - 8, tx + tw + 1, cy + 7], fill=(255, 255, 255, 170))
            d.text((tx, cy - 7), p["nome"], font=small, fill=(10, 10, 10))
    for a in data.get("areas", []):
        if a.get("rotulo", True) and (a["tiles"][2] - a["tiles"][0]) * scale > 60:
            tx, ty = px(a["tiles"][0] + 0.5, a["tiles"][3] + 0.5)
            if 0 <= tx < w and 0 <= ty < h:
                d.text((tx + 2, ty + 2), a["nome"], font=small, fill=(40, 40, 40))

    step = 16 if (x1 - x0) > 120 else 8
    first_x, first_y = -(-int(x0) // step) * step, -(-int(y0) // step) * step
    for t in range(first_x, int(x1) + 1, step):
        d.line([px(t, y0), px(t, y1)], fill=(0, 0, 0, 38))
    for t in range(first_y, int(y1) + 1, step):
        d.line([px(x0, t), px(x1, t)], fill=(0, 0, 0, 38))

    img = Image.new("RGB", (w + margin * 2 + legend_w, max(h + top + margin, 620)), (250, 250, 248))
    img.paste(plan, (margin, top))
    d = ImageDraw.Draw(img, "RGBA")
    d.text((margin, 8), data["titulo"], font=big, fill=(20, 20, 20))
    d.rectangle([margin, top, margin + w, top + h], outline=(40, 40, 40, 255))
    for t in range(first_x, int(x1) + 1, step):
        d.text((margin + px(t, y0)[0], top + h + 4), str(t), font=small, fill=(60, 60, 60), anchor="ma")
    for t in range(first_y, int(y1) + 1, step):
        d.text((margin - 4, top + px(x0, t)[1]), str(t), font=small, fill=(60, 60, 60), anchor="rm")

    lx, ly = margin + w + 24, top
    d.text((lx, ly), "Tiles do mapa (1 tile = 0,96 m). Norte em cima.", font=small, fill=(40, 40, 40))
    ly += 22
    for name, kind in data.get("legenda", []):
        d.rectangle([lx, ly + 2, lx + 14, ly + 14], fill=COLORS[kind] + (255,), outline=(60, 60, 60, 255))
        d.text((lx + 22, ly), name, font=small, fill=(20, 20, 20))
        ly += 19
    ly += 8
    for line in data.get("notas", []):
        for part in wrap(line, 50):
            d.text((lx, ly), part, font=small, fill=(50, 50, 50))
            ly += 16
        ly += 6
    if labels:
        ly += 6
        for b in data.get("construcoes", []):
            text = "%s  %s" % (b["id"], b["nome"])
            for part in wrap(text, 50):
                if ly < img.height - 18:
                    d.text((lx, ly), part, font=small, fill=(20, 20, 20))
                    ly += 15
    img.save(path)


def wrap(text, width):
    out, line = [], ""
    for word in text.split():
        if len(line) + len(word) + 1 > width:
            out.append(line)
            line = word
        else:
            line = (line + " " + word).strip()
    return out + [line] if line else out


def main():
    os.makedirs(OUT, exist_ok=True)
    grid = wall_grid()
    ref = reference_grid()
    for path in sorted(glob.glob(os.path.join(DATA, "*.json"))):
        with open(path, encoding="utf-8") as f:
            data = json.load(f)
        name = os.path.splitext(os.path.basename(path))[0]
        draw(data, (0, 0, 256, 256), 4, os.path.join(OUT, name + "_mapa.png"), grid, ref)
        draw(data, tuple(data.get("vista_cidade", (86, 80, 182, 156))), 11, os.path.join(OUT, name + "_cidade.png"), grid, ref)
        print("ok", name)


if __name__ == "__main__":
    main()
