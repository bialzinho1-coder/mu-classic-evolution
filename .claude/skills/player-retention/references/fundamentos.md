# player-retention — fundamentos

> Conhecimento extenso da skill. Referências do relatório `Documentation/Research/Competitivo/04_economia_monetizacao_retencao_operacao.md` (**R04 [n]**) e do `02_pvp_aberto_pk_spots_bosses.md` (**R02 [n]**). Nada aqui é regra aprovada nem meta de retenção para o projeto. `P/` = `Server/src/MuClassicEvolution.Server.Persistence/`; `H/` = `Server/src/MuClassicEvolution.Server.Host/`.
>
> Legenda: `(trecho)` = fonte lida só pelo trecho da busca no relatório de pesquisa; não sustenta sozinha uma recomendação. `(C)` = relato ou fórum.

## 1. Vocabulário com definição operacional

| Termo | Definição | Como se mede |
|---|---|---|
| **Coorte** | Grupo de jogadores novos de um mesmo período (dia 0) | Data de criação da conta ou do primeiro personagem; definir qual antes |
| **Retenção D1 / D7 / D30** | % da coorte que volta a jogar no dia 1, 7 e 30 | Precisa de registro de **cada** sessão; `LastLoginAt` sozinho não serve (R04 [104] (trecho), definição B) |
| **DAU / MAU** | Usuários únicos ativos no dia / no mês; a razão é a "aderência" | Precisa definir "ativo" (logou? jogou N minutos?) (R04 §6 pergunta 16) |
| **Churn (evasão)** | Perdidos no período ÷ jogadores no início do período | Definir "perdido" (N dias sem logar) |
| **Pico de simultâneos (PCU/CCU)** | Máximo conectado ao mesmo tempo | Amostra periódica de sessões abertas |
| **Retenção por evento-gatilho** | Retenção de quem passou por um evento comparada à de quem não passou | Primeira morte para jogador, entrada em guilda, primeiro evento (R04 §3c; uso da CCP, R04 [18] (trecho)) |
| **Funil** | Sequência de passos com taxa de passagem | Fração da coorte que chega a cada passo |
| **Ponto de saída** | Passo onde a passagem cai | Última ação antes de um jogador não voltar |
| **Catch-up** | Mecanismo que encurta a distância do atrasado sem ultrapassar o adiantado | Tempo até a faixa do veterano, com e sem o mecanismo (R04 [25] (trecho)) |
| **Entrada tardia** | Chegar ao servidor quando o topo já está formado | Diferença de nível e de equipamento entre o novato do mês N e o topo |
| **Obrigação** | Atividade com horário ou janela em que faltar custa algo que não se recupera | Contar atividades com perda por ausência |
| **População mínima** | Quantos jogadores por faixa e horário um sistema precisa para funcionar | Conta de fila (`ranking-matchmaking` §4); participantes por evento |

**Métricas de mobile não são meta.** O relatório cita medianas de D1 ~22%, D7 ~4%, D30 ~0,7% em 2026, e avisa que são de mobile e não servem para MMO de PC (R04 §3c, [104] (trecho)).

## 2. O funil do iniciante num jogo de PvP aberto

| Passo | O que decide ficar ou sair | Pergunta para o projeto |
|---|---|---|
| Criar conta e personagem | Atrito da entrada; clareza da classe | Quantas contas criam personagem? Quantas classes ficam bloqueadas no começo (MG 220, DL 250)? |
| Primeiros 10 minutos | Saber o que fazer; primeira caça | Há orientação? (não há tutorial nem missão de começo) |
| Primeira hora | Ritmo de nível; primeiro item; primeira morte | Quanto tempo até o nível 10 (fim da proteção de perda)? |
| **Primeira morte para outro jogador** | Sensação de injustiça × aprendizado | Morreu dentro ou fora da proteção? Para alguém muito mais forte? Voltou? |
| Primeiro grupo | Ter com quem jogar | A party se forma naturalmente (bônus de XP)? |
| Primeira guilda | Identidade, proteção, rival | Guilda só nasce no 100: quem convida o novato? |
| Primeiro evento | Competir em campo nivelado | Chegou ao 15 e tem o item de entrada? |
| Primeiro PvP com chance | Rivalidade em vez de vitimização | Existe lugar onde o novato luta com chance (Chaos Castle)? |

**Evento-gatilho da EVE:** em 2019 a CCP passou a alertar os moderadores quando um novato perde a primeira nave, por tratar esse momento como decisivo (R04 [18], trecho). Os números de retenção de 2015 que circulam (85,5% / 13,5% / 1%) **não têm fonte primária** e a interpretação é disputada (R04 [19] (C, trecho); §7 item 6): não use como fato.

## 3. PvP sem freio e novatos (casos)

| Jogo | Época | O que fez | Efeito declarado | Fonte |
|---|---|---|---|---|
| Ultima Online | Clássico (1997–2000) | PvP sem freio fora das cidades; depois o Trammel, espelho sem PK | PvP afastava "mais de 70%" dos novatos; com o Trammel a população "mais ou menos dobrou"; só ~5% dos ex-jogadores voltaram | R02 [1][4]; R04 [83][84] (declarações de memória, sem série publicada, R04 §7 item 14) |
| New World | Moderno (2020) | Tirou o PvP aberto com saque total antes do lançamento | Nível alto matando repetidamente o baixo; o desenvolvedor disse que servidores só de PvP perdem gente | R02 [61][65] (trecho: [65]) |
| Black Desert (Coreia) | Moderno (2023) | Guerra só com declaração mútua; canal mais fácil; área de caça solitária | Novatos "andavam com medo" | R02 [45] |
| WoW (War Mode) | Moderno (2018) | PvP opcional com bônus; bônus extra para a facção minoritária | Modo desequilibrado precisou de subsídio | R02 [49][50] (trecho: [50]) |
| Tibia | Atual | Ninguém ataca abaixo do nível 8; mundos por tipo de PvP | Jogador escolhe o risco ao criar | R02 [18] |
| Albion | Atual | Zonas azul e amarela no começo | Retenção não publicada | R04 §4f (guias, C) |

**Padrão do levantamento:** proteção de iniciante quase sempre é por **nível ou por zona**, não por tempo (R02 §1 item 3). **Diferença para o projeto:** aqui a proteção é só de perda (nível 10), não de ataque (`P/PkRules.cs:29-30`). A regra é de `competitive-pvp`; esta skill mede o efeito.

**Tensão com a diretriz** (de 2026-12-09, oficialização pendente): o Diretor escreveu "O PvE é o meio. O PvP é a finalidade.", pediu "competitividade entre jogadores" e "disputas por spots e recursos", e mandou avaliar a "acessibilidade para novos jogadores". Quanto risco o novato deve correr é pergunta para ele, não leitura da equipe. O objetivo da análise não é zerar a morte do novato, e sim saber quanto ela custa em retenção (R04 §6 pergunta 17) para o Diretor decidir quanto aceita.

## 4. Rivalidade como motor (o que se sabe e o que é hipótese)

- **Confirmado nas fontes:** recompensa individual por participação mantém o perdedor jogando (badges na Territory War do L2; mercenários sem clã; equipamento alugado no WoE TE), segundo a pesquisa 01 §1 item 10 (R01 [7][42]). Objetivos secundários dão às guildas menores algo a disputar (R01 §1 item 4).
- **Hipótese (nenhuma fonte mede):** ter um rival identificado (guilda inimiga, PK conhecido) aumenta o retorno; perder sempre para o mesmo grupo diminui.
- **No projeto, o que cria rival:** guerra de guildas (#98, em memória), hostilidade entre alianças (#111, gravada), nome colorido do PK (#94), seleção do cerco (#103), placar do Chaos Castle (#102). Nada disso registra quem enfrentou quem ao longo do tempo (auditoria F).
- **Medida possível:** retenção de membros de guildas que participaram de guerra ou cerco × que não participaram; retenção de quem perdeu o cerco em 1, 2 e 4 semanas (`castle-siege`).

## 5. Obrigações e a diretriz "evitar atividades obrigatórias repetitivas"

| Atividade no projeto | Cadência | Perde algo se faltar? | Onde |
|---|---|---|---|
| Blood Castle | A cada 2 h (horas pares), 20 min | Só a oportunidade | #100; auditoria B |
| Devil Square | Horas ímpares | Só a oportunidade | #101 |
| Chaos Castle | Horas pares e meia | Só a oportunidade | #102 |
| Invasões | A cada 4 h, 30 min | Só a oportunidade | #115 |
| Castle Siege | Semanal (inscrição, marcas, batalha no sábado 21h–23h) | A guilda perde a vaga ou o castelo | #103; `P/CastleSiegeRules.cs:70-98` (auditoria) |
| Tempo de PK | 3 h **jogando** | Obriga o PK a ficar online para limpar | `P/PkRules.cs:18`; `H/WorldPvpService.cs:204-235` |

Leitura: hoje não há recompensa diária nem semanal que se perca por ausência; as janelas frequentes funcionam como oportunidade. Uma proposta que acrescente "faça X todo dia ou perca Y" cria obrigação (contrário à diretriz). O cerco é a única obrigação real, e é de guilda.

## 6. Catch-up, entrada tardia e servidor novo

| Mecanismo | Jogos | O que se sabe | Fonte |
|---|---|---|---|
| Catch-up de equipamento sem passar o principal | WoW Dragonflight (desconto de upgrade); fim do teto semanal (9.2.5) | A Blizzard diz explicitamente que o desconto não leva acima do principal | R04 [25] (trecho) A; [26] (trecho) B |
| Servidor novo ("fresh start") | WoW Classic (90 dias sem impulso nem transferência), OSRS FSW, Albion East e Europe | Economia nova; recepção dos FSW mista | R04 [27][73][35][36] (trecho) |
| Ligas e temporadas com personagem novo | PoE, OSRS Leagues | Retenção não publicada | R04 [73] (trecho) |
| Fusão de mundos vazios | Tibia (2014, 2023, 2024, 2025), WoW, New World | Casa e guilda são a parte difícil (relato C) | R04 [42] (trecho) |

- **No projeto:** sem Reset nem Master Level, o nível 400 é teto fixo (decisões fixas de `CLAUDE.md`); catch-up só pode encurtar o caminho até ele (ver `classic-progression`). Servidor novo, temporada e fusão são decisões de operação (`live-operations`) e de escopo (categoria A).
- **Entrada tardia:** a diferença que importa no PvP é de equipamento (+15, asas, Excelente), não só de nível (`itemization-design`). Catch-up de nível sem catch-up de acesso a equipamento não fecha a distância (Hipótese).
- **Conta nova também é canal de fraude** (bots, venda de moeda): bloqueios de transferência para contas novas em Tibia e WoW Classic (R04 §4f). Qualquer ajuda ao novato que dê item ou Zen pode ser explorada por conta descartável (o projeto não limita contas: `H/LoginService.cs:38-57`).

## 7. População mínima

- Cada sistema competitivo tem um número abaixo do qual deixa de funcionar: fila de arena (`ranking-matchmaking` §4), Chaos Castle (o original completava com monstros abaixo de 70, R03 §2(a)), cerco (3 guildas selecionadas, #103), guerra de guildas (duas guildas ativas no mesmo horário).
- **Sinal:** evento que abre e não enche; cerco com as mesmas guildas; madrugada sem ninguém.
- **Pergunta para o Diretor (R04 §6 pergunta 18):** há plano de servidor novo e de fusão, com que critério de população?

## 8. Economia quebrada também expulsa

Koster afirma que economia quebrada "sem dúvida" afasta jogadores, sem número (R04 [85]); o New World caiu ~57% em menos de um mês depois das duplicações de 2021, sem causa isolada (R04 [80] (trecho)). Dupe e inflação são de `mmorpg-economy` e `live-operations`; aqui entram como causa possível de churn.

## 9. Padrões e antipadrões

**Padrões:** proteção por nível ou zona (R02 §1 item 3); gradiente de risco por lugar (R02 §4 padrão 3); evento competitivo nivelado que atrai casual (Chaos Castle, R02 §4 padrão 17); catch-up que não passa o veterano (R04 §5); servidor novo com regras anti-atalho (R04 §5); medir retenção por evento-gatilho (R04 §3c).

**Antipadrões:** PvP aberto sem custo para o agressor e sem lugar seguro (R02 §4 antipadrão 1); dividir o mundo por chave liga/desliga (antipadrão 2); penalidade ajustada sem parar (antipadrão 5); diferença de poder comprada (R04 §2e, Lineage Classic e BDO).

## 10. O que a pesquisa não confirmou

Efeito do Trammel isolado do resto do UO (R04 §7 item 14); dados de retenção de novatos da EVE (item 6); receita ou população antes e depois de mudanças (item 11); efeito comportamental do aprimoramento com falha (item 15); duração das ligas do PoE (item 19). Rivalidade como fator de retenção: nenhuma fonte.

## 11. Fontes

R04 §1 itens 12-13; §2e; §3c; §4f; §5; §6 perguntas 16-18 e métricas; §7; bibliografia [18][19][25][26][27][35][36][42][73][80][83][84][85][104] (C: [19]; trecho: [18][19][25][26][27][35][36][42][73][80][104]). R02 §1 itens 1-3 e 13; §2(b); §4; §5 perguntas 7-8 e métricas; [1][4][18][45][49][50][61][65] (trecho: [50][65]). Pesquisa 01 §1 itens 4 e 10 ([7][42]); pesquisa 03 §2(a) (Chaos Castle). Nenhuma fonte externa nova foi acrescentada.
