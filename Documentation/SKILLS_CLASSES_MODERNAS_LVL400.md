# Catálogo de Habilidades — Classes Modernas (Level 400) (Aprovado)

> ✅ Aprovado (decisão #36 em [`DECISIONS.md`](DECISIONS.md)). Design 100% autoral do projeto — nomes, números e efeitos de habilidade criados do zero, sem extrair dados de nenhum cliente de MU Online comercial/instalado. Só o papel tático/arquétipo de arma de cada classe (já estabelecido em [`CLASSES_MODERNAS_LVL400.md`](CLASSES_MODERNAS_LVL400.md) §1) foi usado como referência de identidade. Cobre as 8 classes "modernas" já aprovadas (as 7 da decisão #34 + Lemuria da decisão #35) — Dark Lord e as 7 clássicas ficam fora deste documento (habilidades delas são pendência separada).
>
> **Nenhum arquivo `.cs` foi alterado para este documento** — é só design, para revisão antes de ir para código (conforme pedido).

## 0. Ability Gauge (AG) — decidido agora (resolve a pendência da decisão #23)

A pedido do usuário, o AG deixa de ser pendência. Design original (não é o AG do MU oficial, que nunca foi documentado em detalhe por fonte pública confiável):

```
AGMáximo(nível) = nível × 2   (não depende de atributo — cresce só com nível; no 400 = 800)

Ganho de AG (só em combate, não regenera parado):
  +2 AG a cada ataque básico de arma (não-skill) que o personagem DÁ e acerta
  +1 AG a cada ataque que o personagem SOFRE (de monstro ou jogador)

Custo de AG: só as habilidades Avançado e Assinatura consomem AG, ALÉM da Mana:
  Avançado  → 30% do AGMáximo
  Assinatura → 60% do AGMáximo
```

Efeito prático: as duas habilidades mais fortes do kit não dependem só de cooldown — também exigem ter "ganhado" AG lutando antes de usá-las, o que limita ainda mais o quão cedo numa luta elas aparecem (reforça a proteção contra burst, junto com SD e o teto de dano por golpe da seção 3).

## 1. Estrutura Padrão por Classe (6 habilidades)

Todas as 8 classes seguem a mesma estrutura de 6 habilidades, alinhada aos estágios de evolução já aprovados (`CHARACTER_SYSTEMS.md` §5: Base até nível ~120, 1ª Evolução 120-250, 2ª Evolução 250+):

| Papel | Tipo | Nível de Desbloqueio | Estágio |
|---|---|---|---|
| Ataque Básico (single-target) | Física ou Mágica | 1 | Base |
| Ataque em Área (AoE, "up" de grupo de monstros) | Física ou Mágica | 60 | Base |
| Mobilidade/Controle | Física ou Mágica + efeito | 120 | 1ª Evolução |
| Buff/Utilidade (próprio ou de party) | Buff | 180 | 1ª Evolução |
| Avançado (refinamento do single-target/AoE) | Física ou Mágica | 250 | 2ª Evolução |
| Assinatura (fim de build) | Física ou Mágica | 350 | 2ª Evolução |

## 2. Fórmulas de Calibração (pool de 2.077 pontos no nível 400)

```
RequisitoDeAtributo(skill) = NívelDeDesbloqueio × 1,0
  (atributo = sempre o principal da classe — STR para físicas, ENE para mágicas/híbridas —
   para TODAS as 6 habilidades, incluindo Mobilidade/Controle. Revisão da decisão #36: a
   versão original pedia AGI nas habilidades de Mobilidade; o usuário pediu para remover
   essa dependência nas classes ENE-puras, então agora toda habilidade usa o atributo
   principal da própria classe, sem exceção. O requisito de AGI para ITENS de agilidade,
   CLASSES_MODERNAS_LVL400.md §5, não muda — essa revisão é só para habilidades.)

CustoDeMana(skill) = %DoMPMáximo (ver tabela de tiers abaixo) × MP(nível, ENE)
  (MP(nível, ENE) já definido em CHARACTER_SYSTEMS.md §4)

CustoDeAG(skill) = %DoAGMáximo, só para Avançado e Assinatura (seção 0)

DanoDaSkill = AtaqueBase(Física ou Mágica, conforme COMBAT_AND_ITEMS.md §1)
              × MultiplicadorDoTier
              × (1 − ReduçãoDePvP, só quando o alvo é outro jogador)

CooldownDaSkill(AGI) = CooldownBaseDoTier × max(0,5, 1 − AGI ÷ 100)
  (mesmo piso de 50% de redução do cooldown normal de ataque — CLASSES_MODERNAS_LVL400.md §4)
```

| Tier | Multiplicador de Dano | Redução de Dano em PvP | Custo de Mana (% MP máx.) | Custo de AG | Cooldown Base |
|---|---|---|---|---|---|
| Ataque Básico | 1,0× | 0% | 5% | — | 1s |
| AoE | 0,7× por alvo | 0% | 12% | — | 6s |
| Mobilidade/Controle | 0,5× (+ efeito) | 0% | 10% | — | 10s |
| Buff/Utilidade | — (sem dano) | — | 15% | — | 20s |
| Avançado | 1,3× | 25% | 18% | 30% | 15s |
| Assinatura | 1,5× | 40% | 30% | 60% | 45s |

**Toda habilidade de dano passa pelo mesmo pipeline de Shield Defense já implementado** (`CombatFormulas.ApplyDamageWithShieldDefense`) — nenhuma habilidade ignora ou "perfura" o SD. Essa é uma regra de design deliberada: se alguma habilidade um dia precisar ignorar SD, isso tem que ser uma decisão própria, não um efeito colateral.

### Teto de dano por golpe em PvP — nova regra (resolve a ressalva do build de 0 VIT)

```
DanoMáximoPorGolpeEmPvP = HPMáximoDoAlvo × 0,40
DanoAplicadoAoHP = min(DanoRestanteApósSD, DanoMáximoPorGolpeEmPvP)
```

Aplicado depois do Shield Defense, só em PvP (Chaos Castle/Castle Siege), em todo ataque e toda habilidade — não muda a fórmula de HP já aprovada (`CombatFormulas.CharacterMaxHp`, decisão #23), só limita quanto HP **atual** um único golpe pode remover do **máximo**. Isso fecha a ressalva do build de 0 VIT sem precisar inflar a fórmula de HP (o que anularia a relevância de investir em VIT para todo mundo — ver cálculo na seção 3).

### Regra anti-stunlock (PvP, toda habilidade de Mobilidade/Controle)

- Duração máxima de controle (atordoamento/lentidão forte): **1,5s**.
- Depois de sofrer controle, o personagem fica **imune a um novo controle do mesmo tipo por 3s**.
- Isso vale para as 8 classes deste documento e para qualquer habilidade de controle futura — é uma regra de combate, não uma exceção por classe.

## 3. Validação contra One-Shot Kill (nível 400)

Simulação com um atacante "extremo" (quase todo o pool de 2.077 pontos em STR, arma endgame hipotética de 150 de dano base — o catálogo de itens completo ainda não existe) contra um defensor **razoável** (não um tanque dedicado, mas com alguma distribuição de pontos e equipamento completo — Asas+Escudo somando 100 de defesa, outros 10 slots somando ~400 de defesa):

**Defensor "razoável"** (alguma VIT alocada, equipamento completo — Asas+Escudo somando 100 de defesa, outros 10 slots ~400 de defesa; HP máximo 3.354; teto de 40% = 1.342):

| Ataque | Dano antes do SD/defesa | Depois da Defesa (819) | Depois do SD (800) | Depois do teto de 40% (1.342) | Resultado |
|---|---|---|---|---|---|
| Ataque normal (sem skill) | 4.174 | 3.355 | 2.555 | **1.342** | sobra 2.012 (60%) — Sobrevive |
| Avançado (1,3×, −25% PvP) | 4.070 | 3.251 | 2.451 | **1.342** | sobra 2.012 (60%) — Sobrevive |
| Assinatura (1,5×, −40% PvP) | 3.757 | 2.938 | 2.138 | **1.342** | sobra 2.012 (60%) — Sobrevive |

**Defensor que zera VIT por escolha** (mesmo equipamento, HP máximo ~945 — bem mais frágil; teto de 40% = 378):

| Ataque | Dano antes do SD/defesa | Depois da Defesa (420) | Depois do SD (800) | Depois do teto de 40% (378) | Resultado |
|---|---|---|---|---|---|
| Ataque normal (sem skill) | 4.174 | 3.754 | 2.954 | **378** | sobra 567 (60%) — **Sobrevive** |

Com o teto de dano por golpe (seção 2), **mesmo o build de 0 VIT sobrevive a um golpe só** — a ressalva da primeira versão deste documento está resolvida. O teto garante que todo golpe único em PvP (normal ou de habilidade) para no máximo 40% do HP **máximo** do alvo, qualquer que seja a distribuição de atributos dos dois lados. A redução de PvP das habilidades mais fortes continua valendo (evita que elas "ignorem" o teto com múltiplos hits rápidos de uma vez, e mantém a fórmula de dano coerente com o PvE, onde não há teto).

## 4. Catálogo por Classe

Atributo-requisito, custo de mana e custo de AG usam as fórmulas da seção 2 (atributo = sempre o principal da classe, revisão desta seção). "Alcance/Área" segue o arquétipo de arma de cada classe (corpo a corpo = alcance curto ~2m; à distância = alcance médio ~6m), AoE = raio 3m, Buff = raio de grupo 8m, Mobilidade = deslocamento 5m. Coluna "AG" só se aplica a Avançado/Assinatura — "—" nas demais.

### Grow Lancer (corpo a corpo, STR, florete/machadinha + escudo)

| ID | Nome | Tipo | Nível | Atributo Req. | Custo MP | Custo AG | Mult. Dano | Cooldown Base | Alcance/Área | PvP |
|---|---|---|---|---|---|---|---|---|---|---|
| 101 | Golpe Rápido | Física | 1 | STR 1 | 5% | — | 1,0× | 1s | 2m | — |
| 102 | Giro de Lâminas | Física | 60 | STR 60 | 12% | — | 0,7×/alvo | 6s | raio 3m | — |
| 103 | Investida Ágil | Física + atordoa 1,5s | 120 | STR 120 | 10% | — | 0,5× | 10s | desloca 5m | regra §2 |
| 104 | Postura Defensiva | Buff: **+30% defesa física própria, 15s** | 180 | STR 180 | 15% | — | — | 20s | pessoal | — |
| 105 | Combo de Três Golpes | Física | 250 | STR 250 | 18% | 30% | 1,3× | 15s | 2m | −25% |
| 106 | Dança das Lâminas | Física | 350 | STR 350 | 30% | 60% | 1,5× | 45s | 2m | −40% |

### Rune Mage (battle mage, ENE, maça rúnica + escudo)

| ID | Nome | Tipo | Nível | Atributo Req. | Custo MP | Custo AG | Mult. Dano | Cooldown Base | Alcance/Área | PvP |
|---|---|---|---|---|---|---|---|---|---|---|
| 201 | Impacto Rúnico | Mágica | 1 | ENE 1 | 5% | — | 1,0× | 1s | 2m | — |
| 202 | Explosão de Runas | Mágica | 60 | ENE 60 | 12% | — | 0,7×/alvo | 6s | raio 3m | — |
| 203 | Passo Arcano | Mágica (teleporte curto) | 120 | ENE 120 | 10% | — | 0,5× | 10s | desloca 5m | regra §2 |
| 204 | Escudo Rúnico | Buff: **+50% do Shield Defense máximo atual, 15s** | 180 | ENE 180 | 15% | — | — | 20s | pessoal | — |
| 205 | Maça Imbuída | Mágica | 250 | ENE 250 | 18% | 30% | 1,3× | 15s | 2m | −25% |
| 206 | Fúria das Runas | Mágica | 350 | ENE 350 | 30% | 60% | 1,5× | 45s | 2m | −40% |

`Escudo Rúnico` soma um bônus temporário ao `ArenaShieldDefense` (não substitui o cálculo normal de Asas+Escudo) — reforça a identidade de "battle mage" do Rune Mage.

### Slayer (dano físico rápido, STR/AGI)

| ID | Nome | Tipo | Nível | Atributo Req. | Custo MP | Custo AG | Mult. Dano | Cooldown Base | Alcance/Área | PvP |
|---|---|---|---|---|---|---|---|---|---|---|
| 301 | Corte Veloz | Física | 1 | STR 1 | 5% | — | 1,0× | 1s | 2m | — |
| 302 | Lâmina Giratória | Física | 60 | STR 60 | 12% | — | 0,7×/alvo | 6s | raio 3m | — |
| 303 | Avanço Fulminante | Física (gap-closer) | 120 | STR 120 | 10% | — | 0,5× | 10s | desloca 5m | regra §2 |
| 304 | Fúria de Combate | Buff: **−20% no cooldown de ataque normal, 15s** | 180 | STR 180 | 15% | — | — | 20s | pessoal | — |
| 305 | Sequência Mortal | Física | 250 | STR 250 | 18% | 30% | 1,3× | 15s | 2m | −25% |
| 306 | Execução do Caçador | Física | 350 | STR 350 | 30% | 60% | 1,5× | 45s | 2m | −40% |

### Gun Crusher (atirador elemental, ENE/STR híbrido, arma de fogo mágica)

| ID | Nome | Tipo | Nível | Atributo Req. | Custo MP | Custo AG | Mult. Dano | Cooldown Base | Alcance/Área | PvP |
|---|---|---|---|---|---|---|---|---|---|---|
| 401 | Tiro Certeiro | Mágica | 1 | ENE 1 | 5% | — | 1,0× | 1s | 6m | — |
| 402 | Rajada Explosiva | Mágica | 60 | ENE 60 | 12% | — | 0,7×/alvo | 6s | raio 3m | — |
| 403 | Salto Tático | Mágica (recuo + distância) | 120 | ENE 120 | 10% | — | 0,5× | 10s | desloca 5m | regra §2 |
| 404 | Mira Calibrada | Buff: **+15% taxa de acerto, 15s** | 180 | ENE 180 | 15% | — | — | 20s | pessoal | — |
| 405 | Tiro Perfurante | Mágica | 250 | ENE 250 | 18% | 30% | 1,3× | 15s | 6m | −25% |
| 406 | Chuva de Plasma | Mágica | 350 | ENE 350 | 30% | 60% | 1,5× | 45s | raio 3m | −40% |

`Chuva de Plasma` é de área (raio 3m), não single-target como as outras Assinaturas — reforça a identidade de "único atirador à distância" do roster (`CLASSES_MODERNAS_LVL400.md` §1).

### White Wizard (mago de luz, ENE, cajado/grimório)

| ID | Nome | Tipo | Nível | Atributo Req. | Custo MP | Custo AG | Mult. Dano | Cooldown Base | Alcance/Área | PvP |
|---|---|---|---|---|---|---|---|---|---|---|
| 501 | Raio de Luz | Mágica | 1 | ENE 1 | 5% | — | 1,0× | 1s | 6m | — |
| 502 | Pilar Sagrado | Mágica | 60 | ENE 60 | 12% | — | 0,7×/alvo | 6s | raio 3m | — |
| 503 | Passo Celestial | Mágica (teleporte curto) | 120 | ENE 120 | 10% | — | 0,5× | 10s | desloca 5m | regra §2 |
| 504 | Bênção da Luz | Buff: **cura instantânea de 15% do HP máximo de cada aliado no raio** (não é duração, é efeito único) | 180 | ENE 180 | 15% | — | — | 20s | raio 8m | — |
| 505 | Lança de Luz | Mágica | 250 | ENE 250 | 18% | 30% | 1,3× | 15s | 6m | −25% |
| 506 | Juízo Divino | Mágica | 350 | ENE 350 | 30% | 60% | 1,5× | 45s | 6m | −40% |

### Illusion Knight (híbrido furtivo, corpo a corpo versátil)

| ID | Nome | Tipo | Nível | Atributo Req. | Custo MP | Custo AG | Mult. Dano | Cooldown Base | Alcance/Área | PvP |
|---|---|---|---|---|---|---|---|---|---|---|
| 601 | Corte Ilusório | Física | 1 | STR 1 | 5% | — | 1,0× | 1s | 2m | — |
| 602 | Névoa Cortante | Física | 60 | STR 60 | 12% | — | 0,7×/alvo | 6s | raio 3m | — |
| 603 | Clone Evasivo | Física (confunde + evasão) | 120 | STR 120 | 10% | — | 0,5× | 10s | desloca 5m | regra §2 |
| 604 | Máscara da Ilusão | Buff: **+20% chance de esquiva, 15s** | 180 | STR 180 | 15% | — | — | 20s | pessoal | — |
| 605 | Golpe Espelhado | Física | 250 | STR 250 | 18% | 30% | 1,3× | 15s | 2m | −25% |
| 606 | Dança dos Espelhos | Física | 350 | STR 350 | 30% | 60% | 1,5× | 45s | 2m | −40% |

### Alchemist (suporte/controle, ENE, bastão + elixir)

| ID | Nome | Tipo | Nível | Atributo Req. | Custo MP | Custo AG | Mult. Dano | Cooldown Base | Alcance/Área | PvP |
|---|---|---|---|---|---|---|---|---|---|---|
| 701 | Arremesso de Elixir | Mágica | 1 | ENE 1 | 5% | — | 1,0× | 1s | 6m | — |
| 702 | Nuvem Tóxica | Mágica (debuff de área) | 60 | ENE 60 | 12% | — | 0,7×/alvo | 6s | raio 3m | — |
| 703 | Fuga Alquímica | Mágica (recuo + lentidão) | 120 | ENE 120 | 10% | — | 0,5× | 10s | desloca 5m | regra §2 |
| 704 | Elixir de Potência | Buff: **+15% dano de todos os aliados no raio, 15s** | 180 | ENE 180 | 15% | — | — | 20s | raio 8m | — |
| 705 | Explosão Instável | Mágica | 250 | ENE 250 | 18% | 30% | 1,3× | 15s | raio 3m | −25% |
| 706 | Transmutação Caótica | Mágica | 350 | ENE 350 | 30% | 60% | 1,5× | 45s | raio 3m | −40% |

### Lemuria (suporte de grupo / dano mágico, Orbe)

| ID | Nome | Tipo | Nível | Atributo Req. | Custo MP | Custo AG | Mult. Dano | Cooldown Base | Alcance/Área | PvP |
|---|---|---|---|---|---|---|---|---|---|---|
| 801 | Esfera Arcana | Mágica | 1 | ENE 1 | 5% | — | 1,0× | 1s | 6m | — |
| 802 | Tempestade de Esferas | Mágica | 60 | ENE 60 | 12% | — | 0,7×/alvo | 6s | raio 3m | — |
| 803 | Deslocamento Etéreo | Mágica (teleporte curto) | 120 | ENE 120 | 10% | — | 0,5× | 10s | desloca 5m | regra §2 |
| 804 | Vínculo de Lemuria | Buff: **+20% dano de todos os aliados no raio, 15s** | 180 | ENE 180 | 15% | — | — | 20s | raio 8m | — |
| 805 | Orbe Perfurante | Mágica | 250 | ENE 250 | 18% | 30% | 1,3× | 15s | 6m | −25% |
| 806 | Convergência Arcana | Mágica | 350 | ENE 350 | 30% | 60% | 1,5× | 45s | raio 3m | −40% |

`Vínculo de Lemuria` (+20%) é levemente mais forte que o `Elixir de Potência` do Alchemist (+15%) — reforça que o buff de dano em grupo é a mecânica central dela (`CLASSES_MODERNAS_LVL400.md` §1), não só mais uma habilidade de utilidade.

## 5. Pontos de Atenção para Revisão (atualizado após a 2ª rodada)

1. ~~Ressalva do one-shot kill (build de 0 VIT)~~ — **resolvida** com o teto de dano por golpe em PvP (seção 2/3).
2. ~~AG ainda não decidido~~ — **decidido** (seção 0): ganho por combate, gasto só em Avançado/Assinatura.
3. ~~Requisito de AGI nas habilidades de Mobilidade~~ — **removido**: toda habilidade usa o atributo principal da própria classe (seção 2).
4. ~~Números exatos dos Buffs~~ — **definidos** nas tabelas da seção 4.
5. O teto de dano por golpe (40% do HP máximo) é um número de partida, não testado em jogo real — pode precisar de ajuste fino quando houver combate PvP real entre jogadores.
6. Os números de AG (ganho +2/+1, custo 30%/60%) também são ponto de partida — não há precedente testado, já que o AG é 100% novo nesta decisão.
7. **Nada disso está implementado em `.cs` ainda** — IDs, nomes e números podem ser ajustados livremente nesta fase sem custo de retrabalho de código.

## Histórico

| Data | Alteração |
|---|---|
| 2026-11-28 | Documento criado (decisão #36): catálogo completo de 6 habilidades para cada uma das 8 classes modernas (48 habilidades), calibrado contra one-shot kill no nível 400 com SD e redução de dano em PvP. |
| 2026-11-28 | Decisão #37 aprovada: Ability Gauge decidido e integrado às habilidades Avançado/Assinatura; requisito de atributo de Mobilidade trocado de AGI fixo para o atributo principal de cada classe; teto de dano por golpe em PvP (40% do HP máximo) adicionado, resolvendo a ressalva do build de 0 VIT; números exatos de efeito/duração definidos para todos os 8 Buffs. Ainda só design, sem código. |
