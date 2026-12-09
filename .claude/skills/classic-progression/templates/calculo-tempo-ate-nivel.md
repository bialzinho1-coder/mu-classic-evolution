# Cálculo de tempo até o nível N

> **Anexo:** quando houver proposta de mecânica ou mudança de regra, esta ficha é ANEXO da ficha de proposta de `mmorpg-game-design` ([`../../mmorpg-game-design/templates/ficha-proposta-mecanica.md`](../../mmorpg-game-design/templates/ficha-proposta-mecanica.md)), onde moram o filtro das dez perguntas e os impactos; sozinha, serve só para analisar o que existe.

> Use os números do código. O que não estiver medido fica como símbolo. Não proponha taxa.

## 1. Pergunta

De que nível a que nível: … Classe: … (MG/DL têm curva igual, pontos diferentes). Sozinho ou em party de n: …

## 2. Fontes de XP disponíveis na faixa

| Fonte | Nível do monstro (M) | Onde (arquivo:linha) | Quantos ao mesmo tempo | Renascimento |
|---|---|---|---|---|
| | | | | |

Mapas fechados não contam (`MapTravelRules.cs:55`).

## 3. Conta

Para cada nível L da faixa:
- ExpNeeded(L) = Total(L+1) − Total(L) (`CombatFormulas.cs:14-24`).
- X(M, L) = XP por abate na melhor fonte (`CombatFormulas.cs:55-62`), × multiplicador de party ÷ divisão por nível (`PartyRegistry.cs:126-139`) se for party.
- Abates(L) = ExpNeeded(L) ÷ X(M, L).

| Faixa | Σ ExpNeeded | Fonte usada | XP média por abate | Abates |
|---|---|---|---|---|
| | | | | |
| **Total** | | | | |

## 4. Tempo (símbolos)

`horas = Σ abates × (t_abate + t_espera) ÷ 3600`

| Símbolo | Valor | Origem (medido / hipótese) |
|---|---|---|
| t_abate | | |
| t_espera | | |
| eventos por dia que somam XP | | |

## 5. Leitura

- Onde o esforço se concentra: …
- Faixa sem conteúdo: …
- Efeito no PvP (diferença de pontos entre o topo e a mediana): …

## 6. Medidas e perguntas para o Diretor

…
