# -*- coding: utf-8 -*-
"""Provas do lote 3 (Defesa 911 e Fortaleza Maior 909; VFX 2026-12-08), a partir do que filmar_efeitos.gd gravou.

    python montar_lote3.py <tomadas do lote 3> <pasta de saida>

  * um .mp4 por tomada buff_* (60 quadros/s, velocidade do jogo);
  * uma folha .jpg por tomada: lancamento (antes, no gesto, +0,05 ... +0,5 s) e, nas longas, o sinal ativo ao longo do tempo;
  * lado_a_lado_buffs.jpg: Defesa e Fortaleza (lancamento e sinal ativo) ao lado das auras que ja existem;
  * medidas.txt: as linhas de cada relato.txt.
So imagem do nosso jogo.
"""
import csv
import glob
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from montar_lote1 import grid, movie, tile  # noqa: E402

CAST = 6
CROP = (500, 120, 1100, 700)
WIDE = (150, 80, 1450, 760)
NAMES = {"defesa": "Defesa (911)", "fortaleza": "Fortaleza Maior (909)"}
VIEWS = {"lado": "de lado", "frente": "de frente", "costas": "de costas", "ativo": "sinal ativo: parado, andando, atacando",
         "fim": "o fim (acaba sozinho)", "morto": "heroi morto com o buff ativo",
         "renascer": "morre com o buff ativo e renasce 3,5 s depois (o sinal volta se o relogio corre)", "baixo": "de lado, graficos Baixo",
         "medio": "de lado, graficos Medio", "comparar": "ao lado das auras que ja existem"}


def launch_of(take_dir, take):
    """Quadro (do quadros.csv) em que o lancamento nasce: o primeiro com raiz de efeito depois do clique."""
    with open(os.path.join(take_dir, "quadros.csv"), encoding="utf-8") as f:
        rows = [r for r in csv.DictReader(f, delimiter=";") if r["tomada"] == take]
    return next((int(r["quadro"]) for r in rows if int(r["quadro"]) > CAST and int(r["raizes"]) > 0), None)


def main():
    src, dst = sys.argv[1], sys.argv[2]
    os.makedirs(dst, exist_ok=True)
    lines = []
    for take_dir in sorted(glob.glob(os.path.join(src, "buff_*"))):
        take = os.path.basename(take_dir)
        frames = os.path.join(take_dir, take)
        if not os.path.isdir(frames):
            continue
        with open(os.path.join(take_dir, "relato.txt"), encoding="utf-8") as f:
            lines += [l.rstrip() for l in f if l.startswith("   ") or l.startswith("qualidade") or l.startswith("medida")]
        movie(frames, os.path.join(dst, take + ".mp4"))
        born = launch_of(take_dir, take)
        if born is None:
            continue
        b = born - CAST - 1
        parts = take.split("_")
        kind = parts[-1]
        total = len(glob.glob(os.path.join(frames, "*.jpg")))
        if kind in ("ativo", "fim", "morto", "renascer"):
            picks = [(-6, "gesto"), (0, "lancamento"), (6, "")] + [(k, "") for k in range(30, total - b, max(30, (total - b) // 9))][:9]
        else:
            picks = [(-12, "antes"), (-3, "gesto"), (0, "lancamento"), (3, ""), (6, ""), (12, ""), (24, ""), (45, "sinal ativo")]
        tiles = []
        for k, label in picks:
            path = os.path.join(frames, "%04d.jpg" % (b + k))
            if os.path.exists(path):
                tiles.append(tile(path, "%+.2f s %s" % (k / 60.0, label), crop=WIDE if kind == "comparar" else CROP))
        if tiles:
            grid(tiles, "%s, %s - camera do jogo" % (NAMES[parts[1]], VIEWS.get(kind, kind)), os.path.join(dst, "folha_%s.jpg" % take),
                 cols=3 if kind == "comparar" else 4)
    # lado a lado: os dois buffs e as auras que ja existem, no lancamento (+0,1 s) e no sinal ativo (+1,2 s)
    tiles = []
    for buff in ("defesa", "fortaleza"):
        d = os.path.join(src, "buff_%s_comparar" % buff)
        if not os.path.isdir(d):
            continue
        born = launch_of(d, os.path.basename(d))
        b = born - CAST - 1
        for k, label in ((6, "lancamento +0,10 s (auras antigas nascendo ao lado)"), (40, "+0,67 s"), (75, "sinal ativo +1,25 s")):
            path = os.path.join(d, os.path.basename(d), "%04d.jpg" % (b + k))
            if os.path.exists(path):
                tiles.append(tile(path, "%s, %s" % (NAMES[buff], label), 0.5, WIDE))
    if tiles:
        grid(tiles, "Lote 3 - Defesa e Fortaleza no heroi (centro); ao lado: Dano/Defesa Maior (esq.), Barreira de Alma, Cura (dir.)",
             os.path.join(dst, "lado_a_lado_buffs.jpg"), cols=3)
    with open(os.path.join(dst, "medidas.txt"), "w", encoding="utf-8") as f:
        f.write("\n".join(lines) + "\n")
    print("\n".join(lines))


if __name__ == "__main__":
    main()
