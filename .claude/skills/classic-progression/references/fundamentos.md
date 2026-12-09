# Progressão clássica — fundamentos

Leia ao montar uma análise de progressão. Os números do projeto saem de `Persistence/CombatFormulas.cs:14-70` (conferido em 2026-12-09) e foram calculados nesta skill. As referências de mercado vêm das pesquisas `Documentation/Research/Competitivo/03` e `04`, com o número da bibliografia.

## 1. Conceitos com definição operacional

| Conceito | Definição operacional | Como medir |
|---|---|---|
| Curva de XP | XP total para chegar ao nível L: `TotalExperience(L)` | Fórmula do código; nunca a do GDD (H-4) |
| ExpNeeded(L) | XP para passar de L a L+1 | `Total(L+1) − Total(L)` |
| XP por abate | `BaseMonsterExperience(M, K)` antes do sorteio de 80–120% (média 100%) | `CombatFormulas.cs:55-70` |
| Abates até N | Σ ExpNeeded(L) ÷ XP por abate na melhor fonte de cada nível | Planilha ou script; `templates/calculo-tempo-ate-nivel.md` |
| Tempo até N | Abates até N × (t por abate + deslocamento + espera de renascimento ÷ monstros disponíveis) | **Símbolo** até haver teste cronometrado ou telemetria |
| Faixa sem conteúdo | Níveis em que nenhum monstro de mundo dá XP útil (M muito abaixo de K) | Comparar a faixa com o monstro mais alto aberto (hoje 52) |
| Camada de progressão | Sistema que acumula poder com tela, moeda ou regra própria | Contagem antes/depois |
| Catch-up | Mecanismo que acelera quem está atrás sem passar quem está à frente | Distância (níveis ou dias) entre mediana e topo, antes e depois |
| Distância de poder por nível | Pontos de atributo entre dois níveis: 5 × ΔL (7 para MG/DL), + Herói depois do 220 | `ClassBaseStats.cs`; `QuestRules.cs:79` |

## 2. A curva em números (taxa 1×)

| Até o nível | XP total | % do total até 400 |
|---|---|---|
| 50 | 1.392.580 | 0,04% |
| 100 | 10.585.080 | 0,28% |
| 150 | 35.077.580 | 0,92% |
| 220 | 109.351.080 | 2,86% |
| 256 | 171.666.000 | 4,49% |
| 300 | 377.963.080 | 9,89% |
| 350 | 1.346.155.580 | 35,22% |
| 400 | 3.822.148.080 | 100% |

ExpNeeded de alguns níveis: 10 → 4.420; 100 → 314.920; 220 → 1.484.920; 255 → 1.988.920; 256 → 2.014.400; 300 → 9.486.920; 350 → 32.219.420; 399 → 69.195.800. O salto a partir do 256 é o termo extra do original.

XP média por abate (× 1,25, taxa 1×, antes do sorteio), monstro M / personagem K: 2/1 → 22,5; 19/20 → 348; 36/40 → 915; 52/60 → 1.668; 52/100 → 1.034; 52/200 → 517; 52/300 → 345; 52/399 → 259. A queda vem do fator `(M+10)/K`.

## 3. Padrões e antipadrões

- **Padrão — teto fixo dá topo estável**: sem Reset, quem chega ao 400 não "recomeça"; o PvP do topo fica entre personagens comparáveis em nível. O custo é a distância para quem chega depois.
- **Padrão — catch-up que ajuda o atrasado sem passar o veterano** (04, 2e e padrões; WoW Dragonflight: desconto de aprimoramento até o nível do personagem principal [25] (trecho), fim do teto semanal de moeda de PvP [26] (trecho)): acelera o atrasado dentro do jogo, sem venda.
- **Antipadrão — camada sobre camada** (diretriz: "evitar excesso de sistemas de progressão"; 03 antipadrão 18 sobre creep): cada camada nova eleva o teto de poder e afasta o novato.
- **Antipadrão — acelerador pago** (04, 3b, nível 3 da escala de pay-to-win): ver `game-monetization`.
- **Antipadrão — obrigação diária de XP**: bônus que só vale se o jogador entrar todo dia; ver `player-retention`.

## 4. Referências de mercado

> Legenda: `(trecho)` = fonte lida só pelo trecho da busca no relatório de pesquisa; não sustenta sozinha uma recomendação. `(C)` = relato ou fórum.

| Jogo | Época | O que fez | O que deu errado | Reação | Fonte |
|---|---|---|---|---|---|
| MU Online (servidores privados) | Clássico, prática comum | Reset e Master Level para prolongar o topo | Distância de poder enorme entre veterano e novato (grau C) | O projeto escolheu não ter (#8, #14) | 04 (convenções); `DECISIONS.md` #14 |
| WoW (Shadowlands 9.2.5, Dragonflight 10.1) | Moderno (2022–2023) | Desconto de aprimoramento para alcançar o personagem principal; fim do teto semanal de moeda | — | A Blizzard declara que o desconto não leva acima do principal | 04 [25][26] (trecho) |

## 5. Fontes

Código: `CombatFormulas.cs`, `LevelProgression.cs`, `ClassBaseStats.cs`, `QuestRules.cs`, `FruitRules.cs`, `PartyRegistry.cs`, `MonsterStats.cs`, `MapTravelRules.cs`, `BloodCastleRules.cs`, `DevilSquareRules.cs`. Decisões #5, #7, #8, #14, #16, #59, #74, #81, #87, #108, #110, #112. Pesquisas 03 e 04 (números citados). Nenhuma fonte externa nova.
