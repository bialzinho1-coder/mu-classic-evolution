# Pesquisa de Sistemas de Gameplay — Checklist Cruzado

> Consolidado a partir de [`OPENMU_AUDIT.md`](OPENMU_AUDIT.md) (seção C) e [`MULINUX_AUDIT.md`](MULINUX_AUDIT.md) (seção C), cruzado com [`../CLASSES.md`](../CLASSES.md) (roster de 15 classes aprovado) e [`../DECISIONS.md`](../DECISIONS.md) (progressão 1-400, evoluções clássicas sem Master Level).
>
> **Importante:** este documento lista *quais sistemas existem e onde foram implementados nos projetos de referência* — não copia fórmulas, valores numéricos, tabelas de dados ou conteúdo específico de nenhum dos dois. Números e balanceamento próprios do MU Classic Evolution são trabalho de design ainda pendente (ver `DECISIONS.md`).

## Achado mais importante: lacuna de cobertura do Mu-Linux

O roadmap do próprio Mu-Linux (`client/README.en.md`, citado em `MULINUX_AUDIT.md`) declara que o projeto está na linha `0.97.xx` e que classes/conteúdo do `0.99` em diante — **incluindo Dark Lord e Summoner** — são trabalho **futuro, não implementado**. Isso significa que o Mu-Linux, no estado atual, só pode informar os 3 primeiros arquétipos clássicos (Dark Knight, Dark Wizard, Elf) do nosso roster de 15 classes aprovado — as outras 12 (Magic Gladiator, Dark Lord, Summoner, Rage Fighter, Grow Lancer, Rune Mage, Slayer, Gun Crusher, White Wizard, Illusion Knight, Alchemist, Crusader) **não têm implementação para consultar ali**.

O OpenMU, por mirar Season 6, tem uma cobertura de classes/sistemas muito mais ampla — mas não detalhamos no `OPENMU_AUDIT.md` a classe de definição de personagem em si (ver "Informações Não Confirmadas" daquele documento). Portanto, **nenhum dos dois audits fornece, hoje, uma lista pronta de atributos/habilidades por classe para as 12 classes pendentes do nosso roster** — isso continua sendo pesquisa em aberto (consistente com as pendências já registradas em `DECISIONS.md` sobre Alchemist e Grow Lancer).

## Checklist de sistemas (presentes em pelo menos um dos dois)

| Sistema | OpenMU | Mu-Linux | Observação para o nosso projeto |
|---|---|---|---|
| Personagem/classe/atributos (4 attrs: STR/AGI/VIT/ENE) | ✅ `AttributeSystem/*` | ✅ `DefaultClassInfo`, `DefaultClassType` (SQL) | Confirma o padrão de 4 atributos que já tínhamos de outra pesquisa — nenhuma novidade de números |
| Experiência/níveis | ✅ (ligado a `AttributeSystem`) | ✅ `ExperienceTable.cpp` | Curva de XP 1-400 continua pendente de design próprio |
| Evolução de classe | 🟡 não detalhado nesta auditoria (Master System não lido) | 🟡 só cobre 0.97k; pós-0.97k é "futuro" no próprio projeto | Nenhuma fonte nova para os nomes/evoluções já definidos em `CLASSES.md` |
| **Sistema de "Reset"** | ✅ pasta `Resets` | ✅ `ResetTable.cpp`, colunas `ResetCount`/`GrandResetCount` | **Não é uma decisão aprovada do nosso projeto ainda** — ver seção abaixo |
| Habilidades/skills | ✅ dezenas de `*SkillPlugIn` | ✅ `Skill.cpp`, `SkillHitBox.cpp` | Ambos tratam skills como dados/plugins, não hardcoded — bom padrão a seguir |
| Combate | ✅ `HitAction` + validação server-side | ✅ `Attack.cpp` + `AttackCheck`/`AttackCheckScale` | Os dois confirmam autoridade do servidor no cálculo de dano (já é nossa decisão de arquitetura) |
| Itens/inventário/equipamento | ✅ `Item`, `ItemStorage` | ✅ `Item.cpp`, `ItemBag*.cpp`, `ItemOption.cpp` | Ambos separam "opções/afixos" de item como sistema próprio — referência útil de design |
| Drops | ✅ `IDropGenerator` (estratégia plugável) | ✅ `ItemDrop.cpp` | Padrão "gerador de drop plugável" do OpenMU é uma boa referência arquitetural |
| Monstros/NPCs | ✅ `Monster`, `BasicMonsterIntelligence` | ✅ `Monster.cpp`, `MonsterManager.cpp` | — |
| Mapas/movimentação | ✅ `GameMap` + "area of interest" | ✅ `Map.cpp` + `MoveCheck`/`MoveCheckBudget` | O conceito de "orçamento de movimento" do Mu-Linux (ver `MULINUX_AUDIT.md` seção E) é uma referência de anti-cheat melhor que um simples check de velocidade pontual |
| Comércio NPC | 🟡 não detalhado | ✅ `Shop.cpp` | — |
| Comércio entre jogadores | ✅ pasta `Trade` | ✅ `Trade.cpp` | — |
| Party | ✅ pasta `Party` | ✅ `Party.cpp` | — |
| Guildas | ✅ `GuildServer` dedicado + Guild War separado | ✅ `Guild.cpp`/`GuildManager.cpp` (Game+Data) | OpenMU separa guerra de guildas como sistema próprio; decisão de ter isso ou não ainda não foi tomada por nós |
| Quests | ✅ pasta `Quests` | ✅ `Quest.cpp` | — |
| Eventos de mapa | ✅ Castle Siege, Crywolf, Chaos Castle, Imperial Guardian | ✅ Blood Castle, Devil Square, Golden Archer/Bingo, Battle Soccer, Chaos Box, Invasões | **Nenhum evento específico foi aprovado ainda para o nosso projeto** — é uma lista de opções, não uma decisão |
| GM/administração | 🟡 painel Blazor | ✅ `GameMaster.cpp`, `CommandManager.cpp` | — |
| Cash Shop / Lucky Coins / bots | ✅ só OpenMU | ❌ | Recursos de monetização/automação do MU moderno — fora do escopo "clássico 97d/99i" do nosso projeto, provavelmente não aplicável |

## Pendências de design que esta pesquisa traz à tona (novas, para `DECISIONS.md`)

Nenhuma destas é uma decisão tomada — apenas ficaram visíveis ao cruzar os dois audits com nosso roadmap:

1. **Sistema de "Reset"**: presente nos dois projetos de referência e é uma marca registrada de servidores MU clássicos/privados, mas **não foi decidido** se o MU Classic Evolution terá esse sistema.
2. **Quais eventos de mapa clássicos implementar** (Blood Castle? Devil Square? Castle Siege? nenhum?) — ainda não decidido.
3. **Se haverá Guild War como sistema separado de Guildas** — ainda não decidido.

## O que é seguro aproveitar vs. o que precisa ser feito do zero

- **Aproveitável como checklist/referência de design** (categoria 2 da Fase 3, ver [`REVERSE_ENGINEERING_SUMMARY.md`](REVERSE_ENGINEERING_SUMMARY.md)): a existência e separação dos sistemas acima.
- **Precisa ser feito do zero, sempre**: todos os números, fórmulas, tabelas de drop, textos, nomes de arquivo de dados — mesmo quando o *sistema* é o mesmo, o *conteúdo* é nosso.
