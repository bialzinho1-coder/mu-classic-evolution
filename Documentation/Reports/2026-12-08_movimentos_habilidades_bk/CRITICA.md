# Conferência do Crítico: movimentos das 11 habilidades do Dark Knight (2026-12-08)

Candidato: `C:\tmp\heroi_hab\hero_knight_hab6.glb` (md5 `ca42b280d46f3051f00068af7e5ef89d`). Modelo do projeto usado na comparação: `Client/Assets/Models/hero_knight.glb` (md5 `b23580df704aaf6b8526c9bd2282c067`, a corrida C_ombros3 já integrada).
As minhas medidas e folhas estão em `C:\tmp\critico_hab\` (`iguais.txt`, `maos.py`, `pose.py`, `pares.py`, `rage.py`, `pl_*.png`, `l_*.png`).
Não rodei o Godot nem o Blender. Trabalhei só com o glb em Python, os filmes (ffmpeg) e o código.

## Veredito geral: REPROVADO para integrar como está

Há três defeitos graves. Dois deles (Corte e Empalar) vêm de o jogo de hoje não ter o sistema de posturas (#179). Os outros oito clipes podem entrar, com ressalvas.

| Id | Clipe | Decisão |
|---|---|---|
| 901 | SkillDown (igual) | entra |
| 907 | SkillRage (novo) | entra com ressalva |
| 902 | SkillThrust (igual) | entra |
| 908 | SkillDeathStab (novo) | não entra (não é um movimento próprio) |
| 910 | SkillImpale (novo) | não entra no jogo de hoje |
| 903 | SkillUp (igual) | entra |
| 904 | SkillCyclone (novo) | entra com ressalva |
| 906 | SkillSpin (igual) | entra |
| 905 | SkillSlash (reescrito) | não entra no jogo de hoje |
| 909 | Buff (igual) | entra com ressalva (não é um movimento próprio) |
| 911 | SkillDefense (novo) | entra com ressalva |

## Defeitos graves

1. **O Corte (SkillSlash) e o Empalar (SkillImpale) começam e terminam na pose de duas mãos.** O jogo de hoje não tem essa pose.
   - **Prova (`pose.py`):** o primeiro e o último quadro dos dois ficam a 1,0–1,4 cm do Idle2H e a 44,9–45,1 cm do Idle. Os outros nove clipes ficam a 1,8 cm do Idle.
   - **No jogo de hoje** o herói está sempre no Idle de uma mão, porque o sistema de posturas (#179) não está ligado no cliente: não há referência a Idle2H, IdleDual nem pegadas em `Client/Scripts`. Ao usar o golpe, as mãos saltam 45 cm para a pose de duas mãos e saltam de volta no fim.
2. **No Corte e no Empalar, a mão esquerda fica no ar, segurando nada.**
   - **Prova (`maos.py`):** a mão esquerda anda rígida junto da arma o clipe todo, 20,6 cm abaixo da guarda no eixo do cabo. A direita fica a 8,9 cm.
   - A espada do jogo (`Weapon_Sword.002`) tem empunhadura de 11,3 cm (`medidas_2maos.txt`). A mão esquerda fica, portanto, cerca de 9 cm além do pomo, fechada no vazio, nos 31 quadros do Corte e nos 28 do Empalar.
   - O gerador do próprio especialista avisa: "SkillSlash: a lâmina cedeu até 48 graus em 21 quadros; a mão esquerda não alcançou o cabo por até 1,1 cm"; "SkillImpale: a lâmina cedeu até 33 graus em 16 quadros". Os filmes não mostram isso porque foram feitos com espadão e lança presos fora do jogo, pela ferramenta `armas_jogo.gd`.
   - **"Conforme a DEC-172" é verdade no papel, mas não no jogo.** As 4 armas do Corte são de duas mãos (Espada Gigante, Espada de Cristal, Machado do Dragão do Caos, Quebra-Trevas), mas a DEC-172 diz "Não implementado". No código de hoje, o Corte vem da arma 904 (Espada Soberana das Trevas, `IsTwoHanded` verdadeiro) e o Empalar das lanças 25–27. O cliente, porém, mostra a espada de uma mão na pegada de uma mão.
   - **Sugestão:** manter o SkillSlash antigo, de uma mão, até a #179 entrar, e guardar o novo como SkillSlash2H. O mesmo vale para o Empalar.
3. **O Golpe Mortal (SkillDeathStab) é a Estocada com outra preparação.**
   - **Prova (`pares.py`):** no quadro do impacto, as duas poses diferem 3,8 cm na mão direita, 2,9 cm na cabeça e 3,6 cm no quadril.
   - Depois do impacto, a pose segurada é a mesma (folha `pl_SkillThrust_SkillDeathStab.png`). A diferença está toda nos 0,1–0,3 s de preparação: a mão recua até 137 cm de altura contra 116.
   - Em velocidade de jogo, com o golpe repetindo, não se distingue. Isso contraria o pedido de "movimento próprio de cada habilidade", ao qual o Diretor respondeu "Sim os dois juntos".
   - **Sugestão:** dar ao Mortal um impacto diferente, por exemplo uma estocada em giro ou com as duas mãos no punho, ou de cima para baixo.

## Defeitos médios

- **Golpe Furioso × Golpe Descendente:** passa, mas por pouco. A preparação do Furioso sobe mais (lâmina atrás da cabeça, tronco para trás, folha `pl_SkillDown_SkillRage.png`), e isso se vê em uns três quadros. O resto é o mesmo corte para o chão, com a mesma pose final.
  - **O peso prometido não cabe em 0,38 s:** a preparação tem 0,38 s, contra 0,28 s no Descendente. O "segura no alto" dura só uns 0,1 s. Os 0,8 s seguintes, depois do impacto, são pose segurada e volta.
  - **O pé desliza:** o pé esquerdo avança 17 cm em dois quadros (0,33→0,40 s), com o dedo subindo só 1,2 cm. Depois volta 20 cm deslizando entre 0,83 e 1,17 s, com o dedo no máximo 2 cm acima do chão (`rage.py`). Na volta, é um patinar visível.
- **Golpe Ascendente × Fortaleza Maior:** distinguem-se. O Ascendente agacha com a lâmina baixa e sobe; a Fortaleza ergue a lâmina sem agachar. A mão direita difere até 97 cm na preparação.
  - Mas a Fortaleza é o Buff genérico de antes, o mesmo de outras classes. Como "movimento próprio" não é novo: o relatório chama de pronto um clipe que não mudou.
- **A Defesa foi filmada sem escudo.** O braço esquerdo dobra 109° e sobe até o peito (abertura 38°). Sem escudo, lê como a mão segurando o peito, e não como uma guarda. A habilidade só existe com escudo (`shieldGivesDefense`), então a prova que vale é com escudo, e ela não foi feita. Também não sei se o jogo de hoje mostra escudo na mão esquerda.
- **Os clipes novos não estão ligados ao jogo.** `AnimationRules.SkillClip` ainda manda 907 e 901 para o SkillDown, 908 e 910 para o SkillThrust, 904 e 906 para o SkillSpin, e não manda nada para o SkillDefense. A tabela de rastro em `Game.Skills.cs` (linha ~697) não tem entradas para os clipes novos. Entregar o glb não basta para o jogo usar os movimentos.
- **Antebraço no limite da torção** (`bracos.py`, medido por mim): Slash -86/+85, Impale -85/+85, Cyclone -84/+85 (limite ±90). No Empalar, o braço entra no corpo 2,7 cm (quadros 4–6, esquerdo) e 3,9 cm (quadro 8, direito); a armadura entra até 5,4 cm em todos os quadros, como no Idle2H e no Attack2H de antes.

## Defeitos leves

- **A vista de lado do Empalar ficou escondida atrás de uma árvore:** quase o clipe inteiro sem prova dessa vista (`SkillImpale.mp4`, metade esquerda).
- **Cyclone × Giratório:** distinguem-se (o Ciclone varre baixo, para um lado; o Giratório abre os braços e gira). O pé direito do Ciclone desliza 6,4 cm no apoio.
- **A Defesa tem o movimento mais rápido aos 78% do clipe** (a volta). Se o efeito sair aos 32%, aparece antes da pose estar montada. Para habilidade de proteção, pode ser aceitável.

## O que confere

- **Clipes de base com diferença 0:** confirmei com `iguais.py`, comparando o glb do projeto com o hab6. Os 22 clipes antigos dão 0, menos o SkillSlash (0,901), que foi reescrito de propósito. Idle, Walk, Run e os conjuntos ficam iguais, e o `pegadas.json` é idêntico.
- **Duração:** todos entre 0,8 e 1,2 s.
- **Golpe no tempo certo:** o movimento mais rápido da mão direita cai entre 25% e 33% em todos os golpes, coerente com o impacto a 32%.
- **Volta ao parado:** os nove clipes de uma mão começam e terminam no Idle (1,8 cm, a respiração do Idle). A volta é limpa.
- **Postura:** nenhum clipe novo agacha mais que o SkillDown já aprovado (joelho mínimo 114° contra 104°). Não há guarda de combate. O braço livre fica perto do corpo, menos no Mortal: abertura de 75° no quadro 7, que é o golpe.

## Não conferi

- O jogo rodando (o Godot estava proibido). Por isso não vi a transição de blend real do Idle para o Corte e o Empalar; o salto de 45 cm é medido, não filmado.
- A Defesa com escudo.
- O punho esquerdo do Empalar a 76,6°: só li no arquivo do especialista, não remedi.
- Os efeitos, que são de outra frente.

## O que o relatório chama de pronto e não está

- As versões de cada golpe por tipo de arma (duas espadas, espadão, haste) não foram feitas. Com duas espadas, os golpes de uma mão deixam a segunda lâmina parada.
- A ligação ao jogo (`AnimationRules`, tabela de rastro) não foi feita.
- A Fortaleza Maior não ganhou movimento novo.

## Decisão do Diretor necessária

- Aceitar o Corte de uma mão até as posturas (#179) entrarem, ou esperar as posturas para ter o Corte e o Empalar de duas mãos.
- Se o Mortal precisa mesmo de um impacto próprio, e não só de uma preparação diferente.
