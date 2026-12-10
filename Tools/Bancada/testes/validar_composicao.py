# -*- coding: utf-8 -*-
"""Confere o validador do servidor (composicoes.py) contra testes/casos_composicao.json: o mesmo arquivo de casos que
testes/validar_composicao.mjs le para o validador da pagina (pagina/composicao.js). Os dois tem de dar o veredito escrito
em todos os casos. Tambem confere que o desconhecido e conservado ao normalizar e que o exemplo gravado esta normalizado.

    python -B Tools/Bancada/testes/validar_composicao.py

Sai com codigo 1 se algum caso falhar.
"""
import copy
import json
import sys
from pathlib import Path

AQUI = Path(__file__).resolve().parent
sys.path.insert(0, str(AQUI.parent))
import composicoes as K  # noqa: E402


def aplica(base, trocas):
    c = copy.deepcopy(base)
    for caminho, valor in trocas:
        if not caminho:
            c = valor
            continue
        o = c
        for k in caminho[:-1]:
            o = o[k]
        k = caminho[-1]
        if valor == "@apagar":
            del o[k]
        elif isinstance(o, list) and k == len(o):
            o.append(valor)
        else:
            o[k] = valor
    return c


def listar_aguenta(base):
    """listar() numa pasta temporaria com arquivos ruins: JSON quebrado, fundo demais, lista, inteiro de 400 digitos,
    substituto solto, bytes que nao sao UTF-8. Cada um sai "valida": false e a lista continua (a pasta real nao e tocada)."""
    import tempfile
    grande = json.dumps(base).replace('"versao_menor": 1', '"versao_menor": 1' + "0" * 399, 1)
    ruins = {
        "quebrado": "{", "fundo": "[" * 100000 + "]" * 100000, "lista": "[1, 2]", "grande": grande,
        "solto": json.dumps(dict(base, nota="x" + chr(0xD800))),       # json.dumps escreve \ud800 (ASCII)
    }
    with tempfile.TemporaryDirectory() as tmp:
        pasta = Path(tmp)
        for nome, txt in ruins.items():
            (pasta / (nome + ".json")).write_text(txt, encoding="utf-8")
        (pasta / "bytes.json").write_bytes(bytes([0xFF, 0xFE, 0x7B]))
        (pasta / "boa.json").write_text(json.dumps(base), encoding="utf-8")
        velha, K.PASTA = K.PASTA, pasta
        extra = ""
        try:
            lista = K.listar()["composicoes"]
            ok = len(lista) == 7 and '"versao_menor": 1000' in grande and \
                all(x["valida"] is False for x in lista if x["nome"] != "boa") and \
                next(x for x in lista if x["nome"] == "boa")["valida"] is True
        except Exception as e:
            ok, extra = False, repr(e)
        finally:
            K.PASTA = velha
    print("  %s listar() aguenta arquivos ruins na pasta (7 arquivos, 6 invalidos)%s" % ("ok    " if ok else "FALHOU", " - " + extra if extra else ""))
    return ok


def main():
    d = json.loads((AQUI / "casos_composicao.json").read_text(encoding="utf-8"))
    falhas = 0
    for caso in d["casos"]:
        c = aplica(d["base"], caso["trocas"])
        try:
            erros = K.validar(c)
            veredito = "recusa" if erros else "aceita"
            extra = erros[0] if erros else ""
        except Exception as e:                      # o validador nunca pode quebrar
            veredito, extra = "QUEBROU", repr(e)
        ok = veredito == caso["veredito"]
        if ok and veredito == "aceita":             # o que e aceito sobrevive a normalizacao (nada se perde)
            n = K.normalizar(c)
            ok = json.dumps(K.normalizar(n), sort_keys=True) == json.dumps(n, sort_keys=True) and not K.validar(n)
            for t in c.get("trilhas", []):
                if t.get("bloco") not in K.BLOCOS and t not in n["trilhas"]:
                    ok, extra = False, "bloco desconhecido perdido"
            for k in c:
                if k not in n:
                    ok, extra = False, "campo %s perdido" % k
        falhas += not ok
        print("  %s %-7s %s%s" % ("ok    " if ok else "FALHOU", caso["veredito"], caso["motivo"], (" - " + extra) if extra and not ok else ""))
    ex = AQUI.parent / "composicoes" / "AttackDual_903_903.json"
    c = json.loads(ex.read_text(encoding="utf-8"))
    ok = not K.validar(c) and K.normalizar(c) == c
    falhas += not ok
    print("  %s exemplo composicoes/AttackDual_903_903.json valido e ja normalizado" % ("ok    " if ok else "FALHOU"))
    falhas += not listar_aguenta(d["base"])
    print("\n%s" % ("FALHOU: %d" % falhas if falhas else "OK: %d casos com o veredito escrito" % len(d["casos"])))
    return 1 if falhas else 0


if __name__ == "__main__":
    sys.exit(main())
