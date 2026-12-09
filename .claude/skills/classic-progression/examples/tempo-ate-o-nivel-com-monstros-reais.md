# Exemplo trabalhado — quantos abates até o nível N com os monstros que existem hoje

> Cálculo a partir do código, conferido em 2026-12-09. **Não é proposta de taxa nem de conteúdo.** Mostra o método e o que ele revela. Horas ficam em símbolo: não há medida de tempo por abate.

## 1. Dados de entrada (do código)

- Curva: `CombatFormulas.cs:14-24`; taxa 1× (`CombatFormulas.cs:27`; `Host/Program.cs:54`, sem valor no `appsettings.json`).
- XP por abate: `CombatFormulas.cs:55-70` (média do sorteio = 100%).
- Monstros de mundo abertos: Lorencia, Noria, Devias (`MonsterStats.cs:43-67`). Os dois mais altos: Elite Yeti (36) e Ice Queen (52, um só, renasce em 50 s). Mapas 4–12 fechados (`MapTravelRules.cs:55`).
- Hipótese de caça: o personagem mata o monstro de nível `min(teto, L+5)`, sozinho, sem party, sem evento, sem morrer.

## 2. Abates por nível na faixa alta

| Nível | ExpNeeded | Abates de Elite Yeti (36) | Abates de Ice Queen (52) |
|---|---|---|---|
| 60 | 116.920 | 167 | 70 |
| 100 | 314.920 | 748 | 304 |
| 150 | 697.420 | 2.485 | 1.011 |
| 200 | 1.229.920 | 5.844 | 2.378 |
| 300 | 9.486.920 | 67.619 | 27.515 |
| 399 | 69.195.800 | 655.954 | 266.918 |

## 3. Abates acumulados até o nível N

| Até | Teto de monstro 36 | Teto 52 (só a Ice Queen) |
|---|---|---|
| 50 | 1.821 | 1.453 |
| 100 | 19.235 | 8.610 |
| 150 | 93.567 | 38.857 |
| 200 | 292.264 | 119.710 |
| 220 | 426.761 | 174.439 |
| 300 | ~2,17 milhões | ~883 mil |
| 400 | ~32 milhões | ~13 milhões |

Para converter em tempo: `horas = abates × (t_abate + t_espera) ÷ 3600`, com t_espera ≥ renascimento ÷ monstros livres. Com a Ice Queen única (50 s de renascimento), o teto 52 dá no máximo 72 abates por hora **para o servidor inteiro**.

## 4. O que o método revela (leitura, não decisão)

1. **O teto é inalcançável com o conteúdo de hoje.** Não por causa da curva, mas porque acima de ~52 não há monstro de mundo; a XP por abate cai com `(M+10)/K`.
2. **Missões dependem de drop em monstros que não existem**: as faixas de drop vão de 45 a 108 (`QuestRules.cs:29-35`), e só a Ice Queen (52) cai dentro de alguma. Hoje os itens da missão são vendidos por NPC "pra teste" (`ShopCatalog.cs:213`).
3. **Eventos são a única fonte acima de ~52**: Blood Castle tem monstros de 30 a 210 por faixa (`BloodCastleRules.cs:79`), Devil Square de 40 a 210 (`DevilSquareRules.cs:77`). Para K = 350, um monstro de 210 dá ~22 mil de XP; seriam ~1.440 abates por nível 350. Com horário a cada 2 h (`BloodCastleRules.cs:30`), o evento não substitui um mapa.
4. **A curva concentra 90% do esforço entre 300 e 400** (`references/fundamentos.md`, tabela 2). Qualquer conversa sobre "tempo até o 400" é, na prática, sobre o conteúdo de 300 a 400.

## 5. O que medir

| Medida | Por quê |
|---|---|
| t_abate por faixa, cronometrado em teste ao vivo (`pvp-playtesting`) | Converter abates em horas |
| Personagens por faixa de nível por semana (`telemetry-analytics`) | Ver onde o jogador para |
| Disputa pela Ice Queen (abates por personagem por hora) | Recurso único vira disputa (`competitive-pvp`, spots) |

## 6. Perguntas para o Diretor

1. Qual é o tempo-alvo até o 150, o 220 e o 400 com os 12 mapas abertos? (Sem esse alvo, nenhuma taxa pode ser avaliada.)
2. A abertura dos mapas 4–12 vem antes de qualquer ajuste de XP? (Ajustar XP agora calibraria a progressão com conteúdo que vai mudar.)
