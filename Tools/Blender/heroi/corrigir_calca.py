# -*- coding: utf-8 -*-
"""Refaz os pesos do meio da calca do conjunto 1 (Set1_Pants.005): simetricos e sem rasgar andando (2026-12-10).

    python corrigir_calca.py <entrada.glb> <saida.glb> [--passos=300] [--quadros=6] [--teto=20] [--meio=8,13] [--altura=...]
    python limpar_pesos.py <entrada.glb> <saida.glb> --conferir          (prova que so os pesos mudaram)
    python medir_calca.py <arquivo.glb> --clipes=Walk,Run,Idle,Attack     (antes x depois)

O defeito: os paineis da frente e de tras, que cruzam o meio do gancho ate perto do joelho, tinham pesos das duas
coxas misturados de modo diferente em cada lado (214 vertices da esquerda com mais de 30% da coxa direita, 80 na
direita). Andando e correndo, as arestas do meio da calca esticavam ate 2-3x, mais de um lado que do outro.

Tecnica: otimizacao dos pesos, so com os dados do proprio arquivo (posicao de descanso, triangulos, esqueleto e os 34
clipes; nada de modelo ou imagem de fora).
  regiao    faixa do meio da Set1_Pants: altura 26-66 cm (rampas de 6 cm nas pontas) e |z| ate 8 cm (some ate 13 cm). Fora
            dela nada muda; dentro, a pertenca m (0 a 1) diz o quanto o vertice pode se afastar do peso antigo.
  ossos     Hips, Spine, Spine1, LeftUpLeg, RightUpLeg, LeftLeg, RightLeg (pesos por softmax: sempre >= 0, soma 1).
  custo     (1) estiramento: soma, em QUADROS quadros de cada um dos 34 clipes, de ((comprimento - descanso) / descanso)^2
            de toda aresta que toca a regiao (descanso com piso de 3 mm, para aresta minuscula nao mandar em tudo),
            mais TETO_PESO x o que passar de 30% ao quadrado (sem isso a soma aceita poucos picos de 3-4x);
            (2) simetria: LAMBDA x distancia entre o peso do vertice e o peso espelhado (E<->D) da vizinhanca do ponto
            espelhado, media gaussiana de 8 mm na mesma camada (distancia ate a coxa parecida), porque a malha nao e
            espelhada vertice a vertice; (3) apego: MU x (1 + 20 (1 - m)) x distancia ao peso antigo, para a borda
            da regiao casar com o resto da calca.
  descida   Adam, PASSOS passos, taxa 0,05. Depois ficam os 4 maiores ossos de cada vertice e a soma volta a 1.
So JOINTS_0/WEIGHTS_0 da Set1_Pants mudam, gravados no proprio buffer (mesmo tamanho, mesma ordem de vertices).

Sem o Blender: so os pesos mudam, e a conta precisa da malha na ordem do arquivo do jogo e de todos os clipes; o
importador do Blender junta e reparte vertices, e a maquina nao tem memoria para ele junto com o jogo aberto.

O que NAO resolve (medido, ver Documentation/Reports/2026-12-10_pesos_calca/MEDIDAS.md): a coxa atravessa os paineis
quando sobe para a frente (38 graus andando, 75 correndo). Painel preso ao quadril, ou cada metade presa a sua coxa,
deixa a malha rasgar 3-10x; um termo que empurra o painel para a frente da coxa tambem piorou o estiramento sem tirar
o atravessamento. Isso so sai mudando a malha (abas separadas) ou com um osso proprio do painel.
"""
import sys
import time

import numpy as np

from glb import Glb, Skeleton
from limpar_pesos import _view, _write

MALHA = "Set1_Pants.005"
CORPO = "Body_Pants"
OSSOS = ["Hips", "Spine", "Spine1", "LeftUpLeg", "RightUpLeg", "LeftLeg", "RightLeg"]
ALTURA = (0.26, 0.32, 0.60, 0.66)   # m: sobe de 26 a 32 cm, desce de 60 a 66 cm
MEIO_CM = (8.0, 13.0)               # |z|: regiao inteira ate 8 cm, some ate 13 cm
LAMBDA, MU = 1.0, 0.05
PISO = 0.003                        # m, piso do comprimento de descanso no custo
SIGMA, CAMADA = 0.008, 0.008        # m, espelho: raio gaussiano e diferenca maxima de distancia ate a coxa
TAXA = 0.05
TETO, TETO_PESO = 0.3, 20.0         # alem de 30% de estica/encolhe, a aresta pesa TETO_PESO vezes mais (corta os picos)


def ramp(x, a, b):
    t = np.clip((x - a) / (b - a), 0.0, 1.0)
    return t * t * (3 - 2 * t)


def edges_of(g, node):
    out, off = [], 0
    for p in g.doc["meshes"][g.doc["nodes"][node]["mesh"]]["primitives"]:
        out.append(g.accessor(p["indices"])[:, 0].astype(int) + off)
        off += g.doc["accessors"][p["attributes"]["POSITION"]]["count"]
    T = np.concatenate(out).reshape(-1, 3)
    return np.unique(np.sort(np.concatenate([T[:, [0, 1]], T[:, [1, 2]], T[:, [2, 0]]]), 1), axis=0)


def nearest_dist(A, B):
    d = np.empty(len(A))
    for a in range(0, len(A), 400):
        d[a:a + 400] = np.sqrt(((A[a:a + 400, None] - B[None]) ** 2).sum(-1).min(1))
    return d


def region(P):
    y, z = P[:, 1], np.abs(P[:, 2]) * 100
    return ramp(y, ALTURA[0], ALTURA[1]) * (1 - ramp(y, ALTURA[2], ALTURA[3])) * (1 - ramp(z, *MEIO_CM))


def panels(g):
    """Paineis da frente e de tras (so para medir): longe da coxa (> 2,4 cm da Body_Pants, rampa de 1,2), no meio
    (|z| < 7, some ate 10 cm), fora do gancho (|x| > 6,5, rampa de 5) e entre 30 e 63 cm de altura; pertenca > 0,5."""
    P, _, _ = g.mesh_data(g.node_index(MALHA))
    B, _, _ = g.mesh_data(g.node_index(CORPO))
    d = nearest_dist(P, B)
    x, y, z = P[:, 0], P[:, 1], np.abs(P[:, 2]) * 100
    m = ramp(d * 100, 1.2, 2.4) * (1 - ramp(z, 7.0, 10.0)) * ramp(np.abs(x) * 100, 5.0, 6.5)
    m *= ramp(y, 0.30, 0.33) * (1 - ramp(y, 0.60, 0.63))
    return m > 0.5, d


def optimize(g, sk, passos=300, quadros=6, log=print):
    n = g.node_index(MALHA)
    P, J0, W0 = g.mesh_data(n)
    B, _, _ = g.mesh_data(g.node_index(CORPO))
    d = nearest_dist(P, B)
    V, nj = len(P), len(sk.names)
    old = np.zeros((V, nj))
    for k in range(J0.shape[1]):
        np.add.at(old, (np.arange(V), J0[:, k]), W0[:, k])
    names = [s.split(":")[-1] for s in sk.names]
    bi = np.array([names.index(b) for b in OSSOS])
    bswap = np.array([OSSOS.index(b.replace("Left", "#").replace("Right", "Left").replace("#", "Right")) for b in OSSOS])
    m = region(P)
    free = np.where(m > 0.02)[0]
    nf = len(free)
    pos = -np.ones(V, int)
    pos[free] = np.arange(nf)

    clips = g.clips()
    worlds = []
    for c in clips.values():
        T = max(tr[p][0][-1] for tr in c.values() for p in tr)
        worlds += [sk.fk(sk.sample(c, T * (q + 0.5) / quadros)) for q in range(quadros)]
    nF = len(worlds)
    Ph = np.c_[P, np.ones(V)]
    G = np.zeros((nF, nf, len(bi), 3), np.float32)
    Qfix = np.zeros((nF, V, 3), np.float32)
    for f, w in enumerate(worlds):
        M = w @ sk.ibm
        Qfix[f] = sk.skin(w, P, J0, W0)
        for k, b in enumerate(bi):
            G[f, :, k] = (Ph[free] @ M[b].T)[:, :3]

    E = edges_of(g, n)
    E = E[(pos[E[:, 0]] >= 0) | (pos[E[:, 1]] >= 0)]
    l0 = np.linalg.norm(P[E[:, 0]] - P[E[:, 1]], axis=1)
    E, l0 = E[l0 > 1e-5], l0[l0 > 1e-5]
    sc = 1 / np.maximum(l0, PISO)

    Pm = P * np.array([1, 1, -1])
    S = np.zeros((nf, nf), np.float32)
    for a in range(0, nf, 400):
        v = free[a:a + 400]
        d2 = ((Pm[v][:, None] - P[free][None]) ** 2).sum(-1)
        K = np.exp(-d2 / (2 * SIGMA ** 2)) * (np.abs(d[v][:, None] - d[free][None]) < CAMADA)
        K[d2 > 9 * SIGMA ** 2] = 0
        S[a:a + 400] = K / np.maximum(K.sum(1, keepdims=True), 1e-12)
    has_mirror = S.sum(1) > 0.5

    w0 = old[free][:, bi]
    w0 = w0 / np.maximum(w0.sum(1, keepdims=True), 1e-9)
    cm = (MU * (1 + 20 * (1 - m[free])))[:, None]
    zl = np.log(np.maximum(w0, 1e-4))
    mA, vA = np.zeros_like(zl), np.zeros_like(zl)
    t0 = time.time()
    for it in range(passos):
        ez = np.exp(zl - zl.max(1, keepdims=True))
        w = ez / ez.sum(1, keepdims=True)
        gw, Es = np.zeros_like(w), 0.0
        for f in range(nF):
            Q = Qfix[f].astype(np.float64)
            Q[free] = np.einsum("vb,vbk->vk", w, G[f])
            e = Q[E[:, 0]] - Q[E[:, 1]]
            L = np.linalg.norm(e, axis=1) + 1e-12
            r = (L - l0) * sc
            ex = np.sign(r) * np.maximum(np.abs(r) - TETO, 0)
            Es += (r * r).sum() + TETO_PESO * (ex * ex).sum()
            ge = (2 * (r + TETO_PESO * ex) * sc / L)[:, None] * e
            gQ = np.zeros((V, 3))
            np.add.at(gQ, E[:, 0], ge)
            np.add.at(gQ, E[:, 1], -ge)
            gw += np.einsum("vk,vbk->vb", gQ[free], G[f])
        gw /= nF
        tgt = (S @ w)[:, bswap]
        gw += np.where(has_mirror[:, None], 2 * LAMBDA * (w - tgt), 0) + 2 * cm * (w - w0)
        gz = w * (gw - (gw * w).sum(1, keepdims=True))
        mA = 0.9 * mA + 0.1 * gz
        vA = 0.999 * vA + 0.001 * gz * gz
        zl -= TAXA * (mA / (1 - 0.9 ** (it + 1))) / (np.sqrt(vA / (1 - 0.999 ** (it + 1))) + 1e-8)
        if it % 50 == 0 or it == passos - 1:
            log("passo %d: estiramento %.1f, assimetria %.2f (%.0f s)" % (
                it, Es / nF, LAMBDA * ((w - tgt) ** 2)[has_mirror].sum(), time.time() - t0))
    ez = np.exp(zl - zl.max(1, keepdims=True))
    w = ez / ez.sum(1, keepdims=True)
    X = old.copy()
    X[free] = 0
    X[np.ix_(free, bi)] = w
    top = np.argsort(-X, 1)[:, :4]
    W = np.take_along_axis(X, top, 1)
    W[W < 1e-4] = 0
    W /= W.sum(1, keepdims=True)
    order = np.argsort(top, 1)
    return np.take_along_axis(top, order, 1), np.take_along_axis(W, order, 1), nf


def apply(g, J, W):
    """Grava JOINTS_0/WEIGHTS_0 da Set1_Pants no proprio buffer, primitiva por primitiva."""
    n = g.node_index(MALHA)
    blob = bytearray(g.bin)
    off = 0
    for p in g.doc["meshes"][g.doc["nodes"][n]["mesh"]]["primitives"]:
        at = p["attributes"]
        js, jstep, ja = _view(g, at["JOINTS_0"])
        ws, wstep, wa = _view(g, at["WEIGHTS_0"])
        assert ja["componentType"] == 5121 and wa["componentType"] == 5126, "so JOINTS u8 e WEIGHTS float"
        c = ja["count"]
        _write(blob, js, jstep, J[off:off + c], np.uint8)
        _write(blob, ws, wstep, W[off:off + c], np.float32)
        off += c
    g.bin = bytes(blob)


def main():
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    opts = {a.split("=")[0]: a.split("=", 1)[1] for a in sys.argv[1:] if a.startswith("--") and "=" in a}
    g = Glb(args[0])
    sk = Skeleton(g)
    global MEIO_CM, ALTURA, TETO_PESO
    if "--meio" in opts:
        MEIO_CM = tuple(float(v) for v in opts["--meio"].split(","))
    if "--altura" in opts:
        ALTURA = tuple(float(v) for v in opts["--altura"].split(","))
    TETO_PESO = float(opts.get("--teto", TETO_PESO))
    J, W, nf = optimize(g, sk, int(opts.get("--passos", 300)), int(opts.get("--quadros", 6)))
    apply(g, J, W)
    g.save(args[1])
    print("%d vertices da Set1_Pants refeitos; gravado %s" % (nf, args[1]))


if __name__ == "__main__":
    main()
