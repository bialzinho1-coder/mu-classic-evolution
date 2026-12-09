# Exemplo trabalhado — a primeira hora de um personagem novo, com o jogo de hoje

> **Análise de método, não proposta.** Percorre o que o código faz hoje com um jogador que nunca jogou, marca onde ele pode sair e diz o que precisaria ser medido. Nenhum número de retenção existe no projeto: o que é tempo aparece como símbolo. Tudo o que é do código tem arquivo:linha conferido em 2026-12-09.
>
> `P/` = `Server/src/MuClassicEvolution.Server.Persistence/`; `H/` = `Server/src/MuClassicEvolution.Server.Host/`.

## 1. O percurso

| Minuto (símbolo) | O que acontece | Onde | Ponto de saída possível |
|---|---|---|---|
| t0 | Cria a conta na própria tela de entrada (#134) | `H/LoginService.cs:45-64` | Atrito baixo; nenhum |
| t0 | Escolhe a classe; MG pede nível 220 e DL 250 em outro personagem da conta; até 5 personagens | `P/ClassUnlockRules.cs:11-14`; `H/CharacterService.cs:17,70-81` | Quem veio "pelo Dark Lord" descobre que não pode começar com ele |
| t0 | Nasce no ponto de renascer de Lorencia (a Elfa em Noria), dentro da cidade, com a arma e o set inicial equipados e **0 Zen** | `H/CharacterService.cs:33-48,89-126`; `P/Character.cs:71` | Sem Zen, não compra poção antes da primeira caça |
| t0 → t1 | Não há tutorial nem missão de começo; a primeira missão é no nível 150 | `P/QuestRules.cs:31-34` | **Não saber o que fazer** |
| t1 | Sai da cidade. A área segura de Lorencia é o interior da muralha mais as quatro pontes (#189, que revê a #118 neste ponto); fora dela, PvP em qualquer nível | `P/MapCatalog.cs:102-116`; `P/PkRules.cs:34-41`; `H/WorldPvpService.cs:39` | — |
| t1 → t2 | Caça Spider (2), Budge Dragon (4), Bull Fighter (6)… até Skeleton Warrior (19) | `P/MonsterStats.cs:42-50` | Ritmo de nível (medir; curva em `classic-progression`) |
| t1 → t2 | Cada monstro deixa `nível × 50 ± 20%` Zen (Spider ≈ 100); as poções mais baratas custam de 10 a 150 Zen | `P/CombatFormulas.cs:72-78`; `P/ShopCatalog.cs:204-207` | — |
| qualquer t | **Morre para monstro**: abaixo do nível 10 não perde XP nem Zen | `P/PkRules.cs:29-30,78-82` | Baixo |
| qualquer t | **Morre para outro jogador**: a vítima abaixo do 10 não perde nada; quem matou vira Aviso de PK (3 h jogando), salvo legítima defesa | `P/PkRules.cs:18,54-58`; `H/WorldPvpService.cs:153-165` | **Evento-gatilho**: frustração, sobretudo se o agressor é muito mais forte e volta a matar |
| depois da morte | Renasce na cidade com SD cheio; para voltar à caça precisa sair de novo pela mesma área | `H/WorldPvpService.cs:142-148` | Se o agressor espera na saída, repete; os guardas só atacam quem já é PK 1/PK 2 | 
| perto da saída | Os cinco guardas de Lorencia ficam nas entradas e atacam só PK 1/PK 2 | `P/MonsterCatalog.cs:78-82` | Na **primeira** morte, o agressor ainda é Aviso: os guardas não o atacam |
| nível 10 | Acaba a única proteção: morrer passa a custar 2% da XP do nível e 2% do Zen | `P/PkRules.cs:30,74,78-82` | Medo de sair da cidade |
| nível 10+ | Devias abre (#77) | `Documentation/WORLD_CONTENT.md:11` | — |
| nível 15 | Eventos abrem (MG e DL antes), cada um com item ou taxa de entrada | `P/BloodCastleRules.cs:37-40`; `P/ChaosCastleRules.cs:28-31`; `P/DevilSquareRules.cs:27-30` | Primeira competição em campo nivelado (Chaos Castle) |
| qualquer t | Party de até 5, com bônus de XP por membro e por classes diferentes | `H/PartyRegistry.cs:10-14,127-130` | Sozinho, sem ninguém por perto: depende da população |
| qualquer t | Pode entrar numa guilda se convidado (o mestre precisa ser nível 100 para criá-la) | `H/GuildService.cs:15-16,95-128` | Ninguém convida |

## 2. Os pontos de saída, em ordem de risco (hipótese para o teste)

1. **Primeira morte para jogador sem chance de reagir.** A regra protege o bolso, não o tempo: o novato não perde nada, mas perde a caça. O agressor paga com o Aviso de PK; os guardas não o atacam enquanto ele for só Aviso. Se ele mata de novo, vira PK 1 e os guardas passam a atacá-lo nas entradas.
2. **Não saber o que fazer.** Sem missão nem orientação até o 150, o objetivo dos primeiros níveis é implícito (como no original — e isso é decisão aprovada, não defeito).
3. **Sozinho.** A party e a guilda dependem de outros jogadores no mesmo mapa e na mesma faixa. Com população pequena, o novato não encontra ninguém.
4. **O nível 10.** A proteção acaba sem aviso explícito no código que vimos (conferir no cliente; não verificado).

## 3. O que é aprovado e o que não existe

- Aprovado: PvP aberto e penalidade "como no original" (#94), cidade e guardas (#108, #118), sem missão de começo além das do original (#87).
- Não existe: imunidade de iniciante contra ataque, regra por diferença de nível, aviso de fim de proteção, tutorial. **Qualquer mudança é categoria A** e começa em `competitive-pvp` (regra) e `mmorpg-game-design` (filtro).

## 4. O que precisaria ser medido (plano para `telemetry-analytics`)

| Métrica | Evento a registrar | Por quê |
|---|---|---|
| Tempo até os níveis 10 e 15 | Subida de nível com hora | Saber quanto dura a proteção e quando o evento abre |
| Mortes por jogador antes do nível 10 e entre 10 e 15 | Morte PvP com nível dos dois lados, mapa, posição | Medir matança de iniciante e diferença de nível |
| Mortes repetidas do mesmo par em N minutos | Par matador-vítima com hora | Distinguir encontro de perseguição |
| Retenção D1/D7 de quem morreu para jogador antes do 15 × quem não morreu | Sessão (entrada e saída) por conta | Evento-gatilho (R04 §3c; R02 §5) |
| Primeira party, primeira guilda, primeiro evento | Entrada em party, guilda, evento | Passagem do funil |
| Última ação antes de não voltar | Sessão + última ação | Ponto de saída real |

Sem essas medidas, nenhuma mudança na primeira hora pode ser avaliada depois de feita. Hoje o banco só guarda o **último** login (`P/Account.cs:17`; `H/LoginService.cs:28`), o que impede calcular D1/D7 de trás para frente.

## 5. O que levar ao Diretor (se houver proposta)

- Quanto da retenção de novatos o projeto aceita perder para o PvP aberto, e com que medida (R04 §6 pergunta 17).
- O fim da proteção no nível 10 deve ser avisado ao jogador? (informação, não regra nova — mesmo assim, mudança de interface)
- Antes de abrir para jogadores reais, que eventos registrar (pré-condição de qualquer análise de retenção).
