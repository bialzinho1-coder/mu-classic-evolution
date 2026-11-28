# Combate e Itens (Aprovado)

> ✅ Aprovado (decisão #25 em [`DECISIONS.md`](DECISIONS.md)), substituindo [`COMBAT_AND_ITEMS_DRAFT.md`](COMBAT_AND_ITEMS_DRAFT.md) (histórico).

## 1. Fórmulas de Combate

```
AtaqueFísico   = STR × 2 + DanoBaseDaArma
DefesaFísica   = AGI × 1 + Σ DefesaDosItensEquipados
AtaqueMágico   = ENE × 3 + DanoBaseDaHabilidade
DefesaMágica   = ENE × 1 + Σ DefesaDosItensEquipados

TaxaDeAcerto   = Nível × 5 + AGI × 2
TaxaDeEsquiva  = Nível × 2 + AGI × 1,5

DanoFinal      = max(1, Ataque − Defesa) × aleatório(0,8 – 1,2)

ChanceCrítico      = min(30%, AGI ÷ 500)       → crítico dobra o dano
ChanceExcelente    = 10% (flat, antes de bônus de itens) → dano excelente = +30%
```

## 2. Slots de Equipamento

12 slots: Elmo, Armadura (peito), Calça, Luvas, Botas, Asas, Arma (mão direita), Arma/Escudo (mão esquerda), Pingente, Anel ×2, e slot de Pet/familiar (reservado, sistema não definido).

## 3. Upgrade de Item (+0 a +15)

- Melhoria via Joia (Bênção/Alma). Cada nível: +3 defesa (itens de defesa) ou +2 dano (armas).
- Chance de sucesso decresce conforme o nível sobe — curva exata pendente.
- Falha acima de um certo + pode reduzir ou destruir o item — regra exata pendente.

## 4. Itens "Excelentes"

- ~1% dos drops nascem Excelentes, com 2 opções aleatórias:

| Opção | Efeito |
|---|---|
| Dano +X% | Aumenta dano causado |
| Defesa +X% | Aumenta defesa |
| Vida +X | Aumenta HP máximo |
| Mana +X | Aumenta MP máximo |
| Reflexo de Dano +X% | Reflete parte do dano recebido |
| Velocidade de Ataque +X | Aumenta velocidade de ataque |

Valores de "X" pendentes de balanceamento.

## 5. Sockets (simplificado)

Itens de tier 4+ (`WORLD_CONTENT.md`) podem dropar com 1-4 sockets, cada um com uma Esfera independente (bônus fixo pequeno) — sem o sistema completo de combinação do jogo original.

## 6. Itens de Entrada dos Eventos

| Evento | Requisito de entrada |
|---|---|
| Blood Castle | Nenhum item — só nível mínimo, entrada por NPC |
| Devil Square | Item consumível "Convite do Diabo" (drop) |
| Chaos Castle | Nenhum item — entrada automática no horário |
| Castle Siege | Inscrição de aliança (`GUILDS.md`), não item |

## 7. Shield Defense (SD) e Velocidade de Ataque — ✅ implementados (decisão #35)

Desenhados na decisão #34 e implementados na #35 ([`CLASSES_MODERNAS_LVL400.md`](CLASSES_MODERNAS_LVL400.md) §3-4) para evitar one-shot kill e ataques sem cadência no nível 400: SD é uma barreira de dano das Asas/Escudo, absorvida antes do HP (ativo só no Chaos Castle e no Castle Siege); Velocidade de Ataque é um cooldown mínimo entre pedidos de ataque, escalando com AGI (ativo em todo ataque, incluindo monstros). Fórmulas completas e justificativa no documento linkado.

## 7.1. Teto de Dano por Golpe em PvP (decisão #37)

`DanoAplicadoAoHP = min(DanoRestanteApósSD, HPMáximoDoAlvo × 0,40)` — aplicado depois do SD, só em PvP (Chaos Castle/Castle Siege), em todo ataque e habilidade. Garante que nenhum golpe único remova mais de 40% do HP **máximo** do alvo, fechando o caso de builds que zeram VIT (que a validação da decisão #36 tinha deixado como ressalva). Detalhes em [`SKILLS_CLASSES_MODERNAS_LVL400.md`](SKILLS_CLASSES_MODERNAS_LVL400.md) §2-3. **Pendente de implementação em código.**

## 8. Requisito de Atributo por Item

`ItemTemplate` (decisão #35) ganhou `RequiredAttribute`/`RequiredAttributeAmount`, validado em `ItemService.EquipItemAsync`. 9 itens de exemplo (8 armas + Asas + Escudo) seguem a régua de `CLASSES_MODERNAS_LVL400.md` §5.

## Pendências

- ⬜ Curva de chance de sucesso de melhoria e regra de falha.
- ⬜ Valores numéricos das opções Excellent e das Esferas.
- ⬜ Sistema de pet/familiar.
- ⬜ Dano base de arma/habilidade por classe (tabela item-a-item completa, 12 slots × múltiplos tiers) — régua e 9 itens de exemplo já em `ItemCatalog.cs`/`CLASSES_MODERNAS_LVL400.md` §5.
- ⬜ Regeneração de SD fora de combate.
- ⬜ Implementar em código o teto de dano por golpe em PvP (decisão #37, §7.1 acima).

## Histórico

| Data | Alteração |
|---|---|
| 2026-11-27 | Documento criado com o sistema aprovado, substituindo `COMBAT_AND_ITEMS_DRAFT.md`. |
