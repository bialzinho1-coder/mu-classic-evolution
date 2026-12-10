# Pesos da calça: tirar da coxa o peso da perna do outro lado — medidas (2026-12-10)

Queixa do Diretor: na caminhada, uma perna se deforma, e isso aparece mais com o herói de lado.

- Entrada: o candidato com a caminhada nova (`Tools/Bancada/saida/candidatos/hero_knight.glb`).
- Saída: `Tools/Bancada/saida/candidatos/hero_knight_pesos.glb`.
- Ferramenta: `Tools/Blender/heroi/limpar_pesos.py`.
- Unidades: medidas do arquivo, modelo de ~1 m (no jogo, ×1,8). Z é o lado (esquerda = Z negativo).

**Conclusão: a correção pedida tira o peso errado, mas rasga a calça. Não recomendo usar o arquivo de saída.**

## O que o script faz

Em cada vértice, o peso dos ossos de perna do lado errado (UpLeg, Leg, Foot, ToeBase, Toe_End) passa para o osso de
mesmo nome do lado certo:

- até 1,0 cm do meio, nada muda;
- de 1,0 a 2,5 cm, a parte que passa cresce em linha;
- acima de 2,5 cm, passa tudo.

Regras respeitadas:

- Um osso nunca fica com peso em duas casas do mesmo vértice. Quando o osso certo já está no vértice, o peso soma na
  casa dele.
- A soma dos pesos fica igual (desvio máximo de 1,3e-7). Nenhum peso negativo.
- Em nenhum caso foi preciso usar uma casa vazia ou trocar uma casa inteira de osso.

Vértices mexidos:

| Malha | Vértices mexidos | Peso movido (soma) |
|---|---|---|
| Set1_Pants.005 | 1687 | 225,2 |
| Body_Pants | 1163 | 83,2 |
| Body_Armor | 27 | 0,2 |
| Set1_Armor.005 | 1 | 0,0 |

Conferência do arquivo (`limpar_pesos.py --conferir`):

- O JSON é idêntico: nós, materiais, clipes e accessors.
- O buffer tem o mesmo tamanho. Os 20 303 bytes diferentes estão todos dentro de `JOINTS_0` e `WEIGHTS_0`; fora deles,
  0 bytes mudaram.
- Posições, clipes e imagens são iguais byte a byte.

## Antes × depois

Peso da perna errada, contado só a mais de 1 cm do meio. Os números são contagens de vértices.

| Malha | Lado | Antes >5% / >15% / >30% | Depois (1,0→2,5 cm) |
|---|---|---|---|
| Set1_Pants.005 | E | 680 / 412 / 214 | 157 / 86 / 23 |
| Set1_Pants.005 | D | 734 / 351 / 80 | 164 / 67 / 2 |
| Body_Pants | E | 348 / 113 / 5 | 80 / 28 / 2 |
| Body_Pants | D | 435 / 150 / 0 | 104 / 38 / 0 |

O que sobra acima de 15% fica a 2,0 cm do meio ou menos, ou seja, na própria faixa de transição.

Estiramento das arestas: 24 instantes por clipe, arestas com os dois vértices do mesmo lado a mais de 1 cm do meio.
Cada célula traz o máximo, o percentil 99 e quantas arestas passaram de 1,5× ou ficaram abaixo de 0,6×.

| Malha | Lado | Walk antes | Walk depois | Run antes | Run depois |
|---|---|---|---|---|---|
| Set1_Pants.005 | E | 2,25× / 1,36 / 34 | **4,89× / 2,75 / 197** | 3,32× / 1,66 / 350 | **8,81× / 4,97 / 537** |
| Set1_Pants.005 | D | 1,75× / 1,34 / 32 | **3,62× / 2,12 / 180** | 2,58× / 1,66 / 443 | **6,23× / 3,85 / 547** |
| Body_Pants | E | 1,81× / 1,34 / 22 | 2,10× / 1,38 / 48 | 2,46× / 1,59 / 346 | 3,40× / 1,76 / 403 |
| Body_Pants | D | 1,59× / 1,34 / 25 | 1,94× / 1,40 / 50 | 1,90× / 1,57 / 399 | 3,09× / 1,92 / 504 |

Botas e armadura não mudam: o máximo é o mesmo de antes nas duas.

Onde rasga, no Set1_Pants durante o Walk (todas as arestas, inclusive as do meio):

| | Arestas >1,5× | Distância do meio (mediana) | Frente/trás | Altura |
|---|---|---|---|---|
| Antes | 106 | 0,4 cm | — | 43–46, na virilha |
| Depois | 664 | 1,6 cm (de 1,2 a 2,0) | x de ±8 a ±12 cm | 34–44 |

Ou seja, o rasgo novo fica exatamente na faixa de transição das placas da frente e de trás.

## Por que rasga: o Set1_Pants tem placas que cruzam o meio

O Set1_Pants.005 é uma malha só, conectada, e tem material no meio (|z| < 1 cm) desde a altura 33 até 60. Esse
material fica na frente (x de +6 a +11 cm) e atrás (x de −7 a −13 cm), descendo até perto do joelho (altura 30).

Na coxa esquerda, os vértices com mais de 15% de peso da perna errada estão de 7 a 13 cm do eixo da coxa. A coxa
(Body_Pants) tem só 4,5 a 6,3 cm de raio. Portanto, esses vértices não estão na coxa: estão em placas penduradas na
frente e atrás, entre as pernas. É um saiote/tabardo de placas, e por isso ele recebe peso das duas pernas mais Hips e
Spine.

Separar o peso por lado parte essas placas ao meio. Mudar a faixa de transição só desloca o rasgo:

| Variante | Peso errado >30% (E / D, Set1) | Set1 Walk, máximo E / D | Set1 Run, máximo E / D |
|---|---|---|---|
| Original | 214 / 80 | 2,25 / 1,75 | 3,32 / 2,58 |
| 1,0→2,5 cm (pedida) | 23 / 2 | 4,89 / 3,62 | 8,81 / 6,23 |
| 1,0→6 cm | 64 / 5 | 1,90 / 1,70 | 2,95 / 2,71 (594 e 563 arestas >1,5×, contra 350 e 443) |
| 2,0→10 cm | 130 / 28 | 2,12 / 1,70 | 3,04 / 2,58 |
| 1,0→2,5 cm, peso errado para Hips | 23 / 2 | 4,75 / 3,07 | 7,77 / 4,88 |
| 1,0→6 cm, peso errado para Hips | 64 / 5 | 2,35 / 1,71 | 3,34 / 2,41 |

Também testei espelhar os pesos da direita para a esquerda, copiando do vértice mais próximo do espelho. Não serve: a
malha não é simétrica (o vértice espelhado fica a 0,5 cm em média), e o máximo foi a 5–10×.

Nenhuma variante tira o peso errado sem piorar o estiramento em alguma malha ou lado.

## O que não foi conferido

- **Ninguém olhou a malha.** Nada foi visto com os olhos, nem na Bancada nem no jogo: só contas.
- **Validador glTF:** não há nenhum instalado na máquina, então não rodei. O arquivo abre no leitor da Bancada
  (`pagina/glb.js`), por um roteiro de trabalho que não está no repositório. Os números de Walk deste relatório se
  refazem com `Tools/Bancada/testes/validar_esqueleto.mjs`; os de Run, o percentil 99 e a tabela de variantes não têm
  roteiro versionado.
- **Depois deste relatório:** a peça foi olhada na Bancada (rodada 4, de lado, com esqueleto, pesos e deformação): o
  magenta e o vermelho ficam entre as pernas, nas placas, como as contas indicavam. O arquivo de saída foi renomeado
  para `hero_knight_pesos_REPROVADO.glb` (fora do git), para não ser confundido com um candidato.
- **Atravessamento:** não medi se as placas entram na coxa do outro lado, nem o quanto encostam.
- **Outras partes:** a varredura foi grosseira. Nas outras malhas, nenhum vértice a mais de 2,5 cm do meio tem mais de
  15% de peso de osso do lado contrário, e nenhum tem mais de 20% num osso a mais de 30 cm. O peso errado fica só nas
  duas calças. Ombro, joelho e cintura não foram examinados um a um.

## Recomendação

1. Não levar o `hero_knight_pesos.glb` para o jogo.
2. A peça a tratar é a das placas do Set1_Pants. Dá para:
   - suavizar os pesos das placas, sem cortar por lado, e deixá-los iguais nos dois lados;
   - ou pôr as placas mais no Hips, com só um pouco de perna, e conferir se a coxa atravessa;
   - ou separar as placas numa peça própria, no Blender.

   As três precisam de olhar a peça.
3. Antes disso, vale ver na Bancada, de lado, se a deformação que o Diretor viu é a placa sendo esticada.

## Correção no Blender (2026-12-10, segunda rodada)

O Diretor autorizou corrigir a calça do conjunto. A correção foi feita numa cópia candidata. O herói do jogo não mudou.

- Arquivo: `Tools/Bancada/saida/candidatos/hero_knight_calca.glb`, gerado a partir do candidato `hero_knight.glb`,
  que já tem a caminhada nova.
- Roteiros em `Tools/Blender/heroi/`:
  - `corrigir_calca.py` refaz tudo do zero;
  - `medir_calca.py` faz as medidas abaixo.

### Técnica, e por que não foi no Blender

**Otimização dos pesos.** Ela usa só a malha e o esqueleto do próprio arquivo e os 34 clipes; nada vem de fora.

- **Região:** a faixa do meio da Set1_Pants.005.
  - Altura de 26 a 66 cm, com rampas de 6 cm nas pontas.
  - |z| até 8 cm, sumindo até 13 cm.
  - Dá 4.604 vértices; o resto não muda.
- **Ossos permitidos:** Hips, Spine, Spine1 e as duas UpLeg e Leg.
- **Custo:**
  - estiramento de toda aresta que toca a região, em 6 quadros de cada um dos 34 clipes;
  - um peso extra para o que passa de 30% de estica ou encolhe;
  - simetria: o peso de cada vértice igual ao espelhado (E↔D) da vizinhança do ponto espelhado, numa média de 8 mm,
    porque a malha não é espelhada vértice a vértice;
  - apego ao peso antigo, mais forte na borda da região, para emendar com o resto da calça.
- **Descida:** 300 passos e cerca de 6 minutos. No fim ficam os 4 maiores ossos de cada vértice.

O Blender não foi aberto. Só os pesos mudam, e a conta precisa da malha na ordem do arquivo do jogo e de todos os
clipes. O importador do Blender junta e reparte vértices, e a memória livre não deixava abrir o Blender com o jogo
aberto. A gravação muda só JOINTS_0/WEIGHTS_0 da Set1_Pants.005, no próprio buffer. Provas:

- `limpar_pesos.py --conferir`:
  - JSON igual (nós, nomes, materiais, clipes);
  - buffer do mesmo tamanho;
  - 0 bytes diferentes fora de JOINTS/WEIGHTS;
  - soma dos pesos igual a 1 (até 1,3e-7);
  - nenhum osso repetido.
- As outras 9 malhas com pele saem idênticas.
- `validar_marcha.mjs` dá o mesmo resultado do candidato.
- `validar_esqueleto.mjs` abre o arquivo e bate com a conta à parte em Walk e Run.

### O que foi tentado e descartado (números de Walk, maior estica E/D)

| Tentativa | Walk E/D | Run E/D | Problema |
|---|---|---|---|
| Painel inteiro no Hips (saiote rígido) | 6,2 / 9,5× | — | Rasga a emenda com a perna. |
| Cada metade na coxa do seu lado, meio no Hips | 2,9 / 7,2× | 5,3 / 11,7× | Rasga o meio. |
| As duas coxas por igual embaixo | 4,7 / 8,5× | — | Rasga a emenda. |
| Espelhar e alisar os pesos antigos | 2,6 / 1,7× | 3,9 / 2,3× | Piora a esquerda. |
| Otimização com termo empurrando o painel para a frente da coxa | 3,2 / 2,5× | 6,5 / 3,9× | Atravessamento quase igual (Walk +9 cm). |

Conclusão: com os ossos que existem, painel rígido não serve.

- A coxa sobe 38° para a frente andando e 75° correndo.
- O painel fica a 2–3 cm da coxa e está costurado à casca justa da perna.
- Qualquer painel que não acompanhe a coxa rasga a emenda e ainda é atravessado.

### Antes × depois

Mesma conta da Bancada: todas as arestas, 24 quadros, "fora" se passar de 1,5× ou ficar abaixo de 0,6×. A tabela
mostra o maior estiramento, o número de arestas fora no pior quadro e qual é esse quadro.

| Clipe | Lado | Antes | Depois |
|---|---|---|---|
| Walk | E | 2,25×, 34 fora (q22) | 1,62×, 10 fora (q16) |
| Walk | D | 1,75×, 32 fora (q10) | 1,87×, 3 fora (q7) |
| Walk | meio | 3,01×, 81 fora (q23) | 1,37×, 0 fora |
| Run | E | 3,32×, 350 fora (q19) | 2,21×, 42 fora (q19) |
| Run | D | 2,58×, 443 fora (q7) | 2,76×, 80 fora (q7) |
| Run | meio | 4,79×, 254 fora (q7) | 1,68×, 25 fora (q7) |
| Idle | E / D / meio | 1,27 / 1,20 / 1,30×, 0 fora | 1,14 / 1,23 / 1,10×, 0 fora |
| Attack | E | 1,82×, 35 fora | 1,56×, 1 fora |
| Attack | D | 2,38×, 13 fora | 1,79×, 3 fora |
| Attack | meio | 2,69×, 10 fora | 1,52×, 1 fora |

**Os 34 clipes, com 12 quadros cada:**

- As arestas fora caem em todos eles.
- Em 10 clipes, o maior estiramento de um lado sobe um pouco. São os 5 de andar e correr (D: Walk 1,75→1,87; Run
  2,53→2,74), Death e Death2H (D 2,55→2,69), SkillCyclone (D 2,07→2,32) e Attack2H2 (D 1,87→2,06).
- O pico novo é uma aresta de 3,6 mm no alto do painel da frente, a 9 cm à frente e 4 cm à direita, na altura de 60 cm.
- Uma segunda aresta de 3,7 mm fica ao lado da coxa direita, na altura de 50 cm.
- Ambas são arestas isoladas. O número de arestas fora daquele lado caiu de 32 para 3 (Walk) e de 443 para 80 (Run).

**Peso da perna errada na Set1_Pants (vértices acima de 5/15/30%):**

| | Antes | Depois |
|---|---|---|
| E | 680 / 412 / 214 | 891 / 577 / 212 |
| D | 734 / 351 / 80 | 1.061 / 640 / 201 |

- A diferença entre os lados acima de 30% sumiu (214 × 80 virou 212 × 201).
- O número não caiu, e de propósito: o painel que cruza o meio precisa das duas coxas para não rasgar. Cortar por
  lado foi exatamente o que rasgou.
- A Body_Pants não mudou.

### Atravessamento da coxa nos painéis

Mede quanto a casca justa da própria calça, que é o que aparece no jogo, fica à frente do painel da frente ou atrás
do de trás, na mesma altura e lado. Valores em cm do modelo; no jogo, multiplique por 1,8. Negativo é folga.

| Clipe | Antes E / D | Depois E / D |
|---|---|---|
| Walk | +15,3 (12 quadros > 0,5 cm) / +4,7 (10) | +13,3 (11) / +7,0 (10) |
| Run | +28,8 (18) / +30,5 (16) | +29,5 (19) / +20,7 (17) |
| Idle | −0,7 / −0,7 | −0,6 / −0,8 |
| Attack | +0,6 (1) / −0,5 | +0,5 (0) / −0,7 |

**Não resolvido:** quando a coxa sobe para a frente, o joelho passa à frente do painel, andando e principalmente
correndo. Isso já acontecia antes e continua igual. A Body_Pants, que o jogo esconde quando a calça do conjunto está
vestida, dá números parecidos.

### Body_Pants

Os 113 (E) e 150 (D) vértices acima de 15% estão todos no gancho:

- altura de 48 a 56 cm;
- a no máximo 4,3 cm do meio;
- peso errado mediano de 20%, máximo de 34%.

É a mistura normal do gancho e ficou como estava. Além disso, a peça some quando a calça do conjunto está vestida.

### O que não foi conferido

- **Visual:** não vi a malha. Falta olhar na Bancada, de lado, em Walk e Run (vista 2/3, deformação D).
- **Jogo:** não vi pela câmera do jogo.
- **Outras peças:** a armadura (saia do Set1_Armor) e as botas não entraram no atravessamento.
- **Picos novos:** as duas arestas isoladas do lado direito não foram olhadas.

### Recomendação

O estiramento e a diferença entre os lados melhoram muito. O atravessamento da coxa nos painéis só sai de dois jeitos:

- **(a)** Mudar a malha: abrir os painéis em duas abas, uma por coxa. A malha da Set1_Pants muda, mas o nome do nó
  continua o mesmo, então o jogo não precisa mudar.
- **(b)** Dar ao painel um osso próprio. Os clipes precisariam animar esse osso.

As duas pedem uma decisão do Director. (a) é a mais barata.

### Para refazer

```
cd Tools/Blender/heroi
python corrigir_calca.py ../../Bancada/saida/candidatos/hero_knight.glb ../../Bancada/saida/candidatos/hero_knight_calca.glb
python limpar_pesos.py ../../Bancada/saida/candidatos/hero_knight.glb ../../Bancada/saida/candidatos/hero_knight_calca.glb --conferir
python medir_calca.py ../../Bancada/saida/candidatos/hero_knight.glb
python medir_calca.py ../../Bancada/saida/candidatos/hero_knight_calca.glb
node ../../Bancada/testes/validar_esqueleto.mjs ../../Bancada/saida/candidatos/hero_knight_calca.glb Walk
```
