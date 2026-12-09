# Exemplo trabalhado — fichas de "abate em PvP" e "tentativa de aprimoramento"

> Feito com esta skill sobre o código de 2026-12-09, só lendo. **É proposta de registro, não implementação nem decisão**; a forma de gravar e a ferramenta ficam com o `software-architect`. Nenhum valor de jogo é proposto. `H/` = `Server/src/MuClassicEvolution.Server.Host/`; `P/` = `Server/src/MuClassicEvolution.Server.Persistence/`.

## Ficha 1 — `pvp.abate`

| Campo | Preenchido |
|---|---|
| Tipo | Evento estruturado (de valor: guardar todos) |
| Perguntas | (a) Mortes PvP por dia, justificadas × injustificadas, por diferença de nível (`competitive-pvp` §Qualidade; pesquisa 02 §5). (b) Mortes por tipo de conflito: guerra, hostilidade, cerco, comum (`guild-territorial-warfare` §Qualidade). (c) Abates repetidos do mesmo alvo, indício de troca combinada (`ranking-matchmaking` §Qualidade; pesquisa 05 pergunta 32). (d) Retenção de quem morreu para jogador nas primeiras horas (`player-retention` §Qualidade). (e) % de abates por habilidade (`combat-design` §Qualidade) |
| Decisão que informa | Se a escada de PK e a proteção de iniciante seguram o abuso; se há conluio antes de qualquer ranking; que habilidade fecha lutas |
| Quando dispara | Quando a vítima morre por golpe de jogador, **depois** de `await db.SaveChangesAsync` que grava penalidade e PK |
| Onde nasce | `H/WorldPvpService.cs:168-170`, no lugar do `LogInformation` atual (que só tem nomes e "conta PK") |
| Quem lê | `competitive-pvp`, `pvp-balancing`, `ranking-matchmaking`, `player-retention`; semanal |

Campos e de onde vêm (todos já estão na mão no ponto do código, salvo onde dito):

| Campo | Origem | Observação |
|---|---|---|
| quando (UTC) | relógio | — |
| matador: id, classe, nível, guilda | `attacker` (parâmetro de `HitAsync`, `:82`) | usar id, não nome |
| vítima: id, classe, nível, guilda | `target` (`:82`) | — |
| mapa e posição da morte | `deathMap`, `dx`, `dy` (`:147`) | permite mapa de calor (pesquisa 05 [63] (trecho)) |
| habilidade final | `skillName` (`:82`; vazio = ataque normal) | **falta o id da habilidade**: chega só o nome; pedir ao chamador |
| dano do golpe final, parte no SD e no HP | `damage`, `toSd`, `toHp` (`:124-126`) | — |
| tipo de conflito | `inCastle` (`:152`), `inSiege` (`:93`), `atWar` (`:154`), `hostile` (`:159`) | um campo com valor fechado |
| contou para PK; PK antes e depois | `counts` (`:160`); `attacker.PkLevel` antes de `:164` e depois | o "antes" precisa ser guardado antes da linha 164 |
| legítima defesa | `selfDefense.Has(...)` (`:160`) | — |
| penalidade: XP, Zen, item caído | `DeathPenalty.Apply` (`:155`, `:181-196`) | hoje volta só como texto; os números e o item precisam voltar como dado |
| latência dos dois | não existe no servidor | pesquisa 05 pergunta 28; depende de medir RTT (`multiplayer-netcode-performance`) |

Volume: um por morte em PvP; símbolo **K** abates por jogador ativo por hora (não medido). Não é alta frequência: guardar todos. Custo: valores já carregados; nenhuma consulta extra, salvo o id da habilidade. Dado pessoal: ids de conta e personagem (pseudônimos internos); nada de IP. Prazo: pergunta ao Diretor e ao especialista.

Plano de leitura:

| Pergunta | Corte | n mínimo | O que não se conclui |
|---|---|---|---|
| Mortes injustificadas por diferença de nível | faixas de 50 níveis; `counts` = sim | ~100 por faixa para ±10 pontos | Que a escada "funciona": precisa da retenção da vítima junto |
| Abates repetidos do mesmo par | par (matador, vítima) por dia | contagem, não proporção | Conluio sem olhar guilda e troca de itens |
| % de abates por habilidade | classe do matador | 400 abates por classe para ±5 pontos | Força da habilidade (a que fecha não é a que causou o dano: ver `combate.golpe`) |

TTK não sai desta ficha: exige os golpes desde o primeiro (evento `combate.golpe`, `H/WorldPvpService.cs:104-127`), com o custo de ser alta frequência.

## Ficha 2 — `item.aprimoramento`

| Campo | Preenchido |
|---|---|
| Tipo | Evento estruturado (de valor: guardar todos) |
| Perguntas | (a) Tentativas e resultados por degrau; itens destruídos por dia; itens +N existentes (`itemization-design` §Qualidade). (b) Zen destruído pela máquina do Caos e taxa paga ao cofre (`mmorpg-economy` §Qualidade; `castle-siege` §Qualidade). (c) Itens destruídos antes e depois de uma oferta paga, se um dia houver (`game-monetization` §Riscos e §Qualidade — monetização não aprovada) |
| Decisão que informa | Se a curva de aprimoramento e a perda na falha produzem a raridade esperada; quanto a máquina retira de Zen e de itens |
| Quando dispara | Depois de gravar o resultado da joia ou da máquina |
| Onde nasce | Joias: `H/ItemService.cs:141-146`. Máquina do Caos: `H/ItemService.cs:165-171` |
| Quem lê | `itemization-design`, `mmorpg-economy`; semanal |

Campos:

| Campo | Origem | Observação |
|---|---|---|
| personagem, item (id e modelo) | `characterId`, `targetId` (`H/ItemService.cs:133`) | — |
| meio | joia (Bênção, Alma, Vida) ou máquina | — |
| nível antes | `target.UpgradeLevel` **antes** de `P/InventoryRules.cs:308` | a regra muda o nível no próprio objeto; guardar antes |
| chance aplicada e Sorte | `JewelRules.SuccessChance` (`P/JewelRules.cs:38-44`); `plan.ChancePercent` da máquina (`P/InventoryRules.cs:385`) | — |
| resultado | joias: `JewelOutcome` de `ApplyJewel` — **hoje descartado** (`_` em `H/ItemService.cs:141`); máquina: `result.Succeeded` (`P/InventoryRules.cs:331`) | sem mudar regra, só deixar de descartar |
| nível depois; item destruído | `level` (`P/InventoryRules.cs:307-308`); `result.Removed` (`:378-382`) | na máquina, a falha destrói o item de +10 a +15 |
| Zen gasto e taxa ao cofre | `plan.Zen`, `result.TaxPaid` (`P/InventoryRules.cs:362-375`; `H/ItemService.cs:166`) | — |

Atenção ao "sucesso": em `ItemService` o `Success` quer dizer "pedido válido", não "subiu" (`H/ItemService.cs:142,167`). O evento precisa do resultado real.

Volume: símbolo **U** tentativas por jogador por dia; evento de valor, guardar todos.

Plano de leitura — conferir a chance do código contra o observado (não é ajuste, é verificação de que o código faz o que a #70, #71 e #90 dizem):

| Degrau | Chance no código | n para ±5 pontos (95%) | Leitura |
|---|---|---|---|
| Alma, +6 a +9, sem Sorte | 50% (`P/JewelRules.cs:41`) | ~385 | Fora do intervalo: investigar o sorteio, não "ajustar" |
| Alma com Sorte | 75% (`:41`, #90) | ~290 | idem |
| Máquina +10 → +11 | 55% (`P/ChaosMixRules.cs:53`; índice = nível atual − 9, `:163` e `P/JewelRules.cs:33`) | ~380 | idem |
| Máquina +14 → +15 | 35% (`P/ChaosMixRules.cs:53,163`) | ~350 | Poucos tentarão: n vai demorar; dizer "inconclusivo" até lá |

## O que as duas fichas não resolvem

- Duplicação e origem de item: é o livro-razão de `database-persistence` (pesquisa 05 pergunta 25); `item.fluxo` é outra ficha.
- Dado pessoal: as fichas não pedem IP. O log já grava o IP em 12 pontos e o liga ao nome de usuário e ao personagem (`Server/src/MuClassicEvolution.Server.Network/GameTcpListener.cs:94,108,124,137,154,691,714,783,830,851,876`; `:164` só em `Debug`), inclusive um registro por ataque e por habilidade em monstro (`:691,714`); prazo e finalidade: levar a especialista.
- Onde guardar e como consultar: `software-architect`.
