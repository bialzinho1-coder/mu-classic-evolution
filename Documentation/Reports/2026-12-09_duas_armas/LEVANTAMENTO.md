# Duas armas na mão — levantamento (2026-12-09)

Pergunta do Diretor depois de testar as armas no herói (#190): "como vai fazer pra colocar duas armas na mão [...] não consegui colocar duas armas na mão do personagem não". Só análise do `mu-game-designer`; nenhum arquivo do jogo foi alterado. Estado: **proposta, aguardando as decisões do Diretor** (nada aprovado).

## Como é no original (referência OpenMU, licença MIT; sem código da Webzen)

| Ponto | O que o OpenMU faz | Fonte |
|---|---|---|
| Quem pode | Dark Knight, Magic Gladiator (e Rage Fighter, que usa punhos) | `ClassDarkKnight.cs:53`, `ClassMagicGladiator.cs:56`, `ClassRageFighter.cs:48` |
| Que arma | espada, machado ou maça de largura 1 na mochila; arma de largura 2 (espadão, lança) ocupa as duas mãos | `Version095d/Items/Weapons.cs:278-281`, `:338-341`; `ItemExtensions.cs:153-172` |
| Dano | (parte da Força + média das duas armas) × 0,55, dobrado no golpe = **×1,1 sobre a média**; o dano da habilidade fica igual | `CharacterClassInitialization.cs:204-217`, `AttackableExtensions.cs:150-153`, `:869-874` |
| Velocidade | média das duas armas | `CharacterClassInitialization.cs:127-129` |
| Excelente | o "dano +2%" das duas entra pela média | `ItemPowerUpFactory.cs:320-330` |
| Desgaste | cada golpe gasta uma das duas, sorteada | `ItemExtensions.cs:311`, `Player.cs:2593` |

Não confirmado: a fórmula na 97d; de qual mão vem o golpe da arma; se as outras opções Excelentes somam ou entram pela média. Um guia de fã da Season 17 fala em +10% com duas armas e +30% com duas iguais (MU moderno, hipótese).

## O projeto hoje

- Toda arma é `WeaponRight` (`ItemCatalog.cs:265-269`); a mão esquerda só aceita escudo, flechas e o Corvo; a regra das duas mãos é só arma × escudo (`InventoryRules.cs:67-75`).
- O dano lê só a mão direita em quatro lugares: `CombatService.cs:182`, `WorldPvpService.cs:61`, `SkillService.cs:171` e `SkillService.cs:92`.
- Arma não tem velocidade no projeto: o intervalo vem da classe e da Agilidade (`CombatFormulas.cs:180`).
- As opções Excelentes de todas as peças equipadas somam (`ItemOptions.cs:166-190`): duas armas somariam +4% e −300 ms.
- Só a arma da direita gasta (`DurabilityRules.cs:89-93`).
- Animação: a postura de duas espadas do Dark Knight existe (#179, #184) e está na tabela `aparencia.json` como "Dual", sem arma que a use; `Game.Weapons.cs` desenha arma na direita e escudo na esquerda (#190).
- Erro de catálogo achado: o Machado do Dragão do Caos (45) ocupa duas colunas (`ItemCatalog.cs:335`) mas não é de duas mãos (`:412`); no OpenMU é largura 2.

## Regra mínima proposta

Igual ao original (categoria B): só Dark Knight e Magic Gladiator; só espada, machado ou maça de uma mão nas duas mãos; espadão, lança e arco barram a outra mão; duas armas tiram o escudo; requisito de cada arma conferido em separado; desgaste sorteado entre as duas.

Decisões do Diretor (categoria A), uma por vez:
- **A1, fórmula do dano**: (a) ×1,1 sobre (Força + média das armas), como o OpenMU — recomendada; (b) ×1,1 só sobre a média das armas; (c) bônus moderno de 10%/30%.
- **A2, classes modernas**: recomendação de só DK e MG por enquanto.
- **A3, golpe da arma**: de qualquer uma das duas mãos (hipótese, sem fonte).
- **A4, opções Excelentes**: média do +2% como no OpenMU.

## Conta de equilíbrio

Dark Knight nível 380, Força 1100 (build suposta), itens +0, Agilidade 300 (550 ms entre golpes nos três casos).

| Equipamento | Ataque por golpe | Ataque por segundo | Comparação |
|---|---|---|---|
| 904 (duas mãos) | 2350 | ~4270 | referência |
| 903 + Escudo do Dragão | 2290 | ~4160 | −2,6% |
| Duas 903, fórmula (a) | 2519 | ~4580 | +7,2% |
| Duas 903, fórmula (b) | 2299 | — | quase igual ao escudo |

Sem escudo o Dark Knight perde (Escudo do Dragão +15): 29 de defesa, 12,6% de chance de bloqueio e a habilidade Defesa (#107). O espadão já não compensa hoje, com ou sem duas armas: a arma pesa cerca de 6% do ataque e o Dark Knight não tem arma de uma mão de nível 380 — problema de catálogo, a levar à análise de balanceamento.

Pendente: análise com as skills `combat-design`, `pvp-balancing` e `itemization-design`; plano técnico do arquiteto.

## Decisão do Diretor (2026-12-09)

Apresentada a ele a decisão 1 de 4 (fórmula do dano: A como o OpenMU, B só sobre as armas, C MU moderno), com a recomendação da equipe pela A, ele respondeu:

> "Coloca as duas espadas como. O original e as skill também como no original a parte dos click"

Como a equipe leu (a confirmar por ele no jogo):
- **A1, dano: opção A**, como a referência do original (×1,1 sobre a parte da Força mais a média das duas armas).
- **A4, opções Excelentes: como a referência do original** (o "dano +2%" das duas armas entra pela média).
- **A2, classes: como no clássico**, só Dark Knight e Magic Gladiator. As classes modernas ficam para decisão dele, uma a uma.
- **A3, golpe da arma**: o original não foi confirmado neste ponto; a equipe segue a recomendação do levantamento (o golpe vem de qualquer uma das duas mãos) e marca como ponto a rever se ele quiser.
- "as skill também como no original a parte dos click": confirma o pedido anterior (números escolhem a habilidade, botão direito usa, segurar repete), já em implementação.
- O Machado do Dragão do Caos (45), de duas colunas, não pode ser par de outra arma; a relação dele com o escudo fica como está, pendente.

## Depois do levantamento

Acrescentado no registro de 2026-12-09; o texto acima não foi alterado. O Diretor pediu "Coloca as duas espadas como. O original": a regra mínima entrou como no original, com a fórmula A1 (a), só Dark Knight e Magic Gladiator (A2), golpe da arma de qualquer mão (A3) e o +2% pela média (A4) — decisão #194, aguardando o Diretor ver no jogo. A arma quebrada na esquerda foi decidida pela #196. O que segue em aberto está na #194 e em "Decisões Pendentes" do `DECISIONS.md`.
