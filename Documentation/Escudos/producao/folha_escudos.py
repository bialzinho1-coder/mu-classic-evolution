# Folhas de conferência dos escudos: o desenho do Diretor ao lado das fotos do modelo (frente, três quartos, costas, lado).
# uso (brutos):  python folha_escudos.py <pasta dos desenhos> <pasta das fotos> <pasta de saída> [por_folha]
# uso (prontos): python folha_escudos.py --pronto <pasta dos desenhos> <pasta das fotos> <pasta dos .glb> <pasta de saída> [por_folha]
#   Nos prontos as fotos estão todas na mesma escala (400 px/m, quadro de 1,1 m; a régua mostra 10 cm) e a cruz vermelha
#   marca a ORIGEM do arquivo (centro do verso) na frente, nas costas e no lado. As medidas embaixo são lidas do próprio
#   .glb (altura em Y, largura em X, espessura em Z; frente para +Z) e do relatorio_preparo.json.
import sys, os, json, glob, struct
import numpy as np
from PIL import Image, ImageDraw, ImageFont

pronto = sys.argv[1] == "--pronto"
arg = sys.argv[2:] if pronto else sys.argv[1:]
if pronto:
    des, fotos, glbs, out = arg[0:4]; resto = arg[4:]
else:
    des, fotos, out = arg[0:3]; resto = arg[3:]
por_folha = int(resto[0]) if resto else 4
os.makedirs(out, exist_ok=True)
C = 300          # lado de cada quadro
try:
    fonte = ImageFont.truetype("arial.ttf", 17)
except OSError:
    fonte = ImageFont.load_default()
colunas = ["desenho", "frente", "três quartos", "costas", "lado (frente à esquerda)" if pronto else "lado"]


def posicoes_glb(p):
    raw = open(p, "rb").read()
    jl = struct.unpack("<I", raw[12:16])[0]
    d = json.loads(raw[20:20 + jl]); blob = raw[28 + jl:]
    a = d["accessors"][d["meshes"][0]["primitives"][0]["attributes"]["POSITION"]]
    v = d["bufferViews"][a["bufferView"]]
    return np.frombuffer(blob, np.float32, a["count"] * 3, v.get("byteOffset", 0) + a.get("byteOffset", 0)).reshape(-1, 3)


if pronto:
    rel = json.load(open(os.path.join(glbs, "relatorio_preparo.json"), encoding="utf-8"))
    nomes = sorted(rel)
else:
    med = json.load(open(os.path.join(fotos, "medidas.json"), encoding="utf-8"))
    nomes = sorted(med)
LT = 3 if pronto else 1
for i in range(0, len(nomes), por_folha):
    grupo = nomes[i:i + por_folha]
    alt_l = 22 * LT + 20
    folha = Image.new("RGB", (C * 5, 26 + (C + alt_l) * len(grupo)), (30, 30, 34))
    d = ImageDraw.Draw(folha)
    for k, c in enumerate(colunas):
        d.text((k * C + 8, 4), c, fill=(210, 210, 210), font=fonte)
    for r, nome in enumerate(grupo):
        y = 26 + r * (C + alt_l)
        im = Image.open(os.path.join(des, nome + ".png")).convert("RGB")
        im.thumbnail((C, C))
        folha.paste(im, ((C - im.width) // 2, y + (C - im.height) // 2))
        for k, lado in enumerate(("frente", "quartos", "costas", "lado")):
            ft = Image.open(os.path.join(fotos, "%s_%s.png" % (nome, lado))).convert("RGB")
            esc = C / ft.width
            ft = ft.resize((C, C))
            dd = ImageDraw.Draw(ft)
            if pronto and lado != "quartos":
                c0 = C / 2
                dd.line([(c0 - 9, c0), (c0 + 9, c0)], fill=(230, 30, 30), width=2)
                dd.line([(c0, c0 - 9), (c0, c0 + 9)], fill=(230, 30, 30), width=2)
            if pronto and lado == "frente":
                px10 = 0.10 * 400 * esc          # 10 cm
                dd.line([(10, C - 12), (10 + px10, C - 12)], fill=(255, 255, 255), width=3)
                dd.text((12, C - 30), "10 cm", fill=(255, 255, 255), font=fonte)
            folha.paste(ft, ((k + 1) * C, y))
        if pronto:
            m = rel[nome]
            P = posicoes_glb(os.path.join(glbs, nome + ".glb"))
            ext = P.max(0) - P.min(0)
            l1 = "%s  (%s)  |  altura %.3f m, largura %.3f m, espessura %.3f m (%.3f da altura)  |  frente %.3f m à frente da origem, verso %.3f m atrás" % (
                nome, m["nome"], ext[1], ext[0], ext[2], ext[2] / ext[1], P[:, 2].max(), -P[:, 2].min())
            l2 = "espessura: %s, fator corpo %.3f, relevo %.3f%s  |  triângulos %d -> %d  |  pedaços %d -> %d, arestas abertas %d -> %d (bruto soldado -> pronto)" % (
                m["modo_espessura"], m["fator_espessura_corpo"], m["fator_espessura_relevo"],
                ("  |  borda %.3f do diâmetro" % m["borda_sobre_medida"]) if m["medida"] == "diametro" else "",
                m["bruto_soldado"]["triangulos"], m["pronto"]["triangulos"], m["bruto_soldado"]["pedacos"], m["pronto"]["pedacos"],
                m["bruto_soldado"]["arestas_abertas"], m["pronto"]["arestas_abertas"])
            l3 = "contorno de frente pronto x bruto (interseção / união): %.3f  |  frente do bruto: %s do Blender  |  materiais %d" % (
                m["contorno_frente_iou"], m["frente_no_bruto"], m["materiais_pronto"])
            for k, t in enumerate((l1, l2, l3)):
                d.text((8, y + C + 8 + 22 * k), t, fill=(235, 220, 160) if k == 0 else (210, 210, 210), font=fonte)
        else:
            m = med[nome]
            txt = nome if "erro" in m else "%s  |  %d triângulos, %d pedaço(s) e %d arestas abertas com os vértices soldados  |  largura %.2f e espessura %.2f da altura" % (
                nome, m["triangulos"], m["pedacos_soldado"], m["arestas_abertas_soldado"], m["largura_sobre_altura"], m["espessura_sobre_altura"])
            d.text((8, y + C + 10), txt, fill=(235, 220, 160), font=fonte)
    folha.save(os.path.join(out, "folha_%d.jpg" % (i // por_folha + 1)), quality=88)
print("folhas:", (len(nomes) + por_folha - 1) // por_folha)
