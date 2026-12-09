# combat-design — fundamentos

> Conhecimento extenso da skill. Código conferido em 2026-12-09 (`P/` = `Server/src/MuClassicEvolution.Server.Persistence/`, `H/` = `Server/src/MuClassicEvolution.Server.Host/`). Referências de mercado do relatório `Documentation/Research/Competitivo/03_arenas_rankings_temporadas_balanceamento.md` (**R03 [n]**). Nada aqui é regra nova.

## 1. Papéis

| Papel | O que entrega ao grupo | Classes com esse papel no design aprovado (resumo; detalhe nos documentos) |
|---|---|---|
| Linha de frente / corpo a corpo | Aguenta e pressiona de perto | Dark Knight, Grow Lancer, Crusader (tanque/suporte), Rage Fighter, Slayer |
| Dano mágico à distância | Dano em área e alvo único de longe | Dark Wizard, Rune Mage (battle mage), White Wizard, Lemuria |
| Dano à distância (físico ou híbrido) | Dano de longe, às vezes com recurso (flecha) | Fairy Elf (arco), Gun Crusher (atirador elemental, Energia/Força) |
| Controle | Tira ação ou ritmo do oponente | Alchemist (suporte/controle), Summoner (maldições) |
| Suporte / cura | Mantém o grupo de pé, multiplica dano | Fairy Elf (cura e buffs), White Wizard (cura em grupo), Lemuria (buff de dano), Dark Lord (líder) |
| Híbrido | Mistura dois papéis | Magic Gladiator, Illusion Knight |

Fonte: `Documentation/CLASSES_MODERNAS_LVL400.md` §1; `Documentation/SKILLS_CLASSES_MODERNAS_LVL400.md` §4 (títulos das classes); `Documentation/SKILLS_CLASSES_CLASSICAS_LVL400.md` §2. A tabela é um mapa de leitura: o papel oficial de cada classe é o do documento.

**Fato de código que muda a leitura dos papéis:** só DK, DW, Elfa, MG e DL têm perfil próprio de HP, dano, defesa e acerto; as outras 11 usam o perfil `Default` e as taxas de acerto do DK (`P/ClassFormulas.cs:55-60,105-113,149`). Nessas, o papel vem quase só das habilidades e dos buffs.

## 2. Os seis tipos de habilidade (`P/SkillType.cs`, `P/SkillCatalog.cs:35-51`)

| Tipo | Função | Nível | MP (% máx.) | AG | Recarga base | Multiplicador | Observação de PvP |
|---|---|---|---|---|---|---|---|
| Básica | Alvo único | 1 | 5% | — | 1 s | 1,0 | Pipeline inteiro de PvP |
| Área | Vários alvos | 60 | 12% | — | 6 s | 0,7 por alvo | Jogador só no Chaos Castle/cerco, ou com Ctrl (`H/SkillService.cs:513-536`) |
| Mobilidade | Deslocar + efeito | 120 | 10% | — | 10 s | 0,5 | Deslocamento não implementado (#48); controle do catálogo não aplicado |
| Buff | Próprio ou de grupo | 180 | 15% | — | 20 s | — | Alguns efeitos não valem no PvP (H-10) |
| Avançada | Golpe forte | 250 | 18% | 30% | 15 s | 1,1 | Redução de PvP de 40% no catálogo, não aplicada (H-9) |
| Assinatura | Fim de build | 350 | 30% | 60% | 45 s | 1,15 | Redução de 50% no catálogo, não aplicada (H-9) |

Valores do padrão das classes modernas (#36, #37, #39, #50). As habilidades do original (DK, DW, Elfa, MG e parte do DL) têm valores fixos próprios (`P/SkillCatalog.cs:129-192`).

## 3. Custo e recarga

- **MP:** fixo (`ManaCost`) ou fração do máximo (`ManaCostFraction`) (`P/SkillCatalog.cs:16`); regenera 2%/s sempre (`P/CombatFormulas.cs:240`).
- **AG:** fixo (`AgCost`, habilidades do original) ou fração do máximo (`P/SkillCatalog.cs:13`); máximo por classe e recarga a cada 3 s: 5% do máximo no DK, 3% nas outras, +2, +3 na cidade (`P/VitalsRules.cs:38-56`).
- **Recarga:** `base × max(0,5; 1 − Agi/100)` (`P/CombatFormulas.cs:212-213`): com Agilidade 50 já se chega ao piso. Para desenhar, use a recarga base ÷ 2 como a real do jogo médio e alto.
- **Sem recarga global:** cada habilidade tem a sua (`H/SkillCooldownRegistry.cs:15-26`), e o ataque normal a dele (`H/AttackCooldownRegistry.cs:14-24`). A janela de burst é a soma.
- **Ordem da cobrança:** todas as checagens, depois a recarga, depois MP e AG (`H/SkillService.cs:66-192`; #66). Golpe que erra ou controle recusado pela imunidade **já pagou**.

## 4. Alcance, área e formato

Corpo a corpo 35, habilidade 70, área 60, arco 70, aliado 70 (`H/MonsterWorld.cs:9-11`; `P/ArcheryRules.cs:19`; `P/ClassicSkills.cs:72`). Formatos: alvo único, em volta de quem lança, na área do alvo, em linha, leque de 3 alvos (`P/ClassicSkills.cs:74-90`). Habilidade que atinge vários **não** se usa em jogador como alvo único (`H/SkillService.cs:486-487`); vai pelo caminho de área.

## 5. Controle

- Tipos: atordoamento (bloqueia ataque, habilidade e buff) e lentidão (+magnitude na recarga do ataque normal) (`P/ControlType.cs`; `H/WorldPvpService.cs:58,66`).
- Teto de 1,5 s; o mesmo tipo é recusado até 4,5 s depois da aplicação anterior (`H/ActiveControlRegistry.cs:16-17,28-45`). Tipos diferentes se somam.
- Saídas: Antídoto (`H/ActiveControlRegistry.cs:51-57`; `H/ShopService.cs:156`); resistência por anel só no Gelo (`H/SkillService.cs:506`).
- Mercado: retorno decrescente por categoria 100/50/25/imune com janela de 18 s e teto de 6 s em PvP (WoW, R03 [3]); revisado para 100/50/imune e janelas de 16 s e 20 s em 2026 (R03 [3][14] (trecho: [14])); empurrões em área com imunidade própria de 10 s (R03 [3]). Lição: o número "certo" muda, o que fica é ter teto, imunidade e categoria.

## 6. Cura, buffs e mitigação

- Curas instantâneas: Cura da elfa `5 + Energia/5` (`P/ClassicSkills.cs:141`); Bênção da Luz 15% do HP em grupo (`P/BuffEffectCatalog.cs:34`); Vida Crescente 20% só próprio (`:78`); Escudo Rúnico devolve 50% do SD (`:25`).
- Buffs de dano em grupo: +15% (Alchemist, Summoner) e +20% (Lemuria) (`P/BuffEffectCatalog.cs:40,43,70`) — no PvP valem no ataque normal (`H/WorldPvpService.cs:71`), não nas habilidades (H-10).
- Mitigação: Defesa do DK −50% por 4 s (`P/BuffEffectCatalog.cs:48`), Barreira de Alma até 90% gastando MP (`P/ClassicSkills.cs:155`; `H/WorldPvpService.cs:111-116`), Postura Defensiva +30% de defesa (`P/BuffEffectCatalog.cs:18`).
- Mercado: redução de cura em PvP que subiu de 15% a 60% e foi removida (Battle Fatigue, R03 [6]); relógio de redução de cura para lutas longas (Dampening, R03 [4]). Lição: cura forte gera luta que não acaba; a correção costuma ser um relógio, não um número que sobe a cada patch.

## 7. Counterplay e legibilidade

- **Counterplay** (R03 §3): existe resposta ao que o oponente faz; mede-se pela fração de usos respondidos. Toda ficha lista, para cada efeito, a resposta, quem a tem e quanto custa.
- **Contra-ataque** (a resposta ofensiva do defensor: janela de punição, reflexo, revide) é medido em `pvp-balancing` (`../../pvp-balancing/references/fundamentos.md` §1). Na ficha, diga quanto tempo a habilidade deixa o atacante exposto e se ela muda essa janela.
- **Opções viáveis e jogada dominante:** Sirlin chama a jogada dominante de "a pior coisa" num jogo competitivo (R03 [71] (trecho)); Pardo: o botão "eu venço" só diverte quem aperta (R03 [70]).
- **Efeito binário** é difícil de ajustar: HotS reescreveu uma habilidade que "não tinha número" (R03 [68]).
- **Mobilidade sem restrição** tira a resposta do oponente e acumula a cada lançamento ("creep") (Riot, R03 [67]); a Bungie cortou mobilidade sem limite no PvP (R03 [78] (trecho)).
- **Legibilidade** (o oponente reconhece o golpe a tempo): antecipação, marca no chão, som, cor por tipo de efeito — tudo em `game-feel-juice`. A ficha só exige dizer **o que** o oponente precisa ver e **quando**.

## 8. "Como no original" e onde a regra mora

- O padrão é o original (CLAUDE.md, decisões fixas). Habilidade das classes do original começa por `pesquisar-mecanica-mu`. Desvio, ou escolha onde o original não resolve, é categoria A.
- A regra vai no servidor (`P/` para regra e catálogo, `H/` para o serviço), com teste automatizado (`testes-automatizados`). Hoje nenhum teste chega a `SkillService`/`WorldPvpService` (P-09): toda ficha deve dizer qual teste de regra cobre o efeito e qual verificação ao vivo falta.
- O cliente offline repete regras (P-12, ex.: `Client/Scripts/Game.Skills.cs:183`): mudança de recarga ou custo precisa ser espelhada ou o modo offline diverge.

## 9. Referências de mercado

> Legenda: `(trecho)` = fonte lida só pelo trecho da busca no relatório de pesquisa; não sustenta sozinha uma recomendação. `(C)` = relato ou fórum.

| Jogo | Época | O que fez | O que deu errado | Reação | Fonte |
|---|---|---|---|---|---|
| World of Warcraft | Moderno (2015–2026) | Retorno decrescente por categoria, teto de 6 s em PvP | Os números precisaram mudar várias vezes | 18 → 16 → 20 s de janela em 2026 | R03 [3][14] (trecho: [14]) |
| World of Warcraft | Moderno (MoP) | Battle Fatigue (menos cura em PvP) | Escalou de 15% a 60% | Removida (6.0.2) | R03 [6] |
| World of Warcraft | Moderno (2013–2020) | Dampening contra luta infinita | Antecipado com o tempo | 2v2 imediato (dez/2020) | R03 [4] |
| Heroes of the Storm | Moderno | Mudar só com jogo + opinião + dado | Habilidade binária sem ajuste fino | Reescrita | R03 [68] |
| League of Legends | Moderno (2021) | Mobilidade nova sempre um pouco mais forte | "Creep" sem resposta do oponente | Passe de redução de mobilidade | R03 [67] |
| Destiny 2 | Moderno (2023) | Habilidades de movimento sem limite no PvP | Mobilidade sem custo | Corte de mobilidade no PvP | R03 [78] (trecho) |
| MU Online | Moderno | Illusion Temple troca as habilidades normais por habilidades compradas com pontos (escudo de 15 s, paralisia de 15 s) | — | — | R03 [38] |
| Guild Wars 2 | Moderno | Divide números de habilidade por modo (PvE/PvP/WvW) | Custo de clareza: jogadores reclamam de ritmos diferentes | — | R03 [31] (trecho) |

## 10. Padrões e antipadrões

- **Padrão:** teto + imunidade + categoria de controle, revistos periodicamente (R03 §5 #4, #5).
- **Padrão:** relógio contra luta longa em vez de reduzir cura a cada patch (#3 contra #2).
- **Padrão com custo:** números diferentes por modo (#20): resolve, mas confunde. O projeto hoje tem um único conjunto para PvE e PvP, exceto SD e teto, que só existem no PvP.
- **Antipadrão:** "creep" (#18); efeito binário sem número; habilidade sem resposta.

## 11. Fontes

R03 §2(d), §3, §5 e bibliografia [3][4][6][14][31][38][67][68][70][71][78] (trecho: [14][31][71][78]); documentos e decisões citados na seção "Fontes" do `SKILL.md`. Nenhuma fonte externa nova foi acrescentada.
