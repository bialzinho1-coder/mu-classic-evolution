# Exemplo trabalhado — dois estudos curtos em que a fonte corrigiu a premissa

> **Exercício de método, não proposta.** Os dois estudos foram refeitos só com fontes que já estão na biblioteca (R04 e R02), conferidas em 2026-12-09. Nenhuma fonte nova foi buscada. As perguntas do fim são para o projeto; nenhuma é recomendação.

## Estudo 1 — A taxa de compra de ouro do Albion (2023)

**1. Pergunta.** "Uma taxa na compra da moeda premium pelo mercado do jogo reduz a venda de moeda por fora e barateia o acesso ao Premium?" Motivo no projeto: se um dia houver item pago trocável por Zen, alguém vai propor taxa para conter o mercado paralelo (`game-monetization`, não aprovado).

**2. Premissa de partida (como costuma aparecer).** "O Albion pôs 30% de taxa no ouro para combater RMT e deu certo."

**3. Onde procurar.** Índice → R04 §2a, §2d, §4a e §5 → bibliografia [30] e [31].

**4. Fontes.**

| [n] | O que é | Grau | Lida? | Época |
|---|---|---|---|---|
| R04 [30] | Post do desenvolvedor sobre o ajuste da taxa (30% → 10%), espelhado num agregador de posts | B | sim | Albion 2023 |
| R04 [31] | Post do desenvolvedor sobre a taxa zerada e o motivo, no mesmo agregador | B | sim | Albion 2023 |
| R04 [32] (C, trecho) | Estimativa de jogador do preço do Premium em prata (2021 → 2024) | C | — | 2021–2024 |

Observação de grau: o conteúdo é do estúdio, mas a cópia lida é de um agregador; o relatório o classificou B. Confirmar no fórum oficial elevaria a A.

**5. Separação.**

| Tipo | Conteúdo |
|---|---|
| Fato | Em 2023 houve taxa na compra de ouro; foi reduzida de 30% para 10% e depois para 0% no mesmo ano (R04 §1 item 9; §4a) |
| Declaração | O estúdio disse que a taxa não baixou o preço do Premium e só aumentou a margem de quem intermedeia; reduziu em passos para evitar choque no mercado (R04 [31], parafraseado) |
| Medida | Nenhuma série publicada pelo estúdio no relatório; o preço do Premium em prata (de ~115 mi para ~257 mi por ano) é estimativa de jogador, C, e não isola a taxa |
| Opinião | — |

**6. Correção da premissa.** A taxa **não deu certo** para o fim declarado; o que o caso ensina é o contrário da premissa: um sumidouro pode só alargar a margem de intermediários, e o estúdio que mediu desfez a taxa em passos. O caso aparece no relatório como antipadrão ("taxa que só alarga a margem do intermediário", R04 §5) e como padrão de **processo** ("ajustar em passos e medir antes do próximo", R04 §4a, §5).

**7. Não confirmado.** As taxas atuais do mercado do Albion (2,5% / 4% / 8%) vêm de guia C (R04 §7 item 4); não há relatório econômico periódico público do Albion (item 5).

**8. Perguntas para o projeto.**
- Antes de qualquer taxa nova sobre Zen, o projeto sabe medir quem paga e quem ganha com ela? (Hoje não há métrica de economia: `mmorpg-economy`, `telemetry-analytics`.)
- Se uma taxa for aprovada um dia, o ajuste será em passos, com medida entre eles e nota pública? (`live-operations`)
- Categoria: qualquer taxa nova é regra de economia → A.

## Estudo 2 — A recompensa por cabeça da EVE (2012–2020)

**1. Pergunta.** "Recompensa por matar um assassino cria um papel de caçador que equilibra o PK?" Motivo: "caçador de recompensa" é proposta **não aprovada** listada em `competitive-pvp`.

**2. Premissa de partida.** "A EVE tem caçadores de recompensa; é um sistema que funciona."

**3. Onde procurar.** Índice → R02 §1 item 5, §2(d), §3.5 → [9], [13], [14], [15] (C), [17] (C).

**4. Fontes.**

| [n] | O que é | Grau | Época |
|---|---|---|---|
| R02 [9] | Blog do estúdio anunciando a reforma de 2012 | A | 11/10/2012 |
| R02 [13] | Wiki mantida sobre o sistema antigo (página marcada obsoleta) | B | antes e depois de 2012 |
| R02 [14] | Aviso no fórum oficial desligando recompensas e direitos de morte | A | 13/10/2020 |
| R02 [15] (C) | Relato de jogadores de que não voltaram | C | jan/2021 |
| R02 [17] (C) | Jogador abrindo quadro de recompensas fora do jogo; crítica de autocobrança | C | 2026 |

**5. Separação.**

| Tipo | Conteúdo |
|---|---|
| Fato | Antes de 2012 o alvo podia cobrar a própria recompensa com outro personagem (B). Em dezembro de 2012 a recompensa passou a pagar só uma parte (20%) do prejuízo causado ao alvo, e foram criados direitos de morte vendáveis (A). Em 2020 o estúdio desligou os dois "temporariamente" por carga no servidor em grandes batalhas (A) |
| Declaração | O motivo do desligamento foi desempenho (A) |
| Medida | Nenhuma |
| Opinião | Recompensa como profissão nunca se firmou (relatos de 2016 a 2026, C); a crítica de autocobrança reapareceu em 2026 (C) |

**6. Correção da premissa.** A EVE **fez** o sistema e o refez para fechar a autocobrança; **não há** fonte A ou B de que ele funcionou como papel de jogo, e ele está desligado desde 2020 sem volta confirmada (R02 §6). O UO teve o mesmo problema com a lista de procurados tratada como placar (R02 [5]). O achado não é "recompensa funciona", e sim "recompensa paga em moeda tende a ser autocobrada" (R02 §1 item 5).

**7. Não confirmado.** Se as recompensas voltaram depois de 2020; números de uso em qualquer época.

**8. Perguntas para o projeto.**
- Como uma recompensa impediria que o PK a cobrasse com outra conta, se o servidor não limita contas (`H/LoginService.cs:38-57`) e uma conta tem até 5 personagens (`H/CharacterService.cs:17`)?
- A recompensa teria custo de servidor (consulta, notificação) em evento de massa?
- Categoria: sistema novo de PvP → A, via `competitive-pvp` e `mmorpg-game-design`.

## O que os dois estudos mostram

1. A premissa comum confundia **"o jogo fez"** com **"deu certo"**; nos dois casos, a nota seguinte do próprio estúdio desfez ou desligou o sistema.
2. Nenhum dos dois tem medida publicada: o que sustenta a correção é a sequência de notas (A/B), não um número.
3. A saída é pergunta para o projeto, com arquivo:linha e categoria, nunca "fazer como".
