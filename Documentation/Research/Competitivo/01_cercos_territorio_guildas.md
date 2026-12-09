# Pesquisa competitiva 01 — Cercos de castelo, guerra territorial e guerra de guildas

- **Data de acesso de todas as fontes:** 2026-12-09
- **Natureza:** estudo de padrões e problemas de design. Não é proposta de regra nem de valor para o projeto.
- **Convenções:** números entre colchetes, como [12], apontam para a bibliografia (seção 7). **Confirmado** = dito pela fonte citada e lido na página. **Confirmado (resumo)** = visto só no resumo do buscador, porque a página bloqueou o acesso (403/402); confiança menor. **Hipótese** = inferência minha, sem fonte que a afirme. Graus de fonte: A (oficial ou do desenvolvedor), B (wiki mantida ou imprensa especializada), C (fórum, relato, espelho).
- **Aviso de versão:** regras de cerco mudam muito entre versões e servidores. Cada dado traz a época a que se refere. Material de servidores privados não foi usado como regra oficial.

---

## 1. Resumo executivo

1. **Janela fixa ou escolhida pelo defensor funciona melhor que janela aberta.** Onde a captura podia acontecer a qualquer hora, ela se concentrou na madrugada (WAR, 2009: a maioria dos travamentos de zona entre 2h e 6h da América do Norte [35]). EVE (2015) passou a deixar o defensor escolher 4 h diárias de vulnerabilidade [19]; Albion (2024) usa 6 períodos fixos por dia [17].
2. **A vantagem do defensor tende a sair do controle e precisa ser medida.** New World mediu 80% de vitórias de defensor e reduziu a guerra de 50v50 para 40v40, com meta declarada de ~60% (2022) [46]. Black Desert (2018) admitiu que defender um castelo era muito mais fácil que atacar [30].
3. **Limite formal de aliança é contornado. Custo crescente por território é a alternativa mais citada.** Albion testou teto de 300 por aliança, desistiu em seis dias e trocou por manutenção e penalidade de renda acima de 10 territórios (fev/2020) [13][14]. Throne and Liberty cortou alianças de 4 para 2 guildas (set/2025) [45].
4. **Objetivos secundários dão às guildas menores algo a disputar.** Exemplos: postos avançados (Albion, 2019 [12]), pedras de saque que qualquer guilda captura (TL, 2024 [43][44]), fortalezas acessíveis a clãs de equipamento médio (Lineage II, 2008 [8]) e nós por tier com teto de atributos (BDO [29][30]).
5. **Mecânicas de compensação (rubber band) existem, mas são contestadas.** WoW reduziu o Tenacity e o trocou por paridade 1:1 na entrada (patch 4.0.3) [38]. DAoC enfraquece os guardas do reino que acumula relíquias (2012) [31].
6. **Teto de participantes resolve lag e desequilíbrio, mas custa a sensação de massa.** O teto por população de WAR (2009) reduziu as quedas do servidor e foi atacado como traição ao "RvR massivo" [34]. EVE preferiu desacelerar o relógio do jogo (TiDi) a limitar o número de jogadores [21].
7. **Vagas limitadas são manipuladas.** No MU (2015), defensores inscreveram guildas aliadas como atacantes para ocupar as vagas [2]. Em New World (2021), territórios foram entregues sem luta em acordos [47].
8. **Mudança de regra que pareça neutra pode favorecer o maior.** Lineage Classic (2026) acrescentou portões aos castelos, e o resultado foi o monopólio de 3 castelos na maioria dos servidores [9].
9. **Benefício que se acumula agrava o monopólio.** Exemplos: Aden recebia impostos dos outros castelos (Lineage II C1) [6]; o buff semanal do obelisco no MU Arca War vale para toda a guilda [4]. O efeito exato não foi medido por nenhuma fonte (Hipótese).
10. **Recompensa individual por participação mantém o perdedor jogando.** Badges a todo inscrito online na Territory War (L2 Gracia) [7]; mercenários sem clã [7]; WoE TE com equipamento alugado para normalizar a força [42].
11. **Remover o formato pequeno sem substituto gera rejeição.** Albion encerrou o campeonato da Crystal League (2023) com a justificativa de concentrar os jogadores em atividades grandes de guilda, e a imprensa registrou reação negativa [15].
12. **Performance é restrição de design, não detalhe técnico.** WAR removeu fortalezas por serem "lentas e chatas" e passou a ter cidades sitiadas o tempo todo (2009) [36]. ArcheAge lançou muralhas de 1 milhão de HP contra armas de cerco de 1 de dano (2014) [51].
13. **Ciclos curtos com redistribuição atacam o desequilíbrio de população.** GW2 trocou servidores fixos por equipes refeitas a cada temporada a partir das guildas, em beta permanente desde 14/06/2024 [24][26].
14. **Recompensa para o vencedor ligada a PvE de acesso exclusivo cria motivo real para disputar.** Vault of Archavon no Wintergrasp [38]; dungeon de guilda e baús diários no WoE [41]; Darkness Falls no DAoC (Confirmado (resumo)).
15. **Lacuna comum:** nenhum desenvolvedor publicou dado de longo prazo sobre a duração dos monopólios. As evidências são notas de mudança e cobertura de imprensa.

---

## 2. Tabela comparativa

"n.e." = não encontrado em fonte verificável.

| Jogo (época) | Formato | Frequência | Escala | Quem pode atacar | Condição de vitória | Benefício do dono | Mecanismo antimonopólio | Problema conhecido |
|---|---|---|---|---|---|---|---|---|
| MU Online — Castle Siege (guia oficial atual) [1][2] | Cerco a 1 castelo, ataque contra defesa; neutros podem entrar | Semanal; batalha sáb 21h–23h UTC, depois de inscrição, entrega de Mark of Lord e preparação | 3 guildas com melhor ranking, mais as aliadas | Mestre de guilda nível ≥200, guilda com ≥20 membros, aliança obrigatória para usar as funções do castelo; ranking por Mark of Lord, membros e nível do mestre | Mestre carimba o selo no pedestal da Dragon Tower por 30 s sem ser interrompido; vale o selo presente no fim | Imposto nos NPCs mercadores (ajustável a partir de 2 h após o cerco), saque de até 50.000.000 zen por operação, passagem por Loren Canyon | Só o funil de 3 vagas; n.e. outro | 2015: defensores inscreveram guildas aliadas também como atacantes para dominar as vagas [2] |
| MU Online — Arca War (era eX700) [4][5] | Disputa de obeliscos entre guildas | Semanal (ter 05:00 GST, 30 min) [4]; outra página oficial cita quarta-feira [5] | Até 6 guildas por servidor; 10 a 20 membros cada | Ordem de chegada; exige >10 Sign of Lord | Manter obeliscos no fim; barreiras exigem membros parados juntos | Buff de 1 semana (+20% EXP e drop) para todos os membros, inclusive quem não lutou; +20% de drop em Acheron | Obelisco retomado tem menos HP (300 mil contra 500 mil) | n.e. |
| Lineage II — C1 (2004) [6] | Cerco a 5 castelos | O senhor escolhe a data; posse de até 2 semanas; 2 h por cerco | n.e. teto de clãs | Clã nível ≥4 para ser dono; clã menor e jogador sem clã podem lutar sem vencer | Líder do clã interage com a relíquia pelo tempo exigido; ataque reinicia o tempo | Imposto nas lojas NPC; Aden recebe impostos dos outros 4 castelos; mercenários NPC | Posse com prazo; n.e. outro | Alianças dominantes por servidor (relato de 2008 [8]) |
| Lineage II — Gracia Final (2009) [7] | Territory War (wards) mais cerco a castelos mais fortalezas | Territory War sáb 20h–22h CST e cerco dom, no mesmo ciclo de 2 semanas | Aberto a indivíduos | Qualquer personagem nível ≥40 com 2ª classe, inclusive mercenário sem clã | Capturar wards e levar ao próprio castelo | Skills por ward retida; badges como moeda; posse de fortaleza passou de 75 h para 168 h | Participação individual; recompensa a todo inscrito online | Posse de fortaleza curta demais (crítica de 2008 [8], depois ampliada [7]) |
| Lineage Classic (NCSoft, 2026; não é Lineage II) [9] | Cerco a castelos | n.e. | Facções de servidor | n.e. | n.e. | n.e. | Portões extras para obrigar a defesa a se dividir | Os portões favoreceram as facções grandes: monopólio de 3 castelos [9] |
| Albion Online (2019 a 2024) [10]–[17] | Territórios no mundo aberto, castelos, postos avançados, hideouts | Prime time diário; fortificações vulneráveis em 6 períodos fixos por dia (2024) | Ilimitada, com debuff acima de 25 aliados na zona (2020) | Guilda que vence os guardas e desafia o território | Vencer a luta na torre durante o prime time | Energia, pontos de temporada, buff e acesso ao hideout | Debuff de zerg; fila inteligente de cluster; manutenção e penalidade de renda acima de 10 territórios; postos avançados; raides de energia | Grandes alianças dominando o Outlands (diretor do jogo, 2020 [13]) |
| EVE Online (2014 a 2024) [18]–[23] | Soberania por sistema, estruturas e nós de comando | Janela diária de 4 h escolhida pelo defensor; reforço de ~48 h | Ilimitada; TiDi sob carga | Qualquer um com Entosis Link | 10 capturas de nó sem disputa no evento | Upgrades de sistema e recursos (Equinox) | Fadiga de salto; multiplicador de defesa por ocupação de até 4x; janela do defensor | Projeção de poder dos grandes blocos; fadiga muito punitiva, aliviada em 95% em 2018 |
| Guild Wars 2 — WvW (2012 a 2024) [24]–[28] | 3 equipes, mapas persistentes | Partidas semanais; temporadas de equipe | Limitada por fila de mapa | Equipes formadas por matchmaking de guildas (2024) | Pontuação ao longo da semana | n.e. (não é posse de longo prazo) | Reembaralhar equipes a cada temporada; World Linking antes | Desequilíbrio de população e de cobertura por fuso [24][27] |
| Black Desert Online (KR 2018; NA/EU atual) [29][30] | Node War diário mais Conquest War semanal | Node War todo dia exceto sábado; Conquest no sábado (NA/EU) | 25 a 75 por guilda conforme tier e dia | Guildas ou alianças; T1 e T2 com teto de atributos | Ocupação: manter o forte no fim. Construção: destruir os outros fortes | Impostos de bilhões de prata; benefício de investimento em nó dobrado por 1 semana | Tiers com teto de atributos; vagas por dia; quem perde não perde o nó inferior (KR 2018); União de até 100 jogadores | Defesa muito mais fácil e menos batalhas (Season 4, KR) [30] |
| DAoC (2001; mudanças de 2012) [31]–[33] | RvR entre 3 reinos, keeps e relíquias | Contínuo | Massiva | Qualquer jogador de reino rival | Tomar keeps e levar relíquias | Bônus de relíquia; acesso a Darkness Falls para o reino com mais keeps (Confirmado (resumo)) | Guardas mais fortes conforme os keeps mantidos e mais fracos conforme as relíquias acumuladas (2012) | Complexidade difícil de entender (produtor, 2012 [31]) |
| Warhammer Online (2008 a 2010) [34]–[37] | RvR em zonas, fortalezas e cerco de capital | Contínuo | Massiva com tetos de população na fortaleza (2009) | Facção rival | Travar zonas e chegar à capital | Acesso à capital e a recompensas | Tetos de população; sistema "underdog" anunciado | Lag nas fortalezas; capitais sitiadas o tempo todo; capturas de madrugada |
| WoW — Wintergrasp (2008 a 2019) [38]–[40] | Batalha de mundo aberto por fortaleza | A cada ~2h30 | 120 por facção com fila (3.2.0); paridade 1:1 (4.0.3) | Facção que não controla | Atacante: abrir 3 muros e tocar a relíquia. Defensor: segurar 30 min | Raide Vault of Archavon; moedas; vendedores | Tenacity (até 4.0.3); veículos mais fáceis para o ataque de facção que perde sempre | Desequilíbrio de facção; quedas de servidor no lançamento do 3.0.8 |
| Ragnarok Online — WoE (iRO atual) [41][42] | Guildas disputam castelos (Emperium) | 2 a 3 janelas semanais de 1 a 2 h | n.e. teto (depende do servidor) | Guildas com a habilidade de aprovação oficial | O último golpe no Emperium; quem tem o castelo no fim fica até o próximo WoE | Baús diários conforme o investimento em Commerce; dungeon de guilda | WoE TE com classes restritas e equipamento alugado | n.e. em fonte A/B |
| Throne and Liberty (2024 a 2025) [43]–[45] | Cerco ao castelo de Stonegard | A cada 2 semanas; 45 min mais 3 min de prorrogação | "Milhares" (texto oficial) | Guildas e alianças | O líder vira Usurpador e precisa sobreviver 3 min na sala do trono; vale quem estiver coroado no fim | Imposto, definição de taxas, entrega de impostos | Pedras de saque para qualquer guilda; alianças cortadas de 4 para 2 guildas (2025) | n.e. em fonte A |
| New World (2021 a 2022) [46][47] | Guerra por território | Por declaração | 50v50, reduzida a 40v40 (2022) | A companhia com mais influência | Capturar os pontos e o forte | Governar o assentamento (impostos) | n.e.; reduzir o tamanho para baixar a vitória do defensor | 80% de vitórias do defensor; entrega combinada de territórios |
| Tibia (2009 em diante) [48] | Guerra declarada entre guildas, sem território | Por acordo | Até 5 guildas oponentes ao mesmo tempo | O líder de guilda ativa declara e o outro aceita | Termos negociados (Confirmado (resumo), fonte C) | Pontos de ranking de guerra (Confirmado (resumo)) | Termos e penalidade acordados | n.e. |
| Metin2 (página atual da Gameforge) [49] | Guerra de guildas por desafio, 6 modos | Por desafio | n.e. | O líder desafia ou aceita | Depende do modo (pontos, 100 abates, bandeira etc.) | Terreno de guilda por leilão | Imposto diário; o terreno some após 9 dias sem pagamento | n.e. |
| Silkroad Origin Mobile (2025; produto diferente do Silkroad Online clássico) [50] | Fortress War por lance | Semanal, dom 20h–21h | 80 contra 80; até 2 guildas por aliança | O lance mais alto em depósito | Destruir ou manter o Fortress Heart | Renda diária para todos os membros; leilão só para quem lutou | 1 fortaleza por guilda; renda zerada a cada 4 semanas | n.e. |
| ArcheAge (2014) [51] | Cerco a castelos em Auroria | n.e. | n.e. | n.e. | n.e. | n.e. | n.e. | Muralhas de 1 milhão de HP contra armas de 1 de dano (relato do CEO da Trion) |

---

## 3. Fichas por jogo

### 3.1 MU Online (Webzen)

**Clássico (Castle Siege, desde a era Season 1, com Crywolf na sequência).** As regras detalhadas da época de lançamento não foram encontradas em fonte A. O guia oficial atual [1] é a melhor referência verificável:
- **Ciclo semanal em fases:** inscrição da guilda (dom e seg), entrega de Mark of Lord (ter), anúncio das qualificadas (qui), preparação (qui a sáb) e batalha (sáb 21h–23h UTC). Confirmado [1].
- **Funil:** só as 3 guildas com melhor ranking (Mark of Lord vale 5 pontos, mais o número de membros e o nível do mestre), com suas aliadas. Confirmado [1].
- **Entrada:** mestre nível ≥200, guilda com ≥20 membros, aliança obrigatória para usar as funções do castelo. Neutros podem entrar, mas não ganham o castelo. Atacante e defensor não sofrem penalidade de PK entre si, e só em Loren Valley. Confirmado [1].
- **Vitória:** o mestre carimba o selo no pedestal por 30 s sem ser interrompido. Vale o selo presente quando o cerco termina, de modo que o castelo pode trocar de mãos várias vezes na mesma batalha. Confirmado [1].
- **Benefício:** imposto nos NPCs mercadores, que o senhor ajusta a partir de 2 h depois do cerco (sem imposto durante a batalha); saque de até 50 milhões de zen por operação; manutenção e upgrades pagos do inventário do senhor. Confirmado [1]. Lord Mix e Land of Trials aparecem em guias de fãs e de servidores privados, mas não foram confirmados em fonte A.
- **Crywolf:** evento PvE de defesa (30 min) com consequência para o servidor inteiro. Na vitória, monstros 10% mais fracos fora de Land of Trial e +5% no sucesso de combinação de convites. Na derrota, NPCs evacuados e menos drop de Jewel of Guardian em Land of Trial. Confirmado [3]. É um exemplo de evento coletivo cujo resultado afeta todos, não só guildas.

**Moderno.**
- **Arca War** (era eX700, sem data exata na página): até 6 guildas por servidor, por ordem de chegada; 10 a 20 membros cada; obeliscos com barreiras que exigem membros parados juntos; buff semanal de +20% EXP e drop para todos os membros da guilda dona, inclusive quem não participou. Confirmado [4]. Há divergência entre páginas oficiais sobre o dia: terça [4] ou quarta [5].
- **O que deu errado:** em 19/06/2015, a Webzen avisou que uma defesa havia inscrito guildas da própria aliança também do lado atacante, para superar os invasores em número. A empresa chamou isso de trapaça, pôs GMs invisíveis acompanhando o cerco e ameaçou dar a recompensa aos invasores. Confirmado [2]. Foi uma reação de moderação, não uma mudança de regra.
- **Não encontrado:** dados oficiais sobre monopólio prolongado de castelo, limite de guildas por aliança no MU oficial e mudanças de regra do Castle Siege por temporada.

### 3.2 Lineage II (NCSoft)

**Clássico (C1, 2004).**
- 5 castelos; posse de até 2 semanas; o senhor escolhe a data do próximo cerco em até 24 h (senão vale a data padrão); cerco de 2 h. Confirmado [6].
- Clã nível ≥4 para ser dono; clãs menores e jogadores sem clã podem lutar, mas não ficam com o castelo. A inscrição de atacante fecha 24 h antes, e o senhor aprova os defensores. Confirmado [6].
- Vitória: o líder interage com a relíquia sagrada pelo tempo exigido, e qualquer ataque reinicia a contagem. Confirmado [6].
- Benefício: impostos nas lojas NPC, mercenários NPC comprados pelo senhor e controle dos portões. **Aden recebe impostos de Gludio, Dion, Giran e Oren.** Confirmado [6]. A ideia de que isso realimenta o domínio de quem tem Aden é Hipótese minha; nenhuma fonte mediu.
- Aliança: a nota de C1 diz que o máximo passou de 3 para 5 clãs. Confirmado [6]. Guias atuais falam em 3 clãs, o que mostra variação entre versões.

**Intermediário (Kamael/Hellbound/Gracia, 2007 a 2009).**
- **Fortalezas:** em 2008, líderes de clã disseram que as fortalezas eram acessíveis a clãs com equipamento grau B, mas que a posse de 72 h era "curta demais". Também relataram alianças que dominavam servidores inteiros. Confirmado [8] (opinião de jogadores, publicada pela NCSoft Europe).
- **Reação (Gracia Final, 2009):** posse de fortaleza ampliada de 75 h para 168 h; criação da **Territory War**. Confirmado [7]. A Territory War:
  - roda no sábado e o cerco no domingo, no mesmo ciclo de 2 semanas;
  - aceita qualquer personagem nível ≥40 com 2ª classe, inclusive **mercenário sem clã**;
  - não aplica perda de EXP nem de item a inscritos que morrem;
  - dá **badges a todo inscrito online**;
  - dá aos donos skills por ward retida.
  
  O objetivo declarado era criar uma relação complementar entre clãs e jogadores comuns e dar aos dois mais influência sobre a terra. Confirmado [7].

**Moderno / Classic:** não encontrei fonte A ou B legível com as regras atuais de cerco do Lineage II Classic. As páginas oficiais antigas redirecionam para o portal novo. Não confundir com o **Lineage Classic** (Lineage 1), onde, em 2026, portões novos deram a vitória às facções grandes ("monopólio de 3 castelos"), sem resposta oficial noticiada. Confirmado [9].

### 3.3 Albion Online (Sandbox Interactive)

Ficha em ordem de data, porque o sistema foi refeito várias vezes.
- **Temporada 7 (01/08/2019):** criação dos **Castle Outposts** para dar pontos de temporada a guildas menores e obrigar as grandes a dividir forças; janela de captura reduzida; ataques consolidados para evitar que o mesmo jogador entre em várias lutas GvG por dia. Confirmado [12].
- **Queen (20/01/2020):**
  - territórios deixam o GvG 5v5 e passam a ser conquistados no mundo aberto, no prime time, com várias guildas na mesma disputa;
  - **debuff de eficácia acima de 25 aliados na mesma zona**;
  - **fila inteligente** para impedir que um grupo bloqueie um território inteiro;
  - hideouts (bases de guilda), que só a guilda dona do território pode atacar;
  - as áreas mais valiosas passam para o centro do mapa, atacável de todos os lados.
  
  Confirmado [10][11].
- **Alianças (fev/2020):** o diretor do jogo disse que as grandes alianças ainda dominavam o Outlands e pressionavam os grupos menores a entrar nelas, criando "poucos blocos de poder muito grandes". O plano era limitar a aliança a 300 jogadores e desligar o compartilhamento de pontos [13]. Seis dias depois o plano mudou: **sem teto**, porque ele expulsaria coletores e comerciantes de suas guildas. No lugar entraram **manutenção paga em energia para alianças com 10 ou mais territórios** (quem não paga perde o território) e **renda menor de prata e fama acima de 10 territórios**. Confirmado [14]. O próprio diretor previu que as alianças sobreviveriam como pactos informais de não agressão [13].
- **Crystal League (30/08/2023):** fim do campeonato oficial e dos pontos de temporada na liga regular, para concentrar os jogadores nas atividades grandes de guilda. A imprensa registrou que os jogadores não se convenceram. Confirmado [15].
- **Crystal Raiders (09/01/2024):** **raides de energia** sem aviso, com 30 min para levar a energia roubada para casa. É uma alternativa de baixo risco à conquista, para que guildas pequenas enfrentem as grandes. Confirmado [16].
- **Foundations (15/04/2024):** muralhas, portões e guardas; fortificações vulneráveis em **6 períodos fixos por dia**; baús que enchem com o PvE da área; objetivo declarado de dar chance às guildas menores. Confirmado [17].
- **Não confirmado:** o estado atual (2025–2026) do sistema de temporadas de guilda e se o debuff de zerg continua com o mesmo valor.

### 3.4 EVE Online (CCP)

- **Phoebe (04/11/2014):** fadiga de salto para reduzir a projeção de poder dos grandes blocos. O balanço de 03/03/2015 registrou alta forte de população em nullsec, alta de abates concentrada em parte do mapa e trocas de soberania cerca de 4 vezes acima do nível anterior. Capitais ficaram "empatadas". Confirmado [18].
- **Fase Dois / "Fozzie Sov" (blog de 03/03/2015, lançamento previsto para junho de 2015).** Problemas declarados: moer HP de estrutura exigia frota grande ou capitais e impunha um tamanho mínimo às alianças; o tédio era usado como arma. As soluções:
  - **janela de vulnerabilidade de 4 h diárias escolhida pelo defensor**;
  - **reforço de ~48 h**, com saída sorteada dentro da janela;
  - **nós de comando** espalhados pela constelação (10 capturas sem disputa vencem);
  - **multiplicador de defesa por ocupação de até 4x**, para que sistemas habitados sejam "muito mais fáceis" de defender que sistemas abandonados.
  
  Confirmado [19].
- **Ajuste (21/02/2018):** teto de fadiga reduzido em 95% (de 4 dias para 5 h; recarga de 9,6 h para 30 min), porque a fadiga era uma das mecânicas "menos satisfatórias". Também foram ajustados o Entosis Link e os nós (de 5 para 4 iniciais, de 5% para 7% por captura). Confirmado [20].
- **Lag (TiDi, blog de 22/04/2011):** em vez de limitar jogadores, o relógio do jogo desacelera sob carga. **Os timers de reforço não são desacelerados**, para não serem manipulados. O próprio blog admite que lutas de tamanho ilimitado não são resolvidas. Confirmado [21].
- **Equinox (2024):** recursos de sistema (energia e força de trabalho) e skyhooks que podem ser atacados ou roubados, para mexer no status quo de nullsec. Confirmado [22]. O ajuste de setembro de 2024 baixou custos para depender menos de "poder econômico esmagador". Confirmado (resumo) [23].

### 3.5 Guild Wars 2 — World vs World (ArenaNet)

- **Problema declarado (2018):** servidores com populações diferentes geravam partidas desiguais; o World Linking (juntar servidores pequenos a grandes) ajudou pouco; a cobertura por horário era desigual. Confirmado [27].
- **Proposta (10/09/2021):** acabar com os servidores fixos e montar equipes por matchmaking a partir da guilda escolhida pelo jogador, a cada temporada de até 8 semanas. Alianças de guildas ficariam para a fase 2, com teto planejado de ~500. Confirmado [24].
- **Beta (jan–fev/2024):** problemas de fila ("Map Is Full"), partidas e cobertura de fuso ainda desequilibradas, perda da comunidade de servidor. Confirmado [25].
- **Desde 14/06/2024:** "beta sempre ligado"; limite de guildas por conta passou de 5 para 6. Confirmado [26].
- **Alianças despriorizadas (set/2023) e temporada reduzida para 4 semanas (nov/2023):** Confirmado (resumo) [28]. Não verificado na página.

### 3.6 Black Desert Online (Pearl Abyss)

- **KR, Season 5 (2018):** a Pearl Abyss admitiu que defender um castelo era muito mais fácil que atacar, que guildas fortes com castelo eram difíceis de desafiar, que não havia aliança oficial e que o número de batalhas caía. As mudanças:
  - **nós por tier**, para baixar a barreira de entrada das guildas pequenas;
  - quem perde a tentativa de subir de tier **não perde o nó que já tem**;
  - **União (aliança) de até 100 jogadores**;
  - promessa de chance igual entre ataque e defesa.
  
  Confirmado [30].
- **NA/EU (wiki oficial, atual):**
  - Node War todo dia exceto sábado, quando há Conquest War;
  - **teto de participantes por tier e por dia** (T1: 25 a 30; T2: 40 a 50; T3: 55 a 75);
  - **teto de atributos** em T1 e T2, sem limite em T3;
  - a guilda dona pode participar até 6 vezes por semana;
  - recrutamento bloqueado perto da guerra;
  - impostos em bilhões de prata.
  
  Confirmado [29].
- **Não encontrado:** dados oficiais sobre monopólio de castelo e lag nas versões ocidentais.

### 3.7 Dark Age of Camelot (Mythic/Broadsword)

- **Clássico:** RvR entre 3 reinos por keeps e relíquias. Jacobs (2010) atribui o formato de 3 reinos ao *Air Warrior* e admite "más decisões de design" em *Trials of Atlantis*. Confirmado [33].
- **Mudanças de 2012:**
  - templos de relíquia removidos; relíquias movidas para keeps internos;
  - **guardas mais numerosos quanto mais keeps o reino mantém no próprio território**;
  - **guardas do reino que tem mais relíquias ficam mais fracos**;
  - o portador da relíquia é anunciado a todos e fica mais lento.
  
  A justificativa foi a complexidade: o jogador precisa entender a situação de imediato. Confirmado [31][32].
- **Acesso a Darkness Falls pelo número de keeps, e bônus de relíquia de 5%:** Confirmado (resumo), em notas de patch antigas cujas páginas não abriram (402).

### 3.8 Warhammer Online (Mythic/EA)

- **Out/2008:** a primeira tomada de capital veio menos de duas semanas após o lançamento, antes do que a Mythic esperava. Confirmado (resumo), sem página lida.
- **Jan/2009:** tetos de população nas fortalezas (jogadores de rank baixo mandados de volta ao acampamento) reduziram quedas do servidor. Um crítico disse que o teto contrariava a identidade de "RvR massivo" e tirou a guilda do jogo. Confirmado [34].
- **Mar/2009 (patch 1.2, Zone Domination):** zonas eram difíceis de tomar e fáceis de defender. Depois da mudança, as capturas dobraram, mas a maioria dos travamentos acontecia entre 2h e 6h da América do Norte, levantando suspeita de "capturas ninja" de madrugada. O levantamento é de um jogador, sobre dados do site oficial. Confirmado [35].
- **Nov/2009:** fortalezas removidas por serem lentas e chatas, o que deixou as capitais sitiadas o tempo todo ("all city siege all the time"). Correções emergenciais: etapas pela metade, recuperação de rank mais rápida e cenários de volta para quem estava fora do cerco. A imprensa disse que tratavam o sintoma. Confirmado [36].
- **Abr/2010 (1.3.5):** cerco redesenhado com pontos de controle em cascata e menos PvE. Confirmado [37].

### 3.9 World of Warcraft — Wintergrasp e PvP de objetivo

- **Lançamento (3.0.2, 14/10/2008):** batalha de mundo aberto a cada ~2h30; o controle dá a raide Vault of Archavon e moedas. Confirmado [38].
- **Patch 3.0.8 (20/01/2009):** a zona derrubou servidores no dia e ficou desligada até os reinícios. O Tenacity foi reduzido (vida e cura de 25% para 18%, dano de 18% para 14%), e a relíquia passou a ser tocada na hora. Confirmado (resumo) [40]; a mudança da relíquia está confirmada [38].
- **Patch 3.1:** oficinas capturáveis pela defesa, mais NPCs na fortaleza e **timer que continua depois de queda do servidor**. Confirmado [39].
- **Patch 3.2.0:** fila obrigatória, nível 75 e **120 por facção**. Confirmado [38].
- **Patch 3.3.3:** ajuda à facção em desvantagem disparada só após 2 defesas seguidas. Confirmado [38].
- **Patch 4.0.3:** **paridade 1:1 na entrada** no lugar do Tenacity. Confirmado [38].
- **Patch 8.1.5:** virou campo de batalha épico 40v40. Confirmado [38].
- **Tol Barad e Alterac Valley:** não encontrei fonte legível (a página de Tol Barad era só de história do mundo).

### 3.10 Ragnarok Online — War of Emperium (iRO)

- O castelo vai para quem acerta o último golpe no Emperium e fica com a guilda que o tiver no fim, até o próximo WoE. Há janelas semanais fixas por servidor, baús diários proporcionais ao investimento em Commerce e uma dungeon de guilda. Confirmado [41].
- **WoE TE (Training Edition):** castelos separados, classes restritas, vários itens e skills desligados e **equipamento alugado por 24 h** que só vale lá. É uma forma de igualar a força para quem não está no topo. Confirmado [42]. O iRO Wiki não descreve mecanismo antimonopólio no WoE principal [41].

### 3.11 Throne and Liberty (NCSoft/Amazon)

- **Cerco a cada 2 semanas** (primeiro em 17/11/2024); 45 min mais 3 min de prorrogação; o líder vira Usurpador e precisa sobreviver 3 min na sala do trono. Uma captura não garante a vitória: vale quem estiver coroado no fim. Confirmado [43][44].
- **Pedras de saque** capturáveis por qualquer guilda, que tiram recursos do cofre a cada 5 min, e zonas descritas como disputáveis por guildas menores. Confirmado [43][44].
- **03/09/2025 (update 2.26.0):** alianças cortadas de **4 para 2 guildas**; as alianças existentes foram desfeitas. A nota não dá o motivo e diz que a equipe vai acompanhar a reação, porque há "várias opiniões sobre limites de aliança". Confirmado [45]. É o caso mais próximo de um projeto com alianças de 4 guildas.

### 3.12 New World (Amazon)

- **19/10/2021:** territórios entregues sem luta em acordo entre companhias, e derrotas propositais para tirar um governador. Antes do lançamento, o diretor de arte havia previsto enganos e alianças temporárias como parte do jogo. Confirmado [47].
- **Mar/2022:** guerras de 50v50 para 40v40, porque **os defensores venciam ~80%** e a meta era **~60%**. Os defensores também deixaram de renascer nos pontos de captura. Foi apresentado como experimento. Confirmado [46]. O resultado final não foi encontrado.
- **Bloqueio de 72 h para sair de companhia contra "companhias de fachada":** visto só em manchete e resumo; não verificado.

### 3.13 Tibia (CipSoft)

- **23/10/2009:** sistema de guerra declarada. O líder declara pela página da guilda, com até 5 guildas oponentes ao mesmo tempo, para permitir guerra mesmo em mundos com sistema de caveiras (skull). Os termos negociados (duração de 7 a 180 dias, limite de abates de até 1.000, pagamento do perdedor) aparecem em resumo de espelho. Confirmado (resumo), fonte C [48].
- **"Dominar cidade":** não encontrei mecânica oficial. Parece prática social de servidores open PvP (Hipótese).

### 3.14 Metin2 (Gameforge)

- Guerra de guildas por desafio e aceite, com 6 modos (campo com pontos por nível do abatido, arena até 100 abates, bandeira etc.). Ranking sobe para quem vence e cai para quem perde. Confirmado [49].
- Terreno de guilda por leilão, com imposto diário; após **9 dias sem pagamento o terreno é dissolvido**. Confirmado [49]. A guerra de reinos não está descrita na página.

### 3.15 Silkroad

- **Silkroad Online clássico (Joymax):** regras do Fortress War não confirmadas em fonte A/B.
- **Silkroad Origin Mobile (produto diferente, 22/12/2025):**
  - lance em depósito define quem declara guerra;
  - **80 contra 80**, até 2 guildas por aliança, 1 fortaleza por guilda;
  - renda para todos os membros e leilão só para quem lutou;
  - **renda zerada a cada 4 semanas**.
  
  Confirmado [50]. Serve só como exemplo de desenho, não como prova do Silkroad clássico.

### 3.16 ArcheAge

- **Dez/2014:** o CEO da Trion relatou muralhas de 1 milhão de HP contra armas de cerco de 1 de dano na primeira leva de cercos. Confirmado [51].
- **Declaração de cerco por leilão:** não verificado em página legível.

---

## 4. Padrões e antipadrões

### Padrões que funcionaram, ou que os desenvolvedores mantiveram

| # | Padrão | Que problema ataca | Jogos | Fontes | Ressalva |
|---|---|---|---|---|---|
| P1 | Janela de ataque fixa ou escolhida pelo defensor | Captura de madrugada, cerco sem defensor, fuso | EVE (4 h do defensor), Albion (6 períodos por dia, prime time), BDO e MU (horário fixo) | [19][17][29][1] | Horário fixo único exclui quem joga em outro fuso. GW2 cita a cobertura por fuso como problema não resolvido [25] |
| P2 | Posse com prazo e redisputa periódica | Posse eterna | MU (semanal), L2 (2 semanas), TL (2 semanas), WoE (até o próximo WoE) | [1][6][43][41] | Ciclo curto cansa a defesa; L2 ampliou a posse de fortaleza que era curta demais [7][8] |
| P3 | Defesa mais fácil para quem ocupa de verdade | Território vazio como amortecedor | EVE (multiplicador de ocupação até 4x) | [19] | Também protege o grande que ocupa muito |
| P4 | Custo que cresce com a extensão do domínio | Megabloco que segura tudo | Albion (manutenção e penalidade acima de 10 territórios), Metin2 (imposto do terreno) | [14][49] | Funciona sem expulsar ninguém da guilda, que foi o argumento contra o teto [14] |
| P5 | Objetivos secundários abertos a guildas menores | Perdedor e guilda pequena sem nada a disputar | Albion (postos avançados, raides), TL (pedras de saque), L2 (fortalezas, mercenários), MU (Arca War), BDO (tiers) | [12][16][43][7][4][30] | Só dá resultado se a recompensa for relevante |
| P6 | Faixas por poder (tier, teto de atributos, equipamento normalizado) | Proteção de iniciante, entrada de guilda nova | BDO (T1/T2 com teto), RO (WoE TE com equipamento alugado) | [29][42] | Exige manter faixas populadas |
| P7 | Recompensa individual por participação | Perdedor abandona | L2 (badges a todo inscrito online), MU Arca War (pontos individuais), Silkroad Mobile (leilão para quem lutou) | [7][4][50] | Recompensa só por estar online pode virar AFK (Hipótese, sem fonte) |
| P8 | Paridade ou teto de números por lado | Zerg, lag | WoW (120 por facção, depois 1:1), BDO (vagas), New World (40v40), WAR (tetos) | [38][29][46][34] | Perde a sensação de massa [34] |
| P9 | Defesa de performance (TiDi, filas) | Lag em massa | EVE, WoW (fila), Albion (fila de cluster) | [21][38][10] | O próprio EVE admite o limite [21] |
| P10 | Equipes refeitas por temporada | Desequilíbrio de população persistente | GW2 | [24][26] | Perda da identidade de comunidade [25] |

### Antipadrões, ou o que gerou crise

| # | Antipadrão | Jogos | Fontes |
|---|---|---|---|
| A1 | Vantagem estrutural do defensor sem medição nem contrapeso | New World (80% de defesa), BDO S4, WAR antes da 1.2, ArcheAge (muralhas) | [46][30][35][51] |
| A2 | Janela aberta o tempo todo | WAR (travamentos entre 2h e 6h; capitais sitiadas sem parar) | [35][36] |
| A3 | Vagas limitadas sem regra contra conluio | MU 2015 (aliados ocupando as vagas de atacante), New World (entrega combinada) | [2][47] |
| A4 | Benefício que se soma ao poder do dono | L2 (Aden recebe impostos dos outros castelos); buff de obelisco para a guilda inteira (MU) | [6][4] (efeito: Hipótese) |
| A5 | Mudança "para dividir a defesa" que premia quem tem mais gente | Lineage Classic (portões) | [9] |
| A6 | Remover o conteúdo de quem perdeu ou de quem é pequeno sem substituto | WAR (fortalezas removidas), Albion (fim do campeonato da Crystal League) | [36][15] |
| A7 | Penalidade de deslocamento ou de participação forte demais | EVE (fadiga aliviada em 95% em 2018), L2 (morte com EXP cheia defendendo aliado, crítica de 2008) | [20][8] |
| A8 | Teto rígido de aliança anunciado sem teste | Albion (teto de 300 abandonado em 6 dias); TL (corte de 4 para 2, efeito ainda não publicado) | [13][14][45] |

---

## 5. Perguntas que o projeto precisa responder antes de mexer nesses sistemas

Contexto: cerco semanal, guildas de até 100, alianças de até 4 guildas, guerra de guildas e progressão de 1 a 400 sem reset. **Não há proposta de regra nem de valor aqui.** As decisões são do proprietário.

**Monopólio e rotação**
1. Quantas semanas seguidas a mesma guilda ou aliança segura o castelo? Qual a distribuição dessa duração, e não só a média?
2. Qual a taxa de vitória do defensor por cerco? (New World usou 80% como sinal de problema [46].)
3. Quantas guildas distintas se inscrevem por semana, e essa contagem cai com o tempo de posse do mesmo dono?
4. Quanto do benefício do dono (imposto, buff, acesso) volta como poder de combate na semana seguinte? Isso alimenta a própria vitória? (ver A4)

**Números e alianças**
5. No cerco, qual a razão entre o número de jogadores de cada lado (atacante e defensor) por minuto?
6. Quantas alianças chegam ao limite de 4 guildas, e quantas guildas fora de aliança agem juntas mesmo assim (pacto informal, como previu o diretor do Albion [13])?
7. Existe forma de uma aliança ocupar vagas do lado atacante com guildas amigas (o caso do MU 2015 [2])? Como isso seria detectado?
8. Qual o tamanho efetivo das guildas que vencem comparado com as que perdem?

**Horário e presença**
9. Em que fuso e horário está a maior parte dos jogadores ativos, e quantos estão online na hora do cerco?
10. Quantos cercos acontecem sem defensor ou sem atacante presente?
11. A guerra de guildas fora do cerco concentra mortes em horários de baixa presença?

**Perdedores, guildas pequenas e iniciantes**
12. O que uma guilda que nunca vence o cerco tem para disputar na semana (P5)?
13. Depois de perder um cerco, quantos jogadores da guilda perdedora seguem ativos 1, 2 e 4 semanas depois?
14. Personagens de nível baixo entram na área do cerco? O que acontece com eles (morte, perda, ganho)?
15. A diferença de poder entre o nível 400 com equipamento aprimorado e um jogador médio decide o cerco sozinha? (BDO e RO separam por faixa [29][42].)

**Integridade e desempenho**
16. Qual o número máximo de jogadores simultâneos que a área do cerco aguenta sem perder resposta (latência por ação)?
17. O que acontece com o cerco se o servidor cair no meio (o WoW passou a manter o timer na 3.1 [39])?
18. Existe evidência de entrega combinada, troca de vitórias ou derrota proposital?

**Métricas a registrar desde o início** (sugestão de observação, não de regra):
- donos por semana;
- inscritos por cerco;
- jogadores por lado e por minuto;
- vitórias de ataque e defesa;
- duração até a captura;
- retenção dos perdedores;
- latência no pico;
- renda acumulada pelo dono;
- uso das vagas por guildas da mesma aliança.

---

## 6. O que não foi possível confirmar

- **MU Online:** Lord Mix, Land of Trials como benefício do dono, limite oficial de guildas por aliança, mudanças de regra do Castle Siege por temporada e datas de lançamento do Castle Siege e do Crywolf. O dia da Arca War diverge entre páginas oficiais (terça [4] e quarta [5]).
- **Lineage II:** regras de Interlude e de Classic em fonte A ou B legível. Os sites oficiais antigos redirecionam para o portal atual. Também não encontrei o cerco exclusivo para clãs de nível 3 e 4 em Gludio, nem a duração exata do "selo" na relíquia.
- **Albion:** o estado atual (2025–2026) das temporadas de guilda e dos castelos, e se o debuff acima de 25 aliados continua.
- **GW2:** despriorização das alianças (set/2023) e temporadas de 4 semanas (nov/2023), vistas só em resumo da wiki (403). Status de 2025–2026 não encontrado.
- **EVE:** data exata do lançamento da Fase Dois (Aegis) e dados oficiais de resultado depois dela.
- **WoW:** regras e mudanças de Tol Barad; problemas de Alterac Valley. Os números do Tenacity no 3.0.8 vieram só de resumo.
- **DAoC:** bônus de relíquia, acesso a Darkness Falls e timer de 15 min, vistos só em resumo (páginas com 402). Clustering de servidores (2005) não verificado.
- **Warhammer Online:** data e efeito do sistema "underdog"; o primeiro cerco de capital foi visto só em resumo.
- **Throne and Liberty:** motivo do corte de aliança e dados posteriores a ele.
- **New World:** resultado do experimento 40v40 e regra das companhias de fachada.
- **Silkroad Online clássico, Perfect World (Territory War) e ArcheAge (declaração por leilão):** sem fonte A ou B legível. O fórum oficial de Perfect World retornou 403.
- **Tibia:** página oficial de 2009 não acessada (só espelho, grau C); "domínio de cidade" sem mecânica oficial encontrada.
- **Metin2:** guerra de reinos sem fonte oficial legível.
- **Geral:** nenhum estudo acadêmico ou palestra GDC específica sobre cercos foi localizado e lido nesta rodada.

---

## 7. Bibliografia

Data de acesso: 2026-12-09 para todas. "(resumo)" = conteúdo visto só no resumo do buscador.

| Nº | Título | Autor/organização | URL | Época/versão | Grau | Uso |
|---|---|---|---|---|---|---|
| 1 | Castle Siege Basics | Webzen | https://muonline.webzen.com/en/gameinfo/guide/detail/118 | Guia atual (sem data) | A | Regras do Castle Siege do MU |
| 2 | Notice regarding Castle Siege event | Webzen | https://muonline.webzen.com/en/news/notices/all/16171/notice-regarding-castle-siege-event?page=190 | 19/06/2015 | A | Conluio nas vagas, reação |
| 3 | Crywolf (guide 124) | Webzen | https://muonline.webzen.com/en/gameinfo/guide/detail/124 | Guia atual | A | Efeitos do Crywolf para o servidor |
| 4 | Arca War guide (eX700) | Webzen | https://muonline.webzen.com/events/EX700Guide/pop_guild | Era eX700 | A | Regras da Arca War |
| 5 | Protector of Acheron (guide 143) | Webzen | https://muonline.webzen.com/en/gameinfo/guide/detail/143 | Guia atual | A | Divergência sobre o dia da Arca War |
| 6 | C1 Harbingers of War patch notes | lineage2wiki.org | https://lineage2wiki.org/c1/patch-notes/ | Lineage II C1 (2004) | B | Cerco clássico, impostos de Aden, aliança |
| 7 | Gracia Final patch notes | lineage2wiki.org | https://lineage2wiki.org/gracia-final/patch-notes | Gracia Final (2009) | B | Territory War, mercenários, fortalezas |
| 8 | Lineage II Castle Siege & Fortress Q&A | Ten Ton Hammer / NCSoft Europe | https://www.tentonhammer.com/news/lineage-ii-castle-siege-fortress-q-a | 27/06/2008 | B (conteúdo: opinião de jogadores, C) | Alianças dominantes, fortalezas |
| 9 | Siege War 3-Castle Monopoly Era | Inven Global | https://www.invenglobal.com/articles/23277/siege-war-3-castle-monopoly-era-heine-servers-top-knight-fairy-deleted | Lineage Classic, 29/06/2026 | B | Mudança que favoreceu o maior |
| 10 | Huge Queen Update set to change the entire endgame | Mein-MMO | https://mein-mmo.de/en/albion-online-huge-queen-update-is-set-to-change-the-entire-endgame,415140 | Albion, 2019–2020 | B | Território no mundo aberto, debuff, fila |
| 11 | Hideouts arrived in Queen update | MMOBomb | https://www.mmobomb.com/news/hideouts-arrived-albion-onlines-much-touted-queen-update | 20/01/2020 | B | Data do Queen, hideouts |
| 12 | Season 7 live with drastic GvG changes | MMOs.com | https://mmos.com/news/albion-online-season-7-is-now-live-with-drastic-changes-to-guild-vs-guild-mechanics | 01/08/2019 | B | Castle Outposts |
| 13 | Albion surpasses 350K MAU, drastic changes to alliances | MMOs.com | https://mmos.com/news/albion-online-surpasses-350k-monthly-active-players-plans-drastic-changes-to-alliances | 12/02/2020 | B | Problema das grandes alianças (diretor) |
| 14 | Albion changes plans to limit alliance sizes | MMOBomb | https://www.mmobomb.com/news/albion-online-changes-plans-limit-alliance-sizes | 18/02/2020 | B | Teto abandonado; manutenção e penalidade |
| 15 | German MMORPG… removes popular league mode | Mein-MMO | https://mein-mmo.de/en/german-mmorpg-celebrates-great-success-in-player-numbers-yet-surprisingly-removes-popular-league-mode,1029288 | 30/08/2023 | B | Fim do campeonato da Crystal League |
| 16 | Crystal Raiders now live | MMOs.com | https://mmos.com/news/albion-online-crystal-raiders-now-live | 09/01/2024 | B | Raides de energia |
| 17 | Foundations update now live | MMOs.com | https://mmos.com/news/albion-online-foundations-update-now-live | 15/04/2024 | B | Fortificações, 6 períodos por dia |
| 18 | Where we stand | CCP Games | https://www.eveonline.com/article/where-we-stand | 03/03/2015 | A | Resultado do Phoebe |
| 19 | Politics by Other Means: Sovereignty Phase Two | CCP Games | https://www.eveonline.com/news/view/politics-by-other-means | 03/03/2015 | A | Janela, reforço, ocupação |
| 20 | Sovereignty Warfare & Jump Fatigue Changes (March release) | CCP Games | https://www.eveonline.com/news/view/sovereignty-warfare-and-jump-fatigue-changes-coming-in-the-march-release | 21/02/2018 | A | Alívio da fadiga, ajuste dos nós |
| 21 | Introducing Time Dilation (TiDi) | CCP Games | https://www.eveonline.com/news/view/introducing-time-dilation-tidi | 22/04/2011 | A | Lag em massa |
| 22 | Equinox in Focus: Reinvigorating Nullsec | CCP Games | https://eveonline.com/news/view/equinox-in-focus-reinvigorating-nullsec | 07/05/2024 | A | Objetivos do Equinox |
| 23 | Equinox Update: Sovereignty Transition | CCP Games | https://eveonline.com/news/view/equinox-update-sovereignty-transition | 18/09/2024 (resumo) | A | Redução de custos |
| 24 | Studio Update: World Restructuring and the Future of WvW | ArenaNet | https://www.guildwars2.com/news/studio-update-world-restructuring-and-the-future-of-world-vs-world | 10/09/2021 | A | Proposta de reestruturação |
| 25 | WvW World Restructuring Beta Feedback and Future | ArenaNet | https://www.guildwars2.com/news/wvw-world-restructuring-beta-feedback-and-future/ | 22/03/2024 | A | Problemas da beta |
| 26 | Studio Update: GW2 in Spring and Summer 2024 | ArenaNet | https://www.guildwars2.com/news/studio-update-guild-wars-2-in-spring-and-summer-2024 | 2024 | A | Beta permanente a partir de 14/06/2024 |
| 27 | GW2 outlines plans to restructure WvW | MMOBomb | https://www.mmobomb.com/news/guild-wars-2-outlines-plans-restructure-world-vs-world-will-eliminate-world-designations | 01/02/2018 | B | Problema de população e cobertura |
| 28 | World Restructuring | Guild Wars 2 Wiki | https://wiki.guildwars2.com/wiki/World_Restructuring | 2018–2024 (resumo; 403) | B | Alianças despriorizadas, temporada de 4 semanas |
| 29 | Node War & Conquest War (wiki 56) | Pearl Abyss | https://www.naeu.playblackdesert.com/es-es/Wiki?wikiNo=56 | NA/EU atual | A | Tetos, tiers, impostos |
| 30 | Pearl Abyss' official explanation for Warfare changes, Union… | Inven Global | https://www.invenglobal.com/blackdesertonline/articles/4851/pearl-abyss-official-explanation-for-warfare-changes-union-and-character-balance-revealed | KR, 17/04/2018 | B | Defesa fácil, tiers, União de 100 |
| 31 | Dark Age of Camelot retunes Relic system | Engadget (Massively) | https://www.engadget.com/2012-04-10-dark-age-of-camelot-retunes-relic-system.html | 10/04/2012 | B | Guardas que mudam com keeps e relíquias |
| 32 | DAoC updates Relic mechanics and classes | Engadget (Massively) | https://www.engadget.com/2012-05-22-dark-age-of-camelot-updates-relic-mechanics-and-classes.html | 22/05/2012 | B | Portador visível, Envoys |
| 33 | The Game Archaeologist: a talk with Mark Jacobs | Engadget (Massively) | https://www.engadget.com/2010-08-24-the-game-archaeologist-and-the-quest-for-camelot-a-talk-with-ma.html | 24/08/2010 | B | Origem do RvR e erros admitidos |
| 34 | Counterpoint on WAR's Fortress siege population caps | Engadget (Massively) | https://www.engadget.com/2009/01/10/counterpoint-on-warhammer-onlines-fortress-siege-population-cap/ | 10/01/2009 | B | Teto de população e crítica |
| 35 | Zone locks double in WAR after Zone Domination | Engadget (Massively) | https://www.engadget.com/2009/03/19/zone-locks-double-in-war-after-release-of-new-zone-domination-sy/ | 19/03/2009, patch 1.2 | B (dados de jogador, C) | Capturas de madrugada |
| 36 | Warhammer Online interim city siege fixes | Engadget (Massively) | https://www.engadget.com/2009-11-05-warhammer-online-interim-city-siege-fixes.html | 05/11/2009 | B | Fortalezas removidas, cerco contínuo |
| 37 | WAR talks more about the design of RvR Sieges | Engadget (Massively) | https://www.engadget.com/2010-04-28-warhammer-online-talks-more-about-the-design-of-rvr-sieges.html | 28/04/2010, 1.3.5 | B | Redesenho do cerco |
| 38 | Battle for Wintergrasp | Warcraft Wiki (wiki.gg) | https://warcraft.wiki.gg/wiki/Battle_for_Wintergrasp | 3.0.2 a 8.1.5 | B | Histórico de patches, fila, 1:1 |
| 39 | The Art of War(craft): Wintergrasp in Patch 3.1 and beyond | Engadget (WoW Insider) | https://www.engadget.com/2009-04-05-the-art-of-war-craft-wintergrasp-in-patch-3-1-and-beyond.html | 05/04/2009 | B | Mudanças da 3.1 |
| 40 | World of Warcraft 3.0.8 Patch Notes | Engadget (WoW Insider) | https://www.engadget.com/2009-01-20-world-of-warcraft-3-0-8-patch-notes.html | 20/01/2009 (resumo) | B | Redução do Tenacity |
| 41 | War of Emperium | iRO Wiki | https://irowiki.org/wiki/WOE | iRO atual | B | Regras e benefícios do WoE |
| 42 | WoE TE | iRO Wiki | https://irowiki.org/wiki/WoE_TE | iRO atual | B | Modo com força normalizada |
| 43 | Castle Siege Deep Dive | NCSoft / Amazon Games | https://www.playthroneandliberty.com/en-us/news/articles/castle-siege-deep-dive | 12/11/2024 | A | Regras do cerco de TL |
| 44 | TL castle siege events | Amazon Games | https://www.amazongamestudios.com/en-us/news/articles/tl-castle-siege-events | 2024 | A | Frequência quinzenal, zonas de saque |
| 45 | Update 2.26.0 | NCSoft / Amazon Games | https://www.playthroneandliberty.com/en-gb/news/articles/update-2-26-0 | 03/09/2025 | A | Aliança de 4 para 2 guildas |
| 46 | New World explains reasoning behind reducing number of players in wars | MMOBomb | https://www.mmobomb.com/news/new-world-explains-reasoning-behind-reducing-number-of-players-wars | 14/03/2022 | B | 80% de defesa, 40v40 |
| 47 | Players in New World are pushing territories onto each other | Mein-MMO | https://mein-mmo.de/en/players-in-new-world-are-now-pushing-territories-onto-each-other-instead-of-waging-war,737491 | 19/10/2021 | B (relatos, C) | Entrega combinada |
| 48 | World Type Realignment and War System (espelho) | TibiaVIP (espelho de notícia da CipSoft) | https://tibiavip.app/home/news?id=6364 | 23/10/2009 (resumo) | C | Guerra declarada do Tibia |
| 49 | Metin2 guild war | Gameforge | https://gameforge.com/en-GB/games/metin2-guild-war.html | Página atual | A | Modos de guerra, terreno e imposto |
| 50 | Fortress War Introduction | Silkroad Origin Mobile (editora não identificada) | https://sromobile.com/en/news/news/fortress-war-introduction | 22/12/2025 | B | Lance, 80v80, renda zerada a cada 4 semanas |
| 51 | ArcheAge explains issues… fix sieges | Mein-MMO | https://mein-mmo.de/en/archeage-staerkere-items-cash-shops-einfuehren-belagerungen-fixen2012,25352 | 20/12/2014 | B | Muralhas desproporcionais |

**Contagem:** 19 fontes de grau A, 31 de grau B e 1 de grau C, total de 51. Três fontes B (nº 8, 35 e 47) trazem conteúdo de opinião ou de dados de jogador, marcado como C na coluna de grau.
