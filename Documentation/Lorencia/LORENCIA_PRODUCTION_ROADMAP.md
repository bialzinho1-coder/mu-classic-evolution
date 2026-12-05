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
5. **A planta da loja no modelo não bate com as células bloqueadas da grade.** A colisão segue a grade; a aparência precisa de ajuste, ou de um aceite seu.
6. **O custo em créditos não foi medido**: o conector do Tripo não informa o gasto.

Falta: a sua aprovação das três peças, as três árvores (esperam a sua confirmação de que saíram só de texto), a colisão e a limpeza das peças.

## 2. Etapas e travas

Cada etapa só começa com a trava da anterior liberada **por você**.

| Etapa | O que se faz | Custa créditos? | Mexe no jogo? | Trava para a seguinte |
|---|---|---|---|---|
| **0. Planejamento** | As seis fases acima | Não | Não | **Sua decisão na DEC-139** (a planta) |
| **1. Preparação** | Medir o desempenho do cenário atual. Criar a chave que escolhe entre cenário atual e novo. Montar a cidade nova só com volumes simples, nas medidas da planta ("bloqueio espacial"). Folha de estilo | Não | Só o cliente, atrás da chave. O cenário atual continua sendo o padrão | **Você anda pela cidade em blocos** e aprova as medidas e o estilo |
| **2. Piloto** | Os quatro assets: casa, fonte, trecho de parapeito, árvore. Gerar, refinar no Blender, exportar, colocar no jogo, medir | **Sim.** Cerca de 60 a 180 créditos (referência) | Só atrás da chave | **Sua aprovação do piloto**, dentro do jogo |
| **3. Cidade completa** | Em três lotes: (a) muralha, portões e corredores; (b) as quatro construções restantes; (c) as peças urbanas. Cada lote é medido antes do seguinte | **Sim.** Cerca de 240 a 900 créditos (referência) | Só atrás da chave | Sua aprovação de cada lote |
| **4. Promoção** | Gerar a grade de paredes nova, comparar com a atual, rodar os testes, refazer a foto do minimapa, aplicar os conflitos que você tiver decidido, tornar o cenário novo o padrão | Não | **Sim: servidor (um arquivo de dados) e cliente** | Sua aprovação final. O cenário atual fica guardado para voltar atrás |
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
| 5 | Ponto de nascimento, Treinador e forma da zona segura (conflitos C-1 a C-3 da planta) | Identificada. Só importa na etapa 4 |
| 6 | Máquina mínima e meta de quadros por segundo | Identificada. Importa a partir da etapa 2 |
| 7 | Criar o agente de cenário 3D | Identificada. Importa na etapa 1 |
| 8 | Prioridade: esta frente antes, depois ou junto da integridade do inventário (Frente 0) e da Era 15 | Identificada. É sua |
| 9 | O que fazer com o defeito da grade de paredes (as casas atuais não bloqueiam os monstros) | Problema P-17 do painel. Some sozinho se a etapa 4 acontecer |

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
