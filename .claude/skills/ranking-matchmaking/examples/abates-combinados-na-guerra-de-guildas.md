# Exemplo trabalhado — o que um "ranking de abates" herdaria do PvP de hoje

> **Análise de método sobre uma proposta hipotética.** Ninguém propôs oficialmente um ranking de abates; o caso foi escolhido porque é a ideia mais comum e porque o código de hoje permite medi-la. Tudo o que é do código tem arquivo:linha conferido em 2026-12-09. O exemplo não recomenda criar nem descartar o ranking.
>
> `P/` = `Server/src/MuClassicEvolution.Server.Persistence/`; `H/` = `Server/src/MuClassicEvolution.Server.Host/`.

## 1. A proposta hipotética

"Contar cada jogador derrubado em PvP e mostrar os 100 que mais derrubaram, com um título para o 1º." O ponto natural para contar é o ramo de morte de `WorldPvpService.HitAsync` (`H/WorldPvpService.cs:136-169`), onde hoje só há um `LogInformation` (`:170`).

## 2. O que acontece hoje quando alguém derruba alguém

| Situação | Penalidade da vítima | PK de quem matou | Limite de repetição | Onde |
|---|---|---|---|---|
| Guerra de guildas (60 min) | **Nenhuma** | **Não** | Nenhum: cada abate soma no placar da guerra, inclusive do mesmo alvo | `H/WorldPvpService.cs:152-155`; `H/GuildWarService.cs:14,145-155` |
| Cerco, lados inimigos | Nenhuma | Não | Nenhum | `H/WorldPvpService.cs:91,152-153` |
| Chaos Castle | Nenhuma | Não | 1 ponto por jogador, 2 por monstro | `H/WorldPvpService.cs:150-153`; `P/ChaosCastleRules.cs:20` |
| Hostilidade entre alianças (#111) | Sim (2% XP e Zen) | Não | Nenhum | `H/WorldPvpService.cs:157-158`; `P/PkRules.cs:74,78-82` |
| Mundo aberto, vítima comum | Sim | **Sim** (sobe um degrau, 3 h de jogo) | — | `P/PkRules.cs:54,57-58` |
| Mundo aberto, vítima PK | Sim (6% ou 10% e chance de perder item) | Não | — | `P/PkRules.cs:54,74,85` |
| Vítima abaixo do nível 10 | **Nenhuma**, em qualquer caso | depende da linha acima | — | `P/PkRules.cs:30,78-82` |

Depois de cair, a vítima renasce na cidade com SD cheio (`H/WorldPvpService.cs:143-148`) e precisa sair da área segura para apanhar de novo (`P/PkRules.cs:27,34-41`).

## 3. Rotas de manipulação que o ranking herdaria

1. **Guerra combinada.** Duas guildas amigas declaram guerra (pedido vale 2 min; uma guerra por guilda de cada vez; 24 h de espera entre o mesmo par: `H/GuildWarService.cs:15-16,108-117`). Por 60 minutos, um lado se deixa matar sem custo nenhum. A guilda pode alternar com outras guildas amigas sem esperar as 24 h.
2. **Vítima descartável.** Personagens abaixo do nível 10 não perdem nada ao morrer; em guerra, quem mata também não perde nada.
3. **Conta alternativa.** Não há limite de contas; e, com **P-01**, a mesma conta pode ter duas sessões, o que dificulta até dizer "uma pessoa, um personagem" (`Documentation/PROJECT_STATUS.md:235`).
4. **Velocidade.** Com **P-11**, o movimento é validado só por distância por pedido (`H/WorldService.cs:15,71`), sem tempo: quem altera o cliente volta da cidade mais rápido e mata mais por hora.
5. **Recompensa duplicada.** Se o título ou prêmio for gravado com **P-02** aberto, duas gravações concorrentes podem repetir ou perder o registro.

## 4. Quanto rende (conta com símbolos)

Abates por hora de uma dupla combinada ≈ `3.600 / (t_volta + TTK)`, onde:
- `TTK` = tempo para derrubar uma vítima parada, que renasce com SD cheio; o exemplo da skill `pvp-balancing` dá **≈ 2,9 s** para dois DK nível 200 de ficha hipotética (≈ 2,0 s com o Golpe Mortal);
- `t_volta` = tempo para a vítima renascer e sair da área segura até o matador — **não medido** (depende do mapa, do ponto de renascimento e da velocidade de corrida; medir em playtest com `pvp-playtesting`).

Se `t_volta` for de 20 s, por exemplo, a dupla faria perto de 160 abates por hora; com P-11 explorado, mais. O número exato é medida, não premissa: o que o exemplo mostra é que **o gargalo é o caminho de volta, não o combate**, e que um placar honesto de uma guerra real de 60 minutos dificilmente chega perto disso.

## 5. Contramedidas do mercado (para as opções, não decididas)

| Contramedida | Quem usou | O que pediria aqui | Fonte |
|---|---|---|---|
| Valor do abate cai a cada morte do mesmo alvo numa janela | WoW clássico (24 h), WAR (−25% por morte), MU Gens (abate repetido não rende, guia de fã) | Registro por par matador-vítima com relógio | R03 §5 #10, [17][53][40] (C: [40]; trecho: [53][40]) |
| Sem pontos contra quem é muito mais fraco | WoW clássico (10+ níveis abaixo) | Comparar nível ou poder no abate | R03 [17] |
| Contar só em formato fechado com os dois lados em risco | Arenas ranqueadas em geral | Formato novo (arena) — decisão A | R03 §2(a) |
| Punir quem compra e quem vende | WoW 2008 e 2017; GW2 2017 e 2021 | Prova, revisão, correção pública (`live-operations`) | R03 [15][16][27][28] (trecho: [28]) |
| Recompensa de status, não de poder | GW2 (cosmético), BDO (estátua) | Título ou marca sem atributo | R03 §2(b), [25][48] |
| Recompensa paga em moeda é autocobrada | EVE antes de 2012; UO | Não pagar Zen por abate | R02 §1 item 5, [9][13] |

## 6. O que vai para o dossiê

- Pré-condições bloqueantes: P-01, P-02, P-11; telemetria por par de abate (`telemetry-analytics`).
- Opções a comparar: não fazer; contar só abates de guerra com valor decrescente por alvo; contar só em formato fechado (exige arena); só status.
- Perguntas ao Diretor: o ranking deve medir habilidade, dedicação ou poder? Abate em guerra combinada é aceitável como "jogo" ou é abuso?
- Interfaces: `guild-territorial-warfare` (guerra e pontuação #19), `competitive-pvp` (PK e iniciante), `server-authority-anticheat` (P-11).
