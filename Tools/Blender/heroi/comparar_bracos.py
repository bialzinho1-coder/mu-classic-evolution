# -*- coding: utf-8 -*-
"""Tabela "antes x depois" das medidas de braco, a partir de dois resultados de bracos.py (--json).

    python comparar_bracos.py <antes.json> <depois.json> [saida.txt]

Para cada clipe e cada braco: o pior quadro de cada medida, antes e depois, e quanto passou do limite.
"""
import json
import sys

ROWS = [("fora", "abertura lateral (graus)", "max"), ("tras", "para tras das costas (graus)", "max"),
        ("cotovelo", "flexao do cotovelo, menor", "min"), ("cotovelo", "flexao do cotovelo, maior", "max"),
        ("lado", "cotovelo dobra de lado", "abs"), ("giro", "rotacao do ombro, para fora", "min"),
        ("giro", "rotacao do ombro, para dentro", "max"), ("antebraco", "torcao do antebraco, supina", "min"),
        ("antebraco", "torcao do antebraco, prona", "max"), ("entra_corpo", "entra no corpo (cm)", "max"),
        ("entra_armadura", "entra na armadura (cm)", "max")]
ORDER = ["Idle", "Walk", "Run", "Attack", "Attack2", "SkillSlash", "SkillDown", "SkillThrust", "SkillUp", "SkillSpin", "Buff", "Hit", "Death"]


def cell(m, how):
    """(texto, passou do limite?) de uma medida de um braco."""
    if m is None:
        return "      -", False
    if how == "abs":
        v, q = max(((abs(m["min"]), m["q_min"]), (abs(m["max"]), m["q_max"])))
        v = m["min"] if abs(m["min"]) >= abs(m["max"]) else m["max"]
    else:
        v, q = m[how], m["q_" + how]
    lim = m.get("limite")
    bad = False
    if lim:
        bad = v < lim[0] - 1e-6 or v > lim[1] + 1e-6
    return "%6.1f (q%3d)%s" % (v, q, " FORA" if bad else "     "), bad


def limit(m):
    lim = m.get("limite") if m else None
    return "%g a %g" % (lim[0], lim[1]) if lim else "sem limite"


def main():
    a, b = json.load(open(sys.argv[1], encoding="utf-8")), json.load(open(sys.argv[2], encoding="utf-8"))
    lines = ["Bracos: pior quadro de cada medida, ANTES x DEPOIS (graus em relacao ao tronco; cm no tamanho do jogo)",
             "q = numero do quadro (30 por segundo). FORA = passou do limite.", ""]
    bad_a = bad_b = 0
    for clip in [c for c in ORDER if c in a and c in b]:
        lines.append("== %-11s antes %.2f s | depois %.2f s      fora do limite (quadros x medidas): antes %d, depois %d" % (
            clip, a[clip]["duracao"], b[clip]["duracao"], a[clip].get("fora", 0), b[clip].get("fora", 0)))
        bad_a += a[clip].get("fora", 0)
        bad_b += b[clip].get("fora", 0)
        lines.append("   %-30s %-12s | %-18s %-18s | %-18s %-18s" % ("medida", "limite", "ESQUERDO antes", "ESQUERDO depois", "DIREITO antes", "DIREITO depois"))
        for key, label, how in ROWS:
            cells = []
            for side in ("Left", "Right"):
                cells.append(cell(a[clip]["medidas"][side].get(key), how)[0])
                cells.append(cell(b[clip]["medidas"][side].get(key), how)[0])
            lines.append("   %-30s %-12s | %-18s %-18s | %-18s %-18s" % (label, limit(b[clip]["medidas"]["Left"].get(key)), *cells))
        lines.append("")
    lines.append("TOTAL de medidas fora do limite (quadros x medidas x bracos): antes %d, depois %d" % (bad_a, bad_b))
    text = "\n".join(lines) + "\n"
    print(text)
    if len(sys.argv) > 3:
        with open(sys.argv[3], "w", encoding="utf-8") as f:
            f.write(text)


if __name__ == "__main__":
    main()
