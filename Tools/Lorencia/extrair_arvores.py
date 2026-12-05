# -*- coding: utf-8 -*-
"""Tira da grade de terreno de Lorencia os lugares das árvores do mapa (decisões #145 e #152).

    python Tools/Lorencia/extrair_arvores.py

Lê a grade de terreno que o OpenMU (MIT) traz no repositório (Research/OpenMU, fora do nosso repositório) e grava
Client/Assets/Environment/Lorencia/arvores.json. A grade só diz onde não se anda; **não diz o que há em cada célula**.
A regra abaixo é a do Diretor (2026-12-05) aplicada a essa grade, e é hipótese até ele conferir no jogo:

  - árvore de folha larga (lor_arvore_a): o cerco, em volta de todo o mapa, na beira da massa bloqueada que encosta
    na borda;
  - árvore seca (lor_arvore_seca): os obstáculos pequenos e soltos dentro da área onde nascem os esqueletos;
  - pinheiro (lor_arvore_b): os obstáculos pequenos e soltos do resto do campo.

Na decisão #145 o cerco era de pinheiro e o campo de folha larga; o Diretor trocou os dois na #152.

Toda árvore fica numa célula que já é bloqueada: a colisão do servidor não muda.
"""
import json, os, random
from collections import deque

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
SRC = os.path.join(REPO, "Research", "OpenMU", "src", "Persistence", "Initialization", "Resources", "Terrain1.att")
OUT = os.path.join(REPO, "Client", "Assets", "Environment", "Lorencia", "arvores.json")

CITY = (94, 88, 174, 168)          # a cidade, o fosso e as pontes: nada daqui é árvore do campo
SKELETONS = (95, 168, 175, 244)    # área do Skeleton Warrior e do Lich (MonsterCatalog.LorenciaAreas): x1, y1, x2, y2
SMALL = 4                          # mancha solta de até 4 células = uma árvore
RING_ROWS = (1, 3)                 # distância, em células, da beira da massa da borda até cada fileira do cerco
RING_GAP = 3.2                     # distância mínima entre duas árvores do cerco, em tiles
FIELD_GAP = 3.0                    # distância mínima entre duas árvores soltas do campo, em tiles
TYPES = [
    {"nome": "lor_arvore_a", "arquivo": "res://Assets/Environment/Lorencia/Props/lor_arvore_a.glb", "variacao": 0.12,
     "afundar": 0.4, "colisao_raio": 0.4},   # as bases entram no chão (pedidos do Diretor, decisões #149 e #152)
    {"nome": "lor_arvore_b", "arquivo": "res://Assets/Environment/Lorencia/Props/lor_arvore_b.glb", "variacao": 0.15,
     "afundar": 0.2, "colisao_raio": 0.3},   # a raiz do pinheiro tem 0,5 m: sobra uns 0,3 m à vista
    {"nome": "lor_arvore_seca", "arquivo": "res://Assets/Environment/Lorencia/Props/lor_arvore_seca.glb", "variacao": 0.12,
     "afundar": 0.3, "colisao_raio": 0.4},   # colisao_raio: cilindro no tronco (m), do chão a 1,8 m
]


def inside(box, x, y):
    return box[0] <= x <= box[2] and box[1] <= y <= box[3]


def main():
    raw = open(SRC, "rb").read()[3:]
    blocked = lambda x, y: bool(raw[y * 256 + x] & 4)
    rng = random.Random(145)

    # manchas de células bloqueadas
    seen = set()
    comps = []
    for y in range(256):
        for x in range(256):
            if not blocked(x, y) or (x, y) in seen:
                continue
            q = deque([(x, y)])
            seen.add((x, y))
            cells = []
            while q:
                cx, cy = q.popleft()
                cells.append((cx, cy))
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    nx, ny = cx + dx, cy + dy
                    if 0 <= nx < 256 and 0 <= ny < 256 and blocked(nx, ny) and (nx, ny) not in seen:
                        seen.add((nx, ny))
                        q.append((nx, ny))
            comps.append(cells)

    trees = []       # [tipo, x, y, giro, escala], x e y em tiles contínuos (inteiro = canto do tile)
    count = [0, 0, 0]
    left_out = 0
    thinned = 0
    field = []

    def add(kind, x, y):
        var = TYPES[kind]["variacao"]
        trees.append([kind, round(x, 2), round(y, 2), rng.randrange(0, 360, 15), round(1.0 + rng.uniform(-var, var), 2)])
        count[kind] += 1

    border = set()
    for cells in comps:
        if any(x in (0, 255) or y in (0, 255) for x, y in cells):
            border.update(cells)
            continue
        if any(inside(CITY, x, y) for x, y in cells):
            continue
        if len(cells) > SMALL:
            left_out += 1
            continue
        cx = sum(c[0] for c in cells) / len(cells) + 0.5
        cy = sum(c[1] for c in cells) / len(cells) + 0.5
        # manchas soltas em fila (células em diagonal) dariam árvores coladas: fica uma a cada FIELD_GAP
        if any((ox - cx) ** 2 + (oy - cy) ** 2 < FIELD_GAP ** 2 for (ox, oy) in field):
            thinned += 1
            continue
        field.append((cx, cy))
        add(2 if inside(SKELETONS, int(cx), int(cy)) else 1, cx, cy)

    # o cerco: distância de cada célula da borda até o chão livre mais próximo
    dist = {}
    q = deque()
    for (x, y) in border:
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            nx, ny = x + dx, y + dy
            if 0 <= nx < 256 and 0 <= ny < 256 and not blocked(nx, ny):
                dist[(x, y)] = 1
                q.append((x, y))
                break
    while q:
        x, y = q.popleft()
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            n = (x + dx, y + dy)
            if n in border and n not in dist:
                dist[n] = dist[(x, y)] + 1
                q.append(n)
    cand = sorted(c for c, d in dist.items() if d in RING_ROWS and not inside(CITY, c[0], c[1]))
    rng.shuffle(cand)
    grid = {}
    for (x, y) in cand:
        px = x + 0.5 + rng.uniform(-0.3, 0.3)
        py = y + 0.5 + rng.uniform(-0.3, 0.3)
        gx, gy = int(px // RING_GAP), int(py // RING_GAP)
        near = False
        for ix in range(gx - 1, gx + 2):
            for iy in range(gy - 1, gy + 2):
                for (ox, oy) in grid.get((ix, iy), ()):
                    if (ox - px) ** 2 + (oy - py) ** 2 < RING_GAP ** 2:
                        near = True
        if near:
            continue
        grid.setdefault((gx, gy), []).append((px, py))
        add(0, px, py)

    trees.sort(key=lambda t: (t[0], t[2], t[1]))
    out = {
        "versao": 1,
        "origem": "Lugares tirados da grade de terreno do repositorio do OpenMU (MIT) por Tools/Lorencia/extrair_arvores.py, "
                  "com a regra do Diretor de 2026-12-05 (decisoes #145 e #152). A grade nao diz o que ha em cada celula: e hipotese.",
        "tipos": TYPES,
        "colunas": ["tipo", "x", "y", "giro", "escala"],
        "arvores": trees,
    }
    with open(OUT, "w", encoding="utf-8", newline="\n") as f:
        f.write(json.dumps(out, ensure_ascii=False, separators=(",", ":")).replace('"arvores":[', '"arvores":[\n').replace("],[", "],\n[") + "\n")
    print("folha larga=%d pinheiro=%d seca=%d total=%d | manchas maiores deixadas de fora=%d | coladas descartadas=%d | celulas da borda=%d" % (
        count[0], count[1], count[2], len(trees), left_out, thinned, len(border)))


main()
