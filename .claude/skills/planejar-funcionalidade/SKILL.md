---
name: planejar-funcionalidade
description: Planeja uma funcionalidade do MU Classic Evolution antes de qualquer código - escopo, o que já existe, como é no original, arquivos envolvidos, riscos e critérios de aceitação. Use quando o usuário pedir um sistema ou mecânica nova (ex. "desenvolva o sistema de inventário").
argument-hint: "[funcionalidade]"
---

# Planejar uma funcionalidade

Fases 1 a 3 do fluxo (Planejamento, Análise técnica, Proposta). Nada de código nesta skill.

## 1. Entender o pedido

- Escreva em uma frase o que o jogador vai conseguir fazer quando estiver pronto.
- Meça o tamanho (pequeno, médio, grande) pela tabela do `CLAUDE.md`. Se for pequeno, pule esta skill e faça.

## 2. Consultar o que existe

- `Documentation/Decisions/INDEX.md`: decisões sobre o assunto. Leia só as linhas necessárias de `DECISIONS.md`.
- `Documentation/Architecture/MAPA_DO_CODIGO.md`: o sistema já existe? Em parte?
- "Decisões Pendentes" em `DECISIONS.md` e o `ROADMAP.md`: isso já estava previsto?
- Busque no código pelo nome do sistema antes de concluir que não existe.

## 3. Chamar só quem é preciso

| Dúvida | Especialista |
|---|---|
| Como é no MU original, quais números | `mu-game-designer` |
| Onde mora, contrato de rede, impacto no banco | `software-architect` |
| Precisa de modelo, animação ou peça nova | `character-3d-specialist` (só para estimar) |
| Precisa de efeito visual novo (habilidade, golpe, item) | `vfx-specialist` (só para estimar) |

As duas primeiras consultas são independentes e podem rodar ao mesmo tempo. Dê a cada um o pedido completo e o que você já achou.

## 4. Montar a proposta

```
OBJETIVO: (o que o jogador passa a poder fazer)
JÁ EXISTE: (arquivos e decisões)
COMO É NO ORIGINAL: (Confirmado / Hipótese)
SOLUÇÃO: (servidor, mensagens, cliente, visual)
ARQUIVOS ENVOLVIDOS: (e o dono de cada um)
ORDEM DO TRABALHO: (o que pode ser paralelo e o que não pode)
RISCOS:
CRITÉRIOS DE ACEITAÇÃO: (verificáveis: "ao fazer X, acontece Y")
CONFLITO COM DECISÃO APROVADA: (nenhum, ou qual e o que precisa ser revisto)
DECISÕES DE CATEGORIA A: (nenhuma, ou a lista — apresentadas uma por vez)
FORA DO ESCOPO:
CUSTO: (créditos pagos, se houver)
```

## 5. Classificar e autorizar

Classifique cada escolha da proposta pelas categorias da governança (`Documentation/Workflows/GOVERNANCA.md`):

- **A — estratégica** (desvio do original, classe, progressão, regra de combate, identidade visual, sistema fundamental, arquitetura, escopo): pare e use a skill `decisao-estrategica`, uma decisão por vez. A implementação espera a aprovação explícita do Diretor.
- **B — técnica**: decida, sem contrariar decisão aprovada, e siga.
- **C — operacional**: siga.

Gasto de créditos pagos espera o "sim" do Diretor em qualquer categoria. Sem nenhuma decisão A, siga para `implementar-funcionalidade`.
