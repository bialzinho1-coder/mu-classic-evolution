# Andar e correr: "começa andando, pega embalo e corre"

**Estado: PROPOSTA de design, nada aprovado aqui.** Feito em 2026-12-08 a pedido do Diretor, que apontou o vídeo `VID_20261207_233848.mp4`: "Tipo nesse vídeo e o personagem começa andando depois ele pega embalo e começa a correr". Quem aprova é o Diretor; os pontos de decisão estão na parte 6.

Marcações: **Confirmado (fonte)**, **Medido (vídeo, quadros)**, **Hipótese (motivo)**. Os vídeos do MU ficam fora do git, em `Research/VideosMU/2026-12-07/`; as tiras e as medidas citadas aqui estão em `Research/VideosMU/2026-12-07/tiras_leva2/`.

---

## 1. O que o projeto tem hoje

- **Decisão #124** (aprovada): anda na cidade (zona segura) a **2,2 m/s** e corre fora dela a **4,5 m/s**. A regra está em `Server/src/MuClassicEvolution.Server.Persistence/MovementRules.cs` (`RunSpeed`, `TownWalkSpeed`, `WalksAt`, `SpeedAt`). O comentário do código chama o 2,2 de "próprio: ~metade da corrida".
- **Cliente:**
  - `Client/Scripts/Game.cs` escolhe o clipe só pelo lugar (`MoveAnimation`, linha ~1459: fora da cidade e com o clipe `Run` disponível, "Run"; senão "Walk") e a velocidade do mesmo jeito (`WalkSpeed`, linha ~45).
  - Já existe uma rampa curta de saída do parado (`StartRamp` e `_movingFor`, linhas ~750 e ~775, decisão #178). Ela só tira o arrasto do pé; não é uma fase de andar.
  - `_movingFor` volta a zero no primeiro quadro sem movimento.
  - Os outros jogadores seguem a mesma regra do lugar (`Game.Players.cs`, linha ~229).
- **Clipes** (decisão #168): `Walk` de 0,833 s, feito para 2,2 m/s; `Run` de 0,70 s, feito para 4,5 m/s; variantes por arma (`WalkDual` com as lâminas para o chão, `RunDual` com as lâminas para cima).
- **Servidor:** `Server/src/MuClassicEvolution.Server.Host/WorldService.cs` só recusa um pedido de movimento de mais de 50 unidades (≈ 6 m; `MaxMoveDistancePerRequest`, linhas 15 e 71). Não há controle de tempo nem de velocidade.
- **Não existe** passagem de andar para correr no meio de um deslocamento.

## 2. Como é no original

| Ponto | O que se sabe | Marcação |
|---|---|---|
| Andar e correr são duas velocidades | velocidade "andando" 12 (limite de baixo); corrida 15 (unidade do cliente: 100 por tile, a cada 40 ms). Andar = **0,8 × correr**; um tile leva 333 ms andando e 267 ms correndo | Confirmado: OpenMU (MIT), `Research/OpenMU/src/GameLogic/PlayerMovement.cs:24` (`WalkMovementSpeed = 12`) e `:623-633` (`GetStepDelay`); `Research/OpenMU/src/Persistence/Initialization/MovementSpeedConstants.cs:20` (`RunningGearMovementSpeed = 15`) |
| **O que deixa correr** | **botas +5 ou mais** dão a velocidade de corrida, em todas as versões que o OpenMU traz (0.75, 0.95d, Season 6). Luvas +5 fazem o mesmo debaixo d'água. Asas: 15 (asas rápidas 16). Montarias: 15 (Uniria, Dinorant), 17 (cavalo, Fenrir), 19 (Fenrir melhorado). Dark Lord, Magic Gladiator e Rage Fighter têm 15 de base: correm sem as botas | Confirmado: OpenMU `MovementSpeedConstants.cs:15-45`; `Items/ArmorInitializerBase.cs:238, 292, 321, 428-450` (tabela por nível da peça a partir do +5); `Version075/Items/Wings.cs:129`; `Version095d/Items/Pets.cs:61-74`; `CharacterClasses/ClassDarkLord.cs:131`. Também um guia público de 2008: "If you have boots that have +5 or more your character will be able to run. Running starts automatically after few seconds then you started to walk" (GameFAQs, https://gamefaqs.gamespot.com/pc/919061-mu-online/faqs/35501; a página devolveu 403 para leitura direta, e a frase foi vista no resumo da busca) |
| Começa andando e depois corre | quem pode correr **começa andando** e passa a correr sozinho "depois de alguns segundos" | Confirmado só pelo guia do GameFAQs acima (fonte única, sem número) e pelos vídeos (parte 3). O OpenMU não tem essa fase |
| Na cidade | dentro da zona segura **sempre anda**, com botas, asas ou montaria | Confirmado: OpenMU `PlayerMovement.cs:637-640` (`IsInClientSafezone` devolve a velocidade de andar) |
| Lentidão | gelo × 0,5, frio × 0,33, por cima da velocidade | Confirmado: `MovementSpeedConstants.cs:48-54` |
| Quem decide andar ou correr na fase inicial | **só o cliente**. O servidor do OpenMU marca o passo na velocidade cheia desde o primeiro passo (o atraso por tile depende só do lugar, do equipamento e dos efeitos, não de quanto tempo o personagem já anda). O cliente que anda antes de correr fica **atrás** do servidor, nunca à frente, e por isso o servidor não precisa saber da fase | Confirmado (leitura): `PlayerMovement.cs:623-648`. Que a fase seja do cliente é dedução: Hipótese forte |
| Quanto tempo ou quantos passos andando | **não encontrado** em fonte permitida (procurado no OpenMU inteiro e na internet; o código do cliente original é fonte proibida) | Não encontrado: só a medida dos vídeos, na parte 3 |

**Versão:** os números do OpenMU valem para 0.75, 0.95d e Season 6 (mesma tabela). O guia do GameFAQs é de 2008 (era Season 1-2). Os vídeos são de dois servidores de versão desconhecida.

## 3. O que os vídeos mostram (medido)

**Método.** Rumo e velocidade medidos pelo chão andando na tela, menos o tremor do celular (a barra fixa da interface serve de referência), quadro a quadro: `tiras_leva2/fluxo2.py` e o resultado em `tiras_leva2/velocidade_sem_tremor.txt`. A unidade é pixel por quadro numa imagem de 540 × 960.

Comparo velocidades **só no mesmo rumo**: a câmera inclinada encolhe o movimento para cima e para baixo da tela, e por isso rumos diferentes não se comparam direto. Pose das lâminas lida nas tiras `ini848.jpg`, `ini406.jpg`, `ini913.jpg`, `ini900.jpg`, `d848_q70_150.jpg`, `d821_det.jpg`, `e406_baixo.jpg` e `e343_ini.jpg`.

### 3.1 Duração da fase de andar

| Vídeo | Começa a mover | Lâminas baixas até | Velocidade sobe em | Fase de andar | Partiu de | Leitura |
|---|---|---|---|---|---|---|
| 233848 (o do Diretor), início | q2 | ~q12 | q12-14 | **~0,35 s** | o vídeo começa nele, então pode já vir andando | boa na pose, média na velocidade |
| 233848, depois da parada | q97 | ~q122-130 | ~q133 | **0,85-1,2 s** | parado de q76 a q94 (0,6 s) | média |
| 234406, início | q0-3 | ~q10-12 | q12-15 | **~0,35-0,4 s** | o vídeo começa nele | boa |
| 234406, depois da parada | q288 | ~q311 (lâminas no chão até aí) | q312 | **~0,77 s** | parado em q285 | boa |
| 233913, início | q0 | ~q8-10 | q12 | **~0,35 s** | o vídeo começa nele | média |
| 233900, início | q6-7 | ~q10-12 | q9-18 (sobe aos poucos) | **~0,2-0,4 s** | parado q0-6, lâminas no chão | fraca (vai até um esqueleto a poucos metros) |
| 233821, depois do golpe | q35 | ~q72-88 (lâminas no chão até q70) | difícil (vira em q72) | **~1,2 s** | golpe parado | média |
| 234343 (espada e escudo), início | q3 | ~q21 (espada para baixo e para fora) | q24 | **~0,6 s** | quase parado | média (vira em q24) |

- **Medido:** a fase existe em todos os começos de movimento filmados da segunda leva. Dura de **0,2 a 1,25 s**.
- Os começos que já vêm do início do vídeo dão ~0,35 s. Os que partem de uma parada vista dão **0,6 a 1,25 s** (mediana ~0,8 s).
- **Hipótese:** nos começos curtos o herói já vinha andando antes de o celular começar a gravar; então ~0,8 s é o número mais confiável.
- **Passos:** de lado, a silhueta das pernas se repete a cada ~12 quadros (catálogo, G1). Em ~0,8 s cabem 2 passos. Não dá para contar com certeza nos começos (escorço e borrão): **Hipótese**.
- **Distância:** não medida. Converter pixel em metro pede o tamanho do tile na tela, e a inclinação da câmera encolhe o comprimento de forma diferente em cada rumo: **não dá para afirmar**.

### 3.2 Velocidade das duas fases (mesmo rumo)

| Vídeo | Andando | Correndo | Andar ÷ correr |
|---|---|---|---|
| 234406, rumo ~-155° | 5,8-6,4 (q3-9) | 7,9-8,3 (q15-30) | **0,75** |
| 233848, rumo ~25° | 6,3-6,8 (q4-8) | 8,3-8,5 (q68-70) | **0,78** |
| 234406, rumo ~-30° | 6,1-6,4 (q291-309) | 7,5-8,2 (q312-318) | **0,78-0,82** |
| 233913, rumo ~-145° | 4,4 (q3-9) | 7,3-7,5 (q12-27) | **0,60** |

**Medido:** andar ≈ **0,6 a 0,8 × correr** (média ~0,73). Bate com o 0,8 do OpenMU, dentro do erro da medida (a média de 5 quadros também borra a troca). Na foice, 235846 dá 5 contra 11-13 (~0,45), mas o chão de neve dá leitura instável: **fraco**.

### 3.3 O que zera o embalo

- **Parar zera** (Medido): 233848, parado q76-94 (0,6 s), anda de novo q97-~125; 234406, parado em q285, anda de novo q288-311.
- **Golpe zera** (Medido): 233821 anda ~1,2 s depois do golpe.
- **Virar sem parar não zera** (Medido, média):
  - 233821 vira em q72-76, a velocidade cai a 5,5 e o herói sai correndo;
  - 234343 vira em q21-24 e sai correndo;
  - 234406 faz a curva em q309-324 e entra na corrida.
- Nos três casos a troca para correr **coincide** com a virada. **Hipótese:** cada clique novo durante o andar não zera; não dá para saber se a virada até apressa a troca.
- **233848, q72-124** (a pergunta do Director): **é uma parada**, não uma virada. A velocidade vai a zero de q76 a q94 (0,6 s). Ali a lâmina branca fica baixa, deitada para o lado, e a roxa na diagonal. O herói sai andando em q97 com a mesma pose baixa, a ~0,8 da corrida, e as lâminas sobem por volta de q122-130.
- **Levar dano:** não filmado. **Hipótese:** não zera (no original o personagem não para quando apanha).
- **Pose do andar** com duas espadas (vídeos 233821, 234406 q288, 233848 q97): lâminas para baixo e para fora, como o parado F1, ou baixa e deitada para o lado vista de 3/4. Combina com o `WalkDual` de hoje. Com espada e escudo (234343 q3-21): espada para baixo e para fora. Na foice: a pose "erguida no ombro" de 235846 q100-130 é a mais lenta (Hipótese: é o andar).

**Primeira leva** (BialZinhu, Devias): não medida. O chão de neve, quase sem textura, dá velocidade instável (`182233`, tentado).

## 4. Regra proposta

### 4.1 Números

| Item | Valor proposto | Por quê | Marcação |
|---|---|---|---|
| Tempo andando antes de correr (`RunAfter`) | **0,8 s** de movimento contínuo fora da cidade | mediana das fases que partem de parada vista (0,6-1,25 s); ~2 passos | Medido + Hipótese |
| Troca no passo | a troca espera o próximo pé no chão do `Walk` (fase 0,27 do clipe, já medida em `StartPhasesOf`), até no máximo 0,2 s depois de `RunAfter` | sem isso o pé patina na troca (problema da #178) | próprio |
| Velocidade na fase de andar, fora da cidade | **a mesma do andar na cidade: 2,2 m/s** (alternativa na parte 6, ponto A2) | no original o andar fora é a mesma velocidade do andar na cidade (12 nos dois); reaproveita o `Walk`, feito para 2,2, sem acelerar o clipe | Confirmado (estrutura) + #124 (número) |
| Velocidade correndo | 4,5 m/s (sem mudança) | #124 | aprovado |
| Passagem de velocidade | de 2,2 a 4,5 em **0,25 s**, junto com a troca de clipe (o `Run` entra pela fase 0,10, já medida) | evita tranco (#116) | próprio |
| Parada que zera o embalo | velocidade zero por **mais de 0,15 s** (≈ 4-5 quadros) | absorve a parada de um quadro entre dois cliques; a parada de 0,6 s do 233848 zera | Hipótese (0,15 s não medido) |

### 4.2 O que zera e o que não zera

- **Zera:**
  - parar por mais de 0,15 s;
  - atacar ou usar habilidade (o herói para);
  - travar na parede e largar a ordem (#133);
  - teleporte, Investida, morrer e voltar, trocar de mapa;
  - entrar na cidade.
- **Não zera:** virar, clique novo enquanto anda, perseguir monstro, levar dano, mudar de rumo no caminho.
- **Lentidão e congelamento** (× 0,5 e × 0,33 no original): multiplicam a velocidade da fase em que o herói está, sem zerar o embalo.

### 4.3 Na cidade

Mantém a #124: **dentro da zona segura sempre anda**, a 2,2 m/s, sem embalo (Confirmado como no original). Saindo da cidade, o relógio do embalo começa na borda: anda 0,8 s fora e corre. Entrando na cidade correndo, passa a andar na hora, com a mesma passagem de 0,25 s ao contrário.

**Hipótese:** o original conta o tempo da mesma forma; não há fonte.

### 4.4 Cavalo do Dark Lord, outros jogadores e monstros

- **Cavalo** (#82, +25%): vale a mesma regra, com os +25% por cima das duas velocidades (2,75 e 5,6 m/s).
  - **Hipótese:** no original as montarias têm velocidade própria (15-19) e animação própria. O projeto ainda não tem animação de montaria; quando tiver, rever se a montaria tem fase de andar.
- **Outros jogadores na tela:**
  - o cliente aplica a **mesma regra localmente** para cada um: conta quanto tempo ele está se movendo desde a última parada e toca `Walk`/`Run` e move na velocidade da fase;
  - não precisa de dado novo do servidor;
  - a correção de posição que já existe (salta quando passa de 6 m, `Game.Players.cs:220-225`) absorve a diferença.
- **Monstros:** não mudam (andam e correm pelas regras deles; o embalo é do personagem jogador).

### 4.5 Servidor (sem escrever código)

- **Validação de distância:** nada muda. O limite de 50 unidades por pedido continua cobrindo a corrida. O andar inicial deixa o cliente mais devagar, nunca mais rápido.
- **Validação de velocidade:** hoje não existe (pendência do `WorldService`). Quando entrar, o teto é a **velocidade de corrida** (× 1,25 no cavalo) desde o primeiro passo, como o OpenMU faz. O servidor não precisa acompanhar a fase de andar; é só do cliente.
- **Posição:** sem mudança. O servidor recebe a posição do cliente como hoje.
- **Regra compartilhada:** `RunAfter`, a parada de 0,15 s e a passagem de 0,25 s ficam em `MovementRules` (compartilhado, como as velocidades), para o cliente usar no herói e nos outros jogadores e o teste cobrir os casos de borda.

### 4.6 Casos de borda

- **Clique perto** (destino a menos de ~1,8 m = 0,8 s × 2,2): o herói chega andando e nunca corre. Bate com 233900, que vai andando até um esqueleto a poucos metros.
- **Clique segurado, ou cliques seguidos sem parar:** um embalo só, corre depois de 0,8 s.
- **Parado na borda da cidade, um passo para fora:** anda, como em qualquer começo.
- **Travado na parede** (#133): parou, então zera.
- **Lentidão no meio da corrida:** continua correndo, mais devagar.
- **Outra classe:** igual (o movimento é o mesmo para todas, segundo a decisão #168 e o pedido do Diretor).

## 5. Diferenças do original e por quê

| Original | Proposta | Motivo |
|---|---|---|
| Só corre quem tem botas +5 (ou asas, montaria, DL/MG/RF) | todos correm fora da cidade | o projeto nunca exigiu (#124 diz "corre fora"); mudar é decisão do Diretor (parte 6, A3) |
| Andar = 0,8 × correr (12 e 15) | andar = 0,49 × correr (2,2 e 4,5) | número aprovado na #124 ("próprio"); manter ou mudar é a decisão A2 |
| Tempo até correr: não publicado ("alguns segundos") | 0,8 s | medido nos vídeos; parâmetro ajustável |
| Animação de montaria própria | o cavalo usa o andar e a corrida a pé com +25% | o projeto ainda não tem montaria animada |

## 6. O que é decisão de quem

**Categoria A (Diretor).** Mudam regra aprovada ou o jeito de jogar.

- **A1. Fora da cidade, começar andando e só depois correr.** Muda o texto da #124 ("fora dela corre"). O Diretor já pediu ("começa andando depois ele pega embalo e começa a correr"); falta ele aprovar o número de 0,8 s, ou dizer se quer um embalo mais curto (0,35 s, o que se vê no começo do 233848).
- **A2. A velocidade do andar.**
  - (a) manter 2,2 m/s (a fase de andar fica bem mais lenta que a corrida, metade);
  - (b) usar a razão do original, andar = 0,8 × correr = **3,6 m/s**, na cidade e na fase de andar; o `Walk` teria de ser refeito para 3,6 m/s, senão o passo fica apressado (crítica da #168);
  - (c) 3,6 m/s só na fase de andar fora da cidade e 2,2 m/s na cidade;
  - **Recomendação: (a) agora**: reaproveita o clipe aprovado e a diferença de ritmo se vê bem. Se o Diretor achar o começo arrastado, passar para (b) junto com o clipe novo.
- **A3. Botas +5 para correr** (e asas e cavalo; DL e MG sempre), como no original.
  - (a) não exigir (todos correm, como hoje);
  - (b) exigir como no original;
  - **Recomendação: (a)**, com o registro da diferença. Com o andar a 2,2 m/s, quem não tem botas +5 andaria a metade da velocidade o tempo todo, um castigo bem maior que no original (0,8). Se o Diretor quiser (b), tem de vir junto com A2 (b).
- **A4.** Manter "na cidade sempre anda". **Recomendação: manter** (é o original).

**Categoria B (seguir o original ou ajuste técnico, sem mudar regra aprovada).**

- O que zera o embalo (4.2).
- A troca no pé de apoio.
- A passagem de 0,25 s.
- A regra valer igual para os outros jogadores.
- O servidor sem mudança.
- O teto de velocidade de corrida numa validação futura.

**Decisões tocadas:**
- **#124**: muda a regra fora da cidade (A1) e talvez o 2,2 (A2).
- **#178**: a saída do parado e a troca no pé.
- **#168**: velocidades para que os clipes foram feitos.
- **#126**: ritmo dos clipes.
- **#116**: movimento sem trancos.
- **#82**: cavalo, +25%.
- **#133**: travado zera.
- **#4**: referência 97d/99i.

## 7. Não encontrado

- O tempo ou o número de passos do original para começar a correr (só "alguns segundos", numa fonte).
- Se as montarias e as asas também começam andando.
- Se levar dano zera o embalo.
- A distância andada em metros nos vídeos.
- Se a parada que zera tem um mínimo de tempo.
