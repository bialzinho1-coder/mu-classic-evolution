---
name: guild-territorial-warfare
description: Analisar guildas, alianças, guerra de guildas, hostilidade entre alianças e pontuação de guilda no MU Classic Evolution, e avaliar propostas não aprovadas de território, fortalezas, postos avançados e objetivos secundários (monopólio, número, guilda pequena, manutenção, horário). Use ao mexer em qualquer regra de guilda ou ao receber uma ideia de guerra territorial.
user-invocable: false
---

# Guildas e guerra territorial — análise e avaliação

## Identificação

| Campo | Valor |
|---|---|
| Nome | `guild-territorial-warfare` |
| O que é | Como ler os sistemas de guilda que existem e como avaliar uma proposta de território sem decidir pelo Diretor |
| Agentes responsáveis | `mu-game-designer` (regra), `backend-multiplayer-engineer` (código), `software-architect` (persistência e estado), `qa-security-engineer` (abuso) |
| Última revisão | 2026-12-09 |
| Versão | 1.2 |

## Finalidade

"Rivalidades entre guildas" e "guerras territoriais" estão na diretriz do Diretor de 2026-12-09 (oficialização pendente). O projeto tem guilda, aliança, guerra de 60 min e hostilidade, mas a guerra some num reinício, a pontuação aprovada nunca é escrita e não há território além do castelo. A skill ensina a medir o que existe, a reconhecer o que está quebrado entre documento e código e a julgar uma proposta de território pelo efeito em monopólio, número e guilda pequena, sem propor regra.

## Use quando / Não use quando

Use quando:
- for mexer em criação, tamanho, convite, aliança, guerra, hostilidade ou pontuação de guilda;
- chegar uma ideia de território, fortaleza, posto avançado, objetivo secundário ou recompensa de guilda;
- for explicar por que uma aliança domina ou por que guildas pequenas somem.

Não use quando (vá para):
- o castelo, a seleção das 3 guildas, o selo, o imposto → `castle-siege`;
- PK, legítima defesa, spots e caravanas fora de guerra → `competitive-pvp`;
- placar ou ranking de guildas, temporadas → `ranking-matchmaking`;
- bosses e eventos disputados por guildas → `world-bosses-events`;
- guardar a guerra no banco, transação → `database-persistence`; relógio → `event-scheduling`;
- filtro e ficha de proposta → `mmorpg-game-design`; levar ao Diretor → `decisao-estrategica`.

## Estado no projeto

Aprovado: **#18** (guildas, aliança de até 4, guerra 60 min com 24 h de espera), **#19** (pontuação +100/+50/+10), **#82** (tamanho pela fórmula do original), **#97** (guilda no jogo, emblema, convite com aceite), **#98** (guerra de guildas), **#103** (aliança com consentimento, sem troca durante o cerco), **#111** (hostilidade entre alianças).

Implementado (conferido em 2026-12-09; `Host/` = `Server/src/MuClassicEvolution.Server.Host/`, `Persistence/` = `Server/src/MuClassicEvolution.Server.Persistence/`):

| Peça | Onde |
|---|---|
| Criar: nível 100, 1 milhão de Zen, nome até 8 letras/números, único, no NPC de Devias | `Host/GuildService.cs:15-67`; `Host/GuildWorldService.cs:64-81` |
| Hierarquia só Mestre e Membro; mestre que sai dissolve a guilda | `Persistence/Guild.cs:3-7`; `GuildService.cs:170-187` |
| Tamanho `nível do mestre/10 (+ Comando/10 no Dark Lord)`, entre 10 e 80 | `Persistence/DarkLordRules.cs:156-163`; `GuildService.cs:116-123` |
| Convite com aceite (30 s) | `GuildWorldService.cs:83-110` |
| Aliança de até 4 guildas, pedido e aceite (60 s), sem troca durante a batalha do cerco; sair não tem espera | `GuildService.cs:196-262`; `GuildWorldService.cs:58,166-205` |
| Guerra: mestre declara, o outro aceita online; 60 min; 24 h de espera entre o par; uma por guilda; sem PK e sem penalidade; vence quem matou mais; **sem recompensa**; **só em memória** | `Host/GuildWarService.cs:14-16,31-33,108-174`; `GuildWorldService.cs:132-163`; `WorldPvpService.cs:152-155` |
| Hostilidade: lado = aliança ou guilda; aceite; uma por vez; gravada no banco; mata sem PK, **com** penalidade de morte | `GuildWarService.cs:43-90`; `GuildWorldService.cs:216-272`; `Guild.cs:37-43`; `WorldPvpService.cs:157-158` |
| Testes: `GuildWarTests` (3, regras da guerra); hostilidade e serviço sem teste | `Server/tests/MuClassicEvolution.Server.Gameplay.Tests/GuildWarTests.cs` |

Divergências conhecidas (auditoria, seção H; a correção espera o Diretor):
- **H-7**: `Guild.Score` existe (`Guild.cs:28`) e ninguém escreve nele; a #19 está aprovada sem efeito.
- **H-8**: `GUILDS.md:14` e a #18 dizem 100 membros; o código usa o teto de 80 da #82 (`DarkLordRules.cs:160`). O 100 sobra como valor de reserva em `GuildService.cs:17`.
- **H-6** (inscrição do cerco pelo GDD) é de `castle-siege`.

Não existe: mestre da aliança (qualquer mestre decide, pendência da #111), cargos intermediários, guerra persistida, recompensa de guerra, ranking de guilda, território, fortaleza, posto avançado, objetivo secundário, custo de manutenção de guilda.

**Não aprovado**: território, fortalezas, postos avançados e objetivos secundários (auditoria, seção G). Toda proposta sobre eles é **categoria A** (`decisao-estrategica`).

## Fundamentos

- **Lado**: a unidade de conflito é a aliança, ou a guilda sem aliança (`GuildWarService.SideOf`). Guerra é entre guildas; hostilidade é entre lados.
- **Custo do conflito**: guerra não custa nada (sem PK, sem perda); hostilidade custa a penalidade de morte; PvP comum custa PK. Saber qual vale antes de prever comportamento.
- **Monopólio por bloco**: limite formal de aliança é contornado por pacto informal; custo que cresce com o domínio é a alternativa citada (pesquisa 01, P4, A8, [13][14]).
- **Guilda pequena**: o que ela tem para disputar quando não vence o grande (P5).
- Definições com medida e o mercado: `references/fundamentos.md`.

## Procedimento

1. **Ler o estado real** nos arquivos acima e nas linhas das decisões. Produzir: o que a tarefa toca, com arquivo:linha.
2. **Classificar o pedido**: liga ou revê uma regra aprovada que está sem efeito no código (ex.: H-7, a pontuação #19: a skill registra a divergência e espera o Diretor, não corrige), muda uma aprovada, ou cria algo não aprovado (território). Produzir: categoria A/B/C.
3. **Mapear os atores**: guilda grande, média, pequena, sem guilda, aliança cheia, lado hostil. Produzir: tabela de incentivos.
4. **Medir o que existe** (ou deixar símbolo): tamanho das guildas, alianças cheias, guerras por semana, hostilidades ativas, mortes por tipo de conflito.
5. **Para proposta de território**, preencher `templates/ficha-proposta-territorial.md`: monopólio, vantagem numérica, o que sobra para a pequena, manutenção, horário, estado no reinício, carga técnica.
6. **Comparar com o mercado** (pesquisa 01: P1–P10, A1–A8) com o número da bibliografia.
7. **Filtro das dez perguntas** (`mmorpg-game-design`), impacto em economia (`mmorpg-economy`) e em retenção (`player-retention`).
8. **Fechar com perguntas e medidas** para o Diretor; proposta não aprovada vai por `decisao-estrategica`.

## Como analisar

- **Tamanho e número**: com teto de 80 por guilda e 4 por aliança, um lado chega a 320 membros. Quantos lados chegam perto disso? O que fazem as guildas fora de aliança (pacto informal, [01, 13])?
- **Guerra**: é usada? Quantas por semana, duração média até alguém parar de lutar, quantas terminam 0×0. Sem recompensa e sem persistência, é ferramenta social; mudar isso muda o incentivo (abate combinado entre amigos vira problema se o abate passar a valer algo).
- **Hostilidade**: quantos lados ficam hostis e por quanto tempo; quantas mortes por hostilidade × PvP comum. A penalidade de morte continua: quem perde paga XP e Zen.
- **Pontuação (#19)**: antes de ligar, pergunte onde ela seria usada (só prestígio, segundo `RESET_AND_EVENTS.md`), como seria manipulada (+10 por abate pode ser farmado com personagens de amigos) e onde se veria (`ranking-matchmaking`).
- **Proposta territorial**: quem pode atacar, quando, com quantos; quanto o dono ganha e se isso volta como poder (A4); o que a guilda pequena ganha perdendo; quanto custa manter; o que o servidor aguenta.

## Boas práticas e erros comuns

| Erro | Por que acontece | O que fazer |
|---|---|---|
| Dizer que a guilda tem 100 membros | `GUILDS.md` e #18 | Citar a #82 e `DarkLordRules.cs:160`; registrar H-8 |
| Tratar a pontuação como funcionando | O campo existe | H-7: ninguém escreve; ligar é decisão do Diretor |
| Esquecer que a guerra some no reinício | Não aparece no jogo | Citar `GuildWarService` em memória (#98) |
| Confundir guerra e hostilidade | As duas tiram o PK | Hostilidade mantém a penalidade de morte |
| Propor teto de aliança como solução | Parece simples | Ver A8: Albion abandonou em 6 dias; TL cortou 4→2 sem dado publicado [01, 13][14][45] |
| Apresentar território como "evolução natural" | A diretriz cita guerras territoriais | É não aprovado: análise, não regra |

## Riscos

| Risco | Sinal que antecipa |
|---|---|
| Bloco único domina tudo | Uma aliança com 4 guildas perto de 80 membros e as outras sem aliança |
| Guilda pequena desaparece | Guildas com menos de 20 membros caindo mês a mês |
| Guerra combinada para farmar algo que valha ponto | Pares de guildas que guerreiam toda vez que a espera acaba |
| Perda de estado num reinício | Guerra anunciada e sem resultado anunciado |
| Mestre ausente trava a guilda | Pedidos que exigem o mestre online e expiram |
| Comercial: território mal desenhado concentra o servidor em um lado | Inscritos e participantes caindo depois de cada vitória do mesmo bloco |

## Qualidade, aceitação e métricas

Pronta quando: separa aprovado, implementado, divergente, não existente e não aprovado; cita arquivo:linha conferido; mostra incentivos de grande, média, pequena e sem guilda; mede ou deixa símbolo; termina em perguntas. Métricas a pedir (`telemetry-analytics`): tamanho de guilda (distribuição), alianças por tamanho, guerras declaradas/aceitas/terminadas e placares, hostilidades ativas e duração, mortes por tipo de conflito (guerra, hostilidade, cerco, comum), guildas criadas e dissolvidas por semana, retenção de membros de guildas que perderam.

## Arquivos de apoio

- `references/fundamentos.md` — leia ao analisar: conceitos com medida, mercado, padrões e antipadrões de território.
- `examples/guerra-hostilidade-e-pontuacao.md` — leia antes da primeira análise: a guerra, a hostilidade e a pontuação reais.
- `templates/ficha-proposta-territorial.md` — use para avaliar qualquer ideia de território, fortaleza ou posto avançado.
- `checklists/validacao.md` — confira antes de entregar.

## Fontes

- `Documentation/Research/Competitivo/01_cercos_territorio_guildas.md` (seções 1, 2, 3.3, 3.6, 3.11–3.14, 4, 5; bibliografia [7][8][10][12][13][14][16][17][29][30][43][45][48][49] (C: [48]; trecho: [48])).
- `Documentation/Reports/2026-12-09_biblioteca_skills/AUDITORIA_SISTEMAS_COMPETITIVOS.md` (B, G, H).
- `Documentation/GUILDS.md`, `Documentation/RESET_AND_EVENTS.md`; `DECISIONS.md` #18, #19, #82, #97, #98, #103, #111.

## Histórico

| Data | Mudança | Motivo |
|---|---|---|
| 2026-12-09 | Versão 1.0 | Biblioteca de skills competitivas (missão do Diretor de 2026-12-09) |
| 2026-12-09 | Versão 1.1: (trecho)/(C) nas citações de pesquisa e legenda em `references/fundamentos.md`; passo 2 sem "corrigir" a H-7 (registra e espera o Diretor); ficha como anexo | Revisão do `project-critic` de 2026-12-09 (`Documentation/Reports/2026-12-09_biblioteca_skills/CRITICA_BIBLIOTECA.md`) |
| 2026-12-09 | Versão 1.2: Citações `arquivo:linha` recalculadas a partir do último commit, cobrindo o código das #193 a #196 sem commit (duas armas, habilidades no clique, lojas); as que caíram em linha mudada foram conferidas à mão; nenhum texto mudou | Decisões #193 a #197 (aplicadas, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
