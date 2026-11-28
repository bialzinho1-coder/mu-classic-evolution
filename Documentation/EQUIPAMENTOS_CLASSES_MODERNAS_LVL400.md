# Catálogo de Equipamentos — Classes Modernas (Level 400) (Aprovado)

> ✅ Aprovado (decisão #38 em [`DECISIONS.md`](DECISIONS.md)). Design 100% autoral — nomes e números criados do zero, sem extrair dados de nenhum cliente comercial. Identidade de arma de cada classe vem de [`CLASSES_MODERNAS_LVL400.md`](CLASSES_MODERNAS_LVL400.md) §1; requisitos de atributo seguem a mesma curva de §5 e os atributos principais já usados em [`SKILLS_CLASSES_MODERNAS_LVL400.md`](SKILLS_CLASSES_MODERNAS_LVL400.md).
>
> **Nenhum arquivo `.cs` foi alterado** — é só design, para revisão antes de ir para código.

## 0. Correções e decisões embutidas

- **Upgrade: `+0` a `+15`, não `+13`.** O pedido mencionou `+13`; o projeto já tem `+0` a `+15` aprovado (decisão #25, `COMBAT_AND_ITEMS.md` §3). Mantive o valor já aprovado em vez de criar um segundo padrão — avise se a intenção era mesmo mudar esse teto.
- **CMD (Comando) não se aplica a nenhum item deste catálogo.** Só o Dark Lord usa Comando (decisão #23); as 8 classes aqui usam STR, AGI ou ENE.
- **Escudos e Asas continuam sem requisito de atributo** (só nível) — são equipamento de suporte universal (qualquer classe pode usar), não arma de identidade de uma classe específica. Só armas e sets (que SÃO de identidade) ganham requisito de atributo, seguindo a regra pedida.
- **Opções Excelentes reaproveitam as já aprovadas** em `COMBAT_AND_ITEMS.md` §4 (Dano+X%, Defesa+X%, Vida+X, Mana+X, Reflexo de Dano+X%, Velocidade de Ataque+X) — este catálogo não cria opções novas.

## 1. Estrutura de Tiers (Level 1-400)

| Tier | Faixa de Nível | Nível de Referência (para a curva de requisito) |
|---|---|---|
| Inicial | 1-99 | 20 |
| Intermediário | 100-199 | 120 |
| Avançado | 200-299 | 220 |
| Endgame | 300-400 | 380 |

```
RequisitoDeAtributo(tier) = NívelDeReferência × 1,2 × FatorDoTier
  (mesma fórmula de CLASSES_MODERNAS_LVL400.md §5)

FatorDoTier: Inicial = 1,0 · Intermediário = 1,3 · Avançado = 1,6 · Endgame = 2,0
```

| Tier | Requisito de Atributo | Pool de Pontos Disponível no Nível de Referência | % do Pool |
|---|---|---|---|
| Inicial | 24 | 177 | 14% |
| Intermediário | 187 | 677 | 28% |
| Avançado | 422 | 1.177 | 36% |
| Endgame | 912 | 1.977 | 46% |

O requisito cresce mais rápido que o pool por design — equipar o tier mais alto exige build real (quase metade dos pontos totais no atributo principal), não só "chegar no nível".

## 2. Fórmulas de Dano/Defesa

```
DanoDaArma = aleatório(DanoMínimo, DanoMáximo) + UpgradeLevel × 2   (bônus de upgrade já aprovado, COMBAT_AND_ITEMS.md §3)
DefesaDoItem = DefesaBase + UpgradeLevel × 3                          (idem)

VelocidadeDeAtaqueDaArma: bônus fixo (ms) somado ao piso do cooldown normal —
  CooldownFinal = max(300ms, AttackCooldownMs(AGI) − BônusDeVelocidadeDaArma)

TaxaDeDefesa (nova, de Escudos) = TaxaDeEsquiva (COMBAT_AND_ITEMS.md §1) + BônusDoEscudo
  (ainda não está integrada ao código — TaxaDeEsquiva/TaxaDeAcerto são fórmulas já aprovadas,
   mas CombatFormulas.ComputeDamage ainda não as usa; fica registrado como dependência)
```

Escala de dano médio de arma por tier (usada para calcular Mín/Máx de cada classe abaixo — mesma curva de `SKILLS_CLASSES_MODERNAS_LVL400.md` §3, que já assumia "endgame hipotético de 150"):

| Tier | Dano Médio de Arma (referência) |
|---|---|
| Inicial | 13 |
| Intermediário | 50 |
| Avançado | 90 |
| Endgame | 150 |

## 3. Validação: Arma Endgame +15 + Buff + Assinatura — retunado na decisão #39

**Versão original (decisão #38), para registro:** com Assinatura em 1,5×/−40% PvP, o dano antes do teto chegava a 2.921 — mais que o dobro do teto (1.342). O teto segurava, mas os números brutos não se sustentavam sozinhos. A pedido do usuário, Avançado e Assinatura foram retunados em `SKILLS_CLASSES_MODERNAS_LVL400.md` §2 (decisão #39): Assinatura agora é 1,15× com −50% de redução em PvP.

Mesmo cenário, recalculado com os números retunados — atacante extremo (STR≈2.012), arma Endgame (150 de dano médio) em `+15` (bônus +30), buff de aliado (+20%, `Vínculo de Lemuria`, o maior do catálogo), Assinatura (1,15×, −50% em PvP), contra o defensor "razoável" (HP 3.354, Defesa 819, SD 800, teto de 40% = 1.342):

| Etapa | Valor |
|---|---|
| Ataque base (STR×2 + arma+15) | 2.012×2 + 180 = 4.204 |
| × Buff de aliado (+20%) | 5.045 |
| × Multiplicador Assinatura (1,15×) | 5.802 |
| × Redução de PvP (−50%) | 2.901 |
| − Defesa (819) | 2.082 |
| − Shield Defense (800) | **1.282** |
| Teto de 40% do HP (1.342) | 1.282 (não precisou capar) |

**Resultado:** 1.282 fica **logo abaixo** do teto (1.342) — cerca de 4,5% de margem — em vez de mais do dobro acima dele. O teto agora funciona como rede de segurança de verdade: só entra em ação se mais algum bônus futuro (item, buff ou evento) empurrar o dano um pouco além. Sem o buff de aliado empilhado, o cenário fica bem mais confortavelmente abaixo do teto (ver `SKILLS_CLASSES_MODERNAS_LVL400.md` §3).

**Ressalva que fica registrada:** essa margem de 4,5% é apertada de propósito — é o "pior caso de verdade" (maior buff do roster + arma no talo + habilidade mais forte). Qualquer item ou buff novo adicionado depois precisa ser conferido contra esse teto de novo, não é definitivo.

## 4. Catálogo de Armas por Classe

Atributo principal e identidade de arma vêm de `CLASSES_MODERNAS_LVL400.md` §1 / `SKILLS_CLASSES_MODERNAS_LVL400.md` §4. Nível de equipar = nível de referência do tier (seção 1).

### Grow Lancer (STR — adaga/florete/machadinha)

| Tier | Nome | Dano Mín-Máx | Requisito STR | Veloc. de Ataque | Nível |
|---|---|---|---|---|---|
| Inicial | Adaga de Aço | 8-18 | 24 | +0ms | 20 |
| Intermediário | Florete Afiado | 35-65 | 187 | +20ms | 120 |
| Avançado | Machadinha Sombria | 70-110 | 422 | +35ms | 220 |
| Endgame | Florete Élfico Lendário | 130-170 | 912 | +50ms | 380 |

### Rune Mage (ENE — maça rúnica)

| Tier | Nome | Dano Mín-Máx | Requisito ENE | Veloc. de Ataque | Nível |
|---|---|---|---|---|---|
| Inicial | Maça de Pedra Rúnica | 8-18 | 24 | +0ms | 20 |
| Intermediário | Maça Gravada | 35-65 | 187 | +20ms | 120 |
| Avançado | Maça do Círculo Arcano | 70-110 | 422 | +35ms | 220 |
| Endgame | Maça Rúnica Ancestral | 130-170 | 912 | +50ms | 380 |

### Slayer (STR — lâmina rápida)

| Tier | Nome | Dano Mín-Máx | Requisito STR | Veloc. de Ataque | Nível |
|---|---|---|---|---|---|
| Inicial | Lâmina Curta | 8-18 | 24 | +10ms | 20 |
| Intermediário | Lâmina Serrilhada | 35-65 | 187 | +30ms | 120 |
| Avançado | Lâmina do Caçador | 70-110 | 422 | +45ms | 220 |
| Endgame | Lâmina Veloz Suprema | 130-170 | 912 | +60ms | 380 |

Slayer tem o maior bônus de velocidade de ataque do catálogo — reforça a identidade "dano físico mais rápido do roster" (`CLASSES_MODERNAS_LVL400.md` §1).

### Gun Crusher (ENE — arma de fogo mágica)

| Tier | Nome | Dano Mín-Máx | Requisito ENE | Veloc. de Ataque | Nível |
|---|---|---|---|---|---|
| Inicial | Pistola de Faísca | 8-18 | 24 | +0ms | 20 |
| Intermediário | Arma de Chamas Menor | 35-65 | 187 | +15ms | 120 |
| Avançado | Canhão de Gelo | 70-110 | 422 | +25ms | 220 |
| Endgame | Arma de Fogo Mágica Suprema | 130-170 | 912 | +35ms | 380 |

### White Wizard (ENE — cajado/grimório)

| Tier | Nome | Dano Mín-Máx | Requisito ENE | Veloc. de Ataque | Nível |
|---|---|---|---|---|---|
| Inicial | Cajado de Madeira Sagrada | 8-18 | 24 | +0ms | 20 |
| Intermediário | Grimório da Luz Menor | 35-65 | 187 | +15ms | 120 |
| Avançado | Cajado Radiante | 70-110 | 422 | +25ms | 220 |
| Endgame | Cajado da Luz Suprema | 130-170 | 912 | +35ms | 380 |

### Illusion Knight (STR — lâmina versátil)

| Tier | Nome | Dano Mín-Máx | Requisito STR | Veloc. de Ataque | Nível |
|---|---|---|---|---|---|
| Inicial | Lâmina do Enganador | 8-18 | 24 | +10ms | 20 |
| Intermediário | Espada Espectral | 35-65 | 187 | +25ms | 120 |
| Avançado | Lâmina dos Mil Reflexos | 70-110 | 422 | +40ms | 220 |
| Endgame | Espada Ilusória Suprema | 130-170 | 912 | +50ms | 380 |

### Alchemist (ENE — bastão)

| Tier | Nome | Dano Mín-Máx | Requisito ENE | Veloc. de Ataque | Nível |
|---|---|---|---|---|---|
| Inicial | Bastão de Vidro | 8-18 | 24 | +0ms | 20 |
| Intermediário | Bastão com Frascos | 35-65 | 187 | +15ms | 120 |
| Avançado | Bastão Alquímico Instável | 70-110 | 422 | +25ms | 220 |
| Endgame | Bastão Alquímico Supremo | 130-170 | 912 | +35ms | 380 |

### Lemuria (ENE — orbe)

| Tier | Nome | Dano Mín-Máx | Requisito ENE | Veloc. de Ataque | Nível |
|---|---|---|---|---|---|
| Inicial | Esfera Opaca | 8-18 | 24 | +0ms | 20 |
| Intermediário | Orbe Gravado | 35-65 | 187 | +15ms | 120 |
| Avançado | Orbe de Convergência | 70-110 | 422 | +25ms | 220 |
| Endgame | Orbe Arcano Supremo | 130-170 | 912 | +35ms | 380 |

## 5. Escudos e Asas (compartilhados — sem requisito de atributo)

Qualquer classe pode equipar, em qualquer combinação — contribuem para o Shield Defense (`MaxShieldDefense = (DefesaDaAsa + DefesaDoEscudo) × 8`, já implementado).

### Escudos (slot `WeaponLeft`)

| Tier | Nome | Defesa | Bônus de Taxa de Defesa | Nível |
|---|---|---|---|---|
| Inicial | Escudo de Ferro | 10 | +5 | 20 |
| Intermediário | Escudo Reforçado | 25 | +12 | 120 |
| Avançado | Escudo de Placas | 45 | +20 | 220 |
| Endgame | Escudo do Dragão Supremo | 70 | +30 | 380 |

### Asas (slot `Wings`)

| Tier | Nome | Defesa | Efeito Passivo | Nível |
|---|---|---|---|---|
| Inicial | Asas Iniciais | 8 | — | 20 |
| Intermediário | Asas de Pena | 20 | — | 120 |
| Avançado | Asas Élficas | 35 | — | 220 |
| Endgame | Asas Supremas | 55 | +5% velocidade de ataque (passivo) | 380 |

## 6. Sets de Armadura por Classe

Cada classe tem um set temático com nome próprio (5 peças: Elmo, Armadura, Calça, Luvas, Botas), com requisito de atributo igual ao das armas da mesma classe/tier (regra pedida: sem obrigar um mago a investir em STR ou um guerreiro em ENE). Peso por peça: Armadura 35%, Calça 25%, Elmo 15%, Luvas 12,5%, Botas 12,5% da defesa total do set. Bônus de set completo (as 5 peças da mesma classe/tier equipadas): **+10% de defesa** em Avançado, **+15%** em Endgame (nenhum bônus em Inicial/Intermediário — tier baixo demais para exigir conjunto completo).

| Tier | Defesa Total do Set | Elmo | Armadura | Calça | Luvas | Botas | Requisito (= arma do tier) |
|---|---|---|---|---|---|---|---|
| Inicial | 30 | 4,5 | 10,5 | 7,5 | 3,75 | 3,75 | 24 |
| Intermediário | 100 | 15 | 35 | 25 | 12,5 | 12,5 | 187 |
| Avançado | 180 (+10% = 198) | 27 | 63 | 45 | 22,5 | 22,5 | 422 |
| Endgame | 300 (+15% = 345) | 45 | 105 | 75 | 37,5 | 37,5 | 912 |

Nomes dos 8 sets (mesma defesa/requisito da tabela acima, só o nome muda por classe):

| Classe | Nome do Set (Endgame, como exemplo) |
|---|---|
| Grow Lancer | Set do Duelista Élfico |
| Rune Mage | Set do Guardião Rúnico |
| Slayer | Set do Executor |
| Gun Crusher | Set do Artilheiro Arcano |
| White Wizard | Set da Luz Suprema |
| Illusion Knight | Set do Espelho Sombrio |
| Alchemist | Set do Alquimista Supremo |
| Lemuria | Set de Lemuria |

Os 4 tiers de cada classe seguem o mesmo padrão de nome (ex.: "Set do Duelista Élfico (Inicial/Intermediário/Avançado/Endgame)") — não listei as 32 variações nome-a-nome para não inflar o documento; os números já estão completos na tabela de defesa/requisito.

## 7. Pontos de Atenção para Revisão

1. **Upgrade `+15`, não `+13`** (seção 0) — confirme se quer mesmo manter o teto já aprovado ou se a intenção era reduzir.
2. ~~Calibração "quente" no Endgame~~ — **retunada** (decisão #39): o pior caso agora fica logo abaixo do teto (margem de ~4,5%) em vez de mais do dobro acima dele (seção 3).
3. **`TaxaDeDefesa` dos Escudos** depende de `TaxaDeEsquiva`/`TaxaDeAcerto`, que são fórmulas já aprovadas (`COMBAT_AND_ITEMS.md` §1) mas **ainda não usadas em código** (`CombatFormulas.ComputeDamage` não as referencia hoje) — isso é uma dependência de implementação que já existia, não nova deste catálogo.
4. **Sets não são travados por classe no código ainda** — `ItemTemplate` não tem campo de "classe permitida"; hoje qualquer personagem poderia equipar o set de qualquer classe (só o requisito de atributo filtra, não a classe em si). Se quiser exclusividade de classe de verdade, isso precisa de um campo novo quando for para código.
5. **Dano mínimo/máximo é um mecanismo novo** — hoje `ItemTemplate.BaseDamage` é um valor fixo, não uma faixa. Implementar isso troca `BaseDamage` por `MinDamage`/`MaxDamage` e precisa decidir como isso interage com a aleatoriedade que `ComputeDamage` já aplica (0,8×-1,2× no resultado final) — duas camadas de aleatoriedade, ou substituir uma pela outra.
6. **Nada disso está implementado em `.cs` ainda.**

## Histórico

| Data | Alteração |
|---|---|
| 2026-11-28 | Documento criado (decisão #38): catálogo de armas (8 classes × 4 tiers), escudos e asas compartilhados, e sets de armadura temáticos por classe, alinhados ao pool de 2.077 pontos e ao teto de 40% de dano em PvP. |
| 2026-11-28 | Decisão #39 aprovada: validação do §3 recalculada com os multiplicadores retunados de Avançado/Assinatura (`SKILLS_CLASSES_MODERNAS_LVL400.md` §2) — o pior caso cai de "mais que o dobro do teto" para "logo abaixo do teto". |
