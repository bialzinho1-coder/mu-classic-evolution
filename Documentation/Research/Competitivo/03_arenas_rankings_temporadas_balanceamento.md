# Pesquisa competitiva 03 — Arenas, rankings, temporadas, pareamento, campeões de classe e balanceamento de PvP

Data da pesquisa e de todos os acessos: 2026-12-09. Estudo de padrões, não cópia: nada aqui é proposta de regra ou de valor para o projeto. As decisões de design são do proprietário.

Convenções:
- **[n]** remete à bibliografia (seção 8).
- **Confirmado** = há fonte citada que diz isso. **Hipótese** = inferência minha ou relato sem fonte primária. **Cálculo** = conta feita por mim com fórmula estatística padrão, sem fonte de jogo.
- Grau da fonte: **A** oficial, do desenvolvedor ou do autor do método; **B** wiki mantida ou imprensa especializada; **C** fórum, relato de jogador, guia de fã, servidor privado.
- "Trecho" na bibliografia = a página não abriu inteira (bloqueio 403, redirecionamento ou PDF ilegível) e o dado veio do trecho exibido pela busca. Trate com mais cautela.
- Versões: "clássico" = época original do jogo; "moderno" = regra atual ou recente. Cada linha diz a época.

---

## 1. Resumo executivo

1. **Todo ranking que paga algo é manipulado.** WoW suspendeu e tirou equipamento de "trocadores de vitória" já em 2008 [15] e fez nova onda em 2017, banindo para sempre quem pagou em dinheiro [16]; GW2 deu status "Desonrado" a manipuladores em 2017 [27] e baniu 83 contas em 2021 [28]. Confirmado.
2. **População pequena é o problema número 1 do PvP ranqueado.** A ArenaNet tirou a trava de "pips" do pareamento para encurtar filas (2016) [26] e admitiu que estreitar a faixa de rating aumenta a fila [32]; o WoW registrou "quase 4 DPS para cada curandeiro" no Solo Shuffle (dez/2022) [10]. Confirmado.
3. **Rob Pardo (Blizzard, GDC 2008):** menos mapas e menos "baldes" de pareamento para ninguém ficar sem oponente; e "se os jogadores não acham que está balanceado, não importa" [70]. Confirmado.
4. **Campeão por classe existe em três formas:** Hero do Lineage II (o mais pontuado de cada classe no mês) [33][34]; estátua de NPC para o 1º de cada classe na Arena of Solare do BDO [48]; rating separado por especialização no Solo Shuffle do WoW [1] e por profissão no GW2 [23]. Confirmado.
5. **Campeão por classe com poucos jogadores na classe incentiva "entrega de pontos"**: há relato de alianças que se inscrevem juntas para alimentar um Hero no Lineage II [36]. Só relato (grau C); não achei resposta oficial.
6. **Normalizar equipamento é a regra nos modos de rating de quem tem equipamento caro:** GW2 sPvP (amuletos fixos) [30], BDO Solare (equipamento "Resolute" igual para todos) [48], Albion (tetos/limiares de poder de item em arenas e Hellgates) [44][46]. O WoW oscilou: resiliência (2006–2014) [5], modelos fixos no Legion e volta do equipamento no BfA [7], nível de item próprio de PvP no Dragonflight [8].
7. **Remendos de PvP tendem a escalar:** no MoP a resiliência base foi de 65% a 77% e a redução de cura "Battle Fatigue" de 15% a 60% em 15 meses, e as duas foram zeradas/removidas no 6.0.2 (out/2014) [5][6]. Confirmado.
8. **Controle de grupo:** retornos decrescentes 100% → 50% → 25% → imune, janela de 18 s (WoW, desde 2015) [3]; no Midnight (2026) passou a 100% → 50% → imune com 16 s e depois 20 s [3][14]; duração máxima de 6 s em PvP [3]. Confirmado.
9. **Partida longa precisa de relógio:** "Dampening" reduz cura em 1% a cada 10 s; começa aos 5 min no 3v3 e imediato no 2v2 (desde dez/2020, porque o PvP ficou mais rápido) [4]. Confirmado.
10. **WoW não faz arena na Season of Discovery** porque o modo não teria "o nível de balanceamento" necessário; o PvP original "funciona" por ser em grupo grande [19]. É a confissão oficial mais clara de que formato pequeno exige mais balanceamento. Confirmado.
11. **Rating:** Elo (2 jogadores, sem incerteza) [63]; Glicko/Glicko-2 (incerteza RD e volatilidade; GW2 usa) [59][23]; TrueSkill (equipes; 1v1 precisa de ~12 partidas, 8v8 de ~91 para identificar habilidade) [61]; TrueSkill 2 subiu a previsão de 52% para 68% usando abandono, grupo e experiência [62]. Confirmado.
12. **Decisão de balanceamento por dado estratificado:** a Riot separa 4 públicos e só dá bônus a quem vai mal em todos [64]; a Blizzard (HotS) só mexe quando jogo, opinião e dado concordam [68]; Supercell ajusta ~1 vez por mês [69]. Confirmado.
13. **Taxa de vitória engana**: Yasuo estreou com 36% e passou de 50% depois de ~35 partidas do jogador [66]; campeão muito banido parece fraco [64][72]. Confirmado (trecho para Yasuo).
14. **Acesso de novatos:** WoW criou em 2026 o "Training Grounds" (jogadores contra NPCs) [12] e usa limite semanal que se acumula na moeda de PvP como alcance de atraso [9]. Confirmado.
15. **Lacunas:** regras exatas do Silkroad e do ranking antigo do MU; percentuais de retorno decrescente de abate repetido no WoW clássico; números oficiais da Albion (wiki bloqueada).

---

## 2. Tabelas comparativas

### 2(a) Formatos competitivos por jogo

| Jogo (época) | Duelo 1x1 | Arena pequena | Campo de batalha | Todos contra todos | Torneio | Fila solo × grupo | Instanciado × mundo | Fonte |
|---|---|---|---|---|---|---|---|---|
| WoW TBC–BfA (2007–2020) | Duelo livre, sem rating | 2v2, 3v3 (5v5 até 2010*) com rating por equipe e MMR oculto (desde 3.0.8, 2009) | Rated Battlegrounds 10v10 (desde Cataclysm*) | Não ranqueado | Externo (eSports) | Só grupo nos modos ranqueados | Instanciado; mundo aberto sem rating | [2][20] B; *Hipótese de data, não verificada aqui |
| WoW moderno (2022–2026) | Sem rating | 2v2, 3v3; **Solo Shuffle** (3v3 em 6 rodadas, equipes reembaralhadas; rating por especialização) desde 10.0.0 (25/10/2022) | **Battleground Blitz** 8v8 solo ou dupla (brawl 10.2.0, ranqueado 11.0.0 em 23/07/2024) | Não | — | Solo e grupo convivem | Instanciado; War Mode no mundo sem rating | [1][11] B; [10] A |
| GW2 sPvP (2014–) | Não ranqueado | 2v2/3v3 em minitemporadas (não verificado) | Conquest 5v5 ranqueado | Não | Torneios automáticos (AT) | 2014: grupos de 1 a 5 na mesma fila; 2016: grupo máximo de 2 no ranqueado | Instanciado | [24][26] A |
| Lineage II (2006–; Classic 2019?) | Olimpíada 1x1 (por classe e sem classe) | — | Cerco de castelo (fora deste estudo) | — | Olimpíada mensal = torneio contínuo | Solo | Instanciado (estádio) | [33] B; [34] A trecho; [35] C |
| MU Online (moderno) | Duelo com placar de 10 abates; vencedor ganha buff de 60 min; 4 salas por servidor com espectadores | Illusion Temple: dois grupos de 5 sorteados, bola até 7 pontos | — | Chaos Castle até 100 (com monstros se <70) | Tormented Square: 3 a 20 participantes, 6 rodadas de 2 min | Illusion Temple exige grupo de 5 | Instanciado; Gens em Vulcanus no mundo | [37][38][42] A; [41] C |
| Albion (2017–) | Não | Arena 5v5 sem perda; Crystal Arena ranqueada | Crystal League 5v5 e 20v20 (guilda) | — | Crystal League por temporada | Grupo | Instanciado; Hellgates 2v2/5v5 com saque; Corrupted Dungeons solo com invasão | [44] C; [45][46] B |
| BDO (2022–) | Arena de guilda/outros (fora) | **Arena of Solare** 3v3, melhor de 5 rodadas de 3 min, horário fixo | — | — | Temporadas | "Find Match" individual; grupo só em treino | Instanciado | [48] A |
| Tibia (2019?–2021?) | — | — | — | — | Mundos de torneio com personagem novo, loja restrita ou não, prêmios por posição | — | Mundo dedicado | [50] B trecho; [51] C |
| DAoC / Warhammer Online | — | Cenários (WAR) | RvR em fronteiras | — | — | — | Mundo aberto | [52][53] B/C trecho |
| EVE Online | — | — | — | — | **Alliance Tournament**: 32 equipes, dupla eliminação (AT XVII, 2021), pontos por nave e banimentos | Equipe da aliança | Instanciado no servidor | [55] A trecho |
| Metin2 (atual) | — | — | — | — | Ranking da torre (solo) e de chefe de mundo | — | — | [57] A |

### 2(b) Ranking, temporada, recompensa, manipulação e contramedida

| Jogo (época) | O que é ranqueado | Temporada / reinício | Recompensa (cosmética × poder) | Campeão por classe | Manipulação conhecida | Contramedida documentada | Fonte |
|---|---|---|---|---|---|---|---|
| WoW clássico (1.4–1.12, 2005) | Pontos de honra relativos aos outros do servidor, semanal | Sem temporada; decaimento de 20% por semana | **Poder**: armas épicas no posto 14 (0,1% do topo) | Não | Compartilhamento de conta para manter o posto (relato de imprensa) | Retorno decrescente em abates do mesmo alvo em 24 h; abate desonroso; sem pontos contra quem é 10+ níveis abaixo; teto semanal | [17] B; [18] B trecho |
| WoW TBC–Legion (2007–2018) | Rating de equipe de arena | Temporadas | Poder (equipamento por rating) + título Gladiador (0,5% do topo, usado na temporada seguinte) | Não | Troca de vitórias, compra de equipes/pontos, exploração da fila | 2008: suspensão de 72 h e retirada do equipamento da temporada; alguns banimentos permanentes | [2][15] B |
| WoW BfA–Midnight (2018–2026) | Rating pessoal por modo; Solo Shuffle e Blitz por especialização | Temporadas; títulos sazonais removidos no fim | Gladiador: 50 vitórias em 3v3 com 2400+ (8.0.1, 2018) → 2300+ (12.0.1, 2026); "Legend" no Solo Shuffle; feito de 0,1% do topo; montaria | Rating por especialização (não título por classe) | Troca de vitórias por dinheiro e por ouro; "boost" | 2017: banimento permanente para quem pagou em dinheiro, suspensões de dias a 6 meses para ouro; 30 dias de jogo a inocentes banidos por erro | [1][2][11] B; [16] B |
| GW2 (2014–) | MMR Glicko-2 + escada; 2016: rating visível em divisões Bronze a Lendária | Temporadas; reinício suave + 10 partidas de colocação; decaimento por inatividade | Cosmético (asas, mochila lendária, títulos) | Rating por profissão (não usado no pareamento, segundo a wiki) | Troca de vitórias, compartilhamento de conta, manipulação de torneio | 2017: "Desonrado" até o fim da temporada; 2021: 83 contas banidas e tiradas das tabelas; títulos de tabela deixaram de ser concedidos (data não confirmada) | [23][25][26] A; [27][28] B; [29] C trecho |
| Lineage II (2006–) | Pontos de Olimpíada por classe | Mensal | **Poder e status**: armas e habilidades de Hero, aura, nome no monumento | **Sim: um Hero por classe** | Entrega de pontos por grupos que se inscrevem juntos | Não encontrado oficial; mínimo de partidas (9 ou 10 conforme a fonte) | [33] B; [34] A trecho; [35][36] C |
| BDO Solare (2022–) | Pontos (início 700) com faixas até 2401+ | Temporadas de ~2 meses; colocação com ponto inicial pelo rank anterior | Misto: barras de ouro, Cron Stones (poder indireto), traje e título para os 100 primeiros | **Sim: o 1º de cada classe vira estátua de NPC** | Abandono; inatividade no topo | Perda por desertar (35/32/28 pontos conforme faixa); decaimento diário no topo após 2 dias inativo; proibido repetir classe na equipe ranqueada | [48] A |
| MU Online (moderno) | Gens: pontos de contribuição; eventos com ranking | Recompensa mensal da Gens | Itens e joias (poder) | Não | Abate combinado entre amigos (Hipótese) | Gens: sair zera os pontos; abate repetido do mesmo alvo não rende (guia de fã) | [39] A; [40] C |
| Albion (2017–) | Rank da Crystal Arena; pontos de temporada de guilda | Temporadas | Misto | Não | Rank acima da habilidade real | Jul/2022: quem vence pouco perde pontos mais rápido; pareamento por rank igual | [45] B |
| DAoC / WAR | Realm points / renown (progressão permanente) | Sem temporada | Poder (habilidades de reino) | Não | Matar o mesmo jogador seguidamente | WAR: valor do alvo cai 25% a cada morte até 1 ponto (janela de 20 s em cenários); DAoC: relato de 20 min sem valor | [53] B trecho; [52] C trecho |
| EVE Online | Comunidade: zKillboard (ISK destruído, abates) | Semanal, recente, histórico | Prestígio | Não | Não verificado | Só aceita killmail pela API oficial (ESI) ou envio | [56] B |
| Tibia | Highscores (experiência, habilidades); torneios | Torneios por edição | Torneio: moedas e pontos para montarias/trajes exclusivos | Não | Não verificado | Personagem novo por torneio, um por tipo de mundo | [50] B trecho; [51] C |

### 2(c) Como cada jogo trata a diferença de equipamento no PvP

| Jogo (época) | Método | Detalhe | Efeito/reação documentada | Fonte |
|---|---|---|---|---|
| WoW TBC–MoP (2006–2014) | **Atributo só de PvP** (Resiliência; PvP Power a partir de 5.0) | Resiliência base dada a todos: 65% (5.3, mai/2013) → 72% (5.4) → 77% (5.4.7, fev/2014) | Zerada no 6.0.2 (out/2014); removida de todos os itens no 8.3.0 (jan/2020) | [5] B |
| WoW WoD (2014–2016) | Remoção da resiliência; ajustes de vigor e de classe | — | — | [5] B |
| WoW Legion (2016–2018) | **Modelos de atributos fixos** em PvP instanciado (nível de item normalizado) | A Blizzard evitava "modelos diferentes para situações diferentes" | Removidos no BfA; equipamento "voltou a importar" | [7] B trecho |
| WoW Dragonflight (2022–2024) | **Nível de item de PvP** (o item vale mais dentro do PvP) | Ex.: temporada 3: 447 fora e 450 em PvP; temporada 4: 493 e 528 em PvP | Equipamento de PvE fica atrás no PvP | [8] B trecho |
| WoW Shadowlands (2020–2022) | Moeda de PvP com teto semanal acumulável | 550/semana; dobrado em abr/2022; teto removido em mai/2022 | Alcance para quem chega tarde | [9] B |
| GW2 sPvP (2012–) | **Normalização total** | Todos como nível 80 com itens "exóticos"; atributos vêm de um amuleto escolhido numa lista; equipamento de PvE ignorado | Amuleto Celestial tirado da lista em dez/2020 (amuleto como alavanca de balanceamento) | [30] B trecho |
| GW2 WvW | Equipamento próprio | — | Fora do escopo | [30] |
| BDO Arena of Solare (2022–) | **Normalização total** | Equipamento "Resolute" com valores fixos; barra de guarda igualada; sem poções; +10.000 de HP; velocidade fixa | Proibido repetir classe na equipe ranqueada | [48] A |
| Albion (atual) | **Teto ou redução acima de um limiar** de poder de item | Arena 5v5: teto rígido 600; Crystal Arena: redução de 80% acima de 900; Crystal League: 80% acima de 1000; Hellgates com limiares e escala (ex.: 2v2 letal 1100) | Equipamento importa até o limiar | [44] C; [46] B trecho |
| MU Online Chaos Castle | **Disfarce, não normalização** | Todos parecem guardas; atributos reais mantidos; dano entre jogadores -50%; sem pets nem montarias | — | [37] A |
| MU Online Illusion Temple | Troca de habilidades | Sem as habilidades normais; habilidades compradas com pontos de abate; uniforme da equipe | — | [38] A |
| Lineage II Olimpíada | Equipamento próprio | Não encontrei normalização | Poder de equipamento conta (Hipótese, sem fonte) | — |
| Metin2 | Penalidade por território | ~10% menos dano no reino alheio | — | relatório 02 [42] |

### 2(d) Regras de controle de grupo (CC) e cura em PvP

| Jogo (época) | Retornos decrescentes de CC | Teto de duração | Imunidade | Redução de cura em PvP | Fonte |
|---|---|---|---|---|---|
| WoW Classic (2019, regra de 1.12) | 100/50/25/imune | — | Após a 3ª | — | [3] B (janela dinâmica 15–20 s) |
| WoW moderno até 11.x | 100% → 50% → 25% → imune por categoria (raiz, atordoamento, incapacitação, desorientação, silêncio, empurrão, desarme); janela de 18 s após o fim do efeito (hotfix 03/03/2015) | 6 s em PvP | Após a 3ª; empurrão em área: imune 10 s após o 1º (5.4.0) | Dampening: 1% de cura e absorção a menos a cada 10 s; 3v3 a partir de 5 min (desde 5.4.7, antes 10 min); 2v2 imediato (dez/2020) | [3][4] B |
| WoW MoP (2012–2014) | idem | — | — | **Battle Fatigue**: 15% (5.1.0, nov/2012) → 30% → 45% → 55% → 60% (5.4.7); removida no 6.0.2 | [6] B |
| WoW Midnight 12.0.0 (jan/2026) | 100% → 50% → imune; janela 18 → 16 s | — | Após a 2ª aplicação | — | [3] B; [14] B trecho |
| WoW Midnight 12.1.0 (ago/2026) | Janela 16 → 20 s | — | — | — | [3] B |
| GW2 | Não verificado nesta pesquisa (mecânica de "estabilidade" fora do escopo lido) | — | — | — | — |
| BDO Solare | Barra de guarda igualada entre classes | — | — | Sem poções; regeneração natural muito maior | [48] A |
| MU Illusion Temple | — | — | "Magic Shield" comprado com pontos anula dano por 15 s; "Resistance" paralisa por 15 s | "Freeze Time" drena 50% do SD | [38] A |
| MU Chaos Castle | — | — | — | Dano entre jogadores -50% | [37] A |

---

## 3. Glossário operacional de balanceamento

Cada verbete: definição; como se mede; exemplo real documentado de problema e correção.

| Conceito | Definição | Como se mede | Exemplo documentado (problema → correção) |
|---|---|---|---|
| **TTK (tempo até matar)** | Tempo médio para um personagem matar outro, com alvo sem fugir ou em situação padrão | Mediana de segundos do primeiro dano à morte, por par de classes e por faixa de equipamento; fração de mortes em menos de N segundos | WoW, dez/2020: o PvP "ficou mais rápido" e a Blizzard tirou o início de 20% do Dampening no 2v2 [4]. Nas notas do Midnight a Blizzard diz não querer classes "matando em dois golpes" (citação vista só no trecho da busca, não confirmada na página) |
| **Burst (dano explosivo)** | Dano concentrado em janela curta, geralmente com recargas sincronizadas | Maior dano em janela de 3–6 s ÷ vida do alvo; porcentagem de abates que acontecem dentro de uma janela de burst | Sirlin chama a jogada dominante de "a pior coisa" em jogo competitivo [71]; Pardo: o botão "eu venço" é divertido só para quem aperta [70] |
| **Sustain (sustentação)** | Capacidade de continuar lutando: cura, roubo de vida, regeneração | Dano recuperado por minuto ÷ dano recebido por minuto; duração das partidas | WoW: partidas que não acabavam levaram ao Dampening (out/2013), adiantado de 10 para 5 min em fev/2014 [4] |
| **Mobilidade** | Velocidade, saltos, teleportes, remoção de lentidão | Distância percorrida por minuto em combate; recarga média de deslocamentos; % de lutas iniciadas/evitadas por quem tem mais mobilidade | Riot, mai/2021: mobilidade sem restrição deixa o oponente sem "boa resposta"; mobilidade de novos campeões "sempre um pouco mais forte" acumula ("creep"); anunciaram um passe de redução [67] |
| **Alcance** | Distância de ataque eficaz | Dano causado a mais de X metros ÷ dano total; taxa de vitória de corpo a corpo × distância por mapa | Não achei exemplo documentado específico de MMORPG (Hipótese de que se mede junto com mobilidade) |
| **CC (controle de grupo)** | Efeito que tira o controle do alvo (atordoar, medo, raiz, silêncio) | Segundos de controle aplicados por minuto; % do tempo de partida sob controle; abates com alvo controlado | WoW Midnight (jan/2026): DR passou a imunidade após a 2ª aplicação e janela de 16 s; em ago/2026 a janela foi a 20 s [3] |
| **Resistência a CC** | Regras que limitam o controle encadeado: retornos decrescentes, imunidade, teto de duração, quebra por dano | Tempo máximo em controle contínuo; número de cadeias > N s | WoW: teto de 6 s em PvP; DR por categoria com 18 s desde 2015 [3]. Empurrões em área ganharam imunidade de 10 s no 5.4.0 [3] |
| **Cura** | Restauração de vida de si ou de aliados | Cura efetiva (sem excesso) por minuto; % de partidas decididas por morte do curandeiro | WoW MoP: Battle Fatigue de 15% a 60% em 15 meses, depois removida (6.0.2) [6]. Escalada = sinal de que a alavanca errada estava sendo usada (Hipótese) |
| **Mitigação/defesa** | Redução de dano recebido por armadura, atributo ou efeito | Dano bruto ÷ dano sofrido; variação do TTK por faixa de equipamento | WoW: resiliência base 65% → 77% em 2013–2014, depois zerada (6.0.2) e removida de vez em jan/2020 [5] |
| **Counterplay (contra-jogo)** | Existência de resposta do oponente ao que você faz | % de usos de uma habilidade que foram respondidos (interrompidos, esquivados, dissipados); taxa de vitória do lado que tem resposta | HotS: "Cast Aside" foi reescrito porque era binário, sem número a ajustar [68]; Riot: mobilidade sem custo deixa o oponente sem resposta [67] |
| **Sinergia** | Ganho de duas classes juntas acima da soma | Taxa de vitória de pares/trios × média individual; frequência de composições | BDO Solare proíbe duas classes iguais na equipe ranqueada [48]; GW2 pondera a composição no pareamento [23] |
| **Vantagem numérica** | Efeito de ter mais jogadores na luta | Taxa de vitória por diferença de número; abates por jogador extra | WoW BfA 8.1.0: bônus extra para a facção em minoria no War Mode (relatório 02 [49][50]); GW2: o tamanho do maior grupo é um dos dois maiores preditores de resultado [23] |
| **Latência** | Atraso entre ação e resposta do servidor | ms por jogador × taxa de vitória; ações simultâneas resolvidas | WoW Classic 1.13.7 (2021): janela de "spell batching" de 400 ms trocada por 10 ms no servidor de teste; jogadores disseram que a janela antiga "igualava" a latência [21] |

---

## 4. Métodos

### 4.1 Matriz de confrontos entre classes

1. **Células:** com 16 classes há 16 × 15 / 2 = **120 pares distintos** mais 16 espelhos = 136 células (Cálculo). O espelho tem 50% por definição e não informa nada sobre força.
2. **O que entra em cada célula:** vitórias, derrotas e duração para o par (classe A × classe B) em um formato só (1x1, arena pequena ou massa). Misturar formatos esconde o resultado; a Blizzard declara que arena exige mais balanceamento que grupo grande [19].
3. **Estratificar:** por faixa de rating ou habilidade, e — num jogo com equipamento relevante — por faixa de poder de equipamento (diferença entre os dois lados). A Riot separa quatro públicos (médio, habilidoso, elite, profissional) [64]; a Blizzard no HotS filtra por habilidade, tamanho de grupo e mapa [68].
4. **Controlar o equipamento:** se a classe A tem em média equipamento melhor (por ser mais antiga ou mais jogada por veteranos), sua taxa de vitória mistura classe e equipamento. Comparar só confrontos com diferença de equipamento pequena, ou modelar a diferença como variável (Hipótese metodológica; nenhum jogo do levantamento publica como faz isso).
5. **Ler a matriz:** procurar linhas com muitas células fortes (classe dominante), colunas fracas (classe sem resposta) e ciclos (A > B > C > A), que são esperados num desenho com contra-jogo [71].

### 4.2 Taxa de vitória e taxa de escolha

- **Leitura conjunta:** a Supercell usa taxa de uso para ver o estado do jogo e taxa de vitória para achar cartas "adormecidas" [69]. A Ubisoft (Rainbow Six) cruza vitória e escolha numa matriz (relato do Game Maker's Toolkit, trecho) [72].
- **Banimento distorce:** a Riot usa "taxa de vitória ajustada pela taxa de banimento" nos públicos médio e habilidoso e, na elite, um sinal só de banimento [64]. Um campeão com 44% de vitória (Akali) tinha escolha e banimento altos [72].
- **Curva de aprendizagem:** Yasuo estreou com 36% e passou de 50% após cerca de 35 partidas do jogador [66]. Viego: 42% no dia 1 e 47,5% no dia 7 (2021) [65]. Classe nova ou difícil parece fraca no início.
- **Especialistas:** a Riot admitiu em 2021 que o modelo olhava a média e não a força na mão de quem joga só aquele campeão [65]; uma análise posterior diz que os dois efeitos se compensam (exceção: Katarina, +0,4%) [74].
- **Regra de decisão:** Riot nerfa quem passa do limite em qualquer público e só dá bônus a quem vai mal nos quatro [64]. A Blizzard (HotS) muda quando jogo, opinião e dado apontam o mesmo problema [68]. A Riot ampliou o público "elite" de 0,1% para 0,5% do topo porque a amostra era pequena demais [64].

### 4.3 Tamanho de amostra (Cálculo, fórmula padrão do erro da proporção)

Margem de erro de 95% para uma taxa perto de 50%: ±1,96 × √(0,25 / n).

| Partidas na célula (n) | Margem aproximada |
|---|---|
| 100 | ±9,8 pontos percentuais |
| 400 | ±4,9 |
| 1.000 | ±3,1 |
| 2.500 | ±2,0 |
| 10.000 | ±1,0 |

- Para ±3 pontos em cada uma das 120 células de 1x1 seriam ~120 mil partidas por formato e por faixa (Cálculo). Com população inicial pequena, isso não fecha em uma temporada (Hipótese).
- **Comparações múltiplas:** testando 120 células a 5% de significância, ~6 dão "diferença" por acaso (Cálculo).
- **Independência:** se poucas pessoas jogam muito, a amostra é das pessoas, não das classes. Contar jogadores distintos por célula, não só partidas (Hipótese metodológica).
- **Para o rating** (não para a matriz): o TrueSkill precisa em média de 12 partidas para identificar a habilidade em 1x1, 46 em 4v4 e 91 em 8v8, e "até três vezes mais" em condições ruins [61]. GW2 usa 10 partidas de colocação [26].

### 4.4 Armadilhas estatísticas

| Armadilha | O que acontece | Exemplo/fonte |
|---|---|---|
| Viés de seleção | Quem escolhe a classe não é aleatório (veteranos, especialistas) | [65][74] |
| Agregação entre faixas (paradoxo de Simpson) | Média geral esconde força num público | Riot separa 4 públicos [64] |
| Curva de aprendizagem | Classe nova parece fraca | Yasuo 36% [66] |
| Confusão com equipamento | Classe com equipamento melhor parece forte | Hipótese (sem fonte de jogo) |
| Banimento e escolha | O que é banido some da amostra | [64] |
| Pré-formado contra solo | Grupo organizado ganha por coordenação | GW2: o tamanho do maior grupo prevê o resultado [23] |
| Amostra pequena no topo | Topo tem poucas partidas | Riot 0,1% → 0,5% [64] |
| Barulho do fórum | Reclamação não é medida | Pardo: percepção importa, mas não é prova [70]; Supercell: reclamação pode ter causa em outro lugar [69] |

### 4.5 Sistemas de rating — resumo e quando servem

| Sistema | Ideia | Pontos fortes | Limites | Onde aparece | Fonte |
|---|---|---|---|---|---|
| **Elo** (Arpad Elo; USCF 1960, FIDE 1970; livro de 1978) | Probabilidade logística pela diferença de rating (escala 400); fator K | Simples; transparente | Sem medida de incerteza; feito para 2 jogadores; deflação/inflação; escolha seletiva de oponentes; pisos de rating geram inflação | Arena do WoW chamada de sistema "de xadrez" (2009) | [63] B; [20] B trecho |
| **Glicko** (Glickman, 1995) | Rating + desvio (RD = um desvio-padrão); RD cresce com inatividade até 350 | Novato e inativo mudam rápido; mede confiança | Precisa de "períodos de rating" | — | [58] A (PDF não lido); [59] B |
| **Glicko-2** | Acrescenta volatilidade σ (padrão 0,06); τ limita a mudança (exemplo 0,3 a 1,2) | Detecta mudança real de nível | Mais parâmetros | GW2 (MMR), Lichess, Dota 2, CS2 e outros | [59] B; [23] A |
| **TrueSkill** (Herbrich, Minka, Graepel, NIPS 2006) | Habilidade = média μ e incerteza σ (25 e 8,333); placar exibido μ − 3σ; equipes = soma; partida boa = alta chance de empate | Equipes e vários jogadores; usa só o resultado da equipe, o que evita "inflar estatística" | Muitas partidas em equipes grandes | Xbox Live | [60][61] A |
| **TrueSkill 2** (Minka, Cleven, Zaykov, 2018) | Usa experiência, grupo, abates, tendência a abandonar, habilidade em outros modos | Previsão de 68% contra 52% do original (Halo 5) | Usa estatística individual (pode ser manipulável — Hipótese) | Halo 5 | [62] A |
| **MMR oculto + rating visível** | Pareamento por um número escondido; escada por outro | Separa "com quem jogar" de "o que mostrar" | Jogador não entende o próprio progresso | WoW desde 3.0.8 (2009); GW2 2014 | [20] B trecho; [23] A |

**Compromisso fila × qualidade:** GW2 escolheu busca por pontuação como "compromisso" entre qualidade e fila curta [23]; estreitar a faixa de rating aumenta a fila (equipe da ArenaNet, 2017) [32]; tirar a trava de pips "significa mais jogadores" e fila menor [26]. Pardo recomenda poucos baldes para não deixar o jogador sem oponente [70].

---

## 5. Padrões e antipadrões

| # | Padrão ou antipadrão | Jogos que demonstram | Fontes |
|---|---|---|---|
| 1 | **Padrão — normalizar equipamento no modo ranqueado e manter equipamento no mundo/massa** | GW2 (sPvP × WvW), BDO (Solare), Albion (tetos por modo) | [30][48][44] |
| 2 | **Antipadrão — atributo de PvP que escala junto com o problema** (resiliência e redução de cura subindo a cada patch) | WoW MoP 2012–2014, depois desfeito | [5][6] |
| 3 | **Padrão — relógio contra empate** (redução de cura crescente) | WoW Dampening; BDO decide por HP total ao fim de 3 min | [4][48] |
| 4 | **Padrão — retornos decrescentes por categoria + teto de duração + imunidade** | WoW | [3] |
| 5 | **Padrão — revisão contínua dos números de CC** (18 → 16 → 20 s em 8 meses) mostra que não há valor "certo" de uma vez | WoW Midnight 2026 | [3] |
| 6 | **Padrão — rating separado por classe/especialização** | WoW Solo Shuffle/Blitz; GW2 (por profissão) | [1][23] |
| 7 | **Padrão — campeão por classe com recompensa de status** | Lineage II Hero; BDO estátua do 1º de cada classe | [34][48] |
| 8 | **Antipadrão — campeão por classe com poder e sem trava contra entrega de pontos** | Lineage II (relato) | [36] C |
| 9 | **Antipadrão — ranking por tempo jogado relativo aos outros com decaimento forte** (exige dedicação extrema; compartilhamento de conta) | WoW 1.4–1.12 e Classic 2019 | [17][18] |
| 10 | **Padrão — valor do abate cai com morte repetida do mesmo alvo** | WoW clássico (24 h), WAR (−25% por morte), MU Gens (abate repetido não rende, guia de fã) | [17][53][40] |
| 11 | **Padrão — fila solo separada de pré-formado, ou limite de grupo** | GW2 grupo máximo de 2 (2016); WoW Solo Shuffle; Blitz solo/dupla | [26][1][11] |
| 12 | **Antipadrão — fila que depende de um papel escasso** (curandeiro) | WoW Solo Shuffle: ~4 DPS por curandeiro | [10] |
| 13 | **Padrão — colocação + reinício suave + decaimento por inatividade no topo** | GW2 (2016), BDO Solare | [26][48] |
| 14 | **Padrão — punição de abandono que conta como derrota total** | WoW (perde como se perdesse as 6 rodadas, 2022); BDO (perda fixa por faixa) | [1][10][48] |
| 15 | **Padrão — punir quem compra e quem vende vitória; corrigir erro de punição em público** | WoW 2017 (30 dias de compensação) | [16] |
| 16 | **Antipadrão — punição branda e temporária** criticada como "comparativamente branda" | GW2 2017 | [27] |
| 17 | **Padrão — decisão de balanceamento com dado estratificado + jogo + opinião** | Riot, Blizzard HotS, Supercell | [64][68][69] |
| 18 | **Antipadrão — "creep" (cada novidade um pouco mais forte)** | Riot sobre mobilidade, 2021 | [67] |
| 19 | **Padrão — formato pequeno só onde o balanceamento aguenta** | WoW Season of Discovery sem arena (2023) | [19] |
| 20 | **Padrão — divisão de regras por modo (PvE/PvP/WvW) como ferramenta, mas com custo de clareza** | GW2 (divisões desde 2017; reclamação de jogadores sobre ritmo diferente entre modos) | [31] B/C trecho |
| 21 | **Padrão — modo de treino sem risco para novatos** | WoW Training Grounds contra NPCs (2026) | [12] |
| 22 | **Padrão — alcance de atraso (catch-up) na moeda de PvP** | WoW Shadowlands (teto semanal acumulável, depois removido) | [9] |
| 23 | **Padrão — ranking feito pela comunidade a partir de registro oficial** | EVE zKillboard via API oficial | [56] |
| 24 | **Padrão — evento de massa com disfarce e redução de dano entre jogadores** | MU Chaos Castle | [37] |
| 25 | **Antipadrão — pareamento que ignora quem fica na fila de madrugada** (contas próprias se encontrando em baixa população) | MTG Arena (fora do gênero; relato) | [76] C |

---

## 6. Perguntas que o projeto precisa responder antes de criar ranking, temporada ou arena

Sem propor regra nem valor. Cada pergunta aponta a evidência que a motiva.

**População e formato**
1. Quantos jogadores ativos de nível alto estarão online no horário de pico e fora dele? Com esse número, quantas partidas por hora cada formato (1x1, grupo pequeno, massa) consegue formar sem juntar pessoas de rating muito distante? [23][26][32]
2. O ranqueado terá horário fixo (como o BDO) para concentrar a população, ou fila aberta o dia todo? [48]
3. Algum papel ou classe é escasso (como o curandeiro no WoW)? Se a fila depender dele, o que acontece com o tempo de espera dos outros? [10]
4. Quantos "baldes" de pareamento (formatos, faixas de nível, mapas) a população suporta sem deixar alguém sem oponente? [70]
5. Os eventos que já existem (todos-contra-todos, guerra de guildas, cerco) já cobrem parte do que um ranking mediria? [37]

**Equipamento**
6. Em cada formato, quanto da vitória deve vir do equipamento e quanto da habilidade? O ranking vai medir habilidade, poder ou os dois? [30][44][48]
7. Se houver normalização ou teto, como o equipamento continua valioso fora do modo ranqueado (o que o jogo promete ao jogador que aprimorou até +15)? [7][8]
8. O escudo de PvP e o teto de dano por golpe já funcionam como mitigação de PvP? Como evitar a escalada vista no MoP (ajustar o número a cada patch)? [5][6]

**Classes e campeões**
9. Com 16 classes e população pequena, cada classe terá jogadores suficientes para um "campeão de classe" ter disputa? Qual é o número mínimo de participantes por classe para o título fazer sentido? [36]
10. O título de campeão dá status ou poder? Se der poder, como evitar que grupos entreguem pontos a um escolhido? [34][36]
11. O balanceamento vai mirar 1x1, grupo pequeno ou massa? O que o jogo diz ao jogador quando uma classe perde sempre o 1x1 para outra? [19]

**Rating e manipulação**
12. Qual sistema de rating e quantas partidas de colocação a população permite? Como o novato entra (incerteza alta, como no Glicko/TrueSkill)? [26][59][61]
13. O que é punido: compra e venda de vitória, conta compartilhada, abandono, abate combinado? Com que prova, e como se corrige punição errada? [15][16][27]
14. O ranking vai contar abates? Se sim, o que impede dois amigos de trocarem mortes (valor que cai por alvo repetido, janela de tempo)? [17][53]
15. Haverá decaimento por inatividade, e só no topo ou para todos? [17][26][48]

**Temporada**
16. Duração da temporada versus tempo para a amostra fechar: quantas partidas por jogador cabem numa temporada? [61]
17. O que reinicia: rating, título, recompensa, equipamento? [2][26]

**Acesso de novatos**
18. Como o novato aprende sem virar alvo? Treino contra NPC, faixas por nível ou poder, equipamento inicial? [12][37]
19. Como quem chega no meio da temporada alcança os outros? [9]

**Métricas a observar (para depois que houver telemetria)**
- Tempo de fila por formato, por faixa de rating e por classe/papel; partidas formadas por hora.
- Diferença média de rating e de poder de equipamento entre os lados de cada partida.
- Matriz de confrontos 1x1 e taxa de vitória por classe em grupo pequeno e em massa, por faixa de rating e de equipamento, com número de partidas e de jogadores distintos por célula.
- Taxa de escolha por classe entre quem joga ranqueado × população total.
- TTK mediano por par de classes; segundos em CC por minuto; cura efetiva por minuto; duração das partidas.
- Taxa de abandono por formato; partidas repetidas entre as mesmas duas contas/grupos (indicador de troca de vitória); abates repetidos do mesmo alvo.
- Fração do escudo de PvP absorvida antes da vida e número de golpes que batem no teto de dano.
- Retenção de quem entra no ranqueado nas primeiras partidas (quem perde as 10 primeiras volta?).

---

## 7. O que não foi possível confirmar

- **Silkroad:** regras de Battle Arena, Capture the Flag e ranking de honra — não encontrado.
- **MU Online:** existência de "Hall of Fame" oficial ou ranking de duelo — não encontrado; valores da Gens (+5/−3, abate repetido sem pontos, limiares de posto) só em guia de fã [40]. Data exata do duelo com 4 salas — não confirmada.
- **Lineage II:** fórmula de transferência de pontos da Olimpíada, número mínimo de partidas (9, 10 ou 15 conforme a fonte) e resposta oficial à entrega de pontos — não confirmados; ano do anúncio "Grand Olympiad Starts June 1" do Classic (provável 2019, Hipótese).
- **WoW:** percentuais do retorno decrescente de honra no clássico; data de fim do 5v5; data de início do Rated Battleground; incentivo concreto a curandeiros no Solo Shuffle; citação "matando em dois golpes" do Midnight (só trecho).
- **GW2:** data e motivo oficial do fim dos títulos de tabela; regras atuais das arenas 2v2/3v3; números de população.
- **Albion:** valores oficiais de teto/limiar de poder de item (wiki oficial bloqueada; números de banco de dados de fã).
- **Tibia:** se os torneios foram encerrados em junho de 2021 (só relato de comunidade).
- **DAoC:** fórmula de realm points e regra de abate repetido (só relato de 20 min).
- **Glicko-2:** o PDF original de Glickman não pôde ser lido; os parâmetros vieram da Wikipedia, que cita o PDF.
- **Exemplo documentado de problema de alcance** em MMORPG — não encontrado.
- **Como algum jogo controla o equipamento na análise de balanceamento por classe** — não encontrado publicado.

---

## 8. Bibliografia

Todas acessadas em 2026-12-09. "Trecho" = lida só pelo trecho da busca.

| nº | Título | Autor/organização | URL | Época/versão | Grau | Uso |
|---|---|---|---|---|---|---|
| 1 | Solo Shuffle | Warcraft Wiki | https://warcraft.wiki.gg/wiki/Solo_Shuffle | WoW 9.2 (2022) a 12.x (2026) | B | Formato, rating por especialização, títulos |
| 2 | Gladiator (title) | Warcraft Wiki | https://warcraft.wiki.gg/wiki/Gladiator_(title) | WoW 2.1.2 (2007) a 12.0.1 (2026) | B | Regras do título por época |
| 3 | Diminishing returns | Warcraft Wiki | https://warcraft.wiki.gg/wiki/Diminishing_returns | WoW 2015–2026; Classic | B | DR, janela, teto de 6 s |
| 4 | Dampening | Warcraft Wiki | https://warcraft.wiki.gg/wiki/Dampening | WoW 2013–2020 | B | Relógio contra empate |
| 5 | Resilience | Warcraft Wiki | https://warcraft.wiki.gg/wiki/Resilience | WoW 2.0.1 (2006) a 8.3.0 (2020) | B | Mitigação de PvP e remoção |
| 6 | Battle Fatigue | Warcraft Wiki | https://warcraft.wiki.gg/wiki/Battle_Fatigue | WoW 5.1–6.0.2 (2012–2014) | B | Redução de cura em PvP |
| 7 | The History and Future of PvP Gearing (trecho) | Mystzr / Wowhead | https://www.wowhead.com/news/the-history-and-future-of-pvp-gearing-which-systems-would-work-best-in-317982 | 15/09/2020, Legion–BfA | B | Modelos do Legion e volta do equipamento |
| 8 | Dragonflight PvP Season guides (trecho) | Icy Veins | https://icy-veins.com/wow/dragonflight-pvp-season-1-guide | WoW 10.x (2022–2024) | B | Nível de item de PvP |
| 9 | Conquest | Warcraft Wiki | https://warcraft.wiki.gg/wiki/Conquest | WoW 8.0.1–9.2 (2018–2022) | B | Teto semanal acumulável |
| 10 | Solo Shuffle Update - December 16 | Kaivax / Blizzard | https://us.forums.blizzard.com/en/wow/t/solo-shuffle-update-december-16/1450825 | 17/12/2022 | A | 4 DPS por curandeiro, abandono |
| 11 | Battleground Blitz | Warcraft Wiki | https://warcraft.wiki.gg/wiki/Battleground_Blitz | WoW 10.2–11.0 (2023–2024) | B | Campo de batalha solo |
| 12 | Training Grounds | Warcraft Wiki | https://warcraft.wiki.gg/wiki/Training_Grounds | WoW 12.0–12.1 (2026) | B | Novatos contra NPCs |
| 13 | Take up Arms with Midnight's PvP Updates | Blizzard | https://eu.forums.blizzard.com/en/wow/t/take-up-arms-with-midnight%E2%80%99s-pvp-updates/587373 | 02/09/2025 | A | Training Grounds e objetivo declarado |
| 14 | Stunning! Massive Interrupts and CC Buff in PvE and CC Nerfs in PvP (trecho) | Icy Veins | https://wp-prod.icy-veins.com/?p=101403 | Midnight alpha (2025) | B | DR 100→50→imune, 16 s |
| 15 | Blizzard cracks down on arena win trading | Engadget | https://www.engadget.com/2008/05/11/blizzard-cracks-down-on-arena-win-trading/ | 11/05/2008 | B | Punição de troca de vitórias |
| 16 | WoW: Ban wave hits numerous innocents | Mein-MMO | https://mein-mmo.de/en/wow-bannwelle-win-trading-unschuldige,153840 | 06/05/2017 | B | Banimentos e compensação |
| 17 | Honor system (Classic) | Warcraft Wiki | https://warcraft.wiki.gg/wiki/Honor_system_(Classic) | WoW 1.4–1.12 (2005) e Classic | B | Postos, decaimento, retornos |
| 18 | The grind to rank 14 in WoW Classic demands sacrifices (trecho) | Mein-MMO | https://mein-mmo.de/en/the-grind-to-rank-14-in-wow-classic-demands-sacrifices-why-is-it-so-tough,462479/ | Classic 2019 | B | Custo de tempo; compartilhamento de conta |
| 19 | WoW Community Council Live Chat - December 8 | Blizzard | https://us.forums.blizzard.com/en/wow/t/1736513/7 | 08/12/2023 (Season of Discovery) | A | Arena exige mais balanceamento |
| 20 | Arena changed in patch 3.0.8 (trecho) | Engadget | https://www.engadget.com/2009/01/21/arena-changed-in-patch-3-0-8/ | 21/01/2009 | B | MMR oculto |
| 21 | Spell batching impact PTR (trecho) | WoWisClassic | https://www.wowisclassic.com/en/news/spell-batching-impact-ptr/ | Classic 1.13.7 (2021) | B | Latência |
| 22 | Battle for Azeroth Pre-Patch Notes | Blizzard | https://worldofwarcraft.blizzard.com/en-us/news/21959894/battle-for-azeroth-pre-patch-notes | 8.0.1 (2018) | A | Fim de temporada, War Mode |
| 23 | Finding the perfect match | Justin O'Dell / ArenaNet | https://guildwars2.com/en/news/finding-the-perfect-match | 20/11/2014 | A | Glicko-2, pareamento, grupos |
| 24 | Announcing Improvements to PvP and the Ladder Test Season | John Corpening / ArenaNet | https://guildwars2.com/en/news/announcing-improvements-to-pvp-and-the-ladder-test-season | 19/11/2014 | A | Fila de 1 a 5, recompensas |
| 25 | Introducing PvP Leagues | John Corpening / ArenaNet | https://guildwars2.com/en/news/introducing-pvp-leagues | 10/08/2015 | A | Divisões, recompensas cosméticas |
| 26 | Upcoming Changes for PvP League Season 5 | ArenaNet | https://guildwars2.com/news/upcoming-changes-for-pvp-league-season-5 | 06/12/2016 | A | Grupo máximo de 2, colocação, decaimento |
| 27 | Guild Wars 2: Developer catches PvP cheaters | Mein-MMO | https://mein-mmo.de/en/guild-wars-2-pvp-betrueger,167404 | 26/07/2017 | B | "Desonrado" até o fim da temporada |
| 28 | Guild Wars 2 bans over 80 accounts (trecho) | Mein-MMO | https://mein-mmo.de/en/guild-wars-2-bans-over-80-accounts-that-are-said-to-have-ruined-tournaments,731907 | 07/10/2021 | B | 83 contas banidas |
| 29 | You will no longer be able to obtain PvP leaderboard titles (trecho) | Fórum oficial GW2 (jogadores) | https://en-forum.guildwars2.com/topic/37312-you-will-no-longer-be-able-to-obtain-pvp-leaderboard-titles/ | Data não confirmada | C | Fim dos títulos de tabela |
| 30 | Structured PvP / PvP Build (trecho) | Guild Wars 2 Wiki | https://wiki.guildwars2.com/wiki/Structured_PvP | GW2 atual | B | Normalização, amuletos |
| 31 | Category:Split skills (trecho) e entrevista de design (trecho) | GW2 Wiki; PC Gamer | https://wiki.guildwars2.com/wiki/Category:Split_skills ; https://www.pcgamer.com/guild-wars-2-systems-designer-talks-skill-design-depth-and-balancing/2 | 2016–2024 | B | Divisão PvE/PvP/WvW |
| 32 | PvP discussion: matchmaking and leagues (trecho, fala da equipe) | Fórum oficial GW2 | https://en-forum.guildwars2.com/topic/14514-pvp-discussion-matchmaking-and-leagues | ~2017 | A | Faixa de rating × fila |
| 33 | L2: The Grand Olympiad has begun | Ten Ton Hammer | https://www.tentonhammer.com/news/l2-the-grand-olympiad-has-begun | 02/03/2006 | B | Olimpíada e Hero |
| 34 | Grand Olympiad Starts June 1 (trecho; página redireciona) | NCSOFT | https://www.lineage2.com/news/grand-olympiad-starts-june-1 | Lineage II Classic (ano provável 2019) | A | Hero por classe, recompensas, 10 batalhas |
| 35 | Hero System & Grand Olympiad | Ludo.guide | https://www.ludo.guide/guide/lineage-ii/tips-secrets/pvp-tactics-preparation/hero-system-grand-olympiad | Sem versão | C | Partidas por classe e sem classe |
| 36 | Perfil/post sobre "feeding" na Olimpíada (trecho) | Jogador no fórum oficial | https://forums.lineage2.com/profile/123332-w0xy/ | Sem data | C | Entrega de pontos |
| 37 | What is Chaos Castle? | Webzen | https://muonline.webzen.com/en/gameinfo/guide/detail/119 | MU moderno | A | Todos-contra-todos nivelado |
| 38 | Illusion Temple | Webzen | https://muonline.webzen.com/en/gameinfo/guide/detail/129 | MU moderno | A | 5v5 sorteado |
| 39 | Gens | Webzen | https://muonline.webzen.com/en/gameinfo/guide/detail/38 | MU moderno | A | Facções, perda ao sair |
| 40 | Gens (trecho) | MU Online Fanz | https://muonlinefanz.com/guide/systems/gens | Sem versão | C | Pontos e abate repetido |
| 41 | PvP mechanics / duelo (trecho) | MU Online Fanz | https://muonlinefanz.com/guide/systems/pvp-mechanics | Sem versão | C | Duelo, 4 salas, espectadores |
| 42 | Tormented Square (trecho) | Webzen | https://muonline.webzen.com/en/gameinfo/guide/detail/165 | MU moderno | A | Evento ranqueado |
| 43 | Battle Core (trecho) | Webzen | https://muonline.webzen.com/en/gameinfo/guide/detail/163 | MU moderno | A | Entre servidores (só título visto) |
| 44 | Arena / Crystal League (trecho) | Albion Database (fã) | https://www.albiondatabase.com/content/arena | Albion atual | C | Tetos de poder de item |
| 45 | Into the Fray Patch 3 Improves Crystal Arena Matchmaking | Player.One | https://www.player.one/albion-online-fray-patch-3-improves-crystal-arena-matchmaking-and-rank-149070 | 20/07/2022 | B | Rank × habilidade |
| 46 | Albion patch notes (Hellgates, Corrupted Dungeons) (trecho) | SteamDB (cópia de notas) | https://steamdb.info/patchnotes/19049332 | 2024–2025 | B | Limiares e escala de IP |
| 47 | Albion Online Season 17 Crystal ranking changes (trecho) | MMOs.com | https://mmos.com/news/albion-online-season-17-crystal-ranking-changes | 2023? | B | Reinício de rank |
| 48 | Arena of Solare (wiki oficial) | Pearl Abyss | https://www.naeu.playblackdesert.com/en-us/Wiki?wikiNo=255 | BDO 2022–2026 | A | Normalização, rank, decaimento, campeão por classe |
| 49 | Season 1 of Arena of Solare (trecho) | Pearl Abyss (release) | https://pressreleases.triplepointpr.com/2022/08/17/season-1-of-arena-of-solare-a-3v3-pvp-mode-with-equalized-gear-arrives-in-black-desert-online/ | 17/08/2022 | A | Data de lançamento |
| 50 | Tournaments (trecho) | TibiaWiki (Fandom) | https://tibia.fandom.com/wiki/Tournaments | Tibia 2019–2021? | B | Mundos de torneio |
| 51 | How do tournaments work (trecho) | TibiaQA | https://www.tibiaqa.com/3378/how-do-tournaments-work | Sem data | C | Encerramento em 2021 (não confirmado) |
| 52 | Sanya talks about Realm Points (trecho) | Allakhazam | https://wow.allakhazam.com/story.html?story=371 | DAoC ~2002–2005 | C | Realm points |
| 53 | Renown Points (WAR) (trecho) | Allakhazam wiki | https://wow.allakhazam.com/wiki/Renown_Points | Warhammer Online 2008 | B | Retorno decrescente 25% |
| 54 | Renown rank cap (trecho) | Engadget | https://www.engadget.com/tag/renown-rank | WAR 1.4.0 | B | Teto de renown 100 |
| 55 | AT XVII Rules and Registration (trecho) | CCP Games | https://eveonline.com/news/view/at-xvii-rules-and-registration | 2021 | A | Formato do torneio |
| 56 | About zKillboard | zKillboard (comunidade) | https://zkillboard.com/information/about/ | Atual | B | Ranking feito pela comunidade |
| 57 | Metin2 Rankings | Gameforge | https://gameforge.com/en-GB/games/metin2-rankings.html | Atual | A | Rankings sazonais |
| 58 | The Glicko System / Glicko-2 (PDF não legível) | Mark Glickman | http://www.glicko.net/glicko/glicko2.pdf | 1995–2013 | A | Referência do método (dados via [59]) |
| 59 | Glicko rating system | Wikipedia | https://en.wikipedia.org/wiki/Glicko_rating_system | — | B | RD, volatilidade, τ, usuários |
| 60 | TrueSkill: A Bayesian Skill Rating System (trecho) | Herbrich, Minka, Graepel / Microsoft Research | https://papers.nips.cc/paper_files/paper/2006/file/f44ee263952e65b3610b8ba51229d1f9-Paper.pdf | NIPS 2006 | A | Método |
| 61 | TrueSkill Ranking System | Microsoft Research | https://www.microsoft.com/en-us/research/project/trueskill-ranking-system/ | — | A | μ, σ, μ−3σ, partidas necessárias |
| 62 | TrueSkill 2 | Minka, Cleven, Zaykov / Microsoft Research | https://www.microsoft.com/en-us/research/publication/trueskill-2-improved-bayesian-skill-rating-system/ | 2018 | A | 52% → 68% |
| 63 | Elo rating system | Wikipedia | https://en.wikipedia.org/wiki/Elo_rating_system | — | B | Elo, K, problemas |
| 64 | /dev: Balance Framework Update | Riot Games | https://www.leagueoflegends.com/en-us/news/dev/dev-balance-framework-update/ | 30/06/2020 | A | Quatro públicos, regra de nerf/bônus, amostra |
| 65 | /dev: Balancing New Champions; State of Gameplay Sep 2021 (trecho) | Riot Games | https://www.leagueoflegends.com/en-us/news/dev/dev-balancing-new-champions/ | 2019–2021 | A | Curva de maestria, Viego |
| 66 | Insights blog (trecho) | Riot Games | https://riotgames.com/en/work-with-us/disciplines/insights/get-data-informed-on-the-insights-blog | Dados de 2013 | A | Yasuo 36% |
| 67 | Quick Gameplay Thoughts: May 28 | Riot Scruffy / Riot Games | https://www.leagueoflegends.com/en-gb/news/dev/quick-gameplay-thoughts-may-28/ | 28/05/2021 | A | Mobilidade e "creep" |
| 68 | From the Bullpen: Balancing Imbalances | John Hodgson / Blizzard | https://news.blizzard.com/en-us/heroes-of-the-storm/17989308/null | HotS (sem data na página) | A | Jogo + opinião + dado |
| 69 | Clash Royale's card balancing guru leans less on metrics | Kris Graft / Game Developer | https://www.gamedeveloper.com/design/-i-clash-royale-i-s-card-balancing-guru-leans-less-on-metrics-more-on-design-intuition | 21/03/2017 | B | Uso × vitória; ritmo mensal |
| 70 | GDC: The Blizzard Approach to Multiplayer Design | Game Developer | https://www.gamedeveloper.com/game-platforms/gdc-the-blizzard-approach-to-multiplayer-design | 21/02/2008 | B | Pardo: percepção, poucos baldes |
| 71 | Balancing Multiplayer Games, partes 1–3 (trecho) | David Sirlin | https://sirlin.net/articles/balancing-multiplayer-games-part-2-viable-options | Anos 2000 | A | Opções viáveis, jogada dominante |
| 72 | How Games Get Balanced (transcrição, trecho) | Game Maker's Toolkit | https://amara.org/subtitles/53cqjOHT6p9I/en/1/download/How%20Games%20Get%20Balanced%20%20Game%20Makers%20Toolkit.en.txt | ~2021 | B | Matriz vitória × escolha; Akali |
| 73 | Balancing League of Legends for… (trecho) | Greg Street / GDC Vault | https://gdcvault.com/play/1024684/Balancing-League-of-Legends-for | GDC 2017 | A | Balancear para novatos e profissionais |
| 74 | LoL developer says: a myth about champion balance (trecho) | Mein-MMO | https://mein-mmo.de/en/lol-developer-says-a-myth-about-champion-balance-that-many-believe-is-false,1009014 | ~2022 | B | Especialistas × novatos |
| 75 | GW2 patch brings profession adjustments (trecho) | PC Gamer | https://www.pcgamer.com/guild-wars-2-patch-professions | Sem data | B | Deixar o meta estabilizar |
| 76 | Major issue plaguing MTG players (trecho) | MTGRocks | https://mtgrocks.com/major-issue-plaguing-mtg-players-with-seemingly-no-wotc-action/ | Sem data | C | Troca de vitórias em baixa população |
| 77 | Bannable offenses: win trading (trecho) | Riot Games (Wild Rift) | https://support.riotgames.com/en-us/wild-rift/account/bannable-offenses-win-trading | Atual | A | Perda de rank e recompensa |
| 78 | Season 21 Abilities Tuning Preview (trecho) | Bungie | https://www.bungie.net/7/en/News/article/s21_abilities_tuning | 2023 | A | Corte de mobilidade sem limite no PvP |

Contagem: 78 fontes — grau A = 32; grau B = 37; grau C = 9. Fontes lidas só pelo trecho: 38 (marcadas "trecho" no título).
