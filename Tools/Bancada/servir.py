# -*- coding: utf-8 -*-
"""Bancada de Animacao do MU Classic Evolution: servidor local minimo (so a biblioteca padrao do Python).

    python Tools/Bancada/servir.py [--porta 8766] [--abrir] [--candidato arquivo.glb] [--videos pasta]

Serve a pagina (Tools/Bancada/pagina/) e le os arquivos do heroi DIRETO de Client/Assets/Models/ (nada e copiado).
So escuta em 127.0.0.1.

  GET  /                  a pagina
  GET  /modelos/<arquivo> .glb, .json e imagens de Client/Assets/Models/ (so leitura)
  GET  /indice.json       montado em memoria: clipes do heroi, aparencia.json, pegadas.json, nomes dos itens e as regras
                          de mao lidas do codigo do servidor do jogo (ItemCatalog.IsTwoHanded, DualWieldRules)
  GET  /aprovacoes.json   o registro do que o Diretor aprovou ou reprovou
  GET  /candidato/<nome>  o heroi candidato (antes e depois): SO o arquivo de --candidato, que por padrao e
                          Tools/Bancada/saida/candidatos/hero_knight.glb; qualquer outro caminho da 404
  GET  /videos.json       os videos de referencia (--videos, padrao Research/VideosMU, fora do git) com a descricao
                          tirada dos CATALOGO*.md da pasta de cada video
  GET  /video/<relativo>  um video (.mp4 .webm .mov) de dentro dessa pasta, com pedido por faixa (Range -> 206)
  GET  /referencias.json  os pares video <-> clipe (Tools/Bancada/referencias.json)
  POST /referencia        grava ou apaga um par (mesmas travas do /aprovar)
  POST /aprovar           grava um veredito em Tools/Bancada/aprovacoes.json
  GET  /composicoes.json  as composicoes de efeito gravadas (Tools/Bancada/composicoes/, vao para o git)
  GET  /composicao/<nome> uma composicao (nome por expressao regular antes de virar caminho)
  POST /composicao        {acao: gravar, composicao, substituir?} ou {acao: apagar, nome}; o esquema e conferido aqui
                          (composicoes.py); gravar por cima de um nome que ja existe (sem diferenciar maiusculas) so com
                          substituir: true (senao 409)
  GET  /referencias-medidas.json, /referencia-medidas/<nome>  as referencias de medidas do golpe (rodada 7, git)
  POST /referencia-medidas {acao: gravar, referencia, substituir?}: so numeros; ate 1 MB; 409 sem substituir
  GET  /perfis.json, /perfil/<nome>  os perfis de movimento (Tools/Bancada/perfis, so leitura)
  Rodada 8:
  POST /composicao        tambem aceita motivo e autorizado_pelo_diretor; a anterior vai para composicoes/historico/<nome>/
                          (fora do git); composicao com revisao aprovada pelo Diretor: 423 sem autorizado_pelo_diretor
  GET  /composicao-versoes/<nome>      as revisoes guardadas (numero, data, motivo) e a atual
  GET  /composicao-versao/<nome>/<n>   a composicao da revisao n
  GET  /composicao-alteracoes/<nome>   o registro de mudancas do ciclo (cli.mjs ciclo --aplicar)
  POST /composicao-restaurar {nome, revisao, motivo?, autorizado_pelo_diretor?}: a revisao n volta como revisao NOVA
  POST /captura           {nome, png: "data:image/png;base64,..."}: grava Tools/Bancada/saida/capturas/<nome>.png (fora do
                          git; nome por expressao regular; ate CAPTURA_MAX bytes)
  POST /aprovar           tambem {composicao, revisao, conteudo, resumo, regras}: o veredito vale para a revisao GRAVADA
                          (o conteudo tem de ser igual ao arquivo)
"""
import argparse
import datetime
import http.server
import json
import os
import re
import struct
import sys
import tempfile
import threading
import urllib.parse
import webbrowser
from pathlib import Path

import composicoes as K
import medidas as Me
import videos as V

AQUI = Path(__file__).resolve().parent
RAIZ = AQUI.parents[1]
PAGINA = AQUI / "pagina"
MODELOS = RAIZ / "Client" / "Assets" / "Models"
HEROI = MODELOS / "hero_knight.glb"
APROVACOES = AQUI / "aprovacoes.json"
CANDIDATOS = AQUI / "saida" / "candidatos"
GERADOR = RAIZ / "Tools" / "Blender" / "heroi" / "movimentos.py"
PERSIST = RAIZ / "Server" / "src" / "MuClassicEvolution.Server.Persistence"

TIPOS = {".html": "text/html; charset=utf-8", ".js": "text/javascript; charset=utf-8", ".mjs": "text/javascript; charset=utf-8",
         ".css": "text/css; charset=utf-8", ".json": "application/json; charset=utf-8", ".glb": "model/gltf-binary",
         ".png": "image/png", ".jpg": "image/jpeg", ".jpeg": "image/jpeg", ".webp": "image/webp"}
DE_MODELOS = {".glb", ".json", ".png", ".jpg", ".jpeg", ".webp"}
VEREDITOS = {"aprovado", "reprovado"}
MODELOS_APROVACAO = {"jogo", "candidato"}
NOME = re.compile(r"^[A-Za-z0-9_]{1,60}$")
TRAVA = threading.Lock()
CANDIDATO = None          # o arquivo do candidato (main: --candidato ou o padrao em saida/candidatos)
VIDEOS_PADRAO = RAIZ / "Research" / "VideosMU"
VIDEOS = None             # a pasta dos videos de referencia (main: --videos ou o padrao)
FAIXA = re.compile(r"^bytes=(\d*)-(\d*)$")
CAPTURAS = AQUI / "saida" / "capturas"
NOME_CAPTURA = re.compile(r"[A-Za-z0-9_-]{1,80}")
# Entrega 4: a captura pode ir para saida/godot/<composicao>/ (a folha da bancada ao lado do pedido ao Godot)
PASTA_CAPTURA = re.compile(r"godot/([A-Za-z0-9_-]{1,60})")
CAPTURA_MAX = 16 * 1024 * 1024                          # bytes do corpo (o PNG vai em base64: ~12 MB de imagem)
PNG = b"\x89PNG\r\n\x1a\n"


# ---------------------------------------------------------------------------------------------------- indice
def clipes_do_glb(path):
    """Nome e duracao de cada clipe (o maior tempo das entradas dos amostradores, campo "max" do glTF)."""
    raw = path.read_bytes()
    n = struct.unpack("<I", raw[12:16])[0]
    doc = json.loads(raw[20:20 + n])
    out = []
    for a in doc.get("animations", []):
        dur = max(doc["accessors"][s["input"]]["max"][0] for s in a["samplers"])
        out.append({"nome": a["name"], "duracao": round(dur, 4)})
    return out


def ler(path):
    try:
        return path.read_text(encoding="utf-8")
    except OSError:
        return ""


def itens_do_jogo():
    """Nome e espaco de cada item do catalogo do servidor (ItemCatalog.cs e os escudos de WingShieldRules.cs)."""
    itens = {}
    for m in re.finditer(r'\[(\d+)\]\s*=\s*new ItemTemplate\(\s*\d+\s*,\s*"([^"]+)"\s*,\s*EquipmentSlot\.(\w+)', ler(PERSIST / "ItemCatalog.cs")):
        itens[m.group(1)] = {"nome": m.group(2), "slot": m.group(3)}
    for m in re.finditer(r'yield return S\(\s*(\d+)\s*,\s*"([^"]+)"', ler(PERSIST / "WingShieldRules.cs")):
        itens.setdefault(m.group(1), {"nome": m.group(2), "slot": "WeaponLeft"})
    return itens


def duas_maos():
    """ItemCatalog.IsTwoHanded: os numeros e faixas da linha (o arco, ArcheryRules.IsBow, nao entra: o heroi daqui nao usa)."""
    m = re.search(r"static bool IsTwoHanded\(int templateId\)\s*=>(.*?);", ler(PERSIST / "ItemCatalog.cs"))
    if not m:
        return [904, 25, 26, 27]
    corpo = m.group(1)
    ids = set()
    for a, b in re.findall(r">=\s*(\d+)\s*and\s*<=\s*(\d+)", corpo):
        ids.update(range(int(a), int(b) + 1))
    corpo = re.sub(r"\(\s*>=\s*\d+\s*and\s*<=\s*\d+\s*\)", "", corpo)
    ids.update(int(x) for x in re.findall(r"\b(\d+)\b", corpo))
    return sorted(ids)


def mao_esquerda():
    """DualWieldRules.LeftHandWeapons: as armas que vao na mao esquerda."""
    m = re.search(r"LeftHandWeapons\s*=\s*\[(.*?)\];", ler(PERSIST / "DualWieldRules.cs"), re.S)
    if not m:
        return [1, 901, 902, 903]
    corpo = re.sub(r"//[^\n]*", "", m.group(1))
    return sorted(int(x) for x in re.findall(r"\b(\d+)\b", corpo))


def impacto_padrao():
    m = re.search(r"const double ImpactFraction\s*=\s*([0-9.]+)", ler(PERSIST / "AnimationRules.cs"))
    return float(m.group(1)) if m else 0.32


def velocidades():
    """Velocidade do chao (m/s) de Walk e Run: a do jogo (MovementRules.TownWalkSpeed / RunSpeed, que Game.Players.cs
    ClipSpeedsOf usa para o heroi) e a do gerador (movimentos.py WALK_CLIP_SPEED, RUN_CLIP_SPEED). A bancada mede o
    deslize do pe contra a do jogo e avisa se as duas nao batem."""
    regra = ler(PERSIST / "MovementRules.cs")
    def const(nome):
        m = re.search(r"const float %s\s*=\s*([0-9.]+)f?" % nome, regra)
        return float(m.group(1)) if m else None
    m = re.search(r"^WALK_CLIP_SPEED\s*,\s*RUN_CLIP_SPEED\s*=\s*([0-9.]+)\s*,\s*([0-9.]+)", ler(GERADOR), re.M)
    ger = (float(m.group(1)), float(m.group(2))) if m else (None, None)
    return {"Walk": {"jogo": const("TownWalkSpeed"), "gerador": ger[0]},
            "Run": {"jogo": const("RunSpeed"), "gerador": ger[1]},
            "origem": "MovementRules.cs (TownWalkSpeed, RunSpeed) e Tools/Blender/heroi/movimentos.py (WALK_CLIP_SPEED, RUN_CLIP_SPEED)"}


def velocidade_do_golpe():
    """A faixa da velocidade do golpe que o jogo usa (AnimationRules.MinActionSpeed / MaxActionSpeed: o ActionSpeed do
    servidor e o SpeedScale do cliente ficam dentro dela). Sem conseguir ler: None (a bancada nao inventa a faixa; a conta
    de tempo real vale para qualquer velocidade maior que 0 e so o aviso de "fora da faixa" deixa de existir)."""
    m = re.search(r"const float MinActionSpeed\s*=\s*([0-9.]+)f?\s*,\s*MaxActionSpeed\s*=\s*([0-9.]+)f?", ler(PERSIST / "AnimationRules.cs"))
    if not m:
        return None
    return {"min": float(m.group(1)), "max": float(m.group(2)), "padrao": 1.0,
            "origem": "AnimationRules.cs (MinActionSpeed, MaxActionSpeed)"}


def _lado_do_rastro(comp, trilha):
    """A mao da arma se a trilha e um rastro LIGADO que vai ate a PONTA de uma arma; senao None."""
    if not isinstance(trilha, dict) or trilha.get("bloco") != "rastro" or trilha.get("ligado") is not True:
        return None
    for a in comp.get("ancoras") or []:
        if isinstance(a, dict) and a.get("id") == trilha.get("ate"):
            return a.get("arma") if a.get("tipo") == "arma" and a.get("ponto") == "ponta" and a.get("arma") in ("direita", "esquerda") else None
    return None


def rastro_no_jogo():
    """Quando o jogo liga rastro de arma HOJE (P-24), lido do codigo do cliente por expressao regular, mais os arquivos
    exportados que o ataque normal le. Nada aqui e escrito a mao: condicao que nao foi achada fica None e entra em
    nao_lido (a pagina diz "nao calculado" em vez de adivinhar).
      habilidade     Game.Skills.cs StartSkillTrail: clip.StartsWith("Skill") && clip != "SkillDefense"; so a mao direita
                     (StartWeaponTrail segue _sword).
      ataque_normal  Game.Skills.cs StartAttackTrails: played is ("Attack" or "Attack2") e AttackTrailTable.For(clipe real);
                     a pasta e a de AttackTrailTable.Folder.
      exportados     um por arquivo .json da pasta, na ordem em que o jogo le (nome, ordinal; o primeiro de cada clipe
                     vence): arquivo, clipe, a composicao de origem e as maos com rastro ligado ate a ponta da arma.
    Nao refaz as outras recusas do leitor do jogo (AttackTrailTable.Convert, EffectComposition.Parse)."""
    cliente = RAIZ / "Client"
    skills = ler(cliente / "Scripts" / "Game.Skills.cs")
    tabela = ler(cliente / "Scripts" / "Effects" / "Composicao" / "AttackTrailTable.cs")
    nao_lido = []
    h = re.search(r'clip\.StartsWith\("(\w+)", StringComparison\.Ordinal\) && clip != "(\w+)"', skills)
    habilidade = {"prefixo": h.group(1), "excecao": h.group(2), "mao": "direita",
                  "origem": "Game.Skills.cs StartSkillTrail"} if h else None
    if not h:
        nao_lido.append("Game.Skills.cs: nao achei a condicao de StartSkillTrail")
    a = re.search(r'played is not \(("\w+"(?: or "\w+")*)\)', skills)
    f = re.search(r'public const string Folder = "res://([A-Za-z0-9_/]+)"', tabela)
    ataque, exportados = None, []
    if a and f and "AttackTrailTable.For(" in skills:
        ataque = {"nomes": re.findall(r'"(\w+)"', a.group(1)), "pasta": "Client/" + f.group(1),
                  "origem": "Game.Skills.cs StartAttackTrails; AttackTrailTable.cs Folder"}
        pasta = cliente.joinpath(*f.group(1).split("/"))
        vistos = set()
        for arq in sorted((p for p in pasta.iterdir() if p.is_file() and p.name.lower().endswith(".json")), key=lambda p: p.name) if pasta.is_dir() else []:
            item = {"arquivo": arq.name}
            try:
                c = json.loads(arq.read_text(encoding="utf-8-sig"))
                clipe = c.get("clipe") if isinstance(c, dict) else None
                if not isinstance(clipe, str) or c.get("formato") != "bancada-composicao":
                    raise ValueError("nao e uma composicao da bancada")
                o = c.get("origem_bancada") if isinstance(c.get("origem_bancada"), dict) else {}
                item.update({"clipe": clipe, "composicao": o.get("composicao"), "revisao": o.get("revisao"), "sha256_origem": o.get("sha256"),
                             "rastros": sorted({l for l in (_lado_do_rastro(c, t) for t in c.get("trilhas") or []) if l})})
                if clipe in vistos:
                    item["erro"] = "ja ha um arquivo para o clipe %s: o jogo fica com o primeiro" % clipe
                vistos.add(clipe)
            except (OSError, ValueError, TypeError, AttributeError, KeyError) as err:   # arquivo com forma errada ("trilhas": 5) nao derruba o indice
                item = {"arquivo": arq.name, "erro": "nao deu para ler: %s" % (str(err)[:120] or type(err).__name__)}
            exportados.append(item)
    else:
        nao_lido.append("Game.Skills.cs / AttackTrailTable.cs: nao achei a condicao de StartAttackTrails ou a pasta (Folder)")
    return {"habilidade": habilidade, "ataque_normal": ataque, "exportados": exportados, "nao_lido": nao_lido}


def _cor_cs(args):
    """Os argumentos de um new Color(...) do C# ("1f, 0.72f, 0.2f" ou com alfa): ([r, g, b], alfa) ou None."""
    try:
        n = [float(x.strip().rstrip("fF")) for x in args.split(",")]
    except ValueError:
        return None
    if len(n) not in (3, 4) or not all(0 <= x <= 1 for x in n):
        return None
    return n[:3], (n[3] if len(n) == 4 else 1.0)


def habilidades():
    """O que o jogo faz no rastro de cada habilidade (F2-E1), lido dos .cs por expressao regular. Nada aqui e escrito a
    mao: o que nao foi achado fica vazio ou None e entra em nao_lido (quem usa recusa em vez de adivinhar).
      nomes      id -> nome da constante (ClassicSkills.cs), so as habilidades que aparecem abaixo
      clipes     id -> o clipe que o jogo pede (AnimationRules.SkillClip, as linhas "901 => \"SkillDown\"")
      rastro.padrao    a cor e o alfa de quem nao tem cor propria (Game.Skills.cs SkillTrailColor, a ultima linha)
      rastro.cores     id -> { cor [r, g, b], alfa, de }: SkillTrailColor (cor propria) e StrikeStyleOf (a cor do estilo
                       em WeaponStrikeVfx.cs); cor sem alfa escrito = alfa 1
      rastro.saturadas os ids que o jogo satura (StartSkillTrail: StrikeStyleOf nao nulo, ou a habilidade citada)
      rastro.saturado / rastro.comum   { miolo, forca } de WeaponTrail.Follow (Vfx.Glow e strength)
      rastro.viva      { fator, soma } de WeaponTrail.Vivid"""
    efeitos = RAIZ / "Client" / "Scripts" / "Effects"
    cs = ler(PERSIST / "ClassicSkills.cs")
    regras = ler(PERSIST / "AnimationRules.cs")
    skills = ler(RAIZ / "Client" / "Scripts" / "Game.Skills.cs")
    golpes = ler(efeitos / "WeaponStrikeVfx.cs")
    fita = ler(efeitos / "WeaponTrail.cs")
    nao_lido = []
    # ClassicSkills: "public const int A = 901, B = 902, ...;" (com comentarios no meio)
    ids = {}
    for decl in re.findall(r"public const int ([^;]+);", cs):
        for nome, num in re.findall(r"(\w+)\s*=\s*(\d+)", re.sub(r"//[^\n]*", "", decl)):
            ids[nome] = int(num)
    if not ids:
        nao_lido.append("ClassicSkills.cs: nao achei as constantes das habilidades")
    # AnimationRules.SkillClip: as linhas com numero do switch de fora
    clipes = {}
    m = re.search(r"static string SkillClip\(SkillTemplate s\) => s\.SkillId switch\s*\{(.*?)\n\s*_ =>", regras, re.S)
    for nums, clipe in re.findall(r'^\s*(\d+(?: or \d+)*) => "(\w+)"', m.group(1), re.M) if m else []:
        for n in nums.split(" or "):
            clipes[n] = clipe
    if not clipes:
        nao_lido.append("AnimationRules.cs: nao achei as linhas de SkillClip")
    # StrikeStyleOf: habilidade -> estilo; a cor do estilo em WeaponStrikeVfx.cs
    cores, estilos = {}, {}
    m = re.search(r"StrikeStyleOf\(int skillId\) => skillId switch\s*\{(.*?)\};", skills, re.S)
    for nome, estilo in re.findall(r"ClassicSkills\.(\w+) => WeaponStrikeVfx\.(\w+)", m.group(1)) if m else []:
        c = re.search(r"public static readonly StrikeStyle %s = new\([^;]*?new Color\(([^)]*)\)" % re.escape(estilo), golpes)
        cor = _cor_cs(c.group(1)) if c else None
        if nome in ids and cor:
            estilos[ids[nome]] = {"cor": cor[0], "alfa": cor[1], "de": "WeaponStrikeVfx.%s" % estilo}
        else:
            nao_lido.append("StrikeStyleOf: nao achei a habilidade %s ou a cor de WeaponStrikeVfx.%s" % (nome, estilo))
    if not estilos:
        nao_lido.append("Game.Skills.cs: nao achei StrikeStyleOf")
    # SkillTrailColor: cor propria (Classe.Membro, lida do arquivo da classe), depois a do estilo, depois a padrao
    padrao = None
    m = re.search(r"Color SkillTrailColor\(SkillTemplate s\) => s\.SkillId switch\s*\{(.*?)\};", skills, re.S)
    if m:
        for nome, classe, membro in re.findall(r"ClassicSkills\.(\w+) => (\w+)\.(\w+),", m.group(1)):
            c = re.search(r"public static readonly Color %s = new(?: Color)?\(([^)]*)\)" % re.escape(membro), ler(efeitos / (classe + ".cs")))
            cor = _cor_cs(c.group(1)) if c else None
            if nome in ids and cor:
                cores[str(ids[nome])] = {"cor": cor[0], "alfa": cor[1], "de": "%s.%s" % (classe, membro)}
            else:
                nao_lido.append("SkillTrailColor: nao achei a habilidade %s ou a cor %s.%s" % (nome, classe, membro))
        if "StrikeStyleOf(s.SkillId) is { } strike => strike.Color" in m.group(1):
            for i, e in estilos.items():
                cores.setdefault(str(i), e)
        else:
            nao_lido.append("SkillTrailColor: nao achei a linha que usa a cor do estilo (StrikeStyleOf)")
        d = re.search(r"_ => new Color\(([^)]*)\)", m.group(1))
        cor = _cor_cs(d.group(1)) if d else None
        if cor:
            padrao = {"cor": cor[0], "alfa": cor[1], "de": "Game.Skills.cs SkillTrailColor (padrao)"}
    if padrao is None:
        nao_lido.append("Game.Skills.cs: nao achei a cor padrao de SkillTrailColor")
    # StartSkillTrail: quem e saturado
    saturadas = []
    m = re.search(r"saturated: StrikeStyleOf\(s\.SkillId\) is not null \|\| s\.SkillId == ClassicSkills\.(\w+)\)", skills)
    if m and m.group(1) in ids and estilos:
        saturadas = sorted(set(estilos) | {ids[m.group(1)]})
    else:
        nao_lido.append("Game.Skills.cs: nao achei a condicao de saturado em StartSkillTrail")
    # WeaponTrail.Follow: miolo (Vfx.Glow) e forca; WeaponTrail.Vivid: o ajuste da saturacao
    g = re.search(r"Vfx\.Glow\(1f, saturated \? ([0-9.]+)f : ([0-9.]+)f\)", fita)
    f = re.search(r"power \?\? \(saturated \? ([0-9.]+)f : ([0-9.]+)f\)", fita)
    vv = re.search(r"sat \* ([0-9.]+)f \+ ([0-9.]+)f", fita)
    saturado = {"miolo": float(g.group(1)), "forca": float(f.group(1))} if g and f else None
    comum = {"miolo": float(g.group(2)), "forca": float(f.group(2))} if g and f else None
    if not (g and f):
        nao_lido.append("WeaponTrail.cs: nao achei o miolo (Vfx.Glow) ou a forca do rastro")
    if not vv:
        nao_lido.append("WeaponTrail.cs: nao achei o ajuste da saturacao em Vivid")
    usados = set(clipes) | set(cores) | {str(i) for i in saturadas}
    return {
        "nomes": {str(i): n for n, i in sorted(ids.items(), key=lambda x: x[1]) if str(i) in usados},
        "clipes": clipes,
        "rastro": {"padrao": padrao, "cores": cores, "saturadas": saturadas, "saturado": saturado, "comum": comum,
                   "viva": {"fator": float(vv.group(1)), "soma": float(vv.group(2))} if vv else None},
        "origem": "ClassicSkills.cs; AnimationRules.cs SkillClip; Game.Skills.cs StrikeStyleOf, SkillTrailColor, StartSkillTrail; "
                  "WeaponStrikeVfx.cs; WeaponTrail.cs Follow e Vivid",
        "nao_lido": nao_lido,
    }


def candidato():
    """O arquivo do candidato, se existe (o caminho completo nunca sai daqui: a pagina so ve o nome)."""
    c = CANDIDATO
    return c if c is not None and c.is_file() and c.suffix.lower() == ".glb" else None


def indice():
    cand = candidato()
    return {
        "heroi": "hero_knight.glb",
        "clipes": clipes_do_glb(HEROI),
        "aparencia": json.loads(ler(MODELOS / "Armas" / "aparencia.json")),
        "pegadas": json.loads(ler(MODELOS / "hero_knight.pegadas.json")),
        "itens": itens_do_jogo(),
        "duas_maos": duas_maos(),
        "mao_esquerda_armas": mao_esquerda(),
        "impacto": {"padrao": impacto_padrao()},
        "velocidades": velocidades(),
        "velocidade_do_golpe": velocidade_do_golpe(),
        "rastro_no_jogo": rastro_no_jogo(),
        "habilidades": habilidades(),
        "candidato": {"nome": cand.name, "clipes": clipes_do_glb(cand)} if cand else None,
    }


# ---------------------------------------------------------------------------------------------------- aprovacoes
LEIA = ("Registro da Bancada de Animacao (Tools/Bancada): o que o Diretor aprovou ou reprovou, um veredito por linha, "
        "o mais novo no fim. clipe = o clipe que tocou; nome = o nome pelo qual o jogo o pede; postura = a da arma; "
        "arma e mao_esquerda = os itens montados; avisos = o resumo dos avisos automaticos no momento do veredito; "
        "modelo = jogo (o heroi do jogo) ou candidato (o heroi novo em teste).")


def ler_aprovacoes(estrito=False):
    """O aprovacoes.json. Nao existe: lista vazia (sem veredito). Existe e nao se le: estrito (toda gravacao) =>
    K.AprovacoesIlegiveis, nunca uma lista vazia (os vereditos antigos nao podem sumir nem a trava abrir); so para mostrar
    (GET), a lista vazia com "ilegivel": true."""
    if not APROVACOES.exists():
        return {"_leia": LEIA, "registros": []}
    try:
        d = json.loads(APROVACOES.read_text(encoding="utf-8"))
        if isinstance(d, dict) and isinstance(d.get("registros"), list):
            return d
    except (OSError, ValueError):
        pass
    if estrito:
        raise K.AprovacoesIlegiveis("aprovacoes.json ilegivel: conserte antes de gravar")
    return {"_leia": LEIA, "registros": [], "ilegivel": True}


def texto(v, limite):
    if not isinstance(v, str):
        return ""
    v = "".join(c for c in v if c == "\n" or ord(c) >= 32)
    return v.strip()[:limite]


def validar(d):
    if not isinstance(d, dict):
        raise ValueError("corpo nao e um objeto")
    clipe, nome = d.get("clipe"), d.get("nome") or d.get("clipe")
    if not isinstance(clipe, str) or not NOME.match(clipe) or not isinstance(nome, str) or not NOME.match(nome):
        raise ValueError("clipe invalido")
    if d.get("veredito") not in VEREDITOS:
        raise ValueError("veredito tem de ser aprovado ou reprovado")
    postura = d.get("postura") or ""
    modelo = d.get("modelo") or "jogo"
    if modelo not in MODELOS_APROVACAO:
        raise ValueError("modelo tem de ser jogo ou candidato")
    if not isinstance(postura, str) or (postura and not NOME.match(postura)):
        raise ValueError("postura invalida")
    return {
        "data": datetime.datetime.now().strftime("%Y-%m-%d %H:%M"),
        "clipe": clipe, "nome": nome, "postura": postura,
        "arma": texto(d.get("arma"), 80), "mao_esquerda": texto(d.get("mao_esquerda"), 80),
        "veredito": d["veredito"], "nota": texto(d.get("nota"), 1000), "avisos": texto(d.get("avisos"), 800),
        "modelo": modelo,
    }


def validar_veredito(d):
    """O veredito (validar) e, se vier "composicao" (rodada 8), a revisao GRAVADA dela: o conteudo mandado tem de ser igual ao
    arquivo (o Diretor aprova o que esta gravado, nao uma edicao solta)."""
    reg = validar(d)
    if "composicao" not in d:
        return reg
    nome = d.get("composicao")
    if not K.nome_valido(nome):
        raise ValueError("composicao: nome invalido")
    atual = K.ler(nome)
    if atual is None:
        raise ValueError("nao ha a composicao %s gravada: grave antes de aprovar" % nome)
    rev = d.get("revisao")
    if not K._int(rev) or K.revisao_de(atual) != rev:
        raise ValueError("a revisao %s nao e a gravada (%d): grave antes de dar o veredito" % (json.dumps(rev), K.revisao_de(atual)))
    c = d.get("conteudo")
    if K.validar(c):
        raise ValueError("conteudo: a composicao vista na tela nao e valida")
    sem = lambda x: {k: v for k, v in K.normalizar(x).items() if k != "revisao"}
    if json.dumps(sem(c), sort_keys=True) != json.dumps(sem(atual), sort_keys=True):
        raise ValueError("a composicao na tela difere da gravada (revisao %d): grave antes de dar o veredito" % rev)
    reg.update({"tipo": "composicao", "composicao": K.existente(nome).stem, "revisao": int(rev),
                "resumo": texto(d.get("resumo"), 1500), "regras": texto(d.get("regras"), 300)})
    return reg


def gravar_captura(corpo):
    """{nome, png, pasta?}: grava saida/capturas/<nome>.png (ou saida/godot/<composicao>/<nome>.png com pasta
    "godot/<composicao>"). Devolve o caminho relativo a Tools/Bancada."""
    import base64
    import binascii
    if not isinstance(corpo, dict):
        raise ValueError("corpo invalido")
    nome = corpo.get("nome")
    if not isinstance(nome, str) or not NOME_CAPTURA.fullmatch(nome) or K.DISPOSITIVOS.fullmatch(nome):
        raise ValueError("nome: 1 a 80 letras sem acento, numeros, _ ou -")
    png = corpo.get("png")
    if not isinstance(png, str) or not png.startswith("data:image/png;base64,"):
        raise ValueError('png: "data:image/png;base64,..."')
    try:
        dados = base64.b64decode(png[len("data:image/png;base64,"):], validate=True)
    except (binascii.Error, ValueError):
        raise ValueError("png: base64 invalido")
    if not dados.startswith(PNG):
        raise ValueError("png: nao e um PNG")
    pasta = corpo.get("pasta")
    if pasta is None:
        destino, rel = CAPTURAS, "saida/capturas"
    else:
        m = PASTA_CAPTURA.fullmatch(pasta) if isinstance(pasta, str) else None
        if not m or K.DISPOSITIVOS.fullmatch(m.group(1)):
            raise ValueError('pasta: so "godot/<nome da composicao>"')
        destino, rel = AQUI / "saida" / "godot" / m.group(1), "saida/" + pasta
    destino.mkdir(parents=True, exist_ok=True)
    alvo = (destino / (nome + ".png"))
    if alvo.resolve().parent != destino.resolve():
        raise ValueError("nome invalido")
    fd, tmp = tempfile.mkstemp(dir=str(destino), prefix=".captura", suffix=".tmp")
    try:
        with os.fdopen(fd, "wb") as f:
            f.write(dados)
        os.replace(tmp, alvo)
    except BaseException:                                   # a escrita falhou: o temporario nao fica para tras
        if os.path.exists(tmp):
            os.unlink(tmp)
        raise
    return {"arquivo": "%s/%s.png" % (rel, nome), "bytes": len(dados)}


def gravar(reg):
    with TRAVA:
        d = ler_aprovacoes(estrito=True)                    # ilegivel: recusa; nunca regrava a partir de lista vazia
        d["_leia"] = LEIA
        d["registros"].append(reg)
        corpo = json.dumps(d, ensure_ascii=False, indent=1) + "\n"
        fd, tmp = tempfile.mkstemp(dir=str(AQUI), prefix=".aprovacoes", suffix=".tmp")
        with os.fdopen(fd, "w", encoding="utf-8", newline="\n") as f:
            f.write(corpo)
        os.replace(tmp, APROVACOES)
    return d


# ---------------------------------------------------------------------------------------------------- http
class Bancada(http.server.BaseHTTPRequestHandler):
    server_version = "Bancada/1"

    def log_message(self, fmt, *args):     # sem o endereco de quem pediu nem caminhos de maquina
        sys.stderr.write("  %s\n" % (fmt % args))

    def _envia(self, code, corpo, tipo, cache=False):
        self.send_response(code)
        self.send_header("Content-Type", tipo)
        self.send_header("Content-Length", str(len(corpo)))
        self.send_header("Cache-Control", "max-age=60" if cache else "no-store")
        self.send_header("X-Content-Type-Options", "nosniff")
        self.end_headers()
        if self.command != "HEAD":
            self.wfile.write(corpo)

    def _json(self, code, obj):
        self._envia(code, json.dumps(obj, ensure_ascii=False).encode("utf-8"), TIPOS[".json"])

    def _arquivo(self, base, rel, permitidos=None):
        # o nome pedido e conferido ANTES de virar caminho: "//maquina/pasta" ou "C:" fariam o Windows procurar fora
        # daqui (ate na rede) antes da checagem de pasta
        if not V.REL.match(rel) or ".." in rel.split("/"):
            return self._json(404, {"erro": "nao achei"})
        alvo = (base / rel).resolve()
        if base.resolve() not in alvo.parents or not alvo.is_file() or (permitidos and alvo.suffix.lower() not in permitidos):
            return self._json(404, {"erro": "nao achei"})
        self._envia(200, alvo.read_bytes(), TIPOS.get(alvo.suffix.lower(), "application/octet-stream"))

    def _video(self, alvo):
        """Um video com pedido por faixa: o <video> do navegador pede pedacos (Range) para pular no tempo."""
        total = alvo.stat().st_size
        ini, fim, code = 0, total - 1, 200
        faixa = (self.headers.get("Range") or "").strip()
        if faixa:
            m = FAIXA.match(faixa)
            if not m or (m.group(1) == "" and m.group(2) == ""):
                return self._sem_faixa(total)
            if m.group(1) == "":                        # bytes=-N: os N ultimos
                n = int(m.group(2))
                if n <= 0:
                    return self._sem_faixa(total)
                ini = max(0, total - n)
            else:
                ini = int(m.group(1))
                if m.group(2) != "":
                    fim = min(int(m.group(2)), total - 1)
            if ini >= total or ini > fim:
                return self._sem_faixa(total)
            code = 206
        n = fim - ini + 1
        self.send_response(code)
        self.send_header("Content-Type", V.EXT_VIDEO[alvo.suffix.lower()])
        self.send_header("Content-Length", str(n))
        self.send_header("Accept-Ranges", "bytes")
        if code == 206:
            self.send_header("Content-Range", "bytes %d-%d/%d" % (ini, fim, total))
        self.send_header("Cache-Control", "no-store")
        self.send_header("X-Content-Type-Options", "nosniff")
        self.end_headers()
        if self.command == "HEAD":
            return
        with open(alvo, "rb") as f:                       # em pedacos: o video inteiro nunca fica na memoria
            f.seek(ini)
            while n > 0:
                bloco = f.read(min(256 * 1024, n))
                if not bloco:
                    break
                try:
                    self.wfile.write(bloco)
                except (ConnectionError, OSError):          # o navegador desiste da faixa ao pular no tempo
                    return
                n -= len(bloco)

    def _sem_faixa(self, total):
        self.send_response(416)
        self.send_header("Content-Range", "bytes */%d" % total)
        self.send_header("Content-Length", "0")
        self.end_headers()

    def do_HEAD(self):
        self.do_GET()

    def _daqui(self):
        """So atende quem chamou pelo endereco local (um nome de fora apontado para ca nao le nada)."""
        porta = self.server.server_address[1]
        if (self.headers.get("Host") or "") in ("127.0.0.1:%d" % porta, "localhost:%d" % porta):
            return True
        self._json(403, {"erro": "endereco recusado"})
        return False

    def do_GET(self):
        if not self._daqui():
            return
        caminho = self.path.split("?", 1)[0]
        try:
            if caminho in ("/", "/index.html"):
                return self._arquivo(PAGINA, "index.html")
            if caminho == "/indice.json":
                return self._json(200, indice())
            if caminho == "/aprovacoes.json":
                return self._json(200, ler_aprovacoes())
            if caminho.startswith("/candidato/"):
                cand = candidato()
                # so o proprio arquivo: o nome pedido tem de ser exatamente o dele, sem pasta nenhuma no meio
                if cand is None or caminho[len("/candidato/"):] != cand.name:
                    return self._json(404, {"erro": "nao achei"})
                return self._arquivo(cand.parent, cand.name, {".glb"})
            if caminho == "/videos.json":
                return self._json(200, V.listar(VIDEOS))
            if caminho == "/referencias.json":
                return self._json(200, V.ler_referencias())
            if caminho == "/composicoes.json":
                return self._json(200, K.listar())
            if caminho == "/referencias-medidas.json":
                return self._json(200, Me.listar())
            if caminho.startswith("/referencia-medidas/"):
                d = Me.ler(urllib.parse.unquote(caminho[len("/referencia-medidas/"):]))
                return self._json(200, d) if d is not None else self._json(404, {"erro": "nao achei"})
            if caminho == "/perfis.json":
                return self._json(200, Me.listar_perfis())
            if caminho.startswith("/perfil/"):
                d = Me.ler_perfil(urllib.parse.unquote(caminho[len("/perfil/"):]))
                return self._json(200, d) if d is not None else self._json(404, {"erro": "nao achei"})
            if caminho.startswith("/composicao-versoes/"):
                d = K.listar_versoes(urllib.parse.unquote(caminho[len("/composicao-versoes/"):]))
                return self._json(200, d) if d is not None else self._json(404, {"erro": "nao achei"})
            if caminho.startswith("/composicao-versao/"):
                partes = urllib.parse.unquote(caminho[len("/composicao-versao/"):]).split("/")
                d = K.ler_versao(partes[0], int(partes[1])) if len(partes) == 2 and partes[1].isdigit() and len(partes[1]) <= 10 else None
                return self._json(200, d) if d is not None else self._json(404, {"erro": "nao achei"})
            if caminho.startswith("/composicao-alteracoes/"):
                nome = urllib.parse.unquote(caminho[len("/composicao-alteracoes/"):])
                if not K.nome_valido(nome):
                    return self._json(404, {"erro": "nao achei"})
                try:
                    return self._json(200, {"nome": nome, "alteracoes": K.ler_alteracoes(nome)})
                except ValueError as e:
                    return self._json(409, {"ok": False, "erro": str(e), "ilegivel": True})
            if caminho.startswith("/composicao/"):
                d = K.ler(urllib.parse.unquote(caminho[len("/composicao/"):]))
                return self._json(200, d) if d is not None else self._json(404, {"erro": "nao achei"})
            if caminho.startswith("/video/"):
                alvo = V.resolver(VIDEOS, urllib.parse.unquote(caminho[len("/video/"):]))
                if alvo is None:
                    return self._json(404, {"erro": "nao achei"})
                return self._video(alvo)
            if caminho.startswith("/modelos/"):
                return self._arquivo(MODELOS, caminho[len("/modelos/"):], DE_MODELOS)
            rel = caminho.lstrip("/")
            if rel and "/" not in rel and Path(rel).suffix in (".js", ".css", ".html"):
                return self._arquivo(PAGINA, rel)
            return self._json(404, {"erro": "nao achei"})
        except Exception as e:                              # nunca conexao muda: sempre uma resposta em JSON
            return self._json(500, {"erro": str(e.__class__.__name__)})

    def do_POST(self):
        try:
            return self._post()
        except Exception as e:                              # qualquer surpresa vira resposta, nunca conexao muda
            try:
                return self._json(500, {"erro": "falha interna: %s" % e.__class__.__name__})
            except OSError:
                return None

    def _post(self):
        if not self._daqui():
            return
        if self.path not in ("/aprovar", "/referencia", "/composicao", "/referencia-medidas", "/composicao-restaurar", "/captura"):
            return self._json(404, {"erro": "nao achei"})
        # so a propria pagina grava: origem local e corpo JSON (um formulario de outro site nao manda application/json)
        origem = self.headers.get("Origin")
        porta = self.server.server_address[1]
        if origem and origem not in ("http://127.0.0.1:%d" % porta, "http://localhost:%d" % porta):
            return self._json(403, {"erro": "origem recusada"})
        if not (self.headers.get("Content-Type") or "").startswith("application/json"):
            return self._json(415, {"erro": "mande application/json"})
        try:
            n = int(self.headers.get("Content-Length") or 0)
        except ValueError:
            n = -1
        limite = {"/composicao": K.LIMITE_BYTES, "/referencia-medidas": Me.LIMITE_BYTES, "/captura": CAPTURA_MAX,
                  "/aprovar": K.LIMITE_BYTES + 8192}.get(self.path, 8192)
        if n <= 0 or n > limite:
            return self._json(413, {"erro": "corpo vazio ou grande demais"})
        try:
            corpo = json.loads(self.rfile.read(n).decode("utf-8"))
            if self.path == "/referencia":
                acao, par = V.validar_par(corpo, VIDEOS)
            elif self.path == "/composicao":
                acao, nome, comp, subst = K.pedido(corpo)
                motivo, autorizado = K.extras_do_pedido(corpo)
            elif self.path == "/composicao-restaurar":
                if not isinstance(corpo, dict) or not K.nome_valido(corpo.get("nome")) or not K._int(corpo.get("revisao")):
                    raise ValueError("{nome, revisao, motivo?, autorizado_pelo_diretor?}")
                motivo, autorizado = K.extras_do_pedido(corpo)
            elif self.path == "/captura":
                pass
            elif self.path == "/referencia-medidas":
                nome, ref, subst = Me.pedido(corpo)
            else:
                reg = validar_veredito(corpo)
        except RecursionError:                              # JSON aninhado demais
            return self._json(400, {"erro": "corpo invalido"})
        except (ValueError, UnicodeDecodeError) as e:
            return self._json(400, {"erro": str(e)})
        except Exception as e:                              # entrada que a validacao nao previu: recusada, com resposta
            return self._json(400, {"erro": "corpo invalido (%s)" % e.__class__.__name__})
        if self.path == "/captura":
            try:
                r = gravar_captura(corpo)
            except ValueError as e:
                return self._json(400, {"erro": str(e)})
            return self._json(200, dict(r, ok=True, nao_prova="a aparencia final so se aprova no jogo (outra luz, outro desenho de particula, mistura de clipes)"))
        if self.path == "/composicao-restaurar":
            try:
                c = K.restaurar(corpo["nome"], corpo["revisao"], motivo, ler_aprovacoes(estrito=True), autorizado)
            except K.Travada as e:
                return self._json(423, {"ok": False, "erro": str(e), "travada": True})
            except K.AprovacoesIlegiveis as e:
                return self._json(423, {"ok": False, "erro": str(e), "ilegivel": True})
            except K.Conflito as e:
                return self._json(409, {"ok": False, "erro": str(e), "conflito": True})
            except ValueError as e:
                return self._json(400, {"erro": str(e)})
            avisos = c.pop("_avisos", [])
            return self._json(200, {"ok": True, "nome": c["nome"], "revisao": c["revisao"], "restaurada": int(corpo["revisao"]), "composicao": c, "avisos": avisos})
        if self.path == "/composicao":
            try:
                if acao == "apagar":
                    apagou = K.apagar(nome, ler_aprovacoes(estrito=True), autorizado, motivo)
                    return self._json(200 if apagou else 404, {"ok": apagou, "acao": acao, "nome": nome})
                g = K.gravar_revisao(nome, comp, subst, motivo, ler_aprovacoes(estrito=True), autorizado, "pagina")
            except K.Conflito as e:
                return self._json(409, {"ok": False, "erro": str(e), "conflito": True})
            except K.Travada as e:
                return self._json(423, {"ok": False, "erro": str(e), "travada": True})
            except K.AprovacoesIlegiveis as e:
                return self._json(423, {"ok": False, "erro": str(e), "ilegivel": True})
            return self._json(200, {"ok": True, "acao": acao, "nome": nome, "composicao": comp, "avisos": g["avisos"]})
        if self.path == "/referencia-medidas":
            try:
                Me.gravar(nome, ref, subst)
            except Me.Conflito as e:
                return self._json(409, {"ok": False, "erro": str(e), "conflito": True})
            return self._json(200, {"ok": True, "nome": nome})
        if self.path == "/referencia":
            d = V.gravar_par(acao, par)
            return self._json(200, {"ok": True, "acao": acao, "par": par, "total": len(d["pares"])})
        try:
            d = gravar(reg)
        except K.AprovacoesIlegiveis as e:
            return self._json(423, {"ok": False, "erro": str(e), "ilegivel": True})
        return self._json(200, {"ok": True, "registro": reg, "total": len(d["registros"])})


def main():
    ap = argparse.ArgumentParser(description="Bancada de Animacao (servidor local)")
    ap.add_argument("--porta", type=int, default=8766)
    ap.add_argument("--abrir", action="store_true", help="abre a pagina no navegador depois de ligar")
    ap.add_argument("--videos", default=None,
                    help="pasta dos videos de referencia (.mp4 .webm .mov); padrao: Research/VideosMU (fora do git)")
    ap.add_argument("--candidato", default=None,
                    help="heroi candidato para o antes e depois (.glb); padrao: Tools/Bancada/saida/candidatos/hero_knight.glb")
    a = ap.parse_args()
    global CANDIDATO
    CANDIDATO = Path(a.candidato).resolve() if a.candidato else (CANDIDATOS / "hero_knight.glb").resolve()
    print("Candidato: %s" % ("%s (presente)" % CANDIDATO.name if candidato() else "nenhum"), flush=True)
    global VIDEOS
    VIDEOS = Path(a.videos).resolve() if a.videos else VIDEOS_PADRAO.resolve()
    print("Videos de referencia: %s" % ("%d na pasta %s" % (len(V.listar(VIDEOS)["videos"]), VIDEOS.name) if VIDEOS.is_dir() else "sem videos"), flush=True)
    srv = http.server.ThreadingHTTPServer(("127.0.0.1", a.porta), Bancada)
    url = "http://127.0.0.1:%d/" % a.porta
    print("Bancada de Animacao em %s  -  feche esta janela (ou Ctrl+C) para desligar." % url, flush=True)
    if a.abrir:
        threading.Timer(0.6, lambda: webbrowser.open(url)).start()
    try:
        srv.serve_forever()
    except KeyboardInterrupt:
        pass
    finally:
        srv.server_close()


if __name__ == "__main__":
    main()
