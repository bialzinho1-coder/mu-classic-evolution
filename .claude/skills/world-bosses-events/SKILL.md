---
name: world-bosses-events
description: Analisar bosses disputados, invasões e os eventos Chaos Castle, Blood Castle e Devil Square do MU Classic Evolution como conteúdo competitivo ou de preparação (respawn fixo × janela, regra de loot, monopólio, anúncio, participação de quem não é da guilda dominante, recompensa × inflação) e avaliar propostas sobre eles. Use ao mexer num evento ou invasão, ou ao receber uma ideia de boss de mundo.
user-invocable: false
---

# Bosses de mundo, invasões e eventos competitivos

## Identificação

| Campo | Valor |
|---|---|
| Nome | `world-bosses-events` |
| O que é | Como ler os eventos e invasões que existem pelo lado competitivo e como avaliar uma proposta de boss disputado, sem decidir pelo Diretor |
| Agentes responsáveis | `mu-game-designer` (regra e original), `backend-multiplayer-engineer` (código), `qa-security-engineer` (abuso de loot) |
| Última revisão | 2026-12-09 |
| Versão | 1.3 |

## Finalidade

"Disputas por bosses" está na diretriz do Diretor de 2026-12-09 (oficialização pendente). O projeto não tem boss de mapa no mundo aberto; tem invasões a cada 4 h e três eventos por faixa de nível, dois sem PvP. A pergunta competitiva é quem consegue a recompensa, quem fica de fora e o que isso faz com a economia. A skill ensina a medir isso no que existe e a avaliar uma proposta de boss disputado sem fixar regra.

## Use quando / Não use quando

Use quando:
- for mexer em invasão, Chaos Castle, Blood Castle ou Devil Square pelo lado de quem ganha, quem perde e quem fica de fora;
- chegar uma ideia de boss de mundo, de chefe de mapa ou de evento disputado;
- for preciso decidir o que medir num evento.

Não use quando (vá para):
- horário, fuso, relógio, reinício, configuração dos eventos → `event-scheduling`;
- valor de Zen, joia ou caixa como torneira, inflação → `mmorpg-economy`;
- drop e raridade do item em si → `itemization-design`;
- placar persistente, campeão, temporada → `ranking-matchmaking`;
- equilíbrio de dano dentro do Chaos Castle → `pvp-balancing`;
- PK e spots fora de evento → `competitive-pvp`; castelo → `castle-siege`;
- "como era no original" → skill `pesquisar-mecanica-mu`; filtro e ficha → `mmorpg-game-design`.

## Estado no projeto

Aprovado: **#100** (Blood Castle), **#101** (Devil Square), **#102** (Chaos Castle), **#111** (eventos como arena por faixa, compartilhada, sem instância por grupo), **#115** (invasões, caixas, Golden Archer). Boss de mundo: nenhuma decisão.

Implementado (conferido em 2026-12-09; `Persistence/` = `Server/src/MuClassicEvolution.Server.Persistence/`, `Host/` = `Server/src/MuClassicEvolution.Server.Host/`):

| Peça | Onde |
|---|---|
| Invasão dourada 00:30 e a cada 4 h; Dragão Vermelho 01:30 e a cada 4 h; 30 min; mapas 1–3; um mapa sorteado; hora local | `Persistence/InvasionRules.cs:18-34`; `Host/InvasionService.cs:20,60-70` |
| Monstros de invasão não renascem e somem no fim | `InvasionRules.cs:37-54`; `InvasionService.cs:72-81` |
| Anúncio só no começo e no fim, sem aviso prévio | `InvasionService.cs:66-68,80` |
| Drop de invasão: caixas, Renas, joias (Dragão Vermelho) | `InvasionRules.cs:82-96`; caixas `:112-126`; Golden Archer a cada 10 Renas `:100-105` |
| **Loot**: vai para quem dá o último golpe, reservado 15 s; item no chão some em 2 min. Desde a #191 (aplicada, aguardando o Diretor ver no jogo), Zen ou item, nunca os dois: monstro de invasão sempre deixa item e por isso não deixa Zen; nada de Zen dos monstros da Devil Square; a Arma do Arcanjo e a joia do Chaos Castle saem pela regra do evento, fora do sorteio | `Host/CombatService.cs:228,237`; `Host/GroundItemRegistry.cs:22-23,207-222`; `Persistence/ZenDropRules.cs:27-35` |
| PvP nos mapas das invasões fora da cidade (regras de PK) | `Host/WorldPvpService.cs:33-48` |
| Blood Castle: 7 faixas, 10 jogadores, 20 min, horas pares; sem PvP | `Persistence/BloodCastleRules.cs:20-30,39,103-108`; `WorldPvpService.cs:44` |
| Devil Square: 6 faixas, 10 jogadores, 20 min, horas ímpares; prêmio por faixa do ranking; sem PvP | `Persistence/DevilSquareRules.cs:16-42,65-71,111`; `WorldPvpService.cs:44` |
| Chaos Castle: 6 faixas, 70 jogadores, 10 min, pares e meia; taxa de entrada + Armadura do Guardião; vencedor leva XP, 2× a taxa e 90% de chance de joia; sem PK e sem penalidade | `Persistence/ChaosCastleRules.cs:16-41,94-98`; `Host/ChaosCastleService.cs:302-327`; `WorldPvpService.cs:150-153` |
| Chefe do Diabo só dentro do Devil Square | `DevilSquareRules.cs:96-97` |
| Testes: `InvasionTests115` (4), `BloodCastleTests` (5), `DevilSquareTests` (4), `ChaosCastleTests` (4) | `Server/tests/MuClassicEvolution.Server.Gameplay.Tests/` |

Divergência conhecida: **H-5** — `RESET_AND_EVENTS.md:10-16` traz Blood Castle de 10 min sob demanda e Chaos Castle a cada 3 h; vale o código (#100–#102).

Lido e não encontrado no servidor (pergunta, não defeito afirmado): na entrada do Chaos Castle (`ChaosCastleService.cs:302-327`) não há checagem de PK nem redução de dano entre jogadores; o guia oficial descreve assassinos barrados e dano a 50% (pesquisa 02, [31]). O disfarce de guarda pode estar no cliente (não conferido).

Não existe: boss de mundo ou de mapa (`WORLD_CONTENT.md:51`), regra de loot por contribuição, aviso antes da invasão, recompensa de evento para guilda, instância por grupo, registro de participação.

Espera decisão do Diretor: qualquer boss de mundo, mudança de regra de loot ou de recompensa é **categoria A**.

## Fundamentos

- **Respawn fixo × janela**: horário fixo dá acesso amplo; janela aleatória premia quem pode vigiar (pesquisa 02, padrão 12, [54][27] (C: [27]; trecho: [27]); o favorecimento é Hipótese).
- **Regra de loot define a briga**: último golpe premia quem rouba o fim (antipadrão 9); contribuição premia quem fica (padrão 10). O projeto usa último golpe com reserva de 15 s.
- **Unicidade**: um boss por mundo é disputável; um por canal/camada vira farm (antipadrão 13).
- **Evento nivelado**: faixa de nível e campo igual atraem quem não é da guilda dominante (padrão 17, [31]).
- **Recompensa é torneira**: toda joia, caixa e Zen de evento entra na economia (`mmorpg-economy`).
- Definições com medida e mercado: `references/fundamentos.md`.

## Procedimento

1. **Ler o estado real** (tabela acima e decisões). Produzir: o que a tarefa toca, com arquivo:linha.
2. **Classificar o conteúdo**: competitivo (PvP decide), de preparação (PvE que alimenta o PvP), ou misto (invasão em mapa com PvP). Produzir: classificação com motivo.
3. **Mapear o acesso**: quem pode estar presente (horário, faixa, item de entrada, vagas) e quem fica de fora.
4. **Mapear a regra de loot**: quem leva, quando, o que acontece se morrer, quanto tempo fica reservado.
5. **Medir ou estimar** com `templates/ficha-evento-disputado.md`: participação, concentração do loot, mortes PvP durante o evento, recompensa por hora.
6. **Comparar com o mercado** (pesquisa 02, tabela 2(c) e padrões 9–13, 17) com o número da bibliografia.
7. **Filtro das dez perguntas** (`mmorpg-game-design`); recompensa → `mmorpg-economy`; agenda → `event-scheduling`.
8. **Fechar com perguntas e medidas** para o Diretor.

## Como analisar

- **Monopólio do loot**: em N invasões, quantos personagens e guildas distintos levaram caixa de Kundun ou joia? Uma guilda grande que cerca o Golden Dragon e dá o último golpe leva tudo; o resto ganha só o que matou antes.
- **Roubo do fim**: quem dá o último golpe não precisa ter dado o resto do dano. Medir: dano de quem levou ÷ HP do monstro.
- **Participação de fora da guilda dominante**: nos eventos com faixa e vaga (10 por arena no BC e no DS, 70 no CC), quantos participantes são de guildas que não estão no top? Vagas por ordem de chegada podem ser ocupadas por um grupo.
- **Anúncio**: invasão anunciada só no começo favorece quem já está online no mapa; o horário fixo (a cada 4 h) permite planejar.
- **Recompensa × inflação**: Chaos Castle tira as taxas de todos e devolve 2× a taxa ao vencedor (sumidouro líquido); invasões e Lord Mix criam joias. O saldo é de `mmorpg-economy`.
- **Proposta de boss**: horário, unicidade, regra de loot, PvP na área, morte na luta, anúncio, quem pode participar.

## Boas práticas e erros comuns

| Erro | Por que acontece | O que fazer |
|---|---|---|
| Dizer que há chefes de mapa | O MU original tem Kundun etc. | `WORLD_CONTENT.md:51`: nenhum definido |
| Usar os horários do `RESET_AND_EVENTS.md` | Documento antigo | H-5: vale `BloodCastleRules`, `DevilSquareRules`, `ChaosCastleRules` |
| Tratar o loot de invasão como "da party" | Party divide XP | O drop é do último golpe, reservado 15 s |
| Propor loot por contribuição como solução pronta | TL e RO usam | É mudança de regra (A); medir o problema antes |
| Esquecer que a área da invasão tem PvP | Evento parece PvE | É misto: mortes PvP com PK |
| Dar valor novo de recompensa | Parece ajuste pequeno | Valor é do Diretor depois de medida e de `mmorpg-economy` |

## Riscos

| Risco | Sinal que antecipa |
|---|---|
| Uma guilda leva quase todo loot de invasão | Poucos nomes nas caixas de Kundun por semana |
| Roubo do fim gera brigas e PK | Mortes PvP concentradas nos minutos de invasão |
| Vagas de evento ocupadas pelo mesmo grupo | Mesmos 10 nomes no mesmo Blood Castle várias vezes |
| Joia barata demais por evento | Preço de joia caindo na loja pessoal |
| Evento como obrigação repetitiva (contra a diretriz) | Participação alta e queda de sessão depois do evento (`player-retention`) |
| Comercial: o casual não vê chance e sai | Participantes por faixa caindo nas faixas baixas |

## Qualidade, aceitação e métricas

Pronta quando: classifica o conteúdo; descreve acesso e loot com arquivo:linha; mede ou deixa símbolo; aponta torneiras para `mmorpg-economy`; termina em perguntas. Métricas (pesquisa 02, seção 5): por invasão, personagens e guildas distintos que levaram loot; dano do dono do loot ÷ HP; mortes PvP durante a invasão; por evento, participantes por faixa e por guilda, vagas cheias, vencedores distintos por semana, fração de participantes que nunca fez PvP fora do evento; Zen e joias criados por evento.

## Arquivos de apoio

- `references/fundamentos.md` — leia ao analisar: conceitos com medida, mercado de bosses e eventos, padrões.
- `examples/invasao-dourada-ultimo-golpe.md` — leia antes da primeira análise: a invasão real pelo lado do loot.
- `templates/ficha-evento-disputado.md` — use para avaliar evento existente ou proposta de boss.
- `checklists/validacao.md` — confira antes de entregar.

## Fontes

- `Documentation/Research/Competitivo/02_pvp_aberto_pk_spots_bosses.md` (seções 1, 2(c), 3.1, 3.2, 3.10–3.13, 4, 5; bibliografia [26][27][31][32][33][51][52][53][54][55][57][58][62][63][64] (C: [27][33][52][58]; trecho: [26][27][32][33][53][55][58][63])).
- `Documentation/Research/Competitivo/04_economia_monetizacao_retencao_operacao.md` (torneiras e sumidouros, [1]).
- `Documentation/Reports/2026-12-09_biblioteca_skills/AUDITORIA_SISTEMAS_COMPETITIVOS.md` (B, C, H-5).
- `DECISIONS.md` #100, #101, #102, #111, #115; `Documentation/WORLD_CONTENT.md`.

## Histórico

| Data | Mudança | Motivo |
|---|---|---|
| 2026-12-09 | Versão 1.0 | Biblioteca de skills competitivas (missão do Diretor de 2026-12-09) |
| 2026-12-09 | Versão 1.1: (trecho)/(C) nas citações de pesquisa e legenda em `references/fundamentos.md`; ficha como anexo | Revisão do `project-critic` de 2026-12-09 (`Documentation/Reports/2026-12-09_biblioteca_skills/CRITICA_BIBLIOTECA.md`) |
| 2026-12-09 | Versão 1.2: loot das invasões e dos eventos com "Zen ou item" (#191); citações `arquivo:linha` deslocadas pelo código das #189 a #191 (sem commit) corrigidas pela comparação linha a linha com o último commit; nenhum texto mudou | Decisão #191 (aplicada, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
| 2026-12-09 | Versão 1.3: Citações `arquivo:linha` recalculadas a partir do último commit, cobrindo o código das #193 a #196 sem commit (duas armas, habilidades no clique, lojas); as que caíram em linha mudada foram conferidas à mão; nenhum texto mudou | Decisões #193 a #197 (aplicadas, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
