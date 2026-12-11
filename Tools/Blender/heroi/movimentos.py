# -*- coding: utf-8 -*-
"""Os movimentos dos herois, escritos pose a pose (rodada 168). Nada aqui vem de captura de movimento nem de arquivo
do jogo original: sao poses-chave nossas, resolvidas por cinematica inversa (rig.py) para o esqueleto que receber.

Conjunto BASE (igual para todas as classes): Idle, Walk, Run, Hit, Death.
Golpes do Dark Knight: Attack, Attack2 e um clipe por habilidade (2026-12-08): SkillDown, SkillRage, SkillThrust,
SkillDeathStab, SkillImpale, SkillUp, SkillCyclone, SkillSpin, SkillSlash, Buff, SkillDefense (todos de uma mao, que
e o que o jogo de hoje mostra), mais as variantes SkillSlash2H (espadao) e SkillImpale2H (haste), que so entram
quando as posturas (#179) ligarem no cliente.

Referencia de jeito de corpo: o MU classico (videos do Diretor, so para olhar): em pe, ereto e simples; arma apontando
para o chao; golpe que sobe atras do ombro, corta e SEGURA a pose final; corrida inclinada.
BRACO DE GENTE (pedido do Diretor em 06/12): em pe o braco fica solto perto do corpo (abertura pequena, so o que a
armadura pede), cotovelo para tras e um pouco dobrado para a frente; andando e correndo ele balanca para a frente e
para tras junto ao corpo, em oposicao a perna; a mao da arma balanca menos, pelo mesmo caminho. Nada de braco aberto,
atras das costas, ombro rodado ou cotovelo travado. Os bracos soltos sao descritos por ANGULOS (arm()), nao por posicao
de mao, para os limites ficarem a vista; bracos.py confere todo quadro de todo clipe depois de gravado.
Nos golpes o braco da arma tambem e escrito pelo que o braco faz (armR ou arm()), e a lamina pedida e sempre uma que
a mao alcanca: ela sai do punho pelo lado do polegar, entre 24 e 72 graus do antebraco, nunca em linha reta com ele.
Cada subida de golpe passa por uma pose de passagem (_lift) e cada volta por outra (_ret), para o antebraco torcer
num sentido so e a manopla da armadura nao raspar no saiote.
As duracoes e os nomes dos clipes sao contrato com o cliente (AnimationRules, Game.cs): nao mudar sem conferir la.
  - o dano aparece a 32% do golpe (ImpactFraction): a lamina passa pelo alvo nesse instante;
  - andar pode cortar o golpe depois de 55% (ActionCutPoint): ate ali o corpo ainda esta "no golpe";
  - para o hero_knight.glb o jogo toca Walk a (velocidade real/2,2) e Run a (velocidade real/4,5) (Game.Players.cs,
    ClipSpeedsOf: 2,2 e 4,5 m/s sao as velocidades do servidor, MovementRules.TownWalkSpeed/RunSpeed): o pe de apoio
    anda para tras exatamente a 2,2 m/s e 4,5 m/s (no tamanho do jogo, 1,8 m), entao o clipe toca a 1,0x e nao desliza.
    Os outros herois ainda contam com 1,75/3,5 no cliente: antes de gravar esta base neles, o cliente tem de passar a
    usar 2,2/4,5 para eles tambem.
  - cadencia: Walk 0,733 s (164 passos/min; era 0,833 s ate 2026-12-09), Run 0,70 s (171 passos/min, com voo).
    O jogo entra no andar numa fase medida do clipe (Game.Players.cs, StartPhasesOf): se a passada mudar, medir de novo.
"""
import copy
import math

import numpy as np

from rig import ypr, rot, swing, unit, blade_reach

FPS = 30
SCALE = 1.8                       # altura do heroi no jogo (o modelo tem 1 m)
WALK_CLIP_SPEED, RUN_CLIP_SPEED = 2.2, 4.5       # MovementRules.TownWalkSpeed / RunSpeed (m/s, tamanho do jogo): Game.Players.cs, ClipSpeedsOf


# ---------------------------------------------------------------------------------------------- bracos por angulo
ARM_SPLIT = (0.53, 0.47)          # braco e antebraco, em fracao do comprimento do braco inteiro (media dos herois)


def _arm_dirs(sw, out, flex, rotn):
    """Braco (u), antebraco (f) e eixo do cotovelo (h) no espaco do peito, convencao do braco direito (z = para fora)."""
    o, w = math.radians(out), math.radians(sw)
    u = np.array([math.sin(w) * math.cos(o), -math.cos(w) * math.cos(o), math.sin(o)])
    n = swing(np.array([0.0, -1.0, 0.0]), u) @ np.array([0.0, 0.0, 1.0])       # eixo do cotovelo de um braco solto
    r = math.radians(-rotn)
    h = n * math.cos(r) + np.cross(u, n) * math.sin(r)
    fl = math.radians(flex)
    f = u * math.cos(fl) + np.cross(h, u) * math.sin(fl)
    return u, f, h


def arm(sw, out, flex, rotn=12.0, **extra):
    """Braco descrito como braco de gente, no espaco do peito (graus):
      sw    balanco: + para a frente, - para tras das costas          out   abertura lateral (0 = colado no tronco)
      flex  flexao do cotovelo (0 = esticado; sempre para a frente)    rotn  rotacao do ombro (0 = cotovelo para tras;
                                                                             + = para dentro, cotovelo vai para fora)
    Devolve {"pos", "pole"} para a cinematica inversa (mais o que vier em extra: fist, shrug, back_max...)."""
    u, f, _ = _arm_dirs(sw, out, flex, rotn)
    hand = ARM_SPLIT[0] * u + ARM_SPLIT[1] * f
    el = ARM_SPLIT[0] * u
    pole = el - hand * float(np.dot(el, hand) / np.dot(hand, hand))
    # auto = 0: o cotovelo fica exatamente onde os angulos mandam (a cinematica inversa nao o gira para ajeitar a arma)
    out_ = {"pos": [float(x) for x in hand], "pole": [float(x) for x in unit(pole)], "auto": 0.0,
            "uf": [float(x) for x in u] + [float(x) for x in f]}
    out_.update(extra)
    return out_


# ---- braco da arma nos golpes. A lamina sai do punho pelo lado do polegar, a GRIP_BETA graus do rumo da mao
# (pegada.py): com o punho (ate 24 graus) e o antebraco (ate 85 graus de torcao) dentro do que gente faz, ela so
# aponta para um lado do antebraco, entre 24 e 72 graus dele. Por isso o braco da arma e escrito pelo que o braco faz:
#   armR=(u, f)  para onde aponta o braco (ombro->cotovelo) e o antebraco (cotovelo->punho), no espaco do peito
#                (frente, cima, direita); o cotovelo dobra de u para f
#   blade / blade_w  para onde se QUER a lamina (peito / personagem). finalize() troca pela direcao mais perto que a
#                mao alcanca e guarda quanto cedeu (python movimentos.py mostra a tabela).
GRIP_BETA = 48.0
YIELDS = {}        # {clipe: [(tempo, graus cedidos, torcao do antebraco, dobra do punho, flexao do cotovelo)]}


def arm_uf(u, f, **extra):
    """Mao e cotovelo a partir das direcoes do braco e do antebraco (peito, convencao do braco direito)."""
    u, f = unit(np.asarray(u, float)), unit(np.asarray(f, float))
    hand = ARM_SPLIT[0] * u + ARM_SPLIT[1] * f
    el = ARM_SPLIT[0] * u
    pole = el - hand * float(np.dot(el, hand) / np.dot(hand, hand))
    out_ = {"pos": [float(x) for x in hand], "pole": [float(x) for x in unit(pole)], "auto": 0.0,
            "uf": [float(x) for x in u] + [float(x) for x in f]}
    out_.update(extra)
    return out_


def thumb_blade(hand, psi, g=GRIP_BETA):
    """Para onde a lamina aponta (peito) com o braco dado (arm/arm_uf) e o antebraco torcido psi graus a partir do
    polegar neutro, o punho reto (g = GRIP_BETA). Serve para escrever a lamina de um golpe sem pedir torcao demais."""
    u, f = unit(np.array(hand["uf"][:3])), unit(np.array(hand["uf"][3:]))
    n0 = unit(np.cross(unit(np.cross(u, f)), f))
    th = math.radians(-psi)
    e = math.cos(th) * n0 + math.sin(th) * np.cross(f, n0)
    gr = math.radians(g)
    return [float(x) for x in unit(math.cos(gr) * f + math.sin(gr) * e)]


def finalize(P, log=None, t=0.0):
    """A lamina pedida vira a lamina que a mao alcanca nessa pose (so nas poses com braco escrito por armR/arm)."""
    H = P["handR"]
    if "uf" not in H or "blade" not in P:
        return P
    u, f = unit(np.array(H["uf"][:3])), unit(np.array(H["uf"][3:]))
    used, err, bend, psi = blade_reach(f, unit(np.cross(u, f)), unit(np.asarray(P["blade"], float)), 1.0, GRIP_BETA)
    P = copy.deepcopy(P)
    P["blade"] = [float(x) for x in used]
    P.pop("blade_w", None)
    if log is not None:
        log.append((t, err, psi, bend, math.degrees(math.acos(min(max(float(np.dot(u, f)), -1.0), 1.0)))))
    return P


def blade_down(fwd, out=0.06):
    """Lamina apontada para o chao, fwd graus a frente da vertical do peito (0 = reta para baixo), um pouco para fora."""
    b = math.radians(fwd)
    return [math.sin(b), -math.cos(b), out]


# Em pe (balanco, abertura, flexao, rotacao). A abertura e a menor que deixa a manopla e o antebraco livres do saiote
# da armadura do degrau 1 (conferido por bracos.py, "folga").
ARM_L = (-5.0, 18.5, 20.0, 10.0)
ARM_R = (-7.0, 19.5, 14.0, 6.0)
BLADE_REST = 33.0


# ---------------------------------------------------------------------------------------------- pose de base
def stand():
    """Em pe, parado: a pose de onde todo clipe sai e para onde volta."""
    return {
        "facing": 0.0,
        "hip": [0.0, -0.006, 0.0], "hip_rot": [0.0, 1.0, 0.0],
        "spine": [0.0, 1.0, 0.0],
        "head": [0.0, -3.0, 0.0], "head_chest": 0.0,
        "footL": {"pos": [0.0, 0.0, 0.0], "yaw": 0.0, "lift": 0.0, "strike": 0.0, "pitch": 0.0, "knee_out": 4.0, "toe_flat": 1.0},
        "footR": {"pos": [0.0, 0.0, 0.0], "yaw": 0.0, "lift": 0.0, "strike": 0.0, "pitch": 0.0, "knee_out": 4.0, "toe_flat": 1.0},
        # bracos soltos perto do corpo: cotovelo para tras, um pouco dobrado para a frente
        "handL": arm(*ARM_L, fist=0.25, shrug=0.0),
        "handR": arm(*ARM_R, shrug=0.0),
        "blade": blade_down(BLADE_REST),         # arma para o chao, a frente do pe, ao lado da perna
    }


# ---------------------------------------------------------------------------------------------- mistura de poses
def _slerp(a, b, t):
    a, b = np.asarray(a, float), np.asarray(b, float)
    la, lb = np.linalg.norm(a), np.linalg.norm(b)
    if la < 1e-9 or lb < 1e-9:
        return a + (b - a) * t
    ua, ub = a / la, b / lb
    d = float(np.clip(np.dot(ua, ub), -1, 1))
    om = math.acos(d)
    if om < 1e-4:
        u = ua + (ub - ua) * t
    elif om > math.pi - 1e-3:               # opostos: passa por baixo/por fora de forma previsivel
        mid = np.cross(ua, [0.0, 0.0, 1.0])
        if np.linalg.norm(mid) < 1e-6:
            mid = np.cross(ua, [1.0, 0.0, 0.0])
        mid = mid / np.linalg.norm(mid)
        return _slerp(a, mid * 0.5 * (la + lb), min(t * 2, 1.0)) if t < 0.5 else _slerp(mid * 0.5 * (la + lb), b, t * 2 - 1)
    else:
        u = (math.sin((1 - t) * om) * ua + math.sin(t * om) * ub) / math.sin(om)
    return u * (la + (lb - la) * t)


SPHERICAL = {("handL", "pos"), ("handR", "pos"), ("handL", "pole"), ("handR", "pole"), ("blade",), ("bladeL",)}


def mix(A, B, t, path=()):
    """Pose entre A e B (t de 0 a 1). Maos, cotovelos e lamina giram em arco; o resto vai em linha."""
    if isinstance(A, dict):
        out = {}
        for k in A:
            out[k] = mix(A[k], B[k], t, path + (k,)) if k in B else copy.deepcopy(A[k])
        for k in B:
            if k not in A:
                out[k] = copy.deepcopy(B[k])
        return out
    if isinstance(A, (list, tuple, np.ndarray)):
        if path in SPHERICAL:
            return list(_slerp(A, B, t))
        return [a + (b - a) * t for a, b in zip(A, B)]
    if isinstance(A, str) or isinstance(B, str):
        return A if t < 0.5 else B
    return A + (B - A) * t


def _chest(P):
    return ypr(P["hip_rot"]) @ ypr(P["spine"])


def edit(base, **changes):
    """Copia da pose com campos trocados: edit(p, hip=[..], handR={'pos': [...]}) (dicionarios sao fundidos).
    A lamina e as maos podem ser dadas no espaco do PERSONAGEM (frente, cima, direita dele), que e mais facil de
    imaginar num golpe: blade_w=[...] e handR={'pos_w': [...]}. Elas sao convertidas para o espaco do peito com o
    quadril e a coluna da propria pose, e a intencao fica guardada: se a coluna mudar num edit seguinte, a mira se mantem."""
    P = copy.deepcopy(base)
    changes = dict(changes)
    arm_b = changes.pop("armB", None)
    arm_bw = changes.pop("armBw", None)            # o mesmo, com o antebraco no espaco do PERSONAGEM
    for side, hand in (("armR", "handR"), ("armL", "handL")):      # braco dado por direcoes (braco, antebraco)
        if side in changes:
            u, f = changes.pop(side)
            keep = {k: v for k, v in P[hand].items() if k not in ("pos", "pos_w", "pole", "auto", "uf")}
            keep.update(changes.pop(hand, {}))
            P[hand] = arm_uf(u, f, **keep)
    for k, v in changes.items():
        if isinstance(v, dict) and isinstance(P.get(k), dict):
            if "pos" in v:
                P[k].pop("pos_w", None)
            P[k].update(copy.deepcopy(v))
            if ("pos" in v or "pos_w" in v) and "uf" not in v:
                P[k].pop("uf", None)
                if k == "handR" and "auto" not in v:
                    P[k]["auto"] = 1.0      # mao da arma posta a mao: o cotovelo pode se ajeitar a lamina
        else:
            if k == "blade":
                P.pop("blade_w", None)
            if k == "bladeL":
                P.pop("bladeL_w", None)
            P[k] = copy.deepcopy(v)
    C = _chest(P).T
    if "blade_w" in P:
        P["blade"] = [float(x) for x in C @ np.asarray(P["blade_w"], float)]
    if "bladeL_w" in P:                  # lamina esquerda no espaco do personagem (o peito guarda a esquerda espelhada)
        c = C @ np.asarray(P["bladeL_w"], float)
        P["bladeL"] = [float(c[0]), float(c[1]), float(-c[2])]
    for hand, sg in (("handL", -1.0), ("handR", 1.0)):
        if "pos_w" in P[hand]:
            c = C @ np.asarray(P[hand]["pos_w"], float)
            P[hand]["pos"] = [float(c[0]), float(c[1]), float(c[2] * sg)]
    if arm_bw is not None:
        arm_b = (tuple(float(x) for x in C @ unit(np.asarray(arm_bw[0], float))),) + tuple(arm_bw[1:])
    if arm_b is not None:
        # armB=(antebraco, flexao do cotovelo[, torcao]) (2026-12-08, rodada 2): o braco de cima e posto de modo que a
        # lamina pedida fique do lado do polegar com o antebraco SEM torcer (o polegar neutro aponta para onde o
        # cotovelo dobra). Antes, golpes escritos por (braco, antebraco) livres pediam a torcao no limite (+-85).
        f, fl = unit(np.asarray(arm_b[0], float)), math.radians(arm_b[1])
        b = unit(np.asarray(P["blade"], float))
        n = unit(b - float(np.dot(b, f)) * f)
        if len(arm_b) > 2:                       # torcao pedida (graus, + = como a do descanso): gira n em volta de f
            r = math.radians(float(arm_b[2]))
            n = n * math.cos(r) + np.cross(f, n) * math.sin(r)
        u = f * math.cos(fl) - n * math.sin(fl)
        keep = {k: v for k, v in P["handR"].items() if k not in ("pos", "pos_w", "pole", "auto", "uf")}
        P["handR"] = arm_uf(u, f, **keep)
    return P


def ease(t, kind="s"):
    t = min(max(t, 0.0), 1.0)
    if kind == "lin":
        return t
    if kind == "in":                 # comeca devagar
        return t * t
    if kind == "out":                # chega devagar
        return 1 - (1 - t) * (1 - t)
    if kind == "in3":
        return t ** 3
    if kind == "out3":
        return 1 - (1 - t) ** 3
    return t * t * (3 - 2 * t)       # "s": sai e chega devagar


CHANNELS = {"body": ("facing", "hip", "hip_rot", "footL", "footR"), "spine": ("spine",), "head": ("head", "head_chest"),
            "armR": ("handR", "blade"), "armL": ("handL", "bladeL")}


def keyed(keys, t, lag=None):
    """keys: [(tempo, pose, tipo de chegada)], em ordem. lag: {canal: atraso em segundos} (acao sobreposta: o tronco
    puxa, o braco e a cabeca chegam um pouco depois)."""
    def at(tt):
        if tt <= keys[0][0]:
            return keys[0][1]
        for (t0, p0, _), (t1, p1, kind) in zip(keys[:-1], keys[1:]):
            if tt <= t1:
                return mix(p0, p1, ease((tt - t0) / max(t1 - t0, 1e-9), kind))
        return keys[-1][1]
    if not lag:
        return at(t)
    base = at(t)
    out = copy.deepcopy(base)
    end = keys[-1][0]
    for ch, dt in lag.items():
        # o atraso some no comeco e no fim do clipe, para a primeira e a ultima pose serem exatas
        w = min(1.0, t / 0.12, (end - t) / 0.12) if end > 0.24 else 0.0
        late = at(max(keys[0][0], t - dt * max(w, 0.0)))
        for f in CHANNELS[ch]:
            if f in late:
                out[f] = copy.deepcopy(late[f])
    return out


def frames(length):
    n = int(round(length * FPS))
    return [k / FPS for k in range(n + 1)]


# ---------------------------------------------------------------------------------------------- parado
def _hold(x, k=2.2):
    """Seno que demora nos extremos (olha, fica, volta): tanh(k sen) normalizado."""
    return math.tanh(k * x) / math.tanh(k)


WR = 7.0


def idle(t, length=6.0):
    """A pose em pe (stand) com vida por cima, grande o bastante para se ver da camera do jogo (cerca de 0,64 px/cm):
    respira (3 vezes em 6 s: os ombros sobem ~1,5 cm, o peito abre), troca o peso de um pe para o outro (o quadril
    vai ~3,5 cm para cada lado e a bacia tomba para o lado da perna solta; os pes nao saem do lugar e o joelho nao
    dobra mais que no descanso), olha para um lado e para o outro uma vez por ciclo, a ponta da espada balanca e a mao
    livre abre e fecha um pouco. Tudo em senos de periodo inteiro: emenda sem tranco."""
    P = stand()
    w = 2 * math.pi * t / length
    br = math.sin(3 * w)                      # respiracao: 3 ciclos em 6 s
    br2 = math.sin(3 * w - 0.9)               # os ombros e os bracos chegam um pouco depois
    inh = 0.5 + 0.5 * br2                     # 0 = expirado, 1 = cheio
    sw = _hold(math.sin(w), 1.6)              # peso de uma perna para a outra (- = na perna esquerda), demora em cada lado
    sw2 = _hold(math.sin(w - 0.7), 1.6)       # o tronco e os bracos acompanham depois
    look = _hold(math.sin(w + 2.2), 2.4)      # olha para um lado e para o outro, uma vez por ciclo
    wob = math.sin(2 * w + 1.1)               # a espada balanca no punho (2 vezes por ciclo)
    P["hip"] = [0.004 * sw2, -0.004 - 0.0015 * abs(sw) - 0.002 * (1 - br), 0.038 * sw]
    P["hip_rot"] = [-2.0 * sw2, 1.0 + 0.5 * br, -2.0 * sw]                 # a bacia cai do lado da perna solta
    P["spine"] = [2.0 * sw2 + 1.2 * look, 1.0 - 1.4 * br, 1.6 * sw2]     # o peito volta a ficar de nivel
    P["head"] = [10.0 * look, -3.0 + 0.8 * br2 + 1.0 * abs(look), -1.5 * sw2 + 1.5 * look]
    l, r = ARM_L, ARM_R                       # os bracos seguem a respiracao e o peso (balancam um nada)
    up = 1.0 + 6.0 * inh                      # a clavicula sobe ate 7 graus: o ombro sobe ~1,6 cm
    P["handL"] = arm(l[0] + 0.8 * br2 + 1.5 * sw2 + 2.5 * max(0.0, -sw), l[1] + 0.5 * inh + 0.9 * max(0.0, -sw), l[2] + 1.5 * br2 + 3.0 * (0.5 + 0.5 * wob), l[3],
                     fist=0.22 + 0.25 * (0.5 + 0.5 * math.sin(2 * w + 2.4)), shrug=0.0, clav_up=up,
                     wrist=(0.0, WR * (0.5 + 0.5 * math.sin(2 * w + 2.0)), 3.0 * math.sin(w)))
    P["handR"] = arm(r[0] + 0.6 * br2 - 1.5 * sw2 + 2.0 * max(0.0, sw), r[1] - 0.4 * inh + 0.3 * max(0.0, sw), r[2] + 1.2 * br2 + 2.0 * wob, r[3], shrug=0.0, clav_up=up)
    P["blade"] = blade_down(BLADE_REST + 1.0 * sw2 + 2.6 * wob, 0.06 + 0.035 * math.sin(2 * w + 2.6))
    return P


# ---------------------------------------------------------------------------------------------- andar e correr
def _hermite(x0, x1, m0, m1, u):
    u2, u3 = u * u, u * u * u
    return (2 * u3 - 3 * u2 + 1) * x0 + (u3 - 2 * u2 + u) * m0 + (-2 * u3 + 3 * u2) * x1 + (u3 - u2) * m1


def _smooth(x):
    x = min(max(x, 0.0), 1.0)
    return x * x * (3 - 2 * x)


def _foot_cycle(q, S, beta, x_off, g):
    """Um pe ao longo do ciclo (q de 0 a 1, 0 = toca o chao). S: passada (2 passos), em comprimentos de perna.
    No apoio o pe vai para tras em linha e velocidade constante: e isso que impede o deslize."""
    x_land, x_leave = x_off + beta * S / 2, x_off - beta * S / 2
    F = {"yaw": g.get("yaw", 0.0), "knee_out": g.get("knee_out", 3.0), "pitch": 0.0, "toe_flat": 1.0}
    if q < beta:
        s = q / beta
        F["pos"] = [x_land - s * beta * S, 0.0, g.get("z", 0.0)]
        F["strike"] = g["strike"] * (1 - _smooth(s / g["strike_end"]))
        F["lift"] = g["lift"] * _smooth((s - g["lift_start"]) / (1 - g["lift_start"])) ** g.get("lift_pow", 1.0)
    else:
        u = (q - beta) / (1 - beta)
        m = -S * (1 - beta)                                  # mesma velocidade do chao ao sair e ao chegar
        x = _hermite(x_leave, x_land, m, m, u)
        up = math.sin(math.pi * min(u / g["peak"], 1.0) / 2) if u < g["peak"] else math.cos(math.pi * (u - g["peak"]) / (1 - g["peak"]) / 2)
        y = g["clear"] * up ** 1.5 if u < g["peak"] else g["clear"] * up ** 2
        F["pos"] = [x, y, g.get("z", 0.0) + g.get("swing_z", 0.0) * math.sin(math.pi * u)]
        F["lift"] = g["lift"] * (1 + g.get("kick", 0.0) * math.sin(math.pi * min(u / 0.5, 1.0))) * (1 - _smooth(u / g["lift_end"]))
        F["strike"] = g["strike"] * _smooth((u - g["strike_from"]) / (1 - g["strike_from"]))
        F["toe_flat"] = 1 - _smooth(u / 0.15)
    return F


# Pes por baixo do quadril: z puxa cada tornozelo para dentro (em comprimentos de perna) a partir do descanso, que
# no Dark Knight tem os tornozelos a 42 cm um do outro (pernas em A). z = -0,170 deixa 12 a 15 cm entre as linhas dos
# tornozelos andando; -0,190, 8 a 12 cm correndo (gente anda com uns 10 cm entre as linhas dos pes).
# Run 21 quadros (0,70 s = 171 passos/min, com voo: cada pe fica no chao 30% do ciclo).
# Walk (refeito em 2026-12-09; antes 25 quadros, 0,833 s, com o joelho travando reto quando o pe saia do chao): 22
# quadros (0,733 s = 164 passos/min; par, para a perna direita ser a esquerda meio ciclo depois nas chaves). Com a
# velocidade de 2,2 m/s fixa, a passada de 0,833 s (92 cm por passo) era longa demais para esta perna (84,6 cm do
# quadril ao tornozelo, tornozelo a 13,7 cm do chao): o pe de tras so era alcancado com a perna travada esticada. Com
# 0,733 s o passo fica em 81 cm.
#   beta    fracao do ciclo com o pe no chao (o pe sai a 55%)
#   x_off   centro do apoio (comprimentos de perna a partir do descanso): +0,02 = o pe toca um pouco mais a frente e
#           sai menos atras (com -0,07, como era, o calcanhar teria de subir mais de 80 graus)
#   drive   ate onde o joelho de apoio comanda a altura do quadril (_walk_hip_y)
#   heel    subida minima do calcanhar (graus, potencia, desde onde) no fim do apoio (_walk_heel)
#   pelvis_yaw  giro da bacia com a perna (graus), o mesmo de antes
#   foot    os mesmos campos de _foot_cycle; na caminhada so valem os do rumo do pe (x, z, yaw, knee_out, strike,
#           strike_end, strike_from, swing_z, lift_end): a altura do pe e o calcanhar sao resolvidos em walk()
WALK = dict(length=22 / FPS, beta=0.55, x_off=0.02, drive=0.45, lift_max=80.0, pelvis_yaw=8.0, heel=(18.0, 1.8, 0.34),
            foot=dict(strike=18.0, strike_end=0.16, lift=0.0, lift_start=0.50, lift_pow=1.3, lift_end=0.45, clear=0.055, peak=0.42,
                      strike_from=0.62, yaw=2.0, knee_out=1.0, z=-0.170, swing_z=0.012))
# dobra do joelho (graus) ao longo do ciclo de uma perna, como gente anda: toca quase reto, dobra ao receber o peso
# (a 13-14%), estica um pouco no meio do apoio (a 36%; abaixo de 12 a perna fica no limite de alcance), dobra antes de
# o pe sair (a 55%, quando o pe sai) e bem mais no balanco (a 70%), esticando de novo para tocar
# Soltura da caminhada (2026-12-10: o Diretor achou a "A" dura, "os joelhos quase nao flexionam"). A escolhida vai em
# WALK_SOLTURA; cada uma da a curva do joelho e quanto o cotovelo dobra a mais (graus somados ao meio e a amplitude do
# cotovelo do braco livre; o braco da arma e os da dupla levam metade). Os bracos ja estavam em fase com a perna oposta
# (pico a frente 5% do ciclo depois de o pe oposto tocar) e com a amplitude da passada, que nao muda: so o cotovelo solta.
#   A  2026-12-09: toca 8, recebe o peso 17, meio do apoio 12, sai 33, balanco 60
#   B  um pouco mais: 10, 22, 17, 38, 64; cotovelo +3/+1
#   C  bem mais: 12, 28, 22, 42, 68; cotovelo +6/+3
#   D  "de jogo", para ler de cima: o apoio da C e o balanco exagerado (o joelho sobe 84 graus, o pe sobe ~25 cm, o
#      calcanhar sobe antes atras e o pe sai a 43 graus, um nada antes: 52% em vez de 55%, porque com o quadril onde
#      esta o pe nao sai com mais dobra sem ficar em pe na ponta, a 80 graus); carga mais rapida ao tocar (o quadril
#      nao sobe logo depois do toque, que era o que segurava a dobra da saida); quadril balancando mais de lado
#      (sway, metros de modelo; antes 0,014) e caindo mais do lado da perna no ar (list, graus; antes 3); braco
#      livre com o cotovelo da C e um nada mais de balanco; dupla com o cotovelo da B (o antebraco ja torce perto
#      do limite)
#   Em cada uma: knee (curva do joelho), elbow (cotovelo: meio e amplitude a mais), elbow_dual (o mesmo na dupla; sem
#   ele, metade de elbow), swing (graus a mais na amplitude do balanco do braco livre e do braco da arma) e walk (o
#   que muda em WALK).
WALK_SOLTURAS = {
    "A": dict(knee=[(0.0, 8.0), (0.13, 17.0), (0.36, 12.0), (0.55, 33.0), (0.70, 60.0), (0.85, 32.0)], elbow=(0.0, 0.0)),
    "B": dict(knee=[(0.0, 10.0), (0.13, 22.0), (0.36, 17.0), (0.55, 38.0), (0.70, 64.0), (0.85, 36.0)], elbow=(3.0, 1.0)),
    "C": dict(knee=[(0.0, 12.0), (0.14, 28.0), (0.36, 22.0), (0.55, 42.0), (0.70, 68.0), (0.85, 40.0)], elbow=(6.0, 3.0)),
    "D": dict(knee=[(0.0, 13.0), (0.06, 22.0), (0.14, 29.0), (0.35, 22.0), (0.52, 43.0), (0.665, 84.0), (0.85, 43.0)],
              elbow=(6.0, 3.0), elbow_dual=(1.5, 0.5), swing=(2.0, 1.0),
              walk=dict(beta=0.52, drive=0.43, heel=(28.0, 1.3, 0.28), sway=0.022, list=4.5)),
}
WALK_SOLTURA = "C"
WALK_KNEE = list(WALK_SOLTURAS[WALK_SOLTURA]["knee"])
WALK.update(WALK_SOLTURAS[WALK_SOLTURA].get("walk", {}))
RUN = dict(length=21 / FPS, beta=0.30, x_off=-0.24,
           foot=dict(strike=6.0, strike_end=0.18, lift=62.0, lift_start=0.40, lift_pow=1.2, lift_end=0.70, kick=0.45, clear=0.40, peak=0.40,
                     strike_from=0.75, yaw=1.0, knee_out=1.0, z=-0.190, swing_z=0.015))


# (meio, amplitude) do balanco e da flexao. Braco livre de ~17 atras a ~21 na frente; a mao da arma balanca bem mais
# que antes (de ~13 atras a ~9 na frente), pelo mesmo caminho junto ao corpo, e a lamina continua para o chao.
WALK_ARMS = dict(sw=(3.0, 19.0), out=(18.5, 3.4), flex=(24.0, 9.0), rot=10.0,
                 sw_r=(-3.0, 11.0), out_r=(20.2, 1.7), flex_r=(21.0, 12.0), rot_r=6.0, blade=(38.0, 9.0))


def _elbow_looser(flex, k, key="elbow"):
    """(meio, amplitude) do cotovelo com a soltura escolhida (k = 1 braco livre, 0,5 braco com arma)."""
    e = WALK_SOLTURAS[WALK_SOLTURA].get(key)
    if e is None:
        e, k = WALK_SOLTURAS[WALK_SOLTURA]["elbow"], 0.5
    return (flex[0] + k * e[0], flex[1] + k * e[1])


WALK_ARMS["flex"] = _elbow_looser(WALK_ARMS["flex"], 1.0)
WALK_ARMS["flex_r"] = _elbow_looser(WALK_ARMS["flex_r"], 0.5)
_swing = WALK_SOLTURAS[WALK_SOLTURA].get("swing", (0.0, 0.0))
WALK_ARMS["sw"] = (WALK_ARMS["sw"][0], WALK_ARMS["sw"][1] + _swing[0])
WALK_ARMS["sw_r"] = (WALK_ARMS["sw_r"][0], WALK_ARMS["sw_r"][1] + _swing[1])
# correndo: cotovelo bem dobrado, braco livre de 28 graus atras a 34 na frente; a mao da arma mais baixa e balancando
RUN_ARMS = dict(sw=(3.0, 31.0), out=(20.5, 5.4), flex=(84.0, 12.0), rot=8.0,
                sw_r=(-2.0, 17.0), out_r=(22.6, 2.4), flex_r=(32.0, 9.0), rot_r=8.0, blade=(54.0, 10.0))


def _stride(cfg, clip_speed, leg_len):
    return clip_speed / SCALE * cfg["length"] / leg_len


def _leg_phase(cfg, S=1.0):
    """Fase (radianos) do primeiro harmonico do vai-e-vem do pe esquerdo (x = A cos(w - fase)). O braco oposto vai junto
    com ela: assim o braco fica em fase com a perna oposta (na corrida ele estava 0,13 s atrasado)."""
    n = 120
    xs = [_foot_cycle(k / n, S, cfg["beta"], cfg["x_off"], cfg["foot"])["pos"][0] for k in range(n)]
    c = sum(x * math.cos(2 * math.pi * k / n) for k, x in enumerate(xs))
    s = sum(x * math.sin(2 * math.pi * k / n) for k, x in enumerate(xs))
    return math.atan2(s, c)


ARM_LAG = 0.025          # o braco chega ao extremo um nada depois da perna (s): braco solto, nao boneco
# Ombros na marcha: cada ombro sobe e desce no ritmo da passada, alternado (um sobe enquanto o outro desce), um quarto
# de ciclo ANTES do balanco do braco (o ombro rola: sobe, o braco vem atras). O movimento e dividido entre a clavicula
# (clav_up, graus; 1 grau sobe o ombro ~0,2 cm) e um tombo lateral do peito (graus, a parte alta do tronco inclina para
# o lado do ombro que desce; a cabeca fica no rumo). (meio da clavicula, amplitude da clavicula, tombo do peito).
# Correr: +-9 graus de clavicula (~3,6 cm) e +-4 de peito (~2,5 cm) = ~6 cm de sobe e desce por ombro; andar ~3 cm.
# O tombo do peito vale tambem para o espadao (as duas maos no cabo, a clavicula nao alterna).
CLAV_LEAD = 0.25         # fracao do ciclo que o ombro vai a frente do braco
WALK_CLAV = (2.5, 5.5, 1.5)
RUN_CLAV = (4.5, 10.0, 3.0)


def _clav_phase(w, T, ph):
    return math.cos(w - ph - 2 * math.pi * ARM_LAG / T + 2 * math.pi * CLAV_LEAD)


def _clav(w, T, ph, cfg):
    """clav_up (graus) da clavicula direita e da esquerda neste instante da marcha."""
    if not cfg[1]:
        return cfg[0], cfg[0]
    s = _clav_phase(w, T, ph)
    return cfg[0] + cfg[1] * s, cfg[0] - cfg[1] * s


def _gait_arms(P, w, T, ph, g, fist, shrug, back_max, clav=(0.0, 0.0, 0.0)):
    """Bracos em oposicao a perna: o esquerdo vai para tras quando o pe esquerdo vai para a frente."""
    a = math.cos(w - ph - 2 * math.pi * ARM_LAG / T)
    mid = 1.0 - a * a                              # a mao passando ao lado do quadril: abre um nada para a manopla nao raspar
    cR, cL = _clav(w, T, ph, clav)
    if len(clav) > 2 and clav[2]:                  # o peito tomba: sobe o ombro direito quando a clavicula direita sobe
        sp = list(P["spine"])
        sp[2] -= clav[2] * _clav_phase(w, T, ph)
        P["spine"] = sp
    P["handL"] = arm(g["sw"][0] - g["sw"][1] * a, g["out"][0] + g["out"][1] * mid, g["flex"][0] - g["flex"][1] * a, g["rot"], fist=fist, shrug=shrug, back_max=back_max, clav_up=cL)
    P["handR"] = arm(g["sw_r"][0] + g["sw_r"][1] * a, g["out_r"][0] + g["out_r"][1] * mid, g["flex_r"][0] + g["flex_r"][1] * a, g["rot_r"], shrug=shrug * 0.5, back_max=back_max, clav_up=cR)
    P["blade"] = blade_down(g["blade"][0] + g["blade"][1] * a)
    return a


def _walk_pose(t, leg_len):
    """A caminhada sem a altura do quadril e sem o calcanhar/altura do pe resolvidos (walk() completa)."""
    cfg = WALK
    T = cfg["length"]
    p = (t / T) % 1.0
    S = _stride(cfg, WALK_CLIP_SPEED, leg_len)
    w = 2 * math.pi * p
    ph = _leg_phase(cfg, S)
    P = stand()
    P["footL"] = _foot_cycle(p, S, cfg["beta"], cfg["x_off"], cfg["foot"])
    P["footR"] = _foot_cycle((p + 0.5) % 1.0, S, cfg["beta"], cfg["x_off"], cfg["foot"])
    for k in ("footL", "footR"):
        P[k]["pos"][1] = 0.0
        P[k]["lift"] = 0.0
    c2 = math.cos(2 * w - 0.35)
    lg = math.cos(w - ph)                          # + = pe esquerdo na frente
    # O quadril passa por cima do pe de apoio (de lado) e a bacia gira com a perna (+-8 graus: o lado da perna que vai
    # a frente vem junto); os ombros giram ao contrario (+-8 graus no mundo), entao o peito gira +-16 sobre a bacia.
    # O peito tomba contra a bacia (um ombro sobe quando o outro desce) e a cabeca balanca atrasada: nada de bloco.
    # A altura do quadril (P["hip"][1]) e resolvida em walk() pela dobra do joelho de apoio.
    P["hip"] = [0.006 * math.cos(2 * w + 0.6), 0.0, -cfg.get("sway", 0.014) * math.sin(w - 0.25)]
    P["hip_rot"] = [-cfg["pelvis_yaw"] * lg, 4.0 + 0.8 * c2, cfg.get("list", 3.0) * math.sin(w - 0.2)]
    P["spine"] = [16.0 * math.cos(w - ph - 0.15), 2.0 - 0.8 * math.cos(2 * w - 0.9), -3.5 * math.sin(w - 0.35)]
    P["head"] = [-1.5 * math.cos(w - ph - 0.4), -2.0 + 1.0 * math.cos(2 * w - 1.6), 1.2 * math.sin(w - 0.6)]
    _gait_arms(P, w, T, ph, WALK_ARMS, 0.3, 0.0, 20.0, WALK_CLAV)
    return P


def _periodic_curve(keys, q):
    """Curva periodica (periodo 1) por pontos (q, valor), cubica monotona entre eles (Fritsch-Carlson): passa pelos
    pontos, nao passa dos extremos e tem derivada continua."""
    q = q % 1.0
    n = len(keys)
    xs = [k[0] for k in keys] + [keys[0][0] + 1.0]
    ys = [k[1] for k in keys] + [keys[0][1]]
    d = [(ys[i + 1] - ys[i]) / (xs[i + 1] - xs[i]) for i in range(n)]
    m = []
    for i in range(n):
        a, b = d[i - 1], d[i]
        m.append(0.0 if a * b <= 0 else 2.0 / (1.0 / a + 1.0 / b))
    m.append(m[0])
    i = max(j for j in range(n) if xs[j] <= q)
    h = xs[i + 1] - xs[i]
    return _hermite(ys[i], ys[i + 1], m[i] * h, m[i + 1] * h, (q - xs[i]) / h)


def walk_knee(q):
    """Dobra do joelho pedida (graus) ao longo do ciclo de uma perna (q = 0: o calcanhar toca o chao)."""
    return _periodic_curve(WALK_KNEE, q)


def _walk_drive(t, side, rig):
    """Altura do quadril (comprimentos de perna, a partir do descanso) que deixa o joelho de apoio do lado side com a
    dobra pedida, o pe plano (ou so com a ponta erguida, no contato) onde a pose o pos."""
    P = _walk_pose(t, rig.leg_len)
    s = "Left" if side == "L" else "Right"
    q = (t / WALK["length"] + (0.0 if side == "L" else 0.5)) % 1.0
    hj = rig.hip_joint(P, s)
    F = P["foot" + side]
    F["lift"] = _walk_heel(q)
    ank = rig.foot(s, F)[0]
    d = rig.leg_reach(s, walk_knee(q))
    h2 = d * d - (hj[0] - ank[0]) ** 2 - (hj[2] - ank[2]) ** 2
    return (ank[1] + math.sqrt(max(h2, 0.0)) - hj[1]) / rig.leg_len


def _walk_hip_y(t, rig):
    """Altura do quadril. Do contato (q = 0) ate WALK["drive"] do ciclo, o joelho da perna de apoio manda (a dobra
    pedida em walk_knee, pe plano); dai ate o outro pe tocar, uma curva suave (hermite) liga as duas pontas, com a
    inclinacao de cada uma. Assim a perna que vai tocar o chao chega nele com a dobra pedida e o quadril nao da tranco."""
    T = WALK["length"]
    p = (t / T) % 1.0
    qa = p % 0.5
    side = "L" if p < 0.5 else "R"
    other = "R" if side == "L" else "L"
    qd = WALK["drive"]
    if qa <= qd:
        return _walk_drive(t, side, rig)
    e = 0.002 * T
    t0 = t - (qa - qd) * T
    t1 = t0 + (0.5 - qd) * T
    y0, y1 = _walk_drive(t0, side, rig), _walk_drive(t1, other, rig)
    m0 = (y0 - _walk_drive(t0 - e, side, rig)) / e
    m1 = (_walk_drive(t1 + e, other, rig) - y1) / e
    return _hermite(y0, y1, m0 * (t1 - t0), m1 * (t1 - t0), (t - t0) / (t1 - t0))


def _walk_lift(P, s, q, rig):
    """Calcanhar do pe de apoio no fim do apoio: o quanto ele sobe (girando na ponta do pe) para o joelho dobrar o
    que walk_knee pede. Se o pe plano ja deixa o joelho dobrado isso ou mais, o calcanhar fica no chao."""
    F = dict(P["foot" + s[0]])
    hj = rig.hip_joint(P, s)
    d = rig.leg_reach(s, walk_knee(q))

    def dist(lift):
        F["lift"] = lift
        return float(np.linalg.norm(rig.foot(s, F)[0] - hj))
    if dist(0.0) <= d:
        return 0.0
    lo, hi = 0.0, WALK["lift_max"]
    if dist(hi) > d:
        return hi
    for _ in range(40):
        mid = 0.5 * (lo + hi)
        if dist(mid) > d:
            lo = mid
        else:
            hi = mid
    return 0.5 * (lo + hi)


def _walk_heel(q):
    """Subida minima do calcanhar no fim do apoio (graus): comeca devagar em WALK["drive"] e chega a WALK["heel"][0]
    quando o pe sai, para o pe nao virar de uma vez na ultima hora (e o joelho comeca a dobrar junto)."""
    h0, power, q0 = WALK["heel"]
    x = (q - q0) / (WALK["beta"] - q0)
    return 0.0 if x <= 0 else h0 * min(x, 1.0) ** power


def _walk_lift_at(t, s, q, rig):
    """Subida do calcanhar do pe de apoio numa pose completa (quadril resolvido) do instante t."""
    P = _walk_pose(t, rig.leg_len)
    P["hip"][1] = _walk_hip_y(t, rig)
    return max(_walk_lift(P, s, q, rig), _walk_heel(q))


def walk(t, leg_len=0.47, rig=None):
    """Caminhada (refeita em 2026-12-09: o joelho travava reto ao tirar o pe do chao e parecia mancar).
    O joelho segue uma curva de gente (walk_knee: toca o chao quase reto, dobra um pouco ao receber o peso, quase
    estica no meio do apoio, dobra antes de o pe sair e bem mais no balanco) e o resto se ajusta a ela:
      - pe de apoio plano no chao andando para tras a velocidade do chao (nao desliza);
      - altura do quadril: a que da essa dobra ao joelho de apoio (_walk_hip_y);
      - fim do apoio: o calcanhar sobe girando na ponta do pe o quanto o joelho pede (_walk_lift);
      - balanco: o tornozelo vai para a frente como antes e a altura dele sai da dobra pedida do joelho.
    Precisa do Rig (as contas usam o comprimento e o lugar de cada osso da perna)."""
    if rig is None:
        raise ValueError("walk() precisa do rig (gerar.py e trocar_clipes.py passam)")
    cfg = WALK
    T = cfg["length"]
    p = (t / T) % 1.0
    L = rig.leg_len
    P = _walk_pose(t, L)
    P["hip"][1] = _walk_hip_y(t, rig)
    beta = cfg["beta"]
    for side, q in (("L", p), ("R", (p + 0.5) % 1.0)):
        s = "Left" if side == "L" else "Right"
        F = P["foot" + side]
        if q < beta:
            F["lift"] = _walk_heel(q) if q < cfg["drive"] else max(_walk_lift(P, s, q, rig), _walk_heel(q))
            continue
        # balanco: o calcanhar que saiu erguido volta a ficar plano; a altura sai do joelho
        u = (q - beta) / (1 - beta)
        t_off = t - (q - beta) * T
        F["lift"] = _walk_lift_at(t_off, s, beta - 1e-6, rig) * (1 - _smooth(u / cfg["foot"]["lift_end"]))
        hj = rig.hip_joint(P, s)
        F["pos"][1] = 0.0
        ank = rig.foot(s, F)[0]
        d = rig.leg_reach(s, walk_knee(q))
        h2 = d * d - (hj[0] - ank[0]) ** 2 - (hj[2] - ank[2]) ** 2
        y = hj[1] - math.sqrt(max(h2, 0.0))
        F["pos"][1] = max(y - ank[1], 0.0) / L
    return P


def run(t, leg_len=0.47):
    cfg = RUN
    T = cfg["length"]
    p = (t / T) % 1.0
    S = _stride(cfg, RUN_CLIP_SPEED, leg_len)
    w = 2 * math.pi * p
    ph = _leg_phase(cfg, S)
    P = stand()
    P["footL"] = _foot_cycle(p, S, cfg["beta"], cfg["x_off"], cfg["foot"])
    P["footR"] = _foot_cycle((p + 0.5) % 1.0, S, cfg["beta"], cfg["x_off"], cfg["foot"])
    mid = cfg["beta"] / 2                          # meio do apoio: o ponto mais baixo
    c2 = math.cos(2 * (w - 2 * math.pi * mid))
    lg = math.cos(w - ph)
    # Corrida do MU: tronco bem inclinado para a frente (quadril->pescoco ~20 graus), queixo erguido (o rosto aparece
    # da camera alta), bacia +-12 graus com a perna e ombros +-12 ao contrario.
    P["hip"] = [0.0, -0.110 - 0.040 * c2, -0.016 * math.sin(w - 0.6)]
    P["hip_rot"] = [-12.0 * lg, 14.0 + 1.5 * c2, 2.5 * math.sin(w - 0.5)]
    P["spine"] = [24.0 * math.cos(w - ph - 0.15), 13.0 - 1.5 * math.cos(2 * (w - 2 * math.pi * mid) - 0.6), -4.5 * math.sin(w - 0.6)]
    P["head"] = [-2.0 * math.cos(w - ph - 0.4), 3.0 + 1.2 * math.cos(2 * (w - 2 * math.pi * mid) - 1.2), 1.2 * math.sin(w - 0.7)]
    _gait_arms(P, w, T, ph, RUN_ARMS, 0.7, 0.04, 34.0, RUN_CLAV)
    return P


# ---------------------------------------------------------------------------------------------- golpes e reacoes
def P_(**changes):
    """A pose em pe com os campos trocados."""
    return edit(stand(), **changes)


def clip_keys(keys, lag=None, name=None):
    """Clipe por poses-chave. Antes de tudo, a lamina de cada chave vira a que a mao alcanca (finalize)."""
    log = YIELDS.setdefault(name, []) if name else None
    out = [(t, finalize(P, log, t), kind) for t, P, kind in keys]
    return lambda t: keyed(out, t, lag)


LAG = {"armL": 0.04, "head": 0.03}

# Os golpes sao escritos pelo que o BRACO faz (armR = rumo do braco e do antebraco no peito, ou arm(balanco, abertura,
# flexao, rotacao)); a lamina pedida e sempre uma que a mao alcanca com o punho e o antebraco de gente (finalize confere).
# Braco esquerdo: guarda a frente quando o peito vira para a direita, contrapeso atras quando vira para a esquerda.
def _l(sw, out, flex, rotn, fist=0.6):
    return arm(sw, out, flex, rotn, fist=fist, shrug=0.0)


def _ret(P, w=0.6, sw=4.0, flex=24.0, home=None):
    """Passagem da pose final de um golpe para a pose em pe (w de 0 a 1): o braco da arma volta por fora, sem
    raspar a manopla no saiote da armadura."""
    return edit(mix(P, home or stand(), w), handR=arm(sw, 24.0, flex, 6.0, shrug=0.0), blade=blade_down(sw + flex + 26.0))


_L_GUARD, _L_MID, _L_SIDE, _L_BACK = _l(28.0, 20.0, 55.0, 6.0), _l(12.0, 22.0, 44.0, 4.0), _l(-4.0, 22.0, 34.0, 6.0), _l(-18.0, 22.0, 29.0, 8.0)

# Passo do golpe (todos os cortes de pe): o pe esquerdo (o da frente) sobe na preparacao, avanca MEIO PASSO no corte
# (STEP comprimentos de perna, ~25 cm no jogo) e pousa com o calcanhar quando a lamina passa; o quadril vai para cima
# dele (o peso vai para a frente) e a perna de tras fica quase reta, com o calcanhar um pouco no ar. Na volta o pe
# sobe e volta para o lugar. Antes, a base ficava larga e simetrica, os pes pregados, e de perfil o corpo lia-se
# inclinado para tras com o joelho de tras a 131 graus.
STEP = 0.30
_F_UP = {"pos": [0.02, 0.030, 0.0], "lift": 6.0, "pitch": 4.0, "toe_flat": 0.0}           # pe esquerdo subindo (preparacao)
_F_GO = {"pos": [0.16, 0.045, 0.01], "lift": 0.0, "pitch": 2.0, "toe_flat": 0.0}           # no ar, indo para a frente
_F_LAND = {"pos": [STEP, 0.0, 0.015], "lift": 0.0, "pitch": 0.0, "strike": 14.0, "toe_flat": 1.0}   # calcanhar toca
_F_DOWN = {"pos": [STEP, 0.0, 0.015], "lift": 0.0, "pitch": 0.0, "strike": 0.0, "toe_flat": 1.0}    # pe plano: o peso chegou
_F_BACK = {"pos": [0.12, 0.040, 0.008], "lift": 0.0, "pitch": 5.0, "strike": 0.0, "toe_flat": 0.0}  # volta pelo ar


def _over(a, b, k=1.14):
    """Passagem: um pouco alem de b, no rumo que vinha de a (o corpo passa da pose e volta para ela)."""
    return mix(a, b, k)


# ---- Attack: corte horizontal da direita para a esquerda. Sobe a arma atras do ombro (0,17 s), corta com o braco
# estendido na altura do ombro (a lamina passa pela frente aos 32% = 0,256 s, quando o pe da frente pousa), passa da
# pose (0,30 s), acomoda nela (0,37 s) e SEGURA ate 0,57 s, assentando o peso devagar (nao congela).
_a_wind = P_(hip=[-0.030, -0.018, 0.025], hip_rot=[-10.0, 0.0, 0.0], spine=[-30.0, -3.0, 3.0], head=[3.0, -3.0, 0.0],
             armR=((0.60, -0.24, 0.77), (0.00, 0.96, 0.28)), blade=[-0.64, 0.58, 0.50], handL=_L_GUARD, footL=_F_UP)
_a_mid = P_(hip=[0.040, -0.026, 0.012], hip_rot=[-4.0, 4.0, 0.0], spine=[-12.0, 3.0, 1.5], head=[3.0, -3.0, 0.0],
            armR=((0.59, -0.04, 0.81), (0.53, 0.35, 0.77)), blade=[0.09, 0.36, 0.93], handL=_L_MID, footL=_F_GO)
_a_hit = P_(hip=[0.095, -0.026, 0.0], hip_rot=[4.0, 6.0, 0.0], spine=[10.0, 6.0, 0.0], head=[4.0, -3.5, 0.0],
            armR=((0.80, -0.11, 0.59), (0.86, 0.16, 0.49)), blade=[0.98, 0.17, 0.09], handL=_L_SIDE,
            footL=_F_LAND, footR={"lift": 5.0, "yaw": -4.0})
_a_end = P_(hip=[0.130, -0.018, -0.020], hip_rot=[16.0, 8.0, 0.0], spine=[38.0, 9.0, -2.0], head=[8.0, -4.5, 0.0],
            armR=((0.92, -0.37, 0.07), (0.80, 0.35, -0.49)), blade=[0.49, 0.07, -0.87], handL=_L_BACK,
            footL=_F_DOWN, footR={"lift": 9.0, "yaw": -12.0})
_a_pass = edit(_over(_a_hit, _a_end), footL=_F_DOWN, footR={"lift": 11.0, "yaw": -13.0})
_a_set = edit(_a_end, hip=[0.136, -0.027, -0.022], spine=[40.0, 10.0, -2.5], head=[7.0, -5.0, 0.5],
              armR=((0.93, -0.36, 0.04), (0.80, 0.33, -0.50)), blade=[0.44, 0.05, -0.90])
_a_rel = edit(_a_end, hip=[0.126, -0.021, -0.020], spine=[37.0, 8.5, -2.0], head=[6.0, -4.0, 0.0])
_a_back = edit(_ret(_a_rel), footL=_F_BACK, footR={"lift": 4.0, "yaw": -4.0})
# a subida passa por uma pose em que o antebraco ja virou a palma para cima (sem isso ele torcia para um lado e voltava)
_a_lift = edit(mix(stand(), _a_wind, 0.45), handR=arm(26.0, 30.0, 70.0, -20.0, shrug=0.0), blade=[0.20, 0.60, 0.77])
ATTACK = [(0.0, stand(), "s"), (0.085, _a_lift, "in"), (0.17, _a_wind, "out"), (0.215, _a_mid, "in"), (0.256, _a_hit, "lin"),
          (0.30, _a_pass, "out"), (0.37, _a_end, "s"), (0.46, _a_set, "s"), (0.57, _a_rel, "s"), (0.70, _a_back, "in"), (0.80, stand(), "out")]

# ---- Attack2: corte em diagonal, de cima do ombro direito ate o lado esquerdo do quadril. Mesmo passo do Attack;
# o corte termina baixo, mas com os joelhos de gente em pe (o peso desce pela inclinacao do tronco, nao agachando).
_b_wind = P_(hip=[-0.025, -0.012, 0.020], hip_rot=[-8.0, -2.0, 0.0], spine=[-22.0, -7.0, 2.0], head=[2.0, -2.0, 0.0],
             armR=((0.62, 0.30, 0.72), (-0.27, 0.96, 0.02)), blade=[-0.71, 0.66, 0.24], handL=_L_GUARD, footL=_F_UP)
_b_mid = P_(hip=[0.040, -0.020, 0.010], hip_rot=[-3.0, 3.0, 0.0], spine=[-8.0, 2.0, 1.0], head=[2.0, -3.0, 0.0],
            armR=((0.69, 0.34, 0.64), (0.37, 0.93, -0.08)), blade=[-0.01, 1.00, 0.08], handL=_L_MID, footL=_F_GO)
_b_hit = P_(hip=[0.095, -0.030, 0.0], hip_rot=[3.0, 8.0, 0.0], spine=[8.0, 10.0, 0.0], head=[3.0, -5.0, 0.0],
            armR=((0.98, -0.17, -0.07), (0.88, 0.42, 0.21)), blade=[0.78, 0.62, -0.14], handL=_L_SIDE,
            footL=_F_LAND, footR={"lift": 5.0, "yaw": -4.0})
_b_end = P_(hip=[0.130, -0.034, -0.020], hip_rot=[10.0, 11.0, 0.0], spine=[26.0, 16.0, -3.0], head=[6.0, -7.0, 0.0],
            handR=arm(60.0, 2.0, 16.0, 0.0, shrug=0.0), blade=[0.90, -0.10, -0.42], handL=_L_BACK,
            footL=_F_DOWN, footR={"lift": 9.0, "yaw": -8.0})
_b_pass = edit(_over(_b_hit, _b_end), footL=_F_DOWN, footR={"lift": 11.0, "yaw": -9.0})
_b_set = edit(_b_end, hip=[0.136, -0.042, -0.022], spine=[28.0, 17.5, -3.0], head=[5.0, -7.5, 0.5],
              handR=arm(57.0, 2.0, 17.0, 0.0, shrug=0.0), blade=[0.88, -0.16, -0.44])
_b_rel = edit(_b_end, hip=[0.126, -0.036, -0.020], spine=[26.5, 15.5, -3.0], head=[5.0, -6.5, 0.0])
_b_back = edit(_ret(_b_rel), footL=_F_BACK, footR={"lift": 4.0, "yaw": -3.0})
_b_lift = edit(mix(stand(), _b_wind, 0.45), handR=arm(60.0, 30.0, 90.0, -30.0, shrug=0.0), blade=[-0.20, 0.85, 0.50])
ATTACK2 = [(0.0, stand(), "s"), (0.085, _b_lift, "in"), (0.17, _b_wind, "out"), (0.215, _b_mid, "in"), (0.256, _b_hit, "lin"),
           (0.30, _b_pass, "out"), (0.37, _b_end, "s"), (0.46, _b_set, "s"), (0.57, _b_rel, "s"), (0.70, _b_back, "in"), (0.80, stand(), "out")]

# ---- SkillCyclone (Ciclone, 2026-12-08): arco largo de reves na altura da CINTURA, da esquerda para a direita (o
# contrario do Attack, que corta da direita para a esquerda na altura do ombro). A arma vai ate o quadril esquerdo com
# o peito virado para a esquerda, varre pela frente (a lamina passa pela frente aos 32% = 0,288 s) e SEGURA aberta
# para a direita e para tras, com o peito virado para a direita. Quem avanca meio passo e o pe DIREITO (o corte vai
# para a direita); o esquerdo fica atras com o calcanhar um pouco no ar. Ate 2026-12-07 este era o SkillSlash de uma
# mao, na altura do ombro e mais curto; o Corte virou a diagonal de reves (SKILL_SLASH, mais abaixo).
_s_wind = P_(hip=[-0.025, -0.040, -0.020], hip_rot=[16.0, 3.0, 0.0], spine=[44.0, 8.0, -2.0], head=[-20.0, -5.0, 0.0],
             armR=((0.95, -0.28, 0.10), (0.62, -0.02, -0.78)), blade=[-0.30, -0.12, -0.95], handL=_L_BACK, footR=_F_UP)
_s_mid = P_(hip=[0.040, -0.050, -0.008], hip_rot=[6.0, 5.0, 0.0], spine=[16.0, 9.0, -1.0], head=[-6.0, -5.0, 0.0],
            armR=((0.90, -0.42, -0.08), (0.90, -0.08, -0.43)), blade=[0.45, -0.10, -0.89], handL=_L_SIDE, footR=_F_GO)
_s_hit = P_(hip=[0.105, -0.055, 0.0], hip_rot=[-4.0, 8.0, 0.0], spine=[-10.0, 10.0, 0.0], head=[2.0, -6.0, 0.0],
            armR=((0.80, -0.50, 0.33), (0.92, -0.20, 0.33)), blade_w=[0.80, -0.08, 0.59], handL=_L_MID,
            footR=_F_LAND, footL={"lift": 5.0, "yaw": -4.0})
_s_end = P_(hip=[0.140, -0.055, 0.020], hip_rot=[-16.0, 8.0, 0.0], spine=[-38.0, 9.0, 2.0], head=[16.0, -6.0, 0.0],
            armB=((0.10, -0.20, 0.97), 30.0), blade_w=[-0.55, -0.05, 0.83], handL=_L_GUARD,
            footR=_F_DOWN, footL={"lift": 12.0, "yaw": -10.0})
_s_pass = edit(_over(_s_hit, _s_end, 1.08), footR=_F_DOWN, footL={"lift": 13.0, "yaw": -11.0})
_s_set = edit(_s_end, hip=[0.146, -0.062, 0.022], spine=[-40.0, 9.5, 2.5], head=[17.0, -6.5, -0.5])
_s_rel = edit(_s_end, hip=[0.136, -0.056, 0.020], spine=[-37.0, 8.5, 2.0])
_s_up = edit(mix(_s_rel, stand(), 0.3), footR={"pos": [STEP - 0.03, 0.075, 0.012], "lift": 0.0, "pitch": 8.0, "strike": 0.0, "toe_flat": 0.0},
              footL={"lift": 8.0, "yaw": -5.0})
_s_back = edit(_ret(_s_rel, w=0.65), footR={"pos": [0.10, 0.070, 0.008], "lift": 0.0, "pitch": 6.0, "strike": 0.0, "toe_flat": 0.0},
               footL={"lift": 3.0, "yaw": -2.0})
_s_lift = edit(mix(stand(), _s_wind, 0.45), handR=arm(55.0, 24.0, 75.0, 20.0, shrug=0.0), blade=thumb_blade(arm(55.0, 24.0, 75.0, 20.0), 30.0))
SKILL_CYCLONE = [(0.0, stand(), "s"), (0.09, _s_lift, "in"), (0.19, _s_wind, "out"), (0.242, _s_mid, "in"), (0.288, _s_hit, "lin"),
                 (0.33, _s_pass, "out"), (0.41, _s_end, "s"), (0.51, _s_set, "s"), (0.62, _s_rel, "s"), (0.70, _s_up, "s"), (0.80, _s_back, "s"),
                 (0.90, stand(), "out")]

# ---- SkillDown: salto curto e golpe de cima para baixo (a lamina desce pela frente aos 32% = 0,277 s). O braco sobe
# e desce pelo plano do polegar: cotovelo para baixo, sem torcer o antebraco.
_d_dip = P_(hip=[0.0, -0.070, 0.0], hip_rot=[0.0, 4.0, 0.0], spine=[-6.0, 5.0, 0.0],
            handR=arm(55.0, 16.0, 80.0, 0.0, shrug=0.0), blade=[0.10, 0.99, 0.05], handL=_l(8.0, 22.0, 42.0, 4.0))
_d_up = P_(hip=[0.02, 0.130, 0.0], hip_rot=[0.0, -3.0, 0.0], spine=[-6.0, -12.0, 0.0], head=[0.0, 2.0, 0.0],
           handR=arm(140.0, 14.0, 62.0, 0.0, shrug=0.5), blade=[-0.72, 0.69, 0.05], handL=_l(40.0, 22.0, 66.0, 10.0),
           footL={"pos": [-0.04, 0.10, 0.0], "pitch": 28.0, "toe_flat": 0.0}, footR={"pos": [0.03, 0.13, 0.0], "pitch": 22.0, "toe_flat": 0.0})
_d_hit = P_(hip=[0.04, -0.090, 0.0], hip_rot=[2.0, 8.0, 0.0], spine=[6.0, 12.0, 0.0], head=[0.0, -6.0, 0.0],
            handR=arm(84.0, 6.0, 22.0, 0.0, shrug=0.2), blade_w=[0.93, 0.36, -0.03], handL=_l(-10.0, 22.0, 35.0, 10.0),
            footL={"pos": [0.10, 0.0, 0.02]}, footR={"pos": [-0.06, 0.0, 0.02], "lift": 10.0})
_d_end = P_(hip=[0.06, -0.170, 0.0], hip_rot=[3.0, 12.0, 0.0], spine=[8.0, 22.0, 0.0], head=[0.0, -12.0, 0.0],
            handR=arm(38.0, 16.0, 24.0, 4.0, shrug=0.0), blade_w=[0.80, -0.60, -0.05], handL=_l(-20.0, 24.0, 30.0, 10.0),
            footL={"pos": [0.10, 0.0, 0.02]}, footR={"pos": [-0.06, 0.0, 0.02], "lift": 16.0})
_d_set = edit(_d_end, hip=[0.06, -0.190, 0.0], spine=[8.0, 24.0, 0.0])
_d_rel = edit(_d_end, hip=[0.06, -0.165, 0.0], spine=[8.0, 21.0, 0.0])
_d_back = P_(hip=[0.02, -0.040, 0.0], hip_rot=[1.0, 4.0, 0.0], spine=[3.0, 6.0, 0.0],
             handR=arm(6.0, 23.5, 30.0, 6.0, shrug=0.0), blade=blade_down(64.0), handL=_l(-6.0, 22.0, 26.0, 8.0, 0.25),
             footL={"pos": [0.05, 0.045, 0.01], "pitch": 8.0, "toe_flat": 0.0}, footR={"pos": [-0.06, 0.0, 0.02]})
_d_back2 = P_(hip=[0.0, -0.020, 0.0], handR=arm(-2.0, 22.5, 20.0, 6.0, shrug=0.0), blade=blade_down(44.0), footR={"pos": [-0.03, 0.040, 0.01], "pitch": 8.0, "toe_flat": 0.0})
SKILL_DOWN = [(0.0, stand(), "s"), (0.10, _d_dip, "s"), (0.215, _d_up, "out"), (0.277, _d_hit, "in"), (0.315, _over(_d_hit, _d_end, 1.12), "out"), (0.37, _d_end, "s"),
              (0.43, _d_set, "out"), (0.58, _d_rel, "s"), (0.72, _d_back, "s"), (0.80, _d_back2, "s"), (26 / FPS, stand(), "s")]

# ---- SkillThrust: estocada com passo a frente (a ponta chega aos 32% = 0,256 s). Cotovelo recolhido junto do corpo,
# depois o braco estica para a frente na altura do ombro, com a lamina no prolongamento do golpe.
_t_wind = P_(hip=[-0.070, -0.035, 0.010], hip_rot=[-12.0, 1.0, 0.0], spine=[-26.0, 2.0, 2.0], head=[4.0, -3.0, 0.0],
             handR=arm(-30.0, 22.0, 95.0, 0.0, shrug=0.0), blade_w=[0.99, 0.08, 0.05], handL=_l(32.0, 20.0, 56.0, 6.0, 0.3),
             footL={"pos": [0.04, 0.050, 0.0], "pitch": 6.0, "toe_flat": 0.0})
_t_step = P_(hip=[0.090, -0.090, 0.0], hip_rot=[-2.0, 5.0, 0.0], spine=[-4.0, 8.0, 0.0], head=[3.0, -4.0, 0.0],
             handR=arm(-4.0, 22.0, 76.0, 0.0, shrug=0.0), blade_w=[1.0, 0.06, 0.02], handL=_l(10.0, 22.0, 44.0, 4.0, 0.5),
             footL={"pos": [0.36, 0.030, 0.0], "strike": 10.0}, footR={"lift": 14.0})
_t_hit = P_(hip=[0.230, -0.155, 0.0], hip_rot=[8.0, 8.0, 0.0], spine=[22.0, 12.0, 0.0], head=[2.0, -6.0, 0.0],
            armR=((0.71, -0.10, 0.69), (0.90, 0.07, 0.43)), blade_w=[1.0, 0.14, -0.05], handL=_l(-22.0, 23.0, 28.0, 8.0),
            footL={"pos": [0.46, 0.0, 0.0]}, footR={"lift": 32.0})
_t_set = edit(_t_hit, hip=[0.245, -0.170, 0.0], spine=[24.0, 13.0, 0.0], armR=((0.73, -0.09, 0.68), (0.90, 0.06, 0.43)))
_t_rel = edit(_t_hit, hip=[0.230, -0.160, 0.0], spine=[22.0, 12.0, 0.0])
_t_back = P_(hip=[0.060, -0.060, 0.0], hip_rot=[2.0, 4.0, 0.0], spine=[6.0, 5.0, 0.0],
             handR=arm(8.0, 23.5, 40.0, 6.0, shrug=0.0), blade=blade_down(76.0), handL=_l(-6.0, 22.0, 26.0, 8.0, 0.25),
             footL={"pos": [0.24, 0.055, 0.0], "pitch": 4.0, "toe_flat": 0.0}, footR={"lift": 8.0})
SKILL_THRUST = [(0.0, stand(), "s"), (0.15, _t_wind, "out"), (0.205, _t_step, "lin"), (0.256, _t_hit, "lin"), (0.295, _over(_t_hit, _t_set, 1.6), "out"), (0.36, _t_set, "s"),
                (0.56, _t_rel, "s"), (0.68, _t_back, "s"), (0.80, stand(), "out")]

# ---- SkillUp: corte de baixo para cima (a lamina passa pela frente aos 32% = 0,32 s) e termina com a arma no alto.
_u_wind = P_(hip=[-0.030, -0.110, 0.015], hip_rot=[-8.0, 8.0, 0.0], spine=[-20.0, 12.0, 3.0], head=[3.0, -2.0, 0.0],
             armR=((-0.45, -0.84, 0.31), (0.04, -0.90, 0.43)), blade=[0.35, -0.93, 0.10], handL=_L_GUARD)
_u_mid = P_(hip=[0.0, -0.085, 0.008], hip_rot=[-3.0, 7.0, 0.0], spine=[-8.0, 9.0, 1.0], head=[2.0, -3.0, 0.0],
            armR=((0.33, -0.87, 0.37), (0.68, -0.63, 0.38)), blade=[0.84, -0.54, -0.04], handL=_L_MID)
_u_hit = P_(hip=[0.030, -0.035, 0.0], hip_rot=[2.0, 3.0, 0.0], spine=[6.0, 2.0, 0.0], head=[2.0, -2.0, 0.0],
            armR=((0.85, -0.53, -0.07), (0.88, 0.27, 0.40)), blade=[0.80, 0.60, 0.0], handL=_L_SIDE)
_u_end = P_(hip=[0.040, 0.030, 0.0], hip_rot=[6.0, -2.0, 0.0], spine=[14.0, -8.0, 0.0], head=[2.0, 6.0, 0.0],
            armR=((0.69, 0.72, 0.00), (0.20, 0.92, 0.34)), blade=[-0.07, 1.00, 0.03], handL=_L_BACK,
            footL={"lift": 22.0}, footR={"lift": 22.0})
_u_set = edit(_u_end, hip=[0.040, 0.040, 0.0], spine=[15.0, -9.0, 0.0],
              armR=((0.66, 0.75, 0.00), (0.17, 0.93, 0.33)), blade=[-0.12, 0.99, 0.03])
_u_rel = edit(_u_end, hip=[0.035, 0.0, 0.0], spine=[13.0, -6.0, 0.0], footL={"lift": 4.0}, footR={"lift": 4.0})
_u_down = P_(hip=[0.015, -0.012, 0.0], hip_rot=[2.0, 2.0, 0.0], spine=[5.0, 2.0, 0.0], head=[1.0, -2.0, 0.0],
             handR=arm(24.0, 21.0, 70.0, 6.0, shrug=0.0), blade=[0.80, 0.40, -0.40])
SKILL_UP = [(0.0, stand(), "s"), (0.21, _u_wind, "out"), (0.27, _u_mid, "in"), (0.32, _u_hit, "lin"), (0.37, _over(_u_hit, _u_end, 1.1), "out"), (0.44, _u_end, "s"),
            (0.50, _u_set, "out"), (0.68, _u_rel, "s"), (0.84, _u_down, "in"), (1.0, stand(), "out")]

# ---- SkillSpin: giro completo sobre a ponta do pe esquerdo com o braco aberto para o lado e a lamina um pouco a
# frente do braco, no rumo do giro (a lamina passa pela frente perto dos 32% = 0,30 s). O pe esquerdo nao sai do
# lugar: o corpo todo gira em torno dele.
_r_wind = P_(hip=[0.0, -0.045, -0.020], hip_rot=[-8.0, 2.0, 0.0], spine=[-28.0, 3.0, 2.0], head=[6.0, -3.0, 0.0],
             armR=((-0.30, -0.06, 0.95), (0.10, -0.21, 0.97)), blade=[0.31, 0.19, 0.93], handL=_L_GUARD,
             footL={"lift": 10.0}, footR={"lift": 24.0}, pivot="toeL", facing=0.0)
_r_go = P_(hip=[0.0, -0.030, -0.060], hip_rot=[0.0, 3.0, -3.0], spine=[-6.0, 4.0, -2.0], head=[0.0, -3.0, 0.0],
           armR=((-0.07, 0.01, 1.00), (0.33, -0.27, 0.90)), blade=[0.63, 0.04, 0.78], handL=_l(-6.0, 34.0, 40.0, 8.0),
           footL={"lift": 24.0}, footR={"pos": [-0.10, 0.11, -0.04], "pitch": 25.0, "toe_flat": 0.0},
           pivot="toeL", facing=0.0)
_r_done = edit(_r_go, facing=360.0, spine=[6.0, 4.0, -2.0])
_r_land = P_(hip=[0.020, -0.050, -0.010], hip_rot=[10.0, 5.0, 0.0], spine=[30.0, 6.0, -2.0], head=[6.0, -4.0, 0.0],
             armR=((0.92, -0.37, 0.07), (0.80, 0.35, -0.49)), blade=[0.49, 0.07, -0.87], handL=_L_BACK,
             footL={"lift": 0.0}, footR={"lift": 14.0}, pivot="toeL", facing=360.0)
_r_rel = edit(_r_land, hip=[0.020, -0.045, -0.010], spine=[28.0, 5.5, -2.0])
_r_home = edit(stand(), pivot="toeL", facing=360.0)
# o giro arranca (0,20 a 0,25 s, acelerando ate ~1200 graus/s), corre (a lamina passa pela frente aos 0,30 s) e freia
# (0,47 a 0,60 s) antes de assentar: antes ele girava a velocidade constante, de um quadro para o outro.
_r_k1 = edit(mix(_r_go, _r_done, 30.0 / 360.0), facing=30.0)
_r_k2 = edit(mix(_r_go, _r_done, 300.0 / 360.0), facing=300.0)
SKILL_SPIN = [(0.0, edit(stand(), pivot="toeL"), "s"), (0.14, _r_wind, "out"), (0.20, _r_go, "in"), (0.25, _r_k1, "in"), (0.47, _r_k2, "lin"),
              (0.60, _r_done, "out"), (0.69, _r_land, "s"), (0.76, _r_rel, "s"), (0.85, _ret(_r_rel, sw=8.0, flex=28.0, home=_r_home), "in"), (28 / FPS, _r_home, "out")]

# ---- Buff: ergue a arma para o alto pela frente (cotovelo para baixo, sem torcer o antebraco), peito aberto, e segura.
_f_dip = P_(hip=[0.0, -0.040, 0.0], hip_rot=[0.0, 3.0, 0.0], spine=[0.0, 5.0, 0.0], head=[0.0, -6.0, 0.0],
            handR=arm(0.0, 20.0, 30.0, 6.0, shrug=0.0), blade=blade_down(58.0), handL=_l(2.0, 22.0, 36.0, 6.0, 0.8))
_f_up = P_(hip=[0.0, 0.004, 0.0], hip_rot=[0.0, -1.0, 0.0], spine=[0.0, -7.0, 0.0], head=[0.0, 12.0, 0.0],
           handR=arm(125.0, 15.0, 26.0, 0.0, shrug=0.4), blade=[-0.06, 1.0, 0.04], handL=_l(-8.0, 30.0, 46.0, 6.0, 1.0))
_f_top = edit(_f_up, hip=[0.0, 0.012, 0.0], spine=[0.0, -9.0, 0.0], handR=arm(131.0, 15.0, 20.0, 0.0, shrug=0.5),
              footL={"lift": 6.0}, footR={"lift": 6.0})
_f_rel = edit(_f_up, hip=[0.0, 0.002, 0.0], spine=[0.0, -6.0, 0.0], head=[0.0, 9.0, 0.0])
_f_down = P_(hip=[0.0, -0.010, 0.0], spine=[0.0, 1.0, 0.0], head=[0.0, 0.0, 0.0],
             handR=arm(40.0, 18.0, 62.0, 6.0, shrug=0.0), blade_w=[0.60, 0.74, 0.10], handL=_l(-2.0, 20.0, 32.0, 10.0))
BUFF = [(0.0, stand(), "s"), (0.12, _f_dip, "out"), (0.30, _f_up, "out"), (0.40, _f_top, "out"), (0.64, _f_rel, "s"), (0.80, _f_down, "in"),
        (28 / FPS, stand(), "out")]

# ================================================================== um clipe por habilidade (2026-12-08)
# Antes onze habilidades dividiam seis clipes. Os novos seguem a mesma regra: em pe, sem guarda agachada, o golpe
# segura a pose, a lamina passa pelo alvo aos 32% do clipe (#126) e a arma volta para o chao.

# ---- SkillRage (Golpe Furioso, terra, area): a espada sobe RETA acima da cabeca com o peito arqueado para tras
# (sem pulo: o SkillDown e que tem o salto), segura um instante la em cima e desce de uma vez cravando a ponta no
# chao a frente (aos 32% = 0,384 s), com o tronco dobrado, meio passo do pe esquerdo e os joelhos cedendo. Segura
# baixo enquanto o chao racha (o efeito sai do ponto onde a ponta bate) e volta.
# Rodada 2 (critica de 2026-12-08): o peso nao cabia em 0,38 s com 0,1 s la em cima. O golpe agora cai aos 0,50 s
# de 1,2 s (RAGE_IMPACT = 0,4167 do clipe, pedido ao coordenador como instante proprio deste clipe): sobe em 0,26 s,
# SEGURA no alto 0,16 s arqueando mais e desce em 0,08 s. O pe esquerdo sobe de verdade no passo (antes andava 17 cm
# rente ao chao) e volta por um passo no ar (antes patinava 20 cm na volta).
RAGE_IMPACT = 0.50 / 1.2
_g_dip = P_(hip=[0.0, -0.055, 0.0], hip_rot=[0.0, 3.0, 0.0], spine=[-4.0, 6.0, 0.0], head=[0.0, -2.0, 0.0],
            handR=arm(70.0, 18.0, 72.0, 0.0, shrug=0.0), blade=[0.30, 0.95, 0.05], handL=_l(10.0, 24.0, 40.0, 4.0))
_g_top = P_(hip=[-0.020, 0.010, 0.0], hip_rot=[0.0, -4.0, 0.0], spine=[0.0, -12.0, 0.0], head=[0.0, 12.0, 0.0],
            handR={"shrug": 0.6}, blade=[-0.85, 0.45, 0.08], armB=((-0.40, 0.90, 0.10), 40.0), handL=_l(55.0, 42.0, 30.0, 0.0, 1.0),
            footL={"pos": [0.05, 0.030, 0.0], "pitch": 6.0, "toe_flat": 0.0})
_g_hold = edit(_g_top, hip=[-0.026, 0.016, 0.0], spine=[0.0, -16.0, 0.0], head=[0.0, 14.0, 0.0],
               handR={"shrug": 0.65}, blade=[-0.90, 0.35, 0.10], armB=((-0.50, 0.85, 0.12), 44.0),
               footL={"pos": [0.07, 0.060, 0.0], "pitch": 10.0, "toe_flat": 0.0})
_g_fall = P_(hip=[0.050, -0.040, 0.0], hip_rot=[0.0, 6.0, 0.0], spine=[0.0, 8.0, 0.0], head=[0.0, -4.0, 0.0],
             handR=arm(110.0, 18.0, 30.0, 0.0, shrug=0.4), blade=[0.55, 0.83, 0.05], handL=_l(10.0, 34.0, 30.0, 4.0),
             footL={"pos": [0.18, 0.080, 0.01], "pitch": 4.0, "toe_flat": 0.0}, footR={"lift": 8.0})
_g_hit = P_(hip=[0.090, -0.100, 0.0], hip_rot=[0.0, 16.0, 0.0], spine=[0.0, 26.0, 0.0], head=[0.0, -14.0, 0.0],
            handR=arm(48.0, 22.0, 10.0, 0.0, shrug=0.1), blade_w=[0.64, -0.77, 0.08], handL=_l(-28.0, 32.0, 30.0, 6.0),
            footL={"pos": [0.24, 0.0, 0.02]}, footR={"lift": 14.0})
_g_end = edit(_g_hit, hip=[0.095, -0.110, 0.0], spine=[0.0, 28.0, 0.0], head=[0.0, -16.0, 0.0], footR={"lift": 16.0})
_g_set = edit(_g_end, hip=[0.095, -0.115, 0.0], spine=[0.0, 29.0, 0.0])
_g_rel = edit(_g_end, hip=[0.085, -0.100, 0.0], spine=[0.0, 26.0, 0.0])
# a volta: primeiro o peso vai para o pe de tras e o da frente SOBE no lugar, depois ele volta pelo ar e pousa
_g_up = P_(hip=[0.040, -0.060, 0.0], hip_rot=[0.0, 8.0, 0.0], spine=[0.0, 12.0, 0.0], head=[0.0, -6.0, 0.0],
           handR=arm(20.0, 23.0, 34.0, 6.0, shrug=0.0), blade=blade_down(64.0), handL=_l(-10.0, 24.0, 28.0, 8.0, 0.3),
           footL={"pos": [0.22, 0.075, 0.01], "pitch": 10.0, "toe_flat": 0.0}, footR={"lift": 4.0})
_g_back = P_(hip=[0.015, -0.030, 0.0], hip_rot=[0.0, 4.0, 0.0], spine=[0.0, 5.0, 0.0],
             handR=arm(4.0, 23.0, 26.0, 6.0, shrug=0.0), blade=blade_down(50.0), handL=_l(-6.0, 22.0, 26.0, 8.0, 0.25),
             footL={"pos": [0.08, 0.070, 0.0], "pitch": 8.0, "toe_flat": 0.0}, footR={"lift": 0.0})
SKILL_RAGE = [(0.0, stand(), "s"), (0.10, _g_dip, "s"), (0.26, _g_top, "out"), (0.42, _g_hold, "s"), (0.465, _g_fall, "in"),
              (0.50, _g_hit, "lin"), (0.535, _over(_g_hit, _g_end, 1.15), "out"), (0.59, _g_end, "s"), (0.70, _g_set, "s"),
              (0.84, _g_rel, "s"), (0.94, _g_up, "s"), (1.06, _g_back, "s"), (1.20, stand(), "out")]

# ---- SkillDeathStab (Golpe Mortal, vento): a Estocada reforcada. Na Estocada o cotovelo recolhe baixo junto do
# corpo; aqui a espada recua ALTA, ao lado da cabeca, deitada e apontada para o alvo, com o peito virado para a
# direita e o braco esquerdo esticado para a frente mirando. Depois um avanco mais fundo que o da Estocada, o braco
# todo esticado na altura do ombro (a ponta chega aos 32% = 0,32 s), o braco esquerdo jogado para tras, e segura.
# Rodada 2: na primeira versao o impacto e a pose segurada eram os da Estocada (3,8 cm de diferenca na mao). Agora o
# Mortal e uma estocada em TORCAO: a espada recolhe baixa junto do quadril direito com a ponta para a frente e o peito
# virado para a direita; num passo longo o tronco gira ~60 graus para a esquerda, o ombro direito vai a frente e o braco
# estica na altura da cabeca, a lamina deitada e um pouco para cima (aos 32% = 0,32 s); o braco esquerdo vai esticado
# para tras e para baixo. O tronco fica EM PE (a Estocada mergulha com o quadril baixo e o peito de frente; o Ascendente
# corta de baixo para cima sem passo). Segura e volta por um passo no ar.
_m_aim = P_(hip=[-0.050, -0.060, 0.0], hip_rot=[-14.0, 4.0, 0.0], spine=[-26.0, 6.0, 0.0], head=[24.0, -4.0, 0.0],
            handR=arm(-28.0, 26.0, 96.0, 0.0, shrug=0.0), blade_w=[0.92, 0.38, 0.10], handL=_l(44.0, 26.0, 50.0, 6.0, 0.4),
            footL={"pos": [0.04, 0.040, 0.0], "pitch": 6.0, "toe_flat": 0.0})
_m_hold = edit(_m_aim, hip=[-0.056, -0.068, 0.0], spine=[-28.0, 7.0, 0.0])
_m_step = P_(hip=[0.090, -0.050, 0.0], hip_rot=[2.0, 3.0, 0.0], spine=[4.0, 4.0, 0.0], head=[0.0, -2.0, 0.0],
             armR=((0.85, 0.05, 0.52), (0.92, 0.30, 0.25)), blade_w=[0.92, 0.38, -0.05], handL=_l(10.0, 26.0, 36.0, 6.0, 0.4),
             footL={"pos": [0.24, 0.070, 0.0], "pitch": 2.0, "toe_flat": 0.0}, footR={"lift": 12.0})
_m_hit = P_(hip=[0.200, -0.050, 0.0], hip_rot=[22.0, 3.0, 0.0], spine=[40.0, 2.0, 0.0], head=[-40.0, -2.0, 0.0],
            armB=((0.45, 0.30, 0.84), 16.0), blade_w=[0.92, 0.36, -0.15], handL=_l(-40.0, 30.0, 10.0, 8.0, 0.4),
            footL={"pos": [0.40, 0.0, 0.0]}, footR={"lift": 26.0})
_m_set = edit(_m_hit, hip=[0.208, -0.054, 0.0], spine=[42.0, 2.5, 0.0], armB=((0.44, 0.32, 0.84), 15.0))
_m_rel = edit(_m_hit, hip=[0.198, -0.050, 0.0], spine=[38.0, 2.0, 0.0])
_m_up = P_(hip=[0.110, -0.050, 0.0], hip_rot=[8.0, 4.0, 0.0], spine=[12.0, 5.0, 0.0], head=[-8.0, -3.0, 0.0],
           handR=arm(24.0, 23.5, 44.0, 6.0, shrug=0.0), blade=blade_down(76.0), handL=_l(-16.0, 24.0, 24.0, 8.0, 0.3),
           footL={"pos": [0.36, 0.075, 0.0], "pitch": 8.0, "toe_flat": 0.0}, footR={"lift": 10.0})
_m_back = P_(hip=[0.030, -0.025, 0.0], hip_rot=[1.0, 3.0, 0.0], spine=[2.0, 4.0, 0.0],
             handR=arm(4.0, 23.0, 26.0, 6.0, shrug=0.0), blade=blade_down(50.0), handL=_l(-6.0, 22.0, 26.0, 8.0, 0.25),
             footL={"pos": [0.10, 0.070, 0.0], "pitch": 6.0, "toe_flat": 0.0})
SKILL_DEATHSTAB = [(0.0, stand(), "s"), (0.16, _m_aim, "out"), (0.22, _m_hold, "s"), (0.275, _m_step, "in"), (0.32, _m_hit, "lin"),
                   (0.36, _over(_m_hit, _m_set, 1.3), "out"), (0.44, _m_set, "s"), (0.64, _m_rel, "s"), (0.76, _m_up, "s"), (0.88, _m_back, "s"),
                   (1.0, stand(), "out")]

# ---- SkillDefense (Defesa, escudo): o antebraco esquerdo sobe na frente do peito (o escudo vai preso nele, de
# face para a frente), o ombro esquerdo vem a frente, meio passo curto do pe esquerdo, a espada fica baixa e atras,
# apontada para o chao. A guarda esta montada aos 32% = 0,32 s, fica ate 0,72 s e volta. Sem agachar.
# Rodada 2: sem escudo no cliente, o antebraco dobrado no peito lia "mao no peito". Agora a guarda e montada com a
# ESPADA: ela sobe atravessada na frente do corpo, a mao direita na frente do ombro direito e a ponta para cima e
# para a esquerda (aparo alto); o antebraco esquerdo sobe EM PE na frente do ombro esquerdo, longe do peito, com o
# punho na altura do queixo. O peso vai para tras (o pe direito recua meio passo, o tronco recua um pouco), sem agachar.
_e_up = P_(hip=[-0.040, -0.035, 0.0], hip_rot=[4.0, -2.0, 0.0], spine=[8.0, -5.0, 0.0], head=[-4.0, -2.0, 0.0],
           armL=((0.80, -0.20, 0.56), (0.30, 0.95, 0.05)), handL={"fist": 0.9},
           armR=((0.75, -0.20, 0.63), (0.55, 0.80, -0.25)), blade=[0.25, 0.60, -0.76],
           footR={"pos": [-0.14, 0.0, 0.0]})
_e_rise = edit(mix(stand(), _e_up, 0.5), armL=((0.55, -0.70, 0.45), (0.70, 0.65, 0.10)),
               armR=((0.55, -0.70, 0.45), (0.85, 0.40, 0.25)), blade=[0.70, 0.70, -0.10],
               footR={"pos": [-0.07, 0.060, 0.0], "pitch": 4.0, "toe_flat": 0.0})
_e_over = edit(_e_up, hip=[-0.046, -0.040, 0.0], spine=[10.0, -6.0, 0.0])
_e_hold = edit(_e_up, hip=[-0.042, -0.038, 0.0], spine=[8.5, -5.5, 0.0])
_e_down = edit(mix(_e_up, stand(), 0.55), armL=((0.15, -0.95, 0.30), (0.60, -0.10, 0.10)),
               handR=arm(10.0, 23.0, 40.0, 6.0, shrug=0.0), blade=blade_down(60.0),
               footR={"pos": [-0.07, 0.060, 0.0], "pitch": 4.0, "toe_flat": 0.0})
SKILL_DEFENSE = [(0.0, stand(), "s"), (0.12, _e_rise, "in"), (0.26, _e_up, "out"), (0.32, _e_over, "s"), (0.40, _e_up, "s"),
                 (0.68, _e_hold, "s"), (0.85, _e_down, "s"), (1.0, stand(), "out")]

# ---- SkillSlash (Corte, rodada 2: UMA mao, porque o jogo de hoje nao tem posturas, #179; a versao de duas maos ficou
# como SkillSlash2H). Diagonal pesada de reves: a espada sobe por cima do ombro ESQUERDO com o peito virado para a
# esquerda, desce cruzando a frente do corpo (a lamina passa pela frente aos 32% = 0,32 s) e termina BAIXA, por fora do
# pe direito, com o tronco dobrado e virado para a direita e meio passo do pe esquerdo. Distinto do Descendente (reto,
# de cima, com salto), do Ciclone (reto na cintura) e do Attack2 (do ombro direito para o quadril esquerdo).
_K_WIND = ((0.55, 0.42, -0.72), (-0.15, 0.95, -0.25))      # mao junto da orelha esquerda, braco cruzando o peito
_k_wind = P_(hip=[-0.030, -0.020, 0.010], hip_rot=[14.0, 0.0, 0.0], spine=[34.0, -4.0, 0.0], head=[-24.0, 2.0, 0.0],
             armR=_K_WIND, blade=thumb_blade(arm_uf(*_K_WIND), 50.0), handL=_L_BACK, footL=_F_UP)
_k_mid = P_(hip=[0.040, -0.040, 0.005], hip_rot=[6.0, 4.0, 0.0], spine=[12.0, 6.0, 0.0], head=[-8.0, -3.0, 0.0],
            blade=[0.30, 0.82, -0.40], armB=((0.85, 0.50, -0.15), 18.0), handL=_L_SIDE, footL=_F_GO)
_k_hit = P_(hip=[0.100, -0.070, 0.0], hip_rot=[-4.0, 10.0, 0.0], spine=[-10.0, 14.0, 0.0], head=[4.0, -8.0, 0.0],
            blade=[0.45, -0.55, 0.70], armB=((0.75, -0.55, 0.35), 25.0), handL=_L_MID,
            footL=_F_LAND, footR={"lift": 6.0, "yaw": -4.0})
_k_end = P_(hip=[0.130, -0.100, -0.010], hip_rot=[-14.0, 12.0, 0.0], spine=[-30.0, 22.0, 0.0], head=[14.0, -12.0, 0.0],
            armB=((0.40, -0.70, 0.60), 20.0), blade_w=[0.0, -0.70, 0.71], handL=_L_GUARD,
            footL=_F_DOWN, footR={"lift": 12.0, "yaw": -8.0})
_k_pass = edit(_over(_k_hit, _k_end, 1.08), footL=_F_DOWN, footR={"lift": 13.0, "yaw": -9.0})
_k_set = edit(_k_end, hip=[0.134, -0.108, -0.012], spine=[-31.0, 23.0, 0.0])
_k_rel = edit(_k_end, hip=[0.126, -0.096, -0.010], spine=[-28.0, 21.0, 0.0])
_k_up = edit(mix(_k_rel, _ret(_k_rel), 0.4), handR=arm(24.0, 30.0, 40.0, 6.0, shrug=0.0), blade=blade_down(70.0), footL={"pos": [STEP - 0.03, 0.075, 0.012], "lift": 0.0, "pitch": 8.0, "strike": 0.0, "toe_flat": 0.0},
              footR={"lift": 8.0, "yaw": -5.0})
_k_back = edit(_ret(_k_rel), footL={"pos": [0.10, 0.070, 0.008], "lift": 0.0, "pitch": 6.0, "strike": 0.0, "toe_flat": 0.0}, footR={"lift": 3.0, "yaw": -2.0})
_K_LIFT = ((0.85, 0.20, -0.25), (0.25, 0.90, -0.35))
_k_lift = edit(mix(stand(), _k_wind, 0.45), armR=_K_LIFT, blade=thumb_blade(arm_uf(*_K_LIFT), 20.0))
_k_lift0 = edit(mix(stand(), _k_lift, 0.4), handR=arm(30.0, 22.0, 50.0, 6.0, shrug=0.0), blade=thumb_blade(arm(30.0, 22.0, 50.0, 6.0), 18.0))
SKILL_SLASH = [(0.0, stand(), "s"), (0.05, _k_lift0, "in"), (0.11, _k_lift, "s"), (0.21, _k_wind, "out"), (0.27, _k_mid, "in"), (0.32, _k_hit, "lin"),
               (0.36, _k_pass, "out"), (0.44, _k_end, "s"), (0.56, _k_set, "s"), (0.68, _k_rel, "s"), (0.77, _k_up, "s"), (0.88, _k_back, "s"), (1.0, stand(), "out")]

# ---- SkillImpale (Empalar, rodada 2: UMA mao; a versao com a haste nas duas maos ficou como SkillImpale2H). Estocada
# DE CIMA PARA BAIXO: a espada recolhe alta ao lado da cabeca, cotovelo para fora e a ponta para a frente e para baixo
# (como quem vai cravar), o braco esquerdo mira a frente; passo do pe esquerdo e a ponta DESCE no alvo, na altura da
# cintura (aos 32% = 0,288 s). Rodada 3: o fim e a linha de uma LANCA CRAVADA (antes a lamina ficava inclinada para
# o chao e a pose segurada lia como a do Descendente e a do Furioso): a lamina deitada, PARALELA ao chao, na altura do
# quadril, o braco direito esticado, o joelho da frente bem dobrado e o tronco atras da ponta. A Estocada fica na
# altura do peito/ombro e o Mortal sobe com o tronco torcido; o Empalar crava baixo.
_P_WIND = ((0.10, 0.45, 0.89), (0.45, 0.55, -0.70))       # cotovelo para fora, mao ao lado da cabeca
_P_STEP = ((0.55, 0.30, 0.78), (0.85, -0.10, -0.10))
_p_wind = P_(hip=[-0.040, 0.005, 0.0], hip_rot=[-10.0, -2.0, 0.0], spine=[-22.0, -6.0, 0.0], head=[18.0, 2.0, 0.0],
             armR=_P_WIND, blade=thumb_blade(arm_uf(*_P_WIND), 40.0), handL=_l(70.0, 28.0, 20.0, 4.0, 0.3),
             footL={"pos": [0.04, 0.040, 0.0], "pitch": 6.0, "toe_flat": 0.0})
_p_hold = edit(_p_wind, hip=[-0.046, 0.010, 0.0], spine=[-24.0, -7.0, 0.0])
_p_step = P_(hip=[0.080, -0.050, 0.0], hip_rot=[-4.0, 6.0, 0.0], spine=[-6.0, 10.0, 0.0], head=[6.0, -6.0, 0.0],
             blade=[0.60, -0.70, -0.20], armB=((0.85, -0.25, 0.15), 45.0, 20.0), handL=_l(30.0, 26.0, 30.0, 4.0, 0.4),
             footL={"pos": [0.22, 0.070, 0.0], "pitch": 2.0, "toe_flat": 0.0}, footR={"lift": 10.0})
_p_hit = P_(hip=[0.240, -0.200, 0.0], hip_rot=[4.0, 8.0, 0.0], spine=[8.0, 12.0, 0.0], head=[-8.0, -8.0, 0.0],
            armBw=((0.68, -0.71, 0.18), 6.0), blade_w=[0.99, 0.0, 0.12], handL=_l(-30.0, 28.0, 22.0, 8.0),
            footL={"pos": [0.44, 0.0, 0.0]}, footR={"lift": 26.0})
_p_set = edit(_p_hit, hip=[0.248, -0.208, 0.0], spine=[9.0, 12.5, 0.0], armBw=((0.68, -0.72, 0.17), 6.0))
_p_rel = edit(_p_hit, hip=[0.242, -0.202, 0.0], spine=[8.0, 12.0, 0.0])
_p_up = P_(hip=[0.110, -0.070, 0.0], hip_rot=[3.0, 6.0, 0.0], spine=[8.0, 10.0, 0.0], head=[0.0, -5.0, 0.0],
           handR=arm(20.0, 23.0, 40.0, 6.0, shrug=0.0), blade=blade_down(70.0), handL=_l(-8.0, 23.0, 26.0, 8.0, 0.3),
           footL={"pos": [0.34, 0.075, 0.0], "pitch": 8.0, "toe_flat": 0.0}, footR={"lift": 10.0})
_p_back = P_(hip=[0.030, -0.025, 0.0], hip_rot=[1.0, 3.0, 0.0], spine=[2.0, 4.0, 0.0],
             handR=arm(4.0, 23.0, 26.0, 6.0, shrug=0.0), blade=blade_down(50.0), handL=_l(-6.0, 22.0, 26.0, 8.0, 0.25),
             footL={"pos": [0.10, 0.070, 0.0], "pitch": 6.0, "toe_flat": 0.0})
SKILL_IMPALE = [(0.0, stand(), "s"), (0.15, _p_wind, "out"), (0.21, _p_hold, "s"), (0.255, _p_step, "in"), (0.288, _p_hit, "lin"),
                (0.32, _over(_p_hit, _p_set, 1.4), "out"), (0.40, _p_set, "s"), (0.58, _p_rel, "s"), (0.68, _p_up, "s"), (0.79, _p_back, "s"),
                (0.90, stand(), "out")]

# ---- Hit: leva o golpe, o peito vai para tras, os joelhos cedem um pouco, os bracos abrem um pouco e volta.
# Serve para qualquer classe.
_h_1 = P_(hip=[-0.045, -0.040, 0.010], hip_rot=[-3.0, -3.0, 1.0], spine=[-8.0, -11.0, 3.0], head=[-3.0, -9.0, -2.0],
          handR=arm(4.0, 24.0, 22.0, 6.0, shrug=0.3), blade=blade_down(54.0, 0.10), handL=_l(8.0, 24.0, 36.0, 10.0, 0.5))
_h_2 = P_(hip=[-0.070, -0.055, 0.015], hip_rot=[-4.0, -2.0, 1.5], spine=[-10.0, -8.0, 3.0], head=[-4.0, 6.0, -3.0],
          handR=arm(6.0, 26.0, 26.0, 6.0, shrug=0.3), blade=blade_down(60.0, 0.12), handL=_l(12.0, 26.0, 42.0, 10.0, 0.5))
_h_3 = P_(hip=[0.008, -0.018, 0.0], hip_rot=[1.0, 2.5, 0.0], spine=[3.0, 4.0, -0.5], head=[1.0, -5.0, 0.0])
HIT = [(0.0, stand(), "s"), (0.10, _h_1, "out"), (0.22, _h_2, "s"), (0.47, _h_3, "s"), (22 / FPS, stand(), "s")]

# Deitado, a perna aponta para a frente: o joelho tem de dobrar para CIMA (em pe, o mesmo alvo da "para a frente").
# ---- Death: o golpe joga o peito para tras, os joelhos cedem, senta e deita de costas, com os bracos abertos no
# chao. Serve para qualquer classe.
_x_1 = P_(hip=[-0.060, -0.030, 0.0], hip_rot=[0.0, -4.0, 0.0], spine=[-5.0, -16.0, 3.0], head=[0.0, 16.0, 0.0],
          handR=arm(-10.0, 30.0, 30.0, 0.0, shrug=0.4), blade=blade_down(40.0, 0.30), handL=_l(-8.0, 30.0, 36.0, 4.0, 0.2))
_x_2 = P_(hip=[-0.200, -0.260, 0.010], hip_rot=[0.0, -18.0, 0.0], spine=[0.0, -14.0, 3.0], head=[0.0, 22.0, 0.0],
          handR=arm(-6.0, 52.0, 30.0, 0.0, shrug=0.4), blade=[0.30, 0.10, 0.95], handL=_l(-4.0, 52.0, 34.0, 4.0, 0.1),
          footL={"strike": 10.0, "knee": [0.6, 1.0, 0.12]}, footR={"strike": 8.0, "knee": [0.6, 1.0, 0.12]})
_x_3 = P_(hip=[-0.520, -1.045, 0.0], hip_rot=[0.0, -38.0, 0.0], spine=[0.0, -14.0, 0.0], head=[0.0, 30.0, 0.0],
          handR=arm(26.0, 68.0, 30.0, 0.0, shrug=0.3), blade=[0.40, 0.45, 0.80], handL=_l(24.0, 68.0, 32.0, 4.0, 0.1),
          footL={"pos": [0.08, 0.0, 0.03], "strike": 38.0, "knee": [0.6, 1.0, 0.12]}, footR={"pos": [0.12, 0.0, 0.03], "strike": 34.0, "knee": [0.6, 1.0, 0.12]})
_x_4 = P_(hip=[-0.640, -1.070, 0.0], hip_rot=[0.0, -82.0, 0.0], spine=[0.0, -6.0, 2.0], head=[0.0, 78.0, 0.0],
          armR=((-0.20, -0.49, 0.85), (0.19, -0.33, 0.93)), blade=[0.04, 0.34, 0.94],
          armL=((-0.20, -0.49, 0.85), (0.19, -0.33, 0.93)), handL={"fist": 0.15},
          footL={"pos": [0.55, 0.0, 0.05], "strike": 62.0, "yaw": 14.0, "knee": [0.6, 1.0, 0.12]}, footR={"pos": [0.58, 0.0, 0.06], "strike": 58.0, "yaw": 18.0, "knee": [0.6, 1.0, 0.12]})
_x_5 = edit(_x_4, hip=[-0.640, -1.050, 0.0], hip_rot=[0.0, -79.0, 0.0], spine=[0.0, -4.0, 2.0], head=[0.0, 68.0, 3.0],
            armR=((-0.16, -0.49, 0.86), (0.25, -0.31, 0.92)))
_x_6 = edit(_x_4, hip=[-0.640, -1.075, 0.0], hip_rot=[0.0, -83.0, 0.0], spine=[0.0, -5.0, 2.0], head=[-8.0, 86.0, 4.0],
            footL={"pos": [0.59, 0.0, 0.07], "strike": 64.0, "yaw": 22.0}, footR={"pos": [0.61, 0.0, 0.08], "strike": 60.0, "yaw": 26.0})
# Cai como gente cai: os joelhos cedem e o corpo vai para tras de uma vez (os bracos abrem para os lados, nao vao
# para a frente), sem parar agachado antes de deitar.
DEATH = [(0.0, stand(), "s"), (0.18, _x_1, "out"), (0.50, _x_2, "in"), (0.86, _x_3, "in"), (1.22, _x_4, "lin"), (1.36, _x_5, "out"),
         (1.58, _x_6, "s"), (70 / FPS, _x_6, "lin")]


# ================================================================================================ por tipo de arma
# Rodada de 2026-12-07 (videos do Diretor da mesma data, so para olhar): conjuntos de clipes por tipo de arma.
#   Dual = uma espada em cada mao;  2H = espadao de duas maos (lamina em pe, aprovado pelo Diretor em 2026-12-07).
# Pernas, quadril, coluna e cabeca de IdleX/WalkX/RunX sao EXATAMENTE os de Idle/Walk/Run (o Dark Knight e a base de
# movimento de todas as classes): as funcoes abaixo chamam idle/walk/run e trocam so bracos, maos e armas.
# Mao esquerda armada: "bladeL" (mesma convencao de "blade": frente, cima, para fora) e handL com grip="1h" (dedos
# fechados no cabo). Espadao: handR e handL com grip="2h"; handL com two_hand=True vai para o cabo da arma da direita
# (rig._two_hand_left), abaixo da mao direita: nao tem alvo proprio, so o rumo do cotovelo (pole).

def _blade_out(fwd, out, down=1.0):
    """Lamina para o chao, fwd graus a frente da vertical e out graus para fora (espaco do peito)."""
    f, o = math.radians(fwd), math.radians(out)
    return [float(x) for x in unit(np.array([math.sin(f), -math.cos(f) * math.cos(o) * down, math.cos(f) * math.sin(o)]))]


# ---------------------------------------------------------------------------------------------- duas espadas
# Em pe: os dois bracos como o braco da arma do parado base (perto do corpo, cotovelo um pouco dobrado), as duas
# laminas para o chao, a frente do pe e abertas para fora (video: pontas para o chao, abertas).
DUAL_ARM = (-6.0, 19.5, 16.0, 6.0)
DUAL_BLADE = (30.0, 26.0)            # graus a frente da vertical, graus para fora


def _dual_hands(P, swR, outR, flexR, swL, outL, flexL, rot=6.0, bladeR=DUAL_BLADE, bladeL=DUAL_BLADE, **extra):
    P["handR"] = arm(swR, outR, flexR, rot, shrug=0.0, **extra)
    P["handL"] = arm(swL, outL, flexL, rot, shrug=0.0, grip="1h", **extra)
    P["blade"] = _blade_out(*bladeR)
    P["bladeL"] = _blade_out(*bladeL)
    return P


def stand_dual():
    return _dual_hands(stand(), *DUAL_ARM[:3], *DUAL_ARM[:3], rot=DUAL_ARM[3])


def idle_dual(t, length=6.0):
    """idle() com as duas maos armadas: respiracao e troca de peso iguais (vem de idle); os bracos seguem a respiracao
    e o peso como o braco da arma do parado base, cada um do seu lado; as pontas balancam um pouco."""
    P = idle(t, length)
    w = 2 * math.pi * t / length
    br2 = math.sin(3 * w - 0.9)
    inh = 0.5 + 0.5 * br2
    sw2 = _hold(math.sin(w - 0.7), 1.6)
    wob = math.sin(2 * w + 1.1)
    wob2 = math.sin(2 * w + 2.3)
    up = 1.0 + 6.0 * inh
    a = DUAL_ARM
    P["handR"] = arm(a[0] + 0.6 * br2 - 1.5 * sw2, a[1] - 0.4 * inh, a[2] + 1.2 * br2 + 2.0 * wob, a[3], shrug=0.0, clav_up=up)
    P["handL"] = arm(a[0] + 0.6 * br2 + 1.5 * sw2, a[1] - 0.4 * inh, a[2] + 1.2 * br2 + 2.0 * wob2, a[3], shrug=0.0, clav_up=up, grip="1h")
    P["blade"] = _blade_out(DUAL_BLADE[0] + 1.0 * sw2 + 2.6 * wob, DUAL_BLADE[1] + 2.0 * math.sin(2 * w + 2.6))
    P["bladeL"] = _blade_out(DUAL_BLADE[0] - 1.0 * sw2 + 2.6 * wob2, DUAL_BLADE[1] + 2.0 * math.sin(2 * w + 0.4))
    return P


# andando: os dois bracos balancam como o braco da arma do andar base (cada um em oposicao a sua perna)
WALK_DUAL = dict(sw=(-3.0, 11.0), out=(20.0, 1.7), flex=(22.0, 8.0), rot=6.0, blade=(34.0, 8.0), blade_out=26.0)
WALK_DUAL["flex"] = _elbow_looser(WALK_DUAL["flex"], 1.0, "elbow_dual")
# Correndo (escolhido pelo Diretor em 2026-12-08, opcao "C", refeita no mesmo dia: "as duas na mesma posicao", "retas",
# "com leves movimentos"; videos 233838, 233829 e 233848, so referencia): as duas maos dos lados do corpo, espelhadas,
# na altura da cintura, cotovelos dobrados, as duas laminas para a frente e para cima (~39 graus acima da horizontal),
# abertura pequena e igual, o mesmo giro no proprio eixo. Sem "left" o braco esquerdo e o espelho do direito.
# Balanco LEVE: o tronco e o da corrida base (giro inteiro do peito, regra "o Dark Knight e a base de movimento"); os
# bracos giram ao contrario nos ombros (counter = fracao do giro do peito) e as laminas ficam no rumo, nao no peito; o
# movimento vem dos ombros (os da marcha base), do vai e vem dos ombros com o peito e de um pequeno atraso da lamina
# (blade_lag, s). As duas laminas ficam na MESMA posicao (espelhada) em cada quadro ("as armas na mesma posicao"):
# counter_roll tira tambem o tombo do peito dos bracos e das laminas, o balanco da lamina (swing_step) e igual nas
# duas, uma vez por passo; o que alterna e so a altura e o avanco das maos, que vem dos ombros. "twist" (opcional) ainda reduz o giro do peito sobre a bacia. O vetor da lamina e no espaco do peito, que
# na corrida vai inclinado ~29 graus para a frente; com a pegada de punho a lamina sai de lado do punho: para ir para
# cima o antebraco tem de ir para a frente (por isso as maos a frente do quadril).
RUN_DUAL = dict(sw=(18.0, 0.0), out=(23.0, 1.0), flex=(88.0, 0.0), rot=5.0, vec=(0.41, 0.91, 0.04), swing=2.0, blade_lag=0.04,
                counter=1.0, counter_roll=0.8, swing_step=True)


def _gait_dual(P, w, T, ph, g, clav=(0.0, 0.0)):
    a = math.cos(w - ph - 2 * math.pi * ARM_LAG / T)
    mid = 1.0 - a * a
    gl = dict(g, **g.get("left", {}))   # braco esquerdo com valores proprios (sem "left" e o espelho do direito)
    cR, cL = _clav(w, T, ph, clav)      # ombros da marcha (os mesmos da base); a mao vai junto (alvo medido do ombro)
    P["handR"] = arm(g["sw"][0] + g["sw"][1] * a, g["out"][0] + g["out"][1] * mid, g["flex"][0] + g["flex"][1] * a, g["rot"], shrug=0.0, back_max=40.0, clav_up=cR)
    P["handL"] = arm(gl["sw"][0] - gl["sw"][1] * a, gl["out"][0] + gl["out"][1] * mid, gl["flex"][0] - gl["flex"][1] * a, gl["rot"], shrug=0.0, back_max=40.0, grip="1h", clav_up=cL)
    if "twist" in g:                     # o peito gira menos sobre a bacia
        P["spine"] = [P["spine"][0] * g["twist"]] + list(P["spine"][1:])
    if "vec" in g:                       # lamina dada por direcao (corrida): balanca em volta do eixo lateral
        v = np.array(g["vec"], float)
        vl = np.array(gl["vec"], float)
        if g.get("swing_step"):          # as duas juntas, uma vez por passo (sobe e desce com o corpo)
            b = math.cos(2 * (w - ph - 2 * math.pi * (ARM_LAG + g.get("blade_lag", 0.0)) / T))
            P["blade"] = [float(x) for x in rot([0, 0, 1], -g["swing"] * b) @ v]
            P["bladeL"] = [float(x) for x in rot([0, 0, 1], -gl["swing"] * b) @ vl]
        else:                            # alternadas, com o braco
            b = math.cos(w - ph - 2 * math.pi * (ARM_LAG + g.get("blade_lag", 0.0)) / T)   # a ponta vem um nada depois da mao
            P["blade"] = [float(x) for x in rot([0, 0, 1], -g["swing"] * b) @ v]
            P["bladeL"] = [float(x) for x in rot([0, 0, 1], gl["swing"] * b) @ vl]
    else:
        P["blade"] = _blade_out(g["blade"][0] + g["blade"][1] * a, g["blade_out"])
        P["bladeL"] = _blade_out(g["blade"][0] - g["blade"][1] * a, g["blade_out"])
    if g.get("counter"):
        _counter_yaw(P, g["counter"], g.get("counter_roll", 0.0))
    return P


_MIR = np.diag([1.0, 1.0, -1.0])


def _counter_yaw(P, k, kr=0.0):
    """Bracos e laminas no rumo, nao no peito: o peito gira com a corrida (o mesmo da base) e os bracos giram ao
    contrario nos ombros a fracao k desse giro (1 = mao e lamina ficam no rumo; os ombros vao e vem com o peito).
    Tudo que esta no espaco do peito (alvo da mao, cotovelo, braco/antebraco, lamina) gira pelo mesmo R. kr faz o mesmo
    com o tombo do peito (com k = kr = 1 sobra so a inclinacao para a frente, que e igual dos dois lados)."""
    hr, sp = P["hip_rot"], P["spine"]
    C = ypr(hr) @ ypr(sp)
    Ck = ypr([hr[0] * (1 - k), hr[1], hr[2] * (1 - kr)]) @ ypr([sp[0] * (1 - k), sp[1], sp[2] * (1 - kr)])
    R = C.T @ Ck
    for side, key in (("R", "blade"), ("L", "bladeL")):
        Rs = R if side == "R" else _MIR @ R @ _MIR       # a mao esquerda e escrita no espelho da direita
        H = dict(P["hand" + side])
        for f in ("pos", "pole"):
            H[f] = [float(x) for x in Rs @ np.array(H[f], float)]
        if "uf" in H:
            H["uf"] = [float(x) for x in Rs @ np.array(H["uf"][:3])] + [float(x) for x in Rs @ np.array(H["uf"][3:])]
        P["hand" + side] = H
        P[key] = [float(x) for x in Rs @ np.array(P[key], float)]


def walk_dual(t, leg_len=0.47, rig=None):
    P = walk(t, leg_len, rig)
    T = WALK["length"]
    return _gait_dual(P, 2 * math.pi * ((t / T) % 1.0), T, _leg_phase(WALK, _stride(WALK, WALK_CLIP_SPEED, leg_len)), WALK_DUAL, WALK_CLAV)


def run_dual(t, leg_len=0.47):
    P = run(t, leg_len)
    T = RUN["length"]
    return _gait_dual(P, 2 * math.pi * ((t / T) % 1.0), T, _leg_phase(RUN, _stride(RUN, RUN_CLIP_SPEED, leg_len)), RUN_DUAL, RUN_CLAV)


def PD_(**changes):
    """A pose em pe das duas espadas com os campos trocados."""
    return edit(stand_dual(), **changes)


def _lg(sw, out, flex, rotn, **extra):
    extra.setdefault("shrug", 0.0)
    return arm(sw, out, flex, rotn, grip="1h", **extra)


# ---- AttackDual: as duas espadas sobem para tras e ficam erguidas sobre os ombros, descem juntas pela frente (a
# lamina direita passa pelo alvo aos 32% = 0,256 s) e o golpe SEGURA com o tronco dobrado para a frente,
# os dois bracos e as duas espadas estendidos para a frente e para baixo, na direcao do monstro. Pes no chao.
_da_lift = PD_(hip=[-0.010, -0.010, 0.0], spine=[0.0, -2.0, 0.0], head=[0.0, -1.0, 0.0],
               handR=arm(60.0, 24.0, 95.0, -10.0, shrug=0.2), blade=[0.30, 0.90, 0.30],
               handL=_lg(60.0, 24.0, 95.0, -10.0, shrug=0.2), bladeL=[0.30, 0.90, 0.30])
_da_wind = PD_(hip=[-0.030, -0.012, 0.0], hip_rot=[0.0, -1.0, 0.0], spine=[0.0, -7.0, 0.0], head=[0.0, 2.0, 0.0],
               handR=arm(125.0, 26.0, 60.0, -25.0, shrug=0.5), blade=[-0.61, 0.61, 0.51],
               handL=_lg(125.0, 26.0, 60.0, -25.0, shrug=0.5), bladeL=[-0.61, 0.61, 0.51])
_da_mid = PD_(hip=[0.0, -0.025, 0.0], hip_rot=[0.0, 4.0, 0.0], spine=[0.0, 6.0, 0.0], head=[0.0, -2.0, 0.0],
              handR=arm(125.0, 14.0, 40.0, -5.0, shrug=0.4), blade=[0.20, 0.95, 0.20],
              handL=_lg(120.0, 18.0, 45.0, -5.0, shrug=0.4), bladeL=[0.10, 0.95, 0.30])
_da_hit = PD_(hip=[0.020, -0.030, 0.0], hip_rot=[0.0, 10.0, 0.0], spine=[0.0, 16.0, 0.0], head=[0.0, -4.0, 0.0],
              handR=arm(88.0, 10.0, 14.0, 0.0, shrug=0.3), blade=[0.95, 0.10, 0.10],
              handL=_lg(84.0, 12.0, 16.0, 0.0, shrug=0.3), bladeL=[0.95, 0.10, 0.10])
_da_end = PD_(hip=[0.020, -0.040, 0.0], hip_rot=[0.0, 24.0, 0.0], spine=[2.0, 30.0, 0.0], head=[0.0, -16.0, 0.0],
              handR=arm(92.0, 14.0, 16.0, -10.0, shrug=0.2), blade_w=[0.90, -0.42, 0.05],
              handL=_lg(76.0, 12.0, 16.0, -10.0, shrug=0.2), bladeL_w=[0.71, -0.70, -0.05])
_da_pass = _over(_da_hit, _da_end, 1.12)
_da_set = edit(_da_end, hip=[0.022, -0.045, 0.0], spine=[2.0, 31.5, 0.0], head=[0.0, -16.5, 0.0],
               handR=arm(90.0, 14.0, 17.0, -10.0, shrug=0.2), blade_w=[0.89, -0.45, 0.05],
               handL=_lg(74.0, 12.0, 17.0, -10.0, shrug=0.2), bladeL_w=[0.69, -0.72, -0.05])
_da_rel = edit(_da_end, hip=[0.018, -0.038, 0.0], spine=[2.0, 29.0, 0.0])
_da_back = edit(mix(_da_rel, stand_dual(), 0.6), handR=arm(18.0, 22.0, 30.0, 6.0, shrug=0.0), blade=_blade_out(40.0, 24.0))
ATTACK_DUAL = [(0.0, stand_dual(), "s"), (0.09, _da_lift, "in"), (0.19, _da_wind, "out"), (0.225, _da_mid, "in"), (0.256, _da_hit, "lin"),
               (0.30, _da_pass, "out"), (0.37, _da_end, "s"), (0.46, _da_set, "s"), (0.57, _da_rel, "s"), (0.70, _da_back, "s"), (0.80, stand_dual(), "out")]

# ---- AttackDual2: estocada com a espada direita na horizontal e meio passo a frente (o joelho da frente dobra); a
# ponta chega ao alvo aos 32% = 0,256 s e a pose SEGURA. As duas espadas estocam juntas, paralelas e para a frente
# (ombros quase de frente: o tronco gira so 6 graus, senao o braco esquerdo fica para tras).
_dt_wind = PD_(hip=[-0.060, -0.030, 0.010], hip_rot=[-14.0, 1.0, 0.0], spine=[-22.0, 2.0, 2.0], head=[6.0, -3.0, 0.0],
               handR=arm(-30.0, 22.0, 95.0, 0.0, shrug=0.0), blade_w=[0.99, 0.08, 0.05],
               handL=_lg(-30.0, 22.0, 95.0, 0.0), bladeL_w=[0.99, 0.08, -0.05],
               footL={"pos": [0.04, 0.050, 0.0], "pitch": 6.0, "toe_flat": 0.0})
_dt_step = PD_(hip=[0.060, -0.050, 0.0], hip_rot=[-4.0, 5.0, 0.0], spine=[-6.0, 8.0, 0.0], head=[3.0, -4.0, 0.0],
               handR=arm(-4.0, 22.0, 76.0, 0.0, shrug=0.0), blade_w=[1.0, 0.06, 0.02],
               handL=_lg(-4.0, 22.0, 76.0, 0.0), bladeL_w=[1.0, 0.06, -0.02],
               footL={"pos": [0.30, 0.030, 0.0], "strike": 10.0}, footR={"lift": 12.0})
_dt_hit = PD_(hip=[0.090, -0.035, 0.0], hip_rot=[2.0, 8.0, 0.0], spine=[4.0, 12.0, 0.0], head=[1.0, -6.0, 0.0],
              armR=((0.93, -0.15, 0.33), (0.99, 0.05, 0.10)), blade_w=[1.0, 0.10, -0.03],
              armL=((0.90, -0.30, 0.31), (0.96, -0.22, 0.10)), bladeL_w=[0.94, -0.26, 0.05],
              footL={"pos": [0.18, 0.0, 0.0]}, footR={"lift": 4.0})
_dt_set = edit(_dt_hit, hip=[0.096, -0.038, 0.0], spine=[5.0, 13.0, 0.0], armR=((0.94, -0.14, 0.31), (0.99, 0.04, 0.10)),
               armL=((0.91, -0.29, 0.30), (0.96, -0.23, 0.10)))
_dt_rel = edit(_dt_hit, hip=[0.090, -0.036, 0.0], spine=[4.0, 12.0, 0.0])
_dt_back = PD_(hip=[0.050, -0.050, 0.0], hip_rot=[2.0, 4.0, 0.0], spine=[6.0, 5.0, 0.0],
               handR=arm(8.0, 23.5, 40.0, 6.0, shrug=0.0), blade=_blade_out(60.0, 20.0),
               footL={"pos": [0.20, 0.050, 0.0], "pitch": 4.0, "toe_flat": 0.0}, footR={"lift": 6.0})
ATTACK_DUAL2 = [(0.0, stand_dual(), "s"), (0.15, _dt_wind, "out"), (0.205, _dt_step, "lin"), (0.256, _dt_hit, "lin"), (0.295, _over(_dt_hit, _dt_set, 1.6), "out"),
                (0.36, _dt_set, "s"), (0.56, _dt_rel, "s"), (0.68, _dt_back, "s"), (0.80, stand_dual(), "out")]


# ---------------------------------------------------------------------------------------------- espadao (2 maos)
# Em pe: as duas maos juntas no cabo a altura do peito, do lado direito da frente do corpo, lamina em pe com a ponta
# acima da cabeca (video do Diretor; aprovado em 2026-12-07). A mao direita fica do lado da guarda; a esquerda abaixo.
# O braco direito e escrito por armR (rumo do braco e do antebraco no peito); o esquerdo so diz para onde o cotovelo vai.
TWO_U = (0.25, -0.92, 0.30)          # braco direito: para baixo, um pouco a frente e para fora
TWO_F = (0.80, 0.50, -0.30)          # antebraco: para a frente, para cima e um pouco para dentro
TWO_BLADE = [0.06, 1.0, 0.20]        # lamina em pe (peito), um pouco para fora: a ponta passa ao lado da cabeca
TWO_POLE_L = [0.10, -1.0, 0.35]      # cotovelo esquerdo para baixo e para fora


def _two(P, u=TWO_U, f=TWO_F, blade=TWO_BLADE, poleL=TWO_POLE_L, **extra):
    P = edit(P, armR=(u, f), handR={"grip": "2h", "shrug": extra.pop("shrug", 0.0)})
    P["blade"] = [float(x) for x in blade]
    P.pop("blade_w", None)
    P["handL"] = {"two_hand": True, "grip": "2h", "pole": list(poleL), "pos": [0.3, -0.5, 0.0], "shrug": 0.0}
    P.update(extra)
    return P


def stand_2h():
    return _two(stand())


def idle_2h(t, length=6.0):
    """idle() com o espadao em pe: as maos sobem e descem um nada com a respiracao e a ponta balanca devagar."""
    P = idle(t, length)
    w = 2 * math.pi * t / length
    br2 = math.sin(3 * w - 0.9)
    wob = math.sin(2 * w + 1.1)
    u = rot([0, 0, 1], 1.2 * br2) @ np.array(TWO_U)
    f = rot([0, 0, 1], 1.5 * br2 + 1.0 * wob) @ np.array(TWO_F)
    b = rot([1, 0, 0], 2.0 * wob) @ np.array(TWO_BLADE)
    return _two(P, u, f, b)


# andando e correndo: o espadao fica em pe nas maos (video), so balanca um pouco com o passo (o peito ja gira com a bacia)
def walk_2h(t, leg_len=0.47, rig=None):
    P = walk(t, leg_len, rig)
    P["handR"].pop("clav_up", None)      # espadao: as duas maos no cabo, os ombros nao alternam (fica de fora por ora)
    T = WALK["length"]
    w = 2 * math.pi * ((t / T) % 1.0)
    c2 = math.cos(2 * w - 0.6)
    f = rot([0, 0, 1], 3.0 * c2) @ np.array(TWO_F)
    b = rot([1, 0, 0], 2.5 * math.sin(w)) @ rot([0, 0, 1], -2.0 * c2) @ np.array(TWO_BLADE)
    return _two(P, TWO_U, f, b)


RUN_2H_BACK = 24.0                  # graus que a lamina inclina para tras no peito: com o tronco a ~21 graus, fica em pe no mundo
RUN_2H_FORE = 18.0                  # o antebraco sobe junto, para o punho nao ficar no limite


def run_2h(t, leg_len=0.47):
    P = run(t, leg_len)
    P["handR"].pop("clav_up", None)      # espadao: as duas maos no cabo, os ombros nao alternam (fica de fora por ora)
    T = RUN["length"]
    w = 2 * math.pi * ((t / T) % 1.0)
    c2 = math.cos(2 * w - 0.6)
    # correndo o tronco inclina ~20 graus: a lamina inclina um pouco para tras no peito para ficar quase em pe no mundo
    f = rot([0, 0, 1], RUN_2H_FORE + 4.0 * c2) @ np.array(TWO_F)
    b = rot([1, 0, 0], 3.0 * math.sin(w)) @ rot([0, 0, 1], RUN_2H_BACK - 3.0 * c2) @ np.array(TWO_BLADE)
    return _two(P, TWO_U, f, b)


# Nos golpes do espadao a mao direita e posta pelo lugar (cm do jogo a partir do ombro direito, espaco do personagem:
# frente, cima, direita) e o cotovelo se ajeita a lamina pedida; a esquerda vai junto no cabo.
ARM_CM = 45.4                        # braco (ombro ao punho) do Dark Knight no jogo


def _two_w(P, hand, blade_w, poleL=TWO_POLE_L, shrug=0.0):
    P = edit(P, handR={"pos_w": [h / ARM_CM for h in hand], "grip": "2h", "shrug": shrug}, blade_w=[float(x) for x in blade_w])
    P["handL"] = {"two_hand": True, "grip": "2h", "pole": list(poleL), "pos": [0.3, -0.5, 0.0], "shrug": 0.0}
    return P


# ---- Attack2H: de cima ate o chao. Sobe o espadao para o alto em diagonal sobre a cabeca, segura um instante, desce
# pela frente com o corpo abaixando (a lamina passa pelo alvo aos 32% = 0,32 s), SEGURA com a ponta no chao e volta
# para a lamina em pe. Pes no chao: o corpo abaixa dobrando os joelhos e inclinando o tronco.
_2a_lift = _two_w(P_(hip=[-0.010, -0.010, 0.0], spine=[-4.0, -3.0, 0.0], head=[0.0, 2.0, 0.0]),
                  (30.0, 0.0, -10.0), (0.05, 0.97, 0.22), shrug=0.3)
_2a_top = _two_w(P_(hip=[-0.030, -0.006, 0.0], hip_rot=[0.0, -2.0, 0.0], spine=[-6.0, -7.0, 0.0], head=[0.0, 5.0, 0.0]),
                 (4.0, 28.0, -24.0), (-0.65, 0.60, 0.30), shrug=0.5)
_2a_hold = edit(_2a_top, hip=[-0.034, -0.010, 0.0], spine=[-6.0, -8.0, 0.0])
_2a_hit = _two_w(P_(hip=[0.020, -0.050, 0.0], hip_rot=[0.0, 10.0, 0.0], spine=[0.0, 14.0, 0.0], head=[0.0, -6.0, 0.0]),
                 (26.0, -20.0, -12.0), (0.95, 0.20, 0.20), shrug=0.3)
_2a_end = _two_w(P_(hip=[0.050, -0.045, 0.0], hip_rot=[0.0, 20.0, 0.0], spine=[0.0, 28.0, 0.0], head=[0.0, -18.0, 0.0]),
                 (14.0, -42.0, -6.0), (0.68, -0.72, -0.15), shrug=0.1)
_2a_pass = _over(_2a_hit, _2a_end, 1.03)
_2a_set = edit(_2a_end, hip=[0.052, -0.048, 0.0], spine=[0.0, 29.5, 0.0])
_2a_rel = edit(_2a_end, hip=[0.048, -0.043, 0.0], spine=[0.0, 27.0, 0.0])
_2a_back = _two_w(P_(hip=[0.015, -0.040, 0.0], hip_rot=[0.0, 6.0, 0.0], spine=[0.0, 6.0, 0.0], head=[0.0, -5.0, 0.0]),
                  (32.0, -14.0, -4.0), (0.55, 0.83, 0.05))
ATTACK_2H = [(0.0, stand_2h(), "s"), (0.11, _2a_lift, "in"), (0.21, _2a_top, "out"), (0.255, _2a_hold, "s"), (0.32, _2a_hit, "in"),
             (0.36, _2a_pass, "out"), (0.42, _2a_end, "s"), (0.55, _2a_set, "s"), (0.68, _2a_rel, "s"), (0.84, _2a_back, "s"), (1.0, stand_2h(), "out")]

# ---- Attack2H2: varrida baixa e horizontal da direita para a esquerda, com giro do tronco: o espadao desce para o
# lado direito, passa pela frente na altura do quadril (aos 32% = 0,32 s) e SEGURA do lado esquerdo; volta em pe.
_2b_wind = _two_w(P_(hip=[-0.010, -0.050, 0.010], hip_rot=[-12.0, 4.0, 0.0], spine=[-28.0, 8.0, 2.0], head=[12.0, -6.0, 0.0]),
                  (28.0, -34.0, 10.0), (-0.55, 0.0, 0.83))
_2b_pre = _two_w(P_(hip=[-0.004, -0.020, 0.004], hip_rot=[-5.0, 2.0, 0.0], spine=[-11.0, 3.0, 1.0], head=[5.0, -2.0, 0.0]),
                 (32.0, -20.0, 8.0), (-0.20, 0.60, 0.77))      # as maos saem PARA A FRENTE antes de descer (antebraco fora da barriga)
_2b_mid = _two_w(P_(hip=[0.010, -0.070, 0.0], hip_rot=[-6.0, 6.0, 0.0], spine=[-12.0, 10.0, 1.0], head=[6.0, -8.0, 0.0]),
                 (26.0, -30.0, 8.0), (0.60, -0.15, 0.78))
_2b_hit = _two_w(P_(hip=[0.030, -0.050, 0.0], hip_rot=[2.0, 8.0, 0.0], spine=[4.0, 12.0, 0.0], head=[0.0, -9.0, 0.0]),
                 (28.0, -28.0, -12.0), (0.97, -0.15, -0.15))
_2b_end = _two_w(P_(hip=[0.040, -0.045, -0.010], hip_rot=[8.0, 9.0, 0.0], spine=[22.0, 12.0, -2.0], head=[-8.0, -9.0, 0.0]),
                 (18.0, -28.0, -30.0), (0.55, -0.15, -0.82))
_2b_pass = _over(_2b_hit, _2b_end, 1.10)
_2b_set = edit(_2b_end, hip=[0.042, -0.048, -0.012], spine=[23.5, 12.5, -2.0])
_2b_rel = edit(_2b_end, hip=[0.038, -0.043, -0.010], spine=[21.0, 11.5, -2.0])
_2b_back = _two_w(P_(hip=[0.015, -0.030, 0.0], hip_rot=[4.0, 4.0, 0.0], spine=[10.0, 5.0, 0.0], head=[-3.0, -4.0, 0.0]),
                  (30.0, -8.0, -10.0), (0.45, 0.80, 0.0))
ATTACK_2H2 = [(0.0, stand_2h(), "s"), (0.08, _2b_pre, "in"), (0.18, _2b_wind, "out"), (0.255, _2b_mid, "in"), (0.32, _2b_hit, "lin"), (0.36, _2b_pass, "out"),
              (0.42, _2b_end, "s"), (0.55, _2b_set, "s"), (0.68, _2b_rel, "s"), (0.84, _2b_back, "s"), (1.0, stand_2h(), "out")]

# ---- SkillSlash2H (Corte com espadao, variante para as posturas #179; NAO entra hoje. DEC-172): corte pesado em diagonal do ombro
# ESQUERDO ate o lado direito do joelho (o Attack2H desce reto por cima e o Attack2H2 varre baixo da direita para a
# esquerda). O espadao sobe por cima do ombro esquerdo com o peito virado para a esquerda, desce cruzando a frente (a
# lamina passa pelo alvo aos 32% = 0,32 s) com meio passo do pe direito e SEGURA embaixo, a direita; volta em pe.
_c_pre = _two_w(P_(hip=[-0.010, -0.010, 0.0], spine=[-4.0, -3.0, 0.0], head=[0.0, 2.0, 0.0]),
                (30.0, 0.0, -10.0), (0.05, 0.97, 0.22), shrug=0.3)
_c_wind = _two_w(P_(hip=[-0.030, -0.020, 0.010], hip_rot=[10.0, -2.0, 0.0], spine=[28.0, -6.0, 0.0], head=[-22.0, 4.0, 0.0], footR=_F_UP),
                 (12.0, 24.0, -30.0), (-0.15, 0.80, -0.58), shrug=0.5)
_c_mid = _two_w(P_(hip=[0.030, -0.050, 0.0], hip_rot=[4.0, 4.0, 0.0], spine=[10.0, 8.0, 0.0], head=[-8.0, -4.0, 0.0], footR=_F_GO),
                (30.0, 6.0, -22.0), (0.60, 0.45, -0.66), shrug=0.3)
_c_hit = _two_w(P_(hip=[0.080, -0.070, 0.0], hip_rot=[-2.0, 8.0, 0.0], spine=[-6.0, 14.0, 0.0], head=[2.0, -8.0, 0.0],
                   footR=_F_LAND, footL={"lift": 5.0, "yaw": -4.0}),
                (36.0, -16.0, 0.0), (0.92, -0.10, 0.38))
_c_end = _two_w(P_(hip=[0.110, -0.080, -0.010], hip_rot=[-8.0, 10.0, 0.0], spine=[-26.0, 18.0, 0.0], head=[12.0, -10.0, 0.0],
                   footR=_F_DOWN, footL={"lift": 10.0, "yaw": -8.0}),
                (20.0, -32.0, 14.0), (0.55, -0.40, 0.73), shrug=0.1)
_c_pass = _over(_c_hit, _c_end, 1.06)
_c_set = edit(_c_end, hip=[0.114, -0.085, -0.012], spine=[-27.5, 19.0, 0.0])
_c_rel = edit(_c_end, hip=[0.108, -0.078, -0.010], spine=[-25.0, 17.0, 0.0])
_c_back = _two_w(P_(hip=[0.030, -0.030, 0.0], hip_rot=[-2.0, 4.0, 0.0], spine=[-6.0, 5.0, 0.0], head=[2.0, -4.0, 0.0],
                    footR=_F_BACK, footL={"lift": 4.0, "yaw": -3.0}),
                 (32.0, -12.0, -6.0), (0.45, 0.85, 0.10))
SKILL_SLASH_2H = [(0.0, stand_2h(), "s"), (0.09, _c_pre, "in"), (0.20, _c_wind, "out"), (0.26, _c_mid, "in"), (0.32, _c_hit, "lin"),
               (0.40, _c_end, "out"), (0.55, _c_set, "s"), (0.68, _c_rel, "s"), (0.84, _c_back, "s"), (1.0, stand_2h(), "out")]


# ---- SkillImpale2H (Empalar com haste: lanca e foice, DEC-172; variante para as posturas #179, NAO entra hoje): as duas maos na haste, a esquerda escorrega para
# tras ao longo dela (as maos se afastam, como se segura uma lanca), a ponta deita para a frente na altura da
# cintura com o peito virado para a esquerda, e a lanca vai a frente reta com meio passo do pe esquerdo e as duas
# maos empurrando (a ponta chega ao alvo aos 32% = 0,288 s). Segura esticada e volta a haste em pe.
# A mao esquerda fica do lado do pe da haste (rig._two_hand_left): por isso e a direita que vai na frente.
POLE_SLIDE = 0.0                     # quanto a mao esquerda escorrega para tras na haste (modelo); ver nota acima


def _pole(P, hand, blade_w, slide, shrug=0.0):
    P = _two_w(P, hand, blade_w, shrug=shrug)
    P["handL"]["slide"] = float(slide)
    return P


def stand_pole():
    P = stand_2h()
    P["handL"]["slide"] = 0.0
    return P


_i_low = _pole(P_(hip=[-0.010, -0.020, 0.0], hip_rot=[4.0, 1.0, 0.0], spine=[6.0, 2.0, 0.0], head=[-5.0, -3.0, 0.0]),
               (26.0, -16.0, -4.0), (0.75, 0.65, 0.0), POLE_SLIDE * 0.5)
_i_pull = _pole(P_(hip=[-0.060, -0.045, 0.0], hip_rot=[6.0, 1.0, 0.0], spine=[12.0, 2.0, 0.0], head=[-16.0, -3.0, 0.0],
                   footL={"pos": [0.04, 0.040, 0.0], "pitch": 6.0, "toe_flat": 0.0}),
                (20.0, -26.0, 0.0), (0.95, 0.05, 0.30), POLE_SLIDE)
_i_hold = edit(_i_pull, hip=[-0.066, -0.050, 0.0], spine=[13.0, 2.0, 0.0])
_i_step = _pole(P_(hip=[0.080, -0.080, 0.0], hip_rot=[0.0, 5.0, 0.0], spine=[-2.0, 6.0, 0.0], head=[0.0, -4.0, 0.0],
                   footL={"pos": [0.26, 0.040, 0.0], "strike": 10.0}, footR={"lift": 12.0}),
                (24.0, -27.0, -8.0), (0.98, -0.05, 0.12), POLE_SLIDE)
_i_hit = _pole(P_(hip=[0.200, -0.120, 0.0], hip_rot=[-4.0, 8.0, 0.0], spine=[-8.0, 12.0, 0.0], head=[10.0, -5.0, 0.0],
                  footL={"pos": [0.38, 0.0, 0.0]}, footR={"lift": 24.0}),
               (35.0, -22.0, -9.0), (0.97, -0.12, -0.12), POLE_SLIDE)
_i_set = edit(_i_hit, hip=[0.210, -0.128, 0.0], spine=[-9.0, 13.0, 0.0])
_i_rel = edit(_i_hit, hip=[0.202, -0.122, 0.0], spine=[-8.0, 11.5, 0.0])
_i_back = _pole(P_(hip=[0.060, -0.050, 0.0], hip_rot=[0.0, 4.0, 0.0], spine=[0.0, 5.0, 0.0], head=[0.0, -4.0, 0.0],
                   footL={"pos": [0.18, 0.050, 0.0], "pitch": 4.0, "toe_flat": 0.0}, footR={"lift": 6.0}),
                (28.0, -14.0, -2.0), (0.70, 0.70, 0.0), POLE_SLIDE * 0.5)
SKILL_IMPALE_2H = [(0.0, stand_pole(), "s"), (0.07, _i_low, "in"), (0.15, _i_pull, "out"), (0.20, _i_hold, "s"), (0.245, _i_step, "s"),
                (0.288, _i_hit, "lin"), (0.32, _over(_i_step, _i_hit, 1.12), "out"), (0.40, _i_set, "s"), (0.60, _i_rel, "s"),
                (0.75, _i_back, "s"), (0.90, stand_pole(), "out")]


CLIPS = {
    "Idle": dict(length=6.0, pose=idle, loop=True),
    "Walk": dict(length=WALK["length"], pose=walk, loop=True, gait=True, rig=True),
    "Run": dict(length=RUN["length"], pose=run, loop=True, gait=True),
    "Hit": dict(length=22 / FPS, pose=clip_keys(HIT, {"head": 0.03}, "Hit")),
    "Death": dict(length=70 / FPS, pose=clip_keys(DEATH, None, "Death")),
    "Attack": dict(length=0.8, pose=clip_keys(ATTACK, LAG, "Attack")),
    "Attack2": dict(length=0.8, pose=clip_keys(ATTACK2, LAG, "Attack2")),
    "SkillDown": dict(length=26 / FPS, pose=clip_keys(SKILL_DOWN, LAG, "SkillDown")),
    "SkillThrust": dict(length=0.8, pose=clip_keys(SKILL_THRUST, LAG, "SkillThrust")),
    "SkillUp": dict(length=1.0, pose=clip_keys(SKILL_UP, LAG, "SkillUp")),
    "SkillSpin": dict(length=28 / FPS, pose=clip_keys(SKILL_SPIN, None, "SkillSpin")),
    "SkillSlash": dict(length=1.0, pose=clip_keys(SKILL_SLASH, LAG, "SkillSlash")),
    "Buff": dict(length=28 / FPS, pose=clip_keys(BUFF, {"head": 0.04}, "Buff")),
    # um clipe por habilidade (2026-12-08); AnimationRules.SkillClip e quem liga habilidade e clipe
    "SkillCyclone": dict(length=0.9, pose=clip_keys(SKILL_CYCLONE, LAG, "SkillCyclone")),
    "SkillRage": dict(length=1.2, pose=clip_keys(SKILL_RAGE, LAG, "SkillRage")),
    "SkillDeathStab": dict(length=1.0, pose=clip_keys(SKILL_DEATHSTAB, LAG, "SkillDeathStab")),
    "SkillImpale": dict(length=0.9, pose=clip_keys(SKILL_IMPALE, LAG, "SkillImpale")),
    # variantes de duas maos (espadao e haste), para quando as posturas (#179) entrarem no cliente: NAO entram hoje
    "SkillSlash2H": dict(length=1.0, pose=clip_keys(SKILL_SLASH_2H, {"head": 0.03}, "SkillSlash2H")),
    "SkillImpale2H": dict(length=0.9, pose=clip_keys(SKILL_IMPALE_2H, {"head": 0.03}, "SkillImpale2H")),
    "SkillDefense": dict(length=1.0, pose=clip_keys(SKILL_DEFENSE, {"head": 0.03}, "SkillDefense")),
    # por tipo de arma (nomes sao contrato com o cliente)
    "IdleDual": dict(length=6.0, pose=idle_dual, loop=True),
    "WalkDual": dict(length=WALK["length"], pose=walk_dual, loop=True, gait=True, rig=True),
    "RunDual": dict(length=RUN["length"], pose=run_dual, loop=True, gait=True),
    "AttackDual": dict(length=0.8, pose=clip_keys(ATTACK_DUAL, LAG, "AttackDual")),
    "AttackDual2": dict(length=0.8, pose=clip_keys(ATTACK_DUAL2, LAG, "AttackDual2")),
    "Idle2H": dict(length=6.0, pose=idle_2h, loop=True),
    "Walk2H": dict(length=WALK["length"], pose=walk_2h, loop=True, gait=True, rig=True),
    "Run2H": dict(length=RUN["length"], pose=run_2h, loop=True, gait=True),
    "Attack2H": dict(length=1.0, pose=clip_keys(ATTACK_2H, {"head": 0.03}, "Attack2H")),
    "Attack2H2": dict(length=1.0, pose=clip_keys(ATTACK_2H2, {"head": 0.03}, "Attack2H2")),
}
WEAPON_SETS = {"Dual": ("IdleDual", "WalkDual", "RunDual", "AttackDual", "AttackDual2"),
               "2H": ("Idle2H", "Walk2H", "Run2H", "Attack2H", "Attack2H2")}


if __name__ == "__main__":
    # quanto a lamina cedeu em cada pose-chave dos golpes:  python movimentos.py [clipe ...]
    import sys
    for name, rows in YIELDS.items():
        if len(sys.argv) > 1 and name not in sys.argv[1:]:
            continue
        print(name)
        for t, err, psi, bend, flex in rows:
            print("   %.3f s  lamina cede %5.1f   antebraco %6.1f   punho %4.1f   cotovelo %5.1f" % (t, err, psi, bend, flex))
