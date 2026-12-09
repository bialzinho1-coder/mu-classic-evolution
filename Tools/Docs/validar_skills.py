# -*- coding: utf-8 -*-
"""Confere a biblioteca de skills de conhecimento (.claude/skills) contra o MODELO_DE_SKILL.md.

Uso:  python Tools/Docs/validar_skills.py [--detalhe]

O que confere em cada skill de conhecimento (as que têm `user-invocable: false`):
  1. cabeçalho: `name` igual ao nome da pasta, `description` presente e curta, sem `context: fork`
     nem `disable-model-invocation`;
  2. as 13 seções do modelo, na ordem;
  3. SKILL.md com até 200 linhas;
  4. arquivos de apoio: fundamentos, pelo menos um exemplo e a lista de validação existem;
     todo link relativo de markdown aponta para arquivo que existe; todo arquivo da pasta é citado no SKILL.md;
  5. citações `arquivo.ext:linha`: o arquivo existe no repositório (pelo nome) e tem aquela linha;
  6. decisões `#N` citadas existem no índice de decisões;
  7. skills citadas entre crases existem em .claude/skills.
Também confere as skills de procedimento só no item 1 (nome e descrição).
Sai com código 1 se houver erro. Avisos não reprovam.
"""
import io
import os
import re
import sys

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SKILLS = os.path.join(RAIZ, ".claude", "skills")
SECOES = [
    "Identificação", "Finalidade", "Use quando", "Estado no projeto", "Fundamentos", "Procedimento",
    "Como analisar", "Boas práticas e erros comuns", "Riscos", "Qualidade, aceitação e métricas",
    "Arquivos de apoio", "Fontes", "Histórico",
]
EXT = r"(?:cs|md|gd|py|json|tscn|gdshader|csproj|slnx|bat|cfg)"
CITACAO = re.compile(r"([A-Za-z0-9_./\\-]+\." + EXT + r"):(\d+)")
LINK = re.compile(r"\]\(([^)#\s]+)(?:#[^)]*)?\)")
DECISAO = re.compile(r"(?<![\w&/])#(\d{1,3})\b")
CRASE = re.compile(r"`([a-z][a-z0-9]+(?:-[a-z0-9]+)+)`")
PASTAS_FORA = {".git", ".godot", "bin", "obj", "node_modules", "Research", "__pycache__"}


def ler(p):
    return io.open(p, encoding="utf-8").read()


def indice_de_arquivos():
    """nome do arquivo -> lista de caminhos (para achar `Arquivo.cs:12` citado sem pasta)."""
    mapa = {}
    for base, pastas, arquivos in os.walk(RAIZ):
        pastas[:] = [d for d in pastas if d not in PASTAS_FORA]
        for a in arquivos:
            mapa.setdefault(a, []).append(os.path.join(base, a))
    return mapa


def linhas_de(p, cache={}):
    if p not in cache:
        try:
            cache[p] = ler(p).count("\n") + 1
        except (UnicodeDecodeError, OSError):
            cache[p] = 10 ** 9
    return cache[p]


def cabecalho(texto):
    m = re.match(r"---\r?\n(.*?)\r?\n---\r?\n", texto, re.S)
    if not m:
        return None
    campos = {}
    for linha in m.group(1).splitlines():
        if ":" in linha and not linha.startswith(" "):
            k, v = linha.split(":", 1)
            campos[k.strip()] = v.strip()
    return campos


def decisoes_existentes():
    p = os.path.join(RAIZ, "Documentation", "Decisions", "INDEX.md")
    return {int(n) for n in re.findall(r"^\|\s*(\d+)\s*\|", ler(p), re.M)}


def main():
    detalhe = "--detalhe" in sys.argv
    arquivos = indice_de_arquivos()
    decisoes = decisoes_existentes()
    nomes = sorted(d for d in os.listdir(SKILLS) if os.path.isfile(os.path.join(SKILLS, d, "SKILL.md")))
    erros, avisos, linhas_tabela = [], [], []
    tot_cit = tot_cit_ok = 0

    for nome in nomes:
        pasta = os.path.join(SKILLS, nome)
        texto = ler(os.path.join(pasta, "SKILL.md"))
        campos = cabecalho(texto)
        e = lambda m: erros.append(f"{nome}: {m}")
        a = lambda m: avisos.append(f"{nome}: {m}")
        if campos is None:
            e("sem cabeçalho")
            continue
        if campos.get("name") != nome:
            e(f"name '{campos.get('name')}' diferente da pasta")
        desc = campos.get("description", "")
        if not desc:
            e("sem description")
        if len(desc) + len(campos.get("when_to_use", "")) > 1536:
            e("description + when_to_use passam de 1536 caracteres (cortado na listagem)")
        conhecimento = campos.get("user-invocable") == "false"
        if not conhecimento:
            linhas_tabela.append((nome, "procedimento", texto.count("\n") + 1, len(desc), 0, 0, 0))
            continue

        if len(desc) > 450:
            a(f"description com {len(desc)} caracteres (o modelo pede cerca de 400)")
        for proibido in ("context", "disable-model-invocation"):
            if proibido in campos:
                e(f"cabeçalho com '{proibido}'")
        n_linhas = texto.count("\n") + 1
        if n_linhas > 200:
            e(f"SKILL.md com {n_linhas} linhas (limite 200)")

        titulos = re.findall(r"^## (.+?)\s*$", texto, re.M)
        pos = -1
        for s in SECOES:
            achou = next((i for i, t in enumerate(titulos) if t.startswith(s)), None)
            if achou is None:
                e(f"falta a seção '{s}'")
            elif achou < pos:
                e(f"seção '{s}' fora de ordem")
            else:
                pos = achou

        # arquivos de apoio
        apoio = []
        for base, _, arqs in os.walk(pasta):
            for arq in arqs:
                rel = os.path.relpath(os.path.join(base, arq), pasta).replace("\\", "/")
                if rel != "SKILL.md":
                    apoio.append(rel)
        if "references/fundamentos.md" not in apoio:
            e("falta references/fundamentos.md")
        if not any(x.startswith("examples/") for x in apoio):
            e("falta um exemplo em examples/")
        if not any(x.startswith("checklists/") for x in apoio):
            e("falta a lista em checklists/")
        for rel in apoio:
            if rel not in texto:
                e(f"arquivo de apoio não citado no SKILL.md: {rel}")

        # links e citações, em todos os .md da skill
        cit = cit_ok = 0
        for rel in ["SKILL.md"] + [x for x in apoio if x.endswith(".md")]:
            caminho = os.path.join(pasta, rel)
            t = ler(caminho)
            for alvo in LINK.findall(t):
                if re.match(r"[a-z]+://|mailto:", alvo):
                    continue
                destino = os.path.normpath(os.path.join(os.path.dirname(caminho), alvo))
                if not os.path.exists(destino):
                    e(f"{rel}: link quebrado -> {alvo}")
            for arq, linha in CITACAO.findall(t):
                cit += 1
                base = os.path.basename(arq.replace("\\", "/"))
                candidatos = arquivos.get(base, [])
                if "/" in arq or "\\" in arq:
                    sufixo = arq.replace("\\", "/").lstrip("./")
                    partes = [p for p in sufixo.split("/") if p not in ("P", "H", "Persistence", "Host")]
                    filtrados = [c for c in candidatos if c.replace("\\", "/").endswith("/".join(partes[-2:]))]
                    candidatos = filtrados or candidatos
                if not candidatos:
                    e(f"{rel}: arquivo citado não existe -> {arq}:{linha}")
                elif all(int(linha) > linhas_de(c) for c in candidatos):
                    e(f"{rel}: linha além do fim do arquivo -> {arq}:{linha}")
                else:
                    cit_ok += 1
            for n in DECISAO.findall(t):
                if int(n) not in decisoes and int(n) > 0:
                    a(f"{rel}: decisão #{n} não está no índice")
            for s in CRASE.findall(t):
                if s in nomes:
                    continue
                # só reclama de nomes que parecem skill desta biblioteca
                if s.endswith(("-design", "-pvp", "-balancing", "-siege", "-warfare", "-events", "-matchmaking",
                               "-progression", "-economy", "-monetization", "-retention", "-juice", "-benchmarking",
                               "-performance", "-anticheat", "-persistence", "-scheduling", "-analytics",
                               "-playtesting", "-operations", "-independence")):
                    e(f"{rel}: cita skill que não existe -> {s}")
        tot_cit += cit
        tot_cit_ok += cit_ok
        total = sum(ler(os.path.join(pasta, x)).count("\n") + 1 for x in apoio if x.endswith(".md")) + n_linhas
        linhas_tabela.append((nome, "conhecimento", n_linhas, len(desc), len(apoio), total, cit))

    print(f"{'skill':34} {'tipo':13} {'SKILL.md':>8} {'descr.':>6} {'apoio':>5} {'linhas':>6} {'citações':>8}")
    for l in linhas_tabela:
        print(f"{l[0]:34} {l[1]:13} {l[2]:>8} {l[3]:>6} {l[4]:>5} {l[5]:>6} {l[6]:>8}")
    conhec = [l for l in linhas_tabela if l[1] == "conhecimento"]
    print(f"\n{len(linhas_tabela)} skills ({len(conhec)} de conhecimento, {len(linhas_tabela) - len(conhec)} de procedimento); "
          f"descrições somam {sum(l[3] for l in linhas_tabela)} caracteres; "
          f"citações arquivo:linha {tot_cit_ok} de {tot_cit} apontam para arquivo e linha que existem.")
    print(f"ERROS: {len(erros)}   AVISOS: {len(avisos)}")
    for m in erros:
        print("  ERRO  " + m)
    if detalhe or len(avisos) <= 25:
        for m in avisos:
            print("  aviso " + m)
    sys.exit(1 if erros else 0)


if __name__ == "__main__":
    main()
