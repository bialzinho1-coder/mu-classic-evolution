# Bosses de mundo, invasões e eventos — fundamentos

Leia ao analisar um evento ou uma proposta de boss. O que é do projeto foi conferido em 2026-12-09 (arquivo:linha no `SKILL.md`); o que é de outro jogo vem da pesquisa 02 com o número da bibliografia; o resto é **Hipótese**.

## 1. Conceitos com definição operacional

| Conceito | Definição operacional | Como medir |
|---|---|---|
| Horário fixo | O conteúdo aparece num horário conhecido | Invasões e eventos do projeto (relógio local) |
| Janela | Aparece num intervalo, hora exata incerta | Não existe no projeto |
| Temporizador por morte | Renasce N minutos depois de morto | Monstro comum (10 s por padrão, `MonsterStats.cs:22`) |
| Unicidade | Quantas cópias do mesmo boss existem ao mesmo tempo | Projeto: um mundo só, sem canal; arenas de evento compartilhadas por faixa (#111) |
| Regra de loot | Quem tem direito ao drop | Projeto: último golpe, reservado 15 s |
| Concentração do loot | Fração do loot nas mãos dos K personagens/guildas que mais levaram | Top 1 e top 5 por semana; guildas distintas |
| Roubo do fim | Levar o loot com pouca contribuição de dano | Dano do dono do loot ÷ HP do monstro |
| Participação | Quem esteve presente e agiu | Personagens que deram dano ao monstro do evento; por faixa e por guilda |
| Evento competitivo | O resultado depende de vencer jogadores | Chaos Castle (PvP de todos contra todos) |
| Evento de preparação | PvE que alimenta o poder para o PvP | Blood Castle, Devil Square |
| Evento misto | PvE num lugar com PvP aberto | Invasões nos mapas 1–3 |
| Torneira de evento | Zen ou item criado pelo evento | Zen, joias, caixas, XP por evento |

## 2. Os eventos do projeto pelo lado competitivo

| Evento | Acesso | Vagas | PvP | Recompensa | Tipo |
|---|---|---|---|---|---|
| Invasão dourada / Dragão Vermelho | Qualquer um nos mapas 1–3, a cada 4 h, 30 min | Sem limite | Sim, com PK | Caixas, Renas, joias, para o último golpe | Misto |
| Blood Castle | Capa do nível, faixa de nível, horas pares | 10 por castelo | Não | XP por portão, estátua e vitória; Zen; Joia do Caos à party vencedora (#100) | Preparação |
| Devil Square | Convite do nível, faixa, horas ímpares | 10 por praça | Não | XP e Zen por faixa do ranking; 0 ponto não leva (#101) | Preparação |
| Chaos Castle | Armadura do Guardião + taxa, faixa, pares e meia | 70 por castelo | Todos contra todos, sem PK | XP, 2× a taxa, 90% de joia ao vencedor | Competitivo |

Leitura econômica (para `mmorpg-economy` confirmar): no Chaos Castle cheio, 70 taxas entram e 2 voltam ao vencedor; é sumidouro líquido de Zen. As invasões criam joias e itens Excelentes (caixas de Kundun) sem custo de entrada.

## 3. Referências de mercado

> Legenda: `(trecho)` = fonte lida só pelo trecho da busca no relatório de pesquisa; não sustenta sozinha uma recomendação. `(C)` = relato ou fórum.

| Jogo | Época | O que fez | O que deu errado | Reação | Fonte |
|---|---|---|---|---|---|
| Lineage II — Queen Ant e épicos | Clássico/Classic | Janela fixa + cauda aleatória; loot do canal do último atacante; área de PvP | Vigia em turnos; quem chega primeiro controla | Direito de loot de 30 min para raide que começou com canal grande (Essence) | 02, [26][27] (C: [27]; trecho: [26][27]) |
| WoW Classic — Kazzak, Azuregos | Clássico relançado (2019) | Temporizador aleatório; quem marca primeiro leva | Marcação roubada; camadas permitiam várias mortes | Temporizador próprio por camada | 02, [51][52][53] (C: [52]; trecho: [53]) |
| Guild Wars 2 | Moderno (2014) | Horário fixo em todos os mapas; todo participante ganha | Temporizador por mundo imprevisível | Agenda fixa e rotação | 02, [54][55] (trecho: [55]) |
| Ragnarok Online — MVP | Clássico | Loot a quem mais contribuiu (dano causado + recebido); quem morre perde | Roubo de abate em monstro comum | Bônus de XP por atacante extra | 02, [64] |
| Throne and Liberty | Moderno (2024) | Paz: contribuição individual; Conflito: soma por guilda; morte tira 70% da contribuição | Arquiboss virou disputa de massa | Loot preso por 10 min | 02, [62][63] (trecho: [63]) |
| Warhammer Online — missões públicas | Clássico (2008) | Contribuição + rolagem aleatória | Contribuição vista como "farsa" | Rebalanceamento e correção de código | 02, [57][58] (C: [58]; trecho: [58]) |
| MU Online — invasões | 2016 (oficial) | Horários anunciados por servidor | Regra oficial de loot não encontrada | — | 02, [32] (trecho); prática de servidores privados [33] (trecho) (C) |
| MU Online — Chaos Castle | Guia oficial | Todos disfarçados, sem party, dano entre jogadores a 50%, assassinos barrados | — | Exemplo de PvP aberto a casuais | 02, [31] |

## 4. Padrões e antipadrões

Pesquisa 02, seção 4: **9** (loot do último golpe, antipadrão), **10** (loot por contribuição com perda por morte), **11** (contribuição misturada com sorteio pesado, antipadrão), **12** (horário fixo para acesso, janela para disputa), **13** (instância/camada quebra a unicidade, antipadrão), **17** (evento com campo nivelado atrai casual).

## 5. Perguntas que toda proposta de boss ou mudança de evento responde

Da pesquisa 02, seção 5, perguntas 12–14, mais as do projeto:
1. Horário fixo, janela ou temporizador por morte? Quem consegue estar presente?
2. Loot por último golpe, dano, contribuição ou grupo? A morte muda a parte de alguém?
3. Um só no mundo? O que impede a mesma guilda de pegar todos?
4. Há PvP na área? Quem mata ali vira PK?
5. Quanto Zen e item entra por semana (`mmorpg-economy`)?
6. Quem não é da guilda dominante tem chance real? Como se mede?
7. É obrigação repetitiva (contra a diretriz de evitar atividades obrigatórias)?

## 6. Fontes

Pesquisa 02 (bosses e eventos) e pesquisa 04 ([1], torneiras e sumidouros). Não houve fonte nova nesta skill.
