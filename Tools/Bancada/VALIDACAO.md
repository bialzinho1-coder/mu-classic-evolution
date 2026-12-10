# Validação das contas da Bancada (2026-12-09)

**Pergunta:** os avisos da bancada (`pagina/contas.js`) dão os mesmos números dos scripts de medição da equipe?

**Como foi conferido.** Os scripts de `Tools/Blender/heroi/` (`medir.py`, `bracos.py`, `medir2.py`, `medir_armas.py`) são numpy puro: não precisam do Blender, então rodaram direto no Python (o Blender não foi aberto). `testes/referencia.py` roda esses scripts; `testes/validar.mjs` roda no Node (v24) **o mesmo `contas.js` que a página usa**, com a arma montada pela regra do jogo (`montagem.js`). Os dois leem o mesmo `hero_knight.glb` e as mesmas armas de `Client/Assets/Models/Armas/` (iguais byte a byte às de `Documentation/Armas/producao/prontas/`, que `medir_armas.py` usa). Quadros: 30 por segundo, `round(duração × 30) + 1`, como `medir.py`.

```
python Tools/Bancada/testes/referencia.py Tools/Bancada/saida/referencia.json
node   Tools/Bancada/testes/validar.mjs
```

**Resultado: maior diferença 0,0000 em todas as medidas dos 4 casos** (tolerância 0,05). A tabela completa fica em `saida/validacao.txt` (fora do git).

## Lado a lado (mínimo .. máximo no clipe; bancada = scripts nos dois casos)

| Caso | Medida | Bancada | Scripts | Dif. |
|---|---|---|---|---|
| **Idle** (parado), 903 na direita | punho direito (°) | 15,52 .. 22,33 | 15,52 .. 22,33 | 0 |
| | cotovelo direito, flexão (°) | 8,00 .. 14,63 | 8,00 .. 14,63 | 0 |
| | joelho esquerdo, para a frente (cm) | 2,69 .. 5,68 | 2,69 .. 5,68 | 0 |
| | sola esquerda (cm) | -0,02 .. 0,02 | -0,02 .. 0,02 | 0 |
| | quadril de lado, amplitude (cm) | 6,43 | 6,43 (o crítico registrou 6,4 em 2026-12-07) | 0 |
| | lâmina ao corpo (cm) | 9,10 .. 15,00 | 9,10 .. 15,00 | 0 |
| **Attack** (golpe de uma mão), 903 | punho direito (°) | 0,56 .. 24,00 | 0,56 .. 24,00 | 0 |
| | cotovelo direito (°) | 11,40 .. 90,53 | 11,40 .. 90,53 | 0 |
| | joelho esquerdo, ângulo (°) | 138,64 .. 168,55 | 138,64 .. 168,55 | 0 |
| | ponta da arma ao chão (cm) | 19,42 .. 214,86 | 19,42 .. 214,86 | 0 |
| | palma direita ao cabo (cm) | 5,06 | 5,06 | 0 |
| **AttackDual**, 903 + 903 | punho esquerdo (°) | 2,37 .. 24,00 | 2,37 .. 24,00 | 0 |
| | palma direita / esquerda ao cabo (cm) | 5,06 / 4,84 | 5,06 / 4,84 | 0 |
| | pele da mão dentro do cabo D / E (cm) | 2,10 / 2,37 | 2,10 / 2,37 | 0 |
| | lâmina D / E ao corpo, mínimo (cm) | 14,96 / 16,20 | 14,96 / 16,20 | 0 |
| | ponta D / E, máximo (cm) | 257,14 / 256,75 | 257,14 / 256,75 | 0 |
| | quadros com a palma fora do cabo | 0 | 0 | 0 |
| **Attack2H**, 904 (a mais) | punho esquerdo (°) | 0,51 .. 40,16 | 0,51 .. 40,16 | 0 |
| | palma esquerda no cabo do espadão (cm) | 6,00 .. 6,14 | 6,00 .. 6,14 | 0 |
| | ponta ao chão, mínimo (cm) | 1,33 | 1,33 | 0 |

Os números do AttackDual e do Attack2H também batem com o que já estava gravado em `Documentation/Reports/2026-12-09_duas_armas/cliente/medir_dual_903.txt` (por exemplo punho_E 2,37..24,0; cabo_palma 4,84 e 5,06; lâmina ao corpo 14,96 e 16,2; punho_E do Attack2H 0,51..40,16).

Também conferido, para cada arma: o trecho do cabo, o raio do cabo e a guarda achados pela bancada são os de `medir_armas.Weapon` (diferença 0).

## O que pode não bater, e por quê

- **Nada não bateu nos casos conferidos.** As contas foram traduzidas linha a linha. A conferência com `glb.py` é nos quadros inteiros (k/30 s): lá a pose é a mesma; entre quadros a bancada interpola a rotação por slerp e `glb.py` por lerp normalizado (ver "Correção de fidelidade" no fim).
- **O boneco que aparece na tela** usa a mesma conta das medidas (`glb.js poseNosOssos`), também entre quadros.
- **Cotovelo de lado** dá 0,0 em todos os clipes: o gerador faz o cotovelo como dobradiça exata. A medida fica para quando entrar animação feita de outro jeito.
- **Avisos que a bancada já mostra nesses casos** (não são erro de conta): no Attack2H o punho esquerdo chega a 40,16° (passa de 40: vermelho num quadro, amarelo em outros) e a ponta do espadão desce a 1,33 cm do chão (amarelo, provisório). Com o 904, os clipes sem versão 2H (SkillDown etc.) deixam a mão esquerda fora do cabo em todos os quadros — o mesmo "esq. solta" do relato de 2026-12-08 (`medidas.txt`).
- **Não conferido:** a pose da tela contra o jogo rodando (Godot), e o escudo no antebraço (a regra de `MountShield` foi traduzida, mas não foi fotografada lado a lado com o jogo).

## Marcha (rodada 2, 2026-12-09)

**Pergunta:** as contas de marcha da bancada (`contas.js` `analisarMarcha`, as mesmas da página) dão os números do roteiro do coordenador (`marcha2.mjs`)?

**Como foi conferido.** `testes/validar_marcha.mjs` refaz à parte as definições do roteiro (200 amostras por ciclo em t = i·T/200; dobra = 180° − ângulo quadril–joelho–tornozelo; tranco = maior |Δdobra|/Δt entre amostras vizinhas; simetria = maior |esq(i) − dir(i + 100)|) e compara com a bancada no Walk e no Run do `hero_knight.glb` do jogo. A velocidade do chão sai de `MovementRules.cs` (2,2 e 4,5 m/s), a mesma leitura do servidor. O roteiro original também foi rodado de novo e deu os mesmos números.

```
node Tools/Bancada/testes/validar_marcha.mjs [arquivo.glb]
```

**Resultado: nas medidas de mesma definição a diferença é 0,0000** (joelho mín. e máx., tranco e a amostra dele, simetria e a amostra dela; tolerância 0,05). A tabela completa fica em `saida/validacao_marcha.txt`.

| Medida | Walk esq. | Walk dir. | Run esq. | Run dir. | Igual ao roteiro? |
|---|---|---|---|---|---|
| Joelho no ciclo (°) | 6,3 .. 53,2 | 6,3 .. 54,1 | 6,3 .. 120,0 | 6,3 .. 120,2 | sim |
| Tranco (°/s) | 700 | 693 | 1230 | 1168 | sim |
| Simetria do joelho (°) | 9,5 | | 13,8 | | sim |
| Pé no chão (% do ciclo) | 61,0 (roteiro 52,0) | 60,0 (53,5) | 32,5 (29,0) | 31,5 (30,0) | definição diferente |
| Joelho no apoio (°) | 7,3 .. 36,8 (roteiro 7,1 .. 36,8) | 6,3 .. 35,8 (roteiro 6,3 .. 38,9) | 10,6 .. 62,0 (6,3 .. 62,0) | 26,4 .. 61,6 (20,6 .. 61,6) | definição diferente |
| Ponta do pé no apoio (m/s) | 1,98 .. 2,42 (roteiro 0,96 .. 2,42) | 1,91 .. 2,22 (0,09 .. 2,22) | 4,16 .. 4,68 (2,86 .. 4,80) | 4,41 .. 4,61 (3,67 .. 4,61) | definição diferente |

**Diferenças declaradas.** (1) O apoio da bancada é o critério de `medir.py` (tornozelo ou dedos até 1,5 cm do mais baixo, maior trecho contínuo), não "ponta abaixo de 4 cm": pega o contato do calcanhar e dá 60% de apoio no Walk, como gente. (2) A velocidade da ponta é medida só com o pé plano (dedos até 0,5 cm do mais baixo, `medir.py` flat): enquanto o calcanhar toca e os dedos ainda descem, a ponta não deve andar à velocidade do chão, e o roteiro contava esse trecho (daí os 0,09 e 0,96 m/s).

**Avisos de marcha no jogo de hoje.** Walk: apoio máx. 36,8° e 35,8° (vermelho; só os primeiros 60% do apoio contam, e por isso a perna direita dá 35,8° e não os 38,9° do apoio inteiro), saída do chão 7,3° e 6,3° (vermelho: perna reta no limite do gerador, 0,9985), tranco 700 e 693 °/s (vermelho), simetria do joelho 9,5° (vermelho), deslize 10,2% e 13,2% (amarelo), ciclo de 25 quadros (ímpar, amarelo). Run: apoio máx. 62,0° e 61,6° (amarelo), tranco 1230 e 1168 °/s (amarelo), simetria 13,8° (vermelho), deslize 7,6% (amarelo, esquerda), ciclo de 21 quadros (ímpar, amarelo).

**Servidor (linha de comando).** Sem candidato: `/indice.json` dá `"candidato": null`, `/candidato/hero_knight.glb` dá 404 e a página abre como antes. Com `--candidato` numa cópia do herói do jogo: `/candidato/<nome>` serve o arquivo (200); `../servir.py`, `..%2F`, `%2E%2E/`, `<nome>/../outro`, outro arquivo da mesma pasta, barra invertida e caminho absoluto dão 404. Aprovação com `"modelo": "outro"` dá 400.

**Navegador (painel embutido).** Walk e Run com o bloco Marcha, o gráfico (curvas, faixa de gente, apoio, linha do quadro) e o clique no pior valor (vai ao quadro 4); troca jogo ↔ candidato pelo botão e pela tecla C mantendo o quadro (4 de 25, 16%) e a arma; Attack esconde o bloco; um veredito de teste gravou `"modelo": "candidato"` e foi apagado; console sem erro. O candidato usado era uma cópia do herói do jogo, então as curvas coincidem: a troca com um candidato diferente de verdade não foi vista.

## Vídeo de referência (rodada 3, 2026-12-10)

**Servidor (linha de comando, porta de teste).** `/videos.json`: 45 vídeos da pasta `Research/VideosMU/2026-12-07`, todos com a linha do catálogo (a segunda leva aparece nos dois catálogos; vale a linha mais detalhada) e as fichas que os citam (F1–F17, G1–G13, com os trechos "qN–M"). Vídeo inteiro: 200, 11 020 217 bytes. `curl -r 0-99`: 206, `Content-Range: bytes 0-99/11020217`, 100 bytes, `Accept-Ranges: bytes`; `-r 10978000-`: 206 com o resto; `bytes=-500`: 206, 500 bytes; faixa além do fim: 416. Sair da pasta (`../`, `%2F`, `%2E%2E`, barra invertida, caminho absoluto, `CATALOGO.md`, `.jpg` da pasta): 404. `--videos` numa pasta que não existe: `{"pasta": null, "videos": []}` e o vídeo dá 404; a página abre com "sem vídeos". POST `/referencia`: par válido gravado (200) e apagado (`acao: apagar`); inválidos com 400 (`../x.mp4`, saída antes da entrada, impacto fora do trecho, vídeo que não existe), origem de fora 403, `text/plain` 415.

**Codecs.** Lidos com `ffprobe` (só leitura, já instalado): os 45 são H.264 High, yuv420p, 1920×1080 com rotação −90 (celular em pé), 30 q/s, áudio AAC. No navegador embutido **os 45 tocaram** (`loadeddata` em cada um, um por vez, todos em 1080×1920 já girados). Nenhum precisou de conversão.

**Navegador embutido.** Walk + 233821 (G2, "anda com as lâminas para o chão", trecho q36–70 pelo botão da ficha): entrada 1,20 s, saída 2,37 s. Juntos: quadro 1 → 1,247 s, 2 → 1,293 s, 20 → 2,133 s (esperado 2,133 s); tocando, o vídeo seguiu o herói (42% → 1,71 s, 95% → 2,28 s; esperado 1,69 e 2,31) e na volta do laço; pausado em 56% → 1,853 s (exato). Arrastar a faixa do vídeo em 1,78 s levou o herói ao quadro 12 e o vídeo a 1,760 s (o quadro do herói). Sozinho, o laço ficou dentro do trecho; o passo deu 0,0333 s. Sobreposto: opacidade 0,4, tamanho 0,9 e espelhar aplicados. Par gravado, "▶ vídeo" apareceu no Walk, "Abrir" recarregou trecho e sobreposição, "Apagar" tirou o par. Attack + 182602 (F9, q4–38) com impacto em 0,75 s: "vídeo em 53% do trecho, clipe em 32%; o vídeo acerta 20,9 pontos depois (167 ms no tempo do clipe; 243 ms no do vídeo)"; a marca azul-clara apareceu na faixa do herói. Trocar de vídeo soltou o anterior. Marcha, gráfico, Jogo/Candidato (tecla C; a tecla não dispara digitando na busca) e o painel continuam. Achado e corrigido no caminho: a barra de quadros do herói voltava ao quadro de antes ao arrastar (a pausa repunha a barra antes de ler o valor), defeito desde a rodada 1.

**Revisão do QA (2026-12-10) e correções.** `/modelos/` com nome começado por `//`, com `C:`, com `..` ou com barra invertida: 404 (o nome é conferido antes de virar caminho; antes, `//maquina/pasta/x.glb` fazia o Windows procurar na rede antes da checagem de pasta). Pedido com cabeçalho `Host` que não é `127.0.0.1:<porta>` nem `localhost:<porta>`: 403, em GET e POST. JSON de 4000 níveis no POST: 400 (antes derrubava a conexão). Trocar de vídeo com a velocidade em 0,5×: o vídeo novo continua em 0,5× (medido no navegador embutido, duas trocas). Depois das correções a página abriu sem pedido falho nem erro no console, com a 904, o machado 45 e o escudo 3005 montados. Anotado, sem corrigir: corpo de pedido lento prende uma linha de atendimento; duas bancadas em portas diferentes podem perder uma gravação; nomes de clipe e de item vão à página sem escape (origem interna); com o foco num controle deslizante, a seta do teclado move o quadro do herói.

**Memória.** Com herói, candidato e um vídeo abertos: 59 MB de memória JS na página e 785 MB livres na máquina (de 7,5 GB).

**Não visto:** o painel em tela de celular de verdade; vídeos `.webm`/`.mov` (não há nenhum na pasta); um par gravado sendo usado pelo gerador (o par é só anotação).

## Esqueleto, pesos e deformação (rodada 4, 2026-12-10)

**Teste de linha de comando.** `node testes/validar_esqueleto.mjs` (grava `saida/validacao_esqueleto.txt`) refaz à parte, no próprio teste, cada número do bloco "Esqueleto e malha" e a deformação dos 24 quadros do Walk do jogo (t = q·T/24), do jeito do diagnóstico do coordenador, e compara com `pagina/esqueleto.js` (as mesmas contas que a página usa). Tudo bateu. Números do herói do jogo:

- 1 pele, 65 juntas, nenhum nome repetido, nenhum osso solto (só a raiz `DK2Skeleton`, pai das juntas). Descanso × ligação: 7,7·10⁻⁶ (RightToe_End).
- Simetria do descanso (esquerda × espelho da direita, cm do jogo): UpLeg 0,70, Leg 0,70, Foot 1,57, ToeBase 1,41, Toe_End 1,48, Shoulder 0,70, Arm 0,70, ForeArm 0, Hand 1,55. Quadril E z −5,66 × D +5,27 cm do modelo; tornozelo E x −3,32 × D −2,54.
- Peso da perna errada (vértices acima de 5/15/30/50%): Body_Pants E 348/113/5/0, D 435/150/0/0; Set1_Pants.005 E 680/412/214/0, D 734/351/80/0; botas e armaduras 0 (Set1_Armor.005: 1 vértice acima de 5%).
- Walk, pior dos 24 quadros (estica máx. / arestas fora do limite): Set1_Pants.005 E 2,78× / 56, D 1,93× / 38; Body_Pants E 1,86× / 25, D 1,55× / 16; Set1_Boots.005 E 1,67× / 34, D 1,55× / 47; Body_Boots E 1,53× / 29, D 1,66× / 41. Os valores de referência do coordenador (Set1_Pants esquerda 2,78× e 56; Body_Pants esquerda 1,86× e 25) foram reproduzidos.
- `validar.mjs` e `validar_marcha.mjs` continuam passando.

**Navegador embutido (servidor de teste, tela 1500×900).** Walk, os dois modelos (tecla C), com e sem "Armadura 1": cada pintura (textura, pernas, osso escolhido, deformação) × esqueleto ligado/desligado × raio X ligado/desligado, tocando e quadro a quadro, e as quatro vistas: sem erro no console. Visto de olho: esqueleto por cima da malha, perna esquerda azul do lado da câmera em "Lado esquerdo" e a direita laranja em "Lado direito"; nome da junta ao passar o mouse e junta escolhida ao clicar; magenta entre as pernas, na altura do alto da coxa, mais forte na esquerda com o conjunto 1 (são as placas da calça que cruzam o meio, ver abaixo); na deformação, vermelho na virilha da perna de trás. Varrendo os 26 quadros do Walk com o conjunto 1: o pior quadro da calça esquerda é o 2 (57 arestas, 2,79×; a calça direita no mesmo quadro: 19, 1,93×), o que bate com o teste (que olha 24 pontos do ciclo, não os 26 quadros). Custo da deformação: média 7,0 ms, máx. 10 ms por quadro (o primeiro de cada modelo ~57 ms, montando as arestas); com tudo desligado não roda conta nenhuma. Memória JS com os dois modelos e todos os modos já usados: 91 MB.

**O que isto diz sobre a suspeita dos pesos (medido, não provado):** a calça do conjunto 1 tem 214 vértices do lado esquerdo com mais de 30% de peso da perna direita, contra 80 do lado direito; e é a calça esquerda que mais estica no Walk (2,78× contra 1,93×). A mancha fica entre as pernas, a 33–57 cm de altura do modelo. O relatório `Documentation/Reports/2026-12-10_pesos_calca/MEDIDAS.md` mediu que esses vértices ficam a 7–13 cm do eixo da coxa (que tem 4,5–6,3 cm de raio): não são a coxa, são as placas da calça do conjunto 1, que cruzam o meio na frente e atrás e seguem as duas pernas. O clipe é quase igual dos dois lados, então a diferença entre os lados vem dos pesos dessas placas. Cortar o peso por lado foi testado e rasga as placas (estiramento de 2,25× para 4,89× no Walk): não é o conserto. Corrigir a peça não é da bancada. **Revisão do QA (2026-12-10):** contas, lados e teclas conferidos, sem regressão; corrigidos o texto do aviso (dizia "coxa") e uma parada da página em modelo sem pares de ossos Left/Right; ficam anotados: a simetria espelha em z=0 e o quadril está 0,2 cm fora do meio (os 0,70 cm amarelos de UpLeg, Leg, Shoulder e Arm são esse deslocamento; diferença real só em Foot e Hand), as arestas que cruzam o meio entram na cor mas não na contagem E/D do painel, nome de malha repetido pintaria a malha errada (hoje não há), o bloco estático é calculado uma vez por modelo mesmo com tudo desligado (por quadro, nada), pequena sobra de memória ao trocar de modelo com o esqueleto ligado, e o teste refaz à parte a regra da perna errada e a deformação, mas não a pose nem a simetria. **De passagem:** a luva direita estica ~3× em todos os clipes (Idle, Walk, Run; Body_Gloves 2,99×, Set1_Gloves 3,24×, 36 a 62 arestas), provavelmente os dedos fechados na pegada; não foi investigado.

**Não visto:** se o magenta/vermelho bate com o que o Diretor vê no jogo (a bancada anima pelo three.js, o jogo pelo Godot); outras classes; tela de celular; mistura entre clipes.

## Composição de efeitos (rodada 5, 2026-12-10)

**Teste de linha de comando.** `node testes/validar_composicao.mjs` (grava `saida/validacao_composicao.txt`): 48 conferências, todas passaram.
- A composição de exemplo `composicoes/AttackDual_903_903.json` (gravada pela própria página, pelo servidor) valida e é igual à padrão pela regra, sem nenhum valor manual.
- Ida e volta do formato (texto → objeto → texto) igual, também com valores manuais, âncora de osso com deslocamento e nota.
- A regra, lida do código do cliente (só leitura): a tabela `TrailWindow` da bancada é a de `Game.Skills.cs`; `keep` 0,14 e `from` 0,35 são os de `WeaponTrail.Follow`; o acerto 0,32 é o `ImpactFraction`; a janela padrão do AttackDual é 0,12–0,50 (nome de base Attack).
- Em 6 instantes do AttackDual (903 + 903), as pontas das duas fitas (no instante e numa amostra do meio) batem com as âncoras calculadas à parte (caixa da malha da arma, pegada e mão): maior diferença 2,4·10⁻⁶ cm. A opacidade de cada amostra é (1 − idade/persistência)². Antes da janela e depois de fim + persistência não há fita. A fita em t não depende do caminho (ida, volta, contexto novo).
- Dez composições inválidas recusadas com mensagem pela página e pelo servidor (`composicoes.py`, rodado pelo Python), e a normalização do servidor é igual à da página.
- O diagnóstico acha a janela invertida e a fora do clipe (vermelho), o acerto fora (amarelo), a âncora em osso que não existe e a arma que falta (vermelho), e a sobra no fim do clipe com o valor certo.
- `validar.mjs`, `validar_marcha.mjs` e `validar_esqueleto.mjs` continuam passando.

**Servidor (curl, porta de teste).**
- Lista e abrir: 200. Nome com `..%2F`, com ponto, ou que não existe: 404.
- Host de fora: 403. Origin de fora: 403. `text/plain`: 415. Corpo de 40 KB: 413. JSON com 5000 níveis: 400.
- Esquema incompleto: 400 com a lista dos erros. Apagar com nome `../aprovacoes`: 400. Apagar um que não existe: 404.

**Navegador embutido (tela 1500×900).**
- **Rastros:** AttackDual com 903 + 903, "Nova pela regra". As duas fitas aparecem seguindo as lâminas e terminam nas espadas, nas vistas de frente e de lado. Conferi indo de quadro em quadro para a frente e para trás (6, 8, 9, 8, 7, 12, 16, 14 e a seta ←) e tocando a 0,25× e a 1×. As âncoras aparecem com o nome (tecla A).
- **Alças:** arrastar a alça do fim do rastro da direita para 35% mudou o valor para manual e o aviso de ponta parada sumiu. Persistência, cor e início na lâmina mudaram o desenho na hora. "↺ regra" voltou o acerto para 0,32.
- **Salvar e abrir:** salvar, recarregar a página e abrir devolveu a mesma composição (igual ao arquivo, com o valor manual). A composição de teste foi apagada pela própria página.
- **Candidato:** a troca para o candidato (tecla C) com a composição ativa continuou desenhando.
- **Casos de borda:** composição inválida por `window.bancada.aplicarComposicao` volta com os erros. Attack com uma espada dá um rastro só. Outro clipe na tela dá o aviso "outro clipe" e não desenha. "Desligar" esconde as trilhas e os avisos.
- **Console:** nenhum erro. Memória JS: 77 MB.
- **Custo:** com a composição ativa, as duas fitas custam ~0,7 ms por quadro (medido no Node, 30 instantes do AttackDual). Sem composição, nada roda.

**Estado do AttackDual (903 + 903).**
- **Avisos do corpo:** nenhum nos 25 quadros, no modelo do jogo e no candidato. Acerto em 32% (quadro 8).
- **Ponta da lâmina:** a espada da direita corta rápido entre ~22% e ~33% do clipe, com até ~49 m/s, e depois fica parada. A da esquerda corta entre ~31% e ~38%.
- **Janela padrão:** com 0,12–0,50, o rastro da direita fica ligado com a lâmina quase parada em 40% da janela (21,9–24% e 38,6–49,7%): o aviso é amarelo. O da esquerda fica parado em 12%.

**Diferenças entre o rastro da bancada e o do jogo (para o adaptador):**
- **Rastro no ataque normal:** o jogo hoje não liga rastro nele, só nos golpes "Skill…" (`StartSkillTrail`), e só na arma da mão direita (`_sword`).
- **Tempo:** no jogo a janela é escalada pela velocidade do golpe (`seconds = duração / SpeedScale`), mas o `keep` é tempo real, não escalado. Na bancada tudo é tempo do clipe a 1×.
- **Amostragem:** o jogo amostra a cada quadro da tela e alisa (Catmull-Rom, 3 passos). A bancada amostra a 1/120 s, em linha reta.
- **Onde a fita fica:** no jogo ela fica no mundo (TopLevel); se o herói anda ou gira no golpe, o desenho muda. Na bancada o herói fica parado.
- **Corte:** o jogo corta a fita quando o clipe é trocado (`whileClip`, keep para 0,06). A bancada não.
- **Aparência:** material de brilho com miolo branco, `Tint` 1,6 (1,0 e cor saturada nos golpes do lote 1 e 2) e brilho de tela no jogo. A bancada desenha aditivo, cor × força ÷ 1,6, sem miolo. O formato v1 não tem o "saturado".
- **Lâmina:** o eixo é o mesmo BladeAxis. Para a 903 (um nó só) dá o mesmo. Uma arma de vários nós precisa conferir.
- **Pose:** as contas usam a pose de `glb.js`, e a tela anima pelo three.js. Pode haver décimos de grau entre a fita e a espada desenhada.

**Não visto:** o rastro no jogo (Godot), lado a lado com a bancada; tela de celular; outras armas além da 903 e da espada do arquivo; habilidades com tabela própria de tempos.


## Correções da rodada 5 (2026-12-10)

**Testes.** `validar.mjs`, `validar_marcha.mjs`, `validar_esqueleto.mjs` e `validar_composicao.mjs` passam; o teste novo `python -B testes/validar_composicao.py` passa.
- `testes/casos_composicao.json`: 52 casos (13 aceita, 39 recusa), lidos pelos dois testes; página e servidor dão o veredito escrito em todos. Entram: `\n` no fim de nome, cor e id; id, `de` e `ate` que são lista, objeto ou número; `903.0` e `1.0` (aceitos como inteiro, gravados como inteiro); nota com 400 e 401 caracteres fora do plano básico (800 unidades UTF-16 no JavaScript); nomes reservados do Windows em várias caixas (e CONSOLE aceito); id repetido com outra caixa; versão principal 2, em texto ou true; `versao_menor` maior (aceita com aviso); bloco, tipo de âncora, tipo de evento e campo desconhecidos (aceitos e conservados).
- O exemplo é conferido contra valores escritos no teste (não contra a própria função): as duas fitas `no_jogo_hoje: false`, janela 0,12–0,50, persistência 0,14, lâmina 0,35, cor #cce6ff, opacidade 0,85, força 1,6, tudo "proposta"; acerto 0,32 "regra".
- Lido dos .cs: a cor sem estilo de `SkillTrailColor` (0,8; 0,9; 1; 0,85 = #cce6ff, 0,85), a força 1,6 sem "saturated" (1,0 com), e a condição de `StartSkillTrail` (só "Skill…", menos `SkillDefense`). Um SkillSlash com a 903 sai com um rastro, `no_jogo_hoje: true`, janela, persistência e lâmina "regra", cor e força "proposta".
- O desconhecido gera os três avisos e sobrevive à ida e volta; o servidor normaliza igual à página.
- Arma sem malha (lâmina no padrão do jogo): o diagnóstico dá o aviso amarelo (conferido no Node com o eixo vazio).

**Servidor (curl, porta de teste).** id em lista, `de` em objeto, nome com `\n`, nome `nul`, corpo que é lista, `substituir` em texto, apagar com nome em lista: 400 com mensagem (antes, id em lista deixava a conexão sem resposta). Gravar `attackdual_903_903` sem `substituir`: 409. `GET /composicao/CON`: 404. Qualquer exceção não prevista agora vira 400/500 em JSON.

**Navegador embutido.**
- `escolherArmas(99999)`: `{ ok: false, erro }` e as armas ficaram como estavam. Clipe que não existe: `{ ok: false, erro }`. `aplicarComposicao` com arma da esquerda inválida ou clipe que não existe: erro, e nem armas nem clipe mudaram.
- "Nova pelo padrão" no AttackDual: status "1 regra · 14 proposta · 0 manual"; os rastros com "↺ voltar para o padrão", o acerto com "↺ voltar para a regra".
- O exemplo foi regravado pela página: ela perguntou antes de gravar por cima, o servidor gravou com `substituir: true`. Recarregar e abrir devolveu a composição igual ao arquivo.
- Com um bloco desconhecido, `versao_menor` 2 e um campo a mais: os três avisos aparecem, a trilha desconhecida não é desenhada (só rastro_dir, rastro_esq e o acerto na linha do tempo) e fica no objeto. Nada disso foi gravado.
- Teclado: com o controle de força em foco, → não mudou o quadro; sem foco, mudou. Com a caixa "ligado" em foco, o espaço não tocou o clipe.
- Console: nenhuma mensagem.

**Ficam anotados (não corrigidos nesta rodada):**
- A força na bancada (cor × força ÷ 1,6, aditivo) não é o brilho acima de 1 do jogo.
- A fita fica no espaço do herói na bancada; no jogo, no mundo.
- `verticesDaArma` aplica a transformação do nó da arma, e o desenho não; hoje nenhum nó de arma tem transformação, então dá o mesmo.

**Não visto:** o arquivo lido pelo Godot (o adaptador não existe ainda); a resposta 500 de uma exceção do servidor, que não consegui provocar de fora (o caminho está no código); o aviso de arma sem malha na tela (só no Node: todas as armas do arquivo têm malha).

## Alvo de treinamento e rajada de impacto (rodada 6, 2026-12-10)

**Testes.** `validar.mjs`, `validar_marcha.mjs`, `validar_esqueleto.mjs` e `validar_composicao.mjs` (86 conferências) passam; `python -B testes/validar_composicao.py` passa com os 94 casos de `testes/casos_composicao.json` (52 da rodada 5, ajustados, e 42 novos de alvo, âncoras alvo/mundo e rajada), com o mesmo veredito na página e no servidor.
- Lido dos .cs (só leitura): a distância do alvo = `AttackRange` 2,4 − `ChaseSlack` 0,4 de `Game.cs`; o servidor aceita até `PlayerReach.Melee` 35 × `WorldScale` 0,12 = 4,2 m. A rajada padrão = `SkillEffects.Burst` do `Slash` (18, 0,35 s, velocidade 1,5 × 1,5 e × 3, gravidade 4, esfera 0,1 m × 0,6–1,4). O acerto do ataque normal (`ApplyOnlineHitAsync`) não chama `Burst`: rajada `no_jogo_hoje: false`.
- Ponto de contato das duas rajadas = busca à parte (lâmina em 4001 pontos, cilindro conferido por conta própria): diferença 0,00 mm. O ponto fica na superfície do alvo.
- Posição das partículas = conta à parte (sorteio e cone escritos de novo no teste): 144 partículas em 8 instantes, diferença 0. Toda partícula nasce dentro do cone. Mesma semente = mesmo resultado (contexto novo, depois de ir e voltar); semente diferente = outras partículas. Antes do disparo e depois da vida: nenhuma.
- Arrastar o acerto leva as duas rajadas o mesmo tanto. Um arquivo v1.0 (sem alvo nem rajada) abre, valida e continua 1.0 ao regravar.
- Diagnóstico: quanto falta para cada lâmina bate com a busca à parte; com o alvo a 1,5 m e 0,4 m para a direita a lâmina direita chega; a 1,0 m e 0,4 m entra no corpo ~200 ms antes do acerto (amarelo); atraso de 100 ms, rajada no centro do alvo (dentro do corpo), rajada em 90% (sobra), 100 partículas, partícula de 0,5 m, âncora de mundo longe e contato sem alvo dão o aviso certo.
- Custo: as duas rajadas por quadro, ~0,15 ms no Node (30 instantes). Sem composição nada roda.

**Navegador embutido (porta de teste).** AttackDual 903 + 903, "Nova pelo padrão":
- O boneco aparece à frente do herói com o contorno do corpo; os dois rastros; no acerto as duas rajadas saem do ponto do alvo mais perto de cada lâmina. `estado()` mostra o alvo e, por rajada, o disparo (0,256 s e 0,273 s), o ponto e as partículas vivas.
- Quadro a quadro 8 → 13 → 8 e de novo 13 e 9: a média das partículas em cada quadro é a mesma nas idas e voltas (9 casas), e também depois de tocar.
- Arrastar o acerto para 41,7% levou as duas rajadas juntas (+0,078 s). Arrastar o marcador da rajada soltou (manual, 50%); "prender ao acerto" voltou.
- Editor: quantidade 30, abertura 90, onde → âncora alvo_peito, direção para cima: aplicaram na hora. Velocidade mínima 9 (acima da máxima) foi recusada com a mensagem e nada mudou. Alvo a 1,5 m e 0,4 m: o aviso virou "no acerto está 0,12 m dentro do corpo do alvo". Desligar o alvo, "+ rajada", "+ rastro", ✕ e "voltar para o padrão" funcionaram.
- O exemplo foi regravado pela página (perguntou antes de gravar por cima). Recarregar e abrir devolveu a composição igual ao arquivo. "Desligar" esconde alvo, rastros e partículas.
- Console: nenhuma mensagem.

**O que o diagnóstico diz do exemplo (alvo a 2,0 m, raio 0,3):**
- **Nenhuma lâmina chega ao alvo no acerto.** A direita passa a 0,35 m do corpo (amarelo), a esquerda a 0,96 m (vermelho: no acerto ela ainda está alta).
- A direita avança mais em 33,0% do clipe (8 ms depois do acerto) e passa mais perto (0,28 m) em 45,5%, já descendo. A esquerda avança mais e passa mais perto em 35,1% (0,38 m).
- As espadas cortam pelos lados (cerca de 0,4 m para cada lado da linha do herói), não pelo meio. Um boneco bem à frente só é tocado de perto (cerca de 1,0 m); deslocado 0,4 m para a direita, a espada direita chega dele a 1,5 m. É uma diferença entre a animação e a distância em que o jogo para o herói, não um defeito da conta.
- As rajadas nascem a 0,35 e 0,41 m das lâminas (amarelo: "longe da lâmina"), porque o contato é o ponto do alvo mais perto da lâmina e ela não encosta.

**Ficam anotados (não corrigidos):**
- O sorteio e a distribuição do cone não são os do Godot: a mesma semente não dá as mesmas partículas no jogo.
- O corpo do alvo é um cilindro; a cabeça e o poste desenhados ficam dentro dele.
- O herói não anda nem gira na bancada, então "a rajada fica no mundo" e "fica no espaço do herói" dão o mesmo aqui.

**Não visto:** a rajada no Godot (Entrega 4); outras armas além da 903; outros clipes de golpe com o alvo; telas pequenas com o painel de rajada aberto (é comprido).

## Correções do QA na rodada 6 (2026-12-10)

**Testes.** `validar_composicao.mjs` (95 conferências, com a seção nova "8. correções da rodada 6") e `python -B testes/validar_composicao.py` (116 casos, os mesmos vereditos na página e no servidor, e `listar()` aguentando 6 arquivos ruins) passam.
- "Ida e volta" agora é de verdade: t1, t2, t0 e t1 no MESMO contexto; o t1 da volta é igual ao da ida e ao de um contexto novo. O tempo das partículas sai como medida (≈ 0,05 ms por quadro nesta máquina), não como conferência.
- Contato na parte que corta (0,35 à ponta, `desde`): contra busca à parte, também com desde 0,9. A distância das lâminas ao alvo no acerto não mudou (0,349 e 0,957 m).
- Alvo desligado: rajada de contato e rajada presa a âncora do alvo não disparam e dizem "pede o alvo ligado". Teto do desenho: 1025 partículas somadas dão o aviso, 1024 não.
- Propriedades das partículas que não dependem do sorteio copiado (2560 partículas): todas dentro do cone, velocidade e tamanho nas faixas, todas no ponto no disparo, e com abertura 0 a queda é ½·g·t².
- Valor desconhecido (direção, ponto do alvo, forma de quando/onde) é conservado e não desenhado, com aviso; dois acertos são recusados; números com 400 dígitos, 1e400 e surrogate solto são recusados nos dois validadores.

## Medidas do golpe (rodada 7, 2026-12-10)

> **Superado em parte pelas correções do QA (seção seguinte):** as fases agora seguem a ANIMATION_BIBLE §4 (a execução contém o acerto; o acerto não fecha fase), a pose segurada usa beta absoluto do perfil, as medidas sem referência são classe "medida" e a referência de partida foi regravada. Os números de fases e de registros abaixo são os da primeira versão.

**Testes.** `node testes/validar_golpe.mjs`: 52 conferências passam, e `validar.mjs`, `validar_marcha.mjs`, `validar_esqueleto.mjs`, `validar_composicao.mjs`, `validar_composicao.py` e `referencia.py` continuam passando.
- Fases: antecipação + execução + recuperação = T (diferença ≤ 1e-12 s) para alfa 0,15, 0,25, 0,35 e 0,6; a pose segurada fica dentro da recuperação; o início do corte bate com uma busca à parte.
- Velocidade da ponta: a diferença central da página = conta à parte nas 97 amostras (diferença 7e-15 m/s); o caminho bate. Uma derivada fina feita à parte (passo de 0,1 ms) dá o pico 1,7% acima do da amostragem fixa (48,88 × 48,07 m/s à direita; 50,19 × 49,31 à esquerda): a amostragem de 1/120 s arredonda o pico para baixo nesse tanto.
- O clipe contra ele mesmo: 42 medidas e as duas curvas com diferença 0. Com o alvo a 2,4 m, só mudam as duas medidas que dependem do alvo.
- `medidas.py`: a referência gravada numa pasta temporária reabre com o mesmo JSON; o mesmo nome com outra caixa dá 409 sem "substituir"; com "substituir" fica um arquivo só. Recusa formato e versão errados, infinito, lista curta, surrogate solto, nome com "../" e inteiro de 400 dígitos.
- Referência de partida `referencias/medidas/AttackDual_903_903_jogo.json` × herói do jogo: diferença 0 nas 42 medidas e nas curvas, no Node e na página. O candidato também dá 0: o `hero_knight.glb` candidato só difere do jogo nos clipes Walk, WalkDual e Walk2H (até 0,29 m), não nos golpes.
- A mudança brusca e o pico do cotovelo direito batem com conta à parte; o ângulo entre rotações dá 90° num giro de 90°; medir de novo num contexto novo dá exatamente o mesmo.
- Achado e corrigido: na página, duas medidas de distância ao alvo saíam 3e-8 a 9e-8 m diferentes da referência, porque o cache de poses do rastro arredonda o instante ao µs e a tela já tinha visitado um instante vizinho. `medirGolpe` agora usa cache próprio.

**AttackDual 903 + 903 do jogo** (0,800 s; acerto da regra 32,0% = 256 ms; alvo a 2,0 m, raio 0,30; m do jogo; ms a 1×):

| Medida | Direita | Esquerda |
|---|---|---|
| Caminho da ponta | 8,92 m | 9,02 m |
| Velocidade máxima da ponta | 48,1 m/s no quadro 7 (28,1%) | 49,3 m/s no quadro 9 (36,5%) |
| Alcance da ponta à frente | 1,52 m (32,3%) | 1,55 m (35,4%) |
| Pico − acerto | −31 ms | +36 ms |
| Alcance máximo − acerto | +2 ms | +27 ms |
| Mais perto do alvo − acerto (parte que corta) | +311 ms (70,8%), 0,27 m | +27 ms (35,4%), 0,39 m |
| Lâmina ao alvo no acerto | 0,35 m (fora do ≤ 0,10 provisório) | 0,96 m (fora) |

- Fases (alfa 0,25): antecipação 200 ms (25,0%), execução 56 ms (7,0%), recuperação 544 ms (68,0%); pose segurada 192 ms (45,8–69,8%, beta 0,03). O início do corte não muda entre alfa 0,15 e 0,35.
- Fim do golpe → IdleDual: a maior diferença é a cabeça (Head), 5,6°; o quadril, 0,3 cm.
- Velocidade angular máxima (esq. / dir., graus/s): ombro 1056 / 1198; cotovelo 1198 / 1101; punho 983 / 909; quadril 379 / 378; joelho 215 / 218. Mudança brusca maior: punho esquerdo, 911 graus/s no quadro 7.
- Registros (perfil ataque_duplo): 1 dentro (acerto antes do corte por andar, erro objetivo), 2 fora (as duas lâminas no acerto, aviso técnico, gravidade 1), 39 sem referência, 1 artístico (só o Diretor). Sem nota.

**Alcance de todos os golpes** (`node cli.mjs alcance`, tabela inteira em `saida/alcance_golpes.md`; arma da postura; distância da parte que corta ao corpo do alvo no acerto, ≤ 0 = encosta):
- Encostam no alvo a 2,0 m **com raio 0,30**: só **SkillImpale2H** (−0,19 m). Com raio 0,50: também SkillThrust (−0,11), SkillSlash2H (−0,09) e Attack2H2 (−0,16).
- Quase (≤ 0,10 m com raio 0,50): Attack (0,08), Attack2 (0,09), SkillImpale (0,08), SkillDeathStab (0,06), AttackDual2 direita (0,08); com raio 0,30: SkillThrust 0,09, SkillSlash2H 0,07, Attack2H2 0,04.
- Não chegam (> 0,25 m mesmo com raio 0,50): SkillUp, SkillSpin, SkillSlash, SkillCyclone, SkillRage, SkillDefense, Attack2H, SkillSpin2H, AttackDual esquerda (0,76) e AttackDual2 esquerda (0,44); no meio ficam SkillDown (0,11) e AttackDual direita (0,15).
- Com o alvo a 2,4 m (o AttackRange sem a folga) só SkillImpale2H fica perto (0,01 m com raio 0,50); nenhum encosta.
- Alcance máximo − acerto: na maioria entre −50 e +45 ms; fora disso SkillDeathStab (+330 ms), AttackDual2 esquerda (+344), Attack2H (+438, o alcance máximo vem na recuperação) e SkillDefense (−220).
- Os golpes giratórios e de área (SkillSpin, SkillCyclone, SkillSpin2H, SkillRage) não são feitos para acertar um ponto à frente: a distância ao boneco à frente não diz se eles "acertam".

**O que estas medidas NÃO provam:** que o golpe é bom, pesa ou se lê (artístico, só o Diretor); o dano (o servidor não olha a lâmina); as velocidades no jogo (escalam com a velocidade de ataque); a mistura entre clipes que o jogo faz. Os limites do perfil são provisórios, com a fonte escrita.

**Navegador embutido (porta de teste).** AttackDual 903 + 903: a trajetória das duas pontas e das bases aparece na vista, o gráfico de velocidade com as fases e o acerto, as fases na linha do tempo, a tabela com 43 registros. Clicar no meio do gráfico levou ao quadro 12 de 24. Tecla G desliga (painel, faixas e linhas somem) e religa. `compararCom('AttackDual_903_903_jogo')` deu 42 medidas e as curvas com diferença 0; num clipe de 2H a comparação diz que a referência é de outro clipe. IdleDual (laço): último × primeiro quadro, 0,000002°. Gravar por cima sem "substituir" deu 409; referência com lista curta, 400. Parte A na página: o campo "Parte que corta: desde" aparece nas duas rajadas de contato; com o alvo desligado as duas dizem "não dispara (contato pede o alvo ligado)". Console: um erro antigo (montaPainel sem análise quando o candidato chega antes da primeira análise) foi corrigido com uma guarda; depois, nenhum.

**Não visto:** o gravar pela página com um nome novo (não foi gravado nada de teste: o gravar foi conferido no Node, numa pasta temporária); outras armas Dual além da 903; o candidato com golpes diferentes do jogo (hoje são iguais); telas estreitas com a tabela aberta.

## Correções do QA na rodada 7 (2026-12-10)

**Testes.** Passam todos:
- `node testes/validar_golpe.mjs`: 77 conferências;
- `python -B testes/validar_medidas.py`: 56 casos, 3 conferências da gravação e 18 das rotas HTTP;
- `validar_composicao.mjs` (95), `validar_composicao.py` (116 casos), `validar.mjs`, `validar_marcha.mjs`, `validar_esqueleto.mjs` e `referencia.py`.

**Classes.** Medida sem esperado com fonte é classe "medida": sem gravidade e fora da contagem. Erro objetivo e aviso técnico só aparecem com esperado e fonte. AttackDual: 2 dentro (as duas regras do corte), 2 fora (as duas lâminas no acerto, aviso técnico), 48 medidas sem referência, 1 artístico.

**Fases pela ANIMATION_BIBLE §4** (alfa 0,25; m e ms a 1×; ±1 amostra de 8,3 ms), batendo com os números do QA:

| Clipe (armas) | Antecipação | Execução (golpe) | Por arma | Recuperação | Pose segurada |
|---|---|---|---|---|---|
| AttackDual (903 + 903) | 200 ms (0–25,0%) | 100 ms (25,0–37,5%) | dir. 25,0–36,5%; esq. 26,0–37,5% | 500 ms | 192 ms (45,8–69,8%, < 1,5 m/s) |
| Attack (903) | 175 ms | 125 ms (21,9–37,5%) | – | 500 ms | não medida (sem perfil) |
| Attack2H (904) | 267 ms | 92 ms (26,7–35,8%) | – | 642 ms | não medida (sem perfil) |
| AttackDual2 (903 + 903) | 167 ms | 125 ms (20,8–36,5%) | dir. 20,8–33,3%; esq. 30,2–36,5% | 508 ms | 250 ms (38,5–69,8%) |

- A execução de cada arma contém o acerto (32%) nos quatro clipes. Ela bate com uma busca à parte (diferença 0).
- O fim da execução fica antes do corte por andar (55%) em todos os quatro.
- Casos de borda, em curvas feitas à mão:
  - pico depois do acerto, com um trecho menor antes: a execução é o trecho que termina antes do acerto;
  - só corta depois do acerto: sem fases, e diz por quê;
  - ponta parada: sem fases;
  - uma arma, duas armas (a execução do golpe é a união), nenhuma arma e sem acerto;
  - pose segurada de exatamente o mínimo conta, e 10 ms a menos não conta;
  - ponta a exatamente beta não conta como "abaixo";
  - sem beta (sem perfil), a pose segurada não é medida.

**Regras do jogo.** `perfis/regras_do_jogo.json` traz o acerto e o fim da execução ≤ 55%. O teste lê `ActionCutPoint = 0.55f` do Game.cs e confere. A regra vale também para golpes sem perfil (Attack2H: as duas ficam dentro).

**Referência de partida regravada** (versão 2, com o alvo e os parâmetros):
- Jogo: 52 medidas e as curvas com diferença 0, no Node e na página.
- Candidato: também 0 nos golpes.
- Comparar com o alvo a 2,4 m dá um aviso, e as 4 medidas do alvo ficam "alvo diferente", sem diferença. Com outro alfa, dá aviso, e as fases ficam "parâmetros diferentes".
- Comparar com referência ruim, nula ou de clipe que não existe devolve `{ ok: false }`, sem exceção.

**Validação das referências.** 56 casos compartilhados com o mesmo veredito na página e no servidor, entre eles:
- `medidas: ["qualquer"]`, valor null ou texto ou true, 1e400 e 400 dígitos;
- sem `curvas.armas`;
- origem vazia, com quebra de linha ou com mais de 300 caracteres;
- data 2026-02-30 ou em outro formato;
- modelo fora da lista e versão 1.

**Gravação.** O mesmo nome com outra caixa:
- sem "substituir": recusa;
- com "substituir": fica um arquivo só, com o nome de dentro igual ao do arquivo e sem sobra de .tmp.

Achado no caminho: no Windows, `Path.resolve()` trocava a caixa pedida pela do arquivo que já existia, e o arquivo ficava com o nome velho. Corrigido.

**Rotas HTTP** (servidor de teste na 8767, desligado no fim, com pasta temporária; a pasta real não mudou):
- GET com `..%2F` e com `CON` → 404;
- POST ruim → 400 (medidas ruins, sem ação, substituir em texto, data ruim);
- POST bom → 200 na pasta temporária, e o mesmo nome com outra caixa → 409;
- GET devolve o gravado;
- `/perfis.json` lista ataque_duplo e regras_do_jogo.

**Precisão.** A grade de 1/120 s dá o pico de velocidade 1,7% abaixo de uma derivada fina, e o alcance 0,6% (direita) e 0,02% (esquerda) abaixo de uma amostragem de 1/2400 s: dentro dos 2% escritos. O pico do cotovelo, refeito com quaternion à mão, bate com a página. O último instante do clipe entra nos quadros quando a duração não é múltipla de 1/30 s.

**Comando.** Arma que não existe, item que não é arma, armas de outra postura, `--perfil constructor` e `--perfil regras_do_jogo`, raio 0, distância "abc", clipe que não existe, referência com `../` e comando desconhecido: todos dão código 1 e uma mensagem.

**Alcance** (`saida/alcance_golpes.md`, agora com do que depende e o resumo): alvo a 2,0 m com raio 0,30, **só 1 encosta** (SkillImpale2H); com raio 0,50, **encostam 4** (SkillThrust, SkillSlash2H, SkillImpale2H, Attack2H2); **a 2,4 m, nenhum**.
- Depende do raio do monstro (proposta da bancada), das armas 903 e 904, do alvo de altura 1,8 bem à frente com o herói de frente e parado, e de parar a 2,0 m (o caso de quem persegue).

**Marcha (rótulos, sem mudar números).**
- Têm fonte:
  - ~60% de apoio (P9);
  - ~15° de joelho logo depois do contato (P9, P10);
  - ~60° no balanço (P10).
- O resto (saída do chão, tranco, contato, simetria, toda a corrida) aparece como "proposta da bancada (sem fonte)" na página e no LEIA.md.
- O comentário dos vermelhos em contas.js lista os que são limites provisórios à espera do Diretor.

**Não visto:** gravar pela página com um nome novo (só pelo Node e pelo HTTP, em pasta temporária); outras armas além da 903 e da 904; golpes com perfil próprio além do ataque duplo.

## Rodada 8 (2026-12-10): efeitos no registro, captura, versões, estado, ciclo e monstros

**Testes.** Passam todos:
- novos: `node testes/validar_rodada8.mjs` (62 conferências) e `python -B testes/validar_versoes.py` (53: histórico, restaurar, trava, teto, alterações e as rotas na 8767 com pastas temporárias);
- anteriores: `validar.mjs`, `validar_marcha.mjs`, `validar_esqueleto.mjs`, `validar_composicao.mjs`, `validar_composicao.py` (116 casos), `validar_golpe.mjs` (77), `validar_medidas.py` e `referencia.py`.
- Os dois testes novos conferem por hash que `composicoes/`, `perfis/`, `referencias/` e `aprovacoes.json` reais não mudaram.

**AttackDual_903_903, golpe + efeitos** (`medir --composicao`, e igual na página): 28 dentro, 5 fora, 0 erro objetivo, 48 medidas, 2 artístico.
- Fora: as duas lâminas no acerto (0,35 m e 0,96 m; golpe), `rastro.ponta_lenta` do rastro_dir (39,7% da janela, limite 30%), `rajada.longe_da_lamina` (0,35 m e 0,41 m, limite 0,30).
- Estado (texto das correções do QA): "28 de 33 métricas com referência dentro (5 fora, 0 erro objetivo); 48 medidas sem referência; artístico (2) espera o Diretor (regras versão regras_do_jogo v2, ataque_duplo v1, efeito_ataque_fisico v1)".
- A lâmina no alvo não foi duplicada nos efeitos: já é a métrica do golpe `sincronia.lamina_alvo_no_acerto`.

**Ciclo em ensaio no AttackDual** (nada gravado):
- Rodada 1: `rastro_dir.inicio` 0,12 → 0,25 e `fim` 0,5 → 0,365 (janela na execução da direita); a ponta quase parada vai de 39,7% a 0 (fora → dentro); nada que estava dentro saiu.
- Rodada 2: os 4 fora restantes não têm correção conhecida; o ciclo para (2 de no máximo 3).
- Resultado: 29 de 33 dentro. Sem correção: as duas lâminas ao alvo (animação ou distância do jogo, decisão do Diretor) e as duas rajadas longe da lâmina (trocar o ponto muda a forma; escolha de quem compôs).
- `--aplicar` provado numa cópia em pasta temporária: revisão 2, histórico com a 1, alterações com antes/depois, `restaurar --revisao 1` deu a revisão 3 igual à 1.

**Captura.** Folha do AttackDual: `saida/capturas/AttackDual_903_903_folha_jogo.png` (vista do jogo) e `…_folha_lado.png`, `…_folha_frente.png`. Quadros 0 início, 6 início da execução, 8 acerto, 9 fim da execução, 14 pose segurada, 24 fim. Na imagem: o rastro aparece no 6 a 9, a rajada no acerto e se espalha no 14, nada no 0 e no 24.
- **Não prova:** a aparência no jogo (luz, partícula, mistura de clipes, câmera com o mapa). A captura usa o desenho no mesmo passo (sem `preserveDrawingBuffer`).

**Monstros de Lorencia** (Game.cs e MonsterCatalog.cs, só leitura; 19 golpes). Refeita nas correções do QA, abaixo: a primeira versão desta tabela misturava a cápsula do clique com o corpo e foi substituída.

**Navegador embutido (porta 8767).** `bancada.medidas()` deu a mesma contagem do Node (28/5/48/2) e os mesmos 81 valores. `capturar` com quadro 99, vista "cima" ou nome `../x` devolve `{ ok: false, erro }`. `ciclo({ max: 9 })` recusa; `ciclo({ aplicar: true })` recusa na página. Depois de capturar, o quadro e a câmera voltaram. Console sem erro.

**Não visto:** o botão Aprovar pela página com uma composição (o veredito foi provado só pelas rotas, em pasta temporária: aprovar a revisão errada ou conteúdo diferente dá 400); `--aplicar` na composição real (só na cópia); a folha em outros golpes além do AttackDual; o raio do monstro numa luta de verdade no jogo.

**Decisão do git (para o coordenador):** `composicoes/historico/` e `composicoes/.trava` são estado de trabalho local; sugestão de ignorar `/Tools/Bancada/composicoes/historico/` e `/Tools/Bancada/composicoes/.trava`. As capturas já ficam fora por `saida/`. A volta pelo histórico só existe nesta máquina.

## Correções do QA na rodada 8 (2026-12-10)

**Testes.** Passam as dez suítes:
- `validar_rodada8.mjs`: 101 conferências;
- `validar_versoes.py`: 78;
- `validar.mjs`, `validar_marcha.mjs`, `validar_esqueleto.mjs`, `validar_composicao.mjs`, `validar_golpe.mjs`, `validar_composicao.py` (116 casos), `validar_medidas.py` e `referencia.py`.
- Os testes que só conferiam texto do LEIA.md e o que olhava a máscara do monstro saíram. Entraram conferências de comportamento.

**1. `--aprovacoes` com a pasta real.** `--aprovacoes` só é aceito com `--pasta` fora de `Tools/Bancada/composicoes` (`composicoes.mjs confereOp`, antes de qualquer chamada ao Python).
- Testes, sem nenhum `--aplicar` na pasta real: `confereOp` recusa sem `--pasta`, com a pasta real (também em outra caixa), com uma pasta dentro dela e com uma que a contém.
- `cli ciclo --aprovacoes` sem `--pasta` dá `{ ok: false }`; `versoes --pasta <real> --aprovacoes` também.
- O código de antes aceitava isso.

**2. `aprovacoes.json` ilegível.** Recusam: gravar (nova e por cima), restaurar, apagar, ciclo `--aplicar` e `POST /aprovar` (HTTP 423, "aprovacoes.json ilegivel: conserte antes de gravar").
- O arquivo ruim continua igual, byte a byte, depois do `/aprovar`.
- `registros` que não é lista também conta como ilegível. Arquivo que não existe vale "sem veredito".
- `medir --composicao` não cai: avisa no estado.

**3. O ciclo desfaz quando piora.** O caso do QA virou teste e termina desfeito: `rajada.atraso` 200 → 0, `longe_da_lamina` 0,35 → 1,35 (já fora) e `fora_do_alvo` nova com 0,9.
- O motivo traz o antes e o depois de cada métrica que piorou.
- Também desfazem: só a métrica fora que piora, e só a nova já fora.
- Dentro da `folga_piora` (0,35 → 0,3502) a rodada fica.
- Com a medida de verdade, a correção (b) na rajada_esq leva o ponto dela de 0,60 para 0,96 m da lâmina (já fora). Agora a rodada inteira é desfeita, inclusive a janela do rastro que ia bem.
- O ensaio do AttackDual como está continua: rodada 1 aplicada (janela do rastro_dir, ponta quase parada 39,7% → 0), rodada 2 sem correção conhecida, 29 de 33 dentro.

**4. A trava é proteção contra acidente, não controle de acesso.** Escrito no LEIA.md, junto com a regra de uso: o veredito é só do Diretor, e agente nunca chama `/aprovar` nem passa a autorização. Não foi construída autenticação.

**5. Tabela de monstros.** Duas contagens separadas: na cápsula do clique e no corpo. O corpo é um cilindro da malha: raio = percentil 90 da distância dos vértices ao eixo, altura = a faixa da malha, e no voador soma o voo.

| Monstro | Cápsula do clique r × h (m) | Corpo: raio p90 (mediana / máx.) · de–até (m) | Cápsula a 2,0 m | Cápsula a 2,4 m | Corpo a 2,0 m | Corpo a 2,4 m |
|---|---|---|---|---|---|---|
| Bull Fighter | 0,60 × 2,20 | 0,50 (0,31 / 0,87) · −0,07–2,17 | 9 | 1 | 5 | 0 |
| Spider | 0,85 × 1,78 | 0,78 (0,39 / 1,04) · 0,01–1,07 | 12 | 4 | 2 | 1 |
| Budge Dragon (voa 1,1 m) | 0,70 × 2,20 | 0,86 (0,53 / 1,46) · 1,25–2,60 | 12 | 1 | 9 | 1 |
| Lich | 0,50 × 2,00 | 0,33 (0,24 / 0,63) · −0,35–2,00 | 5 | 0 | 1 | 0 |
| Skeleton Warrior | 0,50 × 1,80 | 0,56 (0,46 / 0,73) · −0,23–1,77 | 4 | 0 | 4 | 1 |
| Hound | 0,50 × 1,70 | 0,33 (0,23 / 0,70) · −0,42–1,68 | 4 | 0 | 1 | 0 |
| Elite Bull Fighter (×1,12) | 0,67 × 2,46 | 0,56 (0,35 / 0,98) · −0,07–2,44 | 12 | 1 | 5 | 1 |
| Giant | 0,90 × 3,00 | 1,10 (0,68 / 1,83) · −0,27–2,98 | 14 | 5 | 14 | 13 |

(de 19 golpes; o máximo da malha mistura asa, braço e arma)

- **Herói × cápsula.** Lido em três lugares:
  - Game.tscn:57: o Player sem `collision_mask`, então vale o padrão do Godot, 1. Esse padrão não está em arquivo do projeto.
  - Game.cs:49: ClickLayer = 4.
  - Game.cs:1791: o corpo do monstro na ClickLayer.
  - Conta: 1 & 4 = 0, o herói não bate na cápsula, se o padrão for 1. Nenhum script do Client muda a máscara do Player.
  - O teste com um Game.tscn falso (máscara 5) diz que bate.
- **Não conferido:**
  - a escala com que o Godot importa o .glb do monstro;
  - a base da malha abaixo do chão (até −0,42 m no Hound) no 1º quadro do Idle: não se sabe se é a pose ou a origem do modelo;
  - o balanço e o voo animados.

**Anotados.**
- **6. Dois gravadores.**
  - Trava de arquivo `composicoes/.trava`, com criação exclusiva e prazo de 30 s.
  - O número do arquivo no histórico é sempre a revisão de dentro.
  - O ciclo grava a composição e o registro numa chamada só, com a revisão esperada conferida antes de gravar.
  - Teste com dois processos e 24 gravações: revisões 2..25 sem repetir, todas no histórico ou atuais, uma entrada de registro por gravação, trava solta no fim; trava velha é removida.
- **7. Registro em toda gravação.**
  - A diferença é calculada por quem grava, com a origem (pagina, ciclo, restaurar, apagar).
  - `ajuste_do_ciclo` sem rodada registrada que o sustente é gravado como `manual`, com aviso.
  - Restaurar a revisão do ciclo mantém a origem: o registro sustenta.
- **8. Registro corrompido.** Vai para `alteracoes.ilegivel-<data>.json`, com o conteúdo intacto e aviso. Ler o registro ilegível dá erro.
- **9. Teto e git no LEIA.md.** Só a aprovada mais nova é protegida pelo teto, e a volta só existe nesta máquina.
- **10. Chave exata da métrica-alvo.** Teste com `rajada_dir` × `rajada_dir_2`.
- **11. Captura.**
  - Esconde por padrão o medidor e as linhas do golpe; `diagnostico: true` mantém.
  - "lado" enquadra herói, alvo, rastro e rajada. "frente" com alvo sobe 40° por cima dele.
  - A folha usa "lado" por padrão.
  - Rótulo do acerto: `quadro 8 (33,3%) · acerto em 32,0%`.
  - Voltam o tocando/pausado (conferido: tocando antes e depois) e a densidade de pixels guardada.
  - O temporário é apagado se a escrita falhar.
  - Folhas regravadas: `saida/capturas/AttackDual_903_903_folha_lado.png`, `…_folha_frente.png`, `…_folha_jogo.png` e `AttackDual_q8_lado.png`. Console sem erro.
- **12. Regras no lugar delas.**
  - `perfis/regras_do_jogo.json` (versão 2) ganhou o bloco `alcance`: 2,4, 0,4 e o fator 2,1. O teste confere contra o Game.cs.
  - `alcance_monstros.json` tem `formato` e `versao`.
  - Todo comando com `--json` devolve `{ ok: false, erro }` no erro.
- **13. Leitura do Game.cs.** O teste usa um Game.cs falso. Erro alto em quatro casos: raio que não é literal, sem ClickLayer, sem Looks, e monstro de Lorencia sem Looks. Nunca cai na cápsula padrão.
- **14. Números.** `teto_rodadas` "abc", 2,5, null, −1 ou 0 mantém o teto em 5. `--max` só aceita inteiro decimal simples: "2.0", "1e0", "+3", " 3" e "0x2" são recusados.
- **15. Texto do estado.** "N de N métricas com referência dentro; M medidas sem referência; artístico espera o Diretor". Nunca diz "aprovado".

**Incidente no caminho (corrigido).** Rodei `validar_versoes.py` com o servidor da página ligado na 8767. No Windows, o servidor de teste dividiu a porta com ele (reuse address), e os pedidos HTTP do teste foram ao servidor de verdade. Isso gravou:
- revisões na `composicoes/AttackDual_903_903.json` real, com um `historico/` real;
- um veredito falso de "Attack aprovado" no `aprovacoes.json` real;
- uma `saida/capturas/teste_1.png`.

Desfeito:
- a composição voltou ao conteúdo da revisão 1, lido do histórico e gravado no formato do gravador. Não havia cópia byte a byte do original para comparar;
- o `aprovacoes.json` voltou aos 426 bytes de antes, e o `git diff` é o mesmo de antes;
- o `historico/` e a captura de teste foram apagados.

Os dois testes com HTTP (`validar_versoes.py` e `validar_medidas.py`) agora param se a 8767 estiver ocupada e não dividem a porta.

**Não conferido:**
- o botão Aprovar pela página com uma composição (só pelas rotas);
- `--aplicar` na pasta real (nunca rodado);
- a escala de importação dos .glb dos monstros;
- folhas de outros golpes;
- o `servir.py` de verdade continua com o reuse address padrão: dois servidores na mesma porta no Windows seguem possíveis.

## Entrega 4 (2026-12-10): pedido e esperado para o Godot, comparação com o medido

- `node Tools/Bancada/testes/validar_godot.mjs` (não precisa do Godot): determinismo byte a byte do pedido e do esperado; campos do contrato (formato, versão, quadros, fps, passo, câmera, caminho e hash da composição); mulberry32 da semente 1; s = min(k/30, duração); projeção (o alvo da câmera no meio da imagem, ponto atrás = null); vista.js sem e com alvo; medido igual ao esperado = tudo dentro (só 1 artístico); cada uma das 19 métricas perturbada acima da tolerância dá "fora" só nela; abaixo da tolerância continua dentro; erros limpos `{ ok: false, erro }` (falta medido ou esperado, formato, versão, `ok: false` do Godot, JSON quebrado, pasta, composição, quadros); arquivos reais intactos por hash.
- Na página (8767, livre antes, desligada no fim): as 6 imagens `bancada_q<k>.png` (1600 × 900) e `folha_bancada.png` com a câmera do pedido; a projeção pela câmera real do three.js bateu com a `tela` do esperado (pior diferença 2·10⁻¹³ px).

**O que não se compara (fora da E4):**
- a mistura de clipes do jogo ao entrar no golpe (a bancada começa no quadro 0 puro);
- velocidade de ataque diferente de 1× (e a persistência e a vida contadas em s do clipe: ver o limite no LEIA);
- a alternância AttackDual/AttackDual2 do jogo;
- o histórico vivo do rastro no jogo (`WeaponTrail` com a curva dele; o Godot da E4 segue a lei da bancada);
- a aparência (luz, mistura, brilho, tamanho na tela): só o Diretor.

**Não conferido nesta etapa:** quando isto foi escrito ainda não havia `medido.json` real (o lado Godot é de outro agente); a primeira execução real está descrita logo abaixo. A convenção `KEEP_HEIGHT` foi confirmada por ela (projeção na tela dentro de 0,25 px); o `medido.json` é serializado em C#, não por `full_precision`.

### Primeira execução real no Godot e correções (2026-12-10)

- **Resultado da execução real** (medido do lado Godot, comparado pela bancada): 38 dentro, 4 fora, 0 erro objetivo, 1 artístico. Os 4 fora são da espada direita: fita `rastro_dir` 6,3 cm (amostra do quadro 7), ponto do disparo `rajada_dir` 1,3 cm, direção 1,56°, partícula 1,7 cm além do erro do ponto. A espada esquerda e o resto ficaram dentro (âncoras até 1,2 mm, tela até 0,25 px).
- **Causa provada** (pelo coordenador, com `Tools/Efeitos/chaves_do_clipe.gd`): o Godot importou o AttackDual sem algumas chaves. A bancada agora compara as chaves: nas trilhas que existem nos dois, o .glb tem 557 e o Godot 535 (faltam 22, em 10 trilhas); `mixamorig:RightShoulder` (rotação) sem os quadros 7, 14, 22 e 23, a 0 ms da amostra da fita fora e a 23 ms do disparo da direita. Mais 13 trilhas do .glb, todas de 1 chave só, não existem no clipe importado.
- **O que foi lido é a importação do jogo:** a pasta `.godot/imported` da cópia de teste é uma junção para a do jogo (achado do coordenador).
- **Comparação real depois das correções:** 38 dentro, 15 fora (os mesmos 4 + 11 registros de chaves: o total e 10 ossos), 0 erro objetivo, 1 medida (trilhas ausentes), 1 artístico, 0 não comparadas.
- Testes novos em `validar_godot.mjs`: medido de outra geração (nome, revisão, sha256, clipe: recusa dizendo o campo; também pela linha de comando); `{erro}` nos dois lados vira "não comparado" contado à parte; âncora NaN e ponto de fita NaN (a evidência diz o quadro, a amostra e o campo); `k` como texto; chaves iguais (nada retirado), chaves a menos (o osso e os quadros 7 e 14), a sugestão aponta a chave do braço certo e não a do outro; sem `chaves.json` ("não comparado"); `chaves.json` de versão desconhecida (erro limpo).

### Efeito das chaves retiradas em todos os clipes do herói (2026-12-10)

Medida autorizada pelo Diretor ("Sim, mede primeiro"; a decisão 211 continua aguardando: nada muda no jogo). Dados: `saida/godot/chaves_heroi/` (34 clipes, Godot 4.7.2, sem trilha comprimida), lidos da importação do jogo (a `.godot/imported` da cópia de teste é junção para a do jogo). Comando: `node Tools/Bancada/cli.mjs chaves-heroi Tools/Bancada/saida/godot/chaves_heroi`.

- **(d) Validação contra a execução real: CONFERIDA.** Nos instantes das amostras da fita da execução real da E4, a reconstrução dá 6,332 cm na espada direita (quadro 7) contra 6,332 cm medidos no Godot, e 0,152 cm na esquerda (quadro 9) contra 0,152 cm; diferença menor que 0,001 mm. Os 1,5 mm da esquerda eram, na maior parte, da diferença de interpolação (slerp × lerp normalizado). *Revisto na correção de fidelidade (abaixo): com a mesma lei dos dois lados sobram 1,10 mm na esquerda (quadro 11), que vêm das chaves retiradas da posição do Hips (quadros 10 e 11), e a reconstrução bate com o Godot a menos de 0,001 mm.*
- **(b) Valores das chaves que ficaram:** iguais aos do .glb. 27 076 chaves comparadas; maior diferença de rotação 0,0000054° (ruído de float32); posição e escala 0 mm; nenhuma com q e −q; mesma ordem `[x, y, z, w]`, mesmos eixos e unidades (nenhuma troca de eixos encontrada).
- **(a) Chaves:** 11 867 de 38 943 retiradas (nas trilhas que existem nos dois).
- **(c) Afastamento total** (Godot reconstruído × bancada): acima de 1 cm em 8 clipes, de 3 cm em 5, de 5 cm em 4. **Só das chaves retiradas:** acima de 1 cm em 5 clipes (SkillSlash2H 10,69 cm, AttackDual 6,33 cm, SkillSpin2H 5,16 cm, SkillSpin 5,13 cm, SkillDefense 4,37 cm). Em Attack2H (2,96 cm), SkillRage (2,16 cm) e SkillSlash (1,77 cm) o afastamento total vem da diferença de interpolação entre quadros (golpes muito rápidos), não das chaves retiradas (0,33, 0,72 e 0,12 cm). Tabela completa em `saida/godot/chaves_heroi/efeito.md`.
- Testes (`validar_godot.mjs`, seção 5, com chaves sintéticas tiradas do próprio .glb, sem `saida/`): chaves iguais → 0 nos quadros inteiros e "só das chaves" 0; tirar a chave do quadro 10 da posição do Hips dá o afastamento calculado à mão (p10 − interpolação de 9 e 11, pelos nós acima do esqueleto, × 1,8) no quadro 10; q e −q não viram diferença; arquivo de clipe faltando, formato errado, trilha sem `valores`, lista de versão desconhecida e pasta inexistente → erro limpo.
- **Não conferido:** o tocador do Godot de fato (slerp e o comportamento fora das chaves) — só a concordância com a execução real do AttackDual; os outros 33 clipes não foram tocados no Godot.

## Correção de fidelidade: rotação por slerp entre chaves (2026-12-10)

**Onde se interpolava antes.** Node (medidas, golpe, esperado, efeito, contas, rastro, malha): `glb.js Skeleton.sample`, lerp normalizado na rotação (igual a `glb.py`). Página: o `AnimationMixer` do three.js (`QuaternionKeyframeTrack`, que faz slerp) punha a pose nos ossos; as contas da página (painel, rastro, ponta) já vinham do `glb.js`. Ou seja, **a tela e os números usavam leis diferentes entre quadros**: medido no navegador, a pose do mixer do three bate com a slerp nova a menos de 0,0001 mm (juntas, 5 golpes, ¼, ½ e ¾ de quadro); a diferença tela × número era a coluna "só da interpolação" de antes: até 3,06 cm na ponta da lâmina (SkillSpin2H), 2,96 (Attack2H), 2,08 (SkillRage), 1,77 (SkillSlash); até 0,66 cm numa junta a ¼ de quadro; 0 nos quadros inteiros e no meio exato entre duas chaves (onde as duas leis coincidem).

**Agora.** Uma lei só, em `glb.js` (`slerp`, `valorNaTrilha`; descrita no LEIA, "Lei de interpolação"), usada pelo Node, pela página (`poseNosOssos`; o mixer saiu do `app.js`) e pelo tocador reconstruído do Godot.

**Quadros inteiros.** Em todos os 34 clipes, a maior diferença de posição de junta nos quadros k/30 entre a lei antiga e a nova é 7e-9 (modelo), ruído de float. Contagens dentro/fora não mudaram em nenhum dos 21 golpes.

**Antes × depois nos 21 golpes do `alcance`** (armas padrão da postura; alvo 2 m, raio 0,3 m; pico da velocidade da ponta na grade de 1/120 s):

| golpe | pico m/s | alcance m | lâmina-alvo no acerto cm | fases | dentro/fora |
|---|---|---|---|---|---|
| Attack | 63,28 → 63,04 | 1,4081 → 1,4086 | 27,82 → 27,77 | iguais | 2/0 = |
| Attack2 | 49,18 = | 1,4461 → 1,4460 | 29,07 → 29,08 | iguais | 2/0 = |
| SkillDown | 67,62 → 67,34 | 1,4687 = | 31,26 → 31,20 | iguais | 2/0 = |
| SkillUp | 47,65 = | 1,3246 → 1,3243 | 56,85 → 56,64 | iguais | 2/0 = |
| SkillSpin | 48,31 = | 1,6829 = | 48,06 → 48,00 | iguais | 1/1 = |
| SkillSlash | 63,06 = | 1,3974 → 1,3978 | 129,54 → 129,38 | iguais | 2/0 = |
| SkillThrust | 12,40 = | 1,7198 = | 9,36 → 9,37 | iguais | 2/0 = |
| SkillCyclone | 67,04 = | 1,3320 = | 134,16 → 133,81 | iguais | 2/0 = |
| SkillRage | 85,58 = | 1,4919 = | 92,53 = | iguais | 2/0 = |
| SkillDeathStab | 18,61 = | 1,5792 = | 19,34 = | iguais | 2/0 = |
| SkillImpale | 38,54 → 39,08 | 1,5263 = | 28,32 → 28,42 | **início da execução 0,2083 → 0,2167 s** (um passo de 1/120 s; execução 83 → 75 ms) | 2/0 = |
| SkillSlash2H | 52,00 = | 1,7340 = | 6,68 → 6,91 | iguais | 2/0 = |
| SkillImpale2H | 22,78 = | 1,8979 = | −18,79 = | iguais | 2/0 = |
| SkillDefense | 25,86 = | 1,1644 = | 140,59 = | iguais | 2/0 = |
| AttackDual direita | 48,07 = | 1,5212 → 1,5211 | 34,89 → 34,90 | iguais | 2/2 = |
| AttackDual esquerda | 49,31 = | 1,5520 = | 95,72 → 95,76 | iguais | 2/2 = |
| AttackDual2 direita | 12,00 → 11,92 | 1,5136 = | 27,92 → 27,93 | iguais | 2/2 = |
| AttackDual2 esquerda | 16,83 → 16,78 | 1,3448 = | 64,29 → 64,34 | iguais | 2/2 = |
| Attack2H | 88,06 = | 1,7336 = | 44,07 → 43,39 | iguais | 2/0 = |
| Attack2H2 | 36,03 = | 1,6937 = | 3,68 → 3,67 | iguais | 2/0 = |
| SkillSpin2H | 47,03 → 45,41 | 1,6972 = | 148,27 → 148,24 | iguais | 1/1 = |

"=" é igual com 4 casas. O resumo do `alcance` (quem alcança cada alvo) não mudou. A ponta X no acerto mudou até 0,39 cm (Attack2H); a menor distância lâmina-corpo do alvo, até 0,68 cm (Attack2H).

**AttackDual do `medir`** (composição real e só o clipe): contagens iguais (28 dentro / 5 fora / 48 medidas / 2 artísticos com a composição; 2/2/48/1 sem); fases iguais (só o pico usado no limiar muda na 7ª casa); mudaram, entre quadros: comprimento do caminho da ponta +0,058 mm (dir, 8,91519 → 8,91524 m) e +0,052 mm (esq), alcance máximo −0,07 mm (dir), lâmina-alvo no acerto +0,13 mm (dir) e +0,44 mm (esq), rajada esquerda longe da lâmina −0,19 mm, picos angulares na 5ª casa (°/s).

**Pico da grade × pico fino** (`validar_golpe.mjs`, seção 2): a grade de 1/120 s fica abaixo do pico achado a 1/2400 s; no AttackDual esquerdo passou de 1,74% para 2,31%, acima dos 2% que o teste pedia. *Revisto (ajustes da decisão 211, abaixo): a conferência com porcentagem saiu.*

**Referência de partida** (`referencias/medidas/AttackDual_903_903_jogo.json`, não aprovada pelo Diretor): **não regravada**. A nova, pela lei nova, está ao lado em `saida/referencia_proposta/AttackDual_903_903_jogo.json`, com a diferença campo a campo em `saida/referencia_proposta/diferenca.json` (1339 campos: 28 valores de medida, máx. 0,44 mm; 2 distâncias de evidência, 1e-10 m; as curvas: ponta até 1,44 mm, base até 0,48 mm, velocidade até 0,167 m/s). Contra a medição de hoje, a proposta dá diferença 0. *Trocada depois, por decisão técnica do coordenador (abaixo).*

**Comparação real com o Godot** (`saida/godot/AttackDual_903_903`, `godot-pedido` + `comparar-godot`; o medido real é o mesmo): o esperado mudou entre quadros (fitas até 1,44 mm, rajadas até 1,3 mm; âncoras e tela, que são de quadros inteiros, na 9ª casa). Contagem igual: 38 dentro, 15 fora, 0 erro objetivo, 1 medida, 1 artístico, 0 não comparadas. Mudaram: rajada esquerda (ponto 1,32 mm → 0,0002 mm; direção 0,034° → 0,000003°); partículas da esquerda (0,12 mm → 0,0001 mm); fita esquerda **1,52 mm → 1,10 mm** (não some: o resto vem das chaves retiradas da posição do Hips nos quadros 10 e 11, que mexem o corpo todo, 1,10 mm no quadro 11; com a lei antiga isso ficava escondido dentro dos 1,5 mm); fita direita 6,33 cm igual (chave retirada); rajada direita 1,33 → 1,39 cm, direção 1,561° → 1,563°, partículas direita 1,70 → 1,67 cm (todas continuam fora, pelas chaves retiradas do braço direito).

**Efeito das chaves (`chaves-heroi`), refeito.** "Só da interpolação" = 0 exato nos 34 clipes (antes até 3,06 cm). Validação contra a execução real: CONFERIDA, direita 6,332 × 6,332 cm (quadro 7), esquerda 0,110 × 0,110 cm (quadro 11), diferença menor que 0,001 mm nos dois lados. Afastamento total acima de 1/3/5 cm: **5/5/4 clipes** (antes 8/5/4: Attack2H 2,96 → 0,33 cm, SkillRage 2,16 → 0,72, SkillSlash 1,77 → 0,12 saíram, porque eram só interpolação). Só das chaves: igual (5 clipes acima de 1 cm; SkillSlash2H 10,69, AttackDual 6,33, SkillSpin2H 5,16, SkillSpin 5,13, SkillDefense 4,37 cm).

**Testes novos** (`validar_godot.mjs`, seção 6): slerp à mão (meio entre 0° e 90° em Z = 45°; um quarto = 22,5°, onde o lerp normalizado daria 21,6°; meio entre 90° em X e 90° em Y = (√⅙, √⅙, 0, √⅔)); q e −q; pontas f = 0 e 1; posição linear, ponta fora do intervalo e STEP; **página × Node entre quadros** (`poseNosOssos` em ossos com a interface do three.js × `sk.sample`, todos os clipes a ¼, ½ e ¾ de quadro: diferença 0); e `app.js` sem `AnimationMixer`. Na seção 5, "chaves iguais" agora exige 0 em toda a grade e "só da interpolação" 0.

**Não conferido:** o código do tocador do Godot (só a concordância com a execução real do AttackDual, agora a menos de 0,001 mm nos dois lados); os outros 33 clipes não foram tocados no Godot; a página com o candidato (só o herói do jogo foi aberto no navegador); `glb.py` e os scripts da equipe continuam com lerp normalizado (fora do escopo; só batem nos quadros inteiros).

## Ajustes depois da decisão 211: otimizador desligado no herói (2026-12-10)

O coordenador reimportou o herói com o otimizador de animação desligado (decisão 211, aprovada pelo Diretor: "entao desliga"). Leitura nova das chaves em `saida/godot/chaves_heroi_sem_otimizador/` (a pasta `saida/godot/chaves_heroi/` fica como o "antes"); execução real nova do AttackDual em `saida/godot/AttackDual_903_903/` (medido e chaves novos; o "antes" guardado fora do repositório).

**Antes × depois do otimizador** (afastamento total "como o Godot toca" × .glb, maior ponto do clipe, m do jogo):

| clipe | chaves do .glb | no Godot antes (retiradas) | maior afastamento antes | no Godot depois (a mais) | maior afastamento depois |
|---|---|---|---|---|---|
| SkillSlash2H | 713 | 637 (76) | 10,69 cm, ponta direita, q6 | 1643 (930) | 0,00001 cm |
| AttackDual | 557 | 535 (22) | 6,33 cm, ponta direita, q7 | 1325 (768) | 0,00001 cm |
| SkillSpin2H | 641 | 516 (125) | 5,16 cm, punho esquerdo, q13 | 1537 (896) | 0,00001 cm |
| SkillSpin | 949 | 552 (397) | 5,13 cm, punho esquerdo, q11 | 1537 (588) | 0,00001 cm |
| SkillDefense | 953 | 703 (250) | 4,37 cm, ponta direita, q24 | 1643 (690) | 0,00001 cm |

Nos 34 clipes: antes 27 076 das 38 943 chaves do .glb no Godot (11 867 retiradas), afastamento acima de 1/3/5 cm em 5/5/4 clipes; depois as 38 943 estão no Godot (0 retiradas) e ele tem 78 493 ao todo (39 550 em instantes sem chave no .glb); maior afastamento em todos os clipes 1,2e-7 m (ruído de float); 0 clipes acima de 1 cm. Validação das duas leituras: CONFERIDA (depois: 0,000 × 0,000 cm nos dois lados, contra o medido novo `saida/godot/AttackDual_903_903/medido.json` sha256 147e348916ae…; antes: 6,332 × 6,332 cm, quadro 7 × 7, e 0,110 × 0,110 cm, contra o medido de antes, sha256 a6aefa10759f…, validado com `--validacao` numa pasta fora do repositório com o esperado de hoje e o medido de antes).

**Comparação real com o Godot (`comparar-godot`):** antes 38 dentro / 15 fora; **depois 43 dentro / 0 fora** (0 erro objetivo, 1 medida, 1 artístico, 0 não comparadas). As 4 medidas da espada direita e os 11 registros de chaves que estavam fora agora estão dentro (e os registros de chave por osso deixam de existir: não falta chave).

**Chaves "a mais" × interpolação do .glb (item 3).** 39 550 chaves; maior diferença de rotação 0,0000034° (SkillSlash2H, LeftHandMiddle2, quadro 1), de posição 0 mm, de escala 0. **Mas nenhuma delas está entre duas chaves do .glb: as 39 550 ficam fora do intervalo das chaves.** O .glb do herói tem, em todas as 2 244 trilhas, ou uma chave só (1 359 trilhas: valor constante) ou uma chave em cada quadro (885 trilhas); não há trilha com quadro sem chave no meio. O Godot, com o otimizador desligado, repete o valor constante em todos os quadros. Então o resultado confirma que o Godot guarda o valor da trilha constante (o "segura a chave da ponta") e não diz nada sobre a lei de interpolação entre chaves: com este .glb não existe quadro do Godot entre duas chaves do .glb para testar isso.

**Validação: critério do quadro (defeito corrigido).** Na leitura nova a validação dizia "NÃO BATE … 0,000 cm × 0,000 cm (quadro 7 × 6)": os valores batiam e o quadro do máximo de um afastamento ~0 é arbitrário. Agora o quadro só conta quando o máximo passa da tolerância (2 mm, o mesmo número; `godot.mjs julgarValidacao`) e o texto diz contra qual medido comparou. Efeito colateral declarado: a esquerda de antes (1,10 mm) deixa de ter o quadro comparado (batia, 11 × 11). Testes em `validar_godot.mjs` seção 5: 0 × 0 em quadros 7 × 6 bate; acima do piso, quadro diferente não bate; 1,9 mm em quadros diferentes bate e 2,1 mm não; valor fora da tolerância não bate; validação numa pasta sintética com o medido igual ao esperado dá CONFERIDA, "quadro não comparado" e o sha256 do medido.

**Texto das contagens.** `comparar-godot` dizia "tem 1325 das 557 chaves do .glb… faltam 0". Agora: "das 557 chaves do .glb, 557 existem no Godot (não falta nenhuma); o Godot tem 1325 chaves nessas trilhas, 768 delas em instantes onde o .glb não tem chave". O `chaves-heroi` (tela e `efeito.md`) mostra as mesmas duas contagens por clipe e no resumo.

**Referência de partida trocada** (decisão técnica do coordenador). A proposta foi gerada de novo antes da troca: idêntica byte a byte à de antes. `referencias/medidas/AttackDual_903_903_jogo.json` passou de sha256 62da8c63… para af231990…; mesmo formato (2920 linhas), só números mudaram; a data e a origem ("não aprovada pelo Diretor") ficaram. `validar_golpe.mjs` voltou a exigir diferença 0 (e dá 0). Diferença campo a campo:

| grupo de campos | campos | maior diferença (m; vel em m/s) |
|---|---|---|
| `medidas[].valor` | 28 | 0.00044 |
| `medidas[].evidencia.distancia` | 2 | 1.36e-10 |
| `curvas.armas.direita.ponta[][]` | 277 | 0.00128 |
| `curvas.armas.direita.base[][]` | 276 | 0.000441 |
| `curvas.armas.direita.vel[]` | 97 | 0.157 |
| `curvas.armas.esquerda.ponta[][]` | 280 | 0.00144 |
| `curvas.armas.esquerda.base[][]` | 282 | 0.000482 |
| `curvas.armas.esquerda.vel[]` | 97 | 0.167 |

As 28 medidas que mudaram:

| medida | antes | depois | diferença | unidade |
|---|---|---|---|---|
| `trajetoria.comprimento\|direita` | 8.91518534 | 8.9152432 | +5.79e-05 | m |
| `trajetoria.velocidade_max\|direita` | 48.0658165 | 48.0658165 | +3.85e-08 | m/s |
| `trajetoria.alcance_max\|direita` | 1.52122346 | 1.52114934 | -7.41e-05 | m |
| `trajetoria.comprimento\|esquerda` | 9.0234695 | 9.02352156 | +5.21e-05 | m |
| `trajetoria.velocidade_max\|esquerda` | 49.3132914 | 49.3132911 | -3.29e-07 | m/s |
| `trajetoria.alcance_max\|esquerda` | 1.55198346 | 1.55198346 | -6.9e-11 | m |
| `sincronia.lamina_alvo_no_acerto\|direita` | 0.348898923 | 0.349029072 | +0.00013 | m |
| `sincronia.lamina_alvo_no_acerto\|esquerda` | 0.957174531 | 0.957614788 | +0.00044 | m |
| `picos.velocidade\|ombro\|esquerda` | 1055.66527 | 1055.66527 | -3.32e-06 | °/s |
| `picos.mudanca\|ombro\|esquerda` | 529.588846 | 529.588844 | -1.99e-06 | °/s |
| `picos.velocidade\|ombro\|direita` | 1197.9621 | 1197.9621 | -4.49e-07 | °/s |
| `picos.mudanca\|ombro\|direita` | 620.277158 | 620.277158 | -3.18e-07 | °/s |
| `picos.velocidade\|cotovelo\|esquerda` | 1198.30499 | 1198.30498 | -8.32e-06 | °/s |
| `picos.mudanca\|cotovelo\|esquerda` | 707.867518 | 707.867511 | -7.63e-06 | °/s |
| `picos.velocidade\|cotovelo\|direita` | 1101.2173 | 1101.21729 | -7.73e-06 | °/s |
| `picos.mudanca\|cotovelo\|direita` | 609.851365 | 609.851365 | -2.24e-07 | °/s |
| `picos.velocidade\|punho\|esquerda` | 982.755122 | 982.755117 | -5.56e-06 | °/s |
| `picos.mudanca\|punho\|esquerda` | 910.992031 | 910.992025 | -5.59e-06 | °/s |
| `picos.velocidade\|punho\|direita` | 908.903675 | 908.903675 | -3.14e-07 | °/s |
| `picos.mudanca\|punho\|direita` | 871.302301 | 871.302301 | -2.88e-07 | °/s |
| `picos.velocidade\|quadril\|esquerda` | 378.601369 | 378.601368 | -3.13e-07 | °/s |
| `picos.mudanca\|quadril\|esquerda` | 289.38687 | 289.38687 | +3.19e-07 | °/s |
| `picos.velocidade\|quadril\|direita` | 378.016634 | 378.016634 | -3.11e-07 | °/s |
| `picos.mudanca\|quadril\|direita` | 288.136528 | 288.136528 | +3.18e-07 | °/s |
| `picos.velocidade\|joelho\|esquerda` | 215.316685 | 215.316685 | -4.18e-09 | °/s |
| `picos.mudanca\|joelho\|esquerda` | 190.322063 | 190.322063 | -4.18e-09 | °/s |
| `picos.velocidade\|joelho\|direita` | 217.903724 | 217.903724 | -4.33e-09 | °/s |
| `picos.mudanca\|joelho\|direita` | 193.218687 | 193.218687 | -4.33e-09 | °/s |

**Pico e alcance: o teste com porcentagem saiu.** O que a conferência protege: (1) a grade nunca passa do fino — a diferença central da grade é a velocidade média num trecho de 1/60 s, que não pode passar da maior velocidade ali; e a amostragem fina do alcance contém todos os instantes da grade, então o alcance da grade não passa do fino (folga só de float, 1e-9 relativo); (2) regressão: o pico e o alcance, na grade e no fino, de cada um dos 21 golpes ficam em `testes/regressao_pico_grade.json` (formato `bancada-regressao-pico`, versão 1, com a lei de interpolação de quando foram gravados) e têm de dar o mesmo número. Quanto a grade fica abaixo do fino (0,5% a 14%) é informado por golpe e não é conferido contra limite nenhum. Para regravar (só numa mudança pretendida): `node Tools/Bancada/testes/validar_golpe.mjs --gravar-pico`. Ao montar isso, a amostragem fina do alcance a 1/2400 s deu 2e-9 m abaixo da grade no SkillThrust (a duração em float32 não é múltipla exata de 1/120 s); a fina passou a ser a grade dividida em 20.

**Erro antigo do console (`cotovelo_lado_Right` em `contas.js:378`) — reproduzido e corrigido.** É uma corrida: tocando, ao escolher um clipe que ainda não foi medido, `escolherClipe` já troca a duração e o número de quadros, mas a análise do painel continua a do clipe anterior até a medição (em pedaços) terminar; o laço de quadros pede o painel num quadro que a análise velha não tem. Reproduzido no navegador (8767) atrasando os pedaços da medição (máquina lenta): Hit no último quadro, tocando, escolher SkillUp → 5 erros. Corrigido em `app.js`: a análise velha sai (`E.analise = null`) enquanto o clipe novo é medido, e o laço só atualiza painel, destaques, marcas e joelho com análise. Depois da correção, o mesmo roteiro em 3 pares de clipes: 0 erros. Teste: conferência estática no `validar_godot.mjs` (seção 6); sem navegador nas suítes.

**Não conferido:** os outros 33 clipes tocados no Godot (só o AttackDual foi executado); custo em memória e em tempo de quadro do herói com todas as chaves gravadas (78 493 contra 27 076); aparência no jogo; a lei de interpolação do Godot entre duas chaves (ver chaves "a mais": este .glb não tem quadro sem chave no meio de uma trilha).
