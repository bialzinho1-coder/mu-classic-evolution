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
| Backend & Multiplayer | `backend-multiplayer-engineer.md` | `Server/` e a camada de rede do cliente | Intermediário |
| QA & Security | `qa-security-engineer.md` | Só `Server/tests/` | Mais capaz |
| Documentation & Research | `documentation-research-specialist.md` | `Documentation/` e o `README.md` da raiz | Intermediário |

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

## Quando parar e perguntar ao Diretor

Quem decide o quê está em [`GOVERNANCA.md`](GOVERNANCA.md): decisão de categoria A espera a aprovação explícita do Diretor; gasto de créditos, commit e push e ação difícil de desfazer esperam o "sim" dele em qualquer categoria.

Vale também para a equipe: quando dois especialistas discordam e a escolha muda o jogo para o jogador, o Director não desempata sozinho — leva as duas posições ao Diretor.

## Custo

- Tarefa pequena não chama especialista: cada agente começa do zero e relê o contexto.
- Não chamar todos os agentes "por garantia". A fase 2 chama só quem tem uma dúvida real para responder.
- O modelo de cada agente está no arquivo dele. O Director pode pedir um modelo mais econômico para rotina (registro de documentação, busca simples) ou mais capaz para um problema difícil.
- O que foi pesquisado fica escrito, para ninguém pesquisar de novo.
- `DECISIONS.md` nunca é lido inteiro: usa-se o [índice](../Decisions/INDEX.md).

## Onde abrir a sessão

O `CLAUDE.md`, os agentes e as skills só são carregados automaticamente em sessões abertas na pasta `C:\MUClassicEvolution`.
