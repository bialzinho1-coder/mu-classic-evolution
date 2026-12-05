# -*- coding: utf-8 -*-
"""Gera Documentation/Decisions/INDEX.md: uma linha por decisão, tirada de DECISIONS.md."""
import io, os, re, sys

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Documentation")) + "/"
with io.open(ROOT + "DECISIONS.md", "r", encoding="utf-8", newline="") as f:
    lines = f.read().split("\n")

STATUS_MARKS = "✅⛔🟡⬜"
DEFAULT_STATUS = "✅ Aprovado"  # linhas sem coluna de status foram aprovadas e commitadas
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
    "> Gerado por `Tools/Docs/gerar_indice_decisoes.py`. Não edite à mão: rode o script depois de registrar uma decisão.",
    "",
    "| # | Tema | Status | Linha |",
    "|---|---|---|---|",
]
for n, title, status, number in rows:
    out.append("| %d | %s | %s | %d |" % (n, title, status, number))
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
