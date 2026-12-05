# -*- coding: utf-8 -*-
"""Confere e atualiza os blocos automáticos de Documentation/PROJECT_STATUS.md.

    python Tools/Docs/painel_status.py              confere: mostra os fatos, o git e o que divergiu do painel
    python Tools/Docs/painel_status.py --atualizar  regrava os blocos automáticos do painel

Os blocos automáticos ficam entre <!-- AUTO:nome --> e <!-- /AUTO:nome -->. Tudo o que está fora deles
(status dos sistemas, problemas, continuidade) é escrito pelo Game Director, com evidência.
O script só conta o que existe; não roda testes nem altera código.
"""
import glob, io, os, re, subprocess, sys

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
DOCS = os.path.join(REPO, "Documentation")
PANEL = os.path.join(DOCS, "PROJECT_STATUS.md")
SRC = os.path.join(REPO, "Server", "src")
STATES = ["APROVADA", "EM ANÁLISE", "AGUARDANDO APROVAÇÃO", "PROPOSTA", "REJEITADA", "SUBSTITUÍDA"]


def read(path):
    with io.open(path, "r", encoding="utf-8", newline="") as f:
        return f.read()


def git(*args):
    try:
        out = subprocess.run(["git", "-C", REPO] + list(args), capture_output=True, text=True, encoding="utf-8")
        return out.stdout.strip() if out.returncode == 0 else None
    except OSError:
        return None


def count(pattern):
    return len(glob.glob(os.path.join(REPO, *pattern.split("/")), recursive=True))


# ---------------------------------------------------------------- decisões
def decisions():
    text = read(os.path.join(DOCS, "DECISIONS.md")).replace("\r", "")
    approved_part, _, rest = text.partition("\n## Decisões Propostas")
    proposed_part, _, pending_part = rest.partition("\n## Decisões Pendentes")
    pending_part = pending_part.partition("\n## ")[0]

    records = {}
    for path in glob.glob(os.path.join(DOCS, "Decisions", "DEC-*.md")):
        found = re.match(r"DEC-(\d+)_", os.path.basename(path))
        state = re.search(r"^\| \*\*Status\*\* \| ([^|]+?) \|", read(path), re.M)
        if found and state:
            records[int(found.group(1))] = state.group(1).strip().upper()

    def title_of(body):
        bold = re.match(r"\*\*(.+?)\*\*", body)  # só vale como título o negrito que abre a linha
        title = bold.group(1) if bold else re.split(r"\.\s|\s\*\*", body, 1)[0]
        title = re.sub(r"[`*~]", "", title).strip().rstrip(":.")
        return title if len(title) <= 90 else title[:87].rsplit(" ", 1)[0] + "…"

    rows = []
    for part, proposed in ((approved_part, False), (proposed_part, True)):
        for line in part.split("\n"):
            m = re.match(r"^\| (\d+) \| (.*)$", line)
            if not m:
                continue
            n, body = int(m.group(1)), m.group(2).rstrip().rstrip("|").rstrip()
            last = body.rsplit(" | ", 1)[-1].strip()
            if n in records:
                state = records[n]
            elif proposed:
                state = next((s for s in ("AGUARDANDO APROVAÇÃO", "EM ANÁLISE") if s in body.upper()), "PROPOSTA")
            elif last.startswith("⛔"):
                state = "SUBSTITUÍDA"
            elif last.startswith("🟡"):
                state = "PROPOSTA"
            elif "REJEITADA" in last.upper():
                state = "REJEITADA"
            else:
                state = "APROVADA"
            rows.append((n, state, title_of(body)))
    pending = len(re.findall(r"^- ⬜", pending_part, re.M))
    return rows, pending


def block_decisions(rows, pending):
    by_state = {s: [r for r in rows if r[1] == s] for s in STATES}
    last = max(rows)
    out = [
        "| Estado | Quantas | Quais |",
        "|---|---|---|",
    ]
    for state in STATES:
        items = by_state[state]
        if state == "APROVADA":
            which = "#1 a #%d, menos as listadas abaixo — ver o [índice](Decisions/INDEX.md)" % last[0]
        else:
            which = "; ".join("#%d %s" % (n, t) for n, _, t in items) or "nenhuma"
        out.append("| %s | %d | %s |" % (state, len(items), which))
    out += [
        "",
        "- **Última decisão registrada:** #%d — %s." % (last[0], last[2]),
        "- **Pendências sem definição** (seção \"Decisões Pendentes\" do `DECISIONS.md`): %d." % pending,
    ]
    return "\n".join(out)


# ---------------------------------------------------------------- fatos do código e do roadmap
def block_facts():
    roadmap = read(os.path.join(DOCS, "ROADMAP.md"))
    done = len(re.findall(r"^\s*- \[x\]", roadmap, re.M))
    open_ = len(re.findall(r"^\s*- \[ \]", roadmap, re.M))

    opcodes = 0
    enum = re.search(r"public enum GameOpcode.*?\n\}", read(os.path.join(SRC, "MuClassicEvolution.Server.Network", "LoginMessages.cs")), re.S)
    if enum:
        opcodes = len(re.findall(r"=\s*\d+", enum.group(0)))
    classes = re.search(r"enum CharacterClass.*?\}", read(os.path.join(SRC, "MuClassicEvolution.Server.Persistence", "CharacterClass.cs")), re.S)
    classes = len(re.findall(r"=\s*\d+", classes.group(0))) if classes else 0
    creatable = 0
    info = os.path.join(REPO, "Client", "Scripts", "ClassInfo.cs")
    if os.path.exists(info):
        found = re.search(r"Creatable\s*=\s*\{(.*?)\};", read(info), re.S)
        creatable = len(re.findall(r"\(CharacterClass\.", found.group(1))) if found else 0
    migrations = [p for p in glob.glob(os.path.join(SRC, "MuClassicEvolution.Server.Persistence", "Migrations", "*.cs"))
                  if not p.endswith(".Designer.cs") and "Snapshot" not in p]
    code = git("log", "-1", "--format=%h (%ad) %s", "--date=short", "--", "Server", "Client") or "não disponível"

    facts = [
        ("Roadmap: itens marcados / em aberto", "%d / %d" % (done, open_)),
        ("Classes no servidor / com criação liberada no jogo", "%d / %d" % (classes, creatable)),
        ("Opcodes do protocolo", str(opcodes)),
        ("Migrações do banco", str(len(migrations))),
        ("Serviços / registros em memória (`Server.Host`)", "%d / %d" % (
            count("Server/src/MuClassicEvolution.Server.Host/*Service.cs"),
            count("Server/src/MuClassicEvolution.Server.Host/*Registry.cs"))),
        ("Arquivos de regras (`*Rules.cs`, `*Formulas.cs`)", str(
            count("Server/src/MuClassicEvolution.Server.Persistence/*Rules.cs")
            + count("Server/src/MuClassicEvolution.Server.Persistence/*Formulas.cs"))),
        ("Arquivos de teste: jogo / rede", "%d / %d" % (
            count("Server/tests/MuClassicEvolution.Server.Gameplay.Tests/*.cs"),
            count("Server/tests/MuClassicEvolution.Server.Network.Tests/*.cs"))),
        ("Arquivos de áudio no cliente", str(sum(count("Client/Assets/**/*." + ext) for ext in ("ogg", "wav", "mp3")))),
        ("Último commit que mexeu no código do jogo", code),
    ]
    return "\n".join(["| Fato contado no repositório | Valor |", "|---|---|"] + ["| %s | %s |" % f for f in facts])


# ---------------------------------------------------------------- painel
def blocks_in(text):
    return {m.group(1): m.group(2).strip("\n") for m in
            re.finditer(r"<!-- AUTO:(\w+) -->\n(.*?)\n?<!-- /AUTO:\1 -->", text.replace("\r", ""), re.S)}


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    rows, pending = decisions()
    fresh = {"fatos": block_facts(), "decisoes": block_decisions(rows, pending)}

    if not os.path.exists(PANEL):
        print("PROJECT_STATUS.md não existe em Documentation/.")
        return 1
    raw = read(PANEL)
    newline = "\r\n" if "\r\n" in raw else "\n"
    current = blocks_in(raw)

    if "--atualizar" in sys.argv:
        text = raw.replace("\r", "")
        for name, body in fresh.items():
            pattern = re.compile(r"(<!-- AUTO:%s -->\n).*?(\n?<!-- /AUTO:%s -->)" % (name, name), re.S)
            if not pattern.search(text):
                print("Bloco AUTO:%s não encontrado no painel." % name)
                return 1
            text = pattern.sub(lambda m: m.group(1) + body + "\n<!-- /AUTO:%s -->" % name, text)
        with io.open(PANEL, "w", encoding="utf-8", newline="") as f:
            f.write(text.replace("\n", newline))
        print("Blocos automáticos regravados em Documentation/PROJECT_STATUS.md")
        return 0

    print("== FATOS ==")
    print(fresh["fatos"])
    print("\n== DECISÕES ==")
    print(fresh["decisoes"])

    print("\n== GIT ==")
    print("Ramo: %s" % (git("rev-parse", "--abbrev-ref", "HEAD") or "?"))
    dirty = [l for l in (git("status", "--short") or "").split("\n") if l]
    print("Arquivos sem commit: %d" % len(dirty))
    for line in dirty[:15]:
        print("  " + line)
    ahead = git("rev-list", "--count", "origin/main..HEAD")
    print("Commits sem push: %s" % (ahead if ahead is not None else "não foi possível conferir"))
    panel_commit = git("log", "-1", "--format=%H", "--", "Documentation/PROJECT_STATUS.md")
    after = []
    if panel_commit:
        after = [l for l in (git("log", "--format=%h %s", panel_commit + "..HEAD") or "").split("\n") if l]
        print("Último commit do painel: %s" % git("log", "-1", "--format=%h (%ad) %s", "--date=short", panel_commit))
        print("Commits depois dele: %d" % len(after))
        for line in after[:10]:
            print("  " + line)
    else:
        print("O painel ainda não tem commit.")
    stamp = re.search(r"\*\*Última atualização:\*\*\s*([^\n\r]+)", raw)
    print("Última atualização escrita no painel: %s" % (stamp.group(1).strip() if stamp else "não encontrada"))

    print("\n== PAINEL x REAL ==")
    stale = [name for name, body in fresh.items() if current.get(name, "").strip() != body.strip()]
    for name in stale:
        print("DIVERGE: o bloco AUTO:%s do painel não bate com o repositório." % name)
        old = set(current.get(name, "").split("\n"))
        for line in body_diff(fresh[name], old):
            print("  agora: " + line)
    if after:
        print("ATENÇÃO: há %d commit(s) depois da última gravação do painel; confira as seções escritas à mão." % len(after))
    if dirty:
        print("ATENÇÃO: há trabalho sem commit; confira se o painel descreve esse trabalho em \"Continuidade\".")
    if not stale and not after and not dirty:
        print("Sem divergência: os blocos automáticos batem e não há commit nem alteração depois do painel.")
    elif not stale:
        print("Os blocos automáticos batem com o repositório.")
    return 1 if stale else 0


def body_diff(fresh_body, old_lines):
    return [line for line in fresh_body.split("\n") if line and line not in old_lines and not line.startswith("|---")]


if __name__ == "__main__":
    sys.exit(main())
