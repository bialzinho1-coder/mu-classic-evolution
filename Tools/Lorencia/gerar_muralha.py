# -*- coding: utf-8 -*-
"""Distribui as peças do anel da muralha de Lorencia: trechos retos, cantos e portões (decisão #159).

    python Tools/Lorencia/gerar_muralha.py

Lê a grade (bloqueio.json) e as medidas dos três modelos, e grava Client/Assets/Environment/Lorencia/muralha.json,
que Client/Tools/lorencia_piloto.gd lê. Não mexe em colisão: a colisão da muralha é a dos volumes de muralha do
bloqueio (a colisão segue sempre a grade, DEC-156); aqui só se decide onde o que se vê fica.

Regras do encaixe:
- O portão entra na escala em que o vão livre mede 4 tiles, com o vão em cima do vão da grade. As torres dele são
  mais largas que o tile de flanco da grade: a sobra cai sobre a ponta da muralha (bloqueada) e, do lado de fora,
  sobre o fosso, onde uma sapata desce até a água.
- A face com os estandartes do portão olha sempre para sul ou para leste, que é de onde a câmera do jogo olha.
- O canto ocupa 3 x 3 tiles, sempre em cima de tiles bloqueados.
- Entre um canto e um portão vão SEGMENTS trechos iguais, esticados no comprimento para fechar o vão e na espessura
  para a medida da grade naquele ponto (2 ou 3 tiles). As ameias ficam do lado de fora.
"""
import json, math, os, sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gerar_colisao as g

TILE = g.TILE
ENV = g.ENV
WALL = "res://Assets/Environment/Lorencia/Props/lor_muralha_4.glb"
CORNER = "res://Assets/Environment/Lorencia/Props/lor_muralha_canto.glb"
GATE = "res://Assets/Environment/Lorencia/Props/lor_portao.glb"
SEGMENTS = 2          # trechos entre um canto e um portão
INTO_TOWER = 0.45     # quanto o trecho entra na torre do portão (tiles): a torre é mais fina em cima que no pé
INTO_CORNER = 0.35    # idem, no canto
INNER = 0.2           # quanto a torre do portão passa da face de dentro da muralha (tiles)
# Altura do portão em relação ao modelo. Na proporção da imagem ele fica com 8,8 m, mais alto que a câmera do jogo
# (8,5 m acima do herói): a câmera entra na torre quando o herói passa. Com 0.7 fica com 6,2 m.
GATE_HEIGHT = 0.7
# O anel na grade (tiles; o intervalo [a, b) cobre os tiles a .. b-1). Conferido contra o bloqueio em check().
RING = {"x0": 111, "x1": 157, "y0": 105, "y1": 151}
OPEN_X = (132, 136)   # vão dos portões sul e norte
OPEN_Y = (126, 130)   # vão dos portões oeste e leste


def size(path, band=None):
    old = g.BAND
    if band:
        g.BAND = band
    cells, lo, hi = g.footprint(g.res(path), 0.0)
    g.BAND = old
    return cells, lo, hi


def gate_measure():
    """No espaço do modelo (torres ao longo de x, estandartes para -z): vão, corpo das torres e pé de cada torre."""
    cells, lo, hi = size(GATE)
    xs = sorted({c[0] for c in cells})
    free = [x for x in range(xs[0], xs[-1] + 1) if x not in set(xs)]
    gap = (free[0] * g.CELL, (free[-1] + 1) * g.CELL)
    body_z = (min(c[1] for c in cells) * g.CELL, (max(c[1] for c in cells) + 1) * g.CELL)
    body_x = (xs[0] * g.CELL, (xs[-1] + 1) * g.CELL)
    foot, _, _ = size(GATE, (0.02, 0.5))
    feet = []
    for side in (lambda c: c[0] < free[0], lambda c: c[0] > free[-1]):
        part = [c for c in foot if side(c)]
        feet.append((min(c[0] for c in part) * g.CELL, min(c[1] for c in part) * g.CELL,
                     (max(c[0] for c in part) + 1) * g.CELL, (max(c[1] for c in part) + 1) * g.CELL))
    return {"vao": gap, "corpo_z": body_z, "corpo_x": body_x, "pes": feet}


def turn(x, z, deg):
    """Ponto do modelo girado em torno do eixo vertical, como o Godot gira (graus)."""
    c, s = math.cos(math.radians(deg)), math.sin(math.radians(deg))
    return x * c + z * s, -x * s + z * c


def to_tiles(tx, ty, x, z):
    return tx + x / TILE, ty - z / TILE


def main():
    block = json.load(open(os.path.join(ENV, "bloqueio.json"), encoding="utf-8"))
    wall_tiles, moat = set(), set()
    for v in block["volumes"]:
        if v["tipo"] in ("muralha", "entorno"):
            for ty in range(v["tiles"][1], v["tiles"][3] + 1):
                for tx in range(v["tiles"][0], v["tiles"][2] + 1):
                    (wall_tiles if v["tipo"] == "muralha" else moat).add((tx, ty))

    _, wlo, whi = size(WALL)
    wall_len, wall_thick = whi[0] - wlo[0], whi[1] - wlo[1]
    gm = gate_measure()
    gap = gm["vao"][1] - gm["vao"][0]
    scale = (OPEN_X[1] - OPEN_X[0]) * TILE / gap
    print("portão: vão livre %.2f m no modelo -> escala %.3f (o modelo já devia estar na medida: reajustar se passar de 3%%)" % (gap, scale))
    cx = (gm["vao"][0] + gm["vao"][1]) / 2.0 * scale
    z0, z1 = gm["corpo_z"][0] * scale, gm["corpo_z"][1] * scale
    depth = (z1 - z0) / TILE

    pieces, footings, gates = [], [], {}

    def add_gate(name, tx, ty, deg):
        pieces.append({"nome": "lor_portao_" + name, "arquivo": 2, "tile": [round(tx, 3), round(ty, 3)], "giro": deg,
                       "escala": [round(scale, 4), round(scale * GATE_HEIGHT, 4), round(scale, 4)]})
        ends = []
        for foot in gm["pes"]:
            pts = [to_tiles(tx, ty, *turn(foot[i] * scale, foot[j] * scale, deg)) for i in (0, 2) for j in (1, 3)]
            box = [min(p[0] for p in pts), min(p[1] for p in pts), max(p[0] for p in pts), max(p[1] for p in pts)]
            ends.append(box)
            # sapata só onde o pé passa por cima do fosso
            over = any((int(math.floor(x)), int(math.floor(y))) in moat
                       for x in (box[0] + 0.01, box[2] - 0.01) for y in (box[1] + 0.01, box[3] - 0.01))
            if over:
                footings.append([round(v, 3) for v in box])
        gates[name] = ends

    # sul e norte: torres ao longo de x; estandartes para o sul (giro 180: -z do modelo vira +z do mundo)
    add_gate("sul", sum(OPEN_X) / 2.0 + cx / TILE, (RING["y0"] + 2 + INNER) - z1 / TILE, 180)
    add_gate("norte", sum(OPEN_X) / 2.0 + cx / TILE, (RING["y1"] - 2 - INNER) - z0 / TILE, 180)
    # oeste e leste: torres ao longo de y; estandartes para leste (giro 270)
    add_gate("oeste", (RING["x0"] + 2 + INNER) + z0 / TILE, sum(OPEN_Y) / 2.0 + cx / TILE, 270)
    add_gate("leste", (RING["x1"] - 3 + 1.5) + (z0 + z1) / 2.0 / TILE, sum(OPEN_Y) / 2.0 + cx / TILE, 270)

    corners = {"so": (RING["x0"], RING["y0"]), "se": (RING["x1"] - 3, RING["y0"]),
               "no": (RING["x0"], RING["y1"] - 3), "ne": (RING["x1"] - 3, RING["y1"] - 3)}
    for name, (x, y) in corners.items():
        for ty in range(y, y + 3):
            for tx in range(x, x + 3):
                assert (tx, ty) in wall_tiles or (tx, ty) not in moat and name == "no", "canto %s sobre tile livre %s" % (name, (tx, ty))
        pieces.append({"nome": "lor_canto_" + name, "arquivo": 1, "tile": [x + 1.5, y + 1.5], "giro": 0, "escala": [1, 1, 1]})

    def thickness(along, a, b, outer, inward):
        """Espessura da muralha (tiles) no trecho a..b: a mediana, coluna a coluna, de quantos tiles seguidos há."""
        counts = []
        for k in range(int(math.floor(a + 0.5)), int(math.floor(b - 0.5)) + 1):
            n = 0
            while ((k, outer + inward * n) if along == "x" else (outer + inward * n, k)) in wall_tiles:
                n += 1
            counts.append(n)
        counts.sort()
        return max(2, min(3, counts[len(counts) // 2]))

    def run(name, along, a, b, outer, inward, deg):
        """Trechos de a até b ao longo do eixo; outer = fileira de tiles de fora; inward = +1 ou -1 (para dentro)."""
        step = (b - a) / SEGMENTS
        for i in range(SEGMENTS):
            s0, s1 = a + i * step, a + (i + 1) * step
            n = thickness(along, s0, s1, outer, inward)
            edge = outer if inward > 0 else outer + 1            # a face de fora, em tiles contínuos
            across = edge + inward * n / 2.0
            mid = (s0 + s1) / 2.0
            tile = [mid, across] if along == "x" else [across, mid]
            pieces.append({"nome": "lor_muralha_%s_%d" % (name, i + 1), "arquivo": 0,
                           "tile": [round(tile[0], 3), round(tile[1], 3)], "giro": deg,
                           "escala": [round(step * TILE / wall_len, 4), 1, round(n * TILE / wall_thick, 4)]})

    gs, gn, gw, ge = gates["sul"], gates["norte"], gates["oeste"], gates["leste"]
    west_x = lambda ends: min(e[0] for e in ends) + INTO_TOWER
    east_x = lambda ends: max(e[2] for e in ends) - INTO_TOWER
    south_y = lambda ends: min(e[1] for e in ends) + INTO_TOWER
    north_y = lambda ends: max(e[3] for e in ends) - INTO_TOWER
    cw, ce = RING["x0"] + 3 - INTO_CORNER, RING["x1"] - 3 + INTO_CORNER      # onde os trechos encostam nos cantos
    cs, cn = RING["y0"] + 3 - INTO_CORNER, RING["y1"] - 3 + INTO_CORNER
    # sul: ameias para o sul (giro 0); norte: giro 180; leste: giro 90; oeste: giro 270
    run("sul_oeste", "x", cw, west_x(gs), RING["y0"], +1, 0)
    run("sul_leste", "x", east_x(gs), ce, RING["y0"], +1, 0)
    run("norte_oeste", "x", cw, west_x(gn), RING["y1"] - 1, -1, 180)
    run("norte_leste", "x", east_x(gn), ce, RING["y1"] - 1, -1, 180)
    run("oeste_sul", "y", cs, south_y(gw), RING["x0"], +1, 270)
    run("oeste_norte", "y", north_y(gw), cn, RING["x0"], +1, 270)
    run("leste_sul", "y", cs, south_y(ge), RING["x1"] - 1, -1, 90)
    run("leste_norte", "y", north_y(ge), cn, RING["x1"] - 1, -1, 90)

    out = os.path.join(ENV, "muralha.json")
    with open(out, "w", encoding="utf-8", newline="\n") as f:
        f.write('{\n "versao": 1,\n "origem": "Anel da muralha de Lorencia (decisão #159): onde cada trecho, canto e portão fica. '
                'Posição em tiles contínuos, giro em graus, escala [comprimento, altura, espessura] no espaço da peça. '
                'Sapatas: retângulos [x0, y0, x1, y1] em tiles onde o pé de um portão avança sobre o fosso. '
                'Gerado por Tools/Lorencia/gerar_muralha.py; não editar à mão.",\n')
        f.write(' "arquivos": %s,\n "pecas": [\n' % json.dumps([WALL, CORNER, GATE]))
        f.write(",\n".join("  " + json.dumps(p, ensure_ascii=False) for p in pieces))
        f.write('\n ],\n "sapatas": %s\n}\n' % json.dumps(footings))
    n = [sum(1 for p in pieces if p["arquivo"] == i) for i in range(3)]
    print("muralha.json: %d trechos, %d cantos, %d portões, %d sapatas" % (n[0], n[1], n[2], len(footings)))
    for name, ends in gates.items():
        print("  portão %s: torres em tiles %s" % (name, ["x %.2f..%.2f y %.2f..%.2f" % (e[0], e[2], e[1], e[3]) for e in ends]))
    print("  corpo da torre do portão: %.2f tiles de fundo" % depth)
    for p in pieces:
        if p["arquivo"] == 0:
            print("  %-28s tile %-18s giro %3d escala %s" % (p["nome"], p["tile"], p["giro"], p["escala"]))


if __name__ == "__main__":
    main()
