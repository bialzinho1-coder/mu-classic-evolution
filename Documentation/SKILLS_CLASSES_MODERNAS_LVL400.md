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
| Avançado | 1,1× (era 1,3×) | 40% (era 25%) | 18% | 30% | 15s |
| Assinatura | 1,15× (era 1,5×) | 50% (era 40%) | 30% | 60% | 45s |

**Retunado na decisão #39** (pedido do usuário, depois de `EQUIPAMENTOS_CLASSES_MODERNAS_LVL400.md` §3 mostrar que os números antigos só sobreviviam por causa do teto de 40%, não por si sós). Com os valores novos, o cenário extremo completo (arma Endgame `+15` + buff de aliado + Assinatura) fica **logo abaixo** do teto em vez de mais do dobro acima dele — ver recálculo na seção 3.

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
| Ataque normal (sem skill) | 4.174 | 3.355 | 2.555 | **1.342** (capado) | sobra 2.012 (60%) — Sobrevive |
| Avançado (1,1×, −40% PvP) | 2.755 | 1.936 | 1.136 | 1.136 (não precisou do teto) | sobra 2.218 (66%) — Sobrevive |
| Assinatura (1,15×, −50% PvP) | 2.400 | 1.581 | 781 | 781 (não precisou do teto) | sobra 2.573 (77%) — Sobrevive |

Com os números retunados na decisão #39, **Avançado e Assinatura ficam abaixo do teto por conta própria** nesse cenário (sem precisar do corte de 40%) — só o ataque normal sem habilidade ainda esbarra no teto, porque a fórmula base de dano físico (decisão #25) por si só já é capaz disso contra um build extremo, independente de habilidades. O cenário com buff de aliado empilhado (o pior caso de verdade) está em `EQUIPAMENTOS_CLASSES_MODERNAS_LVL400.md` §3.

**Defensor que zera VIT por escolha** (mesmo equipamento, HP máximo ~945 — bem mais frágil; teto de 40% = 378):

| Ataque | Dano antes do SD/defesa | Depois da Defesa (420) | Depois do SD (800) | Depois do teto de 40% (378) | Resultado |
|---|---|---|---|---|---|
| Ataque normal (sem skill) | 4.174 | 3.754 | 2.954 | **378** (capado) | sobra 567 (60%) — **Sobrevive** |
| Assinatura (1,15×, −50% PvP) | 2.400 | 1.980 | 1.180 | **378** (capado) | sobra 567 (60%) — **Sobrevive** |

Com o teto de dano por golpe (seção 2), **mesmo o build de 0 VIT sobrevive a um golpe só** — a ressalva da primeira versão deste documento está resolvida. Para esse defensor (HP baixíssimo), o teto ainda é quem segura a situação, mesmo com os números retunados — é exatamente o papel que o teto deveria ter: rede de segurança para o caso extremo de verdade (build de 0 VIT), não freio constante de toda habilidade forte.

## 4. Catálogo por Classe

Atributo-requisito, custo de mana e custo de AG usam as fórmulas da seção 2 (atributo = sempre o principal da classe, revisão desta seção). "Alcance/Área" segue o arquétipo de arma de cada classe (corpo a corpo = alcance curto ~2m; à distância = alcance médio ~6m), AoE = raio 3m, Buff = raio de grupo 8m, Mobilidade = deslocamento 5m. Coluna "AG" só se aplica a Avançado/Assinatura — "—" nas demais.

**Nota de implementação das 8 habilidades de AoE (decisão #49):** o "raio 3m" da tabela é só identidade — sem posição real de monstro ou de personagem no modelo atual, a área virou "todo o grupo de monstros vivos do mapa" em PvE e "todos os inimigos ativos no mesmo evento" em PvP (todos no Chaos Castle, só de aliança diferente no Castle Siege). O dano continua sendo 0,7×/alvo (seção 2), calculado e capado individualmente por alvo; Mana/AG/cooldown são cobrados uma única vez por uso, não por alvo atingido.

### Grow Lancer (corpo a corpo, STR, florete/machadinha + escudo)

| ID | Nome | Tipo | Nível | Atributo Req. | Custo MP | Custo AG | Mult. Dano | Cooldown Base | Alcance/Área | PvP |
|---|---|---|---|---|---|---|---|---|---|---|
| 101 | Golpe Rápido | Física | 1 | STR 1 | 5% | — | 1,0× | 1s | 2m | — |
| 102 | Giro de Lâminas | Física | 60 | STR 60 | 12% | — | 0,7×/alvo | 6s | raio 3m | — |
| 103 | Investida Ágil | Física + atordoa 1,5s | 120 | STR 120 | 10% | — | 0,5× | 10s | desloca 5m | regra §2 |
| 104 | Postura Defensiva | Buff: **+30% defesa física própria, 15s** | 180 | STR 180 | 15% | — | — | 20s | pessoal | — |
| 105 | Combo de Três Golpes | Física | 250 | STR 250 | 18% | 30% | 1,1× | 15s | 2m | −40% |
| 106 | Dança das Lâminas | Física | 350 | STR 350 | 30% | 60% | 1,15× | 45s | 2m | −50% |

`Investida Ágil` implementada (decisão #48) como dano 0,5× (igual às demais) + atordoamento real de 1,5s no alvo em PvP (bloqueia qualquer ação do alvo — ataque, habilidade, Buff — até expirar, com a regra anti-stunlock da seção 2). O "desloca 5m" (gap-closer) continua só identidade — a movimentação em si não está implementada em código (ver nota de escopo da decisão #48).

### Rune Mage (battle mage, ENE, maça rúnica + escudo)

| ID | Nome | Tipo | Nível | Atributo Req. | Custo MP | Custo AG | Mult. Dano | Cooldown Base | Alcance/Área | PvP |
|---|---|---|---|---|---|---|---|---|---|---|
| 201 | Impacto Rúnico | Mágica | 1 | ENE 1 | 5% | — | 1,0× | 1s | 2m | — |
| 202 | Explosão de Runas | Mágica | 60 | ENE 60 | 12% | — | 0,7×/alvo | 6s | raio 3m | — |
| 203 | Passo Arcano | Mágica (teleporte curto) | 120 | ENE 120 | 10% | — | 0,5× | 10s | desloca 5m | regra §2 |
| 204 | Escudo Rúnico | Buff: **recarga instantânea de 50% do Shield Defense máximo atual** (ver nota de implementação) | 180 | ENE 180 | 15% | — | — | 20s | pessoal | — |
| 205 | Maça Imbuída | Mágica | 250 | ENE 250 | 18% | 30% | 1,1× | 15s | 2m | −40% |
| 206 | Fúria das Runas | Mágica | 350 | ENE 350 | 30% | 60% | 1,15× | 45s | 2m | −50% |

`Escudo Rúnico` soma um bônus ao `ArenaShieldDefense` (não substitui o cálculo normal de Asas+Escudo) — reforça a identidade de "battle mage" do Rune Mage. **Nota de implementação (decisão #47):** desenhado originalmente como "+50% por 15s" (um multiplicador temporário), foi implementado como uma **recarga instantânea** de 50% do SD máximo (soma até o teto, não ultrapassa) — um multiplicador de duração sobre o SD não fazia sentido prático (o SD só existe dentro de eventos com HP de arena, e um "+50%" temporário sobre um valor que já é absorvido/zerado a cada golpe não tem como se manifestar de forma observável); a recarga instantânea preserva a identidade de "battle mage" sem a ambiguidade. Mudança técnica, não de design — os 50% e o nível de desbloqueio continuam os mesmos.

### Slayer (dano físico rápido, STR/AGI)

| ID | Nome | Tipo | Nível | Atributo Req. | Custo MP | Custo AG | Mult. Dano | Cooldown Base | Alcance/Área | PvP |
|---|---|---|---|---|---|---|---|---|---|---|
| 301 | Corte Veloz | Física | 1 | STR 1 | 5% | — | 1,0× | 1s | 2m | — |
| 302 | Lâmina Giratória | Física | 60 | STR 60 | 12% | — | 0,7×/alvo | 6s | raio 3m | — |
| 303 | Avanço Fulminante | Física (gap-closer) | 120 | STR 120 | 10% | — | 0,5× | 10s | desloca 5m | regra §2 |
| 304 | Fúria de Combate | Buff: **−20% no cooldown de ataque normal, 15s** | 180 | STR 180 | 15% | — | — | 20s | pessoal | — |
| 305 | Sequência Mortal | Física | 250 | STR 250 | 18% | 30% | 1,1× | 15s | 2m | −40% |
| 306 | Execução do Caçador | Física | 350 | STR 350 | 30% | 60% | 1,15× | 45s | 2m | −50% |

### Gun Crusher (atirador elemental, ENE/STR híbrido, arma de fogo mágica)

| ID | Nome | Tipo | Nível | Atributo Req. | Custo MP | Custo AG | Mult. Dano | Cooldown Base | Alcance/Área | PvP |
|---|---|---|---|---|---|---|---|---|---|---|
| 401 | Tiro Certeiro | Mágica | 1 | ENE 1 | 5% | — | 1,0× | 1s | 6m | — |
| 402 | Rajada Explosiva | Mágica | 60 | ENE 60 | 12% | — | 0,7×/alvo | 6s | raio 3m | — |
| 403 | Salto Tático | Mágica (recuo + distância) | 120 | ENE 120 | 10% | — | 0,5× | 10s | desloca 5m | regra §2 |
| 404 | Mira Calibrada | Buff: **+15% taxa de acerto, 15s** | 180 | ENE 180 | 15% | — | — | 20s | pessoal | — |
| 405 | Tiro Perfurante | Mágica | 250 | ENE 250 | 18% | 30% | 1,1× | 15s | 6m | −40% |
| 406 | Chuva de Plasma | Mágica | 350 | ENE 350 | 30% | 60% | 1,15× | 45s | raio 3m | −50% |

`Chuva de Plasma` é de área (raio 3m), não single-target como as outras Assinaturas — reforça a identidade de "único atirador à distância" do roster (`CLASSES_MODERNAS_LVL400.md` §1).

### White Wizard (mago de luz, ENE, cajado/grimório)

| ID | Nome | Tipo | Nível | Atributo Req. | Custo MP | Custo AG | Mult. Dano | Cooldown Base | Alcance/Área | PvP |
|---|---|---|---|---|---|---|---|---|---|---|
| 501 | Raio de Luz | Mágica | 1 | ENE 1 | 5% | — | 1,0× | 1s | 6m | — |
| 502 | Pilar Sagrado | Mágica | 60 | ENE 60 | 12% | — | 0,7×/alvo | 6s | raio 3m | — |
| 503 | Passo Celestial | Mágica (teleporte curto) | 120 | ENE 120 | 10% | — | 0,5× | 10s | desloca 5m | regra §2 |
| 504 | Bênção da Luz | Buff: **cura instantânea de 15% do HP máximo de cada aliado no raio** (não é duração, é efeito único) | 180 | ENE 180 | 15% | — | — | 20s | raio 8m | — |
| 505 | Lança de Luz | Mágica | 250 | ENE 250 | 18% | 30% | 1,1× | 15s | 6m | −40% |
| 506 | Juízo Divino | Mágica | 350 | ENE 350 | 30% | 60% | 1,15× | 45s | 6m | −50% |

### Illusion Knight (híbrido furtivo, corpo a corpo versátil)

| ID | Nome | Tipo | Nível | Atributo Req. | Custo MP | Custo AG | Mult. Dano | Cooldown Base | Alcance/Área | PvP |
|---|---|---|---|---|---|---|---|---|---|---|
| 601 | Corte Ilusório | Física | 1 | STR 1 | 5% | — | 1,0× | 1s | 2m | — |
| 602 | Névoa Cortante | Física | 60 | STR 60 | 12% | — | 0,7×/alvo | 6s | raio 3m | — |
| 603 | Clone Evasivo | Física (confunde + evasão) | 120 | STR 120 | 10% | — | 0,5× | 10s | desloca 5m | regra §2 |
| 604 | Máscara da Ilusão | Buff: **+20% chance de esquiva, 15s** | 180 | STR 180 | 15% | — | — | 20s | pessoal | — |
| 605 | Golpe Espelhado | Física | 250 | STR 250 | 18% | 30% | 1,1× | 15s | 2m | −40% |
| 606 | Dança dos Espelhos | Física | 350 | STR 350 | 30% | 60% | 1,15× | 45s | 2m | −50% |

`Clone Evasivo` implementado (decisão #48) como dano 0,5× + o mesmo atordoamento de 1,5s de `Investida Ágil` (`ControlType.Stun`, compartilhado entre as duas) — "confunde" foi tratado como atordoamento porque não existe sistema de acerto/esquiva para um "confuso" ter um efeito mecânico diferente (mesma pendência da decisão #47, Buffs de acerto/esquiva). O componente "evasão" (self-buff) também não foi implementado aqui — a Illusion Knight já tem a Buff dedicada `604` para isso.

### Alchemist (suporte/controle, ENE, bastão + elixir)

| ID | Nome | Tipo | Nível | Atributo Req. | Custo MP | Custo AG | Mult. Dano | Cooldown Base | Alcance/Área | PvP |
|---|---|---|---|---|---|---|---|---|---|---|
| 701 | Arremesso de Elixir | Mágica | 1 | ENE 1 | 5% | — | 1,0× | 1s | 6m | — |
| 702 | Nuvem Tóxica | Mágica (debuff de área) | 60 | ENE 60 | 12% | — | 0,7×/alvo | 6s | raio 3m | — |
| 703 | Fuga Alquímica | Mágica (recuo + **lentidão: +50% no cooldown de ataque normal do alvo, 1,5s**) | 120 | ENE 120 | 10% | — | 0,5× | 10s | desloca 5m | regra §2 |
| 704 | Elixir de Potência | Buff: **+15% dano de todos os aliados no raio, 15s** | 180 | ENE 180 | 15% | — | — | 20s | raio 8m | — |
| 705 | Explosão Instável | Mágica | 250 | ENE 250 | 18% | 30% | 1,1× | 15s | raio 3m | −40% |
| 706 | Transmutação Caótica | Mágica | 350 | ENE 350 | 30% | 60% | 1,15× | 45s | raio 3m | −50% |

`Fuga Alquímica` implementada (decisão #48) como dano 0,5× + lentidão real no alvo (`ControlType.Slow`, aumenta o cooldown de ataque normal do alvo por 1,5s). A magnitude de **+50%** é um número novo — o design original (decisão #36/#37) só descrevia "lentidão" sem um valor; escolhido para ser um efeito notável sem ser absurdo, e documentado aqui pela primeira vez. O "recuo" (deslocamento) continua só identidade, não implementado.

### Lemuria (suporte de grupo / dano mágico, Orbe)

| ID | Nome | Tipo | Nível | Atributo Req. | Custo MP | Custo AG | Mult. Dano | Cooldown Base | Alcance/Área | PvP |
|---|---|---|---|---|---|---|---|---|---|---|
| 801 | Esfera Arcana | Mágica | 1 | ENE 1 | 5% | — | 1,0× | 1s | 6m | — |
| 802 | Tempestade de Esferas | Mágica | 60 | ENE 60 | 12% | — | 0,7×/alvo | 6s | raio 3m | — |
| 803 | Deslocamento Etéreo | Mágica (teleporte curto) | 120 | ENE 120 | 10% | — | 0,5× | 10s | desloca 5m | regra §2 |
| 804 | Vínculo de Lemuria | Buff: **+20% dano de todos os aliados no raio, 15s** | 180 | ENE 180 | 15% | — | — | 20s | raio 8m | — |
| 805 | Orbe Perfurante | Mágica | 250 | ENE 250 | 18% | 30% | 1,1× | 15s | 6m | −40% |
| 806 | Convergência Arcana | Mágica | 350 | ENE 350 | 30% | 60% | 1,15× | 45s | raio 3m | −50% |

`Vínculo de Lemuria` (+20%) é levemente mais forte que o `Elixir de Potência` do Alchemist (+15%) — reforça que o buff de dano em grupo é a mecânica central dela (`CLASSES_MODERNAS_LVL400.md` §1), não só mais uma habilidade de utilidade.

## 5. Pontos de Atenção para Revisão (atualizado após a 3ª rodada)

1. ~~Ressalva do one-shot kill (build de 0 VIT)~~ — **resolvida** com o teto de dano por golpe em PvP (seção 2/3).
2. ~~AG ainda não decidido~~ — **decidido** (seção 0): ganho por combate, gasto só em Avançado/Assinatura.
3. ~~Requisito de AGI nas habilidades de Mobilidade~~ — **removido**: toda habilidade usa o atributo principal da própria classe (seção 2).
4. ~~Números exatos dos Buffs~~ — **definidos** nas tabelas da seção 4.
5. ~~Calibração "quente" do Endgame (arma +15 + buff + Assinatura 2× acima do teto)~~ — **retunada** (decisão #39): Avançado e Assinatura reduzidos e com mais redução de PvP (ver tabela da seção 2); sem buff de aliado, ambos ficam abaixo do teto por conta própria (seção 3); com o buff mais forte do roster empilhado, fica logo abaixo do teto (`EQUIPAMENTOS_CLASSES_MODERNAS_LVL400.md` §3).
6. ~~O teto de dano por golpe (40% do HP máximo) e os números de AG (ganho +2/+1, custo 30%/60%) continuam sendo pontos de partida, não testados em combate PvP real entre jogadores~~ — **testado ao vivo** (revisão final de fase): a habilidade de tier Assinatura (custo de AG mais alto do catálogo) foi usada em PvP real contra outro jogador depois de acumular 460 AG via 230 ataques normais — rejeitada corretamente com AG=0 (`"0/456 necessário"`, batendo com os 60% calculados), e bem-sucedida com AG suficiente, com o mesmo resultado de SD+teto de 40% (258 de dano) já visto nos outros tiers.
7. ~~Nada disso está implementado em `.cs` ainda~~ — **todas as 48 habilidades implementadas** (decisões #45/#46/#47/#48/#49): todos os 6 tiers (Básico/AoE/Mobilidade-Controle/Buff/Avançado/Assinatura) já são usáveis em combate real, tanto PvE (contra monstro) quanto PvP (Chaos Castle e Castle Siege, com SD/teto de 40%/eliminação/pontuação de guilda/trava de amizade testados).
8. ~~Buffs de taxa de acerto/esquiva sem efeito mecânico~~ (decisão #47) — **implementado** (decisão #51): "Mira Calibrada" (Gun Crusher) reduz a chance de quem ataca errar o alvo, "Máscara da Ilusão" (Illusion Knight) aumenta essa chance contra quem a usou. Ver `CombatFormulas.BaseEvasionChance`/`RollsMiss`.
9. **Deslocamento das habilidades de Mobilidade não implementado** (decisão #48): "Investida Ágil", "Passo Arcano", "Avanço Fulminante", "Salto Tático", "Passo Celestial", "Clone Evasivo", "Fuga Alquímica" e "Deslocamento Etéreo" causam dano normalmente, e as 3 com efeito de controle (atordoamento/lentidão) funcionam de verdade, mas nenhuma delas de fato move o personagem no mapa — o "desloca 5m"/"teleporte curto"/"recuo" é só identidade por ora, pendente de integração com o sistema de posição (`WorldService`).
10. **Seleção de alvos de AoE simplificada para "todo o grupo"** (decisão #49): sem posição real de monstro (`MonsterTemplate` não tem X/Y) ou detecção de proximidade entre personagens, "raio 3m" virou "todos os monstros do mapa" em PvE e "todos os inimigos do evento" em PvP, em vez de uma área de verdade ao redor de um ponto. Funciona corretamente para o tamanho atual do conteúdo (poucos monstros por mapa, poucos jogadores por evento), mas pode precisar de revisão se os mapas/eventos crescerem.

## Histórico

| Data | Alteração |
|---|---|
| 2026-11-28 | Documento criado (decisão #36): catálogo completo de 6 habilidades para cada uma das 8 classes modernas (48 habilidades), calibrado contra one-shot kill no nível 400 com SD e redução de dano em PvP. |
| 2026-11-28 | Decisão #37 aprovada: Ability Gauge decidido e integrado às habilidades Avançado/Assinatura; requisito de atributo de Mobilidade trocado de AGI fixo para o atributo principal de cada classe; teto de dano por golpe em PvP (40% do HP máximo) adicionado, resolvendo a ressalva do build de 0 VIT; números exatos de efeito/duração definidos para todos os 8 Buffs. Ainda só design, sem código. |
| 2026-11-28 | Decisão #39 aprovada: Avançado (1,3×→1,1×, −25%→−40% PvP) e Assinatura (1,5×→1,15×, −40%→−50% PvP) retunados em todas as 8 classes, depois de `EQUIPAMENTOS_CLASSES_MODERNAS_LVL400.md` §3 mostrar que os números antigos só sobreviviam por causa do teto de 40%. Validação recalculada: sem buff de aliado, ambos ficam abaixo do teto por conta própria; com o buff mais forte empilhado, fica logo abaixo. Ainda só design. |
| 2026-11-28 | Decisão #47 aprovada: os 8 Buffs implementados (`ActiveBuffRegistry`, sem tick loop, sem empilhamento) e testados ao vivo com matemática exata (Postura Defensiva com expiração confirmada, Bênção da Luz com cura capada no HP máximo, Vínculo de Lemuria sem teto em PvE e com o teto de 40% de PvP soberano no Castle Siege). "Escudo Rúnico" implementado como recarga instantânea em vez do "+50%/15s" original (nota na tabela do Rune Mage) — mudança técnica, não de design. |
| 2026-11-28 | Decisão #48 aprovada: as 8 habilidades de Mobilidade/Controle implementadas (dano 0,5× + CC onde o design previa) e testadas ao vivo (atordoamento bloqueando e expirando em 1,5s, anti-stunlock recusando reaplicação do mesmo tipo entre habilidades diferentes, lentidão aumentando o cooldown de ataque com a magnitude exata confirmada). Magnitude de "lentidão" (+50%) definida agora, não especificada no design original. Deslocamento de posição explicitamente fora de escopo. |
| 2026-11-28 | Decisão #49 aprovada: as 8 habilidades de AoE implementadas — último tipo pendente, as 48 habilidades das 8 classes modernas estão todas em código agora. 1 único gasto de Mana/cooldown por uso, dano/SD/teto de 40%/AG individuais por alvo, testado ao vivo em PvE (3 monstros, 1 só uso) e PvP (Chaos Castle todos-contra-todos; Castle Siege pulando o aliado corretamente). Seleção de alvos simplificada para "todo o grupo" por falta de um sistema de posição relativa entre monstros/personagens. |
| 2026-11-28 | Decisão #51 aprovada: sistema de taxa de acerto/esquiva implementado em PvP, fechando a pendência de "Mira Calibrada"/"Máscara da Ilusão" aberta desde a decisão #47. Testado ao vivo com estatística: esquiva de 0% para ~30% com o buff de evasão, erro de ~28,6% para ~11,4% com o buff de acerto — ambos na direção esperada. |
