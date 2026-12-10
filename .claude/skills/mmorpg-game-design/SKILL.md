---
name: mmorpg-game-design
description: Porta de entrada de toda ideia de design do MU Classic Evolution - passar a proposta pelo filtro obrigatório das dez perguntas, seguir a metodologia de 16 passos dentro do fluxo que o projeto já tem, separar clássico de moderno e escolher a skill certa da biblioteca. Use antes de propor, aceitar ou recusar qualquer mecânica, sistema ou mudança de regra.
user-invocable: false
---

# Design de MMORPG — filtro, método e mapa da biblioteca

## Identificação

| Campo | Valor |
|---|---|
| Nome | `mmorpg-game-design` |
| O que é | O filtro das dez perguntas, a metodologia de 16 passos casada com o fluxo do projeto, a ficha de proposta de mecânica e o mapa de qual skill usar |
| Agentes responsáveis | Game Director (aplica e leva ao Diretor), `mu-game-designer` (preenche a ficha), `software-architect` (pergunta 8), `project-critic` (confere a ficha) |
| Última revisão | 2026-12-09 |
| Versão | 1.6 |

## Finalidade

Toda ideia nova (do Diretor, da equipe ou de outro jogo) passa por aqui antes de virar plano. A skill impede três erros: implementar algo "porque existe em outro MMORPG"; aprovar sem saber o efeito em PvP, economia e balanceamento; e criar um fluxo paralelo ao que o projeto já usa. Ela não decide: produz uma ficha que termina em perguntas para o Diretor.

## Use quando / Não use quando

Use quando:
- chegar qualquer ideia de mecânica, sistema, recompensa ou mudança de regra;
- for preciso dizer "sim, não ou depende" sobre uma proposta, com motivo;
- uma skill de design mandar "passar pelo filtro".

Não use quando (vá para):
- o pedido é igual ao original e já coberto pelo padrão aprovado (categoria B) → `planejar-funcionalidade` direto;
- como funciona no MU original → `pesquisar-mecanica-mu`; outro jogo → `competitive-benchmarking`;
- apresentar a decisão ao Diretor → `decisao-estrategica` (esta skill prepara, aquela apresenta);
- a análise técnica do sistema → a skill do assunto (mapa abaixo).

## Estado no projeto

**Diretriz do Diretor de 2026-12-09, oficialização pendente** (não está em `DECISIONS.md` nem no GDD): "O PvE é o meio. O PvP é a finalidade."; a lista do que preservar e evitar; o filtro das dez perguntas; a metodologia de 16 passos; "nenhuma funcionalidade deverá ser implementada apenas porque existe em outro MMORPG". Cite assim. Decisão com número vale mais.

Pilares já aprovados (fonte: `CLAUDE.md`, "Decisões fixas", e `DECISIONS.md`):

| Pilar | Decisão |
|---|---|
| Referência de design e balanceamento: MU clássico 97d/99i | #4 |
| Nível 1 a 400, teto definitivo; **sem Reset** (#14 revertida, #16 sem efeito); **sem Master Level** | #5, #7, #8, #14 |
| 16 classes com as evoluções do original | #13, #35 |
| "Como no original" é o padrão; igual ao original é B, desvio é A | `CLAUDE.md`; #136 |
| Servidor autoritativo; regra no servidor com teste | #1, #2 |
| Arte 100% própria; pipeline da #143; exceção CC0 da #150 | #143, #150 |
| Governança A/B/C e registro DEC | #136 |
| Fluxo de 8 fases e central `/mu` | #135, #137 |
| Mecânicas antes do visual | `CLAUDE.md` |

Sistemas competitivos aprovados e implementados (detalhe na skill de cada um): PvP aberto e PK #94/#106; cerco #103/#104; eventos #100–#102; guildas, guerra e hostilidade #18/#98/#111; troca e loja pessoal #95/#96; joias e máquina do Caos #70/#71. Divergências entre documento e código: auditoria `Documentation/Reports/2026-12-09_biblioteca_skills/AUDITORIA_SISTEMAS_COMPETITIVOS.md`, seção H; vale o código e a decisão, a correção espera o Diretor.

Não existe: rankings, temporadas, arenas, duelo, títulos, telemetria, simulador (auditoria, G). Proposta sobre eles é **não aprovada** e categoria A.

## Fundamentos

**O filtro das dez perguntas.** Cada resposta é **Sim** (com a evidência pedida), **Não** ou **Não sei** (vira medida no plano). Qualquer **Não** exige justificativa escrita da inclusão ou a recomendação de descarte. Não há nota mínima: o Diretor decide com as respostas à vista.

| # | Pergunta | Conta como "Sim" verificável quando a ficha… |
|---|---|---|
| 1 | Melhora o PvP? | nomeia o formato (mundo aberto, 1x1, grupo, massa, evento, cerco) e a métrica que muda, com direção (TTK, confrontos por hora, disputa de spot) — `pvp-balancing` |
| 2 | Incentiva a interação entre jogadores? | aponta o encontro novo ou maior (troca, party, disputa, guilda) e como contá-lo |
| 3 | Gera competição significativa? | diz quem disputa com quem, pelo quê, o que o perdedor perde e por que ele volta |
| 4 | Preserva a simplicidade da progressão? | não cria barra, moeda ou camada nova; se cria, justifica e conta as camadas antes e depois — `classic-progression` |
| 5 | Valoriza a habilidade do jogador? | aponta a decisão do jogador que muda o resultado e o counterplay; não depende só de tempo ou dinheiro |
| 6 | Mantém os equipamentos relevantes? | mostra o efeito no valor do +15, Excelente, Ancient e asas; não normaliza sem decisão — `itemization-design` |
| 7 | Evita concentração excessiva de poder? | mostra o freio (custo, prazo, rotação, teto) e a métrica de concentração (posse, Gini, donos por semana) |
| 8 | É sustentável tecnicamente? | cabe no modelo real (consulta a 0,2 s, estado em memória, sem transação, auditoria F) ou lista o que exige; servidor decide; testável |
| 9 | É divertida? | descreve o momento de jogo em uma frase e o playtest que confirmaria; sem teste é **Hipótese** |
| 10 | Respeita a identidade original? | existe no original (**Confirmado** por `pesquisar-mecanica-mu`) ou é adaptação registrada; não fere pilar acima |

**Clássico × moderno.** Ao citar outro jogo, diga a época como as pesquisas fazem: "clássico" é a era original do jogo; "moderno" é a regra atual. Para o MU, a referência é 97d/99i (#4): Master Level, Gens, Illusion Temple, sockets e talismãs de loja são do MU moderno e **não** são padrão aprovado; trazê-los é desvio, logo A. Dado de outro jogo sem fonte é Hipótese.

## Procedimento

A metodologia do Diretor **não é um fluxo novo**: cada passo cai numa fase do `FLUXO_DE_DESENVOLVIMENTO.md` (#135) e numa skill que já existe.

| Passo dos 16 | Fase do fluxo (#135) | Skill ou agente que executa | O que produzir |
|---|---|---|---|
| 1 Pesquisa | 1 Planejamento / 2 Análise | `pesquisar-mecanica-mu`, `competitive-benchmarking`; `mu-game-designer` | Original Confirmado/Hipótese; mercado com época e fonte |
| 2 Análise do sistema atual | 1 Planejamento | `planejar-funcionalidade` §2; auditoria; skill do sistema | "Já existe" com arquivo:linha |
| 3 Identificação do problema | 1 Planejamento | esta skill (ficha, campo Problema) | Problema em uma frase, com evidência |
| 4 Comparação de alternativas | 3 Proposta | esta skill; `decisao-estrategica` pontos 3–4 | Pelo menos 3 alternativas, incluindo "não fazer" e "ajustar o que existe" |
| 5 Proposta de solução original | 3 Proposta | `planejar-funcionalidade` §4; `ip-independence` | Solução própria, sem cópia |
| 6 Avaliação de complexidade | 2 Análise técnica | `software-architect` | Arquivos, mensagens, banco, testes |
| 7 Avaliação de riscos | 3 Proposta | ficha; `revisar-seguranca` se toca item/Zen/rede | Riscos com sinal antecipado |
| 8 Impacto no PvP | 3 Proposta | `pvp-balancing`, `competitive-pvp`, skill do modo | Métrica e direção |
| 9 Impacto na economia | 3 Proposta | `mmorpg-economy` | Torneira, sumidouro ou transferência |
| 10 Impacto no balanceamento | 3 Proposta | `pvp-balancing`, `combat-design`, `itemization-design`, `classic-progression` | Efeito em poder e progressão |
| 11 Aprovação do proprietário | 3 Proposta (categoria A) | `decisao-estrategica` | DEC em AGUARDANDO APROVAÇÃO |
| 12 Prototipagem | 4 Implementação, primeiro item (regra no servidor com teste) | `implementar-funcionalidade` §1 (regra pura + teste); `pvp-playtesting` (simulação) | Regra em `Persistence/` com teste; simulação montada |
| 13 Playtest do protótipo | 4 Implementação, antes do serviço | `pvp-playtesting`, `testes-automatizados` | Simulação e teste da regra pura na cópia de teste, com números, antes de escrever serviço, mensagens e cliente |
| 14 Implementação | 4 Implementação, o resto da ordem | `implementar-funcionalidade` | Serviço, mensagens, cliente |
| 15 Auditoria | 5 Testes (teste ao vivo da funcionalidade inteira) e 6 Revisão independente | `testes-automatizados`, `pvp-playtesting`, `revisar-codigo`, `revisar-seguranca`, `qa-security-engineer`, `project-critic` | Teste ao vivo com números; achados por gravidade |
| 16 Monitoramento e melhoria | 7–8 e depois da entrega | `telemetry-analytics`, `live-operations`, `atualizar-documentacao` | Métricas pedidas; pendência registrada |

Notas: a ordem é a do Diretor, protótipo → playtest → implementação, sem fluxo paralelo. O playtest do passo 13 é o **do protótipo**: a regra pura simulada e testada na cópia de teste antes de serviço, mensagens e cliente; se reprovar, volta ao passo 12 (ou ao Diretor) sem ter custado serviço nem cliente. O teste ao vivo da funcionalidade inteira (fase 5 do fluxo) continua existindo depois da implementação e cai no passo 15, junto da auditoria. O passo 16 hoje não tem ferramenta: só `ILogger` (auditoria F); diga isso na ficha em vez de prometer métrica.

Para uma ideia:
1. **Classificar**: igual ao original (B, siga `planejar-funcionalidade`) ou desvio/novo (A, continue). Na dúvida, A. Numa **avaliação** de ideia que não existe no original, a entrega é a ficha com perguntas e medidas, não a "regra proposta" que a skill `pesquisar-mecanica-mu` pede. Decisões: ache o número em `Documentation/Decisions/INDEX.md` (a última coluna numérica é a linha) e leia só essa linha de `Documentation/DECISIONS.md`.
2. **Preencher** `templates/ficha-proposta-mecanica.md` na ordem dos passos 1 a 10, com arquivo:linha conferido.
3. **Passar pelo filtro** (tabela acima). Cada Não: justificar ou recomendar descarte.
4. **Fazer as análises dos passos 8 a 10**: abra você mesmo, com Read, o `SKILL.md` da skill de cada passo (`.claude/skills/<nome>/SKILL.md`) e aplique o "Como analisar" dela; cole só a conclusão e a métrica. Especialista não aciona outro agente: se uma análise não couber na tarefa, escreva "análise de <tema> pendente" na ficha e avise o Game Director.
5. **Fechar** com "o que depende do Diretor" e entregar a `decisao-estrategica`.

## Como analisar

- **Problema antes da solução**: se a ficha não diz que problema do jogador a ideia resolve, com evidência, pare. "O jogo X tem" não é problema.
- **Alternativa nula**: toda comparação inclui "não fazer" e "ajustar o que existe".
- **Camadas**: conte sistemas de progressão, moedas e telas que o jogador precisa entender antes e depois.
- **Quem ganha, quem perde**: novato, médio, topo, guilda pequena, guilda dona do castelo.
- **Tecnicamente real**: a regra exige algo que o servidor não confere hoje (movimento, parede, tempo, H-11 e H-12)? Então não é sustentável sem trabalho antes.
- **Número**: valor de balanceamento só com símbolo até haver medida ("não determine valores definitivos sem analisar o combate existente e realizar testes").

## Boas práticas e erros comuns

| Erro | Por que acontece | O que fazer |
|---|---|---|
| Responder "Sim" sem evidência | O filtro parece checklist | Exigir o critério da coluna "conta como Sim" |
| Tratar a diretriz de 2026-12-09 como decisão numerada | Veio do Diretor | Citar "oficialização pendente" |
| Criar um fluxo de 16 etapas à parte | A lista parece um processo | Usar a tabela de correspondência; as fases são as da #135 |
| Citar MU moderno como "o original" | Guias atuais são mais fáceis de achar | Separar época; referência é 97d/99i (#4) |
| Propor Reset, Master Level ou nível acima de 400 | Comum em outros MU | Pilar fixo; só o Diretor revoga |
| Dar veredito no lugar do Diretor | Pressa | Fechar em perguntas e opções |

## Riscos

| Risco | Sinal que antecipa |
|---|---|
| Inchar o jogo com sistemas (diretriz: "evitar excesso de sistemas de progressão") | Ficha com camada nova sem justificativa no item 4 |
| Copiar outro jogo (identidade e propriedade intelectual) | Pergunta 10 respondida com "o jogo X faz assim" |
| Aprovar sem medir | Perguntas 1, 7 e 9 com "Sim" e nenhuma métrica |
| Regra que o servidor não sustenta | Pergunta 8 sem consulta ao arquiteto |
| Comercial: o jogo perde a cara de MU clássico e o público que veio por isso | Propostas sucessivas trazendo sistemas do MU moderno |

## Qualidade, aceitação e métricas

Pronta quando: a ficha tem os 16 passos até o 11 preenchidos ou marcados "não se aplica" com motivo; as dez respostas têm evidência; todo Não tem justificativa ou recomendação de descarte; impactos em PvP, economia e balanceamento vêm das skills respectivas; há "o que medir" e "o que depende do Diretor". Depois de entregue, medir: quantas propostas passaram, quantas foram descartadas e por qual pergunta.

## Arquivos de apoio

- `templates/ficha-proposta-mecanica.md` — use para toda proposta de mecânica.
- `examples/combo-87-pelo-filtro.md` — leia antes da primeira ficha: o Combo do Blade Knight (#87, aprovado) passado pelo método.
- `references/fundamentos.md` — leia para o mapa completo da biblioteca, o detalhe de clássico × moderno e os padrões de mercado que mais pesam no filtro.
- `checklists/validacao.md` — confira antes de entregar a ficha.

## Fontes

- `Documentation/Workflows/FLUXO_DE_DESENVOLVIMENTO.md`, `GOVERNANCA.md`, `EQUIPE.md`; skills `planejar-funcionalidade`, `decisao-estrategica`, `implementar-funcionalidade`.
- `CLAUDE.md` (decisões fixas); `DECISIONS.md` #4, #5, #7, #8, #13, #14, #16, #35, #135–#137.
- Auditoria de 2026-12-09 (seções F, G, H).
- `Documentation/Research/Competitivo/01` a `04` (resumos e seções de padrões).

## Histórico

| Data | Mudança | Motivo |
|---|---|---|
| 2026-12-09 | Versão 1.0 | Biblioteca de skills competitivas (missão do Diretor de 2026-12-09) |
| 2026-12-09 | Versão 1.1: passos 1 e 4 do procedimento mais claros (o especialista lê as skills dos passos 8 a 10, não "pede"; avaliação não entrega regra; caminho das decisões) | Teste de uso com o `mu-game-designer` (`Documentation/Skills/VALIDACAO.md`) |
| 2026-12-09 | Versão 1.2: passos 12 a 15 na ordem do Diretor (playtest do protótipo antes da implementação; teste ao vivo da funcionalidade inteira no passo 15) e notas ajustadas; "pelo menos 3 alternativas" igual à checklist; (trecho)/(C) nas citações de pesquisa e legenda em `references/fundamentos.md` | Revisão do `project-critic` de 2026-12-09 (`Documentation/Reports/2026-12-09_biblioteca_skills/CRITICA_BIBLIOTECA.md`) |
| 2026-12-09 | Versão 1.3: Citações `arquivo:linha` deslocadas pelo código das #189 a #191 (sem commit) corrigidas pela comparação linha a linha com o último commit; nenhum texto mudou | Decisão #191 (aplicada, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
| 2026-12-09 | Versão 1.4: Citações `arquivo:linha` recalculadas a partir do último commit (comparação linha a linha, sem deslocar duas vezes), cobrindo o código das #189 a #192 sem commit; nenhum texto mudou | Decisão #192 (aplicada, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
| 2026-12-09 | Versão 1.5: Citações `arquivo:linha` recalculadas a partir do último commit, cobrindo o código das #193 a #196 sem commit (duas armas, habilidades no clique, lojas); as que caíram em linha mudada foram conferidas à mão; nenhum texto mudou | Decisões #193 a #197 (aplicadas, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
| 2026-12-09 | Versão 1.6: Citações `arquivo:linha` recalculadas a partir do último commit (`5808e45`), cobrindo o código da #198 e da #199 sem commit (`SkillService.cs`, `ClassicSkills.cs`, `Game.Skills.cs`); nenhum texto mudou | Decisões #198 e #199 (aplicadas, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
