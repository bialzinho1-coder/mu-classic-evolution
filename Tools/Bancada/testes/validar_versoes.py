# -*- coding: utf-8 -*-
"""Bancada de Animacao, rodada 8: VERSOES, TRAVA DE APROVACAO, CAPTURA e as rotas novas (so a biblioteca padrao).

    python -B Tools/Bancada/testes/validar_versoes.py

1. composicoes.py numa pasta temporaria: revisao 1, 2, 3; o historico guarda a anterior com data e motivo; restaurar vira
   revisao NOVA (nada se perde); apagar guarda antes; teto de versoes sem tirar a aprovada; revisao aprovada trava gravar,
   restaurar e apagar sem autorizado_pelo_diretor; o registro de alteracoes.
2. as rotas novas num servidor de teste na porta 8767 (desligado no fim), com composicoes, aprovacoes e capturas em pastas
   temporarias: POST /composicao (motivo, 423), GET /composicao-versoes, /composicao-versao, /composicao-alteracoes,
   POST /composicao-restaurar, POST /captura (nome, PNG, tamanho) e POST /aprovar com composicao (conteudo igual ao arquivo).
Nada e gravado no repositorio: confere no fim que composicoes/ e aprovacoes.json reais nao mudaram.
"""
import base64
import hashlib
import http.client
import http.server
import json
import sys
import tempfile
import threading
from pathlib import Path

AQUI = Path(__file__).resolve().parent
sys.path.insert(0, str(AQUI.parent))
import composicoes as K  # noqa: E402
import servir  # noqa: E402

PORTA = 8767
falhas = 0


def confere(cond, nome, detalhe=""):
    global falhas
    print("  %s  %s%s" % ("ok    " if cond else "FALHOU", nome, "" if cond or not detalhe else " — " + detalhe))
    if not cond:
        falhas += 1


def hash_pasta(p):
    h = hashlib.sha256()
    if p.is_dir():
        for f in sorted(p.rglob("*")):
            if f.is_file():
                h.update(str(f.relative_to(p)).encode())
                h.update(f.read_bytes())
    elif p.is_file():
        h.update(p.read_bytes())
    return h.hexdigest()


def base():
    return K.normalizar(json.loads((AQUI.parent / "composicoes" / "AttackDual_903_903.json").read_text(encoding="utf-8")))


def aprovacao(nome, rev, veredito="aprovado"):
    return {"registros": [{"tipo": "composicao", "composicao": nome, "revisao": rev, "veredito": veredito}]}


def pasta_e_versoes():
    print("== 1. versoes, historico e trava (composicoes.py, pasta temporaria)")
    with tempfile.TemporaryDirectory() as tmp:
        velha, velhaA = K.PASTA, K.APROVACOES
        K.PASTA, K.APROVACOES = Path(tmp) / "c", Path(tmp) / "aprovacoes.json"
        try:
            c = base()
            c.pop("revisao", None)
            c["nome"] = "teste"
            K.gravar("teste", dict(c))
            a = K.ler("teste")
            reg0 = K.ler_alteracoes("teste")
            confere(a["revisao"] == 1 and not K.listar_versoes("teste")["versoes"] and reg0[-1]["campo"] == "(criada)" and reg0[-1]["origem"] == "pagina",
                    "primeira gravacao: revisao 1, sem versao guardada; o registro diz (criada), origem pagina")
            c2 = json.loads(json.dumps(c))
            c2["trilhas"][0]["inicio"] = {"valor": 0.2, "origem": "manual"}
            K.gravar("teste", c2, True, "mudei o inicio")
            v = K.listar_versoes("teste")
            ult = K.ler_alteracoes("teste")[-1]
            confere(ult["campo"] == "trilhas[rastro_dir].inicio" and ult["antes"]["valor"] == 0.12 and ult["depois"]["valor"] == 0.2 and ult["revisao_nova"] == 2
                    and ult["origem"] == "pagina", "toda gravacao registra a diferenca calculada por quem grava (campo, antes, depois, origem)")
            confere(K.ler("teste")["revisao"] == 2 and [x["revisao"] for x in v["versoes"]] == [1] and v["versoes"][0]["motivo"] == "mudei o inicio"
                    and v["versoes"][0]["substituida_em"], "substituir: revisao 2, a 1 no historico com data e motivo")
            h1 = json.loads((K.PASTA / "historico" / "teste" / "1.json").read_text(encoding="utf-8"))
            confere(h1["formato"] == "bancada-historico" and h1["versao"] == 1 and h1["composicao"]["trilhas"][0]["inicio"]["valor"] == 0.12,
                    "o historico guarda o arquivo anterior inteiro (formato e versao)")
            try:
                K.gravar("teste", dict(c2), False)
                confere(False, "sem substituir: Conflito")
            except K.Conflito:
                confere(True, "sem substituir: Conflito")
            r = K.restaurar("teste", 1, "voltar")
            atual = K.ler("teste")
            sem = lambda x: {k: y for k, y in x.items() if k != "revisao"}
            confere(atual["revisao"] == 3 and sem(atual) == sem(K.ler_versao("teste", 1)) and K.ler_versao("teste", 2)["trilhas"][0]["inicio"]["valor"] == 0.2,
                    "restaurar a 1: vira a revisao 3, igual a 1; a 2 continua no historico")
            confere(K.ler_alteracoes("teste")[-1]["origem"] == "restaurar", "restaurar registra com origem restaurar")
            confere(r["revisao"] == 3 and "restaurada a revisao 1" in K.listar_versoes("teste")["versoes"][-1]["motivo"], "o motivo diz de onde veio")
            confere(K.proxima_revisao("teste") == 4, "proxima_revisao = 4")
            # trava
            K.APROVACOES.write_text(json.dumps(aprovacao("teste", 3)), encoding="utf-8")
            for nome, fn in (("gravar por cima", lambda aut: K.gravar("teste", dict(c), True, "x", None, aut)),
                             ("restaurar", lambda aut: K.restaurar("teste", 2, "x", None, aut)),
                             ("apagar", lambda aut: K.apagar("teste", None, aut))):
                try:
                    fn(None)
                    confere(False, "aprovada: %s recusa sem autorizacao" % nome)
                except K.Travada:
                    confere(True, "aprovada: %s recusa sem autorizacao (Travada)" % nome)
            confere(K.ler("teste")["revisao"] == 3, "a aprovada continua a revisao 3 (nada mudou)")
            K.gravar("teste", dict(c), True, "o Diretor pediu", None, "Diretor, conversa de 2026-12-10")
            v = K.listar_versoes("teste")
            confere(K.ler("teste")["revisao"] == 4 and v["versoes"][-1].get("autorizado_pelo_diretor") == "Diretor, conversa de 2026-12-10",
                    "com autorizado_pelo_diretor grava (revisao 4) e o historico guarda a autorizacao")
            K.APROVACOES.write_text(json.dumps({"registros": aprovacao("teste", 3)["registros"] + aprovacao("teste", 3, "reprovado")["registros"]}), encoding="utf-8")
            confere(K.revisao_aprovada(json.loads(K.APROVACOES.read_text()), "teste") is None, "reprovada depois de aprovada: destrava")
            # teto
            velhoMax, K.MAX_VERSOES = K.MAX_VERSOES, 3
            K.APROVACOES.write_text(json.dumps(aprovacao("teste", 1)), encoding="utf-8")
            for i in range(4):
                K.gravar("teste", dict(c), True, "giro %d" % i, None, "teste do teto")
            guardadas = sorted(int(f.stem) for f in (K.PASTA / "historico" / "teste").glob("*.json") if f.stem.isdigit())
            K.MAX_VERSOES = velhoMax
            confere(len(guardadas) == 3 and 1 in guardadas, "teto de versoes: fica o teto, a aprovada mais nova (1) nunca sai (%s)" % guardadas)
            confere(all(json.loads((K.PASTA / "historico" / "teste" / ("%d.json" % n)).read_text(encoding="utf-8"))["composicao"]["revisao"] == n for n in guardadas),
                    "o numero de cada arquivo do historico e a revisao de dentro")
            # alteracoes
            antes_n = len(K.ler_alteracoes("teste"))
            n = K.registrar_alteracoes("teste", [{"rodada": 1, "campo": "inicio", "antes": 0.12, "depois": 0.25}])
            confere(n == antes_n + 1 and K.ler_alteracoes("teste")[-1]["depois"] == 0.25, "registrar_alteracoes acrescenta ao registro")
            try:
                K.registrar_alteracoes("teste", "nada")
                confere(False, "alteracoes ruins recusadas")
            except ValueError:
                confere(True, "alteracoes ruins recusadas")
            K.APROVACOES.write_text(json.dumps({"registros": []}), encoding="utf-8")
            K.apagar("teste", None, None, "fim do teste")
            confere(K.ler("teste") is None and K.listar_versoes("teste")["versoes"][-1]["motivo"] == "fim do teste", "apagar guarda antes no historico")
            K.gravar("teste", dict(c))
            confere(K.ler("teste")["revisao"] > max(guardadas), "gravar de novo depois de apagar continua a numeracao")
            for x in (0, 1.5, "1", 10 ** 10):
                confere(bool(K.validar(dict(c, revisao=x))), "revisao %r recusada pela validacao" % (x,))
        finally:
            K.PASTA, K.APROVACOES = velha, velhaA


GRAVADOR = r"""
import json, sys
sys.path.insert(0, sys.argv[1])
import composicoes as K
from pathlib import Path
K.PASTA = Path(sys.argv[2]); K.APROVACOES = Path(sys.argv[3])
c = json.loads(Path(sys.argv[4]).read_text(encoding="utf-8"))
ok = []
for i in range(int(sys.argv[6])):
    c["nota"] = "%s %d" % (sys.argv[5], i)
    while True:
        try:
            r = K.gravar_revisao("dupla", dict(c), True, "%s %d" % (sys.argv[5], i))
            ok.append(r["revisao"]); break
        except K.Conflito:
            pass
print(json.dumps(ok))
"""


def mais_casos():
    print("== 1b. aprovacoes ilegiveis, registro corrompido, origem do ciclo, dois gravadores")
    import subprocess
    with tempfile.TemporaryDirectory() as tmp:
        velha, velhaA = K.PASTA, K.APROVACOES
        K.PASTA, K.APROVACOES = Path(tmp) / "c", Path(tmp) / "aprovacoes.json"
        try:
            c = base()
            c.pop("revisao", None)
            c["nome"] = "outra"
            K.gravar("outra", dict(c))
            # 2. aprovacoes ilegivel: toda gravacao recusa; arquivo que nao existe = sem veredito
            K.APROVACOES.write_text("{ isto nao e json", encoding="utf-8")
            for nome, fn in (("gravar", lambda: K.gravar("outra", dict(c), True)), ("restaurar", lambda: K.restaurar("outra", 1)),
                             ("apagar", lambda: K.apagar("outra")), ("gravar nova", lambda: K.gravar("nova", dict(c, nome="nova")))):
                try:
                    fn()
                    confere(False, "aprovacoes.json ilegivel: %s recusa" % nome)
                except K.AprovacoesIlegiveis as e:
                    confere("ilegivel" in str(e), "aprovacoes.json ilegivel: %s recusa (%s)" % (nome, e))
            K.APROVACOES.write_text(json.dumps({"registros": "x"}), encoding="utf-8")
            try:
                K.gravar("outra", dict(c), True)
                confere(False, "aprovacoes com registros que nao e lista: recusa")
            except K.AprovacoesIlegiveis:
                confere(True, "aprovacoes com registros que nao e lista: recusa")
            K.APROVACOES.unlink()
            confere(K.gravar_revisao("outra", dict(c), True)["revisao"] == 2, "aprovacoes.json que nao existe: sem veredito, grava")
            # 8. registro corrompido: posto de lado, nunca regravado por cima nem sumido
            f = K.PASTA / "historico" / "outra" / "alteracoes.json"
            f.write_text("lixo{", encoding="utf-8")
            try:
                K.ler_alteracoes("outra")
                confere(False, "registro ilegivel: ler avisa (nao devolve lista vazia calada)")
            except ValueError:
                confere(True, "registro ilegivel: ler avisa (nao devolve lista vazia calada)")
            confere(K.listar_versoes("outra").get("alteracoes_ilegivel") is True, "listar_versoes marca alteracoes_ilegivel")
            g = K.gravar_revisao("outra", dict(c), True)
            lado = list((K.PASTA / "historico" / "outra").glob("alteracoes.ilegivel-*.json"))
            confere(len(lado) == 1 and lado[0].read_text(encoding="utf-8") == "lixo{" and any("posto de lado" in a for a in g["avisos"]),
                    "a gravacao seguinte poe o registro ilegivel de lado (conteudo intacto) e avisa")
            # 7. origem ajuste_do_ciclo sem rodada registrada: vira manual, com aviso
            falso = json.loads(json.dumps(c))
            falso["trilhas"][0]["inicio"] = {"valor": 0.3, "origem": "ajuste_do_ciclo", "ciclo": {"revisao": 4, "rodada": 1, "correcao": "janela_na_execucao"}}
            g = K.gravar_revisao("outra", falso, True)
            gr = K.ler("outra")["trilhas"][0]["inicio"]
            confere(gr == {"valor": 0.3, "origem": "manual"} and any("ajuste_do_ciclo" in a for a in g["avisos"]),
                    "ajuste_do_ciclo declarado pela pagina sem rodada registrada: gravado como manual, com aviso")
            nrev = K.proxima_revisao("outra")
            bom = json.loads(json.dumps(c))
            bom["trilhas"][0]["inicio"] = {"valor": 0.25, "origem": "ajuste_do_ciclo", "ciclo": {"revisao": nrev, "rodada": 1, "correcao": "janela_na_execucao"}}
            g = K.gravar_revisao("outra", bom, True, "ciclo", None, None, "ciclo",
                                 [{"campo": "trilhas[rastro_dir].inicio", "rodada": 1, "depois": 0.25, "correcao": "janela_na_execucao", "metrica_alvo": "rastro.ponta_lenta"}], nrev)
            e = K.ler_alteracoes("outra")[-1]
            confere(K.ler("outra")["trilhas"][0]["inicio"]["origem"] == "ajuste_do_ciclo" and not g["avisos"] and e["origem"] == "ciclo" and e["rodada"] == 1
                    and e["metrica_alvo"] == "rastro.ponta_lenta", "ajuste_do_ciclo com a rodada desta gravacao do ciclo: fica, e o registro tem rodada e metrica alvo")
            mais = json.loads(json.dumps(K.ler("outra")))
            mais["nota"] = "mudei so a nota"
            g = K.gravar_revisao("outra", mais, True)
            confere(K.ler("outra")["trilhas"][0]["inicio"]["origem"] == "ajuste_do_ciclo" and not g["avisos"], "valor do ciclo que nao mudou continua ajuste_do_ciclo")
            m2 = json.loads(json.dumps(K.ler("outra")))
            m2["trilhas"][0]["inicio"] = {"valor": 0.4, "origem": "manual"}
            K.gravar_revisao("outra", m2, True)
            K.restaurar("outra", nrev)
            confere(K.ler("outra")["trilhas"][0]["inicio"]["origem"] == "ajuste_do_ciclo", "restaurar a revisao do ciclo: o registro sustenta a origem")
            try:
                K.gravar_revisao("outra", dict(c), True, None, None, None, "ciclo", [], 1)
                confere(False, "revisao_esperada velha: Conflito antes de gravar")
            except K.Conflito:
                confere(True, "revisao_esperada velha: Conflito antes de gravar")
            # 6. dois gravadores (dois processos): nenhuma gravacao que respondeu ok some
            c["nome"] = "dupla"
            K.gravar("dupla", dict(c))
            fc = Path(tmp) / "c.json"
            fc.write_text(json.dumps(c), encoding="utf-8")
            args = lambda q: [sys.executable, "-I", "-B", "-c", GRAVADOR, str(AQUI.parent), str(K.PASTA), str(K.APROVACOES), str(fc), q, "12"]
            ps = [subprocess.Popen(args(q), stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True) for q in ("A", "B")]
            res = [json.loads(x.communicate(timeout=120)[0]) for x in ps]
            todas = sorted(res[0] + res[1])
            h = K.PASTA / "historico" / "dupla"
            guardadas = {int(f.stem): json.loads(f.read_text(encoding="utf-8")) for f in h.glob("*.json") if f.stem.isdigit()}
            atual = K.ler("dupla")
            vistos = {n: g["composicao"].get("nota") for n, g in guardadas.items()}
            vistos[atual["revisao"]] = atual.get("nota")
            confere(todas == list(range(2, 26)) and all(n in vistos for n in todas), "dois processos, 24 gravacoes ok: revisoes 2..25 sem repetir, todas no historico ou atuais")
            confere(all(g["revisao"] == n and g["composicao"]["revisao"] == n for n, g in guardadas.items()), "historico com 2 gravadores: numero do arquivo = revisao de dentro")
            reg = K.ler_alteracoes("dupla")
            confere(sorted(e["revisao_nova"] for e in reg if e["origem"] == "pagina" and e["campo"] != "(criada)") == todas, "o registro tem uma entrada por gravacao, sem perder nenhuma")
            confere(not (K.PASTA / ".trava").exists(), "a trava entre processos foi solta")
            (K.PASTA / ".trava").write_text("velha", encoding="utf-8")
            import os as _os, time as _t
            _os.utime(K.PASTA / ".trava", (_t.time() - 120, _t.time() - 120))
            confere(K.gravar_revisao("dupla", dict(c), True)["revisao"] == 26, "trava velha (de processo que morreu) e removida")
        finally:
            K.PASTA, K.APROVACOES = velha, velhaA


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


def pedir(metodo, caminho, corpo=None, cab=None):
    c = http.client.HTTPConnection("127.0.0.1", PORTA, timeout=10)
    try:
        h = {"Content-Type": "application/json"} if corpo is not None else {}
        h.update(cab or {})
        dados = (corpo if isinstance(corpo, bytes) else json.dumps(corpo).encode("utf-8")) if corpo is not None else None
        c.request(metodo, caminho, body=dados, headers=h)
        r = c.getresponse()
        return r.status, r.read()
    finally:
        c.close()


def png_minimo():
    import struct
    import zlib
    cru = b"\x00\xff\x00\x00"
    ihdr = struct.pack(">IIBBBBB", 1, 1, 8, 2, 0, 0, 0)
    bloco = lambda t, d: struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d) & 0xffffffff)
    return b"\x89PNG\r\n\x1a\n" + bloco(b"IHDR", ihdr) + bloco(b"IDAT", zlib.compress(cru)) + bloco(b"IEND", b"")


def http_rotas():
    print("== 2. rotas novas na porta %d (pastas temporarias)" % PORTA)
    with tempfile.TemporaryDirectory() as tmp:
        t = Path(tmp)
        velhas = (K.PASTA, K.APROVACOES, servir.APROVACOES, servir.CAPTURAS)
        K.PASTA, K.APROVACOES, servir.APROVACOES, servir.CAPTURAS = t / "c", t / "aprov.json", t / "aprov.json", t / "capturas"
        srv = servidor_exclusivo()
        threading.Thread(target=srv.serve_forever, daemon=True).start()
        try:
            c = base()
            c.pop("revisao", None)
            st, r = pedir("POST", "/composicao", {"acao": "gravar", "composicao": c})
            confere(st == 200 and json.loads(r)["composicao"]["revisao"] == 1, "POST /composicao: revisao 1 na resposta")
            c2 = json.loads(json.dumps(c))
            c2["trilhas"][0]["fim"] = {"valor": 0.45, "origem": "manual"}
            st, r = pedir("POST", "/composicao", {"acao": "gravar", "composicao": c2, "substituir": True, "motivo": "fim 45%"})
            confere(st == 200 and json.loads(r)["composicao"]["revisao"] == 2, "POST substituir com motivo: revisao 2")
            st, r = pedir("GET", "/composicao-versoes/AttackDual_903_903")
            v = json.loads(r)
            confere(st == 200 and v["atual"]["revisao"] == 2 and v["versoes"][0]["motivo"] == "fim 45%", "GET /composicao-versoes")
            st, r = pedir("GET", "/composicao-versao/AttackDual_903_903/1")
            confere(st == 200 and json.loads(r)["trilhas"][0]["fim"]["valor"] == 0.5, "GET /composicao-versao/<nome>/1")
            for caminho in ("/composicao-versao/AttackDual_903_903/9", "/composicao-versao/AttackDual_903_903/x", "/composicao-versao/..%2Fservir/1",
                            "/composicao-versoes/CON", "/composicao-versoes/nada", "/composicao-alteracoes/..%2Fx"):
                st, _ = pedir("GET", caminho)
                confere(st == 404, "GET %s = 404" % caminho, "deu %d" % st)
            st, r = pedir("POST", "/composicao-restaurar", {"nome": "AttackDual_903_903", "revisao": 1, "motivo": "voltar"})
            confere(st == 200 and json.loads(r)["revisao"] == 3, "POST /composicao-restaurar: a 1 volta como revisao 3")
            st, _ = pedir("POST", "/composicao-restaurar", {"nome": "AttackDual_903_903", "revisao": 99})
            confere(st == 400, "restaurar revisao que nao existe = 400")
            st, _ = pedir("POST", "/composicao-restaurar", {"nome": "../x", "revisao": 1})
            confere(st == 400, "restaurar nome ruim = 400")
            # veredito de composicao: so o que esta gravado
            atual = K.ler("AttackDual_903_903")
            vered = {"clipe": "AttackDual", "nome": "Attack", "postura": "Dual", "veredito": "aprovado", "modelo": "jogo", "composicao": "AttackDual_903_903",
                     "revisao": 3, "conteudo": atual, "resumo": "28 dentro, 5 fora", "regras": "regras_do_jogo v1"}
            st, r = pedir("POST", "/aprovar", dict(vered, revisao=2))
            confere(st == 400 and "nao e a gravada" in json.loads(r)["erro"], "aprovar revisao que nao e a gravada = 400")
            st, r = pedir("POST", "/aprovar", dict(vered, conteudo=c2))
            confere(st == 400 and "difere" in json.loads(r)["erro"], "aprovar com conteudo diferente do arquivo = 400")
            st, r = pedir("POST", "/aprovar", vered)
            reg = json.loads(r).get("registro", {})
            confere(st == 200 and reg.get("tipo") == "composicao" and reg.get("revisao") == 3 and reg.get("resumo") == "28 dentro, 5 fora",
                    "aprovar a revisao gravada = 200 (tipo composicao, revisao, resumo)")
            st, r = pedir("POST", "/composicao", {"acao": "gravar", "composicao": c2, "substituir": True})
            confere(st == 423 and json.loads(r).get("travada"), "composicao aprovada: POST substituir = 423")
            st, _ = pedir("POST", "/composicao-restaurar", {"nome": "AttackDual_903_903", "revisao": 2})
            confere(st == 423, "composicao aprovada: restaurar = 423")
            st, _ = pedir("POST", "/composicao", {"acao": "apagar", "nome": "AttackDual_903_903"})
            confere(st == 423, "composicao aprovada: apagar = 423")
            st, r = pedir("POST", "/composicao", {"acao": "gravar", "composicao": c2, "substituir": True, "autorizado_pelo_diretor": "teste: Diretor autorizou"})
            confere(st == 200 and json.loads(r)["composicao"]["revisao"] == 4, "com autorizado_pelo_diretor: grava a revisao 4")
            st, _ = pedir("POST", "/composicao", {"acao": "gravar", "composicao": c2, "substituir": True, "autorizado_pelo_diretor": 5})
            confere(st == 400, "autorizado_pelo_diretor que nao e texto = 400")
            st, r = pedir("GET", "/composicao-alteracoes/AttackDual_903_903")
            confere(st == 200 and [e["origem"] for e in json.loads(r)["alteracoes"]][-1] == "pagina" and len(json.loads(r)["alteracoes"]) >= 4,
                    "GET /composicao-alteracoes: uma entrada por gravacao (pagina, restaurar)")
            # aprovacoes ilegivel: toda gravacao recusa; /aprovar nao regrava a partir de lista vazia
            ruim = b'{"registros": [ {"veredito": "aprovado"} ,,, '
            (t / "aprov.json").write_bytes(ruim)
            st, r = pedir("POST", "/composicao", {"acao": "gravar", "composicao": c2, "substituir": True, "autorizado_pelo_diretor": "x"})
            confere(st == 423 and "ilegivel" in json.loads(r)["erro"], "aprovacoes ilegivel: POST /composicao = 423")
            st, _ = pedir("POST", "/composicao-restaurar", {"nome": "AttackDual_903_903", "revisao": 1, "autorizado_pelo_diretor": "x"})
            confere(st == 423, "aprovacoes ilegivel: restaurar = 423")
            st, _ = pedir("POST", "/aprovar", {"clipe": "Attack", "veredito": "aprovado"})
            confere(st == 423 and (t / "aprov.json").read_bytes() == ruim, "aprovacoes ilegivel: POST /aprovar = 423 e o arquivo fica intacto")
            (t / "aprov.json").write_text(json.dumps({"registros": [{"tipo": "composicao", "composicao": "AttackDual_903_903", "revisao": 3, "veredito": "aprovado"}]}), encoding="utf-8")
            # captura
            png = "data:image/png;base64," + base64.b64encode(png_minimo()).decode()
            st, r = pedir("POST", "/captura", {"nome": "teste_1", "png": png})
            confere(st == 200 and (t / "capturas" / "teste_1.png").read_bytes() == png_minimo() and json.loads(r)["nao_prova"], "POST /captura grava o PNG e diz o que nao prova")
            for nome, corpo in (("nome com ..", {"nome": "../x", "png": png}), ("nome CON", {"nome": "CON", "png": png}),
                                ("nao PNG", {"nome": "x", "png": "data:image/png;base64," + base64.b64encode(b"GIF89a").decode()}),
                                ("base64 ruim", {"nome": "x", "png": "data:image/png;base64,@@@"}), ("jpeg", {"nome": "x", "png": "data:image/jpeg;base64,AAAA"})):
                st, _ = pedir("POST", "/captura", corpo)
                confere(st == 400, "POST /captura ruim (%s) = 400" % nome, "deu %d" % st)
            cx = http.client.HTTPConnection("127.0.0.1", PORTA, timeout=10)
            cx.putrequest("POST", "/captura")
            cx.putheader("Content-Type", "application/json")
            cx.putheader("Content-Length", str(servir.CAPTURA_MAX + 1))
            cx.endheaders()                                  # so o cabecalho: o servidor recusa antes de ler o corpo
            st = cx.getresponse().status
            cx.close()
            confere(st == 413, "POST /captura maior que o teto = 413")
            st, _ = pedir("POST", "/captura", {"nome": "x", "png": png}, {"Origin": "http://outro.site"})
            confere(st == 403, "POST /captura de outra origem = 403")
        finally:
            srv.shutdown()
            srv.server_close()
            K.PASTA, K.APROVACOES, servir.APROVACOES, servir.CAPTURAS = velhas


def main():
    reais = {p: hash_pasta(p) for p in (AQUI.parent / "composicoes", AQUI.parent / "aprovacoes.json", AQUI.parent / "perfis")}
    pasta_e_versoes()
    mais_casos()
    http_rotas()
    confere(all(hash_pasta(p) == h for p, h in reais.items()), "composicoes/, aprovacoes.json e perfis/ reais nao mudaram")
    print("\n%s" % ("FALHOU: %d" % falhas if falhas else "OK: versoes, trava, captura e rotas"))
    return 1 if falhas else 0


if __name__ == "__main__":
    sys.exit(main())
