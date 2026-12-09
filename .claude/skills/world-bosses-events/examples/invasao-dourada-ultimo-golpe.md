# Exemplo trabalhado — a invasão dourada pelo lado de quem leva o loot

> Análise feita com esta skill sobre o que existe (#115). **Não é regra nem proposta.** Termina em perguntas e medidas para o Diretor. Números do código conferido em 2026-12-09; o que falta vira símbolo.

## 1. O que o código faz

- Começa às 00:30 e a cada 4 h (00:30, 04:30, 08:30, 12:30, 16:30, 20:30), hora local; dura 30 min (`InvasionRules.cs:18-34`; `InvasionService.cs:20`).
- Acorda 20 Golden Budge Dragons em Lorencia, 20 Golden Goblins em Noria, 20 Golden Soldiers e 10 Golden Titans em Devias e 10 Golden Dragons num dos três mapas, sorteado e anunciado (`InvasionRules.cs:40-47`; `InvasionService.cs:62-68`). Não renascem (`:52`).
- Anuncia só quando começa e quando acaba (`InvasionService.cs:66-68,80`).
- Drops: Budge → Rena + Caixa da Sorte; Goblin → Rena + Kundun +1; Titan → Rena + Kundun +2; Golden Dragon → Rena + Kundun +3 (`InvasionRules.cs:82-96`). A Caixa de Kundun +N dá um Excelente até o nível 40 + 30×N e Zen (`:112-126`). 10 Renas = 1 prêmio do Golden Archer (`:101-105`).
- O drop vai para quem dá o golpe que mata, reservado por 15 s; depois fica livre até sumir em 2 min (`CombatService.cs:237`; `GroundItemRegistry.cs:22-23,207-222`). Desde a #191, monstro de invasão (que sempre deixa item) não deixa Zen (`ZenDropRules.cs:33`).
- Os mapas 1–3 têm PvP fora da cidade com PK (`WorldPvpService.cs:33-48`; `PkRules.cs:34-41`).

## 2. Leitura pela skill

**Tipo**: misto. É PvE, mas acontece onde o PvP é aberto.

**O prêmio que importa**: os 10 Golden Dragons, com Kundun +3 (Excelente até nível 130). **Símbolo V** = valor de mercado de uma Kundun +3 (não medido).

**Acesso**: horário fixo e anunciado a cada 4 h (padrão 12, [02, 54]) — bom para planejar. O mapa dos Golden Dragons só é conhecido no anúncio, e a viagem tem custo (teleporte pago, que o PK não usa, `WorldService.cs:97`). Quem já está online e perto chega primeiro.

**Regra de loot**: último golpe (antipadrão 9, [02, 26]). Uma party que derruba 90% do HP pode perder a caixa para quem bate por último. A reserva de 15 s protege só o dono do último golpe. Isso empurra a disputa para o PvP: matar quem está batendo no dragão. Quem mata vira PK (salvo legítima defesa ou hostilidade/guerra), e o PK perde 6% a 10% e pode deixar cair equipamento (`PkRules.cs:74-85`). **Símbolo K** = mortes PvP nos mapas 1–3 durante a invasão (não medido).

**Monopólio**: uma guilda grande que se espalha pelos três mapas pode pegar a maioria dos Golden Dragons. Com 10 dragões por invasão e 6 invasões por dia, até 60 Kundun +3 por dia entram no jogo (máximo, se todos morrerem). Quem leva é a pergunta. **Símbolo C** = fração dessas caixas no top 1 guilda (não medido).

**Quem não é da guilda dominante**: ganha nos Goblins, Budges e Titans (40 a 70 por mapa), que são menos disputados. Hipótese: a invasão já tem "objetivos secundários" naturais, desde que os dragões não absorvam toda a atenção.

**Economia**: Excelentes e joias sem custo de entrada. Volume e efeito são de `mmorpg-economy` e `itemization-design`.

## 3. Comparação com o mercado

- L2 Queen Ant: último atacante + área PvP + janela → vigia em turnos [02, 26][27] (C, trecho). O projeto tem horário fixo, então a vigia não é necessária; a disputa fica no momento do golpe.
- RO MVP e TL: contribuição, com perda por morte [02, 64][62]. Seria outra regra: decisão A.
- GW2: todos que participam ganham [02, 54]. Seria outra economia: decisão A.

## 4. Perguntas para o Diretor

1. O último golpe é a regra que o projeto quer para o loot de invasão (é a regra geral de drop hoje), ou a invasão deveria ser tratada à parte?
2. A disputa pelo dragão deve custar PK a quem mata para tomar o loot, como hoje?
3. Avisar alguns minutos antes da invasão é desejável (mais gente chega) ou indesejável (mais disputa)? Hoje não há aviso.
4. Vale medir os itens abaixo antes de qualquer mudança?

## 5. Medidas (observação, não regra)

| Medida | Para responder |
|---|---|
| Por Golden Dragon: quem deu o último golpe, guilda, dano dele ÷ HP | Roubo do fim, C |
| Personagens e guildas distintos com Kundun +3 por semana | Monopólio |
| Mortes PvP e PK novos nos mapas 1–3 durante a invasão × fora dela | K |
| Jogadores nos mapas 1–3 no começo × no fim da invasão | Quem chega |
| Caixas abertas e itens criados por dia | Torneira (`mmorpg-economy`) |

Encaminhamentos: registro → `telemetry-analytics`; regra de loot → `decisao-estrategica` (A); agenda e aviso → `event-scheduling`.
