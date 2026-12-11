# Compatibilidade bancada (three.js) × Godot (primeira versão, 2026-12-10)

**Estado (Entrega 4, #210; otimizador desligado no herói, #211):** a composição do AttackDual foi lida no Godot e comparada em números com a bancada, **uma vez, na cópia de teste**; o adaptador existe em `Client/Scripts/Effects/Composicao/`, e, desde a #213, o leitor `EffectComposition.Parse` é chamado pelo `AttackTrailTable` (rastro do ataque normal); **as classes de desenho da composição (rajada, fita composta) seguem sem chamada no jogo**. A seção 0 diz o que foi validado de verdade; as seções 1 a 5 são o levantamento anterior, mantido como registro. Revisto no mesmo dia com a tabela da rajada da rodada 6. **Rodada 8 (Entrega 3): nada novo foi validado no Godot.** A captura e a folha de quadros da rodada 8 são a vista 3D da bancada (three.js), não a aparência no jogo; o alcance contra os monstros lê a cápsula do clique do `Game.cs` e o corpo da malha, mas a escala com que o Godot importa os `.glb` dos monstros não foi conferida, e malhas descem abaixo do chão no 1º quadro do Idle (até −0,42 m), causa desconhecida. A documentação oficial do Godot consultada é a da versão **4.7** (todas as páginas trazem "Godot Engine 4.7 documentation"; a de MultiMesh avisa que "ainda não foi atualizada para a 4.7"). O projeto declara 4.7 (`Client/project.godot`, `config/features`). Fontes `[Pn]` em `LEIA.md`.

Princípio do plano (#204): a bancada vale para **tempo, posição, escala e duração**; a **aparência** só se aprova no jogo.

## 0. Entrega 4: o que foi validado de verdade (#210)

**Como foi feito.** A bancada gera o pedido e os números esperados (`cli.mjs godot-pedido`); o Godot lê **o próprio JSON da composição** (sha256 conferido), desenha, mede o que desenhou e escreve `medido.json`; a bancada compara (`cli.mjs comparar-godot`). Contrato com `formato` e `versao` em cada arquivo: `Tools/Bancada/LEIA.md`, "Contrato bancada × Godot". Lado Godot: `Client/Scripts/Effects/Composicao/` (`CompositionMath.cs`, `EffectComposition.cs`, `ComposedTrailMesh.cs`, `ComposedBurstView.cs`) e, só para teste, `Tools/Efeitos/AjudanteComposicao.cs` e `composicao_godot.gd`. Uma execução, na cópia de teste, Godot 4.7.2, com o jogo do Diretor fechado (autorização condicional dele de 2026-12-10) e reaberto em seguida; ~0,9 GB de memória livre, abaixo da regra da casa (2,5 GB): exceção consciente, cena pequena sem mapa.

**MultiMesh no lugar de CPUParticles3D.** A tabela da seção 1 (rajada → `CPUParticles3D`) virou **alternativa descartada**: o sorteio do Godot é outro (mesma semente não dá as mesmas partículas, só a mesma estatística, e não se compara partícula a partícula); o `CPUParticles3D` simula passo a passo e não volta no tempo (não dá para pedir o quadro 8 depois do 14); o cone do `Spread` não foi conferido na 4.7. No lugar: MultiMesh com a **mesma fórmula fechada e o mesmo sorteio (mulberry32)** da bancada. O rastro segue a **lei da bancada** (segmentos retos entre amostras numa grade de 1/120 s), não a curva do `WeaponTrail` do jogo.

**Resultado** (`Tools/Bancada/VALIDACAO.md`, Entrega 4; tolerâncias de `perfis/tolerancias_godot.json`, **todas proposta**): **38 dentro, 15 fora, 0 erro objetivo, 1 medida sem referência, 1 artístico (só o Diretor), 0 não comparadas.**

| Métrica (bancada × Godot) | Medido | Tolerância proposta | Estado |
|---|---|---|---|
| Duração do clipe | igual | ≤ 1 ms | dentro |
| Acerto: composição, Godot e regra do jogo | 0,32 nos três | ≤ 1 ms | dentro |
| Sorteio (8 valores, semente 1) | igual bit a bit | igual | dentro |
| Eixo da lâmina (espaço da arma) | 6e-8 m | ≤ 1 mm | dentro |
| Âncoras, 6 quadros | até 1,2 mm | ≤ 5 mm | dentro |
| Projeção na tela | até 0,25 px | ≤ 2 px | dentro |
| Número de amostras do rastro; instante do disparo; partículas vivas e tamanho; nós de efeito no fim | iguais / dentro; 0 nós | igual; ≤ 0,5 ms; igual; ≤ 1 mm; = 0 | dentro |
| Rastro direito, amostra do quadro 7 | 6,33 cm | ≤ 1 cm | **fora** |
| Rajada direita: ponto do disparo / direção / partícula (além do erro do ponto) | 1,33 cm / 1,56° / 1,70 cm | ≤ 1 cm / ≤ 1° / ≤ 1 cm | **fora** |
| Chaves retiradas na importação (total + 10 ossos) | 22 de 557 | = 0 (aviso técnico) | **fora** (11 registros) |
| Trilhas do `.glb` que o Godot não tem | 13, todas de 1 chave | medida | sem referência |
| Aparência | — | só o Diretor | avaliação artística |

**Depois da #211** (otimizador de animação desligado no herói, aprovado e aplicado em 2026-12-10), a mesma execução real do AttackDual 903 + 903 no Godot deu **43 dentro, 0 fora, 0 erro objetivo** (antes 38 dentro e 15 fora). A tabela acima é a da primeira execução, mantida como registro.

**O achado das chaves.** O clipe AttackDual importado pelo Godot tem **535 das 557 chaves** do `.glb` nas trilhas que existem nos dois; faltam 22, em 10 trilhas; o ombro direito (`mixamorig:RightShoulder`, rotação) sem os quadros 7, 14, 22 e 23. **Provado:** as chaves faltam (lidas do clipe importado por `Tools/Efeitos/chaves_do_clipe.gd`) e, pela análise do QA, tirar a chave do ombro direito no quadro 7 leva o maior erro de 63,3 mm para 1,8 mm. Na #210 a causa era dedução (o otimizador de animação do importador). **Na #211 a intervenção confirmou:** com o otimizador desligado, o Godot passou a guardar todas as chaves (`Documentation/Decisions/DEC-211_otimizador_de_animacao_na_importacao.md`). A ressalva "o cache do jogo em si não foi lido" **deixou de valer**: a cópia de teste divide a pasta de importação com o jogo por junção, então o que foi lido sempre foi o cache do jogo (e a reimportação da #211 pegou o jogo do Diretor, que estava aberto; `PROJECT_STATUS.md`, P-22).

**Regra desde a #211: o herói é importado sem o otimizador de animação.** Onde: `Client/Assets/Models/hero_knight.glb.import`, `_subresources` → `nodes` → `PATH:AnimationPlayer` → `optimizer/enabled = false`. O Godot **não reimporta por edição à mão do `.import`**: só se o `.glb` mudar ou o arquivo importado sumir. Medida dos 34 clipes, antes → depois: 27 076 de 38 943 chaves guardadas → 78 493 (todos os quadros); cinco clipes acima de 1 cm de erro na ponta antes (SkillSlash2H 10,7; AttackDual 6,3; SkillSpin2H 5,2; SkillSpin 5,1; SkillDefense 4,4 cm) e 29 abaixo → 0,00 cm nos 34; a conta foi validada contra a execução real (6,332 × 6,332 cm). Cena importada do herói: 2 248 193 → 2 492 116 bytes. **Como conferir:** `godot --headless --path <projeto> --script Tools/Efeitos/chaves_do_clipe.gd -- "*" <pasta>` (todos os clipes, com os valores das chaves) e depois `node Tools/Bancada/cli.mjs chaves-heroi <pasta>`. **Não medidos:** custo em memória e tempo de quadro no jogo; os outros 33 clipes tocados de verdade no Godot; a aparência a olho; o código do tocador de animação do Godot. **Outros modelos animados (monstros, NPCs, outras classes) continuam com o otimizador ligado e não foram medidos.**

**Teste permanente da conta em C#:** `Tools/Efeitos/TesteComposicao/` compila `CompositionMath.cs` sozinho e confere 31 grupos (23 até a F2-E0 e mais 8 da curva e do clarão, 227 números, desde a #219; roda com `--artifacts-path` fora do repositório): os 16 de sempre a 1× (862 números), 6 com a velocidade do golpe a 1,8× e 0,85× contra a chave `com_velocidade` do `esperado.json` (1 024 números) e 1 que não vem da bancada, a recusa de velocidade que não é finita e maior que 0 (F2-E0, 2026-12-11). **Velocidade do golpe (F2-E0):** o adaptador em C# conta persistência e vida em tempo real: `CompositionMath` recebe a velocidade do golpe (`strikeSpeed`, padrão 1, igual bit a bit ao que era). `ComposedTrailMesh.Create` e `ComposedBurstView.Fire` aceitam a velocidade, mas ninguém as chama com valor diferente de 1; a comparação bancada × Godot continua só a 1×. **Leitor do jogo (F2-E0):** o `AttackTrailTable` tira dos arquivos de `Client/Assets/Efeitos/Composicoes/` só os rastros. Rajadas, alvo e blocos desconhecidos ficam de fora de propósito e aparecem em `AttackTrailTable.LeftOut` (hoje: `AttackDual.json`, 2 rajadas e o alvo); essas rajadas são proposta que o Diretor nunca viu no jogo, e ligá-las é decisão dele, não consequência de existir um leitor. O leitor recusa rastro com persistência fora da faixa do formato (mais de 0 e até 2 s; `EffectComposition.MaxTrailKeep`, espelho do `validar` de `composicao.js` e de `composicoes.py`); antes só recusava ≤ 0. As outras faixas do formato (opacidade, força, início e fim) ainda são conferidas só pela bancada. A conta existe em duas linguagens (JavaScript na bancada, C# no Godot), amarradas por esse teste e por `testes/validar_godot.mjs` (129 conferências).

**Formato 1.2 no Godot (F2-E1 e F2-E2, #219, 2026-12-11).** A composição ganhou o formato 1.2 (rastro de habilidade: `saturar`, `miolo`, `habilidade`; bloco `clarao` só com a luz). Arquivo que não usa nada novo continua 1.0/1.1, byte a byte. O adaptador ganhou `ComposedFlashView` (um `OmniLight3D` no ponto do disparo, parado no mundo, energia pela curva na idade real; só no Alto e no Ultra, como o `Vfx.Flash`; nos outros níveis a conta existe e a luz não). **O jogo não chama essa classe.** Conferido no Godot, na cópia de teste (`Tools/Efeitos/composicao_godot.gd -- --formato-1.2 <esperado.json> <pasta>`): a cor viva da bancada contra o `WeaponTrail.Vivid` em 18 cores (maior diferença 1,4e-7; tolerância 1e-6 por canal); cada arquivo exportado do jogo e a versão 1.2 dele dão os mesmos rastros pela `AttackTrailTable`, sem "composição inválida"; as formas reservadas do clarão (seguir o herói, tempo em fração do clipe, ponto por contato, forma de trecho desconhecida) são lidas com aviso e não desenhadas; clarão sem luz no Baixo e com uma luz no Alto; nenhum nó nem luz depois do fim. No contrato do pedido, o medido traz por quadro `claroes: { id: { disparo_s, p, fim_s, idade_s, aceso, energia, luz } }`; `energia` e `p` são a conta do adaptador e `luz` é o que o `OmniLight3D` tem de fato. A bancada compara a pior das duas (`godot.clarao_energia`, tolerância proposta 1e-5; `godot.clarao_ponto`, 0,01 m), o instante (0,0005 s) e aceso ou apagado (igual: erro objetivo). Numa composição de teste com dois clarões, no Alto: 50 dentro, 0 fora; a energia da luz a 2,1e-8 e 4,8e-8 da calculada. **O que continua sem se poder afirmar:** que o clarão e o rastro saturado compostos aparecem ou ficam bem no jogo (nada os liga; é a F2-E5); o custo da luz; a comparação fora de 1×. Os limites do clarão (atraso até 50 ms, sobra 0, energia final 0) e as quatro tolerâncias do Godot são propostas configuráveis, não aprovadas.

**O que não se compara (e não se pode afirmar):** que a rajada e a fita compostas funcionam no jogo (nada chama essas classes; o rastro do ataque normal sai pelo `WeaponTrail`); que a aparência está igual ou aprovada; que as tolerâncias estão aprovadas; Fora da comparação: outros clipes; velocidade diferente de 1× (desde a F2-E0, de 2026-12-11, a bancada conta persistência e vida em tempo real na velocidade do golpe; a comparação bancada × Godot continua só a 1×); mistura de clipes ao entrar no golpe; alternância AttackDual/AttackDual2; histórico vivo do rastro no jogo; custo em multidão; Lorencia com a câmera do jogo.

**Para ligar no jogo (proposta, sem decisão):** a lei da fita da bancada pede poses em instantes da grade de 1/120 s que o jogo nunca desenha; o especialista de efeitos propõe gravar a trajetória da lâmina por clipe ao lado da composição.

## 1. Composição → Godot (levantamento anterior à E4; a parte de CPUParticles3D foi descartada, ver seção 0)

**Rajada (rodada 6):** `Tools/Bancada/LEIA.md` tem agora a tabela "Campo da composição → propriedade do Godot 4 (PROPOSTA para a Entrega 4)" da rajada, com a coluna de conferência. Resumo dela (a fonte é o LEIA da bancada):

| Composição | CPUParticles3D | Conferência |
|---|---|---|
| disparo; `quantidade`; `vida`; ponto | `Emitting`, `OneShot`, `Explosiveness` 1; `Amount`; `Lifetime` com `SpeedScale` 1; `GlobalPosition` | existe no cliente (`SkillEffects.Burst`, que usa explosividade 0,95) |
| `direcao`; `velocidade_min/max`; `gravidade`; `tamanho_min/max` | `Direction`; `InitialVelocityMin/Max`; `Gravity = (0, −g, 0)`; `ScaleAmountMin/Max` | existe no cliente; "nó sem giro" e "malha de 1 m" são suposição |
| `abertura` | `Spread` | existe no cliente; a distribuição dentro do cone é outra (suposição) |
| fica no mundo | `LocalCoords = false` | suposição |
| `tamanho_fim`; cores e opacidades | `ScaleAmountCurve`; `ColorRamp` de 2 pontos, material com cor do vértice e transparência | suposição |
| `semente` | `Seed` + `UseFixedSeed` | suposição (versão do Godot); mesma semente ≠ mesmas partículas, só a mesma estatística |

As quatro notas da tabela: (1) o clarão de 0,25 s do `Burst` (`SkillEffects.cs:83-87`) não está na composição 1.1; (2) o `tamanho` da bancada é diâmetro: o `Burst` usa esfera de diâmetro 0,1 com escala 0,6–1,4, então ou a malha tem diâmetro 1 e `ScaleAmount` = tamanho, ou `ScaleAmount` = tamanho ÷ 0,1; (3) o nó das partículas não pode ficar dentro do herói (escala 1,8 e giro multiplicariam tamanho, velocidade e gravidade): vai na raiz da cena, como o `Burst`; (4) suspeita a conferir na E4: o `Spread` talvez não dê um cone redondo.

**O resto da composição.** As diferenças do rastro estão em `Tools/Bancada/VALIDACAO.md` (rodada 5). A tabela abaixo junta isso com o que o jogo faz hoje; também é proposta para a E4.

| Campo da composição | Unidade na composição | No jogo hoje | Conversão que o adaptador faria |
|---|---|---|---|
| `trilhas[rastro].inicio`, `fim` | fração do clipe | `TrailWindow` em fração (`Game.Skills.cs:990-1002`), passada ao `WeaponTrail.Follow` em segundos | segundos = fração × duração ÷ `SpeedScale` (`VALIDACAO.md`) |
| `persistencia` | s de tempo real, não escala | `keep` = 0,14 s (`WeaponTrail.cs`) | direto |
| âncora `arma/lamina` com `fracao` | 0 (base) a 1 (ponta) no eixo da lâmina | `from` = 0,35; eixo por `BladeAxis` | direto (o eixo é o mesmo BladeAxis) |
| âncora `arma/ponta` | ponta do eixo | ponta do `BladeAxis` | direto |
| `cor`, `opacidade` | `#rrggbb`, 0–1 | `SkillTrailColor` (#cce6ff, 0,85 sem estilo) | cor com alfa |
| `forca` | 0–4 (1,6 = a do jogo) | `Tint` 1,6; 1,0 e cor saturada nos golpes de estilo | 1,6 ou "saturado"; o formato v1 **não tem** o campo "saturado" |
| `no_jogo_hoje` | sim/não | campo gravado com a composição; o estado de hoje é calculado pela bancada: habilidade "Skill…" (menos a guarda, mão direita) ou ataque normal do Dark Knight com arquivo exportado do clipe (#213) | decide se o adaptador liga um rastro que hoje não existe (mudança de jogo: pedir ao Diretor) |
| `eventos[acerto].em` | fração | `ImpactFractionOf` (servidor e cliente) | **não converte**: o acerto é regra; o adaptador lê e confere, não manda |
| `trilhas[rajada]` (rodada 6) | disparo preso ao acerto com atraso em s; vida em s | o acerto do ataque normal não solta partícula hoje (`ApplyOnlineHitAsync` só mostra o número); só os golpes de habilidade usam `SkillEffects.Burst` | tabela acima; a rajada no ataque normal é proposta nova (mudança de jogo: pedir ao Diretor) |
| `alvo` (boneco de treino) | cilindro em m, a 2,0 m ("regra": `AttackRange` 2,4 − `ChaseSlack` 0,4 do `Game.cs`), raio 0,30 (proposta) | não existe no jogo (o alvo é o monstro; o servidor aceita o golpe até 4,2 m) | só da bancada |
| eixos | espaço do modelo glTF: +X frente, +Y alto, +Z direita do herói | o jogo gira o modelo pelo rumo (`Game.cs`, `Atan2`) e escala 1,8 | converter do espaço do modelo para o nó do herói |

## 2. Diferenças já conhecidas (de `VALIDACAO.md`, rodada 5)

| Diferença | Bancada | Jogo | Efeito na comparação |
|---|---|---|---|
| Rastro no ataque normal | desenha (proposta) | liga quando há arquivo exportado do clipe (#213) | valores "proposta" até o Diretor ver no jogo |
| Tempo | tudo no tempo do clipe a 1× | janela escala com a velocidade do golpe; `keep` não | comparar na mesma velocidade |
| Amostragem | linha reta a 1/120 s | a cada quadro da tela, alisada (Catmull-Rom, 3 passos) | fita do jogo mais curva |
| Onde a fita fica | espaço do herói (herói parado) | mundo (`TopLevel`) | difere se o herói anda ou gira no golpe |
| Corte | não corta | corta quando o clipe é trocado (`whileClip`, keep 0,06) | — |
| Aparência | aditivo, cor × força ÷ 1,6, sem miolo | material de brilho com miolo branco e brilho de tela | só o jogo aprova |
| Pose | **desde a #211, uma lei só: slerp em `glb.js`, usada pela página e pelo Node** (antes: números com lerp normalizado e tela com slerp, até 3,06 cm de diferença entre quadros) | Godot importa e interpola do jeito dele; com o otimizador desligado no herói (#211), todas as chaves chegam | entre chaves, o tocador do Godot não foi lido; nas chaves, igual |

## 3. Fatos da documentação oficial (Godot 4.7)

**Partículas**
- `GPUParticles3D` roda na placa, é mais flexível (shader próprio, atratores, colisão) e desenha muito mais partículas; `CPUParticles3D` roda no processador, tem menos opções, desenha menos, mas funciona em mais aparelhos [P25][P26]. O jogo usa `CpuParticles3D` (`Client/Scripts/Effects/`).
- `CPUParticles3D`: `amount` (padrão 8), `lifetime`, `one_shot`, `explosiveness`, `preprocess`, `fixed_fps` (padrão 0), `local_coords` (padrão desligado: partículas no mundo), `speed_scale` (0 pausa) [P26]. A página da classe não fala de rastro, subemissor, turbulência nem colisão.
- `GPUParticles3D`: mais partículas pedem mais da placa "mesmo que nem todas estejam visíveis"; `amount_ratio` não alivia o custo (a memória é do `amount` inteiro); `preprocess` alto é caro; `fixed_fps` padrão 30 com `interpolate`; `visibility_aabb` decide quando o sistema está ativo (aumentar se as partículas somem ao entrar e sair da tela) [P27].
- Rastro de partícula (`trail_enabled`, `RibbonTrailMesh`/`TubeTrailMesh`, `use_particle_trails` no material) é das `GPUParticles3D` e **não funciona no renderizador Compatibility**, só no Forward+ e no Mobile [P27][P28]. O `project.godot` do cliente não escreve o renderizador (vale o padrão do motor; qual é o padrão não foi conferido nesta leva). O rastro do jogo não depende disso: é `ImmediateMesh`.

**Malha imediata**
- `ImmediateMesh` é para geometria simples que muda a cada quadro; gerar geometria complexa (milhares de vértices) com ela é ineficiente, "mesmo uma vez só" [P29]. O `WeaponTrail` do jogo (uma fita por golpe) é o uso previsto.

**Animação e mistura**
- `AnimationPlayer`: mistura com tempo fixo; `play()` aceita tempo de mistura próprio; `playback_default_blend_time` padrão 0; `set_blend_time` por par de clipes; `speed_scale` (negativo toca para trás, 0 para) [P31]. O jogo passa o tempo em cada `Play` (0,12 s para golpe; 0,03 s parado → andar; 0,05 s saindo de golpe; 0,12/0,22 s andar ↔ correr; 0,22 s o resto) (`Client/Scripts/Game.cs:1372-1374,1574`).
- `AnimationTree`: não guarda clipes; nós de mistura (Blend2/3, BlendSpace1D/2D, OneShot, Transition, StateMachine com tempo de troca); a mistura interpola as transformações dos ossos; faixa que falta num clipe vale a pose de descanso; rotações por ângulo não misturam além de 180°; movimento da raiz por um osso escolhido [P30]. O jogo hoje troca clipes pelo `AnimationPlayer`, sem `AnimationTree` (busca nos `.cs` e `.tscn` de `Client/` não encontrou `AnimationTree`).
- Importação: as curvas são assadas a N quadros por segundo com interpolação linear; "por causa da interpolação, em geral não vale a pena passar de 30" [P32]. O projeto importa a 30 (`animation/fps=30` no `.import`, citado em `Reports/2026-12-09_caminhada/MEDIDAS.md`, nota 2).

**Desempenho**
- Medir antes e depois de cada mudança; mudar uma coisa por vez; achar o maior gargalo e medir de novo [P33].
- Transparência não usa o z-buffer, precisa ser desenhada de trás para a frente e pesa no preenchimento: manter as áreas transparentes pequenas; sobreposição de pixels custa [P34].
- `MultiMesh` desenha muitas cópias numa chamada só, mas sem descarte por instância (tudo ou nada) [P35]. O jogo usa `MultiMesh` no Golpe Giratório e no Golpe Furioso.
- Reaproveitar materiais e shaders reduz troca de estado [P34]; o jogo já usa um material para muitos efeitos (`Vfx.cs`).

## 4. Conferência bancada × jogo para a E4 (a proposta original; o que foi feito está na seção 0: itens 2 a 5 feitos a 1× com a câmera do pedido, não a do jogo; 6 e o custo não; 7 espera o Diretor)

1. Mesmo clipe, mesmas armas, mesma velocidade (1×), câmera do jogo dos dois lados.
2. Instantes: acerto, início e fim da fita, disparo da rajada; diferença em ms e em quadros.
3. Posições: ponta da lâmina e ponto da rajada no acerto, em metros do jogo.
4. Duração: fita e partículas vivas até sumir.
5. Contagem: partículas, nós e luzes vivos depois do efeito (nada sobrando, regra do `vfx-specialist`).
6. Custo: ms de quadro com dez cópias, nas opções de gráficos Baixo e Alto.
7. Aparência: só o Diretor, no jogo.

## 5. Não conferido nesta leva

Qual renderizador o projeto usa de fato; como o Godot interpola a rotação entre chaves num clipe importado (comparar com o slerp da bancada, a lei única desde a #211); se `CPUParticles3D` permite semente fixa na 4.7 (`Seed`/`UseFixedSeed` seguem suposição na tabela da bancada); a forma do `Spread`; custo real de uma rajada no jogo. Depois da E4: a semente e o `Spread` deixaram de importar (MultiMesh com o sorteio da bancada); a interpolação entre chaves do clipe importado não foi isolada, porque a diferença achada vinha de chaves retiradas num quadro inteiro; o custo e o renderizador seguem não conferidos.
