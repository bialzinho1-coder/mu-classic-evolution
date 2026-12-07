# Blender headless: prepara as armas brutas do Tripo para a mão do herói (todas as famílias).
#   generaliza Documentation/Armas/testes_tripo/2026-12-07/limpar_arma.py (que só servia para espadas).
# uso: blender -b --factory-startup --python preparar_armas.py -- <tabela_preparo.json> <pasta_bruto> <pasta_saida> [arquivo ...]
#   sem nomes, faz todas as armas da tabela. Grava <saida>/<arquivo>.glb, <saida>/relatorio_preparo.json e <saida>/FIM.txt.
#   Depois rode, em cada .glb: python Tools/Lorencia/regravar_texturas_glb.py <glb>  e  python escurecer_glb.py <glb> <fator>.
#
# Quadro de saída (o mesmo da malha Weapon_Sword do hero_knight.glb): comprimento em Y (cabo/pomo em -Y, ponta em +Y),
# largura em Z, espessura em X; o MEIO DA MÃO fica em y = -0.40; 1 unidade = 0,95 m no jogo (0,528 x 1,8).
#
# Passos, para cada arma:
#  0. SOLDA os vértices pela posição (costuras de UV do glTF) antes de tudo; sem isso o Decimate rasgava a malha
#     (revisão de 2026-12-07: 1960 a 3218 bordas abertas e até 12 pedaços por arma). Normais: suaves, quebra a 40 graus.
#  1. junta as malhas e tira os pedaços soltos pequenos (ilhas com menos de 60 vértices).
#  2. endireita pelos eixos próprios (PCA). Nas armas de cabo (machado, maça, haste, foice) corrige o eixo pela linha
#     do cabo (os meios das fatias estreitas), porque a cabeça pesada de um lado entorta o eixo da PCA.
#  3. qual ponta é o cabo: a mais estreita (faixas de 8-22% contra 78-92%); 'inverter' na tabela troca.
#  4. onde a mão pega: espada = meio do punho achado entre o pomo e a guarda (ou o número da tabela, quando o achado
#     erra); as outras = fração do comprimento a partir da ponta do cabo ('pegada' na tabela). O cabo é centrado nesse ponto.
#  5. machado, foice, haste: vira a cabeça para o lado pedido ('lado' na tabela; 0 = como veio).
#  6. comprimento total = comprimento_m da tabela.
#  7. afina a lâmina: espada = só a lâmina, com a rampa começando 25% da lâmina acima da guarda (a guarda e o enfeite
#     ficam com a espessura do bruto); machado/foice/haste = só o que está longe do cabo na cabeça
#     (a gola e o cabo não mudam). Só afina, nunca engrossa.
#  8. reduz para 'faces' (padrão 4000) e exporta.
import bpy, bmesh, sys, os, json
import numpy as np

a = sys.argv[sys.argv.index("--") + 1:]
tab_path, src_dir, out_dir = a[0], a[1], a[2]
so = set(a[3:])
TAB = json.load(open(tab_path, encoding="utf-8"))
PAD = TAB["padrao"]
UN = 0.5277771950702763 * 1.8          # metros por unidade local da arma
PUNHO_Y = -0.40
os.makedirs(out_dir, exist_ok=True)
rel_path = os.path.join(out_dir, "relatorio_preparo.json")
REL = json.load(open(rel_path, encoding="utf-8")) if os.path.exists(rel_path) and so else {}


def smooth(x):
    x = np.clip(x, 0, 1)
    return x * x * (3 - 2 * x)


def rot_para_z(d):
    """Matriz que leva o vetor d para (0,0,1)."""
    d = d / np.linalg.norm(d)
    z = np.array([0.0, 0.0, 1.0])
    v = np.cross(d, z); s = np.linalg.norm(v); c = float(d @ z)
    if s < 1e-9:
        return np.eye(3)
    K = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]])
    return np.eye(3) + K + K @ K * ((1 - c) / (s * s))


def fatias(Q, n=50):
    z0 = Q[:, 2].min(); L = np.ptp(Q[:, 2]); t = (Q[:, 2] - z0) / L
    out = []
    for i in range(n):
        lo, hi = i / n, (i + 1) / n
        m = (t >= lo) & (t < hi if i < n - 1 else t <= hi)
        if m.sum() > 5:
            out.append(dict(t=(lo + hi) / 2, z=z0 + (lo + hi) / 2 * L, w=np.ptp(Q[m, 1]), e=np.ptp(Q[m, 0]),
                            my=(Q[m, 1].max() + Q[m, 1].min()) / 2, mx=(Q[m, 0].max() + Q[m, 0].min()) / 2))
    return out


def medir_malha(me):
    """Bordas abertas e pedaços com os vértices soldados pela posição (o mesmo critério da medição do crítico)."""
    me.calc_loop_triangles()
    P = np.array([tuple(v.co) for v in me.vertices])
    F = np.array([tuple(t.vertices) for t in me.loop_triangles], dtype=np.int64)
    eps = np.ptp(P, axis=0).max() * 1e-5
    _, inv = np.unique(np.round(P / eps).astype(np.int64), axis=0, return_inverse=True); inv = inv.ravel()
    Fw = inv[F]; nv = int(inv.max()) + 1
    pai = np.arange(nv)
    def raiz(i):
        while pai[i] != i:
            pai[i] = pai[pai[i]]; i = pai[i]
        return i
    for a_, b_, c_ in Fw:
        for x, y in ((a_, b_), (b_, c_)):
            rx, ry = raiz(x), raiz(y)
            if rx != ry:
                pai[rx] = ry
    roots = np.array([raiz(i) for i in range(nv)])
    ped = len(np.unique(roots[np.unique(Fw)]))
    E = np.sort(np.vstack([Fw[:, [0, 1]], Fw[:, [1, 2]], Fw[:, [2, 0]]]), axis=1)
    _, ec = np.unique(E, axis=0, return_counts=True)
    return int((ec == 1).sum()), int(ped)


def espessura_faixa(Q, tt, lo, hi):
    """Maior espessura (eixo X, em cm na escala final) entre as frações lo..hi do comprimento, em fatias de 1%."""
    mx = 0.0
    for a_ in np.arange(lo, hi, 0.01):
        m = (tt >= a_) & (tt < a_ + 0.01)
        if m.sum() > 3:
            mx = max(mx, float(np.ptp(Q[m, 0])))
    return round(mx * UN * 100, 1)


def preparar(w):
    nome = w["arquivo"]; fam = w["familia"]
    comp_m = w["comprimento_m"]; alvo = w.get("faces", PAD["faces"])
    rel = dict(arma=w["arma"], codigo=w["codigo"], familia=fam, maos=w["maos"])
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
    rel["faces_antes"] = len(me.polygons)

    # 0) solda os vértices pela posição ANTES de qualquer mudança (o glTF chega com os vértices repetidos nas costuras de
    #    UV; sem soldar, o Decimate reduz cada lado da costura sozinho e a malha rasga). A UV fica por canto de face no
    #    Blender, então soldar não muda a textura. As normais importadas são trocadas por normais suaves com quebra por
    #    ângulo, porque as normais por canto não sobrevivem à redução.
    rel["bordas_abertas_bruto"], rel["pedacos_bruto"] = medir_malha(me)
    P0 = np.array([tuple(v.co) for v in me.vertices])
    bm = bmesh.new(); bm.from_mesh(me)
    nv0 = len(bm.verts)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=float(np.ptp(P0, axis=0).max() * 1e-5))
    rel["vertices_soldados"] = nv0 - len(bm.verts)
    bm.to_mesh(me); bm.free()
    if me.has_custom_normals:
        bpy.ops.mesh.customdata_custom_splitnormals_clear()
    bpy.ops.object.shade_smooth_by_angle(angle=np.radians(PAD.get("angulo_suave_graus", 40)))

    # 1) pedaços soltos pequenos (vértices soldados pela posição só para achar as ilhas)
    bm = bmesh.new(); bm.from_mesh(me); bm.verts.ensure_lookup_table()
    P = np.array([tuple(v.co) for v in bm.verts])
    eps = np.ptp(P, axis=0).max() * 1e-5
    chave = {}
    pai = list(range(len(P)))
    def raiz(i):
        while pai[i] != i:
            pai[i] = pai[pai[i]]; i = pai[i]
        return i
    def une(i, j):
        ri, rj = raiz(i), raiz(j)
        if ri != rj:
            pai[ri] = rj
    for i, p in enumerate(np.round(P / eps).astype(np.int64)):
        k = tuple(p)
        if k in chave:
            une(i, chave[k])
        else:
            chave[k] = i
    for e in bm.edges:
        une(e.verts[0].index, e.verts[1].index)
    grupos = {}
    for i in range(len(P)):
        grupos.setdefault(raiz(i), []).append(i)
    apagar = []; tiradas = 0
    for g in grupos.values():
        if len(g) < 60:
            apagar += [bm.verts[i] for i in g]; tiradas += 1
    bmesh.ops.delete(bm, geom=apagar, context='VERTS')
    bm.to_mesh(me); bm.free()
    rel["ilhas"] = len(grupos); rel["ilhas_tiradas"] = tiradas

    # 2) eixos próprios (X = fino, Y = largura, Z = comprimento)
    P = np.array([tuple(v.co) for v in me.vertices])
    # os eixos saem dos vértices como vieram do arquivo (antes de soldar), para a orientação ficar idêntica à da versão
    # anterior: soldar muda o peso dos vértices na PCA e pode trocar o sinal de um eixo (a arma girava meia-volta)
    c = P0.mean(axis=0)
    ev, V = np.linalg.eigh(np.cov((P0 - c).T))
    V = V[:, np.argsort(ev)[::-1]]
    M = np.stack([V[:, 2], V[:, 1], V[:, 0]], axis=1)
    if np.linalg.det(M) < 0:
        M[:, 0] *= -1
    Q = (P - c) @ M

    # 3) qual ponta é o cabo
    def lf(Q, lo, hi):
        L = np.ptp(Q[:, 2]); t = (Q[:, 2] - Q[:, 2].min()) / L
        m = (t >= lo) & (t < hi)
        return np.ptp(Q[m, 1]) if m.sum() > 5 else 9e9
    auto_inv = min(lf(Q, .78, .85), lf(Q, .85, .92)) < min(lf(Q, .08, .15), lf(Q, .15, .22))
    inv = auto_inv != bool(w.get("inverter", False))
    rel["regra_automatica_inverteria"] = bool(auto_inv); rel["inverter_da_tabela"] = bool(w.get("inverter", False))
    if inv:
        Q[:, 2] *= -1; Q[:, 1] *= -1           # meia-volta em torno de X: o cabo vai para baixo

    cabo = fam in ("machado", "maca", "haste", "foice")
    r_cabo = None
    if cabo:
        # eixo pela linha do cabo: meios das fatias estreitas na parte de baixo
        inclin = []
        for it in range(3):
            fs = fatias(Q)
            baixo = [f for f in fs if 0.06 <= f["t"] <= 0.6]
            wmin = float(np.percentile([f["w"] for f in baixo], 25))   # largura típica do cabo (sem a ponta do pé)
            sel = [f for f in baixo if f["w"] <= 1.6 * wmin]
            if len(sel) < 4:
                break
            zz = np.array([f["z"] for f in sel])
            ax = np.polyfit(zz, [f["mx"] for f in sel], 1)
            ay = np.polyfit(zz, [f["my"] for f in sel], 1)
            d = np.array([ax[0], ay[0], 1.0])
            inclin.append(round(float(np.degrees(np.arccos(1 / np.linalg.norm(d)))), 2))
            R = rot_para_z(d)
            Q = Q @ R.T
            # centra o cabo em x = y = 0
            fs = fatias(Q)
            sel = [f for f in fs if 0.06 <= f["t"] <= 0.6 and f["w"] <= 1.6 * wmin]
            Q[:, 0] -= np.median([f["mx"] for f in sel]); Q[:, 1] -= np.median([f["my"] for f in sel])
        rel["correcao_eixo_do_cabo_graus"] = inclin
        r_cabo = wmin / 2

    L = np.ptp(Q[:, 2]); z0 = Q[:, 2].min(); t = (Q[:, 2] - z0) / L

    # 4) onde a mão pega
    if fam == "espada":
        def larg_faixa(lo, hi):
            m = (t >= lo) & (t < hi)
            return np.ptp(Q[m, 1]) if m.sum() > 5 else 9e9
        fat = np.linspace(0, .45, 46)
        ws = np.array([larg_faixa(lo, hi) for lo, hi in zip(fat[:-1], fat[1:])])
        g = None
        for i in range(6, len(ws)):
            if ws[i] > 0.5 * ws[ws < 1e9].max():
                g = i; break
        if g is None:
            g = 20
        pm = ws[max(2, g - 10):g].min()
        hi = g - 1
        while hi > 2 and ws[hi] > 1.4 * pm:
            hi -= 1
        lo = hi
        while lo > 1 and ws[lo - 1] <= 1.4 * pm:
            lo -= 1
        t_mao = (fat[lo] + fat[hi + 1]) / 2
        t_guarda = fat[hi + 1]
        rel["punho_de_a"] = [round(float(fat[lo]), 3), round(float(fat[hi + 1]), 3)]
        rel["guarda_comeca_em"] = round(float(fat[g]), 3)
        if w["pegada"] != "punho":
            # o punho achado pela largura errou (ex.: enfeite da guarda que desce ao lado do punho): a tabela dá o meio
            # da mão; o fim do punho (de onde conta a rampa de afinar) continua sendo o achado
            t_mao = float(w["pegada"])
            rel["pegada_da_tabela"] = True
    else:
        t_mao = float(w["pegada"]); t_guarda = None
    m = np.abs(t - t_mao) < 0.015
    cx = (Q[m, 0].max() + Q[m, 0].min()) / 2; cy = (Q[m, 1].max() + Q[m, 1].min()) / 2
    rel["pegada_t"] = round(float(t_mao), 3)
    rel["grossura_faixa_toda_cm"] = round(float(max(np.ptp(Q[m, 0]), np.ptp(Q[m, 1])) * comp_m / L * 100), 1)
    # grossura do que a mão fecha: só o núcleo em volta do eixo (para no primeiro vão de 1 cm), sem contar enfeite que
    # passa ao lado do punho na mesma altura (ex.: os arcos da guarda do florete). Núcleo = os pedaços da faixa (ligados
    # por arestas, contando um passo para fora da faixa) que chegam a menos de 1 cm do ponto mais perto do eixo.
    Ed = np.array([tuple(e.vertices) for e in me.edges], dtype=np.int64)
    Ed = Ed[m[Ed[:, 0]] | m[Ed[:, 1]]]
    pai2 = np.arange(len(Q))
    def r2(i):
        while pai2[i] != i:
            pai2[i] = pai2[pai2[i]]; i = pai2[i]
        return i
    for a_, b_ in Ed:
        ra, rb = r2(a_), r2(b_)
        if ra != rb:
            pai2[ra] = rb
    ib = np.where(m)[0]
    rr = np.linalg.norm(Q[ib, :2] - np.array([cx, cy]), axis=1)
    raiz_b = np.array([r2(i) for i in ib])
    perto = {rt for rt, x in zip(raiz_b, rr) if x < rr.min() + 0.01 * L / comp_m}
    nuc = Q[ib[np.isin(raiz_b, list(perto))], :2]
    rel["grossura_onde_a_mao_pega_cm"] = round(float(max(np.ptp(nuc[:, 0]), np.ptp(nuc[:, 1])) * comp_m / L * 100), 1)

    # 6) tamanho e lugar
    s = (comp_m / UN) / L
    Q[:, 0] = (Q[:, 0] - cx) * s
    Q[:, 1] = (Q[:, 1] - cy) * s
    Q[:, 2] = (Q[:, 2] - (z0 + t_mao * L)) * s + PUNHO_Y
    if r_cabo is not None:
        r_cabo *= s
    tt = (Q[:, 2] - Q[:, 2].min()) / np.ptp(Q[:, 2])

    # 5) lado da cabeça (machado, foice, haste)
    if cabo:
        cab = (tt > 0.6) & (np.abs(Q[:, 1]) > 2 * r_cabo)
        lado_veio = int(np.sign(Q[cab, 1].sum())) if cab.sum() else 0
        rel["lado_da_cabeca_como_veio"] = lado_veio
        if w.get("lado", 0) and lado_veio and lado_veio != w["lado"]:
            Q[:, 1] *= -1; Q[:, 0] *= -1        # meia-volta em torno do cabo
        rel["lado_da_cabeca"] = int(np.sign(Q[cab, 1].sum())) if cab.sum() else 0

    # 7) afinar
    esp = w.get("afinar_cm")
    if esp:
        esp_alvo = (esp / 100) / UN
        if not cabo:
            # só a lâmina: a rampa começa 25% do comprimento da lâmina acima do começo da guarda (a guarda, a pedra e o
            # enfeite ficam como no bruto) e chega ao afinamento pleno 12% do comprimento depois
            t_g = max(t_guarda, t_mao + 0.05)
            t_r = t_g + PAD.get("rampa_acima_da_guarda", 0.25) * (1 - t_g)
            # se o enfeite da guarda (sol, asas, pedra) passa desse ponto, a rampa espera ele acabar: anda de 1 em 1% até
            # as 3 fatias seguintes terem no máximo 1,25 vez a espessura típica da lâmina (mediana dos 30% seguintes)
            pf = np.array([np.ptp(Q[(tt >= a_) & (tt < a_ + 0.01), 0]) if ((tt >= a_) & (tt < a_ + 0.01)).sum() > 3 else 0
                           for a_ in np.arange(0, 1, 0.01)])
            i0 = int(round(t_r * 100))
            ref = float(np.median(pf[i0:i0 + 30]))
            while t_r < 0.65 and pf[int(round(t_r * 100)):int(round(t_r * 100)) + 3].max() > 1.25 * ref:
                t_r += 0.01
            k = smooth((tt - t_r) / 0.12)
            sel = tt > t_r          # a espessura de referência é a da lâmina logo acima do enfeite (a parte mais grossa)
            rel["rampa_de_afinar"] = [round(float(t_r), 3), round(float(t_r + 0.12), 3)]
            rel["enfeite_espessura_cm_bruto"] = espessura_faixa(Q, tt, t_g, t_r)
            rel["perfil_espessura_cm_bruto"] = [espessura_faixa(Q, tt, a_, a_ + 0.05) for a_ in np.arange(0, 1, 0.05)]
        else:
            # só a cabeça, e só o que está longe do cabo
            fs = fatias(Q)
            t_cab = next((f["t"] for f in fs if f["t"] > t_mao + 0.05 and f["w"] > 2.5 * 2 * r_cabo), None)
            if t_cab is None:
                t_cab = 0.75
            rel["cabeca_comeca_em"] = round(float(t_cab), 3)
            k = smooth((tt - (t_cab - 0.03)) / 0.06) * smooth((np.abs(Q[:, 1]) - 1.5 * r_cabo) / (1.5 * r_cabo))
            sel = k > 0.9
        if sel.sum() > 20:
            # plano do meio da lâmina por altura (mediana de x em faixas)
            zb = np.linspace(Q[:, 2].min(), Q[:, 2].max(), 41)
            idx = np.clip(np.digitize(Q[:, 2], zb) - 1, 0, 39)
            med = np.zeros(40)
            for b in range(40):
                mb = sel & (idx == b)
                med[b] = np.median(Q[mb, 0]) if mb.sum() > 3 else np.nan
            ok = ~np.isnan(med)
            med = np.interp(np.arange(40), np.arange(40)[ok], med[ok]) if ok.any() else np.zeros(40)
            xc = med[idx]
            dx = Q[sel, 0] - xc[sel]
            esp_atual = np.percentile(dx, 98) - np.percentile(dx, 2)
            f = min(1.0, esp_alvo / esp_atual)
            Q[:, 0] = xc + (Q[:, 0] - xc) * ((1 - k) + k * f)
            rel["espessura_lamina_cm_antes"] = round(float(esp_atual * UN * 100), 2)
            rel["fator_espessura"] = round(float(f), 3)
            dx = Q[sel, 0] - xc[sel]
            rel["espessura_lamina_cm_depois"] = round(float((np.percentile(dx, 98) - np.percentile(dx, 2)) * UN * 100), 2)
        if not cabo:
            rel["enfeite_espessura_cm_depois"] = espessura_faixa(Q, tt, t_g, t_r)
            rel["perfil_espessura_cm_depois"] = [espessura_faixa(Q, tt, a_, a_ + 0.05) for a_ in np.arange(0, 1, 0.05)]
    for v, q in zip(me.vertices, Q):
        v.co = q
    me.update()

    # 8) reduzir (a malha já está soldada: o Decimate não abre as costuras)
    n = len(me.polygons)
    if n > alvo:
        md = ob.modifiers.new("d", 'DECIMATE'); md.ratio = alvo / n
        bpy.ops.object.modifier_apply(modifier=md.name)
    rel["faces_depois"] = len(ob.data.polygons)
    rel["bordas_abertas_blender"], rel["pedacos_blender"] = medir_malha(ob.data)
    P = np.array([tuple(v.co) for v in ob.data.vertices])
    rel["comprimento_m"] = round(float(np.ptp(P[:, 2]) * UN), 3)
    rel["largura_m"] = round(float(np.ptp(P[:, 1]) * UN), 3)
    rel["espessura_total_cm"] = round(float(np.ptp(P[:, 0]) * UN * 100), 1)
    rel["abaixo_da_mao_m"] = round(float((PUNHO_Y - P[:, 2].min()) * UN), 3)
    rel["acima_da_mao_m"] = round(float((P[:, 2].max() - PUNHO_Y) * UN), 3)
    ob.name = "ArmaTeste"
    bpy.ops.export_scene.gltf(filepath=os.path.join(out_dir, nome + ".glb"), export_format="GLB", export_yup=True,
                              export_apply=True, export_image_format="AUTO")
    return rel


for w in TAB["armas"]:
    if so and w["arquivo"] not in so:
        continue
    try:
        REL[w["arquivo"]] = preparar(w)
    except Exception as e:
        import traceback
        REL[w["arquivo"]] = dict(erro=traceback.format_exc())
    open(rel_path, "w", encoding="utf-8").write(json.dumps(REL, indent=1, ensure_ascii=False))
open(os.path.join(out_dir, "FIM.txt"), "w").write("ok")
