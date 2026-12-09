# -*- coding: utf-8 -*-
"""Rodada 3 das armas (2026-12-09): os clipes de duas maos que faltavam para a postura 2H (espadao e lanca).

Buff2H, SkillSpin2H, Hit2H e Death2H. Escritos com as mesmas ferramentas de movimentos.py (poses-chave, _two/_two_w,
o corpo dos clipes de uma mao) e com os MESMOS tempos-chave e a mesma duracao dos clipes de origem, para o instante do
efeito (32% no Buff; o pico do giro no SkillSpin) cair no mesmo lugar. Nao muda movimentos.py: so importa dele.
"""
import os
import sys

import numpy as np

sys.path.insert(0, "C:/MUClassicEvolution/Tools/Blender/heroi")
import movimentos as mv                                       # noqa: E402
from movimentos import (P_, edit, rot, stand_2h, _two, _two_w, clip_keys, FPS, TWO_U, TWO_F, TWO_BLADE,   # noqa: E402
                        _r_wind, _r_go, _r_k1, _r_k2, _r_done, _r_land, _r_rel, _r_home,
                        _h_1, _h_2, _h_3, _x_1, _x_2, _x_3, _x_4, _x_5, _x_6)

Z = [0.0, 0.0, 1.0]


def _tilt(deg, fore=0.0, u_deg=0.0):
    """Espadao em pe com a lamina inclinada deg graus para tras no peito (+) ou para a frente (-); o antebraco desce
    fore graus (+ = as maos descem) e o braco u_deg."""
    b = rot(Z, deg) @ np.array(TWO_BLADE)
    f = rot(Z, -fore) @ np.array(TWO_F)
    u = rot(Z, -u_deg) @ np.array(TWO_U)
    return u, f, b


# ---- Buff2H (Fortaleza com espadao ou lanca): as duas maos no cabo, a arma sobe EM PE pela frente do corpo ate as
# maos ficarem na altura da testa, do lado direito do rosto (nao cobre a cara), o peito abre e segura; volta.
# Tempos-chave do Buff (0,12 / 0,30 / 0,40 / 0,64 / 0,80 / 0,933 s): o efeito sai aos 32% = 0,299 s, quando a arma
# chega em cima, como no Buff de uma mao.
_b_dip = _two_w(P_(hip=[0.0, -0.040, 0.0], hip_rot=[0.0, 3.0, 0.0], spine=[0.0, 5.0, 0.0], head=[0.0, -6.0, 0.0]),
                (30.0, -24.0, -4.0), (0.30, 0.94, 0.15), shrug=0.1)
_b_up = _two_w(P_(hip=[0.0, 0.004, 0.0], hip_rot=[0.0, -1.0, 0.0], spine=[0.0, -7.0, 0.0], head=[0.0, 10.0, 0.0]),
               (24.0, 22.0, -6.0), (0.04, 1.0, 0.10), shrug=0.4)
_b_top = edit(_two_w(P_(hip=[0.0, 0.012, 0.0], hip_rot=[0.0, -1.0, 0.0], spine=[0.0, -9.0, 0.0], head=[0.0, 12.0, 0.0],
                        footL={"lift": 6.0}, footR={"lift": 6.0}),
                     (22.0, 27.0, -6.0), (0.02, 1.0, 0.08), shrug=0.5))
_b_rel = _two_w(P_(hip=[0.0, 0.002, 0.0], hip_rot=[0.0, -1.0, 0.0], spine=[0.0, -6.0, 0.0], head=[0.0, 9.0, 0.0]),
                (24.0, 20.0, -6.0), (0.04, 1.0, 0.10), shrug=0.4)
_b_down = _two_w(P_(hip=[0.0, -0.010, 0.0], spine=[0.0, 1.0, 0.0], head=[0.0, 0.0, 0.0]),
                 (28.0, -10.0, -8.0), (0.10, 0.98, 0.18), shrug=0.1)
BUFF_2H = [(0.0, stand_2h(), "s"), (0.12, _b_dip, "out"), (0.30, _b_up, "out"), (0.40, _b_top, "out"), (0.64, _b_rel, "s"),
           (0.80, _b_down, "in"), (28 / FPS, stand_2h(), "out")]


# ---- SkillSpin2H (Golpe Giratorio com espadao ou lanca): o corpo gira igual ao SkillSpin (mesmos tempos, o mesmo pe
# de apoio, a mesma volta inteira; a lamina passa pela frente no mesmo instante) e as duas maos levam a arma deitada
# na altura da cintura, para fora do lado direito. Prepara com a arma atras, a direita; termina com a arma baixa a
# esquerda (como o Attack2H2) e volta a ficar em pe.
def _spin(P, hand, blade, shrug=0.0):
    Q = _two_w(P, hand, blade, shrug=shrug)
    Q["pivot"] = P.get("pivot")
    Q["facing"] = P.get("facing", 0.0)
    return Q


_s_wind = _spin(_r_wind, (28.0, -10.0, 14.0), (-0.20, 0.60, 0.77))
_s_go = _spin(_r_go, (30.0, -22.0, -6.0), (0.80, 0.02, 0.60))
_s_k1 = _spin(_r_k1, (31.0, -24.0, -9.0), (0.93, -0.10, 0.35))
_s_k2 = _spin(_r_k2, (31.0, -24.0, -9.0), (0.93, -0.10, 0.35))
_s_done = _spin(_r_done, (31.0, -24.0, -10.0), (0.95, -0.12, 0.28))
_s_land = _spin(_r_land, (30.0, -26.0, -8.0), (0.80, -0.25, -0.55))
_s_rel = _spin(_r_rel, (31.0, -25.0, -7.0), (0.82, -0.22, -0.52))
_s_home = edit(stand_2h(), pivot="toeL", facing=360.0)
_s_ret = _spin(edit(mv.mix(_r_rel, _r_home, 0.6), pivot="toeL", facing=360.0), (30.0, -12.0, -6.0), (0.45, 0.80, 0.10))
SKILL_SPIN_2H = [(0.0, edit(stand_2h(), pivot="toeL"), "s"), (0.14, _s_wind, "out"), (0.20, _s_go, "in"), (0.25, _s_k1, "in"),
                 (0.47, _s_k2, "lin"), (0.60, _s_done, "out"), (0.69, _s_land, "s"), (0.76, _s_rel, "s"), (0.85, _s_ret, "in"),
                 (28 / FPS, _s_home, "out")]


# ---- Hit2H: o corpo do Hit (peito para tras, joelhos cedem, volta) com as duas maos no cabo: a arma vai um pouco
# para tras com o peito e as maos descem um nada; volta em pe. Mesma duracao do Hit (22 quadros).
def _hit(P, deg, fore, u_deg=0.0):
    u, f, b = _tilt(deg, fore, u_deg)
    return _two(P, u, f, b, shrug=0.2)


HIT_2H = [(0.0, stand_2h(), "s"), (0.10, _hit(_h_1, 10.0, 8.0, 4.0), "out"), (0.22, _hit(_h_2, 14.0, 12.0, 6.0), "s"),
          (0.47, _hit(_h_3, -3.0, -2.0), "s"), (22 / FPS, stand_2h(), "s")]


# ---- Death2H: o corpo do Death (cede, senta, deita de costas). As duas maos ficam no cabo ate o fim. Cedendo, a arma
# fica em pe; ao sentar, as maos sobem um pouco a frente do peito e a arma deita PARA A DIREITA, a ~25 graus (de pe, o pe
# da lanca entrava 24 cm no chao quando o quadril descia); deitado, as maos ficam no peito (a pegada do Idle2H) e a
# lamina fica para a direita, do lado da cabeca, um pouco acima do chao. Medido com a lanca (lote2_15, o pe mais
# comprido) e com o espadao (lote3_12): ponta e pe da arma acima do chao em todos os quadros.

_d_1 = _hit(_x_1, 16.0, 10.0, 4.0)
_d_2 = _two(_x_2, *_tilt(-6.0, 14.0, 6.0), shrug=0.2)
POLE_SIT = [0.0, -0.3, 1.0]           # sentando: o cotovelo esquerdo abre para fora (o punho esquerdo passava de 90 graus)
_d_3 = _two_w(_x_3, (28.0, 12.0, -4.0), (0.20, 0.40, 0.89), poleL=POLE_SIT, shrug=0.2)
_d_23 = _two_w(mv.mix(_x_2, _x_3, 0.55), (32.0, 4.0, -4.0), (0.45, 0.62, 0.64), poleL=POLE_SIT, shrug=0.2)
LIE = [-0.06, 0.55, 0.83]             # deitado: a lamina vai para a direita e para o lado da cabeca, quase rente ao chao
_d_4 = _two(_x_4, TWO_U, TWO_F, LIE)
_d_5 = _two(_x_5, TWO_U, TWO_F, [-0.06, 0.56, 0.82])
_d_6 = _two(_x_6, TWO_U, TWO_F, [-0.06, 0.57, 0.82])
DEATH_2H = [(0.0, stand_2h(), "s"), (0.18, _d_1, "out"), (0.50, _d_2, "in"), (0.70, _d_23, "lin"), (0.86, _d_3, "out"), (1.22, _d_4, "lin"), (1.36, _d_5, "out"),
            (1.58, _d_6, "s"), (70 / FPS, _d_6, "lin")]


CLIPS = {
    "Buff2H": dict(length=28 / FPS, pose=clip_keys(BUFF_2H, {"head": 0.04}, "Buff2H")),
    "SkillSpin2H": dict(length=28 / FPS, pose=clip_keys(SKILL_SPIN_2H, None, "SkillSpin2H")),
    "Hit2H": dict(length=22 / FPS, pose=clip_keys(HIT_2H, {"head": 0.03}, "Hit2H")),
    "Death2H": dict(length=70 / FPS, pose=clip_keys(DEATH_2H, None, "Death2H")),
}
