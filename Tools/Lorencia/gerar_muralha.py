# -*- coding: utf-8 -*-
"""Distribui as peças do anel da muralha de Lorencia: trechos retos, cantos, portões e as quatro pontes
(decisões #159 e #161).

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

Emendas (decisão #161: nenhuma fresta entre as peças):
- A torre do portão e o canto afinam acima do pé. O trecho de muralha entra neles até passar da face mais recuada,
  medida no próprio modelo, altura por altura, mais MARGIN.
- Um trecho entra JOINT no trecho vizinho.
- A espessura do trecho é acertada pela fiada de baixo do corpo, não pela caixa do modelo (o contraforte é mais
  largo): assim a muralha encosta na borda da faixa da grade e não sobra tira de chão à vista.
- Cada torre de portão tem uma base de pedra, do fundo do fosso até o chão, com o contorno do próprio pé da torre
  (medido no modelo) um pouco encolhido: fica escondida debaixo do pé e não atravessa o piso da ponte.
- Cada ponte são dois módulos em fila, do fim de fora até a face de dentro das torres do portão: passa por baixo do
  arco. O comprimento de cada módulo é esticado para fechar essa medida.
"""
import json, math, os, struct, sys
import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gerar_colisao as g

TILE = g.TILE
ENV = g.ENV
WALL = "res://Assets/Environment/Lorencia/Props/lor_muralha_4.glb"
CORNER = "res://Assets/Environment/Lorencia/Props/lor_muralha_canto.glb"
GATE = "res://Assets/Environment/Lorencia/Props/lor_portao.glb"
BRIDGE = "res://Assets/Environment/Lorencia/Props/lor_ponte_modulo.glb"
# Os dois braseiros do parapeito oeste de cada módulo (decisão #177: tochas dos dois lados da ponte). Peça à parte, no
# mesmo espaço do módulo, tirada do próprio módulo por Tools/Lorencia/braseiros_da_ponte.py; o módulo não muda.
BRIDGE_BOWLS = "res://Assets/Environment/Lorencia/Props/lor_ponte_braseiros_oeste.glb"
SEGMENTS = 2          # trechos entre um canto e um portão
MARGIN = 0.25         # quanto o trecho passa da face mais recuada da torre ou do canto (m)
JOINT = 0.2           # quanto um trecho entra no vizinho (m)
WALL_TOP = 4.8        # altura da muralha (m): até aqui a emenda com a torre e o canto não pode ter fresta
WALL_BODY_TOP = 4.2   # altura do passadiço (m); acima dele só as ameias, que no canto têm vãos
PASSAGE = 2.2         # até onde a ponte entra por baixo do arco, a partir da borda do anel (tiles)
INNER = 0.2           # quanto a torre do portão passa da face de dentro da muralha (tiles)
FOOTING_SHRINK = 0.94 # a base de pedra da torre em relação ao contorno do pé (fica escondida debaixo dele)
FOOTING_POINTS = 10   # vértices do contorno da base
# A ponte, no espaço do módulo (m): o corpo vai de BRIDGE_BODY[0] a [1] no comprimento (z), o meio do corredor fica em
# BRIDGE_AXIS (x) e o piso em BRIDGE_FLOOR (y). Dois módulos em fila se sobrepõem BRIDGE_LAP; o de dentro fica
# BRIDGE_DROP mais baixo, para os pisos não brigarem.
BRIDGE_BODY = (-3.955, 3.815)
BRIDGE_AXIS = -0.40
BRIDGE_FLOOR = 2.56
BRIDGE_LAP = 0.18
BRIDGE_DROP = 0.005
# Onde cada ponte começa, do lado de fora (tiles contínuos): o fim do piso da ponte na grade (chao_cidade).
BRIDGE_OUTER = {"sul": 89.0, "norte": 167.0, "oeste": 96.0, "leste": 173.0}
# Altura do portão em relação ao modelo. Na proporção da imagem ele fica com 8,8 m, mais alto que a câmera do jogo
# (8,5 m acima do herói): a câmera entra na torre quando o herói passa. Com 0.7 fica com 6,2 m.
GATE_HEIGHT = 0.7
# O anel na grade (tiles; o intervalo [a, b) cobre os tiles a .. b-1). Conferido contra o bloqueio em check().
RING = {"x0": 111, "x1": 157, "y0": 105, "y1": 151}
OPEN_X = (132, 136)   # vão dos portões sul e norte
OPEN_Y = (126, 130)   # vão dos portões oeste e leste


def points(path):
    """Pontos espalhados pela casca do modelo (x leste, y altura, z sul), cerca de 400 por metro quadrado."""
    raw = open(g.res(path), "rb").read()
    jlen = struct.unpack("<I", raw[12:16])[0]
    doc = json.loads(raw[20:20 + jlen])
    blob = raw[28 + jlen:]
    rng = np.random.default_rng(1)
    out = []
    for mesh in doc["meshes"]:
        for prim in mesh["primitives"]:
            a = doc["accessors"][prim["attributes"]["POSITION"]]
            v = doc["bufferViews"][a["bufferView"]]
            assert v.get("byteStride", 12) == 12, path
            pos = np.frombuffer(blob, dtype="<f4", count=a["count"] * 3,
                                offset=v.get("byteOffset", 0) + a.get("byteOffset", 0)).reshape(-1, 3)
            ia = doc["accessors"][prim["indices"]]
            iv = doc["bufferViews"][ia["bufferView"]]
            idx = np.frombuffer(blob, dtype={5123: "<u2", 5125: "<u4"}[ia["componentType"]], count=ia["count"],
                                offset=iv.get("byteOffset", 0) + ia.get("byteOffset", 0)).reshape(-1, 3)
            p, q, r = pos[idx[:, 0]], pos[idx[:, 1]], pos[idx[:, 2]]
            area = 0.5 * np.linalg.norm(np.cross(q - p, r - p), axis=1)
            which = np.repeat(np.arange(len(idx)), np.maximum(3, (area * 400).astype(int)))
            u, w = rng.random(len(which)), rng.random(len(which))
            flip = u + w > 1
            u[flip], w[flip] = 1 - u[flip], 1 - w[flip]
            out.append(p[which] * u[:, None] + q[which] * w[:, None] + r[which] * (1 - u - w)[:, None])
            out.append(pos)
    return np.concatenate(out)


def recess(out, along, height, top, foot, lo, hi):
    """Quanto a face de uma torre recua do pé (m), no pior ponto entre 0,5 m e top, na faixa lo..hi da face.

    out = distância de cada ponto para fora (na direção de onde a muralha chega); along = posição ao longo da face
    (lo..hi é a faixa em que a muralha encosta); foot = onde o pé termina. Em cada fatia de altura e de largura vale o
    ponto mais para fora; o resultado é a fatia em que esse ponto fica mais para dentro: até ali a muralha tem de
    entrar para não sobrar fresta.
    """
    worst = 0.0
    h = 0.5
    while h < top:
        s = (height >= h) & (height < h + 0.25)
        b = lo
        while b + 0.25 <= hi + 1e-6:
            cell = s & (along >= b) & (along < b + 0.25)
            if cell.sum() > 8:
                worst = max(worst, foot - float(out[cell].max()))
            b += 0.25
        h += 0.25
    return worst


def outline(pts):
    """Contorno convexo de pontos no chão (x, z), no sentido anti-horário, reduzido a FOOTING_POINTS vértices.

    Tirar um vértice de um contorno convexo só o encolhe: o resultado nunca passa do contorno medido.
    """
    pts = sorted(set((round(float(p[0]), 3), round(float(p[1]), 3)) for p in pts))
    cross = lambda o, a, b: (a[0] - o[0]) * (b[1] - o[1]) - (a[1] - o[1]) * (b[0] - o[0])
    lower, upper = [], []
    for p in pts:
        while len(lower) >= 2 and cross(lower[-2], lower[-1], p) <= 0:
            lower.pop()
        lower.append(p)
    for p in reversed(pts):
        while len(upper) >= 2 and cross(upper[-2], upper[-1], p) <= 0:
            upper.pop()
        upper.append(p)
    hull = lower[:-1] + upper[:-1]
    while len(hull) > FOOTING_POINTS:
        areas = [abs(cross(hull[i - 1], hull[i], hull[(i + 1) % len(hull)])) for i in range(len(hull))]
        hull.pop(areas.index(min(areas)))
    return hull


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
    # o contorno de cada pé, rente ao chão (os primeiros 0,3 m do modelo), encolhido em torno do próprio meio
    gp = points(GATE)
    middle = (gap[0] + gap[1]) / 2.0
    soles = []
    for sign in (-1.0, 1.0):
        low = gp[(gp[:, 1] < 0.3) & (sign * (gp[:, 0] - middle) > 0)]
        hull = outline(low[:, [0, 2]])
        cx, cz = sum(p[0] for p in hull) / len(hull), sum(p[1] for p in hull) / len(hull)
        soles.append([(cx + (p[0] - cx) * FOOTING_SHRINK, cz + (p[1] - cz) * FOOTING_SHRINK) for p in hull])
    return {"vao": gap, "corpo_z": body_z, "corpo_x": body_x, "pes": feet, "solas": soles}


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

    wp = points(WALL)
    wall_len = float(wp[:, 0].max() - wp[:, 0].min())
    # a fiada de baixo do corpo, fora do contraforte (que fica na ponta +x e é mais largo)
    # o corpo, fora do contraforte (que fica na ponta +x e é mais largo), e o contraforte
    low = (wp[:, 0] < wp[:, 0].max() - 2.0) & (wp[:, 1] > 0.5) & (wp[:, 1] < 3.0)
    wall_body = float(np.abs(wp[low, 2]).max())                   # meia espessura do corpo
    wall_butt = float(np.abs(wp[wp[:, 1] > 0.5, 2]).max())        # meia espessura do contraforte
    print("muralha: %.2f m de comprimento; corpo com %.2f m de espessura e contraforte com %.2f" % (
        wall_len, 2 * wall_body, 2 * wall_butt))
    gm = gate_measure()
    gap = gm["vao"][1] - gm["vao"][0]
    scale = (OPEN_X[1] - OPEN_X[0]) * TILE / gap
    # quanto a torre do portão e o canto recuam do pé até a altura da muralha (medido no modelo)
    gp = points(GATE)
    gate_top = WALL_TOP / (scale * GATE_HEIGHT)
    back = 0.0
    for sign in (-1.0, 1.0):
        tower = sign * gp[:, 0] > max(abs(gm["vao"][0]), abs(gm["vao"][1])) + 0.3
        foot = float((sign * gp[tower & (gp[:, 1] < 0.5), 0]).max())
        # a faixa da face da torre em que a muralha encosta: de 0,4 a 2 tiles da face de dentro (+z do modelo)
        back = max(back, recess(sign * gp[tower, 0], gp[tower, 2], gp[tower, 1], gate_top, foot,
                                gm["corpo_z"][1] - 2.0 * TILE / scale, gm["corpo_z"][1] - 0.4 * TILE / scale))
    into_tower = (back * scale + MARGIN) / TILE
    cp = points(CORNER)
    back_c = 0.0
    for axis, other in ((0, 2), (2, 0)):
        for sign in (-1.0, 1.0):
            foot = float((sign * cp[cp[:, 1] < 0.5, axis]).max())
            back_c = max(back_c, recess(sign * cp[:, axis], cp[:, other], cp[:, 1], WALL_BODY_TOP, foot, -1.0, 1.0))
    into_corner = (back_c + MARGIN) / TILE
    print("emenda: a torre recua %.2f m do pé e o canto %.2f m; o trecho entra %.2f tile na torre e %.2f no canto" % (
        back * scale, back_c, into_tower, into_corner))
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
        # a base de pedra de cada torre: o contorno do pé, no lugar e no giro do portão
        for sole in gm["solas"]:
            footings.append([[round(v, 3) for v in to_tiles(tx, ty, *turn(p[0] * scale, p[1] * scale, deg))] for p in sole])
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
            if i > 0:
                s0 -= JOINT / TILE                               # entra no trecho de antes
            edge = outer if inward > 0 else outer + 1            # a face de fora, em tiles contínuos
            # o corpo fica rente à borda de fora da faixa e o contraforte rente à de dentro: a peça vai um pouco para
            # fora do meio da faixa (do lado de fora o contraforte passa da borda, por cima do fosso)
            half = n * TILE / 2.0
            thick = 2.0 * half / (wall_body + wall_butt)
            across = edge + inward * (n / 2.0 - (half - thick * wall_body) / TILE)
            mid = (s0 + s1) / 2.0
            tile = [mid, across] if along == "x" else [across, mid]
            pieces.append({"nome": "lor_muralha_%s_%d" % (name, i + 1), "arquivo": 0,
                           "tile": [round(tile[0], 3), round(tile[1], 3)], "giro": deg,
                           "escala": [round((s1 - s0) * TILE / wall_len, 4), 1, round(thick, 4)]})

    gs, gn, gw, ge = gates["sul"], gates["norte"], gates["oeste"], gates["leste"]
    west_x = lambda ends: min(e[0] for e in ends) + into_tower
    east_x = lambda ends: max(e[2] for e in ends) - into_tower
    south_y = lambda ends: min(e[1] for e in ends) + into_tower
    north_y = lambda ends: max(e[3] for e in ends) - into_tower
    cw, ce = RING["x0"] + 3 - into_corner, RING["x1"] - 3 + into_corner      # até onde os trechos entram nos cantos
    cs, cn = RING["y0"] + 3 - into_corner, RING["y1"] - 3 + into_corner
    # sul: ameias para o sul (giro 0); norte: giro 180; leste: giro 90; oeste: giro 270
    run("sul_oeste", "x", cw, west_x(gs), RING["y0"], +1, 0)
    run("sul_leste", "x", east_x(gs), ce, RING["y0"], +1, 0)
    run("norte_oeste", "x", cw, west_x(gn), RING["y1"] - 1, -1, 180)
    run("norte_leste", "x", east_x(gn), ce, RING["y1"] - 1, -1, 180)
    run("oeste_sul", "y", cs, south_y(gw), RING["x0"], +1, 270)
    run("oeste_norte", "y", north_y(gw), cn, RING["x0"], +1, 270)
    run("leste_sul", "y", cs, south_y(ge), RING["x1"] - 1, -1, 90)
    run("leste_norte", "y", north_y(ge), cn, RING["x1"] - 1, -1, 90)

    # As pontes: do fim de fora até a face de dentro das torres do portão (passam por baixo do arco).
    body = BRIDGE_BODY[1] - BRIDGE_BODY[0]
    holes = []

    def bridge(name, along, outer_end, inner_end, center):
        """Dois módulos em fila ao longo do eixo; center = meio do corredor, no outro eixo (tiles)."""
        lo, hi = min(outer_end, inner_end), max(outer_end, inner_end)
        length = (hi - lo) / 2.0 + BRIDGE_LAP / TILE             # de cada módulo, em tiles
        s = length * TILE / body
        for k, start in enumerate((lo, hi - length)):
            inner = (start == lo) == (inner_end < outer_end)     # este é o módulo do lado da cidade?
            y = -BRIDGE_FLOOR - (BRIDGE_DROP if inner else 0.0)
            if along == "y":   # giro 0: o comprimento (z do módulo) aponta para o sul
                tile = [center - BRIDGE_AXIS / TILE, start + BRIDGE_BODY[1] * s / TILE]
                deg = 0
            else:              # giro 90: o comprimento aponta para leste, e o +x do módulo para o norte
                tile = [start - BRIDGE_BODY[0] * s / TILE, center - BRIDGE_AXIS / TILE]
                deg = 90
            pieces.append({"nome": "lor_ponte_%s_%d" % (name, k + 1), "arquivo": 3,
                           "tile": [round(tile[0], 3), round(tile[1], 3)], "giro": deg, "y": round(y, 3),
                           "escala": [1, 1, round(s, 4)]})
            pieces.append(dict(pieces[-1], nome=pieces[-1]["nome"] + "_braseiros", arquivo=4))
        return s

    # a face de dentro das torres, sem passar de PASSAGE tiles da borda do anel
    inner_face = {"sul": min(max(e[3] for e in gs), RING["y0"] + PASSAGE), "norte": max(min(e[1] for e in gn), RING["y1"] - PASSAGE),
                  "oeste": min(max(e[2] for e in gw), RING["x0"] + PASSAGE), "leste": max(min(e[0] for e in ge), RING["x1"] - PASSAGE)}
    stretch = {}
    stretch["sul"] = bridge("sul", "y", BRIDGE_OUTER["sul"], inner_face["sul"], sum(OPEN_X) / 2.0)
    stretch["norte"] = bridge("norte", "y", BRIDGE_OUTER["norte"], inner_face["norte"], sum(OPEN_X) / 2.0)
    stretch["oeste"] = bridge("oeste", "x", BRIDGE_OUTER["oeste"], inner_face["oeste"], sum(OPEN_Y) / 2.0)
    stretch["leste"] = bridge("leste", "x", BRIDGE_OUTER["leste"], inner_face["leste"], sum(OPEN_Y) / 2.0)
    # Onde o piso é o da ponte (o chão da cidade não é desenhado; a colisão continua a da grade): o piso e os
    # parapeitos de cada ponte, e a passagem por dentro do anel, até onde o piso da ponte cobre o tile inteiro.
    holes += [[OPEN_X[0] - 1, int(BRIDGE_OUTER["sul"]), OPEN_X[1], RING["y0"] - 1],
              [OPEN_X[0], RING["y0"], OPEN_X[1] - 1, int(math.floor(inner_face["sul"])) - 1],
              [OPEN_X[0] - 1, RING["y1"], OPEN_X[1], int(BRIDGE_OUTER["norte"]) - 1],
              [OPEN_X[0], int(math.ceil(inner_face["norte"])), OPEN_X[1] - 1, RING["y1"] - 1],
              [int(BRIDGE_OUTER["oeste"]), OPEN_Y[0] - 1, RING["x0"] - 1, OPEN_Y[1]],
              [RING["x0"], OPEN_Y[0], int(math.floor(inner_face["oeste"])) - 1, OPEN_Y[1] - 1],
              [RING["x1"], OPEN_Y[0] - 1, int(BRIDGE_OUTER["leste"]) - 1, OPEN_Y[1]],
              [int(math.ceil(inner_face["leste"])), OPEN_Y[0], RING["x1"] - 1, OPEN_Y[1] - 1]]
    free = set()
    for v in block["volumes"]:
        if v["tipo"] not in ("parapeito",):
            for ty in range(v["tiles"][1], v["tiles"][3] + 1):
                for tx in range(v["tiles"][0], v["tiles"][2] + 1):
                    free.add((tx, ty))
    for h in holes[1::2]:                                         # a passagem tem de ser tile livre
        for ty in range(h[1], h[3] + 1):
            for tx in range(h[0], h[2] + 1):
                assert (tx, ty) not in free, "passagem sobre tile bloqueado %s" % ((tx, ty),)

    out = os.path.join(ENV, "muralha.json")
    with open(out, "w", encoding="utf-8", newline="\n") as f:
        f.write('{\n "versao": 2,\n "origem": "Anel da muralha de Lorencia e as quatro pontes (decisões #159 e #161): onde cada trecho, '
                'canto, portão e módulo de ponte fica. Posição em tiles contínuos, giro em graus, y em metros, escala [x, altura, z] '
                'no espaço da peça. Sapatas: a base de pedra de cada torre de portão, do fundo do fosso até o chão, como contorno '
                'convexo de pontos [x, y] em tiles. sem_chao: retângulos de tiles em que o piso é o da ponte (o chão não é desenhado e os volumes '
                'de dentro também não; a colisão continua a da grade). '
                'Gerado por Tools/Lorencia/gerar_muralha.py; não editar à mão.",\n')
        f.write(' "arquivos": %s,\n "pecas": [\n' % json.dumps([WALL, CORNER, GATE, BRIDGE, BRIDGE_BOWLS]))
        f.write(",\n".join("  " + json.dumps(p, ensure_ascii=False) for p in pieces))
        f.write('\n ],\n "sapatas": %s,\n "sem_chao": %s\n}\n' % (json.dumps(footings), json.dumps(holes)))
    n = [sum(1 for p in pieces if p["arquivo"] == i) for i in range(4)]
    print("muralha.json: %d trechos, %d cantos, %d portões, %d módulos de ponte, %d bases de portão" % (n[0], n[1], n[2], n[3], len(footings)))
    for name in ("sul", "norte", "oeste", "leste"):
        print("  ponte %s: de %.2f até %.2f (face de dentro do portão); cada módulo esticado %.0f%% no comprimento" % (
            name, BRIDGE_OUTER[name], inner_face[name], (stretch[name] - 1.0) * 100.0))
    for name, ends in gates.items():
        print("  portão %s: torres em tiles %s" % (name, ["x %.2f..%.2f y %.2f..%.2f" % (e[0], e[2], e[1], e[3]) for e in ends]))
    print("  corpo da torre do portão: %.2f tiles de fundo" % depth)
    for p in pieces:
        if p["arquivo"] == 0:
            print("  %-28s tile %-18s giro %3d escala %s" % (p["nome"], p["tile"], p["giro"], p["escala"]))


if __name__ == "__main__":
    main()
