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

DanoFinal      = max(1, Ataque − Defesa)   ⚠ sem multiplicador aleatório final — revisado na decisão #41

ChanceCrítico      = min(30%, AGI ÷ 500)       → crítico dobra o dano
ChanceExcelente    = 10% (flat, antes de bônus de itens) → dano excelente = +30%
```

**Revisão da decisão #25 (decisão #41, Opção B):** o multiplicador aleatório final `×(0,8-1,2)` que existia aqui foi removido. A variância do golpe agora vem só do sorteio `MinDamage-MaxDamage` da arma equipada (`DanoBaseDaArma`, seção 9) — uma faixa pequena e fixa, que não escala com builds extremos de atributo como o multiplicador antigo escalava (ele multiplicava o ataque **inteiro**, incluindo STR/ENE). Crítico e Excelente continuam iguais.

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

`DanoAplicadoAoHP = min(DanoRestanteApósSD, HPMáximoDoAlvo × 0,40)` — aplicado depois do SD, só em PvP (Chaos Castle/Castle Siege), em todo ataque e habilidade. Garante que nenhum golpe único remova mais de 40% do HP **máximo** do alvo, fechando o caso de builds que zeram VIT (que a validação da decisão #36 tinha deixado como ressalva). Detalhes em [`SKILLS_CLASSES_MODERNAS_LVL400.md`](SKILLS_CLASSES_MODERNAS_LVL400.md) §2-3. ✅ Implementado em código (`CombatFormulas.ApplyPvpDamageCap`, decisão #40) e coberto por teste automatizado (decisão #59).

## 8. Requisito de Atributo por Item

`ItemTemplate` (decisão #35) ganhou `RequiredAttribute`/`RequiredAttributeAmount`, validado em `ItemService.EquipItemAsync`. 9 itens de exemplo (8 armas + Asas + Escudo) seguem a régua de `CLASSES_MODERNAS_LVL400.md` §5.

## 9. Catálogo Completo de Equipamentos das Classes Modernas — ✅ armas implementadas (decisões #38/#41)

Armas (4 tiers × 8 classes, `ItemCatalog.cs` templates 101-804) com dano `MinDamage`/`MaxDamage`, escudos/asas compartilhados (4 tiers, ainda só o exemplo "Inicial" em código) e sets de armadura temáticos por classe (1 peça de exemplo por classe, travada por `RequiredClass`), alinhados ao pool de 2.077 pontos e ao teto de 40% de dano em PvP. Detalhes completos em [`EQUIPAMENTOS_CLASSES_MODERNAS_LVL400.md`](EQUIPAMENTOS_CLASSES_MODERNAS_LVL400.md).

## Pendências

- ⬜ Curva de chance de sucesso de melhoria e regra de falha.
- ⬜ Valores numéricos das opções Excellent e das Esferas.
- ⬜ Sistema de pet/familiar.
- ⬜ Regeneração de SD fora de combate.
- ⬜ Catálogo completo dos 3 tiers restantes de Escudos/Asas em código (hoje só "Inicial" existe) e dos sets completos de 5 peças (hoje só a peça "Armadura" de exemplo).
- ⬜ Esquiva em PvE: a decisão #51 implementou acerto/esquiva só em PvP, com um modelo mais simples (`BaseEvasionChance`, por AGI, teto de 30%) no lugar das fórmulas `TaxaDeAcerto`/`TaxaDeEsquiva` do §1 — que continuam sem uso em código. Monstro ainda não tem AGI, então ataques em PvE nunca erram.

Resolvidos desde a criação deste documento (revisão da decisão #59): sistema de habilidades em código (decisões #43-#49), modelo de MP atual/máximo (`ManaRegistry`, decisão #42) e teto de 40% em PvP (decisão #40).

## Histórico

| Data | Alteração |
|---|---|
| 2026-11-27 | Documento criado com o sistema aprovado, substituindo `COMBAT_AND_ITEMS_DRAFT.md`. |
| 2026-11-28 | Decisão #41 aprovada: fórmula de dano final (§1, decisão #25) revisada — multiplicador aleatório `×(0,8-1,2)` removido, substituído pelo sorteio `MinDamage-MaxDamage` da arma. Armas das 8 classes modernas (4 tiers cada) implementadas em código e testadas sem regressão em PvE, Chaos Castle e Castle Siege. |
