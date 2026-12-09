# Exemplo trabalhado — três itens de loja HIPOTÉTICOS classificados contra o jogo de hoje

> **Exemplo de método, não proposta.** Ninguém propôs loja, preço nem item; **não existe monetização aprovada** no projeto. Os três itens foram inventados para mostrar a escala em três níveis diferentes e o que cada um faria com a economia e o PvP **reais** do código. Tudo o que é do código tem arquivo:linha conferido em 2026-12-09. A escala 0-5 é o método do relatório 04 §3b, marcado como **Hipótese**.
>
> `P/` = `Server/src/MuClassicEvolution.Server.Persistence/`; `H/` = `Server/src/MuClassicEvolution.Server.Host/`.

## Item A — "Visual de asas" (aparência alternativa, sem atributo)

**O que faria:** troca o desenho das asas equipadas por outro; não muda dano, absorção nem opção.

**O jogo de hoje:** as asas dão dano percentual e absorção que crescem com o nível do item (`P/WingShieldRules.cs:78-82`); as de 2º nível podem ter opção extra (`:38-41`). No PvP, o adversário lê o perigo pelo que vê (asa de 1º ou 2º nível, brilho do aprimoramento).

**Classificação:**
- Nível base **0** (cosmético).
- Agravante "trocável": se o visual for entregue como `Item` na mochila, passa por `P/TradeRules.cs:29-32` e pela loja pessoal (`H/PersonalStoreService.cs:149-151`) → **1**. Entregue como direito da conta, não sobe.
- Agravante "efeito em PvP": **depende do desenho.** Se o visual faz uma asa de 1º nível parecer de 2º (ou esconde o nível), muda a leitura do adversário — é informação de combate, não só aparência. Levar a `combat-design` (legibilidade). Se não esconder nada, não sobe.

**Economia:** nenhum Zen entra nem sai. Se trocável, cria câmbio implícito dinheiro × Zen (`mmorpg-economy` mede).
**PvP:** nenhum atributo; risco só de legibilidade.
**Resultado:** 0 a 1, ou 2 se esconder informação de combate. Alternativa limpa: visual preso à conta e que preserve a leitura de nível e tipo de asa.

## Item B — "Baú ampliado sem taxa de retirada" (serviço de conveniência)

**O que faria:** mais espaço no baú da conta e retirada sem taxa.

**O jogo de hoje:**
- Baú de 8 × 15 por conta (`P/VaultRules.cs:14-15`), compartilhado entre os personagens da conta (`P/MuDbContext.cs:68-75`).
- Taxa de retirada `10 + 2 × nível` Zen (`P/VaultRules.cs:21`; cobrada em `H/VaultService.cs:100-102,120-123`): 810 Zen no nível 400. O Zen de um monstro é `nível × 50 ± 20%` (auditoria D; `P/CombatFormulas.cs:73-78`, não reaberto aqui).

**Classificação:** nível base **2** (conveniência que toca a economia). Não trocável se for serviço da conta. Efeito em PvP: indireto.

**Economia:** a taxa do baú é um sumidouro (auditoria D), mas pequeno: a isenção quase não muda a massa de Zen. **O espaço pesa mais:** quem guarda mais itens especula mais na troca e na loja pessoal, e o baú é da conta, o que facilita passar itens entre os próprios personagens. Medir com `mmorpg-economy` antes de concluir.
**PvP:** nenhum direto; vantagem de quem revende e equipa a guilda (Hipótese).
**Precedente:** abas de baú do PoE, "opcionais, mas necessárias" para negociar (R04 [75] (trecho), percepção C); Value Pack do BDO com desconto no imposto (R04 [57] (C, trecho)).
**Resultado:** 2. A pergunta para o Diretor é se espaço de comércio pago é aceitável num jogo de "economia ativa entre jogadores".

## Item C — "Talismã de proteção da máquina do Caos" (mitigação de risco)

**O que faria (premissa do exemplo):** consumido a cada tentativa de +10 a +15; se a tentativa falhar, o item **não é destruído** e fica no nível em que estava. As joias e o Zen continuam sendo gastos.

**O jogo de hoje:**
- +10 a +15 só na máquina do Caos, com 60, 55, 50, 45, 40 e 35% (`P/ChaosMixRules.cs:53`).
- Para ir de +N a +N+1 entram k Bênçãos, k Almas, 1 Caos e `2 mi × k` Zen, com k = N − 8 (`P/ChaosMixRules.cs:54,160-163`).
- **Falhar destrói tudo o que foi colocado, inclusive o item** (`P/ChaosMixRules.cs:29-33`; #71).
- Cada nível soma +2 de dano na arma e +3 de defesa na peça de armadura (`P/ItemCatalog.cs:301-302,309-314`).

**Conta (só as chances do código; custo de chegar ao +9 fora da conta):**

| | Sem talismã (hoje) | Com o talismã hipotético |
|---|---|---|
| Chance de ir de +9 a +15 sem falhar | 0,60 × 0,55 × 0,50 × 0,45 × 0,40 × 0,35 ≈ **1,04%** | — (a falha não perde o item) |
| Itens de +9 consumidos, em média, para um +15 | 1 ÷ 0,0104 ≈ **96** | **1** |
| Pares Bênção + Alma gastos, em média | ≈ **423** | Σ k ÷ chance ≈ **50** |
| Joias do Caos, em média | ≈ **212** | Σ 1 ÷ chance ≈ **13** |
| Zen da máquina, em média | ≈ **846 milhões** | ≈ **100 milhões** |
| Talismãs gastos | — | ≈ 13 (um por tentativa) |

(Conta: a perda de cada cadeia segue a soma esperada dos custos até a falha, multiplicada pelas ≈ 96 cadeias; com proteção, cada degrau custa `k ÷ chance`. Feita para este exemplo; refazer se a regra mudar.)

**Classificação:**
- Nível base **4** (mitigação de risco). É o mesmo tipo de item que o MU global vendeu em 2009 (R04 [43]).
- Agravante "trocável": entregue como `Item`, passa por troca e loja pessoal → 5.
- Agravante "efeito em PvP": muda quem chega ao +15 e com quanto custo; +6 níveis = +12 de dano na arma e +18 de defesa por peça → no **teto (5)**.

**Economia:** a máquina do Caos é o principal destruidor de itens e de joias do projeto (sumidouro de itens, R04 §1 item 3). O talismã cortaria o consumo de joias por +15 em cerca de 8 vezes e o de itens +9 em cerca de 96 vezes, para quem paga. O preço das joias e dos itens +9 cairia para todos, e o +15 deixaria de ser raro. Os números do efeito no mercado são de `mmorpg-economy`.
**PvP:** a distância entre quem paga e quem não paga fica exatamente no equipamento que decide o confronto; a conversão em TTK é de `pvp-balancing`.
**Legal:** a oferta envolve chance (a proteção só age na falha sorteada). Se ela cabe em "vantagens aleatórias" da Lei 15.211, art. 20, é pergunta para advogado (R04 §7 item 16). Variante "+10% de chance" (como o talismã de R04 [44] (trecho)) seria compra de probabilidade: mesmo encaminhamento.
**Resultado:** 5. É o antipadrão "vender proteção ou chance de aprimoramento em jogo de equipamento valioso" (R04 §5).

## O que vai para a ficha de cada um

| Item | Nível final | Toca | Perguntas ao Diretor |
|---|---|---|---|
| A — visual de asas | 0-2 | Legibilidade em PvP; câmbio se trocável | Visual preso à conta? Pode esconder o tipo e o nível da asa? |
| B — baú ampliado | 2 | Espaço de comércio, sumidouro pequeno | Espaço de comércio pago é aceitável? |
| C — talismã de proteção | 5 | Principal sumidouro de itens; poder em PvP; ponto legal | Proteção ou chance paga de aprimoramento é aceitável num jogo cujo fim é o PvP? |

Nenhum dos três está aprovado nem recomendado. Todos herdariam P-02 (compra sem transação) e P-01 (sessão dupla).
