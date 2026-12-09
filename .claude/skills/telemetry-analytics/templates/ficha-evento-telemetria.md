# Ficha de evento de telemetria — `<nome.do.evento>`

> Uma ficha por evento estruturado ou métrica. Proposta, não implementação: a forma de gravar e a ferramenta são do `software-architect`. Dado pessoal e dependência nova vão ao Diretor.

| Campo | Preencher |
|---|---|
| Nome | `area.acao` (ex.: `pvp.abate`) |
| Tipo | Evento estruturado / métrica (contador, medidor, histograma) / já está no banco |
| Pergunta que responde | Uma frase por pergunta, cada uma com a skill e a linha que a pede |
| Decisão que vai informar | O que muda se a resposta for X ou Y |
| Quando dispara | O acontecimento exato e **depois de qual gravação** |
| Onde nasce no código | `arquivo:linha` conferido nesta tarefa; o que falta para ter cada campo |
| Quem lê | Agente ou papel; com que frequência |

## Campos

| Campo | Tipo | Origem no código (variável, arquivo:linha) | Dado pessoal? | Obrigatório? |
|---|---|---|---|---|
| quando | instante UTC | relógio do servidor | não | sim |
| … | | | | |

## Volume e custo

| Item | Valor ou símbolo |
|---|---|
| Ocorrências por jogador por hora | símbolo se não medido |
| Ocorrências por dia com N jogadores | |
| No caminho do golpe? | sim / não; o que já é consultado ali |
| Guarda tudo ou amostra | evento de valor (tudo) / alta frequência (amostra de X%) |
| Custo a medir | p99 do passo antes e depois |

## Privacidade e retenção

- Campos que identificam pessoa:
- Finalidade de cada um:
- Prazo de guarda proposto (pergunta, não decisão):
- Levar a especialista: sim / não, e o quê

## Plano de leitura

| Pergunta | Agregação | Corte (faixa, classe, horário, coorte) | n mínimo por célula | O que **não** se conclui |
|---|---|---|---|---|
| | | | | |

## Riscos e confusões

- O que mais explica o número:
- Como o próprio registro pode mentir (registrar antes de gravar, perder evento):

## Encaminhamento

- Ferramenta e armazenamento → `software-architect`
- Implementação → `backend-multiplayer-engineer` (`implementar-funcionalidade`)
- Dado pessoal ou dependência nova → `decisao-estrategica`
