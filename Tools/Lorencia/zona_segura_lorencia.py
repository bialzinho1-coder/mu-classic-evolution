# -*- coding: utf-8 -*-
"""Confere a zona segura nova de Lorencia (DEC-139, etapa 4, conflito C-3) contra a grade de paredes, sem mexer no projeto.

    python Tools/Lorencia/zona_segura_lorencia.py --grade C:/tmp/lorencia_promocao/grade/grade_lorencia_cena.bin
                                                  --saida C:/tmp/lorencia_promocao/zona

A zona é a soma de retângulos que o pacote da promoção põe em MapCatalog (o "chao_cidade" de bloqueio.json): o interior
da muralha com o anel e os vãos dos portões, e as quatro pontes inteiras. Mede:
  - tiles andáveis da cidade fora da zona e tiles de campo dentro (a cidade = o chão livre ligado ao nascimento sem passar
    da cabeceira de fora de uma ponte);
  - por onde o chão livre de dentro encosta no de fora (devem ser só as quatro cabeceiras);
  - nascimento, NPCs, guardas, chegadas e o sorteio dos monstros e das invasões com a zona nova.
Grava zona_segura_nova.png (zona nova em verde por cima da grade; retângulo antigo em contorno vermelho) e zona_segura.json.
"""
import argparse, json, os, sys
from collections import deque
import numpy as np
from PIL import Image, ImageDraw

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import comparar_grade_lorencia as c   # noqa: E402

ZONE_TILES = [(111, 105, 156, 150), (132, 89, 135, 104), (132, 151, 135, 166), (96, 126, 110, 129), (157, 126, 172, 129)]
NAMES = ["interior da muralha", "ponte sul", "ponte norte", "ponte oeste", "ponte leste"]
OLD = (95, 89, 172, 147)
SPAWN = (144, 127)
UPT, CELL = 8, 4


def in_zone(x, y):
    # intervalos semiabertos, como MapCatalog.IsInTown: o fim de um tile é o começo do seguinte
    return any(a * UPT <= x < (b + 1) * UPT and cc * UPT <= y < (d + 1) * UPT for a, cc, b, d in ZONE_TILES)


def tile_in_zone(tx, ty):
    return in_zone(tx * UPT + 4, ty * UPT + 4)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--grade", required=True)
    ap.add_argument("--saida", required=True)
    args = ap.parse_args()
    os.makedirs(args.saida, exist_ok=True)
    g = c.load_bits(args.grade)
    free = lambda tx, ty: not any(g[ty * 2 + j, tx * 2 + i] for i in (0, 1) for j in (0, 1))   # tile inteiro livre
    part = lambda tx, ty: not all(g[ty * 2 + j, tx * 2 + i] for i in (0, 1) for j in (0, 1))   # algum pedaço livre

    # a cidade: chão livre ligado ao nascimento, sem passar para fora da cabeceira de uma ponte (a fileira seguinte é campo)
    heads = {(tx, 88) for tx in range(132, 136)} | {(tx, 167) for tx in range(132, 136)} | \
            {(95, ty) for ty in range(126, 130)} | {(173, ty) for ty in range(126, 130)}
    city, queue = {SPAWN}, deque([SPAWN])
    while queue:
        tx, ty = queue.popleft()
        for n in ((tx + 1, ty), (tx - 1, ty), (tx, ty + 1), (tx, ty - 1)):
            if n not in city and n not in heads and part(*n):
                city.add(n)
                queue.append(n)
    city_out = sorted(t for t in city if not tile_in_zone(*t))
    zone_free = [(tx, ty) for a, cc, b, d in ZONE_TILES for tx in range(a, b + 1) for ty in range(cc, d + 1) if part(tx, ty)]
    field_in = sorted(set(t for t in zone_free if t not in city))
    # por onde o livre de dentro encosta no livre de fora
    contacts = set()
    for (tx, ty) in set(zone_free):
        for n in ((tx + 1, ty), (tx - 1, ty), (tx, ty + 1), (tx, ty - 1)):
            if part(*n) and not tile_in_zone(*n):
                contacts.add(n)
    old_field_in = sum(1 for tx in range(OLD[0], OLD[2] + 1) for ty in range(OLD[1], OLD[3] + 1) if part(tx, ty) and (tx, ty) not in city)
    old_city_out = sum(1 for (tx, ty) in city if not (OLD[0] <= tx <= OLD[2] and OLD[1] <= ty <= OLD[3]))

    # pontos
    points = [("nascimento", *SPAWN)] + [(n, x // UPT, y // UPT) for n, x, y, _ in c.npcs()] + \
             [("guarda", 131, 88), ("guarda", 173, 125), ("guarda", 94, 125), ("guarda", 94, 130), ("guarda", 131, 148)] + \
             [("chegada de Noria", 215, 239), ("chegada de Devias", 14, 39), ("seed de teste", 133, 92)]
    pts = [{"nome": n, "tile": [tx, ty], "dentro": tile_in_zone(tx, ty)} for n, tx, ty in points]

    # sorteios com a zona nova (o mesmo código do comparador, trocando a regra da zona)
    gates = c.gates()
    areas = c.lorencia_areas()
    old_safe = c.is_safe
    m_rect, i_rect = c.lorencia_spawns(g, areas, gates), c.invasion_spawns(g, gates)
    c.is_safe = in_zone
    m_zone, i_zone = c.lorencia_spawns(g, areas, gates), c.invasion_spawns(g, gates)
    c.is_safe = old_safe
    moved = lambda a, b: sum((p[2], p[3]) != (q[2], q[3]) for p, q in zip(a, b))
    area_hits = [a for a in areas if any(not (a[2] < z[0] or a[1] > z[2] or a[4] < z[1] or a[3] > z[3]) for z in ZONE_TILES)]
    report = {
        "retangulos_tiles": dict(zip(NAMES, ZONE_TILES)),
        "tiles_da_cidade": len(city), "cidade_fora_da_zona": city_out, "campo_dentro_da_zona": field_in,
        "contatos_do_livre_de_dentro_com_o_de_fora": sorted(contacts),
        "com_o_retangulo_antigo": {"campo_dentro": old_field_in, "cidade_fora": old_city_out},
        "pontos": pts,
        "areas_de_monstro_que_tocam_a_zona": area_hits,
        "monstros_dentro_da_zona": sum(in_zone(q[2], q[3]) for q in m_zone),
        "monstros_que_mudam_pela_zona_nova (grade cena, retangulo -> zona nova)": moved(m_rect, m_zone),
        "invasoes_dentro_da_zona": sum(in_zone(q[2], q[3]) for q in i_zone),
        "invasoes_que_mudam_pela_zona_nova": moved(i_rect, i_zone),
        "invasoes_zona_nova": i_zone,
    }
    json.dump(report, open(os.path.join(args.saida, "zona_segura.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)

    # imagem: a janela da cidade, 8 px por tile, norte em cima
    x0, y0, x1, y1, px = 88, 82, 180, 172, 8
    img = Image.new("RGB", ((x1 - x0 + 1) * px, (y1 - y0 + 1) * px + 44), (255, 255, 255))
    d = ImageDraw.Draw(img, "RGBA")
    top = 44
    for ty in range(y0, y1 + 1):
        for tx in range(x0, x1 + 1):
            X, Y = (tx - x0) * px, top + (y1 - ty) * px
            col = (226, 222, 208) if free(tx, ty) else ((160, 156, 146) if part(tx, ty) else (40, 40, 40))
            d.rectangle([X, Y, X + px - 1, Y + px - 1], fill=col)
            if tile_in_zone(tx, ty):
                d.rectangle([X, Y, X + px - 1, Y + px - 1], fill=(40, 170, 60, 110))
    ox0, oy0, ox1, oy1 = OLD
    d.rectangle([(ox0 - x0) * px, top + (y1 - oy1) * px, (ox1 + 1 - x0) * px, top + (y1 - oy0 + 1) * px], outline=(220, 30, 30), width=2)
    for p in pts:
        tx, ty = p["tile"]
        if x0 <= tx <= x1 and y0 <= ty <= y1:
            X, Y = (tx - x0) * px + px / 2, top + (y1 - ty) * px + px / 2
            d.ellipse([X - 4, Y - 4, X + 4, Y + 4], fill=(250, 210, 0) if p["dentro"] else (40, 110, 230), outline=(0, 0, 0))
    font = c.font(14)
    d.text((6, 4), "Zona segura nova (verde) sobre a grade 'cena'. Vermelho: o retângulo antigo 95-172 x 89-147.", fill=(0, 0, 0), font=font)
    d.text((6, 23), "Pontos (nascimento, NPCs, guardas, seed): amarelo dentro, azul fora. Cinza escuro: bloqueado.", fill=(0, 0, 0), font=font)
    img.save(os.path.join(args.saida, "zona_segura_nova.png"))
    short = {k: (v if not isinstance(v, list) or len(v) < 12 else "%d itens" % len(v)) for k, v in report.items() if k != "invasoes_zona_nova"}
    print(json.dumps(short, ensure_ascii=False, indent=1))


if __name__ == "__main__":
    main()
