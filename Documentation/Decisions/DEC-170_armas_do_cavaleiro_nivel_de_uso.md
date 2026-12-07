# DEC-170 — Armas do cavaleiro: o que cada arma exige para ser usada

| Campo | Valor |
|---|---|
| **Identificador** | DEC-170 |
| **Título** | O que o herói precisa ter (pontos ou nível) para usar cada arma do cavaleiro |
| **Status** | APROVADA (alternativa C) |
| **Data** | 2026-12-07 (da proposta; reapresentada no mesmo dia, depois da pesquisa pedida pelo Diretor) · 2026-12-07 (da decisão) |
| **Substitui / substituída por** | Revê em parte a #52 (níveis das armas 901–904) e os níveis das armas 1, 25, 26, 27 e 45 |

## Contexto

O Diretor está desenhando as armas do cavaleiro (#169) e pediu, em 2026-12-07: "só tem que ver qual espada vai ser de usar nas duas mãos e decidir em qual lvl cada uma vai ser usadas". As mãos ele já aprovou no mesmo dia ("Sim como o original"). Falta o nível.

Hoje o jogo tem nove armas do cavaleiro. As quatro próprias da classe seguem os degraus da #41 e da #52: nível 20, 120, 220 e 380. No original a maioria das armas não tem nível mínimo; o que barra é a Força e a Agilidade. O projeto barra também por nível (`LevelRequirement`, `InventoryRules.cs`).

A lista de trabalho tem 51 armas (42 da era que o projeto segue e 9 posteriores). A tabela completa está em [`../Armas/ARMAS_BK_MAOS_E_NIVEIS.md`](../Armas/ARMAS_BK_MAOS_E_NIVEIS.md).

## Problema

Em que nível o herói passa a poder usar cada uma das armas do cavaleiro.

## Alternativas

### A — Escada na ordem do original, do nível 1 ao 380

As armas entram na ordem do original (do monstro mais fraco ao mais forte que solta cada uma) e são espalhadas por igual do nível 1 ao 380, em degraus de 5 ou 10 níveis. Com 51 armas: Machadinha no 1, Lâmina Larga no 175, Haste Real Ancestral no 380.

- **Prós:** segue a ordem do original; o jogador tem arma nova a cada poucos níveis, do começo ao fim; nenhuma arma fica sem lugar.
- **Contras:** muda o nível das nove armas de hoje (a Espada Gigante sai do 380 para o 245; a Lança do Dragão sai do 300 para o 75) e inverte a ordem das três lanças; com tantos degraus, o jogador pula a maior parte das armas.

### B — Quatro degraus, como hoje (20, 120, 220 e 380)

As armas são divididas em quatro grupos pela ordem do original e cada grupo abre de uma vez num dos quatro níveis de hoje. Dentro do grupo, o que separa uma arma da outra é a exigência de Força.

- **Prós:** mantém os degraus já aprovados na #41; fácil de explicar.
- **Contras:** cerca de 13 armas abrem no mesmo nível, e do 220 ao 380 não aparece nada novo; mesmo assim as armas de hoje mudam de grupo (pela ordem do original, a Espada Gigante cai no terceiro grupo, não no último).

### C — Sem nível, só Força e Agilidade (como no original)

Nenhuma arma exige nível; cada uma exige os atributos do original.

- **Prós:** é o mais fiel ao original.
- **Contras:** desfaz a trava por nível aprovada na #41 e na #52 para todas as classes, ou cria uma regra só para o cavaleiro; quem põe todos os pontos em Força usa cedo demais as armas fortes.

## Pesquisa pedida pelo Diretor (2026-12-07)

Depois da primeira apresentação, o Diretor respondeu: "Faça uma pesquisa e coloca como e no original acho que e baseado por pontos e algumas por leves acho que assim seria o ideal". A pesquisa confirmou a lembrança dele (fonte: `Research/OpenMU`, `VersionSeasonSix/Items/Weapons.cs`, `Initialization/Items/BuiltInItemStatProfiles.cs` e `GameLogic/ItemExtensions.cs`; não achei segunda fonte na internet para a conta):

- A arma exige pontos de Força e, em 32 das 51, também de Agilidade. Exigência da arma +0 comum = 20 + (número da arma × nível de queda × 3 ÷ 100).
- Só três das 51 exigem nível, o 380: Quebra-Espadas, Flamberga e Lâmina de Osso.
- Cada +1 conta como 3 níveis de queda a mais; a excelente, 25 a mais; cada nível da opção de dano adicional, 4 de Força a mais.
- Com 5 pontos por nível, um cavaleiro alcança 39 das 51 até o nível 51 e todas as que não pedem nível até o 156. No original, o que segura a arma forte é o monstro que a solta.

Com isso a alternativa C fica assim: **exigência em pontos pela conta do original, e nível 380 só nas três**. A tabela arma por arma está em [`../Armas/ARMAS_BK_MAOS_E_NIVEIS.md`](../Armas/ARMAS_BK_MAOS_E_NIVEIS.md).

## Recomendação técnica

**Primeira apresentação: A** (escada do 1 ao 380). Recomendação do Game Director; nenhum especialista foi consultado nesta rodada.

**Depois da pesquisa: C, com uma condição.** É o que o Diretor pediu e é o padrão do projeto ("como no original"). A condição: como os pontos quase não seguram (39 de 51 armas até o nível 51), a arma forte só pode aparecer onde o original a põe, em monstro forte ou evento. Se a loja vender todas, a C deixa um cavaleiro de nível 150 com a melhor espada. Onde cada arma aparece é a decisão seguinte, e a C depende dela.

Dois avisos: a escada depende da contagem (se ficarem 42 armas e não 51, ela é refeita do mesmo jeito, com degraus de cerca de 9 níveis); e o nível sozinho não define a força da arma. Dano e exigência de atributo são a decisão seguinte.

## Impactos

- **No jogo:** o herói troca de arma muito mais vezes; as armas de hoje mudam de nível (901: 20 → 45; 902: 120 → 105; 903: 220 → 175; 904: 380 → 245; Espada Curta: 1 → 10; Lança Leve: 50 → 205; Lança: 150 → 120; Lança do Dragão: 300 → 75; Machado do Dragão do Caos: 70 → 305). Quem já estiver com uma arma equipada abaixo do nível novo precisa de uma regra (manter equipada ou devolver à mochila).
- **No código:** `ItemCatalog.cs` (níveis e as armas novas), testes do catálogo e da loja do Hanzo (`ShopCatalog.cs`); na A e na B, nenhuma fórmula nova. **Na C:** o jogo hoje só exige um atributo por item (`RequiredAttribute`); passa a exigir Força e Agilidade juntas, o que muda o catálogo, a regra de equipar (`InventoryRules.cs`), a mensagem de rede dos itens e a tela do item no cliente. Fica em aberto se a exigência cresce com o +1 da arma, como no original.
- **Em decisões aprovadas:** revê os níveis da #52 para o cavaleiro. As outras sete classes clássicas continuam nos quatro degraus até decisão própria.
- **Em custo e prazo:** só dados e testes; nenhum crédito pago.

## Consequências de não decidir agora

As armas novas continuam só como arte: não entram no catálogo nem na loja. O Diretor pode seguir desenhando, porque o desenho não depende do nível.

## Decisão do Diretor

**Aprovada em 2026-12-07: alternativa C.** À pergunta "Confirma a exigência por pontos como no original, com nível 380 só nessas três armas?", o Diretor respondeu: "Sim confirmado". Antes, no mesmo dia, ele tinha pedido: "Faça uma pesquisa e coloca como e no original acho que e baseado por pontos e algumas por leves acho que assim seria o ideal".

O que fica valendo para as armas do cavaleiro: cada arma exige os pontos de Força e de Agilidade da conta do original (20 + número da arma × nível de queda × 3 ÷ 100), e só a Quebra-Espadas, a Flamberga e a Lâmina de Osso exigem nível, o 380. Recusadas: A (escada do nível 1 ao 380) e B (quatro degraus).

**Não decidido aqui:** onde cada arma aparece (loja, monstro ou evento), que é a condição apontada na recomendação; se a exigência cresce com o +1 da arma; 42 ou 51 armas; o dano. **Não implementado:** o servidor do Diretor estava aberto; nenhum código mudou.
