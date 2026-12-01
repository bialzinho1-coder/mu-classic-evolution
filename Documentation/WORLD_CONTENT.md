# Mundo e Conteúdo (Aprovado)

> ✅ Aprovado (decisão #24 em [`DECISIONS.md`](DECISIONS.md)), substituindo [`WORLD_CONTENT_DRAFT.md`](WORLD_CONTENT_DRAFT.md) (histórico). Usa nomes clássicos do MU original (mesmo padrão das classes, decisão #13) — sem usar nenhum asset/arte/dado do Mu-Linux (decisão #9).

## 1. Mapas (ordenados por faixa de nível)

| # | Mapa | Faixa de Nível | Observação |
|---|---|---|---|
| 1 | Lorencia | 1–15 | Cidade/vila inicial principal (maioria das classes) |
| 2 | Noria | 1–15 | Vila élfica na floresta — início alternativo (Fairy Elf); monstros em volta da vila como no original (decisão #76: Goblin, Chain Scorpion, Beetle Monster; os outros depois) |
| 3 | Devias | 10–30 | Campo de neve ao norte de Lorencia, cidade murada (decisão #77: nível 10; Worm, Ice Monster, Hommerd; os outros depois) |
| 4 | Dungeon | 20–40 | Masmorra subterrânea |
| 5 | Lost Tower | 30–55 | Torre em ruínas |
| 6 | Atlans | 50–70 | Mapa subaquático/costeiro |
| 7 | Tarkan | 65–90 | Deserto |
| 8 | Icarus | 80–110 | Ilha flutuante |
| 9 | Aida | 100–150 | Floresta élfica avançada |
| 10 | Kalima (1–7) | 60–130 | Masmorra em fases, acesso por item consumível |
| 11 | Kanturu | 150–250 | Ruínas antigas |
| 12 | Swamp of Calmness | 250–400 | Mapa de endgame |

## 2. Monstros (por faixa/tier)

| Tier | Mapas | Faixa de Nível | Monstros (exemplos) |
|---|---|---|---|
| 1 | Lorencia, Devias | 1–30 | Bull Fighter, Hound, Spider, Giant Ant, Elite Bull Fighter |
| 2 | Dungeon, Lost Tower | 20–55 | Skeleton, Cursed Wizard, Giant Ogre, Lich |
| 3 | Atlans, Tarkan, Icarus | 50–110 | Poison Golem, Hell Hound, Death Knight, Dark Elf |
| 4 | Aida, Kalima, Kanturu | 100–250 | Assassin, Yeti, Iron Knight, Beam Knight |
| 5 | Swamp of Calmness | 250–400 | Balrog, Death Beam Knight, Dark Phoenix Shaman *(proposta própria, confiança histórica menor)* |

### Fórmulas de monstro (ligadas a `CHARACTER_SYSTEMS.md`)

```
MonsterHP(nível)       = 50 + nível × 15
MonsterXPReward(nível) = ExpNeeded(nível) × 0,025
```

## 3. Economia Básica

- **Moeda única:** Zen.
- **Drop de Zen por abate:** `ZenDrop(nível) = nível × 50`, ±20% aleatório.
- **Taxa de drop de item "normal":** 3% por abate (sistema de raridade fica para a Etapa 8).
- **NPCs de loja básicos** em Lorencia e Noria — itens específicos ficam para a Etapa 8.

## Pendências

- ✅ Conexões entre mapas (decisão #77): portões Lorencia norte ↔ Devias, Lorencia leste ↔ Noria, e /move. Os outros mapas ⬜.
- ⬜ Sistema de raridade de itens (Etapa 8).
- ⬜ Itens específicos vendidos por NPC.
- ⬜ Bosses de mapa (nenhum definido ainda).

## Histórico

| Data | Alteração |
|---|---|
| 2026-11-27 | Documento criado com o conteúdo aprovado, substituindo `WORLD_CONTENT_DRAFT.md`. |
