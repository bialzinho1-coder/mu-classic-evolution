---
name: player-retention
description: Avaliar o que segura e o que expulsa jogadores no MU Classic Evolution - funil do iniciante (primeira hora, primeira morte por jogador, primeiro grupo e guilda), rivalidade, obrigações diárias, catch-up e entrada tardia, PvP sem freio sobre novatos, população mínima e métricas (D1/D7/D30, coortes, churn). Use ao revisar qualquer proposta pelo efeito em quem chega ou em quem perde; hoje nada disso é medido.
user-invocable: false
---

# player-retention — o que segura e o que expulsa jogadores

## Identificação

| Campo | Valor |
|---|---|
| Nome | `player-retention` |
| O que é | Método para ler uma proposta ou um sistema pelo efeito em quem entra, em quem perde e em quem volta, e para dizer o que precisaria ser medido |
| Agentes responsáveis | `mu-game-designer` (funil e incentivos), `software-architect` (o que registrar), `qa-security-engineer` (roteiro de primeira hora no teste ao vivo), `project-critic` (contra a diretriz do Diretor) |
| Última revisão | 2026-12-09 |
| Versão | 1.4 |

## Finalidade

O Diretor quer "longevidade baseada na competição", manda avaliar a "acessibilidade para novos jogadores" e quer evitar "atividades obrigatórias repetitivas" (diretriz de 2026-12-09, oficialização pendente). Jogo competitivo depende de gente para competir: o caso-base do gênero é o Ultima Online, onde o PvP sem freio afastava "mais de 70%" dos novatos (R04 [84]; R02 [4]). Esta skill ensina a percorrer o funil do jogador com o jogo real, achar os pontos de saída e escrever o que medir. O projeto **não mede retenção hoje**; a skill não inventa número.

## Use quando / Não use quando

**Use quando:** uma proposta mexer no começo do jogo, na morte, na perda, em evento recorrente, em recompensa diária ou semanal, em quem fica para trás (catch-up, entrada tardia, servidor novo); quando alguém disser "isso vai afastar os novatos" ou "isso prende o jogador"; ao preparar um teste com jogadores reais; ao revisar uma skill de design no item "retenção".

**Não use quando:**
- a regra de PK, zona segura e proteção de iniciante em si: `competitive-pvp` (esta skill mede o efeito; aquela desenha a regra);
- curva de XP, tempo até o nível N, catch-up de progressão: `classic-progression`;
- evento, boss e invasão como conteúdo: `world-bosses-events`; cerco: `castle-siege`; guilda e guerra: `guild-territorial-warfare`;
- o que registrar, como e onde (eventos, painéis): `telemetry-analytics`;
- loja ou item pago: `game-monetization`; preço e Zen: `mmorpg-economy`;
- servidor novo, fusão e temporada como operação: `live-operations`;
- ranking, fila e população por balde: `ranking-matchmaking`;
- a proposta de mecânica em geral: `mmorpg-game-design`.

## Estado no projeto

Conferido em 2026-12-09. `P/` = `Server/src/MuClassicEvolution.Server.Persistence/`; `H/` = `Server/src/MuClassicEvolution.Server.Host/`.

**Não existe medida de retenção.** Só há `ILogger` (auditoria F); nenhum evento de entrada, saída, morte ou sessão é gravado de forma consultável. O banco guarda `Account.CreatedAt` e `LastLoginAt` (`P/Account.cs:15-17`; atualizado a cada login em `H/LoginService.cs:28`) e `Character.CreatedAt` (`P/Character.cs:78`): **o último login sobrescreve o anterior**, então D1/D7/D30 não podem ser reconstruídos depois. Registro: `telemetry-analytics`.

**Nunca houve jogadores reais**: no máximo 3 clientes juntos (auditoria F; `Documentation/PROJECT_STATUS.md:159`); a pendência "Balanceamento fino com jogadores reais" está em aberto (`Documentation/ROADMAP.md:198`).

**O que o novato encontra hoje** (detalhe no exemplo):

| Peça | Onde |
|---|---|
| Conta criada na própria tela de entrada, sem limite de contas | `H/LoginService.cs:45-64`; #134 |
| Até 5 personagens por conta; MG exige nível 220 e DL 250 na conta | `H/CharacterService.cs:17,70-81`; `P/ClassUnlockRules.cs:11-14`; #81 |
| Trocar de personagem sem novo login (Esc → "Selecionar personagem", 5 s) | `Client/Scripts/Game.SystemMenu.cs:133-161`; #192, aplicada, aguardando o Diretor ver no jogo |
| Nasce em Lorencia (a Elfa em Noria), com kit da classe e 0 Zen | `H/CharacterService.cs:33-48,89-126` |
| Monstros de Lorencia de nível 2 a 19 | `P/MonsterStats.cs:42-50` |
| PvP liberado fora da cidade **em qualquer nível**; só a cidade, a party e alguns eventos são protegidos | `H/WorldPvpService.cs:33-48`; `P/PkRules.cs:27-41` |
| Abaixo do nível 10, morrer não tira XP nem Zen — **é a única proteção de iniciante** | `P/PkRules.cs:29-30,78-82`; #94 |
| Quem mata um iniciante comum vira PK como com qualquer vítima | `P/PkRules.cs:54-58` |
| Guardas atacam PK nas entradas de Lorencia (o do norte fica na ponta de fora da ponte desde a #189) | `P/MonsterCatalog.cs:78-82`; #108, #189 |
| Eventos a partir do nível 15 (MG/DL 10-15) | `P/BloodCastleRules.cs:37-40`; `P/ChaosCastleRules.cs:28-31`; `P/DevilSquareRules.cs:27-30` |
| Primeira missão só no nível 150; guilda só se cria no nível 100 | `P/QuestRules.cs:31-34`; `H/GuildService.cs:15-16` |
| Party de até 5 com bônus de XP | `H/PartyRegistry.cs:10-14,127-130` |

**Não existe:** imunidade de iniciante contra PvP, regra por diferença de nível, missão de começo, tutorial, recompensa diária, catch-up, servidor novo ou temporada (auditoria G; `classic-progression` para catch-up).

**Não aprovado e espera o Diretor:** quanto da retenção de novatos o projeto aceita perder para o PvP aberto (R04 §6 pergunta 17); definição de jogador ativo e novo (pergunta 16); qualquer mecanismo de catch-up, de entrada tardia ou de recompensa recorrente. Proposta é categoria A.

## Fundamentos

- **Funil:** criar conta → criar personagem → primeira caça → primeira morte → primeiro grupo → primeira guilda → primeiro evento → primeiro PvP com chance. Cada passo tem uma taxa de passagem; o ponto de saída é onde a taxa cai.
- **Evento-gatilho:** a CCP trata a primeira perda de nave como o momento em que o novato decide ficar ou sair (R04 [18], trecho). Aqui o equivalente é a **primeira morte para outro jogador**.
- **PvP sem freio custa população:** UO (70% dos novatos, população dobrou com o Trammel), New World 2020, BDO Coreia 2023 (R02 §4 antipadrão 1).
- **Obrigação diária repetitiva** está na lista "evitar" do Diretor; recompensa diária cria hábito e cobrança ao mesmo tempo (Hipótese: a pesquisa não mediu).
- **Métricas:** D1/D7/D30 por coorte do dia 0; DAU/MAU; churn; retenção por evento-gatilho (R04 §3c). As medianas de mercado são de **mobile** e não servem de meta (R04 [104] (trecho)).
- Conceitos, catch-up, população mínima e mercado: `references/fundamentos.md`.

## Procedimento

1. **Situar a proposta no funil**: que passo ela toca e para quem (novato, perdedor, veterano, quem chega tarde). Produz: linha do funil afetada.
2. **Percorrer o passo com o jogo de hoje**, citando arquivo:linha (modelo no exemplo). Produz: tabela "o que acontece / onde pode sair".
3. **Listar os pontos de saída** com a causa provável e se a causa é aprovada (#) ou não existe. Produz: tabela de saídas.
4. **Separar o que a proposta melhora, piora e não toca**, com o precedente de mercado (tabela de `references/fundamentos.md`) marcado Confirmado ou Hipótese.
5. **Conferir contra a diretriz**: cria obrigação diária? exclui quem não pode no horário? protege o novato sem tirar o perigo do mundo?
6. **Escrever o plano de medida**: métrica, definição, coorte, evento a registrar, quem registra (`telemetry-analytics`), quanto tempo até ler. Sem telemetria, dizer que a proposta não pode ser avaliada depois.
7. **Filtro das dez perguntas** (`mmorpg-game-design`); efeito no PvP (`competitive-pvp`), na progressão (`classic-progression`), na economia (`mmorpg-economy`).
8. **Levar ao Diretor** o que for categoria A (`decisao-estrategica`), com as perguntas da pesquisa.

## Como analisar

- **Por ator, não por média:** novato até o nível 10, entre 10 e 100 (sem guilda própria), perdedor recorrente (morre mais do que mata), veterano, quem chega um mês depois.
- **Custo de uma morte para o novato** = tempo de volta + perda (nada abaixo do 10; 2% de XP e Zen depois, `P/PkRules.cs:74-82`) + risco de repetir. Tempo de volta é medida de playtest.
- **Custo para o agressor** = PK por 3 h jogando, guardas, sem NPC (`P/PkRules.cs:18`; `competitive-pvp`).
- **Rivalidade:** quem tem um rival definido (guilda inimiga, guerra #98, hostilidade #111, castelo #103) tem motivo para voltar; quem só perde não tem. O efeito em retenção não foi medido em nenhuma fonte da pesquisa (Hipótese).
- **Obrigações:** contar quantas atividades têm horário fixo ou recompensa que se perde se faltar (eventos a cada 1-2 h, invasões a cada 4 h, cerco semanal). Muitas com perda por falta = obrigação.
- **População mínima:** para cada sistema competitivo, quantos jogadores por faixa e por horário ele precisa (conta de fila em `ranking-matchmaking`). Abaixo disso, o sistema vazio afasta mais do que segura.

## Boas práticas e erros comuns

| Erro | Por que acontece | O que fazer |
|---|---|---|
| Dizer que há proteção de iniciante | "Nível 10" está no código | É só a falta de perda; ele pode ser morto |
| Usar D1 ~22% como meta | Número aparece na fonte | É mobile; definir a meta só com dado do próprio jogo |
| Concluir retenção sem medida | Projeto sem telemetria | Escrever o plano de medida e "não medido" |
| Combater toda morte de novato | Leitura de UO | A diretriz pede "competitividade entre jogadores" e "disputas por spots e recursos" e manda avaliar a "acessibilidade para novos jogadores": medir quanto a morte do novato custa e levar ao Diretor quanto aceitar, sem zerar o PvP por conta própria |
| Recompensa diária para "prender" | Padrão comum do mercado | Conferir contra "evitar obrigações repetitivas" |
| Catch-up que passa o veterano | Pressa em reter quem chegou tarde | Catch-up que encurta sem ultrapassar (R04 [25] (trecho)) |
| Achar que guilda resolve o começo | Guilda é forte no MU | Guilda só nasce no 100; o novato depende de convite |

## Riscos

| Risco | Sinal que antecipa |
|---|---|
| Novatos saindo depois da primeira morte por jogador | Retenção D7 de quem morreu para jogador antes do nível N menor que a de quem não morreu |
| Matança de iniciantes como esporte | Mortes PvP com grande diferença de nível; poucos agressores concentrando as mortes |
| Conteúdo acabando antes do PvP de verdade | Personagens parados numa faixa de nível; mapas vazios acima de ~52 (`classic-progression`) |
| Obrigação diária | Sessões curtas só no horário de evento; queda de sessão depois do evento |
| Sistema competitivo vazio | Eventos com poucos inscritos; fila sem par; cerco com as mesmas guildas |
| Perdedor permanente (comercial) | Guildas que perdem o cerco somem em 1-4 semanas (`castle-siege`) |
| Decidir sem dado | Nenhum evento registrado no lançamento |

## Qualidade, aceitação e métricas

- **Bom trabalho:** funil percorrido com o jogo real e arquivo:linha; pontos de saída com causa; efeito separado por ator; precedente com fonte e grau; plano de medida completo; nenhum número de retenção inventado.
- **Pronto quando:** `checklists/validacao.md` todo "sim".
- **Medir depois:** D1/D7/D30 por coorte; tempo até nível 10, 15, 100; retenção de quem morreu para jogador × não morreu (R02 §5; R04 §6); passagem do funil (primeiro grupo, guilda, evento); churn depois de cerco e de evento; DAU/MAU; pico de simultâneos por horário.

## Arquivos de apoio

- `references/fundamentos.md` — leia ao montar a análise: funil, gatilhos, rivalidade, obrigações, catch-up, população, métricas com definição, mercado.
- `examples/primeira-hora-de-um-personagem-novo.md` — leia antes de analisar qualquer proposta de começo de jogo: a primeira hora real, os pontos de saída e o que medir.
- `checklists/validacao.md` — confira antes de entregar.

## Fontes

- `Documentation/Research/Competitivo/04_economia_monetizacao_retencao_operacao.md` (§1 itens 12-13, §2e, §3c, §4f, §6 perguntas 16-18, métricas, bibliografia [18][19][25][26][27][35][36][42][51][73][83][84][85][104] (C: [19]; trecho: [18][19][25][26][27][35][36][42][73][104])).
- `Documentation/Research/Competitivo/02_pvp_aberto_pk_spots_bosses.md` (§1 itens 1-3, 13; §2(b); §3.4, 3.9, 3.13; §4 antipadrões 1-2; §5 perguntas 7-8 e métricas; [1][4][18][45][49][50][61][65] (trecho: [50][65])).
- Auditoria de 2026-12-09 (A, F, G); decisões #81, #94, #98, #103, #108, #111, #134.

## Histórico

| Data | O que mudou | Por quê |
|---|---|---|
| 2026-12-09 | Criação (v1.0) | Missão da biblioteca de skills; retenção e telemetria são lacunas (auditoria G) |
| 2026-12-09 | Versão 1.1: (trecho)/(C) nas citações de pesquisa e legenda em `references/fundamentos.md`; frase "o Diretor quer mundo perigoso" trocada pelas palavras dele; descrição encurtada | Revisão do `project-critic` de 2026-12-09 (`Documentation/Reports/2026-12-09_biblioteca_skills/CRITICA_BIBLIOTECA.md`) |
| 2026-12-09 | Versão 1.2: guarda norte de Lorencia na ponta de fora da ponte | Promoção da Lorencia nova (decisão #189, aguardando o Diretor ver no jogo) |
| 2026-12-09 | Versão 1.3: "Estado no projeto" com o "Selecionar personagem" (#192): trocar de personagem sem novo login; citações `arquivo:linha` recalculadas a partir do último commit (comparação linha a linha, sem deslocar duas vezes), cobrindo o código das #189 a #192 sem commit | Decisão #192 (aplicada, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
| 2026-12-09 | Versão 1.4: Citações `arquivo:linha` recalculadas a partir do último commit, cobrindo o código das #193 a #196 sem commit (duas armas, habilidades no clique, lojas); as que caíram em linha mudada foram conferidas à mão; nenhum texto mudou | Decisões #193 a #197 (aplicadas, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
