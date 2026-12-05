# Roadmap — MU Classic Evolution

Este roadmap descreve as etapas planejadas de desenvolvimento, em ordem lógica de dependência. É um documento **vivo**: as etapas futuras podem ser reordenadas ou detalhadas conforme decisões pendentes forem resolvidas (ver [`DECISIONS.md`](DECISIONS.md)).

> As etapas abaixo descrevem *o quê* será feito, não *quando* — não há prazos definidos ainda.

## Etapa 1 — Estruturação Oficial *(concluída)*

- [x] Preparar ambiente de desenvolvimento (Git, .NET SDK 10.0, Godot 4.7.2 Mono).
- [x] Criar estrutura de pastas do projeto.
- [x] Criar documentação inicial (`README.md`, `DECISIONS.md`, `ARCHITECTURE.md`, `ROADMAP.md`, `TECHNICAL_RESEARCH.md`).
- [x] Banco de dados confirmado: PostgreSQL (decisão #20).
- [x] Protocolo de rede especificado (decisão #21, ver Etapa 3 abaixo).

## Etapa 2 — Pesquisa Técnica *(pesquisa inicial concluída)*

- [x] Estudar OpenMU como referência de arquitetura/protocolo de servidor MU.
- [x] Levantar o que é o "MU Linux 97K" e identificar sua natureza (binário fechado, origem incerta).
- [x] Consolidar aprendizados em `Research/TECHNICAL_RESEARCH.md`.
- [x] Resolver a pendência legal sobre "MU Linux 97K" — descartado como fonte (decisão aprovada em `DECISIONS.md` #9).
- [ ] Pesquisa adicional dedicada à lista de classes/evoluções e curva de XP clássica 1–400, usando apenas fontes públicas e legítimas (wikis, guias, vídeos).

## Etapa 3 — Especificação do Protocolo *(concluída)*

> ✅ **Decisão #56 (2026-11-29)**: a decisão #54 (abaixo) foi revertida — o protocolo próprio desta etapa volta a ser o único em uso. A Etapa 10 fica pausada/descontinuada.

- [x] Definir formato de pacotes do protocolo próprio (ver `PROTOCOL.md`).
- [x] Definir transporte (TCP) e versionamento do protocolo.
- [x] Documentar o protocolo (`Documentation/PROTOCOL.md`).
- [x] Biblioteca criptográfica escolhida: BouncyCastle (handshake) + `AesGcm` nativo (decisão #22).
- [ ] Definir lista de opcodes, reconexão de sessão e rate limiting (pendência).

## Etapa 4 — Fundação do Servidor *(concluída)*

- [x] Esqueleto do projeto .NET do servidor em `/Server` (solução + 3 projetos: Host, Network, Persistence) — sem regras de gameplay.
- [x] Camada de rede básica implementando o handshake e a cifra do `PROTOCOL.md` (X25519/Ed25519 via BouncyCastle + AES-256-GCM nativo), testada rodando o servidor (escuta OK na porta 55901).
- [x] Modelo inicial de banco de dados (Account/Character, EF Core + PostgreSQL) com migração inicial gerada.
- [x] Repositório Git inicializado e publicado no GitHub (privado: `bialzinho1-coder/mu-classic-evolution`).
- [x] Vulnerabilidades NU1902/NU1903 em `System.Security.Cryptography.Pkcs`/`.Xml` resolvidas — atualizados de 10.0.0 para 10.0.15 (decisão #59); build sem nenhum aviso.

## Etapa 5 — Fundação do Cliente *(concluída)*

> ✅ **Decisão #56 (2026-11-29)**: a decisão #54 (abaixo) foi revertida — o cliente Godot próprio volta a ser o cliente real do jogo, não uma ferramenta vestigial.

- [x] Esqueleto do projeto Godot (Mono/C#) do cliente em `/Client`.
- [x] Tela de login (`Scenes/Login.tscn`) e seleção de personagem (`Scenes/CharacterSelect.tscn`), com navegação entre as duas.
- [x] Camada de rede do cliente (`ClientSecureChannel`, `ServerConnection`) implementando o lado cliente do handshake do `PROTOCOL.md`.
- [x] **Testado de ponta a ponta contra o servidor real:** handshake ECDH+Ed25519 completo e um pacote AES-256-GCM decifrado com sucesso pelo servidor (log: "opcode=9999, seq=0, 36 bytes decifrados").
- [x] Opcode de login/autenticação real (`LoginRequest`/`LoginResponse`, decisão #26).
- [ ] Pinning de produção da chave pública do servidor (hoje é passada manualmente; persistência de identidade do servidor ainda é pendência).

## Etapa 6 — Sistemas de Personagem *(concluída)*

- [x] Roster de classes definido: 15 classes com nomes/evoluções oficiais do MU Online (ver `CLASSES.md` e decisão #13).
- [x] Curva de progressão de nível 1 a 400 (`CHARACTER_SYSTEMS.md`, decisão #23).
- [x] Atributos base, pontos/nível e fórmulas de HP/MP das 15 classes (decisão #23).
- [x] Requisitos de nível de evolução por classe (decisão #23).
- [x] Habilidades das 16 classes detalhadas e implementadas (decisões #36-#50).
- [x] Ability Gauge decidido (decisão #37).
- [ ] Resolver pendências de pesquisa: evoluções do Alchemist, 2ª evolução do Grow Lancer (ver `DECISIONS.md`).

## Etapa 7 — Mundo e Conteúdo *(concluída)*

- [x] Mapas e cenários: 12 mapas clássicos, nível 1-400 (ver `WORLD_CONTENT.md`, decisão #24).
- [x] Monstros (5 tiers) e economia básica (Zen, drop) definidos.
- [ ] Conexões/portais entre mapas, bosses de mapa — pendentes.

## Etapa 8 — Combate e Sistemas Avançados *(concluída)*

- [x] Sistema de guildas, alianças e guild war definidos (ver `GUILDS.md`, decisão #18).
- [x] Eventos clássicos definidos: Blood Castle, Devil Square, Chaos Castle, Castle Siege (ver `RESET_AND_EVENTS.md`, decisões #15/#17/#19).
- [x] Sistema de combate: fórmulas de ataque/defesa/acerto/crítico/excelente (`COMBAT_AND_ITEMS.md`, decisão #25).
- [x] Itens, equipamentos, upgrade, Excellent e sockets (simplificados) definidos.
- [x] Nomes dos itens de entrada dos eventos resolvidos.
- [ ] Curva de chance de melhoria, valores numéricos de Excellent/sockets, sistema de pet, dano base por arma/classe — pendências de balanceamento fino.

## Etapa 9 — Polimento e Testes

- [x] Testes automatizados da camada de rede (`tests/MuClassicEvolution.Server.Network.Tests`): handshake válido, rejeição de identidade de servidor errada, cifra/decifra nos dois sentidos, detecção de replay e de adulteração de pacote — 9/9 testes passando.
- [x] **Primeira funcionalidade de gameplay real implementada: login.** Opcodes `LoginRequest`/`LoginResponse`, hashing PBKDF2, PostgreSQL 17 instalado localmente, testado de ponta a ponta com sucesso (login válido retorna personagens reais do banco; senha errada é rejeitada). Ver decisão #26.
- [x] **Criação de personagem implementada e testada de ponta a ponta** (decisão #27): sessão autenticada por conexão, validação de nome, limite de 5 personagens por conta, atributos iniciais por classe.
- [x] **Entrar no mundo e movimentação implementados e testados de ponta a ponta** (decisão #28): posição/mapa persistidos, movimento validado por distância, avatar placeholder no cliente (sem assets gráficos — decisão #9).
- [x] **Monstros e combate implementados e testados de ponta a ponta** (decisão #29): CombatFormulas, catálogo de monstros (só Lorencia por ora), dano/crítico/excelente, XP/Zen, level-up automático.
- [x] **Itens e inventário implementados e testados de ponta a ponta** (decisão #30): entidade Item, 5 templates iniciais, equipar/desequipar, drop de item no combate (3% + ~1% Excelente), arma equipada afeta o dano.
- [x] **Guildas implementadas e testadas de ponta a ponta** (decisão #31): criar/convidar/expulsar/sair, permissões de Master, dissolução. Guild Alliance implementada junto com o Castle Siege (decisão #33); Guild War ainda pendente.
- [x] **Eventos clássicos implementados e testados de ponta a ponta** (decisão #32): Blood Castle, Devil Square (com ticket consumível), Chaos Castle (PvP real com eliminação). Castle Siege implementado na decisão #33.
- [x] **Castle Siege implementado e testado de ponta a ponta** (decisão #33): Guild Alliance, inscrição de ataque, PvP de siege, reivindicação do castelo (com checagem de defensores ainda vivos) e pontuação de guilda. Sem UI no cliente ainda, sem janela real de 48h/agendamento semanal, sem bônus de defesa bem-sucedida.
- [x] **Identidade de combate e balanceamento das 8 classes modernas definidos** (decisões #34/#35, Lemuria incluída como 16ª classe): papel tático/arma/mecânica de cada uma, validação do pool de atributos no nível 400.
- [x] **Shield Defense, Velocidade de Ataque e requisito de atributo por item implementados e testados de ponta a ponta** (decisão #35): SD absorve dano antes do HP no Chaos Castle/Castle Siege; cooldown de ataque escalando com AGI em todo combate; 9 itens de exemplo com requisito de atributo validado ao equipar.
- [x] **Catálogo completo de habilidades das 8 classes modernas definido e revisado** (decisões #36/#37): 6 habilidades por classe (48 no total), fórmulas de dano/custo/cooldown/redução em PvP, Ability Gauge decidido, teto de dano por golpe em PvP (40% do HP máximo), números exatos dos 8 Buffs. Design apenas — nenhuma habilidade implementada em código ainda.
- [x] **Catálogo completo de equipamentos das 8 classes modernas definido e retunado** (decisões #38/#39): armas (4 tiers), escudos/asas compartilhados, sets de armadura temáticos por classe; calibração do Endgame ajustada para que o teto de 40% volte a ser rede de segurança, não freio constante.
- [x] **Teto de 40% de dano por golpe em PvP e trava de classe nos sets implementados e testados de ponta a ponta** (decisão #40): corrigido também um gap de código onde Lemuria nunca tinha entrado em `CharacterClass`/`ClassBaseStatsTable`.
- [x] **Dano mínimo-máximo implementado** (decisão #41, revisa a #25): 32 armas das 8 classes modernas em código, multiplicador aleatório final removido em favor da faixa da arma. Testado sem regressão em PvE/Chaos Castle/Castle Siege.
- [x] **Habilidades usáveis em combate PvE e PvP de verdade** (decisões #42-#46): `ManaRegistry`, `SkillCatalog`, cooldown por habilidade, `AbilityGaugeRegistry` e `SkillService` ligados via `UseSkillOnMonsterRequest` e `UseSkillOnPlayerRequest`. Testado de ponta a ponta com valores exatos nos dois lados: PvE (classe errada rejeitada, cooldown bloqueando, AG acumulando/gastando, Mana descontada, caminho mágico ENE×3 confirmado) e PvP no Chaos Castle e no Castle Siege (SD absorvendo, teto de 40% segurando, eliminação, pontuação de guilda, trava de amizade de aliança). Escopo: só tiers Básico/Avançado/Assinatura — AoE, Mobilidade/Controle e Buff ficam pendentes (precisam de sistemas novos).
- [x] **Os 8 Buffs implementados e testados de ponta a ponta** (decisão #47): `ActiveBuffRegistry` (em memória, sem tick loop, sem empilhamento) ligado ao `SkillService` e às fórmulas de combate (`CombatService`/`EventService`/`SiegeService`), sempre antes do pipeline de SD + teto de 40%, que continua soberano. Testado com matemática exata: defesa própria com expiração confirmada, cura instantânea capada no HP máximo, e dano de grupo da Lemuria sem teto em PvE e com o teto de 40% intacto no Castle Siege. Só AoE e Mobilidade/Controle continuam pendentes. Achado pendente: Buffs de acerto/esquiva ainda sem efeito mecânico (falta sistema de acerto/esquiva).
- [x] **As 8 habilidades de Mobilidade/Controle implementadas e testadas de ponta a ponta** (decisão #48): dano 0,5× igual a qualquer outra habilidade, mais CC real (`ActiveControlRegistry`, em memória, sem tick loop) nas 3 que têm um efeito de controle no design — atordoamento (Grow Lancer/Illusion Knight) e lentidão (Alchemist) — com a regra anti-stunlock (1,5s de duração máxima + 3s de imunidade ao mesmo tipo). Testado ao vivo: bloqueio e expiração do atordoamento, recusa do stunlock entre duas habilidades diferentes, retomada depois da imunidade passar, e o aumento exato de cooldown da lentidão. **Deslocamento de posição (teleporte/gap-closer/recuo) explicitamente fora de escopo** — as 8 habilidades causam dano e, quando têm, CC, mas nenhuma de fato move o personagem.
- [x] **As 8 habilidades de AoE implementadas e testadas de ponta a ponta** (decisão #49) — **as 48 habilidades das 8 classes modernas estão todas usáveis em combate agora**, fechando o catálogo completo de `SKILLS_CLASSES_MODERNAS_LVL400.md`. 1 único gasto de Mana/cooldown por uso, dano/SD/teto de 40%/ganho de AG aplicados individualmente por alvo atingido, em PvE (grupo de monstros do mapa) e PvP (Chaos Castle todos-contra-todos; Castle Siege respeitando a trava de aliança). Testado ao vivo: 3 monstros atingidos num único uso com XP/Zen somados, 3 jogadores atingidos simultaneamente no Chaos Castle cada um com seu próprio teto de 40%, e o Castle Siege pulando corretamente o aliado e acertando só o inimigo. **Seleção de alvos simplificada para "todo o grupo"** — sem posição real de monstro ou de personagem, não há uma área de verdade ao redor de um ponto.
- [x] **Revisão final de fase — habilidade de tier Assinatura testada ao vivo em PvP** (fecha a última pendência da decisão #46): acumulado 460 de Ability Gauge via 230 ataques normais; rejeitada corretamente com AG=0 (`"0/456 necessário"`, batendo com os 60% calculados) e bem-sucedida com AG suficiente, com SD/teto de 40% (258 de dano) idênticos aos outros tiers. Nenhum código alterado — só validação. Com isso, todos os números de combate das 8 classes modernas (dano, SD, teto de 40%, AG, cooldowns) já foram confirmados ao vivo em pelo menos um cenário real de cada tier.
- [x] **Catálogo de habilidades das 8 classes clássicas criado e implementado** (decisão #50, `SKILLS_CLASSES_CLASSICAS_LVL400.md`) — Dark Knight, Dark Wizard, Fairy Elf, Magic Gladiator, Dark Lord, Summoner, Rage Fighter e Crusader, as 8 classes do roster de 15 que faltavam. 48 novas habilidades reaproveitando 100% das fórmulas já aprovadas para as modernas (mesmos tiers, multiplicadores, custos, cooldowns) — nenhuma linha de `SkillService` alterada, só dados. Testado ao vivo por amostragem (não exaustivo, já que o mecanismo é o mesmo): Básico/AoE/Buff de dano do Dark Knight com matemática exata, CC confirmado, defesa em grupo da Fairy Elf confirmada; cura própria do Crusader disparou sem erro mas teve a magnitude mascarada pelo Shield Defense do alvo de teste (achado documentado). Dark Lord usa STR nas habilidades, Comando continua só de distribuição de pontos.
- [x] **Sistema de taxa de acerto/esquiva implementado** (decisão #51), fechando a pendência de "Mira Calibrada" (Gun Crusher) e "Máscara da Ilusão" (Illusion Knight) aberta desde a decisão #47: `CombatFormulas.BaseEvasionChance`/`RollsMiss`, só em PvP (monstro não tem AGI no modelo atual). Testado ao vivo com estatística (35 tentativas por rodada, já que é uma chance probabilística): esquiva saltou de 0% para ~30% com o buff de evasão ativo no alvo; erro caiu de ~28,6% para ~11,4% com o buff de acerto ativo em quem ataca — ambos na direção e magnitude esperadas.
- [x] **Catálogo de armas das 8 classes clássicas criado e implementado** (decisão #52, `EQUIPAMENTOS_CLASSES_CLASSICAS_LVL400.md`), fechando a pendência aberta na decisão #50: 32 armas reaproveitando 100% a curva de dano/requisito já aprovada para as modernas (decisão #41) — nenhuma fórmula nova. Testado ao vivo: rejeição por nível/atributo insuficiente, aceite e dano na faixa certa (437/427/448, consistente com 400 de ataque + 35-65 da arma). Escudos/asas/sets completos continuam pendência de design, igual já era para as modernas.
- [x] **Primeira prova de conceito visual no cliente Godot** (decisão #53): o cliente não tinha nenhuma renderização 3D até aqui (só UI de depuração 2D, avatar era um `ColorRect` amarelo). Modelo 3D autoral do Dark Knight construído à mão no Blender (sem geradores de IA disponíveis na conta), exportado como `.glb` e importado em `World.tscn` dentro de um `SubViewport` com câmera/luzes próprias, ao lado da UI de depuração existente. Verificado de ponta a ponta: Godot headless confirmou a importação sem erro, um script confirmou que a cena carrega/instancia sem erro, e uma execução real do projeto (renderização Vulkan de verdade) capturou e salvou a textura do viewport, confirmando visualmente a silhueta do cavaleiro. **Escopo: 1 de 16 classes, sem animação, sem integração com o avatar real do mundo** — primeiro passo da fundação visual, não o cliente completo. Antes de começar, confirmado com o usuário que "fiel ao original" é estilo autoral inspirado no clássico, não extração de assets comerciais (reforça a trava da decisão #9).
- [x] **Pipeline de produção de arte 3D validado — Dark Knight com rig e 4 animações** (decisão #57, substitui o modelo estático da #53): geração completa via Tripo (personagem + set de armadura numa só geração), rig e skinning manuais no Blender (segmentação/rig automáticos da Tripo indisponíveis na sessão), 4 animações por keyframe (Idle/Attack/Hit/Death). Verificado de ponta a ponta até o render Vulkan real dentro do `World.tscn`. **Pendência**: pipeline só validado numa classe — ainda não repetido para confirmar reprodutibilidade nas outras 14.
- [x] **Movimentação real do avatar 3D implementada** (decisão #58): o Dark Knight anda de verdade na vitrine (`SubViewport`) seguindo `GameSession.PositionX/Y`, mesma fonte do `MoveRequest`; chão e câmera de acompanhamento adicionados; 5ª animação "Walk" criada no mesmo rig (sem custo de crédito); loop de animação (Idle/Walk) vs. tocar uma vez (Attack/Hit/Death → volta pro Idle) corrigido explicitamente em código, achado só percebido testando de verdade. **Pendência**: continua sendo a vitrine pequena de teste, não uma cena de mundo aberto com terreno real para os 12 mapas.
- [x] **Testes automatizados de gameplay** (decisão #59): projeto `MuClassicEvolution.Server.Gameplay.Tests` cobrindo fórmulas de combate, Shield Defense, teto de 40% em PvP, cooldowns, coerência dos catálogos (classes, habilidades, efeitos, armas) e os registros de Mana/AG/controle.
- [x] **Pontos de atributo ao subir de nível** (decisão #59): pontos livres por nível (5, ou 7 para MG/DL), distribuição pelo jogador via opcodes 1120-1123, crédito retroativo para personagens existentes, painel simples no cliente. Testado ao vivo contra servidor e banco reais.
- [x] **Primeira versão jogável** (decisão #60): herói da Tripo com rosto, rig Mixamo, 5 animações, armadura em 5 peças e espada; Lorencia murada (120×120 m); `Game.tscn` com clique-pra-andar com navegação, câmera estilo MU, monstros clicáveis, HUD; movimento e ataque sincronizados com o servidor. Testado offline e online contra servidor e banco reais.
- [x] **Capacete removível** (decisão #61): peça presa ao osso da cabeça, tecla H / botão no HUD.
- [x] **Plano de criação em 8 eras** (`PLANO_DE_CRIACAO.md`) e **Era 1 — HUD de jogo** (decisão #62): esferas de HP/MP por shader, barras de AG/SD/XP, barra de atalhos 1-0, alvo no topo, caixa de mensagens, janelas arrastáveis de Personagem (C, com distribuição de pontos pelo servidor) e Inventário (V/I, moldura com 12 espaços e grade 8×8). Servidor passou a mandar HP/MP/AG na ficha. Testado offline e online.
- [x] **Era 2 — Inventário estilo MU** (decisão #63): mochila 8×8 com tamanho por item validada no servidor, ícones renderizados no Blender, pegar/soltar com o mouse, equipar com troca, dicas com requisitos, itens no chão (drop de monstro e largados pelo jogador) com reserva de 15 s, kit inicial, elmo/espada do modelo seguindo o equipamento. Testado offline e online.
- [ ] Pendências da Era 2: armadura/luvas/botas trocando no modelo 3D (precisa do corpo "sem armadura"); ícones próprios pra arcos, cajados e orbes (hoje usam o da espada); outros jogadores vendo os itens no chão (Era 6).
- [x] **Era 3 — Personagem vivo** (decisão #64): HP do personagem no servidor, monstros revidam (com esquiva por AGI), regeneração de HP/MP, morte e renascimento na praça de Lorencia. Conta de teste "novato" com personagem nível 1. Testado offline e online.
- [ ] Pendências da Era 3: ~~perda de XP/Zen ao morrer~~ ✅ (#94); revide em habilidade de área; ponto de renascimento por cidade (quando Noria/Devias chegarem).
- [x] **Era 4a — Monstros vivos** (decisão #65): posição e comportamento no servidor (passear, enxergar, perseguir, atacar, desistir, renascer), 8 monstros em Lorencia, alcance conferido nos golpes, mesmo comportamento no modo offline. Testado offline e online.
- [x] **Era 4b — Habilidades na barra 1–0** (decisão #66): as 6 da classe nos atalhos, custos/recarga/requisitos iguais ao servidor, ícones do Dark Knight renderizados no Blender, efeitos visuais, alvo automático e aproximação; correção da recarga consumida em pedido recusado; personagem de teste nível 380. Testado offline e online.
- [ ] Pendências da Era 4b: Investida atordoar o monstro; ícones das habilidades das outras classes.
- [x] **Era 4c — Modelos 3D dos monstros** (decisão #67): Bull Fighter, Hound e Spider (Tripo + Blender) seguindo o design dos originais do MU em estilo próprio, animados (Bull e Hound com parado/andar/golpe/queda; Spider com andar da Tripo e ataque/morte por código), monstros mantendo distância entre si. Testado offline e online. **Era 4 concluída.**
- [ ] Pendências da Era 4: monstros conhecerem as paredes (malha de navegação no servidor); animações de ataque/morte de verdade pra Spider.
- [x] **Era 5a — Lojas e consumíveis** (decisão #68): Hanzo (ferreiro) e Lumen (poções e pergaminho) com modelo 3D seguindo os NPCs originais, comprar/vender validado no servidor (vender soltando o item na loja), pilhas de até 20, poções em Q/W e botão direito, Pergaminho de Retorno. Testado offline e online.
- [ ] Pendências da Era 5a: ~~Hanzo consertar itens~~ ✅ (#89); cura de poção vista online (só em teste de unidade até agora).
- [x] **Era 5b — Baú da conta** (decisão #69): Guardião do Baú (guarda de armadura) ao lado da Lumen, grade 8×15 e Zen compartilhados pela conta, guardar de graça e retirar com taxa pelo nível, arrastar entre mochila e baú. Testado offline e online com dois personagens da mesma conta.
- [ ] Pendências da Era 5b: ~~senha do baú~~ ✅ (#110); ~~juntar pilhas ao guardar~~ ✅ (#110); expansão do baú.
- [x] **Era 5c — Joias de Bless/Soul** (decisão #70): Joia da Bênção e Joia da Alma caem dos monstros (0,5% / 0,25%); pegar a joia e soltar no equipamento da mochila; Bênção +1..+6 sempre; Alma +7..+9 50%; errar zera pra +0 (o +10..+15 passou pra máquina do Caos na decisão #71). Testado offline e online.
- [x] Pendências da Era 5c: ~~Joia da Vida~~ ✅ (#90); ~~sorte do item na chance da Alma~~ ✅ (#90).
- [x] **Era 5d — Máquina do Caos** (decisão #71): Chaos Goblin em Noria (aparece com o mapa, Era 6); +10 a +15 (60% → 35%, falha destrói o item), Arma do Caos, Asas nível 1 e Convite do Devil Square; Joia do Caos, Olho e Chave do Diabo caem dos monstros. Testado offline e online.
- [ ] Pendências da Era 5d: modelo e posição do Chaos Goblin em Noria; ~~sorte do item~~ ✅ (#90); Magic Gladiator nas receitas; modelos das Armas do Caos e Asas no herói; Dinorant (Era 16); ~~frutas~~ ✅ (#110); ~~capa~~ ✅ (#92); revisar custos em Zen.
- [x] **Era 6a — Ver os outros jogadores** (decisão #72): jogadores no mesmo mapa e a até 36 m aparecem com modelo, nome, classe e nível, andando, caindo e renascendo; vêm na mesma consulta dos monstros. Testado com dois jogos abertos ao mesmo tempo.
- [ ] Pendências da Era 6a: modelo por classe (Era 7); equipamento/elmo dos outros; clicar no outro jogador; animar ataque dos outros; sumir na hora ao desconectar.
- [x] **Era 6b — Chat** (decisão #73): Enter abre/manda; fala normal pra quem está perto com balão em cima da cabeça; /w Nome texto (sussurro em qualquer mapa); @texto (guilda); 60 letras e anti-spam. Testado com dois jogos abertos.
- [ ] Pendências da Era 6b: chat de party (6c); histórico e abas; bloqueados; filtro de palavrões; anúncios do sistema.
- [x] **Era 6c — Party** (decisão #74): até 5, convite pelo clique no jogador ou /party Nome (Aceitar/Recusar, 15 s), líder, sair/expulsar, lista com HP no canto, XP dividida pelo nível com +5% por membro (vivos, mesmo mapa, até 36 m), chat ~. Testado com dois jogos abertos.
- [ ] Pendências da Era 6c: bônus de party do original (classes diferentes); party em eventos; membros no minimapa; convite exigir estar perto.
- [x] **Era 6d — Minimapa e mapa grande** (decisão #75): minimapa no canto com nome do mapa e coordenadas; Tab/M abre o mapa inteiro; pontos de você, party (mesmo longe), jogadores, monstros e NPCs; imagem tirada de cima do próprio cenário. Testado offline e online com dois jogos.
- [ ] Pendências da Era 6d: foto de Noria/Devias; clicar no mapa pra andar; zoom do minimapa; portais no mapa.
- [x] **Era 6e — Noria** (decisão #76): vila élfica na floresta (cenário próprio com a grande árvore, casas, cerca, riacho), Chaos Goblin com a máquina, Elf Lala, Eo e Guardião do Baú, Goblins, Chain Scorpions e Beetle Monsters em volta, renascer na praça de Noria, foto do minimapa. Testado offline e online.
- [ ] Pendências da Era 6e: outros monstros de Noria; ataque/morte do escorpião e do besouro; nível 10 pra entrar; Charon.
- [x] **Era 6f — Devias e viagem entre mapas** (decisão #77): portões nas estradas (Lorencia norte ↔ Devias, Lorencia leste ↔ Noria), /move Nome por 2.000 Zen, nível 10 pra Noria e Devias; Devias com cenário de neve próprio, Caren, Worms, Ice Monsters e Hommerds. Testado offline e online com dois jogos.
- [ ] Pendências da Era 6f: outros monstros e NPCs de Devias (Ice Queen); outros portões; janela de teleporte.
- [x] **Era 6 concluída** (decisões #72–#77).
- [x] **Era 7a — Dark Wizard e Fairy Elf** (decisão #78): modelos próprios (cajado com caveira, arco curto), kit inicial por classe, a elfa nasce em Noria, arco atira de longe e gasta flechas (pilha de 100 na mão esquerda), flechas à venda com Hanzo e Eo. Testado offline e online.
- [ ] Pendências da Era 7a: sets de armadura por classe/tier; outras classes. (Flechas nas habilidades e a maga Pasi entraram na 7b.)
- [x] **Era 7b — Mago e elfa jogando como no original** (decisão #79): magias aprendidas com pergaminhos (Pasi, Lorencia) e habilidades da elfa com orbes (Elf Lala); o mago nasce com a Bola de Energia; tiros da elfa gastam flecha; efeitos próprios de cada magia/tiro e animação de lançar magia. Testado offline e online.
- [x] **Era 7c — Sets de armadura por classe** (decisão #80): Couro/Bronze/Escamas, Pad/Osso/Esfinge, Vinha/Seda/Vento, 5 peças cada, roupa trocando peça por peça; kit inicial com o set da classe. Testado online.
- [ ] Pendências da Era 7c: emendas entre peças de sets diferentes; equipamento dos outros jogadores; sets mais altos.
- [x] **Era 7d — Magic Gladiator e Dark Lord** (decisão #81): liberados com nível 220/250 na conta, modelos e sets próprios (MG sem elmo), espada e cetro iniciais. Testado online e offline.
- [x] **Mecânicas das classes e Dark Lord completo** (decisão #82): ficha certa pra todas as classes (pontos por nível, atributos iniciais, Comando); DL com Corvo Sombrio (ataca sozinho, modos na tecla R), Cavalo Sombrio (velocidade, defesa, Terremoto), Treinador (cria e cura pets), pergaminhos, Convocar e buffs de party pelo Comando, guilda maior pelo Comando. Testado online com dois clientes.
- [x] **Era 8a — Fórmulas do original por classe** (decisão #83): HP, MP, dano, defesa, esquiva e velocidade com o peso de cada classe (mago pela Energia, elfa com arco pela Agilidade, MG e DL somando Força e Energia); o DK ficou igual. Testado online.
- [x] **Era 8b — Mago e elfa com as habilidades do original** (decisão #84): 10 magias do mago (Teleporte, Gelo, Chama, Tornado, Espírito Maligno, Fogo Infernal, Barreira de Alma…), cura e buffs da elfa em outros jogadores, Tiro Triplo, Penetração e Flecha de Gelo; golpes em área, em linha e em leque; monstro lento/congelado. Testado online com dois clientes.
- [x] **Era 8c — Dark Knight e Magic Gladiator como no original** (decisão #85): golpes que vêm com a arma, orbes do Hanzo (Golpe Giratório, Fortaleza Maior, Golpe Mortal, Golpe Furioso, Golpe Flamejante), golpe = físico × 2, o MG usando magias do mago e golpes do DK. Testado online.
- [x] **Era 8d — Invocações da elfa** (decisão #86): 6 orbes do original (Goblin a Bali), atalho "Invocar" que chama a mais forte, a invocação segue e defende a elfa, os monstros revidam, as mortes dão XP/Zen/drop pra elfa. Testado online.
- [x] **Era 8e — Missões de classe e Combo** (decisão #87): Sebina (Devias) e Marlon (Lorencia) com as 4 missões do original, 2ª classe (Blade Knight, Soul Master, Muse Elf), Status de Herói (+1 ponto por nível depois do 220), Flecha Infinita da Muse Elf e o Combo do Blade Knight. Testado online.
- [x] **Era 9a — Padrão visual e ícones das habilidades** (decisão #88): padrão semirrealista como o DK e sets inspirados no original; os 35 ícones das 5 classes num estilo só. Conferido no jogo.
- [ ] **Plano de mecânicas** (escolha do usuário em 2026-12-01: terminar toda a jogabilidade antes do visual; personagens, sets e animação ficam pro fim do projeto). Ordem:
  - [x] Era 10 — Itens completos: ~~durabilidade e conserto~~ ✅ (decisão #89); ~~Sorte e Joia da Vida~~ ✅ (#90); ~~efeitos das opções Excelentes~~ ✅ (#91); ~~asas e escudos com efeito~~ ✅ (#92); ~~itens Ancient (sets com bônus)~~ ✅ (#93).
  - [x] Era 11 — Morte e PK: perda de XP/Zen ao morrer, PK fora de evento (assassino), legítima defesa ✅ (decisão #94).
  - [x] Era 12 — ~~Troca entre jogadores~~ ✅ (decisão #95); ~~loja pessoal~~ ✅ (#96).
  - [x] Era 13 — ~~Guilda no jogo (criar, emblema, membros, convite)~~ ✅ (decisão #97); ~~guerra de guildas~~ ✅ (#98); ~~lista de amigos e correio~~ ✅ (#99).
  - [x] Era 14 — Eventos no jogo, como no original e em horário fixo: ~~Blood Castle~~ ✅ (decisão #100); ~~Devil Square~~ ✅ (#101); ~~Chaos Castle~~ ✅ (#102); ~~Castle Siege~~ ✅ (#103); ~~o dono do castelo~~ ✅ (#104).
  - [ ] Reconstrução 3D de Lorencia sobre a planta do original (decisão #139, `Documentation/Lorencia/`): ~~planejamento e planta~~ ✅ (#139); ~~bloqueio em volumes e linha de base, fora do jogo~~ ✅ (#140); ~~o entorno da cidade: fosso com água e pontes de pedra~~ ✅ (#141); ~~uso do Tripo autorizado~~ ✅ (#142); ~~padrão de criação de arte e pedidos de arte do piloto~~ ✅ (#143); ~~primeiro lote do piloto: loja, fonte e ponte da imagem até a câmera do jogo, fora do jogo~~ ✅ (#144); ~~três árvores geradas e distribuídas pelo mapa, fora do jogo~~ ✅ (#145); aprovação das seis peças pelo Diretor, copa que cobre o herói, versão leve das árvores, colisão e limpeza das peças; chave de cenário e passeio no jogo, folha de estilo, piloto de quatro assets, cidade em lotes e promoção, cada um com a aprovação do Diretor
  - [x] Painel de controle permanente: `PROJECT_STATUS.md` com o estado real de cada sistema, problemas e continuidade, conferido contra o repositório por script; `/mu-retomar` no começo da sessão e `/mu-encerrar` no fim (não muda o jogo) — decisão #138
  - [x] Central de comando: `/mu <pedido>` como entrada única, Game Director na sessão principal escolhendo e acionando os especialistas, formatos de abertura e de entrega, e teste controlado com o plano do inventário (não muda o jogo; nada do inventário foi implementado) — decisão #137
  - [x] Governança: hierarquia Diretor → Game Director → Especialistas, decisões em três categorias (estratégica, técnica, operacional), registro `DEC` por decisão estratégica e relatório de gestão (não muda o jogo) — decisão #136
  - [x] Equipe de agentes e fluxo de trabalho: `CLAUDE.md`, 6 especialistas, 10 skills, fluxo de 8 fases, mapa do código e índice de decisões; documentos desatualizados corrigidos (não muda o jogo) — decisão #135
  - [x] Conta, criar personagem e progresso salvo: o jogo abre na tela de entrada (criar conta, criar personagem com nome e classe, escolher personagem), liga o servidor sozinho e tudo que o herói fizer fica salvo; `Jogar.bat` abre com dois cliques — decisão #134
  - [x] Itens no chão sem colisão: o herói passa por cima deles (o clique continua pegando) e, travado em qualquer obstáculo, para em vez de correr no lugar ✅ (#133).
  - [x] Fim dos deslizes: herói não escorrega no golpe nem é empurrado parado; monstros andam no lugar certo, batem com o golpe inteiro e aparecem aos poucos ✅ (#132).
  - [x] Dark Knight com os movimentos do vídeo de referência: braços em "A" e arma apontando pro chão no parado e no andar, golpe com braço esticado que segura a pose no fim, corrida inclinada ✅ (#131).
  - [x] Dark Knight com corpo de gente: pernas esticadas em pé, mão fechada no cabo da espada, câmera que desce até o rosto ao aproximar ✅ (#130).
  - [x] Dark Knight de olhar erguido e pés firmes: cabeça a 3° do horizonte, corrida menos inclinada, pés travados no chão nos golpes (passo limpo só quando o golpe pede) ✅ (#129).
  - [x] Dark Knight em pé como no MU: parado, andar e correr eretos, golpes saindo e voltando da pose em pé, espada sem o cabo extra ✅ (#128).
  - [x] Dark Knight novo do zero: corpo sem armadura em cinco regiões, set de Bronze em cinco peças independentes e cena de demonstração ✅ (#127).
  - [x] Animações dos heróis no ritmo do MU: golpes curtos que se alternam, um golpe por habilidade, velocidade pelo intervalo do ataque e dano no impacto ✅ (#126).
  - [x] Budge Dragon com ataque (bote batendo as asas) e queda (tomba de lado e despenca) animados ✅ (#125).
  - [x] Anda na cidade (2,2 m/s) e corre fora (4,5 m/s), com o ritmo das animações acertado pela velocidade ✅ (#124).
  - [x] Animações do Mixamo nos cinco heróis (parado, corrida, golpe por classe, magia, tiro de arco, reação e queda) e o herói correndo ✅ (#123).
  - [x] Pose das armas do Lich, do Guarda e do Giant corrigida em todas as animações, e as cores novas de Lorencia no cenário e no minimapa ✅ (#122).
  - [x] Acabamento de Lorencia: texturas próprias (grama, terra, calçamento, muralha, rocha, telhas, madeira, reboco) e a praça menos clara ✅ (#121).
  - [x] Modelos 3D dos monstros de Lorencia (Lich, Skeleton Warrior, Giant, Budge Dragon voando, Elite Bull Fighter e o Guarda da Cidade) ✅ (#120).
  - [x] Cenário 3D de Lorencia em tamanho real (cidade murada, praça, casas, florestas, cemitério e a cripta do Dungeon), paredes e minimapa ✅ (#119).
  - [x] Lorencia no tamanho e na disposição do original: cidade, NPCs, guardas, saídas e os 290 monstros ✅ (#118).
  - [x] Tamanho de mapa por mapa (base pros mapas do tamanho do original) e câmera diagonal ✅ (#117).
  - [x] Câmera de ângulo fixo e movimento sem trancos ✅ (#116); animações (corrida, golpes) depois, com o usuário.
  - [x] Invasões dourada e do Dragão Vermelho, Caixas da Sorte e de Kundun e o Golden Archer ✅ (#115).
  - [x] Anéis e colares do original (resistências), poções grandes, Antídoto e Cerveja ✅ (#114).
  - [x] Magias do mago que faltavam, veneno do original e a barra escolhida pelo jogador ✅ (#113).
  - [x] Curva de XP, XP por monstro e a ficha dos monstros do original, com ataques à distância e gelo ✅ (#112).
  - [x] Bloqueados, anúncios, party de perto, aviso de amigo, hostilidade entre alianças e limpeza dos eventos antigos ✅ (#111).
  - [x] Frutas de atributo, senha do baú, pilhas no baú e trava da troca ✅ (#110).
  - [x] Taxa de ataque/defesa do original e monstros que respeitam paredes ✅ (#109).
  - [x] Guardas da cidade, set party e 2ª classe visível ✅ (#108).
  - [x] Habilidades e bônus que faltavam ✅ (#107): opção Skill, Empalar, Defesa, duas mãos, Ancient e asas.
  - [x] PvP com tudo o que vale contra monstro ✅ (#106): defesa e Barreira, Gelo, área com Ctrl, invocação e desgaste.
  - [x] SD e AG como no original ✅ (#105): SD em todo PvP, AG pela classe com recarga e o custo de AG das habilidades.
  - [ ] Era 15 — Mapas novos (Dungeon, Lost Tower, Atlans, Tarkan, Icarus) com monstros, chefes e invasões.
  - [ ] Era 16 — Pets e montarias: Anjo Guardião, Diabinho, Uniria e Dinorant.
  - [ ] Depois: Era 7e (Summoner e Rage Fighter), classes modernas, e o visual (heróis e sets no padrão da decisão #88, armas, efeitos, animações).
- [ ] Próximos passos da versão jogável: escudo; ligar capacete/armas ao inventário do servidor; conjunto "sem armadura" para as peças; modelos dos monstros; monstros que revidam (servidor); texturas no cenário; animação de golpe específica de espada.
- [ ] Balanceamento fino com jogadores reais: os sistemas já estão todos implementados, mas os números (AG, teto de 40%, dano das armas) só foram validados com personagens de teste, nunca em PvP real entre várias pessoas.
- [ ] Testes de integração ponta a ponta automatizados (cliente ↔ servidor ↔ banco) — hoje a validação de ponta a ponta é feita manualmente a cada decisão.

## Etapa 10 — Compatibilidade com o Cliente Oficial *(⛔ pausada/descontinuada — decisão #56)*

> **Decisão #56 (2026-11-29)**: revertida. O usuário reconsiderou e voltou ao caminho 100% autoral (cliente e protocolo próprios, Etapas 3/5 restauradas) em vez de perseguir compatibilidade com o cliente oficial da Webzen. Esta etapa fica registrada como histórico do que foi pesquisado/implementado, sem trabalho futuro planejado aqui. Texto original abaixo, preservado:
>
> Pivot de arquitetura: revisa as Etapas 3 e 5. O projeto deixa de mirar um cliente próprio com visual autoral e passa a mirar compatibilidade com o **cliente oficial do MU Online** (instalado pelo jogador via canais legítimos da Webzen, `muonline.webzen.com`) — modelo clássico de servidor privado. Contexto: um segundo pedido de extração/download de assets 3D originais foi recusado (mesmo motivo da decisão #9); a alternativa combinada com o usuário foi esta. Confirmado com o usuário que o MU Online está **ativo e monetizado em 2026** (não um jogo abandonado) — risco de coibição maior que o normalmente associado a "servidor privado tolerado"; usuário aceitou o risco.

- [x] Pesquisa de leitura no OpenMU (licença MIT) sobre o formato de pacote e a criptografia da era 0.75-0.97 (97d/99i): cabeçalhos `0xC1`-`0xC4`, SimpleModulus "novo" (8→11 bytes, com as chaves padrão documentadas) + Xor32, sem PacketTwister (só entra na Season 7+). Detalhes completos em [`ORIGINAL_PROTOCOL_075.md`](ReverseEngineering/ORIGINAL_PROTOCOL_075.md).
- [x] Conjunto mínimo de pacotes mapeado: `Login075`, `LoginResponse`, `CharacterList075` (incluindo o campo "Aparência" de 9 bytes), `SelectCharacter`, `MapChanged075`.
- [x] **Camada de criptografia/cabeçalho implementada e testada** (decisão #55): `Server.Network/Original/` (`SimpleModulusKeys`, `SimpleModulusCryptor`, `Xor32Cryptor`, `ClassicPacketHeader`), 36/36 testes passando, incluindo ida-e-volta com os pares de chave documentados cruzados entre as duas direções. **Achado real**: a pesquisa original dizia que o Xor32 era "a mesma fórmula nos dois sentidos" — um teste pegou que isso estava impreciso; o que inverte é a direção de processamento (cifrar do início pro fim, decifrar do fim pro início), não só a fórmula. Corrigido e documentado em `ORIGINAL_PROTOCOL_075.md`.
- [ ] Os pacotes de fato (`Login075`, `CharacterList075`, `SelectCharacter`, `MapChanged075`) e a fiação com `GameTcpListener`/serviços existentes ainda não foram implementados — só a camada de criptografia/cabeçalho que os carrega.
- [ ] Fan-out completo de pacotes de "entrar no mundo" (além do `MapChanged075`) ainda não mapeado — inventário, atributos, objetos/jogadores próximos.
- [ ] Todos os opcodes de gameplay real no formato original (movimento, combate, habilidades, guildas, eventos, Castle Siege) — cada um precisa da mesma pesquisa dedicada já feita para login/lista/entrar no mundo.
- [ ] Usuário ainda não tem um cliente oficial instalado — nenhum teste de compatibilidade real é possível ainda, só consistência interna da nossa própria implementação da cifra.
- [ ] Decisão em aberto: o que fazer com o cliente Godot próprio (Etapas 5/9) — manter como ferramenta interna/debug ou descontinuar.

---

*Etapas 7–9 são provisórias e serão detalhadas conforme o projeto avança — não representam decisões aprovadas de escopo, apenas uma sequência lógica esperada para um MMORPG deste tipo.*
