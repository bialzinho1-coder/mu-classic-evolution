# PvP de mundo aberto — fundamentos

Leia ao analisar PK, spots ou uma proposta de risco no mundo. O que é do projeto foi conferido em 2026-12-09 (arquivo:linha no `SKILL.md`); o que é de outro jogo vem da pesquisa 02 com o número da bibliografia; o resto é **Hipótese**.

## 1. Conceitos com definição operacional

| Conceito | Definição operacional | Como medir |
|---|---|---|
| Morte justificada | Não sobe PK: vítima PK 1/PK 2, legítima defesa, guerra, hostilidade, cerco, Chaos Castle | `KillCounts` falso ou ramo `atWar`/`hostile` |
| Morte injustificada | Sobe um degrau de PK | `PkRules.AfterKill` chamado |
| Griefing | Mortes injustificadas repetidas contra quem não responde e sem ganho para o agressor | Mesmo par em 24 h; diferença de nível; vítima sem revide |
| Custo do agressor | O que o assassino perde ou deixa de fazer | Horas jogando para limpar; lojas e teleporte bloqueados; risco de perder item se morrer |
| Custo da vítima | O que quem morre perde | 2% da XP do nível e do Zen (nada abaixo de 10) |
| Tempo para limpar | Horas online até voltar a Normal | `PkSecondsLeft` + 3 h por degrau abaixo; menos 60 s por monstro |
| Gradiente de risco por lugar | O risco muda conforme a área | Hoje: cidade (zero) × resto (PK) × eventos (sem PK ou sem PvP) |
| Chave de PvP | O próprio jogador liga ou desliga ser atacável | Não existe |
| Proteção de iniciante | O que impede ou amortece o PvP contra quem começa | Hoje só a perda zero abaixo do nível 10 |
| Disputa de spot | Dois grupos querendo o mesmo ponto de monstros | Ocupação por hora; mortes PvP no spot |
| Autocobrança | Receber prêmio pela própria morte com outro personagem | Prêmio pago a conta ou IP ligado ao alvo |

## 2. A escada do projeto em números (do código)

- Um abate injustificado: Normal → Aviso com 3 h (`PkRules.cs:57-58`).
- Abates rápidos em sequência: 1 → 3 h, 2 → 6 h, 3 → 9 h; a partir do 3º, cada um soma 3 h. Em geral, cerca de 3 h de jogo por morte numa sequência rápida (`PkRules.cs:57-71`). Abates espaçados não somam nos dois primeiros degraus (o `Math.Max` reinicia em 3 h).
- O relógio só anda com o personagem conectado (`WorldPvpService.cs:215-222`); cada monstro morto tira 60 s (`PartyService.cs:106`). Em 3 h, 180 monstros zeram um degrau.
- Perda ao morrer: 2% / 3% / 6% / 10% da XP do nível e do Zen (`PkRules.cs:74`); item equipado 20% (PK 1) e 40% (PK 2), largado livre no chão (`WorldPvpService.cs:187-197`).

## 3. Referências de mercado

> Legenda: `(trecho)` = fonte lida só pelo trecho da busca no relatório de pesquisa; não sustenta sozinha uma recomendação. `(C)` = relato ou fórum.

| Jogo | Época | O que fez | O que deu errado | Reação | Fonte |
|---|---|---|---|---|---|
| Ultima Online | Clássico (1997–2000) | PvP aberto fora das cidades com guarda; reputação; recompensa local | PvP afastava "mais de 70%" dos novos; lista de procurados virou placar | Trammel sem PK (2000): população "mais ou menos dobrou" | 02, [1][4][5] |
| MU Online | Season 9 (moderno) | 3 níveis de PK por pontos; queda de item 25/50/90%; PK 3 só se redime em Vulcanus | — | Vulcanus como mapa de PvP sem custo | 02, [29] (A); [30] (C) |
| Tibia | Atual | Ninguém ataca abaixo do nível 8; caveiras por mortes injustas em 24 h / 7 d / 30 d; vermelha perde tudo | Disputa de spot resolvida fora do jogo | Tipos de mundo por PvP | 02, [18][22] (C: [22]; trecho: [22]) |
| Lineage II Classic | 2018–2020 | Roxo/vermelho; debuffs por faixa de PK; 10+ PKs visíveis no mapa | Perda de item tirada e depois anunciada de volta | Correntes de Einhasad | 02, [24][25] (trecho: [25]) |
| Black Desert | 2016–2023 | PvP a partir do 50; karma | Karma dobrado (2017) "matava o PvP aberto"; novatos com medo (KR 2023) | Guerra só por declaração mútua; troca de canal mais rápida | 02, [44][45][46] (trecho: [46]) |
| EVE Online | 2012–2020 | Recompensa paga 20% do prejuízo; direitos de morte | Antes de 2012 o alvo cobrava a própria recompensa | Desligado em 2020 por desempenho | 02, [9][13][14] |
| WoW | 2018 | War Mode opcional a partir do 20 | Desequilíbrio entre facções | Bônus para a minoria | 02, [49][50] (trecho: [50]) |
| New World | 2020 | PvP aberto com saque total | Grupos pequenos "intimidando" os outros | PvP virou opcional | 02, [61][65] (trecho: [65]) |
| Silkroad | 2005–2011 | Caravana com mercador, caçador e ladrão | 2 papéis contra 1 deixou o conflito "inativo" | Mercador apagado | 02, [40] |
| Albion Online | Atual | Zonas azul/amarela/vermelha/preta; recurso valioso no lugar perigoso | — | Modelo mantido desde 2017 (efeito: Hipótese) | 02, [34] (C); [36][39] (trecho) |

## 4. Padrões e antipadrões (pesquisa 02, seção 4)

1 (sem custo e sem lugar seguro afasta novatos), 2 (chave esvazia o lado perigoso), 3 (gradiente por lugar), 4 (escalada por reincidência), 5 (ponteiro que nunca assenta), 6 (criminoso visível e caçável), 7 (recompensa em moeda vira autocobrança), 8 (pagar só fração do prejuízo), 14 (spot sem arbitragem vira regra fora do jogo), 15 (canal como válvula), 16 (triângulo de papéis desequilibrado morre), 18 (reputação única contornada), 19 (tolerar o gank legal e ajustar o custo).

## 5. Perguntas de base (pesquisa 02, seção 5, 1–11 e 15–17)

Use como roteiro: quem paga o PK; escala por janela ou por morte; quem ajuda o marcado vira marcado; morte por monstro e por jogador custam igual (no projeto, sim); o assassino é rastreável; golpe de nível; proteção por nível, zona, servidor ou tempo; lugar de PvP sem custo; quem arbitra o spot; o custo de PK permite disputar o spot; como sair da disputa; recompensa cobrável pelo alvo; caravana compensa; recurso com prazo e manutenção.

## 6. Fontes

Pesquisa 02 (PvP aberto, PK, spots, recompensa, caravana). Não houve fonte nova nesta skill.
