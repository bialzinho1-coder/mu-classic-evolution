# -*- coding: utf-8 -*-
"""Variantes de duas maos das habilidades que soltavam a mao esquerda da arma de duas maos (2026-12-10, pedido do
Diretor: espadao e lanca seguros com as duas maos em tudo). SkillDown2H, SkillUp2H, SkillThrust2H, SkillCyclone2H e
SkillDefense2H.

Mesma receita das variantes 2H que ja estao no jogo (SkillSlash2H, SkillImpale2H; Buff2H, SkillSpin2H, Hit2H e Death2H
da rodada 3 das armas): o CORPO de cada pose-chave e o do clipe de base (quadril, coluna, cabeca, pes e o giro), com os
MESMOS tempos-chave e a mesma duracao, para o acerto (32% do clipe) e o rastro cairem no mesmo lugar; muda so o que os
bracos fazem: a mao direita e posta pelo lugar (_two_w: cm do jogo a partir do ombro direito, frente/cima/direita do
personagem) com a lamina pedida, e a esquerda vai junto no cabo (rig._two_hand_left). A lamina segue o rumo da lamina do
golpe de base em cada chave (o golpe le igual), com as maos mais perto do corpo para a esquerda alcancar o cabo.

Acrescentados ao heroi por acrescentar_clipes.py (nada antigo muda). Nao muda movimentos.py: so importa dele.
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import movimentos as mv                                       # noqa: E402
from movimentos import (stand_2h, _two_w, _over, clip_keys, FPS,         # noqa: E402
                        _d_dip, _d_up, _d_hit, _d_end, _d_set, _d_rel, _d_back, _d_back2,
                        _u_wind, _u_mid, _u_hit, _u_end, _u_set, _u_rel, _u_down,
                        _t_wind, _t_step, _t_hit, _t_set, _t_rel, _t_back,
                        _s_lift, _s_wind, _s_mid, _s_hit, _s_end, _s_set, _s_rel, _s_up, _s_back,
                        _e_rise, _e_up, _e_over, _e_hold, _e_down)

H = {"head": 0.03}
# Para onde vai o cotovelo esquerdo (o padrao e movimentos.TWO_POLE_L = [0,10, -1, 0,35], para baixo e para fora).
# Descendente, do acerto ao fim: mais para baixo; com o padrao o antebraco esquerdo torcia ate -95 graus (limite 90).
# Ascendente, arma baixa a direita: para baixo e um nada para dentro; com o padrao torcia ate -104.
POLE_DOWN = [0.07, -1.0, 0.22]
POLE_IN = [-0.05, -1.0, 0.0]


def _w(P, hand, blade, **kw):
    """O corpo da pose P (clipe de base) com as duas maos no cabo."""
    return _two_w(P, hand, blade, **kw)


# ---- SkillDown2H (Golpe Descendente): o mesmo salto curto; o espadao sobe com as duas maos por cima da cabeca, para
# tras, no alto do salto e desce reto pela frente (a lamina passa pela frente aos 32% = 0,277 s), segura baixo e volta.
_D_DIP = _w(_d_dip, (30.0, -20.0, -6.0), (0.30, 0.94, 0.15), shrug=0.1)
_D_UP = _w(_d_up, (4.0, 28.0, -22.0), (-0.70, 0.66, 0.25), shrug=0.5)
_D_HIT = _w(_d_hit, (34.0, -6.0, -14.0), (0.93, 0.33, 0.10), shrug=0.3, poleL=POLE_DOWN)
_D_END = _w(_d_end, (24.0, -33.0, -10.0), (0.83, -0.56, 0.02), shrug=0.1, poleL=POLE_DOWN)
_D_SET = _w(_d_set, (24.0, -34.0, -10.0), (0.82, -0.58, 0.02), shrug=0.1, poleL=POLE_DOWN)
_D_REL = _w(_d_rel, (25.0, -32.0, -10.0), (0.83, -0.56, 0.02), shrug=0.1, poleL=POLE_DOWN)
_D_BACK = _w(_d_back, (32.0, -16.0, -6.0), (0.55, 0.83, 0.08))
_D_BACK2 = _w(_d_back2, (31.0, -15.0, -8.0), (0.30, 0.94, 0.15))
SKILL_DOWN_2H = [(0.0, stand_2h(), "s"), (0.10, _D_DIP, "s"), (0.215, _D_UP, "out"), (0.277, _D_HIT, "in"),
                 (0.315, _over(_D_HIT, _D_END, 1.12), "out"), (0.37, _D_END, "s"), (0.43, _D_SET, "out"), (0.58, _D_REL, "s"),
                 (0.72, _D_BACK, "s"), (0.80, _D_BACK2, "s"), (26 / FPS, stand_2h(), "s")]

# ---- SkillUp2H (Golpe Ascendente): a arma desce baixa a direita, com a ponta para a frente e para baixo (para tras, o
# antebraco esquerdo virava de um lado para o outro num quadro), sobe cortando pela frente (aos 32% = 0,32 s) e termina
# EM PE no alto, as duas maos acima da cabeca; desce e volta.
_U_WIND = _w(_u_wind, (22.0, -36.0, 4.0), (0.72, -0.60, 0.35), poleL=POLE_IN)
_U_MID = _w(_u_mid, (26.0, -34.0, -2.0), (0.92, -0.30, 0.25), poleL=POLE_IN)
_U_HIT = _w(_u_hit, (34.0, -18.0, -10.0), (0.80, 0.60, 0.02), shrug=0.2, poleL=POLE_DOWN)
_U_END = _w(_u_end, (14.0, 26.0, -16.0), (0.02, 1.0, 0.10), shrug=0.5)
_U_SET = _w(_u_set, (13.0, 28.0, -16.0), (-0.03, 1.0, 0.10), shrug=0.5)
_U_REL = _w(_u_rel, (16.0, 20.0, -14.0), (0.02, 1.0, 0.10), shrug=0.4)
_U_DOWN = _w(_u_down, (30.0, -10.0, -6.0), (0.55, 0.83, 0.05))
SKILL_UP_2H = [(0.0, stand_2h(), "s"), (0.21, _U_WIND, "out"), (0.27, _U_MID, "in"), (0.32, _U_HIT, "lin"),
               (0.37, _over(_U_HIT, _U_END, 1.1), "out"), (0.44, _U_END, "s"), (0.50, _U_SET, "out"), (0.68, _U_REL, "s"),
               (0.84, _U_DOWN, "in"), (1.0, stand_2h(), "out")]

# ---- SkillThrust2H (Estocada): as maos recolhem baixas a direita do quadril com a ponta para a frente, e as duas
# empurram a arma reta para a frente no passo (a ponta chega aos 32% = 0,256 s); segura esticada e volta.
_T_WIND = _w(_t_wind, (22.0, -28.0, 2.0), (0.98, 0.12, 0.12))
_T_STEP = _w(_t_step, (28.0, -26.0, -8.0), (0.99, 0.08, 0.04))
_T_HIT = _w(_t_hit, (34.0, -16.0, -12.0), (0.99, 0.12, -0.04), shrug=0.2)
_T_SET = _w(_t_set, (34.0, -16.0, -12.0), (0.99, 0.12, -0.05), shrug=0.2)
_T_REL = _w(_t_rel, (33.0, -17.0, -12.0), (0.99, 0.11, -0.04), shrug=0.2)
_T_BACK = _w(_t_back, (30.0, -16.0, -6.0), (0.55, 0.83, 0.05))
SKILL_THRUST_2H = [(0.0, stand_2h(), "s"), (0.15, _T_WIND, "out"), (0.205, _T_STEP, "lin"), (0.256, _T_HIT, "lin"),
                   (0.295, _over(_T_HIT, _T_SET, 1.6), "out"), (0.36, _T_SET, "s"), (0.56, _T_REL, "s"), (0.68, _T_BACK, "s"),
                   (0.80, stand_2h(), "out")]

# ---- SkillCyclone2H (Ciclone): o reves na altura da cintura. As duas maos levam a arma ate o quadril esquerdo (os
# punhos cruzam, como num espadao de verdade), varrem pela frente da esquerda para a direita (aos 32% = 0,288 s) e
# SEGURAM abertas para a direita e para tras (a mesma pose do preparo do Attack2H2); volta em pe.
_C_LIFT = _w(_s_lift, (14.0, -20.0, -20.0), (0.10, 0.90, -0.40), shrug=0.2)
_C_WIND = _w(_s_wind, (10.0, -16.0, -16.0), (-0.55, -0.10, -0.83))
_C_MID = _w(_s_mid, (18.0, -32.0, -8.0), (0.45, -0.10, -0.89))
_C_HIT = _w(_s_hit, (38.0, -24.0, -2.0), (0.80, -0.08, 0.59))
_C_END = _w(_s_end, (26.0, -26.0, 16.0), (-0.55, -0.05, 0.83))
_C_SET = _w(_s_set, (26.0, -27.0, 16.0), (-0.57, -0.05, 0.82))
_C_REL = _w(_s_rel, (27.0, -26.0, 15.0), (-0.53, -0.05, 0.84))
_C_UP = _w(_s_up, (28.0, -24.0, 4.0), (-0.20, 0.60, 0.77))
_C_BACK = _w(_s_back, (31.0, -14.0, -6.0), (0.45, 0.85, 0.10))
SKILL_CYCLONE_2H = [(0.0, stand_2h(), "s"), (0.09, _C_LIFT, "in"), (0.19, _C_WIND, "out"), (0.242, _C_MID, "in"), (0.288, _C_HIT, "lin"),
                    (0.33, _over(_C_HIT, _C_END, 1.08), "out"), (0.41, _C_END, "s"), (0.51, _C_SET, "s"), (0.62, _C_REL, "s"),
                    (0.70, _C_UP, "s"), (0.80, _C_BACK, "s"), (0.90, stand_2h(), "out")]

# ---- SkillDefense2H (Defesa): sem escudo (arma de duas maos), a guarda e a propria arma: ela sobe atravessada na
# frente do peito com as duas maos, a ponta para cima e para a esquerda (o mesmo aparo alto da Defesa de base), o peso
# vai para tras (o pe direito recua meio passo), sem agachar; segura de 0,32 a 0,72 s e volta.
_E_RISE = _w(_e_rise, (32.0, -16.0, -12.0), (0.45, 0.80, -0.35), shrug=0.2)
_E_UP = _w(_e_up, (30.0, 0.0, -22.0), (0.20, 0.55, -0.81), shrug=0.3)
_E_OVER = _w(_e_over, (30.0, 1.0, -23.0), (0.20, 0.57, -0.80), shrug=0.3)
_E_HOLD = _w(_e_hold, (30.0, 0.0, -22.0), (0.20, 0.55, -0.81), shrug=0.3)
_E_DOWN = _w(_e_down, (31.0, -14.0, -8.0), (0.45, 0.85, 0.0))
SKILL_DEFENSE_2H = [(0.0, stand_2h(), "s"), (0.12, _E_RISE, "in"), (0.26, _E_UP, "out"), (0.32, _E_OVER, "s"), (0.40, _E_UP, "s"),
                    (0.68, _E_HOLD, "s"), (0.85, _E_DOWN, "s"), (1.0, stand_2h(), "out")]


CLIPS = {
    "SkillDown2H": dict(length=26 / FPS, pose=clip_keys(SKILL_DOWN_2H, H, "SkillDown2H")),
    "SkillUp2H": dict(length=1.0, pose=clip_keys(SKILL_UP_2H, H, "SkillUp2H")),
    "SkillThrust2H": dict(length=0.8, pose=clip_keys(SKILL_THRUST_2H, H, "SkillThrust2H")),
    "SkillCyclone2H": dict(length=0.9, pose=clip_keys(SKILL_CYCLONE_2H, H, "SkillCyclone2H")),
    "SkillDefense2H": dict(length=1.0, pose=clip_keys(SKILL_DEFENSE_2H, H, "SkillDefense2H")),
}
# a duracao de cada um e a do clipe de base (movimentos.CLIPS): conferido ao gerar
for _n, _s in CLIPS.items():
    assert abs(_s["length"] - mv.CLIPS[_n[:-2]]["length"]) < 1e-9, _n
