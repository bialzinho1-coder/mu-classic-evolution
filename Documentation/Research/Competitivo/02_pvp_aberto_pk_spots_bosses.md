# Pesquisa competitiva 02 — PvP aberto, PK, disputa de spots, bosses de mundo, eventos, recompensas e caravanas

Data da pesquisa e de todos os acessos: 2026-12-09. Estudo de padrões, não cópia: nada aqui é proposta de regra ou de valor para o projeto.

Convenções:
- **[n]** remete à bibliografia (seção 7).
- **Confirmado** = há fonte citada que diz isso. **Hipótese** = inferência minha ou relato sem fonte primária.
- Grau da fonte: **A** oficial ou do desenvolvedor; **B** wiki mantida ou imprensa especializada; **C** fórum, relato de jogador, servidor privado.
- "Trecho" na bibliografia = a página não pôde ser aberta inteira (bloqueio 402/403) e o dado veio do trecho exibido pela busca; trate com mais cautela.

---

## 1. Resumo executivo

1. Ultima Online é o caso-base: o próprio designer chama o PK de "nosso maior erro" de negócio; quando o espelho sem PK (Trammel, 2000) entrou, a população "mais ou menos dobrou" e a evasão caiu muito [1]; antes disso o PvP sem freio afastava "mais de 70%" dos novos jogadores, segundo Gordon Walton [4]. Confirmado.
2. Todo jogo do levantamento que manteve PvP aberto acabou criando um **gradiente de risco por lugar** (zonas da Albion, segurança da EVE, tipos de mundo do Tibia, Vulcanus do MU, fronteiras do DAoC). Separar por lugar durou mais que separar por chave liga/desliga. Confirmado nos casos citados; a comparação de durabilidade é Hipótese.
3. Proteção de iniciante quase sempre é por **nível ou por zona**, não por tempo: Tibia (nível 8) [18], BDO (PvP a partir do 50) [46], WoW War Mode (escolha a partir do 20) [49], Albion (zona azul) [34]. Proteção temporária pura não foi encontrada como sistema principal em nenhum jogo do levantamento.
4. Penalidade de PK é um ponteiro que os desenvolvedores mexem nos dois sentidos: BDO dobrou a perda de karma em 2017 e jogadores disseram que isso "matava o PvP aberto" [44]; Lineage II tirou e depois anunciou a volta da perda de item do caótico em 2020 [24]; em 2023 o BDO coreano restringiu de novo o PvP aberto porque novatos "andavam com medo" [45].
5. Recompensa por cabeça paga em moeda tende a ser **autocobrada**: na EVE antes de 2012 o alvo coletava a própria recompensa com um segundo personagem [13]; no UO os assassinos tratavam a lista de procurados como placar [5]. A EVE refez o sistema em 2012 pagando só 20% do prejuízo do alvo [9] e, em 2020, desligou recompensas e direitos de morte "temporariamente" por desempenho do servidor [14]; não achei confirmação de que voltaram.
6. Bosses disputados: a regra de quem leva o loot define o tipo de briga. **Último golpe** (Lineage II, Queen Ant) [26] premia quem rouba o fim; **maior contribuição** (Ragnarok MVP [64], Throne and Liberty [62]) premia quem fica até o fim. TL ainda tira 70% da contribuição de quem morre na fase de conflito [62], o que transforma a luta pelo boss em PvP.
7. Horário fixo (Guild Wars 2, 2014) foi escolhido para que todos possam participar e não fiquem "esperando e adivinhando" [54]; janela aleatória (Lineage II) obriga clãs a montar turnos de vigia [27], o que favorece grupos organizados (Hipótese quanto ao monopólio).
8. Instâncias e camadas quebram a unicidade do boss: na WoW Classic o diretor queria "um só Kazzak" e a Blizzard deu temporizador próprio a cada camada para que a guilda dominante não matasse o boss em várias camadas [51][53].
9. Disputa de spot: os jogos raramente arbitram. No Tibia, grupos usam robôs de TeamSpeak para "reservar" respawns por tempo [22]; não encontrei sistema oficial de fila de respawn no Tibia. O BDO usa canais e reduziu a espera para trocar de canal de 10 para 5 minutos para que o jogador fuja do PvP [45].
10. Caravanas só funcionam com gente nos três papéis: o Silkroad apagou a profissão de Mercador em 2011 porque o conflito Mercador/Caçador/Ladrão estava "inativo" [40]; a ArcheAge pagou mais por distância maior [60]; a Albion, em 2026, criou estandartes de facção carregáveis e roubáveis [39].
11. Rotular o criminoso e torná-lo caçável é o padrão moderno: Lineage II mostra no mapa a posição de quem tem 10+ PKs [24]; a EVE dá a vítima um direito de morte vendável [9]; Tibia marca com caveira e manda o caveira-vermelha perder todos os itens [18].
12. Eventos competitivos que atraem casual igualam o campo: Chaos Castle do MU veste todos iguais, corta o dano entre jogadores a 50% e barra assassinos [31].
13. O mesmo padrão aparece em 2020 no New World: a Amazon tirou o PvP aberto com saque total porque grupos pequenos passaram a "intimidar" os outros, e chamou as correções tentadas de "curativos" [61][65].
14. Lacunas principais: regras clássicas exatas do MU (taxas de queda de item da era antiga), números da Albion de fonte oficial, status atual da recompensa da EVE, regra de loot de boss no MU clássico.
15. Nenhuma das fontes mostra um sistema que eliminou o griefing; os sistemas que sobreviveram mudam **quem paga** e **onde** o risco existe.

---

## 2. Tabelas comparativas

### 2(a) Regras de PK/bandeira e penalidades

| Jogo (época) | Quem ataca quem, onde | Marcação | Penalidade de quem mata fora da regra | Redenção | Fonte |
|---|---|---|---|---|---|
| MU Online (Season 9 em diante) | Só servidores PvP; Ctrl+clique inicia autodefesa de 60 s para a vítima | Níveis de PK 1 a 3 por pontos (21.600 / 43.200 / 86.400) | Queda de item ao morrer: 25% / 50% / 90% (por jogador ou monstro); perda de XP 5/10/20% ao morrer para monstro; PK2+ volta sempre a Lorencia e paga 50x no warp; PK1+ não entra em servidor não-PvP | Matar monstros (nível do monstro ÷ 2 pontos); no PK3 só em Vulcanus | [29] A; [30] C |
| MU Online (clássico, antes da S9) | Igual em linhas gerais; status "Herói" para quem matava assassinos | Assassino em 2 estágios | Relatos de 50% de queda de item e proibição de warp; taxas divergem entre fontes | Tempo e caça | [30] C; trecho de busca de wiki fã — **não confirmado** |
| Tibia (Open PvP, atual) | Qualquer um a partir do nível 8; zonas de proteção nas cidades | Caveira branca/amarela; vermelha (3-5 injustas em 24 h, 5-9 em 7 dias, 10-19 em 30 dias), preta (6+ / 10+ / 20+) | Vermelha: perde todos os itens mesmo com bênçãos, 30 dias; Preta: também perde tudo, não ataca não-marcados, recebe 100% de dano PvP, renasce com 40 HP, 45 dias | O tempo (a contagem zera sem novas mortes injustas) | [18] A |
| Tibia (outros mundos) | Optional PvP: só em guerra de guilda; Hardcore: sem caveiras; Retro: só 2 personagens (maior dano e último golpe) são punidos | — | — | — | [18] A; [21] C |
| Lineage II (Classic 2018–2020) | Atacar deixa roxo (pode ser atacado sem penalidade); matar não-roxo deixa vermelho (caótico, karma negativo) | Roxo / vermelho | Caótico com 4+ PKs podia perder item; 2020: perda removida ao morrer para jogador, depois anunciada a volta; debuffs de defesa e velocidade por faixa de PK; 10+ PKs: posição no mapa-múndi e proibição de teleporte | Matar monstros reduz karma; pergaminhos limitam a 13 PKs removidos por dia | [24] A; [25] A trecho |
| Lineage Classic (Coreia, 2026) | Idem; "Inferno" para quem passava de 100 PKs | Caótico | Inferno suspenso em 13/10/2026; continua o risco de perder equipamento ao morrer caótico | — | [28] B |
| Ultima Online (1997–2000) | Qualquer um fora das cidades com guarda | Azul/cinza (criminoso)/vermelho (assassino) a partir de jun/1998 no servidor de teste | Contagem de assassinatos; detalhes de perda de atributo **não confirmados** nesta pesquisa | Recompensa de cabeça local (dez/1998) | [6][7] A trecho; [5] B |
| Ultima Online (2000+) | Trammel: PvP só por consentimento; Felucca: regras antigas | Vermelho só aparece em Felucca hoje | — | — | [5] B; [8] A |
| EVE Online (Crimewatch 2.0, 2012+) | Alta segurança: atacar sem razão legal dá Criminoso (15 min) e o CONCORD destrói a nave; baixa: só sentinelas; nula: sem regra | Suspeito, Criminoso, Engajamento limitado, temporizador de armas | Perde a nave; status de segurança cai; abaixo de -5,0 vira fora da lei, atacável por todos na alta segurança; desde 2022 criminoso não atraca nem se protege em estrutura na alta | Missões contra piratas, caça a NPC, etiquetas de segurança | [10][11][12] B |
| Albion Online (atual) | Azul: ninguém; amarela: só quem se marca hostil, derrota = nocaute; vermelha: marcado ataca qualquer um, saque total; preta: todos contra todos, saque total, sem penalidade | Bandeira hostil (demora para tirar); "Fora da lei" | Reputação de -50.000 a +50.000; matar custa reputação; abaixo de certo nível é expulso de zonas e das cidades reais | Matar monstros e coletar recupera reputação; recuperação diária | [34] C; [35][36] B |
| Black Desert (global, 2016+) | PvP a partir do nível 50 | Karma (até 300.000) | Matar quem não é vermelho custa karma (60.000; 120.000 desde 21/06/2017); com karma negativo, morte destrói cristais ou reduz aprimoramento; guardas atacam | Caçar monstros recupera karma | [44] B; [46] A trecho |
| Black Desert (Coreia, jul/2023) | Guerra de guilda só se as duas declararem; karma por conta inteira | — | — | — | [45] B |
| WoW Classic (1.4–1.12, 2005; Classic 2019) | Facção contra facção em servidores PvP | Honra | "Morte desonrosa" por matar NPC civil (desde 1.5.0, 07/06/2005); matar o mesmo jogador rende menos em 24 h; matar quem é 10+ níveis abaixo não rende | — | [48] B |
| WoW moderno (8.0, 2018+) | War Mode: opcional, ligado na capital a partir do nível 20 | — | — | Bônus de XP e ouro para quem liga; bônus extra para a facção em minoria (8.1.0) | [49] A; [50] B |
| Silkroad (2005–2011) | Uniforme de profissão: Ladrão ataca caravana; guerra de guilda dispensa a profissão | Uniforme | — | — | [41] C; [40] B |
| Metin2 | Jogador de outro reino pode ser atacado; no reino alheio causa ~10% menos dano | Reino (cor) | Sem perda de ranking por matar estrangeiro | — | [42] A (material promocional) |
| New World (2020+) | PvP só com bandeira opcional; guerras de território marcadas | Bandeira | — | — | [61] B |
| Throne and Liberty (2024) | Modo Paz × Conflito; bosses de conflito com PvP | — | Morrer no conflito tira 70% da contribuição | — | [62] A |

### 2(b) Proteção de iniciantes

| Jogo | Mecanismo | O que custou à sensação de perigo | Fonte |
|---|---|---|---|
| MU Online | Servidores não-PvP; personagem até nível 10 não perde zen | Quem quer PvP fica separado de quem não quer (Hipótese sobre o efeito) | [29] A |
| Tibia | Ninguém ataca abaixo do nível 8; 10 s de proteção após entrar; mundos Optional PvP | Mundos separados por tipo; o jogador escolhe o risco ao criar | [18] A |
| Lineage II | **Não encontrado** nas fontes consultadas | — | — |
| Ultima Online | Cidades com guarda; depois Trammel inteiro | Felucca ficou com "reds e jogadores de facção", segundo relato [C]; Walton: Trammel "desfavoreceu" os PvPistas, que passaram a caçar uns aos outros | [4] B; relato C em trecho de busca |
| EVE | Alta segurança com CONCORD; botão de segurança verde impede o próprio jogador de cometer crime sem querer | A alta segurança continua perigosa por suicídio de nave (gank): a punição é perder a nave, não evitar o ataque | [10][11][12] B |
| Albion | Zonas azuis e amarelas; nocaute em vez de morte; o risco cresce do centro para fora | Os recursos mais valiosos ficam nas zonas vermelhas e pretas | [34] C; [37] B |
| Black Desert | Sem PvP até o 50; trocar de canal; Marnis (área de caça solitária), ampliada em 2023 para até 12 h por dia | A Pearl Abyss assumiu que o mundo aberto estava afastando novatos [45] | [45] B |
| WoW | Servidores PvE e PvP (clássico); War Mode opcional (2018) | Facção em minoria ganhou bônus de até +20% porque o modo ficou desequilibrado [50] | [49] A; [50] B |
| New World | PvP opcional desde jan/2020 | PvPistas reclamaram; jogadores de PvE se interessaram mais [61] | [61] B |
| Metin2 | Guerra de reinos mensal, muitas vezes limitada por faixa de nível | — | [42] A |

### 2(c) Bosses de mundo

| Jogo / boss | Respawn | Regra de loot | Problema observado | Solução do desenvolvedor | Fonte |
|---|---|---|---|---|---|
| Lineage II — Queen Ant (versão "Wild Horizons") | Janela fixa + cauda aleatória (épicos) | Canal de comando do personagem que deu o **último ataque**; área é zona de PvP | Vigia em turnos dos clãs; quem chega primeiro na janela controla | Janela aleatória; Essence: 30 min de direito de loot se o raide começou com canal de 90+ | [26] A trecho; [27] C |
| Lineage II — épicos (Antharas, Valakas) | Dias + janela de horas; valores variam por servidor | Idem | Idem | Não encontrado | [27] C |
| WoW Classic — Kazzak, Azuregos (Fase 2, 12/11/2019) | Temporizador aleatório | Quem marca primeiro (tag) | Guilda tomando a marcação de outra que estava com o boss a 50% (relato); camadas permitiriam matar várias vezes | Temporizador independente por camada; nenhuma política pública de "bloqueio de boss" foi publicada em 2019 | [51] A; [52] C; [53] B |
| Guild Wars 2 — bosses de mundo | **Horário fixo** igual em todos os mapas desde 03/04/2014 | Todo participante ganha | Mapas abrem e fecham com a população; temporizador por mundo ficava imprevisível | Agenda fixa e rotação; grandes bosses em janela de 3 h a cada ~8 h | [54] A |
| Ragnarok Online — MVP | Temporizador por mapa (valores não confirmados) | Quem mais **contribuiu** (dano causado + dano recebido); se morrer, perde | Roubo de abate em monstro comum | Bônus de XP de 25% por atacante extra criado para reduzir roubo de abate | [64] A |
| Throne and Liberty — bosses de campo e arquibosses | Não confirmado | Paz: contribuição individual com mínimo; Conflito: soma por guilda, item sorteado entre os membros da guilda vencedora | Arquiboss de conflito virou disputa de massa (relato de imprensa) | Morte no conflito tira 70% da contribuição; loot preso ao jogador por 10 min (antes 30 s, out/2024); instância de conflito anunciada, **não confirmada** | [62] A; [63] B trecho |
| MU Online — Golden Invasion / Kundun / White Wizard | Oficial: horários anunciados por servidor (2016); servidores privados: 3 h, 12 h ou 24 h | Oficial: não encontrado; privados variam entre último golpe e maior dano | Não encontrado em fonte oficial | — | [32] A trecho; [33] C (prática de servidores privados) |
| Metin2 — pedras Metin | Pontos fixos no mapa; pergaminho força a aparição | Não encontrado | Quem conhece os pontos roda de pedra em pedra | Pergaminho de invocação | [43] A trecho |
| Warhammer Online — missões públicas | Ciclo contínuo por área | Contribuição (0-500) + rolagem aleatória (1-1000) | Jogadores chamaram a contribuição de "farsa"; população externa menor que o previsto | Rebalanceamento para grupos menores; correção de código em dez/2008 | [57] B; [58] C trecho |

### 2(d) Caravanas, recompensas por cabeça e controle de recursos

| Jogo | Sistema | Risco × recompensa | Abuso ou falha | Reação | Fonte |
|---|---|---|---|---|---|
| Silkroad | Mercador leva carga; Caçador escolta; Ladrão rouba (a partir do nível 20) | Ladrão mata o animal de transporte e a carga cai | Proporção 2:1 (Mercador+Caçador contra Ladrão) deixou o conflito "inativo" | Legend VII (abr/2011): Mercador apagado, troca para 1:1 | [40] B; [41] C |
| ArcheAge | Pacotes de comércio carregados nas costas ou em veículo | Mais distância, mais pagamento; pacote deixa lento e impede planador | Piratas acampam pontos de passagem (relato) | Tribunal com júri de jogadores (detalhes **não confirmados**); servidores NA/UE fechados em 27/06/2024 | [60] B |
| Albion | Transporte pelas Estradas de Avalon; estandartes de facção (2026) | Tudo que se carrega fora de abrigo pode ser saqueado | — | Estandarte pode ser roubado e entregue por rivais | [34] C; [39] B trecho |
| EVE | Recompensa paga 20% do prejuízo do alvo por morte; direito de morte vendável | Recompensa não muda quem pode atacar | Antes de 2012: o alvo coletava a própria recompensa com um segundo personagem | Retribution (dez/2012); recompensa e direitos de morte desligados em 13/10/2020 por desempenho | [9][14] A; [13] B |
| Ultima Online | Vítima põe preço na cabeça do assassino (local) | — | Assassinos tratavam a lista como placar; relato de que a vítima pedia a um amigo para matá-la e cobrar | Substituído por reputação, facções e, por fim, Trammel | [5] B; [7] A trecho; relato C |
| DAoC | Fortalezas e relíquias por reino | Reino com mais fortalezas ganha acesso a Darkness Falls | Reino dominante | Guardas de relíquia mais fracos para quem tem mais relíquias (catch-up) | [59] A; trecho de busca de nota oficial |
| Metin2 | "Escolta de mercador" e "captura da Metin" entre reinos | Não encontrado | — | — | [42] A |

---

## 3. Fichas por jogo (clássico × moderno)

### 3.1 MU Online
- **Clássico (até ~Season 8)**: PK em servidores PvP; status de assassino e de herói. Uma wiki de fãs descreve herói como quem matou 3+ assassinos de 2º estágio e assassino com 50% de chance de perder item e proibido de usar warp [trecho de busca, C]. As taxas divergem entre fontes — **não confirmado**.
- **Moderno (Season 9)**: tudo vira pontos de PK com três níveis; 90% de chance de queda de item no nível 3; nível 3 só se redime matando monstros em Vulcanus; PK1+ não pode entrar em servidores não-PvP [29]. Em Vulcanus, morrer para jogador não derruba item e matar não dá penalidade [30, C]; o sistema de facções (Gens) dá +5 por matar rival e nada por matar o mesmo personagem repetidamente [30, C].
- **O que deu certo** (Confirmado como regra; efeito é Hipótese): PvP sem custo concentrado num mapa (Vulcanus), separado do PvP com custo no resto.
- **Eventos**: Chaos Castle — todos disfarçados de guarda, sem party, sem pet, dano entre jogadores a 50%, mapa encolhe, assassinos barrados; 80% das taxas de entrada vão para um sorteio [31]. É o exemplo mais claro do levantamento de "PvP aberto a casuais" num jogo de PK clássico.
- **Bosses**: invasões douradas tinham horário anunciado por servidor em 2016 [32]; regra oficial de loot **não encontrada**.

### 3.2 Lineage II
- **Clássico (crônicas antigas, 2003+)**: roxo/vermelho e karma; caótico perde item. Detalhes por crônica **não verificados** nesta pesquisa.
- **Classic (2018)**: não-caótico não perde item; caótico com 4+ PKs pode perder [25].
- **2020 (Classic NA)**: a perda de item ao morrer para jogador foi removida; em 03/06/2020 a contagem de PK foi zerada, entraram debuffs por faixa (4/6/8/10+ PKs) e as "Correntes de Einhasad" para 10+ PKs: posição no mapa-múndi, sem teleporte, até 30 PKers visíveis; pergaminhos de redenção limitados a 13 PKs por dia [24]. Depois a CM anunciou a volta da perda de item para caóticos com 4+ PKs [trecho de busca do mesmo rastreador].
- **Lineage Classic (Coreia, 2026)**: o "Inferno" (prisão para quem passa de 100 PKs) foi suspenso em 13/10/2026 sem motivo declarado [28].
- **Deu errado**: oscilação repetida da penalidade mostra que o equilíbrio não foi achado (Hipótese, baseada em [24][28]).
- **Deu certo**: tornar o PK reincidente visível e caçável (as Correntes) converte o criminoso em conteúdo para os outros.
- **Bosses**: janela fixa + aleatória obriga vigia [27]; loot do Queen Ant vai ao canal de comando do último atacante, e a área é PvP [26].

### 3.3 Tibia
- **Clássico**: caveiras e frags injustificados; mundos PvP e não-PvP.
- **2009**: sistema de guerra de guilda com declaração, limite de frags e depósito em garantia; mortes de guerra são justificadas [20, C].
- **2014**: redesenho de mortes injustas em 26/08/2014, com teto de sanção equivalente a 5 mortes injustas por cena [21, C trecho]; mundos Retro Open PvP anunciados no mesmo ano, punindo só 2 personagens por morte [21].
- **2017**: Retro Hardcore PvP [21, C].
- **Atual**: limiares de caveira e penalidades na tabela 2(a) [18]. Bênçãos reduzem a perda de XP e de itens; caveira vermelha ou preta perde tudo mesmo abençoada [18][19].
- **Spots**: não achei sistema oficial de reserva de respawn. Grupos usam robôs de TeamSpeak para "reservar" spots por tempo [22, C]. A reforma de 2025 das tarefas de caça (Bounty Tasks, Weekly Tasks) é PvE e não arbitra spot [23].
- **Deu certo**: escolher o mundo pelo tipo de PvP e um sistema de guerra com custo para os dois lados.
- **Deu errado / dúvida**: a disputa de respawn é resolvida fora do jogo, pela força (Hipótese apoiada só por relato C).

### 3.4 Ultima Online
- **1997**: cidades seguras e quase nenhuma outra ferramenta; a ideia era policiamento pelos jogadores [3][1].
- **1997–1999**: notoriedade (mede comportamentos diferentes na mesma escala — falha apontada pelo próprio Koster) [3]; reputação com cores, no servidor de teste em junho de 1998 [6]; recompensa por cabeça local [7]. Os assassinos tratavam a lista de procurados como placar e acharam "numerosas brechas" [5].
- **2000**: Trammel (PvP só consentido) × Felucca. A população "mais ou menos dobrou" [1]; Walton: o PvP afastava mais de 70% dos novos, só ~5% dos ex-jogadores voltaram e "muito poucos" ficaram [4]. A data exata (abril ou maio de 2000) diverge entre fontes.
- **Leitura do desenvolvedor**: Koster diz que o erro foi achar que custo de suporte com administradores seria proibitivo — só seria com 10x mais jogadores [1]; ele preferia não ter dividido o mundo [1]; é contra a chave de PK porque ela vira "dois jogos no mesmo mapa" e é contornada (curar inimigo, largar poção ao lado) [2]; "mudar o meio do ataque não impede o ataque" [3].

### 3.5 EVE Online
- **Segurança por espaço**: alta (CONCORD), baixa (sentinelas), nula e buracos de minhoca (sem regra) [10].
- **Suicide ganking**: legal; o custo é a nave e o status de segurança; frota de 20 a 100+ contas para cargueiros [11]. 2019: redução do "bumping"; 2022: criminoso não atraca nem se protege em estrutura na alta [11].
- **Burn Jita (27/04/2012)**: evento de jogadores de suicídio em massa no maior centro de comércio; a CCP reforçou o hardware, ajustou a dilatação de tempo e corrigiu um erro do Crimewatch — não proibiu o evento [16].
- **Recompensas**: antes de 2012 o alvo cobrava a própria recompensa com um segundo personagem [13]. Retribution (anunciado em 11/10/2012, lançado em dez/2012): 20% do prejuízo por morte, nave e cápsula pagam separado, último golpe divide com a frota, recompensas antigas apagadas; direitos de morte vendáveis que, ativados, deixam o alvo Suspeito por 15 min [9]. Em 13/10/2020 a CCP desligou recompensas e direitos de morte "temporariamente" por carga no servidor em grandes batalhas [14]; em jan/2021 jogadores relatavam que não tinham voltado [15]. **Status atual não confirmado.** Em 2026 um jogador abriu um quadro de recompensas fora do jogo, e a crítica imediata foi a mesma: o alvo pode se matar e cobrar [17, C].
- **Deu certo**: gradiente de segurança e custo previsível para o agressor. **Deu errado**: recompensa como profissão nunca se firmou (relatos de 2016 a 2026, C).

### 3.6 Albion Online
- **Pré-lançamento (2015–2017)**: zonas e bandeira explicadas em 2015 [35]; em 2017 a reputação foi ajustada para estimular PvP em zonas amarela/vermelha e desestimular no resto [36]; antes, em 2016, a penalidade por atacar (não por matar) foi reduzida [trecho de busca].
- **Atual**: azul/amarela/vermelha/preta; nocaute na amarela; saque total na vermelha e na preta; reputação de -50.000 a +50.000; "Fora da lei" barra as cidades reais [34].
- **Guerra de facção**: Merlyn (jul/2018) [37]; Call to Arms (mar/2021) criou o Bandit Assault em postos avançados das zonas vermelhas, depois tornado mais frequente e menos previsível [38]; Realm Divided Part II (23/02/2026) reformou o Bandit Assault e criou estandartes carregáveis e roubáveis [39].
- **Deu certo** (Hipótese apoiada pela permanência do modelo desde 2017): o risco é escolhido pelo lugar e o recurso valioso está no lugar perigoso.

### 3.7 Silkroad Online
- **2005–2011**: triângulo Mercador/Caçador/Ladrão a partir do nível 20; caravanas como PvP marcado; uniforme de profissão impede entrar em cerco de fortaleza [41].
- **Legend VII (entrevista de 22/04/2011)**: o desenvolvedor admite que o conflito estava "inativo": com 2 papéis contra 1, Mercadores e Caçadores pararam de comerciar e o Ladrão ficou sem alvo; o Mercador foi apagado [40].
- **Lição**: o papel de vítima precisa compensar; se não compensar, o papel de predador some junto.

### 3.8 Metin2
- Três reinos fixos na criação; atacar estrangeiro não tira ranking; no reino alheio o jogador causa ~10% menos dano; guerra de reinos mensal, muitas vezes por faixa de nível; eventos "captura da Metin" e "escolta de mercador" [42]. Pedras Metin em pontos fixos; pergaminho força a aparição [43]. Fontes são material promocional da distribuidora — números **não verificados** em notas de atualização.

### 3.9 Black Desert Online
- **2016–2017**: PvP a partir do 50; karma; 21/06/2017 a perda de karma por PK dobrou (60.000 → 120.000), reação negativa: "matando o PvP aberto" [44]. Em 2017 houve servidor PvP sem perda de karma [47].
- **Penalidade**: morrer com karma negativo destrói cristais ou reduz aprimoramento; guardas atacam [46].
- **Coreia, 27/07/2023**: guerra só com declaração mútua; karma por conta; troca de canal de 10 → 5 min; Marnis até 12 h/dia. Motivo declarado: novatos não aproveitavam o mundo aberto e andavam com medo [45].
- **Lição**: disputa de spot por PvP depende de canal; quanto mais fácil trocar de canal, menos PvP por spot (Hipótese, coerente com o motivo declarado em [45]).

### 3.10 World of Warcraft
- **Clássico (2005)**: honra em 19/04/2005; morte desonrosa em 07/06/2005; retorno decrescente por matar o mesmo jogador; os desenvolvedores previram que os campos de batalha renderiam mais que o PvP de mundo [48]. Patente removida no 2.0.1 [48].
- **Classic (2019)**: Fase 2 em 12/11/2019 com Kazzak, Azuregos e honra [53]; camadas com temporizador próprio [51]; nenhuma política pública de disputa de boss em 2019 [52].
- **Moderno (BfA, 2018)**: War Mode opcional a partir do 20, com bônus [49]; em 8.1.0 (11/12/2018) a facção em minoria ganhou bônus extra, recalculado toda semana [50].
- **Lição**: PvP opcional por chave gera desequilíbrio que precisa de subsídio (Confirmado pela existência do bônus [50]).

### 3.11 Guild Wars 2 e Warhammer Online
- **GW2**: eventos dinâmicos escalam com o número de participantes e todos recebem crédito sem precisar de grupo [55]; bosses de mundo com horário fixo desde 03/04/2014 [54].
- **WAR (2008)**: missões públicas com contribuição + rolagem; crítica de que a rolagem anulava a contribuição [58]; código de missão pública ficou por engano no sistema de RvR e foi corrigido em dez/2008 [57]; em 2009 o produtor considerou as missões públicas um acerto e apontou como erros o PvE fácil, a falta de motivo para agrupar e a economia irrelevante [56].

### 3.12 Dark Age of Camelot
- Três reinos; cada um com 6 fortalezas e 2 relíquias; relíquias dão bônus ao reino; quem tem mais postos acessa Darkness Falls; morte leva de volta à cidade de relíquia [59]. Nota oficial (data não exibida) tornou guardas de relíquia mais fracos para quem tem mais relíquias [trecho de busca].

### 3.13 Outros
- **ArcheAge**: pacotes de comércio pagam mais por distância, deixam lento e bloqueiam planador [60]; tribunal com júri (detalhes **não confirmados**); NA/UE fechados em 2024.
- **Ragnarok Online**: MVP para quem mais causou e recebeu dano; quem morre não leva [64].
- **New World (20/01/2020)**: PvP aberto com saque total removido; motivo: jogadores de nível alto matando repetidamente os de nível baixo; PvP vira opcional [61]; o desenvolvedor disse que servidores só de PvP perdem população com o tempo [65, trecho].
- **Throne and Liberty (2024)**: modos Paz × Conflito nos bosses; regra de contribuição na tabela 2(c) [62].

---

## 4. Padrões e antipadrões

| # | Padrão ou antipadrão | Jogos que mostram | Fontes |
|---|---|---|---|
| 1 | **Antipadrão — PvP aberto sem custo para o agressor e sem lugar seguro afasta novatos** e derruba retenção | UO (70% dos novos, população dobrou com Trammel); New World 2020; BDO 2023 | [1][4][61][45] |
| 2 | **Antipadrão — dividir o mundo por chave esvazia o lado perigoso** e cria desequilíbrio que precisa de subsídio | UO (Felucca), WoW War Mode (bônus para a minoria), New World (servidores PvP perdem gente, segundo o desenvolvedor) | [4][50][65] |
| 3 | **Padrão — gradiente de risco por lugar** (perigo cresce com a recompensa e o jogador escolhe onde entrar) | Albion, EVE, DAoC, MU (Vulcanus), Tibia (tipo de mundo) | [34][10][59][30][18] |
| 4 | **Padrão — penalidade escalonada por reincidência**, não por morte isolada | Tibia (24 h/7 d/30 d), MU S9 (3 níveis), L2 (faixas 4/6/8/10) | [18][29][24] |
| 5 | **Antipadrão — penalidade ajustada sem parar** (o ponteiro nunca assenta) | BDO 2017→2023; L2 2018→2020; Lineage Classic 2026 | [44][45][24][28] |
| 6 | **Padrão — tornar o criminoso visível e caçável** dá conteúdo a quem caça | L2 (mapa), EVE (direito de morte que deixa o alvo Suspeito), Tibia (caveira e perda total) | [24][9][18] |
| 7 | **Antipadrão — recompensa paga em moeda vira autocobrança** | UO, EVE antes de 2012, quadro de jogador na EVE em 2026 | [5][13][17] |
| 8 | **Padrão parcial — pagar só uma fração do prejuízo do alvo** inibe a autocobrança, mas não fez da caça uma profissão | EVE 2012–2020 | [9][13][15] |
| 9 | **Antipadrão — loot do último golpe** leva a disputa de marcação e roubo do fim | L2 Queen Ant; WoW Classic (relatos) | [26][52] |
| 10 | **Padrão — loot por contribuição**, com perda de contribuição por morte quando o boss é de PvP | Ragnarok, TL, GW2 | [64][62][55] |
| 11 | **Antipadrão — contribuição misturada com sorteio pesado** passa a impressão de injustiça | WAR 2008 | [57][58] |
| 12 | **Padrão — horário fixo para acesso amplo; janela aleatória para disputa** (a janela favorece quem pode vigiar) | GW2 (fixo), L2 (janela) | [54][27] — favorecimento é Hipótese |
| 13 | **Antipadrão — instância/camada quebra a unicidade do boss** e abre farm por troca de camada | WoW Classic | [51][53] |
| 14 | **Padrão — disputa de spot sem arbitragem vira regra informal fora do jogo** | Tibia (robôs de reserva) | [22] (C) |
| 15 | **Padrão — canal como válvula de escape** reduz PvP por spot | BDO | [45] |
| 16 | **Antipadrão — triângulo de papéis desequilibrado morre** (sem vítima que lucre, o predador some) | Silkroad | [40] |
| 17 | **Padrão — evento competitivo com campo nivelado** (mesma aparência, dano reduzido, faixa de nível) atrai casual | MU Chaos Castle, Metin2 (faixa de nível) | [31][42] |
| 18 | **Antipadrão — sistema de reputação único para tudo** é contornado; "mudar o meio não impede o ataque" | UO | [3][5] |
| 19 | **Padrão — o desenvolvedor tolera ganking legal e ajusta o custo** em vez de proibir | EVE (Burn Jita, 2019, 2022) | [16][11] |

---

## 5. Perguntas a responder antes de mexer nesses sistemas, e métricas

Sem propostas: são as perguntas que os jogos acima tiveram de responder, às vezes tarde.

**PK e bandeira**
1. Quem paga o PK: o assassino (item, XP, tempo), a vítima (perda ao morrer), ou os dois? Em que proporção cada um sente?
2. A penalidade escala por reincidência em janela de tempo, ou por morte isolada? Como se limpa (tempo, caça, mapa próprio)?
3. Matar um marcado é livre? Quem ajuda o marcado (cura, buff) vira marcado?
4. Morrer para monstro e morrer para jogador têm a mesma perda?
5. O assassino fica visível ou rastreável para quem quer caçá-lo?
6. Como se trata o "golpe de nível": alto nível matando baixo nível sem ganho real?

**Iniciante e sensação de perigo**
7. Proteção por nível, por zona, por servidor ou por tempo? O que o iniciante perde ao sair dela?
8. Existe lugar onde o PvP não custa nada (como Vulcanus)? Ele esvazia o PvP do resto do mundo?

**Spots**
9. Quem arbitra o spot disputado: o jogo (canal, instância, fila, respawn dinâmico) ou os jogadores (força, acordo)?
10. Se for pela força, o custo de PK permite que a disputa aconteça sem o vencedor virar assassino?
11. Há como sair da disputa (outro spot de mesmo valor, outro canal) e quanto custa sair?

**Bosses**
12. Horário fixo, janela aleatória ou temporizador por morte? Quem consegue estar presente em cada caso?
13. Loot por último golpe, maior dano, contribuição, ou por grupo? Morte durante a luta muda a parte de alguém?
14. Existe um só boss no mundo, ou um por canal? O que impede a mesma guilda de matar em todos?

**Recompensa, caravana, recursos**
15. A recompensa pode ser cobrada pelo próprio alvo ou por um amigo? O valor pago depende do prejuízo do alvo?
16. Em caravana, o lucro de quem carrega compensa a taxa de roubo esperada? Há gente para os três papéis?
17. Quem controla um recurso tem prazo, custo de manutenção ou rotação?

**Métricas a observar** (todas precisam ser medidas no próprio jogo; nenhum valor de referência é sugerido aqui):
- Retenção de personagens novos em 1, 7 e 30 dias, separada por "foi morto por jogador nas primeiras N horas" × "não foi".
- Mortes PvP por dia: proporção justificada × injustificada; por diferença de nível entre assassino e vítima.
- Concentração de PK: que fração das mortes injustas vem dos X% mais ativos.
- Tempo médio para limpar o status de PK e quantos jogadores ficam permanentemente marcados.
- Ocupação de spots por hora; tempo até um spot vago ser ocupado; disputa (dois grupos no mesmo spot) por hora.
- Por boss: número de guildas/grupos diferentes que levaram loot por semana; participação média; mortes PvP durante a luta.
- Eventos: participantes por faixa de nível; fração de participantes que nunca fizeram PvP fora do evento.
- Caravana/recompensa: taxa de sucesso, lucro médio por viagem, recompensas cobradas por personagens ligados ao alvo (mesma conta/IP).

---

## 6. O que não foi possível confirmar

- **MU clássico**: taxas exatas de queda de item e de perda de XP do assassino antes da Season 9, regra de herói e regra de posse de loot de boss. As fontes encontradas são wikis de fãs e servidores privados com números conflitantes.
- **MU**: horários e regra de loot oficiais do Kundun e do White Wizard (só achei servidores privados).
- **Lineage II**: proteção de iniciante; regra de loot dos épicos em cada crônica; se a volta da perda de item de 2020 foi aplicada.
- **Ultima Online**: data exata do Trammel (abril × maio de 2000); regras de contagem de assassinatos e perda de atributos (páginas bloqueadas); o relato de "amigo cobra a recompensa" é só C.
- **EVE**: se recompensas e direitos de morte voltaram depois de 2020; data em que o seguro deixou de pagar nave destruída pelo CONCORD; tempos de resposta do CONCORD (medidos por jogadores, sem confirmação da CCP).
- **Tibia**: sistema oficial de fila ou reserva de respawn — **não encontrado**. Datas exatas de lançamento do Retro Open PvP; texto oficial da reforma de 2014.
- **Albion**: números de reputação em fonte oficial (só fan site); data e detalhes do "Outlaw".
- **Black Desert**: se as mudanças coreanas de 2023 chegaram às outras regiões.
- **WoW Classic**: política oficial de disputa de bosses de mundo; fonte primária da frase de Hazzikostas ("quando o Kazzak está de pé, queremos um Kazzak só"), vista só em trecho de busca.
- **Throne and Liberty**: se a instância dos bosses de conflito foi lançada; horários.
- **ArcheAge**: funcionamento do tribunal e da pirataria (bandeira).
- **Metin2**: tempos de respawn de bosses; regra de loot de pedras Metin.
- **Silkroad**: o que acontece com a carga e com o Mercador ao morrer em fonte oficial; abuso de ladrão aliado.
- Nenhum estudo acadêmico com dados quantitativos de PK foi aberto nesta pesquisa.

---

## 7. Bibliografia

Todas acessadas em 2026-12-09. "Trecho" = só o trecho da busca foi lido.

| nº | Título | Autor/organização | URL | Época/versão | Grau | Uso |
|---|---|---|---|---|---|---|
| 1 | UO postmortem from GDC2018 | Raph Koster | https://www.raphkoster.com/?p=32112 | UO 1997–2000; palestra 2018 | A | PK como erro; população dobrou com Trammel |
| 2 | A Philosophical Statement on Playerkilling | Raph Koster | https://www.raphkoster.com/?p=16051 | ~2001 (SWG), sobre UO e MUDs | A | Contra a chave de PK; griefing |
| 3 | So Let's Get Practical | Raph Koster | https://www.raphkoster.com/?p=16034 | UO 1997–1999 | A | Notoriedade, reputação, policiamento |
| 4 | Crowfall's Gordon Walton on how Trammel impacted classic Ultima Online | Engadget/Massively | https://www.engadget.com/2015-02-02-crowfalls-gordon-walton-on-how-trammel-impacted-classic-ultima.html | UO 2000; artigo 2015 | B | 70% dos novos; 5% voltaram |
| 5 | Welcome to the oldest part of the metaverse | J.-C. Levin / MIT Technology Review | https://www.technologyreview.com/2023/02/17/1068027/ultima-online-oldest-metaverse/ | UO 1997–2000 | B | Recompensa como placar; brechas; Trammel |
| 6 | Notas de atualização de junho de 1998 (trecho) | Origin/Broadsword (uo.com) | https://uo.com/?p=11064 | UO jun/1998 | A | Sistema de reputação e cores |
| 7 | Notas de atualização de dezembro de 1998 (trecho) | Origin/Broadsword (uo.com) | https://uo.com/?p=11039 | UO dez/1998 | A | Recompensa local |
| 8 | Fame and Karma | Broadsword (uo.com) | https://uo.com/?p=6288 | UO atual | A | Vermelho só em Felucca |
| 9 | The Retribution of Team Super Friends | CCP SoniClover | https://www.eveonline.com/news/view/the-retribution-of-team-super-friends | EVE, 11/10/2012 | A | Recompensa 20%, direitos de morte |
| 10 | Crimewatch | EVE University Wiki | https://wiki.eveuniversity.org/Crimewatch | EVE 2012+ | B | Bandeiras e espaços |
| 11 | Suicide ganking | EVE University Wiki | https://wiki.eveuniversity.org/Suicide_ganking | EVE 2019, 2022 | B | Gank, CONCORD, mudanças |
| 12 | Security status | EVE University Wiki | https://wiki.eveuniversity.org/Security_status | EVE atual | B | Limiares -2/-5, redenção |
| 13 | Bounty Hunting System | EVE University Wiki | https://wiki.eveuniversity.org/Bounty_Hunting_System | EVE pré e pós-2012 (página marcada obsoleta) | B | Autocobrança antes de 2012 |
| 14 | Player Bounties & Killrights temporarily disabled | CCP Dopamine (fórum oficial) | https://forums.eveonline.com/t/player-bounties-killrights-temporarily-disabled/273017 | EVE 13/10/2020 | A | Desligamento por desempenho |
| 15 | What happened to player bounties? | Jogadores (fórum oficial) | https://forums.eveonline.com/t/what-happened-to-player-bounties/290512 | EVE jan/2021 | C | Recompensa não voltou até 2021 |
| 16 | Observing the "Burn Jita" Player Event | CCP | https://www.eveonline.com/news/view/observing-the-burn-jita-player-event | EVE abr/2012 | A | Resposta da CCP ao gank em massa |
| 17 | Introducing The Bounty Bid | Jogador (fórum oficial) | https://forums.eveonline.com/t/introducing-the-bounty-bid/519299 | EVE set–dez/2026 | C | Crítica de autocobrança persiste |
| 18 | Tibia Manual — Combat | CipSoft | https://www.tibia.com/gameguides/?subtopic=manual&section=combat | Tibia atual | A | Caveiras, limiares, proteção, party |
| 19 | Death Penalty / Bless (trecho) | TibiaWiki (Fandom) | https://tibia.fandom.com/wiki/Death_Penalty | Tibia atual | B | Bênçãos e perda |
| 20 | War System (repost de notícia oficial; trecho) | TibiaVIP / OTLand | https://tibiavip.app/home/news?id=6364 | Tibia out/2009 | C | Guerra de guilda |
| 21 | Retro PvP preview (trecho) e Random Hints | OTLand / TibiaWiki | https://otland.net/threads/retro-pvp-preview-next-week.222628/ | Tibia 2014–2017 | C | Retro PvP; reforma de 2014 |
| 22 | Bot for claiming spawns (trecho) | Comunidade (suporte Discord) | https://support.discord.com/hc/en-us/community/posts/360056526711-Bot-for-claiming-spawns | Tibia, sem data | C | Reserva informal de spots |
| 23 | Classic MMORPG Tibia Announces Overhaul Of Hunting System (trecho) | MMOBomb | https://www.mmobomb.com/news/classic-mmorpg-tibia-announces-overhaul-of-hunting-system | Tibia inverno 2025 | B | Tarefas de caça (não é fila) |
| 24 | PK System Changes 6/3/2020 | Juji (CM) via DevTrackers | https://devtrackers.gg/lineageii/p/f8182d0d-pk-system-changes-6-3-2020 | Lineage II Classic NA, 2020 | A | Debuffs, Correntes, limites |
| 25 | Lineage II: Classic – Chronicle 1.5 Patch Notes (trecho) | NCSoft | https://www.lineage2.com/news/lineage-ii-classic-launch-patch-notes | L2 Classic 2018 | A | Perda de item do caótico |
| 26 | Wild Horizons Patch Notes (trecho) | NCSoft | https://www.lineage2.com/news/wild-horizons-patch-notes | L2 Classic (data não exibida) | A | Loot do último atacante |
| 27 | Epic Boss Windows and Scouting (trecho) | GuildOrder | https://guildorder.com/games/lineage_2/wiki/epic-boss-windows-and-scouting | L2 várias versões | C | Janelas e vigia |
| 28 | Hell System Suspended! Chaotic Death Still Requires Caution | Inven Global | https://www.invenglobal.com/articles/27149/hell-system-suspended-chaotic-death-still-requires-caution | Lineage Classic, 13/10/2026 | B | Inferno suspenso |
| 29 | PK Changes | Webzen | https://muonline.webzen.com/en/gameinfo/guide/detail/76 | MU Season 9 | A | Pontos, queda de item, restrições |
| 30 | PvP mechanics | MU Online Fanz | https://muonlinefanz.com/guide/systems/pvp-mechanics | MU recente (sem season) | C | Autodefesa, Vulcanus, Gens, duelo |
| 31 | What is Chaos Castle? | Webzen | https://muonline.webzen.com/en/gameinfo/guide/detail/119 | MU (sem data) | A | Evento nivelado |
| 32 | Event: The Golden Force (trecho) | Webzen | https://muonline.webzen.com/en/news/events/20935/event-the-golden-force | MU mai/2016 | A | Horários de invasão |
| 33 | White Wizard / Kundun (trecho) | Guias de servidores privados (muold, DemonicMU) | https://muold.gitbook.io/guias/invasoes/white-wizard | Prática de servidores privados | C | Respawn e loot divergentes |
| 34 | Albion Online guide to zones and flagging | Albion Free Market | https://albionfreemarket.com/articles/view/albion-online-guide-to-zones-and-flagging | Albion 2025–2026 | C | Zonas, reputação, transporte |
| 35 | Albion Online Explains the Zone and Flagging System (trecho) | MMOHuts | https://mmohuts.com/news/albion-online-explains-the-zone-and-flagging-system | Albion 2015 | B | Bandeira hostil |
| 36 | Weeks after the massive Galahad update... (trecho) | GameWatcher | https://www.gamewatcher.com/news/2017-05-04-weeks-after-the-massive-galahad-update-albion-online-is-already-planning-more-big-changes | Albion mai/2017 | B | Ajuste de reputação |
| 37 | Albion Online Game Director Talks About The New Faction Warfare System | MMOs.com | https://mmos.com/news/albion-online-faction-warfare-part-1 | Albion jul/2018 | B | Guerra de facção |
| 38 | Albion Online Call to Arms update (trecho) | WorthPlaying | https://worthplaying.com/article/2021/3/2/news/124473-albion-online-call-to-arms-update-planned-for-later-this-month/ | Albion mar/2021 | B | Bandit Assault |
| 39 | Albion Online's upcoming faction battle standards... (trecho) | Massively OP | https://massivelyop.com/2026/02/17/albion-onlines-upcoming-faction-battle-standards-turns-you-into-the-pvp-objective/ | Albion fev/2026 | B | Estandartes roubáveis |
| 40 | Silkroad Online developer interview for Legend 7 update | Ten Ton Hammer | https://www.tentonhammer.com/articles/silkroad-online-developer-interview-for-legend-7-update | Silkroad abr/2011 | B | Triângulo inativo; Mercador apagado |
| 41 | The Job System and Caravan Runs | GuildOrder | https://guildorder.com/games/silkroad_online/wiki/the-job-system-and-caravan-runs | Silkroad (geral) | C | Papéis, uniforme |
| 42 | Metin2 kingdom guides (Shinsoo/Chunjo/Jinno) (trecho) | Gameforge | https://gameforge.com/en-GB/games/metin2-shinsoo-reich-guide.html | Metin2 atual (promocional) | A | Reinos, guerra mensal |
| 43 | What are Metin Stones in Metin2? (trecho) | Gameforge | https://gameforge.com/en-GB/games/metin2-metinsteine.html | Metin2 atual (promocional) | A | Pontos fixos, pergaminho |
| 44 | The Striker Awakens In Black Desert Online, PK Karma Loss Doubled | MMOs.com | https://mmos.com/news/striker-awakens-black-desert-online-pk-karma-loss-doubled | BDO global, 21/06/2017 | B | Karma dobrado e reação |
| 45 | Black Desert is becoming more of a PvE MMORPG... | MeinMMO | https://mein-mmo.de/en/black-desert-is-becoming-more-of-a-pve-mmorpg-significantly-restricting-open-world-pvp,1014113 | BDO Coreia, 27/07/2023 | B | Restrições e motivo declarado |
| 46 | Wiki oficial — karma e penalidade de morte (trecho) | Pearl Abyss | https://www.naeu.playblackdesert.com/en-us/Wiki?wikiNo=333 | BDO atual | A | Perda de aprimoramento; guardas |
| 47 | BDO PvP server (trecho) | WorthPlaying | https://worthplaying.com/article/2017/9/13/news/105235/ | BDO set/2017 | B | Servidor PvP sem perda de karma |
| 48 | Honor system (Classic) | Warcraft Wiki | https://warcraft.wiki.gg/wiki/Honor_system_(Classic) | WoW 1.4–1.12 (2005) e Classic | B | Honra, morte desonrosa |
| 49 | Battle for Azeroth Preview: War Mode, PvP Talents, and More | Blizzard | https://worldofwarcraft.blizzard.com/en-us/news/21901729/ | WoW jun/2018 | A | War Mode |
| 50 | War Mode (trecho) | Warcraft Wiki | https://warcraft.wiki.gg/wiki/War_Mode | WoW 8.1.0, 11/12/2018 | B | Bônus para a minoria |
| 51 | Addressing Population Concerns in WoW Classic, post 88 | Kaivax (gerente de comunidade da Blizzard; cargo não exibido na página) | https://us.forums.blizzard.com/en/wow/t/499746/88 | WoW Classic, 17/04/2020 | A | Temporizador por camada |
| 52 | Classic World Boss Policy Clarification | Jogadores + suporte Blizzard | https://us.forums.blizzard.com/en/wow/t/classic-world-boss-policy-clarification/193166 | WoW Classic 2019 | C | Sem política pública |
| 53 | World of Warcraft: Classic (trecho) | Warcraft Wiki | https://warcraft.wiki.gg/wiki/WoW_Classic | WoW Classic, Fase 2 em 12/11/2019 | B | Data da Fase 2; frase de Hazzikostas (sem fonte primária) |
| 54 | The Megaserver System: World Bosses and Events | ArenaNet | https://www.guildwars2.com/en/news/the-megaserver-system-world-bosses-and-events/ | GW2, 03/04/2014 | A | Horário fixo e motivos |
| 55 | Dynamic event (trecho) | Guild Wars 2 Wiki | https://wiki.guildwars2.com/wiki/Event | GW2 2012+ | B | Escala e crédito compartilhado |
| 56 | GDC Austin: Mythic's Hickman Shares Warhammer Online's Biggest Mistakes | Game Developer | https://gamedeveloper.com/game-platforms/gdc-austin-mythic-s-hickman-shares-i-warhammer-online-i-s-biggest-mistakes | WAR, 16/09/2009 | B | Missões públicas e erros |
| 57 | Mythic owns up to Warhammer Online contribution problem | Engadget/Massively | https://www.engadget.com/2008/12/06/mythic-owns-up-to-warhammer-online-contribution-problem/ | WAR, 06/12/2008 | B | Erro de contribuição |
| 58 | Warhammer Online Public Quests – A Good Idea Gone Bad (trecho) | Lorehound | https://lorehound.com/?p=15327 | WAR 2008–2009 | C | Crítica à rolagem |
| 59 | Realm Vs Realm | Broadsword (DAoC) | https://www.darkageofcamelot.com/?p=2680 | DAoC atual | A | Fortalezas, relíquias, Darkness Falls |
| 60 | ArcheAge highlights its trade mission mechanics | Engadget/Massively | https://www.engadget.com/2014-08-11-archeage-highlights-its-trade-mission-mechanics.html | ArcheAge ago/2014 | B | Pacotes de comércio |
| 61 | New World Ditches Full-Loot Free-For-All PvP... | MMOs.com | https://mmos.com/news/new-world-ditches-full-loot-free-for-all-pvp-in-favor-of-more-controlled-pvp-fights | New World, 20/01/2020 | B | Motivo da mudança |
| 62 | Loot Distribution Rules | NCSoft/Amazon (Throne and Liberty) | https://www.playthroneandliberty.com/en-us/news/articles/loot-distribution-rules | TL, 05/11/2024 | A | Contribuição Paz × Conflito |
| 63 | Tico Talks October Update 2024 (trecho) | Maxroll | https://maxroll.gg/throne-and-liberty/news/tico-talks-october-update-2024 | TL out/2024 | B | Loot preso por 10 min |
| 64 | How to Play — basic system (MVP) | Gravity (Ragnarok Online) | https://renewal.playragnarok.com/gameguide/HowToPlay_basicsystem05.aspx | RO (renewal) | A | Regra do MVP |
| 65 | We now know how New World was quickly converted from PvP to PvE (trecho) | MeinMMO | https://mein-mmo.de/en/we-now-know-how-new-world-was-quickly-converted-from-pvp-to-pve,472572 | New World 2020 | B | Fala sobre servidores só de PvP |

Contagem por grau: **A = 25**, **B = 28**, **C = 12** (total 65; 26 delas lidas só em trecho de busca).
