# -*- coding: utf-8 -*-
"""Monta as provas das armas equipadas a partir do que armas_equipadas.gd gravou dentro do jogo.

    python montar_armas.py folha_armas   <pasta bruto/armas>   <saida.jpg>
    python montar_armas.py folha_escudos <pasta bruto/escudos> <saida.jpg>
    python montar_armas.py filmes        <pasta bruto/<modo>>  <pasta de saida> [prefixo]
    python montar_armas.py contas        <pasta bruto> <saida.txt>

  * folhas: uma linha por arma (frente, 3/4, mao) e uma grade com os 14 escudos, com o id e o nome do item;
  * filmes: um .mp4 por tomada (30 quadros/s, recorte em volta do heroi pela camera do jogo) e uma folha .jpg;
  * contas: por tomada (quadros.csv), ponta da lamina minima e mao esquerda por clipe, saltos de pose e deslize do pe.
"""
import csv
import glob
import os
import subprocess
import sys

from PIL import Image, ImageDraw, ImageFont

NAMES = {1: "Espada Curta (arquivo)", 101: "Adaga de Aco (fora da tabela)", 901: "Lamina do Recruta - lote3_08", 902: "Espada Longa Temperada - lote3_02",
         903: "Lamina do Cavaleiro Negro - lote2_01", 904: "Espada Soberana das Trevas - lote3_12 (2H)", 25: "Lanca Leve - lote2_15",
         26: "Lanca - lote2_15", 27: "Lanca do Dragao - lote2_09", 45: "Machado do Dragao do Caos - lote2_14",
         15: "Escudo de Ferro - 01", 3000: "Escudo Pequeno - 02", 3001: "Escudo de Chifre - 03", 3002: "Escudo Pipa - 08", 3004: "Broquel - 04",
         3005: "Esc. do Matador de Dragoes - 05", 3006: "Escudo de Caveira - 10", 3007: "Escudo Espinhoso - 12", 3008: "Escudo Torre - 08",
         3009: "Escudo de Placas - 06", 3010: "Escudo Redondo Grande - 02", 3011: "Escudo da Serpente - 09", 3012: "Escudo de Bronze - 07",
         3013: "Escudo do Dragao - 11"}
WEAPONS = [1, 901, 902, 903, 904, 25, 26, 27, 45]
SHIELDS = [15, 3000, 3001, 3002, 3004, 3005, 3006, 3007, 3008, 3009, 3010, 3011, 3012, 3013]


def font(size):
    for f in ("C:/Windows/Fonts/segoeui.ttf", "C:/Windows/Fonts/arial.ttf"):
        if os.path.exists(f):
            return ImageFont.truetype(f, size)
    return ImageFont.load_default()


def fit(path, w, h):
    im = Image.open(path).convert("RGB")
    im.thumbnail((w, h))
    return im


def sheet_weapons(src, out):
    cw, ch, mw = 300, 332, 300
    rows = [i for i in WEAPONS if os.path.exists(os.path.join(src, "%d_frente.jpg" % i))]
    im = Image.new("RGB", (220 + cw * 2 + mw, 34 + ch * (len(rows) + 1)), (24, 26, 30))
    d = ImageDraw.Draw(im)
    d.text((8, 6), "Arma equipada na mao do Dark Knight, dentro do jogo (offline, camera do jogo): de frente, 3/4 e a mao de perto", fill=(240, 230, 190), font=font(18))
    for r, i in enumerate(rows):
        y = 34 + r * ch
        d.text((8, y + 8), "%d" % i, fill=(255, 240, 160), font=font(22))
        words, line, lines = NAMES[i].split(" "), "", []
        for w in words:
            if len(line + w) > 22:
                lines.append(line)
                line = ""
            line += w + " "
        lines.append(line)
        for k, t in enumerate(lines):
            d.text((8, y + 40 + k * 20), t, fill=(230, 230, 230), font=font(15))
        for k, kind in enumerate(("frente", "tres_quartos", "mao")):
            im.paste(fit(os.path.join(src, "%d_%s.jpg" % (i, kind)), cw, ch - 4), (220 + k * cw, y))
    y = 34 + len(rows) * ch
    d.text((8, y + 8), "sem arma", fill=(255, 240, 160), font=font(20))
    if os.path.exists(os.path.join(src, "sem_arma.jpg")):
        im.paste(fit(os.path.join(src, "sem_arma.jpg"), cw, ch - 4), (220, y))
    im.save(out, quality=88)


def sheet_shields(src, out):
    cols, cw, ch = 5, 320, 380
    items = [i for i in SHIELDS if os.path.exists(os.path.join(src, "%d.jpg" % i))] + ["sem_escudo"]
    rows = (len(items) + cols - 1) // cols
    im = Image.new("RGB", (cols * cw, 34 + rows * ch), (24, 26, 30))
    d = ImageDraw.Draw(im)
    d.text((8, 6), "Os 14 escudos do cavaleiro no antebraco esquerdo, dentro do jogo (offline, camera do jogo, Lamina do Cavaleiro Negro na mao)", fill=(240, 230, 190), font=font(18))
    for k, i in enumerate(items):
        x, y = (k % cols) * cw, 34 + (k // cols) * ch
        im.paste(fit(os.path.join(src, "%s.jpg" % i), cw - 4, ch - 30), (x, y + 26))
        d.text((x + 6, y + 3), "%s  %s" % (i, NAMES.get(i, "")) if i != "sem_escudo" else "sem escudo", fill=(255, 240, 160), font=font(15))
    im.save(out, quality=88)


def movie(folder, out, fps=30, width=640):
    if not glob.glob(os.path.join(folder, "[0-9][0-9][0-9][0-9].jpg")):
        return False
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-framerate", str(fps), "-i", os.path.join(folder, "%04d.jpg"),
                    "-vf", "scale=%d:-2" % width, "-c:v", "libx264", "-pix_fmt", "yuv420p", "-crf", "23", "-movflags", "+faststart", out], check=True)
    return True


def strip(folder, out, title, cols=8, rows=2, cw=300, ch=300):
    files = sorted(glob.glob(os.path.join(folder, "[0-9][0-9][0-9][0-9].jpg")))
    if not files:
        return
    n = cols * rows
    pick = [files[int(round(i * (len(files) - 1) / max(n - 1, 1)))] for i in range(n)]
    im = Image.new("RGB", (cw * cols, ch * rows + 28), (24, 26, 30))
    d = ImageDraw.Draw(im)
    d.text((8, 4), title, fill=(240, 230, 190), font=font(17))
    for i, f in enumerate(pick):
        src = Image.open(f).convert("RGB")
        x0, y0 = (src.width - cw) // 2, (src.height - ch) // 2
        im.paste(src.crop((x0, y0, x0 + cw, y0 + ch)), ((i % cols) * cw, 28 + (i // cols) * ch))
        d.text(((i % cols) * cw + 5, 30 + (i // cols) * ch), "%.2f s" % (int(os.path.basename(f)[:4]) / 30.0), fill=(255, 240, 160), font=font(13))
    im.save(out, quality=86)


def films(src, dst, prefix=""):
    os.makedirs(dst, exist_ok=True)
    for take in sorted(os.listdir(src)):
        folder = os.path.join(src, take)
        if os.path.isdir(folder) and movie(folder, os.path.join(dst, "%s%s.mp4" % (prefix, take))):
            strip(folder, os.path.join(dst, "%s%s.jpg" % (prefix, take)), "%s (dentro do jogo, camera do jogo)" % take)
            print("feito:", take)


def rows_of(path):
    out = {}
    with open(path, encoding="utf-8") as f:
        for r in csv.DictReader(f, delimiter=";"):
            out.setdefault(r["tomada"], []).append(r)
    return out


def accounts(src, out):
    lines = []

    def log(t):
        print(t)
        lines.append(t)

    for qfile in sorted(glob.glob(os.path.join(src, "*", "quadros.csv"))):
        mode = os.path.basename(os.path.dirname(qfile))
        for take, rows in rows_of(qfile).items():
            log("== %s / %s (%d quadros)" % (mode, take, len(rows)))
            by = {}
            for r in rows:
                by.setdefault(r["clipe"], []).append(r)
            for clip, rr in by.items():
                tip = min(float(r["ponta_y"]) for r in rr)
                butt = min(float(r["pe_arma_y"]) for r in rr)
                ld = [float(r["esq_dist"]) for r in rr]
                lt = [float(r["esq_t"]) for r in rr]
                rd = [float(r["dir_dist"]) for r in rr]
                loose = sum(1 for a, b in zip(ld, rd) if a > b + 0.06)
                log("   %-15s %3d q: ponta min %+.3f m, pe da arma min %+.3f m; mao esq. ao eixo med %.3f max %.3f m (t %.2f..%.2f), dir. med %.3f; quadros com a esq. solta (>dir+6 cm) %d (%.0f%%)" % (
                    clip, len(rr), tip, butt, sum(ld) / len(ld), max(ld), min(lt), max(lt), sum(rd) / len(rd), loose, 100.0 * loose / len(rr)))
            jumps = [(float(r["salto_pose"]), r["clipe"], r["quadro"]) for r in rows]
            worst = sorted(jumps, reverse=True)[:3]
            log("   maior salto de pose entre quadros (graus, um osso): %s" % ", ".join("%.1f (%s q%s)" % w for w in worst))
            slide = foot_slide(rows)
            if slide:
                log("   pe no chao (andar/correr): %s" % slide)
    with open(out, "w", encoding="utf-8") as f:
        f.write("\n".join(lines) + "\n")


def foot_slide(rows):
    moving = [r for r in rows if r["clipe"] in ("Walk", "Run") and float(r["velocidade_corpo"]) > 0.5]
    if len(moving) < 30:
        return ""
    ids = set(id(r) for r in moving)
    parts = []
    for foot, name in (("e", "esq"), ("d", "dir")):
        floor = min(float(r["pe_%s_y" % foot]) for r in moving)
        speeds, swap = [], []
        for a, b in zip(rows[:-1], rows[1:]):
            if id(a) in ids and id(b) in ids and float(a["pe_%s_y" % foot]) < floor + 0.012 and float(b["pe_%s_y" % foot]) < floor + 0.012:
                dx = float(b["pe_%s_x" % foot]) - float(a["pe_%s_x" % foot])
                dz = float(b["pe_%s_z" % foot]) - float(a["pe_%s_z" % foot])
                v = (dx * dx + dz * dz) ** 0.5 * 60.0
                speeds.append(v)
                if a["clipe"] != b["clipe"] or any(r["clipe"] != a["clipe"] for r in rows[max(0, rows.index(a) - 12):rows.index(a) + 12]):
                    swap.append(v)
        if speeds:
            s = sorted(speeds)
            parts.append("pe %s: mediana %.3f m/s, max %.3f; na troca Walk->Run %s" % (name, s[len(s) // 2], s[-1], ("max %.3f m/s em %d quadros" % (max(swap), len(swap))) if swap else "sem apoio"))
    return "; ".join(parts)


if __name__ == "__main__":
    what = sys.argv[1]
    if what == "folha_armas":
        sheet_weapons(sys.argv[2], sys.argv[3])
    elif what == "folha_escudos":
        sheet_shields(sys.argv[2], sys.argv[3])
    elif what == "filmes":
        films(sys.argv[2], sys.argv[3], sys.argv[4] if len(sys.argv) > 4 else "")
    elif what == "contas":
        accounts(sys.argv[2], sys.argv[3])
