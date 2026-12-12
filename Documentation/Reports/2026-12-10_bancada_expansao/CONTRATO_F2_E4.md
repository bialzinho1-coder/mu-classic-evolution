# Contrato da F2-E4: a Estocada (902) como prova de ferramenta

**Data:** 2026-12-11. **Plano:** #204, Fase 2. **Rumo:** #217. **Anterior:** F2-E3 (#220, `CONTRATO_F2_E3.md`).
Escrito pelo Game Director a partir do relatório do arquiteto. Vale para os dois lados (bancada e cliente).

## 0. O que é e o que não é

A F2-E4 **não cria nem melhora a Estocada**. Ela prova que a bancada consegue **descrever e medir um efeito de habilidade que já existe**: a Estocada feita à mão em `WeaponStrikeVfx.cs` é escrita como composição 1.3 e comparada em números com o efeito real.

- Pelo rumo da #217, cada animação e cada efeito do Dark Knight será refeito um por um, com a referência do Diretor, depois da bancada pronta. A Estocada atual também espera esse rumo: **reproduzir em números não é aprovação**.
- Nada muda no jogo. O jogo não chama o adaptador (isso é a F2-E5, atrás de chave desligada).
- **Nenhuma extensão de formato e nenhuma conta nova em C#.** O que o formato 1.3 não alcança fica como **lacuna medida** (seção 3). `gerar_esperado.mjs` e `esperado.json` não mudam.
- Vale para **alvo a 2,0 m, velocidade do golpe 1×, gráficos no Alto**.
- Ninguém toca `Vfx.cs`, `WeaponTrail.cs`, `Game*.cs`, `HeroGearView.cs`, `WeaponStrikeVfx.cs`, nem `Client/Scripts/Effects/Composicao/**`. As seis composições de ataque e as seis exportadas não são regravadas.

## 1. A Estocada feita à mão (inventário)

Estilo `Lunge` (`WeaponStrikeVfx.cs:50`): Thrust, cor (0,45; 0,75; 1), `Radius` 1,2, `Width` 0,42, `Sweep` 0,05, `Hold` 0,08, `Out` 0,28, 8 faíscas, 1 pulso, `Height` 1,15. O efeito nasce no acerto (`Game.Skills.cs`, `ShowSkillEffect`); a raiz fica nos pés do herói e não gira (`Vfx.Spawn`); vive `max(0,28; 0,35) + 0,05` = **0,40 s**. O relógio `t` é tempo real desde o acerto. Eixos da composição: frente +X, cima +Y, direita +Z. Os shaders de brilho não usam `TIME`: toda a animação está no `Tick`.

| Elemento | Onde nasce | Malha e material | Curvas no tempo | Fonte |
|---|---|---|---|---|
| Rastro | lâmina direita | `WeaponTrail` saturado (miolo 0,05, força 1,0) | janela `TrailFor(SkillThrust)` | `Game.Skills.cs`; "regra" desde a #219 |
| Lança | [0,95; 1,15; 0,15] | `Lance(1,2; 0,42)`, `Glow(0,4; 0,5; 0,9)`, mais raio-x | revelar `1,05·EaseOut(Ramp(t; 0; 0,05))`, vira 2 no fim da varredura; opacidade `1 − Ramp(t; 0,08; 0,28)`; escala `1 + 0,08·Ramp(t; 0; 0,28)` | `:128-135,299-304` |
| Pulso | [1,65; 1,0; 0], de pé, de frente | `Ring(0,26; 0,09; 32)`, `Glow(0,8; 0,6; 0)`, mais raio-x | a partir de 0,029167 s; escala 0,5 → 2,2 (`EaseOut`) em 0,2 s; opacidade 1 → 0 | `:138-140,307-313` |
| Sulco escuro | frente 0,85, altura 0,03 | `GroundStreak(1,25; 0,34)`, `Dark((0,06; 0,05; 0,04; 0,55); 0,6)`, `SortingOffset −1` | revelar como a lança; opacidade `1 − Ramp(t; 0,08; 0,36)` | `:143-151,322-326,360-365` |
| Sulco de luz | frente 0,85, altura 0,04 | `GroundStreak(1,25; 0,12)`, cor com alfa 0,8, `Glow(0,7; 0,6)` | as mesmas | `:147` |
| Marca | [2,0; 1,0; 0], de pé, de frente | `Ring(0,22; 0,06; 32)`, cor a 30% do branco, `Glow(0,8; 0,8; 0)`, mais raio-x | escala 0,6 → 1,8 (`EaseOut`) em 0,2 s; opacidade `1 − Ramp(t; 0,06; 0,24)` | `:153-155,315-316` |
| Halo | [2,0; 1,0; 0] | `Sphere(0,15)`, cor a 30% do branco, alfa 0,8, `Glow(0; 0,6)` | escala 0,5 → 1,1 (`EaseOut`) em 0,12 s; opacidade `1 − Ramp(t; 0,02; 0,12)` | `:258,318-319` |
| Luz | [2,0; 1,0; 0] | `OmniLight3D`, alcance 3, só no Alto e no Ultra | energia `1,6·(1 − Ramp(t; 0; 0,2))` | `:259,320` |
| Faíscas | [2,0; 1,0; 0] | `CpuParticles3D`: 8, vida 0,3, `Streak` alinhado, rampa de 3 cores | direção (−0,894; 0,447; 0), abertura 45, velocidade 4 a 7, amortecimento 4 a 6, gravidade 5 | `:261-271` |

**Raio-x** (`Vfx.XrayPiece`): um filho "Xray" com `brilho_frente`, alfa × 0,25; na lança, deslocado 0,05 ao longo dela, com a malha `Lance(snapped(1,15; 0,1); 0,42)`. Esse arredondamento dá 1,2 com o alcance em 2,0 exatos (**medido no Godot: 1,2000000477**) e 1,1 com um passo de float32 a menos: no jogo, com posições reais, "alvo a 2,0 m" cai de um lado ou do outro. Não é defeito desta entrega; é uma instabilidade do efeito atual nessa distância, anotada para quando a Estocada for refeita (#217).

## 2. A composição `Prova_Estocada_902_903`

Formato 1.3, habilidade 902, arma 903 na direita, 12 trilhas (teto 16): 1 rastro, 1 clarão, 1 rajada, 9 peças. Alvo `boneco` a 2,0 m, lateral 0.

**Onde fica:** `Tools/Bancada/composicoes/Prova_Estocada_902_903.json`, com a nota "prova de ferramenta, F2-E4; não é arte nem efeito aprovado (#217)". Motivo: a revisão reproduz, há histórico, e a F2-E5 parte dela. O `exportar` já recusa composição de habilidade (#219). **Nunca passa pelo `/aprovar`.**

**Âncoras:** as da mão (`espada_dir_base`, `espada_dir_ponta`); `lanca_cauda` (heroi, [0,95; 1,15; 0,15]); `lanca_xray_cauda` (heroi, [1,00; 1,15; 0,15]; âncoras e trilhas dividem os nomes, por isso não se chama `lanca_xray`); `sulco` (heroi, [0,85; 0; 0]); `alvo_golpe` (alvo, [0; 1,0; 0]); `alvo_pulso` (alvo, [−0,35; 1,0; 0]).

Toda peça usa `tempo: "real_s"`, `quando: {evento: acerto, atraso_s: 0}`, `seguir: false`, raio e ângulo 0, salvo o que a tabela diz. **Os 12 ids são interface fechada entre os dois lados.**

| id | Bloco | Valores |
|---|---|---|
| `rastro_dir` | rastro | o que `criar-composicao --habilidade 902 --direita 903` gera (#219) |
| `clarao` | clarão | `alvo_golpe`; cor `#73bfff`; alcance 3; energia `[[0; 1,6]; [0,2; 0]]` |
| `faiscas` | rajada | `alvo_golpe`; 8; vida 0,3; direção `[−0,8944; 0,4472; 0]`; abertura 45; velocidade 4 a 7; gravidade 5; cor `#ffffff` → `#73bfff`; opacidade 1 → 0; tamanho: proposta (L5) |
| `lanca` | peça | `lanca {1,2; 0,42}`; `brilho`; `lanca_cauda`; duração 0,40; escala `[[0; 1]; [0,28; 1,08]]`; opacidade `[[0; 1]; [0,08; 1]; [0,28; 0]]`; revelar `[[0; 0; sai_cubica]; [0,05; 1,05]; [0,050001; 2]]`; cor `#73bfff` |
| `lanca_xray` | peça | o mesmo com `brilho_frente`; âncora `lanca_xray_cauda`; comprimento 1,2 (medido no Godot com o alvo a 2,0 m exatos); opacidade × 0,25 |
| `pulso` | peça | `anel {0,26; 0,09}`; `alvo_pulso`; `base [−90; 0; −90]`; `atraso_s` 0,029167; duração 0,370833; escala `[[0; 0,5; sai_cubica]; [0,2; 2,2]]`; opacidade `[[0; 1]; [0,2; 0]]`; cor `#73bfff` (`WeaponStrikeVfx.cs:138`) |
| `pulso_xray` | peça | o mesmo com `brilho_frente` e opacidade × 0,25 |
| `sulco_escuro` | peça | `risco_chao {1,25; 0,34}`; `sombra`; `sulco`; altura 0,03; cor `#0f0d0a`; opacidade `[[0; 0,55]; [0,08; 0,55]; [0,36; 0]]`; revelar como a lança |
| `sulco_luz` | peça | `risco_chao {1,25; 0,12}`; `brilho`; `sulco`; altura 0,04; cor `#73bfff`; opacidade `[[0; 0,8]; [0,08; 0,8]; [0,36; 0]]`; revelar como a lança |
| `marca` | peça | `anel {0,22; 0,06}`; `alvo_golpe`; `base [−90; 0; −90]`; escala `[[0; 0,6; sai_cubica]; [0,2; 1,8]]`; opacidade `[[0; 1]; [0,06; 1]; [0,24; 0]]`; cor `#9dd2ff` |
| `marca_xray` | peça | o mesmo com `brilho_frente` e opacidade × 0,25 |
| `halo` | peça | `esfera {0,15}`; `alvo_golpe`; escala `[[0; 0,5; sai_cubica]; [0,12; 1,1]]`; opacidade `[[0; 0,8]; [0,02; 0,8]; [0,12; 0]]`; cor `#9dd2ff` |

O alfa da cor do jogo (0,8; 0,55; × 0,25) entra **multiplicado na opacidade**: o shader usa `tint.a × fade`, então o desenho sai igual. Por isso as comparações com o feito à mão olham o **alfa efetivo** (`tint.a × fade`).

Se algum valor da tabela não couber no validador (por exemplo, duas chaves a 1 µs uma da outra no revelar), o lado da bancada **não muda o validador**: escolhe a forma mais próxima que o formato aceita, e a diferença entra como lacuna com número.

## 3. Lacunas (ficam de fora, medidas)

| # | O que o formato 1.3 não descreve |
|---|---|
| L1 | Parâmetros do material por peça (`edge`, `core`, `tip` do `Glow`; borda do `Dark`) |
| L2 | O filho do raio-x herda a escala do pai (o deslocamento de 0,05 cresce até 0,054); comprimento da malha do raio-x |
| L3 | Anel com 32 segmentos no jogo e 64 no catálogo |
| L4 | `SortingOffset −1` do sulco escuro |
| L5 | Faíscas: sorteio da partícula, amortecimento, malha `Streak` alinhada, rampa de 3 cores |
| L6 | Comprimento da lança, instante do pulso e sulco dependem da distância do alvo (a composição vale para 2,0 m) |
| L7 | O `atraso_s` do pulso é contado no clipe; no jogo é tempo real (só é igual a 1×) |
| L8 | O degrau do revelar (1,05 → 2) em 0,05 s |
| L9 | O alfa da cor dobrado na opacidade |
| L10 | O rastro nasce no `Game`, não no efeito (fora das comparações com o feito à mão; a prova dele é a da #219) |
| L11 | Peça sem orientação própria fica nos eixos do mundo, não nos do herói (a raiz do efeito não gira). Na Estocada só o halo, que é esfera: sem efeito visível. Achada na rodada no Godot (90° de diferença com o herói olhando para o +Z do mundo) |

Fechar a L1 (um `material.parametros`) fica para decidir na abertura da F2-E5, se o lado a lado no jogo pedir.

## 4. Medir o feito à mão no Godot (lado do cliente)

Modo novo: `composicao_godot.gd -- --a-mao <pedido.json> <catalogo_pecas.json>`, com `AjudanteComposicao.AMao(...)`. Só na cópia de teste.

1. Monta o herói como nos modos de hoje, nos gráficos **Alto**.
2. Chama o efeito real: `WeaponStrikeVfx.Play(pai, pés, frente, alvo, WeaponStrikeVfx.Lunge, view: null)`, com `pés` na origem do espaço da composição, `frente` = +X da composição no mundo e `alvo = pés + frente × 2,0`.
3. Tira o relógio do nó (`ProcessMode = Disabled`) e, em cada instante do pedido, chama `raiz.Tick(raiz, t)` com `t = s − acerto·T` (a 1×). **Corrigido na construção:** o `Tick` com `t < 0` não esconde nada (a marca e o halo ficariam acesos e a luz com 1,6); por isso, com `t < 0` e com `t` além da vida, o ajudante esconde a raiz e não chama o `Tick`, e as peças saem só com `visivel: false`.
4. No fim religa o relógio e deixa o efeito morrer sozinho, para contar `nos_de_efeito_no_fim`.

**Mapa nó → id**, pela ordem de `AddChild` no ramo Thrust: 0 lança (`lanca`; filho "Xray" → `lanca_xray`), 1 pulso (`pulso`, `pulso_xray`), 2 sulco escuro, 3 sulco de luz, 4 marca (`marca`, `marca_xray`), 5 halo, 6 luz (`clarao`), 7 faíscas (`faiscas`). O ajudante **confere tipo, malha e material de cada posição**; se a estrutura não bater, devolve `{ok: false, erro: "mapeamento"}` com o que achou.

**As fotos do feito à mão (`a_mao_q<k>.png`, `folha_a_mao.png`) saem sem faíscas e sem rastro:** o relógio do efeito fica parado para medir, então as partículas não voam (no jogo elas existem), e o rastro nasce noutra parte do código (L10). Quem comparar as folhas a olho vê uma diferença que não é do efeito.

**Lê:** transformação global levada aos eixos da composição (origem e colunas), visível ou não, `tint`/`fade`/`reveal` por instância, parâmetros do material (`edge_soft`, `core_white`, `tip_boost`, cor do `Dark`), caixa e número de vértices da malha, a luz (energia, alcance, cor, ponto) e a configuração das partículas. **Não lê:** a posição de cada partícula em voo, nem o rastro.

**`medido_a_mao.json`:**
```
{ formato: "godot-medido-a-mao", versao: 1, ok, estilo: "Lunge", alcance_m: 2.0, qualidade: "Alto",
  velocidade_do_golpe: 1, composicao_sha256, nos_de_efeito_no_fim,
  quadros: [ { k, s, t_real,
    pecas: { id: { visivel, origem, colunas, tint, fade, alfa_efetivo, revelar,
                   material: { shader, edge_soft, core_white, tip_boost, cor? },
                   malha: { aabb: [pos, tam], vertices } } },
    claroes: { clarao: { aceso, energia, alcance, cor, ponto } } } ],
  faiscas: { quantidade, vida, direcao, abertura, vel_min, vel_max, gravidade, amortecimento: [min, max], malha } }
```
Além disso o ajudante grava, na raiz: `efeito` (vida, parâmetros do estilo, alcance, comprimento do raio-x da lança, instante em que o pulso aparece), `mapeamento`, `malhas_da_composicao` (caixa e vértices da malha que o adaptador monta para cada peça da composição: é o par da caixa da malha na C2, porque o `medido.json` do composto não a traz) e `nao_lido`.
Os quadros são **todos os do clipe**, para cobrir os 0,40 s depois do acerto. `faiscas` é configuração, uma vez, na raiz.

## 5. As três comparações (lado da bancada)

Tolerâncias em `perfis/tolerancias_godot.json`, bloco novo `a_mao`, todas com origem "proposta" e motivo escrito.

| Comparação | Grandezas | Classe |
|---|---|---|
| **C1** bancada × composto no Godot | as da E2 e da E3, sem mudança | como hoje |
| **C2** composto no Godot × feito à mão no Godot | por peça: visível (igual), origem (5 mm), giro (0,5°), escala (1e-4 relativo), alfa efetivo (1e-5), cor rgb (0,0025: o `#rrggbb` arredonda até 0,5/255), revelar (1e-5), caixa da malha (1e-6 m). Luz: aceso (igual), energia (1e-5), alcance (igual). Faíscas: configuração | cada fora é **aviso técnico**; fora explicado por lacuna é **medida sem referência**, com o número da lacuna; **erro objetivo só** para mapeamento, quadro faltando ou sha diferente |
| **C3** bancada × feito à mão | as da C2 | as da C2 |

`cli.mjs comparar-a-mao <pasta> [--json]` grava `comparacao_a_mao.json` e `.md` com as três. Nenhuma nota agregada. O item `artistico.godot` continua só do Diretor.

**O que nenhuma das três prova:** aparência (material, raio-x, partícula em voo); outra distância de alvo; outra velocidade; que o jogo chame o adaptador; que a Estocada está aprovada.

**Pronto não exige C2 inteira dentro.** Exige que **todo fora seja explicado por uma lacuna da seção 3**. Fora sem lacuna vira achado no relatório, com o número.

## 6. Quem faz o quê

**B (bancada):** `Tools/Bancada/composicoes/Prova_Estocada_902_903.json` (novo), `testes/validar_f2e4.mjs` (novo: os valores da seção 2 contra números escritos no teste, cada um com a linha do `.cs`), `pagina/comparar_godot.js` (comparação entre dois lados, com alfa efetivo, configuração e lacunas), `cli.mjs` (`comparar-a-mao`), `perfis/tolerancias_godot.json` (bloco `a_mao`), `godot.mjs` (pedido com todos os quadros do clipe), `LEIA.md`, `VALIDACAO.md`. Testes que contam as composições gravadas são acertados sem mudar o que conferem.

**G (cliente):** `Tools/Efeitos/AjudanteComposicao.cs` (`AMao`) e `Tools/Efeitos/composicao_godot.gd` (`--a-mao`). Nada mais.

**Ordem:** B grava a composição e o pedido; G escreve o `--a-mao` em paralelo; a sessão principal faz uma rodada no Godot (jogo do Diretor fechado e reaberto): modo composto, depois `--a-mao`; depois `comparar-a-mao`.

## 7. Pronto quando

| Comando | Saída esperada |
|---|---|
| `node Tools/Bancada/testes/validar_f2e4.mjs` | 0 falhas |
| as 14 suítes de hoje | código 0 |
| `git status --porcelain` nas seis composições de ataque e nas seis exportadas | vazio |
| `cli.mjs medir --composicao Prova_Estocada_902_903 --json` | 0 erro objetivo; `peca.aparece` dentro nas 9 peças |
| rodada no Godot, modo composto, e `comparar-godot` | C1 com 0 erro objetivo; nenhum nó no fim |
| modo `--a-mao` | `ok: true`, as 8 posições mapeadas, nenhum nó no fim |
| `comparar-a-mao` | C2 e C3 gravadas; cada fora com uma lacuna, ou listado como achado |
| `git diff --stat` em `Vfx.cs`, `WeaponTrail.cs`, `Game*.cs`, `HeroGearView.cs`, `WeaponStrikeVfx.cs`, `Effects/Composicao/**` | vazio |

**Riscos:** pôr os gráficos no Alto dentro do ajudante (conferir como a qualidade se ajusta fora do jogo); o comprimento do raio-x da lança; um quadro cair dentro do degrau do revelar.

**Fica fora:** mudança de formato ou de conta; ligar no jogo (F2-E5); outras distâncias e velocidades; o Empalar; melhorar a Estocada; custo com dez cópias; textura, som, tremor e pausa.

## 8. Categoria A

Nenhuma: é ferramenta, o jogo não muda e nada é apresentado como arte.
