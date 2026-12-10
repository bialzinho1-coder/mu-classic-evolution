# Exemplo trabalhado — TTK teórico de um Dark Knight contra outro Dark Knight

> **Caso de método, não regra.** As fichas abaixo são **hipótese de exemplo** (não vêm de personagem real nem de decisão). As fórmulas são as do servidor em 2026-12-09, conferidas por arquivo:linha. O exemplo mostra **como** calcular; não conclui que nada está "forte" ou "fraco".
>
> `P/` = `Server/src/MuClassicEvolution.Server.Persistence/`; `H/` = `Server/src/MuClassicEvolution.Server.Host/`.

## 1. Pergunta e formato

Quanto tempo, no mínimo, um DK leva para derrubar outro DK igual, no mundo aberto, 1x1, parado e sem fugir, só com o ataque normal? E com o Golpe Mortal? E se o alvo já estiver sem SD?

## 2. Fichas (hipótese de exemplo — os dois iguais)

| Campo | Valor | Observação |
|---|---|---|
| Classe | Dark Knight | perfil próprio em `P/ClassFormulas.cs:63-68` |
| Nível | 200 | |
| Força / Agilidade / Vitalidade / Energia | 800 / 400 / 500 / 100 | totais, já com itens |
| Dano médio da arma (W) | 150 | o servidor sorteia entre mínimo e máximo (`DurabilityRules.WeaponDamage`, chamado por `DualWieldRules.WeaponHands` em `H/WorldPvpService.cs:70`) |
| Defesa das peças (A) | 300 | soma das peças equipadas |
| Opções, asas, escudo, cavalo, Ancient, buffs | nenhum | todos os redutores de `H/WorldPvpService.cs:99-117` ficam neutros |

Simplificações declaradas: alvo parado e no alcance (35 unidades, `H/MonsterWorld.cs:9`); sem poção; sem regeneração (o HP só volta 5 s depois do último dano, `P/CombatFormulas.cs:236-237`); o cliente consegue pedir golpes no ritmo da recarga do servidor (o ritmo real do cliente **não** foi medido).

## 3. Passo a passo

### 3.1 Ataque de quem bate
- Força → dano no DK: `AttackPerStrength = Avg(6,4) = (1/6 + 1/4)/2 × 9,6 = 2,0` (`P/ClassFormulas.cs:26-29,66`).
- `AttributeAttack = 2,0 × 800 = 1.600` (`P/ClassFormulas.cs:128-135`); `PhysicalAttack = 1.600 + W = 1.750` (`P/CombatFormulas.cs:84-85`).
- Sem buff e sem opção, `ApplyPercentBonus`, `DamageFlat` e `ItemOptions.ApplyDamage` não mudam nada (`H/WorldPvpService.cs:71-73`; `P/ItemOptions.cs:287-288`). **Ataque = 1.750.**

### 3.2 Defesa do alvo
- `AgilityDefense = 1,0 × 400 = 400` (`P/ClassFormulas.cs:68,141`); `CharacterPhysicalDefense = 400 + A = 700` (`P/CombatFormulas.cs:42-43`; usado em `H/WorldPvpService.cs:84-85`). **Defesa = 700.**

### 3.3 Chance de acerto
- Taxa de ataque PvP do DK: `3 × 200 + 400 × 4,5 = 2.400` (`P/ClassFormulas.cs:165-171`).
- Taxa de defesa PvP do DK: `2 × 200 + 400 × 0,5 = 600` (`P/ClassFormulas.cs:174-179`).
- `HitChance = 1 − 600/2.400 = 0,75` (`P/ClassFormulas.cs:187-188`; sorteio em `P/CombatFormulas.cs:117-123`, chamado em `H/WorldPvpService.cs:95-98`). Sem escudo, não há bloqueio (`:101`). **p = 0,75.**

### 3.4 Dano de um golpe que acerta
- Base: `max(1, 1.750 − 700) = 1.050` (`P/CombatFormulas.cs:163`).
- Crítico: `min(0,30; 400/500) = 0,30` → ×2 (`P/CombatFormulas.cs:91,165-167`). Excelente: chance 0 sem a opção na arma (`:169-171`).
- Dano esperado por golpe que acerta: `1.050 × (0,7 × 1 + 0,3 × 2) = 1.365`.

### 3.5 Vida e escudo do alvo
- HP: `100 + 2 × 200 + 3 × 500 = 2.000` (`P/ClassFormulas.cs:64,115-119`).
- SD: `1,2 × (800 + 400 + 500 + 100) + 700 + 200²/30 = 2.160 + 700 + 1.333 = 4.193` (`P/VitalsRules.cs:21-22`; a defesa entra pela mesma conta, `H/PlayerGear.cs:29-32`).
- Teto por golpe na parte do HP: `0,40 × 2.000 = 800` (`P/CombatFormulas.cs:202-205`, aplicado em `H/WorldPvpService.cs:123`).

### 3.6 Fase 1 — quebrar o SD
- O SD fica com `(int)(dano × 0,9)`, limitado ao SD atual (`P/VitalsRules.cs:17,25-31`; `H/AbilityGaugeRegistry.cs:70-79`).
- Golpe normal 1.050 → 945 no SD e 105 no HP. Crítico 2.100 → 1.890 no SD e 210 no HP.
- Por golpe que acerta, em média: 1.228,5 no SD e 136,5 no HP. Por tentativa (× 0,75): **921 no SD e 102 no HP**.
- Tentativas para zerar 4.193 de SD: `4.193 / 921 ≈ 4,6`. HP perdido nessa fase: `4,6 × 102 ≈ 466` (o golpe que zera o SD manda a sobra para o HP, também sob o teto; efeito pequeno, desprezado).

### 3.7 Fase 2 — o HP, com o teto
- Sem SD, tudo vai ao HP, mas cada golpe tira no máximo 800. Como 1.050 e 2.100 passam de 800, **todo golpe que acerta tira 800**.
- HP restante `≈ 2.000 − 466 = 1.534` → faltam 2 golpes que acertam → `2 / 0,75 ≈ 2,7` tentativas.

### 3.8 Recarga e tempo
- `AttackCooldownMs = max(300, 1000 − 400 × 1,0 × 1,5) = 400 ms` (`P/CombatFormulas.cs:180-181`, `P/ClassFormulas.cs:68,146`); sem velocidade de item, `max(300, 400 − 0) = 400 ms` (`H/WorldPvpService.cs:65-67`).
- Tentativas esperadas: `4,6 + 2,7 ≈ 7,3`. **TTK teórico ≈ 7,3 × 0,4 s ≈ 2,9 s** (convenção: tentativas × recarga; contando o primeiro golpe no instante 0, ≈ 2,5 s).

## 4. Variações (mesma ficha)

| Cenário | Conta | Golpes que acertam | TTK teórico |
|---|---|---|---|
| Ataque normal, alvo com SD cheio | acima | ≈ 5,5 | ≈ 2,9 s |
| Ataque normal, alvo **sem SD** (ex.: saiu de outra luta; o SD só volta na cidade, #105) | 2.000 / 800 → 3 golpes | 3 | `3 / 0,75 × 0,4 ≈ 1,6 s` |
| **Golpe Mortal** (908), alvo com SD cheio | `(1.750 + 70 × 9,6) × (2,0 + 100/1000) = 2.422 × 2,1 ≈ 5.086` de ataque (`P/SkillCatalog.cs:54-55,139`; `P/SkillCatalog.cs:19`; `P/ClassicSkills.cs:304-305`; `H/SkillService.cs:176-180`) → 4.386 por golpe sem crítico. 1º golpe: 3.947 SD, 439 HP; 2º: 246 SD e 800 HP (teto); 3º: 800 HP → cai | 3 | recarga `1000 × max(0,5; 1 − 400/100) = 500 ms` (`P/CombatFormulas.cs:212-213`) → `3 / 0,75 × 0,5 ≈ 2,0 s` |

Custos do Golpe Mortal na luta: MP 12, AG 12 (`P/SkillCatalog.cs:139`). AG máxima do DK: `100 + 0,3 × 500 + 0,2 × 400 + 0,15 × 800 = 450` (`P/VitalsRules.cs:44`), recarga `450 × 0,05 + 2 = 24` a cada 3 s (`P/VitalsRules.cs:38-39,52-56`): não limita uma luta de 2 s.

Como a recarga de habilidade é independente da do ataque normal e não há recarga global (`H/SkillCooldownRegistry.cs:15-26`; `H/AttackCooldownRegistry.cs:14-24`), o teto teórico de ações por segundo é a soma das recargas. O que o cliente realmente consegue enviar precisa ser **medido** (`pvp-playtesting`).

## 5. Fórmula geral (para outros pares)

Com `p` = acerto, `cd` = recarga, `D` = `max(1, Atq − Def)`, `c` = crítico, `T` = `0,4 × HPmax`:

- Dano esperado por golpe que acerta: `E = D × (1 + c)` (+ Excelente, se houver opção).
- Fase SD: `n₁ ≈ SD / (p × 0,9 × E)`; HP perdido `≈ n₁ × p × 0,1 × E` (cada parte ainda limitada a `T`).
- Fase HP: `n₂ ≈ ⌈HP_restante / min(E_por_golpe, T)⌉ / p` (o `min` vale golpe a golpe; com crítico, usar a média dos dois casos).
- `TTK ≈ (n₁ + n₂) × cd`. Some os redutores do alvo (asas, cavalo, −4%, Defesa, Barreira) antes do SD, na ordem de `H/WorldPvpService.cs:102-116`.

## 6. O que este exemplo mostra (método, sem juízo)

- Nesta ficha, o SD responde por cerca de dois terços das tentativas; sem ele, o TTK cai para pouco mais da metade.
- Com SD zerado, o teto de 40% fixa o número de golpes (3) para qualquer golpe acima de 800 — aumentar o dano além disso não muda o TTK nessa fase.
- Os dois pontos acima são **perguntas para medir** (fração do dano no SD, golpes no teto), não conclusões de força.
- Se este cálculo usasse a redução de PvP do catálogo (H-9), o Golpe Mortal não mudaria (é golpe do original, redução 0), mas as habilidades Avançadas e de Assinatura das classes modernas sairiam 40-50% mais fracas do que o servidor faz hoje.

## 7. Próximo passo

Repetir com o par alvo da pergunta real, com fichas medidas (ou ao menos típicas da faixa), e conferir por simulação Monte Carlo e playtest (`pvp-playtesting`), registrando na ficha `templates/analise-de-confronto.md`.
