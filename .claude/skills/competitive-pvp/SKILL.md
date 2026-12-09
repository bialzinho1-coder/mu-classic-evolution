---
name: competitive-pvp
description: Analisar o PvP de mundo aberto do MU Classic Evolution (onde se pode atacar, PK e penalidades, legítima defesa, proteção de iniciante, disputa de spots) e avaliar propostas não aprovadas de caçador de recompensa, caravana e controle de recursos, pesando griefing contra mundo perigoso. Use ao mexer em PK, zona segura, penalidade de morte ou spots, ou ao receber uma ideia de PvP aberto.
user-invocable: false
---

# PvP de mundo aberto — PK, spots e sistemas de risco

## Identificação

| Campo | Valor |
|---|---|
| Nome | `competitive-pvp` |
| O que é | Como ler o PvP aberto e a escada de PK que existem e como avaliar uma proposta de risco no mundo, propondo medidas e métricas, não regras |
| Agentes responsáveis | `mu-game-designer` (regra e original), `backend-multiplayer-engineer` (código), `qa-security-engineer` (abuso e teste) |
| Última revisão | 2026-12-09 |
| Versão | 1.5 |

## Finalidade

"Competitividade entre jogadores" e "disputas por spots e recursos" estão na diretriz do Diretor de 2026-12-09 (oficialização pendente). O PvP aberto do projeto está aprovado como no original (#94), mas o serviço que o executa não tem teste e a proteção de iniciante é só a falta de penalidade abaixo do nível 10. O risco é duplo: um mundo sem custo para o agressor expulsa novatos (pesquisa 02, [1][4]), e um mundo sem perigo perde o motivo de PvP. A skill ensina a medir onde o projeto está entre os dois e a levar opções ao Diretor.

## Use quando / Não use quando

Use quando:
- for mexer em zona segura, PK, legítima defesa, penalidade de morte, guardas da cidade ou proteção de iniciante;
- houver queixa de griefing, de matança de iniciantes ou de briga por spot;
- chegar ideia de caçador de recompensa, caravana, controle de recurso ou zona de risco.

Não use quando (vá para):
- guerra de guildas e hostilidade (o desvio de PK delas) → `guild-territorial-warfare`;
- cerco → `castle-siege`; invasões e eventos → `world-bosses-events`;
- dano, TTK, quem vence quem → `pvp-balancing`; habilidade ou controle → `combat-design`;
- movimento, alcance e recarga que o servidor não confere → `server-authority-anticheat`;
- retenção de novatos → `player-retention`; punição de jogador e GM → `live-operations`;
- registrar mortes e spots → `telemetry-analytics`; filtro e ficha → `mmorpg-game-design`.

## Estado no projeto

Aprovado: **#94** (PvP aberto e PK como no original), **#106** (PvP com tudo o que vale contra monstro), **#108** (guardas da cidade atacam PK; título de herói ficou de fora), **#118** (zona segura de Lorencia pela área do original).

Implementado (conferido em 2026-12-09; `Persistence/` = `Server/src/MuClassicEvolution.Server.Persistence/`, `Host/` = `Server/src/MuClassicEvolution.Server.Host/`):

| Peça | Onde |
|---|---|
| Onde não há PvP: cidade (área do original ou raio de 160), própria party, aliado no cerco, Blood Castle e Devil Square | `Persistence/PkRules.cs:27,34-41`; `Host/WorldPvpService.cs:33-48` |
| Degraus: Normal, Aviso, PK 1, PK 2; 3 h **jogando** por degrau; no PK 2 cada morte soma 3 h | `PkRules.cs:15-18,57-71`; relógio só de quem está online `WorldPvpService.cs:202-233` |
| Matar monstro tira 60 s do PK | `PkRules.cs:21`; `Host/PartyService.cs:106` |
| Matar PK 1/PK 2 não pune; matar quem está em Aviso pune | `PkRules.cs:43,54` |
| Legítima defesa de 60 s, concedida a cada golpe recebido (mesmo esquiva), só em memória | `WorldPvpService.cs:9-18,89` |
| Penalidade de morte (monstro ou jogador): 2% da XP do nível e do Zen (Aviso 3%, PK 1 6%, PK 2 10%); nada abaixo do nível 10; o Zen some | `PkRules.cs:30,74-82`; `WorldPvpService.cs:174-184`; morte por monstro `Host/MonsterService.cs:134` |
| PK 1/PK 2 pode deixar cair item equipado (20%/40%), **no chão e livre para qualquer um** | `PkRules.cs:85`; `WorldPvpService.cs:185-195` |
| PK 1+ não compra nos NPCs nem usa teleporte pago | `Host/ShopService.cs:47`; `Host/WorldService.cs:97` |
| Guardas nas saídas atacam PK fora da zona segura; a zona de Lorencia é o interior da muralha mais as quatro pontes, e o guarda norte fica na ponta de fora da ponte | #108, #189; `Persistence/MonsterCatalog.cs:79-82`; `Persistence/MapCatalog.cs:102-116` |
| Guerra, cerco e Chaos Castle sem PK e sem penalidade; hostilidade sem PK e com penalidade | `WorldPvpService.cs:149-158` |
| Spots: monstro renasce em 10 s (padrão); drop reservado 15 s a quem matou | `Persistence/MonsterStats.cs:22`; `Host/GroundItemRegistry.cs:23` |
| Sair do mundo pelo menu ("Selecionar personagem") vale o mesmo que fechar o jogo: sem bloqueio de combate, o personagem que saiu segue atacável até a presença vencer (6 s); bloquear em combate é regra em aberto para o Diretor | `Server/src/MuClassicEvolution.Server.Network/GameTcpListener.cs:154`; #192, aplicada, aguardando o Diretor |
| Testes: `PkTests` (6, regras), `TownAndPartyTests108` (4); **nenhum teste chama `WorldPvpService`** (P-09) | `Server/tests/MuClassicEvolution.Server.Gameplay.Tests/` |

Divergências e furos conhecidos (auditoria; a correção espera o Diretor): **H-2** teto de 40% vale em todo PvP (o documento diz só eventos); **H-1** SD em todo PvP; **H-11** congelamento e lentidão não travam o movimento no servidor; **H-10** partes do "PvP com tudo" faltando. Detalhes de dano em `pvp-balancing`, que é a fonte de verdade do pipeline do golpe: quando `WorldPvpService` mudar, atualize lá primeiro.

Lido no código, não reproduzido (levar como pergunta): como a legítima defesa é dada a quem recebe qualquer golpe, se a vítima revida uma vez, o agressor também ganha legítima defesa contra ela e a morte dele não conta PK (`WorldPvpService.cs:89,158`). Pode ser como no original; conferir com `pesquisar-mecanica-mu` e testar com `qa-security-engineer`.

Não existe: proteção de iniciante contra ser atacado (só não perde nada abaixo do nível 10), regra por diferença de nível, zona de risco graduada, título de herói, recompensa por cabeça, caravana, controle de recurso, canal ou instância para spot, duelo combinado (`ranking-matchmaking`).

**Não aprovado**: caçadores de recompensa, caravanas e controle de recursos (auditoria, seção G). Toda proposta é **categoria A**.

## Fundamentos

- **Quem paga o PK**: hoje a vítima paga sempre (2%), o assassino paga tempo e só perde item se morrer como PK. Medir o custo sentido por cada lado.
- **Risco por lugar × por chave**: os jogos que mantiveram PvP aberto criaram gradiente por lugar; a chave liga/desliga esvazia o lado perigoso (pesquisa 02, padrões 2 e 3).
- **Escalada por reincidência**: penalidade que cresce com mortes repetidas numa janela (padrão 4).
- **Criminoso visível e caçável** dá conteúdo a quem caça (padrão 6).
- **Autocobrança**: recompensa paga em moeda é cobrada pelo próprio alvo com um segundo personagem (antipadrão 7).
- Definições operacionais e mercado: `references/fundamentos.md`.

## Procedimento

1. **Ler o estado real** (tabela acima e decisões). Produzir: o que a tarefa toca, com arquivo:linha.
2. **Montar a tabela de custos por ator**: agressor, vítima comum, vítima PK, iniciante abaixo de 10, quem ajuda o agressor. Produzir: tabela "quem paga o quê".
3. **Mapear o risco por lugar**: cidade, estrada com guardas, campo, evento, cerco. Produzir: mapa de risco.
4. **Levantar abusos possíveis**: legítima defesa provocada, PK que não sai do jogo para não perder tempo, item do PK pego por amigo, matar no spot para roubar drop.
5. **Medir ou estimar** com `templates/ficha-analise-pvp-aberto.md`. Número que o código não tem: símbolo.
6. **Comparar com o mercado** (pesquisa 02, tabelas 2(a), 2(b), 2(d), padrões 1–8, 14–19) com o número da bibliografia.
7. **Filtro das dez perguntas** (`mmorpg-game-design`); retenção (`player-retention`); economia da penalidade (`mmorpg-economy`).
8. **Fechar com medidas e métricas** e perguntas para o Diretor; regra nova vai por `decisao-estrategica`.

## Como analisar

- **Griefing × mundo perigoso**: griefing é dano repetido sem ganho para o agressor, contra quem não pode responder. Medir: mortes por diferença de nível, mortes repetidas do mesmo par em 24 h, tempo entre o login do novato e a primeira morte PvP, retenção de quem morreu cedo × quem não morreu (pesquisa 02, seção 5).
- **Risco por lugar × por chave**: o projeto separa só por lugar (cidade segura, resto aberto) e por evento. Pergunte se há um lugar onde o recurso valioso compensa o risco, e se há lugar seguro para quem não quer PvP progredir.
- **Disputa de spot**: quem arbitra? Hoje, a força (com custo de PK) e o último golpe. Medir ocupação por hora, dois grupos no mesmo spot, mortes PvP em spot.
- **Autocobrança e conluio**: qualquer sistema que pague por matar alguém precisa responder quem pode cobrar e quanto do prejuízo do alvo vira prêmio (pesquisa 02, [9][13]).
- **Caravana e recurso**: há gente para os três papéis (carregador, escolta, ladrão)? O lucro de quem carrega cobre o roubo esperado (pesquisa 02, [40])?

## Boas práticas e erros comuns

| Erro | Por que acontece | O que fazer |
|---|---|---|
| Dizer que há proteção de iniciante | "Nível 10" aparece no código | É só a falta de perda; ele pode ser morto |
| Achar que o teto de 40% é só de evento | `COMBAT_AND_ITEMS.md` | H-2: vale em todo PvP |
| Achar que PK some com o tempo de relógio | Lógica comum | Só tempo jogando e monstros mortos |
| Achar que o item do PK é do assassino | Parece prêmio | Cai livre no chão para qualquer um |
| Propor caçador de recompensa pago em Zen | Parece conteúdo fácil | Antipadrão 7; é não aprovado (A) |
| Propor chave de PvP | Parece proteger | Antipadrão 2; levar como opção com riscos, não como solução |
| Afirmar comportamento do serviço como testado | Há `PkTests` | Os testes cobrem regras, não `WorldPvpService` (P-09) |

## Riscos

| Risco | Sinal que antecipa |
|---|---|
| Novatos saem depois de morrer cedo | Retenção de 1 e 7 dias menor para quem foi morto nas primeiras horas |
| PK sem custo real | Poucos PK morrendo; PK que desloga e volta |
| Legítima defesa usada como escudo | Mortes sem PK onde a vítima bateu primeiro uma vez |
| Spot dominado à força | Mesmo grupo no mesmo spot por horas; mortes PvP concentradas nele |
| Penalidade mexida sem parar | Pedidos de ajuste a cada patch (antipadrão 5) |
| Comercial: fama de "servidor de PK" afasta casuais; ou de "servidor sem PvP" afasta o núcleo competitivo | Queda de novos cadastros ou de ativos de nível alto |

## Qualidade, aceitação e métricas

Pronta quando: separa aprovado, implementado, furo, não existente e não aprovado; tabela de quem paga; mapa de risco; abusos listados; medidas com símbolo onde faltar dado; termina em perguntas. Métricas (pesquisa 02, seção 5): retenção 1/7/30 dias por "morto por jogador nas primeiras N horas"; mortes PvP por dia, justificadas × injustificadas, por diferença de nível; fração das mortes injustas vinda dos X% mais ativos; tempo para limpar o PK e PKs permanentes; ocupação e disputa de spots por hora; itens de PK pegos por quem e de que guilda.

## Arquivos de apoio

- `references/fundamentos.md` — leia ao analisar: conceitos com medida, mercado de PK, proteção, spots, recompensa e caravana.
- `examples/escada-de-pk-contra-padroes.md` — leia antes da primeira análise: a escada de PK real contra os padrões da pesquisa.
- `templates/ficha-analise-pvp-aberto.md` — use para entregar uma análise ou avaliar uma proposta.
- `checklists/validacao.md` — confira antes de entregar.

## Fontes

- `Documentation/Research/Competitivo/02_pvp_aberto_pk_spots_bosses.md` (seções 1, 2(a), 2(b), 2(d), 3, 4, 5; bibliografia [1][2][3][4][5][9][13][14][18][22][24][29][30][34][40][44][45][49][50][61] (C: [22][30][34]; trecho: [22][50])).
- `Documentation/Reports/2026-12-09_biblioteca_skills/AUDITORIA_SISTEMAS_COMPETITIVOS.md` (A, C, G, H).
- `DECISIONS.md` #94, #106, #108, #118; `Documentation/PROJECT_STATUS.md` (P-09).

## Histórico

| Data | Mudança | Motivo |
|---|---|---|
| 2026-12-09 | Versão 1.0 | Biblioteca de skills competitivas (missão do Diretor de 2026-12-09) |
| 2026-12-09 | Versão 1.1: (trecho)/(C) nas citações de pesquisa e legenda em `references/fundamentos.md`; ficha como anexo da ficha de `mmorpg-game-design`; `pvp-balancing` como fonte de verdade do pipeline | Revisão do `project-critic` de 2026-12-09 (`Documentation/Reports/2026-12-09_biblioteca_skills/CRITICA_BIBLIOTECA.md`) |
| 2026-12-09 | Versão 1.2: zona segura de Lorencia no desenho da cidade nova e guarda norte na ponta da ponte | Promoção da Lorencia nova (decisão #189, aguardando o Diretor ver no jogo) |
| 2026-12-09 | Versão 1.3: Citações `arquivo:linha` deslocadas pelo código das #189 a #191 (sem commit) corrigidas pela comparação linha a linha com o último commit; nenhum texto mudou | Decisão #191 (aplicada, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
| 2026-12-09 | Versão 1.4: "Estado no projeto" com o "Selecionar personagem" (#192): sair pelo menu vale o mesmo que fechar o jogo, sem bloqueio de combate (regra em aberto); citações `arquivo:linha` recalculadas a partir do último commit (comparação linha a linha, sem deslocar duas vezes), cobrindo o código das #189 a #192 sem commit | Decisão #192 (aplicada, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
| 2026-12-09 | Versão 1.5: Citações `arquivo:linha` recalculadas a partir do último commit, cobrindo o código das #193 a #196 sem commit (duas armas, habilidades no clique, lojas); as que caíram em linha mudada foram conferidas à mão; nenhum texto mudou | Decisões #193 a #197 (aplicadas, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
