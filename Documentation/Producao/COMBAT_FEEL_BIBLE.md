# Sensação de combate (primeira versão, 2026-12-10)

**Estado:** primeira versão; nada aqui é regra aprovada. Fontes `[Pn]` em `LEIA.md`.

## 1. O que já existe e onde ler (não duplicado aqui)

O conhecimento do projeto sobre sensação do golpe está na skill **`game-feel-juice`**:

| Arquivo | O que tem |
|---|---|
| `.claude/skills/game-feel-juice/SKILL.md` | estado no projeto (o que existe e o que não existe), procedimento, erros comuns, riscos |
| `.claude/skills/game-feel-juice/references/fundamentos.md` | definições operacionais (antecipação, impacto, recuperação, pausa, tremor, clarão, reação do alvo, legibilidade, hierarquia, orçamento), fontes F1–F8 com grau |
| `.claude/skills/game-feel-juice/examples/golpe-furioso-por-tempos.md` | modelo de tabela de tempos de um golpe real |
| `.claude/skills/game-feel-juice/checklists/golpe-ou-efeito-novo.md` | a conferência de cada golpe ou efeito |

Resumo do estado (da skill, conferido no código em 2026-12-09): acerto, efeito e número no mesmo quadro (#126); **não existem** som, tremor de câmera nem pausa de impacto; o adversário em PvP não faz gesto de ataque na tela de quem apanha. Som, pausa e tremor são **identidade (categoria A)**: o Diretor decide se entram.

## 2. Regra que não muda: o servidor manda no acerto

- O dano é do servidor (`CLAUDE.md`, decisões fixas). O instante do acerto também é regra compartilhada: `ImpactFraction` 0,32 e `ImpactFractionOf` (`Server/src/MuClassicEvolution.Server.Persistence/AnimationRules.cs:17,23`); a velocidade do golpe sai do intervalo do ataque, entre 0,85× e 1,8× (`:27,37-41`).
- Na bancada, o acerto da composição é **regra** (origem `"regra"`); mover o acerto na bancada é proposta para o Diretor, nunca correção de animação. Se o golpe não bate com a regra, **muda o clipe**, não o acerto.
- O cliente pode adiantar o gesto (toca no clique), nunca o dano nem o efeito do dano (`game-feel-juice` §4 de `fundamentos.md`).

## 3. O que falta para virar verificação na bancada

Tudo abaixo é **proposta**; o que tem número traz a origem.

| Aspecto | Verificação proposta | Como calcular | Classe | Existe? |
|---|---|---|---|---|
| Antecipação | duração até o início da execução, a 0,85×, 1× e 1,8× | fases de `ANIMATION_BIBLE.md` §4 ÷ velocidade | P (medida; leitura é olho) | sim, a 1× (rodada 7: `medidas()`, `cli.mjs medir`); a 0,85× e 1,8× é conta (ms ÷ velocidade); classe "medida", sem esperado |
| Velocidade do golpe | pico e mediana da ponta na execução (m/s, a 1×) | já calculada no diagnóstico do rastro | P | sim (rodada 7): pico e curva da ponta no clipe inteiro, classe "medida" |
| Recuperação e corte | o fim da execução cai antes do corte de 55% (`Game.cs:51`); duração do "segurar" | fases | A (conformidade) | sim (rodada 7): acerto e fim da execução ≤ 55%, erro objetivo, `perfis/regras_do_jogo.json`; pose segurada medida pelo β do perfil |
| A lâmina chega no acerto | distância da lâmina ao alvo no instante do acerto; entrada no alvo antes do acerto | `pagina/rajada.js` (alvo de treino, rodada 6) | A contra tolerância provisória | sim (0,10 m amarelo, 0,5 m vermelho; entra > 0,10 s antes = amarelo; propostos) |
| Efeito no acerto | atraso da rajada em relação ao acerto | `pagina/rajada.js` | A contra tolerância provisória | sim (> 0,05 s amarelo, proposto) |
| Pausa de impacto | duração por golpe; congelar só o visual local | — | R (identidade, A de governança) | não; a bancada só pode mostrar como proposta depois do sim do Diretor |
| Tremor de câmera | amplitude e duração; só em golpe forte e só no próprio herói (opção a levar) | — | R (A de governança) | não |
| Clarão | duração e instante relativo ao acerto | quando o bloco existir (vocabulário do `PLANO.md`) | P | não na bancada; existe no jogo (`RagefulBlowVfx.cs`, `DeathStabVfx.cs`) |
| Legibilidade | área e contraste pela câmera do jogo; de frente, lado e costas | captura (E3/E4) | R com auxiliares medidos | não |

## 4. Números de fora: o que dizem e o que valem aqui

| Assunto | O que a fonte diz | Fonte | Limite | Aplicabilidade |
|---|---|---|---|---|
| Tempo de leitura de um ataque | num jogo de ação de reflexo, sinal de ataque + ataque precisam durar no mínimo ~340 ms para o jogador reagir; percepção ~100 ms (50–200), decisão ~70 ms, ação motora ~70 ms (citando o modelo do processador humano) | [P7] (blog, Game Developer, 2022) | autor é blogueiro; jogo de esquiva por reflexo; números do modelo humano citados de segunda mão | Fraca. O MU é de clique em alvo, sem esquiva. Só serve para saber o que o adversário consegue *ler*: no AttackDual o acerto vem 0,256 s depois do começo a 1× (0,8 × 0,32), 0,142 s a 1,8× e 0,301 s a 0,85× (conta com `AnimationRules.cs:17,27`) |
| Pausa de impacto | atacante e alvo congelam o mesmo tempo; mais dano, mais pausa; ajuste por golpe; há teto; mais curta com mais de dois lutadores porque um terceiro bate durante o congelamento; o alvo vibra (de lado no chão, para cima no ar), a vibração diminui ao longo da pausa; quatro quadros de passagem do tranco para a pose de dor | [P23] (tradução de coluna do autor) | sem número de quadros de pausa; jogo de luta | Num MMO o servidor não para: pausa só visual e local, sem atrasar número nem posição (Hipótese já na `game-feel-juice`). Valor: sem dado: a definir pelo Diretor |
| Tremor de câmera | modelo de "trauma" de 0 a 1, tremor proporcional a uma potência dele, com ruído contínuo | [P24] não consultado diretamente (só a ficha do GDC Vault e relatos de terceiros) | sem número usado | Ideia registrada; nada de valor |
| Pausa de 1–2 quadros "melhora muito" | dito num guia de estúdio de captura de movimento | trecho de busca, fonte comercial | não aberta; sem número usado | — |
| Cancelamento | antes e depois do acerto; entrada guardada × imediata | [P8] | jogo de ação de console | O corte de 55% é cancelamento pós-acerto por andar |

## 5. O que esta bíblia não faz

Não escolhe valor de pausa, tremor, clarão ou som; não decide se entram. Prepara a medida para a pergunta ao Diretor (`decisao-estrategica`).
