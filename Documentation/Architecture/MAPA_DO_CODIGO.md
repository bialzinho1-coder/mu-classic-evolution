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
| `Scripts/Game.cs` | A cena do jogo: câmera, herói, clique para andar e atacar, laço principal; o herói traça e segue o próprio caminho pela malha de navegação, ponto a ponto (#178) |
| `Scripts/Game.<Tema>.cs` | Um arquivo parcial por sistema: `Armor`, `Skills`, `Economy`, `Store`, `Trade`, `Chat`, `Party`, `Social`, `Guild`, `Pvp`, `Players`, `Map`, `Travel`, `Summons`, `DarkLord`, `BloodCastle`, `DevilSquare`, `ChaosCastle`, `CastleSiege` |
| `Scripts/GameSession.cs` | O que passa de uma cena para outra (conexão, personagem ativo, mapa) |
| `Scripts/Network/ServerConnection.cs` | Um método por mensagem do protocolo |
| `Scripts/Network/ClientSecureChannel.cs` | Handshake e cifra do lado do cliente |
| `Scripts/Network/LocalServer.cs` | Liga e desliga o servidor desta máquina (decisão #134) |
| `Scripts/Ui/` | HUD, janelas e o estilo comum (`UiStyle`, `StartUi`, `GameWindow`) |
| `Scripts/GraphicsSettings.cs`, `Game.Options.cs`, `Ui/OptionsWindow.cs`, `Ui/FpsLabel.cs` | Opções de gráfico (#173): os quatro níveis, o arquivo `user://graficos.cfg`, a janela (tecla O) e o contador de quadros |
| `Scripts/Items/` | Inventário no cliente e a aparência dos itens |
| `Scripts/Effects/` | Efeitos visuais das habilidades. `SkillEffects.cs` e `ClassSkillEffects.cs`: os efeitos antigos, de formas simples. Da #185: `Vfx.cs` e `VfxNode.cs` (biblioteca: materiais, aquecimento, efeito que segue o herói e some sozinho), `WeaponTrail.cs` (rastro de lâmina), `TwistingSlashVfx.cs` (Golpe Giratório) e `RagefulBlowVfx.cs` (Golpe Furioso). Os shaders deles são `Shaders/vfx_brilho`, `vfx_sombra`, `vfx_chama` e `vfx_fenda`. Da #186: `WeaponStrikeVfx.cs` (os seis golpes de arma), `DeathStabVfx.cs` (Golpe Mortal), `HeroBuffVfx.cs` (Defesa e Fortaleza Maior: lançamento e sinal enquanto dura) e `ComboVfx.cs` (Combo), com o shader `Shaders/vfx_brilho_frente` (a forma que aparece a 25% através de um corpo). Quem chama é `Game.Skills.cs` (`ShowSkillEffect`, `ShowHeroBuffAsync`, `ShowComboClose`). Dono: `vfx-specialist` |
| `Scripts/World.cs`, `DarkKnightDemo.cs` | Cenas antigas de depuração e vitrine |
| `Assets/Models`, `Environment`, `Maps`, `Icons`, `Textures` | Heróis e monstros, cenários de Lorencia, Noria e Devias, mapas, ícones |
| `Tools/*.gd` | **Scripts de Godot que o jogo executa de verdade, não só de teste:** `lorencia_piloto.gd` é o montador da Lorencia nova e é chamado por `Game.Map.cs` (`NewLorenciaBuilder`, linhas 76 e 95: `GD.Load<GDScript>("res://Tools/lorencia_piloto.gd")`). Desde a #189 a Lorencia nova é o padrão (`NewLorencia`, linha 73); a antiga abre com `--lorencia-antiga` ou `MU_LORENCIA_NOVA=0`, só para comparar. Os outros são ferramentas de medida e foto: `sonda_colisao_lorencia.gd`, `medir_jogo_lorencia.gd`, `passeio_lorencia.gd`, `ver_peca.gd`, `preview_lorencia.gd`, `build_lorencia_bloqueio.gd` e `export_obstacles.gd` (esse grava a grade de paredes do servidor, decisão #109; desde a #189 monta Lorencia pela cena nova, com `lorencia_piloto.gd`, e não mais pelo `lorencia.glb`) e `exportar_lorencia_glb.gd` (monta a cidade com o mesmo carregador e exporta um `.glb` para o visualizador, decisão #166) |

### Cenário de Lorencia, a cidade nova (decisões #139 a #165 e #189)

É o cenário padrão desde a #189 (`Jogar.bat` e `JOGAR_LORENCIA_NOVA.bat` abrem a mesma cidade); o antigo (`lorencia.glb`, o nó em `Game.tscn`) fica guardado e abre com `--lorencia-antiga`. O servidor não conhece a chave: a grade dele (`MapObstacles.Data.cs`, `[1]`) é a da cidade nova. O montador é `Client/Tools/lorencia_piloto.gd`, que lê `piloto.json`.

**Zona segura de Lorencia (#189):** cinco retângulos em tiles em `MapCatalog.cs` (`LorenciaTownTiles`, linha 80: o interior da muralha e as quatro pontes), lidos por `MapCatalog.TownAreas` (linha 102) e `MapCatalog.IsInTown` (linha 110, intervalo semiaberto para posição fracionária). A única porta para quem pergunta é `PkRules.IsSafe` (linha 34): PvP, andar na cidade, AG e SD, guardas, sorteio dos monstros e das invasões. `MapCatalog.TownArea` virou só a caixa que envolve a cidade (para o chão provisório e a beirada dos guardas), não a zona. Noria e Devias seguem com o raio (`PkRules.SafeRadius`). O nascimento é `MapCatalog.LorenciaSpawn` (linha 71).

| Onde | O que tem |
|---|---|
| `Client/Assets/Environment/Lorencia/piloto.json` | O que monta a cidade: `pecas` (as peças grandes com colisão própria), `muralha`, `arvores`, `arranjos`, `kit` e `lugares` |
| `.../Lorencia/bloqueio.json` e `lorencia_bloqueio.scn` | A grade aprovada (volumes E1 a E5, O1 a O4...), da qual vem a colisão (DEC-156) |
| `.../Lorencia/muralha.json`, `arvores.json` | O anel da muralha (#159) e as árvores (#152) |
| `.../Lorencia/arranjos.json` | Arranjos de objetos soltos (baús empilhados, mesas, bancas, prateleira...): cada parte tem arquivo, posição e giro (#165) |
| `.../Lorencia/lugares/<lugar>.json` | Um arquivo por lugar: `ferraria`, `bar`, `casa_bau_sul`, `casa_bau_norte`, `praca`. Alvenaria (retângulos de tiles) e objetos; não pode ter `sem_volumes` nem `sem_chao` (#165) |
| `.../Lorencia/Props/` | Os `.glb` das peças e objetos: loja, fonte, ponte, árvores, galpão do ferreiro, carroça, cavalete, caixa de balas, baú fechado e aberto, moedas, espada, barril, caixotes e `lor_<lugar>_alvenaria.glb`; ao lado de cada peça, a colisão e os efeitos (`.colisao.json`, `.efeitos.json`) |
| `.../Lorencia/Kit/` | `lor_kit_moveis.glb` + `.json` (31 móveis, um atlas) e `texturas/` com `kit.json` (os materiais `lor_kit_*` e a origem de cada um) |
| `Tools/Lorencia/gerar_alvenaria.py` (`.ps1`) | Gera `Props/lor_<lugar>_alvenaria.glb` a partir de `lugares/<lugar>.json`, no Blender em segundo plano |
| `Tools/Lorencia/gerar_moveis.py` (`.ps1`) | Gera o kit de móveis; os recortes de pintura ficam em `Tools/Lorencia/moveis_recortes/` |
| `Tools/Lorencia/gerar_texturas_kit.py` | Gera `Kit/texturas/` a partir de recortes das peças pagas e das duas texturas CC0 de `Research/CC0/` |
| `Tools/Lorencia/projetar_textura_glb.py` | Fotografa uma face de uma peça, de frente, para recortar textura de azulejo |
| `Tools/Lorencia/braseiros_da_ponte.py` | Tira do módulo da ponte os dois braseiros do parapeito e monta a peça `Props/lor_ponte_braseiros_oeste.glb` para o outro lado (#177); o `gerar_muralha.py` a põe junto de cada módulo |
| `Tools/Lorencia/gerar_grade_servidor.py` | Gera a grade de paredes de Lorencia sem o Godot, repetindo a colisão da cena nova (volumes de `bloqueio.json`, caixas `.colisao.json` das peças e troncos); modos `cena`, `original` e `cena + campo atual`; recusa gravar dentro de `Server/` ou `Client/` (#189) |
| `Tools/Lorencia/comparar_grade_lorencia.py` | Compara duas grades célula a célula, desenha a diferença, confere os pontos fixos (nascimento, NPCs, guardas, saídas) e refaz o sorteio dos monstros e das invasões em Python (#189) |
| `Tools/Lorencia/zona_segura_lorencia.py` | Confere a zona segura contra a grade: cidade fora, campo dentro, cabeceiras das pontes, pontos e sorteios; desenha `zona_segura_nova.png` (#189) |
| `Tools/Lorencia/sonda_ao_vivo/` | `Program.cs` e `sonda.csproj`: cliente de teste sem tela que fala com o servidor pelo `ServerConnection.cs` do cliente (modos `tudo`, `morte`, `monstros`, `pvp`, `emendas`, `offline`, `posicoes`); usado no teste ao vivo da #189. Só de teste |
| `Tools/Lorencia/conferir_objetos.py`, `envelhecer_bau_glb.py` | Mede a pegada de cada objeto pelo `.glb` contra `bloqueio.json` e a altura perto de NPC; envelhece a pintura do baú (#165) |
| `Tools/Visualizador/` | `montar.py` (roda a exportação, reduz texturas com `reduzir_glb.py`, gera `cena.json` e copia a página), `pagina/index.html` (three.js 0.170.0, carregado da rede) e `saida/` (gerada, fora do controle de versão). Ferramenta de conferência, não parte do jogo (#166) |
| `Tools/Bancada/` | Bancada de Animação (#200; three.js 0.170.0 carregado da rede, só ferramenta): `servir.py` (servidor só em 127.0.0.1:8766, lê o herói, as armas, `aparencia.json` e as pegadas direto de `Client/Assets/Models/` e as regras de mão do código do servidor), `pagina/` (`index.html`, `app.js`, `glb.js`, `montagem.js` traduzido de `Game.Weapons.cs`/`WeaponLooks.cs`, `contas.js` com os limites em `LIMITES`), `testes/` (`referencia.py` roda `Tools/Blender/heroi/medir*.py`; `validar.mjs` roda `contas.js` no Node), `aprovacoes.json` (vereditos, vai para o git) e `saida/` (fora do git). Abre com `BANCADA_DE_ANIMACAO.bat`, na raiz |
| `Tools/Blender/heroi/` | As animações do Dark Knight, em Python puro (sem Blender): `movimentos.py` (poses-chave e a tabela dos clipes, incluindo os de duas espadas e de espadão, #179), `rig.py` (cinemática inversa), `gerar.py` (grava os clipes no `hero_knight.glb` e as pegadas em `hero_knight.pegadas.json`), `pegada.py`, `bracos.py` (limites das juntas), `medir.py`, `medir_armas.py`, `iguais.py` (prova que os clipes antigos não mudaram), `rosto.py` (#187: tira a frente do rosto da cabeça para uma primitiva própria, com textura só do rosto feita do retrato `ref/retrato_dk.png` e emendada na pele antiga; o resto do modelo fica igual), `rosto_jogo.gd` (fotografa e filma o rosto dentro do jogo, por nível gráfico e filtro de sombra, e mede o custo) e os testes dentro do jogo `fotos_heroi.gd`, `jogo_heroi.gd`, `armas_jogo.gd` com o ajudante `AjudanteHeroi.cs` (copiado para a cópia de teste, não faz parte do cliente); `comparar_videos.py` monta a folha de comparação com os vídeos de referência, que fica fora do git |
| `Tools/Movimento/` | DEC-182, o embalo (andar e depois correr): `embalo_jogo.gd` filma e mede dentro do jogo, na cópia de teste (arrancada, clique perto, parar e voltar, golpe, parede, borda da cidade, outro jogador de mentira); `montar_embalo.py` monta os filmes, as folhas e `medidas.txt` (linha do tempo dos clipes, velocidade, pé de apoio arrastado); `AjudanteEmbalo.cs` é só de teste e vai para `Client/Scripts` só na cópia. A regra é `MovementRules.Momentum`, com os testes em `MovementTests182.cs` |
| `Tools/Lorencia/` (os demais) | Ajuste e conferência das peças (`ajustar_prop`, `conferir_prop`, `reduzir_prop`, `gerar_colisao`), partes soltas (`separar_partes_glb`, `mover_partes_glb`, `limpar_piso_glb`), muralha e plantas (`gerar_muralha`, `gerar_plantas`, `extrair_bloqueio`). Os comandos estão em `Workflows/PIPELINE_DE_ARTE.md` |

### Código compartilhado entre servidor e cliente

O cliente não referencia os projetos do servidor. Ele **compila os mesmos arquivos-fonte por vínculo**, listados em `Client/MUClassicEvolution.Client.csproj` (cerca de 55 arquivos de regras, catálogos e mensagens). Assim a dica do item e a validação do servidor usam a mesma fórmula.

Consequências:

- Um arquivo vinculado não pode usar nada que só exista no servidor (Entity Framework, serviços).
- Mudar um arquivo vinculado recompila o cliente: confira os dois lados.
- O cliente usa essas regras para **mostrar e prever**; quem decide é sempre o servidor.

## Onde mora cada sistema

| Sistema | Regras e catálogos (`Persistence`) | Serviço (`Host`) | Mensagens (`Network`) | Cliente |
|---|---|---|---|---|
| Conta e login | `AccountRules`, `PasswordHasher`, `Account` | `LoginService` (`ListCharactersAsync`, #192) | `LoginMessages`; estado da conexão em `ConnectionSession.cs` (conta do login e personagem ativo; `EnterProblem`, `LoginProblem`, `Enter`, `ReleaseCharacter`, #192) | `Login.cs`, `CharacterSelect.cs` |
| Sair do mundo / Selecionar personagem (#192) | — | — | `GameTcpListener.LeaveWorld` (a única saída: pedido 1194 e fim da conexão, no `finally` do laço de leitura) e `HandleLeaveWorldRequestAsync` (resposta 1195 com a lista da conta) | `Game.SystemMenu.cs` (menu de sistema no Esc ou no botão "Menu", contagem de 5 s, saída pela árvore de cenas, `ForgetCharacterState`), `Network/ServerConnection.SendLeaveWorldAsync`; bloqueios durante a saída em `Game.Travel.cs` e nos três de evento (`Game.BloodCastle.cs`, `Game.DevilSquare.cs`, `Game.ChaosCastle.cs`) |
| Personagem e atributos | `Character`, `ClassBaseStats`, `ClassFormulas`, `ClassUnlockRules`, `LevelProgression`, `VitalsRules`, `FruitRules` | `CharacterService`, `PlayerHealthRegistry`, `ManaRegistry` | `CharacterMessages` | `CharacterSelect.cs`, `CharacterCreate.cs`, `PlayerStats.cs`, `Ui/CharacterWindow` |
| Mundo e movimento | `MapCatalog`, `MapObstacles`, `MapTravelRules`, `MovementRules` | `WorldService` | `WorldMessages` | `Game.cs`, `Game.Map.cs`, `Game.Travel.cs`, `Game.Players.cs`, `Ui/Minimap` |
| Monstros e invasões | `MonsterCatalog`, `MonsterStats`, `MonsterBrain`, `InvasionRules` | `MonsterWorld`, `MonsterService`, `MonsterSpawnRegistry`, `MonsterAttackResolver`, `InvasionService` | `MonsterMessages` | `Game.cs` |
| Combate e PK | `CombatFormulas`, `PkRules`, `ArcheryRules`, `WingShieldRules` | `CombatService`, `WorldPvpService`, `AttackCooldownRegistry` | `CombatMessages`, `EventMessages` | `Game.cs`, `Game.Pvp.cs` |
| Habilidades | `SkillCatalog`, `ClassicSkills`, `SkillLearningRules`, `BuffEffectCatalog`, `ControlEffectCatalog`, `SummonRules`, `DarkLordRules` | `SkillService` e os registros de recarga, buff, controle, combo e AG | `SkillMessages` | `Game.Skills.cs` (desde a #193, a tecla e o atalho escolhem e o botão direito usa: `SelectSkillSlot`, `PressSkillButton`, `TickSkillHold`; a moldura da escolhida em `Ui/Hud.cs`, `SetHotbarSelected`), `Game.Summons.cs`, `Game.DarkLord.cs`, `Effects/` |
| Itens e inventário | `Item`, `ItemCatalog`, `ItemOptions`, `InventoryGrid`, `InventoryRules`, `EquipmentSlot`, `JewelRules`, `JewelryRules`, `ChaosMixRules`, `DurabilityRules`, `AncientRules`, `ArmorSetRules` | `ItemService`, `GroundItemRegistry`, `PlayerGear` | `ItemMessages` | `Items/`, `Ui/InventoryWindow`, `Ui/ChaosMachineWindow`, `Game.Armor.cs` |
| Drop do abate e chão (Zen ou item; Zen no chão, #191) | `ZenDropRules.Roll` (o sorteio de cada abate: itens de invasão, missão e drop comum; Zen só sem item, `ItemCatalog.ZenDropChance`, valor de `CombatFormulas.ZenDrop`; nada de Zen na Devil Square), `ItemCatalog.ZenTemplateId` (−1) e `ZenName` | `GroundItemRegistry` (em memória: `DropLoot` põe o resultado no chão, `DropZen`, reserva de 15 s, prazo de 2 min, `ListNear` com 450 unidades e 300 entradas, `MaxZenPilesPerMap`), `ItemService` (pegar: `PickUpZenAsync` credita por soma no banco); chamado nos cinco pontos de abate de `CombatService`, `SkillService` (`DropOnGround`) e `MonsterService` | `ItemMessages` (1128 pegar, 1131 lista; pilha com modelo −1) e `CombatMessages` (`ZenGained` = Zen que caiu); ver `PROTOCOL.md` | `Game.Ground.cs` (moedas `lor_moedas.glb`, rótulo, barra de espaço), `Game.cs` (clique, texto do abate), `Items/InventoryBackend.cs` (offline) |
| Lojas, baú, troca, loja pessoal | `ShopCatalog`, `VaultRules`, `VaultItem`, `TradeRules` | `ShopService`, `VaultService`, `TradeService`, `PersonalStoreService` | `ItemMessages` (loja e baú), `TradeMessages`, `StoreMessages` | O estoque e o lugar de cada NPC ficam em `ShopCatalog.Npcs` (o Armeiro provisório de Lorencia: `ArmorerNpcId`, `ArmorerPlace`, #195). `Game.Economy.cs`, `Game.Trade.cs`, `Game.Store.cs`, `Ui/ShopWindow`, `VaultWindow`, `TradeWindow`, `StoreWindow` |
| Missões de classe | `QuestRules` | dentro de `ItemService`, `CombatService` e `SkillService` | `ItemMessages` | `Game.Economy.cs` |
| Chat, party, amigos e correio | `ChatRules`, `Social` | `ChatService`, `PartyService`, `PartyRegistry`, `SocialService` | `MonsterMessages` (chat e party), `SocialMessages` | `Game.Chat.cs`, `Game.Party.cs`, `Game.Social.cs`, `Ui/PartyPanel`, `Ui/SocialWindow` |
| Guildas e guerra | `Guild`, `GuildEmblemRules` | `GuildService`, `GuildWorldService`, `GuildWarService` | `GuildMessages`, `GuildWorldMessages` | `Game.Guild.cs`, `Ui/GuildWindows` |
| Eventos | `BloodCastleRules`, `DevilSquareRules`, `ChaosCastleRules`, `CastleSiegeRules`, `Castle` | `EventService`, `BloodCastleService`, `DevilSquareService`, `ChaosCastleService`, `CastleSiegeService` | `EventMessages`, `BloodCastleMessages`, `CastleSiegeMessages` | `Game.<Evento>.cs` e a janela de cada um em `Ui/` |
| Animação (ritmo, clipe de cada habilidade e ponto do golpe por clipe, #186) | `AnimationRules` | — | — | `Game.cs`, `Game.Skills.cs` |
| Opções de gráfico | — | — | — | `GraphicsSettings.cs`, `Game.Options.cs`, `Ui/OptionsWindow`, `Ui/FpsLabel`; conferência em `Tools/Graficos/` (`medir_quadro.gd` e `conferir_graficos.gd` para os níveis; `medir_cenario.gd` mede o custo do cenário da Lorencia nova em pontos escolhidos, #174) |
| Duas armas na mão (#194, #196, #197) | `DualWieldRules` (quem pode, a lista da mão esquerda, o que barra o par, `CountingWeapons` sem a arma quebrada, × 1,1, média, desgaste sorteado; a parte sem banco é vinculada ao cliente), com `InventoryRules`, `DurabilityRules`, `ItemOptions` e `ClassicSkills` | `CombatService`, `WorldPvpService`, `SkillService` (dano e golpe da arma de qualquer mão), `ItemService` (conserto) | `MoveItemRequest` (1124) com o espaço 8 | `Items/ItemVisuals.cs` (`HandRules`, as mesmas recusas, e `OccupantSwapProblem`), `Ui/InventoryWindow.cs`, `Items/InventoryBackend.cs`, `PlayerStats.cs` e `Game.cs` (ficha); desenho em `Game.Weapons.cs` e `Items/WeaponLooks.cs`, seção `duas_armas` de `aparencia.json` (só no Dark Knight) |
| Arma e escudo no herói, postura por tipo de arma (#190; só aparência) | `ItemCatalog.IsTwoHanded` (a regra de mãos continua no servidor) | — | — | `Game.Weapons.cs` (`HeroGearView`: malha da arma no nó da espada, escudo no antebraço esquerdo, troca de clipes pela postura com mistura de 0,10 s, pré-carga), `Items/WeaponLooks.cs` (lê a tabela e as pegadas de `hero_knight.pegadas.json`; tempo próprio de clipe de postura), chamados de `Game.cs` (`_gear`, `ApplyWeaponVisuals`) e `Game.Skills.cs` (`TimingClip`). A tabela é dado: `Client/Assets/Models/Armas/aparencia.json` (item → modelo, pegada e postura; posturas "2H" e "Dual"; tempos; inclinação do escudo; PROVISÓRIA). Modelos em `Client/Assets/Models/Armas/*.glb` e `Escudos/escudo_01..12.glb`. Ícones das armas e escudos com modelo: `Client/Assets/Icons/item_{id}.png`, gerados por `Tools/Armas/icones_armas.py`. Conferência em `Tools/Armas/` (`armas_equipadas.gd`, `AjudanteArmas.cs` só para a cópia de teste, `contas_r*.py`, `folhas_r*.py`, `montar_armas.py`) |
| Escudos do cavaleiro (arte, #175) | — | — | — | No cliente desde a #190 (linha acima). A origem fica em `Documentation/Escudos/`: desenhos do Diretor em `conceitos/`, e em `producao/` os brutos do Tripo, `preparar_escudos.py` com `tabela_preparo.json`, os prontos em `prontas/`, as folhas (`fotos_escudos.py`, `folha_escudos.py`, `folha_jogo.py`) e o teste que pendura o escudo no herói dentro do jogo (`jogo_escudos.gd`). As armas, em `Documentation/Armas/producao/` (#169) |

## Caminho de uma mensagem

1. O cliente chama um método de `ServerConnection` (ex.: `SendRegisterAsync`).
2. O pacote sai cifrado por `ClientSecureChannel`.
3. `GameTcpListener` decifra, lê o opcode e chama o método da interface (`ILoginService`…).
4. O serviço em `Server.Host` valida, aplica a regra de `Server.Persistence`, grava no banco se for o caso e devolve a resposta.
5. A resposta volta pelo mesmo canal; a tela do cliente mostra.

Para acrescentar uma mensagem: opcode em `GameOpcode` → leitura e escrita em um `*Messages.cs` → método na interface e no serviço → um ramo `else if (header.Opcode == …)` com o seu `Handle…Async` em `GameTcpListener` → método em `ServerConnection` → teste de ida e volta em `Server.Network.Tests`.

## Biblioteca de conhecimento dos agentes (#188)

Não é código do jogo. As skills de conhecimento ficam em `.claude/skills/<nome>/` (`SKILL.md`, `references/`, `examples/`, `checklists/`, `templates/`); o catálogo, a matriz agentes × skills, o formato, a manutenção e a validação em `Documentation/Skills/`; a pesquisa de outros jogos em `Documentation/Research/Competitivo/`. `python Tools/Docs/validar_skills.py` confere formato, links e se cada `arquivo:linha` citado existe: rode depois de mexer numa skill **e depois de mudar de lugar um arquivo de código que as skills citam**.

## Arquivos grandes

Os que mais concentram mudanças, e por isso têm sempre um dono só por tarefa: `Client/Scripts/Game.cs` (cerca de 1.800 linhas), `Client/Scripts/Network/ServerConnection.cs` (1.200), `Server.Network/GameTcpListener.cs` (900).

## Fora do repositório

- `Research/OpenMU` e `Research/Mu-LinuxMUClassicEvolution`: repositórios de referência, nunca versionados.
- Arquivos `.blend` em `Tools/Blender/`: só na máquina. Os scripts `.py` são versionados.
- `Research/CC0/` e `Research/GitHub/`: quarentena de arte e de repositórios de terceiros, só leitura, fora do controle de versão (`.gitignore`, decisão #165). O que entra no jogo é registrado em `Documentation/TERCEIROS.md`. `Research/SoEstudo/`: material com licença própria baixado só para estudo (decisão #181), também fora do controle de versão; não entra no jogo. `Documentation/Movimento/`: estudos de design de movimento (andar e correr, DEC-182). `Documentation/Habilidades/`: ficha de cada habilidade (original, vídeos, o que o jogo tem, efeito proposto). `Tools/Efeitos/`: roteiros de filmagem e medição dos efeitos visuais (do `vfx-specialist`, decisão #183): `filmar_efeitos.gd` filma e mede dentro do jogo, na cópia de teste, uma tomada por vez; `montar_lote1.py` a `montar_lote4.py` e `montar_juntas.py` montam filmes, folhas e medidas (#186); `AjudanteEfeitos.cs` é só de teste.
