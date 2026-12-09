# Exemplo trabalhado — guerra de guildas, hostilidade e a pontuação que não liga

> Análise feita com esta skill sobre o que existe (#18, #19, #82, #98, #111). **Não é regra nem proposta de regra.** Termina em perguntas e medidas para o Diretor. Números do código conferido em 2026-12-09; o que falta vira símbolo.

## 1. O que o código faz

| Item | Guerra (#98) | Hostilidade (#111) | PvP comum (#94) |
|---|---|---|---|
| Quem | Guilda × guilda | Lado × lado (aliança ou guilda) | Qualquer um fora da cidade |
| Como começa | Mestre declara; mestre rival online aceita em 2 min (`GuildWarService.cs:16`; `GuildWorldService.cs:132-163`) | Mestre declara; mestre rival online aceita em 60 s (`GuildWorldService.cs:216-258`) | Ctrl+clique |
| Duração | 60 min; 24 h de espera entre o par (`GuildWarService.cs:14-15`) | Até um mestre desfazer | — |
| Quantas | Uma por guilda (`:113`) | Uma por lado (`GuildWorldService.cs:225-226`) | — |
| Quem mata vira PK? | Não | Não | Sim (salvo PK ou legítima defesa) |
| Quem morre paga penalidade? | Não | **Sim** | Sim |
| Resultado | Placar anunciado; sem prêmio (`GuildWarService.cs:172-174`) | Nenhum | — |
| Sobrevive a reinício? | **Não** (listas em memória, `:31-33`) | Sim (tabela `GuildHostility`) | O PK sim; a legítima defesa não |
| Fonte do desvio | `WorldPvpService.cs:152-155` | `WorldPvpService.cs:157-158` | `WorldPvpService.cs:158-165` |

Pontuação: `Guild.Score` (`Guild.cs:28`) só aparece na definição e nas migrações; nenhum serviço escreve (busca por "Score" no servidor). Tamanho: 10 a 80 membros pela #82 (`DarkLordRules.cs:156-163`), não 100 (H-8).

## 2. Leitura pela skill

**Incentivo da guerra.** Lutar por uma hora sem custo e sem prêmio. Quem aceita é quem quer brigar; quem não quer recusa ou deixa expirar. Hipótese: serve a rivalidades já existentes, não cria novas. **Símbolo G** = guerras aceitas por semana (não medido).

**Incentivo da hostilidade.** É a rivalidade de longo prazo: tira o PK, mas a vítima paga XP e Zen (`PkRules.cs:74-82`). Para o lado mais forte, é caçar o rival fora da cidade sem virar PK. Para o mais fraco, é perder XP e Zen sem poder recusar depois de aceita (só desfazer). Pergunta de medida: quem desfaz primeiro, o mais fraco?

**Uma por vez.** Um lado só pode ter uma hostilidade e uma guilda só uma guerra. Isso limita "todos contra o líder" e também impede que o líder seja alvo de vários lados ao mesmo tempo. Efeito em monopólio: depende de **símbolo B** = número de lados relevantes no servidor.

**Reinício.** Uma guerra em andamento some sem resultado (#98 registrou "reiniciar o servidor encerra"). A espera de 24 h também some (`_lastEnded` em memória). Com pontuação desligada, o dano é só de experiência; se um dia a guerra valer ponto, passa a ser perda de dado (`database-persistence`).

**Se a #19 fosse ligada como está escrita** (+10 por abate): a guerra e a hostilidade viram fonte de pontos; abate combinado entre amigos (personagem fraco morrendo de propósito) seria a primeira manipulação a esperar. Padrão de manipulação de ranking: `ranking-matchmaking`. Isso é motivo para perguntar, não para decidir.

**Guilda pequena.** Sem aliança, uma guilda de 10 membros tem acesso a guerra e hostilidade como qualquer outra, mas não ao cerco (mínimo de 20, `CastleSiegeRules.cs:60`). Não há nada que ela possa disputar contra o grande além de PvP (P5 ausente).

## 3. Perguntas para o Diretor

1. A pontuação de guilda (#19) deve ser ligada, mantida desligada ou revista? Hoje ela está aprovada e sem efeito (H-7).
2. O limite de membros vale 80 (#82, código) ou 100 (#18, `GUILDS.md`)? A auditoria registra a divergência (H-8).
3. A guerra deve continuar sem prêmio e em memória? Se ganhar prêmio, precisa ser gravada.
4. A hostilidade deve continuar cobrando a penalidade de morte de quem morre?
5. Antes de qualquer território, vale medir os itens abaixo por algumas semanas?

## 4. Medidas (observação, não regra)

| Medida | Para responder |
|---|---|
| Guerras declaradas, aceitas, recusadas, expiradas; placar final | G; a guerra é usada? |
| Pares de guildas que repetem guerra a cada 24 h | Guerra combinada |
| Hostilidades criadas, duração, quem desfaz | Incentivo da hostilidade |
| Mortes por tipo (guerra, hostilidade, cerco, comum) e por diferença de nível | Onde o PvP acontece |
| Guildas por tamanho; alianças por número de guildas | B; blocos |
| Guildas dissolvidas e recriadas pelo mesmo mestre | Guilda descartável |

Encaminhamentos: registro → `telemetry-analytics`; persistir guerra → `database-persistence`; ranking → `ranking-matchmaking`; mudança de regra → `decisao-estrategica` (A).
