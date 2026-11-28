# Classes "Modernas" Adaptadas ao Level 400 (Aprovado)

> ✅ Aprovado (decisão #34 em [`DECISIONS.md`](DECISIONS.md)). Este documento **não extrai nem copia** nenhum arquivo, asset ou dado de nenhum cliente de MU Online comercial/instalado — é design 100% autoral do projeto, usando apenas nomes de classe, arquétipos de arma e conceito geral de papel de combate como referência pública (mesmo padrão já usado em [`CLASSES.md`](CLASSES.md), decisão #13), adaptados do zero para o nosso sistema de **nível 400 sem reset, sem Master Level, sem 4ª/5ª evolução e sem sistemas pós-400** (Pentagrama, Ruud, etc. — fora de escopo).
>
> As 7 classes abaixo **já fazem parte** do roster de 15 classes aprovado em `CLASSES.md`/decisão #13, com atributos base e pontos por nível já definidos em [`CHARACTER_SYSTEMS.md`](CHARACTER_SYSTEMS.md). Este documento adiciona a camada que faltava: **identidade de combate** (papel tático, estilo, arma característica, mecânica central), **validação de balanceamento** para o teto de nível 400, e duas mecânicas novas (SD e Velocidade de Ataque) pedidas para fechar o pacote.

## 0. Atualização: "Lemuria" incluída (decisão #35)

Na decisão #34 este documento tinha deixado Lemuria de fora por reabrir a decisão #6. O usuário pediu explicitamente para incluí-la, então a decisão #35 revisou #6 pela segunda vez (15→16 classes) e Lemuria entrou no roster (`CLASSES.md`). Pesquisa adicional (múltiplas fontes de fã independentes, concordando entre si) confirmou a linha de evolução **Lemuria → War Mage → Arch Mage**, arma **Orbe**, magia em forma de esfera, com um buff de grupo de suporte. Fontes ainda mais fracas que as outras 15 classes — só confirmada no "Speed Server" (evento limitado da Season 17), nunca no jogo principal — e nenhuma página oficial da Webzen lista a árvore completa de evolução. Entra mesmo assim, com essa ressalva documentada.

## 1. Identidade de Combate por Classe

| Classe | Papel Tático | Estilo de Combate | Arma Característica | Mecânica Central |
|---|---|---|---|---|
| **Grow Lancer** | Duelista ágil / flanco | Corpo a corpo rápido, troca de golpes curtos, boa mobilidade | Armas leves de uma mão (adaga, florete, machadinha) + escudo | Alterna ataques rápidos de baixo dano com janelas de contra-ataque; escudo dá sobrevivência sem perder velocidade |
| **Rune Mage** (→ Rune Wizard → Rune Spell Master) | Mago de linha de frente | Conjurador corpo a corpo, fica mais perto do alvo que os outros magos | Maça rúnica + escudo | Combina dano mágico de ENE com a defesa extra do escudo — "battle mage", não um conjurador frágil de longa distância |
| **Slayer** (→ Royal Slayer → Master Slayer) | Dano físico sustentado | Combos rápidos de golpes múltiplos, maior ênfase em agilidade que os outros guerreiros | Armas de corte rápidas, compartilha parte do repertório do Dark Knight | A classe física mais rápida do roster (maior AGI entre os guerreiros); troca um pouco de força bruta por velocidade/acerto |
| **Gun Crusher** (→ Gun Breaker → Master Gun Breaker) | Dano à distância elemental | Ataques à distância que combinam força física com elementos (fogo/gelo) | Armas de fogo mágicas | Único atirador à distância do roster — kita e aplica dano elemental alternado, em vez de bater corpo a corpo |
| **White Wizard** (→ Light Master → Shine Wizard) | Mago ofensivo/suporte de luz | Espelho temático do Dark Wizard, magia de "Luz" em vez de trevas | Cajado ou grimório | Alto dano mágico e baixa defesa física — glass cannon mágico, com algumas habilidades de utilidade/controle |
| **Illusion Knight** (→ Mirage Knight → Illusion Master) | Híbrido furtivo | Combate físico equilibrado com truques/ilusões (feintas, clones visuais) | Armas de corte ou perfurantes versáteis | Estatísticas mais equilibradas do roster (STR/AGI/ENE próximos) — flexível, sem pico claro de dano, mas difícil de prever |
| **Alchemist** | Suporte mágico/controle | Conjurador com foco em efeitos alternativos (debuffs, armadilhas, "criaturas" convocadas) em vez de dano puro | Bastão + elixir | Classe de suporte: menos dano direto, mais controle de combate e utilidade (buffs/debuffs, uma invocação simples) |
| **Lemuria** (→ War Mage → Arch Mage) | Suporte de grupo / dano mágico | Conjuradora de longo alcance com magia em esferas, parecida com uma "Fairy Elf ofensiva" | Orbe | Buff de grupo (bônus de dano a aliados próximos) somado a dano mágico — a única classe do roster com um buff de grupo como parte central da identidade |

As descrições acima são escritas do zero para este projeto; servem de guia de identidade para futuras habilidades e itens — não são tradução de texto de nenhum jogo.

**Catálogo completo de habilidades (decisão #36):** 6 habilidades por classe, com fórmulas de dano/custo/cooldown e validação contra one-shot kill, em [`SKILLS_CLASSES_MODERNAS_LVL400.md`](SKILLS_CLASSES_MODERNAS_LVL400.md).

## 2. Validação de Balanceamento (Nível 400, sem Reset)

Pool total de pontos de atributo disponível no nível 400 (`CHARACTER_SYSTEMS.md` §3):

```
PontosTotais(400) = SomaAtributosBase(nível 1) + 399 × PontosPorNível
```

Todas as 8 classes deste pacote (as 7 originais + Lemuria, decisão #35) usam 5 pontos/nível e somam **82 pontos base** no nível 1 — portanto todas chegam a **exatamente 2.077 pontos totais** no nível 400. Confirmado: o balanceamento por pool de pontos já está consistente entre as 8 classes (nenhuma delas tem vantagem ou desvantagem de "pontos totais" sobre as outras; a diferença está só em como cada uma distribui o ponto inicial — ENE-pesada, AGI-pesada, etc. — refletindo a identidade da tabela acima).

### Risco de "one-shot kill" encontrado

Simulando um build extremo (hipotético, não recomendado a nenhum jogador) — um atacante que despeja praticamente todo o pool em STR contra um alvo que despeja tudo em VIT — a fórmula atual de dano físico (`COMBAT_AND_ITEMS.md` §1) chega perto de **50-60% do HP do alvo em um único golpe**, e contra um alvo com distribuição de atributos mais equilibrada (não um tank dedicado), o dano estimado **ultrapassa o HP total** — ou seja, o sistema de combate atual, sozinho, não impede one-shot kill no topo do nível 400. Isso confirma a preocupação do pedido e motiva a adição abaixo (SD).

## 3. Shield Defense (SD) — ✅ implementado (decisão #35)

O MU clássico sempre teve SD (barreira de dano das Asas/Escudo, absorvida antes do HP). Implementado em `CombatFormulas.MaxShieldDefense`/`ApplyDamageWithShieldDefense`, aplicado no Chaos Castle (`EventService`) e no Castle Siege (`SiegeService`) via `EventSession.ArenaShieldDefense` — os dois únicos contextos com HP de PvP real hoje.

```
SDMáximo = (DefesaDaAsa + DefesaDoEscudo) × 8

Ao receber dano:
  AbsorvidoPeloSD = min(DanoFinal, SDAtual)
  DanoQueSobraParaOHP = DanoFinal − AbsorvidoPeloSD
  SDAtual -= AbsorvidoPeloSD

Regeneração de SD fora de combate: mesma regra de regeneração de MP (pendência de implementação — ainda não há tique de regeneração no servidor).
```

- Só personagens com Asas e/ou Escudo equipados têm SD — reforça a identidade das classes com escudo (Grow Lancer, Rune Mage) e de quem investe em Asas.
- Isso não elimina builds de dano alto, mas garante que **nenhum golpe único zera um personagem com equipamento razoável** — o SD precisa ser estourado primeiro.
- Valor do multiplicador (×8) é um ponto de partida de balanceamento, não um número historicamente verificado — sujeito a ajuste quando houver testes reais de combate PvP.

## 4. Velocidade de Ataque — ✅ implementado (decisão #35)

```
CooldownDeAtaque(AGI) = max(300ms, 1000ms − AGI × 1,5)
```

Implementado via `AttackCooldownRegistry` (novo, estado em memória por personagem), chamado em `CombatService.AttackMonsterAsync`, `EventService.AttackPlayerAsync` e `SiegeService.AttackInSiegeAsync` — rejeita um novo pedido de ataque antes do cooldown terminar.

- Personagens AGI-altos (Slayer, Grow Lancer, Gun Crusher) atacam mais rápido, reforçando a identidade de "dano sustentado rápido" da tabela da seção 1.
- Piso de 300ms evita que um personagem puramente AGI vire uma metralhadora sem limite — outra salvaguarda contra dano absurdo por segundo.

## 5. Requisitos de Atributo para Equipamentos — ✅ régua implementada, catálogo exemplo criado (decisão #35)

Um item por classe (8 armas + Asas + Escudo de exemplo) foi adicionado a `ItemCatalog.cs` (templates 7-16), usando `AttributeType`/`RequiredAttributeAmount` no `ItemTemplate` e validado em `ItemService.EquipItemAsync`. O catálogo completo (os 12 slots inteiros, múltiplos tiers) continua pendente (`COMBAT_AND_ITEMS.md`, "Dano base de arma/habilidade por classe") — os itens criados agora são nível 10, tier 1, só para validar a régua abaixo de ponta a ponta:

```
RequisitoDeAtributo(tierDoItem, nívelDoItem) = nívelDoItem × 1,2 × fatorDoTier

fatorDoTier: Tier 1 = 1,0 · Tier 2 = 1,3 · Tier 3 = 1,6 · Tier 4 = 2,0 · Tier 5 = 2,5
(mesmos 5 tiers de WORLD_CONTENT.md)
```

O atributo relevante (STR para armas físicas, ENE para mágicas/híbridas, AGI para itens de agilidade) segue o arquétipo da Seção 1 de cada classe. Um item Tier 5 de nível 380, por exemplo, pediria `380 × 1,2 × 2,5 ≈ 1.140` pontos no atributo relevante — bem dentro do pool de 2.077 pontos totais de nível 400, mesmo sem dedicar 100% dos pontos a esse atributo.

## 6. Implementação (decisão #35 — concluída)

Nenhum arquivo vem de extração de binário — tudo é implementação nova em cima deste design, testada de ponta a ponta:

1. `Server/.../Persistence/CombatFormulas.cs` — `MaxShieldDefense`, `ApplyDamageWithShieldDefense`, `AttackCooldownMs`. ✅
2. `Server/.../Host/EventSessionRegistry.cs` — campo `EventSession.ArenaShieldDefense` (SD vive na sessão de evento efêmera, igual ao `ArenaHp`, não no `Character` persistido — HP/SD de PvP só existem dentro de Chaos Castle/Castle Siege hoje). ✅
3. `Server/.../Host/AttackCooldownRegistry.cs` (novo) — cooldown em memória por personagem. ✅
4. `Server/.../Host/CombatService.cs`, `EventService.cs`, `SiegeService.cs` — aplicam o cooldown de ataque e o SD antes de descontar HP. ✅
5. `Server/.../Persistence/ItemCatalog.cs` — `AttributeType` + `RequiredAttribute`/`RequiredAttributeAmount` no `ItemTemplate`; 8 armas (uma por classe deste documento) + Asas + Escudo de exemplo (templates 7-16). ✅
6. `Server/.../Host/ItemService.cs` — valida o requisito de atributo ao equipar. ✅
7. `Documentation/COMBAT_AND_ITEMS.md`, `CHARACTER_SYSTEMS.md` — referenciam SD e Velocidade de Ataque como sistemas implementados. ✅

Pendente para depois: regeneração de SD fora de combate, catálogo completo de 12 slots × múltiplos tiers, e Ability Gauge.

## 7. Escopo do REA/Ghidra daqui para frente

Confirmado com o usuário: REA/Ghidra só serão usados contra **binários do próprio projeto** (ex.: `MuClassicEvolution.Server.Host.exe`, já testado com sucesso) para validar rotinas e integrações internas — nunca contra o cliente comercial do MU Online instalado na máquina, nem para extrair ou adaptar assets/dados de terceiros.

## Fontes (conceito público, não dados de jogo)

- Webzen, guias oficiais do MU Online (`muonline.webzen.com/en/gameinfo/guide/`): Grow Lancer (armas/escudos), Gun Crusher (armas de fogo mágicas, Dark Plasma/Ice Break), Slayer (atributos base, skills compartilhadas com Dark Knight), White Wizard (cajado/grimório, magia de Luz), Alchemist (bastão/elixir, skills de alquimia).
- Patch notes oficiais do Rune Mage (Webzen) — confirma a Maça Rúnica como arma e o atributo "Magic Power".
- Pesquisa adicional sobre "Lemuria" (múltiplas fontes de fã independentes, concordando na linha de evolução War Mage → Arch Mage e na arma Orbe) — usada para incluir a classe na decisão #35.

## Histórico

| Data | Alteração |
|---|---|
| 2026-11-28 | Documento criado (decisão #34): identidade de combate das 7 classes modernas já aprovadas, validação de balanceamento no nível 400, adição das mecânicas de SD e Velocidade de Ataque, curva de requisito de equipamento, e confirmação do escopo de uso do REA/Ghidra. |
| 2026-11-28 | Decisão #35 aprovada: Lemuria incluída como 16ª classe (identidade + atributos); SD, Velocidade de Ataque e os 9 itens de exemplo (8 armas + Asas + Escudo) implementados em código e testados de ponta a ponta. |
