# -*- coding: utf-8 -*-
"""Confere o validador e a gravacao das referencias de medidas do servidor (medidas.py) e as rotas HTTP novas.

    python -B Tools/Bancada/testes/validar_medidas.py

1. testes/casos_medidas.json: o mesmo arquivo de casos que testes/validar_golpe.mjs passa por pagina/perfis.js
   validarReferencia; os dois tem de dar o veredito escrito em todos.
2. gravar numa pasta temporaria: o mesmo nome com outra caixa sem substituir = Conflito; com substituir fica UM arquivo,
   com o nome de dentro igual ao do arquivo, e sem sobra de .tmp; nome de dentro diferente do pedido = recusado.
3. as rotas HTTP novas num servidor de teste na porta 8767 (desligado no fim), com Me.PASTA numa pasta temporaria:
   GET com ..%2F e com nome reservado = 404; POST ruim = 400; POST bom = 200 e o arquivo vai para a pasta temporaria;
   o mesmo de novo = 409; GET devolve o que foi gravado; /perfis.json e /perfil/<nome>. Nada e gravado no repositorio.
Sai com codigo 1 se algo falhar.
"""
import copy
import http.client
import http.server
import json
import sys
import tempfile
import threading
from pathlib import Path

AQUI = Path(__file__).resolve().parent
sys.path.insert(0, str(AQUI.parent))
import medidas as Me  # noqa: E402
import servir  # noqa: E402

PORTA = 8767
falhas = 0


def confere(ok, msg, extra=""):
    global falhas
    falhas += not ok
    print("  %s %s%s" % ("ok    " if ok else "FALHOU", msg, (" - " + extra) if extra and not ok else ""))


def aplica(base, trocas):
    c = copy.deepcopy(base)
    for caminho, valor in trocas:
        if not caminho:
            c = valor
            continue
        o = c
        for k in caminho[:-1]:
            o = o[k]
        if valor == "@apagar":
            del o[caminho[-1]]
        else:
            o[caminho[-1]] = valor
    return c


def casos():
    print("== 1. casos (testes/casos_medidas.json)")
    d = json.loads((AQUI / "casos_medidas.json").read_text(encoding="utf-8"))
    bateu = 0
    for caso in d["casos"]:
        r = aplica(d["base"], caso["trocas"])
        try:
            e = Me.validar(r)
            v = "recusa" if e else "aceita"
            extra = e[0] if e else ""
        except Exception as err:
            v, extra = "QUEBROU", repr(err)
        if v == caso["veredito"]:
            bateu += 1
        else:
            confere(False, "%s: %s" % (caso["veredito"], caso["motivo"]), "deu %s %s" % (v, extra))
    confere(bateu == len(d["casos"]), "servidor: %d de %d casos com o veredito escrito" % (bateu, len(d["casos"])))
    return d["base"]


def gravacao(base):
    print("== 2. gravar numa pasta temporaria")
    with tempfile.TemporaryDirectory() as tmp:
        p = Path(tmp)
        Me.gravar("teste_caixa", dict(base, nome="teste_caixa"), pasta=p)
        try:
            Me.gravar("TESTE_Caixa", dict(base, nome="TESTE_Caixa"), pasta=p)
            confere(False, "mesmo nome com outra caixa sem substituir: Conflito")
        except Me.Conflito:
            confere(True, "mesmo nome com outra caixa sem substituir: Conflito")
        Me.gravar("TESTE_Caixa", dict(base, nome="TESTE_Caixa", origem="segunda"), substituir=True, pasta=p)
        nomes = sorted(x.name for x in p.iterdir())
        dentro = json.loads((p / nomes[0]).read_text(encoding="utf-8")) if nomes else {}
        confere(nomes == ["TESTE_Caixa.json"] and dentro.get("nome") == "TESTE_Caixa" and dentro.get("origem") == "segunda",
                "com substituir: um arquivo so (%s), nome de dentro = do arquivo, conteudo novo, sem .tmp" % ", ".join(nomes))
        try:
            Me.gravar("outro", dict(base, nome="diferente"), pasta=p)
            confere(False, "nome de dentro diferente do pedido: recusado")
        except ValueError:
            confere(True, "nome de dentro diferente do pedido: recusado")


class _SoEste(http.server.ThreadingHTTPServer):
    allow_reuse_address = False           # no Windows, reuse deixaria o teste "dividir" a porta com um servidor de verdade


def servidor_exclusivo():
    """O servidor de teste na PORTA, so se ela estiver livre: com outro servidor la (o de verdade, com as pastas reais), os
    pedidos do teste gravariam nas pastas reais. Porta ocupada = o teste para, sem pedir nada."""
    import socket
    s = socket.socket()
    s.settimeout(0.5)
    ocupada = s.connect_ex(("127.0.0.1", PORTA)) == 0
    s.close()
    if ocupada:
        raise SystemExit("a porta %d esta ocupada (um servidor da bancada ligado?): desligue antes do teste" % PORTA)
    return _SoEste(("127.0.0.1", PORTA), servir.Bancada)


def pedir(metodo, caminho, corpo=None):
    c = http.client.HTTPConnection("127.0.0.1", PORTA, timeout=10)
    try:
        h = {"Content-Type": "application/json"} if corpo is not None else {}
        dados = json.dumps(corpo).encode("utf-8") if corpo is not None else None
        c.request(metodo, caminho, body=dados, headers=h)
        r = c.getresponse()
        return r.status, r.read()
    finally:
        c.close()


def http_rotas(base):
    print("== 3. rotas HTTP na porta %d (pasta temporaria)" % PORTA)
    with tempfile.TemporaryDirectory() as tmp:
        velha, Me.PASTA = Me.PASTA, Path(tmp)
        srv = servidor_exclusivo()
        t = threading.Thread(target=srv.serve_forever, daemon=True)
        t.start()
        try:
            for caminho in ("/referencia-medidas/..%2Fcomposicoes%2FAttackDual_903_903", "/referencia-medidas/..%2F..%2Fservir",
                            "/referencia-medidas/CON", "/referencia-medidas/nada", "/perfil/..%2Fservir", "/perfil/CON", "/perfil/constructor"):
                st, _ = pedir("GET", caminho)
                confere(st == 404, "GET %s = 404" % caminho, "deu %d" % st)
            ruim = dict(base, nome="ruim", medidas=["qualquer"])
            for nome, corpo in (("medidas ['qualquer']", {"acao": "gravar", "referencia": ruim}),
                                ("sem acao", {"referencia": base}),
                                ("substituir texto", {"acao": "gravar", "referencia": base, "substituir": "sim"}),
                                ("data ruim", {"acao": "gravar", "referencia": dict(base, data="ontem")})):
                st, _ = pedir("POST", "/referencia-medidas", corpo)
                confere(st == 400, "POST ruim (%s) = 400" % nome, "deu %d" % st)
            st, _ = pedir("POST", "/referencia-medidas", {"acao": "gravar", "referencia": dict(base, nome="http_teste")})
            confere(st == 200 and (Path(tmp) / "http_teste.json").is_file(), "POST bom = 200, gravado na pasta temporaria", "deu %d" % st)
            st, _ = pedir("POST", "/referencia-medidas", {"acao": "gravar", "referencia": dict(base, nome="HTTP_teste")})
            confere(st == 409, "o mesmo nome com outra caixa sem substituir = 409", "deu %d" % st)
            st, corpo = pedir("GET", "/referencia-medidas/http_teste")
            confere(st == 200 and json.loads(corpo) == dict(base, nome="http_teste"), "GET devolve o que foi gravado")
            st, corpo = pedir("GET", "/referencias-medidas.json")
            lista = json.loads(corpo)["referencias"] if st == 200 else []
            confere(st == 200 and [x["nome"] for x in lista] == ["http_teste"] and lista[0]["valida"], "a lista mostra so a da pasta temporaria, valida")
            st, corpo = pedir("GET", "/perfis.json")
            perfis = json.loads(corpo)["perfis"] if st == 200 else []
            confere(st == 200 and "ataque_duplo" in perfis and "regras_do_jogo" in perfis, "GET /perfis.json lista ataque_duplo e regras_do_jogo")
            st, corpo = pedir("GET", "/perfil/regras_do_jogo")
            confere(st == 200 and "regra.acerto_antes_do_corte" in json.loads(corpo)["metricas"], "GET /perfil/regras_do_jogo")
        finally:
            srv.shutdown()
            srv.server_close()
            Me.PASTA = velha
    reais = sorted(x.name for x in velha.iterdir()) if velha.is_dir() else []
    confere(reais == ["AttackDual_903_903_jogo.json"], "a pasta real de referencias nao mudou (%s)" % ", ".join(reais))


def main():
    base = casos()
    gravacao(base)
    http_rotas(base)
    print("\n%s" % ("FALHOU: %d" % falhas if falhas else "OK: casos, gravacao e rotas HTTP"))
    return 1 if falhas else 0


if __name__ == "__main__":
    sys.exit(main())
