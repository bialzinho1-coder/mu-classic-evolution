# Contrato das entregas F2-E1 (rastro de habilidade) e F2-E2 (bloco clarão)

Fechado pelo arquiteto em 2026-12-11, a partir da leitura do código, para dois agentes escreverem em paralelo: **B** (bancada) e **G** (adaptador em C# no cliente). Faz parte do plano `PLANO.md` desta pasta (Fase 2). Nada aqui muda o que o jogador vê.

## 0. Vale para as duas entregas

**Como os leitores de hoje tratam o que não conhecem** (nenhum campo ou bloco deste contrato faz algum deles lançar erro):

| Leitor | Campo desconhecido | Bloco desconhecido | `versao_menor` maior que a dele | O que lança |
|---|---|---|---|---|
| `Tools/Bancada/pagina/composicao.js` (`validar`, `avisosDoFormato`) | conserva e avisa | conserva e avisa | avisa | campo **conhecido** com tipo errado; mais de 8 trilhas |
| `Tools/Bancada/composicoes.py` | conserva | conserva | avisa | o mesmo |
| `EffectComposition.Parse` (C#) | ignora em silêncio | trilha desligada é pulada antes de ler o bloco; bloco desconhecido vira entrada em `Warnings` e não é desenhado | entrada em `Warnings` | só falta ou tipo errado num campo que ele lê; aí a `AttackTrailTable` anota a composição como inválida e o clipe fica sem rastro |

**Regras comuns:**
- A `versao_menor` passa a 2 **só quando o arquivo usa algo novo** (o padrão do `usaV11` / `usa_v11`). As 6 composições gravadas e os 6 arquivos exportados continuam como estão.
- O `Parse` em C# continua dizendo que lê a versão menor 1; a constante só sobe quando o C# souber desenhar tudo da 2.
- Nenhum campo existente muda de tipo ou de sentido.

## 1. F2-E1: rastro de habilidade "como o jogo faz hoje"

**O que o rastro de habilidade tem e o do ataque não tem** (lido em `WeaponTrail.cs`, `Game.Skills.cs`, `Game.Weapons.cs`):

| Diferença | Ataque (#213) | Habilidade | Vira |
|---|---|---|---|
| Cor saturada | não | sim nos golpes de `StrikeStyleOf` e no Golpe Mortal (`WeaponTrail.Vivid`) | campo `saturar` |
| Miolo branco (`core_white` do `vfx_brilho`) | 0,3 | 0,05 quando saturado | campo `miolo` |
| Força | da composição | 1,0 quando saturado; 1,6 nos demais | campo que já existe (`forca`); só o valor da regra muda |
| Cor | da composição | `SkillTrailColor` (por habilidade) | campo `cor` (já existe) + campo de raiz `habilidade` |
| Janela | da composição | `TrailFor`: `aparencia.json` do clipe, senão `TrailWindow` | `inicio`/`fim` (já existem), origem "regra" |
| Mão | as duas | só a direita | regra: uma trilha só, sem campo |
| Corte na troca de clipe | sempre | só se o golpe chegou a tocar | regra do adaptador, sem campo |
| Borda (`edge_soft`) | 1 | 1 | regra fixa, sem campo |

**Campos novos:**

| Campo | Onde | Tipo | Faixa | Sem o campo | Leitor antigo |
|---|---|---|---|---|---|
| `saturar` | trilha `rastro` | `{valor: bool, origem}` | `true` / `false` | `false` (o ataque de hoje) | JS/Python: aviso, conservado. C#: ignora (desenha sem saturar) |
| `miolo` | trilha `rastro` | `{valor: número, origem}` | 0 a 2 (o `hint_range` do shader) | 0,3 | o mesmo |
| `habilidade` | raiz | inteiro ou ausente | 1 a 999999 | ausente = golpe sem habilidade | JS/Python: aviso, conservado. C#: ignora |

**Regra com nome, só no padrão:** "rastro saturado" = `saturar: true`, `miolo: 0.05`, `forca: 1.0`, todos com origem "regra"; vale para as habilidades de `StrikeStyleOf` e para a 908. As outras: `false`, 0,3 e 1,6.

**De onde vêm os dados da regra:** a tabela "habilidade → cor, alfa, saturar" e "habilidade → clipe" (`AnimationRules.SkillClip`) é lida dos `.cs` pelo índice do servidor da bancada, como ele já lê o `Game.cs`. Um teste quebra se a leitura não achar nada. A tabela não mora em módulo de conta.

**Conta pura** `corViva(r, g, b) → [r, g, b]` (HSV; o alfa passa sem mudar):
- ida: `max`, `min`, `d = max − min`; `h = 0` se `d = 0`; senão `(g−b)/d`, `2 + (b−r)/d` ou `4 + (r−g)/d` conforme quem é o máximo; `h /= 6`; se `h < 0`, soma 1. `s = max == 0 ? 0 : d/max`; `v = max`;
- ajuste: `s' = min(1, s·1,6 + 0,1)`;
- volta: se `s' = 0`, o cinza; senão `h6 = (h·6) mod 6`, `i = floor(h6)`, `f = h6 − i`, `p = v(1−s')`, `q = v(1−s'f)`, `t = v(1−s'(1−f))` e a escolha por `i`.

Não entra cópia em `CompositionMath.cs`: a referência é o `WeaponTrail.Vivid` do próprio jogo, e a prova é feita no Godot. **Não verificado:** o algoritmo HSV acima foi escrito de memória; a rodada no Godot confirma ou corrige.

**Grupo no `esperado.json`:** `cor_viva` — lista de `{nome, rgba}` (o padrão 0,8/0,9/1/0,85; as 6 cores de `WeaponStrikeVfx.All`; `Wind`; `Ember`; `DeathStabVfx.Color`; um cinza; o vermelho puro; um matiz que dá a volta) → `rgba`. Rigor: contra o `WeaponTrail.Vivid` no Godot, até 1e-6 (o Godot calcula em float32). O `Program.cs` não lê este grupo.

## 2. F2-E2: bloco `clarao`

**O que existe no jogo** (`Vfx.cs`, `VfxNode.cs`, os `*Vfx.cs` das habilidades, `GraphicsSettings.cs`):
- a luz é um `OmniLight3D`: cor, alcance (3 nos golpes de alvo, 6 no Giratório e no Furioso), sem sombra; só existe no Alto e no Ultra;
- curva no tempo: `E0 · (1 − Ramp(t, a, b))` (por exemplo 1,6 de 0 a 0,2 s; o Combo com atraso);
- relógio: **tempo real** desde o nascimento do nó; não escala com a velocidade do golpe;
- ponto: fixo no mundo, no instante do disparo; não segue o herói;
- o "halo" são duas coisas: uma esfera que brilha (é **peça**, fica para a F2-E3) e o brilho de tela do Ultra (opção de gráficos, fora do formato).

**Decisão de desenho:** o `clarao` da E2 é **só a luz**.

**Campos do bloco** (uma trilha com `bloco: "clarao"`):

| Campo | Tipo | Unidade | Faixa | Sem o campo |
|---|---|---|---|---|
| `id`, `ligado`, `no_jogo_hoje`, `nota` | os de sempre | — | os de sempre | `nota` opcional |
| `quando` | `{evento, atraso_s}` ou `{em}` (a forma da rajada) | `atraso_s`: s do clipe a 1× (escala com o golpe); `em`: fração do clipe | −2 a 2; −1 a 2 | obrigatório |
| `onde` | `{ancora: id}` | — | âncora que existe | obrigatório; `contato` fica reservado (conservado, não desenhado) |
| `onde.seguir` | `{valor: bool, origem}` | — | `false`; `true` reservado para a E3 (conservado, não desenhado, com aviso) | `false` |
| `cor` | `{valor: "#rrggbb", origem}` | — | — | obrigatório |
| `alcance` | `{valor, origem}` | m do jogo | mais de 0 e até 20 (faixa de **formato**, não limite de qualidade) | obrigatório |
| `energia` | `{valor: CURVA, origem}` | energia da luz | valores de 0 a 16 (faixa de formato) | obrigatório |

**A CURVA** (forma comum, que serve também à peça da E3): `{tempo: "real_s", chaves: [[t, v], [t, v, "sai_cubica"], …]}`
- `t`: s de tempo real desde o disparo; 0 a 5; estritamente crescente; de 1 a 32 chaves;
- terceiro elemento opcional: `"linear"` (padrão) ou `"sai_cubica"`; vale para o trecho que **começa** naquela chave;
- `tempo` ausente = `"real_s"`; `"fracao_clipe"` fica reservado para a E3 (conservado, não desenhado, com aviso);
- nome reservado para a E3, só citado no `LEIA.md`: `repetir` (laço).

**Conta pura** (`pagina/curvas.js`, `pagina/clarao.js`, espelho em `CompositionMath.cs`):
1. `curva(chaves, u)`: `u ≤ t₀` → `v₀`; `u ≥ tₙ` → `vₙ`; senão o `i` com `tᵢ ≤ u < tᵢ₊₁`, `x = (u − tᵢ)/(tᵢ₊₁ − tᵢ)`, `f = x` (linear) ou `f = 1 − (1−x)·(1−x)·(1−x)` (produto nessa ordem, sem `pow`), resultado `vᵢ + (vᵢ₊₁ − vᵢ)·f`;
2. disparo (s do clipe): `acerto·duração + atraso_s`, ou `em·duração` (a regra da rajada);
3. idade real: `(t − disparo) / v` (o `Age` que já existe);
4. aceso: `0 ≤ idade ≤ t_última`; energia: `curva(chaves, idade)` quando aceso, 0 quando não;
5. fim (s do clipe): `disparo + t_última·v` (o `BurstEnd` com vida = `t_última`).

A posição é a âncora no instante do disparo: vem de quem chama (a pose), fora desta conta.

**Grupos no `esperado.json`:**

| Chave | Entrada | Saída | Rigor |
|---|---|---|---|
| `curvas` | `{nome, chaves, u}`: 1 chave; `u` antes da primeira, exatamente numa chave, depois da última; meio de trecho linear; meio de `sai_cubica`; o padrão atrasado do Combo; `u` negativo | `v` | igual |
| `clarao` | `{nome, acerto, duracao, atraso_s` ou `em, chaves, velocidade_do_golpe, t}` com v = 0,85, 1 e 1,8; `t` antes do disparo, no disparo, no fim exato e depois | `{disparo_s, idade_s, aceso, energia, fim_s}` | igual; se o C# exigir outra ordem de operações, até 1e-12 com o motivo escrito no `Program.cs` |

## 3. Arquivos por dono

**B (bancada):** `Tools/Bancada/**` e, em `Tools/Efeitos/TesteComposicao/`, o `gerar_esperado.mjs` e o `esperado.json`.

| Arquivo | E1 | E2 |
|---|---|---|
| `pagina/composicao.js`, `composicoes.py` | `saturar`, `miolo`, `habilidade`; versão menor 2 só quando usa algo novo; padrão das habilidades | bloco `clarao`: campos, validação, normalização |
| `testes/casos_composicao.json`, `validar_composicao.mjs`, `validar_composicao.py` | casos da versão 1.2 | casos do clarão |
| `pagina/cores.js` (novo) | `corViva` | — |
| `pagina/curvas.js`, `pagina/clarao.js` (novos) | — | conta e diagnóstico |
| `pagina/rastro.js`, `vfx.js`, `trilhas.js`, `editores.js` | desenho saturado, editor | marcador do clarão (esfera de raio `alcance`, opacidade proporcional à energia), trilha, editor |
| `pagina/efeitos_registro.js`, `perfis/efeito_ataque_fisico.json` | — | métricas do clarão (tudo "proposta") e `clarao.dispara` no contrato |
| `pagina/esperado.js`, `pagina/comparar_godot.js`, `perfis/tolerancias_godot.json`, `godot.mjs` | — | `claroes` no esperado e no medido; métricas e tolerâncias "proposta" |
| `servir.py`, `carregar.mjs`, `exportar.mjs`, `cli.mjs` | tabela habilidade → cor e clipe; `criar-composicao --habilidade` | — |
| `LEIA.md`, `VALIDACAO.md` | contrato e prova | contrato e prova |
| `Tools/Efeitos/TesteComposicao/gerar_esperado.mjs`, `esperado.json` | `cor_viva` | `curvas`, `clarao` |

**G (cliente):**

| Arquivo | E1 | E2 |
|---|---|---|
| `Client/Scripts/Effects/Composicao/EffectComposition.cs` | `TrailDef` ganha `Saturate` (padrão `false`) e `Core` (padrão 0,3), lidos só se existirem; `Skill` na raiz | `FlashDef`, `case "clarao"`; `seguir: true` e `tempo` diferente de `real_s` voltam como aviso, sem lançar |
| `Client/Scripts/Effects/Composicao/CompositionMath.cs` | — | `Curve`, `FlashEnergy`, `FlashLit`, `FlashEnd` (reusando `Age` e `BurstEnd`) |
| `Client/Scripts/Effects/Composicao/ComposedFlashView.cs` (novo) | — | a luz por `Vfx.Flash`; some sozinha |
| `Tools/Efeitos/TesteComposicao/Program.cs` | — | grupos `curvas` e `clarao` |
| `Tools/Efeitos/AjudanteComposicao.cs`, `Tools/Efeitos/composicao_godot.gd` | conferir `cor_viva` contra o `WeaponTrail.Vivid` | desenhar e medir `claroes`; ler com a `AttackTrailTable.Reload` uma pasta temporária com um arquivo 1.2 |

**Ninguém mexe** em `AttackTrailTable.cs`, `WeaponTrail.cs`, `Game*.cs` e `Vfx.cs`.

**Exceção registrada (2026-12-11):** depois da entrega dos agentes, a sessão principal acrescentou duas linhas em `AttackTrailTable.cs` (`Rest`), para o `LeftOut` anotar também o clarão e o `saturar`/`miolo` que os arquivos trazem. O que a tabela entrega ao jogo não mudou (só rastros); conferido pela regressão no jogo com a chave ligada e desligada.

**Ordem:**
1. Os dois partem deste contrato. B grava primeiro o contrato no `LEIA.md` (só texto).
2. Em paralelo: B faz validadores, casos, `curvas.js`, `clarao.js`, `cores.js` e, logo cedo, os grupos do `gerar_esperado.mjs`; G faz a leitura no `EffectComposition` e a conta no `CompositionMath` a partir das fórmulas acima.
3. G só liga os grupos novos no `Program.cs` depois de B gravar o `esperado.json`.
4. As medidas no Godot dependem de B ter o pedido e o esperado com `claroes`. Uma única rodada no Godot cobre a E1 e a E2, com o jogo do Diretor fechado; quem a roda é a sessão principal.

## 4. Critério de pronto

**E1**

| Comando | Tem de dar | Classe |
|---|---|---|
| `node Tools/Bancada/testes/validar_composicao.mjs` e `python -B Tools/Bancada/testes/validar_composicao.py` | 0 falhas; o mesmo veredito nos casos novos (campo válido; `miolo` 2,5 recusado; `saturar: "sim"` recusado; arquivo 1.1 continua 1.1 ao regravar) | erro objetivo |
| `node Tools/Bancada/cli.mjs criar-composicao --habilidade 902 --direita 903 --pasta <temporária> --json` | `ok: true`; 1 rastro; `saturar` true, `miolo` 0,05, `forca` 1,0 e a cor da habilidade, todos "regra"; janela do `SkillThrust` como "regra"; `versao_menor: 2` | erro objetivo (comparado com valores lidos do `.cs` por teste) |
| o mesmo com `--habilidade 906` | `saturar` false, `miolo` 0,3, `forca` 1,6, cor `Wind` | erro objetivo |
| `git status --porcelain Tools/Bancada/composicoes Client/Assets/Efeitos/Composicoes` | vazio | erro objetivo |
| `node Tools/Efeitos/TesteComposicao/gerar_esperado.mjs conferir` | em dia | erro objetivo |
| rodada no Godot (junto com a E2) | `cor_viva`: todas até 1e-6 | erro objetivo |
| aparência do rastro saturado | nada muda no jogo nesta fase | avaliação artística, quando o Diretor pedir |

**E2**

| Comando | Tem de dar | Classe |
|---|---|---|
| validadores JS e Python | 0 falhas; clarão válido; chaves fora de ordem, vazias ou com energia negativa recusadas; `onde.contato`, `seguir: true` e `tempo: "fracao_clipe"` conservados com aviso | erro objetivo |
| `dotnet run` do `TesteComposicao` (com `--artifacts-path` fora do repositório) | as 23 conferências de hoje mais `curvas` e `clarao`, todas ok | erro objetivo |
| `node Tools/Bancada/cli.mjs medir --composicao <teste com clarão> --json` | `clarao.dispara` (contrato); `clarao.atraso`, `clarao.sobra`, `clarao.apaga_de_repente` como aviso técnico provisório com a tolerância lida do perfil; `clarao.energia_max` e `clarao.duracao_s` como medida sem referência | conforme a coluna |
| `godot-pedido`, rodada no Godot em qualidade Alto, `comparar-godot` | instante até 0,5 ms; ponto até 1 cm; energia até 1e-6; aceso igual; nenhum nó sobrando no fim (contando as luzes); 0 erro objetivo. Tolerâncias "proposta" em `perfis/tolerancias_godot.json` | igualdades: erro objetivo; distâncias: aviso técnico |
| `AttackTrailTable.Reload(<pasta temporária com um arquivo 1.2 com saturar, miolo e clarão>)` pelo ajudante | os mesmos rastros do arquivo 1.1 equivalente; nenhuma "composição inválida" | erro objetivo |
| aparência | só o Diretor | avaliação artística |

## 5. O que não fazer

**Nas duas:** nenhuma mudança que o jogador veja; o adaptador novo não é chamado pelo jogo; não regravar as 6 composições gravadas nem as 6 exportadas; não subir a constante de versão do `Parse`; nenhuma função em C# sem caso no `esperado.json`; nenhum limite novo como "erro objetivo" fora dos itens de contrato.

**Na E1:** não ligar o saturado no rastro do ataque (muda a aparência: decisão do Diretor); não pôr cópia do `Vivid` em C#; não criar campo para borda, mão ou corte.

**Na E2:** não desenhar a esfera do halo (é peça, E3); não mexer no brilho de tela; não criar tremor nem pausa; não decidir se o ataque normal ganha clarão (decisão do Diretor).

## 6. Já fixado pensando na F2-E3 (peça, com a cópia da arma equipada)

| Decisão | Entra em | Por quê |
|---|---|---|
| A forma da CURVA (chaves com forma por trecho) | E2 | a peça (girar, orbitar, revelar, apagar, escala) usa a mesma |
| `tempo: "real_s"` ou `"fracao_clipe"` | E2 (só `real_s` funciona) | a arma que gira junto com o corpo anda no tempo do clipe; luz e partícula, no tempo real |
| `onde.seguir` | E2 (só `false` funciona) | a órbita em volta do herói segue a âncora |
| `repetir` (laço) | E3; na E2 só o nome reservado | órbita contínua |
| Âncora `heroi` (pé ou raiz, sem o balanço do osso) | E3 | centro da órbita |
| Teto de 8 trilhas | E3 | uma habilidade inteira chega a cerca de 8 blocos; subir é aditivo para o jogo |

**Não verificado pelo arquiteto:** o algoritmo HSV do Godot; a faixa 0 a 16 da energia no inspetor do Godot.
