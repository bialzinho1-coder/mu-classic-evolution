# Classes "Modernas" Adaptadas ao Level 400 (Aprovado)

> ✅ Aprovado (decisão #34 em [`DECISIONS.md`](DECISIONS.md)). Este documento **não extrai nem copia** nenhum arquivo, asset ou dado de nenhum cliente de MU Online comercial/instalado — é design 100% autoral do projeto, usando apenas nomes de classe, arquétipos de arma e conceito geral de papel de combate como referência pública (mesmo padrão já usado em [`CLASSES.md`](CLASSES.md), decisão #13), adaptados do zero para o nosso sistema de **nível 400 sem reset, sem Master Level, sem 4ª/5ª evolução e sem sistemas pós-400** (Pentagrama, Ruud, etc. — fora de escopo).
>
> As 7 classes abaixo **já fazem parte** do roster de 15 classes aprovado em `CLASSES.md`/decisão #13, com atributos base e pontos por nível já definidos em [`CHARACTER_SYSTEMS.md`](CHARACTER_SYSTEMS.md). Este documento adiciona a camada que faltava: **identidade de combate** (papel tático, estilo, arma característica, mecânica central), **validação de balanceamento** para o teto de nível 400, e duas mecânicas novas (SD e Velocidade de Ataque) pedidas para fechar o pacote.

## 0. Nota sobre "Lemuria"

Pesquisa confirmou que **Lemuria é um personagem real**, adicionado na Season 17 do MU Online oficial (junto com o White Wizard), **mas não é uma das 15 classes já aprovadas** no roster deste projeto (decisão #13/#6). Incluí-la seria reabrir uma decisão já fechada (decisão #6: "15 classes, não 16"). Por isso ela **fica de fora** deste pacote. Se você quiser incluí-la no futuro, isso precisa de uma decisão própria revisando #6 — não faço essa escolha sozinho. As fontes encontradas sobre ela também eram fracas (um único fan-wiki, nomes de evolução prováveis mas não confirmados por fonte oficial), então mesmo que decidam incluí-la, precisaria de mais pesquisa antes.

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

As descrições acima são escritas do zero para este projeto; servem de guia de identidade para futuras habilidades e itens — não são tradução de texto de nenhum jogo.

## 2. Validação de Balanceamento (Nível 400, sem Reset)

Pool total de pontos de atributo disponível no nível 400 (`CHARACTER_SYSTEMS.md` §3):

```
PontosTotais(400) = SomaAtributosBase(nível 1) + 399 × PontosPorNível
```

Todas as 7 classes deste pacote usam 5 pontos/nível e somam **82 pontos base** no nível 1 — portanto todas chegam a **exatamente 2.077 pontos totais** no nível 400. Confirmado: o balanceamento por pool de pontos já está consistente entre as 7 classes (nenhuma delas tem vantagem ou desvantagem de "pontos totais" sobre as outras; a diferença está só em como cada uma distribui o ponto inicial — ENE-pesada, AGI-pesada, etc. — refletindo a identidade da tabela acima).

### Risco de "one-shot kill" encontrado

Simulando um build extremo (hipotético, não recomendado a nenhum jogador) — um atacante que despeja praticamente todo o pool em STR contra um alvo que despeja tudo em VIT — a fórmula atual de dano físico (`COMBAT_AND_ITEMS.md` §1) chega perto de **50-60% do HP do alvo em um único golpe**, e contra um alvo com distribuição de atributos mais equilibrada (não um tank dedicado), o dano estimado **ultrapassa o HP total** — ou seja, o sistema de combate atual, sozinho, não impede one-shot kill no topo do nível 400. Isso confirma a preocupação do pedido e motiva a adição abaixo (SD).

## 3. Shield Defense (SD) — mecânica nova

O MU clássico sempre teve SD (barreira de dano das Asas/Escudo, absorvida antes do HP). O projeto ainda não tinha isso implementado — acrescentando agora, de forma simples, exatamente para resolver o risco de one-shot kill encontrado acima.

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

## 4. Velocidade de Ataque — mecânica nova

Hoje o combate é por requisição manual (`AttackMonsterRequest`/`AttackPlayerRequest`/`AttackInSiegeRequest`), sem nenhum controle de cadência — um cliente modificado poderia disparar ataques sem limite. Isso também não existia no projeto ainda.

```
CooldownDeAtaque(AGI) = max(300ms, 1000ms − AGI × 1,5)
```

- Servidor deve rejeitar um novo pedido de ataque do mesmo personagem antes do cooldown terminar (**pendência de implementação** — ainda não está no `CombatService`/`SiegeService`; hoje nada impede ataques consecutivos instantâneos).
- Personagens AGI-altos (Slayer, Grow Lancer, Gun Crusher) atacam mais rápido, reforçando a identidade de "dano sustentado rápido" da tabela da seção 1.
- Piso de 300ms evita que um personagem puramente AGI vire uma metralhadora sem limite — outra salvaguarda contra dano absurdo por segundo.

## 5. Requisitos de Atributo para Equipamentos (curva, não catálogo item-a-item)

O catálogo completo de itens por classe continua pendente (`COMBAT_AND_ITEMS.md`, "Dano base de arma/habilidade por classe"). Para já deixar uma régua consistente para quando esse catálogo for criado:

```
RequisitoDeAtributo(tierDoItem, nívelDoItem) = nívelDoItem × 1,2 × fatorDoTier

fatorDoTier: Tier 1 = 1,0 · Tier 2 = 1,3 · Tier 3 = 1,6 · Tier 4 = 2,0 · Tier 5 = 2,5
(mesmos 5 tiers de WORLD_CONTENT.md)
```

O atributo relevante (STR para armas físicas, ENE para mágicas/híbridas, AGI para itens de agilidade) segue o arquétipo da Seção 1 de cada classe. Um item Tier 5 de nível 380, por exemplo, pediria `380 × 1,2 × 2,5 ≈ 1.140` pontos no atributo relevante — bem dentro do pool de 2.077 pontos totais de nível 400, mesmo sem dedicar 100% dos pontos a esse atributo.

## 6. Próximos Arquivos a Criar/Adaptar

Nenhum deles vem de extração de binário — tudo é implementação nova em cima deste design:

1. `Server/.../Persistence/CombatFormulas.cs` — adicionar `MaxShieldDefense`, `ApplyDamageWithShieldDefense`, `AttackCooldownMs`.
2. `Server/.../Persistence/Character.cs` — campo `CurrentShieldDefense` (+ regeneração, quando o tique de regeneração existir).
3. `Server/.../Host/CombatService.cs` / `SiegeService.cs` — aplicar o cooldown de ataque e o SD antes de descontar HP.
4. `Documentation/COMBAT_AND_ITEMS.md` — referenciar SD e Velocidade de Ataque como sistemas aprovados (ligar para este documento).
5. Futuro catálogo de itens por classe (`ItemCatalog.cs`) — usar a curva da Seção 5 como base ao criar os itens de arma/armadura específicos de cada uma das 7 classes.

## 7. Escopo do REA/Ghidra daqui para frente

Confirmado com o usuário: REA/Ghidra só serão usados contra **binários do próprio projeto** (ex.: `MuClassicEvolution.Server.Host.exe`, já testado com sucesso) para validar rotinas e integrações internas — nunca contra o cliente comercial do MU Online instalado na máquina, nem para extrair ou adaptar assets/dados de terceiros.

## Fontes (conceito público, não dados de jogo)

- Webzen, guias oficiais do MU Online (`muonline.webzen.com/en/gameinfo/guide/`): Grow Lancer (armas/escudos), Gun Crusher (armas de fogo mágicas, Dark Plasma/Ice Break), Slayer (atributos base, skills compartilhadas com Dark Knight), White Wizard (cajado/grimório, magia de Luz), Alchemist (bastão/elixir, skills de alquimia).
- Patch notes oficiais do Rune Mage (Webzen) — confirma a Maça Rúnica como arma e o atributo "Magic Power".
- Pesquisa adicional sobre "Lemuria" (fan-wiki, fonte única e fraca) — usada só para decidir **não incluir** a classe agora, não para desenhar nada sobre ela.

## Histórico

| Data | Alteração |
|---|---|
| 2026-11-28 | Documento criado (decisão #34): identidade de combate das 7 classes modernas já aprovadas, validação de balanceamento no nível 400, adição das mecânicas de SD e Velocidade de Ataque, curva de requisito de equipamento, e confirmação do escopo de uso do REA/Ghidra. |
