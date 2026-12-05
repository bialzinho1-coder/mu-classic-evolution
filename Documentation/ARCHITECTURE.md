# Arquitetura — MU Classic Evolution

Este documento descreve a separação de responsabilidades entre as três camadas do projeto. As três já estão implementadas e funcionando de ponta a ponta (ver o estado atual em [`GDD.md`](GDD.md) §11 e o histórico em [`DECISIONS.md`](DECISIONS.md)).

## Visão Geral

```
┌─────────────┐      protocolo próprio      ┌─────────────┐      SQL      ┌──────────────┐
│   Client    │ ◄─────────────────────────► │   Server    │ ◄───────────► │  Database    │
│  (Godot 4.x)│        (TCP cifrado)        │ (C#/.NET)   │               │ (PostgreSQL) │
└─────────────┘                              └─────────────┘               └──────────────┘
```

As três camadas são **independentes** entre si: cada uma pode ser desenvolvida, testada e versionada separadamente, comunicando-se apenas através de interfaces bem definidas (protocolo de rede entre Client e Server; acesso a dados entre Server e Database).

## Client (`/Client`)

- **Tecnologia:** Godot 4.7.2 (edição Mono/C#).
- **Responsabilidade:** renderização do mundo, interface do usuário, entrada do jogador, reprodução de áudio, e envio/recebimento de mensagens do protocolo de rede.
- **O que o Client NÃO faz:** não contém regras de jogo autoritativas (dano, drops, validação de progressão). Essas regras vivem no Server, para evitar que o cliente seja a fonte de verdade (prevenção de trapaça).

## Server (`/Server`)

- **Tecnologia:** C#/.NET (SDK 10.0).
- **Responsabilidade:** autoridade sobre o estado do jogo — autenticação, posição dos personagens, combate, economia, progressão de nível (1–400), classes e evoluções. É o único componente que fala diretamente com o banco de dados.
- **Independência:** por ser um servidor "independente" (decisão aprovada), não reaproveita código-fonte de outros emuladores (ex.: OpenMU); pesquisas sobre esses projetos servem apenas como referência de leitura do comportamento esperado, nunca como base de código (decisões #54 e #56 em [`DECISIONS.md`](DECISIONS.md)).

## Database (`/Database`)

- **Tecnologia:** PostgreSQL (✅ confirmado — decisão #20 em [`DECISIONS.md`](DECISIONS.md)).
- **Responsabilidade:** persistência de contas, personagens, itens, e demais dados de longa duração. Acessado exclusivamente pelo Server — o Client nunca acessa o banco diretamente. O esquema é criado pelas migrações do Entity Framework, que ficam dentro do servidor (`Server/src/MuClassicEvolution.Server.Persistence/Migrations`); a pasta `/Database` da raiz está vazia hoje.

## Como o código está organizado de fato

A divisão em projetos, onde ficam as regras do jogo, quais arquivos o cliente compartilha com o servidor e onde mora cada sistema estão em [`Architecture/MAPA_DO_CODIGO.md`](Architecture/MAPA_DO_CODIGO.md). Dois pontos que este resumo não mostra: as regras e os catálogos do jogo ficam no projeto `Server.Persistence` (não só o acesso ao banco), e o cliente compila os mesmos arquivos de regra do servidor por vínculo — para mostrar e prever, nunca para decidir.

## Protocolo de Comunicação

O projeto usa um **protocolo próprio**, especificado em [`PROTOCOL.md`](PROTOCOL.md) (decisão #21): TCP, handshake ECDH+assinatura, pacotes cifrados com AEAD. Ele é a única via de comunicação entre Client e Server.

## Por que essa separação?

- **Segurança:** o Server, como autoridade única sobre o estado do jogo, reduz a superfície de trapaças client-side.
- **Independência tecnológica:** cada camada pode evoluir em seu próprio ritmo (ex.: trocar o banco de dados sem alterar o cliente).
- **Clareza de escopo:** facilita dividir o trabalho de desenvolvimento entre as pastas `Client/`, `Server/` e `Database/` sem acoplamento acidental.
