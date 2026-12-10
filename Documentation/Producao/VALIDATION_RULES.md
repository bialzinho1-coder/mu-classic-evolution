# Regras de validação (primeira versão, 2026-12-10)

**Estado:** inventário lido do código da bancada em 2026-12-10, revisto no mesmo dia depois das rodadas 6 (alvo e rajada), 7 (medidas do golpe) e 8 (efeitos no registro, versões, estado, ciclo, monstros), mais as verificações que faltam. A bancada continua em mudança; por isso cito o arquivo, não a linha. Onde o código e este documento divergirem, vale o código. Gravidade: 0 informação, 1 amarelo, 2 vermelho. "Provisório" = como o próprio código marca.

Todas as medidas de corpo são em medidas do jogo (modelo × 1,8; `contas.js`, `CM`). Quadros: 30 por segundo, `round(duração × 30) + 1` (`contas.js`, `quadrosDo`).

## 1. O que a bancada já verifica

### 1.1 Corpo, quadro a quadro (`pagina/contas.js`: `medirQuadro`, `medidasDoPainel`, `LIMITES`)

| Regra | O que mede | Como calcula (resumo fiel) | Limite atual | De onde veio | Provisório? |
|---|---|---|---|---|---|
| Punho (D e E) | dobra da mão sobre o antebraço | ângulo entre (mão − antebraço) e (nó do dedo médio − mão) | amarelo > 24° (+0,1 de folga); vermelho > 40° | 24 = `rig.py` WRIST_LIMIT e conferência do crítico (2026-12-07); 40 proposto | amarelo não; vermelho sim |
| Cotovelo (D e E) | flexão no sentido natural e dobra de lado | direção cotovelo→punho no referencial de descanso do braço; flexão = atan2 no plano natural; lado = asin da componente lateral | vermelho < 0°; amarelo < 5°, > 150° ou de lado > ±12° | `bracos.py` LIMITS | não (vem de script da equipe) |
| Joelho para a frente (E e D) | quanto o joelho sai da linha quadril–tornozelo para a frente | distância do joelho à reta quadril–tornozelo, projetada na frente do corpo (frente pelo osso do quadril, sem altura) | amarelo < 0 cm; vermelho < −1 cm | skill `personagem-3d` (joelho dobra para a frente); −1 proposto | sim |
| Palma ao cabo (D e E, se a mão segura) | distância do centro da palma ao eixo do cabo; se a palma está dentro do trecho do cabo | palma = meio de mão e dedo médio, levada ao espaço da arma; distância radial ao eixo; "no cabo" = altura dentro do cabo ± 0,02 | vermelho: fora do cabo ou > mão direita + 6 cm; amarelo: > mão direita + 3 cm | relato de 2026-12-08 (6 cm); 3 cm proposto | amarelo sim |
| Ponta da arma ao chão | altura da ponta da lâmina | ponta da forma da arma no mundo, y | vermelho < 0 cm; amarelo < 2 cm | relato de 2026-12-08; 2 cm proposto | amarelo sim |
| Lâmina ao corpo | menor distância do eixo da lâmina ao tronco (sem mãos e antebraços) | 40 pontos da guarda à ponta contra os vértices do tronco | amarelo < 5 cm; vermelho < 2 cm | proposto ("nos aprovados fica acima de 11 cm") | sim |
| Pé afunda (E e D) | ponto mais baixo da malha do pé | menor y dos vértices do pé | amarelo < −1 cm; vermelho < −2,5 cm | `medir.py` sola_; números propostos | sim |
| Pés flutuam | o mais baixo dos dois pés | menor das duas solas | amarelo > 1,5 cm; vermelho > 5 cm; não conta em Run e Death | 1,5 = folga de `medir.py` stance_stats; 5 proposto | vermelho sim |
| Quadril de lado (só clipes Idle) | amplitude do quadril no eixo lateral no clipe | máx − mín de z do osso do quadril | amarelo < 3 cm (estátua) ou > 12 cm | crítico aprovou 6,4 cm (2026-12-07); faixa proposta | sim |

Pior quadro por medida: o de gravidade maior; no empate, o valor mais extremo para o lado ruim (`analisarClipe`). Conferência contra os scripts da equipe: diferença 0,0000 em quatro casos (`Tools/Bancada/VALIDACAO.md`, `testes/validar.mjs`).

### 1.2 Marcha, só Walk… e Run… (`pagina/contas.js`: `analisarMarcha`, `LIMITES.marcha`; todos provisórios)

200 amostras por ciclo entre as chaves. Dobra do joelho = 180° − ângulo quadril–joelho–tornozelo (0° = reta). **Apoio:** tornozelo até 1,5 cm acima do mais baixo dele, ou dedos até 1,5 cm acima do mais baixo; vale o maior trecho contínuo com a volta do ciclo. **Pé plano:** dedos até 0,5 cm do mais baixo.

| Regra | Como calcula | Walk (amarelo / vermelho) | Run (amarelo / vermelho) |
|---|---|---|---|
| Joelho no apoio, máx. | maior dobra nos primeiros 60% do apoio | > 25° / > 35° | > 55° / > 65° |
| Joelho no apoio, mín. | menor dobra no apoio | só valor | só valor |
| Joelho no contato | dobra na primeira amostra do apoio | > 15° / – | só valor |
| Joelho na saída do chão | dobra na última amostra do apoio | < 25° / < 15° | < 10° / – |
| Pico no balanço | maior dobra fora do apoio | < 50° ou > 75° / – | só valor |
| Perna no limite de alcance | % do ciclo com quadril→tornozelo ÷ (coxa + canela) ≥ 0,995 | só valor | só valor |
| Tranco do joelho | maior \|Δdobra\| ÷ Δt entre amostras vizinhas | > 500 / > 650 °/s | > 1100 / > 1500 °/s |
| Deslize da ponta do pé | com o pé plano, velocidade da junta dos dedos para trás × velocidade do chão lida de `MovementRules.cs`; pior diferença em % | > 5% / > 15% | > 5% / > 15% |
| Pé no chão, % do ciclo | tamanho do apoio ÷ ciclo | só valor | só valor |
| Simetria do joelho | maior \|esq(t) − dir(t + ½ ciclo)\| | > 3° / > 6° | > 3° / > 6° |
| Simetria do tornozelo | maior \|altura esq(t) − dir(t + ½ ciclo)\| | > 1 / > 2,5 cm | > 1 / > 2,5 cm |
| Quadros no ciclo | round(duração × 30); ímpar = meio ciclo entre quadros | amarelo se ímpar | amarelo se ímpar |

De onde vieram: "Diretor, 2026-12-09: o herói 'manca' andando" (o motivo em `LIMITES.marcha`). **Rótulos da referência humana (corrigidos na rodada 7, sem mudar número):** só três valores têm fonte, todos do andar: ~60% de apoio [P9], ~15° de joelho logo depois do contato [P9][P10] e ~60° no balanço [P10]. Os outros (saída do chão, tranco, contato, simetria e toda a corrida) aparecem na página e em `Tools/Bancada/LEIA.md` como **"proposta da bancada (sem fonte)"**. Na curva do gráfico (`REF_JOELHO`) só esses pontos do andar têm fonte. Os limites amarelo e vermelho são todos da bancada (provisórios), também onde a referência tem fonte. Teste: `testes/validar_marcha.mjs` (diferença 0 contra o roteiro do coordenador nas medidas de mesma definição).

### 1.3 Esqueleto, pesos e deformação (`pagina/esqueleto.js`, `pagina/malha.js`; `LIMITES_MALHA`, todos provisórios)

| Regra | Como calcula | Limite | De onde veio |
|---|---|---|---|
| Peso da perna errada (por malha e lado) | vértice de um lado (pela posição de ligação; a menos de 1 cm do meio não tem lado) com peso de ossos da perna do outro lado | vermelho: algum acima de 50% ou mais de 50 acima de 30%; amarelo: mais de 20 acima de 15% | proposto pela bancada |
| Deformação por quadro | cada aresta: comprimento no quadro ÷ no descanso; conta as fora de [0,6×; 1,5×] por lado | amarelo > 20 arestas; vermelho > 60 | proposto pelo coordenador (2026-12-10) |
| Simetria do descanso | junta esquerda × espelho (z → −z) da direita, cm do jogo; pior junta | amarelo > 0,5 cm; vermelho > 2,0 cm | proposto |
| Descanso × ligação | maior diferença de matriz entre o descanso dos nós e a inversa das matrizes de ligação | amarelo > 1e-4; vermelho > 1e-2 | proposto |
| Nomes repetidos | dois nós com o mesmo nome | vermelho se houver | — |
| Ossos fora da pele | nó sem malha que não é junta nem pai delas | amarelo se houver | — |

Limites declarados pelo código: não mede volume perdido, malha atravessando malha, nem dobra torta com arestas de tamanho certo (`Tools/Bancada/LEIA.md`). Teste: `testes/validar_esqueleto.mjs`.

### 1.4 Composição: formato (`pagina/composicao.js` e `composicoes.py`)

Esquema v1 conferido igual na página e no servidor: tipos, nomes (ASCII, até 60, sem nome reservado do Windows), ids sem repetir, cores `#rrggbb`, faixas (0–1, força 0–4), nota até 400 caracteres; desconhecido é conservado com aviso; outra versão principal é recusada. 52 casos com o mesmo veredito nos dois lados (`testes/casos_composicao.json`, `validar_composicao.mjs`, `validar_composicao.py`).

### 1.5 Efeitos: rastro (`pagina/rastro.js`, `diagnosticar`; `LIMITES_EFEITO`, todos "propostos pela bancada; nenhum vem do jogo")

| Regra | Como calcula | Gravidade |
|---|---|---|
| Âncora não resolve | a âncora não dá ponto (osso que não existe, arma que falta) | 2 |
| Âncora de tipo desconhecido usada por um efeito | — | 2 |
| Arma sem malha | a lâmina caiu no padrão do jogo (0,1 a 1,0 no eixo da arma) | 1 |
| Janela fora do clipe / invertida ou vazia | início e fim fora de [0, 1]; fim ≤ início | 2 / 2 |
| Acerto fora da janela | `em` do acerto fora de [início, fim] | 1 |
| Ponta quase parada na janela | velocidade da ponta a 1/120 s; fração da janela abaixo de 1,5 m/s | 1 se > 30% |
| Sobra no fim do clipe | fim + persistência − duração > 0 | 1 |
| Armas montadas ≠ composição | ids diferentes (`pagina/trilhas.js`) | 1 |
| Desconhecido no formato | bloco, tipo ou campo (conservado) | 1 |

### 1.6 Efeitos: alvo e rajada (`pagina/rajada.js`, `pagina/alvo.js`; rodada 6)

| Regra | Como calcula | Limite | Gravidade |
|---|---|---|---|
| A lâmina não chega no acerto | distância com sinal do segmento da lâmina ao cilindro do alvo no instante do acerto | > 0,10 m amarelo; > 0,5 m vermelho | 1 / 2 |
| Entra no alvo cedo | primeiro instante em que a lâmina entra no cilindro, antes do acerto | > 0,10 s antes | 1 |
| Atraso da rajada | disparo − acerto | > 0,05 s | 1 |
| Longe da lâmina | ponto da rajada ao segmento da lâmina no disparo | > 0,30 m | 1 |
| Fora do alvo | distância com sinal do ponto ao alvo | > 0,15 m | 1 |
| Nasce dentro do alvo | idem, < −0,01 m; diz quanto tempo as partículas levam para sair (o efeito do jogo também nasce dentro do monstro) | — | 0 (informativo desde as correções da rodada 6) |
| Partículas vivas no fim | disparo + vida − duração > 0 | qualquer | 1 |
| Quantidade | partículas por rajada; soma das rajadas ligadas contra o teto do desenho (`MAX_DESENHO` 1024) | > 64 por rajada; soma > 1024 | 1 |
| Contato com o alvo desligado | rajada de contato ou presa a âncora do alvo | não dispara | 2 |
| Tamanho | maior partícula; menor partícula | > 0,27 m (15% de 1,8 m); < 0,01 m | 1 |
| Não dispara / fora do clipe | erro de âncora ou de evento; instante fora de [0, T] | — | 2 |
| Informação | onde a lâmina avança mais e passa mais perto do alvo, relativo ao acerto | — | 0 |

Descritas também em `Tools/Bancada/LEIA.md`, "Alvo de treinamento e rajada de impacto". A rajada e o contato usam a **parte que corta** da lâmina (de 0,35 à ponta, campo `desde`). Formato da composição: v1.1 (um arquivo 1.0 continua abrindo e continua 1.0 ao regravar).

### 1.7 Medidas do golpe (`pagina/golpe.js`, `pagina/perfis.js`; rodada 7)

Só calculam com o botão Medir (tecla G) ligado, uma vez por clipe, armas, modelo e alvo. m do jogo, s do clipe **a 1×** (no jogo os ms e m/s escalam com a velocidade de ataque; as frações não). Amostragem fixa de ~1/120 s; **pico de velocidade e alcance saem até ~2% abaixo do real** (1,7% e 0,6% medidos no AttackDual): servem para comparar versões.

| Medida | Como calcula (resumo de `Tools/Bancada/LEIA.md`) | Limite hoje | Classe hoje |
|---|---|---|---|
| Caminho da ponta | soma das distâncias entre amostras vizinhas | nenhum | medida |
| Velocidade máxima da ponta (e o quadro) | diferença central da posição; o maior valor | nenhum | medida |
| Alcance da ponta à frente | maior x da ponta a partir dos pés | nenhum | medida |
| Fases (início e fim da execução; antecipação, execução por arma e do golpe, recuperação, pose segurada) | `ANIMATION_BIBLE.md` §4 (α e β do perfil) | nenhum | medida |
| Acerto antes do corte por andar | acerto da regra ≤ 55% (`ActionCutPoint` lido do `Game.cs`) | ≤ 55% | **erro objetivo** (regra do jogo, não provisória; `perfis/regras_do_jogo.json`) |
| Fim da execução antes do corte por andar | fim da execução ≤ 55% | ≤ 55% | **erro objetivo** (idem; depende de α) |
| Sincronia: acerto − início, fim − acerto, pico − acerto, alcance máximo − acerto, mais perto do alvo − acerto (ms) | instante de cada um menos o do acerto | nenhum | medida |
| Lâmina ao alvo no acerto | distância com sinal da parte que corta ao cilindro do alvo (≤ 0 = encosta) | ≤ 0,10 m no perfil ataque_duplo (`lamina_longe`, proposta) | **aviso técnico** (provisório) |
| Fim do golpe → parado | maior diferença de rotação local das juntas principais entre o último quadro do golpe e o primeiro do Idle da mesma postura (quadril em cm); nos laços, último × primeiro do próprio clipe | nenhum | medida |
| Velocidade angular máxima | ombro, cotovelo, punho, quadril e joelho de cada lado: ângulo da rotação local entre quadros ÷ Δt | nenhum | medida |
| Mudança brusca | maior \|w(k+1) − w(k)\| da curva acima | nenhum | medida |
| Peso, leitura e ritmo | — | — | **avaliação artística**: sem número, só o Diretor |

Comparação entre versões (`compararCom`, `cli.mjs comparar`): medida a medida contra uma referência gravada; se o alvo ou os parâmetros (α, β, mínimo) da referência não são os de agora, avisa e marca as medidas dependentes como "alvo diferente" ou "parâmetros diferentes", sem diferença. Testes: `testes/validar_golpe.mjs` (77 conferências; lê o `ActionCutPoint` do `Game.cs`) e `testes/validar_medidas.py` (56 casos da referência, iguais na página e no servidor).

### 1.8 Efeitos no registro, estado e ciclo (rodada 8; `pagina/efeitos_registro.js`, `perfis/efeito_ataque_fisico.json`, `pagina/ciclo.js`, `perfis/correcoes.json`)

Os diagnósticos de §1.5 e §1.6 passaram a sair como registros iguais aos do golpe (`QUALITY_STANDARDS.md` §1), com os mesmos números de `LIMITES_EFEITO`, agora com a fonte escrita no perfil `efeito_ataque_fisico` (formato `bancada-perfil-efeito` v1, **provisório**). `cli.mjs medir --composicao <nome>` e `window.bancada.medidas()` devolvem golpe + efeitos numa lista só.

| Classe no perfil | Métricas | Limite hoje |
|---|---|---|
| **Erro objetivo** (contrato da composição; não provisório) | `efeito.ancoras_resolvem`, `efeito.janela_no_clipe`, `rajada.dispara` | 0 falhas |
| Aviso técnico (provisório; fonte "proposta da bancada") | lâmina da arma, acerto na janela, ponta lenta, sobra do rastro, atravessa antes, atraso, longe da lâmina, fora do alvo, sobra da rajada, quantidade, tamanho máximo e mínimo, soma de partículas | os de §1.5 e §1.6 |
| Avaliação artística | `artistico.efeito` | veredito do Diretor |

Um perfil que pedir "erro objetivo" para item fora do contrato é rebaixado a aviso técnico pelo código. A lâmina ao alvo não é duplicada nos efeitos (já é `sincronia.lamina_alvo_no_acerto` do golpe).

**Estado da composição** (derivado, nunca escrito à mão): "medida", "passou nos testes técnicos", "aprovada pelo Diretor" ou "reprovada pelo Diretor". O texto diz quanto tem referência, por exemplo: "28 de 33 métricas com referência dentro (5 fora, 0 erro objetivo); 48 medidas sem referência; artístico (2) espera o Diretor". Nunca diz "aprovado" por conta própria: aprovada só por veredito em `aprovacoes.json`.

**Regra do desfazer do ciclo** (`cli.mjs ciclo`, no máximo 3 rodadas, teto 5; proposta): a rodada só fica se a métrica-alvo melhorou **e** nenhuma outra métrica com referência piorou. Piorar é: dentro → fora (ou sumiu); já fora e mais longe do esperado além da `folga_piora` (1% do excesso); ou aparecer nova já fora. Qualquer um desfaz a rodada inteira e o ciclo para. Só muda valor de origem `proposta` ou `ajuste_do_ciclo`; nunca `manual`, `regra`, o acerto, perfis, referências nem composição aprovada. Ensaio por padrão; `--aplicar` grava uma revisão nova.

**Alcance contra os monstros** (`monstros.mjs`, `cli.mjs alcance`): duas contagens separadas, cápsula do clique (lida do `Game.cs`) e corpo (cilindro da malha, raio no percentil 90); distâncias 2,0 e 2,4 m e o fator 2,1 em `perfis/regras_do_jogo.json` v2, conferidos contra o `Game.cs` pelo teste. Classe: medida (sem esperado); a escolha é a decisão #209.

**Lição da rodada 8 (incidente):** um teste HTTP rodou com o servidor da página ligado na mesma porta (8767); no Windows a porta foi dividida e os pedidos do teste gravaram nos arquivos reais (composição, `aprovacoes.json`, captura). Foi desfeito, mas sem cópia byte a byte anterior para provar igualdade. Regras daqui em diante: (1) teste que fala HTTP confere que a porta está livre e para se não estiver (já feito em `validar_versoes.py` e `validar_medidas.py`); (2) teste que escreve usa pasta temporária e confere por hash que os arquivos reais não mudaram; (3) antes de rodar teste que escreve, guardar cópia dos arquivos reais que ele poderia tocar. O `servir.py` de verdade ainda pode dividir a porta: risco aberto.

### 1.9 Bancada × Godot (Entrega 4, #210; `pagina/esperado.js`, `pagina/comparar_godot.js`, `pagina/chaves_godot.js`, `godot.mjs`)

`cli.mjs godot-pedido --composicao <nome>` escreve o pedido e os números esperados; o Godot (roteiro de teste) escreve `medido.json` e, opcionalmente, `chaves.json` (as chaves do clipe como ele importou); `cli.mjs comparar-godot <pasta>` compara. As contas e as 19 + 2 tolerâncias (todas proposta, `perfis/tolerancias_godot.json`) estão na tabela de `Tools/Bancada/LEIA.md`, "Contrato bancada × Godot"; o resultado real em `GODOT_COMPATIBILITY.md` §0.

| Grupo | Como compara | Classe |
|---|---|---|
| Duração, acerto (composição e regra do jogo), instante do disparo, tempo das amostras | diferença em ms | aviso técnico (tolerância proposta) |
| Sorteio, número de amostras, partículas vivas, nós de efeito no fim | igualdade exata | erro objetivo (contrato) |
| Eixo da lâmina, âncoras, pontos da fita, ponto e direção do disparo, partículas, tela | distância (m, °, px), pior quadro como evidência | aviso técnico |
| Chaves do clipe importado | chave do `.glb` sem chave do Godot a menos de 0,1 ms; total e por osso | aviso técnico; trilhas ausentes = medida |
| Aparência | — | avaliação artística (só o Diretor) |

**"Não comparado"** (estado próprio, fora da contagem de dentro): erro nos dois lados na mesma trilha; falta `chaves.json`. Erro só de um lado é "fora". Falta no medido (null, NaN, campo ausente): a evidência é a primeira falta. Medido de outra composição: recusado. Testes: `testes/validar_godot.mjs` (95 conferências) e, do lado C#, `Tools/Efeitos/TesteComposicao/` (16 grupos de números).

**Lição da E4:** a causa de um "fora" só se escreve como fato quando foi medida; o resto é dedução marcada (`QUALITY_STANDARDS.md`). A primeira hipótese ("interpolação entre quadros") foi derrubada pela medida (o pico era num quadro inteiro, onde faltava a chave).

**Chaves do herói inteiro (#211; `pagina/efeito_chaves.js`, `cli.mjs chaves-heroi <pasta>`):** compara as chaves de todos os clipes do `hero_knight.glb` com as que o Godot importou (saída de `Tools/Efeitos/chaves_do_clipe.gd -- "*" <pasta>`, que agora grava também os `valores`) e calcula quanto a ponta da espada erra por causa das chaves que faltam. Esperado desde a #211 (otimizador desligado no herói): **nenhuma chave faltando e 0,00 cm** nos 34 clipes. Rodar depois de toda troca do `hero_knight.glb` ou do `.import` dele. **Interpolação:** desde a #211 a bancada usa uma lei só (slerp, `pagina/glb.js`) nos números e na tela; antes eram duas e diferiam até 3,06 cm entre quadros; os números das rodadas anteriores (que usavam lerp normalizado) podem diferir disso entre chaves, nunca nas chaves.

## 2. Testes de linha de comando que existem

`testes/validar.mjs` (corpo contra os scripts, tolerância 0,05), `testes/validar_marcha.mjs`, `testes/validar_esqueleto.mjs`, `testes/validar_composicao.mjs` e `testes/validar_composicao.py`, `testes/validar_golpe.mjs`, `testes/validar_medidas.py`, `testes/validar_rodada8.mjs` (101), `testes/validar_versoes.py` (78), `testes/validar_godot.mjs` (95), `Tools/Efeitos/TesteComposicao/` (C#, 16 grupos), `testes/referencia.py` (roda os scripts da equipe). A linha de comando `Tools/Bancada/cli.mjs` (`medir`, `comparar`, `alcance`, `gravar-referencia`; desde a rodada 8 `medir --composicao`, `ciclo`, `versoes`, `diferenca`, `restaurar`) usa as mesmas contas da página. Resultados em `Tools/Bancada/saida/` (fora do git).

## 3. Verificações pedidas pelo Diretor que ainda NÃO existem (ou só em parte)

Dificuldade: **baixa** (conta simples sobre o que já é amostrado), **média** (conta nova ou dado novo), **alta** (precisa de modelo ou de dado que não existe). **Passaram para a §1.7 na rodada 7:** fases do golpe, velocidade da ponta e trajetória (caminho, alcance), sincronia com o acerto, regra do corte, continuidade com o parado e do laço, picos e mudança brusca de velocidade angular.

| Verificação | Proposta de cálculo | Tolerância (configurável) | Dificuldade |
|---|---|---|---|
| Limites articulares | ângulo de cada junta em relação ao descanso, por eixo (flexão, abdução, rotação) onde o osso permite; comparar com teto físico | teto por junta e perfil; referência humana em `ANIMATION_BIBLE.md` §5 (CDC [P15]); nunca alvo | média (decompor rotação por eixo de cada junta) |
| Aceleração angular e suavidade | a velocidade angular e a "mudança brusca" já existem (§1.7); falta a suavidade por SPARC por segmento de movimento [P17] e o "tranco" das mãos | sem dado: a definir; comparar com clipes aprovados | média (SPARC precisa de espectro; o jerk é sensível a ruído [P17]) |
| Trajetórias (resto) | caminho e alcance da ponta já existem; faltam as mãos, a razão corda ÷ caminho, a curvatura e as quebras (ângulo entre velocidades vizinhas) | por perfil (estocada ≈ reta; corte = arco) | baixa |
| Ordem dos picos na cadeia do braço | instante do pico de velocidade de ombro, cotovelo, punho e ponta (`ANIMATION_BIBLE.md` §3, linha 5) | sem dado: a definir | baixa |
| Contra-movimento da antecipação | recuo da ponta contra a direção da execução antes dela (§3, linha 2) | sem dado: a definir | baixa |
| Equilíbrio aproximado | centro de massa por segmentos (frações de massa de tabela antropométrica) projetado no chão, contra o polígono dos pés apoiados | dentro do apoio nos parados e no fim do golpe | alta (tabela de massas por segmento não pesquisada nesta leva; estilo pode pedir fora) |
| Movimento da raiz | deslocamento horizontal do quadril do começo ao fim do clipe; nos laços, que volta ao mesmo ponto | ≈ 0 nos clipes no lugar; sem dado nos golpes com passo | baixa |
| Interpenetração | além da lâmina ao corpo: braço × tronco, mão × armadura, arma × arma (duas espadas) | cm por par; `bracos.py` já mede "manopla entrando" fora da bancada | média (malha contra malha por quadro custa; amostrar vértices) |
| Continuidade do laço (resto) | a pose (último × primeiro quadro) já é medida (§1.7); falta a velocidade nas duas pontas e uma tolerância | ≈ 0; sem dado: a definir | baixa |
| Valores esperados das medidas do golpe | hoje só a lâmina ao alvo e a regra do corte têm esperado; o resto é classe "medida" | esperam o Diretor (perfis) | — (decisão, não conta) |
| Transições | simular a mistura do Godot: mistura linear das poses dos dois clipes durante o tempo de troca; medir pé que desliza e joelho que trava durante a troca | tempos do jogo: golpe 0,12 s; parado → andar 0,03 s (no tempo do clipe); saída de golpe 0,05 s; andar ↔ correr 0,12 / 0,22 s; outras 0,22 s (`Client/Scripts/Game.cs:1372-1374,1574`) | alta (a bancada não mistura clipes hoje, `LEIA.md`; precisa imitar o `AnimationPlayer` [P31]) |

Toda verificação nova entra com: a conta escrita aqui, a tolerância no `LIMITES` do módulo com `motivo` e `provisorio`, e um teste de linha de comando que a refaz à parte (o padrão das rodadas 1 a 7). Na rodada 7 a tolerância passou a morar também nos perfis (`Tools/Bancada/perfis/*.json`), com `fonte` e `provisorio` por valor.
