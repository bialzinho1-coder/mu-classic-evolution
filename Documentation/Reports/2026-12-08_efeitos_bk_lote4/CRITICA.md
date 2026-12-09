# Crítica — lote 4 dos efeitos do BK: Combo (#87) e o Descendente refeito

Crítico do Projeto, 2026-12-08. Conferi só lendo código, medidas e filmes. Não abri o Godot e não alterei nada.
Os quadros que eu tirei estão em `C:\tmp\critico_efeitos\lote4\`.

Palavras do Diretor: "Quero já deixar as magias do BK pronta com animação e efeitos". Sobre o movimento próprio: "Sim os dois juntos".

```
VEREDITO GERAL: APROVADO COM RESSALVAS
  Combo (lote 4): APROVADO COM RESSALVAS
  Descendente refeito (meu M1 da prova junta): APROVADO (corrigido)
```

## O QUE CONFERI

**Datas.**
- Todas as tomadas são do build de 21:13:58: está na 1ª linha de cada `medidas.txt`, e os mp4 foram gerados entre 21:57 e 21:58.
- O código que entra nesse build é anterior a ele: `ComboVfx.cs` 21:00:46, `Vfx.cs` 21:00:49, `WeaponStrikeVfx.cs` 21:11:01, `Game.Skills.cs` 21:11:55, `HeroBuffVfx.cs` 21:12:34.
- `Game.Pvp.cs` (22:01:06) e o DLL (22:01:16) são posteriores e não foram filmados. Isso foi declarado.

**Código lido.**
- `ComboVfx.Play`:
  - uma estrela por atingido (até 8, de frente para a câmera, a 1,3 m de altura e 0,45 m à frente, raio-x a 0,5);
  - selo de pontas no chão só quando fecha com área;
  - faíscas;
  - luz só no Mortal.
- O fluxo: `SpendSkill` marca `_comboClosing` (só online, como antes), `TakeComboClose` o lê e zera logo depois, e `ShowStrikeAndCombo` e `ShowComboClose` mostram no `ReachImpactAsync`, o mesmo quadro do efeito do golpe.
- Os outros caminhos que chamam `SpendSkill` (teleporte, aliado, buff, Dark Lord, invocação) não são golpes da lista do Combo. `NoteCombo` devolve falso neles, então a marca não "vaza" para o golpe seguinte.

### Os pedidos do Director, um por um

| Pedido | Visto |
|---|---|
| Nascer no impacto do 3º golpe, não na aceitação | Sim. Nos três casos nasce no mesmo quadro do efeito do golpe que fechou (`medidas.txt`): Furioso no quadro 145 (43,1%), Giratório e Mortal no 130 (33,3%). O texto "Combo!" segue saindo na aceitação, e isso está certo. |
| Ler como "o golpe que fechou saiu mais forte" | Sim. `lado_a_lado_combo.jpg`: sem Combo × com Combo a +0,10 s, a diferença é evidente nos três. |
| Distinguir-se pela forma | Sim. Estrela de raios retos contra o cata-vento curvo do Mortal, as lâminas do Giratório e as rachaduras do Furioso. |
| Legível por cima, sem tapar o herói nem os números | As estrelas, sim: ficam abaixo dos números e longe do herói. O selo, não de todo (ver M1). |
| Dourado | O selo e as faíscas, sim. As estrelas aparecem quase brancas (leve L2). |
| Até 0,8 s | 0,72 s (Giratório, Furioso) e 0,65 s (Mortal). |
| Barato | Sim. 10 Combos de área: 9,77 → 10,33 ms (p95 11,97); 10 do Mortal: 9,62 → 9,84 ms; recursos 223 → 223, nada sobra. |
| Baixo e Médio | Iguais ao Alto (`folha_combo_mortal_lado_baixo`, `folha_combo_giratorio_lado_medio`). Fora do Alto, só a luz sai. |

### O selo: a minha posição

**Tire o selo. Fique só com as estrelas e as faíscas.**

1. No fecho com Furioso, o selo se perde. Na `folha_combo_furioso_lado.jpg`, de +0,05 a +0,40 s, ele disputa espaço com as lâminas do Giratório ainda vivas, as rachaduras pretas, o anel laranja do próprio Furioso e o fogo. O dourado dele é quase o laranja-ouro do Furioso.
2. O selo é a única peça que fica embaixo do herói, e cruza os números de dano. Na `folha_combo_giratorio_lado.jpg`, de +0,05 a +0,40 s, o "132" fica dentro do contorno e o traço passa por ele. Foi justamente o que o Director pediu para não acontecer.
3. As estrelas já fazem o trabalho do selo. Num fecho de área há 3 ou 4 estrelas, uma por atingido, contra 1 no Mortal. "Foi em área" já se lê pela quantidade.

Se o Director quiser manter algo no chão, a alternativa é deixar o selo só no fecho com Giratório (lâminas azuis, contraste bom) e com raio maior que a pilha de números do herói. Mas a minha recomendação é tirar.

## DEFEITOS GRAVES

Nenhum.

## DEFEITOS MÉDIOS

**M1 — O selo do chão cruza os números e some no fecho com Furioso.**
- Onde: `folha_combo_giratorio_lado.jpg` (+0,05 a +0,40 s: o traço passa pelo "132"); `folha_combo_furioso_lado.jpg` (+0,05 a +0,40 s: perdido entre as lâminas, as rachaduras e o fogo).
- Sugestão: tirar o selo, como dito acima.

## DEFEITOS LEVES

- **L1 — No Mortal, a estrela chega antes da lança.**
  - O Combo nasce no quadro do efeito, mas a lança do Mortal leva 0,06 s (`Sweep`) para chegar ao alvo.
  - Na `folha_combo_mortal_lado_baixo.jpg`, no quadro "impacto do 3º", a estrela já estoura no alvo com a lança violeta ainda a caminho.
  - De +0,05 a +0,10 s, a estrela (0,85 m, a maior) tapa quase toda a hélice e os anéis do Mortal.
  - Sugestão: atrasar a estrela do Mortal em 0,06 s, ou deixá-la um pouco menor (0,85 → 0,65 m), para o golpe ser visto antes do bônus.
- **L2 — As estrelas leem branco-creme, não dourado.** São `Gold.Lerp(White, 0.15)` com brilho aditivo (`lado_a_lado_combo.jpg`, coluna do meio). Ao lado das faíscas e do selo, que são dourados, parecem outra cor. Basta tirar o `Lerp` para branco e deixar o branco só no miolo.
- **L3 — Offline o Combo nunca aparece.** `SpendSkill` só chama `NoteCombo` quando está online, e isso já era assim antes do lote. As tomadas forçaram o Combo pelo ajudante. Não é defeito do efeito, mas quem testar no modo offline não vai vê-lo. Vale um aviso ao Diretor.

## Descendente refeito (meu M1 da prova junta)

Conferido nas folhas `folha_golpe_descendente_tres.jpg`, `_perto.jpg`, `lado_a_lado_impacto_longe.jpg` e `_frente.jpg`, nas `medidas.txt` e em `junto_descendente_frente.mp4` (meus quadros em `lote4\desc_frente.jpg`).

**A 3 casas, o golpe agora parece acertar.** De +0,03 a +0,23 s há um sulco reto no chão do pé do herói até o anel, e o corte cai no alvo (`folha_..._tres`). A distância da ponta à forma caiu de 1,41 m para 0,51 m (`habilidades_bk_juntas\medidas.txt`, linhas 66 e 72).

**De perto (2,4 m), não passa do alvo.** A forma alcança 2,47 m para o alvo a 2,40 m (+0,07 m), e na folha `_perto` nada passa do monstro.

**De longe (6 m)**, o sulco atravessa os 6 m e liga o herói ao alvo sem quebra. Pela regra, o golpe não sai desse longe; serve como prova de que a forma escala.

O meu **M2 da prova junta continua aberto** (não é do efeito):
- de frente, a 3 casas, o alvo e o "136" ficam sob a barra de atalhos (`junto_descendente_frente.mp4`, quadros 17-27);
- a folha `lado_a_lado_impacto_frente` foi feita com o alvo a 2,0 m, então não mostra esse caso.

## O QUE ESTÁ BOM E NÃO DEVE SER MEXIDO

- O estouro do Combo sai no mesmo quadro do impacto, e o texto na aceitação.
- A estrela fica na altura entre o clarão do golpe e o número.
- O sulco do Descendente.
- Nos três fechos, nada fica vivo depois do efeito.

## IDEIAS PARA MELHORAR (ideias)

- **Estouro escalonado:** com `Stagger` 0,03 s, o estouro corre do mais perto para o mais longe; num Furioso com 8 monstros, isso dá 0,21 s. Fica bonito; manter.
- **Som:** um "tinido" curto e agudo no quadro do Combo faria mais pela leitura do que qualquer peça a mais (fora do escopo do efeito).

## NÃO CONFERI

- O Combo de costas. Com o herói entre a câmera e o alvo, a estrela (raio-x 0,5, 0,45 m à frente do alvo) pode ser desenhada por cima do herói. Não há tomada.
- O Combo no PvP (`Game.Pvp.cs`, depois do build, sem filme).
- O fluxo online de verdade: o Combo foi forçado pelo ajudante no estado local.
- O fecho com Mortal precedido de Giratório *e* com vizinhos (D3 segue simulado).

## SÓ MELHORA COM CRÉDITO

Nada.

## DECISÃO DO DIRETOR NECESSÁRIA

- Identidade do Combo: estrelas douradas de raios retos (categoria A).
- Saber que, como está hoje, o Combo só aparece jogando online.
