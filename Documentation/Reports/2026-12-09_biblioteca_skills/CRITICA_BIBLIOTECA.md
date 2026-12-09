# Crítica da biblioteca de skills de conhecimento (design e produto)

> `project-critic`, 2026-12-09. Conferência independente: eu não escrevi nenhuma skill. Só li arquivos; não alterei skill, agente, código nem documento; não rodei o jogo nem testes. A única ferramenta executada foi `python Tools/Docs/validar_skills.py` (só leitura).
>
> Régua: (1) as palavras do Diretor em `C:\tmp\skills_brief\BRIEF_COMUM.md` §2 e as frases do pedido; (2) as regras do projeto (`CLAUDE.md`, `Documentation/Skills/MODELO_DE_SKILL.md`, `MANUTENCAO.md`, decisões pelo índice); (3) o código e as pesquisas `Documentation/Research/Competitivo/01` a `05`.

## VEREDITO GERAL: REPROVADO

O conteúdo das 16 skills entregues é bom e, na amostra, verdadeiro: nenhuma das cerca de 45 citações de código e de decisão que abri estava errada, e nenhuma skill trata como aprovado um sistema que não tem decisão. Por isso, cada skill tem veredito APROVADO COM RESSALVAS.

O que reprova é a **integração**, por dois defeitos graves de regra do próprio projeto:
1. a `ip-independence` não existe, mas o catálogo, a matriz, o `EQUIPE.md`, seis agentes e o passo 5 da metodologia apontam para ela, e o validador do projeto termina com 18 erros;
2. o `VALIDACAO.md` não existe, mas o modelo exige que o teste de uso de cada skill fique registrado nele (item 9 da conferência). Por isso nenhuma das 22 skills passou pela conferência completa que o próprio modelo pede.

Os dois se resolvem sem mexer no conteúdo das skills. Com eles resolvidos e os médios abaixo avisados ao Diretor, a biblioteca fica em condição de APROVADO COM RESSALVAS.

## Veredito por skill

| Skill | Veredito | Por quê (defeitos pelo código da seção de defeitos) |
|---|---|---|
| `mmorpg-game-design` | Aprovado com ressalvas | Filtro e 16 passos fiéis e ligados ao fluxo da #135. Ressalvas: M4 (ordem dos passos 12 a 14), M5, L2; o passo 5 aponta para a skill que falta (G1) |
| `competitive-pvp` | Aprovado com ressalvas | Estado no projeto exato; achado próprio da legítima defesa recíproca está certo. Ressalvas: M1, M5 |
| `pvp-balancing` | Aprovado com ressalvas | A melhor do conjunto: pipeline do golpe conferido linha a linha, exemplo de TTK refeito por mim e certo. Ressalva: M1 |
| `combat-design` | Aprovado com ressalvas | Estado no projeto exato (Flecha de Gelo, teto 1,5 s + 3 s). Ressalvas: G1 (cita `ip-independence`); repete parte do pipeline (L6) |
| `castle-siege` | Aprovado com ressalvas | Achado certo: a seleção pega as 3 primeiras antes de tirar a aliança dona (`CastleSiegeService.cs:203-209`). Ressalva: M5 |
| `guild-territorial-warfare` | Aprovado com ressalvas | Território marcado como não aprovado; #19 tratada como pergunta. Ressalvas: M5, L5 |
| `world-bosses-events` | Aprovado com ressalvas | Boss de mundo marcado como sem decisão. Ressalva: M5 |
| `ranking-matchmaking` | Aprovado com ressalvas | Tudo marcado como não aprovado, com P-01, P-02 e P-11 como pré-condições. Ressalvas: M5, M6 (recompensa competitiva) |
| `classic-progression` | Aprovado com ressalvas | Conta de XP refeita por mim e certa (ExpNeeded(60) = 116.920). Ressalva: M3 |
| `itemization-design` | Aprovado com ressalvas | Achado certo: o dano da arma fica fora da escala 9,6. Ressalvas: M3, L1 |
| `mmorpg-economy` | Aprovado com ressalvas | Corrigiu certo uma citação errada da auditoria (`InventoryRules.cs:209,233` são de pet). Ressalva: M3 |
| `player-retention` | Aprovado com ressalvas | Achado certo: `LastLoginAt` sobrescrito impede reconstruir D1/D7/D30. Ressalva: M2 |
| `game-monetization` | Aprovado com ressalvas | "Nada existe nem está aprovado"; escala 0 a 5 marcada como Hipótese; conta do talismã refeita e certa. Ressalvas: M1, G1 |
| `live-operations` | Aprovado com ressalvas | "Nenhuma decisão trata de GM e punição" está correto. Ressalvas: M3, L4 |
| `competitive-benchmarking` | Aprovado com ressalvas | Método bom; contagem de 370 fontes (167/171/32) confere. Ressalvas: L4, G1 |
| `game-feel-juice` | Aprovado com ressalvas | Lacuna real e bem posta: o adversário não faz gesto de ataque na tela. Ressalvas: M3, G1 |
| `ip-independence` | **Não entregue** | A pasta não existe (G1) |
| Integração (catálogo, matriz, manutenção, agentes) | **Reprovado** | G1, G2 |

## O que conferi (amostras abertas por mim)

### Validador

`python Tools/Docs/validar_skills.py` → 35 skills (22 de conhecimento, 13 de procedimento); descrições somam 12.691 caracteres; **1114 de 1114 citações arquivo:linha existem**; **ERROS: 18, AVISOS: 0**. Todos os 18 são "cita skill que não existe -> ip-independence", em `combat-design`, `competitive-benchmarking` (6), `game-feel-juice` (6), `game-monetization`, `mmorpg-game-design` (3) e `ranking-matchmaking`. O validador só confere se a linha existe, não o que ela diz. Por isso abri as linhas abaixo.

### Afirmações sobre o projeto (abri o arquivo e a linha)

| Skill | Afirmação | Resultado |
|---|---|---|
| mmorpg-game-design | Combo: missão 4 "Segredo da Pedra Escura" nível 220; janela 3 s; fórmula `(F×1,5+A+E)×9,6` com comentário "conhecida da comunidade" (`QuestRules.cs:29-35,116-154`) | Confere |
| mmorpg-game-design | O Combo entra no ataque da habilidade (`SkillService.cs:181-183`); #14 revertida, #16 sem efeito, #87 aprovada (INDEX) | Confere |
| competitive-pvp | Degraus 3 h, monstro −60 s, perda 2/3/6/10%, item 20/40%, nada abaixo do nível 10 (`PkRules.cs:15-85`) | Confere |
| competitive-pvp | PK não compra (`ShopService.cs:47`); legítima defesa dada a quem apanha (`WorldPvpService.cs:91`), lida em `:160` → o agressor ganha legítima defesa se a vítima revidar | Confere; a leitura da skill está certa e foi bem posta como pergunta |
| competitive-pvp | #108 guardas e título de herói fora; #118 zona segura pela área do original (linhas `\| 108 \|` e `\| 118 \|`) | Confere |
| pvp-balancing | Taxas PvP `3×nível+Agi×k` / `2×nível+Agi×k'`, acerto `1−def/atq`, mínimo 3% (`ClassFormulas.cs:165-188`) | Confere |
| pvp-balancing | SD 90%, `MaxSd` (`VitalsRules.cs:17-31`); teto 40% depois do SD (`WorldPvpService.cs:123-125`; `CombatFormulas.cs:202-205`); recarga de habilidade com piso de 50% (`:212-213`) | Confere |
| pvp-balancing | Golpe Mortal MP 12, AG 12, dano 70, recarga 1000 (`SkillCatalog.cs:139`) | Confere |
| pvp-balancing / combat-design | `ControlEffectCatalog` só lido por teste (`CatalogIntegrityTests.cs:92`); `PvpDamageReduction` nunca lido (só declarado em `SkillCatalog.cs`) | Confere (achado novo, fora da auditoria) |
| combat-design | Flecha de Gelo: própria do projeto (`SkillCatalog.cs:165-166,172`); atordoa sem consultar o Anel de Gelo (`SkillService.cs:516-518`); 1,5 s + 3 s de imunidade (`ActiveControlRegistry.cs:16-45`) | Confere |
| castle-siege | Seleção `Take(3)` antes de excluir a aliança dona (`CastleSiegeService.cs:198-209`); pontos por `RankScore` (`:174-187`) | Confere |
| guild-territorial-warfare | `Guild.Score` (#19) nunca é escrito (busca por `.Score` no servidor: só Chaos Castle e o texto do cerco); `MaxMembers = 100` sobrando (`GuildService.cs:17`) | Confere |
| ranking-matchmaking | Placar de guerra sem limite de abate repetido (`GuildWarService.cs:145-155`); placar do Chaos Castle em memória | Confere |
| world-bosses-events | Loot reservado 15 s e chão 2 min (`GroundItemRegistry.cs:18-19`; `CombatService.cs:245-246`); invasões 00:30/01:30 a cada 4 h, 30 min (`InvasionRules.cs:18-34`) | Confere |
| classic-progression | Curva `10(L+8)(L−1)²` + termo do 256 (`CombatFormulas.cs:14-24`); ExpNeeded(60) = 116.920 (refeito); mapas 4 a 12 fechados (`MapTravelRules.cs:55`) | Confere |
| itemization-design | #25 cita sockets; `DECISIONS.md:259` deixa os valores pendentes; a arma soma sem a escala 9,6 (`CombatFormulas.cs:84-85`; `ClassFormulas.cs:22-26`) | Confere; a citação do perfil do DK está na linha errada (L1) |
| mmorpg-economy | A auditoria errou: `InventoryRules.cs:209,233` são criar e curar pet; compra em `ShopService.cs:59`, conserto em `ItemService.cs:224` | A skill está certa |
| player-retention | `LastLoginAt` sobrescrito a cada login (`LoginService.cs:28`; `Account.cs:15-17`) | Confere |
| game-monetization | Talismã hipotético: 1,04% de passar de +9 a +15; cerca de 96 peças; Σk/chance ≈ 50; Σ1/chance ≈ 13; 100 milhões de Zen (refeito) | Confere |
| live-operations | Id do item recriado no chão, no baú e na queda do PK (`ItemService.cs:125-127`; `VaultService.cs:124`; `WorldPvpService.cs:193-194`) | Confere (`ItemService.cs:107` é o começo do método, não a criação) |
| game-feel-juice | Impacto em 32% e Golpe Furioso em 0,50/1,2 (`AnimationRules.cs:15-23`); outros jogadores só param, andam, correm e morrem (`Game.Players.cs:12-16`); corte em 55% e intervalos de 0,2 s e 0,25 s (`Game.cs:51,54,61`); nenhum som | Confere |

### Afirmações sobre outros jogos (abri a seção e a bibliografia do relatório citado)

| Skill | Amostra | Resultado |
|---|---|---|
| mmorpg-game-design | UO "mais de 70%" e população "dobrou" (02 [1][4], 04 [83][84]); Lineage Classic e os portões (01 [9]); teto de 300 da Albion abandonado em 6 dias (01 [13][14]); BDO P2W (04 [54][55][56]); RuneScape (04 [61][62]); resiliência do WoW (03 [5][6]) | Tudo confere no sentido. **Sem a ressalva**: 04 [55][56][61][62] são "trecho" no relatório (M1) |
| competitive-pvp | MU S9 3 níveis e 25/50/90% (02 [29]); Tibia nível 8 (02 [18]); karma do BDO dobrado em 2017 (02 [44]); EVE 20% e autocobrança (02 [9][13]); Silkroad 2:1 "inativo" (02 [40]); L2 Correntes (02 [24][25]) | Confere. **Sem a ressalva**: 02 [25], [46], [36], [39] são "trecho" (M1) |
| pvp-balancing | Resiliência 65→72→77% (03 [5]); Battle Fatigue (03 [6]); CC 100/50/25 e Midnight (03 [3][14]); GW2 Celestial (03 [30]); Solare (03 [48]); Chaos Castle −50% (03 [37]); Yasuo 36→50% (03 [66]); spell batching 400→10 ms (03 [21]) | Confere. **Sem a ressalva**: [30], [66] e [14] são "trecho" no relatório (M1) |
| castle-siege | MU 2015 e as guildas aliadas inscritas (01 [2]); New World 80% e meta de ~60% (01 [46]); Lineage Classic (01 [9]); WAR madrugada (01 [35]) | Confere |
| game-monetization | Talismã do MU em 2009 (04 [43], lida); talismã de +10% (04 [44], trecho); Lei 15.211, art. 20 (04 [102]; §7 item 16 "para advogado"); escala 0 a 5 como Hipótese (04 [58][105][106][107]) | Confere. Value Pack do BDO citado como precedente: 04 [57] é grau C e trecho, sem ressalva (M1) |
| player-retention | UO, com a ressalva "declarações de memória"; New World (02 [61][65]); BDO KR 2023 (02 [45]); War Mode (02 [49][50]); Tibia (02 [18]) | Confere; esta skill manteve a ressalva no caso UO |
| combat-design, guild, world-bosses, ranking | Só de 1 a 3 cada: HotS [68], Albion [13][14], último golpe e contribuição (02 [26][62][64]), estátua do Solare (03 [48]) | Confere |

### Outras conferências

- **Diretriz "O PvE é o meio. O PvP é a finalidade."**: aparece em 7 skills, no catálogo e na manutenção, sempre como "diretriz, oficialização pendente". Uma exceção de tom está no M2.
- **Sistemas não aprovados**: território, fortalezas, postos (guild), caravana e recompensa por cabeça (competitive-pvp), ranking, temporada, arena, duelo, título e campeão (ranking), boss de mundo (world-bosses), monetização (game-monetization), portal (ranking/portal-publico), GM e punição (live-operations). Todos estão marcados como não aprovados, com categoria A e `decisao-estrategica`. A matriz §5 repete a lista.
- **Valores**: não achei valor de balanceamento fixado. Os números de outros jogos (meta de 60% do New World, quadros de pausa de impacto) vêm como referência ou como Hipótese "não usar como valor" (`game-feel-juice/references/fundamentos.md:64`).
- **Divergências da seção H**: tratadas como "registrar e esperar o Diretor" em pvp-balancing, combat-design, castle-siege, competitive-pvp, itemization e classic-progression. Uma frase ambígua está em L5.
- **Agentes** (`git diff -- .claude/agents`): só seções novas "Biblioteca de conhecimento" acrescentadas (155 linhas), mais `mmorpg-game-design` em `skills:` do `mu-game-designer`. Nenhum agente foi trocado, excluído ou teve a missão reescrita. A exceção dada ao `documentation-research-specialist`, de atualizar "Estado no projeto" junto com uma decisão já registrada, segue a `MANUTENCAO.md` §2.
- **Matriz × tabelas dos agentes**: coerentes. Cada "O" da matriz tem linha na tabela do agente. Os "o" que faltam nas tabelas são opcionais (scout × benchmarking, P3D × combat-design, arquiteto × mmorpg-game-design). Sobrecarga: só uma pré-carga (161 linhas no designer). Caminho morto: `ip-independence` em 6 agentes (G1).
- **Consolidação de 30 para 23** (catálogo §4): as contas fecham (19 próprias + 4 fusões + 2 absorvidas + 1 já existente = 30). As fusões se sustentam: território sem decisão vira extensão da guerra; boss de mundo sem decisão vira parte de eventos; o portal vira referência. Hoje, porém, são 22, não 23 (G1).
- **Redundância com as skills de procedimento**: `mmorpg-game-design` remete a `planejar-funcionalidade`, `decisao-estrategica` e `pesquisar-mecanica-mu` em vez de repeti-las, e a regra "esta prepara, aquela apresenta" está escrita. `competitive-benchmarking` separa o MU original (`pesquisar-mecanica-mu`) de outros jogos. Não achei skill de design repetindo outra; a sobreposição real é o pipeline do PvP descrito em três skills (L6).
- **Genérica ou rasa**: nenhuma. Todas têm procedimento numerado com produto, exemplo com dado do código e checklist de sim ou não. Quatro exemplos trazem achado novo e verdadeiro sobre o jogo.
- **Propriedade intelectual**: não achei texto de fonte reproduzido além de citação curta entre aspas, nem instrução de copiar conteúdo. `competitive-benchmarking/references/fundamentos.md:62` diz o limite. A skill dona do assunto não existe (G1).

## DEFEITOS GRAVES

**G1. `ip-independence` não existe, mas a biblioteca e os agentes dependem dela.**
- Onde: `Documentation/Skills/CATALOGO.md` (linha "Um recurso, nome ou arte vindo de fora", tabela "Produto, operação e identidade", "Ficaram 23 novas"); `MATRIZ_AGENTES_SKILLS.md` (última linha da matriz; tarefas "Pesquisa de mercado" e "Recurso de terceiros"); `Documentation/Workflows/EQUIPE.md` ("23 skills de conhecimento"); tabelas de `mu-game-designer`, `documentation-research-specialist`, `github-scout` (é a primeira linha dele), `character-3d-specialist`, `vfx-specialist` e `project-critic`; `mmorpg-game-design/SKILL.md`, passo 5 dos 16 ("Proposta de solução original"); 18 citações em 8 skills.
- Prova: `ls .claude/skills/ip-independence` → não existe; o validador dá 18 erros. Isso contraria `MANUTENCAO.md` §4 ("O catálogo lista exatamente as pastas que existem"; "A matriz cita só skills e agentes que existem") e `MODELO_DE_SKILL.md` §5 ("Todo arquivo citado... existe").
- Efeito: o batedor, o 3D e o VFX são mandados a uma skill vazia justamente no ponto de mais risco legal (recurso de terceiros), e o passo 5 da metodologia do Diretor fica sem dono.
- Sugestão: entregar a skill e rodar o validador até 0 erros antes de mostrar ao Diretor. Se a entrega for agora sem ela, marcar "em escrita" no catálogo, na matriz, no `EQUIPE.md` e nas tabelas, e contar 22.

**G2. `VALIDACAO.md` não existe, e por isso a conferência do modelo está incompleta em todas as skills.**
- Onde: citado em `CATALOGO.md:3`, `MODELO_DE_SKILL.md` §5 (item 9: "teste de uso, registrado em `VALIDACAO.md`"), `MANUTENCAO.md:3` e §4.
- Prova: `ls Documentation/Skills/` mostra só 4 arquivos (CATALOGO, MANUTENCAO, MATRIZ, MODELO).
- Efeito: nenhuma das 22 skills tem registro de que um agente que nunca viu o projeto conseguiu usá-la. É a regra de entrada no catálogo que o próprio projeto escreveu.
- Sugestão: criar o arquivo com a saída do validador e com pelo menos um teste de uso por família (design, engenharia, produto). Um bom teste é pedir a um agente sem contexto uma ficha de habilidade pela `combat-design` e conferir com a checklist dela.

## DEFEITOS MÉDIOS

**M1. A ressalva "trecho" se perde ao passar da pesquisa para a skill.** A pesquisa marca "trecho" quando só o resumo da busca foi lido, e a `MANUTENCAO.md` §6 diz que isso "não sustenta sozinha uma recomendação". Dez das 16 skills de design não têm a palavra "trecho" em nenhum arquivo. Casos conferidos:
- `competitive-pvp/references/fundamentos.md`, tabela §3: BDO 02 [46], L2 02 [25], Albion 02 [36][39];
- `pvp-balancing/references/fundamentos.md`: GW2 Celestial 03 [30] (§6) e Yasuo 03 [66] (§4);
- `mmorpg-game-design/references/fundamentos.md` §4: RuneScape 04 [61][62], BDO 04 [55][56];
- `game-monetization/examples/tres-itens-hipoteticos.md`, Item B: Value Pack 04 [57], que é grau C e trecho.

A própria `competitive-benchmarking` ensina o contrário. Os sentidos estão certos; falta a ressalva. Sugestão: acrescentar uma coluna "grau / lida ou trecho" em toda tabela "Referências de mercado".

**M2. Frase atribuída ao Diretor que ele não escreveu.** `player-retention/SKILL.md:101` ("O Diretor quer mundo perigoso; medir a perda aceitável, não zerar o PvP") e `player-retention/references/fundamentos.md:52` ("o Diretor quer mundo perigoso, disputa de spots e PvP como finalidade", sem "oficialização pendente"). O Diretor escreveu "competitividade", "disputas por spots" e mandou avaliar "acessibilidade para novos jogadores". "Mundo perigoso" é uma leitura da equipe, e ela puxa o agente contra a proteção do iniciante antes de o Diretor decidir. Sugestão: citar as palavras dele e pôr a tensão como pergunta.

**M3. O filtro das dez perguntas some em parte das skills e das checklists.** A regra 4 do `MODELO` manda toda skill de design passar pelo filtro.
- `live-operations` (que trata de wipe, temporada e servidor novo) e `game-feel-juice` (pausa de impacto, tremor e som, que a própria skill chama de identidade visual, categoria A) não citam o filtro em nenhum arquivo.
- As checklists de `classic-progression`, `itemization-design`, `mmorpg-economy`, `competitive-benchmarking`, `live-operations` e `game-feel-juice` não têm o item "passou pelo filtro". O crítico confere pela checklist (matriz §2), então a falta passa sem ser vista.

Sugestão: um item de checklist em cada uma e uma linha no procedimento das duas que faltam.

**M4. A ordem dos passos 12 a 14 do Diretor foi mudada sem perguntar a ele.** O Diretor escreveu "prototipagem → playtest → implementação". `mmorpg-game-design/SKILL.md:85-90` liga o 12 e o 14 à fase 4 e o 13 à fase 5. Isso põe o playtest **depois** da implementação, e a nota da `:107` apresenta a troca como fato. Casar com o fluxo da #135 está certo (não criar fluxo paralelo), mas mudar a ordem do método dele é decisão dele. Sugestão: manter o casamento e levar a pergunta, por exemplo "o playtest do passo 13 pode ser o da regra pura simulada, antes do serviço?".

**M5. As fichas de domínio não dizem como se ligam à ficha principal.** Há seis formulários de proposta com alternativas e impactos próprios:
- `mmorpg-game-design/templates/ficha-proposta-mecanica.md`;
- `competitive-pvp/templates/ficha-analise-pvp-aberto.md`;
- `castle-siege/templates/ficha-analise-cerco.md`;
- `guild-territorial-warfare/templates/ficha-proposta-territorial.md`;
- `world-bosses-events/templates/ficha-evento-disputado.md`;
- `ranking-matchmaking/templates/dossie-de-decisao.md`.

Nenhuma ficha de domínio diz que é anexo da ficha principal (seção 7, "Impactos"). O risco é documento em dobro ou uma proposta que pula a porta de entrada. Sugestão: uma linha no topo de cada ficha de domínio: "anexo da ficha de `mmorpg-game-design`; o filtro mora lá".

**M6. Dois itens da lista do Diretor ficaram sem dono claro.** Veja a seção "Lista 6" abaixo.

## DEFEITOS LEVES

- **L1**: `itemization-design/examples/curva-do-aprimoramento-e-peso-do-item.md` §3 cita `ClassFormulas.cs:55-60` como "ataque físico do DK". Essas linhas são do perfil `Default`; o do DK está em `:62-67`. O número não muda.
- **L2**: `mmorpg-game-design/SKILL.md` pede "2 ou 3 alternativas"; a checklist pede "pelo menos três".
- **L3**: cinco descrições passam de ~400 caracteres (live-operations 448, mmorpg-economy 438, player-retention 431, competitive-benchmarking 423, game-monetization 408). O total é 12.691 caracteres, e o corte do orçamento da listagem não foi medido.
- **L4**: `competitive-benchmarking` não tem tabela "Referências de mercado" (o índice faz esse papel) nem risco comercial. Em `live-operations`, os riscos comerciais existem, mas não estão marcados como comerciais.
- **L5**: `guild-territorial-warfare/SKILL.md:75` classifica "corrige uma regra aprovada (ex.: H-7)". Ligar a #19 muda o jogo e é do Diretor; melhor escrever "ligar ou rever uma aprovada sem efeito (H-7) — espera o Diretor".
- **L6**: o pipeline do golpe em PvP e H-9/H-10 estão descritos em `pvp-balancing`, `combat-design` e `competitive-pvp`. Quando `WorldPvpService` mudar, são três lugares a atualizar. Sugestão: as duas últimas apontam para `pvp-balancing`.

## Lista 6: o que as skills competitivas devem ensinar a avaliar

| Item do Diretor | Dono, com forma de medir | Situação |
|---|---|---|
| TTK, burst, sustentado, mobilidade, alcance, controle, resistência a controle, cura, defesa, counterplay, sinergia, diferença de equipamento, 1x1/grupo/massa, latência, vantagem numérica | `pvp-balancing/references/fundamentos.md` §1-2 (definição, medida teórica, medida em playtest, onde mora no código) | Com dono e medida |
| Exploração de bugs | `live-operations` (roteiro de incidente, métricas); a parte de engenharia é da `server-authority-anticheat` (não conferida aqui) | Com dono |
| Manipulação de rankings | `ranking-matchmaking` (tabela de manipulação × contramedida × pré-condição) | Com dono |
| Monopólio de recursos | `castle-siege`, `guild-territorial-warfare`, `world-bosses-events`, `mmorpg-economy` | Com dono, repartido por sistema |
| Inflação econômica | `mmorpg-economy` (balanço de torneiras e sumidouros) | Com dono |
| Acessibilidade para novos jogadores | `player-retention` (funil) e `competitive-pvp` (proteção) | Com dono |
| **Contra-ataques** | Nenhuma skill o define à parte. Está dentro de "Counterplay" em `pvp-balancing` e `combat-design`; o reflexo de dano aparece só como mitigação | **Sem dono explícito** |
| **Recompensas competitivas** | Espalhado: loot de evento (world-bosses), benefício do dono (castle-siege), status × poder (ranking). Nenhuma skill ensina a medir o valor e a concentração das recompensas de PvP como um todo | **Sem dono explícito** |

## DA RODADA ANTERIOR

Primeira conferência desta biblioteca; não há defeito anterior a acompanhar.

## O QUE ESTÁ BOM E NÃO DEVE SER MEXIDO

- As seções "Estado no projeto": exatas na amostra, com data e arquivo:linha. É o maior valor da biblioteca.
- Os quatro achados novos, postos como pergunta e não como correção:
  - a legítima defesa recíproca;
  - a vaga do cerco perdida pela aliança dona;
  - a arma fora da escala 9,6;
  - o `LastLoginAt` sobrescrito.
- O exemplo de TTK da `pvp-balancing` e a conta do talismã da `game-monetization`: refeitos por mim, os dois estão certos.
- "Não aprovado → categoria A → `decisao-estrategica`", repetido igual em toda skill e na matriz §5.
- A integração mínima: uma só pré-carga e o resto lido sob demanda; agentes só ganharam seções novas.

## IDEIAS PARA MELHORAR (ideias, não defeitos)

- **Ideia**: uma linha "Perguntas abertas ao Diretor" no `CATALOGO.md`, juntando as perguntas que as skills levantam (H-7, H-9, H-10, ControlEffectCatalog, legítima defesa, vaga do cerco, escala da arma, gesto do adversário). Hoje estão espalhadas em 10 exemplos, e o Diretor não as vê juntas.
- **Ideia**: o validador poderia conferir também (a) skill de design sem o item "filtro" na checklist e (b) tabela de mercado sem coluna de grau ou trecho. Os dois defeitos M1 e M3 viram erro automático.
- **Ideia**: para "contra-ataques", uma linha na tabela §1 da `pvp-balancing`: "dano devolvido ou punição após a ação do oponente", com o reflexo (`WorldPvpService.cs:132-137`) e a janela de punição do Combo (3 s previsíveis) como casos medíveis.

## NÃO CONFERI

- As seis skills de engenharia (estão com o QA), exceto onde as de design apontam para elas.
- Amostra de mercado com 4 ou mais itens: feita em mmorpg-game-design, competitive-pvp, pvp-balancing, castle-siege, game-monetization e player-retention. De 1 a 3 itens em combat-design, guild, world-bosses e ranking. **Nenhum item** em classic-progression, itemization-design, mmorpg-economy, live-operations, game-feel-juice (fontes próprias [F1]-[F5]) e competitive-benchmarking (só as contagens).
- Afirmações sobre o projeto: de 3 a 6 por skill; em player-retention e competitive-benchmarking, só 1 ou 2.
- Os arquivos `references/` e `templates/` de cada skill foram lidos por amostra, não todos inteiros.
- Se as descrições cabem no orçamento da listagem (precisa de `/context` numa sessão do projeto), e a afirmação da matriz §1 sobre a versão 2.1.332 do Claude Code.
- Teste de uso real de uma skill por um agente sem contexto: não aciono outros agentes.
- O `git status` mostra texturas e `.import` de Lorencia e dos heróis modificados em `Client/Assets/`. Não são desta missão e não os conferi, mas o Game Director deve confirmar que não entram no mesmo pacote.

## SÓ MELHORA COM CRÉDITO

Nada. Tudo o que foi apontado se corrige com texto.

## DECISÃO DO DIRETOR NECESSÁRIA

1. Oficializar ou não "O PvE é o meio. O PvP é a finalidade." como visão do jogo. Hoje é diretriz pendente, e a biblioteca está montada sobre ela.
2. A ordem dos passos 12 a 14 (M4): o playtest vem antes da implementação completa, como ele escreveu, ou dentro das fases 4 e 5, como a skill casou?
3. O pacote de divergências que as skills levantaram e deixaram para ele: H-7 (pontuação #19 sem efeito), H-9 (redução de PvP não lida), H-10 (partes do "PvP com tudo" faltando), `ControlEffectCatalog` sem uso, legítima defesa recíproca, vaga do cerco perdida pela aliança dona, escala do dano da arma.
4. Os nomes do MU original nas skills (Blood Castle, Chaos Castle, Kundun etc.): o catálogo diz que o risco está "registrado" na `ip-independence`, que não existe. Precisa ser confirmado quando ela for entregue.

---

## Reconferência (2026-12-09, depois das correções)

Só leitura. Rodei `python Tools/Docs/validar_skills.py`: 36 skills (23 de conhecimento e 13 de procedimento), 1190 de 1190 citações existem, **0 erros e 0 avisos**. `claude plugin validate` não foi rodado por mim.

### Achados da primeira leitura

| Achado | Situação | O que abri |
|---|---|---|
| G1 `ip-independence` ausente | **Resolvido** (a pasta existe com 6 arquivos; o validador não acusa mais nada). A skill nova tem defeito próprio: veja G3 | `.claude/skills/ip-independence/` |
| G2 `VALIDACAO.md` ausente | **Resolvido**. Tem o resumo, o teste de uso com o `mu-game-designer` e o que não foi validado. O "Fechamento" segue em branco, a preencher pelo Game Director | `Documentation/Skills/VALIDACAO.md` |
| M1 ressalva "trecho" | **Resolvido** na amostra. Em `pvp-balancing/references/fundamentos.md:87`, a lista de "trecho" ([7][8][14][21][30][44][46][65][66][71][74]) bate um a um com a bibliografia do R03, e [44] está como C. `competitive-pvp` marca [25], [46] e [36][39] como trecho e [34] como C, igual ao R02. `mmorpg-game-design` marca [55][56][61][62] como trecho, e `game-monetization` marca [57] como C e trecho, igual ao R04 | três skills × bibliografias 02, 03 e 04 |
| M2 "o Diretor quer mundo perigoso" | **Resolvido**. A frase saiu do `SKILL.md` (linhas 21 e 101) e do `references/fundamentos.md` §3; no lugar estão as palavras dele, com "acessibilidade para novos jogadores" e "oficialização pendente" | `player-retention` |
| M3 filtro | **Resolvido**. O filtro aparece em `live-operations` (passos 3 e 7) e em `game-feel-juice` (passo 8). O item está na checklist de `classic-progression` e no histórico das outras | |
| M4 ordem dos passos 12 a 14 | **Resolvido**. 12 protótipo (regra pura e simulação); 13 playtest **do protótipo**, antes do serviço; 14 implementação; o teste ao vivo foi para o 15. A ordem agora é a que o Diretor escreveu, sem fluxo paralelo | `mmorpg-game-design/SKILL.md:94-100` |
| M5 fichas de domínio | **Resolvido**. Cada ficha de domínio traz a linha "ANEXO da ficha de `mmorpg-game-design`" (conferi em `castle-siege`) | |
| M6 contra-ataque e recompensas competitivas | **Resolvido**. "Contra-ataque" ganhou linha própria em `pvp-balancing/references/fundamentos.md:20`: janela de punição pela recarga (`CombatFormulas.cs:180-181,212-213`) e reflexo de 5% (`ItemOptions.cs:189`, conferido). "Recompensas competitivas" está em `mmorpg-economy/references/fundamentos.md` §7, com valor, concentração e torneira × transferência. Abri `ShopService.cs:60`, `ItemService.cs:165-167`, `ChaosCastleService.cs:226-237` e `CastleSiegeService.cs:358-364`: todos conferem. A seção só mede e deixa o valor ao Diretor | |
| L1 linha do perfil do DK | **Resolvido** (`ClassFormulas.cs:62-67`) | |
| L2 número de alternativas | **Resolvido** ("pelo menos 3" na skill e na checklist) | |
| L3 descrições longas | **Resolvido em parte**: as descrições foram encurtadas, mas o total subiu a 13.004 caracteres com a skill nova. O orçamento da listagem continua sem medida | |
| L4 riscos comerciais e mercado | Pelo histórico das skills, sim; **não abri** | |
| L5 "corrige H-7" | **Resolvido** ("liga ou revê... espera o Diretor, não corrige") | `guild-territorial-warfare/SKILL.md:75` |
| L6 pipeline em três skills | **Resolvido em parte**: as outras duas remetem a `pvp-balancing`, mas o texto continua nelas; o risco de manutenção fica | pelo histórico |

### `ip-independence` (primeira leitura)

O que está bom:
- **Sinaliza e não dá parecer.** Diz que "não é parecer jurídico"; a checklist proíbe escrever "é permitido" ou "é ilegal"; há sete casos de "levar a especialista".
- **Nomes do original.** Estão registrados como risco, com arquivo:linha, e a troca de nome aparece como decisão A, sem a skill decidir. Conferi: `ClassInfo.cs:23` "Dark Knight"; `MapCatalog.cs:11` "Lorencia"; `.gitignore:23-28`; `CLAUDE.md:15-18`; `TERCEIROS.md:7-18`.
- **Achados novos e honestos.** As animações do Mixamo (#126) não têm linha em `TERCEIROS.md`, e o `CLAUDE.md:16` ainda chama a #150 de "única exceção".
- **Fontes.** Lei 9.610 (lida), CC0, CC-BY e choosealicense estão listadas com grau. O U.S. Copyright Office está marcado como trecho.
- **Mercado.** A tabela de mercado não existe, e a skill explica por quê: a pesquisa não cobriu PI. É aceitável.

**G3 (grave, decisão assumida).** O que diz a skill:
- `ip-independence/SKILL.md:43` põe a **#165** em "Aprovado e em vigor", e o passo "Quem decide" (`:93`) manda "recurso CC0 de fonte estabelecida → regra da #165";
- `checklists/recurso-novo.md:16` aceita arte CC0 "regra da #165" **sem** o "sim" do Diretor.

O que dizem as fontes:
- a #165 está "🟡 Aguardando o Diretor" no `Decisions/INDEX.md:177` e na linha `| 165 |`;
- o próprio `TERCEIROS.md:9` diz que as condições são "leitura do Game Director, ainda não confirmada pelo Diretor";
- a matriz da biblioteca (`MATRIZ_AGENTES_SKILLS.md:75` e §5) diz que **download espera o Diretor**.

A skill registra a falta de confirmação em "Espera decisão do Diretor", mas a regra operacional que ela entrega ao batedor e aos agentes de arte trata a decisão como aprovada e contradiz a matriz.

Sugestão: mover a #165 para "aguardando o Diretor (prática atual do Game Director)" e trocar o item da checklist para "CC0 de fonte estabelecida **e** o 'sim' do Diretor, enquanto a #165 não for confirmada", alinhado com a matriz.

Veredito da `ip-independence`: **REPROVADO** por esse ponto. É correção de três linhas; o resto pode ficar como está.

### Veredito geral novo

**REPROVADO**, só pelo G3. Os achados da primeira leitura estão resolvidos ou resolvidos em parte. As 16 skills de design e produto e a integração passam a **APROVADO COM RESSALVAS**. Corrigido o G3 (e, se o Game Director quiser, sem nova rodada minha: basta o validador e as três linhas), a biblioteca pode ir ao Diretor como APROVADO COM RESSALVAS.

### Ressalvas a dizer ao Diretor

1. A visão "O PvE é o meio. O PvP é a finalidade." segue como diretriz pendente de oficialização; a biblioteca está montada sobre ela.
2. A #165 (arte baixada CC0) está aguardando ele, e as condições de `TERCEIROS.md` são leitura do Game Director.
3. Os nomes do MU original (classes, mapas, eventos, monstros e o próprio nome do projeto) estão registrados como risco de PI, sem decisão. É identidade, categoria A, e o ponto de advogado vem antes de publicar.
4. As divergências que as skills deixaram para ele: H-7, H-9, H-10, `ControlEffectCatalog` sem uso, legítima defesa recíproca, vaga do cerco perdida pela aliança dona, escala do dano da arma, Mixamo sem registro.
5. Limites da validação:
   - as amostras de mercado não cobriram classic-progression, itemization, economy, live-operations e game-feel-juice;
   - o orçamento das descrições (13.004 caracteres) não foi medido;
   - o pipeline do PvP continua escrito em três skills.
