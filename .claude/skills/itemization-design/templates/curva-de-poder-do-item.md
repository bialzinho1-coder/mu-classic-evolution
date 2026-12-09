# Curva de poder do item (ou de um sistema de item)

> **Anexo:** quando houver proposta de mecânica ou mudança de regra, esta ficha é ANEXO da ficha de proposta de `mmorpg-game-design` ([`../../mmorpg-game-design/templates/ficha-proposta-mecanica.md`](../../mmorpg-game-design/templates/ficha-proposta-mecanica.md)), onde moram o filtro das dez perguntas e os impactos; sozinha, serve só para analisar o que existe.

> Números do código com arquivo:linha. O que não tiver medida fica como símbolo. Não fixe chance nem bônus.

## 1. Pergunta e personagem de referência

Item ou sistema: … Classe: … Nível: … Atributos (símbolos: S, A, V, E): …

## 2. Ataque por fonte

| Fonte | Valor | Fórmula e onde | Fração do total |
|---|---|---|---|
| Atributos | | `ClassFormulas` | |
| Arma base | | `ItemCatalog` | |
| +N (2 por nível) | | `ItemCatalog.cs:301-310` | |
| Vida (+4/nível) | | `ItemOptions.cs:39-41` | |
| Excelentes (nível/20, %, fixo) | | `ItemOptions.cs:166-244,272` | |
| Ancient | | `AncientRules.cs` | |
| Asas (multiplica) | | `WingShieldRules.cs:66-82` | |
| **Total** | | | 100% |

## 3. Defesa por fonte

Mesma tabela, com Agilidade, peças, +N (3 por nível; escudo 1), Vida, Excelentes, redução (até 40%), absorção das asas (até 90% no PvP).

## 4. Custo e raridade

| Degrau ou item | Chance | Custo esperado (joias, Zen, itens perdidos) | Abates até obter |
|---|---|---|---|
| | | | |

## 5. Antes × depois da proposta

| Medida | Hoje | Com a proposta | Skill que confirma |
|---|---|---|---|
| Fração do item no ataque | | | `pvp-balancing` |
| Fração do item na defesa | | | `pvp-balancing` |
| TTK comum × topo | | | `pvp-balancing` |
| Joias e Zen que somem por dia | | | `mmorpg-economy` |
| Camadas de item que o jogador precisa entender | | | `classic-progression` |
| Algo vendável por dinheiro? | | | `game-monetization` |

## 6. Medidas e perguntas para o Diretor

…
