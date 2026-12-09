# live-operations — fundamentos

> Conhecimento extenso da skill. Referências do relatório `Documentation/Research/Competitivo/04_economia_monetizacao_retencao_operacao.md` (**R04 [n]**), do `05_engenharia_multijogador_competitivo.md` (**R05 [n]**) e do `03_arenas_rankings_temporadas_balanceamento.md` (**R03 [n]**). Nada aqui é política aprovada para o projeto. O efeito econômico de um dupe (balanço, preço, inflação) é de `mmorpg-economy`; aqui fica a **execução** da resposta e a operação.

## 1. Vocabulário com definição operacional

| Termo | Definição | Como se mede |
|---|---|---|
| **Incidente** | Evento que ameaça a integridade do jogo, da economia ou dos dados (exploit, dupe, queda, perda de dados, abuso de equipe) | Hora do primeiro sinal, da contenção, da correção, da comunicação |
| **Exploit** | Uso de defeito ou regra mal desenhada para ganho | Ganho por hora acima do possível a um jogador legítimo forte (R05 §5.2 pergunta 31) |
| **Dupe (duplicação)** | Item ou moeda criados sem torneira legítima | Estoque de um item ou massa de moeda crescendo sem origem registrada (R04 §3a) |
| **Contenção** | Parar o canal por onde o ganho se espalha | Minutos do sinal ao comércio parado |
| **Remoção seletiva** | Tirar o ganho só de quem o recebeu | Fração do valor duplicado removida (New World: >80% no dia seguinte, R05 [26] (trecho)) |
| **Reversão (rollback)** | Voltar o banco a um ponto anterior | Tempo perdido por todos os jogadores |
| **Onda de banimento** | Detectar já, punir em lote depois | Intervalo detecção → punição |
| **Escada de resposta** | Registrar → mitigar em silêncio → restrição temporária → expulsão/banimento | Fração de casos em cada degrau (R05 [33]) |
| **Falso positivo** | Punição revertida depois de revisão | Revertidos ÷ punidos (R05 [35] (trecho)) |
| **Nota de atualização** | Texto público do que mudou, quando e por quê | Antecedência; itens que afetam o jogador |
| **Wipe** | Apagar o progresso de todos | — (decisão de escopo) |
| **Servidor novo (fresh start)** | Mundo novo em paralelo, todos do zero | População em cada mundo |
| **Fusão** | Juntar mundos vazios | Regra para casas, guildas, baús, nomes |

## 2. Calendário e comunicação

| Prática | Jogo | O que se sabe | Fonte |
|---|---|---|---|
| Votação vinculante com supermaioria | OSRS | Corte caiu de 75% para 70% (2022) porque só ~6% votavam; mais de um terço do conteúdo do RS saiu de votação | R04 [64][65][92] (trecho) |
| Consulta antes de mudar monetização | RS3 (2024–2026) | Teste de uma semana, mínimo de 100 mil votos, remoção anunciada com data | R04 [67][68] |
| Mudança gradual e medida | Albion (2023) | Taxa reduzida em passos (30 → 10 → 0) "para evitar choque de mercado" | R04 [30][31] |
| Aviso antes de instabilidade | GW2 (2015) | Economista avisou em público que a expansão traria instabilidade | R04 [110] (trecho) |
| Mudança sem aviso | WoW Classic (2023) | Token chegou com manchete de "sem aviso"; revolta (parte pela forma é Hipótese) | R04 [23] (trecho) |
| Aviso prévio de batalha grande | EVE (2016–2020) | Jogadores avisam a CCP antes de lutas em massa para reforçar o nó | R05 [14] (trecho) |

**Para o projeto (perguntas, não regra):** que mudanças exigem aviso e com quanta antecedência (R04 §6 pergunta 15)? Onde a nota é publicada (não há canal oficial)? Mudança de regra de combate, de chance de aprimoramento, de horário de evento ou de cerco é categoria A e só é anunciada depois do "sim" do Diretor. O horário anunciado deve sair do mesmo dado que o servidor usa (R05 §5.2 pergunta 34; `event-scheduling`).

## 3. O roteiro de incidente (exploit e duplicação)

| Etapa | Prática observada | Caso | O que exige do projeto |
|---|---|---|---|
| **Detectar** | Relato de jogador e pico nos dados | EVE FW 2012 (pico de LP de 2 semanas) [R04 8]; dupe de POS 2008 [R04 7] | Painel de anomalias (`telemetry-analytics`); canal de relato |
| **Conter** | Desligar toda transferência de riqueza (comércio, mercado, correio, tesouro de guilda) | New World 01/11/2021 [R04 78; R05 26]; Diablo IV, 3 vezes em um ano [R04 82] | Chave por canal (troca, loja pessoal, baú, chão, cofre do castelo) sem parar o servidor |
| **Medir** | Comparar com um banco anterior ao exploit | EVE 2008: cópia de ~1 semana antes da revelação [R04 7] | Cópia periódica guardada; restauração em outra máquina |
| **Rastrear** | Identificador não reciclado por item; marca em itens raros; registro de cada criação, destruição e mudança de dono | UO (hash em itens raros) [R05 27]; EVE 2010 (reciclar ID sumiu com itens) [R05 15] | Livro-razão de itens (`database-persistence`; desenho é Hipótese, R05 §2(d)) |
| **Remover** | Tirar o ganho; devolver o investido a quem reportou | EVE FW 2012 [R04 8]; New World >80% no dia seguinte [R05 26] | Consulta por origem; alteração registrada |
| **Punir** | Banir quem duplicou e quem lavou | EVE 2008: 134 banidos [R04 7]; New World >1.200 [R05 26] | Campo e regra de banimento; prova guardada |
| **Comunicar** | Publicar números e punições | EVE 2009 [R04 7] | Canal; nota (`templates/relatorio-de-incidente.md` §8) |
| **Prevenir** | Corrigir a regra; premiar quem reporta | "PLEX for Snitches" [R04 8] | Teste que reproduz (`testes-automatizados`); revisão (`revisar-seguranca`) |

**Antipadrões:** silêncio público por ~1 ano (Diablo II, R04 [81] (trecho)); correção que cria outro dupe (New World 1.0.5, R04 [78] (trecho)); reversão total recusada pela CCP em 2010 por ser "muito desagradável" — preferiu corrigir com o servidor parado e atender pedidos (R05 [15] (trecho)).

**Reversão total × remoção seletiva:** reverter o banco pune todos os jogadores pelo tempo perdido; remover seletivamente exige rastreio. Sem rastreio, só sobra reverter ou deixar o ganho no jogo. A escolha é do Diretor (ação destrutiva).

## 4. Punição e apelação

- **Graduação:** Silkroad, 7 dias na primeira detecção de robô e 14 na seguinte (R04 [77] (trecho)); EVE baniu na hora quem duplicou (R04 [7]).
- **Ondas:** Riot detecta e espera para banir; Blizzard faz ondas de dezenas de milhares por critério novo (R05 [31][32], trecho).
- **Escada e mitigação antes de punir:** corrigir a posição e impedir o dano primeiro; não banir por verificação feita no cliente; iscas (R05 [33], lida).
- **Comprador × vendedor de moeda:** EVE não banía comprador em 2009 (R04 [6]); OSRS bane já na primeira infração com confisco (2025, R04 [72] (trecho)); Albion baniu 604 compradores (R04 [33] (trecho)).
- **Erro:** BotWatch da Jagex baniu milhares de inocentes por erro humano numa atualização, revertidos (R05 [35] (trecho)); WoW deu 30 dias de compensação (R03 [16]). O número "38 errados contra ~67 mil por semana" **não foi confirmado** (R04 §7 item 7).
- **Denúncia como arma:** relato de robôs de PvP no OSRS denunciando em massa quem os mata (imprensa, trecho) — Hipótese de risco para PvP aberto (R04 §4c).
- **Troca de vitórias e ranking:** punição de quem compra e de quem vende; correção pública (R03 [15][16]; `ranking-matchmaking`).

**Perguntas para o Diretor (R04 §6):** política para o comprador de moeda (10); recompensa para quem reporta e punição para quem usa antes de reportar (11); quem decide em caso de dúvida (10); taxa de falso positivo aceitável (R05 §5.2 pergunta 30).

## 5. GMs e integridade da equipe

| Caso | O que aconteceu | Resposta | Fonte |
|---|---|---|---|
| EVE "T20" (2007) | Desenvolvedor deu plantas raras à corporação da própria aliança | Admissão pública; unidade de Assuntos Internos; auditoria das contas de funcionários | R04 [9][10][11] (trecho: [9][10]) |
| EVE (mai/2007) | Novas acusações de favorecimento | Investigação publicada: três falsas, um voluntário dispensado; a CCP diz que a equipe **precisa** jogar no servidor real, "com bom senso" | R04 [11] A |
| EVE CSM (2012) | Presidente do conselho incentivou em palco o assédio a um jogador | Banimento de 30 dias; renúncia | R04 [14] (trecho) |
| OSRS "Mod Jed" (2018) | Funcionário usou privilégios para tirar ~US$ 400 mil em itens de jogadores | Demitido; itens devolvidos; condenado | R04 [69] (trecho) |
| Lineage Classic (2026) | Suspeita de que a empresa evita punir robôs para proteger receita | Campanha e evento de denúncia | R04 [51] |

**Padrão confirmado:** a acusação de favorecimento surge mesmo quando é falsa; o que preservou a confiança foi investigar e publicar (R04 §4e). **Hipótese para servidor pequeno:** quem joga e quem administra tendem a ser as mesmas pessoas; a separação precisa ser visível (registro de ações de GM, contas de equipe identificadas).

**Pergunta para o Diretor (R04 §6 pergunta 12):** a equipe joga no servidor público? Se sim, com que identificação, que registro das ações de GM e que auditoria? Quem investiga uma acusação de favorecimento e se o resultado é publicado (pergunta 13).

**Requisitos de qualquer ferramenta de GM** (para o arquiteto; Hipótese de método): toda ação registrada com quem, quando, o quê, antes e depois; nenhuma ação sem motivo escrito; ações destrutivas com segunda confirmação; registro que o próprio GM não apaga.

## 6. Comunidade

- **Canal formal:** CSM da EVE (conselho consultivo eleito, 2008; funcionários não votam; participação de 11,08% e 8,61%; limite de três mandatos, trecho) (R04 [12][13] (trecho)); votação vinculante do OSRS (R04 [64][65] (trecho)). **Participação baixa é a regra** (6% a 11%): decidir o que fazer com ela (pergunta 14).
- **Transparência periódica:** economista e relatório trimestral (EVE 2007), hoje mensal com dados brutos (R04 [3][4][2] (trecho: [4])); "Integrity Roadmap" de um ano da Jagex (R04 [67]).
- **Moderação de chat:** hoje só existe o bloqueio do próprio jogador e o anti-spam (`P/ChatRules.cs:32-47`). Silêncio aplicado pela equipe não existe.
- **Guilda dominante:** não é caso de moderação enquanto joga pelas regras. A resposta é de design (vantagem da defesa, rotação, objetivos secundários: `castle-siege`, `guild-territorial-warfare`) e de transparência (mostrar regras e dados). Punir quem vence sem regra violada é favorecimento ao contrário.
- **Conluio** (vagas de cerco ocupadas por aliados, territórios entregues sem luta, R01 §1 item 7) é tema de regra, não de punição, salvo se a regra proibir.

## 7. Wipe, temporada, servidor novo e fusão

| Ferramenta | Casos | Pede | Fonte |
|---|---|---|---|
| Servidor novo com regras anti-atalho | WoW Classic (90 dias sem impulso nem transferência), Albion East e Europe, OSRS FSW | População para dois mundos; regra para o que migra | R04 [27][35][36][73] (trecho) |
| Temporada / liga | PoE, OSRS Leagues | Personagem novo; o que acontece no fim | R04 [73] (trecho) |
| Fusão de mundos vazios | Tibia (2014, 2023, 2024, 2025) | Regra para casas, guildas, nomes; "a parte difícil" (relato C) | R04 [42] (trecho) |
| Wipe | — (nenhum caso da pesquisa como resposta a dupe) | — | — |

**No projeto:** sem Reset e com teto 400 fixo (decisões fixas de `CLAUDE.md`), uma temporada que recomece personagens é mudança de escopo. Castelo (#103/#104), guilda (#18) e baú da conta (#69) são o que mais pesa numa fusão. **Toda opção é categoria A.** Perguntas (R04 §6 pergunta 18): há plano de servidor novo e de fusão? Com que critério de população? O que acontece com castelo, guilda e baú?

## 8. O que um servidor precisa antes de abrir para fora (lista de verificação para o arquiteto)

Tirada de R04 §6 perguntas 7-15 e R05 §5.1 perguntas 17-20 e §5.2 perguntas 25-30. Cada item: existe hoje? (ver "Estado no projeto" da skill)

1. Cópia do banco anterior a cada abertura e restauração ensaiada.
2. Chave por canal de transferência (troca, loja pessoal, baú, chão, cofre) sem parar o servidor.
3. Registro de cada criação, destruição e mudança de dono de item e de Zen, com ID que não se recria.
4. Contagem de itens e de Zen antes e depois de cada teste, explicável pelos registros.
5. Rejeições do servidor registradas por jogador e consultáveis.
6. Campo e regra de suspensão e banimento; registro da ação de quem pune.
7. Conta de equipe identificada; ações de equipe registradas.
8. Comando de anúncio do operador; canal oficial fora do jogo.
9. Modo de manutenção (recusar login) e aviso antes de parar.
10. Testadores avisados do que é coletado (ponto LGPD, levar a especialista).

## 9. Referências de mercado

> Legenda: `(trecho)` = fonte lida só pelo trecho da busca no relatório de pesquisa; não sustenta sozinha uma recomendação. `(C)` = relato ou fórum.

| Jogo | Época | O que fez | O que deu errado | Reação | Fonte |
|---|---|---|---|---|---|
| EVE Online | Moderno (2008–09) | Investigou o dupe de starbase com cópia anterior; destruiu POS; baniu 134 | 6,7 a 12 trilhões de ISK; descoberto tarde | Publicou números | R04 [7] B |
| EVE Online | Moderno (2009) | "Unholy Rage": 6.200 contas de uma vez (~2% das ativas) | — | CPU por usuário caiu ~30%; mercado só ~10% | R04 [6] A |
| EVE Online | Moderno (2012) | Exploit de FW: removeu o ganho, devolveu o investido, manteve as contas de quem reportou | Reportaram com 2 semanas de atraso | "PLEX for Snitches" | R04 [8] A |
| EVE Online | Moderno (2010) | Script de reciclagem de ID de item | Itens sumiram em produção | Recusou reverter; corrigiu com o servidor parado; parou de reciclar ID | R05 [15] (trecho) A |
| New World | Moderno (2021) | Desligou toda transferência de riqueza | Correção criou outro dupe | >80% removido no dia seguinte; >1.200 banidos; queda de ~57% de jogadores (causa não isolada) | R04 [78][80] (trecho); R05 [26] (trecho) |
| Diablo II | Clássico (2000–02) | Silêncio por ~1 ano; depois apagou itens ilegais | Stone of Jordan duplicada virou moeda | — | R04 [81] (trecho) B |
| Diablo IV | Moderno (2024) | Comércio desligado 3 vezes em um ano | — | — | R04 [82] (trecho) B |
| Ultima Online | Clássico (anos 1990) | Hash em itens raros; destruiu as posses dos duplicadores | Bug de clonagem de ouro gerou inflação "danosa" | — | R05 [27] (trecho); R04 [86] |
| RuneScape / OSRS | Moderno (2012, 2025) | BotWatch por comportamento; comprador banido na primeira infração | Milhares de inocentes banidos por erro (2012) | Revertidos | R05 [35] (trecho); R04 [72] (trecho) |
| Lineage Classic | Moderno (2026) | 15 ondas, 1,38 mi contas restritas | Robôs voltam assinando, pedindo reembolso e criando outra conta | Campanha e denúncia premiada | R04 [51] B |

## 10. O que a pesquisa não confirmou

Taxa de erro de banimento da Jagex (R04 §7 item 7); ouro removido do OSRS em 2026 (item 18); banimentos do Albion em 2017 e a política de não banir quem "só aceitou" prata (item 20); causa técnica dos dupes do New World (R05 §6); fonte A sobre livro-razão de itens de um MMO real (R05 §6); retenção de telemetria sob a LGPD (R05 §6).

## 11. Fontes

R04 §1 itens 7-8, 13-15; §2d; §2e; §4a-4f; §5; §6 perguntas 7-15 e 18, métricas; §7; bibliografia [2]-[14][23][27][30][31][33][35][36][42][51][64]-[69][72][73][77][78][80]-[82][86][92][110] (trecho: [4][9][10][12][13][14][23][27][33][35][36][42][64][65][66][69][72][73][77][78][80][81][82][92][110]). R05 §1 itens 9 e 11; §2(c); §2(d); §5.1 perguntas 17-24; §5.2 perguntas 25-30 e 34; [14][15][26][27][31][32][33][35] (trecho: [14][15][26][27][31][32][35]). R03 [15][16]. R01 §1 item 7. Nenhuma fonte externa nova foi acrescentada.
