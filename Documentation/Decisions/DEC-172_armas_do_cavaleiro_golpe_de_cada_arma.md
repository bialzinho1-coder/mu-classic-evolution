# DEC-172 — Armas do cavaleiro: o golpe de cada arma

| Campo | Valor |
|---|---|
| **Identificador** | DEC-172 |
| **Título** | Qual habilidade (golpe) cada arma do cavaleiro dá, e quais não dão nenhuma |
| **Status** | APROVADA (alternativa A) |
| **Data** | 2026-12-07 (da proposta) · 2026-12-07 (da decisão) |
| **Substitui / substituída por** | Revê em parte a #85 (golpe do Machado do Dragão do Caos) e a #107 (golpe das lanças) |

## Contexto

Em 2026-12-07, depois de aprovar as mãos, a exigência de uso (#170) e onde as armas aparecem (#171), o Diretor pediu: "Tem que decidir qual skill vai cada arma quais não tem skill como e no mu online também".

O jogo já tem os cinco golpes de arma do original (#85): Golpe Descendente, Estocada, Golpe Ascendente, Ciclone e Corte, mais o Empalar das lanças (#107). O golpe só vale se a arma vier com a opção Skill (#107). Hoje só nove armas do cavaleiro existem no catálogo; a lista de trabalho tem 51.

## O que o original faz (pesquisa de 2026-12-07)

Fonte: `Research/OpenMU`, `VersionSeasonSix/Items/Weapons.cs` (o quarto número de cada arma é o golpe) e `Skills/SkillNumber.cs`. As 51 armas foram conferidas uma a uma pelo gerador da tabela. Não conferido contra o jogo original rodando.

| Golpe | Armas |
|---|---|
| Golpe Descendente | 10: os seis machados de guerra, três maças e a Espada Solar |
| Estocada | 5: quatro espadas e a Lança da Serpente |
| Golpe Ascendente | 3: Espada do Assassino, Cutelo de Guerra e Espada da Serpente |
| Ciclone | 17: as espadas e hastes mais fortes |
| Corte | 4: Espada Gigante, Espada de Cristal, Quebra-Trevas e Machado do Dragão do Caos |
| Sem golpe | 12: Espada Curta, Punhal, Florete, Machadinha, Machado de Mão, Maça de Ferro, Mangual e cinco hastes simples |

A lista arma por arma está em [`../Armas/ARMAS_BK_MAOS_E_NIVEIS.md`](../Armas/ARMAS_BK_MAOS_E_NIVEIS.md), coluna "Golpe" e seção "Golpe de cada arma".

No OpenMU o Empalar é um golpe à parte do cavaleiro e do Magic Gladiator, do nível 28; não é o golpe de nenhuma lança. De memória, no original ele pede lança na mão e montaria; isso não foi conferido.

## Problema

Qual golpe cada uma das 51 armas do cavaleiro dá, e o que fazer onde o jogo de hoje difere do original: o Machado do Dragão do Caos (hoje Golpe Descendente; no original, Corte) e as lanças (hoje todas dão o Empalar; no original cada haste tem o golpe dela ou nenhum).

## Alternativas

### A — Como no original, e o Empalar continua com qualquer lança (recomendada)

Cada arma dá o golpe da tabela; doze não dão nenhum. O Machado do Dragão do Caos passa a dar o Corte. O Empalar deixa de ser "o golpe da lança" e passa a ser um golpe do cavaleiro (nível 28) que funciona com qualquer haste na mão, sem montaria, como a #107 já decidiu. Com a Lança Leve, por exemplo, o herói tem o Ciclone (se a arma tiver a opção Skill) e o Empalar.

- **Prós:** é o original, que foi o que o Diretor pediu; as cinco hastes sem golpe continuam úteis por causa do Empalar; nada do que o jogador já tem é perdido.
- **Contras:** a barra de golpes passa a ter dois golpes vindos da arma quando é uma haste (mudança no código da barra); o Machado do Dragão do Caos muda de golpe.

### B — Como no original nas outras, e as hastes ficam como hoje

As 39 armas que não são hastes seguem a tabela. As doze hastes dão só o Empalar, como na #107, e nenhuma dá Ciclone nem Estocada.

- **Prós:** não mexe na #107 nem na barra de golpes.
- **Contras:** foge do original justamente nas hastes; as hastes fortes (Podão Infernal, Lança Dracônica) ficam com o mesmo golpe fraco da Lança do começo.

## Recomendação técnica

**A.** É o padrão do projeto ("como no original") e o que o Diretor pediu. Recomendação do Game Director a partir da leitura do OpenMU; nenhum especialista foi consultado nesta rodada.

## Impactos

- **No jogo:** o herói troca de golpe quando troca de arma, como no original; armas de começo não dão golpe. O Machado do Dragão do Caos passa a dar o Corte. Com haste, o herói pode ter dois golpes.
- **No código:** `ClassicSkills.cs` (`WeaponSkill`, `WeaponSkillSource`, a barra `Bar`/`BarCandidates`), `SkillService.cs` (validação do Empalar por tipo de arma, não por golpe da arma), `ItemOptions.cs` (quais armas podem ter a opção Skill), testes. Entra junto com as armas no catálogo (#170 e #171), com o servidor do Diretor fechado.
- **Em decisões aprovadas:** revê em parte a #85 (golpe do machado) e a #107 (o Empalar deixa de depender da opção Skill da lança). Os números de dano e de mana dos golpes não mudam.
- **Em custo e prazo:** só dados, a barra e testes; nenhum crédito pago.

## Consequências de não decidir agora

As armas novas não podem entrar no catálogo com golpe definido. A arte e o preparo dos modelos não dependem disto.

## Decisão do Diretor

**Aprovada em 2026-12-07: alternativa A.** À pergunta "Você aprova os golpes como no original, com o Empalar valendo em qualquer haste (A)?", o Diretor respondeu: "Sim". Antes, ele tinha pedido: "Tem que decidir qual skill vai cada arma quais não tem skill como e no mu online também".

O que fica valendo: cada arma do cavaleiro dá o golpe do original (tabela em `../Armas/ARMAS_BK_MAOS_E_NIVEIS.md`): 17 dão o Ciclone, 10 o Golpe Descendente, 5 a Estocada, 4 o Corte, 3 o Golpe Ascendente e 12 não dão golpe. O Machado do Dragão do Caos passa a dar o Corte. O Empalar passa a ser um golpe do cavaleiro (nível 28) que vale com qualquer haste na mão, sem montaria, ao lado do golpe próprio da arma. O golpe da arma continua dependendo da opção Skill (#107). Recusada: B (hastes só com o Empalar).

**Não decidido aqui:** dano e mana dos golpes (não mudam); 42 ou 51 armas; os nomes. **Não conferido:** a lista contra o jogo original rodando (só contra o OpenMU). **Não implementado:** o servidor do Diretor estava aberto; nenhum código mudou.
