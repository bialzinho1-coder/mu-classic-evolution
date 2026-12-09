# -*- coding: utf-8 -*-
"""Provas da integracao efeito + movimento proprio (VFX 2026-12-08), a partir do que filmar_efeitos.gd gravou.

    python montar_juntas.py <tomadas junto_*> <pasta de saida>

  * um .mp4 por tomada (do Idle ao Idle, velocidade do jogo; aproximacao: do clique no atalho ate o golpe);
  * os_onze_no_impacto.jpg: as onze habilidades de lado, no quadro do impacto (+4 quadros);
  * medidas.txt: as linhas de cada relato.txt (clipe, fracao no nascimento, ponta da espada contra a forma).
So imagem do nosso jogo.
"""
import glob
import os
import re
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from montar_lote1 import grid, movie, tile  # noqa: E402

ORDER = [("ascendente", "Golpe Ascendente (903)"), ("estocada", "Estocada (902)"), ("ciclone", "Ciclone (904)"),
         ("corte", "Corte (905)"), ("descendente", "Golpe Descendente (901)"), ("empalar", "Empalar (910)"),
         ("mortal", "Golpe Mortal (908)"), ("giratorio", "Golpe Giratorio (906)"), ("furioso", "Golpe Furioso (907)"),
         ("defesa", "Defesa (911)"), ("fortaleza", "Fortaleza Maior (909)")]
CROP = (380, 100, 1220, 760)
FIRST = 3  # a primeira foto e o quadro (clique - 3)


def main():
    src, dst = sys.argv[1], sys.argv[2]
    os.makedirs(dst, exist_ok=True)
    lines = []
    born = {}
    for take_dir in sorted(glob.glob(os.path.join(src, "junto_*"))):
        take = os.path.basename(take_dir)
        frames = os.path.join(take_dir, take)
        if not os.path.isdir(frames):
            continue
        with open(os.path.join(take_dir, "relato.txt"), encoding="utf-8") as f:
            for l in f:
                if l.startswith("   ") or l.startswith("clipes novos"):
                    lines.append(l.rstrip())
                m = re.search(r"nasce no quadro (\d+)", l)
                if m and take not in born:
                    born[take] = int(m.group(1))
        movie(frames, os.path.join(dst, take + ".mp4"))
    tiles = []
    for key, label in ORDER:
        take = "junto_%s_lado" % key
        if take not in born:
            continue
        k = 12 if key in ("defesa", "fortaleza") else 4  # os buffs: o lancamento ja aberto (+0,2 s)
        path = os.path.join(src, take, take, "%04d.jpg" % (born[take] - FIRST + k))
        if os.path.exists(path):
            tiles.append(tile(path, "%s +%.2f s" % (label, k / 60.0), 0.45, CROP))
    if tiles:
        grid(tiles, "As onze habilidades do Dark Knight com o movimento proprio, de lado, no impacto - camera do jogo",
             os.path.join(dst, "os_onze_no_impacto.jpg"), cols=4)
    with open(os.path.join(dst, "medidas.txt"), "w", encoding="utf-8") as f:
        f.write("\n".join(lines) + "\n")
    print("\n".join(lines))


if __name__ == "__main__":
    main()
