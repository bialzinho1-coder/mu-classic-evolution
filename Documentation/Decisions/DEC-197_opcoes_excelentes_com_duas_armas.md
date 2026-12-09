# DEC-197 — Opções Excelentes com duas armas: "Chance de Excelente" e "Dano + nível/20" somam

| Campo | Valor |
|---|---|
| **Identificador** | DEC-197 |
| **Título** | Com duas armas, "Chance de Excelente" e "Dano + nível/20" das duas somam |
| **Status** | APROVADA |
| **Data** | 2026-12-09 (da proposta) · 2026-12-09 (da decisão) |
| **Substitui / substituída por** | — |

## Contexto

A decisão #194 (2026-12-09) pôs duas armas na mão do Dark Knight e do Magic Gladiator, como no original. O levantamento (`Documentation/Reports/2026-12-09_duas_armas/LEVANTAMENTO.md`, referência OpenMU, licença MIT, só leitura) confirmou só que o "Dano +2%" Excelente das duas armas entra pela média; não confirmou as outras opções. O código da #194 pôs "Dano +2%" e a velocidade pela média e deixou "Chance de Excelente +10%" e "Dano + nível/20" somando (`Server/src/MuClassicEvolution.Server.Persistence/ItemOptions.cs`). A revisão do QA (`Documentation/Reports/2026-12-09_duas_armas/REVISAO_QA.md`, achado Menor) pediu a confirmação do Diretor. A #196 já tirou da conta a arma quebrada.

## Problema

Com duas armas, "Chance de Excelente" e "Dano + nível/20" entram pela média ou somam?

## Alternativas

### A — Pela média

Como o "Dano +2%".

- **Prós:** uma regra só para todas as opções de arma; menos ganho em dobro com duas armas.
- **Contras:** pede mudança de código e de testes; o original não foi confirmado para essas opções.

### B — Somando (como o código já fazia)

Duas armas com "Chance de Excelente +10%" dão +20%; duas com "Dano + nível/20" dão 2 × nível/20.

- **Prós:** nenhuma mudança; recompensa quem junta duas armas Excelentes.
- **Contras:** duas regras diferentes para opções da mesma arma; mais dano para quem usa duas armas.

## Recomendação técnica

A equipe recomendava **A** (pela média), pela uniformidade com o "Dano +2%". Recomendação não é aprovação.

## Impactos

- **No jogo:** quem usa duas armas Excelentes com essas opções ganha as duas inteiras.
- **No código:** nenhum (o `ItemOptions.cs` já soma).
- **Em decisões aprovadas:** completa a #194; nenhuma revista. Pela #196, as opções de uma arma quebrada não entram nem na soma nem na média.
- **Em custo e prazo:** nenhum.

## Consequências de não decidir agora

Ficaria valendo o que o código já fazia (B).

## Decisão do Diretor

> 2026-12-09: "Somando". Aprovada a alternativa **B**: "Chance de Excelente" e "Dano + nível/20" das duas armas somam; "Dano +2%" e velocidade de ataque seguem pela média; opções de arma quebrada não contam (#196). Nenhuma mudança de código.
