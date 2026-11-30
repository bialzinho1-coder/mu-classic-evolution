# Sistemas de Personagem (Aprovado)

> ✅ Aprovado (decisão #23 em [`DECISIONS.md`](DECISIONS.md)), substituindo [`CHARACTER_SYSTEMS_DRAFT.md`](CHARACTER_SYSTEMS_DRAFT.md) (histórico). Não são números historicamente verificados do MU original — são balanceamento próprio do projeto, para o nosso cap de nível 400 e as 16 classes aprovadas (Lemuria adicionada na decisão #35).

## 1. Curva de Experiência (1–400)

```
ExpNeeded(L) = 500 × L² + 1000 × L
```

| Nível | XP para o próximo nível |
|---|---|
| 1 | 1.500 |
| 50 | 1.300.000 |
| 100 | 5.100.000 |
| 150 | 11.400.000 |
| 200 | 20.200.000 |
| 250 | 31.500.000 |
| 300 | 45.300.000 |
| 350 | 61.600.000 |
| 400 (máximo) | 80.400.000 |

Sem sistema de Reset (decisão #14, revertida) — nível 400 é o teto definitivo.

## 2. Atributo "Comando"

Só o **Dark Lord** tem o 5º atributo **Comando**; as outras 14 classes usam apenas STR/AGI/VIT/ENE.

## 3. Atributos Base (nível 1) e Pontos por Nível

| Classe | STR | AGI | VIT | ENE | Comando | Pontos/Nível |
|---|---|---|---|---|---|---|
| Dark Knight | 28 | 20 | 25 | 10 | — | 5 |
| Dark Wizard | 18 | 18 | 15 | 30 | — | 5 |
| Fairy Elf | 22 | 25 | 20 | 15 | — | 5 |
| Magic Gladiator | 26 | 18 | 20 | 22 | — | 7 |
| Dark Lord | 24 | 18 | 20 | 10 | 15 | 7 |
| Summoner | 16 | 18 | 16 | 32 | — | 5 |
| Rage Fighter | 30 | 22 | 22 | 8 | — | 5 |
| Grow Lancer | 24 | 26 | 20 | 12 | — | 5 |
| Rune Mage | 16 | 20 | 16 | 30 | — | 5 |
| Slayer | 22 | 30 | 18 | 12 | — | 5 |
| Gun Crusher | 20 | 28 | 18 | 16 | — | 5 |
| White Wizard | 16 | 18 | 18 | 30 | — | 5 |
| Illusion Knight | 20 | 24 | 18 | 20 | — | 5 |
| Alchemist | 16 | 18 | 22 | 26 | — | 5 |
| Crusader | 28 | 16 | 28 | 10 | — | 5 |
| Lemuria | 16 | 22 | 14 | 30 | — | 5 |

Pontos/nível de Magic Gladiator e Dark Lord (7) são fato confirmado do jogo oficial (`Research/TECHNICAL_RESEARCH.md`); os demais valores são design próprio.

**Distribuição (implementada na decisão #59):** cada nível ganho credita os pontos da classe como "pontos livres", e o jogador escolhe onde colocá-los (STR, AGI, VIT, ENE — e Comando, só no Dark Lord). Não há redistribuição (reset de atributos) por enquanto.

## 4. Fórmulas de HP e MP

```
HP(nível, VIT) = 100 + VIT × 3 + nível × 2
MP(nível, ENE) = 50  + ENE × 3 + nível × 1
```

## 5. Requisitos de Nível de Evolução

| Classe | Base → 1ª Evolução | 1ª → 2ª Evolução |
|---|---|---|
| Dark Knight | nível 120 (quest) | nível 250 (quest) |
| Dark Wizard | nível 120 (quest) | nível 250 (quest) |
| Fairy Elf | nível 120 (quest) | nível 250 (quest) |
| Magic Gladiator | nível 170 (quest) | — (só 1 evolução oficial) |
| Dark Lord | nível 120 (quest) | nível 250 (quest) |
| Summoner | nível 120 (quest) | nível 250 (quest) |
| Rage Fighter | nível 120 (quest) | nível 250 (quest) |
| Grow Lancer | nível 170 (quest) | — (2ª evolução não confirmada) |
| Rune Mage | nível 120 (quest) | nível 250 (quest) |
| Slayer | nível 120 (quest) | nível 250 (quest) |
| Gun Crusher | nível 120 (quest) | nível 250 (quest) |
| White Wizard | nível 120 (quest) | nível 250 (quest) |
| Illusion Knight | nível 120 (quest) | nível 250 (quest) |
| Alchemist | — (evoluções ainda não definidas) | — |
| Crusader | nível 120 (quest) | nível 250 (quest) |
| Lemuria | nível 120 (quest) | nível 250 (quest) |

## 6. Shield Defense (SD) e Velocidade de Ataque (implementados)

Decisão #34/#35, detalhadas em [`CLASSES_MODERNAS_LVL400.md`](CLASSES_MODERNAS_LVL400.md) §3-4 e implementadas em código:

- **Shield Defense**: `CombatFormulas.MaxShieldDefense`/`ApplyDamageWithShieldDefense`. Calculado a partir das Asas + Escudo equipados, absorve dano antes do HP. Só se aplica no Chaos Castle e no Castle Siege (os dois contextos com HP de PvP real — `EventSession.ArenaShieldDefense`). Sem regeneração fora de combate ainda (pendência).
- **Velocidade de Ataque**: `CombatFormulas.AttackCooldownMs`, aplicado via `AttackCooldownRegistry` em todo ataque (monstro, Chaos Castle, Castle Siege). Cooldown mínimo de 300ms, escalando com AGI.

## 7. Ability Gauge (AG) — decidido (decisão #37)

`AGMáximo(nível) = nível × 2` (não depende de atributo). Ganho só em combate (+2 ao dar um ataque básico de arma que acerta, +1 ao sofrer um ataque), sem regeneração parada. Gasto só pelas habilidades de tier Avançado (30% do AG máximo) e Assinatura (60%), além do custo de Mana. Detalhes e justificativa em [`SKILLS_CLASSES_MODERNAS_LVL400.md`](SKILLS_CLASSES_MODERNAS_LVL400.md) §0. Design 100% autoral — não é o AG do MU oficial, que nunca foi documentado em detalhe por fonte pública confiável.

## Pendências
- ⬜ Requisitos específicos de quest para cada evolução (itens, NPCs, diálogos).
- ⬜ Evoluções do Alchemist (ainda não encontradas em pesquisa pública).
- ⬜ Regeneração de SD fora de combate (hoje só é definido no início do evento, não regenera).

## Histórico

| Data | Alteração |
|---|---|
| 2026-11-27 | Documento criado com os sistemas aprovados, substituindo `CHARACTER_SYSTEMS_DRAFT.md`. |
