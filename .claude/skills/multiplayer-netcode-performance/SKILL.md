---
name: multiplayer-netcode-performance
description: Analisar rede e desempenho do MU Classic Evolution para muitos jogadores - consulta do cliente × envio pelo servidor, tick de 100 ms, interesse por área, custo N² de visibilidade e de área, o que quebra primeiro num cerco, latência e justiça no PvP de clique, tetos e como medir. Use antes de juntar dezenas de jogadores, ao mexer no protocolo ou no laço do mundo, e ao estimar a carga de um evento.
user-invocable: false
---

# multiplayer-netcode-performance — rede e desempenho para muitos jogadores

## Identificação

| Campo | Valor |
|---|---|
| Nome | `multiplayer-netcode-performance` |
| O que é | Como estimar, medir e preparar a rede e o servidor do projeto para batalhas com muitos jogadores, sem trocar arquitetura por conta própria |
| Agentes responsáveis | `software-architect` (modelo de rede, alternativas, parecer), `backend-multiplayer-engineer` (instrumentação, laço, consultas), `qa-security-engineer` (medição e teste de carga com `pvp-playtesting`) |
| Última revisão | 2026-12-09 |
| Versão | 1.5 |

## Finalidade

O PvP em massa (cerco, guerra de guildas, Chaos Castle de 70) é o centro da diretriz do Diretor de 2026-12-09 (oficialização pendente), mas o projeto só foi testado com 3 clientes juntos e não mede nada do servidor. O modelo de rede é de consulta: cada cliente pergunta tudo a cada 0,2 s. Esta skill ensina a calcular o que esse modelo custa com N jogadores, a achar o que quebra primeiro, a medir antes de opinar e a preparar alternativas para uma decisão do Diretor, sem recomendar troca de arquitetura sem medição.

## Use quando / Não use quando

**Use quando:** for estimar a carga de um cerco, guerra ou evento com N jogadores; propor ou revisar mudança no laço do mundo, na consulta, no tamanho de resposta ou na visibilidade; investigar "lag" relatado; definir orçamento de tick e tetos de população; preparar o parecer técnico de uma troca de modelo de rede.

**Não use quando:**
- for planejar e rodar o teste de carga ou o playtest em massa: `pvp-playtesting` (esta skill diz o que medir e como ler; aquela diz como montar o teste);
- for decidir quais métricas e eventos o servidor registra e como montar painel: `telemetry-analytics`;
- for validação anti-trapaça (movimento, alcance, recarga): `server-authority-anticheat`;
- for transação, banco e duplicação: `database-persistence`;
- for relógio e reinício de eventos: `event-scheduling`;
- for o efeito da latência no equilíbrio de classes: `pvp-balancing`; revisão de um diff: `revisar-codigo`; auditoria de camadas: `auditar-arquitetura`.

## Estado no projeto

Conferido no código em 2026-12-09. `H/` = `Server/src/MuClassicEvolution.Server.Host/`; `N/` = `Server/src/MuClassicEvolution.Server.Network/`; `P/` = `Server/src/MuClassicEvolution.Server.Persistence/`; `C/` = `Client/Scripts/`.

**Aprovado:** protocolo próprio sobre **TCP** cifrado, AES-256-GCM, nonce pela sequência (#21; `Documentation/PROTOCOL.md`); mundo dos monstros 10×/s e presença que some após 6 s sem sinal (#65); outros jogadores a até 300 unidades (36 m) **dentro da mesma consulta dos monstros**, ~5×/s (#72); monstros enviados a até 450 unidades (#118). Trocar TCP por UDP, ou consulta por envio do servidor, é **mudança de arquitetura aprovada: categoria A**, só com medição antes (`decisao-estrategica`).

**Implementado (como funciona de verdade):**
- **Cliente pergunta, servidor responde; o servidor nunca envia sem pedido.** Consulta de monstros+jogadores a cada 0,2 s, uma de cada vez (`C/Game.cs:62,265-269`); posição a cada 0,25 s, só se mudou (`C/Game.cs:55,1278-1288`); ficha a cada 2 s só com HP/MP faltando (`C/Game.cs:100,297-301`); chão a cada 3 s e depois de cada abate com Zen; desde a #191 (aplicada, aguardando o Diretor ver no jogo) a resposta leva só o mapa do personagem, até 450 unidades e no máximo 300 entradas, com índice por mapa no servidor e teto de 2.000 pilhas de Zen por mapa (`H/GroundItemRegistry.cs:33-41,149-162`), mas com cerca de 15 vezes mais entradas que antes, não medido com carga (`C/Game.cs:95,254-258`; P-14).
- **Um pedido por vez por cliente:** um semáforo serializa todos os pedidos (`C/Network/ServerConnection.cs:77-102`). O clique de ataque espera atrás da consulta em andamento.
- **Servidor:** uma tarefa por conexão, que lê e responde em série (`N/GameTcpListener.cs:73,164-528`); conexões diferentes correm em paralelo no pool de threads. Sem limite de taxa (P-10; `PROTOCOL.md:52` ainda pendente), sem conferência de sequência repetida apesar de `PROTOCOL.md:36` dizer que há (`N/GameTcpListener.cs:177-180`; `N/SecureChannel.cs:139-151`) — divergência nova, registrar, não corrigir. Desde a **#192** (aplicada, aguardando o Diretor ver no jogo) a conexão sobrevive à troca de personagem: o pedido 1194 tira o personagem do mundo e devolve a lista da conta (1195), e o 1020 entra de novo pela mesma conexão (`N/GameTcpListener.cs:154,823`; `N/ConnectionSession.cs`); a mensagem nova também não tem limite de taxa e custa uma leitura no banco.
- **Montagem da resposta:** `MonsterWorld.Poll` segura **um único lock global** do mundo (`H/MonsterWorld.cs:113,597-619`), varre os monstros do mapa (filtro de 450) e **todos os jogadores do servidor** (`PlayersNearLocked`, `H/MonsterWorld.cs:225-233`) — sem grade espacial. A cada 2 s por jogador, mais ~4 leituras no banco (`H/MonsterService.cs:20-46`).
- **Laço do mundo:** `MonsterWorldTicker` a 100 ms com `PeriodicTimer` (`H/MonsterService.cs:109-118`); `dt` limitado a 0,5 s; mortes, golpes de invocação em jogador e abates de invocação **gravam no banco dentro do laço** (`H/MonsterService.cs:122-166`).
- **Banco no caminho do golpe:** golpe normal em jogador faz ~5 leituras e 1 gravação (`H/WorldPvpService.cs:55-64,82,138`); habilidade em área em jogador faz, por alvo, 1 leitura + o golpe inteiro com gravação (`H/SkillService.cs:535-539`); cada passo de movimento lê e grava (`H/WorldService.cs:47,79`).
- **Teto duro de pacote:** tamanho total em 2 bytes (`N/PacketHeader.cs:9`), com conversão sem conferência em `N/GameTcpListener.cs:938` — numa resposta acima de 65.535 bytes o tamanho truncado aloca um vetor menor que a carga, a cópia lança exceção (`:887-890`) e a conexão é encerrada (`:135-138`): nada parcial é enviado, **o cliente cai** (a confirmar com teste).

**Não existe:** medida de tempo de tick, de fila, de mensagens/s ou bytes/s; métrica de coletor de lixo; teste com mais de 3 clientes (#103; `Documentation/PROJECT_STATUS.md:159`); ferramenta de carga (auditoria F e G); teto de jogadores por mapa ou evento fora do Chaos Castle (70, `P/ChaosCastleRules.cs:19`); exibição em níveis no cliente.

**Espera decisão do Diretor:** qualquer troca de transporte ou de modelo (consulta → envio); teto de população por mapa; orçamento de tick oficial; teste com pessoas de fora.

## Fundamentos

- **Consulta × envio.** Na consulta, a carga é clientes × frequência mesmo sem mudança, e o dado chega com até um intervalo + ida e volta de atraso (R05 §2(a), Hipótese da pesquisa). No envio, o servidor manda só o que mudou e só para quem vê (Albion, R05 [17]; a Riot mediu 100× a 10.000× em alguns casos ao trocar consulta por evento, R05 [30] — FPS 5×5, não MMO).
- **Tick e orçamento:** orçamento = 1000 ms ÷ taxa; aqui 100 ms. Tick acima do orçamento acumula atraso.
- **N²:** N jogadores juntos que se veem geram ~N² linhas de resposta por rodada de consulta; golpe em área com N atacantes e N alvos gera N² golpes (R05 §2(b)).
- **O que quebra primeiro é o servidor, não a banda:** fila de trabalho, banco no caminho do golpe, alocações e pausas do coletor (EVE, R05 [9][12]).
- **Medir por percentil:** p95/p99 do tempo de tick e de resposta; média esconde a travada (R05 [51]).
- Detalhes, referências de mercado e opções: `references/fundamentos.md`.

## Procedimento

1. **Pergunta.** Que evento, quantos jogadores no mesmo mapa, quantos se veem, que ritmo de golpes. Produz: cenário com N, N_vis, M (monstros visíveis), taxas por jogador.
2. **Estimar com o código de hoje** pelas fórmulas de `references/fundamentos.md` §3: mensagens/s, bytes/s por cliente e no total, comparações de visibilidade/s, operações de banco/s, golpes de área/s, tamanho da maior resposta contra 65.535. O que depende de medida fica como símbolo. Produz: tabela de estimativa (`templates/estimativa-de-carga.md`).
3. **Apontar o primeiro gargalo provável** (lock global, banco, pool de conexões, coletor, tamanho de pacote, fila do cliente) e o sinal que o confirmaria. Produz: hipóteses ordenadas, cada uma com a medida que a derruba.
4. **Definir o que medir** antes do teste (lista mínima em `references/fundamentos.md` §5), combinando a instrumentação com `telemetry-analytics` e o roteiro com `pvp-playtesting`. Produz: plano de medição.
5. **Ler a medição:** tick p50/p95/p99 por N; onde passou do orçamento; o que cresceu linear e o que cresceu quadrático. Produz: curva por N e o N em que quebra.
6. **Preparar alternativas** (nunca aplicar): para cada gargalo medido, as opções de `references/fundamentos.md` §6 com custo, risco, categoria (B ou A) e o que muda no protocolo. Produz: parecer para o Game Director; se tocar transporte ou modelo, ficha de decisão A (`decisao-estrategica`).

## Como analisar

- **Linear ou quadrático?** Para cada custo, escrever a fórmula em N. O que é N² decide o teto.
- **Onde está o lock?** Tudo o que passa por `MonsterWorld._lock` compete: consultas, movimentos, golpes, o tick. Utilização = soma (frequência × tempo segurando).
- **Onde está o banco?** Contar leituras e gravações por mensagem no código antes de medir; banco dentro do laço de 100 ms é suspeito número um.
- **Latência real do jogador:** idade do que ele vê ≈ intervalo de consulta + ida e volta + espera na fila do cliente + tempo no servidor. Calcular com os números do código e o RTT medido.
- **Justiça no PvP de clique** (Hipótese, R05 §2(a)): quem chega primeiro, com que posição o alcance é conferido, e se a ordem é reprodutível. Não importar compensação de latência de FPS sem medir.
- **Comparar alternativas** por custo, risco, categoria e o que exige de teste; a escolha é do arquiteto e, se mexer em arquitetura aprovada, do Diretor.

## Boas práticas e erros comuns

| Erro | Por que acontece | O que fazer |
|---|---|---|
| "Vamos trocar para UDP" | Folclore de jogo de tiro | Medir perda e travada no TCP primeiro (R05 [4][41]); troca é A |
| Estimar sem ler o código | Pressa | Contar consultas, leituras e gravações por mensagem com arquivo:linha |
| Olhar média de tick | Ferramenta mostra média | p95/p99 e máximo por minuto |
| Testar carga no servidor do Diretor | É o que está ligado | Cópia separada, porta e banco próprios (`pvp-playtesting`) |
| Esconder jogadores para aliviar | Parece barato | Exibição em níveis; esconder cria inimigo invisível (GW2, R05 [19]) |
| Achar que 3 clientes provam algo | Funcionou no teste | Escalar 3 → 10 → 30 → máximo, medindo cada degrau |
| Corrigir gargalo sem medir o próximo | Alívio imediato | Resolver um gargalo expõe o seguinte (EVE, R05 [12]) |

## Riscos

| Risco | Sinal que antecipa |
|---|---|
| Primeiro cerco cheio vira o teste de carga (comercial) | Evento anunciado sem ensaio acima de 3 clientes |
| Lock global do mundo vira gargalo | Tempo de consulta cresce com N mesmo sem banco lento |
| Banco no caminho do golpe trava o PvP | Latência de gravação p99 sobe junto com o número de golpes de área |
| Resposta passa de 65.535 bytes | Cliente desconecta quando muitos jogadores ficam visíveis; "Conexão … encerrada com erro" no log (`N/GameTcpListener.cs:128`) |
| Pausas do coletor no p99 | Picos de tick sem relação com o número de mensagens |
| Mudança de arquitetura sem dado | Proposta sem curva por N |

## Qualidade, aceitação e métricas

- **Bom trabalho:** toda fórmula com arquivo:linha de cada número; o que é medida está como símbolo; gargalos ordenados com a medida que os confirma; alternativas com categoria; nenhuma troca de arquitetura recomendada sem dado.
- **Pronto quando:** `checklists/validacao.md` está todo "sim".
- **Medir (mínimo, R05 §5.3):** tempo do tick e da consulta (p50/p95/p99/máx); espera na fila; mensagens e bytes por segundo por tipo; jogadores por mapa; latência de gravação p99; `dotnet.gc.pause.time`; RTT por cliente; rejeições por motivo.

## Arquivos de apoio

- `references/fundamentos.md` — leia ao estimar carga (fórmulas §3), ao escolher o que medir (§5), ao comparar alternativas (§6), ao pensar em justiça e tetos (§7–§8) e ao citar outro jogo (referências de mercado §9).
- `examples/cerco-com-n-jogadores.md` — leia antes da primeira estimativa: o cerco com N jogadores calculado com os intervalos reais do código.
- `templates/estimativa-de-carga.md` — use para toda estimativa ou relatório de medição.
- `checklists/validacao.md` — confira antes de entregar.

## Fontes

- `Documentation/Research/Competitivo/05_engenharia_multijogador_competitivo.md` (R05: §1, §2(a), §2(b), §4, §5.1, §5.3, §6; bibliografia [4][9][10][11][12][13][17][19][20][22][23][24][30][40][41][42][49][50][51]).
- `Documentation/Reports/2026-12-09_biblioteca_skills/AUDITORIA_SISTEMAS_COMPETITIVOS.md` (F, G); `Documentation/PROJECT_STATUS.md` §6 (P-10, P-14); `Documentation/PROTOCOL.md`; `Documentation/ARCHITECTURE.md`.
- Decisões #21, #65, #72, #103, #118.

## Histórico

| Data | O que mudou | Por quê |
|---|---|---|
| 2026-12-09 | Criação (v1.0) | Missão da biblioteca de skills; escala e medição eram lacuna (auditoria I: arquiteto sem padrão de escala) |
| 2026-12-09 | v1.1: resposta acima de 65.535 bytes derruba a conexão (exceção na cópia), não corrompe o quadro; ressalva "em alguns casos, FPS" no número da Riot; marcas `(trecho)` e `(C)` nas fontes; item do filtro de design na checklist | Revisão do `qa-security-engineer` de 2026-12-09 (M1, L8) |
| 2026-12-09 | Versão 1.2: lista do chão limitada ao mapa do personagem, 450 unidades e 300 entradas (#191); citações `arquivo:linha` deslocadas pelo código das #189 a #191 (sem commit) corrigidas pela comparação linha a linha com o último commit; nenhum texto mudou | Decisão #191 (aplicada, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
| 2026-12-09 | Versão 1.3: "Estado no projeto" com o "Selecionar personagem" (#192): a conexão sobrevive à troca de personagem (1194/1195); citações `arquivo:linha` recalculadas a partir do último commit (comparação linha a linha, sem deslocar duas vezes), cobrindo o código das #189 a #192 sem commit | Decisão #192 (aplicada, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
| 2026-12-09 | Versão 1.4: Citações `arquivo:linha` recalculadas a partir do último commit, cobrindo o código das #193 a #196 sem commit (duas armas, habilidades no clique, lojas); as que caíram em linha mudada foram conferidas à mão; nenhum texto mudou | Decisões #193 a #197 (aplicadas, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
| 2026-12-09 | Versão 1.5: Citações `arquivo:linha` recalculadas a partir do último commit (`5808e45`), cobrindo o código da #198 e da #199 sem commit (`SkillService.cs`, `ClassicSkills.cs`, `Game.Skills.cs`); nenhum texto mudou | Decisões #198 e #199 (aplicadas, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
