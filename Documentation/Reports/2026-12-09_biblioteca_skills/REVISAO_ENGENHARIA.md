# Revisão independente — as seis skills de engenharia

> Feita em 2026-12-09 pelo `qa-security-engineer`, só lendo (não compilou, não rodou testes, o servidor do Diretor estava ligado). Nenhuma skill nem código foi alterado. Rodei `python Tools/Docs/validar_skills.py` (só lê): 0 erros, 1152 de 1152 citações apontam para arquivo e linha existentes, 1 aviso fora destas seis (`ip-independence`).
>
> Alvo: `.claude/skills/` `multiplayer-netcode-performance`, `server-authority-anticheat`, `database-persistence`, `event-scheduling`, `telemetry-analytics`, `pvp-playtesting`. Referência: `Documentation/Skills/MODELO_DE_SKILL.md`, a auditoria `AUDITORIA_SISTEMAS_COMPETITIVOS.md` e a pesquisa `Documentation/Research/Competitivo/05_engenharia_multijogador_competitivo.md` (R05).
>
> Gravidade: **grave** = afirmação falsa sobre o código, decisão embutida ou defeito inventado; **médio**; **leve**. "Comprovado por leitura" quer dizer que o código não deixa outra interpretação; nada foi reproduzido em execução.

## 1. Veredito por skill

| Skill | Veredito | Motivo em uma linha |
|---|---|---|
| `multiplayer-netcode-performance` | **Aprovada com ressalvas** | Citações corretas (16 de 17); o efeito previsto para resposta acima de 65.535 bytes está errado |
| `server-authority-anticheat` | **Aprovada com ressalvas** | Mapa "confere / acredita" fiel ao código; a repetição de pacote está no modelo de ameaça errado e a sessão única tem duas categorias |
| `database-persistence` | **Aprovada com ressalvas** | Janelas da troca reais por leitura; o teste de J1 como escrito não reproduz, e J3 subestima o efeito (pode criar Zen) |
| `event-scheduling` | **Aprovada** | 10 de 10 citações batem; as três suspeitas fortes (fim repetido, invasão que reabre cheia, chave do cerco no horário de verão) se sustentam na leitura |
| `telemetry-analytics` | **Aprovada com ressalvas** | Uma chance atribuída ao código está errada (grave, correção de uma linha); o registro de IP está subdeclarado |
| `pvp-playtesting` | **Aprovada com ressalvas** | Método bom e honesto; uma citação de linha errada e uma frase entre aspas tirada de fonte que a pesquisa não conseguiu ler |

Formato: as seis têm as 13 seções do modelo, cabeçalho válido, `SKILL.md` entre 127 e 140 linhas, exemplo com dados do projeto e checklist de sim/não. Nenhuma recomenda trocar transporte, modelo de rede, banco ou adotar biblioteca; todas mandam o que é arquitetura para o Diretor.

## 2. Citações conferidas

77 citações abertas no código. **69 batem, 4 batem em parte, 4 não batem.** Prioridade às afirmações fortes ("não confere", "sem transação", "só em memória", "corrida").

| # | Skill | Citação | Afirmação da skill | Resultado |
|---|---|---|---|---|
| 1 | netcode | `Client/Scripts/Game.cs:62,260-264` | Consulta a cada 0,2 s, uma por vez | Bate |
| 2 | netcode | `Game.cs:55,1231-1241` | Posição a cada 0,25 s, só se mudou | Bate |
| 3 | netcode | `Game.cs:100,292-296` | Ficha a cada 2 s, só com HP/MP faltando | Bate |
| 4 | netcode | `Game.cs:95,249-253` | Chão a cada 3 s | Bate |
| 5 | netcode | `Client/Scripts/Network/ServerConnection.cs:77-102` | Semáforo: um pedido por vez | Bate |
| 6 | netcode | `GameTcpListener.cs:82` | Uma tarefa por conexão, em paralelo | Bate |
| 7 | netcode/anticheat | `GameTcpListener.cs:158-161`; `SecureChannel.cs:139-151`; `PROTOCOL.md:36` | Sequência não conferida; o documento diz que descarta | Bate (nenhuma comparação de sequência em `Server.Network`) |
| 8 | netcode | `MonsterWorld.cs:113` | Um lock global | Bate |
| 9 | netcode | `MonsterWorld.cs:225-233` | `PlayersNearLocked` varre todos os jogadores do servidor | Bate |
| 10 | netcode | `MonsterService.cs:20-46` | ~4 leituras a cada 2 s | Bate (cartas, personagem, equipados, guilda) |
| 11 | netcode | `MonsterService.cs:109-118` | 100 ms, `PeriodicTimer`, `dt ≤ 0,5` | Bate |
| 12 | netcode | `MonsterService.cs:122-170` | Grava no banco dentro do laço | Bate |
| 13 | netcode | `WorldPvpService.cs:55-65,84,140` | Golpe em jogador: ~5 leituras, 1 gravação | Bate |
| 14 | netcode | `SkillService.cs:536-540` | Área: por alvo, 1 leitura + golpe com gravação | Bate |
| 15 | netcode | `WorldService.cs:47,79` | Movimento lê e grava | Bate |
| 16 | netcode | `PacketHeader.cs:9`; `GameTcpListener.cs:887` | Conversão sem conferência; acima de 65.535 "corromperia o quadro" | **Em parte**: a conversão `(ushort)` sem conferência é real; o efeito não é quadro corrompido (achado M1) |
| 17 | netcode | `ChaosCastleRules.cs:19` | 70 jogadores | Bate |
| 18 | anticheat | `GameTcpListener.cs:43-50,779` | Personagem vem da sessão | Bate |
| 19 | anticheat | `WorldService.cs:22-23` | Só personagem da própria conta | Bate |
| 20 | anticheat | `WorldService.cs:15,56-74` | Movimento: distância ≤ 50, limites, movimento antigo | Bate |
| 21 | anticheat | `MonsterWorld.cs:9-11` | 35 / 70 / 60 | Bate |
| 22 | anticheat | `WorldPvpService.cs:66-68` | Recarga do ataque normal | Bate |
| 23 | anticheat | `SkillService.cs:162` | Recarga da habilidade | Bate |
| 24 | anticheat | `SkillService.cs:65` | Atordoado não age | Bate |
| 25 | anticheat | `ChatService.cs:114-120` | Limite de taxa só no chat | Bate |
| 26 | anticheat | `GameTcpListener.cs:847` | Limite de criação de conta | Bate (é por conexão: ver L3) |
| 27 | anticheat | `MonsterWorld.cs:541` | Grade de obstáculos só para monstros | Bate |
| 28 | anticheat | `SkillService.cs:739-741` | Teleporte confere distância, não parede ("a confirmar") | Bate: `ClassicSkills.TeleportProblem` (`ClassicSkills.cs:173-174`) só mede distância; nenhuma consulta a `MapObstacles` em `TeleportAsync` (`:732-750`). Pode deixar de ser "a confirmar" quanto à leitura |
| 29 | anticheat | `SkillService.cs:502`; `ClassicSkills.cs:58-63`; `Game.Skills.cs:24` | Servidor aceita 70; 2–3 casas só no cliente | Bate (`WeaponStrikeTiles` só é chamado no cliente) |
| 30 | anticheat | `SkillCooldownRegistry.cs:19-24`; `AttackCooldownRegistry.cs:17-22` | Não atômico; corrida exige 2ª conexão | Bate. O raciocínio está certo: `ReadFramedPacketsAsync` aguarda cada pedido antes de ler o próximo |
| 31 | anticheat | `WorldService.cs:17-39` | `EnterWorld` não confere se já está no mundo | Bate |
| 32 | anticheat | `MonsterWorld.cs:29,516-517` | Presença some após 6 s | Bate |
| 33 | anticheat | `WorldPvpService.cs:36` | Ausente não é atacável | Bate |
| 34 | anticheat | `SkillService.cs:189` | Retorno de `TryConsume` de mana ignorado | Bate |
| 35 | anticheat | `ServerConnection.cs:568` | Cliente manda `UseSkillOnPlayerRequest` | Em parte: a linha é o comentário do método (que diz, desatualizado, "só no Chaos Castle ou no Castle Siege"); o método começa em `:569` |
| 36 | anticheat | `ActiveControlRegistry.cs:28-45` | Teto e imunidade do controle | Bate |
| 37 | anticheat | `GameTcpListener.cs:479-482,722-738` | Roteamento, personagem da sessão | Bate |
| 38 | persistence | `MuDbContext.cs:11-32` | 10 tabelas | Bate (10 `DbSet`) |
| 39 | persistence | `Persistence/Migrations/` | 25 migrações | Bate |
| 40 | persistence | `DevelopmentSeed.cs:23`; `Program.cs:90` | `MigrateAsync` em qualquer ambiente | Bate |
| 41 | persistence | busca `BeginTransaction`, `IsConcurrencyToken`, `xmin`, `IsolationLevel` | Nenhuma transação explícita nem token | Bate (repeti a busca: zero resultados) |
| 42 | persistence | `TradeService.cs:231` | Um `SaveChangesAsync` na troca | Bate |
| 43 | persistence | `TradeService.cs:205-208` | Quatro leituras sem trava | Bate |
| 44 | persistence | `TradeService.cs:193,199` | Sai do lock e executa | Bate |
| 45 | persistence | `TradeService.cs:90-98` | `NearProblem` depois da ação | Bate |
| 46 | persistence | J1: `VaultService.cs:165-167` | Guardar Zen no baú durante a execução da troca duplica Zen; teste "troca só com item" | **Em parte**: o baú não olha a troca (real); o teste descrito não reproduz (achado M3) |
| 47 | persistence | J3: `TradeService.cs:193,205-232` | Dupla execução "não cria Zen" | **Não bate** (achado M4) |
| 48 | persistence | `TradeService.cs:177-183`; `PersonalStoreService.cs:90,139-152` | Troca não olha a loja; compra não olha a troca | Bate |
| 49 | persistence | `ItemService.cs:99-103,115-128` | Chão: efeito em memória antes de gravar | Bate |
| 50 | persistence | `GroundItemRegistry.cs:32`; `ItemService.cs:126` | Id do item se perde no chão | Bate |
| 51 | persistence | `GuildWarService.cs:31-33` | Guerra só em memória | Bate |
| 52 | persistence | `PROJECT_STATUS.md:154` | Sem cópia de segurança | Bate |
| 53 | persistence | "`TradeService.Close` não tem chamador fora do serviço" | P-05 | Bate (busca sem chamador) |
| 54 | event | `BloodCastleService.cs:373-383` | `PeriodicTimer` de 1 s, exceção vira aviso | Bate |
| 55 | event | `CastleSiegeService.cs:21,40` | Campo de relógio, construtor fixa `Now` | Bate |
| 56 | event | `InvasionService.cs:10,20` | Só a invasão aceita relógio | Bate |
| 57 | event | `BloodCastleService.cs:255-265,281-306` | Fim não idempotente: paga de novo | Bate. Comprovado por leitura: o filtro de `:258` (`Players.Count > 0 && Winner is null`) não exclui o castelo já pago, e a fase só muda em `:262` |
| 58 | event | `CastleSiegeService.cs:51,177` | Chave do ciclo muda 1 h no horário de verão | Bate; a raiz é `CastleSiegeRules.cs:70-73` (usa o `Offset` de agora para o domingo 0h) |
| 59 | event | `InvasionRules.cs:32`; `InvasionService.cs:41-42,60-64` | Reinício reabre a invasão com 30 min cheios | Bate (`Ends = now + Duration`) |
| 60 | event | `ChaosCastleService.cs:219` | `Done = true` antes de gravar | Bate |
| 61 | event | `BloodCastleService.cs:174-178`; `DevilSquareService.cs:143-147`; `ChaosCastleService.cs:320-324` | Item de entrada gravado na entrada | Bate |
| 62 | event | `Program.cs:32,35,38,41,59` | Registro dos relógios | Bate |
| 63 | event | busca `RespawnPoint`/`Is*Castle` | Ninguém devolve à cidade no login | Bate (só os `Exit*` dos próprios serviços) |
| 64 | telemetry | busca `Metrics`, `Meter`, `OpenTelemetry`, `Stopwatch`… | Nenhum resultado | Bate |
| 65 | telemetry | `appsettings.json:2-8` | Log padrão, console | Bate |
| 66 | telemetry | `GameTcpListener.cs:94,124,154` | IP registrado na conexão | **Em parte** (achado M6) |
| 67 | telemetry | `LoginService.cs:28` | Último login sobrescreve | Bate |
| 68 | telemetry | `ItemService.cs:141` | `JewelOutcome` descartado | Bate |
| 69 | telemetry | "cerca de 24 chamadas" de `ILogger` | — | **Não bate**: 35 chamadas em `Server/src` (13 só em `GameTcpListener.cs`); o número veio da auditoria |
| 70 | telemetry | `ChaosMixRules.cs:53` | "Máquina +10 → +11: 60%" | **Não bate** (achado G1) |
| 71 | telemetry | `WorldPvpService.cs:147-170` | Campos do abate à mão no ponto do código | Bate |
| 72 | playtest | `PvpParityTests.cs:54-64` | Teste confere teto e imunidade | Bate |
| 73 | playtest | `ActiveControlRegistry.cs:16-17` | 1,5 s + 3 s: não reaplica antes de 4,5 s | Bate |
| 74 | playtest | `WorldPvpService.cs:66-67`; `SkillService.cs:63-165` | Lentidão só na recarga do ataque normal | Bate |
| 75 | playtest | `ClassFormulas.cs:165-179` | Acerto PvP do mago `3×nível + 4×Agi` | Bate |
| 76 | playtest | `CastleSiegeRules.cs:136-139` | Debug: estruturas com 1/50 do HP | Bate |
| 77 | playtest | `Client/Scripts/Game.cs:54,61` (em `references/fundamentos.md:49`) | Intervalos de consulta e posição | **Não bate**: são `:55` e `:62` (`:54` é `BowRange`, `:61` é comentário) |

## 3. Achados

### Graves

**G1 — `telemetry-analytics/examples/fichas-abate-pvp-e-aprimoramento.md:77` — chance errada atribuída ao código.** A tabela diz "Máquina +10 → +11 | 60% (`P/ChaosMixRules.cs:53`)". O índice é `nível atual − SoulCap` (`ChaosMixRules.cs:163`, `SoulCap = 9` em `JewelRules.cs:33`): 60% é **+9 → +10**; +10 → +11 é **55%**. O mesmo exemplo manda "fora do intervalo: investigar o sorteio". Com a chance errada, um resultado correto (55%, n ≈ 370, ±5) cai na borda do intervalo e abre uma investigação de defeito que não existe. **Correção:** trocar a linha por "+9 → +10: 60%" ou "+10 → +11: 55%", e citar `ChaosMixRules.cs:53,163`. A linha "+14 → +15: 35%" está certa.

Não achei decisão embutida nem defeito inventado nas seis.

### Médios

**M1 — `multiplayer-netcode-performance/SKILL.md:48`, `:100`; `references/fundamentos.md:72`; `examples/cerco-com-n-jogadores.md:57` — efeito errado para resposta acima de 65.535 bytes.** A skill prevê "quadro corrompido" ou "cliente recebe lixo". Em `GameTcpListener.cs:887-890` o tamanho truncado é usado para **alocar** o vetor (`new byte[totalLength]`), e `encryptedPayload.CopyTo(packet, 8)` lança exceção porque o destino é menor; a exceção sobe até `GameTcpListener.cs:135-138`, que **encerra a conexão**. Nada parcial é enviado. Continua "a confirmar com teste", mas a previsão deve ser "a conexão do cliente cai", não "lixo". **Correção:** reescrever as quatro passagens; o sinal de risco vira "cliente desconecta quando muitos jogadores ficam visíveis" e "Conexão … encerrada com erro" no log.

**M2 — `server-authority-anticheat/examples/golpe-de-habilidade-em-jogador.md:12,39,53`; `references/fundamentos.md:28` — repetição de pacote no modelo de ameaça errado.** A falta de conferência de sequência é real (citação 7), mas o atacante dela não é o jogador trapaceiro: ele tem as chaves da própria sessão e pode mandar um pedido novo a qualquer hora, então repetir o pacote não lhe dá nada a mais. A repetição na mesma sessão só interessa a quem está no meio da rede e consegue injetar no fluxo TCP; entre sessões, a chave e o sal mudam. A lista "em que o servidor acredita no cliente" (item 5) e o teste "reenviar o mesmo pacote: processado de novo" levam o revisor a gastar esforço no lugar errado. O que protege contra o cliente é a **idempotência** das operações de valor (pedido repetido de propósito ou por nova tentativa), que já está em `database-persistence`. **Correção:** separar "divergência do protocolo (`PROTOCOL.md:36`), atacante na rede" de "pedido repetido pelo próprio cliente → idempotência", e tirar o item 5 da lista de confiança no cliente.

**M3 — `database-persistence/examples/troca-entre-jogadores.md:31-35,64`; `SKILL.md:74`; `checklists/validacao.md:6` — o teste de J1 não reproduz, e "mesma linha" está largo demais.** O EF Core grava só as **colunas modificadas**, e uma propriedade só fica modificada se o valor mudar. Na troca "só com item" (teste de J1, `:64`), `a.Zen += 0 − 0` não muda o valor, o `UPDATE` não inclui `Zen` e o depósito no baú **não** se perde. A janela J1 é real (o baú não confere troca aberta: `VaultService.cs:156-170`; a troca grava `Zen` em valor absoluto: `TradeService.cs:229-231`), mas só quando a troca move Zen. **Correção:** o teste de J1 precisa de Zen na troca (ex.: B oferece 1.000). Em "Como analisar" e no checklist, trocar "quem mais escreve nesta **linha**" por "nesta **coluna**": movimento (`PositionX/Y`) em paralelo com a troca (`Zen`) não conflita; `Zen` com `Zen`, sim.

**M4 — `database-persistence/examples/troca-entre-jogadores.md:45-46` — J3 diz "não cria Zen", mas pode criar.** A segunda execução lê `a` em `TradeService.cs:205` e `b` em `:206`, com uma espera entre as duas. Se a gravação da primeira execução cair nesse intervalo: `a` vem velho (Z_a) e é gravado Z_a − x, igual ao que a primeira já gravou; `b` vem novo (Z_b + x) e é gravado Z_b + 2x. **A paga uma vez e B recebe duas: x de Zen criado do nada.** A ordem inversa destrói x. A janela é curta, mas existe. **Correção:** mudar o "Efeito" de J3 para "transfere a mais, e numa intercalação cria ou destrói Zen" e acrescentar ao teste a conferência da soma total, não só do Zen de A.

**M5 — Sessão única com duas categorias.** `server-authority-anticheat/SKILL.md:61` e `database-persistence/SKILL.md:52` põem a sessão única (P-01) em "espera decisão do Diretor"; `server-authority-anticheat/examples/golpe-de-habilidade-em-jogador.md:60` a classifica como "B do Game Director". `PROJECT_STATUS.md` registra P-01 como pendência de Backend, de prioridade Alta. O agente que ler as duas não sabe se pode encaminhar a correção. **Correção:** escolher uma só categoria nas três passagens. Minha recomendação, e quem decide é o Diretor: B, porque só faz valer a autoridade aprovada; ela vira A apenas se a regra escolhida mudar o que o jogador sente (por exemplo, derrubar a conexão antiga sem aviso).

**M6 — `telemetry-analytics/SKILL.md:53`; `references/fundamentos.md:62`; `examples/…:83` — registro de IP subdeclarado.** A skill diz que o IP vai para o log ao abrir e fechar a conexão (`:94,124,154`). Ele também sai em **cada ataque a monstro** (`GameTcpListener.cs:691-693`), **cada habilidade** (`:714-716`), na **entrada no mundo com o nome do personagem** (`:783-784`) e no **login com o nome de usuário e o resultado** (`:830-831`), todos em `Information`, que é o nível padrão (`appsettings.json:4`). Para privacidade, o fato relevante é que o log **liga IP a conta**. Para custo (`fundamentos.md:67`, "um registro a mais é pequeno"), já existe um registro de texto por golpe no caminho quente. **Correção:** listar as seis linhas, dizer que o log liga IP a usuário e a personagem, e citar o log por golpe como custo já existente que precisa ser medido.

**M7 — `pvp-playtesting/SKILL.md:58`; `references/fundamentos.md:14` — frase entre aspas de fonte não lida.** "Experimentos simulados não substituem testes com muitos jogadores reais" vem de R05 [61], que a bibliografia marca como "trecho (PDF ilegível)", com autores não confirmados. A skill a apresenta como citação literal, sem repassar a ressalva. "Uma simulação não diz se o jogo é divertido" ([64]) é grau B e também só trecho. A conclusão é razoável, mas a força da frase vem de uma fonte que ninguém leu. **Correção:** tirar as aspas e escrever "segundo o trecho de busca de R05 [61] (PDF não lido)" e "[64], grau B, trecho".

### Leves

- **L1** `pvp-playtesting/references/fundamentos.md:49`: `Client/Scripts/Game.cs:54,61` → `:55,62`.
- **L2** `telemetry-analytics/SKILL.md:49`: "cerca de 24 chamadas" → 35 (contadas em `Server/src`). O erro vem da auditoria F, que também deve ser corrigida.
- **L3** `server-authority-anticheat/SKILL.md:47`: o limite de 5 criações de conta é **por conexão** (`GameTcpListener.cs:53,847`); reconectar zera a contagem. Vale dizer isso ao listar o que limita taxa.
- **L4** `server-authority-anticheat/SKILL.md:57`; `references/fundamentos.md:34`: a "fuga por desconexão" também funciona **sem desconectar**. Um cliente alterado que para de consultar e de andar por 6 s sai de `_players` (`MonsterWorld.cs:516-517`) e deixa de ser atacável (`WorldPvpService.cs:36`), continuando conectado. Acrescentar como variante, a confirmar.
- **L5** `database-persistence/examples/troca-entre-jogadores.md:50-51` (J4): "A recebe Zen da troca e da loja" só vale se a troca não mexer no Zen de A. Se mexer, `owner.Zen` (`PersonalStoreService.cs:151`) e `a.Zen` (`TradeService.cs:229`) são a mesma coluna e a última gravação apaga a outra: C paga, A não recebe, e o Zen some. Descrever os dois casos.
- **L6** `database-persistence/examples/troca-entre-jogadores.md:55` (J5): "a confirmar o que o `GameTcpListener` faz com a exceção" pode ser respondido por leitura. A conexão de quem disparou é encerrada (`GameTcpListener.cs:135-138`) e a sessão fica com os dois OK; o próximo OK do parceiro executa de novo.
- **L7** `database-persistence/SKILL.md:45` e `pvp-playtesting/SKILL.md:51` citam a recarga não atômica sem a ressalva de que a corrida só existe com duas conexões (P-01) e é "a confirmar". `server-authority-anticheat/SKILL.md:54` tem a ressalva; repetir a mesma forma nas duas.
- **L8** `multiplayer-netcode-performance/SKILL.md:56`: "Riot mediu 100× a 10.000×" sem "em alguns casos" e sem "FPS 5×5, não MMO", que R05 linha 55 traz. A tabela de `references/` tem a ressalva de gênero; o `SKILL.md`, que é o que entra no contexto, não.
- **L9** `server-authority-anticheat/SKILL.md:95`: apoia "somar distância no tempo de chegada" em R05 [33][34] sem dizer que [34] é grau C, só trecho (a ressalva está em `references/fundamentos.md:10`).
- **L10** `database-persistence/references/fundamentos.md:88-93`: os casos de mercado [15][26][27][28] são "trecho" na bibliografia do R05 e a tabela não diz isso. Em `:21`, `xmin` [46] é trecho e R05 traz uma ressalva (grau C) sobre a volta do contador e tabelas particionadas que não foi repassada.
- **L11** `database-persistence/references/fundamentos.md:101` acrescenta uma fonte externa nova (Microsoft Learn) dentro da skill. O modelo (§3, "Fontes") pede que as fontes externas fiquem na bibliografia do relatório. A fonte é boa (grau A, com data); só falta levá-la ao R05 ou a um adendo.
- **L12** `event-scheduling/SKILL.md:61`: aponta `CastleSiegeService.cs:51,177`; a causa está em `CastleSiegeRules.cs:70-73`. A mesma troca de offset também desloca `PhaseAt` em 1 h, não só a chave.
- **L13** `event-scheduling/SKILL.md:66` × `references/fundamentos.md:48`: persistir o estado do evento é "A quando troca tecnologia ou acrescenta dependência" num e "A se mudar o modelo de dados aprovado" no outro. Unificar o critério.
- **L14** `telemetry-analytics/references/fundamentos.md:25-37` cita linhas de outras skills (`competitive-pvp :120` etc.). O validador não confere esse formato, e a referência quebra na primeira edição da outra skill. Preferir o nome da seção.

## 4. Suspeitas da skill que a leitura confirma ou derruba

| Suspeita | Skill | Minha leitura |
|---|---|---|
| Fim do Blood Castle paga duas vezes se uma gravação falhar | event | **Real** por leitura (citação 57). Para virar teste, é preciso injetar a falha no `SaveChangesAsync` do 2º castelo |
| Invasão reabre com 30 min cheios a cada reinício | event | **Real** (citação 59) |
| Inscrição do cerco "some" no horário de verão | event | **Real** se a máquina estiver num fuso com troca de hora (citação 58) |
| Recarga dupla por corrida | anticheat | **Real só com duas conexões** (P-01). Com uma conexão, impossível: o pedido é aguardado antes do próximo |
| Largar no chão duplica com duas conexões | persistence | **Real** por leitura: o chão é criado em `ItemService.cs:99` e o segundo `SaveChanges` falha em `:103` com o item já no chão |
| J2 (isca: baixar o Zen durante a execução) | persistence | **Real** por leitura: `ExecuteAsync` lê `session.A.Zen` ao vivo em `:215` e `:229`, e o `SetZen` de A (`:169`) muda o valor sem interromper |
| J3 dupla execução | persistence | **Real** e pior do que a skill diz (M4) |
| Quadro corrompido acima de 65.535 bytes | netcode | **Falsa como descrita**: o efeito é a conexão encerrada (M1) |
| `Random` compartilhado entre conexões | netcode | Não concluí. `Random` não é seguro entre threads; o efeito real em .NET 10 depende da implementação. Mantenho "a confirmar" |

## 5. Utilidade para quem revisa (QA e segurança)

**O que me ajuda de verdade numa revisão real:**
- `server-authority-anticheat/checklists/mensagem-nova.md` é o item mais útil das seis. Ele cobre o que `revisar-seguranca` não diz por mensagem: a regra que só existe no cliente (procurar a constante nos dois lados), a conferência e a gravação numa operação só, duas conexões do mesmo personagem e o teto de tamanho da resposta. Uso como está.
- O exemplo do pacote ao dano (`golpe-de-habilidade-em-jogador.md`) é um mapa pronto de "confere / acredita" do caminho de PvP, com arquivo:linha certo em 19 de 20 linhas.
- `database-persistence/templates/analise-de-fluxo.md` e as janelas J1 a J5 dão o roteiro do teste de corrida que falta no projeto (P-09). Com as correções M3 e M4, serve de base direta para os testes.
- A matriz de reinício de `event-scheduling` dá casos de teste prontos que ninguém tinha listado (item de entrada perdido, fim repetido, invasão estendida).

**O que falta:**
- **Como montar o banco de teste.** As três skills de servidor exigem "PostgreSQL de verdade, nunca o do Diretor", mas nenhuma diz como fazer isso dentro das regras atuais (uma porta, um banco; P-09). Corretamente, dizem que a ferramenta é decisão de arquitetura. Mesmo assim, falta o passo intermediário possível hoje: um banco separado na mesma instância, com string de conexão própria e limpeza ao final.
- **Negação de serviço antes da autenticação:** número de conexões por endereço, tamanho do cabeçalho menor que 8 (`payloadSize` negativo em `GameTcpListener.cs:159`), handshake sem limite. Não está no catálogo de `server-authority-anticheat`.
- **Exceção que derruba a conexão como vetor:** qualquer exceção num serviço encerra a conexão (`GameTcpListener.cs:135-138`). Para cada fluxo de valor, convém perguntar "o que ficou feito em memória antes da exceção?" (J5 e o chão são dois casos). Hoje isso está espalhado; caberia como pergunta fixa no template de fluxo.
- **Segredo no repositório:** `appsettings.json:10` tem senha de banco de desenvolvimento versionada. Está fora do tema das seis, mas `database-persistence`, que fala de cópia e migração, não menciona credencial.

**O que sobra ou repete:**
- "O cliente é hostil" e o formato do relato repetem `revisar-seguranca`, mas de forma curta e apontando para ela. Aceitável.
- A escada de carga 3 → 10 → 30 e o "nunca no servidor do Diretor" aparecem em `multiplayer-netcode-performance` (`references/fundamentos.md:78`, `SKILL.md:88`) e em `pvp-playtesting` (`references/fundamentos.md:46,51`). A divisão é declarada, mas o texto está duplicado: deixar só em `pvp-playtesting` e apontar.
- A recarga não atômica aparece em quatro skills; a ressalva de P-01 está em só uma (L7).
- Não repete `testes-automatizados`: `pvp-playtesting` aponta para ela em vez de copiar as regras de teste ao vivo.

## 6. Fontes externas

- Todas as afirmações de mercado das seis citam o R05 (ou o R04/R01) com o número da bibliografia. Conferi Wintergrasp 3.1 (R01 [39]), EVE 2008 (R04 [7]), Riot (R05 [30]), TiDi (R05 [9]), New World (R05 [23][24][26]): o que a skill diz está no relatório.
- Quando a fonte é "trecho" ou Hipótese, a ressalva foi repassada na maior parte dos casos (`[41] só resumo`, `[34] grau C` em `references/`, Hipótese da consulta periódica, pool do Npgsql como Hipótese). As exceções são M7, L8, L9 e L10.

## 7. Fronteiras

- **Entre as seis:** as tabelas "Não use quando" estão consistentes entre si; cada assunto tem um dono (estado de evento em `event-scheduling`, gravação em `database-persistence`, nomes de métrica em `telemetry-analytics`). A sobreposição real é a escada de carga e a recarga, citadas acima.
- **Com `live-operations` e `mmorpg-economy`:** `database-persistence/SKILL.md:28` manda a resposta a duplicação para "`live-operations` e o roteiro econômico de `mmorpg-economy`". As duas têm roteiro de incidente: `live-operations/SKILL.md:66` com seis passos (conter, medir, remover, punir, comunicar, prevenir) e `mmorpg-economy` com cinco. Convém um só dono, com o outro apontando para ele.
- `mmorpg-economy/SKILL.md:87` diz "qualquer fluxo sem transação é suspeito", e `database-persistence/SKILL.md:83` lista como erro "não tem transação, então nada é atômico". As duas não se contradizem, mas um leitor apressado lê assim. Alinhar a frase de `mmorpg-economy` com a de `database-persistence` (um `SaveChanges` é atômico; o furo é a leitura velha).

## 8. O que não conferi

- Não rodei testes nem reproduzi nenhuma corrida, nenhum reinício e nenhum pacote acima de 65.535 bytes. Tudo o que está aqui é leitura.
- Abri 77 das cerca de 430 citações `arquivo:linha` destas seis skills. Não conferi as contas numéricas da estimativa do cerco (bytes por `PlayerView`, banda), só os tamanhos dos campos em `MonsterMessages.cs:166-179`.
- Não abri as decisões em `DECISIONS.md` além das #28, #134 e #186; os outros números de decisão foram aceitos pela coerência com o código.
- Não conferi as linhas de outras skills que `telemetry-analytics` cita (`competitive-pvp :120` etc.) nem o registro de teste de uso em `VALIDACAO.md`.
- Não li `pvp-playtesting/templates/plano-de-playtest.md` por inteiro; os outros modelos foram lidos.
- Não confirmei o comportamento de `System.Random` usado entre threads no .NET 10.
