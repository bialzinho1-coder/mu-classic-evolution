# Crítica: efeitos do Dark Knight, lote 1 (2026-12-08)

Crítico do Projeto. Só leitura e medição: não abri o Godot e não alterei nada no projeto nem na cópia. Os meus quadros estão em `C:\tmp\critico_efeitos\lote1\` (ffmpeg sobre os mp4 da entrega).

Golpes conferidos: 901 Golpe Descendente, 902 Estocada, 903 Golpe Ascendente, 904 Ciclone, 905 Corte e 910 Empalar.

Réguas:
- **Diretor:** "Quero já deixar as magias do BK pronta com animação e efeitos" e "vamos criar todas na sequência".
- **Fichas 2 a 7** de `FICHAS_HABILIDADES_BK.md`.
- **#126:** o efeito sai no quadro do golpe, a 32% do clipe.
- **DEC-143:** nada do MU original.
- **Fora desta conferência:** o desencontro entre a pose do corpo e o efeito, porque os clipes ainda são os genéricos.

```
VEREDITO GERAL: APROVADO COM RESSALVAS (sem defeito grave).
  Antes de ir ao Diretor: refilmar o Ciclone e o Corte com o código final (M5).
  901 Golpe Descendente .. APROVADO COM RESSALVAS (M1, M2)
  902 Estocada ........... APROVADO COM RESSALVAS (M2, L1)
  903 Golpe Ascendente ... APROVADO COM RESSALVAS (M1, M2)
  904 Ciclone ............ APROVADO COM RESSALVAS (M5: os filmes são de antes do código final)
  905 Corte .............. APROVADO COM RESSALVAS (M5)
  910 Empalar ............ APROVADO COM RESSALVAS (M2, M3, L1)
```

## O que conferi

- **Código.** Li `WeaponStrikeVfx.cs` inteiro e o diff de `Vfx.cs`, `Game.Skills.cs` e `vfx_brilho_frente.gdshader` (`C:\tmp\efeitos\lote1_diff.txt`). Li também o caminho `CastSingleAsync → ReachImpactAsync → ShowSkillEffect`.
- **Vídeos quadro a quadro**, recortados e ampliados:
  - Ascendente e Descendente de frente, quadros 6-39 (`ascendente_frente_q6a17.jpg`, `ascendente_frente_q16a39.jpg`, `descendente_frente_q6a17.jpg` e `descendente_frente_q16a39.jpg`);
  - Ascendente, Estocada e Empalar de costas, quadros 10-21 (`*_costas_q10a21.jpg`);
  - Ciclone de lado, quadros 12-19 (`ciclone_lado_q12a19.jpg`).
- **Provas do autor:** as três folhas lado a lado e as folhas do Ciclone de frente e do Corte de costas.
- **Medidas:** `medidas.txt`, `morto_antes_do_golpe.txt` e `custo.csv`. Refiz o resumo do `custo.csv` por fase, com mediana e máximo do quadro, da CPU e da GPU.
- **Projeto real** (`git status` e a hora de cada arquivo) e as horas dos filmes contra as horas do código.

## Respostas às perguntas do Director

**1. De frente, o Ascendente e o Descendente se leem e se distinguem?**
- **Distinguem-se um do outro, sim**, em movimento e no quadro parado:
  - O Descendente é laranja. A linha alta da lâmina aparece **antes** do golpe (quadros 9-11), acima da cabeça. No golpe vêm o arco laranja à esquerda do alvo, **o anel no chão e a poeira**, que ficam até +0,7 s.
  - O Ascendente é dourado claro e não tem nada no chão. O arco passa pela frente do alvo e as faíscas saem de lado. A linha alta é o rastro da lâmina e cresce **depois** do golpe (quadros 13-17).
- **"Para cima" e "para baixo" não se leem de frente.**
  - Depois do giro de 40-60°, a meia-lua fica deitada de lado e vira um risco lateral.
  - No Ascendente, as faíscas voam para a esquerda da tela e não para cima (quadros 16-27).
  - Quem separa os dois de frente é a cor e o chão, não a direção. Isso é o M1.
- A linha fina e alta é o rastro da lâmina (`WeaponTrail`) no clipe genérico, não a meia-lua de perfil. Ela muda quando o corpo próprio chegar, então não conto como defeito do efeito.

**2. O desenho por cima de tudo é aceitável?**
- **É defeito médio (M2), não grave.**
- **Por cima do herói, vi:** de costas, a Estocada e o Empalar riscam um traço branco pelas costas do herói por cerca de 0,3 s (`estocada_costas_q10a21.jpg` e `empalar_costas_q10a21.jpg`, quadros 12-21). O brilho é aditivo, então o herói continua visível, mas "lavado" no meio. A câmera do MU é fixa, por isso todo golpe para o norte da tela cai nesse caso.
- **Através de parede, suponho pelo código; não está filmado.** O `depth_test_disabled` desenha a lança, o sulco, as meias-luas em pé e a marca por cima de qualquer parede, árvore, NPC ou outro jogador. O Empalar, com lança de 3,8 m, é o que mais cruza parede.

**3. Empalar com lança de 3,8 m.**
- **É defeito médio (M3).**
- A ficha diz alcance 3 (≈ 2,9 m, com 1 tile ≈ 0,96 m, `MapCatalog`) e **alvo único** (`ShapeOf` → `Single`).
- O efeito vai a 4,15 m dos pés, ou 4,46 m contando o anel (`medidas.txt`), e põe anel e faíscas de saída **atrás** do alvo. O jogador lê "atravessa e acerta quem está atrás", e não acerta.

**4. O Ciclone e o Corte não foram refilmados.**
- **Confirmo, e é pior do que o rótulo por cima (M5).**
- Os filmes de frente e de costas são das 17:43-17:45, e os de lado das 16:43 e 17:40. O `WeaponStrikeVfx.cs` e o `Vfx.cs` mudaram às 17:58, o `Game.Skills.cs` às 17:51, e a DLL da cópia é das 17:58:52.
- O Ciclone de lado mede "alcance 3.23 m", contra 1.62 m de frente e de costas. É outra versão do código.
- Pela leitura, o Ciclone e o Corte não usam o `onTop` e o caminho deles parece o mesmo. Mas nenhuma foto deles é do código que vai ser entregue.

**5. O custo serve?**
- **Serve pela metade.**
- **O que vale:**
  - nada sobra: recursos 223 → 223, raízes e partículas em 0;
  - a GPU não sente o efeito: mediana de 7,4-8,5 ms com 1 cópia e com 10, e máximo de 9,8 ms;
  - montar uma cópia leva 1,6-4,0 ms.
- **O que não vale:** o pico do quadro do golpe. As fases **sem** efeito já têm picos de 97 ms (Slash 10x antes), 56 ms (FallingSlash 1x antes) e 46 ms (Cyclone 1x antes). O pico é carga de fora, por isso 1 cópia sai mais cara que 10.
- **Pendente:** refazer a medida do quadro do golpe com a máquina livre, sem outro Godot. A GPU já mostra que o risco é baixo.

## Defeitos graves

Nenhum que eu tenha visto.

## Defeitos médios

**M1. De frente, a direção do Ascendente e do Descendente não aparece.**
- **Onde:** `WeaponStrikeVfx.cs:166-176` (o giro `TiltToward`) e a linha 188 (`swingDir` sai do plano girado).
- **Prova:** `ascendente_frente_q16a39.jpg`, onde as faíscas vão para a esquerda, e `lado_a_lado_impacto_frente.jpg`, onde os dois arcos são parecidos e só a cor muda.
- **Sugestão:**
  - faíscas do Ascendente com componente para cima fixa (`u`) e do Descendente para baixo, independentes do giro;
  - um pulso vertical curto no alvo, subindo ou descendo;
  - julgar de novo quando os clipes próprios chegarem.

**M2. Desenho por cima de tudo** (`vfx_brilho_frente.gdshader`, `depth_test_disabled`).
- **Prova:** traço branco nas costas do herói, na Estocada e no Empalar de costas. O caso da parede não está filmado (suposição pelo código).
- **Sugestão (ideia):** desenhar em duas passadas. A forte com o teste de profundidade normal; por cima, uma fraca sem teste (≈ 25%), como raio-x. Assim o alvo não esconde o golpe e a parede continua parede. Outra saída é empurrar os vértices uns 0,5 m para a câmera, em vez de desligar o teste.

**M3. Empalar mais longo que a regra e sugerindo perfuração.**
- **Onde:** `WeaponStrikeVfx.cs:48`, `Radius` 3,8, e as linhas 106 e 116-126, anel e faíscas a `reach + 0,65`.
- **Prova:** `medidas.txt` (4,46 m contra alvo a 2,00 m e alcance 3) e `lado_a_lado_impacto_lado.jpg`, onde a lança sai do quadro.
- **Sugestão:** comprimento pela distância do alvo, terminando uns 0,6-0,8 m depois dele. A saída pode ficar, curta, para dizer "atravessou este".

**M4. Alvo longe do herói: não provado, e pelo código fica desmontado.**
- O herói usa estes golpes a até **7 m** (`SkillReach`, `Game.Skills.cs:20,267`) **sem andar até o alvo**. Só a mobilidade dá o avanço (linha 283). Todas as tomadas usaram alvo a 2,00 m.
- **O que o código faz com o alvo a 6 m:**
  - as meias-luas e o Corte ficam a 1-2 m do herói, cortando o ar, e a marca e as faíscas aparecem a 6 m;
  - a lança do Empalar acaba a 4,15 m, e os anéis e faíscas de saída ficam soltos a 6-7 m;
  - o sulco da Estocada estica até ~6,3 m.
- O "vai até o alvo" das fichas é falta de jogabilidade, não do efeito. Mas é o efeito que vai mostrar isso.
- **Sugestão:** filmar com o alvo a 4 e a 6 m antes do Diretor. Ideia: as formas seguem o alvo até um teto, ou ver se o "ir até o alvo" entra antes.

**M5. Ciclone e Corte sem filme do código final.** Ver a resposta 4. Refilmar as três vistas de cada um.

## Defeitos leves

- **L1. Estocada e Empalar quase iguais de frente e de costas.** As duas viram traço branco com anel. As cores (azul-claro 0,7/0,88/1 e verde-claro 0,65/1/0,85) se perdem no branco do aditivo. O que separa é o comprimento e o segundo anel. Com a DEC-172, a mesma haste pode dar os dois. Sugestão: o Empalar com cor mais saturada, ou miolo menos branco.
- **L2. Rastro da lâmina quase branco em todos.** É o mesmo leve das rodadas do Giratório.
- **L3. O clarão no alvo fica a 1,0 m fixo** (`HitHeight`), seja aranha ou monstro alto.
- **L4. A direção da forma vem de `HeroForward` no instante do golpe, e a marca vem da posição do alvo no golpe.** Se o alvo andou nos 0,25 s, os dois se separam um pouco.
- **L5. As folhas do Ciclone e do Corte** têm o nome e a vida do monstro por cima do efeito, o que é só da prova.

## Conferido e certo

- **Tempo (#126).** Todos nascem no primeiro quadro a partir de 32%: 33,9% (0,339/1,0; 0,293/0,867; 0,316/0,933; 0,271/0,8) e 33,3% no Empalar. O quadro anterior de cada um fica abaixo de 32%: 31,3% / 31,25%. Nenhum sai antes.
- **Sobras.** Nada sobra nas 18 tomadas e na de custo: zero raízes, rastros, partículas e luzes.
- **Herói morto.** Morto no quadro 9, antes do golpe: nenhum efeito nasce.
- **Forma e cor.**
  - Os seis se distinguem de lado. De frente e de costas, as exceções são M1 e L1.
  - Dos dois já aprovados também se distinguem. O Ciclone é um anel de 1,5 m na cintura, contra o redemoinho de espadas de 7,2 m do Giratório. O Descendente é arco, anel e poeira pequenos, contra as labaredas e rachaduras de 7 m do Furioso, mesmo dividindo o `SkillDown`.
- **Nada do MU original.** As formas são malhas feitas em código (`Crescent`, `Lance`, `GroundStreak`, `Ring`, `Sphere`), sem textura e sem arquivo importado. São formas genéricas de corte, lança e anel. Não comparei com quadros dos vídeos do MU (eles não saem de `Research/VideosMU`), e pela construção não há o que copiar.
- **Projeto real.**
  - Desta entrega, só entrou `Client/Shaders/vfx_brilho_frente.gdshader` com o `.uid`, pela junção da cópia. Hoje nada do projeto o carrega.
  - Foram mexidas também as ferramentas `Tools/Efeitos/AjudanteEfeitos.cs`, `filmar_efeitos.gd` e `montar_lote1.py` (novo), e a pasta de provas.
  - Os `Tools/Blender/heroi/*` das 17:45-17:48 são do especialista de personagem.
  - Os `.import` modificados são das 00:41-00:42, de antes desta entrega.
  - Nenhum `Scripts/` do projeto real foi tocado.

## O que está bom e não deve ser mexido

- O tempo amarrado ao clipe.
- A limpeza: zero sobras.
- A poeira e o anel do Descendente, que o separam do Ascendente.
- O anel na cintura do Ciclone, que lê "giro" de qualquer lado.
- A meia-lua larga do Corte, a mais clara das seis de costas.

## Ideias (são ideias)

- Uma "assinatura" de cor mais saturada por golpe, para não depender do branco do aditivo:
  - dourado no Ascendente;
  - laranja no Descendente;
  - azul-gelo na Estocada;
  - verde-jade no Empalar;
  - ciano no Ciclone;
  - prata no Corte.
- No Descendente, um tremor curto da câmera (2-3 quadros) venderia "para baixo" de qualquer ângulo.
- No Ascendente, o alvo subir 0,2 m e cair (o "empurra" da ficha) venderia "para cima" melhor que qualquer forma.

## Não conferi

- **Qualidade Baixa e Média de qualquer golpe do lote.** Não achei nenhuma tomada em Baixo ou Médio nas provas; o custo também foi na qualidade padrão.
  - Pelo código, no Baixo as formas não mudam, as partículas caem pela metade e a luz some, então some o brilho verde ou amarelo no chão.
  - Suponho que leia igual, mas não vi.
- Golpe perto de parede, de árvore ou de outro jogador (M2), e alvo a mais de 2 m (M4).
- O pico do quadro do golpe com a máquina livre (resposta 5).
- O caminho online e o que os outros jogadores veem.

## Só melhora com crédito

Nada. Tudo aqui é código.

## Decisão do Diretor necessária

- Se o efeito pode atravessar parede por 0,4 s (M2), caso a equipe prefira manter assim.
- Os golpes de arma "irem até o alvo" (ficha: "vai até o alvo e o empurra") antes ou depois dos efeitos (M4). É jogabilidade, fora do papel de efeitos.
