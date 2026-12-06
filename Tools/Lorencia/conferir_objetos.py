# -*- coding: utf-8 -*-
"""Confere os objetos dos lugares de Lorencia contra a grade do original (decisão #165, pedido do crítico).

    python Tools/Lorencia/conferir_objetos.py [--tudo]

Para cada objeto de lugares/*.json (e cada parte de arranjo) mede, pelo próprio .glb:
  1. a pegada no chão: tudo o que tem altura fica em tile que bloqueio.json bloqueia, com até 0,10 m de sobra
     (a colisão segue a grade, DEC-156). Item de parede que fica todo acima de 1,9 m (tocha, placa, estandarte)
     pode sair até 0,25 m: está acima da cabeça do herói (1,75 m). É uma exceção de desenho, proposta na decisão
     #165 e ainda não confirmada pelo Diretor;
  2. a altura final: o que está a sul e a leste de um NPC (de onde a câmera do jogo olha) tem no máximo 1,2 m.
Sai com código 1 se algum objeto passa de 0,10 m para fora. A altura perto de NPC é aviso, para julgar caso a caso
(um braseiro fino a 5 tiles não tapa ninguém). Com --tudo lista também os que estão certos.
"""
import json, math, os, struct, sys
import numpy as np

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
CLIENT = os.path.join(ROOT, "Client")
LOR = os.path.join(CLIENT, "Assets", "Environment", "Lorencia")
TILE, HALF, SLACK, LOW = 0.96, 122.88, 0.10, 1.2
HIGH, HIGH_SLACK = 1.9, 0.25  # o que fica todo acima de 1,9 m (tocha, placa, estandarte) pode sair até 0,25 m da parede
NPCS = [("Hanzo", 116, 141), ("Lumen", 123, 135), ("Pasi", 118, 113), ("Guardião sul", 146, 110), ("Guardião norte", 147, 145),
        ("Treinador", 128, 120), ("Marlon", 138, 131), ("Guarda do Caos", 150, 120)]
# id do NPC no servidor (ShopCatalog) -> nome e posição em tiles (centro do NPC), só os de Lorencia que têm companheiro
COMPANION_NPCS = {3: ("Guardião sul", 146.5, 110.5), 13: ("Guardião norte", 147.5, 145.5)}
NEAR = 5.0  # tiles: até onde um objeto a sudeste pode tapar o NPC


def res(path):
    return os.path.join(CLIENT, path.replace("res://", "").replace("/", os.sep))


def rot(axis, deg):
    c, s = math.cos(math.radians(deg)), math.sin(math.radians(deg))
    m = np.eye(4)
    if axis == "x": m[1, 1], m[1, 2], m[2, 1], m[2, 2] = c, -s, s, c
    if axis == "y": m[0, 0], m[0, 2], m[2, 0], m[2, 2] = c, s, -s, c
    if axis == "z": m[0, 0], m[0, 1], m[1, 0], m[1, 1] = c, -s, s, c
    return m


def trs(pos=(0, 0, 0), euler=(0, 0, 0), scale=1.0):
    """Como o Godot: posição, giro em graus na ordem Y, X, Z, e escala igual nos três eixos."""
    m = np.eye(4)
    m[:3, 3] = pos
    return m @ rot("y", euler[1]) @ rot("x", euler[0]) @ rot("z", euler[2]) @ np.diag([scale, scale, scale, 1.0])


_docs = {}
def gltf(path):
    if path not in _docs:
        raw = open(path, "rb").read()
        n = struct.unpack("<I", raw[12:16])[0]
        _docs[path] = json.loads(raw[20:20 + n])
    return _docs[path]


def node_matrix(node):
    if "matrix" in node:
        return np.array(node["matrix"], dtype=float).reshape(4, 4).T
    m = np.eye(4)
    m[:3, 3] = node.get("translation", [0, 0, 0])
    x, y, z, w = node.get("rotation", [0, 0, 0, 1])
    r = np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
                  [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                  [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])
    m[:3, :3] = r @ np.diag(node.get("scale", [1, 1, 1]))
    return m


def boxes(doc, index, parent, out):
    """Os oito cantos de cada malha abaixo de um nó, já no espaço do nó de partida."""
    node = doc["nodes"][index]
    here = parent @ node_matrix(node)
    if "mesh" in node:
        for prim in doc["meshes"][node["mesh"]]["primitives"]:
            acc = doc["accessors"][prim["attributes"]["POSITION"]]
            lo, hi = acc["min"], acc["max"]
            corners = np.array([[x, y, z, 1.0] for x in (lo[0], hi[0]) for y in (lo[1], hi[1]) for z in (lo[2], hi[2])])
            out.append((here @ corners.T).T[:, :3])
    for child in node.get("children", []):
        boxes(doc, child, here, out)


_bounds = {}
def bounds(path, name=None):
    """Caixa (mínimo, máximo) de um arquivo inteiro, ou de um nó do kit com a transformação dele zerada (como o jogo põe)."""
    key = (path, name)
    if key not in _bounds:
        doc, out = gltf(path), []
        if name is None:
            for root in doc["scenes"][doc.get("scene", 0)]["nodes"]:
                boxes(doc, root, np.eye(4), out)
        else:
            found = [i for i, n in enumerate(doc["nodes"]) if n.get("name") == name]
            if not found:
                raise KeyError("o kit não tem o móvel %s" % name)
            node = dict(doc["nodes"][found[0]])
            for k in ("matrix", "translation", "rotation", "scale"):
                node.pop(k, None)
            doc2 = dict(doc); doc2["nodes"] = list(doc["nodes"]); doc2["nodes"][found[0]] = node
            boxes(doc2, found[0], np.eye(4), out)
        pts = np.vstack(out)
        _bounds[key] = (pts.min(axis=0), pts.max(axis=0))
    return _bounds[key]


def samples(lo, hi, step=0.05):
    xs = np.append(np.arange(lo[0], hi[0], step), hi[0])
    zs = np.append(np.arange(lo[2], hi[2], step), hi[2])
    grid = np.array([[x, 0.0, z, 1.0] for x in xs for z in zs])
    return grid


def main():
    show_all = "--tudo" in sys.argv
    layout = json.load(open(os.path.join(LOR, "piloto.json"), encoding="utf-8"))
    block = json.load(open(os.path.join(LOR, "bloqueio.json"), encoding="utf-8"))
    blocked = set()
    for v in block["volumes"]:
        x0, y0, x1, y1 = v["tiles"]
        blocked.update((x, y) for x in range(x0, x1 + 1) for y in range(y0, y1 + 1))
    kit = layout.get("kit", {})
    arrangements = json.load(open(res(layout["arranjos"]), encoding="utf-8")) if "arranjos" in layout else {}

    def overhang(tx, ty):
        cx, cy = math.floor(tx), math.floor(ty)
        if (cx, cy) in blocked:
            return 0.0
        best = 9.0
        for dx in (-1, 0, 1):
            for dy in (-1, 0, 1):
                if (cx + dx, cy + dy) in blocked:
                    ox = max(cx + dx - tx, 0.0, tx - (cx + dx + 1))
                    oy = max(cy + dy - ty, 0.0, ty - (cy + dy + 1))
                    best = min(best, math.hypot(ox, oy) * TILE)
        return best

    def pieces(entry):
        """Lista de (arquivo, nó do kit ou None, transformação dentro do objeto)."""
        if "arranjo" in entry:
            for part in arrangements[entry["arranjo"]]["partes"]:
                local = trs(part.get("pos", (0, 0, 0)), part.get("rot", (0, 0, 0)), float(part.get("escala", 1.0)))
                if "arranjo" in part:  # um arranjo dentro do outro (o baú aberto com o tesouro no conjunto do Guardião)
                    for path, node, inner in pieces(part):
                        yield path, node, local @ inner
                else:
                    yield (res(kit["arquivo"]), part["kit"], local) if "kit" in part else (res(part["arquivo"]), None, local)
        elif "kit" in entry:
            yield res(kit["arquivo"]), entry["kit"], np.eye(4)
        else:
            yield res(entry["arquivo"]), None, np.eye(4)

    bad = warned = total = 0
    for place_path in layout.get("lugares", []):
        place = json.load(open(res(place_path), encoding="utf-8"))
        print("== %s" % place.get("lugar", place_path))
        for n, o in enumerate(place.get("objetos", [])):
            total += 1
            name = o.get("nome", "%s_%d" % (place.get("lugar", "?"), n))
            lean = o.get("inclina", [0.0, 0.0])
            world = trs((o["tile"][0] * TILE - HALF, float(o.get("y", 0.0)), -(o["tile"][1] * TILE - HALF)),
                        (lean[0], float(o.get("giro", 0.0)), lean[1]), float(o.get("escala", 1.0)))
            worst, worst_at, top, base, feet = 0.0, None, -9.0, 99.0, []
            for path, node, local in pieces(o):
                lo, hi = bounds(path, node)
                full = world @ local
                ground = (full @ samples(lo, hi).T).T
                for p in ground:
                    tx, ty = (p[0] + HALF) / TILE, (HALF - p[2]) / TILE
                    feet.append((tx, ty))
                    out = overhang(tx, ty)
                    if out > worst:
                        worst, worst_at = out, (tx, ty)
                corners = np.array([[x, y, z, 1.0] for x in (lo[0], hi[0]) for y in (lo[1], hi[1]) for z in (lo[2], hi[2])])
                heights = (full @ corners.T).T[:, 1]
                top, base = max(top, float(heights.max())), min(base, float(heights.min()))
            cx = sum(f[0] for f in feet) / len(feet)
            cy = sum(f[1] for f in feet) / len(feet)
            notes = []
            if worst > (HIGH_SLACK if base >= HIGH else SLACK) + 1e-6:
                bad += 1
                notes.append("FORA DA GRADE: %.2f m além de tile bloqueado, em (%.2f ; %.2f)" % (worst, worst_at[0], worst_at[1]))
            if top > LOW + 0.005:
                for npc, nx, ny in NPCS:
                    dx, dy = cx - (nx + 0.5), cy - (ny + 0.5)
                    if dx >= -0.3 and dy <= -0.3 and math.hypot(dx, dy) <= NEAR or dx >= 0.3 and dy <= 0.0 and math.hypot(dx, dy) <= NEAR:
                        warned += 1
                        notes.append("aviso: %.2f m de altura a %.1f tiles a sudeste de %s" % (top, math.hypot(dx, dy), npc))
            if notes or show_all:
                print("  %-30s topo %.2f m, sobra %.2f m%s" % (name, top, worst, "".join("\n      " + t for t in notes)))
    print("%d objeto(s); %d fora da grade; %d aviso(s) de altura perto de NPC" % (total, bad, warned))

    # Companheiros de NPC (os baús do Guardião do Baú, decisão #167): fazem parte do NPC, como no MU, e por pedido do
    # Diretor ficam no chão ao pé dele, em tile LIVRE (e barram o herói: o jogo cria a barreira). A conta é a contrária da dos objetos: o que
    # se confere é que nenhuma peça entra em parede (tile bloqueado) e quais tiles livres ela cobre.
    comp_path = os.path.join(ROOT, "Client", "Assets", "Models", "Npcs", "companheiros.json")
    if os.path.exists(comp_path):
        comp = json.load(open(comp_path, encoding="utf-8"))
        comp_arr = json.load(open(res(comp["arranjos"]), encoding="utf-8"))
        print("== companheiros de NPC (em tile livre por decisão do Diretor; confere só se entram em parede)")
        for npc_id, (label, tx, ty) in COMPANION_NPCS.items():
            entry = comp.get("npcs", {}).get(str(npc_id))
            if entry is None:
                continue
            at = entry.get("pos", [0, 0, 0])
            world = trs((tx * TILE - HALF + at[0], at[1], -(ty * TILE - HALF) + at[2]), (0, float(entry.get("giro", 0.0)), 0),
                        float(entry.get("escala", 1.0)))
            arrangements.update({k: v for k, v in comp_arr.items() if isinstance(v, dict)})
            inside, top, covered = 0.0, 0.0, set()
            for path, node, local in pieces({"arranjo": entry["arranjo"]}):
                lo, hi = bounds(path, node)
                full = world @ local
                for pt in (full @ samples(lo, hi).T).T:
                    px, py = (pt[0] + HALF) / TILE, (HALF - pt[2]) / TILE
                    cx, cy = math.floor(px), math.floor(py)
                    if (cx, cy) in blocked:
                        inside = max(inside, min(px - cx, cx + 1 - px, py - cy, cy + 1 - py) * TILE)
                    else:
                        covered.add((cx, cy))
                corners = np.array([[x, y, z, 1.0] for x in (lo[0], hi[0]) for y in (lo[1], hi[1]) for z in (lo[2], hi[2])])
                top = max(top, float((full @ corners.T).T[:, 1].max()))
            note = "" if inside <= 0.02 else "  ENTRA NA PAREDE: %.2f m" % inside
            if inside > 0.02:
                bad += 1
            print("  %-30s topo %.2f m, cobre os tiles livres %s%s" % (label, top, sorted(covered), note))
    sys.exit(1 if bad else 0)


if __name__ == "__main__":
    main()
