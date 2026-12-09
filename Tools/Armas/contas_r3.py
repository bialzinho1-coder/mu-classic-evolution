"""Rodada 3 (2026-12-09): contas dos golpes (golpes_r3.csv) e do escudo por inclinacao (escudo_r3.csv).
Uso: python contas_r3.py <pasta bruto> <saida.txt>

Golpes, nas linhas do clipe principal da tomada (60 quadros/s do jogo; tempos em segundos DO CLIPE e em ms de verdade):
  ponta/pomo min    altura minima da ponta e do pe da arma sobre o chao (m)
  mao esq.          distancia mediana da mao esquerda ao cabo e % de quadros com ela solta (> mao direita + 6 cm)
  efeito            Empalar/Giratorio: quadro em que o alvo perde vida (o mesmo await do VFX);
                    Fortaleza: fracao de impacto que o jogo usa x duracao (o instante do StartBuffGesture)
  Empalar           estocada chega = primeiro quadro com a ponta a ate 3 cm da menor distancia (no chao) ao eixo do alvo
  Giratorio         pico = ponta mais rapida (como na rodada 2)
  Fortaleza         arma em cima = primeiro quadro com a ponta a 95% da altura maxima
"""
import csv, glob, os, sys
from collections import defaultdict


def rows(path):
    with open(path, encoding="utf-8") as f:
        return list(csv.DictReader(f, delimiter=";"))


def golpes(src, out):
    w = out.append
    for path in sorted(glob.glob(os.path.join(src, "r3*_golpes*", "golpes_r3.csv"))):
        tag = os.path.basename(os.path.dirname(path)).replace("r3a_golpes", "arquivo").replace("r3_golpes", "")
        w("== %s" % tag)
        takes = defaultdict(list)
        for r in rows(path):
            takes[r["tomada"]].append(r)
        for take, rs in takes.items():
            if take.endswith("_volta"):
                # volta a locomocao (tomadas do arquivo): clipes em ordem, mao solta e ponta no Walk/Run
                seq = []
                for r in rs:
                    if not seq or seq[-1][0] != r["clipe"]:
                        seq.append([r["clipe"], 0])
                    seq[-1][1] += 1
                mv = [r for r in rs if r["clipe"] in ("Walk", "Run")]
                loose = sum(1 for r in mv if float(r["esq_dist"]) > float(r["dir_dist"]) + 0.06)
                w("   %-20s %s; Walk/Run: %d q, mao esq. solta %d%%, ponta min %+.3f m, pomo min %+.3f m" % (
                    take, " -> ".join("%s(%d q)" % (c or "-", n) for c, n in seq), len(mv), 100 * loose // max(1, len(mv)),
                    min((float(r["ponta_y"]) for r in mv), default=9), min((float(r["pomo_y"]) for r in mv), default=9)))
                continue
            counts = defaultdict(int)
            for r in rs:
                if r["clipe"] not in ("Idle", "Walk", "Run", ""):
                    counts[r["clipe"]] += 1
            if "hit" in take:
                main = "Hit"
            elif "morte" in take:
                main = "Death"
            else:
                main = max((c for c in counts if c != "Hit"), key=counts.get, default=rs[0]["clipe"])
            act = [r for r in rs if r["clipe"] == main] or rs
            scale = float(act[0]["velocidade"]) or 1.0
            length_guess = None
            tip = min(float(r["ponta_y"]) for r in act)
            butt = min(float(r["pomo_y"]) for r in act)
            loose = sum(1 for r in act if float(r["esq_dist"]) > float(r["dir_dist"]) + 0.06)
            lmed = sorted(float(r["esq_dist"]) for r in act)[len(act) // 2]
            line = "%-14s clipe %-12s tempo por %-10s impacto %s; ponta min %+.3f m, pomo min %+.3f m; mao esq. med %.3f m, solta %3d%% (%d q)" % (
                take, main, act[0]["tempo_por"], act[0]["impacto"], tip, butt, lmed, 100 * loose // max(1, len(act)), len(act))
            seq = []
            for r in rs:
                if not seq or seq[-1] != r["clipe"]:
                    seq.append(r["clipe"])
            samp = []
            for r in act:
                p = float(r["posicao"])
                if not samp or p > samp[-1][0] + 1e-4:
                    samp.append((p, float(r["px"]), float(r["py"]), float(r["pz"]), float(r["ponta_alvo_h"]), float(r["ponta_y"]), float(r["hp_alvo"])))
            hp = [(float(r["posicao"]), float(r["hp_alvo"]), r["clipe"]) for r in rs]
            eff = next((p for (p, h, c), (_, h0, _c) in zip(hp[1:], hp[:-1]) if 0 <= h < h0 and c == main), None)
            if "fortaleza" in take:
                L = max(s[0] for s in samp)
                frac = float(act[0]["impacto"])
                top = max(s[5] for s in samp)
                up = next(s[0] for s in samp if s[5] >= 0.95 * top)
                # duracao: o clipe vai ate ~L (ultima amostra), a fracao e da duracao do clipe (0,933 s)
                dur = 0.9333
                line += "; arma em cima aos %.3f s do clipe (ponta %.2f m); efeito aos %.3f s -> %+.0f ms" % (up, top, frac * dur, (frac * dur - up) / scale * 1000)
            elif "empalar" in take:
                pre = [s for s in samp if s[0] <= 0.6]
                mn = min(s[4] for s in pre)
                arrive = next(s[0] for s in pre if s[4] <= mn + 0.03)
                line += "; estocada chega aos %.3f s do clipe (ponta a %.2f m do eixo do alvo)" % (arrive, mn)
                if eff is not None:
                    line += "; efeito aos %.3f s -> %+.0f ms" % (eff, (eff - arrive) / scale * 1000)
            elif "giratorio" in take:
                sp = []
                for a, b in zip(samp, samp[1:]):
                    d = ((b[1] - a[1]) ** 2 + (b[2] - a[2]) ** 2 + (b[3] - a[3]) ** 2) ** 0.5
                    sp.append(((a[0] + b[0]) / 2, d / (b[0] - a[0])))
                pk = max(sp, key=lambda x: x[1])
                line += "; ponta mais rapida aos %.3f s do clipe" % pk[0]
                if eff is not None:
                    line += "; efeito aos %.3f s -> %+.0f ms do pico" % (eff, (eff - pk[0]) / scale * 1000)
            w("   " + line)
            w("      sequencia de clipes: " + " -> ".join(seq) + "; velocidade %.3f" % scale)
    return out


def escudo(src, out):
    w = out.append
    for path in sorted(glob.glob(os.path.join(src, "r3*_escudo*", "escudo_r3.csv"))):
        w("== " + os.path.relpath(path, src))
        acc = defaultdict(list)
        for r in rows(path):
            acc[(r["encaixe"], r["clipe"])].append(r)
        for (cfg, clip), rs in sorted(acc.items()):
            uy = [float(r["uy"]) for r in rs]
            ny = [float(r["ny"]) for r in rs]
            nf = [float(r["nf"]) for r in rs]
            nl = [float(r["nl"]) for r in rs]
            w("   %-12s %-13s alto em pe |u.y| med %.2f; comprido deitado (<0,5) %3d%%; face |n.y| med %.2f (tabua >0,7: %3d%%); frente %+.2f; fora %+.2f; %d q" % (
                cfg, clip, sum(uy) / len(uy), 100 * sum(1 for x in uy if x < 0.5) // len(uy), sum(ny) / len(ny),
                100 * sum(1 for x in ny if x > 0.7) // len(ny), sum(nf) / len(nf), sum(nl) / len(nl), len(rs)))


if __name__ == "__main__":
    out = []
    golpes(sys.argv[1], out)
    escudo(sys.argv[1], out)
    open(sys.argv[2], "w", encoding="utf-8").write("\n".join(out) + "\n")
    print("\n".join(out))
