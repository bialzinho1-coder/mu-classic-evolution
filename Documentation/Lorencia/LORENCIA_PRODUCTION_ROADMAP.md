# Lorencia — roteiro de produção (Fase F)

> **Estado: em andamento.** A planta foi aprovada em 2026-12-05 ([DEC-139](../Decisions/DEC-139_reconstrucao_3d_de_lorencia.md)); a etapa 0 está concluída. Este roteiro não substitui o [`ROADMAP.md`](../ROADMAP.md) do projeto: é o plano de uma frente, que só entra lá se você aprovar. Parte técnica em [`LORENCIA_3D_PIPELINE.md`](LORENCIA_3D_PIPELINE.md).

## 1. Onde estamos

Entregue para a sua avaliação, sem modelar nada e sem gastar créditos:

| Fase | Entrega | Documento |
|---|---|---|
| A | Pesquisa visual e técnica | [`LORENCIA_REFERENCE_RESEARCH.md`](LORENCIA_REFERENCE_RESEARCH.md) |
| B | Auditoria do mapa atual | [`LORENCIA_MAP_LAYOUT.md`](LORENCIA_MAP_LAYOUT.md), seção 2 |
| C | Planta e distribuição dos elementos | [`LORENCIA_MAP_LAYOUT.md`](LORENCIA_MAP_LAYOUT.md), seções 3 a 6, e as [plantas](plantas/) |
| D | Direção artística | [`LORENCIA_ART_DIRECTION.md`](LORENCIA_ART_DIRECTION.md) |
| E | Lista de assets e prompts do Tripo | [`LORENCIA_ASSET_CATALOG.md`](LORENCIA_ASSET_CATALOG.md) |
| F | Plano de produção e integração | Este documento e [`LORENCIA_3D_PIPELINE.md`](LORENCIA_3D_PIPELINE.md) |

### Etapa 1, primeira parte (2026-12-05, decisão #140)

Feito **fora do jogo**, porque o jogo estava aberto e o cliente não podia ser recompilado:

- A planta aprovada virou 189 volumes simples e uma cena de bloqueio, com colisão em caixas cheias.
- Fotos pela câmera do jogo, com um boneco de 1,75 m: [vista geral](bloqueio/bloqueio_vista_geral.jpg), [praça](bloqueio/bloqueio_praca.jpg), [portão sul](bloqueio/bloqueio_portao_sul.jpg), [corredor sul](bloqueio/bloqueio_corredor_sul.jpg), [loja da Pasi](bloqueio/bloqueio_loja_pasi.jpg), [ferraria](bloqueio/bloqueio_ferraria.jpg), [bar](bloqueio/bloqueio_bar.jpg), [pátio do baú sul](bloqueio/bloqueio_bau_sul.jpg). Para comparar, o cenário atual: [vista geral](bloqueio/atual_vista_geral.jpg), [praça](bloqueio/atual_praca.jpg).
- Linha de base de desempenho do cenário atual, no [pipeline](LORENCIA_3D_PIPELINE.md#7-metas-de-desempenho).

O que o bloqueio mostrou:

1. A cidade se lê como núcleo murado com quatro corredores. O corredor de 4 tiles comporta o herói com folga.
2. **A Pasi fica escondida da câmera** se o braço sul da loja tiver altura de parede. A câmera olha de sudeste: o que fica a sudeste de um NPC precisa ser baixo (balcão, mureta) ou a câmera precisa de transparência. O mesmo vale para a Lumen, dentro do recinto do bar. **Nem todo obstáculo da grade é parede alta.**
3. As peças pequenas, com 1,2 m, não escondem o herói.

Falta na etapa 1: a chave do cliente que troca o cenário, o passeio dentro do jogo (as duas coisas pedem o jogo fechado, para recompilar) e a folha de estilo.

### Etapa 2, primeiro lote do piloto (2026-12-05, decisão #144)

Você enviou seis imagens de conceito. Três viraram modelo no Tripo, foram ajustadas à medida da planta e fotografadas pela câmera do jogo, numa cena de teste **fora do jogo**:

| Peça | Imagem | No jogo | Triângulos |
|---|---|---|---|
| Loja da Pasi | [conceito](conceitos/lor_loja_pasi/conceito_01.png) | [perto](conceitos/lor_loja_pasi/no_jogo_01.jpg), [de longe](conceitos/lor_loja_pasi/no_jogo_02.jpg) | 18.786 |
| Fonte | [conceito](conceitos/lor_fonte/conceito_01.png) | [perto](conceitos/lor_fonte/no_jogo_01.jpg), [de longe](conceitos/lor_fonte/no_jogo_02.jpg) | 11.476 |
| Ponte | [conceito](conceitos/lor_ponte/conceito_01.png) | [perto](conceitos/lor_ponte/no_jogo_01.jpg), [de longe](conceitos/lor_ponte/no_jogo_02.jpg) | 5.588 |

O que o lote mostrou:

1. **O caminho funciona.** As três peças ficaram reconhecíveis em relação às imagens, com a grade de ferro, o portão e a estátua modelados de verdade. Cerca de um minuto por peça no Tripo.
2. **A minha dúvida sobre peça fina não se confirmou** na grade da loja. A dúvida sobre peça modular continua sem resposta: a imagem do parapeito veio como ponte inteira.
3. **A ponte é mais curta que o corredor** e foi esticada 41% para a foto. A definitiva pede uma imagem mais comprida, ou dois vãos.
4. **Fogo e água vieram como malha parada.** Viram luz, partícula e material próprio no ajuste.
5. **A planta da loja no modelo não bate com as células bloqueadas da grade.** A colisão segue a grade; a aparência precisa de ajuste, ou de um aceite seu. **Aceite dado em 2026-12-05 (DEC-156).**
6. **O custo em créditos não foi medido**: o conector do Tripo não informa o gasto.

Falta: a sua aprovação das três peças, a colisão e a limpeza delas. As três árvores foram geradas em seguida (abaixo).

### Etapa 2, segundo lote do piloto: as árvores (2026-12-05, decisão #145)

Você confirmou que as três imagens saíram de texto e disse onde cada árvore fica. As três viraram modelo e foram distribuídas pelo mapa inteiro, na cena de teste **fora do jogo**:

| Árvore | Onde fica (a sua regra) | Quantas | Imagem | No jogo | Triângulos |
|---|---|---|---|---|---|
| Pinheiro | Em volta de todo o mapa | 379 | [conceito](conceitos/lor_arvore_b/conceito_01.png) | [perto](conceitos/lor_arvore_b/no_jogo_01.jpg), [de longe](conceitos/lor_arvore_b/no_jogo_02.jpg) | 3.519 |
| Árvore seca | Onde nascem os esqueletos | 57 | [conceito](conceitos/lor_arvore_seca/conceito_01.png) | [perto](conceitos/lor_arvore_seca/no_jogo_01.jpg), [de longe](conceitos/lor_arvore_seca/no_jogo_02.jpg) | 2.880 |
| Folha larga | O resto do campo | 170 | [conceito](conceitos/lor_arvore_a/conceito_01.png) | [perto](conceitos/lor_arvore_a/no_jogo_01.jpg), [de longe](conceitos/lor_arvore_a/no_jogo_02.jpg), [cobrindo o herói](conceitos/lor_arvore_a/no_jogo_03_cobrindo_o_heroi.jpg) | 3.981 |

Como os lugares foram achados: a grade de terreno diz onde não se anda. A massa bloqueada que encosta na borda do mapa recebeu os pinheiros, em duas fileiras; cada obstáculo pequeno e solto (até 4 células) recebeu uma árvore, seca se está na área dos esqueletos, de folha larga se não está. **É hipótese**: a grade não diz o que há em cada célula. Os 92 obstáculos maiores ficaram sem peça.

O que o lote mostrou:

1. **A copa cobre o herói** quando ele passa a noroeste de um grupo de árvores. Reduzi as alturas (6,0, 7,5 e 4,5 m) e o problema diminuiu, mas continua. É a próxima escolha de jogo: árvore mais baixa, copa transparente na frente do herói, ou as duas.
2. **A árvore seca foi a melhor.** A folhagem das outras duas veio em placas inteiras e fica grossa de perto.
3. **Peso:** 228 a 398 mil primitivas por quadro no campo, acima do cenário atual. As árvores precisam de uma versão leve antes de entrar no jogo.

### Etapa 2, colisão e limpeza do piloto (2026-12-05, decisão #155)

As seis peças aprovadas ganharam colisão e passaram pela conferência, na cena de teste **fora do jogo**:

| Peça | Triângulos | Colisão | Bate com a grade? |
|---|---|---|---|
| Loja da Pasi | 9.999 (eram 16.450; teto próprio de 10 mil) | 5 caixas | **Não por inteiro**: portão, pátio e banca ([desenho](conceitos/colisao/lor_loja_pasi_colisao.png), [de cima](conceitos/lor_loja_pasi/no_jogo_08_colisao_de_cima.jpg)) |
| Fonte | 8.000 (eram 11.476) | 1 caixa | Sim ([foto](conceitos/lor_fonte/no_jogo_05_colisao.jpg)) |
| Ponte (dois módulos) | 11.108 | 2 caixas por módulo, nos parapeitos | Piso e parapeitos sim; os postes da ponta ficam sobre tiles livres ([desenho](conceitos/colisao/lor_ponte_modulo_colisao.png)) |
| Árvores (606) | 1.408, 1.376 e 2.880 | Um cilindro por tronco | Sim ([foto](conceitos/lor_arvore_b/no_jogo_10_colisao_no_tronco.jpg)) |

O piso da ponte perdeu a lombada e o pátio da loja ficou nivelado: o pé do herói não afunda mais. No passeio (`VER_LORENCIA_NOVA.bat`) o herói de teste para nas paredes e a tecla C mostra a colisão.

Você decidiu que a colisão segue sempre a grade original, também por dentro das peças ([DEC-156](../Decisions/DEC-156_lorencia_colisao_por_dentro_das_pecas.md)): as diferenças da loja e da ponte ficam aceitas. Falta levar o piloto para dentro do jogo.

### Etapa 1, segunda parte: a chave de cenário e o piloto dentro do jogo (2026-12-05, decisão #157)

A chave que escolhe entre o cenário atual e o novo existe. Com dois cliques em `JOGAR_LORENCIA_NOVA.bat` o jogo abre com a Lorencia nova: a planta do original em volumes simples e as seis peças do piloto. O `Jogar.bat` continua abrindo o cenário atual.

| Ponto | Cenário atual | Lorencia nova | Foto |
|---|---|---|---|
| Praça e fonte | 40 quadros por segundo | 40 | [foto](conceitos/dentro_do_jogo/01_praca_e_fonte.jpg) |
| Loja da Pasi | 42 | 40 | [foto](conceitos/dentro_do_jogo/02_loja_da_pasi.jpg) |
| Ponte sul | 40 | 41 | [foto](conceitos/dentro_do_jogo/03_ponte_sul.jpg) |
| Pinheiros do campo | 42 | 40 | [foto](conceitos/dentro_do_jogo/04_pinheiros_do_campo.jpg) |
| Cerco norte | 42 | 39 | [foto](conceitos/dentro_do_jogo/05_cerco_norte.jpg) |

Medido em modo offline, 1600 × 900, GTX 1650 Ti, sem o limite da tela, com o editor e o Blender abertos ao fundo. O cenário novo não pesou mais que o atual; a memória de vídeo subiu de 957 para 1.064 MB. O herói entra e sai do pátio da loja, atravessa a ponte e para na fonte e no fosso.

Falta: **você andar pela cidade dentro do jogo e aprovar** (é a trava desta etapa e a do piloto), e o teste online. Enquanto o cenário novo não for promovido (etapa 4), o servidor usa a grade de paredes do cenário atual: monstro pode atravessar a muralha nova, o herói nasce ao lado da fonte porque o ponto de nascimento cai dentro dela, e o minimapa de Lorencia fica liso. **Superado pela promoção (#189, 2026-12-09):** o servidor usa a grade da cidade nova, o nascimento foi para (144, 127) e a cidade nova é o padrão; o `Jogar.bat` abre a nova e a antiga só abre com `--lorencia-antiga`.

### Etapa 3, lote (a): pedidos de arte da muralha (2026-12-05, decisão #158)

Os pedidos de arte do trecho reto, do canto e da torre do portão estão escritos em `LORENCIA_CONCEPT_BRIEFS.md`, seção "Lote 3a", com as medidas da grade e um bloco de estilo novo, tirado das imagens aprovadas. Nada foi gerado. Próximo passo: você criar as três imagens no ChatGPT e mandar as aprovadas; depois, o seu "sim" para os modelos (45 a 135 créditos, referência).

Ponto para você olhar: com 4,8 m, a muralha esconde o herói que anda encostado nela pelo lado de dentro, no sul e no leste ([foto](conceitos/dentro_do_jogo/07_heroi_some_atras_da_muralha_sul.jpg)).

### Etapa 3, lote (a): o anel da muralha em arte nova (2026-12-05, decisão #159)

O anel da cidade deixou de ser bloco cinza: 16 trechos de muralha, 4 cantos com braseiro e 4 portões com arco e fogo aceso, a partir das imagens que você mandou. Dentro do jogo (modo offline, chave de cenário ligada) o herói atravessa andando o portão sul e o leste, e o anel custa de 1 a 3 quadros por segundo. A colisão é a mesma de antes, a da grade. Para ver: dois cliques em `JOGAR_LORENCIA_NOVA.bat`.

![O anel visto de cima](conceitos/dentro_do_jogo/10_anel_da_muralha_de_cima.jpg)

Pontos para você olhar ao andar: o portão está com 70% da altura da imagem; o topo das torres aparece na parte de baixo da tela quando a câmera passa por cima; o herói continua sumindo encostado na muralha sul e na leste pelo lado de dentro; as pontes oeste e leste ainda eram blocos cinza (resolvido no #161, abaixo).

### Etapa 3, lote (a), acerto: frestas fechadas e as quatro pontes (2026-12-05, decisão #161)

Você andou pela cidade e mostrou as aberturas nos encontros das peças. Agora cada trecho de muralha entra na torre do portão e no canto, um trecho entra no outro, e as quatro entradas têm ponte, que passa por baixo do arco do portão. Cada torre ganhou uma base de pedra que desce até o fosso. Dentro do jogo (modo offline) o herói atravessou andando as quatro pontes. A colisão é a mesma de antes, a da grade. Para ver: feche o jogo e dê dois cliques em `JOGAR_LORENCIA_NOVA.bat`.

![O portão sul com a ponte por baixo do arco](conceitos/dentro_do_jogo/12_portao_sul_ponte_por_baixo_do_arco.jpg)

Limites: os módulos de ponte foram esticados de 9% a 15% no comprimento; a base das torres e a margem do fosso (a faixa cinza entre a muralha e a água) são cor lisa, sem textura.

### Etapa 3, lote (a), acerto: a casa do mago encosta na muralha (2026-12-06, decisão #162)

Você abriu o jogo, confirmou os encontros da muralha e as pontes, e mostrou a cerca do portão da casa do mago parando antes da muralha. A cerca foi esticada até a muralha sul e a loja foi 0,25 tile para oeste. Você reabriu o jogo e confirmou: "Ficou boa".

### Etapa 3, lote (b): pedidos de arte das construções (2026-12-06, decisão #163)

Você escolheu as construções como a próxima frente. Os pedidos de arte da ferraria, do bar (em duas imagens: casa do balcão e pátio) e das duas casas do baú estão em `LORENCIA_CONCEPT_BRIEFS.md`, seção "Lote 3b". Cada peça tem a planta desenhada da grade em `conceitos/<peça>/planta.png`, para anexar ao pedido. Nada foi gerado. Próximo passo: você criar as cinco imagens no ChatGPT e mandar as aprovadas; depois, o seu "sim" para os modelos (75 a 225 créditos, referência).

### Etapa 3, lote (b): cenário em objetos separados; a cena do ferreiro remontada (2026-12-06, decisão #164)

Você mandou duas imagens e eu gerei cada uma como um modelo só, com parede, piso e objetos juntos. Você reprovou: parede em dobro com a muralha, e a segunda imagem, que eu tratei como casa do baú norte, era de objetos para a cena do ferreiro. Pela referência, 30 créditos gastos nisso. **A regra agora é sua: cada objeto é um modelo separado, encaixado no lugar; reaproveitar as peças e a pintura que já existem; parede se faz no Blender, não no Tripo; a criação passa pelo agente 3D.** O que ficou: o baú criado sozinho (uma geração no Tripo, 15 créditos pela referência; 6.154 triângulos, pintura de 1.024 pontos); o galpão do ferreiro sem a parede que repetia a muralha; quatro cavaletes, a carroça e a caixa de balas tirados soltos do modelo do pátio, sem crédito. Tudo na cidade nova, com a colisão da grade. A casa do baú norte voltou a ser volume simples. **Falta você ver no jogo** (`JOGAR_LORENCIA_NOVA.bat`, fechando e abrindo de novo) e dizer o que muda de lugar. Depois: o resto do lote (bar, casas do baú) pelo mesmo método.

### Etapa 3, lote (b): rodada em equipe; bar, casas do baú e praça montados com objetos separados (2026-12-06, decisão #165)

Você mandou usar todos os agentes, com um crítico só para conferir, e construir "a parte que falta" sem a sua revisão no meio; disse também que o baú tinha ficado esquisito, que o certo era criar um baú, empilhar, abrir outro com objetos dentro, e que podia usar o Tripo para objetos separados e baixar arte de terceiros sem restrição de uso. O que a equipe fez, **sem você ter visto**:

- **O baú de #164 saiu** (`lor_bau.glb`, arranjo inteiro num modelo só). No lugar, objetos soltos: baú fechado e baú aberto (3.002 triângulos), moedas, espada do tesouro e barril (os caixotes recortados saíram depois, por não serem objeto unitário); os arranjos (baús empilhados, baú aberto com tesouro, mesas, bancas, prateleira) são montados na cena por `arranjos.json`. Duas gerações de texto no Tripo (o baú e a espada), cerca de 30 créditos pela referência.
- **Alvenaria gerada da grade, sem Tripo:** bar, casa do baú sul e casa do baú norte têm paredes, telhado, balcão, piso, mureta, pilares e chaminé feitos por `gerar_alvenaria.py` (`Props/lor_*_alvenaria.glb`), e um kit de 31 móveis (`Kit/lor_kit_moveis.glb`, 17.276 triângulos) com a pintura recortada das peças já pagas e duas texturas CC0 ([registro](../TERCEIROS.md)).
- **Lugares:** ferraria (cavaletes, carroça, caixa de balas e baús empilhados), bar (16 peças de alvenaria e 29 objetos), casa do baú sul (12 e 6), casa do baú norte (15 e 15) e praça (duas bancas e duas mesas), cada um em `lugares/<lugar>.json`. Lista completa em [`LORENCIA_OBJETOS_POR_LUGAR.md`](LORENCIA_OBJETOS_POR_LUGAR.md) e no [parecer da rodada](../Reports/2026-12-06_rodada_165_pareceres.md).
- **Conferido fora do jogo** (o seu estava aberto): colisão sem ponto fora do esperado; todas as peças "ok" no `conferir_prop.py`; 161 a 199 desenhos por quadro (antes da junção por lugar eram 255 a 334); memória de vídeo 328 MB. **Não conferido:** o jogo online, o servidor e o jogo aberto por você. Depois das correções (abaixo), o jogo foi conferido em modo offline.
- **Fraquezas que a equipe aponta:** a parede é um pano plano; o beiral quase não existe (regra de 0,10 m de tile bloqueado); a telha é mais limpa que a pintura das peças pagas; a folhagem do canteiro é uma placa; o baú novo não tem os pés de garra, o cadeado nem as cantoneiras grandes da sua imagem. Bar, casas do baú e praça **não têm imagem de conceito sua**: o que está lá vem da planta e da pesquisa, não de uma imagem aprovada.
- **Parecer do crítico** (`../Reports/2026-12-06_critico_rodada_165.md`): primeira rodada **reprovada** (1 defeito grave, o Treinador enterrado na mureta do bar, e 9 médios); segunda rodada **aprovada com ressalvas**. O que ficou de pé: o herói some inteiro atrás das construções em 44 tiles de rua (só a silhueta do herói atrás de parede resolve, e é código do cliente); o baú sem pés de garra, fechadura e corrente; a pilha de baús pequena no estrado sul; a fileira da linha 108 do pátio sul na sombra da muralha; a carroça da ferraria pequena; Marlon atrás da asa da fonte visto de (138, 127); quatro NPCs ainda são cápsulas brancas; o chão do terreno da Lorencia nova é cinza liso.
- **Correções depois do crítico** (os arquivos de `lugares/` valem): bar com a `mureta_sul` até o tile 125 e um pilar no 126, o Treinador à vista em (128, 120) e o trecho 127 a 129 bloqueando sem desenho até ele mudar de lugar, `anexo` de 3,4 m, telhados mais baixos, `muro_oeste` de 1,6 m com dois braseiros, placa na fachada acima da porta, um banco virou caixotes e banquinho; casa do baú sul com `baus_empilhados` no estrado (escala 0,75, girado 90), braseiro no pilar do portão, potes e cesto na mureta e a fileira da linha 108 (o pátio é quase todo tile livre na grade: não cabe objeto no meio); casa do baú norte com `baus_empilhados` na bancada oeste e `bau_aberto_com_tesouro` no estrado leste; praça sem mesas, com os arranjos novos `carga_mercado` e `carroca_carregada` e a banca sul cheia; ferraria com a carroça em escala 0,5 e dois cavaletes ao comprido (estavam 0,58 m e 0,33 m fora da grade desde a #164); `lor_caixotes.glb` retirado; pintura do baú envelhecida (`envelhecer_bau_glb.py`). Ferramentas novas: `Tools/Lorencia/conferir_objetos.py` (66 objetos, 0 fora da grade, 6 avisos de altura de objetos pequenos) e 12 pontos novos na sonda de colisão (0 fora). **Dentro do jogo, em modo offline, com o seu jogo fechado:** 6 pontos, 50 a 53 quadros por segundo, 322 a 372 desenhos, 1.141 MB de vídeo.
- **Visualizador em three.js (decisão #166):** uma página que mostra a cidade com a grade bloqueada, os lugares e as duas câmeras; serve para você e para a equipe conferirem sem abrir o jogo. Não é o jogo.
- **Terreno, água, NPCs e ferreiro (decisão #167):** o chão da cidade e do campo é pintado por `gerar_texturas_chao.py` e montado por `gerar_terreno.py` (fosso em rampa, máscara, mato, pedras e, em `lugares/campo.json`, as cercas dos tiles bloqueados do campo); rodar o gerador de novo sempre que `bloqueio.json`, `muralha.json` ou `arvores.json` mudarem. Os baús do Guardião do Baú são do NPC (`Client/Assets/Models/Npcs/companheiros.json`), não do lugar. Treinador, Marlon e Guarda do Caos têm modelo; o Hanzo forja na bigorna (`Work`). Falta: aprovação do Diretor, medição de desempenho com o jogo dele fechado e o chão novo no visualizador three.js.
- **Para você decidir, uma por vez:** a Lorencia nova passa a ser a única (servidor na planta nova, entrada em (144, 127), Treinador em (122, 110); decidido e aplicado na #189, com o Treinador mantido no bar); o que as peças O1, O2 e O3 devem ser; se pode haver beiral de 0,30 m acima de 2,5 m; se tocha, placa e estandarte de parede, todos acima de 1,9 m, podem sair até 0,25 m do tile bloqueado (exceção proposta à regra da grade); a silhueta do herói atrás de parede; uma imagem de conceito de um baú fechado (ou aceitar o baú envelhecido); se a liberação do Tripo para objeto separado dispensa a imagem aprovada.

### Etapa 4: promoção da cidade nova a cenário padrão (2026-12-09, decisão #189)

**Aplicada em 2026-12-09; espera a sua palavra.** Você disse "Sim pode executar lorencia", decidiu os conflitos um por vez (nascimento em (144, 127): "Sim"; Treinador no bar: "Pode manter"; zona segura no desenho da cidade nova: "Sim pode seguir"; guarda da saída norte em (130, 167): "Sim") e deu o "Sim pode" para desligar o seu servidor e aplicar.

- **O que entrou:** o servidor usa a grade de paredes da cidade nova (igual à do original na cidade, 0 diferenças); o herói nasce, renasce, volta pelo Pergaminho e pelo `/move` em (144, 127); a zona segura é o interior da muralha mais as quatro pontes inteiras (0 tiles da cidade fora, 0 de campo dentro; antes, 85 e 544); o guarda norte está na ponta de fora da ponte norte; 209 dos 290 monstros nasceram em outro lugar dentro das mesmas áreas. No cliente, a cidade nova é o padrão; a antiga abre com `--lorencia-antiga`, só para comparar.
- **Como foi conferido:** 435 de 435 testes de jogo e 59 de 59 de rede; cliente sem erro; uma sonda pela rede, sem tela, provou nascimento, renascer, Pergaminho, `/move`, as quatro pontes, as lojas a pé, o guarda norte, os monstros fora das paredes e o PvP barrado na cidade. Provas em [`Reports/2026-12-09_lorencia_promocao/`](../Reports/2026-12-09_lorencia_promocao/).
- **Falta:** **você ver a cidade nova como padrão no seu jogo e dizer se fica.** Nada de tela foi testado (cenário, minimapa, clique até o NPC). Personagens salvos em (142, 126), dentro da fonte, entram lá e dependem do empurrão do cliente (#160). Também para você: se o Guardião do Baú de (147, 145) anda 1 unidade, e se o servidor deve corrigir no login quem está salvo em parede.
- **Para voltar atrás:** `bash /c/tmp/lorencia_promocao/pacote/desfazer.sh 20261209_125700` (o pacote fica fora do repositório); depois de um commit, `git revert`.
- **Segue como estava:** a etapa 3, lote (c) (as peças urbanas), e a etapa 5 (o campo). A grade se gera de novo quando o campo entrar.

## 2. Etapas e travas

Cada etapa só começa com a trava da anterior liberada **por você**.

| Etapa | O que se faz | Custa créditos? | Mexe no jogo? | Trava para a seguinte |
|---|---|---|---|---|
| **0. Planejamento** | As seis fases acima | Não | Não | **Sua decisão na DEC-139** (a planta) |
| **1. Preparação** | Medir o desempenho do cenário atual. Criar a chave que escolhe entre cenário atual e novo. Montar a cidade nova só com volumes simples, nas medidas da planta ("bloqueio espacial"). Folha de estilo | Não | Só o cliente, atrás da chave. O cenário atual continua sendo o padrão | **Você anda pela cidade em blocos** e aprova as medidas e o estilo |
| **2. Piloto** | Os quatro assets: casa, fonte, trecho de parapeito, árvore. Gerar, refinar no Blender, exportar, colocar no jogo, medir | **Sim.** Cerca de 60 a 180 créditos (referência) | Só atrás da chave | **Sua aprovação do piloto**, dentro do jogo |
| **3. Cidade completa** | Em três lotes: (a) muralha, portões e corredores; (b) as quatro construções restantes; (c) as peças urbanas. Cada lote é medido antes do seguinte | **Sim.** Cerca de 240 a 900 créditos (referência) | Só atrás da chave | Sua aprovação de cada lote |
| **4. Promoção** | Gerar a grade de paredes nova, comparar com a atual, rodar os testes, refazer a foto do minimapa, aplicar os conflitos que você tiver decidido, tornar o cenário novo o padrão. **Aplicada em 2026-12-09 (#189), aguardando a sua palavra** | Não | **Sim: servidor (a grade, o nascimento, a zona segura, o guarda norte) e cliente** | Sua aprovação final. O cenário atual fica guardado para voltar atrás |
| **5. Campo** | Árvores, pedras, cemitério, cripta, barreira leste, mercadores de fora dos portões | A estimar | Sim | **Outra decisão**, depois da cidade |

## 3. Quem faz o quê

Você listou oito papéis. Seis já existem na equipe; três não, e são do mesmo ofício.

| Papel pedido | Quem faz hoje |
|---|---|
| Game Director | A conversa principal |
| MU Online Game Designer | Agente `mu-game-designer` (fez a Fase A) |
| Arquiteto de Software | Agente `software-architect` (fez a análise de integração) |
| QA | Agente `qa-security-engineer` (entra na etapa 2) |
| Documentação e Pesquisa | Agente `documentation-research-specialist` |
| Especialista em Cenários 3D | **Não existe** |
| Especialista em Modelagem 3D | **Não existe.** O `character-3d-specialist` é de personagens |
| Especialista em Otimização | **Não existe** |

**Recomendação:** criar **um** agente, `environment-3d-specialist`, que cobre cenário, modelagem e otimização. Motivo: o Blender só atende um trabalho por vez, então três agentes não trabalhariam em paralelo, e as três tarefas são passos seguidos sobre o mesmo modelo. A otimização continua sendo conferida por fora, pelo QA e pelo script de orçamento. O agente só é criado depois da sua decisão.

## 4. O que precisa de você

Uma decisão por vez. A primeira está registrada; as outras estão identificadas e serão apresentadas na ordem.

| # | Decisão | Situação |
|---|---|---|
| 1 | **A planta:** reconstruir a cidade na geometria do original, ou só trocar o visual do cenário atual | ✅ Aprovada a planta do original ([DEC-139](../Decisions/DEC-139_reconstrucao_3d_de_lorencia.md)) |
| 2 | Posso usar a grade de terreno que vem no OpenMU como referência de planta? | ✅ Sim, junto com a DEC-139 |
| 3 | O que há em volta da cidade | ✅ Fosso com água e quatro pontes de pedra ([DEC-141](../Decisions/DEC-141_lorencia_entorno_da_cidade.md)). As cinco peças pequenas você decide olhando, na folha de estilo. A altura do que fica perto dos NPCs é regra da câmera, na direção de arte |
| 4 | Uso do Tripo e teto de créditos | ✅ Uso autorizado ([DEC-142](../Decisions/DEC-142_lorencia_uso_do_tripo.md)); teto de trabalho do piloto: 180 créditos |
| 4b | Padrão de criação de arte: a imagem de conceito vem do ChatGPT, você aprova, e só então o Tripo gera | ✅ Aprovado, com você gerando as imagens ([DEC-143](../Decisions/DEC-143_padrao_de_criacao_de_arte.md)). **O piloto espera as quatro imagens**, pelos [pedidos de arte](LORENCIA_CONCEPT_BRIEFS.md) |
| 5 | Ponto de nascimento, Treinador e forma da zona segura (conflitos C-1 a C-3 da planta) | ✅ Decididas por você em 2026-12-09 e aplicadas na #189: nascimento em (144, 127), Treinador mantido no bar, zona segura no desenho da cidade nova; e o guarda norte em (130, 167) |
| 6 | Máquina mínima e meta de quadros por segundo | Identificada. Importa a partir da etapa 2 |
| 7 | Criar o agente de cenário 3D | Identificada. Importa na etapa 1 |
| 8 | Prioridade: esta frente antes, depois ou junto da integridade do inventário (Frente 0) e da Era 15 | Identificada. É sua |
| 9 | O que fazer com o defeito da grade de paredes (as casas atuais não bloqueiam os monstros) | Problema P-17 do painel. Fechado para Lorencia com a promoção (#189): a grade é a da cidade nova. A causa continua no exportador para Noria e Devias |

## 5. Riscos

| Risco | Efeito | Como se controla |
|---|---|---|
| A aparência não ficar reconhecível como Lorencia | Retrabalho de modelos | Folha de estilo e bloqueio aprovados por você antes de gerar; piloto de quatro assets |
| Modelos do Tripo pesados ou com materiais demais | Queda de desempenho | Orçamento por asset e script que barra o que passar |
| A grade nova deslocar o nascimento dos monstros sem nenhum teste falhar | Monstros em lugares diferentes | Comparação célula por célula e lista dos pontos que mudaram, antes de trocar |
| Herói e monstros enxergarem paredes diferentes | Monstro atravessa o que o herói não atravessa | Colisão em formas cheias, do chão a 1,6 m; teste novo "toda construção bloqueia" |
| Plano Free do Tripo | Modelos públicos e sem uso comercial | Confirmar o plano antes da etapa 2 |
| Gasto de créditos com repetições | Custo acima do previsto | Lotes pequenos, estimativa antes de cada lote, seu "sim" a cada um |
| Trabalho visual passar na frente das mecânicas | Atraso das frentes de jogo | Decisão 8, sua |
| A foto do minimapa ficar sem fonte | Minimapa desatualizado | Tirar a foto no Godot, a partir da cena nova |

## 6. O que este projeto não faz

- Não muda movimento, câmera, inventário nem regra do servidor.
- Não muda o tamanho do mapa nem a posição de NPC, guarda, saída ou área de nascimento sem a sua autorização.
- Não apaga o cenário atual.
- Não usa arquivo, imagem ou modelo do jogo original.
- Não gasta crédito sem o seu "sim".
