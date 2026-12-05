# Teste controlado da central de comando — 2026-12-05

> Registro do teste pedido na decisão #137. O pedido simulado foi: **"Analise o sistema de inventário do MU Classic Evolution e prepare um plano de desenvolvimento."** Nada do inventário foi implementado nem alterado: os especialistas só leram, e o `git status` depois do teste mostra apenas os arquivos da própria central de comando.
>
> A segunda parte deste relatório é o plano que saiu do teste. Ele é uma **proposta**: nenhuma decisão foi aprovada aqui.

## 1. O que o teste verificou

| Capacidade | Resultado | Evidência |
|---|---|---|
| Compreender a solicitação | ✅ | `/mu` recebeu o pedido (a substituição de `$ARGUMENTS` funcionou) e o classificou como "Análise ou plano": para na proposta |
| Consultar a documentação | ✅ | Índice de decisões (16 decisões ligadas ao inventário), pendências do `DECISIONS.md`, roadmap, código, testes e opcodes, antes de chamar qualquer agente |
| Identificar os especialistas | ✅ | 3 de 6 escolhidos; os outros 3 dispensados com motivo |
| Acionar os subagentes | ✅ | `mu-game-designer`, `software-architect` e `qa-security-engineer`, em paralelo, só leitura, cada um com objetivo, contexto, arquivos, critério de pronto e formato de retorno |
| Receber e consolidar | ✅ | Os três devolveram o relatório padrão, com os campos de discordância e de decisão estratégica |
| Conferir o que afirmam | ✅ | 15 afirmações conferidas no código pelo Game Director: 14 confirmadas, 1 corrigida (seção 3) |
| Identificar decisões pendentes | ✅ | 5 decisões de categoria A (seção 6) |
| Apresentar um plano organizado | ✅ | Seções 4 a 7 |

**Custo do teste:** três subagentes, entre 3,6 e 4,5 minutos cada, cerca de 104 mil a 131 mil tokens cada. Nenhum crédito pago.

**Agentes não testados:** `backend-multiplayer-engineer`, `character-3d-specialist` e `documentation-research-specialist`. Uma análise sem implementação não tinha dúvida para eles responderem; chamá-los só para "testar" contrariaria a regra de custo da própria central. A primeira tarefa de implementação os coloca à prova.

## 2. Quem foi chamado e por quê

| Especialista | Pergunta que respondeu | Chamado? |
|---|---|---|
| `mu-game-designer` | O que o inventário do original tem e o nosso não tem | Sim |
| `software-architect` | Como está estruturado, o que trava o crescimento, o que o plano toca | Sim |
| `qa-security-engineer` | Onde dá para duplicar item ou Zen; o que os testes não cobrem | Sim |
| `backend-multiplayer-engineer` | — (nada a implementar) | Não |
| `character-3d-specialist` | — (visual vem depois das mecânicas) | Não |
| `documentation-research-specialist` | — (o registro é pequeno; o Director fez) | Não |

## 3. Conferência dos relatórios

Relatório de agente não é prova. O Game Director abriu o código para as afirmações que sustentam o plano.

**Confirmado no código:**

- Nenhum controle de concorrência no servidor (busca por `xmin`, `RowVersion`, `ConcurrencyToken`, transação explícita e trava: nada encontrado).
- Login e entrada no mundo não recusam conta ou personagem que já está conectado (`LoginService.cs:14-35`; nenhuma mensagem de "já conectado" em todo o servidor).
- Largar no chão cria o item no chão antes de gravar a remoção (`ItemService.cs:99-103`); pegar tira do chão antes de gravar, sem devolução se a gravação falhar (`ItemService.cs:115-128`).
- `Item` tem os campos dos pets do Dark Lord (decisão #82); `VaultItem` e `GroundItem` não têm: guardar no baú ou largar perde nível, experiência e vida do pet.
- Sets de armadura só existem para 5 classes (`ArmorSetRules.cs`); qualquer outra classe cai no dígito 5 da fórmula de ID (`ArmorSetRules.cs:75`), e o catálogo sobrescreve ID repetido sem erro (`ItemCatalog.cs:23-27`).
- Armas 901 em diante não têm classe: só o requisito de atributo as limita (`ItemCatalog.cs:248` em diante).
- Drop de monstro sempre +0 e sorteio uniforme sobre o catálogo inteiro (`ItemCatalog.cs:396-407`).
- Preço de venda ignora durabilidade, Sorte e opções (`ShopCatalog.cs:213-219`).
- Requisito de atributo fixo no item, sem subir com o +nível (`InventoryRules.cs:79-101`).
- O cliente já consulta os itens do chão a cada 3 segundos (`Game.cs:94`, `239-243`): "outros jogadores vendo os itens no chão" não é frente nova, falta só o teste ao vivo.
- O modo offline confere só Força ao equipar (`InventoryBackend.cs:170`), diferente do servidor.
- Nenhum teste automatizado chega aos serviços (`ItemService`, `ShopService`, `VaultService`, `TradeService`, `PersonalStoreService`): só as regras puras são testadas.
- Sacar Zen do baú com o menor número possível estoura a conta (`VaultRules.cs:53`; o projeto não liga a verificação de estouro).
- Decisão #38 já aprova o catálogo das 8 classes modernas (armas em 4 tiers, sets de 5 peças com bônus).

**Corrigido:**

- O QA afirmou que `TradeService.Close` "não é chamado em lugar nenhum". Ele é chamado em `TradeService.cs:95`, mas só de dentro de uma ação de troca. O problema real continua: nada fecha a troca quando o jogador sai ou morre.

**Não reproduzido:** nenhuma duplicação foi executada. Os cenários do QA são leitura de código; a prova é o teste de concorrência da Frente 0.

**Não conferido pelo Director:** a lista exata das classes sem set aprovado (o Designer apontou Summoner, Rage Fighter e Crusader); as comparações com o OpenMU, que ficam com a marca do Designer (Confirmado, com arquivo, ou Hipótese).

## 4. Divergências entre os especialistas e como foram resolvidas

| Divergência | Resolução do Game Director |
|---|---|
| **Gravidade da concorrência.** QA: bloqueia. Arquiteto: média, e disse não ter verificado se o login impede duas conexões | O Director verificou: não impede. Vale a posição do QA; vira a Frente 0 |
| **Categoria do controle de concorrência.** QA: decisão de arquitetura (A). Arquiteto: escolha técnica (B) | **B.** É estrutura interna do servidor: não troca tecnologia aprovada nem muda o jogo. O Director decide na Frente 0 |
| **Política de sessão** (recusar o segundo login ou derrubar o primeiro) | Recusar, como no original, é **B**. A regra do original precisa ser confirmada no OpenMU antes; se ele não resolver, sobe para **A** |
| **Sets das classes modernas.** Designer: precisa do Diretor | Já decidido na #38: implementar é **B**. Só as classes sem catálogo aprovado vão ao Diretor |
| **Sockets.** Pendência registrada trata como lacuna; Designer lembra que não existem no 97d/99i | Vai ao Diretor (decisão 3 da seção 6) |
| **Duplicação entre inventário, baú, troca e loja.** Suspeita do Director no pedido | O Arquiteto discordou com evidência: troca e loja só trocam o dono do item. O que pesa é a cópia de campos entre `Item`, `VaultItem` e `GroundItem`. Aceito |

## 5. Plano de desenvolvimento do inventário (proposta)

O núcleo está mais completo do que o roadmap diz: grade 8×8, 12 slots, joias, máquina do Caos, baú com senha, troca, loja pessoal, durabilidade, Sorte, Excelentes, Ancient e frutas existem. O que falta está em seis frentes, nesta ordem.

### Frente 0 — Integridade (antes de ampliar o catálogo)

Motivo da ordem: cada item novo aumenta o valor do que pode ser duplicado.

- Uma sessão por conta e por personagem.
- Operações do mesmo personagem em fila, e controle de versão no banco; troca e loja pessoal travam os dois personagens em ordem fixa.
- Largar e pegar do chão na ordem certa em relação à gravação.
- Troca fecha quando o jogador sai ou morre; distância e conexão conferidas antes de executar.
- O mesmo item não pode estar na vitrine e na troca.
- Pets do Dark Lord preservados no baú e no chão.
- Proteção contra estouro no Zen do baú; limite de tentativas da senha do baú.
- Testes de serviço com banco de verdade e testes de concorrência (compra, largar, caixa, joia em pilha, Zen do baú, troca com venda simultânea).

Tamanho: grande (banco e sessão). Categoria: B. Revisão do QA obrigatória.

### Frente 1 — Estrutura do catálogo

- `ItemTemplate` passa a carregar tamanho, duas mãos e tipo, hoje espalhados em listas de IDs.
- Tabela de faixas de ID com teste que falha em colisão.
- Drop com peso, para o catálogo grande não diluir a chance de cada item.

Tamanho: médio. Categoria: B. O catálogo continua em código (recomendação do Arquiteto: ele é compartilhado com o cliente e alimenta o modo offline).

### Frente 2 — Regras de item como no original

- Drop com +nível e opção adicional.
- Preço de venda considerando durabilidade e opções.
- Requisito que sobe com o +nível.
- Teto de Zen na mochila.

Tamanho: médio. Categoria: B (igual ao original), com a pesquisa do Designer registrada antes.

### Frente 3 — Conteúdo do catálogo

- Sets de 5 peças com bônus de conjunto e armas em tiers das classes modernas (decisão #38).
- Classes sem catálogo aprovado e a regra de arma por classe: dependem das decisões 1 e 2.

Tamanho: grande, em lotes por classe. Mesmo dono de `ArmorSetRules` do começo ao fim.

### Frente 4 — Visibilidade entre jogadores

- Equipamento dos outros jogadores (campos novos na visão do jogador).
- Itens no chão vistos pelos outros: já funciona no código; falta o teste ao vivo.

Tamanho: médio. Pode andar em paralelo com a Frente 3 (arquivos diferentes).

### Frente 5 — Depende de decisão do Diretor

Sockets e Esferas, expansão da mochila e do baú, Zen no chão.

### Depois das mecânicas

Peças trocando no modelo 3D e ícones próprios para arcos, cajados e orbes (decisão fixa: mecânicas antes do visual).

### Organização

- Pendências já resolvidas que continuam abertas no `ROADMAP.md` (Eras 2, 3, 5a, 5b, 5c, 5d): atualizar. Não foi feito neste teste.
- Frentes que geram migration ou mexem em `ItemMessages.cs` e `ServerConnection.cs` andam uma por vez.

## 6. Decisões necessárias (categoria A)

Listadas aqui; cada uma será apresentada ao Diretor **uma por vez**, nos sete pontos, quando o trabalho começar. Nenhuma foi registrada como `DEC` neste teste.

1. **Arma por classe.** O original prende cada arma a classes; o projeto libera pelo atributo. Com 16 classes, prender ou manter livre?
2. **Armadura das classes sem catálogo aprovado.** O original não resolve.
3. **Sockets.** Aprovados como "simplificados" em `COMBAT_AND_ITEMS.md`, mas fora do 97d/99i: ficam no escopo?
4. **Expansão da mochila e do baú.** Não existe no 97d/99i.
5. **Zen.** Hoje vai direto ao personagem; no original cai no chão.

Não exige decisão agora: catálogo em código ou em dados (a recomendação é manter em código). Valores próprios já aprovados (item no chão por 2 minutos, margem de drop de 15 níveis, teto do baú) só mudam se o Diretor pedir.

## 7. Riscos

- A duplicação por duas conexões do mesmo personagem foi lida, não reproduzida. Se o teste não a reproduzir, a Frente 0 encolhe, mas os testes de serviço continuam fazendo falta.
- As comparações com o original marcadas como Hipótese precisam de fonte antes de virarem regra.
- A Frente 0 mexe em login e banco: é a de maior risco de regressão.

## 8. Limites observados na ferramenta

- Cada subagente começa sem ver a conversa: o pedido precisa levar todo o contexto. Funcionou, ao custo de mais de 100 mil tokens por agente.
- Os subagentes rodam em segundo plano e avisam ao terminar; o Director não vê o trabalho parcial.
- Agentes, skills e `CLAUDE.md` só carregam sozinhos em sessão aberta em `C:\MUClassicEvolution`.
- Nada impede tecnicamente um especialista de acionar outro agente (só o `character-3d-specialist` tem a ferramenta bloqueada); é regra escrita, não trava.
- Equipes de agentes (Agent Teams) não foram usadas: subagentes bastaram.
