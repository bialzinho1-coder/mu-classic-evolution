# Exemplo trabalhado — o balanço de Zen e itens de hoje, a partir do código

> Levantado em 2026-12-09 por busca de toda linha que soma ou subtrai Zen em `Server/src/MuClassicEvolution.Server.Host/` e `Server/src/MuClassicEvolution.Server.Persistence/`. **Não é proposta.** "Sem telemetria" = não há como saber o volume real; só o valor por evento.

## 1. Torneiras de Zen (criam Zen)

| Fonte | Onde | Valor por evento | Volume real |
|---|---|---|---|
| Abate de monstro (ataque comum), desde a #191 como pilha no chão | sorteio `ZenDropRules.cs:27-35` (Zen só sem item, 50%, `ItemCatalog.cs:34`; nada na Devil Square); bônus `CombatService.cs:229`; fórmula `CombatFormulas.cs:73-78`; entra no personagem só ao pegar, `ItemService.cs:147-148` | nível × 50 ±20% (monstro 52 ≈ 2.600) × (1 + 0,40 por peça com "Zen +40%", somado; `ItemOptions.cs:207,291`), em cerca de 47% dos abates (50% dos ~93% sem item): a média por abate ficou em cerca de 47% da de antes; monstro que sempre deixa item (invasão dourada, Red Dragon) não dá Zen | Sem telemetria; a pilha não pega some em 2 min (sumidouro invisível) |
| Abate por habilidade | `SkillService.cs:56-58` (`DropOnGround`) | Idem | Sem telemetria |
| Abate pelo corvo do DL, por invocação, veneno e reflexo | `CombatService.cs:81-84`; `MonsterService.cs:158-159` | Idem, sem o +40% | Sem telemetria |
| Venda ao NPC | `ShopService.cs:85-86`; preço `ShopCatalog.cs:231-236` | Preço ÷ 3, ×2 Excelente, + 1/5 por nível; joias 10.000 / 15.000 / 8.000 | Sem telemetria |
| Caixa da Sorte | `ShopService.cs:183`; `InvasionRules.cs:117` | 40% de chance de 10.000 a 100.000 | Sem telemetria |
| Caixa de Kundun +N | `InvasionRules.cs:125` | 50.000 × N, mais um item Excelente | Sem telemetria |
| Blood Castle | `BloodCastleService.cs:296-300`; `BloodCastleRules.cs:41-48` | Vencedor 20.000 a 250.000; perdedor 10.000 a 120.000, por faixa | A cada 2 h (`BloodCastleRules.cs:30`); participação sem telemetria |
| Devil Square | `DevilSquareService.cs:181-184`; `DevilSquareRules.cs:35-43` | 15.000 a 80.000 por colocação e quadrado | Sem telemetria |
| Chaos Castle (vencedor) | `ChaosCastleService.cs:231-233`; `ChaosCastleRules.cs:41` | 2 × a taxa de entrada | Ver sumidouro abaixo |

## 2. Sumidouros de Zen (destroem Zen)

| Sumidouro | Onde | Valor por evento |
|---|---|---|
| Compra ao NPC (preço base) | `ShopService.cs:52-59`; `ShopCatalog.cs:204-228` | Preço fixo ou 200 + 3 × nível² |
| Máquina do Caos: aprimoramento +10 a +15 | `InventoryRules.cs:412`; `ChaosMixRules.cs:53-54,153-164` | 2.000.000 × (nível − 8); ~846 milhões esperados por peça +15 (`itemization-design`) |
| Máquina: arma do Caos, asas, convites, capa, frutas | `ChaosMixRules.cs:56-69,109-114`; `BloodCastleRules.cs:33-34`; `DevilSquareRules.cs:45-46`; `FruitRules.cs` | 10.000 a 50.000 por ponto de chance; capa 50.000 a 850.000; convite 100.000 a 1.600.000; fruta 3.000.000 |
| Criar e curar pet (Treinador) | `InventoryRules.cs:247,271` | Receita do pet; cura por pet |
| Conserto | `ItemService.cs:258`; `DurabilityRules.cs:117-126` | 3 × (preço de venda)^0,75 × desgaste; ×1,4 quebrado; ×2,5 na mochila |
| Missão (aceitar) | `ItemService.cs:325`; `QuestRules.cs:29-35` | 1M, 2M, 3M, 2M (DK: 8M no total) |
| Fundar guilda | `GuildService.cs:16,61` | 1.000.000 |
| Teleporte "/move" | `WorldService.cs:101`; `MapTravelRules.cs:45-48` | 2.000 |
| Tirar item do baú | `VaultService.cs:102,123`; `VaultRules.cs:21` | 10 + 2 × nível (12 a 810) |
| Entrada do Chaos Castle | `ChaosCastleService.cs:321`; `ChaosCastleRules.cs:26` | 25.000 a 650.000; o vencedor recebe 2 taxas, então somem (n − 2) taxas por partida |
| Morte (monstro ou jogador, fora de guerra e cerco) | `WorldPvpService.cs:153,182`; `MonsterService.cs:134`; `PkRules.cs:74,82` | 2% do Zen carregado (PK 3–10%); o Zen do baú não é tocado |

## 3. Transferências (só mudam de dono)

| Fluxo | Onde | Observação |
|---|---|---|
| Troca | `TradeService.cs:229-230` | Sem taxa (#95); sem transação (P-02) |
| Loja pessoal | `PersonalStoreService.cs:150-151` | Sem taxa; preço até 2 bilhões (`:17`); sem transação |
| Personagem ↔ baú da conta | `VaultService.cs:165-166` | Teto 999.999.999 (`VaultRules.cs:18`) |
| Imposto do castelo → cofre | `ShopService.cs:60`; `ItemService.cs:196`; `CastleSiegeRules.cs:48,56-57` | 0 a 3% sobre compra e máquina; zero durante o cerco (`CastleSiegeService.cs:328-335`) |
| Cofre → lorde | `CastleSiegeService.cs:358-362` | Até 50 milhões por saque, sem limite de saques (`CastleSiegeRules.cs:50`) |
| Item do PK que cai no chão | `WorldPvpService.cs:184+` | Vai para quem pegar |

## 4. Itens: entram e saem

| Entra | Onde | Por evento |
|---|---|---|
| Drop comum e Excelente | `ItemCatalog.cs:360-364,414-425` | 3% por abate; Excelente 1%; sempre +0; uniforme no catálogo (P-13) |
| Joias e especiais | `ItemCatalog.cs:370-384` | Bless 0,5%; Soul 0,25%; Chaos 0,6%; Vida 0,2%; Criação 0,1%; … (soma 3,3%) |
| Ancient | `AncientRules.cs:44-45` | 0,5% |
| Caixas | `InvasionRules.cs:112-126` | Sorte: 35% joia, 25% item; Kundun: item Excelente |
| Lord Mix | `CastleSiegeRules.cs:52-53` | 3 joias por dia, só para o dono do castelo |
| Chaos Castle | `ChaosCastleRules.cs:33-38` | Monstros derrubam Bless e Soul; vencedor 90% de uma joia |
| Blood Castle | `BloodCastleService.cs:290-296` | Vencedor ganha uma Chaos |

| Sai | Onde |
|---|---|
| Joias gastas no aprimoramento e na máquina | `JewelRules.cs:68-71`; `InventoryRules.cs:377-442` |
| Item destruído na falha da máquina | `InventoryRules.cs:416-423` |
| Venda ao NPC | `ShopService.cs:85-86` |

## 5. Leitura (não decisão)

1. **O maior sumidouro previsto é o aprimoramento +10 a +15**: centenas de milhões por peça. Ele só age para quem chega a +9; antes disso, os sumidouros são pequenos (teleporte, conserto, baú, compras).
2. **Faixa média sem sumidouro grande**: entre o fim das missões (8M no DK) e o +10, quase nada destrói Zen em volume. Sinal a medir: massa monetária crescendo nessa faixa.
3. **"Zen +40%" somado por peça** multiplica a principal torneira; com várias peças, o abate rende mais que o dobro. Confirmar o original (`pesquisar-mecanica-mu`). Desde a #191 a torneira do abate é cerca de 47% da de antes (Zen ou item, 50%) e depende de o jogador pegar a pilha.
4. **Castelo concentra**: imposto (transferência de todos para um), Lord Mix (torneira de joias para um), saque sem limite de vezes.
5. **Joias ancoradas no piso de NPC** (10k/15k/8k): o preço entre jogadores não deveria cair abaixo disso; sem telemetria, não se sabe onde está.
6. **Sem transação em troca e loja**: o caminho de duplicação mais provável; resposta em `references/fundamentos.md`, seção 4.

## 6. O que medir primeiro (`telemetry-analytics`)

| Medida | Origem no código |
|---|---|
| Zen criado por origem por dia | Linhas da seção 1 |
| Zen destruído por origem por dia | Linhas da seção 2 |
| Massa monetária ativa (personagens + baús de contas ativas) | `Characters.Zen`, `Accounts.VaultZen` |
| Joias criadas × gastas por dia | Seção 4 |
| Valor de cada troca e venda, com origem e destino | Hoje só `ILogger` |

## 7. Perguntas para o Diretor

1. A correção de concorrência em troca e loja (P-02) vem antes de qualquer teste com outros jogadores?
2. Qual telemetria econômica mínima entra antes de abrir o servidor (as cinco medidas acima)?
