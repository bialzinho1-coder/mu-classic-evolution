# Índice da pesquisa competitiva

> Mapa dos cinco relatórios de `Documentation/Research/Competitivo/`, todos com data de acesso 2026-12-09. Contagens copiadas da linha "Contagem" no fim da bibliografia de cada relatório (conferidas em 2026-12-09). Este índice **não substitui** os relatórios: aponta onde está cada assunto. Quando um relatório ganhar "Atualização" ou houver um 06, atualize esta tabela e o histórico da skill.

## 1. Os cinco relatórios

| Nº | Arquivo | Cobre | Jogos com ficha ou linha de tabela | Fontes (A / B / C = total) | Lidas só pelo trecho |
|---|---|---|---|---|---|
| 01 | `01_cercos_territorio_guildas.md` | Cerco de castelo, guerra territorial, guerra de guildas, alianças, monopólio, conluio, número | MU (Castle Siege, Crywolf), Lineage II, Albion, EVE (soberania), GW2 WvW, BDO, DAoC, Warhammer Online, WoW (Wintergrasp, Tol Barad), Ragnarok (WoE), Throne and Liberty, New World, Tibia, Metin2, Silkroad, ArcheAge | 19 / 31 / 1 = **51** (três B com conteúdo de opinião marcados C) | não declarado em número (marca "Confirmado (resumo)") |
| 02 | `02_pvp_aberto_pk_spots_bosses.md` | PK e bandeira, penalidades, proteção de iniciante, bosses de mundo, eventos, recompensa por cabeça, caravanas, spots | MU, Lineage II, Tibia, Ultima Online, EVE, Albion, Silkroad, Metin2, BDO, WoW (Classic, War Mode), GW2, Warhammer, DAoC, New World, Throne and Liberty, ArcheAge | 25 / 28 / 12 = **65** | 26 |
| 03 | `03_arenas_rankings_temporadas_balanceamento.md` | Arenas, duelo, rankings, temporadas, rating (Elo, Glicko-2, TrueSkill), troca de vitórias, campeão de classe, balanceamento, controle e cura, tamanho de amostra | WoW (TBC–BfA e moderno), GW2 sPvP, Lineage II (Olimpíada), MU (duelo, Gens), Albion, BDO, Tibia, DAoC, Warhammer, EVE (Alliance Tournament), Metin2, Silkroad | 32 / 37 / 9 = **78** | 38 |
| 04 | `04_economia_monetizacao_retencao_operacao.md` | Torneiras e sumidouros, mercado, monetização e pay-to-win (escala §3b), bots, venda de moeda e dupes, retenção e catch-up, operação ao vivo, comunidade, equipe, pontos legais | EVE, Albion, OSRS / RS3, WoW (Classic e moderno), GW2, BDO, Lineage II e Lineage Classic, MU (loja e talismãs), MapleStory, New World, Diablo II e IV, Ultima Online, Tibia, Path of Exile, Silkroad, Metin2 | 39 / 63 / 8 = **110** (graus mistos contados pelo principal) | 78 |
| 05 | `05_engenharia_multijogador_competitivo.md` | Rede, desempenho em massa, autoridade do servidor e anti-trapaça, persistência e livro-razão de itens, agendamento, telemetria, carga e playtest | EVE (TiDi, nós), GW2, Albion, WoW, PlanetSide 2, New World, Ultima Online, Riot / Valve / Blizzard (FPS e MOBA, marcados quando não se transfere), documentação .NET e PostgreSQL | 52 / 12 / 2 = **66** | 43 |
| | | | **Total** | **167 / 171 / 32 = 370** | |

**Convenções comuns:** [n] aponta para a bibliografia do próprio relatório; Confirmado / Confirmado (trecho ou resumo) / Hipótese; A oficial ou do desenvolvedor, B wiki mantida ou imprensa, C fórum, relato, guia de fã, servidor privado. Os relatórios 03 e 04 têm bibliografia na seção 8; os outros, na seção 7.

## 2. Por assunto (onde procurar primeiro)

| Assunto | Relatório e seção | Skill que usa |
|---|---|---|
| Cerco: calendário, seleção, vantagem da defesa, rotação | 01 §2, §3.1-3.16, §4 | `castle-siege` |
| Guerra territorial, aliança, monopólio, conluio, guilda pequena | 01 §1, §4, §5 | `guild-territorial-warfare` |
| PK, bandeira, penalidade, legítima defesa | 02 §2(a), §3 | `competitive-pvp` |
| Proteção de iniciante | 02 §2(b); 04 §4f | `competitive-pvp`, `player-retention` |
| Bosses de mundo e eventos | 02 §2(c) | `world-bosses-events` |
| Recompensa por cabeça, caravana, recurso | 02 §2(d) | `competitive-pvp` (não aprovado) |
| Arena, duelo, ranking, temporada, rating | 03 §2(a)-(b), §4.5 | `ranking-matchmaking` |
| Diferença de equipamento no PvP | 03 §2(c) | `pvp-balancing`, `itemization-design` |
| Controle de grupo e cura | 03 §2(d) | `combat-design` |
| Matriz de confrontos, taxa de vitória, amostra | 03 §4.1-4.4 | `pvp-balancing`, `pvp-playtesting` |
| Torneiras, sumidouros, inflação, mercado | 04 §2a-2b, §3a | `mmorpg-economy` |
| Monetização e escala de pay-to-win | 04 §2c, §3b, §6 "Antes de definir monetização" | `game-monetization` |
| Bots, venda de moeda, dupes | 04 §2d; 05 §2(c)-(d) | `mmorpg-economy`, `live-operations`, `server-authority-anticheat` |
| Retenção, catch-up, servidor novo | 04 §2e, §3c | `player-retention` |
| Operação ao vivo, incidente, punição, equipe, comunidade | 04 §4a-4e; 05 §2(c) | `live-operations` |
| Rede, latência, justiça | 05 §2(a) | `server-authority-anticheat` |
| Desempenho em massa, orçamento de tick | 05 §2(b) | `pvp-playtesting` |
| Persistência, transação, livro-razão de itens, cópia | 05 §2(d) | `database-persistence` |
| Agendamento de eventos | 05 §2(e) | `event-scheduling` |
| Telemetria | 05 §2(f) | `telemetry-analytics` |
| Teste de carga e playtest | 05 §2(g) | `pvp-playtesting` |
| Perguntas antes de abrir / antes de ranking | 01 §5; 02 §5; 03 §6; 04 §6; 05 §5 | `mmorpg-game-design`, `decisao-estrategica` |

## 3. Lacunas declaradas (seção "O que não foi possível confirmar" de cada relatório)

| Relatório | Lacunas principais |
|---|---|
| 01 (§6) | MU: Lord Mix, Land of Trials, limite de guildas por aliança, mudanças do Castle Siege por temporada; Lineage II Interlude e Classic sem fonte A/B legível; Albion e GW2 de 2025–2026; resultado da Fase Dois da EVE; Silkroad, Perfect World, ArcheAge, Metin2 sem fonte oficial; nenhum estudo acadêmico ou GDC sobre cercos |
| 02 (§6) | MU: taxas de queda de item e perda de XP do PK antes da Season 9, loot de boss; Lineage II: proteção de iniciante; UO: data do Trammel; EVE: se as recompensas voltaram depois de 2020; Tibia: nenhum sistema oficial de reserva de spot; nenhum estudo quantitativo de PK |
| 03 (§7) | MU: Hall of Fame e ranking de duelo não encontrados, valores da Gens só em guia de fã; fórmula da Olimpíada do L2; PDF do Glicko-2 não lido; nenhum exemplo documentado de problema de alcance; nenhum jogo publicou como controla equipamento na análise por classe |
| 04 (§7) | MU: joias como moeda e inflação de Zen (só C), reação ao Talismã do Caos; retenção de novatos da EVE sem fonte primária; erro de banimento da Jagex; receita ou população antes e depois de mudanças de monetização (nenhum estúdio publicou); efeito do Trammel isolado; efeito comportamental do aprimoramento com falha; alcance do art. 20 da Lei 15.211/2025 (questão jurídica) |
| 05 (§6) | Palestras GDC de rede de MMO; arquitetura de batalha do PlanetSide 2 e do New World; causa técnica dos dupes do New World; fonte A sobre livro-razão de itens de MMO real; orçamento de tick de MMO de massa; roteiro publicado de playtest de PvP em massa; retenção de telemetria sob a LGPD |

**Lacuna transversal:** nenhum relatório traz série de dados antes e depois de uma mudança, publicada pelo estúdio, sobre retenção ou receita. Quase todo "deu certo" é declaração ou reversão posterior, não medida.

## 4. Assuntos que a biblioteca não cobre (pedir estudo novo)

Passe de batalha (o 04 não o estuda; ver `game-monetization`); rivalidade como fator de retenção (nenhuma fonte); MMOs de servidor pequeno ou comunitário com dados próprios; interface e legibilidade de combate em PvP de massa; acessibilidade.
