# -*- coding: utf-8 -*-
"""Gera Documentation/Decisions/INDEX.md: uma linha por decisão, tirada de DECISIONS.md."""
import glob, io, os, re, sys

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Documentation")) + "/"
with io.open(ROOT + "DECISIONS.md", "r", encoding="utf-8", newline="") as f:
    lines = f.read().split("\n")

STATUS_MARKS = "✅⛔🟡⬜"
DEFAULT_STATUS = "✅ Aprovado"  # linhas sem coluna de status foram aprovadas e commitadas
records = {}  # numero -> arquivo do registro DEC (decisoes estrategicas, a partir da #136)
for path in glob.glob(ROOT + "Decisions/DEC-*.md"):
    found = re.match(r"DEC-(\d+)_", os.path.basename(path))
    if found:
        records[int(found.group(1))] = os.path.basename(path)
rows = []
for number, line in enumerate(lines, start=1):
    m = re.match(r"^\| (\d+) \| (.*)$", line.rstrip("\r"))
    if not m:
        continue
    n, rest = int(m.group(1)), m.group(2)
    cells = rest.rstrip().rstrip("|").split(" | ")
    has_status = len(cells) > 1 and cells[-1].strip()[:1] in STATUS_MARKS
    status = cells[-1].strip() if has_status else DEFAULT_STATUS
    body = " | ".join(cells[:-1]) if has_status else rest.rstrip().rstrip("|").rstrip()
    if len(cells) >= 3 and cells[-1].strip().startswith("[DEC-"):
        body = cells[0]  # tabela de propostas: | n | proposta | estado | registro |
    bold = re.match(r"^(~~.*?~~\s*)?\*\*(.+?)\*\*", body)
    if bold and not bold.group(1):
        title = bold.group(2)
    else:
        title = re.sub(r"\*\*|~~|`", "", body)
    title = re.sub(r"\s*\((pedido|escolha|relato|a pedido)[^)]*\)\s*", " ", title)
    title = re.sub(r"\s+", " ", title).strip().rstrip(":.")
    if len(title) > 150:
        title = title[:147].rsplit(" ", 1)[0] + "…"
    if len(status) > 40:
        status = status[:37] + "…"
    rows.append((n, title.replace("|", "/"), status, number))

out = [
    "# Índice das decisões",
    "",
    "> Uma linha por decisão de [`../DECISIONS.md`](../DECISIONS.md), que continua sendo o registro oficial e completo.",
    "> Este índice existe pra **achar** a decisão sem ler o arquivo inteiro (ele passa de 280 KB). Pra ler uma decisão,",
    "> busque pela linha que começa com `| N |` em `DECISIONS.md` — a coluna \"Linha\" dá a posição na data em que o índice foi gerado.",
    ">",
    "> A coluna \"Registro\" liga ao arquivo `DEC` das decisões estratégicas (a partir da #136, ver [`../Workflows/GOVERNANCA.md`](../Workflows/GOVERNANCA.md)).",
    ">",
    "> Gerado por `Tools/Docs/gerar_indice_decisoes.py`. Não edite à mão: rode o script depois de registrar uma decisão.",
    "",
    "| # | Tema | Status | Linha | Registro |",
    "|---|---|---|---|---|",
]
for n, title, status, number in rows:
    record = "[`%s`](%s)" % (records[n], records[n]) if n in records else ""
    if n in records:  # decisao estrategica: o estado oficial e o do registro DEC
        with io.open(ROOT + "Decisions/" + records[n], "r", encoding="utf-8") as f:
            state = re.search(r"^\| \*\*Status\*\* \| ([^|]+?) \|", f.read(), re.M)
        if state:
            status = state.group(1).strip()
    out.append("| %d | %s | %s | %d | %s |" % (n, title, status, number, record))
out.append("")

target = ROOT + "Decisions/INDEX.md"
if "--print" in sys.argv:
    sys.stdout.reconfigure(encoding="utf-8")
    print("\n".join(out))
else:
    os.makedirs(os.path.dirname(target), exist_ok=True)
    with io.open(target, "w", encoding="utf-8", newline="") as f:
        f.write("\r\n".join(out))
    print("%d decisoes -> %s" % (len(rows), target))
