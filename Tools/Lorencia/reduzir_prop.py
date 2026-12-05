# -*- coding: utf-8 -*-
"""Limpeza de uma peça de Lorencia (pipeline, seção 3, item 4): reduz os triângulos até o orçamento do tipo.

    blender -b --factory-startup --python Tools/Lorencia/reduzir_prop.py -- <entrada.glb> <saida.glb> --triangulos N

Junta os vértices repetidos (o gerador entrega a malha com as costuras da textura abertas, e a redução rasgaria
ali), reduz por colapso de arestas até cerca de N triângulos e grava. Não mexe em medida, posição nem textura.
O relatório é impresso e também gravado em <entrada.glb>.relatorio.txt.
Roda num Blender à parte, em segundo plano: não toca na sessão aberta do Diretor. Use Tools\\Lorencia\\reduzir_prop.ps1.
"""
import sys
import traceback
import bpy
import bmesh

LINES = []


def out(text):
    print(text)
    LINES.append(text)


def tris(obj):
    obj.data.calc_loop_triangles()
    return len(obj.data.loop_triangles)


def main():
    a = sys.argv[sys.argv.index("--") + 1:]
    src, dst = a[0], a[1]
    target = int(a[a.index("--triangulos") + 1])
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=src)
    meshes = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    assert meshes, "nenhuma malha no arquivo"
    before = sum(tris(o) for o in meshes)
    for obj in meshes:
        share = tris(obj) / float(before)
        want = max(50, int(target * share))
        # junta os vértices que estão no mesmo lugar: as costuras de textura continuam (ficam nos cantos das faces)
        bm = bmesh.new()
        bm.from_mesh(obj.data)
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0005)
        bm.to_mesh(obj.data)
        bm.free()
        now = tris(obj)
        if now > want:
            bpy.context.view_layer.objects.active = obj
            mod = obj.modifiers.new("reduzir", "DECIMATE")
            mod.decimate_type = "COLLAPSE"
            mod.ratio = want / float(now)
            mod.use_collapse_triangulate = True
            bpy.ops.object.modifier_apply(modifier=mod.name)
        # ao juntar os vértices, as quinas vivas ficariam arredondadas na luz (manchas escuras): quina acima de 35 graus
        # volta a ser viva
        for poly in obj.data.polygons:
            poly.use_smooth = True
        bpy.ops.object.select_all(action="DESELECT")
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        try:
            bpy.ops.object.shade_auto_smooth(angle=0.61)
        except Exception:
            try:
                bpy.ops.object.shade_smooth_by_angle(angle=0.61)
            except Exception:
                obj.data.use_auto_smooth = True
                obj.data.auto_smooth_angle = 0.61
        out("%s: %d -> %d triangulos" % (obj.name, int(before * share), tris(obj)))
    bpy.ops.export_scene.gltf(filepath=dst, export_format="GLB", export_yup=True, export_apply=True,
                              export_image_format="AUTO")
    out("total: %d -> %d triangulos | %s" % (before, sum(tris(o) for o in meshes), dst))


try:
    main()
except Exception:
    out("ERRO:\n" + traceback.format_exc())
finally:
    a = sys.argv[sys.argv.index("--") + 1:]
    with open(a[0] + ".relatorio.txt", "w", encoding="utf-8") as f:
        f.write("\n".join(LINES) + "\n")
