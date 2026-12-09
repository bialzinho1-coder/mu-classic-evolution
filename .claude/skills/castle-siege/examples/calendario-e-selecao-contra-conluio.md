# Exemplo trabalhado — o calendário e a seleção reais contra o risco de conluio

> Análise feita com esta skill sobre o sistema que existe (#103). **Não é regra aprovada nem proposta de regra.** Termina em perguntas e medidas para o Diretor. Os números vêm do código conferido em 2026-12-09; o que o código não tem aparece como símbolo.

## 1. O sistema, como o código faz

- Inscrição domingo e segunda; marcas na terça; anúncio quinta 12h; batalha sábado 21h–23h, hora local (`CastleSiegeRules.cs:70-91`).
- Requisitos: mestre nível 200 e 20 membros (`CastleSiegeRules.cs:59-60`; `CastleSiegeService.cs:426-430`). A aliança dona não se inscreve (`:432-434`).
- Pontos: `marcas×5 + membros + nível do mestre/4` (`CastleSiegeRules.cs:65`). "Membros" é a contagem de todos os personagens da guilda, conectados ou não (`CastleSiegeService.cs:182-184`). Empate: ordem alfabética do nome (`:186`).
- Teto prático dos termos sem marcas: membros até 80 (`DarkLordRules.cs:160`, #82) e mestre até 400 → 400/4 = 100. Logo, sem marcas, uma guilda soma no máximo 180 pontos, o equivalente a 36 marcas.
- A marca cai de qualquer monstro a 0,2% (`CastleSiegeRules.cs:41`): em média 1 marca a cada 500 monstros. 36 marcas ≈ 18.000 monstros em média, somando os membros. Qualquer membro entrega (`CastleSiegeService.cs:442-456`), e não encontrei no código restrição de troca de item (busca por "tradable/notrade" sem resultado).
- Seleção no início da batalha: `RankingAsync(...).Take(3)` e **só depois** tira quem é da aliança dona (`CastleSiegeService.cs:203-209`). Mudar de aliança só é bloqueado durante a batalha (`GuildWorldService.cs:58,168,201`).

## 2. Leitura pela skill

**Quem decide as vagas.** Passadas ~36 marcas, os pontos são quase só marcas. A vaga vai para quem farma (ou compra) mais marcas na semana, não para quem é mais forte no PvP. Isso é coerente com o original [01, 1], mas o efeito no projeto depende de quantos monstros as guildas matam por semana — **símbolo M** (não medido).

**Três caminhos de conluio** (padrão A3 da pesquisa 01; caso MU 2015 [01, 2]):
1. *Ocupar as vagas com amigos*: duas ou três guildas amigas do dono, fora da aliança dele, juntam marcas, ficam no top 3 e no sábado não atacam. O dono vence sem lutar. Nada no código impede: não há exigência de dano mínimo nem penalidade.
2. *Vaga que some*: uma selecionada entra na aliança dona entre quinta 12h e sábado 21h. No início ela é retirada dos atacantes, mas a 4ª colocada **não** sobe, porque o corte de 3 vem antes do filtro (`:203-209`). Leitura do código, não testado ao vivo.
3. *Marcas transferidas*: o dono não pode se inscrever, mas pode farmar marcas e entregá-las por troca ou loja pessoal a uma guilda amiga. Hipótese, apoiada na ausência de restrição de troca.

**Incentivos.** Dono: ganha a taxa e o Lord Mix da semana sem risco se as vagas forem amigas. 4ª colocada honesta: fica fora mesmo quando uma vaga se perde. Guilda pequena (menos de 20 membros): não entra no cerco. Neutro: entra no mapa, mas luta pelas regras de PK.

**O que o calendário acrescenta.** A janela entre o anúncio (quinta 12h) e a batalha dá 57 horas para reorganizar alianças depois de ver as escolhidas. O horário único (sábado 21h local) deixa de fora quem joga em outro fuso (P1, ressalva de [01, 25]); o efeito depende de **símbolo O** (fração dos ativos online às 21h de sábado, não medido).

**O que não dá para concluir sem dado.** Se o conluio acontece, com que frequência e se derruba os inscritos. Nenhum registro existe hoje (só `ILogger`).

## 3. Filtro rápido (detalhe em `mmorpg-game-design`)

A seleção atual: incentiva interação (sim, farm de guilda); gera competição significativa (depende de M e do conluio); evita concentração de poder (em risco, por A3 e A4); é sustentável tecnicamente (sim, ranking simples); respeita a identidade do original (sim, é o guia oficial).

## 4. Perguntas para o Diretor

1. Uma selecionada que não ataca é aceitável como estratégia ou é abuso a moderar, como a Webzen tratou em 2015 [01, 2]?
2. A vaga perdida por troca de aliança depois do anúncio deve continuar perdida? (Hoje é efeito colateral do código, não decisão.)
3. A marca do Lorde deve poder mudar de dono por troca? (Hoje pode, por ausência de regra.)
4. Vale registrar desde já os dados abaixo, antes de pensar em mudar qualquer regra?

## 5. Medidas propostas (observação, não regra)

| Medida | Para responder |
|---|---|
| Inscritas, pontos e marcas por guilda por ciclo | M e quem decide as vagas |
| Mudanças de aliança entre quinta 12h e sábado 21h, com as guildas envolvidas | Caminho 2 |
| Dano em estrutura e abates por guilda selecionada | Caminho 1 |
| Trocas e vendas de Marca do Lorde entre guildas diferentes | Caminho 3 |
| Donos por semana e vitórias de defesa | Monopólio (A1) |
| Jogadores online às 21h de sábado ÷ ativos da semana | O |

Encaminhamentos: registro → `telemetry-analytics`; teste do caminho 2 → `testes-automatizados` e `qa-security-engineer`; qualquer mudança de regra → `decisao-estrategica` (categoria A).
