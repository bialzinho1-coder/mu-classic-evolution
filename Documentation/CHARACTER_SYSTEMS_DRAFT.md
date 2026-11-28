# Sistemas de Personagem — Rascunho (APROVADO → ver CHARACTER_SYSTEMS.md)

> ✅ **Status: APROVADO.** Promovido para [`CHARACTER_SYSTEMS.md`](CHARACTER_SYSTEMS.md) (decisão #23). Mantido aqui só como histórico.

## 1. Curva de Experiência (1–400)

Fórmula proposta para XP necessária para avançar do nível L para L+1:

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

Crescimento quadrático: início acessível, grind pesado perto do nível 400 (sem sistema de Reset — decisão #14 revertida — então o nível 400 é o teto definitivo de verdade).

## 2. Atributo "Comando" (decisão: só para Dark Lord)

Confirmado: **só o Dark Lord** tem o 5º atributo **Comando**, os outros 14 usam apenas STR/AGI/VIT/ENE.

## 3. Atributos Base (nível 1) e Pontos por Nível

| Classe | STR | AGI | VIT | ENE | Comando | Pontos/Nível |
|---|---|---|---|---|---|---|
| Dark Knight | 28 | 20 | 25 | 10 | — | 5 |
| Dark Wizard | 18 | 18 | 15 | 30 | — | 5 |
| Fairy Elf | 22 | 25 | 20 | 15 | — | 5 |
| Magic Gladiator | 26 | 18 | 20 | 22 | — | **7** |
| Dark Lord | 24 | 18 | 20 | 10 | 15 | **7** |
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

Pontos por nível de Magic Gladiator e Dark Lord (7) confirmados como fato real do jogo oficial pela pesquisa (ver `Research/TECHNICAL_RESEARCH.md`); os demais valores desta tabela são propostas de design, não dados históricos.

## 4. Fórmulas de HP e MP

```
HP(nível, VIT)  = 100 + VIT × 3 + nível × 2
MP(nível, ENE)  = 50  + ENE × 3 + nível × 1
```

Mesma fórmula para todas as classes — a diferenciação vem naturalmente da distribuição de atributos (classes ENE-altas têm mais MP, classes VIT-altas têm mais HP).

**Pendência:** não incluí a Ability Gauge (AG/Shield, usada no MU clássico para bloquear dano e gastar em habilidades) — precisa de uma decisão própria sobre se/como implementar, não quis inventar isso sem discutir.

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
| Grow Lancer | nível 170 (quest) | — (2ª evolução não confirmada/encontrada) |
| Rune Mage | nível 120 (quest) | nível 250 (quest) |
| Slayer | nível 120 (quest) | nível 250 (quest) |
| Gun Crusher | nível 120 (quest) | nível 250 (quest) |
| White Wizard | nível 120 (quest) | nível 250 (quest) |
| Illusion Knight | nível 120 (quest) | nível 250 (quest) |
| Alchemist | — (evoluções ainda não definidas) | — |
| Crusader | nível 120 (quest) | nível 250 (quest) |

Requisito de quest (itens, NPCs específicos, etc.) é um detalhe de design futuro, não coberto aqui.

## Pendências que isso revela

- ⬜ Ability Gauge (AG/Shield) — decidir se entra no sistema e como funciona.
- ⬜ Requisitos específicos de quest para cada evolução (itens, NPCs, diálogos).
- ⬜ Evoluções do Alchemist (ainda não encontradas em pesquisa pública).
- ⬜ Fórmulas de dano/defesa/precisão em combate (fora de escopo deste documento — Etapa 8).
