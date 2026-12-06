# -*- coding: utf-8 -*-
"""Gera a alvenaria de um lugar de Lorencia a partir da planta dele (decisões #164 e #165).

    python Tools/Lorencia/gerar_alvenaria.py <lugares/lugar.json> [pasta de trabalho]

    planta -> Client/Assets/Environment/Lorencia/Props/lor_<lugar>_alvenaria.glb
              (uma peça só, origem na âncora da planta, base em y = 0, sem colisão própria: a colisão é a da grade)

Parede, mureta, piso e telhado não vão ao Tripo: são modelados aqui, no Blender em segundo plano, e pintados com
as texturas de azulejo de Kit/texturas/ (feitas por gerar_texturas_kit.py: recortes das peças pagas, duas de
arte livre CC0 e a fiada de placas do telhado, desenhada). Crédito: zero.

COMO RODA. O mesmo arquivo tem duas metades:
  * fora do Blender (python): abre um Blender à parte pelo lançador da loja do Windows (blender-launcher.exe -b),
    espera o relatório, monta o .glb, confere as regras e imprime as medidas. Não toca no Blender aberto do Diretor.
  * dentro do Blender (bpy/bmesh): funde os retângulos num maciço só, chanfra as quinas, tira do prumo e entrega
    os triângulos. O .glb é escrito pela metade de fora (o JPEG do Blender 5.3 não abre no Godot 4.7), com os
    materiais lor_kit_* apontando para os arquivos de Kit/texturas/ por caminho relativo: nenhuma cópia por lugar.
A mesma planta gera sempre o mesmo arquivo, byte a byte (os sorteios usam o nome do lugar como semente e as faces
que o Blender devolve são postas em ordem).

A PLANTA (json). Campos da raiz:
  lugar      nome; o arquivo sai como lor_<lugar>_alvenaria.glb
  ancora     [x, y] canto de tile que vira a origem da peça (é o "tile" da entrada em piloto.json)
  alvenaria  lista de elementos (abaixo)
  livre      opcional: retângulos de tiles que não podem ter nada por cima (nicho de NPC); o beiral não passa sobre eles

Cada elemento: {"id", "tipo", "tiles": [x0, y0, x1, y1] inteiros e inclusivos, ...}. Entradas com o mesmo id e a
mesma altura são um elemento só. 1 tile = 0,96 m; y maior = norte. Tipos e campos:

  parede    altura. Maciço de pedra do tamanho dos tiles (recuado 0,04 m da borda do tile onde não encosta em outro
            maciço). Ganha rodapé, cunhais (blocos de canto) nas quinas que a câmera vê, contrafortes a cada 3 tiles
            nas faces sul e leste quando tem 2,4 m ou mais, e capa de pedras soltas onde não há telhado por cima.
            Opcionais: "capa": false; "contrafortes": false; "contraforte_cada": 3;
            "espessura": m (vira muro fino dentro do tile) e "lado": "centro|sul|norte|leste|oeste";
            "janelas": [{"lado": "sul|norte|leste|oeste", "pos": tile (124.5 = meio do tile 124), "base": 1.25,
                         "largura": 0.8, "altura": 1.0, "tipo": "grade|veneziana"}]  (vão cego: não abre passagem)
            A janela fica a 0,40 m das pontas do pano de parede (onde estão os cunhais): estreita-se ou anda para
            caber, com aviso, e não entra em pano curto demais. A face encostada na muralha da cidade (tile do tipo
            "muralha" em bloqueio.json) não ganha janela nem contraforte: ninguém a vê.
  mureta    altura (já com a capa). Muro baixo de 0,60 m de espessura ("espessura", "lado"), com rodapé e capa.
  balcao    altura (já com o tampo). Base de pedra de 0,62 m ("espessura", "lado"), pilastras, tampo de madeira.
  pilar     altura = topo da laje da capa. Com 1,6 m ou mais ganha remate em degraus e pirâmide (mais 0,34 m).
  pedestal  altura. Com 0,6 m ou mais tem rodapé e laje de capa; abaixo disso é um estrado de pedra chanfrado.
  canteiro  altura. Mureta baixa em volta e folhagem por dentro.
  piso      opcional "material": "laje" (padrão) ou "madeira". Fica a y = 0,02 (a y = 0 piscaria com o chão da
            cidade) e só ele cobre tile livre. Passa também por baixo dos maciços vizinhos, para não sobrar fresta.
  telhado   base (altura da parede de baixo), cumeeira, beiral. Duas águas: "eixo": "x|y" (direção da cumeeira).
            Uma água: "aguas": 1 e "sobe": "norte|sul|leste|oeste" (o lado alto). Só cobre tile que seja parede com
            a altura = base (o resto do retângulo é ignorado, com aviso): nada de telhado sobre tile livre.
            Fiadas de placas verdes com degrau, empena de pedra, viga de cumeeira e tabeira de madeira.
            O beiral é cortado para a peça não passar 0,10 m da borda do tile, e some ao lado de "livre".
  chamine   altura (topo). Coluna de 0,58 m no meio do tile, com coroa; nasce do maciço que estiver embaixo.

REGRAS CONFERIDAS NA SAÍDA (com a grade de bloqueio.json): tudo o que tem altura fica em tile bloqueado, sobrando
no máximo 0,10 m para fora; o piso fica até 0,03 m do chão. Fora disso a ferramenta sai com erro. A conferência
percorre o triângulo inteiro (um ponto a cada 0,15 m), não só os cantos. Tile livre cercado pelos oito lados por
tile bloqueado conta como bloqueado e sai num aviso (ninguém chega nele; o certo é bloqueá-lo na grade).
"""
import json
import math
import os
import random
import struct
import sys
import zlib

try:
    import bpy  # noqa: F401
    import bmesh
    DENTRO = True
except ImportError:
    DENTRO = False

HERE = os.path.dirname(os.path.abspath(__file__))
LOR = os.path.normpath(os.path.join(HERE, "..", "..", "Client", "Assets", "Environment", "Lorencia"))
T = 0.96            # um tile, em metros
RECUO = 0.04        # quanto o maciço fica para dentro da borda do tile
FORA_MAX = 0.10     # quanto a peça pode passar da borda de um tile bloqueado
PISO_Y = 0.02
MACICOS = ("parede", "mureta", "balcao", "pilar", "pedestal", "canteiro")
MATERIAIS = ["lor_kit_pedra", "lor_kit_laje", "lor_kit_telha", "lor_kit_madeira", "lor_kit_ferro",
             "lor_kit_folhagem", "lor_kit_escuro"]


# ====================================================================================================================
# Metade de dentro do Blender: a modelagem
# ====================================================================================================================

def ruido(x, y, z=0.0, s=0):
    """Ruído de valor, suave, de -1 a 1, sempre igual para a mesma posição."""
    def h(i, j, k):
        n = (i * 73856093) ^ (j * 19349663) ^ (k * 83492791) ^ (s * 2654435761)
        n = (n ^ (n >> 13)) * 1274126177 & 0xFFFFFFFF
        return ((n ^ (n >> 16)) & 0xFFFF) / 32767.5 - 1.0
    xi, yi, zi = math.floor(x), math.floor(y), math.floor(z)
    fx, fy, fz = x - xi, y - yi, z - zi
    fx, fy, fz = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy), fz * fz * (3 - 2 * fz)
    out = 0.0
    for dx in (0, 1):
        for dy in (0, 1):
            for dz in (0, 1):
                w = (fx if dx else 1 - fx) * (fy if dy else 1 - fy) * (fz if dz else 1 - fz)
                out += w * h(xi + dx, yi + dy, zi + dz)
    return out


def suave(a, b, x):
    t = min(1.0, max(0.0, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)


def vsub(a, b): return (a[0] - b[0], a[1] - b[1], a[2] - b[2])
def vadd(a, b): return (a[0] + b[0], a[1] + b[1], a[2] + b[2])
def vmul(a, k): return (a[0] * k, a[1] * k, a[2] * k)
def vdot(a, b): return a[0] * b[0] + a[1] * b[1] + a[2] * b[2]
def vcross(a, b): return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])


def vunit(a):
    n = math.sqrt(vdot(a, a)) or 1.0
    return (a[0] / n, a[1] / n, a[2] / n)


class Obra:
    """Tudo o que a planta vira: a leitura dos elementos, o maciço fundido e os triângulos de cada material."""

    def __init__(self, plan, kit):
        self.plan = plan
        self.kit = kit["materiais"]
        self.rng = random.Random(zlib.crc32(plan["lugar"].encode("utf-8")))
        self.tris = []          # (material, [p0, p1, p2], normal, [uv0, uv1, uv2], [c0, c1, c2])
        self.avisos = []
        self.livre = set()
        for r in plan.get("livre", []):
            for tx in range(r[0], r[2] + 1):
                for ty in range(r[1], r[3] + 1):
                    self.livre.add((tx, ty))
        # tiles da muralha da cidade: a face encostada nela fica lisa (sem contraforte nem janela, que ninguém veria)
        self.muralha = set()
        for v in json.load(open(os.path.join(LOR, "bloqueio.json"), encoding="utf-8"))["volumes"]:
            if v["tipo"] == "muralha":
                for tx in range(v["tiles"][0], v["tiles"][2] + 1):
                    for ty in range(v["tiles"][1], v["tiles"][3] + 1):
                        self.muralha.add((tx, ty))
        self._ler()

    # ------------------------------------------------------------------------------------------------ leitura
    def _ler(self):
        juntos = {}
        self.pisos, self.telhados, self.chamines = [], [], []
        for e in self.plan["alvenaria"]:
            tipo = e["tipo"]
            if tipo == "piso":
                self.pisos.append(e)
            elif tipo == "telhado":
                self.telhados.append(dict(e))
            elif tipo == "chamine":
                self.chamines.append(e)
            elif tipo in MACICOS:
                key = (e["id"], tipo, float(e["altura"]))
                if key not in juntos:
                    el = dict(e)
                    el["rects"] = []
                    el["janelas"] = []
                    juntos[key] = el
                juntos[key]["rects"].append(e["tiles"])
                juntos[key]["janelas"] += e.get("janelas", [])
            else:
                raise ValueError("tipo desconhecido: %s" % tipo)
        self.elementos = list(juntos.values())
        self.mass = {}
        for el in self.elementos:
            el["tiles_set"] = set()
            for r in el["rects"]:
                for tx in range(r[0], r[2] + 1):
                    for ty in range(r[1], r[3] + 1):
                        old = self.mass.get((tx, ty))
                        if old is not None and old is not el:
                            self.avisos.append("tile (%d,%d) em dois maciços: %s e %s (fica o mais alto)" % (tx, ty, old["id"], el["id"]))
                            if old["altura"] >= el["altura"]:
                                continue
                            old["tiles_set"].discard((tx, ty))
                        self.mass[(tx, ty)] = el
                        el["tiles_set"].add((tx, ty))
            xs = [t[0] for t in el["tiles_set"]]; ys = [t[1] for t in el["tiles_set"]]
            el["bbox"] = (min(xs), min(ys), max(xs), max(ys))
            w, d = el["bbox"][2] - el["bbox"][0] + 1, el["bbox"][3] - el["bbox"][1] + 1
            el["eixo_run"] = el.get("eixo") or ("x" if w >= d else "y")
            tipo = el["tipo"]
            esp = el.get("espessura")
            if esp is None and tipo == "mureta":
                esp = 0.60
            if esp is None and tipo == "balcao":
                esp = 0.62
            el["esp"] = esp
        # telhados: só sobre parede com a altura da base
        self.coberto = {}
        for r in self.telhados:
            x0, y0, x1, y1 = r["tiles"]
            r["set"] = set()
            fora = 0
            for tx in range(x0, x1 + 1):
                for ty in range(y0, y1 + 1):
                    el = self.mass.get((tx, ty))
                    if el is not None and el["tipo"] == "parede" and abs(el["altura"] - r["base"]) < 0.05:
                        r["set"].add((tx, ty))
                        self.coberto[(tx, ty)] = r
                    else:
                        fora += 1
            if fora:
                self.avisos.append("telhado %s: %d tile(s) do retângulo sem parede de %.2f m por baixo; ficaram sem telhado" % (r["id"], fora, r["base"]))
        # altura do maciço de cada tile (sem a capa) e a capa
        self.corpo, self.capa = {}, {}
        for (tx, ty), el in self.mass.items():
            tipo, alt = el["tipo"], float(el["altura"])
            capa = 0.0
            if tipo == "parede":
                if (tx, ty) not in self.coberto and el.get("capa", True) is not False:
                    capa = 0.14
            elif tipo == "mureta":
                capa = 0.12
            elif tipo == "balcao":
                capa = 0.07
            elif tipo == "pilar":
                capa = 0.14 if alt >= 1.6 else 0.20
            elif tipo == "pedestal":
                capa = 0.10 if alt >= 0.6 else 0.0
            self.capa[(tx, ty)] = capa
            self.corpo[(tx, ty)] = alt - capa
        self.pe = {t: self._pe(t) for t in self.mass}

    def _pe(self, t):
        """O retângulo que o maciço ocupa dentro do tile, em metros do mundo."""
        tx, ty = t
        el = self.mass[t]
        x0, y0, x1, y1 = tx * T, ty * T, (tx + 1) * T, (ty + 1) * T
        viz = {"o": (tx - 1, ty) in self.mass, "l": (tx + 1, ty) in self.mass,
               "s": (tx, ty - 1) in self.mass, "n": (tx, ty + 1) in self.mass}
        m = {k: (0.0 if viz[k] else RECUO) for k in viz}
        esp = el["esp"]
        if esp is not None:
            lado = el.get("lado", "centro")
            folga = T - esp
            if el["eixo_run"] == "x":
                a, b = "s", "n"
            else:
                a, b = "o", "l"
            nome = {"s": "sul", "n": "norte", "o": "oeste", "l": "leste"}
            if lado == nome[a]:
                ma, mb = RECUO, folga - RECUO
            elif lado == nome[b]:
                ma, mb = folga - RECUO, RECUO
            else:
                ma = mb = folga / 2
            if not viz[a]:
                m[a] = ma
            if not viz[b]:
                m[b] = mb
        return (x0 + m["o"], y0 + m["s"], x1 - m["l"], y1 - m["n"])

    def exposto(self, t, lado):
        tx, ty = t
        n = {"o": (tx - 1, ty), "l": (tx + 1, ty), "s": (tx, ty - 1), "n": (tx, ty + 1)}[lado]
        return n not in self.mass

    def a_vista(self, t, lado):
        """Face livre e que não dá para a muralha da cidade: só essa ganha contraforte e janela."""
        tx, ty = t
        n = {"o": (tx - 1, ty), "l": (tx + 1, ty), "s": (tx, ty - 1), "n": (tx, ty + 1)}[lado]
        return n not in self.mass and n not in self.muralha

    # ------------------------------------------------------------------------------------------------ pintura
    def cor_pedra(self, p, k=1.0):
        x, y, z = p
        sujo = 0.62 + 0.38 * suave(0.0, 1.1, z)
        musgo = (1.0 - suave(0.05, 0.75, z)) * (0.55 + 0.45 * ruido(x * 0.9, y * 0.9, 0.0, 3))
        musgo = max(0.0, musgo) * 0.85
        var = 0.955 + 0.045 * ruido(x * 0.33 + 17.0, y * 0.33 + 5.0, z * 0.45, 7)
        base = sujo * var * k
        r = base * (1.0 - 0.30 * musgo)
        g = base * (1.0 - 0.10 * musgo)
        b = base * (1.0 - 0.52 * musgo)
        return (min(1.0, r), min(1.0, g), min(1.0, b))

    def uv_caixa(self, mat, p, n):
        """Pintura pela posição no mundo: u corre na horizontal ao longo da face, v sobe por ela (sem esticar em
        face inclinada). Em face deitada, u = leste e v = norte. Assim a pedra continua de um retângulo para o outro."""
        mu, mv = self.kit[mat]["metros"] if mat in self.kit else (1.0, 1.0)
        # a direção da face é arredondada (eixos, chanfros de 45 graus e cantos): os triângulos de um mesmo pano,
        # que saem do prumo cada um um pouquinho, usam todos a mesma régua e a pedra não quebra entre eles
        n = vunit(tuple((1.0 if c > 0 else -1.0) if abs(c) > 0.38 else 0.0 for c in n))
        if abs(n[2]) > 0.95:
            return (p[0] / mu, -p[1] / mv)
        h = vunit((-n[1], n[0], 0.0))                 # z x n: para a direita de quem olha a face de fora
        up = vcross(n, h)
        off = 0.37 * round(n[1]) + 0.61 * round(n[0])
        return (vdot(p, h) / mu + off, -vdot(p, up) / mv)

    def uv_veio(self, mat, p, n, g):
        mu, mv = self.kit[mat]["metros"] if mat in self.kit else (1.0, 1.0)
        side = vcross(n, g)
        if vdot(side, side) < 1e-6:                     # topo da tábua: o veio fica deitado mesmo assim
            side = vcross((0.0, 0.0, 1.0), g) if abs(g[2]) < 0.9 else (1.0, 0.0, 0.0)
        side = vunit(side)
        if self.kit.get(mat, {}).get("veio") == "u":     # textura com o veio deitado (as tábuas correm no u)
            return (vdot(p, g) / mu, vdot(p, side) / mv)
        return (vdot(p, side) / mu, -vdot(p, g) / mv)

    def tri(self, mat, a, b, c, uv=None, cor=None, veio=None, k=1.0):
        n = vcross(vsub(b, a), vsub(c, a))
        if vdot(n, n) < 1e-12:
            return
        n = vunit(n)
        pts = (a, b, c)
        if uv is None:
            if veio is not None:
                uv = [self.uv_veio(mat, p, n, veio) for p in pts]
            else:
                uv = [self.uv_caixa(mat, p, n) for p in pts]
        if cor is None:
            if mat == "lor_kit_pedra":
                cor = [self.cor_pedra(p, k) for p in pts]
            else:
                cor = [(k, k, k)] * 3
        elif not isinstance(cor[0], (tuple, list)):
            cor = [cor] * 3
        self.tris.append((mat, pts, n, uv, cor))

    def quad(self, mat, a, b, c, d, uv=None, cor=None, veio=None, k=1.0):
        self.tri(mat, a, b, c, None if uv is None else [uv[0], uv[1], uv[2]], None if cor is None or not isinstance(cor[0], (tuple, list)) else [cor[0], cor[1], cor[2]] if len(cor) == 4 else cor, veio, k)
        self.tri(mat, a, c, d, None if uv is None else [uv[0], uv[2], uv[3]], None if cor is None or not isinstance(cor[0], (tuple, list)) else [cor[0], cor[2], cor[3]] if len(cor) == 4 else cor, veio, k)

    def caixa(self, mat, x0, y0, z0, x1, y1, z1, ch=0.0, sem=(), o=(0.0, 0.0, 0.0), X=(1.0, 0.0, 0.0), Y=(0.0, 1.0, 0.0),
              Z=(0.0, 0.0, 1.0), veio=None, k=1.0, cor=None, fundo=False):
        """Caixa com as quinas de cima e as verticais chanfradas, num referencial próprio (o, X, Y, Z).
        sem: faces que ficam enterradas e não são feitas ("s", "n", "l", "o", "topo")."""
        if x1 < x0: x0, x1 = x1, x0
        if y1 < y0: y0, y1 = y1, y0
        ch = max(0.0, min(ch, (x1 - x0) * 0.45, (y1 - y0) * 0.45, (z1 - z0) * 0.9))

        def W(x, y, z):
            return (o[0] + X[0] * x + Y[0] * y + Z[0] * z, o[1] + X[1] * x + Y[1] * y + Z[1] * z, o[2] + X[2] * x + Y[2] * y + Z[2] * z)

        def Q(a, b, c, d):
            self.quad(mat, W(*a), W(*b), W(*c), W(*d), veio=veio, k=k, cor=cor)

        def Tr(a, b, c):
            self.tri(mat, W(*a), W(*b), W(*c), veio=veio, k=k, cor=cor)
        c = ch
        zr = z1 - c
        top = [(x0 + c, y0 + c, z1), (x1 - c, y0 + c, z1), (x1 - c, y1 - c, z1), (x0 + c, y1 - c, z1)]
        ring = {"s0": (x0 + c, y0), "s1": (x1 - c, y0), "l0": (x1, y0 + c), "l1": (x1, y1 - c),
                "n0": (x1 - c, y1), "n1": (x0 + c, y1), "o0": (x0, y1 - c), "o1": (x0, y0 + c)}

        def R(kk, z):
            return (ring[kk][0], ring[kk][1], z)
        if "topo" not in sem:
            Q(*top)
        lados = [("s", "s0", "s1", top[1], top[0]), ("l", "l0", "l1", top[2], top[1]),
                 ("n", "n0", "n1", top[3], top[2]), ("o", "o0", "o1", top[0], top[3])]
        for nome, a, b, ta, tb in lados:
            if nome in sem:
                continue
            if c > 0 and "topo" not in sem:
                Q(R(a, zr), R(b, zr), ta, tb)
            Q(R(a, z0), R(b, z0), R(b, zr), R(a, zr))
        if c > 0:
            cantos = [("s1", "l0", top[1], "s", "l"), ("l1", "n0", top[2], "l", "n"),
                      ("n1", "o0", top[3], "n", "o"), ("o1", "s0", top[0], "o", "s")]
            for a, b, tp, la, lb in cantos:
                if la in sem and lb in sem:
                    continue
                if "topo" not in sem:
                    Tr(R(a, zr), R(b, zr), tp)
                Q(R(a, z0), R(b, z0), R(b, zr), R(a, zr))
        if fundo:
            Q((x0, y1, z0), (x1, y1, z0), (x1, y0, z0), (x0, y0, z0))

    # ------------------------------------------------------------------------------------------------ o maciço
    def macico(self):
        """Funde todos os retângulos de pedra num relevo só (sem face interna), chanfra e tira do prumo."""
        rects = []      # (x0, y0, x1, y1, altura, material do topo)
        SAL = 0.06
        for t, el in self.mass.items():
            x0, y0, x1, y1 = self.pe[t]
            hb = self.corpo[t]
            tipo = el["tipo"]
            if tipo == "canteiro":
                rects.append((x0, y0, x1, y1, hb - 0.13, 1))
                aro = 0.16
                tx, ty = t
                if (tx - 1, ty) not in el["tiles_set"]: rects.append((x0, y0, x0 + aro, y1, hb, 0))
                if (tx + 1, ty) not in el["tiles_set"]: rects.append((x1 - aro, y0, x1, y1, hb, 0))
                if (tx, ty - 1) not in el["tiles_set"]: rects.append((x0, y0, x1, y0 + aro, hb, 0))
                if (tx, ty + 1) not in el["tiles_set"]: rects.append((x0, y1 - aro, x1, y1, hb, 0))
            else:
                rects.append((x0, y0, x1, y1, hb, 0))
            rp = el.get("rodape")
            if rp is None:
                rp = {"parede": 0.30 if hb >= 2.0 else 0.20, "mureta": 0.16, "balcao": 0.14, "pilar": 0.22,
                      "pedestal": 0.14 if el["altura"] >= 0.6 else 0.0, "canteiro": 0.0}[tipo]
            el["rodape_h"] = rp
            if rp > 0 and hb > rp + 0.2:
                rects.append((x0 - (SAL if self.exposto(t, "o") else 0), y0 - (SAL if self.exposto(t, "s") else 0),
                              x1 + (SAL if self.exposto(t, "l") else 0), y1 + (SAL if self.exposto(t, "n") else 0), rp, 0))
        # contrafortes e pilastras
        for el in self.elementos:
            tipo = el["tipo"]
            if tipo == "parede" and el["altura"] >= 2.4 and el.get("contrafortes", True) is not False:
                lados, cada, larg, prof, fr = el.get("contraforte_lados", ["sul", "leste"]), int(el.get("contraforte_cada", 3)), 0.46, 0.09, (0.60, 0.82)
            elif tipo == "balcao":
                lados, cada, larg, prof, fr = [el.get("lado", "sul") if el.get("lado", "centro") != "centro" else "sul"], 2, 0.30, 0.05, (1.0, 1.0)
            else:
                continue
            for lado in lados:
                k = {"sul": "s", "norte": "n", "leste": "l", "oeste": "o"}[lado]
                horizontal = k in ("s", "n")
                linhas = {}
                for t in el["tiles_set"]:
                    if self.a_vista(t, k):
                        linhas.setdefault(t[1] if horizontal else t[0], []).append(t[0] if horizontal else t[1])
                for fixo, vals in linhas.items():
                    vals.sort()
                    runs, a = [], vals[0]
                    for i in range(1, len(vals) + 1):
                        if i == len(vals) or vals[i] != vals[i - 1] + 1:
                            runs.append((a, vals[i - 1]))
                            if i < len(vals):
                                a = vals[i]
                    for a, b in runs:
                        if b - a + 1 < cada + 1:
                            continue
                        pos = a + cada
                        while pos <= b:
                            if any(j["lado"] == lado and abs(float(j["pos"]) - pos) * T < float(j.get("largura", 0.8)) / 2 + 0.45 for j in el["janelas"]):
                                pos += cada         # a janela ganha: ali não vai contraforte
                                continue
                            t = (pos, fixo) if horizontal else (fixo, pos)
                            pe = self.pe[t]
                            hb = self.corpo[t]
                            c = pos * T
                            for depth, frac in ((prof, fr[0]), (prof * 0.55, fr[1])):
                                if k == "s": r = (c - larg / 2, pe[1] - depth, c + larg / 2, pe[1] + 0.05)
                                elif k == "n": r = (c - larg / 2, pe[3] - 0.05, c + larg / 2, pe[3] + depth)
                                elif k == "l": r = (pe[2] - 0.05, c - larg / 2, pe[2] + depth, c + larg / 2)
                                else: r = (pe[0] - depth, c - larg / 2, pe[0] + 0.05, c + larg / 2)
                                rects.append(r + (hb * frac if frac < 1.0 else hb, 0))
                                if frac == fr[0] and el["rodape_h"] > 0:
                                    e = 0.045
                                    rects.append((r[0] - e, r[1] - e, r[2] + e, r[3] + e, el["rodape_h"], 0))
                            pos += cada
        # grade comprimida
        def cortes(i, j):
            vals = sorted(set(round(v, 4) for r in rects for v in (r[i], r[j])))
            out = [vals[0]]
            for v in vals[1:]:
                if v - out[-1] > 2e-4:
                    out.append(v)
            return out
        xs, ys = cortes(0, 2), cortes(1, 3)
        import bisect
        nx, ny = len(xs) - 1, len(ys) - 1
        H = [[0.0] * ny for _ in range(nx)]
        M = [[0] * ny for _ in range(nx)]
        for x0, y0, x1, y1, h, m in rects:
            i0, i1 = bisect.bisect_left(xs, round(x0, 4) - 1e-4), bisect.bisect_left(xs, round(x1, 4) - 1e-4)
            j0, j1 = bisect.bisect_left(ys, round(y0, 4) - 1e-4), bisect.bisect_left(ys, round(y1, 4) - 1e-4)
            for i in range(i0, i1):
                for j in range(j0, j1):
                    if h > H[i][j]:
                        H[i][j] = h
                        M[i][j] = m
        niveis = sorted(set(round(H[i][j], 4) for i in range(nx) for j in range(ny)) | {0.0})
        topo = niveis[-1]
        for extra in (1.2, 2.4, 3.6, 4.8):
            if extra < topo - 0.3 and all(abs(extra - n) > 0.3 for n in niveis):
                niveis.append(extra)
        niveis.sort()

        bm = bmesh.new()
        cache = {}

        def V(x, y, z):
            key = (round(x, 4), round(y, 4), round(z, 4))
            v = cache.get(key)
            if v is None:
                v = cache[key] = bm.verts.new(key)
            return v

        def face(pts, m=0):
            try:
                f = bm.faces.new([V(*p) for p in pts])
                f.material_index = m
            except ValueError:
                pass

        def alt(i, j):
            return H[i][j] if 0 <= i < nx and 0 <= j < ny else 0.0

        for i in range(nx):
            for j in range(ny):
                h = H[i][j]
                if h <= 0:
                    continue
                x0, x1, y0, y1 = xs[i], xs[i + 1], ys[j], ys[j + 1]
                tile = (int(math.floor((x0 + x1) / 2 / T)), int(math.floor((y0 + y1) / 2 / T)))
                # o topo sai também debaixo do telhado: sem ele, a fresta entre a última fiada de placas e a parede
                # vizinha deixa ver o céu por dentro da casa (as faces juntam-se depois, custa poucos triângulos)
                face([(x0, y0, h), (x1, y0, h), (x1, y1, h), (x0, y1, h)], M[i][j])
                for lado, hn in (("o", alt(i - 1, j)), ("l", alt(i + 1, j)), ("s", alt(i, j - 1)), ("n", alt(i, j + 1))):
                    if hn >= h - 1e-4:
                        continue
                    zs = [z for z in niveis if hn - 1e-4 <= z <= h + 1e-4]
                    for za, zb in zip(zs[:-1], zs[1:]):
                        if lado == "o": face([(x0, y1, za), (x0, y0, za), (x0, y0, zb), (x0, y1, zb)])
                        elif lado == "l": face([(x1, y0, za), (x1, y1, za), (x1, y1, zb), (x1, y0, zb)])
                        elif lado == "s": face([(x0, y0, za), (x1, y0, za), (x1, y0, zb), (x0, y0, zb)])
                        else: face([(x1, y1, za), (x0, y1, za), (x0, y1, zb), (x1, y1, zb)])
        bm.normal_update()
        # a grade comprimida corta cada pano em muitas faces: junta as coplanares (o pano vira uma face só) e
        # depois corta de novo só onde o corte serve: a 1,15 m (a sujeira e o musgo do pé ficam abaixo dele)
        # e a cada 3 tiles (para a parede comprida sair do prumo aos poucos e a cor variar ao longo dela)
        bmesh.ops.dissolve_limit(bm, angle_limit=0.01, verts=bm.verts[:], edges=bm.edges[:], delimit={"MATERIAL"})
        todos = lambda: bm.verts[:] + bm.edges[:] + bm.faces[:]   # noqa: E731
        if topo > 1.6:
            bmesh.ops.bisect_plane(bm, geom=todos(), dist=1e-4, plane_co=(0.0, 0.0, 1.15), plane_no=(0.0, 0.0, 1.0))
        passo = 3 * T
        k = math.floor(xs[0] / passo) + 1
        while k * passo < xs[-1]:
            bmesh.ops.bisect_plane(bm, geom=todos(), dist=1e-4, plane_co=(k * passo, 0.0, 0.0), plane_no=(1.0, 0.0, 0.0))
            k += 1
        k = math.floor(ys[0] / passo) + 1
        while k * passo < ys[-1]:
            bmesh.ops.bisect_plane(bm, geom=todos(), dist=1e-4, plane_co=(0.0, k * passo, 0.0), plane_no=(0.0, 1.0, 0.0))
            k += 1
        bm.normal_update()
        # chanfro nas quinas salientes (as reentrantes ficam vivas)
        arestas = []
        for e in bm.edges:
            if len(e.link_faces) != 2:
                continue
            f1, f2 = e.link_faces
            if f1.normal.dot(f2.normal) > 0.3:
                continue
            if (f2.calc_center_median() - f1.calc_center_median()).dot(f1.normal) < -1e-5:
                arestas.append(e)
        if arestas:
            bmesh.ops.bevel(bm, geom=arestas, offset=0.03, offset_type="OFFSET", segments=1, profile=0.5,
                            affect="EDGES", clamp_overlap=True)
        # Onde dois rodapés se encontram em canto reentrante o chanfro deixa faces sem área (uma "língua" de ida e
        # volta sobre a mesma linha), que ao virar triângulo cobrem o canto inteiro. Saem aqui: face mais fina que 2 mm.
        ruins = [f for f in bm.faces if f.calc_area() < 0.001 * f.calc_perimeter()]
        if ruins:
            bmesh.ops.delete(bm, geom=ruins, context="FACES_ONLY")
        # fora de prumo: cada vértice anda até 1,2 cm de lado; o pé e o topo das paredes com telhado não se mexem
        travas = [(r["tiles"][0] * T - 0.05, r["tiles"][1] * T - 0.05, (r["tiles"][2] + 1) * T + 0.05,
                   (r["tiles"][3] + 1) * T + 0.05, r["base"] - 0.002) for r in self.telhados]
        for v in bm.verts:
            x, y, z = v.co
            if z < 0.01:
                continue
            if any(a <= x <= c and b <= y <= d and z >= zb for a, b, c, d, zb in travas):
                continue
            amp = 0.012 * suave(0.0, 0.35, z)
            v.co.x = x + amp * ruido(x * 1.4, y * 1.4, z * 1.1, 11)
            v.co.y = y + amp * ruido(x * 1.4 + 31.0, y * 1.4, z * 1.1, 12)
        bmesh.ops.triangulate(bm, faces=bm.faces[:], quad_method="BEAUTY", ngon_method="EAR_CLIP")
        bm.normal_update()
        # o Blender não devolve as faces sempre na mesma ordem: ordena, para o mesmo plano dar o mesmo arquivo
        faces = []
        for f in bm.faces:
            vs = [tuple(round(c, 5) for c in v.co) for v in f.verts]
            i = vs.index(min(vs))
            faces.append((f.material_index, vs[i:] + vs[:i]))
        faces.sort()
        for mi, (a, b, c) in faces:
            mat = "lor_kit_folhagem" if mi == 1 else "lor_kit_pedra"
            if mat == "lor_kit_folhagem":
                self.tri(mat, a, b, c, k=0.95)
            else:
                self.tri(mat, a, b, c)
        bm.free()

    # ------------------------------------------------------------------------------------------------ capas
    def capas(self):
        rng = self.rng
        for el in self.elementos:
            tipo = el["tipo"]
            tiles = sorted(el["tiles_set"])
            com = [t for t in tiles if self.capa[t] > 0]
            if not com:
                continue

            def saliente(t, lado, ov):
                tx, ty = t
                n = {"o": (tx - 1, ty), "l": (tx + 1, ty), "s": (tx, ty - 1), "n": (tx, ty + 1)}[lado]
                if n in self.mass and self.corpo[n] + self.capa[n] >= self.corpo[t] - 0.02:
                    return 0.0
                return ov
            if tipo in ("pilar", "pedestal"):
                hb = self.corpo[com[0]]
                x0 = min(self.pe[t][0] - saliente(t, "o", 0.05) for t in com)
                y0 = min(self.pe[t][1] - saliente(t, "s", 0.05) for t in com)
                x1 = max(self.pe[t][2] + saliente(t, "l", 0.05) for t in com)
                y1 = max(self.pe[t][3] + saliente(t, "n", 0.05) for t in com)
                if tipo == "pedestal":
                    self.caixa("lor_kit_pedra", x0, y0, hb, x1, y1, hb + 0.10, ch=0.03, k=1.0)
                elif el["altura"] >= 1.6:
                    self.caixa("lor_kit_pedra", x0, y0, hb, x1, y1, hb + 0.14, ch=0.03)
                    z = hb + 0.14
                    self.caixa("lor_kit_pedra", x0 + 0.11, y0 + 0.11, z, x1 - 0.11, y1 - 0.11, z + 0.10, ch=0.025)
                    z += 0.10
                    a = (x0 + 0.17, y0 + 0.17, x1 - 0.17, y1 - 0.17)
                    m = min(a[2] - a[0], a[3] - a[1]) / 2 - 0.05
                    b = (a[0] + m, a[1] + m, a[2] - m, a[3] - m)
                    zt = z + 0.24
                    P = "lor_kit_pedra"
                    self.quad(P, (a[0], a[1], z), (a[2], a[1], z), (b[2], b[1], zt), (b[0], b[1], zt))
                    self.quad(P, (a[2], a[1], z), (a[2], a[3], z), (b[2], b[3], zt), (b[2], b[1], zt))
                    self.quad(P, (a[2], a[3], z), (a[0], a[3], z), (b[0], b[3], zt), (b[2], b[3], zt))
                    self.quad(P, (a[0], a[3], z), (a[0], a[1], z), (b[0], b[1], zt), (b[0], b[3], zt))
                    self.quad(P, (b[0], b[1], zt), (b[2], b[1], zt), (b[2], b[3], zt), (b[0], b[3], zt))
                else:
                    self.caixa("lor_kit_pedra", x0, y0, hb, x1, y1, hb + 0.12, ch=0.03)
                    self.caixa("lor_kit_pedra", x0 + 0.09, y0 + 0.09, hb + 0.12, x1 - 0.09, y1 - 0.09, hb + 0.20, ch=0.03)
                continue
            # fiadas de pedras de capa ao longo do elemento
            ex = el["eixo_run"] == "x"
            ov = 0.08 if tipo == "balcao" else 0.05
            linhas = {}
            for t in com:
                linhas.setdefault(t[1] if ex else t[0], []).append(t)
            for _fixo, ts in sorted(linhas.items()):
                ts.sort(key=lambda t: t[0] if ex else t[1])
                runs, cur = [], [ts[0]]
                for t in ts[1:]:
                    p, q = cur[-1], t
                    junto = (q[0] == p[0] + 1) if ex else (q[1] == p[1] + 1)
                    mesma = abs(self.corpo[p] - self.corpo[q]) < 1e-4
                    if ex:
                        mesma = mesma and abs(self.pe[p][1] - self.pe[q][1]) < 1e-4 and abs(self.pe[p][3] - self.pe[q][3]) < 1e-4
                    else:
                        mesma = mesma and abs(self.pe[p][0] - self.pe[q][0]) < 1e-4 and abs(self.pe[p][2] - self.pe[q][2]) < 1e-4
                    if junto and mesma:
                        cur.append(t)
                    else:
                        runs.append(cur); cur = [t]
                runs.append(cur)
                for run in runs:
                    f, l = run[0], run[-1]
                    hb, ch = self.corpo[f], self.capa[f]
                    if ex:
                        a0 = self.pe[f][0] - saliente(f, "o", 0.03 if tipo == "balcao" else ov)
                        a1 = self.pe[l][2] + saliente(l, "l", 0.03 if tipo == "balcao" else ov)
                        b0 = self.pe[f][1] - max(saliente(t, "s", ov) for t in run)
                        b1 = self.pe[f][3] + max(saliente(t, "n", ov) for t in run)
                    else:
                        a0 = self.pe[f][1] - saliente(f, "s", 0.03 if tipo == "balcao" else ov)
                        a1 = self.pe[l][3] + saliente(l, "n", 0.03 if tipo == "balcao" else ov)
                        b0 = self.pe[f][0] - max(saliente(t, "o", ov) for t in run)
                        b1 = self.pe[f][2] + max(saliente(t, "l", ov) for t in run)
                    faixas = [(b0, b1)]
                    if tipo == "balcao":
                        meio = (b0 + b1) / 2 + rng.uniform(-0.04, 0.04)
                        faixas = [(b0, meio - 0.006), (meio + 0.006, b1)]
                    for fb0, fb1 in faixas:
                        pos = a0
                        while pos < a1 - 1e-6:
                            comp = rng.uniform(1.5, 2.6) if tipo == "balcao" else rng.uniform(0.6, 1.25)
                            fim = pos + comp
                            if a1 - fim < 0.45:
                                fim = a1
                            g0 = pos + (0.006 if pos > a0 else 0.0)
                            g1 = fim - (0.006 if fim < a1 else 0.0)
                            dz = rng.uniform(-0.008, 0.008)
                            if tipo == "balcao":
                                veio = (1.0, 0.0, 0.0) if ex else (0.0, 1.0, 0.0)
                                kk = rng.uniform(0.82, 1.0)
                                if ex: self.caixa("lor_kit_madeira", g0, fb0, hb, g1, fb1, hb + ch + dz * 0.4, ch=0.012, veio=veio, k=kk)
                                else: self.caixa("lor_kit_madeira", fb0, g0, hb, fb1, g1, hb + ch + dz * 0.4, ch=0.012, veio=veio, k=kk)
                            else:
                                kk = rng.uniform(0.9, 1.0)
                                if ex: self.caixa("lor_kit_pedra", g0, fb0, hb, g1, fb1, hb + ch + dz, ch=0.028, k=kk)
                                else: self.caixa("lor_kit_pedra", fb0, g0, hb, fb1, g1, hb + ch + dz, ch=0.028, k=kk)
                            pos = fim

    # ------------------------------------------------------------------------------------------------ cunhais
    def cunhais(self):
        rng = self.rng
        for t in sorted(self.mass):
            el = self.mass[t]
            hb = self.corpo[t]
            if el["tipo"] != "parede" or hb < 1.6 or el.get("cunhais", True) is False or el["esp"] is not None:
                continue
            x0, y0, x1, y1 = self.pe[t]
            for sx, sy in ((1, -1), (-1, -1), (1, 1), (-1, 1)):
                if sx == -1 and sy == 1 and not el.get("cunhais_todos"):
                    continue                                  # quina noroeste: a câmera do jogo nunca vê
                if not self.exposto(t, "l" if sx > 0 else "o") or not self.exposto(t, "s" if sy < 0 else "n"):
                    continue
                cx = x1 if sx > 0 else x0
                cy = y0 if sy < 0 else y1
                z = el["rodape_h"] + 0.012
                i = rng.randint(0, 1)
                topo_z = hb - (0.03 if t in self.coberto else 0.0)
                while z < topo_z - 0.2:
                    h = rng.uniform(0.43, 0.56)
                    if topo_z - (z + h) < 0.3:
                        h = topo_z - z
                    la, lb = (0.52, 0.30) if i % 2 == 0 else (0.30, 0.52)
                    la += rng.uniform(-0.04, 0.04); lb += rng.uniform(-0.04, 0.04)
                    p = 0.035 + rng.uniform(-0.006, 0.006)
                    xa, xb = cx + sx * p, cx - sx * la
                    ya, yb = cy + sy * p, cy - sy * lb
                    sem = ["o" if sx > 0 else "l", "n" if sy < 0 else "s"]
                    self.caixa("lor_kit_pedra", min(xa, xb), min(ya, yb), z, max(xa, xb), max(ya, yb), z + h - 0.014,
                               ch=0.022, sem=tuple(sem), k=rng.uniform(0.92, 1.0))
                    z += h
                    i += 1

    # ------------------------------------------------------------------------------------------------ janelas
    def janelas(self):
        for el in self.elementos:
            for j in el["janelas"]:
                lado = j["lado"]
                pos = float(j["pos"])
                base, larg, alt = float(j.get("base", 1.25)), float(j.get("largura", 0.8)), float(j.get("altura", 1.0))
                tl = int(math.floor(pos))
                if lado in ("sul", "norte"):
                    col = [t for t in el["tiles_set"] if t[0] == tl and self.a_vista(t, "s" if lado == "sul" else "n")]
                    if not col:
                        self.avisos.append("janela de %s em %.1f: não há face %s à vista ali (outro maciço ou a muralha)" % (el["id"], pos, lado)); continue
                    t = min(col, key=lambda q: q[1]) if lado == "sul" else max(col, key=lambda q: q[1])
                    o = (pos * T, self.pe[t][1] if lado == "sul" else self.pe[t][3], 0.0)
                    X = (1.0, 0.0, 0.0) if lado == "sul" else (-1.0, 0.0, 0.0)
                else:
                    col = [t for t in el["tiles_set"] if t[1] == tl and self.a_vista(t, "l" if lado == "leste" else "o")]
                    if not col:
                        self.avisos.append("janela de %s em %.1f: não há face %s à vista ali (outro maciço ou a muralha)" % (el["id"], pos, lado)); continue
                    t = max(col, key=lambda q: q[0]) if lado == "leste" else min(col, key=lambda q: q[0])
                    o = (self.pe[t][2] if lado == "leste" else self.pe[t][0], pos * T, 0.0)
                    X = (0.0, 1.0, 0.0) if lado == "leste" else (0.0, -1.0, 0.0)
                # o pano em que a janela fica: os tiles seguidos da mesma parede com essa face à mostra. A janela (com a
                # verga, 0,17 m de cada lado) fica a 0,40 m das pontas do pano, onde estão os cunhais; estreita-se ou
                # anda para caber, e não entra se o pano for curto demais
                eixo = 0 if lado in ("sul", "norte") else 1
                letra = {"sul": "s", "norte": "n", "leste": "l", "oeste": "o"}[lado]
                plano = self.pe[t][{"s": 1, "n": 3, "l": 2, "o": 0}[letra]]
                ta = tb = t
                for passo in (-1, 1):
                    q = t
                    while True:
                        n = (q[0] + passo, q[1]) if eixo == 0 else (q[0], q[1] + passo)
                        if n not in el["tiles_set"] or not self.exposto(n, letra) or                                 abs(self.pe[n][{"s": 1, "n": 3, "l": 2, "o": 0}[letra]] - plano) > 1e-4:
                            break
                        q = n
                    if passo < 0: ta = q
                    else: tb = q
                pa, pb = self.pe[ta][eixo], self.pe[tb][eixo + 2]
                cabe = (pb - pa) - 0.80 - 0.34
                if cabe < 0.45:
                    self.avisos.append("janela de %s em %.1f: o pano %s tem %.2f m, não cabe janela" % (el["id"], pos, lado, pb - pa)); continue
                if cabe < larg - 1e-6:
                    self.avisos.append("janela de %s em %.1f: estreitada de %.2f para %.2f m (pano de %.2f m)" % (el["id"], pos, larg, cabe, pb - pa))
                    larg = cabe
                centro = min(max(pos * T, pa + 0.40 + 0.17 + larg / 2), pb - 0.40 - 0.17 - larg / 2)
                if abs(centro - pos * T) > 0.005:
                    self.avisos.append("janela de %s em %.1f: andou para %.2f (longe do cunhal)" % (el["id"], pos, centro / T))
                o = (centro, o[1], 0.0) if eixo == 0 else (o[0], centro, 0.0)
                Z = (0.0, 0.0, 1.0)
                Y = vcross(Z, X)                 # para dentro da parede
                fr = dict(o=o, X=X, Y=Y, Z=Z)
                x0, x1, z0, z1 = -larg / 2, larg / 2, base, base + alt
                P = "lor_kit_pedra"

                def W(x, y, z):
                    return (o[0] + X[0] * x + Y[0] * y, o[1] + X[1] * x + Y[1] * y, z)
                # o vão: um pano escuro logo à frente da parede (a parede fica inteira: não abre passagem)
                self.quad("lor_kit_escuro", W(x0, -0.016, z0), W(x1, -0.016, z0), W(x1, -0.016, z1), W(x0, -0.016, z1), cor=(1.0, 1.0, 1.0))
                L = "lor_kit_laje"               # moldura de pedra lavrada, mais lisa e mais clara do que a parede
                self.caixa(L, x0 - 0.15, -0.115, z0 - 0.14, x1 + 0.15, 0.02, z0, ch=0.025, sem=("n",), k=1.0, **fr)
                self.caixa(L, x0 - 0.17, -0.09, z1, x1 + 0.17, 0.02, z1 + 0.19, ch=0.025, sem=("n",), k=1.0, **fr)
                self.caixa(L, x0 - 0.12, -0.07, z0, x0, 0.02, z1, ch=0.02, sem=("n", "topo"), k=0.92, **fr)
                self.caixa(L, x1, -0.07, z0, x1 + 0.12, 0.02, z1, ch=0.02, sem=("n", "topo"), k=0.92, **fr)
                if j.get("tipo", "grade") == "veneziana":
                    M = "lor_kit_madeira"
                    xm = (x0 + x1) / 2
                    for a, b in ((x0 + 0.012, xm - 0.008), (xm + 0.008, x1 - 0.012)):
                        self.caixa(M, a, -0.05, z0 + 0.012, b, -0.016, z1 - 0.012, ch=0.008, sem=("n",), veio=Z, k=0.9, **fr)
                        for zz in (z0 + alt * 0.22, z0 + alt * 0.78):
                            self.caixa("lor_kit_ferro", a + 0.01, -0.058, zz - 0.022, b - 0.01, -0.05, zz + 0.022, sem=("n",), **fr)
                else:
                    F = "lor_kit_ferro"
                    n = max(2, int(round(larg / 0.2)) - 1)
                    for i in range(n):
                        xb = x0 + (i + 1) * larg / (n + 1)
                        self.caixa(F, xb - 0.016, -0.05, z0, xb + 0.016, -0.02, z1, sem=("n", "topo"), **fr)
                    for zz in (z0 + alt * 0.3, z0 + alt * 0.7):
                        self.caixa(F, x0, -0.056, zz - 0.015, x1, -0.026, zz + 0.015, sem=("n",), **fr)

    # ------------------------------------------------------------------------------------------------ telhados
    def _tapa(self, tx, ty, base):
        """O tile vizinho impede o beiral? (maciço da altura do beiral para cima, outro telhado, ou tile reservado)"""
        if (tx, ty) in self.livre:
            return True
        if (tx, ty) in self.mass and self.corpo[(tx, ty)] + self.capa[(tx, ty)] > base - 0.35:
            return True
        return False

    def telhado_z(self, r, x, y):
        x0, y0, x1, y1 = r["tiles"]
        base, cum = float(r["base"]), float(r["cumeeira"])
        if int(r.get("aguas", 2)) == 1:
            s = r["sobe"]
            if s == "norte": f = (y - y0 * T) / ((y1 - y0 + 1) * T)
            elif s == "sul": f = ((y1 + 1) * T - y) / ((y1 - y0 + 1) * T)
            elif s == "leste": f = (x - x0 * T) / ((x1 - x0 + 1) * T)
            else: f = ((x1 + 1) * T - x) / ((x1 - x0 + 1) * T)
        elif r.get("eixo", "x") == "x":
            m = (y0 + y1 + 1) / 2.0 * T
            f = 1.0 - abs(y - m) / (m - y0 * T)
        else:
            m = (x0 + x1 + 1) / 2.0 * T
            f = 1.0 - abs(x - m) / (m - x0 * T)
        return base + (cum - base) * min(1.0, max(0.0, f))

    def telhados_(self):
        rng = self.rng
        TELHA, MAD, PED = "lor_kit_telha", "lor_kit_madeira", "lor_kit_pedra"
        mu = self.kit[TELHA]["metros"][0] if TELHA in self.kit else 0.6
        for r in self.telhados:
            if not r["set"]:
                continue
            x0, y0, x1, y1 = r["tiles"]
            base, cum = float(r["base"]), float(r["cumeeira"])
            beiral = float(r.get("beiral", 0.1))
            aguas = []      # (origem xy na linha alta, a = ao longo, d = para baixo, corrida horizontal R, tiles ao longo)
            if int(r.get("aguas", 2)) == 1:
                s = r["sobe"]
                if s == "norte": aguas.append(((x0 * T, (y1 + 1) * T), (1, 0), (0, -1), (y1 - y0 + 1) * T, x1 - x0 + 1))
                elif s == "sul": aguas.append((((x1 + 1) * T, y0 * T), (-1, 0), (0, 1), (y1 - y0 + 1) * T, x1 - x0 + 1))
                elif s == "leste": aguas.append((((x1 + 1) * T, (y1 + 1) * T), (0, -1), (-1, 0), (x1 - x0 + 1) * T, y1 - y0 + 1))
                else: aguas.append(((x0 * T, y0 * T), (0, 1), (1, 0), (x1 - x0 + 1) * T, y1 - y0 + 1))
            elif r.get("eixo", "x") == "x":
                m = (y0 + y1 + 1) / 2.0 * T
                aguas.append(((x0 * T, m), (1, 0), (0, -1), m - y0 * T, x1 - x0 + 1))
                aguas.append((((x1 + 1) * T, m), (-1, 0), (0, 1), (y1 + 1) * T - m, x1 - x0 + 1))
            else:
                m = (x0 + x1 + 1) / 2.0 * T
                aguas.append(((m, y0 * T), (0, 1), (1, 0), (x1 + 1) * T - m, y1 - y0 + 1))
                aguas.append(((m, (y1 + 1) * T), (0, -1), (-1, 0), m - x0 * T, y1 - y0 + 1))
            rise = cum - base
            altos = []
            for O, a, d, R, n_along in aguas:
                altos_agua = [None, None]
                altos.append(altos_agua)
                Ls = math.hypot(R, rise)
                N3 = vunit((d[0] * rise, d[1] * rise, R))
                nh = math.hypot(N3[0], N3[1])
                lift_max, ext_max = 0.05, 0.02
                ov_e = max(0.0, min(beiral, FORA_MAX - 0.006 - lift_max * nh - ext_max))
                ov_l = max(0.0, min(beiral, 0.07))
                nrows = max(2, int(round(Ls / 0.56)))

                def ponto(s, t, lift=0.0):
                    z = cum - rise * t / R
                    return (O[0] + a[0] * s + d[0] * t + N3[0] * lift, O[1] + a[1] * s + d[1] * t + N3[1] * lift, z + N3[2] * lift)

                def tile(s, t):
                    return (int(math.floor((O[0] + a[0] * s + d[0] * t) / T)), int(math.floor((O[1] + a[1] * s + d[1] * t) / T)))
                dentro = lambda s, t: tile(s, t) in r["set"]   # noqa: E731
                w = T / 3.0
                for j in range(n_along * 3):
                    s0, s1 = j * w, (j + 1) * w
                    sm = (s0 + s1) / 2
                    if not dentro(sm, R - 0.01) and not dentro(sm, 0.01):
                        continue
                    for k in range(nrows):
                        t0 = k * R / nrows
                        t1 = (k + 1) * R / nrows
                        tm = min(R - 0.01, (t0 + t1) / 2)
                        if not dentro(sm, tm):
                            continue
                        lift = rng.uniform(0.034, lift_max)
                        ultima = k == nrows - 1 or not dentro(sm, min(R - 0.01, t1 + 0.02))
                        if ultima:
                            tb = tile(sm, t1 + 0.3)
                            livre_frente = not self._tapa(tb[0], tb[1], base) and tb not in r["set"]
                            if livre_frente:
                                t1 = t1 + ov_e + rng.uniform(0.0, ext_max)
                            else:           # encosta em parede mais alta ou em tile reservado: nem a ponta levantada passa
                                t1 = (k + 1) * R / nrows - lift * nh - 0.005
                        else:
                            t1 += rng.uniform(0.015, 0.075)
                        # beiral de lado, na empena
                        a0, a1 = s0, s1
                        if not dentro(s0 - 0.1, tm):
                            tb = tile(s0 - 0.1, tm)
                            a0 = s0 - (ov_l if not self._tapa(tb[0], tb[1], base) else -RECUO * 0.0)
                        if not dentro(s1 + 0.1, tm):
                            tb = tile(s1 + 0.1, tm)
                            a1 = s1 + (ov_l if not self._tapa(tb[0], tb[1], base) else 0.0)
                        if ultima and (a0 < s0 or a1 > s1):       # canto do beiral: a diagonal também respeita o limite
                            cabe = math.sqrt(max(0.0, (FORA_MAX - 0.008) ** 2 - ov_l ** 2)) - lift * nh
                            t1 = min(t1, R + max(0.0, cabe))
                        tom = rng.uniform(0.74, 1.0)
                        U0, U1 = ponto(a0, t0, 0.004), ponto(a1, t0, 0.004)
                        L0, L1 = ponto(a0, t1, lift), ponto(a1, t1, lift)
                        B0, B1 = ponto(a0, t1, 0.0), ponto(a1, t1, 0.0)
                        us = lambda s: (O[0] * abs(a[0]) + O[1] * abs(a[1]) + s) / mu   # noqa: E731
                        # a textura é uma fiada de placas de 0,32 m, a largura desta placa: o beiral de lado estica
                        # a mesma placa (não mostra a fresta nem um pedaço da vizinha)
                        ua, ub = us(s0) + 0.004, us(s1) - 0.004
                        uv = [(ua, 0.04), (ub, 0.04), (ub, 0.93), (ua, 0.93)]
                        escuro, claro = (tom * 0.80,) * 3, (tom,) * 3
                        self._quad_cima(TELHA, U0, U1, L1, L0, uv, [escuro, escuro, claro, claro])
                        uvr = [(ua, 0.945), (ub, 0.945), (ub, 0.99), (ua, 0.99)]
                        self._quad_cima(TELHA, L0, L1, B1, B0, uvr, [(tom * 0.62,) * 3] * 4, ref=(d[0], d[1], -0.3))
                        if k == 0:
                            wa, wb = ponto(a0, 0, 0), ponto(a1, 0, 0)
                            c0 = wa[0] * abs(a[0]) + wa[1] * abs(a[1]); c1 = wb[0] * abs(a[0]) + wb[1] * abs(a[1])
                            faixa = altos_agua
                            faixa[0] = min(c0, c1) if faixa[0] is None else min(faixa[0], c0, c1)
                            faixa[1] = max(c0, c1) if faixa[1] is None else max(faixa[1], c0, c1)
                # tabeiras de madeira nas empenas (sob a ponta das placas), quando a empena inteira está livre
                for lado_s, sinal in ((0.0, -1.0), (n_along * T, 1.0)):
                    ok = True
                    for q in range(int(round(R / T * 2))):
                        tq = (q + 0.5) * T / 2
                        s_in = lado_s - sinal * 0.1
                        tb = tile(lado_s + sinal * 0.1, tq)
                        if not dentro(s_in, tq) or tb in r["set"] or self._tapa(tb[0], tb[1], base):
                            ok = False
                    if not ok or ov_l < 0.04:
                        continue
                    D3 = vunit((d[0] * R, d[1] * R, -rise))
                    A3 = (a[0] * sinal, a[1] * sinal, 0.0)
                    o = ponto(lado_s, 0.0, 0.0)
                    o = (o[0] - A3[0] * RECUO, o[1] - A3[1] * RECUO, o[2])
                    xa = 0.17 * rise / R                  # começa abaixo da cumeeira: a ponta de cima não passa para a outra água
                    xb = Ls * (R + ov_e) / R
                    larg = RECUO + ov_l - 0.012
                    if vdot(vcross(D3, A3), N3) > 0:
                        self.caixa(MAD, xa, 0.0, -0.17, xb, larg, -0.006, ch=0.012, o=o, X=D3, Y=A3, Z=N3, veio=D3, k=0.8, fundo=True)
                    else:
                        self.caixa(MAD, xa, -larg, -0.17, xb, 0.0, -0.006, ch=0.012, o=o, X=D3, Y=vmul(A3, -1.0), Z=N3, veio=D3, k=0.8, fundo=True)
            # viga na linha alta (cumeeira, ou encosto do telhado de uma água)
            altos = [f for f in altos if f[0] is not None]
            if altos:
                # a viga só vai até onde todas as águas têm placas (num recorte da planta, uma água acaba antes)
                alto_min, alto_max = max(f[0] for f in altos), min(f[1] for f in altos)
                O, a, d, R, n_along = aguas[0]
                horizontal = abs(a[0]) > 0.5
                zc = cum
                e0, e1 = alto_min, alto_max
                if int(r.get("aguas", 2)) == 1:
                    # tábua deitada no encontro com a parede alta
                    off = 0.07
                    if horizontal:
                        yc = O[1] + d[1] * off
                        self.caixa(MAD, e0, yc - 0.07, zc - 0.10, e1, yc + 0.07, zc + 0.05, ch=0.015, veio=(1.0, 0.0, 0.0), k=0.8)
                    else:
                        xc = O[0] + d[0] * off
                        self.caixa(MAD, xc - 0.07, e0, zc - 0.10, xc + 0.07, e1, zc + 0.05, ch=0.015, veio=(0.0, 1.0, 0.0), k=0.8)
                else:
                    if horizontal:
                        self.caixa(MAD, e0, O[1] - 0.085, zc - 0.07, e1, O[1] + 0.085, zc + 0.085, ch=0.035, veio=(1.0, 0.0, 0.0), k=0.8, fundo=True)
                    else:
                        self.caixa(MAD, O[0] - 0.085, e0, zc - 0.07, O[0] + 0.085, e1, zc + 0.085, ch=0.035, veio=(0.0, 1.0, 0.0), k=0.8, fundo=True)
            # empenas e encostos de pedra: fecham o vão entre o topo da parede e as placas
            for t in sorted(r["set"]):
                pe = self.pe[t]
                tx, ty = t
                for lado, viz in (("o", (tx - 1, ty)), ("l", (tx + 1, ty)), ("s", (tx, ty - 1)), ("n", (tx, ty + 1))):
                    if viz in r["set"]:
                        continue
                    hv = (self.corpo[viz] + self.capa[viz]) if viz in self.mass else 0.0
                    zb = max(base, hv)
                    if lado in ("o", "l"):
                        xf = pe[0] if lado == "o" else pe[2]
                        pts = [(xf, ty * T), (xf, (ty + 0.5) * T), (xf, (ty + 1) * T)]
                    else:
                        yf = pe[1] if lado == "s" else pe[3]
                        pts = [(tx * T, yf), ((tx + 0.5) * T, yf), ((tx + 1) * T, yf)]
                    # a altura é a do telhado na borda do tile (a face fica 4 cm para dentro, sob as placas)
                    def zt(p):
                        bx = tx * T if lado == "o" else (tx + 1) * T if lado == "l" else p[0]
                        by = ty * T if lado == "s" else (ty + 1) * T if lado == "n" else p[1]
                        return self.telhado_z(r, bx, by) - 0.012
                    for p, q in ((pts[0], pts[1]), (pts[1], pts[2])):
                        zp, zq = zt(p), zt(q)
                        if zp <= zb + 0.01 and zq <= zb + 0.01:
                            continue
                        A, B = (p[0], p[1], zb), (q[0], q[1], zb)
                        C, D = (q[0], q[1], max(zb, zq)), (p[0], p[1], max(zb, zp))
                        nrm = {"o": (-1, 0, 0), "l": (1, 0, 0), "s": (0, -1, 0), "n": (0, 1, 0)}[lado]
                        self._quad_cima(PED, A, B, C, D, None, None, ref=nrm)

    def _quad_cima(self, mat, a, b, c, d, uv, cor, ref=(0.0, 0.0, 1.0)):
        """Quadrilátero com a frente virada para ref (inverte a ordem se preciso)."""
        n = vcross(vsub(b, a), vsub(d, a))
        if vdot(n, n) < 1e-12:
            n = vcross(vsub(c, b), vsub(d, b))
        if vdot(n, ref) < 0:
            a, b, c, d = b, a, d, c
            if uv is not None: uv = [uv[1], uv[0], uv[3], uv[2]]
            if cor is not None: cor = [cor[1], cor[0], cor[3], cor[2]]
        self.tri(mat, a, b, c, None if uv is None else [uv[0], uv[1], uv[2]], None if cor is None else [cor[0], cor[1], cor[2]])
        self.tri(mat, a, c, d, None if uv is None else [uv[0], uv[2], uv[3]], None if cor is None else [cor[0], cor[2], cor[3]])

    # ------------------------------------------------------------------------------------------------ chaminés
    def chamines_(self):
        P = "lor_kit_pedra"
        for c in self.chamines:
            tx, ty = c["tiles"][0], c["tiles"][1]
            topo = float(c["altura"])
            cx, cy = (tx + 0.5) * T, (ty + 0.5) * T
            m = 0.29
            z0 = max(0.0, self.corpo.get((tx, ty), 0.0) - 0.05)
            zs = topo - 0.32
            fuligem = lambda p: tuple(v * (1.0 - 0.45 * suave(zs - 1.0, zs + 0.3, p[2])) for v in self.cor_pedra(p))  # noqa: E731
            self._caixa_cor(P, cx - m, cy - m, z0, cx + m, cy + m, zs, 0.03, fuligem, sem=("topo",))
            self._caixa_cor(P, cx - m - 0.07, cy - m - 0.07, zs, cx + m + 0.07, cy + m + 0.07, zs + 0.13, 0.03, fuligem)
            self._caixa_cor(P, cx - m + 0.02, cy - m + 0.02, zs + 0.13, cx + m - 0.02, cy + m - 0.02, zs + 0.32, 0.03, fuligem)
            e = m - 0.10
            z = zs + 0.322
            self.quad("lor_kit_escuro", (cx - e, cy - e, z), (cx + e, cy - e, z), (cx + e, cy + e, z), (cx - e, cy + e, z), cor=(1.0, 1.0, 1.0))

    def _caixa_cor(self, mat, x0, y0, z0, x1, y1, z1, ch, corfn, sem=()):
        n0 = len(self.tris)
        self.caixa(mat, x0, y0, z0, x1, y1, z1, ch=ch, sem=sem)
        for i in range(n0, len(self.tris)):
            m, pts, n, uv, _ = self.tris[i]
            self.tris[i] = (m, pts, n, uv, [corfn(p) for p in pts])

    # ------------------------------------------------------------------------------------------------ pisos
    def pisos_(self):
        feito = {}
        for e in self.pisos:
            mat = "lor_kit_madeira" if e.get("material") == "madeira" else "lor_kit_laje"
            x0, y0, x1, y1 = e["tiles"]
            for tx in range(x0, x1 + 1):
                for ty in range(y0, y1 + 1):
                    feito[(tx, ty)] = mat
        base = dict(feito)
        for (tx, ty), mat in base.items():           # por baixo dos maciços vizinhos: sem fresta entre o piso e o pé da parede
            for n in ((tx - 1, ty), (tx + 1, ty), (tx, ty - 1), (tx, ty + 1), (tx - 1, ty - 1), (tx + 1, ty - 1), (tx - 1, ty + 1), (tx + 1, ty + 1)):
                if n in self.mass and n not in feito:
                    pe = self.pe[n]
                    cheio = pe[2] - pe[0] > T - 0.1 and pe[3] - pe[1] > T - 0.1
                    if not cheio or self.mass[n]["tipo"] in ("canteiro",):
                        feito[n] = mat
                    else:
                        feito[n] = mat
        z = PISO_Y

        def cor(x, y, mat):
            tx, ty = int(round(x / T)), int(round(y / T))
            perto = any(q in self.mass for q in ((tx, ty), (tx - 1, ty), (tx, ty - 1), (tx - 1, ty - 1)))
            k = (0.66 if perto else 0.93) + 0.07 * ruido(x * 0.4, y * 0.4, 0.0, 21)
            return (k, k, k * (0.97 if perto else 1.0))
        for (tx, ty), mat in sorted(feito.items()):
            xa, ya, xb, yb = tx * T, ty * T, (tx + 1) * T, (ty + 1) * T
            pts = [(xa, ya, z), (xb, ya, z), (xb, yb, z), (xa, yb, z)]
            cs = [cor(p[0], p[1], mat) for p in pts]
            veio = (1.0, 0.0, 0.0) if mat == "lor_kit_madeira" else None
            self.tri(mat, pts[0], pts[1], pts[2], cor=[cs[0], cs[1], cs[2]], veio=veio)
            self.tri(mat, pts[0], pts[2], pts[3], cor=[cs[0], cs[2], cs[3]], veio=veio)

    def tudo(self):
        self.etapas = []
        for nome, fn in (("maciço (paredes, rodapé, contrafortes)", self.macico), ("capas e tampos", self.capas),
                         ("cunhais", self.cunhais), ("janelas", self.janelas), ("telhados", self.telhados_),
                         ("chaminés", self.chamines_), ("pisos", self.pisos_)):
            n = len(self.tris)
            fn()
            self.etapas.append((nome, len(self.tris) - n))


def dentro_do_blender():
    a = sys.argv[sys.argv.index("--") + 1:]
    plan_path, kit_path, out_path = a[0], a[1], a[2]
    log = []
    try:
        plan = json.load(open(plan_path, encoding="utf-8"))
        kit = json.load(open(kit_path, encoding="utf-8"))
        obra = Obra(plan, kit)
        obra.tudo()
        ax, ay = plan["ancora"][0] * T, plan["ancora"][1] * T
        out = {"lugar": plan["lugar"], "avisos": obra.avisos, "etapas": obra.etapas, "blender": ".".join(str(v) for v in bpy.app.version), "tris": []}
        for mat, pts, n, uv, cor in obra.tris:
            rec = [MATERIAIS.index(mat)]
            for p in pts:
                rec += [round(p[0] - ax, 5), round(p[2], 5), round(-(p[1] - ay), 5)]      # glTF: y para cima, z = sul
            rec += [round(n[0], 5), round(n[2], 5), round(-n[1], 5)]
            for q in uv:
                rec += [round(q[0], 5), round(q[1], 5)]
            for c in cor:
                rec += [round(min(1.0, max(0.0, v)), 4) for v in c]
            out["tris"].append(rec)
        with open(out_path, "w", encoding="utf-8") as f:
            json.dump(out, f)
        log.append("ok %d triangulos" % len(obra.tris))
    except Exception:
        import traceback
        log.append("ERRO\n" + traceback.format_exc())
    with open(out_path + ".relatorio.txt", "w", encoding="utf-8") as f:
        f.write("\n".join(log))


# ====================================================================================================================
# Metade de fora: lança o Blender, escreve o .glb e confere as regras
# ====================================================================================================================

def escrever_glb(dump, kit, destino):
    """Um mesh, uma primitiva por material; texturas por caminho relativo a Kit/texturas/ (nenhuma cópia por lugar)."""
    por_mat = {}
    for rec in dump["tris"]:
        por_mat.setdefault(rec[0], []).append(rec)
    blob = bytearray()
    views, accs, prims, mats, texs, imgs = [], [], [], [], [], []
    img_index = {}
    rel = os.path.relpath(os.path.join(LOR, "Kit", "texturas"), os.path.dirname(destino)).replace("\\", "/")

    def view(data, target):
        while len(blob) % 4:
            blob.append(0)
        views.append({"buffer": 0, "byteOffset": len(blob), "byteLength": len(data), "target": target})
        blob.extend(data)
        return len(views) - 1

    def tex(arquivo):
        if arquivo not in img_index:
            img_index[arquivo] = len(imgs)
            imgs.append({"uri": rel + "/" + arquivo, "name": os.path.splitext(arquivo)[0],
                         "mimeType": "image/png" if arquivo.endswith(".png") else "image/jpeg"})
            texs.append({"source": img_index[arquivo], "sampler": 0})
        return img_index[arquivo]
    contagem = {}
    for mi in sorted(por_mat):
        nome = MATERIAIS[mi]
        verts, index, idx = [], {}, []
        for rec in por_mat[mi]:
            p = [rec[1:4], rec[4:7], rec[7:10]]
            n = rec[10:13]
            uv = [rec[13:15], rec[15:17], rec[17:19]]
            c = [rec[19:22], rec[22:25], rec[25:28]]
            # tangente do triângulo: a direção em que u cresce (glTF: bitangente = normal x tangente * w)
            e1 = [p[1][i] - p[0][i] for i in range(3)]; e2 = [p[2][i] - p[0][i] for i in range(3)]
            du1, dv1 = uv[1][0] - uv[0][0], uv[1][1] - uv[0][1]
            du2, dv2 = uv[2][0] - uv[0][0], uv[2][1] - uv[0][1]
            det = du1 * dv2 - du2 * dv1
            if abs(det) < 1e-12:
                tg = e1; bt = [0.0, 0.0, 0.0]
            else:
                tg = [(e1[i] * dv2 - e2[i] * dv1) / det for i in range(3)]
                bt = [(e2[i] * du1 - e1[i] * du2) / det for i in range(3)]
            d = sum(tg[i] * n[i] for i in range(3))
            tg = [tg[i] - n[i] * d for i in range(3)]
            ln = math.sqrt(sum(v * v for v in tg)) or 1.0
            tg = [v / ln for v in tg]
            cr = [n[1] * tg[2] - n[2] * tg[1], n[2] * tg[0] - n[0] * tg[2], n[0] * tg[1] - n[1] * tg[0]]
            # a textura tem v para baixo; a bitangente do glTF aponta para onde v diminui
            w = 1.0 if sum(cr[i] * bt[i] for i in range(3)) <= 0 else -1.0
            for k in range(3):
                key = (tuple(p[k]), tuple(n), tuple(round(v, 4) for v in tg), w, tuple(uv[k]), tuple(c[k]))
                i = index.get(key)
                if i is None:
                    i = index[key] = len(verts)
                    verts.append(key)
                idx.append(i)
        contagem[nome] = len(idx) // 3
        pos = b"".join(struct.pack("<3f", *v[0]) for v in verts)
        nor = b"".join(struct.pack("<3f", *v[1]) for v in verts)
        tan = b"".join(struct.pack("<4f", v[2][0], v[2][1], v[2][2], v[3]) for v in verts)
        uvs = b"".join(struct.pack("<2f", *v[4]) for v in verts)
        col = b"".join(struct.pack("<4B", *(int(round(x * 255)) for x in v[5]), 255) for v in verts)
        big = len(verts) > 65535
        ind = struct.pack("<%d%s" % (len(idx), "I" if big else "H"), *idx)
        lo = [min(v[0][i] for v in verts) for i in range(3)]
        hi = [max(v[0][i] for v in verts) for i in range(3)]
        a0 = len(accs)
        accs.append({"bufferView": view(pos, 34962), "componentType": 5126, "count": len(verts), "type": "VEC3", "min": lo, "max": hi})
        accs.append({"bufferView": view(nor, 34962), "componentType": 5126, "count": len(verts), "type": "VEC3"})
        accs.append({"bufferView": view(tan, 34962), "componentType": 5126, "count": len(verts), "type": "VEC4"})
        accs.append({"bufferView": view(uvs, 34962), "componentType": 5126, "count": len(verts), "type": "VEC2"})
        accs.append({"bufferView": view(col, 34962), "componentType": 5121, "normalized": True, "count": len(verts), "type": "VEC4"})
        accs.append({"bufferView": view(ind, 34963), "componentType": 5125 if big else 5123, "count": len(idx), "type": "SCALAR"})
        prims.append({"attributes": {"POSITION": a0, "NORMAL": a0 + 1, "TANGENT": a0 + 2, "TEXCOORD_0": a0 + 3, "COLOR_0": a0 + 4},
                      "indices": a0 + 5, "material": len(mats)})
        k = kit["materiais"].get(nome)
        if k is None:
            mats.append({"name": nome, "pbrMetallicRoughness": {"baseColorFactor": [0.012, 0.011, 0.012, 1.0], "metallicFactor": 0.0, "roughnessFactor": 1.0}})
        else:
            orm = tex(k["orm"])
            mats.append({"name": nome,
                         "pbrMetallicRoughness": {"baseColorTexture": {"index": tex(k["cor"])},
                                                  "metallicRoughnessTexture": {"index": orm},
                                                  "metallicFactor": 1.0, "roughnessFactor": 1.0},
                         "normalTexture": {"index": tex(k["normal"]), "scale": 1.0},
                         "occlusionTexture": {"index": orm}})
    while len(blob) % 4:
        blob.append(0)
    doc = {"asset": {"version": "2.0", "generator": "Tools/Lorencia/gerar_alvenaria.py"}, "scene": 0, "scenes": [{"nodes": [0]}],
           "nodes": [{"mesh": 0, "name": "lor_%s_alvenaria" % dump["lugar"]}],
           "meshes": [{"name": "lor_%s_alvenaria" % dump["lugar"], "primitives": prims}],
           "materials": mats, "textures": texs, "images": imgs,
           "samplers": [{"wrapS": 10497, "wrapT": 10497, "magFilter": 9729, "minFilter": 9987}],
           "buffers": [{"byteLength": len(blob)}], "bufferViews": views, "accessors": accs}
    js = json.dumps(doc, separators=(",", ":")).encode("utf-8")
    js += b" " * ((4 - len(js) % 4) % 4)
    with open(destino, "wb") as f:
        f.write(b"glTF" + struct.pack("<II", 2, 12 + 8 + len(js) + 8 + len(blob)))
        f.write(struct.pack("<I", len(js)) + b"JSON" + js)
        f.write(struct.pack("<I", len(blob)) + b"BIN\0" + bytes(blob))
    return contagem


def conferir(dump, plan):
    """Regras da decisão #156: o que tem altura fica em tile bloqueado (até 0,10 m para fora); piso rente ao chão."""
    grade = json.load(open(os.path.join(LOR, "bloqueio.json"), encoding="utf-8"))
    bloqueado = set()
    for v in grade["volumes"]:
        x0, y0, x1, y1 = v["tiles"]
        for tx in range(x0, x1 + 1):
            for ty in range(y0, y1 + 1):
                bloqueado.add((tx, ty))
    # Tile livre na grade mas cercado pelos oito lados por tile bloqueado: ninguém chega nele, não precisa de colisão.
    # Conta como bloqueado e sai escrito no relatório, para a grade ser corrigida.
    cercados = []
    for el in plan["alvenaria"]:
        x0, y0, x1, y1 = el["tiles"]
        for tx in range(x0, x1 + 1):
            for ty in range(y0, y1 + 1):
                if (tx, ty) not in bloqueado and (tx, ty) not in cercados and all(
                        (tx + i, ty + j) in bloqueado for i in (-1, 0, 1) for j in (-1, 0, 1) if i or j):
                    cercados.append((tx, ty))
    bloqueado.update(cercados)
    ax, ay = plan["ancora"]
    pior, onde, piso_max, baixo = 0.0, None, 0.0, 0.0

    def fora(wx, wy):
        tx, ty = int(math.floor(wx)), int(math.floor(wy))
        if (tx, ty) in bloqueado:
            return 0.0
        best = 1e9
        for qx in range(tx - 1, tx + 2):
            for qy in range(ty - 1, ty + 2):
                if (qx, qy) in bloqueado:
                    dx = max(qx - wx, 0.0, wx - (qx + 1))
                    dy = max(qy - wy, 0.0, wy - (qy + 1))
                    best = min(best, math.hypot(dx, dy) * T)
        return best

    for rec in dump["tris"]:
        mat = MATERIAIS[rec[0]]
        P = [rec[1 + 3 * k:4 + 3 * k] for k in range(3)]
        baixo = min(baixo, P[0][1], P[1][1], P[2][1])
        if max(p[1] for p in P) <= 0.03 + 1e-6:
            if mat in ("lor_kit_laje", "lor_kit_madeira"):
                piso_max = max(piso_max, max(p[1] for p in P))
            continue
        # não só os cantos: o triângulo inteiro, em pontos a cada 0,15 m (uma placa comprida passa por cima de um tile)
        lado = max(math.dist(P[i], P[(i + 1) % 3]) for i in range(3))
        n = max(1, min(40, int(math.ceil(lado / 0.15))))
        for i in range(n + 1):
            for j in range(n + 1 - i):
                u, v = i / n, j / n
                w = 1.0 - u - v
                x = P[0][0] * w + P[1][0] * u + P[2][0] * v
                y = P[0][1] * w + P[1][1] * u + P[2][1] * v
                z = P[0][2] * w + P[1][2] * u + P[2][2] * v
                if y <= 0.03 + 1e-6:
                    continue
                wx, wy = x / T + ax, -z / T + ay          # em tiles
                d = fora(wx, wy)
                if d > pior:
                    pior, onde = d, (round(wx, 2), round(wy, 2), round(y, 2), mat)
    conferir.cercados = cercados
    return pior, onde, piso_max, baixo


def fora_do_blender():
    import subprocess
    import time
    sys.stdout.reconfigure(encoding="utf-8")
    if len(sys.argv) < 2:
        print(__doc__)
        sys.exit(1)
    plan_path = os.path.abspath(sys.argv[1])
    plan = json.load(open(plan_path, encoding="utf-8"))
    work = os.path.abspath(sys.argv[2]) if len(sys.argv) > 2 else os.path.join("C:/tmp/lorencia_tripo/kit", plan["lugar"])
    os.makedirs(work, exist_ok=True)       # fora de AppData: o Blender da loja não enxerga AppData de fora
    kit_path = os.path.join(LOR, "Kit", "texturas", "kit.json")
    kit = json.load(open(kit_path, encoding="utf-8"))
    dump_path = os.path.join(work, "triangulos.json")
    rel = dump_path + ".relatorio.txt"
    for p in (dump_path, rel):
        if os.path.exists(p):
            os.remove(p)
    cmd = ["blender-launcher.exe", "-b", "--factory-startup", "--python", os.path.abspath(__file__), "--", plan_path, kit_path, dump_path]
    try:
        subprocess.run(cmd, timeout=600)
    except FileNotFoundError:
        # o lançador da loja é um atalho de aplicativo: se o Python não o achar, o PowerShell acha
        ps = "Start-Process -FilePath blender-launcher.exe -ArgumentList %s -Wait -WindowStyle Hidden" % ",".join("'\"%s\"'" % c if " " in c or "\\" in c or "/" in c else "'%s'" % c for c in cmd[1:])
        subprocess.run(["powershell", "-NoProfile", "-Command", ps], timeout=600)
    n = 0
    while not os.path.exists(rel) and n < 100:
        time.sleep(3)
        n += 1
    if not os.path.exists(rel):
        print("sem relatório: o Blender não terminou ou não abriu")
        sys.exit(2)
    texto = open(rel, encoding="utf-8").read()
    if not texto.startswith("ok"):
        print(texto)
        sys.exit(2)
    dump = json.load(open(dump_path, encoding="utf-8"))
    destino = os.path.join(LOR, "Props", "lor_%s_alvenaria.glb" % plan["lugar"])
    contagem = escrever_glb(dump, kit, destino)
    pior, onde, piso_max, baixo = conferir(dump, plan)
    total = sum(contagem.values())
    print("lor_%s_alvenaria.glb  (Blender %s)" % (plan["lugar"], dump["blender"]))
    for nome in MATERIAIS:
        if nome in contagem:
            print("  %-18s %6d triângulos" % (nome, contagem[nome]))
    print("  %-18s %6d triângulos, %d KB" % ("total", total, os.path.getsize(destino) // 1024))
    for nome, n in dump["etapas"]:
        print("    %-40s %6d" % (nome, n))
    for a in dump["avisos"]:
        print("  aviso: " + a)
    for c in getattr(conferir, "cercados", []):
        print("  aviso: tile (%d,%d) está livre na grade mas cercado por tile bloqueado: contado como bloqueado" % c)
    print("  para fora de tile bloqueado: %.3f m (máximo %.2f)%s" % (pior, FORA_MAX, "" if onde is None else "  em tile (%.2f, %.2f), altura %.2f, %s" % onde))
    print("  piso: até %.3f m do chão (máximo 0,03); ponto mais baixo %.3f" % (piso_max, baixo))
    print("  na cena: {\"nome\": \"lor_%s_alvenaria\", \"arquivo\": \"res://Assets/Environment/Lorencia/Props/lor_%s_alvenaria.glb\", \"tile\": [%s, %s], \"giro\": 0}"
          % (plan["lugar"], plan["lugar"], plan["ancora"][0], plan["ancora"][1]))
    if pior > FORA_MAX + 1e-4 or piso_max > 0.03 + 1e-6 or baixo < -1e-4:
        print("FORA DA REGRA")
        sys.exit(1)


if __name__ == "__main__":
    if DENTRO:
        dentro_do_blender()
    else:
        fora_do_blender()
