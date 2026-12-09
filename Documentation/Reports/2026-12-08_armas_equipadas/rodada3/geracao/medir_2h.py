# -*- coding: utf-8 -*-
"""Medidas dos clipes de duas maos da rodada 3 (fora do jogo), com o espadao pronto lote3_12 preso como o jogo prende
(duas_maos_direita). Para cada clipe: joelho, cotovelo, punho, tronco, olhar; mao direita e esquerda no cabo (distancia
do eixo, palma dentro do trecho do cabo); lamina (graus, altura da ponta, distancia ao corpo). Mede tambem os clipes de
origem (Buff, SkillSpin, Hit, Death) com o mesmo espadao, que e o que o jogo mostrava antes.

    python medir_2h.py <heroi.glb> <pegadas.json> [--quadros] [--json=saida.json] [--clipes=a,b]
"""
import json
import sys

import numpy as np

sys.path.insert(0, "C:/MUClassicEvolution/Tools/Blender/heroi")
import medir_armas as ma                                       # noqa: E402

PAIRS = [("Buff", "Buff2H"), ("SkillSpin", "SkillSpin2H"), ("Hit", "Hit2H"), ("Death", "Death2H")]


def main():
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    opts = {a.split("=")[0]: (a.split("=", 1)[1] if "=" in a else True) for a in sys.argv[1:] if a.startswith("--")}
    peg = json.load(open(args[1], encoding="utf-8"))
    hero = ma.Armed(args[0], peg)
    wpn = ma.Weapon(ma.PRONTAS + opts.get("--arma", "lote3_12") + ".glb")
    want = opts["--clipes"].split(",") if "--clipes" in opts else [c for p in PAIRS for c in p]
    out = {}
    for name in want:
        if name not in hero.clips:
            print("sem clipe", name)
            continue
        s, rows = ma.summarize(hero, "2H", wpn, name)
        keep = ("joelho_E", "joelho_D", "cotovelo_E", "cotovelo_D", "punho_E", "punho_D", "cabo_palma_cm_E", "cabo_palma_cm_D",
                "quadros_com_palma_fora_do_cabo_E", "quadros_com_palma_fora_do_cabo_D", "lamina_graus_arma_D",
                "ponta_altura_cm_arma_D", "lamina_ao_corpo_cm_arma_D", "tronco", "olhar", "quadril_altura_cm")
        print("== %-12s %.3f s, %d quadros" % (name, s["duracao_s"], s["quadros"]))
        for k in keep:
            print("   %-34s %s" % (k, s[k]))
        tips = np.array([r["arma_D"]["ponta_y_cm"] for r in rows])
        poms = []
        for t, length, W in ma.frames(hero, name):
            M = hero.weapon_frame(W, "duas_maos_direita")
            p = M[:3, :3] @ np.array([wpn.axis_xz[0], wpn.pommel, wpn.axis_xz[1]]) + M[:3, 3]
            poms.append(float(p[1]) * ma.CM)
        for r, p in zip(rows, poms):
            r["pomo_cm"] = p
        # pomo: a outra ponta da arma
        out[name] = {k: s[k] for k in keep}
        out[name]["duracao_s"] = s["duracao_s"]
        if "--quadros" in opts:
            for r in rows:
                print("   t %.3f  lam %6.1f  ponta %6.1f cm  corpo %5.1f  palmaD %4.1f  palmaE %5.1f %s  joelhos %5.1f %5.1f  punhos %4.1f %4.1f  tronco %5.1f  pomo %5.1f" % (
                    r["t"], r["arma_D"]["lamina"], r["arma_D"]["ponta_y_cm"], r["arma_D"]["lamina_corpo_cm"],
                    r["mao_D"]["cabo_palma_cm"], r["mao_E"]["cabo_palma_cm"], "ok" if r["mao_E"]["palma_no_cabo"] else "FORA",
                    r["joelho_Left"], r["joelho_Right"], r["punho_Left"], r["punho_Right"], r["tronco"], r["pomo_cm"]))
        out[name]["ponta_min_cm"] = float(tips.min())
        out[name]["pomo_min_cm"] = float(min(poms))
        print("   %-34s %.1f / %.1f" % ("ponta_min / pomo_min (cm do chao)", tips.min(), min(poms)))
    if "--json" in opts:
        json.dump(out, open(opts["--json"], "w", encoding="utf-8"), indent=1, ensure_ascii=False, default=float)


if __name__ == "__main__":
    main()
