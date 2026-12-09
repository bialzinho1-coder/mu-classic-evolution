"""Rodada 3 (2026-12-09): folhas antes x depois (Fortaleza, Giratorio, Empalar, Hit, Morte com 904 e 25) e escudo por
inclinacao. Os quadros dos golpes sao escolhidos pela POSICAO DO CLIPE (golpes_r3.csv), nao pelo relogio: a mesma
fracao do clipe nas duas versoes. Uso: python folhas_r3.py <bruto> <saida>"""
import csv, glob, os, sys
from PIL import Image, ImageDraw, ImageFont
F = lambda n: ImageFont.truetype("C:/Windows/Fonts/segoeui.ttf", n)

TAKES = (("fortaleza", (0.0, 0.13, 0.32, 0.43, 0.69, 0.95)), ("giratorio", (0.10, 0.20, 0.30, 0.50, 0.70, 0.90)),
         ("empalar", (0.08, 0.20, 0.30, 0.37, 0.55, 0.85)), ("hit", (0.05, 0.15, 0.30, 0.50, 0.70, 0.95)),
         ("morte", (0.10, 0.25, 0.38, 0.52, 0.70, 1.0)))
MAIN = {"fortaleza": "Buff", "giratorio": "SkillSpin", "empalar": "SkillImpale", "hit": "Hit", "morte": "Death"}


def sheet(title, rows, out, W=250, H=300, label_w=250):
    cols = max(len(r[1]) for r in rows)
    im = Image.new("RGB", (label_w + W * cols, 40 + H * len(rows)), (24, 26, 30))
    d = ImageDraw.Draw(im)
    d.text((8, 6), title, fill=(240, 230, 190), font=F(18))
    for i, (lab, cells) in enumerate(rows):
        y = 40 + i * H
        for j, line in enumerate(lab.split("\n")):
            d.text((8, y + 10 + j * 22), line, fill=(255, 240, 160) if j == 0 else (220, 220, 220), font=F(17))
        for c, cell in enumerate(cells):
            p, cap = cell if isinstance(cell, tuple) else (cell, "")
            s = Image.open(p).convert("RGB")
            w, h = s.size
            s = s.crop(((w - int(h * W / H)) // 2, 0, (w + int(h * W / H)) // 2, h)) if w * H > h * W else s
            s.thumbnail((W - 4, H - 6))
            im.paste(s, (label_w + c * W, y + 2))
            if cap:
                d.rectangle((label_w + c * W, y + H - 30, label_w + c * W + W - 4, y + H - 6), fill=(0, 0, 0))
                d.text((label_w + c * W + 6, y + H - 30), cap, fill=(255, 220, 120), font=F(15))
    im.save(out, quality=87)


def by_clip(folder, csv_path, take, main, fracs):
    """Imagem (quadro k -> k//2) na primeira linha do clipe principal com posicao >= fracao x duracao."""
    rs = [r for r in csv.DictReader(open(csv_path, encoding="utf-8"), delimiter=";") if r["tomada"] == take]
    act = [r for r in rs if r["clipe"] == main]
    if not act:
        return []
    L = max(float(r["posicao"]) for r in act)
    imp = float(act[0]["impacto"])
    out = []
    for f in fracs:
        r = next((r for r in act if float(r["posicao"]) >= f * L - 1e-4), act[-1])
        p = os.path.join(folder, "%04d.jpg" % (int(r["quadro"]) // 2))
        if os.path.exists(p):
            cap = "%.2f s%s" % (float(r["posicao"]), "  efeito" if abs(float(r["posicao"]) / L - imp) < 0.03 and take.split("_")[1] in ("fortaleza", "giratorio", "empalar") else "")
            out.append((p, cap))
    return out


def golpes(src, out):
    for wid in ("904", "25"):
        rows = []
        for take, fr in TAKES:
            for v in ("antes", "depois"):
                base = os.path.join(src, "r3_golpes%s%s" % (v, wid))
                f = os.path.join(base, "%s_%s" % (wid, take))
                if os.path.isdir(f):
                    cells = by_clip(f, os.path.join(base, "golpes_r3.csv"), "%s_%s" % (wid, take), MAIN[take], fr)
                    rows.append(("%s %s\n%s" % (wid, take, v), cells))
        if rows:
            sheet("Rodada 3 - %s: antes (rodada 2) x depois (clipes 2H novos e tempo do Empalar); quadros pela posicao do clipe" % wid,
                  rows, os.path.join(out, "golpes_%s_antes_depois.jpg" % wid))


def escudo(src, out):
    rows = []
    for sid, shape in (("3000", "redondo"), ("3001", "pipa"), ("3008", "torre")):
        base = os.path.join(src, "r3_escudo%s" % sid)
        for tilt in ("00", "20", "30", "45"):
            tag = "%s_inc%s" % (sid, tilt)
            cells = [(os.path.join(base, "%s_%s.jpg" % (tag, c)), c) for c in ("parado", "correndo", "Attack", "Attack2", "SkillDefense")]
            cells = [c for c in cells if os.path.exists(c[0])]
            if cells:
                rows.append(("%s %s\ninclinacao %s graus" % (sid, shape, int(tilt)), cells))
    if rows:
        sheet("Rodada 3 - escudo por inclinacao no proprio plano (0, 20, 30, 45 graus): parado, correndo, Attack, Attack2, Defesa",
              rows, os.path.join(out, "escudo_por_inclinacao.jpg"), W=230, H=270)


def arquivo(src, out):
    """Prova do arquivo: antes (rodada 2) x memoria (clipes postos na memoria) x arquivo (glb e tabela lidos pelo caminho
    do jogo), e a volta a locomocao logo depois de cada golpe; escudo a 30 graus na memoria x lido da tabela."""
    for wid in ("904", "25"):
        rows = []
        for take, fr in TAKES:
            for v, base in (("antes", "r3_golpesantes%s" % wid), ("memoria", "r3_golpesdepois%s" % wid), ("arquivo", "r3a_golpes%s" % wid)):
                base = os.path.join(src, base)
                f = os.path.join(base, "%s_%s" % (wid, take))
                if os.path.isdir(f):
                    rows.append(("%s %s\n%s" % (wid, take, v), by_clip(f, os.path.join(base, "golpes_r3.csv"), "%s_%s" % (wid, take), MAIN[take], fr)))
            back = os.path.join(src, "r3a_golpes%s" % wid, "%s_%s_volta" % (wid, take))
            if os.path.isdir(back):
                pics = sorted(glob.glob(os.path.join(back, "*.jpg")))
                pick = [pics[int(i * (len(pics) - 1) / 5)] for i in range(6)]
                rows.append(("%s %s\nvolta: andar e correr 2 s" % (wid, take), [(p, "%.2f s" % (int(os.path.basename(p)[:4]) * 2 / 60)) for p in pick]))
        if rows:
            sheet("Rodada 3 do arquivo - %s: antes x memoria x arquivo (glb novo e tabela lidos pelo jogo) e a volta a locomocao" % wid,
                  rows, os.path.join(out, "golpes_%s_memoria_arquivo.jpg" % wid))
    rows = []
    for sid, shape in (("3000", "redondo"), ("3001", "pipa"), ("3008", "torre")):
        for v, base, tag in (("memoria", "r3_escudo%s" % sid, "%s_inc30" % sid), ("arquivo", "r3a_escudo%s" % sid, "%s_arq30" % sid)):
            cells = [(os.path.join(src, base, "%s_%s.jpg" % (tag, c)), c) for c in ("parado", "correndo", "Attack2", "SkillDefense")]
            cells = [c for c in cells if os.path.exists(c[0])]
            if cells:
                rows.append(("%s %s\n30 graus, %s" % (sid, shape, v), cells))
    if rows:
        sheet("Rodada 3 do arquivo - escudo a 30 graus: posto na memoria x lido do campo inclinacao da tabela",
              rows, os.path.join(out, "escudo_30_memoria_arquivo.jpg"), W=230, H=270)


if __name__ == "__main__":
    os.makedirs(sys.argv[2], exist_ok=True)
    if len(sys.argv) > 3 and sys.argv[3] == "arquivo":
        arquivo(sys.argv[1], sys.argv[2])
    else:
        golpes(sys.argv[1], sys.argv[2])
        escudo(sys.argv[1], sys.argv[2])
