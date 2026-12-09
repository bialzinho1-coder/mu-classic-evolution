"""Rodada 2: folhas antes x depois. Uso: python folhas_r2.py <bruto> <saida>"""
import glob, os, sys
from PIL import Image, ImageDraw, ImageFont
F = lambda n: ImageFont.truetype("C:/Windows/Fonts/segoeui.ttf", n)

def frames(folder, fracs):
    fs = sorted(glob.glob(os.path.join(folder, "[0-9]*.jpg")))
    return [fs[min(len(fs) - 1, int(f * (len(fs) - 1)))] for f in fracs] if fs else []

def sheet(title, rows, out, W=250, H=300, label_w=230):
    cols = max(len(r[1]) for r in rows)
    im = Image.new("RGB", (label_w + W * cols, 40 + H * len(rows)), (24, 26, 30))
    d = ImageDraw.Draw(im)
    d.text((8, 6), title, fill=(240, 230, 190), font=F(18))
    for i, (lab, paths) in enumerate(rows):
        y = 40 + i * H
        for j, line in enumerate(lab.split("\n")):
            d.text((8, y + 10 + j * 22), line, fill=(255, 240, 160) if j == 0 else (220, 220, 220), font=F(17))
        for c, p in enumerate(paths):
            s = Image.open(p).convert("RGB")
            w, h = s.size
            s = s.crop(((w - int(h * W / H)) // 2, 0, (w + int(h * W / H)) // 2, h)) if w * H > h * W else s
            s.thumbnail((W - 4, H - 6))
            im.paste(s, (label_w + c * W, y + 2))
    im.save(out, quality=87)

def golpes(src, out):
    for wid in ("904", "25"):
        rows = []
        for take, fr in (("furioso", (0.08, 0.14, 0.2, 0.26, 0.32, 0.4)), ("mortal", (0.08, 0.12, 0.16, 0.2, 0.26, 0.34)),
                         ("giratorio", (0.08, 0.14, 0.2, 0.26, 0.32, 0.4)), ("fortaleza", (0.06, 0.12, 0.18, 0.24, 0.3, 0.4)),
                         ("hit", (0.02, 0.04, 0.06, 0.1, 0.5, 0.99)), ("morte", (0.05, 0.2, 0.4, 0.6, 0.8, 0.95))):
            for v in ("antes", "depois"):
                f = os.path.join(src, "r2_golpes%s%s" % (v, wid), "%s_%s" % (wid, take))
                if os.path.isdir(f):
                    rows.append(("%s %s\n%s" % (wid, take, v), frames(f, fr)))
        extra = [("mortal_empalar", "Mortal com\nSkillImpale2H"), ("fortaleza_idle", "Fortaleza com\nIdle2H (1,8x)")]
        for take, lab in extra:
            f = os.path.join(src, "r2_golpesdepois%s" % wid, "%s_%s" % (wid, take))
            if os.path.isdir(f):
                rows.append(("%s alternativa\n%s" % (wid, lab), frames(f, (0.06, 0.12, 0.18, 0.24, 0.3, 0.4))))
        if rows:
            sheet("Rodada 2 - %s: habilidades, Hit e Death, antes x depois (dentro do jogo, offline)" % wid, rows, os.path.join(out, "golpes_%s_antes_depois.jpg" % wid))

def escudo(src, out):
    rows = []
    for sid in ("3000", "3001", "3008"):
        for v in ("antes", "depois"):
            base = os.path.join(src, "r2_escudo%s" % v)
            if not os.path.isdir(base):
                continue
            ps = [os.path.join(base, "%s_%s_parado.jpg" % (v, sid)), os.path.join(base, "%s_%s_frente.jpg" % (v, sid))]
            ps = [p for p in ps if os.path.exists(p)]
            ps += frames(os.path.join(base, "%s_%s_correndo" % (v, sid)), (0.25, 0.45, 0.65))
            ps += frames(os.path.join(base, "%s_%s_golpes" % (v, sid)), (0.12, 0.42, 0.8))
            rows.append(("%s %s\nparado, frente,\ncorrendo x3,\nAttack, Attack2, Defesa" % (sid, v), ps))
    if rows:
        sheet("Rodada 2 - escudo: encaixe antes x depois (3000 redondo, 3001 pipa, 3008 torre)", rows, os.path.join(out, "escudo_antes_depois.jpg"))

if __name__ == "__main__":
    os.makedirs(sys.argv[2], exist_ok=True)
    golpes(sys.argv[1], sys.argv[2])
    escudo(sys.argv[1], sys.argv[2])
