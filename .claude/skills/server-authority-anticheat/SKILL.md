---
name: server-authority-anticheat
description: Avaliar a autoridade do servidor e a defesa contra trapaça no MU Classic Evolution - catálogo de trapaças de MMORPG contra o que o servidor confere hoje (movimento, alcance, recarga, portão, controle, sessão, taxa), bloqueio duro × detecção estatística, limites do anti-cheat de cliente e a regra de que nenhuma regra mora só no cliente. Use ao criar ou revisar uma mensagem do protocolo, ao investigar trapaça e antes de premiar PvP.
user-invocable: false
---

# server-authority-anticheat — autoridade do servidor e trapaça

## Identificação

| Campo | Valor |
|---|---|
| Nome | `server-authority-anticheat` |
| O que é | O conhecimento por trás da revisão de segurança: que trapaças existem, o que o servidor do projeto confere e em que ele ainda acredita no cliente, e como testar cada furo |
| Agentes responsáveis | `qa-security-engineer` (análise, teste de trapaça), `backend-multiplayer-engineer` (validação nas mensagens), `software-architect` (onde a validação mora, mudanças de autoridade) |
| Última revisão | 2026-12-09 |
| Versão | 1.5 |

## Finalidade

Com PvP como finalidade (diretriz do Diretor de 2026-12-09, oficialização pendente), cada furo de autoridade vira vantagem em luta, em cerco e em ranking. O servidor do projeto é autoritativo no dano, mas ainda acredita no cliente em movimento (tempo, parede, portão, controle) e em alcance de golpe de arma. Esta skill ensina a ver uma mensagem como um atacante a veria, a saber o que já é conferido e o que não é, a escolher entre bloqueio e detecção, e a provar o furo com teste antes de afirmá-lo. O procedimento de revisão está em `revisar-seguranca`; esta skill é o conhecimento que o alimenta.

## Use quando / Não use quando

**Use quando:** for criar ou mudar uma mensagem do protocolo; revisar se uma regra nova está só no cliente; investigar relato de trapaça (velocidade, alcance, golpe rápido, atravessar portão); preparar ranking ou recompensa de PvP; decidir entre bloquear e detectar.

**Não use quando:**
- for executar a revisão de segurança de um diff: `revisar-seguranca` (o roteiro e o formato de relato estão lá);
- for corrida no banco, duplicação de item, transação: `database-persistence`;
- for punição, banimento em ondas, comunicação de incidente: `live-operations`;
- for o que registrar e como montar painel de suspeita: `telemetry-analytics`;
- for capacidade e latência: `multiplayer-netcode-performance`;
- for escrever o teste: `testes-automatizados`; montar playtest de trapaça com pessoas: `pvp-playtesting`.

## Estado no projeto

Conferido no código em 2026-12-09. `H/` = `Server/src/MuClassicEvolution.Server.Host/`; `N/` = `Server/src/MuClassicEvolution.Server.Network/`; `P/` = `Server/src/MuClassicEvolution.Server.Persistence/`; `C/` = `Client/Scripts/`.

**Golpe de área no ar (#198; aplicada, sem commit, aguardando o Diretor ver no jogo):** o servidor decide "no ar" pelos monstros e jogadores que ele mesmo vê na área (`H/SkillService.cs:221-232`), cobra MP e AG uma vez depois de todas as checagens e volta antes de qualquer acerto (`H/SkillService.cs:248`): sem XP, Zen, drop, PK, Combo, desgaste ou flecha. Na zona segura o golpe no ar é recusado antes de cobrar MP e AG ou marcar recarga (#199, decisão do Diretor: "Só fora"; `H/SkillService.cs:230-231`, regra `P/ClassicSkills.cs:115-116`); o servidor mede a cidade pela posição gravada e o cliente pela da tela, e na linha da cidade podem divergir por um instante. O caminho do serviço não tem teste automático (risco: mover o retorno passaria nos testes), e o pedido no ar faz cerca de 5 consultas ao banco antes de a recarga recusar (soma-se à P-10).

**Aprovado:** servidor autoritativo, o cliente nunca decide regra (decisão fixa, `CLAUDE.md`); movimento por distância por pedido, "sem controle de tempo real ainda" (#28); protocolo cifrado (#21); limite de 5 criações de conta por conexão (#134); recarga começa depois de todas as checagens (#66); controle trava o movimento (#106); portão barra a passagem (#103); golpes de arma soltos de perto (#186); trava do item oferecido na troca (#110).

**O servidor confere hoje:**
- **Sessão:** o personagem vem da conexão, nunca do pacote (`N/ConnectionSession.cs:10-49`, `N/GameTcpListener.cs:803`); só personagem da própria conta (`H/WorldService.cs:22-23`). Desde a **#192** (aplicada, aguardando o Diretor ver no jogo) a conexão pode sair do mundo sem fechar ("Selecionar personagem", pedido 1194): `LeaveWorld` (`N/GameTcpListener.cs:154`) é a única saída, usada também pelo fim da conexão (`:139`), e só solta o personagem; o resto vence em 6 s como numa desconexão. Com personagem no mundo, o 1020 e o login são recusados (`N/ConnectionSession.cs:24,27-30`); antes, um 1020 trocava o personagem ativo na hora. A contagem de 5 s é só do cliente: sair pelo menu vale o mesmo que fechar o jogo, sem bloqueio de combate (regra em aberto para o Diretor).
- **Movimento:** distância ≤ 50 unidades (6 m) por pedido, limites do mapa, movimento antigo depois de morte ou teleporte (`H/WorldService.cs:15,56-74`).
- **Alcance de PvP:** com a posição em memória — corpo a corpo 35, habilidade 70, área 60 (`H/MonsterWorld.cs:9-11`); cidade, party, aliança, evento, morto, mesmo mapa (`H/WorldPvpService.cs:33-48`).
- **Recargas:** ataque normal pela velocidade de ataque (`H/WorldPvpService.cs:65-67`); habilidade por habilidade (`H/SkillService.cs:167`); atordoado não age (`H/WorldPvpService.cs:58`; `H/SkillService.cs:70`); classe, aprendida, arma, nível, atributo, mana, AG (`H/SkillService.cs:66-163`).
- **Dano e resultado:** inteiros no servidor; o cliente manda só alvo e habilidade (`H/WorldPvpService.cs:79-170`).
- **Taxa:** só chat (`H/ChatService.cs:114-120`) e criação de conta, 5 **por conexão** (`N/GameTcpListener.cs:44,898`): reconectar zera a contagem.

**O servidor acredita no cliente (furos conhecidos — registrar, não corrigir aqui; a correção espera o Diretor):**
- **Movimento sem tempo** (P-11): N pedidos seguidos de 50 unidades passam; velocidade só limitada pelo ritmo de resposta.
- **Sem parede nem portão para jogador** (H-12): a grade de obstáculos só é usada para monstros (`H/MonsterWorld.cs:541`); o Teleporte do mago confere distância, não parede (`H/SkillService.cs:738-740`, a confirmar).
- **Controle não trava o movimento** (H-11): `MoveAsync` não olha lentidão nem congelamento (`H/WorldService.cs:42-83`).
- **Golpe de arma de longe** (#186): o servidor aceita até 70 unidades (8,4 m) (`H/SkillService.cs:501`); o alcance de 2–3 casas mora só no cliente (`P/ClassicSkills.cs:58-63`, usado só em `C/Game.Skills.cs:25`).
- **Recarga conferida e gravada sem atomicidade** (`H/SkillCooldownRegistry.cs:19-24`; o mesmo padrão em `H/AttackCooldownRegistry.cs:17-22`). Pedidos de uma conexão são processados em série; a corrida exige uma segunda conexão com o mesmo personagem, que hoje é aceita (P-01). A confirmar com teste.
- **Sem limite geral de taxa** (P-10); senha do baú sem limite de tentativas (P-10).
- **Fuga por desconexão** (e pelo "Selecionar personagem" da #192, que segue o mesmo caminho): a presença some 6 s depois do último sinal (`H/MonsterWorld.cs:29,516-517`), e quem não está presente não pode ser atacado (`H/WorldPvpService.cs:36`). Variante **sem desconectar**: um cliente alterado que para de consultar e de andar por 6 s sai da presença e deixa de ser atacável, ainda conectado. Efeito em luta a confirmar.
- **Pedido de valor repetido pelo próprio cliente** (de propósito ou por nova tentativa): sem chave de idempotência; o que protege é a idempotência das operações de valor (`database-persistence`).

**Divergência do protocolo (ameaça de rede, não do cliente):** a sequência não é conferida, apesar de `Documentation/PROTOCOL.md:36` dizer que pacote repetido é descartado (`N/GameTcpListener.cs:177-180`; `N/SecureChannel.cs:139-151`) — divergência nova, fora da seção H da auditoria. Quem ganha com isso é quem está no meio da rede e consegue repetir um pacote capturado na mesma sessão (entre sessões, chave e sal mudam); o jogador trapaceiro já tem as chaves da própria sessão e pode mandar um pedido novo quando quiser, então a repetição não lhe dá nada a mais.

**Não existe:** contador de rejeições por motivo, pontuação de suspeita, detecção de robô, anti-cheat de cliente, registro de ações de GM, ferramenta de punição (auditoria F; `live-operations`).

**Espera decisão do Diretor:** validação de movimento por tempo e por parede (muda o que o jogador sente: correção de posição); trava de movimento sob controle no servidor; alcance de golpe de arma no servidor; qualquer anti-cheat de cliente (pago ou com licença restritiva é A); **sessão única (P-01): categoria A hoje** — recusar o segundo login como no original seria B (`Documentation/Reports/2026-12-05_teste_central_de_comando.md:70`), mas a regra do original ainda não foi confirmada e a escolha (recusar o novo × derrubar o antigo) muda o que o jogador sente; na dúvida entre duas categorias vale a mais alta (`Documentation/Workflows/GOVERNANCA.md` §2, Fronteiras); vira B quando a recusa como no original for confirmada.

## Fundamentos

- **O cliente é hostil.** Tudo o que chega pode ter sido escrito à mão; cliente em .NET é fácil de ler e alterar (Albion, R05 [17]).
- **Bloquear no servidor é a defesa principal** (Roblox, Godot, R05 [33][38]): validar cada argumento, estado, alcance, tempo e taxa. Detecção estatística complementa, não substitui.
- **Nenhuma regra mora só no cliente.** Se o cliente limita e o servidor não, a regra não existe para quem altera o cliente (#186 é o exemplo vivo).
- **Corrigir antes de punir:** devolver à última posição válida e acumular suspeita; escada registrar → mitigar → restringir → banir (R05 [33]); punir em ondas (`live-operations`).
- **Afirmar só o que se reproduziu.** Furo lido no código é "a confirmar com teste".
- Catálogo completo, referências de mercado e anti-cheat de cliente: `references/fundamentos.md`.

## Procedimento

1. **Delimitar:** a mensagem, o sistema ou o relato. Produz: lista de opcodes e serviços envolvidos, com arquivo:linha.
2. **Percorrer do pacote ao efeito**, como no exemplo: o que o cliente manda, cada checagem do servidor na ordem, o que muda de estado. Produz: tabela "confere / acredita".
3. **Cruzar com o catálogo** (`references/fundamentos.md` §2): para cada trapaça aplicável, o estado no projeto. Produz: linhas do catálogo marcadas.
4. **Para mensagem nova**, passar `checklists/mensagem-nova.md` inteiro. Produz: checklist respondido.
5. **Escolher a resposta** para cada furo: bloqueio duro (regra clara, sem falso positivo), correção silenciosa (posição), ou detecção estatística (comportamento). Produz: proposta por furo, com categoria (B se só faz valer regra aprovada sem mudar o que o jogador sente; A se muda regra ou sensação).
6. **Definir o teste que prova** o furo e a correção (cliente de teste que manda o pacote forjado; teste automatizado que falha antes). Produz: roteiro de teste (`testes-automatizados`).
7. **Relatar** no formato de `revisar-seguranca`, separando comprovado de suspeita, e os furos já registrados (H-11, H-12, P-01, P-10, P-11, #186) numa lista à parte.

## Como analisar

- Para cada campo recebido: **tipo e faixa; dono; estado do personagem; distância com a posição do servidor; tempo desde a última ação igual; repetição**.
- Para cada regra que o jogador vê: **onde ela mora**? Procurar a constante no cliente e no servidor; se só o cliente usa, é furo.
- Para cada limite de tempo: é **atômico**? Conferir-e-gravar em dois passos é corrida.
- Para cada furo: **ganho do trapaceiro** (luta, economia, ranking) × **custo de explorar** × **visibilidade** (os outros notam?). Isso ordena a correção.
- Bloquear ou detectar: bloqueia-se o que tem limite físico claro (velocidade, alcance, recarga); detecta-se o que é padrão de comportamento (robô, macro, ritmo regular demais).

## Boas práticas e erros comuns

| Erro | Por que acontece | O que fazer |
|---|---|---|
| Pôr o limite novo só no cliente | Mais rápido de ver | Regra no servidor com teste; o cliente só prevê (#186) |
| Validar distância por pedido e não por tempo | Parece suficiente | Somar distância no tempo de chegada do servidor (R05 [33]; [34] é grau C, só trecho) |
| Conferir recarga e gravar depois | Código natural | Operação única e atômica; testar com pedidos paralelos |
| Banir pelo que o cliente relatou | Fácil de implementar | Detectar no servidor; cliente não é prova (R05 [33]) |
| Achar que anti-cheat de cliente resolve | Marketing | Ele não vê nada do que o servidor decide (R05 §2(c)) |
| Afirmar exploração sem reproduzir | Leitura de código convence | "A confirmar com teste" até o teste passar |
| Corrigir H-11/H-12 como ajuste técnico | Parece defeito simples | Muda a sensação do jogador: apresentar ao Diretor |

## Riscos

| Risco | Sinal que antecipa |
|---|---|
| Velocidade ou teleporte em PvP e no cerco | Personagem que chega antes do possível; posição que salta |
| Atravessar portão no cerco (H-12) | Atacante dentro antes do portão cair |
| Ignorar lentidão/congelamento (H-11) | Alvo congelado que continua andando para os outros |
| Golpe de arma de 8,4 m (#186) | Dano de golpe corpo a corpo com o alvo longe |
| Recarga dupla por duas conexões (P-01) | Duas habilidades iguais no mesmo instante |
| Ranking premiado com furo aberto (comercial) | Recompensa anunciada antes de fechar P-01, P-10, P-11 |
| Falso positivo de detecção | Banimento revertido por revisão humana (R05 [35]) |

## Qualidade, aceitação e métricas

- **Bom trabalho:** cada checagem com arquivo:linha; "confere" e "acredita" separados; furo novo com teste que o reproduz ou marcado "a confirmar"; furos conhecidos em lista à parte; proposta com categoria.
- **Pronto quando:** `checklists/validacao.md` está todo "sim"; mensagem nova passou `checklists/mensagem-nova.md`.
- **Medir depois (com `telemetry-analytics`):** rejeições por motivo (movimento, alcance, recarga, taxa, estado) por hora; correções de posição por jogador; pedidos repetidos; taxas acima do teórico; falsos positivos revertidos (R05 §2(c) "Como se mede").

## Arquivos de apoio

- `references/fundamentos.md` — leia ao montar o catálogo de um sistema (§2), ao decidir bloqueio × detecção (§3), ao avaliar anti-cheat de cliente (§4) e ao citar outro jogo (§6).
- `examples/golpe-de-habilidade-em-jogador.md` — leia antes da primeira análise: o caminho real de uma habilidade em jogador, do pacote ao dano.
- `checklists/mensagem-nova.md` — use em toda mensagem nova ou alterada do protocolo.
- `checklists/validacao.md` — confira antes de entregar.

## Fontes

- `Documentation/Research/Competitivo/05_engenharia_multijogador_competitivo.md` (R05: §1 itens 8 e 11, §2(c), §3, §4, §5.1 itens 12–17, §5.2; bibliografia [17][25][29][31][32][33][34][35][36][37][38]).
- `Documentation/Reports/2026-12-09_biblioteca_skills/AUDITORIA_SISTEMAS_COMPETITIVOS.md` (F; H-11, H-12); `Documentation/PROJECT_STATUS.md` §6 (P-01, P-10, P-11, P-12); `Documentation/PROTOCOL.md`.
- Decisões #21, #28, #66, #103, #106, #110, #134, #186.

## Histórico

| Data | O que mudou | Por quê |
|---|---|---|
| 2026-12-09 | Criação (v1.0) | Missão da biblioteca de skills; `revisar-seguranca` não cobria movimento por tempo, portão nem recarga (auditoria I) |
| 2026-12-09 | v1.1: sequência não conferida separada como ameaça de rede, e pedido repetido pelo cliente como idempotência; sessão única com uma categoria (A hoje, pela regra da dúvida); limite de criação de conta é por conexão; fuga também sem desconectar; ressalva de grau C em [34]; marcas `(trecho)` e `(C)` nas fontes | Revisão do `qa-security-engineer` de 2026-12-09 (M2, M5, L3, L4, L9) |
| 2026-12-09 | Versão 1.2: "informação demais" do chão atualizada (#191); citações `arquivo:linha` deslocadas pelo código das #189 a #191 (sem commit) corrigidas pela comparação linha a linha com o último commit; nenhum texto mudou | Decisão #191 (aplicada, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
| 2026-12-09 | Versão 1.3: "Estado no projeto" com o "Selecionar personagem" (#192): a sessão mora em `ConnectionSession`, `LeaveWorld` é a única saída (menu e fim da conexão), o 1020 e o login recusam quem está no mundo, e a fuga pelo menu equivale à desconexão; citações `arquivo:linha` recalculadas a partir do último commit (comparação linha a linha, sem deslocar duas vezes), cobrindo o código das #189 a #192 sem commit | Decisão #192 (aplicada, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
| 2026-12-09 | Versão 1.4: Citações `arquivo:linha` recalculadas a partir do último commit, cobrindo o código das #193 a #196 sem commit (duas armas, habilidades no clique, lojas); as que caíram em linha mudada foram conferidas à mão; nenhum texto mudou | Decisões #193 a #197 (aplicadas, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
| 2026-12-09 | Versão 1.5: "Estado no projeto" com o golpe de área no ar (#198) e a recusa do golpe no ar na zona segura (#199, `ClassicSkills.AirCastProblem`): o servidor decide "no ar" e volta antes de acertar; caminho do serviço sem teste; citações `arquivo:linha` recalculadas a partir do último commit (`5808e45`), cobrindo o código da #198 e da #199 sem commit (`SkillService.cs`, `ClassicSkills.cs`, `Game.Skills.cs`) | Decisões #198 e #199 (aplicadas, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
