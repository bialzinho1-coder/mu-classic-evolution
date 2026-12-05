# Game Design Document — MU Classic Evolution

> Este é o GDD consolidado do projeto: um resumo de leitura único, reunindo o que já está decidido nos documentos individuais da pasta `Documentation/`. Ele **não substitui** esses documentos — para qualquer detalhe fino (fórmula exata, histórico de uma decisão, pendência em aberto), o documento específico linkado em cada seção é a fonte oficial. Este arquivo é atualizado conforme o projeto evolui, mas o registro completo e cronológico de toda decisão tomada vive em [`DECISIONS.md`](DECISIONS.md).

## 1. Visão Geral

**MU Classic Evolution** é um MMORPG independente inspirado na era clássica do MU Online (97d/99i): classes, evoluções, mapas e eventos no mesmo espírito do jogo que marcou uma geração, mas construído do zero — motor próprio, servidor próprio, arte própria.

- **Cliente:** Godot 4.x (C#/Mono).
- **Servidor:** C#/.NET, autoritativo (toda regra de jogo roda no servidor — o cliente nunca é fonte de verdade, para evitar trapaça).
- **Banco de dados:** PostgreSQL.
- **Protocolo:** próprio (TCP, handshake ECDH+Ed25519, tráfego cifrado com AES-256-GCM) — não reaproveita formato de nenhum outro emulador.

Detalhes técnicos completos em [`ARCHITECTURE.md`](ARCHITECTURE.md) e [`PROTOCOL.md`](PROTOCOL.md).

## 2. Postura de Propriedade Intelectual

Este é um projeto **autoral**, não uma cópia ou um cliente para servidor privado do MU Online oficial. Isso é uma decisão central do projeto, não um detalhe:

- Nomes de classes, evoluções e mapas seguem a nomenclatura clássica do MU Online como **referência de design** (do mesmo jeito que um RPG de fantasia usa "elfo" ou "paladino") — não há cópia de código, arte, modelos 3D ou qualquer asset da Webzen.
- Toda arte (modelos 3D, texturas, animações) é gerada/produzida especificamente para este projeto (ver §9), nunca extraída do cliente oficial ou de clientes de servidores privados.
- Qualquer pesquisa em emuladores de terceiros (ex.: OpenMU) é usada só como referência de **leitura** para entender comportamento esperado — nunca como base de código copiada.

Histórico completo dessa postura (e de cada vez que foi reafirmada) em `DECISIONS.md`, decisões #9, #34, #54-#56.

## 3. Classes — Roster (16 classes)

Estrutura padrão de evolução: **Base → 1ª Evolução → 2ª Evolução**, exceto onde o material de referência histórico nunca teve uma 2ª evolução (Magic Gladiator, Grow Lancer).

### As 8 clássicas (fiéis à era 97d/99i)

| Classe | 1ª Evolução | 2ª Evolução | Papel |
|---|---|---|---|
| Dark Knight | Blade Knight | Blade Master | Guerreiro corpo a corpo, espada+escudo |
| Dark Wizard | Soul Master | Grand Master | Mago de dano em área |
| Fairy Elf | Muse Elf | High Elf | Suporte/arco, buffs de grupo |
| Magic Gladiator | Duel Master | *(única evolução)* | Híbrido físico/mágico |
| Dark Lord | Lord Emperor | Empire Lord | Comando de grupo (atributo exclusivo "Comando") |
| Summoner | Bloody Summoner | Dimension Master | Invocação/dano mágico |
| Rage Fighter | Fist Master | Fist Blazer | Combate desarmado/artes marciais |
| Crusader | Impact Crusader | Master Paladin | Guerreiro pesado, tanque |

### As 8 "modernas" (identidade de combate em [`CLASSES_MODERNAS_LVL400.md`](CLASSES_MODERNAS_LVL400.md))

| Classe | Papel Tático | Arma Característica |
|---|---|---|
| Grow Lancer | Duelista ágil, troca golpes rápidos | Arma leve + escudo |
| Rune Mage | Mago de linha de frente ("battle mage") | Maça rúnica + escudo |
| Slayer | Dano físico sustentado, mais rápido que os outros guerreiros | Armas de corte rápidas |
| Gun Crusher | Dano à distância elemental | Armas de fogo mágicas |
| White Wizard | Mago ofensivo "espelho" do Dark Wizard | Cajado/grimório |
| Illusion Knight | Híbrido furtivo, estatísticas equilibradas | Armas versáteis |
| Alchemist | Suporte/controle (debuffs, armadilhas) | Bastão + elixir |
| Lemuria | Suporte de grupo + dano mágico à distância | Orbe |

Roster completo com status de fonte de pesquisa em [`CLASSES.md`](CLASSES.md).

## 4. Progressão de Personagem

- **Nível máximo: 400**, sem sistema de Reset (decisão deliberada — 400 é o teto definitivo).
- **Curva de XP:** `ExpNeeded(L) = 500×L² + 1000×L` (ex.: nível 100 exige 5,1M de XP; nível 400 exige 80,4M).
- **Atributos:** STR, AGI, VIT, ENE para todas as classes; **Comando** é exclusivo do Dark Lord.
- **Pontos por nível:** 5 por nível (7 para Magic Gladiator e Dark Lord), distribuídos livremente pelo jogador.
- **HP/MP:** `HP = 100 + VIT×3 + nível×2` · `MP = 50 + ENE×3 + nível×1`.
- **Evoluções:** a maioria exige nível 120 (1ª) e 250 (2ª) via quest; requisitos exatos de quest (itens/NPCs) ainda pendentes.

Tabelas completas de atributos base e pontos/nível por classe em [`CHARACTER_SYSTEMS.md`](CHARACTER_SYSTEMS.md).

## 5. Combate

```
AtaqueFísico  = STR×2 + DanoBaseDaArma
DefesaFísica  = AGI×1 + Σ DefesaDosItens
AtaqueMágico  = ENE×3 + DanoBaseDaHabilidade
DanoFinal     = max(1, Ataque − Defesa)
ChanceCrítico   = min(30%, AGI÷500) → dobra o dano
ChanceExcelente = 10% flat → +30% de dano
```

Mecânicas que evitam combate "instantâneo" ou sem ritmo no nível 400:

- **Shield Defense (SD):** barreira de dano vinda de Asas/Escudo, absorvida antes do HP — só em PvP real (Chaos Castle, Castle Siege).
- **Velocidade de Ataque:** cooldown mínimo entre ataques, escalando com AGI.
- **Teto de 40% de dano por golpe em PvP:** nenhum golpe único (ataque ou habilidade) remove mais de 40% do HP máximo do alvo — rede de segurança contra builds extremas.
- **Sistema de habilidades:** 6 tiers por classe (Básico, AoE, Mobilidade/Controle, Buff, Avançado, Assinatura), com Mana + Ability Gauge (ganho só em combate) como recursos. Catálogo completo das 16 classes em [`SKILLS_CLASSES_MODERNAS_LVL400.md`](SKILLS_CLASSES_MODERNAS_LVL400.md) e [`SKILLS_CLASSES_CLASSICAS_LVL400.md`](SKILLS_CLASSES_CLASSICAS_LVL400.md).

Fórmulas completas e justificativas de design em [`COMBAT_AND_ITEMS.md`](COMBAT_AND_ITEMS.md).

## 6. Itens e Equipamento

- **12 slots:** Elmo, Armadura, Calça, Luvas, Botas, Asas, 2 slots de Arma/Escudo, Pingente, 2 Anéis, Pet (reservado).
- **Upgrade +0 a +15** via Joia, com chance de sucesso decrescente (curva exata pendente).
- **Itens Excelentes:** ~1% dos drops, com 2 das 6 propriedades possíveis (dano, defesa, vida, mana, reflexo, velocidade).
- **Sockets simplificados:** itens de tier alto podem ter 1-4 Esferas com bônus fixo.
- **Catálogo de armas das 16 classes** (4 tiers de progressão cada) já especificado — ver [`EQUIPAMENTOS_CLASSES_MODERNAS_LVL400.md`](EQUIPAMENTOS_CLASSES_MODERNAS_LVL400.md) e [`EQUIPAMENTOS_CLASSES_CLASSICAS_LVL400.md`](EQUIPAMENTOS_CLASSES_CLASSICAS_LVL400.md).

## 7. Mundo

12 mapas clássicos, do nível 1 ao 400, cada um com seu tier de monstros:

| Faixa | Mapas |
|---|---|
| 1–30 | Lorencia, Noria, Devias |
| 20–55 | Dungeon, Lost Tower |
| 50–110 | Atlans, Tarkan, Icarus |
| 100–250 | Aida, Kalima, Kanturu |
| 250–400 (endgame) | Swamp of Calmness |

- **Economia:** moeda única (Zen); drop de Zen e XP escalam com o nível do monstro; taxa de drop de item "normal" de 3% por abate.
- Pendências: conexões entre mapas, bosses de mapa, sistema de raridade completo.

Detalhes em [`WORLD_CONTENT.md`](WORLD_CONTENT.md).

## 8. Guildas e Castle Siege

- Criação: nível 100+, NPC dedicado, 1.000.000 Zen, nome único (até 8 caracteres), limite de 100 membros.
- Hierarquia: Guild Master (único) + Membros.
- **Guild Alliance:** até 4 guildas, unidade usada no Castle Siege.
- **Guild War:** 60 min de PvP livre entre guildas, sem penalidade de PK, cooldown de 24h.
- **Castle Siege:** PvP aliança vs. aliança por um castelo, horário semanal fixo; defesa automática da aliança dona, ataque exige inscrição em janela de 48h (até 4 alianças atacantes); pontuação histórica de prestígio por vitória/defesa/abate.

Detalhes em [`GUILDS.md`](GUILDS.md) e [`RESET_AND_EVENTS.md`](RESET_AND_EVENTS.md).

## 9. Eventos Clássicos

| Evento | Tipo | Duração | Objetivo |
|---|---|---|---|
| Blood Castle | PvE instanciado | 10 min | Avançar ondas até o boss (Arcanjo) |
| Devil Square | PvE instanciado | 15–20 min | Sobreviver/atingir contagem de abates |
| Chaos Castle | PvP todos-contra-todos | Horário fixo recorrente | Último jogador vivo vence |
| Castle Siege | PvP guild vs. guild | Semanal | Capturar/defender o castelo |

## 10. Arte e Produção Visual

O visual do jogo é **100% autoral**, produzido com um pipeline próprio validado na prática com a primeira classe (Dark Knight):

1. **Geração do personagem** (modelo + textura + set de armadura completo) via IA generativa 3D (Tripo Studio).
2. **Rig e animações** feitos manualmente em Blender quando a automação da ferramenta não está disponível — skinning por proximidade ao osso mais próximo (necessário porque modelos gerados por IA costumam ter a malha fragmentada em várias peças soltas), e um conjunto base de animações por classe (Idle, Walk, Attack, Hit, Death).
3. **Integração no Godot:** o modelo anima e se move de verdade, seguindo a posição de personagem que já existe no servidor.

Esse processo está documentado passo a passo (incluindo os erros encontrados e corrigidos no caminho) nas decisões #53, #57 e #58 de `DECISIONS.md`. Depois dele, Dark Wizard, Fairy Elf, Magic Gladiator e Dark Lord ganharam boneco (decisões #78 e #81); o padrão visual definitivo é o das decisões #88 e #127, e a escala para as demais classes fica para depois da jogabilidade (mecânicas antes do visual) — o custo real medido é de ~65 créditos (Tripo) por geração de personagem completo.

## 11. Estado Atual do Projeto

O projeto está em desenvolvimento ativo. Resumo do que funciona de ponta a ponta, testado (atualizado em 2026-12-05, decisão #135):

- **Entrada no jogo:** o jogo abre na tela de entrada, cria conta e personagem com nome e classe, e todo o progresso fica salvo no servidor (decisão #134). `Jogar.bat` abre com dois cliques e o jogo liga o servidor sozinho.
- **Servidor:** conta e login, personagens, mundo com Lorencia, Noria e Devias e viagem entre eles, monstros com posição e inteligência próprias, combate contra monstros e contra jogadores (PK e legítima defesa), habilidades das classes clássicas como no original, itens completos (grade 8×8, joias, máquina do Caos, durabilidade, opções Excelentes, Ancient, asas e escudos), lojas, baú, troca e loja pessoal, chat, party, amigos e correio, guildas e guerra de guildas, os 4 eventos clássicos em horário fixo e invasões. São 457 testes automatizados.
- **Cliente:** cena jogável com HUD no estilo do MU, inventário, e janela para cada sistema acima; cinco classes com boneco (Dark Knight, Dark Wizard, Fairy Elf, Magic Gladiator, Dark Lord); três cenários em 3D.
- **Pendências maiores conhecidas:** os outros 9 mapas com seus monstros e chefes (Era 15); pets e montarias (Era 16, adiada); Summoner, Rage Fighter e as classes modernas, que existem no servidor mas não têm boneco nem aparecem na criação; o visual definitivo de heróis, sets e animações, que fica para depois da jogabilidade; apagar personagem; reconexão de sessão e limite de taxa no protocolo.

Checklist completo e cronológico de todas as etapas em [`ROADMAP.md`](ROADMAP.md). Registro de **toda** decisão tomada no projeto (incluindo reversões e os motivos de cada uma) em [`DECISIONS.md`](DECISIONS.md) — esse é o documento mais completo e atualizado do projeto; em caso de dúvida ou conflito, ele é a fonte da verdade. Para achar uma decisão sem ler o arquivo inteiro, use [`Decisions/INDEX.md`](Decisions/INDEX.md).

## 12. Mapa dos Documentos

| Documento | Conteúdo |
|---|---|
| [`DECISIONS.md`](DECISIONS.md) | Todo o histórico de decisões — a fonte da verdade do projeto |
| [`ROADMAP.md`](ROADMAP.md) | Etapas de desenvolvimento, concluídas e pendentes |
| [`Decisions/INDEX.md`](Decisions/INDEX.md) | Índice das decisões, uma linha por decisão |
| [`ARCHITECTURE.md`](ARCHITECTURE.md) / [`PROTOCOL.md`](PROTOCOL.md) | Arquitetura técnica e protocolo de rede |
| [`Architecture/MAPA_DO_CODIGO.md`](Architecture/MAPA_DO_CODIGO.md) | Onde mora cada sistema no código |
| [`Workflows/`](Workflows) | Fluxo de desenvolvimento e equipe de agentes |
| [`CLASSES.md`](CLASSES.md) / [`CLASSES_MODERNAS_LVL400.md`](CLASSES_MODERNAS_LVL400.md) | Roster de classes e identidade de combate |
| [`CHARACTER_SYSTEMS.md`](CHARACTER_SYSTEMS.md) | XP, atributos, evolução |
| [`COMBAT_AND_ITEMS.md`](COMBAT_AND_ITEMS.md) | Fórmulas de combate e sistema de itens |
| [`SKILLS_CLASSES_MODERNAS_LVL400.md`](SKILLS_CLASSES_MODERNAS_LVL400.md) / [`SKILLS_CLASSES_CLASSICAS_LVL400.md`](SKILLS_CLASSES_CLASSICAS_LVL400.md) | Catálogo completo de habilidades |
| [`EQUIPAMENTOS_CLASSES_MODERNAS_LVL400.md`](EQUIPAMENTOS_CLASSES_MODERNAS_LVL400.md) / [`EQUIPAMENTOS_CLASSES_CLASSICAS_LVL400.md`](EQUIPAMENTOS_CLASSES_CLASSICAS_LVL400.md) | Catálogo completo de equipamentos |
| [`WORLD_CONTENT.md`](WORLD_CONTENT.md) | Mapas, monstros, economia |
| [`GUILDS.md`](GUILDS.md) / [`RESET_AND_EVENTS.md`](RESET_AND_EVENTS.md) | Guildas, Castle Siege, eventos clássicos |
| [`ReverseEngineering/`](ReverseEngineering/) | Pesquisa histórica do protocolo original (referência, não usada no projeto hoje — ver decisão #56) |

## Histórico

| Data | Alteração |
|---|---|
| 2026-11-29 | Documento criado, consolidando os documentos individuais existentes para facilitar a leitura e o onboarding (ex.: ao subir o projeto para o GitHub). |
| 2026-12-05 | §10 e §11 atualizados para o estado real do projeto; mapa dos documentos ganhou o índice de decisões, o mapa do código e os fluxos (decisão #135). |
