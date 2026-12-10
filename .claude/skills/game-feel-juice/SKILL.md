---
name: game-feel-juice
description: Avaliar e desenhar a sensação do golpe no MU Classic Evolution - antecipação, impacto e recuperação, dano no quadro do golpe, pausa de impacto, tremor, clarão e som, legibilidade em PvP e em multidão, resposta local × dano do servidor e custo por quadro. Use ao criar ou revisar um golpe, uma habilidade, um efeito ou uma animação de ataque, e ao julgar se um combate "pesa" e se lê.
user-invocable: false
---

# game-feel-juice — a sensação e a leitura do golpe

## Identificação

| Campo | Valor |
|---|---|
| Nome | `game-feel-juice` |
| O que é | Método para medir e julgar o tempo, o peso e a leitura de um golpe ou efeito no cliente, contra a regra do servidor e contra o PvP |
| Agentes responsáveis | `vfx-specialist` (efeito), `character-3d-specialist` (clipe), `mu-game-designer` (ficha da habilidade), `project-critic` (conferência), Game Director (pontos de chamada em `Game*.cs`) |
| Última revisão | 2026-12-09 |
| Versão | 1.5 |

## Finalidade

O MU é lembrado pelo ritmo do golpe. O projeto já acertou o essencial (o dano e o efeito saem no quadro em que a arma bate, #126, #185, #186), mas o "peso" depende de peças que não existem (som, pausa de impacto, reação do alvo) e o PvP depende de algo que falta por completo: **na tela de um jogador, o adversário não faz gesto de ataque**. Esta skill ensina a medir um golpe em números (tempo de preparação, impacto, recuperação, latência, custo), a julgar a leitura em PvP e em multidão, e a separar o que é sensação (cliente) do que é regra (servidor). Corpo, rig e pose são da skill `personagem-3d`; aqui só o tempo e a leitura.

## Use quando / Não use quando

Use quando:
- for criar ou revisar o clipe, o efeito ou o tempo de um golpe, habilidade, buff ou projétil;
- alguém disser "o golpe está fraco", "não dá para ver o que me acertou", "efeito demais";
- for decidir pausa de impacto, tremor de câmera, clarão ou som;
- for mexer em como o cliente espera a resposta do servidor antes de mostrar o dano.

Não use quando (vá para):
- corpo, rig, pegada, joelho, pose parada, corrida → `personagem-3d` (regras de pose e medidas);
- dano, alcance, área, recarga, controle como regra → `combat-design` e `pvp-balancing` (aqui só o que se vê);
- latência e envio de estado como rede → `multiplayer-netcode-performance`; conferência de alcance no servidor → `server-authority-anticheat`;
- origem e licença de som, textura ou modelo → `ip-independence`;
- teste com jogadores → `pvp-playtesting`.

## Estado no projeto

**Habilidades no clique (#193, só cliente; aguardando o Diretor ver no jogo):** a tecla 1–0 e o clique no atalho escolhem a habilidade; o botão direito no mundo usa; segurar repete (um pedido por vez; recusa espera 0,5 s, sucesso espera a recarga, cerca de 2 pedidos por segundo no pior caso); Ctrl + botão direito num jogador é PvP. O servidor valida cada golpe como antes.

**Golpe de área no ar (#198; aplicada, sem commit, aguardando o Diretor ver no jogo):** Golpe Giratório, Golpe Furioso e as outras habilidades em volta do personagem tocam animação e efeito mesmo sem ninguém na área, como no original (`C/Game.Skills.cs:530-564`; dentro da cidade, com a área vazia, nem a animação toca: `:540-547`, #199); sem alvo não há número de dano nem fecho de Combo.

Aprovado: **#126** (clipes curtos de preparação, golpe e recuperação; golpe cabe no intervalo do ataque; dano no quadro do golpe), **#168** e **#184** (Dark Knight como base de movimento), **#179** (posturas por arma), **#183** (`vfx-specialist`), **#185** (biblioteca de efeitos, rastro de lâmina, Golpe Giratório e Golpe Furioso), **#186** (as onze habilidades do Dark Knight com clipe e efeito próprios, ponto de impacto por clipe).

Implementado (conferido em 2026-12-09; `C/` = `Client/Scripts/`, `P/` = `Server/src/MuClassicEvolution.Server.Persistence/`):

| Peça | Onde |
|---|---|
| Ponto de impacto: 32% do clipe; Golpe Furioso 0,50 s de 1,2 s | `P/AnimationRules.cs:17,23` |
| Velocidade do golpe para caber no intervalo, entre 0,85× e 1,8× | `P/AnimationRules.cs:27,37-41`; uso em `C/Game.cs:1501-1521` |
| Clipe por habilidade e queda para o genérico | `P/AnimationRules.cs:52-94` |
| Gesto toca no clique, antes da resposta; efeito e número saem no quadro do impacto ou na resposta, o que vier depois; nunca adiantado | `C/Game.Skills.cs:477-497,966-987` |
| Ponto a partir do qual andar ou o ataque automático pode cortar o golpe: 55% | `C/Game.cs:51,933`; `C/Game.Pvp.cs:32`; `C/Game.Skills.cs:952-964` |
| Janela do rastro de lâmina por clipe | `C/Game.Skills.cs:990-1002`; `C/Effects/WeaponTrail.cs` |
| Efeitos próprios do Dark Knight; clarões curtos com luz só em qualidade alta | `C/Effects/` (`RagefulBlowVfx.cs`, `TwistingSlashVfx.cs`, `DeathStabVfx.cs`, `WeaponStrikeVfx.cs`, `HeroBuffVfx.cs`, `ComboVfx.cs`, `Vfx.cs`) |
| Medidas de #186: efeito nasce entre 32,6% e 43,1% do clipe; 10 heróis com buff: quadro de 9,56 para 9,89 ms; 10 Combos: 9,77 para 10,33 ms | `Documentation/Reports/2026-12-08_habilidades_bk_juntas/medidas.txt` (citado em #186) |

**Não existe** (busca em `Client/Scripts` por audio, sound, shake, hitstop, TimeScale; nenhum arquivo .ogg/.wav/.mp3 no cliente): **som** de qualquer tipo; **tremor de câmera**; **pausa de impacto**. Reação do alvo jogador ao golpe: só a linha de texto "X te atacou com Y" (`Server/src/MuClassicEvolution.Server.Host/WorldPvpService.cs:127-128`).

**Lacuna de PvP (lida no código):** os outros jogadores na sua tela só tocam parado, andar, correr e morte (`C/Game.Players.cs:13-16,210-251`); nenhum gesto de ataque ou de habilidade, e nenhum efeito do adversário. #126 já registrava como pendência: "os outros jogadores ainda não animam o ataque na sua tela (o servidor não avisa)".

Divergências e ressalvas registradas nas decisões: o servidor aceita os golpes de arma de até 8,4 m, enquanto o cliente anda até 2,4–3,6 m antes de soltar (#186: a regra nova é só do cliente); o tempo de recarga é recalculado no cliente (`C/Game.Skills.cs:183`, duplicação P-12 da auditoria); desde a **#190** (aplicada, aguardando o Diretor ver no jogo) a arma e o escudo aparecem no herói e a postura de duas mãos está em uso, com o instante do efeito preservado por clipe (`C/Game.Weapons.cs`, `Client/Assets/Models/Armas/aparencia.json`); a postura de duas espadas de #179 está na tabela, mas nenhuma arma a usa; a defesa com o escudo de lado segue sem pose própria.

Espera decisão do Diretor: som (origem, estilo e se entra agora, dado "mecânicas antes do visual"), pausa de impacto e tremor (identidade visual, A), mostrar o gesto do adversário (exige mensagem nova do servidor: protocolo, B técnico, mas muda o que o jogador vê; levar ao Diretor junto).

## Fundamentos

- **Três tempos**: antecipação (preparação legível), impacto (o quadro do contato) e recuperação (a parte que pode ser cortada). Em jogo de luta se chamam startup, active e recovery (Capcom, `references/fundamentos.md` [F5]).
- **O impacto é um quadro, não um momento vago**: dano, número, efeito, clarão e som no mesmo quadro (#126; `vfx-specialist`).
- **Peso** vem de contraste de tempo (espera antes, rapidez no golpe), de reação do alvo e de pausa curta no contato; pausa mais longa para golpe mais forte, com teto, e cuidado quando há terceiros na luta (Sakurai [F2]).
- **Legibilidade antes de beleza**: a atenção que um efeito pede deve ser proporcional à importância dele no jogo; a área desenhada tem de bater com a área real (Riot [F3][F4]).
- **Resposta local, verdade do servidor**: o gesto pode sair no clique; o dano só com a resposta (pesquisa 05 [1][2] (trecho: [1])).
- Detalhe, números e fontes: `references/fundamentos.md`.

## Procedimento

1. **Ficha**: abrir a ficha da habilidade (`Documentation/Habilidades/FICHAS_HABILIDADES_BK.md` para o DK) e a linha no catálogo do servidor (recarga, área, alcance). Produz: o que a regra diz.
2. **Tempos reais**: duração do clipe, fração do impacto (`AnimationRules`), velocidade com a recarga mínima e máxima, segundos até o impacto, ponto de corte, janela do rastro, duração do efeito. Produz: tabela de tempos (modelo no exemplo).
3. **Latência**: em que RTT o efeito passa a sair na resposta e não no impacto; o que o jogador vê se o servidor recusar. Produz: limiar em ms.
4. **Peso**: o que acontece no quadro do impacto (número, efeito, clarão, som, reação do alvo, pausa) e o que falta. Produz: lista "tem / não tem / proposta".
5. **Leitura**: pela câmera do jogo, de frente, lado e costas; do ponto de vista de quem é atingido; com 10 e com 50 jogadores. Distingue de outra habilidade pela forma, não só pela cor? Produz: notas e filme.
6. **Custo**: quadro com 10 cópias (padrão do `vfx-specialist`) e efeito sobreposto quando a recarga é menor que a duração do efeito. Produz: ms por quadro e contagem de partículas e luzes.
7. **Conferir** com `checklists/golpe-ou-efeito-novo.md`.
8. **Encaminhar**: regra → `combat-design`; protocolo (gesto do adversário) → Game Director e `software-architect`; identidade (som, pausa, tremor) → `decisao-estrategica`. Toda proposta de regra ou de identidade passa antes pelo filtro das dez perguntas (`mmorpg-game-design`).

## Como analisar

- **Proporção**: preparação ÷ golpe inteiro; impacto ÷ intervalo do ataque. Golpe mais forte pode ter preparação maior (o Golpe Furioso espera no alto, `P/AnimationRules.cs:20-23`).
- **Cadência real**: com a recarga no piso de 50%, o golpe toca acelerado; o efeito dura mais que a recarga? Quantos ficam na tela ao mesmo tempo?
- **Quem vê o quê**: quem bate, quem apanha, quem está do lado. Hoje só quem bate vê o gesto.
- **Ruído**: em multidão, o efeito tapa o alvo, o número de dano ou o selo do cerco?
- **Honestidade da área**: o desenho cobre exatamente a área da regra (60 unidades = 7,2 m de raio, `Server/src/MuClassicEvolution.Server.Host/MonsterWorld.cs:7-11`)?
- **Comparar alternativas** pela tabela de tempos e pela lista de quem vê o quê, não por gosto.

## Boas práticas e erros comuns

| Erro | Por que acontece | O que fazer |
|---|---|---|
| Efeito ou número no clique | Parece responsivo | No quadro do impacto ou na resposta, o que vier depois (#126) |
| Julgar o golpe a 1,0× | É como o clipe foi feito | Medir também na velocidade real da recarga (até 1,8×) |
| Acrescentar pausa de impacto que congela o mundo | Funciona em jogo de luta | Num MMO com muitos jogadores, pausa só local e curta; terceiros podem bater durante (Sakurai [F2]); decisão A |
| Diferenciar habilidades só pela cor | Rápido | Forma e movimento próprios (`vfx-specialist`); daltonismo e multidão |
| Efeito maior que a área | Fica bonito | Bater com a regra; área falsa engana (Riot [F3]) |
| Esquecer o adversário | O teste é sempre do próprio herói | Testar com dois clientes; registrar a lacuna dos `OtherPlayer` |
| Tratar regra de cliente como regra do jogo | O cliente anda até 2,4 m | O servidor aceita 8,4 m (#186): `server-authority-anticheat` |
| Usar som ou efeito de outro jogo "de referência" | Atalho | Proibido; origem e licença por `ip-independence` |

## Riscos

| Risco | Sinal que antecipa |
|---|---|
| PvP ilegível: o jogador morre sem ver o que o acertou | Queixas "do nada"; vítima só lê o chat |
| Ruído em massa no cerco | Quadro acima do orçamento com muitos efeitos; selo e alvo invisíveis |
| Efeito atrasado com latência alta | RTT acima do tempo até o impacto (0,31 s no Golpe Furioso acelerado) |
| Golpe sem peso por falta de som e reação | Testadores descrevem o combate como "leve" ou "de papel" |
| Custo por efeito sobreposto | Recarga menor que a duração do efeito |
| Comercial: o "feel" do MU é a promessa do projeto; sem ele, a comparação com o original pesa | Primeira impressão em playtest (`pvp-playtesting`) |

## Qualidade, aceitação e métricas

Pronto quando: a tabela de tempos está medida (não estimada) na velocidade mínima e máxima; o impacto bate com o quadro do dano; a leitura foi conferida pela câmera do jogo de quem bate e de quem apanha; o custo com 10 cópias está medido; o que falta (som, pausa, gesto do adversário) está listado como pendência ou decisão; nada mudou a regra. Métricas para depois (pedir à `telemetry-analytics` e ao playtest): atraso entre clique e efeito (p50/p95) por RTT; fração de golpes cujo efeito saiu na resposta e não no impacto; tempo de quadro p99 em cenas com N jogadores; respostas de playtest "vi o que me matou?".

## Arquivos de apoio

- `references/fundamentos.md` — leia ao desenhar ou julgar: os três tempos, peso, pausa, tremor, clarão, som, legibilidade, latência, custo, referências e fontes externas com grau.
- `examples/golpe-furioso-por-tempos.md` — leia antes da primeira análise: o Golpe Furioso (#186) com os tempos reais do clipe e do efeito.
- `checklists/golpe-ou-efeito-novo.md` — use para conferir cada golpe ou efeito novo.
- `checklists/validacao.md` — confira a entrega feita com a skill.

## Fontes

- Decisões #126, #168, #179, #183, #184, #185, #186 (linhas `| N |` de `DECISIONS.md`); `Documentation/Reports/2026-12-08_habilidades_bk_juntas/medidas.txt`; agentes `vfx-specialist` e `character-3d-specialist`; skill `personagem-3d`.
- `Documentation/Research/Competitivo/05_engenharia_multijogador_competitivo.md` §1 item 5 e 7, §2(a), [1][2][19] (trecho: [1]).
- Fontes externas novas (2026-12-09), em `references/fundamentos.md` §9.

## Histórico

| Data | O que mudou | Por quê |
|---|---|---|
| 2026-12-09 | Criação (v1.0) | Missão da biblioteca de skills; tema sem relatório de pesquisa próprio |
| 2026-12-09 | Versão 1.1: (trecho)/(C) nas citações de pesquisa e legenda em `references/fundamentos.md`; filtro das dez perguntas no procedimento e na checklist | Revisão do `project-critic` de 2026-12-09 (`Documentation/Reports/2026-12-09_biblioteca_skills/CRITICA_BIBLIOTECA.md`) |
| 2026-12-09 | Versão 1.2: armas e escudos no herói e postura de duas mãos em uso | Decisão #190 |
| 2026-12-09 | Versão 1.3: Citações `arquivo:linha` recalculadas a partir do último commit (comparação linha a linha, sem deslocar duas vezes), cobrindo o código das #189 a #192 sem commit; nenhum texto mudou | Decisão #192 (aplicada, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
| 2026-12-09 | Versão 1.4: "Estado no projeto" com as habilidades no clique (#193: a tecla escolhe, o botão direito usa, segurar repete); citações `arquivo:linha` recalculadas a partir do último commit, cobrindo o código das #193 a #196 sem commit (duas armas, habilidades no clique, lojas); as que caíram em linha mudada foram conferidas à mão | Decisões #193 a #197 (aplicadas, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
| 2026-12-09 | Versão 1.5: "Estado no projeto" com o golpe de área no ar (#198) e a recusa do golpe no ar na zona segura (#199, `ClassicSkills.AirCastProblem`); citações `arquivo:linha` recalculadas a partir do último commit (`5808e45`), cobrindo o código da #198 e da #199 sem commit (`SkillService.cs`, `ClassicSkills.cs`, `Game.Skills.cs`) | Decisões #198 e #199 (aplicadas, aguardando o Diretor ver no jogo); `Documentation/Skills/MANUTENCAO.md` §2, código citado mudou |
