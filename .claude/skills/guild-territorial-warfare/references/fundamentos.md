# Guildas e guerra territorial — fundamentos

Leia ao analisar guildas ou ao avaliar uma proposta de território. O que é do projeto foi conferido em 2026-12-09 (arquivo:linha no `SKILL.md`); o que é de outro jogo vem da pesquisa 01 com o número da bibliografia; o resto é **Hipótese**.

## 1. Conceitos com definição operacional

| Conceito | Definição operacional | Como medir |
|---|---|---|
| Lado | Aliança, ou a guilda quando não tem aliança (`GuildWarService.SideOf`) | Contar lados distintos com membros ativos |
| Tamanho efetivo | Membros que jogaram na semana, não o teto da fórmula | Ativos por guilda; comparar com `GuildRules.MaxMembers` |
| Bloco | Conjunto de lados que não se atacam, formal (aliança) ou informal (pacto) | Formal: `AllianceId`. Informal: pares de lados com zero mortes entre si e muitas contra terceiros (Hipótese de medida) |
| Custo do conflito | O que cada morte custa a quem morre e a quem mata | Guerra: nada. Hostilidade: penalidade de morte. Comum: PK + penalidade. Cerco: nada |
| Monopólio | Fração de um recurso disputado (castelo, território) nas mãos do mesmo bloco por N ciclos | Série por ciclo; Gini por guilda (pesquisa 04, [79]) |
| Vantagem numérica | Razão de jogadores de dois lados no mesmo conflito | Contagem por minuto na área |
| Custo de manutenção | O que o dono paga para continuar dono, que cresce com o tamanho do domínio | Não existe no projeto |
| Objetivo secundário | Algo que uma guilda pode disputar sem vencer o maior | Não existe no projeto |
| Estado persistente | Sobrevive a reinício | Hostilidade e aliança sim; guerra não |

## 2. O que existe e como os incentivos se combinam

- **Criar** custa nível 100 e 1 milhão de Zen (sumidouro). Dissolver é instantâneo (o mestre sai). Hipótese: guilda descartável para contornar a espera de 24 h da guerra é possível, porque a espera é por par de guildas (`GuildWarService.cs:114`) e uma guilda nova tem outro Id; não testado.
- **Aliança** pede aceite, mas sair não tem espera. Entre o anúncio do cerco e a batalha, pode mudar (efeito no cerco: `castle-siege`).
- **Guerra** não tem custo nem prêmio: o placar só é anunciado. Ela serve para lutar "sem consequência" por uma hora.
- **Hostilidade** é a única rivalidade persistente; mata sem PK, mas a vítima paga a penalidade.
- **Pontuação** está aprovada e desligada (H-7).

## 3. Referências de mercado

> Legenda: `(trecho)` = fonte lida só pelo trecho da busca no relatório de pesquisa; não sustenta sozinha uma recomendação. `(C)` = relato ou fórum.

| Jogo | Época | O que fez | O que deu errado | Reação | Fonte |
|---|---|---|---|---|---|
| Albion Online | Moderno (2019–2024) | Postos avançados; território no mundo aberto; debuff acima de 25 aliados; raides de energia; fortificações em 6 janelas por dia | Grandes alianças dominando o Outlands | Teto de 300 anunciado e abandonado em 6 dias; manutenção e renda menor acima de 10 territórios | 01, [10][12][13][14][16][17] |
| Lineage II | Intermediário (2008–2009) | Fortalezas para clãs de equipamento médio; Territory War com mercenários sem clã e badges a todo inscrito online | Posse de fortaleza curta demais; alianças dominando servidores | Posse ampliada de 75 h para 168 h | 01, [7][8] |
| Black Desert | Moderno | Nós por tier com teto de atributos e vagas por dia | Defesa mais fácil, menos batalhas (KR 2018) | Quem perde não perde o nó inferior; União de 100 | 01, [29][30] |
| Throne and Liberty | Moderno (2024–2025) | Pedras de saque que qualquer guilda captura | Não publicado | Alianças cortadas de 4 para 2 guildas | 01, [43][45] |
| Metin2 | Atual | Guerra por desafio em 6 modos; terreno de guilda com imposto diário | — | Terreno dissolvido após 9 dias sem pagar | 01, [49] |
| Tibia | 2009 | Guerra declarada com termos negociados, até 5 oponentes | — | — | 01, [48] (trecho) (grau C) |
| EVE Online | Moderno (2014–2024) | Multiplicador de defesa por ocupação; fadiga de salto | Fadiga punitiva demais | Fadiga aliviada em 95% (2018) | 01, [18][19][20] |
| Guild Wars 2 | Moderno (2018–2024) | Equipes refeitas por temporada a partir de guildas | Fila, perda de comunidade de servidor | Beta permanente desde 06/2024 | 01, [24][25][26] |

## 4. Padrões e antipadrões para propostas de território

Códigos da pesquisa 01, seção 4.
- **P1 janela fixa ou do defensor** contra captura de madrugada (A2).
- **P3 defesa mais fácil para quem ocupa de verdade**: também protege o grande.
- **P4 custo que cresce com o domínio**: alternativa ao teto, sem expulsar ninguém [14].
- **P5 objetivos secundários**: só funcionam se a recompensa for relevante.
- **P6 faixas por poder**: exigem faixas populadas.
- **P7 recompensa individual por participação**: risco de AFK (Hipótese).
- **P8 paridade ou teto por lado**: custa a sensação de massa [34].
- **A4 benefício que se soma ao poder**, **A6 remover o conteúdo do pequeno sem substituto**, **A7 penalidade de deslocamento forte demais**, **A8 teto rígido sem teste**.

## 5. Perguntas que toda proposta territorial precisa responder

Adaptadas da pesquisa 01, seção 5 (perguntas 1–18):
1. Quem pode atacar, em que horário, e quantos ativos estão online nesse horário?
2. O que o dono ganha e quanto disso vira poder de combate no ciclo seguinte?
3. O que a guilda que nunca vence ganha na semana?
4. Qual a razão de jogadores por lado esperada, e o servidor aguenta (`multiplayer-netcode-performance`)?
5. Quanto custa manter, e esse custo cresce com o domínio?
6. Como se detecta entrega combinada ou derrota proposital?
7. O que acontece num reinício no meio da disputa (`event-scheduling`, `database-persistence`)?
8. A regra depende de parede, portão ou área que o servidor não confere (H-11, H-12; `server-authority-anticheat`)?

## 6. Fontes

Pesquisa 01 (cercos, território, guildas) e pesquisa 04 ([79], Gini). Não houve fonte nova nesta skill.
