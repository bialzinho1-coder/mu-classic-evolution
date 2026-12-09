# Design de MMORPG — fundamentos

Leia ao montar uma ficha ou ao escolher para qual skill encaminhar uma parte da análise. O que é "do projeto" foi conferido em 2026-12-09; o que é de outro jogo vem das pesquisas `Documentation/Research/Competitivo/01` a `04`, com o número da bibliografia (ex.: 04 [56] = pesquisa 04, item 56).

## 1. Mapa da biblioteca: qual skill usar para quê

| Assunto da proposta | Skill | Observação |
|---|---|---|
| Qualquer ideia nova (filtro, ficha, 16 passos) | `mmorpg-game-design` | Esta |
| Como é no MU original | `pesquisar-mecanica-mu` | Procedimento; não refazer pesquisa já registrada |
| Como outro jogo faz (método e fonte) | `competitive-benchmarking` | Porta da pasta `Research/Competitivo/` |
| PK, zona segura, penalidade de morte, spots, recompensa por cabeça, caravana | `competitive-pvp` | |
| TTK, burst, sustain, matriz 1x1/grupo/massa, efeito de equipamento no PvP | `pvp-balancing` | |
| Habilidade, classe, controle, cura, buff | `combat-design` | |
| Cerco, dono, imposto, Lord Mix | `castle-siege` | |
| Guilda, aliança, guerra, hostilidade, território | `guild-territorial-warfare` | |
| Boss, invasão, Blood Castle, Devil Square, Chaos Castle | `world-bosses-events` | |
| Ranking, temporada, arena, duelo, título, rating | `ranking-matchmaking` | Nada disso aprovado |
| Nível, XP, pontos, missões, party, tempo até o teto | `classic-progression` | |
| Aprimoramento, joias, Excelente, Ancient, asas, drop, raridade | `itemization-design` | |
| Zen, torneira/sumidouro, troca, loja pessoal, inflação, dupe, bots | `mmorpg-economy` | |
| Item ou serviço pago | `game-monetization` | |
| Funil do novato, rivalidade, obrigações diárias, catch-up, métricas de retenção | `player-retention` | |
| Sensação do golpe, câmera, som, leitura do efeito | `game-feel-juice` | |
| Rede, tick, latência, carga | `multiplayer-netcode-performance` | |
| Trapaça, autoridade do servidor | `server-authority-anticheat` | |
| Transação, concorrência, duplicação, migração | `database-persistence` | |
| Relógio, fuso, estados de evento, reinício | `event-scheduling` | |
| O que registrar e como ler | `telemetry-analytics` | Hoje só `ILogger` |
| Roteiro de playtest, simulação, teste de carga | `pvp-playtesting` | |
| Atualização, incidente, punição, GM | `live-operations` | |
| Referência × cópia, nomes, licença | `ip-independence` | |
| Planejar, implementar, revisar, documentar | `planejar-funcionalidade`, `implementar-funcionalidade`, `revisar-codigo`, `revisar-seguranca`, `testes-automatizados`, `atualizar-documentacao` | Procedimento |
| Levar decisão ao Diretor | `decisao-estrategica` | Uma por vez, sete pontos |

## 2. Conceitos com definição operacional

| Conceito | Definição operacional | Como verificar |
|---|---|---|
| Categoria A × B | B: igual ao original, coberto pelo padrão; A: desvio, escolha onde o original não resolve, sistema novo, progressão, combate | `GOVERNANCA.md` §2; na dúvida, A |
| Camada de progressão | Qualquer coisa que o jogador acumula para ficar mais forte e que precisa de tela, moeda ou regra própria (nível, pontos, frutas, aprimoramento, asas…) | Listar antes e depois da proposta (`classic-progression`) |
| Interação | Ação que exige dois jogadores ou mais (troca, loja, party, disputa, guerra) | Contar eventos por dia; hoje só log de troca e loja em `ILogger` |
| Competição significativa | Disputa com ganho e perda reais para ambos os lados e motivo para o perdedor voltar | Retenção do perdedor (pesquisa 01, pergunta 13) |
| Concentração de poder | Fração do recurso (castelo, spot, riqueza, itens +15) nas mãos dos X% do topo | Gini (04 [79]); donos por semana (01) |
| Sustentabilidade técnica | A regra roda no servidor autoritativo, com teste, sem depender de algo que ele não confere | Auditoria F e H-11, H-12 |
| Hipótese × Confirmado | Confirmado tem fonte; o resto é Hipótese | `CLAUDE.md`, regras de qualidade |

## 3. Clássico × moderno, na prática

| Situação | Como escrever |
|---|---|
| "No MU tem X" | Dizer a versão: 97d/99i (referência, #4) ou moderno (Season N). Fonte via `pesquisar-mecanica-mu` |
| Sistema que só o MU moderno tem (Master Level, Gens, Illusion Temple, sockets modernos, talismã de loja) | Não é padrão aprovado. Master Level é proibido (#8). Os outros, se propostos, são A |
| Outro jogo | Época (clássico ou moderno) + pesquisa + nº. Ex.: "UO clássico (2000): Trammel dobrou a população, 02 [1][4]" |
| Servidor privado de MU | Só como "prática de servidores privados", grau C (pesquisa 04, convenções) |

## 4. Referências de mercado que mais pesam no filtro

> Legenda: `(trecho)` = fonte lida só pelo trecho da busca no relatório de pesquisa; não sustenta sozinha uma recomendação. `(C)` = relato ou fórum.

| Jogo | Época | O que fez | O que deu errado | Reação | Fonte |
|---|---|---|---|---|---|
| Ultima Online | Clássico (1997–2000) | PvP aberto sem freio | Afastava mais de 70% dos novatos | Trammel (2000); população dobrou | 02 [1][4]; 04 [83][84] |
| WoW | Moderno (MoP 2012–2014) | Atributo de PvP subindo a cada patch | Escalada sem fim | Zerado e removido | 03 [5][6] |
| Black Desert | Moderno (2016, 2023) | Itens da loja vendáveis por moeda; proteção de aprimoramento paga | Protestos de pay-to-win | Mantido; estúdio admite "mais P2W" (2023) | 04 [54][55][56] (trecho: [55][56]) |
| Lineage Classic | Moderno (2026) | Portões extras "para dividir a defesa" | Monopólio de 3 castelos | Sem resposta noticiada | 01 [9] |
| Albion | Moderno (2020) | Teto de 300 por aliança | Contornado; abandonado em 6 dias | Custo crescente por território | 01 [13][14] |
| Riot / Blizzard HotS | Moderno | Decisão de balanceamento com dado estratificado, jogo e opinião | — | Padrão mantido | 03 [64][68] |
| Silkroad | Clássico (até 2011) | Triângulo mercador/caçador/ladrão | Papel sem gente; sistema morreu | Profissão de Mercador apagada | 02 [40] |
| RuneScape | Clássico (2007–2011) | Fim da troca livre contra bots | Comunidade derrubou | Referendo; troca voltou | 04 [61][62] (trecho) |

## 5. Padrões e antipadrões para o filtro

- **Padrão — decidir com dado, jogo e opinião juntos** (03, padrão 17): a pergunta 9 ("é divertida?") só sai de Hipótese com playtest.
- **Antipadrão — "creep"** (03, antipadrão 18): cada novidade um pouco mais forte; pesa nas perguntas 6 e 7.
- **Antipadrão — remendo que escala** (03, antipadrão 2): pesa na 8 e na 1.
- **Antipadrão — mudança "neutra" que favorece o maior** (01, A5): teste mental obrigatório na pergunta 7.
- **Antipadrão — restrição dura que a comunidade derruba** (04, antipadrões): pesa na 2.
- **Padrão — gradiente de risco por lugar** (02, padrão 3): resposta comum à tensão entre perguntas 1 e 4 (PvP × novato).
- **Antipadrão — vender proteção ou chance de aprimoramento** (04, antipadrões): qualquer proposta de loja passa por `game-monetization`.

## 6. Fontes

Pesquisas 01 (resumo, seção 4), 02 (resumo, seção 4), 03 (resumo, seção 5), 04 (resumo, seções 5 e 6). Documentos: `FLUXO_DE_DESENVOLVIMENTO.md`, `GOVERNANCA.md`, `EQUIPE.md`, `CLAUDE.md`. Nenhuma fonte externa nova nesta skill.
