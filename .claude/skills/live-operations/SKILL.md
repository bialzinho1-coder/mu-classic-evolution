---
name: live-operations
description: Preparar e avaliar a operação de um servidor competitivo do MU Classic Evolution - calendário de atualizações e eventos, comunicação, incidentes (exploit, duplicação de item), punição e banimento em ondas, GMs e integridade da equipe, comunidade, wipe, temporada e servidor novo. Use antes de abrir para jogadores de fora, ao planejar uma atualização ou ao responder a um incidente; hoje não há ferramenta de operação.
user-invocable: false
---

# live-operations — operar um servidor competitivo

## Identificação

| Campo | Valor |
|---|---|
| Nome | `live-operations` |
| O que é | Método para planejar a operação do servidor (atualizações, comunicação, incidentes, punição, equipe, comunidade, recomeço) e para medir o que o projeto ainda não tem para operar |
| Agentes responsáveis | `software-architect` (ferramentas, backup, chaves de contenção), `backend-multiplayer-engineer` (comandos e registros no servidor), `qa-security-engineer` (incidente, exploit, revisão), `documentation-research-specialist` (notas e relatórios) |
| Última revisão | 2026-12-09 |
| Versão | 1.3 |

## Finalidade

O Diretor quer "longevidade baseada na competição" e "economia ativa entre jogadores" (diretriz de 2026-12-09, oficialização pendente). Num servidor competitivo, a confiança acaba mais depressa por operação ruim do que por design ruim: duplicação de item não contida (R04 §2d), favorecimento de equipe (R04 §4e), mudança sem aviso (R04 §4a). Esta skill ensina o que a operação precisa fazer, os roteiros que a pesquisa mostra se repetirem, e como medir o que falta no projeto antes de abrir. **O projeto hoje não tem nenhuma ferramenta de operação**; a skill não decide política nenhuma.

## Use quando / Não use quando

**Use quando:** for planejar abrir o servidor para pessoas de fora (mesmo um teste); for publicar uma atualização ou mudar regra que os jogadores sentem; houver suspeita de exploit, duplicação, robô ou trapaça; for preciso punir ou explicar uma punição; se falar de GM, moderador, equipe que joga, conselho de jogadores; uma guilda dominar tudo; se pensar em wipe, temporada, servidor novo ou fusão.

**Não use quando:**
- transação, concorrência, livro-razão de itens, cópia e restauração do banco como engenharia: `database-persistence`;
- validação no servidor e detecção de trapaça: `server-authority-anticheat`; revisão de segurança de um diff: `revisar-seguranca`;
- o que registrar e como ler (eventos, painéis, retenção dos registros): `telemetry-analytics`;
- relógio, fuso e estado dos eventos: `event-scheduling`;
- preço, sumidouro, inflação e venda de moeda: `mmorpg-economy`;
- monetização: `game-monetization`; retenção: `player-retention`;
- regra do cerco e da guilda: `castle-siege`, `guild-territorial-warfare`; regra de PK: `competitive-pvp`;
- registrar decisão ou mudança na documentação: `atualizar-documentacao`.

## Estado no projeto

Conferido em 2026-12-09 (busca em `Server/src` por gm, admin, ban, kick, mute, moderador, backup, pg_dump; leitura dos arquivos abaixo). `P/` = `Server/src/MuClassicEvolution.Server.Persistence/`; `H/` = `Server/src/MuClassicEvolution.Server.Host/`.

**Não existe (e nenhuma decisão trata disso):**
- conta de GM, papel de administrador, comando de moderação, tela de administração; a conta tem só nome, senha, datas, Zen e senha do baú (`P/Account.cs:7-26`). Os únicos "expulsar" são da guilda e da party (`H/GuildService.cs:132`; `H/PartyRegistry.cs:109`);
- banimento, suspensão, silêncio ou bloqueio de conta pelo servidor;
- chave para desligar troca, loja pessoal, baú ou chão sem parar o servidor; modo de manutenção que recuse login;
- comando para o operador anunciar algo (os anúncios em dourado existem, mas só os eventos os disparam: `P/ChatRules.cs:15-16`; #111);
- cópia de segurança do banco: nenhum script no repositório; "cópia de segurança e hospedagem sem definição" (`Documentation/PROJECT_STATUS.md:154`); `Database/` vazia (P-15);
- calendário de atualização, nota de atualização, canal oficial, regra de conduta, política de punição — nenhum documento em `Documentation/` fora das pesquisas trata de GM, moderação ou banimento.

**Existe e serve de ponto de partida:**

| Peça | Onde | Limite |
|---|---|---|
| Comando de teste `/invasao` e atalhos de evento com `MU_EVENTS_DEBUG=1` | `H/ChatService.cs:23-24`; `H/InvasionService.cs:47-50`; `H/BloodCastleService.cs:18`; `P/CastleSiegeRules.cs:136-139` | Vale para **qualquer jogador** quando a variável está ligada; não é ferramenta de operação |
| Bloqueio entre jogadores (`/bloquear`) e anti-spam de 4 mensagens a cada 2 s | `P/ChatRules.cs:32-47`; `H/ChatService.cs:22,27`; #111 | É do jogador, não da equipe |
| Registros com `ILogger` (troca, compra na loja pessoal, abate PvP, início e fim de evento) | `H/TradeService.cs:234-235`; `H/PersonalStoreService.cs:164`; `H/WorldPvpService.cs:168` | Só destino padrão do .NET (`H/appsettings.json:2-8`); a troca registra **quantos** itens, não quais; baú, chão, máquina do Caos, NPC e login não registram nada |
| Identificador único por item | `P/Item.cs:6,43` | É recriado ao passar pelo chão (`H/ItemService.cs:108,129`), pelo baú (`H/VaultService.cs:124`) e na queda do item do PK (`H/WorldPvpService.cs:191-192`): a origem se perde |
| Troca, loja pessoal e guerra de guildas em memória | #95, #96, #98 (auditoria B) | Reiniciar o servidor fecha todas |
| Eventos em horário fixo do código, hora local | auditoria B (`event-scheduling`) | Sem configuração externa |

**Pré-condições abertas que viram incidente:** P-01 (duas sessões da mesma conta), P-02 (nenhuma transação), P-03 (chão cria antes de gravar a remoção), P-06 (mesmo item na vitrine e na troca), P-10 (sem limite de taxa), P-11 (movimento sem tempo) — `Documentation/PROJECT_STATUS.md:235-245`.

**Espera decisão do Diretor:** hospedagem (pendência de `DECISIONS.md`); se a equipe joga no servidor público e com que identificação (R04 §6 pergunta 12); política de punição, de comprador de moeda e de quem reporta exploit (perguntas 10-11); canal formal de jogadores (pergunta 14); que mudanças exigem aviso e com que antecedência (pergunta 15); servidor novo e fusão (pergunta 18). Tudo categoria A, exceto ferramenta interna sem efeito no jogador (B).

## Fundamentos

- **Roteiro de incidente que se repete** (R04 §4b; R05 §2(c)): **conter** (desligar troca, mercado, correio, tesouro de guilda) → **medir** contra um banco anterior → **remover** o ganho e devolver o investido a quem reportou → **punir** quem duplicou e quem lavou → **comunicar** números → **prevenir** e premiar quem reporta. Antipadrões: silêncio por meses (Diablo II), correção que abre outro exploit (New World).
- **Banir em ondas:** detectar já, punir depois, para não ensinar ao autor da trapaça o que foi detectado (R05 [31][32] (trecho)); escada registrar → mitigar → restringir → banir (R05 [33]).
- **Erro de banimento acontece:** a Jagex baniu milhares de inocentes por erro numa atualização (R05 [35] (trecho)); a Blizzard deu 30 dias de compensação a banidos por engano (R03 [16]). Punição precisa de prova, revisão e reversão.
- **Equipe que joga:** os casos documentados de corrupção custaram caro (EVE T20, OSRS Mod Jed, R04 [9][69] (trecho)); a resposta que preservou a confiança foi investigar e **publicar** (R04 [11]).
- **Mudança comunicada e gradual** gera menos revolta (R04 §4a).
- Detalhe, casos e tabelas: `references/fundamentos.md`.

## Procedimento

1. **Classificar o pedido**: atualização, incidente, punição, equipe, comunidade ou recomeço. Produz: o tipo e o modelo a usar.
2. **Ler o estado** acima e dizer o que existe e o que falta para aquele tipo (arquivo:linha conferido de novo se o código mudou). Produz: tabela "precisa / existe / falta".
3. **Atualização**: o que muda para o jogador, quando, com que aviso; nota pelo `templates/nota-de-atualizacao.md`; plano de volta atrás. Mudança de regra passa antes pelo filtro das dez perguntas (`mmorpg-game-design`) e por `decisao-estrategica`.
4. **Incidente**: seguir o roteiro (conter, medir, remover, punir, comunicar, prevenir) e registrar cada passo em `templates/relatorio-de-incidente.md`, dizendo o que não pôde ser cumprido. Ação destrutiva (apagar item, mexer no banco, banir) espera o "sim" do Diretor.
5. **Punição**: prova, gravidade, escada, onda ou imediato, revisão, reversão; nunca punir só pela palavra de outro jogador (risco de denúncia em massa como arma, R04 §4c).
6. **Equipe e comunidade**: identificar o conflito de interesse e o que dá transparência (registro de ação, publicação do resultado).
7. **Recomeço** (wipe, temporada, servidor novo, fusão): tratar como decisão A com as perguntas de `references/fundamentos.md` §7; a proposta passa antes pelo filtro das dez perguntas (`mmorpg-game-design`).
8. **Listar o que falta construir** como pendências técnicas para o Game Director, com dono (`database-persistence`, `telemetry-analytics`, `server-authority-anticheat`).

## Como analisar

- **Para cada passo do roteiro**: que dado ele exige, que ferramenta, quem aciona, quanto tempo leva, o que acontece com os jogadores enquanto isso.
- **Tempo de contenção**: entre o primeiro sinal e o comércio parado. Hoje, o único jeito de parar o comércio é parar o servidor.
- **Rastreabilidade**: dá para dizer de onde veio cada unidade de um item ou de Zen? Hoje não (ID recriado, troca sem ID, nada no baú).
- **Reversibilidade**: dá para desfazer a ação da equipe? Há registro da ação da equipe?
- **Comunicação**: quem fala, por qual canal, com quanto de antecedência, com que números.
- **Integridade**: quem administra também joga? Quem audita quem administra?

## Boas práticas e erros comuns

| Erro | Por que acontece | O que fazer |
|---|---|---|
| Abrir o servidor sem cópia de segurança ensaiada | "Depois a gente vê" | Cópia antes de abrir e restauração testada (`database-persistence`) |
| Usar `MU_EVENTS_DEBUG` como ferramenta de operação | Já funciona | Vale para qualquer jogador; nunca ligar em servidor aberto |
| Corrigir dupe editando o banco à mão sem registro | Não há ferramenta | Registrar cada alteração, com antes e depois; pedir o "sim" do Diretor |
| Banir no primeiro sinal | Pressa | Escada e onda; prova; revisão |
| Silêncio até ter tudo resolvido | Medo de expor | Comunicar o que se sabe e o que se fez, com números (R04 [7]) |
| Equipe jogando sem identificação | Equipe pequena | Pergunta ao Diretor; registro de ações; auditoria publicável |
| Wipe como resposta a dupe | Parece limpo | É decisão de escopo; medir antes se a remoção seletiva resolve |
| Mudar regra competitiva sem aviso | Parece ajuste técnico | Nota com antecedência e motivo |

## Riscos

| Risco | Sinal que antecipa |
|---|---|
| Dupe que se espalha pela troca antes da contenção (técnico) | Item raro aparecendo em vários personagens; Zen subindo sem torneira (`mmorpg-economy`) |
| Perda de dados sem volta (técnico) | Nenhuma cópia; disco do banco sem monitoramento |
| Acusação de favorecimento (comercial) | Membro da equipe em guilda que ganha cerco; ação de GM sem registro |
| Banimento errado em massa (técnico e comercial) | Critério novo sem revisão; reversões crescendo |
| Comunidade contra a equipe (comercial) | Mudanças sem aviso; silêncio diante de incidente |
| Guilda dominante sem contraponto (comercial) | Mesmo dono do castelo por muitos ciclos (`castle-siege`) |
| Reinício que apaga estado de jogo (técnico) | Troca, loja e guerra em memória; evento no meio |

## Qualidade, aceitação e métricas

- **Bom trabalho:** cada passo do roteiro com dado, ferramenta, dono e situação ("cumpre / não cumpre / cumpre com risco"); o que falta listado como pendência com dono; nada destrutivo feito sem o "sim"; comunicação escrita; nenhuma política decidida pela equipe.
- **Pronto quando:** `checklists/validacao.md` todo "sim".
- **Medir depois:** tempo do sinal à contenção; itens e Zen removidos ÷ duplicados; denúncias, banimentos, apelações e revertidos por semana (R04 §6 "Métricas"); incidentes por mês; tempo fora do ar por atualização; retenção depois de incidente (`player-retention`).

## Arquivos de apoio

- `references/fundamentos.md` — leia ao planejar: cadência, comunicação, roteiro de incidente, punição, equipe, comunidade, recomeço, referências de mercado.
- `examples/simulacao-de-duplicacao-com-as-ferramentas-de-hoje.md` — leia antes de abrir o servidor para fora ou ao montar o plano de incidente.
- `templates/relatorio-de-incidente.md` — use em todo incidente, mesmo no teste.
- `templates/nota-de-atualizacao.md` — use em toda mudança que o jogador sente.
- `checklists/validacao.md` — confira antes de entregar.

## Fontes

- `Documentation/Research/Competitivo/04_economia_monetizacao_retencao_operacao.md` (§1 itens 7-8, 13-15; §2d; §2e; §4a-4e; §5; §6 perguntas 7-15, 18; §7 itens 7, 18, 20).
- `Documentation/Research/Competitivo/05_engenharia_multijogador_competitivo.md` (§1 itens 9, 11; §2(c) princípios e política de resposta; §2(d) persistência e item ledger; §5.1 perguntas 17-20; §5.2 perguntas 25-30).
- Auditoria de 2026-12-09 (B, F, G); `Documentation/PROJECT_STATUS.md` §6 (P-01 a P-03, P-06, P-10, P-11, P-15); decisões #95, #96, #98, #111, #115.

## Histórico

| Data | O que mudou | Por quê |
|---|---|---|
| 2026-12-09 | Criação (v1.0) | Missão da biblioteca de skills; nenhuma ferramenta de operação existe |
| 2026-12-09 | Versão 1.1: (trecho)/(C) nas citações de pesquisa e legenda em `references/fundamentos.md`; filtro das dez perguntas no procedimento e na checklist; riscos marcados técnico/comercial; descrição encurtada | Revisão do `project-critic` de 2026-12-09 (`Documentation/Reports/2026-12-09_biblioteca_skills/CRITICA_BIBLIOTECA.md`) |
| 2026-12-09 | Versão 1.2: Citações `arquivo:linha` deslocadas pelo código das #189 a #191 (sem commit) corrigidas pela comparação linha a linha com o último commit; nenhum texto mudou | Decisão #191 (aplicada, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
| 2026-12-09 | Versão 1.3: Citações `arquivo:linha` recalculadas a partir do último commit, cobrindo o código das #193 a #196 sem commit (duas armas, habilidades no clique, lojas); as que caíram em linha mudada foram conferidas à mão; nenhum texto mudou | Decisões #193 a #197 (aplicadas, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
