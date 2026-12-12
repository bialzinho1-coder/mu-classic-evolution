# -*- coding: utf-8 -*-
"""Bancada de Animacao: as composicoes de efeito (Tools/Bancada/composicoes/<nome>.json, vao para o git).

O formato e a validacao sao os de pagina/composicao.js: a MESMA regra dos dois lados. testes/casos_composicao.json e
lido pelo teste do Node (validar_composicao.mjs) e pelo do Python (validar_composicao.py); os dois tem de dar o mesmo
veredito em todos os casos. O nome vira caminho so depois da expressao regular; gravacao atomica.
Campo, bloco, tipo de ancora e tipo de evento desconhecidos sao conservados (nada se perde ao regravar).
Valor desconhecido de lista fechada (direcao, ponto, lado, forma do quando/onde) num tipo conhecido: conservado (nome
simples); origem desconhecida: tratada como "manual". Um unico evento "acerto". Texto com substituto solto e numero que
nao cabe num double sao recusados em todo o arquivo.
"""
import json
import os
import re
import tempfile
import threading
from pathlib import Path

AQUI = Path(__file__).resolve().parent
PASTA = AQUI / "composicoes"
FORMATO = "bancada-composicao"
VERSAO = 1
VERSAO_MENOR = 4
UNIDADES = {
    "tempo": "fracao do clipe (0 a 1); escala com a velocidade do golpe",
    "persistencia": "s de tempo real (como o keep do WeaponTrail); NAO escala com a velocidade do golpe",
    "vida": "s de tempo real (a vida das particulas da rajada, como a persistencia); NAO escala com a velocidade do golpe",
    "atraso": "atraso_s da rajada: s do clipe a 1x; escala com a velocidade do golpe (vida e persistencia NAO escalam)",
    "comprimento": "m do jogo (modelo x 1,8)",
    "eixos": "espaco do modelo do heroi (.glb), mao direita como glTF e Godot: +X = frente do heroi, +Y = alto, +Z = lado direito do heroi (esquerda = Z negativo)",
}
# v1.2 (F2-E1 e F2-E2): as unidades que so entram no arquivo que tem um bloco "clarao" (as mesmas de composicao.js)
UNIDADES_CLARAO = {
    "curva": "chaves [t, v, forma?]: t em s de tempo real desde o disparo; NAO escala com a velocidade do golpe; forma do trecho que comeca na chave: linear (padrao) ou sai_cubica",
    "energia": "energia da luz do clarao (light_energy do OmniLight3D do jogo); alcance em m do jogo",
}
NOME = re.compile(r"[A-Za-z0-9_-]{1,60}")          # sempre com fullmatch (re.match com $ aceita "\n" no fim)
ID = re.compile(r"[A-Za-z0-9_]{1,40}")
CLIPE = re.compile(r"[A-Za-z0-9_]{1,60}")
POSTURA = re.compile(r"[A-Za-z0-9_]{0,20}")
COR = re.compile(r"#[0-9a-fA-F]{6}")
DISPOSITIVOS = re.compile(r"(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])", re.I)
ORIGENS = ("regra", "proposta", "manual", "ajuste_do_ciclo")
BLOCOS = ("rastro", "rajada", "clarao", "peca")
FORMAS = ("linear", "sai_cubica")                       # as formas de trecho da CURVA (pagina/curvas.js)
TEMPOS = ("real_s",)                                    # "fracao_clipe" na curva do clarao: forma reservada (conservada no arquivo e ainda nao desenhada)
FAIXA_DA_CURVA = {"t_min": 0, "t_max": 5, "chaves_min": 1, "chaves_max": 32}
FAIXA_V12 = {"miolo": (0, 2), "alcance_max": 20, "energia": (0, 16)}      # faixas de FORMATO, nao de qualidade
TIPOS_ANCORA = ("osso", "mao", "arma", "alvo", "mundo", "heroi")
PONTOS_ALVO = ("base", "centro", "peito", "cabeca")
TIPOS_ALVO = ("boneco",)
DIRECOES = ("normal_do_alvo", "contra_a_lamina", "para_cima")
EVENTOS = ("acerto",)
LADOS = ("direita", "esquerda")
PONTOS_ARMA = ("base", "ponta", "lamina")
MAIOR_INTEIRO = 9007199254740991                        # 2^53 - 1, o mesmo de composicao.js
MAIOR_DOUBLE = 1.7976931348623157e308
MAX = {"ancoras": 16, "trilhas": 16, "eventos": 8, "texto": 400, "particulas": 512, "semente": 2147483647, "revisao": 1000000000,
       "habilidade": 999999}
CAMPOS = {
    "raiz": ["formato", "versao", "versao_menor", "nome", "clipe", "nome_no_jogo", "habilidade", "postura", "armas", "armadura", "unidades",
             "alvo", "ancoras", "trilhas", "eventos", "nota", "revisao"],
    "alvo": ["tipo", "ligado", "distancia", "lateral", "altura", "raio"],
    "armas": ["direita", "esquerda"],
    "osso": ["id", "tipo", "osso", "deslocamento"], "mao": ["id", "tipo", "mao", "deslocamento"],
    "arma": ["id", "tipo", "arma", "ponto", "fracao", "deslocamento"],
    "alvo_ancora": ["id", "tipo", "ponto", "deslocamento"], "mundo": ["id", "tipo", "posicao"], "heroi": ["id", "tipo", "deslocamento"],
    "peca": ["id", "bloco", "ligado", "no_jogo_hoje", "fonte", "quando", "duracao", "tempo", "onde", "raio", "altura", "angulo", "base",
             "eixo_do_giro", "giro", "escala", "opacidade", "material", "material_parametros", "cor", "forca", "revelar", "esconder_original", "nota"],
    "fonte_catalogo": ["catalogo", "parametros"], "fonte_arma": ["arma", "pivo"], "onde_peca": ["ancora", "seguir"],
    "curva_peca": ["tempo", "chaves", "repetir"],
    "rajada": ["id", "bloco", "ligado", "no_jogo_hoje", "quando", "onde", "quantidade", "vida", "direcao", "abertura", "velocidade_min",
               "velocidade_max", "gravidade", "tamanho_min", "tamanho_max", "tamanho_fim", "cor_inicio", "cor_fim", "opacidade_inicio",
               "opacidade_fim", "semente", "nota"],
    "quando": ["evento", "atraso_s", "em"],
    "onde": ["ancora", "contato", "desde"],
    "rastro": ["id", "bloco", "de", "ate", "ligado", "no_jogo_hoje", "inicio", "fim", "persistencia", "cor", "opacidade", "forca",
               "saturar", "miolo", "nota"],
    "clarao": ["id", "bloco", "ligado", "no_jogo_hoje", "quando", "onde", "cor", "alcance", "energia", "nota"],
    "onde_clarao": ["ancora", "seguir", "contato"],
    "curva": ["tempo", "chaves"],
    "acerto": ["id", "tipo", "em"],
    "valor": ["valor", "origem", "ciclo"],
}
VALORES_RASTRO = ("inicio", "fim", "persistencia", "cor", "opacidade", "forca")
VALORES_RASTRO_V12 = ("saturar", "miolo")               # opcionais: sem eles vale false e 0,3
VALORES_RAJADA = ("quantidade", "vida", "direcao", "abertura", "velocidade_min", "velocidade_max", "gravidade", "tamanho_min", "tamanho_max",
                  "tamanho_fim", "cor_inicio", "cor_fim", "opacidade_inicio", "opacidade_fim", "semente")
VALORES_ALVO = ("distancia", "lateral", "altura", "raio")
# ---- v1.3 (F2-E3): o bloco "peca". As mesmas regras de pagina/composicao.js (validarPeca); o catalogo e o mesmo arquivo. ----
UNIDADES_PECA = {
    "peca": "raio e altura em m do jogo; angulo, giro e base em graus (angulo: em volta do eixo vertical do heroi, 0 = frente (+X), positivo vai para a direita (+Z); base: [rx, ry, rz] na ordem YXZ); escala: fator; opacidade de 0 a 1",
    "relogio_da_peca": "o campo tempo da peca vale para duracao e para o t das chaves de todas as curvas dela: real_s = s de tempo real desde o disparo (NAO escala com a velocidade do golpe); fracao_clipe = fracao do clipe desde o disparo (escala com o golpe)",
}
# ---- v1.4 (F2-E5): "material_parametros" na peca. As mesmas regras e os mesmos padroes de pagina/composicao.js. ----
UNIDADES_MATERIAL = {
    "material_parametros": "borda, miolo e ponta do material da peca, cada um de 0 a 1 (edge_soft, core_white e tip_boost do shader do jogo; na sombra so a borda); o que falta vale o padrao do material: brilho e brilho_frente 0,6; 0,6; 0; sombra borda 0,5",
}
PARAMETROS_DO_MATERIAL = ("borda", "miolo", "ponta")
MATERIAL_PADRAO = {"brilho": {"borda": 0.6, "miolo": 0.6, "ponta": 0}, "brilho_frente": {"borda": 0.6, "miolo": 0.6, "ponta": 0}, "sombra": {"borda": 0.5}}
FAIXA_V14 = {"material_parametros": (0, 1)}
RELOGIOS = ("real_s", "fracao_clipe")
FAIXA_DA_FRACAO = {"t_min": 0, "t_max": 2}
FAIXA_V13 = {"duracao": {"real_s": 10, "fracao_clipe": 2}, "pivo": (0, 1), "base": 360,
             "curvas": {"raio": (-10, 10), "altura": (-10, 10), "angulo": (-36000, 36000), "giro": (-36000, 36000), "escala": (0, 10),
                        "opacidade": (0, 1), "forca": (0, 4), "revelar": (0, 2)}}
MATERIAIS = ("brilho", "brilho_frente", "sombra", "proprio")
EIXOS = ("x", "y", "z")
VALORES_PECA = ("duracao", "base", "eixo_do_giro", "material", "esconder_original")
CURVAS_PECA = ("raio", "altura", "angulo", "giro", "escala", "opacidade", "cor", "forca", "revelar")
CATALOGO = json.loads((AQUI / "perfis" / "catalogo_pecas.json").read_text(encoding="utf-8"))
NOMES_DO_CATALOGO = tuple(e["nome"] for e in CATALOGO["pecas"])


def entrada_do_catalogo(nome):
    """A entrada de perfis/catalogo_pecas.json com esse nome, ou None."""
    return next((e for e in CATALOGO["pecas"] if isinstance(nome, str) and e["nome"] == nome), None)


def _campos_ancora(tipo):
    return CAMPOS["alvo_ancora" if tipo == "alvo" else tipo]
LIMITE_BYTES = 32768
TRAVA = threading.Lock()


def _num(x):
    """Numero finito que cabe num double (um inteiro de 400 digitos nao cabe: no JavaScript vira Infinity)."""
    return isinstance(x, (int, float)) and not isinstance(x, bool) and x == x and abs(x) <= MAIOR_DOUBLE


def _int(x):
    """Inteiro do JSON: 903 e 903.0 valem (no JavaScript o JSON nao distingue); ate 2^53 - 1."""
    if not _num(x) or abs(x) > MAIOR_INTEIRO:
        return False
    return isinstance(x, int) or x.is_integer()


def _nome(x):
    """Valor desconhecido de lista fechada: so nome simples."""
    return _texto(x, ID)


def _solto(s):
    return any(0xD800 <= ord(ch) <= 0xDFFF for ch in s)


def texto_e_numeros(c):
    """Todo texto e numero do arquivo (inclusive campos desconhecidos): substituto solto nao grava em UTF-8; numero fora
    do double nao volta como JSON. Primeira falha ou None. Sem recursao (a mesma de composicao.js textoENumeros)."""
    pilha = [(c, "raiz")]
    while pilha:
        x, onde = pilha.pop()
        if isinstance(x, str):
            if _solto(x):
                return "%s: texto com caractere invalido (substituto UTF-16 solto)" % onde
        elif isinstance(x, bool) or x is None:
            pass
        elif isinstance(x, (int, float)):
            if not _num(x):
                return "%s: numero grande demais (nao cabe num double)" % onde
        elif isinstance(x, list):
            pilha.extend((y, "%s[%d]" % (onde, i)) for i, y in enumerate(x))
        elif isinstance(x, dict):
            for k, y in x.items():
                if _solto(k):
                    return "%s: nome de campo com caractere invalido (substituto UTF-16 solto)" % onde
                pilha.append((y, "%s.%s" % (onde, k)))
    return None


def _texto(x, er):
    return isinstance(x, str) and er.fullmatch(x) is not None


def _obj(x):
    return isinstance(x, dict)


def nome_valido(nome):
    return _texto(nome, NOME) and DISPOSITIVOS.fullmatch(nome) is None


def validar(c):
    """Lista de erros (vazia = valida). As mesmas regras de composicao.js validar()."""
    e = []

    def ok(cond, msg):
        if not cond:
            e.append(msg)
        return cond

    if not ok(_obj(c), "a composicao tem de ser um objeto"):
        return e
    ruim = texto_e_numeros(c)
    if ruim:
        e.append(ruim)
    ok(c.get("formato") == FORMATO, 'formato tem de ser "%s"' % FORMATO)
    if not ok(_int(c.get("versao")) and c.get("versao") == VERSAO, "versao principal %s nao suportada: esta bancada le a versao %d" % (json.dumps(c.get("versao")), VERSAO)):
        return e
    if "versao_menor" in c:
        ok(_int(c["versao_menor"]) and c["versao_menor"] >= 0, "versao_menor: inteiro de 0 para cima")
    ok(nome_valido(c.get("nome")), "nome: 1 a 60 letras sem acento, numeros, _ ou - (e nao um nome reservado do Windows)")
    ok(_texto(c.get("clipe"), CLIPE), "clipe: 1 a 60 letras sem acento, numeros ou _")
    if "nome_no_jogo" in c:
        ok(_texto(c["nome_no_jogo"], CLIPE), "nome_no_jogo: 1 a 60 letras sem acento, numeros ou _")
    if "habilidade" in c:
        ok(_int(c["habilidade"]) and 1 <= c["habilidade"] <= MAX["habilidade"], "habilidade: id da habilidade, inteiro de 1 a %d" % MAX["habilidade"])
    ok(_texto(c.get("postura"), POSTURA), "postura: ate 20 letras sem acento, numeros ou _")
    armas = c.get("armas")
    if ok(_obj(armas), "armas: { direita, esquerda }"):
        for l in ("direita", "esquerda"):
            x = armas.get(l, "falta")
            ok(x is None or (_int(x) and 0 <= x < 10 ** 6), "armas.%s: id do item ou null" % l)
    ok(isinstance(c.get("armadura"), bool), "armadura: true ou false")
    if "unidades" in c:
        ok(_obj(c["unidades"]), "unidades: objeto")
    if "nota" in c:
        ok(isinstance(c["nota"], str) and len(c["nota"]) <= MAX["texto"], "nota: texto ate %d" % MAX["texto"])
    if "revisao" in c:
        ok(_int(c["revisao"]) and 1 <= c["revisao"] <= MAX["revisao"], "revisao: inteiro de 1 a %d (o servidor numera)" % MAX["revisao"])

    def valor(o, nome, teste, msg):
        if not ok(_obj(o) and "valor" in o, "%s: { valor, origem }" % nome):
            return False
        ok(o.get("origem") in ORIGENS or _nome(o.get("origem")), '%s.origem: "regra", "proposta", "manual" ou "ajuste_do_ciclo" (outro nome simples: manual)' % nome)
        return ok(teste(o["valor"]), "%s.valor: %s" % (nome, msg))

    def entre(a, b):
        return lambda x: _num(x) and a <= x <= b

    def fechado(x, lista, msg):
        """Valor conhecido: True; nome simples desconhecido: conservado (False, sem erro); outra coisa: erro."""
        return ok((isinstance(x, str) and x in lista) or _nome(x), msg) and x in lista

    alvo = c.get("alvo")
    if "alvo" in c and ok(_obj(alvo), "alvo: objeto") and ok(isinstance(alvo.get("tipo"), str), "alvo.tipo: texto") and alvo["tipo"] in TIPOS_ALVO:
        ok(isinstance(alvo.get("ligado"), bool), "alvo.ligado: true ou false")
        valor(alvo.get("distancia"), "alvo.distancia", entre(0.3, 20), "m do jogo, de 0,3 a 20")
        valor(alvo.get("lateral"), "alvo.lateral", entre(-10, 10), "m do jogo, de -10 a 10")
        valor(alvo.get("altura"), "alvo.altura", entre(0.3, 5), "m do jogo, de 0,3 a 5")
        valor(alvo.get("raio"), "alvo.raio", entre(0.05, 2), "m do jogo, de 0,05 a 2")
    ev_ids = set(ev["id"] for ev in c.get("eventos") or [] if _obj(ev) and isinstance(ev.get("id"), str)) if isinstance(c.get("eventos"), list) else set()

    ids = set()

    def novo_id(i, onde):
        if not ok(_texto(i, ID), "%s.id: letras, numeros ou _ (ate 40)" % onde):
            return
        ok(i.lower() not in ids, "%s.id repetido: %s" % (onde, i))
        ids.add(i.lower())

    anc = set()
    lista = c.get("ancoras")
    if ok(isinstance(lista, list) and len(lista) <= MAX["ancoras"], "ancoras: lista de ate %d" % MAX["ancoras"]):
        for i, a in enumerate(lista):
            onde = "ancoras[%d]" % i
            if not ok(_obj(a), "%s: objeto" % onde):
                continue
            novo_id(a.get("id"), onde)
            if isinstance(a.get("id"), str):
                anc.add(a["id"])
            t = a.get("tipo")
            if not ok(isinstance(t, str), "%s.tipo: texto" % onde) or t not in TIPOS_ANCORA:
                continue                                        # tipo desconhecido: conservado
            if "deslocamento" in a:
                d = a["deslocamento"]
                ok(isinstance(d, list) and len(d) == 3 and all(_num(x) and abs(x) <= 5 for x in d), "%s.deslocamento: [x, y, z] em m do jogo (ate 5)" % onde)
            if t == "osso":
                ok(_texto(a.get("osso"), ID), "%s.osso: nome do osso" % onde)
            elif t == "mao":
                fechado(a.get("mao"), LADOS, '%s.mao: "direita" ou "esquerda"' % onde)
            elif t == "alvo":
                fechado(a.get("ponto"), PONTOS_ALVO, '%s.ponto: "base", "centro", "peito" ou "cabeca"' % onde)
            elif t == "mundo":
                d = a.get("posicao")
                ok(isinstance(d, list) and len(d) == 3 and all(_num(x) and abs(x) <= 50 for x in d), "%s.posicao: [x, y, z] em m do jogo (ate 50)" % onde)
            elif t == "heroi":
                pass                                            # o chao sob a raiz do heroi: so o deslocamento opcional
            else:
                fechado(a.get("arma"), LADOS, '%s.arma: "direita" ou "esquerda"' % onde)
                if fechado(a.get("ponto"), PONTOS_ARMA, '%s.ponto: "base", "ponta" ou "lamina"' % onde) and a["ponto"] == "lamina":
                    valor(a.get("fracao"), onde + ".fracao", lambda x: _num(x) and 0 <= x <= 1, "de 0 (cabo) a 1 (ponta)")

    def fr(x):
        return _num(x) and -1 <= x <= 2

    def quando(q, onde):
        # forma desconhecida (nenhuma chave conhecida): conservada; as duas formas juntas: erro
        if ok(_obj(q) and not ("evento" in q and "em" in q), "%s.quando: { evento, atraso_s } ou { em }" % onde):
            if "evento" in q:
                ok(isinstance(q["evento"], str) and q["evento"] in ev_ids, "%s.quando.evento: evento que nao existe" % onde)
                valor(q.get("atraso_s"), onde + ".quando.atraso_s", entre(-2, 2), "s do clipe a 1x, de -2 a 2")
            elif "em" in q:
                valor(q.get("em"), onde + ".quando.em", fr, "fracao do clipe")

    def curva(cv, onde, vmin, vmax):
        """Uma CURVA (pagina/curvas.js): { tempo?, chaves: [[t, v, forma?]] }, t estritamente crescente; v de vmin a vmax."""
        F = FAIXA_DA_CURVA
        if "tempo" in cv:
            fechado(cv["tempo"], TEMPOS, '%s.tempo: "real_s" (outro nome simples e conservado e nao desenhado)' % onde)
        ch = cv.get("chaves")
        if not ok(isinstance(ch, list) and F["chaves_min"] <= len(ch) <= F["chaves_max"], "%s.chaves: lista de %d a %d chaves [t, valor] ou [t, valor, forma]" % (onde, F["chaves_min"], F["chaves_max"])):
            return
        antes = None
        for i, k in enumerate(ch):
            if not ok(isinstance(k, list) and len(k) in (2, 3) and _num(k[0]) and F["t_min"] <= k[0] <= F["t_max"] and _num(k[1]) and vmin <= k[1] <= vmax,
                      "%s.chaves[%d]: [t, valor] ou [t, valor, forma], t em s de %s a %s, valor de %s a %s" % (onde, i, F["t_min"], F["t_max"], vmin, vmax)):
                antes = None
                continue
            if len(k) == 3:
                fechado(k[2], FORMAS, '%s.chaves[%d]: forma "linear" ou "sai_cubica" (outro nome simples e conservado e nao desenhado)' % (onde, i))
            if antes is not None:
                ok(k[0] > antes, "%s.chaves[%d]: o t de cada chave tem de ser maior que o da anterior" % (onde, i))
            antes = k[0]

    def clarao(t, onde):
        w = t.get("onde")
        quando(t.get("quando"), onde)
        # { ancora, seguir? }; "contato" e forma reservada (conservada no arquivo e ainda nao desenhada); os dois juntos: erro
        if ok(_obj(w) and not ("ancora" in w and "contato" in w), "%s.onde: { ancora, seguir? } (contato: reservado, sozinho)" % onde):
            if "ancora" in w:
                ok(isinstance(w["ancora"], str) and w["ancora"] in anc, "%s.onde.ancora: ancora que nao existe" % onde)
            elif "contato" in w:
                fechado(w["contato"], LADOS, '%s.onde.contato: "direita" ou "esquerda" (reservado)' % onde)
            if "seguir" in w:
                valor(w["seguir"], onde + ".onde.seguir", lambda x: isinstance(x, bool), "true ou false (true: reservado)")
        valor(t.get("cor"), onde + ".cor", lambda x: _texto(x, COR), '"#rrggbb"')
        valor(t.get("alcance"), onde + ".alcance", lambda x: _num(x) and 0 < x <= FAIXA_V12["alcance_max"], "m do jogo, mais de 0 e ate %d" % FAIXA_V12["alcance_max"])
        if valor(t.get("energia"), onde + ".energia", _obj, "uma curva { tempo?, chaves }"):
            curva(t["energia"]["valor"], onde + ".energia.valor", FAIXA_V12["energia"][0], FAIXA_V12["energia"][1])

    def curva_da_peca(cv, onde, relogio, chave, msg_valor):
        """Uma CURVA da peca: { tempo?, chaves, repetir? }; o tempo, quando escrito, e o relogio da peca."""
        F = FAIXA_DA_CURVA
        tmax = FAIXA_DA_FRACAO["t_max"] if relogio == "fracao_clipe" else F["t_max"]
        if "tempo" in cv:
            ok(isinstance(cv["tempo"], str) and cv["tempo"] == relogio, '%s.tempo: tem de ser o relogio da peca ("%s")' % (onde, relogio))
        if "repetir" in cv:
            ok(isinstance(cv["repetir"], bool), "%s.repetir: true ou false" % onde)
        ch = cv.get("chaves")
        if not ok(isinstance(ch, list) and F["chaves_min"] <= len(ch) <= F["chaves_max"], "%s.chaves: lista de %d a %d chaves" % (onde, F["chaves_min"], F["chaves_max"])):
            return
        antes = None
        inteira = True
        for i, k in enumerate(ch):
            if not ok(isinstance(k, list) and len(k) in (2, 3) and _num(k[0]) and 0 <= k[0] <= tmax and chave(k[1]),
                      "%s.chaves[%d]: [t, valor] ou [t, valor, forma], t de 0 a %s no relogio da peca, valor %s" % (onde, i, tmax, msg_valor)):
                antes = None
                inteira = False
                continue
            if len(k) == 3:
                fechado(k[2], FORMAS, '%s.chaves[%d]: forma "linear" ou "sai_cubica"' % (onde, i))
            if antes is not None:
                ok(k[0] > antes, "%s.chaves[%d]: o t de cada chave tem de ser maior que o da anterior" % (onde, i))
            antes = k[0]
        if inteira and cv.get("repetir") is True:
            ok(len(ch) >= 2, "%s.repetir: o laco pede pelo menos duas chaves" % onde)

    def peca(t, onde):
        f = t.get("fonte")
        w = t.get("onde")
        entrada = None
        arma = False
        # { catalogo, parametros? } ou { arma, pivo? }; as duas juntas: erro; nenhuma: conservada, nao desenhada
        if ok(_obj(f) and not ("catalogo" in f and "arma" in f), "%s.fonte: { catalogo, parametros? } ou { arma, pivo? }" % onde):
            if "catalogo" in f:
                ok("pivo" not in f, "%s.fonte.pivo: so com arma" % onde)
                if fechado(f["catalogo"], NOMES_DO_CATALOGO, "%s.fonte.catalogo: nome do catalogo de pecas" % onde):
                    entrada = entrada_do_catalogo(f["catalogo"])
                if "parametros" in f and ok(_obj(f["parametros"]), "%s.fonte.parametros: objeto { nome: { valor, origem } }" % onde) and entrada:
                    for pr in entrada["parametros"]:
                        if pr["nome"] in f["parametros"]:
                            valor(f["parametros"][pr["nome"]], "%s.fonte.parametros.%s" % (onde, pr["nome"]),
                                  lambda x, pr=pr: _num(x) and pr["maior_que"] < x <= pr["ate"], "%s, mais de %s e ate %s" % (pr["unidade"], pr["maior_que"], pr["ate"]))
            elif "arma" in f:
                arma = True
                ok("parametros" not in f, "%s.fonte.parametros: so com catalogo" % onde)
                fechado(f["arma"], LADOS, '%s.fonte.arma: "direita" ou "esquerda"' % onde)
                if "pivo" in f:
                    valor(f["pivo"], onde + ".fonte.pivo", entre(FAIXA_V13["pivo"][0], FAIXA_V13["pivo"][1]), "fracao da lamina, de 0 (base) a 1 (ponta)")
        quando(t.get("quando"), onde)
        relogio = "real_s"
        if "tempo" in t:
            if ok(isinstance(t["tempo"], str) and (t["tempo"] in RELOGIOS or _nome(t["tempo"])), '%s.tempo: "real_s" ou "fracao_clipe"' % onde):
                relogio = t["tempo"]
        dmax = FAIXA_V13["duracao"].get(relogio, FAIXA_V13["duracao"]["real_s"])
        valor(t.get("duracao"), onde + ".duracao", lambda x: _num(x) and 0 < x <= dmax, "no relogio da peca, mais de 0 e ate %s" % dmax)
        if ok(_obj(w), "%s.onde: { ancora, seguir? }" % onde):
            if "ancora" in w:
                ok(isinstance(w["ancora"], str) and w["ancora"] in anc, "%s.onde.ancora: ancora que nao existe" % onde)
            if "seguir" in w:
                valor(w["seguir"], onde + ".onde.seguir", lambda x: isinstance(x, bool), "true ou false")
        if "base" in t:
            valor(t["base"], onde + ".base", lambda x: isinstance(x, list) and len(x) == 3 and all(_num(y) and abs(y) <= FAIXA_V13["base"] for y in x), "[rx, ry, rz] em graus")
        if "eixo_do_giro" in t:
            valor(t["eixo_do_giro"], onde + ".eixo_do_giro", lambda x: (isinstance(x, str) and x in EIXOS) or _nome(x), '"x", "y" ou "z"')
        material = "proprio" if arma else (entrada["material_padrao"] if entrada else None)
        if "material" in t and valor(t["material"], onde + ".material", lambda x: (isinstance(x, str) and x in MATERIAIS) or _nome(x), '"brilho", "brilho_frente", "sombra" ou "proprio"'):
            material = t["material"]["valor"]
            if material == "proprio":
                ok(arma or not _obj(f) or "catalogo" not in f, '%s.material: "proprio" so com a copia da arma' % onde)
            elif entrada and material in MATERIAIS:
                ok(material in entrada["materiais"], '%s.material: "%s" nao e material da peca "%s" no catalogo' % (onde, material, entrada["nome"]))
        # v1.4: { borda?, miolo?, ponta? }, cada um { valor, origem } de 0 a 1; na sombra so a borda; nunca com "proprio"
        if "material_parametros" in t:
            mp = t["material_parametros"]
            a, b = FAIXA_V14["material_parametros"]
            ok(material != "proprio", '%s.material_parametros: nao pode existir com material "proprio" (o material da arma nao tem esses parametros)' % onde)
            if ok(_obj(mp), "%s.material_parametros: objeto { borda?, miolo?, ponta? }, cada um { valor, origem }" % onde):
                # chave desconhecida e ERRO (nao e conservada): o leitor do jogo recusa a peca por ela, e com a peca a composicao inteira
                for k in mp:
                    ok(k in PARAMETROS_DO_MATERIAL, "%s.material_parametros.%s: parametro desconhecido (so borda, miolo e ponta)" % (onde, k))
                for k in PARAMETROS_DO_MATERIAL:
                    if k not in mp:
                        continue
                    if material == "sombra":
                        ok(k == "borda", '%s.material_parametros.%s: a "sombra" so tem "borda"' % (onde, k))
                    valor(mp[k], "%s.material_parametros.%s" % (onde, k), entre(a, b), "de %s a %s" % (a, b))
        for k, (a, b) in FAIXA_V13["curvas"].items():
            if k not in t:
                continue
            if k == "forca":
                ok(material != "proprio", '%s.forca: nao pode existir com material "proprio"' % onde)
            if valor(t[k], "%s.%s" % (onde, k), _obj, "uma curva { tempo?, chaves, repetir? }"):
                curva_da_peca(t[k]["valor"], "%s.%s.valor" % (onde, k), relogio, entre(a, b), "de %s a %s" % (a, b))
        if "cor" in t:
            ok(material != "proprio", '%s.cor: nao pode existir com material "proprio"' % onde)
            if valor(t["cor"], onde + ".cor", _obj, "um gradiente { tempo?, chaves, repetir? }"):
                curva_da_peca(t["cor"]["valor"], onde + ".cor.valor", relogio, lambda x: _texto(x, COR), '"#rrggbb"')
        if "esconder_original" in t:
            valor(t["esconder_original"], onde + ".esconder_original", lambda x: isinstance(x, bool), "true ou false (reservado)")

    def rajada(t, onde):
        w = t.get("onde")
        quando(t.get("quando"), onde)
        if ok(_obj(w) and not ("ancora" in w and "contato" in w), "%s.onde: { ancora } ou { contato, desde? }" % onde):
            if "ancora" in w:
                ok(isinstance(w["ancora"], str) and w["ancora"] in anc, "%s.onde.ancora: ancora que nao existe" % onde)
                ok("desde" not in w, "%s.onde.desde: so com contato" % onde)
            elif "contato" in w:
                fechado(w["contato"], LADOS, '%s.onde.contato: "direita" ou "esquerda"' % onde)
                if "desde" in w:
                    valor(w["desde"], onde + ".onde.desde", entre(0, 1), "fracao da lamina, de 0 a 1")
        valor(t.get("quantidade"), onde + ".quantidade", lambda x: _int(x) and 1 <= x <= MAX["particulas"], "inteiro de 1 a %d" % MAX["particulas"])
        valor(t.get("vida"), onde + ".vida", lambda x: _num(x) and 0 < x <= 5, "s, mais de 0 e ate 5")
        valor(t.get("direcao"), onde + ".direcao", lambda x: (isinstance(x, str) and x in DIRECOES) or _nome(x) or (
            isinstance(x, list) and len(x) == 3 and all(_num(y) and abs(y) <= 1 for y in x) and any(y != 0 for y in x)), "direcao conhecida ou [x, y, z]")
        valor(t.get("abertura"), onde + ".abertura", entre(0, 180), "graus, de 0 a 180")
        vmin = valor(t.get("velocidade_min"), onde + ".velocidade_min", entre(0, 50), "m/s, de 0 a 50")
        vmax = valor(t.get("velocidade_max"), onde + ".velocidade_max", entre(0, 50), "m/s, de 0 a 50")
        if vmin and vmax:
            ok(t["velocidade_min"]["valor"] <= t["velocidade_max"]["valor"], "%s: velocidade_min maior que velocidade_max" % onde)
        valor(t.get("gravidade"), onde + ".gravidade", entre(-50, 50), "m/s2, de -50 a 50")
        tmin = valor(t.get("tamanho_min"), onde + ".tamanho_min", lambda x: _num(x) and 0 < x <= 2, "m do jogo, mais de 0 e ate 2")
        tmax = valor(t.get("tamanho_max"), onde + ".tamanho_max", lambda x: _num(x) and 0 < x <= 2, "m do jogo, mais de 0 e ate 2")
        if tmin and tmax:
            ok(t["tamanho_min"]["valor"] <= t["tamanho_max"]["valor"], "%s: tamanho_min maior que tamanho_max" % onde)
        valor(t.get("tamanho_fim"), onde + ".tamanho_fim", entre(0, 10), "fator de 0 a 10")
        valor(t.get("cor_inicio"), onde + ".cor_inicio", lambda x: _texto(x, COR), '"#rrggbb"')
        valor(t.get("cor_fim"), onde + ".cor_fim", lambda x: _texto(x, COR), '"#rrggbb"')
        valor(t.get("opacidade_inicio"), onde + ".opacidade_inicio", entre(0, 1), "de 0 a 1")
        valor(t.get("opacidade_fim"), onde + ".opacidade_fim", entre(0, 1), "de 0 a 1")
        valor(t.get("semente"), onde + ".semente", lambda x: _int(x) and 0 <= x <= MAX["semente"], "inteiro de 0 a %d" % MAX["semente"])

    lista = c.get("trilhas")
    if ok(isinstance(lista, list) and len(lista) <= MAX["trilhas"], "trilhas: lista de ate %d" % MAX["trilhas"]):
        for i, t in enumerate(lista):
            onde = "trilhas[%d]" % i
            if not ok(_obj(t), "%s: objeto" % onde):
                continue
            novo_id(t.get("id"), onde)
            b = t.get("bloco")
            if not ok(isinstance(b, str), "%s.bloco: texto" % onde) or b not in BLOCOS:
                continue                                        # bloco desconhecido: conservado
            ok(isinstance(t.get("ligado"), bool), "%s.ligado: true ou false" % onde)
            ok(isinstance(t.get("no_jogo_hoje"), bool), "%s.no_jogo_hoje: true ou false" % onde)
            if "nota" in t:
                ok(isinstance(t["nota"], str) and len(t["nota"]) <= MAX["texto"], "%s.nota: texto ate %d" % (onde, MAX["texto"]))
            if b == "peca":
                peca(t, onde)
                continue
            if b == "rajada":
                rajada(t, onde)
                continue
            if b == "clarao":
                clarao(t, onde)
                continue
            for k in ("de", "ate"):
                ok(isinstance(t.get(k), str) and t[k] in anc, "%s.%s: ancora que nao existe" % (onde, k))
            valor(t.get("inicio"), onde + ".inicio", fr, "fracao do clipe")
            valor(t.get("fim"), onde + ".fim", fr, "fracao do clipe")
            valor(t.get("persistencia"), onde + ".persistencia", lambda x: _num(x) and 0 < x <= 2, "segundos, mais de 0 e ate 2")
            valor(t.get("cor"), onde + ".cor", lambda x: _texto(x, COR), '"#rrggbb"')
            valor(t.get("opacidade"), onde + ".opacidade", lambda x: _num(x) and 0 <= x <= 1, "de 0 a 1")
            valor(t.get("forca"), onde + ".forca", lambda x: _num(x) and 0 <= x <= 4, "de 0 a 4")
            if "saturar" in t:
                valor(t["saturar"], onde + ".saturar", lambda x: isinstance(x, bool), "true ou false")
            if "miolo" in t:
                valor(t["miolo"], onde + ".miolo", entre(FAIXA_V12["miolo"][0], FAIXA_V12["miolo"][1]), "de %d a %d" % FAIXA_V12["miolo"])
    lista = c.get("eventos")
    acertos = 0
    if ok(isinstance(lista, list) and len(lista) <= MAX["eventos"], "eventos: lista de ate %d" % MAX["eventos"]):
        for i, ev in enumerate(lista):
            onde = "eventos[%d]" % i
            if not ok(_obj(ev), "%s: objeto" % onde):
                continue
            novo_id(ev.get("id"), onde)
            tp = ev.get("tipo")
            if not ok(isinstance(tp, str), "%s.tipo: texto" % onde) or tp not in EVENTOS:
                continue                                        # tipo desconhecido: conservado
            valor(ev.get("em"), onde + ".em", fr, "fracao do clipe")
            if tp == "acerto":
                acertos += 1
                ok(acertos == 1, '%s: so um evento "acerto" por composicao' % onde)
    return e


def completar_peca(t):
    """A peca completa sozinha (a mesma de composicao.js completarPeca): o jogo nao le o catalogo da bancada, entao o
    arquivo gravado traz sempre fonte.parametros com todos os parametros da entrada (o que falta entra com o padrao do
    catalogo, origem "proposta") e material (o material_padrao da entrada; "proprio" na copia da arma). O que o arquivo ja
    diz fica como esta; nome fora do catalogo: nada a completar. Devolve outra trilha."""
    f = t.get("fonte") if isinstance(t, dict) else None
    if not isinstance(f, dict):
        return t
    proposta = lambda valor: {"valor": valor, "origem": "proposta"}

    def na_ordem(o, campos):
        # os campos na ordem do formato (os desconhecidos depois, como vieram): o que entra agora nao vai para o fim
        return dict([(k, o[k]) for k in campos if k in o] + [(k, x) for k, x in o.items() if k not in campos])
    if "catalogo" in f:
        e = entrada_do_catalogo(f["catalogo"])
        if not e:
            return t
        p = f["parametros"] if isinstance(f.get("parametros"), dict) else {}
        nomes = [x["nome"] for x in e["parametros"]]
        par = dict([(x["nome"], p[x["nome"]] if p.get(x["nome"]) is not None else proposta(x["padrao"])) for x in e["parametros"]] +
                   [(k, x) for k, x in p.items() if k not in nomes])
        out = dict(t, fonte=na_ordem(dict(f, parametros=par), CAMPOS["fonte_catalogo"]))
        if "material" not in t:
            out["material"] = proposta(e["material_padrao"])
        return na_ordem(out, CAMPOS["peca"])
    if "arma" in f and "material" not in t:
        return na_ordem(dict(t, material=proposta("proprio")), CAMPOS["peca"])
    return t


def normalizar(c):
    """Campos conhecidos na ordem do formato, depois os desconhecidos como vieram (a mesma de composicao.js normalizar)."""
    cp = lambda x: json.loads(json.dumps(x))

    def ordena(o, campos, conserta=None):
        conserta = conserta or {}
        out = {}
        for k in campos:
            if k in o:
                out[k] = conserta[k](o[k]) if k in conserta else cp(o[k])
        for k in o:
            if k not in campos:
                out[k] = cp(o[k])
        return out

    val = lambda o: ordena(o, CAMPOS["valor"])
    inteiro = lambda x: None if x is None else int(x)
    vr = {k: val for k in VALORES_RASTRO + VALORES_RASTRO_V12}

    def val_int(o):
        n = val(o)
        n["valor"] = int(round(n["valor"]))
        return n

    vj = {k: (val_int if k in ("quantidade", "semente") else val) for k in VALORES_RAJADA}
    quando = lambda q: ordena(q, CAMPOS["quando"], {"atraso_s": val, "em": val})
    vj["quando"] = quando
    vj["onde"] = lambda w: ordena(w, CAMPOS["onde"], {"desde": val})

    def energia(o):
        n = val(o)
        n["valor"] = ordena(o["valor"], CAMPOS["curva"])
        return n

    vc = {"quando": quando, "onde": lambda w: ordena(w, CAMPOS["onde_clarao"], {"seguir": val}), "cor": val, "alcance": val, "energia": energia}

    def curva_da_peca(o):
        n = val(o)
        n["valor"] = ordena(o["valor"], CAMPOS["curva_peca"])
        return n

    def fonte(f):
        if "catalogo" in f:
            e = entrada_do_catalogo(f["catalogo"])
            nomes = [x["nome"] for x in e["parametros"]] if e else None
            return ordena(f, CAMPOS["fonte_catalogo"], {"parametros": (lambda p: ordena(p, nomes, {k: val for k in nomes})) if e else cp})
        if "arma" in f:
            return ordena(f, CAMPOS["fonte_arma"], {"pivo": val})
        return cp(f)

    vp = {"fonte": fonte, "quando": quando, "onde": lambda w: ordena(w, CAMPOS["onde_peca"], {"seguir": val})}
    vp.update({k: val for k in VALORES_PECA})
    vp.update({k: curva_da_peca for k in CURVAS_PECA})
    vp["material_parametros"] = lambda mp: ordena(mp, PARAMETROS_DO_MATERIAL, {k: val for k in PARAMETROS_DO_MATERIAL})

    def trilha(t):
        if t.get("bloco") == "rastro":
            return ordena(t, CAMPOS["rastro"], vr)
        if t.get("bloco") == "rajada":
            return ordena(t, CAMPOS["rajada"], vj)
        if t.get("bloco") == "clarao":
            return ordena(t, CAMPOS["clarao"], vc)
        if t.get("bloco") == "peca":
            return ordena(completar_peca(t), CAMPOS["peca"], vp)
        return cp(t)
    out = ordena(c, CAMPOS["raiz"], {
        "versao": inteiro, "versao_menor": inteiro, "revisao": inteiro, "habilidade": inteiro,
        "armas": lambda a: ordena(a, CAMPOS["armas"], {"direita": inteiro, "esquerda": inteiro}),
        "unidades": lambda u: dict(UNIDADES, **{k: cp(x) for k, x in u.items() if k not in UNIDADES}),
        "alvo": lambda a: ordena(a, CAMPOS["alvo"], {k: val for k in VALORES_ALVO}) if a.get("tipo") in TIPOS_ALVO else cp(a),
        "ancoras": lambda l: [ordena(a, _campos_ancora(a["tipo"]), {"fracao": val}) if a.get("tipo") in TIPOS_ANCORA else cp(a) for a in l],
        "trilhas": lambda l: [trilha(t) for t in l],
        "eventos": lambda l: [ordena(ev, CAMPOS["acerto"], {"em": val}) if ev.get("tipo") in EVENTOS else cp(ev) for ev in l],
    })
    out.setdefault("unidades", dict(UNIDADES))
    out.setdefault("nome_no_jogo", out["clipe"])
    # as unidades do clarao so entram no arquivo que tem um clarao (depois das de sempre, antes das desconhecidas)
    if any(t.get("bloco") == "clarao" for t in out["trilhas"]):
        fora = {k: x for k, x in out["unidades"].items() if k not in UNIDADES and k not in UNIDADES_CLARAO}
        out["unidades"] = dict(dict(UNIDADES, **UNIDADES_CLARAO), **fora)
    # as da peca, do mesmo jeito: so no arquivo que tem uma peca (depois das do clarao, antes das desconhecidas)
    if any(t.get("bloco") == "peca" for t in out["trilhas"]):
        tem_clarao = any(t.get("bloco") == "clarao" for t in out["trilhas"])
        fora = {k: x for k, x in out["unidades"].items() if k not in UNIDADES and k not in UNIDADES_CLARAO and k not in UNIDADES_PECA}
        base = dict(UNIDADES, **UNIDADES_CLARAO) if tem_clarao else dict(UNIDADES)
        out["unidades"] = dict(dict(base, **UNIDADES_PECA), **fora)
    # a do material, do mesmo jeito: so no arquivo em que alguma peca traz material_parametros (depois das da peca)
    if usa_v14(out):
        tem_clarao = any(t.get("bloco") == "clarao" for t in out["trilhas"])
        fora = {k: x for k, x in out["unidades"].items()
                if k not in UNIDADES and k not in UNIDADES_CLARAO and k not in UNIDADES_PECA and k not in UNIDADES_MATERIAL}
        base = dict(UNIDADES, **UNIDADES_CLARAO) if tem_clarao else dict(UNIDADES)
        out["unidades"] = dict(dict(dict(base, **UNIDADES_PECA), **UNIDADES_MATERIAL), **fora)
    if usa_v14(out):
        out["versao_menor"] = max(out.get("versao_menor", 0), 4)
    elif usa_v13(out):
        out["versao_menor"] = max(out.get("versao_menor", 0), 3)
    elif usa_v12(out):
        out["versao_menor"] = max(out.get("versao_menor", 0), 2)
    elif usa_v11(out):
        out["versao_menor"] = max(out.get("versao_menor", 0), 1)
    return ordena(out, CAMPOS["raiz"])


def usa_v14(c):
    """Usa algo da v1.4 (alguma peca com "material_parametros")? Entao a versao_menor gravada e pelo menos 4. A mesma
    regra de composicao.js usaV14."""
    return any(isinstance(t, dict) and t.get("bloco") == "peca" and "material_parametros" in t for t in c["trilhas"])


def usa_v13(c):
    """Usa algo da v1.3 (bloco peca, ancora heroi, "repetir" numa curva ou o relogio "fracao_clipe")? Entao a versao_menor
    gravada e pelo menos 3. A mesma regra de composicao.js usaV13."""
    def curva_nova(t):
        e = t.get("energia")
        cv = e.get("valor") if isinstance(e, dict) else None
        return isinstance(cv, dict) and ("repetir" in cv or cv.get("tempo") == "fracao_clipe")
    return any(a.get("tipo") == "heroi" for a in c["ancoras"]) or any(t.get("bloco") == "peca" or (t.get("bloco") == "clarao" and curva_nova(t)) for t in c["trilhas"])


def usa_v12(c):
    """Usa algo da v1.2 (habilidade na raiz, saturar ou miolo num rastro, bloco clarao)? Entao a versao_menor gravada e
    pelo menos 2. Sem nada disso o arquivo continua na versao que tinha."""
    return "habilidade" in c or any(t.get("bloco") == "clarao" or (t.get("bloco") == "rastro" and any(k in t for k in VALORES_RASTRO_V12))
                                    for t in c["trilhas"])


def usa_v11(c):
    """Usa algo da v1.1 (alvo, ancora alvo/mundo, rajada)? Entao a versao_menor gravada e pelo menos 1."""
    return "alvo" in c or any(a.get("tipo") in ("alvo", "mundo") for a in c["ancoras"]) or any(t.get("bloco") == "rajada" for t in c["trilhas"])


def caminho(nome):
    """O arquivo da composicao, so se o nome passa na expressao regular (antes de virar caminho)."""
    if not nome_valido(nome):
        return None
    p = (PASTA / (nome + ".json")).resolve()
    return p if p.parent == PASTA.resolve() else None


def existente(nome):
    """O arquivo ja gravado com esse nome, sem diferenciar maiusculas (ou None)."""
    if not PASTA.is_dir() or not isinstance(nome, str):
        return None
    for p in PASTA.glob("*.json"):
        if p.stem.lower() == nome.lower():
            return p
    return None


def listar():
    out = []
    if PASTA.is_dir():
        for p in sorted(PASTA.glob("*.json")):
            if not nome_valido(p.stem):
                continue
            try:
                d = json.loads(p.read_text(encoding="utf-8"))
                txt = json.dumps(d)
                out.append({"nome": p.stem, "clipe": d.get("clipe"), "armas": d.get("armas"), "valida": not validar(d),
                            "regra": txt.count('"regra"'), "proposta": txt.count('"proposta"'), "manual": txt.count('"manual"'),
                            "ajuste_do_ciclo": txt.count('"ajuste_do_ciclo"'), "revisao": d.get("revisao")})
            except Exception:                           # qualquer arquivo ruim (JSON fundo, numero enorme...): "invalida"
                out.append({"nome": p.stem, "valida": False})
    return {"composicoes": out}


def ler(nome):
    p = existente(nome) if nome_valido(nome) else None
    if p is None:
        return None
    return json.loads(p.read_text(encoding="utf-8"))


class Conflito(Exception):
    """Ja existe uma composicao com esse nome e o pedido nao disse substituir: true."""


class Travada(Exception):
    """A composicao tem revisao aprovada pelo Diretor e o pedido nao trouxe a autorizacao explicita dele."""


# ---------------------------------------------------------------------------------------------------- versoes (rodada 8)
# Cada gravacao por cima (substituir), cada restauracao e cada apagar guardam o arquivo anterior em
# composicoes/historico/<nome>/<revisao>.json (FORA do git: .gitignore; a volta so existe nesta maquina), com data e motivo.
# O numero do arquivo e SEMPRE a revisao de dentro. Teto de MAX_VERSOES por composicao: a mais velha sai, nunca a revisao
# aprovada MAIS NOVA (uma aprovada mais velha pode sair). Toda gravacao que cria revisao escreve o registro de alteracoes
# ao lado (historico/<nome>/alteracoes.json): a diferenca campo a campo calculada AQUI, contra a revisao anterior, com a
# origem do pedido (pagina, ciclo, restaurar, apagar, cli).
#
# A TRAVA DE APROVACAO E PROTECAO CONTRA ACIDENTE, NAO CONTROLE DE ACESSO: autorizado_pelo_diretor aceita qualquer texto, o
# POST /aprovar vale de qualquer processo local e um "reprovado" destrava. Regra de uso: o veredito e so do Diretor; agente
# nunca chama /aprovar nem passa a autorizacao por conta propria.
HISTORICO = "historico"
MAX_VERSOES = 50
MAX_ALTERACOES = 2000
FORMATO_HISTORICO = "bancada-historico"
TEXTO_MOTIVO = 400
APROVACOES = AQUI / "aprovacoes.json"                   # o registro do Diretor (servir.py grava; aqui so se le)
ARQUIVO_TRAVA = ".trava"                                # entre processos (servidor e cli.mjs): criacao exclusiva
TRAVA_PRAZO = 30.0                                      # s: trava mais velha que isso e de um processo que morreu
TRAVA_ESPERA = 15.0                                     # s: quanto se espera a trava do outro antes de desistir
ORIGENS_DO_PEDIDO = ("pagina", "ciclo", "restaurar", "apagar", "cli")


class AprovacoesIlegiveis(Exception):
    """aprovacoes.json existe e nao se le: nenhuma gravacao de composicao (a trava nao pode abrir por engano)."""


class _TravaArquivo:
    """Trava entre processos: PASTA/.trava criado com O_EXCL; trava velha (> TRAVA_PRAZO) e removida. Junto com a trava de
    thread deste processo. Quem grava pelo Node passa por este arquivo (cli.mjs chama este modulo)."""

    def __enter__(self):
        import time
        TRAVA.acquire()
        try:
            PASTA.mkdir(parents=True, exist_ok=True)
            f = PASTA / ARQUIVO_TRAVA
            fim = time.time() + TRAVA_ESPERA
            while True:
                try:
                    fd = os.open(str(f), os.O_CREAT | os.O_EXCL | os.O_WRONLY)
                    os.write(fd, ("%d %s" % (os.getpid(), _agora())).encode("ascii"))
                    os.close(fd)
                    self.f = f
                    return self
                except FileExistsError:
                    try:
                        if time.time() - f.stat().st_mtime > TRAVA_PRAZO:
                            f.unlink()
                            continue
                    except FileNotFoundError:
                        continue
                    if time.time() > fim:
                        raise Conflito("outra gravacao de composicao em andamento (composicoes/%s): tente de novo" % ARQUIVO_TRAVA)
                    time.sleep(0.02)
        except BaseException:
            TRAVA.release()
            raise

    def __exit__(self, *a):
        try:
            self.f.unlink()
        except OSError:
            pass
        TRAVA.release()
        return False


def _trava():
    return _TravaArquivo()


def ler_aprovacoes_arquivo():
    """O aprovacoes.json: {} se nao existe (sem veredito); AprovacoesIlegiveis se existe e nao se le (nunca {})."""
    if not APROVACOES.exists():
        return {}
    try:
        d = json.loads(APROVACOES.read_text(encoding="utf-8"))
    except (OSError, ValueError):
        d = None
    if not isinstance(d, dict) or not isinstance(d.get("registros", []), list):
        raise AprovacoesIlegiveis("aprovacoes.json ilegivel: conserte antes de gravar")
    return d


def _agora():
    import datetime
    return datetime.datetime.now().strftime("%Y-%m-%d %H:%M:%S")


def texto_livre(x, limite=TEXTO_MOTIVO):
    """Texto de motivo/autorizacao: sem caractere de controle (fora a quebra de linha), ate o limite; None se vazio."""
    if not isinstance(x, str):
        return None
    x = "".join(ch for ch in x if ch == "\n" or ord(ch) >= 32)
    x = x.strip()[:limite]
    return x or None


def pasta_historico(nome):
    """A pasta do historico da composicao (o nome com a caixa do arquivo existente ou da pasta que ja existe)."""
    if not nome_valido(nome):
        return None
    base = PASTA / HISTORICO
    if base.is_dir():
        for d in base.iterdir():
            if d.is_dir() and d.name.lower() == nome.lower():
                return d
    velho = existente(nome)
    return base / (velho.stem if velho is not None else nome)


def _versoes_guardadas(h):
    out = {}
    if h is not None and h.is_dir():
        for f in h.glob("*.json"):
            if f.stem.isdigit():
                out[int(f.stem)] = f
    return out


def revisao_de(c):
    r = c.get("revisao") if isinstance(c, dict) else None
    return int(r) if _int(r) and r >= 1 else 1


def revisao_aprovada(aprov, nome):
    """A revisao aprovada que ainda vale (ultimo veredito de cada revisao; a mais nova aprovada) ou None. aprov: o
    conteudo de aprovacoes.json (servir.ler_aprovacoes)."""
    ultimo = {}
    for r in (aprov or {}).get("registros") or []:
        if isinstance(r, dict) and r.get("tipo") == "composicao" and isinstance(r.get("composicao"), str) \
                and r["composicao"].lower() == str(nome).lower() and _int(r.get("revisao")):
            ultimo[int(r["revisao"])] = r.get("veredito")
    ok = [n for n, v in ultimo.items() if v == "aprovado"]
    return max(ok) if ok else None


def _aprovacoes(aprov):
    return ler_aprovacoes_arquivo() if aprov is None else aprov


def _confere_trava(aprov, nome, autorizado):
    ap = revisao_aprovada(aprov, nome)
    if ap is not None and texto_livre(autorizado) is None:
        raise Travada("a composicao %s tem a revisao %d aprovada pelo Diretor: mudar so com autorizado_pelo_diretor "
                      "(o texto de onde e quando ele autorizou)" % (nome, ap))
    return ap


def _escreve_json(pasta, alvo, d, prefixo):
    pasta.mkdir(parents=True, exist_ok=True)
    fd, tmp = tempfile.mkstemp(dir=str(pasta), prefix=prefixo, suffix=".tmp")
    try:
        with os.fdopen(fd, "w", encoding="utf-8", newline="\n") as f:
            json.dump(d, f, ensure_ascii=False, indent=1)
            f.write("\n")
        os.replace(tmp, alvo)
    except BaseException:
        if os.path.exists(tmp):
            os.unlink(tmp)
        raise


def _guarda(h, antigo, motivo, autorizado, aprovada):
    """Guarda a composicao antiga no historico; o numero do arquivo e a revisao de dentro. Devolve o maior numero."""
    guardadas = _versoes_guardadas(h)
    n = revisao_de(antigo)
    reg = {"formato": FORMATO_HISTORICO, "versao": 1, "nome": antigo.get("nome")}
    if n in guardadas:                                   # numero repetido (arquivo mexido a mao): vai para o fim, renumerado
        reg["revisao_no_arquivo_antes"] = n
        n = max(guardadas) + 1
        antigo = dict(antigo, revisao=n)
    reg.update({"revisao": n, "substituida_em": _agora(), "motivo": texto_livre(motivo) or "substituida sem motivo escrito"})
    if texto_livre(autorizado):
        reg["autorizado_pelo_diretor"] = texto_livre(autorizado)
    reg["composicao"] = antigo
    _escreve_json(h, h / ("%d.json" % n), reg, ".historico")
    guardadas[n] = h / ("%d.json" % n)
    # teto: a mais velha sai, nunca a aprovada mais nova
    while len(guardadas) > MAX_VERSOES:
        velhas = sorted(k for k in guardadas if k != aprovada)
        if not velhas:
            break
        guardadas.pop(velhas[0]).unlink()
    return max(guardadas)


# ---- folhas e diferenca (o mesmo de pagina/versoes.js folhas/diferenca)
def folhas(c):
    out = {}

    def visita(x, onde):
        if isinstance(x, dict) and "valor" in x and "origem" in x:
            f = {"valor": x["valor"], "origem": x["origem"]}
            if x.get("ciclo"):
                f["ciclo"] = x["ciclo"]
            out[onde] = f
            return
        if isinstance(x, list):
            com_id = all(isinstance(y, dict) and isinstance(y.get("id"), str) for y in x)
            for i, y in enumerate(x):
                visita(y, "%s[%s]" % (onde, y["id"] if com_id else i))
            return
        if isinstance(x, dict):
            for k, y in x.items():
                if not (onde == "" and k in ("unidades", "revisao")):
                    visita(y, "%s.%s" % (onde, k) if onde else k)
            return
        out[onde] = x
    visita(c, "")
    return out


def diferenca(a, b):
    A, B = folhas(a or {}), folhas(b or {})
    igual = lambda x, y: json.dumps(x, sort_keys=True) == json.dumps(y, sort_keys=True)
    out = [{"campo": k, "antes": x, "depois": B.get(k)} for k, x in A.items() if k not in B or not igual(x, B[k])]
    out += [{"campo": k, "antes": None, "depois": y} for k, y in B.items() if k not in A]
    return out


def _valores(c):
    """[(caminho, objeto {valor, origem, ciclo?})] de toda a composicao (para conferir as origens do ciclo)."""
    out = []

    def visita(x, onde):
        if isinstance(x, dict) and "valor" in x and "origem" in x:
            out.append((onde, x))
            return
        if isinstance(x, list):
            com_id = all(isinstance(y, dict) and isinstance(y.get("id"), str) for y in x)
            for i, y in enumerate(x):
                visita(y, "%s[%s]" % (onde, y["id"] if com_id else i))
        elif isinstance(x, dict):
            for k, y in x.items():
                visita(y, "%s.%s" % (onde, k) if onde else k)
    visita(c, "")
    return out


def _ciclo_legitimo(caminho_, o, velho_f, registro, novos_ciclo, revisao_nova):
    """O valor com origem ajuste_do_ciclo veio mesmo de uma rodada registrada? Sim se: nao mudou desde a revisao anterior;
    ou e uma mudanca DESTA gravacao do ciclo (mesma rodada, revisao nova); ou bate com uma entrada do registro de alteracoes
    (origem ciclo, mesma revisao, rodada, campo e valor) - o caso de restaurar uma revisao que o ciclo fez."""
    ci = o.get("ciclo")
    ant = velho_f.get(caminho_)
    if ant is not None and json.dumps(ant, sort_keys=True) == json.dumps(folhas({"x": o})["x"], sort_keys=True):
        return True
    if not isinstance(ci, dict):
        return False
    for e in novos_ciclo:
        if e.get("campo") == caminho_ and e.get("rodada") == ci.get("rodada") and ci.get("revisao") == revisao_nova \
                and json.dumps(e.get("depois")) == json.dumps(o.get("valor")):
            return True
    for e in registro:
        if e.get("origem") == "ciclo" and e.get("campo") == caminho_ and e.get("rodada") == ci.get("rodada") \
                and e.get("revisao_nova") == ci.get("revisao") and json.dumps(_valor_de(e.get("depois"))) == json.dumps(o.get("valor")):
            return True
    return False


def _valor_de(x):
    return x.get("valor") if isinstance(x, dict) and "valor" in x else x


def _confere_origens(c, velho, registro, novos_ciclo, revisao_nova):
    """Origem ajuste_do_ciclo sem rodada registrada que a sustente vira "manual" (com aviso); "ciclo" fora de ajuste_do_ciclo
    sai. Devolve os avisos."""
    avisos = []
    velho_f = folhas(velho) if velho else {}
    for onde, o in _valores(c):
        if o.get("origem") == "ajuste_do_ciclo":
            if not _ciclo_legitimo(onde, o, velho_f, registro, novos_ciclo, revisao_nova):
                o["origem"] = "manual"
                o.pop("ciclo", None)
                avisos.append("%s: origem ajuste_do_ciclo sem rodada registrada que a sustente; gravado como manual" % onde)
        elif "ciclo" in o:
            o.pop("ciclo", None)
            avisos.append("%s: campo ciclo num valor de origem %s; retirado" % (onde, o.get("origem")))
    return avisos


# ---- registro de alteracoes
def _arquivo_registro(nome):
    h = pasta_historico(nome)
    return h, (h / "alteracoes.json" if h is not None else None)


def _ler_registro(f):
    """(lista, ilegivel): o registro de alteracoes; arquivo que existe e nao se le => ([], True)."""
    if f is None or not f.is_file():
        return [], False
    try:
        d = json.loads(f.read_text(encoding="utf-8"))
        if isinstance(d, dict) and isinstance(d.get("alteracoes"), list):
            return d["alteracoes"], False
    except Exception:
        pass
    return [], True


def ler_alteracoes(nome):
    """A lista do registro. Arquivo ilegivel: ValueError (nunca uma lista vazia calada)."""
    lista, ruim = _ler_registro(_arquivo_registro(nome)[1])
    if ruim:
        raise ValueError("historico/%s/alteracoes.json ilegivel: sera posto de lado na proxima gravacao" % nome)
    return lista


def _escreve_registro(h, f, entradas, avisos):
    """Acrescenta entradas (sem trava: quem chama ja tem). Registro ilegivel e posto de lado (sufixo), nunca regravado por
    cima. Devolve o conteudo anterior (bytes ou None) para desfazer se a composicao nao gravar."""
    anterior = f.read_bytes() if f.is_file() else None
    lista, ruim = _ler_registro(f)
    if ruim:
        lado = h / ("alteracoes.ilegivel-%s.json" % _agora().replace(":", "").replace(" ", "-"))
        os.replace(f, lado)
        avisos.append("o registro de alteracoes estava ilegivel: foi posto de lado em historico/%s/%s; comeca um novo" % (h.name, lado.name))
        anterior = None
    todas = (lista + entradas)[-MAX_ALTERACOES:]
    _escreve_json(h, f, {"formato": "bancada-alteracoes", "versao": 1, "nome": h.name,
                         "_leia": "toda gravacao que cria revisao: a diferenca campo a campo contra a revisao anterior, calculada por "
                                  "quem grava (composicoes.py), com a origem do pedido (pagina, ciclo, restaurar, apagar, cli)",
                         "alteracoes": todas}, ".alteracoes")
    return anterior


def _confere_entradas_ciclo(entradas):
    if entradas is None:
        return []
    if not isinstance(entradas, list) or not all(isinstance(x, dict) for x in entradas) or len(entradas) > 200:
        raise ValueError("alteracoes do ciclo: lista de ate 200 objetos")
    if texto_e_numeros(entradas):
        raise ValueError("alteracoes do ciclo: " + texto_e_numeros(entradas))
    if len(json.dumps(entradas)) > 65536:
        raise ValueError("alteracoes do ciclo: grande demais")
    return entradas


def gravar_revisao(nome, c, substituir=False, motivo=None, aprov=None, autorizado=None, origem="pagina", ciclo=None,
                   revisao_esperada=None):
    """Grava a composicao (atomico, com a trava entre processos). Por cima so com substituir; a anterior vai para o
    historico; "revisao" = a seguinte; o registro de alteracoes ganha a diferenca contra a anterior (origem do pedido).
    aprov: o aprovacoes.json ja lido (None = ler aqui; ilegivel => AprovacoesIlegiveis). Revisao aprovada: Travada sem
    autorizado. revisao_esperada (o ciclo): se outra gravacao entrou no meio, Conflito antes de gravar.
    ciclo: as mudancas do ciclo ([{campo, rodada, depois, correcao, ...}]) que justificam as origens ajuste_do_ciclo.
    Devolve {caminho, revisao, avisos, alteracoes}."""
    p = caminho(nome)
    if p is None:
        raise ValueError("nome invalido")
    if origem not in ORIGENS_DO_PEDIDO:
        raise ValueError("origem do pedido: " + ", ".join(ORIGENS_DO_PEDIDO))
    novos_ciclo = _confere_entradas_ciclo(ciclo) if origem == "ciclo" else []
    with _trava():
        aprov = _aprovacoes(aprov)
        velho = existente(nome)
        if velho is not None and not substituir:
            raise Conflito("ja existe a composicao %s; mande substituir: true para gravar por cima" % velho.stem)
        h = pasta_historico(nome)
        f_reg = h / "alteracoes.json"
        registro, _ = _ler_registro(f_reg)
        maior = max(_versoes_guardadas(h) or [0])
        antigo, ap = None, None
        if velho is not None:
            ap = _confere_trava(aprov, velho.stem, autorizado)
            antigo = json.loads(velho.read_text(encoding="utf-8"))
            maior = max(maior, revisao_de(antigo))
        nova = maior + 1
        if revisao_esperada is not None and revisao_esperada != nova:
            raise Conflito("outra gravacao entrou no meio (a revisao nova seria %d, o pedido esperava %d): meca e rode de novo" % (nova, revisao_esperada))
        avisos = _confere_origens(c, antigo, registro, novos_ciclo, nova)
        if antigo is not None:
            nova = max(nova, _guarda(h, antigo, motivo, autorizado, ap) + 1)
        # quem chama ja manda a composicao normalizada (a rota HTTP, o restaurar, o ciclo, o exportar criar); a versao menor
        # e conferida aqui tambem, para um roteiro que chame direto nao gravar arquivo 1.2 dizendo que e 1.1
        if isinstance(c.get("trilhas"), list) and isinstance(c.get("ancoras"), list):
            # a peca gravada e completa sozinha (parametros do catalogo e material), mesmo num roteiro que chame direto
            c["trilhas"] = [completar_peca(t) if isinstance(t, dict) and t.get("bloco") == "peca" else t for t in c["trilhas"]]
            if usa_v14(c):
                c["versao_menor"] = max(c.get("versao_menor", 0), 4)
            elif usa_v13(c):
                c["versao_menor"] = max(c.get("versao_menor", 0), 3)
            elif usa_v12(c):
                c["versao_menor"] = max(c.get("versao_menor", 0), 2)
            elif usa_v11(c):
                c["versao_menor"] = max(c.get("versao_menor", 0), 1)
        c["revisao"] = nova
        data = _agora()
        base = {"data": data, "origem": origem, "revisao_anterior": revisao_de(antigo) if antigo is not None else None, "revisao_nova": nova}
        if texto_livre(motivo):
            base["motivo"] = texto_livre(motivo)
        if texto_livre(autorizado):
            base["autorizado_pelo_diretor"] = texto_livre(autorizado)
        dif = diferenca(antigo, c) if antigo is not None else []
        extra = {e.get("campo"): e for e in novos_ciclo}
        entradas = []
        for d in dif:
            e = dict(base, campo=d["campo"], antes=d["antes"], depois=d["depois"])
            x = extra.get(d["campo"])
            if x:
                for k in ("rodada", "correcao", "metrica_alvo", "alvo_antes", "alvo_depois"):
                    if k in x:
                        e[k] = x[k]
            entradas.append(e)
        if antigo is None:
            entradas.append(dict(base, campo="(criada)", antes=None, depois=None))
        elif not dif:
            entradas.append(dict(base, campo="(sem mudanca de campo)", antes=None, depois=None))
        anterior = _escreve_registro(h, f_reg, entradas, avisos)
        try:
            PASTA.mkdir(exist_ok=True)
            fd, tmp = tempfile.mkstemp(dir=str(PASTA), prefix=".composicao", suffix=".tmp")
            try:
                with os.fdopen(fd, "w", encoding="utf-8", newline="\n") as fo:
                    json.dump(c, fo, ensure_ascii=False, indent=1)
                    fo.write("\n")
                if velho is not None and velho.name != p.name:
                    velho.unlink()                              # mesmo nome com outra caixa: o novo fica no lugar
                os.replace(tmp, p)
            except BaseException:
                if os.path.exists(tmp):
                    os.unlink(tmp)
                raise
        except BaseException:                                   # a composicao nao gravou: o registro volta ao que era
            if anterior is None:
                f_reg.unlink(missing_ok=True)
            else:
                f_reg.write_bytes(anterior)
            raise
    return {"caminho": p, "revisao": nova, "avisos": avisos, "alteracoes": len(entradas)}


def gravar(nome, c, substituir=False, motivo=None, aprov=None, autorizado=None, origem="pagina"):
    """gravar_revisao, devolvendo so o caminho (o uso de antes)."""
    return gravar_revisao(nome, c, substituir, motivo, aprov, autorizado, origem)["caminho"]


def apagar(nome, aprov=None, autorizado=None, motivo=None):
    """Apaga a composicao; o arquivo vai antes para o historico (nada se perde). Aprovada: so com a autorizacao."""
    with _trava():
        aprov = _aprovacoes(aprov)
        p = existente(nome) if nome_valido(nome) else None
        if p is None:
            return False
        ap = _confere_trava(aprov, p.stem, autorizado)
        antigo = json.loads(p.read_text(encoding="utf-8"))
        h = pasta_historico(p.stem)
        n = _guarda(h, antigo, motivo or "apagada", autorizado, ap)
        _escreve_registro(h, h / "alteracoes.json", [{"data": _agora(), "origem": "apagar", "revisao_anterior": n, "revisao_nova": None,
                                                    "campo": "(apagada)", "antes": None, "depois": None}], [])
        p.unlink()
        return True


def listar_versoes(nome):
    """{ nome, atual: {revisao} | None, versoes: [{revisao, substituida_em, motivo, autorizado_pelo_diretor?}], alteracoes }"""
    if not nome_valido(nome):
        return None
    atual = existente(nome)
    h = pasta_historico(nome)
    vs = []
    for n, f in sorted(_versoes_guardadas(h).items()):
        try:
            d = json.loads(f.read_text(encoding="utf-8"))
            vs.append({k: d.get(k) for k in ("revisao", "substituida_em", "motivo", "autorizado_pelo_diretor") if k in d})
        except Exception:
            vs.append({"revisao": n, "motivo": "arquivo do historico ilegivel"})
    if atual is None and not vs:
        return None
    a = None
    if atual is not None:
        try:
            a = {"revisao": revisao_de(json.loads(atual.read_text(encoding="utf-8"))), "nome": atual.stem}
        except Exception:
            a = {"revisao": None, "nome": atual.stem}
    lista, ruim = _ler_registro(h / "alteracoes.json" if h else None)
    out = {"nome": atual.stem if atual is not None else (h.name if h else nome), "atual": a, "versoes": vs, "alteracoes": len(lista)}
    if ruim:
        out["alteracoes_ilegivel"] = True
    return out


def proxima_revisao(nome):
    """O numero que a proxima gravacao desta composicao vai receber (o ciclo marca os valores com ele antes de gravar)."""
    maior = max(_versoes_guardadas(pasta_historico(nome)) or [0])
    a = ler(nome)
    return max(maior, revisao_de(a) if a is not None else 0) + 1


def ler_versao(nome, n):
    """A composicao da revisao n (do historico, ou a atual se e ela) ou None."""
    if not nome_valido(nome) or not _int(n):
        return None
    atual = ler(nome)
    if atual is not None and revisao_de(atual) == int(n):
        return atual
    f = _versoes_guardadas(pasta_historico(nome)).get(int(n))
    if f is None:
        return None
    return json.loads(f.read_text(encoding="utf-8")).get("composicao")


def restaurar(nome, n, motivo=None, aprov=None, autorizado=None):
    """Restaura a revisao n como uma revisao NOVA (a atual vai para o historico: nada se perde). Devolve a composicao gravada
    (com "_avisos" se alguma origem foi corrigida)."""
    c = ler_versao(nome, n)
    if c is None:
        raise ValueError("nao ha a revisao %s de %s" % (n, nome))
    erros = validar(c)
    if erros:
        raise ValueError("a revisao %s nao passa na validacao: %s" % (n, "; ".join(erros[:4])))
    c = normalizar(c)
    c["nome"] = existente(nome).stem if existente(nome) is not None else c["nome"]
    r = gravar_revisao(c["nome"], c, substituir=True, aprov=aprov, autorizado=autorizado, origem="restaurar",
                       motivo="restaurada a revisao %d%s" % (int(n), (": " + texto_livre(motivo)) if texto_livre(motivo) else ""))
    return dict(c, _avisos=r["avisos"]) if r["avisos"] else c


def registrar_alteracoes(nome, entradas):
    """Acrescenta entradas ao registro (historico/<nome>/alteracoes.json), com a trava. Ate MAX_ALTERACOES."""
    entradas = _confere_entradas_ciclo(entradas)
    avisos = []
    with _trava():
        h, f = _arquivo_registro(nome)
        _escreve_registro(h, f, entradas, avisos)
        return len(_ler_registro(f)[0])


def extras_do_pedido(corpo):
    """motivo e autorizado_pelo_diretor do POST /composicao (opcionais, texto curto)."""
    if not _obj(corpo):
        return None, None
    for k in ("motivo", "autorizado_pelo_diretor"):
        if k in corpo and corpo[k] is not None and not isinstance(corpo[k], str):
            raise ValueError("%s: texto" % k)
    return texto_livre(corpo.get("motivo")), texto_livre(corpo.get("autorizado_pelo_diretor"))


def pedido(corpo):
    """Confere o POST /composicao: {acao: gravar, composicao, substituir?} ou {acao: apagar, nome}.
    Devolve (acao, nome, composicao normalizada, substituir)."""
    if not _obj(corpo):
        raise ValueError("corpo invalido")
    acao = corpo.get("acao")
    if acao == "apagar":
        if caminho(corpo.get("nome")) is None:
            raise ValueError("nome invalido")
        return acao, corpo["nome"], None, False
    if acao != "gravar":
        raise ValueError('acao: "gravar" ou "apagar"')
    subst = corpo.get("substituir", False)
    if not isinstance(subst, bool):
        raise ValueError("substituir: true ou false")
    c = corpo.get("composicao")
    erros = validar(c)
    if erros:
        raise ValueError("; ".join(erros[:6]))
    return acao, c["nome"], normalizar(c), subst
