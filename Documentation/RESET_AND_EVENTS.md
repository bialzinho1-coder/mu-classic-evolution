# Eventos Clássicos (Aprovado)

> ✅ Parâmetros aprovados (decisão #17 em [`DECISIONS.md`](DECISIONS.md)).

> ⛔ **Sem sistema de Reset.** A decisão #14 (incluir Reset) foi **revertida** — o nível 400 é o teto definitivo e final de progressão do personagem. A seção de Reset que existia aqui foi removida; ver histórico abaixo.

## Eventos Clássicos (decisão #15, parâmetros na #17)

### 1. Blood Castle
PvE instanciado, sob demanda. Entrada: item consumível + faixa de nível. Duração: 10 min. Objetivo: avançar por ondas até o Arcanjo (boss final); matá-lo ou deixá-lo fugir dá recompensas diferentes. Recompensa: Zen, joias, chance de itens. Solo ou grupo pequeno.

### 2. Devil Square
PvE instanciado, sob demanda. Entrada: item consumível + faixa de nível. Duração: 15–20 min. Objetivo: sobreviver a ondas / atingir contagem mínima de abates. Recompensa: Zen, joias, XP bônus, itens. Grupo de até ~5 jogadores.

### 3. Chaos Castle
PvP todos-contra-todos. Entrada automática para elegíveis online, em horário fixo recorrente (ex.: a cada 3h). Objetivo: último jogador vivo vence. Recompensa: Zen e itens para os melhores colocados.

### 4. Castle Siege
PvP guild vs. guild (por **aliança**, ver [`GUILDS.md`](GUILDS.md)), controle de território. Horário fixo semanal. Objetivo: alianças atacantes tentam destruir/capturar o castelo; aliança defensora (dona atual) protege. Recompensa: posse do castelo (benefícios, NPC exclusivo, título).

**Inscrição:** defesa é automática para a aliança dona do castelo. Ataque exige inscrição numa janela de 48h antes do siege (fecha 1h antes do início), via NPC, com taxa simbólica em Zen. Máximo de 4 alianças atacantes por siege. Sem nenhuma inscrição, o siege não ocorre naquela semana e a aliança dona mantém o castelo sem pontuação extra.

**Pontuação de guilda** (ranking histórico, cumulativo, só prestígio):
| Evento | Pontos |
|---|---|
| Vencer o siege | +100 |
| Defender com sucesso | +50 |
| Abate de membro de guilda rival durante o siege | +10 |
| Perder o siege | +0 |

Provavelmente o último dos 4 eventos a ser implementado, por depender do sistema de guildas (decisão #18).

## Pendências que isso revela

Nenhuma pendência de design aberta neste documento. Os dois pontos que estavam aqui já foram resolvidos: o sistema de guildas foi projetado e implementado (decisões #18/#31/#33, ver [`GUILDS.md`](GUILDS.md)), e o item de entrada do Devil Square ganhou nome próprio, "Convite do Diabo" (decisão #32). Pendências de implementação dos eventos (instâncias isoladas, prazo, agendamento do Castle Siege) estão em [`DECISIONS.md`](DECISIONS.md).

## Histórico

| Data | Alteração |
|---|---|
| 2026-11-27 | Documento criado com os parâmetros aprovados, substituindo `RESET_AND_EVENTS_DRAFT.md`. |
| 2026-11-27 | Decisão #14 revertida pelo usuário: removida a seção de sistema de Reset. Nível 400 é o teto definitivo. Documento passa a cobrir só os eventos clássicos. |
