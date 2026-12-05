# MU Classic Evolution

Recriação própria e independente de um MMORPG no estilo clássico do MU Online, inspirado nas versões **97d/99i**, construída do zero com cliente, servidor e protocolo próprios — sem reaproveitar código nem arte de terceiros.

## Visão Geral

O MU Classic Evolution busca reproduzir a sensação de jogo das versões clássicas do MU Online (progressão do nível 1 ao 400, classes e evoluções do original, sem Reset e sem Master Level), com tecnologia moderna e arte 100% própria.

A documentação completa das decisões, da arquitetura e do plano de desenvolvimento está na pasta [`Documentation/`](Documentation/README.md).

## Como jogar (desenvolvimento)

Dê dois cliques em [`Jogar.bat`](Jogar.bat). Ele compila o cliente e abre o jogo; a tela de entrada liga o servidor desta máquina sozinha. Crie a conta, crie o personagem e jogue: o progresso fica salvo.

Requisitos: .NET SDK 10, Godot 4.7.2 (edição Mono/.NET) com o comando `godot` disponível, e PostgreSQL em execução.

## Estrutura do Projeto

| Pasta | Finalidade |
|---|---|
| [`Client/`](Client) | Cliente do jogo, em **Godot 4.7.2** (C#). |
| [`Server/`](Server) | Servidor de jogo independente e autoritativo, em **C#/.NET 10**, com os testes automatizados. |
| [`Documentation/`](Documentation/README.md) | Decisões, design, arquitetura, fluxo de trabalho e relatórios. |
| [`Research/`](Research) | Pesquisas técnicas que embasam as decisões. |
| [`Tools/`](Tools) | Ferramentas de desenvolvimento (scripts do Blender, texturas, documentação). |
| [`Database/`](Database) | Vazia hoje: o esquema do banco é criado pelas migrações que ficam dentro do servidor. |
| [`.claude/`](.claude) | Agentes especializados e procedimentos da equipe de desenvolvimento assistido. |

## Tecnologias

- **Cliente:** Godot 4.7.2 (Mono/C#)
- **Servidor:** .NET SDK 10.0 (C#)
- **Banco de dados:** PostgreSQL
- **Protocolo de rede:** próprio, sobre TCP, cifrado — ver [`Documentation/PROTOCOL.md`](Documentation/PROTOCOL.md)
- **Controle de versão:** Git

## Documentos do Projeto

- [`Documentation/GDD.md`](Documentation/GDD.md) — o design do jogo num documento só. Comece por aqui.
- [`Documentation/DECISIONS.md`](Documentation/DECISIONS.md) — todas as decisões aprovadas; o índice está em [`Documentation/Decisions/INDEX.md`](Documentation/Decisions/INDEX.md).
- [`Documentation/PROJECT_STATUS.md`](Documentation/PROJECT_STATUS.md) — o painel: em que pé o projeto está, sistema por sistema.
- [`Documentation/ROADMAP.md`](Documentation/ROADMAP.md) — etapas concluídas e pendentes.
- [`Documentation/ARCHITECTURE.md`](Documentation/ARCHITECTURE.md) e [`Documentation/Architecture/MAPA_DO_CODIGO.md`](Documentation/Architecture/MAPA_DO_CODIGO.md) — as camadas e onde mora cada sistema.
- [`Documentation/Workflows/`](Documentation/Workflows) — o fluxo de desenvolvimento e a equipe de agentes.
- [`CLAUDE.md`](CLAUDE.md) — as regras de trabalho, em versão curta.
- `/mu <pedido>` — a central de comando: a entrada para qualquer trabalho no jogo numa sessão aberta nesta pasta. `/mu-retomar` recupera o contexto no começo da sessão e `/mu-encerrar` registra o ponto de parada no fim.

## Status Atual

Em desenvolvimento ativo. O jogo abre, cria conta e personagem e salva o progresso; servidor e cliente cobrem combate, habilidades, itens, economia, party, guildas e os eventos clássicos em três mapas (Lorencia, Noria e Devias). O resumo atualizado do que funciona e do que falta está na seção 11 do [`GDD`](Documentation/GDD.md).
