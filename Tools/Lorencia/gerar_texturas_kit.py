# -*- coding: utf-8 -*-
"""Biblioteca de texturas de azulejo de Lorencia (decisão #165), tiradas da pintura das peças já pagas
(pedra, laje, telha, folhagem) e, onde o recorte saía borrado (madeira, ferro), de texturas CC0 de Research/CC0/.

    python Tools/Lorencia/gerar_texturas_kit.py [pasta de trabalho] [só estes nomes...]

Para cada material da lista RECEITAS: fotografa de frente a face indicada da peça (projetar_textura_glb.py),
recorta a região, tira a sombra pintada e a inclinação de baixa frequência, fecha a repetição nos dois sentidos
por um corte de custo mínimo (a emenda segue a junta das pedras em vez de atravessar uma pedra) e grava
cor, normal e ORM em Client/Assets/Environment/Lorencia/Kit/texturas/, mais kit.json (o tamanho real de cada
azulejo em metros e de que peça e região ele saiu), que gerar_alvenaria.py lê para pintar pela posição no mundo.

A normal nunca é girada nem espelhada: cada azulejo sai de uma foto só (ou de duas fotos com a mesma orientação),
com x para a direita e y para cima; quem usa o azulejo põe u para a direita e v para cima.
Não baixa nada e não gasta crédito. A pasta de trabalho (padrão C:/tmp/lorencia_tripo/kit) guarda as fotos
inteiras e um mosaico 3x3 de cada azulejo para conferir a emenda.
"""
import json, os, sys
import numpy as np
from PIL import Image, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from projetar_textura_glb import projetar  # noqa: E402

PROPS = os.path.join(HERE, "..", "..", "Client", "Assets", "Environment", "Lorencia", "Props")
OUT = os.path.join(HERE, "..", "..", "Client", "Assets", "Environment", "Lorencia", "Kit", "texturas")
ORIG = "C:/tmp/lorencia_tripo"   # originais do Tripo, de 2.048 px (se faltarem, usa a pintura reduzida de Props/)

# nome: peça, original (pintura maior, opcional), fotos [(direção, janela x0 y0 x1 y1 em metros no plano da foto)],
#       px por metro da foto, sobreposição da emenda (m) na horizontal e na vertical, lado final em px, e o texto de origem.
RECEITAS = {
    "lor_kit_pedra": {
        "peca": "lor_muralha_4.glb", "original": "muralha_b/bruto.glb", "ppm": 400,
        "fotos": [("0,0,1", (-2.90, 0.71, 0.70, 2.455)), ("0,0,-1", (-2.00, 0.71, 1.60, 2.455))],
        "emenda": (0.40, 0.20), "px": (512, 512), "plano": 0.6, "luz": 0.7, "media": (0.367, 0.326, 0.240),
        "origem": "lor_muralha_4 (muralha da cidade): três fiadas do meio da face sul (0,81 a 2,36 m de altura, "
                  "x de -2,9 a 0,7 m) empilhadas sobre as mesmas três fiadas da face norte (x de -2,0 a 1,6 m)",
    },
    "lor_kit_laje": {
        "peca": "lor_loja_pasi.glb", "original": "loja/bruto.glb", "ppm": 300,
        "fotos": [("+y", (-0.50, -3.00, 2.90, 0.40))],
        "emenda": (0.40, 0.40), "px": (512, 512), "plano": 0.5, "luz": 0.8,
        "origem": "lor_loja_pasi (loja da Pasi): piso do pátio visto de cima, x de -0,5 a 2,9 m, z de -0,4 a 3,0 m",
    },
    "lor_kit_telha": {
        "peca": "lor_loja_pasi.glb", "original": "loja/bruto.glb", "ppm": 400,
        "fotos": [("0,1,-1", (2.83, 2.39, 3.51, 2.845))],
        "emenda": (0.12, 0.0), "px": (256, 256), "plano": 0.3, "luz": 0.35, "nitidez": 1.2,
        "origem": "lor_loja_pasi: terceira saia do telhado verde da torre, lado norte, vista a 45 graus de cima "
                  "(uma fiada inteira de placas: escura em cima, onde a fiada de cima faz sombra, clara na ponta)",
    },
    "lor_kit_madeira": {
        "peca": "lor_galpao_ferreiro.glb", "original": None, "ppm": 300,
        "fotos": [("+z", (-0.955, 0.56, -0.10, 1.60))],
        "emenda": (0.10, 0.40), "px": (256, 256), "plano": 0.25, "luz": 0.85, "nitidez": 1.5, "fusao_v": True, "rugosidade": 0.74,
        "origem": "lor_galpao_ferreiro (galpão do ferreiro): tábuas da frente do caixote de espadas, face sul",
    },
    "lor_kit_ferro": {
        "peca": "lor_loja_pasi.glb", "original": "loja/bruto.glb", "ppm": 500,
        "fotos": [("+z", (3.535, 1.60, 3.60, 1.925))],
        "emenda": (0.0, 0.0), "px": (128, 128), "plano": 0.2, "luz": 0.9, "espelho": True,
        "origem": "lor_loja_pasi: haste de ferro do portão (a mais alta, à esquerda), face sul (espelhado nos dois sentidos para repetir; "
                  "só a cor e o ORM: a normal sai lisa, porque espelhar normal inverte o relevo)",
    },
    "lor_kit_folhagem": {
        "peca": "lor_loja_pasi.glb", "original": "loja/bruto.glb", "ppm": 400,
        "fotos": [("+y", (-1.42, -1.70, -0.90, -0.05))],
        "emenda": (0.10, 0.25), "px": (256, 256), "plano": 0.3, "luz": 0.6,
        "origem": "lor_loja_pasi: faixa de hera e musgo do pátio, ao pé da torre, vista de cima",
    },
}


# Texturas de terceiros sem restrição de uso (CC0), já baixadas pelo batedor em Research/CC0/<fonte>/<nome>/ (cada pasta
# tem o ORIGEM.txt). Entram onde o recorte da peça paga saía borrado: madeira e ferro. A cor é acertada para a da peça
# paga de onde o recorte sairia ("media"), para continuar parecendo da mesma cidade. Este script não baixa nada.
CC0 = os.path.join(HERE, "..", "..", "Research", "CC0")
RECEITAS_CC0 = {
    "lor_kit_madeira": {
        "pasta": "polyhaven/dark_wooden_planks", "cor": "dark_wooden_planks_color_1k.jpg",
        "normal": "dark_wooden_planks_normal_gl_1k.jpg", "rugosidade": "dark_wooden_planks_roughness_1k.jpg", "metal": None,
        "px": (512, 512), "metros": (2.0, 2.0), "veio": "u", "media": (0.27, 0.21, 0.15), "rug_min": 0.72,
        "origem": "CC0, Poly Haven, dark_wooden_planks (Research/CC0/polyhaven/dark_wooden_planks), reduzida de 1.024 "
                  "para 512 px e com a cor acertada para a da madeira do caixote do galpão do ferreiro; o veio corre no u",
    },
    "lor_kit_ferro": {
        "pasta": "ambientcg/Metal046B", "cor": "Metal046B_1K-JPG_Color.jpg", "normal": "Metal046B_1K-JPG_NormalGL.jpg",
        "rugosidade": "Metal046B_1K-JPG_Roughness.jpg", "metal": "Metal046B_1K-JPG_Metalness.jpg",
        "px": (256, 256), "metros": (0.8, 0.8), "media": (0.17, 0.165, 0.17), "rug_min": 0.55,
        "origem": "CC0, ambientCG, Metal046B (Research/CC0/ambientcg/Metal046B), reduzida de 1.024 para 256 px e "
                  "escurecida para o ferro do portão da loja da Pasi",
    },
}


# Desenhadas pelo script, sem foto: o recorte do telhado da loja (uma saia de 0,68 x 0,45 m, vista de lado) saiu
# borrado e com a emenda à mostra a cada 0,56 m. A fiada de placas é desenhada aqui; da peça paga fica a cor.
RECEITAS_DESENHADAS = {
    "lor_kit_telha": {
        "px": (512, 128), "placas": 7, "metros": (7 * 0.96 / 3, 0.56), "media": (0.255, 0.300, 0.200),
        "origem": "desenhada por gerar_texturas_kit.py: uma fiada de sete placas de ardósia (0,32 m cada, a largura de "
                  "uma placa do gerador de alvenaria), ponta de baixo irregular, limo e escorrido; a cor média é a do "
                  "telhado verde da lor_loja_pasi (terceira saia da torre). v 0,04 a 0,93 = a placa; 0,94 a 0,99 = o topo dela",
    },
}


def ruido1(n, comprimento, rng):
    """Ruído suave e periódico em n pontos, com ondas de `comprimento` pontos."""
    k = max(2, int(round(n / comprimento)))
    pts = rng.uniform(-1, 1, k)
    x = np.arange(n) * k / n
    i = np.floor(x).astype(int)
    f = x - i
    f = f * f * (3 - 2 * f)
    return pts[i % k] * (1 - f) + pts[(i + 1) % k] * f


def ruido2(w, h, cx, cy, rng):
    """Ruído suave em w x h, periódico na largura, com ondas de cx por cy pontos."""
    kx, ky = max(2, int(round(w / cx))), max(2, int(round(h / cy))) + 1
    pts = rng.uniform(-1, 1, (ky + 1, kx))
    x = np.arange(w) * kx / w
    y = np.arange(h) * (ky - 1) / h
    i, j = np.floor(x).astype(int), np.floor(y).astype(int)
    fx, fy = x - i, y - j
    fx, fy = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
    a = pts[j][:, i % kx] * (1 - fx) + pts[j][:, (i + 1) % kx] * fx
    b = pts[j + 1][:, i % kx] * (1 - fx) + pts[j + 1][:, (i + 1) % kx] * fx
    return a * (1 - fy[:, None]) + b * fy[:, None]


def build_desenhada(name, rec, work):
    rng = np.random.default_rng(1650)
    W, H = rec["px"]
    n = rec["placas"]
    sw = W / n
    X, Y = np.meshgrid(np.arange(W) + 0.5, np.arange(H) + 0.5)
    V = Y / H
    # as placas: uma por faixa de 0,32 m; duas das sete são um par de ardósias estreitas
    pecas = []
    for i in range(n):
        cortes = [0.0, 1.0]
        if i in (2, 5):
            cortes = [0.0, rng.uniform(0.42, 0.58), 1.0]
        for a, b in zip(cortes[:-1], cortes[1:]):
            pecas.append((i * sw + a * sw, i * sw + b * sw))
    base = np.array(rec["media"]) ** 2.2                     # tudo em luz linear; volta para sRGB na gravação
    limo = np.array((0.33, 0.37, 0.13)) ** 2.2
    frio = np.array((0.24, 0.31, 0.27)) ** 2.2
    cor = np.zeros((H, W, 3))
    alt = np.zeros((H, W))                                   # relevo, para a normal
    dentro = np.zeros((H, W))
    gasto = np.zeros((H, W))
    fim_px = 0.93 * H
    for x0, x1 in pecas:
        larg = x1 - x0
        fundo = rng.uniform(0.84, 0.925) * H                # onde a placa acaba (o resto, até 0,93, é sombra)
        tomba = rng.uniform(-1.6, 1.6)
        u = (X - x0) / larg
        linha = fundo + tomba * (u - 0.5) + 1.1 * ruido1(W, 9, rng)[None, :]
        if rng.random() < 0.6:                              # canto lascado
            lado, tam = rng.random() < 0.5, rng.uniform(6, 13)
            dist = (X - x0) if lado else (x1 - X)
            linha = linha - np.clip(tam - dist, 0, None) * rng.uniform(0.6, 1.1)
        d = np.minimum(np.minimum(X - x0, x1 - X) - 1.5, linha - Y)      # distância à borda da placa
        m = np.clip(d / 1.3 + 0.5, 0, 1) * ((X >= x0) & (X < x1))
        tom = rng.uniform(0.70, 1.22)
        puxa = rng.uniform(-1, 1)
        c = base * tom
        c = c * (1 - 0.22 * max(0.0, puxa)) + limo * tom * 0.22 * max(0.0, puxa)
        c = c * (1 - 0.30 * max(0.0, -puxa)) + frio * tom * 0.30 * max(0.0, -puxa)
        cor += m[..., None] * c
        dentro += m
        borda = np.clip(1 - (linha - Y) / 3.5, 0, 1) * m     # a ponta de baixo, gasta e mais clara
        gasto += borda
        inclina = rng.uniform(-0.18, 0.18)
        alt += m * (0.55 + 0.35 * np.clip(Y / fim_px, 0, 1) + inclina * (u - 0.5))
        cor += (m * np.clip(1 - (X - x0 - 1.5) / 2.0, 0, 1) * 0.10)[..., None] * c       # quina clara à esquerda
        cor -= (m * np.clip(1 - (x1 - 1.5 - X) / 2.0, 0, 1) * 0.12)[..., None] * c       # e escura à direita
    # escorrido (riscas ao comprido da água), grão, sombra da fiada de cima, limo
    risca = 0.13 * ruido1(W, 5, rng)[None, :] + 0.10 * ruido2(W, H, 3, 46, rng) + 0.06 * ruido1(W, 23, rng)[None, :]
    grao = 0.05 * ruido2(W, H, 2, 2, rng) + 0.05 * ruido2(W, H, 6, 5, rng)
    sombra = 0.74 + 0.26 * np.clip((V - 0.04) / 0.30, 0, 1) ** 0.8
    cor *= ((1 + risca + grao) * sombra)[..., None]
    mancha = np.clip((ruido2(W, H, 40, 34, rng) + 0.45 * ruido2(W, H, 13, 14, rng) + 0.2 * ruido2(W, H, 5, 5, rng)
                      - 0.30 + 0.5 * (V - 0.5)) * 1.6, 0, 1) * np.clip(dentro, 0, 1)
    cor = cor * (1 - 0.38 * mancha[..., None]) + limo * (0.38 * mancha * (1 + risca))[..., None]
    cor *= (1 + 0.30 * gasto * (1 - mancha))[..., None]
    cor += (1 - np.clip(dentro, 0, 1))[..., None] * base * 0.10             # a fresta: quase preta
    topo = Y >= 0.937 * H                                                   # o topo da placa (a espessura), mais escuro
    cor[topo] = (base * 0.42)[None, :] * (1 + risca + grao)[topo][:, None]
    alt = alt + 0.30 * risca + 0.45 * grao + 0.08 * mancha
    alt[topo] = 0.5
    k = 2.6
    gx = (np.roll(alt, -1, 1) - np.roll(alt, 1, 1)) * 0.5
    gy = np.gradient(alt, axis=0)
    nrm = np.dstack([-gx * k, gy * k, np.ones_like(alt)])
    nrm /= np.linalg.norm(nrm, axis=-1, keepdims=True)
    nrm = nrm * 0.5 + 0.5
    col = np.clip(cor, 0, None) ** (1 / 2.2)
    col *= np.array(rec["media"]) / col[int(0.2 * H):int(0.85 * H)].mean((0, 1))      # a cor da placa, sem contar a sombra
    ao = 0.55 + 0.45 * np.clip(dentro, 0, 1)
    rough = np.clip(0.86 + 0.5 * grao - 0.10 * gasto, 0.6, 1.0)
    orm = np.dstack([ao, rough, np.zeros_like(ao)])
    os.makedirs(OUT, exist_ok=True)
    cimg = Image.fromarray(np.clip(col * 255 + 0.5, 0, 255).astype(np.uint8))
    cimg.save(os.path.join(OUT, name + "_cor.jpg"), quality=94, subsampling=0)
    Image.fromarray(np.clip(nrm * 255 + 0.5, 0, 255).astype(np.uint8)).save(os.path.join(OUT, name + "_normal.png"), optimize=True)
    Image.fromarray(np.clip(orm * 255 + 0.5, 0, 255).astype(np.uint8)).save(os.path.join(OUT, name + "_orm.jpg"), quality=90, subsampling=0)
    for tag, img in (("cor", cimg), ("normal", Image.fromarray(np.clip(nrm * 255 + 0.5, 0, 255).astype(np.uint8)))):
        sheet = Image.new("RGB", (W * 2, H * 4))
        for i in range(2):
            for j in range(4):
                sheet.paste(img, (i * W, j * H))
        sheet.save(os.path.join(work, "%s_mosaico_%s.jpg" % (name, tag)), quality=92)
    print("%s: %dx%d px, fiada de %.2f x %.2f m (desenhada)" % (name, W, H, rec["metros"][0], rec["metros"][1]))
    return {"metros": [round(rec["metros"][0], 4), round(rec["metros"][1], 4)], "px": [W, H], "origem": rec["origem"],
            "peca": "lor_loja_pasi.glb (só a cor média)", "desenhada": True,
            "cor": name + "_cor.jpg", "normal": name + "_normal.png", "orm": name + "_orm.jpg"}


def build_cc0(name, rec, work):
    folder = os.path.join(CC0, rec["pasta"])
    size = rec["px"]
    col = np.asarray(Image.open(os.path.join(folder, rec["cor"])).convert("RGB").resize(size, Image.LANCZOS), np.float64) / 255
    col = col * (np.array(rec["media"]) / col.mean((0, 1)))
    nrm = Image.open(os.path.join(folder, rec["normal"])).convert("RGB").resize(size, Image.LANCZOS)
    rough = np.asarray(Image.open(os.path.join(folder, rec["rugosidade"])).convert("L").resize(size, Image.LANCZOS), np.float64) / 255
    rough = np.maximum(rough, rec.get("rug_min", 0.0))
    metal = np.zeros_like(rough)
    if rec.get("metal"):
        metal = np.asarray(Image.open(os.path.join(folder, rec["metal"])).convert("L").resize(size, Image.LANCZOS), np.float64) / 255
    orm = np.dstack([np.ones_like(rough), rough, metal])
    os.makedirs(OUT, exist_ok=True)
    cimg = Image.fromarray(np.clip(col * 255 + 0.5, 0, 255).astype(np.uint8))
    cimg.save(os.path.join(OUT, name + "_cor.jpg"), quality=93, subsampling=0)
    nrm.save(os.path.join(OUT, name + "_normal.png"), optimize=True)
    Image.fromarray(np.clip(orm * 255 + 0.5, 0, 255).astype(np.uint8)).save(os.path.join(OUT, name + "_orm.jpg"), quality=90, subsampling=0)
    sheet = Image.new("RGB", (size[0] * 3, size[1] * 3))
    for i in range(3):
        for j in range(3):
            sheet.paste(cimg, (i * size[0], j * size[1]))
    sheet.save(os.path.join(work, "%s_mosaico_cor.jpg" % name), quality=90)
    print("%s: %dx%d px, azulejo de %.2f x %.2f m (CC0: %s)" % (name, size[0], size[1], rec["metros"][0], rec["metros"][1], rec["pasta"]))
    out = {"metros": list(rec["metros"]), "px": list(size), "origem": rec["origem"], "peca": None, "cc0": "Research/CC0/" + rec["pasta"],
           "cor": name + "_cor.jpg", "normal": name + "_normal.png", "orm": name + "_orm.jpg"}
    if rec.get("veio"):
        out["veio"] = rec["veio"]
    return out


def blur(a, sigma, mode="wrap"):
    """Desfoque gaussiano largo, feito numa cópia reduzida (rápido) e com as bordas espelhadas."""
    f = max(1, int(sigma / 4))
    h, w = a.shape[:2]
    small = resize(a, (max(2, w // f), max(2, h // f)), Image.BOX)
    s = sigma / f
    k = int(max(1, s * 3))
    x = np.arange(-k, k + 1)
    g = np.exp(-x * x / (2.0 * s * s)); g /= g.sum()
    k = min(k, small.shape[0] - 1, small.shape[1] - 1)
    x = np.arange(-k, k + 1)
    g = np.exp(-x * x / (2.0 * s * s)); g /= g.sum()
    pad = np.pad(small, ((k, k), (0, 0), (0, 0)), mode=mode)
    tmp = sum(g[i] * pad[i:i + small.shape[0]] for i in range(2 * k + 1))
    pad = np.pad(tmp, ((0, 0), (k, k), (0, 0)), mode=mode)
    small = sum(g[i] * pad[:, i:i + small.shape[1]] for i in range(2 * k + 1))
    return resize(small, (w, h), Image.BICUBIC)


def seam(cost, cyclic):
    """Caminho de custo mínimo que atravessa a faixa de sobreposição: cost[linha da faixa, posição ao longo]."""
    o, n = cost.shape
    c = cost.copy()
    if cyclic:                      # começa e termina na mesma linha: a emenda fecha quando o azulejo dá a volta
        r0 = int(np.argmin(c[:, :4].mean(1) + c[:, -4:].mean(1)))
        big = c.max() * n + 1.0
        c[:, 0] += big; c[r0, 0] -= big
        c[:, -1] += big; c[r0, -1] -= big
    acc = np.zeros_like(c); back = np.zeros(c.shape, np.int64)
    acc[:, 0] = c[:, 0]
    for j in range(1, n):
        prev = acc[:, j - 1]
        cand = np.stack([np.r_[np.inf, prev[:-1]], prev, np.r_[prev[1:], np.inf]])
        k = np.argmin(cand, 0)
        acc[:, j] = c[:, j] + cand[k, np.arange(o)]
        back[:, j] = np.arange(o) + k - 1
    path = np.zeros(n, np.int64)
    path[-1] = int(np.argmin(acc[:, -1]))
    for j in range(n - 1, 0, -1):
        path[j - 1] = back[path[j], j]
    return path


def merge_v(tops, bottoms, o, cyclic=False, feather=2.0, fade=False):
    """Empilha cada mapa de tops sobre o de bottoms, com o px de sobreposição, cortando pela emenda de menor custo."""
    a, b = tops[0][-o:], bottoms[0][:o]
    cost = ((a - b) ** 2).sum(-1)
    if len(tops) > 1:
        cost = cost + 0.5 * ((tops[1][-o:] - bottoms[1][:o]) ** 2).sum(-1)
    cost = cost + 0.15 * (a.mean(-1) + b.mean(-1)) ** 2      # prefere passar pelo escuro: a junta entre as pedras
    rows = np.arange(o)[:, None]
    if fade:        # veio corrido (madeira): uma passagem larga e reta some melhor do que um corte
        w = np.repeat(np.clip(rows / max(1.0, o - 1.0), 0, 1), cost.shape[1], 1)[..., None]
    else:
        path = seam(cost, cyclic)
        w = np.clip((rows - path[None, :]) / feather + 0.5, 0, 1)[..., None]   # 0 = de cima, 1 = de baixo
    out = []
    for t, btm in zip(tops, bottoms):
        mid = t[-o:] * (1 - w) + btm[:o] * w
        out.append(np.concatenate([t[:-o], mid, btm[o:]], 0))
    return out


def wrap_v(maps, o, cyclic, fade=False):
    if o <= 0:
        return maps
    L = maps[0].shape[0]
    merged = merge_v(maps, maps, o, cyclic, fade=fade)
    k = (L - o) // 2
    return [m[k:k + L - o] for m in merged]


def wrap_h(maps, o, cyclic):
    t = wrap_v([np.swapaxes(m, 0, 1) for m in maps], o, cyclic)
    return [np.swapaxes(m, 0, 1) for m in t]


def resize(a, size, kind=Image.LANCZOS):
    ch = [np.asarray(Image.fromarray(a[..., i].astype(np.float32), "F").resize(size, kind)) for i in range(a.shape[2])]
    return np.stack(ch, -1)


def build(name, rec, work):
    paint = os.path.join(ORIG, rec["original"]) if rec.get("original") else None
    if paint and not os.path.exists(paint):
        paint = None
    ppm = rec["ppm"]
    strips = []
    for direction, win in rec["fotos"]:
        c, n, o, _relief, _ = projetar(os.path.join(PROPS, rec["peca"]), direction, ppm, win, paint)
        cover = c[..., 3].mean()
        if cover < 0.995:
            print("  aviso: %s %s tem %.1f%% da janela sem malha" % (name, direction, 100 - 100 * cover))
        strips.append([c[..., :3].astype(np.float64), n.astype(np.float64), o.astype(np.float64)])
        Image.fromarray(np.clip(c[..., :3] * 255, 0, 255).astype(np.uint8)).save(
            os.path.join(work, "%s_foto_%d.png" % (name, len(strips))))
    oh, ov = int(round(rec["emenda"][0] * ppm)), int(round(rec["emenda"][1] * ppm))
    sig = rec["plano"] * ppm
    # sombra pintada: tira de cada foto a variação de luz de baixa frequência ANTES de fechar a repetição
    # (o azulejo repetido não pode ter um lado mais escuro, e a emenda não pode juntar um lado claro a um escuro)
    media = np.mean([st[0].mean((0, 1)) for st in strips], 0)
    for st in strips:
        low = blur(st[0], sig, "reflect")
        flat = st[0] * (media / np.maximum(low, 1e-3))
        st[0] = st[0] * (1 - rec["luz"]) + flat * rec["luz"]
    maps = strips[0]
    for extra in strips[1:]:
        maps = merge_v(maps, extra, ov)
    if rec.get("espelho"):
        col, _nrm, orm = maps
        col = np.concatenate([np.concatenate([col, col[:, ::-1]], 1), np.concatenate([col[::-1], col[::-1, ::-1]], 1)], 0)
        orm = np.concatenate([np.concatenate([orm, orm[:, ::-1]], 1), np.concatenate([orm[::-1], orm[::-1, ::-1]], 1)], 0)
        nrm = np.zeros_like(col); nrm[...] = (0.5, 0.5, 1.0)
        maps = [col, nrm, orm]
        meters = (2 * (rec["fotos"][0][1][2] - rec["fotos"][0][1][0]), 2 * (rec["fotos"][0][1][3] - rec["fotos"][0][1][1]))
    else:
        maps = wrap_h(maps, oh, False)
        maps = wrap_v(maps, ov, True, rec.get("fusao_v", False))
        meters = (maps[0].shape[1] / ppm, maps[0].shape[0] / ppm)
    col, nrm, orm = maps
    if rec.get("media"):            # a cor média do azulejo fica igual à da face inteira da peça de onde saiu
        col = col * (np.array(rec["media"]) / col.mean((0, 1)))
    # normal: tira a inclinação da parede inteira (fica só o relevo das pedras) e normaliza
    v = nrm * 2 - 1
    v[..., :2] -= blur(v[..., :2], sig)
    v[..., 2] = np.sqrt(np.clip(1 - (v[..., :2] ** 2).sum(-1), 0.05, 1))
    v /= np.linalg.norm(v, axis=-1, keepdims=True)
    nrm = v * 0.5 + 0.5
    size = rec["px"]
    col, nrm, orm = resize(col, size), resize(nrm, size), resize(orm, size)
    v = nrm * 2 - 1
    v /= np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-6)
    nrm = v * 0.5 + 0.5
    os.makedirs(OUT, exist_ok=True)
    cimg = Image.fromarray(np.clip(col * 255 + 0.5, 0, 255).astype(np.uint8))
    if rec.get("nitidez"):
        cimg = cimg.filter(ImageFilter.UnsharpMask(radius=2, percent=int(100 * rec["nitidez"]), threshold=1))
    cimg.save(os.path.join(OUT, name + "_cor.jpg"), quality=93, subsampling=0)
    Image.fromarray(np.clip(nrm * 255 + 0.5, 0, 255).astype(np.uint8)).save(os.path.join(OUT, name + "_normal.png"), optimize=True)
    orm[..., 2] = 0.0 if name != "lor_kit_ferro" else orm[..., 2]     # pedra, madeira e telha não são metal
    if rec.get("rugosidade"):                                         # madeira velha não brilha
        orm[..., 1] = np.maximum(orm[..., 1], rec["rugosidade"])
    Image.fromarray(np.clip(orm * 255 + 0.5, 0, 255).astype(np.uint8)).save(os.path.join(OUT, name + "_orm.jpg"), quality=90, subsampling=0)
    # mosaico 3x3 para conferir a emenda de perto
    for tag, img in (("cor", cimg), ("normal", Image.fromarray(np.clip(nrm * 255 + 0.5, 0, 255).astype(np.uint8)))):
        sheet = Image.new("RGB", (size[0] * 3, size[1] * 3))
        for i in range(3):
            for j in range(3):
                sheet.paste(img, (i * size[0], j * size[1]))
        sheet.save(os.path.join(work, "%s_mosaico_%s.jpg" % (name, tag)), quality=90)
    mean = np.asarray(cimg, np.float64).mean((0, 1)) / 255
    print("%s: %dx%d px, azulejo de %.2f x %.2f m, cor média %.2f %.2f %.2f" % (name, size[0], size[1], meters[0], meters[1], *mean))
    return {"metros": [round(meters[0], 4), round(meters[1], 4)], "px": list(size), "origem": rec["origem"],
            "peca": rec["peca"], "cor": name + "_cor.jpg", "normal": name + "_normal.png", "orm": name + "_orm.jpg"}


def main():
    args = sys.argv[1:]
    work = args[0] if args else "C:/tmp/lorencia_tripo/kit"
    only = args[1:]
    os.makedirs(work, exist_ok=True)
    kit_path = os.path.join(OUT, "kit.json")
    kit = json.load(open(kit_path, encoding="utf-8")) if os.path.exists(kit_path) else {
        "versao": 1,
        "origem": "Texturas de azulejo de Lorencia, feitas por Tools/Lorencia/gerar_texturas_kit.py (decisão #165): recortes da pintura das peças pagas (pedra, laje, folhagem), arte livre CC0 de Research/CC0 (madeira, ferro) e uma desenhada pelo script (telha). Crédito gasto: zero. 'metros' é o tamanho real de uma repetição; quem pinta pela posição no mundo usa u = distância / metros[0], v = altura / metros[1].",
        "materiais": {}}
    kit["origem"] = "Texturas de azulejo de Lorencia, feitas por Tools/Lorencia/gerar_texturas_kit.py (decisão #165): recortes da pintura das peças pagas (pedra, laje, folhagem), arte livre CC0 de Research/CC0 (madeira, ferro) e uma desenhada pelo script (telha). Crédito gasto: zero. 'metros' é o tamanho real de uma repetição; quem pinta pela posição no mundo usa u = distância / metros[0], v = altura / metros[1]."
    for name, rec in RECEITAS.items():
        if only and name not in only:
            continue
        if name in RECEITAS_DESENHADAS:
            kit["materiais"][name] = build_desenhada(name, RECEITAS_DESENHADAS[name], work)
        elif name in RECEITAS_CC0 and os.path.isdir(os.path.join(CC0, RECEITAS_CC0[name]["pasta"])):
            kit["materiais"][name] = build_cc0(name, RECEITAS_CC0[name], work)
        else:                       # sem a pasta do CC0, vale o recorte da peça paga
            kit["materiais"][name] = build(name, rec, work)
    os.makedirs(OUT, exist_ok=True)
    with open(kit_path, "w", encoding="utf-8", newline="\n") as f:
        json.dump(kit, f, ensure_ascii=False, indent=2)
        f.write("\n")


if __name__ == "__main__":
    main()
