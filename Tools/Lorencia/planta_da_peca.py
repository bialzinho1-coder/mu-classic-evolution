# -*- coding: utf-8 -*-
"""Desenha a planta de cada construção de Lorencia, para anexar ao pedido de arte (lote 3b, decisão #163).

    python Tools/Lorencia/planta_da_peca.py [pasta de saída]

Lê a grade aprovada (Client/Assets/Environment/Lorencia/bloqueio.json) e grava um PNG por peça em
Documentation/Lorencia/conceitos/<peça>/planta.png: o que é alto, o que é baixo (regra da câmera, direção de arte),
onde fica o NPC, onde está a muralha da cidade e de que lado a câmera do jogo olha.
O desenho é nosso, feito da grade: não usa imagem de jogo.
"""
import json, os, sys
from PIL import Image, ImageDraw, ImageFont

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
GRID = os.path.join(REPO, "Client", "Assets", "Environment", "Lorencia", "bloqueio.json")
OUT = os.path.join(REPO, "Documentation", "Lorencia", "conceitos")
CELL = 56

# Retângulos em tiles [x0, y0, x1, y1], pontas incluídas. "baixo" e "aberto" valem só para tiles da própria peça.
PIECES = {
    "lor_ferraria": {
        "titulo": "Ferraria: planta vista de cima", "id": "E1", "janela": [111, 137, 126, 150],
        "baixo": [[113, 139, 114, 141]], "aberto": [],
        "npcs": [[116, 141, "ferreiro"]],
    },
    "lor_bar": {
        "titulo": "Bar, casa do balcão: planta vista de cima", "id": "E2", "janela": [118, 131, 132, 141], "recorte": [120, 133, 130, 139],
        "baixo": [[120, 134, 127, 134]], "aberto": [[120, 135, 127, 135]],
        "npcs": [[123, 135, "taberneira"]],
    },
    "lor_bar_patio": {
        "titulo": "Bar, pátio murado: planta vista de cima", "id": "E2", "janela": [118, 115, 132, 135], "recorte": [120, 117, 129, 132],
        "baixo": [[121, 117, 129, 132]], "aberto": [],
        "npcs": [],
    },
    "lor_casa_bau_sul": {
        "titulo": "Casa do baú sul: planta vista de cima", "id": "E4", "janela": [135, 105, 156, 119],
        "baixo": [[146, 108, 153, 117]], "aberto": [],
        "npcs": [[146, 110, "guardião"]],
    },
    "lor_casa_bau_norte": {
        "titulo": "Casa do baú norte: planta vista de cima", "id": "E5", "janela": [136, 137, 156, 150],
        "baixo": [[141, 139, 153, 142], [152, 143, 153, 144]], "aberto": [],
        "npcs": [[147, 145, "guardião"]],
    },
}
COLOR = {"alto": (70, 66, 60), "baixo": (196, 178, 140), "aberto": (226, 232, 214), "muralha": (150, 150, 150), "livre": (255, 255, 255)}


def font(size):
    for name in ("arialbd.ttf", "arial.ttf", "DejaVuSans.ttf"):
        try:
            return ImageFont.truetype(name, size)
        except OSError:
            pass
    return ImageFont.load_default()


def inside(rects, x, y):
    return any(r[0] <= x <= r[2] and r[1] <= y <= r[3] for r in rects)


def draw(name, spec, volumes, folder):
    x0, y0, x1, y1 = spec["janela"]
    cut = spec.get("recorte")
    kind = {}
    for v in volumes:
        a, b, c, d = v["tiles"]
        for x in range(a, c + 1):
            for y in range(b, d + 1):
                if v["tipo"] == "muralha":
                    kind[(x, y)] = "muralha"
                elif v["id"] == spec["id"] and (cut is None or inside([cut], x, y)):
                    kind[(x, y)] = "baixo" if inside(spec["baixo"], x, y) else ("aberto" if inside(spec["aberto"], x, y) else "alto")
    w, h = x1 - x0 + 1, y1 - y0 + 1
    left, top, bottom = 90, 110, 250
    img = Image.new("RGB", (left + w * CELL + 90, top + h * CELL + bottom), (255, 255, 255))
    d = ImageDraw.Draw(img)
    big, mid, small = font(34), font(24), font(19)
    d.text((left, 24), spec["titulo"], fill=(0, 0, 0), font=big)
    d.text((left, 68), "Cada quadrado = 1 metro. Norte para cima.", fill=(60, 60, 60), font=mid)

    def box(x, y):          # tile -> retângulo na imagem (y maior = norte = em cima)
        px, py = left + (x - x0) * CELL, top + (y1 - y) * CELL
        return [px, py, px + CELL, py + CELL]

    for x in range(x0, x1 + 1):
        for y in range(y0, y1 + 1):
            k = kind.get((x, y), "livre")
            b = box(x, y)
            d.rectangle(b, fill=COLOR[k], outline=(215, 215, 215))
            if k == "baixo":
                for s in range(14, 2 * CELL, 14):          # riscas em diagonal, cortadas no quadrado
                    p = (b[0] + min(s, CELL), b[1] + max(0, s - CELL))
                    q = (b[0] + max(0, s - CELL), b[1] + min(s, CELL))
                    d.line([p, q], fill=(120, 100, 60), width=2)
    for nx, ny, label in spec["npcs"]:
        b = box(nx, ny)
        d.ellipse([b[0] + 8, b[1] + 8, b[2] - 8, b[3] - 8], fill=(200, 30, 30), outline=(0, 0, 0), width=2)
        d.text((b[2] + 6, b[1] + 14), label, fill=(160, 0, 0), font=mid)
    # medidas da peça: a caixa em volta dos tiles dela
    own = [p for p, k in kind.items() if k != "muralha"]
    ax, bx = min(p[0] for p in own), max(p[0] for p in own)
    ay, by = min(p[1] for p in own), max(p[1] for p in own)
    d.rectangle([box(ax, by)[0], box(ax, by)[1], box(bx, ay)[2], box(bx, ay)[3]], outline=(30, 90, 200), width=4)
    d.text((box(ax, by)[0], box(ax, by)[1] - 30), "%d metros" % (bx - ax + 1), fill=(30, 90, 200), font=mid)
    d.text((box(bx, by)[2] + 8, box(bx, by)[1] + 4), "%d m" % (by - ay + 1), fill=(30, 90, 200), font=mid)
    # a câmera do jogo olha do canto de baixo à direita para o de cima à esquerda
    cx, cy = left + w * CELL + 20, top + h * CELL + 26
    d.line([cx, cy, cx - 110, cy - 110], fill=(200, 30, 30), width=8)
    d.polygon([(cx - 130, cy - 130), (cx - 84, cy - 116), (cx - 116, cy - 84)], fill=(200, 30, 30))
    d.text((left + w * CELL - 330, top + h * CELL + 44), "A câmera olha daqui (seta)", fill=(160, 0, 0), font=mid)
    # legenda
    ly = top + h * CELL + 96
    items = [("alto", "construção alta (parede e telhado)"), ("baixo", "baixo: no máximo 1,2 metro (mureta, balcão, bancada)"),
             ("aberto", "chão atrás do balcão, sem telhado"), ("muralha", "muralha da cidade (não faz parte da peça)")]
    for k, text in items:
        if k != "alto" and not any(v == k and x0 <= p[0] <= x1 and y0 <= p[1] <= y1 for p, v in kind.items()):
            continue
        d.rectangle([left, ly, left + 34, ly + 26], fill=COLOR[k], outline=(0, 0, 0))
        d.text((left + 46, ly + 1), text, fill=(0, 0, 0), font=small)
        ly += 34
    os.makedirs(os.path.join(folder, name), exist_ok=True)
    path = os.path.join(folder, name, "planta.png")
    img.save(path)
    tall = sum(1 for k in kind.values() if k == "alto")
    low = sum(1 for k in kind.values() if k in ("baixo", "aberto"))
    print("%-20s %2d x %2d tiles | %3d altos, %3d baixos | %s" % (name, bx - ax + 1, by - ay + 1, tall, low, os.path.relpath(path, REPO)))


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    folder = sys.argv[1] if len(sys.argv) > 1 else OUT
    volumes = json.load(open(GRID, encoding="utf-8"))["volumes"]
    for name, spec in PIECES.items():
        draw(name, spec, volumes, folder)


main()
