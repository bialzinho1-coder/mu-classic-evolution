---
name: pvp-playtesting
description: Testar o PvP do MU Classic Evolution - roteiro de playtest estruturado, simulação de combate (teórica e Monte Carlo a partir das fórmulas do servidor), ensaio de evento em massa e teste de carga, e como transformar o achado em ajuste ou em decisão para o Diretor. Use ao planejar ou relatar qualquer teste de PvP, ao validar uma mudança de combate e antes de juntar muitos jogadores.
user-invocable: false
---

# pvp-playtesting — testar PvP: playtest, simulação e carga

## Identificação

| Campo | Valor |
|---|---|
| Nome | `pvp-playtesting` |
| O que é | Como planejar, executar e relatar testes de PvP (com pessoas, por simulação e de carga) e converter o resultado em ajuste ou decisão |
| Agentes responsáveis | `qa-security-engineer` (plano, execução, relatório), `mu-game-designer` (objetivo e leitura de design), `backend-multiplayer-engineer` (instrumentação, simulador, carga) |
| Última revisão | 2026-12-09 |
| Versão | 1.5 |

## Finalidade

O PvP é a finalidade do jogo (diretriz do Diretor de 2026-12-09, oficialização pendente), mas o projeto nunca testou com mais de 3 clientes juntos e nenhum teste automatizado chega ao caminho de combate (P-09). Sem teste estruturado, o balanceamento vira opinião e o primeiro evento cheio vira o teste de carga. Esta skill ensina a montar um playtest com objetivo e coleta, a simular confrontos com as fórmulas reais, a ensaiar eventos em massa com segurança e a escrever um relatório que vire ajuste (categoria B) ou decisão (categoria A).

## Use quando / Não use quando

**Use quando:** for testar uma mudança de combate, habilidade ou regra de PvP; validar uma hipótese de balanceamento; ensaiar Chaos Castle, cerco ou guerra com várias pessoas; medir carga e latência com muitos clientes; estimar taxa de vitória por simulação; relatar um playtest.

**Não use quando:**
- for escrever e rodar teste automatizado de regra ou de mensagem: `testes-automatizados` (leia-a; esta skill não repete o que ela diz);
- for decidir o que o servidor registra e como montar painel: `telemetry-analytics`;
- for calcular TTK ou ler taxa de vitória sem teste novo: `pvp-balancing`;
- for desenhar a habilidade: `combat-design`;
- for arquitetura de rede e escala: `multiplayer-netcode-performance`; trapaça: `server-authority-anticheat`;
- for revisar código: `revisar-codigo`; segurança: `revisar-seguranca`.

## Estado no projeto

Conferido em 2026-12-09. `P/` = `Server/src/MuClassicEvolution.Server.Persistence/`; `H/` = `Server/src/MuClassicEvolution.Server.Host/`.

**O que existe:**
- Testes de regra de PvP (sem banco): `PkTests`, `PvpParityTests` (4), `GuildWarTests`, `ChaosCastleTests`, `CastleSiegeTests`, `VitalsTests105`, `CombatAndWallsTests109`, `CombatFormulasTests` em `Server/tests/MuClassicEvolution.Server.Gameplay.Tests/` (auditoria F). O de controle confere teto e imunidade (`PvpParityTests.cs:54-64`).
- Teste ao vivo guiado por roteiro, um por vez (porta 55901, um banco) — regras em `testes-automatizados`. O roteiro não está versionado (P-16).
- `MU_EVENTS_DEBUG=1` abre os eventos na hora para teste; no cerco, pula fase, dura 10 min e portões e estátuas têm 1/50 do HP; no Devil Square o tempo anda 6× (`H/ChaosCastleService.cs:10`; `H/CastleSiegeService.cs:9`; `P/CastleSiegeRules.cs:136-139`; `H/DevilSquareService.cs:10`). **Ensaio com essa variável não é o evento real.**
- Registro: só `ILogger` (ex.: abate em `H/WorldPvpService.cs:168`; placar do Chaos Castle em `H/ChaosCastleService.cs:249`).

**Não existe:**
- Teste automatizado que chegue a `WorldPvpService`, `SkillService` ou `CombatService` (**P-09**; busca nos testes sem resultado). O pipeline de PvP (`H/WorldPvpService.cs:79-170`) só foi exercitado ao vivo.
- Simulador de combate, ferramenta de teste de carga, robôs de teste, gravação e reprodução de sessões (auditoria F; `Tools/` não tem).
- Teste com mais de 3 clientes juntos (#103; `Documentation/PROJECT_STATUS.md`); o Chaos Castle aceita 70 (`P/ChaosCastleRules.cs:19`).
- Telemetria estruturada de combate (`telemetry-analytics`).

**Riscos já conhecidos que um playtest de PvP vai tocar (não corrigir aqui):** H-9 e H-10 (dano de PvP diferente do documento), H-11 (controle não trava movimento no servidor), H-12 (portão do cerco não barra jogador no servidor), P-11 (movimento sem tempo), a recarga conferida e gravada sem atomicidade (`H/SkillCooldownRegistry.cs:19-24`; pedidos de uma conexão são processados em série, então a corrida exige uma segunda conexão com o mesmo personagem, hoje aceita — P-01; a confirmar com teste). Achado sobre eles vai para o relatório como confirmação ou medida, e a correção espera o Diretor.

**Espera decisão do Diretor:** teste com pessoas de fora da equipe; qualquer ferramenta paga; teste fora da máquina local (P-01 a P-11 abertos); recompensa a testadores.

## Fundamentos

- **Playtest tem uma pergunta.** "Ver se está bom" não é objetivo; "o Gelo do mago trava o DK por mais de 30% da luta?" é.
- **Três tipos de teste, três perguntas:** simulação responde "o que as fórmulas dizem" (rápida, barata, não diz se é divertido, R05 [64], grau B, trecho); playtest com pessoas responde "o que acontece com gente jogando" (percepção, leitura, latência); carga responde "o servidor aguenta" (laço, banco, rede). Um não substitui o outro: conclusão razoável, mas a fonte do R05 para isso ([61]) é um PDF que a pesquisa não conseguiu ler (trecho de busca, autores não confirmados), e não a sustenta sozinha.
- **Simulação usa o código do servidor, não uma cópia.** As fórmulas de `P/` são estáticas e podem ser chamadas direto; a ordem do pipeline mora em `H/WorldPvpService.cs:79-123` e precisa ser seguida passo a passo (ou extraída, decisão técnica). Simulador que reimplementa diverge (lição do modo offline, P-12; R05 §2(g) "Opções").
- **Sorteio com semente.** Resultado de simulação ou de teste de regra só se reproduz com semente fixa (`testes-automatizados`; R05 §2(g)).
- **Amostra:** playtest com pessoas dá poucas lutas; serve para percepção e para achar o caso estranho, não para taxa de vitória (margem de ±9,8 pontos com 100 lutas, `pvp-balancing`).
- Detalhes, métodos e referências: `references/fundamentos.md`.

## Procedimento

1. **Pergunta e hipótese.** Uma pergunta, uma hipótese mensurável, o critério de "confirmado / refutado". Produz: seção 1 de `templates/plano-de-playtest.md`.
2. **Escolher o tipo:** simulação (fórmula), playtest (pessoas), ensaio de evento, carga — ou a combinação. Produz: tipo e justificativa.
3. **Simular primeiro** quando a pergunta for numérica: TTK, taxa de vitória esperada, tempo sob controle, com o método de `references/fundamentos.md` §2. Produz: distribuição e previsão que o playtest vai conferir.
4. **Planejar o playtest:** composição (classes, níveis, equipamento declarados), cenário (mapa, distância inicial, formato), roteiro de rodadas, o que cada observador olha, o que coletar (mensagens do servidor, `ILogger`, vídeo, cronômetro, ficha antes/depois), segurança (contas de teste, sem senha no relatório, limpeza no fim — regras de `testes-automatizados`). Produz: plano completo.
5. **Ensaio de evento ou carga:** seguir o roteiro de `references/fundamentos.md` §3-§4; começar pequeno (3 → 10 → 30), com as perguntas do R05 §5.1 que o teste responde. Produz: plano de escala.
6. **Executar** uma variável por vez; registrar tudo na hora; não corrigir nada durante o teste.
7. **Relatar** em `templates/relatorio-de-playtest.md`: resultado contra a previsão, números com n, achados por gravidade, o que foi e o que não foi verificado.
8. **Converter o achado:** defeito (código diferente da regra aprovada) → correção com teste que falha antes (`testes-automatizados`, categoria B); número a ajustar → ficha em `pvp-balancing` com opções; regra nova ou desvio do original → `decisao-estrategica` (A); furo de autoridade → `server-authority-anticheat`.

## Como analisar

- **Previsto × medido:** cada número do playtest ao lado do número da simulação. Diferença grande aponta para ritmo do cliente, latência, regra que o documento descreve e o código não aplica (H-9, H-10) ou defeito.
- **Percepção × dado:** registrar o que os testadores sentiram (frase curta) separado do que foi medido; percepção é sinal, não prova (Pardo, R03 [70]).
- **Gravidade:** bloqueante (quebra regra aprovada, trava, perde item), alta (decide luta por defeito), média, baixa.
- **Repetibilidade:** achado que não se repete com o mesmo roteiro fica "não reproduzido".

## Boas práticas e erros comuns

| Erro | Por que acontece | O que fazer |
|---|---|---|
| Playtest sem pergunta | "Vamos ver" | Uma pergunta e um critério por sessão |
| Concluir taxa de vitória com 10 lutas | Pressa | Taxa vem da simulação ou de telemetria; playtest dá percepção e caso estranho |
| Simulador com fórmulas copiadas | Mais fácil | Chamar as funções de `P/`; seguir a ordem de `HitAsync`; conferir contra uma luta ao vivo |
| Ensaiar o cerco com `MU_EVENTS_DEBUG` e chamar de "testado" | O modo acelera | Declarar o modo; o número de jogadores e o tempo real ficam "não verificados" |
| Mudar duas coisas entre rodadas | Economia de tempo | Uma variável por vez |
| Corrigir durante o teste | Vontade de resolver | Anotar e corrigir depois, com teste |
| Teste de carga no servidor do Diretor | É o que está ligado | Cópia separada, porta e banco próprios; nunca o jogo aberto dele |
| Repetir no relatório as regras de teste ao vivo | Querer ser completo | Apontar para `testes-automatizados` |

## Riscos

| Risco | Sinal que antecipa |
|---|---|
| Primeiro evento cheio virar o teste de carga (comercial) | Evento anunciado sem ensaio acima de 3 clientes |
| Ajuste por percepção de poucos testadores | Relatório sem números ao lado das frases |
| Simulação divergir do servidor | Simulador sem conferência contra luta ao vivo |
| Achado de defeito virar "ajuste de balanceamento" | Relatório que propõe mudar número quando o código está fora da regra aprovada |
| Dados pessoais de testadores expostos | Endereço de rede ou senha em relatório (R05 §5.1 pergunta 24) |

## Qualidade, aceitação e métricas

- **Bom trabalho:** pergunta clara, previsão antes, números com n, separação entre percepção e medida, achados por gravidade com encaminhamento, limpeza feita.
- **Pronto quando:** `checklists/validacao.md` está todo "sim".
- **Medir em todo playtest de PvP (mínimo):** TTK por luta, golpes recusados por motivo (alcance, recarga, atordoado), segundos sob controle, dano no SD × no HP, golpes no teto; em carga: tempo do laço de 100 ms (p50/p95/p99), consultas por segundo, latência de gravação no banco (R05 §5.3).

## Arquivos de apoio

- `references/fundamentos.md` — leia ao montar simulação (teórica e Monte Carlo), ensaio de evento, teste de carga e ao classificar achados; tem as referências de mercado.
- `examples/playtest-gelo-do-mago-contra-dk.md` — leia antes do primeiro plano: um playtest planejado com dados reais do projeto.
- `templates/plano-de-playtest.md` — use para todo plano.
- `templates/relatorio-de-playtest.md` — use para todo relatório.
- `checklists/validacao.md` — confira antes de entregar.

## Fontes

- `Documentation/Research/Competitivo/05_engenharia_multijogador_competitivo.md` (§1 item 14, §2(g), §3, §4, §5; bibliografia [16][17][18][21][22][30][60][61][62][64][65]).
- `Documentation/Research/Competitivo/03_arenas_rankings_temporadas_balanceamento.md` (§4.3 amostra, §4.4 armadilhas; [70]).
- `Documentation/Reports/2026-12-09_biblioteca_skills/AUDITORIA_SISTEMAS_COMPETITIVOS.md` (F, H); `Documentation/PROJECT_STATUS.md` §6 (P-09, P-11, P-16).
- Skill `testes-automatizados`; decisões #48, #102, #103, #105, #106, #109.

## Histórico

| Data | O que mudou | Por quê |
|---|---|---|
| 2026-12-09 | Criação (v1.0) | Missão da biblioteca de skills; teste de carga e simulador estão entre as lacunas (auditoria G) |
| 2026-12-09 | v1.1: frase atribuída ao R05 [61] parafraseada, sem aspas, com a ressalva de PDF não lido; linhas de `Client/Scripts/Game.cs` corrigidas (`:55,62`); ressalva de P-01 na recarga; marcas `(trecho)` e `(C)` nas fontes; item do filtro de design na checklist | Revisão do `qa-security-engineer` de 2026-12-09 (M7, L1, L7) |
| 2026-12-09 | Versão 1.2: Citações `arquivo:linha` deslocadas pelo código das #189 a #191 (sem commit) corrigidas pela comparação linha a linha com o último commit; nenhum texto mudou | Decisão #191 (aplicada, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
| 2026-12-09 | Versão 1.3: Citações `arquivo:linha` recalculadas a partir do último commit (comparação linha a linha, sem deslocar duas vezes), cobrindo o código das #189 a #192 sem commit; nenhum texto mudou | Decisão #192 (aplicada, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
| 2026-12-09 | Versão 1.4: Citações `arquivo:linha` recalculadas a partir do último commit, cobrindo o código das #193 a #196 sem commit (duas armas, habilidades no clique, lojas); as que caíram em linha mudada foram conferidas à mão; nenhum texto mudou | Decisões #193 a #197 (aplicadas, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
| 2026-12-09 | Versão 1.5: Citações `arquivo:linha` recalculadas a partir do último commit (`5808e45`), cobrindo o código da #198 e da #199 sem commit (`SkillService.cs`, `ClassicSkills.cs`, `Game.Skills.cs`); nenhum texto mudou | Decisões #198 e #199 (aplicadas, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
