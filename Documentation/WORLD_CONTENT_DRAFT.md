# Mundo e Conteúdo — Rascunho (APROVADO → ver WORLD_CONTENT.md)

> ✅ **Status: APROVADO.** Promovido para [`WORLD_CONTENT.md`](WORLD_CONTENT.md) (decisão #24). Mantido aqui só como histórico.

## 1. Mapas (ordenados por faixa de nível)

| # | Mapa | Faixa de Nível | Observação |
|---|---|---|---|
| 1 | Lorencia | 1–15 | Cidade/vila inicial principal (maioria das classes) |
| 2 | Noria | 1–15 | Vila élfica, pacífica (sem monstros hostis) — início alternativo (Fairy Elf) |
| 3 | Devias | 10–30 | Planície aberta |
| 4 | Dungeon | 20–40 | Masmorra subterrânea |
| 5 | Lost Tower | 30–55 | Torre em ruínas |
| 6 | Atlans | 50–70 | Mapa subaquático/costeiro |
| 7 | Tarkan | 65–90 | Deserto |
| 8 | Icarus | 80–110 | Ilha flutuante |
| 9 | Aida | 100–150 | Floresta élfica avançada |
| 10 | Kalima (1–7) | 60–130 | Masmorra em fases, acesso por item consumível |
| 11 | Kanturu | 150–250 | Ruínas antigas |
| 12 | Swamp of Calmness | 250–400 | Mapa de endgame |

Conexões entre mapas (portais/NPCs de viagem) ficam para um detalhamento futuro — esta tabela só estabelece a progressão de nível.

## 2. Monstros (por faixa/tier)

| Tier | Mapas | Faixa de Nível | Monstros (exemplos) |
|---|---|---|---|
| 1 | Lorencia, Devias | 1–30 | Bull Fighter, Hound, Spider, Giant Ant, Elite Bull Fighter |
| 2 | Dungeon, Lost Tower | 20–55 | Skeleton, Cursed Wizard, Giant Ogre, Lich |
| 3 | Atlans, Tarkan, Icarus | 50–110 | Poison Golem, Hell Hound, Death Knight, Dark Elf |
| 4 | Aida, Kalima, Kanturu | 100–250 | Assassin, Yeti, Iron Knight, Beam Knight |
| 5 | Swamp of Calmness | 250–400 | Balrog, Death Beam Knight, Dark Phoenix Shaman *(nomes de tier 5 são proposta própria, menos confiança histórica que os tiers 1-4)* |

### Fórmulas de monstro (ligadas ao sistema de personagem, `CHARACTER_SYSTEMS.md`)

```
MonsterHP(nível)      = 50 + nível × 15
MonsterXPReward(nível) = ExpNeeded(nível) × 0,025   (≈ 40 abates para subir 1 nível nessa faixa)
```

## 3. Economia Básica

- **Moeda única:** Zen (sem moeda secundária por ora).
- **Drop de Zen por abate:** `ZenDrop(nível) = nível × 50`, variando ±20% (aleatório).
- **Taxa de drop de item:** 3% de chance por abate de dropar um item "normal" (sem sistema de raridade/excellent ainda — fica para a Etapa 8, junto com itens/equipamentos).
- **NPCs de loja:** cada mapa com vila (Lorencia, Noria) tem NPCs vendedores básicos — itens específicos de venda ficam para a Etapa 8.

## Pendências que isso revela

- ⬜ Conexões/portais entre mapas.
- ⬜ Sistema de raridade de itens (normal/excellent/etc.) — Etapa 8.
- ⬜ Itens específicos vendidos por NPC.
- ⬜ Bosses de mapa (cada mapa clássico tem um "boss" — não defini nenhum ainda).
- ⬜ Confiança menor nos monstros do Tier 5 (nomes de endgame são proposta nossa, não verificados).
