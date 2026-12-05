---
name: atualizar-documentacao
description: Registra uma entrega na documentação do MU Classic Evolution - nova linha em DECISIONS.md, ROADMAP.md, PLANO_DE_CRIACAO.md, índice de decisões, pendências e mapa do código. Use no fim de toda entrega, antes de pedir a aprovação do commit.
argument-hint: "[número e tema da decisão]"
---

# Atualizar a documentação

Fase 7 do fluxo. Um agente só escreve estes arquivos, no fim da tarefa.

## Antes de escrever

- Leia o trecho que vai alterar. Nunca sobrescreva sem conferir.
- `DECISIONS.md` passa de 280 KB: não leia inteiro. Veja as últimas linhas da tabela para pegar o próximo número e o formato.
- Os documentos usam CRLF e acentos. Use a ferramenta de edição ou um script salvo em arquivo; texto colado no terminal estraga os acentos.

## O que registrar

| Documento | O que entra |
|---|---|
| `Documentation/DECISIONS.md` | Uma linha nova no fim da tabela "Decisões Aprovadas", logo antes de "## Decisões Propostas" |
| `Documentation/ROADMAP.md` | Uma linha `- [x]` no bloco em andamento, acima da linha da etapa anterior |
| `Documentation/PLANO_DE_CRIACAO.md` | Só para etapa de jogo: acrescentar `; tema ✅ (#N)` na era correspondente |
| `Documentation/Decisions/DEC-<N>_<tema>.md` | Só para decisão estratégica (categoria A): o registro completo, pela skill `decisao-estrategica`. A linha do `DECISIONS.md` traz o link |
| `Documentation/Decisions/INDEX.md` | Não editar à mão: `python Tools/Docs/gerar_indice_decisoes.py` |
| "Decisões Pendentes" em `DECISIONS.md` | Tirar o que a entrega resolveu; acrescentar o que ela deixou em aberto |
| `Documentation/Architecture/MAPA_DO_CODIGO.md` | Só se surgiu sistema, projeto ou pasta nova |
| `Documentation/GDD.md` | Só se mudou design |
| `Documentation/PROJECT_STATUS.md` (o painel) | `python Tools/Docs/painel_status.py --atualizar` para as contagens e decisões; à mão, só o que a entrega mudou: o sistema (status, implementado, pendente, última validação com a prova), problemas abertos ou corrigidos, etapa do roadmap, e a data no topo. A seção de continuidade é da skill `mu-encerrar` |

## Formato da linha de decisão

```
| N | **Título curto** (pedido do usuário, com as palavras dele entre aspas). **Causa**: … **O que mudou**: … **Medido ao vivo**: … **Fica pra depois**: … Testes: … |
```

- O pedido, a causa, a mudança, a medição e o que ficou de fora, nessa ordem.
- Números do teste real. O que não foi testado é dito como não testado.
- Decisão revista não é reescrita: a nova linha diz qual revê, e a antiga recebe a marca de revista.

## Não fazer

- Não criar documento novo quando um existente cobre o assunto.
- Não mover nem renomear documento: há referências a eles no código e em outros documentos.
- Não registrar como feito o que só foi planejado. No painel, nenhum sistema muda para "Funcionando" sem a decisão ou o teste que prova.
- Não copiar para o painel o que já está no roadmap ou no `DECISIONS.md`: o painel resume e aponta.
- Não registrar como aprovada uma decisão que o Diretor não aprovou explicitamente. Proposta fica em "Decisões Propostas", com o estado dela.

## Fechar

1. Rode `python Tools/Docs/gerar_indice_decisoes.py` e depois `python Tools/Docs/painel_status.py --atualizar`.
2. Confira com `git diff --stat -- Documentation` que só mudou o esperado.
3. Entregue ao Director a lista de documentos alterados. O commit espera o "sim" do usuário.
