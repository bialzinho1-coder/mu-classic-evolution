# Revisão de QA — duas armas, habilidades no clique, Ferreiro e Armeiro (2026-12-09)

Revisão independente, sem commit, antes do teste do Diretor no jogo. Skills lidas: `revisar-codigo`, `revisar-seguranca`, `testes-automatizados`, `pvp-balancing` (fórmulas). Nenhum código revisado foi alterado; só foi acrescentado `Server/tests/MuClassicEvolution.Server.Gameplay.Tests/DualWieldQaTests.cs`.

## Vereditos

| Entrega | Veredito |
|---|---|
| 1. Duas armas | **Pode entregar para o teste do Diretor**, com uma decisão de regra pendente (arma fraca ou quebrada na esquerda, abaixo). Nada bloqueia. |
| 2. Habilidades no clique | **Pode entregar.** Achados menores de controle. |
| 3. Ferreiro e Armeiro | **Pode entregar.** |
| Ícones | Nenhum `.import` alheio mudou por causa do script; o `item_45.png` foi trocado de propósito (está na lista `ORDEM` do script). |

## Testes rodados

- Servidor, na cópia de teste (`diff -rq` sem diferença contra o projeto antes de rodar): Network **75/75**; Gameplay **503/503** (inclui os 18 de `DualWieldTests`, os 8 de `ArmorerShopTests` e os 13 casos novos de QA). Nenhuma falha.
- Cliente, na cópia de teste: `dotnet build` **0 erros, 0 avisos**.
- Sonda ao vivo: **não rodou** — havia um Godot e um servidor do projeto abertos; pela regra, parei.

## Entrega 1 — duas armas

### Achados

| Gravidade | Onde | Situação → efeito |
|---|---|---|
| **Importante (decisão de regra)** | `DualWieldRules.cs:96-102`; `DurabilityRules.cs:92-97`; `ItemOptions.cs:177` | Uma arma qualquer na esquerda, mesmo fraca ou quebrada, liga o × 1,1 sobre o ataque físico inteiro. DK nível 380, Força 1100: só a 903 = **2290**; 903 + Espada Curta = **2477 (+8,2%)**; 903 + 902 com durabilidade 0 = **2469 (+7,8%)**; 904 = 2350. Força 200: 902 só = 450; 902 + Espada Curta = 475. Ou seja, "forte + fraca" > "forte sozinha": a parte da Força domina e o × 1,1 vale mais que a média perdida. Além disso a arma **quebrada** (1) segue dando o × 1,1, (2) recebe metade dos sorteios de desgaste e não gasta, então a da direita dura o dobro (média de 20 sementes: 2391 → 4598 golpes até quebrar) e (3) conta na divisão das opções Excelentes (903 com +2% e 902 quebrada com +2% = 1%). Comprovado em `DualWieldQaTests` (testes `Fact_*`). O custo para o jogador é perder o escudo (defesa, bloqueio e a habilidade Defesa). |
| Menor | `ItemOptions.cs:195-196` | Com duas armas, "Chance de Excelente +10%" e "Dano + nível/20" das duas **somam** (+20%, 2 × nível/20); só o +2% e a velocidade vão pela média. Foi consciente (teste do implementador), mas o levantamento só confirmou o +2% no original. Confirmar com o Diretor. |
| Menor (só tela) | `Ui/InventoryWindow.cs:454`, `Items/ItemVisuals.cs:56` | Arrastar a arma da direita para a esquerda com escudo lá: o cliente pinta a moldura de verde, o servidor recusa ("Desequipe a peça atual antes", porque o escudo teria de ir para a direita). `HandRules` não olha a troca do ocupante. Nada muda no estado; só a cor engana. |

### Respostas

- **(a) Equipar o proibido.** Não. Todo caminho que põe item num espaço passa por `InventoryRules.Equip` (1124 com o espaço validado por `Enum.IsDefined`; "usar" com `DefaultSlotFor`); compra, troca, coleta, máquina do Caos e loja pessoal só entregam na mochila; baú é outra tabela; item em troca é travado (`IsOffered`); item de outro personagem não é carregado. Classe errada, espadão, lanças, arco, cajado, cetro, 45 e requisito não atendido são recusados (matriz classe × todas as armas em `LeftHandMatrix_*`). Estados impossíveis (duas mãos + arma/escudo na esquerda, arma na esquerda de classe que não pode, dois itens no mesmo espaço, arma que não faz par com arma na esquerda): **20.000 pedidos aleatórios de equipar/mover por classe, 6 sementes, nenhum estado proibido** (`NoSequenceOfEquipAndMoveRequests_*`). Trocas de mão (esquerda↔direita) e escudo com duas armas funcionam e são conferidas.
- **(b) Dano.** Os quatro pontos (`CombatService.cs:185`, `WorldPvpService.cs:70`, `SkillService.cs:175-176`, golpe da arma em `SkillService.cs` via `CheckWeaponSkill`) usam `DualWieldRules`. Uma arma = idêntico ao código antigo, sorteio a sorteio (4 classes × 8 armas × 40 sementes, com aprimoramento, Joia da Vida e desgaste; físico e mágico). Duas = média × 1,1 só no físico; magia com a média e sem o bônus; o dano próprio da habilidade soma por fora do × 1,1; PvP usa a mesma função. Arma só na esquerda = como uma arma, sem bônus. Corvo (sem mãos), arco/flechas (só a direita) e Defesa (só escudo de verdade com a opção Skill) continuam certos. Excelentes: +2% e velocidade pela média, colar soma por fora (sem dupla contagem). Joia da Vida: cada arma com a sua, dentro da média. Ancient: nenhum set tem arma e a contagem é por modelo distinto — sem efeito. Abuso com arma fraca/quebrada: ver achado Importante.
- **(c) Desgaste.** Sorteio entre as duas (confirmado); arma da esquerda fora da defesa e do desgaste ao apanhar; o conserto (`ItemService.cs:248`) pega todos os equipados, as duas armas inclusive.
- **(d) Cliente × servidor.** `HandRules` reproduz as 4 recusas de `TwoHandProblem` na mesma ordem e com os mesmos textos; divergência só na troca com ocupante (achado Menor). Ficha: cliente faz (atributos + média de mín/máx) × 1,1; servidor sorteia cada arma e tira a média. Ex.: DK Força 1100, 903 + 902 inteiras: ficha 2477–2515 (média 2496); servidor, no valor esperado, (2200 + 70) × 1,1 = 2497 — diferença de arredondamento. Barra: o cliente monta com `ClassicSkills.Bar(..., left)` e o servidor aceita o golpe de qualquer mão (`CheckWeaponSkill`) — ida e volta coerentes.
- **(e) Os 18 testes** provam o que dizem; o de "uma arma igual a antes" compara só um sorteio fixo (reforçado pelo teste de QA). Não cobrem a ligação nos serviços nem o `HandRules` do cliente.

### Segurança

O servidor não aceita do cliente nada novo sem validar: espaço, dono, classe, requisito e par de mãos são conferidos no servidor. Pendência antiga, não verificada aqui: dois pedidos 1124 simultâneos do mesmo personagem por conexões diferentes (cada um lê a lista antes do outro gravar).

## Entrega 2 — habilidades no clique

| Gravidade | Onde | Situação → efeito |
|---|---|---|
| Menor | `Game.Skills.cs:405-437` | Segurar o botão direito com buff, teleporte ou invocação escolhidos repete o efeito a cada recarga: gasta MP à toa e encadeia teleportes rumo ao cursor. Não é brecha (o servidor valida cada um); é controle. |
| Menor | `Game.Skills.cs:387-400`, `:425` | Arrastar segurado por cima de uma janela, com o menu do jogo aberto ou na contagem de saída, continua repetindo; o alvo vem do raio do mouse, que não sabe da janela. Gravidade baixa: o jogador está segurando o botão. |

- **(f)** Ritmo: um pedido em voo por vez; recusa espera 0,5 s; sucesso espera a recarga. Pior caso com recusa repetida ≈ 2 pedidos/s; antes, apertar a tecla rápido (ou uma macro) não tinha limite no cliente. Não inunda. "Preso ligado": `TickSkillHold` consulta o estado real do botão a cada quadro, então soltar fora da janela, perder o foco (o motor solta os botões ao perder o foco; não verificado em execução), morte, troca de mapa (cena nova) e saída (`_leavingWorld`) desligam. Chat com foco não interfere.
- **(g)** Ordem do clique direito: item preso ao mouse (cancela) → atalho da barra e janelas (a interface consome antes) → mundo (usa a habilidade). Correto.
- **(h)** Risco real só de desperdício de MP e teleporte em série; nenhum de trapaça.
- **(i)** Nenhuma mudança de servidor ligada a esta entrega.

## Entrega 3 — Ferreiro e Armeiro

- **(j)** Estoques: Hanzo + Armeiro = estoque antigo do Hanzo menos 7/8/9, sem repetição; 7 com a Pasi, 8 com o Eo (Noria), 9 com o Eo e a Lumen. Preço é do item, não do NPC — inalterado. Comprar no NPC errado é recusado (`ShopService.BuyAsync` confere o estoque do NPC). Vender funciona em qualquer loja, o Armeiro incluído; conserto segue no Hanzo (o Armeiro não conserta, de propósito, por teste).
- **(k)** (980, 1132) = tile (122, 141), em chão livre, na zona segura, numa praça aberta; bloquear o tile dele não divide o chão livre numa janela de 25 × 25 tiles (teste de QA). Os NPCs não estão na grade do servidor: monstros atravessam todos eles (igual aos outros); no cliente o NPC é uma cápsula de 0,45 m que o herói contorna. Sem diferença em relação aos outros NPCs.
- **(l)** Nada ficou sem o 14: a aparência tem a entrada dele; os NPCs são desenhados a partir do `ShopCatalog`; `RepairNpcs` não o inclui de propósito; dica de Lorencia e "onde aprender" leem o nome do catálogo. Os três testes antigos ajustados trocaram "Hanzo" pelo Armeiro/Pasi/Lumen conforme as decisões — não escondem regressão.
- Observação: o Diretor disse que os sets do DK vão para um NPC **do lado de fora da cidade**; o Armeiro está dentro, perto da forja, como provisório (está anotado no documento de decisões).

## Ícones

Os 22 `item_*.png.import` alterados hoje são exatamente a lista `ORDEM` do script (o 45 incluso). Os outros `.import` modificados no repositório (texturas de Lorencia, monstros, herói) são de 2026-12-08, mudança de compressão feita pelo editor — não pelo script. Os `.import` em `Assets/Models/Armas/` são de pasta nova, fora do git.

## Não coberto

- Teste ao vivo (sonda `duasarmas`): não rodou.
- O desenho das duas armas no herói (`Game.Weapons.cs`, `WeaponLooks.cs`, `aparencia.json`) e a postura: só lidos por alto.
- Perda de foco/Alt+Tab com o botão segurado: por leitura, sem execução.
- Concorrência de pedidos 1124 entre conexões.

## Decisão de regra para o Diretor

**Arma fraca ou quebrada na mão esquerda** (categoria A: combate). Hoje qualquer arma que faz par liga o × 1,1, mesmo quebrada.
- (a) Manter como está ("como o original"): o ganho é ~8% trocando o escudo por qualquer espada; a quebrada ainda faz a direita gastar pela metade.
- (b) **Arma quebrada (durabilidade 0) não conta como segunda arma**: sem × 1,1, fora da média e fora do sorteio de desgaste. Mantém o original para armas inteiras e fecha o atalho de "arma quebrada que nunca se conserta". — **recomendação da QA** (recomendação não é aprovação).
- (c) Exigir que a arma da esquerda tenha pelo menos um patamar próximo ao da direita: regra própria, sem base no original.

Em aberto também: as opções Excelentes "Chance de Excelente" e "Dano + nível/20" de duas armas somam (hoje) ou vão pela média.

## Depois da revisão

Acrescentado no registro das decisões #193 a #196 (2026-12-09); o texto acima é do QA e não foi alterado.

- **Arma fraca ou quebrada na esquerda:** o Diretor decidiu ("Se a arma tiver quebrada não conta na conta de bônus"): arma com durabilidade 0 não conta como segunda arma, em qualquer das mãos (decisão #196, `Documentation/Decisions/DEC-196_arma_quebrada_na_mao_esquerda.md`). Implementada: `DualWieldRules.CountingWeapons`; 903 + quebrada = 2290, igual à 903 sozinha; 507 de 507 de jogo e 75 de 75 de rede nas cópias (três fatos de `DualWieldQaTests.cs` mudaram por causa da decisão). Arma fraca, mas inteira, segue como no original.
- **Moldura verde na troca com ocupante:** corrigida (`HandRules.OccupantSwapProblem` em `Items/ItemVisuals.cs`, usada por `Ui/InventoryWindow.cs` e `Items/InventoryBackend.cs`). Não vista na tela.
- **Repetição do botão direito:** pausa sobre a interface, com o menu do jogo, na contagem de saída e na perda de foco (`Game.Skills.cs`). Não vista na tela.
- **"Chance de Excelente" e "Dano + nível/20":** o Diretor decidiu que somam ("Somando", decisão #197); a equipe recomendava a média.
- **Segue em aberto:** velocidade Excelente pela média; cajado do Magic Gladiator; buff e teleporte repetindo ao segurar (regra a confirmar no original).
