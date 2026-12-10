# Bíblia de animação (primeira versão, 2026-12-10)

**Estado:** primeira versão, escrita a pedido do Diretor em 2026-12-10. **Nada aqui é regra aprovada.** O que já é regra mora nos documentos apontados na seção 1; este documento organiza os fundamentos, diz o que dá para medir e como, e marca o que só o olho do Diretor julga. Todo número novo é **provisório: espera o Diretor**. Fontes pelo código `[Pn]`, com endereço, data de acesso, limite e aplicabilidade em `LEIA.md` desta pasta.

**Revisão do mesmo dia:** §3 e §4 ajustados ao que a rodada 7 da bancada implementou (fases, trajetória, sincronia, continuidade, picos).

Contexto que muda a leitura de qualquer fonte de fora: câmera alta e inclinada, como no MU; herói pequeno na tela; golpes de cerca de 0,5 a 1,2 s, que o jogo acelera até 1,8×; estilo estilizado, "em pé, ereto e simples".

## 1. Regras que já existem (não reescritas aqui)

| Assunto | Onde está | O que diz, em uma linha |
|---|---|---|
| Pose e movimento como no MU, medir antes de mostrar | `.claude/skills/personagem-3d/SKILL.md` | ereto, sem guarda agachada; braços perto do corpo; arma para o chão (uma mão, escudo, duas armas); golpe segura a pose; corrida inclina; pé não desliza |
| Posturas e golpes por arma, com o que os vídeos confirmaram | `Documentation/Armas/REFERENCIA_POSTURAS_E_GOLPES_BK.md` §0 | espadão de duas mãos em pé (aprovado em 2026-12-07); proporção preparar : segurar : voltar, não os segundos do vídeo |
| Andar, correr e o embalo | `Documentation/Movimento/ANDAR_E_CORRER.md`; DEC-182 | 2,2 m/s andando, 4,5 m/s correndo (#124); corre depois de 0,8 s fora da cidade |
| Instante do acerto, velocidade do golpe | `Server/src/MuClassicEvolution.Server.Persistence/AnimationRules.cs:17,23,27` | acerto a 32% do clipe (Golpe Furioso 0,50 s de 1,2 s); golpe entre 0,85× e 1,8× |
| Ponto em que andar corta o golpe | `Client/Scripts/Game.cs:51` | 55% do clipe |
| O gerador dos clipes e os scripts de medida | `Tools/Blender/heroi/` (`movimentos.py`, `rig.py`, `medir.py`, `medir2.py`, `bracos.py`, `medir_armas.py`) | punho até 24° (`rig.py` WRIST_LIMIT); cotovelo 5–150° (`bracos.py` LIMITS) |
| Sensação do golpe | `.claude/skills/game-feel-juice/` | ver `COMBAT_FEEL_BIBLE.md` |
| O que a bancada mede hoje | `Tools/Bancada/LEIA.md`, `VALIDACAO.md` | ver `VALIDATION_RULES.md` |

## 2. Fundamentos de animação de jogo que se aplicam aqui

- **A troca central é resposta × peso.** O jogador quer resposta imediata; o animador quer peso. Ela aparece na antecipação, na entrada e saída lentas e no tempo [P5]. No projeto essa troca já foi decidida em parte: o gesto toca no clique e o dano sai no quadro do acerto (#126; `game-feel-juice`).
- **Antecipação curta para o jogador, longa para o adversário controlado pelo jogo.** Antecipação longa demais "tira a agência do jogador"; a do inimigo precisa ser legível para dar tempo de reagir [P5]. No MU o combate é de clique em alvo, sem esquiva de reflexo: a antecipação serve mais à leitura e ao peso do que à reação (Hipótese de aplicação).
- **O que vem depois do golpe é mais barato que o que vem antes.** Continuação e acomodação não atrasam a entrada, desde que o motor deixe o jogador retomar o controle num quadro marcado [P5]. No projeto esse quadro é o corte de 55% (`Game.cs:51`).
- **Cancelamento** é terminar um clipe começando outro, em janelas antes ou depois do acerto [P8]. O projeto só tem o corte pós-acerto por andar (55%) e o golpe seguinte que corta a recuperação (`AnimationRules.cs:25-27`).
- **Três tempos do golpe:** antecipação, ataque (golpe) e recuperação [P7][P8]; jogos de luta publicam preparação, quadros ativos e recuperação (fonte F5 da `game-feel-juice`). Delimitação no clipe: seção 4.
- **Corpo:** em jogo, o "desenho sólido" vira domínio de mecânica do corpo: centro de massa, equilíbrio, cadeia de reação pelo membro e pela coluna [P5].

## 3. Os 12 princípios: o que é medida e o que é olho

Os 12 princípios vêm de *The Illusion of Life* (Thomas e Johnston, 1981, livro, não consultado diretamente [P4]); Lasseter (1987) mostrou como valem na animação 3D [P2, não consultado diretamente; resumo em P3]; a leitura para jogos é de Cooper [P5]. Lista e definições conferidas em [P1][P3][P5].

**Classe:** **A** = avaliável automaticamente (a bancada dá o veredito técnico contra uma tolerância); **P** = parcialmente (a bancada mede, o julgamento é humano ou depende de referência que não existe); **R** = só revisão artística.

"Ponta" = ponta da lâmina (âncora `arma/ponta` de `pagina/ancoras.js`). "Amostra" = passo de 1/120 s do clipe (o `PASSO` de `pagina/rastro.js`), entre as chaves de 30 quadros/s.

| # | Princípio | Classe | Métrica proposta | Como calcular com o que a bancada mede ou pode medir | O que a métrica NÃO prova |
|---|---|---|---|---|---|
| 1 | Comprimir e esticar | R | — (só a medida de defeito: deformação das arestas, `pagina/esqueleto.js`) | Muitos motores não escalam ossos [P5]; no herói o "esticar" é pose. A deformação mede pele que estica por erro de peso, não o princípio | Que o golpe tem elasticidade ou peso |
| 2 | Antecipação | P | (a) duração da antecipação em s, a 0,85×, 1× e 1,8×; (b) fração do clipe; (c) contra-movimento: quanto a ponta recua no sentido oposto ao do golpe antes de cortar | (a)(b) início da execução pela seção 4; dividir pela velocidade (`AnimationRules.ActionSpeed`). (c) projetar a velocidade da ponta na direção média da execução; somar o deslocamento negativo antes dela (cm) | Que a antecipação "lê" pela câmera do jogo, nem que pesa |
| 3 | Encenação | R | auxiliar, futura: área do herói e do golpe na tela pela câmera do jogo | Exige captura pela câmera do jogo (E3/E4 do plano); a bancada já tem a câmera do jogo, mas não conta pixels | Clareza de leitura; isso é olho e playtest |
| 4 | Direto × pose a pose | R (não se aplica como medida) | — | É método de trabalho; o resultado não guarda como foi feito. O gerador trabalha por poses-chave (`movimentos.py`, `clip_keys`) | — |
| 5 | Continuação e ação sobreposta | P | (a) ordem e atraso dos picos de velocidade ombro → cotovelo → punho → ponta; (b) "segura a pose": quanto a ponta anda na janela de segurar | (a) velocidade de cada junta por diferença finita entre amostras; instante do pico; atraso em ms entre vizinhos. (b) já medido fora da bancada: AttackDual, ponta direita anda 6,14 cm de 0,42 a 0,68 do clipe (`Documentation/Reports/2026-12-09_duas_armas/cliente/medir_dual_903.txt`) | Que a sobreposição é natural ou bonita |
| 6 | Entrada e saída lentas | P | perfil de velocidade da ponta e das mãos perto de cada pose-chave: razão entre a velocidade média nos 10% iniciais (e finais) de cada fase e o pico da fase; trechos de velocidade constante | velocidade da ponta já é calculada no diagnóstico do rastro (`pagina/rastro.js`); falta guardar a curva e cortar por fase | Quanto de "amortecer" o estilo quer (estilo MU: golpe seco, pose segurada) |
| 7 | Arcos | P | (a) razão corda ÷ comprimento do caminho da ponta na execução (1 = reta); (b) quebras: ângulo entre velocidades em amostras vizinhas acima de uma tolerância; (c) curvatura média | posição da ponta por amostra (`pagina/ancoras.js`); contas de geometria; ver `VALIDATION_RULES.md` §3 | Que o arco é o arco certo para o golpe; quebra proposital existe [P5] |
| 8 | Ação secundária | R | auxiliar: amplitude de cabeça, tronco e braço livre durante o golpe | ângulos já medidos pelos scripts (`medir.py` tronco, olhar) | Que a ação secundária ajuda e não distrai |
| 9 | Tempo (timing) | A (conformidade) + R (escolha) | (a) acerto no instante da regra (32%, ou o do clipe); (b) duração de cada fase em quadros e em s nas velocidades mín. e máx.; (c) o corte (55%) cai depois do fim da execução | (a) já é regra na composição (`eventos.acerto`); (b)(c) seção 4 | Que o tempo escolhido é o certo; isso é do Diretor |
| 10 | Exagero | R | — | Cooper pede exagero consistente no projeto todo, cuidado do líder de animação [P5] | — |
| 11 | Desenho sólido → mecânica do corpo | P | (a) limites articulares; (b) joelho para a frente, pé no chão, mão no cabo (já existem); (c) equilíbrio aproximado: projeção do centro de massa dentro do apoio | (b) `pagina/contas.js`; (a)(c) ainda não existem (`VALIDATION_RULES.md` §3) | Que a pose "tem peso" ou parece viva |
| 12 | Apelo | R | — | Em jogo é "crível e legível", não "simpático"; silhueta clara [P5] | — |

**O que já virou medida na bancada (rodada 7, 2026-12-10):** tempo (linha 9: acerto e fim da execução contra o corte, regra lida do `Game.cs`; duração das fases), antecipação (linha 2, itens a e b; o contra-movimento ainda não), continuação (linha 5, só a pose segurada; a ordem dos picos ombro → ponta ainda não), arcos (linha 7, só o caminho e a trajetória desenhada; razão corda ÷ caminho e quebras ainda não), e, fora dos 12, os picos e a mudança brusca de velocidade angular e a continuidade com o parado. Detalhe em `VALIDATION_RULES.md` §1.7. Nenhuma tem valor esperado aprovado: sem esperado com fonte, a bancada as devolve na classe "medida" (`QUALITY_STANDARDS.md`).

**Fora dos 12, próprios de jogo e medíveis:** continuidade do laço (clipes que repetem), transição entre clipes, deslize do pé, movimento da raiz. Estão em `VALIDATION_RULES.md` (o que existe e o que falta).

**Resumo da matriz:** A = 1 (tempo, só na parte de conformidade com a regra); P = 5 (antecipação, continuação e sobreposição, entrada e saída lentas, arcos, mecânica do corpo); R = 6 (comprimir e esticar, encenação, pose a pose, ação secundária, exagero, apelo; pose a pose nem é medida). Nenhum princípio inteiro é aprovado por máquina: até o "A" só confere a regra do jogo, não se o tempo é bom.

## 4. Fases do golpe e como delimitá-las num clipe

**Definições** (de [P5][P7][P8] e da `game-feel-juice`, adaptadas ao projeto):

| Fase | O que é | Como achar no clipe (proposta) |
|---|---|---|
| Antecipação | do começo do clipe ao início da execução; inclui o contra-movimento | `[0, t_ini)` |
| Execução | a lâmina corta | por arma: o trecho contínuo com velocidade da ponta ≥ α × o pico **daquela arma no clipe** que **contém o acerto**; se nenhum contém, o que termina mais perto antes dele. **α proposto: 0,25; provisório, configurável** |
| Acerto (impacto) | um instante, não um trecho, e não fecha fase | `t_a` = regra (`ImpactFractionOf`), nunca medido do clipe: é o servidor quem manda |
| Recuperação | do fim da execução ao fim do clipe | `(t_fim, T]`; antecipação + execução + recuperação = T |
| — segurar | parte da recuperação em que as pontas quase não andam | maior trecho com **todas** as pontas abaixo de β (**β absoluto em m/s, do perfil; proposto 1,5 m/s, o mesmo `ponta_lenta` de `LIMITES_EFEITO`; provisório**) por ≥ 2 quadros; sem perfil, não é medido |
| — voltar | o resto | — |
| Corte | onde andar interrompe | 55% (`Game.cs:51`); conferir que o acerto e `t_fim` ficam ≤ corte |

**Duas armas:** cada lâmina tem a sua execução; a do golpe é a união das duas (do primeiro início ao último fim).

**Sem fases** (e a bancada diz por quê): sem arma; sem acerto (não é golpe); ponta parada; ou nenhuma arma com trecho que contenha o acerto ou termine antes dele.

**Implementado na rodada 7 da bancada** (`Tools/Bancada/pagina/golpe.js`, `fases`; `Tools/Bancada/LEIA.md`, "Medidas do golpe"). A implementação segue esta seção; onde ela foi além, o texto acima já foi ajustado a ela (o α relativo ao pico de cada arma, a regra "termina antes" quando nenhum trecho contém o acerto, β absoluto e só pelo perfil). Amostragem: passo fixo de cerca de 1/120 s (97 instantes no AttackDual); o pico de velocidade sai até ~2% abaixo do real (1,7% no AttackDual), bom para comparar versões, não como valor físico exato. **α, β e o mínimo de 2 quadros continuam proposta**, no perfil `Tools/Bancada/perfis/ataque_duplo.json`, com `provisorio: true`.

**Medido hoje** (herói do jogo; α 0,25; ms a 1×; ±1 amostra de 8,3 ms; `Tools/Bancada/VALIDACAO.md`, correções do QA na rodada 7):

| Clipe (armas) | Antecipação | Execução do golpe | Por arma | Recuperação | Pose segurada |
|---|---|---|---|---|---|
| AttackDual (903 + 903) | 200 ms (0–25,0%) | 100 ms (25,0–37,5%) | dir. 25,0–36,5%; esq. 26,0–37,5% | 500 ms | 192 ms (45,8–69,8%) |
| Attack (903) | 175 ms | 125 ms (21,9–37,5%) | – | 500 ms | não medida (sem perfil) |
| Attack2H (904) | 267 ms | 92 ms (26,7–35,8%) | – | 642 ms | não medida (sem perfil) |
| AttackDual2 (903 + 903) | 167 ms | 125 ms (20,8–36,5%) | dir. 20,8–33,3%; esq. 30,2–36,5% | 508 ms | 250 ms (38,5–69,8%) |

Nos quatro, a execução de cada arma contém o acerto (32%) e termina antes do corte de 55%. A leitura feita antes da implementação, pelas medidas soltas da rodada 5 e de `medir_dual_903.txt` (antecipação ≈ 0–22%, execução ≈ 22–38%, segurar 42–68%), ficou substituída por esta tabela. Valores e perfil em `MOTION_PROFILES.md` (Ataque duplo).

**O que a delimitação não prova:** que as proporções são as do MU (só o vídeo, a olho, compara; `REFERENCE_LIBRARY.md`), nem que o golpe pesa.

## 5. Amplitude articular: referência humana, não regra

Valores médios de adultos de 20 a 44 anos, medidos com goniômetro em 674 pessoas sem doença articular (estudo do CDC, Soucie e outros, 2011 [P15]):

| Movimento | Mulheres | Homens | Fonte | Como a bancada mede hoje |
|---|---|---|---|---|
| Flexão do cotovelo | 150,0° | 144,6° | [P15] | `cotovelo_` (bracos.py), amarelo > 150° |
| Extensão do cotovelo | 4,7° | 0,8° | [P15] | vermelho < 0° (dobra ao contrário) |
| Flexão do joelho | 141,9° | 137,7° | [P15] | marcha: dobra 0–120° medida no Run |
| Extensão do joelho | 1,6° | 1,0° | [P15] | joelho para a frente (cm), não ângulo |
| Flexão do quadril | 133,8° | 130,4° | [P15] | não medido |
| Extensão do quadril | 18,1° | 17,4° | [P15] | não medido |
| Dorsiflexão / flexão plantar do tornozelo | 13,8° / 62,1° | 12,7° / 54,6° | [P15] | não medido |
| Punho | — | — | [P15] não traz punho; [P16] só pelo trecho da busca | `punho_` = ângulo total antebraço × mão; regra do gerador 24° |

**Limites:** amplitude passiva máxima de gente comum, não pose bonita nem pose de luta; o personagem é estilizado. Serve de teto físico ("passou disso, é defeito de rig"), nunca de alvo. A medida da bancada (`punho_`, ângulo total) não é o mesmo eixo do goniômetro (flexão, extensão, desvio separados). A tolerância por junta fica configurável (`VALIDATION_RULES.md` §3).

## 6. Vídeo de referência e 3D

- **Regra:** de vídeo de jogo não se extrai pose, quadro, tempo nem esqueleto; só se olha (`CLAUDE.md`, linha "Arte 100% própria"; `REFERENCIA_POSTURAS_E_GOLPES_BK.md` §0; `Tools/Bancada/LEIA.md`, "O que o painel NÃO faz").
- **Fato técnico:** reconstruir a pose 3D a partir de uma câmera só é um problema mal posto: poses 3D diferentes projetam a mesma pose 2D; a ambiguidade de profundidade é o principal desafio, e a oclusão parcial piora [P18]. Os vídeos do projeto, ainda por cima, são de celular filmando o monitor (`Tools/Bancada/LEIA.md`, Limites). Conclusão: mesmo onde fosse permitido, vídeo comum não dá ângulo de junta confiável.
- **O que se aproveita:** proporção entre fases (preparar : acertar : segurar : voltar), lado e direção do golpe, descritos em texto.

## 7. Áreas para a próxima leva (achados curtos)

| Área | O que achei nesta leva | Marca |
|---|---|---|
| Animação de personagem | o excerto de Cooper [P5] cobre a leitura de jogo dos 12 princípios; o livro inteiro (2ª ed., 2021, com capítulo de "cinco fundamentos" e de motion matching) não foi lido [P6] | a aprofundar na próxima leva |
| Animação técnica | importação no Godot assa as curvas a 30 q/s com interpolação linear e "não costuma valer a pena passar de 30" [P32]; isso explica a nota 2 de `Reports/2026-12-09_caminhada/MEDIDAS.md` (gravar a 60 não resolve) | a aprofundar na próxima leva |
| Rigging | glTF guarda até 4 juntas por vértice em `JOINTS_0`/`WEIGHTS_0` (tutorial da Khronos, visto pelo trecho [P38]); a bancada já confere pesos por lado e descanso × ligação | a aprofundar na próxima leva |
| Biomecânica aplicada | marcha em `MOTION_PROFILES.md` (Walk, Run) com [P9][P10][P12][P13]; amplitude na seção 5 | marcha e amplitude: feito; equilíbrio e tabela de massas por segmento: a aprofundar |
| Mistura de animações | Godot: `AnimationPlayer` mistura por tempo fixo ou por par de clipes; `AnimationTree` interpola as transformações dos ossos e trata faixa ausente como a pose de descanso [P30][P31] (detalhe em `GODOT_COMPATIBILITY.md`). Motion matching (Clavet, GDC 2016) só pela ficha [P36] | a aprofundar na próxima leva |
| Análise de movimento | suavidade: SPARC é recomendado sobre o jerk adimensional, independe da duração e é mais robusto a ruído; em movimento rítmico, medir por segmento [P17]. A bancada implementou por ora a "mudança brusca" mais simples (maior variação da velocidade angular entre quadros), não o SPARC | a aprofundar na próxima leva (decidir se SPARC substitui ou acompanha) |
| Animação procedural | Rosen (GDC 2014): poucas poses-chave com camadas procedurais [P37, só a ficha]; o gerador do projeto já é procedural por poses (`movimentos.py`) | a aprofundar na próxima leva |
