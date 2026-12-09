---
name: database-persistence
description: Analisar a persistência do MU Classic Evolution com segurança - transações e isolamento no PostgreSQL, concorrência otimista no EF Core (xmin), onde nasce duplicação de item e de Zen (troca, loja pessoal, baú, chão, desconexão, duas conexões), idempotência, livro-razão de itens, gravação diferida × a cada ação, o que se perde num reinício, migração e backup. Use ao mexer em fluxo que move item ou Zen, em gravação, migração ou cópia do banco.
user-invocable: false
---

# database-persistence — persistência segura

## Identificação

| Campo | Valor |
|---|---|
| Nome | `database-persistence` |
| O que é | Como ler um fluxo de valor no servidor, achar as janelas de corrida e de perda, e conferir técnicas de transação, concorrência, registro, migração e cópia — sem decidir a adoção |
| Agentes responsáveis | `backend-multiplayer-engineer` (fluxos e gravações), `software-architect` (política de persistência, adoção de técnica), `qa-security-engineer` (teste de corrida e de queda) |
| Última revisão | 2026-12-09 |
| Versão | 1.4 |

## Finalidade

"Equipamentos relevantes e valiosos" e "economia ativa entre jogadores" (diretriz do Diretor de 2026-12-09, oficialização pendente) só valem se item e Zen não forem duplicados nem perdidos. Hoje o servidor grava a cada passo, sem transação explícita nem controle de concorrência, e muita coisa vive só em memória. Duplicação é o pior incidente de economia e quase sempre nasce de concorrência ou de falha no meio de uma transferência (R05 §1 item 9). Esta skill ensina a percorrer um fluxo com arquivo:linha, nomear cada janela, escrever o teste que a reproduziria e preparar as opções para o arquiteto — adotar qualquer técnica é decisão dele, e do Diretor quando mudar arquitetura aprovada.

## Use quando / Não use quando

**Use quando:** for criar ou revisar fluxo que move item ou Zen (troca, loja, baú, chão, NPC, máquina do Caos, morte, evento, correio); investigar suspeita de duplicação ou sumiço; mudar quando ou como se grava; escrever ou aplicar migração; planejar cópia e restauração; listar o que um reinício perde.

**Não use quando:**
- for responder a um incidente de duplicação (congelar, medir, remover, comunicar, punir): `live-operations` e o roteiro econômico de `mmorpg-economy`;
- for o efeito econômico de uma torneira ou sumidouro: `mmorpg-economy`;
- for trapaça pelo cliente (movimento, alcance, recarga): `server-authority-anticheat`;
- for relógio, estado e reinício de **eventos**: `event-scheduling` (aqui só o que se perde no banco);
- for o que registrar para análise: `telemetry-analytics`;
- for o procedimento de revisão de um diff: `revisar-seguranca` (passo 5, duplicação) e `revisar-codigo`.

## Estado no projeto

Conferido no código em 2026-12-09. `H/` = `Server/src/MuClassicEvolution.Server.Host/`; `P/` = `Server/src/MuClassicEvolution.Server.Persistence/`.

**Aprovado:** PostgreSQL definitivo (#20); troca que "passa itens e Zen de uma vez" (#95); loja pessoal em memória (#96); baú da conta (#69) com senha e trava do item oferecido (#110); chão em memória, some em 2 min (#63); Zen do abate como pilha no chão (#191, aplicada, aguardando o Diretor ver no jogo).

**Implementado:**
- EF Core 10 com Npgsql 10; fábrica de contextos, cada operação de serviço abre o seu (`H/Program.cs:10`; ex.: `H/ItemService.cs:91`); 10 tabelas (`P/MuDbContext.cs:11-32`); 25 migrações em `P/Migrations/`, aplicadas na inicialização em qualquer ambiente (`H/DevelopmentSeed.cs:23`, chamado em `H/Program.cs:90`).
- **Nenhuma transação explícita, nenhum token de concorrência** (busca por `BeginTransaction`, `IsConcurrencyToken`, `xmin`, `IsolationLevel` sem resultado em `Server/`). Cada `SaveChangesAsync` sozinho é atômico (transação implícita do EF Core, fonte nova em `references/fundamentos.md` §9); o que não é protegido é a **leitura** que decidiu, feita antes, em outro contexto.
- **Gravação a cada passo:** movimento (`H/WorldService.cs:79`), golpe (`H/WorldPvpService.cs:138,166`), troca (`H/TradeService.cs:231`), loja (`H/PersonalStoreService.cs:152`), baú (`H/VaultService.cs:75,134,167`).
- **Primeiro crédito de Zen por soma no banco** (#191): pegar a pilha de Zen grava `Zen = Zen + pilha` numa instrução (`H/ItemService.cs:147-148`), sem regravar o valor lido; a pilha sai do chão sob a trava do registro (só uma pegada passa) e só volta ao chão se a gravação não foi confirmada (`H/ItemService.cs:152-156`). O abate deixou de gravar o Zen absoluto. Os outros escritores de `Characters.Zen` (loja, troca, baú, morte, loja pessoal, viagem, guilda) seguem gravando o valor lido antes (P-02). Sem teste de serviço com banco (P-09); provado só pela sonda ao vivo (`Documentation/Reports/2026-12-09_zen_no_chao/REVISAO_QA.md`).
- **Recarga conferida e gravada sem atomicidade** (`H/SkillCooldownRegistry.cs:19-24`), em memória. Pedidos de uma conexão são processados em série; a corrida exige uma segunda conexão com o mesmo personagem, hoje aceita (P-01). A confirmar com teste.
- **Sair do mundo não grava nada a mais** (#192, "Selecionar personagem", aplicada, aguardando o Diretor ver no jogo): é o mesmo caminho do fim da conexão (`Server/src/MuClassicEvolution.Server.Network/GameTcpListener.cs:154`); a posição já está gravada a cada passo, HP e MP vivem só em memória, e a lista de personagens é relida do banco (`H/LoginService.cs:35-41`).
- **Problemas registrados:** P-01 (duas conexões do mesmo personagem aceitas), P-02 (sem concorrência), P-03 (chão: item criado antes de gravar a remoção; pegar tira do chão antes de gravar — `H/ItemService.cs:100-104,116-130`), P-04, P-05 (troca não fecha ao sair ou morrer: `TradeService.Close` não tem chamador fora do serviço), P-06 (o mesmo item na loja e na troca: `H/TradeService.cs:177-183` não olha a loja), P-07 (`Documentation/PROJECT_STATUS.md` §6).

**Vive só em memória e se perde num reinício** (lista completa com arquivo:linha em `references/fundamentos.md` §6): guerra de guildas (`H/GuildWarService.cs:31-33`), cerco em andamento — selo, quem defende, atacantes (`H/CastleSiegeService.cs:24-36`), fases do Blood Castle, Devil Square e Chaos Castle (`H/BloodCastleService.cs:48-50`; `H/DevilSquareService.cs:29-31`; `H/ChaosCastleService.cs:40-42`), controles e buffs (`H/ActiveControlRegistry.cs:21-22`; `H/ActiveBuffRegistry.cs:16`), recargas, HP/MP/AG/SD, itens e pilhas de Zen no chão, trocas e lojas abertas, party.

**Não existe:** cópia de segurança nem restauração ensaiada (`Documentation/PROJECT_STATUS.md:154`); livro-razão de itens; identificador de item preservado ao passar pelo chão (o item vira `GroundItem` com id novo e renasce com outro id ao ser pego: `H/GroundItemRegistry.cs:127`; `H/ItemService.cs:128`); chave de idempotência; teste com banco de verdade (P-09; os testes de troca e loja usam só as regras).

**Espera decisão:** política de transação e de concorrência (arquiteto; Diretor se mudar arquitetura aprovada); gravação diferida; persistir estado de evento; sessão única (P-01): **categoria A hoje** — recusar o segundo login como no original seria B (relatório `Documentation/Reports/2026-12-05_teste_central_de_comando.md:70`), mas a regra do original ainda não foi confirmada e a escolha (recusar o novo × derrubar o antigo) muda o que o jogador sente; na dúvida entre duas categorias vale a mais alta (`Documentation/Workflows/GOVERNANCA.md` §2, Fronteiras); vira B quando a recusa como no original for confirmada; ferramenta de cópia e hospedagem.

## Fundamentos

- **Transação** = tudo entra ou nada entra. No PostgreSQL o padrão é Read Committed: cada comando vê o que já estava confirmado; não impede que outro contexto mude a linha entre a leitura e a gravação (R05 [43]).
- **Atualização perdida:** dois contextos leem Zen = Z, cada um grava Z ± x; o último apaga o primeiro. O EF Core grava o **valor absoluto** calculado da leitura velha; atualizar uma linha que existe nunca "falha" sem token.
- **Concorrência otimista:** token no `WHERE`; zero linhas afetadas → `DbUpdateConcurrencyException`; no PostgreSQL o token usual é `xmin` (R05 [45][46]).
- **Duplicação** nasce de: leitura velha que decide (corrida), efeito em memória antes da gravação (chão), duas gravações separadas para um movimento de valor, e repetição do mesmo pedido.
- **O que só está em memória some** num reinício; com gravação diferida, perde-se até um intervalo (R05 [28]).
- Detalhes, mercado e opções: `references/fundamentos.md`.

## Procedimento

1. **Escolher o fluxo de valor** e listar todos os caminhos que mexem nas mesmas linhas (o mesmo personagem, o mesmo item, a mesma conta). Produz: mapa de escritores concorrentes, com arquivo:linha.
2. **Percorrer passo a passo** (`templates/analise-de-fluxo.md`): cada leitura, cada decisão, cada efeito em memória, cada `SaveChangesAsync`. Produz: tabela de passos.
3. **Marcar as janelas:** entre a leitura que decide e a gravação; entre o efeito em memória e a gravação; entre duas gravações; o que acontece se o pedido vier duas vezes, de duas conexões, ou se o servidor cair no meio. Produz: lista de janelas com "o que o atacante ou o azar ganha".
4. **Classificar cada janela:** duplica, some, transfere a mais (paga duas vezes) ou corrompe (grade, pilha). Produz: gravidade.
5. **Escrever o teste que reproduziria** (banco de verdade, separado do Diretor; contextos paralelos ou duas conexões; soma de itens e Zen antes e depois). Produz: roteiro de teste, **sem a correção**.
6. **Preparar as opções** (transação com isolamento, `xmin`, `SELECT … FOR UPDATE`, ordem de travas, idempotência, livro-razão), com custo e risco. Produz: parecer para o arquiteto; nada aplicado.

## Como analisar

- **Quem mais escreve nesta coluna?** O EF Core grava só as colunas cujo valor mudou: movimento (`PositionX/Y`) em paralelo com a troca (`Zen`) não conflita; `Zen` com `Zen`, sim. Procurar todos os `SaveChangesAsync` que tocam `Characters.Zen`, `Items.CharacterId`, `Accounts.VaultZen`: monstros, laço do mundo, PvP do atacante sobre o alvo, troca do parceiro, compra na loja do outro.
- **A decisão usa dado lido onde?** Leitura em memória (registro) e gravação no banco são duas fontes; leitura de um contexto e gravação de outro, também.
- **A soma se conserva?** Para cada fluxo, a soma de Zen e a contagem de itens antes e depois devem fechar; escrever a invariante.
- **Conexões:** uma conexão é processada em série (`Server/src/MuClassicEvolution.Server.Network/GameTcpListener.cs:164-528`); corrida exige duas conexões (os dois lados de uma troca, P-01) ou um caminho de fundo (o laço do mundo).

## Boas práticas e erros comuns

| Erro | Por que acontece | O que fazer |
|---|---|---|
| "Não tem transação, então nada é atômico" | Exagero | Um `SaveChangesAsync` é atômico; o furo é a leitura velha e as gravações separadas |
| Criar o efeito em memória antes de gravar | Ordem natural do código | Gravar primeiro; efeito em memória só depois do sucesso (P-03) |
| Conferir saldo no objeto carregado e gravar o valor absoluto | EF facilita | Token de concorrência ou atualização relativa; repetir em conflito |
| Testar corrida com banco em memória | É o que os testes têm | Corrida só se reproduz com PostgreSQL de verdade |
| Afirmar duplicação lida no código | Parece óbvio | "A confirmar com teste" até reproduzir |
| Migração aplicada na inicialização em produção | Já é assim no desenvolvimento | Script ou pacote revisado, identidade própria (R05 [47]) |
| Cópia nunca restaurada | "Temos backup" | Restauração ensaiada em outra máquina (R05 [44]) |

## Riscos

| Risco | Sinal que antecipa |
|---|---|
| Duplicação de Zen ou item pela troca/loja (comercial: confiança) | Soma de Zen sobe sem torneira; item igual com dois donos no registro |
| Item que some (chão, falha de gravação) | Reclamação "peguei e sumiu"; exceção de gravação no `ILogger` |
| Pagamento duplo ou perdido | Comprador cobrado sem item; vendedor sem o Zen |
| Reinício apaga guerra, cerco ou taxa de evento | Servidor reiniciado durante evento |
| Migração com perda de dado | Migração de dados (ex.: `20261202142642_MoveCharactersToRealLorencia`) sem cópia antes |
| Sem rastreio para remover o duplicado | Incidente sem como achar a origem (R05 [15][27]) |

## Qualidade, aceitação e métricas

- **Bom trabalho:** cada passo com arquivo:linha; escritores concorrentes listados; cada janela com tipo, ganho e teste; nada afirmado sem reprodução; opções com custo e categoria; nenhuma correção escrita.
- **Pronto quando:** `checklists/validacao.md` está todo "sim".
- **Medir depois (com `telemetry-analytics`):** Zen total e itens raros antes e depois de cada evento e por dia; exceções de gravação e de concorrência por fluxo; latência de gravação p99; tempo de restauração ensaiado (R05 §5.1 itens 18–20, §5.2 itens 25–26).

## Arquivos de apoio

- `references/fundamentos.md` — leia ao escolher técnica (isolamento, `xmin`, idempotência, livro-razão §2–§5), ao listar o que se perde num reinício (§6), ao planejar migração e cópia (§7) e ao citar outro jogo (§8).
- `examples/troca-entre-jogadores.md` — leia antes da primeira análise: a troca real, passo a passo, com as janelas e os testes.
- `templates/analise-de-fluxo.md` — use para toda análise de fluxo de valor.
- `checklists/validacao.md` — confira antes de entregar.

## Fontes

- `Documentation/Research/Competitivo/05_engenharia_multijogador_competitivo.md` (R05: §1 itens 9–10, §2(d), §3 linhas de corrida e duplicação, §4, §5.1 18–20, §5.2 25–26; bibliografia [15][17][26][27][28][43][44][45][46][47][48]).
- `Documentation/Research/Competitivo/04_economia_monetizacao_retencao_operacao.md` (R04: §2d, §4b; [7][78][81][82]).
- `Documentation/Reports/2026-12-09_biblioteca_skills/AUDITORIA_SISTEMAS_COMPETITIVOS.md` (B, D, F); `Documentation/PROJECT_STATUS.md` §6 (P-01 a P-07, P-09).
- Decisões #20, #63, #69, #95, #96, #110. Fonte nova: Microsoft Learn, "Transactions - EF Core" (`references/fundamentos.md` §9).

## Histórico

| Data | O que mudou | Por quê |
|---|---|---|
| 2026-12-09 | Criação (v1.0) | Missão da biblioteca de skills; P-02/P-03 e a falta de cópia eram lacuna sem dono (auditoria F, I) |
| 2026-12-09 | v1.1: J1 só vale com Zen na troca e conflito é por coluna, não por linha; J3 pode criar ou destruir Zen; J4 nos dois casos; J5 respondido pela leitura; ressalva de P-01 na recarga; sessão única com uma categoria (A hoje, pela regra da dúvida); marcas `(trecho)` e `(C)` nas fontes e ressalva do `xmin` | Revisão do `qa-security-engineer` de 2026-12-09 (M3, M4, M5, L5, L6, L7, L10, L11) |
| 2026-12-09 | Versão 1.2: "Estado no projeto" com o Zen do abate no chão (Zen ou item, 50%, crédito ao pegar): primeiro crédito de Zen por soma no banco; pilhas de Zen somem no reinício; citações `arquivo:linha` deslocadas pelo código das #189 a #191 (sem commit) corrigidas pela comparação linha a linha com o último commit; nenhum texto mudou | Decisão #191 (aplicada, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
| 2026-12-09 | Versão 1.3: "Estado no projeto" com o "Selecionar personagem" (#192): sair do mundo não grava nada a mais; citações `arquivo:linha` recalculadas a partir do último commit (comparação linha a linha, sem deslocar duas vezes), cobrindo o código das #189 a #192 sem commit | Decisão #192 (aplicada, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
| 2026-12-09 | Versão 1.4: Citações `arquivo:linha` recalculadas a partir do último commit, cobrindo o código das #193 a #196 sem commit (duas armas, habilidades no clique, lojas); as que caíram em linha mudada foram conferidas à mão; nenhum texto mudou | Decisões #193 a #197 (aplicadas, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
