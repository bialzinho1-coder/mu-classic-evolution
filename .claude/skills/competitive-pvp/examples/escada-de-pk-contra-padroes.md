# Exemplo trabalhado — a escada de PK real contra os padrões da pesquisa

> Análise feita com esta skill sobre o que existe (#94, #108). **Não é regra nem proposta de regra.** Termina em medidas, métricas e perguntas para o Diretor. Números do código conferido em 2026-12-09; o que falta vira símbolo.

## 1. Quem paga o quê, hoje

| Ator | Paga | Arquivo:linha |
|---|---|---|
| Vítima comum (nível ≥ 10) | 2% da XP do nível e 2% do Zen (o Zen some) | `PkRules.cs:74-82`; `WorldPvpService.cs:174-184` |
| Vítima abaixo do nível 10 | Nada (mas morre e volta à cidade) | `PkRules.cs:30` |
| Agressor, 1 abate | 3 h jogando em Aviso; nada mais se não morrer | `PkRules.cs:57-58` |
| Agressor, 2 abates | PK 1: sem loja, sem teleporte pago, caçado pelos guardas nas saídas; se morrer, 6% e 20% de largar item | `ShopService.cs:47`; `WorldService.cs:97`; #108; `PkRules.cs:74,85` |
| Agressor, 3+ abates | PK 2: o mesmo, 10% e 40%; ~3 h a mais por abate | `PkRules.cs:57-58,74,85` |
| Quem mata um PK 1/PK 2 | Nada; pode pegar o item que ele largar (qualquer um pode) | `PkRules.cs:54`; `WorldPvpService.cs:191` |

Leitura: o primeiro abate custa ao agressor só tempo de jogo; a vítima paga sempre, igual a morrer para monstro (`MonsterService.cs:134`). O custo real do agressor aparece no 2º abate (lojas, teleporte, guardas) e se ele morrer.

## 2. Contra os padrões da pesquisa 02

| Padrão | No projeto | Leitura |
|---|---|---|
| 1 — sem custo e sem lugar seguro afasta novatos [1][4] | Cidade segura; fora dela tudo aberto; iniciante só não perde nada abaixo de 10 | Há lugar seguro, mas não há lugar seguro **para progredir**: os spots ficam fora da cidade. Risco depende de **símbolo R** (retenção de novatos mortos cedo, não medida) |
| 3 — gradiente por lugar [34][10] (C: [34]) | Dois degraus: cidade e resto. Eventos à parte | Não há área "um pouco perigosa" nem recurso valioso concentrado num lugar perigoso |
| 4 — escalada por reincidência [18][29][24] | Sim, por degraus; janela medida em **horas jogando**, não em dias de relógio | Quem joga pouco carrega o PK por mais dias de calendário; quem desloga congela o PK (Hipótese de efeito) |
| 6 — criminoso visível e caçável [24][9][18] | Cor no nome e degrau; guardas atacam PK nas saídas; sem título de herói (#108) | Caçar PK não dá nada além de não custar nada (e do item que talvez caia) |
| 7 — recompensa vira autocobrança [5][13] | Não existe recompensa | Nada a avaliar até haver proposta |
| 14 — spot sem arbitragem vira regra fora do jogo [22] (C, trecho) | Último golpe com 15 s de reserva; monstro renasce em 10 s; sem canal | A disputa se resolve pela força, com custo de PK para quem começa |
| 19 — tolerar o gank legal e ajustar o custo [16][11] | Guerra, hostilidade e cerco são "gank legal" sem PK | O PvP sem custo existe por acordo entre guildas, não por lugar |

## 3. Abusos a verificar (leitura do código, não reproduzidos)

1. **Legítima defesa provocada**: a legítima defesa é dada a quem recebe qualquer golpe, mesmo esquivado (`WorldPvpService.cs:89`, antes do sorteio de esquiva em `:97`). Se a vítima revida uma vez, o agressor também passa a ter legítima defesa contra ela por 60 s, e o abate não conta PK (`:160`). Precisa de: teste de serviço (`testes-automatizados`), conferência do original (`pesquisar-mecanica-mu`), decisão se for diferente.
2. **PK que espera deslogado**: o relógio só anda online. Não é abuso de tempo (o PK não some), mas permite manter um personagem PK parado e usar outro.
3. **Item do PK para o amigo**: o item cai livre; um amigo do PK que esteja perto pode pegá-lo antes do assassino.
4. **Aviso não é "matável de graça"**: matar quem está em Aviso pune (`PkRules.cs:43,54`). Pode surpreender quem caça "PK laranja".

## 4. Medidas e métricas propostas (observação, não regra)

| Métrica | Pergunta que responde |
|---|---|
| Retenção 1/7/30 dias: morto por jogador nas primeiras N horas × não morto | R; padrão 1 |
| Mortes PvP por dia, justificadas × injustificadas, por diferença de nível | Griefing |
| Mesmo par assassino-vítima em 24 h | Griefing repetido |
| Mortes sem PK em que a vítima bateu primeiro | Abuso 1 |
| Horas de calendário e horas online até limpar o PK | Padrão 4 |
| Quem pegou o item largado por PK (assassino, amigo do PK, terceiro) | Abuso 3 |
| Mortes PvP por mapa e por spot; ocupação de spots por hora | Padrão 14 |
| PKs mortos por guardas × por jogadores | Padrão 6 |

## 5. Perguntas para o Diretor

1. O primeiro abate injustificado deve continuar custando ao agressor só tempo de jogo?
2. A vítima deve pagar a mesma perda morrendo para jogador e para monstro?
3. O iniciante deve ter algo além da perda zero abaixo do nível 10? Se sim, por nível, por lugar ou por tempo (pesquisa 02, tabela 2(b))?
4. A legítima defesa deve valer para o agressor depois que a vítima revida (abuso 1)?
5. Caçar PK deve render algo? Se sim, como evitar a autocobrança (antipadrão 7)?

Encaminhamentos: métricas → `telemetry-analytics`; teste do serviço → `testes-automatizados`; regra nova → `decisao-estrategica` (A).
