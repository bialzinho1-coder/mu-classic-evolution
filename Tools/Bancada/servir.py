# -*- coding: utf-8 -*-
"""Bancada de Animacao do MU Classic Evolution: servidor local minimo (so a biblioteca padrao do Python).

    python Tools/Bancada/servir.py [--porta 8766] [--abrir]

Serve a pagina (Tools/Bancada/pagina/) e le os arquivos do heroi DIRETO de Client/Assets/Models/ (nada e copiado).
So escuta em 127.0.0.1.

  GET  /                  a pagina
  GET  /modelos/<arquivo> .glb, .json e imagens de Client/Assets/Models/ (so leitura)
  GET  /indice.json       montado em memoria: clipes do heroi, aparencia.json, pegadas.json, nomes dos itens e as regras
                          de mao lidas do codigo do servidor do jogo (ItemCatalog.IsTwoHanded, DualWieldRules)
  GET  /aprovacoes.json   o registro do que o Diretor aprovou ou reprovou
  POST /aprovar           grava um veredito em Tools/Bancada/aprovacoes.json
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
import webbrowser
from pathlib import Path

AQUI = Path(__file__).resolve().parent
RAIZ = AQUI.parents[1]
PAGINA = AQUI / "pagina"
MODELOS = RAIZ / "Client" / "Assets" / "Models"
HEROI = MODELOS / "hero_knight.glb"
APROVACOES = AQUI / "aprovacoes.json"
PERSIST = RAIZ / "Server" / "src" / "MuClassicEvolution.Server.Persistence"

TIPOS = {".html": "text/html; charset=utf-8", ".js": "text/javascript; charset=utf-8", ".mjs": "text/javascript; charset=utf-8",
         ".css": "text/css; charset=utf-8", ".json": "application/json; charset=utf-8", ".glb": "model/gltf-binary",
         ".png": "image/png", ".jpg": "image/jpeg", ".jpeg": "image/jpeg", ".webp": "image/webp"}
DE_MODELOS = {".glb", ".json", ".png", ".jpg", ".jpeg", ".webp"}
VEREDITOS = {"aprovado", "reprovado"}
NOME = re.compile(r"^[A-Za-z0-9_]{1,60}$")
TRAVA = threading.Lock()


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


def indice():
    return {
        "heroi": "hero_knight.glb",
        "clipes": clipes_do_glb(HEROI),
        "aparencia": json.loads(ler(MODELOS / "Armas" / "aparencia.json")),
        "pegadas": json.loads(ler(MODELOS / "hero_knight.pegadas.json")),
        "itens": itens_do_jogo(),
        "duas_maos": duas_maos(),
        "mao_esquerda_armas": mao_esquerda(),
        "impacto": {"padrao": impacto_padrao()},
    }


# ---------------------------------------------------------------------------------------------------- aprovacoes
LEIA = ("Registro da Bancada de Animacao (Tools/Bancada): o que o Diretor aprovou ou reprovou, um veredito por linha, "
        "o mais novo no fim. clipe = o clipe que tocou; nome = o nome pelo qual o jogo o pede; postura = a da arma; "
        "arma e mao_esquerda = os itens montados; avisos = o resumo dos avisos automaticos no momento do veredito.")


def ler_aprovacoes():
    try:
        d = json.loads(APROVACOES.read_text(encoding="utf-8"))
        if isinstance(d, dict) and isinstance(d.get("registros"), list):
            return d
    except (OSError, ValueError):
        pass
    return {"_leia": LEIA, "registros": []}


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
    if not isinstance(postura, str) or (postura and not NOME.match(postura)):
        raise ValueError("postura invalida")
    return {
        "data": datetime.datetime.now().strftime("%Y-%m-%d %H:%M"),
        "clipe": clipe, "nome": nome, "postura": postura,
        "arma": texto(d.get("arma"), 80), "mao_esquerda": texto(d.get("mao_esquerda"), 80),
        "veredito": d["veredito"], "nota": texto(d.get("nota"), 1000), "avisos": texto(d.get("avisos"), 300),
    }


def gravar(reg):
    with TRAVA:
        d = ler_aprovacoes()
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
        alvo = (base / rel).resolve()
        if base.resolve() not in alvo.parents or not alvo.is_file() or (permitidos and alvo.suffix.lower() not in permitidos):
            return self._json(404, {"erro": "nao achei"})
        self._envia(200, alvo.read_bytes(), TIPOS.get(alvo.suffix.lower(), "application/octet-stream"))

    def do_HEAD(self):
        self.do_GET()

    def do_GET(self):
        caminho = self.path.split("?", 1)[0]
        try:
            if caminho in ("/", "/index.html"):
                return self._arquivo(PAGINA, "index.html")
            if caminho == "/indice.json":
                return self._json(200, indice())
            if caminho == "/aprovacoes.json":
                return self._json(200, ler_aprovacoes())
            if caminho.startswith("/modelos/"):
                return self._arquivo(MODELOS, caminho[len("/modelos/"):], DE_MODELOS)
            rel = caminho.lstrip("/")
            if rel and "/" not in rel and Path(rel).suffix in (".js", ".css", ".html"):
                return self._arquivo(PAGINA, rel)
            return self._json(404, {"erro": "nao achei"})
        except (OSError, ValueError) as e:
            return self._json(500, {"erro": str(e.__class__.__name__)})

    def do_POST(self):
        if self.path != "/aprovar":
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
        if n <= 0 or n > 8192:
            return self._json(413, {"erro": "corpo vazio ou grande demais"})
        try:
            reg = validar(json.loads(self.rfile.read(n).decode("utf-8")))
        except (ValueError, UnicodeDecodeError) as e:
            return self._json(400, {"erro": str(e)})
        d = gravar(reg)
        return self._json(200, {"ok": True, "registro": reg, "total": len(d["registros"])})


def main():
    ap = argparse.ArgumentParser(description="Bancada de Animacao (servidor local)")
    ap.add_argument("--porta", type=int, default=8766)
    ap.add_argument("--abrir", action="store_true", help="abre a pagina no navegador depois de ligar")
    a = ap.parse_args()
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
