---
name: castle-siege
description: Analisar o Castle Siege do MU Classic Evolution (calendário, seleção das 3 guildas, fases, selo, dono, taxa, cofre, Lord Mix) e avaliar qualquer proposta de mudança nele, medindo vantagem da defesa, rotação de donos, conluio nas vagas, número e lag. Use antes de mexer no cerco, ao revisar uma ideia sobre ele ou ao montar um teste ou métrica do cerco.
user-invocable: false
---

# Castle Siege — análise e avaliação de mudanças

## Identificação

| Campo | Valor |
|---|---|
| Nome | `castle-siege` |
| O que é | Como ler o cerco que existe e como julgar uma proposta para ele, sem decidir pelo Diretor |
| Agentes responsáveis | `mu-game-designer` (regra), `backend-multiplayer-engineer` (código), `qa-security-engineer` (teste e abuso), `software-architect` (estado e reinício) |
| Última revisão | 2026-12-09 |
| Versão | 1.3 |

## Finalidade

O cerco é o topo da pirâmide competitiva ("conquistas de castelos" está na diretriz do Diretor de 2026-12-09, oficialização pendente). Ele já existe e está aprovado (#103, #104). O risco não é "faltar cerco", é mudá-lo sem medir: dar mais vantagem a quem já ganha, abrir brecha de conluio nas 3 vagas ou criar regra que o servidor não sustenta com muitos jogadores. Esta skill ensina a analisar o cerco real e a transformar uma ideia em perguntas e medidas para o Diretor.

## Use quando / Não use quando

Use quando:
- alguém propõe mudar inscrição, seleção, fases, condição de vitória, benefícios do dono ou imposto;
- for preciso explicar por que a mesma aliança segura o castelo, ou desenhar a coleta de dados do cerco;
- for revisar código ou teste de `CastleSiegeRules`/`CastleSiegeService`.

Não use quando (vá para):
- aliança, guerra de guildas, hostilidade, pontuação de guilda, território além do castelo → `guild-territorial-warfare`;
- relógio, fuso, o que acontece se o servidor reiniciar no meio → `event-scheduling` (aqui só o efeito no jogo);
- portão e muralha que o servidor não confere, velocidade, robôs → `server-authority-anticheat`;
- 200 jogadores no Vale de Loren, consulta a 0,2 s, carga → `multiplayer-netcode-performance`;
- TTK, dano em massa, quem vence 1x1 → `pvp-balancing`; o imposto como torneira/sumidouro → `mmorpg-economy`;
- filtro das dez perguntas e ficha de proposta → `mmorpg-game-design`; levar ao Diretor → `decisao-estrategica`.

## Estado no projeto

Aprovado: **#103** (cerco como no original, substitui o cerco abstrato da #33) e **#104** (dono, taxa, cofre, Lord Mix). A #19 (pontuação de guilda e inscrição de até 4 alianças em janela de 48 h) continua no registro, mas a inscrição foi substituída pela #103.

Implementado (conferido em 2026-12-09; `Persistence/` = `Server/src/MuClassicEvolution.Server.Persistence/`, `Host/` = `Server/src/MuClassicEvolution.Server.Host/`):

| Peça | Onde |
|---|---|
| Fases da semana (inscrição dom–seg, marcas ter, contagem, anúncio qui 12h, batalha sáb 21h–23h), **hora local do servidor** | `Persistence/CastleSiegeRules.cs:7-15, 70-98`; relógio `Host/CastleSiegeService.cs:40` |
| Requisitos: mestre nível 200, 20 membros, 3 guildas escolhidas | `CastleSiegeRules.cs:59-61`; checagem `CastleSiegeService.cs:422-440` |
| Pontos da seleção `marcas×5 + membros + nível do mestre/4`; empate por nome | `CastleSiegeRules.cs:65`; `CastleSiegeService.cs:174-187` |
| Marca do Lorde cai de qualquer monstro a 0,2% (taxa própria) | `CastleSiegeRules.cs:41`; `Persistence/ItemCatalog.cs:382` |
| Seleção: pega as 3 primeiras **antes** de tirar quem é da aliança dona | `CastleSiegeService.cs:203-209` |
| 3 portões (500 mil HP), 4 estátuas (400 mil), só atacante bate | `CastleSiegeRules.cs:126-138`; `CastleSiegeService.cs:91-92` |
| Selo: mestre no pedestal 30 s + 2 aliados nos interruptores; quem sela vira defensor | `CastleSiegeRules.cs:62,155-164`; `CastleSiegeService.cs:246-293` |
| Lados: inimigos lutam sem PK e sem penalidade; aliados não se atacam; neutros seguem o PvP comum | `CastleSiegeService.cs:74-89`; `WorldPvpService.cs:45,91,152-153` |
| Dono gravado só no fim do cerco | `CastleSiegeService.cs:298-307` |
| Taxa 0–3% em lojas e máquina do Caos, zero durante o cerco; cofre; saque de até 50 milhões por vez (sem limite de vezes); Lord Mix diário de 3 joias | `CastleSiegeRules.cs:48-56`; `Castle.cs:13-21`; `CastleSiegeService.cs:328-379` |
| Mudar de aliança bloqueado só durante a batalha | `GuildWorldService.cs:58,168,201` |
| Testes: 8 métodos em `CastleSiegeTests` (regras, não o serviço) | `Server/tests/MuClassicEvolution.Server.Gameplay.Tests/CastleSiegeTests.cs` |

Divergências conhecidas (auditoria, seção H; a correção espera o Diretor, não "conserte" aqui):
- **H-6**: `GDD.md:120` e `RESET_AND_EVENTS.md:21` descrevem inscrição em janela de 48 h e até 4 alianças; o código faz dom–seg e 3 guildas por pontos (#103). Vale o código.
- **H-12**: o servidor não confere muralha nem portão para jogador (`WorldService.cs:65-79` só mede distância); o portão barra só no cliente.
- **H-7**: `Guild.Score` (#19, +100/+50/+10) nunca é escrito; o cerco não dá pontuação.

Lido no código, não testado (levar como pergunta): o estado da batalha fica em memória (`CastleSiegeService.cs:28-37`); se o servidor reinicia no sábado entre 21h e 23h, a batalha recomeça do dono gravado e com as estruturas inteiras (`:131-143, 198-211`); se volta depois das 23h, o fim não roda e o dono anterior continua.

Não existe: segundo castelo, fortaleza, posto avançado, cerco por horário escolhido, teto de jogadores por lado, recompensa para quem perde, mestre da aliança (#111), registro de métricas do cerco (só `ILogger`).

Espera decisão do Diretor: qualquer mudança nas regras acima é **categoria A** (`decisao-estrategica`); manter "como no original" é B.

## Fundamentos

- **Funil de vagas**: 3 vagas por pontos fazem da inscrição um recurso disputável e manipulável (caso MU 2015, pesquisa 01 [2]).
- **Vantagem estrutural da defesa**: a defesa vence sem agir se ninguém selar até 23h. Medir pela taxa de vitória do defensor e pela duração da posse, não por impressão (New World mediu 80% e mirou ~60%, pesquisa 01 [46]).
- **Benefício que realimenta**: o Lord Mix (joias de aprimoramento) e o saque do cofre viram poder de combate na semana seguinte (antipadrão A4 da pesquisa 01).
- **Número e lag**: o cerco é o momento de mais jogadores num mapa; o modelo de rede consulta a cada 0,2 s (auditoria F). Regra que depende de reação fina (30 s de selo, interruptores) sofre primeiro.
- Definições operacionais e como medir: `references/fundamentos.md`.

## Procedimento

1. **Ler o estado real**: abrir os arquivos da tabela acima e as linhas `| 103 |` e `| 104 |` de `DECISIONS.md`. Produzir: lista do que a proposta toca, com arquivo:linha.
2. **Montar o diagrama de estados** do cerco (fases, lados, troca de dono, fim) com base em `CastleSiegeRules.PhaseAt` e `BattleStepAsync`. Produzir: diagrama curto no documento de análise.
3. **Levantar incentivos de cada lado** (dono, 3 selecionados, 4º colocado, neutro, guilda pequena): o que cada um ganha agindo e não agindo. Produzir: tabela de incentivos.
4. **Medir ou estimar** com `templates/ficha-analise-cerco.md`: vantagem da defesa, participação, posse, conluio, número, lag. Número que o código não tem vira símbolo e "depende de medida".
5. **Comparar com o mercado** pela pesquisa 01 (padrões P1–P10, antipadrões A1–A8), citando o número da bibliografia.
6. **Passar no filtro** das dez perguntas (`mmorpg-game-design`) e no impacto em economia (`mmorpg-economy`) e balanceamento (`pvp-balancing`).
7. **Conferir antes de mexer**: testes existentes, o que não tem teste (serviço, reinício), o que muda no protocolo. Produzir: lista de testes a escrever (`testes-automatizados`).
8. **Fechar com perguntas e medidas para o Diretor**, nunca com regra. Se for A, seguir `decisao-estrategica`.

## Como analisar

- **Vantagem da defesa**: o atacante precisa de 1 portão + 4 estátuas (2,1 milhões de HP só para atacantes) e de 3 pessoas vivas no lugar certo por 30 s; a defesa precisa só impedir isso até 23h. Pergunte: em quantos minutos, com N atacantes de poder P, o escudo cai? Quantas tentativas de selo por cerco? Quantas foram interrompidas?
- **Participação**: guildas inscritas por semana, guildas distintas nas 3 vagas por mês, jogadores por lado por minuto, neutros no mapa.
- **Posse**: semanas seguidas do mesmo dono (distribuição, não média); semanas sem atacante.
- **Conluio nas vagas**: guildas amigas ocupando o top 3 e não atacando; selecionada que entra na aliança dona entre quinta e sábado (a vaga se perde, `CastleSiegeService.cs:203-209`); marcas compradas ou doadas (a marca é item comum; não achei restrição de troca no código).
- **Número**: razão atacante/defensor por minuto; atacantes de guildas diferentes também lutam entre si (cada guilda sem aliança é um lado).
- **Lag e reinício**: latência por ação no pico; o que se perde se o processo cair (estado em memória).
- **Proposta**: para cada mudança, quem ganha, quem perde, o que a guilda pequena ganha, que métrica mostraria que deu errado e em quanto tempo.

## Boas práticas e erros comuns

| Erro | Por que acontece | O que fazer |
|---|---|---|
| Citar o GDD sobre a inscrição | O GDD ainda descreve a #19 | Citar `CastleSiegeRules.cs` e a #103; registrar H-6 |
| Dizer "o portão segura o ataque" | O cliente mostra a barreira | Lembrar H-12: o servidor não confere; ver `server-authority-anticheat` |
| Propor "limitar aliança" como solução óbvia | Parece neutro | Ver A8 (Albion abandonou teto em 6 dias, pesquisa 01 [13][14]); levar como pergunta |
| Achar que mais portões dividem a defesa | Intuição | Ver A5 (Lineage Classic, pesquisa 01 [9]): favoreceu os maiores |
| Medir só vitórias | É o dado mais fácil | Medir também posse, inscritos e retenção de quem perde |
| Dar número novo de HP, taxa ou vaga | Pressa | Usar símbolo; valor é do Diretor depois de medida |

## Riscos

| Risco | Sinal que antecipa |
|---|---|
| Monopólio (mesma aliança semanas seguidas) | Inscritos caindo semana a semana; 4º colocado constante |
| Conluio nas vagas | Selecionadas sem nenhum dano em estrutura; troca de aliança na quinta/sexta |
| Inflação de joias pelo Lord Mix | Preço de joia caindo na loja pessoal (`mmorpg-economy`) |
| Atravessar a muralha (H-12) | Atacante dentro do pátio com os 3 portões de pé |
| Perda do cerco por reinício | Log de início de batalha duas vezes no mesmo sábado |
| Servidor sem resposta no pico | Latência de ação subindo com jogadores no mapa 30 |
| Comercial: o cerco vira "dos mesmos de sempre" e o servidor perde as guildas médias | Retenção de perdedores em 1, 2 e 4 semanas (`player-retention`) |

## Qualidade, aceitação e métricas

Uma análise está pronta quando: cita arquivo:linha conferido; separa aprovado, implementado, divergente e não existente; mede ou deixa símbolo; traz incentivos de todos os lados; termina em perguntas e medidas. Métricas a pedir à `telemetry-analytics` (a pesquisa 01 seção 5 é a fonte): donos por semana, inscritos por ciclo, pontos e marcas por guilda, jogadores por lado por minuto, tempo até cair o 1º portão e o escudo, selos tentados e interrompidos, vitórias de ataque e defesa, renda do cofre e saques, Lord Mix feitos, latência no pico, retenção dos perdedores.

## Arquivos de apoio

- `references/fundamentos.md` — leia ao montar a análise: conceitos com medida, referências de mercado, padrões e antipadrões.
- `examples/calendario-e-selecao-contra-conluio.md` — leia antes da primeira análise: o calendário e a seleção reais contra o risco de conluio.
- `templates/ficha-analise-cerco.md` — use para entregar a análise de uma proposta.
- `checklists/validacao.md` — confira antes de entregar.

## Fontes

- `Documentation/Research/Competitivo/01_cercos_territorio_guildas.md` (seções 2, 3.1, 4, 5; bibliografia [1][2][9][13][14][19][21][30][38][39][46][47]).
- `Documentation/Research/Competitivo/04_economia_monetizacao_retencao_operacao.md` (imposto repassado é transferência, linha da tabela de conceitos; [1][79]).
- `Documentation/Reports/2026-12-09_biblioteca_skills/AUDITORIA_SISTEMAS_COMPETITIVOS.md` (B, F, H).
- `DECISIONS.md` #19, #33, #103, #104, #111.

## Histórico

| Data | Mudança | Motivo |
|---|---|---|
| 2026-12-09 | Versão 1.0 | Biblioteca de skills competitivas (missão do Diretor de 2026-12-09) |
| 2026-12-09 | Versão 1.1: Legenda (trecho)/(C) em `references/fundamentos.md` (nenhuma citação do relatório 01 usada aqui é de trecho ou C); ficha como anexo | Revisão do `project-critic` de 2026-12-09 (`Documentation/Reports/2026-12-09_biblioteca_skills/CRITICA_BIBLIOTECA.md`) |
| 2026-12-09 | Versão 1.2: Citações `arquivo:linha` deslocadas pelo código das #189 a #191 (sem commit) corrigidas pela comparação linha a linha com o último commit; nenhum texto mudou | Decisão #191 (aplicada, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
| 2026-12-09 | Versão 1.3: Citações `arquivo:linha` recalculadas a partir do último commit, cobrindo o código das #193 a #196 sem commit (duas armas, habilidades no clique, lojas); as que caíram em linha mudada foram conferidas à mão; nenhum texto mudou | Decisões #193 a #197 (aplicadas, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
