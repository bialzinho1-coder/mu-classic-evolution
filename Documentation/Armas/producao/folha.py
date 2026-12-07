import sys, os, json
from PIL import Image, ImageDraw, ImageFont
fotos, saida = sys.argv[1], sys.argv[2]
nomes = sys.argv[3:]
med = json.load(open(os.path.join(fotos, "medidas.json"), encoding="utf-8"))
R = "C:/MUClassicEvolution/Documentation/Armas/conceitos/_recebidas/"
def origem(n):
    lote, num = n.split("_")
    return R + ("2026-12-07_lote3/" if lote == "lote3" else "2026-12-07_lote2/") + n + ".png"
H = 620
try:
    fonte = ImageFont.truetype("arial.ttf", 22)
except Exception:
    fonte = ImageFont.load_default()
cel = []
for n in nomes:
    o = Image.open(origem(n)).convert("RGB"); o.thumbnail((380, H))
    f = Image.open(os.path.join(fotos, n + "_frente.png")).convert("RGB"); f = f.resize((int(f.width * H / f.height), H))
    l = Image.open(os.path.join(fotos, n + "_lado.png")).convert("RGB"); l = l.resize((int(l.width * H / l.height), H))
    w = o.width + f.width + l.width + 12
    c = Image.new("RGB", (w, H + 64), (24, 24, 26))
    c.paste(o, (0, 64 + (H - o.height) // 2)); c.paste(f, (o.width + 6, 64)); c.paste(l, (o.width + f.width + 12, 64))
    d = ImageDraw.Draw(c)
    m = med.get(n, {})
    d.text((6, 4), n, fill=(255, 220, 120), font=fonte)
    d.text((6, 32), "faces %s | ilhas %s | esp %s" % (m.get("faces"), m.get("ilhas"), m.get("espessura_p98")), fill=(210, 210, 210), font=fonte)
    cel.append(c)
por_linha = 3
linhas = [cel[i:i + por_linha] for i in range(0, len(cel), por_linha)]
W = max(sum(c.width for c in l) + 10 * (len(l) - 1) for l in linhas)
Ht = sum(max(c.height for c in l) for l in linhas) + 10 * (len(linhas) - 1)
folha = Image.new("RGB", (W, Ht), (10, 10, 12))
y = 0
for l in linhas:
    x = 0
    for c in l:
        folha.paste(c, (x, y)); x += c.width + 10
    y += max(c.height for c in l) + 10
folha.save(saida, quality=88)
print(saida, folha.size)
