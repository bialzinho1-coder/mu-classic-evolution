# Exemplo trabalhado — os eventos agendados de hoje (quarta, 2026-12-09) e o que um reinício faz em cada fase

> Montado só lendo o código em 2026-12-09. **Nada foi rodado nem testado**: a coluna "reinício" é leitura do código e vale como pergunta a confirmar com teste (`testes-automatizados`) ou ensaio (`pvp-playtesting`). Não é regra nem proposta de regra. Horas na hora local da máquina do servidor (fuso não definido; a máquina do Diretor está no Brasil, sem horário de verão).
> `P/` = `Server/src/MuClassicEvolution.Server.Persistence/`; `H/` = `Server/src/MuClassicEvolution.Server.Host/`.

## 1. Agenda de hoje

| Evento | Serviço e relógio | Horários de hoje | Fases (duração) | Onde está a regra do horário |
|---|---|---|---|---|
| Blood Castle (#100) | `BloodCastleTicker`, 1 s (`H/BloodCastleService.cs:373-383`) | 00:00, 02:00 … 22:00 (12 vezes); entrada abre 5 min antes | Entrada 5 → Jogo 20 → Saída 1 | `P/BloodCastleRules.cs:27-30,103-107` |
| Devil Square (#101) | `DevilSquareTicker`, 1 s (`H/DevilSquareService.cs:237-241`) | 01:00, 03:00 … 23:00 (12) | Entrada 5 → Jogo 20 → Saída 3 | `P/DevilSquareRules.cs:20-22,111` |
| Chaos Castle (#102) | `ChaosCastleTicker`, 1 s (`H/ChaosCastleService.cs:349-353`) | 00:30, 02:30 … 22:30 (12) | Entrada 5 → Jogo 10 → Saída 1 | `P/ChaosCastleRules.cs:21-23,94-97` |
| Invasão dourada (#115) | `InvasionService`, 1 s (`H/InvasionService.cs:83-91`) | 00:30, 04:30, 08:30, 12:30, 16:30, 20:30 | Ativa 30 min | `P/InvasionRules.cs:18-19,28-34` |
| Invasão do Dragão Vermelho (#115) | o mesmo | 01:30, 05:30, 09:30, 13:30, 17:30, 21:30 | Ativa 30 min | o mesmo |
| Castle Siege (#103) | `CastleSiegeTicker`, 1 s (`H/CastleSiegeService.cs:503-513`) | Quarta inteira na fase "Contagem" (quarta 0h → quinta 12h); nenhuma transição com efeito hoje (a entrada na Contagem não anuncia nada, `:150-170`) | Semana: inscrição, marcas, contagem, anúncio, batalha sáb 21h–23h | `P/CastleSiegeRules.cs:67-98` |
| Guerra de guildas (#98) | `GuildWarTicker`, 10 s (`H/GuildWarService.cs:188-192`) | Sob pedido, 60 min | — | Não é agenda fixa; entra aqui porque vive em memória |

Colisões de hoje: a invasão dourada começa junto com o Chaos Castle às 00:30, 04:30, 08:30, 12:30, 16:30 e 20:30 (a entrada do Chaos Castle é em Lorencia, um dos mapas da dourada); a do Dragão Vermelho (hh:30–hh+1:00, horas ímpares) cruza a entrada do Blood Castle (hh+1 − 5 min). No sábado, o cerco (21h–23h) cruza Devil Square 21:00 e 23:00, Blood Castle 22:00 e Chaos Castle 20:30 e 22:30. O efeito disso na participação é de `world-bosses-events` e `castle-siege`; aqui fica que os relógios não se conhecem.

## 2. O que fica em memória e o que já foi gravado

| Evento | Só em memória (perde no reinício) | Gravado na entrada (não volta) |
|---|---|---|
| Blood Castle | `_phase`, `_start`, `_phaseEnds`, quem está em cada castelo, abates, portão, estátua, vencedor (`H/BloodCastleService.cs:20-51`) | Capa consumida e personagem gravado no mapa do castelo (`:174-178`) |
| Devil Square | fase, horário, pontos por praça (`H/DevilSquareService.cs:27-32`) | Convite consumido e personagem no mapa da praça (`:143-147`) |
| Chaos Castle | fase, horário, vivos, pontos, joias sorteadas por abate (`H/ChaosCastleService.cs:37-43`) | Armadura do Guardião e taxa em Zen, personagem no mapa (`:320-324`) |
| Invasão | ativa, fim, mapa sorteado (`H/InvasionService.cs:12-25`) | Nada (drops já caídos seguem as regras do chão) |
| Castle Siege | selo em andamento, atacantes, quem está no mapa, defensor atual (`H/CastleSiegeService.cs:24-37`) | Inscrição e marcas (por ciclo, chave em UTC, `:51,437`); o dono só no fim (`:298-307`) |

## 3. Reinício em cada fase (leitura do código)

| Evento | Antes da janela | Durante a entrada | Durante o jogo | Durante a saída | Depois da janela |
|---|---|---|---|---|---|
| Blood Castle | `_start = NextStart(agora)`: mesmo horário; normal | `NextStart` devolve o horário que vai começar e a entrada **reabre na hora** com os castelos vazios; quem já entrou perdeu a capa e está gravado no mapa do castelo, fora da lista | Próximo horário passa a ser o seguinte; ninguém recebe nada; quem estava dentro continua gravado no mapa do castelo; a Arma do Arcanjo de quem a pegou **fica na mochila** (só sai na saída, `:342`) | Recompensa já paga; ninguém é levado a Devias nem perde a arma | Normal |
| Devil Square | Normal | Reabre; convite perdido de quem entrou | Sem prêmio; jogadores no mapa da praça | Prêmio pago; sem retorno a Noria | Normal |
| Chaos Castle | Normal | Reabre; armadura e taxa perdidas | Sem vencedor nem prêmio; taxa perdida | Prêmio pago; sem retorno | Normal |
| Invasão | Normal | — | `NextStart` devolve o início em curso (`P/InvasionRules.cs:32`) e `Tick` a recomeça **com 30 min contados do reinício**, novo mapa sorteado e todos os monstros acordados de novo (`H/InvasionService.cs:41-42,60-64`) | — | Pula para a próxima |
| Castle Siege (sábado) | Fase derivada do relógio; `_last` recebe a fase sem anunciar (`H/CastleSiegeService.cs:137-141`) | — | Batalha **recomeça** do dono gravado, com estruturas inteiras e selo zerado (`:139,198-211`) | — | Depois das 23h, `EndBattleAsync` não roda; o dono gravado (o de antes da batalha) continua (`:147`) |

Além da tabela:
- **Personagem gravado num mapa de evento**: não encontrei código que o devolva à cidade ao entrar no jogo depois do reinício (busca por `IsBloodCastle`, `IsChaosCastle`, `IsDevilSquare`, `RespawnPoint` em `Server/src`). Pergunta para teste.
- **Fim repetido no Blood Castle**: `FinishAllAsync` chama `FinishAsync` por castelo e só depois muda a fase (`H/BloodCastleService.cs:255-265`). Cada `FinishAsync` grava XP, Zen e Joia do Caos (`:281-305`) e não tira o castelo da lista. Se a gravação do castelo 3 falhar depois de os castelos 1 e 2 terem gravado, a exceção vira aviso (`:381`), a fase continua "Jogo" e no segundo seguinte os castelos 1 e 2 são pagos de novo. No Chaos Castle o `Done = true` vem antes da gravação (`H/ChaosCastleService.cs:219`), então não repete. No cerco, a falha em `EndBattleAsync` acontece antes de `_last` mudar (`H/CastleSiegeService.cs:147-148`), e o fim é repetido no segundo seguinte; como só grava o dono, repetir dá o mesmo resultado.

## 4. Leitura pela skill

- **Fase derivada × guardada**: o cerco erra menos num reinício porque deriva a fase; as arenas, que guardam, "esquecem" quem entrou. O dano real ao jogador está no item de entrada.
- **Não idempotente**: um passo (fim do Blood Castle) pode pagar duas vezes. É correção técnica (B) e não muda regra.
- **Janela que reabre cheia**: a invasão dá 30 min novos a cada reinício dentro da janela; se o processo cair duas vezes, o evento dura mais que o aprovado (#115). O efeito no loot é de `world-bosses-events`.
- **Fuso**: todos os horários acima mudam com o fuso da máquina; nada no código fixa o fuso.

## 5. Perguntas para o Diretor (pela skill `decisao-estrategica` quando for A)

1. Num reinício no meio de um evento, o jogador deve recuperar o item de entrada (capa, convite, armadura, taxa)? (Regra para o jogador: A.)
2. O cerco interrompido por queda deve recomeçar, continuar de onde parou ou ser remarcado? (A; o efeito é de `castle-siege`.)
3. Em que fuso o servidor vai rodar quando houver hospedagem? Os horários continuam "hora de Brasília"?

## 6. Encaminhamentos técnicos (B, sem mudar regra)

| Item | Para quem |
|---|---|
| Teste com relógio falso para Blood Castle, Devil Square, Chaos Castle e cerco (hoje só a invasão aceita relógio) | `backend-multiplayer-engineer` + `testes-automatizados` |
| Fim do Blood Castle à prova de repetição | `backend-multiplayer-engineer`; revisão `qa-security-engineer` |
| Desenho do estado persistido da ocorrência | `software-architect` + `database-persistence` |
| Registro de início e fim de cada ocorrência e dos reinícios | `telemetry-analytics` |
