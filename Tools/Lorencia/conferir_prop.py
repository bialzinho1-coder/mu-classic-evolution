# -*- coding: utf-8 -*-
"""Confere as peças de Lorencia antes de entrarem no jogo (pipeline, seção 4).

    python Tools/Lorencia/conferir_prop.py [pasta das peças]

Para cada .glb da pasta: triângulos, materiais, tamanho das imagens, medidas, base no chão, pedaços soltos e se a
colisão existe (<peça>.colisao.json, ou a do tipo em arvores.json). Compara com o orçamento do tipo
(LORENCIA_3D_PIPELINE.md, seção 7) e sai com erro se alguma peça estiver fora.
Só lê os arquivos: não muda nada.
"""
import io, json, os, struct, sys
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
DEFAULT = os.path.join(HERE, "..", "..", "Client", "Assets", "Environment", "Lorencia", "Props")

# tipo de cada peça: (triângulos mínimo, máximo, lado máximo da imagem em px). O mínimo só avisa.
BUDGET = {
    "casa": (3000, 6000, 1024),
    "fonte": (4000, 8000, 1024),
    "grande": (8000, 15000, 2048),
    "arvore": (1500, 3000, 1024),
    "muralha": (1500, 4000, 1024),     # trecho e canto: repetem-se pelo anel (16 trechos, 4 cantos)
}
KIND = {
    "lor_loja_pasi": "casa",
    "lor_fonte": "fonte",
    "lor_ponte_modulo": "grande",      # a ponte inteira são dois módulos: o orçamento vale para os dois juntos
    "lor_arvore_a": "arvore",
    "lor_arvore_b": "arvore",
    "lor_arvore_seca": "arvore",
    "lor_muralha_4": "muralha",
    "lor_muralha_canto": "muralha",
    "lor_portao": "grande",
}
PER_PIECE = {"lor_ponte_modulo": 2}    # quantas vezes o arquivo entra em uma peça
# Teto próprio de uma peça, com o motivo (decisão em que foi registrado). Aparece no relatório como exceção.
EXCEPTION = {
    "lor_loja_pasi": (10000, "#155: a peça aprovada é torre, pátio, banca e cerca de ferro, não a casa térrea do "
                             "orçamento; abaixo de 10 mil o portão de ferro se desfaz"),
}


def read_glb(path):
    raw = open(path, "rb").read()
    assert raw[:4] == b"glTF", path
    jlen = struct.unpack("<I", raw[12:16])[0]
    doc = json.loads(raw[20:20 + jlen])
    blob = raw[28 + jlen:]
    return doc, blob


def accessor(doc, blob, i, fmt):
    a = doc["accessors"][i]
    v = doc["bufferViews"][a["bufferView"]]
    off = v.get("byteOffset", 0) + a.get("byteOffset", 0)
    stride = v.get("byteStride", 0) or struct.calcsize(fmt)
    return [struct.unpack_from(fmt, blob, off + k * stride) for k in range(a["count"])]


def islands(pos, idx):
    """Pedaços de malha que não encostam em nenhum outro (por posição, não por índice)."""
    key = {}
    parent = {}

    def find(x):
        while parent[x] != x:
            parent[x] = parent[parent[x]]
            x = parent[x]
        return x

    ids = []
    for p in pos:
        k = (round(p[0], 3), round(p[1], 3), round(p[2], 3))
        if k not in key:
            key[k] = len(key)
            parent[key[k]] = key[k]
        ids.append(key[k])
    for k in range(0, len(idx), 3):
        a, b, c = find(ids[idx[k]]), find(ids[idx[k + 1]]), find(ids[idx[k + 2]])
        parent[b] = a
        parent[c] = a
    count = {}
    for k in range(0, len(idx), 3):
        r = find(ids[idx[k]])
        count[r] = count.get(r, 0) + 1
    return sorted(count.values(), reverse=True)


def check(path, tree_types, sunk):
    name = os.path.splitext(os.path.basename(path))[0]
    doc, blob = read_glb(path)
    tris, lo, hi, loose = 0, [1e9] * 3, [-1e9] * 3, []
    for mesh in doc["meshes"]:
        for prim in mesh["primitives"]:
            pos = accessor(doc, blob, prim["attributes"]["POSITION"], "<fff")
            a = doc["accessors"][prim["indices"]]
            idx = [v[0] for v in accessor(doc, blob, prim["indices"], {5123: "<H", 5125: "<I"}[a["componentType"]])]
            tris += len(idx) // 3
            used = set(idx)
            for v in used:
                for i in range(3):
                    lo[i] = min(lo[i], pos[v][i])
                    hi[i] = max(hi[i], pos[v][i])
            if "COLOR_0" not in prim["attributes"]:          # as placas de folha são soltas de propósito
                loose += islands(pos, idx)[1:]
    sizes = []
    for im in doc.get("images", []):
        v = doc["bufferViews"][im["bufferView"]]
        start = v.get("byteOffset", 0)
        sizes.append(Image.open(io.BytesIO(blob[start:start + v["byteLength"]])).size)
    kind = KIND.get(name)
    times = PER_PIECE.get(name, 1)
    collision = os.path.exists(os.path.splitext(path)[0] + ".colisao.json") or name in tree_types
    problems, notes = [], []
    if kind is None:
        problems.append("sem tipo em conferir_prop.py")
    else:
        t_min, t_max, px = BUDGET[kind]
        if name in EXCEPTION:
            notes.append("exceção ao teto de %d (%s): %s" % (t_max, kind, EXCEPTION[name][1]))
            t_max = EXCEPTION[name][0]
        if tris * times > t_max:
            problems.append("triângulos %d acima do máximo %d" % (tris * times, t_max))
        elif tris * times < t_min:
            notes.append("triângulos abaixo da faixa (%d): não é defeito" % t_min)
        if any(max(s) > px for s in sizes):
            problems.append("imagem de %d px acima do máximo %d" % (max(max(s) for s in sizes), px))
    if len(doc.get("materials", [])) > 3:
        problems.append("%d materiais" % len(doc["materials"]))
    if lo[1] < -0.05:
        if name in sunk:        # a peça entra afundada de propósito (a ponte desce ao fosso; a loja enterra a plataforma)
            notes.append("base %.2f m abaixo do zero do modelo; a peça entra %.2f m afundada (piloto.json)" % (-lo[1], sunk[name]))
        else:
            problems.append("base %.2f m abaixo do chão" % -lo[1])
    if not collision:
        problems.append("sem colisão")
    small = [n for n in loose if n < 20]
    if loose:
        notes.append("%d pedaços soltos (%d com menos de 20 triângulos)" % (len(loose), len(small)))
    return {
        "nome": name, "tipo": kind or "?", "triangulos": tris * times, "materiais": len(doc.get("materials", [])),
        "imagens": ", ".join("%dx%d" % s for s in sizes), "medidas": "%.1f x %.1f x %.1f m" % (hi[0] - lo[0], hi[2] - lo[2], hi[1] - lo[1]),
        "kb": os.path.getsize(path) // 1024, "colisao": collision, "problemas": problems, "notas": notes,
    }


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    folder = sys.argv[1] if len(sys.argv) > 1 else DEFAULT
    trees_path = os.path.join(folder, "..", "arvores.json")
    tree_types = set()
    if os.path.exists(trees_path):
        for t in json.load(open(trees_path, encoding="utf-8"))["tipos"]:
            if "colisao_raio" in t:
                tree_types.add(t["nome"])
    # As peças do anel (muralha, cantos, portões e pontes) não têm arquivo de colisão: a colisão é a dos volumes do bloqueio.
    ring = os.path.join(folder, "..", "muralha.json")
    sunk = {}
    if os.path.exists(ring):
        doc = json.load(open(ring, encoding="utf-8"))
        for f in doc["arquivos"]:
            tree_types.add(os.path.splitext(os.path.basename(f))[0])
        for piece in doc["pecas"]:                      # a ponte entra afundada: o piso dela fica na altura zero
            if piece.get("y", 0) < 0:
                sunk[os.path.splitext(os.path.basename(doc["arquivos"][piece["arquivo"]]))[0]] = -piece["y"]
    layout = os.path.join(folder, "..", "piloto.json")
    if os.path.exists(layout):
        for piece in json.load(open(layout, encoding="utf-8"))["pecas"]:
            if piece.get("y", 0) < 0:
                sunk[os.path.splitext(os.path.basename(piece["arquivo"]))[0]] = -piece["y"]
    bad = 0
    for f in sorted(os.listdir(folder)):
        if not f.endswith(".glb"):
            continue
        r = check(os.path.join(folder, f), tree_types, sunk)
        state = "FORA" if r["problemas"] else "ok"
        bad += 1 if r["problemas"] else 0
        print("%-18s %-7s %6d tri | %d mat | %-22s | %-20s | %5d KB | colisão %s | %s" % (
            r["nome"], r["tipo"], r["triangulos"], r["materiais"], r["imagens"], r["medidas"], r["kb"],
            "sim" if r["colisao"] else "NÃO", state))
        for p in r["problemas"]:
            print("    FORA: " + p)
        for n in r["notas"]:
            print("    nota: " + n)
    print("%d peça(s) fora" % bad)
    sys.exit(1 if bad else 0)


main()
