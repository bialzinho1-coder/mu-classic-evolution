# -*- coding: utf-8 -*-
"""Tira da planta aprovada (decisão #139) os volumes do bloqueio espacial da cidade de Lorencia.

    python Tools/Lorencia/extrair_bloqueio.py

Lê a grade de terreno que o OpenMU (MIT) traz no repositório (Research/OpenMU, fora do nosso repositório) e grava
Client/Assets/Environment/Lorencia/bloqueio.json: retângulos em tiles do jogo, cada um com o tipo e a peça a que pertence.
O arquivo de origem não é copiado; o que fica no projeto é a planta em retângulos.
"""
import json, os
from collections import deque

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
SRC = os.path.join(REPO, "Research", "OpenMU", "src", "Persistence", "Initialization", "Resources", "Terrain1.att")
OUT = os.path.join(REPO, "Client", "Assets", "Environment", "Lorencia", "bloqueio.json")

WINDOW = (90, 84, 178, 170)        # x0, y0, x1, y1 (inclusive): a cidade, os corredores e a faixa em volta
INTERIOR = (113, 108, 153, 148)    # interior caminhável
RING = (110, 104, 157, 151)        # anel da muralha, por fora do interior
# Peças do interior: caixa envolvente em tiles (LORENCIA_MAP_LAYOUT.md, seção 4). A primeira que contém a mancha vale.
PIECES = [
    ("F1", "fonte", (139, 126, 142, 129)),
    ("O1", "peca", (145, 124, 150, 125)), ("O1", "peca", (145, 130, 150, 131)),
    ("O2", "peca", (135, 121, 136, 123)), ("O2", "peca", (135, 132, 136, 134)),
    ("O3", "peca", (126, 125, 129, 130)),
    ("O4", "peca", (126, 146, 129, 146)),
    ("E3", "construcao", (113, 108, 121, 115)),
    ("E4", "construcao", (137, 108, 153, 117)),
    ("E1", "construcao", (113, 139, 124, 148)),
    ("E5", "construcao", (138, 139, 153, 148)),
    ("E2", "construcao", (120, 117, 130, 139)),
]
HEIGHT = {"muralha": 4.8, "construcao": 3.4, "peca": 1.2, "fonte": 0.9, "parapeito": 1.1, "entorno": 0.0}


def inside(box, x, y):
    return box[0] <= x <= box[2] and box[1] <= y <= box[3]


def main():
    with open(SRC, "rb") as f:
        grid = f.read()[3:]
    value = lambda x, y: grid[y * 256 + x]

    # manchas de obstáculo do interior, para dar a cada uma o nome da peça
    owner, seen = {}, set()
    for y in range(INTERIOR[1], INTERIOR[3] + 1):
        for x in range(INTERIOR[0], INTERIOR[2] + 1):
            if not value(x, y) & 4 or (x, y) in seen:
                continue
            cells, queue = [], deque([(x, y)])
            seen.add((x, y))
            while queue:
                cx, cy = queue.popleft()
                cells.append((cx, cy))
                for nx, ny in ((cx + 1, cy), (cx - 1, cy), (cx, cy + 1), (cx, cy - 1)):
                    if inside(INTERIOR, nx, ny) and value(nx, ny) & 4 and (nx, ny) not in seen:
                        seen.add((nx, ny))
                        queue.append((nx, ny))
            box = (min(c[0] for c in cells), min(c[1] for c in cells), max(c[0] for c in cells), max(c[1] for c in cells))
            found = next(((pid, kind) for pid, kind, pbox in PIECES if inside(pbox, box[0], box[1]) and inside(pbox, box[2], box[3])), None)
            # mancha de 1 ou 2 tiles encostada no anel: contraforte da muralha
            tag = found or ("M", "muralha")
            for c in cells:
                owner[c] = tag

    kinds = {}
    for y in range(WINDOW[1], WINDOW[3] + 1):
        for x in range(WINDOW[0], WINDOW[2] + 1):
            a = value(x, y)
            if not a & 4:
                continue
            if (x, y) in owner:
                kinds[(x, y)] = owner[(x, y)]
            elif not a & 1:
                kinds[(x, y)] = ("X", "entorno")
            elif inside(RING, x, y):
                kinds[(x, y)] = ("M", "muralha")
            else:
                kinds[(x, y)] = ("P", "parapeito")

    # junta as células em retângulos: faixas por linha, depois faixas iguais empilhadas
    runs = {}
    for y in range(WINDOW[1], WINDOW[3] + 1):
        x = WINDOW[0]
        while x <= WINDOW[2]:
            tag = kinds.get((x, y))
            if tag is None:
                x += 1
                continue
            start = x
            while x <= WINDOW[2] and kinds.get((x, y)) == tag:
                x += 1
            runs.setdefault((tag, start, x - 1), []).append(y)
    volumes = []
    for (tag, x0, x1), ys in sorted(runs.items(), key=lambda r: (r[0][0], r[0][1], r[0][2])):
        first = prev = ys[0]
        for y in ys[1:] + [None]:
            if y is not None and y == prev + 1:
                prev = y
                continue
            volumes.append({"id": tag[0], "tipo": tag[1], "tiles": [x0, first, x1, prev], "altura": HEIGHT[tag[1]]})
            if y is not None:
                first = prev = y

    data = {
        "versao": 1,
        "origem": "Planta aprovada na decisao #139. Posicoes lidas da grade de terreno do repositorio do OpenMU (MIT) por Tools/Lorencia/extrair_bloqueio.py.",
        "tile_m": 0.96,
        "janela": list(WINDOW),
        "chao_cidade": [[111, 105, 156, 150], [132, 89, 135, 104], [132, 151, 135, 166], [96, 126, 110, 129], [157, 126, 172, 129]],
        "volumes": volumes,
    }
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    with open(OUT, "w", encoding="utf-8", newline="\n") as f:
        json.dump(data, f, ensure_ascii=False, separators=(",", ":"))
        f.write("\n")
    count = {}
    for v in volumes:
        key = v["id"] if v["tipo"] in ("construcao", "peca", "fonte") else v["tipo"]
        cells = (v["tiles"][2] - v["tiles"][0] + 1) * (v["tiles"][3] - v["tiles"][1] + 1)
        n, c = count.get(key, (0, 0))
        count[key] = (n + 1, c + cells)
    print("%d retângulos -> %s" % (len(volumes), os.path.relpath(OUT, REPO)))
    for key in sorted(count):
        print("  %-10s %4d retângulos  %5d tiles" % (key, *count[key]))


if __name__ == "__main__":
    main()
