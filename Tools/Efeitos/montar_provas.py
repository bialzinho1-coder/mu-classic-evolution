# -*- coding: utf-8 -*-
"""Monta as provas dos efeitos (VFX, 2026-12-08) a partir do que filmar_efeitos.gd gravou dentro do jogo.

    python montar_provas.py <pasta do filmar_efeitos.gd> <pasta de saida> [pasta da rodada anterior]

  A pasta de entrada pode ter uma execucao do filmar_efeitos.gd ou varias (uma subpasta por tomada, cada uma com
  o seu quadros.csv). Com a pasta da rodada anterior, monta tambem uma folha "antes e depois" por habilidade.

  * um .mp4 por tomada (30 quadros/s, a tela inteira da camera do jogo, reduzida para 1280 de largura);
  * uma folha .jpg por efeito com 8 instantes escolhidos pelo quadros.csv (preparacao, golpe, pico, sumindo),
    cada um com o tempo em relacao ao golpe escrito em cima;
  * medidas.txt: quadro do golpe (32% do clipe) contra o quadro em que o efeito nasce, duracao e alcance.
So imagem do nosso jogo: nada daqui sai de Research/.
"""
import csv
import glob
import os
import subprocess
import sys

from PIL import Image, ImageDraw, ImageFont

FPS_GAME = 60  # filmar_efeitos.gd roda com --fixed-fps 60 e fotografa um quadro sim, outro nao
TITLES = {
    "giratorio": "Golpe Giratorio (906) - camera do jogo",
    "furioso": "Golpe Furioso (907) - camera do jogo",
    "rastro_golpe_comum": "Rastro da arma no golpe comum (Attack / Attack2) - camera do jogo, zoom 0,45",
    "rastro_habilidade": "Rastro da arma no golpe de habilidade (Furioso, depois Giratorio) - camera do jogo, zoom normal",
    "golpe": "Golpe Giratorio com o ataque automatico tentando bater todo quadro (M8)",
    "morto": "Golpe Furioso com o heroi morto antes do golpe (nao deve haver efeito)",
}
VIEWS = {"frente": "de frente", "lado": "de lado", "costas": "de costas", "andando": "andando durante o golpe",
         "novo": "golpe de novo com o anel vivo (reinicia)", "auto": "de lado", "golpe": "de lado"}


def font(size):
    for name in ("arial.ttf", "DejaVuSans.ttf"):
        try:
            return ImageFont.truetype(name, size)
        except OSError:
            pass
    return ImageFont.load_default()


def movie(folder, out, width=1280):
    if not glob.glob(os.path.join(folder, "[0-9][0-9][0-9][0-9].jpg")):
        return False
    cmd = ["ffmpeg", "-y", "-loglevel", "error", "-framerate", "30", "-i", os.path.join(folder, "%04d.jpg"),
           "-vf", "scale=%d:-2" % width, "-c:v", "libx264", "-pix_fmt", "yuv420p", "-crf", "23", "-movflags", "+faststart", out]
    subprocess.run(cmd, check=True)
    return True


def rows_of(src):
    """{tomada: (pasta das fotos, linhas)} de uma pasta com quadros.csv ou de varias subpastas com quadros.csv."""
    by = {}
    files = [os.path.join(src, "quadros.csv")] if os.path.exists(os.path.join(src, "quadros.csv")) else sorted(glob.glob(os.path.join(src, "*", "quadros.csv")))
    for path in files:
        with open(path, encoding="utf-8") as f:
            for r in csv.DictReader(f, delimiter=";"):
                by.setdefault(r["tomada"], (os.path.join(os.path.dirname(path), r["tomada"]), []))[1].append(r)
    return by


def compare(old, new, out, title):
    """As duas folhas de 8 instantes, uma em cima da outra: rodada 1 e rodada 2."""
    a, b = Image.open(old).convert("RGB"), Image.open(new).convert("RGB")
    w = max(a.width, b.width)
    im = Image.new("RGB", (w, a.height + b.height + 70), (22, 24, 28))
    d = ImageDraw.Draw(im)
    d.text((8, 6), title + " - em cima a rodada 1, embaixo a rodada 2", fill=(240, 230, 190), font=font(20))
    d.text((8, 36), "RODADA 1", fill=(255, 150, 120), font=font(16))
    im.paste(a, (0, 58))
    d.text((8, 58 + a.height - 2), "RODADA 2", fill=(150, 220, 255), font=font(16))
    im.paste(b, (0, 70 + a.height))
    im.save(out, quality=88)


def timing(rows, clip_len):
    """(quadro do clique, quadro do golpe a 32%, quadro em que o efeito nasce, quadro em que some)."""
    cast = next((int(r["quadro"]) for r in rows if r["clipe"].startswith("Skill") and float(r["posicao"]) < 0.1), None)
    impact = next((int(r["quadro"]) for r in rows if r["clipe"].startswith("Skill") and float(r["posicao"]) >= 0.32 * clip_len(r["clipe"])), None)
    born = next((int(r["quadro"]) for r in rows if int(r["raizes"]) > 0), None)
    gone = None
    if born is not None:
        gone = next((int(r["quadro"]) for r in rows if int(r["quadro"]) > born and int(r["raizes"]) == 0), None)
    return cast, impact, born, gone


def sheet(folder, out, title, picks, crop):
    """picks: [(indice da foto, legenda)]; crop: (x0, y0, x1, y1) na tela de 1600x900."""
    cw, ch = crop[2] - crop[0], crop[3] - crop[1]
    scale = 0.5
    tw, th = int(cw * scale), int(ch * scale)
    cols = 4
    rows = (len(picks) + cols - 1) // cols
    im = Image.new("RGB", (tw * cols, th * rows + 30), (22, 24, 28))
    d = ImageDraw.Draw(im)
    d.text((8, 5), title, fill=(240, 230, 190), font=font(18))
    for i, (idx, label) in enumerate(picks):
        path = os.path.join(folder, "%04d.jpg" % idx)
        if not os.path.exists(path):
            continue
        src = Image.open(path).convert("RGB").crop(crop).resize((tw, th))
        x, y = (i % cols) * tw, 30 + (i // cols) * th
        im.paste(src, (x, y))
        d.rectangle((x, y, x + tw, y + 22), fill=(0, 0, 0))
        d.text((x + 5, y + 3), label, fill=(255, 235, 140), font=font(15))
    im.save(out, quality=90)


def main():
    src, dst = sys.argv[1], sys.argv[2]
    previous = sys.argv[3] if len(sys.argv) > 3 else None
    os.makedirs(dst, exist_ok=True)
    lengths = {"SkillSpin": 28 / 30, "SkillDown": 26 / 30}
    by = rows_of(src)
    lines = []
    for take, (folder, rows) in sorted(by.items()):
        base = take.split("_")[0]
        view = take.split("_")[-1]
        name = take if base != "rastro" or take == "rastro_habilidade" else "rastro_golpe_comum"
        movie(folder, os.path.join(dst, name + ".mp4"))
        if take == "rastro_habilidade":
            frames = [i for i, r in enumerate(rows) if int(r["rastros"]) > 0]
            lines.append("%s: rastro vivo em %d de %d quadros (foto em todo quadro, 60/s); clipes %s" % (
                take, len(frames), len(rows), sorted(set(r["clipe"] for r in rows if int(r["rastros"]) > 0))))
            first = [frames[0]] if frames else [0]
            gaps = [frames[i] for i in range(1, len(frames)) if frames[i] != frames[i - 1] + 1]
            starts = first + gaps
            picks = []
            for st in starts[:2]:
                for k in (3, 7, 11, 16):
                    picks.append((st + k, "%s +%.2f s" % ("Furioso" if st == starts[0] else "Giratorio", k / FPS_GAME)))
            sheet(folder, os.path.join(dst, "folha_rastro_habilidade.jpg"), TITLES["rastro_habilidade"], picks, (160, 40, 1440, 860))
            continue
        if base == "rastro":
            frames = sorted(int(r["quadro"]) for r in rows if int(r["rastros"]) > 0)
            lines.append("%s: rastro vivo em %d de %d quadros; mais rastros ao mesmo tempo: %d" % (
                take, len(frames), len(rows), max(int(r["rastros"]) for r in rows)))
            picks = [(i, "%.2f s" % (i * 2 / FPS_GAME)) for i in (2, 4, 6, 8, 10, 12, 14, 18)]
            sheet(folder, os.path.join(dst, "folha_rastro_golpe_comum.jpg"), TITLES["rastro_golpe_comum"], picks, (480, 160, 1120, 700))
            continue
        cast, impact, born, gone = timing(rows, lambda c: lengths.get(c, 1.0))
        reach = max(float(r["alcance_m"]) for r in rows)
        peak = max(rows, key=lambda r: int(r["particulas"]))
        lines.append("%s: clique q%s, golpe (32%% do clipe) q%s, efeito nasce q%s (%+d quadros de 60/s = %+.0f ms), some q%s "
                     "(%.2f s de efeito); alcance max %.2f m; pico de particulas %s, nos %s" % (
                         take, cast, impact, born, (born - impact) if born is not None and impact is not None else 0,
                         ((born - impact) / FPS_GAME * 1000) if born is not None and impact is not None else 0,
                         gone, ((gone - born) / FPS_GAME) if gone and born else -1, reach, peak["particulas"], peak["nos"]))
        if "anel_ao_heroi_m" in rows[0]:
            ring = [float(r["anel_ao_heroi_m"]) for r in rows if float(r["anel_ao_heroi_m"]) >= 0]
            lines.append("   %s: maior distancia anel-heroi com o anel vivo %.3f m; heroi andou ate %.2f m; mais raizes de efeito ao mesmo tempo %d" % (
                take, max(ring) if ring else -1, max(float(r["heroi_andou_m"]) for r in rows), max(int(r["raizes"]) for r in rows)))
        if born is None:
            continue
        # 8 instantes: preparacao (2), golpe, logo depois, abrindo/correndo, pico, sumindo, fim
        marks = [cast + 2, (cast + born) // 2, born, born + 6, born + 18, born + 45, born + (80 if base == "giratorio" else 56),
                 born + (100 if base == "giratorio" else 72)]
        picks = []
        for q in marks:
            idx = max(0, q // 2)
            dt = (idx * 2 - born) / FPS_GAME
            picks.append((idx, "%s%.2f s do golpe" % ("+" if dt >= 0 else "", dt)))
        title = TITLES.get(take.split("_")[0] if take.split("_")[0] in ("golpe", "morto") else base, take)
        title = "%s, %s" % (title, VIEWS.get(view, view))
        sheet(folder, os.path.join(dst, "folha_%s.jpg" % take), title, picks, (160, 40, 1440, 860))
    if previous:
        for take in ("giratorio_frente", "giratorio_lado", "giratorio_costas", "furioso_frente", "furioso_lado", "furioso_costas"):
            old, new = os.path.join(previous, "folha_%s.jpg" % take), os.path.join(dst, "folha_%s.jpg" % take)
            if os.path.exists(old) and os.path.exists(new):
                compare(old, new, os.path.join(dst, "antes_e_depois_%s.jpg" % take), "%s, %s" % (TITLES[take.split("_")[0]], VIEWS[take.split("_")[1]]))
    with open(os.path.join(dst, "medidas.txt"), "w", encoding="utf-8") as f:
        f.write("\n".join(lines) + "\n")
    print("\n".join(lines))


if __name__ == "__main__":
    main()
