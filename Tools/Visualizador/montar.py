# -*- coding: utf-8 -*-
"""Monta o visualizador 3D de Lorencia (three.js, decisão #166) em Tools/Visualizador/saida/.

1. O Godot monta a cidade com o mesmo carregador do jogo e exporta um .glb (Client/Tools/exportar_lorencia_glb.gd).
2. As texturas são reduzidas para o celular (reduzir_glb.py); a versão inteira fica ao lado, para o computador.
3. A página (pagina/index.html), a grade de bloqueio e a lista de lugares e NPCs vão para a mesma pasta.

Uso: python Tools/Visualizador/montar.py            (procura o Godot de console; ou defina GODOT com o caminho)
Ver:  VER_LORENCIA_3D.bat, ou python -m http.server 8765 --directory Tools/Visualizador/saida
"""
import glob, json, os, shutil, subprocess, sys
HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
OUT = os.path.join(HERE, 'saida')
LOR = os.path.join(ROOT, 'Client', 'Assets', 'Environment', 'Lorencia')
sys.path.insert(0, HERE)
import reduzir_glb

def godot():
    if os.environ.get('GODOT'):
        return os.environ['GODOT']
    found = glob.glob(os.path.expandvars(r'%LOCALAPPDATA%\Microsoft\WinGet\Packages\GodotEngine.GodotEngine.Mono_*\*\*_console.exe'))
    if not found:
        sys.exit('montar: não achei o Godot de console; defina a variável GODOT')
    return sorted(found)[-1]

# Lugares para o botão "ir para" (tile onde a câmera mira) e NPCs (ShopCatalog.cs e as decisões da cidade).
PLACES = [
    ['Praça', 141, 128], ['Bar', 125, 128], ['Ferreiro', 120, 143], ['Loja da Pasi', 119, 112],
    ['Baú sul', 148, 111.5], ['Baú norte', 147.5, 142.5], ['Portão sul', 134, 104], ['Portão norte', 134, 151],
    ['Portão oeste', 110, 128], ['Portão leste', 157, 128],
]
NPCS = [
    ['Hanzo', 116, 141], ['Lumen', 123, 135], ['Pasi', 118, 113], ['Guardião do baú', 146, 110],
    ['Guardião do baú', 147, 145], ['Treinador', 128, 120], ['Marlon', 138, 131], ['Guarda do Caos', 150, 120],
]

def main():
    os.makedirs(OUT, exist_ok=True)
    full = os.path.join(OUT, 'lorencia_alta.glb')
    run = subprocess.run([godot(), '--path', os.path.join(ROOT, 'Client'), '-s', 'Tools/exportar_lorencia_glb.gd', '--',
                          full.replace('\\', '/'), '0.8'], capture_output=True, text=True, encoding='utf-8', errors='replace', timeout=600)
    lines = [l for l in (run.stdout + run.stderr).splitlines() if l.startswith('exportar:')]
    print('\n'.join(lines) or 'montar: o Godot não respondeu')
    if run.returncode != 0 or not os.path.exists(full):
        sys.exit('montar: a exportação falhou')
    reduzir_glb.main(full, os.path.join(OUT, 'lorencia.glb'), 512, 80)
    shutil.copyfile(os.path.join(HERE, 'pagina', 'index.html'), os.path.join(OUT, 'index.html'))
    block = json.load(open(os.path.join(LOR, 'bloqueio.json'), encoding='utf-8'))
    places = {'lugares': PLACES, 'npcs': NPCS, 'janela': block['janela'],
              'bloqueado': [[v['id'], v['tipo']] + v['tiles'] + [v.get('altura', 1.0)] for v in block['volumes']]}
    json.dump(places, open(os.path.join(OUT, 'cena.json'), 'w', encoding='utf-8'), ensure_ascii=False, separators=(',', ':'))
    for name in sorted(os.listdir(OUT)):
        print('  %-22s %8.1f KB' % (name, os.path.getsize(os.path.join(OUT, name)) / 1024))

if __name__ == '__main__':
    main()
