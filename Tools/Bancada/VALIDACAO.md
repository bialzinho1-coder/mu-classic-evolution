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

## Rastro no jogo: `criar-composicao` e `exportar` (2026-12-10; escrito aqui na F2-E0, 2026-12-11)

Os dois comandos existem desde o rastro do ataque normal (`exportar.mjs`, `cli.mjs`) e não estavam neste documento. O que cada um faz está no `LEIA.md` ("Rastro no jogo: criar e exportar composições"); aqui, como se confere cada um.

**`criar-composicao`** — `node Tools/Bancada/cli.mjs criar-composicao --clipe Attack --direita 903 [--esquerda 903] [--pasta <dir>] [--json]`: grava a composição padrão do golpe com a janela do rastro pela regra da execução da arma, sem rajada e sem alvo. Nunca por cima.

Como se confere (`node testes/validar_exportar.mjs`, parte 1; tudo numa pasta temporária):
- grava `<pasta>/Attack_903.json` e a linha "(criada)" com origem `cli` em `historico/Attack_903/alteracoes.json`;
- uma mão: só o rastro da direita, nenhuma rajada, sem o bloco `alvo`;
- a janela gravada (`inicio`, `fim`, origem "proposta") é a execução medida daquela arma (`janelasDaRegra`), arredondada a 0,001 do clipe, e o acerto cai dentro dela;
- criar de novo com o mesmo nome é recusado; com duas armas sai uma janela por lâmina.

À mão: criar numa pasta de teste (`--pasta`), depois `node cli.mjs medir --composicao Attack_903 --pasta <dir>` e comparar `inicio`/`fim` do rastro com a execução da arma que `node cli.mjs medir --clipe Attack --direita 903` mostra nas fases. O critério da janela (`exportar.mjs janelasDaRegra`) não mudou na F2-E0.

**`exportar`** — `node Tools/Bancada/cli.mjs exportar --composicao Attack_903 [--substituir] [--destino <pasta>] [--json]`: mede a composição, recusa com erro objetivo e grava `<clipe real>.json` na pasta que o jogo lê.

Como se confere (`node testes/validar_exportar.mjs`, partes 2 a 6; origem e destino temporários):
- o arquivo sai em `<destino>/<clipe real>.json` (Attack_903 → `Attack.json`);
- `origem_bancada` traz o nome, a revisão e o sha256 do arquivo da composição de origem; tirando esse campo, o arquivo do jogo é a composição como está;
- o sha256 e o tamanho devolvidos são os do arquivo gravado; a contagem não tem erro objetivo;
- arquivo que existe: recusa sem `--substituir`; com ele, grava e diz que substituiu;
- composição com erro objetivo (âncora que não resolve): recusa e não grava nada (a pasta de destino antes = depois);
- `--json`: `{ ok: true, arquivo, sha256, ... }` ou `{ ok: false, erro }` (falta de `--composicao`, sem `--substituir`, erro objetivo);
- a suíte não toca em `Client/Assets/Efeitos/Composicoes` nem em `Tools/Bancada/composicoes` (o sha256 de cada arquivo das duas pastas, antes e depois).

Resultado em 2026-12-11: **24 OK, 0 falha**.

À mão, sem tocar no jogo: exportar com `--destino <pasta de teste>` e conferir que `origem_bancada.sha256` do arquivo é o sha256 de `composicoes/<nome>.json`. Conferido hoje nos seis arquivos que estão em `Client/Assets/Efeitos/Composicoes` (Attack, Attack2, Attack2H, Attack2H2, AttackDual, AttackDual2): os seis trazem o sha256 da composição de origem como ela está gravada hoje (revisão 1), ou seja, nenhuma composição mudou depois de exportada.

**O que estes testes não conferem:** que o jogo lê o arquivo e desenha o rastro (isso é do teste em C# do adaptador e do jogo aberto), e a aparência (só o Diretor, no jogo).

## F2-E0 (2026-12-11): velocidade do golpe, "no jogo hoje" calculado, limites conferidos nos dois lugares

O formato da composição não mudou (versão 1.1) e nenhuma composição foi regravada.

**1. Velocidade do golpe (tempo real × tempo do clipe).** A conta está no `LEIA.md` ("Velocidade do golpe") e em `pagina/tempo.js`; a conferência, em `testes/validar_f2e0.mjs` (a conta escrita no próprio teste, à parte).

- **A 1× nada muda.** (a) No teste: o contexto sem o campo de velocidade, com o padrão, com 1 e voltando de 1,8 para 1 dão fitas, instantes, partículas, medidas, avisos e `fim_s` com o mesmo texto JSON (15 instantes do AttackDual 903 + 903); `medir --composicao` sem `--velocidade` e com `--velocidade 1` dão a mesma saída byte a byte. (b) Conferência única, fora do teste: as contas do último commit (extraídas para uma pasta de rascunho) contra as de agora, nas seis composições gravadas, 61 instantes cada (fitas, partículas, disparos, medidas, avisos, `fim_s`): **texto JSON idêntico** (573 527 caracteres), tirando só os campos novos. (c) O `esperado.json` do adaptador: os grupos de antes ficaram iguais caractere a caractere (o arquivo de antes é prefixo do de agora).
- **A 1,8× e a 0,85×** (as pontas da faixa do jogo, lidas de `AnimationRules.cs`):

| | 1× | 1,8× | 0,85× |
|---|---|---|---|
| fita do `rastro_dir` em t = 0,37 s do clipe (persistência 0,14 s reais) | cobre 0,140 s do clipe | 0,252 s (0,14 × 1,8) | 0,119 s (0,14 × 0,85) |
| `rajada_dir`: nasce (s do clipe) | 0,256 | 0,256 | 0,256 |
| `rajada_dir`: morre (s do clipe) = disparo + vida × v, vida 0,35 s | 0,606 | 0,886 | 0,5535 |
| `rajada_dir`: nasce / morre em tempo real | 0,256 / 0,606 | 0,142 / 0,492 | 0,301 / 0,651 |
| `rajada_esq`: atraso depois do acerto (tempo real) = 17 ms ÷ v | 17,0 ms | 9,4 ms | 20,0 ms |
| partículas depois do fim do clipe (`rajada.sobra`, tempo real), dir / esq | 0 / 0 | 0,048 s / 0,057 s | 0 / 0 |
| fim de tudo, s do clipe (`fim_s`) | 0,800 | 0,903 | 0,800 |

  Com a mesma idade real, a partícula a v× está onde está a 1× (diferença ≤ 7e-16 m: as partículas voam em tempo real). A fita a 1,8× é igual, ponto a ponto, à fita a 1× de uma trilha com a persistência × 1,8.
- **O que a velocidade muda nas contagens** (`medir --composicao <nome> --velocidade v`): só o AttackDual_903_903 muda, e só a 1,8× (as duas rajadas passam do fim do clipe: 28 dentro e 5 fora viram 26 dentro e 7 fora). Nas outras cinco composições (só rastro) a contagem é a mesma a 1×, 1,8× e 0,85×.
- Velocidade que não serve (0, negativa, texto) é recusada sem mudar nada; fora da faixa do jogo (por exemplo 3) mede e avisa.

**2. `esperado.json` do adaptador** (`Tools/Efeitos/TesteComposicao`): grupo novo `com_velocidade` (13 instantes de partículas, 10 grades de instantes, 10 fitas, a 1,8× e a 0,85×, mais um caso a 1× que repete um caso antigo). Os grupos de antes não foram tocados. O teste em C# não foi rodado daqui (não se roda `dotnet` nesta pasta): quem fizer o lado C# confere.

**3. "No jogo hoje" calculado (P-24).** `servir.py rastro_no_jogo` lê de `Game.Skills.cs` as duas condições (habilidade: prefixo "Skill", exceção "SkillDefense"; ataque normal: "Attack", "Attack2") e de `AttackTrailTable.cs` a pasta, e lista os arquivos exportados. Estado de hoje: as seis composições gravadas (8 rastros) dizem `no_jogo_hoje: false` no arquivo e o cálculo diz `true` em todos (as seis têm arquivo exportado). Nenhum arquivo foi tocado. A divergência é um campo de registro vencido, não uma medida do efeito: sai como **medida sem referência** (8 registros com valor 1, um por rastro) e como informação na tela e no `medir` (linha "nota:", campo `notas` do `--json`); não conta como "fora" e não muda o estado derivado. Contagens de `medir --composicao` a 1×, conferidas em `validar_f2e0.mjs` com e sem a conferência do campo: Attack_903, Attack2_903, Attack2H_904 e Attack2H2_904 com 8 dentro, 0 fora, 41 medidas ("passou nos testes técnicos", como antes da rodada; eram 40 medidas); AttackDual2_903_903 com 12 dentro, 0 fora, 50 medidas ("passou nos testes técnicos"; eram 48); AttackDual_903_903 com 28 dentro, 5 fora, 50 medidas ("medida"; eram 48). A primeira versão desta rodada tinha posto um valor esperado no perfil e a divergência contava como "fora" (8 e 1 nas quatro de uma arma, 28 e 7, 12 e 2): foi desfeito por decisão do coordenador no mesmo dia. O perfil `efeito_ataque_fisico` ficou na versão 2 com o campo `versoes` dizendo o que mudou (nenhum limite).

**4. Limites nos dois lugares.** `validar_f2e0.mjs` parte C compara cada número de `LIMITES_EFEITO` (`pagina/rastro.js`) com o "esperado" correspondente dos perfis, com a conversão de unidade escrita (fração → %, s → ms). São **três** lugares, não dois: `lamina_longe` também está em `perfis/ataque_duplo.json` (`sincronia.lamina_alvo_no_acerto`). Nenhum valor mudou. Chave nova em `LIMITES_EFEITO` sem par conferido faz o teste falhar.

**5. O que já vinha quebrado e foi acertado para as suítes rodarem.** Antes de qualquer mudança desta rodada, `validar_golpe.mjs` falhava (1) e `validar_rodada8.mjs` parava numa exceção, as duas por causa dos clipes que entraram com as entregas #212 a #216: (a) o comando `alcance` não conhecia a postura "Punho" (soco) e montava a espada 903 no `AttackFist`: agora a postura tem as duas mãos vazias (`carregar.mjs ARMAS_DA_POSTURA`) e o soco, sem lâmina, não entra na tabela de alcance; (b) `testes/regressao_pico_grade.json` não tinha os cinco golpes de duas mãos novos (SkillDown2H, SkillUp2H, SkillThrust2H, SkillCyclone2H, SkillDefense2H): foi regravado pelo próprio teste (`--gravar-pico`); os 21 golpes que já estavam lá ficaram idênticos, entraram os 5 novos (26 ao todo).

**6. A postura pelo que está nas mãos.** `montagem.js montar()` chamava a mão vazia de postura de base. Agora segue `HeroGearView.Show`: nada nas duas mãos = "Punho", escudo com a direita vazia = "Escudo", e "Cidade" é tratada como camada (não postura). Efeitos conferidos em `validar_f2e0.mjs` parte D (os nomes lidos de `WeaponLooks.cs`, a ordem das condições lida de `Game.Weapons.cs`, os clipes de `aparencia.json`): (a) as sete combinações de mãos dão a postura do jogo; (b) "Punho" e "Escudo" tocam os clipes da tabela; (c) Hit e Death voltaram à lista "Da postura": desde que a camada "Cidade" entrou na tabela com `"Hit": "Hit"` e `"Death": "Death"`, a lista escondia os dois em todas as posturas (16 nomes; agora 18) e a origem do clipe Hit saía como "Cidade"; (d) um clipe que está em mais de uma tabela (AttackFist) é da postura montada; (e) `medir --clipe Attack` sem arma é recusado (de mãos vazias o jogo toca o AttackFist). O paliativo `posturaConfere` saiu. A camada "Cidade" está só na conta (`clipesDaPostura(…, cidade)`): a tela não tem o estado "arma guardada" (LEIA.md, "Limites conhecidos").

**Suítes em 2026-12-11:** `validar.mjs` (maior diferença 0,0000; 0 fora da tolerância), `validar_composicao.mjs` (102 conferências), `validar_esqueleto.mjs`, `validar_exportar.mjs` (24), `validar_f2e0.mjs` (77), `validar_godot.mjs` (129), `validar_golpe.mjs` (76), `validar_marcha.mjs`, `validar_rodada8.mjs` (103), `validar_composicao.py` (116 casos), `validar_medidas.py`, `validar_versoes.py`: todas com saída 0.

**Conferido depois, pela sessão principal (2026-12-11):** a página foi aberta no navegador com o servidor de teste; o campo "Velocidade do golpe" existe com os atalhos da menor e da maior velocidade do jogo, e `window.bancada.velocidadeDoGolpe` deu no AttackDual as mesmas contagens do `cli.mjs` (28 dentro e 5 fora a 1× e a 0,85×; 26 e 7 a 1,8×) e recusou 0, −1 e texto. O teste de conta em C# deu 23 conferências iguais à bancada, e o `rastro_ataque_jogo.gd` passou no jogo com a chave ligada e desligada (0 falhas, nenhum desenho de composição em cena, o `AttackDual.json` anotado com 2 rajadas de fora). **Correção depois da revisão independente:** `medir` e `godot-pedido` recusavam clipe de base que a postura montada não troca (Hit, Death e os golpes de habilidade de mãos vazias; Hit com duas espadas). Agora a pergunta é `clipeTocaNaPostura` (`montagem.js`): vale o clipe da própria postura e o clipe de base cujo nome a postura montada não troca; `Attack` de mãos vazias continua recusado (o jogo toca o `AttackFist`).

**Não conferido:** a lista de clipes com as mãos vazias ou só com o escudo e os textos novos do painel de efeitos não foram olhados um a um na tela.

## F2-E1 e F2-E2 (2026-12-11): rastro de habilidade e bloco clarão (formato 1.2)

Duas entregas de FERRAMENTA (nada muda no jogo, nada é arte aprovada). O formato, as faixas e as contas estão no `LEIA.md` ("Formato 1.2"). A conferência é `testes/validar_f2e1e2.mjs` (117 conferências) mais 61 casos novos em `testes/casos_composicao.json` (17 aceita, 44 recusa; motivo começando por "v1.2:"), lidos pelos dois validadores.

**1. Contas puras** (`pagina/curvas.js`, `pagina/clarao.js`, `pagina/cores.js`). Parte A: valores refeitos à mão no próprio teste (linear 1,6 → 0 no meio = 0,8; `sai_cubica` 2 → 0 no meio = 0,25 e a um terço = 16/27; disparo, idade, aceso, energia e fim a 0,85×, 1× e 1,8×; cinza 0,5 → (0,5; 0,45; 0,45); a cor da Estocada → (0,02; 1 − 0,98·f; 1); matiz que dá a volta). Propriedade conferida em seis cores: a matiz e o valor ficam, a saturação vira `min(1, s × 1,6 + 0,1)`.

**2. `esperado.json` do adaptador** (`Tools/Efeitos/TesteComposicao`). Regravado em 2026-12-11 13:22:23 com os grupos `curvas` (18 casos), `clarao` (38) e `cor_viva` (18) e o bloco `contrato_f2_e1_e2`. Os 15 grupos que já existiam ficaram iguais e na mesma ordem: o texto antigo, sem o fecho, é prefixo do novo (79189 → 109153 bytes; os primeiros 79186 bytes iguais). `gerar_esperado.mjs conferir` em dia. As entradas do `cor_viva` são as cores que o jogo usa no rastro das habilidades, com os números lidos dos `.cs`.

**3. Tabela das habilidades lida do jogo** (`servir.py habilidades()`, no índice em `habilidades`). Lido hoje: 9 cores próprias (901 a 908 e 910), a padrão, a lista das saturadas (901, 902, 903, 904, 905, 908, 910), os dois pares miolo/força e o ajuste da saturação; `nao_lido` vazio. Parte B: a leitura não pode vir vazia; ids, duas cores, clipes, a lista das saturadas e as constantes do `WeaponTrail` são conferidos com uma leitura própria do `.cs`, feita no teste por outro caminho; `habilidadeDe` lança sem a tabela.

**4. Formato.** Parte C: as seis composições gravadas e as seis exportadas regravam iguais na página e no servidor, sem aviso, e continuam abaixo da versão menor 2; usar `saturar`, `miolo`, `habilidade` ou clarão leva a 2, com o mesmo JSON (mesma ordem de campos) na página e no servidor; os quatro reservados da F2-E3 (`onde.contato`, `seguir: true`, `tempo: "fracao_clipe"`, forma de trecho desconhecida) são válidos, conservados, não desenhados, com um aviso cada. `validar_composicao.mjs` e `validar_composicao.py`: 177 casos com o mesmo veredito.

**5. `criar-composicao --habilidade`.** Parte D, em pasta temporária: 902 e 906 com a espada 903 comparados com a janela, a cor, o alfa, o miolo e a força lidos dos `.cs`; arma de duas mãos (910 com os "tempos" de `aparencia.json`; 905 pelo `TrailWindow`); cinco recusas; `medir --composicao` da 902 com 0 erro objetivo e o "no jogo hoje" calculado batendo com o campo.

**6. Clarão no registro e no contrato com o Godot.** Parte E: os seis registros por clarão nas classes do `LEIA.md`; clarão no acerto com os quatro dentro; clarão solto em 90% do clipe com atraso, sobra e corte seco fora (aviso técnico), e as contas a 1,8×; clarão em âncora do alvo com o alvo desligado = `clarao.dispara` fora, erro objetivo; composição sem clarão sem registro de clarão. Esperado com `claroes` por quadro igual à conta pura; comparação com o medido igual tudo dentro; energia 2e-6 fora e 5e-7 dentro; `aceso` trocado = erro objetivo; `claroes` ou um campo faltando no medido = falta.

**7. O que não mudou (prova).** `medir --composicao --json` das seis composições a 1×, antes e depois da rodada: **iguais byte a byte** (mesmo sha256). Para isso o perfil `efeito_ataque_fisico` ficou na versão 2, com o acréscimo do clarão escrito em `acrescimos`: subir a versão mudaria o texto das regras nas seis sem mudar medida nenhuma. `git status --porcelain Tools/Bancada/composicoes Client/Assets/Efeitos/Composicoes`: vazio. O que mudou para as composições antigas é só o **desenho** da fita na página: a ponta ficou 15% mais branca (o `miolo` 0,3 do shader do jogo, que a bancada não desenhava); nenhuma medida usa a cor.

**Suítes em 2026-12-11 (todas com saída 0):** `validar.mjs` (maior diferença 0,0000; 0 fora da tolerância), `validar_composicao.mjs` (102 conferências), `validar_esqueleto.mjs`, `validar_exportar.mjs` (24), `validar_f2e0.mjs` (77), `validar_f2e1e2.mjs` (117), `validar_godot.mjs` (129), `validar_golpe.mjs` (76), `validar_marcha.mjs`, `validar_rodada8.mjs` (103), `validar_composicao.py` (177 casos), `validar_medidas.py`, `validar_versoes.py`.

**Conferido na página** (servidor de teste na porta 8767, fechado no fim; nada gravado, `/aprovar` não chamado): uma composição com `saturar`, `miolo` e um clarão aplicada por `window.bancada.aplicarComposicao`; `estado().claroes` com o clarão aceso no quadro 9 (energia 1,248); o marcador aparece no peito do alvo; a linha do clarão na linha do tempo; os campos do painel (caixa "saturar", "miolo", curva em texto com recusa de texto ruim, "+ clarão", "voltar para a regra" tirando os campos e, na composição de habilidade, devolvendo a cor e o saturar dela); console sem erro.

**Não conferido nesta parte (a da bancada; ver "Conferido depois" logo abaixo):** o lado C# (`CompositionMath.cs`, o adaptador) e o Godot: nenhum `dotnet` nem Godot rodou nesta parte. A conta do `corViva` contra o `Color.ToHsv`/`FromHsv` do Godot fica para a rodada do Godot. Na página, a cor da fita saturada foi vista só num quadro e de longe: a diferença de tom entre saturado e não saturado não foi medida na tela. O marcador do clarão não mostra como a luz clareia a cena: isso só se vê no jogo.

**Conferido depois, pela sessão principal (2026-12-11).** As 13 suítes rodadas de novo, todas com saída 0; `gerar_esperado.mjs conferir` em dia; as duas pastas de composições sem mudança. Teste de conta em C# (`Tools/Efeitos/TesteComposicao`): 31 conferências iguais à bancada (as 16 de sempre a 1×, 7 da velocidade do golpe e 8 da curva e do clarão; 2 173 números). Os nomes de campo do `claroes` no medido do Godot são os que o `esperado.js` e o `comparar_godot.js` leem. No Godot (cópia de teste, com o jogo do Diretor fechado e reaberto depois): o roteiro `composicao_godot.gd -- --formato-1.2` com as oito linhas em "ok" (a cor viva da bancada a 1,4e-7 do `WeaponTrail.Vivid` em 18 cores, tolerância 1e-6; os seis arquivos do jogo e a versão 1.2 de cada um dão os mesmos 8 rastros pela tabela do jogo; as quatro formas reservadas lidas com aviso; clarão sem luz no Baixo e com 1 luz no Alto; 0 nós no fim); uma composição de teste com dois clarões (um no acerto, um solto em 90%) pedida, medida no Alto e comparada: 50 dentro, 0 fora, com a energia do `OmniLight3D` a 2,1e-8 e 4,8e-8 da calculada e o ponto a menos de 1,2e-7 m; e a regressão do rastro do ataque no jogo, chave ligada e desligada, 0 falhas. Na página: o marcador do clarão (a esfera do alcance) em volta do alvo no quadro 8, com a mesma energia que o Godot mediu (1,5147), e o rastro saturado da Estocada.

**Correções depois da revisão independente (2026-12-11; veredito "aprovado com correções").** (1) A comparação com o Godot passou a olhar a **luz de fato** (`luz.energia` e `luz.p` do medido), não só a conta do adaptador; a tolerância da energia foi para 1e-5 (float32 até a energia 16); três conferências novas provam que luz errada com conta certa fica fora. (2) O `exportar` recusa composição de habilidade e diz o que o jogo de hoje ignora (`o_jogo_ignora`); o texto do `LEIA.md` que falava de um `--aplicar` que não existe foi corrigido. (3) Os limites do texto dos avisos do clarão saíram do código solto para `LIMITES_EFEITO` (`clarao_sobra_max`, `clarao_fim_max`), amarrados ao perfil pelo `validar_f2e0.mjs`, e valor pequeno acima do limite não é mais escrito como "0,00". (4) `gravar_revisao` confere a versão menor mesmo chamado direto. (5) `servir.py rastro_no_jogo` não cai mais com arquivo exportado de forma errada. (6) Ressalva de ponto flutuante no fim exato e o aviso do leitor novo do jogo (clarão mal escrito invalida a composição, como a rajada) escritos no `LEIA.md`. Contagens depois das correções: `validar_f2e1e2.mjs` **123**, `validar_f2e0.mjs` **79**; as demais iguais. **Ficou como está, registrado:** um clarão mal escrito num arquivo editado à mão ainda torna a composição inválida no leitor do jogo (decidir na entrega que ligar o bloco no jogo); `JsonElement.GetDouble` com número fora da faixa do double não foi verificado; o caso de teste da habilidade só cobre a ponta de cima (999999; a de baixo foi conferida à mão pela revisão).

## F2-E3 (2026-12-11): bloco `peca`, âncora `heroi`, `repetir` e relógio `fracao_clipe` (formato 1.3)

Entrega de FERRAMENTA (nada muda no jogo, nada é arte aprovada, nenhum efeito de habilidade foi criado). O formato, as faixas, as contas, os registros e o contrato com o Godot estão no `LEIA.md` ("Formato 1.3"). A conferência é `testes/validar_f2e3.mjs` (156 conferências) mais 62 casos novos em `testes/casos_composicao.json` (18 aceita, 44 recusa; motivo começando por "v1.3:"), lidos pelos dois validadores. A composição de teste chama-se `Teste_Peca_Orbita` (um anel do catálogo no relógio `real_s` e uma cópia da arma direita em órbita no relógio `fracao_clipe`, com `repetir` no ângulo e no giro) e só existiu em pasta temporária.

**1. Contas puras** (`pagina/curvas.js`, `pagina/peca.js`). Parte A, com números escritos à mão no próprio teste: laço (`[[0,1; 0], [0,4; 360]]`: u 0,55 → 180; u 1,05 → 60; na última chave ainda vale 360; antes da primeira não há laço), laço com a **primeira chave fora do zero** (`[[0,25; 10], [0,75; 30]]`, u 1,125 → u' 0,625 e valor 25; contando as voltas do zero daria 10), laço com `sai_cubica` (8,75), gradiente (`#ff8000` = [1; 128/255; 0]), relógio (acerto 0,32 × 0,8 s + 0,05 s = 0,306 s; em t = 0,666 s: `real_s` dá u 0,2 a 1,8× e 0,4235 a 0,85×, com fim em 0,846 s e 0,561 s; `fracao_clipe` dá u 0,45 e fim 0,786 s nas três velocidades), as três rotações e a ordem YXZ da base, a órbita (âncora [1, 2, 3], raio 2, altura 0,5, ângulo 90° → origem [1; 2,5; 5]), `Pc` nas seis direções da lâmina (determinante 1, lâmina para +Y), o pivô, a cópia da arma (o pivô cai no ponto da órbita) e a geometria das medidas (trecho × cilindro, esfera × cilindro, esfera × trecho, volta mais curta). Além disso, uma **conta à parte** escrita no teste (rotação vetor por vetor pela fórmula de Rodrigues, sem matriz; curva, laço, gradiente e relógio reescritos) confere **todos** os casos dos cinco grupos novos do `esperado.json` do adaptador.

**2. `esperado.json` do adaptador** (`Tools/Efeitos/TesteComposicao`). Grupos novos, com as formas da tabela do contrato: `peca_tempo` (64 casos), `curvas_repetir` (21), `gradiente` (12), `peca_transformacao` (27), `arma_quadro` (10), e a chave `contrato_f2_e3`. Os 19 grupos que já existiam ficaram iguais e na mesma ordem: o texto antigo, sem o fecho, é prefixo do novo (109153 → 172515 bytes; os primeiros 109041 caracteres iguais). Os dois últimos casos de `curvas_repetir` foram acrescentados **no fim** a pedido da sessão principal (os 19 de antes não mudaram, conferido caso a caso): primeira chave fora do zero e `u` quase no fim de uma volta, que separam `floor((u − t₀) ÷ P)` de `floor(u ÷ P)`; o teste confere que a conta errada dá outro valor neles. `gerar_esperado.mjs conferir` em dia.

**3. Catálogo e substituto.** Parte B: cada entrada de `perfis/catalogo_pecas.json` aponta para uma fábrica que existe no `Vfx.cs`, com a assinatura, os nomes e a ordem dos argumentos lidos do `.cs`; toda "chamada literal no jogo" citada como origem de um padrão existe no código do cliente; `Vfx.Glow` e `Vfx.Dark` com os padrões escritos; o que cada material aceita por instância é o que o shader declara (a `sombra` **não** tem `tint`). As tabelas do substituto da página (`pagina/vfx_pecas.js`: lança, risco no chão, lâmina, meia-lua, fatias) são as do `.cs`, lidas do texto; nas 8 malhas, com os padrões e com outras medidas, nenhum vértice sai da esfera nominal e o mais distante chega a 80% do raio ou mais (lâmina 85%; risco no chão 98%; as outras 99% ou mais). `CAMERA_DO_JOGO` confere com o `app.js` e com o `CameraOffset` do `Game.cs`.

**4. Formato.** Parte C: página e servidor com a versão menor 3, teto de 16 trilhas e as mesmas listas (blocos, tipos de âncora, relógios, materiais, eixos, nomes do catálogo, faixas, ordem dos campos, textos das unidades); a composição de teste válida nos dois, com o mesmo JSON normalizado; só o que usa algo novo passa a 3 (âncora `heroi`, bloco `peca`, `repetir` ou `fracao_clipe` na curva de um clarão), e o resto fica na versão que tinha; as **doze** composições (seis gravadas, seis exportadas) regravam exatamente iguais na página e no servidor; 16 trilhas aceita e 17 recusa; oito formas de peça conservada (válida, com aviso, não desenhada, `peca.aparece` = 1 com o motivo); oito erros de formato recusados nos dois lados; `gravar_revisao` chamado direto com `versao_menor` 1 grava 3. **Arquivo completo sozinho** (pedido da sessão principal): `normalizar` e `gravar_revisao` escrevem sempre todos os parâmetros da entrada do catálogo (os que faltam com o padrão, origem "proposta") e o `material`; o que o arquivo já diz fica; nas 8 entradas e na cópia, página e servidor escrevem o mesmo arquivo, e normalizar de novo não muda nada.

**5. Registros.** Parte D, em pasta temporária: `cli.mjs medir --composicao Teste_Peca_Orbita --json` sai 0 com 8 registros do anel e 9 da cópia; `peca.aparece` é erro objetivo (não provisório), `peca.sobra`, `peca.atravessa_heroi` e `peca.salto_no_laco` são avisos técnicos provisórios com a origem "proposta", e as outras cinco são medidas sem referência. Valores contra contas feitas no teste: 2 voltas em órbita e 4 de giro; `k` contra a lâmina medida no mundo ÷ a lâmina na malha (por outro caminho); velocidade da ponta entre a corda de um passo e `raio × ω × v` a 0,85×, 1× e 1,8×; sobra do `real_s` que cresce com a velocidade (0 a 1×; 0,176 s a 1,8×) e do `fracao_clipe` que não muda (0,05 T nas três); lâmina apontada para dentro = 100% no corpo, para fora = 0; esfera de 0,1 m a 0,6 m do eixo = 0 e a 0,35 m = 100%; esfera no meio do trecho câmera–peito = 100% e do outro lado = 0; salto no laço (350° = 1, com 10° de falta; 720° = 0; cor que termina noutra cor = 1); `peca.aparece` = 1 com disparo fora do clipe, com a mão esquerda vazia e com nome fora do catálogo (este pelo `cli.mjs`: erro objetivo fora). Medido nas três velocidades com o comando: 0 erro objetivo; o anel no chão sob o herói dá `peca.atravessa_heroi` 100% (aviso técnico fora: a esfera nominal dele, centrada no herói, entra no cilindro do corpo; é o esperado para um anel no chão em volta do herói, e é aviso técnico, não veredito); a cópia dá 2 voltas, 4 giros, `k` 0,95 e ponta a 36,7, 43,2 e 77,8 m/s.

**6. Esperado e comparação com o Godot.** Parte E: o pedido não muda de forma; composição sem peça não ganha `pecas`; com peça, todo quadro tem `pecas` com a forma do contrato; o quadro 9 conferido à mão (a base da lâmina cai no ponto da órbita, a ponta a lâmina × `k` dali, as três colunas com comprimento `k`; no anel a escala, a opacidade, o `tint` = gradiente × força e a origem); `visivel` só dentro da vida; `fim_s` conta a peça. Na comparação: medido igual = nada fora; visível trocado e cópia que não usa a malha da arma = erro objetivo; origem e ponta a 6 mm fora e a 4 mm dentro; nó girado 0,6° fora e 0,4° dentro (e a escala não acusa); nó 0,02% maior fora e 0,005% dentro (e o giro não acusa); opacidade, revelar e tint a 2e-5 fora e a 5e-6 dentro; quadro invisível só com `{ visivel: false }` passa; quadro visível sem origem, colunas ou opacidade conta como falta; medido sem `pecas` ou com `{ erro }` conta como falta; nós que sobram no fim = erro objetivo. As nove tolerâncias novas de `perfis/tolerancias_godot.json` têm os valores e as classes da tabela do contrato, todas "proposta".

**7. A suíte não é tautológica (prova).** Fora do repositório, 22 trocas de UMA conta por uma conta errada, cada uma seguida da suíte e da volta do arquivo (sha256 conferido): laço contado do zero, cor ÷ 256, base na ordem Rx·Ry·Rz, órbita com `Ry(+θ)`, órbita para o outro lado, `fracao_clipe` sem dividir por T, `viva` sem a ponta do fim, fim sem multiplicar por T, cópia sem descontar o pivô, cópia sem o `k`, `Pc` de X e de Z trocados, sobra contada de 0,9 T, voltas sem desenrolar, velocidade sem a velocidade do golpe, `tint` sem a força, escala absoluta em vez de relativa, giro sem normalizar as colunas, matriz do nó transposta, largura da meia-lua sem o expoente, página sem escrever o material, servidor sem escrever o material, esperado sem a ponta. **As 22 fazem a suíte sair com 1.** Duas (matriz do nó transposta e meia-lua sem expoente) passaram despercebidas na primeira versão do teste (os casos escolhidos eram simétricos); ganharam um caso sem simetria cada e passaram a ser vistas.

**8. O que não mudou (prova).** `medir --composicao --json` das seis composições a 1×, antes e depois da rodada: **iguais byte a byte** (mesmo sha256 nas seis; o perfil `efeito_ataque_fisico` continua na versão 2, com o acréscimo em `acrescimos`, e nenhuma das 21 entradas antigas mudou). As doze composições (seis gravadas, seis exportadas) com o mesmo sha256 de antes; `git status --porcelain Tools/Bancada/composicoes Client/Assets/Efeitos/Composicoes` vazio. Em `perfis/tolerancias_godot.json` (25 → 34 entradas) só mudou o texto do motivo de `nos_no_fim` (passou a citar as peças; o valor e a classe são os mesmos). Dos 177 casos antigos de `casos_composicao.json` mudou um: "versao_menor maior que a conhecida" usava 3 e passou a usar 99, porque a 3 agora é conhecida. Testes antigos acertados pelo mesmo motivo, sem mudar o que conferem: `validar_composicao.mjs` (a versão "futura" é a conhecida + 1), `validar_f2e1e2.mjs` (a bancada lê a 2 "ou mais") e `validar_godot.mjs` (as métricas da peça ficam de fora da lista das que uma composição sem peça tem de mostrar, como as do clarão). `validar_f2e0.mjs` parte C ganhou os cinco pares novos de `LIMITES_EFEITO` × perfil (`peca_sobra_max`, `peca_atravessa_max`, `peca_salto_max`, `heroi_raio`, `heroi_altura`).

**Suítes em 2026-12-11 (todas com saída 0):** `validar.mjs` (maior diferença 0,0000; 0 fora da tolerância), `validar_composicao.mjs`, `validar_esqueleto.mjs`, `validar_exportar.mjs` (24), `validar_f2e0.mjs` (84), `validar_f2e1e2.mjs` (123), `validar_f2e3.mjs` (156), `validar_godot.mjs` (129), `validar_golpe.mjs` (76), `validar_marcha.mjs`, `validar_rodada8.mjs`, `validar_composicao.py` (239 casos), `validar_medidas.py`, `validar_versoes.py`. `gerar_esperado.mjs conferir`: em dia.

**Conferido na página** (servidor de teste na porta 8767, fechado no fim; nada gravado, `/aprovar` não chamado): a composição de teste aplicada por `window.bancada.aplicarComposicao` (a página completou a `largura` do anel e os dois materiais); o anel desenhado no chão e a cópia da arma em órbita, com uma barra para cada peça na linha do tempo; a matriz desenhada é a da conta ÷ 1,8. A 0,85×, 1× e 1,8× a cópia (`fracao_clipe`) tem o mesmo `u`, a mesma origem e a mesma matriz em cada instante do clipe (u 0,1 no quadro 6; 0,225 no 9; 0,4333 no 14; 0,6 no 18), e o anel (`real_s`) dura mais clipe quanto mais rápido o golpe (no quadro 9, u 0,0518, 0,044 e 0,0244; some antes do quadro 18 a 0,85× e a 1× e ainda está visível no 22 a 1,8×). Antes disso, na mesma rodada: "+ peça" com a meia-lua, curvas, "repetir", parâmetro, base, relógio, material, gradiente, recusa de valor fora da faixa e remover, sem erro no console.

**Não conferido nesta parte (a da bancada):** o lado C# (`CompositionMath.cs`, `ComposedPieceView.cs`, o adaptador) e o Godot: nenhum `dotnet` nem Godot rodou aqui. Ficam para a rodada do Godot: a `Transparency` sobre o material opaco da arma, os shaders de brilho e de sombra na peça (a página não os imita), o `tint` da peça `sombra` (cor posta num material próprio), a cópia com a arma guardada nas costas, o `seguir` com o herói andando ou girando (na bancada o herói não sai do lugar) e se a câmera do pedido enquadra a órbita inteira (o pedido não mudou). Na página, a aparência do substituto foi vista num quadro; a cor e o `revelar` por vértice são aproximações e não foram comparados com o jogo. Nenhuma entrada do catálogo restringe materiais hoje, então "material que a entrada não permite" não tem caso de teste.

**Correções depois da revisão independente da F2-E3 (2026-12-11; veredito "aprovada com correções").** (1) A comparação com o Godot passou a acusar a **peça a mais**: cada id que o medido traz em `pecas` e o esperado não tem conta como `godot.peca_visivel` fora (erro objetivo), com o id e o quadro; antes, um medido com uma peça intrusa dava tudo dentro. Uma exceção: a peça a mais que vem como `{ erro }` fica "não comparada" (o jogo diz que não a desenhou). Três conferências novas em `validar_f2e3.mjs` (peça a mais com peças, sem peça e invisível = fora; `{ erro }` = não comparada; o medido certo continua dentro); com a conferência nova desligada no código as três falham. (2) O texto de `peca.atravessa_heroi` no perfil dizia que a conta usa o raio e a altura de `parametros`; a conta usa os números de `LIMITES_EFEITO` (`pagina/rastro.js`), e `parametros` só os espelha para o `validar_f2e0.mjs` parte C amarrar. O texto do perfil e do `LEIA.md` foi corrigido; nenhum número mudou. As outras métricas novas da peça foram conferidas: `peca.sobra` e `peca.salto_no_laco` só citam a tolerância, que é mesmo lida do perfil. (3) `peca.atravessa_heroi` e `peca.passa_na_camera` usam a esfera nominal, que é cheia: dão aviso falso em peça vazada centrada no herói (o anel de teste dá 100% sem tocar o cilindro). A conta não mudou (o contrato pede a esfera nominal); o nome, a conta e o "não prova" do registro, o aviso da página e o `LEIA.md` passaram a dizer que a medida é aproximada e erra para mais em anel, arco e faixa. (4) Os avisos do clarão que diziam "reservado para a F2-E3" passaram a dizer "forma reservada: conservada no arquivo e ainda não desenhada", sem citar entrega (`composicao.js`; os comentários de `composicoes.py`, `curvas.js`, `clarao.js`, `trilhas.js`, `editores.js` e do `validar_f2e1e2.mjs`); nenhum teste comparava o texto antigo. (5) **Decisão da sessão principal, registrada:** a constante de versão menor do leitor do jogo subiu de 1 para 3 nesta entrega, contra o texto do §0 do contrato, porque o leitor agora lê tudo da 1.2 e da 1.3 e o aviso "versão mais nova que a deste leitor" só deve sair quando for verdade (arquivo acima de 3); a nota de exceção no contrato é da sessão principal. Contagem depois das correções: `validar_f2e3.mjs` **159**; as demais iguais. `medir --composicao --json` das seis composições, medido de novo depois das correções: igual ao de antes da rodada em tudo menos o campo `data` de cada registro (a data do registro é em UTC e virou 2026-12-12 durante a conferência; trocando só essa data, os seis arquivos ficam iguais byte a byte; nenhuma das seis tem peça).

## F2-E4 (2026-12-11): a Estocada (902) como prova de ferramenta, lado da bancada

Entrega de FERRAMENTA: `composicoes/Prova_Estocada_902_903.json` reproduz em números o efeito que o jogo faz à mão; não é arte nem efeito aprovado (#217) e nada muda no jogo. O formato, as grandezas, as tolerâncias e as lacunas L1 a L11 estão no `LEIA.md` ("F2-E4"). A conferência é `testes/validar_f2e4.mjs` (122 conferências, com os casos da rodada real e os da revisão independente). Nenhum formato nem conta mudou: `gerar_esperado.mjs` e `esperado.json` do adaptador ficaram como estavam, e as 34 tolerâncias antigas de `perfis/tolerancias_godot.json` também.

**1. O código do jogo.** Parte A: cada número usado está escrito no teste com o arquivo e a linha do `.cs` (`WeaponStrikeVfx.cs:30, :50, :59, :74, :80, :83, :86, :109-110, :128-140, :143-147, :153-155, :258-269, :299-304, :309-312, :316-320, :324-325, :362`; `Vfx.cs:27, :29, :42, :59, :108, :114, :149-154, :313`; `Game.Skills.cs:995`), e o teste abre o `.cs` e confere que a linha ainda diz aquilo. As contas derivadas são refeitas em float32: ponta 2,15; cauda 0,95; comprimento 1,2; o raio-x pula 0,05; o pulso nasce em 0,029167 s; sulco de 0,85 com 1,25; vida 0,40 s; comprimento do raio-x 1,2 (a 0,000001 da fronteira com 1,1). **Todos os números da seção 2 do contrato batem com o código.**

**2. A composição.** Parte B: válida e normalizada (página e servidor devolvem o arquivo), versão menor 3, 12 trilhas com os 12 ids na ordem, a nota de prova de ferramenta, alvo a 2,0 m, as cinco âncoras novas, e cada trilha campo a campo contra os números da parte A (parâmetros do catálogo, material, âncora, relógio, atraso, duração, chaves das curvas com a forma, cor em `#rrggbb`), com a origem "regra" onde vem do código e "proposta" onde não vem. A base `[−90, 0, −90]` conferida como matriz. Parte C: o `rastro_dir`, as quatro âncoras, o evento do acerto, o clipe e a postura são iguais aos que o `criar-composicao --habilidade 902 --direita 903` gera (o comando de verdade, em pasta temporária). Parte D: `medir --json` com 0 erro objetivo e `peca.aparece` dentro nas 9 peças (57 dentro, 1 fora, 79 medidas, 2 artísticos; o fora é `rajada.longe_da_lamina`, 0,43 m contra 0,30).

**3. Pedido com todos os quadros.** `lerQuadros`: sem o texto, o padrão de sempre; `todos`, de 0 a n − 1; lista escrita com 25 continua recusada. O pedido da prova tem 25 quadros, e o esperado dos seis quadros padrão é igual ao dos mesmos quadros do pedido completo. As 9 peças ficam visíveis dos quadros 8 (o pulso, 9) a 19.

**4. As comparações com o feito à mão.** O `medido_a_mao.json` de verdade só existe depois da rodada no Godot; aqui ele é **fabricado no teste pelas contas do jogo** (`Ramp`, `EaseOut`, `Lerp` em float32, escritas no teste: não usa as curvas da composição), com as malhas do jogo (lança 96 vértices, anel 192, risco 24, esfera 104) e as do adaptador em `malhas_da_composicao`. Depois da rodada real ele imita a forma do medido de verdade: caixa das malhas planas com 0,00001 m de espessura, halo nos eixos do mundo com `efeito.colunas`, luz só com `aceso` e `energia` quando o efeito está morto, material com `nome`.

- **Igual:** C2 e C3 com 0 fora e 0 erro objetivo. Nas 9 peças, visível, origem, escala, alfa efetivo, cor, revelar e caixa da malha dentro, e a orientação em 8 (a do halo é a L11) (alfa efetivo abaixo de 0,0000001; 0,000002 no pulso, pelo arredondamento do atraso; cor abaixo de 0,0025, pelo `#rrggbb`); luz e faíscas dentro. Como medida sem referência: **L1** nas 9 peças, **L3** nos 4 anéis, **L9** nas 6 peças que guardam alfa na cor, **L5** nas faíscas, **L11** no halo (95 dentro e 21 medidas na C2; 94 e 22 na C3, com a esfera contra o substituto: os mesmos números da rodada real). O raio-x da lança fica a 4 mm (dentro dos 5 mm).
- **Fora explicado por lacuna:** raio-x da lança com 1,1 m → **L2** na caixa da malha; tolerância de origem de 1 mm → **L2** na origem do raio-x (as outras 8 peças continuam dentro); quadro dentro do degrau do revelar → **L8** nas 4 peças que têm o degrau.
- **Fora sem lacuna** (aviso técnico, achado numerado): a lança 2 cm fora num quadro (achado A1, com o quadro); o raio-x 2 cm para o **lado** (a L2 só explica ao longo da lança); raio-x com 1,0 m e **lança** com 1,1 m; anel com 100 vértices, anel de outro tamanho com 32 fatias, risco com 48 vértices; material de outro tipo; alfa da cor mudando o alfa efetivo (alfa e fade cru fora); a mesma diferença de revelar **fora** do degrau; pulso visível um quadro antes; cor, giro e escala; luz (energia, alcance, apagada); faíscas (quantidade, direção, gravidade); condições (gráficos, alvo, velocidade) e nós no fim; campo que falta num quadro visível.
- **Erro objetivo:** `ok: false` com `erro: "mapeamento"` (sem nenhuma medida de peça inventada); peça da composição que falta, peça a mais, faíscas que faltam; quadro faltando; sha diferente ou ausente. Em todas as rodadas, só `a_mao.mapeamento`, `a_mao.quadros` e `a_mao.sha` têm a classe "erro objetivo", e toda lacuna é "medida".

**5. O comando.** `comparar-a-mao <pasta> --json` grava `comparacao_a_mao.json` e `.md` com C1, C2 e C3; C2 e C3 iguais às da conta direta; C1 com 111 dentro e 0 fora; sem contagem nem nota fora das três; a lista das onze lacunas com o que cada comparação marcou. Com um fora sem lacuna, sai 0 e o texto lista o achado; com o mapeamento errado, sai 0 com os erros objetivos; sem o `medido_a_mao.json` ou sem pasta, sai 1 com o motivo; com a composição gravada diferente da do esperado (sha256), recusa.

**6. Tolerâncias.** Bloco `a_mao`: 28 entradas, uma por métrica, todas "proposta" com motivo; erro objetivo só em mapeamento, quadros e sha. Arquivo sem o bloco, com classe trocada, origem que não é "proposta" ou sem motivo: recusado.

**7. A suíte não é tautológica (prova).** Fora do repositório, 25 trocas de UMA conta por uma errada, cada uma seguida da suíte e da volta do arquivo (sha256 conferido): alfa efetivo sem o alfa da cor (dos dois lados), L1 explicando tipo trocado, L2 de origem sem tirar o previsto e explicando qualquer resto, L2 de malha aceitando 0,2 m e valendo para qualquer lança, L3 sem os 6 vértices por fatia e sem a mesma caixa, L8 explicando qualquer quadro, L9 com o alfa efetivo diferente, luz acesa só pelo campo, quadros contados com o mapeamento errado, shader com o prefixo, gravidade do vetor sem trocar o sinal, fora explicado saindo como fora, `todos` sem o último quadro, `comparar-a-mao` sem conferir o sha, tolerância de origem de 5 cm, L3 com qualquer número de fatias, L11 sem conferir o feito à mão contra a raiz, sem conferir o lado da composição e valendo para qualquer peça, caixa do catálogo sem a espessura do Godot, a espessura posta também na malha lida do Godot, espessura de 1 mm. **As 25 foram pegas** (de 1 a 21 conferências falhando em cada uma).

**8. O que não mudou (prova).** As doze composições (seis de ataque, seis exportadas) com o mesmo sha256 de antes da rodada. Os testes que contavam as composições gravadas (`validar_f2e1e2.mjs` parte C, `validar_f2e3.mjs` parte C) passaram a deixar de fora as provas de ferramenta (`Prova_*.json`), que são da 1.3 de propósito e têm o teste delas; o que conferem das seis e das doze não mudou (6 e 12, normalizar igual, versão menor abaixo de 2 e de 3).

**Suítes em 2026-12-11 (todas com saída 0):** `validar.mjs` (maior diferença 0,0000; 0 fora da tolerância), `validar_composicao.mjs`, `validar_esqueleto.mjs`, `validar_exportar.mjs` (24), `validar_f2e0.mjs` (84), `validar_f2e1e2.mjs` (123), `validar_f2e3.mjs` (159), `validar_f2e4.mjs` (122), `validar_godot.mjs`, `validar_golpe.mjs`, `validar_marcha.mjs`, `validar_rodada8.mjs`, `validar_composicao.py` (239 casos), `validar_medidas.py`, `validar_versoes.py`. `gerar_esperado.mjs conferir`: em dia.

**A rodada real no Godot (2026-12-11; rodada pela sessão principal, comparada aqui).** Godot 4.7.2, 25 quadros, 12 com o efeito vivo, 8 posições mapeadas, raio-x da lança 1,2 m; as contagens de vértices do teste (96, 192, 24 e 104) são as que o Godot deu. `comparar-a-mao` sobre os arquivos reais: **C1 111 dentro, 0 fora; C2 95 dentro, 0 fora, 21 medidas sem referência; C3 94 dentro, 0 fora, 22 medidas sem referência; nenhum erro objetivo.** As 21: L1 em 9 peças, L3 nos 4 anéis, L9 em 6, L11 no halo, L5 nas faíscas; a 22ª são os vértices da esfera contra o substituto. Maiores diferenças: origem 4,0 mm (raio-x da lança), alfa efetivo 0,0000017, cor 0,0015, escala 0,0000087, energia da luz 0,00000006. A primeira passada deu 1 fora na C2 (orientação do halo, 90°) e 11 na C3 (o mesmo, a caixa de 6 malhas planas por 0,00001 m e os vértices dos 4 anéis); os três ajustes foram no comparador e estão no `LEIA.md` ("A rodada real no Godot"): a lacuna L11, a espessura que o Godot dá à caixa de malha plana na comparação com a caixa do catálogo (a C2 não mudou), e com ela a L3 valendo na C3. A composição não foi tocada (mesmo sha256 do pedido).

**Correções depois da revisão independente da F2-E4 (2026-12-11; veredito "aprovada com correções").** (1) **L11 conferia um lado só.** A regra só olhava o feito à mão (orientação igual à da raiz do efeito); o halo **composto** girado 45° saía como "sem referência (L11)" em vez de "fora". Agora ela exige também que o lado da composição esteja nos eixos do herói (giro até a identidade dentro da tolerância). Casos novos: halo composto girado 45° em volta de Y e 90° em volta de X saem fora na C2 e na C3; a lança nos eixos do mundo no feito à mão sai fora (a regra é só da esfera); o caso real continua L11, com os dois giros na evidência. (2) **L3 aceitava qualquer número de fatias diferente de 64.** Agora só vale com os vértices de 32 fatias (192) contra os de 64 (384), com a mesma caixa; um anel de 48 fatias (288 vértices) sai fora; a evidência traz as fatias dos dois lados. (3) **Documento:** as fotos `a_mao_q*.png` e a `folha_a_mao.png` saem sem faíscas (o relógio do efeito fica parado para medir; no jogo elas existem) e sem rastro (L10): quem comparar as folhas a olho vê uma diferença que não é do efeito. (4) **Pendente de propósito:** a `nota` da `Prova_Estocada_902_903.json` diz "lacunas L1 a L10" e já são L1 a L11; não foi regravada porque o sha256 está preso ao pedido e à rodada real, e será acertada na próxima regravação (novo pedido e nova rodada no Godot, na F2-E5). (5) **Material na C2:** o lado composto usa as constantes do catálogo (`MATERIAL_DO_CATALOGO`), não o material do nó que o adaptador montou; a grandeza mede "catálogo × jogo" e não veria um adaptador com outros parâmetros. Está escrito no `LEIA.md` e no `comparacao_a_mao.json` ("o que nenhuma das três prova"). Depois das correções, o `comparar-a-mao` sobre os arquivos reais deu os mesmos números: C1 111 dentro, 0 fora; C2 95, 0 e 21 medidas; C3 94, 0 e 22.

**Não conferido nesta parte (a da bancada):** nenhum `dotnet`, Godot ou Blender rodou aqui; li os arquivos que a rodada gravou. A espessura de 0,00001 m é um número medido nesta versão do Godot, não lido do código do motor. A L11 foi medida com o herói olhando para um lado só (90°): com o herói noutra direção o ângulo muda e a regra continua a mesma, mas isso não foi medido. A aparência nas fotos da rodada não é julgada aqui (só o Diretor). A página no navegador não foi aberta nesta entrega (nenhuma mudança de tela).

## F2-E5a (2026-12-12): o caminho bancada → jogo para o efeito de uma habilidade, lado da bancada

Entrega de FERRAMENTA, atrás de chave desligada (`MU_HABILIDADE_COMPOSTA`): o formato 1.4 (`material_parametros`), a prova regravada (revisão 3), a exportação da habilidade e a comparação com o material lido do nó. Continua prova do caminho, não arte nem efeito aprovado (#217). O que cada parte é está no `LEIA.md` ("Formato 1.4 e F2-E5"). As conferências são `testes/validar_f2e5.mjs` (62, com as da correção depois da revisão independente) e `testes/validar_f2e4.mjs` (132, com as comparações acertadas).

**1. Formato 1.4.** `validar_f2e5.mjs` parte A: página e servidor com a mesma versão menor (4), os mesmos parâmetros, a mesma faixa e os mesmos padrões, e os padrões contra as fábricas de `Vfx.cs` (o teste abre o `.cs`); a peça com o campo válida e normalizada igual nos dois lados, com versão menor 4, a unidade nova e as chaves em ordem; a peça sem o campo continua na versão que tinha; recusas nos dois lados (fora de 0 a 1, número puro, `miolo` ou `ponta` na sombra, o campo com `proprio`, o campo que não é objeto); chave desconhecida em `material_parametros` recusada nos dois (desde a correção da revisão independente; antes era conservada com aviso); `gravar_revisao` direto no servidor; os 18 casos "v1.4:" de `casos_composicao.json` (257 casos no total, os mesmos vereditos na página e no servidor); as seis composições de ataque continuam válidas e normalizam nelas mesmas.

**2. O painel.** Parte B (em Node, sobre as funções do painel): os campos que cada material tem, o padrão em cinza, escrever grava `{ valor, origem: "manual" }`, apagar tira o parâmetro e o bloco vazio, trocar o material tira os parâmetros que o novo não tem. **No navegador (servidor de teste na 8767, desligado depois):** a prova aberta mostra os 25 campos com os valores do arquivo e a origem "regra" (as duas pontas ausentes aparecem vazias, com o padrão 0 em cinza); escrever 0,3 na ponta do halo grava origem "manual"; 1,7 na borda não entra; trocar o sulco de luz para sombra deixa só a borda. Nada foi salvo pela página.

**3. A prova regravada.** Parte C: revisão 4 (a 3 mudou as âncoras e o material; a 4, só a nota), versão menor 4, as revisões 2 e 3 no histórico e as passagens no registro de alterações; as três âncoras no alvo com os deslocamentos do contrato; os `material_parametros` das 9 peças contra os números de `WeaponStrikeVfx.cs` e de `Vfx.XrayPiece`; a nota. **Pontos a 2,0 m:** o esperado dos 25 quadros de hoje contra o da revisão 2 (tirada do histórico): mesma estrutura; diferem 100 números, todos o X do sulco, por 2,2e-16 m (o `2,0 − 1,15` do double); em float32 nenhum difere. O `medir` antes e depois: os mesmos 139 registros, com os mesmos estados e valores. **Outras distâncias** (1,45; 1,6; 2,0; 3,0; 5,0 m) contra as contas do jogo escritas no teste: cauda da lança, sulco e pulso acompanham o alvo a partir de 1,45 m; o raio-x da lança só coincide a 2,0 m (a tabela do `LEIA.md` é a saída desta conferência).

**4. A exportação.** Parte D, sempre em pasta temporária: sem `--habilidade` continua recusando e diz o caminho; com `--habilidade` grava `<destino>/902.json` com `origem_bancada` (`habilidade`, `clipe_no_jogo`); recusas (outro id, id que não é inteiro, composição de ataque com `--habilidade`, clipe que a habilidade não toca, sem o acerto, só rastro, erro objetivo no `medir`, arquivo que existe sem `--substituir`), e em nenhuma delas nasce arquivo; `oJogoIgnoraHabilidade`; o `Client/Assets/Efeitos/Habilidades/902.json` de verdade está em dia com a composição (o sha256 de `origem_bancada` é o do arquivo gravado, e o conteúdo é a composição mais `origem_bancada`); a pasta só tem esse arquivo; as seis de ataque exportadas não mudaram.

**5. As comparações.** `validar_f2e4.mjs`: com o material do nó no medido do composto, as 9 peças saem "dentro" em `a_mao.peca_material` na C2 e na C3 (C2 104 dentro, 0 fora, 12 medidas; C3 103, 0, 13; C1 111, 0); composição sem o campo: a L1 de antes (95/21 e 94/22); medido na forma antiga (só o nome): as 9 peças caem nos padrões e o que difere sai fora, com a saída dizendo que veio do catálogo; o nó com outra borda, outro miolo, outra ponta ou outro shader: fora, sem lacuna, com o valor da diferença; parâmetro que falta de um lado: conta como falta; a origem do material de cada lado na saída do comando e no `.md`; as doze lacunas. **Com os arquivos reais da rodada da F2-E4** (revisão 2, copiados para fora do repositório): os mesmos 111/0, 95/0/21 e 94/0/22 de antes. A rodada da F2-E5 foi **ensaiada** com o medido real da F2-E4 mais o material que o adaptador novo deve montar; não é a rodada real.

**6. A suíte não é tautológica (prova).** Fora do repositório, 24 trocas de UMA regra nova por uma errada, cada uma seguida das suítes e da volta do arquivo (sha256 conferido): faixa até 2; sombra aceitando miolo e ponta (página e servidor); o campo aceito com `proprio`; versão menor 4 nunca (página e servidor); `parametrosDoMaterial` ignorando o arquivo; normalizar sem ordenar; padrão da sombra trocado; L1 explicando mesmo com o campo escrito; lado composto ignorando o nó; lado da bancada ignorando a composição; material comparando só a borda; origem do material contando peça escondida; exportar sem `--habilidade` não recusando; sem conferir o clipe; arquivo com o nome do clipe; `o_jogo_ignora` sem o alvo; exportando só rastro; aceitando outro id; sem exigir o acerto; trocar o material sem podar; campo vazio sem tirar; `--habilidade` comendo o argumento seguinte. 23 pegas de primeira; a que passou (material comparando só a borda) virou duas conferências novas no `validar_f2e4.mjs` (cada parâmetro, um a um, e parâmetro que falta de um lado) e passou a ser pega: 24 de 24.

**7. O que não mudou (prova).** As doze composições antigas (seis de ataque, seis exportadas) com o mesmo sha256 de antes da entrega. `Tools/Efeitos/TesteComposicao/esperado.json` em dia com a bancada sem ser regerado (`gerar_esperado.mjs conferir`): nenhum caso de leitura do campo novo foi acrescentado ali.

**Suítes em 2026-12-12, depois das correções (todas com saída 0):** `validar.mjs` (maior diferença 0,0000; 0 fora da tolerância), `validar_composicao.mjs`, `validar_esqueleto.mjs`, `validar_exportar.mjs` (24), `validar_f2e0.mjs` (84), `validar_f2e1e2.mjs` (123), `validar_f2e3.mjs` (159), `validar_f2e4.mjs` (132), `validar_f2e5.mjs` (62), `validar_godot.mjs`, `validar_golpe.mjs`, `validar_marcha.mjs`, `validar_rodada8.mjs`, `validar_composicao.py` (257 casos), `validar_medidas.py`, `validar_versoes.py`.

**A rodada real no Godot (2026-12-12; rodada pela sessão principal, com a revisão 3).** Deu os números do ensaio: **C1 111 dentro, 0 fora; C2 104 dentro, 0 fora, 12 medidas sem referência; C3 103 dentro, 0 fora, 13 medidas sem referência.** Os arquivos dessa rodada não foram comparados de novo aqui.

**Correções depois da revisão independente da F2-E5a (2026-12-12; veredito "aprovada com correções").**

(1) **A exportação aceitava o que o jogo recusa inteiro.** Reproduzido pela revisão: `material_parametros.brilho` na lança passava no validador (chave desconhecida conservada) e o `exportar --habilidade` gravava o `902.json`; o leitor do jogo recusa a peça, a tabela recusa a composição e sai o efeito feito à mão, com um aviso só no log. Corrigido em duas partes. **Formato:** chave desconhecida em `material_parametros` é erro na página e no servidor (o caso antigo de `casos_composicao.json` passou de "aceita" a "recusa" e entrou um caso novo, a reprodução: 257 casos). **Exportação:** `exportar.mjs oJogoRecusaria`, chamada pelo `conferirHabilidade`, recusa o que o `SkillEffectTable.Unfit` recusaria e que dá para saber pelo arquivo (a tabela está no `LEIA.md`, "Exportar o efeito de uma habilidade"). Conferido em `validar_f2e5.mjs`: a prova não tem nada que o jogo recuse; 16 formas que o validador aceita e o jogo recusa viram recusa com a regra certa (nome em `fonte.parametros`, `esconder_original: true`, relógio, eixo, material, forma de trecho, nome fora do catálogo, `quando` desconhecido, direção da rajada, três formas reservadas do clarão, acerto fora de 0 a 1, `nome_no_jogo` errado, evento e âncora de tipo desconhecido mal escritos); trilha desligada não recusa; pelo comando, a reprodução da revisão e mais duas recusam sem criar arquivo, e a peça desligada exporta; e, lidos dos `.cs`, as regras do `Unfit`, cada recusa espelhada do leitor e os nomes que ele conhece (catálogo com os parâmetros, materiais, relógios, eixos, formas, direções, versão menor 4) são os da bancada. **Prova por troca de regra:** 13 trocas de uma regra nova por uma errada (fora do repositório, arquivo devolvido com o sha256 conferido): 13 pegas.

(2) **A nota da prova dizia "lacunas L1 a L12"**, e a L1 fechou. Regravada pelo caminho normal como **revisão 4, só a nota** ("L1 fechada (material_parametros); L2 a L12 abertas…", com a frase do raio-x da lança). Conferido: a revisão 3 (no histórico) e a 4 são iguais em tudo, fora a nota e a revisão; o registro de alterações tem a passagem com um campo só; o `medir` antes e depois difere só no número da revisão (139 registros; 57 dentro, 1 fora, 0 erro objetivo, 79 medidas, 2 artísticos); o pedido e o esperado dos 25 quadros diferem só na revisão e no sha256. O `902.json` foi reexportado com `--substituir` e o teste confere que está em dia.

(3) **O raio-x da lança fora de 2,0 m** ficou escrito no `LEIA.md` como limitação à vista com a chave ligada, classe L2, com a tabela (a 1,6 m o composto começa a 0,60 m do herói com 1,2 m; o jogo, a 1,00 m com 0,8 m; acima de 2,05 m passa 5 cm da ponta), e "a L6 fecha a partir de 1,45 m" passou a dizer lança, sulco e pulso, não o raio-x (também no texto das lacunas L2 e L6 que sai no `comparacao_a_mao.json`).

(4) No `LEIA.md`: o teste no jogo roda a 1,25× e nenhuma outra velocidade foi exercitada; a referência da árvore é o `WeaponStrikeVfx.Play` chamado direto na mesma rodada.

**O que continuou igual (prova):** as doze composições antigas com o mesmo sha256; `Tools/Efeitos/TesteComposicao/esperado.json` em dia sem ser regerado.

**Não conferido nesta parte (a da bancada):** nenhum `dotnet`, Godot ou Blender rodou aqui; os números da rodada real são os que a sessão principal relatou. A rodada com a revisão 4 ainda não existia quando isto foi escrito. O jogo com a chave ligada não foi visto. **O leitor do jogo não roda aqui:** as regras dele foram lidas do código (`SkillEffectTable.cs`, `EffectComposition.cs`) e o teste confere que o texto continua lá; a exportação não garante que o jogo aceite o arquivo, o teste no jogo é que prova. A página **não desenha** borda, miolo nem ponta. Alvo em outro nível (L12), alcance menor que 1,45 m e o raio-x da lança fora de 2,0 m não têm número nas comparações. O teste dentro do jogo (da sessão principal) roda a 1,25×; nenhuma outra velocidade foi exercitada. A aparência continua sendo só do Diretor.
