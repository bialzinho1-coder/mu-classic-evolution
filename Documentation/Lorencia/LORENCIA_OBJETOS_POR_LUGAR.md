# Lorencia — objetos por lugar (interior da cidade)

Data: 2026-12-06. Autor: MU Online Game Designer. Estado: **pesquisa e proposta, nada aprovado, nada gerado**. Alimenta a montagem por objetos separados da [decisão #164](../Decisions/INDEX.md). Não muda nenhuma regra de jogo, coordenada de NPC ou colisão.

Complementa, sem repetir: [`LORENCIA_REFERENCE_RESEARCH.md`](LORENCIA_REFERENCE_RESEARCH.md) (fontes S1 a S12, versões, NPCs), [`LORENCIA_MAP_LAYOUT.md`](LORENCIA_MAP_LAYOUT.md) (planta aprovada), [`LORENCIA_ART_DIRECTION.md`](LORENCIA_ART_DIRECTION.md) (câmera, escalas, paleta) e [`LORENCIA_CONCEPT_BRIEFS.md`](LORENCIA_CONCEPT_BRIEFS.md) (Lote 3b, linhas 187 a 320).

## 0. Leia primeiro

1. **Nenhuma fonte permitida descreve o que há dentro da cidade.** Procurei de novo nesta rodada: guia oficial da Webzen ([guide/detail/56](https://muonline.webzen.com/en/gameinfo/guide/detail/56)), [StrategyWiki](https://strategywiki.org/wiki/Mu_Online/Maps), [muonlinefanz](https://muonlinefanz.com/tools/maps/data/mapdb/Lorencia.php), [InfinityMU](https://wiki.infinitymu.net/index.php?title=Lorencia) e buscas por "fonte, estátua, tocha, banca, poço, cerca". O que existe em texto: Lorencia é "centro de comércio", jogadores vendem na "praça" e perto da "fonte", Lumen vende bebida e pergaminho de portal "no centro da cidade". **Nada** sobre forma, móvel, tocha, estandarte ou cerca. Duas páginas (muhobby.lt, devlog no itch.io) não abriram (recusa de conexão e 403). Não há como confirmar aparência por texto.
2. **O que é confirmado é geometria**: a grade de terreno do OpenMU (`Research/OpenMU/src/Persistence/Initialization/Resources/Terrain1.att`, Season 6; a `075_Terrain1.att` difere dela em **um** tile dentro da cidade, (134,121), sem importância) e a posição e direção dos NPCs (`Version075/Maps/Lorencia.cs`, linhas 48 a 60). Reli a grade tile a tile para esta pesquisa e achei **detalhes que os documentos anteriores não registraram** (seções E2, E4, E5 e "resto da cidade"). A grade diz **onde não se anda**, não o que é o obstáculo nem a altura.
3. **Memória do jogo**: tenho lembrança geral de Lorencia (paredes claras e telhado marrom-avermelhado, madeira aparente, cavaletes de arma na ferraria, barris e caixotes, carroças). É **memória sem fonte citável**: toda vez que ela aparece está marcada **Hipótese**. A cor de pedra escura e telhado verde do projeto vem das imagens do Diretor (#144), não do original; isto é escolha de arte, não erro.
4. **O1, O2 e O3 não dá para confirmar.** Proponho o que cabe na pegada, com argumento, e marco **Proposta**. Há um indício forte novo: o bloco 2 × 3 aparece **três vezes** no original (duas como O2 e uma dentro do pátio do bar). Isso aponta para **uma peça de catálogo repetida**, o que baixa o custo (um modelo, três usos).
5. A pergunta que destrava o resto está na seção 7: **uma captura da praça e do pátio do bar, vista pelo Diretor do Projeto e descrita em palavras** (regra: imagem nunca entra no repositório).

### Legenda

| Marca | Quer dizer |
|---|---|
| **[G] Confirmado (grade)** | Lido da `Terrain1.att` do OpenMU (MIT). Vale para a pegada, não para o que o objeto é |
| **[N] Confirmado (NPC)** | Posição e direção do código do OpenMU. A direção tem ressalva (ver abaixo) |
| **[T] Confirmado (texto)** | Texto de guia ou wiki citado |
| **Interpretação** | Leitura minha de dado [G] ou [N] |
| **Hipótese** | Memória ou dedução sem fonte |
| **Proposta** | Escolha de projeto: o que faz sentido para a cidade, sem pretender ser o original |

Convenções: tile (x, y), 1 tile = 0,96 m, **y maior = norte**. A câmera olha de sudeste para noroeste: vê as faces **sul (y baixo) e leste (x alto)** de cada coisa. "Frente" de uma construção, quando digo, é o lado que dá para a praça.

**Ressalva sobre a direção dos NPCs [N]:** o enum `Direction` do OpenMU (`DataModel/Configuration/Direction.cs`) tem comentários que se contradizem (`SouthWest` diz "south east"). Uso a direção só como indício de "para onde o NPC olha" e marco **Interpretação**. Resumo: Hanzo SE, Pasi SE, Guardião sul SE, Guardião norte SW, Lumen SW; todos olham para **y baixo**, isto é, para a praça ou para o pátio.

## 1. Mapa da cidade na grade (para localizar tudo)

Interior caminhável 113 a 153 × 108 a 148 [G]. Zona livre cruzada por duas ruas de 4 tiles: leste-oeste em y 126–129 e norte-sul em x 132–135 [G]. A área de nascimento (133–151 × 118–135, 19 × 18 tiles) [N: `Gates.cs`, já citado em S1] é a praça; a fonte (139–142 × 126–129) fica a **1,5 tile** do centro dela (centro da praça 142 × 126,5; centro da fonte 140,5 × 127,5): "fonte no meio da praça" é **Interpretação** boa.

Os únicos obstáculos do interior são os blocos E1 a E5, F1 e O1 a O4 [G]. **Não há tronco, poste, pedra, banco ou poço isolado de 1 × 1 em nenhum lugar livre da cidade** (conferi os 13 blocos conexos do interior). No campo, a mesma grade marca árvores e pedras como pontos de 1 a 2 tiles (C6 da pesquisa anterior). Logo, **Interpretação forte**: dentro da cidade não havia árvore nem poste com colisão. Se existiam enfeites, eram sem colisão ou ficam colados às construções.

## 2. E1 — Ferraria do Hanzo (113–124 × 139–148)

**Pegada [G]**, por linha (y: tiles bloqueados): 148 e 147: 113–124 · 146: 113–124 e 126 · 145: 113–123 · 144: 113–122 · 143: 113–121 · 142: 113–115 · 141: 114 · 140: 113–114 · 139: 113.

Leitura (Interpretação):

- Corpo principal: 12 × 3 (y 146–148) no fundo, encostado na muralha norte.
- A frente é **degrau em escada**: y 143 até x 121, y 144 até 122, y 145 até 123, y 146 até 124. Inclinação de 4 linhas em 9 tiles (cerca de 24°), **não 45°**.
- Um bloco de 3 × 1 em y 142 (x 113–115): é a "base de chaminé de 3 × 1" do Lote 3b.
- Uma corrente de 4 tiles isolados em diagonal, (113,139), (113–114,140), (114,141), a oeste do Hanzo. **Interpretação**: peça pequena de trabalho (bigorna sobre toco, bancada ou cavalete).
- Hanzo em (116,141) [N], tile livre, olhando para y baixo (a rua): ele fica **à frente** do prédio, com a forja atrás dele.
- (126,146) já é o início de O4 (4 × 1, x 126–129), ao lado do prédio.

**O que havia no original (Hipótese, memória)**: galpão aberto na frente, forja de pedra com chaminé, bigorna, cavaletes de armas (por isso O4 e os cavaletes soltos), escudos e armas expostos. Aparência: Hipótese. Que seja ferreiro com forja e bigorna: **[T]** (NPC "Blacksmith").

| Objeto | Tamanho (m) | Alto ou baixo | Onde (tiles) | Marca | Já temos |
|---|---|---|---|---|---|
| Galpão do ferreiro (corpo + telhado) | 11,5 × 2,9 no fundo, escadeado na frente | Alto (3,4 m, cumeeira até 6) | 113–124 × 143–148 | Pegada [G] | Sim (`lor_galpao_ferreiro`) |
| Chaminé | 2,9 × 0,96, até 6 m | Alto | 113–115 × 142 | Interpretação | Dentro do galpão; conferir |
| Forja de pedra com brasas | cerca de 2 × 1,5 × 1,2 | Baixo | Dentro do galpão, atrás do Hanzo | Hipótese | Sim |
| Bigorna sobre toco | 0,5 × 0,9 × 0,8 | Baixo | (114,141) ou (113–114,140) | Interpretação | Sim (bigorna); toco falta |
| Fole grande | 1 × 0,6 × 0,9 | Baixo | Ao lado da forja | Hipótese | Não |
| Tina de pedra com água | 1 m de diâmetro × 0,6 | Baixo | Perto da bigorna | Hipótese (Lote 3b) | Não |
| Bancada de ferramentas | 1,6 × 0,6 × 0,9 | Baixo | Perto da bigorna | Hipótese (Lote 3b) | Não |
| Cavaletes de armas | 0,9 × 0,4 × 1,3 cada | Baixo | O4: (126–129,146), quatro | Posição [G] | Sim (`lor_cavalete`, 4 postos) |
| Cavalete de lanças | 1 × 0,4 × 1,8 | Médio | Parede do fundo do galpão | Hipótese | Sim |
| Baú, carroça, caixa de balas | — | Baixo | Soltos diante do galpão | Proposta (#164) | Sim |
| Placa de loja (martelo e bigorna pintados) | 0,8 × 0,6 | Alto, pendurada | Beiral da frente | Proposta | Não |
| Braseiro de ferro à entrada | 0,5 × 1,1 | Baixo | Perto de (118,141) | Proposta | Não |

**Identidade à primeira vista**: o fogo da forja e a chaminé alta, mais a fileira de cavaletes de arma. **Regra de câmera**: o que fica a sul e a leste do Hanzo, até 5 tiles, tem até 1,2 m. O4 (y 146) está a **norte** dele, sem problema; a carroça solta à frente dele precisa ficar a oeste ou ser baixa.

**Contra o Lote 3b (C1)**:
- **Acerta**: a frente em escada (o texto fala "diagonal", certo), a chaminé de 3 × 1, a forja aberta, bigorna, tina, bancada, fundo e oeste lisos (encostam na muralha).
- **Erra por pouco**: "6 m de profundidade no lado esquerdo e 3 m no direito" vale só se contar o bloco de chaminé; o lado oeste vai de y 139 a 148 com pontas soltas. Os 3 m do lado direito estão certos (y 146–148).
- **Inventa** (marcado Hipótese acima): fole, tina, bancada, escudos pendurados. Não é problema, desde que fique marcado.
- **Já superado pela #164**: o texto é de peça inteira; vale como lista de conteúdo, não como pedido.

## 3. E2 — Bar da Lumen (120–130 × 117–139)

Este é o lugar em que a grade mais acrescenta ao que estava escrito.

**Pegada [G]**, por linha (y: tiles bloqueados):

| y | Bloqueado | y | Bloqueado |
|---|---|---|---|
| 139, 138 | 126–130 | 128, 127 | 120 e **126–129** |
| 137 | 120–129 | 126 | 120 e 129 |
| 136 | 120–130 | 125 | 120–122 e 129 |
| 135 | 120–127 e 129–130 | 124 | 120 |
| 134 | 120–127 e 129 | 123 | 120 e **124–125** |
| 133 | 120 e 129 | 122, 121 | 120–122, **124–125**, 129 |
| 132, 131 | 120 | 120 | 120–129 |
| 130 | 120 e 129 | 119 | 122–128 |
| 129 | 120–122 e 129 | 118, 117 | 127–128 |

Leitura (Interpretação, a partir da grade):

- **Casa do balcão no norte (y 134–137):** bloco de 10 × 4. As duas linhas da frente (y 134–135, x 120–127) têm **Lumen em (123,135)**, tile bloqueado [N, G]; atrás, y 136–137 maciço. Lumen olha para y baixo, para o pátio. Leitura: balcão na frente (y 134), Lumen no vão atrás dele (y 135, bloqueado para o herói, só serve de lugar do NPC), prateleiras e parede atrás (y 136–137). Isso **confirma o desenho do Lote 3b** (balcão de 8 m, corredor de 1 m, casa atrás) com uma ressalva: o "corredor" não é livre na grade, o herói não entra. Não atrapalha, porque o NPC é posicionado por dado.
- **Vão em (128,134–135)**: 1 tile de largura por 2 de fundo, livre, entre o fim do balcão e um pilar de 2 × 2 em (129–130,135–136) mais (129,134). É um **nicho** (barril, porta lateral, braseiro). O Lote 3b põe o pilar com braseiro ali: **acerta**.
- **Anexo 5 × 2 em 126–130 × 138–139** atrás da casa (a leste): é o "anexo com chaminé" do Lote 3b. **Acerta.**
- **Pátio comprido, 8 × 13 tiles (x 121–128, y 121–133, ou 7,7 × 12,5 m)**, cercado: oeste por linha de 1 tile (x 120, de y 120 a 137); sul por jardineira ou mureta larga de 10 × 2 (y 119–120, com a ponta de 7 em y 119); norte pela casa do balcão; **leste por uma linha em x 129 com pedaços (121–122), (125–130, com o talo de O3) e (133–135), e dois vãos de 2 tiles em y 123–124 e y 131–132**.
- **O Lote 3b erra aqui:** diz "lado direito aberto, virado para a praça". A grade mostra **cerca em x 129 com duas entradas de 2 tiles**. Um herói entra pelos vãos, não por qualquer ponto do lado leste. Proponho cerca baixa de madeira ou pedra (altura Hipótese) nos pedaços e portão aberto nos dois vãos.
- Ao longo do muro oeste, três **ressaltos de 3 tiles saindo da parede**: 3 × 2 em y 121–122, 3 × 1 em y 125, 3 × 1 em y 129. **Interpretação**: pilha de barris no canto sul (3 × 2) e dois bancos compridos de 2,9 m (3 × 1). O Lote 3b diz "bancos de 2 m": o certo é cerca de 2,9 m.
- Bloco **2 × 3 em 124–125 × 121–123**: mesmo tamanho de O2. Lote 3b: mesa comprida com dois bancos. **Acerta no tamanho.**
- Bloco 2 × 2 em 127–128 × 117–118, **fora** da jardineira: pedestal (braseiro). **Acerta.**
- **O3 faz parte da cerca leste** (ver seção 8).

**Altura** (regra de câmera, Lumen a (123,135)): a sul e a leste dela, até 5 tiles (y 130–134, x 124–128), só 1,2 m. O Lote 3b respeita (balcão sem toldo). O pilar com braseiro em (129–130) está a 6 tiles a leste: pode subir (até 2,2 m), sem toldo.

| Objeto | Tamanho (m) | Alto ou baixo | Onde | Marca | Já temos |
|---|---|---|---|---|---|
| Balcão de madeira sobre base de pedra | 7,7 × 0,9 × 1,1 | Baixo | 120–127 × 134 | Pegada [G]; objeto Interpretação | Não (prancha + caixa) |
| Prateleiras de garrafas e barris deitados na parede de trás | 7,7 × 0,5 × 2,2 | Alto | 120–127 × 136–137 | Hipótese (Lote 3b) | Não (caixa + barril) |
| Casa (parede, telhado de duas águas) | 9,6 × 3,8 | Alto (3,4 m) | 120–129 × 134–137 | Pegada [G] | Não (Blender) |
| Anexo com chaminé | 4,8 × 1,9, até 5 m | Alto | 126–130 × 138–139 | Pegada [G] | Não |
| Pilar de pedra com braseiro e placa de caneca | 1,9 × 1,9, 2,2 m | Médio | 129–130 × 134–136 | Pegada [G]; braseiro e placa Proposta | Não |
| Placa de caneca pendurada | 0,8 × 0,6 | Alto | Pilar ou beiral | Hipótese (símbolo universal de taberna) | Não |
| Muro oeste | 12,5 × 0,96 × 2,5 | Alto | x 120, y 120–137 | Pegada [G]; altura Proposta | Não (Blender) |
| Bancos compridos (2) | 2,9 × 0,5 × 0,5 | Baixo | 120–122 × 125 e 129 | Interpretação | Não (prancha) |
| Pilha de barris | 2,9 × 1,9 × 1,1 | Baixo | 120–122 × 121–122 | Interpretação | Sim (`barril`, `caixotes`) |
| Mesa com dois bancos | 1,9 × 2,9 × 0,9 | Baixo | 124–125 × 121–123 | Pegada [G] | Não (prancha) |
| Jardineira ou mureta sul | 9,6 × 1,9 × 1,1 | Baixo | 120–129 × 119–120 | Pegada [G]; flores roxas do Lote 3b: Proposta | Não (Blender) |
| Pedestal com braseiro de ferro | 1,9 × 1,9 × 1,0 | Baixo | 127–128 × 117–118 | Pegada [G] | Não |
| Cerca leste com dois vãos | segmentos de 0,96 | Baixo (1,1) | x 129, ver acima | Pegada [G]; material Hipótese | Não |
| Barril sobre o balcão, canecas, pratos | pequenos | Baixo | Em cima do balcão | Hipótese | Sim (barril) |

**Identidade à primeira vista**: o **balcão comprido com a placa de caneca**, o muro e os barris. Se o jogador reconhece "isto é a taverna" sem texto, está certo.

**Contra o Lote 3b (C2, C3)**: **acerta** a pegada do balcão, do anexo, do pilar, do muro oeste (13 m de comprimento, medi 12,5 m), dos ressaltos e do pedestal sul: a leitura da grade foi feita com cuidado. **Erra**: o lado leste "aberto" (tem cerca e dois vãos) e os bancos de 2 m (são 2,9 m). **Inventa, marcado Hipótese**: flores roxas, hera, prateleiras com garrafas, porta de madeira, garrafas.
**Dúvida sem resposta pela grade**: se o pátio tinha telhado (pergolado). As paredes de 1 tile em x 120 e x 129 sem pilares internos sugerem que **não**, mas é **Hipótese**.

## 4. E4 — Casa do baú sul (137–154 × 108–117)

Guardião do Baú em (146,110), olhando para y baixo [N].

**Pegada [G]**, por linha:

| y | Bloqueado | y | Bloqueado |
|---|---|---|---|
| 117 | 146–154 | 112 | 137–139 e **141–145** |
| 116 | 146–147 e 154 | 111, 110, 109 | 137–144 |
| 115, 114 | 137–140 | 108 | 137–144 e **150–154** |
| 113 | 137–143 e **151–152** | | |

Leitura (Interpretação):

- **Casa**: 8 × 4 na frente (y 108–111, x 137–144), encostada no anel sul. Atrás, ela recua em degraus: 7 de largura em y 113, 4 em y 114–115. É o "segundo corpo que recua em degraus" do Lote 3b. **Acerta.**
- **Saliência 5 × 1 em y 112 (x 141–145)** na face leste: um alpendre, pórtico ou porta com marquise, na altura do Guardião. O Lote 3b só diz "porta na face direita": **falta registrar a saliência** (5 m de comprimento, sai 1 m).
- O tile (140,112) é livre mas cercado de bloqueio por todos os lados: **artefato da grade**, ignorar.
- **Pátio de 9 × 9 (x 145–153, y 108–116)**, aberto a oeste: entrada pelo vão entre a casa (norte dela, y 115–116) e a mureta (x 146 em diante, y 116–117). Norte do pátio (y 117) fechado por muro de 9 tiles (x 146–154); leste fechado pela muralha; sul (y 108) pela muralha.
- **Bloco 2 × 1 em 151–152 × 113**: o "baú grande sobre estrado" do Lote 3b. **Acerta** (2 m por 1 m).
- **Decisão #167 (pedido do Diretor, com fotos do MU):** o baú do Guardião não fica mais neste estrado nem na bancada da casa norte. O conjunto de baús fica no chão, ao pé do Guardião, e pertence ao NPC (`Client/Assets/Models/Npcs/companheiros.json`), nos dois Guardiões de Lorencia e no de Noria; o estrado e a bancada ficaram com sacos e caixotes. É exceção declarada à regra do objeto com altura em tile bloqueado: no MU o baú faz parte do Guardião. **O herói não atravessa o conjunto (decisão do Diretor em 2026-12-06: "Barrar o herói")**: o jogo cria uma barreira por peça e o caminho contorna; clicar num baú abre o Baú.
- **Faixa 4 × 1 em 150–153 × 108**, colada à muralha sul: a "fila de caixotes e barris" do Lote 3b. **Acerta** (4 m por 1 m).

| Objeto | Tamanho (m) | Alto ou baixo | Onde | Marca | Já temos |
|---|---|---|---|---|---|
| Casa (parede, telhado, janelas gradeadas) | 7,7 × 3,8 + recuos | Alto (3,4 m) | 137–144 × 108–115 | Pegada [G] | Não (Blender) |
| Alpendre ou porta reforçada | 4,8 × 0,96 | Médio (2,6 m) | 141–145 × 112 | Pegada [G]; objeto Hipótese | Não |
| Muro norte do pátio | 8,6 × 1,9 × 1,2 | Baixo | 146–154 × 116–117 | Pegada [G]; altura Proposta | Não (Blender) |
| Baú grande sobre estrado | 1,9 × 0,96 × 1,0 | Baixo | 151–152 × 113 | Pegada [G] | Sim (`lor_bau_fechado`; o `lor_bau` de #164 foi retirado na #165) |
| Fila de caixotes e barris | 3,8 × 0,96 × 1,0 | Baixo | 150–153 × 108 | Pegada [G] | Sim |
| Piso de lajes do pátio | 8,6 × 8,6 | Chão | 145–153 × 108–116 | Hipótese | Textura existente |

**Altura**: o Guardião fica a sul da muralha e a leste da casa. O que está a sul e a leste dele, até 5 tiles, é só a muralha, a fila 4 × 1 (já baixa) e o pátio vazio: **sem problema**. A casa fica a **oeste** dele: pode ter 3,4 m.
**Aviso do Lote 3b (casa alta cobre o herói que entra pelo portão sul)**: a casa (x 137–144) fica a poucos tiles a **leste** do portão (x 132–135). A câmera olha do sudeste, então ela está **entre a câmera e o herói** que passa pelo portão: o aviso procede. Não consigo resolver pela grade; é decisão de altura de telhado (a regra de 3,6 m de parede ajuda).
**Identidade**: a casa-forte com o baú de ferro no pátio e a pilha de caixas.

## 5. E5 — Casa do baú norte (138–153 × 139–148)

Guardião em (147,145) [N], olhando para y baixo (a praça).

**Pegada [G]**, por linha: 148, 147, 146: 138–153 · 145: 138–146 e 149–153 · 144 e 143: 138–140 e 152–153 · 142 e 141: 138–145 e 150–153 · 140 e 139: 142–143 e 151–152.

Leitura (Interpretação):

- **Corpo principal 16 × 3 (y 146–148)**, mais uma linha em y 145 que o engrossa para 4, **menos um vão de 2 tiles em (147–148,145)**: é o **nicho** do Guardião. Lote 3b: nicho de 2 × 1. **Acerta**, e a grade confirma que o Guardião está dentro dele.
- **Ala oeste 3 de largura (x 138–140) indo de y 141 a 148**, ou seja 3 × 8 incluindo o corpo principal, 3 × 5 saindo para a frente. Lote 3b diz 3 × 4: **erra por 1 tile** (são 5 para a frente).
- **Bancada 5 × 2 (x 141–145, y 141–142)** ligada à ala. Lote 3b: bancada 5 × 2. **Acerta.**
- **Mureta em L a leste**: 4 × 2 (x 150–153, y 141–142), 2 × 2 (x 152–153, y 143–144), 5 × 1 (x 149–153, y 145). Lote 3b: "mureta em L com caixotes". **Acerta.**
- **Dois pedestais 2 × 2** em (142–143,139–140) e (151–152,139–140), com 7 tiles livres entre eles (x 144–150). Lote 3b: dois pedestais com braseiro. **Acerta.**

| Objeto | Tamanho (m) | Alto ou baixo | Onde | Marca | Já temos |
|---|---|---|---|---|---|
| Corpo principal (parede, telhado) | 15,4 × 3,8 | Alto (3,4 m) | 138–153 × 145–148 | Pegada [G] | Não (Blender) |
| Ala oeste alta | 2,9 × 4,8 para a frente | Alto | 138–140 × 141–145 | Pegada [G] | Não |
| Nicho com porta-forte de ferro | 1,9 × 0,96 | Médio | 147–148 × 145 | Pegada [G] | Não |
| Bancada de pedra com baús pequenos e sacos | 4,8 × 1,9 × 1,0 | Baixo | 141–145 × 141–142 | Pegada [G]; objetos Hipótese | Parcial (`lor_bau_fechado`, `lor_bau_aberto`; o `lor_bau` de #164 foi retirado na #165) |
| Mureta em L com caixotes | ver acima | Baixo (1,2) | 149–153 × 141–145 | Pegada [G] | Parcial (caixotes) |
| Pedestal com braseiro (2) | 1,9 × 1,9 × 1,0 | Baixo | 142–143 e 151–152 × 139–140 | Pegada [G] | Não |
| Piso de lajes do pátio | 7 × 4 | Chão | 141–152 × 141–145 | Hipótese | Textura existente |
| Baú grande | 1,9 × 0,96 × 1,0 | Baixo | Perto do nicho, à frente | Proposta | Sim |

**Altura**: Guardião em (147,145): a sul e a leste dele, até 5 tiles, estão a mureta em L (baixa) e os pedestais (baixos): **cumpre**. A ala oeste, alta, fica a oeste: pode.
**Identidade**: a casa em "U" aberta para a praça, o nicho fundo com a porta de ferro e os dois pedestais de braseiro no portal.
**E5 hoje está como volume simples** (`LORENCIA_ASSET_CATALOG.md`, seção 3). Observação para a montagem: **o brief diz** "cumeeira de 6 m no máximo"; a grade só dá a pegada: a altura do telhado é escolha de arte.

## 6. O1 — duas bancas ou canteiros de 6 × 2 na rua leste

**Pegada [G]**: 145–150 × 124–125 e 145–150 × 130–131 (5,76 × 1,92 m cada). Simétricas em torno do eixo y = 127,5 (o mesmo eixo da fonte). Flanqueiam uma rua de **4 tiles livres** (y 126–129) que vai da praça ao portão leste (x 154–157). Estão entre a fonte (x 139–142) e o portão, a 3 a 8 tiles da fonte. Fazem um **corredor de entrada** para quem vem do leste.

**O que é no original: não confirmado.** Não achei fonte (grau de certeza: nenhum). O tamanho (6 × 2, par simétrico) é compatível com banca de mercado, canteiro comprido, banco corrido ou cercado de feno.

**Proposta (a mais forte)**: **bancas de mercado sem toldo** (balcão de 5,8 m, 1,0 m de altura, com caixotes, sacos e cestos em cima), uma de cada lado da rua. Motivos: (1) texto confirmado de Lorencia como "centro de comércio" com "mercado na praça" [T: StrategyWiki e Webzen]; (2) reaproveita peça paga (caixotes, barril, sacos); (3) são baixas, então não escondem NPC nem herói; (4) fazem o funil que a grade desenha na saída leste. **Alternativa**: canteiro de pedra com arbusto e flor roxa (mesma caixa, folhagem em cima), se o Diretor preferir menos "comércio". Não proponho pavilhão com toldo (esconde o herói e rompe a regra de 1,2 m).

**Colisão**: a grade tem 6 × 2 cheios. O modelo precisa **preencher a caixa**, ou o herói esbarra em ar (DEC-156). Forma simples: caixa de 5,6 × 1,9 × 1,0 com base de pedra, e objetos em cima.

## 7. O2 — dois blocos 2 × 3 junto à fonte

**Pegada [G]**: 135–136 × 121–123 e 135–136 × 132–134 (1,92 × 2,88 m cada, maior lado no eixo norte-sul). Simétricos em torno de y = 127,5. A 3 a 4 tiles a oeste da fonte, perto do começo da rua oeste.

**Indício novo [G]**: o **mesmo bloco 2 × 3, na mesma orientação**, repete-se dentro do pátio do bar, em 124–125 × 121–123. Três ocorrências do mesmo tamanho e orientação, em dois lugares diferentes, apontam para **uma peça de catálogo repetida**. **Interpretação** (não confirma o que é).

**O que é no original: não confirmado.** Candidatos que cabem em 2 × 3 m: mesa com dois bancos, carroça, base de estátua, canteiro, monte de feno.

**Proposta**: **mesa comprida com dois bancos, ao ar livre, ligada ao bar**. Motivos: o mesmo bloco dentro do pátio do bar é lido, no Lote 3b, como mesa com bancos (acerta no tamanho); as mesas "transbordam" do pátio para a praça, e **um só modelo** serve para os três lugares. **Alternativa**: **carroça com carga** (`lor_carroca`, peça paga, cerca de 1,9 × 2,9 m): funciona nos três, mas já aparece na ferraria; repetir carroça em quatro lugares enjoa. **Evitar**: estátua ou poste alto: a grade não pede (base maior que a de um poste) e arte nova com forma própria custa mais.

**Altura**: até 1,0 m (mesa, bancos).

## 8. O3 — a peça "diante do bar"

**Pegada [G]**: (129,125–126), (126–129,127–128), (129,129–130). É um **T deitado**: uma linha de 6 tiles em x 129 (y 125–130), com um talo de 4 × 2 (x 126–129, y 127–128) entrando para oeste. Centro em y = 127,5, o mesmo eixo de tudo.

**Correção ao que o catálogo diz**: o catálogo (`LORENCIA_ASSET_CATALOG.md`, linha 122) trata O3 como "peça de 4 × 6". **Não é um retângulo.** Em volume, a caixa de 4 × 6 cobriria 24 tiles quando só 12 são bloqueados: cobrir tudo com colisão **bloqueia a passagem pelo meio do T onde a grade está livre** (por exemplo, (126–128,125–126) e (126–128,129–130)). **A colisão e o modelo precisam seguir o T.** [G]

**O3 e a cerca leste do bar são a mesma linha.** A linha x 129, do bar, continua por y 125–130 (a parte de 6 tiles) com um talo para dentro do pátio. Não é um objeto solto "diante do bar", é **o pedaço central da cerca leste do pátio**, com uma peça encostada nela do lado de dentro. **Interpretação** (evidência: alinhamento perfeito em x 129 com os outros pedaços).

**O que é no original: não confirmado.** Cabe: mesa comprida junto de banco corrido, quiosque aberto, palanque, quadro de avisos.

**Proposta**: **cerca baixa de madeira (6 m) com uma mesa comprida de 3,8 × 1,9 m encostada por dentro e banco corrido do lado de fora**: junto das mesas do pátio (E2) e da mesa de O2. Segunda opção: **palanque baixo com quadro de avisos** (5,8 m, 1,1 m de altura). Primeira por ser coerente com o resto do bar.

**Altura**: **até 1,2 m**. Justificativa de câmera: O3 está a 3 a 6 tiles a leste e 5 a 8 tiles ao sul de Lumen (123,135): **na linha de visão da câmera até ela**, fora do limite de 5 tiles da regra, mas só por pouco. Nada de toldo, poste ou estandarte alto aqui.

## 9. O resto da cidade

### 9.1 O que a grade confirma [G]

| Item | Posição | O que se sabe |
|---|---|---|
| Praça | 133–151 × 118–135 (área de nascimento [N]) | 19 × 18 tiles; fonte perto do centro |
| Ruas | W–E y 126–129; N–S x 132–135 | 4 tiles de largura, livres |
| Portões | y 126–129 oeste e leste; x 132–135 norte e sul | 4 tiles de vão; os batentes oeste e leste têm 4 tiles de profundidade (x 110–113 e 154–157), nas linhas y 125 e y 130, contra 2 a 3 do anel |
| Contraforte na muralha | (131,107) | 1 tile solto ao lado do portão sul (não tem par do outro lado em (136,107): ali o bloqueio é do anel) |
| Cerca ou parede do jardim da Pasi | x 121, y 108–111 e (121,114) | Vão de 2 tiles em y 112–113 (portinhola); Pasi em (118,113) está dentro do recinto |
| Pegada 2 × 1 no pátio sul | 151–152 × 113 | Baú (ver E4) |

A loja da Pasi (E3) está pronta; **conferir** se a peça inclui a cerca de x 121 e o vão de 2 tiles.

### 9.2 Elementos sem colisão: ficam livres de grade

A grade **não prova** a ausência de elementos sem colisão. Marco tudo como **Hipótese ou Proposta**.

| Elemento | Existia no original? | Posição sugerida | Marca |
|---|---|---|---|
| **Tocha ou braseiro** | Sem fonte citável. A planta dos pedestais de 2 × 2 e do pilar do bar pede algo em cima | Em cima dos pedestais [G]: (142–143,139–140), (151–152,139–140), (127–128,117–118), (129–130,135–136); nos portões já existe (M3) | Proposta |
| **Lampião ou poste de luz** | Memória: Lorencia clássica tinha postes de luz ao longo das ruas. **Sem fonte.** A grade interior não tem nenhum poste com colisão | Se entrarem, **sem colisão**, ao longo das ruas, a 1 tile de paredes, nunca no eixo da rua | Hipótese |
| **Poço** | Nenhuma fonte. Nenhuma pegada na grade | Não fazer | Nenhuma base |
| **Estátua** | Nenhuma fonte. Nenhuma pegada isolada | Não fazer | Nenhuma base |
| **Banco** | Cabe nos ressaltos do bar (E2, 3 × 1) | Só nos lugares da grade | Interpretação |
| **Estandarte** | Sem fonte. O portão aprovado (#159) já tem | Só um ou dois, nas faces das construções (ferraria e casa do baú), e nunca soltos | Proposta |
| **Placas de loja** | Sem fonte; símbolo por ofício | Beiral da ferraria, do bar, da casa da Pasi e dos baús | Proposta |
| **Canteiro de flores** | Sem fonte | Só na jardineira sul do bar (a grade já tem a forma) | Proposta |
| **Grama** | Nada na grade (sem efeito). Memória: tufos nas bordas e junto das paredes | Manchas pequenas no pé da muralha e das construções; nunca na praça | Hipótese |
| **Caminhos de pedra** | Nada na grade. A praça e as ruas são calçadas pelo cenário aprovado (#121) | Só variação de textura: lajes maiores nas ruas, juntas diferentes na praça | Proposta |
| **Árvore** | **Interpretação forte: não havia** (nenhum tronco na grade interior; no campo, a grade marca as árvores) | Não colocar. Se o Diretor quiser, só sem colisão e fora das ruas | Evidência contra |
| **Barris, caixotes, sacos, feno** | Memória: sim, espalhados. Sem fonte | Só junto de paredes e dentro dos lugares com função (bar, ferraria, baús) | Hipótese |

### 9.3 NPCs fora do clássico, para não construir lugar para eles

O Season 6 do OpenMU põe NPCs no vazio da praça: Steward da Gens (144,127), Julia (139,138), Zyro (131,139), NPC 371 (130,126), Treinador (122,110). **Não são do 97d/99i** (pesquisa anterior, seção 2). **Não criar** mobiliário para eles. O Treinador do projeto já conflita com a jardineira (C-2 do `LORENCIA_MAP_LAYOUT.md`).

## 10. Lista priorizada: o que mais faz a cidade parecer Lorencia

Do mais importante ao menos. "Forma simples" = cabe em caixa, cilindro ou prancha no Blender com a textura que já temos; "forma própria" = precisa de modelo com silhueta própria.

| # | Objeto | Onde | Tamanho aproximado | Forma | Situação |
|---|---|---|---|---|---|
| 1 | **Fonte** da praça | F1, 139–142 × 126–129 | 3,8 × 3,8 × 2,2 | Própria | **Pronta** |
| 2 | **Muralha, torres de canto e portões com guarda** | Anel, quatro portões | 4,8 m de altura; vão de 3,8 m | Própria | **Pronta** |
| 3 | **Ferraria**: galpão com chaminé, forja acesa, bigorna, cavaletes de arma | E1 + O4 | Galpão 11,5 × 6 × 3,4; chaminé até 6 m | Própria (já gerada) | **Pronta**, falta o cuidado com a frente em escada e o fogo |
| 4 | **Balcão do bar** com placa de caneca, barris e prateleiras | E2, 120–127 × 134–137 | 7,7 × 3,8 × 3,4; balcão 1,1 m | Simples | Falta |
| 5 | **Baú grande de ferro e madeira nos dois pátios**, com fila de caixotes e barris | E4 (151–152 × 113) e E5 | 1,9 × 0,96 × 1,0 | Própria (pronta) | **Pronta**; falta o estrado |
| 6 | **Braseiros de ferro em pedestais de pedra**, 4 a 6 na cidade | E5 (2), E2 (1 no pilar, 1 fora da mureta) | Pedestal 1,9 × 1,9 × 1,0; braseiro 0,5 × 0,5 | Simples (cilindro, tripé) mais fogo de efeito | Falta |
| 7 | **Casa do baú sul e norte**: paredes e telhado com a pegada exata (incluindo o nicho de 2 × 1 e a saliência de 5 × 1) | E4, E5 | Paredes 3,4 m; cumeeira até 6 | Simples (volumes e telhado do Blender) | Falta |
| 8 | **Muros, muretas e jardineira do bar**, cerca de x 129 com os dois vãos | E2 | 12,5 e 9,6 m de comprimento | Simples (caixa) | Falta |
| 9 | **Mesa com dois bancos** (1 modelo, 3 a 4 usos) | O2 (2) + E2 (1) | 1,9 × 2,9 × 0,9 | Simples (prancha) | Falta |
| 10 | **Bancas de mercado sem toldo** (O1) | 145–150 × 124–125 e 130–131 | 5,6 × 1,9 × 1,0 | Simples | Falta (**proposta**) |
| 11 | **T de O3**: cerca baixa e mesa comprida | Seção 8 | Linha de 5,8 m, talo de 3,8 × 1,9 | Simples (caixas), colisão em T | Falta (**proposta**) |
| 12 | **Placas de loja pendurada** (martelo, caneca, chave ou baú, estrela do mago) | Beirais | 0,8 × 0,6 | Simples (prancha) com pintura | Falta |
| 13 | **Carroça, caixa de balas, caixotes e barris soltos** | Perto de paredes, nunca na rua | 1,9 × 2,9; 0,9 × 0,9 | Própria (pagas) | **Prontos** |
| 14 | **Estandartes**, um ou dois | Ferraria e uma casa do baú | 0,8 × 2,0 | Simples (plano) | Falta (**proposta**) |
| 15 | **Piso com variação**: lajes da praça e das ruas, pátios | Praça e pátios | Textura | Sem modelo | Textura existente |
| 16 | **Fole, tina e bancada da ferraria** | Dentro do galpão | 1 × 0,6 × 0,9 | Simples (fole: forma própria pequena) | Falta, **baixa prioridade** |
| 17 | **Lampiões** | Ruas | 3 m | Simples (cilindro com cabeça de vidro) | **Hipótese**; só se o Diretor quiser |

### As cinco coisas que não podem faltar

1. **A fonte na praça** (pronta): é o centro da cidade na grade, a área de nascimento a envolve e o texto da wiki cita a "fonte" como ponto de encontro.
2. **A ferraria acesa**, com forja, chaminé e os cavaletes de arma (a fileira de quatro à direita): é o lugar com mais identidade e já está quase feita.
3. **O balcão do bar com a placa de caneca e os barris**: é o outro lugar com NPC e símbolo universal de taverna.
4. **Os pátios do baú**, com baú de ferro grande, caixotes e barris, e os pedestais com braseiro: dão o "ponto de entrega de bens" que o jogador visita sempre.
5. **Fogo de braseiro** em poucos pontos fixos, mais **muralha com portão e guarda**: dão o contraste de luz e a leitura de "cidade murada, quatro entradas".

## 11. Divergências do Lote 3b e do pedido

| Ponto | Lote 3b ou pedido | O que a grade mostra | Veredito |
|---|---|---|---|
| Lado leste do pátio do bar | "Lados de cima e da direita abertos" | Cerca em x 129 com dois vãos de 2 tiles (y 123–124, y 131–132) | **Corrigir** |
| Bancos do pátio do bar | 2 m | 2,9 m (3 tiles) | Corrigir |
| O3 | "4 × 6" (catálogo) | T com 12 tiles bloqueados | **Corrigir**; colisão em T |
| O3 como "diante do bar" | Peça solta | Parte da cerca leste do bar | Corrigir a leitura |
| Alpendre do Guardião sul | "Porta na face direita" | Saliência 5 × 1 em y 112 | Acrescentar |
| Ala da casa do baú norte | 3 × 4 | 3 × 5 para a frente | Corrigir |
| "Corredor de 1 m" atrás do balcão | Livre | Bloqueado na grade (Lumen está em tile bloqueado) | Aceitável (é só o lugar do NPC) |
| Frente da ferraria | "diagonal" | Escada de 4 degraus, cerca de 24° | Corrigir a descrição |
| Cor e telhado (pedra escura, telha verde) | Escolha do Diretor (#144) | O original, por memória, tem outra cor | **Não é erro**: arte própria |
| Postes, árvores e poço no interior | Já marcados "só com aprovação" | Nenhuma pegada: contra | Concordo; não fazer |

## 12. Dúvidas para o Diretor do Projeto

1. **Uma captura da praça e do pátio do bar**, vista por ele e descrita em palavras (ela **não** vai para o repositório). Duas perguntas resolvem O1, O2, O3 e a cerca do bar: "o que há entre a fonte e o portão leste?" e "o pátio do bar tem teto?".
2. A fonte existe no clássico 97d/99i? (a evidência é a pegada de 4 × 4, o ponto de nascimento em volta e o texto sobre "fonte"; a fonte em si só vem de Season 21 e de uma wiki de versão desconhecida.)
3. O Diretor quer **lampiões** nas ruas, sabendo que não há evidência e que a grade não tem poste?

## 13. Decisão estratégica

Nenhuma é minha. A escolha do que são O1, O2 e O3 é de arte e cabe ao Diretor, mas é **reversível**: todas as propostas usam caixa com peça já paga, de forma que trocar depois custa pouco. Recomendação: seguir as propostas das seções 6, 7 e 8 se o Diretor não puder descrever o original, e revisar quando ele puder. **Recomendação não é aprovação.**
