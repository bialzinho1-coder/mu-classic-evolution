# Decisões Técnicas — MU Classic Evolution

Este documento registra as decisões técnicas do projeto. Ele existe para evitar retrabalho e discussões repetidas: toda decisão relevante deve estar aqui, com seu status atual.

Legenda de status: ✅ Aprovado · 🟡 Proposto (em avaliação) · ⬜ Pendente (ainda não decidido)

## Decisões Aprovadas

| # | Decisão | Status |
|---|---|---|
| 1 | Cliente próprio desenvolvido em **Godot 4.x**. | ✅ Aprovado |
| 2 | Servidor independente desenvolvido em **C#/.NET**. | ✅ Aprovado |
| 3 | Comunicação cliente-servidor via **protocolo próprio** (não reaproveitado de outro projeto). | ✅ Aprovado |
| 4 | Referência de design e balanceamento: **MU clássico 97d/99i**. | ✅ Aprovado |
| 5 | Progressão de nível de **1 a 400**. | ✅ Aprovado |
| 6 | ~~16 classes planejadas~~ → **15 classes** planejadas no total (revisado — ver decisão #13). | ✅ Aprovado (revisado) |
| 7 | Sistema de **evoluções clássicas** (sem Master Level). | ✅ Aprovado |
| 8 | **Sem Master Level** — o sistema de Master Level do MU moderno não será implementado. | ✅ Aprovado |
| 9 | ~~"MU Linux 97K" descartado como fonte — não será baixado, executado ou usado em nenhuma etapa.~~ **REVISADA em 2026-11-27** (ver histórico): o usuário clonou o repositório oficial `EmanuelCatania/Mu-Linux-97k`, que tem **licença MIT declarada** e **código-fonte real disponível** (`server/Source/`) — não são só binários fechados como se presumia na pesquisa original. **Porém**, o próprio README do projeto afirma que o cliente é "rebuilt from the original binary", o que deixa a origem/legalidade da base ainda incerta — uma licença só é válida se quem a concede detém o direito sobre o conteúdo. **Decisão atual:** autorizado o uso como referência de **leitura** (arquitetura/gameplay) na Fase de Engenharia Reversa, **sem copiar código para o projeto principal** e **sem usar/distribuir assets proprietários**. O risco legal residual deve ser destacado em qualquer documento que referencie este repositório. **Atualização 2026-11-27 (auditoria concluída):** confirmado — não é mais suspeita, é fato documentado — que `client/README.en.md` do próprio repositório admite por escrito que os assets em `bin/Client/Data/` (~498 MB: texturas, modelos, mapas, nomes de monstros/NPCs) são copyright da WebZen Inc. e **não** cobertos pela licença MIT, mas o autor os redistribui mesmo assim. **Regra reforçada: NENHUM asset do Mu-Linux será usado, referenciado ou copiado em qualquer forma — nem mesmo como inspiração visual direta.** Apenas arquitetura/código/protocolo do servidor (origem ainda não confirmada, creditada a "Kayito's sources") seguem como referência de leitura. | ✅ Aprovado (revisada) |
| 10 | ~~Base das 16 classes: apenas as 3 clássicas + 13 criações próprias, sem copiar o roster moderno.~~ **SUPERADA pela decisão #13** — o usuário decidiu seguir o modelo oficial do jogo original em vez de classes inventadas. | ⛔ Superada |
| 11 | **Estrutura de evolução:** 2 evoluções por classe (3 estágios no total: base → 1ª evolução → 2ª evolução), igual à era clássica 97d/99i, sem Master Level (reforça decisão #8). **Exceção:** Magic Gladiator e Grow Lancer têm só 1 evolução confirmada oficialmente, e ficam assim mesmo (fidelidade ao original, ver decisão #13) — não inventamos uma 2ª evolução só para uniformizar. | ✅ Aprovado (com exceção documentada) |
| 12 | **Nomes de evolução das 3 classes clássicas** (mantendo fidelidade à referência 97d/99i, decisão #4): Dark Knight → Blade Knight → Blade Master; Dark Wizard → Soul Master → Grand Master; Fairy Elf → Muse Elf → High Elf. | ✅ Aprovado |
| 13 | **Roster final de classes = nomes e evoluções OFICIAIS do MU Online** (não classes originais inventadas), verificados via pesquisa pública e detalhados em [`CLASSES.md`](CLASSES.md). Total: **15 classes** (não 16 — a suposta 16ª, "Mage"/"Arch Mage", não existe em nenhuma fonte confiável encontrada). `CLASSES_DRAFT.md` (as 13 classes originais) foi descartado. | ✅ Aprovado |
| 14 | ~~Sistema de Reset incluído.~~ **REVERTIDA em 2026-11-27** — o usuário decidiu que **não haverá sistema de Reset**. O nível 400 é o teto definitivo e final de progressão do personagem (reforça decisão #5). | ⛔ Revertida |
| 15 | **Eventos clássicos incluídos:** Blood Castle, Devil Square, Chaos Castle e Castle Siege. Detalhes de implementação de cada um ainda não definidos. | ✅ Aprovado |
| 16 | ~~Parâmetros do sistema de Reset aprovados.~~ **SEM EFEITO** — decisão #14 (base) foi revertida; não há sistema de Reset no projeto. | ⛔ Sem efeito (base revertida) |
| 17 | **Parâmetros dos 4 eventos clássicos aprovados** (Blood Castle, Devil Square, Chaos Castle, Castle Siege — tipo, duração, entrada, recompensas). Detalhes em [`RESET_AND_EVENTS.md`](RESET_AND_EVENTS.md). Castle Siege depende de um sistema de guildas ainda não projetado. | ✅ Aprovado |
| 18 | **Sistema de guildas aprovado**: criação (nível 100+, NPC, 1M Zen), hierarquia Guild Master/Membro, limite 100 membros, Guild Alliance (até 4 guildas, para o Castle Siege), Guild War (60 min, sem penalidade de PK, cooldown 24h). Detalhes em [`GUILDS.md`](GUILDS.md). | ✅ Aprovado |
| 19 | **Pontuação de guilda e inscrição de alianças para o Castle Siege aprovadas**: pontos por vitória (+100)/defesa (+50)/abate (+10)/derrota (+0); inscrição de ataque em janela de 48h antes do siege, até 4 alianças atacantes; defesa automática para a aliança dona. Detalhes em [`RESET_AND_EVENTS.md`](RESET_AND_EVENTS.md). | ✅ Aprovado |
| 20 | **PostgreSQL confirmado como banco de dados definitivo** do projeto (substitui o status "proposto"). | ✅ Aprovado |
| 21 | **Especificação do protocolo de rede aprovada** (Etapa 3): TCP; handshake ECDH (X25519) + assinatura do servidor (Ed25519) com chave pública fixada no cliente; sessão derivada via HKDF; pacotes cifrados com AEAD e nonce implícito por sequência; sem copiar formato do OpenMU/Mu-Linux. Detalhes em [`PROTOCOL.md`](PROTOCOL.md). | ✅ Aprovado |
| 22 | **Biblioteca criptográfica definida**: `BouncyCastle.Cryptography` para o handshake (X25519/Ed25519, sem suporte nativo no .NET); `AesGcm` nativo do .NET para a AEAD de tráfego contínuo (troca XChaCha20-Poly1305 por AES-256-GCM, que é nativo). | ✅ Aprovado |
| 23 | **Sistemas de personagem aprovados** (Etapa 6): curva de XP 1-400 (`500×L²+1000×L`), atributo Comando só para Dark Lord, atributos base/pontos por nível das 15 classes, fórmulas de HP/MP, requisitos de nível de evolução. Design próprio, não dados históricos verificados. Detalhes em [`CHARACTER_SYSTEMS.md`](CHARACTER_SYSTEMS.md). | ✅ Aprovado |
| 24 | **Mundo e conteúdo aprovados** (Etapa 7): 12 mapas clássicos (Lorencia a Swamp of Calmness, nível 1-400), monstros em 5 tiers, fórmulas de HP/XP de monstro, economia básica (Zen, drop). Nomes clássicos do MU, mesmo padrão das classes (decisão #13) — sem assets do Mu-Linux. Detalhes em [`WORLD_CONTENT.md`](WORLD_CONTENT.md). | ✅ Aprovado |
| 25 | **Combate e itens aprovados** (Etapa 8): fórmulas de ataque/defesa/acerto/crítico/excelente, 12 slots de equipamento, upgrade +0/+15, itens Excellent (2 opções), sockets simplificados, itens de entrada dos eventos. Detalhes em [`COMBAT_AND_ITEMS.md`](COMBAT_AND_ITEMS.md). | ✅ Aprovado |
| 26 | **Modelo de autenticação implementado**: PBKDF2-SHA256 nativo (`PasswordHasher`, 210.000 iterações) para hash de senha; opcodes `LoginRequest`/`LoginResponse` (1000/1001); sem conta de registro ainda (só conta de teste semeada em Dev). **PostgreSQL 17 instalado localmente e testado de ponta a ponta com sucesso** (login correto retorna personagens reais; senha errada é rejeitada). | ✅ Aprovado |
| 27 | **Criação de personagem implementada**: opcodes `CharacterCreateRequest`/`CharacterCreateResponse` (1010/1011); sessão autenticada por conexão (`ConnectionSession` no servidor, lembra a conta após o login); regras: nome 4-10 letras/números, único, máximo 5 personagens por conta; atributos iniciais vêm da tabela de `CHARACTER_SYSTEMS.md`. Testado de ponta a ponta (criação autenticada funciona; sem login é rejeitado; nome duplicado é rejeitado). Corrigido no processo: bug de reuso de nonce no cliente (sequência estava fixa em 0 ao decifrar respostas). | ✅ Aprovado |
| 28 | **Entrar no mundo e movimentação implementados**: opcodes `EnterWorldRequest`/`EnterWorldResponse` (1020/1021) e `MoveRequest`/`MoveResponse` (1030/1031); personagem ganha posição/mapa persistidos; movimento validado por distância máxima por requisição (sem controle de tempo real ainda); cliente mostra um avatar placeholder (sem nenhum asset gráfico, decisão #9) movido por teclado. Testado de ponta a ponta: entrar no mundo, mover, movimento inválido rejeitado, mover sem ter entrado no mundo rejeitado. | ✅ Aprovado |
| 29 | **Monstros e combate implementados**: opcodes `AttackMonsterRequest`/`AttackMonsterResponse` (1040/1041); `CombatFormulas` centraliza as fórmulas já aprovadas (dano, crítico, excelente, XP, Zen); `MonsterCatalog`/`MonsterSpawnRegistry` definem os 3 monstros Tier 1 de Lorencia com HP em memória e respawn instantâneo; level-up automático ao ganhar XP (respeitando o cap 400, sem Reset); campo `Zen` persistido. Testado de ponta a ponta: ataques sucessivos reduzem HP corretamente, monstro morre e concede XP/Zen, ataque em spawn inexistente e sem personagem ativo são rejeitados. | ✅ Aprovado |
| 30 | **Itens e inventário implementados**: entidade `Item` (template, upgrade +0/+15, Excelente, slot equipado); `ItemCatalog` com 5 itens iniciais (não os 12 slots completos); opcodes de inventário/equipar/desequipar (1050-1063); combate agora rola drop de item (3%) e Excelente (~1%) ao abater, e usa a arma equipada no cálculo de dano. Testado de ponta a ponta: equipar muda o slot corretamente, equipar item inexistente é rejeitado, desequipar funciona. Corrigido no processo: logging verboso do EF Core gerando arquivos de log de gigabytes. | ✅ Aprovado |
| 31 | **Guildas implementadas** (decisão #18): entidade `Guild` + `GuildId`/`GuildRank` no personagem; opcodes de criar/info/convidar/expulsar/sair (1070-1079); regras de `GUILDS.md` aplicadas (nível 100+, 1M Zen, nome ≤8 caracteres, limite 100 membros, só Master administra, sair como Master dissolve a guilda). **Simplificação:** convite entra direto, sem aceite do convidado. Guild Alliance/Guild War não implementados (dependem de Castle Siege). Testado de ponta a ponta: criar, duplicidade rejeitada, convidar, membro comum não pode administrar, expulsar, auto-expulsão rejeitada, dissolução ao sair como Master. | ✅ Aprovado |
| 32 | **Eventos clássicos implementados** (Blood Castle, Devil Square, Chaos Castle — decisões #15/#17/#19): `EventSessionRegistry` (estado em memória), mapas reservados 101-103, chefes únicos (Arcanjo nível 30, Chefe do Diabo nível 35), item consumível "Convite do Diabo" (Devil Square); matar o chefe concede XP/Zen e sai automaticamente; Chaos Castle é PvP real (dano via `AttackPlayerRequest`, eliminação ao zerar o HP de arena). **Simplificações:** instâncias compartilhadas (não isoladas por grupo), prazo registrado mas não expulsa automaticamente, convite de Devil Square obtido só via drop (sem NPC loja ainda). Castle Siege continua fora de escopo. Testado de ponta a ponta: entrar/matar chefe/auto-saída, ticket consumido, duplo-evento rejeitado, PvP com eliminação e rejeições corretas (fora do evento, autoataque, alvo já eliminado). | ✅ Aprovado |

## Decisões Propostas (ainda não confirmadas)

Nenhuma no momento.

## Decisões Pendentes (a definir)

Itens que decorrem das decisões acima, mas ainda não têm definição própria. Ficam aqui para não serem esquecidos nem presumidos:

- ⬜ Lista de opcodes do protocolo, reconexão de sessão e rate limiting (decisão #21).
- ⬜ Persistência/pinning de produção da identidade do servidor (hoje gerada efemeramente a cada boot — ver `ServerIdentity.CreateEphemeralForDevelopment`; o cliente hoje recebe a chave manualmente via `ServerIdentityPublicKeyHex`).
- ⬜ Tela de registro de conta (hoje só há conta de teste semeada em ambiente de Desenvolvimento — ver `DevelopmentSeed.cs`).
- ⬜ Gerenciamento de sessão/token pós-login (hoje a sessão vive só enquanto o socket TCP está aberto, sem reconexão).
- ⬜ Exclusão de personagem (decisão #27 cobriu só criação).
- ⬜ Validação de movimento baseada em tempo real (hoje é só distância máxima por requisição, sem checar velocidade/tempo decorrido — decisão #28).
- ⬜ Tamanho real de cada um dos 12 mapas (hoje todos usam um placeholder de 1000×1000 — decisão #28).
- ⬜ Spawns de monstros dos outros 11 mapas (só Lorencia tem Bull Fighter/Hound/Spider definidos — decisão #29).
- ⬜ Tempo real de respawn de monstro (hoje é instantâneo na próxima tentativa de ataque — decisão #29).
- ⬜ Sincronização entre jogadores (cada ataque só é visível para quem o desferiu, sem broadcast — decisão #29).
- ⬜ Alocação de pontos de atributo ao subir de nível (hoje o personagem só sobe de nível, sem ganhar/alocar pontos de STR/AGI/VIT/ENE — decisão #29).
- ⬜ Catálogo completo dos 12 slots de equipamento, múltiplos tiers por slot, e itens no chão/pickup (hoje o drop vai direto para o inventário — decisão #30).
- ⬜ Curva de chance de melhoria de item (+0 a +15) e regra de falha (decisão #25, ainda não implementada em código).
- ⬜ Fluxo de convite de guilda com aceite do convidado (hoje entra direto — decisão #31).
- ⬜ Guild Alliance e Guild War (decisão #19) — dependem do Castle Siege, não implementado em código ainda.
- ⬜ Castle Siege (decisão #19) — ainda não implementado em código.
- ⬜ Instâncias de evento isoladas por grupo (hoje todos que entram num evento compartilham o mesmo chefe/arena — decisão #32).
- ⬜ Enforcement ativo do prazo de evento (o `Deadline` é registrado mas nada expulsa automaticamente quem excede o tempo — decisão #32).
- ⬜ Ability Gauge (AG/Shield) — decidir se entra no sistema e como funciona (decisão #23).
- ⬜ Requisitos específicos de quest para cada evolução (itens, NPCs, diálogos).
- ⬜ Evoluções do Alchemist — ainda sem fonte pública.
- ⬜ Conexões/portais entre mapas, bosses de mapa (decisão #24).
- ⬜ Curva de chance de sucesso de melhoria de item e regra de falha (decisão #25).
- ⬜ Valores numéricos das opções Excellent e das Esferas de socket (decisão #25).
- ⬜ Sistema de pet/familiar e dano base de arma/habilidade por classe (decisão #25).
- ⬜ Lista nominal das **16 classes** e suas árvores de evolução clássica (quais evoluções, em que níveis).
- ⬜ Estrutura de curva de experiência para a progressão 1–400.
- ⬜ Modelo de autenticação de contas (login/senha, hashing, sessões).
- ⬜ Estratégia de hospedagem/deploy do servidor.
- ⬜ Licenciamento e originalidade dos assets visuais do cliente (não usar arte de terceiros sem direito).
- ⬜ Escopo exato do que será estudado em `OpenMU` (ver [`../Research/TECHNICAL_RESEARCH.md`](../Research/TECHNICAL_RESEARCH.md)) e o que, se algo, influenciará decisões de arquitetura.
- ⬜ **Evoluções do Alchemist:** não encontramos fontes públicas confiáveis com os nomes de evolução dessa classe (é muito recente, adicionada em 2025) — por ora entra só com a forma base. Revisitar quando houver mais documentação pública.
- ⬜ **2ª evolução do Grow Lancer:** confirmamos a 1ª (Mirage Lancer), mas não achamos a 2ª em fonte confiável — pode não existir oficialmente (como Magic Gladiator) ou só não termos achado a fonte certa. Pesquisa adicional pode resolver isso.
- ⬜ **Atributo principal, habilidades e requisitos de nível de evolução** de cada uma das 15 classes — ainda não detalhados (trabalho de design, Etapa 6 do `ROADMAP.md`).
- ⬜ **Gênero de personagem por classe** (no MU oficial, cada classe tem um gênero fixo) — a definir na fase de arte do cliente.
- ⬜ Nomes dos itens de entrada dos eventos (joias, convites) — ainda não definidos.
- ⬜ Confirmar se o cap de nível 400 é uma meta de design nossa (independente da história oficial) ou se deve refletir o cap real da era 97d/99i — pesquisa não encontrou fonte primária oficial que confirme 400 como cap de lançamento (é recorrente em servidores privados, não oficial).

## Histórico de Alterações

| Data | Alteração |
|---|---|
| 2026-11-27 | Criação do documento com as decisões informadas na Etapa 1 (Estruturação Oficial). |
| 2026-11-27 | Adicionada pendência sobre legalidade do material "MU Linux 97K", identificada na pesquisa da Etapa 2. |
| 2026-11-27 | Pendência resolvida: "MU Linux 97K" descartado como fonte (decisão aprovada #9). Nova pendência aberta para definir fontes públicas legítimas de pesquisa de conteúdo clássico. |
| 2026-11-27 | Pesquisa com fontes públicas (Wikipédia) revelou que "16 classes" coincide com o roster moderno completo do MU oficial, não com o roster clássico (3 classes). Nova pendência de design registrada: qual interpretação seguir. |
| 2026-11-27 | Decisão #10 aprovada: base nas 3 classes clássicas + evoluções próprias e originais até completar 16 — não usar o roster moderno do MU oficial. |
| 2026-11-27 | Decisões #11 e #12 aprovadas: estrutura de 2 evoluções por classe, e nomes clássicos de evolução para Dark Knight/Dark Wizard/Fairy Elf. Rascunho das 13 classes novas criado em `CLASSES_DRAFT.md`, pendente de aprovação. |
| 2026-11-27 | Decisão #10 revertida: usuário optou por seguir o modelo oficial do MU Online em vez de classes originais. Nova decisão #13 aprovada com o roster oficial verificado (15 classes, em `CLASSES.md`); decisão #6 revisada de 16 para 15; `CLASSES_DRAFT.md` descartado. |
| 2026-11-27 | Decisão #9 revisada: usuário clonou `OpenMU` e `EmanuelCatania/Mu-Linux-97k` para `Research/`. Mu-Linux tem licença MIT declarada e código-fonte disponível (diferente do que a pesquisa original presumia), mas o cliente é "rebuilt from the original binary" — risco legal residual documentado. Autorizada auditoria de leitura de ambos os repositórios (Fase de Engenharia Reversa), sem copiar código ou distribuir assets proprietários. |
| 2026-11-27 | Auditorias concluídas (`OPENMU_AUDIT.md`, `MULINUX_AUDIT.md`). Achado crítico: o próprio Mu-Linux admite por escrito que assets do cliente (~498 MB) são copyright Webzen e não cobertos pela licença MIT, mas os redistribui mesmo assim. Regra reforçada na decisão #9: nenhum asset do Mu-Linux será usado em qualquer forma. |
| 2026-11-27 | Síntese das Fases 2-4 concluída (`SYSTEM_COMPARISON.md`, `NETWORK_PROTOCOL_RESEARCH.md`, `GAMEPLAY_SYSTEMS_RESEARCH.md`, `REVERSE_ENGINEERING_SUMMARY.md`). Novas pendências de design identificadas: sistema de Reset e quais eventos clássicos incluir. |
| 2026-11-27 | Decisões #14 e #15 aprovadas: sistema de Reset incluído; eventos clássicos Blood Castle, Devil Square, Chaos Castle e Castle Siege incluídos. Parâmetros/detalhes de cada um ficam pendentes. |
| 2026-11-27 | Decisões #16 e #17 aprovadas: parâmetros específicos do Reset e dos 4 eventos, detalhados em `RESET_AND_EVENTS.md`. Nova pendência: sistema de guildas (bloqueador do Castle Siege). |
| 2026-11-27 | Decisão #14 revertida: NÃO haverá sistema de Reset — nível 400 é o teto definitivo. Decisão #16 (parâmetros do Reset) ficou sem efeito. `RESET_AND_EVENTS.md` atualizado para remover a seção de Reset. |
| 2026-11-27 | Decisão #18 aprovada: sistema de guildas (criação, hierarquia, alianças, guild war), detalhado em `GUILDS.md`. Resolve parte da dependência do Castle Siege; ficam pendentes pontuação e período de inscrição. |
| 2026-11-27 | Decisão #19 aprovada: pontuação de guilda e inscrição de alianças para o Castle Siege. Todas as pendências do Castle Siege resolvidas, exceto nomes dos itens de entrada dos eventos (geral, não específico do siege). |
| 2026-11-27 | Decisão #20 aprovada: PostgreSQL confirmado como banco de dados definitivo (sai do status "proposto"; corrige também a colisão de numeração #9 identificada em auditoria anterior). |
| 2026-11-27 | Decisão #21 aprovada: especificação do protocolo de rede (Etapa 3), detalhada em `PROTOCOL.md`. Etapa 1 totalmente concluída (ambos os bloqueios — banco de dados e protocolo — resolvidos). |
| 2026-11-27 | Etapa 4 (Fundação do Servidor) concluída: solução .NET em `/Server`, testada rodando. Etapa 5 (Fundação do Cliente) concluída: projeto Godot em `/Client`, telas de Login/Seleção de Personagem, e handshake do protocolo testado de ponta a ponta com sucesso contra o servidor real. |
| 2026-11-27 | Decisão #23 aprovada: sistemas de personagem (Etapa 6) — curva de XP, atributo Comando, atributos/pontos por classe, fórmulas de HP/MP, requisitos de evolução. Detalhes em `CHARACTER_SYSTEMS.md`. |
| 2026-11-27 | Decisão #24 aprovada: mundo e conteúdo (Etapa 7) — 12 mapas clássicos, monstros em 5 tiers, economia básica. Detalhes em `WORLD_CONTENT.md`. |
| 2026-11-27 | Decisão #25 aprovada: combate e itens (Etapa 8) — fórmulas de combate, equipamentos, upgrade, Excellent, sockets. Detalhes em `COMBAT_AND_ITEMS.md`. |
| 2026-11-27 | Decisão #26 aprovada: primeira funcionalidade de gameplay real implementada — login de ponta a ponta (cliente → protocolo → servidor → PostgreSQL), testado com sucesso (login válido retorna personagens reais; senha errada é rejeitada). PostgreSQL 17 instalado localmente. |
| 2026-11-27 | Decisão #27 aprovada: criação de personagem implementada e testada de ponta a ponta (sessão autenticada por conexão, validação de nome, limite de personagens). Bug de reuso de nonce no cliente corrigido no processo. |
| 2026-11-27 | Decisão #28 aprovada: entrar no mundo e movimentação implementados e testados de ponta a ponta (posição/mapa persistidos, validação de distância por requisição, avatar placeholder no cliente). |
| 2026-11-28 | Decisão #29 aprovada: monstros e combate implementados e testados de ponta a ponta (ataques sucessivos, morte do monstro, XP/Zen concedidos, level-up automático). |
| 2026-11-28 | Decisão #30 aprovada: itens e inventário implementados e testados de ponta a ponta (equipar/desequipar, drop de item no combate, arma equipada afeta o dano). |
| 2026-11-28 | Decisão #31 aprovada: guildas implementadas e testadas de ponta a ponta (criar, convidar, expulsar, sair/dissolver, permissões de Master). |
| 2026-11-28 | Decisão #32 aprovada: eventos clássicos (Blood Castle, Devil Square, Chaos Castle) implementados e testados de ponta a ponta (matar chefe + auto-saída, ticket consumido, PvP com eliminação). Castle Siege continua pendente. |
