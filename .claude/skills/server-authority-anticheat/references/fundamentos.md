# server-authority-anticheat — fundamentos

> Conhecimento extenso da skill. Código conferido em 2026-12-09. `H/` = `Server/src/MuClassicEvolution.Server.Host/`, `N/` = `Server/src/MuClassicEvolution.Server.Network/`, `P/` = `Server/src/MuClassicEvolution.Server.Persistence/`, `C/` = `Client/Scripts/`. Referências: `Documentation/Research/Competitivo/05_engenharia_multijogador_competitivo.md` (**R05 [n]**). O roteiro de revisão e o formato de relato estão na skill `revisar-seguranca` e não são repetidos.

Marcas nas citações: `(trecho)` = fonte lida só pelo trecho da busca no relatório de pesquisa; não sustenta sozinha uma recomendação. `(C)` = relato ou fórum.

## 1. Princípios (R05 §2(c))

1. **Autoridade absoluta do servidor, inclusive sobre o que ele conta ao cliente** (Albion, R05 [17]; Riot não envia posição de inimigo invisível, R05 [29]).
2. **Cliente em .NET é fácil de analisar e alterar**; ofuscação ajudou pouco ao Albion (R05 [17]). O cliente deste projeto é C# no Godot: vale o mesmo (Hipótese por analogia da pesquisa).
3. **Detectar no servidor, não no cliente**; primeiro impedir o efeito (voltar à última posição válida), depois acumular suspeita, com escada registrar → mitigar em silêncio → restrição temporária → expulsão/banimento; limitar taxa e validar cada chamada; "iscas" que o cliente legítimo nunca chama (Roblox, R05 [33]).
4. **Movimento por tempo:** medir velocidade pelo tempo de chegada no servidor, com tolerância e média de várias amostras; comparar a soma dos intervalos do cliente com o tempo do servidor (R05 [34], grau C).
5. **Punir em ondas**, para não ensinar ao autor da trapaça o que foi detectado (Riot, Blizzard, R05 [31][32] (trecho)) — **Hipótese** quanto à eficácia: as duas fontes foram lidas só pelo trecho; operação em `live-operations`.
6. **Não esperar o cliente para aplicar efeito** (invencibilidade do New World, R05 [25] (trecho)).

## 2. Catálogo de trapaças × o que o projeto confere × como testar

Adaptado de R05 §3. "Confere" e "acredita" com arquivo:linha; "a confirmar" = lido no código, não reproduzido.

| Trapaça | Estado no projeto | Validação que as fontes descrevem | Como testar aqui |
|---|---|---|---|
| Velocidade (speedhack) | Só distância ≤ 50 por pedido (`H/WorldService.cs:15,71`); sem tempo (P-11). Legítimo: 4,5 m/s = 37,5 unidades/s (`P/MovementRules.cs:11`; 0,12 m/unidade, `C/Game.cs:23`) → ~9,4 por envio de 0,25 s. Trapaça: até 50/(RTT + t_mov) unidades/s | Velocidade pelo tempo de chegada, tolerância, média (R05 [33][34] (C: [34])) | Cliente de teste manda passos de 50 o mais rápido possível; medir distância em 1 s no servidor |
| Teleporte | Cada pedido ≤ 50: um salto grande é recusado; vários curtos passam | Distância máxima por **intervalo de tempo**; voltar à última posição válida (R05 [33]) | Muitos pedidos curtos em sequência; somar em 1 s |
| Atravessar parede | Grade só para monstros (`H/MonsterWorld.cs:541`); jogador não é conferido; Teleporte do mago sem parede (`H/SkillService.cs:729-731`, a confirmar) | Segmento entre posições contra a grade do mapa no servidor (R05 [17]) | Rota que cruza uma parede conhecida de `P/MapObstacles.Data.cs` |
| Atravessar portão do cerco (H-12) | Portão não barra jogador no servidor | Idem, com o estado do portão (vivo/caído) | Atacante anda pelo portão vivo; conferir posição aceita |
| Ignorar controle (H-11) | `MoveAsync` não olha `ActiveControlRegistry` (`H/WorldService.cs:42-83`); ação sob atordoamento é recusada (`H/WorldPvpService.cs:58`) | Máquina de estado do personagem em toda ação, inclusive andar | Congelar o alvo com Flecha de Gelo e mandar movimento dele |
| Alcance | Conferido com a posição em memória (`H/WorldPvpService.cs:46`); golpe de arma aceito até 70 (`H/SkillService.cs:492`) contra 2–3 casas do cliente (#186) | Distância e linha de visão com o estado do servidor (R05 [17][29]) | Golpe de arma a 60 unidades; Estocada deve falhar no servidor e hoje passa (a confirmar) |
| Recarga / velocidade de ataque | Conferida (`H/WorldPvpService.cs:65-67`; `H/SkillService.cs:165`), não atômica (`H/SkillCooldownRegistry.cs:19-24`) | Conferir e marcar numa operação só (R05 [43][45], técnica) | Duas conexões com o mesmo personagem (P-01) mandando a mesma habilidade em paralelo, 10.000 vezes |
| Trava de animação | O dano sai na hora do pedido; o tempo do golpe e o ponto de impacto são do cliente (`AnimationRules`, #126/#186) | Ação com duração no servidor, se a regra pedir (Hipótese) | Mandar habilidades diferentes em sequência sem esperar o golpe; comparar dano/s com o cliente normal |
| Pacote repetido | Duas ameaças diferentes. **Rede:** sequência não conferida (`N/GameTcpListener.cs:177-180`) apesar de `PROTOCOL.md:36` — serve a quem está no meio da rede e repete um pacote capturado na mesma sessão; o próprio jogador já tem as chaves e manda pedido novo quando quer. **Cliente:** pedido de valor repetido de propósito ou por nova tentativa — sem chave de idempotência | Rede: sequência por sessão. Cliente: idempotência por pedido que muda estado (R05 [1][48] (trecho: [1]); `database-persistence`) | Rede: reenviar o mesmo pacote cifrado na mesma sessão. Cliente: mandar duas vezes o mesmo pedido de valor (compra, troca, retirada) e conferir a soma de itens e Zen |
| Pacote forjado | Campos lidos e conferidos pelos serviços; dono e estado conferidos em inventário, troca, loja | Validar tipo, faixa, dono, estado (R05 [33][38]); iscas | Fuzzing por opcode: ids de outros jogadores, valores negativos, textos longos |
| Estado proibido | Morto, cidade, evento conferidos no PvP (`H/WorldPvpService.cs:37-45`); troca e loja: ver `database-persistence` | Matriz estado × ação | Teste automatizado de matriz para cada mensagem nova |
| Robôs e macros | Nada | Pontuação por comportamento (taxa acima do teórico, ritmo regular demais), R05 [33][35] (trecho: [35]) | Robô próprio contra a heurística; medir falso positivo |
| Multicliente | Permitido; nenhuma regra (decisão de design pendente) | Regra de design + detecção (ponto LGPD, R05 §2(f)) | Abrir N clientes |
| Sessão duplicada | Aceita (P-01): `EnterWorldAsync` não confere se o personagem já está no mundo (`H/WorldService.cs:17-39`) | Recusar a nova ou derrubar a antiga antes de carregar (a escolha é decisão: categoria em `SKILL.md`, Estado no projeto) | Mesma conta em dois clientes |
| Fuga por desconexão (e saída pelo menu, #192: a mesma função `LeaveWorld`) | Presença some após 6 s (`H/MonsterWorld.cs:29,516-517`); ausente não é atacável (`H/WorldPvpService.cs:36`). Variante sem desconectar: cliente alterado que para de consultar e de andar por 6 s some da presença ainda conectado (a confirmar) | Personagem continua no mundo por um tempo após sair em luta (prática comum; Hipótese, sem fonte na pesquisa) | Fechar o cliente no meio de uma luta e medir quando ele deixa de ser atacável; repetir com um cliente de teste que só para de consultar e de andar |
| Força bruta | Criação de conta limitada a 5 por conexão (`N/GameTcpListener.cs:44,898`; reconectar zera); login e senha do baú sem limite (P-10) | Limite de tentativas e de taxa | Script de tentativas de PIN |
| Informação demais | Jogadores só até 36 m (`H/MonsterWorld.cs:214`); monstros até 54 m; chão até 450 unidades e 300 entradas desde a #191 (`H/GroundItemRegistry.cs:149-162`; P-14) | Não enviar o que está fora da área (R05 [17][29]) | Inspecionar resposta: o que chega de longe |
| Invulnerável por cliente parado | O dano é aplicado no servidor sem esperar o alvo (`H/WorldPvpService.cs:125`) | Servidor não espera o cliente (R05 [25] (trecho)) | Pausar o processo do alvo e bater nele |

## 3. Bloqueio duro × correção × detecção

| Resposta | Serve para | Custo | Risco | Exemplo aqui |
|---|---|---|---|---|
| **Bloqueio duro** (recusar o pedido) | Limite físico claro: alcance, recarga, estado, dono | Baixo | Recusar ação legítima com atraso de rede: dar tolerância | Alcance de golpe de arma no servidor |
| **Correção silenciosa** (devolver à última posição válida) | Movimento | Médio | "Puxão" visível ao jogador legítimo com rede ruim | Movimento por tempo (P-11) |
| **Detecção estatística** (pontuar e revisar) | Comportamento sem limite físico: robô, macro, ritmo regular, taxas improváveis | Alto (telemetria, revisão) | Falso positivo; Jagex baniu milhares de inocentes por erro (R05 [35] (trecho)) | Robô de farm; troca combinada de abates (`ranking-matchmaking`) |
| **Isca** | Cliente alterado que chama o que o oficial nunca chama | Baixo | Nenhum se a isca for de fato inalcançável | Opcode que o cliente não usa |

Regra prática: bloquear o que é certo, detectar o que é provável, nunca punir pelo que o cliente relatou. A ação sobre a conta é de `live-operations`.

## 4. Anti-cheat de cliente num projeto pequeno (R05 §2(c))

| Produto | Resolve | Não resolve | Aqui |
|---|---|---|---|
| Easy Anti-Cheat | Leitura/escrita de memória, injeção, depurador | Tudo o que o servidor decide; pacote forjado por proxy; robô que só fala o protocolo | Gratuito para Windows desde 2021 (R05 [37] (trecho)); integração com Godot não encontrada (Hipótese de viabilidade) |
| BattlEye | Idem | Idem | Licença comercial, preço não encontrado |
| Plugins de comunidade Godot | Valores em memória | Quem lê o C# | Não avaliados (grau C) |
| Integridade / ofuscação própria | Atrasa o casual | O determinado (R05 [17]) | Baixo custo, benefício pequeno |

Conclusão das fontes: cliente protegido reduz uma classe de trapaça; tudo o que muda estado precisa ser impedido no servidor (R05 [17][33][38]). Adotar produto pago ou de licença restritiva é decisão A (`CLAUDE.md`, governança).

## 5. A regra do projeto: nenhuma regra mora só no cliente

- Decisão fixa: "o cliente nunca decide regra de jogo" (`CLAUDE.md`); `Documentation/ARCHITECTURE.md:20`.
- O cliente compila os mesmos arquivos de regra **para mostrar e prever** (`ARCHITECTURE.md:35`). Constante usada só no cliente é sinal de furo: procurar a constante nos dois lados (`WeaponStrikeTiles` aparece só em `C/Game.Skills.cs:25`).
- Modo offline reimplementa regras e diverge (P-12: `C/Game.cs:1050`, `C/Game.Skills.cs:183`, `C/Game.Summons.cs:98`, auditoria H): nunca usar o offline como referência de regra.

## 6. Referências de mercado

| Jogo | Época | O que fez | O que deu errado | Reação | Fonte |
|---|---|---|---|---|---|
| Albion Online | Moderno (2016) | Servidor autoritativo, AoI, robôs de teste | Única trapaça séria explorou um dado do cliente aceito sem conferência; robôs embutidos no cliente .NET | Verificação de integridade; consideraram IL2CPP | R05 [17] |
| New World | Moderno (2021) | — | Invencibilidade ao arrastar a janela (defeito + efeito de arma) | Amazon negou ser "client authoritative" e corrigiu | R05 [25] (trecho) |
| VALORANT | Moderno (2020) | Não envia posição de inimigo invisível (<2% do quadro) | — | — | R05 [29] |
| Riot / Blizzard | Moderno | Detectar já, banir depois; ondas de dezenas de milhares | — | — | R05 [31][32] (trecho) |
| Roblox | Atual | Escada de resposta; corrigir posição antes de punir; limite de taxa; iscas | — | — | R05 [33] |
| RuneScape (BotWatch) | 2012–2013 | Detecção por comportamento | Erro numa atualização baniu milhares de inocentes | Revertido | R05 [35] (trecho) (B) |
| Unreal / fóruns | 2015–2016 | Discrepância de tempo do movimento | — | — | R05 [34] (C) |
| OWASP GameSec | Atual (v0.5.1) | Escopo de requisitos de segurança de jogos | — | Lista de requisitos não lida | R05 [36] (trecho) |

## 7. Padrões e antipadrões (R05 §4)

- **Padrões:** servidor como única verdade, inclusive do que o cliente sabe; validar cada argumento; limitar taxa; corrigir posição antes de punir; banir em ondas; escada de resposta.
- **Antipadrões:** confiar num dado do cliente sem checar (R05 [17]); esperar o cliente para aplicar efeito (R05 [25] (trecho)); banir na hora por verificação no cliente (R05 [31][33] (trecho: [31])); banimento automático sem revisão (R05 [35] (trecho)).

## 8. Perguntas antes de ranking ou recompensa de PvP (R05 §5.1 12–17, §5.2 27, 30, 31, 35)

Quantos movimentos por segundo um cliente consegue e que distância soma em 1 s; a posição é conferida contra parede e estado; dois pedidos da mesma habilidade em 1 ms passam; pacote repetido é aceito; a mesma conta entra duas vezes; que rejeições ficam registradas; qual a linha de base de rejeições num teste normal; qual a política de resposta e a taxa de falso positivo aceitável; quantos abates/hora um jogador forte legítimo consegue; o cliente manda algum dado que decide resultado.

## 9. Fontes

R05 §1 (itens 8, 11, 15), §2(c), §3, §4, §5.1, §5.2 e bibliografia [1][17][25][29][31][32][33][34][35][36][37][38][43][45][48]. Código citado com arquivo:linha acima. Nenhuma fonte externa nova; "fuga por desconexão" como prática é Hipótese sem fonte.
