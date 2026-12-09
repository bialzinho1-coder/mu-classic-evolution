# Crítica, rodada 2: efeitos do Dark Knight, lote 1 (2026-12-08)

Crítico do Projeto. Só leitura e medição: não abri o Godot e não alterei nada no projeto nem na cópia. Os quadros que tirei com ffmpeg estão em `C:\tmp\critico_efeitos\lote1\r2\`. O parecer anterior, `CRITICA.md`, fica como estava.

```
VEREDITO GERAL: APROVADO COM RESSALVAS. Pode ir ao Diretor.
  M1 fechado | M2 fechado pela metade (Empalar de costas, leve) | M3 fechado | M4 fechado | M5 fechado
  L1 fechado | L2 pela metade | custo: agora serve
  Nenhuma regressão grave ou média.
```

## Da rodada anterior

| Item | Estado | Prova (minha) |
|---|---|---|
| M1 subir/descer de frente | **Corrigido** | `ascendente_frente_alvo.jpg`, `descendente_frente_alvo.jpg`, `*_costas_q10a21.jpg` |
| M2 por cima de tudo | **Pela metade** (sobra leve, ver N1) | `empalar_costas_zoom.jpg`, `estocada_costas_zoom.jpg` |
| M3 Empalar longo demais | **Corrigido** | `medidas.txt` e `lado_a_lado_impacto_lado.jpg` |
| M4 alvo longe | **Corrigido** | `folha_golpe_ascendente_longe.jpg`, `lado_a_lado_impacto_longe.jpg` |
| M5 filmes antigos | **Corrigido** | horários dos arquivos |
| L1 Estocada e Empalar iguais | **Corrigido** | `lado_a_lado_impacto_{lado,costas}.jpg` |
| L2 rastro branco | **Pela metade** | `descendente_frente_q8a25.jpg` |
| L3, L4 | Não mexidos, como ele disse | — |

## Respostas

**1. M1: lê-se subir e descer?** Sim, nos mp4 de frente e de costas, em movimento.

| | Ascendente | Descendente |
|---|---|---|
| De frente, o que aparece | traço dourado vertical sobre o alvo (quadros 13-17), depois faíscas que sobem e abrem acima dos chifres (quadros 18-23) | faíscas que descem até o chão (quadros 12-17), anel laranja que se abre no chão, poeira |
| De costas, o que aparece | faíscas sobem acima da cabeça do alvo (quadros 17-21) | o anel no chão |
| Como lê | para cima | para baixo |

- Os dois são inconfundíveis entre si.
- O traço vertical é discreto, porque de frente passa pelo corpo do alvo e só aparece na passada de 25%. Quem diz a direção são as faíscas.
- A linha fina e alta acima do herói continua sendo o rastro da lâmina no clipe genérico. Isso não é defeito do efeito.

**2. M2: o herói de costas ainda fica riscado? O raio-x incomoda?**
- **Estocada:** o herói ficou limpo. A lança agora nasce perto do alvo, e o que se vê nas costas é só a espada dele (`estocada_costas_zoom.jpg`).
- **Empalar:** ainda há uma linha verde clara, fina, das costas até os joelhos do herói, por cerca de 0,3 s (`empalar_costas_zoom.jpg`, quadros 15-19).
  - Pela geometria, é a passada de 25% do sulco (começa a 0,3 m dos pés) e da base da lança (começa a 0,35 m). A parte forte, com teste de profundidade, some atrás do corpo, como devia; a fraca desenha por cima dele.
  - Está bem mais fraco que na rodada 1 (traço branco largo). Considero leve: **N1**.
- **O raio-x incomoda?** Não, nos filmes. De frente, a meia-lua do Ascendente atrás do alvo fica um fantasma suave, e a leitura vem da marca e das faíscas.
- **Parede, árvore e outro jogador:** não estão filmados. Pelo código, agora só a passada de 25% atravessa. Nenhuma peça forte é desenhada sem teste de profundidade: `onTop` só aparece em `Vfx.XrayPiece`.

**3. M4: alvo a 6 m.**
- A forma e a marca aparecem **juntas no alvo**. A forma não voa: nasce já avançada.
  - Ascendente: "alcance 5,92 m", contra o alvo a 6,00 m.
  - Estocada: "alcance 6,25 m".
- Perto do herói fica só o rastro da lâmina, que corta o ar. Para robustez, está bom.
- **Ressalva de prova:** nos dois filmes o alvo fica na beira do quadro, então o efeito no alvo aparece cortado.
- **Ciclone a 6 m:** não filmado. Pelo código, o anel deixa de ficar em volta do herói e vai para perto do alvo (centro 4,4 m à frente). Não deve ser estranho, mas não vi.

**4. Baixo e Médio.** Nenhum golpe some nem perde a leitura (`lado_a_lado_impacto_baixo.jpg` e `_medio.jpg`, as seis folhas de cada nível).
- No Baixo, some a luz verde ou amarela no chão e as faíscas caem para metade.
- As formas, as cores e as marcas ficam iguais. Os seis continuam distintos.
- Só filmado de lado. Frente e costas no Baixo não foram filmadas; pelo código, a diferença é a mesma.

**5. O custo serve agora?** Sim.
- **As fases sem efeito estão estáveis.** As duas medidas são das 18:33-18:35, depois do código final. As medianas "antes" ficam entre 9,4 e 13,5 ms, e os picos "antes" entre 20 e 30 ms: é o engasgo do próprio jogo, sem efeito nenhum.
- **A afirmação "só casos com base ≤ 12 ms" é verdadeira por caso, não por arquivo.** Na `custo_medida1`, o Uppercut e o Lunge têm base de 13,9 e 13,4 ms (médias do texto). Na `custo_medida2` estão em ~10 ms.
- **A GPU não sente o efeito:** mediana de 6,2-7,1 ms, igual com 1 e com 10 cópias. O raio-x não pesou.
- **Primeiro golpe da sessão:** o Uppercut com 1 cópia é o primeiro golpe medido e deu 32,4 e 27,6 ms nas duas medidas, acima do pico "antes" de cada uma. É um tranco de 1 a 2 quadros, uma vez. É a mesma ressalva do primeiro Giratório (N2).
- Fora disso, o quadro do golpe fica dentro da faixa do engasgo normal do jogo.

**6. Horários.**
- O último código é das 18:20:27 (`WeaponStrikeVfx.cs`), e a DLL da cópia foi refeita às 18:20:34.
- Todas as 32 tomadas, nas pastas originais em `C:\tmp\efeitos\lote1\`, são das **18:22:01 às 18:36:46**: as vistas, Baixo, Médio, longe e o herói morto. O custo é das 18:33-18:35.
- **Nenhum filme é anterior ao último código.** Os antigos estão em `lote1_antigo`.
- O Ciclone agora mede 2,02 m nas cinco tomadas, de forma consistente.

## Conferido e certo

- **Tempo (#126):** igual à rodada 1. Nasce a 33,9% (33,3% no Empalar), e o quadro anterior fica abaixo de 32%.
- **Sobras:** zero nas 32 tomadas.
- **Herói morto:** nenhum efeito nasce.
- **Empalar:** a ponta fica a 2,62 m dos pés (0,45 m depois do alvo, dentro do alcance de ~2,9 m), sem anel e sem faíscas atrás do alvo.
- **Projeto real:** desta entrega, nada novo foi tocado além de `vfx_brilho_frente.gdshader` (17:58, sem mudança) e das ferramentas `Tools/Efeitos/` (`filmar_efeitos.gd` às 18:34, `montar_lote1.py` às 18:18). Nenhum arquivo de `Scripts/` do projeto real mudou.

## Defeitos graves

Nenhum.

## Defeitos médios

Nenhum.

## Defeitos leves

- **N1. Empalar de costas: risco verde fino nas costas do herói.** É a passada de raio-x do sulco e da base da lança. Onde: `WeaponStrikeVfx.cs:124` e `:136`, com `XrayPiece` desde 0,3-0,35 m. Sugestão: o sulco sem raio-x (no chão, o alvo não o esconde) ou um raio-x que comece só a ~1 m do herói.
- **N2. Primeiro golpe da sessão com tranco de ~28-32 ms.** É reprodutível nas duas medidas. Vale investigar o `Prewarm`, que já monta os seis estilos, mas talvez não desenhe o material do raio-x no quadro.
- **L2, pela metade.** O rastro do Ascendente sai dourado e o do Empalar sai verde. O do Descendente ainda sai bege-claro, não laranja (`descendente_frente_q8a25.jpg`, quadros 10-17). O do Ciclone continua quase branco (`lado_a_lado_impacto_lado.jpg`).
- **N3. O cabeçalho de `vfx_brilho_frente.gdshader` está desatualizado.** Ainda diz que desenha "a meia-lua em pé, a lança, o fio do sulco, a marca", mas agora o shader serve só ao raio-x de 25%. É do comentário, não do efeito.
- **N4. Descendente de costas:** o anel no chão (centro 0,45 m antes do alvo, até 1,1 m de raio) chega a envolver as pernas do herói. Parece sair dele, não do alvo. Já era assim na rodada 1, não é regressão.
- **Continuam como antes:**
  - **L3:** o clarão fica a 1,0 m fixo.
  - **L4:** a forma pode se descolar do alvo que andou.
  - Nos filmes "longe", o alvo fica na beira do quadro.

## O que está bom e não deve ser mexido

- As faíscas no eixo do mundo no 903 e no 901: são elas que fecham o M1.
- A Estocada curta junto do alvo e o Empalar longo e verde: são eles que fecham o L1.
- A forma que nasce avançada até o alvo.

## Ideia (é ideia)

- Com o herói chegando perto antes do golpe, como o Director vai fazer no cliente, o caso "longe" vira raro. Dá para reduzir o teto `MaxAdvance` para ~2 m e deixar o resto por conta da marca.

## Não conferi

- Golpe perto de parede, árvore ou outro jogador.
- Ciclone e Corte com o alvo longe.
- Baixo e Médio de frente e de costas.
- O caminho online.

## Só melhora com crédito

Nada.

## Decisão do Diretor necessária

Nada novo. A da rodada 1 sobre parede caiu: agora só passa o raio-x de 25%.
