# Parecer do Crítico do Projeto: herói (Dark Knight) e monstros (aranha, dragãozinho, dourados)

Data: 2026-12-07. Autor: Crítico do Projeto (decisão #165).
Escopo: duas entregas de animação. Não corrigi nada; só olhei, medi e escrevi este parecer.
"Aprovado", neste papel, quer dizer "pode ser mostrado ao Diretor", nunca "está decidido".

## Resumo em seis linhas

| Entrega | Veredito | Motivo em uma linha |
|---|---|---|
| 1. Animações do Dark Knight | **REPROVADO** (volta para a equipe) | Braço, pegada e arma foram consertados de verdade, mas o parado virou estátua (o pedido era justamente "tá meio duro") e o andar ficou de pernas mais abertas do que antes. |
| 2. Aranha, dragãozinho e dourados | **APROVADO COM RESSALVAS** | Lê-se como aranha e como dragão; o dourado lê-se como ouro. Ressalvas: postura do dragão afastou-se do MU (decisão do Diretor), bote do dourado atravessa o herói, Golden Soldier é um guarda baixinho sem morte própria. |

Veredito geral da rodada: **REPROVADO** por causa da entrega 1. A entrega 2 pode ser mostrada com os avisos.

---

## Como conferi (vale para as duas entregas)

Tudo abaixo foi produzido por mim, fora do repositório, em `C:\tmp\critico168\`. Não usei as fotos nem as contas do autor como prova; li as dele só para saber o que ele afirma.

- **Leitor próprio de .glb** (`C:\tmp\critico168\glbx.py`, Python + numpy), independente dos scripts do autor: amostrei os 13 clipes do herói a 60 quadros por segundo e medi joelho, cotovelo, punho, cabeça, tronco, distância entre os pés, pegada e lâmina (`medir.py`, `resumo.py`, `tranco.py`, `perfil_vel.py`, `amplitude.py`, `pele.py`). Fiz as mesmas medidas no arquivo de antes (`C:\tmp\heroi168\original\hero_knight.glb`) para comparar.
- **Estúdio**: 225 fotos sem armadura em seis vistas (frente, perfil, perfil esquerdo, cima, câmera do jogo, câmera do jogo de perto) em `C:\tmp\critico168\est\a`; 146 com a armadura Set1 em `est\b`; mão de perto sem e com manopla em `est\mao0` e `est\mao1`; um filme de 261 quadros com as misturas do jogo em `est\filme`. Folhas de contato em `C:\tmp\critico168\folhas\`.
- **Dentro do jogo**: rodei o cliente a partir da cópia de teste `C:\tmp\mu167` (modo offline), com o herói parado, andando, virando, correndo, batendo, apanhando e morrendo (`C:\tmp\critico168\jogo\`, com `quadros.csv` e `relato.txt`), e os monstros vivos atacando o herói, mais as folhas por clipe em Lorencia, Noria e Devias (`C:\tmp\critico168\monstros\vivo`, `folhas`, `noria`, `devias`).
- **Referência**: quadros que tirei dos vídeos do Diretor (gravação de tela pelo celular) em `C:\tmp\critico168\ref\`. Só referência visual; nenhum arquivo do jogo original foi usado.

**O que mexi na cópia de teste (e só nela):** copiei `Tools/Blender/monstros/AjudanteDeTeste.cs` para `C:\tmp\mu167\Client\Scripts\` e recompilei lá (0 erros; o DLL anterior está guardado em `C:\tmp\critico168\bak\`). Nada em `C:\MUClassicEvolution` foi alterado além deste arquivo. O Godot, o servidor e o Blender do Diretor estavam abertos e não foram tocados.

**Limite do meu método:** julguei movimento por sequências de quadros e por números de velocidade, não assistindo em tempo real numa tela. O que digo sobre "fluidez" é o que as sequências e as medidas mostram; a impressão final em movimento é do Diretor.

---

# ENTREGA 1: animações do Dark Knight

## VEREDITO: REPROVADO

Dois defeitos graves, ambos contra palavras do próprio Diretor. O resto do pedido (braço, mão, arma) foi atendido e conferido; a correção deve preservar isso.

## O que o Diretor pediu (palavras dele) e o que achei

| Palavra do Diretor | Achado | Situação |
|---|---|---|
| "tá meio duro" | O parado quase não se mexe; o tronco é um bloco no andar e na corrida | **Não atendido** |
| "os braços esquisito ... muito aberto e envergado pra trás" | Braço solto ao lado do corpo, cotovelo dobra para a frente | Atendido |
| "a arma ele não segura direito ... a mão dele tá toda torta" | Cabo dentro do punho fechado, punho até 24 graus | Atendido |
| "a arma não tá do jeito certo na mão" | Espada apontando para o chão no parado e no andar | Atendido |
| "arreganhado com as pernas abertas" | Andar e corrida ficaram **mais** abertos do que antes | **Piorou** |
| "um velho de 100 anos com problema nas costas" / "parece que tá sentado" | Ereto, joelho quase esticado | Atendido |
| "não dá pra ver o rosto" | Dá de frente e de perto; da câmera do jogo vê-se cabelo | Pela metade |
| "sem fluidez" | Sem tranco nem emenda; mas golpe em pose-a-pose e tronco rígido | Pela metade |
| "melhora a animação de andar e correr, usa o personagem do MU como referência" | Braço oposto à perna, arma para o chão; cadência apressada | Pela metade |
| "ajeitar também a de atacar" | Arma sobe atrás do ombro, corta na altura do ombro, segura a pose | Atendido (com ressalva de perto) |

## DEFEITOS GRAVES

### G1. O parado virou uma estátua (clipe Idle, os 6,0 s inteiros)

- **Contraria:** "Tem como melhorar a animação do personagem que tá meio duro".
- **Medida (minha, 60 Hz):** em 6 segundos o peito e o quadril sobem e descem **0,2 cm**; o balanço lateral é de 2,0 a 2,7 cm; as mãos andam no máximo 3,9 cm; a ponta da espada, 7 cm. O punho esquerdo fica constante em 5,7 graus e todos os dedos têm uma única chave em todos os clipes. O arquivo de antes tinha 18 a 20 cm de troca de peso e 2,2 cm de altura.
- **Na câmera do jogo** a escala é de cerca de 0,64 pixel por centímetro: 0,2 cm de respiração é zero pixel; 2,7 cm de balanço é menos de 2 pixels.
- **Prova:** `C:\tmp\critico168\folhas\jogo_parado.jpg` (cinco quadros meus dentro do jogo, ao longo de 3 s: idênticos); `C:\tmp\critico168\amplitude.py` e `novo.json` / `orig.json`.
- **Por que é grave:** é a pose em que o herói passa a maior parte do tempo, e a queixa que abriu o pedido foi "duro". A postura está certa (ver "o que está bom"); o que falta é vida.
- **Sugestão:** manter exatamente a pose atual e acrescentar movimento por cima: respiração de 1,5 a 2 cm no peito com os ombros acompanhando, troca de peso lenta, ponta da espada oscilando 3 a 4 cm, cabeça que olha de leve para os lados uma vez por ciclo.

### G2. Anda e corre de pernas abertas, mais do que antes (clipes Walk e Run, o ciclo inteiro)

- **Contraria:** "arreganhado com as pernas abertas" (rejeição anterior) e "movimentos de pessoas humanas normalmente".
- **Medida (minha):** distância lateral entre os tornozelos no Walk: **35,5 a 36,3 cm** (antes: 20 a 22,5 cm). No Run: 23 a 25 cm (antes: 11 a 18 cm). No Idle: 42,2 cm (antes 39,5 cm). Uma pessoa anda com cerca de 10 cm entre as linhas dos pés. O herói anda com os pés na largura dos ombros.
- **Prova:** `C:\tmp\critico168\folhas\walk_frente.jpg` e `walk_frente_zoom.jpg` (de frente, as coxas nunca se aproximam em nenhum quadro do ciclo); `run_frente.jpg`.
- **Ressalva honesta:** de frente e de perto é evidente. Da câmera do jogo, alta e de lado, aparece menos (`folhas\jogo_andando.jpg`: lê-se como gente andando). Classifico como grave porque é uma piora medida num ponto que o Diretor já rejeitou com essas palavras; se ele vai notar na câmera do jogo, eu **suponho**, não vi.
- **Observação sobre o parado:** nos vídeos dele o personagem do MU fica mesmo de pernas afastadas quando parado (`C:\tmp\critico168\ref\v1_zoom_parado_andar.jpg`), então os 42 cm do Idle são defensáveis. O problema é o andar e a corrida.
- **Sugestão:** fechar a passada para 12 a 15 cm no Walk e 8 a 12 cm no Run, com o pé de apoio vindo para baixo do quadril.

## DEFEITOS MÉDIOS

### M1. Tronco em bloco no andar e na corrida (Walk e Run)
Cabeça, peito e os dois ombros têm a mesma amplitude (Walk: 4,0 a 4,1 cm de sobe-e-desce; Run: 6,7 a 7,3 cm); o peito gira só ±3,9 graus no andar; para a frente e para trás, no máximo 2,4 cm. O braço da espada quase não balança: a mão direita percorre 12,5 cm no andar contra 36,8 cm da esquerda (22,9 contra 39 na corrida), com o cotovelo direito variando só 10 a 13 graus. De frente, o corpo da cintura para cima é o mesmo desenho em todos os quadros. Prova: `folhas\walk_frente_zoom.jpg`, `folhas\run_frente.jpg`, `amplitude.py`. É aqui que mais "parece boneco". Sugestão: contra-rotação de ombros e bacia (±8 graus no andar, ±12 na corrida) e um pouco de balanço no braço da arma.

### M2. Passinho apressado (Walk e Run dentro do jogo)
Confirmo o que o autor admitiu: o jogo toca o Walk a 1,257x e o Run a 1,286x. Dá um ciclo de 0,69 s no andar (cerca de 174 passos por minuto a 2,2 m/s) e 0,57 s na corrida (cerca de 210 passos por minuto). Uma pessoa anda a 110 a 120 e corre a 160 a 180. Sugestão: refazer os dois clipes para 2,2 e 4,5 m/s com a passada mais longa, em vez de acelerar o clipe.

### M3. Pé patina nas curvas e ao parar (dentro do jogo; é código do cliente, não o clipe)
Em linha reta o pé não escorrega: medi no máximo 1,5 cm por apoio andando e 0,3 a 0,6 cm correndo, o que confirma o autor. Na curva, não: numa meia-volta andando, o pé de apoio percorreu **32,8 cm** (esquerdo) e **62,2 cm** (direito) de caminho, porque o corpo cai para 1,4 a 1,8 m/s e o clipe continua a 1,257x. O autor declara 9 a 17 cm; a minha curva foi mais fechada que a dele, e deu pior. Ao parar: 16,4 e 7,1 cm vindo do andar, 10,5 cm vindo da corrida, durante os 0,22 s de mistura. Prova: `C:\tmp\critico168\jogo\quadros.csv`, `folhas\jogo_andando_volta.jpg`. Sugestão: amarrar a velocidade do clipe à velocidade real do corpo.

### M4. O golpe é pose-a-pose (clipe Attack; vale para Attack2 e os golpes de habilidade)
A preparação segura cerca de 4 quadros, o corte acontece em 3 quadros (quadros 6 a 9; a ponta da espada chega a 43 m/s), e depois o corpo inteiro congela por cerca de 7 quadros (0,27 s no jogo), com os pés pregados numa base larga e simétrica, sem peso indo para a frente nem acomodação no fim. De perfil, a pose segurada lê-se inclinada para trás com os joelhos dobrados (131 e 146 graus). O Diretor pediu a pose segurada e ela está lá: da câmera do jogo o golpe lê bem (`folhas\jogo_batendo.jpg`). De perto é robótico (`folhas\attack_perfil.jpg`, `attack_frente.jpg`). O SkillSpin gira a velocidade constante (91 cm por quadro na ponta, sem arranque nem freio). Sugestão: um passo do pé da frente no corte, 2 quadros de passagem além da pose e volta a ela.

## DEFEITOS LEVES

- **L1. Braço atrasado na corrida (Run).** A correlação do braço com a perna oposta é 0,47 (no Walk é 0,96 a 0,97); a mão chega ao extremo cerca de 0,13 s depois do pé oposto (18% do ciclo).
- **L2. Morte (Death).** Dos quadros 4 a 24 os dois braços vão retos para a frente com a espada na horizontal ("sonâmbulo"); entre 0,67 e 0,8 s ele agacha como quem senta, depois deita de costas; o quadril escorrega 1,2 cm por quadro durante 8 quadros depois de cair. Da câmera do jogo passa (`folhas\jogo_morrendo.jpg`); de perto não (`folhas\death_perfil.jpg`).
- **L3. Inclinação da corrida.** O autor diz 16 graus; eu meço 11 a 12 graus do quadril ao pescoço. Pode ser diferença de critério (ele pode medir o osso da coluna). A corrida do MU nos vídeos é bem mais inclinada (`ref\v2_zoom_correr.jpg`).
- **L4. Rosto na corrida.** A cabeça aponta 5 a 7 graus para baixo; da câmera do jogo, correndo, só se vê o topo do cabelo.
- **L5. Manopla do Set1.** Uma lasca branca no punho interno, visível só de baixo (`est\mao1`). É do modelo, não da animação.

## Respostas às seis perguntas

**(a) Parece gente e parece o MU dos vídeos, ou é robótico?**
A **postura** agora é de gente e é a do MU: ereto, braços em "A" ao lado do corpo, arma apontando para o chão, golpe que sobe atrás do ombro e segura a pose. O **movimento** ainda é mecânico em quatro lugares: o parado (G1), o tronco em bloco no andar e na corrida (M1), a passada aberta (G2) e o congelamento do golpe visto de perto (M4).

**(b) Tranco, estalo ou pose quebrada? Emendas e transições?**
Não achei. Emenda dos ciclos: 0,00 cm em Idle, Walk e Run. Todos os clipes de ação começam e terminam na pose de parado (0,0 cm). Nenhum pico de aceleração nos ciclos. No filme com as misturas do jogo (parado, andar, parado, correr, golpe, parado, segundo golpe, parado, correr, parado, apanhar) não vi estalo (`C:\tmp\critico168\est\filme`). Os únicos defeitos de transição são os de M3 (pé patinando ao virar e ao parar).

**(c) A mão e a espada convencem?**
Sim, de perto e da câmera do jogo. Parado: lâmina a 28 a 32 graus do antebraço (pegada de aperto de mão), nós dos dedos a 2,9 cm do eixo do cabo e dentro do trecho da empunhadura, pomo atrás do punho, ponta a 26 cm do chão e 59 graus para baixo. A pegada se mantém durante o golpe inteiro (`folhas\mao0_attack.jpg`). Punho: 15 a 21 graus parado, no máximo 24 no golpe.

**(d) O rosto aparece?**
Sem elmo, de frente e de perto, sim (a franja cobre parte dos olhos; o olhar vai 2,5 a 3,5 graus para baixo, o que confere com os "3 graus" do autor). Da câmera do jogo, que é alta, vê-se mais cabelo que rosto, e correndo quase só cabelo. Com o Set1 o elmo cobre o rosto, e isso é do desenho da peça; o botão "Ocultar elmo" existe.

**(e) Com a armadura Set1, algo atravessa?**
Testei a lâmina contra as malhas do corpo e do Set1, com a pele deformada pelo esqueleto, em todos os quadros dos 13 clipes (30 Hz): a lâmina fica livre em todos (`C:\tmp\critico168\pele.py`). Nas 146 fotos com armadura não vi peça atravessando outra. **Não testei** ombreira contra elmo nem manopla contra coxa por medida, só por olho.

**(f) O que o Diretor provavelmente vai rejeitar de novo?**
Na ordem em que eu apostaria: (1) o parado sem vida, "duro"; (2) o andar de pernas abertas com o tronco travado, que de frente parece um fisiculturista gingando; (3) o passo apressado; (4) o pé patinando na curva; (5) não ver o rosto na câmera do jogo; (6) a morte com os braços de sonâmbulo, se ele olhar de perto.

## Afirmações do autor, uma a uma

| Afirmação | Minha medida | Confere? |
|---|---|---|
| Braço solto junto ao corpo | Abdução 18 a 21 graus; mãos na linha do quadril | Sim |
| Cotovelo só dobra para a frente | Azimute da dobra de −5 a −9 graus (para a frente) em Idle, Walk, Run e Attack; nos outros clipes, só por olho | Sim |
| "fora do limite: 1774 → 0" | Não recontei pelo critério dele; não achei nenhum quadro com braço atrás das costas | Não contradito |
| Cabo dentro da palma, dedos fechados | 2,9 cm do eixo, dentro da empunhadura | Sim |
| Punho até 24 graus | Máximo 24 | Sim |
| Arma para o chão no parado | −59 graus, ponta a 26 cm do chão | Sim |
| Joelho 162 a 171 graus no parado | 162,5 a 171,1 | Sim |
| Olhar 3 graus para baixo | 2,5 a 3,5 | Sim |
| Braço oposto à perna | Walk 0,96 a 0,97; **Run 0,47** | Walk sim; Run pela metade |
| Tronco 16 graus na corrida | 11 a 12 (quadril ao pescoço) | Diverge (critério?) |
| Golpe: sobe atrás do ombro, corta na altura do ombro, segura, volta rápido | Ponta a 2,1 m sobre o ombro direito; corte nos quadros 6 a 9; segura dos quadros 10 a 17; volta de 18 a 24 | Sim |
| Pé não escorrega em linha reta | Até 1,5 cm andando; 0,3 a 0,6 correndo | Sim |
| 9 a 17 cm de escorregão em curva | 32,8 e 62,2 cm numa meia-volta | **Pior do que o declarado** |
| Clipes 26 a 29% mais rápidos que o natural | 1,257x e 1,286x | Sim |
| Herói abre com o modelo novo | Vi no jogo: Idle, Walk 1,257x, Run 1,286x, Attack 0,85x | Sim |

## O QUE ESTÁ BOM E NÃO DEVE SER MEXIDO

A pose do parado (ereta, joelho, cabeça), os braços ao lado do corpo com o cotovelo dobrando para a frente, a pegada e o ângulo da espada, a arma para o chão, a forma do golpe (subir atrás do ombro, cortar na altura do ombro, segurar), as emendas dos ciclos e a lâmina livre do corpo e da armadura. A correção de G1 e G2 deve somar movimento a isso, não refazer.

## IDEIAS PARA MELHORAR (ideias, não ordens)

- Parado em duas camadas: respiração contínua e, a cada 6 s, um gesto pequeno (ajeitar o peso, girar o punho da espada).
- Uma variação de parado a cada 20 ou 30 s (olhar para o lado), como nos jogos do gênero.
- No golpe, o pé da frente avança meio passo e volta; isso tira a simetria da base sem perder a pose segurada.
- Na corrida, inclinar mais o tronco e levantar o queixo: resolve L3 e L4 juntos e fica mais perto do vídeo.
- Como ele é a base de todas as classes, vale a pena acertar Idle, Walk e Run antes de copiar para qualquer outra.

## NÃO CONFERI

- O jogo ligado ao servidor (rodei offline) e a troca de animação com atraso de rede.
- As habilidades (SkillDown, SkillUp, SkillSpin, SkillSlash, SkillThrust, Buff) dentro do jogo; só no estúdio.
- A armadura Set1 dentro do jogo; só no estúdio.
- Quadros por segundo: o jogo do Diretor estava aberto.
- As outras classes usando esta base.
- A impressão em tempo real numa tela (ver "limite do meu método").

## Observação fora do escopo da animação

No vídeo do autor (`jogo_andando.mp4`) e na minha rodada (`folhas\jogo_andando.jpg`, última linha) o herói sobe na bancada de uma barraca do mercado. A ferramenta de teste define o destino por reflexão e pode ter pulado a regra de caminho; **não medi a colisão**. Fica o aviso para quem cuida do cenário.

## SÓ MELHORA COM CRÉDITO

Nada. Tudo o que apontei se resolve nos scripts de pose e no código do cliente.

## DECISÃO DO DIRETOR NECESSÁRIA

1. O parado do MU tem as pernas afastadas. Ele quer esse afastamento (42 cm) ou mais fechado?
2. A pose segurada do golpe: quanto tempo? Hoje são 0,27 s com o corpo totalmente imóvel.
3. O rosto na câmera do jogo importa a ponto de levantar o queixo do herói, ou basta de perto?

---

# ENTREGA 2: aranha, dragãozinho e dourados (rodada #167, já no repositório)

## VEREDITO: APROVADO COM RESSALVAS

Sem defeito grave pelas minhas réguas. Há um ponto que só o Diretor decide (a postura do dragão) e três médios que ele deve saber antes de olhar.

## O que eu esperava ver e o que vi

- **Aranha andando, atacando, morrendo:** esperava pernas alternadas e corpo baixo. **Vi** isso. Marcha em dois grupos alternados (pernas E1, E3, D2, D4 levantam em 15 a 25% do ciclo; E2, E4, D1, D3 em 65 a 75%), pé sobe 13 cm, cada pé fica no chão 58 a 61% do ciclo e escorrega no máximo 1,2 cm. Parada: só as pernas da frente e os palpos mexem, o corpo oscila 2 a 3 cm. Ataque: o corpo dá o bote de 0,25 a 0,7 m, as pernas da frente sobem a 0,51 m e descem, as outras ficam plantadas. Morte: o corpo desce 31 cm, as pernas encolhem, some. Lê-se como aranha de longe e de perto. Fotos: `C:\tmp\critico168\folhas\m_aranha_folhas.jpg`, `m_aranha_vivo_a.jpg`, `m_aranha_vivo_b.jpg`, `m_aranha_zoom.jpg`.
- **Dragão voando, mordendo, caindo:** esperava asas batendo e o bote de cabeça. **Vi** isso. Idle 2,0 s, Walk 0,8 s, Attack 1,0 s (acerta aos 0,367 s), Death 1,3 s. A mordida leva a cabeça até 1,18 m à frente; a morte cai e fica estendido com as asas abertas. Fotos: `folhas\m_dragao_vivo.jpg`, `m_dragao_bote_zoom.jpg`, `m_dragao_zoom.jpg`.
- **Dourado como ouro, não amarelo chapado:** esperava o risco de sair "pintado de amarelo". **Vi** ouro polido: rampa de bronze escuro nas reentrâncias a dourado claro nas arestas, brilho especular que muda com a luz. Vale para o Golden Budge Dragon, o Golden Goblin e o Golden Titan. Fotos: `C:\tmp\critico168\monstros\folhas\ouro_budge_perto_2.jpg` (ao lado do comum), `monstros\noria\ouro_golden_goblin_tela.jpg`, `monstros\devias\ouro_golden_titan_perto_1.jpg`.

## DEFEITOS GRAVES

Nenhum.

## DEFEITOS MÉDIOS

### M1. A postura nova do dragão se afastou do MU (clipes Idle e Walk do `budge_dragon.glb`)
- **Régua:** "O desenho segue o MU original (a loja é aquela loja, o monstro é aquele monstro); o estilo é nosso" (`Documentation/Workflows/PIPELINE_DE_ARTE.md`, linha 23) e a orientação do Diretor de que monstro segue o original mudando só o estilo.
- **O que vi:** o corpo fica a 33 a 36 graus da horizontal no Idle e a 17 a 20 graus no Walk: voa deitado, de cauda comprida esticada, como um pterossauro. No vídeo do próprio Diretor (`C:\tmp\critico168\ref\v1_budge_b.jpg`) o Budge Dragon do MU é pequeno, compacto, **em pé no ar**, com as asas abertas para os lados. A versão de antes desta rodada era em pé (`Documentation/Lorencia/conceitos/rodada_167/monstro_antes_dragao_idle_blender.jpg`).
- **Perda ou ganho de leitura?** As duas coisas, e é por isso que não classifico como grave. **Ganho** de leitura como "bicho que voa e morde": da câmera alta do jogo a envergadura aparece inteira e a cabeça aponta para o alvo. **Perda** de fidelidade: deixou de parecer o Budge Dragon e passou a parecer um dragão genérico em voo de cruzeiro.
- **Sugestão:** meio-termo. Parado no ar em pé (60 a 70 graus), como no MU; inclinar só ao perseguir e deitar só no bote.
- **Por que médio e não grave:** a regra fala do desenho, e o desenho do corpo (cauda longa, focinho comprido) vem de antes desta rodada; a postura é defensável pela leitura. Mas é identidade visual: quem decide é o Diretor (ver o fim).

### M2. O bote do Golden Budge Dragon atravessa o herói (clipe Attack, de 0,3 a 0,6 s)
Com a escala de 1,2x o avanço da cabeça cresce junto e a distância de ataque não: a cabeça termina além da cabeça do herói e a asa passa por dentro dele por cerca de 0,3 s. Prova: `C:\tmp\critico168\folhas\m_dourado_bote_zoom.jpg`. No dragão comum (1,0x) a mordida pousa no ombro sem atravessar (`folhas\m_dragao_bote_zoom.jpg`). **Suponho** (não vi atacando) que no Golden Dragon (2,0x) e no Red Dragon (2,2x) seja bem pior: pela conta, o avanço da cabeça passa de 1,18 m para cerca de 2,4 e 2,6 m. Sugestão: afastar o monstro do alvo na proporção da escala, ou limitar o avanço do bote.

### M3. Golden Soldier não parece o que é (corpo provisório, declarado)
É o "Guarda da Cidade" pintado de ouro a 1,12x: fica da altura do herói ou um pouco menos, atarracado, de lança. Ao lado do Golden Titan parece um boneco (`C:\tmp\critico168\monstros\devias\ouro_golden_titan_tela.jpg`). Além disso **não tem clipe de morte** (clipes: Attack, Idle, Walk): ao morrer cai no tombo genérico do código, de lado, e afunda no chão (`Client/Scripts/Game.cs`, `PlayDeath`). O autor declarou o corpo como provisório; a falta da morte aparece na medida dele, mas não como aviso. Não vi essa morte acontecer; li o código.

### M4. Golden Dragon e Red Dragon são o dragãozinho ampliado (provisórios, declarados)
O Golden Dragon é o Budge Dragon a 2,0x e o Red Dragon a 2,2x com tinta: o Red Dragon sai de corpo arroxeado com asas vermelhas, não vermelho (`C:\tmp\critico168\monstros\folhas\ouro_dragoes_tela.jpg`). Lado a lado, os três são visivelmente o mesmo bicho em três tamanhos. Serve de marcador; não serve de chefe.

## DEFEITOS LEVES

- **L1.** A aranha é quase preta sobre grama escura; os olhos vermelhos ajudam, mas na sombra das árvores ela some.
- **L2.** O clipe Walk da aranha carrega deslocamento na raiz (0,833 m por ciclo); o jogo descarta. Não causa defeito hoje; fica o registro.
- **L3.** O Budge Dragon comum é lilás-esbranquiçado com asas rosa; o do MU é vermelho. O modelo e a pintura são de antes desta rodada.
- **L4.** No Golden Titan aparecem pontinhos escuros soltos perto do machado e do corpo no ataque e na morte (`monstros\devias\ouro_golden_titan_death.jpg`). **Suponho** que sejam pedacinhos soltos da malha do gigante; não investiguei.
- **L5.** No relatório do autor aparece "golpe aos 0.000 s" para os dourados de corpo de goblin. Não é defeito: o clipe de 6,6 s é tocado só no trecho do golpe, acelerado (decisão #132, `Game.cs`, `PlayAttack`). A linha do relatório é que engana.

## DA RODADA ANTERIOR

Meu parecer `2026-12-06_critico_rodada_167.md` não cobriu os monstros nem as animações do herói. Não há defeito meu a reconferir nestas duas entregas.

## O QUE ESTÁ BOM E NÃO DEVE SER MEXIDO

A marcha da aranha (alternância e pé firme no chão), o bote das pernas da frente, a mordida do dragão comum na escala 1,0x e o material de ouro (`Client/Shaders/monster_gold.gdshader`): a rampa e o brilho estão no ponto.

## IDEIAS PARA MELHORAR (ideias, não ordens)

- Dragão: três posturas ligadas à situação (em pé parado, inclinado perseguindo, deitado no bote). Recupera o MU sem perder a leitura.
- Aranha: um contorno de luz fraco ou um tom arroxeado no abdômen para destacar na sombra.
- Dourados: um brilho curto ao nascer e o nome em dourado no rótulo, para o jogador perceber de longe que é o raro.
- Golden Soldier, enquanto não houver corpo próprio: subir a escala para ficar claramente maior que o herói.

## NÃO CONFERI

- Golden Dragon e Red Dragon **atacando** o herói (só parados, andando, no clipe de ataque sem alvo e morrendo). O que digo do bote deles é conta, não foto.
- A morte do Golden Soldier acontecendo (li o código).
- Os dourados ligados ao servidor: nascimento, prêmio, frequência.
- Som.
- Quadros por segundo com vários dourados na tela.
- A fidelidade dos dourados ao MU: os vídeos do Diretor não mostram nenhum dourado, e eu não uso imagem do jogo original. O que digo sobre "não parece o que é" compara com o tamanho e o peso que um chefe raro precisa ter ao lado do herói, não com o original.

## SÓ MELHORA COM CRÉDITO

Corpos próprios para os provisórios. Pela referência de 15 créditos por modelo: Golden Soldier, Golden Dragon e Red Dragon são três modelos, cerca de **45 créditos**; se o Golden Titan também ganhar corpo próprio, **60**. O Golden Titan, hoje o gigante a 1,15x em ouro, é o provisório que melhor se sustenta e pode esperar. Nada disso deve ser gerado sem a folha de conceito aprovada pelo Diretor.

## DECISÃO DO DIRETOR NECESSÁRIA

1. **Postura do dragãozinho:** em pé no ar como no MU, deitado como está agora, ou o meio-termo (em pé parado, deitado só no bote)? Mostrar a ele lado a lado: o quadro do vídeo dele, a versão de antes e a de agora.
2. **Cor do dragãozinho:** fica lilás e rosa ou volta ao vermelho do MU?
3. **Provisórios:** os dourados com corpo emprestado entram no jogo assim, ou ficam desligados até terem corpo próprio?
