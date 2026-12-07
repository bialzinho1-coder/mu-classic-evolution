# Reconferência do Crítico: animações do herói (Dark Knight)

Data: 2026-12-07. Autor: Crítico do Projeto (decisão #165).
Objeto: `Client/Assets/Models/hero_knight.glb` (MD5 622432D61A5D5BC4819AC2482C3B0123, gravado 04:03) e as mudanças sem commit em `Client/Scripts/Game.cs`, `Game.Players.cs` e `DarkKnightDemo.cs`.
Parecer anterior: `Documentation/Reports/2026-12-07_critico_heroi_e_monstros.md` (entrega 1, REPROVADO).
"Aprovado", neste papel, quer dizer "pode ser mostrado ao Diretor", nunca "está decidido".

## VEREDITO GERAL: APROVADO COM RESSALVAS

Os dois defeitos graves foram corrigidos e eu os medi. O parado agora se mexe, e dá para ver isso na câmera do jogo. O andar e a corrida voltaram a ter as pernas fechadas. O que estava aprovado (braço, pegada, arma para o chão, forma do golpe, emendas, lâmina livre) não regrediu. Restam um defeito médio e alguns leves:

- **Médio:** o pé patina quando o herói vira e quando ele para. O defeito é do código do cliente, não do clipe.
- **Leves:** a morte ainda passa sentada; a pose do golpe ainda fica congelada; o parado é discreto.

O Diretor precisa ser avisado desses pontos antes de olhar.

---

## O QUE CONFERI (tudo meu, fora do repositório, em `C:\tmp\critico168b\`)

- **Medidas no .glb atual:** usei os meus próprios leitores (`glbx.py`, `medir.py`, `amplitude.py`, `tranco.py`, `perfil_vel.py`, `pele.py`), os mesmos da rodada anterior, nos 13 clipes, a 60 quadros por segundo. Comparei com a entrega reprovada (`C:\tmp\critico168\novo.json`, chamada aqui de "v1") e com o original. Saídas: `novo.json`, `tranco_v2.txt`, `pele_v2.txt`, `res_v1.txt` / `res_v2.txt`.
- **Dentro do jogo:** rodei a cena do jogo na cópia de teste `C:\tmp\mu167`, offline, com o meu roteiro `C:\tmp\critico168b\meu_jogo.gd`. Ele é o roteiro do especialista mais três coisas que acrescentei:
  - uma curva de 90 graus andando e uma meia-volta andando;
  - uma curva e uma meia-volta correndo;
  - a posição na tela da cabeça, do quadril, da mão e dos ombros, além do giro do modelo, gravados em cada quadro.

  Saídas: `jogo\` (quadros e `quadros.csv`), `filmes\jogo_*.mp4` (14 tomadas) e as contas de deslize em `deslize.py`.
- **Estúdio:** 223 fotos de seis vistas (frente, perfil, perfil esquerdo, cima, câmera do jogo, câmera do jogo de perto) em `est\a`. As folhas de contato estão em `C:\tmp\critico168b\folhas\`.
- Não toquei no jogo, no servidor nem no Blender do Diretor. Não compilei nada. Usei a cópia de teste do jeito que estava; o DLL dela já tinha o `Game.cs` novo, idêntico ao do repositório (conferi com `cmp`).

---

## TABELA: DEFEITO ANTERIOR → SITUAÇÃO AGORA

| Defeito | O especialista afirma | Eu medi | Situação |
|---|---|---|---|
| **G1** Parado-estátua | Ombros sobem 1,52 cm; quadril troca de lado 6,4 cm (4,1 px); ponta da espada 14,7 cm; olhar 16,2°; joelhos 163,7–172,6°; peito 0,39 cm | Juntas do ombro (Arm) sobem 1,5–1,9 cm, num ciclo de cerca de 2 s; clavícula 0,5–0,7 cm. Quadril de lado **6,4 cm**, uma troca de peso a cada 6 s. Ponta da espada 13,3 × 12,8 cm. Cabeça gira 17,6° em relação ao peito (±8,7°, e segura cerca de 1,5 s em cada lado). Joelhos 163,7–172,6°. Peito e quadril sobem e descem **0,4 cm**. **Na tela do jogo (1600×900):** quadril 5,3 px, mão 7,0 px, cabeça 3,5 px (antes: abaixo de 2 px) | **Corrigido.** Com uma ressalva: a "respiração" mexe os braços, não o peito |
| **G2** Pernas abertas | Walk 13,7–14,5 cm; Run 11,3–11,9 cm | Walk **13,7–14,6 cm** (era 35,5–36,3); Run **11,3–11,9 cm** (era 23,1–25,0). As coxas não abrem mais (de −2,8 a +0,6°; antes, até 8,5°) | **Corrigido** |
| **M1** Tronco em bloco | Ombros 16,2°, bacia 16,0° no Walk; ombros 22,4°, bacia 22,9° no Run | Peito ±8,1° (16,2°) e bacia ±8,0° no Walk, em contra-fase; Run: peito 26,1°, bacia 22,9°. Mão da espada vai e volta **32,6 cm** no Walk (era 12,5); a outra mão, 40,8. A cabeça fica estável no mundo (3–4°): não balança | **Corrigido** |
| **M2** Passinho apressado | Walk 0,833 s para 2,2 m/s; Run 0,70 s para 4,5 m/s; o jogo toca a 1,000× | Pé no chão a **2,2 m/s** no Walk e **4,36–4,38 m/s** no Run (dentro do clipe). No jogo, velocidade do clipe 1,00 em linha reta, nas duas. Cadência de 144 e 171 passos por minuto | **Corrigido** |
| **M3** Pé patina na curva e ao parar | Linha reta: 0,0–1,0 cm (andando) e 0,1–0,3 cm (correndo); um apoio de 52 cm numa curva | Linha reta: **0,8–1,5 cm** andando e **1,2–1,4 cm** correndo. Curva de 90° andando: **35,9 cm**. Meia-volta andando: **39,8 cm**. Desvio do caminho perto de uma barraca: **63,2 cm**. Meia-volta correndo: **17,8 cm**. Desvio de 33° correndo: **17,0 cm**. Ao parar: **10 a 25 cm** por pé (andando) e 7 a 13 cm (correndo) | **Não corrigido na curva e ao parar** (código do cliente). Em linha reta, confere |
| **M4** Golpe pose-a-pose | Passo de 25 cm; quadril 11 cm à frente; tronco até 12°; passagem além da pose; joelhos 153–164° | Pé esquerdo avança **25,4 cm**; quadril +11,1 cm; tronco +7° no meu critério (quadril ao pescoço); joelhos na pose **152–164°** (eram 131/146). A "passagem além da pose" é de **2 a 3 cm** na ponta, e a pose segurada continua imóvel por 8 quadros (0,31 s no jogo, a 0,85×) | **Pela metade.** O peso e a base foram resolvidos; a pose segurada continua congelada (o Diretor pediu que segure) |
| SkillSpin sem arranque nem freio | "0, 13, 50, 91 … 344, 356, 360" | Quadril por quadro: 2,9 → 4,9 → 13,4 → 14,7 (constante por 6 quadros) → 10,4 → 7,2 → 4,3 → 1,4. Freia de verdade; o arranque leva 2 quadros | **Corrigido** (arranque curto) |
| **L1** Braço atrasado na corrida | correlação 0,94 | **0,94 e 0,96**, atraso de 1 quadro a 60 Hz (era 0,45, com 8 quadros de atraso) | **Corrigido** |
| **L2** Morte | parcial | Braços para a frente caíram de 25 para 11–19 cm (não é mais "sonâmbulo"). Ainda agacha até joelhos de **44°** aos 0,8 s, como quem senta (`folhas\death_perfil.jpg`, quadros 004–006). O quadril ainda escorrega cerca de 6 cm depois de deitar (quadros 30–40) | **Pela metade** |
| **L3** Inclinação da corrida | Tronco 20,3–21,6° | **15,1–17,0°** do quadril ao pescoço (era 11–12). A diferença para o número dele é de critério de medida | **Corrigido** |
| **L4** Rosto na corrida | Olhar +1,8..+4,2° | **+1,8 a +4,2°** (era −5 a −7). Correndo para a câmera, o rosto aparece (`folhas\jogo_correndo_frente.jpg`) | **Corrigido** |
| **L5** Lasca na manopla do Set1 | — | Não reconferi: é do modelo, e o especialista não mexeu em malha | Sem mudança (fora do escopo) |

## REGRESSÃO NO QUE ESTAVA APROVADO

Não achei regressão.

| Item | v1 | Agora |
|---|---|---|
| Joelho no parado | 162,5–171,1° | 163,7–172,6° (ereto, sem agachar) |
| Abertura do braço no parado | 17,7–20,7° | 18,5–20,4° |
| Dobra do cotovelo (Idle, Walk, Run) | para a frente | −13 a −1° (para a frente) |
| Braço para trás, no máximo | Walk 23,5° / Run 37,8° | Walk 22,1° / Run 40,6° (o 40,6° é o fim da passada; normal na corrida) |
| Punho direito | ≤ 24° | ≤ 24,0° em todos os clipes |
| Punho esquerdo | constante em 5,7° | agora varia de 2 a 8° no parado |
| Pegada (nós dos dedos ao eixo do cabo) | 2,9 cm | 2,9 cm em todos os quadros |
| Arma para o chão (parado) | −57 a −61°, ponta a 25–28 cm do chão | −56 a −62°, ponta a 25–31 cm |
| Arma para o chão (andar) | — | sobe até −41°, ponta a 39 cm do chão. Ainda aponta para o chão |
| Ângulo lâmina-antebraço | 27–32° (parado) | 26–32° (parado); 24–37° (andar); 24–42° (corrida). É a "lâmina cede 13°" que o especialista avisou: não aparece como defeito nas fotos |
| Forma do golpe | sobe atrás do ombro (210 cm), corta, segura | Igual: ponta a 210 cm, corte nos quadros 6–9, segura de 10 a 17 |
| Emendas | — | 0,00 cm em Idle, Walk e Run; ações começam e terminam na pose de parado (0,0 a 0,1 cm) |
| Lâmina contra o corpo e o Set1 | livre | Livre em todos os quadros dos 13 clipes, com a pele deformada (`pele_v2.txt`) |

## NA CÂMERA DO JOGO (o que vi nas minhas tomadas)

- **Parado:** tem vida, mas pouca. A espada balança e muda de ângulo, a cabeça vira de um lado para o outro e o peso troca de perna. Na tela isso dá de 4 a 7 px num herói de cerca de 100 px de altura (`folhas\jogo_parado.jpg`, `filmes\jogo_parado.mp4`). Já não é estátua. Mas é discreto: quem olhar de relance pode achar que continua parado. A respiração não aparece no peito (0,4 cm); só nos ombros e nos braços.
- **Andar:** lê-se como gente andando. As pernas passam uma pela frente da outra, os ombros giram contra a bacia e a espada pendula para o chão (`folhas\jogo_andando.jpg`, `folhas\walk_frente.jpg`). Não vi rebolado: o quadril vai 2,4 cm para o lado. Não vi ombro subindo demais nem cabeça balançando.
- **Corrida:** inclinada, com o rosto visível vindo para a câmera e voo entre as passadas. A espada vai baixa e para trás (`folhas\jogo_correndo_zoom.jpg`, `jogo_correndo_frente.jpg`). O braço sem arma bombeia alto: em 4 a 6 quadros por ciclo o punho chega à altura do queixo. De velocista, e não incomoda, mas é o ponto mais "esportivo" do ciclo.
- **Golpe:** o passo à frente e o peso no pé da frente acabaram com a base simétrica e o "sentado" da v1 (`folhas\attack_perfil.jpg`). Na câmera do jogo, com o monstro de lado, o corte em si dura 1 a 2 quadros. A pose segurada no fim (espada na horizontal, apontando para o lado esquerdo do herói) **vista de cima parece espada erguida atrás da cabeça**, e não golpe terminado (`folhas\jogo_batendo.jpg`, quadros 0010–0018). A forma é a mesma que estava aprovada; registro como impressão.
- **Curva:** o corpo gira até 114° em cerca de 0,1 s com o pé de apoio no chão: o pé varre o chão (`folhas\jogo_curva90.jpg`, `filmes\jogo_curva90.mp4`).

## DEFEITOS GRAVES

Nenhum.

## DEFEITOS MÉDIOS

### M3 (continua). O pé patina na curva e ao parar. É do código do cliente, não do clipe.

- **Prova de que o clipe está certo:** no Walk, a ponta do pé de apoio fica a 2 cm do chão e corre para trás a exatamente 2,2 m/s, quadro a quadro. Em linha reta, no jogo, o deslize é de 0,8 a 1,5 cm por apoio andando e de 1,2 a 1,4 cm correndo. Fonte: `C:\tmp\critico168b\jogo\quadros.csv` e `deslize.py`, com limiar de contato de 0,8 cm.
- **Na curva:** a velocidade do corpo não cai (2,20 m/s constante no `quadros.csv`). O que varre o pé é o **giro do modelo**: `TurnSpeed = 18` em `Game.cs`, linha 1246, gira o corpo 114° em cerca de 6 quadros de 60 Hz, com o pé plantado. Por isso a correção do especialista (velocidade do clipe seguindo o chão) não resolve a curva.
  - Curva de 90°: 35,9 cm.
  - Meia-volta: 39,8 cm.
  - Correndo: 17 a 18 cm.
- **No desvio perto da barraca (63,2 cm):** soma-se o limite mínimo de `SpeedScale` (0,6), na linha 749. O corpo caiu para 1,0 m/s, mas o clipe não desce abaixo de 0,6 × 2,2 = 1,32 m/s. O pé anda 32% mais rápido que o corpo enquanto o modelo gira 55°.
- **Ao parar:** o corpo para no ato, e a mistura de 0,22 s puxa os pés da passada para a pose de parado, deslizando de 10 a 25 cm (`folhas\jogo_parando.jpg`).
- **Por que médio:** em linha reta o pé está firme; o defeito aparece em cada clique que muda a direção, ou seja, o tempo todo num jogo de clicar no chão. De perto é visível. Da câmera alta é um tremor curto: eu **vi** nos quadros; se o Diretor vai notar, eu **suponho**.
- **Sugestão (quem decide é o Director):** girar mais devagar quando o giro for grande, ou girar só durante o pé no ar. Baixar o limite de 0,6 do `SpeedScale`. Terminar o passo antes de misturar para o parado. Não mexer no clipe.

## DEFEITOS LEVES

- **L-a. Pose segurada do golpe congelada (resto de M4).** São 8 quadros com o corpo imóvel; a "passagem além da pose" é de 2 a 3 cm e não se vê. Da câmera do jogo, o fim do corte lê-se como espada erguida (ver acima). A duração é gosto do Diretor.
- **L-b. Morte (L2, pela metade).** Ainda agacha como quem senta antes de cair de costas, e o quadril escorrega cerca de 6 cm depois de deitado. Da câmera do jogo passa.
- **L-c. Parado discreto.** De 4 a 7 px de movimento. A "respiração" é dos braços (1,5 a 1,9 cm), com o peito parado (0,4 cm). Se o Diretor ainda achar "duro", o próximo passo é um peito que respira de verdade (1,5 a 2 cm), não mais amplitude de espada.
- **L-d. Andar quase sem apoio duplo.** Cada pé fica no chão 52 a 55% do ciclo. Na velocidade da cidade (2,2 m/s, uma caminhada rápida) isso é coerente, mas o passo lê-se como apressado-esportivo, não como passeio. É consequência da velocidade do jogo, não do clipe.
- **L-e. Diferença de critério nos números do especialista.** Tronco na corrida: ele 20–21°, eu 15–17°. Tronco no golpe: ele 12°, eu 7°. Ombros no parado: ele 1,52 cm, eu 1,5–1,9 cm nas juntas Arm e 0,5–0,7 na clavícula. Não é defeito da animação; os relatos dele usam ossos diferentes dos meus.
- **L-f. O próprio arquivo do especialista contradiz o relato.** `deslize_no_jogo.txt`, tomada "andando": pé direito com 18,0 cm por apoio e média de 25% da velocidade do corpo. O relato diz "0,0–1,0 cm por apoio em linha reta". A tomada dele tinha um desvio no caminho. Não é defeito da animação, mas o número que vai ao Diretor deve ser o da curva, não só o da reta.

## O QUE ESTÁ BOM E NÃO DEVE SER MEXIDO

- A pose de parado, os braços junto ao corpo com o cotovelo para a frente, a pegada e a arma para o chão.
- As pernas fechadas do andar e da corrida.
- A contra-rotação de ombros e bacia, com a cabeça estável.
- O passo à frente no golpe.
- As emendas a 0,00 cm.
- Os clipes Walk e Run feitos na velocidade do jogo: a correção do pé na curva é no cliente, não aqui.

## IDEIAS PARA MELHORAR (ideias, não ordens)

- Um clipe curto de "parar" (0,25 s: o pé de trás vem para o lado do da frente) resolve o deslize ao parar melhor que qualquer mistura.
- Um giro no lugar, com um passinho, para mudanças acima de 90°: é o que faz o pé não varrer o chão e dá peso ao herói.
- No fim do golpe, um "quique" de 3 a 4 cm do quadril durante a pose segurada mantém a pose sem parecer congelada.
- No parado, um gesto raro a cada ciclo (girar o punho da espada) chama mais o olho, a essa distância, do que aumentar a respiração.

## NÃO CONFERI

- O jogo ligado ao servidor e a outros jogadores. O código de jogador remoto (`Game.Players.cs`) mudou para tocar os clipes a 1,0×, mas não o vi rodando.
- As habilidades dentro do jogo. Medi só no .glb e vi só no estúdio.
- A armadura Set1 dentro do jogo em movimento: só medi a lâmina contra o Set1 (livre) e vi o parado com armadura.
- Quadros por segundo: o jogo do Diretor estava aberto.
- As outras classes usando esta base.
- A hora em que o dano aparece em relação à lâmina: no teste offline, o número de dano anterior ainda flutuava na tela, e não consegui separar os dois.
- A impressão em tempo real numa tela: julguei por quadros, medidas e pelos meus filmes (`filmes\`).

## SÓ MELHORA COM CRÉDITO

Nada. Tudo o que resta se resolve nos scripts de pose e no código do cliente.

## DECISÃO DO DIRETOR NECESSÁRIA

1. **O parado está vivo o bastante?** Hoje se mexe de 4 a 7 px na câmera do jogo: espada, olhar e troca de peso. Ele precisa ver em movimento (`C:\tmp\critico168b\filmes\jogo_parado.mp4`) e dizer se ainda está "duro".
2. **Pose segurada do golpe:** hoje são 0,31 s com o corpo imóvel. Ele quer assim, mais curta, ou com um leve assentar?
3. **Giro do herói:** quer que o herói vire na hora, como no MU, aceitando o pé que varre o chão, ou um giro com passinho, um pouco mais lento e sem deslize?

## IMAGENS QUE MELHOR MOSTRAM O RESULTADO

- `C:\tmp\critico168b\folhas\walk_frente.jpg`: andar de frente, pernas fechadas e ombros girando (G2 e M1).
- `C:\tmp\critico168b\folhas\jogo_correndo_zoom.jpg`: corrida no jogo, inclinada, braço em fase.
- `C:\tmp\critico168b\folhas\attack_perfil.jpg`: golpe de perfil, com passo à frente e pose segurada.
- `C:\tmp\critico168b\folhas\jogo_parado.jpg`: parado na câmera do jogo, 3 s (as diferenças são pequenas; o filme mostra melhor).
- `C:\tmp\critico168b\folhas\jogo_curva90.jpg`: o giro brusco que faz o pé patinar (M3).
- `C:\tmp\critico168b\folhas\death_perfil.jpg`: a morte, que ainda passa sentada.
