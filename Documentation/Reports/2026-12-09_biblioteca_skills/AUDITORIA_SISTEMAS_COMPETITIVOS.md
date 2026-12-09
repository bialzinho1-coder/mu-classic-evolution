# Auditoria dos sistemas competitivos — o que existe de verdade no projeto

> Feita em 2026-12-09 pelo `software-architect`, só com leitura (não compilou, não rodou testes, não abriu o jogo), para a missão da biblioteca de skills. O Game Director conferiu por amostragem no código: o campo `PvpDamageReduction` só é declarado, ninguém escreve em `Guild.Score`, não há transação nem controle de concorrência no banco, nenhum teste chama `WorldPvpService`, `SkillService` ou `CombatService`, e o movimento só confere a distância por pedido.
>
> Marcas: **[C]** conferido no código · **[D]** lido só em documento ou decisão · **[S]** suposição.
>
> **Regra para quem escreve skill:** onde este relatório e o GDD divergem, vale o código e a decisão citada (seção H). As skills apontam para os arquivos daqui, não para as fórmulas do GDD.

Caminhos abreviados: `Persistence/` = `Server/src/MuClassicEvolution.Server.Persistence/`; `Host/` = `Server/src/MuClassicEvolution.Server.Host/`.

## A. Combate e PvP

| Peça | Onde (arquivo:linha) | Decisão | Testes | Estado |
|---|---|---|---|---|
| Dano final `max(1, ataque − defesa)`, crítico ×2, Excelente ×1,3 | `Persistence/CombatFormulas.cs:160-174` | #25, #41 | `CombatFormulasTests` | Implementado e testado [C] |
| Chance de crítico `min(30%, AGI/500)` + Sorte do item | `CombatFormulas.cs:91,165` | #25, #90 | `CombatFormulasTests` | Implementado e testado [C] |
| Excelente só sai da opção da arma (não é mais 10% fixo) | `CombatFormulas.cs:159-161,169` | #91 | `ExcellentEffectsTests` | Implementado e testado [C] |
| Ataque pela classe e defesa por Agilidade da classe | `CombatFormulas.cs:42,84`; `ClassFormulas.cs` | #83 | `ClassFormulasTests` | Implementado e testado [C] |
| Golpe em monstro | `Host/CombatService.cs:99-281` | #109, #112 | Só as regras; o serviço não tem teste | Implementado, serviço sem teste [C] |
| **Golpe em jogador (todo PvP passa por aqui)** | `Host/WorldPvpService.cs:81-172` (`HitAsync`) | #94, #106 | Nenhum teste chama `WorldPvpService` | **Implementado sem teste** [C] |
| Acerto no PvP: taxa de ataque contra taxa de defesa | `CombatFormulas.cs:117-123`; uso em `WorldPvpService.cs:97-100` | #51, #109 | `CombatAndWallsTests109` | Regra testada [C] |
| Bloqueio de escudo, absorção da asa, cavalo, −4%, Defesa, Barreira de Alma, reflexo | `WorldPvpService.cs:101-119,132-137` | #92, #106, #107 | Nenhum no caminho de PvP | Implementado sem teste [C] |
| SD: máximo pelos atributos; segura 90% do dano em **todo** PvP; recarga na cidade | `VitalsRules.cs:21`; `ShieldRegistry` em `AbilityGaugeRegistry.cs:53-70`; `WorldPvpService.cs:123-124` | #105 | `VitalsTests105`, `RegistryTests` | Implementado e testado [C] |
| SD antigo (asa + escudo × 8) | `CombatFormulas.cs:184,191` | #34 | `CombatFormulasTests:80-87` | Código parado: só os testes usam [C] |
| Teto de 40% do HP por golpe, aplicado à parte que vai para o HP depois do SD | `CombatFormulas.cs:202-205`; `WorldPvpService.cs:125` | #37, #40 | `CombatFormulasTests:93-94` | Testado; vale em todo PvP [C] |
| Velocidade de ataque `max(300, 1000 − SpeedAgi×1,5)` ms − velocidade do item | `CombatFormulas.cs:180-181`; `WorldPvpService.cs:66-68` | #34, #91 | `CombatFormulasTests` | Testado [C] |
| Recarga por habilidade (piso de 50%), independente do ataque normal; não há recarga global | `CombatFormulas.cs:212`; `SkillCooldownRegistry.cs:15-26` | #44, #66 | `SkillBarTests` | Testado [C] |
| Alcance: corpo a corpo 35, habilidade 70, área 60, arco 70 (unidades lógicas) | `MonsterWorld.cs:7-11`; `ArcheryRules.cs:19` | #65, #78 | — | Sem teste [C] |
| Habilidade de alvo único em jogador | `SkillService.cs:492-509` | #94 | — | Sem teste [C] |
| Habilidade em área em jogador (sozinha no Chaos Castle e no cerco; com Ctrl no mundo aberto) | `SkillService.cs:523-546` | #106 | `PvpParityTests:37` | Parcialmente testado [C] |
| Controle: duração máxima 1,5 s e imunidade de 3 s ao mesmo tipo; Gelo deixa lento 50%, Flecha de Gelo congela | `ActiveControlRegistry.cs:16-45`; `SkillService.cs:512-520` | #48, #106 | `PvpParityTests:55-64` | Testado [C] |
| Veneno em jogador | `SkillService.cs:514` | #113 | `WizardPoisonTests113` | Testado [S] |
| Cura e buffs (de grupo ou pessoal, cura instantânea) | `BuffEffectCatalog.cs:18-78`; `SkillService.cs:605-621,712` | #47, #84, #107 | `ClassicSkillsTests`, `DarkLordTests` | Testado [S] |
| Mana (2%/s) e AG (recarga a cada 3 s, custo por habilidade) | `CombatFormulas.cs:240`; `SkillService.cs:144-193`; `SkillCatalog.cs:13` | #42, #105 | `VitalsTests105` | Testado [C] |
| Invocação da elfa ataca jogador | `MonsterService.cs:146-147`; `MonsterWorld.cs:692-697` | #106 | `PvpParityTests:15` | Testado [C] |
| Onde há PvP: fora da cidade; não contra a própria party nem aliado de cerco; nunca em Blood Castle ou Devil Square | `WorldPvpService.cs:33-48`; `PkRules.cs:34-41` | #94, #108, #118 | `PkTests`, `TownAndPartyTests108` | Testado [C] |
| Duelo combinado entre dois jogadores | — | — | — | **Não existe** [C] |
| PK: Aviso, PK 1, PK 2; 3 h de jogo por degrau; matar monstro tira 60 s; legítima defesa de 60 s | `PkRules.cs:15-71`; `WorldPvpService.cs:9-18,204-236` | #94 | `PkTests` (6) | Regras testadas, relógio sem teste [C] |
| Penalidade de morte: XP e Zen (2/3/6/10%), item equipado do PK cai (20% ou 40%); nada abaixo do nível 10 | `PkRules.cs:74-85`; `DeathPenalty` em `WorldPvpService.cs:176-201` | #94 | `PkTests` (regras) | `DeathPenalty.Apply` sem teste [C] |
| PK não compra nos NPCs nem usa teleporte pago | `WorldService.cs:97`; loja não conferida | #94 | — | Teleporte [C]; loja [D] |
| Proteção de iniciante | Só a falta de penalidade abaixo do nível 10 (`PkRules.cs:30`) | #94 | `PkTests` | Não há imunidade a PvP por nível [C] |
| Guerra, hostilidade, Chaos Castle e cerco sem PK | `WorldPvpService.cs:151-160` | #98, #102, #103, #111 | `GuildWarTests` (regras) | Ramo do serviço sem teste [C] |

## B. Guildas, Castle Siege e eventos

| Peça | Onde | Decisão | Testes | Estado |
|---|---|---|---|---|
| Criar guilda: nível 100, 1 milhão de Zen, nome de até 8 caracteres, único | `GuildService.cs:15-67` | #18, #31 | `GuildWorldTests` [S] | Implementado [C] |
| Limite de membros: nível do mestre/10 (+ Comando/10 no Dark Lord), entre 10 e 80 | `DarkLordRules.cs:157-163`; `GuildService.cs:117-118` | #82 | `DarkLordTests` [S] | Implementado [C] |
| Hierarquia: só Mestre e Membro | `Guild.cs:3-7` | #18 | — | Implementado [C] |
| Aliança de até 4 guildas, com aceite | `GuildService.cs:196,230`; `Guild.cs:25` | #18, #103 | `CastleSiegeTests` [S] | Implementado [C] |
| Guerra de guildas: 60 min, espera de 24 h, pedido vale 2 min, **fica só em memória** | `GuildWarService.cs:14-16,188-209` | #98 | `GuildWarTests` (3) | Testado; reiniciar o servidor apaga a guerra [C] |
| Hostilidade entre alianças (gravada no banco) | `GuildWarService.cs:39-87`; `Guild.cs:37` | #111 | — | Sem teste [C] |
| Chat da guilda (`@`), de party (`~`) e sussurro | `ChatRules.cs:7-12,65-70` | #73, #97 | `ChatTests` | Testado [C] |
| **Pontuação de guilda** (+100, +50, +10) | Campo `Guild.Score` em `Guild.cs:28` | #19 | — | **O campo existe e ninguém escreve nele** [C] |
| Cerco, calendário semanal: inscrição dom–seg, marcas na terça, anúncio quinta 12h, batalha sábado 21h–23h | `CastleSiegeRules.cs:70-98` | #103 | `CastleSiegeTests` (8) | Testado [C] |
| Seleção das 3 melhores guildas (marcas×5 + membros + nível do mestre/4; mestre nível 200; 20 membros) | `CastleSiegeRules.cs:59-65`; `CastleSiegeService.cs:174-203` | #103 | `CastleSiegeTests` | Testado [C] |
| Portões, estátuas, selo de 30 s com dois interruptores, troca de lado | `CastleSiegeRules.cs:62,155`; `CastleSiegeService.cs:95,468` | #103 | `CastleSiegeTests` | Testado nas regras [C] |
| Dono do castelo: taxa de 0 a 3%, cofre, saque de até 50 milhões, Lord Mix diário | `CastleSiegeRules.cs:48-56`; `Castle.cs:13-21`; `CastleSiegeService.cs:339-362` | #104 | 2 testes [D] | Implementado [C] |
| Blood Castle: a cada 2 h nas horas pares, 5 min de entrada, 20 min de jogo, 10 jogadores, 7 castelos | `BloodCastleRules.cs:24-30,42-46,103-110` | #100 | `BloodCastleTests` (5) | Testado [C] |
| Devil Square: horas ímpares, 20 min, 10 jogadores, recompensa por colocação | `DevilSquareRules.cs:19-36,65,111` | #101 | `DevilSquareTests` (4) | Testado [C] |
| Chaos Castle: horas pares e meia, 10 min, 70 jogadores, taxa de entrada; vencedor leva XP + 2× a taxa + 90% de chance de joia | `ChaosCastleRules.cs:19-41,94-98` | #102 | `ChaosCastleTests` (4) | Testado [C] |
| Agendador | Um `BackgroundService` por evento, com relógio de 1 s; horário fixo no código, **hora local do servidor**; `MU_EVENTS_DEBUG` adianta | `BloodCastleService.cs:373`, `ChaosCastleService.cs:349`, `DevilSquareService.cs:237`, `CastleSiegeService.cs:503`, `InvasionService.cs:85` | — | — | Sem configuração externa [C] |
| Instância isolada por grupo | — | #111 | — | Uma arena por faixa, compartilhada [D] |

## C. Mundo competitivo

| Peça | Onde | Estado |
|---|---|---|
| Chefes de mapa fixos | — | Não existe. `WORLD_CONTENT.md:51` diz "nenhum definido" [C] |
| Invasões: Dourada e Dragão Vermelho, a cada 4 h, 30 min, mapas 1 a 3 | `InvasionRules.cs:13-30`; `InvasionService.cs` (#115) | Implementado; `InvasionTests115` [C] |
| Chefe do Diabo (só dentro do Devil Square) | `DevilSquareRules.cs:74,97` | Implementado [C] |
| Pontos de monstro e renascimento (10 s por padrão, por ficha) | `MonsterStats.cs:22`; `MonsterCatalog.cs` | Implementado, 3 mapas [C] |
| Rankings | Só o da seleção do cerco (`CastleSiegeService.cs:174`) e o placar da partida do Chaos Castle e do Devil Square | Nenhum ranking persistente de jogadores ou guildas [C] |
| Temporadas, arenas, títulos, recompensa de PvP no mundo aberto | — | Não existem [C]. O "título de herói por matar PK" está pendente na #94 [D] |

## D. Itens e economia

| Peça | Onde | Decisão | Estado |
|---|---|---|---|
| Bênção leva de +0 a +6 (100%); Alma de +6 a +9 (50%, 75% com Sorte; falha volta a +0); máquina do Caos de +10 a +15 (60% caindo 5 por nível, 2 milhões de Zen por passo) | `JewelRules.cs:27-43,77`; `ChaosMixRules.cs:53-54` | #70, #71, #90 | `JewelTests`, `ChaosMixTests` [C] |
| Drop: joias e especiais em faixas próprias, depois 3% de item normal, 1% de Excelente, sorteio **uniforme** entre os itens (P-13) | `ItemCatalog.cs:342-406` | #25, #63 | uniforme conferido [C] |
| Ancient 0,5%; opções de Sorte, Vida e Habilidade | `AncientRules.cs:44`; `ItemOptions.cs:34-48` | #90, #93 | `AncientTests`, `ItemOptionsTests` [C] |
| Sockets | Comentário "Sem sockets ainda" em `Item.cs:3` | — | **Não existe**; está entre as decisões pendentes [C] |
| Asas, capa, escudo (dano, absorção, bloqueio) | `WingShieldRules.cs:41,81,98` | #92 | `WingShieldTests` [C] |
| Zen do monstro `nível×50 ±20%`, direto no personagem | `CombatFormulas.cs:73-78`; `CombatService.cs:236-239` | #24, #91 | Testado [C] |
| Lojas NPC, venda, baú com taxa, troca, loja pessoal | `ShopService.cs:59,86`; `VaultService.cs:102-166`; `TradeService.cs:213-230`; `PersonalStoreService.cs:150-151` | #68, #69, #95, #96, #110 | `ShopTests`, `VaultTests`, `TradeTests`, `StoreTests` [C] |
| **Torneiras de Zen** (por onde entra) | Monstro, venda ao NPC, Blood Castle, Devil Square, Chaos Castle, saque do cofre do castelo | — | [C] |
| **Sumidouros de Zen** (por onde sai) | Compra, conserto e mistura (`InventoryRules:209,233,374`), guilda (1 milhão), teleporte, taxa do Chaos Castle, taxa do baú, morte (o Zen **some**, não vai para ninguém) | — | [C] |
| Taxas | Imposto do castelo de 0 a 3% vai para o cofre (`CastleSiegeRules.cs:56`); não há taxa na troca nem na loja pessoal | #104 | [C] |

## E. Progressão

| Peça | Onde | Estado |
|---|---|---|
| XP total `10(L+8)(L−1)²`, mais um termo a partir do nível 256; nível máximo 400 | `CombatFormulas.cs:14-24`; `LevelProgression.cs:10-30` | `LevelProgressionTests` (#112) [C] |
| XP do monstro, como no original, com sorteio de 80% a 120% | `CombatFormulas.cs:55-70` | `MonsterTableTests112` [C] |
| Pontos por nível pela tabela da classe; Status de Herói da missão; frutas | `LevelProgression.cs:27-30`; `FruitRules.cs` | Testado [C] |
| Missões de 2ª classe (DK, DW, Elfa) e Combo | `QuestRules.cs` (#87) | `QuestTests` [C]; as outras classes não têm missão [D] |
| Party de até 5, bônus de 5% por membro a mais, +10% com classes diferentes | `PartyRegistry.cs:10-14,127-132` | `PartyTests` (7) [C] |

## F. Engenharia

| Tema | O que existe | Onde |
|---|---|---|
| Rede | TCP cifrado. **Pedido e resposta**, sem envio contínuo do servidor: o cliente consulta monstros e jogadores a cada 0,2 s, envia a posição a cada 0,25 s e pede a ficha a cada 2 s | `GameTcpListener.cs:79-82,145`; `Client/Scripts/Game.cs:55,62,100` [C] |
| Laço do mundo | `MonsterWorldTicker` a cada 100 ms; o resto em relógios de 1 s a 1 min | `MonsterService.cs:109`; `Program.cs:67` [C] |
| Jogadores testados juntos | No máximo 3 clientes ao vivo (#103). "Nunca testado com muitos jogadores" | `PROJECT_STATUS.md:159` [D] |
| Autoridade sobre o movimento | Só distância ≤ 50 por pedido. **Não confere tempo, parede, portão do castelo, congelamento nem lentidão**. Grava no banco a cada passo | `WorldService.cs:15,65-79`; `MapObstacles` só em `MonsterWorld.cs:541` [C] |
| Alcance e recargas | Conferidos no servidor com a posição em memória | `WorldPvpService.cs:46,68`; `SkillService.cs:162` [C] |
| Recarga por habilidade | Confere e depois grava, sem ser atômico (dois pedidos simultâneos podem passar) | `SkillCooldownRegistry.cs:19-24` [C] |
| Contra trapaça | Servidor autoritativo e consultas filtradas pela sessão. Falta: limite de taxa (P-10), sessão única (P-01), validação por tempo (P-11) | `PROJECT_STATUS.md:235-245` [D] |
| Persistência | 10 tabelas, 25 migrações, **nenhuma transação e nenhum controle de concorrência** (P-02, P-03) | `MuDbContext.cs:11-79` [C] |
| Telemetria | Só `ILogger` (cerca de 24 chamadas, ex.: abate em PvP em `WorldPvpService.cs:170`). Não há métrica, contador nem evento estruturado | [C] |
| Testes | 367 métodos de teste (o painel diz 457 casos). PvP: Pk 6, PvpParity 4, GuildWar 3, Chaos Castle 4, Cerco 8, Vitals105 4, CombatAndWalls109 6. **Nenhum chega a `WorldPvpService`, `SkillService` ou `CombatService`** (P-09) | [C] |
| Carga ou simulação de combate | Não existe | `Tools/` [C] |

## G. Lacunas: o que as diretrizes do Diretor citam e o projeto não tem, nem em documento

- Guerras territoriais e fortalezas além do único castelo; caravanas; caçadores de recompensa.
- Rankings persistentes (jogador, classe, guilda, PvP), temporadas e reinício de temporada.
- Campeões de classe, títulos, arenas, duelo combinado, fila ranqueada ou pareamento.
- Recompensa de PvP no mundo aberto (o título de herói está só como pendência da #94).
- Telemetria e métricas de balanceamento (taxa de vitória por classe, tempo até matar, economia).
- Ferramenta de teste de carga e simulador de combate.
- Portal ou site com placar, e monetização.
- Chefes de mapa no mundo aberto; instância isolada por grupo nos eventos.
- Proteção de iniciante contra PvP; mestre da aliança.
- Pontuação histórica de guilda funcionando (o campo existe, sem uso).

## H. Divergências entre documento e código

| # | Documento diz | Código faz | Evidência |
|---|---|---|---|
| 1 | SD vem de asa + escudo e só vale no Chaos Castle e no cerco (`GDD.md:82`, `COMBAT_AND_ITEMS.md:64`) | SD pelos atributos, em todo PvP (#105) | `VitalsRules.cs:21`; `WorldPvpService.cs:123` |
| 2 | Teto de 40% só no Chaos Castle e no cerco (`COMBAT_AND_ITEMS.md:68`) | Vale em todo PvP, inclusive mundo aberto | `WorldPvpService.cs:125` |
| 3 | Excelente com 10% fixo (`GDD.md:77`) | Só pela opção da arma (#91) | `CombatFormulas.cs:160-169` |
| 4 | Curva de XP `500L²+1000L`; HP e MP genéricos (`GDD.md:61-64`) | Curva do original (#112); fórmulas por classe (#83) | `CombatFormulas.cs:14-24` |
| 5 | Blood Castle de 10 min, sob demanda; Devil Square sob demanda; Chaos Castle a cada 3 h (`RESET_AND_EVENTS.md:10-16`) | Blood Castle 20 min a cada 2 h; Devil Square nas horas ímpares; Chaos Castle nas horas pares e meia (#100 a #102) | `BloodCastleRules.cs:28-30`; `ChaosCastleRules.cs:94` |
| 6 | Cerco: inscrição em janela de 48 h, até 4 alianças (`RESET_AND_EVENTS.md:21`; `GDD.md:120`) | Inscrição dom–seg, 3 guildas escolhidas por pontos (#103) | `CastleSiegeRules.cs:61,77-91` |
| 7 | Pontuação de guilda +100/+50/+10 aprovada (#19) | Nunca é escrita | `Guild.cs:28` |
| 8 | Guilda de até 100 membros (`GUILDS.md:14`, #18) | Teto de 80 pela fórmula do original (#82) | `DarkLordRules.cs:160`; `GuildService.cs:17,118` |
| 9 | Redução de dano no PvP para habilidades Avançadas e de Assinatura (catálogo das #36 a #39) | O campo `PvpDamageReduction` **não é lido em lugar nenhum** | `SkillCatalog.cs:9,48,51` |
| 10 | #106: "PvP com tudo o que vale contra monstro" | No PvP faltam: a redução de recarga (`AttackCooldownReductionPercent`) no ataque normal; o buff de dano crítico do Dark Lord; o buff de dano % nas habilidades contra jogador | `WorldPvpService.cs:66` contra `CombatService.cs:115,207`; `SkillService.cs:285,505` |
| 11 | #106: congelamento e lentidão "travam o movimento" | Só o cliente trava. O servidor não olha controle nem tempo no movimento | `WorldService.cs:42-83` |
| 12 | Cerco: o portão barra a passagem (#103) | O servidor não confere parede nem portão para jogador, só para monstro | `MonsterWorld.cs:541`; `WorldService.cs:65-74` |
| 13 | `GDD.md:93-94` lista sockets | Sockets não existem | `Item.cs:3` |
| 14 | `WORLD_CONTENT.md:42-43` | Bate com o código, mas o drop uniforme dilui a chance a cada item novo (P-13) | `ItemCatalog.cs:402-405` |

Regra duplicada no cliente (modo offline, P-12): `Client/Scripts/Game.cs:1021` (Zen do monstro), `Game.Skills.cs:178` (recarga de habilidade), `Game.Summons.cs:98` (dano de monstro) [C].

**As divergências 7, 9 e 10 tocam decisões aprovadas** e as 11 e 12 são furos de autoridade do servidor. Nada disso é corrigido por esta missão (ela não altera código): entram como pendências para o Diretor.

## I. Agentes e skills antes da biblioteca

| Item | O que cobre | Para trabalho competitivo |
|---|---|---|
| `backend-multiplayer-engineer` | Servidor, rede, banco, guildas, PvP | Único que cita PvP, só no nome. Não conhece `WorldPvpService`, SD, o teto nem PK |
| `mu-game-designer` | Mecânicas do original, com números | Cobre "como no original". Não cobre balanceamento competitivo, meta nem telemetria |
| `qa-security-engineer` | Revisão, testes, segurança | Sem roteiro de trapaça de PvP (movimento, recarga, portão) |
| `software-architect` | Onde o código mora | Sem padrão de escala nem de envio contínuo para muitos jogadores |
| `documentation-research-specialist` | Documentos e pesquisa técnica | Sem conhecimento de PvP |
| `project-critic` | Conferência final de entregas | Focado em arte e tela; sem critério de PvP |
| `character-3d-specialist`, `vfx-specialist`, `github-scout` | Arte, efeitos, repositórios | Fora do PvP |
| Skills `mu`, `mu-retomar`, `mu-encerrar`, `atualizar-documentacao`, `decisao-estrategica` | Processo e governança | Neutras |
| `planejar-funcionalidade`, `implementar-funcionalidade`, `testes-automatizados`, `revisar-codigo` | Ciclo de código | Nenhum critério de PvP |
| `revisar-seguranca` | Trapaça e duplicação | O mais próximo; não cita movimento por tempo, recarga global nem portão |
| `pesquisar-mecanica-mu`, `personagem-3d`, `auditar-arquitetura` | Original, arte, arquitetura | Sem PvP |

**Sobreposição:** o designer e a skill `pesquisar-mecanica-mu` fazem a mesma pesquisa; o QA e a skill `revisar-seguranca` também (é o desenho: agente + procedimento dele). **Buraco:** ninguém é dono de balanceamento, PvP de ponta a ponta, eventos competitivos, economia, telemetria nem teste de carga.

## Não verificado

Linhas das decisões #34, #37, #39 e #40; recusa da loja ao PK no `ShopService`; exigência do NPC para criar guilda; conteúdo de `ClassFormulas`; os testes marcados [S]; tamanho máximo do pacote e P-01 no `GameTcpListener`; lado do cliente do Chaos Castle e do cerco.
