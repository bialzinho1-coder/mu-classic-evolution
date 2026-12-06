# Conceitos aprovados de Lorencia

Aqui ficam as imagens de conceito **aprovadas pelo Diretor**, uma pasta por peça. Os pedidos de arte estão em [`../LORENCIA_CONCEPT_BRIEFS.md`](../LORENCIA_CONCEPT_BRIEFS.md); o padrão, em [`../../Workflows/PIPELINE_DE_ARTE.md`](../../Workflows/PIPELINE_DE_ARTE.md).

| Pasta | Peça | Imagem | Modelo | Situação |
|---|---|---|---|---|
| `lor_loja_pasi/` | P1, loja da Pasi | `conceito_01.png` (2026-12-05) | `lor_loja_pasi.glb`, 9.999 triângulos (eram 16.450; #155); colisão em `lor_loja_pasi.colisao.json` | Virada e encostada na muralha (#147); fotos `no_jogo_03_virada_perto` e `no_jogo_04_virada_longe` (as `01` e `02` são da posição errada). **Aprovada por você no passeio de teste (2026-12-05, decisão #149)**; falta conferir dentro do jogo. **Depois da aprovação (#155, você ainda não viu):** pátio nivelado, peça 0,37 m afundada e 0,3 tile ao norte, menos triângulos e colisão: fotos `no_jogo_05_patio_plano_10_mil`, `no_jogo_06_patio_plano_de_perto`, `no_jogo_07_colisao` e `no_jogo_08_colisao_de_cima`. O portão e o pátio do modelo não batem com a grade; você decidiu que a grade manda e a diferença fica aceita (DEC-156) |
| `lor_fonte/` | P2, fonte da praça | `conceito_01.png` (2026-12-05) | `lor_fonte.glb`, 8.000 triângulos (eram 11.476; #155); colisão em `lor_fonte.colisao.json`; água e jato em `lor_fonte.efeitos.json` | Água animada (#148): foto `no_jogo_03_agua_animada` (as `01` e `02` são de antes). **Aprovada por você no passeio de teste (2026-12-05, decisão #149)**; falta conferir dentro do jogo. **Depois da aprovação (#155, você ainda não viu):** menos triângulos e colisão: fotos `no_jogo_04_8_mil_triangulos` e `no_jogo_05_colisao` |
| `lor_ponte/` | P3, ponte de entrada (substitui o trecho de parapeito e o piso do corredor) | `conceito_01.png` (2026-12-05) | `lor_ponte_modulo.glb` (módulo de meio vão, dois em fila por entrada), 5.554 triângulos; colisão dos parapeitos em `lor_ponte_modulo.colisao.json`; tochas em `lor_ponte_modulo.efeitos.json` | Dois módulos sem vãos e fogo animado (#148): fotos `no_jogo_05_dois_modulos_sem_vaos`, `no_jogo_06_fogo_das_tochas` e `no_jogo_07_ponte_sul` (as `01` a `04` são de versões anteriores). **Aprovada por você no passeio de teste (2026-12-05, decisão #149)**; falta conferir dentro do jogo. **Depois da aprovação (#155, você ainda não viu):** piso sem a lombada de 0,29 m e colisão: fotos `no_jogo_08_piso_plano` e `no_jogo_09_colisao`. Os postes da ponta ficam sobre tiles livres; você decidiu que a grade manda e a diferença fica aceita (DEC-156) |
| `lor_arvore_a/` | P4, árvore de folha larga (cerco em volta de todo o mapa, desde a #152) | `conceito_01.png` (2026-12-05) | `lor_arvore_a.glb`, 1.408 triângulos, 7,7 m; tronco livre até 5,0 m, copa pequena em placas com imagem de folha CC0 (#150) | 379 no mapa, base 40 cm no chão. Refeita a seu pedido (#152): fotos `no_jogo_07_cerco_de_longe` e `no_jogo_08_cerco_pela_camera_do_jogo` (as `04` a `06` são da copa cheia de antes; as `01` a `03`, da copa recusada). **Aprovada por você no passeio de teste (2026-12-05, decisão #154)**; falta conferir dentro do jogo. Colisão: cilindro de 0,4 m no tronco (#155): foto `no_jogo_09_colisao_no_tronco` |
| `lor_arvore_b/` | Pinheiro (solto pelo campo, desde a #152) | `conceito_01.png` (2026-12-05) | `lor_arvore_b.glb`, 1.376 triângulos, 7,5 m; raiz do modelo gerado, tronco fechado feito pela ferramenta com casca própria (#153), copa em placas com imagem de raminho CC0 (#150) | 170 no mapa, base 20 cm no chão. Tronco refeito (#153): fotos `no_jogo_07_tronco_refeito_de_perto`, `no_jogo_08_tronco_refeito_pela_camera_do_jogo` e `no_jogo_09_tronco_refeito_de_longe` (as `05` e `06` mostram o tronco aberto que você recusou; as `03` e `04` são de antes; as `01` e `02`, da copa recusada). **Aprovada por você no passeio de teste (2026-12-05, decisão #154)**; falta conferir dentro do jogo. Colisão: cilindro de 0,3 m no tronco (#155): foto `no_jogo_10_colisao_no_tronco` |
| `lor_arvore_seca/` | Árvore seca (área dos esqueletos) | `conceito_01.png` (2026-12-05) | `lor_arvore_seca.glb`, 2.880 triângulos, 4,5 m | 57 no mapa; raiz 30 cm dentro do chão (era 20; #152): foto `no_jogo_04_raiz_mais_funda`. **Aprovada por você no passeio de teste (2026-12-05, decisão #149)**, com a raiz a 20 cm; falta conferir dentro do jogo. Colisão: cilindro de 0,4 m no tronco (#155) |

**Dentro do jogo (decisão #157):** a pasta `dentro_do_jogo/` tem as fotos tiradas pela cena do jogo de verdade, com o HUD e os NPCs, com a chave de cenário ligada: `01_praca_e_fonte`, `02_loja_da_pasi`, `03_ponte_sul`, `04_pinheiros_do_campo`, `05_cerco_norte` e `06_entrou_no_patio_andando`; a `00_cenario_atual_mesma_praca` é a mesma praça no cenário atual, para comparar. Para ver andando: dois cliques em `JOGAR_LORENCIA_NOVA.bat`, na raiz do projeto.

**Lote da muralha (decisões #158 e #159):** os pedidos estão em `../LORENCIA_CONCEPT_BRIEFS.md`, seção "Lote 3a". O Diretor mandou seis imagens em 2026-12-05 e pediu para a equipe gerar e escolher o que encaixa melhor. Foram gerados cinco modelos; entraram três.

| Pasta | Arquivo | O que é |
|---|---|---|
| `lor_muralha_4/` | `conceito_01.png` | **Usada.** Trecho reto na mesma pedra das outras peças, com hera |
| `lor_muralha_4/` | `nao_usada_bandeira_e_tocha.png` | Gerada e não usada: a pedra saiu em outro acabamento e a bandeira se repetiria 16 vezes |
| `lor_muralha_4/` | `modelo_quatro_vistas.jpg`, `no_jogo_01_por_dentro_da_muralha_sul.jpg` | O modelo sozinho e dentro do jogo |
| `lor_muralha_canto/` | `conceito_01.png` | **Usada.** Canto quadrado com braseiro no topo |
| `lor_muralha_canto/` | `modelo_quatro_vistas.jpg`, `no_jogo_01_canto_sudoeste.jpg` | O modelo sozinho e dentro do jogo, ao lado da loja da Pasi |
| `lor_portao/` | `conceito_01.png` e `conceito_01_frente.png` | **Usada.** Portão inteiro, duas torres ligadas por um arco com ameias (duas vistas; o modelo saiu da vista de três quartos) |
| `lor_portao/` | `nao_usada_torre_sozinha.png` | Gerada e não usada: o modelo saiu quadrado, não com 1 × 4 tiles |
| `lor_portao/` | `modelo_quatro_vistas.jpg`, `no_jogo_01` a `no_jogo_05` | O modelo sozinho; chegando pela ponte sul, o herói no vão, os portões oeste e leste por dentro, e o herói depois de atravessar andando |

Em `dentro_do_jogo/`: `07`, `08` e `09` são a muralha ainda em volumes simples (#158); `10_anel_da_muralha_de_cima` é o anel inteiro em arte nova, visto de cima (#159). O portão entra no jogo com 70% da altura da imagem (cerca de 6 m), para a câmera não entrar no topo da torre.

Regras:

- Única exceção à arte própria (decisão #150): imagens de folha com licença CC0, anotadas em `Tools/Lorencia/folhas_cc0/ORIGEM.md` e em `Client/Assets/Environment/Lorencia/Props/LICENCAS.md`.
- Só imagem feita a partir de texto. Nenhuma captura ou arquivo do jogo. (As três árvores: confirmado por você em 2026-12-05, feitas da sua descrição.)
- Só o que o Diretor enviou como referência. Tentativa recusada não entra aqui.
- PNG, JPG ou WebP, com até 20 MB (limite de envio do Tripo).
- Uma nova versão aprovada da mesma peça é `conceito_02.png`; a anterior fica, para o histórico.
