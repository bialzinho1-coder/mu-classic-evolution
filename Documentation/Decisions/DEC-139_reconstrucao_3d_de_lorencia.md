# DEC-139 — Reconstrução 3D de Lorencia: a planta da cidade

| Campo | Valor |
|---|---|
| **Identificador** | DEC-139 |
| **Título** | Reconstrução 3D de Lorencia: a planta da cidade |
| **Status** | APROVADA |
| **Data** | 2026-12-05 (proposta) · 2026-12-05 (decisão) |
| **Substitui / substituída por** | Aprovada na alternativa A: revê o cenário da cidade das decisões #118 e #119 (a muralha, as 14 casas, a praça e a fonte). Não toca nas posições de jogo que essas decisões fixaram |

## Contexto

O Diretor pediu a reconstrução 3D de Lorencia "preservando ao máximo a identidade visual, arquitetura, distribuição espacial e atmosfera do MU Online clássico", com modelos do Tripo, começando por pesquisa, auditoria e planejamento, e sem modelar nada antes da aprovação.

O cenário atual (decisões #117 a #122) é provisório: geometria simples feita por código. As posições de jogo (NPCs, guardas, saídas, área de nascimento, tamanho do mapa) vieram do OpenMU e são as do original.

A pesquisa ([`LORENCIA_REFERENCE_RESEARCH.md`](../Lorencia/LORENCIA_REFERENCE_RESEARCH.md)) leu a grade de terreno de Lorencia que o OpenMU traz no repositório e o Game Director conferiu a leitura. Ela mostra que **a cidade do cenário atual não tem a forma da original**:

- A original é um núcleo murado de 46 × 46 tiles (interior de 41 × 41), com quatro portões de 4 tiles que dão em corredores de 15 a 16 tiles, cercado por uma faixa intransponível de 12 a 16 tiles.
- A atual é um retângulo de 78 × 59 tiles, com 14 casas iguais que não correspondem a nada. A original tem cinco construções e cinco peças pequenas, e a fonte fica em outro lugar e tem outro tamanho.

As três plantas estão em [`LORENCIA_MAP_LAYOUT.md`](../Lorencia/LORENCIA_MAP_LAYOUT.md). O restante do pacote: [direção de arte](../Lorencia/LORENCIA_ART_DIRECTION.md), [catálogo e prompts](../Lorencia/LORENCIA_ASSET_CATALOG.md), [pipeline](../Lorencia/LORENCIA_3D_PIPELINE.md) e [roteiro](../Lorencia/LORENCIA_PRODUCTION_ROADMAP.md).

## Problema

Sobre qual planta a Lorencia definitiva será construída: a do original, que a pesquisa revelou, ou a do cenário atual. Os modelos são feitos sob medida para a planta, então isso precisa ser decidido antes de gerar qualquer um.

## Alternativas

### A — Reconstruir a cidade na geometria do original (planta 3)

Núcleo murado, quatro corredores, cinco construções nas posições confirmadas, fonte de 4 × 4 tiles. Produção em etapas: bloqueio em volumes simples, piloto de quatro assets, cidade em lotes, promoção. O cenário novo convive com o atual atrás de uma chave do cliente até a promoção.

- **Prós:** é o que o pedido chama de "distribuição espacial original"; os NPCs passam a ficar ao lado da construção certa; cada modelo é feito uma vez, para o lugar definitivo; a cidade deixa de ser "vila genérica".
- **Contras:** mexe no cenário aprovado nas decisões #118 e #119; a grade de paredes do servidor é gerada de novo na promoção, e isso pode deslocar o nascimento de monstros; cria dois conflitos de posição (o ponto de nascimento e o Treinador caem dentro de volumes da planta) e reabre a forma da zona segura; a base é uma grade derivada de arquivo do cliente original, que vem no repositório MIT do OpenMU.

### B — Manter a planta atual e só trocar o visual

As 14 casas, a muralha e a fonte ficam onde estão e ganham modelos do Tripo. A planta só mudaria numa etapa posterior, se mudasse.

- **Prós:** nenhum risco para a grade de paredes nem para os monstros; nenhum conflito de posição; começa mais rápido. É a posição do arquiteto de software para uma primeira etapa.
- **Contras:** os modelos seriam feitos para casas que não existem no original; a cidade continuaria irreconhecível na forma; se a planta mudar depois, parte dos modelos e dos créditos se perde.

### C — Esperar referências visuais do Diretor antes de qualquer coisa

Nada é montado até o Diretor fornecer capturas ou descrições da Lorencia clássica.

- **Prós:** nenhuma hipótese de aparência vira modelo.
- **Contras:** a geometria já está confirmada e ficaria parada sem necessidade; o bloqueio em volumes não depende de aparência.

### D — Não fazer agora

O cenário atual fica como está.

- **Prós:** nenhum custo; as frentes de mecânica seguem sem concorrência.
- **Contras:** o pedido não é atendido; o defeito da grade de paredes (as casas atuais não bloqueiam os monstros) continua aberto.

## Recomendação técnica

**Alternativa A**, do Game Director, com dois cuidados tirados das outras:

- **Da B (arquiteto):** o servidor não muda até a promoção. O cenário novo convive com o atual atrás de uma chave, e a grade nova só substitui a atual depois de comparada célula por célula.
- **Da C (designer):** a geometria é montada primeiro em volumes simples; as fachadas só são modeladas depois que o Diretor aprovar a folha de estilo.

**Houve discordância entre os especialistas.** O arquiteto recomendou não mudar a planta nesta etapa, pelo risco à grade de paredes. O designer recomendou refazer a geometria já, por estar confirmada, e esperar referências para a aparência. O Game Director fica com o designer na planta e com o arquiteto no procedimento. Como a escolha muda o que o jogador vê, a decisão é do Diretor.

Recomendação não é aprovação.

## Impactos

- **No jogo:** a cidade fica menor e mais densa; entra-se nela por quatro corredores estreitos; as lojas ficam nos cantos, o bar no centro-oeste e a fonte dentro da área de nascimento. Nada muda até a promoção (etapa 4 do roteiro).
- **No código:** cliente, uma chave que escolhe o cenário, uma cena nova montada a partir de um arquivo de planta, e o gerador da grade aceitando a cena nova. Servidor, só o arquivo de dados da grade, na promoção. Movimento, câmera, inventário e regras não mudam.
- **Em decisões aprovadas:** revê o cenário da cidade das decisões #118 e #119. As posições de NPCs, guardas, saídas e nascimento dessas decisões ficam. A zona segura (#118) e a posição do Treinador (#82) entram como decisões à parte, se a planta for aprovada.
- **Em custo e prazo:** etapas 0 e 1 sem créditos. Piloto: cerca de 60 a 180 créditos do Tripo. Cidade completa: cerca de 240 a 900. São estimativas de referência pela média da página oficial (15 créditos por modelo); o plano e o saldo da conta não são conhecidos. Cada lote espera o "sim" do Diretor.

## Consequências de não decidir agora

Nenhum modelo pode ser gerado com segurança, porque as medidas de cada um dependem da planta. Sem resposta, vale o cenário atual, e o piloto não começa.

## Outras decisões identificadas (não fazem parte desta)

Serão apresentadas uma por vez, na ordem em que travam o trabalho. A lista está em [`LORENCIA_PRODUCTION_ROADMAP.md`](../Lorencia/LORENCIA_PRODUCTION_ROADMAP.md#4-o-que-precisa-de-você): o que há em volta da cidade e o que são as peças pequenas; plano do Tripo e uso comercial; ponto de nascimento, Treinador e zona segura; máquina mínima; agente de cenário 3D; prioridade em relação ao inventário e à Era 15.

Uma pergunta faz parte desta decisão, porque é a base da planta: **a grade de terreno que vem no repositório do OpenMU pode ser usada como referência de planta?** Ela é derivada de um arquivo do cliente original, mas foi lida do repositório de licença MIT que o projeto já usa como referência (a decisão #118 tirou dali, do código de dados, as posições dos NPCs, dos guardas e a área de nascimento; a grade de terreno é usada pela primeira vez agora). O arquivo não foi copiado para o projeto. Se a resposta for não, a planta 2 e a planta 3 são descartadas e a alternativa A deixa de existir.

## Decisão do Diretor

**Alternativa A, aprovada em 2026-12-05.** Palavras do Diretor: "Aprovo a A".

A pergunta feita a ele foi: "Na DEC-139, qual você escolhe: A, B, C ou D?", com a alternativa A descrita como "construir sobre a planta do original (recomendada). Aprovar a A inclui aceitar a grade de terreno do OpenMU como referência de planta."

**O que a aprovação cobre:** a planta 3 como base da Lorencia definitiva; a grade de terreno do repositório do OpenMU como referência de planta; a produção em etapas do roteiro, com o cenário novo atrás de uma chave do cliente e o servidor intocado até a promoção.

**O que a aprovação não cobre** e continua esperando o Diretor: o gasto de créditos do Tripo (cada lote), a folha de estilo, o piloto, a promoção do cenário novo e as decisões identificadas na seção acima (entorno da cidade e peças pequenas, plano do Tripo, ponto de nascimento, Treinador, zona segura, máquina mínima, agente de cenário, prioridade).
