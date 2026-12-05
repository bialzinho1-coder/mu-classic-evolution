# Lorencia: pesquisa de referência visual e técnica (Fase A)

Data da pesquisa e dos acessos: 2026-12-05. Autor: MU Online Game Designer. Estado: **proposta de pesquisa, nada aprovado**. Faz parte da [DEC-139](../Decisions/DEC-139_reconstrucao_3d_de_lorencia.md). O Game Director conferiu na própria grade a geometria da seção 3.0 e as pegadas A1 a A6 e B1; as plantas estão em [`LORENCIA_MAP_LAYOUT.md`](LORENCIA_MAP_LAYOUT.md).

> **Atenção aos nomes dos lados.** Este documento chama de "norte" o lado de y baixo em alguns trechos. As plantas e os outros documentos de Lorencia usam a convenção do guia oficial: **sul = y baixo, norte = y alto**. Na dúvida, valem as coordenadas.
Este documento não cria regra de jogo e não muda nenhuma decisão. Serve de base para o Diretor do Projeto decidir a reconstrução do cenário.

## 0. Leia primeiro (resumo honesto)

1. **Nenhuma fonte textual descreve a aparência de Lorencia** (formas, cores, materiais, telhados). As três páginas indicadas pelo Diretor, a página oficial da Webzen e as wikis achadas só dão lista de NPCs, coordenadas e lore de uma linha. A aparência só viria de capturas de tela, e **o projeto não pode copiar nem baixar imagens**. Por isso as descrições visuais deste documento são **Hipótese** ou **Interpretação**, e dizem isso.
2. **A parte sólida é a geometria.** O OpenMU traz o mapa de atributos de Lorencia (grade de 256 × 256 tiles com "zona segura" e "bloqueado"). Lido em modo leitura, ele mostra a forma real da cidade: um **núcleo murado pequeno (cerca de 41 × 42 tiles de interior), com quatro portões estreitos que dão em corredores longos**, e não uma cidade de 78 × 59 tiles com 14 casas soltas, como no cenário provisório. Essa leitura é **Confirmada** (S2), mas diz só onde há obstáculo, não o que ele é.
3. **O layout muda a partir do Season 6 Ep.3.** As páginas que usam o cliente "Season 21" mostram NPCs em outros lugares (Hanzo em 121,127 em vez de 116,141). **Não se deve usar o render de Season 21 como referência de layout clássico.**
4. **A fonte da grade é derivada de arquivo de terreno** que o OpenMU embute em seu repositório (licença MIT). A decisão #118 já usou o OpenMU, mas só o código de dados (posições e área de nascimento); a grade de terreno é lida pela primeira vez aqui (nota do Game Director, depois de conferir o texto da #118). Peço ao Diretor que confirme que ler esses arquivos (não os do cliente da Webzen diretamente) é aceito. Se não for, os itens marcados com "(S2)" caem para **Hipótese**.
5. Nenhuma página consultada trouxe instrução dirigida a mim.

Convenção de eixos: tile (x, y) do jogo. Pela página oficial da Webzen, o portão "sul" é o de **y baixo** (Amy em 127,86), o "oeste" é o de x baixo (Alex em 62,130) e o "leste" o de x alto (Harold em 183,137). O Blender do projeto usa a mesma convenção (S = y 89).
Marcas: **Confirmado** (fonte citada), **Interpretação** (leitura nossa de dado confirmado), **Hipótese** (sem fonte, ou fonte única e fraca; o motivo vem junto).

## 1. Fontes

| ID | URL / arquivo | Tipo | Versão | O que confirma | Confiabilidade |
|---|---|---|---|---|---|
| S1 | `Research/OpenMU/src/Persistence/Initialization/Version075/Maps/Lorencia.cs`, `Version095d/Maps/Lorencia.cs`, `VersionSeasonSix/Maps/Lorencia.cs`, `*/Gates.cs`, `Updates/NpcSpawnsUpdatePlugIn075.cs` e `...095d.cs` | Código de dados (MIT) | 0.75, 0.95d, Season 6 | Posições e direção dos NPCs, guardas, portões e níveis de entrada, diferenças entre versões | Alta para posições; não diz nada de aparência |
| S2 | `Research/OpenMU/src/Persistence/Initialization/Resources/Terrain1.att` (Season 6) e `075_Terrain1.att` (0.75) | Grade de atributos do terreno, embutida no OpenMU (MIT) | 0.75 e Season 6 | Onde o chão é bloqueado e onde é zona segura; forma da cidade, corredores, massas de obstáculo | Alta para geometria; **não diz o que cada obstáculo é**. Ver aviso do item 4 da seção 0 |
| S3 | https://globalmuonline.com/guides/lorencia/ | Guia de servidor privado | Declara "render do mapa de Season 21 do Global MU"; "atualizado em 7 set 2026" | Lista de NPCs com coordenadas de Season 21, cinco saídas, "muralhas", "praça" | Média. Sem descrição visual; texto diz que os mercadores ficam "em duas fileiras na praça" |
| S4 | https://muonline.win/pt/guias/mapas/lorencia/ | Guia com dados "de servidor ao vivo" (29 nov 2026) | Season 6 Episode 3 | 20 de 29 NPCs com coordenadas; nível de entrada 10; monstros nível 2 a 19 | Média. Só mapa interativo, sem texto visual |
| S5 | https://idle.mu/guia/mapas/lorencia | Guia | Season 6 Episode 3 (rodapé), atualizado 18/11/2026 | 15 NPCs com coordenadas e tipos de guarda; entradas por mapa | Média. Mistura NPCs de épocas diferentes (ver seção 2) |
| S6 | https://muonline.eu/index.php?%2Ftopic%2F118-lorencia%2F= | Guia de fórum | Declara "render 3D do cliente Season 21", dados "MuEurope" | Texto "uma planície de grama ampla envolvendo uma cidade murada"; legenda de imagem "praça da cidade de Lorencia: a Chaos Machine, as lojas e a **fonte**" | Média. **Única fonte textual da fonte da praça, e é de Season 21** |
| S7 | https://wiki.infinitymu.net/index.php?title=Lorencia | Wiki de servidor privado | Versão não identificada (editada em 18 mar 2026) | "Training Ring" circular "dentro das muralhas"; Lorencia Bar como ponto de encontro; "Fountain" como ponto de lojas pessoais; Giant "guarda o caminho nevado para Devias" | Baixa a média. Algumas coordenadas conflitam com o OpenMU (Hanzo 116,142; Alex 131,139) |
| S8 | https://muonline.webzen.com/en/gameinfo/guide/detail/56 | Guia oficial da Webzen | Versão não mostrada | Hanzo (116,141), Lumen (123,135) "no centro da cidade", Pasi (118,113), Amy (127,86) fora do portão sul, Harold (182,136) fora do leste, Alex (62,130) fora do oeste | Alta para NPCs. Sem aparência |
| S9 | https://guide.fortmu.com/lorencia-map-muonline/ | Guia de servidor privado | Season 6 Episode 3 | Só lore ("chuva forte, árvores altas e grama farta"); avisa "algumas informações podem estar incorretas" | Baixa |
| S10 | https://mu-online.lv/guides/map/fim2 e https://muonlinefanz.com/tools/maps/data/mapdb/Lorencia.php | Guias de servidor privado e banco de mapas | Versão não identificada | Lore de uma linha (planície no centro do continente, chuva forte); posição de NPCs de época posterior (Loren Market, 2009) | Baixa |
| S11 | `https://wiki.lotusmu.org/maps/lorencia/` | Wiki de servidor privado | Versão não identificada | **Só pelo resumo da busca** (a página redireciona e a cópia não abriu): "cidade fortificada com pontes levadiças, canhões nas muralhas e rios em volta" | **Muito baixa.** Texto genérico de servidor privado, não conferido. Não usar como base |
| S12 | StrategyWiki `Mu_Online/Maps` e GameSpot `mu-online/cheats` | Wiki e guia antigos | Época do MU de 2004-2005 | **Só pelo resumo da busca** (as páginas deram 403): "Noria fica no canto leste, o Dungeon um pouco mais ao norte"; "centro da cidade 135,127; depósito 147,143" | Baixa a média. Coerentes com o OpenMU |

Não abriram ou não serviram: Fandom `muonline.fandom.com/wiki/Lorencia` (HTTP 402), `mu-online.wiki/wiki/Lorencia/tr` (404), `morning-kiss.com/maps/lorencia/` (404).
Buscas de vídeo e de capturas de gameplay do 0.97d não devolveram nenhum resultado utilizável. **Não consegui nenhuma descrição de vídeo.**

## 2. Versões

**Estável em todas as versões** (Confirmado, S1 e S2): a posição de Hanzo (116,141), Lumen (123,135), Pasi (118,113), dos dois Guardiões do Baú (146,110) e (147,145), dos cinco guardas (131,88), (173,125), (94,125), (94,130), (131,148), de Martin (6,145) e de Harold (183,137), e o nascimento em 133–151 × 118–135. A grade do terreno de 0.75 e a de Season 6 diferem em **12 tiles fora das bordas do mapa** (7 deles em x 111-117, y 90, ao norte da cidade; nenhum muda a forma da cidade ou dos corredores) e em tiles das faixas de borda (S2). **A geometria da cidade é a mesma.**

| Versão | O que muda em Lorencia | Fonte | Marca |
|---|---|---|---|
| 0.75 | Guarda com besta (NPC 247) em (114,125), dentro do portão oeste. Terreno com prefixo `075_`. | S1 (comentário do `NpcSpawnsUpdatePlugIn075`), S5 | **Confirmado** |
| 0.95d | Igual ao 0.75 mais o Arqueiro Dourado (NPC 236, spawn 15) na cidade, perto de (175,120). O inicializador de Lorencia do 0.95d herda o do 0.75, logo usa o terreno `075_`. | S1; posição: S5 e S7 | **Confirmado** (presença e herança); posição **Hipótese** (só guia de Season 6) |
| 97d / 99i | **O OpenMU não tem pasta para 0.97d nem 0.99i.** | S1 | **Não encontrado**. Hipótese: Lorencia é igual à do 0.95d, porque 0.75 e Season 6 têm cidade praticamente idêntica (S2) |
| Season 6 | Sem o guarda com besta e sem o Arqueiro Dourado (foi para Devias). Entram Marlon (136,88), Alex (62,130), Treinador (122,110), 4 Soldados Fantasma (96,129), (170,129), (132,90), (132,165), Mestre das Cartas do Caos (132,161), Steward da Gens (144,127), Zyro (131,139), Julia (139,138), NPC 371 (130,126). Terreno sem prefixo. Entra o portão do Vale de Loren (235–239,13) com entrada em (239–240,14–15), nível 10. | S1 (`VersionSeasonSix/Maps/Lorencia.cs`, `Gates.cs`) | **Confirmado**. S5 ainda lista guarda com besta e Arqueiro Dourado: **conflito entre fontes**, o código do OpenMU prevalece |
| Season 21 e recentes | NPCs em outros lugares: Hanzo (121,127), Lumen (123,143), Pasi (121,123), Silvia, Rhea, Bolo, Jin e outros em duas fileiras nas colunas x=121 e x=130 ("rua das lojas"); Elpis, Sir Lesnar, Adniel e o Porteiro Titus ao longo de x=113; Baú/depósito em (127,145); Duende da Folhagem (141,140); Chaos Goblin (125,144). Cinco saídas: Dungeon, Devias, Noria, Vale de Loren e **Deep Dungeon 1 (176–177,29–30)**, esta última só nessa época. | S3, S6 | **Confirmado** (como dado dessas páginas). Que o cenário tenha sido refeito é **Hipótese** forte: os NPCs mudaram de lugar, mas não vi o terreno de Season 21 |

**Regra para o projeto:** layout, NPCs e saídas clássicos vêm de S1 e S2. S3 e S6 só servem para identificar o que foi **acrescentado** depois.

## 3. Elementos

Legenda de coluna "Posição": tiles do jogo (x, y), inclusive em faixas (x a-b, y a-c).

### 3.0 Geometria da cidade (base de todos os grupos)

Leitura da grade S2 (Season 6 e 0.75, iguais na cidade). Chamo de **bloqueado** o que o arquivo marca como sem chão, e de **zona segura** o que ele marca como segura.

| Fato | Valor | Marca |
|---|---|---|
| Interior caminhável da cidade | x 113 a 154, y 107 a 148 (cerca de 41 × 42 tiles, 40 × 40 m) | **Confirmado** (S2) |
| Anel de obstáculo ao redor do interior, também zona segura | 2 a 3 tiles de espessura: oeste x 111-112, leste x 154-156, norte y 105-107, sul y 146-150 | **Confirmado** (S2). O que o anel é (muralha, casas coladas) é **Interpretação**: S6 e S3 dizem "cidade murada" e "ao longo da muralha de x=113", o que casa com o anel |
| Massa de obstáculo **fora** do anel, não segura | norte y 90-104 e sul y 150-165 por cerca de x 106-172; oeste x 100-110; leste x 157-172. Largura 12 a 16 tiles | **Confirmado** (S2). **O que é (rio, mata fechada, rochedo, mais muralha) não se sabe.** S11 fala de "rios em volta" (muito fraca) |
| Quatro entradas | Norte (y baixo, "sul" da Webzen): x 132-135, y 89-106, 4 tiles de largura. Sul (y alto): x 131-136, y 148-166, 6 de largura. Oeste: y 125-130, x 96-112. Leste: y 125-130, x 154-172. Todas em zona segura e com obstáculo dos dois lados | **Confirmado** (S2) |
| Os cinco guardas ficam | no começo de cada corredor: (131,88) norte, (131,148) sul, (94,125) e (94,130) oeste, (173,125) leste | **Confirmado** (S1) |
| Zona segura, extensão real | x 96-172, y 89-166 (2.493 tiles ligados) mais uma **mancha isolada de 66 tiles em x 75-81, y 146-157** | **Confirmado** (S2). O projeto registra 95-172 × 89-147 (#118): **o corredor sul real é seguro até y 166** |
| Mancha segura isolada (75-81, 146-157) | cerca de 7 × 12 tiles, cercada de bloqueio | **Confirmado** que existe (S2). **O que é, não sei** (ruína, santuário, ponto de vendedor?) |

### A) Arquitetura

Nenhuma fonte descreve fachada, telhado, porta ou janela. O que vem da grade são **pegadas de colisão** (S2). Cada pegada é um conjunto de tiles bloqueados dentro do interior.

| ID | Elemento | Descrição visual | Posição | Versão | Fonte | Marca |
|---|---|---|---|---|---|---|
| A1 | Edifício noroeste (loja da Pasi) | Massa de obstáculo de 62 tiles. Pasi fica no lado leste da massa, de frente para a praça. Forma e telhado não conhecidos. | x 113-121, y 107-115; Pasi (118,113) | 0.75 a S6 | S1, S2 | Posição e pegada **Confirmado**. Que seja a loja dela **Interpretação**. Aparência **Hipótese** (sem fonte) |
| A2 | Edifício sudoeste (ferraria do Hanzo) | Massa de 73 tiles. Hanzo em (116,141) fica no lado norte. | x 113-124, y 139-148 | 0.75 a S6 | S1, S2 | Idem A1 |
| A3 | Bar da Lumen | Massa central-oeste de 101 tiles (11 de largura por 23 de comprimento). **A tile de Lumen (123,135) é bloqueada**: ela está atrás de um balcão ou dentro do prédio. Lorencia Bar é "o ponto de encontro central" (S7); S8 diz "no centro da cidade". | x 120-130, y 117-139; Lumen (123,135) | 0.75 a S6 | S1, S2, S7, S8 | Pegada e Lumen **Confirmado**. "É o bar" **Interpretação** (fonte única S7, fraca). Aparência **Hipótese** |
| A4 | Complexo nordeste (pátio do baú 1) | Massa de 107 tiles que contém um **pátio caminhável de cerca de 9 × 9 tiles**, onde fica o Guardião do Baú. | x 136-154, y 107-125; pátio x 145-153, y 108-116; baú (146,110) | 0.75 a S6 | S1, S2 | Posição **Confirmado**. Pátio e que seja prédio **Interpretação** |
| A5 | Complexo sudeste (pátio do baú 2) | Massa de 123 tiles, com pátio estreito. Guardião em (147,145). S12 cita o "depósito" em (147,143). | x 138-154, y 130-148; baú (147,145) | 0.75 a S6 | S1, S2, S12 | Idem A4 |
| A6 | Peças pequenas em volta da rua leste-oeste | Dois blocos de 6 × 2 tiles flanqueando a rua leste (x 145-150, y 124-125 e y 130-131); um bloco de 4 × 6 junto ao centro-oeste (x 126-129, y 125-130); dois de 2 × 3 (x 135-136, y 121-123 e y 132-134). | posições acima | 0.75 a S6 | S2 | Posição **Confirmado**. Que sejam bancas, pilares, estátuas, bancos ou postes: **Hipótese** (só o tamanho sugere) |
| A7 | Casas "genéricas" soltas pela cidade | **Não existem na grade.** Não há outras massas de obstáculo no interior além das acima. | n/a | n/a | S2 | **Confirmado** que o interior não tem outras pegadas. Casas sem colisão (só decoração) não podem ser descartadas: **Hipótese** |
| A8 | Estilo geral das fachadas (paredes claras e telhado marrom-avermelhado, madeira aparente) | Lembrança do analista de capturas de Lorencia. | n/a | n/a | nenhuma | **Hipótese** (memória, sem fonte citável). **Não usar como base sem captura do Diretor** |

### B) Praça central

| ID | Elemento | Descrição visual | Posição | Versão | Fonte | Marca |
|---|---|---|---|---|---|---|
| B1 | Objeto central | Bloco sólido de 4 × 4 tiles (cerca de 3,8 m) no meio da área de nascimento. É a única pegada simétrica e isolada da cidade. | x 139-142, y 126-129; o ponto de nascimento 133-151 × 118-135 o contém | 0.75 a S6 | S1, S2 | Posição **Confirmado**. Que seja fonte **Interpretação** |
| B2 | Fonte | S6 (Season 21) tem legenda "a praça... a Chaos Machine, as lojas e a fonte". S7 chama de "Fountain" o ponto concorrido de lojas pessoais dentro da zona segura. S12 cita "centro da cidade 135,127" (diferença de cerca de 5 tiles para B1). Forma, diâmetro e materiais: nenhuma fonte. | centro, perto de B1 | Season 21 (S6) e versão não identificada (S7) | S6, S7, S12 | Existe uma fonte em Season 21: **Confirmado** (S6). **Que exista no clássico 97d/99i: Hipótese** (a pegada B1 e S7 apontam para sim; nenhuma fonte clássica nomeia) |
| B3 | Chaos Machine na praça | Aparece na legenda de Season 21. A lista de NPCs de Lorencia do OpenMU (S1, Season 6) não tem Chaos Goblin; S3 o lista em (125,144) em Season 21. | n/a | Season 21 | S6, S3 | **Pós-clássico.** Não entra na Lorencia clássica |
| B4 | Pavimentação | Nenhuma fonte descreve piso, padrão ou cor. | n/a | n/a | nenhuma | **Não encontrado** |
| B5 | Em volta da praça | Quatro entradas para a rua principal leste-oeste (y 125-130) e a norte-sul (x 131-136), prédios de A1 a A5 e peças A6. | ver 3.0 | 0.75 a S6 | S2 | **Confirmado** (geometria) |
| B6 | Tamanho da praça | Área de nascimento: 19 × 18 tiles (cerca de 18 × 17 m). | x 133-151, y 118-135 | 0.75 a S6 | S1 | **Confirmado** |
| B7 | Mercadores em fileiras ("rua das lojas") | Duas fileiras de NPCs em x=121 e x=130. | x 121 e 130, y 111-147 | Season 21 | S3 | **Pós-clássico.** Não é o layout clássico |

### C) Ambiente natural

| ID | Elemento | Descrição visual | Posição | Versão | Fonte | Marca |
|---|---|---|---|---|---|---|
| C1 | Planície de grama alta com árvores altas | "Chuva forte faz crescer árvores altas e grama farta"; "planície no centro do continente". | todo o mapa | todas | S7, S9, S10 | **Confirmado** como lore. Densidade e espécie das árvores: **Não encontrado** |
| C2 | Borda de montanha intransponível | Faixa bloqueada ao redor do mapa: x 0-5 e x 244-255, y 0-8 e y 244-255. Abertura na borda oeste em y 38-41 (Devias) e na norte-leste (Noria, x 213-217). | bordas do mapa | 0.75 a S6 | S2 | Posição **Confirmado**. "Montanha" **Interpretação** |
| C3 | Barreira longa a leste | Faixa bloqueada de cerca de 5 tiles de largura, de y 165 a 232, em x 180-196. | x 180-196, y 165-232 | 0.75 a S6 | S2 | Posição **Confirmado**. **O que é, não sei** (rio, penhasco, muro?) |
| C4 | Grande massa a oeste | Bloqueio de cerca de 12 tiles de largura em x 18-30, y 105-150. | x 18-30, y 105-150 | 0.75 a S6 | S2 | Idem C3 |
| C5 | Estrutura do Dungeon | Grande massa em volta da entrada do Dungeon (entrada 121-123, y 232-233). | x 112-130, y 225-243 | 0.75 a S6 | S1, S2 | Posição **Confirmado**. Forma **Hipótese** |
| C6 | Árvores e pedras isoladas | Dezenas de tiles bloqueados de 1 a 2 tiles espalhados pelo campo (x 40-130, y 50-90). | campo norte | 0.75 a S6 | S2 | **Interpretação** (árvore, rocha ou poste; não distingue) |
| C7 | Giants no "caminho nevado a Devias" | A neve aparece perto de Devias. | oeste, perto de (5-60, 11-80) | versão não id. | S7 | **Hipótese** (fonte única fraca) |
| C8 | Cemitério e criptas ao sul | O cenário provisório assume cemitério. A fonte confirma Lichs e Skeletons no sul (y 168-244). A existência de lápides é lembrança do analista. | x 95-175, y 168-244 | 0.75 a S6 | S1 (monstros); lápides: nenhuma | Monstros **Confirmado**; cenário de cemitério **Hipótese** |

### D) Estruturas

| ID | Elemento | Descrição visual | Posição | Versão | Fonte | Marca |
|---|---|---|---|---|---|---|
| D1 | Muralha em volta do núcleo | Anel de 2 a 3 tiles (cerca de 2 a 3 m) de espessura em volta do interior; interrompido nas 4 entradas. | ver 3.0 | todas | S2; "murada": S3, S6 | Geometria **Confirmado**. Muralha de pedra com ameias e torres: **Hipótese** |
| D2 | Quatro portões com guardas | Quatro aberturas com 4 a 6 tiles de largura (cerca de 4 a 6 m), cada uma com guarda Berdysh. | ver 3.0 | todas | S1, S2 | **Confirmado** |
| D3 | Corredores de 12 a 18 tiles de comprimento fora do anel | Em S2 eles atravessam a faixa bloqueada de 12 a 16 tiles. | N: y 89-106. S: y 148-166. W: x 96-112. E: x 154-172 | todas | S2 | Geometria **Confirmado**. **Pode ser uma ponte sobre um fosso**: **Hipótese** (só S11, muito fraca, e o tamanho dos corredores) |
| D4 | Pontes levadiças e canhões nas muralhas | Citados só por S11. | n/a | n/a | S11 (resumo de busca) | **Hipótese** (sem confirmação). Não adotar |
| D5 | Cercas de madeira | Nenhuma fonte. | n/a | n/a | nenhuma | **Não encontrado** |
| D6 | Anel de Training Ring | "Arena circular dentro das muralhas" (S7). O Treinador está em (122,110); em S6 o NPC é o treinador de pets do Dark Lord. | possível: perto de (122,110) | versão não id. | S7 | **Hipótese** (fonte única fraca; a grade não mostra obstáculo circular) |

### E) Elementos de jogo

Todas as posições abaixo são **Confirmado** pelo código do OpenMU (S1), salvo onde indicado. "Projeto" diz se o jogo já tem o NPC.

| NPC | Posição | Versão | No projeto | Observações |
|---|---|---|---|---|
| Hanzo, o Ferreiro (251) | (116,141), SE | 0.75 a S6 | Sim | Fora do clássico em S21: (121,127) |
| Lumen, a Taberneira (255) | (123,135), SW | 0.75 a S6 | Sim | Vende bebida e pergaminho de portal (S8) |
| Pasi, o Mago (254) | (118,113), SE | 0.75 a S6 | Sim | |
| Guardião do Baú / Safety Guardian (240) | (146,110) SE e (147,145) SW | 0.75 a S6 | Sim | S21: depósito em (127,145) |
| Guardas Berdysh (249) | (131,88), (173,125), (94,125), (94,130), (131,148) | 0.75 a S6 | Sim | |
| Amy, a Potion Girl (253) | (127,86), fixa, **fora do portão sul** | 0.75 a S6 | **Não existe no projeto** | S8: vende poções fora do portão sul |
| Martin, mercador ambulante (248) | (6,145), perto da saída de Devias, vaga | 0.75 a S6 | **Não existe** | |
| Harold, mercador ambulante (250) | (183,137), fora do portão leste, vaga | 0.75 a S6 | **Não existe** | S8 chama de "Wandering Merchant", (182,136) |
| Guarda com besta (247) | (114,125), dentro do portão oeste | 0.75 apenas | Não | Removido em S6 (S1) |
| Arqueiro Dourado (236) | perto de (175,120) | 0.95d apenas | Não | Posição só de S5/S7: **Hipótese** |
| Marlon (229) | (136,88), vaga | Season 6 | Não | Pós-clássico |
| Alex (230) | (62,130), fora do portão oeste | Season 6 | Não | S8 já cita Alex; versão da página não mostrada |
| Treinador (226) | (122,110) | Season 6 | Não | S8 cita Treinador; OpenMU só em S6 |
| Soldado Fantasma (257) | (96,129), (170,129), (132,90), (132,165) | Season 6 | Não | Pós-clássico (buffs) |
| Mestre das Cartas do Caos (375) | (132,161) | Season 6 | Não | S10: Chaos Card é de Season 2 |
| Steward Gens (543), Julia (547), Zyro (568), NPC 371 | (144,127), (139,138), (131,139), (130,126) | Season 6 | Não | Pós-clássico (Gens, Season 5; Loren Market, 2009) |

| Ponto de jogo | Valor | Fonte | Marca |
|---|---|---|---|
| Nascimento | x 133-151, y 118-135 | S1 (`Gates.cs`, gate 17) | **Confirmado**. Em volta da possível fonte (B1) |
| Saída Dungeon | entrada x 121-123, y 232-233 (nível 20); chegada de volta em x 121-123, y 231 | S1 | **Confirmado** |
| Saída Devias | x 5-6, y 38-41; nível 15 (a warp a Devias exige 20) | S1 | **Confirmado** |
| Saída Noria | x 213-217, y 246-247; nível 10 | S1 | **Confirmado** |
| Saída Vale de Loren | x 239-240, y 14-15; nível 10 | S1 (`VersionSeasonSix/Gates.cs`) | **Pós-clássico** (só em Season 6) |
| Deep Dungeon 1 | (176-177, 29-30) | S3, S6 | **Pós-clássico** (Season 21) |
| Entrada em Lorencia por warp | nível 10, 2.000 zen | S1 | **Confirmado** |

## 4. O que torna Lorencia reconhecível (em ordem de importância)

Estes são os marcos que **a geometria confirmada sustenta**. Aparência fina de cada um precisa de captura do Diretor.

1. **Núcleo murado compacto no meio de uma planície enorme** (interior de 41 × 42 tiles, anel de 2 a 3 tiles, cerca de 46 × 46 no total), e não uma vila espalhada. **Confirmado** (S2).
2. **Quatro portões estreitos, com guarda Berdysh, que dão em corredores longos (12 a 18 tiles) entre massas intransponíveis.** Sair da cidade é entrar num funil. **Confirmado** (S1, S2).
3. **Praça central com um objeto sólido de 4 × 4 tiles (fonte, por Interpretação) e o nascimento em volta.** Fonte em Season 21: Confirmado; no clássico: Hipótese (S6, S2).
4. **O Bar da Lumen, uma massa grande no centro-oeste, com a taberneira atrás de um balcão.** Interpretação (S2, S8).
5. **A ferraria do Hanzo no canto sudoeste e a loja da Pasi no canto noroeste**, cada uma colada ao anel oeste, com o NPC virado para a praça. Interpretação (S1, S2).
6. **Os dois complexos de Baú nos cantos nordeste e sudeste, com pátio interno.** Interpretação (S1, S2).
7. **Mercadores ambulantes fora dos portões**: Amy (127,86) ao norte, Alex (62,130) a oeste, Harold (183,137) a leste, Martin (6,145) na saída de Devias. Confirmado (S1, S8); Alex só desde Season 6.
8. **A planície aberta de grama e árvores altas, com campos de monstros por faixas** (Bull Fighters e Budge Dragons ao norte, Spiders a leste, Hounds a oeste, Lichs e Skeletons ao sul). Monstros: Confirmado (S1); aparência da vegetação: Hipótese.
9. **Montanhas intransponíveis na borda, com a abertura estreita para Devias a oeste e para Noria no canto.** Posição Confirmado (S2); "montanha": Interpretação.
10. **A entrada do Dungeon no extremo sul, dentro de uma estrutura grande.** Posição Confirmado (S1, S2); forma Hipótese.

Dois itens que o Diretor pode esperar e **não estão confirmados** para o clássico: ponte com rio, pontes levadiças e canhões (S11, muito fraca); Chaos Machine na praça (Season 21).

## 5. Divergências do cenário provisório (`Tools/Blender/lorencia_scene.py`, função `build`)

| Item | Cenário atual | Original (S1, S2) | Veredito |
|---|---|---|---|
| Tamanho da cidade | Muralha em retângulo 95-172 × 89-147 (78 × 59 tiles, 75 × 57 m), pavimento único | Núcleo de **cerca de 46 × 46 tiles** (anel incluso, x 111-156, y 105-150) mais corredores de 12 a 18 tiles. A muralha atual fica 16 tiles além do anel real a oeste, norte e leste; ao sul quase coincide | **Errado** (S2) |
| Portões | 4 portões nas bordas do retângulo, com duas torres e arco cada | 4 aberturas no anel pequeno, 4 a 6 tiles de largura, seguidas de corredores. A posição dos guardas do código atual é a do **fim** do corredor | **Errado** na posição; torres e arco: Hipótese |
| Corredores | Estradas de terra e calçada saindo dos portões em campo aberto | Corredores de 4 a 6 tiles entre massas bloqueadas de 12 a 16 tiles | **Faltam** as massas |
| Casas | 14 casas de 6 × 6 tiles espalhadas | 5 massas grandes (A1 a A5) mais 5 pequenas (A6). Hanzo em (116,141) e Pasi em (118,113) ficam junto das massas de x 113-124, fora das casas atuais em (111,143) e (111,113) (que cairiam **fora** do anel) | **Errado** |
| Baús | Duas casas em (146,104) e (156,143) | Pátios dentro de massas em (136-154, 107-125) e (138-154, 130-148); Guardiões em (146,110) e (147,145) | **Errado** |
| Bar | Casa de 8 × 6 em (123,142) | Massa de 11 × 23 em x 120-130, y 117-139; Lumen em (123,135) | **Errado** (posição e escala) |
| Fonte | Bacia de r = 3,4 m, 7 tiles de diâmetro, centro em (135,127), praça circular de 15,5 m | Objeto de **4 × 4 tiles** em x 139-142, y 126-129. S12 dá (135,127) como "centro" | **Discorda** em tamanho e a cerca de 5 tiles em posição (centro do objeto real: 140,5 × 127,5). Fonte em si: Hipótese no clássico |
| Oito lampiões em círculo | Presente | Sem fonte; a grade tem dois blocos 2 × 3 e dois 6 × 2 que **não são** o círculo | **Invenção** |
| Torres de canto da muralha | 4 | Sem fonte | **Invenção**/Hipótese |
| Ameias | Presente | Sem fonte | **Hipótese** |
| Árvores dentro da cidade | 7 | O interior não tem pegadas isoladas pequenas (A7) | **Provável invenção** |
| Caixotes e barris | 7 | Sem fonte | **Invenção** |
| Estrada "south" até (196,34) | Sai do portão y 89 | No clássico não há saída por ali (Loren só em S6, em 239,14; Deep Dungeon só em S21) | **Misturado/invenção** |
| Cerca de ferro no cemitério | Presente | Sem fonte | **Hipótese** |
| Cripta do Dungeon | Cripta de pedra escura | Grande massa em x 112-130, y 225-243 | Posição plausível; forma Hipótese |
| Montanhas em volta | Presentes, com aberturas em Devias e Noria | Compatível com C2 | **Plausível** |
| Floresta densa leste, pedras no norte | Presentes | A grade tem a barreira C3 (x 180-196, y 165-232), que o cenário não tem | **Falta** C3 |
| Mercadores fora dos portões (Amy, Martin, Harold, Alex) | Sem casa nem barraca | Existem no original | **Faltam** |
| Mancha segura em (75-81, 146-157) | Não existe | Existe | **Falta** |

**O que o cenário tem de acertado:** o tamanho do mapa, as quatro entradas na cidade, a posição das saídas, as montanhas de borda e a distribuição dos campos de monstros.
**Cuidado:** o cabeçalho do `lorencia_scene.py` diz que a disposição segue o original, mas a leitura de S2 mostra que isso vale para o mapa e não para a cidade.

## 6. Lacunas

| Lacuna | O que resolveria |
|---|---|
| Aparência de qualquer elemento (fachadas, cores, telhado, pedra, madeira, piso da praça) | **Capturas de tela da Lorencia 0.97d/99i feitas pelo Diretor** (de preferência sem HUD, de vários ângulos). Texto não resolve |
| Se a fonte da praça existe no 97d/99i e sua forma | Uma captura da praça no cliente clássico |
| O que são as massas que cercam a cidade (muralha, rio, mata) | Uma captura de cima do mapa e de um dos portões |
| Se os corredores são pontes, e se há fosso | Mesma captura de um portão |
| O que são C3, C4 e a mancha segura em (75-81, 146-157) | Captura da região |
| Se há cercas de madeira, pontes pequenas, bancos, bancas | Capturas |
| Se existe "Training Ring" (S7) | Captura ou descrição do Diretor |
| Diferenças reais entre 0.95d e 0.97d/0.99i | OpenMU não cobre; precisaria de captura ou lista oficial de patch |
| Vídeo de gameplay clássico | Nenhum achado. O Diretor pode indicar um vídeo; eu poderia descrevê-lo em palavras, como pedido |

## 7. Contagem das marcas

Por linhas do arquivo que levam a marca (uma linha pode ter mais de uma): **Confirmado** 43, **Interpretação** 14, **Hipótese** 29 (16 delas nas tabelas de elementos), **Não encontrado** 4, **Pós-clássico** 7.
Nenhum elemento de Season 6 ou posterior está listado sem a versão ao lado: o que veio depois do 0.95d leva "Season 6", "Season 21" ou "Pós-clássico".
