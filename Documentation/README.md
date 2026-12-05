# Documentação — MU Classic Evolution

Esta pasta reúne a documentação técnica e de planejamento do projeto. Cada documento tem um propósito específico e deve ser mantido atualizado conforme o projeto evolui.

| Documento | Propósito |
|---|---|
| [`GDD.md`](GDD.md) | 📖 Game Design Document consolidado — resumo de leitura único de todo o design do jogo. Comece por aqui. |
| [`PROJECT_STATUS.md`](PROJECT_STATUS.md) | 📊 O painel de controle: em que pé o projeto está de fato — sistemas, roadmap, decisões, problemas e continuidade entre sessões (decisão #138). |
| [`PLANO_DE_CRIACAO.md`](PLANO_DE_CRIACAO.md) | 🗺️ Sequência de construção do jogo jogável, era por era (HUD → inventário → combate → economia → multiplayer → classes → eventos). |
| [`DECISIONS.md`](DECISIONS.md) | Registro formal das decisões técnicas já aprovadas e das que ainda estão pendentes de definição. |
| [`ARCHITECTURE.md`](ARCHITECTURE.md) | Explica a separação entre cliente, servidor e banco de dados, e como eles se comunicam. |
| [`ROADMAP.md`](ROADMAP.md) | Lista as etapas planejadas de desenvolvimento, da estruturação até o lançamento. |
| [`Workflows/FLUXO_DE_DESENVOLVIMENTO.md`](Workflows/FLUXO_DE_DESENVOLVIMENTO.md) | 🧭 As 8 fases de toda tarefa, do planejamento à entrega (decisão #135). |
| [`Workflows/EQUIPE.md`](Workflows/EQUIPE.md) | 👥 A equipe de agentes, as regras de coordenação (decisão #135) e a central de comando `/mu` (decisão #137). |
| [`Workflows/GOVERNANCA.md`](Workflows/GOVERNANCA.md) | ⚖️ Quem decide o quê: hierarquia, categorias de decisão, registro `DEC` e relatório de gestão (decisão #136). |
| [`Workflows/PIPELINE_DE_ARTE.md`](Workflows/PIPELINE_DE_ARTE.md) | 🎨 Padrão de criação de arte, do conceito ao jogo: pedido de arte, imagem no ChatGPT, aprovação do Diretor, modelo no Tripo, ajuste, integração e aprovação no jogo (decisão #143; primeiro uso no piloto de Lorencia). |
| [`Decisions/MODELO_DEC.md`](Decisions/MODELO_DEC.md) | 📝 Modelo do registro de decisão estratégica; os registros ficam ao lado, como `DEC-<n>_<tema>.md`. |
| [`Architecture/MAPA_DO_CODIGO.md`](Architecture/MAPA_DO_CODIGO.md) | 🧩 Onde mora cada sistema no código, como ele está organizado de fato. |
| [`Decisions/INDEX.md`](Decisions/INDEX.md) | 🔎 Uma linha por decisão, para achar sem ler `DECISIONS.md` inteiro. Gerado por script. |
| [`Lorencia/`](Lorencia/LORENCIA_PRODUCTION_ROADMAP.md) | 🏰 Projeto de reconstrução 3D de Lorencia (planta aprovada na decisão #139; produção em etapas): pesquisa de referência, auditoria e plantas, direção de arte, catálogo de assets com prompts do Tripo, pipeline e roteiro de produção. |
| [`Reports/`](Reports) | 🗂️ Auditorias, revisões independentes e passagens de sessão, nomeadas `AAAA-MM-DD_tema.md`. |
| [`CLASSES.md`](CLASSES.md) | ✅ Roster aprovado das 16 classes do jogo (decisão #35), com nomes e evoluções oficiais do MU Online. |
| [`CLASSES_DRAFT.md`](CLASSES_DRAFT.md) | ⛔ Descartado — rascunho de classes originais, substituído por `CLASSES.md`. Mantido só como histórico. |
| [`RESET_AND_EVENTS.md`](RESET_AND_EVENTS.md) | ✅ Parâmetros aprovados dos 4 eventos clássicos (sem sistema de Reset — revertido). |
| [`RESET_AND_EVENTS_DRAFT.md`](RESET_AND_EVENTS_DRAFT.md) | Histórico — rascunho original (incluía Reset, depois revertido). |
| [`GUILDS.md`](GUILDS.md) | ✅ Sistema de guildas aprovado (criação, hierarquia, alianças, guild war). |
| [`GUILDS_DRAFT.md`](GUILDS_DRAFT.md) | Histórico — rascunho aprovado e promovido para `GUILDS.md`. |
| [`PROTOCOL.md`](PROTOCOL.md) | ✅ Especificação aprovada do protocolo de rede (Etapa 3). |
| [`PROTOCOL_DRAFT.md`](PROTOCOL_DRAFT.md) | Histórico — rascunho aprovado e promovido para `PROTOCOL.md`. |
| [`CHARACTER_SYSTEMS.md`](CHARACTER_SYSTEMS.md) | ✅ Curva de XP, atributos e requisitos de evolução das classes, aprovados. |
| [`CHARACTER_SYSTEMS_DRAFT.md`](CHARACTER_SYSTEMS_DRAFT.md) | Histórico — rascunho aprovado e promovido para `CHARACTER_SYSTEMS.md`. |
| [`WORLD_CONTENT.md`](WORLD_CONTENT.md) | ✅ Mapas, monstros e economia básica (Etapa 7), aprovados. |
| [`WORLD_CONTENT_DRAFT.md`](WORLD_CONTENT_DRAFT.md) | Histórico — rascunho aprovado e promovido para `WORLD_CONTENT.md`. |
| [`COMBAT_AND_ITEMS.md`](COMBAT_AND_ITEMS.md) | ✅ Combate, equipamentos, Excellent e sockets (Etapa 8), aprovados. |
| [`COMBAT_AND_ITEMS_DRAFT.md`](COMBAT_AND_ITEMS_DRAFT.md) | Histórico — rascunho aprovado e promovido para `COMBAT_AND_ITEMS.md`. |

Pesquisas técnicas que embasam essas decisões (ex.: estudo de outros emuladores de MU) ficam em [`../Research/TECHNICAL_RESEARCH.md`](../Research/TECHNICAL_RESEARCH.md), não aqui — esta pasta é para decisões e planejamento já consolidados ou em aberto, não para anotações brutas de pesquisa.

## Convenção de status

Os documentos desta pasta (especialmente `DECISIONS.md`) usam os seguintes marcadores de status. As decisões estratégicas registradas a partir da #136 usam os seis estados de [`Workflows/GOVERNANCA.md`](Workflows/GOVERNANCA.md) (PROPOSTA, EM ANÁLISE, AGUARDANDO APROVAÇÃO, APROVADA, REJEITADA, SUBSTITUÍDA):

- ✅ **Aprovado** — decisão confirmada pelo responsável do projeto.
- 🟡 **Proposto** — sugestão em avaliação, ainda não confirmada.
- ⬜ **Pendente** — ainda não discutido/decidido.
