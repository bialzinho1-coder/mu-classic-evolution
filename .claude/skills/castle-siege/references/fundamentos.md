# Castle Siege — fundamentos

Leia ao montar uma análise do cerco ou ao avaliar uma proposta. Tudo o que é "do projeto" aqui foi conferido no código em 2026-12-09 (arquivo:linha no `SKILL.md`). Tudo o que é de outro jogo vem da pesquisa 01, com o número da bibliografia; o que não tem fonte está marcado como **Hipótese**.

## 1. Conceitos com definição operacional

| Conceito | Definição operacional | Como medir no projeto |
|---|---|---|
| Ciclo | Do domingo 0h ao sábado 23h, hora local do servidor (`CastleSiegeRules.CycleStart`, `PhaseAt`) | Chave `SiegeRegistration.CycleStart` (gravada em UTC) |
| Funil de seleção | Quantas guildas podem atacar por ciclo: 3 por `RankScore`, mais as alianças delas | Inscritas × selecionadas × que de fato bateram em estrutura |
| Pontos de seleção | `marcas×5 + membros + nível do mestre/4` | Recalculado na hora do anúncio e do início; não fica gravado |
| Vantagem da defesa | Probabilidade de o dono no início continuar dono no fim | Vitórias de defesa ÷ cercos com pelo menos um atacante presente |
| Custo mínimo do ataque | Trabalho necessário antes do primeiro selo possível: 1 portão (500 mil) + 4 estátuas (400 mil cada), só por atacantes, mais 3 jogadores vivos nos pontos certos por 30 s | Tempo até cair o 1º portão, até cair o escudo, tentativas de selo |
| Duração da posse | Semanas seguidas com o mesmo `Castle.OwnerAllianceId` (guarda a guilda) | Série semanal; olhar a distribuição |
| Participação | Pessoas e guildas que agem no cerco | Jogadores por lado por minuto; guildas distintas no top 3 por mês |
| Conluio nas vagas | Uso das vagas de atacante por guildas que não querem tomar o castelo | Selecionadas com zero dano em estrutura; troca de aliança entre anúncio e batalha |
| Benefício realimentado | Ganho do dono que vira poder de combate no cerco seguinte | Lord Mix feitos × joias usadas em aprimoramento; saques do cofre |
| Imposto | 0–3% sobre preço de loja e de máquina do Caos, para o cofre | Arrecadação por dia; é **transferência** para o dono, não sumidouro (pesquisa 04, tabela de conceitos, aplicação de [1], Hipótese para o castelo) |
| Neutro | Jogador no Vale de Loren sem lado (`SiegeSide.None`) | Conta no mapa; luta pelas regras de PK do mundo aberto |
| Estado volátil | O que o cerco guarda só em memória: quem segura o selo, atacantes, quem está no mapa | `CastleSiegeService.cs:28-37`; o dono só vai ao banco no fim |

## 2. Anatomia do cerco real (para o diagrama de estados)

1. **Inscrição (dom–seg)**: mestre nível 200, guilda com 20 membros, perto do Guarda; a aliança dona não se inscreve.
2. **Marcas (ter)**: qualquer membro entrega as marcas da própria mochila; somam na inscrição.
3. **Contagem (qua–qui 12h)** e **anúncio (qui 12h)**: as 3 com mais pontos são anunciadas.
4. **Preparação (qui 12h–sáb 21h)**: alianças podem mudar (só a batalha bloqueia).
5. **Batalha (sáb 21h–23h)**: no início, recalcula o ranking, pega as 3 primeiras e tira as que são da aliança dona; acorda portões e estátuas; põe cada lado no seu canto. A cada segundo refaz quem está no mapa e de que aliança.
6. **Selo**: atacante mestre, estátuas no chão, no pedestal, 2 aliados nos interruptores; 30 s sem queda, sem sair, sem soltar. Sucesso: a aliança que selou vira defensora e o defensor antigo vira atacante.
7. **Fim (23h)**: grava a guilda que segurava o selo; tira quem não é defensor de dentro da muralha.
8. **Descanso (sáb 23h–dom 0h)** e o dono passa a cobrar taxa (zero durante a batalha).

## 3. Referências de mercado

> Legenda: `(trecho)` = fonte lida só pelo trecho da busca no relatório de pesquisa; não sustenta sozinha uma recomendação. `(C)` = relato ou fórum.

| Jogo | Época | O que fez | O que deu errado | Reação | Fonte |
|---|---|---|---|---|---|
| MU Online (Webzen) | Guia oficial atual | Ciclo semanal, 3 guildas por ranking, selo de 30 s, imposto e saque de 50 milhões | Defensores inscreveram guildas aliadas como atacantes para ocupar as vagas (2015) | Moderação com GMs e ameaça de dar a recompensa aos invasores; sem mudança de regra | 01, [1][2] |
| New World | Moderno (2021–2022) | Guerra 50v50 por território | Defensor vencia ~80%; territórios entregues em acordo | Reduziu para 40v40, mirando ~60%; tirou renascimento nos pontos de captura | 01, [46][47] |
| Black Desert | Moderno (KR 2018) | Cerco e nós por tier | Defender era muito mais fácil; menos batalhas | Tiers, quem perde não perde o nó inferior, União de 100 | 01, [30] |
| Lineage II | Clássico (C1, 2004) | 5 castelos; Aden recebia impostos dos outros | Alianças dominando servidores (relato de 2008) | Territory War com mercenários e badges (2009) | 01, [6][7][8] |
| Lineage Classic | Moderno (2026) | Portões extras "para dividir a defesa" | Monopólio de 3 castelos pelas facções grandes | Sem resposta oficial noticiada | 01, [9] |
| Throne and Liberty | Moderno (2024–2025) | Cerco quinzenal; quem estiver coroado no fim vence | Não publicado | Alianças cortadas de 4 para 2 guildas, motivo não dado | 01, [43][45] |
| WoW Wintergrasp | Clássico (2008–2010) | Batalha de mundo aberto periódica | Quedas de servidor; desequilíbrio de facção | Fila e 120 por facção; timer que sobrevive a queda (3.1); paridade 1:1 | 01, [38][39] |
| EVE Online | Moderno (2011–2015) | Janela de 4 h escolhida pelo defensor; TiDi | Lutas ilimitadas não resolvidas pelo TiDi | Timers de reforço não desaceleram | 01, [19][21] |
| Warhammer Online | Clássico (2009) | Capturas com janela aberta | Travamentos entre 2h e 6h | — | 01, [35] |

## 4. Padrões e antipadrões que mais tocam o projeto

Use os códigos da pesquisa 01, seção 4.
- **P1 janela fixa**: o projeto já usa (sábado 21h). Pergunta aberta: que fração dos ativos está online nessa hora (pesquisa 01, pergunta 9)?
- **P2 posse com prazo**: o projeto já redisputa toda semana.
- **P5 objetivos secundários**: não existem. Proposta nesse sentido é de `guild-territorial-warfare` e é não aprovada.
- **P7 recompensa por participação**: não existe para quem perde. Ver `ranking-matchmaking` e `mmorpg-economy` antes de propor.
- **P8 paridade ou teto por lado**: não existe. Custa a sensação de massa (01, [34]).
- **A1 vantagem da defesa sem medição**: hoje não há medição (só `ILogger`).
- **A3 vagas sem regra contra conluio**: a seleção atual é exatamente um funil de vagas (ver o exemplo).
- **A4 benefício que se soma ao poder**: Lord Mix diário de joias de aprimoramento.
- **A5 mudança "neutra" que favorece o maior**: teste mental obrigatório em toda proposta.

## 5. O que conferir no código e nos testes antes de mexer

- Regras puras em `CastleSiegeRules` têm teste (`CastleSiegeTests`, 8 métodos). O serviço não tem: seleção com banco, início, selo, fim, reinício, taxa cobrada de verdade (P-09).
- Estado em memória: qualquer regra nova que dependa de "o que aconteceu antes na batalha" precisa dizer o que acontece num reinício (`event-scheduling`, `database-persistence`).
- `RefreshAsync` roda a cada segundo e consulta o banco: regra que aumente essa consulta pesa no pico (`multiplayer-netcode-performance`).
- Movimento sem parede no servidor (H-12): regra que dependa de "passar pelo portão" não é garantida (`server-authority-anticheat`).
- Mensagens: opcodes 1188/1189 e `CastleSiegeView`; mudar campos mexe em arquivo disputado (`LoginMessages.cs`, um dono só).

## 6. Fontes

Relatórios: pesquisa 01 (cercos), pesquisa 04 (economia, só imposto e Gini [79]). Não houve fonte nova nesta skill.
