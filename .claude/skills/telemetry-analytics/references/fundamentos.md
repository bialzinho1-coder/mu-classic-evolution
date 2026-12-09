# telemetry-analytics — fundamentos

Leia ao montar o catálogo de eventos, ao estimar custo ou ao ler números. O que é "do projeto" foi conferido em 2026-12-09 (arquivo:linha no `SKILL.md` e no exemplo). O que é de fora vem das pesquisas (relatório e número da bibliografia) ou está marcado **Hipótese**. Nada aqui escolhe ferramenta: a pesquisa 05 só registra que existem.

Marcas nas citações: `(trecho)` = fonte lida só pelo trecho da busca no relatório de pesquisa; não sustenta sozinha uma recomendação. `(C)` = relato ou fórum.

## 1. Conceitos com definição operacional

| Conceito | Definição operacional | Exemplo no projeto |
|---|---|---|
| Log | Texto para uma pessoa ler; pode ter campos nomeados, mas não é feito para consulta | `logger.LogInformation("{Attacker} derrotou {Target}…")` |
| Evento estruturado | Registro com nome e campos fixos (quem, onde, quando, o quê, contexto), um por acontecimento, gravado onde se possa consultar | "abate em PvP" com id do matador, da vítima, mapa, habilidade, tipo de conflito |
| Métrica | Número agregado no tempo: contador, contador que sobe e desce, medidor, histograma (`System.Diagnostics.Metrics`, .NET 6+) [05: 51] | Duração do tick (histograma), jogadores por mapa (medidor) |
| Cardinalidade | Quantas combinações de etiquetas uma métrica tem; acima de ~1.000 a ferramenta precisa filtrar; identificador de jogador é log ou evento, não etiqueta [05: 51] | Rejeições por motivo: sim; rejeições por jogador: evento |
| Percentil | p95 = 95% das medidas ficam abaixo; para tempo, ler p50/p95/p99 e máximo [05: 51] | Tick de 100 ms do `MonsterWorldTicker` |
| Evento de valor | Acontecimento raro e importante, guardado inteiro: item, Zen, abate em PvP, aprimoramento, troca de dono | Guardar 100% |
| Evento de alta frequência | Movimento, consulta de monstros (5×/s por cliente) | Amostrar ou agregar (Hipótese de prática, 05 §2(f)) |
| Coorte | Grupo definido por um dia ou por um acontecimento comum (ex.: personagens criados em 09/12) | Base de D1/D7/D30 (`player-retention`) |
| Intervalo de confiança | Faixa onde o valor real provavelmente está, dado o n | Ver §4 |

## 2. Catálogo mínimo: o que as outras skills pedem

Cada linha cita a skill e a seção do `SKILL.md` onde o pedido está (§Qualidade = "Qualidade, aceitação e métricas"; conferidas em 2026-12-09). A seção, e não o número da linha, para a referência não quebrar quando a outra skill for editada. O nome do evento é ilustrativo.

| Evento ou métrica | O que precisa trazer | Quem pede |
|---|---|---|
| `pvp.abate` (abate com contexto) | matador, vítima, classes, níveis, mapa e posição, habilidade final, tipo de conflito (mundo, guerra, hostilidade, cerco, Chaos Castle), PK antes e depois, penalidade aplicada, item caído | `competitive-pvp` §Qualidade e §Use quando; `pvp-balancing` §Qualidade; `guild-territorial-warfare` §Qualidade; `ranking-matchmaking` §Qualidade; `player-retention` §Qualidade; pesquisa 02 §5; pesquisa 05 pergunta 28 |
| `combate.golpe` (dano por habilidade) | atacante, alvo (jogador ou monstro), habilidade, dano antes e depois de SD e teto, crítico, excelente, esquiva, bloqueio, controle aplicado | `pvp-balancing` §Qualidade (SD absorvido, golpes no teto, TTK); `combat-design` §Qualidade (usos, acerto, segundos de controle, % de abates); pesquisa 03 §6 |
| `sessao.inicio` / `sessao.fim` | conta, personagem, hora, motivo de saída; sem IP salvo de propósito sem decisão | `player-retention` §Estado no projeto e §Qualidade (D1/D7/D30, DAU/MAU, churn); pesquisa 04 §3c |
| `economia.zen` (fluxo) | personagem, origem ou destino (monstro, NPC, evento, morte, taxa, cofre…), valor, saldo | `mmorpg-economy` §Procedimento e §Qualidade (Zen criado e destruído por origem, massa ativa); `castle-siege` §Qualidade (renda do cofre, saques); pesquisa 04 "Métricas a observar" |
| `item.fluxo` | id do item, origem (drop, mistura, evento, loja), destino (troca, loja pessoal, chão, baú, destruição) | `mmorpg-economy` §Qualidade (anomalias de troca); `live-operations` §Qualidade; pesquisa 05 pergunta 25 (livro-razão: `database-persistence`) |
| `item.aprimoramento` | personagem, item, nível antes, joia ou máquina, chance, Sorte, resultado, nível depois, Zen e taxa | `itemization-design` §Qualidade (tentativas e resultados por degrau, itens destruídos); `game-monetization` §Riscos e §Qualidade; pesquisa 04 "Itens destruídos por aprimoramento" |
| `evento.participacao` | ocorrência (evento + horário previsto), personagem, guilda, faixa, colocação, prêmio | `world-bosses-events` §Qualidade; `classic-progression` §Qualidade (participação por faixa); pesquisa 02 §5 |
| `evento.ocorrencia` | horário previsto e real, início, fim, cancelamento, reinício | `event-scheduling` (Qualidade) |
| `cerco.*` | inscritas, pontos e marcas, jogadores por lado por minuto, estruturas caídas, selos tentados e interrompidos, dono | `castle-siege` §Qualidade; pesquisa 01 §5 |
| `guilda.*` | guerras declaradas, aceitas, placares; hostilidades; guildas criadas e dissolvidas | `guild-territorial-warfare` §Qualidade |
| `progressao.nivel` | personagem, classe, nível, horas jogadas até o nível | `classic-progression` §Qualidade; `player-retention` §Qualidade |
| Métricas de servidor | tick (histograma), atraso de fila, mensagens e bytes por tipo, jogadores por mapa, latência de gravação, pausa do coletor, rejeições por motivo, RTT | `multiplayer-netcode-performance` §Procedimento; pesquisa 05 §5.3; `pvp-playtesting` §Estado no projeto |
| Receita, conversão, pagantes | — | `game-monetization` §Use quando e §Qualidade — só se o Diretor aprovar monetização (hoje não aprovada) |

## 3. Métricas de servidor (de `System.Diagnostics.Metrics`, sem escolher coletor)

- Instrumentos: contador, contador que sobe e desce, medidor, histograma; até 3 etiquetas sem alocação; registrar custa menos de 10 ns sem coletor e dezenas a centenas de ns com coletor [05: 51].
- Do runtime (.NET 9+): `dotnet.gc.pause.time`, `dotnet.gc.collections` por geração [05: 50] (trecho).
- OpenTelemetry .NET: rastreamento, métricas e logs estáveis, Apache-2.0 [05: 52] (trecho). Só conhecimento: adotar é decisão do arquiteto (e A se for dependência nova).
- Lista mínima e leitura: pesquisa 05 §5.3. As perguntas de capacidade (p50/p95/p99 do laço com 3, 10, 30, 60 clientes) estão em 05 §5.1 perguntas 1-7 e na skill `multiplayer-netcode-performance`.

## 4. Amostragem, tamanho de amostra e leitura honesta

- **Guardar tudo** o que tem valor (item, Zen, abate em PvP, aprimoramento, troca de dono); **amostrar ou agregar** o de alta frequência (movimento, consulta). Prática comum sem fonte A lida (05 §2(f): Hipótese).
- **Intervalo de uma proporção** (aproximação normal, 95%): p ± 1,96·√(p(1−p)/n). Para p = 50%: n = 30 → ±18 pontos; n = 100 → ±10; n = 400 → ±5; n = 1.000 → ±3. Uma taxa de vitória de 55% com n = 100 não se distingue de 50%.
- **Zero ocorrências em n tentativas**: o limite superior de 95% é cerca de 3/n ("regra de três"). Zero duplicações em 100 trocas testadas não prova que a chance é baixa.
- **Percentil alto precisa de muitas medidas**: com 100 medidas, o p99 é praticamente o máximo. Ler p99 só com milhares de medidas por janela.
- **Matriz de confrontos**: n por célula, não no total; 16 classes dão 136 pares (com espelho). A pesquisa 03 §6 pede número de partidas e de jogadores distintos por célula; um jogador só pode dominar uma célula.
- **Confusão**: separar por faixa de nível e de equipamento, horário, evento ativo; comparar coortes do mesmo período.
- **Simulação × jogo**: segundo o trecho de busca de [05: 61] (PDF ilegível, não lido), simulação não substitui jogadores reais; a conclusão é razoável, mas a fonte não a sustenta sozinha; a skill `pvp-playtesting` cuida do Monte Carlo.
- **Escreva o que não dá para concluir.** Relatório sem n, sem intervalo e sem "inconclusivo" quando cabe não passa na checklist.

## 5. Privacidade e retenção (levar a especialista)

- Endereço IP e data e hora de acesso aparecem como dado pessoal em material acadêmico sobre a LGPD [05: 59] (grau B, trecho).
- O Marco Civil (Lei 12.965/2014, art. 15) obriga o provedor de aplicação constituído como pessoa jurídica com fins econômicos a guardar registros de acesso por 6 meses [05: 58] (fontes secundárias, trecho).
- Como conciliar essa guarda com minimização e eliminação da LGPD, e por quanto tempo guardar telemetria de jogo, **não foi pesquisado a fundo e é ponto para especialista** (05 §2(f), §6). Esta skill não dá parecer.
- No projeto: o servidor já escreve o IP no log em 12 pontos, 11 deles no nível padrão (`N/GameTcpListener.cs:94,108,124,137,154` na conexão; `:830` no login, com o nome de usuário; `:851` e `:876` na criação de conta e de personagem; `:783` na entrada no mundo, com o nome do personagem; `:691` e `:714` em cada ataque e habilidade em monstro; `:164`, por pacote, só em `Debug`). O log **liga IP a usuário e a personagem**, sem prazo nem rotação conhecidos. Testadores devem ser avisados do que é coletado (05 pergunta 24).
- Regras de trabalho: nunca pôr dado pessoal em URL ou em busca externa; minimizar campos; separar identificador de jogador de dado de jogo quando possível (Hipótese de prática).

## 6. Custo no caminho do golpe

- O golpe em jogador (`H/WorldPvpService.cs:81-172`) já consulta o banco no começo (`:84`) e grava no fim (`:140` ou `:168`). Um registro a mais é pequeno perto disso, **mas não foi medido**; e o caminho do golpe já tem um registro de texto por ataque e por habilidade em monstro (`N/GameTcpListener.cs:691,714`, nível `Information`), custo que também precisa ser medido; o que pesa é formatar texto, alocar e escrever de forma síncrona em volume (Hipótese).
- Medida de métrica: menos de 10 ns sem coletor; dezenas a centenas com coletor [05: 51].
- Regra prática: no caminho do golpe, montar o evento com valores que já estão na mão; nada de consulta extra só para o registro; escrita fora da linha do jogo (05 §4 "Laço de jogo sem espera de E/S", [17]). Medir o p99 do golpe antes e depois.

## 7. Referências de mercado

| Jogo / estúdio | Época | O que fez | O que deu errado ou ressalva | Fonte |
|---|---|---|---|---|
| Riot (VALORANT) | Moderno (2020) | Tempo de CPU por subsistema num armazém de dados, painéis por rodada; contenção só apareceu com 100+ instâncias | — | 05 [30] |
| Riot (névoa de guerra) | Moderno (2020) | Painel de relevância por mapa e personagem; robôs a cada versão | — | 05 [29] |
| New World | Moderno (2021) | 23 milhões de eventos por minuto | Volume e custo de infraestrutura grandes (trecho) | 05 [23] (trecho) |
| Albion Online | Moderno (2016) | Logs do servidor para pilha de busca | Chamaram o meio de "pouco confiável"; ferramentas próprias ao lado | 05 [17] |
| Halo 3 | Clássico (2007) | Mapas de calor públicos de abates | Lançado como "beta" por não saber a carga no banco; precisa da posição dos dois em cada abate | 05 [63] (B, trecho) |
| EVE Online | Moderno | Relatório econômico mensal (massa monetária, torneiras e sumidouros) | — | 04 [2] |

Não há lista oficial de campos de evento de um MMO nas fontes (05 §2(f): Hipótese).

## 8. Padrões e antipadrões

Padrões: ficha com pergunta; evento depois da gravação; id estável; percentil; n e intervalo no relatório; guardar tudo o que tem valor; medir o custo do próprio registro.
Antipadrões: etiqueta de métrica com cardinalidade ilimitada [05: 51]; registrar antes de gravar; log de texto como base de decisão; dado pessoal sem prazo; concluir de n pequeno; painel sem dono.

## 9. Fontes

Pesquisa 05 (§1 item 13; §2(f); §4; §5.1; §5.2; §5.3; [17][23][29][30][50][51][52][58][59][61][63]); pesquisa 04 (§3c; "Métricas a observar"; [2]); pesquisas 01 §5, 02 §5, 03 §6. A fórmula do intervalo de uma proporção e a "regra de três" são estatística básica, não dado de jogo. Não houve fonte externa nova nesta skill.
