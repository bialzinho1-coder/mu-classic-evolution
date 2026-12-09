# -*- coding: utf-8 -*-
"""Compara a grade de paredes atual do servidor (Lorencia) com uma grade candidata, célula por célula (DEC-139, etapa 4).

    python Tools/Lorencia/comparar_grade_lorencia.py --nova C:/tmp/lorencia_promocao/grade/grade_lorencia_cena.bin
                                                     --saida C:/tmp/lorencia_promocao/comparacao [--nome cena]

Só lê o projeto. Grava na pasta de saída:
  comparacao_<nome>_mapa.png     atual | nova | diferença, o mapa inteiro (norte em cima)
  comparacao_<nome>_cidade.png   o mesmo, só a janela da cidade (tiles 90-178 x 84-170)
  pontos_<nome>.md / .json       cada ponto fixo de Lorencia (nascimento, NPCs, guardas, saídas, chegadas) na grade atual
                                 e na nova, e os monstros e as invasões sorteados de novo com a grade nova
Os pontos são lidos do código do servidor (ShopCatalog, MonsterCatalog, MapTravelRules, MapCatalog, DevelopmentSeed) e os
sorteios repetem o System.Random do .NET com a mesma semente (MonsterCatalog.LorenciaSpawns: 118; InvasionRules.Spawns: 977).
"""
import argparse, base64, json, os, re
import numpy as np
from PIL import Image, ImageDraw, ImageFont

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
PERSIST = os.path.join(REPO, "Server", "src", "MuClassicEvolution.Server.Persistence")
HOST = os.path.join(REPO, "Server", "src", "MuClassicEvolution.Server.Host")
ENV = os.path.join(REPO, "Client", "Assets", "Environment", "Lorencia")
ATT = os.path.join(REPO, "Research", "OpenMU", "src", "Persistence", "Initialization", "Resources", "Terrain1.att")
GRID, CELL, UPT = 512, 4, 8
TOWN = (95 * UPT, 89 * UPT, 172 * UPT + UPT - 1, 147 * UPT + UPT - 1)   # MapCatalog.TownArea(1)
INTERIOR = (113, 108, 153, 148)                                          # LORENCIA_MAP_LAYOUT.md, seção 4


class NetRandom:
    """System.Random(seed) do .NET (o algoritmo antigo, que o .NET usa sempre que há semente)."""
    MBIG, MSEED = 2147483647, 161803398

    def __init__(self, seed):
        sa = [0] * 56
        sub = self.MBIG if seed == -2 ** 31 else abs(seed)
        mj = self.MSEED - sub
        sa[55] = mj
        mk, ii = 1, 0
        for _ in range(1, 55):
            ii += 21
            if ii >= 55:
                ii -= 55
            sa[ii] = mk
            mk = mj - mk
            if mk < 0:
                mk += self.MBIG
            mj = sa[ii]
        for _ in range(1, 5):
            for i in range(1, 56):
                n = i + 30
                if n >= 55:
                    n -= 55
                sa[i] -= sa[1 + n]
                if sa[i] < 0:
                    sa[i] += self.MBIG
        self.sa, self.inext, self.inextp = sa, 0, 21

    def _sample(self):
        a = self.inext + 1 if self.inext + 1 < 56 else 1
        b = self.inextp + 1 if self.inextp + 1 < 56 else 1
        r = self.sa[a] - self.sa[b]
        if r == self.MBIG:
            r -= 1
        if r < 0:
            r += self.MBIG
        self.sa[a], self.inext, self.inextp = r, a, b
        return r * (1.0 / self.MBIG)

    def next(self, lo, hi):
        return int(self._sample() * (hi - lo)) + lo


def load_bits(path_or_bytes):
    raw = path_or_bytes if isinstance(path_or_bytes, bytes) else open(path_or_bytes, "rb").read()
    flat = np.unpackbits(np.frombuffer(raw, dtype=np.uint8), bitorder="little")[:GRID * GRID]
    return flat.reshape(GRID, GRID).astype(bool)


def current_grid():
    text = open(os.path.join(PERSIST, "MapObstacles.Data.cs"), encoding="utf-8").read()
    return load_bits(base64.b64decode(re.search(r'\[1\]\s*=\s*"([A-Za-z0-9+/=]+)"', text).group(1)))


def blocked(g, x, y):
    gx, gy = int(x // CELL), int(y // CELL)
    if gx < 0 or gy < 0 or gx >= GRID or gy >= GRID:
        return True
    return bool(g[gy, gx])


def free_around(g, x, y, r):
    """LorenciaSceneryTests119.FreeAround: nenhuma unidade bloqueada no quadrado de lado 2r + 1."""
    return not any(blocked(g, x + dx, y + dy) for dx in range(-r, r + 1) for dy in range(-r, r + 1))


def is_safe(x, y):
    return TOWN[0] <= x <= TOWN[2] and TOWN[1] <= y <= TOWN[3]


def from_tile(t):
    return t * UPT + UPT // 2


def gates():
    """MapTravelRules.Gates que saem de Lorencia: (min x, min y, max x, max y, destino)."""
    text = open(os.path.join(PERSIST, "MapTravelRules.cs"), encoding="utf-8").read()
    found = []
    for m in re.finditer(r"new\(1, Tile\((\d+)\), Tile\((\d+)\), TileEnd\((\d+)\), TileEnd\((\d+)\), (\d+),", text):
        a, b, c, d, to = (int(v) for v in m.groups())
        found.append((a * UPT, b * UPT, c * UPT + UPT - 1, d * UPT + UPT - 1, to))
    return found


def npcs():
    text = open(os.path.join(PERSIST, "ShopCatalog.cs"), encoding="utf-8").read()
    out = []
    for m in re.finditer(r'new\(([\w.]+), "([^"]+)", "([^"]*)", 1, (\d+), (\d+), (?:/\*.*?\*/ )?NpcKind', text):
        line = text[:m.start()].count("\n") + 1
        out.append((m.group(2), int(m.group(4)), int(m.group(5)), "ShopCatalog.cs:%d" % line))
    return out


def lorencia_areas():
    text = open(os.path.join(PERSIST, "MonsterCatalog.cs"), encoding="utf-8").read()
    block = text[text.index("LorenciaAreas ="):text.index("];", text.index("LorenciaAreas ="))]
    return [(m.group(1), *(int(v) for v in m.groups()[1:])) for m in
            re.finditer(r'\("([^"]+)", (\d+), (\d+), (\d+), (\d+), (\d+)\)', block)]


def lorencia_spawns(g, areas, gate_list):
    """MonsterCatalog.LorenciaSpawns, com a grade g."""
    rnd, out = NetRandom(118), []
    for name, x1, x2, y1, y2, count in areas:
        for _ in range(count):
            x = y = 0
            for _ in range(60):
                x = rnd.next(x1 * UPT, (x2 + 1) * UPT)
                y = rnd.next(y1 * UPT, (y2 + 1) * UPT)
                if not blocked(g, x, y) and not is_safe(x, y) and not any(
                        a - 40 <= x <= c + 40 and b - 40 <= y <= d + 40 for a, b, c, d, _ in gate_list):
                    break
            out.append((len(out), name, x, y))
    return out


def invasion_spawns(g, gate_list):
    """InvasionRules.Spawns(1), com a grade g (grupos de Lorencia, Golden Dragon e Red Dragon)."""
    rnd, out = NetRandom(1 * 977), []
    for name, start, count in (("Golden Budge Dragon", 8000, 20), ("Golden Dragon", 8020, 10), ("Red Dragon", 8030, 5)):
        for i in range(count):
            spot = (150, 150)
            for _ in range(200):
                x, y = rnd.next(80, 2048 - 80), rnd.next(80, 2048 - 80)
                if not blocked(g, x, y) and not is_safe(x, y) and not any(
                        a - 40 <= x <= c + 40 and b - 40 <= y <= d + 40 for a, b, c, d, _ in gate_list):
                    spot = (x, y)
                    break
            out.append((start + i, name, spot[0], spot[1]))
    return out


def reachable(g, seeds):
    """Células livres ligadas (vizinhança de 4) a uma das sementes (unidades lógicas) que estiver livre."""
    from collections import deque
    seen = np.zeros_like(g)
    queue = deque()
    for x, y in seeds:
        gx, gy = x // CELL, y // CELL
        if not g[gy, gx]:
            seen[gy, gx] = True
            queue.append((gx, gy))
            break
    while queue:
        gx, gy = queue.popleft()
        for nx, ny in ((gx + 1, gy), (gx - 1, gy), (gx, gy + 1), (gx, gy - 1)):
            if 0 <= nx < GRID and 0 <= ny < GRID and not g[ny, nx] and not seen[ny, nx]:
                seen[ny, nx] = True
                queue.append((nx, ny))
    return seen


def talk_distance(reach, x, y, limit=50):
    """Menor distância (unidades) de uma célula alcançável até o NPC; None se nenhuma fica a até `limit` (InteractRange)."""
    best = None
    for gy in range(max(0, (y - limit) // CELL), min(GRID, (y + limit) // CELL + 1)):
        for gx in range(max(0, (x - limit) // CELL), min(GRID, (x + limit) // CELL + 1)):
            if reach[gy, gx]:
                d = ((gx * CELL + 2 - x) ** 2 + (gy * CELL + 2 - y) ** 2) ** 0.5
                if d <= limit and (best is None or d < best):
                    best = d
    return None if best is None else round(best, 1)


def region(plan, tx, ty):
    """Onde o tile fica na planta nova."""
    for v in plan["volumes"]:
        t = v["tiles"]
        if t[0] <= tx <= t[2] and t[1] <= ty <= t[3]:
            return {"entorno": "fosso", "muralha": "muralha", "construcao": "construção %s" % v["id"],
                    "peca": "peça %s" % v["id"], "fonte": "fonte F1", "parapeito": "parapeito da ponte"}[v["tipo"]]
    if INTERIOR[0] <= tx <= INTERIOR[2] and INTERIOR[1] <= ty <= INTERIOR[3]:
        return "rua da cidade"
    for i, r in enumerate(plan["chao_cidade"]):
        if r[0] <= tx <= r[2] and r[1] <= ty <= r[3]:
            return "anel/portão" if i == 0 else "ponte"
    w = plan["janela"]
    if w[0] <= tx <= w[2] and w[1] <= ty <= w[3]:
        return "margem do fosso"
    return "campo"


def font(size):
    for name in ("arial.ttf", "segoeui.ttf", "DejaVuSans.ttf"):
        try:
            return ImageFont.truetype(name, size)
        except OSError:
            continue
    return ImageFont.load_default()


def panels(old, new, crop, px, marks, title):
    """Três painéis lado a lado (atual, nova, diferença), norte em cima. Cada marca: (x, y, cor na atual, cor na nova, nome)."""
    x0, y0, x1, y1 = crop
    o, n = old[y0:y1, x0:x1][::-1], new[y0:y1, x0:x1][::-1]
    h, w = o.shape

    def paint(rgb):
        return Image.fromarray(rgb.astype(np.uint8), "RGB").resize((w * px, h * px), Image.NEAREST)

    base = np.full((h, w, 3), (226, 222, 208))
    a = base.copy(); a[o] = (40, 40, 40)
    b = base.copy(); b[n] = (40, 40, 40)
    d = base.copy(); d[o & n] = (150, 150, 150); d[n & ~o] = (214, 40, 40); d[o & ~n] = (40, 90, 214)
    imgs = [paint(a), paint(b), paint(d)]
    names = ["ATUAL (servidor hoje)", "NOVA (%s)" % title, "DIFERENÇA: vermelho passa a bloquear, azul deixa de bloquear"]
    gap, top = 12, 24
    small, big = font(11), font(14)
    sheet = Image.new("RGB", (3 * w * px + 2 * gap, h * px + top), (255, 255, 255))
    pen = ImageDraw.Draw(sheet)
    for i, im in enumerate(imgs):
        ox = i * (w * px + gap)
        sheet.paste(im, (ox, top))
        pen.text((ox + 4, 4), names[i], fill=(0, 0, 0), font=big)
        q = ImageDraw.Draw(sheet)
        # zona segura do servidor (retângulo) em verde
        tx0, ty0, tx1, ty1 = TOWN[0] / CELL, TOWN[1] / CELL, (TOWN[2] + 1) / CELL, (TOWN[3] + 1) / CELL
        q.rectangle([ox + (tx0 - x0) * px, top + (y1 - ty1) * px, ox + (tx1 - x0) * px, top + (y1 - ty0) * px], outline=(0, 150, 0))
        for (mx, my, color_old, color_new, label) in marks:
            color = color_old if i == 0 else color_new
            if color is None:
                continue
            cx, cy = ox + (mx / CELL - x0) * px, top + (y1 - my / CELL) * px
            if not (0 <= cx - ox <= w * px and 0 <= cy - top <= h * px):
                continue
            rr = max(2, px)
            q.ellipse([cx - rr, cy - rr, cx + rr, cy + rr], fill=color, outline=(0, 0, 0))
            if label and px >= 3:
                q.text((cx + rr + 1, cy - 7), label, fill=(0, 0, 0), font=small)
    return sheet


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--nova", required=True)
    ap.add_argument("--saida", required=True)
    ap.add_argument("--nome", default="cena")
    args = ap.parse_args()
    os.makedirs(args.saida, exist_ok=True)
    old, new = current_grid(), load_bits(args.nova)
    plan = json.load(open(os.path.join(ENV, "bloqueio.json"), encoding="utf-8"))
    att = None
    if os.path.exists(ATT):
        raw = open(ATT, "rb").read()[3:]
        att = (np.frombuffer(raw[:65536], dtype=np.uint8).reshape(256, 256) & 4) != 0
    w = plan["janela"]
    win = np.zeros_like(old)
    win[w[1] * 2:(w[3] + 1) * 2, w[0] * 2:(w[2] + 1) * 2] = True
    town = np.zeros_like(old)
    town[TOWN[1] // CELL:(TOWN[3] + 1) // CELL, TOWN[0] // CELL:(TOWN[2] + 1) // CELL] = True
    diff = old != new
    rep = {"celulas": GRID * GRID, "bloqueadas_atual": int(old.sum()), "bloqueadas_nova": int(new.sum()),
           "mudam": int(diff.sum()), "passam_a_bloquear": int((new & ~old).sum()), "deixam_de_bloquear": int((old & ~new).sum()),
           "mudam_na_janela_da_cidade": int((diff & win).sum()), "mudam_fora_da_janela": int((diff & ~win).sum()),
           "mudam_na_zona_segura": int((diff & town).sum()),
           "zona_segura_bloqueada_atual": int((old & town).sum()), "zona_segura_bloqueada_nova": int((new & town).sum()),
           "zona_segura_celulas": int(town.sum())}

    gate_list = gates()
    spawn = (from_tile(142), from_tile(126))
    points = [("Nascimento, renascer, Pergaminho de Retorno, /move lorencia, volta do Vale", *spawn, "MapCatalog.cs:71 e :94")]
    points.append(("Personagens de teste do DevelopmentSeed (nascimento + 120 em y)", spawn[0], spawn[1] + 120, "DevelopmentSeed.cs:92 e :101"))
    points += [(n, x, y, src) for n, x, y, src in npcs()]
    for i, (gx, gy) in enumerate([(131, 88), (173, 125), (94, 125), (94, 130), (131, 148)]):
        points.append(("Guarda da Cidade %d" % (i + 1), from_tile(gx), from_tile(gy), "MonsterCatalog.cs:80"))
    for a, b, c, d, to in gate_list:
        points.append(("Saída para o mapa %d (centro)" % to, (a + c) // 2, (b + d) // 2, "MapTravelRules.cs:34-36"))
    points.append(("Chegada de quem vem de Noria", from_tile(215), from_tile(239), "MapTravelRules.cs:37"))
    points.append(("Chegada de quem vem de Devias", from_tile(14), from_tile(39), "MapTravelRules.cs:38"))
    # opções dos conflitos (não estão no código: são as propostas registradas)
    points.append(("[opção C-1] nascimento em (144, 127), proposta da #165", from_tile(144), from_tile(127), "DECISIONS #165"))
    points.append(("[opção C-1] nascimento em (143, 130), LAYOUT C-1", from_tile(143), from_tile(130), "LORENCIA_MAP_LAYOUT.md C-1"))
    points.append(("[opção C-2] Treinador em (122, 110), Season 6", from_tile(122), from_tile(110), "LORENCIA_MAP_LAYOUT.md C-2"))
    # De onde o jogador anda: a rua da cidade ligada ao nascimento (atual) ou à entrada proposta (144, 127) na nova.
    seeds = [spawn, (from_tile(144), from_tile(127))]
    reach_old, reach_new = reachable(old, seeds), reachable(new, seeds)
    rows = []
    for name, x, y, src in points:
        tx, ty = x // UPT, y // UPT
        r = {"nome": name, "unidades": [x, y], "tile": [tx, ty], "fonte": src,
             "atual_bloqueado": blocked(old, x, y), "nova_bloqueada": blocked(new, x, y),
             "atual_livre_raio4": free_around(old, x, y, 4), "nova_livre_raio4": free_around(new, x, y, 4),
             "regiao_nova": region(plan, tx, ty), "zona_segura": is_safe(x, y),
             "alcance_atual": talk_distance(reach_old, x, y), "alcance_nova": talk_distance(reach_new, x, y)}
        rows.append(r)

    areas = lorencia_areas()
    m_old, m_new = lorencia_spawns(old, areas, gate_list), lorencia_spawns(new, areas, gate_list)
    i_old, i_new = invasion_spawns(old, gate_list), invasion_spawns(new, gate_list)

    def moved(a, b):
        return [(p, q) for p, q in zip(a, b) if (p[2], p[3]) != (q[2], q[3])]

    mon = {"total": len(m_old), "mudam_de_lugar": len(moved(m_old, m_new)),
           "primeiro_que_muda": next((p[0] for p, q in zip(m_old, m_new) if (p[2], p[3]) != (q[2], q[3])), None),
           "lugar_atual_bloqueado_na_nova": sum(blocked(new, p[2], p[3]) for p in m_old),
           "lugar_novo_bloqueado_na_nova": sum(blocked(new, q[2], q[3]) for q in m_new),
           "lugar_novo_na_zona_segura": sum(is_safe(q[2], q[3]) for q in m_new),
           "lugar_novo_na_janela_da_cidade": sum(w[0] <= q[2] // UPT <= w[2] and w[1] <= q[3] // UPT <= w[3] for q in m_new),
           "lugar_novo_em_tile_bloqueado_do_original": None if att is None else sum(bool(att[q[3] // UPT, q[2] // UPT]) for q in m_new),
           "lugar_atual_em_tile_bloqueado_do_original": None if att is None else sum(bool(att[p[3] // UPT, p[2] // UPT]) for p in m_old)}
    by_name = {}
    for p, q in zip(m_old, m_new):
        e = by_name.setdefault(p[1], [0, 0])
        e[0] += 1
        e[1] += (p[2], p[3]) != (q[2], q[3])
    mon["por_monstro"] = by_name
    inv = {"total": len(i_old), "mudam_de_lugar": len(moved(i_old, i_new)),
           "lugar_atual_bloqueado_na_nova": sum(blocked(new, p[2], p[3]) for p in i_old),
           "lugar_novo_bloqueado_na_nova": sum(blocked(new, q[2], q[3]) for q in i_new),
           "lugar_novo_na_janela_da_cidade": sum(w[0] <= q[2] // UPT <= w[2] and w[1] <= q[3] // UPT <= w[3] for q in i_new),
           "lugar_novo_fora_da_zona_segura_e_na_regiao_do_fosso_ou_ponte": [
               (q[1], q[0], q[2] // UPT, q[3] // UPT, region(plan, q[2] // UPT, q[3] // UPT)) for q in i_new
               if w[0] <= q[2] // UPT <= w[2] and w[1] <= q[3] // UPT <= w[3]]}

    # pontos que mudam de situação
    # marca: vermelha se o ponto cai em célula bloqueada, laranja se só encosta (teste #119, raio 4), amarela se livre
    def color(b, free4):
        return (230, 30, 30) if b else ((245, 140, 0) if not free4 else (250, 220, 0))
    marks = [(r["unidades"][0], r["unidades"][1], color(r["atual_bloqueado"], r["atual_livre_raio4"]),
              color(r["nova_bloqueada"], r["nova_livre_raio4"]), "") for r in rows]
    marks_city = [(*m[:4], r["nome"].split(" (")[0].split(",")[0][:24]) for m, r in zip(marks, rows)]
    mon_marks = [(p[2], p[3], (160, 0, 160), (160, 0, 160), "") for p in m_old]
    mon_marks_new = [(q[2], q[3], None, (160, 0, 160), "") for q in m_new]
    # no mapa inteiro: os monstros (roxo) onde nascem hoje (painel atual) e onde nasceriam com a grade nova
    full = marks + [(m[0], m[1], m[2], None, "") for m in mon_marks] + [(m[0], m[1], None, m[3], "") for m in mon_marks_new]
    panels(old, new, (0, 0, GRID, GRID), 1, full, args.nome).save(os.path.join(args.saida, "comparacao_%s_mapa.png" % args.nome))
    panels(old, new, (w[0] * 2, w[1] * 2, (w[2] + 1) * 2, (w[3] + 1) * 2), 4, marks_city, args.nome).save(
        os.path.join(args.saida, "comparacao_%s_cidade.png" % args.nome))

    data = {"contagem": rep, "pontos": rows, "monstros": mon, "invasoes": inv,
            "monstros_atual": m_old, "monstros_nova": m_new, "invasoes_atual": i_old, "invasoes_nova": i_new}
    json.dump(data, open(os.path.join(args.saida, "pontos_%s.json" % args.nome), "w", encoding="utf-8"), ensure_ascii=False, indent=1)

    yes = lambda b: "sim" if b else "não"
    md = ["# Grade de Lorencia: atual × %s" % args.nome, "",
          "| Conta | Valor |", "|---|---|"] + ["| %s | %s |" % (k.replace("_", " "), v) for k, v in rep.items()] + [
          "", "## Pontos fixos", "",
          "Alcance: a menor distância (unidades; 8 = 1 tile) de uma célula livre ligada à rua até o ponto; o servidor aceita "
          "falar com NPC a até 50 (ShopCatalog.InteractRange). \"fora\" = nenhuma célula ligada a até 50.", "",
          "| Ponto | Tile | Fonte | Bloqueado hoje | Bloqueado na nova | Livre a 4 unidades na nova (teste #119) | Alcance hoje | Alcance na nova | Na planta nova | Zona segura |",
          "|---|---|---|---|---|---|---|---|---|---|"]
    fmt = lambda v: "fora" if v is None else str(v)
    for r in rows:
        md.append("| %s | (%d, %d) | %s | %s | %s | %s | %s | %s | %s | %s |" % (
            r["nome"], r["tile"][0], r["tile"][1], r["fonte"], yes(r["atual_bloqueado"]), yes(r["nova_bloqueada"]),
            yes(r["nova_livre_raio4"]), fmt(r["alcance_atual"]), fmt(r["alcance_nova"]), r["regiao_nova"], yes(r["zona_segura"])))
    md += ["", "## Monstros de Lorencia (290, sorteio com semente 118)", "", "```", json.dumps({k: v for k, v in mon.items()}, ensure_ascii=False, indent=1), "```",
           "", "## Invasões em Lorencia (35, semente 977)", "", "```", json.dumps(inv, ensure_ascii=False, indent=1), "```"]
    open(os.path.join(args.saida, "pontos_%s.md" % args.nome), "w", encoding="utf-8").write("\n".join(md) + "\n")
    print(json.dumps(rep, ensure_ascii=False))
    for r in rows:
        if r["atual_bloqueado"] != r["nova_bloqueada"] or r["atual_livre_raio4"] != r["nova_livre_raio4"] or r["nova_bloqueada"]:
            print("PONTO MUDA: %-60s tile %s  bloqueado %s->%s  livre4 %s->%s  %s" % (
                r["nome"], r["tile"], r["atual_bloqueado"], r["nova_bloqueada"], r["atual_livre_raio4"], r["nova_livre_raio4"], r["regiao_nova"]))
    print("monstros:", json.dumps({k: v for k, v in mon.items() if k != "por_monstro"}, ensure_ascii=False))
    print("por monstro (total, mudam):", mon["por_monstro"])
    print("invasões:", json.dumps({k: v for k, v in inv.items()}, ensure_ascii=False))


if __name__ == "__main__":
    main()
