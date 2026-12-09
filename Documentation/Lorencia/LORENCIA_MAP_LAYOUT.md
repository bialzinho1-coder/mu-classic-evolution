# Lorencia — auditoria do mapa atual e planta proposta (Fases B e C)

> **Estado: PLANTA APROVADA** pelo Diretor em 2026-12-05 ([DEC-139](../Decisions/DEC-139_reconstrucao_3d_de_lorencia.md), alternativa A). A auditoria (seção 2) descreve o cenário que está no jogo hoje. Os conflitos da seção 6 **não** foram decididos. A pesquisa que sustenta a planta está em [`LORENCIA_REFERENCE_RESEARCH.md`](LORENCIA_REFERENCE_RESEARCH.md).

## 1. Coordenadas e escala

| Item | Valor | Onde está no código |
|---|---|---|
| Tamanho do mapa | 256 × 256 tiles | `MapCatalog.SizeOf` |
| 1 tile | 8 unidades lógicas = 0,96 m | `MapCatalog.UnitsPerTile`; 0,12 m por unidade no cliente |
| Lado do mapa | 246 m | — |
| Centro do tile | `tile × 8 + 4` unidades | `MapCatalog.FromTile` |
| Eixos | x cresce para leste; y cresce para o norte (o −Z do Godot) | Decisão #117 |
| Altura do chão | Plano, zero em todo o mapa | `lorencia_scene.py`; `Game.Map.cs` |
| Herói | 1,75 m de altura | Decisão #127 |

**Convenção das plantas:** tiles do jogo, norte (y maior) em cima. O guia oficial da Webzen chama de "portão sul" o de y baixo (a Amy fica em 127,86), a mesma convenção.

## 2. Auditoria do mapa atual (Fase B)

Fonte: `Tools/Blender/lorencia_scene.py`, os catálogos do servidor e a medição de `python Tools/Lorencia/auditar_mapa.py`.

### O que existe hoje

| Elemento | Como está | Coordenadas (tiles) |
|---|---|---|
| Cidade e zona segura | Retângulo murado de 78 × 59 tiles (75 × 57 m), chão único de calçamento | 95–172 × 89–147 |
| Muralha | 4,2 m de altura, 1,3 m de espessura, torres nos cantos, ameias | Em volta do retângulo |
| Portões | Quatro, com arco e duas torres, vão de 9 m | S (131,89) · N (131,148) · O (95,127) · L (173,125) |
| Praça | Círculo de 15,5 m de raio | Centro (135,127) |
| Fonte | Bacia de 3,4 m de raio (7 tiles de diâmetro) | (135,127) |
| Lampiões | Oito, em círculo, a 13,5 m do centro | Em volta da praça |
| Casas | 14, de 5 a 8 tiles de lado, todas do mesmo molde (caixa de reboco, telhado de duas águas, porta e duas janelas) | Lista em `dados/1_atual.json` |
| Caminhos | Quatro ruas calçadas dos portões à praça; quatro estradas de terra para Devias, Noria, Dungeon e o sul | Idem |
| Área de nascimento | Retângulo | 133–151 × 118–135; ponto (142,126) |
| NPCs | Hanzo (116,141) · Lumen (123,135) · Pasi (118,113) · Guardiões do Baú (146,110) e (147,145) · Treinador (128,120) · Marlon (138,131) · Guarda do Caos (150,120) | `ShopCatalog` |
| Guardas | Cinco | (131,88) · (173,125) · (94,125) · (94,130) · (131,148) |
| Saídas | Devias, Noria, Dungeon (fechada) | 5–6 × 38–41 · 213–217 × 246–247 · 121–123 × 232–233 |
| Campo | 280 árvores, 85 pedras, 110 lápides, 26 árvores secas, cripta, montanhas de borda | Áreas de monstros de `MonsterCatalog` |

### Medidas

| Medida | Valor |
|---|---|
| Arquivo do cenário (`lorencia.glb`) | 2,90 MB |
| Triângulos (mapa inteiro) | 51.396 |
| Objetos e materiais | 24 e 24 (um objeto por material) |
| Objetos com colisão | 7 (grama, pedra, pedra escura, reboco, madeira, tronco, rocha) |
| Grade de paredes do servidor | 6.546 células bloqueadas de 262.144 (2,5%); na cidade, 858 de 18.408 (4,7%) |
| NPCs, guardas e saídas em célula livre | Todos os 16 |

### Problemas encontrados

| # | Problema | Evidência | Gravidade |
|---|---|---|---|
| B-1 | **A cidade não tem a forma da original.** A muralha atual fica cerca de 16 tiles além do anel real a oeste, sul e leste. | Planta 2 contra planta 1 | Alta para o objetivo deste projeto |
| B-2 | **As 14 casas não correspondem a nada do original.** O interior real tem cinco construções grandes e cinco peças pequenas. As "casas" do Hanzo e da Pasi caem fora do anel real. | Idem | Alta |
| B-3 | **A fonte está no lugar e no tamanho errados.** Hoje: 7 tiles de diâmetro em (135,127). No original: objeto de 4 × 4 tiles em 139–142 × 126–129. | Idem | Média |
| B-4 | **A grade de paredes do servidor não enxerga as casas.** De 144 células sob uma casa, só 4 (a porta) estão marcadas. Vale para as 14. | `auditar_mapa.py`. Causa e efeito em [`LORENCIA_3D_PIPELINE.md`](LORENCIA_3D_PIPELINE.md#6-a-grade-de-paredes-do-servidor) | Média. Não conferido ao vivo |
| B-5 | Lampiões, torres de canto, ameias, árvores e caixotes dentro da cidade, e a cerca de ferro do cemitério, não têm fonte. | Pesquisa, seção 5 | Baixa |
| B-6 | A "estrada do sul" termina em (196,34), onde o clássico não tem saída. | Pesquisa | Baixa |
| B-7 | Faltam os mercadores de fora dos portões (Amy, Harold, Martin). | Já era pendência da decisão #118 | Fora desta etapa |
| B-8 | Tudo é geometria simples feita por código: caixas, cilindros e esferas. | `lorencia_scene.py` | É o motivo do projeto |

**O que está certo:** o tamanho do mapa, a posição dos NPCs, dos guardas, das saídas e da área de nascimento (todas iguais às do original), as quatro entradas, as montanhas de borda e a distribuição dos campos de monstros.

## 3. As três representações do mesmo mapa (Fase C)

Seu texto dizia "três representações do mesmo mapa" e a lista chegou cortada. Interpretei assim; se eram outras, me diga.

| # | Representação | Cidade | Mapa inteiro |
|---|---|---|---|
| 1 | **Atual:** o que está no jogo hoje, com as paredes que o servidor usa | [`plantas/1_atual_cidade.png`](plantas/1_atual_cidade.png) | [`plantas/1_atual_mapa.png`](plantas/1_atual_mapa.png) |
| 2 | **Original:** o que as fontes confirmam | [`plantas/2_original_cidade.png`](plantas/2_original_cidade.png) | [`plantas/2_original_mapa.png`](plantas/2_original_mapa.png) |
| 3 | **Proposta:** a cidade na geometria do original, com os assets a modelar | [`plantas/3_proposta_cidade.png`](plantas/3_proposta_cidade.png) | [`plantas/3_proposta_mapa.png`](plantas/3_proposta_mapa.png) |

As plantas são desenhadas por `python Tools/Lorencia/gerar_plantas.py` a partir dos arquivos de `dados/`. A grade do original é lida na hora da pasta `Research/OpenMU` (que não faz parte do nosso repositório) e não é copiada.

## 4. A planta proposta, elemento por elemento

"Confirmado" quer dizer que **a posição do obstáculo** vem da grade do original. O que cada obstáculo **é** fica marcado à parte.

### Estrutura da cidade

| Elemento | Tiles | Medida | Posição | O que é |
|---|---|---|---|---|
| Interior caminhável | 113–153 × 108–148 | 41 × 41 tiles (39 × 39 m) | Confirmado | — |
| Anel em volta | Oeste x 111–112 · leste x 154–156 · sul y 105–107 · norte y 149–150 | 2 a 3 tiles de espessura | Confirmado | Muralha: interpretação (três guias dizem "cidade murada") |
| Portões | Sul e norte em x 132–135; oeste e leste em y 126–129 | 4 tiles de vão (3,8 m) | Confirmado | Arco ou torres: hipótese |
| Corredores de entrada | Sul y 89–104 · norte y 151–166 · oeste x 96–110 · leste x 157–172 | 4 tiles de largura, 15 a 16 de comprimento | Confirmado | **Ponte de pedra com parapeito** (decisão #141, escolha do projeto). Há uma fileira de obstáculo de cada lado |
| Em volta da cidade | Mancha arredondada, de x 96 a 172 e de y 90 a 166 | 12 a 16 tiles de largura | Confirmado | **Fosso com água** (decisão #141, escolha do projeto; o original não foi confirmado por fonte) |

### Construções e peças

| ID | Nome proposto | Tiles | Medida | NPC | O que é |
|---|---|---|---|---|---|
| E1 | Ferraria do Hanzo | 113–124 × 139–148 | 12 × 10 | Hanzo (116,141), encostado | Interpretação |
| E2 | Bar da Lumen | 120–130 × 117–139 | 11 × 23 | Lumen (123,135), **dentro**, atrás de um balcão | Interpretação. É um recinto com interior caminhável, não um bloco fechado |
| E3 | Loja da Pasi | 113–121 × 108–115 | 9 × 8 | Pasi (118,113), encostada | Interpretação |
| E4 | Casa do baú sul, com pátio murado | Casa 137–145 × 108–115; muro 146–153 × 116–117 | 9 × 8 mais o pátio | Guardião (146,110), no pátio | Interpretação |
| E5 | Casa do baú norte, com pátio | 138–153 × 139–148 | 16 × 10 | Guardião (147,145), no pátio | Interpretação |
| F1 | Fonte central | 139–142 × 126–129 | 4 × 4 (3,8 m) | — | Fonte: interpretação. Confirmada só em Season 21; no clássico é hipótese |
| O1 | Duas peças ladeando a rua leste | 145–150 × 124–125 e 145–150 × 130–131 | 6 × 2 cada | — | Bancos ou bancas: hipótese |
| O2 | Duas peças pequenas | 135–136 × 121–123 e 135–136 × 132–134 | 2 × 3 cada | — | Postes ou estátuas: hipótese |
| O3 | Peça diante do bar | 126–129 × 125–130 | 4 × 6 | — | Hipótese |

As caixas da planta 3 são **caixas envolventes**. A forma exata de cada construção segue os volumes escuros da própria planta.

### O que não muda

Hanzo, Lumen, Pasi, os dois Guardiões do Baú, os cinco guardas, as três saídas, a área de nascimento, o tamanho do mapa, as áreas de monstros e os monstros. São dados do servidor e já estão na posição do original.

> **Nota da #189 (2026-12-09):** na promoção da cidade nova o Diretor mudou dois desses pontos: o ponto de nascimento foi de (142,126) para (144,127), na mesma área de chegada, e o 5º guarda foi de (131,148) para (130,167), na ponta de fora da ponte norte. Os monstros nascem nas mesmas áreas, mas 209 de 290 em outro lugar, porque a grade mudou.

## 5. Atual contra proposta

| Item | Atual | Proposta |
|---|---|---|
| Cidade | Retângulo de 78 × 59 tiles | Núcleo de 46 × 46 tiles (anel incluso) |
| Entradas | Portões largos na borda do retângulo | Portões de 4 tiles e corredores de 15 a 16 tiles |
| Em volta | Campo aberto encostado na muralha | Faixa de 12 a 16 tiles em volta: fosso com água (decisão #141) |
| Construções | 14 casas iguais | 5 construções diferentes, cada uma com a sua função |
| Fonte | 7 tiles, em (135,127) | 4 tiles, em 139–142 × 126–129 |
| Peças urbanas | 8 lampiões, 7 grupos de caixotes, 7 árvores | 5 peças nas posições do original; o resto só com a sua aprovação |
| NPCs do original | Na posição certa, ao lado de casas inventadas | Na mesma posição, agora ao lado da construção certa |
| Zona segura do servidor | Retângulo 95–172 × 89–147 | **Não muda nesta proposta** (ver conflito C-3). Mudou depois, na #189: o interior da muralha (111–156 × 105–150) e as quatro pontes |

## 6. Conflitos que a planta cria e que dependem de você

Nenhum deles foi alterado. São coordenadas ou regras de jogo, e você disse para não mexer nelas sem autorização.

> **Nota da #189 (2026-12-09): os cinco conflitos foram resolvidos na promoção.** C-1: nascimento em (144,127), "Sim". C-2: Treinador mantido em (128,120), "Pode manter". C-3: zona segura no desenho da cidade nova (interior da muralha 111–156 × 105–150 e as quatro pontes inteiras), "Sim pode seguir"; o retângulo 95–172 × 89–147 deixou de valer. C-4: o servidor usa a grade da cena nova. C-5: faz parte da DEC-139. Junto, o 5º guarda foi para (130,167), "Sim". Detalhes em [`Reports/2026-12-09_lorencia_promocao/PREPARACAO.md`](../Reports/2026-12-09_lorencia_promocao/PREPARACAO.md), seção 11. A tabela abaixo é a da proposta, mantida para registro.

| # | Conflito | Por quê | Opções |
|---|---|---|---|
| C-1 | O **ponto de nascimento** (142,126) cai dentro da fonte proposta | A fonte do original ocupa 139–142 × 126–129 | Mover o ponto para um tile livre da mesma área, por exemplo (143,130); ou sortear um tile livre da área, como no original |
| C-2 | O **Treinador** (128,120), NPC próprio do projeto, cai dentro da parede do bar | A posição foi escolhida no cenário provisório | Mover para (122,110), onde ele fica no Season 6 segundo o OpenMU; ou outro tile livre |
| C-3 | A **zona segura** do servidor é um retângulo; a do original tem a forma da cidade mais os corredores, e o corredor norte é seguro até y 166 | Decisão #118 | Manter o retângulo (nada muda) ou adotar a forma do original. É regra de jogo: decisão à parte |
| C-4 | A **grade de paredes** do servidor teria de ser gerada de novo | O cenário muda as colisões | Procedimento com comparação, no [pipeline](LORENCIA_3D_PIPELINE.md#6-a-grade-de-paredes-do-servidor). Só na promoção do cenário novo |
| C-5 | A planta mexe no que as decisões #118 e #119 aprovaram como cenário de Lorencia | A cidade atual foi aprovada como provisória "fiel ao original"; a pesquisa mostra que a cidade não é fiel | Faz parte da DEC-139 |

## 7. Fora desta etapa

Fica como está até a cidade ser aprovada: árvores e pedras do campo, o cemitério e a cripta, as montanhas de borda, as estradas. A pesquisa aponta três coisas do campo para uma etapa futura: a barreira longa a leste (x 180–196, y 165–232), a estrutura grande em volta da entrada do Dungeon (x 112–130, y 225–243) e uma pequena área segura isolada (x 75–81, y 146–157), de natureza desconhecida.
