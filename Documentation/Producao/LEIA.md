# Produção: referências técnicas e artísticas (LEIA)

Pasta criada em 2026-12-10, a pedido do Diretor: referências para seguir ao criar cada animação, efeito e habilidade, com princípios transformados em métricas, perfis de movimento, padrões de qualidade e um ciclo de melhoria controlado, "preservando minha aprovação artística final". **Primeira versão. Nada aqui é regra aprovada; todo número novo espera o Diretor.** A ferramenta que aplica isto é a Bancada de Animação (`Tools/Bancada/`, plano aprovado em #204: `Documentation/Reports/2026-12-10_bancada_expansao/PLANO.md`).

**Revisão do mesmo dia (2026-12-10):** os documentos foram alinhados ao que a bancada passou a fazer nas rodadas 6 (alvo e rajada, Entrega 2, #205) e 7 (medidas do golpe, perfis e referências, #206). Onde a implementação difere do texto, o texto segue a implementação e diz o que ficou proposta.

## Índice

| Documento | O que tem | Estado |
|---|---|---|
| `ANIMATION_BIBLE.md` | fundamentos de animação de jogo; matriz dos 12 princípios (automático / parcial / só olho, com métrica e o que ela não prova); fases do golpe; amplitude articular; vídeo × 3D | primeira versão |
| `VFX_BIBLE.md` | o que o jogo já tem em efeitos; princípios de efeito em tempo real; categorias; o que se mede e o que é olho | primeira versão |
| `COMBAT_FEEL_BIBLE.md` | aponta a skill `game-feel-juice` e acrescenta só as verificações para a bancada; o servidor manda no acerto | primeira versão |
| `MOTION_PROFILES.md` | 17 perfis; Idle, Walk, Run e Ataque duplo com valores medidos e fonte; os outros com "sem dado" e o que medir | primeira versão; valores provisórios |
| `QUALITY_STANDARDS.md` | o registro de cada avaliação; erro objetivo × aviso técnico × avaliação artística; regra da pontuação; estados separados | proposta |
| `VALIDATION_RULES.md` | inventário do que a bancada verifica hoje (lido do código) e das verificações que faltam, com cálculo e dificuldade | inventário de 2026-12-10 |
| `REFERENCE_LIBRARY.md` | o que existe de referência e a estrutura proposta do catálogo, com as regras de vídeo e de licença | proposta |
| `AI_PRODUCTION_PIPELINE.md` | os 16 passos do ciclo, ferramenta de cada um, travas e onde para para o Diretor | proposta (limite de 3 iterações) |
| `GODOT_COMPATIBILITY.md` | composição → Godot, diferenças conhecidas, fatos da documentação oficial 4.7, conferência da E4 | levantamento |
| `PRODUCT_EVOLUTION.md` | a bancada como possível produto: inventário de acoplamento (núcleo × jogo), regras baratas para código novo, o que não fazer agora, interfaces para API/MCP, Skills, riscos, licenças, critérios de viabilidade | **hipótese estratégica** (#207), não decisão de implementação |
| `WORKFLOW_TEMPLATE.md` | modelo de workflow com os doze campos do Diretor, workflows candidatos com o estado real, um exemplo em rascunho | modelo; nenhum workflow aprovado |
| `PRODUCTION_LOG.md` | registro de validação prática: campos, como medir, entradas com os dados reais | começa em 2026-12-10 |

## O que foi pesquisado e o que não foi

| Área pedida | Nesta leva |
|---|---|
| 12 princípios e sua tradução em medida | feito (`ANIMATION_BIBLE.md` §3) |
| Fases e tempos de golpe corpo a corpo | feito, sem número universal (§4); números de fora em `COMBAT_FEEL_BIBLE.md` §4, com limite |
| Marcha (joelho, cadência, fases) e amplitude articular | feito para andar; corrida só parcial (fontes de corrida não abriram); amplitude pelo estudo do CDC |
| Sensação de impacto | feito, apontando a `game-feel-juice` |
| Tempo e legibilidade de efeitos | feito (`VFX_BIBLE.md` §2) |
| Partículas e desempenho no Godot | feito, na documentação 4.7 |
| Animação técnica, de personagem, rigging, mistura, análise de movimento, procedural | seção curta "a aprofundar na próxima leva" (`ANIMATION_BIBLE.md` §7) |
| Arte técnica, otimização gráfica | seção curta "a aprofundar" (`VFX_BIBLE.md` §5) |
| Velocidade da ponta de espada em gente | procurado; nenhuma medida confiável aberta: sem dado |
| Tabela de massas por segmento (para equilíbrio) | não pesquisado |

## Fontes

Acesso de todas: 2026-12-10. **Leitura:** "lida" = página aberta e lida nesta pesquisa; "parcial" = aberta, lida só uma parte; "trecho" = vista só pelo resumo da busca (não sustenta regra sozinha, nenhum número dela vira limite); "não consultada" = citada por outra fonte ou só a ficha. Nenhum arquivo foi baixado (PDF, vídeo, modelo).

| Nº | Título | Autor / organização | Endereço | Leitura | Limite | Aplicabilidade |
|---|---|---|---|---|---|---|
| P1 | Twelve basic principles of animation | Wikipedia | https://en.wikipedia.org/wiki/Twelve_basic_principles_of_animation | lida | enciclopédia, resumo de segunda mão | lista e definições dos 12 |
| P2 | Principles of traditional animation applied to 3D computer animation (SIGGRAPH '87, Computer Graphics 21(4), p. 35-44) | John Lasseter | https://history.siggraph.org/?p=116057 (ficha) | não consultada (só a ficha e o resumo da busca) | — | citada como origem; nenhum número |
| P3 | Principles of Traditional Animation Applied to 3D Computer Animation (HyperGraph) | G. Scott Owen, ACM SIGGRAPH Education, 1999 | https://education.siggraph.org/static/HyperGraph/animation/character_animation/principles/prin_trad_anim.htm | lida | definições de uma linha, sem número | definições |
| P4 | The Illusion of Life: Disney Animation (1981) | Frank Thomas, Ollie Johnston | livro | não consultada | — | origem dos 12 |
| P5 | The 12 principles of animation in video games (excerto do cap. 3 de *Game Anim*, CRC Press) | Jonathan Cooper; Game Developer, 13/05/2019 | https://www.gamedeveloper.com/production/the-12-principles-of-animation-in-video-games | lida | um capítulo; opinião de profissional | troca resposta × peso; leitura de jogo de cada princípio |
| P6 | Game Anim: Video Game Animation Explained, 2ª ed. (2021) | Jonathan Cooper, CRC Press | https://www.routledge.com/Game-Anim-Video-Game-Animation-Explained/Cooper/p/book/9780367707651 | não consultada (página da editora) | — | a aprofundar |
| P7 | Anatomy of an Enemy Attack in Dark Souls 3 | Jerry Zhang (blog), Game Developer, 31/05/2022 | https://www.gamedeveloper.com/game-platforms/anatomy-of-an-enemy-attack-in-dark-souls-3 | lida | blog; jogo de reflexo; números humanos citados de segunda mão | fraca: só leitura de antecipação |
| P8 | Combat Canceled: God of War & Action Game Design | Eric Williams, Game Developer, 15/02/2008 | https://www.gamedeveloper.com/game-platforms/combat-canceled-i-god-of-war-i-action-game-design | lida | jogo de ação de console; exemplo hipotético de 60 quadros | conceito de cancelamento |
| P9 | Biomechanics of Normal Gait | Kim, Gallagher, Speckman; PM&R KnowledgeNow (AAPM&R), 2020, atualizada em 2025 | https://now.aapmr.org/biomechanics-normal-gait/ | lida | adultos, andar normal; sem cadência nem corrida | fases, ~60% de apoio, joelho ~15° na resposta à carga |
| P10 | Lower-limb walking pattern | Wikipedia (números de Neumann, *Kinesiology of the Musculoskeletal System*, 2010) | https://en.wikipedia.org/wiki/Lower-limb_walking_pattern | lida | enciclopédia | joelho 10-15° a ~15%; ~60° no balanço |
| P11 | Gait Analysis: Normal and Pathological Function, 2ª ed. (2010) | Perry, Burnfield | livro | não consultada (citada por P9) | — | — |
| P12 | How fast is fast enough? Walking cadence (steps/min) as a practical estimate of intensity in adults | Tudor-Locke e outros, Br J Sports Med 2018;52(12):776-788 | https://pmc.ncbi.nlm.nih.gov/articles/PMC6029645 | parcial | foco em intensidade, não em norma de cadência | faixas de cadência (100-119 rápida; 124 ± 8 no próprio ritmo rápido) |
| P13 | Biomechanics of walking, running, and sprinting | Mann, Hagy, Am J Sports Med, 1980 | https://pubmed.ncbi.nlm.nih.gov/7416353/ | trecho | não aberta (PubMed pediu cookies) | apoio 62% → 31% → 22%: só referência |
| P14 | The biomechanics of running | Novacheck, Gait & Posture, 1998 | https://pubmed.ncbi.nlm.nih.gov/10200378/ | não consultada (não abriu) | — | nenhum número usado |
| P15 | Normal Joint Range of Motion Study (Soucie e outros, Haemophilia 2011) | CDC, NCBDDD; revisada em 28/04/2023 | https://archive.cdc.gov/www_cdc_gov/ncbddd/jointrom/index.html | lida | amplitude passiva, goniômetro, sem punho | teto físico por junta |
| P16 | Functional ranges of motion of the wrist joint (Mayo Clinic) | Ryu e outros (1991) | https://mayoclinic.elsevierpure.com/en/publications/functional-ranges-of-motion-of-the-wrist-joint/ | trecho | não aberta | nenhum número usado |
| P17 | On the analysis of movement smoothness | Balasubramanian, Melendez-Calderon, Roby-Brami, Burdet; J NeuroEng Rehabil 2015;12:112 | https://pmc.ncbi.nlm.nih.gov/articles/PMC4674971/ | lida | movimento humano de alcance; sem taxa de amostragem | escolha da medida de suavidade (SPARC) |
| P18 | Deep Learning-Based Human Pose Estimation: A Survey (arXiv 2012.13392v5) | Zheng e outros, 2023 | https://arxiv.org/html/2012.13392v5 | parcial | revisão de métodos, não de vídeo filmado de tela | vídeo de uma câmera não dá 3D confiável |
| P19 | Clarity in League | Riot Games, 12/03/2021 | https://www.leagueoflegends.com/en-us/news/dev/clarity-in-league/ | lida | MOBA de câmera alta | hierarquia, área honesta, silhueta, direção |
| P20 | VFX Staples: Shape, Color and Motion | Stefan Jevremović, entrevista por Kirill Tokarev; 80.lv, 17/01/2018 | https://80.lv/articles/vfx-staples-shape-color-and-motion/ | lida | um artista, Unity | entrada, clímax, dissipação |
| P21 | The Soul of Effects: What is Timing in VFX? | VFX Apprentice, 20/08/2025 | https://www.vfxapprentice.com/blog/the-soul-of-effects-what-is-timing-in-vfx | lida | escola comercial; sem autor | sincronia com o dano; ritmo |
| P22 | VFX as game design tools: the ludology of VFX in God of War Ragnarök and Halo Infinite | Antonio Gil Herrera, Game Developer, 21/10/2024 | https://gamedeveloper.com/design/vfx-as-game-design-tools-the-ludology-of-vfx-in-god-of-war-ragnarok-and-halo-infinite | lida | análise de dois jogos | forma, cor, tempo, escala, contraste |
| P23 | Thoughts on Hitstop (coluna Famitsu vol. 490, tradução) | Masahiro Sakurai; tradução Source Gaming, 2015 | https://sourcegaming.info/2015/11/11/thoughts-on-hitstop-sakurais-famitsu-column-vol-490-1/ | lida | tradução de fã; jogo de luta | pausa de impacto (sem número de quadros) |
| P24 | Math for Game Programmers: Juicing Your Cameras With Math (GDC 2016) | Squirrel Eiserloh | https://gdcvault.com/play/1023146/Math-for-Game-Programmers-Juicing | não consultada (ficha e relatos de terceiros) | — | ideia de "trauma"; nenhum número |
| P25 | Particle systems (3D) | Godot Engine, documentação 4.7 | https://docs.godotengine.org/en/stable/tutorials/3d/particles/index.html | lida | — | CPU × GPU |
| P26 | CPUParticles3D | Godot Engine, documentação 4.7 | https://docs.godotengine.org/en/stable/classes/class_cpuparticles3d.html | lida | — | propriedades |
| P27 | GPUParticles3D | Godot Engine, documentação 4.7 | https://docs.godotengine.org/en/stable/classes/class_gpuparticles3d.html | lida | — | custo, rastro, `amount_ratio` |
| P28 | 3D Particle trails | Godot Engine, documentação 4.7 | https://docs.godotengine.org/en/stable/tutorials/3d/particles/trails.html | lida | — | rastro só em Forward+ e Mobile |
| P29 | ImmediateMesh; Using ImmediateMesh | Godot Engine, documentação 4.7 | https://docs.godotengine.org/en/stable/classes/class_immediatemesh.html e https://docs.godotengine.org/en/stable/tutorials/3d/procedural_geometry/immediatemesh.html | lida | — | rastro da lâmina |
| P30 | Using AnimationTree | Godot Engine, documentação 4.7 | https://docs.godotengine.org/en/stable/tutorials/animation/animation_tree.html | lida | — | mistura e raiz |
| P31 | AnimationPlayer | Godot Engine, documentação 4.7 | https://docs.godotengine.org/en/stable/classes/class_animationplayer.html | lida | — | tempo de mistura |
| P32 | Import configuration (3D scenes) | Godot Engine, documentação 4.7 | https://docs.godotengine.org/en/stable/tutorials/assets_pipeline/importing_3d_scenes/import_configuration.html | lida | — | FPS de importação |
| P33 | General optimization tips | Godot Engine, documentação 4.7 | https://docs.godotengine.org/en/stable/tutorials/performance/general_optimization.html | lida | — | medir antes |
| P34 | GPU optimization | Godot Engine, documentação 4.7 | https://docs.godotengine.org/en/stable/tutorials/performance/gpu_optimization.html | lida | — | transparência, sobreposição |
| P35 | Optimization using MultiMeshes | Godot Engine (a página avisa que não foi atualizada para a 4.7) | https://docs.godotengine.org/en/stable/tutorials/performance/using_multimesh.html | lida | pode estar desatualizada | MultiMesh |
| P36 | Motion Matching and The Road to Next-Gen Animation (GDC 2016) | Simon Clavet, Ubisoft Montreal | https://www.gdcvault.com/play/1022985/Motion-Matching-and-The-Road | não consultada (ficha) | — | a aprofundar |
| P37 | Animation Bootcamp: An Indie Approach to Procedural Animation (GDC 2014) | David Rosen | https://gdcvault.com/play/1020583 | não consultada (ficha) | — | a aprofundar |
| P38 | glTF Tutorial: Skins | Khronos Group | https://github.khronos.org/glTF-Tutorials/gltfTutorial/gltfTutorial_020_Skins.html | trecho | não aberta | 4 juntas por vértice |

**Não abriram:** Physio-pedia (403), PubMed (pediu cookies), páginas em PDF (não abertas por regra). As fontes F1–F8 da `game-feel-juice` continuam valendo e estão em `.claude/skills/game-feel-juice/references/fundamentos.md` §9.

## Decisões que esperam o Diretor

1. Os limites provisórios da bancada (corpo, marcha, malha, efeito) e todos os valores dos perfis (`Tools/Bancada/perfis/ataque_duplo.json` e os que vierem). Nenhum foi aprovado (#206).
2. Um alvo só para cada medida de marcha (hoje há dois: `contas.js` e o relatório da caminhada; ver `MOTION_PROFILES.md` §2).
3. Que um vermelho com limite provisório conte como aviso técnico, não como erro objetivo (`QUALITY_STANDARDS.md` §2). Nas medidas do golpe a bancada já faz assim; nos avisos de corpo, marcha e efeito, não.
4. O limite de 3 iterações e os pontos de parada do ciclo (`AI_PRODUCTION_PIPELINE.md`).
5. α = 0,25, β = 1,5 m/s e o mínimo de 2 quadros para delimitar as fases do golpe (`ANIMATION_BIBLE.md` §4). Implementados como proposta no perfil.
6. **Alcance dos golpes: #209, APROVADA em 2026-12-10 (alternativa A, por enquanto; "Sim, A por enquanto")** (`Documentation/DECISIONS.md`, "Decisões Propostas", registro do Game Director). A rodada 8 mediu contra os monstros de Lorencia com duas contagens (cápsula do clique e corpo da malha; `Tools/Bancada/VALIDACAO.md`, rodada 8); o texto abaixo é o achado original da rodada 7. **Achado da rodada 7:** Com o alvo a 2,0 m (o ponto em que o herói para de perseguir) e raio 0,30, só o `SkillImpale2H` encosta a lâmina no alvo (−0,19 m); com raio 0,50, quatro encostam (`SkillThrust`, `SkillSlash2H`, `SkillImpale2H`, `Attack2H2`); a 2,4 m, nenhum. No AttackDual a lâmina passa a 0,35 m (direita) e 0,96 m (esquerda) do alvo no acerto. Depende do raio do monstro (proposta), das armas 903/904, da altura 1,8 e do herói parado e de frente; golpes de giro e de área não são feitos para acertar um ponto à frente. Alternativas: (a) aproximar o herói antes do golpe (mudar o ponto de parada; regra de jogo); (b) alongar o alcance dos golpes (mudar animação); (c) aceitar que o ataque "não encosta" no MU e medir só a leitura pela câmera; (d) adiar até haver raio real dos monstros. **Recomendação da documentação:** (d) primeiro, medir o raio dos monstros de Lorencia, depois escolher entre (a) e (c). Recomendação não é aprovação.

## Divergências da primeira versão: como ficaram

| # | Divergência relatada | Como ficou (rodada 7, 2026-12-10) |
|---|---|---|
| 1 | Valores de marcha "gente" sem fonte escrita | **Tratada:** os sem fonte passaram a "proposta da bancada (sem fonte)" em `contas.js` e no LEIA da bancada; só três têm fonte ([P9][P10]). Nenhum número mudou |
| 3 | "Vermelho = defeito que o Diretor já reprovou", com vários vermelhos provisórios | **Tratada no texto:** o comentário de `contas.js` diz agora "aviso mais forte" e lista os provisórios. A troca de classe (item 3 acima) continua decisão |
| 4 | O LEIA da bancada sem os limites da rodada 6 e sem a tabela composição → Godot | **Tratada:** o LEIA da bancada tem os dois (`GODOT_COMPATIBILITY.md` §1 resume a tabela) |

## Pendências (sem dono escolhido)

- **Dois alvos de marcha** (divergência 2): `contas.js` e o relatório da caminhada dão valores diferentes para a mesma medida. Decisão do Diretor (item 2).
- **Comentário Mixamo** (divergência 5): o comentário em `Client/Scripts/Game.cs` (acima de `RunAnimationSpeed`) diz que a corrida "do Mixamo" cobre ~3,5 m/s e o andar ~1,75 m/s, valores de `AnimationRules.RunClipSpeed`/`WalkClipSpeed` (`Server/src/MuClassicEvolution.Server.Persistence/AnimationRules.cs`). O gerador atual faz os clipes a 2,2 e 4,5 m/s (`Tools/Blender/heroi/movimentos.py`, `WALK_CLIP_SPEED, RUN_CLIP_SPEED`, de `MovementRules`) e o jogo lê a velocidade do próprio modelo (`ClipSpeedsOf`). Falta conferir se 3,5/1,75 ainda é usado como reserva; correção de comentário (e talvez de constante) para o agente de código.
- **Duas definições de "pé no chão"** (divergência 6): o gerador usa 55% de apoio e a bancada mede 60–61%. Falta escrever qual vale e para quê.
- **Da Entrega 4 (#210):** **#211 APROVADA e aplicada em 2026-12-10** ("Sim, mede primeiro", depois "entao desliga"): o otimizador de animação está desligado na importação do herói; os 34 clipes importam com todas as chaves (erro 0,00 cm; AttackDual no Godot 43 dentro, 0 fora; `GODOT_COMPATIBILITY.md` §0). Ficam: custo em memória e quadro no jogo não medido; monstros e NPCs com o otimizador ligado, sem medida; as 19 + 2 tolerâncias de `perfis/tolerancias_godot.json` (proposta); a aparência no Godot (do Diretor); ligar o adaptador no jogo pede outra fonte de amostras para o rastro (proposta do especialista de efeitos: gravar a trajetória da lâmina por clipe); a persistência e a vida estão em s do clipe, e a composição diz tempo real (só coincidem a 1×); não conferidos: outros clipes, velocidade ≠ 1×, mistura de clipes, custo em multidão, a câmera do jogo em Lorencia.
- **Da rodada 8 (#208):** os limites de `perfis/efeito_ataque_fisico.json`, a tabela `perfis/correcoes.json` e o teto de 3 rodadas esperam o Diretor; `--aplicar` do ciclo nunca rodou na pasta real; o botão Aprovar pela página com composição não foi testado (só as rotas); folhas de quadros só do AttackDual; escala de importação dos `.glb` dos monstros não conferida; malhas abaixo do chão no 1º quadro do Idle (até −0,42 m), causa desconhecida; o `servir.py` de verdade ainda pode dividir a porta com outro servidor no Windows (o incidente da rodada 8, `VALIDATION_RULES.md` §1.8); o histórico de versões só existe nesta máquina (fora do git); `monstros.mjs` e `automacao.js` trouxeram valores do jogo para o código (`PRODUCT_EVOLUTION.md` §3.1).
