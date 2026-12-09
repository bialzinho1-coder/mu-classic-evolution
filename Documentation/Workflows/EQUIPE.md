# Equipe de agentes e regras de coordenação

> Aprovado na decisão #135. As definições dos agentes ficam em [`.claude/agents/`](../../.claude/agents) e os procedimentos em [`.claude/skills/`](../../.claude/skills). Este documento explica como eles trabalham juntos; não repete o conteúdo deles.

## Quem é quem

| Papel | Onde está definido | Edita | Modelo |
|---|---|---|---|
| **Proprietário e Diretor do Projeto** (o usuário) | [`GOVERNANCA.md`](GOVERNANCA.md) — autoridade máxima | Decide a estratégia; aprova as decisões de categoria A | — |
| **Game Director** (coordenação) | [`CLAUDE.md`](../../CLAUDE.md) — é a conversa principal | Tudo, quando faz a tarefa sozinho; cliente (telas e jogabilidade) | O da sessão |
| Software Architect | `software-architect.md` | Nada: analisa e propõe | Mais capaz |
| MU Online Game Designer | `mu-game-designer.md` | Documentos de design | Intermediário |
| 3D Character & Animation | `character-3d-specialist.md` | `Tools/Blender`, `Client/Assets`, código de visual do cliente | O da sessão |
| **Efeitos Visuais** (decisão #183) | `vfx-specialist.md` | `Client/Scripts/Effects`, `Client/Shaders`, `Client/Assets/Effects`, `Tools/Efeitos`; em `Game.Skills.cs` só os pontos de chamada indicados | O da sessão |
| Backend & Multiplayer | `backend-multiplayer-engineer.md` | `Server/` e a camada de rede do cliente | Intermediário |
| QA & Security | `qa-security-engineer.md` | Só `Server/tests/` | Mais capaz |
| Documentation & Research | `documentation-research-specialist.md` | `Documentation/` e o `README.md` da raiz | Intermediário |
| **Crítico do Projeto** (decisão #165) | `project-critic.md` | Só o relatório dele em `Documentation/Reports/`; não corrige o que confere | O da sessão |
| **Batedor de Repositórios** (decisão #165) | `github-scout.md` | A quarentena `Research/GitHub/` (fora do controle de versão) e o parecer em `Documentation/Reports/`; não integra nem executa o que baixa | Econômico |

**Por que o Game Director não é um arquivo de agente:** o usuário conversa com a sessão principal, e é ela que enxerga a conversa inteira e pede as aprovações. Um Director dentro de um subagente começaria sem esse contexto, e cada camada a mais de agentes multiplica o custo. Por isso os especialistas também não acionam outros agentes: pedem ao Director.

**Telas e jogabilidade do cliente** (`Client/Scripts/Game*.cs`, `Client/Scripts/Ui/`) não têm especialista próprio. O Director faz, ou delega a um agente de uso geral com a lista exata de arquivos.

## Central de comando

O Diretor fala só com o Game Director. A entrada é `/mu <pedido>` (skill [`mu`](../../.claude/skills/mu/SKILL.md), decisão #137): ela classifica o pedido, traz a tabela de quais especialistas cada assunto costuma pedir, os dez passos do trabalho e os formatos de abertura e de entrega. A tabela é orientação: o Director chama só quem tem uma dúvida real para responder.

A memória entre sessões é o painel [`PROJECT_STATUS.md`](../PROJECT_STATUS.md) (decisão #138): `/mu-retomar` o confere contra o repositório no começo da sessão e `/mu-encerrar` o atualiza no fim. Os especialistas não escrevem a seção de continuidade; quem escreve é o Director.

## Como o Director delega

Todo pedido a um especialista traz:

1. **Objetivo**: o que precisa existir no fim.
2. **Contexto**: o que já se sabe, decisões relevantes, o que os outros especialistas concluíram.
3. **Arquivos**: quais pode ler à vontade e quais pode alterar.
4. **Pronto quando**: critério verificável.
5. **Formato do retorno**: o relatório padrão do agente.

O relatório de um agente é o que ele diz que fez. O Director confere o diff e roda os testes antes de aceitar.

## Paralelo ou em sequência

| Situação | Como roda |
|---|---|
| Designer pesquisando + Arquiteto analisando | Em paralelo (só leem) |
| Servidor + cliente da mesma funcionalidade | Em paralelo **só** com opcodes e campos fechados por escrito |
| Dois agentes no mesmo arquivo | Nunca: em sequência |
| Trabalho no Blender | Um por vez |
| Teste ao vivo | Um por vez (uma porta, um banco) |
| `dotnet test` | Só com o servidor desligado |
| Documentação da entrega | No fim, um agente só |

Limites: no máximo **2 agentes escrevendo** e **3 só lendo** ao mesmo tempo.

## Arquivos disputados

Quase toda funcionalidade passa por eles. Em cada tarefa, cada um tem um dono só:

- `Client/Scripts/Game.cs`
- `Client/Scripts/Network/ServerConnection.cs`
- `Client/MUClassicEvolution.Client.csproj`
- `Server/src/MuClassicEvolution.Server.Network/GameTcpListener.cs`
- `Server/src/MuClassicEvolution.Server.Network/LoginMessages.cs` (o `enum GameOpcode` com todos os opcodes)
- `Documentation/DECISIONS.md`, `ROADMAP.md`, `PLANO_DE_CRIACAO.md`

## Rodada em equipe sem revisão no meio (decisão #165)

Em 2026-12-06 o Diretor mandou: "use todos os Argente e usem a criatividade e construa a parte que falta sem minha revisão seja criativo e crítico crie uma Argente só pra analisar crítico para a tarefa ele vai ser responsável pela conferência do projeto você arquiteta e os Argente pesquisa e fazem suas tarefas em equipe até chegar em um resultado bom no final eu vejo se aprovo o que melhorar e como seguir".

Como a rodada anda:

1. O Game Director arquiteta: reparte o trabalho, escreve os contratos entre os agentes (formatos de arquivo, nomes, quem é dono de quê) e junta os resultados.
2. Os especialistas pesquisam e fazem, em paralelo dentro dos limites desta página (2 escrevendo, 3 lendo; um dono por arquivo).
3. O **Crítico do Projeto** confere a entrega com fotos e medidas que ele mesmo tira. Defeito grave volta para a equipe; a rodada se repete até não haver defeito grave, no máximo três vezes. Se na terceira ainda houver, o Director para e leva ao Diretor o que não fechou.
4. No fim, o Diretor recebe o resultado rodando, o veredito do crítico com as ressalvas e o que ficou por melhorar. **Só ele aprova.**

O que a rodada sem revisão **não** libera (leitura do Game Director; o Diretor não disse o contrário): commit e push, ação difícil de desfazer, decisão de categoria A e qualquer gasto de crédito pago que não seja o descrito a seguir continuam esperando o "sim" dele. **Liberado pelas mensagens 2 e 3 do Diretor (leitura do Game Director, ainda não confirmada por ele):** crédito do Tripo para **objeto separado** (uma geração por vez, tentando antes o que já está pago, e dizendo no fim quantas foram) e arte de terceiros **CC0 ou domínio público** de fonte estabelecida, com a licença lida na página do arquivo, em quarentena em `Research/CC0/` e registrada em [`../TERCEIROS.md`](../TERCEIROS.md). CC-BY ou qualquer outra condição ainda pede o "sim"; arte extraída de jogo continua proibida; cenário inteiro, parede e piso não vão ao Tripo. "Todos os agentes" quer dizer todos os que têm trabalho real na tarefa; quem fica de fora é dito, com o motivo.

### Visualizador em three.js (decisão #166)

Não há agente novo. Quem monta o cenário (o agente 3D e o Game Director) roda `python Tools/Visualizador/montar.py` e manda o link ao Diretor; o `project-critic` e o QA usam a página para conferir lugar, grade e altura de objeto. Um agente próprio de three.js só se esse trabalho virar rotina. Detalhes e limites em [`PIPELINE_DE_ARTE.md`](PIPELINE_DE_ARTE.md).

## Quando parar e perguntar ao Diretor

Quem decide o quê está em [`GOVERNANCA.md`](GOVERNANCA.md): decisão de categoria A espera a aprovação explícita do Diretor; gasto de créditos (menos o que a rodada da decisão #165 liberou, descrito na seção acima), commit e push e ação difícil de desfazer esperam o "sim" dele em qualquer categoria.

Vale também para a equipe: quando dois especialistas discordam e a escolha muda o jogo para o jogador, o Director não desempata sozinho — leva as duas posições ao Diretor.

## Custo

- Tarefa pequena não chama especialista: cada agente começa do zero e relê o contexto.
- Não chamar todos os agentes "por garantia". A fase 2 chama só quem tem uma dúvida real para responder.
- O modelo de cada agente está no arquivo dele. O Director pode pedir um modelo mais econômico para rotina (registro de documentação, busca simples) ou mais capaz para um problema difícil.
- O que foi pesquisado fica escrito, para ninguém pesquisar de novo.
- `DECISIONS.md` nunca é lido inteiro: usa-se o [índice](../Decisions/INDEX.md).

## Biblioteca de conhecimento

Além das skills de procedimento, a equipe tem 23 skills de **conhecimento** (design competitivo, engenharia de multijogador, operação e identidade), criadas em 2026-12-09 a pedido do Diretor. O catálogo está em [`../Skills/CATALOGO.md`](../Skills/CATALOGO.md); quais cada agente lê, quem revisa quem e o que espera o Diretor, em [`../Skills/MATRIZ_AGENTES_SKILLS.md`](../Skills/MATRIZ_AGENTES_SKILLS.md); como manter, em [`../Skills/MANUTENCAO.md`](../Skills/MANUTENCAO.md). Regras: só o `mu-game-designer` pré-carrega uma delas (`mmorpg-game-design`); os outros agentes leem sob demanda, com Read, a skill da tarefa, pela tabela "Biblioteca de conhecimento" do próprio arquivo; o Game Director indica a skill no pedido ao delegar; skill descreve e prepara a decisão, nunca decide; sistema marcado "não aprovado" numa skill não é desenhado nem implementado sem o "sim" do Diretor.

## Onde abrir a sessão

O `CLAUDE.md`, os agentes e as skills só são carregados automaticamente em sessões abertas na pasta `C:\MUClassicEvolution`.
