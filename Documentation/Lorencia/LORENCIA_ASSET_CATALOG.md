# Lorencia — catálogo de assets e prompts do Tripo (Fase E)

> **Estado: PROPOSTA sobre planta aprovada.** Nenhum modelo foi gerado e nenhum crédito foi gasto. A planta é a da [DEC-139](../Decisions/DEC-139_reconstrucao_3d_de_lorencia.md), aprovada em 2026-12-05; a aparência e cada lote de geração ainda esperam o Diretor. Posições em tiles do jogo ([`LORENCIA_MAP_LAYOUT.md`](LORENCIA_MAP_LAYOUT.md)); estilo em [`LORENCIA_ART_DIRECTION.md`](LORENCIA_ART_DIRECTION.md); orçamentos e exportação em [`LORENCIA_3D_PIPELINE.md`](LORENCIA_3D_PIPELINE.md).

## 1. Regras do catálogo

- **Modular e reutilizável:** muralha, parapeito e ponte são trechos de 4 tiles (3,84 m) que se repetem. Construção única é um modelo só.
- **Nome:** `lor_<tipo>_<variação>`.
- **Formato:** GLB, em metros, origem no chão, texturas dentro.
- **Referência visual:** texto. Onde a aparência é hipótese, está escrito. Nenhuma imagem do jogo.
- **Prompts em inglês**, porque é como o Tripo responde melhor. Não citam o nome do jogo: descrevem o estilo.
- **O que não vai para o Tripo:** chão, água, terreno e montanhas. São feitos no Blender ou por textura, como hoje.

## 2. Conjunto piloto (quatro assets)

> **Atualização de 2026-12-05 (decisão #144).** As imagens de conceito que você enviou mudaram a aparência descrita abaixo, e **a imagem manda na aparência** (decisão #143). O que mudou: **P1** é uma torre de pedra com telhado verde e pátio cercado de grade de ferro, não a casa de reboco creme; **P2** é uma bacia quadrada com estátua alada; **P3** virou a ponte inteira (`lor_ponte`, com arco, parapeitos e tochas), que substitui o trecho de parapeito `lor_parapeito_4` e o piso `lor_ponte_4` (C1) e, desde a decisão #161, está nas quatro entradas, passando por baixo do arco do portão; **P4** tem três imagens (folha larga, pinheiro, árvore seca), ainda não geradas. As medidas de planta e as regras da câmera abaixo continuam valendo. Situação de cada peça: [`conceitos/LEIA-ME.md`](conceitos/LEIA-ME.md).

### P1 — Casa: Loja da Pasi

| Campo | Valor |
|---|---|
| Nome | `lor_loja_pasi` |
| Referência visual | Casa térrea pequena a oeste (5 × 5 tiles) e pátio murado a leste, onde fica a Pasi. O muro do fundo (norte) pode ser alto; **o que cerca o pátio a sul e a leste é mureta de 1 m**, com a abertura a leste (regra da câmera, depois do bloqueio da decisão #140). Reboco creme, vigas escuras, telhado de telha de duas águas, porta, janela e placa. **Planta: confirmada. Aparência: a da imagem de conceito que você aprovar** ([pedido de arte](LORENCIA_CONCEPT_BRIEFS.md)) |
| Escala | 1:1 em metros; porta de 2,2 m ao lado do herói de 1,75 m |
| Dimensões | 8,6 × 7,7 m de planta (9 × 8 tiles); parede de 3,4 m; cumeeira a 6 m |
| Polígonos | 3 a 6 mil triângulos |
| Materiais | Dois: paredes com madeira; telhado |
| Texturas | 1024 px, cor e relevo |
| Formato | GLB |
| Colisão | Caixas cheias seguindo a planta, do chão a pelo menos 1,6 m (a mureta tem 1 m no modelo e 1,6 m na colisão). Telhado sem colisão |
| Nível de detalhe | Um modelo; versão leve automática do Godot |
| Posição no mapa | Tiles 113–121 × 108–115, canto sudoeste da cidade. Frente para leste |

Por que esta casa: é a menor das cinco, tem NPC encostado (testa a escala e o encaixe) e fica longe da praça (testa a leitura na câmera sem atrapalhar o nascimento).

```text
Stylized medieval fantasy town shop for a top-down MMORPG, single storey, U-shaped floor plan with a small open courtyard at the front, thick cream plaster walls with exposed dark timber beams, low stone foundation, steep gabled roof with chunky reddish-brown clay tiles and a short overhang, one arched wooden door, two small shuttered windows, a hanging wooden sign with a painted scroll. Slightly exaggerated chunky proportions, hand-painted texture, matte surfaces, no baked shadows, flat neutral lighting. Single isolated building, no ground, no characters, no text.
```

### P2 — Fonte central

| Campo | Valor |
|---|---|
| Nome | `lor_fonte` |
| Referência visual | Fonte de pedra de planta octogonal, bacia baixa, coluna central com uma taça. **Posição e tamanho: confirmados. Ser uma fonte: interpretação. Aparência: hipótese** |
| Escala | 1:1; a borda da bacia bate na cintura do herói (0,9 m) |
| Dimensões | 3,8 m de largura (4 × 4 tiles); 2,2 m de altura |
| Polígonos | 4 a 8 mil triângulos |
| Materiais | Dois: pedra; água (plano separado) |
| Texturas | 1024 px |
| Formato | GLB |
| Colisão | Um cilindro cheio de 1,9 m de raio, do chão a 1,6 m |
| Nível de detalhe | Um modelo |
| Posição no mapa | Tiles 139–142 × 126–129, dentro da área de nascimento |

```text
Stylized medieval fantasy town fountain for a top-down MMORPG, octagonal basin about four metres wide made of large weathered warm-grey stone blocks, low wall with a rounded carved rim, central stone column holding a wide shallow upper bowl, thin streams of water falling into the basin, moss in the joints. Slightly exaggerated chunky proportions, hand-painted texture, matte stone, no baked shadows, flat neutral lighting. Single isolated object, no ground, no characters.
```

### P3 — Trecho de cerca: parapeito do corredor

| Campo | Valor |
|---|---|
| Nome | `lor_parapeito_4` |
| Referência visual | Parapeito de ponte de pedra, com um pilar em cada ponta (decisão #141). **Posição: confirmada (fileira de obstáculo dos dois lados de cada corredor). Aparência: a da imagem de conceito que você aprovar** ([pedido de arte](LORENCIA_CONCEPT_BRIEFS.md)) |
| Escala | 1:1; altura do peito do herói |
| Dimensões | 3,84 m de comprimento (4 tiles) × 0,9 m × 1,1 m |
| Polígonos | 100 a 400 triângulos |
| Materiais | Um: pedra, compartilhado com a muralha |
| Texturas | 512 px, compartilhada |
| Formato | GLB |
| Colisão | Uma caixa cheia, do chão a 1,6 m (mais alta que o modelo, para o servidor enxergar) |
| Nível de detalhe | Um modelo; desenho em lote |
| Posição no mapa | Piloto: tile (136,97), lado leste do corredor sul. Cidade inteira: 32 trechos nos quatro corredores |

```text
Modular straight stone parapet wall segment for a top-down MMORPG, four metres long, one metre high, built of large rough warm-grey stone blocks with a flat capstone, a short square stone post at each end, flat ends so segments can be placed side by side. Slightly exaggerated chunky proportions, hand-painted texture, matte stone, no baked shadows, flat neutral lighting. Single isolated object, no ground.
```

Se você preferir cerca de madeira, o prompt alternativo é:

```text
Modular straight rustic wooden fence segment for a top-down MMORPG, four metres long, one metre high, three thick weathered posts and two heavy horizontal rails, dark brown wood with visible grain, flat ends so segments can be placed side by side. Slightly exaggerated chunky proportions, hand-painted texture, matte wood, no baked shadows, flat neutral lighting. Single isolated object, no ground.
```

### P4 — Vegetação: árvore alta

| Campo | Valor |
|---|---|
| Nome | `lor_arvore_a` |
| Referência visual | Árvore alta de folha larga, tronco grosso, copa cheia em três ou quatro volumes. **Existência: confirmada ("árvores altas e grama farta"). Espécie e forma: hipótese** |
| Escala | 1:1; o herói bate no primeiro terço do tronco |
| Dimensões | 8 m de altura; copa de 4,5 m; tronco de 0,6 m |
| Polígonos | 1,5 a 3 mil triângulos; versão de longe com cerca de 600 |
| Materiais | Dois: tronco; folhagem |
| Texturas | 1024 px por espécie |
| Formato | GLB |
| Colisão | Um cilindro de 0,4 m de raio só no tronco, do chão a 1,6 m. Copa sem colisão |
| Nível de detalhe | Duas versões; desenho em lote |
| Posição no mapa | Piloto: tile (142,84), fora do corredor sul. Depois: o campo (etapa futura) |

```text
Stylized tall broadleaf fantasy tree for a top-down MMORPG, about eight metres tall, thick slightly twisted trunk with strong roots, a few heavy branches, dense rounded dark green canopy made of three or four large leaf clumps. Slightly exaggerated chunky proportions, hand-painted texture, matte surfaces, no baked shadows, flat neutral lighting. Single isolated tree, no ground, no grass.
```

## 3. Cidade completa (depois da aprovação do piloto)

Dimensões em tiles de planta (1 tile = 0,96 m). Orçamentos por tipo no pipeline.

| ID | Nome | O que é | Planta | Posição (tiles) | Quantidade | Colisão | Situação da referência |
|---|---|---|---|---|---|---|---|
| E1 | `lor_ferraria` | Ferraria do Hanzo: forja aberta, chaminé, telhado de ardósia | 12 × 10 | 113–124 × 139–148 | 1 | Caixas seguindo a planta | Planta confirmada; aparência hipótese |
| E2 | `lor_bar` | Bar da Lumen: recinto com balcão; o jogador entra | 11 × 23 | 120–130 × 117–139 | 1 | Paredes e balcão em caixas; interior livre | Idem |
| E4 | `lor_casa_bau_sul` | Casa do baú com pátio murado | 9 × 8 mais muro de 8 × 2 | 137–145 × 108–115; muro 146–153 × 116–117 | 1 | Caixas | Idem |
| E5 | `lor_casa_bau_norte` | Casa do baú em "U", com pátio | 16 × 10 | 138–153 × 139–148 | 1 | Caixas; pátio livre | Idem |
| M1 | `lor_muralha_4` | Trecho reto de muralha | 4 × 2 | Anel da cidade | Cerca de 40 | Caixa | Posição confirmada. **Feito (#159):** o modelo tem 7,68 m (8 tiles) e o anel usa 16; a colisão é a dos volumes da grade |
| M2 | `lor_muralha_canto` | Canto da muralha | 3 × 3 | Quatro cantos do anel | 4 | Caixa | **Feito (#159):** 2,88 × 2,88 × 5,2 m, braseiro no topo; colisão da grade |
| M3 | `lor_portao` | Portão com arco, vão de 4 tiles | 8 × 3 | Sul e norte em x 132–135; oeste e leste em y 126–129 | 4 | Dois pilares; arco sem colisão | Vão confirmado; arco hipótese. O pedido de arte (#158) propunha uma torre de 1 × 4 por lado, sem arco. **Feito (#159):** entrou o portão inteiro com arco, da imagem do Diretor, com 70% da altura; colisão da grade |
| C1 | `lor_ponte_4` | Trecho do piso do corredor | 4 × 4 | Quatro corredores | 16 | Nenhuma (é chão) | Ponte de pedra: decisão #141. Aparência: hipótese |
| O1 | `lor_banco` ou `lor_banca` | Peça de 6 × 2 ladeando a rua leste | 6 × 2 | 145–150 × 124–125 e 130–131 | 2 | Caixa | Posição confirmada; **o que é: a definir com você** |
| O2 | `lor_poste` ou `lor_estatua` | Peça de 2 × 3 | 2 × 3 | 135–136 × 121–123 e 132–134 | 2 | Caixa | Idem |
| O3 | A definir | Peça de 4 × 6 diante do bar | 4 × 6 | 126–129 × 125–130 | 1 | Caixa | Idem |
| V2 | `lor_arvore_b` | Segunda espécie de árvore | — | Campo | Lote | Cilindro no tronco | Hipótese |
| V3 | `lor_arbusto` | Arbusto baixo | — | Campo, junto à faixa em volta da cidade | Lote | Nenhuma | Hipótese |
| R1–R3 | `lor_pedra_a`, `_b`, `_c` | Três pedras de tamanhos diferentes | — | Campo | Lote | Caixa nas grandes | Posições soltas confirmadas na grade |

**Lote 3b (decisão #163, 2026-12-06):** os pedidos de arte de E1, E2, E4 e E5 estão escritos ([pedidos](LORENCIA_CONCEPT_BRIEFS.md), seção "Lote 3b"). O bar (E2) foi dividido em duas peças, `lor_bar` (casa do balcão, 11 × 7 tiles) e `lor_bar_patio` (pátio murado, 10 × 16), para não sair com metade do detalhe das outras. A aparência das quatro segue as imagens que o Diretor aprovar (pedra escura e telhado verde, como a casa do mago), não os prompts da seção 4. **Decisão #164 (2026-12-06):** os modelos de cena inteira feitos para E1 e para um pátio (tratado por engano como E5) foram reprovados pelo Diretor. O cenário passa a ser montado com objetos separados, reaproveitando as peças já geradas. E1 está no jogo como `lor_galpao_ferreiro` (9.053 triângulos, o modelo sem a parede que repetia a muralha), com o baú, a carroça e a caixa de balas soltos na frente; O4, a fileira de 4 tiles a leste, tem quatro `lor_cavalete`. E5 continua em volume simples. Faltam E2, E4 e E5. **Decisão #165 (2026-12-06):** o `lor_bau.glb` do #164 (arranjo num modelo só) foi reprovado e retirado; o baú passou a ser objeto solto (`lor_bau_fechado`, `lor_bau_aberto`, 3.002 triângulos) com `lor_moedas`, `lor_espada_tesouro`, e `lor_barril` (o `lor_caixotes`, recortado de modelo pago, foi retirado depois do parecer do crítico: não era objeto unitário), e os arranjos ficam em `arranjos.json`. E2, E4 e E5 foram **montados sem imagem de conceito do Diretor**, como alvenaria gerada da grade (`Props/lor_bar_alvenaria.glb`, `lor_casa_bau_sul_alvenaria.glb`, `lor_casa_bau_norte_alvenaria.glb`) mais o kit de 31 móveis (`Kit/lor_kit_moveis.glb`) e objetos por lugar (`lugares/*.json`); E1 ganhou o arranjo de baús empilhados. O1 e O2 receberam, como **proposta da equipe** (sem fonte do original), duas bancas de mercado e duas mesas com bancos, e O3 recebeu as peças do pátio do bar; o Diretor ainda decide o que O1, O2 e O3 são. Ver [pedido por lugar](LORENCIA_OBJETOS_POR_LUGAR.md) e a decisão #165.

### Só com a sua aprovação (nenhuma fonte)

Barril, caixote, lampião, placa de rua, poço, carroça, banca de mercador. Dão vida à cidade, mas a pesquisa não achou nenhum deles. Entram um a um, se você quiser, e nunca onde a planta do original tem chão livre de passagem.

### Não são do Tripo

Calçamento e grama (texturas que já existem), a água e as margens da faixa em volta da cidade, as montanhas de borda e o terreno.

## 4. Prompts dos demais assets

Todos terminam com o mesmo fecho de estilo:

```text
Slightly exaggerated chunky proportions, hand-painted texture, matte surfaces, no baked shadows, flat neutral lighting. Single isolated object, no ground, no characters, no text.
```

| ID | Começo do prompt |
|---|---|
| E1 | `Stylized medieval fantasy blacksmith workshop for a top-down MMORPG, single storey, L-shaped floor plan about eleven by nine metres, open-sided forge area under a lean-to roof with a stone furnace and a tall stone chimney, cream plaster walls with dark timber beams, steep blue-grey slate roof, anvil and water trough at the front.` |
| E2 | `Stylized medieval fantasy tavern for a top-down MMORPG, long single-storey building about ten by twenty-two metres with an open front, a long wooden bar counter inside, thick cream plaster walls with dark timber beams, steep reddish-brown clay tile roof, hanging tavern sign with a painted mug, barrels by the entrance.` |
| E4 | `Stylized medieval fantasy storehouse for a top-down MMORPG, sturdy single-storey stone and plaster building about eight by seven metres, heavy iron-banded wooden door, small barred windows, steep reddish-brown clay tile roof.` |
| E5 | `Stylized medieval fantasy storehouse for a top-down MMORPG, U-shaped single-storey building about fifteen by nine metres around a small open courtyard, stone lower walls and cream plaster upper walls, heavy iron-banded wooden doors, steep reddish-brown clay tile roof.` |
| M1 | `Modular straight town wall segment for a top-down MMORPG, four metres long, two metres thick, five metres high, large rough warm-grey stone blocks, walkway on top with a low crenellated edge, flat ends so segments can be placed side by side.` |
| M2 | `Modular corner piece of a stone town wall for a top-down MMORPG, three by three metres, five metres high, large rough warm-grey stone blocks, slightly thicker than the wall like a low square bastion, crenellated top.` |
| M3 | `Stylized medieval fantasy town gate for a top-down MMORPG, stone gatehouse with a four metre wide and four and a half metre high open archway, two thick square stone pillars, large rough warm-grey stone blocks, crenellated top, raised iron portcullis visible under the arch.` |
| C1 | `Modular straight bridge deck segment for a top-down MMORPG, four by four metres, large worn paving stones on thick stone supports, flat ends so segments can be placed in a row.` |
| V2 | `Stylized tall conifer-like fantasy tree for a top-down MMORPG, about nine metres tall, straight thick trunk, layered dark green canopy in four tiers.` |
| V3 | `Stylized low leafy bush for a top-down MMORPG, about one metre tall and one and a half metres wide, dense dark green foliage in three clumps.` |
| R1–R3 | `Stylized mossy boulder for a top-down MMORPG, about two metres wide, faceted warm-grey rock with a few cracks and patches of moss.` (variar o tamanho: 0,6 m, 1,2 m, 2,5 m) |

O1, O2 e O3 não têm prompt: primeiro você diz o que são.

## 5. Estimativa de créditos (referência, não orçamento)

A página oficial dá uma média de **15 créditos por modelo**. O custo real de cada tipo de geração só aparece ao gerar.

| Lote | Modelos | Se cada um sair de primeira | Reservando o triplo para repetições e malha de jogo |
|---|---|---|---|
| Piloto | 4 | Cerca de 60 créditos | Cerca de 180 |
| Cidade completa | 16 a 20 | 240 a 300 | 720 a 900 |
| Total | 20 a 24 | 300 a 360 | 900 a 1.080 |

Cabe com folga nos 3.000 créditos mensais do plano Pro. No plano Free (200 por mês) só o piloto caberia, e os modelos seriam públicos e de uso não comercial. **Nenhuma geração começa sem o seu "sim", com o número do lote na frente.**
