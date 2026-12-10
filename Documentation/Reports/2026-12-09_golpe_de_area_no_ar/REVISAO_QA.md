# Revisão de QA — habilidade em volta do personagem sai no ar (2026-12-09)

Pedido do Diretor: "As habilidades de skill como golpe giratório e golpe furioso possa ser usado mesmo sem bicho próximo". Revisão independente, sem commit. Skills lidas: `revisar-codigo`, `revisar-seguranca`, `testes-automatizados`. Nenhum código revisado foi alterado e nenhum teste novo foi acrescentado.

**Veredito: pode entregar.** Nada bloqueia; dois pontos menores e uma decisão de regra (zona segura).

## Testes rodados

Cópias de teste conferidas iguais ao projeto. Servidor: Network **75/75**, Gameplay **512/512** (os 5 novos de `AreaSkillEmptyCastTests` incluídos). Cliente: compila, 0 erros. Sonda ao vivo: não rodou (Godot e servidor do projeto abertos).

As 18 habilidades que saem no ar (todas de ataque em volta de quem lança): 102, 202, 302, 402, 502, 602, 702, 802, 906 Golpe Giratório, 907 Golpe Furioso, 1008, 1009, 1016, 1302, 1305 Terremoto, 1402, 1502, 1602. Nenhum buff, teleporte ou invocação está na lista.

## Achados

| Gravidade | Onde | Situação → efeito |
|---|---|---|
| Menor (decisão de regra) | `SkillService.cs:221-230` | Na zona segura (cidade, sem monstros) o golpe agora sai no ar; antes era recusado ("Ninguém perto…"). Só gasta MP/AG do próprio jogador; não acerta ninguém. No original, a cidade não deixa usar habilidade de ataque — a confirmar. |
| Menor | `Game.Skills.cs:532-539` × `SkillService.cs:227-229` | Cliente decide "no ar" pelos monstros que ele vê a 6,8 m; servidor, pelos dele a 7,2 m (unidades). Monstro entrando na borda: um lado conta Combo e o outro não. Consequência: só o efeito visual do fecho do Combo e a contagem local de flechas ficam errados até a próxima atualização; o dano do Combo é sempre o do servidor. |
| Menor (desempenho) | `SkillService.cs:66-170` | O pedido "no ar" agora passa por todas as consultas ao banco (itens, equipamento, Terremoto) antes da recusa por recarga; antes, sem ninguém perto, era recusado após uma consulta. Sem limite geral de taxa (pendência registrada), 20 pedidos/s custam ~5 consultas cada, sem ganho para o jogador. |

## Respostas

- **(a) Dá algo?** Não. `SkillService.cs:246` devolve antes de qualquer acerto: sem XP, Zen, drop, missão, PK, "último a atacar", acordar monstro. Combo, desgaste e flecha ficam de fora (`SideEffects`, `:183`, `:187`, `:196`). Mapas de evento sem monstros vivos (`living` falso) seguem o caminho antigo, sem "no ar": nada muda em Blood Castle, Devil Square, Chaos Castle ou cerco.
- **(b) Tira algo / quebra proteção?** Não acerta ninguém, então não fere zona segura nem proteção de iniciante. Atordoado é recusado antes (`:70`). Morto, troca/loja aberta e a contagem de "Selecionar personagem" não são conferidos aqui. Isso já era assim antes e o golpe no ar não ganha nada com isso.
- **(c) Custo e recarga.** MP e AG são cobrados uma vez (`:190-194`), depois de todas as checagens. Sem MP/AG o pedido é recusado sem cobrar (`:152-163`). A recarga é do servidor (`SkillCooldownRegistry`, `:167`): um golpe por recarga, por habilidade. Nenhum buff é consumido no uso, então nada é contornado.
- **(d) Com alvo: idêntico a antes.** Com monstro ou jogador na área, `intoAir` é falso e `SideEffects(false)` liga Combo, desgaste e flecha como antes. O resto do caminho não mudou. Habilidade que pede alvo continua no ramo antigo (`:231-236`).
- **(e) Combo.** Servidor e cliente não avançam nem fecham o Combo com golpe no ar (teste `Combo_AirCastBetweenSteps_*`; cliente `SpendSkill(s, countsForCombo: !intoAir)`). A corrida citada pelo implementador existe (achado Menor acima): diverge só o visual, não o dano.
- **(f) Uso novo?** Não. O golpe no ar não é transmitido aos outros jogadores: a resposta vai só para quem lançou, com uma linha de log no servidor por pedido. Buff, teleporte e invocação não saem no ar (precisam de alvo por esse caminho), então não dá para mover-se nem manter efeito. A animação já tocava antes da resposta do servidor.
- **(g) Testes.** Os 5 provam a regra pura (quem sai no ar, os efeitos, o Combo e a recarga do registro). Não há teste do serviço: a ordem "decide no ar → cobra → retorna antes de acertar" só foi conferida lendo o código. Risco: uma mudança futura em `UseSkillOnMonsterAsync` que mova o `return` de `:246` passaria nos testes.

## Não coberto

Teste ao vivo; teste do caminho do serviço (não há montagem de `SkillService` nos testes); comportamento visual do lado do cliente.

## Decisão de regra para o Diretor

Golpe no ar **dentro da cidade (zona segura)**: (a) permitir, como está — só gasta o MP do próprio jogador; (b) recusar na zona segura, como o ataque — recomendação da QA, que acha que no original a cidade não deixa usar habilidade de ataque (a confirmar). Recomendação não é aprovação.

## Depois da revisão

Acrescentado no registro das decisões #198 e #199 (2026-12-09); o texto acima é do QA e não foi alterado.

- **Zona segura:** o Diretor decidiu "Só fora" (decisão #199, `Documentation/Decisions/DEC-199_golpe_no_ar_na_zona_segura.md`): na cidade o golpe em volta do personagem é recusado sem cobrar MP nem AG e sem marcar recarga (o ataque comum na cidade só é barrado contra jogador; contra monstro nunca houve regra). Implementada: `ClassicSkills.AirCastProblem`; só a área vazia dentro da cidade é recusada; 516 de 516 de jogo e 75 de 75 de rede nas cópias. O servidor mede a cidade pela posição gravada e o cliente pela da tela: na linha da cidade podem divergir por um instante.
- **Raios diferentes (6,8 m × 7,2 m) e consultas ao banco antes da recarga:** seguem abertos; o segundo foi somado à P-10 no painel.
