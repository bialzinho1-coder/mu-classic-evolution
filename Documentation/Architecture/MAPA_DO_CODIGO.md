# Mapa do código

> Onde mora cada sistema, como o código está organizado **de fato** (levantado em 2026-12-05, decisão #135). A visão geral das três camadas continua em [`../ARCHITECTURE.md`](../ARCHITECTURE.md) e o protocolo em [`../PROTOCOL.md`](../PROTOCOL.md). Atualize este mapa quando surgir sistema, projeto ou pasta nova.

## Visão em uma tela

```
Client/  (Godot 4.7.2, C#)                 Server/  (.NET 10)
  Scenes/      cenas .tscn                   src/…Server.Host         serviços e estado em memória
  Scripts/                                   src/…Server.Network      protocolo, mensagens, despacho
    Login, CharacterSelect, CharacterCreate  src/…Server.Persistence  regras do jogo, catálogos, banco
    Game.cs + Game.<Tema>.cs  (a cena do jogo)
    Network/   conexão e canal seguro        tests/…Gameplay.Tests    regras, catálogos, serviços
    Ui/        janelas e HUD                 tests/…Network.Tests     mensagens e canal seguro
    Items/, Effects/
  Assets/      modelos, mapas, ícones, texturas
```

## Servidor

| Projeto | O que tem | Depende de |
|---|---|---|
| `MuClassicEvolution.Server.Persistence` | **As regras do jogo** (`*Rules.cs`, `*Formulas.cs`), **os catálogos** (`ItemCatalog`, `SkillCatalog`, `MonsterCatalog`, `MapCatalog`, `ShopCatalog`), as entidades e o `MuDbContext`, e as migrações em `Migrations/` | Entity Framework + Npgsql |
| `MuClassicEvolution.Server.Network` | `GameTcpListener` (aceita conexões e despacha por opcode), `SecureChannel` e `ServerIdentity` (handshake e cifra), `PacketHeader`, os `*Messages.cs` (leitura e escrita de cada mensagem) e as interfaces `I*Service` que o listener chama | BouncyCastle |
| `MuClassicEvolution.Server.Host` | `Program.cs` (montagem), os serviços (`*Service.cs`) que implementam as interfaces, e os registros em memória (`*Registry.cs`: vida, mana, recargas, buffs, party, itens no chão) | Network e Persistence |

Pontos que o nome dos projetos não deixa óbvios:

- **`Persistence` não é só banco.** É onde ficam todas as regras e catálogos. Regra nova vai para um `<Tema>Rules.cs` ali.
- **Todos os opcodes** ficam num único `enum GameOpcode`, em `Server.Network/LoginMessages.cs` (126 opcodes, de 1000 a 1193 na data deste mapa).
- **`Server.Network/Original/`** é a camada de criptografia do protocolo original, da Etapa 10 (pausada pela decisão #56). Não é usada pelo jogo.
- **Estado de jogo em memória** (vida atual, posição dos monstros, party, buffs) vive nos `*Registry` e no `MonsterWorld`; o banco guarda conta, personagem, itens, baú, guilda, castelo, amigos e cartas.
- **`Database/`** na raiz está vazia: o esquema é criado pelas migrações do Entity Framework.

### Tabelas do banco

`Accounts`, `Characters`, `Items`, `VaultItems`, `Guilds`, `Castles`, `Friendships`, `Letters`, `SiegeRegistrations`, `Hostilities`.

### Configuração

`Server.Host/appsettings.json` (porta 55901, versão do protocolo) e `appsettings.Development.json` (identidade fixa do servidor em desenvolvimento, decisão #134).

## Cliente

| Onde | O que tem |
|---|---|
| `Scripts/Login.cs`, `CharacterSelect.cs`, `CharacterCreate.cs` | Telas de antes do jogo (decisão #134) |
| `Scripts/Game.cs` | A cena do jogo: câmera, herói, clique para andar e atacar, laço principal |
| `Scripts/Game.<Tema>.cs` | Um arquivo parcial por sistema: `Armor`, `Skills`, `Economy`, `Store`, `Trade`, `Chat`, `Party`, `Social`, `Guild`, `Pvp`, `Players`, `Map`, `Travel`, `Summons`, `DarkLord`, `BloodCastle`, `DevilSquare`, `ChaosCastle`, `CastleSiege` |
| `Scripts/GameSession.cs` | O que passa de uma cena para outra (conexão, personagem ativo, mapa) |
| `Scripts/Network/ServerConnection.cs` | Um método por mensagem do protocolo |
| `Scripts/Network/ClientSecureChannel.cs` | Handshake e cifra do lado do cliente |
| `Scripts/Network/LocalServer.cs` | Liga e desliga o servidor desta máquina (decisão #134) |
| `Scripts/Ui/` | HUD, janelas e o estilo comum (`UiStyle`, `StartUi`, `GameWindow`) |
| `Scripts/Items/` | Inventário no cliente e a aparência dos itens |
| `Scripts/Effects/` | Efeitos visuais das habilidades |
| `Scripts/World.cs`, `DarkKnightDemo.cs` | Cenas antigas de depuração e vitrine |
| `Assets/Models`, `Environment`, `Maps`, `Icons`, `Textures` | Heróis e monstros, cenários de Lorencia, Noria e Devias, mapas, ícones |

### Código compartilhado entre servidor e cliente

O cliente não referencia os projetos do servidor. Ele **compila os mesmos arquivos-fonte por vínculo**, listados em `Client/MUClassicEvolution.Client.csproj` (cerca de 55 arquivos de regras, catálogos e mensagens). Assim a dica do item e a validação do servidor usam a mesma fórmula.

Consequências:

- Um arquivo vinculado não pode usar nada que só exista no servidor (Entity Framework, serviços).
- Mudar um arquivo vinculado recompila o cliente: confira os dois lados.
- O cliente usa essas regras para **mostrar e prever**; quem decide é sempre o servidor.

## Onde mora cada sistema

| Sistema | Regras e catálogos (`Persistence`) | Serviço (`Host`) | Mensagens (`Network`) | Cliente |
|---|---|---|---|---|
| Conta e login | `AccountRules`, `PasswordHasher`, `Account` | `LoginService` | `LoginMessages` | `Login.cs` |
| Personagem e atributos | `Character`, `ClassBaseStats`, `ClassFormulas`, `ClassUnlockRules`, `LevelProgression`, `VitalsRules`, `FruitRules` | `CharacterService`, `PlayerHealthRegistry`, `ManaRegistry` | `CharacterMessages` | `CharacterSelect.cs`, `CharacterCreate.cs`, `PlayerStats.cs`, `Ui/CharacterWindow` |
| Mundo e movimento | `MapCatalog`, `MapObstacles`, `MapTravelRules`, `MovementRules` | `WorldService` | `WorldMessages` | `Game.cs`, `Game.Map.cs`, `Game.Travel.cs`, `Game.Players.cs`, `Ui/Minimap` |
| Monstros e invasões | `MonsterCatalog`, `MonsterStats`, `MonsterBrain`, `InvasionRules` | `MonsterWorld`, `MonsterService`, `MonsterSpawnRegistry`, `MonsterAttackResolver`, `InvasionService` | `MonsterMessages` | `Game.cs` |
| Combate e PK | `CombatFormulas`, `PkRules`, `ArcheryRules`, `WingShieldRules` | `CombatService`, `WorldPvpService`, `AttackCooldownRegistry` | `CombatMessages`, `EventMessages` | `Game.cs`, `Game.Pvp.cs` |
| Habilidades | `SkillCatalog`, `ClassicSkills`, `SkillLearningRules`, `BuffEffectCatalog`, `ControlEffectCatalog`, `SummonRules`, `DarkLordRules` | `SkillService` e os registros de recarga, buff, controle, combo e AG | `SkillMessages` | `Game.Skills.cs`, `Game.Summons.cs`, `Game.DarkLord.cs`, `Effects/` |
| Itens e inventário | `Item`, `ItemCatalog`, `ItemOptions`, `InventoryGrid`, `InventoryRules`, `EquipmentSlot`, `JewelRules`, `JewelryRules`, `ChaosMixRules`, `DurabilityRules`, `AncientRules`, `ArmorSetRules` | `ItemService`, `GroundItemRegistry`, `PlayerGear` | `ItemMessages` | `Items/`, `Ui/InventoryWindow`, `Ui/ChaosMachineWindow`, `Game.Armor.cs` |
| Lojas, baú, troca, loja pessoal | `ShopCatalog`, `VaultRules`, `VaultItem`, `TradeRules` | `ShopService`, `VaultService`, `TradeService`, `PersonalStoreService` | `ItemMessages` (loja e baú), `TradeMessages`, `StoreMessages` | `Game.Economy.cs`, `Game.Trade.cs`, `Game.Store.cs`, `Ui/ShopWindow`, `VaultWindow`, `TradeWindow`, `StoreWindow` |
| Missões de classe | `QuestRules` | dentro de `ItemService`, `CombatService` e `SkillService` | `ItemMessages` | `Game.Economy.cs` |
| Chat, party, amigos e correio | `ChatRules`, `Social` | `ChatService`, `PartyService`, `PartyRegistry`, `SocialService` | `MonsterMessages` (chat e party), `SocialMessages` | `Game.Chat.cs`, `Game.Party.cs`, `Game.Social.cs`, `Ui/PartyPanel`, `Ui/SocialWindow` |
| Guildas e guerra | `Guild`, `GuildEmblemRules` | `GuildService`, `GuildWorldService`, `GuildWarService` | `GuildMessages`, `GuildWorldMessages` | `Game.Guild.cs`, `Ui/GuildWindows` |
| Eventos | `BloodCastleRules`, `DevilSquareRules`, `ChaosCastleRules`, `CastleSiegeRules`, `Castle` | `EventService`, `BloodCastleService`, `DevilSquareService`, `ChaosCastleService`, `CastleSiegeService` | `EventMessages`, `BloodCastleMessages`, `CastleSiegeMessages` | `Game.<Evento>.cs` e a janela de cada um em `Ui/` |
| Animação (ritmo) | `AnimationRules` | — | — | `Game.cs` |

## Caminho de uma mensagem

1. O cliente chama um método de `ServerConnection` (ex.: `SendRegisterAsync`).
2. O pacote sai cifrado por `ClientSecureChannel`.
3. `GameTcpListener` decifra, lê o opcode e chama o método da interface (`ILoginService`…).
4. O serviço em `Server.Host` valida, aplica a regra de `Server.Persistence`, grava no banco se for o caso e devolve a resposta.
5. A resposta volta pelo mesmo canal; a tela do cliente mostra.

Para acrescentar uma mensagem: opcode em `GameOpcode` → leitura e escrita em um `*Messages.cs` → método na interface e no serviço → um ramo `else if (header.Opcode == …)` com o seu `Handle…Async` em `GameTcpListener` → método em `ServerConnection` → teste de ida e volta em `Server.Network.Tests`.

## Arquivos grandes

Os que mais concentram mudanças, e por isso têm sempre um dono só por tarefa: `Client/Scripts/Game.cs` (cerca de 1.800 linhas), `Client/Scripts/Network/ServerConnection.cs` (1.200), `Server.Network/GameTcpListener.cs` (900).

## Fora do repositório

- `Research/OpenMU` e `Research/Mu-LinuxMUClassicEvolution`: repositórios de referência, nunca versionados.
- Arquivos `.blend` em `Tools/Blender/`: só na máquina. Os scripts `.py` são versionados.
