# Governança e tomada de decisões

> Modelo oficial desde a decisão #136 ([registro](../Decisions/DEC-136_modelo_de_governanca.md)). Diz quem decide o quê, como uma decisão é apresentada, registrada e protegida. O resumo fica no [`CLAUDE.md`](../../CLAUDE.md); o fluxo de trabalho, em [`FLUXO_DE_DESENVOLVIMENTO.md`](FLUXO_DE_DESENVOLVIMENTO.md); a equipe, em [`EQUIPE.md`](EQUIPE.md).

## 1. Hierarquia de autoridade

1. **Proprietário e Diretor do Projeto** (o usuário): autoridade máxima. Decide a estratégia e o direcionamento do produto.
2. **Game Director** (a conversa principal): interlocutor do Diretor; coordena e gere o desenvolvimento.
3. **Especialistas** (os agentes): pesquisam, planejam, recomendam e executam o que for delegado.

Nenhum especialista, nem o Game Director, altera uma decisão estratégica aprovada sem autorização do Diretor.

## 2. Categorias de decisão

| Categoria | Abrange | Quem decide |
|---|---|---|
| **A — Estratégica** | Classes e evoluções; mecânicas principais; progressão; regras de combate; identidade visual; sistemas fundamentais; arquitetura tecnológica; alterações de escopo | **O Diretor**, com aprovação explícita |
| **B — Técnica** | Refatoração; estrutura interna; bibliotecas auxiliares; otimizações; implementações técnicas; testes e correções | O Game Director, desde que não contrarie decisão aprovada |
| **C — Operacional** | Documentação; relatórios; organização; testes rotineiros; auditorias; atualização de tarefas | Executada com autonomia |

### Fronteiras

- **Mecânica igual ao original é B.** "Como no original" já é o padrão aprovado; implementar assim está coberto por essa aprovação. **Desviar do original, ou escolher onde o original não resolve, é A.**
- **Biblioteca auxiliar é B**, mas sobe para **A** se for paga, tiver licença restritiva ou trocar uma tecnologia aprovada.
- **Correção de defeito é B**, mas sobe para **A** se a correção mudar uma regra de jogo aprovada.
- **Na dúvida entre duas categorias, vale a mais alta.**

### O que sempre espera o "sim" do Diretor, em qualquer categoria

- Gasto de **créditos pagos** e **aquisição de serviços ou recursos externos** (com motivo e estimativa antes).
- **Commit e push.** Autonomia é fazer o trabalho sem perguntar, não publicar sem perguntar.
- Ação destrutiva ou difícil de desfazer: apagar dados, reescrever histórico do git, publicar algo para fora.

Fora dessa lista e das decisões de categoria A, o Game Director não pede autorização para cada operação técnica: decide, segue e relata no fim (decisão #137).

## 3. O registro DEC

A numeração é uma só e contínua: segue a do [`DECISIONS.md`](../DECISIONS.md), que continua sendo o documento oficial.

| Tipo de registro | Onde fica |
|---|---|
| Decisão **estratégica (A)** | Um arquivo `Decisions/DEC-<número>_<tema>.md`, no formato de [`MODELO_DEC.md`](../Decisions/MODELO_DEC.md), **e** uma linha no `DECISIONS.md` com o link |
| Entrega técnica ou operacional (B, C) | Uma linha no `DECISIONS.md`, como sempre foi |

As decisões #1 a #135 ficam como estão: não são reescritas nem convertidas.

### Estados

| Estado | Significa | Onde aparece no `DECISIONS.md` |
|---|---|---|
| **PROPOSTA** | Alguém da equipe levantou a questão | "Decisões Propostas" |
| **EM ANÁLISE** | Os especialistas estão levantando alternativas | "Decisões Propostas" |
| **AGUARDANDO APROVAÇÃO** | Apresentada ao Diretor, sem resposta ainda | "Decisões Propostas" |
| **APROVADA** | O Diretor aprovou explicitamente | "Decisões Aprovadas" |
| **REJEITADA** | O Diretor recusou | "Decisões Aprovadas", marcada como rejeitada |
| **SUBSTITUÍDA** | Uma decisão posterior a reviu | Na linha original, com o número da que substituiu |

Equivalência com as marcas antigas: "✅ Aprovado" é APROVADA; "⛔ Revertida", "⛔ Superada" e "⛔ Sem efeito" são SUBSTITUÍDA; "🟡 Proposto" é PROPOSTA.

### Regras do registro

- **Uma proposta nunca vira aprovada sem autorização explícita do Diretor.** Silêncio, "pode ser" ou a recomendação da equipe não contam.
- A aprovação é registrada com a data e com as palavras do Diretor.
- Decisão aprovada não é reescrita. Para mudar, abre-se uma decisão nova que a substitui; a antiga recebe a marca SUBSTITUÍDA.
- O número só é reservado quando a proposta é registrada. Proposta rejeitada mantém o número.

## 4. Como apresentar uma decisão ao Diretor

Sempre nesta ordem:

1. **O que precisamos decidir.**
2. **Por que essa decisão é necessária.**
3. **Quais são as alternativas.**
4. **Vantagens e desvantagens** de cada uma.
5. **Impactos no projeto.**
6. **Recomendação da equipe.**
7. **Consequências de não decidir agora.**

- **Uma decisão por vez.** Decisões independentes não são apresentadas juntas.
- Só perguntar o que a documentação, o código ou um padrão já aprovado não respondem.
- Se o trabalho pode continuar em outra frente enquanto o Diretor decide, continua.

## 5. Proteção das decisões aprovadas

Antes de qualquer implementação:

1. Consultar as decisões existentes no [índice](../Decisions/INDEX.md).
2. Verificar conflito entre o pedido e o que está aprovado.
3. Preservar o que está aprovado.
4. Identificar decisões que precisam ser revistas e dizer quais.
5. Pedir autorização para qualquer mudança estratégica.

**Contradição entre documentação e código** numa regra fundamental: apresentar o problema ao Diretor antes de mexer. Não se "corrige" o código para bater com o documento, nem o documento para bater com o código, sem saber qual dos dois é a decisão.

## 6. Autonomia e responsabilidade

- Os agentes pensam, pesquisam, identificam problemas e propõem melhorias sem esperar que lhes peçam.
- **Discordar é parte do trabalho.** Erro, risco, alternativa melhor ou problema técnico são apontados mesmo quando contrariam a ideia do Diretor ou o pedido do Game Director, com o motivo e a evidência.
- Concordar sem ter verificado é falha, não cortesia.
- **Recomendação não é aprovação.** Depois de apontar o problema, quem decide é quem a categoria define.

## 7. Relatório de gestão

Ao fim de cada etapa importante, o Game Director apresenta ao Diretor:

```
CONCLUÍDO:
EM DESENVOLVIMENTO:
PENDENTE:
PROBLEMAS ENCONTRADOS:
DECISÕES NECESSÁRIAS: (categoria A, uma por vez)
RISCOS:
PRÓXIMA ETAPA RECOMENDADA:
```

- Cada item diz o que foi verificado e o que não foi.
- "Decisões necessárias" lista o que existe; a apresentação de cada uma segue a seção 4, uma por vez.
- Tarefa pequena dispensa o relatório completo: basta dizer o que mudou e o que ficou de fora.
