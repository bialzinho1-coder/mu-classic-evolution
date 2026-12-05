---
name: encerrar-sessao
description: Encerra uma sessão de trabalho do MU Classic Evolution deixando tudo limpo e o contexto transferido - estado do git, processos, dados de teste e um relatório de passagem para a próxima sessão. Use quando o usuário disser que vai parar, quando a conversa estiver longa demais, ou antes de trocar de assunto.
---

# Encerrar a sessão e passar o contexto

## 1. Conferir o estado

- `git status` e `git log origin/main..HEAD`: há algo sem commit ou sem push? Não faça commit por conta própria: pergunte.
- Processos que sobraram: servidor (`MuClassicEvolution.Server.Host`), janelas do jogo abertas por teste. O editor do Godot aberto pelo usuário não é seu: não feche.
- Dados de teste: contas, personagens e itens criados para teste apagados do banco; arquivo de lembrança de login de teste removido.
- Arquivos temporários de teste fora do repositório.

## 2. Escrever a passagem

Crie `Documentation/Reports/AAAA-MM-DD_passagem.md` (se já existe um do dia, acrescente uma seção):

```
# Passagem de sessão — AAAA-MM-DD

## Feito nesta sessão
- (#N) tema — commit abc1234

## Em andamento
- O quê, em que ponto parou, qual o próximo passo exato.
- Arquivos alterados e ainda sem commit.

## Decisões do usuário nesta sessão
- (o que ele aprovou, recusou ou pediu para adiar)

## Pendências e avisos
- (defeitos conhecidos, coisas não verificadas, créditos gastos)

## Para retomar
- Primeiro comando ou primeiro arquivo a abrir.
```

Regras do relatório:

- Só o que não está no código nem no git: o porquê, o ponto exato da parada, o que o usuário decidiu.
- Nada de senha, chave ou credencial de teste.
- Curto. Uma passagem longa não é lida.

## 3. Registrar o que é permanente

- Decisão tomada vai para `DECISIONS.md` (skill `atualizar-documentacao`), não só para a passagem.
- Preferência do usuário que vale para as próximas sessões vai para a memória do Claude.

## 4. Avisar o usuário

Diga em poucas linhas: o que ficou pronto, o que ficou pela metade, o que está sem commit, e por onde retomar.
