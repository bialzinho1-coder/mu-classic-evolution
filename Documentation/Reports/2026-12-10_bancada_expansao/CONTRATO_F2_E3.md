# Contrato da F2-E3: bloco `peca` (formato 1.3 da composição)

**Data:** 2026-12-11. **Origem:** proposta do `software-architect`, fechada pelo Game Director. **Estado:** contrato de trabalho de uma entrega de FERRAMENTA (plano #204, rumo #217). Nada aqui muda o jogo, nada é arte aprovada e nada cria o efeito de habilidade nenhuma: cada animação e cada efeito do Dark Knight vem depois, um por um, com a referência do Diretor.

**Por que a peça existe.** Palavras do Diretor (#217): "os ataques do BK geralmente usa a própria arma dele como efeito […] só a espada que ele usa rodando em volta do personagem aí a arma que está equipada gira envolta dele e o corpo se movimenta fazendo o movimento". A peça descreve dois tipos de malha: uma **malha do catálogo** (as que o `Vfx.cs` já fabrica) e a **cópia da arma equipada** (direita ou esquerda). As duas giram sobre si, orbitam um centro, mudam de escala e apagam por curvas.

Duas regras desta entrega:

- **A peça tem um relógio só.** Todas as curvas dela usam o mesmo `tempo`; o relógio `fracao_clipe` faz o giro acompanhar o corpo em qualquer velocidade de golpe.
- **No `Parse` do jogo, uma peça mal escrita nunca lança erro.** O que o jogo não desenha não pode derrubar o rastro que ele desenha. (O clarão e a rajada mal escritos continuam como estão; isso se decide quando forem ligados no jogo.)

## 0. Compatibilidade

**Versão.** A `versao_menor` passa a **3 só quando o arquivo usa** bloco `peca`, âncora `heroi`, `repetir` numa curva ou `tempo: "fracao_clipe"`. Arquivo que não usa nada disso continua na versão que tinha, byte a byte. A constante de versão do `Parse` do jogo continua 1.

**Exceção registrada (2026-12-11):** durante a entrega, a sessão principal mandou subir a constante de versão menor do leitor do jogo (`EffectComposition.MinorVersion`) de 1 para **3**, contra a frase acima. Motivo: o leitor passou a ler tudo da 1.2 e da 1.3, e com a constante em 1 todo arquivo 1.2 ou 1.3 levava em `LeftOut` o aviso "versão mais nova que a deste leitor", que já não era verdade. Com 3, o aviso só sai para arquivo acima de 3 (conferido no Godot: 0 avisos nos arquivos do jogo, nos 1.2 e nos 1.3; aviso nos 6 arquivos regravados com `versao_menor` 4). Ler não é desenhar: o jogo continua sem chamar o adaptador do clarão nem o da peça, e o que a tabela entrega ao jogo não mudou. A revisão independente apontou a divergência com o contrato; fica registrada aqui.

**Leitores da 1.2 diante do que é novo:** JS e Python conservam e avisam (bloco, âncora e campo desconhecidos), mas **recusam mais de 8 trilhas**; o C# põe o bloco em `Warnings`, trata a âncora como desconhecida (só a trilha que a usa fica de fora) e ignora `repetir`.

**Leitor novo (1.3):** no C#, `ReadPiece` com valor faltando ou de tipo errado **devolve nulo** e acrescenta uma entrada em `Warnings`; nunca lança. A `AttackTrailTable` anota a peça em `LeftOut`.

**Teto de trilhas: de 8 para 16** (JS e Python). A Estocada sozinha dá 7 blocos e o Empalar 8; com duas armas as cópias se duplicam. O C# não tem teto.

## 1. O bloco `peca`

Uma trilha com `bloco: "peca"`. As faixas são **faixas de formato**, não limites de qualidade. Todo valor é `{valor, origem}`; os campos de curva usam a CURVA do formato 1.2 mais o campo `repetir`.

| Campo | Tipo | Unidade | Faixa de formato | Sem o campo |
|---|---|---|---|---|
| `id`, `ligado`, `no_jogo_hoje`, `nota` | os de sempre | — | — | `nota` é opcional |
| `fonte` | `{catalogo: nome}` ou `{arma: "direita"\|"esquerda"}` | — | nome existente em `perfis/catalogo_pecas.json`; lado conhecido | obrigatório |
| `fonte.parametros` | objeto (só com `catalogo`) | os da entrada do catálogo | os da entrada | os padrões da entrada |
| `fonte.pivo` | `{valor, origem}` (só com `arma`) | fração da lâmina, 0 (base) a 1 (ponta) | 0 a 1 | 0 |
| `quando` | `{evento, atraso_s}` ou `{em}` (a forma do clarão) | como no clarão | como no clarão | obrigatório |
| `duracao` | `{valor, origem}` | no relógio da peça: s de tempo real (`real_s`) ou fração do clipe (`fracao_clipe`) | `real_s`: mais de 0 e até 10; `fracao_clipe`: mais de 0 e até 2 | obrigatório |
| `tempo` | `"real_s"` ou `"fracao_clipe"` (na raiz da peça: o relógio dela) | — | — | `"real_s"` |
| `onde` | `{ancora: id, seguir?}` | — | âncora que existe | obrigatório |
| `onde.seguir` | `{valor: bool}` | — | — | `false`: centro e eixos presos no instante do disparo |
| `raio`, `altura` | CURVA | m do jogo | −10 a 10 | 0 |
| `angulo` | CURVA | graus em volta do eixo vertical do herói; 0 = frente (+X); positivo vai para a direita (+Z) | −36000 a 36000 | 0 |
| `base` | `{valor: [rx, ry, rz]}` | graus, ordem **YXZ** | cada um −360 a 360 | `[0, 0, 0]` |
| `eixo_do_giro` | `{valor: "x"\|"y"\|"z"}` | eixo da peça, depois da `base` | — | `"y"` |
| `giro` | CURVA | graus | −36000 a 36000 | 0 |
| `escala` | CURVA | fator (1 = o tamanho do catálogo, ou o da arma na mão) | 0 a 10 | 1 |
| `opacidade` | CURVA | 0 a 1 | 0 a 1 | 1 |
| `material` | `{valor: "brilho"\|"brilho_frente"\|"sombra"\|"proprio"}` | — | `proprio` só com `arma` | catálogo: o `material_padrao` da entrada; arma: `proprio` |
| `cor` | GRADIENTE `{chaves: [[t, "#rrggbb", forma?]], repetir?}` | — | não pode existir com `proprio` | `#ffffff` |
| `forca` | CURVA | brilho (multiplica a cor) | 0 a 4 | 1; não pode existir com `proprio` |
| `revelar` | CURVA | o `reveal` do shader de brilho (2 = inteira) | 0 a 2 | 2 |
| `esconder_original` | `{valor: bool}` | — | **reservado**: conservado, não desenhado, com aviso | — |

**Relógio da peça.** O `tempo` de cada curva e do gradiente da peça, quando escrito, tem de ser igual ao `tempo` da peça; diferente é erro de formato (e `peca.aparece` no registro).

- `"fracao_clipe"`: as chaves vão de 0 a 2, em fração do clipe **desde o disparo**. Anda com o golpe (no tempo real dura `duração do clipe ÷ v`). É a arma que gira presa ao movimento do corpo.
- `"real_s"`: como o clarão; não escala com o golpe.

**`repetir: true` numa curva** = laço: depois da última chave a curva recomeça; período `t_última − t₀` (tem de ser maior que 0).

**Âncora nova** `{id, tipo: "heroi", deslocamento?}`: a origem do espaço da composição, isto é, o **chão sob a raiz do herói, altura 0**, com os eixos do herói. Não depende de osso, não balança. Para levantar o centro da órbita usa-se a curva `altura` ou o `deslocamento` (`[x, y, z]` em m do jogo, nos eixos do herói).

**Âncoras dos outros tipos** dão só o **ponto**; a orientação da peça usa **sempre os eixos do herói**, nunca o giro do osso.

## 2. Contas puras

Em `pagina/peca.js` e no espelho em `CompositionMath.cs`. `v` = velocidade do golpe; `T` = duração do clipe a 1×.

1. **Disparo** (s do clipe): a regra do clarão, `acerto·T + atraso_s` ou `em·T`.
2. **Tempo da peça:** `real_s`: `u = (t − disparo) ÷ v`; `fracao_clipe`: `u = (t − disparo) ÷ T`. **Viva** se `0 ≤ u ≤ duracao`. **Fim** (s do clipe): `disparo + duracao·v` (`real_s`) ou `disparo + duracao·T` (`fracao_clipe`).
3. **Laço** (curva com `repetir`; `P = t_n − t₀`): se `u > t_n`, `k = floor((u − t₀) ÷ P)` e `u' = u − k·P`; senão `u' = u`. Depois vale a `curva(chaves, u')` do formato 1.2.
4. **Gradiente:** a curva aplicada a cada canal (r, g, b de 0 a 1, lidos do `#rrggbb` como `byte ÷ 255`), com as mesmas chaves, formas e laço.
5. **Rotações** (radianos = graus·π/180): `Ry(a) = [[c,0,s],[0,1,0],[−s,0,c]]`, `Rx(a) = [[1,0,0],[0,c,−s],[0,s,c]]`, `Rz(a) = [[c,−s,0],[s,c,0],[0,0,1]]`; `R_base = Ry(ry)·Rx(rx)·Rz(rz)`; `R_giro = R_eixo(γ)` com o eixo de `eixo_do_giro`.
6. **Órbita:** `θ = angulo(u)`, `r = raio(u)`, `h = altura(u)`; posição local `p = [r·cos θ, h, r·sin θ]`; quadro da órbita `R_o = Ry(−θ)` (leva +X para a direção radial). Com raio 0 o ângulo é o rumo da peça.
7. **Transformação** no espaço da composição (m do jogo), de um ponto `q` da malha, com `s = escala(u)` e `A` = a âncora (no instante `t` com `seguir`; no instante do disparo sem):
   - catálogo: `M·q = A + p + R_o·R_base·R_giro·(s·q)`;
   - arma: `M·q = A + p + R_o·R_base·R_giro·(s·k·Pc·(q − pivô))`.
8. **Quadro canônico da arma** `Pc`: permutação cíclica que leva o eixo da lâmina (o mesmo de `WeaponTrail.BladeAxis` e de `ancoras.js eixoDaLamina`) para o +Y da peça, conservando a mão direita. Eixo Y: identidade. Eixo X: `Pc·q = [q_z, q_x, q_y]`. Eixo Z: `Pc·q = [q_y, q_z, q_x]`. **Se a ponta está no sentido negativo do eixo**, aplica-se depois da permutação um giro de 180° em torno de X' (`[x, −y, −z]`), para a ponta ficar em +Y'. `pivô = base + (ponta − base)·pivo`, no espaço da malha da arma. `k` = o tamanho da arma no mundo do herói: a média dos comprimentos das 3 colunas do giro global do nó da arma, medida uma vez na montagem, nos eixos da composição (inclui o 1,8 do herói e a pegada).
9. **Para o mundo:** no jogo, `CompositionSpace.ToWorld`, com o espaço do herói do instante (`seguir`) ou congelado no disparo; na bancada o herói não sai do lugar.

**Rigor:** somas, produtos e `floor` **iguais** entre JS e C#; contas com seno e cosseno até **1e-12**.

## 3. Catálogo e cópia da arma

**Catálogo:** `Tools/Bancada/perfis/catalogo_pecas.json` (`formato: "bancada-catalogo-pecas"`, `versao: 1`). Cada entrada: `nome`, `vfx` (a fábrica em `Vfx.cs`), `parametros` (nome, unidade, faixa de formato, padrão), `eixos` (como a malha nasce), `material_padrao`, `materiais` permitidos. **Só o que já existe no jogo:**

| Nome | Fábrica em `Vfx.cs` | Parâmetros |
|---|---|---|
| `esfera` | `Sphere(radius)` | raio |
| `anel` | `Ring(radius, width, segments)` | raio, largura |
| `faixa` | `Band(radius, height, degrees)` | raio, altura, graus |
| `arco` | `Arc(radius, width, degrees)` | raio, largura, graus |
| `meia_lua` | `Crescent(radius, width, degrees)` | raio, largura, graus |
| `lanca` | `Lance(length, width)` | comprimento, largura |
| `lamina` | `Blade(length, width)` | comprimento, largura |
| `risco_chao` | `GroundStreak(length, width)` | comprimento, largura |

Materiais: `brilho` = `Vfx.Glow`, `brilho_frente` = `Vfx.Glow(..., onTop: true)`, `sombra` = `Vfx.Dark`. Cor, opacidade e revelar vão por instância (`Tint`, `Fade`, `Reveal`). Hélice, catavento, estrela, pedra, chama, fenda e as primitivas antigas do `SkillEffects.cs` ficam de fora.

**Como cada lado desenha.** Bancada: um **substituto** com as medidas nominais (ela não afirma que é a malha do jogo). Godot: a fábrica do `Vfx.cs` com o material pelo nome; nenhuma malha nova.

**Cópia da arma.** No jogo: `new MeshInstance3D { Mesh = arma.Mesh, TopLevel = true }`, dividindo o mesmo recurso de malha (sem copiar geometria); o adaptador tira a arma do `CompositionRig`, que já acha as duas mãos. **Não se toca** em `HeroGearView`, `Game*.cs`, `Vfx.cs` nem `WeaponTrail.cs`. Opacidade com `proprio`: `GeometryInstance3D.Transparency = 1 − opacidade` (**a conferir na rodada do Godot**; se não funcionar na 4.7, a arma com `proprio` fica sem `opacidade`, como erro de formato, em vez de inventar material). Na bancada: outro `clone()` do objeto da arma já montado. Arma que não é um `MeshInstance3D` com `Mesh` direto, ou mão sem arma: `peca.aparece`.

## 4. Métricas e registros

Limites em `perfis/efeito_ataque_fisico.json`, todos "proposta" e configuráveis; o texto dos avisos usa `LIMITES_EFEITO`, amarrado ao perfil pelo teste (como o clarão).

| Métrica | Conta | Classe |
|---|---|---|
| `peca.aparece` | 1 se a fonte não resolve (nome fora do catálogo, mão sem arma), a âncora não resolve, o disparo cai fora do clipe, ou as curvas têm relógio diferente do da peça | **erro objetivo** |
| `peca.sobra` | `fim − T` em s do clipe (0 se cabe) | aviso técnico, limite proposta |
| `peca.atravessa_heroi` | fração da vida, na grade de 1/120 s, em que a lâmina da cópia (base a ponta) ou a esfera nominal da peça do catálogo entra no cilindro do herói (raio 0,30 m e altura 1,8 m, proposta) | aviso técnico, limite proposta |
| `peca.salto_no_laco` | curva com `repetir` cujo último valor difere do primeiro; nos ângulos, diferença que não é múltipla de 360 | aviso técnico |
| `peca.velocidade_ponta_max` | maior `\|Δ ponta\| ÷ (Δt do clipe ÷ v)`, m/s reais (ponta da lâmina na arma; o pivô no catálogo) | medida sem referência |
| `peca.voltas` | ângulo da órbita desenrolado na grade, do início ao fim, ÷ 360 | medida sem referência |
| `peca.giro_voltas` | o mesmo com o giro | medida sem referência |
| `peca.passa_na_camera` | fração da vida em que a esfera nominal corta o segmento câmera do jogo → peito do herói | medida sem referência |
| `peca.escala_arma` | `k` e a diferença entre as 3 colunas | medida |
| `artistico.efeito` | — | só o Diretor |

## 5. Contrato com o Godot

**Pedido:** não muda.

**Esperado e medido, por quadro** (só quando a composição tem peça ligada): `pecas: { id: { visivel, origem: [x,y,z], colunas: [[3],[3],[3]], opacidade, revelar, tint: [r,g,b,a], ponta?: [x,y,z], malha_da_arma?: bool } }` ou `{ id: { erro } }`. `origem` = `M·0`; `colunas` = as três colunas da parte linear de `M` (com a escala). `tint` = a cor do gradiente × `forca`, com alfa 1. Em peça com material `proprio`, `revelar` e `tint` não existem.

O **medido traz o que o nó tem de fato** (a lição da F2-E2), não a conta do adaptador: `GlobalTransform` do nó levado aos eixos da composição; `GetInstanceShaderParameter("fade"/"reveal"/"tint")` ou a propriedade `Transparency`; `ponta` = `GlobalTransform × (ponta da arma no espaço da malha)`; `malha_da_arma` = a `Mesh` do nó é o mesmo recurso da arma do `CompositionRig`.

**Tolerâncias** (todas "proposta", em `perfis/tolerancias_godot.json`):

| Métrica | Tolerância | Classe |
|---|---|---|
| `godot.peca_visivel` | igual | erro objetivo |
| `godot.peca_malha_da_arma` | igual | erro objetivo |
| `godot.peca_origem` | ≤ 0,005 m | aviso técnico |
| `godot.peca_giro` | ≤ 0,5° (ângulo de `Rb·Rgᵀ` = `acos((traço − 1)/2)`, colunas normalizadas) | aviso técnico |
| `godot.peca_escala` | ≤ 1e-4 relativo | aviso técnico |
| `godot.peca_ponta` | ≤ 0,005 m | aviso técnico |
| `godot.peca_opacidade`, `godot.peca_revelar`, `godot.peca_tint` | ≤ 1e-5 | aviso técnico |

`nos_de_efeito_no_fim` passa a contar os nós de peça, inclusive as cópias da arma; o esperado é 0. `fim_s` conta o fim da peça.

## 6. Divisão de trabalho

**B (bancada):** `Tools/Bancada/**` (inclui `pagina/peca.js` e `pagina/vfx_pecas.js` novos, `perfis/catalogo_pecas.json` novo, `testes/validar_f2e3.mjs` novo, `LEIA.md`, `VALIDACAO.md`), `Tools/Efeitos/TesteComposicao/gerar_esperado.mjs` e `esperado.json`.

**G (cliente):** `Client/Scripts/Effects/Composicao/**` (inclui `ComposedPieceView.cs` novo; `AttackTrailTable.cs` só para anotar a peça em `LeftOut`), `Tools/Efeitos/TesteComposicao/Program.cs`, `Tools/Efeitos/AjudanteComposicao.cs`, `Tools/Efeitos/composicao_godot.gd`.

Nenhum arquivo tem dois donos. **Ninguém mexe** em `WeaponTrail.cs`, `Game*.cs`, `Vfx.cs`, `HeroGearView.cs`.

### Grupos novos do `esperado.json` do adaptador (formas exatas; listas de `{ entrada, saida }`)

| Grupo | `entrada` | `saida` | Rigor |
|---|---|---|---|
| `peca_tempo` | `{ nome, acerto, duracao_clipe, atraso_s` ou `em, relogio, duracao_peca, velocidade_do_golpe, t }` com `v` em 0,85, 1 e 1,8 e `t` antes, no disparo, no meio, no fim exato a 1× e depois | `{ disparo_s, u, viva, fim_s }` | iguais |
| `curvas_repetir` | `{ nome, chaves, u }` com `u` negativo, dentro, e em 1, 2 e 3,5 períodos | `{ v }` | iguais |
| `gradiente` | `{ nome, chaves, repetir, u }` | `{ rgb: [r, g, b] }` | iguais |
| `peca_transformacao` | `{ nome, ancora: [3], raio, altura, angulo, base: [rx, ry, rz], eixo_do_giro, giro, escala, arma?: { k, eixo_da_lamina: "x"\|"y"\|"z", sentido: 1\|−1, pivo: [3] } }` (valores já avaliados no instante, em m e graus) | `{ origem: [3], colunas: [[3],[3],[3]] }` | 1e-12 |
| `arma_quadro` | `{ nome, base: [3], ponta: [3], pivo }` (os três eixos, nos dois sentidos) | `{ eixo_da_lamina, sentido, pc: [[3],[3],[3]]` (as três **linhas** da matriz)`, pivo: [3] }` | iguais |

Os grupos que já existem não mudam (mesmas chaves, mesma ordem, mesmo texto).

### Ordem

1. B grava primeiro a seção do contrato no `LEIA.md`, o `catalogo_pecas.json` e os grupos do `esperado.json`.
2. G escreve o `Parse` e as contas em paralelo, pelas fórmulas acima, e liga os grupos no `Program.cs` quando o `esperado.json` existir (as formas são as da tabela).
3. A rodada no Godot é da sessão principal, por último, com o jogo do Diretor fechado: uma composição de teste `Teste_Peca_*` com uma peça de catálogo e uma cópia da arma em órbita com `fracao_clipe` e `repetir`. **Essa composição nunca é exportada nem gravada na pasta da bancada.**

### Pronto quando

**B:** todas as suítes com saída 0, incluindo a `validar_f2e3.mjs`; JS e Python com o mesmo veredito nos casos da 1.3; `gerar_esperado.mjs conferir` em dia; `cli.mjs medir --composicao Teste_Peca_* --json` (em pasta temporária) com os registros da seção 4 nas classes certas; as seis composições gravadas e as seis exportadas iguais byte a byte, e o `medir` delas igual ao de antes; a página desenha a cópia orbitando a 0,85×, 1× e 1,8×.

**G:** o código compila na cópia de teste; o `Program.cs` com as conferências de antes mais os grupos novos (roda quem tiver o `esperado.json`; se não rodar, dizer); o ajudante mede `pecas` no nó; o roteiro do Godot ganha a conferência de que cada nome do `catalogo_pecas.json` monta uma malha, de que a `AttackTrailTable` lê um arquivo 1.3 com os mesmos rastros e a peça em `LeftOut`, e de que uma peça mal escrita **não** tira o rastro do clipe.

## 7. Riscos e o que não entra

**Riscos:** a `Transparency` sobre o material opaco da arma (não conferida na 4.7); pegada não uniforme deixaria o `k` torto (a medida `peca.escala_arma` mostra); arma guardada nas costas (a peça cai em `peca.aparece`); com `seguir`, a diferença entre bancada e jogo só aparece com o herói andando ou girando, o que a bancada não mostra.

**Não entra na F2-E3:** textura, colisão, som, tremor, pausa, vários alvos, projétil, malha nova, mexer no `Vfx.cs`, rastro saindo da cópia da arma, esconder a arma da mão, ligar a peça no jogo, e criar o Giratório ou qualquer conteúdo.

## 8. Categoria A

Nesta entrega, nenhuma: é ferramenta, o adaptador não é chamado e o jogo não muda. **Reservada para o Diretor, no futuro:** se a arma sai da mão enquanto a cópia gira (`esconder_original`). Muda o que o jogador vê e é identidade do Dark Knight; decide-se na hora do golpe, com a referência dele.
