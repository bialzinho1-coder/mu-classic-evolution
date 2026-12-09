# -*- coding: utf-8 -*-
"""Gera a grade de paredes do servidor para a Lorencia nova (DEC-139, etapa 4: promoção), sem abrir o Godot.

    python Tools/Lorencia/gerar_grade_servidor.py --saida C:/tmp/lorencia_promocao [--modo cena|original|cena+campo_atual]

Não escreve no projeto: recusa uma pasta de saída dentro de Server/ ou Client/. Quem troca o arquivo do servidor é o
pacote da promoção, depois do sim do Diretor.

Modos:
  cena               (padrão) O que Client/Tools/export_obstacles.gd gravaria se carregasse a cena da Lorencia nova
                     (Client/Tools/lorencia_piloto.gd) no lugar de lorencia.glb. Mesma célula (4 unidades lógicas =
                     0,48 m), mesma consulta (caixa de 80% da célula, de 0,6 a 1,6 m acima do chão) e as mesmas formas
                     de colisão da cena: os volumes de bloqueio.json (menos os de "sem_volumes", que viram as caixas de
                     <peça>.colisao.json), as caixas das peças e um cilindro por tronco de arvores.json. É a colisão que
                     o herói sente com a chave --lorencia-nova ligada (DEC-156: segue a grade do mapa original na janela
                     da cidade; fora dela, só os troncos).
  original           A grade de terreno do OpenMU (Research/OpenMU, MIT, fora do repositório), tile bloqueado (bit 4)
                     = 2 x 2 células, no mapa inteiro. Na janela da cidade é igual a "cena"; fora dela tem as massas de
                     borda e os obstáculos do campo que a cena nova ainda não desenha (etapa 5).
  cena+campo_atual   "cena" dentro da janela de bloqueio.json e a grade atual do servidor fora dela.

Grava na pasta: grade_lorencia_<modo>.bin (bits, o mesmo formato do servidor: i = gy * 512 + gx, bit i & 7 do byte
i >> 3), grade_lorencia_<modo>.b64 e MapObstacles.Data.<modo>.cs (o arquivo do servidor inteiro, com Noria e Devias
copiadas do atual sem mudança). Imprime as contas.
"""
import argparse, base64, json, math, os, re
import numpy as np

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
ENV = os.path.join(REPO, "Client", "Assets", "Environment", "Lorencia")
DATA_CS = os.path.join(REPO, "Server", "src", "MuClassicEvolution.Server.Persistence", "MapObstacles.Data.cs")
ATT = os.path.join(REPO, "Research", "OpenMU", "src", "Persistence", "Initialization", "Resources", "Terrain1.att")

UNITS_PER_TILE = 8
SCALE = 0.12                 # metros por unidade lógica
HALF = 122.88                # metade do mapa em metros (1024 unidades)
CELL = 4                     # export_obstacles.gd: CELL
GRID = 2048 // CELL          # 512
Q_HALF = CELL * 0.8 / 2.0    # meia caixa da consulta, em unidades (export_obstacles.gd: 80% da célula)
Q_Y = (0.6, 1.6)             # altura da caixa da consulta em metros (centro 1,1 m, 1 m de altura)
EPS = 1e-6


def res(path):
    return os.path.join(REPO, "Client", path.replace("res://", "").replace("/", os.sep))


def current_grids():
    """As grades do arquivo atual do servidor: {mapa: bytes}."""
    text = open(DATA_CS, encoding="utf-8").read()
    return {int(m.group(1)): base64.b64decode(m.group(2)) for m in re.finditer(r'\[(\d+)\]\s*=\s*"([A-Za-z0-9+/=]+)"', text)}


def to_array(bits):
    flat = np.unpackbits(np.frombuffer(bits, dtype=np.uint8), bitorder="little")[:GRID * GRID]
    return flat.reshape(GRID, GRID).astype(bool)       # [gy, gx]


def to_bits(arr):
    flat = arr.reshape(-1).astype(np.uint8)
    packed = np.packbits(flat, bitorder="little").tobytes()
    return packed + b"\x00"                              # export_obstacles.gd grava grid * grid / 8 + 1 bytes


CENTERS = np.arange(GRID) * CELL + CELL / 2.0


def mark_rect(arr, x0, y0, x1, y1):
    """Marca as células cuja caixa de consulta entra no retângulo [x0, x1] x [y0, y1] (unidades lógicas)."""
    cols = (CENTERS + Q_HALF > x0 + EPS) & (CENTERS - Q_HALF < x1 - EPS)
    rows = (CENTERS + Q_HALF > y0 + EPS) & (CENTERS - Q_HALF < y1 - EPS)
    arr[np.ix_(rows, cols)] = True


def mark_circle(arr, cx, cy, r, near):
    """Marca as células cuja caixa de consulta toca o círculo; conta as que ficam a menos de 0,05 m do limite."""
    g0, g1 = int((cx - r) // CELL) - 1, int((cx + r) // CELL) + 2
    h0, h1 = int((cy - r) // CELL) - 1, int((cy + r) // CELL) + 2
    for gy in range(max(h0, 0), min(h1, GRID)):
        for gx in range(max(g0, 0), min(g1, GRID)):
            dx = max(abs(cx - CENTERS[gx]) - Q_HALF, 0.0)
            dy = max(abs(cy - CENTERS[gy]) - Q_HALF, 0.0)
            d = math.hypot(dx, dy)
            if d < r - EPS:
                arr[gy, gx] = True
            if abs(d - r) < 0.05 / SCALE:
                near.add((gx, gy))


def scene_grid():
    layout = json.load(open(os.path.join(ENV, "piloto.json"), encoding="utf-8"))
    block = json.load(open(os.path.join(ENV, "bloqueio.json"), encoding="utf-8"))
    skip = set(layout.get("sem_volumes", []))
    holes = layout.get("sem_chao", [])
    arr = np.zeros((GRID, GRID), dtype=bool)
    near = set()
    stats = {"volumes": 0, "caixas": 0, "troncos": 0}

    def inside_any(t):
        return any(t[0] >= h[0] and t[2] <= h[2] and t[1] >= h[1] and t[3] <= h[3] for h in holes)

    # lorencia_piloto.gd, "Colisão": volumes do bloqueio (o fosso também), menos os que a peça substitui.
    for v in block["volumes"]:
        t = v["tiles"]
        if v["tipo"] != "entorno" and (v["id"] in skip or inside_any(t)):
            continue
        mark_rect(arr, t[0] * UNITS_PER_TILE, t[1] * UNITS_PER_TILE, (t[2] + 1) * UNITS_PER_TILE, (t[3] + 1) * UNITS_PER_TILE)
        stats["volumes"] += 1

    # As caixas de cada peça (pecas de piloto.json e dos lugares), no espaço da peça.
    pieces = list(layout.get("pecas", []))
    for place in layout.get("lugares", []):
        pieces += json.load(open(res(place), encoding="utf-8")).get("pecas", [])
    for p in pieces:
        side = os.path.splitext(res(p["arquivo"]))[0] + ".colisao.json"
        if not os.path.exists(side):
            continue
        assert float(p.get("giro", 0)) == 0.0, "peça girada: a colisão em caixas não gira (lorencia_piloto.gd)"
        col = json.load(open(side, encoding="utf-8"))
        px = float(p["tile"][0]) * 0.96 - HALF
        pz = -(float(p["tile"][1]) * 0.96 - HALF)
        base = float(p.get("y", 0.0)) + float(col.get("piso", 0.0))
        top = base + float(col.get("altura", 1.8))
        if top <= Q_Y[0] or base >= Q_Y[1]:
            continue
        for c in col["caixas"]:
            wx0, wx1 = px + c[0], px + c[2]
            wz0, wz1 = pz + c[1], pz + c[3]
            lx0, lx1 = (wx0 + HALF) / SCALE, (wx1 + HALF) / SCALE
            ly0, ly1 = (-wz1 + HALF) / SCALE, (-wz0 + HALF) / SCALE
            mark_rect(arr, lx0, ly0, lx1, ly1)
            stats["caixas"] += 1

    # Um cilindro por tronco (do chão a 1,8 m: cobre a faixa da consulta).
    trees = json.load(open(res(layout["arvores"]), encoding="utf-8"))
    radius = [float(t.get("colisao_raio", 0.0)) for t in trees["tipos"]]
    for a in trees["arvores"]:
        r = radius[int(a[0])] * float(a[4])
        if r <= 0:
            continue
        mark_circle(arr, float(a[1]) * UNITS_PER_TILE, float(a[2]) * UNITS_PER_TILE, r / SCALE, near)
        stats["troncos"] += 1
    return arr, block["janela"], near, stats


def original_grid():
    raw = open(ATT, "rb").read()[3:]
    tiles = np.frombuffer(raw[:256 * 256], dtype=np.uint8).reshape(256, 256)   # [ty, tx]
    blocked = (tiles & 4) != 0
    return np.repeat(np.repeat(blocked, 2, axis=0), 2, axis=1)


def write_cs(path, grids):
    lines = ["        [%d] = \"%s\"," % (k, base64.b64encode(grids[k]).decode("ascii")) for k in sorted(grids)]
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write("// Gerado por Client/Tools/export_obstacles.gd (decisão #109) — não editar à mão.\n")
        f.write("using System.Collections.Generic;\n\nnamespace MuClassicEvolution.Server.Persistence;\n\npublic static partial class MapObstacles\n{\n")
        f.write("    private static readonly Dictionary<int, string> Data = new()\n    {\n")
        f.write("\n".join(lines))
        f.write("\n    };\n}\n")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--saida", required=True)
    ap.add_argument("--modo", default="cena", choices=["cena", "original", "cena+campo_atual"])
    args = ap.parse_args()
    out = os.path.abspath(args.saida)
    for forbidden in (os.path.join(REPO, "Server"), os.path.join(REPO, "Client")):
        if os.path.normcase(out).startswith(os.path.normcase(forbidden)):
            raise SystemExit("recusado: a saída não pode ficar dentro de %s (a troca é do pacote da promoção)" % forbidden)
    os.makedirs(out, exist_ok=True)

    current = current_grids()
    old = to_array(current[1])
    scene, win, near, stats = scene_grid()
    if args.modo == "cena":
        new = scene
    elif args.modo == "original":
        new = original_grid()
    else:
        new = old.copy()
        c0, r0 = win[0] * 2, win[1] * 2
        c1, r1 = (win[2] + 1) * 2, (win[3] + 1) * 2
        new[r0:r1, c0:c1] = scene[r0:r1, c0:c1]

    tag = args.modo.replace("+", "_")
    bits = to_bits(new)
    open(os.path.join(out, "grade_lorencia_%s.bin" % tag), "wb").write(bits)
    open(os.path.join(out, "grade_lorencia_%s.b64" % tag), "w").write(base64.b64encode(bits).decode("ascii"))
    grids = dict(current)
    grids[1] = bits
    write_cs(os.path.join(out, "MapObstacles.Data.%s.cs" % tag), grids)

    print("modo %s: %d células bloqueadas de %d (%.2f%%); a atual tem %d" % (
        args.modo, int(new.sum()), GRID * GRID, 100.0 * new.sum() / (GRID * GRID), int(old.sum())))
    print("  formas da cena: %(volumes)d volumes, %(caixas)d caixas de peça, %(troncos)d troncos" % stats)
    if args.modo != "original":
        print("  células de tronco a menos de 0,05 m do limite da consulta (o Godot pode decidir diferente): %d" % len(near))
    print("  Noria e Devias copiadas sem mudança: %s" % (current[2] == grids[2] and current[3] == grids[3]))
    print("  -> %s" % out)


if __name__ == "__main__":
    main()
