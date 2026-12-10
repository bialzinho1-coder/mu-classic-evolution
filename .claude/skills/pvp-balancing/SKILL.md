---
name: pvp-balancing
description: Medir e ajustar o equilíbrio do PvP do MU Classic Evolution a partir das fórmulas reais do servidor - TTK, dano explosivo e sustentado, controle, cura, mitigação, equipamento, 1x1 x grupo x massa, latência e número. Use para montar a matriz de confrontos das 16 classes, calcular TTK teórico, ler taxa de vitória e preparar opções de ajuste para o Diretor.
user-invocable: false
---

# pvp-balancing — medir e ajustar o equilíbrio do PvP

## Identificação

| Campo | Valor |
|---|---|
| Nome | `pvp-balancing` |
| O que é | Método para medir o equilíbrio do PvP com as fórmulas do servidor e apresentar opções de ajuste, sem fixar valor |
| Agentes responsáveis | `mu-game-designer` (análise e opções), `backend-multiplayer-engineer` (conferir a fórmula no código), `qa-security-engineer` (medição e simulação) |
| Última revisão | 2026-12-09 |
| Versão | 1.5 |

## Finalidade

"O PvE é o meio. O PvP é a finalidade" (diretriz do Diretor de 2026-12-09, oficialização pendente). Sem medida, toda conversa de "classe forte" vira opinião. Esta skill ensina a transformar o combate que existe no servidor em números verificáveis (TTK, dano por janela, segundos sob controle, efeito do equipamento), a ler dados de partida sem cair nas armadilhas estatísticas e a entregar ao Diretor **opções** de ajuste com impacto medido. Ela não decide valor: a regra do Diretor é "não determine valores definitivos de balanceamento sem analisar o combate existente e realizar testes".

## Use quando / Não use quando

**Use quando:** alguém disser que uma classe, habilidade ou item "está forte/fraco"; antes de mexer em qualquer número de dano, defesa, SD, teto, recarga ou controle; para montar ou atualizar a matriz de confrontos; para calcular o TTK de um par de personagens; para avaliar o efeito de um equipamento (+15, Excelente, Ancient, asas) no PvP; para ler resultado de playtest ou de telemetria.

**Não use quando:**
- for desenhar uma habilidade, classe ou regra nova (papel, custo, controle, legibilidade): `combat-design`;
- for planejar e rodar o playtest ou a simulação em si: `pvp-playtesting`;
- for definir o que registrar no servidor e como montar painel: `telemetry-analytics`;
- o assunto for o poder do item em si (aprimoramento, drop, raridade): `itemization-design`;
- for ranking, rating ou pareamento: `ranking-matchmaking`;
- for PK, bandeira, spot e proteção de iniciante: `competitive-pvp`;
- for saber como a mecânica é no original: `pesquisar-mecanica-mu`.

## Estado no projeto

Conferido no código em 2026-12-09. `P/` = `Server/src/MuClassicEvolution.Server.Persistence/`; `H/` = `Server/src/MuClassicEvolution.Server.Host/`.

**Duas armas (#194, com #196 e #197; aplicadas, aguardando o Diretor ver no jogo):** Dark Knight e Magic Gladiator levam espada, machado ou maça de uma mão nas duas mãos, sem escudo; ataque físico inteiro (atributos + média das duas armas) × 1,1, magia pela média sem bônus, dano próprio da habilidade por fora (`P/DualWieldRules.cs:131-137`); a arma quebrada não conta como segunda arma (`DualWieldRules.CountingWeapons`, #196); "Dano +2%" e velocidade Excelentes pela média, "Chance de Excelente" e "Dano + nível/20" somam (#197); desgaste sorteado entre as duas; golpe da arma de qualquer mão; a Defesa só com escudo. Números do QA (Dark Knight 380, Força 1100): 903 sozinha 2290; duas 903 inteiras 2519; 903 + Espada Curta inteira 2477 (+8,2%, como no original). Em aberto: velocidade Excelente (a referência soma); cajado do Magic Gladiator.

**Aprovado e implementado (o pipeline de um golpe em jogador, na ordem):**
1. Recusas: cidade, party, aliança de cerco, Blood Castle/Devil Square, distância (`H/WorldPvpService.cs:33-48`). Atordoado não age (`:58`).
2. Ataque: físico pela classe + arma (`P/CombatFormulas.cs:84-85`, `P/ClassFormulas.cs:128-135`), buff de dano % só no ataque normal e dano fixo nos dois (`H/WorldPvpService.cs:70-73`; `H/SkillService.cs:504,534`); habilidade: `(ataque + dano próprio × 9,6) × multiplicador` (`H/SkillService.cs:176-180`) (#84, #85).
3. Recarga: ataque normal `max(300, 1000 − AgiVelocidade × 1,5)` ms menos a velocidade do item, piso 300 (`P/CombatFormulas.cs:180-181`, `H/WorldPvpService.cs:65-67`); habilidade `base × max(0,5; 1 − Agi/100)`, uma recarga por habilidade, sem recarga global (`P/CombatFormulas.cs:212-213`, `H/SkillCooldownRegistry.cs:15-26`) (#34, #44, #66).
4. Acerto: taxa de ataque PvP `3 × nível + Agi × k` contra taxa de defesa PvP `2 × nível + Agi × k'`; acerto `1 − def/atq`, mínimo 3% (`P/ClassFormulas.cs:165-188`, `P/CombatFormulas.cs:117-123`, uso em `H/WorldPvpService.cs:95-98`) (#109). Depois, bloqueio do escudo (`:101-102`).
5. Dano: `max(1, ataque − defesa)`, crítico ×2 com chance `min(30%, Agi/500)` + Sorte, Excelente ×1,3 só pela opção da arma (`P/CombatFormulas.cs:91,160-174`) (#25, #41, #90, #91).
6. Redutores do alvo: asas, cavalo, −4%, Defesa, Barreira de Alma; reflexo de volta (`H/WorldPvpService.cs:105-117,130-135`) (#92, #106, #107).
7. SD segura 90% do golpe em **todo** PvP; o resto vai ao HP (`P/VitalsRules.cs:17,25-31`, `H/AbilityGaugeRegistry.cs:70-79`, `H/WorldPvpService.cs:121-122`); SD máximo `1,2 × (For + Agi + Vit + Ene [+ Com no DL]) + defesa + nível²/30` (`P/VitalsRules.cs:21-22`); recarrega só na cidade (#105).
8. Teto: a parte que vai ao HP é limitada a 40% do HP máximo por golpe, em todo PvP (`P/CombatFormulas.cs:202-205`, `H/WorldPvpService.cs:123`) (#37, #40).
9. HP regenera 1%/s só depois de 5 s sem apanhar (`P/CombatFormulas.cs:236-237`); MP 2%/s sempre (`:240`).
- Só as 5 classes clássicas (DK, DW, Elfa, MG, DL) têm perfil próprio; as outras 11 usam o perfil `Default` e as taxas de acerto do DK (`P/ClassFormulas.cs:55-60,105-113,149,165-179`). Entre elas, a diferença de PvP vem só das habilidades e buffs.

**Divergências conhecidas (auditoria, seção H — não corrigir aqui; a correção espera o Diretor):**
- **H-1 e H-2:** GDD e `COMBAT_AND_ITEMS.md` dizem que SD e teto só valem no Chaos Castle e no cerco; o código aplica os dois em todo PvP. Para medir, vale o código.
- **H-9:** o catálogo (#36 a #39) dá às habilidades Avançadas 40% e às de Assinatura 50% de redução de dano em PvP; o campo `PvpDamageReduction` (`P/SkillCatalog.cs:9,48,51`) **não é lido em lugar nenhum**. TTK calculado com o documento sai errado.
- **H-10:** a #106 diz "PvP com tudo o que vale contra monstro", mas no PvP faltam a redução de recarga do ataque normal (`AttackCooldownReductionPercent`: lida em `H/CombatService.cs:111-116`, ausente em `H/WorldPvpService.cs:65`), o buff de dano crítico do Dark Lord (`H/CombatService.cs:197` e `H/SkillService.cs:302`, ausente em `HitAsync`) e o buff de dano % nas habilidades contra jogador (`H/SkillService.cs:292-296` contra `:505` e `:535`).
- Observado nesta revisão, fora da seção H: `ControlEffectCatalog` (`P/ControlEffectCatalog.cs:20-28`, controles das habilidades de Mobilidade das classes modernas, #48/#50) só é lido por um teste; no PvP, controle hoje só sai do Gelo e da Flecha de Gelo (`H/SkillService.cs:511-519`). Levar ao Diretor junto com H-9/H-10.

**Não existe:** telemetria de combate (só `ILogger`, ex.: `H/WorldPvpService.cs:168`), simulador de combate, matriz de confrontos, taxa de vitória por classe, teste que chegue a `WorldPvpService`, `SkillService` ou `CombatService` (P-09). Nunca houve mais de 3 clientes juntos.

**Espera decisão do Diretor:** qualquer valor de balanceamento; se o PvP mira 1x1, grupo ou massa; normalização ou teto de equipamento em algum modo; o destino de H-9, H-10 e do `ControlEffectCatalog`.

## Fundamentos

- **TTK** é uma distribuição por par de personagens, não um número da classe. Com SD, tem duas fases: quebrar o SD (90% de cada golpe) e depois o HP, onde o teto de 40% decide quantos golpes faltam.
- **Teórico × medido:** o teórico usa as fórmulas e a recarga do servidor (o teto de ações por segundo); o medido inclui aproximação, erro, rede e o ritmo do cliente. Os dois são necessários e não se substituem.
- **Burst** = maior dano numa janela de 3 a 6 s ÷ (SD + HP) do alvo. **Sustain** = cura e regeneração ÷ dano recebido. Sem recarga global, o teto de burst é a soma das recargas independentes, limitada por MP e AG.
- **Equipamento é variável, não ruído:** no MU o item conta muito (diretriz: "equipamentos relevantes e valiosos"). Comparar classes só com equipamento parecido, ou modelar a diferença.
- **1x1, grupo e massa** são formatos diferentes; não se mistura dado entre eles.
- **Contra-ataque** ≠ counterplay: é a resposta ofensiva do defensor (janela de punição pela recarga do atacante, reflexo de 5% por opção que não mata, legítima defesa para revidar); definição e medida em `references/fundamentos.md` §1.
- Definições operacionais de todos os conceitos: `references/fundamentos.md`.

## Procedimento

1. **Enquadrar.** Escreva a pergunta (ex.: "o DK quebra o SD rápido demais contra o mago?"), o formato (1x1, grupo, massa, evento) e a faixa (nível, equipamento). Produz: o cabeçalho da ficha `templates/analise-de-confronto.md`.
2. **Reconstruir o pipeline no código.** Abra os arquivos da seção acima e confirme cada passo para os dois lados (classe, habilidade, buff). Anote divergências com documento. Produz: lista de fórmulas com arquivo:linha.
3. **Declarar as fichas.** Nível, atributos, arma (dano médio), defesa das peças, opções, buffs. Sem dado real, use ficha hipotética **declarada como hipótese**. Produz: tabela das duas fichas.
4. **Calcular o TTK teórico** passo a passo (modelo em `examples/ttk-dark-knight-contra-dark-knight.md`): taxas → acerto → dano médio com crítico → fase SD → fase HP com teto → golpes × recarga. Repita com a melhor habilidade de alvo único. Produz: TTK com e sem SD, golpes esperados, sensibilidade a ±10% de ataque e de defesa.
5. **Medir as outras dimensões** que a pergunta pede: burst, sustain, controle, mobilidade, alcance, mitigação (fórmulas em `references/fundamentos.md`). Produz: tabela de dimensões.
6. **Montar ou atualizar a matriz** de confrontos (120 pares + 16 espelhos) quando a pergunta for sobre classes; preencher primeiro com TTK teórico, depois com dado de playtest. Produz: matriz com n por célula.
7. **Ler dado medido** (playtest ou telemetria) com as armadilhas da seção "Como analisar". Produz: leitura com margem de erro.
8. **Gerar opções**, não uma resposta: para cada problema, 2 a 4 alavancas com efeito calculado no TTK e efeito colateral (PvE, economia, outras classes). Passe as opções pelo filtro de dez perguntas (`mmorpg-game-design`). Produz: tabela de opções.
9. **Encaminhar.** Mexer em número de combate é categoria A quando desvia do original ou muda regra aprovada: `decisao-estrategica`. Diga o que precisa de playtest antes (`pvp-playtesting`) e o que monitorar depois (`telemetry-analytics`).

## Como analisar

- **Perguntas:** quem ganha, em quanto tempo, com qual folga? O resultado muda com equipamento parecido? Muda em grupo? O perdedor tinha resposta (counterplay)? O número vem do código ou do documento?
- **Números a levantar:** HP, SD, defesa, taxa de ataque e de defesa PvP, chance de acerto, dano médio por golpe, recargas, MP e AG por luta, golpes para quebrar o SD, golpes no teto.
- **Matriz:** procurar linha dominante (classe vence quase tudo), coluna sem resposta, ciclos A > B > C > A (esperados). Estratificar por faixa de equipamento.
- **Taxa de vitória:** sempre com n, jogadores distintos e margem (±1,96 × √(0,25/n); 100 partidas = ±9,8 pontos). Ler junto com taxa de escolha. Desconfiar de classe nova (curva de aprendizagem), de topo com amostra pequena e de 120 células testadas ao mesmo tempo (~6 "diferenças" por acaso a 5%).
- **Comparar alternativas:** mesma ficha, mesma pergunta, uma alavanca por vez; medir o TTK antes e depois e o efeito nos outros pares da matriz.

## Boas práticas e erros comuns

| Erro | Por que acontece | O que fazer |
|---|---|---|
| Calcular com a redução de PvP do catálogo | O documento #36-#39 a descreve | O código não a aplica (H-9): calcule sem ela e registre a diferença |
| Ignorar o SD ou achar que só vale em evento | GDD desatualizado (H-1) | SD em todo PvP; recarga só na cidade |
| Esquecer o teto de 40% | Parece detalhe | Com SD zerado, o teto costuma decidir o TTK de golpes fortes |
| Tratar as 16 classes como 16 perfis | Nome diferente sugere fórmula diferente | 11 classes usam o perfil `Default`; a diferença está nas habilidades |
| Concluir "forte/fraco" com uma luta ou com reclamação | Pressa | Teórico + playtest + dado, com margem; percepção é sinal, não prova |
| Ajustar o número a cada patch | Alavanca errada | Ver a escalada da resiliência e da Battle Fatigue (`references/fundamentos.md`) |
| Fixar valor no parecer | Vontade de resolver | Entregar opções com impacto; o valor é do Diretor |

## Riscos

| Risco | Sinal que antecipa |
|---|---|
| Ajuste por anedota que quebra outro par da matriz | Mudança proposta sem recálculo dos outros pares |
| Equipamento decidir tudo (diretriz: "evitar concentração excessiva de poder") | TTK cai a 1-2 golpes quando só um lado tem +15 |
| Classe sem resposta afastar jogadores (comercial) | Taxa de escolha da classe caindo; coluna fraca na matriz |
| Corrigir H-9/H-10 sem medir | Mudança de dano em PvP sem tabela antes/depois |
| Balancear para 1x1 e quebrar a massa (ou o contrário) | Análise feita num formato só |
| Latência decidir a luta | TTK teórico de poucos décimos de segundo, perto do intervalo de consulta do cliente (0,2 s, `Client/Scripts/Game.cs:61`) e do envio de posição (0,25 s, `:54`) — Hipótese: o limiar exato precisa de medida |

## Qualidade, aceitação e métricas

- **Bom trabalho:** cada número tem arquivo:linha ou está marcado como hipótese; TTK com e sem SD; sensibilidade; opções com efeito colateral; nenhuma conclusão de valor.
- **Pronto quando:** `checklists/validacao.md` está todo "sim".
- **Medir depois (quando houver telemetria):** TTK mediano por par; fração do dano absorvida pelo SD; golpes que batem no teto; segundos sob controle por minuto; cura efetiva por minuto; taxa de vitória e de escolha por classe, por formato e por faixa de equipamento, com n.

## Arquivos de apoio

- `references/fundamentos.md` — leia ao definir ou medir qualquer dimensão (TTK, burst, sustain, controle, cura, mitigação, mobilidade, alcance, counterplay, sinergia, equipamento, latência, número), ao montar a matriz e ao ler taxa de vitória; tem as referências de mercado.
- `examples/ttk-dark-knight-contra-dark-knight.md` — leia antes de calcular um TTK: o passo a passo com as fórmulas reais.
- `templates/analise-de-confronto.md` — use para registrar toda análise de confronto ou de ajuste.
- `checklists/validacao.md` — confira antes de entregar.

## Fontes

- `Documentation/Research/Competitivo/03_arenas_rankings_temporadas_balanceamento.md` (glossário §3, métodos §4, padrões §5, bibliografia §8).
- `Documentation/Research/Competitivo/02_pvp_aberto_pk_spots_bosses.md` (Chaos Castle e massa).
- `Documentation/Reports/2026-12-09_biblioteca_skills/AUDITORIA_SISTEMAS_COMPETITIVOS.md` (seções A, F, H).
- Decisões #25, #34, #37, #40, #41, #44, #48, #83, #84, #85, #90, #91, #92, #105, #106, #107, #109; `Documentation/SKILLS_CLASSES_MODERNAS_LVL400.md` §2-3.

## Histórico

| Data | O que mudou | Por quê |
|---|---|---|
| 2026-12-09 | Criação (v1.0) | Missão da biblioteca de skills; ninguém era dono de balanceamento (auditoria, seção I) |
| 2026-12-09 | Versão 1.1: (trecho)/(C) nas citações de pesquisa e legenda em `references/fundamentos.md`; contra-ataque definido e medido (§1 e Fundamentos); ficha como anexo | Revisão do `project-critic` de 2026-12-09 (`Documentation/Reports/2026-12-09_biblioteca_skills/CRITICA_BIBLIOTECA.md`) |
| 2026-12-09 | Versão 1.2: Citações `arquivo:linha` deslocadas pelo código das #189 a #191 (sem commit) corrigidas pela comparação linha a linha com o último commit; nenhum texto mudou | Decisão #191 (aplicada, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
| 2026-12-09 | Versão 1.3: Citações `arquivo:linha` recalculadas a partir do último commit (comparação linha a linha, sem deslocar duas vezes), cobrindo o código das #189 a #192 sem commit; nenhum texto mudou | Decisão #192 (aplicada, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
| 2026-12-09 | Versão 1.4: "Estado no projeto" com as duas armas (#194, #196, #197): × 1,1 sobre a média, arma quebrada fora, números do QA; pipeline do PvP com `DualWieldRules`; citações `arquivo:linha` recalculadas a partir do último commit, cobrindo o código das #193 a #196 sem commit (duas armas, habilidades no clique, lojas); as que caíram em linha mudada foram conferidas à mão | Decisões #193 a #197 (aplicadas, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
| 2026-12-09 | Versão 1.5: Citações `arquivo:linha` recalculadas a partir do último commit (`5808e45`), cobrindo o código da #198 e da #199 sem commit (`SkillService.cs`, `ClassicSkills.cs`, `Game.Skills.cs`); nenhum texto mudou | Decisões #198 e #199 (aplicadas, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
