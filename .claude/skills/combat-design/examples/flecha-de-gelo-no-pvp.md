# Exemplo trabalhado — rever a Flecha de Gelo (1106) como habilidade de PvP

> **Revisão de método, não proposta.** Tudo o que é do código está com arquivo:linha conferido em 2026-12-09. Números de personagem são **hipótese de exemplo**. O exemplo termina em perguntas para o Diretor, não em mudança.
>
> `P/` = `Server/src/MuClassicEvolution.Server.Persistence/`; `H/` = `Server/src/MuClassicEvolution.Server.Host/`.

## 1. Por que esta habilidade

É, hoje, uma das duas únicas fontes de controle em jogador no servidor (com o Gelo do mago) e a única que **atordoa** (`H/SkillService.cs:511-519`). Toda conversa sobre controle no PvP passa por ela.

## 2. Ficha como está no código

| Campo | Valor | Onde |
|---|---|---|
| Classe e papel | Fairy Elf — dano à distância e suporte (curas e buffs da mesma classe) | `Documentation/SKILLS_CLASSES_CLASSICAS_LVL400.md` §2 |
| Tipo | Básica, alvo único | `P/SkillCatalog.cs:172`; formato `Single` por exclusão em `P/ClassicSkills.cs:77-84` |
| Origem | **Não existe** nas versões clássicas da referência: nível, MP e dano são próprios do projeto | comentário em `P/SkillCatalog.cs:166` |
| Requisitos | Nível 160; arco equipado e flechas | `P/SkillCatalog.cs:172`; `H/SkillService.cs:131-140` |
| Custo | MP 10; AG 12 | `P/SkillCatalog.cs:172` |
| Recarga | Base 1.500 ms → `1.500 × max(0,5; 1 − Agi/100)` = **750 ms** com Agilidade ≥ 50 | `P/CombatFormulas.cs:212-213` |
| Dano | `(ataque do arco + 50 × 9,6) × 1,0`; o ataque do arco é `0,94 × Força + 1,89 × Agilidade + arma` | `P/SkillCatalog.cs:19`; `P/ClassFormulas.cs:84,128-135`; `H/SkillService.cs:176-180` |
| Alcance | 70 unidades (habilidade) | `H/SkillService.cs:501`; `H/MonsterWorld.cs:10` |
| Pipeline | Acerto PvP, escudo, defesa, crítico, redutores, SD 90%, teto 40% | `H/WorldPvpService.cs:79-123` |
| Controle no PvP | Se o golpe tirou dano e não matou: atordoamento (`Stun`) por 1,5 s | `H/SkillService.cs:506,517`; `H/ActiveControlRegistry.cs:16,40` |
| Efeito do atordoamento | Bloqueia ataque normal, habilidade e buff | `H/WorldPvpService.cs:58`; `H/SkillService.cs:70-73`; `H/CombatService.cs:105-108` |
| Controle em monstro (para comparar) | Congela 7 s | `P/ClassicSkills.cs:161` |
| Reaplicação | Recusada até 4,5 s após a anterior (mesmo tipo) | `H/ActiveControlRegistry.cs:17,31-34,43` |
| Resposta do alvo | Antídoto tira o gelo (`H/ActiveControlRegistry.cs:51-57`, usado em `H/ShopService.cs:156`); esperar a imunidade | |
| Resistência | O Anel de Gelo (#114) resiste ao **Gelo** em jogador, mas **não** é consultado para a Flecha de Gelo | `H/SkillService.cs:515` contra `:518` |
| Legibilidade | Mensagem "A Flecha de Gelo te congelou!" e estado "CONGELADO" no HUD | `H/SkillService.cs:518`; `H/MonsterService.cs:74` (#106) |
| Movimento | Travado só no cliente; o servidor não confere controle no movimento (H-11) | `H/WorldService.cs:42-83` |

## 3. Medidas derivadas (método)

**Janela de controle.** Uma elfa sozinha atordoa no máximo 1,5 s a cada 4,5 s = **33% do tempo** do alvo, mesmo com recarga de 750 ms (as tentativas no meio são recusadas pela imunidade). O Gelo do mago é de outro tipo (`Slow`) e pode se somar; não há retorno decrescente entre tipos.

**Chance de acerto (ficha hipotética).** Elfa nível 200, Agilidade 900; alvo DK nível 200, Agilidade 400:
- taxa de ataque PvP da elfa `3 × 200 + 900 × 0,6 = 1.140` (`P/ClassFormulas.cs:165-171`);
- taxa de defesa PvP do DK `2 × 200 + 400 × 0,5 = 600` (`P/ClassFormulas.cs:174-179`);
- acerto `1 − 600/1.140 ≈ 0,47` (`P/ClassFormulas.cs:187-188`).
Como o atordoamento só entra se o golpe tirar dano (`H/SkillService.cs:506`), a chance de controlar por tentativa é a de acertar (e não ser bloqueado por escudo). Contra uma elfa (defesa PvP `2 × nível + Agi × 0,1`) a mesma conta dá outro número: o controle depende do par, não só da habilidade.

**Recurso.** 12 de AG por uso; numa luta de 10 s com reaplicação a cada 4,5 s, cerca de 3 usos que controlam (≈ 36 AG), mais as tentativas recusadas, que também cobram (a cobrança vem antes do golpe, `H/SkillService.cs:189-194`). A AG máxima e a recarga da elfa saem de `P/VitalsRules.cs:46,52-56`.

## 4. Counterplay e legibilidade (perguntas da ficha)

| Pergunta | Resposta hoje |
|---|---|
| O alvo vê chegando? | Só depois: o aviso é pós-golpe (mensagem e HUD). Antecipação visual do tiro é assunto de `game-feel-juice` |
| O alvo tem resposta? | Antídoto (item, custo de tempo e de compra); a imunidade de 3 s; sair do alcance de 70 **antes** do tiro |
| Há resistência por equipamento? | Não para esta habilidade (o anel só cobre o Gelo) |
| O servidor garante o efeito prometido? | Garante o bloqueio de ações; não garante o bloqueio de movimento (H-11) |

## 5. O que levar ao Diretor (sem decidir)

1. A Flecha de Gelo é desenho próprio (não está no original da referência): qualquer mudança nela é categoria A (`decisao-estrategica`).
2. O Anel de Gelo não resiste a ela no PvP. Isso é intenção ou lacuna? (Pesquisar no original como o anel e o gelo da elfa interagem: `pesquisar-mecanica-mu`.)
3. O travamento de movimento só no cliente (H-11) é furo de autoridade: o par `server-authority-anticheat` deve medir o risco.
4. Os controles das Mobilidades modernas (`P/ControlEffectCatalog.cs:20-28`) não são aplicados; se forem ligados, a janela de controle somada muda e precisa de nova medida (`pvp-balancing`).

## 6. Próximos passos de método

- Medir em playtest a taxa de acerto real e o tempo sob controle por minuto (`pvp-playtesting`).
- Registrar a ficha final em `templates/ficha-de-habilidade.md` quando houver proposta.
