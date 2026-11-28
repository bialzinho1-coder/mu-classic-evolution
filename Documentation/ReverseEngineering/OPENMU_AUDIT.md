# Auditoria do OpenMU (MUnique/OpenMU) — Referência de Arquitetura

> Repositório auditado: `C:\MUClassicEvolution\Research\OpenMU`
> Finalidade: entender arquitetura/sistemas de um emulador de referência de MU Online para
> informar decisões de design do "MU Classic Evolution" (projeto independente, sem reuso de código).
> Este documento é fruto de leitura do código-fonte e da documentação do próprio repositório.
> Onde não foi possível confirmar algo lendo o código, isso está marcado explicitamente.

---

## Licença e Restrições

- **Licença do código**: MIT. Confirmado lendo `LICENSE` na raiz do repositório:
  `Copyright 2017 MUnique`, texto padrão da licença MIT (permite uso, cópia, modificação,
  distribuição, sublicenciamento e venda, sem garantias, mantendo o aviso de copyright).
  O `README.md` também reafirma isso na seção "Licensing" e no badge do topo.
- Cada arquivo de código-fonte traz um cabeçalho padronizado, ex.:
  `// <copyright file="X.cs" company="MUnique"> // Licensed under the MIT License. ... </copyright>`
  (verificado em `src/Startup/Program.cs`, `src/Network/Connection.cs`,
  `src/GameLogic/PlayerActions/Skills/AttackActionValidator.cs`, entre outros).
- O `README.md` pede explicitamente que servidores baseados no projeto **não usem o nome
  "OpenMU"** nem deem a entender afiliação oficial — isso é uma solicitação de boa prática,
  não uma restrição legal adicional da licença MIT.
- **Assets de jogo (imagens/sons/modelos 3D do cliente MU Online)**: **não estão incluídos
  neste repositório**. O projeto é apenas o lado servidor (+ferramentas web/admin), e a
  documentação (`docs-website/docs/getting-started/game-client.md`) trata o cliente de jogo
  original como algo que o usuário já possui e conecta externamente — o repositório não
  redistribui o instalador nem os arquivos gráficos/sonoros da Webzen/MU Online.
- **Dados de terreno (`.att`)**: o diretório `src/Persistence/Initialization/Resources/`
  contém 76 arquivos `.att` (ex.: `Terrain1.att`, `075_Terrain1.att`) usados para inicializar
  os dados de **atributo de terreno** (andável/bloqueado/zona seguro/zona de guerra) dos mapas.
  Pela classe `TerrainFileConverter` (`src/Web/Shared/Components/TerrainEditor/TerrainFileConverter.cs`,
  linhas 1–22), esses arquivos são explicitamente descritos como "o `*.att` file do servidor
  original" — ou seja, é um formato de dado de **colisão/walkability** (1 byte por tile em
  grade 256×256), não arte visual (textura, modelo 3D, sprite) nem áudio. **Não confirmado**:
  a origem exata desses bytes (se foram recriados/mapeados manualmente pelos contribuidores do
  OpenMU observando o jogo, ou se derivam de arquivos extraídos do cliente original da Webzen).
  O repositório não documenta a procedência desses arquivos binários, e eles não têm cabeçalho
  de licença — recomendo tratá-los com cautela e não presumir que estão sob MIT só porque estão
  dentro de um repo MIT (a licença MIT no `LICENSE` cobre "o Software", e dados de jogo de
  terceiros não teriam necessariamente a mesma cobertura caso tenham essa origem).
- Demais arquivos binários do repositório são apenas **ícones da UI** (`src/ClientLauncher/Resources/*.png`)
  e **screenshots da documentação** (`docs-website/static/img/**`, `docs/architecture overview.png`),
  claramente produzidos para o próprio projeto — sem indício de serem assets do jogo original.
- **Conclusão prática para o MU Classic Evolution**: é seguro ler/estudar o código C# sob MIT.
  Não é seguro presumir que os arquivos `.att` de terreno (ou qualquer dado de mapa herdado de
  um cliente MU Online) possam ser redistribuídos livremente — isso não foi confirmado e deve
  ser verificado separadamente (ou evitado, recriando dados de colisão do zero) antes de usar
  qualquer coisa além do código-fonte do emulador.

---

## A. Arquitetura

### Estrutura de pastas / projetos (.csproj)

A solução está em `src/MUnique.OpenMU.sln`; documentado também em
`docs-website/docs/development/solution-structure.md`. Mais de 40 projetos `.csproj`
encontrados em `src/` (listagem completa obtida via `find src -name "*.csproj"`). Cada
subprojeto normalmente tem seu próprio `Readme.md`.

Agrupamento (conforme a própria documentação do projeto):

**Servidores e lógica de jogo**
| Projeto | Responsabilidade |
|---|---|
| `Startup` (`MUnique.OpenMU.Startup.csproj`) | Programa console que monta tudo via DI e inicia o servidor "all-in-one" (ponto de entrada em `src/Startup/Program.cs`) |
| `GameServer` | Packet handlers (`MessageHandler/*`) e views remotas (`RemoteView/*`) |
| `GameLogic` | O jogo em si: jogadores, itens, skills, mapas, ataques, quests, mini-games, `PlayerActions/*` |
| `ConnectServer` | Lista de servidores e redirecionamento do cliente para um game server |
| `LoginServer` | Controla qual conta está logada em qual servidor (`src/LoginServer/LoginServer.cs`) |
| `ChatServer` | Salas de chat do "messenger" interno |
| `FriendServer` | Lista de amigos e mensageria |
| `GuildServer` | Guildas |
| `Interfaces` | Interfaces entre subsistemas (permite rodar em 1 processo ou distribuído) |
| `Dapr` | Camada de integração para deployment distribuído (ver seção de rede) |

**Fundações**
| Projeto | Responsabilidade |
|---|---|
| `Network` + `Network/Packets` | Protocolo de rede MU Online, conexões, criptografia, structs de pacotes |
| `AttributeSystem` | Sistema de atributos/power-ups para dano e stats (`src/AttributeSystem/*`) |
| `Pathfinding` | Pathfinding de monstros/NPCs |
| `PlugIns` + `PlugIns.Generators` | Infraestrutura de plugins (ver abaixo) |
| `Annotations` / `SourceGenerators` | Atributos e geradores de código usados em toda a solução |

**Dados**
| Projeto | Responsabilidade |
|---|---|
| `DataModel` | Entidades e classes de configuração (o que o admin panel edita) |
| `Persistence` | Abstrações de persistência (contexts, repositories) |
| `Persistence/EntityFramework` | Implementação concreta com EF Core + PostgreSQL |
| `Persistence.Generators` | Source generators (ex.: JSON converters) |
| `Persistence/Initialization` | Dados default por versão do jogo (0.75, Season 6, etc.) |

**Web**
| Projeto | Responsabilidade |
|---|---|
| `Web/AdminPanel` (+ `.Operations`, `.Mcp`) | Painel administrativo Blazor |
| `Web/Map` | Mapa "ao vivo" (live map) |
| `Web/ItemEditor` | Editor gráfico de itens/storage |
| `Web/Shared` | Componentes compartilhados (forms, map editor, temas) |

**Ferramentas**
`ClientLauncher`, `Network/Analyzer` (+ `.WinForms`, captura de tráfego como proxy),
`ClientErrorLogDecryptor`, `SimpleModulusKeyGenerator`, `ChatServer/ExDbConnector`.

**Testes**: `tests/` — um projeto por área (ex.: `MUnique.OpenMU.GameLogic.Benchmarks`,
`MUnique.OpenMU.Network.Tests`, `MUnique.OpenMU.Persistence.Initialization.Tests`).

### Inicialização do servidor

Ponto de entrada: `src/Startup/Program.cs`, classe `Program`, método estático `Main`
(linha ~101) chama `InitializeAsync` → `CreateHostAsync` (linha ~354).

- Usa `WebApplication.CreateBuilder(args)` (ASP.NET Core minimal hosting) — ou seja, o
  "Startup" roda como um host web (expõe o admin panel/API) e, dentro do mesmo processo,
  registra via `IServiceCollection` (`builder.Services.AddSingleton<...>()...`) todos os
  servidores: `ChatServer`, `ConnectServerContainer`, `GameServerContainer`, `LoginServer`,
  `GuildServer`, `FriendServer`, `PlugInManager`, etc. — **injeção de dependência nativa do
  .NET** (`Microsoft.Extensions.DependencyInjection`), registrados majoritariamente como
  Singleton.
- `ChatServerContainer`, `GameServerContainer`, `ConnectServerContainer` são registrados como
  `IHostedService` (`.AddHostedService<...>()`), ou seja, o ciclo de vida é gerenciado pelo
  host genérico do .NET.
- A persistência é escolhida dinamicamente: `DeterminePersistenceContextProviderAsync`
  (linha ~734) decide entre `InMemoryPersistenceContextProvider` (flag `-demo`) e
  `PersistenceContextProvider` (EF Core real), incluindo lógica de (re)criação de schema e
  aplicação de updates de configuração pendentes (`PrepareRepositoryProviderAsync`,
  `ApplyMandatoryConfigurationUpdatesAsync`).
- Parâmetro `-version:` escolhe o conjunto de dados inicial (`"season6"` é o default —
  método `GetVersionParameter`, linha ~723), carregado por um `IDataInitializationPlugIn`
  descoberto via `PlugInManager` (sistema de plugins, ver abaixo).
- Suporta comandos simples via console (`help`, `exit`, `gc`, `pid` — `DisplayCommands`,
  linha ~227) e desliga os servidores na ordem inversa de registro ao sair.

### Dependências externas relevantes (via `using` em `Program.cs` e citações nos Readmes)

- **ASP.NET Core** (`Microsoft.AspNetCore.Builder`, hosting, controllers) — admin panel/API/Blazor.
- **Entity Framework Core** (`Microsoft.EntityFrameworkCore`) + **Npgsql** (PostgreSQL) —
  citado em `docs-website/docs/development/architecture.md` ("uses Entity Framework Core and
  PostgreSQL as database").
- **Serilog** (`Serilog`, `Serilog.Extensions.Logging`) — logging estruturado, com suporte a
  OpenTelemetry (`AddOpenTelemetry`, `MetricsRegistry`) quando um endpoint OTLP é configurado.
- **System.IO.Pipelines** + **Pipelines.Sockets.Unofficial** (`src/Network/Connection.cs`,
  linha 19) — I/O de rede de alta performance.
- **Nito.AsyncEx** (`Nito.AsyncEx`, `Nito.AsyncEx.Synchronous`) — primitivas assíncronas
  (`AsyncLock`, `WaitAndUnwrapException`), usadas por ex. em `LoginServer.cs` e `Program.cs`.
- **Dapr** (`MUnique.OpenMU.Dapr.*`) — para o deployment distribuído (ver seção B).
- Pacotes NuGet publicados pelo próprio projeto, citados no `README.md`:
  `MUnique.OpenMU.Network` e `MUnique.OpenMU.Network.Packets`.
- Roslyn (compilação em runtime de plugins com código-fonte) — mencionado em
  `src/PlugIns/Readme.md` ("compiled at runtime with Roslyn").

### Comunicação entre módulos

- **Interfaces compartilhadas** em `MUnique.OpenMU.Interfaces` permitem que os subsistemas
  rodem no mesmo processo ou em processos separados (documentado em
  `docs-website/docs/development/architecture.md`, seção "Communication between game client
  and server" e diagrama `architecture-overview.png`).
- Cliente → Servidor: pacotes chegam, são roteados para handlers em
  `MUnique.OpenMU.GameServer.MessageHandler` (cada um implementa `IPacketHandlerPlugIn`), que
  parseiam o pacote e chamam ações de jogador em `MUnique.OpenMU.GameLogic.PlayerActions`
  — a lógica de jogo **não conhece** a estrutura do pacote.
- Servidor → Cliente: feito por "views" (`MUnique.OpenMU.GameServer.RemoteView`), que usam a
  classe `Connection` para enviar dados no protocolo correto; a lógica de jogo só conhece a
  interface `IViewPlugIn` (`src/GameLogic/Views/IViewPlugIn.cs`), não o protocolo.
- Esse desenho permite, em tese, plugar um cliente não-MU (outra "view") sem tocar a lógica
  de jogo — é um desacoplamento explícito via plugins (ver `PlugIns`).
- **Eventos de jogo** (ex.: início de mini-game, drop raro) são publicados como registros
  `GameEvent` (`src/Interfaces/GameEvent.cs`) via `IEventPublisher.GameEventAsync`. No
  deployment "tudo em um processo" vão direto para `IGameEventListener`s registrados em DI;
  no deployment distribuído, são publicados em um tópico Dapr pub/sub (`GameEventAsync`).
- Sistema de **plugins** (`src/PlugIns/Readme.md`) é o mecanismo central de extensão/
  comunicação configurável: plugin points com `[Guid]` e `[PlugInPoint]`, implementações com
  `[Guid]` e `[PlugIn]`, descobertas por um `PlugInManager` (com geração de registro via
  source generator `PlugIns.Generators`, ou busca por atributo em assemblies externas). Há
  3 tipos: plugins regulares, plugins com "custom container" (ex.: `IViewPlugIn` escolhe a
  implementação certa por versão de cliente) e "strategy plugins" (chave → implementação,
  ex.: comandos de chat).

---

## B. Rede e protocolos

### TCP vs UDP

**Apenas TCP.** Confirmado por:
- `src/Network/Listener.cs` usa sockets TCP (`TcpListener`/`Socket`) — busca por `Udp*` em
  todo `src/Network` **não encontrou nenhuma ocorrência**.
- `src/Network/Connection.cs` (linha 19, `using Pipelines.Sockets.Unofficial;`) e
  `SocketConnection` confirmam conexão via socket TCP com `System.IO.Pipelines`.
- `src/GameServer/DefaultTcpGameServerListener.cs` — o próprio nome da classe confirma TCP.
- Documentação (`src/Network/Readme.md`) descreve o protocolo MU Online inteiramente em
  termos de pacotes sequenciais com cabeçalho/tamanho/contador — modelo stream TCP, não
  datagrama UDP.

### Estrutura de pacotes

Documentado em `src/Network/Readme.md` (seção "Packet structure") e implementado na
pasta `src/Network/Packets` (+ `docs/Packets/*.md`, documentação gerada a partir do XML dos
structs). Resumo confirmado no Readme:

- 1º byte = tipo do pacote:
  - `0xC1`: sem (ou fraca) criptografia, tamanho máx. 255 bytes (1 byte de tamanho)
  - `0xC2`: sem (ou fraca) criptografia, tamanho máx. 65535 bytes (2 bytes de tamanho)
  - `0xC3`: criptografado, tamanho máx. 255 bytes
  - `0xC4`: criptografado, tamanho máx. 65535 bytes
- Byte(s) seguinte(s) = tamanho do pacote (1 ou 2 bytes conforme acima).
- Payload: se `0xC3`/`0xC4`, o 1º byte do payload criptografado é um contador (0x00–0xFF)
  para evitar replay attacks (esse contador não aparece no evento `PacketReceived`).
- Dois "sabores" de structs em `MUnique.OpenMU.Network.Packets`: `*Ref` (ref structs sobre
  `Span<byte>`, zero alocação, usados para montar pacotes) e structs normais (sobre
  `Memory<byte>`, usáveis em código assíncrono).
- Pipeline de encriptação/decriptação via `System.IO.Pipelines` — classes encadeáveis
  (`PipelinedXor32Encryptor` → `PipelinedSimpleModulusEncryptor` → etc.), conforme exemplo de
  teste citado no próprio Readme.
- Documentação individual gerada por pacote existe em `docs/Packets/` (dezenas de arquivos,
  ex.: `C1-00-Authenticate_by-client.md`, `C1-11-HitRequest_by-client.md`,
  `C1-22-PickupItemRequest075_by-client.md`), nomeados pelo padrão
  `<tipo>-<código>[-<subcódigo>]-<Nome>_by-<origem>.md`.

### Criptografia / ofuscação

Implementada em `src/Network/SimpleModulus/*` e `src/Network/Xor/*`, com histórico detalhado
no próprio `src/Network/Readme.md` (seção "Encryption" / "History"):

- **SimpleModulus**: `PipelinedSimpleModulusEncryptor.cs`, `PipelinedSimpleModulusDecryptor.cs`,
  `PipelinedSimpleModulusBase.cs`, `SimpleModulusKeyGenerator.cs`, `SimpleModulusKeys.cs`,
  `SimpleModulusKeySerializer.cs`. Introduzido (segundo changelog coreano citado) na versão
  0.74.01 do jogo original, inicialmente com 16 chaves em blocos de 32 bytes; depois reduzido
  a blocos de 8 bytes (4 chaves) entre 0.75 e 0.97.
- **Xor32**: `PipelinedXor32Encryptor.cs`, `PipelinedXor32Decryptor.cs` — chave XOR de 32
  bytes, adicionada no mesmo período (entre 0.75 e 0.97), junto com o contador anti-replay.
- **PacketTwister**: pasta `src/Network/PacketTwister/` com dezenas de classes
  (`PacketTwister5.cs` até `PacketTwister81.cs`, mais variantes nomeadas por pacote, ex.
  `PacketTwisterOfTradeRequest.cs`) — algoritmo introduzido a partir de "ex700 (Season 7)".
  O próprio Readme avisa: **"it's unknown if it's complete and how long it was in use in
  this form"** — ou seja, os próprios autores marcam essa parte como incerta.
- O Readme é explícito: essas chaves/algoritmos são conhecidos publicamente há mais de 10
  anos pela comunidade de servidores privados/cheaters e **não são seguros** — recomenda
  trocar algoritmos e chaves para uso próprio. As interfaces `IPipelinedDecryptor` /
  `IPipelinedEncryptor` existem justamente para facilitar essa troca.
- Ferramenta `SimpleModulusKeyGenerator` (projeto próprio) gera novas chaves.

### Autenticação e sessões

- Autenticação de conta acontece via pacote de cliente documentado em
  `docs/Packets/C1-00-Authenticate_by-client.md` (nome do arquivo confirma o tipo de pacote;
  conteúdo detalhado do pacote **não lido em profundidade** nesta auditoria — ver
  "Informações Não Confirmadas").
- Controle de "quem está logado onde" é feito por `src/LoginServer/LoginServer.cs`, classe
  `LoginServer : ILoginServer`:
  - Mantém `Dictionary<string, byte> _connectedAccounts` (conta → id do game server) e
    `Dictionary<string, Reservation> _reservations` (reservas temporárias, 5 minutos,
    `TryReserveAccountAsync`, linha 34) protegidos por um `AsyncLock _syncRoot`.
  - `TryLoginAsync(accountName, serverId)` (linha 66) impede login duplicado: se a conta já
    está em `_connectedAccounts` ou tem reserva ativa, retorna `false`.
  - `LogOffAsync` (linha 80) só remove o registro se o `serverId` corresponder ao que fez o
    login — evita que um logoff atrasado de outro servidor apague uma sessão válida mais
    recente (comentário explícito no código, linha 84).
  - É um serviço **em memória**, não persistido — reinício do processo limpa todas as sessões.
- Sessões administrativas do painel web usam um repositório de usuários admin próprio
  (`AddAdminUserRepository`, `IAdminUserRepository`, visto em `Program.cs` linha ~371) e MCP
  (`AddAdminMcp` / `UseAdminMcpProtection` / `MapAdminMcp`) para integração via protocolo MCP —
  **não investigado em profundidade** (fora do escopo de gameplay).

### Comunicação entre serviços (Dapr)

Confirmada arquitetura de microsserviços opcional via Dapr, em `src/Dapr/`:
- `Dapr/Common` (`MUnique.OpenMU.Dapr.Common.csproj`) — infraestrutura comum (inclui
  `HealthChecks/`).
- `Dapr/ServerClients` (`MUnique.OpenMU.ServerClients.csproj`) — clientes para os servidores
  via Dapr (chamadas entre serviços).
- `Dapr/GameServer.Host`, `Dapr/CentralServer.Host`, `Dapr/AdminPanel.Host`,
  `Dapr/Discord.Host` — hosts separados por serviço para o deployment distribuído.
- Conforme a seção "Game events for external systems" de
  `docs-website/docs/development/architecture.md`: no deployment distribuído, os
  `GameEvent`s são publicados no componente pub/sub do Dapr sob o tópico `GameEventAsync`,
  serializados em JSON com o tipo no campo `$type`.
- **Não confirmado em profundidade**: os detalhes de todos os componentes Dapr (state store,
  service invocation specifics) não foram lidos arquivo a arquivo — apenas a existência e
  papel geral dos projetos acima foi confirmada pela estrutura de pastas e pelo texto da
  arquitetura.

---

## C. Sistemas de gameplay

Toda a lógica de jogo está em `MUnique.OpenMU.GameLogic` (`src/GameLogic/`). Estrutura de
subpastas confirmada (`find src/GameLogic -maxdepth 1 -type d`):
`AccountLinking, Administration, Attributes, Bots, CashShop, CastleSiege, Crywolf, Gens,
GuildWar, ItemFormulas, LoginTickets, LuckyCoins, MiniGames, MuHelper, NPC, Offline, Pet,
PlayerActions, PlayerShopCurrencies, PlugIns, Raklion, Resets, TestActors, Views, WaitingItems`.

| Sistema | Classe(s) principal(is) | Arquivo | Observações |
|---|---|---|---|
| Personagem / jogador | `Player` | `src/GameLogic/Player.cs` | Classe central do jogador conectado |
| Entidade de personagem (dados persistentes) | `Character` | `src/DataModel/Entities/Character.cs` | Entidade EF; aparência em `AppearanceData.cs` / `ItemAppearance.cs` |
| Classes/raças do jogo | — | `src/DataModel/Configuration/` (ex. `CharacterClass`, não confirmado nome exato sem leitura adicional) | Ver "Informações Não Confirmadas" — não abri a classe de definição de classe de personagem em detalhe |
| Atributos / stats / cálculo de dano | `AttributeSystem`, `BaseAttribute`, `StatAttribute`, `ComposableAttribute`, `AttributeRelationship` | `src/AttributeSystem/*.cs` | Sistema próprio de "power-ups" compostos — citado como base do dano/stats em `docs-website/docs/development/architecture.md` |
| Experiência / níveis / "Resets" | pasta `Resets` | `src/GameLogic/Resets/` | Sistema de "reset" de nível (comum em servidores MU) tem pasta própria |
| Habilidades / skills | `AreaSkillAttackAction`, `AreaSkillHitAction`, `AttackActionValidator`, dezenas de `*SkillPlugIn` (ex. `ChainLightningSkillPlugIn`, `DragonRoarSkillPlugIn`) | `src/GameLogic/PlayerActions/Skills/*.cs` | Skills especiais implementadas como plugins individuais |
| Combate | `HitAction` (lógica), `HitHandlerPlugIn*` (rede) | `src/GameLogic/PlayerActions/` (ação) e `src/GameServer/MessageHandler/HitHandlerPlugInBase.cs` (handler) | Servidor calcula o dano; ver seção E (Segurança) |
| Itens | `Item`, `ItemAppearance`, `ItemOptionLink` | `src/DataModel/Entities/Item.cs` etc. | Fórmulas de item em `src/GameLogic/ItemFormulas/` |
| Inventário / storages | `ItemStorage`, `MoveItemAction` | `src/DataModel/Entities/ItemStorage.cs`, `src/GameLogic/PlayerActions/Items/MoveItemAction.cs` | `MoveItemAction.MoveItemAsync` valida permissão de movimento (`IsMoveAllowed`) antes de mover entre storages/slots |
| Equipamentos | parte de `Item`/`ItemStorage` + `InventoryConstants` | `src/DataModel/` | Slots de equipamento referenciados via `InventoryConstants` (`using static ... InventoryConstants`) |
| Monstros | `Monster`, `AttackableNpcBase`, `BasicMonsterIntelligence` | `src/GameLogic/NPC/Monster.cs`, `AttackableNpcBase.cs`, `BasicMonsterIntelligence.cs` | IA básica de monstro é uma classe de "intelligence" plugável (`NpcIntelligenceFactory.cs`) |
| NPCs (não-combatentes) | `NonPlayerCharacter`, `MerchantNpc`, `GateNpc`, `GuardIntelligence` | `src/GameLogic/NPC/*.cs` | NPCs de guarda, mercador, portão/teleporte são classes distintas |
| Armadilhas / eventos de mapa especiais | `Trap`, `TrapIntelligenceBase`, variações `Attack*TrapIntelligence` | `src/GameLogic/NPC/*.cs` | — |
| Mapas / movimentação / área de interesse | `GameMap`, `GameMapTerrain`, `IAreaOfInterestManager` → `BucketAreaOfInterestManager` | `src/GameLogic/GameMap.cs` (classe `GameMap`, linha 21; usa `_areaOfInterestManager`, linha 25/58); `GameMap.MoveAsync` (linha 264) delega a `_areaOfInterestManager.MoveObjectAsync` | Padrão clássico de "area of interest" para notificar apenas observadores próximos |
| Pathfinding (monstros/NPCs) | projeto `Pathfinding` | `src/Pathfinding/*` | Projeto dedicado, com `Readme.md` próprio |
| Drops | `IDropGenerator`, `DefaultDropGenerator`, `NullDropGenerator`, `ChaosCastleDropGenerator`, `DroppedItem`, `DroppedMoney`, `DropItemAction` | `src/GameLogic/DefaultDropGenerator.cs`, `DroppedItem.cs`, `DroppedMoney.cs`, `src/GameLogic/PlayerActions/Items/DropItemAction.cs`, `src/GameLogic/MiniGames/ChaosCastleDropGenerator.cs` | Geração de drop é estratégia plugável (interface `IDropGenerator`) |
| Comércio entre jogadores | pasta `PlayerActions/Trade` | `src/GameLogic/PlayerActions/Trade/*.cs` | — |
| Loja pessoal (player shop) | pasta `PlayerActions/PlayerStore` + `PlayerShopCurrencies` | `src/GameLogic/PlayerActions/PlayerStore/`, `src/GameLogic/PlayerShopCurrencies/` | Suporta moedas alternativas de preço (não só Zen) — ver `docs-website/docs/server-features/player-shop-currencies.md` |
| Party (grupo) | pasta `PlayerActions/Party` | `src/GameLogic/PlayerActions/Party/*.cs` | — |
| Guildas | pasta `PlayerActions/Guild` + `GuildServer` | `src/GameLogic/PlayerActions/Guild/*.cs`, `src/GuildServer/`, entidades `Guild.cs`, `GuildMember.cs` | Servidor de guilda dedicado (`MUnique.OpenMU.GuildServer`) |
| Guerra de guildas | pasta `GuildWar` | `src/GameLogic/GuildWar/*.cs` | — |
| Gens (facções, PK) | pasta `Gens` + `PlayerActions/Gens` | `src/GameLogic/Gens/*.cs`, entidades `GensMember.cs`, `GensAbuse.cs`, `GensType.cs` | Documentado em `docs-website/docs/server-features/gens.md` |
| Eventos de mapa / mini-games | pasta `MiniGames` | `src/GameLogic/MiniGames/*.cs` | Inclui pelo menos Chaos Castle (`ChaosCastleDropGenerator`) e Imperial Guardian (`ImperialGuardianFragmentDrop.cs`) |
| Castle Siege | pasta `CastleSiege` + entidades `CastleSiegeData`, `CastleSiegeGuild*` | `src/GameLogic/CastleSiege/*.cs`, `src/DataModel/Entities/CastleSiege*.cs` | — |
| Crywolf (evento) | pasta `Crywolf` + `CrywolfData` | `src/GameLogic/Crywolf/*.cs`, `src/DataModel/Entities/CrywolfData.cs` | Também citado em `docs/GameMap.md` (grep encontrou referência em `CrywolfInitializer.cs`) |
| Duelo (PvP 1x1) | pasta `PlayerActions/Duel` | `src/GameLogic/PlayerActions/Duel/*.cs` | — |
| Pets | pasta `Pet` | `src/GameLogic/Pet/*.cs` | — |
| "MU Helper" (bot de auto-ataque) | pasta `MuHelper` + `PlayerActions/MuHelper` | `src/GameLogic/MuHelper/*.cs` | Documentado também em `docs-website/docs/server-features/bots.md` |
| Bots server-side (AI) | pasta `Bots` | `src/GameLogic/Bots/*.cs` | Feature de "bots" do lado do servidor, documentada em `docs-website/docs/server-features/bots.md` |
| Cash shop | pasta `CashShop` + entidades `CashShopStorageItem`, `CashShopCoinGrant` | `src/GameLogic/CashShop/*.cs` | Documentado em `docs-website/docs/server-features/cash-shop.md` |
| Lucky coins | pasta `LuckyCoins` | `src/GameLogic/LuckyCoins/*.cs` | Documentado em `docs-website/docs/server-features/lucky-coins.md` |
| Craft / fusão de itens | `ItemCraftAction` (usado por `MoveItemAction`), pasta `PlayerActions/Craftings` | `src/GameLogic/PlayerActions/Craftings/*.cs` | — |
| Quests | pasta `PlayerActions/Quests` + entidades `CharacterQuestState`, `QuestMonsterKillRequirementState` | `src/GameLogic/PlayerActions/Quests/*.cs`, `src/DataModel/Entities/*` | — |
| Mensageria / chat / amigos | pastas `PlayerActions/Chat`, `PlayerActions/Messenger`, `ChatServer`, `FriendServer` | respectivos diretórios | Servidores dedicados para chat e lista de amigos |
| Mestre de habilidades (Master Skill System) | — | `docs/MasterSystem.md` | Documentação própria citada pela arquitetura; conteúdo detalhado **não lido** nesta passada |
| Vault (cofre/baú de conta) | pasta `PlayerActions/Vault` | `src/GameLogic/PlayerActions/Vault/*.cs` | — |
| Login com conta vinculada (Discord etc.) | pasta `AccountLinking`, `Discord`, entidade `AccountExternalLink` | `src/GameLogic/AccountLinking/`, `src/GameLogic/Discord/`, `src/DataModel/Entities/AccountExternalLink.cs` | — |

**Sistemas não localizados / não confirmados nesta auditoria**: não abri em detalhe as
classes de definição de "classe de personagem" (ex. Dark Knight, Dark Wizard etc. — devem
estar em `src/DataModel/Configuration/` como dados de configuração, não como classes C#
hardcoded, dado que o projeto é fortemente orientado a dados/configuração, mas **não
confirmei o nome exato da classe/entidade**). Da mesma forma, não detalhei a lógica completa
de evolução de personagem (ex. 2nd/3rd/4th/5th class change) nem o "Master System" além de
localizar o arquivo `docs/MasterSystem.md`.

---

## D. Persistência

- **ORM**: Entity Framework Core. **Banco**: PostgreSQL — confirmado explicitamente em
  `docs-website/docs/development/architecture.md` ("uses Entity Framework Core and
  PostgreSQL as database").
- **Abstração central**: `IPersistenceContextProvider` (`src/Persistence/Readme.md`,
  `src/Persistence/IPersistenceContextProvider.cs`). Duas implementações confirmadas:
  1. `MUnique.OpenMU.Persistence.EntityFramework` — implementação real com EF Core.
  2. `MUnique.OpenMU.Persistence.InMemory` — para testes/demo; mudanças ficam "persistentes"
     apenas em memória, compartilhadas entre contexts do mesmo provider, enquanto o processo
     roda.
- **Padrão de contexto**: a aplicação não faz muitas chamadas pequenas a repositórios; em vez
  disso, carrega a `GameConfiguration` inteira (ou uma `Account` inteira) de uma vez, inclusive
  via uma única query dinâmica gerada que retorna os dados como JSON — descrito em
  `docs-website/docs/development/architecture.md` ("Current implementation and supported
  database": consulta da configuração complexa completa roda em ~1,5s).
- **Contexts principais encontrados** em `src/Persistence/EntityFramework/`:
  `AccountContext`, `ConfigurationContext`, `GameConfigurationContext`, `FriendContext`,
  `FriendServerContext`, `GuildContext`, `GuildServerContext`, além da classe base
  `EntityDataContext` (que estende `ExtendedTypeContext`, em
  `src/Persistence/EntityFramework/EntityDataContext.cs`).
- **Entidades (DbSets) confirmadas** diretamente no `EntityDataContext.cs` (há mais entidades
  mapeadas por convenção/outros contexts, mas estas foram localizadas explicitamente como
  `DbSet<T>` no arquivo): `CastleSiegeData`, `CrywolfData`, `CastleSiegeGuildRegistration`,
  `CastleSiegeGuild`, `CastleSiegePendingReward`, `CashShopStorageItem`, `CashShopCoinGrant`,
  `AccountExternalLink`, `LoginTicket`, `GuildChatBinding`, `GensMember`, `GensAbuse`.
- **Entidades de domínio** (`src/DataModel/Entities/*.cs`) confirmadas por listagem de
  arquivos: `Account`, `AccountAttributeGrant`, `AccountExternalLink`, `AppearanceData`,
  `CashShopCoinGrant`, `CashShopStorageItem`, `CastleSiegeData`, `CastleSiegeGuild`,
  `CastleSiegeGuildRegistration`, `CastleSiegeNpcState`, `CastleSiegePendingReward`,
  `Character`, `CharacterQuestState`, `CrywolfData`, `GensAbuse`, `GensMember`, `GensType`,
  `Guild`, `GuildChatBinding`, `GuildMember`, `Item`, `ItemAppearance`, `ItemOptionLink`,
  `ItemStorage`, `LetterBody`, `LoginTicket`, `QuestMonsterKillRequirementState`,
  `SkillEntry`, `WaitingItem`. Relacionamentos específicos entre essas entidades (chaves
  estrangeiras exatas, cardinalidade) **não foram mapeados em detalhe** nesta auditoria —
  exigiria ler o `OnModelCreating`/fluent config completo.
- **Configuração de jogo** (`GameConfiguration`, em `src/DataModel/Configuration/`) é
  separada das entidades de conta/personagem — é o que o admin panel edita (mapas, itens,
  monstros, skills como *dados*, não como código).
- **Transações e concorrência**: `EntityFrameworkContextBase.cs` usa
  `Context.Database.BeginTransactionAsync(IsolationLevel.Serializable, ...)` para edições de
  configuração (`_configurationEditTransaction`, linha ~95), e `SaveChangesAsync` (linha ~99)
  tem lógica de **retry automático em conflito de concorrência transiente**
  (`IsTransientConcurrencyConflict`, linha ~116), até um número máximo de tentativas.
- **Salvamento de conta/personagem durante o jogo**: segundo
  `docs-website/docs/development/architecture.md`, a conta é carregada no login e salva "em
  pontos específicos e em intervalo de tempo" durante o jogo — a lógica exata de quando/com
  que frequência **não foi localizada em código** nesta passada (ver "Informações Não
  Confirmadas").
- **Migrações/(re)criação de schema**: `Program.cs` (`PrepareRepositoryProviderAsync`,
  linha ~756) mostra que o servidor pode recriar o banco do zero (`ReCreateDatabaseAsync`) ou,
  se `Database:AssumeExternallyProvisioned` estiver configurado, apenas aplicar migrações sem
  dropar o banco (útil para bancos provisionados externamente, ex. Kubernetes/cloud).

---

## E. Segurança

### Autoridade do servidor vs. cliente

Múltiplas evidências de que o **servidor é autoritativo** e trata o cliente como não-confiável:

- **Combate**: `src/GameServer/MessageHandler/HitHandlerPlugInBase.cs` (`HandlePacketAsync`,
  linha 26) recebe apenas `TargetId`, animação e direção do cliente — **não recebe valor de
  dano do cliente**. O dano é calculado no servidor por `HitAction.HitAsync`
  (`MUnique.OpenMU.GameLogic.PlayerActions`), usando o `AttributeSystem` do jogador/alvo. Se o
  alvo não existir no mapa atual ou não for `IAttackable`, loga aviso
  `"Possible hacker action"` (linhas 38–45) e descarta o pacote.
- **Validação de ataque**: `src/GameLogic/PlayerActions/Skills/AttackActionValidator.cs`
  (`CanAttackAsync`, linha 57) checa, no servidor: se o jogador está atordoado/dormindo
  (`IsIncapacitated`, linha 21 — loga `"Probably Hacker"` se violado), se está em
  **safezone** (linha 69 — ataque de safezone também loga `"Probably Hacker"`), e outras
  regras específicas de skill antes de permitir o ataque.
- **Movimento de itens**: `MoveItemAction.MoveItemAsync`
  (`src/GameLogic/PlayerActions/Items/MoveItemAction.cs`, linha 42) valida
  `IsMoveAllowed(player, fromStorage, toStorage)` antes de mover qualquer item entre storages/
  slots, e verifica se o item de origem realmente existe (`item is null` → falha,
  linha 54–59) — não confia em coordenadas de slot vindas do cliente sem checagem.
- **Padrão geral do protocolo**: conforme `docs-website/docs/development/architecture.md`,
  os `MessageHandler`s fazem apenas parsing e delegam para `PlayerActions`, que *não* têm
  conhecimento do pacote — ou seja, a superfície de validação de regra de jogo é centralizada
  na camada de lógica, não espalhada pela camada de rede.

### Proteções contra exploits conhecidas no código

- Mensagens de log padronizadas com os termos **"Possible hacker action"** / **"Probably
  Hacker"** aparecem em handlers de pacote e validadores quando o estado recebido do cliente
  é inconsistente com o estado do servidor (exemplos citados acima). Isso indica que os
  autores mapearam deliberadamente certos padrões de pacote como indicativos de cheat/hack.
- **Replay attacks**: mitigados por um contador de 1 byte no início do payload criptografado
  de pacotes `0xC3`/`0xC4` (ver seção B, "Estrutura de pacotes"), então pacotes idênticos
  reenviados têm aparência diferente na rede.
- **Login duplicado / sessão**: `LoginServer.TryLoginAsync` impede duas sessões simultâneas
  para a mesma conta (ver seção B).
- **RDP/scan probing**: `Connection.cs` tem uma constante nomeada
  `RdpConnectionAttemptHeader` (linha 41, comentário explícito: "Some hackers try to break
  into servers... content 'Cookie: mstshash=Administr'") — ou seja, o código já identifica e
  trata tentativas de conexão RDP maliciosas na porta do jogo como um caso conhecido.
- **Limite de conexões por cliente**: `src/ConnectServer/CheckMaximumConnectionsPlugin.cs` e
  `ClientConnectionCountPlugin.cs` / `ClientConnectionCounter.cs` sugerem limitação de número
  de conexões simultâneas por IP/cliente no Connect Server (não lido em profundidade, mas a
  existência dessas classes confirma a proteção).
- **Chaves de criptografia reconhecidamente fracas**: o próprio `src/Network/Readme.md`
  avisa que as chaves padrão são conhecidas publicamente há mais de 10 anos e podem ser
  quebradas/forçadas em frações de segundo — recomenda trocar algoritmo e chaves para uso em
  produção. Isso é uma limitação conhecida e documentada, não uma proteção.

### Validação de pacotes recebidos

- Handlers checam tamanho mínimo do pacote antes de interpretar (ex.
  `HitHandlerPlugInBase.HandlePacketAsync`, linha 28: `if (packet.Length < 7) return;`).
- Structs `*Ref`/normais sobre `Span<byte>`/`Memory<byte>` (ver seção B) dão acesso
  fortemente tipado aos campos, reduzindo erros manuais de parsing, mas a validação de
  *significado* (ex.: "esse alvo existe e está vivo", "esse slot pertence ao jogador") é
  feita explicitamente em cada handler/ação, não automaticamente pelo framework de pacotes.
- Pacotes de atualização de terreno/arquivo (`TerrainFileConverter`) rejeitam tiles com bit
  mais alto setado em certos mapas, replicando uma validação que o **cliente original** já
  fazia (`ClientAttributeMask = 0x7F`, comentário nas linhas 36–40 do arquivo) — evidência de
  que os desenvolvedores estudaram cuidadosamente o comportamento de rejeição do cliente
  original para replicá-lo/evitá-lo.

### Gerenciamento de sessões/conexões

- Cada `Connection` (`src/Network/Connection.cs`) tem um `Guid Id` próprio (linha 87) e expõe
  eventos `PacketReceived` / `Disconnected`.
- `LoginServer` (ver seção B) é a autoridade central sobre qual conta está logada em qual
  `serverId`, com reservas temporárias de 5 minutos para evitar race conditions durante troca
  de servidor/personagem.
- Captura de pacotes para análise/auditoria é suportada nativamente
  (`IPacketCaptureService`, `IPacketCaptureSink`, `CreatePacketCaptureService` em
  `Program.cs`), inclusive com buffer configurável (`NetworkAnalyzerLiveBufferSize`) — útil
  tanto para debug quanto para investigação de comportamento suspeito.
- **Não confirmado em profundidade**: mecanismo exato de timeout/keep-alive de conexão ociosa
  (existe um pacote `C1-05-KeepAlive_by-client.md` e um `PingHandlerPlugIn.cs`, mas a lógica
  de desconexão por inatividade não foi lida linha a linha).

---

## Informações Não Confirmadas

Lista explícita do que não foi possível verificar com confiança lendo o código/documentação
nesta auditoria (evitar presumir qualquer coisa abaixo em decisões de design sem investigação
adicional):

1. **Origem exata dos arquivos `.att` de terreno** (`src/Persistence/Initialization/Resources/*.att`):
   não confirmado se são dados recriados pelos próprios contribuidores do OpenMU ou derivados
   de arquivos do cliente original da Webzen/MU Online. Tratar com cautela quanto a licença.
2. **Classe(s)/entidade(s) exatas de "classe de personagem"** (Dark Knight, Dark Wizard,
   Elf, etc.) e o fluxo completo de evolução de classe (2nd/3rd/4th/5th class) — localizei
   pastas e sistemas vizinhos (`AttributeSystem`, `Resets`), mas não abri a definição de
   dados de classe em si.
3. **Conteúdo detalhado do "Master Skill System"** — apenas localizei a existência de
   `docs/MasterSystem.md`, não li seu conteúdo nem o código correspondente em profundidade.
4. **Relacionamentos exatos (FKs/cardinalidade) entre todas as entidades EF Core** — só
   confirmei a lista de entidades e alguns `DbSet`s explícitos; o mapeamento fluente completo
   (`OnModelCreating` e configurações relacionadas) não foi lido arquivo a arquivo.
5. **Frequência/gatilhos exatos de auto-save de conta/personagem durante o jogo** — a
   documentação de arquitetura menciona "pontos específicos e intervalo de tempo", mas o
   código exato (timer, eventos que disparam save) não foi localizado e lido nesta auditoria.
6. **Detalhes completos da integração Dapr** (componentes de state store, nomes exatos dos
   tópicos pub/sub além de `GameEventAsync`, service invocation) — confirmei a existência e
   papel geral dos projetos `Dapr/*`, mas não o comportamento completo.
7. **Conteúdo exato do pacote de autenticação** (`C1-00-Authenticate_by-client.md`) e do
   fluxo de hashing/verificação de senha no servidor — localizei o arquivo de documentação do
   pacote pelo nome, mas não li seu conteúdo nem o handler correspondente em detalhe.
8. **Mecanismo exato de timeout/keep-alive de conexões ociosas** — identifiquei o pacote de
   keep-alive e um `PingHandlerPlugIn.cs`, mas não a lógica completa de desconexão.
9. **Cobertura completa de proteções anti-cheat** — as proteções documentadas na seção E são
   as que apareceram nos arquivos efetivamente lidos; pode haver mais validações em arquivos
   não revisados (o projeto tem centenas de arquivos de `PlayerActions`/`MessageHandler` não
   lidos individualmente nesta auditoria).

---

*Documento gerado por leitura direta do código-fonte e da documentação do repositório
`MUnique/OpenMU` (cópia local em `C:\MUClassicEvolution\Research\OpenMU`), sem modificação de
nenhum arquivo do repositório auditado.*
