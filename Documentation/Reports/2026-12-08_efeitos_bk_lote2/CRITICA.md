# Crítica: efeitos do Dark Knight, lote 2 (Golpe Mortal, 908) e fecho dos leves do lote 1 (2026-12-08)

Crítico do Projeto. Só leitura e medição: não abri o Godot e não alterei nada no projeto nem na cópia. Os quadros que tirei com ffmpeg estão em `C:\tmp\critico_efeitos\lote2\`.

Réguas:
- **Diretor:** "Quero já deixar as magias do BK pronta com animação e efeitos".
- **Ficha 10** (Golpe Mortal), em que a proposta de efeito é Hipótese.
- **#126:** o efeito sai a 32% do clipe.
- **DEC-143:** nada do MU original.
- **Fora desta conferência:** o corpo. Os filmes ainda usam o `SkillThrust`, e o `SkillDeathStab` será filmado na integração.

```
VEREDITO GERAL: APROVADO COM RESSALVAS (sem grave, sem médio).
  Golpe Mortal (908) ........ APROVADO COM RESSALVAS (leves abaixo; cor violeta vai ao Diretor como proposta)
  Leves do lote 1 ........... os três fechados
```

## Leves do lote 1 (filmes novos)

| Leve | Estado | Prova (minha) |
|---|---|---|
| N1. Linha verde nas costas do herói no Empalar | **Fechado** | `empalar_costas_zoom_r3.jpg`, quadros 12-19 |
| L2. Rastro do Descendente e do Ciclone | **Fechado** | `descendente_lado_q6a21.jpg` e `ciclone_lado_q6a21.jpg` |
| N3. Comentário do shader | **Fechado** | o cabeçalho de `vfx_brilho_frente.gdshader` agora diz "Usado SÓ como a passada fraca de raio-x" |

- **N1:** as costas do herói ficaram limpas. O verde que resta é a própria lança na mão dele e a luz no chão.
- **L2:** o rastro do Descendente sai laranja-dourado e o do Ciclone azul-ciano, os dois saturados.
- **Horários.** As refilmagens do Descendente de lado (18:54:53) e do Ciclone de lado (18:55:19) são posteriores a todo o código desses golpes.
  - A do Empalar de costas é das 18:47:59. Ela vem depois da correção em `WeaponStrikeVfx.cs` (18:44:21), mas 10 s antes da última gravação de `Vfx.cs` (18:48:09) e antes de `WeaponTrail.cs` (18:50:55).
  - O filme mostra exatamente a correção afirmada. Por isso não peço refilmagem, mas aviso que esse filme não é, com prova, do último código.

## Golpe Mortal: respostas

**1. Separa-se da Estocada e do Empalar nas três vistas? Lê como o mais forte?**
- **Separa-se, sim, nas três vistas** (`lado_a_lado_estocadas_*` e `mortal_{lado,frente,costas}_q16a31.jpg`).
  - **De lado:** uma broca de dupla espiral do herói ao alvo, com cata-vento no peito. Estocada e Empalar são dardo e lança lisos.
  - **De frente:** um cata-vento lilás girando sobre o alvo, com faíscas em leque. A Estocada é um anel azul e o Empalar um anel com luz verde.
  - **De costas:** a espiral vista de ponta vira um novelo lilás girando sobre o alvo. Separa-se pela forma, mas lê mais como "rabisco" do que como "broca" (leve, **D2**).
- **"O mais forte dos três": só de lado.** De lado é claramente o mais elaborado.
  - De frente e de costas tem força parecida com a do Empalar, cuja luz verde no chão é mais vistosa que a lilás.
  - Não vejo defeito, porque a ficha não pede isso. Fica uma ideia abaixo.

**2. Vizinhos: simulação, e no jogo de hoje nada aparece.** **Confirmado no código.**
- `ShowSkillEffect` só recebe vizinhos quando `many` é verdadeiro (`Game.Skills.cs:304` e `:322`, `many ? StruckNeighbors(...) : null`).
- `many = ClassicSkills.HitsMany(...)`, e o 908 é `SkillType.Basic` (`SkillCatalog.cs:139`). Pelo `ShapeOf`, isso dá `Single`, então `HitsMany` é falso e a lista de vizinhos vai nula.
- O PvP (`Game.Pvp.cs:67`) não passa vizinhos.
- **A prova está marcada como simulação:**
  - o título das folhas diz "SIMULACAO da D3";
  - o `lado_a_lado` diz "simul. D3";
  - o `medidas.txt` diz "SIMULACAO da D3 (a regra de hoje e alvo unico)".
- Sem vizinhos, nada passa de 0,61 a 0,72 m do alvo.

**3. As duas discordâncias com a ficha.**
- **A cor violeta, em vez de branco-esverdeado.** Concordo com o motivo: o verde-jade agora é do Empalar, e colar nele seria pior.
  - **O violeta sozinho não lê "vento".** Lê "magia". Quem diz "vento" aqui é a forma: espiral girando e cata-vento.
  - Na tela, o violeta sai **lilás-claro, quase branco**, porque o aditivo soma o chão. Na prática, fica perto do "branco" da ficha.
  - Atenção: o violeta (0,6/0,4/1) já é a cor do Espírito Maligno do mago (`Game.Skills.cs:587-595`). O risco de confusão é baixo (outra classe, efeito em volta do herói), mas existe.
  - Como é identidade visual, a cor vai ao Diretor como proposta.
- **A espiral chega em 0,06 s, em vez de 0,15 s.** Concordo. O efeito já nasce no impacto (#126). Correr 0,15 s até o alvo faria o golpe "chegar" depois do dano, e o tempo da ficha é Hipótese. A 60 qps são ~4 quadros: lê como estocada rápida, e a espiral continua girando até 0,42 s.

**4. Cópia do MU?** Não.
- A forma é toda feita em código: `Vfx.Helix`, `Vfx.Pinwheel`, `Vfx.Lance`, esfera e faíscas.
- Não há textura nem carga de arquivo em `DeathStabVfx.cs`.
- Espiral em volta de uma estocada é uma ideia genérica, e é a da própria ficha.
- Não comparei com quadros dos vídeos do MU, que não saem de `Research/VideosMU`.

**5. De lado, os vizinhos cobrem o fio de vento.** **Confirmo** (`folha_golpe_mortal_lado_vizinhos.jpg`, +0,07 a +0,23 s).
- Os vizinhos ficam alinhados na profundidade da tela, e o fio do alvo até eles passa por trás e pela frente dos corpos.
- Aparecem só os cata-ventos pequenos e as faíscas neles.
- De frente o fio lê bem: as linhas brancas horizontais até os dois vizinhos.
- É simulação e depende da D3. Leve (**D3**), só se a D3 for aprovada.

**6. Qualidade, custo e primeiro golpe.**
- **Baixo e Médio:** lê igual. Some só a luz e metade das faíscas (`folha_golpe_mortal_lado_baixo.jpg`).
- **Custo** (`custo.csv`, que resumi por fase):
  - a GPU fica entre 7,1 e 7,4 ms em todos os casos, igual à Estocada com 10 cópias (7,2);
  - criar leva 2,0 ms com 1 cópia, 4,1 com 10 e 6,1 com 10 cópias e 2 vizinhos, contra 5,4 da Estocada com 10;
  - sobras: zero;
  - a medida serve: base de 9,7 a 11,9 ms e a primeira, com base alta, foi descartada e guardada.
- **Primeiro golpe da sessão (29,8 ms):**
  - O `Prewarm` cobre o Mortal: `Vfx.cs:194` monta o `DeathStabVfx` com um vizinho e o desenha apagado.
  - Mas a mesma fase tem **31,4 ms antes do golpe**, sem efeito nenhum (`Mortal_0viz_1x_antes`, máximo). Então os 29,8 ms estão dentro do engasgo do próprio jogo, e criar custou só 2,0 ms.
  - Não há prova de que o tranco seja do efeito. É o mesmo padrão do lote 1: o primeiro caso medido sempre perto de 28-32 ms.
  - Diagnóstico sugerido: medir uma fase "antes" mais longa, ou o primeiro golpe da sessão contra o segundo, com o mesmo efeito.

## Conferido e certo

- **Tempo:** nasce no quadro 21, a 33,3% do `SkillThrust`. O quadro anterior está a 31,25%.
- **Duração:** some em 0,53 s.
- **Herói morto** no quadro 9: nada nasce.
- **Alvo a 6 m:** a broca, com no máximo 2,6 m, nasce perto do alvo ("alcance 6,30 m"). Perto do herói fica só o rastro (`folha_golpe_mortal_longe.jpg`). No filme, o alvo fica na sombra da árvore e na beira do quadro (leve de prova).
- **Duas passadas:** a fraca começa a 1 m do herói. De costas, o herói não fica riscado (`mortal_costas_q16a31.jpg`).
- **Horários:**
  - o último código do efeito é `DeathStabVfx.cs`, das 18:56:39;
  - todas as tomadas do lote 2 começam entre 18:57:15 e 19:01:21;
  - o custo é das 19:02 e 19:06.
- **O que não posso provar pelos horários:** a DLL atual é das 19:09:32, recompilada depois da tua mudança em `ClassicSkills.cs` (19:09:18). Então não consigo provar pela DLL qual compilação as tomadas usaram.

## Defeitos graves

Nenhum.

## Defeitos médios

Nenhum.

## Defeitos leves

- **D1. A cor violeta lê "magia" mais que "vento"** e repete a cor do Espírito Maligno. Na tela sai lilás-claro. Vai ao Diretor como proposta.
- **D2. De costas, a espiral vista de ponta vira um novelo.** Sugestão (ideia): de costas, mostrar mais o fio do eixo e menos a espiral, ou dar à espiral um passo mais longo, para ela ler como "parafuso" e não como "rabisco".
- **D3. Vizinhos de lado:** o fio fica escondido pelos corpos. Só importa se a D3 for aprovada.
- **D4. Prova:**
  - o filme "longe" tem o alvo na sombra e na beira do quadro;
  - o Empalar de costas do lote 1 foi refilmado 10 s antes da última gravação de `Vfx.cs`.
- **Herdados do lote 1:** o clarão a 1,0 m fixo e o tranco do primeiro golpe, que continua não atribuído.

## Ideias (são ideias)

- **Para ler "o mais forte" de frente e de costas:** um anel de vento curto (0,1 s) que se abre em volta do peito do alvo, no plano do cata-vento. Ou um tremor de 2 quadros na câmera, só no Mortal.
- **Se o Diretor quiser "cor de vento" fiel à ficha:** branco com miolo lilás, em vez de violeta saturado. Aproveita o que já sai na tela e se afasta do Espírito Maligno.

## Não conferi

- O `SkillDeathStab` com o efeito. Os filmes são do `SkillThrust`; vai na integração.
- O Mortal com alvo longe de frente e de costas, e o Baixo e o Médio de frente e de costas.
- Parede e árvore. O filme "longe" mostra o alvo sob a árvore: a passada forte some e a fraca aparece, mas está escuro demais para eu afirmar.
- O caminho online.

## Só melhora com crédito

Nada.

## Decisão do Diretor necessária

- A cor do Golpe Mortal: violeta (proposta) ou o branco-esverdeado da ficha. É identidade visual.
- A D3 (alvo único ou com vizinhos). O efeito já está pronto para as duas.
