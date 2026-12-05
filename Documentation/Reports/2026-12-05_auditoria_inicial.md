# Auditoria inicial e montagem da equipe — 2026-12-05

> Relatório da primeira execução pedida na missão da equipe multiagente (decisão #135). Registra o que foi encontrado no projeto antes de criar a estrutura, o que foi corrigido junto e o que ficou em aberto.
>
> Relatórios desta pasta são nomeados `AAAA-MM-DD_tema.md`: auditorias, passagens de sessão e revisões independentes.

## Estado encontrado

| Parte | Situação |
|---|---|
| Servidor (.NET 10) | 3 projetos, cerca de 28 mil linhas; 457 testes automatizados passando (398 de jogabilidade, 59 de rede) |
| Cliente (Godot 4.7.2, C#) | 57 arquivos, cerca de 13 mil linhas: telas de entrada, cena do jogo, HUD, inventário, lojas, guildas, eventos |
| Banco | PostgreSQL com 10 tabelas, criado por 25 migrações |
| Protocolo | Próprio, 126 opcodes |
| Documentação | 25 documentos e 134 decisões registradas |
| Estrutura de agentes | Não existia: sem `CLAUDE.md`, sem `.claude/agents`, sem `.claude/skills` |
| Integração contínua | Não existe |

Pendências de jogo mais relevantes: Era 15 (mapas novos), Era 16 (pets, adiada), Summoner e Rage Fighter, as classes modernas e todo o visual (heróis, sets, animações) no padrão da decisão #88.

## Divergências entre documentos e código

| Divergência | O que foi feito |
|---|---|
| Número de classes: `Documentation/README.md` dizia 15; a decisão #35, `CLASSES.md`, o GDD e o código têm 16 | README corrigido para 16. A decisão #35 continua valendo |
| `README.md` da raiz dizia que nenhuma funcionalidade tinha sido implementada | Reescrito com o estado real e como abrir o jogo |
| GDD §11 ("Estado atual") descrevia a primeira versão jogável | Atualizado |
| "Decisões Pendentes" listava itens já resolvidos | 11 itens retirados e 8 reescritos, com a decisão que resolveu cada um |
| `ARCHITECTURE.md`: diagrama com "TCP?" e menção a decisão pendente já tomada | Corrigido, com ponteiro para o mapa do código |
| A arquitetura real não estava escrita: regras do jogo no projeto `Persistence`, cliente compilando arquivos do servidor por vínculo, todos os opcodes num `enum` só | Documentado em `Architecture/MAPA_DO_CODIGO.md` |
| `ROADMAP.md`: Etapa 1 marcada "em andamento" com todos os itens feitos | Marcada como concluída |
| `DECISIONS.md` com mais de 280 KB, caro de ler inteiro | Criado `Decisions/INDEX.md`, gerado por script |

## Em aberto (não alterado, depende do usuário)

- **`Server.Network/Original/`**: código da Etapa 10 (compatibilidade com o cliente oficial), pausada pela decisão #56. Não é usado pelo jogo. Remover ou manter é escolha do usuário.
- **Pasta `Database/` vazia**: o esquema vem das migrações. Pode ser removida ou receber scripts de apoio.
- **Rascunhos `*_DRAFT.md`** em `Documentation/`: mantidos como histórico. Podem ir para uma pasta de arquivo.
- **Pesquisa em dois lugares**: `Research/TECHNICAL_RESEARCH.md` e `Documentation/ReverseEngineering/`.
- **Itens da lista de pendências que não foi possível confirmar** só pela leitura do código ficaram na lista, sem alteração.

## Riscos apontados

- **Créditos**: cada agente começa sem contexto. Chamar especialista para tarefa pequena custa mais do que fazer direto.
- **Edição simultânea**: `Game.cs`, `ServerConnection.cs`, `GameTcpListener.cs` e `LoginMessages.cs` entram em quase toda funcionalidade.
- **Recursos únicos**: um Blender, um banco, uma porta de servidor.
- **Teste ao vivo sem versão**: o roteiro que dirige o jogo nos testes ao vivo não está no repositório; é refeito a cada etapa. Trazer isso para `Tools/` é o próximo passo natural para o QA.
- **Cliente sem especialista**: telas e jogabilidade do cliente não têm agente próprio na equipe de sete papéis; ficam com o Director.

## O que foi criado

- `CLAUDE.md` na raiz.
- 6 agentes em `.claude/agents/` (o Game Director é a conversa principal).
- 10 skills em `.claude/skills/`.
- `Documentation/Workflows/` (fluxo e equipe), `Architecture/` (mapa do código), `Decisions/` (índice) e `Reports/` (este relatório).
- `Tools/Docs/gerar_indice_decisoes.py`.

## Correção feita durante a montagem

O relatório de planejamento afirmava que um subagente não pode acionar outros. A documentação oficial diz o contrário: pode, até três camadas. O Game Director continuou sendo a conversa principal, mas pelo motivo certo (contexto da conversa, aprovações do usuário e custo), e os especialistas ficaram proibidos de acionar outros agentes por regra, não por limite técnico.
