# -*- coding: utf-8 -*-
"""Encaixes da arma e do escudo GUARDADOS NAS COSTAS (chaves costas_* de hero_knight.pegadas.json), medidos no modelo
de verdade, contra o corpo nu e a Armadura 1, em todo quadro dos clipes que tocam com a arma guardada.

    python costas.py <heroi.glb> <pegadas_entrada.json> <pegadas_saida.json> [--raiz=pasta do projeto] [--chaves=a,b]

--chaves: acha so estas; as outras costas_* ficam como estao na entrada.

Roda DEPOIS de os clipes de maos vazias (IdleFist, WalkFist, RunFist: acrescentar_clipes.py --modulo=clipes_punho)
estarem no heroi: e contra eles que a folga e medida. Copia a entrada e acrescenta (ou troca) so as chaves costas_*.

Formato: o mesmo das outras pegadas (osso, matriz 4x4 em linhas, translation, rotation x,y,z,w, scale), no espaco do
osso Spine2 (o cliente prende o no das costas nesse osso e ignora chave de outro osso). A arma vem no quadro das armas
prontas (comprimento em Y, pomo em -Y, meio da mao em y = -0,40, lado fino em X); o escudo no quadro dos escudos
prontos (em METROS do jogo, face para +Z): por isso a escala do escudo e 1/1,8 e a da arma a da pegada da mao.

Como se acha cada encaixe
  - Quadro das costas B (no descanso): origem no osso Spine2; esquerda = do ombro direito ao esquerdo; cima = o alto
    do mundo sem a parte da esquerda; costas = cima x esquerda (o mesmo do cliente, HeroGearView.MountBack).
  - Em cada quadro de IdleFist (um sim, um nao), WalkFist e RunFist, a pele (corpo nu e Armadura 1, bracos, pernas e
    cabeca inclusive) e levada para o espaco do Spine2 e dali para B: como a arma e presa ao Spine2, ela fica parada em
    B e o corpo e que se mexe em volta. Fica, por celula de 1 cm (esquerda x altura), o ponto mais para tras de toda
    pele em todos os quadros (mapa das costas), alargado uma celula para cada lado.
  - A arma vai inclinada ANGULO graus da vertical no plano das costas, o meio do cabo (y = PEGA_Y) acima do ombro do
    lado dado, o lado fino para tras (a lamina deitada contra as costas). Para cada inclinacao para tras/para a frente
    (giro em volta do eixo que atravessa a lamina, -20 a 20 graus), a distancia para tras e a MENOR que deixa todo ponto
    de toda arma da lista a FOLGA cm do mapa; fica a inclinacao com a arma, em media, mais perto do corpo.
  - Com o que vai por baixo (o escudo por cima da arma, a segunda espada do X por cima da primeira) o mapa leva tambem
    os pontos do que ja foi encaixado.
"""
import json
import math
import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from glb import Glb, Skeleton, mat_to_quat                       # noqa: E402

RAIZ = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
ARMAS = os.path.join(RAIZ, "Client", "Assets", "Models", "Armas")
ESCUDOS = os.path.join(RAIZ, "Client", "Assets", "Models", "Escudos")
SCALE = 1.8                                  # metros do jogo por unidade do modelo
CM = SCALE * 100
CLIPES = (("IdleFist", 2), ("WalkFist", 1), ("RunFist", 1))      # clipe, passo em quadros
CELL = 1.0 / CM                              # 1 cm do jogo

# armas de cada encaixe (modelos de Client/Assets/Models/Armas, pela tabela aparencia.json de 2026-12-10: espadas de uma
# mao 901-903 e o machado 45 caem em costas_uma_mao; o espadao 904 em costas_duas_maos; as lancas 25-27 em costas_haste)
ESPADAS = ("lote3_08", "lote3_02", "lote2_01")
ESCUDOS_TODOS = tuple("escudo_%02d" % k for k in range(1, 13))

# angulo (graus da vertical), lado do cabo (+1 ombro direito), meio do cabo para o lado e para cima do Spine2 (m do
# jogo), ponto do cabo no quadro da arma, folga (cm do jogo) do mapa e o que vai por baixo
ENCAIXES = {
    "costas_uma_mao": dict(tipo="arma", angulo=40.0, lado=1.0, fora=0.17, cima=0.14, pega_y=-0.40, folga=1.0, modelos=ESPADAS),
    # o machado 45 (1,35 m, cabeca de 82 cm) tem o seu: com ele na lista das espadas elas ficavam mais longe das costas
    # (para valer, a linha do 45 em aparencia.json precisa de "costas": "costas_machado")
    "costas_machado": dict(tipo="arma", angulo=40.0, lado=1.0, fora=0.17, cima=0.14, pega_y=-0.40, folga=1.0, modelos=("lote2_14",)),
    "costas_duas_maos": dict(tipo="arma", angulo=30.0, lado=1.0, fora=0.15, cima=0.14, pega_y=-0.40, folga=1.0, modelos=("lote3_12",)),
    "costas_haste": dict(tipo="arma", angulo=20.0, lado=1.0, fora=0.12, cima=0.14, pega_y=-0.40, folga=1.0, modelos=("lote2_15", "lote2_09")),
    # duas armas: so espadas (o machado 45 nao faz par, DualWieldRules.ChaosDragonAxe)
    "costas_dual_direita": dict(tipo="arma", angulo=40.0, lado=1.0, fora=0.17, cima=0.14, pega_y=-0.40, folga=1.0, modelos=ESPADAS),
    "costas_dual_esquerda": dict(tipo="arma", angulo=40.0, lado=-1.0, fora=0.17, cima=0.14, pega_y=-0.40, folga=1.5, modelos=ESPADAS,
                                 por_baixo=("costas_dual_direita",)),
    "costas_escudo": dict(tipo="escudo", desce=0.13, folga=2.5, modelos=ESCUDOS_TODOS, por_baixo=("costas_uma_mao", "costas_machado")),
    # escudo sozinho (sem arma por baixo): o cliente de hoje usa costas_escudo nos dois casos; esta chave so vale se o
    # cliente passar a escolher por ela quando nao ha arma (proposta; sem isso fica ignorada)
    "costas_escudo_sem_arma": dict(tipo="escudo", desce=0.13, folga=1.0, modelos=ESCUDOS_TODOS),
}
ORDEM = ("costas_uma_mao", "costas_machado", "costas_duas_maos", "costas_haste", "costas_dual_direita", "costas_dual_esquerda", "costas_escudo", "costas_escudo_sem_arma")
INCLINA = np.arange(-20.0, 20.01, 1.0)
ALVO = 1.0          # cm: o mais perto da pele que a peca fica no pior quadro (a medida e por vertice e por amostra da peca: 1 cm cobre o vao entre eles)


def unit(v):
    v = np.asarray(v, float)
    return v / np.linalg.norm(v)


def rot(axis, deg):
    a = unit(axis)
    t = math.radians(deg)
    K = np.array([[0, -a[2], a[1]], [a[2], 0, -a[0]], [-a[1], a[0], 0]])
    return np.eye(3) + math.sin(t) * K + (1 - math.cos(t)) * K @ K


def tris_of(g, mesh_index):
    out, off = [], 0
    for p in g.doc["meshes"][mesh_index]["primitives"]:
        out.append(g.accessor(p["indices"])[:, 0].astype(int) + off)
        off += g.doc["accessors"][p["attributes"]["POSITION"]]["count"]
    return np.concatenate(out).reshape(-1, 3)


def surface(path, dens):
    """Pontos na superficie de um modelo pronto (arma ou escudo), no quadro dele."""
    g = Glb(path)
    rng = np.random.default_rng(7)
    Ps, Ts, off = [], [], 0
    for i, nd in enumerate(g.doc["nodes"]):
        if "mesh" in nd:
            p, _, _ = g.mesh_data(i)
            M = g.node_world(i)
            Ps.append(p @ M[:3, :3].T + M[:3, 3])
            Ts.append(tris_of(g, nd["mesh"]) + off)
            off += len(p)
    P, T = np.concatenate(Ps), np.concatenate(Ts)
    a = np.linalg.norm(np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]), axis=1) / 2
    k = np.clip(np.ceil(a * dens), 1, 40).astype(int)
    ti = np.repeat(np.arange(len(T)), k)
    u, v = rng.random(len(ti)), rng.random(len(ti))
    f = u + v > 1
    u[f], v[f] = 1 - u[f], 1 - v[f]
    X = P[T[ti, 0]] * (1 - u - v)[:, None] + P[T[ti, 1]] * u[:, None] + P[T[ti, 2]] * v[:, None]
    return np.concatenate([P, X])


class Costas:
    def __init__(self, path, peg):
        self.g = Glb(path)
        self.sk = Skeleton(self.g)
        sk = self.sk
        self.clips = self.g.clips()
        self.sp = sk.index["Spine2"]
        bw = sk.bind_world
        o = bw[self.sp][:3, 3]
        left = unit(bw[sk.index["LeftArm"]][:3, 3] - bw[sk.index["RightArm"]][:3, 3])
        up = unit(np.array([0.0, 1.0, 0.0]) - left * left[1])
        back = np.cross(up, left)
        self.B = np.eye(4)
        self.B[:3, :3] = np.stack([left, up, back], 1)           # colunas: esquerda, cima, costas
        self.B[:3, 3] = o
        self.wscale = float(np.linalg.norm(np.array(peg["uma_mao_direita"]["matriz"], float)[:3, 0]))
        self.sets = {k: self._skin_set(p) for k, p in (("corpo", ("Body_",)), ("armadura", ("Set1_",)))}
        self.frames = []
        for name, step in CLIPES:
            c = self.clips[name]
            L = max(tr[p][0][-1] for tr in c.values() for p in tr)
            n = int(round(L * 30))
            for k in range(0, n + 1, step):
                self.frames.append((name, min(k / 30, L), sk.fk(sk.sample(c, min(k / 30, L)))))
        self.posed = {k: [self._in_B(W, S) for _, _, W in self.frames] for k, S in self.sets.items()}
        self.maps = {k: self._map(v) for k, v in self.posed.items()}
        self._surf = {}

    # ---------------------------------------------------------------- pele
    def _skin_set(self, prefix):
        g, sk = self.g, self.sk
        P, J, W, N, T, off = [], [], [], [], [], 0
        for i, nd in enumerate(g.doc["nodes"]):
            if "mesh" in nd and "skin" in nd and nd["name"].startswith(prefix):
                p, j, w = g.mesh_data(i)
                nn = g.mesh_normals(i)
                P.append(p); J.append(j); W.append(w); N.append(nn if nn is not None else np.zeros_like(p))
                T.append(tris_of(g, nd["mesh"]) + off)
                off += len(p)
        P, J, W, N, T = map(np.concatenate, (P, J, W, N, T))
        # pontos no meio dos triangulos (1 por cm2 do jogo): a pele entre os vertices tambem conta (a placa das costas
        # da Armadura 1 tem triangulos grandes; so com vertices a arma parecia longe e atravessava a placa)
        a = np.linalg.norm(np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]), axis=1) / 2
        k = np.clip(np.floor(a * CM * CM).astype(int), 0, 200)
        ti = np.repeat(np.arange(len(T)), k)
        rng = np.random.default_rng(3)
        u, v = rng.random(len(ti)), rng.random(len(ti))
        f = u + v > 1
        u[f], v[f] = 1 - u[f], 1 - v[f]
        tri, bary = T[ti], np.stack([1 - u - v, u, v], 1).astype(np.float32)
        dom = np.array(sk.names)[J[np.arange(len(J)), W.argmax(1)]]
        part = np.where([("Arm" in d) or ("Hand" in d) or ("Shoulder" in d) for d in dom], "braco",
                        np.where([("Leg" in d) or ("Foot" in d) or ("Toe" in d) for d in dom], "perna",
                                 np.where([d.startswith(("Head", "Neck")) for d in dom], "cabeca", "tronco")))
        return dict(P=P, J=J, W=W, N=N, tri=tri, bary=bary, part=np.concatenate([part, part[tri[:, 0]]]))

    def _in_B(self, world, S):
        """Pele e normais da pose dada, levadas para o quadro B pelo osso Spine2 (como a arma presa a ele as ve)."""
        M = world @ self.sk.ibm
        Ph = np.concatenate([S["P"], np.ones((len(S["P"]), 1))], 1)
        V = np.zeros((len(Ph), 3))
        Nn = np.zeros((len(Ph), 3))
        for k in range(S["J"].shape[1]):
            m = M[S["J"][:, k]]
            wk = S["W"][:, k:k + 1]
            V += wk * np.einsum("vij,vj->vi", m, Ph)[:, :3]
            Nn += wk * np.einsum("vij,vj->vi", m[:, :3, :3], S["N"])
        b = S["bary"][:, :, None]
        V = np.concatenate([V, (V[S["tri"]] * b).sum(1)])
        Nn = np.concatenate([Nn, (Nn[S["tri"]] * b).sum(1)])
        T = np.linalg.inv(self.B) @ self.sk.bind_world[self.sp] @ np.linalg.inv(world[self.sp])
        V = V @ T[:3, :3].T + T[:3, 3]
        Nn = Nn @ T[:3, :3].T
        return V.astype(np.float32), (Nn / np.maximum(np.linalg.norm(Nn, axis=1, keepdims=True), 1e-12)).astype(np.float32)

    # ---------------------------------------------------------------- mapa das costas
    LO = np.array([-0.70, -1.60]) / SCALE
    SHAPE = (int(round(1.40 * 100)), int(round(2.80 * 100)))

    def _cells(self, X):
        ij = np.floor((X[:, :2] - self.LO) / CELL).astype(int)
        ok = (ij[:, 0] >= 0) & (ij[:, 0] < self.SHAPE[0]) & (ij[:, 1] >= 0) & (ij[:, 1] < self.SHAPE[1])
        return ij, ok

    def _map(self, posed, extra=None):
        H = np.full(self.SHAPE, -np.inf)
        clouds = [V for V, _ in posed] + ([extra] if extra is not None else [])
        for V in clouds:
            ij, ok = self._cells(V)
            np.maximum.at(H, (ij[ok, 0], ij[ok, 1]), V[ok, 2])
        D = H.copy()                                              # uma celula para cada lado
        for dx in (-1, 0, 1):
            for dy in (-1, 0, 1):
                D = np.maximum(D, np.roll(np.roll(H, dx, 0), dy, 1))
        return D

    # ---------------------------------------------------------------- pecas
    def surf(self, name):
        if name not in self._surf:
            if name.startswith("escudo"):
                self._surf[name] = surface(os.path.join(ESCUDOS, name + ".glb"), 2e4 / (SCALE * SCALE))   # em metros do jogo
            else:
                self._surf[name] = surface(os.path.join(ARMAS, name + ".glb"), 2e4)
        return self._surf[name]

    def pose_B(self, e, tilt, gap):
        """4x4: quadro da peca (arma: unidades da arma; escudo: modelo) -> quadro B."""
        M = np.eye(4)
        if e["tipo"] == "escudo":
            # escudo em metros do jogo: a escala do heroi entra na matriz (direita, cima, costas de B)
            M[:3, :3] = np.stack([[-1.0, 0, 0], [0, 1.0, 0], [0, 0, 1.0]], 1) @ rot([1.0, 0, 0], tilt) / SCALE
            M[:3, 3] = [0.0, -e["desce"] / SCALE, gap]
            return M
        a = math.radians(e["angulo"])
        tip = np.array([e["lado"] * math.sin(a), -math.cos(a), 0.0])          # B: (esquerda, cima, costas)
        K = np.array([0.0, 0.0, 1.0])
        R = rot(np.cross(K, tip), tilt)
        tip, K = R @ tip, R @ K
        s = self.wscale
        # B (esquerda, cima, costas) e um quadro canhoto (determinante -1). Para a arma sair como ROTACAO no osso, e nao
        # como espelho, o trio da arma em B tambem tem de ser canhoto: X da arma = -K (a espessura da lamina, o eixo em
        # que as armas sao quase simetricas), Y = ponta, Z = K x ponta. Com +K a matriz saia com determinante negativo e o
        # jogo mostrava a arma espelhada (a lanca 27 chegava a 9 cm de diferenca).
        M[:3, :3] = np.stack([-K * s, tip * s, np.cross(K, tip) * s], 1)
        grip = np.array([-e["lado"] * e["fora"] / SCALE, e["cima"] / SCALE, 0.0]) + R @ np.array([0.0, 0.0, gap])
        M[:3, 3] = grip - tip * s * e["pega_y"]
        return M

    def place(self, e, Hmap):
        """Inclinacao e distancia para tras: a menor distancia que deixa toda peca da lista a folga do mapa, para cada
        inclinacao; fica a que deixa a peca mais perto, em media."""
        best = None
        for tilt in (INCLINA if e["tipo"] == "arma" else np.arange(-12.0, 12.01, 1.0)):
            need, pts = -np.inf, []
            for m in e["modelos"]:
                X = self.surf(m) @ self.pose_B(e, tilt, 0.0)[:3, :3].T + self.pose_B(e, tilt, 0.0)[:3, 3]
                ij, ok = self._cells(X)
                h = np.full(len(X), -np.inf)
                h[ok] = Hmap[ij[ok, 0], ij[ok, 1]]
                hit = np.isfinite(h)
                # a distancia entra pelo eixo "costas" da peca girada; para pouca inclinacao, ~ o eixo de B
                need = max(need, float((h[hit] + e["folga"] / CM - X[hit, 2]).max()) if hit.any() else -np.inf)
                pts.append((X, h, hit))
            gap = need / math.cos(math.radians(tilt))
            mean = np.mean(np.concatenate([X[hit, 2] + gap * math.cos(math.radians(tilt)) - h[hit] for X, h, hit in pts]))
            if best is None or mean < best[0]:
                best = (mean, tilt, gap)
        return best[1], best[2], best[0]

    def world(self, M_B):
        return self.B @ M_B

    def local(self, M_B):
        """Matriz no espaco do osso Spine2, no formato de pegadas.json."""
        local = np.linalg.inv(self.sk.bind_world[self.sp]) @ self.world(M_B)
        s = float(np.linalg.norm(local[:3, 0]))
        return {"osso": "Spine2", "matriz": [[float(x) for x in row] for row in local],
                "translation": [float(x) for x in local[:3, 3]], "rotation": [float(x) for x in mat_to_quat(local[:3, :3] / s)],
                "scale": [s, s, s]}

    # ---------------------------------------------------------------- medidas
    def measure(self, M_B, model, sets=("corpo", "armadura"), chao=True):
        """Por roupa: menor distancia (cm) da peca a pele e quanto entra, por parte do corpo, no pior quadro; mais a
        altura minima da peca acima do chao (cm) e o quadro."""
        X = (self.surf(model) @ M_B[:3, :3].T + M_B[:3, 3]).astype(np.float32)
        X = X[::max(1, len(X) // 1500)]
        lo, hi = X.min(0) - 0.05, X.max(0) + 0.05
        out = {}
        for sname in sets:
            S = self.sets[sname]
            res = {}
            for k, (V, Nn) in enumerate(self.posed[sname]):
                m = np.all((V > lo) & (V < hi), axis=1)
                # so a pele que pode chegar perto: a peca esta atras das costas, a pele da frente nao conta
                m &= V[:, 2] > X[:, 2].min() - 0.03
                if not m.any():
                    continue
                Vm, Nm, pm = V[m], Nn[m], S["part"][m]
                for c in range(0, len(X), 512):
                    diff = X[c:c + 512, None, :] - Vm[None, :, :]
                    d = np.linalg.norm(diff, axis=2)
                    j = d.argmin(1)
                    dm = d[np.arange(len(j)), j]
                    side = np.einsum("ij,ij->i", diff[np.arange(len(j)), j], Nm[j])
                    for part in np.unique(pm[j]):
                        sel = pm[j] == part
                        r = res.setdefault(part, [1e9, 0.0, None, None])
                        dmin = float(dm[sel].min()) * CM
                        if dmin < r[0]:
                            r[0], r[2] = dmin, self.frames[k][:2]
                        inside = sel & (side < 0) & (dm < 0.03)
                        # a normal do vertice mais perto engana nas quinas (placas da armadura): so conta como dentro se
                        # houver pele atras do ponto na mesma coluna (1 cm em volta, na direcao das costas)
                        dep = 0.0
                        for q in np.where(inside)[0]:
                            p = X[c + q]
                            col = (np.abs(Vm[:, 0] - p[0]) < CELL) & (np.abs(Vm[:, 1] - p[1]) < CELL) & (Vm[:, 2] > p[2])
                            if col.any():
                                dep = max(dep, float(Vm[col, 2].max() - p[2]) * CM)
                        if dep > 0:
                            if dep > r[1]:
                                r[1], r[3] = dep, self.frames[k][:2]
            out[sname] = res
        if not chao:
            return out
        # chao: a peca levada ao mundo pelo Spine2 de cada quadro
        low, at = 1e9, None
        T0 = self.world(np.eye(4))
        Xw = X @ T0[:3, :3].T + T0[:3, 3]
        Xs = Xw @ np.linalg.inv(self.sk.bind_world[self.sp])[:3, :3].T + np.linalg.inv(self.sk.bind_world[self.sp])[:3, 3]
        for name, t, W in self.frames:
            Y = Xs @ W[self.sp][:3, :3].T + W[self.sp][:3, 3]
            if Y[:, 1].min() * CM < low:
                low, at = float(Y[:, 1].min()) * CM, (name, t)
        out["chao"] = (low, at)
        return out

    def between(self, MA, ma, MB, mb):
        """Menor distancia (cm) entre duas pecas paradas nas costas."""
        A = self.surf(ma) @ MA[:3, :3].T + MA[:3, 3]
        Bp = self.surf(mb) @ MB[:3, :3].T + MB[:3, 3]
        A, Bp = A[::max(1, len(A) // 3000)], Bp[::max(1, len(Bp) // 3000)]
        best = 1e9
        for c in range(0, len(A), 512):
            best = min(best, float(np.linalg.norm(A[c:c + 512, None, :] - Bp[None, :, :], axis=2).min()))
        return best * CM


def build(hero_path, peg, log=print, keys=None):
    """keys: so estas chaves sao achadas de novo; as outras costas_* vem de peg como estao (servem de "por baixo")."""
    C = Costas(hero_path, peg)
    log("quadros medidos: %d (%s)" % (len(C.frames), ", ".join("%s a cada %d" % c for c in CLIPES)))
    placed, fits = {}, {}
    for key in ORDEM:
        e = ENCAIXES[key]
        if keys is not None and key not in keys and key in peg:
            placed[key] = np.linalg.inv(C.B) @ C.sk.bind_world[C.sp] @ np.array(peg[key]["matriz"], float)
            fits[key] = peg[key]
            log("%-22s mantida da entrada" % key)
            continue
        Hmap = np.maximum(C.maps["corpo"], C.maps["armadura"])
        under = []
        for u in e.get("por_baixo", ()):
            for m in ENCAIXES[u]["modelos"]:
                under.append(C.surf(m) @ placed[u][:3, :3].T + placed[u][:3, 3])
        if under:
            Hmap = np.maximum(Hmap, C._map([], np.concatenate(under).astype(np.float32)))
        tilt, gap, mean = C.place(e, Hmap)
        # acerto fino: o mapa e conservador (celula alargada); com a distancia de verdade (pele mais perto, em todo quadro,
        # corpo nu e Armadura 1), a peca chega ate ALVO cm da pele; com o que vai por baixo, ate a folga pedida dele
        for _ in range(2):
            M = C.pose_B(e, tilt, gap)
            skin = min([r[0] for m in e["modelos"] for s, res in C.measure(M, m, chao=False).items() for r in res.values()] or [99.0])
            step = skin - ALVO
            if under:
                over = min(C.between(M, m, placed[u], mu) for m in e["modelos"] for u in e["por_baixo"] for mu in ENCAIXES[u]["modelos"])
                step = min(step, over - e["folga"])
            log("   %-20s distancia %.1f cm: pele mais perto %.1f cm%s" % (key, gap * CM, skin, ("; peca de baixo %.1f cm" % over) if under else ""))
            gap -= step / CM
        M = C.pose_B(e, tilt, gap)
        placed[key] = M
        fits[key] = dict(C.local(M), costas={"inclinacao_graus": float(tilt), "atras_do_osso_cm": float(gap * CM),
                                             "folga_pedida_cm": e["folga"], "media_acima_do_mapa_cm": float(mean * CM)})
        log("%-22s inclinacao %+5.1f graus, %.1f cm atras do Spine2 (media %.1f cm acima do mapa das costas)" % (key, tilt, gap * CM, mean * CM))
    fits["costas_arco"] = dict(fits["costas_uma_mao"], costas={"nota": "so a entrada (o arco nao se guarda); e a de costas_uma_mao, nao medida com arco"})
    return C, placed, fits


def main():
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    opts = {a.split("=")[0]: (a.split("=", 1)[1] if "=" in a else True) for a in sys.argv[1:] if a.startswith("--")}
    src, pin, pout = args
    if "--raiz" in opts:                     # rodando de uma copia desta pasta: onde estao os modelos das armas e dos escudos
        global ARMAS, ESCUDOS
        ARMAS = os.path.join(opts["--raiz"], "Client", "Assets", "Models", "Armas")
        ESCUDOS = os.path.join(opts["--raiz"], "Client", "Assets", "Models", "Escudos")
    peg = json.load(open(pin, encoding="utf-8"))
    C, placed, fits = build(src, peg, keys=opts["--chaves"].split(",") if "--chaves" in opts else None)
    out = dict(peg)
    out["_leia_costas"] = ("costas_* (costas.py): arma e escudo guardados nas costas, no espaco do osso Spine2; arma no quadro das "
                           "armas prontas, escudo no dos escudos prontos (metros: escala 1/1,8). Medidos contra corpo nu e Armadura 1 em "
                           "IdleFist, WalkFist e RunFist. 'costas' = como cada um foi achado (informacao; o cliente le so a matriz).")
    out.update(fits)
    json.dump(out, open(pout, "w", encoding="utf-8"), indent=1)
    print("gravado:", pout)


if __name__ == "__main__":
    main()
