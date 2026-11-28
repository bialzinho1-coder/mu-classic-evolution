# MU Classic Evolution

Recriação própria e independente de um MMORPG no estilo clássico do MU Online, inspirado nas versões **97d/99i**, construída do zero com cliente, servidor e protocolo próprios — sem reaproveitar código de projetos de terceiros.

> ⚠️ Projeto em fase de **estruturação inicial**. Nenhuma funcionalidade de gameplay foi implementada ainda.

## Visão Geral

O MU Classic Evolution busca reproduzir a sensação de jogo das versões clássicas do MU Online (progressão de nível, classes, evoluções clássicas), construindo toda a stack tecnológica de forma independente e moderna.

Documentação completa das decisões, arquitetura e plano de desenvolvimento está na pasta [`Documentation/`](Documentation/README.md).

## Estrutura do Projeto

| Pasta | Finalidade |
|---|---|
| [`Client/`](Client) | Cliente do jogo, desenvolvido em **Godot 4.x** (edição Mono/C#). |
| [`Server/`](Server) | Servidor de jogo independente, desenvolvido em **C#/.NET**. |
| [`Database/`](Database) | Scripts, schemas e migrações do banco de dados. |
| [`Documentation/`](Documentation/README.md) | Documentação técnica e de decisões do projeto. |
| [`Research/`](Research) | Pesquisas técnicas que embasam as decisões do projeto (ex: `TECHNICAL_RESEARCH.md`). |
| [`Tools/`](Tools) | Ferramentas auxiliares de desenvolvimento (editores, scripts, geradores). |

## Tecnologias

- **Cliente:** Godot 4.7.2 (Mono/C#)
- **Servidor:** .NET SDK 10.0 (C#)
- **Banco de dados:** PostgreSQL (confirmado — ver [`Documentation/DECISIONS.md`](Documentation/DECISIONS.md))
- **Protocolo de rede:** protocolo próprio (especificado — ver [`Documentation/PROTOCOL.md`](Documentation/PROTOCOL.md))
- **Controle de versão:** Git

## Documentos do Projeto

- [`Documentation/DECISIONS.md`](Documentation/DECISIONS.md) — decisões técnicas aprovadas e pendentes.
- [`Documentation/ARCHITECTURE.md`](Documentation/ARCHITECTURE.md) — separação entre cliente, servidor e banco de dados.
- [`Documentation/ROADMAP.md`](Documentation/ROADMAP.md) — etapas planejadas de desenvolvimento.
- [`Research/TECHNICAL_RESEARCH.md`](Research/TECHNICAL_RESEARCH.md) — registro de pesquisas sobre OpenMU e MU Linux 97K.

## Status Atual

**Etapa 1 — Estruturação Oficial** (em andamento): ambiente de desenvolvimento preparado e estrutura de documentação criada. Nenhum código de gameplay, dependência adicional ou repositório externo foi incorporado ainda.
