# Exemplo — a troca entre jogadores, passo a passo, com as janelas de corrida

> Caso trabalhado com o código conferido em 2026-12-09 (`Server/src/MuClassicEvolution.Server.Host/TradeService.cs`, abreviado `T`). **Nada aqui foi reproduzido**: cada janela é "a confirmar com teste", e o teste que a reproduziria está descrito sem a correção. Não é regra aprovada. `H/` = `Server/src/MuClassicEvolution.Server.Host/`.

## 1. Fatos que valem para toda a análise

- Cada jogador tem a **sua** conexão; os pedidos de uma conexão são processados em série, mas as duas conexões da troca rodam em paralelo (`Server/src/MuClassicEvolution.Server.Network/GameTcpListener.cs:82,145-505`). Então o pedido do jogador A pode rodar **ao mesmo tempo** que a execução da troca disparada pelo OK de B.
- A sessão da troca vive em memória sob um `lock` (`T:32-35`); o banco é lido e gravado fora dele.
- A execução grava tudo num único `SaveChangesAsync` (`T:231`): itens e Zen dos dois entram juntos ou nada entra (transação implícita do EF Core). Isso fecha a porta "caiu no meio da troca" **dentro do banco**.
- O Zen é gravado como valor absoluto calculado do que foi lido em `T:205-206`. Não há token de concorrência.
- O EF Core grava só as **colunas** cujo valor mudou: numa troca em que o Zen de um lado não muda (`a.Zen += 0 − 0`), o `UPDATE` desse personagem não leva `Zen`. Conflito é por coluna, não por linha.

## 2. O fluxo

| # | Onde | O que acontece | Em memória ou no banco |
|---|---|---|---|
| 1 | `T:106-120` | A convida B: os dois conectados, vivos, a ≤ 100 unidades (`P/TradeRules.cs:19`), ninguém em troca | Memória |
| 2 | `T:122-137` | B aceita: cria a sessão sob lock | Memória |
| 3 | `T:160-185` | Cada um põe itens (`AddItem`: lê o item no banco, confere se é dele e se cabe, `T:177-183`) e Zen (`SetZen`: confere com o Zen lido no começo do pedido, `T:168`). Toda mudança desfaz os dois OK (`T:169,174,183`) | Leitura no banco, mudança na memória |
| 4 | `T:187-198` | A dá OK: marca sob lock; o outro ainda não deu → espera | Memória |
| 5 | `T:193,199` | B dá OK: marca sob lock; os dois OK → **sai do lock** e chama `ExecuteAsync` | Memória |
| 6 | `T:205-208` | Lê A, B, os itens de A e os de B (quatro idas ao banco, sem trava) | Banco (leitura) |
| 7 | `T:209-219` | Filtra os itens oferecidos que ainda são de cada um; confere Zen com a leitura; planeja onde cabe | Memória, sem lock |
| 8 | `T:227-230` | Muda dono e posição dos itens; `a.Zen += B.Zen − A.Zen`; `b.Zen += …` | Objetos carregados |
| 9 | `T:231` | Um `SaveChangesAsync` | Banco (gravação atômica) |
| 10 | `T:232` | Remove a sessão (depois da gravação) | Memória |

O `NearProblem` que fecha a troca por distância roda **depois** da ação (`T:90-98`): a execução do passo 5 acontece antes de conferir se o parceiro ainda está perto.

## 3. As janelas

### J1 — Atualização perdida do Zen (duplica Zen)
- **Onde:** entre a leitura de A (`T:205`) e a gravação (`T:231`), enquanto a execução roda na conexão de B — **só quando a troca muda o Zen de A** (A dá ou recebe Zen, `T:229`); troca só com item não grava a coluna `Zen` e não abre esta janela.
- **Como:** na conexão de A, ao mesmo tempo, A guarda Zen no baú (`H/VaultService.cs:165-167`: tira do personagem, põe na conta; o baú não confere troca aberta, `H/VaultService.cs:156-170`). A troca grava `a.Zen` calculado da leitura velha → o Zen que foi para o baú volta ao personagem. O mesmo vale para qualquer escritor de `Characters.Zen` que rode em paralelo: compra no NPC, compra na loja de um terceiro, Zen de monstro, penalidade de morte gravada pelo laço do mundo.
- **Ganho:** Zen criado do nada (ou Zen perdido, se o outro fluxo **somava**).
- **Precisa de P-01?** Não: basta A agir na própria conexão durante a execução da conexão de B.

### J2 — Mudança da oferta durante a execução (paga menos do que o parceiro viu)
- **Onde:** a sessão é lida sem lock em `T:209-230`; `SetZen`, `AddItem` e `RemoveItem` de A mudam a sessão sob lock (`T:169,174,183`), mas a execução já começou e não confere os OK de novo.
- **Como:** B dá OK; durante as leituras de `T:205-208`, A baixa o Zen oferecido. A conferência de `T:215` e a aplicação de `T:229-230` usam o valor novo. B recebe menos do que aceitou. O reset dos OK em `T:169` não interrompe a execução em andamento.
- **Efeito extra possível:** a lista de itens é alterada enquanto `T:209-213` a percorre (coleção comum, sem lock) → exceção ou leitura parcial (a confirmar).
- **Ganho:** golpe da isca (bait-and-switch) com janela do tamanho de quatro idas ao banco.

### J3 — Dois OK, duas execuções (transfere Zen duas vezes)
- **Onde:** os dois OK continuam verdadeiros até `T:232`.
- **Como:** B dá OK e a execução começa na conexão de B; A manda OK de novo (clique duplo, ou cliente alterado) → `T:193` vê os dois OK → a conexão de A também chama `ExecuteAsync`. Três intercalações:
  - a segunda execução lê A e B **depois** que a primeira gravou: os itens já mudaram de dono (`T:213` recusa se houver item), mas **uma troca só de Zen passa de novo** se o pagador ainda tiver saldo — transfere duas vezes;
  - lê os dois **antes**: as duas gravam os mesmos valores absolutos (sem efeito duplo);
  - a gravação da primeira cai **entre** a leitura de A (`T:205`) e a de B (`T:206`): A vem velho e B vem novo. Se A é quem paga x, A é gravado Z_a − x (o que a primeira já gravou) e B, Z_b + 2x: **A paga uma vez e B recebe duas — x de Zen criado do nada**. Se B é quem paga, B paga duas vezes e A recebe uma: Zen destruído.
- **Efeito:** transfere a mais e, numa intercalação curta, **cria ou destrói Zen**. Sustentado pela leitura do código na revisão do QA de 2026-12-09; a confirmar com teste. Dano a quem clicou duas vezes, e porta de golpe se B conseguir induzir o segundo OK.

### J4 — Mesmo item na loja e na troca (P-06), comprador e troca juntos
- **Onde:** `T:177-183` não olha a loja pessoal; `H/PersonalStoreService.cs:139-152` não olha a troca na hora da compra (só ao pôr o item, `:90`).
- **Como:** A põe na loja e depois na troca. C compra na loja enquanto a troca executa. As duas leituras veem o item com A; as duas gravam um novo dono para a mesma linha (atualização de linha que existe não falha). O último a gravar fica com o item; os dois pagaram.
- **Ganho, em dois casos:**
  - a troca **não** muda o Zen de A (B paga com item): A fica com o Zen da loja e com o que B deu, por um item só; quem gravou por último fica com o item, e o outro pagou sem receber;
  - a troca muda o Zen de A (B paga em Zen): `owner.Zen` (`H/PersonalStoreService.cs:151`) e `a.Zen` (`T:229`) são a **mesma coluna** e a última gravação apaga a outra — por exemplo, C paga, A não recebe, e o Zen some; o item continua com um dono só.

### J5 — Queda no meio
- **No banco:** fechado pelo `SaveChangesAsync` único.
- **No servidor:** se a gravação falhar (exceção), a sessão fica aberta com os dois OK (`T:232` não roda). Pela leitura, a exceção sobe até `Server/src/MuClassicEvolution.Server.Network/GameTcpListener.cs:135-138`, que encerra a conexão de quem disparou a execução; a sessão não é fechada (P-05), e o próximo OK do parceiro (`T:193`) executa de novo. A confirmar com teste.
- **Ao sair do jogo:** `Close` não tem chamador fora do serviço (P-05); a sessão fica até a próxima ação conferir a distância (`T:93`).

## 4. Os testes que reproduziriam (nenhum foi escrito)

Todos exigem PostgreSQL de verdade (banco de teste próprio, nunca o do Diretor): o projeto de testes não tem provedor de banco hoje (P-09). Como pôr isso no projeto (ex.: contêiner de teste) é decisão de arquitetura. Invariante de todos: **soma de Zen (personagens + `VaultZen`) e conjunto de itens antes = depois**, menos o que a regra manda tirar.

| Janela | Teste | Falha esperada hoje (a confirmar) |
|---|---|---|
| J1 | Abrir troca A↔B **com Zen** (ex.: B oferece 1.000, para a troca gravar `a.Zen`); com uma barreira, disparar em paralelo o OK de B e `TransferZenAsync` de A guardando 1.000; repetir 1.000 vezes. (Troca só com item não reproduz: a coluna `Zen` não é gravada) | Em parte das rodadas, Zen total (personagens + `VaultZen`) sobe 1.000 |
| J2 | Troca com Zen; disparar o OK de B e, em paralelo, `SetZen(0)` de A; repetir | B recebe 0 com OK dado sobre outro valor |
| J3 | Troca só de Zen (A paga); OK de A; disparar em paralelo OK de B e OK de A de novo; conferir a **soma total** de Zen, não só o de A | Em parte das rodadas, Zen de A cai duas vezes o valor; em outras, soma total sobe x (B recebeu duas vezes, A pagou uma) |
| J4 | Item na loja e na troca; disparar a execução e a compra de C em paralelo; rodar com B pagando em item e com B pagando em Zen | Item com um dono, Zen pago pelos dois; com Zen na troca, soma total cai (um crédito a A apagado) |
| J5 | Injetar falha no `SaveChangesAsync` da execução | Sessão continua aberta com os dois OK |

Forma: teste de serviço com dois `MuDbContext` independentes e `Task.WhenAll` atrás de uma barreira; centenas de repetições, porque a janela é curta. Quem escreve: `qa-security-engineer` com `testes-automatizados`.

## 5. Opções para o arquiteto (não aplicadas, não decididas)

| Janela | Opções conhecidas | Custo |
|---|---|---|
| J1 | Token `xmin` em `Character` e repetir a execução no conflito; ou transação com `SELECT … FOR UPDATE` nas duas linhas de personagem, sempre na mesma ordem; ou Zen por atualização relativa | Médio; migração para o token |
| J2, J3 | Marcar a sessão "executando" sob o lock antes de sair dele e recusar mudança e novo OK; copiar a oferta sob o lock | Baixo |
| J4 | Trava cruzada loja × troca (o item oferecido não entra na loja e vice-versa); token no item | Baixo a médio |
| J5 | Fechar a sessão em `finally`; chamar `Close` ao sair e ao morrer (P-05) | Baixo |
| Todas | Livro-razão do movimento na mesma gravação; chave de idempotência por execução | Médio |

Encaminhamento: categoria B (integridade técnica de regra aprovada, #95 e #110), com o teste que falha antes. Se a escolha mudar a política de persistência do projeto, vai ao Game Director; se mudar a arquitetura aprovada, ao Diretor.
