# -*- coding: utf-8 -*-
"""Mede o cenário atual de Lorencia: o arquivo lorencia.glb e a grade de paredes do servidor.

    python Tools/Lorencia/auditar_mapa.py

Só lê. Serve de linha de base para comparar com o cenário novo (Documentation/Lorencia/LORENCIA_MAP_LAYOUT.md).
"""
import base64, json, os, re, struct

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
GLB = os.path.join(REPO, "Client", "Assets", "Environment", "lorencia.glb")
GRID_SRC = os.path.join(REPO, "Server", "src", "MuClassicEvolution.Server.Persistence", "MapObstacles.Data.cs")
DATA = os.path.join(REPO, "Documentation", "Lorencia", "dados", "1_atual.json")


def glb_summary():
    with open(GLB, "rb") as f:
        raw = f.read()
    length = struct.unpack_from("<I", raw, 12)[0]
    doc = json.loads(raw[20:20 + length].decode("utf-8"))
    acc = doc["accessors"]
    rows, total_tris, total_verts = [], 0, 0
    for mesh in doc.get("meshes", []):
        tris = verts = 0
        for prim in mesh["primitives"]:
            verts += acc[prim["attributes"]["POSITION"]]["count"]
            tris += (acc[prim["indices"]]["count"] if "indices" in prim else acc[prim["attributes"]["POSITION"]]["count"]) // 3
        rows.append((mesh.get("name", "?"), tris, verts))
        total_tris += tris
        total_verts += verts
    print("ARQUIVO  %s  %.2f MB" % (os.path.relpath(GLB, REPO), len(raw) / 1048576))
    print("  objetos (nós): %d   malhas: %d   materiais: %d   texturas: %d" % (
        len(doc.get("nodes", [])), len(doc.get("meshes", [])), len(doc.get("materials", [])), len(doc.get("textures", []))))
    print("  triângulos: %d   vértices: %d" % (total_tris, total_verts))
    print("  com colisão (-col): %d objetos" % sum(1 for n in doc.get("nodes", []) if n.get("name", "").endswith("-col")))
    for name, tris, verts in sorted(rows, key=lambda r: -r[1]):
        print("    %-22s %7d triângulos" % (name, tris))


def grid():
    with open(GRID_SRC, encoding="utf-8") as f:
        found = re.search(r'\[1\]\s*=\s*"([A-Za-z0-9+/=]+)"', f.read())
    return base64.b64decode(found.group(1))


def blocked(g, gx, gy):
    i = gy * 512 + gx
    return (g[i >> 3] >> (i & 7)) & 1


def count(g, x0, y0, x1, y1):
    """Células bloqueadas e total no retângulo de tiles [x0, x1) x [y0, y1)."""
    cells = [(gx, gy) for gy in range(int(y0 * 2), int(y1 * 2)) for gx in range(int(x0 * 2), int(x1 * 2))]
    return sum(blocked(g, gx, gy) for gx, gy in cells), len(cells)


def grid_summary():
    g = grid()
    with open(DATA, encoding="utf-8") as f:
        data = json.load(f)
    total = sum(blocked(g, x, y) for y in range(512) for x in range(512))
    print("\nGRADE DE PAREDES DO SERVIDOR  512 x 512 células de meio tile")
    print("  bloqueadas no mapa: %d (%.1f%%)" % (total, total * 100 / 262144))
    b, n = count(g, 95, 89, 173, 148)
    print("  bloqueadas na cidade (tiles 95-172 x 89-147): %d de %d (%.1f%%)" % (b, n, b * 100 / n))
    print("  casas (parte da planta que o servidor trata como parede):")
    for c in data["construcoes"]:
        cx, cy = c["centro"]
        w, d = c["tamanho"]
        b, n = count(g, cx + 0.5 - w / 2, cy + 0.5 - d / 2, cx + 0.5 + w / 2, cy + 0.5 + d / 2)
        print("    %-4s %-32s %3d de %3d células (%3.0f%%)" % (c["id"], c["nome"], b, n, b * 100 / n))
    print("  pontos fixos (célula do próprio ponto e vizinhança de 1 tile):")
    for p in data["pontos"]:
        x, y = p["tile"]
        b, n = count(g, x - 1, y - 1, x + 2, y + 2)
        print("    %-28s tile (%3d,%3d)  %s  vizinhança %d de %d bloqueadas" % (
            p["nome"], x, y, "PAREDE" if blocked(g, x * 2 + 1, y * 2 + 1) else "livre ", b, n))


if __name__ == "__main__":
    glb_summary()
    grid_summary()
