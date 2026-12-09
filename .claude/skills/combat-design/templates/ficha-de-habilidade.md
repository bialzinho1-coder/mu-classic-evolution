# Ficha de habilidade / alteração de combate — <nome> (<id>)

> **Anexo:** quando houver proposta de mecânica ou mudança de regra, esta ficha é ANEXO da ficha de proposta de `mmorpg-game-design` ([`../../mmorpg-game-design/templates/ficha-proposta-mecanica.md`](../../mmorpg-game-design/templates/ficha-proposta-mecanica.md)), onde moram o filtro das dez perguntas e os impactos; sozinha, serve só para analisar o que existe.

> Ficha da skill `combat-design`. Uma ficha por habilidade ou regra. Campo desconhecido = "não definido" ou "hipótese", nunca em branco. A ficha é proposta: só vale depois do "sim" do Diretor quando for categoria A.

## 1. Identificação
- Classe / evolução:
- Nova ou alteração? Se alteração: id atual e arquivo:linha (`P/SkillCatalog.cs:__`, `P/BuffEffectCatalog.cs:__`, ...)
- Papel da classe que a habilidade serve (documento de origem):
- Intenção em uma frase:

## 2. No original (`pesquisar-mecanica-mu`)
- Existe no original? Versão:
- Regra do original (Confirmado [fonte] / Hipótese [motivo]):
- Diferença proposta e motivo (vazio se igual ao original):

## 3. Números
| Campo | Valor proposto | Valor atual (se alteração) | Fonte do número |
|---|---|---|---|
| Tipo (Básica, Área, Mobilidade, Buff, Avançada, Assinatura) | | | |
| Nível / atributo exigido | | | |
| MP (fixo ou % do máximo) | | | |
| AG (fixo ou % do máximo) | | | |
| Recarga base (real com Agi ≥ 50 = metade) | | | |
| Alcance (35 / 60 / 70) e formato | | | |
| Dano próprio e multiplicador | | | |
| Controle: tipo, duração (≤ 1,5 s), condição | | | |
| Cura / buff: efeito, magnitude, duração, alvo (próprio/grupo) | | | |
| Comportamento no PvP (vale igual? redução? só em evento?) | | | |

## 4. Impacto medido (`pvp-balancing`)
| Medida | Antes | Depois | Como foi calculado |
|---|---|---|---|
| TTK do par típico (com e sem SD) | | | |
| Burst em 6 s ÷ (SD + HP) | | | |
| Segundos de controle por minuto (sozinho / com o grupo) | | | |
| Cura efetiva por minuto | | | |
| Efeito em 1x1 / grupo / massa | | | |

## 5. Counterplay e legibilidade
| Efeito | Resposta do oponente | Quem tem a resposta | Custo da resposta | O que o oponente precisa ver, e quando (`game-feel-juice`) |
|---|---|---|---|---|

## 6. Onde mora e como se testa
- Arquivos do servidor que mudam:
- Teste automatizado de regra (nome, o que falha antes):
- Verificação ao vivo necessária (o que P-09 deixa sem cobertura):
- Espelho no cliente offline (P-12)?
- Divergências da auditoria (H-n) que a habilidade toca:

## 7. Filtro das dez perguntas (`mmorpg-game-design`)
Resposta curta para cada uma; as que falham, com justificativa ou recomendação de descarte.

## 8. Decisão
- Categoria (A/B/C) e motivo:
- Decisões citadas:
- Riscos e sinais a monitorar:
- Encaminhamento: `decisao-estrategica` / `implementar-funcionalidade` / `pvp-playtesting`
