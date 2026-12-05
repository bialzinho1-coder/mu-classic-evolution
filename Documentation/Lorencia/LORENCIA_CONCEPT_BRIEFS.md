# Lorencia — pedidos de arte do piloto

> Etapa 1 do [padrão de criação de arte](../Workflows/PIPELINE_DE_ARTE.md). São os textos para colar no ChatGPT. Quem gera e aprova as imagens é o Diretor. Planta: [`LORENCIA_MAP_LAYOUT.md`](LORENCIA_MAP_LAYOUT.md). Estilo: [`LORENCIA_ART_DIRECTION.md`](LORENCIA_ART_DIRECTION.md). Fichas técnicas: [`LORENCIA_ASSET_CATALOG.md`](LORENCIA_ASSET_CATALOG.md).

> **Situação em 2026-12-05 (decisão #144).** Você enviou seis imagens: loja, fonte, ponte e três árvores. As três primeiras já viraram modelo. As imagens seguiram um caminho visual próprio (pedra escura, gótico, telhado verde, ferro), diferente da paleta do bloco de estilo abaixo, e **a imagem aprovada manda**. O pedido P3 (trecho de parapeito) foi respondido com uma ponte inteira; os textos abaixo ficam como registro do que foi pedido. Para os próximos pedidos, o bloco de estilo deve ser reescrito a partir das imagens aprovadas. Situação de cada peça: [`conceitos/LEIA-ME.md`](conceitos/LEIA-ME.md).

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
