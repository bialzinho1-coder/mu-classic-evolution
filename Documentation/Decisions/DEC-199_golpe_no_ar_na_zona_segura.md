# DEC-199 — Golpe no ar dentro da cidade (zona segura)

| Campo | Valor |
|---|---|
| **Identificador** | DEC-199 |
| **Título** | Habilidade de área lançada no ar dentro da zona segura: permitir ou recusar |
| **Status** | APROVADA |
| **Data** | 2026-12-09 (da proposta) · 2026-12-09 (da decisão) |
| **Substitui / substituída por** | — |

## Contexto

A decisão #198 (2026-12-09), a pedido do Diretor ("As habilidades bde skill como golpe giratório e golpe furioso possa ser usado mesmo sem bicho próximo"), fez as 18 habilidades em volta do personagem saírem mesmo sem ninguém na área: animação, MP e AG gastos, recarga, dano 0. Antes, sem ninguém perto, o servidor recusava ("Ninguém perto o bastante"). Como a zona segura não tem monstros e não permite PvP (#94, #108), dentro da cidade a habilidade era sempre recusada; agora sai no ar e gasta o MP e o AG do próprio jogador, sem acertar ninguém.

A revisão do QA (`Documentation/Reports/2026-12-09_golpe_de_area_no_ar/REVISAO_QA.md`) levantou o ponto como decisão de regra. Como é no original: **Hipótese**, sem fonte — o QA acha que a cidade não deixa usar habilidade de ataque; não confirmado.

## Problema

Dentro da zona segura, a habilidade de área deve sair no ar ou ser recusada?

## Alternativas

### A — Permitir, como está

O golpe sai no ar também na cidade.

- **Prós:** nada a mudar; uma regra só em todo lugar; só gasta recurso do próprio jogador, sem efeito em ninguém.
- **Contras:** golpe de ataque na cidade pode destoar do original (a confirmar); efeito visual em meio aos outros jogadores na cidade (o golpe no ar não é transmitido aos outros hoje).

### B — Recusar na zona segura, como o ataque

Dentro da zona segura, a habilidade de área é recusada com aviso.

- **Prós:** provável comportamento do original (a confirmar); cidade sem golpes.
- **Contras:** pequena mudança no servidor e no cliente, com teste; exceção à regra da #198.

## Recomendação técnica

O QA recomenda **B**, sem confirmação de como é no original. A documentação sugere confirmar o original com o `mu-game-designer` antes, se o Diretor não tiver preferência. Recomendação não é aprovação.

## Impactos

- **No jogo:** em A, dá para treinar o golpe na cidade; em B, não.
- **No código:** A, nenhum; B, `SkillService.cs` (recusa na zona segura, `PkRules`) e `Game.Skills.cs` (aviso no cliente), com teste.
- **Em decisões aprovadas:** B abre uma exceção à #198; A não revê nada.
- **Em custo e prazo:** pequeno nos dois casos.

## Consequências de não decidir agora

Fica valendo A: o golpe sai no ar dentro da cidade.

## Decisão do Diretor

> 2026-12-09, perguntado "O golpe de área no ar pode ser usado dentro da cidade?" (opções "Não, só fora" ou "Pode na cidade"): "Só fora". Aprovada a alternativa **B**: na zona segura a habilidade de ataque em volta do personagem é recusada, sem cobrar MP nem AG e sem marcar recarga (o ataque comum na cidade só é barrado contra jogador; contra monstro nunca houve regra equivalente).

## Depois da decisão

Implementada no mesmo dia: regra `ClassicSkills.AirCastProblem` (golpe no ar e `PkRules.IsSafe`; aviso "Não dá pra atacar dentro da cidade."); o servidor (`SkillService.cs`) recusa antes de cobrar MP e AG ou marcar recarga; o cliente (`Game.Skills.cs`) não toca a animação nem manda o pedido, com aviso único, online e offline. Só a área **vazia** dentro da cidade é recusada: com monstro de fora ao alcance, ou com Ctrl e jogador por perto, fica exatamente como antes; Chaos Castle, cerco e eventos não mudam. Testes nas cópias: 516 de 516 de jogo (4 novos; 9 em `AreaSkillEmptyCastTests.cs`) e 75 de 75 de rede; cliente com 0 erros. Não testado: ao vivo, na tela e o caminho do serviço com banco (o teste de MP e AG reproduz a ordem do código, não o chama). Ponto menor: o servidor mede a cidade pela posição gravada e o cliente pela posição na tela; bem na linha da cidade os dois podem divergir por um instante.
