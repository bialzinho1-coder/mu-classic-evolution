# ranking-matchmaking — fundamentos

> Conhecimento extenso da skill. Referências do relatório `Documentation/Research/Competitivo/03_arenas_rankings_temporadas_balanceamento.md` (**R03 [n]**, bibliografia §8) e do `02_pvp_aberto_pk_spots_bosses.md` (**R02 [n]**). Nada aqui é regra aprovada para o projeto. `P/` = `Server/src/MuClassicEvolution.Server.Persistence/`; `H/` = `Server/src/MuClassicEvolution.Server.Host/`.

## 1. Vocabulário com definição operacional

| Termo | Definição | Como se mede |
|---|---|---|
| **Ranking** | Ordenação pública por uma medida (nível, abates, vitórias, pontos, rating) | Medida, janela (permanente/temporada), quem entra (mínimo de partidas) |
| **Temporada** | Período com início e fim em que a medida vale; no fim, algo reinicia | Duração; o que reinicia (rating, título, recompensa, equipamento) (R03 §6 perguntas 16-17) |
| **Arena** | Lugar ou modo fechado de PvP com formato definido | Formato (1x1, 3v3, 5v5), duração, regra de empate |
| **Duelo combinado** | Luta consentida entre dois jogadores, sem PK nem penalidade | Convite e aceite, placar, lugar |
| **Título** | Marca pública de feito | Quem concede, por quanto tempo, o que dá (status/poder) |
| **Campeão por classe** | O melhor de cada classe num período | Participantes por classe; mínimo de partidas |
| **Rating** | Número que estima habilidade a partir de resultados | Sistema (Elo, Glicko-2, TrueSkill); incerteza; partidas até estabilizar |
| **MMR oculto** | Rating usado só para parear, diferente do mostrado | — (WoW 2009, GW2 2014, R03 [20][23] (trecho: [20])) |
| **Pareamento** | Escolha de quem enfrenta quem | Diferença média de rating entre os lados; tempo de fila |
| **Balde** | Cada divisão da fila (formato × faixa × classe × mapa) | Partidas por hora por balde |
| **Colocação** | Partidas iniciais com mudança grande de rating | Número de partidas (GW2: 10, R03 [26]) |
| **Decaimento** | Perda de pontos por inatividade | Para quem (topo ou todos), a partir de quando |

## 2. Formatos e o que cada um pede

| Formato | Pede | Problema típico | Referência |
|---|---|---|---|
| Duelo livre, sem rating | Convite, placar, lugar | Nenhum ranking: baixo risco | WoW (duelo sem rating), R03 §2(a) |
| Duelo com placar e espectadores | Salas, até N abates | — | MU moderno: duelo até 10 abates, 4 salas, buff de 60 min ao vencedor (R03 [41] (trecho), grau C) |
| Arena pequena ranqueada (2v2, 3v3) | Balanceamento fino 1x1/pequeno grupo, fila, rating | Exige mais balanceamento que massa | WoW SoD sem arena (R03 [19]) |
| Fila solo × pré-formado | Separar ou limitar grupo | Grupo organizado vence por coordenação | GW2: grupo máximo de 2 em 2016 (R03 [26]); tamanho do maior grupo prevê o resultado (R03 [23]) |
| Todos contra todos em evento | Já existe: Chaos Castle | Times informais | R03 [37]; código: `H/ChaosCastleService.cs` |
| Horário fixo | Concentra a população | Quem não pode no horário fica fora | BDO Solare (R03 [48]) |
| Torneio | Organização, chaves | Conluio entre equipes | EVE Alliance Tournament (R03 [55] (trecho)); GW2 baniu 83 contas por arruinar torneios (R03 [28] (trecho)) |

## 3. Sistemas de rating

| Sistema | Ideia | Serve quando | Não serve quando | Fonte |
|---|---|---|---|---|
| **Sem rating** (só placar do evento) | Ordem do próprio evento | População pequena; reconhecimento por evento | Precisa parear por habilidade | — |
| **Elo** | Probabilidade logística pela diferença (escala 400); fator K | 1x1, regra transparente | Sem incerteza; inflação/deflação; escolha de oponente | R03 [63] |
| **Glicko / Glicko-2** | Rating + desvio (RD); Glicko-2 acrescenta volatilidade (σ padrão 0,06; τ entre 0,3 e 1,2) | Novatos e inativos mudam rápido; mede confiança | Precisa de "períodos de rating"; mais parâmetros | R03 [58][59]; GW2 usa (R03 [23]) |
| **TrueSkill** | μ e σ (25 e 8,333); mostrado μ − 3σ; equipes = soma | Equipes e vários jogadores | Muitas partidas em equipe grande (12 em 1x1, 46 em 4v4, 91 em 8v8; até 3× em condições ruins) | R03 [60][61] (trecho: [60]) |
| **TrueSkill 2** | Usa abandono, grupo, abates, experiência | Previsão melhor (68% contra 52%) | Usa estatística individual: manipulável (Hipótese do relatório) | R03 [62] |

**Compromisso fila × qualidade:** estreitar a faixa de rating aumenta a fila (ArenaNet, R03 [32] (trecho)); tirar restrição encurta a fila (R03 [26]); poucos baldes para ninguém ficar sem oponente (Pardo, R03 [70]).

## 4. População pequena — a conta de viabilidade

1. Jogadores elegíveis online no pico (P) e fora do pico (F), por classe. **Sem medida no projeto** (nunca mais de 3 clientes juntos; sem telemetria).
2. Fração que entra na fila por hora (f) — hipótese declarada.
3. Partidas por hora num balde = `P × f ÷ jogadores por partida ÷ número de baldes`.
4. Exemplo de método (números **hipotéticos**): P = 60, f = 0,5, 3v3 (6 por partida), 2 faixas de nível → `60 × 0,5 ÷ 6 ÷ 2 = 2,5` partidas por hora por faixa no pico; fora do pico, uma fração disso. Campeão por classe com 16 classes divide ainda mais.
5. Com poucos por balde, as mesmas pessoas se enfrentam sempre: o pareamento vira troca de vitórias sem querer, e a madrugada vira lugar de contas próprias se encontrando (R03 §5 #25, relato C).

## 5. Manipulação e contramedidas

| Manipulação | Como funciona | Rota no projeto hoje (ver o exemplo) | Contramedidas conhecidas | Fonte |
|---|---|---|---|---|
| Troca de vitórias | Duas contas ou equipes combinam resultados | Guerra de guildas combinada sem custo e sem limite de repetição | Suspensão, retirada de recompensa, banimento de quem paga em dinheiro; correção pública de erro | R03 [15][16][77] (trecho: [77]) |
| Conta alternativa | Segunda conta alimenta a principal | Sem limite de contas; P-01 deixa duas sessões da mesma conta; vítimas < nível 10 sem penalidade | Sessão única; mínimo de nível/poder para contar; detecção de par repetido | R03 §5 #25; `P/PkRules.cs:30` |
| Abate combinado entre amigos | Matar o mesmo amigo muitas vezes | Idem; hostilidade sem PK | Valor que cai por alvo repetido (24 h no WoW clássico; −25% por morte no WAR) | R03 [17][53][40] (C: [40]; trecho: [53][40]) |
| Entrega de pontos a um campeão | Grupo se inscreve para perder para um escolhido | Não aplicável (não há campeão) | Mínimo de participantes; não encontrada resposta oficial no Lineage II | R03 [36] (trecho) (C) |
| Compartilhar conta | Várias pessoas jogam a conta do topo | — | Ranking que não exige tempo extremo; decaimento suave | R03 [17][18] (trecho: [18]) |
| Abandono | Sair para não perder | — | Abandono conta como derrota total ou perda fixa | R03 [1][10][48] |
| Topo inativo | Garantir posição e parar | — | Decaimento só no topo após dias sem jogar | R03 [48] |
| Recompensa autocobrada | Alvo recolhe a própria recompensa com outro personagem | Não há recompensa por abate | Pagar só parte do prejuízo; não pagar moeda | R02 [9][13] |

**Nenhuma contramedida funciona sem as pré-condições** P-01 (sessão única), P-02 (gravação atômica da recompensa) e P-11 (movimento validado por tempo), mais registro estruturado dos abates (`telemetry-analytics`).

## 6. Campeão por classe

- Existe em três formas no mercado: o mais pontuado de cada classe no mês (Hero do Lineage II, R03 [33][34] (trecho: [34])); estátua para o 1º de cada classe (BDO, R03 [48]); rating separado por especialização (WoW, R03 [1]) ou por profissão (GW2, R03 [23]).
- Risco: classe com poucos jogadores vira título por falta de concorrência ou por entrega de pontos (R03 §1 item 5).
- Pergunta-chave para o projeto (R03 §6 pergunta 9): quantos participantes por classe o título exige para fazer sentido, com 16 classes e população pequena?

## 7. Referências de mercado

> Legenda: `(trecho)` = fonte lida só pelo trecho da busca no relatório de pesquisa; não sustenta sozinha uma recomendação. `(C)` = relato ou fórum.

| Jogo | Época | O que fez | O que deu errado | Reação | Fonte |
|---|---|---|---|---|---|
| WoW | Clássico (1.4–1.12, 2005) | Honra relativa ao servidor, semanal, decaimento de 20%; armas épicas no posto 14 | Exigia dedicação extrema; compartilhamento de conta | Retorno decrescente por alvo em 24 h; nada contra 10+ níveis abaixo | R03 [17][18] (trecho: [18]) |
| WoW | Moderno (2007–2018) | Rating de equipe de arena; equipamento por rating; título Gladiador | Troca de vitórias, compra de equipes | 2008: suspensão de 72 h e retirada do equipamento | R03 [2][15] |
| WoW | Moderno (2017) | Onda de banimentos por troca de vitórias por dinheiro | Inocentes banidos por erro | 30 dias de jogo de compensação | R03 [16] |
| WoW | Moderno (2022) | Solo Shuffle com rating por especialização | ~4 DPS por curandeiro na fila | Ajustes de fila e de abandono | R03 [1][10] |
| GW2 | Moderno (2014–2021) | Glicko-2, ligas, recompensa cosmética | Troca de vitórias, conta compartilhada, torneio manipulado | "Desonrado" até o fim da temporada (2017, criticado como brando); 83 contas banidas (2021) | R03 [23][25][27][28] (trecho: [28]) |
| GW2 | Moderno (2016) | Trava de "pips" no pareamento | Filas longas | Trava removida; grupo máximo de 2 | R03 [26] |
| Lineage II | Clássico e moderno | Olimpíada mensal; Hero por classe, com poder | Entrega de pontos (relato) | Resposta oficial não encontrada | R03 [33][34][36] (C: [36]; trecho: [34][36]) |
| Black Desert | Moderno (2022–) | Solare 3v3 com equipamento igual, horário fixo, estátua do 1º de cada classe | Abandono; topo inativo | Perda fixa por desertar; decaimento após 2 dias | R03 [48] |
| Albion | Moderno (2022) | Rank da Crystal Arena | Rank acima da habilidade | Quem vence pouco perde pontos mais rápido | R03 [45] |
| WAR | Clássico (2008) | Renown com valor que cai 25% por morte do mesmo alvo | Matar o mesmo jogador seguidamente | Retorno decrescente | R03 [53] (trecho) |
| EVE | Moderno | Ranking feito pela comunidade a partir de registro oficial (zKillboard) | — | Só aceita registro da API oficial | R03 [56] |
| MU Online | Moderno | Gens: sair zera pontos; abate repetido não rende (guia de fã) | Abate combinado (Hipótese) | — | R03 [39][40] (C: [40]; trecho: [40]) |

## 8. Padrões e antipadrões (R03 §5)

Padrões: rating separado por classe (#6); campeão por classe com recompensa de status (#7); valor do abate cai por alvo repetido (#10); fila solo separada (#11); colocação + reinício suave + decaimento no topo (#13); abandono = derrota (#14); punir quem compra e quem vende e corrigir em público (#15); ranking da comunidade sobre registro oficial (#23); treino sem risco para novatos (#21).

Antipadrões: campeão com poder e sem trava (#8); ranking por tempo jogado com decaimento forte (#9); fila que depende de papel escasso (#12); punição branda (#16); pareamento que ignora a madrugada (#25).

## 9. Fontes

R03 §1, §2(a)-(b), §4.5, §5, §6, §7 e bibliografia [1][2][10][15][16][17][18][19][20][23][25][26][27][28][32][33][34][36][37][39][40][41][45][48][53][55][56][58][59][60][61][62][63][70][77] (C: [36][40][41]; trecho: [18][20][28][32][34][36][40][41][53][55][60][77]); R02 §1 item 5 e [9][13]. Nenhuma fonte externa nova foi acrescentada.
