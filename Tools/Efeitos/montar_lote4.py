# -*- coding: utf-8 -*-
"""Provas do lote 4 (Combo #87; VFX 2026-12-08), a partir do que filmar_efeitos.gd gravou.

    python montar_lote4.py <tomadas do lote 4> <pasta de saida>

  * um .mp4 por tomada combo_* (a sequencia inteira dos tres golpes, 60 quadros/s, velocidade do jogo);
  * uma folha .jpg por tomada: o impacto de cada golpe e o Combo do nascimento ao fim;
  * lado_a_lado_combo.jpg: o 3o golpe sem Combo x com Combo, para cada golpe que fecha (Giratorio, Furioso, Mortal);
  * medidas.txt: as linhas de cada relato.txt (e o custo).
So imagem do nosso jogo.
"""
import glob
import os
import re
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from montar_lote1 import grid, movie, tile  # noqa: E402

CROP = (350, 60, 1250, 760)
NAMES = {"giratorio": "fecha com o Giratorio (906)", "furioso": "fecha com o Furioso (907)", "mortal": "fecha com o Mortal (908)"}
VIEWS = {"lado": "de lado", "frente": "de frente", "costas": "de costas"}
THIRD = 6 + 2 * 54  # quadro do 3o clique (COMBO_GAP 54 no roteiro)


def relato(take_dir):
    with open(os.path.join(take_dir, "relato.txt"), encoding="utf-8") as f:
        return [l.rstrip() for l in f if l.startswith("   ") or l.startswith("qualidade") or l.startswith("medida")]


def born(lines, what):
    for l in lines:
        m = re.search(what, l)
        if m:
            return int(m.group(1))
    return None


def main():
    src, dst = sys.argv[1], sys.argv[2]
    os.makedirs(dst, exist_ok=True)
    out = []
    combo_at = {}
    for take_dir in sorted(glob.glob(os.path.join(src, "combo_*"))) + sorted(glob.glob(os.path.join(src, "custo_lote4"))):
        take = os.path.basename(take_dir)
        if not os.path.exists(os.path.join(take_dir, "relato.txt")):
            continue
        lines = relato(take_dir)
        out += lines
        frames = os.path.join(take_dir, take)
        if not os.path.isdir(frames):
            continue
        movie(frames, os.path.join(dst, take + ".mp4"))
        parts = take.split("_")
        b = born(lines, r"Combo nasce no quadro (\d+)")
        if b is not None:
            combo_at[take] = b
        else:
            b = combo_at.get("combo_%s_%s" % (parts[1], parts[2]), THIRD + 16)  # sem Combo: o mesmo quadro do golpe que fecha
        picks = [(22, "1o golpe (Estocada)"), (76, "2o golpe"), (b - 6, "3o golpe, -0,10 s"), (b, "impacto do 3o: Combo nasce" if "sem" not in parts else "impacto do 3o (sem Combo)"),
                 (b + 3, "+0,05 s"), (b + 6, "+0,10 s"), (b + 12, "+0,20 s"), (b + 24, "+0,40 s"), (b + 36, "+0,60 s"), (b + 42, "+0,70 s")]
        tiles = [tile(os.path.join(frames, "%04d.jpg" % k), label, 0.45, CROP) for k, label in picks if os.path.exists(os.path.join(frames, "%04d.jpg" % k))]
        if tiles:
            extra = {"sem": ", SEM Combo", "baixo": ", graficos Baixo", "medio": ", graficos Medio"}.get(parts[-1], "")
            grid(tiles, "Combo %s, %s%s - camera do jogo, movimento proprio (hab8)" % (NAMES[parts[1]], VIEWS[parts[2]], extra),
                 os.path.join(dst, "folha_%s.jpg" % take), cols=5)
    # lado a lado: o 3o golpe sem Combo x com Combo
    tiles = []
    for closer in ("giratorio", "furioso", "mortal"):
        com, sem = "combo_%s_lado" % closer, "combo_%s_lado_sem" % closer
        b = combo_at.get(com)
        if b is None:
            continue
        for take, k, label in ((sem, b + 6, "SEM Combo +0,10 s"), (com, b + 6, "COM Combo +0,10 s"), (com, b + 18, "COM Combo +0,30 s")):
            path = os.path.join(src, take, take, "%04d.jpg" % k)
            if os.path.exists(path):
                tiles.append(tile(path, "%s: %s" % (closer.capitalize(), label), 0.45, CROP))
    if tiles:
        grid(tiles, "Lote 4 - o 3o golpe sem Combo x com Combo (de lado, camera do jogo)", os.path.join(dst, "lado_a_lado_combo.jpg"), cols=3)
    with open(os.path.join(dst, "medidas.txt"), "w", encoding="utf-8") as f:
        f.write("\n".join(out) + "\n")
    print("\n".join(out))


if __name__ == "__main__":
    main()
