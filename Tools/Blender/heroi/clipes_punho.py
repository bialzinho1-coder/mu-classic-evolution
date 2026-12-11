# -*- coding: utf-8 -*-
"""Clipes do heroi SEM ARMA (as duas maos vazias): parado, andar, correr e os dois socos. Entram por
acrescentar_clipes.py, no fim de uma copia do heroi, sem mexer no resto:

    python acrescentar_clipes.py <entrada.glb> <saida.glb> --modulo=clipes_punho

  IdleFist, WalkFist, RunFist   os de base (Idle, Walk, Run) com as pernas, o quadril, o tronco e a cabeca iguais
                                (mesma duracao, mesmas fases: a troca parado/andar/correr e a mistura andar->correr nao
                                mudam); o braco direito deixa de ser o da espada e vira o espelho do esquerdo (solto,
                                balancando ao contrario dele, mao relaxada, sem fechar na pegada da arma)
  AttackFist                    soco de direita (0,8 s; acerta aos 32% = 0,256 s, como o Attack)
  AttackFist2                   soco de esquerda (0,8 s; acerta aos 32%, como o Attack2)

Os socos sao em pe e simples (sem guarda de boxe agachada): antecipacao curta (o punho recua ao lado do peito e o
ombro do soco vai um pouco para tras), meio passo curto do pe esquerdo, quadril e ombros girando para o soco, o outro
punho recolhido junto ao peito, o braco do soco quase estendido na altura do ombro no acerto, segura a pose e volta
para o parado sem arma. Os punhos fecham pelo "fist" do rig (os dedos dobram nas tres juntas; o polegar nao dobra).
"""
import math
import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import movimentos as mv                                          # noqa: E402
from movimentos import (arm, arm_uf, edit, mix, stand, clip_keys, FPS, ARM_L, WR, WALK, RUN, WALK_ARMS, RUN_ARMS,   # noqa: E402
                        WALK_CLAV, RUN_CLAV, WALK_CLIP_SPEED, RUN_CLIP_SPEED, ARM_LAG, _hold, _stride, _leg_phase, _clav,
                        _chest, _F_UP)

# braco direito vazio, parado: o do braco esquerdo (balanco, abertura, flexao, rotacao), um nada mais aberto (o
# lado direito do saiote da armadura 1 e o que pediu 19,5 no braco da espada)
ARM_RF = (ARM_L[0], ARM_L[1] + 1.0, ARM_L[2], ARM_L[3])
RELAX = 0.25            # mao solta (o mesmo da esquerda no parado de base)
PUNCH = 2.4             # punho fechado do soco: dedos 84, 72 e 72 graus nas tres juntas
GUARD = 2.0             # punho recolhido junto ao peito


def _no_blade(P):
    P.pop("blade", None)
    P.pop("blade_w", None)
    return P


def stand_fist():
    """Em pe sem arma: a pose de onde os socos saem e para onde voltam."""
    P = stand()
    P["handR"] = arm(*ARM_RF, fist=RELAX, shrug=0.0, free=True)
    return _no_blade(P)


# ---------------------------------------------------------------------------------------------- parado, andar, correr
def idle_fist(t, length=6.0):
    """O Idle de base; o braco direito faz o que o esquerdo faz, do outro lado do peso (vai um pouco a frente quando o
    peso esta na perna direita) e com a mao abrindo e fechando em outra fase."""
    P = mv.idle(t, length)
    w = 2 * math.pi * t / length
    br2 = math.sin(3 * w - 0.9)
    inh = 0.5 + 0.5 * br2
    sw = _hold(math.sin(w), 1.6)
    sw2 = _hold(math.sin(w - 0.7), 1.6)
    up = 1.0 + 6.0 * inh
    r = ARM_RF
    P["handR"] = arm(r[0] + 0.8 * br2 - 1.5 * sw2 + 2.5 * max(0.0, sw), r[1] + 0.5 * inh + 0.9 * max(0.0, sw),
                     r[2] + 1.5 * br2 + 3.0 * (0.5 + 0.5 * math.sin(2 * w - 0.6)), r[3],
                     fist=0.22 + 0.25 * (0.5 + 0.5 * math.sin(2 * w + 0.9)), shrug=0.0, clav_up=up,
                     wrist=(0.0, WR * (0.5 + 0.5 * math.sin(2 * w + 0.5)), -3.0 * math.sin(w)), free=True)
    return _no_blade(P)


def _free_right(P, t, leg_len, cfg, g, speed, fist, shrug, back_max, clav):
    """Braco direito da marcha igual ao esquerdo de _gait_arms, em oposicao a ele (a mesma fase da perna oposta)."""
    T = cfg["length"]
    w = 2 * math.pi * ((t / T) % 1.0)
    ph = _leg_phase(cfg, _stride(cfg, speed, leg_len))
    a = math.cos(w - ph - 2 * math.pi * ARM_LAG / T)
    mid = 1.0 - a * a
    cR, _ = _clav(w, T, ph, clav)
    P["handR"] = arm(g["sw"][0] + g["sw"][1] * a, g["out"][0] + 1.0 + g["out"][1] * mid, g["flex"][0] + g["flex"][1] * a, g["rot"],
                     fist=fist, shrug=shrug, back_max=back_max, clav_up=cR, free=True)
    return _no_blade(P)


def walk_fist(t, leg_len=0.47, rig=None):
    return _free_right(mv.walk(t, leg_len, rig), t, leg_len, WALK, WALK_ARMS, WALK_CLIP_SPEED, 0.3, 0.0, 20.0, WALK_CLAV)


def run_fist(t, leg_len=0.47):
    return _free_right(mv.run(t, leg_len), t, leg_len, RUN, RUN_ARMS, RUN_CLIP_SPEED, 0.7, 0.04, 34.0, RUN_CLAV)


# ---------------------------------------------------------------------------------------------- socos
def _unit(v):
    v = np.asarray(v, float)
    return v / np.linalg.norm(v)


def aim(P, side, u_w, f_w, sz=1.0, **extra):
    """Braco de um lado dado no espaco do PERSONAGEM (frente, cima, direita): u = ombro->cotovelo, f = cotovelo->punho.
    Convertido para o espaco do peito da propria pose (o braco esquerdo guarda o lado espelhado)."""
    C = _chest(P).T
    sg = 1.0 if side == "R" else -1.0
    u_w, f_w = np.array(u_w, float), np.array(f_w, float)
    u_w[2] *= sz
    f_w[2] *= sz
    u, f = C @ _unit(u_w), C @ _unit(f_w)
    u[2] *= sg
    f[2] *= sg
    hand = "hand" + side
    keep = {k: v for k, v in P[hand].items() if k not in ("pos", "pos_w", "pole", "auto", "uf")}
    keep.update(extra)
    P = dict(P)
    P[hand] = arm_uf(u, f, **keep)
    return P


def F(base, **kw):
    d = dict(base)
    d.update(kw)
    return d


# pe esquerdo: meio passo curto (0,15 comprimento de perna, ~13 cm no jogo; o Attack da 0,30)
SMALL = 0.15
_P_UP = F(_F_UP, pos=[0.01, 0.022, 0.0], lift=4.0, pitch=3.0)
_P_LAND = {"pos": [SMALL, 0.0, 0.010], "lift": 0.0, "pitch": 0.0, "strike": 10.0, "toe_flat": 1.0}
_P_DOWN = {"pos": [SMALL, 0.0, 0.010], "lift": 0.0, "pitch": 0.0, "strike": 0.0, "toe_flat": 1.0}
_P_BACK = {"pos": [0.06, 0.028, 0.005], "lift": 0.0, "pitch": 3.0, "strike": 0.0, "toe_flat": 0.0}


# bracos dos socos. Por angulo, no peito (balanco, abertura, flexao, rotacao; arm()):
WIND_ARM = (-14.0, 24.0, 108.0, -4.0)     # punho do soco recuado ao lado do peito, cotovelo para tras
GUARD_ARM = (30.0, 18.0, 104.0, 0.0)      # o outro punho recolhido na frente do peito
GUARD_PULL = (22.0, 20.0, 112.0, 0.0)     # ... e puxado um pouco para tras quando o soco sai (o contrapeso)
BACK_ARM = (14.0, 22.0, 60.0, 4.0)        # o punho voltando, descendo por fora
# braco do soco no espaco do personagem (frente, cima, para fora do lado do soco): ombro->cotovelo, cotovelo->punho
HIT_U, HIT_F = (0.95, -0.13, 0.04), (0.98, 0.07, -0.20)
HELD_U, HELD_F = (0.95, -0.15, 0.05), (0.98, 0.05, -0.13)
REL_U, REL_F = (0.90, -0.32, 0.10), (0.96, 0.18, -0.12)


def _punch_keys(side):
    """Poses-chave de um soco do lado side ('R' direita, 'L' esquerda). Para a esquerda os giros trocam de sinal."""
    k = 1.0 if side == "R" else -1.0          # + = ombro direito para a frente
    o = "L" if side == "R" else "R"
    sz = 1.0 if side == "R" else -1.0         # para fora do lado do soco (z do personagem)
    rest = stand_fist()
    # antecipacao: o ombro do soco vai para tras, o punho recua ao lado do peito, o outro punho sobe para perto do peito
    wind = edit(rest, hip=[-0.018, -0.012, 0.0], hip_rot=[-5.0 * k, 1.0, 0.0], spine=[-12.0 * k, 1.0, 0.0], head=[2.0 * k, -3.0, 0.0],
                footL=_P_UP)
    wind["hand" + side] = arm(*WIND_ARM, fist=PUNCH, shrug=0.0, free=True)
    wind["hand" + o] = arm(*GUARD_ARM, fist=GUARD, shrug=0.0, free=True)
    # acerto: quadril e ombros giram para o soco, peso para a frente (o pe esquerdo pousa), braco quase estendido
    hit = edit(rest, hip=[0.060, -0.018, 0.0], hip_rot=[7.0 * k, 3.0, 0.0], spine=[15.0 * k, 4.0, 0.0], head=[-1.0 * k, -3.5, 0.0],
               footL=_P_LAND, footR={"lift": 7.0 if side == "R" else 3.0, "yaw": -6.0 if side == "R" else -2.0})
    hit = aim(hit, side, HIT_U, HIT_F, sz, fist=PUNCH, shrug=0.25, free=True)
    hit["hand" + o] = arm(*GUARD_PULL, fist=GUARD, shrug=0.0, free=True)
    # passa um nada da pose e assenta; segura; relaxa um pouco
    over = mix(rest, hit, 1.08)
    over = aim(edit(over, footL=_P_DOWN), side, HIT_U, HIT_F, sz, fist=PUNCH, shrug=0.28, free=True)
    over["hand" + o] = arm(*GUARD_PULL, fist=GUARD, shrug=0.0, free=True)
    held = edit(hit, hip=[0.064, -0.020, 0.0], spine=[16.0 * k, 4.5, 0.0], footL=_P_DOWN)
    held = aim(held, side, HELD_U, HELD_F, sz, fist=PUNCH, shrug=0.22, free=True)
    rel = edit(held, hip=[0.055, -0.017, 0.0], spine=[13.0 * k, 4.0, 0.0])
    rel = aim(rel, side, REL_U, REL_F, sz, fist=PUNCH, shrug=0.15, free=True)
    rel["hand" + o] = arm(*GUARD_ARM, fist=GUARD, shrug=0.0, free=True)
    # volta: o punho desce por fora, o pe volta pelo ar
    back = edit(mix(rel, rest, 0.6), footL=_P_BACK, footR={"lift": 2.0, "yaw": -2.0})
    back["hand" + side] = arm(*BACK_ARM, fist=1.0, shrug=0.0, free=True)
    return [(0.0, rest, "s"), (0.13, wind, "out"), (0.256, hit, "in"), (0.29, over, "out"), (0.36, held, "s"),
            (0.50, rel, "s"), (0.65, back, "in"), (0.80, rest, "out")]


LAG_R = {"armL": 0.04, "head": 0.03}       # soco de direita: o braco que recolhe chega um nada depois
LAG_L = {"armR": 0.04, "head": 0.03}

CLIPS = {
    "IdleFist": dict(length=mv.CLIPS["Idle"]["length"], pose=idle_fist, loop=True),
    "WalkFist": dict(length=mv.CLIPS["Walk"]["length"], pose=walk_fist, loop=True, gait=True, rig=True),
    "RunFist": dict(length=mv.CLIPS["Run"]["length"], pose=run_fist, loop=True, gait=True),
    "AttackFist": dict(length=0.8, pose=clip_keys(_punch_keys("R"), LAG_R, "AttackFist")),
    "AttackFist2": dict(length=0.8, pose=clip_keys(_punch_keys("L"), LAG_L, "AttackFist2")),
}
for _n, _b in (("IdleFist", "Idle"), ("WalkFist", "Walk"), ("RunFist", "Run"), ("AttackFist", "Attack"), ("AttackFist2", "Attack2")):
    assert abs(CLIPS[_n]["length"] - mv.CLIPS[_b]["length"]) < 1e-9, _n
