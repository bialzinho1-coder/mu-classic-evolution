---
name: ranking-matchmaking
description: Avaliar e preparar a decisão sobre rankings, temporadas, arenas, duelo combinado, títulos, campeão por classe, pareamento e rating (Elo, Glicko-2, TrueSkill) no MU Classic Evolution, com manipulação e contramedidas, população pequena e o portal público de placares. Use quando surgir qualquer ideia de placar, ranking, título, arena ou fila de PvP; nada disso está aprovado.
user-invocable: false
---

# ranking-matchmaking — rankings, temporadas, arenas, duelo e pareamento

## Identificação

| Campo | Valor |
|---|---|
| Nome | `ranking-matchmaking` |
| O que é | Método para avaliar sistemas de reconhecimento competitivo (ranking, título, temporada, arena, duelo, rating, pareamento) e preparar a decisão do Diretor, com as pré-condições técnicas |
| Agentes responsáveis | `mu-game-designer` (desenho e opções), `software-architect` (dados, pré-condições, portal), `qa-security-engineer` (manipulação e abuso), `backend-multiplayer-engineer` (o que o servidor teria de registrar) |
| Última revisão | 2026-12-09 |
| Versão | 1.2 |

## Finalidade

A diretriz do Diretor pede "reconhecimento dos melhores jogadores" e "longevidade baseada na competição" (2026-12-09, oficialização pendente). Ranking é a forma mais direta de reconhecimento e também o sistema mais manipulado do gênero: todo ranking que paga algo é atacado (R03 §1). Esta skill ensina a avaliar uma proposta de ranking, temporada, arena, duelo ou rating contra a população real do jogo, as formas de manipulação e o que o servidor precisa ter antes; ela **prepara** a decisão, não a toma.

## Use quando / Não use quando

**Use quando:** aparecer ideia de ranking (jogador, classe, guilda, PvP), temporada, título, campeão por classe, arena, duelo combinado, fila ou pareamento; quando alguém propuser contar abates para algum placar; quando se falar de site ou portal com placares; ao revisar um placar de evento que passe a valer fora da partida.

**Não use quando:**
- a pergunta for equilíbrio entre classes ou TTK: `pvp-balancing`;
- for PK, bandeira, legítima defesa, spots: `competitive-pvp`;
- for a pontuação de guilda e a guerra de guildas em si: `guild-territorial-warfare`; o cerco: `castle-siege`;
- for evento (Chaos Castle, Devil Square, Blood Castle): `world-bosses-events`;
- for recompensa paga ou venda de vantagem: `game-monetization`;
- for o que registrar e como: `telemetry-analytics`; trapaça em geral: `server-authority-anticheat`; punição e operação: `live-operations`;
- for a proposta de mecânica em geral: `mmorpg-game-design`.

## Estado no projeto

Conferido no código em 2026-12-09. `P/` = `Server/src/MuClassicEvolution.Server.Persistence/`; `H/` = `Server/src/MuClassicEvolution.Server.Host/`.

**Não aprovado e não existe (auditoria C e G):** ranking persistente de jogador, classe, guilda ou PvP; temporada e reinício; arena; duelo combinado (`WorldPvpService` não tem caminho de duelo); fila ranqueada; rating; pareamento; título; campeão por classe; recompensa de PvP no mundo aberto (o "título de herói por matar PK" é pendência da #94); portal ou site. **Toda proposta sobre eles é categoria A** (`decisao-estrategica`).

**O que existe e se parece com ranking:**
- Seleção das 3 guildas do cerco por pontos `marcas × 5 + membros + nível do mestre / 4` (`H/CastleSiegeService.cs:174-187`; `P/CastleSiegeRules.cs:59-65`; #103). Dono: `castle-siege`.
- Placar da partida do Chaos Castle, **em memória**, com pontos por monstro e por jogador, anunciado no fim (`H/ChaosCastleService.cs:21,189,203,215-249`; #102).
- Colocação do Devil Square com prêmio por faixa (`H/DevilSquareService.cs:158,168,182`; #101).
- Placar da guerra de guildas, em memória, 60 min, sem limite de abates repetidos do mesmo alvo (`H/GuildWarService.cs:14-16,145-155`; #98).
- `Character.PkKills` existe, mas zera quando o PK expira (`P/PkRules.cs:61-71`): não é contador histórico.
- **Aprovado e não implementado:** a pontuação de guilda (+100 vitória no cerco, +50 defesa, +10 por abate), "ranking histórico, cumulativo, só prestígio" (#19; `Documentation/RESET_AND_EVENTS.md:23-30`). O campo `Guild.Score` existe e ninguém escreve nele (`P/Guild.cs:27-28`; divergência **H-7**). Dono: `guild-territorial-warfare`; a correção espera o Diretor.

**Pré-condições técnicas (sem elas, qualquer ranking é explorável):**
- **P-01** — o servidor não recusa a segunda conexão da mesma conta ou personagem (`Documentation/PROJECT_STATUS.md:235`): abre caminho para conta duplicada e para dois clientes "entregando" vitórias.
- **P-02** — nenhuma transação nem controle de concorrência nas gravações (`PROJECT_STATUS.md:236`; auditoria F): recompensa de ranking pode ser duplicada; placar persistente pode perder ou repetir escrita.
- **P-11** — movimento validado só por distância, sem tempo (`PROJECT_STATUS.md:245`; `H/WorldService.cs:15,71`): velocidade alterada decide perseguição, fuga e chegada.
- Também pesam: sem limite de taxa (P-10), sem teste nos serviços de combate (P-09), sem telemetria estruturada (só `ILogger`, ex.: `H/WorldPvpService.cs:168`), nunca mais de 3 clientes juntos.

**Espera decisão do Diretor:** se haverá ranking, de quê, com que recompensa (status ou poder), com que formato e com que pré-condições cumpridas antes.

## Fundamentos

- **Ranking mede o que conta.** Contar abates premia quem mata mais, não quem luta melhor; contar vitória em formato fechado premia quem vence; contar tempo jogado premia quem joga mais (R03 §5 #9).
- **Recompensa de poder atrai manipulação e concentra poder** (diretriz: "evitar concentração excessiva de poder"). Recompensa de status (título, nome, estátua) é o padrão mais seguro (R03 §2(b)). Valor e concentração das recompensas competitivas que já existem (cerco, eventos, queda do PK): `mmorpg-economy`, `references/fundamentos.md` §7.
- **População pequena é o problema número 1:** cada formato, faixa e classe divide a fila (R03 §1 item 2; Pardo, poucos "baldes", R03 [70]).
- **Rating:** Elo (dois jogadores, sem incerteza), Glicko-2 (incerteza e volatilidade), TrueSkill (equipes; 12 partidas para 1x1, 91 para 8v8) (R03 §4.5). Detalhes em `references/fundamentos.md`.
- **Manipulação conhecida:** troca de vitórias, conta alternativa, abate combinado entre amigos, entrega de pontos a um campeão, abandono, inatividade no topo.

## Procedimento

1. **Classificar a proposta:** o que é ranqueado, onde (mundo, evento, arena, guerra), formato (1x1, grupo, massa), recompensa (status ou poder), duração (permanente ou temporada). Produz: cabeçalho do `templates/dossie-de-decisao.md`.
2. **Ler o que já existe** (seção acima) e dizer o que a proposta reaproveita (ex.: placar do Chaos Castle) ou substitui. Produz: tabela "existe / falta".
3. **Medir a população:** jogadores de nível alto online no pico e fora dele, por classe; partidas por hora que cada formato forma. Sem dado, escrever "sem medida" e a hipótese usada. Produz: conta de viabilidade (exemplo em `references/fundamentos.md` §4).
4. **Mapear manipulação:** para cada forma de manipulação da tabela de `references/fundamentos.md` §5, como ela funcionaria no jogo de hoje (arquivo:linha) e a contramedida. Produz: tabela de abuso.
5. **Conferir as pré-condições** P-01, P-02, P-11 (e P-09, P-10, telemetria): cumpridas, não cumpridas, plano. Produz: lista bloqueante.
6. **Escolher rating e pareamento só se houver fila:** comparar Elo, Glicko-2, TrueSkill e "sem rating" para a população medida. Produz: tabela de alternativas.
7. **Portal público:** se a proposta mostra dados fora do jogo, aplicar `references/portal-publico.md`. Produz: lista de campos expostos e riscos.
8. **Filtro das dez perguntas** (`mmorpg-game-design`), impacto na economia (`mmorpg-economy`) e na retenção (`player-retention`).
9. **Montar o dossiê** e levar ao Diretor por `decisao-estrategica`, uma decisão por vez.

## Como analisar

- **Perguntas** do R03 §6 (população e formato, equipamento, classes e campeões, rating e manipulação, temporada, novatos), respondidas com dado ou marcadas como hipótese.
- **Viabilidade de fila:** partidas por hora = jogadores na fila × taxa de entrada ÷ tamanho da partida; dividir por cada "balde" (formato × faixa × classe). Se um balde fica abaixo de algumas partidas por hora, o desenho não fecha.
- **Campeão por classe:** com 16 classes, contar participantes por classe; com poucos, o título pode virar entrega de pontos (**Hipótese**: um relato do Lineage II, R03 [36] (trecho), grau C).
- **Equipamento:** dizer se o ranking mede habilidade, poder ou os dois (R03 §6 pergunta 6); se normalizar, como o item continua valioso fora (pergunta 7).
- **Alternativas:** sempre incluir "não fazer agora" e "fazer só status, sem fila", com custo técnico de cada uma.

## Boas práticas e erros comuns

| Erro | Por que acontece | O que fazer |
|---|---|---|
| Ranking de abates no mundo aberto | Parece simples: o abate já existe | Guerra de guildas e hostilidade já dão abate sem custo (exemplo): medir o abuso antes |
| Propor ranking com P-01/P-02 abertos | Pré-condição invisível no design | Listar como bloqueante no dossiê |
| Recompensa de poder no topo | "Motiva" | Status primeiro; poder concentra e atrai manipulação |
| Copiar formato de jogo grande | População grande lá | Calcular a fila com a população daqui |
| Tratar a #19 como "não aprovada" | A auditoria lista ranking de guilda entre o que não existe | A pontuação de guilda está aprovada e não implementada (H-7) |
| Desenhar o site | Pedido vago | Esta skill lista o que o servidor precisa e os riscos; o site é outra decisão |
| Punição sem prova | Pressa | Definir prova, revisão e correção pública (R03 [16]) |

## Riscos

| Risco | Sinal que antecipa |
|---|---|
| Troca de vitórias / abate combinado | Mesmo par de contas ou guildas se enfrentando repetidamente; abates do mesmo alvo em sequência |
| Conta alternativa alimentando o principal | Conexões da mesma conta ou máquina (P-01); vítimas de nível baixo |
| Fila vazia e desistência (comercial) | Espera longa; poucas partidas por hora por balde |
| Topo congelado | Mesmos nomes sem jogar; ninguém novo sobe |
| Exposição de dados no portal | Posição, horário ou equipamento de jogadores visíveis fora do jogo |
| Recompensa duplicada | Gravações concorrentes (P-02) |

## Qualidade, aceitação e métricas

- **Bom trabalho:** dossiê com o que existe, população medida ou hipótese declarada, tabela de abuso ancorada no código, pré-condições, alternativas com "não fazer", sem valor fixado.
- **Pronto quando:** `checklists/validacao.md` está todo "sim".
- **Medir depois (se aprovado):** partidas por hora por balde, tempo de fila, diferença de rating por partida, abandono, partidas repetidas entre as mesmas contas, abates repetidos do mesmo alvo, retenção de quem perde as primeiras partidas (R03 §6 "Métricas").

## Arquivos de apoio

- `references/fundamentos.md` — leia ao comparar formatos, rating, temporada, campeão por classe e manipulação; tem a conta de fila e as referências de mercado.
- `references/portal-publico.md` — leia quando a proposta mostrar placares fora do jogo.
- `examples/abates-combinados-na-guerra-de-guildas.md` — leia antes de avaliar qualquer placar que conte abates.
- `templates/dossie-de-decisao.md` — use para levar a proposta ao Diretor.
- `checklists/validacao.md` — confira antes de entregar.

## Fontes

- `Documentation/Research/Competitivo/03_arenas_rankings_temporadas_balanceamento.md` (todo; §2, §4.5, §5, §6, bibliografia).
- `Documentation/Research/Competitivo/02_pvp_aberto_pk_spots_bosses.md` (§1, §2(d), §3.1; recompensa autocobrada).
- `Documentation/Reports/2026-12-09_biblioteca_skills/AUDITORIA_SISTEMAS_COMPETITIVOS.md` (B, C, F, G, H-7).
- `Documentation/PROJECT_STATUS.md` §6 (P-01, P-02, P-09, P-10, P-11); decisões #19, #94, #98, #101, #102, #103, #111.

## Histórico

| Data | O que mudou | Por quê |
|---|---|---|
| 2026-12-09 | Criação (v1.0) | Missão da biblioteca de skills; rankings e temporadas estão entre as lacunas (auditoria G) |
| 2026-12-09 | Versão 1.1: (trecho)/(C) nas citações de pesquisa e legenda em `references/fundamentos.md`; campeão por classe rebaixado a Hipótese (só relato C de trecho); remissão às recompensas competitivas de `mmorpg-economy`; dossiê como anexo | Revisão do `project-critic` de 2026-12-09 (`Documentation/Reports/2026-12-09_biblioteca_skills/CRITICA_BIBLIOTECA.md`) |
| 2026-12-09 | Versão 1.2: Citações `arquivo:linha` recalculadas a partir do último commit, cobrindo o código das #193 a #196 sem commit (duas armas, habilidades no clique, lojas); as que caíram em linha mudada foram conferidas à mão; nenhum texto mudou | Decisões #193 a #197 (aplicadas, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
