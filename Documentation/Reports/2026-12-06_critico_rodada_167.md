# Parecer do crítico — rodada #167 de Lorencia (2026-12-06)

> Feito pelo agente `project-critic`. Não corrigi nada: conferi, medi e fotografei. Nenhum arquivo do projeto foi alterado além deste relatório (os quatro arquivos gerados do terreno têm o mesmo SHA-1 antes e depois da conferência). Nenhum processo foi fechado, nada foi compilado, nenhum crédito foi gasto, nada foi baixado.
> Minhas fotos: `C:\tmp\lorencia_tripo\critico167\` (41 pela câmera do jogo e de cima, 8 com o chão antigo em `liso\`, 18 de dentro do jogo em `jogo\`). O programa de medição (`analise.py`, só leitura) ficou na mesma pasta, fora do projeto.

# Parte 1: terreno, água e mato

## VEREDITO DA PARTE 1

**REPROVADO — por um defeito grave, de conserto pequeno.** O terreno novo apagou o desenho de 67 tiles bloqueados (linhas finas da planta que antes apareciam como vala com água): hoje são grama igual à do resto e o herói bate no vazio, inclusive na boca da ponte norte, em cima da estrada nova. Tirando isso, a entrega está perto de "aprovado com ressalvas": o campo com mato, a água e o fosso arredondado ficaram bons de verdade pela câmera do jogo.

## O QUE CONFERI

| O quê | Como | Resultado |
|---|---|---|
| O gerador repete o mesmo resultado | `gerar_terreno.py` rodado com a saída desviada para fora do projeto; SHA-1 dos 4 arquivos | Idênticos aos do repositório. 23 s. |
| A planta bate com a grade de origem | `bloqueio.json` contra `Research/OpenMU/.../Terrain1.att` (só leitura) | 3.944 tiles bloqueados na janela, 0 diferentes. |
| (a) a colisão não mudou | `git diff` de `lorencia_piloto.gd` (o trecho `_solid` não foi tocado); sonda; cliques dentro do jogo | **Confirmado.** Sonda: 0 fora. A sonda não tem ponto em nada do que é novo. |
| (b) nenhum tile livre perdeu chão | leitura minha do `lor_terreno.glb`: menor altura dos 8 triângulos de cada tile contra a grade de origem | **Confirmado.** 0 tile livre com chão abaixo de zero (fora dos 284 tiles de ponte, onde o piso é o da peça). Nenhum vértice acima de zero. |
| Costura da malha fina com o chão de fora | altura dos 812 vértices da borda | Todos em 0,0000. Nenhuma costura nas fotos de (60,60) e (200,190). |
| (c) o que tem altura | leitura do `lor_terreno_mato.bin` (93.752 tufos, 3.045 folhas, 230 boiando, 31 pedras) | Pedras: 13 tiles, todos bloqueados; altura 0,42 m; 21 das 31 passam do próprio tile em até 0,07 m. Tufos: recorte de 0,40 m × escala até 1,28 = **0,512 m de malha**; a pintura mais alta (o tufo com flor) ocupa 93% disso, **0,476 m**. 0 tufo em calçamento, ponte, tile bloqueado da janela ou dentro do anel da cidade. Folhas boiando: 230, todas em tile de fosso, 0 em tile de ponte. |
| (d) custo | ferramenta de foto e jogo real offline, chão novo e `MU_LORENCIA_CHAO_LISO=1`, com o jogo do Diretor aberto | Ver "Custo". Quadros por segundo parecidos; vídeo +60 a +68 MB; carga cerca de +1,3 s. |
| (e) repetição e emenda | fotos de 14 pontos; medida das texturas (diferença na emenda e contraste de blocos de 64 px) | Sem emenda. Grama sem repetição visível. **Terra e calçamento repetem à vista** (M-3, M-4). |
| (f) água | fotos de 9 pontos; cor média medida | Espuma na margem: sim. Não brilha como espelho pela câmera do jogo: confirmado. Cor medida `#275276` a `#3A637D`, a da paleta é `#264F6B`: bate. Fundo visível no raso: só uma beirada de uns 0,3 m (L-5). |
| Andar como jogador | `medir_jogo_lorencia.gd` com `anda:` | Clique em (116,87): o herói para em (116,0; 85,9). Clique em (136,169): para em (137,0; 169,4). Ver G-1. |
| Regras | `CLAUDE.md`, `TERCEIROS.md`, DEC-156, `LORENCIA_ART_DIRECTION.md`, `gerar_texturas_chao.py` | Nada de terceiros: o gerador de texturas não abre nenhuma imagem; laje e pedra vêm do kit (recortes das peças pagas). Ver M-6, M-7. |

## DEFEITOS GRAVES

### G-1. Parede invisível: 67 tiles bloqueados ficaram sem desenho nenhum

- **Onde** (tiles bloqueados, a mais de 2 tiles de qualquer água, com o chão em zero ou numa depressão de até 0,47 m, cobertos de grama):
  - **y = 87, de x = 102 a 129** (mais (102..103, 84..86), (125,88) e (129,88)): 35 tiles, uma linha de 28 tiles a sudoeste da saída sul;
  - **x = 136, y = 167..170** e **x = 131, y = 167..169 com (129..131, 170)**: os dois lados da boca da ponte norte; a coluna x = 136 fica **debaixo da estrada de terra**;
  - **x = 172..174, y = 110..119**: 12 tiles a leste do fosso;
  - **x = 96, y = 112..116**: 5 tiles a oeste;
  - (169..171, 97..99) e (175, 122..123): depressões de 0,46 m com a textura borrada (ver M-1).
- **Prova:** `piloto_vala_sul.jpg` (nada no chão) ao lado de `piloto_colisao_vala_sul.jpg` (a colisão em vermelho no mesmo ponto); `piloto_vala_norte.jpg` e `piloto_colisao_vala_norte.jpg` (as duas caixas vermelhas, uma em cima da estrada); `jogo\jogo_novo2_anda_vala_sul_na_linha.jpg` (dentro do jogo, herói parado diante de grama lisa). Antes da rodada a mesma linha aparecia: é a vala de água da foto do próprio Game Director, `antes_fora_sul.jpg`.
- **Causa** (li em `gerar_terreno.py`): o arredondamento dos cantos (`rounded`, borrão de 3 pontos com corte em 0,5) enche por inteiro qualquer faixa de 1 tile de largura; as pedras só entram em ilhas de até 3 tiles. Linha fina e comprida não vira nem água nem pedra.
- **Por que é grave:** "herói esbarra no vazio", na saída de dois portões. A afirmação (a) é verdadeira e é justamente o problema: a colisão ficou e o desenho sumiu.
- **O que eu faria:** tratar faixa de até 2 tiles de largura como obstáculo de campo, não como fosso: fileira de pedras (já existe a malha) ou, melhor, cerca. No original essas linhas têm cara de cerca (ver perguntas). Acrescentar à conferência do gerador: "todo tile bloqueado da janela tem água, pedra ou peça".

## DEFEITOS MÉDIOS

- **M-1. Cratera na boca da ponte leste, (173..178, 129..132).** Buraco de bordas borradas com um fio de água no fundo, encostado na estrada; o poste nordeste da ponte fica pendurado sobre a borda. Fotos `piloto_saida_leste.jpg`, `piloto_cratera_leste.jpg`. Mesma coisa, menor, em (169..171, 97..99) (`piloto_canto_se.jpg`, mancha cinza no meio do mato) e (175, 122..123). São ilhas bloqueadas de 4 a 20 tiles: grandes demais para a regra das pedras, pequenas demais para parecer fosso. Sugestão: pedras grandes ou um objeto (carroça, poço, marco), não buraco.
- **M-2. A margem é uma parede cinza lisa e riscada.** A textura é projetada de cima (`uv = wp.xz`) numa rampa de mais de 50 graus e estica em riscos. Aparece em toda foto com margem; a pior é o pé da muralha, em volta da cidade inteira (`piloto_margem_muralha.jpg`, `piloto_dentro_muralha_so.jpg`, `piloto_canto_ne.jpg`): a "alvenaria" que o shader promete perto da muralha não se lê. Sugestão: projeção pelos três lados nas faces íngremes, como o `_stone` já faz nas sapatas.
- **M-3. O calçamento repete à vista e é um material só na cidade toda.** A laje repete a cada 3,33 m e as manchas de musgo formam uma malha regular: `piloto_praca.jpg` (136,124), `piloto_bar.jpg` (125,126). Praça, ruas, pátios e corredores usam a mesma laje; a faixa entre a muralha e o fosso é grama lisa. O Diretor pediu "terminar as texturas também da cidade"; a referência do designer (seção 3.1) propõe 4 a 6 zonas e nada disso entrou. Sugestão: misturar duas escalas, como já é feito na grama, e usar um canal da máscara para as zonas.
- **M-4. A terra da estrada repete.** Manchas escuras a cada 2,7 m, em fila: `piloto_saida_oeste.jpg`, `piloto_saida_sul.jpg`, `piloto_estrada_norte_topo.jpg`. Medida: o contraste de blocos de 64 px da terra é 5,9, o da grama é 2,4.
- **M-5. As estradas não olham o que há no caminho.** São quatro curvas de seno até a borda do mapa. Estrada norte: tronco no eixo em (134,5; 215,5) e um grupo de árvores secas em (133..137, 212..218) (`piloto_estrada_norte_arvore.jpg`); bloco bloqueado sem desenho em (128..131, 208..211), a 42 tiles da ponte; passa por cima da coluna bloqueada x = 136 (G-1). Estrada leste: passa pela cratera (M-1); árvores em (196,8; 127,2) e (238,2; 128,6). Oeste: árvores em (62,5; 127,5), (27,4; 127,4), (16,5; 126,5). Fora da janela a grade de origem tem 13.797 tiles bloqueados que o gerador não conhece (isso já era assim; a novidade é uma estrada levando até eles).
- **M-6. A grama ficou 35% mais escura que a cor aprovada.** No mesmo ponto e na mesma luz, o chão antigo (`#4D6B33`) sai `#578550` na foto e o novo, com o mato, sai `#385735` (`liso\piloto_campo_200_190.jpg` contra `piloto_campo_200_190.jpg`). A pintura da grama tem média `#3A4C29`. A cor é "já aprovada (#121)" e mudou sem registro. O calçamento ficou 8% mais claro e mais quente (`#696C74` para `#7B746E`). Cores novas sem linha na paleta: terra, flores, folhas caídas, espuma.
- **M-7. O visual entrou sem imagem aprovada e além da referência.** A referência do designer diz que tudo ali é hipótese e recomenda o Diretor olhar antes. Ela marca flores, folhas caídas, folhas na água e pedras como "depois"; entraram todas. Densidade pedida: 1 tufo por 1 a 1,5 m²; entregue: 2,2 por m² em média, até 7,6. Flores pedidas: 1 a cada 40 m²; entregue: 6.622, uma a cada 6,4 m². Pela foto não vira tapete e eu não tiraria, mas é identidade visual (categoria A): vai ao Diretor como proposta, não como pronto.
- **M-8. O visualizador three.js agora mostra outra cidade.** Ele exporta com `plain`: fosso em degrau com parede vertical, água parada, grama lisa, sem estradas, sem pedras, sem calçamento pintado. Pior para a conferência: nele as linhas do G-1 aparecem como valas, então quem confere pela página não vê o defeito, e as 13 pedras (objeto com altura) não existem. Sugestão: exportar a malha do terreno com uma pintura assada de 1.024 px (grama, terra, laje pela máscara), as pedras e um plano de água.

## DEFEITOS LEVES

- **L-1.** Altura do tufo: a malha tem 0,512 m, a pintura 0,476 m. O "0,48 m" do Game Director vale para a pintura.
- **L-2.** Pedras: lisas, sem detalhe, 0,42 m de altura (a direção de arte diz 0,6 a 2,5 m para pedra do campo); uma pedra na altura da canela segura um tile inteiro. `conferir_objetos.py` não as enxerga e a sonda não tem ponto nelas.
- **L-3.** Folhas caídas: uma folha chega a 0,6 m de comprimento ao lado do herói (`piloto_estrada_norte_arvore.jpg`, `piloto_pedras_diagonal.jpg`). São poucas (3.045; pinheiro não solta) e quase não aparecem no resto do campo.
- **L-4.** Borda da estrada em degraus da máscara (0,24 m por ponto) em alguns trechos; desenho de juntas de laje solto no meio da grama a 1 m das pontas de ponte, (131,89) e (133,88) (`piloto_saida_sul.jpg`, `piloto_borda_calcamento.jpg`).
- **L-5.** Espuma em dentes regulares ao longo do pé reto da muralha (`piloto_margem_muralha.jpg`). O "fundo visível no raso" é uma beirada de 0,3 m porque a margem é íngreme.
- **L-6.** 4 tufos entram nos postes de ponta de ponte: (136,5; 88,7), (137,2; 89,2), (130,6; 90,9), (173,1; 125,4).
- **L-7.** Carga: 21 imagens decodificadas na hora, 6 repetidas (a pedra do kit é lida 3 vezes; `rock_mat` lê duas texturas e joga fora; a rocha é lida 2 vezes).
- **L-8.** Repositório: 11 MB novos; o `.bin` do mato são 93.752 cópias × 64 bytes. Guardando só posição, giro, escala, tipo e tom cabem em 12 a 16 bytes por cópia (1,1 a 1,5 MB), ou o arquivo nem precisa ser versionado (o gerador é determinístico). Cada regeração põe mais 6 MB no histórico.
- **L-9.** `kit.json` diz que a laje repete a cada 3,0 m e a pedra a cada 3,2 m; o shader usa 3,33 m e 2,38 m. `piloto.json` ficou com o recuo torto na linha de `arvores`. A decisão #167 ainda não tem linha em `DECISIONS.md`.
- **L-10.** A foto `no_jogo_fosso_leste.jpg` do Game Director mostra o herói em pé em cima da água (posto ali para a foto). O Diretor vai perguntar se dá para andar no fosso.

## CUSTO (medido por mim, com o jogo do Diretor aberto)

| Medida | Chão liso | Terreno novo |
|---|---|---|
| Carga na ferramenta de foto | 4,0 a 4,5 s (4 medidas, média 4,2) | 4,6 a 6,9 s (8 medidas, média 5,5) |
| Vídeo, ferramenta de foto | 342 MB | 410 MB |
| Vídeo, dentro do jogo | 1.142 MB | 1.202 MB |
| Quadros por segundo no jogo (saída sul, campo, canto NE, praça) | 29, 30, 31, 31 | 30, 34, 31, 33 (2ª passada); 28, 16, 16, 19 na 1ª, com quadros de 896 e 1.952 ms |
| Triângulos, campo (200,190) | 153.860 | 240.038 |
| Desenhos, praça | 209 | 197 |

Concordo com o Game Director: a medida de quadros não prova nada com o outro jogo aberto. Os engasgos da primeira passada não se repetiram e não sei a causa. Exagero mesmo, só o tamanho do `.bin` (L-8).

## O QUE ESTÁ BOM E NÃO DEVE SER MEXIDO

O campo com mato pela câmera do jogo (`piloto_campo_200_190.jpg`, `jogo\jogo_novo2_campo.jpg`: herói e aranhas inteiros à vista); a cor e a espuma da água; as folhas boiando em grupos no pé da margem; o canto arredondado do fosso; a costura invisível; a borda da estrada em pontas de grama.

## LEITURA DO PEDIDO

"Partes de folhas na parte do chão" lido como mato, flores e folhas caídas: faz sentido, e o mato baixo balançando é o que a grama do MU tem. Mas a leitura não foi confirmada com ele. Se ele quis dizer folhas caídas, quase não há; se quis dizer arbustos, não há nenhum. "Terminar as texturas também da cidade" foi lido como "pintar o chão": ver M-3.

Mato de até 0,5 m sem colisão em tile livre: a regra escrita (#164/#165) é "objeto fica em tile que a grade bloqueia". Como forração que o herói atravessa, igual à grama do original, é razoável, mas é uma exceção e precisa da palavra do Diretor e de uma linha na decisão.

## NÃO CONFERI

- O vento e o sumiço do mato ao longe (só tirei fotos paradas).
- Item caído no chão no meio do mato (se o tufo esconde o drop) e monstro baixo dentro do mato denso.
- Jogo exportado; jogo com servidor; quadros por segundo sem o outro jogo aberto.
- A página do visualizador aberta no navegador (li o exportador e vi que a saída foi regravada às 16:34 com chão liso).

## DECISÃO DO DIRETOR NECESSÁRIA (parte 1)

1. "Partes de folhas no chão": mato baixo como a grama do MU, folhas caídas, arbustos, ou tudo?
2. Mato sem colisão em tile livre: vale como exceção à regra do tile bloqueado?
3. O visual do chão, do mato, das flores e da água (feito sem imagem de conceito) e a grama mais escura que a aprovada: aprova, ou quer mandar imagem?
4. As linhas finas bloqueadas fora da cidade (y = 87; x = 96; x = 172..174; os lados da ponte norte): no MU eram cerca? O que desenhar ali?
5. O bloco bloqueado na saída leste, (173..178, 129..132): o que havia ali no original?
6. Estradas de terra saindo das quatro pontes até a borda do mapa: existem no original? Para onde vão?
7. "Terminar as texturas da cidade": só o chão, ou também zonas (ruas, pátios), a faixa da muralha e o que mais?
8. "A água lá de fora": só o fosso, ou há outra água no campo?

# Parte 2: os baús do Guardião e os três NPCs novos

> Pedido do coordenador no meio da conferência. Mesmo método: nada do projeto foi alterado. Conferi dentro do jogo pela cópia de teste `C:\tmp\mu167` (não toquei no jogo aberto do Diretor). Fotos e medidas em `C:\tmp\lorencia_tripo\critico167\npc\` (9 de dentro do jogo, 4 folhas de quatro vistas, 6 de comparação de estilo em `estilo\`); o programa de medida dos baús é `C:\tmp\lorencia_tripo\critico167\medir_bau.gd` (só leitura).
> Não vi as duas fotos do MU que o Diretor mandou (não estão no repositório); comparei com a descrição que o coordenador me passou.

## A) Baús do Guardião

### VEREDITO A

**REPROVADO — por um defeito grave, de conserto pequeno. O desenho em si está aprovado.** A pilha lê como a do MU e o Guardião aparece inteiro o bastante atrás dela. O problema é onde ela pisa: são objetos de até 1,23 m em tiles livres, sem colisão e sem clique; o herói para dentro da pilha, e clicar no baú (que no MU é o próprio Guardião) não abre o baú, leva o herói para dentro dele.

### O que conferi (A)

| O quê | Como | Resultado |
|---|---|---|
| Parece com o que o Diretor descreveu | 5 fotos de dentro do jogo (sul de três lados, norte, e as 3 do GD) | Sim: guardião de armadura logo atrás, pilha apertada de baús pretos com friso dourado, um aberto com ouro e espada, fechados na frente (um menor em cima), moedas no chão. `npc\jogo_nova_guardiao_sul_de_leste.jpg`, `no_jogo_guardiao_norte_com_bau.jpg`. |
| O Guardião continua legível | mesmas fotos | Sim nos dois de Lorencia: aparece da coxa para cima, o nome fica livre. A pilha de 1,23 m fica 0,5 m à frente dele e tapa as pernas, como na descrição das fotos. |
| Onde a pilha pisa | caixa de cada peça medida na cena montada, contra a grade de origem | Sul (Guardião em 146,110): peças em x 146,5..148,3, y 109,0..111,6: tiles **(147,109), (147,110), (147,111)** e pedaços de (146,109), (148,110). Norte (147,145): baú aberto em **(148,145)** (o outro tile do recuo), fechados em **(147,144) e (148,144)**, moedas até y 143,84. **Todos livres na grade.** |
| Atravessa parede | medida da peça mais perto da parede | Não achei. No norte o baú aberto vai até x 148,77 e a parede começa em 149,0 (0,22 m de folga); fundo em y 145,83, parede em 146. |
| O herói atravessa | `anda:` com clique em (146,4; 109,2) e em (147,3; 144,2) | Para em (146,8; 109,0) e em (147,6; 144,0): **de pé dentro da pilha, com baú até a cintura** (`npc\jogo_nova_anda_atravessa_bau_sul.jpg`, `npc\jogo_nova_anda_atravessa_bau_norte.jpg`). |
| O clique | leitura de `HandleClick` e `TryClickNpc` (`Game.cs`, `Game.Economy.cs`) | O conjunto não tem corpo nem a marca `npc`: clique no baú conta como clique no chão. Clicando no Guardião o herói para a 3,2 m (`NpcTalkDistance`), fora da pilha: por esse caminho não atravessa. |
| Ferramentas de conferência | `conferir_objetos.py` (67 objetos, 0 fora da grade) e a sonda | Nenhuma das duas lê `companheiros.json`: os baús do Guardião não são conferidos por nada. |

### Defeito grave (A)

**G-2. Pilha de 1,23 m em tile livre, sem colisão e sem clique.** Tiles: sul (147,109), (147,110), (147,111); norte (148,145), (147,144), (148,144).
- Quebra a regra do próprio projeto (#164/#165: objeto com altura fica em tile que a grade bloqueia; e a orientação registrada do Diretor para "NPC com o objeto dele": o objeto vai para nicho em tile bloqueado, o NPC não se mexe).
- O que o jogador de MU estranha: no MU o baú é o Guardião; clica-se no baú. Aqui clicar no baú faz o herói andar para dentro dele e nada abre.
- No norte a pilha ocupa metade da passagem em frente ao recuo (a passagem tem 2 tiles de fundo, y 143..144): quem passa rente à parede passa por dentro dos baús.
- Sugestão (não fiz): o conjunto responder ao clique como o Guardião (mesma marca `npc`) resolve o estranhamento do clique sem mexer na grade; o atravessar depende da resposta do Diretor (pergunta 1). O GD já ia perguntar; a pergunta está certa, mas do jeito que está não é para mostrar como pronto.

### Defeitos médios (A)

- **M-9. Nada confere esses baús.** `conferir_objetos.py` e `sonda_colisao_lorencia.gd` não leem `companheiros.json`; mudar `pos`/`giro` pode pôr baú dentro de parede sem nenhum aviso. Noria (id 7) nem tem grade conferida.
- **M-10. Foto de entrega velha.** `Documentation\Lorencia\conceitos\rodada_167\no_jogo_guardiao_sul_com_bau.jpg` mostra o Guarda do Caos ainda como cápsula cinza ao fundo. Refazer a foto antes de mostrar.

### Defeitos leves (A)

- L-11. Norte, tile (148,145): a tocha da parede (`bau_norte_tocha_l`, topo 2,44 m) fica logo acima do baú aberto; pela câmera do jogo o clarão cobre a tampa e a espada (`npc\jogo_nova_guardiao_norte.jpg`).
- L-12. Os três conjuntos são a mesma pilha (só gira 45 graus no sul e em Noria). No MU também é igual; registro só para o Diretor saber.
- L-13. Noria: a pilha detalhada ao lado de um poste e de um chão ainda de bloco liso (`no_jogo_guardiao_noria_com_bau.jpg`). É o mapa que ainda não foi refeito, não o baú.
- L-14. O Guardião (modelo antigo, 1,90 m) balança o quadril cerca de 0,30 m de ponta a ponta no Idle e o baú aberto começa a 0,26 m do centro dele: o braço pode roçar a tampa. Não vi em movimento.

## B) Treinador, Marlon e Guarda do Caos

### VEREDITO B

**APROVADO COM RESSALVAS. Nenhum dos três precisa ser refeito antes de ir ao Diretor.** Os três leem bem pela câmera do jogo, têm a altura pedida e o custo dos NPCs que já existiam. Vão como proposta, não como pronto: nenhum teve imagem de conceito aprovada, e o Guarda do Caos saiu diferente do texto do designer.

### O que conferi (B)

| O quê | Como | Resultado |
|---|---|---|
| Arquivos | leitura dos `.glb` | 20,6 a 23,3 mil triângulos, 2,0 a 2,3 MB, 65 ossos, 1 textura, um "Idle" de 15,33 s: igual aos NPCs antigos (Guardião 22,7 mil). |
| Altura | caixa do modelo | Treinador 1,69 m (pedido 1,72), Marlon 1,78 (1,80), Guarda do Caos 1,85 (1,85). Os três nascem 2 a 4 cm acima do chão. O Guardião antigo tem 1,90 m (o designer pedia 1,75): hoje ele é o mais alto dos quatro. |
| Dentro do jogo | 4 fotos minhas e a montagem do GD | Treinador em (128,120): no vão da mureta do bar, visível do joelho para cima (o grave da #165, "enterrado na mureta", não aparece mais). Marlon em (138,131): visível; a asa da fonte tapa quem fala com ele pelo lado sul. Guarda do Caos em (150,120): visível, em pátio livre. Os três virados para a câmera. |
| Rosto de desenho contra o Guardião | fotos de perto de Lumen, Pasi e Caren (`npc\estilo\`) | **A ressalva do GD está ao contrário.** Lumen e Pasi já têm rosto de desenho animado; Treinador e Marlon combinam com elas. Quem destoa do elenco é o Guardião antigo (metal realista, elmo fechado). |
| Balanço do quadril | leitura da animação | 0,15 a 0,18 m de ponta a ponta nos três, o mesmo Idle da Lumen (0,17 m × escala). Não é pior que o que já está no jogo. |
| Custo no jogo | cópia de teste, 1600×900 | 31 a 38 quadros por segundo (igual a antes); vídeo 1.314 MB contra 1.202 MB antes dos NPCs e baús (+112 MB). |

### Defeitos médios (B)

- **M-11. Três modelos pagos sem imagem de conceito aprovada.** Saíram do texto do relatório do designer direto para o Tripo (cerca de 195 créditos). O padrão do projeto é imagem de conceito, sim do Diretor, e só então Tripo; e crédito pede o sim dele. Não achei folha de conceito nem o registro do sim. Risco: ele recusar e o crédito ter sido gasto.
- **M-12. Guarda do Caos fora do texto do designer** (`npc_chaos_guard_perto.jpg`): em vez de "um selo pequeno de ferro" segura uma placa de uns 0,6 m que pela câmera do jogo lê como cutelo; tem uma maça nas costas (o texto dizia sem arma); a capa é longa, não curta. Cores, elmo fechado e ombreiras estão certos. O GD declarou. Não é motivo para refazer antes: é o candidato a refazer se o Diretor não gostar. Conserto sem crédito, se a placa for peça solta da malha: tirar no Blender.
- **M-13. Marlon com espada de brinquedo** (`npc_marlon_perto.jpg`): lâmina nua de cerca de 1 m, da largura da coxa, punho amarelo, pendurada sem bainha (o texto pedia espada embainhada); rosto mais caricato que o das vendedoras. De longe não incomoda (`npc_marlon_jogo.jpg`).

### Defeitos leves (B)

- L-15. Três acabamentos no mesmo elenco: Guardião realista, Guarda do Caos de cor chapada com contorno vermelho, Treinador e Marlon de desenho animado. Pela câmera do jogo quase não se nota.
- L-16. Treinador sem a luva de falcoeiro só no braço esquerdo (tem braçadeira nos dois); o cordão de penas pretas e a bolsa estão lá.
- L-17. Pés 2 a 4 cm acima do chão na pose de base (os três).
- L-18. `LoadModel` abre o `.glb` direto quando não há importação: vale para o jogo rodando do projeto; no jogo exportado não conferi.

## NÃO CONFERI (parte 2)

- As duas fotos do MU do Diretor (só a descrição).
- O Guardião de Noria dentro do jogo (só a foto do GD) e a grade de Noria debaixo dos baús.
- Os NPCs em movimento (balanço ao vivo, braço do Guardião contra a tampa do baú).
- Abrir de fato o baú, a missão e o Chaos Castle com servidor ligado; jogo exportado.
- Os sacos e caixotes que entraram nos pátios no lugar dos montes de tesouro: só vi nas fotos (sem defeito aparente) e `conferir_objetos.py` passou (0 fora da grade).

## DECISÃO DO DIRETOR NECESSÁRIA (parte 2)

1. Baús do Guardião: o herói pode passar por dentro (como hoje), ou a pilha bloqueia? Se bloqueia, os tiles (147,109..111) no sul e (148,145), (147..148,144) no norte deixam de ser andáveis, o que foge da grade do original (DEC-156).
2. Clicar no baú deve abrir o baú, como no MU?
3. Treinador, Marlon e Guarda do Caos foram feitos sem imagem de conceito: aprova como estão, ou manda as folhas?
4. Guarda do Caos: fica com a placa grande e a maça, ou volta ao desenho do texto (selo pequeno, sem arma)? E ele existe mesmo (no original não há NPC de entrada do Chaos Castle)?
5. O Guardião antigo é o único de metal realista e o mais alto (1,90 m): fica assim ou entra na fila para igualar ao elenco?
6. Marlon fica atrás da fonte, em (138,131), ou vai para a saída norte como no original (perto de 136,92)?

# VEREDITO GERAL DA RODADA #167

| Entrega | Veredito | O que trava |
|---|---|---|
| Terreno, água e mato | REPROVADO | G-1: 67 tiles bloqueados desenhados como grama (parede invisível) |
| Baús do Guardião | REPROVADO | G-2: pilha em tile livre, herói para dentro dela, clique no baú não abre |
| Treinador, Marlon, Guarda do Caos | APROVADO COM RESSALVAS | nada trava; vão como proposta (M-11, M-12) |

Os dois graves são de conserto pequeno e o que foi desenhado está bom nos três casos. "Aprovado" aqui quer dizer "pode ser mostrado ao Diretor", nunca "decidido".

# Parte 3 — reconferência

> Pedido do Game Director depois dos consertos. Reconferi só os consertos e o ferreiro, com as minhas próprias medidas e fotos. Não alterei nenhum arquivo do projeto além deste parecer; nada foi compilado nem rodado no projeto real; o jogo do Diretor não foi tocado (usei a cópia de teste `C:\tmp\mu167`, sempre com tempo limite).
> Evidências novas: `C:\tmp\lorencia_tripo\critico167\re\` (24 fotos pela câmera do jogo, 6 delas com a colisão por cima) e `re\jogo\` (19 fotos de dentro do jogo); programas de medida `recheck.py`, `recheck2.py`, `recheck3.py` na pasta `critico167\` (só leitura).
> Correção de leitura minha: na ferramenta `anda:` o número inteiro é o centro do tile, não o canto. As coordenadas de clique e de parada das partes 1 e 2 estão nessa convenção (meio tile a menos que a posição contínua). Nenhuma conclusão muda: as fotos mostram o mesmo.

## VEREDITO DEPOIS DOS CONSERTOS

| Entrega | Antes | Agora | O que sobra |
|---|---|---|---|
| Terreno, água e mato | REPROVADO | **APROVADO COM RESSALVAS** | 2 tiles de parede invisível na ponta das cercas (M-14); M-7 e M-8 sem mexer |
| Baús do Guardião | REPROVADO | **APROVADO COM RESSALVAS** | o herói ainda atravessa a pilha andando (rebaixado de grave para médio) |
| Treinador, Marlon, Guarda do Caos | APROVADO COM RESSALVAS | igual | M-11 a M-13 sem mexer |
| Ferreiro forjando | (novo) | **APROVADO COM RESSALVAS** | de costas, bigorna tapada pelo corpo |

Não sobra nenhum defeito grave. As quatro entregas podem ser mostradas ao Diretor, com as ressalvas e as perguntas.

## Item por item

| Item | Veredito | Como conferi | Resultado |
|---|---|---|---|
| **G-1** parede invisível | **CONSERTADO, com resto de 2 tiles** | leitura minha da malha, do `lor_terreno_mato.bin` e de `lugares/campo.json` contra a grade de origem; 8 fotos; 4 cliques no jogo | Todos os pontos que listei têm desenho: y=87, x=102..129 = 24 de cerca + 4 de pedra; (102..103, 84..86), (125,88), (129,88) = pedra; x=136, y=168..170 = cerca e (136,167) na rampa do fosso; x=131, y=168..169 e (129..131,170) = pedra; x=172..174, y=110..119 = 7 de cerca, 5 de pedra, 3 na rampa (os outros 15 são livres); x=96, y=112..116 = cerca. Cercas: 40 tiles e 10 postes, nenhuma em tile livre. Pedras: 151 em 63 tiles, todas em tile bloqueado. Nenhum tufo em tile de cerca ou pedra. Nenhum tile livre perdeu chão (0). **Sobram (96,117) e (174,121): ver M-14.** |
| **M-1** crateras | **CONSERTADO** | idem; `re\piloto_cratera_leste.jpg`, `re\piloto_cova_ne.jpg` | (173..178, 129..132): 16 tiles de pedra, 2 na rampa, 6 livres. (169..171, 97..99): 8 de pedra. (175, 122..123): pedra. Leem como monte de pedras ao lado da estrada. |
| **M-2** margem esticada | **CONSERTADO** | `re\piloto_margem_muralha.jpg` contra a foto antiga do mesmo ponto (120,103) | A rocha da margem tem veio e grão sem riscas verticais. |
| **M-3** calçamento | **MELHOROU; metade continua** | `re\piloto_praca_chao.jpg` (136,124), `re\piloto_chao_bar.jpg` (125,126) | Com as manchas largas a repetição de 3,33 m deixou de saltar à vista. Continua um material só para a cidade inteira (pergunta 7 da parte 1). |
| **M-4** terra | **MELHOROU** (fica leve) | `re\piloto_terra_sul.jpg`, `re\piloto_estrada_norte_fim.jpg` | O tom varia em escala grande. De perto as covinhas ainda se repetem em fileira. |
| **M-5** estradas | **CONSERTADO para árvore; resto leve** | máscara lida por mim: a mancha de terra ligada a cada ponte contra `arvores.json` e a grade de origem | Nenhum tronco a menos de 0,75 tile da terra nas quatro estradas; elas acabam em franja antes das árvores (`re\piloto_estrada_norte_fim.jpg`, `re\piloto_estrada_leste_fim.jpg`). Extensão medida: sul até y=11, norte até y=204, oeste até x=68, leste até x=190. **Resto:** a terra ainda cobre 28 tiles que a grade de origem bloqueia, todos fora da janela de colisão (hoje não barram nada): sul (132, 56..67), (130,71), (129, 74..80); oeste (84,128), (82..84,129); leste (189..190, 124..125). No original aquilo era alguma coisa; "desvia de massa bloqueada" vale só dentro da janela. |
| **M-6** grama escura | **CONSERTADO** (resto leve) | cor do mesmo ponto (200,190) no liso, antes e depois | Mediana: liso `#588550`; antes `#375434` (63% do brilho); agora `#4E7447` (**88%**). Ainda 12% mais escura que a aprovada, mas na mesma família. |
| **L-6** tufo nos postes das pontes | **CONSERTADO** | distância de cada tufo aos tiles de ponte | 0 tufo a menos de 1,5 tile do centro de um tile de ponte (o mais perto está a 1,59); nos quatro pontos que listei o mais perto está a 1,19 a 1,62 tile. |
| **M-9** conferência dos baús | **CONSERTADO** (resto leve) | `conferir_objetos.py` rodado por mim | 117 objetos, 0 fora da grade; lista os tiles livres cobertos por cada Guardião e confere se entra em parede. Noria continua sem grade conferida. A sonda continua sem ponto nos baús. |
| **M-10** foto velha | **CONSERTADO** | abri `no_jogo_guardiao_sul_com_bau.jpg` | Refeita: o Guarda do Caos aparece com o modelo. A foto do herói em cima da água (L-10) saiu da pasta. |
| **L-9** registro | **CONSERTADO** | `git diff` e `DECISIONS.md` | `piloto.json` com 3 linhas a mais e 1 a menos; a linha #167 está no `DECISIONS.md` e declara as ressalvas. |
| **G-2** baús | **REBAIXADO para médio** | 7 cliques no jogo, leitura de `SpawnNpcCompanion` | Ver abaixo. |
| Não mexidos | **CONTINUAM** | — | M-7 (sem imagem de conceito), M-8 (visualizador three.js com chão liso, esconde o que foi consertado aqui), L-2, L-7, L-8, M-11, M-12, M-13. |

## O que sobra do G-1

**M-14 (médio). Dois tiles de parede invisível na ponta de duas cercas: (96,117) e (174,121).**
- A cerca de x=96 acaba com poste em y=116,88 e a margem do fosso só começa em y=118; a de x=174 acaba em y=120,88 e a margem começa em y=122. O tile do meio é bloqueado e está desenhado como grama: parece uma passagem de um tile entre o poste e a água.
- Prova: `re\piloto_colisao_fim_cerca_oeste.jpg` (a faixa vermelha continua depois do poste); no jogo, clique de (173,121) para (175,121): o herói não sai do lugar (`re\jogo\jogo_re2_anda_vao_fim_cerca_leste.jpg`); de (95,117) para (97,117): ele corre 6 tiles para o sul e desiste em (95,1; 111,5).
- O de (174,121) fica na boca da ponte leste, ao lado do Guarda da Cidade: é lugar por onde se passa.
- **A trava do gerador não pega esses dois** (ele diz "sem desenho: 0"). A minha conta, independente, acha 2 dentro da janela de colisão. Enquanto a trava tiver esse furo, "o gerador dá erro se sobrar" não é garantia. Sugestão (não fiz): a conta da trava olhar a malha pronta (tile bloqueado, sem pedra, sem cerca e com o chão em zero), não a regra que decidiu o desenho.
- Fora da janela de colisão, mas dentro da malha fina, há mais 153 tiles bloqueados na grade de origem sem desenho (borda sul y=78..83, leste x=179..184, norte y=171..176, oeste x=84..85). Hoje não barram nada porque a colisão só existe dentro da janela. Registro para quando a janela crescer.

## O que entrou de novo com o conserto (ressalvas leves)

- **Cerca no campo.** É a mesma cerca do pátio do bar. A linha de 24 tiles em y=87 lê bem (`re\piloto_vala_sul.jpg`). Os pedaços curtos (3 tiles em x=136 ao lado da estrada norte, 5 em x=96, 7 em x=174) cercam nada e parecem sobra (`re\piloto_vala_norte.jpg`). Se no MU aquilo era cerca, é a pergunta 4 da parte 1, que continua aberta.
- **Pedras.** Altura medida de 0,13 a 1,15 m. 55 delas passam do próprio tile para um tile livre em até 0,09 m (era 0,07): na prática não se nota.
- **Custo.** Dentro do jogo, 34 a 38 quadros por segundo e 1.314 a 1.315 MB de vídeo, igual a antes do conserto. Carga da cena no jogo: 12,7 s com o jogo do Diretor aberto ao lado (não tenho a medida de antes nessa condição).

## G-2, baús do Guardião: rebaixo para médio

- **O clique está resolvido.** Cliquei em cinco peças diferentes (baú pequeno, baú aberto e pilha no norte; pilha e moedas no sul): nas cinco o raio achou `Companheiro_N/Clique` com a marca `npc`, o herói parou a 3,2 m do Guardião, fora da pilha, e a janela do Baú abriu (`re\jogo\jogo_re2_anda_clique_bau_pequeno_norte.jpg`). O teste do GD também repete.
- **O que sobra (M-15, médio):** andando, o herói ainda entra na pilha. Clique no chão rente à parede, ao lado do baú aberto do norte: ele para encostado, com meio corpo dentro (`re\jogo\jogo_re_anda_clique_bau_norte.jpg`). Tiles livres cobertos, pela conta do próprio `conferir_objetos.py`: sul (146..147, 109..111) e (148,110); norte (146,144), (147,143..145), (148,144..145).
- **Por que rebaixo:** o que fazia o defeito grave era o baú não responder como baú e levar o herói para dentro dele. Isso acabou. O desenho no chão ao pé do Guardião é pedido literal do Diretor (o nicho em parede foi rejeitado por ele), e barrar a pilha exige bloquear tile livre da grade do original (DEC-156): é decisão dele, está declarada como exceção na linha #167 e vai como pergunta. Não é mais motivo para segurar a entrega.
- Efeito colateral aceitável: clique no chão que, pela câmera, fica atrás da pilha conta como clique no Guardião (o raio passa pelas caixas). É o mesmo que acontece atrás de qualquer NPC.

## Ferreiro forjando

**APROVADO COM RESSALVAS. Lê como ferreiro batendo uma lâmina em brasa.**
- Pela câmera do jogo (`re\jogo\jogo_re_hanzo.jpg`, `re\jogo\jogo_re_hanzo_de_perto.jpg`, e a folha de seis tempos do GD `hanzo_forja_jogo_folha.jpg`): careca de avental, martelo que sobe acima do ombro e desce, lâmina amarela em brasa saindo para o lado, faíscas e clarão na batida. Dá para entender sem ler a placa.
- Arquivo: `Work` de 4,0 s e `Idle` de 15,33 s no `hanzo.glb` (3,2 MB), malha `Lamina` separada. Não vi terceiro braço em nenhuma foto. Clicar nele abre a loja e ele continua na bigorna (`hanzo_forja_jogo_clique_loja.jpg`).
- **Ressalvas:** (1) fica de costas: o rosto nunca aparece, e no MU o Hanzo olha para quem chega; (2) a bigorna fica tapada pelo corpo dele: o que se vê é o martelo, a lâmina e a faísca, a bigorna só aparece de canto; (3) só vi fotos paradas, não o ritmo em movimento (três batidas e pausa, segundo o GD); (4) a quatro tiles dele, em (119,6; 143,45), há um baú aberto com ouro e espada igual ao do Guardião (`ferreiro_baus`, já existia): depois do pedido "assim em todos os baús do jogo", um jogador de MU pode achar que é um baú de guardar.

## NÃO CONFERI (parte 3)

- Ferreiro, mato e água em movimento; som.
- Jogo com servidor; jogo exportado; quadros por segundo com o jogo do Diretor fechado.
- As estradas sul e oeste por foto de ponta a ponta (conferi pela máscara e por uma foto de cada).
- Noria.

## DECISÃO DO DIRETOR NECESSÁRIA (parte 3)

As perguntas das partes 1 e 2 continuam valendo. Mudam ou entram:
1. Baús do Guardião (substitui as perguntas 1 e 2 da parte 2): o clique já abre o baú. Fica o herói podendo passar por dentro da pilha, ou a pilha passa a barrar (tirando tiles livres da grade do original)?
2. Cercas e pedras no campo onde a grade bloqueia: aprova esse desenho? Os pedaços curtos de cerca ficam, viram pedra, ou saem?
3. Ferreiro de costas para a câmera: aceita, ou prefere que ele vire (o que exige mudar a bigorna de lugar)?
4. O baú com ouro dentro da ferraria fica?
