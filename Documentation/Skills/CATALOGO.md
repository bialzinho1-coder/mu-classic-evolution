# Catálogo da biblioteca de skills

> Formato: [`MODELO_DE_SKILL.md`](MODELO_DE_SKILL.md) · Quem usa o quê: [`MATRIZ_AGENTES_SKILLS.md`](MATRIZ_AGENTES_SKILLS.md) · Manutenção: [`MANUTENCAO.md`](MANUTENCAO.md) · Validação: [`VALIDACAO.md`](VALIDACAO.md)
>
> Criado em 2026-12-09. Conferência automática: `python Tools/Docs/validar_skills.py`.

O projeto tem dois tipos de skill em `.claude/skills/`:

- **Procedimento** (13, já existiam): dizem *como trabalhar* (planejar, implementar, revisar, documentar, decidir). Não foram alteradas.
- **Conhecimento** (23, criadas em 2026-12-09): dizem *o que saber* sobre um assunto — fundamentos, o estado real do projeto com arquivo:linha, como analisar, referências de mercado com fonte, exemplo trabalhado, lista de conferência. Não decidem nada: preparam a decisão do Diretor.

Diretriz que orienta a biblioteca, nas palavras do Diretor (2026-12-09): **"O PvE é o meio. O PvP é a finalidade."** A oficialização dessa frase como visão do jogo é decisão pendente; as skills a tratam como diretriz.

## 1. Por onde começar

| Tenho em mãos | Comece por |
|---|---|
| Uma ideia de mecânica, de sistema ou de mudança de regra | `mmorpg-game-design` (o filtro das dez perguntas, a metodologia de 16 passos e o mapa das outras skills) |
| "O jogo X faz assim" | `competitive-benchmarking` (método, graus de fonte e o índice da pesquisa) |
| Um número de combate para medir ou ajustar | `pvp-balancing`, depois `pvp-playtesting` |
| Código de rede, de item ou de evento para escrever ou revisar | `server-authority-anticheat`, `database-persistence`, `event-scheduling` |
| Um recurso, nome ou arte vindo de fora | `ip-independence` |

## 2. Skills de conhecimento

### Design de jogo

| Skill | Para quê | Estado do assunto no projeto |
|---|---|---|
| [`mmorpg-game-design`](../../.claude/skills/mmorpg-game-design/SKILL.md) | Passar qualquer proposta pelo filtro das dez perguntas e pelos 16 passos, dentro do fluxo que o projeto já tem; ficha de proposta de mecânica | Fluxo aprovado (#135, #136); a visão "PvP é a finalidade" espera oficialização |
| [`competitive-pvp`](../../.claude/skills/competitive-pvp/SKILL.md) | PvP de mundo aberto: onde se ataca, PK e penalidades, legítima defesa, proteção de iniciante, disputa de spots | PK aprovado e implementado (#94); recompensa por cabeça, caravana e controle de recursos **não aprovados** |
| [`pvp-balancing`](../../.claude/skills/pvp-balancing/SKILL.md) | Medir o equilíbrio: tempo até matar, dano explosivo e sustentado, controle, cura, equipamento, 1x1 × grupo × massa, latência, número | Fórmulas implementadas; sem telemetria, sem simulador, sem matriz de confrontos |
| [`combat-design`](../../.claude/skills/combat-design/SKILL.md) | Desenhar ou rever habilidade, classe ou regra de combate; ficha de habilidade | Catálogo de habilidades implementado; controles das classes modernas sem efeito no servidor (a confirmar) |
| [`castle-siege`](../../.claude/skills/castle-siege/SKILL.md) | Analisar o cerco e avaliar mudança nele: vantagem da defesa, rotação de donos, conluio, número, lag | Aprovado e implementado (#103, #104) |
| [`guild-territorial-warfare`](../../.claude/skills/guild-territorial-warfare/SKILL.md) | Guildas, alianças, guerra de guildas, hostilidade, pontuação de guilda; avaliar propostas de território | Guildas e guerra implementadas; pontuação aprovada (#19) e sem efeito no código; território e fortalezas **não aprovados** |
| [`world-bosses-events`](../../.claude/skills/world-bosses-events/SKILL.md) | Bosses disputados, invasões, Chaos Castle, Blood Castle e Devil Square como conteúdo competitivo | Eventos e invasões implementados; boss de mundo **não existe** |
| [`ranking-matchmaking`](../../.claude/skills/ranking-matchmaking/SKILL.md) | Rankings, temporadas, arenas, duelo, títulos, campeão por classe, pareamento, manipulação; o portal público de placares como referência | **Nada aprovado**; só o ranking de seleção do cerco e os placares de partida existem |
| [`classic-progression`](../../.claude/skills/classic-progression/SKILL.md) | Nível 1 a 400, curva de XP real, pontos, missões de evolução, party, tempo até o teto, catch-up | Implementado; conteúdo para chegar ao teto ainda não existe |
| [`itemization-design`](../../.claude/skills/itemization-design/SKILL.md) | Aprimoramento +0 a +15, joias, máquina do Caos, Excelente, Ancient, asas, drop; curva de poder do item | Implementado |
| [`mmorpg-economy`](../../.claude/skills/mmorpg-economy/SKILL.md) | Torneiras e sumidouros de Zen, inflação, troca e loja pessoal, imposto do castelo, monopólio, recompensas competitivas (valor e concentração), duplicação, bots | Fluxos implementados; nada é medido |
| [`player-retention`](../../.claude/skills/player-retention/SKILL.md) | O que segura e o que expulsa jogadores: funil do iniciante, rivalidade, obrigações diárias, população mínima | Nada é medido |
| [`game-feel-juice`](../../.claude/skills/game-feel-juice/SKILL.md) | A sensação do golpe: antecipação, impacto, recuperação, leitura em PvP e em multidão, custo por quadro | Implementado para o Dark Knight (#126, #168, #183 a #186) |

### Engenharia

| Skill | Para quê | Estado do assunto no projeto |
|---|---|---|
| [`multiplayer-netcode-performance`](../../.claude/skills/multiplayer-netcode-performance/SKILL.md) | Rede e desempenho para muitos jogadores: consulta × envio, tick, interesse por área, o que quebra num cerco, como medir | Pedido e resposta sobre TCP; nunca mais de 3 clientes juntos; sem medida de tick |
| [`server-authority-anticheat`](../../.claude/skills/server-authority-anticheat/SKILL.md) | O que o servidor confere e em que ele ainda acredita no cliente; catálogo de trapaças × validação × teste | Movimento conferido só por distância; lista de pontos abertos na skill |
| [`database-persistence`](../../.claude/skills/database-persistence/SKILL.md) | Transações, concorrência, onde nasce duplicação de item e de Zen, o que se perde num reinício, migração e backup | Sem transação explícita nem controle de concorrência; sem backup |
| [`event-scheduling`](../../.claude/skills/event-scheduling/SKILL.md) | Relógio, fuso, estado e reinício de eventos e de cerco | Horários fixos no código, hora local, estado em memória |
| [`telemetry-analytics`](../../.claude/skills/telemetry-analytics/SKILL.md) | O que registrar e como ler: eventos, métricas do servidor, amostra, privacidade | Só registro em texto; **nada aprovado** |
| [`pvp-playtesting`](../../.claude/skills/pvp-playtesting/SKILL.md) | Roteiro de playtest, simulação de combate, ensaio em massa, teste de carga, relatório | Nenhum teste automatizado chega ao serviço de PvP |

### Produto, operação e identidade

| Skill | Para quê | Estado do assunto no projeto |
|---|---|---|
| [`competitive-benchmarking`](../../.claude/skills/competitive-benchmarking/SKILL.md) | Estudar outro jogo com método e fonte; porta da pesquisa em `Documentation/Research/Competitivo/` | Cinco relatórios, 370 fontes |
| [`game-monetization`](../../.claude/skills/game-monetization/SKILL.md) | Avaliar qualquer item ou serviço pago contra pay-to-win; riscos comerciais e legais | **Nada existe nem está aprovado** |
| [`live-operations`](../../.claude/skills/live-operations/SKILL.md) | Operar servidor competitivo: atualização, comunicação, incidente, punição, GMs, comunidade | **Nenhuma ferramenta de operação existe** |
| [`ip-independence`](../../.claude/skills/ip-independence/SKILL.md) | Referência × cópia, nomes e marcas, procedência e licença, quando pedir revisão especializada | Regras aprovadas no `CLAUDE.md` e na DEC-143; risco dos nomes do jogo original registrado |

## 3. Skills de procedimento (já existiam)

| Skill | Para quê |
|---|---|
| `mu` | Central de comando: ponto de entrada de qualquer pedido |
| `mu-retomar` / `mu-encerrar` | Abrir e fechar uma sessão de trabalho |
| `planejar-funcionalidade` | Planejar antes de qualquer código |
| `implementar-funcionalidade` | Implementar na ordem do projeto |
| `testes-automatizados` | Escrever e rodar os testes do servidor |
| `revisar-codigo` / `revisar-seguranca` | Revisão independente |
| `auditar-arquitetura` | Auditoria de arquitetura |
| `pesquisar-mecanica-mu` | Como é no MU original, com fontes |
| `decisao-estrategica` | Levar uma decisão de categoria A ao Diretor |
| `atualizar-documentacao` | Registrar uma entrega |
| `personagem-3d` | Criar e integrar personagens e animações |

## 4. Da lista pedida à lista final

O Diretor sugeriu 30 skills e mandou consolidar as que se sobrepõem. Ficaram 23 novas e uma já existente.

| Sugerida | Onde ficou | Por quê |
|---|---|---|
| mmorpg-game-design, competitive-pvp, pvp-balancing, combat-design, castle-siege, ranking-matchmaking, classic-progression, itemization-design, mmorpg-economy, player-retention, game-feel-juice, competitive-benchmarking, database-persistence, event-scheduling, pvp-playtesting, telemetry-analytics, live-operations, ip-independence, game-monetization | Skill própria, com o mesmo nome | Assunto com fronteira clara e uso próprio |
| territorial-warfare + guild-warfare | `guild-territorial-warfare` | Território não existe nem está aprovado; hoje é extensão da guerra de guildas, e as duas seriam sempre lidas juntas |
| world-boss-design + world-event-design | `world-bosses-events` | Boss de mundo não existe; as mesmas perguntas (respawn, loot, monopólio, anúncio) valem para evento e para boss |
| multiplayer-networking + multiplayer-performance | `multiplayer-netcode-performance` | Em batalha grande rede e desempenho são o mesmo problema (o custo nasce no que se manda a cada jogador) |
| server-authority + anti-cheat | `server-authority-anticheat` | Num projeto sem anti-cheat de cliente, a defesa contra trapaça *é* a validação do servidor |
| community-management | Parte de `live-operations` | Sem servidor aberto não há comunidade a gerir; hoje é um capítulo da operação |
| competitive-web-portal | Arquivo `references/portal-publico.md` de `ranking-matchmaking` | Não há portal, nem ranking para ele mostrar; vira skill quando houver decisão |
| automated-testing | Skill de procedimento `testes-automatizados`, que já existia | Recriar seria duplicar; `pvp-playtesting` cobre o que ela não cobre |

Cada skill pode ser desmembrada quando o assunto ganhar decisão e uso próprios ([`MANUTENCAO.md`](MANUTENCAO.md), seção 3).

## 5. Biblioteca de referências

| Relatório | Assunto | Fontes (A / B / C) |
|---|---|---|
| [`01_cercos_territorio_guildas.md`](../Research/Competitivo/01_cercos_territorio_guildas.md) | Cercos, território, guerra de guildas | 51 (19 / 31 / 1) |
| [`02_pvp_aberto_pk_spots_bosses.md`](../Research/Competitivo/02_pvp_aberto_pk_spots_bosses.md) | PvP aberto, PK, spots, bosses, eventos | 65 (25 / 28 / 12) |
| [`03_arenas_rankings_temporadas_balanceamento.md`](../Research/Competitivo/03_arenas_rankings_temporadas_balanceamento.md) | Arenas, rankings, temporadas, balanceamento | 78 (32 / 37 / 9) |
| [`04_economia_monetizacao_retencao_operacao.md`](../Research/Competitivo/04_economia_monetizacao_retencao_operacao.md) | Economia, monetização, retenção, operação | 110 (39 / 63 / 8) |
| [`05_engenharia_multijogador_competitivo.md`](../Research/Competitivo/05_engenharia_multijogador_competitivo.md) | Rede, anti-trapaça, persistência, agendamento, telemetria, testes | 66 (52 / 12 / 2) |

Grau A: fonte oficial ou do desenvolvedor. B: wiki mantida ou imprensa. C: relato ou fórum. **Mais da metade das 370 fontes foi lida só pelo trecho da busca** (sites bloquearam o acesso); cada relatório marca quais. O índice por assunto está em [`competitive-benchmarking/references/indice-da-pesquisa.md`](../../.claude/skills/competitive-benchmarking/references/indice-da-pesquisa.md).

O estado real do projeto que sustenta as skills está em [`AUDITORIA_SISTEMAS_COMPETITIVOS.md`](../Reports/2026-12-09_biblioteca_skills/AUDITORIA_SISTEMAS_COMPETITIVOS.md).

## Histórico

| Data | O que mudou | Por quê |
|---|---|---|
| 2026-12-09 | Criação: 23 skills de conhecimento | Missão da biblioteca central de skills |
