# Crítica — lote 3 dos efeitos do BK (Defesa 911, Fortaleza Maior 909) e a folha refeita do Golpe Mortal

Crítico do Projeto, 2026-12-08. Conferi só lendo código, medidas e filmes. Não abri o Godot e não alterei nada.
Os quadros que eu mesmo tirei (ffmpeg) estão em `C:\tmp\critico_efeitos\lote3\`.

Palavras do Diretor: "Quero já deixar as magias do BK pronta com animação e efeitos". Perguntado se o movimento próprio de cada habilidade entra junto com o efeito: "Sim os dois juntos".

```
VEREDITO GERAL: APROVADO COM RESSALVAS
  Lote 3 (Defesa e Fortaleza): APROVADO COM RESSALVAS
  Folha refeita do Golpe Mortal: APROVADO COM RESSALVAS
```

## O QUE CONFERI

**Datas.**
- Código: `HeroBuffVfx.cs` é de 19:16:46.
- Filmes do lote 3: feitos entre 19:17 e 19:25. Todos são mais novos que o efeito.
- `Game.Skills.cs` e o DLL foram salvos de novo às 20:20. O fluxo dos buffs nesse arquivo foi lido na versão atual (linhas 392-465).
- Mortal: o código mudou às 20:20:14. Foram refilmados lado, frente, costas e os três com vizinhos (20:41-20:52). As tomadas `lado_baixo`, `lado_medio`, `longe` e `morto` são das 19:00, da versão antiga: as folhas delas foram regeradas às 20:54 a partir dos quadros velhos.

**Código lido.**
- `HeroBuffVfx.cs`:
  - Launch: Defesa = placa curva de 110°, 1,25 m de altura, 0,78 m à frente, subindo em 0,12 s, com fio na borda, clarão e 8 fagulhas. Fortaleza = três anéis que sobem do chão ao peito, anel no chão e 14 faíscas.
  - Hold: Defesa = placa com força 0,2 e um brilho que corre por ela a cada 1,6 s. Fortaleza = anel fino no chão que bate "lub-dub" a cada 2,4 s.
  - `Gate`: apaga o sinal em 0,2 s quando o tempo acaba ou o herói morre, e tira o nó da cena.
- `CastBuffAsync`, `StartBuffGesture` e `ShowHeroBuffAsync`: o gesto começa no clique; o lançamento e o sinal saem no 32% do gesto (`ReachImpactAsync`); o sinal lê `_dead ? 0 : (_fortitudeUntil | _buffUntil) - _clock`.

**Medidas do especialista que conferi contra os filmes.**
- O lançamento nasce em 33,4% do clipe (quadro 27). O gesto `Buff` toca a 0,85 de velocidade.
- Fim da Defesa (4 s): o buff acaba no quadro 245 e o sinal some no 257 (0,20 s). Na folha `fim`, a placa existe em +3,60 s e não existe mais em +4,12 s.
- Morte: o buff acaba no quadro 66 e o sinal some no 79 (0,22 s). Na folha `fortaleza_morto`, nada sobra no herói caído (+1,0 a +2,5 s).
- Custo: com 10 heróis e os dois sinais, o quadro vai de 9,56 para 9,89 ms (p95 11,02), com 40 desenhos e sem partícula no sinal. É desprezível.

**Quadros que eu tirei.**
- `b_defesa_lado/costas/lado_baixo`, `b_fortaleza_lado`.
- As folhas `ativo`, `comparar`, `fim`, `morto` e `lado_a_lado_buffs`.
- Mortal: `lado_a_lado_estocadas_frente/costas` e `folha_golpe_mortal_lado` (refeitas).

### O que você pediu para julgar

| Ponto | Visto |
|---|---|
| O gesto trava o herói mais do que deve? | Não. A trava é a mesma dos golpes (`ActionLocksMovement` até 55% do clipe): cerca de 0,6 s num gesto de 1,1 s. A proteção vale desde o clique (o servidor e o `_buffUntil` são acertados antes do efeito); só o desenho espera 0,35 s. Na folha `ativo`, o herói anda e ataca com a placa em +1,5 s e +3,0 s. |
| O sinal contínuo é discreto, mas lido na câmera do jogo? | Sim nos dois. A Defesa é bem visível, o que cabe num buff de 4 s. O anel da Fortaleza é fino e rosado, lido em todos os quadros de +1,2 a +6,4 s sem tapar o herói nem o monstro. |
| Some certo (fim e morte)? | Sim (números acima, conferidos nas folhas `fim` e `morto`). |
| Distinto da Aura dourada e da Barreira de Alma? | Sim pela forma e pela cor (`comparar`): placa azul-aço e anel carmim contra o cilindro dourado e o anel azul no chão. Veja o leve L2 sobre a cor. |
| Qualidade Baixo e Médio | Iguais ao Alto nos meus quadros. O sinal não tem partícula nem luz, então não há o que cortar. |

## DEFEITOS GRAVES

Nenhum.

## DEFEITOS MÉDIOS

**M1 — A Defesa foi filmada sem escudo.**
- Pela ficha 1, a Defesa só existe com escudo ("escudo com a opção Skill").
- Em todas as tomadas do lote 3 e da prova junta, o herói tem só a espada:
  - `buff_defesa_ativo.mp4`, quadro 27 em diante;
  - `junto_defesa_lado.mp4`, quadros 30 a 43.
- Por isso, o que o jogador vai ver de verdade não foi mostrado: escudo no braço mais a placa a 0,78 m à frente. Pode sobrar placa demais, ou a placa pode atravessar o escudo quando o herói vira.
- Sugestão: refilmar lado e costas com um escudo equipado.

**M2 — O sinal da Fortaleza mostra menos do que a regra dá.**
- A regra dá a Fortaleza à party perto (#85). A ficha 9 lista como "Falta: a aura nos membros da party".
- Nesta entrega, só quem lança vê o sinal, e só em si mesmo.
- O coordenador declarou que isto está fora do efeito (falta a mensagem do servidor). Concordo que é do servidor, mas a ficha não fecha sem isso. Não deixe o Diretor achar que a Fortaleza "está pronta" por esta folha.

**M3 — Depois de morrer e voltar, a barra de status contradiz o efeito.**
- A HUD ainda mostra "Fortaleza" (o relógio não zera na morte), mas o anel não volta.
- O jogador vê o buff escrito sem o sinal.
- Foi declarado como fora do efeito. Listo porque o jogador percebe na hora.
- Sugestão: zerar `_fortitudeUntil`/`_buffUntil` em `_dead`, ou recriar o Hold na volta, conforme a regra do original. A ficha 1 diz que a Defesa termina com a morte. Para a Fortaleza, conferir no OpenMU.

## DEFEITOS LEVES

- **L1 — De lado, a placa da Defesa parece duas placas empilhadas.** Há uma "dobra" no meio da altura (`b_defesa_lado.jpg`, 4º e 5º quadros; folha `fim`, +1,02 a +3,60 s). Suponho que seja a grade de losangos vista de quina. De frente e de costas, lê como um escudo só.
- **L2 — A cor da Defesa é quase a cor da Barreira de Alma.** `Steel` é (0,5; 0,75; 1) e o anel da Barreira é (0,55; 0,75; 1) (`Game.Skills.cs:426`). O comentário do código ("nenhuma usa o azul da Barreira") não é verdade. Hoje a forma separa as duas, então fica como leve.
- **L3 — Itens da proposta da ficha 1 que não entraram:**
  - "brilho branco-azulado no escudo";
  - "pulsa a cada golpe absorvido".
  A ficha marca os dois como Hipótese. O pulso ao absorver seria a melhor leitura de "estou protegido".
- **L4 — Online, o gesto toca antes da resposta do servidor.** Se o servidor recusar, o herói faz o gesto sem efeito (há só a linha no log). Visto no código (`CastBuffAsync`, linha 400); não filmado.
- **L5 — O anel da Fortaleza é chato, a 0,04 m do pé.** Em rampa ou escada deve sumir pela metade dentro do chão. É suposição: não há tomada em terreno inclinado.
- **L6 — Restos depois da medida de custo.** O `custo.txt` diz "depois: raízes 10, vivas 10, nós 10" na medida 10x. Suponho que sejam as âncoras de teste do ajudante e não restos do efeito, mas não consegui provar.

## FOLHA REFEITA DO GOLPE MORTAL (908)

Conferido nas folhas `lado_a_lado_estocadas_frente.jpg` e `lado_a_lado_estocadas_costas.jpg` (+0,07 s) e em `folha_golpe_mortal_lado.jpg`.

**De frente e de costas, agora lê como a estocada mais forte.** Os dois anéis de vento no peito do alvo mais o cata-vento fazem um volume que nem a Estocada (clarão branco) nem o Empalar (coluna verde) têm. O que eu pedi no lote 2 está atendido.

**Ainda é estocada?** De lado, sim:
- a lança nasce na ponta da lâmina erguida e desce ao alvo (folha de lado, 0,00 a +0,07 s);
- a medida dá 0,29 m da ponta à forma (`junto_mortal_lado`).

De costas, a hélice vista de ponta virou um "alvo" de anéis violeta (estocadas_costas, quadro inferior esquerdo). Lê como impacto forte, menos como furo.

**Rodada anterior (lote 2):**

| Defeito | Estado | Detalhe |
|---|---|---|
| D1 (violeta lê como magia) | não corrigido | Segue para o Diretor. Os anéis deixaram o golpe mais "feitiço" ainda. |
| D2 (emaranhado de costas) | corrigido pela metade | Não é mais emaranhado; é um alvo de anéis. Lê melhor; não lê como furo. |
| D3 (vizinhos de lado) | não reconferido | `frente_vizinhos` mostra os fios brancos até os vizinhos. Continua simulação: o Mortal é `Basic` e não tem vizinhos hoje. |
| D4 (tomada "longe" com o alvo na sombra) | não corrigido | A tomada `longe` é das 19:01, anterior. |

**Novo leve, ML1.** As tomadas `lado_baixo`, `lado_medio`, `longe` e `morto` são da versão anterior aos anéis (19:00-19:01; o código é das 20:20). Baixo, Médio e "morre no meio" da versão atual não foram provados. O custo também não foi remedido (`custo.csv` é das 19:07).

## DA RODADA ANTERIOR (lote 1)

- L3 (clarão do acerto fixo a 1,0 m) e L4 (a forma não segue o alvo que andou): não reconferidos; nada no lote 3 mexe neles.
- N4 (anel do Descendente nas pernas do herói): agora o golpe sai a 3 casas. O anel ficou no alvo, longe do herói, em todas as tomadas juntas. Na prática, corrigido no caso normal.

## O QUE ESTÁ BOM E NÃO DEVE SER MEXIDO

- O sinal some em 0,2 s, tanto no fim quanto na morte, sem deixar nó vivo.
- Cada buff tem uma forma que diz o que ele faz: a placa é "escudo" e o anel que bate é "vida".
- Não há partícula nem luz no sinal contínuo; por isso o custo é zero com 10 heróis.

## IDEIAS PARA MELHORAR (ideias)

- **Defesa:** um piscar da placa (0,1 s, força 0,6) a cada golpe recebido enquanto ela vale. Dá ao jogador a prova de que o escudo segurou.
- **Fortaleza:** o lançamento é pequeno para uma "Maior" (anéis de 0,62 m contra as auras antigas de ~1,5 m). Um anel de chão que abre até o raio da party (onde ela pega os aliados) diria "isto vale para o grupo".
- **Mortal:** se o Diretor quiser menos "magia", trocar só a cor dos anéis para branco-vento (a ficha 10 propõe branco-esverdeado) e manter o violeta na hélice.

## NÃO CONFERI

- Defesa com escudo equipado (não há tomada).
- O fluxo online: todas as tomadas estão em "Modo offline".
- Mortal em Baixo e Médio, de longe e com morte, na versão atual (tomadas antigas).
- O anel da Fortaleza em terreno inclinado.
- O sinal em outro jogador ou num membro da party: declarado sem servidor.

## SÓ MELHORA COM CRÉDITO

Nada. Tudo aqui é malha própria e shader.

## DECISÃO DO DIRETOR NECESSÁRIA

- A cor do Golpe Mortal (D1, pendente desde o lote 2).
- Se a Fortaleza pode ser mostrada como "pronta" sem o sinal na party (M2), ou se espera o servidor.
- Identidade das duas: placa azul-aço para a Defesa e anel carmim que bate para a Fortaleza (categoria A, dele).

---

## Rodada 2 (lote 3 refilmado inteiro, build 21:13:58)

**Veredito: APROVADO COM RESSALVAS.** Não há defeito grave.

Datas: `medidas.txt`, linha 1, é o build 21:13:58; os mp4 são de 21:58 a 21:59. `HeroBuffVfx.cs` (21:12:34) é anterior ao build. A Defesa agora toca `SkillDefense` (32,6%).

| Defeito da rodada 1 | Estado | Prova |
|---|---|---|
| M1 — Defesa sem escudo | **não corrigido** (não há como filmar) | O jogo não desenha escudo no herói: `Game.cs:179` só procura `Weapon_*`, e o glb só tem `Weapon_Sword.002`. Vai como ressalva ao Diretor. Atenção: isto vai além do efeito. A Defesa nasce do escudo (ficha 1), e o jogador nunca vê o escudo que está usando. |
| M2 — Fortaleza sem sinal na party | não corrigido (servidor) | Segue declarado. |
| M3 — sinal sumia para sempre na morte | **corrigido** | `folha_buff_fortaleza_renascer.jpg`: anel até +0,50 s, nada de +1,20 a +4,00 s (morto), anel de volta em +4,70 s. `medidas.txt`, linhas 77 e 79: a força cai de 0,35 a 0 em 14 quadros na morte e sobe de 0 a 0,35 no renascer. O relógio da Fortaleza ainda corre (54,3 s). A Defesa venceu durante a morte (relógio -2,68) e não volta, como deve. |
| L1 — de lado, duas placas | **corrigido** | `folha_buff_defesa_lado.jpg`, +0,75 s: uma placa curva só. A grade ficou mais fraca (`lattice` 0,16/0,07). |
| L2 — cor perto da Barreira | **corrigido** | Corpo prata (0,86; 0,9; 0,96), só a borda em azul frio (0,5; 0,68; 1). Em `folha_buff_defesa_comparar.jpg`, +0,75 s, a placa prata não se confunde com o anel azul da Barreira. O comentário do código agora diz a verdade. |
| L3 — brilho no escudo e pulso ao absorver | não feito | É da proposta da ficha; não foi pedido nesta rodada. |
| L4 — online, gesto antes da resposta | não corrigido | Não foi tratado. Continua leve. |
| L5 — anel da Fortaleza em rampa | **não achei a correção** | Em `HeroBuffVfx.cs` (21:12:34), o anel continua chato a `u * 0.04f`. A única "rampa" no arquivo é a do apagar e acender na morte (linha 148). Se a correção está em outro arquivo, eu não a encontrei; não há tomada em terreno inclinado. |
| L6 — raízes depois da medida 10x | não reconferido | |
| Mortal ML1 — Baixo, Médio, longe e morto antigos | **corrigido** | Os 10 mp4 do lote 2 são de 21:59 a 22:00, do mesmo build (`lote2\medidas.txt`, linha 1). Não reolhei as folhas "longe" (D4) quadro a quadro. |

**Novo leve, R2-L1.** O servidor não derruba buff na morte, e a ficha 1 diz que no original a Defesa "termina com a morte". Hoje isso quase não aparece: a Defesa dura 4 s e o renascer leva 3,5 s. Só uma Defesa lançada menos de 0,5 s antes de morrer voltaria por um instante. A divergência é de regra, não do efeito; deixo anotada.

**Não conferi:** terreno inclinado; online; o sinal em outro jogador.
