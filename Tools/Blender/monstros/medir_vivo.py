"""Lê o vivo_<nome>.csv gravado por fotos_monstros.gd (modo vivo) e mede, com o jogo rodando de verdade:
o deslize de cada pé apoiado da aranha (passeando e perseguindo), o ritmo do andar contra a velocidade real,
o instante dos golpes e a queda do voador.   python medir_vivo.py <vivo_aranha.csv> [quadro em que o herói chegou]"""
import csv
import json
import math
import os
import sys

rows = list(csv.DictReader(open(sys.argv[1], encoding="utf-8"), delimiter=";"))
split = int(sys.argv[2]) if len(sys.argv) > 2 else 0
for r in rows:
    for k, v in r.items():
        if k not in ("clipe", "visivel"):
            r[k] = float(v)
legs = sorted(k[:-2] for k in rows[0] if k.endswith("_y"))
print("quadros:", len(rows), "pernas medidas:", len(legs))

def speed(i):
    a, b = rows[i - 1], rows[i]
    return math.hypot(b["x"] - a["x"], b["z"] - a["z"]) * 60.0

MEDIDAS = json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "aranha_medidas.json"), encoding="utf-8"))
PERIOD = MEDIDAS["walk_frames"] / float(MEDIDAS["fps"])
MARGIN = 0.05          # um quadro do clipe (1/20 do ciclo) de folga em cada ponta do apoio: ali o Godot mistura duas chaves


def heading(i):
    return rows[i]["giro"]            # para onde o monstro está virado (o jogo gira o corpo aos poucos)


def stretch(name, lo, hi):
    # só o clipe Walk já inteiro: os 0,25 s depois da troca de clipe são a mistura com o clipe anterior
    part = [i for i in range(max(15, lo), min(hi, len(rows))) if all(rows[k]["clipe"] == "Walk" for k in range(i - 15, i + 1))]
    moving = [i for i in part if speed(i) > 0.05]
    if not moving:
        return
    real = sum(speed(i) for i in moving) / len(moving)
    clip = sum(rows[i]["velocidade_do_clipe"] for i in moving) / len(moving)
    if not legs:
        print("%s: %d quadros voando; corpo a %.3f m/s em media (max %.3f); clipe a %.2fx (sem pes no chao, o ritmo da asa nao depende da velocidade)" % (
            name, len(moving), real, max(speed(i) for i in moving), clip))
        return
    print("%s: %d quadros andando; corpo a %.3f m/s em media (max %.3f); clipe a %.2fx em media = passo de %.3f m/s" % (
        name, len(moving), real, max(speed(i) for i in moving), clip, clip * MEDIDAS["walk_speed"]))
    # apoio = trecho do ciclo em que o pe esta no chao (a mesma conta de aranha.py: p = u + fase, apoiado se p < DUTY)
    straight, turning = [], []
    for leg in legs:
        run = []
        for i in moving + [None]:
            on = False
            if i is not None:
                pcycle = (rows[i]["posicao_no_clipe"] / PERIOD + MEDIDAS["phase"][leg]) % 1.0
                on = MARGIN < pcycle < MEDIDAS["duty"] - MARGIN and (not run or i == run[-1] + 1)
            if on:
                run.append(i)
                continue
            if len(run) >= 3:
                a, b = rows[run[0]], rows[run[-1]]
                slip = max(math.hypot(rows[k][leg + "_x"] - a[leg + "_x"], rows[k][leg + "_z"] - a[leg + "_z"]) for k in run)
                turn = abs((heading(run[-1]) - heading(run[0]) + 180) % 360 - 180)
                (straight if turn < 2.0 else turning).append((slip, leg, int(a["quadro"]), turn))
            run = [i] if i is not None and MARGIN < (rows[i]["posicao_no_clipe"] / PERIOD + MEDIDAS["phase"][leg]) % 1.0 < MEDIDAS["duty"] - MARGIN else []
    for label, group in (("andando reto", straight), ("virando (o corpo gira com o pe no chao)", turning)):
        if group:
            worst = max(group)
            print("   %s: %d apoios; deslize medio %.4f m; pior %.4f m (perna %s, quadro %d, virou %.1f graus)" % (
                label, len(group), sum(g[0] for g in group) / len(group), worst[0], worst[1], worst[2], worst[3]))


if legs:
    stretch("passeando (o monstro anda sozinho)", 60, split or len(rows))
    if split:
        end = next((i for i in range(split, len(rows)) if rows[i]["clipe"] == "Attack"), len(rows))
        stretch("perseguindo o heroi", split + 12, end)          # os primeiros quadros misturam com o clipe anterior
else:
    stretch("andando", 12, len(rows))

# golpes: quando o clipe Attack começa, e o corpo parado durante ele
starts = [i for i in range(1, len(rows)) if rows[i]["clipe"] == "Attack" and (rows[i - 1]["clipe"] != "Attack" or rows[i]["posicao_no_clipe"] < rows[i - 1]["posicao_no_clipe"] - 0.2)]
for n, i in enumerate(starts):
    j = i
    while j + 1 < len(rows) and rows[j + 1]["clipe"] == "Attack" and rows[j + 1]["posicao_no_clipe"] >= rows[j]["posicao_no_clipe"]:
        j += 1
    moved = math.hypot(rows[j]["x"] - rows[i]["x"], rows[j]["z"] - rows[i]["z"])
    gap = (" %.2f s depois do anterior" % ((i - starts[n - 1]) / 60.0)) if n else ""
    print("golpe %d: quadro %d%s; clipe toca %.2f s a %.2fx; o corpo sai do lugar %.3f m durante o golpe" % (n + 1, int(rows[i]["quadro"]), gap, (j - i + 1) / 60.0, rows[i]["velocidade_do_clipe"], moved))

# morte
dead = next((i for i in range(len(rows)) if rows[i]["clipe"] == "Death"), None)
if dead is not None:
    h0 = rows[dead]["altura_do_corpo"]
    land = next((i for i in range(dead, len(rows)) if rows[i]["altura_do_corpo"] <= 0.001), None)
    fade0 = next((i for i in range(dead, len(rows)) if rows[i]["transparencia"] > 0.0), None)
    gone = next((i for i in range(dead, len(rows)) if rows[i]["visivel"] == "false"), None)
    print("morte: quadro %d; altura do corpo %.2f m -> chao em %s s; comeca a sumir aos %s s; some de vez aos %s s" % (
        int(rows[dead]["quadro"]), h0, "%.2f" % ((land - dead) / 60.0) if land is not None and h0 > 0 else "-",
        "%.2f" % ((fade0 - dead) / 60.0) if fade0 is not None else "-", "%.2f" % ((gone - dead) / 60.0) if gone is not None else "(depois do fim da gravacao)"))
