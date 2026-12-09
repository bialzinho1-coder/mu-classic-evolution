# Itemização — fundamentos

Leia ao calcular custo, raridade ou curva de poder, ou ao avaliar um sistema novo de item. Números do projeto conferidos em 2026-12-09; referências de mercado das pesquisas `Documentation/Research/Competitivo/03` e `04`, com o número da bibliografia.

## 1. Conceitos com definição operacional

| Conceito | Definição operacional | Como medir |
|---|---|---|
| Curva de poder do item | Ataque ou defesa somados por cada fonte do item (base, +N, Vida, opções, asas, Ancient) em cada degrau | Fração do total do personagem, por faixa de atributo |
| Custo esperado de um degrau | Recursos gastos em média até passar, contando as perdas da falha | Cadeia de Markov (seção 2) |
| Raridade | Abates esperados até o item: 1 ÷ chance por abate, no nível de monstro certo | `ItemCatalog.cs:360-425`; com P-13, a chance de um item é 3% ÷ tamanho do catálogo elegível |
| Valor de NPC (piso) | O que o NPC paga: preço ÷ 3, ×2 se Excelente, + um quinto por nível | `ShopCatalog.cs:231-236` |
| Valor de receita | Preço × (nível+1), ×2 se Excelente; pesa na chance das receitas | `ChaosMixRules.cs:83-87` |
| Valor de mercado | Preço entre jogadores | Sem medida hoje (só `ILogger` na loja pessoal) |
| Distância de poder por equipamento | Diferença de TTK entre o mesmo personagem com equipamento comum e topo | `pvp-balancing` |
| Perda na falha | O que some quando a tentativa falha (joia, Zen, item) | Contagem por dia (`telemetry-analytics`) |

## 2. Como calcular custo esperado com recomeço

Para degraus com chance p que, na falha, voltam o item a +0: monte um estado por nível (0 a 9) e resolva `E[k] = custo(k) + p·E[k+1] + (1−p)·E[0]`, com `E[9] = 0`. Foi assim que saíram os números do exemplo (48 Bless e 14 Soul sem Sorte; 14,2 e 5,5 com Sorte).

Para degraus que destroem o item (máquina, +9 a +15): a chance de chegar ao fim é o produto das chances; o número esperado de séries é o inverso; o custo esperado por série é a soma do custo de cada degrau × a chance de chegar a ele. Some o custo de refazer a peça de partida em cada série.

## 3. Padrões e antipadrões

- **Padrão — teto de aprimoramento visível** (03, 2c): o jogador sabe até onde vai; o +15 do projeto é teto fixo (#25).
- **Antipadrão — creep de equipamento** (03, antipadrão 18): cada item novo um pouco melhor; os anteriores perdem valor e o novato fica mais longe.
- **Antipadrão — normalizar o equipamento sem decisão**: apaga a diretriz "equipamentos relevantes" (03, 2c).
- **Antipadrão — vender proteção contra falha ou chance de aprimoramento** (04, 3b e antipadrões; Black Desert [54][55][56] (trecho: [55][56])): transforma o sumidouro em gasto de dinheiro; ver `game-monetization`.
- **Padrão — item sai de circulação** (destruição, durabilidade, receita): segura o preço e a raridade (04, 2a, item sinks).

## 4. Referências de mercado

> Legenda: `(trecho)` = fonte lida só pelo trecho da busca no relatório de pesquisa; não sustenta sozinha uma recomendação. `(C)` = relato ou fórum.

| Jogo | Época | O que fez | O que deu errado | Reação | Fonte |
|---|---|---|---|---|---|
| MU Online | Clássico | Joias como moeda informal entre jogadores | Valor da joia oscila com drop e duplicação (grau C) | — | 04 [46] (C, trecho) (Hipótese, seção 7) |
| MU Online | Moderno | Talismãs de loja que protegem ou aumentam a chance da máquina | Percebido como pay-to-win | Mantido | 04 [43][44] (trecho: [44]) |
| Black Desert | Moderno (2016–2023) | Proteção e itens de aprimoramento vendidos | Protestos de pay-to-win | Mantido | 04 [54][55][56] (trecho: [55][56]) |
| WoW | Moderno (MoP 2012–2014) | Atributo de PvP no equipamento | Escalada a cada patch | Removido | 03 [5][6] |

## 5. Fontes

Código: `JewelRules.cs`, `ChaosMixRules.cs`, `InventoryRules.cs`, `ItemCatalog.cs`, `ItemOptions.cs`, `AncientRules.cs`, `WingShieldRules.cs`, `DurabilityRules.cs`, `ShopCatalog.cs`, `ClassFormulas.cs`, `CombatFormulas.cs`. Decisões #25, #63, #70, #71, #89–#93, #110, #114. Pesquisas 03 e 04 (números citados). Nenhuma fonte externa nova.
