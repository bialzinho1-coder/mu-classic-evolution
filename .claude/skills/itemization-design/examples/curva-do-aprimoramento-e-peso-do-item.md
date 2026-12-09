# Exemplo trabalhado — custo esperado de +0 a +15 e o peso da arma no ataque

> Cálculo sobre o código conferido em 2026-12-09. **Não é proposta de chance nem de bônus.** Mostra o método e as perguntas que ele levanta.

## 1. Regras usadas

| Degrau | Chance | Custo por tentativa | Na falha | Onde |
|---|---|---|---|---|
| +0→+6 | 100% | 1 Bless | — | `JewelRules.cs:38-44` |
| +6→+9 | 50% (75% com Sorte) | 1 Soul | Item volta a +0 | `JewelRules.cs:38-44,68-71`; Sorte `ItemOptions.cs:44-45` |
| +9→+10 … +14→+15 | 60, 55, 50, 45, 40, 35% | n Bless + n Soul + 1 Chaos + n × 2.000.000 Zen, com n = nível − 8 | **Item destruído** e tudo gasto | `ChaosMixRules.cs:53-54,153-164`; `InventoryRules.cs:339-404` |
| Taxa do castelo (0 a 3%) sobre o Zen da mistura | — | — | Cobrada mesmo na falha | `InventoryRules.cs:345,362,374` |

Joias **não são vendidas** por NPC; o NPC só compra, por 1/3 (Bless 10.000, Soul 15.000, Chaos 8.000 Zen) (`ShopCatalog.cs:191-193,213-218`). Logo, joia vem de drop, caixa, evento ou Lord Mix.

## 2. Custo esperado (cadeia com recomeço)

**Até +9, numa peça** (solução da cadeia de 9 estados; na falha volta a 0 e os Bless são refeitos):

| | Bless | Soul |
|---|---|---|
| Sem Sorte | 48 | 14 |
| Com Sorte | 14,2 | 5,5 |

**De +9 a +15 na máquina**: a chance de passar os seis degraus seguidos é 0,60 × 0,55 × 0,50 × 0,45 × 0,40 × 0,35 ≈ **1,04%**. Cada tentativa que falha destrói a peça, então são ~**96 peças +9** em média para uma +15.

| Por série (até falhar ou chegar) | Esperado |
|---|---|
| Bless | 4,4 |
| Soul | 4,4 |
| Chaos | 2,2 |
| Zen | 8,8 milhões |

| Total esperado para uma peça +15 | Sem Sorte | Com Sorte |
|---|---|---|
| Bless (série + refazer as +9) | ~5.040 | ~1.790 |
| Soul | ~1.770 | ~950 |
| Chaos | ~212 | ~212 |
| Zen da máquina (sem taxa) | ~846 milhões | ~846 milhões |
| Peças +9 destruídas | ~95 | ~95 |

Em abates (chances por abate de `ItemCatalog.cs:352-366`): uma Bless a cada 200 abates, uma Soul a cada 400, uma Chaos a cada ~167. Só as Bless de uma +15 sem Sorte somam ~1 milhão de abates.

## 3. Quanto a arma pesa no ataque (DK)

O ataque físico do DK é `Força × 2 + dano da arma` (perfil do DK, `AttackPerStrength: Avg(6, 4)` = 2, `ClassFormulas.cs:62-67`; `CombatFormulas.cs:84-85`). O fator 2 já é o original multiplicado por 9,6 (`ClassFormulas.cs:22-26`), mas o dano da arma **entra sem essa escala** (`DurabilityRules.cs:72-73`; `ItemCatalog.cs:309-310`). A arma mais alta do catálogo dá 130 a 170 (média 150; ex.: `ItemCatalog.cs:197,209`).

| Força (S, símbolo) | Parte dos atributos | Arma média +15 com Vida +16 (150 + 30 + 16 = 196) | Fração da arma | Fração só do +15 (30) |
|---|---|---|---|---|
| 300 | 600 | 196 | 25% | 3,8% |
| 600 | 1.200 | 196 | 14% | 2,1% |
| 1.000 | 2.000 | 196 | 9% | 1,4% |

Comparações no mesmo personagem (nível 400):
- A opção Excelente "Dano +nível/20" soma 20 × 9,6 = **192** (`ItemOptions.cs:272`), quase a arma inteira.
- As asas multiplicam o total (2ª asa: 32% + 1% por nível, `WingShieldRules.cs:66-82`).
- Um ponto de Força vale 2 de ataque; o +15 inteiro equivale a 15 pontos de Força, ou 3 níveis.

## 4. O que o método revela (leitura, não decisão)

1. **O caminho até +15 custa ordens de grandeza mais que +9**, e quase todo o custo é perda: peças destruídas e Bless refeitas.
2. **O +15 quase não muda o ataque** do DK: 1 a 4%, conforme a Força. Na defesa, onde as peças somam +3 por nível e a parte do atributo é Agilidade × 1, o peso deve ser bem maior (calcular com `templates/`).
3. **A escala diferente entre atributo (×9,6) e arma (×1)** parece ser a causa; pode ser intencional ou um efeito colateral da #83. É **Hipótese** até confirmar como o original trata o dano da arma (`pesquisar-mecanica-mu`).
4. A tensão com a diretriz "equipamentos relevantes e valiosos" vira **pergunta**, não ajuste.

## 5. O que medir

| Medida | Por quê |
|---|---|
| Peças +9 destruídas por dia e joias gastas na máquina (`telemetry-analytics`) | Confirmar o sumidouro real (`mmorpg-economy`) |
| TTK de DK +0 × DK +15, mesma Força (`pvp-balancing`) | Ver o efeito do aprimoramento no PvP |
| Número de peças +13 a +15 por jogador | Concentração de poder |

## 6. Perguntas para o Diretor

1. O dano da arma deve estar na mesma escala dos atributos, como no original? (Primeiro confirmar o original; se não for como no original, a mudança é A.)
2. O peso desejado do aprimoramento no PvP é o de hoje (pequeno no ataque, maior na defesa)?
3. O custo de +15 (destruição na falha) é o desejado, sabendo que ele também é o principal sumidouro de joias e o ponto mais sensível a pay-to-win (`game-monetization`)?
