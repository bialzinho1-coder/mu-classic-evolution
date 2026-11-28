# Auditoria do repositorio de referencia Mu-Linux 97k (EmanuelCatania)

Repositorio auditado: `C:\MUClassicEvolution\Research\Mu-LinuxMUClassicEvolution`
Branch/estado no momento da auditoria: conforme clonado, leitura somente (nenhum arquivo foi modificado).
Metodo: leitura de arquivos-fonte, Dockerfiles, docker-compose, SQL de schema e documentacao do proprio repositorio (`README.en.md`, `client/README.en.md`, `docs/*.md`). Nenhum comando foi executado, nenhum container foi iniciado, o arquivo `.env` nao foi aberto.

---

## ⚠️ Licença e Restrições

**Licença declarada do código:** arquivo `LICENSE` na raiz — MIT, `Copyright (c) 2026 Emanuel B. Catania`. Texto padrão MIT, sem exclusões explícitas no próprio arquivo.

**Mas o próprio repositório contradiz/qualifica isso em dois pontos centrais, com suas próprias palavras:**

1. **O cliente é uma "reconstrução fiel" de um binário original via engenharia reversa (IDA/Ghidra), não um desenvolvimento original.** Confirmado em `client/README.en.md` (seção "Appendix: the reconstruction", por volta das linhas 941-1010):
   - "The original `main.exe` is not in the repo: you only need it to decompile it and compare a port against it. It comes with any 0.97k client distribution. Check the MD5 (`eb95ac0785e40a7ad60c9ddb5d8bef34`) before comparing addresses."
   - Ordem de autoridade para resolver dúvidas ao portar código: "1. IDA / the original binary. It is the truth (...) 2. The MuEmu server (...) 3. The injection DLL (...) 4. The Mu Online 5.2 source, only as semantic and naming support."
   - O código fonte em `client/src/` traz comentários `// IDA: <name> (<address>)` para rastrear a origem de cada símbolo até o binário original decompilado, além de arquivos como `client/src/structs.h` ("struct layouts verified against IDA") e `client/src/ghidra_compat.h` (macros que o decompilador Ghidra assume).
   - Tag `0.97.00` é descrita como o "faithful-reconstruction base" — o objetivo declarado é que o cliente **se comporte identicamente** ao binário original da Webzen.

2. **O próprio projeto afirma explicitamente que os assets do cliente NÃO estão sob a licença MIT e pertencem à WebZen Inc.** Citação literal de `client/README.en.md`, seção "License" (linhas ~924-937):
   > "MIT — see [LICENSE](LICENSE).
   > The license covers **the code**: everything under `src/`.
   > It does **not** cover the assets in `bin/Client/Data/`, which are copyright of WebZen Inc."

   Isso é uma admissão direta do próprio autor — não uma suposição nossa. **Apesar dessa ressalva, o repositório efetivamente inclui e redistribui esses assets**: a pasta `client/bin/Client/Content` (renomeada de `Data/` a partir da v0.97.45) e `client/bin/Client/System` somam **~498 MB** de arquivos binários reais do jogo — modelos 3D (`.bmd`, ex.: `client/bin/Client/Content/item/item.bmd`, `.../map/Gate.bmd`, `.../quest/quest.bmd`, `.../skill/skill.bmd`), texturas (`.ozj`/`.ozt`/`.ozb`), mapas e máscaras de colisão (`.att`, `.map`), modelos de monstros com os **nomes originais do MU Online** (`BullFighter`, `BudgeDragon`, `DarkKnight`, `IceQueen`, `Kundun`/`CundunGone`, etc. em `client/bin/Client/Content/monster/`), NPCs, sets de armadura (`set/00-Bronze` ... `set/21-GreatDragon`), etc. O `.gitattributes` da raiz confirma que esses tipos de arquivo são tratados deliberadamente como binários versionados byte a byte ("CRÍTICO: los assets (...) tienen que viajar byte por byte"), ou seja, não é um acidente de configuração: os assets são conscientemente commitados no repositório Git.
   - **Conclusão de risco:** há uma contradição entre (a) o reconhecimento textual do autor de que esses assets pertencem à WebZen e não estão sob MIT, e (b) a distribuição efetiva desses mesmos assets dentro do repositório público. Uma licença MIT só vale para quem detém os direitos sobre o conteúdo licenciado; aqui o próprio autor diz não deter esse direito sobre os assets, mas os redistribui mesmo assim. Isso é um risco legal residual real e não hipotético.

3. **O servidor** (`server/Source/`) é descrito como baseado em "Kayito's sources" — `MuEmu 0.97k` ("Based on Kayito's sources", linha ~477 de `README.en.md`, com link para `https://github.com/nicomuratona/MuEmu-0.97k-kayito`). O `.gitignore` da raiz referencia pastas `MuEmu-0.97k-kayito-master/` e `kayito_ref/` como material de referência local **que não é versionado neste repositório** — ou seja, o código-base de Kayito foi usado como ponto de partida/comparação fora do controle de versão deste repo. **Não confirmado**: a proveniência exata do código-base "MuEmu 0.97k Kayito" (se é uma reimplementação limpa, uma derivação de um leak histórico do servidor original da Webzen, ou outra coisa) não pôde ser verificada a partir deste repositório — ele próprio não documenta a origem de Kayito além do link e do crédito. Isso é relevante porque, diferentemente do cliente (cuja origem por engenharia reversa é documentada com clareza pelo próprio autor), a cadeia de proveniência do código do **servidor** C++ é mais opaca.

4. **Consciência assimétrica de risco de IP por parte do autor.** O projeto tem uma feature de emotes de dança "estilo Fortnite" (`/fortnite N`, arquivos em `client/tools/fortnite` e tabela em `client/bin/Client/Content/audio/sound/Dances/README.md`). Para esse asset especificamente, o autor **exclui ativamente** os áudios do controle de versão e escreve, em `.gitignore`: "Audios de los emotes: son de terceros (Epic Games), no se redistribuyen", e no README da pasta: "los audios de los emotes de Fortnite son de Epic Games y no tenemos derecho a redistribuirlos." Isso mostra que o autor entende e aplica corretamente a lógica de "não tenho os direitos, não distribuo" — para esse caso particular — mas **não aplica a mesma lógica aos assets do próprio MU Online** (modelos, texturas, mapas, nomes de monstros/NPCs), que seguem sendo commitados mesmo depois de reconhecer por escrito que são copyright da WebZen. Essa inconsistência reforça que a inclusão dos assets do MU não é por desconhecimento do problema, e sim uma escolha deliberada de risco.

5. **Fontes de terceiros:** `client/bin/Client/System/Font/` traz fontes com suas próprias licenças ao lado (Liberation Sans sob sua própria licença, Droid Sans Fallback, Noto, NanumGothic — SIL OFL 1.1 ou Apache 2.0, conforme `client/README.en.md` linha ~936). Essas estão corretamente licenciadas e **não representam risco** — são fontes livres de uso comum.

6. **Bibliotecas de terceiros no código** (não são risco; licenças permissivas padrão): `monocypher` (criptografia, BSD/CC0, ver `server/Source/MuServer/Common/monocypher/` e `client/src/net/crypto/LICENCE.md`), `tomlplusplus`, `utf8proc`, `crypt_blowfish`, `stb`, `miniaudio`, `libunibreak`, HarfBuzz, SheenBidi, Dawn (WebGPU), SDL3 — todas com licenças compatíveis (MIT/BSD/zlib/Apache conforme listado em `client/README.en.md`).

**Resumo do risco legal:** a licença MIT do código-fonte (`server/Source/`, `client/src/`) em si é plausível e consistente — é trabalho de reconstrução/engenharia escrito pelo autor. O risco real e **confirmado pelo próprio projeto** está nos **assets binários do cliente** (modelos, texturas, mapas, sons, nomes de monstros/NPCs/mapas — toda a identidade visual e de conteúdo do MU Online clássico), que o autor mesmo declara serem copyright da WebZen Inc. e que, ainda assim, são distribuídos dentro do repositório. Para o propósito de referência de arquitetura (que é o objetivo desta auditoria), isso não impede o estudo do **código**, mas qualquer decisão de reaproveitar, redistribuir ou se inspirar literalmente nesses **assets** (ao invés da arquitetura/lógica) herda esse risco não resolvido. Recomenda-se tratar este repositório, para fins do projeto "MU Classic Evolution", estritamente como referência de leitura de arquitetura e protocolo — nunca como fonte de assets, nomes de entidades originais do MU Online, ou texto/dados de jogo copiados diretamente.

---

## A. Arquitetura

### Visão geral de linguagens
Ao contrário da suposição inicial (C#/.NET), o servidor de referência e o cliente são escritos em **C++** (CMake + MSVC/MinGW/GCC), não em C#/.NET:
- `server/Source/`: 164 `.cpp` + 181 `.h` (C++) e, separadamente, 67 arquivos `.cs` que pertencem a **duas ferramentas legadas isoladas** (`server/Source/Tools/kayitoEditor/` e `server/Source/Tools/kayitoTools/`, cada uma com seu próprio `.sln`/`.csproj`) — ferramentas de edição de dados em Windows Forms herdadas do projeto "Kayito" original, não fazem parte do pipeline de build principal dos quatro serviços do servidor.
- `client/src/`: 371 `.cpp` + 220 `.h`, 100% C++.

### Estrutura do servidor (`server/Source/MuServer/`)
- `Common/` — biblioteca compartilhada pelos 4 processos: sockets (`SocketManager.cpp/.h`, `SocketManagerUdp.cpp/.h`, variantes `*Linux.cpp`), canal seguro (`SecureChannel.cpp/.h`), identidade do servidor (`ServerIdentity.cpp/.h`), hashing de senha (`PasswordHash.cpp/.h`), formatação segura de SQL (`SqlFormat.cpp/.h`), parsing de dados TOML (`Common/tomlplusplus/`), normalização Unicode (`Common/utf8proc/`), Blowfish legado (`Common/crypt_blowfish/`), criptografia moderna (`Common/monocypher/`), listas de IP permitido (`AllowableIpList.cpp/.h`), mapas/zonas/portais/spawns em TOML (`MapInfo`, `MapZones`, `MapGates`, `MapSpawns`), logging (`Log.cpp/.h`), dump de crash (`MiniDump.cpp/.h`).
- `ConnectServer/` — ponto de entrada público que lista servidores disponíveis ao cliente (`ServerList.cpp/.h`, `ServerList.dat`), gerencia conexões de entrada (`ClientManager.cpp/.h`, `SocketManager*`), distribui conteúdo (`ClientContent.cpp/.h`) e participa do canal seguro (`SecureLink.cpp/.h`).
- `JoinServer/` — autenticação de contas: `AccountManager.cpp/.h`, protocolo próprio `JoinServerProtocol.cpp/.h`, hashing MD5 legado (`MD5.cpp/.h`, usado só para compatibilidade com contas antigas; ver seção E) e `ServerManagerServer.cpp/.h` (anúncio ao ConnectServer).
- `DataServer/` — persistência de personagem: `CharacterManager.cpp/.h`, `Guild.cpp/.h` + `GuildManager.cpp/.h`, `Warehouse.cpp/.h` (baú), `GoldenArcher.cpp/.h`, `CommandManager.cpp/.h`, `BadSyntax.cpp/.h` (filtro de injeção, ver seção E), protocolo próprio `DataServerProtocol.cpp/.h`.
- `GameServer/` — o processo de jogo em si, de longe o maior: inclui (lista não exaustiva, cada um com `.cpp`/`.h`) `Attack`, `Monster`/`MonsterManager`/`MonsterSetBase`, `Item`/`ItemBag`/`ItemBagEx`/`ItemBagManager`/`ItemDrop`/`ItemManager`/`ItemMove`/`ItemOption`/`ItemOptionRate`/`ItemStack`/`ItemValue`, `Map`/`MapManager`/`MapItem`/`MapPath`, `Party`, `Guild`/`GuildManager`, `Trade`, `Shop`/`ShopManager`, `Skill`/`SkillHitBox`/`SkillManager`, `Quest`/`QuestObjective`/`QuestReward`, `BloodCastle`, `DevilSquare`, `GoldenArcher`/`GoldenArcherBingo`, `BattleSoccer`/`BattleSoccerManager`, `ChaosBox`, `InvasionManager`, `EventSpawnMonster`/`EventTimeManager`, `CustomPet`/`CustomWing`/`CustomNpcMove`/`CustomPkFree`/`CustomSafeZone`, `GameMaster`, `CommandManager`, `HackCheck`/`HackPacketCheck`/`SerialCheck`/`Blacklist`/`Filter` (anti-cheat/anti-abuso), `ContentCatalog` (catálogo enviado ao cliente), `SecureLink`/`Connection`/`SocketManager` (rede), `ExperienceTable`/`ResetTable`/`DefaultClassInfo` (progressão), `ObjectManager`, `Viewport`, `GameMain`/`GameServer` (loop principal).
- `MuData`, `MuTrace` (em `server/Source/MuServer/`) — utilitários de linha de comando: `mu-data` (importar/validar dados TOML, citado no changelog: `mu-data validate`, `import-items`, `check-items`, etc.) e `mu-trace` (inspeção de pacotes do GameServer em produção, citado no changelog 0.97.43).

### Inicialização dos processos
Confirmado que existem **4 processos de servidor distintos**, exatamente como suposto: **ConnectServer, JoinServer, DataServer, GameServer**. Ordem de inicialização documentada em dois lugares consistentes:
- `README.en.md` (build manual Windows, linha ~361): "Start them in this order: DataServer, JoinServer, ConnectServer and GameServer."
- Scripts de runtime reais usam outra ordem relativa (todos em paralelo, mas declarados nesta sequência): `server/docker/entrypoint.sh` e `pterodactyl/server/start.sh` disparam `ConnectServer`, depois `JoinServer`, depois `DataServer`, depois `GameServer`, cada um em background, e o script principal faz `wait -n` (Docker) ou aguarda todos com tratamento de sinal `TERM`/`INT` (Pterodactyl). Cada binário lê sua própria pasta/`.ini` (`server/MuServer/ConnectServer/ConnectServer.ini`, `server/MuServer/MySQL/JoinServer/JoinServer.ini`, `server/MuServer/MySQL/DataServer/DataServer.ini`, `server/MuServer/GameServer/DATA/*.dat`).
- Credenciais de banco são injetadas via variáveis de ambiente e aplicadas com `sed` diretamente nos arquivos `.ini` do JoinServer/DataServer no entrypoint (`apply_db_settings()` em ambos os scripts).

### Build e dependências (CMake)
- `server/cmake/MuServerDependencies.cmake`, `MuServerPlatform.cmake`, `MuMySQLPackages.cmake`, `MuMySQLLegacy.targets`.
- MySQL é acessado via API C (`mysql.h`): Linux usa `libmysqlclient-dev`/`libmariadb-dev` do sistema; Windows baixa e compila estaticamente **MariaDB Connector/C 3.4.11** (hash SHA256 fixado em `MuMySQLPackages.cmake`), eliminando a necessidade de distribuir DLLs do MySQL (mudança documentada no changelog 0.97.40).
- Presets de CMake cobrem Windows x86/x64 (MSVC) e cross-compile para Linux x64/ARM64 e MinGW x86/x64 (`cmake --preset windows-x64-release`, `mingw-x64-release`, etc., conforme `README.en.md`).
- Toolchains dedicadas em `server/cmake/toolchains/` (`linux-arm64.cmake`, `mingw-x64.cmake`, `mingw-x86.cmake`).
- CI (`.github/workflows/`, não inspecionado byte a byte, mas referenciado no README) builda as 4 combinações de arquitetura/SO em Debug e Release.

### Comunicação interna entre processos do servidor
- **TCP**: conexão cliente ↔ ConnectServer/GameServer. Porta externa `44405/tcp` no `docker-compose.yml`.
- **UDP interno**: `server/Source/MuServer/Common/SocketManagerUdp.cpp/.h` (classe `CSocketManagerUdp`, buffer de até `MAX_UDP_PACKET_SIZE = 4096` bytes) é usado por GameServer e JoinServer para **reportar/anunciar sua presença ao ConnectServer** dentro do container (porta interna `55601/udp`, conforme comentário em `docker-compose.yml`: "55601/udp is only used by GameServer and JoinServer to report to the ConnectServer inside the container"). A porta publicada no compose (`55901/tcp`) é distinta — não confirmado no código exatamente qual papel joga 55901/tcp isoladamente; o comentário do próprio compose trata isso como detalhe de infraestrutura Docker/Windows (faixa de portas excluída), não como protocolo de jogo.
- **DataServer ↔ GameServer** e **JoinServer ↔ GameServer**: cada um tem seu próprio protocolo de aplicação serializado sobre esses sockets — `GameServer/DSProtocol.cpp/.h` (DataServer protocol, do ponto de vista do GameServer) e `GameServer/JSProtocol.cpp/.h` (JoinServer protocol).
- Listas de IP confiáveis para esses canais internos: `Common/AllowableIpList.cpp/.h` (classe `CAllowableIpList`, carrega uma lista de IPs permitidos de um arquivo texto — `server/MuServer/MySQL/DataServer/AllowableIpList.txt`, `server/MuServer/MySQL/JoinServer/AllowableIpList.txt`) — usada para restringir quem pode falar com DataServer/JoinServer. O changelog 0.97.45 menciona explicitamente que isso passou a funcionar também em Linux ("AllowableIpList on Linux too").

### Docker / docker-compose
Três arquivos de compose na raiz, confirmando a suposição:
- `docker-compose.yml` — build a partir do código-fonte. Serviços: `mysql` (imagem `mysql:8.4.11`, inicializada com `CreateDatabase.sql`, `Procedures.sql`, `02-populate.sh`, `PoblateDatabase.sql` montados em `/docker-entrypoint-initdb.d/`), `mu-server` (build de `./server`, expõe `44405/tcp` e `55901/tcp`, monta volume `mu_keys:/opt/mu/Data/Keys` para persistir a chave de identidade do servidor), `mu-web` (build de `./web`, expõe `8085:8080`, variáveis de Turnstile/CAPTCHA, GeoIP, rate limit).
- `docker-compose.images.yml` — mesma topologia, mas usando imagens já publicadas no Docker Hub (`emapupi/mu-linux-97k`, `emapupi/mu-linux-97k-web`, `emapupi/mu-linux-97k-mysql`, `emapupi/mu-linux-97k-mu-editor`), sem build local.
- `docker-compose.editor.yml` — serviço opcional `mu-editor` (build de `./editor`), que monta os **mesmos volumes de dados** do `mu-server` (`mu_data`, `mu_gameserver_data`) em modo leitura/escrita, mais um volume de backups (`mu_editor_backups`). Ele se comunica com `mu-web` via variável `EDITOR_API_URL` (web serve a UI, o editor expõe a API).
- `server/docker/mysql/Dockerfile` e `02-populate.sh` compõem a imagem MySQL publicada; `server/docker/entrypoint.sh` é o entrypoint do container `mu-server`, que sobe os 4 binários do servidor em paralelo.
- `editor/Dockerfile` + `editor/server.js` + `editor/package.json` — serviço Node.js separado, API do editor de dados.
- `web/Dockerfile` + `web/server.js` — painel web (registro de conta, rankings, notícias, administração), em Node.js (EJS como template engine, a julgar por `web/views/*.ejs`).

### Pterodactyl
`pterodactyl/server/` contém `Dockerfile`, `entrypoint.sh` e `start.sh` (equivalente ao `server/docker/entrypoint.sh`, adaptado ao modelo de container do Pterodactyl, com tratamento de sinais `INT`/`TERM` para shutdown gracioso dos 4 processos). `Pterodactyl eggs/egg-mu-97k-server.json` e `egg-mu-97k-web.json` são os "eggs" (templates de instalação) para rodar o servidor e o painel web em um painel Pterodactyl — não foram abertos em detalhe byte a byte, mas sua existência e nomenclatura confirmam suporte oficial a deploy via Pterodactyl, como pedido pela tarefa.

---

## B. Rede e protocolos

### Transporte
- **TCP** para o tráfego de jogo cliente↔ConnectServer/GameServer (porta `44405/tcp`).
- **UDP** apenas para comunicação interna entre processos do servidor dentro do mesmo host/container (GameServer/JoinServer → ConnectServer), via `Common/SocketManagerUdp.cpp/.h`.

### Formato de pacote (protocolo clássico "MU", confirmado em código)
Definido em `server/Source/MuServer/Common/ProtocolDefines.h`. Existem 4 variantes de cabeçalho, replicando o protocolo clássico do MU Online:
- `PBMSG_HEAD` — tipo `0xC1` (não criptografado) ou `0xC3` (criptografado), `size` em 1 byte, `head` em 1 byte. Pacote curto, sem subcabeçalho.
- `PSBMSG_HEAD` — igual, mas com `subh` (subcabeçalho) adicional — usado para famílias de pacotes com sub-opcode.
- `PWMSG_HEAD` — tipo `0xC2`/`0xC4`, `size` em 2 bytes (big-endian via `SET_NUMBERHB`/`SET_NUMBERLB`), para pacotes grandes (>255 bytes) — citado no changelog como necessário para listas de personagens, party e ranking do Devil Square após nomes mais longos.
- `PSWMSG_HEAD` — combinação de `size` em 2 bytes + `subh`.
Essa é exatamente a estrutura clássica de pacotes do protocolo "C1/C2/C3/C4" usado por servidores MuEmu/Webzen históricos.

### Versionamento do protocolo
`server/Source/MuServer/Common/ProtocolVersion.h` define `MU_PROTOCOL_VERSION 13`, com um changelog interno no próprio arquivo documentando cada incremento (ex.: versão 12 introduziu o canal criptografado; versão 13, o nível de GM no pacote `0x12`). O comentário confirma que **cliente e servidor compartilham literalmente o mesmo arquivo de versão** e que a negociação ocorre nos pacotes `F1:00`/`F1:01` de login — se as versões não coincidem, o servidor rejeita o login com código 6 ("wrong version"), e o cliente mostra a mesma mensagem.

### Criptografia / autenticação — "identidade do servidor" (confirmado em código, não apenas no changelog)
Implementado em dois pares de arquivos espelhados byte a byte entre cliente e servidor (comentário explícito nos próprios arquivos: "ESTE ARCHIVO ES EL MISMO EN EL CLIENTE Y EN EL SERVER"):
- `server/Source/MuServer/Common/SecureChannel.h/.cpp` (servidor) e `client/src/net/SecureChannel.h/.cpp` (cliente) — classe `SecureChannel`:
  - Handshake em claro ao abrir conexão: `ServerHello` (229 bytes) = `"MUS1"` + chave efêmera X25519 (32 B) + chave de identidade pública (32 B) + assinatura EdDSA da identidade sobre `"MuHandshake1" + chave efêmera` (64 B) + flags (1 B) + chave de identidade anterior (32 B, para rotação) + assinatura de rotação (64 B). `ClientHello` (36 bytes) = `"MUC1"` + chave efêmera X25519 do cliente.
  - Derivação de chaves de sessão: `BLAKE2b(chave = X25519(efêmeras), mensagem = "MuChannel1" + efêmera do servidor + efêmera do cliente)` produz 32 bytes para cada sentido (servidor→cliente, cliente→servidor).
  - Tráfego subsequente: registros `tamanho (2 bytes LE) | texto cifrado | MAC (16 bytes)` usando **XChaCha20-Poly1305**, com nonce = contador por sentido (protege contra replay/reordenação).
  - Primitivas criptográficas vêm da biblioteca **Monocypher** (`server/Source/MuServer/Common/monocypher/`, `client/src/net/crypto/monocypher.c/.h`) — X25519 (ECDH), Ed25519/EdDSA (assinatura), BLAKE2b (KDF), XChaCha20-Poly1305 (AEAD).
- `server/Source/MuServer/Common/ServerIdentity.h/.cpp` — classe `CServerIdentity`: par de chaves de assinatura (EdDSA) persistente por instalação, armazenado em `Data/Keys/ServerIdentity.key`, gerado automaticamente no primeiro boot do GameServer. Suporta **rotação de chave** (a chave antiga assina a nova, permitindo que clientes que já confiam na antiga aceitem a nova sem reconfiguração) via arquivo-gatilho `Data/Keys/ServerIdentity.regenerate`.
- Do lado do cliente, a chave pode vir **compilada** em `client/src/app/config/ServerConfig.h` (`ServerPublicKey`) — citado no changelog 0.97.46 como a correção definitiva contra um proxy criado por um jogador que se faça passar pelo servidor (ataque MITM). Sem chave compilada, o cliente faz "trust on first use" e grava a chave pública em `User/Cache/<server>/server.pub` — editável pelo usuário, portanto só protege contra troca de servidor acidental, não contra um atacante que controle a primeira conexão (ponto explicitamente reconhecido em `docs/identidad-del-server.md`: "sirve para notar un cambio de server, no contra un proxy que arme el propio jugador").
- As 4 falhas de segurança do changelog 0.97.46 (chave `server.pub` editável sem chave compilada; falso aviso de rejeição antes do handshake deixando a conexão em claro; ConnectServer podendo responder sem criptografia mesmo com chave compilada; chave não salva no primeiro contato em instalação limpa) são descritas como corrigidas nessa versão, mas o texto do changelog é a única fonte para o *antes*; o estado do código em `SecureChannel.cpp`/`ServerIdentity.cpp` reflete o estado **pós-correção**. Não foi feito diff histórico para confirmar exatamente o comportamento anterior.
- Hashing de senha: `server/Source/MuServer/Common/PasswordHash.h/.cpp`, formato bcrypt (`$2b$`, 60 caracteres), compatível com `bcryptjs` do painel web (mesmo formato nos dois lados, conforme comentário no header). Comparação em tempo constante (`PasswordHash::Check`). Contas antigas com senha em texto puro ou MD5 são migradas automaticamente no próximo login (mencionado no changelog 0.97.43 e refletido na coluna `memb__pwd VARBINARY(60)` de `MEMB_INFO`).

### Sessões
- Sessão de cliente no GameServer: `server/Source/MuServer/GameServer/Connection.cpp/.h` (+ `ConnectionLinux.cpp` para I/O específico de Linux via epoll, citado no README: "Native Linux server with epoll").
- Reconexão: `GameServer/Reconnect.cpp/.h` e `client/src/net/Reconnect.cpp/.h`.
- Keep-alive/latência: `client/src/net/Ping.cpp/.h`.

### Comunicação entre os múltiplos servidores
Confirmada via protocolos de aplicação dedicados sobre os sockets internos (TCP para gerenciamento, UDP para anúncio de presença):
- `GameServer/DSProtocol.cpp/.h` — GameServer ↔ DataServer (personagem, guilda, baú).
- `GameServer/JSProtocol.cpp/.h` — GameServer ↔ JoinServer (autenticação/login).
- `ConnectServer/ServerDisplayerServer.cpp`, `ConnectServer/ServerList.cpp/.h` — ConnectServer mantém e expõe ao cliente a lista de GameServers disponíveis (lida de `server/MuServer/ConnectServer/ServerList.dat`).
- Desde 0.97.45, segundo `docs/identidad-del-server.md`, o ConnectServer também usa `Data/Keys/ServerIdentity.key` para cifrar sua própria conexão com a lista de servidores, reaproveitando a mesma identidade do GameServer.

---

## C. Sistemas de gameplay

Todos os sistemas pedidos foram localizados no código do `GameServer` (arquivo por sistema, salvo indicação contrária). Dados de configuração vivem em `server/MuServer/Data/` (formato `.txt` legado, sendo migrado incrementalmente para TOML em `server/MuServer/Data/Items/`, `Data/Maps/NN-Name/`, `Data/Events/Invasions/`).

| Sistema | Onde está implementado | Observações |
|---|---|---|
| Personagens/classes/atributos | `GameServer/User.cpp/.h`, `GameServer/DefaultClassInfo.cpp/.h`, tabela `server/MuServer/Data/Character/DefaultClassInfo.txt`, schema SQL `DefaultClassType` | Classes clássicas do 0.97k (valores iniciais de Strength/Dexterity/Vitality/Energy por classe, vistos em `CreateDatabase.sql`) |
| Experiência/níveis | `GameServer/ExperienceTable.cpp/.h`, dado em `server/MuServer/Data/Util/ExperienceTable.txt` | |
| Evoluções/Reset | `GameServer/ResetTable.cpp/.h`, dado `server/MuServer/Data/Util/ResetTable.txt`, coluna `ResetCount`/`GrandResetCount` em `Character` (SQL) | "Reset" é o sistema clássico de MU (zera nível, ganha bônus de stats) |
| Habilidades/skills | `GameServer/Skill.cpp/.h`, `SkillHitBox.cpp/.h`, `SkillManager.cpp/.h`, dado `server/MuServer/Data/Skill/Skill.txt` (50 linhas) | `SkillLineCheck` (linha de visão para skills de área) é uma config de autoridade do servidor, ver seção E |
| Combate | `GameServer/Attack.cpp/.h` | Checks de velocidade de ataque (`AttackCheck`, `AttackCheckScale`) confirmados em `GameServerInfo - Common.dat` |
| Itens/inventário/equipamento | `GameServer/Item.cpp/.h`, `ItemBag.cpp/.h`, `ItemBagEx.cpp/.h`, `ItemBagManager.cpp/.h`, `ItemManager.cpp/.h`, `ItemMove.cpp/.h`, `ItemOption.cpp/.h`, `ItemOptionRate.cpp/.h`, `ItemStack.cpp/.h`, `ItemValue.cpp/.h`; dados em `Data/Item/Item.txt` (398 linhas), `Data/Items/*.toml` (por categoria: swords, axes, maces, spears, bows, staffs, shields, helms, armors, pants, gloves, boots, wings, helpers, potions) | Sistema de "Behavior" para itens customizados (índices 32-511) herdando lógica de item clássico, conforme changelog 0.97.20 |
| Drops | `GameServer/ItemDrop.cpp/.h`, `Common/ItemDrops.cpp/.h`, dado `Data/Items/Drops.toml` | |
| Monstros/NPCs | `GameServer/Monster.cpp/.h`, `MonsterManager.cpp/.h`, `MonsterSetBase.cpp/.h` (spawns), `NpcTalk.cpp/.h`, dado `Data/Monster/Monster.txt` (166 linhas) | |
| Mapas/movimentação | `GameServer/Map.cpp/.h`, `MapManager.cpp/.h`, `MapItem.cpp/.h`, `MapPath.cpp/.h`; dados legados `Data/Terrain/Terrain*.att` + novos `Data/Maps/NN-Name/{Map,Zones,Gates,Spawns,Drops}.toml` | Checks de movimento (`MoveCheck`, `MoveCheckBudget`, `MoveCheckTileTime`) — ver seção E |
| Portais/gates | `GameServer/Gate.cpp/.h`, `Common/MapGates.cpp/.h` | |
| Comércio (NPC) | `GameServer/Shop.cpp/.h`, `ShopManager.cpp/.h`, dados `Data/Shop/*.txt` (14 NPCs vendedores nomeados) | |
| Comércio (jogador a jogador) | `GameServer/Trade.cpp/.h` | |
| Party | `GameServer/Party.cpp/.h` | |
| Guildas | `GameServer/Guild.cpp/.h`, `GuildManager.cpp/.h` (GameServer) + `DataServer/Guild.cpp/.h`, `GuildManager.cpp/.h` (persistência); schema SQL `Guild`, `GuildMember` | |
| Baú (warehouse) | `DataServer/Warehouse.cpp/.h`, `GameServer/Warehouse.cpp/.h`; schema SQL `warehouse`, `ExtWarehouse` | |
| Eventos: Blood Castle | `GameServer/BloodCastle.cpp/.h`, dado `Data/Event/BloodCastle.dat`, ranking SQL `RankingBloodCastle` | |
| Eventos: Devil Square | `GameServer/DevilSquare.cpp/.h`, dado `Data/Event/DevilSquare.dat`, ranking SQL `RankingDevilSquare` | |
| Eventos: Golden Archer / Bingo | `GameServer/GoldenArcher.cpp/.h`, `GoldenArcherBingo.cpp/.h`, dado `Data/Event/GoldenArcherBingo.dat`; schema SQL `GoldenArcherCoin`, `GoldenArcherLuckyNumbers` | |
| Eventos: Invasões | `GameServer/InvasionManager.cpp/.h`, `Common/EventInvasions.cpp/.h`, dados em `Data/Events/Invasions/` | Comando `/invasionstart <index>` (GM) |
| Evento: Battle Soccer | `GameServer/BattleSoccer.cpp/.h`, `BattleSoccerManager.cpp/.h` | Não mencionado na tarefa original, mas presente |
| Evento: Chaos Machine/Box | `GameServer/ChaosBox.cpp/.h` | Mix de itens (ex.: criação de Chaos/Wings) |
| Quests | `GameServer/Quest.cpp/.h`, `QuestObjective.cpp/.h`, `QuestReward.cpp/.h`, dados `Data/Quest/{Quest,QuestObjective,QuestReward}.txt` | |
| GM / administração | `GameServer/GameMaster.cpp/.h`, `CommandManager.cpp/.h`, dado `Data/Util/GameMaster.txt`, `Data/Command.txt` | Nível de GM: 1 = GM, ≥2 = administrador (changelog 0.97.45); sinal visual sobre a cabeça desde a v13 do protocolo |
| Itens/pets customizados | `GameServer/CustomPet.cpp/.h`, `CustomWing.cpp/.h`, `CustomNpcMove.cpp/.h`, `CustomPkFree.cpp/.h`, `CustomSafeZone.cpp/.h`, dados em `Data/Custom/Encoder/` (legado) | Pet "Rudolph" (13,400) é o exemplo oficial de item/pet customizado via JSON, citado no README |
| Efeitos/buffs | `GameServer/Effect.cpp/.h`, `EffectManager.cpp/.h` | Buff bar enviada ao cliente desde 0.97.40 |
| Catálogo de conteúdo | `GameServer/ContentCatalog.cpp/.h` | Envia definições de item/monstro/skill/efeito/tooltip ao cliente no login, assinado pela identidade do servidor desde a v11 do protocolo |

**Classes clássicas/evoluções do 0.99 (Dark Lord, Summoner, etc.):** o roadmap em `client/README.en.md` (seção "Roadmap") declara que o projeto está atualmente na linha `0.97.xx` e que conteúdo/classes do `0.99` (incluindo "the Dark Lord") e temporadas posteriores (Season 1 com o Summoner) são trabalho **futuro planejado**, não implementado ainda. **Não confirmado no código atual**: suporte a classes pós-0.97k (Dark Lord, Summoner, Rage Fighter, etc.) ou a sistema de Muun/pets de temporadas posteriores.

---

## D. Persistência

### Banco de dados
Confirmado **MySQL**, não PostgreSQL — versão **8.4.11** (LTS), conforme `docker-compose.yml` (`image: mysql:8.4.11`) e changelog ("Database: upgraded to MySQL 8.4 LTS"). Charset `utf8mb4`, collation `utf8mb4_0900_as_ci` (sensível a acento, insensível a maiúsculas — comentário explícito em `CreateDatabase.sql`).

### Schema principal (`server/MuServer/MySQL/DB/CreateDatabase.sql`)
Banco `MuOnline97`. Tabelas confirmadas por leitura direta do SQL:
- `MEMB_INFO` — conta (login `memb___id` VARCHAR(10) PK, senha `memb__pwd` VARBINARY(60) — bcrypt, e-mail, bloqueio `bloc_code`/`Bloc_Expire`, nível/expiração de conta).
- `MEMB_STAT` — estado de conexão da conta (IP, horário de conexão/desconexão, horas online).
- `AccountCharacter` — até 5 slots de personagem por conta (`GameID1`..`GameID5`, `GameIDC` = personagem atual).
- `Character` — personagem (PK é o **nome** do personagem, não um ID numérico — padrão clássico do MuEmu): nível, reset, stats, inventário serializado em `VARBINARY(760)`, lista de magias em `VARBINARY(180)`, posição no mapa, PK count/level/time, efeitos ativos serializados (`EffectList VARBINARY(208)`), pontos de fruta (Fruit).
- `DefaultClassType` — valores iniciais por classe (seed para personagem novo), inclusive blobs binários de inventário/magia/efeitos default.
- `warehouse` / `ExtWarehouse` — baú por conta, com senha de baú (`pw`).
- `Guild` / `GuildMember` — guilda e seus membros, com índice de nome e emblema (`G_Mark VARBINARY(32)`).
- `RankingBloodCastle` / `RankingDevilSquare` — rankings de evento.
- `GoldenArcherCoin` / `GoldenArcherLuckyNumbers` — moeda e números da sorte do evento Golden Archer/Bingo.
- `ResetInfo` — contadores de reset diário/semanal/mensal (normal e "grand reset").
- `OptionData` — preferências de UI por personagem (teclas de atalho, janela de chat).
- `GameServerInfo` — contador de itens do servidor (usado para gerar IDs únicos de item, padrão clássico do MuEmu).

Relacionamentos são majoritariamente por **nome/ID de texto** (ex.: `GuildMember.G_Name` → `Guild.G_Name`; `AccountCharacter.Id` → `MEMB_INFO.memb___id`), sem foreign keys declaradas no SQL lido (estilo típico do MuEmu original, que resolve integridade na aplicação, não no banco).

Procedimentos armazenados adicionais em `server/MuServer/MySQL/DB/Procedures.sql` (não lido byte a byte nesta auditoria, mas referenciado como obrigatório: "Sin ellos una base nueva no deja loguear" no `docker-compose.yml`).

### Scripts de inicialização
Confirmados e referenciados diretamente pelo `docker-compose.yml`, montados em `/docker-entrypoint-initdb.d/` do container MySQL oficial:
1. `server/MuServer/MySQL/DB/CreateDatabase.sql` (schema)
2. `server/MuServer/MySQL/DB/Procedures.sql` (stored procedures)
3. `server/docker/mysql/02-populate.sh` (dispara o seed condicionalmente)
4. `server/MuServer/MySQL/DB/PoblateDatabase.sql` (dados de exemplo, controlado por `SEED_TEST_DATA` no `.env`)

Migrações incrementais versionadas também existem: `Migrate-0.97.40.sql`, `Migrate-password-hash.sql`, `Migrate-utf8mb4.sql`, com guias associados em `docs/mysql-8.4-upgrade.md` e `docs/utf8mb4-migracion.md`.

### Acesso ao banco pelo código C++
`JoinServer` e `DataServer` acessam MySQL via **API C nativa** (`mysql.h`), não um ORM — mudança documentada no changelog 0.97.40 ("JoinServer and DataServer use mysql.h"). Consultas são montadas com `Common/SqlFormat.cpp/.h` (ver seção E) em vez de concatenação direta, e mediadas por `Common/QueryManager.cpp/.h`.

---

## E. Segurança

### Validação de ações do cliente pelo servidor ("server authority")
Confirmado em `server/MuServer/GameServer/DATA/GameServerInfo - Common.dat` (arquivo de configuração real lido nesta auditoria) e nas classes correspondentes em `GameServer/HackCheck.cpp/.h` e `GameServer/HackPacketCheck.cpp/.h`:
- `CheckSpeedHack=1` com `CheckSpeedHackTolerance=20`.
- `CheckAutoPotionHack=1` com `CheckAutoPotionHackTolerance=50` (detecção de poção automática ilegítima).
- `MoveCheck=2`, `MoveCheckTolerance=4`, `MoveCheckBudget=2000`, `MoveCheckTileTime=250` — um **orçamento de movimento** por período de tempo (budget), com custo por tile percorrido, e não apenas um teste pontual de velocidade — mitiga teleporte/velocidade adulterada de forma mais robusta que um cheque ingênuo de distância/tempo.
- `SkillLineCheck=0` — linha de visão opcional para skills de área (desligada por padrão nesta config de exemplo; mencionada no changelog 0.97.45 como "optional line of sight for area skills").
- `AttackCheck=2`, `AttackCheckScale=240` — valida o intervalo mínimo entre ataques com base na fórmula documentada no próprio arquivo de config: `minimo (ms) = AttackCheckScale / (0.6 + PhysiSpeed * 0.004)`.
- `PacketRateCheck=1` (com `PacketRateMax`, não lido neste arquivo mas citado no changelog) — limite de pacotes por segundo por conexão, implementado em `HackPacketCheck.cpp/.h` (classe `CHackPacketCheck`, com `CheckPacketRate`, `CheckPacketHackMaxDelay`, `CheckPacketHackMinCount`/`MaxCount` por índice de pacote).
- Verificações adicionais citadas no changelog 0.97.43 e presentes na arquitetura (não lidas linha a linha, mas com arquivo dedicado): proximidade exigida para abrir janelas de NPC, reparar, dropar itens e confirmar troca (`Trade.cpp`), além de validação do caminho percorrido pelo cliente e do intervalo de ataque normal "em modo observador" (ou seja, o servidor simula/observa a ação antes de aceitar o resultado reportado pelo cliente, em vez de confiar ciegamente nele).

### Identidade do servidor / chave pública (ver também seção B)
Implementada de forma real e completa em `Common/ServerIdentity.cpp/.h` + `Common/SecureChannel.cpp/.h`, não apenas documentada: EdDSA (Monocypher) para assinatura de identidade, X25519 para troca de chave efêmera por sessão, XChaCha20-Poly1305 para o canal autenticado. Rotação de chave sem quebrar clientes existentes via arquivo-gatilho `ServerIdentity.regenerate`. Documentação complementar detalhada em `docs/identidad-del-server.md`, que também expõe a limitação conhecida do modelo "trust on first use" sem chave compilada (não protege contra proxy montado pelo próprio jogador/atacante na primeira conexão).

### Proteção contra exploits conhecidos
O changelog 0.97.42 lista explicitamente exploits históricos corrigidos (texto do próprio README, não verificado linha a linha no diff, mas a existência das classes relacionadas foi confirmada no código atual): duplicação de zen em trade, Chaos Machine sem seu NPC ou com flag 5, caminhar com itens carregados na máquina, e kickar membros de outra guilda. Também: limite de alvos em skills de área corrigido para não ter cap de 10 (afetando Evil Spirit, Triple Shot, Twisting Slash, Rageful Blow, Death Stab, Power Slash, Fire Slash), mantendo o cap de 5 jogadores para ataques de área de monstros. Mobs criados por `/makemob` não deveriam mais poluir listas de alvo por 30 minutos após morrer.

### Validação de pacotes / anti-injeção
- `DataServer/BadSyntax.cpp/.h` — nome sugere filtro de sintaxe maliciosa (não lido linha a linha, mas presente e dedicado); arquivo de dados associado `server/MuServer/MySQL/DataServer/BadSyntax.txt`.
- `Common/SqlFormat.cpp/.h` — camada de formatação tipo-printf que **obriga escaping de strings** (`%s` só é aceito entre aspas simples, texto é escapado via callback) e **rejeita qualquer especificador de formato não suportado** (ex.: `%x`, largura/precisão) como erro fatal da query — projetado deliberadamente para impedir que uma nova chamada de formatação "esqueça" de escapar um valor sem que isso passe desapercebido. É consistente com a frase do changelog 0.97.45 "escaped SQL queries".
- `GameServer/Filter.cpp/.h` + `Data/Util/Filter.txt` — filtro de palavras/conteúdo de chat.
- `GameServer/Blacklist.cpp/.h` + `Data/Util/Blacklist.dat` — lista negra (provavelmente de contas/IPs banidos; não lido em detalhe).
- `GameServer/SerialCheck.cpp/.h` — validação de número de série de pacote (sequência), complementar ao `HackPacketCheck`.
- `Common/AllowableIpList.cpp/.h` — restringe quais IPs podem se conectar aos canais internos do DataServer/JoinServer (listas em `AllowableIpList.txt` de cada serviço).

### Autenticação / contas
- Senhas com bcrypt (`Common/PasswordHash.*`), compatível byte a byte com o hashing do painel web (`bcryptjs`), com migração automática de senhas antigas (texto puro ou MD5 — `JoinServer/MD5.cpp/.h` mantido apenas para compatibilidade de leitura, não para novos hashes).
- `GlobalPassword` (senha mestra que loga em qualquer conta) vem **vazia por padrão** desde uma versão recente — o changelog alerta explicitamente para remover o valor público antigo conhecido (`XwefDastoD`) de instalações herdadas, por ser um valor de conhecimento público.
- Turnstile (CAPTCHA da Cloudflare) integrado no cadastro via painel web (`TURNSTILE_SITE_KEY`/`TURNSTILE_SECRET_KEY` no `.env.example` e `docker-compose.yml`).
- Rate limiting HTTP configurável (`WEB_RATE_LIMIT_PER_MINUTE`, default 600/min por IP), com aviso explícito no README de que sem `TRUST_PROXY=1` detrás de um proxy reverso todo o tráfego aparentaria vir do mesmo IP (risco de rate-limit inútil se mal configurado — vale como nota para o projeto próprio).

---

## Informações Não Confirmadas

As seguintes informações **não puderam ser confirmadas de forma independente** apenas com leitura do repositório, e não devem ser tratadas como fato no projeto MU Classic Evolution:

1. **Proveniência exata do código-base do servidor ("Kayito's sources" / MuEmu 0.97k).** O repositório credita e linka `https://github.com/nicomuratona/MuEmu-0.97k-kayito`, e ignora localmente (`.gitignore`) pastas `MuEmu-0.97k-kayito-master/` e `kayito_ref/` usadas como referência — mas não documenta, dentro deste repositório, se esse código-base é uma reimplementação original, uma derivação de um leak histórico do código oficial da Webzen, ou outra origem. Isso não foi verificado.
2. **Estado exato do código antes das correções de segurança do changelog 0.97.46** (os 4 bugs de "identidade do servidor"). O código lido reflete o estado **já corrigido**; não foi feito diff histórico contra tags anteriores para confirmar o comportamento exato do bug.
3. **Conteúdo de `server/MuServer/MySQL/DB/Procedures.sql`** (stored procedures) não foi lido linha a linha nesta auditoria — apenas confirmada sua existência e obrigatoriedade (o `docker-compose.yml` e seu comentário afirmam que sem ele uma base nova não permite login).
4. **Papel exato da porta `55901/tcp`** exposta no `docker-compose.yml`. O comentário no próprio compose fala de `55601/udp` para o anúncio GameServer/JoinServer → ConnectServer; a relação precisa entre essa porta UDP interna e a porta TCP publicada `55901` não foi confirmada lendo apenas o compose e os headers de socket.
5. **Conteúdo do CI** (`.github/workflows/`) não foi inspecionado em detalhe — apenas citado pelo README (build de 4 combinações de arquitetura/SO, publicação automática de imagens Docker e Release).
6. **`Pterodactyl eggs/*.json`** não foram abertos em detalhe nesta auditoria — apenas confirmada sua existência e nomenclatura (server + web).
7. **Suporte a classes/conteúdo pós-0.97k** (Dark Lord, Summoner, temporadas 0.99+): o roadmap declara isso como trabalho futuro, não implementado no estado atual do código lido.
8. **Status legal real dos assets do MU Online sob a legislação aplicável** (ex.: se a WebZen já tolerou ou agiu contra distribuições similares, se há alguma licença/tolerância tácita no ecossistema de servidores privados de MU): isso é uma questão jurídica de fato que está fora do alcance de uma auditoria de código-fonte e não foi (nem poderia ser) verificada aqui. O que este relatório confirma é apenas **o que o próprio projeto declara sobre si mesmo** (seção "⚠️ Licença e Restrições").
