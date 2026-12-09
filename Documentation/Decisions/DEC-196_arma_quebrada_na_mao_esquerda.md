# DEC-196 — Arma quebrada não conta como segunda arma

| Campo | Valor |
|---|---|
| **Identificador** | DEC-196 |
| **Título** | Com duas armas, a arma quebrada (durabilidade 0) não conta como segunda arma |
| **Status** | APROVADA |
| **Data** | 2026-12-09 (da proposta) · 2026-12-09 (da decisão) |
| **Substitui / substituída por** | — |

## Contexto

A decisão #194 (2026-12-09) pôs duas armas na mão do Dark Knight e do Magic Gladiator, como no original (referência OpenMU, licença MIT, só leitura; `Documentation/Reports/2026-12-09_duas_armas/LEVANTAMENTO.md`). Com duas armas, o ataque físico inteiro (atributos + média das duas armas) fica × 1,1 e o desgaste é sorteado entre as duas (`Server/src/MuClassicEvolution.Server.Persistence/DualWieldRules.cs`, `DurabilityRules.cs`, `ItemOptions.cs`).

A revisão do QA (`Documentation/Reports/2026-12-09_duas_armas/REVISAO_QA.md`, entrega 1, achado Importante, comprovado em `DualWieldQaTests.cs`) mostrou que a arma da esquerda quebrada ainda conta:

| Caso (Dark Knight nível 380, Força 1100) | Ataque |
|---|---|
| 903 sozinha (com escudo) | 2290 |
| 903 + 902 com durabilidade 0 | 2469 (+7,8%) |
| 903 + Espada Curta inteira | 2477 (+8,2%) |
| 904 (duas mãos) | 2350 |

Além do × 1,1, a arma quebrada recebe metade dos sorteios de desgaste sem gastar, e a da direita dura o dobro: média de 20 sementes, 2391 → 4598 golpes até quebrar. Ela também entra na divisão das opções Excelentes (903 com +2% e 902 quebrada com +2% = 1%).

Regra já existente no projeto: item quebrado não dá atributos.

## Problema

A arma quebrada na mão esquerda deve continuar contando como segunda arma (bônus, média, desgaste)?

## Alternativas

### A — Manter como está

A arma quebrada segue dando o × 1,1, entra na média e divide o desgaste.

- **Prós:** nada a mudar; mais perto da leitura literal da referência.
- **Contras:** uma arma que nunca se conserta vira um "amuleto" de +7,8% e dobra a vida da arma da direita; contraria a regra do projeto de que item quebrado não dá atributos.

### B — Arma quebrada não conta como segunda arma

Com durabilidade 0, a arma fica fora: sem o × 1,1, fora da média de dano e das opções, fora do sorteio de desgaste. Vale para qualquer das duas mãos.

- **Prós:** fecha o atalho da arma quebrada; segue a regra já existente para itens quebrados; armas inteiras continuam como no original.
- **Contras:** não muda o caso da arma fraca, mas inteira, na esquerda (+8,2%), que segue como no original.

### C — Patamar mínimo para a arma da esquerda

Exigir que a arma da esquerda tenha pelo menos um patamar próximo ao da direita.

- **Prós:** fecha também o caso da arma fraca.
- **Contras:** regra própria, sem base no original; mais um requisito para o jogador entender.

## Recomendação técnica

**B**, recomendada pelo QA e pela equipe: é o que a regra "item quebrado não dá atributos" já faz com o resto do equipamento. Ressalva da documentação: B não resolve a arma fraca, mas inteira, na esquerda; isso fica como no original. Recomendação não é aprovação.

## Impactos

- **No jogo:** quem usa duas armas precisa consertar as duas para manter o bônus; a arma quebrada deixa de proteger a da direita do desgaste.
- **No código:** `DualWieldRules.cs`, `DurabilityRules.cs`, `ItemOptions.cs` e a ficha do cliente (`Game.cs`), e os testes `DualWieldTests.cs` e `DualWieldQaTests.cs`.
- **Em decisões aprovadas:** completa a #194 (ainda aguardando o Diretor ver no jogo); nenhuma revista.
- **Em custo e prazo:** pequeno; implementado no mesmo dia.

## Depois da decisão

**Implementada no mesmo dia:** regra única `DualWieldRules.CountingWeapons`, usada também pela ficha do cliente (`Client/Scripts/Game.cs`); o desgaste vai todo para a arma inteira (`DurabilityRules.cs`); as opções Excelentes vêm só da inteira (`ItemOptions.cs`); o aviso de arma quebrada ganhou "(nem conta como segunda arma)". Números (Dark Knight 380, Força 1100): 903 sozinha 2290; 903 + quebrada 2290; quebrada + 903 2290; duas quebradas 2200; duas inteiras 2519. Testes nas cópias: 507 de 507 de jogo (4 novos; três fatos de `DualWieldQaTests.cs` mudaram por causa da decisão) e 75 de 75 de rede; cliente com 0 erros. Não testado ao vivo nem na tela. Fica como já era: o golpe de arma (habilidade) de uma arma quebrada continua disponível, só o dano dela cai a 0.

## Consequências de não decidir agora

Ficaria valendo A: a arma quebrada continuaria dando o bônus e dividindo o desgaste.

## Decisão do Diretor

> 2026-12-09: "Se a arma tiver quebrada não conta na conta de bônus". Aprovada a alternativa **B**: arma quebrada (durabilidade 0) não conta como segunda arma, sem o × 1,1, fora da média de dano e das opções e fora do sorteio de desgaste, em qualquer das duas mãos. Implementada no mesmo dia (ver "Depois da decisão").
