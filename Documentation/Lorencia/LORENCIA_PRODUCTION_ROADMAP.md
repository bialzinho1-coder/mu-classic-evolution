# Lorencia — roteiro de produção (Fase F)

> **Estado: PROPOSTA.** Depende da sua decisão na [DEC-139](../Decisions/DEC-139_reconstrucao_3d_de_lorencia.md). Este roteiro não substitui o [`ROADMAP.md`](../ROADMAP.md) do projeto: é o plano de uma frente, que só entra lá se você aprovar. Parte técnica em [`LORENCIA_3D_PIPELINE.md`](LORENCIA_3D_PIPELINE.md).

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
| 1 | **A planta:** reconstruir a cidade na geometria do original, ou só trocar o visual do cenário atual | [DEC-139](../Decisions/DEC-139_reconstrucao_3d_de_lorencia.md), aguardando aprovação |
| 2 | Posso usar a grade de terreno que vem no OpenMU como referência de planta? | Faz parte da DEC-139 (é a base da planta) |
| 3 | O que há em volta da cidade: fosso com água e pontes, ou outra coisa? E as cinco peças pequenas, o que são? | Identificada. Você pode responder de memória ou com capturas suas |
| 4 | Plano do Tripo e uso comercial dos modelos | Identificada. Preciso que você me diga o plano da conta |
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
