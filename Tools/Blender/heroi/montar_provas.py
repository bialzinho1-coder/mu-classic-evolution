# -*- coding: utf-8 -*-
"""Monta as provas da rodada 168 a partir do que jogo_heroi.gd gravou dentro do jogo.

    python montar_provas.py <pasta do jogo_heroi.gd> <pasta de saida> [--so-contas]

  * um .mp4 por tomada (30 quadros/s, o recorte em volta do heroi pela camera do jogo);
  * uma folha .jpg por tomada (quadros espalhados pelo tempo);
  * deslize.txt: com o pe no chao, quanto a ponta do pe anda no mundo (m/s). Pe firme = perto de zero. A conta usa a
    posicao do osso da ponta do pe que o proprio jogo calculou a cada quadro (quadros.csv), com o heroi andando na
    velocidade do jogo (MovementRules) e o clipe na velocidade que o jogo escolheu.
"""
import csv
import glob
import os
import subprocess
import sys

from PIL import Image, ImageDraw

from folha import font

NAMES = {"parado": "Parado (cidade)", "andando": "Andando na cidade", "andando_volta": "Andando na cidade (volta)",
         "parando": "Parando de andar", "correndo": "Correndo no campo", "correndo_para": "Parando de correr",
         "correndo_frente": "Correndo de frente para a camera", "batendo": "Batendo no monstro",
         "armadura_parado": "Com armadura: parado", "armadura_correndo": "Com armadura: correndo",
         "armadura_batendo": "Com armadura: batendo", "apanhando": "Levando golpe (parado)", "morrendo": "Morrendo",
         "habilidades": "Golpes do Dark Knight: Attack, Attack2, SkillSlash, SkillDown, SkillThrust, SkillUp, SkillSpin, Buff",
         "batendo_perto": "Batendo no monstro (zoom de perto)"}


# as folhas dos golpes mostram so o trecho em que o golpe acontece, em duas linhas
SHEETS = {"batendo": dict(last=60, rows=2, cols=6, crop=(420, 300)), "batendo_perto": dict(last=60, rows=2, cols=6, crop=(560, 520)), "armadura_batendo": dict(last=60, rows=2, cols=6, crop=(420, 300)),
          "apanhando": dict(first=3, last=30), "morrendo": dict(last=60, crop=(380, 330)),
          "parado": dict(cols=6), "armadura_parado": dict(cols=4), "habilidades": dict(cols=8, rows=4, crop=(300, 300))}


def movie(folder, out, fps=30, width=640):
    files = sorted(glob.glob(os.path.join(folder, "[0-9][0-9][0-9][0-9].jpg")))
    if not files:
        return False
    cmd = ["ffmpeg", "-y", "-loglevel", "error", "-framerate", str(fps), "-i", os.path.join(folder, "%04d.jpg"),
           "-vf", "scale=%d:-2" % width, "-c:v", "libx264", "-pix_fmt", "yuv420p", "-crf", "24", "-movflags", "+faststart", out]
    subprocess.run(cmd, check=True)
    return True


def sheet(folder, out, title, cols=8, rows=1, crop=(300, 330), first=0, last=None):
    files = sorted(glob.glob(os.path.join(folder, "[0-9][0-9][0-9][0-9].jpg")))[first:last]
    if not files:
        return False
    n = cols * rows
    pick = [files[int(round(i * (len(files) - 1) / max(n - 1, 1)))] for i in range(n)]
    cw, ch = crop
    im = Image.new("RGB", (cw * cols, ch * rows + 28), (24, 26, 30))
    d = ImageDraw.Draw(im)
    d.text((8, 4), title, fill=(240, 230, 190), font=font(17))
    for i, f in enumerate(pick):
        src = Image.open(f).convert("RGB")
        x0, y0 = (src.width - cw) // 2, (src.height - ch) // 2
        im.paste(src.crop((x0, y0, x0 + cw, y0 + ch)), ((i % cols) * cw, 28 + (i // cols) * ch))
        d.text(((i % cols) * cw + 5, 30 + (i // cols) * ch), "%.2f s" % (int(os.path.basename(f)[:4]) / 30.0), fill=(255, 240, 160), font=font(13))
    im.save(out, quality=88)
    return True


def slide(rows_by_take, log):
    """Deslize do pe no chao por tomada de andar/correr."""
    out = {}
    for take, rows in rows_by_take.items():
        moving = [r for r in rows if r["clipe"] in ("Walk", "Run") and float(r["velocidade_corpo"]) > 0.5]
        if len(moving) < 30:
            continue
        clip = moving[len(moving) // 2]["clipe"]
        body = sum(float(r["velocidade_corpo"]) for r in moving) / len(moving)
        scale = float(moving[len(moving) // 2]["velocidade_clipe"])
        res = {"clipe": clip, "corpo": body, "escala": scale, "zona": moving[0]["zona"]}
        for foot in ("e", "d"):
            y = [float(r["pe_%s_y" % foot]) for r in rows]
            floor = min(float(r["pe_%s_y" % foot]) for r in moving)
            speeds, steps, start = [], [], None
            for a, b in zip(rows[:-1], rows[1:]):
                ok = a in moving and b in moving and int(b["quadro"]) == int(a["quadro"]) + 1
                down = ok and float(a["pe_%s_y" % foot]) < floor + 0.012 and float(b["pe_%s_y" % foot]) < floor + 0.012
                if down:
                    dx = float(b["pe_%s_x" % foot]) - float(a["pe_%s_x" % foot])
                    dz = float(b["pe_%s_z" % foot]) - float(a["pe_%s_z" % foot])
                    speeds.append((dx * dx + dz * dz) ** 0.5 * 60.0)
                    if start is None:
                        start = (float(a["pe_%s_x" % foot]), float(a["pe_%s_z" % foot]))
                    end = (float(b["pe_%s_x" % foot]), float(b["pe_%s_z" % foot]))
                elif start is not None:
                    steps.append(((end[0] - start[0]) ** 2 + (end[1] - start[1]) ** 2) ** 0.5)
                    start = None
            if speeds:
                res[foot] = {"quadros": len(speeds), "media": sum(speeds) / len(speeds), "max": max(speeds), "mediana": sorted(speeds)[len(speeds) // 2],
                             "por_apoio_cm": 100 * sum(steps) / max(len(steps), 1), "apoios": len(steps)}
        out[take] = res
        log("%-18s clipe %-4s x%.3f, corpo a %.2f m/s (%s)" % (take, clip, scale, body, res["zona"]))
        for foot, name in (("e", "esquerdo"), ("d", "direito")):
            if foot in res:
                f = res[foot]
                log("   pe %-8s no chao em %3d quadros: anda %.3f m/s (mediana), %.3f em media (max %.3f, nas curvas e na troca de clipe) = %.1f%% da velocidade do corpo; %.1f cm por apoio (%d apoios)" % (
                    name, f["quadros"], f["mediana"], f["media"], f["max"], 100 * f["media"] / body, f["por_apoio_cm"], f["apoios"]))
    return out


def actions(rows_by_take, log):
    """Golpes: que clipes tocaram, por quanto tempo e em que velocidade."""
    for take, rows in rows_by_take.items():
        seq, cur = [], None
        for r in rows:
            if cur is None or r["clipe"] != cur[0]:
                cur = [r["clipe"], 1, float(r["velocidade_clipe"])]
                seq.append(cur)
            else:
                cur[1] += 1
        if any(c[0].startswith(("Attack", "Skill", "Hit", "Death")) for c in seq):
            log("%-18s %s" % (take, " -> ".join("%s %.2f s (x%.2f)" % (c[0], c[1] / 60.0, c[2]) for c in seq)))


def main():
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    src, dst = args[0], args[1]
    os.makedirs(dst, exist_ok=True)
    rows_by_take = {}
    with open(os.path.join(src, "quadros.csv"), encoding="utf-8") as f:
        for r in csv.DictReader(f, delimiter=";"):
            rows_by_take.setdefault(r["tomada"], []).append(r)
    lines = []

    def log(t):
        print(t)
        lines.append(t)

    log("Deslize do pe DENTRO do jogo (ponta do pe no chao; firme = perto de 0 m/s)")
    slide(rows_by_take, log)
    log("")
    log("Golpes dentro do jogo (clipe, tempo tocado, velocidade do clipe)")
    actions(rows_by_take, log)
    with open(os.path.join(dst, "deslize_no_jogo.txt"), "w", encoding="utf-8") as f:
        f.write("\n".join(lines) + "\n")
    if "--so-contas" in sys.argv:
        return
    for take in sorted(os.listdir(src)):
        folder = os.path.join(src, take)
        if not os.path.isdir(folder):
            continue
        # tomadas por tipo de arma (armas_jogo.gd): "<conjunto>_<tomada>" usa o nome e a folha da tomada
        kind, base = (take.split("_", 1) + [""])[:2] if take.startswith(("Dual_", "2H_")) else ("", take)
        name = NAMES.get(base, base) if kind else NAMES.get(take, take)
        title = ("%s: %s" % ({"Dual": "Duas espadas", "2H": "Espadao de duas maos"}[kind], name) if kind else name) + "  (dentro do jogo, camera do jogo)"
        if movie(folder, os.path.join(dst, "jogo_%s.mp4" % take)):
            sheet(folder, os.path.join(dst, "jogo_%s.jpg" % take), title, **SHEETS.get(base if kind else take, {}))
            print("feito:", take)


if __name__ == "__main__":
    main()
