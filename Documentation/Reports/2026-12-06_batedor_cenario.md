# Parecer do Batedor de Repositórios: ferramentas para o cenário de Lorencia

Data: 2026-12-06. Papel: github-scout (decisão #165). Escopo: ferramentas de textura, Blender por script, complementos do Godot 4 e lista de arte CC0.

## Resumo

Nada que apareceu compensa trazer para o projeto como dependência: o que é bom (ProtonScatter, Spatial Gardener, Material Maker) resolve trabalho de editor com a mão no mouse, e o nosso cenário nasce de script e JSON; o que resolveria o nosso caso (tornar textura repetível, gerar normal, telhado e parede por script) ou é trivial de escrever em casa, ou não existe com licença que passe no crivo. **Nenhum repositório foi baixado**: a leitura de código não era necessária para nenhum parecer.

## O que foi pedido e o que procurei

Termos genéricos (nada do projeto saiu daqui): seamless texture tiling python; godot 4 scatter addon multimesh; blender python stone wall generator; blender roof tiles geometry nodes; godot 4 decal / stylized grass / fire smoke / water shader; godot 4 merge meshes LOD; delight texture / normal from albedo; texture atlas packer python; CC0 medieval props; CC0 stone and wood PBR. Licença, estrelas, último commit, tamanho e arquivado foram lidos pela interface pública da API do GitHub (campo de licença detectado a partir do arquivo `LICENSE`). O texto do `LICENSE` em si **não** foi lido porque nada foi clonado; o que está na tabela é "licença detectada pelo GitHub", não leitura do arquivo.

## Candidatos (os melhores; dados lidos em 2026-12-06)

| # | Necessidade | Repositório | Licença (GitHub) | Último push | Estrelas | Tamanho | O que entrega | Veredito |
|---|---|---|---|---|---|---|---|---|
| 1 | Godot scatter | HungryProton/scatter (ProtonScatter; espelho do Codeberg) | MIT | 2026-09-27 | 3050 | 16 MB | Complemento de editor Godot 4: formas (caixa, esfera, caminho), pilha de modificadores (grade, aleatório, projetar no chão, arranjo). Gerado em nós de cena | Passa no crivo. Não precisa: ver Discordâncias |
| 2 | Godot vegetação | dreadpon/godot_spatial_gardener | MIT | 2025-03-05 | 1326 | 92 MB | Pintar plantas e objetos em superfície 3D, com MultiMesh | Passa no crivo. Ferramenta de pincel, não de script |
| 3 | Godot grama | 2Retr0/GodotGrass | MIT | 2024-08-16 | 712 | 25 MB | Grama por lâmina com GPU, estilo "Ghost of Tsushima" | Passa no crivo, mas é realista e pesado; destoa de MU 97d. Parado desde 2024 |
| 4 | Textura (tudo) | RodZill4/material-maker | MIT | 2026-12-05 | 6399 | **858 MB** | Programa de texturas procedurais feito em Godot: tornar repetível, normal a partir de altura, exportação por linha de comando | Passa na licença e origem, **reprovado no tamanho** (acima de 200 MB): só serviria pelo binário de lançamento, que é download de programa (pede o sim do Diretor) |
| 5 | Textura (sombra) | Unity-Technologies/DeLightingTool | MIT | 2020-05-04 | 542 | 95 MB | Tirar sombra pintada usando mapas de oclusão e normal; shader de Unity | Passa no crivo, mas é de Unity, parado desde 2020: só serve como ideia do algoritmo (dividir a cor pelo brilho esperado da normal) |
| 6 | Textura (repetível) | rtmigo/img2texture | MIT | 2023-10-07 | 112 | 2 MB | Linha de comando que torna imagem sem emenda por sobreposição | Reprovado na origem (menos de 200 estrelas, um autor). Trivial de refazer |
| 7 | Textura (normal) | cobanov/depth2normal | MIT | 2026-11-06 | 116 | n/d | Python (NumPy, SciPy, Pillow): mapa de profundidade para normal | Reprovado na origem (116 estrelas). Trivial de refazer |
| 8 | Textura (síntese) | EmbarkStudios/texture-synthesis | Apache-2.0 | 2023-01-22 | 1818 | 3 MB | Síntese de textura por exemplo, em Rust | Arquivado; exigiria compilar Rust. Reprovado pelo "abandonado" |
| 9 | Atlas | wo1fsea/PyTexturePacker | MIT | 2024-07-05 | 140 | 0,2 MB | Montar atlas em Python (MaxRects) | Reprovado na origem. Godot não pede atlas para modelo 3D; são 60 linhas se um dia precisar |
| 10 | Godot fogo e fumaça | kai777123/godot-4-free-fire-vfx e ...free-smoke-vfx | MIT | 2026-12-05 | 0 | 6 MB / 2 MB | Fogueira e fumaça procedurais, sem textura | Reprovado na origem: 0 estrelas, repositório criado dias atrás |
| 11 | Godot água | taillight-games/godot-4-pixelated-water-shader | MIT | 2026-04-03 | 55 | 33 MB | Água pixelada para Godot 4 | Reprovado na origem; além disso, estilo pixel não é o nosso |
| 12 | Blender parede e telhado | alexderbin/sketch3d-blender-masonry | MIT | 2026-11-06 | 0 | 1,7 MB | "Alvenaria, telhado e calçamento em Python para Blender" | Reprovado na origem: 0 estrelas, recém-criado, sem histórico, cara de repositório promocional |

## Baixado para a quarentena

Nada. Condição do pedido: baixar só se a leitura do código fosse necessária para o parecer, e só o que passasse em todo o crivo. Os que passam (1, 2, 3, 5) eu consigo avaliar pelo README e pelo que fazem; nenhum resolve um problema nosso a ponto de pedir leitura do código. `Research/GitHub/` não foi criada.

## Reprovados no crivo e por quê

- Origem (menos de 200 estrelas ou sem histórico): img2texture, depth2normal, PyTexturePacker, os dois de fogo e fumaça (kai777123), a água pixelada (taillight-games), água 3D de paddy-exe (47 estrelas, parada desde 2022), Yamms (48), MultiMesh Scatter de arcaneenergy (91, arquivado) e de mournguard (0), mesh merge de rikh42 (9), Merging Meshes de EmberNoGlow (CC0, 32), godot-landscaper (76), todos os "geradores de prédio/alvenaria para Blender" de 0 estrela.
- Tamanho: Material Maker (858 MB).
- Arquivado ou parado por obsolescência: texture-synthesis (arquivado), godot-lod (Godot 3.2, 2020), DecalCo (Godot 3, 2021; o Godot 4 já tem o nó `Decal` nativo).
- Licença: jrassa/godot-shaders (GitHub não detecta licença: `NOASSERTION`), amb/blender-texture-tools (sem licença: "todos os direitos reservados"), malidos/grass-shader-example (sem arquivo de licença; busca dizia CC0, o repositório não tem), Kimbatt/cc0-textures (sem licença no repositório, só torrents). Add-ons de Blender de loja (Trowel, Roof Tiles Generator, Procedural Stone Wall Generator e semelhantes) são pagos ou GPL: fora.
- Conteúdo de jogo comercial: nenhum candidato encontrado nessa situação.
- Fora do GitHub (só para constar, não passa pelo crivo do batedor): trechos do godotshaders.com (água, fogo, grama) dizem "MIT" ou "CC0" na página, sem arquivo de licença num repositório; a licença é a "etiqueta da página", que o crivo não aceita para baixar. Servem como leitura de ideia.

## Necessidade 4: arte CC0 (só lista; nada baixado; usar pede o sim do Diretor)

A regra do projeto é arte 100% própria; qualquer item abaixo é decisão nova do Diretor.

| Fonte | Licença | Conteúdo | Como conferi |
|---|---|---|---|
| Kenney, Fantasy Town Kit (kenney.nl/assets/fantasy-town-kit) | CC0 (lida na página) | 160 peças, etiquetadas medieval, muro, cidade, prédio; a página não lista barris nem caixotes, formato não informado | Página aberta por mim |
| Poly Haven, texturas de pedra e tábua (ex.: stone_wall, stone_wall_02, rustic_stone_wall, raw_plank_wall) | CC0 (FAQ do site, via busca; não abri a página de licença) | Texturas PBR de fotografia, 8K ou mais, sem emenda | Só pela busca |
| ambientCG | CC0 1.0 (a página aponta para docs.ambientcg.com/license, não lida) | Categorias Bricks, Rocks, Paving Stones, Planks, Wood Floor | Página aberta, texto da licença não visto |
| OpenGameArt, Daniel Andersson "Medieval Props Pack 1/2" e "Medieval Containers"; mabaci "Crates Chests Coins and Barrels" | CC0 segundo a busca | Barris, caixotes, móveis de vila, estilo baixo-poli | **Não conferido por mim**: o site devolveu 403 |

Aviso: a pasta de texturas já em uso (recortes de modelos prontos) tem origem própria; esta lista não mexe nela.

## Como usar (para os poucos que passam)

Nenhum recomendado para integração. Se o Diretor quiser mesmo assim:

- **ProtonScatter (1)**: Game Director + arquiteto. O arquiteto decide se entra como dependência de editor (é só GDScript em `addons/`, não toca no C#). O Director só o usaria para ensaiar o espalhamento no editor; o que vai para o JSON continua sendo posição fixa. Não resolve o cenário gerado por script.
- **Spatial Gardener (2)**: mesma lógica; só se alguém for pintar vegetação à mão no editor.
- **DeLightingTool (5)**: agente 3D, só leitura da ideia para escrever o nosso passo "tirar sombra". Não rodar, não importar.
- **Material Maker (4)**: agente 3D, como programa externo para preparar textura; exige baixar o executável oficial (o Diretor aprova; não é código nosso, não entra no projeto).

## Precisa do sim do Diretor

- Qualquer item da lista de arte CC0 (muda a regra de arte própria; hoje só a folha CC0 da copa, decisão #150, é exceção).
- Baixar o Material Maker (programa externo, 858 MB de repositório; o lançamento compilado é outro download a ser estimado).
- Adotar ProtonScatter ou Spatial Gardener (dependência nova do cliente, decisão de arquitetura, categoria A pela regra do projeto).
- Nada foi usado, então nada para registrar em `Documentation/TERCEIROS.md`.

## Riscos

- Complementos de editor do Godot quebram em versões novas (o projeto está no 4.7.2; nenhum README confirma suporte a 4.7; ProtonScatter foi atualizado em setembro de 2026, o mais recente dos bons, mas não testado por mim).
- Repositórios novos com 0 estrela e descrição de "gerador pronto" são o padrão de isca (marketing, código copiado ou sem teste): foi por isso que o crivo de origem os barrou.
- Add-ons do Blender que usam `bpy` costumam ser GPL; trazer código deles para os nossos scripts contaminaria a licença do que fazemos. Outra razão para escrever em casa.
- Licenças aqui são "detectadas pelo GitHub"; não li nenhum `LICENSE` por não ter clonado.

## Discordâncias e alternativas

A resposta honesta é **fazer em casa**, necessidade por necessidade:

1. **Textura**: tornar repetível (deslocar meia imagem e misturar a emenda com máscara, ou o mesmo em tela cheia por FFT), normal a partir de cor/altura (filtro Sobel com `np.roll`, repetível de graça), tirar sombra (dividir por versão desfocada da luminância, o "high-pass" clássico) e atlas: cada um é 30 a 80 linhas de Python com NumPy e Pillow, rodando fora do Blender, sem licença e sem dependência. Nenhum repositório avaliado faz isso muito melhor do que isso, e os que fazem (Material Maker) são programas gráficos.
2. **Blender por script**: não existe, com licença permissiva e origem confiável, gerador de parede de pedra, telhado ou tábua. O que há no GitHub é de 0 estrela ou de loja. Parede e telhado feitos com `bmesh` (fileiras de blocos com variação, telhas em fileiras sobrepostas, tábuas com folga) são trabalho de um agente 3D por script; o projeto já faz isso.
3. **Godot**: o Godot 4.7 já traz o que pedimos como peça nativa: nó `Decal`, `MultiMeshInstance3D`, `VisibilityRange` e geração de LOD automática na importação de malha, além de `GPUParticles3D` e shader próprio. Como a cena é montada por script a partir de JSON, a junção de repetidos em MultiMesh é uma função de uns 40 a 60 linhas no carregador de cena (agrupar por malha e material, um `MultiMesh` por grupo). Fogo e água estilizados estilo MU são shaders curtos; o melhor material de partida são os trechos MIT do godotshaders.com, lidos como ideia, não copiados sem registro. Se o Director quiser pintar à mão no editor, ProtonScatter é a melhor opção, mas isso muda o fluxo (cena de editor em vez de JSON) e não vale por si só.
4. **Arte CC0**: só entra se o Diretor abrir exceção. As melhores fontes para texturas (Poly Haven, ambientCG) são CC0 reais e confiáveis, e mais seguras que modelos de OpenGameArt, que variam de qualidade e não pude conferir.

Sugestão de próximo passo, se o Diretor concordar: pedir ao agente 3D um módulo de textura em Python (`Tools/`), com três funções (repetível, normal, tirar sombra), e ao Game Director o agrupamento em MultiMesh no carregador de cena.

---

## Segundo pedido: texturas CC0

Autorização do Diretor (2026-12-06, decisão #165): baixar e usar arte sem restrição de uso. Quarentena: `Research/CC0/<fonte>/<nome>/` (ignorada pelo git, linha `/Research/CC0/` do `.gitignore`).

### Licença lida antes de baixar

- Poly Haven: https://polyhaven.com/license. CC0, uso comercial e redistribuição permitidos, atribuição não obrigatória. As restrições da página valem só para logotipos, renders de exemplo e texto do site (não para os arquivos de textura e modelo) e para raspagem em massa (não fiz; usei a API pública e baixei só os arquivos escolhidos).
- ambientCG: https://docs.ambientcg.com/license/. CC0 1.0 Universal, sem condições, atribuição não obrigatória. A página do arquivo (https://ambientcg.com/view?id=Metal046B) não repete "CC0" ao lado do download: traz a frase do site "todos os assets em CC0" com o link para a licença acima, e não nomeia autor.
- Cada página de textura do Poly Haven foi aberta e mostra "CC0" e o autor (tabela abaixo). Todos os arquivos JPG do Poly Haven tiveram o md5 conferido contra o da API. Nada foi executado nem aberto no Blender ou no Godot.

### Baixado (10 conjuntos, 1K, JPG; normal no padrão OpenGL; 22 MB no total)

| Pasta em `Research/CC0/` | Página do arquivo | Licença | Autor | Tamanho | Mapas | Uso |
|---|---|---|---|---|---|---|
| `polyhaven/medieval_blocks_03` | https://polyhaven.com/a/medieval_blocks_03 | CC0 | Rob Tuytel | 2,8 MB | color, normal_gl, roughness | Parede: blocos grandes escuros, juntas fechadas |
| `polyhaven/rustic_stone_wall` | https://polyhaven.com/a/rustic_stone_wall | CC0 | Dimitrios Savva | 2,7 MB | color, normal_gl, roughness | Parede: blocos grossos e irregulares, mais claros (tingir) |
| `polyhaven/monastery_stone_floor` | https://polyhaven.com/a/monastery_stone_floor | CC0 | Amal Kumar | 2,3 MB | color, normal_gl, roughness | Piso: lajes grandes e irregulares, escuras |
| `polyhaven/grey_stone_path` | https://polyhaven.com/a/grey_stone_path | CC0 | Amal Kumar | 2,4 MB | color, normal_gl, roughness | Piso: lajes irregulares cinza |
| `polyhaven/roof_slates_03` | https://polyhaven.com/a/roof_slates_03 | CC0 | Rob Tuytel | 1,5 MB | color, normal_gl, roughness | Telhado: ardósia em fileiras limpas |
| `polyhaven/red_slate_roof_tiles_01` | https://polyhaven.com/a/red_slate_roof_tiles_01 | CC0 | Rob Tuytel | 1,3 MB | color, normal_gl, roughness | Telhado: telha chata, já com musgo verde |
| `polyhaven/dark_wooden_planks` | https://polyhaven.com/a/dark_wooden_planks | CC0 | Amal Kumar | 2,0 MB | color, normal_gl, roughness | Tábuas largas, escuras e gastas |
| `polyhaven/dark_planks` | https://polyhaven.com/a/dark_planks | CC0 | Rob Tuytel | 0,9 MB | color, normal_gl, roughness | Tábuas grossas sobrepostas, escuras |
| `ambientcg/Metal046B` | https://ambientcg.com/view?id=Metal046B | CC0 1.0 | não informado | 5,6 MB | color, normalGL, roughness (mais metalness, displacement e normalDX, que não são pedidos) | Ferro escuro, sujo e gasto |
| `polyhaven/grey_plaster_03` | https://polyhaven.com/a/grey_plaster_03 | CC0 | Rob Tuytel | 1,4 MB | color, normal_gl, roughness | Reboco liso e gasto |

Cada pasta tem `ORIGEM.txt` (endereço, licença, data, tamanho, autor). No pacote do ambientCG removi `.blend`, `.usdc`, `.tres` e `.mtlx` (não usar); ficaram só as imagens.

### Como escolhi entre as opções

Todas são **fotografia** de superfície, não pintura: nenhuma das fontes tem textura pintada à mão no estilo do jogo, então o estilo (cor chapada, tingir de verde, achatar o ruído) é trabalho do agente 3D. Entre duas opções, preferi a de desenho mais graúdo e menos ruído fino:
- Parede: `medieval_blocks_03` e `rustic_stone_wall` (blocos grandes) em vez de `castle_brick_01` e `mossy_stone_wall` (tijolo pequeno, muito ruído). **Nenhuma das duas escolhidas tem musgo**; se a equipe quiser musgo, a alternativa é `mossy_stone_wall` ou `castle_brick_01`, que não baixei por serem mais finas.
- Piso: `monastery_stone_floor` e `grey_stone_path` (lajes grandes) em vez de `patterned_cobblestone` e `square_cobblestone` (paralelepípedo miúdo). `large_grey_tiles` é mais limpo mas regular demais para "lajes irregulares".
- Telhado: `roof_slates_03` (fileiras limpas) em vez de `roof_slates_02` (placas miúdas e ruidosas); `red_slate_roof_tiles_01` é amarelo-esverdeado, vai bem com o verde envelhecido, mas tem manchas de musgo finas.
- Madeira: `dark_wooden_planks` e `dark_planks` pelo desenho grosso.
- Ferro: `Metal046B`. Alternativas descartadas por serem muito claras ou brilhantes: `Metal053B`, `Metal041B`, `Metal063`; `Rust009` é ferrugem alaranjada chapada.
- Reboco: `grey_plaster_03` (liso, poucas marcas) em vez de `worn_plaster_wall` (manchas de tinta soltando).

### Modelos (só lista; nada baixado; decisão depois de ver os móveis da equipe)

Todos de **Poly Haven, CC0** (licença lida em https://polyhaven.com/license; a página de cada modelo não foi aberta). Estilo de todos: **foto realista** (escaneamento ou modelagem PBR com textura fotográfica, de médio a alto poli), nada estilizado. Tamanho = pacote glTF 1K (modelo mais texturas), pela API pública.

| Modelo | Endereço | Tamanho | Estilo |
|---|---|---|---|
| Wine Barrel 01 (James Ray Cock) | https://polyhaven.com/a/wine_barrel_01 | 0,9 MB | Barril de vinho, realista |
| Barrel 01 (Jorge Camacho) | https://polyhaven.com/a/Barrel_01 | 0,7 MB | Barril industrial, realista; o mais leve |
| Wooden Barrels 01 | https://polyhaven.com/a/wooden_barrels_01 | 7,5 MB | Conjunto de barris, realista |
| Wooden Crate 01 e 02 | https://polyhaven.com/a/wooden_crate_01 e https://polyhaven.com/a/wooden_crate_02 | 2,3 / 2,2 MB | Caixote de ripas, realista |
| Wooden Table 02 (Fran Calvente) | https://polyhaven.com/a/WoodenTable_02 | 0,5 MB | Mesa de madeira, realista, leve |
| Round Wooden Table 01 | https://polyhaven.com/a/round_wooden_table_01 | 0,6 MB | Mesa redonda, realista |
| Wooden Stool 02 | https://polyhaven.com/a/wooden_stool_02 | 2,7 MB | Banco, realista |
| Ceramic Pot | https://polyhaven.com/a/ceramic_pot | 1,6 MB | Pote de cerâmica, realista |
| Jug 01 | https://polyhaven.com/a/jug_01 | 1,2 MB | Jarro, realista |
| Planter Pot Clay | https://polyhaven.com/a/planter_pot_clay | 1,8 MB | Vaso de barro, realista |
| Wicker Basket 01 | https://polyhaven.com/a/wicker_basket_01 | 2,7 MB | Cesto de vime, realista |
| Wooden Bucket 01 | https://polyhaven.com/a/wooden_bucket_01 | 2,3 MB | Balde de madeira, realista |
| Treasure Chest | https://polyhaven.com/a/treasure_chest | 5,5 MB | Baú, realista |
| Wooden Lantern 01 | https://polyhaven.com/a/wooden_lantern_01 | 3,8 MB | Lanterna, realista |
| Kenney, Fantasy Town Kit | https://kenney.nl/assets/fantasy-town-kit | não informado | **Estilizado, poucos polígonos**; CC0 lido na página; 160 peças de cidade medieval (muros, prédios); a página não confirma barris nem caixotes. Não baixado |

Não achei saco de grãos CC0 em Poly Haven. Para estilo parecido com o das peças da cidade, o Kenney é o que mais combina; os de Poly Haven pedem achatar a textura.

### Rascunho para `Documentation/TERCEIROS.md`

Marcar como "em quarentena, ainda não usado" até o agente 3D integrar.

```
| Textura medieval_blocks_03 | https://polyhaven.com/a/medieval_blocks_03 | Poly Haven, Rob Tuytel | CC0 | 1K cor, normal GL, rugosidade | Research/CC0/polyhaven/medieval_blocks_03 | parede de Lorencia |
| Textura rustic_stone_wall | https://polyhaven.com/a/rustic_stone_wall | Poly Haven, Dimitrios Savva | CC0 | 1K cor, normal GL, rugosidade | Research/CC0/polyhaven/rustic_stone_wall | parede de Lorencia |
| Textura monastery_stone_floor | https://polyhaven.com/a/monastery_stone_floor | Poly Haven, Amal Kumar | CC0 | idem | Research/CC0/polyhaven/monastery_stone_floor | piso de praça |
| Textura grey_stone_path | https://polyhaven.com/a/grey_stone_path | Poly Haven, Amal Kumar | CC0 | idem | Research/CC0/polyhaven/grey_stone_path | piso de praça |
| Textura roof_slates_03 | https://polyhaven.com/a/roof_slates_03 | Poly Haven, Rob Tuytel | CC0 | idem | Research/CC0/polyhaven/roof_slates_03 | telhado |
| Textura red_slate_roof_tiles_01 | https://polyhaven.com/a/red_slate_roof_tiles_01 | Poly Haven, Rob Tuytel | CC0 | idem | Research/CC0/polyhaven/red_slate_roof_tiles_01 | telhado |
| Textura dark_wooden_planks | https://polyhaven.com/a/dark_wooden_planks | Poly Haven, Amal Kumar | CC0 | idem | Research/CC0/polyhaven/dark_wooden_planks | tábuas |
| Textura dark_planks | https://polyhaven.com/a/dark_planks | Poly Haven, Rob Tuytel | CC0 | idem | Research/CC0/polyhaven/dark_planks | tábuas |
| Textura Metal046B | https://ambientcg.com/view?id=Metal046B | ambientCG | CC0 1.0 | 1K cor, normal GL, rugosidade (mais metalness, displacement) | Research/CC0/ambientcg/Metal046B | ferro |
| Textura grey_plaster_03 | https://polyhaven.com/a/grey_plaster_03 | Poly Haven, Rob Tuytel | CC0 | idem | Research/CC0/polyhaven/grey_plaster_03 | reboco |
```

Colunas conforme o formato atual do arquivo; ajustar se `TERCEIROS.md` usar outras. Data do download: 2026-12-06; commit não se aplica (arquivos de site, não repositório).

### Riscos e ressalvas

- Fotografia, não pintura: sem tratamento, as paredes vão parecer foto ao lado de peças estilizadas.
- ambientCG não nomeia autor na página e a palavra "CC0" fica na página de licença e no FAQ, não ao lado do botão de download; li as duas.
- Nenhum arquivo foi aberto no Blender ou Godot, e nada foi copiado para `Client/`, `Server/` ou `Tools/`.
