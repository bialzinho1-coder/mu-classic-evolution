# -*- coding: utf-8 -*-
"""Gera Documentation/Armas/ARMAS_BK_MAOS_E_NIVEIS.md: mãos e exigência de uso das armas do cavaleiro, como no original.
Lê a lista de armas de gerar_pedidos.py (a mesma dos pedidos de imagem) e os números do original de
original_armas_openmu.json (tirado de Research/OpenMU, VersionSeasonSix/Items/Weapons.cs: grupos 0 a 3)."""
import io, os, json, math
AQUI = os.path.dirname(os.path.abspath(__file__))
fonte = io.open(os.path.join(AQUI, "gerar_pedidos.py"), encoding="utf-8").read()
dados = {}
exec(fonte[fonte.index("ESPADAS = ["):fonte.index("MAOS = {")], dados)
FAM = [("Espadas", dados["ESPADAS"]), ("Machados", dados["MACHADOS"]), ("Maças e martelos", dados["MACAS"]),
       ("Lanças e armas de haste", dados["HASTES"]), ("Posteriores (Parte 5)", dados["EXTRAS"])]
todas = [(fam, w) for fam, lst in FAM for w in lst]
assert len(todas) == 51

# ---- o original (OpenMU) ----
OM = {r["name"].lower(): r for r in json.load(io.open(os.path.join(AQUI, "original_armas_openmu.json"), encoding="utf-8"))}
APELIDO = {"katana": "katache", "lightningsword": "lightingsword"}
FOR_BASE, AGI_BASE, PONTOS = 28, 20, 5      # cavaleiro: ClassBaseStats.cs do projeto (igual ao original)
def exige(base, drop):
    """Exigência real de uma arma +0 comum: 20 + base x nível de queda x 3 / 100 (OpenMU, BuiltInItemStatProfiles.cs)."""
    return 0 if base == 0 else 20 + base * drop * 3 // 100
O = {}
for fam, w in todas:
    chave = w[1].lower().replace(" ", "")
    r = OM[APELIDO.get(chave, chave)]
    assert r["drop"] == w[3], (w[0], r["drop"], w[3])
    assert (2 if r["w"] == 2 else 1) == w[5], (w[0], r["w"], w[5])
    assert "Knights" in r["cls"] or r["cls"] == "All", (w[0], r["cls"])
    fo, ag = exige(r["st"], r["drop"]), exige(r["ag"], r["drop"])
    pts = max(0, fo - FOR_BASE) + max(0, ag - AGI_BASE)
    cedo = max(1 + int(math.ceil(pts / float(PONTOS))), r["lvl"], 1)
    O[w[0]] = dict(fo=fo, ag=ag, nv=r["lvl"], cedo=cedo, dmin=r["dmin"], dmax=r["dmax"], cai=r["drops"] == "true", drop=r["drop"])

# ---- onde aparece no original (OpenMU: MerchantStores.cs e DefaultDropGenerator.cs) ----
LOJAS = json.load(io.open(os.path.join(AQUI, "original_lojas_openmu.json"), encoding="utf-8"))
LOJAS.setdefault("Mace", [["HanzoTheBlacksmith", 2]])   # o arquivo diz "Mace" no comentário, mas o número aponta para a Estrela da Manhã
NOME_LOJA = {"HanzoTheBlacksmith": "Hanzo (Lorencia)", "ZiennaStore": "Zienna (Devias)", "AlexStore": "Alex (Lorencia, versão posterior)",
             "RheaStore": "Rhea (Elbeland, versão posterior)", "BoloStore": "Bolo (Karutan, versão posterior)"}
SEM_QUEDA = {"M09": "máquina do Caos", "X01": "arma do Arcanjo, do Castelo de Sangue (de memória)", "X09": "origem não pesquisada"}
MAIOR_MONSTRO = 52     # Rainha do Gelo, em Devias: o monstro mais forte do nosso jogo hoje (MonsterCatalog.cs)
for fam, w in todas:
    chave = w[1].lower().replace(" ", "")
    r = OM[APELIDO.get(chave, chave)]
    lj = []
    for nome, mais in LOJAS.get(r["name"], []):
        t = NOME_LOJA[nome]
        if t not in lj:
            lj.append(t)
    O[w[0]]["loja"] = lj
    O[w[0]]["monstro"] = ("monstro de nível %d a %d" % (r["drop"], r["drop"] + 11)) if O[w[0]]["cai"] else ("não cai: " + SEM_QUEDA[w[0]])

# ---- imagens já feitas pelo Diretor ----
IMG = {}
def poe(cod, lote, n, duvida=False):
    IMG.setdefault(cod, []).append("L%d nº %d%s" % (lote, n, "?" if duvida else ""))
for n, c in enumerate(["E10", "M04?", "M07", "M05?", "X01?", "X06", "X05", "X08", "X02", "X03", "X09", "X04?", "H10", "M09", "H07", "H09", "M08?", "E18", "X01", "C02"], 1):
    poe(c.rstrip("?"), 2, n, c.endswith("?"))
for n, c in {1: "X03", 2: "E06", 3: "E16", 4: "M06", 5: "X07", 6: "E08", 7: "E15", 8: "E03", 9: "H08", 10: "E09", 11: "E12", 12: "E14", 13: "H09", 14: "C04", 15: "E17"}.items():
    poe(c, 3, n, True)
atual = {"E01": "1 Espada Curta (nível 1)", "E04": "901 (nível 20, FOR 24)", "E06": "902 (nível 120, FOR 187)", "E10": "903 (nível 220, FOR 422)", "E14": "904 (nível 380, FOR 912)",
         "H07": "25 (nível 50, FOR 150)", "H04": "26 (nível 150, FOR 300)", "H02": "27 (nível 300, FOR 620)", "M09": "45 (nível 70, FOR 110)"}
ordem = sorted(todas, key=lambda fw: (O[fw[1][0]]["cedo"], fw[1][3], fw[1][0]))

out = []
A = out.append
A("# Armas do cavaleiro: mãos e exigência de uso")
A("")
A("**Estado: MÃOS APROVADAS pelo Diretor em 2026-12-07 (\"Sim como o original\"). EXIGÊNCIA DE USO APROVADA no mesmo dia, como no original (\"Sim confirmado\", decisão #170).** Nada aqui está no jogo ainda: falta o código e faltam as decisões de onde cada arma aparece, de 42 ou 51 armas e do dano.")
A("")
A("## O que a pesquisa mostrou")
A("")
A("Você lembrou certo. No original:")
A("")
A("- **A arma exige pontos**, de Força e, em muitas, também de Agilidade. Não exige nível.")
A("- **Só três armas desta lista exigem nível**, e é o nível 380: a Quebra-Espadas, a Flamberga e a Lâmina de Osso. Elas exigem o nível e os pontos.")
A("- **A conta dos pontos** é: 20 + (número da arma × nível do monstro que a solta × 3 ÷ 100). O \"número da arma\" é o que as tabelas de item mostram (Espada Gigante: 140). A exigência de verdade sai da conta (Espada Gigante: 238 de Força).")
A("- **Arma melhorada exige mais:** cada +1 conta como 3 níveis de queda a mais; a excelente, 25 a mais; cada nível da opção de dano adicional, 4 de Força a mais.")
A("- **O que segura a arma forte no original não é o nível nem os pontos:** um cavaleiro que põe os pontos só no que a arma pede alcança %d das 51 até o nível 51, e todas as que não pedem nível até o 156. O que segura é onde ela cai: só monstros de nível alto soltam as armas fortes." % sum(1 for c in O if O[c]["cedo"] <= 51))
A("")
A("Fonte: `Research/OpenMU` (código aberto, licença MIT), arquivos `VersionSeasonSix/Items/Weapons.cs` (os números de cada arma), `Initialization/Items/BuiltInItemStatProfiles.cs` e `GameLogic/ItemExtensions.cs` (a conta). As 51 armas foram conferidas uma a uma contra essa tabela (nível de queda, mãos e classe). Procurei uma segunda fonte na internet para a conta e **não achei**; ela está confirmada só pelo OpenMU.")
A("")
A("**Correção:** na versão anterior deste arquivo a coluna \"Exige no original\" mostrava o número da tabela (por exemplo \"FOR 140\"), não a exigência de verdade. Agora mostra a exigência de verdade.")
A("")
A("## Como ler")
A("")
A("- **Mãos (aprovado):** como no original. Arma de duas mãos não deixa usar escudo.")
A('- **Golpe (aprovado em 2026-12-07, #172; ainda não está no código):** a habilidade que a arma dá a quem a equipa. A arma só dá o golpe se vier com a opção Skill (#107). Conferido arma por arma contra o OpenMU.')
A("- **Força / Agilidade:** os pontos que a arma +0 comum exige. Traço = não exige.")
A("- **Nível:** o nível que a arma exige. Traço = não exige nível.")
A("- **Mais cedo:** o nível em que um cavaleiro alcança a exigência se puser todos os pontos só nela (ele começa com %d de Força e %d de Agilidade e ganha %d pontos por nível, igual ao original). É o piso; na prática vem depois, porque o jogador também põe pontos em Vitalidade e Energia." % (FOR_BASE, AGI_BASE, PONTOS))
A("- **Dano no original:** só para comparar a força entre as armas. Os números de dano do nosso jogo são outra escala e ainda não foram decididos.")
A("- **Loja no original / Cai de:** onde a arma aparece no original. O monstro solta armas do nível dele até 11 níveis abaixo; a arma vem com +1 a cada 3 níveis que o monstro tem a mais. Traço na loja = nenhuma loja vende. **Aprovado para o nosso jogo em 2026-12-07 (#171), com cinco ajustes: nível de item próprio, +N na arma que cai (até +3), preço pela conta do original, as três lanças do Hanzo mantidas e valor próprio para a Máquina do Caos. Ainda não está no código.**")
A("- **Imagem:** `L2 nº 6` = lote 2, imagem 6 da folha numerada; `L3` = lote 3. `?` = encaixe sugerido por mim; troque à vontade.")
A("- **Hoje no jogo:** a arma do catálogo atual que corresponde, com o que ela exige hoje.")
A("")
tot1 = sum(1 for f, w in todas if w[5] == 1); tot2 = 51 - tot1
feitas = sum(1 for f, w in todas if w[0] in IMG)
so_for = sum(1 for f, w in todas if O[w[0]]["ag"] == 0)
A("## Resumo")
A("")
A("- 51 armas: **%d de uma mão, %d de duas mãos**." % (tot1, tot2))
A("- **%d exigem só Força; %d exigem Força e Agilidade.** 3 exigem também o nível 380." % (so_for, 51 - so_for))
A("- %d não caem de monstro no original (vêm de evento ou da máquina do Caos): %s." % (sum(1 for f, w in todas if not O[w[0]]["cai"]), ", ".join(w[12] for f, w in todas if not O[w[0]]["cai"])))
A("- Com imagem ou encaixe sugerido: **%d**. Sem imagem: **%d**." % (feitas, 51 - feitas))
A("")
def tr(v):
    return str(v) if v else "-"
for fam, lst in FAM:
    A("## " + fam)
    A("")
    A("| Código | Nome proposto | Original | Mãos | Golpe | Força | Agilidade | Nível | Mais cedo | Dano no original | Loja no original | Cai de | Imagem | Hoje no jogo |")
    A("|---|---|---|---|---|---|---|---|---|---|---|---|---|---|")
    for w in sorted(lst, key=lambda w: (w[3], w[0])):
        o = O[w[0]]
        A("| %s | %s | %s | %s | %s | %s | %s | %s | %d | %d-%d | %s | %s | %s | %s |" % (w[0], w[12], w[1], "**duas**" if w[5] == 2 else "uma", "sem golpe" if w[6] == "-" else w[6], tr(o["fo"]), tr(o["ag"]), ("**%d**" % o["nv"]) if o["nv"] else "-", o["cedo"], o["dmin"], o["dmax"], "; ".join(o["loja"]) or "-", o["monstro"], ", ".join(IMG.get(w[0], [])) or "falta", atual.get(w[0], "-")))
    A("")
A("## Todas, da que se alcança mais cedo à mais tarde")
A("")
A("| Mais cedo | Código | Nome proposto | Família | Mãos | Força | Agilidade | Nível |")
A("|---|---|---|---|---|---|---|---|")
for fam, w in ordem:
    o = O[w[0]]
    A("| %d | %s | %s | %s | %s | %s | %s | %s |" % (o["cedo"], w[0], w[12], fam.split(" ")[0], "duas" if w[5] == 2 else "uma", tr(o["fo"]), tr(o["ag"]), tr(o["nv"])))
A("")
na_loja = [w for f, w in todas if O[w[0]]["loja"]]
era = [w for w in na_loja if any("posterior" not in t for t in O[w[0]]["loja"])]
cai_hoje = [w for f, w in todas if O[w[0]]["cai"] and O[w[0]]["drop"] <= MAIOR_MONSTRO]
A("## Onde cada arma aparece no original")
A("")
A("- **Lojas:** %d das 51 são vendidas em loja. %d delas desde a primeira versão do jogo: o Hanzo, em Lorencia, vende %d (as mais fracas, até a Lâmina Larga) e a Zienna, em Devias, vende %d (até a Espada Gigante e a Espada Solar). As outras %d entraram em lojas de versões posteriores (as lanças do Alex e duas de cidades que o nosso jogo não tem)." % (len(na_loja), len(era), sum(1 for w in era if "Hanzo (Lorencia)" in O[w[0]]["loja"]), sum(1 for w in era if "Zienna (Devias)" in O[w[0]]["loja"]), len(na_loja) - len(era)))
A("- **Só de monstro, evento ou máquina:** as outras %d, entre elas todas as mais fortes." % (51 - len(na_loja)))
A("- **Monstros:** cada monstro solta armas do nível dele até 11 abaixo. Pela conta do especialista, 30 das 48 que caem têm hoje um monstro de campo que as solte (o mais forte é a Rainha do Gelo, nível %d, e não há monstro de campo do nível 37 ao 41); contando os eventos e as invasões, 43. As outras esperam os mapas que ainda não existem." % MAIOR_MONSTRO)
A("- **Correção:** eu tinha dito que, no original, a arma forte só vem de monstro forte. Não é bem assim: a loja de Devias vende até a Espada Gigante. O que segura a arma de loja é o preço em Zen e os pontos; só as do topo vêm apenas de monstro, evento ou máquina.")
A("")
A("## Dois desenhos para a mesma arma")
A("")
for c, v in sorted((c, v) for c, v in IMG.items() if len(v) > 1):
    A("- **%s**: %s." % (c, " e ".join(v)))
A("")
A("Em cada caso fica um só, ou o segundo vira outra arma (o que aumenta a contagem acima de 51).")
A("")
A('## Golpe de cada arma (como no original)')
A('')
GOLPES = ['Golpe Descendente', 'Estocada', 'Golpe Ascendente', 'Ciclone', 'Corte', '-']
A('| Golpe | Quantas | Armas |')
A('|---|---|---|')
for g in GOLPES:
    ws = [w for f, w in todas if w[6] == g]
    A('| %s | %d | %s |' % ('Sem golpe' if g == '-' else g, len(ws), ', '.join('%s (%s)' % (w[12], w[0]) for w in ws)))
assert sum(1 for f, w in todas if w[6] in GOLPES) == len(todas)
A('')
A('No original o golpe acompanha o tipo e o peso da arma: machados, maças e a Espada Solar dão o Golpe Descendente; as espadas leves dão Estocada ou Golpe Ascendente; as espadas e hastes mais fortes dão o Ciclone; as quatro mais pesadas (Espada Gigante, Espada de Cristal, Quebra-Trevas e o Machado do Dragão do Caos) dão o Corte. As doze sem golpe são as armas de começo e cinco hastes simples.')
A('')
A('**O que muda nas armas de hoje:** o Machado do Dragão do Caos passa do Golpe Descendente para o Corte. O Empalar continua no jogo, valendo com qualquer haste na mão, ao lado do golpe próprio da arma (#172). As três lanças de hoje dão o Empalar (#107); no original a Lança Leve dá o Ciclone, e a Lança e a Lança do Dragão não dão golpe nenhum, e o Empalar é um golpe à parte do cavaleiro, do nível 28 (OpenMU; de memória, no original ele pede lança e montaria, e isso não foi conferido). As outras cinco armas de hoje já estão com o golpe do original.')
A('')
A("## O que falta desenhar")
A("")
A(", ".join("%s (%s)" % (w[0], w[12]) for f, w in todas if w[0] not in IMG) + ".")
A("")
A("Do lote 1 ainda dá para refazer em tamanho grande, com `prompts/refazer_lote1.txt`: a nº 1 (serve de E01, Espada Curta), a nº 5 (E05, espada curva) e a nº 7 (E07, cutelo).")
A("")
A("## O que muda no jogo se for assim")
A("")
A("1. **As nove armas de hoje mudam de exigência.** Hoje cada uma exige um nível e uma Força da curva das decisões #41 e #52. Como no original: 901 (Espada do Assassino) passa de nível 20 e FOR 24 para FOR %d e AGI %d, sem nível; 902 (Gládio) de nível 120 e FOR 187 para FOR %d; 903 (Lâmina Larga) de nível 220 e FOR 422 para FOR %d e AGI %d; 904 (Espada Gigante) de nível 380 e FOR 912 para FOR %d; Lança do Dragão de nível 300 e FOR 620 para FOR %d e AGI %d; Machado do Dragão do Caos de nível 70 e FOR 110 para FOR %d e AGI %d." % (O["E04"]["fo"], O["E04"]["ag"], O["E06"]["fo"], O["E10"]["fo"], O["E10"]["ag"], O["E14"]["fo"], O["H02"]["fo"], O["H02"]["ag"], O["M09"]["fo"], O["M09"]["ag"]))
A("2. **O jogo hoje só sabe exigir um atributo por item.** Para Força e Agilidade juntas é preciso mudar o catálogo, a regra de equipar, a mensagem de rede e a tela do item (servidor e cliente).")
A("3. **Onde cada arma aparece e quanto custa passam a ser o que segura a progressão** (#171, aprovada em 2026-12-07; ainda não está no código). Hoje o jogo usa o nível exigido para escolher o que o monstro solta e para calcular o preço; sem nível exigido, qualquer monstro soltaria qualquer arma do cavaleiro e todas custariam 203 Zen. Por isso cada arma precisa ter o seu nível de item, como no original.")
A("4. **Só o cavaleiro muda.** As outras sete classes clássicas continuam nos quatro degraus da #52 até decisão própria.")
A("5. **Dano:** não está decidido aqui. A coluna \"Dano no original\" é só referência.")
A("")
A("**Não conferido:** a conta contra o jogo original rodando (só contra o código do OpenMU); as animações do herói são de uma mão, sem pegada de duas mãos nem pose de lança.")
io.open(os.path.join(AQUI, "ARMAS_BK_MAOS_E_NIVEIS.md"), "w", encoding="utf-8", newline="\n").write("\n".join(out) + "\n")
print("ok", tot1, tot2, so_for, [(c, O[c]) for c in ("E01", "E14", "M09", "X04", "X05", "X06")])
