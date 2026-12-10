---
name: combat-design
description: Desenhar ou rever uma habilidade, uma classe ou uma regra de combate do MU Classic Evolution - papel da classe, tipo de habilidade, custo de MP e AG, recarga, alcance e área, controle com teto e imunidade, cura e buffs, counterplay e legibilidade. Use antes de propor ou alterar qualquer habilidade, buff, controle ou regra de combate, e ao revisar uma ficha de habilidade.
user-invocable: false
---

# combat-design — desenhar e rever habilidades, classes e regras de combate

## Identificação

| Campo | Valor |
|---|---|
| Nome | `combat-design` |
| O que é | Como desenhar ou rever uma habilidade, classe ou regra de combate dentro das regras que o servidor já tem, e entregar uma ficha para decisão |
| Agentes responsáveis | `mu-game-designer` (desenho e ficha), `backend-multiplayer-engineer` (onde a regra mora e o teste), `vfx-specialist` e `character-3d-specialist` (legibilidade, via `game-feel-juice`) |
| Última revisão | 2026-12-09 |
| Versão | 1.5 |

## Finalidade

O projeto tem 16 classes (#35), cerca de cem habilidades no catálogo e um PvP que é a finalidade do jogo (diretriz do Diretor de 2026-12-09, oficialização pendente). Habilidade desenhada sem olhar o pipeline do servidor, o teto de controle e a resposta do oponente vira jogada dominante ou peso morto. Esta skill dá o vocabulário (papel, tipo, custo, recarga, alcance, controle, cura, counterplay, legibilidade), as regras que já existem no código e uma ficha padrão para levar a proposta ao Diretor.

## Use quando / Não use quando

**Use quando:** for criar ou alterar uma habilidade, buff, controle ou passiva; definir ou revisar o papel de uma classe; propor uma regra de combate (ex.: retorno decrescente de controle, quebra de SD); revisar uma ficha de habilidade de outro agente; implementar algo "como no original" que mexe em combate.

**Não use quando:**
- a pergunta for "isso está forte/fraco?" ou "qual o TTK?": `pvp-balancing`;
- for a sensação do golpe (antecipação, impacto, câmera, som, efeito): `game-feel-juice`;
- for saber como é no original: primeiro `pesquisar-mecanica-mu`, depois volte aqui;
- for testar em jogo: `pvp-playtesting` e `testes-automatizados`;
- for o item (dano da arma, opções, asas): `itemization-design`;
- for validação contra trapaça (recarga, alcance, movimento): `server-authority-anticheat`;
- for a proposta de mecânica em geral (fora de combate): `mmorpg-game-design`.

## Estado no projeto

Conferido no código em 2026-12-09. `P/` = `Server/src/MuClassicEvolution.Server.Persistence/`; `H/` = `Server/src/MuClassicEvolution.Server.Host/`.

**Golpe de área no ar (#198; aplicada, sem commit, aguardando o Diretor ver no jogo):** as 18 habilidades em volta do personagem (`SkillShape.AroundCaster`: Golpe Giratório, Golpe Furioso, Terremoto, Inferno e as outras) saem mesmo sem ninguém na área: animação, MP e AG gastos uma vez, recarga valendo, dano 0, sem XP, drop, desgaste, flecha, PK e sem avançar nem fechar o Combo (`P/ClassicSkills.cs:96-116`; `H/SkillService.cs:221-248`; cliente `C/Game.Skills.cs:530-564`). Na zona segura o golpe no ar (área vazia) é recusado antes de cobrar MP e AG ou marcar recarga (#199, decisão do Diretor: "Só fora"; `P/ClassicSkills.cs:115-116`); o ataque comum na cidade só é barrado contra jogador. Em aberto: cliente e servidor medem a área com raios diferentes (6,8 m × 7,2 m), o que só afeta o visual do Combo na borda.

**Duas armas (#194, com #196 e #197; aplicadas, aguardando o Diretor ver no jogo):** Dark Knight e Magic Gladiator levam espada, machado ou maça de uma mão nas duas mãos, sem escudo; ataque físico inteiro (atributos + média das duas armas) × 1,1, magia pela média sem bônus, dano próprio da habilidade por fora (`P/DualWieldRules.cs:131-137`); a arma quebrada não conta como segunda arma (`DualWieldRules.CountingWeapons`, #196); "Dano +2%" e velocidade Excelentes pela média, "Chance de Excelente" e "Dano + nível/20" somam (#197); desgaste sorteado entre as duas; golpe da arma de qualquer mão; a Defesa só com escudo. Números do QA (Dark Knight 380, Força 1100): 903 sozinha 2290; duas 903 inteiras 2519; 903 + Espada Curta inteira 2477 (+8,2%, como no original). Em aberto: velocidade Excelente (a referência soma); cajado do Magic Gladiator.

**Habilidades no clique (#193, só cliente; aguardando o Diretor ver no jogo):** a tecla 1–0 e o clique no atalho escolhem a habilidade; o botão direito no mundo usa; segurar repete (um pedido por vez; recusa espera 0,5 s, sucesso espera a recarga, cerca de 2 pedidos por segundo no pior caso); Ctrl + botão direito num jogador é PvP. O servidor valida cada golpe como antes.

**Aprovado e implementado:**
- **6 tipos de habilidade** (`P/SkillType.cs:4-12`): Básica, Área, Mobilidade, Buff, Avançada, Assinatura. As classes modernas e parte das clássicas seguem a estrutura de 6 por classe com valores por tipo (`P/SkillCatalog.cs:35-51`; #36, #37, #39, #50): nível 1/60/120/180/250/350, MP 5/12/10/15/18/30% do máximo, recarga base 1/6/10/20/15/45 s, multiplicador 1,0/0,7/0,5/—/1,1/1,15, AG 30% e 60% do máximo só em Avançada e Assinatura. DK, DW, Elfa e MG usam as habilidades do original com MP, AG e dano próprios fixos (`P/SkillCatalog.cs:129-182`; #84, #85, #105, #107, #113); o DL mistura (`:187-192`; #82).
- **Custo:** MP fixo ou fração (`P/SkillCatalog.cs:13-16`); MP regenera 2%/s (`P/CombatFormulas.cs:240`); AG máxima por classe e recarga a cada 3 s (`P/VitalsRules.cs:38-56`; #105). Cobrança só depois de todas as checagens (`H/SkillService.cs:149-194`; #66).
- **Recarga:** `base × max(0,5; 1 − Agi/100)` por habilidade — o piso de 50% chega com Agilidade 50 (`P/CombatFormulas.cs:212-213`); recargas independentes, sem recarga global (`H/SkillCooldownRegistry.cs:15-26`); ataque normal com recarga própria, piso 300 ms (`P/CombatFormulas.cs:180-181`).
- **Dano de habilidade:** `(ataque físico ou mágico + dano próprio × 9,6) × multiplicador` (`H/SkillService.cs:176-180`; `P/SkillCatalog.cs:19`); passa pelo mesmo pipeline de PvP do ataque normal, com SD de 90% e teto de 40% (`H/WorldPvpService.cs:79-170`; #105, #37).
- **Alcance e área:** corpo a corpo 35, habilidade 70, área 60, arco 70, aliado 70 (`H/MonsterWorld.cs:9-11`; `P/ArcheryRules.cs:19`; `P/ClassicSkills.cs:72`). Formatos: alvo único, em volta, na área do alvo, em linha, em leque de 3 (`P/ClassicSkills.cs:74-90`). Área acerta jogador sozinha no Chaos Castle e no cerco, e com Ctrl no mundo aberto (`H/SkillService.cs:522-545`; #106).
- **Controle:** atordoamento (impede agir) e lentidão (+50% na recarga do ataque normal) (`P/ControlType.cs:4-11`); duração máxima 1,5 s e nova aplicação do **mesmo tipo** recusada até 4,5 s após a anterior (1,5 s ativo + 3 s de imunidade) (`H/ActiveControlRegistry.cs:16-17,28-45`; #48, regra de `Documentation/SKILLS_CLASSES_MODERNAS_LVL400.md` §2). No PvP: Gelo deixa lento, Flecha de Gelo congela (`H/SkillService.cs:511-519`; #106).
- **Cura e buffs:** catálogo de efeitos (`P/BuffEffectCatalog.cs:15-79`; #47, #84, #85, #107); buff de grupo vale para a party por perto (`H/SkillService.cs:596-601`); curas e recarga de SD instantâneas (`:605-625`); buff não empilha, só renova (`:627-628`).
- **Regra do projeto:** regra de jogo vai no servidor com teste automatizado; o cliente só mostra (`CLAUDE.md`, "Regras de qualidade").

**Divergências conhecidas (não corrigir aqui; espera o Diretor):**
- **H-9:** a redução de dano em PvP das Avançadas (40%) e Assinaturas (50%) está no catálogo (`P/SkillCatalog.cs:9,48,51`) e no documento, mas o código não lê `PvpDamageReduction`.
- **H-10:** no PvP faltam a redução de recarga do ataque normal (Fúria de Combate, Fúria Interior), o buff de dano crítico do DL e o buff de dano % nas habilidades (`H/WorldPvpService.cs:65` e `H/SkillService.cs:504,534` contra `H/CombatService.cs:111,197` e `H/SkillService.cs:292-296`). O pipeline do golpe em PvP, H-9 e H-10 têm como fonte de verdade `pvp-balancing`: quando `WorldPvpService` mudar, atualize lá primeiro e confira estas linhas.
- **H-11:** congelamento e lentidão só travam o movimento no cliente; o servidor não olha controle no movimento (`H/WorldService.cs:42-83`).
- Observado nesta revisão: `P/ControlEffectCatalog.cs:20-28` (controle das Mobilidades 103, 603, 703, 1403, 1503; #48/#50) não é lido fora de um teste, e o deslocamento dessas habilidades nunca foi implementado (#48). O Anel de Gelo resiste ao Gelo mas não à Flecha de Gelo no PvP (`H/SkillService.cs:515-517`).
- Regra duplicada no cliente offline (P-12): recarga de habilidade em `Client/Scripts/Game.Skills.cs:183`.

**Não existe:** retorno decrescente de controle entre tipos diferentes; quebra de SD por habilidade (pendência da #105); dissipar buff; interrupção; teste que chegue a `SkillService` ou `WorldPvpService` (P-09).

**Espera decisão do Diretor:** tudo o que desvia do original ou mexe em regra aprovada (categoria A): novos controles, mudar teto ou imunidade, novas curas, H-9/H-10/H-11 e o destino do `ControlEffectCatalog`.

## Fundamentos

- **Papel** é o que a classe faz pelo grupo (dano corpo a corpo, dano à distância, controle, cura/suporte, linha de frente). Os papéis aprovados estão em `Documentation/CLASSES_MODERNAS_LVL400.md` §1 e nos catálogos `SKILLS_CLASSES_MODERNAS_LVL400.md` §4 e `SKILLS_CLASSES_CLASSICAS_LVL400.md` §2.
- **"Como no original" é o padrão** (CLAUDE.md): para as classes do original, a habilidade nasce da pesquisa (`pesquisar-mecanica-mu`) e só se desvia com motivo registrado; desvio é categoria A.
- **Toda habilidade de dano passa pelo SD e pelo teto** — nenhuma "perfura" o SD sem decisão própria (`SKILLS_CLASSES_MODERNAS_LVL400.md` §2).
- **Counterplay:** toda ação forte precisa de resposta legível (ver, esquivar, sair do alcance, curar, resistir, esperar a imunidade). Sem resposta, vira o botão "eu venço" (Pardo, R03 [70]).
- **Legibilidade:** o oponente precisa reconhecer o golpe a tempo de responder; o como fica em `game-feel-juice`. Mais em `references/fundamentos.md`.

## Procedimento

1. **Entender o pedido e o papel.** Qual classe, qual papel no grupo, qual buraco a habilidade cobre. Produz: frase de intenção.
2. **Original primeiro.** Se a classe é do original, rode `pesquisar-mecanica-mu` e traga a regra marcada Confirmado/Hipótese. Produz: bloco "no original".
3. **Ler o que existe.** Catálogo (`P/SkillCatalog.cs`), efeitos (`P/BuffEffectCatalog.cs`, `P/ControlEffectCatalog.cs`), forma e alcance (`P/ClassicSkills.cs`), o caminho no `H/SkillService.cs` e no `H/WorldPvpService.cs`. Produz: o que a habilidade herda sem mudar nada.
4. **Preencher a ficha** `templates/ficha-de-habilidade.md`: tipo, custo (MP, AG), recarga com o piso de Agilidade, alcance e formato, dano esperado, controle (tipo, duração dentro do teto), cura/buff, contra quem é forte e qual a resposta, legibilidade.
5. **Medir o impacto** com `pvp-balancing`: TTK e burst antes e depois, segundos de controle por minuto, efeito em 1x1, grupo e massa. Produz: tabela de impacto.
6. **Filtro de dez perguntas** (`mmorpg-game-design`) e classificação A/B/C (CLAUDE.md). Produz: respostas e categoria.
7. **Definir onde a regra mora e o teste** (servidor, arquivo, teste que falha antes) com `planejar-funcionalidade`; legibilidade com `game-feel-juice`.
8. **Encaminhar:** categoria A vai ao Diretor por `decisao-estrategica`; B segue para `implementar-funcionalidade` e depois `pvp-playtesting`.

## Como analisar

- **Custo × efeito:** quanto MP/AG e recarga a habilidade custa contra o que entrega; o piso de recarga chega cedo (Agilidade 50), então a recarga **base** é a que vale no fim do jogo.
- **Janela de controle:** com teto de 1,5 s e reaplicação do mesmo tipo a cada 4,5 s, um único lançador controla no máximo 1/3 do tempo por tipo; dois tipos diferentes se somam. Calcule o pior encadeamento possível com o grupo inteiro.
- **Resposta:** para cada efeito, liste a resposta, quem a tem e o custo dela. Efeito sem resposta é risco.
- **Formato:** a mesma habilidade em 1x1, party e massa (área com 70 jogadores no Chaos Castle).
- **Alternativas:** compare pelo menos duas versões (ex.: mais dano e menos controle × menos dano e mais controle) com os mesmos números.

## Boas práticas e erros comuns

| Erro | Por que acontece | O que fazer |
|---|---|---|
| Desenhar contando com a redução de PvP do catálogo | Está no documento | O servidor não a aplica (H-9); declarar e levar ao Diretor |
| Criar controle novo achando que o deslocamento ou o travamento já existem | #48 fala em Mobilidade | Deslocamento não existe; travamento só no cliente (H-11) |
| Recarga curta como compensação | Parece barato | O piso de 50% (Agi 50) e a falta de recarga global somam ações; medir o burst |
| Buff que "vale no PvP" sem conferir o caminho | O caminho de monstro é outro | Conferir `WorldPvpService`/`SkillService` no PvP (H-10) |
| Regra no cliente | Pressa para ver na tela | Regra no servidor com teste; cliente mostra (P-12) |
| Copiar habilidade de outro jogo | Referência confundida com fonte | Estudar o padrão, desenhar o nosso (`ip-independence`) |
| Efeito binário sem número | "Ignora defesa", "imune" | Preferir efeito com magnitude ajustável (lição do HotS, R03 [68]) |

## Riscos

| Risco | Sinal que antecipa |
|---|---|
| Jogada dominante (técnico e comercial) | Uma habilidade aparece em toda luta vencida; resposta inexistente na ficha |
| Encadeamento de controle | Grupo com dois tipos de controle somando mais de 50% do tempo do alvo |
| "Creep" de poder a cada habilidade nova | Ficha nova sempre com TTK menor que as anteriores |
| Ilegibilidade no PvP de massa | Efeito sem som ou marca própria; reclamação de "morri sem ver" |
| Divergência documento × código crescer | Ficha que cita valor do documento sem arquivo:linha |

## Qualidade, aceitação e métricas

- **Bom trabalho:** ficha completa, com o original citado, o que já existe no código, impacto medido, resposta do oponente e o teste que a regra pede.
- **Pronto quando:** `checklists/validacao.md` está todo "sim" e a categoria está definida.
- **Medir depois:** usos por minuto, taxa de acerto da habilidade, segundos de controle aplicados por minuto, % de abates com a habilidade, taxa de resposta (esquiva, cura, saída do alcance) — via `telemetry-analytics`.

## Arquivos de apoio

- `references/fundamentos.md` — leia ao escolher papel, tipo, custo, controle, cura e counterplay; tem as referências de mercado e os padrões.
- `examples/flecha-de-gelo-no-pvp.md` — leia antes da primeira ficha: uma habilidade real revista com dados do código.
- `templates/ficha-de-habilidade.md` — use para toda habilidade nova ou alterada.
- `checklists/validacao.md` — confira antes de entregar.

## Fontes

- `Documentation/Research/Competitivo/03_arenas_rankings_temporadas_balanceamento.md` (§2(d), §3, §5; bibliografia [3][4][6][14][37][38][67][68][70][71][78] (trecho: [14][71][78])).
- `Documentation/Reports/2026-12-09_biblioteca_skills/AUDITORIA_SISTEMAS_COMPETITIVOS.md` (A, H).
- `Documentation/SKILLS_CLASSES_MODERNAS_LVL400.md`, `SKILLS_CLASSES_CLASSICAS_LVL400.md`, `CLASSES_MODERNAS_LVL400.md`; decisões #35, #36, #37, #39, #44, #47, #48, #50, #66, #82, #84, #85, #105, #106, #107, #113.

## Histórico

| Data | O que mudou | Por quê |
|---|---|---|
| 2026-12-09 | Criação (v1.0) | Missão da biblioteca de skills |
| 2026-12-09 | Versão 1.1: (trecho)/(C) nas citações de pesquisa e legenda em `references/fundamentos.md`; remissão a contra-ataque em `pvp-balancing`; pipeline do PvP com fonte de verdade em `pvp-balancing`; ficha como anexo | Revisão do `project-critic` de 2026-12-09 (`Documentation/Reports/2026-12-09_biblioteca_skills/CRITICA_BIBLIOTECA.md`) |
| 2026-12-09 | Versão 1.2: Citações `arquivo:linha` deslocadas pelo código das #189 a #191 (sem commit) corrigidas pela comparação linha a linha com o último commit; nenhum texto mudou | Decisão #191 (aplicada, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
| 2026-12-09 | Versão 1.3: Citações `arquivo:linha` recalculadas a partir do último commit (comparação linha a linha, sem deslocar duas vezes), cobrindo o código das #189 a #192 sem commit; nenhum texto mudou | Decisão #192 (aplicada, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
| 2026-12-09 | Versão 1.4: "Estado no projeto" com as duas armas (#194, #196, #197) e as habilidades no clique (#193); citações `arquivo:linha` recalculadas a partir do último commit, cobrindo o código das #193 a #196 sem commit (duas armas, habilidades no clique, lojas); as que caíram em linha mudada foram conferidas à mão | Decisões #193 a #197 (aplicadas, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
| 2026-12-09 | Versão 1.5: "Estado no projeto" com o golpe de área no ar (#198) e a recusa do golpe no ar na zona segura (#199, `ClassicSkills.AirCastProblem`); citações `arquivo:linha` recalculadas a partir do último commit (`5808e45`), cobrindo o código da #198 e da #199 sem commit (`SkillService.cs`, `ClassicSkills.cs`, `Game.Skills.cs`) | Decisões #198 e #199 (aplicadas, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
