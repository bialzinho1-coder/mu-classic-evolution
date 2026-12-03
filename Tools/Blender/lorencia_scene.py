"""
Decisão #119: cenário 3D de Lorencia em tamanho real (256 × 256 tiles do original), montado por código — arte própria.

A disposição segue o original (OpenMU, licença MIT, e o que se sabe do mapa): a cidade murada no meio com a praça e a fonte,
os NPCs nas casas certas, as quatro entradas da muralha com os guardas, a estrada pra Devias (oeste), pra Noria (canto de
cima, à direita) e pro Dungeon (cemitério ao norte), o campo dos Bull Fighters ao sul, a floresta das aranhas a leste, o
campo dos Hounds a oeste e o canto dos Giants. Nada vem dos arquivos do jogo original.

Coordenadas: 1 tile = 8 unidades lógicas = 0,96 m. No Blender (Z pra cima) o x e o y do mapa são o X e o Y daqui — o glTF
vira (X, Z, −Y) no Godot, que é o que o cliente usa nos mapas fiéis (o y do mapa vai pro −Z, decisão #117).

Rodar dentro do Blender (cena própria, "LorenciaReal"):  exec(open(r"C:/MUClassicEvolution/Tools/Blender/lorencia_scene.py").read())
Gera Client/Assets/Environment/lorencia.glb e a foto de cima pro minimapa (Client/Assets/Maps/lorencia_map.png).
"""
import math
import random

import bmesh
import bpy
from mathutils import Matrix, Vector

ROOT = "C:/MUClassicEvolution/"
GLB = ROOT + "Client/Assets/Environment/lorencia.glb"
PHOTO = ROOT + "Client/Assets/Maps/lorencia_map.png"  # foto de cima pro minimapa (linha 0 = y 0, como o cliente desenha)
SCENE = "LorenciaReal"
UNIT = 0.12            # metros por unidade lógica
TILE = 8 * UNIT        # 0,96 m
HALF = 1024 * UNIT     # meio mapa (122,88 m)

# Áreas do original (tiles) — as mesmas do servidor (MapCatalog/MonsterCatalog/MapTravelRules).
TOWN = (95, 89, 172, 147)                 # cidade (zona segura)
GATES_TOWN = {"S": (131, 89), "N": (131, 148), "W": (95, 127), "E": (173, 125)}
EXIT_DEVIAS = (5, 38, 6, 41)
EXIT_NORIA = (213, 246, 217, 247)
EXIT_DUNGEON = (121, 232, 123, 233)
NPCS = [(116, 141), (123, 135), (118, 113), (146, 110), (147, 145), (128, 120), (138, 131), (150, 120)]
SPAWN = (133, 118, 151, 135)


def M(tx, ty):
    """Tile (pode ser fracionário: 131.5 = meio entre dois) → metros, no meio do tile."""
    return ((tx * 8 + 4) * UNIT - HALF, (ty * 8 + 4) * UNIT - HALF)


def edge(t):
    """Borda inicial do tile t, em metros."""
    return t * 8 * UNIT - HALF


# ---------------------------------------------------------------------------------------------------------------------
# Materiais: um objeto por material no fim (como os outros cenários). "-col" = o Godot gera colisão.
MATS = {
    "Grass": ((0.30, 0.42, 0.20), 1.0, True),
    "GrassFar": ((0.27, 0.37, 0.19), 1.0, False),
    "Meadow": ((0.36, 0.46, 0.22), 1.0, False),
    "Dirt": ((0.46, 0.37, 0.26), 1.0, False),
    "Paving": ((0.36, 0.34, 0.31), 0.95, False),  # #122: mais escuro (a praça ficava clara demais)
    "GraveSoil": ((0.27, 0.25, 0.21), 1.0, False),
    "Stone": ((0.47, 0.45, 0.41), 0.9, True),
    "StoneDark": ((0.34, 0.33, 0.32), 0.9, True),
    # Pedra só visual, no alto (arcos dos portões, ameias, verga da cripta): sem colisão, pro clique passar por baixo dela.
    "StoneTop": ((0.47, 0.45, 0.41), 0.9, False),
    "StoneDarkTop": ((0.34, 0.33, 0.32), 0.9, False),
    "Plaster": ((0.80, 0.74, 0.63), 0.95, True),
    "Wood": ((0.43, 0.28, 0.16), 0.85, True),
    "WoodTrim": ((0.30, 0.19, 0.11), 0.85, False),
    "RoofTile": ((0.63, 0.25, 0.16), 0.8, False),
    "RoofSlate": ((0.26, 0.29, 0.35), 0.8, False),
    "Bark": ((0.33, 0.23, 0.15), 1.0, True),
    "Leaves": ((0.21, 0.39, 0.16), 1.0, False),
    "LeavesDark": ((0.15, 0.30, 0.13), 1.0, False),
    "Rock": ((0.46, 0.44, 0.41), 1.0, True),
    "Mountain": ((0.40, 0.38, 0.35), 1.0, False),
    "Water": ((0.15, 0.31, 0.42), 0.15, False),
    "Iron": ((0.16, 0.16, 0.17), 0.6, False),
    "LampLight": ((1.0, 0.82, 0.48), 0.5, False),
    "Void": ((0.02, 0.02, 0.03), 1.0, False),
}


class Builder:
    def __init__(self):
        self.bm = {name: bmesh.new() for name in MATS}

    def _add(self, mat, geom_fn, matrix):
        bm = self.bm[mat]
        created = geom_fn(bm)  # as operações de criação devolvem os vértices novos
        bmesh.ops.transform(bm, matrix=matrix, verts=created["verts"])

    def box(self, mat, x, y, z, sx, sy, sz, rot=0.0):
        """Caixa com a base em z (centro em x, y), tamanho sx × sy × sz, girada rot rad em volta do Z."""
        m = Matrix.Translation((x, y, z + sz / 2)) @ Matrix.Rotation(rot, 4, "Z") @ Matrix.Diagonal((sx, sy, sz, 1))
        self._add(mat, lambda bm: bmesh.ops.create_cube(bm, size=1.0), m)

    def cyl(self, mat, x, y, z, r1, r2, h, seg=8, rot=0.0):
        m = Matrix.Translation((x, y, z + h / 2)) @ Matrix.Rotation(rot, 4, "Z")
        self._add(mat, lambda bm: bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r1, radius2=r2, depth=h), m)

    def blob(self, mat, x, y, z, sx, sy, sz, subdiv=1, rot=0.0):
        m = Matrix.Translation((x, y, z)) @ Matrix.Rotation(rot, 4, "Z") @ Matrix.Diagonal((sx, sy, sz, 1))
        self._add(mat, lambda bm: bmesh.ops.create_icosphere(bm, subdivisions=subdiv, radius=1.0), m)

    def flat(self, mat, x0, y0, x1, y1, z):
        """Retângulo fino no chão (sem altura), de (x0, y0) a (x1, y1) em metros."""
        self.box(mat, (x0 + x1) / 2, (y0 + y1) / 2, z, abs(x1 - x0), abs(y1 - y0), 0.02)

    def disc(self, mat, x, y, r, z, seg=24):
        self.cyl(mat, x, y, z, r, r, 0.02, seg)

    def strip(self, mat, pts, width, z):
        """Estrada: segmentos retos entre os pontos (metros), com um disco em cada curva."""
        for (ax, ay), (bx, by) in zip(pts, pts[1:]):
            length = math.hypot(bx - ax, by - ay)
            self.box(mat, (ax + bx) / 2, (ay + by) / 2, z, length, width, 0.02, math.atan2(by - ay, bx - ax))
        for (px, py) in pts:
            self.disc(mat, px, py, width / 2, z, 12)


def material(name):
    color, rough, _ = MATS[name]
    color = tuple(c ** 2.2 for c in color)  # as cores acima estão em sRGB (como se escolhe na tela); o Blender guarda linear
    mat = bpy.data.materials.get("Lor" + name) or bpy.data.materials.new("Lor" + name)
    mat.use_nodes = True
    bsdf = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Base Color"].default_value = (*color, 1)
    bsdf.inputs["Roughness"].default_value = rough
    if name == "LampLight":
        bsdf.inputs["Emission Color"].default_value = (*color, 1)
        bsdf.inputs["Emission Strength"].default_value = 3.0
    mat.diffuse_color = (*color, 1)
    return mat


# ---------------------------------------------------------------------------------------------------------------------
def dist_seg(p, a, b):
    ax, ay = a
    bx, by = b
    px, py = p
    dx, dy = bx - ax, by - ay
    t = max(0.0, min(1.0, ((px - ax) * dx + (py - ay) * dy) / (dx * dx + dy * dy or 1)))
    return math.hypot(px - ax - t * dx, py - ay - t * dy)


def build(b: Builder):
    rnd = random.Random(119)
    size = 2048 * UNIT

    # Chão: o mapa (com colisão) e uma borda larga de fora (só visual), com as montanhas.
    b.box("Grass", 0, 0, -0.5, size, size, 0.5)
    far = 80.0
    for sx, sy, w, h in [(0, HALF + far / 2, size + 2 * far, far), (0, -HALF - far / 2, size + 2 * far, far),
                         (HALF + far / 2, 0, far, size), (-HALF - far / 2, 0, far, size)]:
        b.box("GrassFar", sx, sy, -0.52, w, h, 0.5)

    # ---- Estradas (pontos em tiles) — calçada dentro da cidade, terra fora.
    roads = {
        "devias": [(95, 127), (80, 124), (62, 112), (42, 84), (24, 56), (12, 42), (4, 40)],
        "noria": [(173, 125), (188, 132), (200, 158), (206, 190), (212, 222), (215, 240), (215, 250)],
        "dungeon": [(131, 148), (130, 165), (126, 190), (123, 212), (122, 230)],
        "south": [(131, 89), (134, 72), (148, 54), (170, 40), (196, 34)],
    }
    road_pts_m = {k: [M(*p) for p in v] for k, v in roads.items()}
    for pts in road_pts_m.values():
        b.strip("Dirt", pts, 4.2, 0.0)

    def near_road(p, margin):
        return any(dist_seg(p, a, c) < margin for pts in road_pts_m.values() for a, c in zip(pts, pts[1:]))

    # ---- Cidade
    tx0, ty0, tx1, ty1 = TOWN
    wx0, wy0, wx1, wy1 = edge(tx0), edge(ty0), edge(tx1 + 1), edge(ty1 + 1)
    b.flat("Paving", wx0, wy0, wx1, wy1, 0.0)
    cx, cy = M(135, 127)  # fonte no centro da cidade do original
    b.disc("Stone", cx, cy, 15.5, 0.01, 40)  # praça
    for name, (gx, gy) in GATES_TOWN.items():
        b.strip("Stone", [M(gx, gy), (cx, cy)], 5.0, 0.012)

    wall_h, wall_t, open_half = 4.2, 1.3, 4.6
    def wall_x(y, xa, xb):  # muro horizontal
        if xb - xa > 0.1:
            b.box("Stone", (xa + xb) / 2, y, 0, xb - xa, wall_t, wall_h)
            for x in frange(xa + 1.2, xb - 1.0, 2.4):  # ameias
                b.box("StoneTop", x, y, wall_h, 1.0, wall_t, 0.7)

    def wall_y(x, ya, yb):  # muro vertical
        if yb - ya > 0.1:
            b.box("Stone", x, (ya + yb) / 2, 0, wall_t, yb - ya, wall_h)
            for y in frange(ya + 1.2, yb - 1.0, 2.4):
                b.box("StoneTop", x, y, wall_h, wall_t, 1.0, 0.7)

    sgx, _ = M(*GATES_TOWN["S"])
    ngx, _ = M(*GATES_TOWN["N"])
    _, wgy = M(*GATES_TOWN["W"])
    _, egy = M(*GATES_TOWN["E"])
    wall_x(wy0, wx0, sgx - open_half); wall_x(wy0, sgx + open_half, wx1)
    wall_x(wy1, wx0, ngx - open_half); wall_x(wy1, ngx + open_half, wx1)
    wall_y(wx0, wy0, wgy - open_half); wall_y(wx0, wgy + open_half, wy1)
    wall_y(wx1, wy0, egy - open_half); wall_y(wx1, egy + open_half, wy1)
    for x, y in [(wx0, wy0), (wx1, wy0), (wx0, wy1), (wx1, wy1)]:  # torres dos cantos
        b.cyl("Stone", x, y, 0, 2.6, 2.4, 6.5, 12)
        b.cyl("RoofSlate", x, y, 6.5, 3.0, 0.1, 3.0, 12)
    # Portões: duas torres e um arco por cima (o arco fica alto — não atrapalha o caminho).
    for (x, y, horizontal) in [(sgx, wy0, True), (ngx, wy1, True), (wx0, wgy, False), (wx1, egy, False)]:
        for s in (-1, 1):
            tx, ty = (x + s * (open_half + 1.0), y) if horizontal else (x, y + s * (open_half + 1.0))
            b.box("Stone", tx, ty, 0, 2.6, 2.6, 6.0)
            b.cyl("RoofSlate", tx, ty, 6.0, 2.1, 0.1, 2.2, 4, math.pi / 4)
        if horizontal:
            b.box("StoneDarkTop", x, y, 4.6, 2 * open_half + 2.0, 1.6, 1.0)
        else:
            b.box("StoneDarkTop", x, y, 4.6, 1.6, 2 * open_half + 2.0, 1.0)

    # Fonte
    b.cyl("Stone", cx, cy, 0, 3.4, 3.4, 0.7, 24)
    b.cyl("Water", cx, cy, 0.71, 3.0, 3.0, 0.02, 24)
    b.cyl("Stone", cx, cy, 0, 0.7, 0.55, 2.4, 10)
    b.cyl("Stone", cx, cy, 2.4, 1.5, 1.2, 0.35, 16)
    b.cyl("Water", cx, cy, 2.75, 1.2, 1.2, 0.02, 16)
    # Lampiões em volta da praça
    for k in range(8):
        a = k * math.pi / 4 + math.pi / 8
        lx, ly = cx + 13.5 * math.cos(a), cy + 13.5 * math.sin(a)
        b.cyl("Iron", lx, ly, 0, 0.12, 0.1, 3.2, 6)
        b.box("Iron", lx, ly, 3.2, 0.55, 0.55, 0.08)
        b.box("LampLight", lx, ly, 3.28, 0.4, 0.4, 0.5)
        b.cyl("Iron", lx, ly, 3.78, 0.42, 0.05, 0.35, 4, math.pi / 4)

    # Casas: (centro em tiles, largura × fundo em tiles, telhado, para onde fica a porta)
    houses = [
        ((111, 143), (6, 6), "RoofSlate", "E", True),   # ferraria do Hanzo (chaminé)
        ((123, 142), (8, 6), "RoofTile", "S", False),   # bar da Lumen
        ((111, 113), (6, 6), "RoofSlate", "E", False),  # loja da Pasi
        ((146, 104), (8, 6), "RoofTile", "N", False),   # baú 1
        ((156, 143), (7, 6), "RoofTile", "W", False),   # baú 2
        ((120, 119), (6, 6), "RoofTile", "E", False),   # estábulo do Treinador
        ((103, 100), (6, 6), "RoofTile", "N", False),
        ((116, 97), (7, 5), "RoofSlate", "N", False),
        ((160, 99), (7, 6), "RoofTile", "N", False),
        ((165, 113), (6, 6), "RoofSlate", "W", False),
        ((165, 136), (6, 7), "RoofTile", "W", False),
        ((103, 140), (6, 6), "RoofTile", "E", False),
        ((140, 97), (6, 5), "RoofSlate", "N", False),
        ((103, 116), (5, 6), "RoofTile", "E", False),
    ]
    for (hx, hy), (w, d), roof, door, chimney in houses:
        house(b, *M(hx, hy), w * TILE, d * TILE, roof, door, chimney)

    # Caixotes e barris perto das casas
    for (px, py) in [(114, 139), (114, 147), (127, 139), (150, 101), (152, 146), (124, 116), (162, 104)]:
        x, y = M(px, py)
        if rnd.random() < 0.5:
            b.box("Wood", x, y, 0, 0.9, 0.9, 0.9, rnd.random())
        else:
            b.cyl("Wood", x, y, 0, 0.45, 0.45, 1.0, 10)

    # Algumas árvores na cidade (longe dos NPCs, da praça e das ruas que vão aos portões)
    for (px, py) in [(99, 134), (100, 92), (169, 92), (169, 144), (124, 104), (156, 134), (106, 122)]:
        tree(b, rnd, *M(px, py), small=True)

    # ---- Fora da cidade
    def outside_ok(p, keep=3.0):
        x, y = p
        if abs(x) > HALF - 3.0 or abs(y) > HALF - 3.0:
            return False
        if wx0 - 6 < x < wx1 + 6 and wy0 - 6 < y < wy1 + 6:
            return False
        if near_road(p, keep):
            return False
        for (ex0, ey0, ex1, ey1) in (EXIT_DEVIAS, EXIT_NORIA, EXIT_DUNGEON):
            ax, ay = M((ex0 + ex1) / 2, (ey0 + ey1) / 2)
            if math.hypot(x - ax, y - ay) < 14:
                return False
        return True

    def scatter(area, count, min_gap, fn, keep=3.0):
        x0, x1, y0, y1 = area
        placed = []
        tries = 0
        while len(placed) < count and tries < count * 40:
            tries += 1
            p = (rnd.uniform(edge(x0), edge(x1 + 1)), rnd.uniform(edge(y0), edge(y1 + 1)))
            if not outside_ok(p, keep) or any(math.hypot(p[0] - q[0], p[1] - q[1]) < min_gap for q in placed):
                continue
            placed.append(p)
            fn(*p)
        return placed

    # Floresta das aranhas (leste), campo dos Hounds (oeste, árvores esparsas), campo dos Bull Fighters (sul, pedras).
    scatter((180, 250, 90, 244), 170, 4.5, lambda x, y: tree(b, rnd, x, y))
    scatter((8, 94, 11, 244), 110, 7.0, lambda x, y: tree(b, rnd, x, y))
    scatter((135, 240, 20, 88), 18, 9.0, lambda x, y: tree(b, rnd, x, y))
    scatter((135, 240, 20, 88), 45, 6.0, lambda x, y: boulder(b, rnd, x, y, rnd.uniform(0.6, 1.6)))
    scatter((8, 60, 11, 80), 22, 7.0, lambda x, y: boulder(b, rnd, x, y, rnd.uniform(1.4, 2.8)))   # canto dos Giants
    scatter((176, 250, 4, 88), 12, 8.0, lambda x, y: boulder(b, rnd, x, y, rnd.uniform(0.8, 1.8)))
    # Flores e moitas (só visual)
    for _ in range(260):
        p = (rnd.uniform(-HALF + 4, HALF - 4), rnd.uniform(-HALF + 4, HALF - 4))
        if outside_ok(p, 2.5):
            b.blob("Meadow", p[0], p[1], 0.05, rnd.uniform(1.5, 3.5), rnd.uniform(1.5, 3.5), 0.06, 1)

    # Cemitério (Lichs e Skeletons, ao norte da cidade) com a entrada do Dungeon no fundo.
    gx0, gy0, gx1, gy1 = edge(95), edge(166), edge(176), edge(245)
    b.flat("GraveSoil", gx0, gy0, gx1, gy1, 0.004)
    scatter((96, 174, 168, 228), 110, 2.4, lambda x, y: tombstone(b, rnd, x, y), keep=2.6)
    scatter((96, 174, 168, 244), 26, 6.0, lambda x, y: dead_tree(b, rnd, x, y))
    for x in frange(gx0 + 1, gx1 - 1, 3.0):  # cerca de ferro baixa na entrada do cemitério (com vão na estrada)
        if abs(x - M(130, 166)[0]) > 4.0:
            b.box("Iron", x, gy0, 0, 0.12, 0.12, 1.3)
            b.box("Iron", x + 1.5, gy0, 1.1, 3.0, 0.08, 0.08)
    dungeon_entrance(b, *M(122, 232))

    # Montanhas em volta, com as saídas pra Devias (esquerda) e Noria (em cima) abertas.
    def border(x, y):
        dx, dy = M(5.5, 39.5)
        nx, ny = M(215, 246.5)
        return math.hypot(x - dx, y - dy) > 9 and math.hypot(x - nx, y - ny) > 9

    step = 5.5
    for t in frange(-HALF, HALF, step):
        for (x, y) in [(t, -HALF), (t, HALF), (-HALF, t), (HALF, t)]:
            if border(x, y):
                rock = rnd.uniform(2.6, 4.2)
                b.blob("Rock", x, y, 0.4, rock, rock, rock * rnd.uniform(0.8, 1.3), 1, rnd.random() * 6)
            # montanha (fora do mapa, só visual)
            ox = x + (math.copysign(rnd.uniform(9, 30), x) if abs(x) >= HALF - 0.1 else 0)
            oy = y + (math.copysign(rnd.uniform(9, 30), y) if abs(y) >= HALF - 0.1 else 0)
            r = rnd.uniform(9, 16)
            b.cyl("Mountain", ox, oy, -0.5, r, rnd.uniform(0.5, 3), rnd.uniform(10, 26), 7, rnd.random() * 6)
    # Passagens: dois rochedos de cada lado das saídas
    for (px, py), horizontal in [(M(5.5, 39.5), False), (M(215, 246.5), True)]:
        for s in (-1, 1):
            x, y = (px + s * 9.5, py) if horizontal else (px, py + s * 9.5)
            b.blob("Rock", x, y, 1.0, 4.5, 4.5, 6.0, 1)


def frange(a, b, step):
    x = a
    while x <= b:
        yield x
        x += step


def house(b, x, y, w, d, roof, door, chimney):
    wall_h = 3.4
    b.box("Plaster", x, y, 0, w, d, wall_h)
    b.box("WoodTrim", x, y, 0, w + 0.15, d + 0.15, 0.35)  # rodapé
    for sx in (-1, 1):  # vigas dos cantos
        for sy in (-1, 1):
            b.box("WoodTrim", x + sx * w / 2, y + sy * d / 2, 0, 0.3, 0.3, wall_h)
    # telhado de duas águas ao longo do lado maior
    along_x = w >= d
    span, length = (d, w) if along_x else (w, d)
    rise = span * 0.45
    for s in (-1, 1):
        ang = math.atan2(rise, span / 2)
        slope = math.hypot(span / 2, rise) + 0.5
        m = (Matrix.Translation((x, y, wall_h + rise / 2)) @ Matrix.Rotation(0 if along_x else math.pi / 2, 4, "Z")
             @ Matrix.Translation((0, s * span / 4, 0)) @ Matrix.Rotation(-s * ang, 4, "X") @ Matrix.Diagonal((length + 0.8, slope, 0.22, 1)))
        b._add(roof, lambda bm: bmesh.ops.create_cube(bm, size=1.0), m)
    # empenas (triângulos feitos de caixas em degraus)
    for k in range(4):
        hgt = rise * (k + 1) / 4
        wid = span * (1 - (k + 0.5) / 4)
        if along_x:
            b.box("Plaster", x, y, wall_h + hgt - rise / 4, w - 0.1, wid, rise / 4)
        else:
            b.box("Plaster", x, y, wall_h + hgt - rise / 4, wid, d - 0.1, rise / 4)
    # porta e janelas
    nx, ny = {"N": (0, 1), "S": (0, -1), "E": (1, 0), "W": (-1, 0)}[door]
    face = (d if ny else w) / 2
    dx, dy = x + nx * (face + 0.05), y + ny * (face + 0.05)
    b.box("Wood", dx, dy, 0, 0.2 if nx else 1.3, 1.3 if nx else 0.2, 2.2)
    for off in (-1, 1):
        wxp = dx + (0 if nx else off * (w / 2 - 1.4))
        wyp = dy + (off * (d / 2 - 1.4) if nx else 0)
        b.box("WoodTrim", wxp, wyp, 1.3, 0.25 if nx else 1.0, 1.0 if nx else 0.25, 1.0)
    if chimney:
        b.box("StoneDark", x - w / 3, y, wall_h, 0.9, 0.9, rise + 1.6)


def tree(b, rnd, x, y, small=False):
    s = rnd.uniform(0.75, 1.15) * (0.75 if small else 1.0)
    trunk_h = 2.2 * s
    b.cyl("Bark", x, y, 0, 0.35 * s, 0.25 * s, trunk_h, 7)
    leaves = "Leaves" if rnd.random() < 0.6 else "LeavesDark"
    if rnd.random() < 0.35:  # pinheiro
        for k in range(3):
            b.cyl(leaves, x, y, trunk_h * 0.7 + k * 1.3 * s, (2.2 - k * 0.6) * s, 0.15, 2.0 * s, 8)
    else:
        b.blob(leaves, x, y, trunk_h + 1.3 * s, 2.0 * s, 2.0 * s, 1.7 * s, 1, rnd.random() * 6)
        b.blob(leaves, x + 0.8 * s, y + 0.5 * s, trunk_h + 2.2 * s, 1.3 * s, 1.3 * s, 1.1 * s, 1)


def dead_tree(b, rnd, x, y):
    h = rnd.uniform(2.5, 4.0)
    b.cyl("Bark", x, y, 0, 0.28, 0.12, h, 6)
    for k in range(3):
        a = rnd.random() * 6.28
        m = (Matrix.Translation((x, y, h * (0.5 + k * 0.15))) @ Matrix.Rotation(a, 4, "Z") @ Matrix.Rotation(0.9, 4, "Y")
             @ Matrix.Translation((0, 0, 0.6)))
        b._add("WoodTrim", lambda bm: bmesh.ops.create_cone(bm, cap_ends=True, segments=5, radius1=0.1, radius2=0.03, depth=1.3), m)


def boulder(b, rnd, x, y, s):
    b.blob("Rock", x, y, 0.2 * s, 1.2 * s, rnd.uniform(0.8, 1.2) * s, rnd.uniform(0.7, 1.0) * s, 1, rnd.random() * 6)


def tombstone(b, rnd, x, y):
    rot = rnd.uniform(-0.15, 0.15)
    if rnd.random() < 0.25:  # cruz
        b.box("StoneDark", x, y, 0, 0.22, 0.22, 1.3, rot)
        b.box("StoneDark", x, y, 0.8, 0.8, 0.22, 0.22, rot)
    else:
        b.box("Stone" if rnd.random() < 0.5 else "StoneDark", x, y, 0, 0.75, 0.25, rnd.uniform(0.8, 1.2), rot)
    b.box("GraveSoil", x, y - 0.9, 0.006, 0.8, 1.5, 0.06, rot)


def dungeon_entrance(b, x, y):
    """Entrada do Dungeon: uma cripta de pedra escura com a porta virada pra cidade (pra baixo, o −y)."""
    door_y = y + 1.2  # a área de entrada (tiles 232–233) fica na frente da porta
    b.box("StoneDark", x, door_y + 4.5, 0, 12.0, 8.0, 5.5)
    b.box("StoneDark", x, door_y + 4.5, 5.5, 13.0, 9.0, 0.6)
    b.cyl("RoofSlate", x, door_y + 4.5, 6.1, 7.5, 0.5, 3.0, 4, math.pi / 4)
    for s in (-1, 1):
        b.box("Stone", x + s * 2.6, door_y + 0.3, 0, 1.2, 1.4, 4.4)
        b.blob("Rock", x + s * 8.5, door_y + 3.5, 0.8, 3.2, 3.6, 3.4, 1)
    b.box("StoneTop", x, door_y + 0.3, 4.4, 6.4, 1.4, 1.0)
    b.box("Void", x, door_y + 0.42, 0, 4.0, 0.2, 4.4)
    b.box("Stone", x, door_y - 1.6, 0, 6.0, 2.6, 0.12)  # degrau


def run(export=True, photo=True):
    old = bpy.data.scenes.get(SCENE)
    if old:
        for ob in list(old.objects):
            bpy.data.objects.remove(ob, do_unlink=True)
        bpy.data.scenes.remove(old)
    for data in (bpy.data.meshes, bpy.data.cameras, bpy.data.lights):
        for item in list(data):
            if item.name.startswith("Lor") and item.users == 0:
                data.remove(item)
    scene = bpy.data.scenes.new(SCENE)
    b = Builder()
    build(b)
    objs = []
    for name, bm in b.bm.items():
        if len(bm.verts) == 0:
            continue
        mesh = bpy.data.meshes.new("Lor" + name)
        bm.normal_update()
        bm.to_mesh(mesh)
        bm.free()
        mesh.materials.append(material(name))
        ob = bpy.data.objects.new("Lor" + name + ("-col" if MATS[name][2] else ""), mesh)
        scene.collection.objects.link(ob)
        objs.append(ob)
    window = bpy.context.window
    previous = window.scene
    window.scene = scene
    try:
        for ob in scene.objects:
            ob.select_set(True)
        if export:
            bpy.ops.export_scene.gltf(filepath=GLB, export_format="GLB", use_selection=True, use_active_scene=True,
                                      export_apply=True, export_yup=True, export_materials="EXPORT")
        if photo:
            take_photo(scene)
    finally:
        window.scene = previous
    tris = sum(len(o.data.polygons) for o in objs)
    return f"objetos {len(objs)}, faces {tris}"


def take_photo(scene):
    cam_data = bpy.data.cameras.new("LorTopCam")
    cam_data.type = "ORTHO"
    cam_data.ortho_scale = 2048 * UNIT
    cam = bpy.data.objects.new("LorTopCam", cam_data)
    cam.location = (0, 0, 120)
    scene.collection.objects.link(cam)
    scene.camera = cam
    sun_data = bpy.data.lights.new("LorSun", "SUN")
    sun_data.energy = 3.5
    sun = bpy.data.objects.new("LorSun", sun_data)
    sun.rotation_euler = (math.radians(35), 0, math.radians(30))
    scene.collection.objects.link(sun)
    world = bpy.data.worlds.get("LorWorld") or bpy.data.worlds.new("LorWorld")
    world.color = (0.5, 0.5, 0.5)
    scene.world = world
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = scene.render.resolution_y = 1024
    scene.render.resolution_percentage = 100
    scene.render.film_transparent = False
    scene.render.image_settings.file_format = "PNG"
    raw = bpy.app.tempdir + "lorencia_top.png"
    scene.render.filepath = raw
    bpy.ops.render.render(write_still=True, scene=scene.name)
    # A foto sai com o y do mapa pra cima; o minimapa quer a linha 0 no y 0 — vira de cabeça pra baixo.
    import numpy as np
    img = bpy.data.images.load(raw, check_existing=False)
    w, h = img.size
    px = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)[::-1]
    out = bpy.data.images.new("LorMapPhoto", w, h, alpha=False)
    out.pixels.foreach_set(px.ravel())
    out.filepath_raw = PHOTO
    out.file_format = "PNG"
    out.save()
    bpy.data.images.remove(img)
    bpy.data.images.remove(out)


RESULT = run()
print(RESULT)
