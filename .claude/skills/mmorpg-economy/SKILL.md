---
name: mmorpg-economy
description: Analisar a economia do MU Classic Evolution - torneiras e sumidouros de Zen conferidos no código, joias como moeda informal, troca e loja pessoal, imposto do castelo (transferência), inflação e como medi-la, monopólio, recompensas competitivas, duplicação de item, bots e venda por dinheiro real. Use ao mexer em preço, recompensa, taxa ou fluxo de Zen ou item, e ao receber ideia de mercado, leilão ou moeda nova.
user-invocable: false
---

# Economia de MMORPG — Zen, joias e mercado

## Identificação

| Campo | Valor |
|---|---|
| Nome | `mmorpg-economy` |
| O que é | Como mapear o que cria e o que destrói Zen e itens, medir inflação e concentração, e avaliar uma mudança pelo efeito no balanço |
| Agentes responsáveis | `mu-game-designer` (regra), `backend-multiplayer-engineer` (fluxos no código), `qa-security-engineer` (duplicação e trapaça) |
| Última revisão | 2026-12-09 |
| Versão | 1.3 |

## Finalidade

"Economia ativa entre jogadores" está na diretriz do Diretor de 2026-12-09 (oficialização pendente). Num jogo com troca livre, cada recompensa nova é Zen ou item que entra; sem sumidouro proporcional, os preços sobem e o novato fica de fora. A skill ensina a montar o balanço a partir do código, a separar o que é medível hoje do que exige telemetria e a preparar a resposta a duplicação. **Não fixa preço, taxa nem recompensa.**

## Use quando / Não use quando

Use quando:
- for criar ou mudar preço, taxa, recompensa de Zen ou de item, custo de serviço;
- alguém disser que "o Zen não vale nada", "tudo está caro" ou "alguém tem Zen demais";
- surgir suspeita de duplicação, bot ou venda por dinheiro real;
- chegar ideia de leilão, mercado central, moeda nova ou imposto.

Não use quando (vá para):
- filtro e ficha da ideia → `mmorpg-game-design`;
- custo e raridade de item e aprimoramento → `itemization-design`;
- o castelo, o cofre e o Lord Mix como regra do cerco → `castle-siege`;
- recompensa de evento como conteúdo → `world-bosses-events`;
- transação, concorrência, recuperação de dado → `database-persistence`;
- incidente em produção, punição, comunicação → `live-operations`;
- trapaça pelo cliente → `server-authority-anticheat`; o que registrar → `telemetry-analytics`;
- qualquer coisa paga com dinheiro real → `game-monetization`.

## Estado no projeto

**Lojas de Lorencia (#195; aguardando o Diretor ver no jogo):** o Hanzo vende só as 11 armas e escudos do Dark Knight; o Armeiro provisório (NPC 14), fora da ponte leste, vende os sets do Dark Knight, do Magic Gladiator e do Dark Lord, os orbes e o Cetro Simples; flechas também no bar; preços não mudaram e nenhum item novo entrou à venda (`Persistence/ShopCatalog.cs`).

Aprovado: **#63** (drop no chão, reservado 15 s, some em 2 min), **#191** (aplicada, aguardando o Diretor ver no jogo: o Zen do abate cai no chão e precisa ser pego; Zen ou item, nunca os dois; sem item, Zen em 50% dos abates; nada na Devil Square; fica inteiro com quem pega), **#70** (NPC compra joia a 1/3; ninguém vende joia), **#71** (máquina), **#89** (conserto), **#95** (troca, sem taxa), **#96** (loja pessoal), **#104** (imposto do castelo, cofre, Lord Mix), **#115** (invasões e caixas), **#18** (guilda).

Implementado (conferido em 2026-12-09; `Persistence/` = `Server/src/MuClassicEvolution.Server.Persistence/`, `Host/` = `Server/src/MuClassicEvolution.Server.Host/`). Todas as linhas que mudam Zen no servidor foram listadas por busca; o balanço completo está em `examples/`.

| Tipo | Principais | Onde |
|---|---|---|
| Torneiras de Zen | Abate: pilha no chão (#191), só quando não saiu item e com 50% (nível × 50 ±20%, × 1 + 0,4 por peça com "Zen +40%" no golpe e nas habilidades; sem o bônus no corvo e nas invocações); o Zen só entra quando alguém pega a pilha, e a pilha não pega some em 2 min. Venda ao NPC, caixas, eventos, saque do cofre do castelo | sorteio `ZenDropRules.cs:27-35` e `ItemCatalog.cs:34`; bônus `CombatService.cs:229` e `SkillService.cs:57`; crédito ao pegar `ItemService.cs:147-148`; `ShopService.cs:85-86,183`; `BloodCastleService.cs:300`; `DevilSquareService.cs:184`; `ChaosCastleService.cs:233`; `CastleSiegeService.cs:362` |
| Sumidouros de Zen | Compra ao NPC, máquina do Caos (+ taxa), conserto, missão, guilda, teleporte, cofre (taxa de saque), Chaos Castle, morte | `ShopService.cs:59`; `InventoryRules.cs:247,271,412`; `ItemService.cs:258,325`; `GuildService.cs:61`; `WorldService.cs:101`; `VaultService.cs:102,123`; `ChaosCastleService.cs:321`; `WorldPvpService.cs:182` |
| Transferências | Troca, loja pessoal, baú da conta, imposto → cofre do castelo | `TradeService.cs:229-230`; `PersonalStoreService.cs:150-151`; `VaultService.cs:165-166`; `ShopService.cs:60`; `ItemService.cs:196` |
| Itens que entram | Drop (3% + especiais 3,3%), caixas, Lord Mix (3 joias por dia), prêmios de evento e do Golden Archer | `ItemCatalog.cs:360-425`; `InvasionRules.cs:112-126`; `CastleSiegeRules.cs:52-53` |
| Itens que saem | Falha da máquina (destrói), joias gastas, venda ao NPC | `InventoryRules.cs:377-442`; `JewelRules.cs:68-71` |

Divergência e correção da auditoria (achado desta skill):
- A auditoria atribui "compra, conserto e mistura" a `InventoryRules.cs:247,271,412`; na verdade 209 e 233 são criar e curar pet do Treinador. Compra é `ShopService.cs:59` e conserto `ItemService.cs:258`.
- A auditoria não lista a torneira das caixas (`ShopService.cs:183`) nem o sumidouro da missão (`ItemService.cs:325`).

Lido no código, não reproduzido (risco alto): troca e loja pessoal sem transação nem controle de concorrência (P-02, P-03) → `database-persistence`. Não há marca de item intransferível (`TradeRules.cs:29-32`). Registro só em `ILogger` (`TradeService.cs:232`; `PersonalStoreService.cs:164`).

Não existe: telemetria econômica, índice de preços, mercado central, leilão, taxa de troca, limite de Zen por dia, detecção de bot, item preso à conta.

Espera decisão do Diretor: qualquer preço, taxa, recompensa ou sumidouro novo; P-02 (prioridade antes de abrir o servidor). Mudança de regra é **categoria A**.

## Fundamentos

- **Torneira** cria Zen ou item do nada; **sumidouro** destrói; **transferência** só muda de dono (o imposto do castelo é transferência: sai do comprador e entra no cofre, e o dono saca). O preço base do NPC é sumidouro.
- **Massa monetária ativa** = Zen em personagens + baús de contas ativas. **Inflação** = massa e preços subindo mais rápido que a produção de bens.
- **Joia como moeda**: o NPC paga um piso fixo (Bless 10.000, Soul 15.000, Chaos 8.000; `ShopCatalog.cs:209-211,231-236`) e ninguém vende; isso ancora o preço entre jogadores. Hipótese no MU (pesquisa 04 [46] (C, trecho)).
- **Duplicação** é torneira ilegal; com troca livre, espalha em horas.
- **Recompensas competitivas** (imposto e cofre do castelo, Lord Mix, prêmios dos eventos, item que cai do PK): medir valor por evento e por guilda e a parcela que vai às N maiores, separando torneira de transferência; inventário e método em `references/fundamentos.md` §7.
- Métodos de medida e playbook: `references/fundamentos.md`.

## Procedimento

1. **Mapear os fluxos** que a tarefa toca com `templates/balanco-torneiras-sumidouros.md`, linha a linha, arquivo:linha.
2. **Classificar** cada linha: torneira, sumidouro ou transferência; Zen ou item.
3. **Quantificar por evento** (Zen por abate, por tentativa, por evento). O que depende de quantos jogadores fazem: símbolo.
4. **Estimar a proporção** sumidouro ÷ torneira por faixa de jogador (novato, médio, topo). Sem telemetria, diga que é estimativa.
5. **Testar a proposta**: o que muda no balanço; quem ganha poder de compra; abre caminho para duplicação, bot ou monopólio?
6. **Pedir a medida** (`telemetry-analytics`): os itens da seção 3a da pesquisa 04.
7. **Filtro** (`mmorpg-game-design`, perguntas 2, 3 e 7) e perguntas para o Diretor.

## Como analisar

- **Novato × topo**: as torneiras crescem com o nível (Zen por abate) e com o equipamento (+40% por peça); os sumidouros grandes (máquina, frutas) são de topo. Onde o novato perde poder de compra?
- **Concentração**: castelo (imposto + Lord Mix + saque sem limite de vezes), spots e bosses geram riqueza para poucos. Medir Gini e donos.
- **Duplicação**: qualquer fluxo sem transação é suspeito; a resposta segue o roteiro de 5 etapas (`references/`).
- **Bot e venda por dinheiro real**: torneira automática (abate) + troca livre = alvo. Restringir a troca tende a ser antipadrão (**Hipótese**: o caso RuneScape, 04 [61][62] (trecho), foi lido só pelo trecho); preferir detecção e punição.

## Boas práticas e erros comuns

| Erro | Por que acontece | O que fazer |
|---|---|---|
| Contar o imposto do castelo como sumidouro | Sai do comprador | É transferência; só o preço base some |
| Esquecer o Zen das caixas e da missão | Ausentes da auditoria | Ver o balanço em `examples/` |
| Dizer que joia é vendida por NPC | Há preço fixo no catálogo | O preço é valor de receita; o NPC só compra |
| Somar recompensa nova sem sumidouro | Recompensa é popular | Mostrar o par na ficha |
| Tratar duplicação só como defeito técnico | O efeito é econômico | Roteiro: conter, medir, remover, comunicar, prevenir |
| Fixar preço ou taxa | Pedido comum | Símbolo e opções |

## Riscos

| Risco | Sinal que antecipa |
|---|---|
| Duplicação pela troca ou loja (P-02) | Item ou Zen que aparece sem origem; dois registros de venda do mesmo item |
| Inflação | Preço de joia entre jogadores subindo acima do piso de NPC por semanas |
| Monopólio (castelo, spot, boss) | Mesma guilda com cofre e Lord Mix por várias semanas (`castle-siege`) |
| Bots e venda por dinheiro real | Contas novas com muitos abates e troca imediata para uma conta |
| Comercial e legal: venda por dinheiro real e moeda paga trocável | Proposta de loja → `game-monetization` |

## Qualidade, aceitação e métricas

Pronta quando: cada fluxo tem arquivo:linha e tipo; torneira e sumidouro estão separados de transferência; o que não se mede está marcado "sem telemetria"; o efeito em novato e topo está dito; há caminho de duplicação avaliado; termina em perguntas. Métricas (pesquisa 04, 3a): massa monetária ativa; Zen criado e destruído por origem por dia; Zen por jogador por dia; preço de joia entre jogadores; Gini; anomalias de troca.

## Arquivos de apoio

- `references/fundamentos.md` — leia ao medir inflação, concentração ou ao montar a resposta a duplicação; tem o roteiro de incidente e o mercado.
- `examples/balanco-de-hoje.md` — leia antes do primeiro balanço: todas as linhas de Zen do servidor com arquivo:linha.
- `templates/balanco-torneiras-sumidouros.md` — use para toda proposta que mexe em Zen ou item.
- `checklists/validacao.md` — confira antes de entregar.

## Fontes

- Serviços e regras citados acima (conferidos por busca de toda alteração de Zen em `Host/` e `Persistence/`).
- `DECISIONS.md` #18, #63, #70, #71, #89, #95, #96, #104, #115. Auditoria de 2026-12-09 (C, F, P-02, P-03).
- Pesquisa 04 (inteira: 2a–2e, 3a, 4b–4e, 5–7).

## Histórico

| Data | Mudança | Motivo |
|---|---|---|
| 2026-12-09 | Versão 1.0 | Biblioteca de skills competitivas (missão do Diretor de 2026-12-09) |
| 2026-12-09 | Versão 1.1: (trecho)/(C) nas citações de pesquisa e legenda em `references/fundamentos.md`; antipadrão de restringir a troca rebaixado a Hipótese; recompensas competitivas (§7 de `references/fundamentos.md` e Fundamentos); item do filtro na checklist; modelo como anexo; descrição encurtada | Revisão do `project-critic` de 2026-12-09 (`Documentation/Reports/2026-12-09_biblioteca_skills/CRITICA_BIBLIOTECA.md`) |
| 2026-12-09 | Versão 1.2: "Estado no projeto" com o Zen do abate no chão (Zen ou item, 50%, crédito ao pegar): torneira do abate em cerca de 47% da anterior; citações `arquivo:linha` deslocadas pelo código das #189 a #191 (sem commit) corrigidas pela comparação linha a linha com o último commit; nenhum texto mudou | Decisão #191 (aplicada, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
| 2026-12-09 | Versão 1.3: "Estado no projeto" com as lojas de Lorencia divididas (#195; preços e itens à venda iguais); citações `arquivo:linha` recalculadas a partir do último commit, cobrindo o código das #193 a #196 sem commit (duas armas, habilidades no clique, lojas); as que caíram em linha mudada foram conferidas à mão | Decisões #193 a #197 (aplicadas, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
