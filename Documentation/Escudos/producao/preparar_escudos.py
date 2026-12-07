# Blender headless: prepara os escudos brutos do Tripo para entrar no jogo.
# uso: blender -b --factory-startup --python preparar_escudos.py -- <tabela_preparo.json> <pasta_bruto> <pasta_saida> [arquivo ...]
#   sem nomes, faz todos os escudos da tabela. Grava <saida>/<arquivo>.glb, <saida>/relatorio_preparo.json e <saida>/FIM.txt.
#   Depois rode, em cada .glb: python Tools/Lorencia/regravar_texturas_glb.py <glb>  (o JPEG gravado pelo Blender 5.3 não
#   abre no Godot 4.7; regravado pelo Pillow abre).
#
# Quadro de saída (GLB, Y para cima, em metros): altura em +Y, largura em X, a FACE DA FRENTE aponta para +Z, origem no
# centro da face de TRÁS (o ponto do verso que encosta no antebraço: meio da largura e da altura, na profundidade do verso
# no miolo do escudo). No Blender isso é: largura X, altura Z, frente para -Y.
#
# Passos, para cada escudo:
#  0. junta as malhas e SOLDA os vértices pela posição antes de qualquer conta (o glTF chega com os vértices repetidos nas
#     costuras de UV; sem soldar, a redução abre a malha e os "pedaços soltos" contados são só costuras). A UV fica por
#     canto de face no Blender: soldar não muda a textura.
#  1. mede o bruto soldado (triângulos, arestas abertas, pedaços) e lista os pedaços (nenhum é apagado: tachas, pontas e
#     pedras costumam ser pedaços separados; o relatório diz o que são, pelo tamanho e por onde aparecem).
#  2. gira para o quadro de saída sem espelhar (a frente da tabela, +X ou -X do bruto, vai para -Y do Blender).
#  3. escala para o tamanho da tabela (altura; nos redondos o diâmetro) e centra na largura e na altura.
#  4. espessura (só no eixo da profundidade; o contorno de frente não muda): 'nenhum', 'uniforme' ou 'dois_niveis'
#     (ver o _leia da tabela). Mapa monotônico: nada atravessa nada.
#  5. origem no centro do verso: meio da largura e da altura; na profundidade, o 10º percentil do verso na metade central.
#  6. reduz para no máximo faces_max triângulos (Decimate de colapso na malha já soldada).
#  7. normais suaves com quebra a 40 graus (depois da redução, para a quebra valer na malha final).
#  8. mede o pronto (medidas, arestas abertas, pedaços, contorno de frente contra o do bruto) e exporta.
import bpy, bmesh, sys, os, json, math
import numpy as np

a = sys.argv[sys.argv.index("--") + 1:]
tab_path, src_dir, out_dir = a[0], a[1], a[2]
so = set(a[3:])
TAB = json.load(open(tab_path, encoding="utf-8"))
PAD = TAB["padrao"]
os.makedirs(out_dir, exist_ok=True)
rel_path = os.path.join(out_dir, "relatorio_preparo.json")
REL = json.load(open(rel_path, encoding="utf-8")) if os.path.exists(rel_path) and so else {}


def r3(x):
    return round(float(x), 3)


def soldar_indices(P):
    eps = np.ptp(P, axis=0).max() * 1e-5
    _, inv = np.unique(np.round(P / eps).astype(np.int64), axis=0, return_inverse=True)
    return inv.ravel()


def uniao(nv, pares):
    pai = np.arange(nv)
    def raiz(i):
        while pai[i] != i:
            pai[i] = pai[pai[i]]; i = pai[i]
        return i
    for x, y in pares:
        rx, ry = raiz(x), raiz(y)
        if rx != ry:
            pai[rx] = ry
    return np.array([raiz(i) for i in range(nv)])


def medir_malha(me):
    """Triângulos, arestas abertas e pedaços, com os vértices soldados pela posição (o critério do crítico)."""
    me.calc_loop_triangles()
    P = np.array([tuple(v.co) for v in me.vertices])
    F = np.array([tuple(t.vertices) for t in me.loop_triangles], dtype=np.int64)
    inv = soldar_indices(P)
    Fw = inv[F]; nv = int(inv.max()) + 1
    roots = uniao(nv, np.vstack([Fw[:, [0, 1]], Fw[:, [1, 2]]]))
    ped = len(np.unique(roots[np.unique(Fw)]))
    E = np.sort(np.vstack([Fw[:, [0, 1]], Fw[:, [1, 2]], Fw[:, [2, 0]]]), axis=1)
    _, ec = np.unique(E, axis=0, return_counts=True)
    return dict(triangulos=int(len(F)), arestas_abertas=int((ec == 1).sum()), pedacos=int(ped))


def silhueta(P2, F, lo, hi, n=320):
    """Rasteriza os triângulos projetados (P2: u, v) numa grade n x n sobre o retângulo lo..hi."""
    g = np.zeros((n, n), bool)
    S = (P2 - lo) / (hi - lo) * n
    T = S[F]
    xs = np.arange(n) + 0.5
    for t in T:
        x0, x1 = int(max(0, np.floor(t[:, 0].min()))), int(min(n, np.ceil(t[:, 0].max())))
        y0, y1 = int(max(0, np.floor(t[:, 1].min()))), int(min(n, np.ceil(t[:, 1].max())))
        if x1 <= x0 or y1 <= y0:
            continue
        X, Y = np.meshgrid(xs[x0:x1], xs[y0:y1])
        (ax, ay), (bx, by), (cx, cy) = t
        d = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy)
        if abs(d) < 1e-12:
            continue
        l1 = ((by - cy) * (X - cx) + (cx - bx) * (Y - cy)) / d
        l2 = ((cy - ay) * (X - cx) + (ax - cx) * (Y - cy)) / d
        dentro = (l1 >= -1e-9) & (l2 >= -1e-9) & (l1 + l2 <= 1 + 1e-9)
        g[y0:y1, x0:x1] |= dentro
    return g


def mapas(U, V, D, lo, hi, n=64):
    """Mapa de altura da frente (maior D) e do verso (menor D) numa grade n x n sobre (u, v)."""
    iu = np.clip(((U - lo[0]) / (hi[0] - lo[0]) * n).astype(int), 0, n - 1)
    iv = np.clip(((V - lo[1]) / (hi[1] - lo[1]) * n).astype(int), 0, n - 1)
    k = iv * n + iu
    fr = np.full(n * n, -np.inf); bk = np.full(n * n, np.inf)
    np.maximum.at(fr, k, D); np.minimum.at(bk, k, D)
    fr[np.isinf(fr)] = np.nan; bk[np.isinf(bk)] = np.nan
    fr = fr.reshape(n, n); bk = bk.reshape(n, n)
    ok = ~np.isnan(fr)
    dist = np.zeros((n, n)); cur = ok.copy(); kk = 0
    while cur.any():
        kk += 1; dist[cur] = kk
        sh = cur.copy()
        sh[1:] &= cur[:-1]; sh[:-1] &= cur[1:]; sh[:, 1:] &= cur[:, :-1]; sh[:, :-1] &= cur[:, 1:]
        cur = sh
    return fr, bk, ok, dist


def preparar(w):
    nome = w["arquivo"]
    rel = dict(nome=w["nome"], grupo=w["grupo"], frente_no_bruto=w["frente"], tamanho_alvo_m=w["tamanho_m"],
               medida=w["medida"])
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=os.path.join(src_dir, nome + ".glb"))
    ms = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    bpy.ops.object.select_all(action='DESELECT')
    for o in ms:
        o.select_set(True)
    bpy.context.view_layer.objects.active = ms[0]
    if len(ms) > 1:
        bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active
    ob.parent = None
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    me = ob.data
    rel["materiais"] = len(me.materials)
    rel["bruto_como_veio"] = medir_malha(me)

    # 0) solda pela posição
    P0 = np.array([tuple(v.co) for v in me.vertices])
    bm = bmesh.new(); bm.from_mesh(me)
    nv0 = len(bm.verts)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=float(np.ptp(P0, axis=0).max() * 1e-5))
    rel["vertices_soldados"] = nv0 - len(bm.verts)
    bm.to_mesh(me); bm.free()
    if me.has_custom_normals:
        bpy.ops.mesh.customdata_custom_splitnormals_clear()
    rel["bruto_soldado"] = medir_malha(me)

    # 2) gira para o quadro de saída: u = largura (direita de quem olha a frente), v = altura, d = profundidade (frente +)
    P = np.array([tuple(v.co) for v in me.vertices])
    if w["frente"] == "+X":
        U, V, D = P[:, 1].copy(), P[:, 2].copy(), P[:, 0].copy()
    else:
        U, V, D = -P[:, 1], P[:, 2].copy(), -P[:, 0]
    # 3) escala e centro
    alt, larg = np.ptp(V), np.ptp(U)
    base = max(alt, larg) if w["medida"] == "diametro" else alt
    s = w["tamanho_m"] / base
    U = (U - (U.max() + U.min()) / 2) * s
    V = (V - (V.max() + V.min()) / 2) * s
    D = (D - D.min()) * s
    H = np.ptp(V); W_ = np.ptp(U); Dm = w["tamanho_m"]   # Dm: a medida de referência (altura ou diâmetro)
    rel["espessura_bruto_sobre_medida"] = r3(np.ptp(D) / Dm)

    # 1) pedaços do bruto soldado: tamanho e por onde aparecem (frente/verso pelos mapas de altura de 128 células)
    me.calc_loop_triangles()
    F = np.array([tuple(t.vertices) for t in me.loop_triangles], dtype=np.int64)
    Ed = np.array([tuple(e.vertices) for e in me.edges], dtype=np.int64)
    roots = uniao(len(P), Ed)
    _, ilha = np.unique(roots, return_inverse=True)
    n = 128
    lo2, hi2 = np.array([U.min(), V.min()]), np.array([U.max(), V.max()])
    iu = np.clip(((U - lo2[0]) / (hi2[0] - lo2[0]) * n).astype(int), 0, n - 1)
    iv = np.clip(((V - lo2[1]) / (hi2[1] - lo2[1]) * n).astype(int), 0, n - 1)
    k = iv * n + iu
    fr = np.full(n * n, -np.inf); bk = np.full(n * n, np.inf)
    np.maximum.at(fr, k, D); np.minimum.at(bk, k, D)
    vis_f = np.zeros(ilha.max() + 1, int); vis_b = np.zeros(ilha.max() + 1, int)
    np.add.at(vis_f, ilha[D >= fr[k] - 1e-9], 1); np.add.at(vis_b, ilha[D <= bk[k] + 1e-9], 1)
    nver = np.bincount(ilha)
    ped = []
    for i in np.argsort(-nver):
        m = ilha == i
        ped.append(dict(vertices=int(nver[i]), largura_cm=round(float(np.ptp(U[m]) * 100), 1),
                        altura_cm=round(float(np.ptp(V[m]) * 100), 1), prof_cm=round(float(np.ptp(D[m]) * 100), 1),
                        centro_uv_cm=[round(float(U[m].mean() * 100), 1), round(float(V[m].mean() * 100), 1)],
                        celulas_visiveis_frente=int(vis_f[i]), celulas_visiveis_verso=int(vis_b[i])))
    rel["pedacos_bruto_soldado_lista"] = ped[:40]
    rel["pedacos_escondidos_frente_e_verso"] = int(sum(1 for p in ped if p["celulas_visiveis_frente"] == 0 and p["celulas_visiveis_verso"] == 0))

    # silhueta de frente do bruto (antes de mexer na espessura e de reduzir), no quadro final
    marg = 0.02
    slo, shi = lo2 - marg, hi2 + marg
    sil_bruto = silhueta(np.stack([U, V], 1), F, slo, shi)

    # 4) espessura
    E = w["espessura"]; modo = E["modo"]
    limite = E.get("limite", PAD["limite_relevo"] if E.get("tipo") == "relevo" else PAD["limite_liso"])
    frm, bkm, ok, dist = mapas(U, V, D, lo2, hi2)
    borda = ok & (dist <= 2); dentro = ok & (dist >= 5)
    niv = dict(verso_miolo=r3(np.nanmedian(bkm[dentro]) / Dm), campo_frente_p10=r3(np.nanpercentile(frm[dentro], 10) / Dm),
               borda_frente_p50=r3(np.nanmedian(frm[borda]) / Dm), borda_verso_p50=r3(np.nanmedian(bkm[borda]) / Dm),
               frente_max=r3(np.nanmax(frm) / Dm))
    rel["niveis_bruto_sobre_medida"] = niv
    rel["borda_bruto_sobre_medida"] = r3(np.nanmedian(frm[borda] - bkm[borda]) / Dm)
    if modo == "nenhum":
        fb = ff = 1.0; S = None
    elif modo == "uniforme":
        fb = ff = min(1.0, limite * Dm / np.ptp(D)); S = None
        D = (D - D.min()) * fb
    else:
        S = min(np.nanmedian(frm[borda]), np.nanpercentile(frm[dentro], 10)) - PAD["folga_S"] * Dm
        ff = E["fator_relevo"]
        if "borda_alvo" in E:
            # borda depois = (min(F,S) - B) * fb + max(0, F - S) * ff, com F e B as medianas da frente e do verso na borda
            Fb, Bb = np.nanmedian(frm[borda]), np.nanmedian(bkm[borda])
            fb = (E["borda_alvo"] * Dm - max(0.0, Fb - S) * ff) / (min(Fb, S) - Bb)
        else:
            fb = (limite * Dm - (D.max() - S) * ff) / (S - D.min())
        fb = float(np.clip(fb, 0.02, 1.0))
        rel["nivel_S_sobre_medida"] = r3(S / Dm)
        D = np.where(D < S, S + (D - S) * fb, S + (D - S) * ff)
    rel["fator_espessura_corpo"] = r3(fb); rel["fator_espessura_relevo"] = r3(ff); rel["modo_espessura"] = modo
    rel["limite_espessura_sobre_altura"] = limite

    # 5) origem: verso no miolo (células a menos de 15% da largura e da altura do centro)
    frm, bkm, ok, dist = mapas(U, V, D, lo2, hi2)
    bd = ok & (dist <= 2)
    rel["borda_antes_de_reduzir_sobre_medida"] = r3(np.nanmedian(frm[bd] - bkm[bd]) / Dm)
    n64 = frm.shape[0]
    cu = (np.arange(n64) + 0.5) / n64 * (hi2[0] - lo2[0]) + lo2[0]
    cv = (np.arange(n64) + 0.5) / n64 * (hi2[1] - lo2[1]) + lo2[1]
    CU, CV = np.meshgrid(cu, cv)
    # o antebraço encosta no que está mais atrás na metade central do escudo (metade da largura x metade da altura); o
    # 10º percentil em vez do mínimo para uma alça fina não puxar a origem para trás; uma concavidade estreita atrás de
    # uma cúpula (escudo 02) também não puxa para a frente.
    miolo = ok & (np.abs(CU) < 0.25 * W_) & (np.abs(CV) < 0.25 * H)
    d0 = float(np.nanpercentile(bkm[miolo], 10))
    rel["verso_no_centro_exato_a_frente_da_origem_cm"] = round(float((np.nanmedian(bkm[ok & (np.abs(CU) < 0.05 * W_) & (np.abs(CV) < 0.05 * H)]) - d0) * 100), 1)
    rel["verso_atras_da_origem_cm"] = round(float((d0 - D.min()) * 100), 1)   # o que passa para trás do verso (alças etc.)
    D = D - d0
    # Blender: X = u, Y = -d, Z = v  (o exportador com Y para cima grava glTF (u, v, d))
    for vv, x, y, z in zip(me.vertices, U, -D, V):
        vv.co = (x, y, z)
    me.update()

    # 6) reduzir
    alvo = PAD["faces_max"]
    for tent in range(4):
        me.calc_loop_triangles()
        nt = len(me.loop_triangles)
        if nt <= alvo:
            break
        md = ob.modifiers.new("d", 'DECIMATE'); md.ratio = (alvo - 60) / nt
        bpy.ops.object.modifier_apply(modifier=md.name)
    # 7) normais
    bpy.ops.object.shade_smooth_by_angle(angle=math.radians(PAD["angulo_suave_graus"]))

    # 8) medir o pronto
    rel["pronto"] = medir_malha(ob.data)
    P = np.array([tuple(v.co) for v in ob.data.vertices])
    U2, D2, V2 = P[:, 0], -P[:, 1], P[:, 2]
    rel["altura_m"] = r3(np.ptp(V2)); rel["largura_m"] = r3(np.ptp(U2)); rel["espessura_m"] = r3(np.ptp(D2))
    rel["espessura_sobre_altura"] = r3(np.ptp(D2) / np.ptp(V2))
    rel["frente_a_frente_da_origem_m"] = r3(D2.max()); rel["verso_atras_da_origem_m"] = r3(-D2.min())
    frm2, bkm2, ok2, dist2 = mapas(U2, V2, D2, lo2, hi2, n=24)    # malha reduzida: grade grossa, senão a célula tem 1 vértice
    b2 = ok2 & (dist2 <= 1)
    rel["borda_m"] = r3(np.nanmedian(frm2[b2] - bkm2[b2])); rel["borda_sobre_medida"] = r3(np.nanmedian(frm2[b2] - bkm2[b2]) / Dm)
    ob.data.calc_loop_triangles()
    F2 = np.array([tuple(t.vertices) for t in ob.data.loop_triangles], dtype=np.int64)
    sil_pronto = silhueta(np.stack([U2, V2], 1), F2, slo, shi)
    inter = (sil_bruto & sil_pronto).sum(); uni = (sil_bruto | sil_pronto).sum()
    rel["contorno_frente_iou"] = round(float(inter / uni), 4)
    rel["contorno_so_no_bruto_px"] = int((sil_bruto & ~sil_pronto).sum())
    rel["contorno_so_no_pronto_px"] = int((sil_pronto & ~sil_bruto).sum())
    rel["contorno_px_por_cm"] = round(float(320 / ((shi - slo).max() * 100)), 2)
    rel["materiais_pronto"] = len(ob.data.materials)
    ob.name = "Escudo"; ob.data.name = "Escudo"
    bpy.ops.export_scene.gltf(filepath=os.path.join(out_dir, nome + ".glb"), export_format="GLB", export_yup=True,
                              export_apply=True, export_image_format="AUTO")
    return rel, sil_bruto, sil_pronto


for w in TAB["escudos"]:
    if so and w["arquivo"] not in so:
        continue
    try:
        r, sb, sp = preparar(w)
        REL[w["arquivo"]] = r
        if os.environ.get("ESCUDOS_SILHUETAS"):
            np.savez_compressed(os.path.join(os.environ["ESCUDOS_SILHUETAS"], w["arquivo"] + "_sil.npz"), b=sb, p=sp)
    except Exception:
        import traceback
        REL[w["arquivo"]] = dict(erro=traceback.format_exc())
    open(rel_path, "w", encoding="utf-8").write(json.dumps(REL, indent=1, ensure_ascii=False))
open(os.path.join(os.environ.get("ESCUDOS_SILHUETAS", out_dir), "FIM.txt"), "w").write("ok")
