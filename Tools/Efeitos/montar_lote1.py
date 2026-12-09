# -*- coding: utf-8 -*-
"""Provas do lote 1 (golpes de arma de alvo unico, VFX 2026-12-08), a partir do que filmar_efeitos.gd gravou no jogo.

    python montar_lote1.py <pasta com as tomadas golpe_*> <pasta de saida>

  * um .mp4 por tomada, na velocidade do jogo (foto em todo quadro de 60/s);
  * uma folha .jpg por tomada com 8 instantes em volta do golpe (tempo em relacao ao golpe escrito em cima);
  * lado_a_lado_impacto_<vista>.jpg: os seis golpes no quadro do impacto (+4 quadros, quando a forma ja correu);
  * medidas.txt: as linhas de cada relato.txt (nascimento, posicao do clipe, tamanho da forma, fim, sobras).
As fotos de uma volta do roteiro mostram o quadro seguinte ao da linha do quadros.csv (a foto espera o desenho):
a foto n e o quadro (clique + n + 1). So imagem do nosso jogo.
"""
import csv
import glob
import os
import subprocess
import sys

from PIL import Image, ImageDraw, ImageFont

ORDER = ["ascendente", "estocada", "ciclone", "corte", "descendente", "empalar"]
NAMES = {"ascendente": "Golpe Ascendente (903)", "estocada": "Estocada (902)", "ciclone": "Ciclone (904)",
         "corte": "Corte (905)", "descendente": "Golpe Descendente (901)", "empalar": "Empalar (910)"}
VIEWS = {"lado": "de lado", "frente": "de frente", "costas": "de costas", "longe": "de lado, alvo a 6 m",
         "baixo": "de lado, graficos Baixo", "medio": "de lado, graficos Medio",
         "perto": "de lado, alvo a 2,4 m (2 casas)", "tres": "de lado, alvo a 3,6 m (3 casas)"}
CAST = 6          # quadro do clique no roteiro
CROP = (420, 150, 1180, 720)
WIDE = (100, 100, 1600, 820)  # alvo a 6 m: o herói e o alvo no mesmo recorte


def font(size):
    for name in ("arial.ttf", "DejaVuSans.ttf"):
        try:
            return ImageFont.truetype(name, size)
        except OSError:
            pass
    return ImageFont.load_default()


def movie(folder, out):
    cmd = ["ffmpeg", "-y", "-loglevel", "error", "-framerate", "60", "-i", os.path.join(folder, "%04d.jpg"),
           "-vf", "scale=960:-2", "-c:v", "libx264", "-pix_fmt", "yuv420p", "-crf", "26", "-movflags", "+faststart", out]
    subprocess.run(cmd, check=True)


def born_of(take_dir, take):
    with open(os.path.join(take_dir, "quadros.csv"), encoding="utf-8") as f:
        rows = [r for r in csv.DictReader(f, delimiter=";") if r["tomada"] == take]
    return next((int(r["quadro"]) for r in rows if int(r["raizes"]) > 0), None)


def tile(path, label, scale=0.5, crop=CROP):
    im = Image.open(path).convert("RGB").crop(crop)
    im = im.resize((int(im.width * scale), int(im.height * scale)))
    d = ImageDraw.Draw(im)
    d.rectangle((0, 0, im.width, 22), fill=(0, 0, 0))
    d.text((5, 3), label, fill=(255, 235, 140), font=font(15))
    return im


def grid(tiles, title, out, cols=4):
    tw, th = tiles[0].size
    rows = (len(tiles) + cols - 1) // cols
    im = Image.new("RGB", (tw * cols, th * rows + 30), (22, 24, 28))
    d = ImageDraw.Draw(im)
    d.text((8, 5), title, fill=(240, 230, 190), font=font(18))
    for i, t in enumerate(tiles):
        im.paste(t, ((i % cols) * tw, 30 + (i // cols) * th))
    im.save(out, quality=86)


def main():
    src, dst = sys.argv[1], sys.argv[2]
    os.makedirs(dst, exist_ok=True)
    lines = []
    impact = {}
    for take_dir in sorted(glob.glob(os.path.join(src, "golpe_*"))):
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
        b = born - CAST - 1  # a foto que mostra o quadro do nascimento
        parts = take.split("_")
        picks = [(-6, "preparo"), (-2, "antes"), (0, "golpe (32%)"), (2, ""), (4, ""), (8, ""), (14, ""), (22, "")]
        tiles = []
        for k, label in picks:
            path = os.path.join(frames, "%04d.jpg" % (b + k))
            if os.path.exists(path):
                tiles.append(tile(path, "%+.2f s %s" % (k / 60.0, label), crop=WIDE if parts[-1] in ("longe", "tres") else CROP))
        if tiles:
            title = "%s, %s - camera do jogo" % (NAMES.get(parts[1], take), VIEWS.get(parts[-1], parts[-1]))
            grid(tiles, title, os.path.join(dst, "folha_%s.jpg" % take))
        key = parts[2] if len(parts) == 3 else parts[3]
        impact.setdefault(key, {})[parts[1]] = os.path.join(frames, "%04d.jpg" % (b + 4))
    for view, by in impact.items():
        tiles = [tile(by[n], NAMES[n] + " +0,07 s", 0.6 if view != "longe" else 0.4, WIDE if view == "longe" else CROP)
                 for n in ORDER if n in by and os.path.exists(by[n])]
        if tiles:
            grid(tiles, "Lote 1 - os golpes no quadro do impacto (+4 quadros), %s" % VIEWS.get(view, view),
                 os.path.join(dst, "lado_a_lado_impacto_%s.jpg" % view), cols=3)
    with open(os.path.join(dst, "medidas.txt"), "w", encoding="utf-8") as f:
        f.write("\n".join(lines) + "\n")
    print("\n".join(lines))


if __name__ == "__main__":
    main()
