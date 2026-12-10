# -*- coding: utf-8 -*-
"""Bancada de Animacao (rodada 7): as REFERENCIAS de medidas do golpe e os PERFIS.

Referencias: Tools/Bancada/referencias/medidas/<nome>.json (vao para o git; so numeros, com data, modelo e origem).
Perfis: Tools/Bancada/perfis/<nome>.json (vao para o git; so leitura pelo servidor).
As mesmas regras minimas de pagina/perfis.js validarReferencia; nome pela expressao regular antes de virar caminho;
gravacao atomica; nome que ja existe (sem diferenciar maiusculas) so com substituir.
"""
import json
import os
import re
import tempfile
import threading
from pathlib import Path

import composicoes as K

AQUI = Path(__file__).resolve().parent
PASTA = AQUI / "referencias" / "medidas"
PERFIS = AQUI / "perfis"
FORMATO = "bancada-medidas"
VERSAO = 2
NOME = re.compile(r"[A-Za-z0-9_-]{1,60}")             # sempre fullmatch
LADOS = ("direita", "esquerda")
LIMITE_BYTES = 1024 * 1024
TRAVA = threading.Lock()


class Conflito(Exception):
    """Ja existe uma referencia com esse nome e o pedido nao disse substituir: true."""


def nome_valido(nome):
    return isinstance(nome, str) and NOME.fullmatch(nome) is not None and K.DISPOSITIVOS.fullmatch(nome) is None


CONTROLE = re.compile(r"[\x00-\x1f\x7f]")
DATA = re.compile(r"(\d{4})-(\d{2})-(\d{2})")
CLIPE = re.compile(r"[A-Za-z0-9_]{1,60}")
PARAMETRO = re.compile(r"[a-z_]{1,40}")
MODELOS = ("jogo", "candidato")
TEXTO_MAX = {"origem": 300, "nome_no_jogo": 60, "postura": 20, "perfil": 60, "ferramenta": 200, "unidades": 300, "chave": 200, "metrica": 80}


def _fin(x):
    return K._num(x)


def _texto(x, mx):
    return isinstance(x, str) and len(x) <= mx and CONTROLE.search(x) is None


def _obj(x):
    return isinstance(x, dict)


def _int(x):
    return isinstance(x, int) and not isinstance(x, bool) or isinstance(x, float) and x.is_integer()


def data_valida(x):
    m = DATA.fullmatch(x) if isinstance(x, str) else None
    if not m:
        return False
    a, me, d = int(m.group(1)), int(m.group(2)), int(m.group(3))
    dias = [31, 29 if a % 4 == 0 and (a % 100 != 0 or a % 400 == 0) else 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31]
    return a >= 2000 and 1 <= me <= 12 and 1 <= d <= dias[me - 1]


def validar(r):
    """Lista de erros (vazia = valida). As MESMAS regras de pagina/perfis.js validarReferencia (testes/casos_medidas.json)."""
    try:
        return _validar(r)
    except Exception as err:                            # nunca lanca: o servidor responde 400
        return ["referencia ilegivel: %s" % err]


def _validar(r):
    if not _obj(r):
        return ["referencia: objeto"]
    e = []
    ruim = K.texto_e_numeros(r)
    if ruim:
        e.append(ruim)
    if r.get("formato") != FORMATO:
        e.append('formato tem de ser "%s"' % FORMATO)
    if r.get("versao") != VERSAO or isinstance(r.get("versao"), bool):
        e.append("versao %s nao suportada (esta bancada le %d)" % (json.dumps(r.get("versao")), VERSAO))
    if not nome_valido(r.get("nome")):
        e.append("nome: 1 a 60 letras sem acento, numeros, _ ou - (e nao um nome reservado do Windows)")
    if not data_valida(r.get("data")):
        e.append("data: AAAA-MM-DD")
    o = r.get("origem")
    if not (_texto(o, TEXTO_MAX["origem"]) and o.strip()):
        e.append("origem: texto de 1 a %d caracteres, sem caractere de controle" % TEXTO_MAX["origem"])
    if r.get("modelo") not in MODELOS or not isinstance(r.get("modelo"), str):
        e.append('modelo: "jogo" ou "candidato"')
    if not (isinstance(r.get("clipe"), str) and CLIPE.fullmatch(r["clipe"])):
        e.append("clipe: 1 a 60 letras sem acento, numeros ou _")
    for k in ("nome_no_jogo", "postura", "ferramenta", "unidades"):
        if k in r and not _texto(r[k], TEXTO_MAX[k]):
            e.append("%s: texto de ate %d caracteres, sem caractere de controle" % (k, TEXTO_MAX[k]))
    pf = r.get("perfil")
    if pf is not None and not (isinstance(pf, str) and NOME.fullmatch(pf)):
        e.append("perfil: nome ou null")
    du = r.get("duracao")
    if not (_fin(du) and not isinstance(du, bool) and du > 0):
        e.append("duracao: numero maior que 0")
    ac = r.get("acerto_s")
    if ac is not None and not (_fin(ac) and not isinstance(ac, bool)):
        e.append("acerto_s: numero ou null")
    par = r.get("parametros")
    if not (_obj(par) and all(isinstance(k, str) and PARAMETRO.fullmatch(k) and (v is None or _fin(v) and not isinstance(v, bool)) for k, v in par.items())):
        e.append("parametros: objeto de numeros (ou null)")
    al = r.get("alvo", "faltou")
    if al is not None and not (_obj(al) and isinstance(al.get("ligado"), bool) and all(_fin(al.get(k)) and not isinstance(al.get(k), bool) for k in ("distancia", "lateral", "altura", "raio"))):
        e.append("alvo: null ou { ligado, distancia, lateral, altura, raio }")
    ai = r.get("armas_ids")
    if not (_obj(ai) and all(k in ai and (ai[k] is None or _int(ai[k]) and 0 <= ai[k] <= 1e6) for k in LADOS)):
        e.append("armas_ids: { direita, esquerda } inteiros ou null")
    med = r.get("medidas")
    if not isinstance(med, list):
        e.append("medidas: lista")
    else:
        for i, m in enumerate(med):
            if not (_obj(m) and _texto(m.get("chave"), TEXTO_MAX["chave"]) and m.get("chave") and _texto(m.get("metrica"), TEXTO_MAX["metrica"])
                    and m.get("metrica") and _fin(m.get("valor")) and not isinstance(m.get("valor"), bool)):
                e.append("medidas[%d]: { chave, metrica (texto), valor (numero) }" % i)
            elif "evidencia" in m and not _obj(m["evidencia"]):
                e.append("medidas[%d].evidencia: objeto" % i)
    c = r.get("curvas")
    t = c.get("t") if _obj(c) else None
    if not (isinstance(t, list) and len(t) >= 3 and all(_fin(x) and not isinstance(x, bool) for x in t)):
        e.append("curvas.t: lista de 3 numeros ou mais")
    elif not _obj(c.get("armas")):
        e.append("curvas.armas: objeto")
    else:
        for lado, a in c["armas"].items():
            if lado not in LADOS or not _obj(a):
                e.append("curvas.armas.%s: lado desconhecido" % lado)
                continue
            for k in ("ponta", "base"):
                p = a.get(k)
                if not (isinstance(p, list) and len(p) == len(t) and all(isinstance(q, list) and len(q) == 3 and all(_fin(x) and not isinstance(x, bool) for x in q) for q in p)):
                    e.append("curvas.armas.%s.%s: %d pontos [x, y, z]" % (lado, k, len(t)))
            v = a.get("vel")
            if not (isinstance(v, list) and len(v) == len(t) and all(_fin(x) and not isinstance(x, bool) for x in v)):
                e.append("curvas.armas.%s.vel: %d numeros" % (lado, len(t)))
    return e


def caminho(nome, pasta=None):
    pasta = pasta or PASTA
    if not nome_valido(nome):
        return None
    base = pasta.resolve()
    p = base / (nome + ".json")                     # o nome pedido, com a caixa pedida (resolve() no Windows troca pela
    return p if p.resolve().parent == base else None  # do arquivo que ja existe)


def existente(nome, pasta=None):
    pasta = pasta or PASTA
    if not pasta.is_dir() or not isinstance(nome, str):
        return None
    for p in pasta.glob("*.json"):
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
                out.append({"nome": p.stem, "clipe": d.get("clipe"), "modelo": d.get("modelo"), "data": d.get("data"),
                             "armas": d.get("armas_ids"), "origem": d.get("origem"), "valida": not validar(d)})
            except Exception:                           # qualquer arquivo ruim: "invalida" e segue
                out.append({"nome": p.stem, "valida": False})
    return {"referencias": out}


def ler(nome):
    p = existente(nome) if nome_valido(nome) else None
    return None if p is None else json.loads(p.read_text(encoding="utf-8"))


def pedido(corpo):
    """POST /referencia-medidas: {acao: "gravar", referencia, substituir?}. Devolve (nome, referencia, substituir)."""
    if not isinstance(corpo, dict) or corpo.get("acao") != "gravar":
        raise ValueError('acao: "gravar"')
    subst = corpo.get("substituir", False)
    if not isinstance(subst, bool):
        raise ValueError("substituir: true ou false")
    r = corpo.get("referencia")
    erros = validar(r)
    if erros:
        raise ValueError("; ".join(erros[:6]))
    return r["nome"], r, subst


def gravar(nome, r, substituir=False, pasta=None):
    pasta = pasta or PASTA
    p = caminho(nome, pasta)
    if p is None:
        raise ValueError("nome invalido")
    if not isinstance(r, dict) or r.get("nome") != nome:
        raise ValueError("o nome de dentro da referencia tem de ser o do arquivo")
    with TRAVA:
        velho = existente(nome, pasta)
        if velho is not None and not substituir:
            raise Conflito("ja existe a referencia %s; mande substituir: true para gravar por cima" % velho.stem)
        pasta.mkdir(parents=True, exist_ok=True)
        fd, tmp = tempfile.mkstemp(dir=str(pasta), prefix=".medidas", suffix=".tmp")
        try:
            with os.fdopen(fd, "w", encoding="utf-8", newline="\n") as f:
                json.dump(r, f, ensure_ascii=False, indent=1)
                f.write("\n")
            # troca atomica sobre o arquivo que ja existe (mesmo nome sem diferenciar maiusculas); so depois, se a caixa
            # mudou, renomeia: fica UM arquivo, com o nome de dentro igual ao do arquivo; nada e apagado antes do replace
            os.replace(tmp, velho if velho is not None else p)
            if velho is not None and velho.name != p.name:
                os.replace(velho, p)
        except BaseException:
            if os.path.exists(tmp):
                os.unlink(tmp)
            raise
    return p


def ler_perfil(nome):
    """Um perfil de Tools/Bancada/perfis (so leitura)."""
    p = caminho(nome, PERFIS)
    if p is None or not p.is_file():
        return None
    return json.loads(p.read_text(encoding="utf-8"))


def listar_perfis():
    return {"perfis": sorted(p.stem for p in PERFIS.glob("*.json") if nome_valido(p.stem))} if PERFIS.is_dir() else {"perfis": []}
