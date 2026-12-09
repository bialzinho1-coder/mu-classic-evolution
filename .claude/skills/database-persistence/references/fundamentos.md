# database-persistence — fundamentos

> Conhecimento extenso da skill. Código conferido em 2026-12-09. `H/` = `Server/src/MuClassicEvolution.Server.Host/`, `P/` = `Server/src/MuClassicEvolution.Server.Persistence/`. Referências: `Documentation/Research/Competitivo/05_engenharia_multijogador_competitivo.md` (**R05 [n]**) e `04_economia_monetizacao_retencao_operacao.md` (**R04 [n]**). Nada aqui é decisão: adotar técnica é do arquiteto (`software-architect`), e do Diretor quando mudar arquitetura aprovada.

Marcas nas citações: `(trecho)` = fonte lida só pelo trecho da busca no relatório de pesquisa; não sustenta sozinha uma recomendação. `(C)` = relato ou fórum.

## 1. Transação e isolamento no PostgreSQL (R05 [43])

| Nível | O que garante | O que não garante | Custo |
|---|---|---|---|
| Read Committed (padrão) | Cada comando vê só o confirmado | Duas leituras na mesma transação podem ver valores diferentes; leitura-depois-gravação de outro contexto passa por cima | Nenhum |
| Repeatable Read | A transação vê um retrato fixo; gravar numa linha que outro mudou dá erro de serialização | Anomalias entre linhas diferentes | Repetir a transação no erro 40001 |
| Serializable | Resultado igual a alguma ordem em série | — | Mais erros 40001; repetir sempre |
| `SELECT … FOR UPDATE` | Trava as linhas lidas até o fim da transação | — | Espera; impasse se duas transações travam em ordens opostas (travar sempre na mesma ordem, ex.: menor id primeiro) |

**Como medir:** exceções de serialização e de impasse por fluxo; tempo esperando trava.

**No EF Core:** sem transação do usuário, cada `SaveChangesAsync` grava tudo numa transação implícita — tudo ou nada (Microsoft Learn, fonte nova §9). Leituras feitas antes, no mesmo contexto, **não** estão nessa transação. Transação explícita: `Database.BeginTransactionAsync(IsolationLevel…)`; não combina com estratégia de repetição automática sem cuidado (mesma fonte).

## 2. Concorrência otimista no EF Core (R05 [45][46] (trecho: [46]))

- Propriedade marcada como token entra no `WHERE` do `UPDATE`/`DELETE`; zero linhas → `DbUpdateConcurrencyException`; o código recarrega e decide (repetir, recusar).
- No PostgreSQL, o token usual é a coluna de sistema `xmin`, que muda a cada atualização da linha (Npgsql, R05 [46] (trecho)); o R05 (linha 204) repassa uma ressalva de lista de discussão, grau C, sobre a volta do contador e tabelas particionadas — conferir antes de adotar. Não exige coluna nova; exige configurar o modelo e uma migração.
- **O que o projeto já tem sem token:** apagar ou atualizar uma linha **que não existe mais** já dá `DbUpdateConcurrencyException` (o EF confere linhas afetadas). Por isso duas retiradas do mesmo item do baú ou duas largadas do mesmo item falham no segundo `SaveChanges` — mas o que foi feito em memória antes continua feito (§4, chão).
- **O que fica descoberto:** atualização de linha que existe (Zen, `VaultZen`, pilha, `CharacterId` do item) grava o valor calculado da leitura velha → atualização perdida.
- Alternativa sem token: atualização relativa no banco (`ExecuteUpdate` com `Zen = Zen - x WHERE Zen >= x`), que confere e grava num comando só.

## 3. Onde nasce duplicação (portas) e como se fecha cada uma

| Porta | Mecanismo | Neste projeto | Fechamentos conhecidos (R05 §2(d), §4) |
|---|---|---|---|
| Troca | Leitura velha + aplicação; dois confirmes; mudança durante a execução | `H/TradeService.cs:187-237` — passo a passo em `examples/troca-entre-jogadores.md` | Transação com trava das duas linhas de personagem na mesma ordem, ou token; sessão marcada "executando" sob o lock; idempotência por sessão |
| Loja pessoal | Dois compradores; item também na troca (P-06) | `H/PersonalStoreService.cs:126-166`; `H/TradeService.cs:177-183` não olha a loja | Tirar o item da loja sob lock **antes** de gravar (reserva) e devolver em falha; trava cruzada loja × troca |
| Baú | Zen da conta lido e gravado por dois personagens da mesma conta (P-01) | `H/VaultService.cs:156-170` | Token em `Account`; atualização relativa; sessão única |
| Chão | Efeito em memória antes da gravação | Largar cria o item no chão antes de apagar (`H/ItemService.cs:100-104`); pegar tira do chão antes de gravar (`:115,128`) (P-03) | Gravar primeiro, efeito em memória depois; em falha, desfazer (`Restore`) |
| Desconexão | Pedido no meio quando o cliente cai | O processamento continua mesmo com o cliente fora (o cancelamento é o do servidor); um `SaveChanges` por fluxo é atômico | Confirmar no teste; cuidar de fluxos com duas gravações |
| Duas conexões | O mesmo personagem processa em paralelo | Aceito (P-01; `H/WorldService.cs:17-39`) | Sessão única: nova entrada derruba a antiga |
| Reinício | Estado em memória some | §6 | Persistir o que tem valor; devolver o que estava reservado |
| Repetição | O mesmo pedido chega duas vezes | Sequência não conferida (`server-authority-anticheat`) | Chave de idempotência (§4) |

Casos de mercado em §8. **Tudo na coluna "Neste projeto" é leitura de código: a confirmar com teste.**

## 4. Idempotência e livro-razão

- **Idempotência** (Stripe, R05 [48]): o cliente gera uma chave por operação que muda valor; o servidor guarda chave → resultado; repetição devolve o resultado guardado. Custo: uma tabela e tempo de vida da chave. Aqui caberia em compra, troca, retirada do baú, máquina do Caos.
- **Identidade única de item** (EVE, R05 [15] (trecho)): cada item tem id do nascimento à destruição. Aqui o id se perde no chão (`H/GroundItemRegistry.cs:127` cria `GroundId` novo; `H/ItemService.cs:128` cria linhas novas) e nas pilhas fundidas (`H/VaultService.cs:47-53,94-114`). Sem identidade, duplicata não se distingue do original.
- **Livro-razão de itens** (R05 §4): cada criação, transferência e destruição gravada com id, origem, destino, motivo e hora, na **mesma** transação do movimento. Permite remover o duplicado e achar a origem (Ultima Online usou registro de hash em itens raros, R05 [27] (trecho)). O desenho do registro é Hipótese na pesquisa: nenhuma fonte A descreve o livro-razão de um MMO (R05 linha 227). O que registrar e como consultar é com `telemetry-analytics`.

## 5. Gravação a cada ação × diferida

| Modo | A favor | Contra | Fonte |
|---|---|---|---|
| A cada ação (hoje) | Queda perde nada já respondido | Banco no caminho de tudo (`multiplayer-netcode-performance`); mais janelas entre ações | R05 [9][17] |
| Diferida (estado em memória, gravação periódica) | Carga baixa | Queda perde até um intervalo; reverte trocas pela metade se as gravações não forem agrupadas | UO: salvar o mundo levava 30–45 min e queda voltava o personagem no tempo (R05 [28] (trecho)); guias citam o intervalo como perda máxima (grau C) |
| Mista | Posição e HP diferidos; item e Zen na hora, em transação | Duas políticas para manter | Hipótese de projeto, sem fonte A |

Mudar de política mexe no que se perde numa queda: é decisão do arquiteto e, por tocar a regra "servidor grava cada passo", deve ir ao Game Director.

## 6. O que vive só em memória e se perde num reinício

| Estado | Onde | Efeito de um reinício (leitura do código) |
|---|---|---|
| Guerra de guildas (pedidos, guerras, recargas de 24 h) | `H/GuildWarService.cs:14-16,31-33` | Guerra some sem resultado; recarga zera |
| Cerco em andamento (fase de depuração, dono, guilda, atacantes, selo) | `H/CastleSiegeService.cs:24-36` | Batalha interrompida; o dono gravado no banco fica (`Castles`) |
| Blood Castle, Devil Square, Chaos Castle (fases, entradas) | `H/BloodCastleService.cs:48-50`; `H/DevilSquareService.cs:29-31`; `H/ChaosCastleService.cs:40-42` | Inscrição/entrada paga sem evento (conferir em `event-scheduling`) |
| Invasão | `H/InvasionService.cs:21` | Invasão some |
| Controles, buffs, combos | `H/ActiveControlRegistry.cs:21-22`; `H/ActiveBuffRegistry.cs:16`; `H/ComboRegistry.cs:9` | Somem |
| Recargas (habilidade, ataque, Corvo) | `H/SkillCooldownRegistry.cs:13`; `H/AttackCooldownRegistry.cs:12`; `H/RavenCooldownRegistry.cs:8` | Zeram |
| HP, MP, AG, SD | `H/PlayerHealthRegistry.cs:14-17`; `H/ManaRegistry.cs:14`; `H/AbilityGaugeRegistry.cs:12,56` | HP volta cheio (fuga de morte por reinício, a confirmar) |
| Itens e pilhas de Zen no chão | `H/GroundItemRegistry.cs:47` | Somem (já é regra em 2 min, #63); o Zen não pego se perde (#191) |
| Trocas e lojas abertas | `H/TradeService.cs:33-34`; `H/PersonalStoreService.cs:28` | Fecham; itens ficam com o dono (nada foi movido antes da execução) |
| Party, legítima defesa, trava do baú, convites de guilda e aliança | `H/PartyRegistry.cs:21-22`; `H/WorldPvpService.cs:11`; `H/VaultLockRegistry.cs:9`; `H/GuildWorldService.cs:20-25` | Somem; baú destravado volta travado ou não (conferir) |
| Monstros, spawns, presença | `H/MonsterWorld.cs:104-109`; `H/MonsterSpawnRegistry.cs:13` | Renascem do zero (boss incluso) |
| Limite de chat | `H/ChatService.cs:16` | Zera |

Persistir ou não cada um é decisão; para eventos, o dono do assunto é `event-scheduling`.

## 7. Migrações e cópia de segurança

- **Hoje:** 25 migrações em `P/Migrations/` (da `20261128014500_InitialCreate` à `20261202142642_MoveCharactersToRealLorencia`, que move dados), aplicadas na inicialização com `MigrateAsync` em qualquer ambiente (`H/DevelopmentSeed.cs:23`).
- **Fonte A (R05 [47]):** em produção, preferir script SQL revisado (idempotente) ou pacote de migração; aplicar na inicialização é para desenvolvimento (concorrência entre instâncias, permissão de alteração de esquema no app).
- **Sem parada** (expandir → migrar → contrair): adicionar coluna/tabela compatível, copiar dados, só depois remover o antigo. Padrão comum, **sem fonte A na pesquisa** (Hipótese).
- **Cópia:** `pg_dump` é retrato lógico, não recuperação a um instante. PITR exige cópia base + arquivamento contínuo do WAL (R05 [44]). Uma cópia só vale depois de restaurada com sucesso em outra máquina; medir o tempo de restauração.
- **Antes de migração que mexe em dado:** cópia + restauração ensaiada.

## 8. Referências de mercado

| Jogo | Época | O que fez | O que deu errado | Reação | Fonte |
|---|---|---|---|---|---|
| EVE Online | Moderno (2008–2009) | — | Duplicação ligada a estruturas (POS): 6,7 a ~12 trilhões de ISK | Investigação com cópia de ~1 semana antes; 134 banidos; números publicados | R04 [7] |
| EVE Online | Moderno (2010) | Script de reciclagem de id de item | Passou no teste e sumiu com itens em produção | Recusou reverter o servidor; corrigiu parado; deixou de reciclar ids | R05 [15] (trecho) |
| New World | Moderno (2021) | — | Duplicação de ouro e itens | Desligou toda transferência de riqueza; removeu >80% do duplicado; >1.200 banidos; a correção abriu outro dupe | R05 [26] (trecho); R04 [78] (trecho) |
| Ultima Online | Clássico (1997–) | Salvamento do mundo inteiro (30–45 min); registro de hash em itens raros | Queda fazia o personagem voltar no tempo | Rastreio de duplicadores pelo hash; posses destruídas | R05 [27][28] (trecho) |
| Diablo II / IV | Clássico (2000) / Moderno (2023) | — | Stone of Jordan duplicada virou moeda (D2); comércio desligado 3 vezes em um ano (D4) | D2: ~1 ano de silêncio, depois exclusão de itens ilegais | R04 [81][82] (trecho) |
| Albion Online | Moderno (2016) | Banco fora da linha do jogo | Construções sumiram com banco novo em alfa | Cautela com tecnologia nova | R05 [17] |

A resposta a incidente (conter, medir, remover, comunicar, prevenir, R04 §4b) está em `live-operations` e `mmorpg-economy`.

## 9. Fontes

- R05 §1 itens 9–10, §2(d), §3, §4, §5.1 18–20, §5.2 25–26; bibliografia [9][15][17][26][27][28][43][44][45][46][47][48].
- R04 §2d, §4b; bibliografia [7][78][81][82].
- **Fonte nova** (ainda fora da bibliografia do R05; levar a um adendo do relatório pelo `documentation-research-specialist`): Microsoft Learn, "Transactions - EF Core", https://learn.microsoft.com/en-us/ef/core/saving/transactions, acesso em 2026-12-09, grau A (documentação oficial; página atualizada em 2026-08-31). Confirma: sem transação do usuário, todas as mudanças de um `SaveChanges` são aplicadas numa transação, tudo ou nada; transação manual não combina com estratégia de repetição implícita.
- Código citado com arquivo:linha acima.
