# Lorencia — pedidos de arte

> Etapa 1 do [padrão de criação de arte](../Workflows/PIPELINE_DE_ARTE.md). São os textos para colar no ChatGPT. Quem gera e aprova as imagens é o Diretor. Planta: [`LORENCIA_MAP_LAYOUT.md`](LORENCIA_MAP_LAYOUT.md). Estilo: [`LORENCIA_ART_DIRECTION.md`](LORENCIA_ART_DIRECTION.md). Fichas técnicas: [`LORENCIA_ASSET_CATALOG.md`](LORENCIA_ASSET_CATALOG.md).

> **Situação em 2026-12-05 (decisão #144).** Você enviou seis imagens: loja, fonte, ponte e três árvores. As três primeiras já viraram modelo. As imagens seguiram um caminho visual próprio (pedra escura, gótico, telhado verde, ferro), diferente da paleta do bloco de estilo abaixo, e **a imagem aprovada manda**. O pedido P3 (trecho de parapeito) foi respondido com uma ponte inteira; os textos abaixo ficam como registro do que foi pedido. Para os próximos pedidos, o bloco de estilo deve ser reescrito a partir das imagens aprovadas. Situação de cada peça: [`conceitos/LEIA-ME.md`](conceitos/LEIA-ME.md).

> **Lote da muralha (2026-12-05).** Os pedidos do trecho reto, do canto e do portão estão na seção [Lote 3a](#lote-3a--muralha-canto-e-portão), no fim deste documento, com um bloco de estilo novo, escrito a partir das imagens que você aprovou. As seções P1 a P4 abaixo são as do piloto e ficam como registro.

> **Lote das construções (2026-12-06, decisão #163).** Os pedidos da ferraria, do bar (duas imagens) e das duas casas do baú estão na seção [Lote 3b](#lote-3b--as-quatro-construções), no fim deste documento. Cada um leva anexada a planta da peça (`conceitos/<peça>/planta.png`).

## Como usar

1. No ChatGPT, crie um **Projeto** chamado "Lorencia" e cole o **bloco de estilo** nas instruções do projeto. Sem projeto, cole o bloco como primeira mensagem da conversa.
2. Mande **um pedido de peça por vez**. Peça ajustes na mesma conversa até gostar.
3. **Não anexe imagem do jogo** e não cite nome de jogo. O visual é nosso.
4. Grave a imagem aprovada na pasta da peça, dentro de [`conceitos/`](conceitos/LEIA-ME.md), com o nome `conceito_01.png`.
5. Avise aqui que a peça está aprovada. O modelo no Tripo só começa depois disso.

O que olhar antes de aprovar: a peça está inteira e sozinha na imagem? Dá para entender a forma de longe? As cores combinam com as outras peças já aprovadas?

## Bloco de estilo (colar uma vez)

```text
Você vai criar artes de conceito para os cenários de um MMORPG de fantasia medieval sombria, com câmera fixa vista de cima em diagonal, no espírito dos MMORPGs clássicos do começo dos anos 2000. Regras para todas as imagens:

- Um único objeto por imagem, inteiro, centralizado, sem cortar nenhuma parte.
- Vista de três quartos, de cima, a cerca de 45 graus, mostrando o topo e duas faces.
- Fundo liso cinza-claro. Sem chão, sem cenário, sem personagens, sem texto, sem moldura, sem marca-d'água.
- Luz neutra e uniforme, sem sombra forte projetada e sem efeitos de brilho.
- Estilo pintado à mão, proporções robustas e levemente exageradas, formas grandes que se leem de longe, materiais foscos e gastos pelo tempo. Nem fotorrealista, nem desenho infantil.
- Paleta: pedra cinza quente (#787369), reboco creme envelhecido (#CCBDA1), madeira escura (#6E4729), telha de barro marrom-avermelhada (#A14029), ardósia azulada (#424A59), ferro quase preto, grama verde-escura (#4D6B33), luz quente de lampião (#FFD17A).
- Imagem quadrada, em alta resolução.

Não copie o visual de nenhum jogo, marca ou artista existente.
```

## P1 — Loja de artigos mágicos (loja da Pasi)

Pasta: `conceitos/lor_loja_pasi/`

O que a planta exige: uma casa pequena a oeste e um pátio murado a leste, onde a vendedora fica. A câmera do jogo olha de sudeste, então **o que cerca o pátio pela frente é baixo**; só o muro do fundo pode ser alto.

```text
Loja de artigos mágicos de uma cidade medieval murada.

Ao fundo, à esquerda: uma casa pequena e térrea, de cerca de 5 por 5 metros, com paredes grossas de reboco creme, vigas de madeira escura aparentes, base de pedra, telhado alto de duas águas com telhas de barro grossas e beiral curto. Na face voltada para o pátio, uma porta de madeira em arco, uma janela pequena com veneziana e uma placa de madeira pendurada com um pergaminho pintado. Parede com 3,4 metros de altura; cumeeira a 6 metros.

Na frente da casa: um pátio calçado de pedra, de cerca de 3 por 5 metros, vazio no meio. Ao fundo do pátio, à direita, um muro de pedra de 2,5 metros com uma bancada encostada, cheia de cajados, pergaminhos enrolados, frascos e um orbe de cristal. Nos dois lados da frente, uma mureta baixa de pedra, com 1 metro de altura, e uma abertura de portão de 2 metros na frente à direita.

Nada alto na frente do pátio: quem olha de cima precisa ver o meio do pátio inteiro.
```

## P2 — Fonte da praça

Pasta: `conceitos/lor_fonte/`

```text
Fonte de pedra da praça central de uma cidade medieval murada.

Bacia octogonal de cerca de 3,8 metros de largura, feita de blocos grandes de pedra cinza quente gastos pelo tempo, com mureta baixa de 90 centímetros e borda arredondada e entalhada. No centro, uma coluna de pedra que sustenta uma taça larga e rasa, a 2,2 metros de altura. Filetes de água caem da taça na bacia. Musgo nas juntas das pedras. Água azul-esverdeada escura, pouco transparente.
```

## P3 — Parapeito da ponte

Pasta: `conceitos/lor_parapeito_4/`

É peça modular: 32 trechos iguais nas quatro pontes de entrada. O Game Director também vai modelá-la à mão, seguindo a imagem aprovada, para comparar com o resultado do Tripo.

```text
Trecho reto de parapeito de uma ponte de pedra medieval, peça modular para repetir em fila.

Quatro metros de comprimento, 1,1 metro de altura, 50 centímetros de espessura. Blocos grandes e irregulares de pedra cinza quente, com uma pedra de capeamento plana por cima e um pilar quadrado baixo em cada ponta, um pouco mais alto que o muro. As duas pontas são retas e lisas, para um trecho emendar no outro. Juntas escuras, cantos gastos, um pouco de musgo na base.
```

## P4 — Árvore alta

Pasta: `conceitos/lor_arvore_a/`

```text
Árvore alta de folha larga de um campo de fantasia medieval.

Oito metros de altura. Tronco grosso e torto, com 60 centímetros de diâmetro, casca escura e raízes aparentes na base. Copa cheia, de 4,5 metros de largura, feita de três ou quatro massas grandes de folhagem verde-escura, com o verde um pouco mais claro no topo. Folhagem em blocos grandes, sem folhas soltas nem galhos finos.
```

## Depois da aprovação

Para cada imagem aprovada o Game Director gera o modelo no Tripo (estimativa de 15 a 45 créditos por peça, a medir), ajusta no Blender, monta a cena de teste e manda a foto pela câmera do jogo, ao lado do herói. Aí vem a sua segunda aprovação, a da peça no jogo.

## Lote 3a — muralha, canto e portão

> Escrito em 2026-12-05, depois do piloto. **Nada foi gerado e nenhum crédito foi gasto.** As medidas vêm da grade da planta aprovada (`Client/Assets/Environment/Lorencia/bloqueio.json`), porque a colisão segue sempre a grade (DEC-156): peça que nasce fora da medida da grade fica com parede invisível ou atravessável, como aconteceu no pátio da loja.

> **Depois (decisão #159, 2026-12-05):** o Diretor mandou as imagens e os modelos foram gerados. Entraram o trecho reto de pedra e hera, o canto e o **portão inteiro com arco** (não a torre sozinha do pedido M3). O trecho reto saiu com 7,68 m (8 tiles) e o anel usa 16, não 35 a 40. O que vale agora está em `conceitos/LEIA-ME.md` e na decisão #159; o texto abaixo fica como registro do pedido.

### O que a planta exige

| Peça | Pasta | Medida na grade | Quantas | Observação |
|---|---|---|---|---|
| Trecho reto de muralha | `conceitos/lor_muralha_4/` | 4 tiles de comprimento (3,84 m) × 2 de espessura (1,92 m) | 35 a 40 | O anel tem 2 tiles de espessura a oeste, a norte e em parte do sul, e 3 a leste e no resto do sul: nos trechos de 3 a mesma peça entra mais grossa |
| Canto da muralha | `conceitos/lor_muralha_canto/` | 3 × 3 tiles (2,88 m) | 4 | Só o canto sudeste tem 3 × 3 na grade; o sudoeste tem 2 × 3, o nordeste 3 × 2 e o noroeste 2 × 2: nesses três a mesma peça entra mais estreita |
| Torre do portão | `conceitos/lor_portao/` | 1 tile de largura (0,96 m) × 4 de profundidade (3,84 m) | 8 (duas por portão) | O vão entre as duas torres tem 4 tiles (3,84 m) e fica livre. No portão norte a grade só tem 3 de profundidade: lá a torre entra mais curta |

Três coisas que o piloto ensinou e que mudam estes pedidos:

1. **Peça repetida precisa de emenda escondida.** O trecho reto tem um contraforte numa ponta só: ao repetir, o contraforte cobre a emenda, como os pilares cobrem a da ponte.
2. **O portão é pedido como uma torre só, não como um portão inteiro.** Duas torres iguais, uma de cada lado, deixam o vão exatamente com os 4 tiles da grade. Um portão inteiro numa imagem só sairia com o vão em outra medida.
3. **Sem arco por cima do vão.** A câmera olha de cima: um arco cobriria o herói durante a passagem. Se você quiser o arco mesmo assim, há uma frase opcional no pedido; ele entra sem colisão e esconde o herói por uns 3 tiles.

**Achado que pesa na altura** (fotos de dentro do jogo: [muralha sul](conceitos/dentro_do_jogo/07_heroi_some_atras_da_muralha_sul.jpg), [muralha leste](conceitos/dentro_do_jogo/09_heroi_some_atras_da_muralha_leste.jpg)): com a muralha de 4,8 m do bloqueio, o herói some inteiro quando anda por dentro da cidade encostado na muralha sul ou na leste, que são as que ficam entre ele e a câmera. Pela conta do ângulo da câmera (não medido ponto a ponto), ele fica todo escondido até perto de 2 tiles da muralha e em parte até perto de 3. No vão do portão ele aparece ([foto](conceitos/dentro_do_jogo/08_portao_sul_em_blocos.jpg)). É a mesma questão da copa que cobre o herói, ainda sem decisão. Os pedidos abaixo mantêm os 4,8 m da direção de arte; a altura final se acerta no ajuste do modelo, sem refazer a imagem.

### Como usar (lote 3a)

1. No ChatGPT, no projeto "Lorencia", **troque o bloco de estilo pelo novo**, abaixo.
2. **Anexe as três imagens que você já aprovou** (loja, fonte e ponte) e diga "use estas como referência de estilo". Elas são suas. Continue sem anexar imagem de jogo e sem citar nome de jogo.
3. Um pedido por vez. Antes de aprovar, confira: a peça está sozinha e inteira? As pontas que emendam estão retas? Parece feita da mesma pedra da ponte e da fonte?
4. Mande aqui a imagem aprovada de cada peça. O modelo no Tripo só começa depois, com a sua autorização e a estimativa na frente.

### Bloco de estilo novo (colar uma vez)

```text
Você vai criar artes de conceito para os cenários de um MMORPG de fantasia medieval sombria, com câmera fixa vista de cima em diagonal. Todas as peças pertencem à mesma cidade murada e precisam parecer feitas pelo mesmo pedreiro. Regras para todas as imagens:

- Um único objeto por imagem, inteiro, centralizado, sem cortar nenhuma parte.
- Vista isométrica de três quartos, de cima, a cerca de 45 graus, mostrando o topo e duas faces.
- Fundo liso cinza-claro. Sem chão, sem cenário em volta, sem personagens, sem texto, sem moldura, sem marca-d'água.
- Luz neutra e uniforme, sem sombra forte projetada.
- Estilo de pintura detalhada, gótico sombrio, materiais foscos e gastos pelo tempo. Nem fotografia, nem desenho infantil.
- Pedra: blocos grandes e irregulares de pedra cinza-acastanhada, com tons quentes, juntas escuras, cantos lascados, musgo e um pouco de hera nas juntas e na base.
- Pilares quadrados e robustos, com capeamento de pedra em degraus e um painel rebaixado em cada face, com um entalhe simples (estrela de oito pontas ou flor-de-lis).
- Ferro forjado quase preto, com pontas de lança. Madeira escura. Telhado, quando houver, de placas verdes envelhecidas.
- Fogo só em braseiros de ferro presos à pedra.
- Imagem quadrada, em alta resolução.

Não copie o visual de nenhum jogo, marca ou artista existente.
```

### M1 — Trecho reto da muralha

Pasta: `conceitos/lor_muralha_4/`

```text
Trecho reto da muralha de uma cidade medieval, peça modular para repetir em fila, uma ao lado da outra.

Planta retangular: 4 metros de comprimento por 2 metros de espessura. Altura de 4,8 metros. Parede cheia de blocos grandes de pedra, um pouco mais larga na base. Em cima, um caminho de ronda plano, com ameias baixas (parapeito dentado) só na borda de um dos lados compridos, o lado de fora.

Numa das duas pontas, e só nela, um contraforte: um pilar quadrado um pouco mais grosso que a parede e 60 centímetros mais alto, com capeamento em degraus e um painel entalhado na face de fora. A outra ponta é reta, lisa e sem enfeite, cortada como se a parede continuasse: é ali que a próxima peça encosta.

Sem porta, sem janela, sem torre, sem escada, sem tocha. Musgo na base e nas juntas.
```

### M2 — Canto da muralha

Pasta: `conceitos/lor_muralha_canto/`

```text
Torre de canto da muralha de uma cidade medieval: o bastião baixo e quadrado onde duas muralhas se encontram em ângulo reto.

Planta quadrada de 3 por 3 metros. Altura de 5,6 metros, um pouco mais alta que a muralha de 4,8 metros que encosta nela. Parede cheia de blocos grandes de pedra, mais larga na base. Topo plano com ameias baixas nos quatro lados. Um pilar de quina em cada canto, com capeamento em degraus. Um painel entalhado no meio de cada uma das duas faces de fora.

Duas faces vizinhas, as de dentro, são lisas e retas no meio, sem enfeite: é onde as muralhas encostam.

Sem porta, sem janela, sem telhado, sem escada. Um braseiro de ferro apagado no centro do topo. Musgo e hera na base.
```

### M3 — Torre do portão

Pasta: `conceitos/lor_portao/`

É **uma torre só**. No jogo entram duas iguais, uma de cada lado da entrada, com 4 metros livres entre elas; a ponte aprovada chega até elas.

```text
Torre de portão da muralha de uma cidade medieval: um pilar alto e estreito que marca um dos lados da entrada da cidade. A imagem mostra uma torre só, sem a outra e sem arco.

Planta retangular estreita: 1,2 metro de largura por 3,8 metros de profundidade. Altura de 6,5 metros, mais alta que a muralha de 4,8 metros. Corpo cheio de blocos grandes de pedra, mais largo na base, com um ressalto de pedra a meia altura. Topo com capeamento em degraus e quatro pináculos pequenos de pedra, um em cada quina.

Na face comprida voltada para a passagem: um painel entalhado com uma estrela de oito pontas, um braseiro de ferro com fogo preso à pedra a 3 metros de altura, e um estandarte de pano azul-escuro com borda dourada pendurado numa haste de ferro. A face comprida oposta é lisa e reta: é onde a muralha encosta.

Sem porta, sem grade, sem arco, sem ponte. Musgo na base.
```

Frase opcional, só se você quiser o arco por cima da passagem (ele cobre o herói enquanto passa): acrescente ao fim do pedido `Do alto da face voltada para a passagem sai metade de um arco de pedra, cortado reto no meio, como se a outra metade viesse da torre do outro lado.`

### Depois da aprovação (lote 3a)

São três modelos. Pela referência da página do Tripo (15 créditos por modelo, até o triplo com repetições), o lote fica entre 45 e 135 créditos; **o gasto real do piloto não foi medido**, porque o conector não informa. Nada é gerado sem o seu "sim" com esse número na frente. Cada peça passa depois pelo ajuste de medida, pela redução de triângulos, pela colisão pela grade e pela conferência (`Tools/Lorencia/conferir_prop.py`), e você aprova olhando dentro do jogo (`JOGAR_LORENCIA_NOVA.bat`).

## Lote 3b — as quatro construções

> Escrito em 2026-12-06 (decisão #163), depois de o Diretor confirmar no jogo a muralha, as pontes e a casa do mago. **Nada foi gerado e nenhum crédito foi gasto.** São as construções que ainda aparecem como blocos lisos: a ferraria, o bar e as duas casas do baú.
>
> **Situação em 2026-12-06 (decisão #164):** os pedidos abaixo descrevem cada construção como uma peça inteira. Esse jeito foi reprovado pelo Diretor: a ferraria e o pátio gerados assim saíram com parede em dobro e objetos no lugar errado. **Daqui em diante o pedido é por objeto** (um baú, uma bigorna, uma carroça), sozinho, sem piso e sem parede; se a imagem vier com cenário, só o objeto é gerado. Parede, piso e mureta não vão ao Tripo: fazem-se no Blender com a pintura das peças que já existem. As medidas da grade e o lugar de cada NPC nas tabelas abaixo continuam valendo para o encaixe. Os textos por construção ficam como referência do que cada lugar tem, e serão reescritos por objeto quando o Diretor escolher o próximo lugar.

> **Situação em 2026-12-06 (decisão #165):** a regra "objeto unitário, depois compor" vale para todo pedido novo: um objeto por imagem (um baú fechado, um baú aberto, uma espada), e o arranjo é montado na cena (`arranjos.json`). O bar (C2 e C3), as duas casas do baú (C4 e C5) e a praça foram montados pela equipe **sem imagem de conceito do Diretor**, com alvenaria gerada da grade e o kit de móveis, de modo que os pedidos C2 a C5 abaixo **não foram usados para gerar nada** e seguem como referência do conteúdo de cada lugar. O `lor_bau` de #164 foi retirado. Um pedido que ainda cabe: uma imagem de conceito de UM baú fechado, porque o baú novo difere da imagem que o Diretor mandou (sem pés de garra, sem cadeado, cantoneiras menores).

### O que a planta exige

As medidas vêm da grade aprovada (`Client/Assets/Environment/Lorencia/bloqueio.json`). Cada peça tem um desenho da planta em `conceitos/<peça>/planta.png`, feito da grade por `python Tools/Lorencia/planta_da_peca.py`: é para **anexar ao pedido**.

| Pedido | Peça | Pasta | Medida na grade | Quem fica ali | O que encosta na muralha |
|---|---|---|---|---|---|
| C1 | Ferraria | `conceitos/lor_ferraria/` | 12 × 10 tiles; frente cortada em diagonal | Ferreiro (Hanzo), em pé diante da forja | O fundo (norte) e o lado esquerdo (oeste) |
| C2 | Bar, casa do balcão | `conceitos/lor_bar/` | 11 × 7 tiles | Taberneira (Lumen), **atrás do balcão** | Nada: fica no meio da cidade |
| C3 | Bar, pátio murado | `conceitos/lor_bar_patio/` | 10 × 16 tiles | Ninguém; o herói entra e anda lá dentro | Nada |
| C4 | Casa do baú sul | `conceitos/lor_casa_bau_sul/` | 17 × 10 tiles (casa de 9 × 8 e pátio) | Guardião do Baú, no pátio, ao lado da casa | A frente (sul) e o lado direito (leste) |
| C5 | Casa do baú norte | `conceitos/lor_casa_bau_norte/` | 16 × 10 tiles, em "U" | Guardião do Baú, num nicho da fachada | O fundo (norte) e o lado direito (leste) |

O que mudou em relação aos pedidos anteriores, e por quê:

1. **A planta vai anexada.** A colisão segue sempre a grade (DEC-156). Quando o modelo nasce com outra forma, o herói esbarra em parede que não se vê ou atravessa o que se vê, como no portão da casa do mago. O desenho da planta dá ao ChatGPT a forma certa; ainda assim ele pode errar, e o que sobrar eu acerto no Blender.
2. **O bar são duas imagens.** Ele tem 11 × 23 tiles (22 metros de comprimento). Numa imagem só, o modelo sairia com metade do detalhe das outras peças. Dividido em casa do balcão e pátio, cada parte fica do tamanho da casa do mago.
3. **O que fica entre a câmera e alguém é baixo.** A câmera olha de sudeste. Pela regra da direção de arte, o que está a sul e a leste de um NPC tem no máximo 1,2 metro. Por isso o balcão do bar fica ao ar livre, sem toldo, e os pátios são fechados por mureta, não por parede.
4. **A face que encosta na muralha é lisa.** Ninguém vê, e enfeite ali atravessaria a muralha.
5. **Sem chama pintada.** O fogo de verdade é posto no jogo, nos braseiros; chama pintada no modelo fica parada.

### Como usar (lote 3b)

1. No ChatGPT, no projeto "Lorencia", mantenha o **bloco de estilo novo** (o do lote 3a, acima).
2. Em cada pedido, **anexe a `planta.png` da peça** e duas ou três imagens suas já aprovadas (a casa do mago, a muralha e o portão), dizendo "use estas como referência de estilo". Continue sem anexar imagem de jogo e sem citar nome de jogo.
3. Um pedido por vez. Antes de aprovar, confira: a forma bate com a planta? O que devia ser baixo está baixo? O lugar do NPC está vazio? Parece da mesma cidade da casa do mago?
4. Grave a imagem aprovada na pasta da peça como `conceito_01.png` e mande aqui. O modelo no Tripo só começa depois, com a estimativa na frente e o seu "sim".

### C1 — Ferraria

Pasta: `conceitos/lor_ferraria/` · anexar `planta.png`

```text
Ferraria de uma cidade medieval murada, encaixada num canto de dentro da muralha.

A imagem anexada chamada "planta" mostra a forma vista de cima, com um quadrado para cada metro. Siga essa forma e essas medidas. Desenhe a construção como quem está no canto de baixo à direita da planta, olhando para o canto de cima à esquerda (a seta vermelha). O que está riscado na planta é baixo, no máximo 1,2 metro. Os textos, a grade e as cores da planta não aparecem no desenho.

Planta: 12 metros de largura no fundo; 6 metros de profundidade no lado esquerdo e 3 metros no lado direito. A frente é cortada em diagonal e fica virada para quem olha. Paredes grossas de pedra escura com 3,4 metros de altura. Telhado de placas verdes envelhecidas, com a cumeeira a 6 metros no máximo.

A frente em diagonal é aberta: um alpendre sustentado por pilares de pedra, com a forja de pedra lá dentro cheia de brasas, um fole grande, e ferramentas, escudos e espadas pendurados na parede do fundo. No canto da frente, à esquerda, uma chaminé alta de pedra, com base de 3 por 1 metros.

Diante da chaminé, soltos no chão e baixos (até 1 metro): uma bigorna sobre um toco de madeira, uma tina de pedra com água e uma bancada com martelos e lâminas por terminar. O ferreiro fica em pé ao lado da bigorna: deixe esse lugar vazio.

O fundo e o lado esquerdo são paredes lisas e retas, sem enfeite, porque encostam na muralha. Sem pessoas, sem a muralha da cidade, sem chama alta.
```

### C2 — Bar, casa do balcão

Pasta: `conceitos/lor_bar/` · anexar `planta.png`

```text
Taberna de uma cidade medieval murada: a casa do balcão, com o balcão do lado de fora, ao ar livre.

A imagem anexada chamada "planta" mostra a forma vista de cima, com um quadrado para cada metro. Siga essa forma e essas medidas. Desenhe a construção como quem está no canto de baixo à direita da planta, olhando para o canto de cima à esquerda (a seta vermelha). O que está riscado na planta é baixo, no máximo 1,2 metro. Os textos, a grade e as cores da planta não aparecem no desenho.

Planta: 11 metros de largura por 6 de profundidade. No fundo, uma casa comprida e estreita de pedra escura, de 10 por 2 metros, com parede de 3,4 metros e telhado de duas águas de placas verdes envelhecidas. Atrás dela, à direita, um anexo um pouco mais alto, de 5 por 2 metros, com uma chaminé de pedra.

Na frente da casa, ao ar livre: um balcão comprido de madeira escura sobre base de pedra, com 8 metros de comprimento e 1,1 metro de altura, com canecas, pratos e um barril pequeno em cima. Entre o balcão e a casa há um corredor de 1 metro, de chão de pedra: é ali que a taberneira fica, deixe-o vazio. A parede da casa atrás do corredor tem prateleiras com garrafas, barris deitados e uma porta de madeira.

À direita do balcão, um pilar quadrado e robusto de pedra, com um braseiro de ferro apagado e uma placa de madeira pendurada com uma caneca pintada.

Nenhum toldo, telhado ou viga por cima do balcão, e nada alto na frente dele: quem olha de cima precisa ver inteira a pessoa que fica atrás do balcão. Sem pessoas.
```

### C3 — Bar, pátio murado

Pasta: `conceitos/lor_bar_patio/` · anexar `planta.png`

Entra no jogo logo ao sul da casa do balcão: o muro alto continua a parede esquerda da casa. O lado direito é aberto, virado para a praça da fonte.

```text
Pátio de uma taberna medieval, ao ar livre, sem nenhum telhado: um muro alto de um lado, uma mureta baixa do outro, mesas e barris.

A imagem anexada chamada "planta" mostra a forma vista de cima, com um quadrado para cada metro. Siga essa forma e essas medidas. Desenhe a construção como quem está no canto de baixo à direita da planta, olhando para o canto de cima à esquerda (a seta vermelha). O que está riscado na planta é baixo, no máximo 1,2 metro. Os textos, a grade e as cores da planta não aparecem no desenho.

Planta: 10 metros de largura por 16 de comprimento, em forma de "L". Os lados de cima e da direita são abertos. Piso de lajes de pedra, plano e fino, rente ao chão.

Lado esquerdo: um muro de pedra escura com 2,5 metros de altura e 13 metros de comprimento, com capeamento de pedra e hera. Encostados nele, pelo lado de dentro: dois bancos compridos de madeira, de 2 metros cada, e, no canto de baixo, uma pilha de barris de 2 por 2 metros.

Lado de baixo: uma mureta larga de pedra com 1,1 metro de altura e 10 metros de comprimento, com um canteiro de flores roxas por cima. Encostada nela, pelo lado de dentro, uma mesa comprida de madeira com dois bancos, de 2 por 3 metros. Na ponta direita da mureta, um pilar baixo de pedra. Do lado de fora da mureta, perto da ponta direita, um pedestal de pedra de 2 por 2 metros com um braseiro de ferro apagado.

Tudo, menos o muro da esquerda, tem no máximo 1,2 metro de altura. O meio do pátio fica vazio. Sem pessoas.
```

### C4 — Casa do baú sul

Pasta: `conceitos/lor_casa_bau_sul/` · anexar `planta.png`

```text
Casa-forte de uma cidade medieval murada, onde os moradores guardam os seus bens, com um pátio ao lado.

A imagem anexada chamada "planta" mostra a forma vista de cima, com um quadrado para cada metro. Siga essa forma e essas medidas. Desenhe a construção como quem está no canto de baixo à direita da planta, olhando para o canto de cima à esquerda (a seta vermelha). O que está riscado na planta é baixo, no máximo 1,2 metro. Os textos, a grade e as cores da planta não aparecem no desenho.

Planta: 17 metros de largura por 10 de profundidade. À esquerda fica a casa; à direita, o pátio.

A casa: um corpo de 8 por 4 metros na frente e, atrás dele, do lado esquerdo, um segundo corpo que recua em degraus por mais 4 metros. Paredes grossas de pedra escura com 3,4 metros de altura, janelas pequenas com grade de ferro, telhado de placas verdes envelhecidas com a cumeeira a 6 metros no máximo. A porta, de madeira reforçada com ferro, fica na face direita da casa, virada para o pátio.

O pátio: calçado de lajes de pedra, plano, de 8 por 8 metros. No fundo dele, uma mureta de pedra com 1,2 metro de altura e 8 metros de comprimento. Entra-se no pátio pelo canto de cima à esquerda, pelo vão entre a casa e a mureta. Na borda da frente, à direita, uma fila de caixotes e barris com 4 metros de comprimento e 1 metro de altura. Perto do meio, à direita, um baú grande de ferro e madeira, com 2 metros de largura e 1 de altura, sobre um estrado de pedra.

O guardião fica em pé no pátio, logo à direita da porta da casa: deixe esse lugar vazio. Nada alto no pátio.

A frente do conjunto (a de baixo na planta) e o lado direito do pátio encostam na muralha: a face da frente da casa é lisa e reta, sem enfeite, e o pátio não tem mureta nesses dois lados. Sem pessoas, sem a muralha da cidade.
```

### C5 — Casa do baú norte

Pasta: `conceitos/lor_casa_bau_norte/` · anexar `planta.png`

```text
Casa-forte de uma cidade medieval murada, em forma de "U", com um pátio no meio aberto para a frente.

A imagem anexada chamada "planta" mostra a forma vista de cima, com um quadrado para cada metro. Siga essa forma e essas medidas. Desenhe a construção como quem está no canto de baixo à direita da planta, olhando para o canto de cima à esquerda (a seta vermelha). O que está riscado na planta é baixo, no máximo 1,2 metro. Os textos, a grade e as cores da planta não aparecem no desenho.

Planta: 16 metros de largura por 10 de profundidade.

No fundo, o corpo principal: comprido, de 16 por 4 metros, de pedra escura, com parede de 3,4 metros e telhado de placas verdes envelhecidas, cumeeira a 6 metros no máximo. No meio da fachada virada para o pátio há um nicho de 2 metros de largura e 1 de profundidade, com uma porta-forte de ferro no fundo. O guardião fica em pé nesse nicho: deixe-o vazio.

Do lado esquerdo, uma ala alta de 3 por 4 metros avança para a frente, com o mesmo telhado.

Todo o resto que fecha o pátio é baixo, no máximo 1,2 metro. À esquerda, saindo da ala: uma bancada de pedra de 5 por 2 metros, com baús pequenos e sacos em cima. À direita: uma mureta de pedra em "L", com caixotes encostados. Na frente, dos dois lados da entrada do pátio: dois pedestais quadrados de pedra, de 2 por 2 metros, cada um com um braseiro de ferro apagado.

O pátio é calçado de lajes de pedra, plano, e a entrada entre os dois pedestais tem 7 metros de largura.

O fundo e o lado direito são paredes lisas e retas, sem enfeite, porque encostam na muralha. Sem pessoas, sem a muralha da cidade.
```

### Depois da aprovação (lote 3b)

São cinco modelos. Pela referência da página do Tripo (15 créditos por modelo, até o triplo com repetições), o lote fica entre **75 e 225 créditos**; o gasto real dos lotes anteriores não foi medido, porque o conector não informa. Nada é gerado sem o seu "sim" com esse número na frente. Cada peça passa depois pelo ajuste de medida contra a planta, pela redução de triângulos, pela colisão pela grade, pela conferência (`Tools/Lorencia/conferir_prop.py`) e pela foto dentro do jogo; você aprova olhando no jogo (`JOGAR_LORENCIA_NOVA.bat`).

Três pontos que você decide quando vir as peças no jogo, e que não travam as imagens:

- **Casas altas escondem o herói que passa por trás.** A casa do baú sul fica a leste da entrada do portão sul: com 6 metros de cumeeira, ela cobre parte de quem entra por ali. É a mesma questão da muralha e da copa das árvores.
- **O Treinador** (NPC do projeto) está hoje em cima da mureta sul do pátio do bar (conflito C-2 da planta). Ele precisa mudar de lugar antes de a cidade nova virar o padrão.
- **As cinco peças pequenas** (duas ao lado da rua leste, duas na rua do portão, uma diante do bar) continuam como blocos: são o lote 3c.
