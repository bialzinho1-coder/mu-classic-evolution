# Crítica — prova "efeito + movimento próprio" das onze habilidades do BK

Crítico do Projeto, 2026-12-08. Conferi lendo `medidas.txt`, o código e os filmes, com quadros tirados por mim (ffmpeg) em `C:\tmp\critico_efeitos\lote3\` (`j_*`, `z_*`, `y_*`, `f_*`, `ap_desc.jpg`). Não abri o Godot e não alterei nada.

Palavras do Diretor: "Quero já deixar as magias do BK pronta com animação e efeitos". Sobre o movimento próprio junto do efeito: "Sim os dois juntos".

```
VEREDITO GERAL: APROVADO COM RESSALVAS
```

**Ressalva principal (não é defeito do efeito).** Os movimentos novos foram carregados só no teste, a partir de `C:\tmp\heroi_hab\hero_knight_hab8.glb`. O glb do projeto não tem `SkillRage`, `SkillDeathStab`, `SkillImpale`, `SkillCyclone`, `SkillDefense` nem `SkillSlash`: a lista de clipes de `lote3\custo.txt` não os tem. No jogo como está hoje, essas habilidades caem nos clipes de reserva (`AnimationRules`: SkillRage→SkillDown, SkillDefense→Buff…). O "os dois juntos" do Diretor só vale depois que esse glb entrar no projeto.

## Datas

- Código atual: `WeaponStrikeVfx`, `DeathStabVfx` e `Game.Skills` de 20:20:14; DLL de 20:20:23.
- Refilmadas depois disso: Corte (20:27-20:29), Empalar (20:31-20:33), Mortal (20:35-20:37) e a aproximação do Empalar (20:39).
- As demais tomadas são das 19:37 às 19:47.

Pelo diff (`lote3_diff.txt`), o que mudou às 20:20 nos estilos foi `Mirror` no Corte, `Height: 0.95` no Empalar e o Mortal. As outras tomadas devem valer, mas é suposição: não há diff entre 19:47 e 20:20 para provar.

## Veredito por habilidade

| Habilidade | Veredito | Visto (filme e quadro) e medida |
|---|---|---|
| Golpe Descendente (901) | **com ressalvas** (M1, M2) | Sai a 3,56 m (`junto_aproximar_descendente`, quadro 63; a aproximação funciona, `ap_desc.jpg`). O crescente fica junto do herói e o anel e a poeira ficam no alvo, com ~1,5 m de grama no meio (`junto_descendente_lado`, quadros 16-20, `z_descendente_lado.jpg`). |
| Estocada (902) | aprovado | Ponta↔forma 0,11 m; sai a 2,35 m (aproximação no quadro 79). |
| Golpe Ascendente (903) | aprovado | Veja a resposta 1 abaixo. |
| Ciclone (904) | aprovado | Ponta↔forma 0,25 m. O arco acompanha o giro (`junto_ciclone_lado`). |
| Corte (905) | aprovado | Veja a resposta 3 abaixo. |
| Golpe Giratório (906) | aprovado (pendências antigas do Diretor) | O redemoinho nasce em 33,3% com o giro. Os 5,28 m de "ponta↔forma" são a distância às lâminas da área, não um atraso. Raio de 7,2 m e o redemoinho seguir o herói seguem com o Diretor. |
| Golpe Furioso (907) | aprovado | Nasce em 43,1% (≥ 41,67%), com a ponta a 0,22 m da forma. As rachaduras saem de onde a lâmina toca o chão (`y_furioso_lado.jpg`, 9º quadro). |
| Golpe Mortal (908) | aprovado | Veja a resposta 4 abaixo. |
| Fortaleza Maior (909) | aprovado | O gesto `Buff` e os anéis nascem em 33,4% (`y_fortaleza_frente.jpg`). |
| Empalar (910) | aprovado no efeito; **aproximação não provada** | Ponta↔forma 0,13 m. A lança verde atravessa os 3 tiles até o alvo e cobre o vão (`z_empalar_lado.jpg`, 7º e 8º quadros). A aproximação não saiu: "Empalar libera no nível 28" (`medidas.txt`, linha 8). |
| Defesa (911) | **com ressalvas** (M3) | O gesto `SkillDefense` (do glb de teste) ergue a espada e a placa nasce em 32,6% (`y_defesa_lado.jpg`). O herói está sem escudo. |

### Respostas aos pontos que o coordenador pediu

**1. Ascendente: o efeito segue a lâmina ou fica para trás?**
- Ele desenha o caminho que a lâmina fez, não a ponta.
- Nos quadros 13 a 16 (`z_ascendente_lado.jpg`), o crescente sobe do pé até a altura do ombro, logo atrás da espada, e fecha quando ela chega em cima.
- O atraso aparente é de 1 a 2 quadros, e lê como o rastro do golpe. Os 1,47 m de distância vêm da ponta já estar a 2,52 m de altura, acima do crescente.
- Não é defeito.

**2. Descendente e Empalar a 3 casas: golpe no ar?**
- Empalar: não. A lança vence o vão.
- Descendente: sim, em parte (M1). O acerto se lê pelo anel, pela poeira e pelo número no alvo, mas o corte em si acontece no ar, 1,5 m antes do monstro.

**3. Corte espelhado: a direção bate?**
- Sim. De frente (`j_corte_frente.jpg`), a lâmina vai do alto à direita para baixo à esquerda, e o crescente faz o mesmo caminho, do alto da cabeça para baixo à esquerda.
- De lado, os dois vão do alto para baixo, na frente do herói.
- Os 1,85 m de distância são o crescente posto no contato (2,0 m), não uma direção errada.

**4. Mortal: o furo que nasce a 1,75 m e desce ainda é estocada?**
- Sim. De lado, a lança sai da ponta da lâmina erguida (0,29 m) e desce em linha ao peito do alvo; a hélice e os anéis ficam no alvo (`z_mortal_lado.jpg`, quadros 19-20).
- De frente, a lança desce sobre o alvo com o número (`f_mortal_frente.jpg`).

**5. Furioso: 43,1%.** Confere com o mínimo de 41,67%, e o clipe toca a 1,00 de velocidade.

## DEFEITOS GRAVES

Nenhum.

## DEFEITOS MÉDIOS

**M1 — Descendente a 3 casas: o corte cai no ar.**
- Onde: `junto_descendente_lado.mp4`, quadros 16 a 20.
- O crescente fica a ~1,5 m do alvo; só o anel e a poeira estão no monstro.
- O Empalar, à mesma distância, resolve com a lança que atravessa.
- Sugestão: o crescente avança até o alvo em ~0,08 s, como uma onda de corte (o mesmo tempo do `Sweep`), ou sai uma fenda no chão do pé do herói até o anel.

**M2 — De frente, a 3 casas, o acerto fica embaixo da barra de atalhos.**
- Onde: `junto_descendente_frente.mp4`, quadros 17-28 (`f_descendente_frente.jpg`).
- O alvo, o anel e o "136" ficam na borda de baixo, parcialmente sob a HUD.
- A 2 casas (Mortal frente) o alvo ainda aparece.
- Suponho que o mesmo aconteça no jogo sempre que o alvo estiver ao sul a 3 casas com este zoom. Não sei se é o zoom padrão.
- Não é defeito do efeito. É uma conta de câmera e alcance que o Director deve conhecer: os golpes de 3 casas para o sul terão o impacto escondido.

**M3 — A Defesa foi provada sem escudo.**
- A Defesa só existe com escudo (ficha 1). O gesto e a placa foram mostrados com a espada só (`junto_defesa_lado/frente`).
- Ver M1 da crítica do lote 3.

## DEFEITOS LEVES

- **L1.** 15 das 25 tomadas são anteriores à última gravação do código (20:20). A suposição de que nada mudou nelas está acima.
- **L2.** O `os_onze_no_impacto.jpg` mostra a Defesa e a Fortaleza em +0,20 s e o resto em +0,07 s. Está certo para o que cada uma é, mas o título não avisa.
- **L3.** No Corte (lado), aparece um segundo crescente menor no alvo junto com o grande no herói (`z_corte_lado.jpg`, quadros 16-20). Lê bem, mas são dois arcos para um corte. É questão de gosto; não mexer sem o Diretor.

## DA RODADA ANTERIOR

- **Lote 1, M1-M5:** fechados antes; nada reabriu nas tomadas juntas.
- **Lote 1, N4** (anel do Descendente nas pernas do herói): com a saída a 3 casas, não aparece mais no caso normal.
- **Lote 2, a ideia do anel de vento no Mortal:** feita. Ver a crítica do lote 3.

## O QUE ESTÁ BOM E NÃO DEVE SER MEXIDO

- Todas as onze nascem entre 32,6% e 43,1% do movimento próprio. As de estocada e o Furioso ficam a menos de 0,3 m da ponta da arma.
- Depois de cada golpe de arma, não sobra nada vivo ("depois: roots 0"). Os buffs mantêm o sinal, como devem.
- A aproximação até 2 e 3 casas funciona (Estocada e Descendente).

## IDEIAS PARA MELHORAR (ideias)

- **Descendente:** uma rachadura curta no chão, do pé do herói até o anel do alvo, na cor da habilidade. Liga o golpe ao acerto sem mudar o alcance.
- **Uma tomada "jogador de verdade":** os onze em sequência num grupo de 3 monstros, com a câmera e o zoom padrão. É o que o Diretor vai ver, e mostraria o M2 de uma vez.

## NÃO CONFERI

- A aproximação do Empalar (trava de nível 28), pela segunda vez sem prova. Com um herói de nível ≥ 28, ou com a trava desligada só no ajudante, sai.
- Os movimentos com o glb do projeto (não estão nele).
- O jogo online.
- A Defesa com escudo.

## SÓ MELHORA COM CRÉDITO

Nada.

## DECISÃO DO DIRETOR NECESSÁRIA

- Se o glb `hero_knight_hab8` entra no projeto. Sem isso, "os dois juntos" não está no jogo.
- O Descendente pode "cortar no ar" a 3 casas, como no original, ou deve alcançar o alvo (M1)?
- As pendências antigas: a cor do Mortal, o raio e o seguir do Giratório.

---

## Rodada 2 (as 25 tomadas refeitas do build 21:13:58)

**Veredito: APROVADO COM RESSALVAS.** Não há defeito grave.

| Defeito da rodada 1 | Estado | Prova |
|---|---|---|
| L1 — 15 tomadas anteriores ao código | **corrigido** | `medidas.txt`, linha 1: build 21:13:58, todas as tomadas dele. |
| Empalar, aproximação sem prova | **corrigido** | Herói em nível 30, só no teste (`medidas.txt`, linhas 9-12). O golpe saiu no quadro 63, com o herói a 3,56 m (2,96 casas). Em `C:\tmp\critico_efeitos\lote4\ap_emp.jpg`, o herói anda e a lança verde vai até o alvo. |
| M1 — Descendente corta no ar a 3 casas | **corrigido** | Ponta↔forma caiu de 1,41/1,50 m para 0,51 m (linhas 66 e 72). O sulco liga o herói ao anel (`lote4\descendente\folha_golpe_descendente_tres.jpg`, +0,03 a +0,23 s). Veja `lote4\CRITICA.md`. |
| M2 — a 3 casas ao sul, o acerto fica sob a barra | **não corrigido** (câmera, não efeito) | `junto_descendente_frente.mp4`, quadros 17-27 (meus quadros em `lote4\desc_frente.jpg`): o alvo e o "136" continuam na borda, sob a HUD. Vale para Descendente e Empalar quando o alvo está ao sul. |
| M3 — Defesa sem escudo | não corrigido (o jogo não desenha escudo) | Ressalva ao Diretor; ver a Rodada 2 do lote 3. |
| Ascendente | mantido como aprovado | Mesmos números (linhas 21-28). |
| L2, L3 | sem mudança | |

Os outros números não mudaram em relação à rodada 1: Estocada 0,11 m; Ciclone 0,23-0,25 m; Empalar 0,13 m; Mortal 0,29 m; Furioso 43,1% e 0,21-0,22 m; Defesa 32,6%; Fortaleza 33,4%.

**Segue de pé:** os movimentos vêm do glb de teste `hero_knight_hab8.glb`. Sem ele no projeto, "os dois juntos" não está no jogo. Essa decisão é do Diretor.

**Não conferi:** online; PvP; a câmera com o zoom padrão do jogo (não sei se as tomadas usam o padrão).
