---
name: telemetry-analytics
description: Preparar a decisão sobre o que o servidor do MU Classic Evolution registra e como ler - evento estruturado × log × métrica, catálogo mínimo de eventos que as outras skills pedem (abate, dano por habilidade, sessão, Zen, item, aprimoramento, evento), métricas do servidor (tick, p95/p99, coletor), amostragem, tamanho de amostra, privacidade e custo no caminho do golpe. Use antes de registrar qualquer dado ou de concluir algo a partir dele.
user-invocable: false
---

# telemetry-analytics — o que registrar e como ler

## Identificação

| Campo | Valor |
|---|---|
| Nome | `telemetry-analytics` |
| O que é | Método para escolher eventos e métricas, escrever a ficha de cada um, apontar onde nascem no código e ler os números sem concluir demais; não desenha a solução nem escolhe ferramenta |
| Agentes responsáveis | `software-architect` (onde e como registrar, custo), `backend-multiplayer-engineer` (pontos do código), `qa-security-engineer` (custo no caminho quente, privacidade), `documentation-research-specialist` (ponto jurídico a levar ao especialista) |
| Última revisão | 2026-12-09 |
| Versão | 1.4 |

## Finalidade

Quase toda skill de design termina em "medir depois" (TTK, taxa de vitória, inflação, retenção, posse do castelo), e o projeto não mede nada: só escreve texto no console. Sem dado, nenhuma proposta pode ser avaliada depois da entrega (passo 16 da metodologia, diretriz do Diretor de 2026-12-09, oficialização pendente). Esta skill junta o que as outras pedem, ensina a transformar cada pedido numa ficha de evento verificável e a ler o resultado com honestidade. A escolha da ferramenta e do armazenamento é do arquiteto; dependência nova e dado pessoal vão ao Diretor.

## Use quando / Não use quando

Use quando:
- uma skill ou proposta disser "medir", "métrica", "registrar", "painel";
- for acrescentar ou mudar um `ILogger` em regra de jogo, ou um contador de desempenho;
- for ler números de playtest, de teste de carga ou de produção e tirar conclusão;
- for guardar algo que identifique jogador (IP, conta, máquina).

Não use quando (vá para):
- definir o que é uma métrica de design e que valor seria bom → a skill do tema (`pvp-balancing`, `mmorpg-economy`, `player-retention`, `castle-siege`…);
- montar o plano de playtest ou o teste de carga → `pvp-playtesting`, `multiplayer-netcode-performance`;
- detecção de trapaça a partir dos registros → `server-authority-anticheat`;
- livro-razão de itens e transação → `database-persistence`;
- uso do registro num incidente ou punição → `live-operations`;
- parecer jurídico → não existe aqui: "levar a especialista".

## Estado no projeto

Conferido em 2026-12-09 (`H/` = `Server/src/MuClassicEvolution.Server.Host/`, `N/` = `Server/src/MuClassicEvolution.Server.Network/`, `P/` = `Server/src/MuClassicEvolution.Server.Persistence/`).

**Não existe:** métrica, contador, histograma, evento estruturado gravado, painel, armazenamento de telemetria. Busca por `System.Diagnostics.Metrics`, `Meter`, `OpenTelemetry`, `ActivitySource`, `EventCounter` e `Stopwatch` em `Server/src`, `Client/Scripts` e nos `.csproj`: nenhum resultado. Nenhuma decisão trata de telemetria (auditoria G).

**Existe e serve de ponto de partida:**

| Peça | Onde | Limite |
|---|---|---|
| `ILogger` com mensagem de modelo (campos nomeados), destino padrão do .NET (console) | `H/appsettings.json:2-8` (nível padrão `Information`, `:4`); 35 chamadas em `Server/src`, 13 delas em `N/GameTcpListener.cs` (contadas em 2026-12-09; a auditoria F diz 24) | Não é consultável; some com a janela; sem identificador estável (usa nome do personagem) |
| Abate em PvP | `H/WorldPvpService.cs:168` | Só atacante, vítima e "conta PK"; sem habilidade, mapa, nível, dano |
| Troca e compra na loja pessoal | `H/TradeService.cs:234`; `H/PersonalStoreService.cs:164` | A troca registra quantos itens, não quais (`live-operations`) |
| Início e fim de evento, selo do cerco | `H/BloodCastleService.cs:127,308`; `H/ChaosCastleService.cs:249`; `H/DevilSquareService.cs:187`; `H/CastleSiegeService.cs:223,275,322`; `H/InvasionService.cs:69` | Sem participantes nem prêmio por pessoa |
| **Endereço IP** em 12 registros, 11 deles ligados no nível padrão: conexão (`N/GameTcpListener.cs:85,115,173`; erro e versão errada `:108,137`), **login com o nome de usuário** (`:830`), criação de conta (`:851`) e de personagem (`:876`), entrada no mundo com o nome do personagem (`:783`), **cada ataque a monstro** (`:691`) e **cada habilidade** (`:714`); `:164`, por pacote, é `Debug` | O log **liga IP a usuário e a personagem**: dado pessoal em texto, sem prazo de guarda (ver Riscos, levar a especialista). E já há um registro de texto por golpe no caminho quente, custo a medir |
| Último login sobrescreve o anterior | `H/LoginService.cs:28` | D1/D7/D30 não podem ser reconstruídos depois (`player-retention`) |
| Aprimoramento: o resultado (subiu ou zerou) é calculado e descartado | `P/InventoryRules.cs:345`; descarte em `H/ItemService.cs:171` (`_`) | Hoje nem o log sabe se deu certo |

Divergências: nenhuma da seção H toca telemetria. Espera decisão do Diretor: **dependência nova** (OpenTelemetry, banco de séries, serviço externo) é A; **guardar dado pessoal** (IP, identificador de máquina) e por quanto tempo é A com parecer de especialista; registrar eventos de jogo em formato estruturado sem dependência nova e sem dado pessoal é B.

## Fundamentos

- **Log, evento estruturado e métrica** são coisas diferentes (pesquisa 05 §2(f), [51]): log é texto para pessoa; evento tem campos fixos para consulta (quem, onde, quando, o quê); métrica é número agregado no tempo. Etiqueta de métrica com identificador de jogador explode a cardinalidade: isso é evento, não métrica.
- **Percentil, não média**, para tempo (05 [51]); a pausa do coletor de lixo já vem do runtime (`dotnet.gc.pause.time`, 05 [50]).
- **Cada evento responde a uma pergunta escrita** de alguma skill. Evento sem pergunta não entra.
- **Leitura honesta**: n pequeno não sustenta conclusão; mostrar intervalo e n sempre (`references/fundamentos.md` §4).
- **Privacidade**: registrar o mínimo; IP e identificador de máquina são dado pessoal (05 [59], grau B); a guarda obrigatória do Marco Civil e a minimização da LGPD precisam de especialista (05 §2(f), [58]).
- Catálogo e conceitos completos: `references/fundamentos.md`.

## Procedimento

1. **Juntar as perguntas**: de onde vem o pedido (skill, decisão, relatório)? Escrever a pergunta em uma frase e a decisão que ela vai informar. Produz: lista "pergunta → skill que pede".
2. **Classificar** cada pergunta em evento estruturado, métrica de servidor ou dado que já está no banco. Produz: a coluna "tipo".
3. **Escrever a ficha** de cada evento com `templates/ficha-evento-telemetria.md`: nome, quando dispara, campos, quem lê, que pergunta responde, volume estimado, dado pessoal.
4. **Achar o ponto exato no código** onde o evento nasce (arquivo:linha, depois da gravação, nunca antes). Produz: arquivo:linha conferido e o que falta para ter cada campo.
5. **Custo e amostragem**: quantas vezes por segundo, no caminho do golpe ou não, se é evento de valor (guarda tudo) ou de alta frequência (amostra). Produz: estimativa por símbolo e plano de medição.
6. **Privacidade e retenção**: que campo identifica pessoa, prazo de guarda proposto como pergunta, o que vai ao especialista. Produz: lista "levar a especialista".
7. **Plano de leitura**: como cada pergunta será respondida (agregação, coorte, n mínimo, intervalo) e o que **não** dá para concluir. Produz: tabela de leitura.
8. **Encaminhar**: ferramenta e armazenamento → `software-architect`; dependência ou dado pessoal → `decisao-estrategica`; implementação → `implementar-funcionalidade`.

## Como analisar

- **A pergunta é decidível com esse dado?** Ex.: "a classe X é forte demais" precisa de vitórias por par de classes, por faixa de equipamento, com n por célula (`pvp-balancing`, R03 §6), não de abates totais.
- **O campo existe no ponto do código?** Se não, quem calcula e a que custo (ex.: nome da habilidade existe no golpe, o nível de aprimoramento da arma precisa de consulta).
- **Identificador estável**: id do personagem e da conta, não o nome (o nome pode mudar e não identifica conta).
- **Volume**: eventos por jogador por minuto × jogadores; o que isso custa por dia.
- **Confusão**: o que mais explica o número (horário, população, evento ativo, um jogador só).
- **n e intervalo**: quantas observações por célula antes de ler; a maioria das perguntas de balanceamento não terá n no começo, e isso deve ser dito.

## Boas práticas e erros comuns

| Erro | Por que acontece | O que fazer |
|---|---|---|
| Registrar tudo "para depois" | Parece barato | Ficha com pergunta; sem pergunta não entra |
| Concluir "classe X vence 60%" com 30 lutas | Número redondo convence | Intervalo de 95% ≈ ±18 pontos com n=30; dizer "inconclusivo" |
| Usar nome do personagem como chave | É o que o log tem | Id do personagem e da conta |
| Pôr id de jogador como etiqueta de métrica | Facilidade | Evento estruturado; métrica só com etiquetas de poucos valores (05 [51]) |
| Medir tempo pela média | Hábito | p50, p95, p99 e máximo (05 [51]) |
| Registrar antes de gravar no banco | Ponto fácil | Depois do `SaveChangesAsync`, senão registra o que não aconteceu |
| Guardar IP "porque o log já guarda" | Já está lá (`N/GameTcpListener.cs:85,714,737,881` e outros, ver Estado no projeto) | Levar prazo e finalidade ao especialista; não ampliar sem decisão |
| Escolher OpenTelemetry ou outro serviço nesta skill | Parece técnico | É do arquiteto; dependência nova é A |

## Riscos

| Risco | Sinal que antecipa |
|---|---|
| Decisão de balanceamento tomada com n pequeno | Relatório sem n nem intervalo |
| Custo no caminho do golpe derruba o tick | p99 do laço sobe depois de ligar o registro (`multiplayer-netcode-performance`) |
| Dado pessoal guardado sem base nem prazo | IP em arquivo de log sem rotação; testadores não avisados (05 pergunta 24) |
| Registro que mente (antes da gravação, ou de passo que falhou) | Contagem de eventos ≠ variação no banco (05 pergunta 20) |
| Telemetria vira arma de ranking ou de punição sem revisão | Punição baseada só em contagem (`live-operations`) |
| Comercial: proposta aprovada nunca é avaliada | Item "medir depois" sem ficha |

## Qualidade, aceitação e métricas

Pronta quando: cada evento tem ficha completa com a pergunta e a skill que pede; o ponto do código está com arquivo:linha conferido; volume, custo e amostragem estão estimados ou com símbolo; dados pessoais listados e levados a especialista; o plano de leitura diz n mínimo e o que não se conclui; nenhuma ferramenta escolhida. Métricas da própria telemetria: eventos por segundo por tipo; tempo gasto registrando por golpe (p99); perda de eventos (contagem × banco); tamanho por dia.

## Arquivos de apoio

- `references/fundamentos.md` — leia ao montar o catálogo: conceitos, catálogo mínimo com a skill que pede cada item, métricas do servidor, amostragem e tamanho de amostra, privacidade, custo, referências de mercado.
- `templates/ficha-evento-telemetria.md` — use para cada evento ou métrica proposta.
- `examples/fichas-abate-pvp-e-aprimoramento.md` — leia antes da primeira ficha: dois eventos com o ponto do código e as perguntas que respondem.
- `checklists/validacao.md` — confira antes de entregar.

## Fontes

- `Documentation/Research/Competitivo/05_engenharia_multijogador_competitivo.md` §1 item 13, §2(f), §4 (padrão "Medir por subsistema e por percentil", antipadrão de cardinalidade), §5.1 perguntas 1, 5, 20, 23-24, §5.2 perguntas 25, 28, 37, §5.3; [17][23][29][30][50][51][52][58][59][63].
- Perguntas e métricas: pesquisa 01 §5, pesquisa 02 §5, pesquisa 03 §6, pesquisa 04 §3c e "Métricas a observar desde o primeiro dia".
- Auditoria de 2026-12-09 (F "Telemetria", G); skills citadas no catálogo de `references/fundamentos.md` §2.

## Histórico

| Data | O que mudou | Por quê |
|---|---|---|
| 2026-12-09 | Criação (v1.0) | Missão da biblioteca de skills; o projeto não tem telemetria |
| 2026-12-09 | v1.1: chance da máquina +10 → +11 corrigida para 55% no exemplo; IP no log listado nos 12 pontos (liga IP a usuário e personagem, um registro por golpe); 35 chamadas de log, não 24; catálogo cita a seção das outras skills, não a linha; marcas `(trecho)` e `(C)` nas fontes | Revisão do `qa-security-engineer` de 2026-12-09 (G1, M6, L2, L14) |
| 2026-12-09 | Versão 1.2: Citações `arquivo:linha` deslocadas pelo código das #189 a #191 (sem commit) corrigidas pela comparação linha a linha com o último commit; nenhum texto mudou | Decisão #191 (aplicada, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
| 2026-12-09 | Versão 1.3: Citações `arquivo:linha` recalculadas a partir do último commit (comparação linha a linha, sem deslocar duas vezes), cobrindo o código das #189 a #192 sem commit; nenhum texto mudou | Decisão #192 (aplicada, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
| 2026-12-09 | Versão 1.4: Citações `arquivo:linha` recalculadas a partir do último commit, cobrindo o código das #193 a #196 sem commit (duas armas, habilidades no clique, lojas); as que caíram em linha mudada foram conferidas à mão; nenhum texto mudou | Decisões #193 a #197 (aplicadas, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
