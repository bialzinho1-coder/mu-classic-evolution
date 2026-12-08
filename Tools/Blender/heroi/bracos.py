# -*- coding: utf-8 -*-
"""Confere se os bracos de um heroi .glb se movem como bracos de gente, clipe a clipe, quadro a quadro (rodada 168).

    python bracos.py <heroi.glb> [--clipes=Idle,Walk,...] [--quadros] [--sem-folga] [--json=saida.json] [--txt=saida.txt]

Tudo e medido em relacao ao TRONCO (o osso do peito), nao ao mundo: um braco "para tras" e para tras das costas do
personagem, mesmo com ele inclinado. Angulos em graus.

  fora      abertura lateral do braco: quanto o braco (ombro->cotovelo) sai do lado do tronco (0 = colado, 90 = em cruz)
  tras      quanto o braco vai para tras do plano das costas (0 = no plano; frente = negativo)
  sobe      elevacao do braco em relacao a "pendurado" (0 = para baixo, 90 = horizontal, 180 = para cima)
  cotovelo  flexao do cotovelo NO SENTIDO NATURAL, medida no osso do braco (0 = esticado, negativo = dobrou ao
            contrario/hiperextensao); "lado" = quanto o antebraco sai do plano em que o cotovelo dobra (dobra para o lado)
  giro      rotacao do ombro (do braco em torno dele mesmo): 0 = cotovelo aponta para tras e dobra para a frente, como
            num braco solto; + = rodado para dentro (cotovelo aponta para fora); - = rodado para fora (cotovelo para dentro)
  antebraco torcao do antebraco (mao em relacao ao braco): 0 = polegar para a frente com o braco solto; + = pronacao
            (palma para tras/para baixo); - = supinacao (palma para a frente/para cima)
  mao_tras  quanto a mao fica atras do plano das costas, em cm do jogo (negativo = na frente)
  folga     menor distancia (cm do jogo) entre a pele do antebraco/mao e a do tronco/pernas; "entra" = quantos cm a
            mao/antebraco passa para DENTRO do corpo (0 = nao atravessa). Uma conta sem armadura (corpo-base) e outra
            com a armadura do degrau 1 (manoplas grossas). "lamina" = o mesmo para o fio da arma. O descanso do modelo
            da os valores "de fabrica" para comparar

Limites de gente usados na conferencia (LIMITS): ver a tabela no fim do relatorio que este script imprime.
"""
import json
import sys

import numpy as np

from glb import Glb, Skeleton
from rig import Rig, angle, unit, swing

SCALE = 1.8
FPS = 30
X = np.array([1.0, 0.0, 0.0])
Y = np.array([0.0, 1.0, 0.0])
Z = np.array([0.0, 0.0, 1.0])

# faixa aceita de cada medida: (minimo, maximo). O que nao esta no clipe usa "*".
LIMITS = {
    "*": {"cotovelo": (5.0, 150.0), "lado": (-12.0, 12.0), "tras": (-200.0, 40.0), "giro": (-70.0, 80.0), "antebraco": (-90.0, 90.0)},
    "Idle": {"fora": (0.0, 20.0), "tras": (-25.0, 15.0), "giro": (-35.0, 45.0)},
    "Walk": {"fora": (0.0, 22.0), "tras": (-35.0, 20.0), "giro": (-35.0, 45.0)},
    "Run": {"fora": (0.0, 28.0), "tras": (-60.0, 35.0), "giro": (-35.0, 50.0)},
    "Hit": {"fora": (0.0, 40.0), "tras": (-60.0, 25.0)},
}
LABEL = {"fora": "abertura lateral", "tras": "para tras das costas", "sobe": "elevacao", "cotovelo": "flexao do cotovelo",
         "lado": "cotovelo dobra de lado", "giro": "rotacao do ombro", "antebraco": "torcao do antebraco", "mao_tras": "mao atras das costas (cm)",
         "folga_corpo": "sem armadura: folga (cm)", "entra_corpo": "sem armadura: entra (cm)",
         "lamina_corpo": "sem armadura: lamina (cm)", "lamina_entra_corpo": "sem arm.: lamina entra",
         "folga_armadura": "armadura 1: folga (cm)", "entra_armadura": "armadura 1: entra (cm)",
         "lamina_armadura": "armadura 1: lamina (cm)", "lamina_entra_armadura": "arm. 1: lamina entra"}
ENTER_MAX = 2.0      # cm que a mao/antebraco pode entrar no corpo antes de contar como atravessar
ORDER = ("fora", "tras", "sobe", "cotovelo", "lado", "giro", "antebraco", "mao_tras")
GAPS = ("folga_corpo", "entra_corpo", "lamina_corpo", "lamina_entra_corpo", "folga_armadura", "entra_armadura", "lamina_armadura", "lamina_entra_armadura")


# Conjuntos por tipo de arma (2026-12-07): IdleDual/Idle2H, WalkDual/Walk2H, RunDual/Run2H usam os limites do clipe
# base (Idle, Walk, Run). Excecoes NAO entram em silencio: cada uma fica em EXCECOES, com o motivo, e o relatorio
# imprime as que foram usadas. So vale o que esta escrito aqui; o resto segue a regra do clipe base.
SET_SUFFIXES = ("Dual", "2H")
EXCECOES = {}


def base_clip(clip):
    for suf in SET_SUFFIXES:
        if clip.endswith(suf) and clip[: -len(suf)] in ("Idle", "Walk", "Run"):
            return clip[: -len(suf)]
    return clip


def limits_for(clip):
    lim = dict(LIMITS["*"])
    lim.update(LIMITS.get(base_clip(clip), {}))
    for side_key, (lo_hi, _why) in EXCECOES.get(clip, {}).items():
        lim[side_key] = lo_hi
    return lim


def rot_only(m):
    u, _, vt = np.linalg.svd(m[:3, :3])
    r = u @ vt
    if np.linalg.det(r) < 0:
        u[:, -1] *= -1
        r = u @ vt
    return r


def signed(a, b, axis):
    """Angulo de a ate b em torno de axis (os dois projetados no plano perpendicular a axis)."""
    axis = unit(axis)
    a = a - axis * np.dot(a, axis)
    b = b - axis * np.dot(b, axis)
    if np.linalg.norm(a) < 1e-8 or np.linalg.norm(b) < 1e-8:
        return 0.0
    return float(np.degrees(np.arctan2(np.dot(np.cross(a, b), axis), np.dot(a, b))))


class Arms:
    def __init__(self, path, sets=("Body_", "Set1_", "Set0_")):
        self.g = Glb(path)
        self.sk = Skeleton(self.g)
        self.rig = Rig(self.sk)
        self.clips = self.g.clips()
        self.R0 = np.array([rot_only(m) for m in self.sk.bind_world])
        # peles para a folga, uma conta para cada roupa: o corpo-base e a armadura do degrau 1
        self.skins = {}
        for label, prefix in (("corpo", ("Body_", "Set0_")), ("armadura", ("Set1_",))):
            if not any(pre in sets for pre in prefix):
                continue
            sk_ = self._skin_set(prefix)
            if sk_ is not None:
                self.skins[label] = sk_
        self.weapon = None
        wn = self.g.find_nodes("Weapon_")
        if wn:
            try:
                from pegada import weapon_shape
                w = weapon_shape(self.g.mesh_data(wn[0])[0])
                w.update(bone=self.sk.nodes.index(self.g.parents().get(wn[0])), local=self.g.node_local(wn[0]))
                self.weapon = w
            except (ValueError, KeyError):
                self.weapon = None

    def _skin_set(self, prefix):
        sk = self.sk
        nodes = [i for i, nd in enumerate(self.g.doc["nodes"]) if "mesh" in nd and "skin" in nd and nd["name"].startswith(tuple(prefix))]
        if not nodes:
            return None
        P, J, W, N = [], [], [], []
        for n in nodes:
            p, j, w = self.g.mesh_data(n)
            nn = self.g.mesh_normals(n)
            P.append(p); J.append(j); W.append(w); N.append(nn if nn is not None else np.zeros_like(p))
        P, J, W, N = np.concatenate(P), np.concatenate(J), np.concatenate(W), np.concatenate(N)
        dom = np.array(sk.names)[J[np.arange(len(J)), W.argmax(1)]]
        arm = np.array([("Arm" in n) or ("Hand" in n) or ("Shoulder" in n) for n in dom])
        body = np.where(~arm & ~np.isin(dom, ["Head", "HeadTop_End", "Neck"]))[0]
        pick = {"corpo": body}
        for s in ("Left", "Right"):
            pick[s] = np.where(np.array([n.startswith(s + "Hand") or n == s + "ForeArm" for n in dom]))[0][::2]
        sel = np.concatenate([pick["corpo"], pick["Left"], pick["Right"]])
        a, b = len(pick["corpo"]), len(pick["corpo"]) + len(pick["Left"])
        return dict(P=P[sel], J=J[sel], W=W[sel], N=N[sel], corpo=slice(0, a), Left=slice(a, b), Right=slice(b, None))

    def _pose(self, world, S):
        """Vertices e normais do conjunto S na pose dada."""
        M = world @ self.sk.ibm
        Ph = np.concatenate([S["P"], np.ones((len(S["P"]), 1))], 1)
        V = np.zeros((len(Ph), 3))
        Nn = np.zeros((len(Ph), 3))
        for k in range(S["J"].shape[1]):
            m = M[S["J"][:, k]]
            wk = S["W"][:, k:k + 1]
            V += wk * np.einsum("vij,vj->vi", m, Ph)[:, :3]
            Nn += wk * np.einsum("vij,vj->vi", m[:, :3, :3], S["N"])
        ln = np.linalg.norm(Nn, axis=1, keepdims=True)
        return V, Nn / np.maximum(ln, 1e-12)

    @staticmethod
    def _gap(A, B, NB=None):
        """Menor distancia (cm do jogo) entre os pontos A e os pontos B, e quanto A entra em B: para cada ponto de A,
        olha o ponto de B mais perto e a normal dele; se A esta do lado de dentro, a fundura conta."""
        if len(A) == 0 or len(B) == 0:
            return float("nan"), 0.0
        lo, hi = A.min(0) - 0.06, A.max(0) + 0.06
        m = np.all((B > lo) & (B < hi), axis=1)
        near = B[m]
        if len(near) == 0:
            return 6.0 * SCALE, 0.0
        best, deep = 1e9, 0.0
        for k in range(0, len(A), 256):
            diff = A[k:k + 256, None, :] - near[None, :, :]
            d = np.linalg.norm(diff, axis=2)
            j = d.argmin(1)
            dm = d[np.arange(len(j)), j]
            best = min(best, float(dm.min()))
            if NB is not None:
                side = np.einsum("ij,ij->i", diff[np.arange(len(j)), j], NB[m][j])
                inside = (side < 0) & (dm < 0.03)
                if inside.any():
                    deep = max(deep, float((-side[inside]).max()))
        return best * SCALE * 100, deep * SCALE * 100

    def gaps(self, world):
        """{roupa: {Left/Right: (folga, fundura), lamina: (folga, fundura)}}"""
        out = {}
        for label, S in self.skins.items():
            V, Nn = self._pose(world, S)
            body, nb = V[S["corpo"]], Nn[S["corpo"]]
            r = {s: self._gap(V[S[s]], body, nb) for s in ("Left", "Right")}
            if self.weapon is not None:
                w = self.weapon
                M = world[w["bone"]] @ w["local"]
                sc = np.linalg.norm(M[:3, 0])
                o = M[:3, :3] @ w["origin"] + M[:3, 3]
                ax = (M[:3, :3] @ w["axis"]) / sc
                ts = np.linspace(w["guard"] + 0.15 * (w["tip"] - w["guard"]), w["tip"], 24) * sc
                r["lamina"] = self._gap(o[None, :] + ts[:, None] * ax[None, :], body, nb)
            out[label] = r
        return out

    def over_rest(self, world, name):
        i = self.sk.index[name]
        return rot_only(world[i]) @ self.R0[i].T

    def frame(self, world, gap=False):
        sk, rig = self.sk, self.rig
        p = lambda n: sk.pos(world, n)
        C = self.over_rest(world, "Spine2")                 # o peito: frente = C@X, cima = C@Y, direita = C@Z
        out = {}
        for s, sg in (("Left", -1.0), ("Right", 1.0)):
            ar = rig.arm[s]
            sh, el, wr = p(s + "Arm"), p(s + "ForeArm"), p(s + "Hand")
            a = C.T @ unit(el - sh)                         # braco no espaco do peito
            f = C.T @ unit(wr - el)
            m = {}
            m["fora"] = float(np.degrees(np.arcsin(np.clip(a[2] * sg, -1, 1))))
            m["tras"] = float(np.degrees(np.arcsin(np.clip(-a[0], -1, 1))))
            m["sobe"] = angle(a, -Y)
            # cotovelo: no referencial do osso do braco (o eixo natural da dobra vem do descanso do modelo)
            Da = self.over_rest(world, s + "Arm")
            fl = Da.T @ unit(wr - el)
            a0 = ar["a0"]
            h0 = unit(np.cross(a0, X))                      # eixo natural do cotovelo: dobra para a frente do corpo
            fwd0 = np.cross(h0, a0)
            m["cotovelo"] = float(np.degrees(np.arctan2(np.dot(fl, fwd0), np.dot(fl, a0))))
            m["lado"] = float(np.degrees(np.arcsin(np.clip(np.dot(fl, h0), -1, 1))))
            # rotacao do ombro: eixo da dobra do cotovelo comparado com o de um braco solto levado ate ali pelo menor giro
            h = C.T @ (Da @ h0)
            neutral = swing(-Y, a) @ Z
            m["giro"] = -sg * signed(neutral, h, a)
            # antebraco: lado do polegar comparado com o neutro (perpendicular ao eixo da dobra e ao antebraco)
            Dh = self.over_rest(world, s + "Hand")
            thumb = C.T @ (Dh @ ar["ah"])
            m["antebraco"] = -sg * signed(np.cross(h, f), thumb, f)
            m["mao_tras"] = float(-(C.T @ (wr - sh))[0]) * SCALE * 100
            out[s] = m
        if gap:
            for label, g in self.gaps(world).items():
                for s in ("Left", "Right"):
                    out[s]["folga_" + label], out[s]["entra_" + label] = g[s]
                if "lamina" in g:
                    out["Right"]["lamina_" + label], out["Right"]["lamina_entra_" + label] = g["lamina"]
        return out

    def clip_rows(self, name, fps=FPS, gap=False):
        clip = self.clips[name]
        length = max(tr[path][0][-1] for tr in clip.values() for path in tr)
        n = int(round(length * fps))
        rows = []
        for k in range(n + 1):
            t = min(k / fps, length)
            world = self.sk.fk(self.sk.sample(clip, t))
            row = self.frame(world, gap)
            row["t"] = t
            rows.append(row)
        return length, rows


def check(name, rows):
    """Faixa de cada medida, o pior quadro e a lista de quadros fora do limite."""
    lim = limits_for(name)
    res = {}
    for s in ("Left", "Right"):
        r = {}
        for k in ORDER + GAPS:
            if k not in rows[0][s] or np.isnan(rows[0][s][k]):
                continue
            if k.startswith(("entra", "lamina_entra")):
                lim = dict(lim)
                lim[k] = (0.0, ENTER_MAX)
            v = np.array([row[s][k] for row in rows])
            lo, hi = lim.get(k, (-1e9, 1e9))
            over = np.maximum(v - hi, lo - v)
            bad = np.where(over > 0.05)[0]
            worst = int(np.argmax(over)) if k in lim else int(np.argmax(np.abs(v)))
            r[k] = {"min": float(v.min()), "max": float(v.max()), "q_min": int(v.argmin()), "q_max": int(v.argmax()),
                    "limite": lim.get(k), "fora_quadros": [int(b) for b in bad], "pior_quadro": worst, "pior_valor": float(v[worst]),
                    "passou": float(over.max()) if len(bad) else 0.0}
        res[s] = r
    return res


def spans(frames):
    if not frames:
        return "-"
    out, a, b = [], frames[0], frames[0]
    for f in frames[1:]:
        if f == b + 1:
            b = f
        else:
            out.append((a, b)); a = b = f
    out.append((a, b))
    return ", ".join("%d" % x if x == y else "%d-%d" % (x, y) for x, y in out)


def report(name, length, rows, res, log):
    log("== %-11s %.3f s, %d quadros (30 q/s)" % (name, length, len(rows)))
    n_bad = 0
    for s, side in (("Left", "esquerdo"), ("Right", "direito (arma)")):
        log("   braco %s" % side)
        for k in ORDER + GAPS:
            if k not in res[s]:
                continue
            r = res[s][k]
            lim = r["limite"]
            txt = "      %-26s %7.1f (q %2d) a %7.1f (q %2d)" % (LABEL[k], r["min"], r["q_min"], r["max"], r["q_max"])
            if lim:
                txt += "   limite %g a %g" % lim
                if r["fora_quadros"]:
                    n_bad += len(r["fora_quadros"])
                    txt += "   FORA em %d quadros (%s), passa ate %.1f; pior q %d = %.1f" % (
                        len(r["fora_quadros"]), spans(r["fora_quadros"]), r["passou"], r["pior_quadro"], r["pior_valor"])
                else:
                    txt += "   ok"
            log(txt)
    return n_bad


def main():
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    opts = {a.split("=")[0]: (a.split("=", 1)[1] if "=" in a else True) for a in sys.argv[1:] if a.startswith("--")}
    arms = Arms(args[0])
    names = opts["--clipes"].split(",") if "--clipes" in opts else list(arms.clips)
    lines = []

    def log(t):
        print(t)
        lines.append(t)

    log("Bracos de %s (medidas em relacao ao tronco, graus)" % args[0])
    log("   regras sem excecao (conjuntos por arma usam os limites do clipe base: IdleX=Idle, WalkX=Walk, RunX=Run)")
    gap = "--sem-folga" not in opts
    rest = arms.frame(arms.sk.bind_world, gap)
    for s, side in (("Left", "esquerdo"), ("Right", "direito")):
        log("   descanso do modelo, braco %s: %s" % (side, "  ".join("%s %.1f" % (k, rest[s][k]) for k in ORDER + GAPS if k in rest[s] and not np.isnan(rest[s][k]))))
    allr, total = {}, 0
    for n in names:
        if n not in arms.clips:
            continue
        length, rows = arms.clip_rows(n, gap=gap)
        res = check(n, rows)
        bad = report(n, length, rows, res, log)
        total += bad
        allr[n] = {"duracao": length, "medidas": res, "fora": bad}
        if "--quadros" in opts:
            allr[n]["linhas"] = rows
            for k, row in enumerate(rows):
                log("      q %2d  E " % k + " ".join("%s %6.1f" % (key[:4], row["Left"][key]) for key in ORDER) +
                    "  |  D " + " ".join("%s %6.1f" % (key[:4], row["Right"][key]) for key in ORDER))
    log("")
    log("TOTAL de medidas fora do limite (soma de quadros x medida x braco): %d" % total)
    log("Limites: " + "; ".join("%s: %s" % (c, ", ".join("%s %g..%g" % (k, *v) for k, v in l.items())) for c, l in LIMITS.items()))
    if "--json" in opts:
        json.dump(allr, open(opts["--json"], "w", encoding="utf-8"), indent=1, default=float)
    if "--txt" in opts:
        open(opts["--txt"], "w", encoding="utf-8").write("\n".join(lines) + "\n")


if __name__ == "__main__":
    main()
