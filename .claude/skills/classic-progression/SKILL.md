---
name: classic-progression
description: Analisar a progressão do MU Classic Evolution (nível 1 a 400, curva de XP real do código, pontos por nível, missões e evoluções, party, mapas por faixa, tempo até o teto, catch-up) e avaliar propostas que mexam nela sem quebrar a simplicidade. Use ao calcular tempo até um nível, ao revisar XP de monstro ou evento, ou ao receber ideia de nova camada de progressão.
user-invocable: false
---

# Progressão clássica — nível, XP, pontos e evoluções

## Identificação

| Campo | Valor |
|---|---|
| Nome | `classic-progression` |
| O que é | Como ler a progressão real (código, não GDD), medir tempo até o nível N e julgar se uma proposta mantém a progressão "simples e intuitiva" |
| Agentes responsáveis | `mu-game-designer` (regra e original), `backend-multiplayer-engineer` (código), `qa-security-engineer` (teste) |
| Última revisão | 2026-12-09 |
| Versão | 1.2 |

## Finalidade

"Progressão simples e intuitiva" e "evolução clássica de personagens" estão na diretriz do Diretor de 2026-12-09 (oficialização pendente); "evitar excesso de sistemas de progressão" também. A progressão é o meio que leva o jogador ao PvP. O risco é duplo: mexer na curva sem medir (o GDD descreve uma curva que o código não usa) e empilhar camadas de progressão. A skill ensina a calcular a partir do código e a levar opções ao Diretor. **Não propõe taxas.**

## Use quando / Não use quando

Use quando:
- alguém perguntar quanto tempo leva até o nível N, ou se a progressão está lenta ou rápida;
- for mexer em XP de monstro, de evento, de party, em pontos por nível, missão ou evolução;
- chegar ideia de catch-up, bônus de XP, nova camada (renascimento, talentos, maestria, passe).

Não use quando (vá para):
- filtro e ficha da ideia → `mmorpg-game-design`; levar ao Diretor → `decisao-estrategica`;
- como é a missão ou a fórmula no original → `pesquisar-mecanica-mu` (não refazer a pesquisa do designer);
- poder vindo do item (aprimoramento, asas, Excelente) → `itemization-design`;
- recompensa de evento como conteúdo competitivo → `world-bosses-events`;
- retenção do novato e obrigação diária → `player-retention`; proteção contra PK → `competitive-pvp`;
- Zen que a progressão gera → `mmorpg-economy`.

## Estado no projeto

Aprovado: **#5** (1 a 400), **#7/#8** (evoluções clássicas, **sem Master Level**), **#14** revertida e **#16** sem efeito (**sem Reset**; "o nível 400 é o teto definitivo e final"), **#59** (pontos ao subir de nível), **#74/#108** (party), **#81** (MG e DL liberados por nível na conta), **#87** (missões e Combo), **#110** (frutas), **#112** (curva e XP de monstro do original, taxa 1×).

Implementado (conferido em 2026-12-09; `Persistence/` = `Server/src/MuClassicEvolution.Server.Persistence/`, `Host/` = `Server/src/MuClassicEvolution.Server.Host/`):

| Peça | Onde |
|---|---|
| Teto 400; sobe vários níveis por vez; XP guardada dentro do nível | `Persistence/LevelProgression.cs:10-32` |
| XP total até L: `10(L+8)(L−1)²`, + `1000(L−247)(L−256)²` a partir do 256; `ExpNeeded(L)` = diferença | `Persistence/CombatFormulas.cs:14-24` |
| Taxa do servidor `Game:ExperienceRate`, padrão 1,0 (não configurada no `appsettings.json`) | `CombatFormulas.cs:27`; `Host/Program.cs:54` |
| XP do monstro: `(M+25)·M/3`; se quem mata está >10 acima, × `(M+10)/K`; M ≥ 65 soma `(M−64)·⌊M/4⌋`; × 1,25 × taxa; sorteio 80–120% | `CombatFormulas.cs:55-70` |
| Pontos por nível: 5; MG e DL 7 | `Persistence/ClassBaseStats.cs:12-27`; crédito em `LevelProgression.cs:30` |
| Missões só de DK, DW e Elfa: nível 150 (+10, +10 e 2ª classe), 220 (Status de Herói: +1 ponto por nível depois do 220), Combo só do DK | `Persistence/QuestRules.cs:29-46,79` |
| MG libera com personagem 220 na conta; DL com 250 | `Persistence/ClassUnlockRules.cs:11-16` |
| Frutas: teto 127 pontos no 400 (MG/DL 115), curva linear própria | `Persistence/FruitRules.cs:29-33` |
| Party: até 5; XP × 1,05 por membro a mais (composto) + 10% com 3 classes diferentes; dividida pelo nível | `Host/PartyRegistry.cs:10-14,126-139` |
| Monstros do mundo: Lorencia (2–19), Noria (3–18), Devias (20–52; Ice Queen 52, renasce em 50 s); padrão 10 s | `Persistence/MonsterStats.cs:43-67`; `MonsterCatalog.cs:43-54,103-150` |
| Mapas 4 a 12 **fechados** (portão existe, não deixa passar) | `Persistence/MapTravelRules.cs:55` |
| Eventos com XP: Blood Castle (7 faixas, 15–400), Devil Square (6), Chaos Castle | `BloodCastleRules.cs:37-48,79`; `DevilSquareRules.cs:27-43,77`; `ChaosCastleRules.cs:41` |
| Morte tira 2% da XP do nível (PK até 10%), nunca desce de nível, nada abaixo do 10 | `Persistence/PkRules.cs:74-82` |
| Testes: `LevelProgressionTests`, `MonsterTableTests112`, `QuestTests`, `PartyTests` | `Server/tests/MuClassicEvolution.Server.Gameplay.Tests/` |

Divergências conhecidas (a correção espera o Diretor; **vale o código**):
- **H-4**: `GDD.md:61` diz `ExpNeeded = 500L² + 1000L`; o código usa a curva do original (#112).
- Achado nesta skill, fora da seção H: `GDD.md:65` diz evoluções em 120 e 250 "para a maioria"; o código tem missões em 150 e 220, só para DK, DW e Elfa. `GDD.md:99` fala em 12 mapas de 1 a 400; só 3 abertos.
- `WORLD_CONTENT.md` ainda traz `MonsterXPReward = ExpNeeded × 0,025` (seção 2); a #112 substituiu.

Não existe: evolução das outras 13 classes (#13 aprova, código não tem), 3ª classe, asas como requisito de missão, mapas acima do nível ~52, catch-up, bônus de XP por evento ou horário, Reset, Master Level.

Espera decisão do Diretor: qualquer taxa de XP diferente de 1×, qualquer camada nova, catch-up, e como cobrir a falta de conteúdo acima de ~52 (hoje só eventos). Tudo é **categoria A**.

## Fundamentos

- **A curva é quase toda no fim**: dos 3,82 bilhões de XP até o 400, cerca de 90% estão entre 300 e 400 (cálculo em `examples/`). O termo do 256 em diante domina.
- **XP por abate cai para quem está muito acima** do monstro: o fator `(M+10)/K` pune caçar monstro fraco.
- **Tempo até o nível N** = Σ ExpNeeded(L) ÷ (XP por abate × abates por hora). Abates por hora dependem de dano, densidade e renascimento: **símbolo** até haver medida.
- **Camada de progressão**: cada sistema que acumula poder com tela, moeda ou regra própria. Hoje: nível, pontos, missão, frutas, aprimoramento, opções do item, asas.
- Definições e mercado: `references/fundamentos.md`.

## Procedimento

1. **Ler o estado real** (tabela acima). Produzir: o que a tarefa toca, com arquivo:linha.
2. **Montar a curva**: ExpNeeded por faixa com `CombatFormulas.TotalExperience`. Produzir: tabela por faixa e % do total.
3. **Levantar as fontes de XP** de cada faixa: monstros abertos, eventos, party. Produzir: melhor fonte por faixa, com XP por abate.
4. **Calcular abates até o nível N** com `templates/calculo-tempo-ate-nivel.md`; converter em horas só com símbolo (t por abate, r renascimento).
5. **Contar camadas** antes e depois da proposta e listar o que o jogador precisa entender.
6. **Comparar com o mercado** (pesquisas 03 e 04, catch-up e servidores novos) citando o nº.
7. **Filtro** das dez perguntas (`mmorpg-game-design`), sobretudo a 4.
8. **Fechar** com medidas e perguntas; taxa e camada nova vão por `decisao-estrategica`.

## Como analisar

- **Lento ou rápido?** Só com medida: abates por hora reais por faixa. Sem telemetria, use teste ao vivo cronometrado (`pvp-playtesting`) e diga a amostra.
- **Buraco de conteúdo**: acima do ~52 não há monstro de mundo; a única XP é de evento com horário (#100–#102). Pergunte o que o jogador faz entre eventos.
- **Diferença de nível vira poder no PvP**: 5 pontos por nível + Herói; 100 níveis = 500 pontos. Ver `pvp-balancing`.
- **Simplicidade**: a proposta cria tela, moeda, barra ou escolha irreversível? Conta como camada.
- **Catch-up**: ajuda o atrasado sem passar o veterano (pesquisa 04 [25] (trecho))? Em jogo sem Reset, o topo é fixo: catch-up encurta a distância até ele.
- **Party**: o bônus favorece grupo (interação) mas a divisão por nível pode desestimular levar novato. Medir XP por membro por hora.

## Boas práticas e erros comuns

| Erro | Por que acontece | O que fazer |
|---|---|---|
| Usar a curva do GDD | `GDD.md:61` ainda está lá | `CombatFormulas.cs:14-24`; registrar H-4 |
| Dizer "evolução em 120/250" | GDD | Missões em 150/220, só 3 classes (`QuestRules.cs`) |
| Calcular tempo com monstros de mapas que não abrem | `WORLD_CONTENT.md` lista 12 | Mapas 4–12 fechados (`MapTravelRules.cs:55`) |
| Propor Reset, Master Level, 3ª camada "leve" | Comum em servidores de MU | Pilares fixos; camada nova é A |
| Dar taxa de XP nova | Pedido comum | Símbolo e opções; taxa é do Diretor |
| Dizer "+20% de XP com 5 na party" | Texto da #74 | O código compõe: 1,05⁴ ≈ 1,2155, + 0,10 com 3 classes |

## Riscos

| Risco | Sinal que antecipa |
|---|---|
| Jogador parado sem conteúdo acima de ~52 | Concentração de personagens numa faixa; filas nos eventos |
| Distância de poder por nível decide o PvP | Mortes PvP por diferença de nível (`competitive-pvp`) |
| Camadas demais | Ficha do personagem com mais de uma moeda ou barra de progresso nova |
| Taxa de XP mexida e não desfeita | Pedidos de "evento de XP" recorrentes |
| Comercial: a promessa "sem Reset, clássico" perde valor se surgirem atalhos | Proposta de acelerador pago → `game-monetization` (nível 3 da escala, pesquisa 04 §3b) |

## Qualidade, aceitação e métricas

Pronta quando: usa a curva do código; separa aprovado, implementado, divergente e não existente; mostra abates até N por faixa com a fonte de XP real; deixa horas como símbolo; conta camadas; termina em perguntas. Métricas a pedir (`telemetry-analytics`): personagens por faixa de nível por semana; XP por hora mediana por faixa; tempo do 1 ao 150, 220, 300 e 400; participação nos eventos por faixa; retenção por faixa (`player-retention`).

## Arquivos de apoio

- `references/fundamentos.md` — leia ao montar a análise: conceitos com medida, tabela da curva, mercado de catch-up e servidores novos.
- `examples/tempo-ate-o-nivel-com-monstros-reais.md` — leia antes do primeiro cálculo: abates até cada faixa com os monstros que existem.
- `templates/calculo-tempo-ate-nivel.md` — use para entregar um cálculo de tempo até o nível N.
- `checklists/validacao.md` — confira antes de entregar.

## Fontes

- `CombatFormulas.cs`, `LevelProgression.cs`, `ClassBaseStats.cs`, `QuestRules.cs`, `FruitRules.cs`, `PartyRegistry.cs`, `MonsterStats.cs`, `MapTravelRules.cs` (conferidos).
- `DECISIONS.md` #5, #7, #8, #14, #16, #59, #74, #81, #87, #108, #110, #112.
- Auditoria de 2026-12-09 (E, H-4). Pesquisas 03 (padrão 22, catch-up) e 04 (2e, [25][26] (trecho)).

## Histórico

| Data | Mudança | Motivo |
|---|---|---|
| 2026-12-09 | Versão 1.0 | Biblioteca de skills competitivas (missão do Diretor de 2026-12-09) |
| 2026-12-09 | Versão 1.1: (trecho)/(C) nas citações de pesquisa e legenda em `references/fundamentos.md`; item do filtro das dez perguntas na checklist; modelo como anexo | Revisão do `project-critic` de 2026-12-09 (`Documentation/Reports/2026-12-09_biblioteca_skills/CRITICA_BIBLIOTECA.md`) |
| 2026-12-09 | Versão 1.2: Citações `arquivo:linha` recalculadas a partir do último commit, cobrindo o código das #193 a #196 sem commit (duas armas, habilidades no clique, lojas); as que caíram em linha mudada foram conferidas à mão; nenhum texto mudou | Decisões #193 a #197 (aplicadas, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
