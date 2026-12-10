# -*- coding: utf-8 -*-
"""Bancada de Animacao: os videos de referencia (Research/VideosMU, fora do git) e os pares video <-> clipe.

So LE os videos e os catalogos. Nada e extraido dos videos: a bancada so os toca ao lado do heroi (regra do projeto:
o MU e referencia de aparencia e ritmo). Os pares ficam em Tools/Bancada/referencias.json (vai para o git), com o
nome do video RELATIVO a pasta de videos, nunca o caminho da maquina.
"""
import datetime
import json
import os
import re
import tempfile
import threading
from pathlib import Path

AQUI = Path(__file__).resolve().parent
REFERENCIAS = AQUI / "referencias.json"
EXT_VIDEO = {".mp4": "video/mp4", ".webm": "video/webm", ".mov": "video/quicktime"}
NOME = re.compile(r"^[A-Za-z0-9_]{1,60}$")
REL = re.compile(r"^[A-Za-z0-9_\-. ]+(/[A-Za-z0-9_\-. ]+){0,5}$")   # pastas e nome, so com "/"; sem "..", sem ":" nem "\"
TRAVA = threading.Lock()

LEIA = ("Pares video de referencia <-> clipe da Bancada de Animacao (Tools/Bancada). video = arquivo relativo a pasta de "
        "videos (padrao Research/VideosMU, fora do git); entrada, saida e impacto em segundos do video; clipe = o clipe do "
        "heroi; nome, postura, arma = como estava montado; sobreposicao = opacidade, posicao (x, y de 0 a 1), tamanho "
        "(altura em fracao da vista) e espelhar do video por cima da vista 3D. Nada e tirado dos videos: so se olha.")


# ---------------------------------------------------------------------------------------------------- catalogos
def _celulas(linha):
    return [c.strip() for c in linha.strip().strip("|").split("|")]


def _limpa(t):
    t = re.sub(r"\*\*|`", "", t)
    return re.sub(r"\s+", " ", t).strip()


QREF = re.compile(r"q(\d+)(?:\s*-\s*q?(\d+))?")


def ler_catalogos(pasta, ids):
    """Le os CATALOGO*.md de uma pasta de videos. Devolve {id: {"linhas": [{catalogo, colunas}], "fichas": [...]}}.

    Formato aproveitado: (1) as tabelas cuja primeira coluna e o id de 6 digitos do video (o fim do nome do arquivo);
    (2) as fichas "### F1. ..." e os achados "**G1. ...**": cada id citado dentro delas, com os trechos "q96-128" que
    vem logo depois (q = quadro a 30 por segundo, como nos catalogos)."""
    out = {i: {"linhas": [], "fichas": []} for i in ids}
    for md in sorted(pasta.glob("CATALOGO*.md")):
        try:
            linhas = md.read_text(encoding="utf-8").splitlines()
        except OSError:
            continue
        cab = None
        secao, corpo = None, []

        def fecha():
            if not secao:
                return
            texto = "\n".join(corpo)
            achou = {}
            for m in re.finditer(r"(?<![\w\\])(\d{6})(?!\d)", texto):
                vid = m.group(1)
                if vid not in out:
                    continue
                resto = texto[m.end():]
                prox = re.search(r"(?<![\w\\])\d{6}(?![\d_])|[;\n]", resto)
                trecho = resto[:prox.start()] if prox else resto
                trechos = [[int(a), int(b) if b else int(a)] for a, b in QREF.findall(trecho)]
                achou.setdefault(vid, []).extend(trechos)
            for vid, trechos in achou.items():
                out[vid]["fichas"].append({"catalogo": md.name, "titulo": secao[:110], "trechos": trechos[:8]})

        for ln in linhas:
            if ln.startswith("|"):
                cel = _celulas(ln)
                if cel and cel[0] == "Arquivo":
                    cab = cel
                elif cab and cel and re.fullmatch(r"\d{6}", cel[0]) and cel[0] in out:
                    out[cel[0]]["linhas"].append({"catalogo": md.name, "colunas": dict(zip(cab[1:], [_limpa(c) for c in cel[1:]]))})
                continue
            cab = None if not ln.startswith("|") else cab
            m = re.match(r"^###\s+([FG]\d+\..*)$", ln) or re.match(r"^\*\*([FG]\d+\.[^*]*)\*\*", ln)
            if m or ln.startswith("## ") or (ln.startswith("### ") and not m):
                fecha()
                secao, corpo = (_limpa(m.group(1)), [ln[m.end():]]) if m else (None, [])
            elif secao:
                corpo.append(ln)
        fecha()
    return out


def listar(raiz):
    """Os videos de raiz/** (so .mp4 .webm .mov), com a descricao dos catalogos da pasta de cada um."""
    if raiz is None or not raiz.is_dir():
        return {"pasta": None, "videos": []}
    por_pasta = {}
    for f in sorted(raiz.rglob("*")):
        if f.is_file() and f.suffix.lower() in EXT_VIDEO:
            por_pasta.setdefault(f.parent, []).append(f)
    videos = []
    for pasta, arqs in por_pasta.items():
        ids = {}
        for f in arqs:
            m = re.search(r"_(\d{6})$", f.stem)
            if m:
                ids[m.group(1)] = f
        cat = ler_catalogos(pasta, list(ids))
        for f in arqs:
            m = re.search(r"_(\d{6})$", f.stem)
            vid = m.group(1) if m else None
            info = cat.get(vid, {"linhas": [], "fichas": []}) if vid else {"linhas": [], "fichas": []}
            videos.append({"arquivo": f.relative_to(raiz).as_posix(), "id": vid, "tamanho": f.stat().st_size,
                           "linhas": info["linhas"], "fichas": info["fichas"]})
    return {"pasta": raiz.name, "videos": videos}


def resolver(raiz, rel):
    """O arquivo de video pedido, se ele esta DENTRO da pasta de videos e tem extensao de video; senao None."""
    if raiz is None or not rel or not REL.match(rel) or ".." in rel.split("/"):
        return None
    alvo = (raiz / rel).resolve()
    if raiz.resolve() not in alvo.parents or not alvo.is_file() or alvo.suffix.lower() not in EXT_VIDEO:
        return None
    return alvo


# ---------------------------------------------------------------------------------------------------- pares
def ler_referencias():
    try:
        d = json.loads(REFERENCIAS.read_text(encoding="utf-8"))
        if isinstance(d, dict) and isinstance(d.get("pares"), list):
            return d
    except (OSError, ValueError):
        pass
    return {"_leia": LEIA, "pares": []}


def _num(v, lo, hi, nome):
    if isinstance(v, bool) or not isinstance(v, (int, float)) or v != v or not (lo <= v <= hi):
        raise ValueError("%s fora da faixa" % nome)
    return round(float(v), 3)


def _texto(v, limite):
    if not isinstance(v, str):
        return ""
    v = "".join(c for c in v if c == "\n" or ord(c) >= 32)
    return v.strip()[:limite]


def validar_par(d, raiz):
    if not isinstance(d, dict):
        raise ValueError("corpo nao e um objeto")
    acao = d.get("acao") or "gravar"
    if acao not in ("gravar", "apagar"):
        raise ValueError("acao tem de ser gravar ou apagar")
    video, clipe = d.get("video"), d.get("clipe")
    if not isinstance(video, str) or not REL.match(video) or ".." in video.split("/"):
        raise ValueError("video invalido")
    if raiz is not None and raiz.is_dir() and resolver(raiz, video) is None:
        raise ValueError("video nao esta na pasta de videos")
    if not isinstance(clipe, str) or not NOME.match(clipe):
        raise ValueError("clipe invalido")
    if acao == "apagar":
        return acao, {"video": video, "clipe": clipe}
    entrada = _num(d.get("entrada"), 0, 36000, "entrada")
    saida = _num(d.get("saida"), 0, 36000, "saida")
    if saida - entrada < 0.05:
        raise ValueError("a saida tem de vir depois da entrada")
    impacto = d.get("impacto")
    if impacto is not None:
        impacto = _num(impacto, entrada, saida, "impacto")
    nome = d.get("nome") or clipe
    postura = d.get("postura") or ""
    if not isinstance(nome, str) or not NOME.match(nome) or not isinstance(postura, str) or (postura and not NOME.match(postura)):
        raise ValueError("nome ou postura invalidos")
    s = d.get("sobreposicao") or {}
    if not isinstance(s, dict):
        raise ValueError("sobreposicao invalida")
    sob = {"opacidade": _num(s.get("opacidade", 0.5), 0, 1, "opacidade"), "x": _num(s.get("x", 0.5), -1, 2, "x"),
           "y": _num(s.get("y", 0.5), -1, 2, "y"), "escala": _num(s.get("escala", 1), 0.05, 5, "escala"),
           "espelhar": bool(s.get("espelhar", False))}
    return acao, {
        "data": datetime.datetime.now().strftime("%Y-%m-%d %H:%M"),
        "video": video, "entrada": entrada, "saida": saida, "impacto": impacto,
        "clipe": clipe, "nome": nome, "postura": postura,
        "arma": _texto(d.get("arma"), 80), "mao_esquerda": _texto(d.get("mao_esquerda"), 80),
        "nota": _texto(d.get("nota"), 1000), "sobreposicao": sob,
    }


def gravar_par(acao, par):
    """Um par por (video, clipe): gravar troca o que havia; apagar tira."""
    with TRAVA:
        d = ler_referencias()
        d["_leia"] = LEIA
        resto = [p for p in d["pares"] if not (p.get("video") == par["video"] and p.get("clipe") == par["clipe"])]
        if acao == "gravar":
            resto.append(par)
        d["pares"] = resto
        corpo = json.dumps(d, ensure_ascii=False, indent=1) + "\n"
        fd, tmp = tempfile.mkstemp(dir=str(AQUI), prefix=".referencias", suffix=".tmp")
        with os.fdopen(fd, "w", encoding="utf-8", newline="\n") as f:
            f.write(corpo)
        os.replace(tmp, REFERENCIAS)
    return d
