# -*- coding: utf-8 -*-
"""Numeros de referencia para conferir as contas da Bancada (Tools/Bancada/VALIDACAO.md).

    python Tools/Bancada/testes/referencia.py [saida.json]

Roda os PROPRIOS scripts de medicao da equipe (Tools/Blender/heroi/: medir.py, bracos.py, medir2.py, medir_armas.py;
sao numpy puro, nao precisam do Blender) nos mesmos clipes e montagens que testes/validar.mjs mede pela bancada, e grava
o minimo e o maximo de cada medida. O validar.mjs compara os dois.
"""
import json
import sys
from pathlib import Path

import numpy as np

RAIZ = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(RAIZ / "Tools" / "Blender" / "heroi"))

from medir import Hero  # noqa: E402
from bracos import Arms  # noqa: E402
from medir_armas import Armed, Weapon  # noqa: E402

MODELOS = RAIZ / "Client" / "Assets" / "Models"
HEROI = str(MODELOS / "hero_knight.glb")
ARMAS = MODELOS / "Armas"

# (clipe, armas: [(chave da pegada, arquivo da arma)], maos: [(mao, indice da arma)])
CASOS = {
    "Idle_903": ("Idle", [("uma_mao_direita", "lote2_01")], [("Right", 0)]),
    "Attack_903": ("Attack", [("uma_mao_direita", "lote2_01")], [("Right", 0)]),
    "AttackDual_903_903": ("AttackDual", [("uma_mao_direita", "lote2_01"), ("uma_mao_esquerda", "lote2_01")], [("Right", 0), ("Left", 1)]),
    "Attack2H_904": ("Attack2H", [("duas_maos_direita", "lote3_12")], [("Right", 0), ("Left", 0)]),
}


def faixa(v):
    v = np.asarray(v, float)
    return [float(v.min()), float(v.max())]


def main():
    out_path = sys.argv[1] if len(sys.argv) > 1 else None
    peg = json.load(open(MODELOS / "hero_knight.pegadas.json", encoding="utf-8"))
    hero = Armed(HEROI, peg)          # medir.Hero + as armas de medir_armas
    arms = Arms(HEROI)                # bracos.py (cotovelo)
    res = {}
    for caso, (clipe, armas, maos) in CASOS.items():
        wpns = [(k, Weapon(str(ARMAS / (f + ".glb")))) for k, f in armas]
        length, rows = hero.clip_frames(clipe)          # medir.py: joelho, punho, sola, quadril (30 q/s)
        _, arows = arms.clip_rows(clipe, gap=False)     # bracos.py: cotovelo e lado
        r = {"quadros": len(rows)}
        for s in ("Left", "Right"):
            r["punho_" + s] = faixa([x["punho_" + s] for x in rows])
            r["joelho_" + s] = faixa([x["joelho_" + s] for x in rows])
            r["joelho_frente_" + s] = faixa([x["joelho_frente_" + s] for x in rows])
            r["sola_" + s] = faixa([x["sola_" + s] for x in rows])
            r["cotovelo_" + s] = faixa([x[s]["cotovelo"] for x in arows])
            r["cotovelo_lado_" + s] = faixa([x[s]["lado"] for x in arows])
        # armas (medir_armas.py: hand_on, blade, blade_gap), quadro a quadro como em measure()
        acc = {}
        clip = hero.clips[clipe]
        for x in rows:
            W = hero.sk.fk(hero.sk.sample(clip, x["t"]))
            sv = hero.sk.skin(W, hero.P, hero.J, hero.W)
            acc.setdefault("quadril_z", []).append(hero.sk.pos(W, "Hips")[2] * 180)   # medir2.py idle: quadril_lado
            Ms =[hero.weapon_frame(W, k) for k, _ in wpns]
            for i, (M, (_, w)) in enumerate(zip(Ms, wpns)):
                b = hero.blade(W, M, w)
                acc.setdefault("ponta_y_%d" % i, []).append(b["ponta_y_cm"])
                acc.setdefault("lamina_corpo_%d" % i, []).append(hero.blade_gap(sv, M, w))
            for s, i in maos:
                h = hero.hand_on(W, sv, Ms[i], wpns[i][1], s)
                acc.setdefault("cabo_palma_" + s, []).append(h["cabo_palma_cm"])
                acc.setdefault("pele_dentro_" + s, []).append(h["pele_dentro_do_cabo_cm"])
                acc.setdefault("fora_do_cabo_" + s, []).append(0 if h["palma_no_cabo"] else 1)
        r["quadril_lado_amplitude"] = float(np.ptp(acc.pop("quadril_z")))
        for k, v in acc.items():
            r[k] = int(sum(v)) if k.startswith("fora_do_cabo") else faixa(v)
        r["armas"] = {k: {"cabo": list(w.grip), "raio_cabo": w.grip_radius, "guarda": w.guard, "ponta": w.tip} for k, w in wpns}
        res[caso] = r
        print(caso, "ok", flush=True)
    txt = json.dumps(res, indent=1, ensure_ascii=False)
    if out_path:
        Path(out_path).parent.mkdir(parents=True, exist_ok=True)
        Path(out_path).write_text(txt, encoding="utf-8")
    else:
        print(txt)


if __name__ == "__main__":
    main()
