# Caminhada do herói refeita — medidas antes e depois (2026-12-09)

Queixa do Diretor: o herói "mancava" andando; o joelho não dobrava direito. Causa medida: a passada pedida (92 cm por
passo, 0,833 s por ciclo a 2,2 m/s) era longa demais para a perna do modelo (84,6 cm do quadril ao tornozelo, tornozelo
a 13,7 cm do chão). O pé de trás só era alcançado com a perna travada esticada no limite do `two_bone` (alcance 0,9985),
e o joelho ia de 36° a 6° e voltava em dois quadros (700 °/s).

Arquivo candidato (fora do jogo, fora do git): `Tools/Bancada/saida/candidatos/hero_knight.glb`. Só `Walk`, `Walk2H`
e `WalkDual` mudaram. O jogo continua com o arquivo antigo até o Diretor aprovar.

## Antes × depois (as duas pernas)

Medido no arquivo, pelas chaves do arquivo (interpolação linear, como o jogo toca), 240 amostras por ciclo, com as
contas da Bancada de Animação (`contas.js`). 0% = o calcanhar toca o chão. Antes, as duas pernas eram diferentes;
depois, elas são iguais (com diferença de 0,01°).

| Medida | Alvo | Antes E | Antes D | Depois E = D |
|---|---|---|---|---|
| Ciclo | par | 25 quadros, 0,833 s (144 passos/min) | — | **22 quadros, 0,733 s (164 passos/min)** |
| Alcance máx. fora do contato (4–96%) | ≤ 0,995 | 0,9985 (no limite) em 62% | 0,9985 em 59% | 0,9959 em 4% (fim da janela do contato); 0,995 ou menos de 6% a 94% |
| Joelho travado reto (< 7°) | 0% | 7% do ciclo | 9% | **0%** |
| Contato | ≤ 10° | 17,5° | 14,9° | **8,0°** (alcance 0,9976: é a exceção do contato) |
| Pico do apoio (resposta à carga) | 12–22° | 36,7° | 35,8° | **17,0°** (a 13%) |
| Meio/fim do apoio | 3–12° | 21,9–35,6° | 24,2–38,8° | **12,0°** de mínimo, a 36% (ver nota 1) |
| "Morros" no apoio | 1 | 2 | 2 | **1** |
| Saída do chão | 30–45° | 7,8° a 56% | 13,7° a 57% | **32,4° a 55%** |
| Pico do balanço | 55–68° | 53,2° | 54,0° | **59,1°** |
| Velocidade máx. do joelho | ≤ 400 °/s | 700 °/s | 693 °/s | **334 °/s** (a 79%, esticando para tocar o chão) |
| Simetria D × E meio ciclo depois (chaves) | ≤ 1° | 9,5° (ciclo ímpar) | — | **0,01°** |
| Ponta do pé no chão, velocidade para trás | 2,2 m/s ± 5% | 1,37–2,42 | 1,88–2,22 | **2,17–2,24** com o pé plano (9–49%); 2,02–2,30 nos 6% antes de o pé sair (nota 2) |
| Escorregão por apoio (`medir2.py`, nas chaves) | 0 | E 0,03 cm, D 0,00 cm | — | E 0,00 cm, D 0,00 cm |
| Quadril (osso Hips), altura | não descer mais que antes | 96,3–100,3 cm (4,0 cm de sobe e desce) | — | **96,8–102,7 cm** (5,8 cm; 2 altos e 2 baixos por ciclo) |
| Calcanhar sobe antes de o pé sair | sim | a 33% | a 33% | a 40%; o pé sai a 55%, com o calcanhar a 44° |
| Joelho para a frente (mínimo, cm) | > 0 | 1,9 | 1,9 | 2,7 |
| Sola mais baixa (`medir.py`) | ≥ 0 | −0,0 / 0,1 cm | — | −0,0 / 0,1 cm; o pé sobe até 13,5 cm no balanço (antes 4,8: ia arrastando) |

Nota 1. O alvo pedia 3–12° no meio do apoio e alcance de no máximo 0,995. Abaixo de uns 11,5° de dobra, o alcance passa
de 0,995. Por isso o mínimo ficou em 12°, a 36%. Em 25% ele ainda está em 14° (descendo da resposta à carga), e em 45%
já está em 19°, porque a dobra antes de o pé sair começa ali. Pela mesma conta, um contato com 10° ou menos sempre fica
acima de 0,995: a exceção do contato vale de 96% a 4% do ciclo.

Nota 2. Nas chaves, a ponta do pé está no chão, a 2,36 cm. Nos últimos 2 ou 3 quadros antes de o pé sair, o calcanhar
sobe rápido (de 17° para 44° em cerca de 0,04 s). Entre uma chave e a outra, a interpolação deixa a ponta afundar até
0,4 cm (até 1,95 cm de altura) e a velocidade dela sai da faixa de ±5% (−8% e +5%). O antes tinha a mesma ponta a
1,9 cm e uma faixa maior. Gravar a 60 q/s não resolve: o jogo importa a 30 q/s (`animation/fps=30` no `.import`).

## Joelho a cada 5% do ciclo (graus)

| % | 0 | 5 | 10 | 15 | 20 | 25 | 30 | 35 | 40 | 45 | 50 | 55 | 60 | 65 | 70 | 75 | 80 | 85 | 90 | 95 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Antes E | 17 | 31 | 34 | 37 | 35 | 30 | 24 | 23 | 29 | 35 | 34 | 14 | 6 | 11 | 33 | 49 | 53 | 44 | 24 | 8 |
| Antes D | 15 | 28 | 33 | 36 | 34 | 31 | 25 | 25 | 32 | 38 | 38 | 23 | 6 | 12 | 37 | 51 | 53 | 43 | 21 | 6 |
| Depois E = D | 8 | 11 | 15 | 17 | 16 | 14 | 13 | 12 | 14 | 19 | 26 | 33 | 43 | 54 | 59 | 54 | 43 | 32 | 22 | 12 |

O pé sai do chão a 55%. Antes ele saía a 55–57%, com o joelho travado em 6° logo depois.

## O que mudou no gerador (`Tools/Blender/heroi/`)

- `movimentos.py`, caminhada (`walk`):
  - O joelho segue uma curva de gente, `WALK_KNEE`: 8° no contato, 17° aos 13%, 12° aos 36%, 33° na saída (55%),
    60° aos 70% e estica de novo para tocar o chão.
  - O resto se ajusta a essa curva:
    - O pé de apoio fica plano no chão e anda para trás a 2,2 m/s.
    - A altura do quadril sai do joelho de apoio, do contato até 45% do ciclo (`_walk_hip_y`). De 45% até o outro pé
      tocar, uma curva suave liga as duas pontas.
    - No fim do apoio, o calcanhar sobe girando na ponta do pé o quanto o joelho pede (`_walk_lift`), com uma subida
      mínima a partir de 34% (`_walk_heel`).
    - No balanço, o pé vai para a frente pelo mesmo caminho de antes, e a altura dele sai da dobra pedida do joelho.
  - `WALK`:
    - 22 quadros em vez de 25. A passada cai de 92 para 81 cm por passo, na mesma velocidade de 2,2 m/s.
    - Pé no chão 55% do ciclo (era 57%).
    - Centro do apoio 7,6 cm mais à frente (`x_off` passou de −0,07 para +0,02). Com o centro antigo, o calcanhar teria
      de subir mais de 80° para o pé de trás ser alcançado.
  - Sem mudança: giro da bacia (±8°), peito, cabeça, braços, armas e ombros. Eles seguem a nova fase do mesmo jeito que
    antes. `walk_2h` e `walk_dual` só passam o `rig` adiante.
  - Os clipes de caminhada levam `rig=True` em `CLIPS`.
- `rig.py`: a conta do pé que estava dentro de `solve` virou o método `foot()`, com a mesma conta. Entraram dois
  ajudantes que só a caminhada usa, `hip_joint()` e `leg_reach()`. Prova: os 27 outros clipes do gerador (Run, Run2H e
  RunDual inclusive) e os 3 de caminhada antigos, regerados com o `rig.py` novo, saem **idênticos** aos do jogo
  (diferença máxima 0,0).
- `gerar.py`: passa o `rig` para os clipes com `rig=True`. O cabeçalho agora aponta para `trocar_clipes.py`.
- `trocar_clipes.py` (novo): troca só os clipes pedidos no próprio `.glb` do jogo. Ver abaixo por que não usar o
  `gerar.py` e como conferir o arquivo.

### Por que não o `gerar.py --manter`

O `hero_knight.glb` do jogo não é uma saída pura do `gerar.py`: `Buff2H`, `SkillSpin2H`, `Hit2H` e `Death2H` vieram
depois, pelo `gerar_2h.py` da rodada 3. Além disso, o `gerar.py` regrava todas as animações e o nó da arma. Com
`--sem-pegada`, as mãos perderiam a arma nos três clipes. O `trocar_clipes.py` parte do arquivo do jogo e recalcula a
pegada só para a cinemática inversa (diferença para o nó `Weapon_` do arquivo: 8e-08). Ele põe dados novos só nas três
animações, no mesmo lugar e com o mesmo nome, e tira do buffer só os dados antigos delas.

### Prova de que o resto do arquivo é igual

Comando: `python trocar_clipes.py <jogo.glb> <candidato.glb> --conferir --trocados=Walk,Walk2H,WalkDual`

- O JSON é igual, fora `accessors`, `bufferViews`, `buffers`, `animations` e os índices renumerados. Isso cobre nós,
  pele, materiais, texturas, malhas e cenas.
- Os 71 blocos de malha e pele são iguais byte a byte.
- As 10 imagens são iguais byte a byte.
- A lista de clipes é a mesma, na mesma ordem (34).
- Os 31 clipes não trocados são iguais chave a chave: diferença máxima 0,0.

Antes da troca, o mesmo script regerou com o gerador antigo os 30 clipes que o `movimentos.py` faz, e todos saíram
idênticos aos do jogo. Ou seja, a cadeia reproduz o arquivo do jogo exatamente.

## Conferências que já existiam (Walk, Walk2H, WalkDual: antes → depois)

- `medir.py`:
  - Cotovelo, abertura e frente do braço, punho, lâmina e posição no cabo: iguais (diferença de até 0,2°).
  - Tronco 4,4–5,7° → 4,5–5,7°. Olhar igual.
  - Ponta da espada a 18,7–39,0 cm do chão → 19,3–41,5 cm (o quadril ficou mais alto).
- `medir2.py` (Walk):
  - Giro dos ombros 16,1 → 16,0°; bacia 16,0 → 15,9°.
  - Braço contra a perna oposta: correlação 0,94 → 0,95, com o mesmo atraso.
  - Sobe e desce da cabeça e do peito: 4,0 → 5,8 cm.
- `medir_armas.py` (WalkDual, Walk2H):
  - Punhos, cabo na palma, pele dentro do cabo e "palma fora do cabo" (0 quadros) iguais.
  - Deslize 0%.
- `bracos.py`:
  - Total de medidas fora do limite: 114 → 97 (o ciclo tem menos quadros).
  - Os avisos que já existiam continuam os mesmos e do mesmo tamanho: no Walk2H, a abertura e a rotação do ombro
    esquerdo e a manopla entrando no saiote; no WalkDual, a manopla com até 2,5/2,6 cm, que caiu para 2,5/2,3.
  - Único que subiu: no Walk, a manopla direita entrando na armadura foi de 1,6 para 2,0 cm. Ainda "ok", mas está no
    limite.
- Punho cedendo para alcançar a lâmina (`gerar`): Walk até 12,7°, WalkDual 15,5° e 16,0°. São iguais aos de antes.

## O jogo e a duração nova

O jogo lê os trechos abaixo (`Game.Players.cs`, `Game.cs`). Nenhum código foi alterado.

- `ClipSpeedsOf` usa 2,2 m/s para o herói, não a duração do clipe. A velocidade de chão do clipe continua 2,2 m/s
  (`medir.py`: "desliza 0%").
- `StartPhasesOf` diz em que fase o andar começa: 0,27 para o Walk. No clipe antigo, o pé direito passa pelo esquerdo a
  28,2% do ciclo; no novo, a 27,3%. Não precisa mudar.
- `ToWalkBlend` (0,22 s) e `StartBlend` são em segundos. A troca para o andar passa a durar 30% do ciclo, contra 26%
  antes. Não precisa mudar.
- Os outros heróis medem a velocidade do próprio clipe (`WalkInPlace`) e não dependem desta duração.

## Run (só medido, não mexido)

`Run` no arquivo do jogo: 21 quadros (ímpar).

| Medida | Esquerda | Direita |
|---|---|---|
| Joelho | 6,3–120,3° | 6,3–120,1° |
| Travado reto (< 7°) | 10% do ciclo | 10% do ciclo |
| Alcance | 0,9985 (no limite) a 29% | 0,9985 a 37% |
| Velocidade máx. do joelho | 1230 °/s | 1168 °/s |

- Simetria: 13,9° de diferença.
- Ponta do pé no apoio: 4,12–4,77 m/s (critério antigo: 3,27–4,82).
- Quadril: 90,3–97,1 cm.

Mexer nele é decisão do Diretor.

## O que não foi conferido e riscos

- **Ninguém olhou ainda.** Não houve imagem, Godot nem jogo. A conferência visual fica para a Bancada.
- **Cadência visivelmente mais rápida:** 144 → 164 passos/min. Com a velocidade fixa em 2,2 m/s, esta perna não
  alcança um passo de 92 cm sem travar. Com 24 quadros, o quadril teria de descer abaixo do mínimo de hoje (até
  92–95 cm). Se o Diretor quiser o passo mais lento, a outra saída é mudar a velocidade de andar do servidor, e isso é
  decisão dele.
- **Sobe e desce maior:**
  - O corpo sobe e desce 5,8 cm por passo, contra 4,0 cm antes. A cabeça e o peito acompanham.
  - No meio do apoio, o quadril fica na altura de quando ele está parado (102,7 contra 102,5 cm). É mais ereto, mas
    pode ler como "quicando".
  - O mínimo não desceu (96,8 contra 96,3 cm).
- **Calcanhar rápido no fim do apoio:** sobe de 17° a 44° em cerca de 0,04 s. Ver a nota 2: a ponta afunda até 0,4 cm
  entre as chaves.
- **Manopla no limite:** no Walk, a manopla direita entra 2,0 cm na armadura, que é o limite.
- **Medida da Bancada:** a medida com as contas da Bancada (`contas.js`) foi feita fora da pasta da Bancada, com uma
  cópia ampliada da ferramenta (`marcha3.mjs`). Nada em `Tools/Bancada/pagina` foi tocado.
- **Os outros heróis** (Elf, Wizard etc.) não receberam a caminhada nova.
