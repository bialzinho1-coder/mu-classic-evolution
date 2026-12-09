# Matriz de agentes × skills de conhecimento

> Catálogo: [`CATALOGO.md`](CATALOGO.md) · Formato: [`MODELO_DE_SKILL.md`](MODELO_DE_SKILL.md) · Manutenção: [`MANUTENCAO.md`](MANUTENCAO.md) · Equipe: [`../Workflows/EQUIPE.md`](../Workflows/EQUIPE.md)
>
> Criada em 2026-12-09. Diz quais skills cada agente deve ler, quem revisa o trabalho de quem, onde está a verdade de cada assunto e o que espera a aprovação do Diretor.

## 1. Como as skills chegam ao agente

Conferido na documentação oficial do Claude Code (versão 2.1.332, em 2026-12-09):

- O campo `skills:` do agente **injeta o texto inteiro** de cada skill listada quando o agente nasce. Serve para o que o agente precisa em toda tarefa, e custa contexto em todas elas.
- Um agente **não herda** as skills da conversa principal. Os agentes do projeto que têm lista `tools:` (arquiteto, backend, QA, designer, documentação, crítico, batedor) não têm a ferramenta `Skill`; todos têm `Read`.
- A listagem de descrições que a conversa principal recebe tem orçamento curto (cerca de 1% do contexto); descrições longas ou em excesso são cortadas.

Por isso a regra do projeto é:

1. **Pré-carregar o mínimo.** Só uma skill de conhecimento é pré-carregada: `mmorpg-game-design` no `mu-game-designer`, porque o filtro das dez perguntas vale para toda tarefa dele. As skills de procedimento que cada agente já carregava continuam como estavam.
2. **O resto é lido sob demanda, com `Read`**, pelo caminho `.claude/skills/<nome>/SKILL.md`. Cada agente tem, no próprio arquivo, a seção "Biblioteca de conhecimento" com a tabela "quando a tarefa for X, leia Y".
3. **Arquivos de apoio só quando o `SKILL.md` mandar** (carregamento progressivo: `references/`, `examples/`, `templates/`, `checklists/`).
4. **O Game Director indica a skill no pedido** ao delegar ("leia `castle-siege` antes"), além da tabela do agente.
5. As skills de conhecimento têm `user-invocable: false`: não aparecem no menu de barra, mas a conversa principal pode usá-las pela descrição.

## 2. Matriz

**O** = obrigatória quando a tarefa toca o assunto · **o** = opcional (consulta) · **P** = pré-carregada · **R** = revisa entregas feitas com a skill · vazio = não usa.

Agentes: **GD** Game Director (conversa principal) · **DES** `mu-game-designer` · **ARQ** `software-architect` · **BE** `backend-multiplayer-engineer` · **QA** `qa-security-engineer` · **DOC** `documentation-research-specialist` · **BAT** `github-scout` · **P3D** `character-3d-specialist` · **VFX** `vfx-specialist` · **CRI** `project-critic`.

| Skill | GD | DES | ARQ | BE | QA | DOC | BAT | P3D | VFX | CRI |
|---|---|---|---|---|---|---|---|---|---|---|
| `mmorpg-game-design` | O | P | o | | | o | | | | R |
| `competitive-benchmarking` | o | O | | | | O | o | | | R |
| `combat-design` | o | O | o | O | R | | | o | O | |
| `pvp-balancing` | o | O | | O | R | | | | | |
| `pvp-playtesting` | o | o | | o | O | | | | | R |
| `competitive-pvp` | o | O | | O | R | | | | | |
| `castle-siege` | o | O | o | O | R | | | | | |
| `guild-territorial-warfare` | o | O | o | O | R | | | | | |
| `world-bosses-events` | o | O | | O | R | | | | | |
| `ranking-matchmaking` | o | O | o | o | R | | | | | |
| `classic-progression` | o | O | | O | R | | | | | |
| `itemization-design` | o | O | | O | R | | | | | |
| `mmorpg-economy` | o | O | o | O | R | | | | | |
| `game-monetization` | O | O | | | | o | | | | R |
| `player-retention` | O | O | | | | o | | | | R |
| `game-feel-juice` | | o | | | | | | O | O | R |
| `multiplayer-netcode-performance` | o | | O | O | R | o | o | | | |
| `server-authority-anticheat` | o | | O | O | O, R | | | | | |
| `database-persistence` | o | | O | O | O, R | | o | | | |
| `event-scheduling` | o | | O | O | R | | o | | | |
| `telemetry-analytics` | o | o | O | O | o | o | o | | | |
| `live-operations` | O | | o | o | o | o | | | | R |
| `ip-independence` | O | O | | | | O | O | O | O | R |

Leitura da matriz:

- **Quem escreve com a skill não é quem revisa.** Design (linhas de `combat-design` a `mmorpg-economy`): o designer propõe, o backend implementa, o QA revisa regra, teste e abuso. Engenharia: o arquiteto analisa, o backend implementa, o QA revisa. Produto e identidade: o Game Director conduz, o crítico confere contra as palavras do Diretor.
- O backend lê a skill de design **só na seção "Estado no projeto"** do sistema em que vai mexer: é o resumo conferido do que o código faz e do que está aprovado.
- O crítico não usa a skill para criar: usa a `checklists/validacao.md` dela para conferir.

## 3. Por tipo de tarefa

| Tarefa | Quem conduz | Skills obrigatórias | Quem revisa |
|---|---|---|---|
| Ideia ou proposta de mecânica | Game Director → `mu-game-designer` | `mmorpg-game-design` + a skill do sistema | `project-critic`; decisão do Diretor (categoria A) |
| Habilidade ou regra de combate nova ou alterada | `mu-game-designer` → `backend-multiplayer-engineer` | `combat-design`, `pvp-balancing`; efeito e gesto: `game-feel-juice` | `qa-security-engineer` |
| Ajuste de balanceamento | `mu-game-designer` | `pvp-balancing`, `pvp-playtesting` | `qa-security-engineer`; valor novo espera o Diretor |
| Mudança no cerco, guilda, evento ou PK | `mu-game-designer` → `backend-multiplayer-engineer` | a skill do sistema; `event-scheduling` se toca horário | `qa-security-engineer` |
| Ranking, temporada, arena, território, boss de mundo (não aprovados) | `mu-game-designer` | `ranking-matchmaking` / `guild-territorial-warfare` / `world-bosses-events`, `competitive-benchmarking` | Diretor decide antes de qualquer código |
| Item, drop, preço, recompensa | `mu-game-designer` | `itemization-design`, `mmorpg-economy` | `qa-security-engineer` |
| Mensagem nova do protocolo | `software-architect` → `backend-multiplayer-engineer` | `server-authority-anticheat` (lista de mensagem nova), `multiplayer-netcode-performance` | `qa-security-engineer` (skill `revisar-seguranca`) |
| Código que move item ou Zen | `backend-multiplayer-engineer` | `database-persistence` | `qa-security-engineer` |
| Teste com muitos jogadores | `qa-security-engineer` | `pvp-playtesting`, `multiplayer-netcode-performance`, `telemetry-analytics` | `software-architect` |
| Pesquisa de mercado | `documentation-research-specialist` | `competitive-benchmarking`, `ip-independence` | Game Director (amostra de fontes) |
| Recurso de terceiros | `github-scout` | `ip-independence` | Game Director; download espera o Diretor |
| Animação ou efeito de golpe | `character-3d-specialist` / `vfx-specialist` | `game-feel-juice` | `project-critic`; visual espera o Diretor |
| Abrir o servidor a jogadores de fora | Game Director | `live-operations`, `server-authority-anticheat`, `database-persistence`, `player-retention` | Diretor |
| Qualquer coisa paga | Game Director | `game-monetization` | Diretor (e especialista jurídico, se a skill mandar) |

## 4. Fontes de verdade

Quando duas fontes divergem, vale a de cima.

| Assunto | Fonte de verdade | Depois |
|---|---|---|
| O que o Diretor decidiu | `Documentation/DECISIONS.md` (linha `\| N \|`, achada pelo `Decisions/INDEX.md`) e os registros `Decisions/DEC-*.md` | `CLAUDE.md` (decisões fixas) |
| O que o jogo faz | O código do servidor (`Server/src/`) e os testes | A seção "Estado no projeto" da skill (resumo conferido, com data) |
| Em que pé o projeto está | `Documentation/PROJECT_STATUS.md` | `ROADMAP.md` |
| Onde mora cada sistema | `Documentation/Architecture/MAPA_DO_CODIGO.md` | |
| Como é no MU original | Pesquisa do `mu-game-designer` (skill `pesquisar-mecanica-mu`), marcada Confirmado ou Hipótese | |
| O que outros jogos fizeram | `Documentation/Research/Competitivo/` (com grau da fonte) | `references/fundamentos.md` das skills |
| Procedência e licença de recursos | `Documentation/TERCEIROS.md` | |
| Divergências documento × código conhecidas | `Documentation/Reports/2026-12-09_biblioteca_skills/AUDITORIA_SISTEMAS_COMPETITIVOS.md`, seção H, e a seção "Estado no projeto" das skills | |

O `GDD.md` e os documentos de design (`COMBAT_AND_ITEMS.md`, `RESET_AND_EVENTS.md`, `GUILDS.md`, `WORLD_CONTENT.md`) estão **desatualizados em pontos conhecidos**; não são fonte de fórmula nem de número enquanto a correção não for feita.

## 5. O que sempre espera o Diretor

Nenhum agente, nem o Game Director, faz por conta própria:

- aprovar, mudar ou oficializar visão, classe, mecânica, regra de combate, progressão ou valor de balanceamento (categoria A, uma por vez, skill `decisao-estrategica`);
- implementar sistema que as skills marcam **não aprovado**: território, fortalezas, caravanas, recompensa por cabeça, ranking, temporada, arena, duelo, campeão por classe, boss de mundo, monetização, portal público, telemetria com dado de jogador, ferramenta de GM e punição;
- corrigir divergência entre regra aprovada e código quando a correção muda o jogo para o jogador;
- trocar o modelo de rede, o transporte, o banco ou adotar dependência nova;
- criar, trocar ou excluir agente;
- crédito pago, download, commit e push; mudança de nome ou de identidade do jogo; qualquer ponto que uma skill mande "levar a especialista" (jurídico, dados pessoais).

## 6. O que os agentes não assumem

- **Skill não é decisão.** Texto de skill, exemplo trabalhado e ficha preenchida não aprovam nada. O exemplo usa dado real para mostrar o método; não é regra.
- **Pesquisa não é recomendação.** "O jogo X faz assim" entra como referência com época, fonte e o que deu errado; nunca como motivo suficiente para fazer igual.
- **Hipótese fica marcada.** O que a skill traz como Hipótese ou "a confirmar com teste" não é tratado como fato nem como defeito confirmado.

## Histórico

| Data | O que mudou | Por quê |
|---|---|---|
| 2026-12-09 | Criação; seção "Biblioteca de conhecimento" nos nove agentes; `mmorpg-game-design` pré-carregada no `mu-game-designer` | Missão da biblioteca central de skills |
