# -*- coding: utf-8 -*-
"""Provas do lote 2 (Golpe Mortal, 908; VFX 2026-12-08), a partir do que filmar_efeitos.gd gravou no jogo.

    python montar_lote2.py <tomadas do lote 2> <tomadas do lote 1> <pasta de saida>

  * um .mp4 e uma folha .jpg por tomada golpe_mortal_* (como o lote 1);
  * lado_a_lado_estocadas_<vista>.jpg: Estocada x Empalar (tomadas do lote 1) x Golpe Mortal, alvo unico e com os dois
    vizinhos (simulacao da D3), no quadro do impacto (+4 quadros), de lado, de frente e de costas;
  * medidas.txt: as linhas de cada relato.txt.
So imagem do nosso jogo.
"""
import glob
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from montar_lote1 import CAST, CROP, WIDE, born_of, grid, movie, tile  # noqa: E402

VIEWS = {"lado": "de lado", "frente": "de frente", "costas": "de costas", "longe": "de lado, alvo a 6 m",
         "baixo": "de lado, graficos Baixo", "medio": "de lado, graficos Medio", "morto": "de lado, heroi morto antes do golpe"}


def impact_frame(take_dir):
    take = os.path.basename(take_dir)
    born = born_of(take_dir, take)
    if born is None:
        return None
    return os.path.join(take_dir, take, "%04d.jpg" % (born - CAST - 1 + 4))


def main():
    src, lote1, dst = sys.argv[1], sys.argv[2], sys.argv[3]
    os.makedirs(dst, exist_ok=True)
    lines = []
    for take_dir in sorted(glob.glob(os.path.join(src, "golpe_mortal_*"))):
        take = os.path.basename(take_dir)
        frames = os.path.join(take_dir, take)
        if not os.path.isdir(frames):
            continue
        with open(os.path.join(take_dir, "relato.txt"), encoding="utf-8") as f:
            lines += [l.rstrip() for l in f if l.startswith("   ")]
        movie(frames, os.path.join(dst, take + ".mp4"))
        born = born_of(take_dir, take)
        if born is None:
            continue
        b = born - CAST - 1
        parts = take.split("_")
        wide = parts[2] == "longe"
        picks = [(-6, "preparo"), (-2, "antes"), (0, "golpe (32%)"), (2, ""), (4, ""), (8, ""), (14, ""), (22, "")]
        tiles = []
        for k, label in picks:
            path = os.path.join(frames, "%04d.jpg" % (b + k))
            if os.path.exists(path):
                tiles.append(tile(path, "%+.2f s %s" % (k / 60.0, label), crop=WIDE if wide else CROP))
        if tiles:
            view = VIEWS.get(parts[-1], VIEWS.get(parts[2], parts[2]))
            if parts[-1] == "vizinhos":
                view = VIEWS[parts[2]] + ", alvo + 2 vizinhos a 1,2 m (SIMULACAO da D3)"
            grid(tiles, "Golpe Mortal (908), %s - camera do jogo" % view, os.path.join(dst, "folha_%s.jpg" % take))
    for view in ("lado", "frente", "costas"):
        cells = [("Estocada (902)", os.path.join(lote1, "golpe_estocada_" + view)),
                 ("Empalar (910)", os.path.join(lote1, "golpe_empalar_" + view)),
                 ("Golpe Mortal (908)", os.path.join(src, "golpe_mortal_" + view)),
                 ("Mortal + 2 vizinhos (simul. D3)", os.path.join(src, "golpe_mortal_%s_vizinhos" % view))]
        tiles = []
        for label, d in cells:
            path = impact_frame(d) if os.path.isdir(d) else None
            if path and os.path.exists(path):
                tiles.append(tile(path, label + " +0,07 s", 0.6))
        if tiles:
            grid(tiles, "Estocadas no quadro do impacto (+4 quadros), %s" % VIEWS[view],
                 os.path.join(dst, "lado_a_lado_estocadas_%s.jpg" % view), cols=2)
    with open(os.path.join(dst, "medidas.txt"), "w", encoding="utf-8") as f:
        f.write("\n".join(lines) + "\n")
    print("\n".join(lines))


if __name__ == "__main__":
    main()
