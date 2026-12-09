# Modelo de skill de conhecimento

> Padrão da biblioteca de skills especializadas (missão do Diretor de 2026-12-09). Vale para as skills de **conhecimento** (o que um agente precisa saber para fazer bem um tipo de trabalho). As skills de **procedimento** que já existiam (`mu`, `planejar-funcionalidade`, `implementar-funcionalidade`, `revisar-codigo` etc.) seguem o formato delas e não são reescritas.
>
> Catálogo: [`CATALOGO.md`](CATALOGO.md) · Quem usa o quê: [`MATRIZ_AGENTES_SKILLS.md`](MATRIZ_AGENTES_SKILLS.md) · Como manter: [`MANUTENCAO.md`](MANUTENCAO.md)

## 1. Pasta

```
.claude/skills/<nome>/
  SKILL.md                    obrigatório, no máximo ~200 linhas (o limite do Claude Code é 500)
  references/fundamentos.md   o conhecimento extenso: conceitos, referências de mercado, fontes
  references/<tema>.md        só quando um assunto pede página própria
  examples/<caso>.md          pelo menos um caso trabalhado, aplicado ao projeto
  checklists/validacao.md     a lista de conferência de uma entrega feita com a skill
  templates/<ficha>.md        só quando a skill produz um documento de formato fixo
```

O `SKILL.md` é o que entra no contexto do agente. Tudo o que é longo fica nos arquivos de apoio, e o `SKILL.md` diz **quando** ler cada um ("leia `references/x.md` quando for fazer Y"). Um agente nunca deve precisar ler a pasta inteira para uma tarefa comum.

## 2. Cabeçalho (frontmatter)

```yaml
---
name: <igual ao nome da pasta, minúsculas e hífen>
description: <o caso de uso primeiro, em uma frase; depois quando usar. Até ~400 caracteres>
user-invocable: false        # skills de conhecimento não aparecem no menu "/"
---
```

- Não usar `disable-model-invocation: true` (impediria o pré-carregamento nos agentes).
- Não usar `context: fork` (skill de orientação não devolve nada útil num subagente à parte).
- Campo desconhecido é ignorado em silêncio: conferir a grafia.

## 3. Seções do `SKILL.md`, nesta ordem

Os 22 itens pedidos pelo Diretor estão distribuídos assim (o número entre colchetes é o item do pedido):

| Seção | O que traz | Itens |
|---|---|---|
| **Identificação** | Tabela: nome, o que é em uma linha, agentes responsáveis, última revisão, versão | 1, 2, 6, 21 |
| **Finalidade** | O problema que a skill resolve para o projeto, em 3 a 5 linhas | 3 |
| **Use quando / Não use quando** | Gatilhos concretos e os casos em que outra skill é a certa (com o nome dela) | 4, 5 |
| **Estado no projeto** | O que está **aprovado** (número da decisão), o que está **implementado** (arquivo), o que **não existe** e o que **espera decisão do Diretor**. É a fonte de verdade local: aponta para os documentos oficiais, não os repete | 13 |
| **Fundamentos** | Os conceitos sem os quais o agente erra. Curto; o resto em `references/fundamentos.md` | 7 |
| **Procedimento** | Passos numerados, cada um com o que produzir | 10 |
| **Como analisar** | O método: que perguntas fazer, que números levantar, como comparar alternativas | 11 |
| **Boas práticas e erros comuns** | Em pares: o erro, por que acontece, o que fazer | 8, 14 |
| **Riscos** | Técnicos e comerciais, com o sinal que antecipa cada um | 15 |
| **Qualidade, aceitação e métricas** | O que distingue um trabalho bom; quando está pronto; o que medir depois | 16, 18, 19 |
| **Arquivos de apoio** | Lista com "leia quando…": referências de mercado, exemplos, checklist, modelos | 9, 12, 17 |
| **Fontes** | Os relatórios de pesquisa e documentos usados; as fontes externas ficam na bibliografia do relatório | 20 |
| **Histórico** | Data, o que mudou, por quê | 22 |

## 4. Regras de escrita

1. **Ensinar a fazer.** Cada skill precisa deixar o agente capaz de produzir algo verificável (uma análise, uma ficha, um plano de teste, um parecer). Definição de conceito sozinha não serve.
2. **Ancorar no projeto.** Citar o sistema real: decisão pelo número, arquivo pelo caminho. O que a skill afirma sobre o jogo tem de bater com `Documentation/DECISIONS.md` e com o código; na dúvida, vale o que está aprovado.
3. **Não decidir pelo Diretor.** A skill ensina método e critério. Não fixa regra de jogo nova, não fixa valor de balanceamento e não trata como aprovado o que não tem decisão. Sistema sem decisão aparece em "Estado no projeto" como **não aprovado** e toda proposta sobre ele é decisão de categoria A (skill `decisao-estrategica`).
4. **Filtro de design.** Toda skill de design manda passar a proposta pelas dez perguntas do filtro (`mmorpg-game-design`) antes de ir ao Diretor.
5. **Outros jogos são estudo.** Referência de mercado descreve o padrão e o problema, com a fonte e a época (clássico ou moderno). Nada de reproduzir conteúdo protegido (skill `ip-independence`).
6. **Confirmado ou Hipótese.** Dado de outro jogo sem fonte é hipótese e vem marcado assim. Número só com fonte.
7. **Sem repetir.** Se outra skill ou um documento oficial já diz, apontar para lá.
8. **Português**, frases diretas, termos do projeto. Nomes de skill em inglês como o Diretor escreveu.

## 5. Conferência de uma skill antes de entrar no catálogo

- [ ] `name` igual à pasta; `description` começa pelo caso de uso; cabeçalho válido.
- [ ] `SKILL.md` com até ~200 linhas e as 13 seções.
- [ ] Todo arquivo citado em "Arquivos de apoio" existe, e todo arquivo da pasta é citado.
- [ ] "Estado no projeto" confere com as decisões e com o código (números e caminhos abertos e conferidos).
- [ ] Nenhuma regra nova de jogo e nenhum valor de balanceamento fixado.
- [ ] Pelo menos um exemplo trabalhado com dados do projeto.
- [ ] Checklist de validação com itens que se respondem com sim ou não.
- [ ] Fontes apontam para um relatório de pesquisa existente ou para documento oficial.
- [ ] Um agente que nunca viu o projeto consegue executar o procedimento só com a skill e os arquivos que ela cita (teste de uso, registrado em [`VALIDACAO.md`](VALIDACAO.md)).
