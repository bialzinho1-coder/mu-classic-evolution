# Exemplo — quanto um cerco com N jogadores custa hoje

> Caso trabalhado com os intervalos e tamanhos reais do código (conferidos em 2026-12-09). **É estimativa, não medida**: tudo o que depende de medição fica como símbolo ou vem marcado "suposto". Não é regra aprovada nem recomendação de troca de arquitetura. Caminhos: `H/` = `Server/src/MuClassicEvolution.Server.Host/`, `N/` = `Server/src/MuClassicEvolution.Server.Network/`, `P/` = `Server/src/MuClassicEvolution.Server.Persistence/`, `C/` = `Client/Scripts/`.

## 1. Cenário

Batalha do cerco no Vale de Loren (`P/CastleSiegeRules.cs:36`, mapa 30), N jogadores do mesmo mapa todos a menos de 36 m uns dos outros (dentro de `PlayerViewRange` = 300 unidades, `H/MonsterWorld.cs:214`), em volta de um portão. Estruturas visíveis: 3 portões + 4 estátuas (`P/CastleSiegeRules.cs:132-133`) → M = 7. Todos em guilda (exigência da inscrição), com emblema de 64 caracteres (`P/GuildEmblemRules.cs:13-14`).

Taxas por jogador (o que o cliente tenta):
- consulta r_c = 5/s (`C/Game.cs:62`); movimento r_m = 4/s andando (`C/Game.cs:55`) — **suposto** 2/s em média (metade do tempo parado);
- ataque r_a — **suposto** 1/s (o teto do ataque normal é 1 a cada 300 ms ou mais, `H/WorldPvpService.cs:66`);
- área r_A — **suposto** 0,2/s, atingindo K alvos;
- ficha 0,5/s quando ferido (`C/Game.cs:100`) e chão 1/3 por s (`C/Game.cs:95`).

## 2. Primeiro teto: a fila do cliente

Um pedido por vez (`C/Network/ServerConnection.cs:77-102`). O cliente quer 5 + 2 + 1 + 0,5 + 0,33 ≈ **8,8 pedidos/s**; consegue no máximo 1/(RTT + t_s).

| RTT + t_s | Pedidos/s possíveis | Efeito |
|---|---|---|
| 50 ms | 20 | folga |
| 110 ms | ~9 | no limite: o golpe espera atrás da consulta |
| 200 ms | 5 | não sustenta nem a consulta; tudo atrasa |

Conclusão (dedução do código): para quem tem RTT alto, o PvP já é mais lento antes de o servidor pesar. Medir RTT p50/p95 de cada testador.

## 3. Mensagens por segundo no servidor

λ = N·(r_c + r_m + r_a + 0,5 + 0,33) ≈ **8,8·N** entrando e o mesmo saindo (se o RTT permitir).

| N | 30 | 60 | 100 | 200 |
|---|---|---|---|---|
| Pedidos/s | ~265 | ~530 | ~880 | ~1.770 |

Linear em N. Sozinho, não é o problema; é o multiplicador de tudo o que vem abaixo.

## 4. Visibilidade: o custo N²

Cada consulta varre **todos os jogadores do servidor** sob o lock global (`H/MonsterWorld.cs:113,225-233`) e os monstros do mapa (`:604-606`). Com P = N:

C = r_c·N·(N + M) comparações/s → N = 100: **~53.500/s**; N = 200: **~207.000/s**.

A comparação em si é barata. O que pesa: (a) o tempo segurando o lock, que bloqueia movimentos, golpes e o tick (`U = 5N·t_poll + …`, t_poll a medir); (b) a lista de N jogadores alocada por consulta (`ToList`, `:233`), ~5N² objetos por segundo para o coletor.

## 5. Bytes: também N²

Jogador na resposta (`N/MonsterMessages.cs:166-179`): 39 bytes fixos + nome + loja + guilda + emblema. **Suposto** nome 8, guilda 8, loja vazia, emblema 64 → b_p ≈ **120 bytes**. Monstro (`:139-148`): 28 + nome ≈ 40 → M·b_m ≈ 280. Resto da resposta B₀ **suposto** ≈ 100 bytes; +24 de cabeçalho e marca da cifra.

B ≈ 100 + 280 + 120·(N − 1) + 24

| N | 30 | 60 | 100 | 200 |
|---|---|---|---|---|
| Resposta (bytes) | ~3.900 | ~7.500 | ~12.300 | ~24.300 |
| Por cliente (5/s) | ~19 KB/s | ~37 KB/s | ~61 KB/s | ~121 KB/s (~1 Mbit/s) |
| Saída total do servidor | ~0,6 MB/s | ~2,2 MB/s | ~6,1 MB/s (~49 Mbit/s) | ~24 MB/s (~194 Mbit/s) |

**Teto duro do pacote:** 65.535 bytes (`N/PacketHeader.cs:9`; conversão em `N/GameTcpListener.cs:887`) → N_vis ≤ (65.511 − 380)/120 ≈ **540 jogadores visíveis**. Acima disso o tamanho truncado aloca um vetor menor que a carga, a cópia lança exceção (`N/GameTcpListener.cs:887-890`) e a conexão é encerrada (`:135-138`): o cliente cai, nada parcial é enviado (a confirmar com teste). Longe para o cerco, mas o emblema repetido em toda consulta é ~53% de cada `PlayerView`.

## 6. Banco por segundo

Contado no código (§2 de `references/fundamentos.md`): movimento 2 operações (`H/WorldService.cs:47,79`); consulta ~4 leituras a cada 2 s (`H/MonsterService.cs:20-46`); golpe em jogador ~6 (`H/WorldPvpService.cs:55-65,84,140`); por alvo de área ~3 (`H/SkillService.cs:536-540`).

D ≈ N·(2·r_m + 2 + 6·r_a + 3·r_A·K)

| Cenário | Por jogador | N = 100 | N = 200 |
|---|---|---|---|
| Sem área (r_A = 0) | 4 + 2 + 6 = 12 | ~1.200 op/s | ~2.400 op/s |
| Área com K = 10 | + 6 = 18 | ~1.800 op/s | — |
| Área com K = 20 | + 12 = 24 | — | ~4.800 op/s |

Linear em N **enquanto K é fixo**. Num bolo em volta do portão, K → N (raio de área 60 unidades = 7,2 m, `H/MonsterWorld.cs:11`) e os golpes de área viram G = r_A·N²: N = 100 → **2.000 golpes/s**, cada um com gravação. Isto, mais o pool de conexões (Hipótese: padrão de 100 no Npgsql, a conferir), é o candidato número um a quebrar primeiro. O tempo por operação, t_db, é medida.

## 7. O laço de 100 ms

No cerco, mortes e golpes de invocação em jogador gravam dentro do laço (`H/MonsterService.cs:122-148`). Se o passo passar de 100 ms, o `PeriodicTimer` pula passos; acima de 500 ms o `dt` é cortado (`:118`) e o mundo desacelera (monstros, invocações e venenos andam em `dt`). Medir: duração do passo p99 por N.

## 8. Resumo para o relatório

| Custo | Ordem | Onde | Depende de medida |
|---|---|---|---|
| Pedidos/s | N | cliente e servidor | RTT, t_s |
| Visibilidade e lock | N² | `MonsterWorld.Poll` | t_poll |
| Bytes | N² | `MonstersResponseMessage` | tamanhos reais de nome e guilda |
| Banco sem área | N | serviços | t_db, pool |
| Golpes de área num bolo | N² | `SkillService.AoeOnPlayersAsync` | r_A, K |
| Laço | N (mortes) | `MonsterWorldTicker` | duração do passo |

**Perguntas que só a medição responde** (R05 §5.1): em que N o tick passa de 100 ms; latência de gravação p99; espera para obter conexão do banco; pausa do coletor por minuto; o que o servidor faz com o N+1.

**O que não se recomenda daqui:** trocar TCP, trocar consulta por envio ou criar teto de população. São decisões A, que só fazem sentido depois da curva medida por N; esta estimativa serve para escolher o que instrumentar e em que ordem degrau testar (`pvp-playtesting`).
