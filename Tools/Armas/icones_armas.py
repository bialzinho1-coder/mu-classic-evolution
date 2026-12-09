# -*- coding: utf-8 -*-
"""Icones da mochila das armas e escudos que tem modelo 3D no heroi (decisao #190), feitos do PROPRIO modelo do item.

Sem arte nova: cada icone e um render do .glb que Client/Assets/Models/Armas/aparencia.json liga ao item.

  1) dentro do Blender, sem janela, UM item por vez (o Blender da loja so abre pelo lancador):
       Start-Process blender-launcher.exe -ArgumentList '-b','--factory-startup','--python',
         'Tools/Armas/icones_armas.py','--','render','<id>','<pasta de trabalho>' -Wait -WindowStyle Hidden
     grava <pasta>/bruto_<id>.png (fundo transparente, 2x o tamanho final) e <pasta>/bruto_<id>.txt (log).
  2) fora do Blender (python comum):
       python Tools/Armas/icones_armas.py compor <pasta de trabalho>   -> Client/Assets/Icons/item_<id>.png
       python Tools/Armas/icones_armas.py importar                     -> .png.import + .godot/imported/*.ctex (sem editor)
       python Tools/Armas/icones_armas.py folha  <saida.png>           -> folha de contato no fundo da mochila

Tamanho final igual aos icones que ja existem: 96 pixels por celula (espada 1x3 = 96x288, machado 2x3 = 192x288,
escudo 2x2 = 192x192). A mochila desenha o icone com KeepAspectCentered no retangulo do item (InventoryWindow.ItemView),
por isso cada icone sai na proporcao exata do retangulo e o objeto ocupa o quadro com uma margem pequena.

Itens que dividem modelo (25/26, 3000/3010, 3002/3008; ligacao provisoria): o segundo de cada par sai com o metal
num tom levemente diferente (TINTA abaixo), para o Diretor distinguir na mochila. O modelo e o mesmo.
"""
import json
import os
import sys

RAIZ = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
CLIENTE = os.path.join(RAIZ, "Client")
APARENCIA = os.path.join(CLIENTE, "Assets", "Models", "Armas", "aparencia.json")
ICONES = os.path.join(CLIENTE, "Assets", "Icons")
PX = 96          # pixels por celula no arquivo final (igual a sword.png, shield.png, item_2.png)
ESCALA = 2       # render a 2x e reduz no fim

# id -> (nome do item, celulas largura x altura). Nomes: ItemCatalog.cs e WingShieldRules.cs; tamanho: ItemCatalog.SizeOf.
ITENS = {
    901: ("Lâmina do Recruta", 1, 3), 902: ("Espada Longa Temperada", 1, 3), 903: ("Lâmina do Cavaleiro Negro", 1, 3),
    904: ("Espada Soberana das Trevas", 1, 3), 25: ("Lança Leve", 1, 3), 26: ("Lança", 1, 3), 27: ("Lança do Dragão", 1, 3),
    45: ("Machado do Dragão do Caos", 2, 3),
    15: ("Escudo de Ferro", 2, 2), 3000: ("Escudo Pequeno", 2, 2), 3001: ("Escudo de Chifre", 2, 2), 3002: ("Escudo Pipa", 2, 2),
    3004: ("Broquel", 2, 2), 3005: ("Escudo do Matador de Dragões", 2, 2), 3006: ("Escudo de Caveira", 2, 2),
    3007: ("Escudo Espinhoso", 2, 2), 3008: ("Escudo Torre", 2, 2), 3009: ("Escudo de Placas", 2, 2),
    3010: ("Escudo Redondo Grande", 2, 2), 3011: ("Escudo da Serpente", 2, 2), 3012: ("Escudo de Bronze", 2, 2),
    3013: ("Escudo do Dragão", 2, 2),
}
ORDEM = [901, 902, 903, 904, 25, 26, 27, 45, 15, 3000, 3001, 3002, 3004, 3005, 3006, 3007, 3008, 3009, 3010, 3011, 3012, 3013]

# Segundo item de cada par que divide modelo: multiplicador RGB do metal (bronze quente, discreto).
TINTA = {26: (1.10, 0.94, 0.72), 3010: (1.10, 0.94, 0.72), 3008: (1.10, 0.94, 0.72)}
# Escudo Pequeno x Redondo Grande (mesmo modelo): o pequeno ocupa um pouco menos do quadro.
OCUPA = {3000: 0.84}
VIRAR = {904, 45}    # armas cuja ponta sairia para baixo com a regra geral (conferido nos renders de 2026-12-09)


def tabela():
    d = json.load(open(APARENCIA, encoding="utf-8"))
    out = {}
    for grupo, tipo in (("armas", "arma"), ("escudos", "escudo")):
        for k, v in d[grupo].items():
            out[int(k)] = (tipo, os.path.join(CLIENTE, v["modelo"].replace("res://", "").replace("/", os.sep)))
    return out


# ------------------------------------------------------------------------------------------------- Blender
def render(item, pasta):
    import bpy
    import numpy as np
    from mathutils import Matrix, Vector

    tipo, glb = tabela()[item]
    _, cw, ch = ITENS[item]
    rx, ry = cw * PX * ESCALA, ch * PX * ESCALA
    log = open(os.path.join(pasta, "bruto_%d.txt" % item), "w", encoding="utf-8")
    log.write("item %d %s %s\n" % (item, tipo, os.path.basename(glb)))

    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=glb)
    sc = bpy.context.scene
    dg = bpy.context.evaluated_depsgraph_get()
    pts = []
    for o in sc.objects:
        if o.type != 'MESH':
            continue
        me = o.evaluated_get(dg).to_mesh()
        P = np.array([tuple(v.co) for v in me.vertices], dtype=np.float64)
        M = np.array(o.matrix_world)
        pts.append(P @ M[:3, :3].T + M[:3, 3])
    P = np.vstack(pts)

    if tipo == "arma":
        # eixos principais: o comprido vira o "para cima" do icone; olha-se pelo eixo fino (lamina de chapa).
        c = P.mean(axis=0)
        _, _, vt = np.linalg.svd(P - c, full_matrices=False)
        longo, fino = vt[0], vt[2]
        # no quadro da espada do heroi a lamina sai para o lado mais CURTO a partir da origem do arquivo
        # (conferido no render da 901); VIRAR corrige um item que fuja disso
        s = P @ longo
        if (abs(s.min()) < abs(s.max())) != (item in VIRAR):
            longo = -longo
        up = Vector(tuple(longo)); z = Vector(tuple(fino))
        if z.dot(Vector((0, -1, 0))) < 0 and abs(z.y) > 0.3:
            z = -z
    else:
        # escudo pronto: frente para -Y do Blender (Documentation/Escudos/producao/fotos_escudos.py --pronto)
        up = Vector((0, 0, 1)); z = Vector((0, -1, 0))
    x = up.cross(z).normalized(); y = z.cross(x).normalized()
    # camera ortografica no centro do volume, quadro justo com margem
    X = P @ np.array(tuple(x)); Y = P @ np.array(tuple(y)); Z = P @ np.array(tuple(z))
    cx, cy = (X.min() + X.max()) / 2, (Y.min() + Y.max()) / 2
    ex, ey = X.max() - X.min(), Y.max() - Y.min()
    m = max(rx, ry)
    ocupa = OCUPA.get(item, 1.0) * (0.90 if tipo == "arma" else 0.92)
    orto = max(ex * m / rx, ey * m / ry) / ocupa

    cd = bpy.data.cameras.new("c"); cd.type = 'ORTHO'; cd.ortho_scale = orto; cd.clip_end = 1000
    cam = bpy.data.objects.new("c", cd); sc.collection.objects.link(cam); sc.camera = cam
    mt = Matrix((x, y, z)).transposed().to_4x4()
    mt.translation = x * cx + y * cy + z * (Z.max() + 10)
    cam.matrix_world = mt

    sc.render.engine = 'BLENDER_WORKBENCH'
    sh = sc.display.shading
    sh.light = 'STUDIO'; sh.color_type = 'TEXTURE'; sh.show_shadows = False
    sh.show_cavity = True; sh.cavity_type = 'BOTH'; sh.show_specular_highlight = True
    sc.view_settings.view_transform = 'Standard'
    sc.render.film_transparent = True
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = rx, ry, 100
    sc.render.image_settings.file_format = 'PNG'; sc.render.image_settings.color_mode = 'RGBA'
    sc.render.filepath = os.path.join(pasta, "bruto_%d.png" % item)
    bpy.ops.render.render(write_still=True)
    log.write("vertices %d  extensao %.3f x %.3f  orto %.3f\nOK\n" % (len(P), ex, ey, orto))
    log.close()


# ------------------------------------------------------------------------------------------------- fora do Blender
def compor(pasta):
    from PIL import Image, ImageChops, ImageEnhance, ImageFilter
    for item in ORDEM:
        _, cw, ch = ITENS[item]
        im = Image.open(os.path.join(pasta, "bruto_%d.png" % item)).convert("RGBA")
        r, g, b, a = im.split()
        rgb = Image.merge("RGB", (r, g, b))
        rgb = ImageEnhance.Brightness(rgb).enhance(1.12)
        rgb = ImageEnhance.Contrast(rgb).enhance(1.10)
        if item in TINTA:
            t = TINTA[item]
            rgb = Image.merge("RGB", [c.point(lambda v, k=k: min(255, int(v * k))) for c, k in zip(rgb.split(), t)])
        # contorno claro e fino (2 px no render 2x = 1 px no final) para a silhueta nao sumir no fundo escuro
        borda = ImageChops.subtract(a.filter(ImageFilter.MaxFilter(5)), a).point(lambda v: int(v * 0.55))
        claro = Image.new("RGBA", im.size, (236, 214, 160, 0)); claro.putalpha(borda)
        corpo = Image.merge("RGBA", (*rgb.split(), a))
        out = Image.alpha_composite(claro, corpo)
        out = out.resize((cw * PX, ch * PX), Image.LANCZOS)
        out.save(os.path.join(ICONES, "item_%d.png" % item))
        print("item_%d.png" % item, out.size)


IMPORT = """[remap]

importer="texture"
type="CompressedTexture2D"
uid="{uid}"
path="res://.godot/imported/{nome}-{h}.ctex"
metadata={{
"vram_texture": false
}}

[deps]

source_file="res://Assets/Icons/{nome}"
dest_files=["res://.godot/imported/{nome}-{h}.ctex"]

[params]

compress/mode=0
compress/high_quality=false
compress/lossy_quality=0.7
compress/uastc_level=0
compress/rdo_quality_loss=0.0
compress/hdr_compression=1
compress/normal_map=0
compress/channel_pack=0
mipmaps/generate=false
mipmaps/limit=-1
roughness/mode=0
roughness/src_normal=""
process/channel_remap/red=0
process/channel_remap/green=1
process/channel_remap/blue=2
process/channel_remap/alpha=3
process/fix_alpha_border=true
process/premult_alpha=false
process/normal_map_invert_y=false
process/hdr_as_srgb=false
process/hdr_clamp_exposure=false
process/size_limit=0
detect_3d/compress_to=1
"""


def importar():
    """Faz, sem o editor, o que o importador de textura do Godot faria com as mesmas opcoes dos icones que ja existem
    (item_2.png.import: sem perda, sem mipmap): grava Icons/item_<id>.png.import e .godot/imported/<...>.ctex
    (cabecalho GST2 + imagem WebP sem perda, o mesmo formato do item_2 importado pelo editor). Nao grava o .md5:
    quando o editor abrir, ele mesmo reimporta e deixa os arquivos no formato dele."""
    import hashlib
    import io
    import random
    import struct
    from PIL import Image, ImageFilter
    dest = os.path.join(CLIENTE, ".godot", "imported")
    for item in ORDEM:
        nome = "item_%d.png" % item
        im = Image.open(os.path.join(ICONES, nome)).convert("RGBA")
        # fix_alpha_border: pixel transparente recebe a cor do vizinho opaco (sem franja escura ao reduzir)
        a = im.split()[3]
        pre = Image.composite(im, Image.new("RGBA", im.size, (0, 0, 0, 0)), a)
        soma = pre.filter(ImageFilter.GaussianBlur(3)); pa = soma.split()[3]
        cheio = Image.eval(pa, lambda v: 255 if v else 0)
        rgb = Image.merge("RGB", soma.split()[:3])
        # divide pelo alfa borrado (desfaz a pre-multiplicacao)
        px, pp = rgb.load(), pa.load()
        for yy in range(im.height):
            for xx in range(im.width):
                v = pp[xx, yy]
                if v:
                    r_, g_, b_ = px[xx, yy]
                    px[xx, yy] = (min(255, r_ * 255 // v), min(255, g_ * 255 // v), min(255, b_ * 255 // v))
        borda = Image.merge("RGBA", (*rgb.split(), Image.new("L", im.size, 0)))
        fora = Image.eval(a, lambda v: 255 if v == 0 else 0)
        fora = Image.composite(fora, Image.new("L", im.size, 0), cheio)
        final = Image.composite(borda, im, fora)
        buf = io.BytesIO(); final.save(buf, format="WEBP", lossless=True, quality=100, exact=True)
        webp = buf.getvalue()
        w, h = im.size
        ctex = (b"GST2" + struct.pack("<IIIIiIII", 1, w, h, 0x0D000000, -1, 0, 0, 0)
                + struct.pack("<IHHII", 2, w, h, 0, 5) + struct.pack("<I", len(webp)) + webp)
        hsh = hashlib.md5(("res://Assets/Icons/" + nome).encode()).hexdigest()
        open(os.path.join(dest, "%s-%s.ctex" % (nome, hsh)), "wb").write(ctex)
        imp = os.path.join(ICONES, nome + ".import")
        uid = None
        if os.path.exists(imp):    # mantem o uid se ja houver
            for ln in open(imp, encoding="utf-8"):
                if ln.startswith("uid="):
                    uid = ln.split('"')[1]
        if not uid:
            n = random.getrandbits(63); t = ""
            while True:
                c = n % 36; t = (chr(97 + c) if c < 26 else chr(48 + c - 26)) + t; n //= 36
                if not n:
                    break
            uid = "uid://" + t
        open(imp, "w", encoding="utf-8", newline="\n").write(IMPORT.format(uid=uid, nome=nome, h=hsh))
        print(nome, len(ctex), uid)


def folha(saida):
    from PIL import Image, ImageDraw, ImageFont
    fonte = lambda t: ImageFont.truetype("C:/Windows/Fonts/arialbd.ttf", t)
    fundo = (20, 17, 16); celA = (13, 11, 10); celB = (17, 15, 13); linha = (70, 58, 34); quadro = (31, 26, 33)
    CEL_JOGO = 34; CEL_GRANDE = 72
    col_w = 300; lin_h = 3 * CEL_GRANDE + 44
    cols = 6
    linhas = (len(ORDEM) + cols - 1) // cols
    W = cols * col_w + 20; H = 70 + linhas * lin_h
    img = Image.new("RGB", (W, H), fundo); d = ImageDraw.Draw(img)
    d.text((14, 12), "Ícones das armas e escudos com modelo 3D (decisão #190) — à esquerda no tamanho da mochila (34 px/célula), à direita ampliado (72 px/célula)", font=fonte(15), fill=(230, 210, 160))
    d.text((14, 38), "* mesmo modelo do item anterior; muda só o tom do metal no ícone (ligação item→modelo provisória)", font=fonte(13), fill=(170, 160, 140))

    def grade(x0, y0, cw, ch, cel, ic):
        for r in range(ch):
            for c in range(cw):
                x, y = x0 + c * cel, y0 + r * cel
                d.rectangle([x, y, x + cel - 1, y + cel - 1], fill=celA if (r + c) % 2 == 0 else celB, outline=linha)
        w, h = cw * cel, ch * cel
        d.rectangle([x0 + 1, y0 + 1, x0 + w - 2, y0 + h - 2], fill=quadro, outline=(118, 96, 52))
        alvo = ic.resize((w - 4, h - 4), Image.LANCZOS)
        img.paste(alvo, (x0 + 2, y0 + 2), alvo)

    for i, item in enumerate(ORDEM):
        nome, cw, ch = ITENS[item]
        ic = Image.open(os.path.join(ICONES, "item_%d.png" % item)).convert("RGBA")
        X = 10 + (i % cols) * col_w; Y = 70 + (i // cols) * lin_h
        marca = " *" if item in TINTA else ""
        d.text((X + 4, Y), "%d%s" % (item, marca), font=fonte(15), fill=(240, 220, 150))
        d.text((X + 4, Y + 18), nome, font=fonte(12), fill=(215, 205, 185))
        grade(X + 4, Y + 40, cw, ch, CEL_JOGO, ic)
        grade(X + 4 + cw * CEL_JOGO + 16, Y + 40, cw, ch, CEL_GRANDE, ic)
    os.makedirs(os.path.dirname(saida), exist_ok=True)
    img.save(saida)
    print(saida, img.size)


if __name__ == "__main__":
    a = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
    if a[0] == "render":
        try:
            render(int(a[1]), a[2])
        except Exception as e:
            import traceback
            open(os.path.join(a[2], "bruto_%s.txt" % a[1]), "a", encoding="utf-8").write("ERRO\n" + traceback.format_exc())
    elif a[0] == "compor":
        compor(a[1])
    elif a[0] == "importar":
        importar()
    elif a[0] == "folha":
        folha(a[1])
