# Conferência do Crítico, rodada 2: movimentos das habilidades do Dark Knight (2026-12-08)

Candidato: `C:\tmp\heroi_hab\hero_knight_hab7.glb` (md5 `dbefdbbbdc376ab5ef9f51019e5643fd`). O `pegadas.json` é idêntico ao do projeto.
As minhas medidas e folhas estão em `C:\tmp\critico_hab2\` (`pose.py`, `maoE.py`, `pares.py`, `imp.py`, `tri_lado.png`, `tri_frente.png`, `par_estoc.png`, `par_corte_def.png`).
Sem Godot e sem Blender: medi o glb em Python e tirei os quadros dos filmes com ffmpeg.

## Veredito geral: APROVADO COM RESSALVAS, com uma condição para o Furioso

Os três graves da rodada 1 fecharam e não há regressão. O Furioso só pode entrar quando o cliente usar o impacto aos 0,50 s, e não a fração 0,32 de hoje.

| Id | Clipe | Decisão |
|---|---|---|
| 901 | SkillDown | entra |
| 907 | SkillRage | entra com condição (fração de impacto 0,4167 implementada no cliente) |
| 902 | SkillThrust | entra |
| 908 | SkillDeathStab | entra |
| 910 | SkillImpale | entra com ressalva (lê perto do Descendente e do Furioso) |
| 903 | SkillUp | entra |
| 904 | SkillCyclone | entra |
| 906 | SkillSpin | entra |
| 905 | SkillSlash (uma mão) | entra |
| 909 | Buff | entra com ressalva (é o Buff genérico; não é movimento próprio) |
| 911 | SkillDefense | entra com ressalva (sem prova com escudo) |
| - | SkillSlash2H, SkillImpale2H | não entram hoje (guardados para quando a #179 entrar) |

## Os três graves da rodada 1

1. **O salto do Idle no Corte e no Empalar: fechado.** Os 11 clipes começam e terminam a 1,8 cm do Idle e a 43,9 cm do Idle2H (`pose.py`); a diferença entre o início e o fim é 0,0 cm em todos.
2. **A mão esquerda no ar: fechado.** A distância entre as mãos fica no mínimo em 61,3 cm (Corte e Empalar), então a mão esquerda está livre e não finge segurar um cabo. `bracos.py`: 0 medidas fora nos seis clipes que mudaram.
3. **O Golpe Mortal igual à Estocada: fechado.** No impacto, as poses diferem 32,3 cm na mão direita, 16,5 cm na cabeça e 30° no antebraço. A mão fica a 148 cm de altura, contra 116 na Estocada. Nos filmes (`par_estoc.png`) é outro golpe: o braço esticado na altura da cabeça, com o tronco torcido.

## Defeitos graves

Nenhum, desde que a condição abaixo seja cumprida.

- **Condição:** com a fração de 0,32 que o cliente usa hoje, o impacto do Furioso sairia aos 0,384 s. Nesse momento a lâmina ainda está parada no alto: a mão está a 199–201 cm entre 0,20 e 0,43 s. O efeito e o dano sairiam antes do golpe descer, o que seria um defeito grave visível. O Furioso só entra junto com a fração por clipe.

## Defeitos médios

- **Empalar × Descendente × Furioso: são três golpes, mas o Empalar por pouco.**
  - A preparação se distingue (`tri_lado.png`, `tri_frente.png`): o Descendente sobe a lâmina na vertical sobre a cabeça; o Furioso sobe atrás da cabeça e segura uns 0,23 s; o Empalar recua a lâmina na horizontal, na altura do ombro.
  - O que se vê mais tempo, porém, é a pose segurada depois do impacto, e ali o Empalar fica quase igual aos outros dois (`imp.py`): contra o Descendente, mão a 17,5 cm e antebraço a 6°; contra o Furioso, mão a 19,5 cm e 18°.
  - O Empalar e o Furioso convivem no mesmo herói (o Furioso é do cavaleiro e o Empalar vem de qualquer haste), então a semelhança aparece no jogo.
  - **Ideia, sem tirar a mão esquerda do lugar:** terminar o Empalar com a lâmina paralela ao chão, na altura do quadril, apontada para a frente, com o joelho da frente mais dobrado e o braço esticado. É a linha de uma lança, diferente da lâmina para baixo dos dois cortes e da estocada alta do Mortal. Outra opção: depois do impacto, girar o punho e puxar de volta ("arrancar"), o que muda a pose segurada.
- **A Defesa segue sem escudo.** Mesmo assim, a pose lê como guarda: espada em pé na frente do rosto e punho esquerdo erguido longe do peito, montada aos 0,23–0,27 s e segurada até os 0,70 s (`par_corte_def.png`). Como a habilidade só existe com escudo, a prova com escudo continua faltando, assim como saber se o jogo mostra o escudo.
- **A Fortaleza Maior é o Buff antigo.** Distingue-se do Ascendente, mas o Diretor pediu um movimento próprio para cada habilidade.

## Defeitos leves

- **O Corte termina com a lâmina baixa para o lado,** parecido com o fim do Ciclone (diferença de 24 a 31 cm e 28 a 37° no antebraço). A preparação separa os dois: o Corte vem do alto, na diagonal; o Ciclone varre na horizontal. Passa.
- **O pé desliza nos clipes antigos que não mudaram:** 6,0 cm na Estocada e 5,5 cm no Descendente. Já estava assim quando foram aprovados.

## O Furioso com o impacto aos 0,50 s

Pela minha medida da mão direita, a lâmina sobe entre 0 e 0,20 s, segura no alto de 0,20 a 0,43 s e desce de 0,43 a 0,50 s (de 201 para 93 cm em 0,07 s). Depois segura embaixo até os 0,83 s.
- Nos filmes, o "segura" no alto aparece em três quadros seguidos e a descida é seca. Agora lê como um golpe pesado.
- O pé de apoio desliza 3,1 cm (antes, 17 e 20 cm).
- O segurar dura 0,23 s, mais que os 0,16 s declarados; está a favor.

## Base e regressão

- **Base com diferença 0:** conferi com `iguais.py`, projeto contra hab7. Os 22 clipes antigos dão 0, menos o SkillSlash (reescrito de propósito). Idle, Walk, Run e os conjuntos ficam iguais.
- **Regressão:** nenhuma. Contra o hab6, mudaram só Cyclone, DeathStab, Defense, Impale, Rage e Slash. Descendente, Estocada, Ascendente, Giratório e Buff ficaram idênticos.
- **Ciclone:** torção do antebraço de -69° a +59° (antes ±85°) e pé deslizando 0,8 cm. Melhorou.
- **Torção:** nenhum dos seis clipes que mudaram passa de 69°.

## Não conferi

- O jogo rodando: o blend real da entrada e da saída do golpe não foi visto.
- A Defesa com escudo.
- As variantes 2H, que não entram hoje e não reconferi.
- Os efeitos.

## Decisão do Diretor necessária

- Se o Empalar, que se distingue só pela preparação, basta como movimento próprio, ou se pede o fim na linha da lança.
- Se a Fortaleza Maior precisa de movimento novo.
