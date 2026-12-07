# Blender headless: prepara uma espada vinda do Tripo para a mão do herói.
#   endireita pelos eixos próprios, põe o punho onde a espada atual do herói tem o punho,
#   ajusta o comprimento, afina a lâmina, tira pedaços soltos pequenos e reduz as faces.
# uso: blender -b --factory-startup --python limpar_arma.py -- <entrada.glb> <saida.glb> <comprimento_m> <espessura_lamina_cm> <faces>
# Quadro de saída (o mesmo da malha Weapon_Sword do hero_knight.glb): comprimento em Y (pomo em -Y),
# largura em Z, espessura em X; meio do punho em y = -0.40; 1 unidade = 0,95 m no jogo (0,528 x 1,8).
import bpy, bmesh, sys, json
import numpy as np

a = sys.argv[sys.argv.index("--") + 1:]
src, dst, comp_m, esp_cm, alvo = a[0], a[1], float(a[2]), float(a[3]), int(a[4])
UN = 0.5277771950702763 * 1.8          # metros por unidade local da espada
PUNHO_Y = -0.40
rel = {}

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=src)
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

# 1) pedaços soltos pequenos
bm = bmesh.new(); bm.from_mesh(me); bm.verts.ensure_lookup_table()
visto = set(); apagar = []; ilhas = 0; tiradas = 0
for v in bm.verts:
    if v.index in visto:
        continue
    pilha = [v]; visto.add(v.index); grupo = [v]
    while pilha:
        x = pilha.pop()
        for e in x.link_edges:
            y = e.other_vert(x)
            if y.index not in visto:
                visto.add(y.index); pilha.append(y); grupo.append(y)
    ilhas += 1
    if len(grupo) < 60:
        apagar += grupo; tiradas += 1
bmesh.ops.delete(bm, geom=apagar, context='VERTS')
bm.to_mesh(me); bm.free()
rel["ilhas"] = ilhas; rel["ilhas_tiradas"] = tiradas

# 2) eixos próprios
P = np.array([tuple(v.co) for v in me.vertices])
c = P.mean(axis=0)
w, V = np.linalg.eigh(np.cov((P - c).T))
V = V[:, np.argsort(w)[::-1]]            # colunas: comprimento, largura, espessura
longo, larg, fino = V[:, 0], V[:, 1], V[:, 2]
# quadro do Blender: X = fino, Y = largura, Z = comprimento (o exportador troca para Y para cima)
M = np.stack([fino, larg, longo], axis=1)
if np.linalg.det(M) < 0:
    M[:, 0] *= -1
Q = (P - c) @ M
# qual ponta é o punho: a faixa de 8 a 22% mais estreita
L = np.ptp(Q[:, 2]); z0 = Q[:, 2].min()
t = (Q[:, 2] - z0) / L
def larg_faixa(lo, hi):
    m = (t >= lo) & (t < hi)
    return np.ptp(Q[m, 1]) if m.sum() > 5 else 9e9
if min(larg_faixa(.78, .85), larg_faixa(.85, .92)) < min(larg_faixa(.08, .15), larg_faixa(.15, .22)):
    Q[:, 2] *= -1; Q[:, 1] *= -1          # meia-volta em torno de X: o punho vai para baixo
    z0 = Q[:, 2].min(); t = (Q[:, 2] - z0) / L
# punho: o trecho contínuo mais estreito nos primeiros 35%
fat = np.linspace(0, .45, 46)
ws = np.array([larg_faixa(lo, hi) for lo, hi in zip(fat[:-1], fat[1:])])
# a guarda: a primeira fatia (depois de 5%) bem mais larga que o trecho estreito antes dela
g = None
for i in range(6, len(ws)):
    if ws[i] > 0.5 * ws[ws < 1e9].max():
        g = i; break
if g is None:
    g = 20
pm = ws[max(2, g - 10):g].min()
hi = g - 1
while hi > 2 and ws[hi] > 1.4 * pm:      # sobe a passagem da guarda até o punho
    hi -= 1
lo = hi
while lo > 1 and ws[lo - 1] <= 1.4 * pm:  # desce o punho até o pomo
    lo -= 1
rel["guarda_comeca_em"] = round(float(fat[g]), 3)
t_punho = (fat[lo] + fat[hi + 1]) / 2
t_guarda = fat[hi + 1]
rel["punho_de_a"] = [round(float(fat[lo]), 3), round(float(fat[hi + 1]), 3)]
m = (t >= fat[lo]) & (t < fat[hi + 1])
cx, cy = Q[m, 0].mean(), Q[m, 1].mean()
# 3) tamanho e lugar
s = (comp_m / UN) / L
Q[:, 0] = (Q[:, 0] - cx) * s
Q[:, 1] = (Q[:, 1] - cy) * s
Q[:, 2] = (Q[:, 2] - (z0 + t_punho * L)) * s + PUNHO_Y
# 4) afinar a lâmina (depois da guarda), com passagem suave
tt = (Q[:, 2] - Q[:, 2].min()) / np.ptp(Q[:, 2])
lam = tt > min(t_guarda + 0.22, 0.6)
esp_atual = np.percentile(Q[lam, 0], 98) - np.percentile(Q[lam, 0], 2)
esp_alvo = (esp_cm / 100) / UN
f = min(1.0, esp_alvo / esp_atual)
k = np.clip((tt - t_guarda) / 0.15, 0, 1); k = k * k * (3 - 2 * k)
Q[:, 0] *= (1 - k) + k * f
rel["espessura_lamina_cm_antes"] = round(float(esp_atual * UN * 100), 2)
rel["fator_espessura"] = round(float(f), 3)
for v, q in zip(me.vertices, Q):
    v.co = q
me.update()

# 5) reduzir
n = len(me.polygons)
if n > alvo:
    md = ob.modifiers.new("d", 'DECIMATE'); md.ratio = alvo / n
    bpy.ops.object.modifier_apply(modifier=md.name)
rel["faces_depois"] = len(ob.data.polygons)
P = np.array([tuple(v.co) for v in ob.data.vertices])
rel["caixa_local_x_fino_y_largura_z_comprimento"] = [[round(float(x), 3) for x in P.min(0)], [round(float(x), 3) for x in P.max(0)]]
rel["comprimento_m"] = round(float(np.ptp(P[:, 2]) * UN), 3)
ob.name = "ArmaTeste"
bpy.ops.export_scene.gltf(filepath=dst, export_format="GLB", export_yup=True, export_apply=True, export_image_format="AUTO")
open(dst + ".relatorio.json", "w", encoding="utf-8").write(json.dumps(rel, indent=1, ensure_ascii=False))
