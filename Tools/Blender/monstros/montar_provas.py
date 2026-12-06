"""Monta as folhas de prova da rodada 167 (monstro_*.jpg) com as fotos tiradas dentro do jogo por fotos_monstros.gd.

  python montar_provas.py <pasta do modo folhas/noria/devias> <pasta do modo vivo> <saida do modo vivo (texto)> <pasta de destino> [pasta das folhas antigas do Blender]
"""
import os
import re
import shutil
import sys

from folha_jogo import box_of, cell, sheet

jogo, vivo, vivo_log, dest = sys.argv[1:5]
old = sys.argv[5] if len(sys.argv) > 5 else ""
os.makedirs(dest, exist_ok=True)
CLIPS = ["Idle", "Walk", "Attack", "Death"]


def out(name):
    return os.path.join(dest, "monstro_%s.jpg" % name)


def clips(prefix, box, name, title):
    rows = []
    for clip in CLIPS:
        files = sorted((f for f in os.listdir(jogo) if f.startswith("%s_%s_" % (prefix, clip))), key=lambda f: int(f.split("_")[-2]))
        rows.append([cell(os.path.join(jogo, f), box_of(box), 0.5, "%s %.2f s" % (clip, int(f.split("_")[-1][:-4]) / 1000.0)) for f in files])
    sheet(rows, out(name), title)


def row(folder, box, scale, items):
    return [cell(os.path.join(folder, f + ".jpg"), box_of(b or box), scale, caption) for f, caption, b in items]


# ---- os clipes, quadro a quadro (o jogo em pausa, a pose vem do clipe; câmera do jogo, mais de perto)
clips("folha_aranha_frente", "c:700x500@790,480", "aranha_clipes_frente", "Aranha dentro do jogo: Idle, Walk, Attack (golpe aos 0,33 s, segura ate 0,60 s) e Death. Camera do jogo, mais de perto.")
clips("folha_aranha_perfil", "c:700x500@790,480", "aranha_clipes_perfil", "Aranha dentro do jogo, de perfil (andando para a direita da tela).")
clips("folha_dragao_frente", "c:760x560@800,440", "dragao_clipes_frente", "Budge Dragon dentro do jogo: Idle (paira), Walk (voa), Attack (bote aos 0,37 s, segura ate 0,63 s) e Death (cai aos 0,6 s).")
clips("folha_dragao_perfil", "c:760x560@800,440", "dragao_clipes_perfil", "Budge Dragon dentro do jogo, de perfil (voando para a direita da tela).")

# ---- a tela inteira do jogo, na distância normal da câmera
for src, name in (("tela_aranha_idle", "aranha_tela_do_jogo"), ("tela_aranha_attack", "aranha_tela_do_jogo_golpe"), ("tela_dragao_idle", "dragao_tela_do_jogo"),
                  ("tela_dragao_attack", "dragao_tela_do_jogo_bote"), ("ouro_budge_tela", "dourado_budge_tela_do_jogo"), ("ouro_golden_goblin_tela", "dourado_goblin_tela_do_jogo"),
                  ("ouro_dragoes_tela", "provisorios_dragoes_tela_do_jogo"), ("ouro_golden_titan_tela", "provisorios_soldier_titan_tela_do_jogo")):
    shutil.copyfile(os.path.join(jogo, src + ".jpg"), out(name))
    print("copia:", out(name))

# ---- o jogo rodando: o monstro anda, persegue, bate e é derrubado (fotos do modo vivo, com a posição na tela de cada uma)
shots = {}
for line in open(vivo_log, encoding="utf-8", errors="replace"):
    m = re.search(r"foto (vivo_(\w+?)_(\d+)_(\w+)) quadro=(\d+) clipe=(\w*) pos=([\d.]+) vel=([\d.]+) monstro_na_tela=\((-?\d+),(-?\d+)\) heroi_na_tela=\((-?\d+),(-?\d+)\)", line)
    if m:
        shots.setdefault(m.group(2), []).append({"file": m.group(1), "kind": m.group(4), "clip": m.group(6), "pos": float(m.group(7)), "speed": float(m.group(8)),
                                                 "mx": int(m.group(9)), "my": int(m.group(10)), "hx": int(m.group(11)), "hy": int(m.group(12))})


def live(tag, name, title, high):
    """high: quanto o recorte sobe (o voador fica acima do pé)."""
    rows = []
    mine = shots.get(tag, [])
    walk = [s for s in mine if s["kind"] == "passeio"][:6]
    if walk:
        rows.append(row(vivo, "", 0.6, [(s["file"], "passeando  Walk %.2f s  %.2fx" % (s["pos"], s["speed"]), "c:520x380@%d,%d" % (max(260, s["mx"]), s["my"] - high)) for s in walk]))
    chase = [s for s in mine if s["kind"] == "persegue"]
    if len(chase) >= 3:
        chase = chase[::max(1, len(chase) // 5)][:5]
        rows.append(row(vivo, "", 0.6, [(s["file"], "perseguindo  Walk %.2f s  %.2fx" % (s["pos"], s["speed"]), "c:900x380@470,%d" % (450 - high)) for s in chase]))
    hit = [s for s in mine if s["kind"].startswith("golpe") and s["kind"][-2:] in ("01", "09", "14", "20", "26", "40", "52")]
    if hit:
        rows.append(row(vivo, "", 0.6, [(s["file"], "golpe  Attack %.2f s" % s["pos"], "c:560x420@%d,%d" % ((s["mx"] + s["hx"]) // 2, 450 - high)) for s in hit]))
    dead = [s for s in mine if s["kind"].startswith("morte") and s["kind"][-3:] in ("002", "014", "026", "036", "060", "090", "108")]
    if dead:
        fix = dead[-1]
        rows.append(row(vivo, "", 0.6, [(s["file"], "derrubado  +%.2f s" % (int(s["kind"][-3:]) / 60.0), "c:560x420@%d,%d" % ((fix["mx"] + fix["hx"]) // 2, 450 - high // 2)) for s in dead]))
    if rows:
        sheet(rows, out(name), title)


live("aranha", "aranha_no_jogo_rodando", "Aranha com o jogo rodando: passeia, persegue o heroi, bate e e derrubada (some aos poucos).", 0)
live("dragao", "dragao_no_jogo_rodando", "Budge Dragon com o jogo rodando: da o bote no heroi e, derrubado, cai do ar.", 40)
live("dourado", "dourado_budge_no_jogo_rodando", "Golden Budge Dragon com o jogo rodando: voa ate o heroi, da o bote, e derrubado cai e some.", 40)

# ---- os dourados ao lado do comum
wide = "c:1150x560@800,440"
sheet([row(jogo, wide, 0.7, [("ouro_budge_perto_0", "Budge Dragon e Golden Budge Dragon (1,2x)", ""), ("ouro_budge_perto_3", "o mesmo, 1,3 s depois (o clarao passa)", "")]),
       row(jogo, wide, 0.7, [("ouro_budge_attack", "bote (Attack 0,37 s)", "c:1150x560@800,520"), ("ouro_budge_death_meio_sumido", "caidos, sumindo (meio transparentes)", "c:1150x560@800,600")])],
      out("dourado_budge_ao_lado_do_comum"), "Golden Budge Dragon ao lado do Budge Dragon comum, dentro do jogo (Lorencia).")
wide = "c:1000x560@800,480"
sheet([row(jogo, wide, 0.7, [("ouro_golden_goblin_perto_0", "Goblin e Golden Goblin (1,25x)", ""), ("ouro_golden_goblin_perto_3", "o clarao subindo pelo corpo", "")]),
       row(jogo, wide, 0.7, [("ouro_golden_goblin_attack", "golpe (Attack 2,05 s)", ""), ("ouro_golden_goblin_death", "caidos (Death 1,2 s)", "")])],
      out("dourado_goblin_ao_lado_do_comum"), "Golden Goblin ao lado do Goblin comum, dentro do jogo (Noria).")
sheet([row(jogo, "0,0,1600,900", 0.55, [("ouro_dragoes_perto_0", "PROVISORIOS: Golden Dragon (Budge Dragon 2,0x de ouro) e Red Dragon (2,2x tingido), com o Golden Budge Dragon a esquerda", ""),
                                        ("ouro_golden_titan_perto_0", "PROVISORIOS: Golden Soldier (Guarda da Cidade de ouro) e Golden Titan (Giant de ouro), em Devias", "")]),
       row(jogo, "0,0,1600,900", 0.55, [("ouro_dragoes_attack", "os tres no bote", ""), ("ouro_golden_titan_walk", "andando", "")])],
      out("provisorios_dourados"), "Dourados ainda sem corpo proprio: corpo provisorio (o mais parecido que existe). Trocar quando os modelos forem feitos.")

# ---- como era antes (folhas do Blender, com os arquivos antigos)
if old:
    for src, name in (("folha_spider_walk_velho", "antes_aranha_walk_blender"), ("folha_dragon_Idle_velho", "antes_dragao_idle_blender"),
                      ("folha_dragon_Walk_velho", "antes_dragao_walk_blender"), ("folha_dragon_Attack_velho", "antes_dragao_attack_blender"),
                      ("folha_dragon_Death_velho", "antes_dragao_death_blender")):
        path = os.path.join(old, src + ".jpg")
        if os.path.exists(path):
            shutil.copyfile(path, out(name))
            print("copia:", out(name))
        else:
            print("nao achei", path)
