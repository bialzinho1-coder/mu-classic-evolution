# -*- coding: utf-8 -*-
"""Esqueleto de heroi com cinematica inversa, sem Blender (rodada 168).

Uma pose e descrita no espaco do personagem (X frente, Y cima, Z direita dele), em medidas relativas ao proprio
corpo (comprimento da perna, do braco), e o Rig acha o giro de cada osso para o esqueleto que receber. Por isso a mesma
descricao serve para qualquer heroi de esqueleto humanoide padrao (65 ossos "mixamorig"), esteja ele modelado com os
bracos em A (Dark Knight) ou em T (os outros): nada aqui copia giro de osso de um modelo para outro.

Convencoes
  quadril   hip = (frente, cima, direita) em comprimentos de perna a partir do descanso; hip_rot = (vira, inclina, tomba) graus
            vira + = para a esquerda; inclina + = para a frente; tomba + = para a direita
  coluna    spine = (vira, inclina, tomba) do peito em relacao ao quadril
  cabeca    head = (vira, baixa(-)/ergue(+), tomba) em relacao a frente do personagem (ou ao peito, com head_chest=1)
  pes       foot = (frente, cima, fora) do tornozelo "como se o pe estivesse plano", em comprimentos de perna a partir do
            descanso; yaw (ponta para fora +), lift (calcanhar sobe girando na ponta do pe), strike (ponta sobe girando no
            calcanhar), pitch (pe no ar: ponta para baixo +)
  maos      hand = (frente, cima, fora) a partir do ombro, em comprimentos de braco, no espaco do PEITO;
            pole = para onde o cotovelo prefere apontar (mesmo espaco)
  giro      facing = para onde o corpo todo esta virado (graus, + = esquerda); pivot = "toeL"/"toeR": o giro e em
            torno da ponta desse pe, que fica parada no chao (sem isso, e em torno do centro do personagem)
  arma      blade = direcao da lamina (frente, cima, fora) no espaco do peito. O punho nunca aponta a arma alem de
            WRIST_LIMIT graus: o cotovelo e o giro do antebraco e que se acomodam.

Braco de gente (limites de articulacao, conferidos depois por bracos.py em todo quadro)
  cotovelo  so dobra no sentido natural, entre ELBOW_MIN e ELBOW_MAX graus de flexao (nunca trava esticado nem dobra ao
            contrario): o alvo da mao e encurtado ou afastado ate caber nisso;
  ombro     o cotovelo e escolhido em volta da linha ombro-mao (a partir do rumo pedido em "pole") de modo que o braco
            nao va mais que BACK_MAX graus para tras do plano das costas e que a rotacao do ombro fique dentro de
            ROT_RANGE (0 = cotovelo para tras, dobrando para a frente, como num braco solto);
  antebraco a torcao da mao em relacao ao braco fica dentro de PRON_RANGE e o punho dentro de WRIST_LIMIT: a lamina
            aponta para o lugar mais perto do pedido que essas duas juntas alcancam (quem cede e a lamina).
            Dentro de um clipe o antebraco tambem nao torce mais que ROLL_RATE graus de um quadro para o outro.
  Cada pose pode apertar esses limites: hand = {..., "back_max": 20, "rot": (-20, 40)}.
  clav_up   (na mao) quantos graus a clavicula daquele lado sobe: o ombro sobe junto (respiracao do parado).
"""
import numpy as np

X = np.array([1.0, 0.0, 0.0])
Y = np.array([0.0, 1.0, 0.0])
Z = np.array([0.0, 0.0, 1.0])
WRIST_LIMIT = 24.0
ELBOW_MIN, ELBOW_MAX = 8.0, 148.0        # flexao do cotovelo (graus)
BACK_MAX = 38.0                          # braco para tras do plano das costas
ROT_RANGE = (-65.0, 72.0)                # rotacao do ombro: para fora (-) e para dentro (+)
PRON_RANGE = (-85.0, 85.0)               # antebraco: supinacao (-) e pronacao (+)
ROLL_RATE = 60.0                         # o antebraco nao torce mais que isso de um quadro (1/30 s) para o outro


def unit(v):
    n = np.linalg.norm(v)
    return v / n if n > 1e-12 else np.array(v, float)


def rot(axis, deg):
    a = unit(np.asarray(axis, float))
    t = np.radians(deg)
    K = np.array([[0, -a[2], a[1]], [a[2], 0, -a[0]], [-a[1], a[0], 0]])
    return np.eye(3) + np.sin(t) * K + (1 - np.cos(t)) * (K @ K)


def yaw_m(deg):       # vira para a esquerda
    return rot(Y, deg)


def lean_m(deg):      # inclina para a frente
    return rot(Z, -deg)


def roll_m(deg):      # tomba para a direita
    return rot(X, deg)


def ypr(v):
    return yaw_m(v[0]) @ lean_m(v[1]) @ roll_m(v[2])


def frame(p, s):
    """Base ortonormal com a primeira coluna em p e a segunda o mais perto possivel de s."""
    p = unit(p)
    s = s - p * np.dot(s, p)
    if np.linalg.norm(s) < 1e-8:
        s = np.cross(p, X if abs(p[0]) < 0.9 else Y)
    s = unit(s)
    return np.column_stack([p, s, np.cross(p, s)])


def align(p0, s0, p1, s1):
    """Giro que leva o par (p0, s0) ao par (p1, s1)."""
    return frame(p1, s1) @ frame(p0, s0).T


def swing(a, b):
    """Menor giro que leva a direcao a ate b."""
    a, b = unit(a), unit(b)
    c = np.cross(a, b)
    s = np.linalg.norm(c)
    d = np.dot(a, b)
    if s < 1e-9:
        if d > 0:
            return np.eye(3)
        ax = np.cross(a, X if abs(a[0]) < 0.9 else Y)
        return rot(ax, 180)
    return rot(c / s, np.degrees(np.arctan2(s, d)))


def axis_angle(R):
    c = np.clip((np.trace(R) - 1) / 2, -1, 1)
    ang = np.degrees(np.arccos(c))
    ax = np.array([R[2, 1] - R[1, 2], R[0, 2] - R[2, 0], R[1, 0] - R[0, 1]])
    n = np.linalg.norm(ax)
    if n < 1e-9:
        return X, 0.0 if c > 0 else 180.0
    return ax / n, ang


def part(R, t):
    """Fracao t do giro R."""
    ax, ang = axis_angle(R)
    return rot(ax, ang * t)


def twist_about(R, axis):
    """Angulo (graus) da parte de R que e giro em torno de axis (decomposicao giro + balanco)."""
    axis = unit(axis)
    ax, ang = axis_angle(R)
    h = np.radians(ang) / 2
    q = np.append(ax * np.sin(h), np.cos(h))
    p = np.dot(q[:3], axis)
    t = float(np.degrees(2 * np.arctan2(p, q[3])))
    return (t + 180.0) % 360.0 - 180.0


def angle(a, b):
    return float(np.degrees(np.arccos(np.clip(np.dot(unit(a), unit(b)), -1, 1))))


def toward(a, b, deg):
    """Gira a direcao a no rumo de b por deg graus (sem passar de b)."""
    a, b = unit(a), unit(b)
    tot = angle(a, b)
    if tot < 1e-6:
        return a
    ax = np.cross(a, b)
    if np.linalg.norm(ax) < 1e-9:
        ax = np.cross(a, X if abs(a[0]) < 0.9 else Y)
    return rot(ax, min(deg, tot)) @ a


def signed(a, b, axis):
    """Angulo (graus) de a ate b em torno de axis, os dois projetados no plano perpendicular a axis."""
    axis = unit(axis)
    a = a - axis * np.dot(a, axis)
    b = b - axis * np.dot(b, axis)
    if np.linalg.norm(a) < 1e-9 or np.linalg.norm(b) < 1e-9:
        return 0.0
    return float(np.degrees(np.arctan2(np.dot(np.cross(a, b), axis), np.dot(a, b))))


def reach(l1, l2, flex):
    """Distancia da raiz a ponta de uma cadeia de dois ossos com a junta do meio dobrada flex graus."""
    return float(np.sqrt(l1 * l1 + l2 * l2 + 2 * l1 * l2 * np.cos(np.radians(flex))))


def two_bone(root, target, l1, l2, pole, max_ext=0.9985, min_dist=None):
    """Junta do meio de uma cadeia de dois ossos. Devolve (meio, ponta alcancada)."""
    d = target - root
    dist = np.linalg.norm(d)
    lo, hi = abs(l1 - l2) * 1.02 + 1e-6, (l1 + l2) * max_ext
    if min_dist is not None:
        lo = max(lo, min_dist)
    dist2 = min(max(dist, lo), hi)
    dirn = d / dist if dist > 1e-9 else -Y
    end = root + dirn * dist2
    ca = (l1 * l1 + dist2 * dist2 - l2 * l2) / (2 * l1 * dist2)
    ca = np.clip(ca, -1, 1)
    sa = np.sqrt(1 - ca * ca)
    perp = pole - dirn * np.dot(pole, dirn)
    if np.linalg.norm(perp) < 1e-8:
        perp = np.cross(dirn, Z)
    perp = unit(perp)
    return root + dirn * (l1 * ca) + perp * (l1 * sa), end


def blade_reach(f, h, blade, sg, beta, limit=WRIST_LIMIT, pron=PRON_RANGE):
    """Para onde a lamina consegue apontar. Ela sai do punho pelo lado do polegar, a beta graus do rumo da mao; o
    punho dobra ate limit graus e o antebraco torce dentro de pron (contado do polegar neutro, que e perpendicular ao
    eixo do cotovelo h e ao antebraco f). Devolve (direcao mais perto da pedida, graus que faltaram, dobra do punho,
    torcao do antebraco). sg: +1 braco direito, -1 esquerdo."""
    n0 = unit(np.cross(h, f))                     # polegar neutro
    side = np.cross(f, n0)
    lo, hi = beta - limit, beta + limit

    def best(psis):
        th = np.radians(-sg * psis)
        e = np.outer(np.cos(th), n0) + np.outer(np.sin(th), side)          # lado do polegar para cada torcao
        g = np.degrees(np.arctan2(e @ blade, float(np.dot(blade, f))))
        g = np.clip(g, lo, hi)
        gr = np.radians(g)
        cand = np.outer(np.cos(gr), f) + e * np.sin(gr)[:, None]
        err = np.degrees(np.arccos(np.clip(cand @ blade, -1, 1)))
        k = int(np.argmin(err + 0.002 * np.abs(psis - 10.0)))
        return psis[k], g[k], cand[k], err[k]

    psi, _, _, _ = best(np.arange(pron[0], pron[1] + 0.1, 5.0))
    psi, g, used, err = best(np.clip(np.arange(psi - 4.0, psi + 4.1, 1.0), pron[0], pron[1]))
    return unit(used), float(err), abs(float(g) - beta), float(psi)


FINGERS = ("Index", "Middle", "Ring", "Pinky")


class Rig:
    def __init__(self, sk, foot_verts=None):
        """sk: glb.Skeleton. foot_verts: {'Left': [n,3], 'Right': [n,3]} vertices dos pes no descanso (para achar a sola)."""
        self.sk = sk
        self.names = sk.names
        self.ix = sk.index
        self.R0 = sk.bind_world[:, :3, :3].copy()
        for i in range(len(self.R0)):                      # tira qualquer escala residual
            u, _, vt = np.linalg.svd(self.R0[i])
            self.R0[i] = u @ vt
        self.p0 = sk.bind_world[:, :3, 3].copy()
        p = self.rest
        self.leg = {}
        self.arm = {}
        for s, sg in (("Left", -1.0), ("Right", 1.0)):
            hip, knee, ank, toe = p(s + "UpLeg"), p(s + "Leg"), p(s + "Foot"), p(s + "ToeBase")
            u0, s0 = unit(knee - hip), unit(ank - knee)
            h0 = unit(np.cross(u0, -X))
            fv = foot_verts[s] if foot_verts else None
            sole = float(fv[:, 1].min()) if fv is not None else 0.0
            heel_x = float(fv[:, 0].min()) if fv is not None else ank[0] - 0.035
            self.leg[s] = dict(sign=sg, l1=np.linalg.norm(knee - hip), l2=np.linalg.norm(ank - knee), u0=u0, s0=s0, h0=h0,
                               ank0=ank.copy(), toe0=toe.copy(), sole=sole,
                               heel0=np.array([heel_x + 0.012, sole, ank[2]]))
            sh, el, wr = p(s + "Arm"), p(s + "ForeArm"), p(s + "Hand")
            a0, f0 = unit(el - sh), unit(wr - el)
            # Eixo natural da dobra do cotovelo: perpendicular ao braco e a frente do corpo (o cotovelo dobra para a
            # frente). Nao se usa o plano da dobra do descanso: com o braco quase reto ele muda dezenas de graus por
            # milimetros de diferenca na posicao das juntas (no Dark Knight: 7 graus num braco e 34 no outro), e isso
            # virava torcao do braco inteiro.
            hh = unit(np.cross(a0, X))
            mid, idx, pk = p(s + "HandMiddle1"), p(s + "HandIndex1"), p(s + "HandPinky1")
            fh = unit(mid - wr)                                  # do punho para os nos dos dedos
            ah = idx - pk
            ah = unit(ah - fh * np.dot(ah, fh))                  # atraves da palma, para o lado do polegar
            nh = np.cross(ah, fh) if s == "Right" else np.cross(fh, ah)     # para fora da palma
            self.arm[s] = dict(sign=sg, l1=np.linalg.norm(el - sh), l2=np.linalg.norm(wr - el), a0=a0, f0=f0, h0=hh,
                               fh=fh, ah=ah, nh=unit(nh), clav0=unit(sh - p(s + "Shoulder")))
        self.leg_len = 0.5 * sum(self.leg[s]["l1"] + self.leg[s]["l2"] for s in self.leg)
        self.arm_len = 0.5 * sum(self.arm[s]["l1"] + self.arm[s]["l2"] for s in self.arm)
        self.grip = None                    # preenchido por set_grip
        self.curl = {}                      # {osso: giro no espaco do descanso da mao}
        self.gripL = None                   # mao esquerda armada (set_grip_left): so vale nas poses com "bladeL"
        self.curl_sets = {}                 # {"1h"|"2h": {osso: giro}}: dedos fechados por tipo de pegada (mao com "grip")
        self.two_hand = None                # pegada de duas maos (set_two_hand)
        self.two_hand_miss = 0.0
        self.warn = []
        self.warn_left = []

    def rest(self, name):
        return self.p0[self.ix[name]]

    # ------------------------------------------------------------------ pegada da arma
    def set_grip(self, blade0, forward0, curls):
        """blade0: direcao da lamina no descanso (mundo), com a arma ja encaixada na mao direita.
        curls: {nome do osso: giro (3x3, no mundo do descanso) em relacao a mao}."""
        self.grip = dict(b0=unit(blade0), beta=angle(blade0, self.arm["Right"]["fh"]))
        self.curl = dict(curls)

    def set_grip_left(self, blade0, curls):
        """Arma na mao esquerda (o espelho da pegada direita, pegada.fit(side="Left")). Os clipes antigos nao a usam:
        so as poses com "bladeL" apontam a arma da esquerda e so as maos com "grip" fecham os dedos nela."""
        self.gripL = dict(b0=unit(blade0), beta=angle(blade0, self.arm["Left"]["fh"]))
        self.curl_sets.setdefault("1h", {}).update(curls)

    def set_two_hand(self, right, left, gap):
        """Pegada de duas maos no mesmo cabo. right/left: pegada.fit() de cada mao para o raio do cabo do espadao;
        gap: distancia (modelo) entre o meio da mao direita e o da esquerda, ao longo do cabo (a esquerda fica do lado
        do pomo). A mao esquerda nao e resolvida por alvo proprio: ela vai para onde o cabo da arma da direita esta."""
        self.two_hand = dict(cR=right["center"].copy(), bR=unit(right["blade0"]), eR=unit(right["edge0"]),
                             cL=left["center"].copy(), bL=unit(left["blade0"]), eL=unit(left["edge0"]), gap=float(gap))
        self.curl_sets.setdefault("2h", {}).update(right["curls"])
        self.curl_sets["2h"].update(left["curls"])

    # ------------------------------------------------------------------ pe e quadril (tambem usados pela caminhada)
    def foot(self, s, F, heading=None):
        """Tornozelo pedido (mundo, antes da cinematica inversa) e os giros do pe e dos dedos para o pe F do lado s."""
        lg = self.leg[s]
        sg = lg["sign"]
        L = self.leg_len
        heading = np.eye(3) if heading is None else heading
        off = np.array([F["pos"][0], F["pos"][1], F["pos"][2] * sg]) * L
        base_flat = lg["ank0"] * np.array([1, 0, 1])
        flat = heading @ (base_flat + off * np.array([1, 0, 1])) + Y * (lg["ank0"][1] - lg["sole"] + off[1])
        Df = heading @ yaw_m(-sg * F.get("yaw", 0.0))
        lift, strike, pitch = F.get("lift", 0.0), F.get("strike", 0.0), F.get("pitch", 0.0)
        lat = Df @ Z
        ank = flat
        Dfoot = Df
        Dtoe = Df
        if lift > 1e-4:                                   # calcanhar sobe girando na junta dos dedos
            Rl = rot(lat, -lift)
            toe = flat + Df @ (lg["toe0"] - lg["ank0"])
            ank = toe + Rl @ Df @ (lg["ank0"] - lg["toe0"])
            Dfoot = Rl @ Df
            Dtoe = part(Rl, 1.0 - min(max(F.get("toe_flat", 1.0), 0.0), 1.0)) @ Df    # dedos no chao (1) ou soltos com o pe (0)
        if strike > 1e-4:                                 # ponta sobe girando no calcanhar
            Rs = rot(lat, strike)
            heel = flat + Df @ (lg["heel0"] - lg["ank0"])
            ank = heel + Rs @ Df @ (lg["ank0"] - lg["heel0"])
            Dfoot = Rs @ Dfoot
            Dtoe = Dfoot
        if abs(pitch) > 1e-4:                             # pe no ar
            Rp = rot(lat, -pitch)
            Dfoot = Rp @ Dfoot
            Dtoe = Rp @ Dtoe
        return ank, Dfoot, Dtoe

    def hip_joint(self, P, s):
        """Onde fica a junta do quadril do lado s (mundo) com o quadril da pose P (as mesmas contas de solve)."""
        ix, p0 = self.ix, self.p0
        heading = yaw_m(P.get("facing", 0.0))
        hi = ix["Hips"]
        Dh = heading @ ypr(P["hip_rot"])
        ph = p0[hi] * np.array([0, 1, 0]) + heading @ (p0[hi] * np.array([1, 0, 1])) + heading @ (np.asarray(P["hip"]) * self.leg_len)
        return ph + Dh @ (p0[ix[s + "UpLeg"]] - p0[hi])

    def leg_reach(self, s, flex):
        """Distancia quadril-tornozelo com o joelho dobrado flex graus."""
        return reach(self.leg[s]["l1"], self.leg[s]["l2"], flex)

    # ------------------------------------------------------------------ pose -> giros
    def solve(self, P):
        """P: dicionario da pose (ver movimentos.neutral). Devolve (D, pos_quadril): D[osso] giro no mundo sobre o descanso."""
        ix, p0 = self.ix, self.p0
        n = len(self.names)
        D = [None] * n
        pos = np.zeros((n, 3))
        L = self.leg_len
        heading = yaw_m(P.get("facing", 0.0))

        def place(name, parent):
            pos[ix[name]] = pos[ix[parent]] + D[ix[parent]] @ (p0[ix[name]] - p0[ix[parent]])

        # quadril
        hi = ix["Hips"]
        D[hi] = heading @ ypr(P["hip_rot"])
        pos[hi] = p0[hi] * np.array([0, 1, 0]) + heading @ (p0[hi] * np.array([1, 0, 1])) + heading @ (np.asarray(P["hip"]) * L)
        # coluna
        S = ypr(P["spine"])
        w = (0.30, 0.65, 1.0)
        prev = "Hips"
        for k, name in enumerate(("Spine", "Spine1", "Spine2")):
            place(name, prev)
            D[ix[name]] = D[hi] @ part(S, w[k])
            prev = name
        chest = D[ix["Spine2"]]
        # pescoco e cabeca
        place("Neck", "Spine2")
        hv = P["head"]
        Hd = (chest if P.get("head_chest", 0) > 0.5 else heading) @ ypr((hv[0], -hv[1], hv[2]))
        rel = chest.T @ Hd
        D[ix["Neck"]] = chest @ part(rel, 0.4)
        place("Head", "Neck")
        D[ix["Head"]] = Hd
        # pernas
        for s in ("Left", "Right"):
            lg = self.leg[s]
            sg = lg["sign"]
            F = P["foot" + s[0]]
            place(s + "UpLeg", "Hips")
            hip = pos[ix[s + "UpLeg"]]
            ank, Dfoot, Dtoe = self.foot(s, F, heading)
            pole = heading @ yaw_m(-sg * (F.get("yaw", 0.0) * 0.6 + F.get("knee_out", 0.0))) @ X
            if "knee" in F:
                kv = F["knee"]
                pole = heading @ np.array([kv[0], kv[1], kv[2] * sg])
            knee, ank = two_bone(hip, ank, lg["l1"], lg["l2"], pole)
            u, sh = unit(knee - hip), unit(ank - knee)
            h = unit(np.cross(u, sh))
            D[ix[s + "UpLeg"]] = align(lg["u0"], lg["h0"], u, h)
            D[ix[s + "Leg"]] = align(lg["s0"], lg["h0"], sh, h)
            pos[ix[s + "Leg"]], pos[ix[s + "Foot"]] = knee, ank
            D[ix[s + "Foot"]] = Dfoot
            place(s + "ToeBase", s + "Foot")
            D[ix[s + "ToeBase"]] = Dtoe
        # bracos
        A = self.arm_len
        deferred = None
        for s in ("Left", "Right"):
            ar = self.arm[s]
            sg = ar["sign"]
            Hn = P["hand" + s[0]]
            if s == "Left" and Hn.get("two_hand") and self.two_hand is not None:
                deferred = Hn                   # mao esquerda no cabo do espadao: depois da direita
                continue
            v = np.array([Hn["pos"][0], Hn["pos"][1], Hn["pos"][2] * sg])
            pl = np.array([Hn["pole"][0], Hn["pole"][1], Hn["pole"][2] * sg])
            place(s + "Shoulder", "Spine2")
            # o ombro acompanha um pouco a mao (para cima e para a frente)
            want = chest @ unit(v)
            clav = chest @ ar["clav0"]
            D[ix[s + "Shoulder"]] = swing(clav, toward(clav, want, Hn.get("shrug", 0.12) * angle(clav, want))) @ chest
            up = Hn.get("clav_up", 0.0)                 # ombro sobe (respiracao): a clavicula gira para cima, graus
            if abs(up) > 1e-6:
                c1 = D[ix[s + "Shoulder"]] @ ar["clav0"]
                D[ix[s + "Shoulder"]] = swing(c1, toward(c1, chest @ Y, up)) @ D[ix[s + "Shoulder"]]
            place(s + "Arm", s + "Shoulder")
            sh = pos[ix[s + "Arm"]]
            target = sh + chest @ (v * A)
            pole = chest @ unit(pl)
            blade = None
            if s == "Right" and self.grip is not None and "blade" in P:
                b = np.asarray(P["blade"], float)
                blade = chest @ unit(np.array([b[0], b[1], b[2] * sg]))
            elif s == "Left" and self.gripL is not None and "bladeL" in P:
                b = np.asarray(P["bladeL"], float)            # mesma convencao: (frente, cima, para fora)
                blade = chest @ unit(np.array([b[0], b[1], b[2] * sg]))
            el, wr = two_bone(sh, target, ar["l1"], ar["l2"], pole, max_ext=reach(ar["l1"], ar["l2"], ELBOW_MIN) / (ar["l1"] + ar["l2"]),
                              min_dist=reach(ar["l1"], ar["l2"], ELBOW_MAX))
            el = self._elbow(sh, wr, el, ar, sg, chest, blade, Hn)
            a, f = unit(el - sh), unit(wr - el)
            h = unit(np.cross(a, f))
            Da = align(ar["a0"], ar["h0"], a, h)
            Dfo = align(ar["f0"], ar["h0"], f, h)
            if blade is not None:
                Dh, blade, gave, _ = self._hand(f, h, blade, ar, sg, Hn.get("wrist_limit", WRIST_LIMIT), keep=True)
                if gave > 0.5:
                    (self.warn if s == "Right" else self.warn_left).append(gave)
                if s == "Right":
                    self.last_blade = blade
            else:
                Dh = Dfo @ ypr(Hn.get("wrist", (0.0, 0.0, 0.0)))
            # parte do giro do punho em torno do antebraco vai para o proprio antebraco (nao torce a pele so no punho)
            tw = twist_about(Dfo.T @ Dh, ar["f0"])
            Dfo = Dfo @ rot(ar["f0"], tw * Hn.get("fore_twist", 0.5))
            D[ix[s + "Arm"]], D[ix[s + "ForeArm"]], D[ix[s + "Hand"]] = Da, Dfo, Dh
            pos[ix[s + "ForeArm"]], pos[ix[s + "Hand"]] = el, wr
            self._fingers(s, Hn, Dh, ar, D)
        if deferred is not None:
            self._two_hand_left(deferred, D, pos, chest, place)
        # ossos que so acompanham o pai
        for i in self.sk.order:
            if D[i] is None:
                D[i] = D[self.sk.parent[i]]
        hip_pos = pos[hi].copy()
        pv = P.get("pivot")
        if pv:                                  # o corpo vira em torno de um pe (a ponta dele fica parada no chao)
            c = self.leg["Left" if pv.endswith("L") else "Right"]["toe0"] * np.array([1, 0, 1])
            hip_pos += c - heading @ c
        return np.array(D), hip_pos

    def _fingers(self, s, Hn, Dh, ar, D):
        """Dedos de uma mao: fechados no cabo (pegada medida) ou o punho solto (fist). Mao direita sem "grip" usa a
        pegada da arma do arquivo; mao com "grip": "1h"/"2h" usa a pegada daquele tipo (se houver para aquela mao)."""
        ix = self.ix
        fist = Hn.get("fist", 0.0)
        gs = Hn.get("grip")
        sets = self.curl_sets.get(gs, {}) if gs else {}
        for bi in self.sk.order:
            name = self.names[bi]
            if name.startswith(s + "Hand") and name != s + "Hand":
                # "free": mao direita vazia (sem arma): nao fecha na pegada do arquivo; so o fist vale
                c = sets.get(name) if name in sets else (self.curl.get(name) if s == "Right" and not Hn.get("free") else None)
                if c is not None:
                    D[ix[name]] = Dh @ c
                elif fist > 1e-4 and name[-1] in "123" and "Thumb" not in name:
                    par = self.names[self.sk.parent[ix[name]]]
                    base = D[ix[par]] if par != s + "Hand" else Dh
                    axis = Dh @ (ar["ah"] if s == "Right" else -ar["ah"])
                    D[ix[name]] = rot(axis, fist * (35 if name[-1] == "1" else 30)) @ base

    def _two_hand_left(self, Hn, D, pos, chest, place):
        """Mao esquerda no cabo do espadao, abaixo da direita (do lado do pomo), com os nos dos dedos no mesmo rumo
        dos da direita e a palma do outro lado do cabo (como se segura um espadao). O braco vai ate la pela
        cinematica inversa; o cotovelo segue o rumo pedido em pole, dentro dos limites do ombro. Se o braco nao
        alcanca, a distancia que faltou fica em self.two_hand_miss (modelo)."""
        ix, p0, th = self.ix, self.p0, self.two_hand
        s, ar = "Left", self.arm["Left"]
        sg = ar["sign"]
        Dr, wrR = D[ix["RightHand"]], pos[ix["RightHand"]]
        bW, eW = Dr @ th["bR"], Dr @ th["eR"]
        cR = wrR + Dr @ (th["cR"] - p0[ix["RightHand"]])
        cL = cR - bW * (th["gap"] + Hn.get("slide", 0.0))
        place(s + "Shoulder", "Spine2")
        clav = chest @ ar["clav0"]
        want = unit(cL - pos[ix[s + "Shoulder"]])
        D[ix[s + "Shoulder"]] = swing(clav, toward(clav, want, Hn.get("shrug", 0.12) * angle(clav, want))) @ chest
        place(s + "Arm", s + "Shoulder")
        sh = pos[ix[s + "Arm"]]
        pl = chest @ unit(np.array([Hn["pole"][0], Hn["pole"][1], Hn["pole"][2] * sg]))
        lim = dict(max_ext=reach(ar["l1"], ar["l2"], ELBOW_MIN) / (ar["l1"] + ar["l2"]), min_dist=reach(ar["l1"], ar["l2"], ELBOW_MAX))
        # Giro da mao esquerda em volta do cabo: a mao fecha no cabo do lado que deixa o punho mais reto (a esquerda
        # vem do outro lado do corpo: os nos dos dedos nao apontam para o mesmo lado que os da direita). Quadros
        # seguidos puxam para o mesmo giro.
        prev = getattr(self, "prev_roll", None)
        best = None
        for phi in np.arange(0.0, 360.0, 6.0):
            Dh_ = align(th["bL"], th["eL"], bW, rot(bW, phi) @ eW)
            wt_ = cL - Dh_ @ (th["cL"] - p0[ix["LeftHand"]])
            el_, wr_ = two_bone(sh, wt_, ar["l1"], ar["l2"], pl, **lim)
            bend = angle(wr_ - el_, Dh_ @ ar["fh"])
            c = bend + 40.0 * float(np.linalg.norm(wr_ - wt_)) * 180.0 / 10.0
            # antebraco de gente: a torcao (lado do polegar, como em bracos.py) passa de 80 graus so se nao houver jeito
            _, _, pron_ = self.arm_angles(unit(el_ - sh), unit(wr_ - el_), sg, chest, Dh_ @ ar["ah"])
            c += 4.0 * max(0.0, abs(pron_) - 80.0)
            if prev is not None:
                c += 0.15 * abs((phi - prev + 180.0) % 360.0 - 180.0)
            if best is None or c < best[0]:
                best = (c, phi, Dh_, wt_)
        _, phi, Dh, wt = best
        self.prev_roll = phi
        el, wr = two_bone(sh, wt, ar["l1"], ar["l2"], pl, **lim)
        el = self._elbow(sh, wr, el, ar, sg, chest, None, dict(Hn, auto=0.0))
        self.two_hand_miss = float(np.linalg.norm(wr - wt))
        a, f = unit(el - sh), unit(wr - el)
        h = unit(np.cross(a, f))
        Da = align(ar["a0"], ar["h0"], a, h)
        Dfo = align(ar["f0"], ar["h0"], f, h)
        tw = twist_about(Dfo.T @ Dh, ar["f0"])
        Dfo = Dfo @ rot(ar["f0"], tw * Hn.get("fore_twist", 0.5))
        D[ix[s + "Arm"]], D[ix[s + "ForeArm"]], D[ix[s + "Hand"]] = Da, Dfo, Dh
        pos[ix[s + "ForeArm"]], pos[ix[s + "Hand"]] = el, wr
        self._fingers(s, Hn, Dh, ar, D)

    def _hand(self, f, h, blade, ar, sg, limit, keep=False):
        """Giro da mao da arma. A lamina sai do punho pelo lado do polegar, a beta graus do rumo da mao; entao ela so
        pode apontar para onde o punho (ate limit graus de dobra) e o antebraco (PRON_RANGE de torcao, contada do
        polegar neutro = perpendicular ao eixo do cotovelo) deixam. Acha, dentro disso, a direcao mais perto da pedida:
        quem cede e a lamina, nunca a articulacao. keep=True (a pose que vale, nao as tentativas do cotovelo) guarda a
        torcao para o quadro seguinte. Devolve (giro da mao, lamina usada, graus cedidos, dobra do punho)."""
        grip = self.grip if sg > 0 else self.gripL
        beta = grip["beta"]
        pron = PRON_RANGE
        prev = getattr(self, "prev_psi", {}).get(sg) if keep else None
        if prev is not None:                    # dentro de um clipe, o antebraco torce no maximo ROLL_RATE por quadro
            pron = (max(PRON_RANGE[0], prev - ROLL_RATE), min(PRON_RANGE[1], prev + ROLL_RATE))
        used, err, bend, psi = blade_reach(f, h, blade, sg, beta, limit, pron)
        if keep and hasattr(self, "prev_psi"):
            self.prev_psi[sg] = psi
        fwd_t = rot(np.cross(used, f), beta) @ used
        return align(grip["b0"], ar["fh"], used, fwd_t), used, err, bend

    def arm_angles(self, a, f, sg, chest, thumb=None):
        """Medidas de braco de gente (graus, em relacao ao peito): para tras das costas, rotacao do ombro e, com o
        lado do polegar da mao (thumb), a torcao do antebraco. As mesmas contas de bracos.py."""
        ac, fc = chest.T @ a, chest.T @ f
        h = unit(np.cross(ac, fc))
        back = float(np.degrees(np.arcsin(np.clip(-ac[0], -1, 1))))
        rotn = -sg * signed(swing(-Y, ac) @ Z, h, ac)
        pron = None
        if thumb is not None:
            pron = -sg * signed(np.cross(h, fc), chest.T @ thumb, fc)
        return back, rotn, pron

    def begin_clip(self):
        """Chamar antes do primeiro quadro de um clipe: esquece onde os cotovelos estavam no quadro anterior."""
        self.prev_phi = {}
        self.prev_psi = {}
        self.prev_roll = None
        self.warn_left = []

    def _elbow(self, sh, wr, el0, ar, sg, chest, blade, Hn):
        """Escolhe o cotovelo em volta da linha ombro-mao, a partir do rumo pedido (el0): o mais perto dele que
        respeite os limites do ombro e, na mao da arma, que deixe a lamina apontar para onde foi pedido sem forcar o
        punho nem o antebraco. Quadros seguidos puxam para o mesmo lado (sem pulo de um quadro para o outro)."""
        axis = unit(wr - sh)
        base = el0 - sh
        back_max = Hn.get("back_max", BACK_MAX)
        rlo, rhi = Hn.get("rot", ROT_RANGE)
        auto = min(max(Hn.get("auto", 1.0), 0.0), 1.0)
        limit = Hn.get("wrist_limit", WRIST_LIMIT)
        prev = getattr(self, "prev_phi", {}).get(sg)

        def cost(phi):
            el = sh + rot(axis, phi) @ base
            a, f = unit(el - sh), unit(wr - el)
            c = 0.03 * phi * phi
            if blade is not None and auto > 0:
                _, _, gave, bend = self._hand(f, unit(np.cross(a, f)), blade, ar, sg, limit)
                c += auto * (gave * gave + 0.25 * max(0.0, bend - 10.0) ** 2)
            back, rotn, _ = self.arm_angles(a, f, sg, chest)
            c += 6.0 * (max(0.0, back - back_max) ** 2 + max(0.0, rotn - rhi, rlo - rotn) ** 2)
            if prev is not None:
                c += 0.05 * (phi - prev) ** 2
            return c, el

        c0, e0 = cost(0.0)
        best, bc, bphi = e0, c0, 0.0
        if c0 > 1e-9:
            for k in range(-36, 37):
                c, el = cost(k * 5.0)
                if c < bc - 1e-9:
                    best, bc, bphi = el, c, k * 5.0
            for d in (-3.0, -2.0, -1.0, 1.0, 2.0, 3.0):          # ajuste fino em volta do melhor
                c, el = cost(bphi + d)
                if c < bc - 1e-9:
                    best, bc, bphi2 = el, c, bphi + d
            bphi = round(signed(base, best - sh, axis), 3)
        if hasattr(self, "prev_phi"):
            self.prev_phi[sg] = bphi
        return best

    # ------------------------------------------------------------------ giros -> trilhas do glTF
    def locals(self, D, hip_pos):
        """Giros locais (quaternions x,y,z,w) de cada junta e a translacao local do quadril."""
        from glb import mat_to_quat
        sk = self.sk
        W = np.einsum("nij,njk->nik", D, self.R0)
        quats = np.zeros((len(W), 4))
        above = sk.above[:3, :3]
        for i in range(len(W)):
            p = sk.parent[i]
            Rp = above if p < 0 else W[p]
            quats[i] = mat_to_quat(Rp.T @ W[i])
        t = np.linalg.inv(sk.above) @ np.append(hip_pos, 1.0)
        return quats, t[:3]

    def world(self, D, hip_pos):
        """Matrizes das juntas no mundo para uma pose resolvida (para medir sem regravar o arquivo)."""
        sk = self.sk
        n = len(self.names)
        W = np.zeros((n, 4, 4))
        for i in sk.order:
            p = sk.parent[i]
            W[i, :3, :3] = D[i] @ self.R0[i]
            W[i, 3, 3] = 1
            W[i, :3, 3] = hip_pos if p < 0 else W[p, :3, 3] + D[p] @ (self.p0[i] - self.p0[p])
        return W
