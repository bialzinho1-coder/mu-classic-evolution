# pvp-balancing — fundamentos

> Conhecimento extenso da skill. Ancorado no código de 2026-12-09 (`P/` = `Server/src/MuClassicEvolution.Server.Persistence/`, `H/` = `Server/src/MuClassicEvolution.Server.Host/`) e no relatório `Documentation/Research/Competitivo/03_arenas_rankings_temporadas_balanceamento.md` (citado como **R03 [n]**, n = bibliografia §8) e no `02_pvp_aberto_pk_spots_bosses.md` (**R02 [n]**). Nada aqui é valor aprovado.

## 1. Dimensões: definição operacional, como medir, onde está no projeto

| Dimensão | Definição operacional | Como medir (teórico) | Como medir (playtest/telemetria) | Onde mora no código |
|---|---|---|---|---|
| **TTK** | Tempo do primeiro dano à morte, com o alvo parado ou em situação padrão declarada | Duas fases (SD, depois HP com teto) — ver o exemplo; resultado por par e por faixa de equipamento | Mediana e percentis 10/90 por par; fração de mortes em menos de N s | Pipeline inteiro de `H/WorldPvpService.cs:81-172` |
| **Burst (explosivo)** | Dano concentrado numa janela curta, com recargas somadas | Maior dano esperado em 3 s e em 6 s ÷ (SD + HP) do alvo, somando ataque normal e cada habilidade (recargas independentes, `H/SkillCooldownRegistry.cs:15-26`) limitado por MP e AG | Maior dano em janela deslizante; % de abates dentro de uma janela de 6 s | `P/CombatFormulas.cs:180-181,212-213`; `P/SkillCatalog.cs` |
| **Sustentado** | Dano por segundo que se mantém por minutos | Dano esperado por segundo com o ciclo de habilidades que MP (2%/s, `P/CombatFormulas.cs:240`) e AG (`P/VitalsRules.cs:52-56`) sustentam | DPS médio em lutas de mais de 20 s | Idem + `H/SkillService.cs:144-193` (custos) |
| **Sustain (sobrevivência)** | Capacidade de continuar lutando: cura, regeneração, poção, SD | Cura por minuto ÷ dano recebido por minuto; HP volta 1%/s só após 5 s sem dano (`P/CombatFormulas.cs:236-237`); SD não volta fora da cidade (#105) | Cura efetiva (sem excesso) por minuto; duração das lutas | Cura da elfa `5 + Energia/5` (`P/ClassicSkills.cs:141`); curas % (`P/BuffEffectCatalog.cs:34,78`); Escudo Rúnico +50% SD (`:25`) |
| **Mobilidade** | Capacidade de escolher a distância: velocidade, teleporte, aproximação | Tempo para cobrir o alcance do oponente | Distância percorrida por minuto de luta; % de lutas iniciadas ou evitadas | Teleporte do mago (`P/SkillCatalog.cs:150`); deslocamento das habilidades de Mobilidade modernas **não implementado** (#48). Movimento só validado por distância (P-11, `H/WorldService.cs:15,71`) |
| **Alcance** | Distância de ataque eficaz | Alcances: corpo a corpo 35, habilidade 70, área 60, arco 70 (`H/MonsterWorld.cs:9-11`; `P/ArcheryRules.cs:19`); aliado 70 (`P/ClassicSkills.cs:72`) | Dano causado de longe ÷ dano total; vitória de corpo a corpo × distância | Checagem em `H/WorldPvpService.cs:46` |
| **Controle (CC)** | Efeito que tira a ação ou o ritmo do alvo | Segundos de controle por minuto possíveis com as recargas; atordoamento máximo 1,5 s e nova aplicação do mesmo tipo recusada até 4,5 s após a anterior (`H/ActiveControlRegistry.cs:16-17,28-45`) | % do tempo sob controle; abates com alvo controlado | No PvP hoje: Gelo (lento 50%) e Flecha de Gelo (congela) (`H/SkillService.cs:512-520`); o catálogo dos modernos (`P/ControlEffectCatalog.cs`) não é lido |
| **Resistência a controle** | O que limita o encadeamento | Maior cadeia possível: tipos diferentes (atordoar + lento) podem se somar, o mesmo tipo não | Maior tempo contínuo sob algum controle | Imunidade por tipo (`H/ActiveControlRegistry.cs:22,31-34`); Antídoto tira gelo (`:51-57`); anel de gelo (`H/SkillService.cs:516`) |
| **Cura** | Vida devolvida a si ou a outro | HP curado por uso × usos por minuto (recarga) | Cura efetiva por minuto; % das lutas decididas pela morte de quem cura | Ver Sustain |
| **Mitigação/defesa** | Redução do dano recebido | Defesa subtraída (`P/CombatFormulas.cs:163`), taxa de defesa (acerto), bloqueio, asas, cavalo, −4%, Defesa 50% por 4 s, Barreira de Alma até 90% (`P/ClassicSkills.cs:155`), SD 90%, teto 40% | Dano bruto ÷ dano sofrido; variação do TTK por faixa de equipamento | `H/WorldPvpService.cs:86-125` |
| **Counterplay** | Existência de resposta ao que o oponente faz | Para cada ação forte, listar a resposta e o custo dela (ver `combat-design`) | % de usos respondidos (esquivados, curados, fugidos); vitória de quem tinha resposta | — |
| **Contra-ataque** | A resposta **ofensiva** que o defensor encaixa depois de um golpe do oponente (diferente de counterplay, que é qualquer resposta, inclusive fugir ou esquivar): janela de punição, dano devolvido e direito de revidar | Janela de punição = recarga do atacante (ataque normal `AttackCooldownMs`, piso 300 ms, `P/CombatFormulas.cs:180-181`; habilidade com piso de 50%, `:212-213`) menos reação e latência do defensor; dano que o defensor cabe nessa janela ÷ dano do golpe sofrido. Reflexo: 5% por opção Excelente (soma, `P/ItemOptions.cs:189`), calculado sobre o dano já mitigado, antes do SD (`H/WorldPvpService.cs:119`), devolvido ao agressor sem matá-lo (fica com 1 HP, `:132-137`) | Fração de golpes seguidos de resposta do defensor em até N s; dano refletido por luta; vitória de quem revidou primeiro × de quem abriu a luta | Reflexo (#91, #106) em `H/WorldPvpService.cs:119,132-137`; legítima defesa de 60 s para revidar sem virar PK (#94, `H/WorldPvpService.cs:15`, `:91`; `P/PkRules.cs:24`). Não existe habilidade de aparar ou de revide no catálogo |
| **Sinergia** | Ganho de duas classes juntas acima da soma | TTK do par com buffs de grupo (dano +15/20%, `P/BuffEffectCatalog.cs:40,43,70`; Fortaleza, `:47`) contra sem | Vitória de duplas/trios × média individual; frequência de composições | Buffs de grupo valem para a party por perto (`H/SkillService.cs:597-602`) |
| **Diferença de poder por equipamento** | Quanto o item muda o resultado | Recalcular o TTK trocando só o equipamento de um lado (+0 → +15, Excelente, asas) | Vitória por diferença de poder entre os lados | Ataque e defesa dos itens; opções em `P/ItemOptions.cs:247-272` (dono do assunto: `itemization-design`) |
| **Vantagem numérica** | Efeito de ter mais jogadores | Com N atacantes, as recargas somam e o teto de 40% vale **por golpe**, não por segundo: TTK cai quase em 1/N | Vitória por diferença de número; abates por jogador a mais | Não há limite de alvos simultâneos no PvP |
| **Latência** | Atraso entre ação e resposta | Comparar o TTK com os intervalos de rede: consulta de monstros/jogadores a cada 0,2 s, posição a cada 0,25 s, ficha a cada 2 s (`Client/Scripts/Game.cs:54,61,99`) | ms por jogador × vitória; golpes recusados por alcance ou recarga | Modelo pedido-e-resposta (auditoria F); dono: `multiplayer-netcode-performance` |

## 2. 1x1, grupo e massa

- **1x1:** pede o maior balanceamento; a Blizzard não fez arena na Season of Discovery por falta de "nível de balanceamento" e disse que o PvP em grupo grande "funciona" (R03 [19]).
- **Grupo (party de até 5):** entram sinergia e buffs de grupo; o +10% de XP por classes diferentes é PvE (`PartyRegistry`), não PvP.
- **Massa (guerra, cerco, Chaos Castle até 70):** áreas acertam vários (`H/SkillService.cs:523-546`), número domina; o tamanho do maior grupo é um dos maiores preditores de resultado no GW2 (R03 [23]). Interesse e carga: `multiplayer-netcode-performance` e `castle-siege`.
- Regra: uma análise declara o formato; dado de um formato não serve para outro.

## 3. Matriz de confrontos das 16 classes

1. **Células:** 16 × 15 / 2 = 120 pares + 16 espelhos (o espelho dá 50% por definição) (R03 §4.1).
2. **Primeiro o teórico:** preencher cada célula com o TTK teórico de A em B e de B em A (fichas típicas declaradas por faixa). A razão entre os dois é a primeira pista de desequilíbrio. Lembrar que 11 classes usam o perfil `Default` (`P/ClassFormulas.cs:55-60,105-113`): a diferença entre elas vem só de habilidades e buffs.
3. **Depois o medido:** vitórias, derrotas, duração, n de partidas e n de jogadores distintos por célula, num formato só.
4. **Estratificar** por faixa de nível e de diferença de equipamento (R03 §4.1 itens 3-4; a Riot separa quatro públicos, R03 [64]).
5. **Ler:** linha com muitas células fortes = dominante; coluna fraca = sem resposta; ciclos são esperados num desenho com contra-jogo (R03 [71] (trecho)).

## 4. Taxa de vitória, escolha e amostra

- Margem de 95% perto de 50%: ±1,96 × √(0,25/n): 100 → ±9,8 pontos; 400 → ±4,9; 1.000 → ±3,1; 2.500 → ±2,0 (R03 §4.3, Cálculo).
- ±3 pontos nas 120 células de 1x1 pediriam ~120 mil partidas por formato e faixa (R03 §4.3). Com população pequena, isso não fecha: o teórico e a simulação pesam mais.
- Testando 120 células a 5%, ~6 dão "diferença" por acaso.
- Ler vitória junto com escolha (Supercell, R03 [69]); classe nova parece fraca no início (Yasuo 36% → 50% após ~35 partidas, R03 [66] (trecho)); especialista distorce (R03 [65][74] (trecho)); topo tem pouca amostra (Riot ampliou "elite" de 0,1% para 0,5%, R03 [64]).
- Regra de decisão usada no mercado: mexer quando jogo, opinião e dado concordam (HotS, R03 [68]); nerf a quem passa do limite em qualquer público, bônus só a quem vai mal em todos (Riot, R03 [64]).

### Armadilhas (R03 §4.4)

Viés de seleção; paradoxo de Simpson (média esconde força num público); curva de aprendizagem; confusão com equipamento; pré-formado contra solo; amostra pequena no topo; barulho do fórum ("se os jogadores não acham que está balanceado, não importa" — Pardo, R03 [70] — percepção é sinal, não prova).

## 5. Simulação

O TTK do exemplo é o valor esperado. A distribuição sai por Monte Carlo: sortear, golpe a golpe, acerto (`1 − def/atq`), bloqueio, crítico, Excelente, sorteio do dano da arma, e aplicar SD e teto na ordem do servidor. Como fazer, sem duplicar a regra do servidor: skill `pvp-playtesting`.

## 6. Referências de mercado

> Legenda: `(trecho)` = fonte lida só pelo trecho da busca no relatório de pesquisa; não sustenta sozinha uma recomendação. `(C)` = relato ou fórum.

| Jogo | Época | O que fez | O que deu errado | Reação | Fonte |
|---|---|---|---|---|---|
| World of Warcraft | Moderno (MoP, 2012–2014) | Resiliência base dada a todos: 65% → 72% → 77% | Atributo só de PvP escalou junto com o problema | Zerada no 6.0.2 (out/2014), removida dos itens no 8.3.0 (2020) | R03 [5] |
| World of Warcraft | Moderno (MoP) | Battle Fatigue (redução de cura em PvP) de 15% a 60% em 15 meses | Mesma escalada | Removida no 6.0.2 | R03 [6] |
| World of Warcraft | Moderno (2013–2020) | Dampening: cura cai 1% a cada 10 s | Lutas que não acabavam; depois o PvP "ficou mais rápido" | Início antecipado de 10 para 5 min; no 2v2, imediato (dez/2020) | R03 [4] |
| World of Warcraft | Moderno (2015–2026) | Controle com retorno decrescente 100/50/25/imune, janela 18 s, teto 6 s | Ajuste contínuo | Midnight: 100/50/imune, janela 16 s e depois 20 s em 8 meses | R03 [3][14] (trecho: [14]) |
| World of Warcraft | Moderno (Legion → BfA → Dragonflight) | Modelos de atributo fixos no PvP; depois volta do equipamento; depois nível de item próprio de PvP | Oscilação sobre quanto o equipamento deve contar | Cada expansão mudou o método | R03 [7][8] (trecho) |
| Guild Wars 2 | Moderno (2012–) | sPvP normaliza tudo (amuletos) | Amuleto Celestial forte demais | Tirado da lista (dez/2020): o amuleto virou alavanca | R03 [30] (trecho) |
| Black Desert | Moderno (2022–) | Arena of Solare com equipamento igual, HP extra, sem poção | — | Proíbe repetir classe na equipe | R03 [48] |
| Albion Online | Moderno | Teto ou redução de poder de item acima de um limiar por modo | — | Equipamento importa até o limiar | R03 [44][46] (trecho) (C/B, números de fã) |
| MU Online | Moderno | Chaos Castle: todos disfarçados, dano entre jogadores −50% | — | — | R03 [37]; R02 [31] |
| League of Legends | Moderno (2020–2021) | Quatro públicos e regra de nerf/bônus; mobilidade nova "sempre um pouco mais forte" | "Creep" de mobilidade | Passe de redução de mobilidade anunciado | R03 [64][67] |
| Heroes of the Storm | Moderno | Mudar só quando jogo, opinião e dado concordam; habilidade binária reescrita | Efeito sem número a ajustar | Reescrita do "Cast Aside" | R03 [68] |
| WoW Classic | Clássico (regra de 2005, servidor 2021) | Janela de "spell batching" de 400 ms trocada por 10 ms no teste | Jogadores disseram que a janela antiga "igualava" a latência | — | R03 [21] (trecho) |

## 7. Padrões e antipadrões (do R03 §5, aplicados aqui)

- **Padrão:** decidir com dado estratificado + jogo + opinião (R03 §5 #17).
- **Padrão:** normalizar equipamento só no modo ranqueado e manter o equipamento no mundo e na massa (#1). Aqui não há modo ranqueado (ver `ranking-matchmaking`).
- **Padrão:** controle com teto, imunidade e revisão periódica dos números (#4, #5). O projeto tem teto 1,5 s e imunidade por tipo.
- **Antipadrão:** atributo de PvP que sobe a cada patch (#2). O teto de 40% e o SD de 90% são, hoje, as alavancas de mitigação de PvP do projeto; mexer nelas pede medida antes.
- **Antipadrão:** "creep" — cada habilidade nova um pouco mais forte (#18).
- **Padrão:** formato pequeno só onde o balanceamento aguenta (#19).

## 8. Fontes

- R03: §1 (resumo), §2(c)-(d), §3 (glossário), §4 (métodos), §5 (padrões), §6 (perguntas), §8 (bibliografia [3][4][5][6][7][8][14][19][21][23][30][37][44][46][48][64][65][66][67][68][69][70][71][74] (C: [44]; trecho: [7][8][14][21][30][44][46][65][66][71][74])).
- R02: §1 item 12, §3.1 (Chaos Castle) e bibliografia [31].
- `Documentation/Reports/2026-12-09_biblioteca_skills/AUDITORIA_SISTEMAS_COMPETITIVOS.md`.
- Nenhuma fonte externa nova foi acrescentada nesta versão.
