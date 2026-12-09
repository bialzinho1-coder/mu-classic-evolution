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
| `Tools/*.gd` | **Scripts de Godot que o jogo executa de verdade, não só de teste:** `lorencia_piloto.gd` é o montador da Lorencia nova e é chamado por `Game.Map.cs` (`NewLorenciaBuilder`, linhas 76 e 91: `GD.Load<GDScript>("res://Tools/lorencia_piloto.gd")`) quando a chave `--lorencia-nova` (ou `MU_LORENCIA_NOVA=1`) está ligada. Os outros são ferramentas de medida e foto: `sonda_colisao_lorencia.gd`, `medir_jogo_lorencia.gd`, `passeio_lorencia.gd`, `ver_peca.gd`, `preview_lorencia.gd`, `build_lorencia_bloqueio.gd` e `export_obstacles.gd` (esse grava a grade de paredes do servidor, decisão #109) e `exportar_lorencia_glb.gd` (monta a cidade com o mesmo carregador e exporta um `.glb` para o visualizador, decisão #166) |

### Cenário de Lorencia, a cidade nova (decisões #139 a #165)

Atrás da chave `--lorencia-nova` (`JOGAR_LORENCIA_NOVA.bat`); o servidor não conhece a chave e a grade dele ainda é a do cenário antigo (ver P-17 e P-18 em `PROJECT_STATUS.md`). O montador é `Client/Tools/lorencia_piloto.gd`, que lê `piloto.json`.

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
| `Tools/Lorencia/conferir_objetos.py`, `envelhecer_bau_glb.py` | Mede a pegada de cada objeto pelo `.glb` contra `bloqueio.json` e a altura perto de NPC; envelhece a pintura do baú (#165) |
| `Tools/Visualizador/` | `montar.py` (roda a exportação, reduz texturas com `reduzir_glb.py`, gera `cena.json` e copia a página), `pagina/index.html` (three.js 0.170.0, carregado da rede) e `saida/` (gerada, fora do controle de versão). Ferramenta de conferência, não parte do jogo (#166) |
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
| Animação (ritmo, clipe de cada habilidade e ponto do golpe por clipe, #186) | `AnimationRules` | — | — | `Game.cs`, `Game.Skills.cs` |
| Opções de gráfico | — | — | — | `GraphicsSettings.cs`, `Game.Options.cs`, `Ui/OptionsWindow`, `Ui/FpsLabel`; conferência em `Tools/Graficos/` (`medir_quadro.gd` e `conferir_graficos.gd` para os níveis; `medir_cenario.gd` mede o custo do cenário da Lorencia nova em pontos escolhidos, #174) |
| Escudos do cavaleiro (arte, #175) | — | — | — | Ainda fora do cliente. `Documentation/Escudos/`: desenhos do Diretor em `conceitos/`, e em `producao/` os brutos do Tripo, `preparar_escudos.py` com `tabela_preparo.json`, os prontos em `prontas/`, as folhas (`fotos_escudos.py`, `folha_escudos.py`, `folha_jogo.py`) e o teste que pendura o escudo no herói dentro do jogo (`jogo_escudos.gd`) |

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
