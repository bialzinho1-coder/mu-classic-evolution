---
name: game-monetization
description: Avaliar qualquer item ou serviço pago do MU Classic Evolution contra pay-to-win - escala de classificação, modelo (assinatura, cosmético, conveniência, token, passe), loja que vira poder no aprimoramento com falha, item pago trocável por Zen, riscos comerciais e legais - e preparar a decisão do Diretor. Use quando surgir qualquer ideia de loja, moeda paga, conta premium ou venda; nada disso está aprovado.
user-invocable: false
---

# game-monetization — avaliar item ou serviço pago contra pay-to-win

## Identificação

| Campo | Valor |
|---|---|
| Nome | `game-monetization` |
| O que é | Método para classificar um item ou serviço pago pelo grau de pay-to-win, medir o efeito dele na economia e no PvP reais do projeto e levar a decisão ao Diretor |
| Agentes responsáveis | `mu-game-designer` (efeito no jogo e na progressão), `software-architect` (o que o servidor teria de ter), `qa-security-engineer` (fraude, duplicação, abuso), `documentation-research-specialist` (fontes e pontos legais) |
| Última revisão | 2026-12-09 |
| Versão | 1.2 |

## Finalidade

O Diretor quer "equipamentos relevantes e valiosos", "aprimoramento de equipamentos" e "economia ativa entre jogadores" (diretriz de 2026-12-09, oficialização pendente). Num jogo de aprimoramento com falha, a loja de dinheiro real encontra exatamente esses três pontos: é onde o MU vende proteção desde 2009 e onde o Black Desert acumulou acusações de pay-to-win (R04 §1 item 3). Esta skill ensina a classificar qualquer oferta paga, mostrar o que ela faria com o Zen, o aprimoramento e o PvP de hoje, e separar o que é risco legal (levar a advogado) do que é decisão de design (levar ao Diretor). Ela **não propõe** modelo, preço nem item.

## Use quando / Não use quando

**Use quando:** alguém sugerir loja, moeda paga, conta premium, assinatura, passe, caixa paga, item de atalho, venda de espaço, de serviço de conta ou de qualquer coisa por dinheiro; quando se falar em "pagar os custos do servidor"; quando um sistema novo criar algo que "poderia ser vendido" (proteção, chance, tempo).

**Não use quando:**
- a pergunta for preço em Zen, torneira, sumidouro ou inflação: `mmorpg-economy`;
- for o registro de transações e o livro-razão de itens: `database-persistence`;
- for o que medir e como (receita, conversão, coortes): `telemetry-analytics`;
- for o efeito de uma oferta na retenção: `player-retention`; comunicação e anúncio da mudança: `live-operations`;
- for venda de moeda por terceiros, robôs e banimento: `mmorpg-economy` e `live-operations`;
- for o valor e a raridade do item em si: `itemization-design`;
- for nome, marca ou arte de outro jogo dentro da loja: `ip-independence`;
- for a proposta de mecânica em geral: `mmorpg-game-design`.

## Estado no projeto

Conferido em 2026-12-09. `P/` = `Server/src/MuClassicEvolution.Server.Persistence/`; `H/` = `Server/src/MuClassicEvolution.Server.Host/`.

**Não aprovado e não existe nada de monetização.** Busca feita em `Server/`, `Client/` e `Documentation/` (fora das pastas de pesquisa) por loja paga, moeda paga, premium, assinatura, caixa paga e termos parecidos:
- nenhuma decisão em `Documentation/Decisions/INDEX.md` trata de monetização, e a lista "Decisões Pendentes" de `DECISIONS.md` também não (a única pendência vizinha é "Estratégia de hospedagem/deploy do servidor");
- no código não há moeda paga, loja paga, conta premium nem campo de conta para isso (`P/Account.cs:7-26` tem só nome, senha, datas, Zen e senha do baú);
- o Zen é a **moeda única** do jogo (#24; `P/Character.cs:70-71`);
- `Documentation/ReverseEngineering/GAMEPLAY_SYSTEMS_RESEARCH.md:34` registra a loja paga do OpenMU como "fora do escopo clássico", e a auditoria (seção G) lista "monetização" entre as lacunas.

**Toda proposta é categoria A** (`decisao-estrategica`): muda o escopo e um sistema fundamental.

**O que existe e seria tocado por uma loja** (é aqui que um item pago vira poder):

| Ponto do jogo | Onde | O que um item pago mexeria |
|---|---|---|
| Joia da Alma: +6→+9 com 50% (75% com Sorte); falha volta a +0 | `P/JewelRules.cs:38-44,68-71` | Proteção da falha, chance maior |
| Máquina do Caos: +10→+15 com 60/55/50/45/40/35%, 2 milhões de Zen por joia exigida; **falha destrói o item** | `P/ChaosMixRules.cs:29-33,53-54,153-163` | Proteção contra destruição, chance maior, desconto de Zen |
| Cada nível de aprimoramento soma +2 de dano na arma e +3 de defesa na peça | `P/ItemCatalog.cs:319-332` | Poder direto no PvP |
| Penalidade de morte: 2% de XP e Zen (até 10% no PK 2); PK 1/2 pode perder item equipado | `P/PkRules.cs:74-85` | Proteção de perda na morte |
| Tempo de PK: 3 h jogando por degrau | `P/PkRules.cs:18` | "Limpar PK" pago |
| Caixas com conteúdo sorteado (Caixa da Sorte, Caixa de Kundun) saem de monstro | #115 | Se vendidas, viram caixa de recompensa paga |
| Baú da conta com taxa de retirada | `H/VaultService.cs:100-102,120-123`; #69, #110 | Espaço ou desconto de taxa |
| Troca e loja pessoal entre jogadores, sem taxa | `H/TradeService.cs:205-236`; `H/PersonalStoreService.cs:140-165`; #95, #96 | Item pago revendido por Zen |
| Não existe vínculo de item à conta: todo item fora do corpo e na mochila é ofertável | `P/TradeRules.cs:29-32`; `P/Item.cs` (sem campo de vínculo) | Qualquer item pago seria trocável por padrão |

**Pré-condições técnicas que já pesam** (qualquer coisa paga herda): P-01 (sessão dupla), P-02 (sem transação: compra paga pode ser duplicada ou perdida), P-10 (sem limite de taxa) — `Documentation/PROJECT_STATUS.md:235-244`.

**Espera decisão do Diretor:** se haverá monetização; que níveis da escala são inaceitáveis num jogo cuja finalidade é o PvP; se algo pago pode virar Zen; se haverá aleatoriedade paga; venda a menores (R04 §6 perguntas 19-24).

## Fundamentos

- **Escala de pay-to-win 0 a 5** (R04 §3b): 0 cosmético não negociável; 1 serviço de conta; 2 conveniência que toca a economia; 3 acelerador de tempo; 4 mitigação de risco (proteção, chance); 5 poder direto ou chance paga de poder. **É um método montado pelo pesquisador a partir de quatro critérios publicados (R04 [58][105][106][107] (C: [105]; trecho: [106][107])) e está marcado como Hipótese**: não é padrão do setor. Apresente sempre assim.
- **Agravantes que sobem um nível** (também Hipótese do relatório): item pago vendável por moeda do jogo; aleatoriedade paga; efeito direto em PvP.
- **No jogo de aprimoramento com falha, o nível 4 é o ponto crítico** (R04 §1 item 3; antipadrão "vender proteção ou chance de aprimoramento", R04 §5).
- **Item de loja trocável é compra indireta de moeda** (BDO 2016, R04 [56] (trecho)). Aqui o Zen compra tudo; hoje todo item é trocável.
- **Ponto legal não é parecer.** A Lei 15.211/2025 (ECA Digital, art. 20) veda caixa de recompensa em jogo direcionado ou de acesso provável por crianças e adolescentes, desde 17/03/2026 (R04 [102], lida). Se aprimoramento pago com chance cabe nisso é **pergunta para advogado** (R04 §7 item 16).
- Modelos, casos e tabela de mercado: `references/fundamentos.md`.

## Procedimento

1. **Descrever a oferta** com as palavras de quem propôs: o que se compra, quanto dura, se é sorteado, se vai para a mochila (vira `Item`) ou para a conta. Produz: cabeçalho de `templates/ficha-avaliacao-item-pago.md`.
2. **Ligar ao jogo de hoje**: em qual linha da tabela "O que existe" acima a oferta mexe, com arquivo:linha conferido. Produz: seção 2 da ficha.
3. **Classificar na escala 0-5** e aplicar os três agravantes, dizendo que a escala é Hipótese de método. Produz: nível base, agravantes, nível final.
4. **Medir o efeito**: na economia (quanto Zen ou item deixa de sair ou passa a entrar; pedir números a `mmorpg-economy`), no aprimoramento (chance acumulada até o nível, com as chances do código) e no PvP (diferença de dano/defesa e de TTK; pedir a `pvp-balancing`). Sem número no código, símbolo e "depende de medida". Produz: seção 4.
5. **Riscos legais e de plataforma**: aleatoriedade paga, venda a menores, divulgação de probabilidade, classificação indicativa; tudo como "levar a especialista", sem conclusão jurídica. Produz: seção 5.
6. **Riscos comerciais**: casos de reação documentados (tabela de `references/fundamentos.md`) e o sinal que anteciparia cada um aqui. Produz: seção 6.
7. **Alternativas**: sempre "não vender", "vender só nível 0-1" e a oferta original; custo técnico de cada uma (P-02 para qualquer compra). Produz: seção 7.
8. **Filtro das dez perguntas** (`mmorpg-game-design`) e efeito na retenção (`player-retention`).
9. **Levar ao Diretor** por `decisao-estrategica`, uma oferta ou uma política por vez.

## Como analisar

- **Pergunta de Bycer** (R04 [105] (C)): há pressão para gastar? Há vantagem exclusiva? Quem não paga progride em ritmo comparável? Responda com o jogo de hoje.
- **Pergunta de Shokrizade** (R04 [106] (trecho)): quem paga supera o tempo ou o progresso que o jogo exige?
- **Conta do aprimoramento**: probabilidade de chegar a +N sem proteção = produto das chances; com proteção que impede a perda, tentativas esperadas = soma de 1/chance por degrau (exemplo em `examples/`). A diferença é o que a loja estaria vendendo.
- **Conta do PvP**: diferença de atributo × peças (`P/ItemCatalog.cs:319-320`) → dano e defesa → TTK em `pvp-balancing`.
- **Caminho do item pago até o Zen**: o item entra em `Item`? Passa por `TradeRules.OfferProblem`? Vai para a loja pessoal? Se sim, há câmbio implícito dinheiro × Zen.
- **Comparar com o original**: o que o MU vendia (R04 [43][44] (trecho: [44])) é referência de risco, não de modelo.

## Boas práticas e erros comuns

| Erro | Por que acontece | O que fazer |
|---|---|---|
| Apresentar a escala 0-5 como padrão do mercado | Ela parece objetiva | Dizer "método do relatório 04, Hipótese" |
| Chamar de "só cosmético" algo que muda a aparência do equipamento | Visual parece neutro | Avaliar a leitura do adversário no PvP (asa, nível do item) com `combat-design` |
| Esquecer que todo item é trocável | Não há campo de vínculo | Dizer se o item pago passa por troca e loja pessoal |
| Tratar proteção de aprimoramento como conveniência | "Não dá poder, só evita perda" | É nível 4: reduz o principal sumidouro de itens |
| Concluir sobre a lei | Pressa | Escrever "levar a advogado" e as perguntas |
| Propor preço ou pacote | Pedido vago | A skill classifica; preço e modelo são do Diretor |
| Ignorar P-02 | Pagamento parece externo | Compra paga sem transação é duplicação ou perda de dinheiro |

## Riscos

| Risco | Sinal que antecipa |
|---|---|
| Pay-to-win percebido (comercial) | Itens de nível 4-5 na proposta; poder concentrado em quem paga; queixa pública |
| Câmbio dinheiro × Zen fora de controle | Item pago aparecendo em troca e loja pessoal; preço em Zen do item pago subindo |
| Sumidouro de itens enfraquecido | Menos itens destruídos na máquina do Caos depois da oferta (`telemetry-analytics`) |
| Enquadramento como caixa de recompensa (legal) | Qualquer conteúdo sorteado comprado com dinheiro |
| Mudança de probabilidade sem aviso (legal e comercial) | Chance de aprimoramento alterada sem nota pública (MapleStory, R04 [98]) |
| Compra duplicada ou perdida (técnico) | P-02 aberto; reclamação de cobrança sem item |
| Mudança sem diálogo em jogo "clássico" | Anúncio sem consulta (WoW Classic 2023, R04 [22][23] (trecho: [23])) |

## Qualidade, aceitação e métricas

- **Bom trabalho:** ficha completa, cada ponto do jogo com arquivo:linha, nível na escala com a ressalva de Hipótese, efeito em economia e PvP medido ou com símbolo, riscos legais como perguntas, alternativas com "não vender".
- **Pronto quando:** `checklists/validacao.md` todo "sim".
- **Medir depois (se o Diretor aprovar algo):** fração de pagantes por faixa de poder, itens destruídos por aprimoramento antes e depois, preço em Zen do item pago, retenção de não pagantes, queixas (R04 §6 "Métricas"; registro com `telemetry-analytics`).

## Arquivos de apoio

- `references/fundamentos.md` — leia ao classificar: escala completa com exemplos, os cinco modelos, pontos de poder no aprimoramento, tabela legal, referências de mercado.
- `examples/tres-itens-hipoteticos.md` — leia antes da primeira ficha: três ofertas inventadas classificadas contra o código de hoje.
- `templates/ficha-avaliacao-item-pago.md` — use para cada oferta avaliada.
- `checklists/validacao.md` — confira antes de entregar.

## Fontes

- `Documentation/Research/Competitivo/04_economia_monetizacao_retencao_operacao.md` (§1, §2c, §3b, §5, §6 perguntas 19-24, §7, bibliografia [5][15]-[23][28][43][44][54]-[58][63][67][68][74]-[76][93]-[107] (C: [19][57][105]; trecho: [15][16][17][18][19][21][23][28][44][55][56][57][63][75][76][93][94][95][96][97][99][100][101][103][104][106][107])).
- `Documentation/Reports/2026-12-09_biblioteca_skills/AUDITORIA_SISTEMAS_COMPETITIVOS.md` (D, F, G).
- `Documentation/PROJECT_STATUS.md` §6 (P-01, P-02, P-10); decisões #24, #69, #71, #94, #95, #96, #110, #115.

## Histórico

| Data | O que mudou | Por quê |
|---|---|---|
| 2026-12-09 | Criação (v1.0) | Missão da biblioteca de skills; monetização é lacuna (auditoria G) |
| 2026-12-09 | Versão 1.1: (trecho)/(C) nas citações de pesquisa e legenda em `references/fundamentos.md`; "gatilho de revolta mais forte" rebaixado a Hipótese; ficha como anexo | Revisão do `project-critic` de 2026-12-09 (`Documentation/Reports/2026-12-09_biblioteca_skills/CRITICA_BIBLIOTECA.md`) |
| 2026-12-09 | Versão 1.2: Citações `arquivo:linha` deslocadas pelo código das #189 a #191 (sem commit) corrigidas pela comparação linha a linha com o último commit; nenhum texto mudou | Decisão #191 (aplicada, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
