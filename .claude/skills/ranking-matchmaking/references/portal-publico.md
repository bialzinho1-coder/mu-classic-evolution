# Portal público de placares — o que o servidor precisa e o que não expor

> Referência da skill `ranking-matchmaking`. **Não desenha o site** (telas, tecnologia, hospedagem, marca): isso é decisão própria do Diretor, de categoria A (arquitetura e escopo). Aqui está o que um site de rankings exigiria do servidor do jogo e os riscos de expor dados. Portal e site **não existem** e não estão aprovados (auditoria G).

## 1. O que existe hoje para alimentar um portal

- O servidor fala só o protocolo TCP próprio do jogo; não há nenhuma interface web (busca por `MapGet`, `WebApplication`, `AddControllers` em `Server/src` sem resultado em 2026-12-09).
- O banco tem 10 conjuntos: contas, personagens, itens, baú, guildas, castelo, amizades, cartas, inscrições do cerco, hostilidades (`Server/src/MuClassicEvolution.Server.Persistence/MuDbContext.cs:11-32`).
- Dados de placar **persistentes** hoje: nível e classe do personagem; guilda; dono do castelo; `PkLevel` e `PkKills` (este zera quando o PK expira, `PkRules.cs:61-71`). `Guild.Score` existe e nunca é escrito (H-7).
- Dados de placar **só em memória** (somem ao reiniciar): placar da guerra de guildas, do Chaos Castle e do Devil Square (`GuildWarService.cs:31`; `ChaosCastleService.cs:21`; `DevilSquareService.cs:158`).
- Telemetria: só `ILogger` (auditoria F). Não há evento estruturado de abate, vitória ou partida.

## 2. O que um portal de rankings pediria ao servidor

| Necessidade | Por quê | Pré-condição |
|---|---|---|
| Fonte de verdade persistente para cada placar mostrado | Placar em memória some no reinício | Decidir o que persiste; gravar de forma atômica (**P-02**) |
| Registro de eventos competitivos (abate, vitória, colocação) com hora, participantes e contexto | Ranking honesto e auditável; detectar abuso | `telemetry-analytics`; prova para punição (`live-operations`) |
| Uma via de leitura separada do servidor do jogo (cópia, exportação periódica ou serviço só de leitura) | O site não pode pesar no laço do mundo nem abrir porta de escrita | Decisão de arquitetura (`software-architect`, `multiplayer-netcode-performance`) |
| Instantâneo com hora ("placar de 12h00") | Evitar placar inconsistente no meio de uma gravação | Mesmo da linha anterior |
| Sessão única e identidade estável | Um nome no placar = uma pessoa e um personagem | **P-01** |
| Movimento e ação validados por tempo | Quem trapaceia não sobe no placar | **P-11**, P-10 (limite de taxa) |
| Regras de nome e denúncia | O placar mostra nomes publicamente | Política de nomes (`live-operations`) |

## 3. Riscos de expor dados

| Dado | Risco | Recomendação de análise (não é decisão) |
|---|---|---|
| Conta, e-mail, endereço de rede, máquina | Roubo de conta, assédio; dado pessoal | Nunca expor; revisão especializada de proteção de dados (LGPD) antes de qualquer portal |
| Online agora, mapa e posição | Caça fora do jogo ("está sozinho em Devias agora") | Não expor em tempo real; atraso ou agregado |
| Equipamento detalhado (+15, opções) | Alvo para PK; inveja que vira assédio; mapa de riqueza para robôs | Mostrar só se o Diretor decidir; preferir agregado |
| Horário de atividade de um personagem | Padrão de jogo explorável; compartilhamento de conta exposto | Agregado por período, não por hora |
| Histórico de abates por vítima | Humilhação de iniciante; incentivo a caçar o mesmo alvo | Contar sem listar vítimas, ou com valor decrescente por alvo |
| Placar de guerra entre guildas | Rivalidade é desejada (diretriz), mas vira assédio fora do jogo | Moderação e regra de conduta (`live-operations`) |
| Dados de quem pediu exclusão | Obrigação legal possível | Revisão especializada; opção de sair do placar |

**Propriedade intelectual:** o portal mostra nomes, classes e itens do jogo; nomes e imagens derivados do MU Online exigem cuidado (`ip-independence`). Imagens do jogo da Webzen nunca entram (CLAUDE.md).

## 4. Referência de mercado útil

- **Ranking feito pela comunidade a partir de registro oficial:** o zKillboard da EVE só aceita registros vindos da API oficial ou enviados pelos jogadores, com placares semanais, recentes e históricos (R03 [56], grau B). Mostra que um placar público pode nascer de um registro oficial bem definido, sem que o desenvolvedor faça o site.
- **Rankings sazonais públicos de outro jogo:** Metin2 publica rankings da torre e de chefe de mundo (R03 [57], grau A).
- Não há, no levantamento, fonte sobre incidentes causados por portal de placar; os riscos da seção 3 são **Hipótese** de análise.

## 5. Perguntas para o dossiê

1. Qual placar o portal mostraria, e ele já existe no jogo (aprovado e implementado)?
2. Quais dados por personagem aparecem, com que atraso e com que agregação?
3. P-01, P-02, P-10 e P-11 estão resolvidos?
4. Quem opera, modera e corrige o placar (punição de manipulação aparece no portal)?
5. Há revisão especializada de dados pessoais e de propriedade intelectual marcada?
