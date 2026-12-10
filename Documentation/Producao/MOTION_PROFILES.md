# Perfis de movimento (primeira versão, 2026-12-10)

**Estado:** primeira versão. **Todo valor aqui é provisório: espera o Diretor.** Os 17 perfis existem; só Idle, Walk, Run e Ataque duplo têm valores medidos. Onde não há fonte: "sem dado: a definir", com o que precisa ser medido. Nenhum número foi inventado.

**Origem de cada número** (coluna Fonte): **regra** = o jogo usa hoje (arquivo:linha); **literatura** = `[Pn]` de `LEIA.md`; **medida** = clipe nosso, com o relatório; **limite da bancada** = `LIMITES` de `Tools/Bancada/pagina/contas.js` (provisório, como está no código). Literatura é gente de verdade, não o estilo do jogo: serve de referência, não de alvo.

## Como um perfil é configurado (proposta)

Cada perfil é um conjunto de parâmetros e de métricas com tolerância, para a bancada ler. **Desde a rodada 7 existe o formato real** (`Tools/Bancada/perfis/<nome>.json`, `"formato": "bancada-perfil"`, versão 1: `aplica_a.clipes`, `parametros` e `metricas`, cada valor com `fonte` e `provisorio`), por enquanto só com `ataque_duplo`; as regras que valem para todo golpe ficam em `perfis/regras_do_jogo.json`. A tabela abaixo é o desenho original; os campos de personagem, peso aparente e estilo ainda não estão no arquivo:

| Campo | O que é | Exemplo |
|---|---|---|
| `perfil` | nome | `ataque_duplo` |
| `personagem` | classe e modelo | Dark Knight, `hero_knight.glb` (a bancada só tem este) |
| `equipamento` | postura e armas | `Dual`, 903 + 903 |
| `peso_aparente` | leve / médio / pesado | escala artística, sem medida; quem marca é o Diretor |
| `estilo` | regras de pose | "ereto e simples, como no MU" (`personagem-3d`) |
| `metricas` | lista de `{id, esperado, tolerancia, fonte, estado}` | `{acerto, 0,32, 0, regra, aprovado}` |

`estado` de cada valor: `regra` (já é do jogo), `provisorio` (espera o Diretor), `aprovado` (com o número da decisão). O padrão aprovado só muda com nova decisão (`AI_PRODUCTION_PIPELINE.md`).

## Métricas que os perfis usam

Definições em `VALIDATION_RULES.md`. Corpo (punho, cotovelo, joelho para a frente, pé, mão no cabo, lâmina): todos os perfis. Marcha (12 linhas): Walk, Run, Sprint. Fases do golpe, velocidade da ponta, arcos, sincronia com o acerto (`ANIMATION_BIBLE.md` §3-4): todos os ataques, conjuração e defesa. Laço: Idle, Walk, Run, Sprint.

---

## 1. Idle (parado)

- **Finalidade:** parado em pé, vivo, sem parecer estátua; arma para o chão (uma mão, escudo, duas armas) ou espadão em pé.
- **Parâmetros:** DK; Idle (uma mão / escudo), IdleDual, Idle2H; peso: sem dado; estilo: ereto, braços perto do corpo.
- **Clipes hoje:** `Idle`, `IdleDual`, `Idle2H`, 6,0 s, em laço (`Tools/Blender/heroi/movimentos.py:1444,1467,1472`).

| Métrica | Valor esperado | Medido hoje (jogo) | Fonte | Estado |
|---|---|---|---|---|
| Troca de peso: amplitude do quadril de lado | 3 a 12 cm | 6,43 cm (Idle, 903) | limite da bancada (`quadril_parado`); o crítico aprovou 6,4 cm e reprovou o "parado estátua" em 2026-12-07 (motivo escrito em `contas.js`); medida: `Tools/Bancada/VALIDACAO.md` | provisório: espera o Diretor |
| Punho | ≤ 24° | 15,52–22,33° (direito) | regra do gerador (`rig.py` WRIST_LIMIT, citado em `contas.js`); medida: `VALIDACAO.md` | regra do gerador |
| Pé no chão (sola) | −1 a +1,5 cm | −0,02 a 0,02 cm | limite da bancada; medida: `VALIDACAO.md` | provisório |
| Lâmina ao corpo | ≥ 5 cm | 9,10–15,00 cm | limite da bancada (provisório; "nos clipes aprovados fica acima de 11 cm"); medida: `VALIDACAO.md` | provisório |
| Continuidade do laço | pose e velocidade iguais em 0 e T | sem dado: a medir (verificação não existe) | — | sem dado |
| Ritmo da respiração, olhar | — | — | só olho | artístico |

## 2. Walk (andar)

- **Finalidade:** andar na cidade (e a fase de embalo fora dela), sem mancar e sem patinar.
- **Parâmetros:** DK; Walk, WalkDual (lâminas para o chão), Walk2H; peso: sem dado; estilo: ereto.
- **Clipes hoje:** jogo com o `Walk` de 25 quadros (0,833 s); candidato corrigido de 22 quadros (0,733 s), fora do jogo, esperando o olho do Diretor (#202; `Documentation/Reports/2026-12-09_caminhada/MEDIDAS.md`).

| Métrica (por perna) | Literatura (gente) | Limite da bancada (amarelo / vermelho) | Jogo hoje | Candidato | Fonte |
|---|---|---|---|---|---|
| Velocidade do chão | — | — | 2,2 m/s | 2,2 m/s | regra: `MovementRules.cs:14` (#124) |
| Ciclo e cadência | caminhada rápida: 100–119 passos/min; rápida no próprio ritmo: 124 ± 8 [P12] | ciclo ímpar = amarelo | 25 quadros, 144 passos/min | 22 quadros, 164 passos/min | [P12]; `MEDIDAS.md` |
| Pé no chão (% do ciclo) | ≈ 60% [P9][P10] | só valor | 61,0 / 60,0% (critério da bancada) | 55% (parâmetro do gerador; definição diferente da bancada) | `VALIDACAO.md`; `MEDIDAS.md` |
| Joelho no contato | quase estendido [P9][P10] (sem número na fonte lida) | > 15° / – | 17,5° / 14,9° | 8,0° | `MEDIDAS.md` (240 amostras) |
| Joelho no apoio, máx. (resposta à carga) | ≈ 15° [P9]; 10–15°, máximo perto de 15% do ciclo [P10] | > 25° / > 35° | 36,8° / 35,8° (vermelho) | 17,0° a 13% | `VALIDACAO.md`; `MEDIDAS.md` |
| Joelho na saída do chão | **sem dado conferido** (o "35–45°" de `contas.js` não tem fonte escrita; uma página vista só pela busca dá ~40° no pré-balanço) | < 25° / < 15° | 7,3° / 6,3° (vermelho) | 32,4° a 55% | `VALIDACAO.md`; `MEDIDAS.md` |
| Pico do joelho no balanço | ≈ 60° [P10] | < 50° ou > 75° / – | 53,2° / 54,1° | 59,1° | idem |
| Tranco (maior velocidade do joelho) | **sem dado conferido** (o "300–450 °/s" de `contas.js` não tem fonte escrita) | > 500 / > 650 °/s | 700 / 693 °/s (vermelho) | 334 °/s | idem |
| Simetria do joelho (meio ciclo) | — | > 3° / > 6° | 9,5° (vermelho) | 0,01° | idem |
| Deslize da ponta do pé | 0% (pé parado no chão) | > 5% / > 15% | 10,2% / 13,2% (amarelo) | 2,17–2,24 m/s com o pé plano (−1,4% a +1,8%); −8% a +5% nos quadros antes de o pé sair | idem |
| Sobe e desce do quadril | **sem dado** | — | 4,0 cm | 5,8 cm ("pode ler como quicando": risco anotado) | `MEDIDAS.md` |

**Divergência a resolver:** para a mesma medida há dois alvos escritos: os limites da bancada (`contas.js`) e os "alvos" do relatório da caminhada (`MEDIDAS.md`: apoio 12–22°, saída 30–45°, tranco ≤ 400 °/s). Nenhum dos dois cita fonte para saída e tranco. Proposta: um alvo só, no perfil, com fonte (ver `LEIA.md`, decisões).

## 3. Run (correr)

- **Finalidade:** correr fora da cidade depois do embalo, tronco inclinado, sem patinar.
- **Parâmetros:** DK; Run, RunDual (lâminas para trás), Run2H; peso: sem dado.
- **Clipe hoje:** `Run`, 21 quadros, 0,70 s (ímpar) (`MEDIDAS.md`, seção Run). Cadência: 2 passos ÷ 0,70 s × 60 = 171 passos/min (conta).

| Métrica (por perna) | Literatura (gente) | Limite da bancada | Jogo hoje | Fonte |
|---|---|---|---|---|
| Velocidade do chão | — | — | 4,5 m/s | regra: `MovementRules.cs:11` (#124) |
| Embalo antes de correr; passagem | — | — | 0,8 s; 0,25 s | regra: `MovementRules.cs:23,26` (DEC-182) |
| Pé no chão (% do ciclo) | 31% na corrida, 22% no tiro (contra 62% andando) [P13, só pelo trecho da busca] | só valor | 32,5 / 31,5% | `VALIDACAO.md` |
| Joelho no apoio, máx. | **sem dado conferido** (o "40–45°" de `contas.js` não tem fonte escrita) | > 55° / > 65° | 62,0° / 61,6° (amarelo) | `VALIDACAO.md` |
| Pico no balanço | **sem dado conferido** ("90–110°" de `contas.js` sem fonte) | só valor | até 120° | `VALIDACAO.md` |
| Tranco | **sem dado conferido** ("800–1000 °/s" sem fonte) | > 1100 / > 1500 °/s | 1230 / 1168 °/s (amarelo) | `VALIDACAO.md` |
| Simetria do joelho | — | > 3° / > 6° | 13,8° (vermelho; 13,9° com 240 amostras em `MEDIDAS.md`) | `VALIDACAO.md` |
| Deslize | 0% | > 5% / > 15% | 7,6% (esquerda, amarelo) | `VALIDACAO.md` |
| Perna travada reta (< 7°) | — | — | 10% do ciclo | `MEDIDAS.md` |
| Inclinação do tronco | — | — | sem dado: a medir (`medir.py` tronco existe) | regra de pose: `personagem-3d` |

Mexer no Run é decisão do Diretor (`MEDIDAS.md`).

## 4. Sprint (disparada)

- **Finalidade:** sem uso hoje. O jogo tem andar e correr; não há terceira velocidade (`MovementRules.cs`). O cavalo do Dark Lord usa +25% sobre as duas (`ANDAR_E_CORRER.md` §4.4).
- **Valores:** sem dado: a definir. Literatura de referência, se um dia existir: apoio ≈ 22% do ciclo [P13, trecho]. Precisa: decisão de design (categoria A) antes de qualquer medida.

## 5. Ataque leve (ataque normal de uma mão)

- **Finalidade:** o golpe básico que alterna dois cortes (`AnimationRules.AttackClip`).
- **Clipes hoje:** `Attack` e `Attack2`, 0,8 s cada (`movimentos.py:1449-1450`).

| Métrica | Valor | Fonte | Estado |
|---|---|---|---|
| Acerto | 0,32 do clipe | regra: `AnimationRules.cs:17` | regra |
| Velocidade do golpe | 0,85× a 1,8× | regra: `AnimationRules.cs:27` | regra |
| Corte por andar | 0,55 | regra: `Game.cs:51` | regra |
| Rastro no jogo | não liga no ataque normal | `VALIDACAO.md` (rodada 5) | regra (estado de hoje) |
| Proporção do vídeo de referência | sobe ~0,2 s, segura ~0,25 s, total ~0,8 s (golpe 1, uma mão) | `REFERENCIA_POSTURAS_E_GOLPES_BK.md` §2 (olhado no vídeo, não extraído) | referência de olho |
| Antecipação, execução, segurar (frações) | sem dado: a medir com a delimitação de fases | — | sem dado |
| Medidas de corpo | punho 0,56–24,00°; cotovelo 11,40–90,53°; ponta ao chão ≥ 19,42 cm | `VALIDACAO.md` (Attack, 903) | medida |

## 6. Ataque pesado

- **Finalidade:** golpe forte com espera no alto (hoje: Golpe Furioso, `SkillRage`).
- **Clipe hoje:** `SkillRage`, 1,2 s (`movimentos.py:1459`).

| Métrica | Valor | Fonte |
|---|---|---|
| Acerto | 0,50 s de 1,2 s (0,4167) | regra: `AnimationRules.cs:23` |
| Janela do rastro | 0,31–0,49 | regra: `Game.Skills.cs:997` |
| Tabela de tempos | ver o exemplo da skill | `.claude/skills/game-feel-juice/examples/golpe-furioso-por-tempos.md` |
| Fases, velocidade da ponta, corpo | sem dado: a medir na bancada | — |

## 7. Ataque duplo (duas espadas) — preenchido

- **Finalidade:** ataque normal com duas armas: as duas sobem atrás do ombro, descem, e a pose final é segurada com o tronco dobrado (`REFERENCIA_POSTURAS_E_GOLPES_BK.md` §0).
- **Parâmetros:** DK; postura `Dual`; 903 + 903 (a composição de exemplo `Tools/Bancada/composicoes/AttackDual_903_903.json`); peso: sem dado.
- **Clipe hoje:** `AttackDual`, 0,800 s, 25 quadros (`movimentos.py:1470`; `medir_dual_903.txt`). O perfil vale também para o `AttackDual2`.
- **O perfil real (desde a rodada 7):** `Tools/Bancada/perfis/ataque_duplo.json`, versão 1, **provisório, nada aprovado pelo Diretor**. Contém só o que tem fonte escrita: os parâmetros α 0,25, β 1,5 m/s e segurar ≥ 2 quadros (proposta desta bíblia), a lâmina ao alvo no acerto ≤ 0,10 m (aviso técnico; proposta da bancada, `lamina_longe`) e o item artístico (veredito do Diretor, sem número). As regras do corte por andar vêm de `perfis/regras_do_jogo.json` (erro objetivo, lidas do `Game.cs`). Todo o resto é classe "medida": tem valor, não tem esperado.
- **Referência de partida:** `Tools/Bancada/referencias/medidas/AttackDual_903_903_jogo.json` (2026-12-10, herói do jogo, alvo a 2,0 m e raio 0,30), marcada **"não aprovada pelo Diretor"**: serve para comparar versões, não como esperado.

Medido na rodada 7 (`Tools/Bancada/VALIDACAO.md`, correções do QA; herói do jogo; ms e m/s a 1×; velocidade e alcance até ~2% abaixo do real pela amostragem):

| Métrica | Valor | Fonte | Estado |
|---|---|---|---|
| Acerto | 0,32 do clipe = 0,256 s a 1× (quadro 8) | regra: `AnimationRules.cs:17`; quadro: `VALIDACAO.md` | regra |
| Antecipação | 200 ms (0–25,0%); ≈ 111 ms a 1,8× (conta) | medida (bancada, rodada 7) | medida, sem esperado |
| Execução do golpe | 100 ms (25,0–37,5%); direita 25,0–36,5%, esquerda 26,0–37,5% | idem | medida, sem esperado |
| Recuperação | 500 ms | idem | medida |
| Pose segurada | 192 ms (45,8–69,8%), pontas < 1,5 m/s | idem (β do perfil) | medida |
| Velocidade máxima da ponta | direita 48,1 m/s (quadro 7, 28,1%); esquerda 49,3 m/s (quadro 9, 36,5%) | idem | medida; sem referência humana conferida |
| Alcance da ponta à frente | direita 1,52 m (32,3%); esquerda 1,55 m (35,4%) | idem | medida |
| Caminho da ponta | 8,92 / 9,02 m | idem (primeira versão da rodada 7) | medida |
| Lâmina ao alvo no acerto (alvo a 2,0 m, raio 0,30) | direita 0,35 m; esquerda 0,96 m: **nenhuma encosta** | idem | **fora** do ≤ 0,10 m provisório (aviso técnico) |
| Acerto e fim da execução antes do corte por andar (55%) | 32,0% e 37,5% | regra: `Game.cs:51` (`regras_do_jogo.json`) | **dentro** (erro objetivo se falhasse) |
| Fim do golpe → IdleDual | maior diferença na cabeça, 5,6°; quadril 0,3 cm | medida (primeira versão da rodada 7) | medida |
| Velocidade angular máxima | ombro 1056 / 1198 °/s; cotovelo 1198 / 1101; punho 983 / 909 (esq. / dir.) | idem | medida |
| Contagem do registro | 2 dentro, 2 fora, 48 medidas sem referência, 1 artístico; sem nota | `VALIDACAO.md` | — |
| Antes da rodada 7 (para histórico) | lâmina passa pela horizontal descendo a 0,332 do clipe; segura de 0,42 a 0,68 com a ponta direita andando 6,14 cm | `Documentation/Reports/2026-12-09_duas_armas/cliente/medir_dual_903.txt` | medida antiga, outra definição |
| Avisos de corpo | nenhum nos 25 quadros (jogo e candidato) | `VALIDACAO.md` | medida |
| Mão no cabo | palma ao cabo 5,06 / 4,84 cm; 0 quadros fora | `VALIDACAO.md` | medida |
| Lâmina ao corpo, mínimo | 14,96 / 16,20 cm | `VALIDACAO.md` | medida |
| Janela do rastro (proposta) | 0,12–0,50: a direita fica quase parada em 40% da janela (amarelo) | `VALIDACAO.md`; padrão de `Game.Skills.cs:1001` | proposta (o jogo não liga rastro aqui) |
| Proporção no vídeo de referência | ~0,53 s no personagem filmado (velocidade de ataque alta); vale a proporção, não os segundos | `REFERENCIA_POSTURAS_E_GOLPES_BK.md` §0 | referência de olho |
| Antecipação legível, peso | — | só olho | artístico |

## 8. Ataque giratório

- **Clipe hoje:** `SkillSpin`, 28 quadros (0,933 s) (`movimentos.py:1454`); efeito `TwistingSlashVfx.cs`.

| Métrica | Valor | Fonte |
|---|---|---|
| Acerto | 0,32 (regra geral; só o `SkillRage` tem valor próprio) | `AnimationRules.cs:17,23` |
| Janela do rastro | 0,15–0,72 ("prepara aos 0,14 s, gira até ~0,69 s") | `Game.Skills.cs:992` |
| Fases, giro do tronco, velocidade | sem dado: a medir | — |

## 9. Ataque com espada de duas mãos

- **Finalidade:** espadão segurado com as duas mãos, lâmina em pé (aprovado em 2026-12-07, `REFERENCIA_POSTURAS_E_GOLPES_BK.md` §0).
- **Clipes hoje:** `Attack2H`, `Attack2H2`, 1,0 s (`movimentos.py:1475-1476`).

| Métrica | Valor | Fonte |
|---|---|---|
| Acerto, velocidade, corte | 0,32; 0,85–1,8×; 0,55 | regra (como o ataque leve) |
| Punho esquerdo | até 40,16° (passa do vermelho provisório de 40° num quadro) | `VALIDACAO.md` (904) |
| Ponta ao chão | mínimo 1,33 cm (amarelo provisório) | `VALIDACAO.md` |
| Proporção no vídeo | ~0,93 s no personagem filmado; vale a proporção | `REFERENCIA_POSTURAS_E_GOLPES_BK.md` §0 |
| Fases e o resto | sem dado: a medir | — |

## 10. Ataque com machado

- **Hoje:** sem clipe próprio; a postura de machado de uma mão é a da espada de uma mão e a de duas mãos é a do espadão, **por hipótese** (`REFERENCIA_POSTURAS_E_GOLPES_BK.md` §1).
- **Valores:** sem dado: a definir. Precisa: confirmar a postura (vídeo de referência ou o Diretor) e medir o ponto de contato da cabeça do machado (âncora diferente da ponta da lâmina).

## 11. Ataque com lança

- **Hoje:** sem clipe próprio; postura de haste é hipótese (`REFERENCIA_POSTURAS_E_GOLPES_BK.md` §1, "não aparecem" nos vídeos).
- **Valores:** sem dado: a definir. Precisa: referência confirmada; a métrica principal seria a estocada (trajetória reta da ponta: razão corda ÷ caminho perto de 1).

## 12. Ataque com arco

- **Hoje:** o Dark Knight não usa arco; a bancada só tem o `hero_knight.glb` (`Tools/Bancada/LEIA.md`, Limites). Projéteis de outras classes existem em `ClassSkillEffects.cs`.
- **Valores:** sem dado: a definir. Precisa: modelo e clipes da classe que atira; instante da soltura × instante do dano do servidor.

## 13. Conjuração de magia

- **Hoje:** `Cast`/`Cast2` são "ação" na regra (`AnimationRules.cs:30-31`), mas o gerador do Dark Knight não tem `Cast`; os buffs do DK usam `Buff`, 28 quadros (`movimentos.py:1456`).
- **Valores:** sem dado: a definir. Precisa: clipes da classe que conjura; instante em que a magia sai × regra.

## 14. Defesa

- **Hoje:** `SkillDefense`, 1,0 s (`movimentos.py:1465`); sem rastro (`StartSkillTrail` pula a guarda, `VALIDACAO.md`); "a defesa com o escudo de lado segue sem pose própria" (`game-feel-juice`).
- **Valores:** sem dado: a definir. Precisa: a pose de referência aprovada; tempo até a guarda fechar.

## 15. Esquiva

- **Hoje:** esquiva é estatística (Agilidade, taxa de defesa), sem animação (`Server/src/MuClassicEvolution.Server.Host/MonsterAttackResolver.cs:26`).
- **Valores:** sem dado. Criar um clipe de esquiva muda o que o jogador vê ao "errar" o golpe: decisão de design, não de animação.

## 16. Reação ao impacto

- **Hoje:** `Hit`, 22 quadros (0,733 s) (`movimentos.py:1447`); toca só se o herói está parado (`Game.cs:354`). Monstro: "tranco" que espera a arma (#126). Jogador atingido em PvP: só texto (`game-feel-juice`).
- **Valores:** sem dado: a definir. Precisa: instante do tranco × acerto do atacante; volta para o parado.

## 17. Morte

- **Hoje:** `Death`, 70 quadros (2,333 s) (`movimentos.py:1448`); a bancada não conta "pés flutuam" em Death (`contas.js`).
- **Valores:** sem dado: a definir. Precisa: pose final no chão sem atravessar o chão (sola, mãos, arma).
