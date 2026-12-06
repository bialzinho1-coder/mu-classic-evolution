# -*- coding: utf-8 -*-
"""Kit de móveis de Lorencia (decisão #165): um GLB só, um nó por móvel, um atlas de 1.024 pontos.

Tudo sai daqui, sem crédito pago: a pintura é recortada das peças que já pagamos e os móveis são modelados por este
script num Blender em segundo plano. Quatro etapas (o gerar_moveis.ps1 roda todas na ordem):

    python  gerar_moveis.py recortes                      projeta as peças pagas e guarda os recortes em
                                                          Tools/Lorencia/moveis_recortes/ (lento; só quando os
                                                          recortes mudam; precisa de numpy e Pillow)
    python  gerar_moveis.py atlas <pasta de trabalho>     monta cor.png, normal.png e orm.png a partir dos recortes
    blender -b --factory-startup --python gerar_moveis.py -- malha <pasta de trabalho>
                                                          modela os móveis e exporta <pasta>/kit_cru.glb (sem texturas)
    python  gerar_moveis.py fechar <pasta de trabalho> <saida.glb>
                                                          põe o atlas dentro do GLB e grava <saida>.json com as medidas

Convenções do kit (as mesmas do pedido):
    - cada móvel é um nó filho direto da raiz, com a malha na origem: centro da base em (0, 0), base em y = 0,
      frente para +Z do Godot (sul; no Blender é -Y), medidas em metros;
    - os de parede (tocha, porta, prateleira, estandarte, placa) têm a origem no plano da parede e saem para +Z;
    - um material só, "lor_kit_movel_atlas", com cor, normal e ORM do atlas.

De onde saiu a pintura: a tabela RECORTES, mais abaixo. O relevo (normal) NÃO é recortado das peças: é calculado aqui
a partir da altura de cada região (veio da madeira, martelado do ferro, trama do pano), com o verde para cima (OpenGL),
para não haver relevo invertido por recorte girado.
"""
import json
import math
import os
import random
import struct
import sys

AQUI = os.path.dirname(os.path.abspath(__file__))
RAIZ = os.path.dirname(os.path.dirname(AQUI))
PROPS = os.path.join(RAIZ, "Client", "Assets", "Environment", "Lorencia", "Props")
SOLTOS = r"C:\tmp\lorencia_tripo\objetos"   # objetos tirados do modelo pago (decisão #164); não são versionados
PASTA_RECORTES = os.path.join(AQUI, "moveis_recortes")
MATERIAL = "lor_kit_movel_atlas"
ATLAS = 1024

# ---------------------------------------------------------------------------------------------------------------
# De onde sai cada recorte: (peça paga, vista da projeção, pontos por metro, caixa em pontos na projeção, filtro).
# A projeção é ortográfica, sem luz (só a cor pintada). Filtro "ouro"/"claro": em vez da caixa inteira, só os pontos
# daquela cor (a ferragem dourada do baú; as balas de ferro claro), embaralhados: servem de paleta, não de desenho.
# ---------------------------------------------------------------------------------------------------------------
RECORTES = {
    "mad_carroca_1": (os.path.join(PROPS, "lor_carroca.glb"), "leste", 300, (30, 296, 610, 340), None),
    "mad_carroca_2": (os.path.join(PROPS, "lor_carroca.glb"), "leste", 300, (30, 345, 610, 388), None),
    "mad_carroca_3": (os.path.join(PROPS, "lor_carroca.glb"), "leste", 300, (60, 392, 610, 436), None),
    "mad_barril": (os.path.join(SOLTOS, "barril.glb"), "sul", 400, (70, 130, 390, 410), None),
    "topo_barril": (os.path.join(SOLTOS, "barril.glb"), "cima", 400, (90, 90, 370, 370), None),
    "aro_barril": (os.path.join(SOLTOS, "barril.glb"), "sul", 400, (20, 90, 440, 114), None),
    "mad_caixote": (os.path.join(SOLTOS, "caixotes.glb"), "sul", 400, (300, 180, 470, 400), None),
    "mad_caixa_armas": (os.path.join(PROPS, "lor_galpao_ferreiro.glb"), "sul", 160, (700, 392, 845, 578), None),
    "mad_toldo": (os.path.join(PROPS, "lor_galpao_ferreiro.glb"), "cima", 160, (600, 483, 1400, 550), None),
    "estopa": (os.path.join(PROPS, "lor_galpao_ferreiro.glb"), "sul", 160, (1015, 480, 1085, 590), None),
    "pedra": (os.path.join(PROPS, "lor_galpao_ferreiro.glb"), "sul", 160, (1130, 440, 1470, 590), None),
    "mad_balas": (os.path.join(PROPS, "lor_caixa_balas.glb"), "sul", 500, (10, 70, 160, 190), None),
    "estanho": (os.path.join(PROPS, "lor_caixa_balas.glb"), "cima", 500, (0, 0, 680, 480), "claro"),
    "brasa": (os.path.join(SOLTOS, "forja.glb"), "cima", 500, (150, 100, 400, 280), None),
    "ferro_grade": (os.path.join(PROPS, "lor_loja_pasi.glb"), "leste", 170, (923, 872, 973, 1118), None),
    "pano_azul": (os.path.join(PROPS, "lor_loja_pasi.glb"), "leste", 170, (1115, 665, 1146, 840), None),
    "verde": (os.path.join(PROPS, "lor_loja_pasi.glb"), "leste", 170, (750, 403, 827, 534), None),
    "pano_vermelho": (os.path.join(PROPS, "lor_loja_pasi.glb"), "sul", 170, (962, 1030, 1010, 1100), None),
    "vermelho": (os.path.join(PROPS, "lor_loja_pasi.glb"), "sul", 170, (1036, 985, 1066, 1013), None),
    "barro": (os.path.join(PROPS, "lor_loja_pasi.glb"), "sul", 170, (603, 1015, 618, 1138), None),
    "bau_escuro": (os.path.join(PROPS, "lor_bau.glb"), "norte", 600, (190, 150, 430, 320), None),
    "ouro": (os.path.join(PROPS, "lor_bau.glb"), "sul", 600, (0, 0, 903, 894), "ouro"),
}
ORIGEM = {
    "mad_carroca_1": "lor_carroca.glb, tábua de cima da lateral leste da caçamba",
    "mad_carroca_2": "lor_carroca.glb, tábua do meio da lateral leste da caçamba",
    "mad_carroca_3": "lor_carroca.glb, tábua de baixo da lateral leste da caçamba",
    "mad_barril": "objetos/barril.glb, aduelas entre os dois aros, vistas do sul (giradas: o veio fica deitado)",
    "topo_barril": "objetos/barril.glb, tampo visto de cima",
    "aro_barril": "objetos/barril.glb, aro de ferro de cima",
    "mad_caixote": "objetos/caixotes.glb, face sul do caixote (girada: o veio fica deitado)",
    "mad_caixa_armas": "lor_galpao_ferreiro.glb, tábuas da caixa de espadas, face sul (giradas)",
    "mad_toldo": "lor_galpao_ferreiro.glb, viga clara do pátio, vista de cima",
    "estopa": "lor_galpao_ferreiro.glb, sacos amarelados encostados na parede sul",
    "pedra": "lor_galpao_ferreiro.glb, parede de pedra, face sul",
    "mad_balas": "lor_caixa_balas.glb, lateral sul da caixa",
    "estanho": "lor_caixa_balas.glb, balas de ferro claro (só os pontos claros, como paleta)",
    "brasa": "objetos/forja.glb, brasas da cuba vistas de cima",
    "ferro_grade": "lor_loja_pasi.glb, poste de ferro da grade, face leste",
    "pano_azul": "lor_loja_pasi.glb, faixa azul lisa do estandarte (sem o emblema)",
    "verde": "lor_loja_pasi.glb, telha verde do telhado",
    "pano_vermelho": "lor_loja_pasi.glb, flâmula rosada da banca",
    "vermelho": "lor_loja_pasi.glb, frasco vermelho da banca",
    "barro": "lor_loja_pasi.glb, cabo alaranjado do cajado da banca",
    "bau_escuro": "lor_bau.glb, painel escuro das costas da tampa",
    "ouro": "lor_bau.glb, ferragem dourada (só os pontos dourados, como paleta)",
}

# ---------------------------------------------------------------------------------------------------------------
# O atlas: regiões em pontos (x0, y0, x1, y1), a origem no canto de cima à esquerda.
# As oito faixas de madeira ocupam a metade de cima: cada tábua modelada usa UMA faixa inteira na largura (as bordas
# da faixa são a quina gasta e a fresta escura) e um trecho qualquer no comprimento.
# ---------------------------------------------------------------------------------------------------------------
FAIXA_H = 64
FAIXAS = ["mad_carroca_1", "mad_carroca_2", "mad_carroca_3", "mad_barril",
          "mad_caixa_armas", "mad_balas", "mad_toldo", "mad_caixote"]
ESCURAS = [0, 1, 2, 3, 7]   # faixas de madeira escura
MEDIAS = [4, 5]             # madeira média, mais quente
CLARA = 6                   # madeira clara, cor de palha
REG = {
    "topo_esc": (0, 512, 128, 640), "topo_med": (128, 512, 256, 640), "ferro": (256, 512, 512, 640),
    "cinta": (512, 512, 1024, 576), "cinta_lisa": (512, 576, 1024, 640),
    "estopa": (0, 640, 256, 768), "pano_azul": (256, 640, 512, 768), "pano_vermelho": (512, 640, 768, 768),
    "linho": (768, 640, 1024, 768),
    "pedra": (0, 768, 256, 896), "barro": (256, 768, 384, 896), "pao": (384, 768, 512, 896),
    "fruta_vermelha": (512, 768, 640, 896), "fruta_verde": (640, 768, 768, 896), "vidro": (768, 768, 896, 896),
    "corda": (896, 768, 1024, 896),
    "chapa": (0, 896, 384, 1024), "latao": (384, 896, 512, 1024), "estanho": (512, 896, 640, 1024),
    "carvao": (640, 896, 768, 1024), "brasa": (768, 896, 896, 1024), "palha": (896, 896, 1024, 1024),
}
for _i in range(8):
    REG["faixa%d" % _i] = (0, _i * FAIXA_H, ATLAS, (_i + 1) * FAIXA_H)
PPM_MADEIRA = 300.0   # pontos por metro ao longo do veio


# ===============================================================================================================
# Etapa "recortes": projeção ortográfica das peças pagas (numpy + Pillow)
# ===============================================================================================================
VISTAS = {  # nome: (direita, cima, para a câmera), em coordenadas do glTF (Y para cima, +Z = sul)
    "sul": ((1, 0, 0), (0, 1, 0), (0, 0, 1)),
    "norte": ((-1, 0, 0), (0, 1, 0), (0, 0, -1)),
    "leste": ((0, 0, -1), (0, 1, 0), (1, 0, 0)),
    "oeste": ((0, 0, 1), (0, 1, 0), (-1, 0, 0)),
    "cima": ((1, 0, 0), (0, 0, -1), (0, 1, 0)),
}


def _abrir_glb(path):
    import io
    import numpy as np
    from PIL import Image
    ct = {5120: np.int8, 5121: np.uint8, 5122: np.int16, 5123: np.uint16, 5125: np.uint32, 5126: np.float32}
    nc = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4, "MAT4": 16}
    raw = open(path, "rb").read()
    jlen = struct.unpack("<I", raw[12:16])[0]
    doc = json.loads(raw[20:20 + jlen])
    blob = raw[28 + jlen:]

    def acc(i):
        a = doc["accessors"][i]
        v = doc["bufferViews"][a["bufferView"]]
        off = v.get("byteOffset", 0) + a.get("byteOffset", 0)
        n = nc[a["type"]]
        dt = np.dtype(ct[a["componentType"]])
        stride = v.get("byteStride", 0)
        if stride and stride != dt.itemsize * n:
            arr = np.array([np.frombuffer(blob, dt, n, off + k * stride) for k in range(a["count"])])
        else:
            arr = np.frombuffer(blob, dt, a["count"] * n, off).reshape(a["count"], n)
        if a.get("normalized"):
            arr = arr.astype(np.float32) / np.iinfo(dt).max
        return arr

    def mat(n):
        if "matrix" in n:
            return np.array(n["matrix"], dtype=np.float64).reshape(4, 4).T
        m = np.eye(4)
        if "scale" in n:
            m = np.diag(list(n["scale"]) + [1.0]) @ m
        if "rotation" in n:
            x, y, z, w = n["rotation"]
            r = np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w), 0],
                          [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w), 0],
                          [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y), 0], [0, 0, 0, 1]])
            m = r @ m
        if "translation" in n:
            t = np.eye(4)
            t[:3, 3] = n["translation"]
            m = t @ m
        return m

    pos, uvs, idx = [], [], []
    base = 0
    material = [None]

    def walk(i, parent):
        nonlocal base
        n = doc["nodes"][i]
        m = parent @ mat(n)
        if "mesh" in n:
            for prim in doc["meshes"][n["mesh"]]["primitives"]:
                p = acc(prim["attributes"]["POSITION"]).astype(np.float64)
                p = p @ m[:3, :3].T + m[:3, 3]
                pos.append(p)
                uvs.append(acc(prim["attributes"]["TEXCOORD_0"]).astype(np.float64))
                idx.append(acc(prim["indices"]).astype(np.int64).reshape(-1, 3) + base)
                base += len(p)
                material[0] = doc["materials"][prim["material"]]
        for c in n.get("children", []):
            walk(c, m)

    for r in doc["scenes"][doc.get("scene", 0)]["nodes"]:
        walk(r, np.eye(4))
    tex = material[0]["pbrMetallicRoughness"]["baseColorTexture"]["index"]
    v = doc["bufferViews"][doc["images"][doc["textures"][tex]["source"]]["bufferView"]]
    s = v.get("byteOffset", 0)
    cor = np.asarray(Image.open(io.BytesIO(blob[s:s + v["byteLength"]])).convert("RGB"), dtype=np.float32)
    return np.vstack(pos), np.vstack(uvs), np.vstack(idx), cor


def _projetar(modelo, vista, ppm, caixa):
    """Cor pintada da peça vista de um lado, só dentro da caixa pedida (pontos da projeção inteira)."""
    import numpy as np
    p, uv, tris, tex = modelo
    R, U, F = [np.array(v, dtype=np.float64) for v in VISTAS[vista]]
    sx, sy, sz = p @ R, p @ U, p @ F
    px = (sx - sx.min()) * ppm + 1
    py = (sy.max() - sy) * ppm + 1
    bx0, by0, bx1, by1 = caixa
    W, H = bx1 - bx0, by1 - by0
    cor = np.zeros((H, W, 3), np.float32)
    fundo = np.full((H, W), -1e9)
    th, tw = tex.shape[:2]
    for a, b, c in tris:
        ax, ay, bx, by, cx, cy = px[a] - bx0, py[a] - by0, px[b] - bx0, py[b] - by0, px[c] - bx0, py[c] - by0
        ix0 = max(int(math.floor(min(ax, bx, cx))), 0)
        ix1 = min(int(math.ceil(max(ax, bx, cx))), W - 1)
        iy0 = max(int(math.floor(min(ay, by, cy))), 0)
        iy1 = min(int(math.ceil(max(ay, by, cy))), H - 1)
        if ix1 < ix0 or iy1 < iy0:
            continue
        den = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy)
        if abs(den) < 1e-9:
            continue
        gx, gy = np.meshgrid(np.arange(ix0, ix1 + 1) + 0.5, np.arange(iy0, iy1 + 1) + 0.5)
        w0 = ((by - cy) * (gx - cx) + (cx - bx) * (gy - cy)) / den
        w1 = ((cy - ay) * (gx - cx) + (ax - cx) * (gy - cy)) / den
        w2 = 1 - w0 - w1
        z = w0 * sz[a] + w1 * sz[b] + w2 * sz[c]
        ok = (w0 >= -1e-4) & (w1 >= -1e-4) & (w2 >= -1e-4) & (z > fundo[iy0:iy1 + 1, ix0:ix1 + 1])
        if not ok.any():
            continue
        w0, w1, w2 = w0[ok], w1[ok], w2[ok]
        tuv = w0[:, None] * uv[a] + w1[:, None] * uv[b] + w2[:, None] * uv[c]
        x = np.clip(tuv[:, 0] % 1.0 * tw - 0.5, 0, tw - 1.001)
        y = np.clip(tuv[:, 1] % 1.0 * th - 0.5, 0, th - 1.001)
        x0 = x.astype(int)
        y0 = y.astype(int)
        fx = (x - x0)[:, None]
        fy = (y - y0)[:, None]
        val = (tex[y0, x0] * (1 - fx) * (1 - fy) + tex[y0, x0 + 1] * fx * (1 - fy)
               + tex[y0 + 1, x0] * (1 - fx) * fy + tex[y0 + 1, x0 + 1] * fx * fy)
        ys, xs = np.nonzero(ok)
        fundo[ys + iy0, xs + ix0] = z[ok]
        cor[ys + iy0, xs + ix0] = val
    return cor


def etapa_recortes():
    import numpy as np
    from PIL import Image
    os.makedirs(PASTA_RECORTES, exist_ok=True)
    abertos = {}
    rng = np.random.default_rng(165)
    for nome, (arquivo, vista, ppm, caixa, filtro) in RECORTES.items():
        if arquivo not in abertos:
            abertos[arquivo] = _abrir_glb(arquivo)
        cor = _projetar(abertos[arquivo], vista, ppm, caixa)
        if filtro:
            c = cor.reshape(-1, 3)
            if filtro == "ouro":
                k = (c[:, 0] > 140) & (c[:, 1] > 110) & (c[:, 2] < 110) & (c[:, 0] > c[:, 2] + 60)
            else:
                k = (c[:, 0] > 130) & (np.abs(c[:, 0] - c[:, 2]) < 40)
            c = c[k]
            cor = c[rng.integers(0, len(c), 64 * 64)].reshape(64, 64, 3)
        vazio = float((cor.sum(axis=2) == 0).mean())
        Image.fromarray(np.clip(cor, 0, 255).astype(np.uint8)).save(os.path.join(PASTA_RECORTES, nome + ".png"))
        print("recorte %-16s %4d x %-4d  cor média %s  vazio %.0f%%  <- %s" % (
            nome, cor.shape[1], cor.shape[0], cor.reshape(-1, 3).mean(0).round(0), vazio * 100, ORIGEM[nome]))


# ===============================================================================================================
# Etapa "atlas": cor, normal e ORM a partir dos recortes (numpy + Pillow)
# ===============================================================================================================
def etapa_atlas(pasta):
    import numpy as np
    from PIL import Image, ImageFilter
    rng = np.random.default_rng(1650)
    cor = np.zeros((ATLAS, ATLAS, 3), np.float32)
    alt = np.zeros((ATLAS, ATLAS), np.float32)        # altura, para o normal (positivo = para fora)
    rug = np.full((ATLAS, ATLAS), 0.85, np.float32)   # rugosidade
    met = np.zeros((ATLAS, ATLAS), np.float32)        # metal
    oc = np.ones((ATLAS, ATLAS), np.float32)          # oclusão
    forca = np.ones((ATLAS, ATLAS), np.float32)       # força do relevo por região

    def recorte(nome, w, h, girar=False, borrar=0.0):
        im = Image.open(os.path.join(PASTA_RECORTES, nome + ".png")).convert("RGB")
        if girar:
            im = im.transpose(Image.ROTATE_90)
        im = im.resize((w, h), Image.BICUBIC)
        if borrar:
            im = im.filter(ImageFilter.GaussianBlur(borrar))
        return np.asarray(im, dtype=np.float32)

    def ruido(w, h, cx, cy, oitavas=3, ladrilho=False):
        """Ruído suave entre -1 e 1; cx, cy = tamanho da mancha em pontos."""
        out = np.zeros((h, w), np.float32)
        amp, tot = 1.0, 0.0
        for o in range(oitavas):
            gw = max(2, int(round(w / cx * (2 ** o))))
            gh = max(2, int(round(h / cy * (2 ** o))))
            g = rng.standard_normal((gh, gw)).astype(np.float32)
            if ladrilho:
                g = np.pad(g, ((2, 2), (2, 2)), mode="wrap")
                big = np.asarray(Image.fromarray(g).resize((w + int(4 * w / gw), h + int(4 * h / gh)), Image.BICUBIC))
                oy, ox = int(2 * h / gh), int(2 * w / gw)
                big = big[oy:oy + h, ox:ox + w]
            else:
                big = np.asarray(Image.fromarray(g).resize((w, h), Image.BICUBIC))
            out += big * amp
            tot += amp
            amp *= 0.5
        out /= tot
        return np.clip(out / (out.std() * 2.5 + 1e-6), -1, 1)

    def por(nome, c, a=None, r=0.85, m=0.0, o=None, f=1.0):
        x0, y0, x1, y1 = REG[nome]
        cor[y0:y1, x0:x1] = c
        if a is not None:
            alt[y0:y1, x0:x1] = a
        rug[y0:y1, x0:x1] = r
        met[y0:y1, x0:x1] = m
        if o is not None:
            oc[y0:y1, x0:x1] = o
        forca[y0:y1, x0:x1] = f

    def tons(nome, w, h, mancha=24.0, ganho=1.0):
        """A paleta de um recorte espalhada em manchas: para regiões pequenas em que só a cor importa."""
        base = recorte(nome, 8, 8).reshape(-1, 3)
        base = base[np.argsort(base.sum(1))]
        n = (ruido(w, h, mancha, mancha, 3, True) * 0.5 + 0.5) * (len(base) - 1)
        return base[np.clip(n.astype(int), 0, len(base) - 1)] * ganho

    # --- madeira: oito faixas ---------------------------------------------------------------------------------
    ganhos = {"mad_carroca_1": 1.16, "mad_carroca_2": 1.24, "mad_carroca_3": 1.34, "mad_barril": 1.12,
              "mad_caixa_armas": 1.20, "mad_balas": 1.14, "mad_toldo": 0.98, "mad_caixote": 1.30}
    girados = {"mad_barril", "mad_caixa_armas", "mad_caixote"}
    for i, nome in enumerate(FAIXAS):
        w, h = ATLAS, FAIXA_H
        base = recorte(nome, w + 80, h, nome in girados, borrar=1.0)[:, 40:40 + w] * ganhos[nome]
        if i != CLARA:
            base = base * np.array([1.02, 0.98, 0.93], np.float32)   # um pouco mais quente, como na imagem aprovada
        # veio: riscos compridos ao longo da faixa, com uma ondulação lenta
        veio = np.zeros((h, w), np.float32)
        for comp, linhas, peso in ((200.0, h // 6, 0.6), (70.0, h // 3, 0.4)):   # veio largo: de longe não vira código de barras
            g = rng.standard_normal((linhas, max(2, int(w / comp)))).astype(np.float32)
            veio += np.asarray(Image.fromarray(g).resize((w, h), Image.BICUBIC)) * peso
        onda = (ruido(w, 1, 220, 1, 2)[0] * 3.0).round().astype(int)
        for x in range(w):
            veio[:, x] = np.roll(veio[:, x], onda[x])
        veio = np.clip(veio / (veio.std() * 2.2), -1, 1)
        mancha = ruido(w, h, 140, 30, 2)
        c = base * (1.0 + 0.12 * veio[..., None] + 0.09 * mancha[..., None])
        a = veio * 0.45
        o = np.ones((h, w), np.float32)
        # rachaduras: riscos escuros e fundos
        for _ in range(int(rng.integers(4, 8))):
            x0 = int(rng.integers(0, w - 80))
            comp = int(rng.integers(50, 300))
            y = float(rng.uniform(8, h - 8))
            incl = float(rng.uniform(-0.02, 0.02))
            for x in range(x0, min(w, x0 + comp)):
                t = (x - x0) / comp
                esp = 1.6 * math.sin(math.pi * t) + 0.3
                yy = y + incl * (x - x0) + onda[x] * 0.3
                for dy in range(-2, 3):
                    yi = int(round(yy)) + dy
                    if 0 <= yi < h:
                        k = max(0.0, 1.0 - abs(yi - yy) / esp)
                        c[yi, x] *= 1.0 - 0.55 * k
                        a[yi, x] -= 1.2 * k
                        o[yi, x] -= 0.4 * k
        # nós: um ou dois por faixa
        for _ in range(int(rng.integers(1, 3))):
            cx, cy = float(rng.uniform(40, w - 40)), float(rng.uniform(16, h - 16))
            rx, ry = float(rng.uniform(9, 16)), float(rng.uniform(5, 8))
            yy, xx = np.mgrid[0:h, 0:w]
            d = np.sqrt(((xx - cx) / rx) ** 2 + ((yy - cy) / ry) ** 2)
            miolo = np.clip(1.0 - d, 0, 1)
            aneis = np.clip(1.0 - np.abs(d - 1.3) / 0.35, 0, 1) * 0.5
            c *= (1.0 - 0.5 * miolo - 0.25 * aneis)[..., None]
            a -= 0.8 * miolo
        # bordas da faixa: fresta escura por fora, quina gasta (mais clara) logo depois, com lascas
        dist = np.minimum(np.arange(h), h - 1 - np.arange(h)).astype(np.float32)[:, None] * np.ones((1, w), np.float32)
        lasca = np.asarray(Image.fromarray(rng.standard_normal((2, w // 9)).astype(np.float32)).resize((w, 2), Image.BICUBIC))
        lasca = np.clip(lasca - 0.9, 0, 1.5) * 3.0
        dist[:h // 2] -= lasca[0][None, :]
        dist[h // 2:] -= lasca[1][None, :]
        gasto = (ruido(w, h, 50, 8, 2) * 0.5 + 0.5)
        fresta = np.clip(1.0 - dist / 2.5, 0, 1)
        quina = np.clip(1.0 - np.abs(dist - 5.0) / 3.5, 0, 1) * gasto
        c *= (1.0 - 0.6 * fresta + 0.30 * quina)[..., None]
        c += quina[..., None] * np.array([14, 11, 8], np.float32)
        a += -1.4 * fresta + 0.25 * quina
        o -= 0.45 * fresta
        por("faixa%d" % i, c, a, r=np.clip(0.86 - 0.10 * quina + 0.05 * veio, 0.6, 0.95), o=np.clip(o, 0.3, 1), f=1.0)

    # --- topos de madeira (o corte da tábua, o tampo do barril) -------------------------------------------------
    for nome, ganho, mult in (("topo_esc", 0.98, 1.0), ("topo_med", 1.22, 1.0)):
        w = h = 128
        base = recorte("topo_barril", w, h, borrar=2.5) * ganho * mult * np.array([0.97, 1.0, 0.93], np.float32)
        yy, xx = np.mgrid[0:h, 0:w]
        raio = np.sqrt((xx - 64 + 30) ** 2 + ((yy - 64 - 44) * 1.3) ** 2) + ruido(w, h, 40, 40, 2) * 9.0
        aneis = np.sin(raio * 0.26)
        c = base * (1.0 + 0.07 * aneis[..., None] + 0.08 * ruido(w, h, 22, 22, 2)[..., None])
        por(nome, c, aneis * 0.3, r=0.9)
    # o tampo do barril e o assento do banquinho são de tábuas: quatro pedaços das faixas, pela metade da largura
    x0, y0, x1, y1 = REG["topo_med"]
    for k, (fi, xo) in enumerate(((3, 96), (0, 420), (7, 660), (1, 830))):
        fy = fi * FAIXA_H
        for mapa in (cor, alt, rug, oc):
            mapa[y0 + k * 32:y0 + k * 32 + 32, x0:x1] = mapa[fy:fy + FAIXA_H:2, xo:xo + 128]

    # --- ferro ------------------------------------------------------------------------------------------------
    def ferro(w, h, nome_base, ganho, rebites=0, borda=False, ferrugem=0.35):
        base = tons(nome_base, w, h, 40.0, ganho)
        marte = ruido(w, h, 14, 14, 2, True)                  # martelado
        grosso = ruido(w, h, 70, 50, 2, True)
        c = base * (1.0 + 0.16 * marte[..., None] + 0.12 * grosso[..., None])
        fer = np.clip(ruido(w, h, 45, 30, 3, True) * 1.6 - 0.25, 0, 1) * ferrugem
        c = c * (1 - fer[..., None]) + (base * 0 + np.array([104, 62, 34], np.float32)) * fer[..., None]
        a = marte * 0.45 + grosso * 0.2
        r = np.clip(0.58 + 0.25 * fer + 0.08 * marte, 0.35, 0.95)
        m = np.clip(0.30 - 0.3 * fer, 0.0, 1.0)
        # riscos claros
        for _ in range(int(w * h / 900)):
            x0, y0 = float(rng.uniform(0, w)), float(rng.uniform(0, h))
            ang = float(rng.uniform(-0.5, 0.5)) + (0 if rng.random() < 0.7 else 1.57)
            comp = int(rng.integers(6, 30))
            for t in range(comp):
                xi, yi = int(x0 + math.cos(ang) * t) % w, int(y0 + math.sin(ang) * t) % h
                c[yi, xi] *= 1.28
                a[yi, xi] -= 0.25
        o = np.ones((h, w), np.float32)
        if borda:
            dist = np.minimum(np.arange(h), h - 1 - np.arange(h)).astype(np.float32)[:, None] * np.ones((1, w), np.float32)
            fresta = np.clip(1.0 - dist / 2.5, 0, 1)
            quina = np.clip(1.0 - np.abs(dist - 5.0) / 3.0, 0, 1)
            c *= (1.0 - 0.55 * fresta + 0.35 * quina)[..., None]
            a += -1.2 * fresta + 0.3 * quina
            o -= 0.4 * fresta
        if rebites:
            passo = w / rebites
            yy, xx = np.mgrid[0:h, 0:w]
            for k in range(rebites):
                cx, cy = (k + 0.5) * passo, h / 2.0
                d = np.sqrt((xx - cx) ** 2 + (yy - cy) ** 2)
                cab = np.clip(1.0 - d / 9.0, 0, 1)
                domo = np.sqrt(np.clip(1.0 - (d / 9.0) ** 2, 0, 1))
                sombra = np.clip(1.0 - np.abs(d - 10.5) / 2.5, 0, 1)
                luz = np.clip(1.0 - np.sqrt((xx - cx + 2.5) ** 2 + (yy - cy + 2.5) ** 2) / 5.0, 0, 1)
                c *= (1.0 - 0.45 * sombra + 0.15 * (cab > 0))[..., None]
                c += (luz * 55.0)[..., None]
                a = np.where(cab > 0, np.maximum(a, 0) + domo * 2.2, a - sombra * 0.5)
                o -= 0.35 * sombra
        return c, a, r, m, np.clip(o, 0.3, 1)

    c, a, r, m, o = ferro(256, 128, "ferro_grade", 1.05)
    por("ferro", c, a, r, m, o, f=0.9)
    c, a, r, m, o = ferro(512, 64, "aro_barril", 1.25, rebites=8, borda=True)
    por("cinta", c, a, r, m, o, f=1.0)
    c, a, r, m, o = ferro(512, 64, "aro_barril", 1.25, borda=True)
    por("cinta_lisa", c, a, r, m, o, f=1.0)
    c, a, r, m, o = ferro(384, 128, "ferro_grade", 1.12, ferrugem=0.5)
    por("chapa", c, a, r, m, o, f=1.0)

    # --- panos ------------------------------------------------------------------------------------------------
    def pano(w, h, nome_base, ganho, passo, forca_trama, mancha=0.10):
        base = tons(nome_base, w, h, 60.0, ganho)
        yy, xx = np.mgrid[0:h, 0:w]
        trama = (np.sin(xx * 2 * math.pi / passo) * np.sin(yy * 2 * math.pi / passo)
                 + 0.5 * np.sin((xx + yy) * 2 * math.pi / (passo * 2)))
        fio = ruido(w, h, passo * 6, 2.5, 2, True) * 0.6 + ruido(w, h, 2.5, passo * 6, 2, True) * 0.6
        c = base * (1.0 + forca_trama * 0.5 * trama[..., None] + forca_trama * 0.5 * fio[..., None]
                    + mancha * ruido(w, h, 50, 50, 2, True)[..., None])
        return c, (trama * 0.5 + fio * 0.5) * forca_trama * 3.0

    c, a = pano(256, 128, "estopa", 1.30, 4.0, 0.11)
    c = c * 0.62 + c.mean(axis=2, keepdims=True) * 0.38   # estopa parda, não amarela
    por("estopa", c * np.array([1.02, 0.98, 0.92], np.float32), a, r=0.95, f=0.9)
    c, a = pano(256, 128, "pano_azul", 0.72, 3.2, 0.10)
    por("pano_azul", c * np.array([0.78, 0.82, 1.0], np.float32), a, r=0.9, f=0.5)
    c, a = pano(256, 128, "pano_vermelho", 0.95, 3.2, 0.10)
    por("pano_vermelho", c * np.array([1.08, 0.62, 0.60], np.float32), a, r=0.9, f=0.5)
    c, a = pano(256, 128, "estopa", 2.0, 3.6, 0.12)
    cinza = c.mean(axis=2, keepdims=True)
    medio = c.mean(axis=(0, 1), keepdims=True)
    c = medio + (c - medio) * 0.45
    por("linho", (c * 0.45 + cinza.mean() * 0.55 + 12) * np.array([1.0, 0.97, 0.9], np.float32), a, r=0.92, f=0.5)

    # --- pedra da moldura ---------------------------------------------------------------------------------------
    w, h = 256, 128
    base = recorte("pedra", w, h, borrar=0.6) * 1.12
    base = base * 0.5 + base.mean(axis=2, keepdims=True) * 0.5   # pedra cinza, sem o esverdeado do recorte
    gr = ruido(w, h, 9, 9, 3, True)
    por("pedra", base * (1.0 + 0.14 * gr[..., None]), gr * 0.7 + ruido(w, h, 50, 40, 2, True) * 0.6, r=0.92, f=1.0)

    # --- miúdos: barro, pão, frutas, vidro, corda, latão, estanho, carvão, brasa, palha -------------------------
    def liso(nome, origem, ganho, mancha, matiz=None, relevo=0.3, r=0.8, m=0.0, grao=6.0):
        x0, y0, x1, y1 = REG[nome]
        w, h = x1 - x0, y1 - y0
        c = tons(origem, w, h, mancha, ganho)
        if matiz is not None:
            c = c * np.array(matiz, np.float32)
        g = ruido(w, h, grao, grao, 2, True)
        c = c * (1.0 + 0.10 * g[..., None])
        por(nome, c, g * relevo, r=r, m=m, f=0.7)

    liso("barro", "barro", 1.0, 40.0, (1.12, 0.74, 0.62), relevo=0.35, r=0.78)
    liso("pao", "mad_toldo", 1.45, 30.0, (1.22, 0.92, 0.62), relevo=0.5, r=0.9, grao=5.0)
    liso("fruta_vermelha", "vermelho", 0.92, 40.0, (1.0, 0.78, 0.72), relevo=0.15, r=0.45)
    liso("fruta_verde", "verde", 1.9, 40.0, (1.05, 1.12, 0.62), relevo=0.15, r=0.5)
    liso("vidro", "verde", 0.62, 50.0, (0.75, 1.0, 0.8), relevo=0.1, r=0.22)
    liso("latao", "ouro", 0.82, 26.0, None, relevo=0.4, r=0.42, m=0.55, grao=9.0)
    liso("estanho", "estanho", 0.78, 30.0, None, relevo=0.4, r=0.45, m=0.35, grao=9.0)
    # carvão: pedras escuras; brasa: as brasas da forja
    w = h = 128
    cel = ruido(w, h, 16, 16, 2, True)
    base = tons("bau_escuro", w, h, 30.0, 0.62)
    por("carvao", base * (1.0 + 0.5 * cel[..., None]), cel * 1.4, r=0.95, f=1.0)
    base = recorte("brasa", w, h, borrar=0.5)
    quente = np.clip((base[..., 0] - base[..., 2]) / 60.0, 0, 1)[..., None]
    por("brasa", base * (0.55 + 1.25 * quente) * np.array([1.25, 0.8, 0.55], np.float32), cel * 1.0, r=0.9, f=0.8)
    # corda: fios torcidos, na diagonal
    yy, xx = np.mgrid[0:h, 0:w]
    tor = np.sin((xx + yy) * 2 * math.pi / 8.0)
    base = tons("estopa", w, h, 40.0, 1.15)
    base = base * 0.55 + base.mean(axis=2, keepdims=True) * 0.45
    por("corda", base * (1.0 + 0.16 * tor[..., None]), tor * 1.0, r=0.95, f=1.0)
    # palha trançada do cesto: tiras deitadas passando por cima e por baixo de varas em pé
    passo = 128.0 / 14.0                                    # catorze tiras na altura do cesto
    tira = np.sin(yy * 2 * math.pi / passo - math.pi / 2)   # -1 na fresta entre duas tiras
    vara = np.sin(xx * 2 * math.pi / 16.0 + np.floor(yy / passo) * math.pi)
    tr = np.clip(tira * 0.75 + vara * 0.45, -1, 1)
    base = tons("mad_toldo", w, h, 40.0, 1.12)
    por("palha", base * (1.0 + 0.22 * tr[..., None]) * (0.92 + 0.08 * ruido(w, h, 30, 6, 2, True)[..., None]),
        tr * 1.1, r=0.9, f=1.0)

    # --- normal a partir da altura (verde para cima; saliência = claro na altura) ------------------------------
    cor = np.clip(cor, 0, 255)
    nx = np.zeros_like(alt)
    ny = np.zeros_like(alt)
    regioes = dict(REG)
    for nome, (x0, y0, x1, y1) in regioes.items():   # a derivada não atravessa a fronteira entre regiões
        a = alt[y0:y1, x0:x1]
        gx = np.zeros_like(a)
        gy = np.zeros_like(a)
        gx[:, 1:-1] = (a[:, 2:] - a[:, :-2]) * 0.5
        gy[1:-1, :] = (a[2:, :] - a[:-2, :]) * 0.5   # y da imagem cresce para baixo
        nx[y0:y1, x0:x1] = -gx * forca[y0:y1, x0:x1]
        ny[y0:y1, x0:x1] = gy * forca[y0:y1, x0:x1]   # para cima na imagem = +verde
    escala = 2.4
    nz = np.ones_like(alt)
    comp = np.sqrt((nx * escala) ** 2 + (ny * escala) ** 2 + 1.0)
    normal = np.stack([nx * escala / comp, ny * escala / comp, nz / comp], axis=2)
    os.makedirs(pasta, exist_ok=True)
    Image.fromarray(cor.astype(np.uint8)).save(os.path.join(pasta, "cor.png"))
    Image.fromarray(np.clip((normal * 0.5 + 0.5) * 255.0, 0, 255).astype(np.uint8)).save(os.path.join(pasta, "normal.png"))
    orm = np.stack([np.clip(oc, 0, 1), np.clip(rug, 0, 1), np.clip(met, 0, 1)], axis=2)
    Image.fromarray((orm * 255.0).astype(np.uint8)).save(os.path.join(pasta, "orm.png"))
    print("atlas: cor.png, normal.png e orm.png em %s (%d x %d)" % (pasta, ATLAS, ATLAS))


# ===============================================================================================================
# Etapa "malha": os móveis, modelados no Blender (bpy + mathutils). Eixos do Blender: X = leste, Y = norte, Z = cima;
# a frente do móvel olha para -Y (vira +Z no Godot). Os de parede têm a parede no plano Y = 0 e saem para -Y.
# ===============================================================================================================
try:
    import bpy
    from mathutils import Matrix, Vector
    from mathutils.geometry import tessellate_polygon
except ImportError:   # fora do Blender só rodam as etapas de imagem
    bpy = None

PI = math.pi


def _dobra(t):
    """Vai e volta dentro de [0, 1]: a pintura nunca sai da região, e nunca estica."""
    t = t % 2.0
    return t if t <= 1.0 else 2.0 - t


def _ponto(px, py):
    return (px / ATLAS, 1.0 - py / ATLAS)


def _normal_face(pts):
    n = Vector((0.0, 0.0, 0.0))
    for i in range(len(pts)):
        a, b = pts[i], pts[(i + 1) % len(pts)]
        n.x += (a.y - b.y) * (a.z + b.z)
        n.y += (a.z - b.z) * (a.x + b.x)
        n.z += (a.x - b.x) * (a.y + b.y)
    return n


def _eixo_para(direcao, origem=(0, 0, 0)):
    """Matriz que leva o eixo Z local para a direção dada, com a origem no ponto dado."""
    d = Vector(direcao).normalized()
    return Matrix.Translation(Vector(origem)) @ Vector((0, 0, 1)).rotation_difference(d).to_matrix().to_4x4()


class Movel:
    def __init__(self, nome):
        self.nome = nome
        self.v, self.f, self.uv, self.s = [], [], [], []
        self.rnd = random.Random("lorencia-" + nome)
        self.pilha = [Matrix.Identity(4)]
        self.info = {}

    def em(self, matriz):
        movel = self

        class _Ctx:
            def __enter__(self_inner):
                movel.pilha.append(movel.pilha[-1] @ matriz)

            def __exit__(self_inner, *a):
                movel.pilha.pop()
        return _Ctx()

    def junta(self, verts, faces, uvs, suave):
        M = self.pilha[-1]
        vira = M.to_3x3().determinant() < 0
        base = len(self.v)
        for p in verts:
            self.v.append(M @ Vector(p))
        for k, fc in enumerate(faces):
            if len(set(fc)) < 3:
                continue
            idx = [base + i for i in fc]
            uvl = list(uvs[k])
            if vira:
                idx.reverse()
                uvl.reverse()
            liso = suave if isinstance(suave, bool) else suave[k]
            if len(idx) <= 4:
                self.f.append(idx)
                self.uv.append(uvl)
                self.s.append(liso)
                continue
            # Face de mais de quatro lados vira triângulos aqui: com ela o Blender não calcula as tangentes.
            pts = [self.v[i] for i in idx]
            nrm = _normal_face(pts)
            for tri in tessellate_polygon([pts]):
                tri = list(tri)
                if _normal_face([pts[q] for q in tri]).dot(nrm) < 0:
                    tri.reverse()
                self.f.append([idx[q] for q in tri])
                self.uv.append([uvl[q] for q in tri])
                self.s.append(liso)

    def escura(self):
        return "faixa%d" % self.rnd.choice(ESCURAS)

    def media(self):
        return "faixa%d" % self.rnd.choice(MEDIAS)

    def mista(self, peso_media=0.3):
        return self.media() if self.rnd.random() < peso_media else self.escura()


def barra(m, p0, p1, larg, esp, cima=(0, 0, 1), tira=None, ppm=PPM_MADEIRA, ch=0.012, pontas=True, topo="topo_esc",
          jit=0.0, tampas=(True, True), plano0=None, plano1=None, bico=0.0, espelho=False):
    """Tábua, viga, cinta ou bloco: de p0 a p1, com a largura atravessada e a espessura no sentido de `cima`.
    A largura cobre a tira inteira do atlas (quina gasta e fresta nas bordas); o comprimento anda pela tira.
    plano0/plano1: normal de um plano que corta a ponta (pé de perna aberta que assenta no chão).
    bico: comprimento de uma ponta em cunha em p1. espelho: a pintura das duas pontas é igual (módulo que repete)."""
    tira = tira or m.escura()
    p0, p1 = Vector(p0), Vector(p1)
    eixo = p1 - p0
    L = eixo.length
    eixo.normalize()
    t = Vector(cima)
    t = t - eixo * t.dot(eixo)
    if t.length < 1e-5:
        t = Vector((0, 1, 0)) - eixo * eixo.y
    t.normalize()
    w = t.cross(eixo)
    x0, y0, x1, y1 = REG[tira]
    tw, th = (x1 - x0) - 4.0, (y1 - y0) - 2.0
    rnd = m.rnd

    def secao(W, T, c):
        if c <= 0:
            return [(-W / 2, T / 2), (W / 2, T / 2), (W / 2, -T / 2), (-W / 2, -T / 2)]
        return [(-W / 2 + c, T / 2), (W / 2 - c, T / 2), (W / 2, T / 2 - c), (W / 2, -T / 2 + c),
                (W / 2 - c, -T / 2), (-W / 2 + c, -T / 2), (-W / 2, -T / 2 + c), (-W / 2, T / 2 - c)]

    if ch > 0:
        sfaces = [(0.0, 1.0), (0.05, 0.13), (0.0, 1.0), (0.05, 0.13), (1.0, 0.0), (0.05, 0.13), (1.0, 0.0), (0.05, 0.13)]
    else:
        sfaces = [(0.0, 1.0), (0.0, 1.0), (1.0, 0.0), (1.0, 0.0)]
    ns = len(sfaces)
    aneis = []   # (posição no eixo, largura, espessura, chanfro, plano de corte)
    if pontas and ch > 0:
        aneis.append((0.0, larg - 2 * ch, esp - 2 * ch, ch * 0.5, plano0))
        aneis.append((ch, larg, esp, ch, plano0))
    else:
        aneis.append((0.0, larg, esp, ch, plano0))
    if bico > 0:
        aneis.append((L - bico, larg, esp, ch, None))
        aneis.append((L, larg * 0.12 + 2.2 * ch, esp * 0.8, ch, None))
    elif pontas and ch > 0:
        aneis.append((L - ch, larg, esp, ch, plano1))
        aneis.append((L, larg - 2 * ch, esp - 2 * ch, ch * 0.5, plano1))
    else:
        aneis.append((L, larg, esp, ch, plano1))

    verts = []
    for (a, W, T, c, plano) in aneis:
        centro = p0 + eixo * a
        for (sw, st) in secao(W, T, c):
            if jit:
                sw += rnd.uniform(-jit, jit)
                st += rnd.uniform(-jit, jit)
            p = centro + w * sw + t * st
            if plano is not None:   # desliza o ponto ao longo do eixo até o plano de corte
                n = Vector(plano)
                den = eixo.dot(n)
                if abs(den) > 1e-6:
                    p = p + eixo * ((centro - p).dot(n) / den)
            verts.append(p)
    uoff = [rnd.uniform(0, 2 * tw) for _ in range(ns)]
    faces, uvs = [], []

    def u_de(j, a):
        if espelho:
            a = L / 2 - abs(a - L / 2)
        return x0 + 2.0 + tw * _dobra((uoff[j] + a * ppm) / tw)

    for k in range(len(aneis) - 1):
        a0, a1 = aneis[k][0], aneis[k + 1][0]
        for j in range(ns):
            j2 = (j + 1) % ns
            idx = [k * ns + j, k * ns + j2, (k + 1) * ns + j2, (k + 1) * ns + j]
            sa, sb = sfaces[j]
            uv = [_ponto(u_de(j, a0), y0 + 1.0 + th * sa), _ponto(u_de(j, a0), y0 + 1.0 + th * sb),
                  _ponto(u_de(j, a1), y0 + 1.0 + th * sb), _ponto(u_de(j, a1), y0 + 1.0 + th * sa)]
            pts = [verts[i] for i in idx]
            centro = sum(pts, Vector()) / 4.0
            no_eixo = p0 + eixo * (centro - p0).dot(eixo)
            if _normal_face(pts).dot(centro - no_eixo) < 0:
                idx.reverse()
                uv.reverse()
            faces.append(idx)
            uvs.append(uv)
    tx0, ty0, tx1, ty1 = REG[topo]
    tcx, tcy = (tx0 + tx1) / 2.0, (ty0 + ty1) / 2.0
    esc = min(420.0, (min(tx1 - tx0, ty1 - ty0) / 2.0 - 4.0) / max(larg / 2.0, esp / 2.0, 1e-4))
    giro = rnd.choice((0, 1, 2, 3))
    for lado, k in ((0, 0), (1, len(aneis) - 1)):
        if not tampas[lado]:
            continue
        idx = [k * ns + j for j in range(ns)]
        uv = []
        for (sw, st) in secao(aneis[k][1], aneis[k][2], aneis[k][3]):
            for _ in range(giro):
                sw, st = -st, sw
            uv.append(_ponto(tcx + sw * esc, tcy - st * esc))
        pts = [verts[i] for i in idx]
        if _normal_face(pts).dot(eixo if lado else -eixo) < 0:
            idx.reverse()
            uv.reverse()
        faces.append(idx)
        uvs.append(uv)
    m.junta(verts, faces, uvs, False)


def torno(m, perfil, n, reg, vs=None, suave=True, deform=None, ang0=0.0, voltas=1):
    """Peça torneada em volta do eixo Z local. perfil: (raio, z) ou (raio, z, True) para quina viva.
    O lado de fora fica à direita de quem percorre o perfil (de baixo para cima por fora; de cima para baixo por dentro).
    A pintura dá a volta indo e voltando (sem emenda)."""
    x0, y0, x1, y1 = REG[reg]
    rw, rh = (x1 - x0) - 6.0, (y1 - y0) - 6.0
    P = [(p[0], p[1], len(p) > 2 and bool(p[2])) for p in perfil]
    comp = [0.0]
    for i in range(1, len(P)):
        comp.append(comp[-1] + math.hypot(P[i][0] - P[i - 1][0], P[i][1] - P[i - 1][1]))
    total = max(comp[-1], 1e-6)
    if vs is None:
        vs = [c / total for c in comp]
    verts, aneis = [], []   # aneis[i] = (anel que fecha o trecho anterior, anel que abre o seguinte)

    def novo(r, z):
        if r <= 1e-6:
            verts.append(Vector((0, 0, z)))
            return [len(verts) - 1] * n
        ids = []
        for j in range(n):
            a = ang0 + 2 * PI * j / n
            verts.append(Vector((r * math.cos(a), r * math.sin(a), z)))
            ids.append(len(verts) - 1)
        return ids

    for i, (r, z, quina) in enumerate(P):
        a = novo(r, z)
        b = novo(r, z) if (quina and 0 < i < len(P) - 1 and r > 1e-6) else a
        aneis.append((a, b))
    if deform:
        for i in range(len(verts)):
            verts[i] = Vector(deform(verts[i]))
    faces, uvs = [], []
    for i in range(len(P) - 1):
        r0, r1 = aneis[i][1], aneis[i + 1][0]
        pa, pb = y1 - 3.0 - rh * vs[i], y1 - 3.0 - rh * vs[i + 1]
        for j in range(n):
            j2 = (j + 1) % n
            ua = x0 + 3.0 + rw * _dobra(2.0 * voltas * j / n)
            ub = x0 + 3.0 + rw * _dobra(2.0 * voltas * (j + 1) / n)
            idx = [r0[j], r0[j2], r1[j2], r1[j]]
            uv = [_ponto(ua, pa), _ponto(ub, pa), _ponto(ub, pb), _ponto(ua, pb)]
            if idx[0] == idx[1]:
                idx, uv = idx[1:], uv[1:]
            elif idx[2] == idx[3]:
                idx, uv = idx[:3], uv[:3]
            faces.append(idx)
            uvs.append(uv)
    m.junta(verts, faces, uvs, suave)


def aduelas(m, perfil, n, faixas=None, ppm=PPM_MADEIRA, ang0=0.0):
    """Aduelas de barril, caneca ou balde: n tábuas em volta do eixo Z local, cada uma com a sua faixa de madeira."""
    verts, faces, uvs = [], [], []
    comp = [0.0]
    for i in range(1, len(perfil)):
        comp.append(comp[-1] + math.hypot(perfil[i][0] - perfil[i - 1][0], perfil[i][1] - perfil[i - 1][1]))
    for j in range(n):
        tira = (faixas[j % len(faixas)] if faixas else m.escura())
        x0, y0, x1, y1 = REG[tira]
        tw, th = (x1 - x0) - 4.0, (y1 - y0) - 2.0
        off = m.rnd.uniform(0, 2 * tw)
        a0, a1 = ang0 + 2 * PI * j / n, ang0 + 2 * PI * (j + 1) / n
        base = len(verts)
        for (r, z) in perfil:
            verts.append(Vector((r * math.cos(a0), r * math.sin(a0), z)))
            verts.append(Vector((r * math.cos(a1), r * math.sin(a1), z)))
        for i in range(len(perfil) - 1):
            u0 = x0 + 2.0 + tw * _dobra((off + comp[i] * ppm) / tw)
            u1 = x0 + 2.0 + tw * _dobra((off + comp[i + 1] * ppm) / tw)
            faces.append([base + 2 * i, base + 2 * i + 1, base + 2 * i + 3, base + 2 * i + 2])
            uvs.append([_ponto(u0, y0 + 1.0), _ponto(u0, y0 + 1.0 + th), _ponto(u1, y0 + 1.0 + th), _ponto(u1, y0 + 1.0)])
    m.junta(verts, faces, uvs, True)


def disco(m, r, z, reg, n, para_cima=True, ang0=0.0):
    """Tampo redondo, com a pintura chapada (não em volta)."""
    x0, y0, x1, y1 = REG[reg]
    cx, cy = (x0 + x1) / 2.0, (y0 + y1) / 2.0
    esc = (min(x1 - x0, y1 - y0) / 2.0 - 4.0) / r
    verts, uv = [], []
    for j in range(n):
        a = ang0 + 2 * PI * j / n
        verts.append(Vector((r * math.cos(a), r * math.sin(a), z)))
        uv.append(_ponto(cx + r * math.cos(a) * esc, cy - r * math.sin(a) * esc))
    idx = list(range(n))
    if not para_cima:
        idx.reverse()
        uv.reverse()
    m.junta(verts, [idx], [uv], False)


def tubo(m, pts, raio, n, reg, ppm=400.0, fechado=False, tampas=True, suave=True, cima=(0, 0, 1)):
    """Tubo ao longo de uma linha de pontos (corda, vergalhão, alça). raio pode ser uma lista, um por ponto."""
    x0, y0, x1, y1 = REG[reg]
    rw, rh = (x1 - x0) - 6.0, (y1 - y0) - 6.0
    pts = [Vector(p) for p in pts]
    k = len(pts)
    raios = raio if isinstance(raio, (list, tuple)) else [raio] * k
    ref = Vector(cima)
    verts, comp = [], [0.0]
    for i in range(k):
        if fechado:
            tg = pts[(i + 1) % k] - pts[i - 1]
        else:
            tg = pts[min(i + 1, k - 1)] - pts[max(i - 1, 0)]
        tg.normalize()
        a = ref - tg * ref.dot(tg)
        if a.length < 1e-4:
            a = Vector((1, 0, 0)) - tg * tg.x
        a.normalize()
        b = tg.cross(a)
        ref = a
        for j in range(n):
            ang = 2 * PI * j / n + PI / n
            verts.append(pts[i] + (a * math.cos(ang) + b * math.sin(ang)) * raios[i])
        if i:
            comp.append(comp[-1] + (pts[i] - pts[i - 1]).length)
    if fechado:
        comp.append(comp[-1] + (pts[0] - pts[-1]).length)
    faces, uvs = [], []
    trechos = k if fechado else k - 1
    for i in range(trechos):
        i2 = (i + 1) % k
        u0 = x0 + 3.0 + rw * _dobra(comp[i] * ppm / rw)
        u1 = x0 + 3.0 + rw * _dobra(comp[i + 1] * ppm / rw)
        for j in range(n):
            j2 = (j + 1) % n
            v0 = y0 + 3.0 + rh * _dobra(2.0 * j / n)
            v1 = y0 + 3.0 + rh * _dobra(2.0 * (j + 1) / n)
            idx = [i * n + j, i * n + j2, i2 * n + j2, i2 * n + j]
            uv = [_ponto(u0, v0), _ponto(u0, v1), _ponto(u1, v1), _ponto(u1, v0)]
            p = [verts[q] for q in idx]
            centro = sum(p, Vector()) / 4.0
            if _normal_face(p).dot(centro - (pts[i] + pts[i2]) / 2.0) < 0:
                idx.reverse()
                uv.reverse()
            faces.append(idx)
            uvs.append(uv)
    suaves = [suave] * len(faces)
    if tampas and not fechado:
        for lado, i in ((0, 0), (1, k - 1)):
            idx = [i * n + j for j in range(n)]
            uv = [_ponto(x0 + 3.0 + rw * (0.5 + 0.4 * math.cos(2 * PI * j / n)), y0 + 3.0 + rh * (0.5 + 0.4 * math.sin(2 * PI * j / n)))
                  for j in range(n)]
            fora = (pts[0] - pts[1]) if lado == 0 else (pts[-1] - pts[-2])
            if _normal_face([verts[q] for q in idx]).dot(fora) < 0:
                idx.reverse()
                uv.reverse()
            faces.append(idx)
            uvs.append(uv)
            suaves.append(False)
    m.junta(verts, faces, uvs, suaves)


def placa(m, contorno, esp, reg, ppm=300.0):
    """Chapa recortada: o contorno (anti-horário) no plano XY local, a frente em +Z local, com `esp` de altura."""
    x0, y0, x1, y1 = REG[reg]
    cx, cy = (x0 + x1) / 2.0, (y0 + y1) / 2.0
    rw, rh = (x1 - x0) / 2.0 - 4.0, (y1 - y0) / 2.0 - 4.0
    n = len(contorno)
    mx = max(max(abs(p[0]) for p in contorno), 1e-4)
    my = max(max(abs(p[1]) for p in contorno), 1e-4)
    esc = min(ppm, rw / mx, rh / my)
    verts = [Vector((p[0], p[1], esp)) for p in contorno] + [Vector((p[0], p[1], 0.0)) for p in contorno]
    frente = [_ponto(cx + p[0] * esc, cy - p[1] * esc) for p in contorno]
    borda = [_ponto(cx + p[0] * esc * 0.94, cy - p[1] * esc * 0.94) for p in contorno]
    faces, uvs = [list(range(n))], [frente]
    for j in range(n):
        j2 = (j + 1) % n
        faces.append([n + j, n + j2, j2, j])
        uvs.append([borda[j], borda[j2], frente[j2], frente[j]])
    m.junta(verts, faces, uvs, False)


def pano(m, func, ns, nt, reg, dupla=True, deitado=False, vira=False):
    """Pano: func(s, t) -> ponto, com s e t de 0 a 1. A pintura cobre a região inteira."""
    x0, y0, x1, y1 = REG[reg]
    rw, rh = (x1 - x0) - 8.0, (y1 - y0) - 8.0
    verts, uv = [], []
    for it in range(nt + 1):
        for i_s in range(ns + 1):
            s, t = i_s / ns, it / nt
            verts.append(Vector(func(s, t)))
            uv.append(_ponto(x0 + 4.0 + rw * (t if deitado else s), y0 + 4.0 + rh * (s if deitado else t)))
    faces, uvs = [], []
    for it in range(nt):
        for i_s in range(ns):
            a = it * (ns + 1) + i_s
            idx = [a, a + 1, a + ns + 2, a + ns + 1]
            if vira:
                idx.reverse()
            faces.append(idx)
            uvs.append([uv[q] for q in idx])
    m.junta(verts, faces, uvs, True)
    if dupla:
        m.junta(verts, [list(reversed(f)) for f in faces], [list(reversed(u)) for u in uvs], True)


def rebite(m, p, direcao, r=0.018, h=None, reg="estanho"):
    """Cabeça de rebite (calota de 12 triângulos) ou de prego (r até 0,016: cone baixo de 5), sombreada lisa."""
    h = r * 0.55 if h is None else h
    with m.em(_eixo_para(direcao, p)):
        if r <= 0.016:
            torno(m, [(r, 0.0), (0.0, h)], 5, reg, ang0=m.rnd.uniform(0, 1))
        else:
            torno(m, [(r, 0.0), (r * 0.6, h * 0.8), (0.0, h)], 4, reg, ang0=m.rnd.uniform(0, 1))


def bola(m, centro, r, reg, n=6, achata=1.0, torto=0.0):
    rnd = m.rnd
    fx, fy = 1.0 + rnd.uniform(-torto, torto), 1.0 + rnd.uniform(-torto, torto)
    with m.em(Matrix.Translation(Vector(centro)) @ Matrix.Rotation(rnd.uniform(0, PI), 4, "Z")):
        torno(m, [(0, -r * achata), (r * 0.78, -r * 0.55 * achata), (r, 0.0), (r * 0.78, r * 0.55 * achata), (0, r * achata)],
              n, reg, deform=lambda v: (v.x * fx, v.y * fy, v.z))


def aro(m, r0, z0, r1, z1, n, reg="cinta_lisa", folga=0.007, ang0=0.0, voltas=2):
    """Aro de ferro em volta de aduelas: segue a inclinação entre (r0, z0) e (r1, z1)."""
    torno(m, [(r0, z0), (r0 + folga, z0, True), (r1 + folga, z1, True), (r1, z1)], n, reg,
          vs=[0.0, 0.12, 0.88, 1.0], ang0=ang0, voltas=voltas)


def _argola(m, centro, raio, eixo="y", reg="ferro", grosso=0.013, n=8, oval=1.0):
    """Argola: eixo = "y" (de frente) ou "x" (de lado)."""
    cx, cy, cz = centro
    if eixo == "y":
        pts = [(cx + raio * oval * math.cos(2 * PI * i / n), cy, cz + raio * math.sin(2 * PI * i / n)) for i in range(n)]
        tubo(m, pts, grosso, 4, reg, fechado=True, cima=(0, 1, 0))
    else:
        pts = [(cx, cy + raio * oval * math.cos(2 * PI * i / n), cz + raio * math.sin(2 * PI * i / n)) for i in range(n)]
        tubo(m, pts, grosso, 4, reg, fechado=True, cima=(1, 0, 0))


OITAVADO = lambda a, b, c=0.015: [(-a, -b + c), (-a + c, -b), (a - c, -b), (a, -b + c), (a, b - c), (a - c, b), (-a + c, b), (-a, b - c)]
FECHADURA = [(-0.008, -0.03), (0.008, -0.03), (0.01, -0.003), (0.018, 0.008), (0.012, 0.022), (0.0, 0.027),
             (-0.012, 0.022), (-0.018, 0.008), (-0.01, -0.003)]
DE_FRENTE = None   # preenchido em etapa_malha: leva o plano XY local para a face que olha para -Y


# ---------------------------------------------------------------------------------------------------------------
# Os móveis
# ---------------------------------------------------------------------------------------------------------------
CHAO = (0, 0, 1)
FERRO = dict(tira="cinta_lisa", ppm=380.0, topo="ferro")


def faz_mesa(m):
    alt, esp = 0.80, 0.06
    n, lb, folga = 5, 0.188, 0.012
    x_ini = -((n * lb + (n - 1) * folga) / 2.0) + lb / 2.0
    for i in range(n):
        x = x_ini + i * (lb + folga)
        d0, d1 = m.rnd.uniform(0.0, 0.035), m.rnd.uniform(0.0, 0.035)
        barra(m, (x, -1.375 + d0, alt - esp / 2), (x, 1.375 - d1, alt - esp / 2), lb, esp, tira=m.mista(0.4), jit=0.002)
        for y in (-0.95, 0.95):   # cabeças de prego sobre as travessas
            rebite(m, (x + m.rnd.uniform(-0.05, 0.05), y + m.rnd.uniform(-0.01, 0.01), alt), (0, 0, 1), 0.015)
    for y in (-0.95, 0.95):
        barra(m, (-0.46, y, alt - esp - 0.03), (0.46, y, alt - esp - 0.03), 0.11, 0.06)   # travessa de cima
        for sx in (-1, 1):   # pernas abertas
            barra(m, (sx * 0.41, y, 0.0), (sx * 0.29, y, alt - esp - 0.05), 0.10, 0.09, cima=(0, 1, 0),
                  plano0=CHAO, plano1=CHAO, pontas=False, tampas=(False, False))
        barra(m, (-0.40, y, 0.24), (0.40, y, 0.24), 0.08, 0.07)   # travessa de baixo
    barra(m, (0, -1.13, 0.31), (0, 1.13, 0.31), 0.07, 0.12, tira=m.media())   # longarina
    for y in (-1.045, 1.045):   # cunhas atravessadas na longarina
        barra(m, (0, y, 0.215), (0, y + 0.012, 0.43), 0.035, 0.03, cima=(0, 1, 0), ch=0.006, tira=m.media())
    m.info = {"frente": "+Z (a mesa é comprida no eixo Z)", "tampo": alt,
              "encaixe": "tampo a 0,80 m, livre de 0,98 x 2,70 m; um banco de cada lado, girado 90 graus, com o centro a 0,80 m do centro da mesa"}


def faz_banco(m):
    alt, esp = 0.50, 0.055
    for y in (-0.112, 0.112):
        d0, d1 = m.rnd.uniform(0.0, 0.03), m.rnd.uniform(0.0, 0.03)
        barra(m, (-0.925 + d0, y, alt - esp / 2), (0.925 - d1, y, alt - esp / 2), 0.214, esp, tira=m.mista(0.3), jit=0.002)
    for x in (-0.70, 0.70):
        for sy in (-1, 1):
            barra(m, (x, sy * 0.203, 0.0), (x, sy * 0.125, alt - esp + 0.005), 0.09, 0.085, cima=(1, 0, 0),
                  plano0=CHAO, plano1=CHAO, pontas=False, tampas=(False, False))
            rebite(m, (x, sy * 0.112, alt), (0, 0, 1), 0.014)
        barra(m, (x, -0.19, 0.20), (x, 0.19, 0.20), 0.07, 0.07)
    barra(m, (-0.78, 0, 0.215), (0.78, 0, 0.215), 0.06, 0.10, tira=m.media())
    m.info = {"frente": "+Z (comprido no eixo X; encosta em muro pelo lado norte)", "tampo": alt, "encaixe": "assento a 0,50 m"}


def _caneca(m, emblema=False, alca=True):
    faixas = [m.media(), m.escura(), m.media(), m.media(), m.escura(), m.media(), m.media(), m.escura()]
    if emblema:   # na placa da taverna: madeira clara e aros de latão, para ler de longe contra a tábua escura
        faixas = ["faixa%d" % CLARA]
    aduelas(m, [(0.066, 0.0), (0.063, 0.09), (0.058, 0.18)], 8, faixas)
    torno(m, [(0.058, 0.18), (0.046, 0.18, True), (0.046, 0.155)], 8, "topo_esc")
    torno(m, [(0.046, 0.155), (0.03, 0.168), (0.0, 0.172)], 8, "linho")   # a espuma
    disco(m, 0.066, 0.0, "topo_esc", 8, para_cima=False)
    aro(m, 0.0655, 0.022, 0.0645, 0.048, 8, reg="latao" if emblema else "cinta_lisa")
    aro(m, 0.0605, 0.125, 0.0595, 0.150, 8, reg="latao" if emblema else "cinta_lisa")
    if alca:
        tubo(m, [(0.058, 0, 0.145), (0.098, 0, 0.150), (0.118, 0, 0.115), (0.112, 0, 0.065), (0.063, 0, 0.040)],
             [0.013, 0.014, 0.014, 0.013, 0.012], 4, "faixa%d" % CLARA if emblema else "faixa4", cima=(0, 1, 0))


def faz_caneca(m):
    _caneca(m)
    m.info = {"frente": "+Z (alça para leste)", "encaixe": "caneca de aduelas com dois aros e espuma; 0,18 m"}


def faz_prato(m):
    torno(m, [(0, 0.0), (0.075, 0.0), (0.13, 0.024, True), (0.136, 0.03), (0.13, 0.034, True), (0.08, 0.014), (0.0, 0.012)],
          10, "estanho")
    m.info = {"frente": "qualquer", "encaixe": "prato de estanho, 0,27 m de diâmetro"}


def faz_garrafa(m):
    torno(m, [(0, 0), (0.047, 0, True), (0.053, 0.02), (0.053, 0.16), (0.042, 0.20), (0.02, 0.24), (0.018, 0.285),
              (0.023, 0.29), (0.023, 0.302, True), (0.0, 0.302)], 8, "vidro")
    torno(m, [(0.015, 0.302), (0.016, 0.33, True), (0.0, 0.33)], 6, "estopa")
    m.info = {"frente": "qualquer", "encaixe": "garrafa de vidro escuro com rolha; 0,33 m"}


def _pao(m, comp=0.17, raio=0.078):
    k = 6
    perfil = []
    for i in range(k + 1):
        a = -PI / 2 + PI * i / k
        perfil.append((raio * math.cos(a) ** 0.8 if 0 < i < k else 0.0, comp * math.sin(a)))
    fase = m.rnd.uniform(0, 6)

    def amassa(v):
        z = max(v.y, -raio * 0.55)                                              # o lado de baixo assenta
        gomo = 1.0 + 0.10 * math.sin(v.z * 38.0 + fase) if v.y > 0 else 1.0     # os gomos do corte
        return (v.z, v.x * 1.12, (z + raio * 0.55) * gomo)
    torno(m, perfil, 8, "pao", deform=amassa)


def faz_pao(m):
    _pao(m)
    m.info = {"frente": "qualquer (comprido no eixo X)", "encaixe": "pão comprido de 0,34 m"}


def faz_barrilete(m):
    cz, R = 0.160, 0.135
    with m.em(Matrix.Translation((0, 0, cz)) @ Matrix.Rotation(PI / 2, 4, "X")):   # eixo do barril em Y
        aduelas(m, [(0.108, -0.18), (0.127, -0.09), (R, 0.0), (0.127, 0.09), (0.108, 0.18)], 10, ang0=PI / 10)
        for s in (-1, 1):
            torno(m, [(0.108, 0.18 * s), (0.096, 0.18 * s, True), (0.096, 0.166 * s)][::s], 10, "topo_esc", ang0=PI / 10)
            disco(m, 0.096, 0.166 * s, "topo_med", 10, para_cima=(s > 0), ang0=PI / 10)
        for za, zb, ra, rb in ((-0.17, -0.135, 0.110, 0.1175), (-0.075, -0.04, 0.1295, 0.1335),
                               (0.04, 0.075, 0.1335, 0.1295), (0.135, 0.17, 0.1175, 0.110)):
            aro(m, ra, za, rb, zb, 10, ang0=PI / 10)
    for x in (-0.085, 0.085):   # calço: dois trilhos e duas travessas
        barra(m, (x, -0.17, 0.027), (x, 0.17, 0.027), 0.05, 0.054, ch=0.008, tira=m.media())
    for y in (-0.135, 0.135):
        barra(m, (-0.14, y, 0.022), (0.14, y, 0.022), 0.045, 0.044, ch=0.008)
    tubo(m, [(0, -0.160, cz - 0.055), (0, -0.235, cz - 0.055)], 0.016, 6, "latao")          # torneira
    tubo(m, [(0, -0.222, cz - 0.05), (0, -0.222, cz - 0.10)], 0.011, 5, "latao")
    barra(m, (-0.03, -0.205, cz - 0.03), (0.03, -0.205, cz - 0.03), 0.016, 0.02, tira="latao", ch=0, topo="latao")
    torno(m, [(0.02, cz + R - 0.004), (0.017, cz + R + 0.014, True), (0.0, cz + R + 0.014)], 6, "topo_med")   # batoque
    m.info = {"frente": "+Z (a torneira)",
              "encaixe": "barrilete de 0,36 m deitado sobre calço, com torneira; 0,31 m de altura. Na prateleira vai girado 90 graus (cabe nos 0,33 m de fundo)"}


def faz_saco(m):
    rnd = m.rnd
    A, R = 0.36, 0.235
    perfil = [(0.0, -A)]
    for a in (-0.345, -0.27, -0.14, 0.0, 0.13, 0.22, 0.275):
        perfil.append((R * (1.0 - abs(a / (A + 0.02)) ** 2.8) ** (1 / 2.8), a))
    perfil += [(0.06, 0.315), (0.05, 0.335), (0.085, 0.375), (0.07, 0.39, True), (0.0, 0.378)]
    fases = [rnd.uniform(0, 6) for _ in range(4)]
    baixo = -0.105

    def amassa(v):
        ao_longo, lado, alto = v.z, v.x, v.y * 0.56
        lado *= 1.0 + 0.05 * math.sin(ao_longo * 9 + fases[0])
        if alto > 0:
            alto += 0.012 * math.sin(ao_longo * 13 + fases[1]) + 0.008 * math.sin(lado * 17 + fases[2])
        if ao_longo > 0.29:                      # a boca amarrada cai um pouco
            alto -= (ao_longo - 0.29) * 0.25
        return (ao_longo, lado, max(alto, baixo) - baixo)
    torno(m, perfil, 8, "estopa", deform=amassa)
    with m.em(Matrix.Translation((0.326, 0, 0.097)) @ Matrix.Diagonal((1.0, 1.0, 0.62, 1.0)) @ Matrix.Rotation(PI / 2, 4, "Y")):
        torno(m, [(0.05, -0.012), (0.066, -0.012, True), (0.066, 0.012, True), (0.05, 0.012)], 6, "corda")
    for sy in (-1, 1):   # as orelhas do fundo costurado
        with m.em(_eixo_para((-0.75, sy * 0.6, 0.1), (-0.32, sy * 0.14, 0.10))):
            torno(m, [(0.045, 0.0), (0.0, 0.09)], 4, "estopa")
    m.info = {"frente": "qualquer (deitado, comprido no eixo X, a boca amarrada para leste)",
              "encaixe": "um saco de grão deitado; para empilhar, suba 0,19 m por andar e gire um pouco cada um"}


def _caixote(m, lado, alt, tampa_torta=False):
    h = lado / 2.0
    post, tb = 0.075, 0.03
    topo_z = alt - tb
    for sx in (-1, 1):
        for sy in (-1, 1):
            barra(m, (sx * (h - post / 2), sy * (h - post / 2), 0.0), (sx * (h - post / 2), sy * (h - post / 2), topo_z),
                  post, post, cima=(0, 1, 0), pontas=False, tampas=(False, False), jit=0.002)
    nt = max(2, int(round(topo_z / 0.165)))
    lt = topo_z / nt
    for lado_i, (dx, dy) in enumerate(((0, -1), (1, 0), (0, 1), (-1, 0))):
        nrm = Vector((dx, dy, 0))
        tang = Vector((-dy, dx, 0))
        dentro = nrm * (h - 0.028)
        for k in range(nt):   # tábuas do lado
            z = Vector((0, 0, lt * (k + 0.5)))
            barra(m, dentro - tang * (h - 0.02) + z, dentro + tang * (h - 0.02) + z, lt - 0.006, tb, cima=nrm, ch=0.008,
                  pontas=False, tampas=(False, False))
        fora = nrm * (h - 0.014)
        for z in (0.04, topo_z - 0.04):   # réguas de cima e de baixo
            zz = Vector((0, 0, z))
            barra(m, fora - tang * (h - post) + zz, fora + tang * (h - post) + zz, 0.075, 0.028, cima=nrm, ch=0.008,
                  pontas=False, tampas=(False, False), tira=m.media())
        s = 1 if lado_i % 2 == 0 else -1   # a escora em diagonal, um pouco recuada
        meio = nrm * (h - 0.017)
        a = meio - tang * (h - post - 0.01) * s + Vector((0, 0, 0.085))
        b = meio + tang * (h - post - 0.01) * s + Vector((0, 0, topo_z - 0.085))
        barra(m, a, b, 0.07, 0.022, cima=nrm, ch=0.007, pontas=False, tampas=(False, False), tira=m.media())
        d = (b - a).normalized()
        for p in (a + d * 0.09, b - d * 0.09):
            rebite(m, p + nrm * 0.011, nrm, 0.013)
    n = 4   # tampa
    lb = (lado - 0.012 * (n - 1)) / n
    giro = Matrix.Rotation(math.radians(3.5), 4, "Z") if tampa_torta else Matrix.Identity(4)
    with m.em(giro):
        for i in range(n):
            y = -h + lb / 2 + i * (lb + 0.012)
            barra(m, (-h - 0.008 + m.rnd.uniform(0, 0.012), y, alt - tb / 2), (h + 0.008 - m.rnd.uniform(0, 0.012), y, alt - tb / 2),
                  lb, tb, tira=m.mista(0.35), jit=0.0015)
            for x in (-h + 0.04, h - 0.04):
                rebite(m, (x, y + m.rnd.uniform(-0.03, 0.03), alt), (0, 0, 1), 0.012)


def faz_caixote(m):
    _caixote(m, 0.70, 0.70)
    m.info = {"frente": "qualquer", "tampo": 0.70, "encaixe": "caixote fechado de 0,70 m; aguenta um caixote_baixo em cima"}


def faz_caixote_baixo(m):
    _caixote(m, 0.70, 0.40, tampa_torta=True)
    m.info = {"frente": "qualquer", "tampo": 0.40, "encaixe": "caixote baixo com a tampa meio fora do lugar"}


def faz_banca_mesa(m):
    alt, esp = 0.85, 0.055
    n, fundo = 8, 1.75
    lb = (fundo - 0.012 * (n - 1)) / n
    for i in range(n):
        y = -fundo / 2 + lb / 2 + i * (lb + 0.012)
        corte = m.rnd.uniform(-0.9, 0.9)
        d0, d1 = m.rnd.uniform(0, 0.04), m.rnd.uniform(0, 0.04)
        barra(m, (-2.8 + d0, y, alt - esp / 2), (corte - 0.004, y, alt - esp / 2), lb, esp, tira=m.mista(0.45), jit=0.002)
        barra(m, (corte + 0.004, y, alt - esp / 2), (2.8 - d1, y, alt - esp / 2), lb, esp, tira=m.mista(0.45), jit=0.002)
        for x in (-2.2, 0.0, 2.2):
            rebite(m, (x + m.rnd.uniform(-0.03, 0.03), y + m.rnd.uniform(-0.04, 0.04), alt), (0, 0, 1), 0.016)
    viga_z = alt - esp - 0.06
    for x in (-2.2, 0.0, 2.2):   # três cavaletes
        barra(m, (x, -0.80, viga_z), (x, 0.80, viga_z), 0.11, 0.12, tira=m.media())
        for sy in (-1, 1):
            for sx in (-1, 1):
                barra(m, (x + sx * 0.24, sy * 0.76, 0.0), (x + sx * 0.035, sy * 0.60, viga_z - 0.02), 0.085, 0.08,
                      cima=(0, 1, 0), plano0=CHAO, plano1=CHAO, pontas=False, tampas=(False, False))
            barra(m, (x - 0.17, sy * 0.715, 0.27), (x + 0.17, sy * 0.715, 0.27), 0.07, 0.04, cima=(0, sy, 0), ch=0.008)
        barra(m, (x, -0.70, 0.30), (x, 0.70, 0.30), 0.06, 0.08)
    for xa, xb in ((-2.26, -0.02), (0.02, 2.26)):
        barra(m, (xa, 0.0, 0.365), (xb, 0.0, 0.365), 0.07, 0.07, tira=m.media())
    m.info = {"frente": "+Z (comprida no eixo X)", "tampo": alt,
              "encaixe": "tampo vazio a 0,85 m, livre de 5,56 x 1,75 m, sobre três cavaletes"}


def _cesto(m):
    torno(m, [(0.0, 0.0), (0.135, 0.0, True), (0.165, 0.07), (0.192, 0.185), (0.212, 0.19), (0.218, 0.205),
              (0.205, 0.218), (0.188, 0.21, True), (0.178, 0.15), (0.0, 0.145)], 10, "palha", voltas=2)
    for s in (-1, 1):
        tubo(m, [(s * 0.205, -0.06, 0.2), (s * 0.245, -0.05, 0.225), (s * 0.255, 0.0, 0.232), (s * 0.245, 0.05, 0.225), (s * 0.205, 0.06, 0.2)],
             0.013, 4, "palha", tampas=False)


def faz_cesto(m):
    _cesto(m)
    for i in range(6):
        a = 2 * PI * i / 6 + 0.3
        bola(m, (0.105 * math.cos(a), 0.105 * math.sin(a), 0.175 + m.rnd.uniform(0, 0.012)), 0.052 + m.rnd.uniform(-0.004, 0.006),
             "fruta_vermelha" if i % 3 else "fruta_verde", torto=0.06)
    bola(m, (0.01, -0.01, 0.225), 0.055, "fruta_vermelha", torto=0.05)
    bola(m, (0.03, 0.03, 0.19), 0.05, "fruta_verde", torto=0.05)
    m.info = {"frente": "qualquer", "encaixe": "cesto de palha com frutas; 0,51 m de asa a asa, 0,28 m de altura"}


def faz_cesto_paes(m):
    _cesto(m)
    for ang, pos, incl in ((0.3, (-0.03, 0.06, 0.15), 0.0), (2.1, (0.05, -0.05, 0.165), 0.25), (4.0, (-0.06, -0.03, 0.20), -0.3)):
        with m.em(Matrix.Translation(pos) @ Matrix.Rotation(ang, 4, "Z") @ Matrix.Rotation(incl, 4, "Y")):
            _pao(m, comp=0.15, raio=0.066)
    m.info = {"frente": "qualquer", "encaixe": "o mesmo cesto com três pães (extra)"}


def faz_pote(m):
    torno(m, [(0, 0), (0.085, 0, True), (0.105, 0.025), (0.165, 0.14), (0.172, 0.205), (0.14, 0.285), (0.098, 0.32),
              (0.096, 0.34), (0.118, 0.362), (0.118, 0.372, True), (0.098, 0.372, True), (0.086, 0.34), (0.0, 0.31)], 10, "barro")
    for s in (-1, 1):
        tubo(m, [(s * 0.10, 0, 0.335), (s * 0.165, 0, 0.33), (s * 0.19, 0, 0.275), (s * 0.165, 0, 0.225)], 0.016, 4,
             "barro", cima=(0, 1, 0))
    m.info = {"frente": "qualquer", "encaixe": "pote de barro de duas asas; 0,37 m"}


def _rolo(m, reg):
    with m.em(Matrix.Translation((0, 0, 0.098)) @ Matrix.Rotation(PI / 2, 4, "Y")):
        torno(m, [(0.0, -0.40), (0.045, -0.40), (0.09, -0.395, True), (0.09, 0.395, True), (0.045, 0.40), (0.0, 0.40)], 10, reg,
              vs=[0.0, 0.06, 0.12, 0.88, 0.94, 1.0])
        torno(m, [(0.0, -0.45), (0.022, -0.45, True), (0.022, 0.45, True), (0.0, 0.45)], 6, "topo_med")
        for z in (-0.25, 0.25):
            torno(m, [(0.09, z - 0.012), (0.098, z - 0.012, True), (0.098, z + 0.012, True), (0.09, z + 0.012)], 10, "corda", voltas=3)
    onda = m.rnd.uniform(0, 6)

    def ponta(s, t):   # a ponta solta desce pela frente e deita no tampo
        x = -0.36 + 0.72 * s
        if t < 0.5:
            a = PI * 0.5 + (t / 0.5) * PI * 0.45
            y, z = -0.093 * math.sin(a) - 0.004, 0.098 + 0.093 * math.cos(a)
        else:
            k = (t - 0.5) / 0.5
            y, z = -0.10 - 0.16 * k, 0.012 * (1 - k) + 0.004 + 0.010 * (0.5 + 0.5 * math.sin(s * 9 + onda)) * k
        return (x, y, max(z, 0.004))
    pano(m, ponta, 4, 6, reg)


def faz_rolo_pano(m):
    _rolo(m, "pano_vermelho")
    m.info = {"frente": "+Z (a ponta solta cai para a frente)", "encaixe": "rolo de pano vermelho de 0,90 m, deitado"}


def faz_rolo_pano_azul(m):
    _rolo(m, "pano_azul")
    m.info = {"frente": "+Z", "encaixe": "o mesmo rolo, em azul (extra)"}


def faz_banca_poste(m):
    barra(m, (0, 0, 0.06), (0, 0, 1.86), 0.13, 0.13, cima=(0, 1, 0), ch=0.016, jit=0.002)
    for ang in (0, PI / 2):
        dx, dy = math.cos(ang), math.sin(ang)
        barra(m, (-0.36 * dx, -0.36 * dy, 0.045), (0.36 * dx, 0.36 * dy, 0.045), 0.12, 0.09, tira=m.media())
    for k in range(4):
        a = PI / 2 * k
        dx, dy = math.cos(a), math.sin(a)
        barra(m, (0.30 * dx, 0.30 * dy, 0.09), (0.045 * dx, 0.045 * dy, 0.52), 0.07, 0.06, cima=(-dy, dx, 0), plano0=CHAO, ch=0.008)
    torno(m, [(0.092, 1.84), (0.11, 1.87, True), (0.0, 1.98)], 4, "topo_esc", ang0=PI / 4, suave=False)
    torno(m, [(0.092, 1.62), (0.102, 1.62, True), (0.102, 1.70, True), (0.092, 1.70)], 4, "cinta", ang0=PI / 4, suave=False,
          vs=[0, 0.1, 0.9, 1], voltas=2)
    _argola(m, (0.0, -0.115, 1.74), 0.05, eixo="x", grosso=0.012)
    m.info = {"frente": "+Z (a argola)", "encaixe": "poste de 1,98 m com pé em cruz; a corda do banca_varal amarra nele a 1,80 m"}


def faz_banca_varal(m):
    vao, alt, barriga = 5.6, 1.80, 0.28
    n = 14
    pts = [(-vao / 2 + vao * i / n, 0.0, alt - barriga * 4 * (i / n) * (1 - i / n)) for i in range(n + 1)]
    tubo(m, pts, 0.018, 4, "corda", cima=(0, 1, 0), ppm=260.0)
    cores = ["pano_vermelho", "linho", "pano_azul"]
    for k in range(9):
        s = (k + 1) / 10.0
        x = -vao / 2 + vao * s
        z = alt - barriga * 4 * s * (1 - s) - 0.012
        larg, comp = 0.30, 0.40 + m.rnd.uniform(-0.03, 0.03)
        vento = m.rnd.uniform(-0.05, 0.05)

        def flamula(a, b, x=x, z=z, larg=larg, comp=comp, vento=vento):
            meia = larg / 2 * (1.0 - b * 0.96)
            return (x + (a - 0.5) * 2 * meia, vento * b * b + 0.012 * math.sin(a * 6 + b * 5), z - comp * b)
        pano(m, flamula, 2, 2, cores[k % 3])
    m.info = {"frente": "+Z",
              "encaixe": "corda de 5,6 m com nove flâmulas; as pontas ficam a 1,80 m de altura em x = -2,8 e x = +2,8 (um banca_poste em cada ponta); o meio desce a 1,52 m e as flâmulas a 1,10 m"}


def faz_prateleira(m):
    larg, fundo = 2.70, 0.33
    tabuas = (0.12, 0.64, 1.16)
    for x in (-1.30, 0.0, 1.30):   # montantes
        barra(m, (x, -0.155, 0.0), (x, -0.155, 1.60), 0.30, 0.065, cima=(1, 0, 0), jit=0.002, tira=m.escura(), tampas=(False, True))
    for z in tabuas:
        for y, lb in ((-0.086, 0.160), (-0.250, 0.160)):
            d0, d1 = m.rnd.uniform(0, 0.02), m.rnd.uniform(0, 0.02)
            barra(m, (-larg / 2 + d0, y, z - 0.025), (larg / 2 - d1, y, z - 0.025), lb, 0.05, tira=m.mista(0.4), jit=0.002)
        for x in (-1.30, 0.0, 1.30):
            rebite(m, (x, -0.33, z - 0.025), (0, -1, 0), 0.014)
    barra(m, (-larg / 2, -0.315, 1.545), (larg / 2, -0.315, 1.545), 0.11, 0.035, cima=(0, -1, 0), tira=m.media())
    for x in (-1.30, 0.0, 1.30):
        rebite(m, (x, -0.333, 1.545), (0, -1, 0), 0.016)
    for z in (0.40, 0.92, 1.42):   # réguas do fundo, coladas na parede
        barra(m, (-1.27, -0.018, z), (1.27, -0.018, z), 0.10, 0.03, cima=(0, -1, 0), ch=0.006, pontas=False, tampas=(False, False))
    m.info = {"frente": "+Z (parede no plano z = 0; a origem fica no pé, rente à parede)",
              "tabuas": [{"altura": z, "profundidade": fundo, "vao_livre": v} for z, v in zip(tabuas, (0.47, 0.47, 0.33))],
              "encaixe": "três tábuas de 2,70 x 0,33 m; os montantes ficam em x = -1,30, 0 e +1,30 (0,065 m de espessura): não ponha objeto ali"}


def faz_cerca(m):
    for k in range(5):
        x = -0.384 + 0.192 * k
        alt = m.rnd.uniform(0.90, 1.0)
        incl = m.rnd.uniform(-0.012, 0.012)
        barra(m, (x, -0.035, 0.0), (x + incl, -0.035, alt), 0.15 + m.rnd.uniform(-0.012, 0.006), 0.055, cima=(0, 1, 0),
              pontas=False, bico=0.10, tampas=(False, True), jit=0.002, plano0=CHAO)
        for z in (0.30, 0.72):
            rebite(m, (x + m.rnd.uniform(-0.03, 0.03), -0.0625, z + m.rnd.uniform(-0.015, 0.015)), (0, -1, 0), 0.014)
    for z in (0.30, 0.72):
        barra(m, (-0.48, 0.035, z), (0.48, 0.035, z), 0.10, 0.085, cima=(0, 1, 0), pontas=False, tampas=(False, False),
              espelho=True, tira="faixa%d" % ESCURAS[0 if z < 0.5 else 1])
    m.info = {"frente": "+Z (as estacas na frente, as travessas atrás)",
              "encaixe": "módulo de 0,96 m: repita de 0,96 em 0,96 m ao longo de X; as travessas emendam sem fresta; um cerca_poste em cada ponta da fileira"}


def faz_cerca_poste(m):
    barra(m, (0, 0, 0.0), (0, 0, 1.08), 0.17, 0.17, cima=(0, 1, 0), ch=0.02, jit=0.002, pontas=False, tampas=(False, True))
    torno(m, [(0.125, 1.06), (0.14, 1.09, True), (0.0, 1.15)], 4, "topo_esc", ang0=PI / 4, suave=False)
    torno(m, [(0.118, 0.86), (0.128, 0.86, True), (0.128, 0.94, True), (0.118, 0.94)], 4, "cinta", ang0=PI / 4, suave=False,
          vs=[0, 0.1, 0.9, 1], voltas=2)
    m.info = {"frente": "qualquer", "encaixe": "poste de ponta de 0,17 m de lado; o centro dele fica a 0,565 m do centro do último módulo"}


def faz_braseiro(m):
    rnd = m.rnd
    torno(m, [(0.0, 0.615), (0.09, 0.62), (0.20, 0.70), (0.262, 0.82), (0.275, 0.90, True), (0.250, 0.90, True), (0.238, 0.845)],
          12, "chapa", voltas=2)
    torno(m, [(0.266, 0.835), (0.288, 0.835, True), (0.292, 0.905, True), (0.272, 0.905)], 12, "cinta", vs=[0, 0.1, 0.9, 1], voltas=3)
    fase = [rnd.uniform(0, 6), rnd.uniform(0, 6)]
    torno(m, [(0.24, 0.848), (0.15, 0.885), (0.0, 0.90)], 8, "carvao",
          deform=lambda v: (v.x, v.y, v.z + 0.012 * math.sin(v.x * 30 + fase[0]) * math.cos(v.y * 27 + fase[1])))
    for i in range(7):
        a = 2 * PI * i / 7 + rnd.uniform(-0.3, 0.3)
        r = rnd.uniform(0.07, 0.17)
        bola(m, (r * math.cos(a), r * math.sin(a), 0.885 + rnd.uniform(0.0, 0.02)), rnd.uniform(0.04, 0.055),
             "brasa" if i % 2 == 0 else "carvao", n=5, achata=0.75, torto=0.2)
    bola(m, (0.01, 0.0, 0.925), 0.05, "brasa", n=5, achata=0.8, torto=0.2)
    torno(m, [(0.05, 0.44), (0.058, 0.47, True), (0.045, 0.50), (0.045, 0.56), (0.075, 0.585, True), (0.075, 0.61, True), (0.09, 0.625)],
          6, "ferro", suave=False)   # haste e nó
    for k in range(3):                # três pés, com sapata
        a = 2 * PI * k / 3 + PI / 2
        dx, dy = math.cos(a), math.sin(a)
        barra(m, (0.30 * dx, 0.30 * dy, 0.0), (0.03 * dx, 0.03 * dy, 0.47), 0.055, 0.04, cima=(dx, dy, 0), ch=0.006, plano0=CHAO,
              pontas=False, **FERRO)
        barra(m, (0.345 * dx, 0.345 * dy, 0.012), (0.27 * dx, 0.27 * dy, 0.012), 0.09, 0.024, ch=0.005, **FERRO)
    pts = [(0.185 * math.cos(2 * PI * i / 12 + PI / 2), 0.185 * math.sin(2 * PI * i / 12 + PI / 2), 0.20) for i in range(12)]
    tubo(m, pts, 0.014, 4, "ferro", fechado=True, suave=False)
    m.info = {"frente": "qualquer", "fogo": [[0.0, 0.96, 0.0]],
              "encaixe": "bacia de 0,58 m de diâmetro com a borda a 0,90 m; o fogo nasce a 0,96 m, no centro"}


def faz_tocha_parede(m):
    with m.em(Matrix.Translation((0, 0, 0.17)) @ DE_FRENTE):
        placa(m, OITAVADO(0.06, 0.17, 0.02), 0.014, "ferro")
    for z in (0.04, 0.30):
        rebite(m, (0, -0.014, z), (0, -1, 0), 0.018)
    barra(m, (0, -0.01, 0.055), (0, -0.135, 0.075), 0.035, 0.025, ch=0.005, **FERRO)   # apoio do pé
    barra(m, (0, -0.01, 0.27), (0, -0.165, 0.235), 0.035, 0.025, ch=0.005, **FERRO)   # braço
    pe, topo = Vector((0, -0.105, 0.03)), Vector((0, -0.225, 0.50))
    eixo = (topo - pe).normalized()
    comp = (topo - pe).length
    with m.em(_eixo_para(eixo, pe)):
        aduelas(m, [(0.024, 0.0), (0.027, comp * 0.62)], 6, ["faixa7", "faixa3"])
        disco(m, 0.024, 0.0, "topo_esc", 6, para_cima=False)
        aro(m, 0.024, 0.02, 0.0245, 0.065, 6, folga=0.02)
        aro(m, 0.026, comp * 0.42, 0.0265, comp * 0.50, 6, folga=0.022)
        torno(m, [(0.03, comp * 0.58), (0.062, comp * 0.66, True), (0.066, comp * 0.80), (0.058, comp * 0.80, True)], 6, "ferro",
              suave=False)                                                                                    # o copo
        torno(m, [(0.056, comp * 0.76), (0.062, comp * 0.90), (0.05, comp * 1.02), (0.0, comp * 1.08)], 6, "carvao")   # a mecha
    fogo = pe + eixo * (comp * 1.10)
    m.info = {"frente": "+Z (parede no plano z = 0; a origem no pé do suporte)",
              "fogo": [[round(fogo.x, 3), round(fogo.z, 3), round(-fogo.y, 3)]],
              "encaixe": "prega na parede; o pé do suporte fica na origem; sai 0,28 m da parede"}


def faz_porta(m):
    larg, alt = 1.15, 2.10
    for sx in (-1, 1):   # ombreiras
        barra(m, (sx * 0.50, -0.060, 0.0), (sx * 0.50, -0.060, alt - 0.15), 0.15, 0.114, cima=(0, -1, 0), jit=0.002,
              tampas=(False, False), pontas=False, ch=0.016)
    barra(m, (-larg / 2, -0.061, alt - 0.08), (larg / 2, -0.061, alt - 0.08), 0.16, 0.114, cima=(0, -1, 0), ch=0.018, jit=0.002,
          tira=m.media())
    n, vao = 5, 0.85
    lb = (vao - 0.007 * (n - 1)) / n
    for i in range(n):   # folha
        x = -vao / 2 + lb / 2 + i * (lb + 0.007)
        barra(m, (x, -0.045 + m.rnd.uniform(-0.004, 0.004), 0.0), (x, -0.045, alt - 0.155), lb, 0.05, cima=(0, -1, 0),
              pontas=False, tampas=(False, False), tira=m.mista(0.35), jit=0.0015)
    for z in (0.34, 1.02, 1.68):   # cintas de ferro com a ponta em bico, e a dobradiça
        barra(m, (-0.425, -0.079, z), (0.37, -0.079, z), 0.085, 0.016, cima=(0, -1, 0), ch=0.004, pontas=False, bico=0.12, **FERRO)
        for x in (-0.33, -0.17, -0.01, 0.15):
            rebite(m, (x, -0.087, z), (0, -1, 0), 0.022)
        with m.em(Matrix.Translation((-0.445, -0.085, z - 0.07))):
            torno(m, [(0.0, 0.0), (0.026, 0.0, True), (0.026, 0.14, True), (0.0, 0.14)], 6, "ferro")
    with m.em(Matrix.Translation((0.30, -0.07, 0.83)) @ DE_FRENTE):
        placa(m, OITAVADO(0.065, 0.08), 0.014, "ferro")
    _argola(m, (0.30, -0.098, 0.80), 0.055)
    rebite(m, (0.30, -0.084, 0.862), (0, -1, 0), 0.02)
    m.info = {"frente": "+Z (parede no plano z = 0; a origem na base, no meio)",
              "encaixe": "cola na face da parede; sai 0,12 m; a folha tem 0,85 x 1,94 m dentro da moldura de madeira"}


def faz_porta_forte(m):
    larg, alt = 1.60, 2.20
    for sx in (-1, 1):   # moldura de pedra: três blocos em cada ombreira e três na verga
        z = 0.0
        for h in (0.72, 0.60, 0.66):
            dx = m.rnd.uniform(-0.008, 0.008)
            barra(m, (sx * 0.69 + dx, -0.062, z + (0.004 if z else 0.0)), (sx * 0.69 + dx, -0.062, z + h - 0.004), 0.22, 0.114,
                  cima=(0, -1, 0), tira="pedra", ppm=150.0, ch=0.016, topo="pedra", jit=0.003, pontas=bool(z),
                  tampas=(bool(z), True))
            z += h
    x = -larg / 2
    for w in (0.52, 0.56, 0.52):
        barra(m, (x + 0.004, -0.062, alt - 0.113), (x + w - 0.004, -0.062, alt - 0.113), 0.212 if w < 0.53 else 0.22, 0.114,
              cima=(0, -1, 0), tira="pedra", ppm=150.0, ch=0.016, topo="pedra", jit=0.003)
        x += w
    for sx in (-1, 1):   # duas chapas de ferro e a régua do meio
        barra(m, (sx * 0.29, -0.04, 0.0), (sx * 0.29, -0.04, 1.985), 0.575, 0.05, cima=(0, -1, 0), tira="chapa", ppm=180.0,
              ch=0.008, pontas=False, tampas=(False, False), topo="ferro")
    barra(m, (0, -0.072, 0.02), (0, -0.072, 1.975), 0.085, 0.016, cima=(0, -1, 0), ch=0.004, pontas=False, tampas=(False, False), **FERRO)
    for z in (0.22, 0.86, 1.36, 1.86):   # cintas com rebites grandes
        barra(m, (-0.575, -0.074, z), (0.575, -0.074, z), 0.105, 0.02, cima=(0, -1, 0), ch=0.005, pontas=False,
              tampas=(False, False), **FERRO)
        for k in range(6):
            rebite(m, (-0.49 + k * 0.196, -0.084, z), (0, -1, 0), 0.028)
    for z in (0.38, 1.10, 1.74):
        rebite(m, (0, -0.08, z), (0, -1, 0), 0.024)
    for z in (0.54, 1.61):   # duas travas corrediças, presas por braçadeiras, entrando na pedra
        barra(m, (-0.50, -0.094, z), (0.66, -0.094, z), 0.06, 0.036, cima=(0, -1, 0), ch=0.006, **FERRO)
        for xb in (-0.36, 0.33):
            barra(m, (xb, -0.092, z - 0.075), (xb, -0.092, z + 0.075), 0.075, 0.056, cima=(0, -1, 0), tira="cinta", ppm=420.0,
                  ch=0.006, topo="ferro", pontas=False)
        barra(m, (-0.14, -0.105, z - 0.01), (-0.14, -0.105, z - 0.10), 0.035, 0.03, cima=(0, -1, 0), ch=0.005, **FERRO)   # puxador
    with m.em(Matrix.Translation((0.29, -0.065, 1.10)) @ DE_FRENTE):   # a fechadura
        torno(m, [(0.175, 0.0), (0.175, 0.018, True), (0.15, 0.034, True), (0.075, 0.034, True), (0.062, 0.048, True), (0.0, 0.048)],
              10, "latao", suave=False, ang0=PI / 10)
        with m.em(Matrix.Translation((0, 0, 0.048)) @ Matrix.Scale(1.5, 4)):
            placa(m, FECHADURA, 0.002, "carvao")
        for k in range(4):
            a = PI / 4 + k * PI / 2
            rebite(m, (0.118 * math.cos(a), 0.118 * math.sin(a), 0.034), (0, 0, 1), 0.02, reg="ferro")
    for z in (0.30, 1.05, 1.80):   # dobradiças
        with m.em(Matrix.Translation((-0.595, -0.088, z - 0.11))):
            torno(m, [(0.0, 0.0), (0.032, 0.0, True), (0.032, 0.22, True), (0.0, 0.22)], 6, "ferro")
    m.info = {"frente": "+Z (parede no plano z = 0; a origem na base, no meio)",
              "encaixe": "cola na face da parede; sai 0,12 m; chapa de ferro de 1,15 x 1,98 m dentro de moldura de pedra"}


def faz_placa_caneca(m):
    with m.em(Matrix.Translation((0, 0, -0.04)) @ DE_FRENTE):   # chapa de fixação no pilar
        placa(m, OITAVADO(0.055, 0.19, 0.02), 0.014, "ferro")
    rebite(m, (0, -0.014, 0.10), (0, -1, 0), 0.018)
    rebite(m, (0, -0.014, -0.18), (0, -1, 0), 0.018)
    barra(m, (0, -0.01, 0.0), (0, -0.90, 0.0), 0.04, 0.04, ch=0.006, **FERRO)                 # braço
    barra(m, (0, -0.012, -0.20), (0, -0.40, -0.02), 0.03, 0.03, ch=0.005, **FERRO)            # mão-francesa
    pts = [(0, -0.90 - 0.05 * math.sin(a), 0.05 - 0.05 * math.cos(a)) for a in [PI * i / 5 for i in range(1, 7)]]
    tubo(m, [(0, -0.89, 0.0)] + pts, [0.02, 0.019, 0.018, 0.016, 0.014, 0.012, 0.01], 4, "ferro", cima=(1, 0, 0))   # voluta
    topo_z = -0.13
    for k in range(3):   # a tábua: 0,60 x 0,50
        z = topo_z - 0.083 - k * 0.167
        barra(m, (0, -0.20 - m.rnd.uniform(0, 0.012), z), (0, -0.80 + m.rnd.uniform(0, 0.012), z), 0.162, 0.05, cima=(1, 0, 0),
              tira=m.escura(), jit=0.0015)
    for y in (-0.255, -0.745):
        barra(m, (0, y, topo_z - 0.003), (0, y, topo_z - 0.497), 0.05, 0.062, cima=(1, 0, 0), tira="cinta", ppm=380.0, ch=0.005,
              topo="ferro")
        _argola(m, (0, y, -0.075), 0.058, eixo="x", grosso=0.011, n=6, oval=0.6)
    # a caneca em relevo, dos dois lados da tábua
    lugar = Matrix.Translation((0, -0.555, topo_z - 0.43)) @ Matrix.Rotation(PI / 2, 4, "Z")
    with m.em(lugar @ Matrix.Diagonal((1.9, 0.95, 1.9, 1.0))):
        _caneca(m, emblema=True, alca=False)
    with m.em(lugar @ Matrix.Diagonal((1.9, 2.6, 1.9, 1.0))):   # a alça mais grossa que a tábua, para aparecer dos dois lados
        tubo(m, [(0.058, 0, 0.145), (0.098, 0, 0.150), (0.118, 0, 0.115), (0.112, 0, 0.065), (0.063, 0, 0.040)],
             0.018, 4, "latao", cima=(0, 1, 0))
    m.info = {"frente": "+Z (o braço sai para +Z; a tábua fica de lado, virada para leste e oeste)",
              "encaixe": "a origem é o ponto de fixação no pilar; o braço sai 0,95 m; a tábua de 0,60 x 0,50 m pende de 0,13 a 0,63 m abaixo do braço"}


def faz_bau_pequeno(m):
    L, F = 0.70, 0.45
    z0, z1 = 0.045, 0.31
    for sy in (-1, 1):   # rodapé
        barra(m, (-L / 2, sy * (F / 2 - 0.02), 0.03), (L / 2, sy * (F / 2 - 0.02), 0.03), 0.06, 0.04, cima=(0, sy, 0), ch=0.008,
              tira=m.media())
    for sx in (-1, 1):
        barra(m, (sx * (L / 2 - 0.02), -F / 2 + 0.04, 0.03), (sx * (L / 2 - 0.02), F / 2 - 0.04, 0.03), 0.06, 0.04, cima=(sx, 0, 0),
              ch=0.008, pontas=False, tampas=(False, False), tira=m.media())
    alt_t = (z1 - z0) / 2.0
    for k in range(2):   # corpo: duas tábuas por lado
        z = z0 + alt_t * (k + 0.5)
        for sy in (-1, 1):
            barra(m, (-L / 2 + 0.018, sy * (F / 2 - 0.03), z), (L / 2 - 0.018, sy * (F / 2 - 0.03), z), alt_t - 0.005, 0.03,
                  cima=(0, sy, 0), ch=0.008, pontas=False)
        for sx in (-1, 1):
            barra(m, (sx * (L / 2 - 0.033), -F / 2 + 0.03, z), (sx * (L / 2 - 0.033), F / 2 - 0.03, z), alt_t - 0.005, 0.03,
                  cima=(sx, 0, 0), ch=0.008, pontas=False, tampas=(False, False))
    ry, rz, n = F / 2 - 0.018, 0.145, 6   # tampa abaulada: seis aduelas ao comprido
    arco = [(ry * math.cos(PI * i / n), z1 + 0.012 + rz * math.sin(PI * i / n)) for i in range(n + 1)]

    def para_fora(i, x):
        (ya, za), (yb, zb) = arco[i], arco[i + 1]
        meio = Vector((x, (ya + yb) / 2, (za + zb) / 2))
        nrm = Vector((0, zb - za, -(yb - ya)))
        if nrm.dot(meio - Vector((x, 0, z1))) < 0:
            nrm = -nrm
        return meio, nrm.normalized(), math.hypot(yb - ya, zb - za)
    for i in range(n):
        meio, nrm, corda = para_fora(i, 0.0)
        barra(m, meio + Vector((-L / 2 + 0.018, 0, 0)), meio + Vector((L / 2 - 0.018, 0, 0)), corda + 0.004, 0.03, cima=nrm, ch=0.007,
              pontas=False, tira=m.mista(0.3))
    for sx in (-1, 1):   # os dois topos da tampa
        topo_m = Matrix(((0, 0, sx, sx * (L / 2 - 0.048)), (1, 0, 0, 0), (0, 1, 0, 0), (0, 0, 0, 1)))
        with m.em(topo_m):
            cont = [((ry - 0.012) * math.cos(PI * i / 8), z1 + 0.006 + (rz - 0.012) * math.sin(PI * i / 8)) for i in range(9)]
            cont[0] = (ry - 0.012, z1 - 0.004)
            cont[8] = (-(ry - 0.012), z1 - 0.004)
            placa(m, cont, 0.03, "faixa%d" % ESCURAS[1], ppm=140.0)
    for x in (-0.215, 0.215):   # cintas de ferro por cima da tampa, descendo na frente e atrás
        for i in range(n):
            meio, nrm, corda = para_fora(i, x)
            a = Vector((x, arco[i][0], arco[i][1])) + nrm * 0.019
            b = Vector((x, arco[i + 1][0], arco[i + 1][1])) + nrm * 0.019
            barra(m, a, b, 0.06, 0.012, cima=nrm, ch=0, tampas=(False, False), **FERRO)
            if i in (1, 2, 3, 4):
                rebite(m, meio + nrm * 0.024, nrm, 0.016)
        for sy in (-1, 1):
            barra(m, (x, sy * (F / 2 - 0.009), 0.012), (x, sy * (F / 2 - 0.009), z1 + 0.014), 0.06, 0.012, cima=(0, sy, 0),
                  tira="cinta", ppm=420.0, ch=0, topo="ferro", tampas=(False, False))
    for sx in (-1, 1):   # cantoneiras
        for sy in (-1, 1):
            barra(m, (sx * (L / 2 - 0.025), sy * (F / 2 - 0.025), 0.012), (sx * (L / 2 - 0.025), sy * (F / 2 - 0.025), z1), 0.045, 0.045,
                  cima=(0, sy, 0), ch=0.006, pontas=False, tampas=(False, True), **FERRO)
    with m.em(Matrix.Translation((0, -F / 2 + 0.012, 0.215)) @ DE_FRENTE):   # fecho: espelho de latão e buraco da chave
        placa(m, OITAVADO(0.065, 0.075), 0.016, "latao")
        with m.em(Matrix.Translation((0, -0.02, 0.016))):
            placa(m, FECHADURA, 0.002, "carvao")
    barra(m, (0, -F / 2 - 0.008, 0.265), (0, -F / 2 + 0.028, 0.40), 0.05, 0.014, cima=(0, -1, 0.3), ch=0.004, **FERRO)   # lingueta
    for sx in (-1, 1):   # alças dos lados
        pts = [(sx * (L / 2 - 0.02), -0.07, 0.22), (sx * (L / 2 + 0.022), -0.06, 0.185), (sx * (L / 2 + 0.028), 0.0, 0.17),
               (sx * (L / 2 + 0.022), 0.06, 0.185), (sx * (L / 2 - 0.02), 0.07, 0.22)]
        tubo(m, pts, 0.012, 4, "ferro", cima=(0, 0, 1))
    m.info = {"frente": "+Z (o fecho)", "encaixe": "baú fechado, de tampa abaulada: não empilha nada em cima"}


def faz_barril_deitado(m):
    cz, R = 0.375, 0.325
    raio = lambda z: 0.268 + (R - 0.268) * (1 - (abs(z) / 0.45) ** 1.7)
    with m.em(Matrix.Translation((0, 0, cz)) @ Matrix.Rotation(PI / 2, 4, "Y")):   # eixo do barril em X
        aduelas(m, [(raio(z), z) for z in (-0.45, -0.30, -0.15, 0.0, 0.15, 0.30, 0.45)], 14, ang0=PI / 14)
        for s in (-1, 1):
            torno(m, [(0.268, 0.45 * s), (0.25, 0.45 * s, True), (0.25, 0.42 * s)][::s], 14, "topo_esc", ang0=PI / 14)
            disco(m, 0.25, 0.42 * s, "topo_med", 14, para_cima=(s > 0), ang0=PI / 14)
        for za, zb in ((-0.435, -0.375), (-0.25, -0.19), (0.19, 0.25), (0.375, 0.435)):
            aro(m, raio(za) + 0.002, za, raio(zb) + 0.002, zb, 14, ang0=PI / 14, folga=0.009, voltas=3)
        tubo(m, [(0.14, 0, 0.41), (0.14, 0, 0.515)], 0.022, 6, "latao")     # torneira no tampo leste
        tubo(m, [(0.12, 0, 0.495), (0.19, 0, 0.495)], 0.014, 5, "latao")
    torno(m, [(0.034, cz + R - 0.006), (0.03, cz + R + 0.02, True), (0.0, cz + R + 0.02)], 6, "topo_med")   # batoque
    for x in (-0.26, 0.26):   # calço: uma travessa e duas cunhas por lado
        barra(m, (x, -0.33, 0.035), (x, 0.33, 0.035), 0.12, 0.07, ch=0.012, tira=m.media())
        for sy in (-1, 1):
            barra(m, (x, sy * 0.33, 0.13), (x, sy * 0.185, 0.13), 0.11, 0.14, ch=0.012, tira=m.escura())
    m.info = {"frente": "+Z (deitado, comprido no eixo X, a torneira no tampo leste)",
              "encaixe": "barril de 0,90 m deitado sobre dois calços; 0,72 m de altura; não cabe na prateleira (lá vai o barrilete)"}


def faz_estandarte_parede(m):
    tubo(m, [(-0.40, -0.07, 0.0), (0.40, -0.07, 0.0)], 0.02, 6, "ferro")
    for sx in (-1, 1):
        with m.em(_eixo_para((sx, 0, 0), (sx * 0.40, -0.07, 0.0))):
            torno(m, [(0.034, 0.0), (0.038, 0.02), (0.0, 0.07)], 6, "latao")
        barra(m, (sx * 0.375, 0.0, 0.0), (sx * 0.375, -0.075, 0.0), 0.03, 0.045, ch=0.005, tampas=(False, True), **FERRO)
    fase = m.rnd.uniform(0, 6)

    def tecido(s, t, recuo=0.0, xa=-0.35, xb=0.35):
        x = xa + (xb - xa) * s
        rabo = 0.22 * abs(2 * ((x + 0.35) / 0.7) - 1)        # ponta em rabo de andorinha
        if t < 0.06:                                        # a bainha, na frente da vara
            return (x, -0.094 + recuo, 0.03 - 0.06 * (t / 0.06))
        k = (t - 0.06) / 0.94
        onda = 0.022 * math.sin(x * 11 + fase + k * 2.0) * (0.25 + 0.75 * k)
        return (x, -0.094 + onda + recuo - 0.012 * k, -0.03 - (1.52 + rabo) * k)
    pano(m, tecido, 8, 9, "pano_azul", deitado=True)
    for xa, xb in ((-0.35, -0.30), (0.30, 0.35)):   # o galão dourado nas duas bordas
        pano(m, lambda s, t, xa=xa, xb=xb: tecido(s, t, -0.005, xa, xb), 1, 9, "latao", deitado=True, dupla=False, vira=True)
    with m.em(Matrix.Translation((0, -0.108, -0.62)) @ DE_FRENTE):   # emblema: estrela de quatro pontas dentro de um aro
        estrela = []
        for i in range(8):
            a = PI / 2 + i * PI / 4
            r = 0.19 if i % 2 == 0 else 0.055
            estrela.append((r * math.cos(a), r * math.sin(a)))
        for i in range(4):
            placa(m, [(0, 0), estrela[(2 * i - 1) % 8], estrela[2 * i], estrela[(2 * i + 1) % 8]], 0.012, "latao")
        torno(m, [(0.20, 0.0), (0.20, 0.008, True), (0.235, 0.008, True), (0.235, 0.0)], 12, "latao", suave=False)
    m.info = {"frente": "+Z (parede no plano z = 0; a origem no meio da vara, rente à parede)",
              "encaixe": "a origem é o ponto de fixação: o pano pende 1,77 m para baixo dela; sai 0,13 m da parede"}


def faz_banquinho(m):
    torno(m, [(0.0, 0.385), (0.17, 0.385, True), (0.185, 0.40), (0.185, 0.435), (0.172, 0.45)], 10, "faixa5", suave=False)
    disco(m, 0.172, 0.45, "topo_med", 10)
    for k in range(3):
        a = 2 * PI * k / 3 + PI / 6
        dx, dy = math.cos(a), math.sin(a)
        barra(m, (0.21 * dx, 0.21 * dy, 0.0), (0.09 * dx, 0.09 * dy, 0.395), 0.055, 0.055, cima=(-dy, dx, 0), plano0=CHAO, ch=0.008,
              pontas=False, tampas=(False, False))
    pts = [Vector((0.15 * math.cos(2 * PI * k / 3 + PI / 6), 0.15 * math.sin(2 * PI * k / 3 + PI / 6), 0.19)) for k in range(3)]
    for k in range(3):
        barra(m, pts[k], pts[(k + 1) % 3], 0.035, 0.035, ch=0.006, pontas=False, tampas=(False, False), tira=m.media())
    m.info = {"frente": "qualquer", "tampo": 0.45, "encaixe": "banquinho de três pés (extra): assento a 0,45 m"}


def faz_balde(m):
    aduelas(m, [(0.125, 0.0), (0.15, 0.30)], 10, ang0=PI / 10)
    torno(m, [(0.15, 0.30), (0.132, 0.30, True), (0.118, 0.07, True), (0.0, 0.07)], 10, "topo_esc", ang0=PI / 10)
    disco(m, 0.125, 0.0, "topo_esc", 10, para_cima=False, ang0=PI / 10)
    aro(m, 0.1285, 0.04, 0.1325, 0.085, 10, ang0=PI / 10)
    aro(m, 0.1435, 0.225, 0.1475, 0.27, 10, ang0=PI / 10)
    pts = [(0.155 * math.cos(PI * i / 6), 0.06 * math.sin(PI * i / 6), 0.27 + 0.17 * math.sin(PI * i / 6)) for i in range(7)]
    tubo(m, pts, 0.012, 4, "corda", cima=(0, 1, 0))
    m.info = {"frente": "qualquer", "encaixe": "balde de aduelas com alça de corda (extra); 0,30 m de boca"}


MOVEIS = [   # (nome do nó, função, tipo: chao | tampo | parede | pendurado)
    ("mesa", faz_mesa, "chao"), ("banco", faz_banco, "chao"), ("caneca", faz_caneca, "tampo"),
    ("prato", faz_prato, "tampo"), ("garrafa", faz_garrafa, "tampo"), ("pao", faz_pao, "tampo"),
    ("barrilete", faz_barrilete, "tampo"), ("saco", faz_saco, "chao"), ("caixote", faz_caixote, "chao"),
    ("caixote_baixo", faz_caixote_baixo, "chao"), ("banca_mesa", faz_banca_mesa, "chao"), ("cesto", faz_cesto, "tampo"),
    ("cesto_paes", faz_cesto_paes, "tampo"), ("pote", faz_pote, "tampo"), ("rolo_pano", faz_rolo_pano, "tampo"),
    ("rolo_pano_azul", faz_rolo_pano_azul, "tampo"), ("banca_poste", faz_banca_poste, "chao"),
    ("banca_varal", faz_banca_varal, "pendurado"), ("prateleira", faz_prateleira, "parede"), ("cerca", faz_cerca, "chao"),
    ("cerca_poste", faz_cerca_poste, "chao"), ("braseiro", faz_braseiro, "chao"), ("tocha_parede", faz_tocha_parede, "parede"),
    ("porta", faz_porta, "parede"), ("porta_forte", faz_porta_forte, "parede"), ("placa_caneca", faz_placa_caneca, "parede"),
    ("bau_pequeno", faz_bau_pequeno, "chao"), ("barril_deitado", faz_barril_deitado, "chao"),
    ("estandarte_parede", faz_estandarte_parede, "parede"), ("banquinho", faz_banquinho, "chao"), ("balde", faz_balde, "chao"),
]


def etapa_malha(pasta):
    global DE_FRENTE
    saida = os.path.join(pasta, "kit_cru.glb")
    DE_FRENTE = Matrix.Rotation(PI / 2, 4, "X")   # (x, y, z) local -> (x, -z, y): a frente da chapa olha para -Y
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    mat = bpy.data.materials.new(MATERIAL)
    info = {}
    linhas = []
    for nome, func, tipo in MOVEIS:
        m = Movel(nome)
        func(m)
        lo = Vector((min(v.x for v in m.v), min(v.y for v in m.v), min(v.z for v in m.v)))
        hi = Vector((max(v.x for v in m.v), max(v.y for v in m.v), max(v.z for v in m.v)))
        aviso = ""
        if tipo in ("chao", "tampo") and abs(lo.z) > 0.0015:
            aviso = "  << ERRO: a base não está em z = 0 (%.4f)" % lo.z
        if tipo == "parede" and (hi.y > 0.0015 or hi.y < -0.02):
            aviso = "  << ERRO: não encosta no plano da parede (%.4f)" % hi.y
        mesh = bpy.data.meshes.new(nome)
        mesh.from_pydata([tuple(v) for v in m.v], [], m.f)
        uv = mesh.uv_layers.new(name="UVMap")
        k = 0
        for fi, face in enumerate(m.f):
            for c in range(len(face)):
                uv.data[k].uv = m.uv[fi][c]
                k += 1
        mesh.polygons.foreach_set("use_smooth", m.s)
        mesh.materials.append(mat)
        mesh.update()
        obj = bpy.data.objects.new(nome, mesh)
        bpy.context.scene.collection.objects.link(obj)
        dados = dict(m.info)
        dados["tipo"] = tipo
        info[nome] = dados
        linhas.append("%-18s x %.2f  fundo %.2f  altura %.2f  [x %.3f..%.3f  y %.3f..%.3f  z %.3f..%.3f]  %4d tri%s" % (
            nome, hi.x - lo.x, hi.y - lo.y, hi.z - lo.z, lo.x, hi.x, lo.y, hi.y, lo.z, hi.z, sum(len(f) - 2 for f in m.f), aviso))
    bpy.ops.export_scene.gltf(filepath=saida, export_format="GLB", export_tangents=True, export_yup=True, export_apply=False,
                              export_materials="EXPORT", export_animations=False, export_skins=False, export_morph=False,
                              export_cameras=False, export_lights=False, export_extras=False)
    json.dump(info, open(os.path.join(pasta, "moveis_info.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    return linhas


# ===============================================================================================================
# Etapa "fechar": põe o atlas dentro do GLB, confere e grava o JSON das medidas (Python comum, com Pillow)
# ===============================================================================================================
def etapa_fechar(pasta, saida):
    import io
    from PIL import Image
    raw = open(os.path.join(pasta, "kit_cru.glb"), "rb").read()
    assert raw[:4] == b"glTF", "kit_cru.glb não é um GLB"
    jlen = struct.unpack("<I", raw[12:16])[0]
    doc = json.loads(raw[20:20 + jlen])
    blen = struct.unpack("<I", raw[20 + jlen:24 + jlen])[0]
    blob = raw[28 + jlen:28 + jlen + blen]
    info = json.load(open(os.path.join(pasta, "moveis_info.json"), encoding="utf-8"))

    views = doc["bufferViews"]
    chunks = [blob[v.get("byteOffset", 0):v.get("byteOffset", 0) + v["byteLength"]] for v in views]

    def imagem(nome, formato, mime):
        out = io.BytesIO()
        im = Image.open(os.path.join(pasta, nome)).convert("RGB")
        if formato == "JPEG":
            im.save(out, "JPEG", quality=93, subsampling=0)   # o JPEG do Pillow abre no Godot 4.7; o do Blender, não
        else:
            im.save(out, "PNG", optimize=True)
        views.append({"buffer": 0, "byteLength": 0})
        chunks.append(out.getvalue())
        return {"bufferView": len(views) - 1, "mimeType": mime, "name": "lor_kit_movel_" + os.path.splitext(nome)[0]}

    doc["images"] = [imagem("cor.png", "JPEG", "image/jpeg"), imagem("normal.png", "PNG", "image/png"),
                     imagem("orm.png", "JPEG", "image/jpeg")]
    doc["samplers"] = [{"magFilter": 9729, "minFilter": 9987, "wrapS": 33071, "wrapT": 33071}]
    doc["textures"] = [{"sampler": 0, "source": 0}, {"sampler": 0, "source": 1}, {"sampler": 0, "source": 2}]
    doc["materials"] = [{"name": MATERIAL, "doubleSided": False,
                         "pbrMetallicRoughness": {"baseColorTexture": {"index": 0}, "metallicRoughnessTexture": {"index": 2},
                                                  "metallicFactor": 1.0, "roughnessFactor": 1.0},
                         "normalTexture": {"index": 1, "scale": 1.0}, "occlusionTexture": {"index": 2, "strength": 1.0}}]
    raizes = doc["scenes"][doc.get("scene", 0)]["nodes"]
    moveis = {}
    total = 0
    erros = []
    for i, node in enumerate(doc["nodes"]):
        if "mesh" not in node:
            continue
        nome = node["name"]
        if i not in raizes:
            erros.append("%s não é filho direto da raiz" % nome)
        for chave in ("translation", "rotation", "scale", "matrix"):
            if chave in node and node[chave] not in ([0, 0, 0], [0, 0, 0, 1], [1, 1, 1]):
                erros.append("%s tem %s no nó" % (nome, chave))
        lo, hi, tris = [1e9] * 3, [-1e9] * 3, 0
        for prim in doc["meshes"][node["mesh"]]["primitives"]:
            prim["material"] = 0
            if "TANGENT" not in prim["attributes"]:
                erros.append("%s saiu sem tangentes" % nome)
            a = doc["accessors"][prim["attributes"]["POSITION"]]
            lo = [min(lo[k], a["min"][k]) for k in range(3)]
            hi = [max(hi[k], a["max"][k]) for k in range(3)]
            tris += doc["accessors"][prim["indices"]]["count"] // 3
        total += tris
        dados = {"pegada": [round(hi[0] - lo[0], 3), round(hi[2] - lo[2], 3)], "altura": round(hi[1] - lo[1], 3),
                 "triangulos": tris, "caixa": {"min": [round(v, 3) for v in lo], "max": [round(v, 3) for v in hi]}}
        dados.update(info.get(nome, {}))
        moveis[nome] = dados
    faltam = [n for n in info if n not in moveis]
    if faltam:
        erros.append("faltam no GLB: %s" % ", ".join(faltam))

    body = bytearray()
    for v, data in zip(views, chunks):
        while len(body) % 4:
            body.append(0)
        v["byteOffset"] = len(body)
        v["byteLength"] = len(data)
        body += data
    while len(body) % 4:
        body.append(0)
    doc["buffers"][0]["byteLength"] = len(body)
    text = json.dumps(doc, separators=(",", ":")).encode("utf-8")
    text += b" " * (-len(text) % 4)
    os.makedirs(os.path.dirname(os.path.abspath(saida)), exist_ok=True)
    with open(saida, "wb") as f:
        f.write(b"glTF" + struct.pack("<II", 2, 12 + 8 + len(text) + 8 + len(body)))
        f.write(struct.pack("<I", len(text)) + b"JSON" + text)
        f.write(struct.pack("<I", len(body)) + b"BIN\x00" + bytes(body))

    res = "res://" + os.path.relpath(os.path.abspath(saida), os.path.join(RAIZ, "Client")).replace("\\", "/")
    fogos = {n: {"fogo": d["fogo"]} for n, d in moveis.items() if "fogo" in d}
    fogos["banca_varal"] = {"sombra": False}
    resumo = {
        "versao": 1,
        "arquivo": res,
        "origem": "Gerado por Tools/Lorencia/gerar_moveis.ps1 (decisão #165). Não edite à mão: rode a ferramenta de novo.",
        "convencao": "Um nó por móvel, filho direto da raiz, com a malha na origem. Coordenadas do Godot, em metros: base em y = 0, centro da base em (0, 0), frente para +Z (sul). Os de parede têm a parede no plano z = 0 e saem para +Z. pegada = [x, z]; caixa = cantos da malha; fogo = pontos [x, y, z] no espaço do móvel; tampo = altura em que se pousam objetos.",
        "material": MATERIAL,
        "atlas": {"lado": ATLAS, "texturas": "cor (JPEG), normal (PNG, verde para cima), ORM (JPEG)",
                  "relevo": "calculado pela ferramenta a partir da altura de cada região; não é recorte das peças",
                  "recortes": {n: ORIGEM[n] for n in RECORTES}},
        "kit_para_piloto_json": {"arquivo": res, "modulos": fogos},
        "total_triangulos": total,
        "moveis": moveis,
    }
    json.dump(resumo, open(os.path.splitext(saida)[0] + ".json", "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print("%-18s %6s %6s %6s %6s  %s" % ("móvel", "x", "z", "altura", "tri", "fogo"))
    for n, d in moveis.items():
        print("%-18s %6.2f %6.2f %6.2f %6d  %s" % (n, d["pegada"][0], d["pegada"][1], d["altura"], d["triangulos"], d.get("fogo", "")))
    print("kit: %d móveis, %d triângulos, %d bytes -> %s" % (len(moveis), total, os.path.getsize(saida), saida))
    for e in erros:
        print("ERRO: " + e)
    return not erros


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
    etapa = args[0] if args else ""
    if etapa == "recortes":
        etapa_recortes()
    elif etapa == "atlas":
        etapa_atlas(args[1])
    elif etapa == "malha":
        try:
            texto = "\n".join(etapa_malha(args[1]))
        except Exception:
            import traceback
            texto = "ERRO\n" + traceback.format_exc()
        open(os.path.join(args[1], "malha.relatorio.txt"), "w", encoding="utf-8").write(texto + "\n")
        print(texto)
    elif etapa == "fechar":
        sys.exit(0 if etapa_fechar(args[1], args[2]) else 1)
    else:
        print(__doc__)
