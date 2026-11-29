# Catálogo de Armas — Classes Clássicas (Level 400) (Aprovado)

> ✅ Aprovado e implementado diretamente (decisão #52 em [`DECISIONS.md`](DECISIONS.md)). Design 100% autoral — nomes criados do zero, sem extrair dados de nenhum cliente comercial. Cobre as 8 classes "clássicas" do roster de 15 (ver [`SKILLS_CLASSES_CLASSICAS_LVL400.md`](SKILLS_CLASSES_CLASSICAS_LVL400.md)): Dark Knight, Dark Wizard, Fairy Elf, Magic Gladiator, Dark Lord, Summoner, Rage Fighter e Crusader.
>
> **Escopo: só as 32 armas (4 tiers × 8 classes)** — não os escudos/asas/sets completos. Isso reflete exatamente o que já existe em código para as 8 classes modernas (`ItemCatalog.cs`, decisão #41): escudos e asas já são compartilhados/universais (sem requisito de atributo, qualquer classe equipa), e os sets de armadura completos continuam sendo uma pendência de design mesmo para as modernas (`EQUIPAMENTOS_CLASSES_MODERNAS_LVL400.md` §7, item 4) — nada mudou aí nesta rodada.

## 1. Mesma curva de dano/requisito já aprovada e implementada

Reaproveita 100% a fórmula e os números da decisão #41 (`EQUIPAMENTOS_CLASSES_MODERNAS_LVL400.md` §1-2) — não é uma calibração nova:

| Tier | Nível | Dano Mín-Máx | Requisito de Atributo |
|---|---|---|---|
| Inicial | 20 | 8-18 | 24 |
| Intermediário | 120 | 35-65 | 187 |
| Avançado | 220 | 70-110 | 422 |
| Endgame | 380 | 130-170 | 912 |

`DanoDaArma = aleatório(MinDamage, MaxDamage) + UpgradeLevel × 2` (igual a todas as armas já implementadas, `ItemCatalog.EffectiveDamage`).

### Atributo de cada classe — igual ao já usado nas habilidades (decisão #50)

| Classe | Atributo |
|---|---|
| Dark Knight | STR |
| Dark Wizard | ENE |
| Fairy Elf | STR (ver nota da decisão #50 — AGI não tem fórmula de dano no projeto) |
| Magic Gladiator | STR |
| Dark Lord | STR |
| Summoner | ENE |
| Rage Fighter | STR |
| Crusader | STR |

## 2. Catálogo de Armas por Classe

IDs seguem a mesma centena por classe do `SkillCatalog` (decisão #50) — `ItemCatalog` e `SkillCatalog` são dicionários separados, sem risco de colisão entre si.

| Classe | Inicial (901/1001/...) | Intermediário | Avançado | Endgame (904/1004/...) |
|---|---|---|---|---|
| Dark Knight | Lâmina do Recruta | Espada Longa Temperada | Lâmina do Cavaleiro Negro | Espada Soberana das Trevas |
| Dark Wizard | Cajado de Aprendiz | Cajado Encantado | Cajado do Círculo Sombrio | Cajado Supremo das Sombras |
| Fairy Elf | Arco Curto de Carvalho | Arco Élfico Trabalhado | Arco da Floresta Ancestral | Arco Lendário da Elfa |
| Magic Gladiator | Espada Rúnica Simples | Espada Encantada do Gladiador | Lâmina Arcano-Marcial | Espada Suprema do Gladiador Místico |
| Dark Lord | Cetro de Comando | Cetro Real Gravado | Cetro do Império Sombrio | Cetro Supremo do Imperador |
| Summoner | Cajado Amaldiçoado Simples | Cajado do Pacto Sombrio | Cajado da Invocação Profana | Cajado Supremo das Maldições |
| Rage Fighter | Manoplas de Treino | Manoplas de Aço Cravado | Punhos do Dragão Marcial | Manoplas Supremas do Punho Furioso |
| Crusader | Martelo de Guerra Simples | Martelo Reforçado | Martelo do Paladino | Martelo Sagrado Supremo |

Todas usam o Dano Mín-Máx/Requisito da tabela da seção 1, conforme o tier da coluna. IDs exatos em `ItemCatalog.cs` (901-904, 1001-1004, 1101-1104, 1201-1204, 1301-1304, 1401-1404, 1501-1504, 1601-1604).

## 3. Testado ao vivo

Equipar o tier Avançado do Crusader (requer nível 220) com um personagem de nível 200 foi corretamente rejeitado ("Requer nível 220 para equipar"); equipar o tier Intermediário (nível 120, STR 187) com STR 200 foi aceito; atacar um monstro com essa arma equipada produziu dano na faixa esperada (400 de `PhysicalAttack` + 35-65 da arma, menos a defesa do monstro — golpes de 437/427/448, todos dentro do esperado).

## 4. Pendências (mesmas que já existiam para as modernas, sem mudança)

1. Escudos/Asas completos (mais tiers) e sets de armadura de 5 peças continuam sendo design-only — `EQUIPAMENTOS_CLASSES_MODERNAS_LVL400.md` §7.
2. `TaxaDeAcerto`/`TaxaDeEsquiva` de item (bônus de Escudo) seguem fora de escopo — o sistema de acerto/esquiva implementado na decisão #51 é só por Buff/AGI, não por item ainda.

## Histórico

| Data | Alteração |
|---|---|
| 2026-11-28 | Documento criado e já implementado (decisão #52): 32 armas das 8 classes clássicas, reaproveitando 100% a curva de dano/requisito já aprovada para as modernas (decisão #41). Testado ao vivo: rejeição por nível, aceite e dano na faixa esperada. |
