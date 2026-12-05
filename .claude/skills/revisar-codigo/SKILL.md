---
name: revisar-codigo
description: Revisão independente de uma mudança no MU Classic Evolution - correção, regressões, regra de jogo no lugar certo, duplicação e testes. Use depois de implementar e antes de apresentar ao usuário, ou quando pedirem para revisar um diff ou commit.
argument-hint: "[commit, intervalo ou vazio para o diff atual]"
---

# Revisar código

## O que revisar

Sem argumento: `git diff` e `git status` (inclui arquivos novos). Com argumento: o commit ou intervalo indicado. Leia também o pedido original: revisão sem saber o que foi pedido só acha estilo.

## Perguntas, nesta ordem

1. **Faz o que foi pedido?** Compare com os critérios de aceitação.
2. **Onde quebra?** Para cada trecho novo: valor nulo, lista vazia, zero, negativo, limite, dois jogadores ao mesmo tempo, desconexão no meio.
3. **O servidor manda?** Alguma regra ficou só no cliente? O servidor confia em algo que o cliente enviou?
4. **Quebrou o que existia?** Mudou formato de mensagem, assinatura pública, coluna do banco, valor de catálogo?
5. **Duplicou?** Já existe `*Rules.cs`, catálogo ou método que faz isso?
6. **Tem teste?** O caminho normal e as recusas estão cobertos? O teste falharia se o código estivesse errado?
7. **Está simples?** Abstração sem segundo uso, opção que ninguém pediu, código morto.

## Como relatar

Um achado por linha, do mais grave para o menos:

```
[Bloqueia | Importante | Menor] arquivo:linha — situação concreta → o que acontece → o que deveria acontecer
```

- Só relate o que você consegue descrever com uma situação concreta.
- Separe **comprovado** (rodou, reproduziu) de **suspeita**.
- Gosto pessoal de estilo não é achado.
- Quem revisa não corrige o código revisado: devolve ao Director.

## Fechar

Diga o veredito (pode entregar, corrigir antes, bloqueado), o resultado dos testes com números e o que a revisão não cobriu.
