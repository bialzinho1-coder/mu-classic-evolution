# Folhas dos escudos DENTRO do jogo: o desenho do Diretor ao lado das fotos tiradas por jogo_escudos.gd.
# uso: python folha_jogo.py <pasta dos desenhos> <pasta das fotos do jogo> <pasta de saída> [por_folha]
import sys, os, glob
from PIL import Image, ImageDraw, ImageFont

des, fotos, out = sys.argv[1:4]
por_folha = int(sys.argv[4]) if len(sys.argv) > 4 else 4
os.makedirs(out, exist_ok=True)
nomes = sorted({os.path.basename(f)[:-len("_1_parado.jpg")] for f in glob.glob(os.path.join(fotos, "*_1_parado.jpg"))})
H = 330
tomadas = (("1_parado", "câmera do jogo, parado"), ("3_perto_b", "de perto, escudo para a câmera"),
           ("5_golpe", "de perto, no golpe"), ("2_perto_a", "de perto, pelo outro lado"))
try:
    fonte = ImageFont.truetype("arial.ttf", 17)
except OSError:
    fonte = ImageFont.load_default()

def quadro(caminho, alto):
    im = Image.open(caminho).convert("RGB")
    return im.resize((int(im.width * alto / im.height), alto))

for i in range(0, len(nomes), por_folha):
    grupo = nomes[i:i + por_folha]
    linhas = []
    for nome in grupo:
        d = Image.open(os.path.join(des, nome + ".png")).convert("RGB")
        d.thumbnail((H, H))
        base = Image.new("RGB", (H, H), (30, 30, 34))
        base.paste(d, ((H - d.width) // 2, (H - d.height) // 2))
        linhas.append([base] + [quadro(os.path.join(fotos, "%s_%s.jpg" % (nome, t)), H) for t, _ in tomadas])
    larg = max(sum(q.width for q in l) for l in linhas)
    folha = Image.new("RGB", (larg, 26 + (H + 30) * len(grupo)), (30, 30, 34))
    dr = ImageDraw.Draw(folha)
    x = 0
    for k, q in enumerate(linhas[0]):
        dr.text((x + 8, 4), "desenho" if k == 0 else tomadas[k - 1][1], fill=(210, 210, 210), font=fonte)
        x += q.width
    for r, (nome, l) in enumerate(zip(grupo, linhas)):
        y = 26 + r * (H + 30)
        x = 0
        for q in l:
            folha.paste(q, (x, y))
            x += q.width
        dr.text((8, y + H + 5), nome, fill=(235, 220, 160), font=fonte)
    folha.save(os.path.join(out, "jogo_%d.jpg" % (i // por_folha + 1)), quality=86)
print("folhas:", (len(nomes) + por_folha - 1) // por_folha)
