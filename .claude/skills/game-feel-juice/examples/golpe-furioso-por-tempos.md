# Exemplo trabalhado — o Golpe Furioso (907) do Dark Knight pelos tempos reais

> Análise feita com esta skill sobre o que já está no jogo (#185, #186), lendo o código em 2026-12-09 e as medidas gravadas no relatório de #186. **Não é regra nem proposta de regra**; nada foi rodado nesta análise. Termina em perguntas para o Diretor. `C/` = `Client/Scripts/`; `P/` = `Server/src/MuClassicEvolution.Server.Persistence/`.

## 1. O que a regra e o clipe dizem

| Item | Valor | Onde |
|---|---|---|
| Tipo, nível, MP, AG, recarga base | Área em volta, nível 170, 20 MP, 20 AG, 1.500 ms | `P/SkillCatalog.cs:138` |
| Recarga real | base × máx(0,5; 1 − AGI/100): no piso (AGI ≥ 50) fica 750 ms | `P/CombatFormulas.cs:212-213`; cópia no cliente `C/Game.Skills.cs:178` |
| Área | raio de 60 unidades = 7,2 m | `Server/src/MuClassicEvolution.Server.Host/MonsterWorld.cs:7-11` |
| Clipe e impacto | `SkillRage`, 1,2 s; bate aos 0,50 s (fração 0,4167): "o peso do golpe está nessa espera" | `P/AnimationRules.cs:20-23,56` |
| Velocidade | duração ÷ janela, entre 0,85× e 1,8× | `P/AnimationRules.cs:27,37-41`; `C/Game.cs:1461,1473` |
| Corte | andar ou outro golpe cortam a partir de 55% do clipe | `C/Game.cs:51`; `C/Game.Skills.cs:752-764` |
| Rastro de lâmina | de 31% a 49% do clipe | `C/Game.Skills.cs:797` |
| Efeito | clarão pequeno e baixo e onda no chão em 0 s; fendas até a borda em 0,3 s; labaredas e lascas de 0,1 a 0,9 s; esfria de 0,8 a 1,3 s | `C/Effects/RagefulBlowVfx.cs:9-18,27` |

## 2. Tabela de tempos (calculada a partir do código)

| Agilidade | Janela (s) | Velocidade | Clipe toca (s) | Até o impacto (s) | Corte a partir de (s) | Rastro (s) | Efeitos vivos ao mesmo tempo (1,3 s ÷ janela) |
|---|---|---|---|---|---|---|---|
| 0 (teórico) | 1,500 | 0,85× (piso) | 1,41 | 0,59 | 0,78 | 0,44–0,69 | 0,9 |
| 25 | 1,125 | 1,07× | 1,13 | 0,47 | 0,62 | 0,35–0,55 | 1,2 |
| ≥ 50 (o caso real num personagem de nível 170) | 0,750 | 1,60× | 0,75 | **0,31** | 0,41 | 0,23–0,37 | **1,7** |

Medido dentro do jogo na cópia de teste, a 1,00× (`Documentation/Reports/2026-12-08_habilidades_bk_juntas/medidas.txt:109-119`): o efeito nasceu 0,517 s depois do clique, na fração 0,431 do clipe (a meta é 0,4167; a diferença cabe em um quadro); a ponta da espada ficou a 0,21 m da forma; o herói voltou ao parado; depois do golpe havia 1 efeito vivo com 84 partículas, 1 luz e 10 chamadas de desenho. **Não há medida na velocidade real (1,6×)** nem de 10 Golpes Furiosos juntos.

## 3. Leitura pela skill

**Três tempos.** A preparação é longa de propósito (a espada sobe e segura) e é a parte mais "MU" do golpe. Na velocidade real ela cai de 0,50 s para 0,31 s: o contraste continua, mas mais curto. Conferir no filme a 1,6× é o primeiro pedido.

**Impacto.** Dano, número e efeito saem juntos no quadro do contato, nunca antes (`C/Game.Skills.cs:766-787`); clarão pequeno e baixo, que não cobre o corpo. **Faltam**: som (não existe nenhum no jogo), reação do alvo jogador (só a linha de texto `WorldPvpService.cs:129-130`), pausa de impacto e tremor (não existem). Com isso, o peso fica todo na espera da espada e nas fendas.

**Latência.** Até o impacto há 0,31 s. Se o tempo de ida e volta ao servidor passar disso, o efeito sai na resposta, depois da lâmina tocar o chão (`:769-770`). O projeto nunca mediu RTT (pesquisa 05, pergunta 8); o limiar a vigiar para este golpe é **0,31 s**.

**Quem vê o quê.**

| Quem | Vê o gesto | Vê o efeito | Vê o dano |
|---|---|---|---|
| Quem bate | Sim, no clique | Sim, no impacto | Sim |
| Monstro atingido | — | Estouro pequeno em cada atingido (até 12) | Número e tranco |
| **Jogador atingido** (Ctrl no mundo aberto; sozinho no Chaos Castle e no cerco, #106) | **Não**: na tela dele o Dark Knight só anda ou fica parado (`C/Game.Players.cs:210-251`) | **Não** | Linha "te atacou com Golpe Furioso: −SD −HP" |
| Quem está do lado | Não | Não | Não |

Em PvP, a habilidade de área mais vistosa do Dark Knight é invisível para quem apanha. A leitura do adversário pelo gesto e pela cor, que a diretriz competitiva pede, hoje não é possível com nenhuma habilidade.

**Multidão e custo.** No caso real, cada Dark Knight mantém 1,7 efeitos vivos em média, cada um de até 7,2 m de raio no chão. Dez Dark Knights num cerco: cerca de 17 efeitos de fendas e fogo sobrepostos, sem medida de custo (#186 mediu 10 Combos e 10 buffs, não este). Pergunta de leitura: o selo, os interruptores e os números continuam visíveis por baixo? (Pela regra do `vfx-specialist`, isso se mede com filme.)

**Honestidade da área.** As pontas das fendas ficam no raio da regra (`RagefulBlowVfx.cs:16`), e o cliente só procura alvos até 6,8 m (`C/Game.Skills.cs:25`) contra 7,2 m do servidor: quem está entre 6,8 e 7,2 m é atingido sem o cliente ter contado com ele. Diferença pequena; registrar.

## 4. O que dá para concluir e o que não

- Conclui-se: o golpe cumpre a #126 e a #186 no tempo do impacto; o peso depende só de imagem; o adversário não lê nada.
- Não se conclui sem medida: se o golpe "pesa" a 1,6× (filme), o custo de 10 juntos (medida), o atraso por latência (RTT), se o efeito tapa o objetivo no cerco (filme com muitos jogadores).

## 5. Perguntas para o Diretor (identidade: categoria A, uma por vez, pela `decisao-estrategica`)

1. O adversário deve ver o gesto e o efeito das habilidades de quem o ataca? (Exige o servidor avisar a ação aos vizinhos; pendência registrada na #126.)
2. O combate ganha som agora ou depois das mecânicas? Se ganhar, de onde vem o som (próprio, gerado, biblioteca de licença livre)? Origem e licença por `ip-independence`.
3. Pausa de impacto e tremor de câmera: entram? Só no próprio herói e só em golpes fortes, ou em nenhum?

## 6. Encaminhamentos técnicos (B)

| Item | Para quem |
|---|---|
| Filme do Golpe Furioso a 1,6× e com 10 cópias; custo | `vfx-specialist` |
| Medir RTT e atraso clique → efeito (p50/p95) | `multiplayer-netcode-performance` + `telemetry-analytics` |
| Desenho da mensagem "ação de jogador vizinho" (se o Diretor quiser) | `software-architect` e `backend-multiplayer-engineer` |
| Alcance 8,4 m no servidor × 2,4–3,6 m no cliente (golpes de arma) | `server-authority-anticheat` |
