---
name: event-scheduling
description: Analisar e projetar o agendamento de eventos e cercos do MU Classic Evolution - relógio de cada serviço, hora local × UTC e horário de verão, estado do evento em memória × persistido, idempotência de início e fim, o que acontece se o servidor reinicia no meio ou depois da janela, calendário em código × configuração, anúncio e relógio de teste. Use antes de mexer no horário ou no relógio de qualquer evento.
user-invocable: false
---

# event-scheduling — relógio, fuso, estado e reinício dos eventos

## Identificação

| Campo | Valor |
|---|---|
| Nome | `event-scheduling` |
| O que é | Como ler os relógios dos eventos que existem e como avaliar qualquer mudança de horário, fuso, estado ou reinício, sem escolher biblioteca nem mudar regra |
| Agentes responsáveis | `software-architect` (desenho e dependência), `backend-multiplayer-engineer` (serviços e testes), `qa-security-engineer` (reinício, duplicação de recompensa) |
| Última revisão | 2026-12-09 |
| Versão | 1.1 |

## Finalidade

Todos os eventos competitivos do jogo (Blood Castle, Devil Square, Chaos Castle, invasões e o Castle Siege) dependem de um relógio que mora no código, na hora local da máquina, e de um estado que vive só na memória. Isso funciona com o servidor sempre ligado na máquina do Diretor; deixa de funcionar quando houver hospedagem, fuso diferente, reinício no meio de um cerco ou recompensa que não pode sair duas vezes. Esta skill ensina a levantar o estado real, prever o que um reinício faz em cada fase e preparar a decisão técnica, sem adotar dependência nem mudar horário (isso é do arquiteto e do Diretor).

## Use quando / Não use quando

Use quando:
- for mudar horário, duração, intervalo ou fuso de um evento, ou levar o servidor para outra máquina;
- for perguntar "o que acontece se o servidor cair durante X";
- for criar evento novo com horário, anúncio antecipado ou janela;
- for escrever teste de agenda ou revisar um `BackgroundService` de evento.

Não use quando (vá para):
- o efeito de um reinício no jogo (quem ganha, quem perde, se o cerco é justo) → `castle-siege`, `world-bosses-events` (aqui só a engenharia);
- como gravar o estado no banco (transação, concorrência, migração) → `database-persistence`;
- registrar o que aconteceu no evento → `telemetry-analytics`;
- carga e lag no pico do evento → `multiplayer-netcode-performance`;
- comunicar aos jogadores uma mudança de horário → `live-operations`;
- mudar a regra do evento (duração, vagas, prêmio) → é categoria A: `decisao-estrategica`.

## Estado no projeto

Aprovado: horários fixos "como no original" nas decisões **#100** (Blood Castle), **#101** (Devil Square), **#102** (Chaos Castle), **#103** (Castle Siege), **#115** (invasões); **#98** registra que a guerra de guildas "fica em memória (reiniciar o servidor encerra)". Nenhuma decisão trata de fuso, UTC, persistência de estado de evento ou configuração externa de horário.

Implementado (conferido em 2026-12-09; `P/` = `Server/src/MuClassicEvolution.Server.Persistence/`, `H/` = `Server/src/MuClassicEvolution.Server.Host/`):

| Peça | Onde |
|---|---|
| Um `BackgroundService` por evento, `PeriodicTimer` de 1 s, exceção vira aviso no log e o relógio segue | `H/BloodCastleService.cs:373-383`; `H/DevilSquareService.cs:237-241`; `H/ChaosCastleService.cs:349-353`; `H/CastleSiegeService.cs:503-513`; `H/InvasionService.cs:83-91`; registro em `H/Program.cs:32,35,38,41,59` |
| Horários: Blood Castle horas pares (5 min de entrada, 20 de jogo, 1 de saída); Devil Square horas ímpares (5/20/3); Chaos Castle horas pares e meia (5/10/1); invasão dourada 00:30 e a cada 4 h, Dragão Vermelho 01:30 e a cada 4 h (30 min); cerco sábado 21h–23h | `P/BloodCastleRules.cs:27-30,103-107`; `P/DevilSquareRules.cs:20-22,111`; `P/ChaosCastleRules.cs:21-23,94-97`; `P/InvasionRules.cs:18-19,28-34`; `P/CastleSiegeRules.cs:67-98` |
| Hora local da máquina: `DateTimeOffset.Now` em todos; o próximo horário é montado com o `Offset` do momento | `H/BloodCastleService.cs:49,68`; `H/ChaosCastleService.cs:41,61`; `H/DevilSquareService.cs:30,39`; `H/CastleSiegeService.cs:40`; `P/BloodCastleRules.cs:105`; `P/CastleSiegeRules.cs:72` |
| Chave do ciclo do cerco gravada em UTC a partir do domingo 0h local | `H/CastleSiegeService.cs:50-51,177,436-437` |
| "Dia" do Lord Mix pela data local | `H/CastleSiegeService.cs:342` |
| Estado só em memória: fase, horário, jogadores e placar de cada arena; selo, atacantes e quem está no mapa do cerco; invasão ativa | `H/BloodCastleService.cs:46-51`; `H/ChaosCastleService.cs:37-43`; `H/DevilSquareService.cs:27-32`; `H/CastleSiegeService.cs:24-37`; `H/InvasionService.cs:12-25` |
| Relógio injetável: só a invasão (`Func<DateTimeOffset>`), usado no teste; o cerco tem o campo, mas o construtor fixa `Now`; os outros três chamam `DateTimeOffset.Now` direto | `H/InvasionService.cs:10,20`; `Server/tests/MuClassicEvolution.Server.Gameplay.Tests/InvasionTests115.cs:38`; `H/CastleSiegeService.cs:21,40` |
| `TimeProvider`, Quartz, Hangfire, `TimeZoneInfo` | **Não existem** (busca em `Server/src`) |
| Atalho de teste `MU_EVENTS_DEBUG=1` (abre na hora, encurta) | `H/BloodCastleService.cs:18,149-156`; `H/DevilSquareService.cs:16`; `P/CastleSiegeRules.cs:139` |
| O anúncio sai do mesmo serviço, na hora da transição (sem antecedência além dos 5 min de entrada e da quinta 12h do cerco) | `H/BloodCastleService.cs:105`; `H/CastleSiegeService.cs:150-170` |

Lido no código, não testado (levar como pergunta, nunca como fato medido):
- **Reinício** perde o estado das cinco agendas; o que acontece em cada fase está em `examples/eventos-de-hoje-e-reinicio.md`. O item de entrada (capa, convite, armadura e taxa) é gravado na entrada e não é devolvido se o evento sumir (`H/BloodCastleService.cs:174-178`; `H/DevilSquareService.cs:143-147`; `H/ChaosCastleService.cs:320-324`).
- **Fim não idempotente** no Blood Castle: `FinishAllAsync` percorre castelos sem vencedor; se a gravação de um castelo falhar depois de outro ter gravado, o relógio repete no segundo seguinte e paga de novo os que já gravaram (`H/BloodCastleService.cs:255-265,281-306`).
- **Horário de verão**: se a máquina estiver num fuso com troca de hora, a chave do ciclo do cerco calculada no domingo e na quinta difere em 1 h e a inscrição some do ranking (`H/CastleSiegeService.cs:51,177`). A causa está em `P/CastleSiegeRules.cs:70-73`: o domingo 0h é montado com o deslocamento de agora (`now.Offset`), e a mesma troca desloca em 1 h as fronteiras de fase de `PhaseAt` (`:77-90`). Hoje o Brasil não tem horário de verão (pesquisa 05 [57]); a hospedagem não está definida.
- Personagem que estava num mapa de evento quando o servidor caiu: não achei código que o devolva à cidade no login (busca por `IsBloodCastle`, `IsChaosCastle`, `IsDevilSquare`, `RespawnPoint`).

Divergência conhecida (auditoria H-5; a correção espera o Diretor): `RESET_AND_EVENTS.md:10-16` ainda descreve Blood Castle de 10 min sob demanda e Chaos Castle a cada 3 h. Vale o código e #100–#102.

Espera decisão: hospedagem e fuso do servidor (pendência de `DECISIONS.md`); persistir estado de evento, horário em configuração ou adotar biblioteca de agenda são **arquitetura (A)** quando trocam tecnologia, acrescentam dependência ou mudam o modelo de dados aprovado, e B fora disso (na dúvida, A: `Documentation/Workflows/GOVERNANCA.md` §2); corrigir a repetição do fim e injetar relógio nos serviços é **B** (técnica, sem mudar regra).

## Fundamentos

- **Instante × relógio de parede.** Guardar e comparar em UTC; converter para hora local só para mostrar. Hora local tem horas inválidas e ambíguas na troca de horário (pesquisa 05 §2(e), [56]).
- **Fase derivada × fase guardada.** O cerco deriva a fase do relógio a cada segundo (`PhaseAt`), o que sobrevive a reinício; as arenas guardam a fase num campo, que não sobrevive.
- **Idempotência.** Começar ou terminar a mesma ocorrência duas vezes tem de dar o mesmo resultado que uma vez; a técnica é a chave da ocorrência (evento + horário previsto) gravada antes do efeito (05 [48]).
- **Reinício tem três casos:** antes da janela (nada a fazer), dentro (retomar, recomeçar ou cancelar com devolução) e depois (fechar o que ficou aberto ou registrar que não houve). A escolha para o jogador é de design; o mecanismo é engenharia.
- **Relógio injetável** torna a agenda testável sem esperar o horário (`PeriodicTimer` aceita `TimeProvider`, 05 [53]).
- Detalhe e bibliotecas: `references/fundamentos.md`.

## Procedimento

1. **Inventário**: para o evento em causa, abrir as regras e o serviço e preencher a linha da tabela do exemplo (horário, onde está o relógio, o que fica em memória, o que é gravado na entrada). Produz: a linha com arquivo:linha.
2. **Máquina de estados**: desenhar fases e transições como o código faz (quem dispara, o que grava, o que anuncia). Produz: diagrama curto.
3. **Matriz de reinício**: para cada fase, o que o código faz se o processo morrer e voltar dentro e depois da janela. Produz: tabela "fase × dentro × depois", marcada "leitura do código" até ser testada.
4. **Idempotência**: para cada efeito com valor (recompensa, item, troca de dono, anúncio), o que acontece se o passo rodar duas vezes. Produz: lista de passos não idempotentes.
5. **Fuso**: em que fuso a máquina roda, que hora o jogador vê, onde há data local (dia, ciclo). Produz: lista de pontos sensíveis a fuso e a horário de verão.
6. **Opções**: para cada problema, 2 ou 3 caminhos com custo e risco (ver `references/fundamentos.md` §4), dizendo o que é B e o que é A. Não escolher biblioteca.
7. **Testes**: o que dá para testar com relógio falso e o que exige reinício real (`testes-automatizados`; ensaio em `pvp-playtesting`). Produz: lista de testes.
8. **Encaminhar**: efeito no jogador → `castle-siege`/`world-bosses-events`; gravação → `database-persistence`; decisão A → `decisao-estrategica`.

## Como analisar

- **Onde está a verdade do horário?** No código, na configuração, no banco? O anúncio e o servidor leem do mesmo lugar? (05, pergunta 34.)
- **O que o jogador já pagou** quando o processo morre: item de entrada, taxa, tempo de fila.
- **O que o processo já pagou** ao jogador: XP, Zen, joia, dono do castelo. Um segundo pagamento é possível?
- **Quanto tempo de janela sobra** no reinício (`examples/` mostra o caso da invasão que reabre com 30 min cheios).
- **Colisões de horário**: dois eventos no mesmo minuto disputam os mesmos jogadores e a mesma CPU (no sábado, o cerco cruza Blood Castle, Devil Square e Chaos Castle).
- **Teste**: a regra pura (`NextStart`, `PhaseAt`) é testável hoje porque recebe `now`; o serviço não é, exceto a invasão.

## Boas práticas e erros comuns

| Erro | Por que acontece | O que fazer |
|---|---|---|
| Dizer "o evento é às 20h" sem fuso | O código usa a hora da máquina | Sempre "hora local do servidor"; perguntar qual é o fuso da hospedagem |
| Achar que o cerco "retoma" depois de cair | A fase volta certa porque é derivada | O estado da batalha (selo, dono parcial) não volta: `castle-siege` |
| Corrigir o reinício gravando tudo a cada segundo | Parece seguro | Gravar só as transições e a chave da ocorrência; custo e desenho com `database-persistence` |
| Propor Quartz ou Hangfire como solução | Biblioteca pronta | É dependência nova: decisão do arquiteto e, se trocar tecnologia, do Diretor; Hangfire tem núcleo LGPL e partes pagas (05 [55]) |
| Testar agenda esperando o relógio | Não há relógio injetável | Injetar relógio (B) e testar com hora fixa |
| Tratar a divergência H-5 como erro a corrigir aqui | Documento antigo | Registrar; correção é do `documentation-research-specialist` com o Diretor |

## Riscos

| Risco | Sinal que antecipa |
|---|---|
| Recompensa paga duas vezes num fim que repete | "Falha no relógio do Blood Castle" no log seguida de um segundo "terminou" do mesmo castelo |
| Jogador perde item de entrada num reinício | Reinício entre hh:55 e hh:21; queixa de capa, convite ou taxa |
| Personagem preso em mapa de evento | Login em mapa 110–135 sem evento aberto |
| Cerco recomeça do dono antigo | Dois "Castle Siege começou" no mesmo sábado (`H/CastleSiegeService.cs:223`) |
| Inscrição do cerco some por horário de verão | Servidor num fuso com troca de hora; ranking vazio na quinta |
| Evento no horário errado para a comunidade | Jogadores em outro fuso; hospedagem fora do Brasil |
| Comercial: evento perdido sem explicação corrói a confiança | Sem nota de incidente (`live-operations`) |

## Qualidade, aceitação e métricas

Pronta quando: cada evento citado tem horário, relógio e estado com arquivo:linha conferido; a matriz de reinício cobre antes, dentro e depois; os passos não idempotentes estão listados; fuso e horário de verão foram tratados; opções vêm com custo, risco e categoria; nenhuma biblioteca foi adotada e nenhum horário mudado. Métricas a pedir à `telemetry-analytics`: início e fim de cada ocorrência com a hora prevista e a real; ocorrências repetidas ou perdidas; reinícios por semana e a fase de cada evento no momento; itens de entrada consumidos sem evento; atraso do relógio (diferença entre o segundo previsto e o tique real).

## Arquivos de apoio

- `references/fundamentos.md` — leia ao propor opções: UTC e fuso, horário de verão no Brasil, máquina de estados persistida, idempotência, recuperação de disparo perdido, anúncio, relógio de teste, bibliotecas .NET e referências de mercado.
- `examples/eventos-de-hoje-e-reinicio.md` — leia antes da primeira análise: todos os eventos de 2026-12-09 com serviço, horário, relógio e o efeito de um reinício em cada fase.
- `checklists/validacao.md` — confira antes de entregar.

## Fontes

- `Documentation/Research/Competitivo/05_engenharia_multijogador_competitivo.md` §1 item 12, §2(d) "Estado em memória × banco num reinício", §2(e), §4 (padrões "Não dilatar o que o jogador vigia", "Aviso prévio", "Tempo em UTC"), §5.1 perguntas 18, 21-22, §5.2 pergunta 34; bibliografia [9][11][13][14][48][53][54][55][56][57].
- `Documentation/Research/Competitivo/01_cercos_territorio_guildas.md` §5 pergunta 17 e [38][39] (timer do Wintergrasp que sobrevive a queda).
- Auditoria de 2026-12-09 (B "Agendador", H-5); decisões #98, #100–#103, #115.

## Histórico

| Data | O que mudou | Por quê |
|---|---|---|
| 2026-12-09 | Criação (v1.0) | Missão da biblioteca de skills; agenda sem persistência nem fuso definido |
| 2026-12-09 | v1.1: causa do horário de verão no cerco apontada em `CastleSiegeRules.cs:70-73`, com o deslocamento das fases; critério único de categoria para persistir estado de evento; marcas `(trecho)` e `(C)` nas fontes; item do filtro de design na checklist | Revisão do `qa-security-engineer` de 2026-12-09 (L12, L13) |
