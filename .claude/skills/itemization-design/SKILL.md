---
name: itemization-design
description: Analisar os itens do MU Classic Evolution - aprimoramento +0 a +15 com as joias e a máquina do Caos (chances reais e perda na falha), Excelente, Ancient, asas, drop e raridade, valor do item - e avaliar qualquer sistema novo de item pela curva de poder e pelo efeito no PvP e na economia. Use antes de mexer em chance, opção, drop ou receita, e ao receber ideia de item, set, socket ou receita nova.
user-invocable: false
---

# Itemização — poder, raridade e risco dos itens

## Identificação

| Campo | Valor |
|---|---|
| Nome | `itemization-design` |
| O que é | Como ler o poder e a raridade dos itens a partir do código, medir a curva de poder do equipamento e avaliar um sistema novo de item |
| Agentes responsáveis | `mu-game-designer` (regra e original), `backend-multiplayer-engineer` (código), `qa-security-engineer` (item, troca e duplicação) |
| Última revisão | 2026-12-09 |
| Versão | 1.3 |

## Finalidade

"Equipamentos relevantes e valiosos" e "aprimoramento de equipamentos" estão na diretriz do Diretor de 2026-12-09 (oficialização pendente). No MU, o item é o objetivo da caça e a moeda informal. A skill ensina a responder, com números do código: quanto um item muda o poder, quanto custa chegar nele, quão raro ele é e o que acontece se um sistema novo mudar isso. **Não fixa chance, bônus nem receita.**

## Use quando / Não use quando

Use quando:
- for mexer em chance de joia ou da máquina do Caos, opção Excelente, Ancient, asas ou drop;
- alguém disser que um item "não vale a pena" ou "decide tudo";
- chegar ideia de item novo, set, socket, receita, proteção contra falha ou item de evento.

Não use quando (vá para):
- filtro e ficha da ideia → `mmorpg-game-design`;
- efeito do item no TTK e na matriz de classes → `pvp-balancing`;
- o Zen e as joias como moeda, sumidouro da falha → `mmorpg-economy`;
- item ou chance vendidos por dinheiro (a falha é onde a loja vira pay-to-win) → `game-monetization`;
- duplicação, transação, gravação → `database-persistence`; trapaça → `server-authority-anticheat`;
- recompensa de evento ou boss → `world-bosses-events`; Lord Mix → `castle-siege`;
- como é no original → `pesquisar-mecanica-mu`.

## Estado no projeto

**Duas armas (#194, com #196 e #197; aplicadas, aguardando o Diretor ver no jogo):** Dark Knight e Magic Gladiator levam espada, machado ou maça de uma mão nas duas mãos, sem escudo; ataque físico inteiro (atributos + média das duas armas) × 1,1, magia pela média sem bônus, dano próprio da habilidade por fora (`Persistence/DualWieldRules.cs:131-137`); a arma quebrada não conta como segunda arma (`DualWieldRules.CountingWeapons`, #196); "Dano +2%" e velocidade Excelentes pela média, "Chance de Excelente" e "Dano + nível/20" somam (#197); desgaste sorteado entre as duas; golpe da arma de qualquer mão; a Defesa só com escudo. Números do QA (Dark Knight 380, Força 1100): 903 sozinha 2290; duas 903 inteiras 2519; 903 + Espada Curta inteira 2477 (+8,2%, como no original). Em aberto: velocidade Excelente (a referência soma); cajado do Magic Gladiator.

**Lojas de Lorencia (#195; aguardando o Diretor ver no jogo):** o Hanzo vende só as 11 armas e escudos do Dark Knight; o Armeiro provisório (NPC 14), fora da ponte leste, vende os sets do Dark Knight, do Magic Gladiator e do Dark Lord, os orbes e o Cetro Simples; flechas também no bar; preços não mudaram e nenhum item novo entrou à venda (`Persistence/ShopCatalog.cs`).

Aprovado: **#25** (+0 a +15; Excelente; sockets simplificados), **#63** (drop: margem 15 níveis, 3% e 1%), **#70** (joias Bless, Soul, Life; NPC compra a 1/3), **#71** (máquina do Caos; falha destrói), **#89** (durabilidade), **#90** (Sorte, Vida, opções Excelentes), **#91** (efeito das opções Excelentes), **#92** (asas e escudos), **#93** (Ancient), **#110** (frutas e outras receitas), **#114** (anéis e colares).

Implementado (conferido em 2026-12-09; `Persistence/` = `Server/src/MuClassicEvolution.Server.Persistence/`, `Host/` = `Server/src/MuClassicEvolution.Server.Host/`):

| Peça | Onde |
|---|---|
| +1 por nível: arma +2 de dano, peça +3 de defesa, escudo +1 | `Persistence/ItemCatalog.cs:319-332` |
| Bless +0→+6 100%; Soul +6→+9 50% (75% com Sorte); falha volta o item a +0; joia gasta | `Persistence/JewelRules.cs:20-44,68-71` |
| Máquina +9→+15: 60, 55, 50, 45, 40, 35%; custo (nível−8) Bless + (nível−8) Soul + 1 Chaos + 2.000.000 Zen × (nível−8); falha destrói tudo, item incluso | `Persistence/ChaosMixRules.cs:53-54,153-164`; `InventoryRules.cs:377-442` |
| Taxa do castelo sobre o Zen da mistura, cobrada mesmo na falha | `InventoryRules.cs:383,400,412` |
| Outras receitas: arma do Caos, asas 1ª e 2ª, convites, capa, frutas | `ChaosMixRules.cs:56-69,109-114`; `BloodCastleRules.cs:33-34`; `DevilSquareRules.cs:45-46`; `FruitRules.cs` |
| Valor na receita: preço × (nível+1), ×2 se Excelente | `ChaosMixRules.cs:83-87` |
| Drop: 3% por abate, Excelente 1% (dentro dos 3%), margem 15 níveis; especiais sorteados antes (soma 3,3%); item cai sempre +0; sorteio uniforme no catálogo (P-13) | `ItemCatalog.cs:360-384,414-425` |
| Opções: Skill 50%, Sorte 20% (+5% crítico, +25% Soul), Vida +4/nível até +16; Excelente com 1 opção (75%) ou 2 (25%) | `Persistence/ItemOptions.cs:34-48,105-147` |
| Soma do equipamento; "Dano +nível/20" e dano fixo ×9,6; Zen +40% por peça, somado entre peças; redução de dano até 40% | `ItemOptions.cs:170-260,288-291` |
| Ancient: 0,5% (próprio), bônus alto 30%, +5/+10 Vitalidade | `Persistence/AncientRules.cs:44-49` |
| Asas: dano e absorção em % + por nível (1ª 12%+2, 2ª 32%+1 / 25%+2); absorção até 90% no PvP | `Persistence/WingShieldRules.cs:66-82`; `Host/WorldPvpService.cs:105` |
| Durabilidade e conserto (mochila 2,5×) | `Persistence/DurabilityRules.cs:72-129`; `Host/ItemService.cs:232-267` |
| Testes: `JewelTests`, `ChaosMixTests`, `ItemOptionsTests`, `AncientTests`, `WingShieldTests`, `DurabilityTests` | `Server/tests/MuClassicEvolution.Server.Gameplay.Tests/` |

Divergências conhecidas (vale o código; correção espera o Diretor):
- **H-3**: o documento fala em Excelente "10% flat"; o código usa a chance da opção da arma (#91) (`CombatFormulas.cs:93-94,160-174`).
- **H-13**: sockets aprovados na #25, não implementados; valores pendentes (`DECISIONS.md:259`).
- `GDD.md:92-93` diz "curva exata pendente" e "Excelente com 2 opções"; o código tem a curva e 1 ou 2 opções.
- A #70 lista Soul de +9 a +15 com 45–20%; a #71 levou esse trecho para a máquina. Vale a #71.

Lido no código, não testado: o dano da arma **não** passa pela escala 9,6 que multiplica os atributos (`ClassFormulas.cs:22-26`; `CombatFormulas.cs:84-85`; `DurabilityRules.cs:72-73`). Efeito em `examples/`.

Não existe: sockets, proteção contra falha, item preso à conta, item com prazo, raridade por mapa, drop ponderado.

Espera decisão do Diretor: qualquer chance, bônus, receita ou opção nova; sockets (H-13); P-13. Tudo é **categoria A**, salvo voltar ao original confirmado (B).

## Fundamentos

- **Curva de poder do item**: quanto o item soma ao ataque ou à defesa em cada degrau (+0 a +15, opções, asas), comparado com o que vem dos atributos. Medir em fração do total, não em valor solto.
- **Custo esperado**: com perda na falha, o custo não é o preço de um degrau, é a média sobre as tentativas (cadeia de Markov). Ver `references/fundamentos.md`.
- **Raridade**: abates esperados até o item = 1 ÷ chance por abate, por nível de monstro.
- **Valor**: preço de NPC (piso), valor na receita (`ChaosMixRules.cs:83-87`) e preço entre jogadores (sem medida hoje).
- **Perda na falha** é ao mesmo tempo sumidouro (bom para a economia) e o ponto onde uma loja vira pay-to-win (proteção ou chance paga).

## Procedimento

1. **Ler o estado real**. Produzir: tabela do que a tarefa toca, com arquivo:linha.
2. **Montar a curva de poder** com `templates/curva-de-poder-do-item.md`: ataque e defesa do personagem por fonte (atributo, arma, aprimoramento, opções, asas), em fração.
3. **Calcular o custo esperado** de cada degrau e do caminho inteiro (joias, Zen, itens destruídos).
4. **Calcular a raridade**: abates até cada joia e até um item Excelente ou Ancient do nível certo.
5. **Ver o efeito no PvP**: diferença de TTK entre equipamento comum e topo → `pvp-balancing`.
6. **Ver o efeito na economia**: o que entra (drop), o que sai (falha, receita) → `mmorpg-economy`.
7. **Avaliar a proposta**: o que muda em cada uma das tabelas acima; passar pelo filtro (`mmorpg-game-design`, perguntas 6 e 7).
8. **Fechar** com medidas e perguntas; valor novo vai por `decisao-estrategica`.

## Como analisar

- **O item pesa?** Se o aprimoramento inteiro (+15) soma menos que poucos níveis de atributo, a diretriz de "equipamentos relevantes" está em tensão. Apresente como pergunta.
- **Onde está o poder de verdade?** No ataque, opções Excelentes e asas multiplicam; o +N soma. Na defesa, as peças somam muito mais.
- **Falha com destruição**: quem ganha é quem tem estoque de joias e de itens +9; mede-se concentração de +13/+15 por jogador.
- **Drop uniforme (P-13)**: cada item novo no catálogo dilui os outros. Qualquer sistema que adicione muitos itens muda a raridade de todos.
- **Sistema novo**: cria camada (socket, refino)? Muda a escala do poder? Cria proteção vendável? Cria item que não sai de circulação?

## Boas práticas e erros comuns

| Erro | Por que acontece | O que fazer |
|---|---|---|
| Usar a curva da #70 para +9 a +15 | Texto antigo | Máquina da #71 (`ChaosMixRules.cs:53`) |
| Dizer "Excelente 10%" | Documento | Chance da opção (#91), H-3 |
| Comparar só o valor do degrau | Esquece a perda | Custo esperado com a cadeia |
| Somar Zen +40% como se fosse uma vez | Texto do original | O código soma por peça (`ItemOptions.cs:207`); confirmar o original |
| Propor sockets "como no MU" | Socket é do MU moderno | H-13; é A |
| Fixar chance nova | Pedido comum | Símbolo e opções |

## Riscos

| Risco | Sinal que antecipa |
|---|---|
| Item irrelevante frente ao atributo | Jogador de +15 perde para outro de +0 com mais nível |
| Item decide tudo (concentração de poder) | TTK de 1–2 golpes entre +15 e comum (`pvp-balancing`) |
| Duplicação de item valioso | Itens +13 a +15 surgindo além do que as joias explicam (`mmorpg-economy`) |
| Diluição do drop a cada catálogo novo (P-13) | Queda nos drops por item depois de uma atualização |
| Comercial: proteção ou chance paga | Proposta de loja tocando na falha → `game-monetization` |

## Qualidade, aceitação e métricas

Pronta quando: usa as chances do código; mostra a curva de poder em fração; dá o custo esperado com perda; dá a raridade em abates; aponta o efeito no PvP e na economia pelas skills certas; termina em perguntas. Métricas a pedir (`telemetry-analytics`): tentativas e resultados por degrau; itens destruídos por dia; itens +N existentes por nível de aprimoramento; joias criadas × gastas; drops Excelente e Ancient por dia.

## Arquivos de apoio

- `references/fundamentos.md` — leia ao calcular custo esperado, raridade e curva de poder; tem as referências de mercado sobre aprimoramento e perda.
- `examples/curva-do-aprimoramento-e-peso-do-item.md` — leia antes do primeiro cálculo: custo esperado de +0 a +15 e o peso da arma no ataque do DK.
- `templates/curva-de-poder-do-item.md` — use para entregar uma análise de item ou de sistema de item.
- `checklists/validacao.md` — confira antes de entregar.

## Fontes

- `JewelRules.cs`, `ChaosMixRules.cs`, `InventoryRules.cs`, `ItemCatalog.cs`, `ItemOptions.cs`, `AncientRules.cs`, `WingShieldRules.cs`, `DurabilityRules.cs`, `ClassFormulas.cs`, `CombatFormulas.cs` (conferidos).
- `DECISIONS.md` #25, #63, #70, #71, #90, #92, #93, #110. Auditoria de 2026-12-09 (H-3, H-13, P-13).
- Pesquisas 03 (2c, padrões 1, 2 e 18) e 04 (2c, 3b, 5).

## Histórico

| Data | Mudança | Motivo |
|---|---|---|
| 2026-12-09 | Versão 1.0 | Biblioteca de skills competitivas (missão do Diretor de 2026-12-09) |
| 2026-12-09 | Versão 1.1: (trecho)/(C) nas citações de pesquisa e legenda em `references/fundamentos.md`; item do filtro na checklist; perfil do DK citado na linha certa (`ClassFormulas.cs:62-67`); modelo como anexo | Revisão do `project-critic` de 2026-12-09 (`Documentation/Reports/2026-12-09_biblioteca_skills/CRITICA_BIBLIOTECA.md`) |
| 2026-12-09 | Versão 1.2: Citações `arquivo:linha` deslocadas pelo código das #189 a #191 (sem commit) corrigidas pela comparação linha a linha com o último commit; nenhum texto mudou | Decisão #191 (aplicada, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
| 2026-12-09 | Versão 1.3: "Estado no projeto" com as duas armas (#194, #196, #197) e as lojas de Lorencia divididas (#195); citações `arquivo:linha` recalculadas a partir do último commit, cobrindo o código das #193 a #196 sem commit (duas armas, habilidades no clique, lojas); as que caíram em linha mudada foram conferidas à mão | Decisões #193 a #197 (aplicadas, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
