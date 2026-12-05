---
name: decisao-estrategica
description: Apresenta ao Diretor do Projeto uma decisão estratégica (categoria A) do MU Classic Evolution no formato de sete pontos, uma por vez, e mantém o registro DEC com o estado correto. Use quando algo exigir a aprovação do Diretor - classes, mecânicas principais, progressão, combate, identidade visual, sistemas fundamentais, arquitetura ou escopo - e quando ele aprovar, rejeitar ou rever uma decisão.
argument-hint: "[tema da decisão]"
---

# Decisão estratégica

O modelo completo está em `Documentation/Workflows/GOVERNANCA.md`. Esta skill é o passo a passo.

## 1. É mesmo categoria A?

- Mecânica igual ao original: é B, coberta pelo padrão já aprovado. Não pergunte.
- Desvio do original, ou escolha que o original não resolve: é A.
- Biblioteca paga, com licença restritiva ou que troque tecnologia aprovada: é A.
- A documentação, o código ou uma decisão anterior já respondem? Então não há decisão a pedir: cite a fonte e siga.
- Na dúvida entre duas categorias, vale a mais alta.

## 2. Preparar

1. Ache no `Documentation/Decisions/INDEX.md` as decisões relacionadas e leia só essas linhas de `DECISIONS.md`.
2. Levante as alternativas reais (duas ou três). Se precisar, consulte o `mu-game-designer` (como é no original) e o `software-architect` (custo e impacto).
3. Registre: copie `Documentation/Decisions/MODELO_DEC.md` para `DEC-<n>_<tema>.md` com o próximo número livre, preencha tudo menos "Decisão do Diretor", e acrescente uma linha em "Decisões Propostas" do `DECISIONS.md` com o estado e o link.

Estados antes da resposta: PROPOSTA (levantada) → EM ANÁLISE (alternativas em estudo) → AGUARDANDO APROVAÇÃO (apresentada).

## 3. Apresentar, nesta ordem

1. **O que precisamos decidir.**
2. **Por que essa decisão é necessária.**
3. **Quais são as alternativas.**
4. **Vantagens e desvantagens** de cada uma.
5. **Impactos no projeto** (jogo, código, decisões aprovadas, custo).
6. **Recomendação da equipe**, com o motivo. Se os especialistas discordaram, mostre as duas posições.
7. **Consequências de não decidir agora.**

Regras:

- **Uma decisão por vez.** Se há outras, diga quantas faltam e apresente a seguinte só depois da resposta.
- Seja direto sobre o que você recomenda, inclusive quando contraria a ideia inicial do Diretor. Recomendação não é aprovação.
- Termine com a pergunta e as opções.
- Continue o trabalho que não depende da resposta.

## 4. Depois da resposta

| Resposta do Diretor | O que fazer |
|---|---|
| Aprovou explicitamente | Estado APROVADA; preencha "Decisão do Diretor" com a data e as palavras dele; mova a linha para a tabela de "Decisões Aprovadas" do `DECISIONS.md` |
| Rejeitou | Estado REJEITADA, com o motivo; a linha vai para a tabela marcada como rejeitada; o número não é reaproveitado |
| Pediu mudança | Volte a EM ANÁLISE, ajuste e reapresente |
| Não respondeu, ou respondeu algo ambíguo | Continua AGUARDANDO APROVAÇÃO. **Não aprove por conta própria** |

Se a decisão revê uma anterior: a anterior recebe a marca SUBSTITUÍDA com o número da nova; o texto dela não é reescrito.

No fim, rode `python Tools/Docs/gerar_indice_decisoes.py`.
