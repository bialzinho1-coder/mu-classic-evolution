# Biblioteca central de skills especializadas — relatório final

> Missão do Diretor de 2026-12-09. Este relatório reúne as entregas pedidas e aponta para cada arquivo.
> Nenhum código de produção, teste, cena ou asset foi alterado por esta missão. Nenhuma regra de jogo foi criada ou mudada.

## 1. O que foi entregue

| Entrega pedida | Onde está |
|---|---|
| Relatório de auditoria inicial | [`AUDITORIA_SISTEMAS_COMPETITIVOS.md`](AUDITORIA_SISTEMAS_COMPETITIVOS.md) (seções A a H: o que existe, com arquivo:linha; lacunas; 14 divergências documento × código) |
| Inventário dos agentes | Seção 2 deste relatório e seção I da auditoria |
| Inventário das skills existentes | Seção 3 deste relatório; [`CATALOGO.md`](../../Skills/CATALOGO.md) §3 |
| Relatório de lacunas | Seção 4 deste relatório e seção G da auditoria |
| Biblioteca de skills | 23 pastas novas em `.claude/skills/` (113 arquivos) |
| Catálogo central | [`Documentation/Skills/CATALOGO.md`](../../Skills/CATALOGO.md) |
| Matriz agentes × skills | [`Documentation/Skills/MATRIZ_AGENTES_SKILLS.md`](../../Skills/MATRIZ_AGENTES_SKILLS.md) |
| Relatório de pesquisa competitiva | Cinco relatórios em [`Documentation/Research/Competitivo/`](../../Research/Competitivo) (2.156 linhas, 370 fontes) |
| Biblioteca de referências | As bibliografias desses relatórios e o índice em `.claude/skills/competitive-benchmarking/references/indice-da-pesquisa.md` |
| Checklists de qualidade | `checklists/validacao.md` em cada skill (mais listas específicas: mensagem nova do protocolo, golpe ou efeito novo, recurso novo); a conferência de nove itens do [`MODELO_DE_SKILL.md`](../../Skills/MODELO_DE_SKILL.md) |
| Procedimento de manutenção | [`Documentation/Skills/MANUTENCAO.md`](../../Skills/MANUTENCAO.md) |
| Relatório de validação | [`Documentation/Skills/VALIDACAO.md`](../../Skills/VALIDACAO.md), [`REVISAO_ENGENHARIA.md`](REVISAO_ENGENHARIA.md), [`CRITICA_BIBLIOTECA.md`](CRITICA_BIBLIOTECA.md) |
| Relação de arquivos criados e modificados | Seção 6 |
| Pendências que exigem aprovação | Seção 7 |
| Recomendações para as próximas etapas | Seção 8 |

## 2. Inventário dos agentes (nenhum criado, trocado ou excluído)

| Agente | Modelo | Skills pré-carregadas | O que mudou nesta missão |
|---|---|---|---|
| `mu-game-designer` | sonnet | `pesquisar-mecanica-mu`, **`mmorpg-game-design`** (nova) | Seção "Biblioteca de conhecimento" com 13 linhas de tarefa → skill |
| `software-architect` | opus | `auditar-arquitetura` | Seção nova (7 linhas) |
| `backend-multiplayer-engineer` | sonnet | `implementar-funcionalidade`, `testes-automatizados` | Seção nova (6 linhas) |
| `qa-security-engineer` | opus | `revisar-codigo`, `revisar-seguranca`, `testes-automatizados` | Seção nova (7 linhas) |
| `documentation-research-specialist` | sonnet | `atualizar-documentacao` | Seção nova (4 linhas) |
| `github-scout` | sonnet | — | Seção nova (2 linhas) |
| `character-3d-specialist` | herda | `personagem-3d` | Seção nova (2 linhas) |
| `vfx-specialist` | herda | — | Seção nova (3 linhas) |
| `project-critic` | herda | — | Seção nova (4 linhas) |

A única pré-carga nova é o filtro de design no designer. Os outros leem a skill da tarefa com Read, para não pesar o contexto de todas as tarefas.

## 3. Inventário das skills que já existiam (13, não alteradas, salvo uma remissão)

`mu`, `mu-retomar`, `mu-encerrar`, `planejar-funcionalidade`, `implementar-funcionalidade`, `testes-automatizados`, `revisar-codigo`, `revisar-seguranca`, `auditar-arquitetura`, `pesquisar-mecanica-mu`, `decisao-estrategica`, `atualizar-documentacao`, `personagem-3d`. Todas são de **procedimento**. A `mu` ganhou um parágrafo mandando o Game Director citar a skill de conhecimento no pedido ao delegar. Antes da missão não havia nenhuma skill de conhecimento de design competitivo, economia, rede em massa, telemetria ou operação.

## 4. Lacunas

**Do projeto em relação à diretriz "o PvP é a finalidade"** (nada disto existe, nem em documento; as skills marcam "não aprovado"): guerra territorial e fortalezas; caravanas; recompensa por cabeça; rankings, temporadas, arenas, duelo e campeão por classe; boss de mundo; monetização; portal público; telemetria; ferramentas de operação (GM, punição, manutenção, backup).

**De engenharia para um PvP com muita gente** (detalhe nas skills de engenharia): rede em pedido e resposta, nunca testada com mais de 3 clientes; movimento conferido só por distância; nenhuma transação explícita nem controle de concorrência no banco; estado de evento, de cerco e de guerra de guildas só em memória; horários de evento na hora local do servidor; nenhuma métrica; nenhum teste automatizado que chegue ao serviço de PvP.

**Da própria biblioteca:** ver [`VALIDACAO.md`](../../Skills/VALIDACAO.md), "O que não foi validado".

## 5. Como a biblioteca foi feita (etapas verificáveis)

1. **Auditoria** do repositório, dos agentes, das skills, das decisões e do código, com amostra conferida pelo Game Director; documentação oficial do Claude Code (2.1.332) sobre skills e subagentes.
2. **Pesquisa competitiva** em cinco relatórios, com fonte, data de acesso, época e grau em cada afirmação; o que não se confirmou está listado em cada um.
3. **Modelo de skill** ([`MODELO_DE_SKILL.md`](../../Skills/MODELO_DE_SKILL.md)): os 22 itens pedidos distribuídos em 13 seções e arquivos de apoio de carregamento progressivo.
4. **Escrita** em sete lotes por autores independentes, cada um obrigado a abrir o código antes de citar; amostra do Game Director em cada lote.
5. **Consolidação** de 30 sugestões em 23 skills, justificada no catálogo (§4).
6. **Integração**: matriz, tabelas nos agentes, remissões em `CLAUDE.md`, `EQUIPE.md` e na skill `mu`.
7. **Validação**: script próprio, validador oficial, revisão do QA, conferência do crítico, teste de uso; correções aplicadas; o que ficou sem validar está escrito.

## 6. Arquivos criados e modificados

**Criados**
- `.claude/skills/<nome>/` para as 23 skills do catálogo: `SKILL.md`, `references/`, `examples/`, `checklists/` e, quando há ficha, `templates/` (113 arquivos).
- `Documentation/Skills/`: `MODELO_DE_SKILL.md`, `CATALOGO.md`, `MATRIZ_AGENTES_SKILLS.md`, `MANUTENCAO.md`, `VALIDACAO.md`.
- `Documentation/Research/Competitivo/`: `01_cercos_territorio_guildas.md`, `02_pvp_aberto_pk_spots_bosses.md`, `03_arenas_rankings_temporadas_balanceamento.md`, `04_economia_monetizacao_retencao_operacao.md`, `05_engenharia_multijogador_competitivo.md`.
- `Documentation/Reports/2026-12-09_biblioteca_skills/`: `AUDITORIA_SISTEMAS_COMPETITIVOS.md`, `REVISAO_ENGENHARIA.md`, `CRITICA_BIBLIOTECA.md`, este relatório.
- `Tools/Docs/validar_skills.py`.

**Modificados** (só acréscimos)
- `.claude/agents/*.md` (os nove): seção "Biblioteca de conhecimento"; no `mu-game-designer`, mais uma linha em `skills:`.
- `.claude/skills/mu/SKILL.md`: um parágrafo. `CLAUDE.md`: uma linha na tabela "onde procurar". `Documentation/Workflows/EQUIPE.md`: uma seção.
- `Documentation/DECISIONS.md`, `Decisions/INDEX.md`, `PROJECT_STATUS.md`, `Architecture/MAPA_DO_CODIGO.md`: o registro desta entrega.

**Não tocados:** código do servidor e do cliente, testes, cenas, assets, as 12 outras skills de procedimento, o GDD e os documentos de design.

## 7. Pendências que exigem aprovação do Diretor

Uma por vez, pela skill `decisao-estrategica`. Nenhuma foi decidida pela equipe.

### 7.1 Visão e método

1. **Oficializar "O PvE é o meio. O PvP é a finalidade."** e a lista do que preservar e evitar como visão do jogo (hoje não está no GDD nem em decisão).
2. **Oficializar o filtro das dez perguntas e a metodologia de 16 passos** como regra do fluxo de desenvolvimento (hoje valem como diretriz da biblioteca).

### 7.2 Divergências entre o que foi aprovado e o que o código faz (seção H da auditoria)

3. H-7: a pontuação de guilda da decisão #19 nunca é gravada.
4. H-9: a redução de dano em PvP das habilidades Avançadas e de Assinatura está no catálogo e não é lida.
5. H-10: a paridade da #106 está incompleta (faltam no PvP a redução de recarga do ataque normal, o buff de dano crítico do Dark Lord e o buff de dano percentual).
6. H-11 e H-12: o servidor não confere tempo de movimento, parede, portão do castelo nem estado de controle.
7. H-1 e H-2: o SD e o teto de 40% valem em todo PvP no código; os documentos dizem que só no Chaos Castle e no cerco.
8. Os documentos de design desatualizados (GDD, `COMBAT_AND_ITEMS.md`, `RESET_AND_EVENTS.md`, `GUILDS.md`, `WORLD_CONTENT.md`): autorizar a correção para o que o código e as decisões dizem.

### 7.3 Achados novos da leitura do código (nenhum reproduzido em teste)

| # | Achado | Onde | Skill que registra |
|---|---|---|---|
| 9 | O agressor ganha legítima defesa quando a vítima revida, e o abate deixa de contar PK | `WorldPvpService.cs:91,160` | `competitive-pvp` |
| 10 | Controles das habilidades de Mobilidade das classes modernas não têm efeito no servidor (o catálogo só é lido por um teste) | `ControlEffectCatalog.cs` | `combat-design`, `pvp-balancing` |
| 11 | Guilda selecionada para o cerco que entra na aliança dona perde a vaga e a 4ª colocada não sobe | `CastleSiegeService.cs:203-209` | `castle-siege` |
| 12 | Chaos Castle não barra PK nem reduz o dano entre jogadores, ao contrário do guia oficial citado na pesquisa | `ChaosCastleService.cs:302-327` | `world-bosses-events` |
| 13 | Arma +15 soma só 1 a 4% ao ataque do Dark Knight (o dano da arma não passa pela escala dos atributos) | `CombatFormulas.cs`, decisão #83 | `itemization-design` |
| 14 | O nível 400 é inalcançável com o conteúdo de hoje (monstro mais alto nível 52; itens de missão caem de monstros que não existem) | `MonsterCatalog.cs`, `QuestRules.cs` | `classic-progression` |
| 15 | Troca entre jogadores: janelas em que Zen pode ser criado ou destruído | `TradeService.cs:205-206` | `database-persistence` |
| 16 | Fim do Blood Castle paga de novo se uma gravação falhar; invasão reabre com 30 minutos a cada reinício; personagens podem ficar presos em mapa de evento | serviços de evento | `event-scheduling` |
| 17 | O identificador do item é recriado no chão e no baú: a origem se perde para investigar duplicação | `ItemService.cs:107,127`, `VaultService.cs:124` | `live-operations`, `database-persistence` |
| 18 | O IP do jogador vai ao log em 12 pontos, ligado a usuário e personagem (dados pessoais: levar a especialista) | `GameTcpListener.cs` | `telemetry-analytics` |
| 19 | Com `MU_EVENTS_DEBUG=1`, os atalhos de evento valem para qualquer jogador | `ChatService.cs:23-24` | `live-operations` |
| 20 | Outros jogadores não mostram gesto de ataque nem de habilidade; não há som de golpe | cliente | `game-feel-juice` |
| 21 | `PROTOCOL.md` diz que pacote repetido é descartado; a sequência não é conferida | `PROTOCOL.md:36` | `server-authority-anticheat` |

O que fazer com cada um (corrigir, aceitar, estudar) é decisão do Diretor quando muda o jogo para o jogador; a confirmação por teste é do QA e vem antes.

### 7.4 Sistemas novos (todos "não aprovado")

22. Qualquer um destes só começa com decisão de categoria A: território e fortalezas; caravanas; recompensa por cabeça; ranking, temporada, arena, duelo, campeão por classe; boss de mundo; monetização; portal público; telemetria; ferramentas de operação.

### 7.5 Arquitetura, identidade e lei

23. Modelo de rede (consulta do cliente × envio pelo servidor) e transporte: só depois de medir; a pesquisa 05 traz as perguntas e as métricas.
24. Transações, controle de concorrência e backup do banco.
25. Sessão única por conta (P-01): classificada como decisão do Diretor enquanto a regra do original não for confirmada.
26. Nomes do jogo original no nome do projeto e nos catálogos (classes, mapas, itens, eventos): risco registrado em `ip-independence`; a skill manda levar a advogado.
27. Pontos a levar a especialista: Lei 15.211/2025 (caixas de recompensa), dados pessoais no log (LGPD, Marco Civil).
28. Animações do Mixamo ausentes de `TERCEIROS.md`; `CLAUDE.md:16` cita a #150 como única exceção de arte, desatualizado pela #165.

## 8. Recomendações para as próximas etapas

1. **Abrir uma sessão nova** e conferir que os agentes recebem as tabelas e a pré-carga (o teste que não pôde ser feito nesta sessão).
2. **Decidir a visão** (pendência 1): tudo o mais se apoia nela.
3. **Confirmar por teste os achados 9, 15 e 16**, com o servidor do Diretor desligado: são os que tocam PK, Zen e prêmio de evento.
4. **Medir antes de desenhar**: um primeiro teste de carga (skill `pvp-playtesting`) e as métricas mínimas (skill `telemetry-analytics`) antes de qualquer sistema competitivo novo ou de abrir ranking e recompensa de PvP.
5. **Corrigir os documentos de design** (pendência 8), para que deixem de divergir do código.
6. **Agente novo, só com a sua aprovação:** a matriz mostra o `mu-game-designer` como dono de 13 skills de design. Se o volume crescer, vale estudar um agente de balanceamento e economia. Não foi criado.
7. **Revisão periódica** da biblioteca a cada fechamento de era ou três meses ([`MANUTENCAO.md`](../../Skills/MANUTENCAO.md)).

## 9. Errata da auditoria

Correções trazidas pelos autores e revisores ao conferir no código (a auditoria foi mantida como escrita; vale o que está aqui e nas skills):

- Seção D, sumidouros de Zen: `InventoryRules.cs:209,233` são criar e curar pet do Treinador, não compra e conserto. A compra está em `ShopService.cs:59` e o conserto em `ItemService.cs:224`. Faltavam dois fluxos: a caixa que dá Zen (`ShopService.cs:183`) e o Zen cobrado ao aceitar missão (`ItemService.cs:291`).
- Seção B: o aceite da aliança está em `GuildWorldService.cs:166-205`, não em `GuildService.cs`. O dono do castelo tem um método de teste, não dois.
- Seção D: a falha na máquina do Caos destrói o item (`ChaosMixRules.cs:29-33`, decisão #71); não "volta a +0".
- H-8: o limite de membros de guilda no código é `GuildRules.MaxMembers(nível, classe, comando)`, com 100 como base (`GuildService.cs:17,118`).
- Seção F: `GameTcpListener.cs` fica em `Server.Network`, não em `Server.Host`. O limite de taxa é o problema P-10 do painel (P-01 é a sessão única e P-02 o controle de concorrência).
- Fora da seção H, encontrados depois: `GDD.md:65` (evoluções em 120 e 250; o código tem missões em 150 e 220, só para DK, DW e Elfa), `GDD.md:99` (12 mapas; 3 abertos), `WORLD_CONTENT.md` (fórmula de XP de monstro substituída pela #112), `PROTOCOL.md:36`, o comentário de `ServerConnection.cs:567`, e a divergência de tamanho de casa entre a decisão #118 (8 unidades) e `ClassicSkills` (10).
