# Blender headless: mede a peça pelos eixos próprios (não pela caixa do arquivo, que vem inclinada).
# uso: blender -b --factory-startup --python medir_eixos.py -- <entrada.glb> <saida.json>
import bpy, sys, json
import numpy as np

args = sys.argv[sys.argv.index("--") + 1:]
src, out = args[0], args[1]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=src)
P = []
for o in bpy.context.scene.objects:
    if o.type == 'MESH':
        P += [tuple(o.matrix_world @ v.co) for v in o.data.vertices]
P = np.array(P)
c = P.mean(axis=0)
w, V = np.linalg.eigh(np.cov((P - c).T))
ordem = np.argsort(w)[::-1]
V = V[:, ordem]                     # colunas: comprimento, largura, espessura
Q = (P - c) @ V
mn, mx = Q.min(axis=0), Q.max(axis=0)
ext = mx - mn
L = ext[0]
t = (Q[:, 0] - mn[0]) / L           # 0..1 ao longo do comprimento
# qual ponta é a lâmina: a metade com maior largura média costuma ser a guarda+lâmina; mede as duas
def faixa(a, b):
    m = (t >= a) & (t < b)
    if m.sum() < 10:
        return None
    return dict(largura=round(float(np.ptp(Q[m, 1]) / L), 4), espessura=round(float(np.ptp(Q[m, 2]) / L), 4), n=int(m.sum()))
rel = dict(arquivo=src,
           comprimento=1.0,
           largura_total=round(float(ext[1] / L), 4),
           espessura_total=round(float(ext[2] / L), 4),
           inclinacao_do_eixo_longo_no_arquivo=[round(float(x), 3) for x in V[:, 0]],
           fatias={f"{int(a*100)}-{int(b*100)}%": faixa(a, b) for a, b in [(0, .1), (.1, .2), (.2, .3), (.3, .4), (.4, .5), (.5, .6), (.6, .7), (.7, .8), (.8, .9), (.9, 1.0001)]})
open(out, "w", encoding="utf-8").write(json.dumps(rel, indent=1, ensure_ascii=False))
