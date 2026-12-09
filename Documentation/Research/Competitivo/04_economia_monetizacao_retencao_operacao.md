# Pesquisa competitiva 04 — Economia competitiva, monetização sem pay-to-win, retenção, proteção de iniciantes e operação de servidores competitivos

Data da pesquisa e de todos os acessos: 2026-12-09. Estudo de padrões, não cópia: nada aqui é proposta de modelo de monetização, preço, taxa ou regra para o projeto. Essas decisões são do proprietário.

Convenções:
- **[n]** remete à bibliografia (seção 8).
- **Confirmado** = há fonte citada que diz isso. **Confirmado (trecho)** = o dado veio do trecho exibido pela busca, porque a página não abriu inteira (bloqueio 402/403 ou corpo truncado); confiança menor. **Hipótese** = inferência minha ou relato sem fonte primária.
- Grau da fonte: **A** oficial, do desenvolvedor, do regulador ou do autor do estudo; **B** wiki mantida ou imprensa especializada; **C** fórum, relato de jogador, guia de terceiros, espelho não oficial, servidor privado.
- **Não é aconselhamento jurídico nem financeiro.** Os pontos legais da seção 2c e da seção 6 são itens a levar a um especialista.
- Material de servidores privados de MU aparece só como "prática de servidores privados", grau C.
- Relação com as outras pesquisas: PK, penalidade de morte e zonas de risco estão aprofundados em `02_pvp_aberto_pk_spots_bosses.md`; cercos e impostos de castelo em `01_cercos_territorio_guildas.md`. Aqui só entra o lado econômico e de operação desses temas.

---

## 1. Resumo executivo

1. **Todo jogo do levantamento que divulgou dados tem inflação estrutural**: as torneiras de moeda (recompensa de monstro, missão, venda a NPC) superam os sumidouros com o tempo. Black Desert mediu o ganho médio de prata por jogador por dia em 2023 como 5 a 6 vezes o de 2019 [54]; a EVE publica todo mês o balanço e os índices de preço porque o tema não se resolve sozinho [2]. Confirmado.
2. **Destruir item não destrói moeda.** Na EVE a perda de nave é sumidouro de itens, não de ISK; o seguro pago na perda é até torneira [1][2]. O sumidouro de moeda precisa ser pago a um NPC ou ao sistema (taxa, reparo, aprimoramento). Confirmado.
3. **O sumidouro mais eficiente do levantamento é o aprimoramento com falha** (Black Desert, Lineage II, MU, Ragnarok, MapleStory) [53][54][43]. Ele também é o ponto onde a loja de dinheiro real mais vira pay-to-win: itens que protegem da perda são vendidos em MU desde pelo menos 2009 [43] e são o centro das reclamações no Black Desert [55]. Confirmado.
4. **Probabilidade de aprimoramento pago virou assunto de regulador.** A Coreia multou a Nexon em 11,6 bilhões de wons (jan/2024) por mudar sem aviso a chance dos "Cubes" do MapleStory [98]. A Coreia obriga a divulgar probabilidades desde 22/03/2024 [97]. Confirmado.
5. **No Brasil**, o ECA Digital (Lei 15.211/2025, art. 20) proíbe caixas de recompensa em jogos direcionados a crianças e adolescentes ou de acesso provável por eles, e vale desde 17/03/2026 [102]. A definição legal cobre a compra de "vantagens aleatórias" sem saber o conteúdo [102]. Confirmado; o alcance sobre aprimoramento pago com chance é ponto para advogado.
6. **O token de tempo de jogo (PLEX 2008, WoW Token 2015, Bonds 2014/2015) foi criado contra a venda de moeda por terceiros**, e nenhuma das empresas diz que resolveu o problema: a Blizzard escreveu em 2023 que "nunca" vencerá totalmente os bots e o RMT [22][5][20][63]. Confirmado.
7. **A escala do problema de bots é grande até em jogo de assinatura**: a EVE baniu cerca de 2% das contas ativas numa só onda (2009) [6]; o WoW Classic fechou 73.057 contas em duas semanas (2023) [22]; o Lineage Classic, por assinatura, passou de 1,38 milhão de contas restritas em menos de um mês de 2026 [51]. Confirmado.
8. **Dupes são tratados com fechamento do comércio, remoção do ganho e banimento.** EVE (2008-09, 6,7 a 12 trilhões de ISK, 134 banidos) [7], New World (2021, todo o comércio desligado) [78], Diablo IV (comércio desligado 3 vezes em um ano) [82]. Confirmado.
9. **Taxa de mercado pode falhar e deve ser medida.** O Albion criou uma taxa de 30% na compra de ouro, mediu que ela não baixou o preço do Premium e só alargou a margem, e a zerou no mesmo ano (2023) [30][31]. Confirmado.
10. **A reação de pay-to-win é mais forte quando o item de loja vira moeda do jogo**: os protestos no Black Desert de 2016 foram contra vender itens da loja no mercado por prata [56]. No RuneScape, 120 mil jogadores votaram em 2025 para tirar o Treasure Hunter [67]. Confirmado.
11. **Monetização só cosmética sustentou o Path of Exile e o Guild Wars 2**, segundo os próprios estúdios [74][58]. Mesmo assim, a venda de espaço de armazenamento é chamada de pay-to-win "na prática" por parte dos jogadores do PoE [75]. Confirmado (percepção, grau C).
12. **Retenção em PvP aberto**: no UO o PvP sem freio afastava "mais de 70%" dos novatos, e a população dobrou com o Trammel (2000) [83][84]. Dados de retenção de novatos da EVE são citados pelos dois lados e não têm fonte primária pública [19]. Confirmado / Hipótese.
13. **Servidor novo ("fresh start") é a ferramenta repetida para resetar economia e diferença de poder.** Exemplos: WoW Classic (com bloqueio de impulso e de transferência por 90 dias) [27], Albion East (2023) e Europe (2024) [35][36], OSRS Fresh Start Worlds (2022-23) [73]. A fusão de mundos vazios é a contraparte, como no Tibia (2014, 2023, 2024 e uma anunciada para 2025) [42]. Confirmado.
14. **Os casos de corrupção de equipe estão documentados e custaram caro**: desenvolvedor da EVE deu plantas à própria aliança (2007) [9][10], e um moderador da Jagex roubou cerca de US$ 400 mil em itens e foi condenado [69]. A resposta que se repetiu foi uma unidade interna, auditoria das contas de funcionários e publicação do resultado [11]. Confirmado.
15. **Transparência periódica tem precedente**: economista contratado (EVE, 2007) e relatório público, primeiro trimestral e depois mensal [3][4][2]; votação vinculante com supermaioria (OSRS, 75% e 70% desde 2022) [64][65]; conselho eleito (CSM, 2008) [12]. A participação nas votações é baixa: 6% dos ativos no OSRS e de 8,61% a 11,08% na CSM [64][13]. Confirmado.

---

## 2. Tabelas comparativas

### 2a. Torneiras e sumidouros por jogo

"Torneira" cria moeda ou item do nada. "Transferência" só troca de mão. "Sumidouro" destrói. Itens destruídos em PvP são sumidouro de **itens**, não de moeda.

| Jogo (época) | Torneiras de moeda | Sumidouros de moeda | Sumidouros de itens | Sinal de inflação documentado | Fonte / grau |
|---|---|---|---|---|---|
| EVE Online (2003→) | Recompensa por NPC (a maior), missões, venda a NPC, **seguro de nave**, marcas de facção | Taxa de venda e corretagem, loja de LP, reparo, clone, manutenção de soberania, impostos planetários | Destruição de naves (sem destruir ISK), consumo industrial | Relatório trimestral desde 2007 e mensal (MER) com índices de mineral e de módulo; jogadores apontam "ISK demais" em 2026 (relato C) | [1] B; [2] A; [3] A |
| Albion Online (2017→) | Bolsas de prata, drop de monstro, **Mercado Negro** (NPC que compra itens) | Taxa de ordem (2,5%) e de venda (4% Premium e 8% sem Premium, guia C), taxa de compra de ouro (2023, depois zerada), novos sumidouros do Wild Blood (2023) | Destruição em full loot; o Mercado Negro tira itens e os devolve como drop | Prata por ano de Premium de ~115 mi para ~257 mi (2021→2024, estimativa de jogador, C) | [29] B; [30][31] B; [32] C |
| Tibia (1997→) | Drop e venda a NPC | Taxa do Market (1% com piso e teto no lançamento, C), casas, viagens | Desgaste, perda ao morrer | Não encontrado dado oficial | [40] C |
| MU Online (2001→) | Zen de monstro e venda a NPC | Combinação na Chaos Machine, reparo, entradas de evento | **Falha de aprimoramento destrói o item** | "Joias como moeda de fato" e inflação de Zen: só relato e prática de servidores privados (preço fixo de joia no NPC em 1 milhão de Zen num servidor, C). Não encontrado em fonte oficial | [43] A; [45] B; [46] C |
| Lineage II (2003→) | Adena de monstro | Pergaminhos, taxas de castelo (ver pesquisa 01) | Falha de encantamento além do "seguro" cristaliza o item; pergaminho abençoado volta a +0 | Lineage Classic (2026): bots derrubam o preço da Adena e dos drops (relato reportado pela imprensa) | [53] B; [51] B |
| World of Warcraft (2004→) | Missões, venda a NPC, drop | Reparo, montarias caras de NPC (Brutossauro por 5 milhões de ouro), corte da casa de leilão | Itens vinculados | Preço do Token em ouro sobe com a demanda (pico com a montaria de 2024) | [24] B |
| Black Desert (2014 KR / 2016 NA-EU→) | Venda de itens ao NPC e ao mercado central | **Imposto do mercado central** (o jogador fica com ~84,5% com Value Pack, cálculo de jogador C), Pedras Cron compradas de NPC | Falha de aprimoramento rebaixa o nível ou destrói o item | Ganho diário de prata 5–6x o de 2019 (dado do estúdio, 2023); Cron passou de 2 para 3 milhões de prata | [54] B; [57] C |
| Guild Wars 2 (2012→) | Recompensas de evento e drop | Taxa de anúncio de 5% e de venda de 10% no Trading Post | Mystic Forge (receitas temporárias para consumir excedentes) | Exploit de karma (2012): risco de hiperinflação, segundo o economista | [59] A; [60] B |
| Old School RuneScape (2013→) | Drop, alquimia (venda ao sistema) | **Taxa do Grand Exchange: 1% (09/12/2021), 2% (29/05/2025)**, teto de 5 milhões por item; a arrecadação compra e apaga itens caros ("item sink") | Item sink | Ouro de bots removido por banimento (volume em seção 7, não confirmado) | [66] B |
| New World (2021→) | Missões, salvamento, baús, drops | Vendedor de facção (único exemplo citado pelo estúdio) | — | O estúdio mede o índice de Gini e um índice de itens, sem publicar números | [79] A |
| Ultima Online (1997→) | Loot de monstro | Desgaste, quebra, lixo coletado do chão | Idem | Bug de clonagem de ouro nos primeiros meses gerou inflação "danosa" | [86] A |

### 2b. Forma de mercado e efeitos

| Forma | Jogos | Efeito em interação | Efeito em preço e economia | Fonte / grau |
|---|---|---|---|---|
| Troca direta + loja pessoal (vitrine do jogador), sem leilão central | MU clássico, Lineage II clássico (vitrine privada), Metin2 (mercado de jogadores com preço livre) | Força encontro e negociação, gera spots de comércio | Preço disperso, informação assimétrica; sem histórico oficial de preço. **Hipótese**: favorece quem tem tempo para "farejar" vitrines e bots de varredura de lojas (ferramentas de varredura citadas em fóruns de Metin2, C) | [76] A; prática de servidores privados C |
| Leilão central / livro de ordens global | WoW (casa de leilão), GW2 (Trading Post global), OSRS (Grand Exchange desde 2007-08), Tibia (Market) | Menos interação social; comércio impessoal | Preço convergente e transparente; facilita especulação e "flipping"; a taxa vira o principal sumidouro (OSRS, GW2) | [60] B; [66] B |
| Mercado central regulado (faixa de preço por item, pré-ordem por prioridade de preço) | Black Desert | Quase nenhuma negociação; compra disputada por pré-ordem | O desenvolvedor fixa pisos e tetos por item; preço não reflete demanda real quando o teto trava. Pré-ordens no teto podem esperar meses (relato C). Em 2021 entraram atraso de anúncio e ordem aleatória para itens caros "para uma troca mais segura" | [57] C; trecho de notas 1.85 (via busca) |
| Mercados locais por cidade + transporte | Albion, EVE (regional) | Gera rotas, caravanas, roubo, profissões de transporte | Preço diferente em cada cidade; risco de transporte vira parte do preço | [29] B; guia C |
| Mercado que cruza moeda do jogo e moeda paga (token/ouro/gemas) | EVE (PLEX), WoW (Token), GW2 (gemas↔ouro), Albion (ouro↔prata), Tibia (Tibia Coins transferíveis, 2015), RuneScape (Bonds) | Jogadores ricos em moeda pagam assinatura/loja com moeda; quem paga dinheiro compra moeda "legal" | Cria uma cotação pública "dinheiro real × moeda". A Cipsoft diz que não entra ouro novo, só muda de mão | [5] A; [20] A; [58] A; [38] C |
| Restrição de troca para combater RMT | RuneScape 2007–2011 (tirou troca livre e Wilderness; voltou após referendo de 1,23 milhão de votos, ~91% a favor) | Comunidade reagiu fortemente; voltou em 01/02/2011 | Jagex justificou como medida contra bots, farm de ouro e golpes | [61] A; [62] B |

### 2c. Modelo de monetização, o que vende e reação da comunidade

| Jogo (época) | Modelo | O que vende | Reação documentada | Resultado público | Fonte / grau |
|---|---|---|---|---|---|
| EVE Online | Assinatura + PLEX (nov/2008) + loja de vaidade (Incarna, 2011) + plano gratuito (Alpha, depois) | Tempo de jogo negociável; cosméticos | "Monoclegate" (2011): itens caros de vaidade e percepção de indiferença | Estimativa de 8% de jogadores saindo (Engadget, estimativa); CCP demitiu ~20% da equipe (out/2011); carta pública do CEO | [15] A; [16][17] B |
| World of Warcraft | Assinatura + loja + **WoW Token** (2015; Classic em 2023) | Tempo de jogo negociável por ouro; montarias | Classic (2023): token visto como RMT oficial e contrário ao espírito "clássico"; acusação de motivo financeiro | Blizzard manteve; justificou com escala de bots (73 mil contas de WoW fechadas em 2 semanas) | [20][22] A; [21][23] B |
| Albion Online | Compra (2017) → free-to-play (10/04/2019); Premium comprável com prata via ouro; loja só de vaidade | Premium, cosméticos | Sem reação de P2W registrada nas fontes lidas | Estúdio: modelo "sempre" foi Premium + vaidade e não mudou com o F2P | [28] B |
| Guild Wars 2 | Compra + loja (gemas) com câmbio gema↔ouro | Visual, serviços de conta, conveniência que economiza tempo | Não levantada aqui | Princípio público: quem paga nunca pode ter vantagem injusta sobre quem joga | [58] A |
| Path of Exile | Gratuito + cosméticos + pacotes de apoiador | Cosméticos, abas de baú (armazenamento) | Abas de baú chamadas de "opcionais, mas necessárias" para negociar (fórum, C) | Estúdio: microtransações bastam "para manter a empresa" (2014) | [74] B; [75] B/C |
| Tibia | Assinatura (Premium) + Tibia Coins (loja 2015) + Coins transferíveis no Market + Char Bazaar (2020, 12% de comissão) | Premium, cosméticos, serviços; venda oficial de personagens | Imprensa trata como "quebra de tabu" a venda oficial de personagens | Não encontrado dado de receita | [38] C; [41] B |
| MU Online (global) | Gratuito com loja (W Coin, 2009) | **Talismã que impede a destruição do item na falha** (o item volta a +0), talismã de +10% de chance de combinação, sementes de soquete | Não encontrada reação documentada em fonte oficial | Não encontrado | [43][44] A |
| Lineage II | Assinatura → F2P em 30/11/2011 (NA) com loja de potes, buffs, XP e cosméticos; Classic EU por assinatura (dez/2015); Classic NA F2P com loja (ano não confirmado) | Exploração, XP, buffs; caixas com itens de encantamento | Programa de recompensa da loja estreou sob "tempestade" de críticas (trecho) | NCsoft: +800% de jogadores simultâneos após F2P (dado da empresa, sem base informada) | [47][48][49][50] B |
| Lineage Classic (KR/TW, fev/2026) | Assinatura (29.700 wons/mês) | Assinatura; jogadores citam encantamento pago (Zel/Dai) | Desconfiança de que a NCsoft evita punir para proteger receita (relato reportado) | 180 mil simultâneos no lançamento (trecho) | [51][52] B |
| Black Desert | Compra (ocidente) + Pearl Shop + Value Pack | Value Pack (bônus de 30 dias, inclusive no imposto do mercado), fantasias que viram Pedras Cron, Pedras Cron e Valks na loja | 2016: protesto com placas dentro do jogo contra vender itens da loja por prata; acusações recorrentes de P2W | Mudanças mantidas; 2023: o estúdio admite "mais P2W", e um criador de conteúdo diz que "tinha que ser feito" | [54][55][56] B |
| RuneScape 3 | Assinatura + Bonds (2014) + Treasure Hunter (sorteio pago) | XP direto, itens de atalho | Pesquisa da Jagex: 42% dos jogadores atuais sentem que as microtransações pioram a experiência (trecho); votação | 120 mil votos; Treasure Hunter e 225 itens de XP direto saem em 19/01/2026; impacto em receita não divulgado | [67][68] A |
| Old School RuneScape | Assinatura + Bonds (30/03/2015, aprovados por 85,9% em votação) | Tempo de jogo negociável | Comunidade aprovou Bonds para viabilizar o F2P | 25% já usavam bonds entre jogos antes disso | [63] A |
| MapleStory (comparativo de aprimoramento pago) | F2P com Cubes pagos (sorteio de atributos) | Re-sorteio de atributo de equipamento | Protestos com caminhões (2021), petição, migração para outro jogo | Multa recorde na Coreia (jan/2024); Cubes = 30% da receita do jogo, 550 bi de wons (2010–2021) | [98][99] B |
| Metin2 / Silkroad | F2P com loja (Dragon Coins / Silk) | Itens "especiais ou práticos" (Metin2) | Não encontrada fonte primária de reação | Gameforge afirma não vender equipamento de topo (afirmação da própria empresa) | [76] A; [77] B |

**Riscos legais e de classificação (pontos para especialista):**

| Jurisdição / órgão | Decisão | Data | Fonte / grau |
|---|---|---|---|
| Bélgica, Comissão de Jogos | Caixas pagas em FIFA 18, Overwatch e CS:GO enquadradas como jogo de azar; Overwatch e CS:GO retiraram as caixas pagas no país | abr/2018 | [93] B |
| Países Baixos, Raad van State | Anulou a multa contra a EA: os pacotes do FIFA não são jogo de azar autônomo, por fazerem parte de um jogo de habilidade | 09/03/2022 | [94] A |
| China, Ministério da Cultura | Divulgação obrigatória de nome, probabilidade e quantidade dos itens aleatórios | aviso dez/2016, vigência mai/2017 | [95] B |
| Japão, Agência do Consumidor | "Kompu gacha" (completar coleção sorteada) declarado ilegal | mai/2012 | [96] B |
| Coreia, KFTC | Multa de 11,6 bi de wons à Nexon por alterar e ocultar probabilidades de Cubes | jan/2024 | [98] B |
| Coreia, Lei de Promoção da Indústria de Jogos | Divulgação obrigatória de probabilidades na tela de compra; endurecimento com indenização de até 3x aprovado em 2024-25 (trecho) | 22/03/2024 | [97] B |
| EUA, FTC | HoYoverse (Genshin): US$ 20 milhões, proibição de vender caixas a menores de 16 sem consentimento dos pais, acusação de enganar sobre chances e custos | 17/01/2025 | [100] A (trecho) |
| Europa, PEGI | Jogos com itens aleatórios pagos recebem no mínimo PEGI 16 (cosméticos inclusive) para jogos submetidos a partir de jun/2026 | 2026 | [101] B |
| Brasil, Lei 15.211/2025 (ECA Digital), art. 20 | Caixas de recompensa vedadas em jogos direcionados a crianças e adolescentes ou de acesso provável por eles, conforme a classificação indicativa; vigência em 17/03/2026 | sancionada 17/09/2025 | [102] A |
| Brasil, MJSP → ANPD | Nota técnica pede fiscalização de 6 jogos com caixas e sem verificação de idade | out/2026 | [103] B (trecho) |

### 2d. Contramedidas a bots, RMT e dupes

Escala de referência: em 2008, a "melhor estimativa" de Heeks era de ~400 mil pessoas trabalhando com farm de ouro, ~80% na China, num mercado de pelo menos US$ 500 milhões por ano. O próprio autor avisa que o dado é difícil de medir por ser uma atividade semiclandestina [89] (trecho). É estimativa de época, não número atual.

| Jogo | Medida | Escala / efeito medido | Fonte / grau |
|---|---|---|---|
| EVE Online | PLEX como canal oficial; ondas de banimento ("Unholy Rage", 2009); remoção de ISK; recompensa a quem reporta exploit ("PLEX for Snitches") | Mais de 6.200 contas pagas banidas de uma vez (~2% das ativas); uso de CPU por usuário caiu ~30%; volume total de mercado caiu só ~10%; compradores não eram banidos em 2009 | [5][6][8] A |
| EVE Online (dupe de starbase, 2008) | Investigação, destruição dos POS envolvidos, banimento permanente dos diretos, remoção de bens dos beneficiados | 6,7 trilhões de ISK (até ~12 tri); 134 banidos; ~0,7% do comércio de 2008; 7 corporações, 2 delas de RMT | [7] B |
| EVE Online (exploit de FW, 2012) | Remoção do ganho e devolução do investido; contas mantidas porque reportaram (com 2 semanas de atraso) | 5 jogadores; regra corrigida (preço médio manipulável) | [8] A |
| World of Warcraft / Classic | WoW Token; banimentos em massa | 248.105 contas Battle.net e 73.057 de WoW fechadas em 2 semanas (2023); "dezenas de milhares de bots por semana" | [22] A |
| RuneScape | 2007–2011: fim da troca livre (revertido); Bonds; 2025: comprador de ouro punido já na primeira infração, com confisco | OSRS: ~7 milhões de bots banidos num ano (trecho); 6,2 milhões em 2026 (trecho) | [61][63] A; [70][71][72] B |
| Albion Online | Banimento de compradores e vendedores; taxa na compra de ouro (testada e zerada) | 604 contas compradoras de prata de terceiros (c. 2020); ~40 mil contas desde o servidor East (2023) | [33][34] B; [30][31] B |
| Lineage II / Lineage | Banimento; ação policial em casos de roubo com bots e de farm organizado | Japão, 2005: estudante preso por usar bots para roubar jogadores e revender itens; a NCsoft chamou os bots de seu maior problema. Coreia: polícia ligou um grupo de farm de ouro com bots em jogos como Lineage a um órgão norte-coreano (a Coreia do Norte negou) | [108][109] B |
| Tibia | BattlEye por mundo (2017); Coins transferíveis só após até 6 meses para certos pagamentos (antifraude) | Mais de 40 mundos protegidos em set/2017; só 2 sem proteção no fim de 2017 | [39] C; [38] C |
| Lineage Classic (2026) | Ondas de restrição; "Clean Campaign" com NPC guarda que rastreia suspeitos e evento que premia denúncia | 15 ondas e mais de 1,38 milhão de contas restritas; bots contornam assinando, pedindo reembolso e voltando com outra conta | [51] B |
| Silkroad Online | Detector de bots com suspensão crescente (7 dias, depois 14) | Sem número público encontrado | [77] B |
| New World (2021) | Desligou toda transferência de riqueza (comércio, mercado, tesouro de guilda); banimento; remoção de ouro | Comércio religado após o patch 1.0.5; a correção criou outro dupe | [78] B |
| Diablo II / IV | D2: silêncio público por ~1 ano, depois exclusão de itens com atributos ilegais (2002); D4: comércio desligado 3 vezes em um ano | Stone of Jordan usada como moeda e muito duplicada | [81][82] B |
| Guild Wars 2 (2012) | Correção do vendedor de karma; tratamento do exploit | 1,46 milhão de compras por 4.862 jogadores (média de 300 armas cada) | [59] A |

### 2e. Mecanismos de retenção e de catch-up

| Mecanismo | Jogos | O que se sabe | Fonte / grau |
|---|---|---|---|
| Ligas/temporadas com personagem novo | Path of Exile (ligas temporárias; duração de ~3 a 4 meses só em trecho, ver seção 7), OSRS Leagues | Retorno periódico com economia zerada; número de retenção não publicado | [73] B |
| Servidor "fresh start" | WoW Classic (Wrath, 2022: sem impulso nem transferência por 90 dias), OSRS FSW (19/10/2022–18/04/2023, progresso migra depois), Albion East (mar/2023) e Europe (29/04/2024) | Economia nova; a recepção dos FSW foi mista (imprensa) | [27][73][35][36] |
| Fusão de mundos vazios | Tibia (2014, 2023, 2024, 2025), WoW (reinos), New World | Regras de casa e guilda são a parte difícil (só relato C) | [42] B |
| Catch-up de equipamento | WoW Dragonflight: desconto de upgrade para alcançar o nível do personagem principal e fim do teto semanal de Valor/Conquista (9.2.5) | A Blizzard diz explicitamente que o desconto não leva acima do principal | [25] A; [26] B |
| Conselho de jogadores / votação | EVE CSM (2008), OSRS polls (2013→) | Dá voz; participação baixa (6% dos ativos no OSRS; 11,08% → 8,61% nas duas primeiras CSM) | [12][13][64] |
| Proteção por zona e consentimento | UO Trammel (2000), Albion zonas azul/amarela | UO: a população dobrou e a evasão caiu (Koster) | [83][84] |
| Evento de "momento mágico" | EVE: alerta para moderadores quando o novato perde a primeira nave (2019) | A CCP trata a primeira perda como ponto de decisão de ficar ou sair (trecho) | [18] B |
| Antirretenção: diferença de poder comprada | Lineage Classic (encantamento pago com Adena barata), BDO (Cron) | Queixas registradas; sem número de evasão | [51][54] B |
| Antirretenção: economia quebrada | UO (acúmulo, dupes), New World (dupes de 2021) | Koster: economia quebrada "sem dúvida" afasta jogadores, sem número. New World caiu ~57% em menos de um mês, e a causa não foi isolada | [85] A; [80] B |

---

## 3. Método

### 3a. Balanço de torneiras e sumidouros (o que medir, com que frequência, sinais de inflação)

Base conceitual: modelo "faucet-drain", formalizado para o UO por Simpson (1999, apresentado em 2000) [86]. O livro de Lehdonvirta e Castronova (MIT Press, 2014) [88] e a palestra de Lehdonvirta na GDC de 2013 tratam do mesmo modelo (a palestra fala em "sinks, sources") [90]; li só o trecho dos dois. A GDC também tem uma palestra que cataloga seis sumidouros de moeda e onze de itens [91] (li só a descrição). Para o objetivo da economia, Castronova (2001) mostrou que uma economia virtual pode ser medida com as ferramentas da economia real (PIB per capita de Norrath) [87].

**O que medir (cada item com o precedente que o justifica):**

| Medida | Como | Por quê / precedente |
|---|---|---|
| Massa monetária ativa | Soma da moeda em contas ativas, separando "entrou por conta voltando" de "saiu por conta inativa ou banida" | A EVE separa o "Active ISK Delta" das torneiras e sumidouros porque banimentos e retornos distorcem a leitura [2] |
| Torneiras por origem | Moeda criada por tipo: monstro, missão, venda a NPC, evento, seguro ou compensação | A maior torneira da EVE era a recompensa por NPC [1]; no Albion, o Mercado Negro também é torneira [29] |
| Sumidouros por tipo | Moeda destruída: taxas, reparo, aprimoramento, entrada de evento, imposto de castelo **se não for repassado a jogador** | Imposto repassado ao dono do castelo é transferência, não sumidouro (aplicação do conceito de [1]; Hipótese para o caso do castelo) |
| Sumidouros de itens | Itens destruídos por falha de aprimoramento, PvP, desgaste, venda a NPC | Sem eles, o acúmulo pesa até no servidor: o UO registrou um jogador com mais de 10 mil camisas iguais [86] |
| Índice de preços | Cesta fixa de itens comuns (matérias, joias, consumíveis) e seu preço mediano | Índices de minério e de módulo da EVE [2]; índice de itens do New World [79] |
| Moeda ganha por jogador por hora ou dia | Mediana por faixa de nível | Black Desert usou esse número (5–6x de 2019 a 2023) para justificar o aumento do preço da Pedra Cron [54] |
| Concentração de riqueza | Índice de Gini da moeda e do valor dos itens | New World usa Gini de 0 a 100 [79] |
| Velocidade | Moeda que troca de mão por período | Jogadores da EVE notaram a queda de velocidade em 2026 (relato C) [2] |
| Câmbio com dinheiro real | Preço do token, do Premium ou da moeda paga em moeda do jogo; preço de vendedores externos (observado, nunca usado) | Prata por ano de Premium no Albion (relato C); Token do WoW [24] |
| Anomalias | Picos de geração de moeda ou de pontos por conta ou por sistema | O exploit de FW da EVE apareceu como pico de LP de 2 semanas [8]; o de karma do GW2, como 1,46 milhão de compras [59] |

**Frequência (prática observada):** EVE publicava relatório trimestral desde 2007 [4] e hoje publica mensal, com dados brutos [2]. GW2 e New World publicaram análises pontuais [59][79]. A detecção de exploit e dupe exige monitoramento diário de anomalias: os casos da EVE foram descobertos por relato de jogador e por picos nos dados [8][7]. **Hipótese**: num servidor pequeno, um painel diário automatizado e uma revisão semanal humana reproduzem essa prática com pouco custo.

**Sinais de inflação (Confirmado como sinais usados por estúdios):**
- Moeda ganha por jogador por dia subindo mais que o índice de preços (BDO) [54].
- Preço em moeda do jogo do token, do Premium ou do item de referência subindo (WoW Token, prata do Albion) [24].
- Itens de "referência" passando a servir de moeda (Stone of Jordan no Diablo II [81]; joias no MU: **Hipótese**, grau C).
- Sumidouro que não tira moeda e só alarga a margem de intermediários: a taxa de ouro do Albion foi zerada por isso [31].
- Dados de dupe: massa monetária ou estoque de um item crescendo sem torneira correspondente [7].

### 3b. Escala para classificar um item de loja por grau de pay-to-win

Não existe escala padrão do setor. A escala abaixo é uma **proposta de método de classificação (Hipótese)**, montada a partir de quatro critérios publicados. Ela serve para avaliar, não diz o que vender.
- O'Brien/ArenaNet: pode vender visual, serviço de conta e conveniência que poupa tempo; nunca vantagem injusta de quem paga sobre quem joga [58].
- Shokrizade: o item é P2W quando o pagante "supera" o tempo ou o progresso que o jogo exige [106].
- Bycer: há pressão para gastar? Há vantagem exclusiva? O não pagante progride em ritmo comparável? [105]
- Estudo de 2021 no Journal of Business Ethics: 35 técnicas de monetização em 8 domínios, incluindo pay-to-win (li só o trecho) [107].

| Nível | Descrição | Exemplos documentados | Reação documentada |
|---|---|---|---|
| 0 | Cosmético sem efeito de jogo e **não negociável** por moeda do jogo | Cosméticos do PoE [74]; vaidade do Albion [28] | Aceito; PoE se sustenta assim (palavra do estúdio) |
| 1 | Serviço de conta (nome, aparência, transferência) | GW2 [58] | Aceito nas fontes lidas |
| 2 | Conveniência que não altera poder, mas toca a economia (espaço, armazenamento, taxa menor no mercado) | Abas de baú do PoE [75]; Value Pack do BDO, que reduz o imposto do mercado [57] | Dividida: "opcional, mas necessária" (PoE, C) |
| 3 | Acelerador de tempo (XP, drop, buffs) | L2 Store pós-F2P [47]; RS3 com XP direto [67] | RS3: removido após voto de 120 mil (2025) |
| 4 | **Mitigação de risco**: protege da perda (aprimoramento, morte) ou aumenta a chance | Talismã de Montagem do Caos e talismã de +10% do MU [43][44]; Pedras Cron e Valks do BDO [55] | BDO: acusação recorrente de P2W; MU: não encontrada |
| 5 | Poder direto ou **chance paga de poder** (sorteio de atributo, caixa com equipamento) | Cubes do MapleStory [98] | Protestos, multa e regulação (Coreia) |

Agravantes que sobem um nível (Hipótese, com base nos casos):
- **Item de loja vendável por moeda do jogo**: transforma qualquer nível em compra indireta de moeda. Foi o gatilho dos protestos do BDO em 2016 [56]. Os tokens fazem o mesmo, mas de forma declarada [5][20].
- **Aleatoriedade paga**: além da percepção, cai no alcance de leis de caixa de recompensa (Brasil art. 20 [102]; PEGI 16 [101]; Coreia [97]).
- **Efeito direto em PvP**, num jogo cuja finalidade declarada é o PvP. Os casos do levantamento sugerem que a tolerância é menor, mas não achei estudo que meça isso (Hipótese).

### 3c. Métricas de retenção (definições)

| Métrica | Definição | Fonte / observação |
|---|---|---|
| Retenção D1 / D7 / D30 | % de um grupo de jogadores novos de um mesmo dia (dia 0) que volta a jogar no dia 1, 7 e 30 | GameAnalytics [104] (B). Referências de mediana (D1 ~22%, D7 ~4%, D30 ~0,7% em 2026) são de **mobile** e não servem de meta para MMO de PC |
| DAU / MAU | Usuários únicos ativos no dia e no mês; a razão DAU/MAU é a "aderência" (stickiness) | [104] B |
| Churn (evasão) | Jogadores perdidos no período ÷ jogadores no início do período | [104] B |
| Pico de concorrência (PCU/CCU) | Máximo de jogadores conectados ao mesmo tempo | Usado por imprensa e estúdios: New World 913 mil no lançamento [80]; Lineage Classic 180 mil [52] |
| Retenção por evento-gatilho | Retenção de quem passou por um evento (primeira morte para jogador, entrada em guilda) comparada à de quem não passou | Usada pela CCP (primeira perda de nave como "momento mágico") [18]; os números de 2015 circulam só em fórum, sem fonte primária [19] |

---

## 4. Operação ao vivo e comunidade

### 4a. Cadência e comunicação de mudanças

- **Votação vinculante (OSRS):** conteúdo só entra com supermaioria; o corte caiu de 75% para 70% em 27/10/2022 porque só cerca de 6% dos ativos votavam [64]. O regulamento atual ("polling charter") diz que uma pesquisa passa com mais de 70% [65]. Em palestra na GDC, a Jagex contou que, no RuneScape, mais de um terço do conteúdo desde 2013 saiu de votação, e que jogadores nem sempre entendiam a intenção do recurso votado [92]. Confirmado (trecho).
- **Votação que mudou monetização:** RS3 2024–25. A Jagex abriu consulta, fez um teste de uma semana sem as compras do Treasure Hunter (jul/2025, trecho), pôs um mínimo de 100 mil votos e removeu o sistema em 19/01/2026 [67][68]. O CEO não divulgou números da pesquisa, por serem "comercialmente sensíveis" [68].
- **Mudança sem aviso gera revolta:** o Token chegou ao WoW Classic com manchete de "sem aviso" (GameSpot, trecho) [23]. **Hipótese**: parte da revolta veio da forma, não só do conteúdo.
- **Mudança econômica gradual e medida:** o Albion reduziu a taxa de compra de ouro em passos (30% → 10% → 0%) "para evitar choque de mercado" e medir cada passo [30][31]. Confirmado.
- **Aviso de instabilidade antes de expansão:** o economista do GW2 avisou publicamente que a expansão de 2015 traria instabilidade em vários mercados [110]. Confirmado (trecho).

### 4b. Gestão de incidentes (exploit, dupe, queda)

| Etapa | Prática observada | Casos |
|---|---|---|
| Conter | Desligar o canal de transferência (comércio, mercado, correio, tesouro de guilda) | New World 2021 [78]; Diablo IV [82] |
| Medir | Banco de dados anterior ao exploit como base de comparação | EVE 2008: backup de cerca de 1 semana antes da revelação [7] |
| Remover | Tirar o ganho e devolver o investido a quem reportou; banir quem duplicou e quem lavou | EVE FW 2012 [8]; EVE POS 2008 [7] |
| Comunicar | Publicar números do incidente e punições | EVE 2009 (134 banidos, valor estimado) [7] |
| Prevenir | Corrigir a regra explorável e premiar quem reporta | EVE "PLEX for Snitches" [8] |
| Antipadrão | Ficar em silêncio público por meses | Diablo II, ~1 ano sem comunicação [81] |
| Antipadrão | A correção abre outro exploit | New World 1.0.5 [78] |

### 4c. Punição e apelação

- **Graduação**: Silkroad usava 7 dias na primeira detecção de bot e 14 dias na seguinte [77]. A EVE baniu na hora quem duplicou [7]. Confirmado.
- **Comprador × vendedor de moeda**: a EVE não banía compradores em 2009 [6]. O OSRS passou a banir o comprador já na primeira infração, com confisco (set/2025) [72]. O Albion baniu 604 contas compradoras citando os termos de uso [33]. Confirmado.
- **Taxa de erro**: a busca atribuiu à Jagex o número de 38 banimentos errados contra ~67 mil por semana em 2024, mas não abri a fonte (ver seção 7).
- **Bots que usam a denúncia como arma**: há relato de bots de PvP no OSRS denunciando em massa quem os mata (imprensa, trecho). Hipótese de risco para jogos de PvP aberto.

### 4d. Moderação, conselhos e transparência

- **CSM da EVE (2008)**: conselho só consultivo, eleito por voto ranqueado; funcionários não votam [12]. Participação de 11,08% na primeira eleição e 8,61% na segunda [13]. Limite de três mandatos desde a CSM 15 (trecho) [12].
- **Relatórios públicos**: economista na EVE (2007–2014) com relatório trimestral [3][4]. Hoje a EVE publica MER mensal com dados brutos para download [2].
- **Roteiro público**: a Jagex prometeu um "Integrity Roadmap" de um ano junto com a remoção do Treasure Hunter [67].

### 4e. Riscos de servidor competitivo pequeno: favorecimento, equipe que joga, corrupção (casos)

| Caso | O que aconteceu | Resposta | Fonte / grau |
|---|---|---|---|
| EVE "T20" (fev/2007) | Desenvolvedor deu 10 plantas originais de T2 à corporação da própria aliança | Admissão pública; personagens apagados; demissão não confirmada pelas fontes; criação de unidade de Assuntos Internos e auditoria das contas de funcionários | [9] A (trecho); [10] B; [11] A |
| EVE (mai/2007) | Novas acusações de favorecimento | A unidade interna investigou e publicou: três acusações falsas, um voluntário dispensado. A CCP diz que a equipe **precisa** jogar no servidor real, "com bom senso" | [11] A |
| EVE CSM (mar/2012) | Presidente do conselho incentivou em palco o assédio a um jogador vulnerável | Banimento de 30 dias; renúncia à presidência; revisão do processo de palestras | [14] B |
| OSRS "Mod Jed" (2018) | Membro da equipe usou privilégios de moderador para tirar ouro e itens de contas de jogadores (~US$ 400 mil) | Demitido; itens devolvidos; preso em 2019; condenado a pena suspensa; ganhou ação trabalhista por demissão indevida (processo) | [69] B |
| Lineage Classic (2026) | Jogadores suspeitam que a empresa evita punir bots para proteger receita | "Clean Campaign" e evento de denúncia | [51] B |
| UO / EVE | Coincidência entre quem joga e quem decide | Assuntos Internos e regras de conduta da equipe | [11] A |

Padrão observado (Confirmado nos casos acima): a acusação de favorecimento surge mesmo quando é falsa (EVE, mai/2007). A resposta que preservou a confiança foi investigar e **publicar o resultado**. **Hipótese** para servidor pequeno: com equipe pequena, quem joga e quem administra tendem a ser as mesmas pessoas, e a separação precisa ser visível (registro de ações de GM, contas de equipe identificadas).

### 4f. Proteção de iniciantes e funil de entrada (resumo econômico; detalhes em 02)

- UO: o PvP sem freio afastava "mais de 70%" dos novatos (Walton); com o Trammel, a população "mais ou menos dobrou" e a evasão caiu muito (Koster) [83][84]. Só ~5% dos que tinham saído voltaram [84].
- Funil econômico: em todos os jogos com transferência entre jogadores, a conta nova é o canal preferido de bots e RMT. Exemplos: bloqueio de transferência de Tibia Coins por até 6 meses em certos pagamentos [38]; bloqueio de impulso e de transferência por 90 dias nos reinos novos do Classic [27]; assinatura e reembolso usados para burlar banimentos no Lineage Classic [51]. Confirmado.
- Albion: zonas azuis (PvP desligado) e amarelas (derrota sem perda total) para o começo; dados de retenção não publicados (guias, C).

---

## 5. Padrões e antipadrões

### Padrões

| Padrão | Jogos que demonstram | Fontes |
|---|---|---|
| Classificar cada mecânica como torneira, transferência ou sumidouro antes de ajustar | EVE (destruição de nave não é sumidouro de ISK), New World (lista de torneiras e sumidouros) | [1][79] |
| Ter alguém dono da economia e publicar dados com periodicidade | EVE (economista desde 2007, QEN e MER) | [3][4][2] |
| Ajustar taxas em passos e medir o efeito antes do próximo passo | Albion (taxa de ouro 30→10→0, 2023) | [30][31] |
| Sumidouro proporcional ao volume, com teto | OSRS (taxa de 1–2% no GE com teto de 5 milhões, isenção abaixo de 100) | [66] |
| Sumidouro que compra e apaga itens caros | OSRS (item sink) | [66] |
| Canal oficial de troca dinheiro↔moeda para tirar mercado de terceiros | EVE PLEX, WoW Token, GW2 gemas, OSRS Bonds, Tibia Coins | [5][20][58][63][38] |
| Conter primeiro (desligar o comércio), medir com backup e só depois punir e devolver | EVE 2008, New World 2021 | [7][78] |
| Premiar quem reporta exploit e punir quem o usa antes de reportar | EVE FW 2012 | [8] |
| Separar a equipe do jogo com unidade interna e auditoria publicada | EVE 2007 | [11] |
| Servidor novo com regras anti-atalho (sem transferência nem impulso) | WoW Classic 2022 | [27] |
| Catch-up que ajuda o atrasado sem passar o veterano | WoW Dragonflight | [25] |
| Monetização separada da mecânica | PoE, GW2 (princípio declarado) | [74][58] |

### Antipadrões

| Antipadrão | Jogos que demonstram | Fontes |
|---|---|---|
| Vender proteção ou chance de aprimoramento em jogo de equipamento valioso | MU (talismãs desde 2009), BDO (Cron/Valks), MapleStory (Cubes) | [43][55][98] |
| Mudar probabilidade paga sem avisar | MapleStory (2010–2021) | [98][99] |
| Deixar item da loja virar moeda do jogo sem declarar isso como token | BDO 2016 | [56] |
| Introduzir monetização em servidor "clássico" sem diálogo prévio | WoW Classic 2023 | [22][23] |
| Vaidade cara + percepção de descaso na mesma expansão | EVE Incarna 2011 | [15][16][17] |
| Restrição de troca tão dura que a comunidade a derruba | RuneScape 2007–2011 | [61][62] |
| Taxa que só alarga a margem do intermediário | Albion 2023 (reconhecido e revertido) | [31] |
| Silêncio público diante de dupe | Diablo II | [81] |
| Economia sem sumidouro de itens: acúmulo e bug de clonagem | UO 1997–98 | [86] |
| Sorteio de raridade como moeda (o item mais duplicado vira dinheiro) | Diablo II (Stone of Jordan) | [81] |
| Equipe com poder sem fiscalização | EVE T20 (2007), OSRS Mod Jed (2018) | [9][10][69] |
| Bots tolerados num jogo de assinatura, por suspeita de proteção de receita | Lineage Classic 2026 (percepção) | [51] |

---

## 6. Perguntas que um projeto pequeno, independente e focado em PvP precisa responder

Sem proposta de modelo, preço ou regra. São perguntas para o proprietário decidir, com a métrica que as acompanha.

### Antes de abrir um servidor público

**Economia**
1. Qual é a lista completa de torneiras e sumidouros de moeda e de itens, e o que é só transferência? O imposto de castelo destrói moeda ou vai para o dono? O baú com taxa e a perda de moeda na morte destroem ou transferem? [1]
2. Qual é o alvo de inflação aceitável, e qual cesta de itens define o índice de preços? [2][79]
3. A falha de aprimoramento (+0 a +15) é o principal sumidouro de itens? Quantos itens de cada faixa o servidor consegue destruir por semana sem frustrar o jogador? [54]
4. Se as joias forem usadas como moeda de fato, o projeto vai medi-las como moeda (estoque, câmbio implícito)? Hoje isso aparece só em relato e em prática de servidores privados, grau C [46].
5. Sem casa de leilão, como o projeto vai saber o preço real? Vai registrar as trocas diretas e as vendas da loja pessoal? [2b]
6. Que concentração de riqueza (Gini) e de castelo (mesma guilda por N ciclos) seria considerada alarmante? [79]

**Integridade**
7. Qual é o plano de contenção de um dupe: que botão desliga troca, loja pessoal e baú, quem o aciona e com que backup? [7][78]
8. Como cada transação entre jogadores fica registrada, para permitir remover o ganho de forma seletiva? [7][8]
9. A conta nova terá alguma limitação de transferência? Bots e RMT entram por conta nova em todos os casos levantados [38][27][51].
10. Qual é a política para o comprador de moeda (advertência, banimento, confisco) e quem decide em caso de dúvida? [6][72]
11. Haverá recompensa para quem reporta exploit, e punição para quem usa antes de reportar? [8]

**Equipe e comunidade**
12. A equipe joga no servidor público? Se sim, com que identificação, que registro das ações de GM e que auditoria? [11]
13. Quem investiga uma acusação de favorecimento, e o resultado será publicado? [9][11]
14. Haverá um canal formal de jogadores (conselho, votação)? Com que limite de poder, e o que fazer com participação baixa (6% a 11% nos casos levantados)? [12][13][64]
15. Que mudanças exigem aviso antes, e com quanta antecedência? [23][30]

**Retenção e entrada**
16. Qual é a definição de "jogador ativo" e de "novo jogador" para calcular D1, D7, D30 e DAU/MAU? [104]
17. Quanto da retenção de novatos o projeto aceita perder para o PvP aberto? Que medida mostra isso (retenção de quem morreu para jogador nos primeiros N dias contra a de quem não morreu)? [83][18]
18. Há plano de servidor novo e de fusão? Com que critério de população, e o que acontece com castelo, guilda e baú numa fusão? [42][27]

### Antes de definir monetização

19. Que itens da escala da seção 3b o proprietário considera inaceitáveis num jogo cuja finalidade é o PvP?
20. Algum item pago poderá virar moeda do jogo (venda ou troca entre jogadores)? Se sim, isso é um token declarado ou um efeito colateral? [56][5]
21. Haverá qualquer elemento aleatório pago? Se sim: como fica a classificação indicativa no Brasil e o art. 20 da Lei 15.211/2025? A proteção ou a chance de aprimoramento paga cabe na definição legal de "vantagens aleatórias"? E o PEGI 16 em caso de distribuição na Europa? **Levar a advogado.** [102][101][103]
22. A probabilidade de cada aprimoramento será publicada, e como se garante que ela não mude sem aviso? [97][98]
23. Haverá venda a menores? Há verificação de idade? A FTC puniu a HoYoverse por vender caixas a menores de 16 sem consentimento dos pais [100]; o MJSP pediu fiscalização de jogos sem verificação de idade [103].
24. Como medir o efeito de uma mudança de monetização na população, antes e depois? (A Jagex não publicou o impacto da remoção do Treasure Hunter [67]; a CCP publicou demissões, não números de assinatura [15][16].)

### Métricas a observar desde o primeiro dia (a lista vem dos precedentes; a escolha é do proprietário)

| Métrica | Frequência observada nos precedentes |
|---|---|
| Massa monetária ativa, torneiras e sumidouros por tipo | Diária (painel) e mensal (relatório), como no MER da EVE [2] |
| Índice de preços de uma cesta fixa | Mensal [2] |
| Moeda ganha por jogador por dia, por faixa de nível | Comparação ano a ano (BDO) [54] |
| Itens destruídos por aprimoramento, por faixa (+N) | Hipótese: semanal |
| Gini da riqueza e posse de castelo por guilda ao longo do tempo | [79] e pesquisa 01 |
| Contas novas com transferências acima do normal | Contínua [38][51] |
| D1/D7/D30, DAU/MAU, churn, pico de concorrência | Diária/semanal [104] |
| Retenção de novatos mortos por jogadores × não mortos | Hipótese baseada no uso da CCP [18][19] |
| Denúncias, banimentos, apelações e banimentos revertidos | Semanal (a Jagex publicou taxa de erro, ver seção 7) |

---

## 7. O que não foi possível confirmar

1. **MU Online: "joias como moeda de fato" e inflação de Zen.** Não encontrei fonte oficial nem imprensa especializada. Há só relato e preço fixo de joia no NPC num servidor privado (C) [46]. Hipótese.
2. **MU: reação da comunidade ao Talismã de Montagem do Caos** e números de receita da loja. Não encontrado.
3. **Imposto do mercado central do Black Desert sem Value Pack.** Achei só o multiplicador de ~0,845 com Value Pack, num cálculo de jogador (C). Não confirmei o valor sem o pacote.
4. **Taxas atuais do Albion (2,5% / 4% / 8%).** Fonte só de guia (C); verificar no jogo.
5. **Albion: relatórios econômicos periódicos públicos.** Não encontrado; há só posts de desenvolvedor e a palestra da GDC de 2017 [37], que li só pela descrição.
6. **EVE: dados de 2015 de retenção de novatos mortos** (85,5% / 13,5% / 1% circulam em fórum) [19]. Sem fonte primária; a própria interpretação é disputada.
7. **Jagex: 38 banimentos errados contra ~67 mil por semana (2024)**, atribuído a um blog "Bots, Bans and Appeals: An Update". A URL não foi obtida.
8. **WoW: declaração oficial sobre a inflação de ouro e o efeito do Token.** Achei só a frase do fórum (trecho) e a imprensa.
9. **Lineage II Classic NA: ano de lançamento** (outubro, provavelmente 2019) e se havia loja desde o início. Não confirmado.
10. **Monoclegate**: preço do monóculo, frase "greed is good" e número oficial de assinantes perdidos. Só a estimativa de 8% da imprensa.
11. **Receita ou população antes e depois de mudanças de monetização**: nenhum estúdio do levantamento publicou números (CCP, Jagex, Pearl Abyss). O "+800%" do Lineage II F2P é dado da empresa sem base informada [48].
12. **Silkroad e Metin2**: não encontrei fonte primária sobre escala de bots ou reação à loja. Ficam só como casos de alerta citados.
13. **Tibia**: data exata do Market (teaser fala na atualização de inverno de 2011, C) e números de banimento do BattlEye. O site oficial bloqueou o acesso (403).
14. **Efeito do Trammel isolado do resto do UO**: os números de Koster e Walton são declarações de memória, sem série publicada.
15. **Estudo sobre o efeito comportamental do aprimoramento com falha** (apostas, evasão). Não encontrei pesquisa que meça isso; só o estudo de caso do MapleStory (DiGRA) e o texto da Universidade de Tampere sobre o protesto, ambos lidos só pelo trecho.
16. **Alcance do art. 20 da Lei 15.211/2025 sobre aprimoramento pago com chance.** É questão jurídica e não foi avaliada. Uma fonte universitária (UFJF) diverge da imprensa sobre a lei proibir ou só exigir transparência; o texto da lei (lido) usa "vedadas".
17. **PEGI: reclassificação de jogos já lançados** (out/2026). Só uma fonte fraca; não confirmado.
18. **OSRS: ~8 trilhões de ouro removidos em abril de 2026 por banimentos.** Apareceu num trecho de busca sem fonte identificada.
19. **Path of Exile: duração das ligas** (3 meses segundo um wiki, 4 meses numa entrevista antiga). Visto só em trecho, sem URL confirmada.
20. **Albion: banimentos de 2017** (250 três dias após o lançamento, mais de 800 na semana seguinte) e a declaração de não banir quem "só aceitou" prata. Visto em trecho sem fonte identificada.
21. **WoW "inerentemente inflacionário"**: a frase aparece num tópico do fórum oficial, mas não confirmei se o autor é da Blizzard.

---

## 8. Bibliografia

Acesso de todas: 2026-12-09. Coluna "Lida": **sim** = página aberta e lida; **trecho** = só o trecho exibido pela busca.

| Nº | Título | Autor / organização | URL | Época / versão | Grau | Lida | Usada para |
|---|---|---|---|---|---|---|---|
| 1 | EVE Evolved: ISK sinks and faucets | Brendan Drain / Engadget | https://www.engadget.com/2010-10-24-eve-evolved-isk-sinks-and-faucets.html | EVE 2010 | B | sim | Torneiras e sumidouros; destruição não é sumidouro de ISK |
| 2 | Monthly Economic Report – August 2026 | CCP_Bee / CCP (fórum oficial) | https://forums.eveonline.com/t/monthly-economic-report-august-2026/517992 | EVE 2026 | A (post) / C (respostas) | sim | Formato do MER, índices, Active ISK Delta |
| 3 | Move over, Greenspan | CCP Dr. EyjoG | https://www.eveonline.com/news/view/move-over-greenspan | EVE 2007 | A | sim | Contratação do economista |
| 4 | EVE Online's first quarterly economic newsletter | Engadget | https://www.engadget.com/2007/11/14/eve-online-s-first-quarterly-economic-newsletter-available-for-d/ | EVE 2007 | B | trecho | Primeiro QEN |
| 5 | The Way of the PLEX | CCP GM Grimmi | https://www.eveonline.com/article/the-way-of-the-plex | EVE 2008–09 | A | sim | Origem e objetivo do PLEX |
| 6 | Unholy Rage | CCP GM Grimmi | https://www.eveonline.com/news/view/unholy-rage | EVE 2009 | A | sim | 6.200 contas banidas, 2%, CPU −30% |
| 7 | CCP Games releases findings on EVE starbase exploit investigation | Engadget | https://www.engadget.com/2009/02/10/ccp-games-releases-findings-on-eve-starbase-exploit-investigatio/ | EVE 2008–09 | B | sim | Dupe de 6,7–12 tri ISK, 134 banidos |
| 8 | The FW Exploit 2012 (or: How I learned about FOREX) | CCP Sreegs | https://www.eveonline.com/article/the-fw-exploit-2012 | EVE 2012 | A | sim | Remoção de ganho, PLEX for Snitches |
| 9 | On Recent Allegations | CCP | https://www.eveonline.com/news/view/on-recent-allegations | EVE 2007 | A | trecho | Caso T20 |
| 10 | EVE Online Dev Responds to Accusations, Admits Fault | Shacknews | https://shacknews.com/article/45686/eve-online-dev-responds-to | EVE 2007 | B | trecho | Caso T20 |
| 11 | IA investigation update: Three investigations concluded | CCP Arkanon | https://www.eveonline.com/article/ia-investigation-update-three-investigations-concluded | EVE 2007 | A | sim | Assuntos Internos, equipe que joga |
| 12 | The Council of Stellar Management / What is this CSM anyway? | CCP | https://www.eveonline.com/news/view/the-council-of-stellar-management-1 | EVE 2008→ | A | trecho | Estrutura da CSM, limite de mandatos |
| 13 | Election results from EVE Online's second CSM | Engadget | https://www.engadget.com/2008/11/24/election-results-from-eve-onlines-second-council-of-stellar-man/ | EVE 2008 | B | trecho | Participação de 11,08% e 8,61% |
| 14 | The Mittani gets hit with ban and resigns | Engadget | https://www.engadget.com/2012-03-28-the-mittani-gets-hit-with-ban-and-resigns-in-wake-of-eve-online.html | EVE 2012 | B | trecho | Caso do conselho |
| 15 | A letter to the followers of EVE | CCP (Hilmar Pétursson) | https://www.eveonline.com/de/news/view/a-letter-to-the-followers-of-eve | EVE 2011 | A | trecho | Incarna, carta do CEO |
| 16 | EVE Online developer CCP lays off 20% of staff | GamesRadar | https://gamesradar.com/eve-online-developer-ccp-lays-20-staff | 2011 | B | trecho | Demissões |
| 17 | Tag Monoclegate | Engadget | https://www.engadget.com/tag/Monoclegate/ | 2011 | B | trecho | Estimativa de 8% de saída |
| 18 | EVE Online to implement grief counselling when new players lose their first ship | PC Gamer | https://pcgamer.com/eve-online-to-implement-grief-counselling-when-new-players-lose-their-first-ship | EVE 2019 | B | trecho | "Momento mágico" da primeira perda |
| 19 | Discussão dos dados de retenção de 2015 (fórum) | Jogadores / fórum EVE | https://forums-archive.eveonline.com/topic/490367/8/ | EVE 2015 | C | trecho | Números contestados de retenção |
| 20 | Introducing the WoW Token | Blizzard | https://worldofwarcraft.blizzard.com/en-us/news/18141101/introducing-the-wow-token | WoW 2015 | A | sim | Funcionamento e motivo do Token |
| 21 | Patch 6.1.2 | Warcraft Wiki | https://warcraft.wiki.gg/wiki/Patch_6.1.2 | WoW 2015 | B | trecho | Data do patch |
| 22 | Thoughts on WoW Token in Wrath Classic | Blizzard (Kaivax) | https://us.forums.blizzard.com/en/wow/t/thoughts-on-wow-token-in-wrath-classic/1598255/1 | WoW Classic 2023 | A | sim | Escala de bots, justificativa |
| 23 | WoW Classic players furious at addition of controversial item | PC Gamer | https://www.pcgamer.com/wow-classic-players-furious-at-addition-of-controversial-item-blizzard-says-its-a-necessary-evil-in-the-unwinnable-war-against-bots-scammers-and-rmt-workshops | 2023 | B | trecho | Reação; título da GameSpot sobre "sem aviso" visto na mesma busca |
| 24 | WoW Token prices drop and stabilize after Brutosaur mount surge | Icy Veins | https://icy-veins.com/wow/news/wow-token-prices-drop-and-stabilize-after-brutosaur-mount-surge | WoW 2024 | B | trecho | Token × demanda de ouro; frase sobre inflação via busca |
| 25 | Developer Insights: New Upgrade System in Embers of Neltharion | Blizzard | https://worldofwarcraft.blizzard.com/news/23923485/ | WoW 10.1 (2023) | A | trecho | Catch-up sem passar o principal |
| 26 | WoW Conquest and Valor cap removal in 9.2.5 | Dexerto | https://dexerto.com/world-of-warcraft/wow-conquest-valor-cap-removal-9-2-5-big-boost-returning-players-1821116 | WoW 2022 | B | trecho | Fim do teto semanal |
| 27 | Wrath of the Lich King Fresh Start Realms Explained | Icy Veins | https://www.icy-veins.com/wotlk-classic/wrath-of-the-lich-king-fresh-start-realms-explained | WoW Classic 2022 | B | trecho | Reino novo, 90 dias sem impulso/transferência |
| 28 | The MMO Albion Online is officially going free to play next month | GamingOnLinux | https://www.gamingonlinux.com/2019/03/the-mmo-albion-online-is-officially-going-free-to-play-next-month | Albion 2019 | B | trecho | F2P, Premium + vaidade |
| 29 | Albion Online's new Black Market feature | GamingOnLinux | https://gamingonlinux.com/2017/06/albion-onlines-new-black-market-feature-is-sounding-really-interesting | Albion 2017 | B | sim | Mercado Negro |
| 30 | Gold market purchase fee adjustments | Eltharyon (Sandbox) via DevTrackers | https://devtrackers.gg/albion/p/10032c98-gold-market-purchase-fee-adjustments | Albion 2023 | B | sim | Taxa de 30% → 10% |
| 31 | Gold market purchase fee set to 0% | Eltharyon (Sandbox) via DevTrackers | https://devtrackers.gg/albion/p/5596ca00-gold-market-purchase-fee-set-to-0 | Albion 2023 | B | sim | Taxa zerada e por quê |
| 32 | Market flipping guide | Albion Online Grind | https://albiononlinegrind.com/guides/market-flipping-guide | Albion (atual) | C | trecho | Taxas 2,5/4/8% |
| 33 | Albion Online Bans Over 600 Accounts For Third-Party Currency Trading | MMOs.com | https://mmos.com/news/albion-online-bans-over-600-accounts-for-third-party-currency-trading | Albion c. 2020 | B | trecho | Banimento de compradores |
| 34 | Albion Online Reports Nearly 40,000 Accounts Banned Since East Launch | MMOs.com | https://mmos.com/news/albion-online-bans-nearly-40k-accounts | Albion 2023 | B | trecho | Escala de banimentos |
| 35 | Albion Online now launched in Europe and MENA (press release) | Sandbox Interactive via Game Developer | https://gamedeveloper.com/press-release/albion-online-now-launched-in-europe-and-mena | Albion 2024 | A | trecho | Servidor novo |
| 36 | Albion Online announces "Albion East" server (press release) | Sandbox Interactive via Game Developer | https://www.gamedeveloper.com/press-release/albion-online-announces-albion-east-server-for-the-asia-pacific-region | Albion 2023 | A | trecho | Servidor novo, todos iguais |
| 37 | Balancing the Economy for Albion | Matt Woodward / GDC Vault | https://gdcvault.com/play/1024070/Balancing-the-Economy-for-Albion | GDC 2017 | A | sim (só descrição) | Referência de método |
| 38 | Notícia de Tibia Coins (espelho de tibia.com) | TibiaVIP | https://tibiavip.app/home/news?id=4311 | Tibia 2015 | C | trecho | Coins transferíveis, "sem ouro novo" |
| 39 | Recapitulação de 2017 e BattlEye (espelho/Q&A) | TibiaQA / TibiaVIP | https://www.tibiaqa.com/18031/what-is-the-difference-between-green-and-yellow-battleye-marks-worlds | Tibia 2017 | C | trecho | BattlEye por mundo |
| 40 | Teaser do Market (fórum) | OTLand | https://otland.net/threads/good-bargains-ahead-cipsofts-winter-update-teaser-1.144822/ | Tibia 2011 | C | trecho | Taxa de 1% no lançamento |
| 41 | MMORPG breaks the taboo: allows players to sell their characters | MeinMMO | https://mein-mmo.de/en/mmorpg-breaks-the-taboo-allows-players-to-sell-their-characters-for-money,544744 | Tibia 2020 | B | trecho | Char Bazaar, 12% |
| 42 | Game World Merge | TibiaWiki (Fandom) | https://tibia.fandom.com/wiki/Game_World_Merge | Tibia 2014–2025 | B | trecho | Fusões de mundos |
| 43 | Limited Seeds and Talisman Sale On for 3 Days | Webzen | https://muonline.webzen.com/es/news/notices/all/424/limited-seeds-and-talisman-sale-on-for-3-days?page=241 | MU global 2009 | A | sim | Talismã de Montagem do Caos |
| 44 | Chaos Card Gold Renewal (Talisman of Luck) | Webzen | https://muonline.webzen.com/news/events/4817/chaos-card-gold-renewal | MU global (data não lida) | A | trecho | Talismã de +10% |
| 45 | MU Online | Wikipedia | https://en.wikipedia.org/wiki/MU_Online | MU 2001–2026 | B | sim | Datas, Zen, cerco |
| 46 | Ajuste de Venda de Jewels no NPC | servidor privado (MuOld) | https://muold.gitbook.io/guias/sobre/noticias/ajuste-de-venda-de-jewels-no-npc | prática de servidor privado | C | trecho | Joia com preço fixo no NPC |
| 47 | Lineage II Goddess of Destruction and Truly Free transition coming November 30th | Engadget | https://www.engadget.com/2011-11-14-lineage-ii-goddess-of-destruction-and-truly-free-transition-comi.html | L2 2011 | B | trecho | Passagem para F2P e loja |
| 48 | Lineage II sees 800% player increase since F2P move | VideoGamer | https://www.videogamer.com/news/lineage-ii-sees-800-player-increase-since-f2p-move | L2 2012 | B | trecho | Dado da empresa |
| 49 | EU Lineage 2 players can enjoy sub-based hardcore experience | MMOBomb | https://www.mmobomb.com/news/eu-lineage-2-players-can-enjoy-sub-based-hardcore-experience-lineage-2-classic | L2 Classic EU 2015 | B | sim | Classic por assinatura |
| 50 | Lineage 2 Classic brings back old-time MMOing in October | PC Gamer | https://www.pcgamer.com/lineage-2-classic-brings-back-old-time-mmoing-in-october | L2 Classic NA (ano não confirmado) | B | trecho | Classic NA F2P com loja |
| 51 | Under Siege by Bot Farms: Lineage Classic's Growing Crisis | Inven Global | https://www.invenglobal.com/articles/20251/under-siege-by-bot-farms-lineage-classics-growing-crisis | Lineage Classic 2026 | B | sim | 1,38 mi contas, efeitos na economia |
| 52 | 180,000 Concurrent Users for "Lineage Classic" | Asia Economy | https://www.asiae.co.kr/en/article/2026020915261771592 | 2026 | B | trecho (página recusou conexão) | Assinatura e pico |
| 53 | Lineage II/Items | StrategyWiki | https://strategywiki.org/wiki/Lineage_II/Items | L2 clássico | B | trecho | Encantamento seguro, cristalização |
| 54 | MMORPG Black Desert brings controversial change | MeinMMO | https://mein-mmo.de/en/mmorpg-black-desert-brings-controversial-change-will-be-more-pay-to-win-but-it-has-to-be-done,1034133 | BDO 2023 | B | sim | Inflação de 5–6x, Cron +50% |
| 55 | Black Desert's arguably pay-to-win enhancement items enter the game and cash shop | MassivelyOP | https://massivelyop.com/?p=182586 | BDO (c. 2017) | B | trecho | Cron/Valks na loja |
| 56 | Black Desert Online players protest 'pay-to-win' changes with in-game picket signs | PC Gamer | https://www.pcgamer.com/black-desert-online-players-protest-pay-to-win-changes-with-in-game-picket-signs | BDO 2016 | B | trecho | Protesto contra itens da loja vendidos por prata |
| 57 | BDO Central Market | Grumpy Green | https://grumpygreen.cricket/bdo-central-market/ | BDO | C | trecho | Faixas de preço |
| 58 | Mike O'Brien on Microtransactions in Guild Wars 2 | ArenaNet | https://guildwars2.com/news/mike-obrien-on-microtransactions-in-guild-wars-2 | GW2 2012 | A | sim | Princípio anti-P2W, câmbio gema↔ouro |
| 59 | John Smith on the State of the Guild Wars 2 Economy | ArenaNet | https://guildwars2.com/en/news/john-smith-on-the-state-of-the-guild-wars-2-economy/ | GW2 2012 | A | sim | Exploit de karma, risco de hiperinflação; aviso de 2015 via busca |
| 60 | Trading Post | Guild Wars 2 Wiki | https://wiki.guildwars2.com/wiki/TP | GW2 | B | trecho | Taxas de 5% + 10% |
| 61 | Wilderness and Free Trade Referendum | Jagex | https://secure.runescape.com/m=news/wilderness-and-free-trade-referendum | RS 2010–11 | A | trecho | Restrição e retorno da troca |
| 62 | RuneScape receives 1.2 million votes in referendum | Engadget | https://www.engadget.com/2011-01-17-runescape-receives-1-2-million-votes-in-referendum-to-restore-th.html | RS 2011 | B | trecho | Votos e resultado |
| 63 | Permanent F2P & Membership Bonds (poll) | Jagex | https://oldschool.runescape.com/polls/2015/1197 | OSRS 2015 | A | trecho | Bonds aprovados com 85,9% |
| 64 | Polls | Old School RuneScape Wiki | https://oldschool.runescape.wiki/w/Polls | OSRS 2013–2025 | B | trecho | 75% → 70%, participação de 6% |
| 65 | Polling charter | Jagex | https://osrs.runescape.com/polling-charter | OSRS atual | A | trecho | Regra de aprovação |
| 66 | Update: Grand Exchange Tax & Item Sink / Grand Exchange | Old School RuneScape Wiki | https://oldschool.runescape.wiki/w/Update:Grand_Exchange_Tax_%26_Item_Sink | OSRS 2021–2025 | B | trecho (403) | Taxa 1%→2%, item sink |
| 67 | The Players Have Spoken! Treasure Hunter to be removed January 19th | Jagex | https://www.jagex.com/news/the-players-have-spoken-runescape-treasure-hunter-microtransactions-to-be-removed-january-19th | RS3 2025 | A | sim | Votação e remoção |
| 68 | The Future of Player Value in RuneScape – A Message From Mod Pips | Jagex | https://rs.runescape.com/news/18312-the-future-of-player-value-in-runescape--a-message-from-mod-pips- | RS3 2024 | A | sim | Consulta, dados sigilosos; 42% e 86% via busca |
| 69 | Former Old School RuneScape dev sentenced for stealing $400k | PC Gamer | https://www.pcgamer.com/games/mmo/8-year-old-school-runescape-saga-comes-to-a-close-with-former-dev-sentenced-for-stealing-usd400k-in-gold-and-items-from-players/ | OSRS 2018–2026 | B | trecho | Caso Mod Jed |
| 70 | Old School RuneScape players revolt… devs say they banned 7 million bots last year | PC Gamer | https://www.pcgamer.com/old-school-runescape-players-revolt-after-new-big-money-owners-say-bots-are-fine-actually-devs-furiously-walk-it-back-and-say-they-banned-7-million-bots-last-year | OSRS (ano não lido) | B | trecho | Escala de bots |
| 71 | Old School RuneScape finally feels fair again as Jagex bans 6.2 million bots | Notebookcheck | https://www.notebookcheck.net/Old-School-RuneScape-finally-feels-fair-again-as-Jagex-bans-6-2-Million-bots.1313053.0.html | OSRS 2026 | B | trecho | 6,2 mi bots, ouro removido |
| 72 | Update: A Message about Real World Trading | Old School RuneScape Wiki | https://oldschool.runescape.wiki/w/Update%3AA_Message_about_Real_World_Trading | OSRS 2025 | B | trecho | Punição do comprador |
| 73 | Fresh Start Worlds | Old School RuneScape Wiki | https://oldschool.runescape.wiki/w/Fresh_Start_Worlds | OSRS 2022–23 | B | trecho | Servidor novo sazonal |
| 74 | The mechanics and ethics of free-to-play in Path of Exile | Christian Nutt / Game Developer | https://gamedeveloper.com/business/the-mechanics-and-ethics-of-free-to-play-in-i-path-of-exile-i- | PoE 2014 | B | sim | Monetização cosmética |
| 75 | Is Path of Exile Pay to Win? | Ginx (e fóruns citados) | https://www.ginx.tv/en/?p=45014 | PoE | B / C | trecho | Percepção sobre abas de baú |
| 76 | What Makes an Item Shop "Fair"? | Gameforge | https://gameforge.com/en-GB/games/mmorpg-with-fair-item-shop.html | Metin2 atual | A (afirmação da empresa) | trecho | Loja do Metin2 |
| 77 | Tag Silkroad Online | Engadget | https://www.engadget.com/tag/silkroad-online/ | Silkroad (data não lida) | B | trecho | Suspensão crescente |
| 78 | Amazon disables New World 'wealth transfers' to fight gold dupe exploit | PC Gamer | https://www.pcgamer.com/amazon-disables-new-world-wealth-transfers-to-fight-gold-dupe-exploit | New World 2021 | B | trecho | Contenção de dupe |
| 79 | Economy Balance Deep Dive | Amazon Games | https://www.newworld.com/en-gb/news/articles/economy-balance-deep-dive | New World 2023 | A | sim | Gini, índice de itens, torneiras e sumidouros |
| 80 | New World loses almost 60% of its players | Game World Observer | https://gameworldobserver.com/2021/10/28/new-world-loses-almost-60-of-its-players-but-still-remains-3rd-most-played-game-on-steam | 2021 | B | trecho | Pico e queda |
| 81 | Blizzard vs. Hacked Items | Diablo Wiki | https://diablo2.diablowiki.net/Blizzard_vs._Hacked_Items | Diablo II 2000–02 | B | trecho | Dupe, SoJ como moeda |
| 82 | Blizzard shuts down all Diablo 4 trading after a Season 5 dupe exploit | GamesRadar | https://gamesradar.com/games/diablo/blizzard-slams-the-emergency-button-shuts-down-all-diablo-4-trading-after-a-season-5-dupe-exploit-lights-the-economy-on-fire | Diablo IV 2024 | B | trecho | Comércio desligado |
| 83 | UO postmortem from GDC2018 | Raph Koster | https://www.raphkoster.com/?p=32112 | UO 1997–2000 | A | sim | PK como "maior erro", Trammel |
| 84 | Crowfall's Gordon Walton on how Trammel impacted classic Ultima Online | Engadget | https://www.engadget.com/2015-02-02-crowfalls-gordon-walton-on-how-trammel-impacted-classic-ultima.html | UO 2000 | B | sim | 70% de novatos perdidos; 5% de retorno |
| 85 | Does a virtual economy affect player retention? | Raph Koster | https://www.raphkoster.com/?p=3818 | 2011 | A | sim | Economia quebrada afasta jogadores |
| 86 | The In-game Economics of Ultima Online | Zachary B. Simpson | https://gwern.net/doc/economics/1999-04-07-simpson-theingameconomicsofultimaonline.html | UO 1999 | A | parcial (até o cap. 4) | Faucet-drain, acúmulo, clonagem de ouro |
| 87 | Virtual Worlds: A First-Hand Account of Market and Society on the Cyberian Frontier | Edward Castronova (CESifo WP 618) | https://www.cesifo.org/DocDL/cesifo_wp618.pdf | EverQuest 2001 | A | trecho | Medir economia virtual |
| 88 | Virtual Economies: Design and Analysis | Vili Lehdonvirta, Edward Castronova (MIT Press) | https://ideas.repec.org/b/mtp/titles/0262027259.html | 2014 | A | trecho (livro não lido) | Referência de método |
| 89 | Current Analysis and Future Research Agenda on "Gold Farming" | Richard Heeks (Univ. Manchester) | https://www.gdi.manchester.ac.uk/research/publications/di/di-wp32/ | 2008 | A | trecho | ~400 mil trabalhadores, ≥US$ 500 mi/ano (estimativa) |
| 90 | Designing Virtual Markets for Fun and Profit | GDC Vault (Lehdonvirta, segundo os slides) | https://gdcvault.com/play/1017893/Designing-Virtual-Markets-for-Fun | GDC 2013 | A | trecho | Fontes e sumidouros |
| 91 | Economic Balancing and Improved Monetization Through Clever Sink Design | GDC Vault | https://gdcvault.com/play/1020524/Economic-Balancing-and-Improved-Monetization | GDC (ano não lido) | A | trecho | Catálogo de sumidouros |
| 92 | The dangers and unexpected benefits of crowdsourced game design | PC Gamer (palestra GDC de David Osborne) | https://pcgamer.com/the-dangers-and-unexpected-benefits-of-crowdsourced-game-design | RuneScape (GDC) | B | trecho | Votação de conteúdo |
| 93 | Belgium's Gambling Commission rules against loot boxes | PC Gamer | https://www.pcgamer.com/belgiums-gambling-commission-rules-against-loot-boxes-in-overwatch-fifa-18-and-csgo/ | 2018 | B | trecho | Decisão belga |
| 94 | Uitspraak 202005769/1/A3 (dwangsom onterecht opgelegd loot boxes) | Raad van State | https://www.raadvanstate.nl/uitspraken/@130150/202005769-1-a3/ | 2022 | A | trecho | Decisão holandesa |
| 95 | China forces game producers to reveal loot box odds | Engadget | https://www.engadget.com/2016/12/12/china-forces-game-producers-to-reveal-loot-box-odds/ | 2016–17 | B | trecho | Divulgação na China |
| 96 | Japan Consumer Agency Says 'Complete Gacha' Game Feature Illegal | Bloomberg | https://www.bloomberg.com/news/articles/2012-05-18/japan-consumer-agency-says-complete-gacha-game-feature-illegal | 2012 | B | trecho | Kompu gacha |
| 97 | Gaming Law 2024 – South Korea | Chambers and Partners | https://practiceguides.chambers.com/practice-guides/gaming-law-2024/south-korea | 2024–25 | B | trecho | Divulgação obrigatória desde 22/03/2024 |
| 98 | MapleStory dev Nexon fined $8.9 million by Korean regulator | Game Developer | https://gamedeveloper.com/business/maplestory-dev-nexon-fined-8-9-million-by-korean-regulator-for-misleading-players | 2024 | B | sim | Multa, receita de Cubes |
| 99 | Nexon "Reflecting on Controversy Over Probability-Based Items… Even Enhancement Rates Disclosed" | Asia Economy | https://www.asiae.co.kr/en/article/2021030511360687394 | 2021 | B | trecho | Divulgação após protesto |
| 100 | Level up: tips for businesses from the FTC's settlement with Genshin Impact developer HoYoverse | FTC | https://ftc.gov/business-guidance/blog/2025/01/level-tips-businesses-ftcs-settlement-genshin-impact-developer-hoyoverse | 2025 | A | trecho | Acordo da FTC |
| 101 | All games with loot boxes in them will be rated minimum PEGI 16 | Video Games Chronicle | https://www.videogameschronicle.com/news/all-games-with-loot-boxes-in-them-will-be-rated-minimum-pegi-16-starting-this-summer | 2026 | B | trecho | PEGI 16 |
| 102 | Lei nº 15.211, de 17 de setembro de 2025 (ECA Digital) | Presidência da República | https://www.planalto.gov.br/ccivil_03/_ato2023-2026/2025/lei/L15211.htm | 2025–26 | A | sim | Art. 2º IV, art. 20, vigência |
| 103 | Governo pede fiscalização de seis jogos com mecanismo similar a bet no ECA Digital | ES Hoje (cita nota técnica do MJSP) | https://eshoje.com.br/tecnologia/2026/10/governo-pede-fiscalizacao-de-seis-jogos-com-mecanismo-similar-a-bet-no-eca-digital/ | 2026 | B | trecho | Fiscalização no Brasil |
| 104 | Mobile & PC game benchmarks 2026 | GameAnalytics (via investgame.net) | https://investgame.net/wp-content/uploads/2026/01/2026-01-27-2026-mobile-pc-benchmarks_compressed.pdf | 2026 | B | trecho | Definições de D1/D7/D30, DAU/MAU, churn |
| 105 | Classifying Pay to Win Design in Today's Market | Josh Bycer (blog em Game Developer) | https://www.gamedeveloper.com/business/classifying-pay-to-win-design-in-today-s-market | 2021 | C | sim | Três perguntas de P2W |
| 106 | The Language of Monetization Design | Ramin Shokrizade / Game Developer | https://gamedeveloper.com/design/the-language-of-monetization-design | c. 2013 | B | trecho | Definição de P2W |
| 107 | Predatory monetisation? (categorização de técnicas) | Journal of Business Ethics (Springer) | https://link.springer.com/article/10.1007/s10551-021-04970-6 | 2021 | A | trecho (acesso redirecionado; autoria não lida) | 35 técnicas em 8 domínios |
| 108 | Student Arrested For Robbing Another Player Inside An Online Game | InformationWeek | https://www.informationweek.com/it-leadership/student-arrested-for-robbing-another-player-inside-an-online-game | Lineage II 2005 | B | trecho | Bots em L2; NCsoft chama bots de maior problema |
| 109 | North Korea deploys squad of MMO gold farmers to fund regime | PC Gamer | https://pcgamer.com/north-korea-deploys-squad-of-mmo-gold-farmers-to-fund-regime | Lineage (c. 2011) | B | trecho | Escala e risco do farm de ouro |
| 110 | The Guild Wars 2: Heart of Thorns Economy | John Smith / ArenaNet | https://www.guildwars2.com/en-gb/news/the-guild-wars-2-heart-of-thorns-economy/ | GW2 2015 | A | trecho | Aviso público de instabilidade |

Contagem por grau: **A = 39**, **B = 63**, **C = 8** (total 110; as entradas 2 e 75 têm grau misto e foram contadas pelo grau principal, A e B). Lidas por inteiro ou em parte: 32; só pelo trecho da busca: 78.
