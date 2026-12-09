"""Rodada 2 (2026-12-09): contas dos golpes (golpes_r2.csv), do escudo (escudo_*.csv) e da corrida (corrida_r2.csv).
Uso: python contas_r2.py <pasta bruto> <saida.txt>"""
import csv, glob, os, sys
from collections import defaultdict

def rows(path):
    with open(path, encoding="utf-8") as f:
        return list(csv.DictReader(f, delimiter=";"))

def golpes(src, out):
    w = out.append
    w("== golpes (60 quadros/s; 'efeito' = quadro em que o alvo perde vida, o mesmo await do VFX; 'cruza' = quadro em que a")
    w("   lamina chega mais perto do alvo de pe enquanto o golpe toca)")
    for path in sorted(glob.glob(os.path.join(src, "r2_golpes*", "golpes_r2.csv"))):
        tag = os.path.basename(os.path.dirname(path)).replace("r2_golpes", "")
        takes = defaultdict(list)
        for r in rows(path):
            takes[r["tomada"]].append(r)
        for take, rs in takes.items():
            counts = defaultdict(int)
            for r in rs:
                if r["clipe"] not in ("Idle", "Walk", "Run", "Hit", ""):
                    counts[r["clipe"]] += 1
            main = max(counts, key=counts.get) if counts else rs[0]["clipe"]
            if "hit" in take:
                main = "Hit"
            act = [r for r in rs if r["clipe"] == main] or rs
            timing = sorted({r["tempo_por"] for r in act})
            tip = min(float(r["ponta_y"]) for r in act)
            loose = sum(1 for r in act if float(r["esq_dist"]) > float(r["dir_dist"]) + 0.06)
            lmed = sorted(float(r["esq_dist"]) for r in act)[len(act) // 2]
            line = "%-9s %-22s clipe %-14s tempo por %-12s ponta min %+.3f m; mao esq. med %.3f m, solta %3d%%" % (
                tag, take, main, "/".join(timing), tip, lmed, 100 * loose // max(1, len(act)))
            # velocidade da ponta por segundo de clipe, nas amostras de posicao distinta
            samp = []
            for r in act:
                p = float(r["posicao"])
                if not samp or p > samp[-1][0] + 1e-4:
                    samp.append((p, float(r["px"]), float(r["py"]), float(r["pz"]), float(r["velocidade"])))
            speeds = []
            for a, b in zip(samp, samp[1:]):
                d = ((b[1] - a[1]) ** 2 + (b[2] - a[2]) ** 2 + (b[3] - a[3]) ** 2) ** 0.5
                speeds.append(((a[0] + b[0]) / 2, d / (b[0] - a[0]), b[4]))
            hp = [(float(r["posicao"]), r["clipe"], float(r["hp_alvo"])) for r in rs]
            eff = next((p for (p, c, h), (_, _, h0) in zip(hp[1:], hp[:-1]) if 0 <= h < h0), None)
            if speeds and "hit" not in take and "morte" not in take:
                pk = max(speeds, key=lambda x: x[1])
                end = next((p for p, v, _ in speeds if p > pk[0] and v < 0.25 * pk[1]), None)
                scale = pk[2] or 1.0
                line += "; ponta mais rapida aos %.2f s do clipe (%.1f m/s)" % (pk[0], pk[1] * scale)
                if end is not None:
                    line += ", golpe para aos %.2f s" % end
                if eff is not None:
                    line += "; efeito aos %.2f s -> %+.0f ms do pico" % (eff, (eff - pk[0]) / scale * 1000)
            w("   " + line)
            if "hit" in take or "morte" in take:
                jumps = []
                prev = None
                for r in rs:
                    if prev is not None and prev["clipe"] != r["clipe"]:
                        jumps.append("%s->%s q%s" % (prev["clipe"], r["clipe"], r["quadro"]))
                    prev = r
                w("        trocas de clipe: " + ", ".join(jumps))
    return out

def escudo(src, out):
    w = out.append
    for path in sorted(glob.glob(os.path.join(src, "r2_escudo*", "escudo_*.csv"))):
        w("== " + os.path.relpath(path, src))
        acc = defaultdict(list)
        for r in rows(path):
            acc[(r["encaixe"], r["clipe"])].append(r)
        for (cfg, clip), rs in acc.items():
            ny = [float(r["ny"]) for r in rs]
            nf = [float(r["nf"]) for r in rs]
            nl = [float(r["nl"]) for r in rs]
            h = [float(r["altura"]) for r in rs]
            w("   %-24s %-13s |n.y| med %.2f max %.2f deitado %3d%%; frente med %+.2f; fora med %+.2f; centro max %.2f m" % (
                cfg, clip, sum(ny) / len(ny), max(ny), 100 * sum(1 for x in ny if x > 0.7) // len(ny), sum(nf) / len(nf), sum(nl) / len(nl), max(h)))

def corrida(src, out):
    w = out.append
    for path in glob.glob(os.path.join(src, "r2_corrida*", "corrida_r2.csv")):
        acc = defaultdict(list)
        for r in rows(path):
            acc[(r["tomada"], r["clipe"])].append(r)
        w("== corrida")
        for (t, c), rs in sorted(acc.items()):
            w("   %-14s %-6s %3d q: ponta min %+.3f m; ponta ao pe esq. min %.3f m, ao pe dir. min %.3f m" % (
                t, c, len(rs), min(float(r["ponta_y"]) for r in rs), min(float(r["ponta_x_tornozelo_e"]) for r in rs), min(float(r["ponta_x_tornozelo_d"]) for r in rs)))

if __name__ == "__main__":
    out = []
    golpes(sys.argv[1], out)
    escudo(sys.argv[1], out)
    corrida(sys.argv[1], out)
    open(sys.argv[2], "w", encoding="utf-8").write("\n".join(out) + "\n")
    print("\n".join(out))
