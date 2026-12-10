# multiplayer-netcode-performance — fundamentos

> Conhecimento extenso da skill. Código conferido em 2026-12-09. `H/` = `Server/src/MuClassicEvolution.Server.Host/`, `N/` = `Server/src/MuClassicEvolution.Server.Network/`, `P/` = `Server/src/MuClassicEvolution.Server.Persistence/`, `C/` = `Client/Scripts/`. Referências: `Documentation/Research/Competitivo/05_engenharia_multijogador_competitivo.md` (**R05 [n]** = número da bibliografia). Nada aqui recomenda trocar a tecnologia do projeto: isso é do arquiteto e, quando mexe em arquitetura aprovada (#21), do Diretor.

Marcas nas citações: `(trecho)` = fonte lida só pelo trecho da busca no relatório de pesquisa; não sustenta sozinha uma recomendação. `(C)` = relato ou fórum.

## 1. Conceitos (definição operacional e como medir)

| Conceito | Definição operacional | Como medir aqui | Fonte |
|---|---|---|---|
| Tick | Passo do servidor que avança a simulação. Orçamento = 1000 ms ÷ taxa | Duração de cada `world.Tick` + gravações do mesmo passo em `H/MonsterService.cs:115-166`; histograma | R05 [30] |
| Consulta (polling) | O cliente pergunta em intervalo fixo; carga = clientes × frequência, mesmo sem mudança | Mensagens recebidas/s por opcode | R05 §2(a) (Hipótese da pesquisa) |
| Envio (push) | O servidor manda quando muda ou numa taxa própria, só a quem vê | — (não existe no projeto) | R05 [5][17][30] (trecho: [5]) |
| Gestão de interesse (AoI) | Cada jogador recebe só o que está perto; grade de células com histerese (entra na área interna, sai na externa) | Tamanho médio da lista de jogadores por resposta | R05 [17][40] (trecho: [40]) |
| Custo N² | N jogadores que se veem: cada consulta lista N, N consultam → N² linhas por rodada | Linhas de `PlayerView` enviadas/s | R05 §2(b) [40] (trecho) |
| Fila de trabalho | Tempo entre a mensagem chegar e ser processada | Carimbo na chegada e no início do processamento | R05 [9][12] |
| Banco no caminho do golpe | A ação espera o banco antes de responder | Latência de cada `SaveChangesAsync` e consulta, p99 | R05 [9][17] |
| Pausa do coletor | O .NET para as threads gerenciadas para coletar; alocação por mensagem aumenta a frequência | `dotnet.gc.pause.time`, `dotnet.gc.collections` por geração (.NET 9+) | R05 [49][50] (trecho) |
| Bloqueio de cabeça de fila | No TCP, um pacote perdido segura os seguintes | Retransmissões, travadas com perda de 1–2% | R05 [4][41] (trecho: [41]) |
| Idade do estado | Quanto tempo atrás aconteceu o que o cliente desenha | Hora do servidor na resposta × hora de exibição | R05 §2(a) "Como se mede" |

## 2. O modelo do projeto em números

| Item | Valor | Onde |
|---|---|---|
| Consulta de monstros + jogadores + golpes recebidos + chat | a cada 0,2 s, uma por vez | `C/Game.cs:62,265-269` |
| Posição | a cada 0,25 s, só se mudou, uma por vez | `C/Game.cs:55,1278-1288` |
| Ficha | a cada 2 s, só com HP/MP faltando | `C/Game.cs:100,297-301` |
| Itens do chão | a cada 3 s e depois de cada abate com Zen; só o mapa do personagem, até 450 unidades, no máximo 300 entradas (#191) | `C/Game.cs:95,254-258`; `H/GroundItemRegistry.cs:33-41,149-162` (P-14) |
| Pedidos simultâneos por cliente | 1 (semáforo) | `C/Network/ServerConnection.cs:77-102` |
| Processamento por conexão | em série; conexões em paralelo | `N/GameTcpListener.cs:73,164-528` |
| Laço do mundo | 100 ms, `PeriodicTimer`, `dt ≤ 0,5 s` | `H/MonsterService.cs:109-118` |
| Lock do mundo | 1, global (todos os mapas) | `H/MonsterWorld.cs:113` |
| Visão de jogadores / monstros | 300 / 450 unidades (36 m / 54 m) | `H/MonsterWorld.cs:214,217` |
| Escala | 0,12 m por unidade lógica | `C/Game.cs:23` |
| Presença | some após 6 s sem consulta ou movimento | `H/MonsterWorld.cs:29,516-517` |
| Leituras de banco da consulta | ~4 a cada 2 s por jogador (cartas, personagem, equipados, guilda) | `H/MonsterService.cs:20-46` |
| Movimento | 1 leitura + 1 gravação | `H/WorldService.cs:47,79` |
| Golpe normal em jogador | ~5 leituras + 1 gravação (+ 1 consulta de hostilidade e gravação na morte) | `H/WorldPvpService.cs:55-64,82,138,157,166` |
| Habilidade em jogador | leituras de validação (`H/SkillService.cs:101,121,139,172`) + o golpe acima | `H/SkillService.cs:497-505` |
| Área em jogadores | por alvo: 1 leitura + golpe completo com gravação | `H/SkillService.cs:535-539` |
| Tamanho máximo de pacote | 65.535 bytes (2 bytes), conversão sem conferência; acima disso a cópia lança exceção e a conexão cai | `N/PacketHeader.cs:9`; `N/GameTcpListener.cs:938-941,126-129` |
| Jogador na resposta (`PlayerView`) | 39 bytes fixos + nome + loja + guilda + emblema (64 caracteres) | `N/MonsterMessages.cs:166-179`; `P/GuildEmblemRules.cs:13-14` |
| Monstro na resposta | 28 bytes + nome | `N/MonsterMessages.cs:139-148` |
| Cifra | `AesGcm` novo e vetores novos por pacote | `N/SecureChannel.cs:120-151` |
| Sorteio | `Random` comum, por serviço, compartilhado entre conexões (não é seguro entre threads; efeito sob carga **a confirmar**) | `H/WorldPvpService.cs:30`; `H/SkillService.cs:25`; `H/CombatService.cs:18` |

## 3. Fórmulas de estimativa (com os números de hoje)

Símbolos: N = jogadores no mesmo mapa e no alcance de visão uns dos outros; P = jogadores no servidor inteiro (P ≥ N); M = monstros visíveis (no cerco, estruturas); r_c ≤ 5/s consulta; r_m ≤ 4/s movimento (só andando); r_a ataques/s; r_A habilidades de área/s; K alvos por área (K ≤ N); RTT = ida e volta; t_s = tempo do servidor por pedido (medir).

1. **Teto de pedidos de um cliente:** com um pedido por vez, todos os tipos somados ≤ 1 / (RTT + t_s). Com RTT 100 ms e t_s 10 ms (exemplo), ≤ ~9/s — menos que consulta + movimento nominais (9/s). Acima disso as taxas reais caem e o ataque espera na fila.
2. **Mensagens/s no servidor:** λ = N·(r_c + r_m + r_a + 0,5 + 1/3) entrando, o mesmo saindo (uma resposta por pedido).
3. **Visibilidade (CPU sob o lock):** por consulta, varrer P jogadores + monstros do mapa → C = N·r_c·(P + M_mapa) comparações/s ≈ 5N² com P = N. A comparação é barata; o custo real são as listas alocadas (`ToList` em `H/MonsterWorld.cs:229-233,604-616`) e o tempo segurando o lock global.
4. **Utilização do lock do mundo:** U = N·r_c·t_poll + N·r_m·t_presença + 10·t_tick + golpes·t_hp. U → 1 significa fila.
5. **Bytes por resposta de consulta:** B ≈ B₀ + N_vis·b_p + M·b_m + 24 (cabeçalho e marca da cifra). Teto: B ≤ 65.535 → N_vis ≤ (65.511 − B₀ − M·b_m) / b_p.
6. **Banda de saída total:** BW ≈ N·r_c·B ≈ r_c·b_p·N² (quadrático). Por cliente: r_c·B.
7. **Banco/s:** D ≈ N·(2·r_m + 2 + r_a·q_golpe + r_A·K·q_alvo), com q_golpe ≈ 6 e q_alvo ≈ 3 (contados no código, §2; medir).
8. **Golpes de área/s:** G = N·r_A·K ≤ r_A·N² — cada um com gravação no banco hoje.
9. **Idade do que o jogador vê:** ≤ 0,2 s (consulta) + RTT + espera na fila do cliente + t_s; posição de outro jogador ainda soma até 0,25 s (envio da posição dele).

O caso trabalhado está em `examples/cerco-com-n-jogadores.md`.

## 4. O que tende a quebrar primeiro neste projeto (hipóteses a medir)

Ordem de suspeita pela leitura do código, não por medida. Cada uma diz o sinal que a confirma.

1. **Banco no caminho do golpe e do movimento** (R05 [9][17]): movimento grava a cada passo; golpe em área grava por alvo; o laço de 100 ms espera gravações de mortes e invocações (`H/MonsterService.cs:122-166`). Sinal: latência de gravação p99 cresce com N; respostas de golpe ficam lentas antes da consulta.
2. **Pool de conexões do banco:** cada pedido abre um contexto; com centenas de pedidos simultâneos, o limite padrão do Npgsql (Hipótese: 100, conferir na documentação do provedor) vira fila. Sinal: espera para obter conexão.
3. **Lock global do mundo** (`H/MonsterWorld.cs:113`): todas as consultas, movimentos e o tick passam por ele. Sinal: tempo de `Poll` cresce com N mesmo com banco rápido.
4. **Alocação e coletor:** listas por consulta, `AesGcm` e vetores por pacote. Sinal: `dotnet.gc.pause.time` no p99 do tick (R05 [49][50] (trecho)).
5. **Laço atrasado vira lentidão do mundo:** `PeriodicTimer` não acumula passos perdidos e `dt` é cortado em 0,5 s (`H/MonsterService.cs:118`) — tick acima de 500 ms desacelera monstros e venenos, uma "dilatação de tempo" não planejada (comparar com a TiDi da EVE, R05 [9], que é deliberada). Sinal: monstros lentos sob carga.
6. **Fila do cliente:** um pedido por vez (fórmula 1). Sinal: golpe com resposta demorada para quem tem RTT alto, mesmo com servidor ocioso.
7. **Tamanho do pacote:** fórmula 5. Acima do teto, o vetor é alocado com o tamanho truncado, a cópia lança exceção e a conexão é encerrada (`N/GameTcpListener.cs:938-941,126-129`; a confirmar com teste). Sinal: cliente desconecta quando muitos jogadores ficam visíveis, com "Conexão … encerrada com erro" no log.

## 5. Como medir (lista mínima e orçamento)

**Instrumentos** (`System.Diagnostics.Metrics`, R05 [51]; quem decide os nomes e o registro é `telemetry-analytics`): histograma de duração do tick e de cada passo (mundo, mortes, invocações); histograma de tempo por opcode; contador de mensagens e bytes por opcode e direção; medidor de jogadores por mapa; histograma de latência de banco; `dotnet.gc.pause.time` e coletas por geração (R05 [50] (trecho)); RTT por cliente; rejeições por motivo. Etiqueta nunca com identificador de jogador (cardinalidade, R05 [51]).

**Escada de carga** (roteiro em `pvp-playtesting`): 3 → 10 → 30 → 60 → máximo do evento, no mesmo mapa e espalhados; em cada degrau, 5 min parados, 5 min andando, 5 min em luta de área.

**Orçamento a definir** (decisão técnica B do Game Director, com o arquiteto; o Diretor só entra se mudar arquitetura): tick p99 < T_tick (o laço é de 100 ms; uma meta coerente deixa folga, mas o número não está fixado); resposta de golpe p95 < T_golpe; banda por cliente < W; teto de N por mapa e por evento. Nenhum desses valores existe hoje — escrever como símbolo até medir.

**As perguntas do R05 §5.1** (1 a 11 e 18) são o roteiro mínimo de leitura da medição.

## 6. Alternativas (preparar, não aplicar)

| Opção | Ataca o quê | Custo | Risco | Categoria |
|---|---|---|---|---|
| Medir e instrumentar | Tudo | Baixo | Nenhum | B |
| Tirar gravações do laço e do golpe (fila assíncrona, gravação diferida de posição) | Banco no caminho | Médio | Perda numa queda; ordem das gravações (`database-persistence`) | B (A se mudar a regra de persistência aprovada) |
| Grade espacial para `PlayersNear` e monstros | Varredura de P | Médio | Borda de célula; usar histerese (R05 [17]) | B |
| Separar o lock por mapa | Disputa de lock | Médio | Corrida entre mapas (viagem) | B |
| Resposta menor: emblema só quando muda, campos só quando mudam | Bytes, teto de 65.535 | Médio | Muda mensagem (`GameOpcode`, arquivos disputados) | B |
| Teto de jogadores por mapa/evento | N | Baixo | Fila, reclamação (GW2, New World, R05 [20][24] (trecho)) | A (regra de jogo) |
| Envio pelo servidor só do que mudou, por área | N², latência | Alto | Reescrever cliente e servidor; precisa de AoI testada | **A** (#21/#72) |
| UDP com confiabilidade própria | Cabeça de fila | Alto | Protocolo novo, cifra, NAT (R05 [4]) | **A** (#21) |
| Desacelerar o relógio do evento (estilo TiDi) | Fila em luta única | Alto | Todo cronômetro precisa ler o relógio do mapa (R05 [9][10]) | A |
| Exibição em níveis no cliente | Desenho de multidão | Médio | Perde informação se o limite for baixo (R05 [19]) | B (A se mudar identidade visual) |

## 7. Latência e justiça no PvP de alvo por clique (Hipótese)

Não há fonte A de engenheiro de MMORPG que resolva isto (R05 §2(a), §6). A pesquisa propõe, como **Hipótese**: carimbar a chegada e processar em ordem; agrupar ações por tick (o WoW original usava janelas de 400 ms, fonte C, R05 [42] (C)); conferir alcance com o estado do servidor na hora do processamento, com tolerância que cubra o atraso; não esticar cronômetros que os jogadores vigiam (R05 [9]). Compensação de latência é ferramenta de FPS e troca uma injustiça por outra (R05 [2][7] (trecho: [7])).

**Como é aqui:** a ordem entre jogadores é a ordem em que o pool de threads pega cada conexão — não reprodutível. O alcance é conferido com a posição em memória que o próprio cliente enviou por último (`H/WorldPvpService.cs:36,46`); a posição do alvo tem até 0,25 s + RTT de idade. Corpo a corpo é 35 unidades = 4,2 m (`H/MonsterWorld.cs:9`) e a corrida é 4,5 m/s (`P/MovementRules.cs:11`): um alvo correndo anda ~1,1 m num intervalo de envio. Perguntas para medir (R05 §5.1, 9 e 10): quantos golpes "válidos na tela" o servidor recusa por alcance; quem vence dois golpes no mesmo instante.

## 8. Tetos e exibição em níveis

- Teto por mapa/evento é a rede de segurança que todos usaram (GW2 2020, New World 40×40 × 50×50, Albion 300 por cluster; R05 [17][20][24] (trecho: [20][24])). Aqui só o Chaos Castle tem (70). Definir teto é regra de jogo (A).
- No cliente: modelo completo, reduzido e só nome, com limite configurável (GW2 2013, R05 [19]). Esconder quem está longe ("culling") gerou inimigos invisíveis.

## 9. Referências de mercado

| Jogo | Época | O que fez | O que deu errado | Reação | Fonte |
|---|---|---|---|---|---|
| Albion Online | Moderno (2016) | Sem laço por objeto; eventos em ordem; AoI em grade de 10 m com histerese; UDP no jogo, TCP no chat; banco fora da linha do jogo; até 300 por cluster | Construções sumiram num teste alfa (banco novo) | "Cuidado com tecnologia de ponta" | R05 [17] |
| VALORANT | Moderno (2020, FPS) | 128 Hz, 2,34 ms por quadro; trocou variáveis consultadas por eventos (100× a 10.000× em alguns casos) | Contenção de cache só apareceu com 100+ instâncias | Teste em escala | R05 [30] |
| EVE Online | Moderno (2008–2026) | StacklessIO; dilatação de tempo até 10%; reforço de nó com aviso | Fila de 1–2 min (2008); nó caiu com 10.253 pilotos (2026) | TiDi não dilata cronômetros vigiados | R05 [9][10][11][12][13] |
| Guild Wars 2 | Moderno (2013, 2020) | Fim do culling; três níveis de exibição; teste de teto menor no WvW | "Skill lag" em mapa cheio | Teto reduzido e devolvido aos poucos | R05 [19][20] (trecho: [20]) |
| New World | Moderno (2021) | Guerra 50×50; 30 atualizações/s ("MMO tradicional" ~5/s, segundo a AWS) | 100 numa área pequena pesavam | Testou 40×40, manteve 50 pelo retorno dos jogadores | R05 [23][24] (trecho) |
| World of Warcraft | Clássico (2004) e Classic (2019) | TCP; ações em janelas de 400 ms no original, 1–10 ms no Classic | — | — | R05 [41][42] (fonte C) |
| MMORPG comercial em TCP (estudo) | Clássico (2006) | 1,36 bilhão de pacotes analisados | Pacotes pequenos e taxa baixa: pior caso para o TCP; piora ligada a abandono | — | R05 [41] (só resumo) |

## 10. Padrões e antipadrões (R05 §4)

- **Padrões:** laço sem espera de E/S; objetos dormem; interesse por grade com histerese; evento em vez de consulta; degradar por tempo sob carga; não dilatar o que o jogador vigia; exibição em níveis; medir por subsistema e percentil; testar muitas instâncias juntas.
- **Antipadrões:** TCP para tempo real sem medir perda; esconder jogadores para aliviar; etiqueta de métrica com identificador de jogador; usar o público como teste de carga (R05 [22]).

## 11. Fontes

R05 §1 (itens 1–7, 13), §2(a), §2(b), §4, §5.1, §5.3, §6 e bibliografia [2][4][5][7][9][10][11][12][13][17][19][20][22][23][24][30][40][41][42][49][50][51]. Código citado com arquivo:linha acima. Nenhuma fonte externa nova; o limite padrão do pool do Npgsql está marcado como Hipótese a conferir.
