# game-feel-juice — fundamentos

Leia ao desenhar ou julgar um golpe, uma habilidade ou um efeito. `C/` = `Client/Scripts/`; `P/` = `Server/src/MuClassicEvolution.Server.Persistence/`. O que é "do projeto" foi conferido em 2026-12-09 (arquivo:linha no `SKILL.md`). Este tema não tem relatório em `Documentation/Research/Competitivo/`: as fontes externas foram pesquisadas em 2026-12-09 e estão na §9, com grau (A desenvolvedor ou estúdio; B imprensa, tradução ou wiki; C relato) e se foram lidas ou vistas só pelo trecho da busca. O que não tem fonte está marcado **Hipótese**. Outros jogos são estudo: nada de copiar efeito, som, animação ou interface (`ip-independence`).

## 1. Conceitos com definição operacional

| Conceito | Definição operacional | Como medir no projeto |
|---|---|---|
| Game feel | Controle em tempo real de um objeto virtual, com as interações realçadas por acabamento (animação, som, efeito) [F1] | Tempo entre o clique e cada resposta (gesto, efeito, número) |
| Antecipação (preparação) | Do começo do clipe até o quadro do contato; é o aviso que o adversário pode ler | `duração × fração do impacto ÷ velocidade` (`P/AnimationRules.cs:44-49`) |
| Impacto (quadro ativo) | O quadro em que a arma toca e o dano é mostrado; em jogo de luta, "active frames" [F5] | Quadro em que o efeito nasce (medido em #186: 32,6%–43,1% do clipe) |
| Recuperação | Do impacto ao fim do clipe; a parte que pode ser cortada | Depois de 55% (`C/Game.cs:51`) andar ou outro golpe cortam |
| Cadência | Intervalo real entre golpes | Recarga com piso de 50% (`CombatFormulas.SkillCooldownMs`) |
| Pausa de impacto (hitstop) | Congelar atacante e alvo por poucos quadros no contato, para dar peso; mais longa para golpe mais forte, com teto [F2] | Não existe |
| Tremor de câmera | Deslocamento curto da câmera no impacto [F6] | Não existe |
| Clarão | Brilho curto no ponto do contato | Existe em vários efeitos, curto e baixo, luz só no Alto (`C/Effects/RagefulBlowVfx.cs:11,207-208`; `DeathStabVfx.cs:19`) |
| Reação do alvo | Tranco, recuo, piscar, animação de dor | Monstro: "tranco" espera a arma (#126); jogador alvo: só texto |
| Legibilidade | Capacidade de reconhecer quem fez o quê, onde e com que importância, a tempo de reagir [F3] | Conferência pela câmera do jogo; pergunta de playtest |
| Hierarquia visual | Atenção que o efeito pede proporcional à importância dele [F3][F4] | Comparar tamanho, brilho e duração entre ataque normal e habilidade forte |
| Orçamento por quadro | Tempo de quadro permitido aos efeitos | Medida com 10 cópias (#186: +0,33 ms e +0,56 ms) |

## 2. Os três tempos e o peso

- Em jogo de luta, todo ataque se descreve por preparação, quadros ativos e recuperação [F5]; os números de cada golpe são publicados para os jogadores. No projeto, o mesmo se mede pelo clipe e pela fração do impacto.
- **Peso** (Hipótese de síntese, apoiada em [F2][F6]): contraste entre a espera e a rapidez do golpe, reação do alvo, pausa curta, clarão e som no mesmo quadro. Um golpe sem nada no quadro do impacto parece "de papel" mesmo com dano alto.
- **Pausa de impacto** [F2]: atacante e alvo congelam o mesmo tempo; mais dano, mais pausa; ajustes por golpe; há teto; em partidas com mais de dois lutadores, pausa longa permite que um terceiro bata durante o congelamento, e por isso o autor não aumentou mais. No MMO, isso pesa mais ainda: o servidor não para; uma pausa só pode ser visual e local (Hipótese), e não pode atrasar o número nem a posição real.
- **Tremor de câmera** [F6]: ferramenta de realce que, somada a outras, muda a sensação de um jogo de tiro simples. Em câmera alta de MMO, tremor em todo golpe cansa e atrapalha a leitura de multidão (Hipótese); restringir a golpes fortes e ao próprio herói seria uma das opções a levar ao Diretor.
- **Som**: o projeto não tem nenhum. Em jogo competitivo, som de preparação de habilidade forte é aviso para o adversário [F3]. Origem e licença de qualquer som passam por `ip-independence`; som do jogo original é proibido.

## 3. Legibilidade em PvP e em multidão

- Jogabilidade primeiro: visual e som servem para identificar personagem, habilidade e ataque e reagir a tempo [F3].
- A atenção que uma habilidade pede deve corresponder à importância dela (dano, controle forte, se dá para esquivar); habilidade de grande efeito pode ser mais ruidosa, mas o ruído soma numa luta de grupo [F3][F4].
- A área desenhada tem de bater com a área de acerto; a diferença é a maior fonte de frustração e a primeira coisa corrigida nas revisões de efeito da Riot [F3][F4].
- Silhueta e gesto reconhecíveis mesmo no escuro [F3]; no projeto, o gesto do adversário nem chega à tela (`C/Game.Players.cs:210-251`).
- Multidão no cliente: o GW2 trocou "esconder jogadores" por níveis de exibição (modelo completo, reduzido, só nome) (pesquisa 05 [19]). O mesmo raciocínio vale para efeitos: nível de detalhe por distância e por quantidade (Hipótese de aplicação).
- Readable VFX com muita coisa na tela é tema de palestra própria (GDC, "Attention Overload") [F7] (trecho).
- O que perguntar em todo efeito: quem bate vê; quem apanha vê; quem está do lado vê; com 50 jogadores, o efeito tapa o alvo, o número ou o objetivo (selo do cerco, pedestal)?

## 4. Latência e resposta local

- O cliente pode mostrar a ação na hora e reconciliar com o servidor (predição) [05: 1]; compensação de latência é ferramenta de jogo de tiro e troca um tipo de injustiça por outro [05: 2]. Em jogo de clique em alvo, a regra de justiça é outra e não há fonte A que a resolva (05 §1 item 7: Hipótese).
- No projeto: o gesto toca no clique (`C/Game.Skills.cs:285-287`), o pedido sai em seguida (`:293`), e o efeito e o número saem no quadro do impacto ou na resposta, o que vier depois (`:766-787`). Se o servidor recusar, o gesto já tocou e nada mais aparece; o motivo vai ao registro do HUD (`:294-298`).
- Limiar: quando o tempo de ida e volta passa do tempo até o impacto, o efeito sai atrasado em relação à lâmina. No Golpe Furioso acelerado, isso é 0,31 s (ver o exemplo).
- O dano é do servidor sempre (`CLAUDE.md`, decisões fixas). Nada de efeito no cliente decide acerto.

## 5. Custo por quadro

- Regras do `vfx-specialist` (`.claude/agents/vfx-specialist.md`): teto de partículas e de vida, nada vivo no fim, medir com 10 cópias, respeitar as opções de gráficos.
- Medidas existentes (#186): 10 heróis com dois sinais de buff, quadro de 9,56 para 9,89 ms; 10 Combos de área, 9,77 para 10,33 ms; nenhum nó, partícula ou luz sobrando. #185: Golpe Giratório com 72 lâminas no Alto e 36 no Baixo.
- Ponto cego: **sobreposição**. Se a recarga for menor que a duração do efeito, o mesmo herói tem dois efeitos ao mesmo tempo; com N heróis, 2N.
- Orçamento por quadro do cliente com muitos jogadores: não definido; é de `multiplayer-netcode-performance` (lado cliente) e do arquiteto.

## 6. Referências de mercado

> Legenda: `(trecho)` = fonte lida só pelo trecho da busca no relatório de pesquisa; não sustenta sozinha uma recomendação. `(C)` = relato ou fórum.

| Jogo / autor | Época | O que fez | O que deu errado ou limite | Fonte |
|---|---|---|---|---|
| Super Smash Bros. (Sakurai) | Moderno (coluna de 2015; vídeo de 2022) | Pausa de impacto proporcional ao dano, com ajuste por golpe, teto e vibração do alvo | Não aumentou mais por causa de terceiros na luta | [F2] (B, lida); [F8] (B, trecho) |
| League of Legends (Riot) | Moderno (2017, 2021) | Guia de efeitos: clareza primeiro, hierarquia, área igual ao acerto; revisões de efeito de campeões antigos | Efeito que não bate com a área foi a maior queixa | [F3] (A, lida); [F4] (A, trecho) |
| Street Fighter V (Capcom) | Moderno (2016+) | Preparação, quadros ativos e recuperação publicados por golpe | — | [F5] (A, trecho) |
| Vlambeer (Nijman) | Moderno (2013) | Palestra mostrando um jogo de tiro simples ganhando sensação com tremor, recuo, clarão e outros realces | O excesso também cansa (Hipótese) | [F6] (A, trecho) |
| Guild Wars 2 | Moderno (2013) | Fim do "culling"; exibição em níveis para multidão | Antes, inimigos invisíveis em batalha | Pesquisa 05 [19] |

Números de pausa de impacto de jogos de luta citados em blogs (ex.: 8, 12 e 15 quadros por força) não foram confirmados em fonte A: **Hipótese**, não usar como valor.

## 7. Padrões e antipadrões

Padrões: impacto num quadro só, com tudo junto; preparação legível para o adversário; área desenhada igual à da regra; forma própria por habilidade; nível de detalhe por quantidade; resposta local só de gesto; medir com 10 cópias e na velocidade real.
Antipadrões: número no clique; efeito que tapa alvo, número ou objetivo; pausa que atrasa o estado real; tremor em todo golpe; efeito maior que a área; testar só com um cliente; regra que mora só no cliente.

## 8. O que esta skill não diz

Valores de pausa, intensidade de tremor, volume, estilo de som, ou que eles entrem: é identidade visual e sonora (categoria A). A skill prepara a pergunta com as medidas.

## 9. Fontes externas (pesquisa de 2026-12-09)

| Nº | Título | Autor / organização | URL | Época | Grau | Leitura | Usada para |
|---|---|---|---|---|---|---|---|
| F1 | Game Feel: The Secret Ingredient | Steve Swink (Gamasutra / Game Developer) | https://www.gamedeveloper.com/game-platforms/feature-game-feel---the-secret-ingredient- | Nov/2007 (livro 2008) | A | trecho | Definição de game feel e componentes (entrada, resposta, contexto, acabamento, metáfora, regras) |
| F2 | Thoughts on Hitstop (coluna Famitsu vol. 490, tradução) | Masahiro Sakurai; tradução Source Gaming | https://sourcegaming.info/2015/11/11/thoughts-on-hitstop-sakurais-famitsu-column-vol-490-1/ | 2015 | B (tradução de fã de texto do autor) | lida | Pausa de impacto: proporção ao dano, teto, terceiros, vibração |
| F3 | Clarity in League | Riot Games (dev blog) | https://www.leagueoflegends.com/en-us/news/dev/clarity-in-league/ | 12/03/2021 | A | lida | Clareza primeiro, hierarquia, área = acerto, aviso sonoro, silhueta |
| F4 | League's VFX Style Guide (PDF) | Riot Games | https://nexus.leagueoflegends.com/wp-content/uploads/2017/10/VFX_Styleguide_final_public_hidpjqwx7lqyx0pjj3ss.pdf | 2017 | A | trecho (a página do artigo redireciona) | Efeito comunica espaço, força e função sem poluir |
| F5 | SF Seminar (dados de quadro) | Capcom (Capcom Fighters Network) | https://game.capcom.com/cfn/sfv/column/131432?lang=en | c. 2016 | A | trecho | Preparação, quadros ativos, recuperação |
| F6 | Vlambeer co-founder shares advice on building better action games ("The Art of Screenshake") | Game Developer, sobre palestra de Jan Willem Nijman | https://gamedeveloper.com/design/vlambeer-co-founder-shares-advice-on-building-better-action-games | 2013 | A (palestra do desenvolvedor; vista pelo relato) | trecho | Realces somados mudam a sensação |
| F7 | Attention Overload: Creating Readable VFX | GDC Vault | https://gdcvault.com/play/1034360/Attention-Overload-Creating-Readable-VFX | Recente (ano não conferido) | A | trecho | Leitura de efeitos com muita coisa na tela |
| F8 | Sakurai's latest game dev video features 8 'hit stop' techniques | GoNintendo | https://www.gonintendo.com/contents/13581-sakurai-s-latest-game-dev-video-features-8-hit-stop-techniques | 2022 | B | trecho | Técnicas de pausa de impacto (vibração por direção) |

Da pesquisa 05: [1] (trecho) e [2] (Gambetta: predição e compensação de latência), [19] (GW2, níveis de exibição). As buscas usaram só termos genéricos, sem citar o projeto.
