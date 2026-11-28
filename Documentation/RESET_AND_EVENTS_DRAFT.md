# Sistema de Reset e Eventos Clássicos — Rascunho (APROVADO → ver RESET_AND_EVENTS.md)

> ✅ **Status: APROVADO.** Este rascunho foi aprovado como está e promovido para [`RESET_AND_EVENTS.md`](RESET_AND_EVENTS.md) (decisões #16 e #17). Mantido aqui só como histórico.

## Sistema de Reset (decisão #14)

| Parâmetro | Proposta | Observação |
|---|---|---|
| Requisito | Nível 400 (máximo, decisão #5) + Zen suficiente | Sem requisito de quest, só nível + custo |
| Efeito no nível | Volta para nível 1 | — |
| Efeito nos pontos de atributo | Pontos distribuídos manualmente (STR/AGI/VIT/ENE) são **zerados** — redistribuídos do zero ao subir de novo | Padrão clássico |
| Bônus de Reset | +50 pontos de atributo **bônus fixos**, concedidos imediatamente a cada reset (cumulativo, não zera) | Compensa o regrind; número é só uma sugestão inicial |
| Custo em Zen | `custo = 500.000 × (contagem_de_resets + 1)` | Cresce a cada reset; fórmula simples, ajustável |
| Limite de resets | Nenhum (ilimitado) | Sem "Grand Reset" por enquanto — ver nota abaixo |
| Itens/equipamentos | Mantidos integralmente (não afeta inventário, equipamento, skills aprendidas) | — |
| Exibição | Contagem de resets visível no personagem (ex.: "Reset: 12") | Comum em todos os servidores clássicos |

**Nota:** não incluí um sistema de "Grand Reset" (reset dos resets, comum em MU moderno) — isso pareceria contrariar o espírito "sem complexidade extra" da decisão #8 (sem Master Level). Fica como uma possível pendência futura, não decidida agora.

## Eventos Clássicos (decisão #15)

### 1. Blood Castle
| Parâmetro | Proposta |
|---|---|
| Tipo | PvE instanciado, sob demanda (não tem horário fixo) |
| Entrada | Item consumível (ex.: "Bênção/Alma do Guardião") + faixa de nível (ex.: 7 faixas, como no clássico) |
| Duração | 10 minutos |
| Objetivo | Avançar por ondas de monstros até o Arcanjo (boss final); matar o boss ou deixá-lo fugir (duas recompensas diferentes) |
| Recompensa | Zen, joias (Bênção/Alma/Caos), chance de itens/equipamentos |
| Grupo | Solo ou grupo pequeno |

### 2. Devil Square
| Parâmetro | Proposta |
|---|---|
| Tipo | PvE instanciado, sob demanda |
| Entrada | Item consumível ("Convite do Diabo") + faixa de nível |
| Duração | 15–20 minutos |
| Objetivo | Sobreviver a ondas de monstros / atingir contagem mínima de abates |
| Recompensa | Zen, joias, experiência bônus, itens |
| Grupo | Até ~5 jogadores |

### 3. Chaos Castle
| Parâmetro | Proposta |
|---|---|
| Tipo | PvP, todos-contra-todos (battle royale) |
| Entrada | Automática para jogadores elegíveis online na faixa de nível, em horário fixo |
| Horário | Fixo, recorrente (ex.: a cada 3h) |
| Objetivo | Último jogador vivo na arena vence |
| Recompensa | Zen e itens para os melhores colocados (não só o vencedor) |

### 4. Castle Siege
| Parâmetro | Proposta |
|---|---|
| Tipo | PvP guild vs. guild, controle de território |
| Dependência | **Requer sistema de guildas** (ainda não detalhado no projeto — ver pendência) |
| Horário | Fixo, semanal |
| Objetivo | Guildas atacantes tentam destruir/capturar o castelo; guilda defensora (dona atual) protege |
| Recompensa | Posse do castelo (benefícios fiscais, NPC exclusivo, título) para a guilda vencedora |
| Complexidade | É o evento mais complexo dos 4 — pode ser a última etapa de implementação dentro do grupo de eventos |

## Pendências que isso revela

- ⬜ **Sistema de guildas** precisa existir antes do Castle Siege — ainda não há decisão/design sobre guildas no projeto.
- ⬜ Números exatos (custo de reset, duração/faixas de nível dos eventos, tamanho de grupo) são só sugestões — qualquer um pode ser ajustado.
- ⬜ Itens consumíveis de entrada (joias, convites) ainda não têm nome/design definidos para o nosso projeto (evitar copiar nomes exatos do MU oficial sem decisão explícita, como fizemos com as classes).
