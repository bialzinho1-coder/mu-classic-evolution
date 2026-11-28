# Combate e Itens — Rascunho (APROVADO → ver COMBAT_AND_ITEMS.md)

> ✅ **Status: APROVADO.** Promovido para [`COMBAT_AND_ITEMS.md`](COMBAT_AND_ITEMS.md) (decisão #25). Mantido aqui só como histórico.

## 1. Fórmulas de Combate

```
AtaqueFísico   = STR × 2 + DanoBaseDaArma
DefesaFísica   = AGI × 1 + Σ DefesaDosItensEquipados
AtaqueMágico   = ENE × 3 + DanoBaseDaHabilidade
DefesaMágica   = ENE × 1 + Σ DefesaDosItensEquipados

TaxaDeAcerto   = Nível × 5 + AGI × 2
TaxaDeEsquiva  = Nível × 2 + AGI × 1,5
  → ataque erra se TaxaDeEsquiva(defensor) "vencer" TaxaDeAcerto(atacante) num roll aleatório

DanoFinal      = max(1, Ataque − Defesa) × aleatório(0,8 – 1,2)

ChanceCrítico      = min(30%, AGI ÷ 500)       → crítico dobra o dano
ChanceExcelente    = 10% (flat, antes de bônus de itens) → dano excelente = +30%
```

Crítico e Excelente são mecânicas **independentes** (podem ou não ocorrer juntas), igual ao conceito clássico.

## 2. Slots de Equipamento

12 slots: Elmo, Armadura (peito), Calça, Luvas, Botas, Asas, Arma (mão direita), Arma/Escudo (mão esquerda), Pingente, Anel ×2, e um slot de Pet/familiar (reservado, sem sistema de pet definido ainda).

## 3. Upgrade de Item (+0 a +15)

- Cada item tem um nível de melhoria de **+0 a +15**, aplicado via Joia (Bênção/Alma — consistente com as joias já citadas nos eventos em `RESET_AND_EVENTS.md`).
- Cada nível de melhoria dá **+3 de defesa** (itens de defesa) ou **+2 de dano** (armas).
- Chance de sucesso da melhoria **diminui** conforme o nível aumenta (ex.: +0→+1 quase garantido, +14→+15 baixa chance) — curva exata é pendência de balanceamento.
- Falha na melhoria (acima de +6, por exemplo) pode reduzir o item em 1 nível ou destruí-lo — regra exata é pendência.

## 4. Itens "Excelentes" (Excellent)

- Quando um item dropa, há uma pequena chance (proposta: 1% do total de drops) de nascer como **Excelente**.
- Um item Excelente recebe **2 opções aleatórias** de uma lista fixa:

| Opção | Efeito |
|---|---|
| Dano +X% | Aumenta dano causado |
| Defesa +X% | Aumenta defesa |
| Vida +X | Aumenta HP máximo |
| Mana +X | Aumenta MP máximo |
| Reflexo de Dano +X% | Reflete parte do dano recebido |
| Velocidade de Ataque +X | Aumenta velocidade de ataque |

Valores exatos de "X" por opção são pendência de balanceamento.

## 5. Sockets (simplificado)

- Só itens de um certo nível de monstro/mapa (tier 4+ de `WORLD_CONTENT.md`) podem dropar com **sockets** (1 a 4 slots).
- Cada socket recebe uma "Esfera" que dá um bônus fixo e pequeno (ex.: +dano elemental, +defesa). **Não implementamos** o sistema completo de combinação de esferas do jogo original (muito mais complexo) — cada esfera é independente.

## 6. Itens de Entrada dos Eventos (pendência antiga resolvida)

| Evento | Requisito de entrada |
|---|---|
| Blood Castle | Nenhum item — só nível mínimo, entrada por NPC |
| Devil Square | Item consumível **"Convite do Diabo"** (drop de monstros do mapa correspondente) |
| Chaos Castle | Nenhum item — entrada automática para elegíveis online no horário |
| Castle Siege | Já coberto por `GUILDS.md` (inscrição de aliança, não item) |

## Pendências que isso revela

- ⬜ Curva de chance de sucesso de melhoria (+0 a +15).
- ⬜ Regra exata de falha (reduzir nível vs. destruir item) e a partir de qual + ela se aplica.
- ⬜ Valores numéricos das opções Excellent.
- ⬜ Valores dos bônus de Esfera (socket).
- ⬜ Sistema de pet/familiar (slot reservado, não definido).
- ⬜ Dano base de cada arma/habilidade por classe (tabela item-a-item ainda não existe).
