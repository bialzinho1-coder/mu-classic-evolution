# DEC-182: monta os filmes e as medidas das tomadas de embalo_jogo.gd.
#   python montar_embalo.py <pasta filmada> [<outra pasta filmada> ...] <pasta de saída>
# Para cada tomada: um .mp4 (30 quadros por segundo), uma folha de 8 instantes e, em medidas.txt, a linha do tempo
# dos clipes, a velocidade do corpo, o chão andado e quanto o pé de apoio escorrega (andando, na passagem, correndo).
# O chão de cada pé é local: a menor altura dele 30 quadros para cada lado, mais 2,5 cm (numa parada vinda da corrida o
# pé afunda um pouco e estragava a referência única da tomada).
# Se a pasta filmada tem sombra.csv (o outro jogador de mentira), a linha do tempo dos clipes dele entra também.
import csv
import math
import os
import subprocess
import sys

from PIL import Image, ImageDraw

FPS = 60.0
entradas, saida = sys.argv[1:-1], sys.argv[-1]
os.makedirs(saida, exist_ok=True)


def ler(pasta):
    linhas = {}
    with open(os.path.join(pasta, "quadros.csv"), encoding="utf-8") as f:
        for r in csv.DictReader(f, delimiter=";"):
            linhas.setdefault(r["tomada"], []).append(r)
    return linhas


def chao_local(q, i, lado):
    return min(float(r["pe_%s_y" % lado]) for r in q[max(0, i - 30) : i + 31]) + 0.025


def anda_pe(a, b, lado):
    return math.hypot(float(b["pe_%s_x" % lado]) - float(a["pe_%s_x" % lado]), float(b["pe_%s_z" % lado]) - float(a["pe_%s_z" % lado]))


def escorrego(q, ini, fim):
    """Velocidade horizontal (m/s) do pé de apoio: o pé mais baixo, quando é o mesmo nos dois quadros e está no chão."""
    vals = []
    ini = max(0, ini)
    for i in range(ini, min(fim, len(q) - 1)):
        a, b = q[i], q[i + 1]
        pes = []
        for lado in ("e", "d"):
            pes.append((float(a["pe_%s_y" % lado]), float(b["pe_%s_y" % lado]), lado))
        pes.sort()
        ya, yb, lado = pes[0]
        outro = pes[1]
        if outro[0] - ya < 0.03 or outro[1] - yb < 0.03:  # os dois perto do chão: troca de apoio, não mede
            continue
        chao = chao_local(q, i, lado)
        if ya > chao or yb > chao:  # nenhum pé no chão (fase de voo da corrida): não mede
            continue
        vals.append(anda_pe(a, b, lado) * FPS)
    if not vals:
        return None
    vals.sort()
    return sum(vals) / len(vals), vals[int(len(vals) * 0.9)], len(vals)


def arrasto(q, i, n=22):
    """Quantos centímetros o pé que está no chão no quadro i é levado pelo chão nos n quadros seguintes (a medida do crítico)."""
    lado = "e" if float(q[i]["pe_e_y"]) < float(q[i]["pe_d_y"]) else "d"
    chao = chao_local(q, i, lado)
    return 100.0 * sum(anda_pe(q[k - 1], q[k], lado) for k in range(max(1, i), min(i + n, len(q))) if float(q[k]["pe_%s_y" % lado]) < chao)


def vel(q, ini, fim):
    fim = min(fim, len(q) - 1)
    if fim <= ini:
        return 0.0
    d = 0.0
    for a, b in zip(q[ini:fim], q[ini + 1 : fim + 1]):
        d += math.hypot(float(b["x"]) - float(a["x"]), float(b["z"]) - float(a["z"]))
    return d / ((fim - ini) / FPS)


def folha(pasta_quadros, titulo, instantes, destino):
    arquivos = sorted(x for x in os.listdir(pasta_quadros) if x.endswith(".jpg"))
    celulas = []
    for rotulo, quadro in instantes:
        i = min(len(arquivos) - 1, quadro // 2)
        im = Image.open(os.path.join(pasta_quadros, arquivos[i])).convert("RGB")
        w, h = im.size
        im = im.crop((w // 4, h // 6, w * 3 // 4, h * 5 // 6)).resize((640, 480))
        d = ImageDraw.Draw(im)
        d.rectangle((0, 0, 640, 24), fill=(0, 0, 0))
        d.text((6, 6), rotulo, fill=(255, 230, 120))
        celulas.append(im)
    cols = 4
    lin = (len(celulas) + cols - 1) // cols
    out = Image.new("RGB", (cols * 640, lin * 480 + 30), (16, 18, 24))
    ImageDraw.Draw(out).text((8, 8), titulo, fill=(255, 255, 255))
    for i, im in enumerate(celulas):
        out.paste(im, ((i % cols) * 640, 30 + (i // cols) * 480))
    out.save(destino, quality=88)


rel = []
for pasta in entradas:
    for tomada, q in ler(pasta).items():
        quadros = os.path.join(pasta, tomada)
        if os.path.isdir(quadros):
            subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-framerate", "30", "-i", os.path.join(quadros, "%04d.jpg"),
                            "-c:v", "libx264", "-pix_fmt", "yuv420p", "-crf", "23", os.path.join(saida, tomada + ".mp4")], check=True)
        rel.append("== %s (%d quadros, %.2f s)" % (tomada, len(q), len(q) / FPS))
        # linha do tempo dos clipes
        trocas = []
        ultimo = None
        for i, r in enumerate(q):
            chave = (r["clipe"], r["lugar"])
            if chave != ultimo:
                trocas.append((i, r["clipe"], r["lugar"]))
                ultimo = chave
        for (i, clipe, lugar), prox in zip(trocas, trocas[1:] + [(len(q), "", "")]):
            rel.append("   %5.2f s a %5.2f s  %-8s %-6s  corpo a %.2f m/s em media" % (i / FPS, prox[0] / FPS, clipe, lugar, vel(q, i, prox[0])))
        # cada troca de clipe para o andar ou a corrida: quanto o pé de apoio é arrastado nos 22 quadros seguintes
        for n, (i, clipe, lugar) in enumerate(trocas):
            if n == 0 or clipe not in ("Walk", "Run"):
                continue
            rel.append("   quadro %d, %s -> %s: pe de apoio arrastado %.0f cm em 22 quadros; clipe em %.2f x com o corpo a %.2f m/s" % (
                i, trocas[n - 1][1], clipe, arrasto(q, i), float(q[min(i + 1, len(q) - 1)]["escala"]), vel(q, i, i + 3)))
        # cada passagem Walk -> Run
        for n, (i, clipe, lugar) in enumerate(trocas):
            if clipe != "Run" or n == 0 or trocas[n - 1][1] != "Walk":
                continue
            ini = trocas[n - 1][0]
            rel.append("   passagem para a corrida no quadro %d: andou %.2f s (%.2f m) antes de correr" % (
                i, (i - ini) / FPS, vel(q, ini, i) * (i - ini) / FPS))
            for nome, a, b in (("andando", ini + 12, i - 2), ("na passagem (0,35 s)", i - 3, i + 21), ("correndo", i + 30, i + 60)):
                b = min(b, len(q) - 2)
                e = escorrego(q, a, b) if b > a else None
                rel.append("      pe de apoio %-22s %s" % (nome, "sem medida" if e is None else "escorrega %.2f m/s em media, %.2f no pior decimo (%d quadros)" % e))
            for dt in (0, 5, 10, 15, 20, 30):
                j = min(i + dt, len(q) - 2)
                rel.append("      +%.2f s: corpo a %.2f m/s, clipe em %.2f x" % (dt / FPS, vel(q, j, j + 3), float(q[j]["escala"])))
        if os.path.isdir(quadros):
            passo = max(1, len(q) // 8)
            inst = [("%.2f s  %s" % (k / FPS, q[k]["clipe"]), k) for k in range(passo // 2, len(q), passo)][:8]
            folha(quadros, "%s - camera do jogo" % tomada, inst, os.path.join(saida, "folha_%s.jpg" % tomada))

    # o outro jogador de mentira: clipe e velocidade com que ele é visto
    sombra = os.path.join(pasta, "sombra.csv")
    if os.path.exists(sombra):
        porTomada = {}
        with open(sombra, encoding="utf-8") as f:
            for r in csv.DictReader(f, delimiter=";"):
                porTomada.setdefault(r["tomada"], []).append(r)
        for tomada, q in porTomada.items():
            rel.append("== %s: o outro jogador (posicao do heroi a cada 0,25 s, em casas inteiras)" % tomada)
            trocas, ultimo = [], None
            for i, r in enumerate(q):
                if r["clipe"] != ultimo:
                    trocas.append(i)
                    ultimo = r["clipe"]
            for i, prox in zip(trocas, trocas[1:] + [len(q)]):
                rel.append("   quadro %3d a %3d (%.2f s)  %-6s em %.2f x  corpo a %.2f m/s em media" % (
                    int(q[i]["quadro"]), int(q[prox - 1]["quadro"]), (prox - i) / FPS, q[i]["clipe"], float(q[min(i + 1, prox - 1)]["escala"]), vel(q, i, prox - 1)))

with open(os.path.join(saida, "medidas.txt"), "w", encoding="utf-8") as f:
    f.write("\n".join(rel) + "\n")
print("\n".join(rel))
