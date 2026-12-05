# DEC-136 — Modelo de governança e tomada de decisões

| Campo | Valor |
|---|---|
| **Identificador** | DEC-136 |
| **Título** | Modelo de governança e tomada de decisões |
| **Status** | APROVADA |
| **Data** | 2026-12-05 (proposta) · 2026-12-05 (decisão) |
| **Substitui / substituída por** | Completa a decisão #135 (equipe de agentes e fluxo de trabalho); não substitui nenhuma |

## Contexto

A decisão #135 criou a equipe de agentes, o `CLAUDE.md` e o fluxo de 8 fases. Ela já pedia autorização do usuário para mudança relevante de arquitetura ou de escopo, conflito com decisão aprovada e gasto de créditos, mas não dizia de forma completa quem decide cada tipo de coisa, nem dava um formato ao registro das decisões estratégicas. As 135 decisões anteriores estão numa tabela única em `DECISIONS.md`, em que decisões de produto e registros de entrega dividem a mesma numeração.

## Problema

Estabelecer oficialmente quem tem autoridade sobre cada tipo de decisão, como uma decisão estratégica é apresentada, registrada e protegida, e o que o Game Director reporta ao fim de cada etapa.

## Alternativas

### A — Manter só as regras da decisão #135

- **Prós:** nenhum trabalho adicional; menos documentos.
- **Contras:** a fronteira entre o que é do Diretor e o que é do Game Director fica implícita; decisões estratégicas continuam sem registro de alternativas e de quem decidiu.

### B — Governança em três categorias, com registro DEC daqui para a frente (pedido do Diretor, com os ajustes recomendados)

Hierarquia Diretor → Game Director → Especialistas; categorias A (estratégica), B (técnica) e C (operacional); um arquivo por decisão estratégica a partir da #136; seis estados; apresentação em sete pontos, uma decisão por vez; relatório de gestão ao fim de cada etapa importante.

- **Prós:** deixa explícito o que exige aprovação; registra alternativas e motivos; protege o que já foi aprovado; preserva a numeração e os documentos existentes.
- **Contras:** um arquivo a mais por decisão estratégica; exige disciplina para classificar; a fronteira de "mecânicas principais" precisa de uma regra própria para não travar o trabalho.

### C — A alternativa B, convertendo também as 135 decisões antigas em arquivos DEC

- **Prós:** todo o histórico no mesmo formato.
- **Contras:** caro; obrigaria a reescrever histórico aprovado, o oposto do que a governança quer proteger; muitas das 135 são registros de entrega, não decisões estratégicas.

## Recomendação técnica

Alternativa **B**, do Game Director, com cinco ajustes ao texto original do pedido:

1. Implementar uma mecânica **igual ao original é categoria B**, coberta pelo padrão "como no original" já aprovado; **desviar do original, ou escolher onde ele não resolve, é categoria A**. Sem isso, toda mecânica pediria aprovação.
2. Biblioteca auxiliar é B, mas **sobe para A** se for paga, tiver licença restritiva ou trocar uma tecnologia aprovada.
3. **Gasto de créditos pagos** continua pedindo o "sim" do Diretor em qualquer categoria.
4. **Commit e push** continuam esperando o "sim" do Diretor, inclusive em trabalho de categoria C.
5. As decisões #1 a #135 **não são convertidas**; o documento de governança traz a equivalência entre as marcas antigas e os estados novos.

## Impactos

- **No jogo:** nenhum.
- **No código:** nenhum. Mudam documentos, as definições dos agentes e as skills.
- **Em decisões aprovadas:** nenhuma é revista. A regra de "quando pedir autorização" da decisão #135 passa a ser expressa pelas categorias.
- **Em custo e prazo:** um registro a mais por decisão estratégica; menos idas e vindas, porque as decisões chegam uma por vez e com alternativas.

## Consequências de não decidir agora

O trabalho seguiria com as regras da decisão #135. Faltaria a fronteira clara entre o que é do Diretor e o que é do Game Director e o registro formal das próximas decisões estratégicas.

## Decisão do Diretor

**Aprovada em 2026-12-05.** O Diretor pediu o modelo ("quero estabelecer oficialmente como as decisões do MU Classic Evolution serão tomadas"; "a partir daí, esse será o modelo oficial de governança"), recebeu a proposta com os cinco ajustes acima e respondeu: **"Aprovo"**.

O modelo em vigor está em [`../Workflows/GOVERNANCA.md`](../Workflows/GOVERNANCA.md).
