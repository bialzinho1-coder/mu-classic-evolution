# Catálogo de Habilidades — Classes Clássicas (Level 400) (Aprovado)

> ✅ Aprovado e implementado diretamente (decisão #50 em [`DECISIONS.md`](DECISIONS.md)). Design 100% autoral do projeto — nomes e números de habilidade criados do zero, sem extrair dados de nenhum cliente de MU Online comercial/instalado. Cobre as 8 classes "clássicas" do roster de 15 (ver [`CLASSES.md`](CLASSES.md)) que não fazem parte do pacote "moderno" já coberto por [`SKILLS_CLASSES_MODERNAS_LVL400.md`](SKILLS_CLASSES_MODERNAS_LVL400.md): Dark Knight, Dark Wizard, Fairy Elf, Magic Gladiator, Dark Lord, Summoner, Rage Fighter e Crusader.
>
> **Diferente do catálogo das modernas, este já nasceu implementado em código** — a estrutura de 6 tiers e todas as fórmulas de custo/dano/cooldown/redução de PvP são uma reaplicação direta das já aprovadas e testadas extensivamente nas decisões #36/#37/#39/#45-#49, não uma calibração nova. Nenhuma linha de `SkillService`/`CombatFormulas` foi alterada — só dados novos em `SkillCatalog`/`ControlEffectCatalog`/`BuffEffectCatalog`.

## 1. Estrutura e fórmulas — idênticas ao catálogo moderno

Mesma estrutura de 6 habilidades por classe, mesmos níveis de desbloqueio, mesmos multiplicadores de dano, custos de Mana/AG, cooldowns e redução de PvP da seção 1/2 de `SKILLS_CLASSES_MODERNAS_LVL400.md` — não repetidos aqui para evitar duplicação. A única decisão nova desta rodada é de **qual atributo cada classe usa**, não de fórmula.

### Atributo de habilidade: sempre físico (STR) ou mágico (ENE)

`CombatFormulas.PhysicalAttack` escala por Força e `MagicAttack` por Energia — não existe (e não foi criada nesta rodada) uma fórmula de dano por Agilidade ou Vitalidade. Isso força uma simplificação em 3 das 8 classes, documentada sem esconder:

| Classe | Atributo de habilidade | Nota |
|---|---|---|
| Dark Knight | STR (28, maior stat) | Direto, sem simplificação. |
| Dark Wizard | ENE (30, maior stat) | Direto, sem simplificação. |
| Fairy Elf | **STR** (22) | Maior stat dela é AGI (25) — mas dano por AGI não existe no projeto. Mesma simplificação já aceita para Magic Gladiator na decisão #34 (hybrid → um atributo só). |
| Magic Gladiator | STR (26, levemente maior que ENE 22) | Híbrido por lore, simplificado para físico só — mesmo tratamento de antes. |
| Dark Lord | **STR** (24) | O atributo Comando (15, decisão #23) é só de distribuição de pontos — nenhuma habilidade usa Comando; fica como pendência separada se um dia precisar. |
| Summoner | ENE (32, maior stat) | Direto, sem simplificação. |
| Rage Fighter | STR (30, maior stat) | Direto, sem simplificação. |
| Crusader | **STR** (28, empatado com VIT 28) | Empate real nos stats — STR escolhido porque VIT não tem fórmula de dano; VIT continua sendo o atributo de sobrevivência (HP máximo), não de habilidade. |

## 2. Catálogo por Classe

IDs seguem a mesma convenção de duas centenas por classe já usada nas modernas (sem colisão): Dark Knight 9xx, Dark Wizard 10xx, Fairy Elf 11xx, Magic Gladiator 12xx, Dark Lord 13xx, Summoner 14xx, Rage Fighter 15xx, Crusader 16xx.

### Dark Knight (corpo a corpo, STR, espada + escudo)

| ID | Nome | Tipo | Nível | Atributo | CC/Efeito |
|---|---|---|---|---|---|
| 901 | Corte de Lâmina | Básico | 1 | STR 1 | — |
| 902 | Redemoinho de Aço | AoE | 60 | STR 60 | — |
| 903 | Investida Brutal | Mobilidade | 120 | STR 120 | **Atordoa 1,5s** (`ControlType.Stun`) |
| 904 | Grito de Guerra | Buff | 180 | STR 180 | **+20% dano próprio, 15s** |
| 905 | Golpe Sangrento | Avançado | 250 | STR 250 | — |
| 906 | Fúria do Cavaleiro Negro | Assinatura | 350 | STR 350 | — |

### Dark Wizard (conjurador, ENE, cajado)

| ID | Nome | Tipo | Nível | Atributo | CC/Efeito |
|---|---|---|---|---|---|
| 1001 | Bola de Energia | Básico | 1 | ENE 1 | — |
| 1002 | Nova Gélida | AoE | 60 | ENE 60 | — |
| 1003 | Passo Sombrio | Mobilidade | 120 | ENE 120 | — (deslocamento puro) |
| 1004 | Surto de Poder | Buff | 180 | ENE 180 | **+20% dano próprio, 15s** |
| 1005 | Raio Sombrio | Avançado | 250 | ENE 250 | — |
| 1006 | Explosão Arcana | Assinatura | 350 | ENE 350 | — |

### Fairy Elf (suporte/arqueira, STR — ver nota §1)

| ID | Nome | Tipo | Nível | Atributo | CC/Efeito |
|---|---|---|---|---|---|
| 1101 | Disparo Élfico | Básico | 1 | STR 1 | — |
| 1102 | Chuva de Flechas | AoE | 60 | STR 60 | — |
| 1103 | Salto da Floresta | Mobilidade | 120 | STR 120 | — (deslocamento puro) |
| 1104 | Bênção da Natureza | Buff | 180 | STR 180 | **+25% defesa física de todos os aliados no raio, 15s** |
| 1105 | Flecha Perfurante | Avançado | 250 | STR 250 | — |
| 1106 | Tempestade de Flechas | Assinatura | 350 | STR 350 | — |

Identidade clássica de suporte/buffer da Fairy Elf preservada no Buff de **defesa em grupo** — a única habilidade de defesa-em-grupo do catálogo (as modernas só têm dano-em-grupo via Alchemist/Lemuria).

### Magic Gladiator (híbrido, STR — ver nota §1)

| ID | Nome | Tipo | Nível | Atributo | CC/Efeito |
|---|---|---|---|---|---|
| 1201 | Golpe Místico | Básico | 1 | STR 1 | — |
| 1202 | Onda de Lâminas | AoE | 60 | STR 60 | — |
| 1203 | Avanço Arcano | Mobilidade | 120 | STR 120 | — (deslocamento puro) |
| 1204 | Fusão de Poder | Buff | 180 | STR 180 | **+20% dano próprio, 15s** |
| 1205 | Corte Flamejante | Avançado | 250 | STR 250 | — |
| 1206 | Ruína do Gladiador | Assinatura | 350 | STR 350 | — |

### Dark Lord (líder, STR — Comando separado, ver nota §1)

| ID | Nome | Tipo | Nível | Atributo | CC/Efeito |
|---|---|---|---|---|---|
| 1301 | Golpe do Cetro | Básico | 1 | STR 1 | — |
| 1302 | Onda de Força | AoE | 60 | STR 60 | — |
| 1303 | Marcha do Comandante | Mobilidade | 120 | STR 120 | — (deslocamento puro) |
| 1304 | Comando de Guerra | Buff | 180 | STR 180 | **+15% dano de todos os aliados no raio, 15s** |
| 1305 | Lança Elétrica | Avançado | 250 | STR 250 | — |
| 1306 | Ira do Imperador | Assinatura | 350 | STR 350 | — |

`Comando de Guerra` fica em 15% (não 20%) de propósito — a Lemuria continua sendo a especialista em buff de dano em grupo do roster (mesmo critério já usado para o Alchemist, decisão #47).

### Summoner (conjuradora de maldições, ENE, cajado + livro)

| ID | Nome | Tipo | Nível | Atributo | CC/Efeito |
|---|---|---|---|---|---|
| 1401 | Toque Sombrio | Básico | 1 | ENE 1 | — |
| 1402 | Correntes Amaldiçoadas | AoE | 60 | ENE 60 | — |
| 1403 | Sono Amaldiçoado | Mobilidade | 120 | ENE 120 | **Atordoa 1,5s** (`ControlType.Stun`) |
| 1404 | Pacto Sombrio | Buff | 180 | ENE 180 | **+15% dano de todos os aliados no raio, 15s** |
| 1405 | Lança de Espíritos | Avançado | 250 | ENE 250 | — |
| 1406 | Invocação Final | Assinatura | 350 | ENE 350 | — |

### Rage Fighter (marcial, STR, punhos)

| ID | Nome | Tipo | Nível | Atributo | CC/Efeito |
|---|---|---|---|---|---|
| 1501 | Golpe de Punho | Básico | 1 | STR 1 | — |
| 1502 | Giro Marcial | AoE | 60 | STR 60 | — |
| 1503 | Avanço Implacável | Mobilidade | 120 | STR 120 | **Atordoa 1,5s** (`ControlType.Stun`) |
| 1504 | Fúria Interior | Buff | 180 | STR 180 | **−20% no cooldown de ataque normal, 15s** |
| 1505 | Golpe Devastador | Avançado | 250 | STR 250 | — |
| 1506 | Fúria do Dragão | Assinatura | 350 | STR 350 | — |

### Crusader (tanque/suporte, STR — ver nota §1, martelo + escudo)

| ID | Nome | Tipo | Nível | Atributo | CC/Efeito |
|---|---|---|---|---|---|
| 1601 | Golpe de Martelo | Básico | 1 | STR 1 | — |
| 1602 | Onda de Impacto | AoE | 60 | STR 60 | — |
| 1603 | Avanço do Paladino | Mobilidade | 120 | STR 120 | — (deslocamento puro) |
| 1604 | Vida Crescente | Buff | 180 | STR 180 | **Cura instantânea de 20% do HP máximo — só o próprio** |
| 1605 | Golpe Sísmico | Avançado | 250 | STR 250 | — |
| 1606 | Julgamento do Cruzado | Assinatura | 350 | STR 350 | — |

`Vida Crescente` é individual (não em grupo), diferente da Bênção da Luz do White Wizard (15%, mas em grupo) — mais forte por afetar só o próprio.

## 3. Resumo de CC e Buffs novos

- **CC (3 de 8 Mobilidades, mesma proporção das modernas):** Dark Knight (`903`), Summoner (`1403`), Rage Fighter (`1503`) — todos `ControlType.Stun`, mesma regra anti-stunlock (1,5s + 3s de imunidade) já aprovada na decisão #48.
- **Buffs (8, reaproveitando os `BuffEffectType` já existentes):** `DamagePercent` próprio (Dark Knight, Dark Wizard, Magic Gladiator, 20% cada), `DamagePercent` em grupo (Dark Lord, Summoner, 15% cada — abaixo da Lemuria), `PhysicalDefensePercent` em grupo (Fairy Elf, 25% — primeira defesa-em-grupo do roster), `AttackCooldownReductionPercent` próprio (Rage Fighter, 20%), `InstantHealPercent` próprio (Crusader, 20% — primeira cura individual, diferente da Bênção da Luz em grupo).

## 4. Pendências

1. **Catálogo de equipamentos (armas) das 8 classes clássicas não existe** — igual à pendência que as modernas tinham antes da decisão #41; usam o dano de arma placeholder (10) até que alguém desenhe o catálogo.
2. **Magnitude da cura própria do Crusader (`1604`) não confirmada numericamente ao vivo** — testada, disparou sem erro, mas o Shield Defense do alvo de teste absorveu todo o dano antes de chegar ao HP, mascarando o efeito da cura (mesmo problema já visto e resolvido com a Armadura do Grow Lancer na decisão #47 — aqui não houve tempo de reproduzir a mesma correção).
3. ~~Sistema de taxa de acerto/esquiva continua pendente~~ — **implementado** (decisão #51); não afeta nenhum Buff deste catálogo, já que nenhum dos 8 novos Buffs é de acerto/esquiva.

## Histórico

| Data | Alteração |
|---|---|
| 2026-11-28 | Documento criado e já implementado (decisão #50): 48 habilidades das 8 classes clássicas, reaproveitando 100% das fórmulas já aprovadas para as modernas. Testado ao vivo por amostragem — Básico/AoE/Buff de dano do Dark Knight com matemática exata, CC confirmado, defesa da Fairy Elf confirmada; cura do Crusader com magnitude não confirmada (achado documentado). |
