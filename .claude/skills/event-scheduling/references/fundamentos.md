# event-scheduling — fundamentos

Leia ao propor opções para relógio, fuso, estado ou reinício de um evento. O que é "do projeto" foi conferido no código em 2026-12-09 (arquivo:linha no `SKILL.md`). O que é de fora vem da pesquisa 05 (número da bibliografia entre colchetes) ou está marcado como **Hipótese**. Nada aqui é recomendação de biblioteca: a escolha é do `software-architect` e, quando troca tecnologia ou acrescenta dependência, do Diretor.

Marcas nas citações: `(trecho)` = fonte lida só pelo trecho da busca no relatório de pesquisa; não sustenta sozinha uma recomendação. `(C)` = relato ou fórum.

## 1. Conceitos com definição operacional

| Conceito | Definição operacional | Como conferir no projeto |
|---|---|---|
| Instante | Um ponto único no tempo; em .NET, `DateTimeOffset` em UTC ou com offset explícito [56] (trecho) | O banco do projeto só aceita offset 0 (`H/CastleSiegeService.cs:50`) |
| Relógio de parede | "Sábado 21h" num fuso; pode não existir (hora pulada) ou existir duas vezes (hora repetida) na troca de horário [56] (trecho) | Todos os horários do jogo são de parede, na hora da máquina |
| Ocorrência | Uma execução concreta de um evento: (evento, horário previsto). Ex.: "Blood Castle de 2026-12-09 14:00 local" | Hoje não tem identificador; o horário previsto vive em `_start` |
| Fase derivada | Fase calculada do relógio a cada consulta | Cerco: `CastleSiegeRules.PhaseAt` |
| Fase guardada | Fase mantida num campo e trocada por transição | Arenas: `_phase` em cada serviço |
| Transição | Mudança de fase com efeito (anunciar, acordar monstros, pagar, gravar dono) | Métodos `OpenEntry`, `StartGame`, `FinishAsync`, `ExitAllAsync`, `EnterPhaseAsync` |
| Idempotência | Rodar o passo duas vezes dá o mesmo resultado que uma [48] | Para cada transição: há marca gravada que impeça repetir? |
| Disparo perdido (misfire) | O horário passou com o processo parado; a agenda decide se executa atrasado, pula ou executa uma vez [54] (trecho) | Hoje cada serviço decide sem querer (ver o exemplo) |
| Atraso do relógio | Diferença entre o segundo previsto e o tique real; `PeriodicTimer` não acumula tiques perdidos e só um consumidor espera por vez [53] | Não medido |
| Relógio injetável | O serviço recebe "que horas são" de fora | Só `InvasionService` (`Func<DateTimeOffset>`); `TimeProvider` não é usado |

## 2. Fuso e horário de verão

- O Brasil encerrou o horário de verão pelo Decreto 9.772/2019; pode voltar por outro decreto, e a base de fusos (tz) é atualizada quando isso acontece [57] (trecho).
- Servidor com horário fixo em hora local depende do fuso configurado no sistema operacional e de a base de fusos estar atualizada (pesquisa 05 §2(e), Hipótese do relatório).
- **No projeto (leitura do código):** `NextStart` e `CycleStart` montam o horário com o `Offset` do momento (`P/BloodCastleRules.cs:105`; `P/CastleSiegeRules.cs:72`; `P/InvasionRules.cs:31`). Numa troca de horário, o próximo início calculado antes da troca fica 1 h fora até ser recalculado; a chave do ciclo do cerco (`CycleStart(now).ToUniversalTime()`) muda 1 h dentro da mesma semana e a inscrição feita antes da troca deixa de ser achada. Só ocorre se a máquina estiver num fuso com horário de verão.
- O texto que o jogador vê ("Próximo: 14:00", "sáb 21:00") é a hora local do servidor, não a do jogador (`H/BloodCastleService.cs:161,367`; `H/CastleSiegeService.cs:497`).

## 3. Máquina de estados persistida e idempotência

A pesquisa 05 não achou fonte A de MMO descrevendo a máquina de estados de evento (§2(e), §6). O que sustenta o raciocínio:
- Quartz.NET tem armazenamento persistente (`AdoJobStore`) e tratamento de disparo perdido com limiar padrão de 1 min [54] (trecho).
- A chave de idempotência é a técnica genérica para "iniciar X da data D" não acontecer duas vezes [48].
- Requisito (Hipótese do relatório, não desenho): o evento precisa saber em que fase está depois de um reinício, e iniciar e encerrar precisam ser seguros se executados duas vezes.

Elementos que uma proposta precisa nomear (sem escolher a forma):
1. A chave da ocorrência e onde fica gravada.
2. Quais transições gravam marca **antes** do efeito com valor, e qual marca impede repetir.
3. O que se faz em cada caso de reinício: antes, dentro, depois da janela.
4. O que se devolve ao jogador se a ocorrência for cancelada (item de entrada, taxa).
5. Quem lê o mesmo dado para anunciar (o anúncio não pode divergir do servidor; pesquisa 05, pergunta 34).

## 4. Opções que aparecem (para comparar, não para escolher)

| Opção | O que resolve | Custo | Risco | Categoria provável |
|---|---|---|---|---|
| Injetar relógio nos serviços (`Func<DateTimeOffset>` como a invasão, ou `TimeProvider`) | Teste da agenda sem esperar | Baixo | Nenhum para o jogador | B |
| Marcar o fim como feito antes de pagar (por castelo) | Pagamento repetido | Baixo | Mudar ordem de gravação | B |
| Devolver ao chegar no login quem está em mapa de evento sem evento aberto | Personagem preso | Baixo a médio | Decidir para onde volta é regra (cidade do evento?) | B se "como no original", A se desvia |
| Gravar a ocorrência e as transições no banco | Reinício previsível, auditoria | Médio (tabela, migração) | Desenho com `database-persistence` | A quando troca tecnologia, acrescenta dependência ou muda o modelo de dados aprovado; B fora disso; na dúvida, A (`Documentation/Workflows/GOVERNANCA.md` §2) |
| Horários em configuração externa, em UTC | Mudar horário sem recompilar; anúncio e servidor do mesmo dado | Médio | Configuração errada abre evento fora de hora | A se mudar horário aprovado; B se só mover o mesmo horário para configuração |
| Biblioteca de agenda (Quartz.NET, Apache-2.0; Hangfire, núcleo LGPL-3.0 e pacotes pagos) | Agenda, persistência e disparo perdido prontos | Dependência nova, aprendizado | Licença (LGPL exige cuidado ao distribuir; Pro é pago), mais uma peça no caminho crítico (05, antipadrão "tecnologia nova no caminho crítico sem teste") | A (dependência e, no caso pago, aquisição) |
| Manter como está e documentar | Nada | Zero | Os riscos da `SKILL.md` | — |

## 5. Anúncio antecipado e janela

- A EVE pede aviso de luta grande com pelo menos um ciclo de manutenção de antecedência para preparar o hardware [13][14] (trecho: [14]); cronômetros que o jogador vigia não sofrem dilatação de tempo [9][11].
- WoW Wintergrasp passou a manter o cronômetro da batalha através de uma queda de servidor (patch 3.1) (pesquisa 01 [38][39]).
- No projeto, o anúncio é feito pelo próprio serviço na transição (`world.Announce`), com 5 min de antecedência nas arenas e de quinta 12h a sábado 21h no cerco. Não há anúncio fora do jogo.

## 6. Referências de mercado

| Jogo | Época | O que fez | O que deu errado | Reação | Fonte |
|---|---|---|---|---|---|
| EVE Online | Moderno (2011–2026) | Tempo de servidor único; TiDi desacelera o jogo, não os cronômetros que o jogador vigia | Lutas maiores que o previsto derrubaram nós | Aviso prévio de luta grande; reforço de nó | 05 [9][10][11][13][14] (trecho: [14]) |
| WoW Wintergrasp | Clássico (2008–2009) | Batalha de mundo periódica | Quedas de servidor no meio da batalha | Cronômetro que sobrevive à queda (3.1) | 01 [38][39] |
| Quartz.NET (biblioteca) | Atual | Disparo perdido com limiar padrão de 1 min; armazenamento em banco | — | — | 05 [54] (trecho) |

## 7. Padrões e antipadrões

Padrões: tempo em UTC, convertido só para exibir (05 §4); não dilatar o que o jogador vigia; aviso prévio; transação curta e repetível nas transições de valor (05 [43][45]).
Antipadrões: hora local guardada como instante; transição que paga antes de marcar; "o processo nunca cai"; evento sem dono para o caso "voltou depois da janela"; tecnologia nova no caminho crítico sem teste (05 [17]).

## 8. Fontes

Pesquisa 05 (§1 item 12; §2(d); §2(e); §4; §5.1 perguntas 18, 21-22; §5.2 pergunta 34; [9][10][11][13][14][17][43][45][48][53][54][55][56][57]); pesquisa 01 ([38][39]). Não houve fonte nova nesta skill.
