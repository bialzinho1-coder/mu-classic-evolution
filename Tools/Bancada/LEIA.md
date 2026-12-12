# Bancada de Animação

Página para **ver, medir e aprovar** as animações do herói (Dark Knight, `hero_knight.glb`) sem abrir o jogo nem o Blender. Usa o three.js como ferramenta, não como motor (decisão #166); ele é carregado da rede (jsDelivr, 0.170.0), então a página precisa de internet.

## Como abrir

Dois cliques em `BANCADA_DE_ANIMACAO.bat` (na raiz). Ele liga `servir.py` em `http://127.0.0.1:8766/` e abre o navegador. Fechar a janela preta desliga. Pela linha de comando: `python Tools/Bancada/servir.py --porta 8766 --abrir [--candidato arquivo.glb] [--videos pasta]`.

O servidor só escuta no próprio computador e lê o herói, as armas, `aparencia.json` e `pegadas.json` **direto** de `Client/Assets/Models/` (nada é copiado). Os nomes dos itens e as regras de mão (`ItemCatalog.IsTwoHanded`, `DualWieldRules`) ele lê do código do servidor do jogo, a cada abertura.

## Na tela

- **Esquerda:** arma da mão direita e o que vai na esquerda (escudo, segunda arma ou nada). A bancada monta como o jogo (`montagem.js`, traduzido de `Game.Weapons.cs` e `WeaponLooks.cs`): mesmos ossos, mesmas pegadas, mesma escolha de postura e de clipe por trás de cada nome. A postura sai do que está nas mãos, na ordem de `HeroGearView.Show`: nada nas duas mãos = "Punho" (Idle, Walk, Run, Attack e Attack2 tocam IdleFist, WalkFist, RunFist, AttackFist e AttackFist2); escudo com a mão direita vazia = "Escudo" (os mesmos parado, andar e correr, e os dois golpes no AttackFist); arma nas duas = "Dual"; senão a da linha da arma em `aparencia.json` (vazio = de base). "Cidade" não é postura: é a camada da arma guardada nas costas, que a tela não mostra (ver "Limites conhecidos"). A lista mostra cada nome que o jogo pede (Idle, Attack...) com o clipe que toca de fato (→ Idle2H) e o veredito gravado. "Todos os clipes" lista todos os do arquivo (44 em 2026-12-11).
- **Centro:** câmera livre, vistas rápidas (frente, lados, costas; ver abaixo), câmera do jogo (ângulo e distância de `Game.cs`, abertura de 45°) e câmera do jogo no zoom mais perto. "Girar herói 45°" vira o herói para ver de outros lados com a câmera do jogo. **Medidor de ângulos:** transferidor no chão (0° = frente do herói, + = para a direita dele) e arco em pé (0° = horizontal, + = para cima), de lado ou de frente. "Armadura 1" troca o corpo-base pelo set 1 (as medidas são sempre do corpo-base).
- **Embaixo:** com uma composição ativa, as trilhas dos efeitos embaixo da barra de quadros (ver "Composição de efeitos"). Tocar/pausar (espaço), quadro a quadro (← →), velocidade de 0,25× a 1×, quadro e tempo. A faixa acima da barra marca os quadros com aviso (vermelho/amarelo), o acerto do golpe (dourado, regra do jogo: 32% do clipe, Golpe Furioso 0,50/1,2, ou o "tempos" de `aparencia.json`) e o rastro quando a tabela dá. Clicar na faixa vai ao quadro.
- **Antes e depois:** se existir um herói candidato (`Tools/Bancada/saida/candidatos/hero_knight.glb`, ou o arquivo dado em `--candidato`), aparece no topo o botão **Modelo: jogo / candidato** (tecla **C**). Ele troca o boneco mantendo o clipe, a arma, a câmera e o ponto do ciclo (em % do clipe). Os dois ficam carregados; o painel de marcha e o gráfico mostram os dois. O candidato só é lido desse único arquivo (qualquer outro caminho dá 404). Lado a lado (os dois bonecos na tela ao mesmo tempo) **não** foi feito: só a troca rápida (ver Limites).
- **Direita:** cada medida com o valor do quadro atual e o **pior quadro do clipe** (clicar leva até ele); a junta com problema ganha uma bola vermelha ou amarela no boneco. Embaixo, **Aprovar / Reprovar** com nota: grava em `aprovacoes.json` (data, clipe, nome, postura, itens, veredito, nota, o resumo dos avisos e `"modelo": "jogo"` ou `"candidato"`; sem nome de usuário).

## Vídeo de referência (painel no alto da coluna da esquerda)

Para trabalhar a animação **olhando** o MU original. Os vídeos são os que o Diretor gravou da tela (`Research/VideosMU/`, fora do git); o servidor só os lê dali (`--videos <pasta>` troca a pasta) e os serve com pedido por faixa (Range → 206), para pular no tempo. Sem a pasta, o painel diz "sem vídeos" e o resto funciona igual. Só `.mp4`, `.webm` e `.mov`.

- **Escolher:** a lista mostra a descrição de cada vídeo tirada dos catálogos da pasta (`CATALOGO*.md`: a linha da tabela, a mais detalhada quando o vídeo aparece nos dois) e a busca procura nela e nos títulos das fichas (ex.: "correr duas espadas", "escudo", "golpe"). Abaixo da descrição, as **fichas do catálogo que citam o vídeo**, com os trechos citados (q36–70 = quadros a 30 por segundo): um clique marca a entrada e a saída daquele trecho.
- **Tocar:** tocar/pausar, 0,25× a 1×, ◀ 1/30 s ▶. O vídeo não expõe quadros: o passo é 1/30 s (os vídeos são de 30 quadros por segundo). A faixa verde é o trecho; arrastar na faixa pula no tempo.
- **Trecho:** "Marcar entrada" e "Marcar saída" no ponto atual; "repetir o trecho" toca em laço. "Impacto aqui" marca o instante do acerto no vídeo (azul-claro na faixa do vídeo e na faixa do herói); a diferença para o acerto do clipe sai em pontos de % do movimento e em ms (no tempo do clipe e no do vídeo).
- **Juntos:** com entrada e saída marcadas, liga o vídeo ao clipe aberto: 0–100% do clipe = entrada–saída do vídeo. O **herói manda**: tocando, no quadro a quadro, na barra de baixo e ao arrastar a faixa do vídeo (aí o herói vai ao quadro mais perto e o vídeo segue esse quadro). Trocar de clipe desliga o "juntos".
- **Ver:** *Lado a lado* (vídeo à esquerda da vista 3D; em tela estreita, em cima), *Sobreposto* (o vídeo meio transparente por cima da vista 3D, com opacidade, tamanho, posição e espelhar) ou *Esconder*. A câmera do herói continua livre; "Câmera do jogo" ajuda a casar o ângulo (o MU filma de cima, inclinado).
- **Par vídeo ↔ clipe:** "Gravar par com <clipe>" grava em `referencias.json` (vai para o git): o vídeo relativo à pasta de vídeos, entrada, saída, impacto, clipe, nome, postura, arma, nota, a sobreposição e a data. Um par por vídeo e clipe (gravar de novo troca). A lista de clipes mostra "▶ vídeo" em quem tem par; os pares do clipe aberto aparecem embaixo do painel com **Abrir** (carrega o vídeo com o trecho e a sobreposição) e **Apagar**.
- Um vídeo por vez (`preload="metadata"`); ao trocar, o anterior é solto.

**O que o painel NÃO faz:** não tira animação, pose nem tempo do vídeo; não estima esqueleto, não recorta quadro, não copia vídeo nem imagem para o repositório. Ele só põe o vídeo ao lado (ou por cima) para o olho comparar. O MU é referência de aparência e ritmo; quem anima é o gerador (`Tools/Blender/heroi`), quem aprova é o Diretor. O tempo dos golpes nos vídeos depende da velocidade de ataque do personagem gravado (`PLANO_ANIMACOES.md`): compare a proporção (preparar : acerto : voltar), não os segundos.

## Esqueleto, pesos e deformação (rodada 4)

Para ver se a malha deforma errado, principalmente de lado. Tudo desligado, a página fica como antes (nada disto roda).

- **Vistas rápidas** (topo): **Frente** (tecla **1**), **Lado esquerdo** (**2**, a câmera fica do lado esquerdo do herói), **Lado direito** (**3**), **Costas** (**4**). São a câmera livre posta no lugar; seguem o "Girar herói 45°". "Câmera do jogo" continua igual.
- **Esqueleto** (tecla **E**): ossos em linhas e juntas em pontos, por cima do herói (aparecem através da malha), acompanhando o clipe tocando e quadro a quadro. Perna e braço **esquerdos em azul**, **direitos em laranja**, o meio em branco. Passar o mouse numa junta mostra o nome; clicar escolhe a junta (fica branca) para o mapa de calor.
- **Raio X** (tecla **X**): malha transparente, para ver o osso dentro. Vale com qualquer pintura.
- **Pintura da malha** (lista no topo; tecla **P** passa por pernas → osso escolhido → textura; tecla **D** liga/desliga a deformação):
  - **Pesos: pernas** — azul = peso da perna esquerda, laranja = da direita, cinza = resto. **Magenta** = vértice de um lado que carrega peso da perna do OUTRO lado (acima de 5%; mais forte quanto maior o peso errado).
  - **Pesos: osso escolhido** — mapa de calor do peso da junta escolhida (azul escuro 0% → verde → amarelo → vermelho 100%). A junta se escolhe clicando no esqueleto ou na lista "Osso escolhido" do painel.
  - **Deformação** — cada vértice pintado pela aresta mais esticada ou encolhida em volta dele, comparando o quadro com o descanso: cinza = igual, vermelho = esticada (cheio em 2×), azul = encolhida (cheio em 0,5×). Escala fixa, legenda no canto da tela. No painel, "Deformação neste quadro": quantas arestas passam do limite (**> 1,5× ou < 0,6×, provisório**) do lado esquerdo e do direito, e o detalhe por malha. A conta é feita na CPU só quando o quadro muda (~7 ms por quadro medidos; o primeiro quadro de cada modelo/armadura leva ~50 ms para montar as arestas).
  - As pinturas valem para **as malhas visíveis**: o corpo-base (`Body_*`) ou, com "Armadura 1", o conjunto 1 (`Set1_*`). A nota do painel diz quais estão na tela.
- **Bloco "Esqueleto e malha"** (painel da direita, uma coluna por modelo, jogo e candidato): juntas e peles, nomes repetidos, ossos fora da pele (nó sem malha que não é junta nem pai delas; a raiz do esqueleto aparece à parte), descanso dos nós × ligação da pele, simetria do descanso (pior junta; o detalhe abre ao clicar), e para cada malha com pele os vértices com peso da perna errada (acima de 15% / acima de 30%, por lado). Verde/amarelo/vermelho com limites **provisórios** (`LIMITES_MALHA` em `pagina/esqueleto.js`, também em `LIMITES.malha` de `contas.js`).
- Lado de um vértice: pela posição no descanso (z negativo = esquerda do herói); a menos de 1 cm (do modelo) do meio não tem lado e não conta. Aresta "do lado esquerdo" = as duas pontas à esquerda. Por isso os braços e as luvas também entram na contagem por lado.

## Composição de efeitos (rodada 5, Entrega 1: rastro e acerto)

A **composição** é um arquivo JSON que diz, para um clipe montado, onde ficam as âncoras, quando cada efeito liga e desliga e quanto dura. É a fonte da verdade de **tempo, posição, escala e duração**; um adaptador no Godot vai lê-la. A **aparência** (brilho, miolo branco, cor final) só se aprova no jogo. Sem composição ativa (e com as âncoras desligadas) nada disto calcula por quadro.

**Na tela.** Coluna da esquerda, gaveta **Efeitos (composição)**: **Nova pelo padrão** (a composição do clipe na tela: proposta a partir das regras do jogo), **Desligar**, **Âncoras** (tecla **A**: os pontos com o nome, por cima de tudo), um bloco por rastro (se o jogo liga esse rastro hoje; ligado, início e fim em % do clipe, persistência em s, onde começa na lâmina, cor, opacidade, força, **↺ voltar para a regra** quando o padrão todo é regra do jogo, **↺ voltar para o padrão** quando tem proposta) e o acerto. Ao lado de cada valor, a origem; no alto, quantos valores são regra, proposta e manual. **Salvar** grava com o nome do campo (se o nome já existe, sem diferenciar maiúsculas, pergunta antes de gravar por cima); **Gravadas** lista, abre e apaga. Embaixo da barra de quadros aparece uma linha por trilha: a faixa da janela do rastro com as duas alças arrastáveis e a linha do **acerto** (arrastável); clicar na linha vai àquele ponto do clipe. Mesmo relógio, mesmo quadro a quadro e mesma velocidade da bancada. No painel da direita, **Efeitos (composição)** lista os avisos dos efeitos. Com um controle deslizante ou uma caixa de marcar em foco, as setas e o espaço agem nele, não na linha do tempo.

**O rastro** segue a definição do jogo (`WeaponTrail.cs`): uma fita entre duas âncoras durante a janela, cada pedaço sumindo em "persistência" segundos (vida = 1 − idade/persistência, opacidade = vida², a base com 25% da opacidade da ponta). É calculado em função do tempo do clipe: amostras em passo fixo de 1/120 s dentro de [t − persistência, t] ∩ janela, pelas contas puras (`glb.js`: amostra → cinemática → âncora). Por isso dá o mesmo resultado tocando, quadro a quadro, para trás, em qualquer velocidade, e no Node. Desenho aditivo, sem brilho de tela.

### Formato v1 (`composicoes/<nome>.json`)

- **Unidades** (escritas no próprio arquivo, em `unidades`):
  - Tempos (`inicio`, `fim`, `em`): **fração do clipe** (0 a 1), como `TrailWindow` e `ImpactFraction`; **escalam** com a velocidade do golpe.
  - Persistência: **segundos de tempo real**, como o `keep` do `WeaponTrail`; **não escala** com a velocidade do golpe (um golpe 2× mais rápido tem a janela na metade do tempo e o mesmo rastro de 0,14 s). Na bancada há duas velocidades diferentes: a **velocidade do golpe** (a do jogo; entra nas contas, ver "Velocidade do golpe" mais abaixo) e a velocidade de reprodução (0,25× a 1×), que é só lente de ver e não entra em conta nenhuma.
  - Vida das partículas da rajada (v1.1): **segundos de tempo real**, a mesma regra da persistência.
  - `atraso_s` da rajada (v1.1): **segundos do clipe a 1×; escala com a velocidade do golpe** (como as frações; um golpe 2× mais rápido tem o atraso na metade do tempo). Vida e persistência **não** escalam.
  - Comprimentos: **metros do jogo** (o modelo já na escala 1,8).
  - Eixos: o espaço do modelo do herói (.glb), mão direita como glTF e Godot: **+X = frente do herói, +Y = alto, +Z = lado direito do herói** (esquerda = Z negativo). O adaptador do Godot converte a partir daqui.
- **Origem** de todo valor editável, `{ "valor": ..., "origem": ... }`:
  - `"regra"`: o valor que o jogo usa **hoje, neste clipe**;
  - `"proposta"`: tirado de uma regra do jogo em outro contexto, ou sugerido pela bancada;
  - `"manual"`: alguém mexeu.
- Cada rastro diz `no_jogo_hoje` (true/false): se o jogo ligava esse rastro **quando o arquivo foi gravado**. O campo fica no arquivo como está; o que o jogo faz hoje é **calculado** a cada medida (ver "O rastro no jogo hoje" na seção "Rastro no jogo") e a diferença entre os dois é só informação (campo de registro vencido: não conta como "fora" nem muda o estado técnico).
- Campos: `formato` ("bancada-composicao"), `versao` (1), `versao_menor` (1 desde a rodada 6; 0 nos arquivos sem nada da 1.1), `nome` (letras sem acento, números, `_`, `-`; até 60; não pode ser nome reservado do Windows: CON, PRN, AUX, NUL, COM1–9, LPT1–9, em qualquer caixa), `clipe` e `nome_no_jogo` (letras sem acento, números, `_`; até 60), `postura`, `armas` (`direita`, `esquerda`: id do item, inteiro, ou null), `armadura`, `unidades`, `alvo` (opcional, v1.1), `ancoras`, `trilhas`, `eventos`, `nota` (opcional, até 400 caracteres). Ids: letras sem acento, números, `_`, até 40, sem repetir (sem diferenciar maiúsculas).
- **Âncoras:** `{ id, tipo: "osso", osso, deslocamento? }` (nome do osso sem `mixamorig:`; deslocamento [x, y, z] em m do jogo nos eixos do osso), `{ id, tipo: "mao", mao: "direita"|"esquerda" }` (a junta da mão), `{ id, tipo: "arma", arma: "direita"|"esquerda", ponto: "base"|"ponta"|"lamina", fracao? }`. A lâmina é a do `WeaponTrail.BladeAxis`: o eixo mais comprido da caixa da malha da arma, no meio da caixa nos outros dois eixos, base no lado negativo e ponta no positivo; `lamina` com `fracao` 0 (base) a 1 (ponta). Arma sem malha cai no padrão do jogo (0,1 a 1,0 no eixo Y da arma) e a bancada avisa. Desde a v1.1: `{ id, tipo: "alvo", ponto: "base"|"centro"|"peito"|"cabeca", deslocamento? }` (no eixo do boneco, a 0, 50, 72 e 92% da altura; deslocamento nos eixos da composição) e `{ id, tipo: "mundo", posicao: [x, y, z] }` (m do jogo, fixo). As duas não seguem o herói.
- **Trilhas** (nesta versão só `bloco: "rastro"`): `{ id, bloco, de, ate (ids de âncora), ligado, no_jogo_hoje, inicio, fim, persistencia, cor ("#rrggbb"), opacidade (0–1), forca (0–4; 1,6 = a do jogo), nota? }`.
- **Eventos** (nesta versão só `tipo: "acerto"`): `{ id, tipo, em }`.
- **À prova de futuro.** Campo, bloco de trilha, tipo de âncora e tipo de evento desconhecidos não quebram o arquivo: são **conservados** ao abrir e ao regravar (nada se perde), não são desenhados, e a bancada avisa ("bloco X desconhecido, conservado"). `versao` 1 é lida; `versao_menor` maior que a conhecida (1) é lida com aviso; um arquivo 1.0 abre e continua 1.0 ao regravar, até receber algo da 1.1 (aí sobe para 1); outra `versao` principal é **recusada** com mensagem clara.
- **Valor desconhecido dentro de um tipo conhecido** (desde as correções da rodada 6): numa lista fechada (direção da rajada, ponto do alvo, mão e ponto da arma, lado do contato) e na forma do `quando`/`onde` (nenhuma das chaves conhecidas), um nome simples desconhecido (letras sem acento, números, `_`) **não recusa o arquivo**: o item é conservado, não é desenhado (a âncora não resolve, a rajada não dispara) e a bancada avisa. Outra coisa (número, texto com espaço, as duas formas juntas) continua recusada. **Origem desconhecida** (nome simples): conservada e **tratada como "manual"**, com aviso.
- **Um acerto só:** no máximo um evento `"acerto"` por composição (o golpe tem um acerto, a regra do jogo); um segundo é recusado.
- **Números:** inteiros (`versao`, ids de arma, quantidade, semente) aceitam `903` e `903.0` (o JSON não distingue no JavaScript), até 2^53 − 1, e são gravados como inteiro. Em **qualquer** lugar do arquivo (inclusive nos campos desconhecidos, que são regravados) é recusado o número que não cabe num double (`1e400`, um inteiro de 400 dígitos) e o texto com substituto UTF-16 solto (não grava em UTF-8). Textos de nome, clipe e id são ASCII simples; a `nota` conta caracteres (pontos de código), igual nos dois lados. A lista de composições (`listar`) aguenta qualquer arquivo ruim na pasta: marca "inválida" e segue.
- Exemplo curto (o arquivo `composicoes/AttackDual_903_903.json` é o completo):

```json
{ "formato": "bancada-composicao", "versao": 1, "versao_menor": 0, "nome": "AttackDual_903_903", "clipe": "AttackDual", "nome_no_jogo": "Attack",
  "postura": "Dual", "armas": { "direita": 903, "esquerda": 903 }, "armadura": false,
  "unidades": { "tempo": "...", "persistencia": "s de tempo real ...; NAO escala ...", "comprimento": "...", "eixos": "... +X = frente do heroi, +Y = alto, +Z = lado direito ..." },
  "ancoras": [ { "id": "espada_dir_base", "tipo": "arma", "arma": "direita", "ponto": "lamina", "fracao": { "valor": 0.35, "origem": "proposta" } },
               { "id": "espada_dir_ponta", "tipo": "arma", "arma": "direita", "ponto": "ponta" } ],
  "trilhas": [ { "id": "rastro_dir", "bloco": "rastro", "de": "espada_dir_base", "ate": "espada_dir_ponta", "ligado": true, "no_jogo_hoje": false,
                 "inicio": { "valor": 0.12, "origem": "proposta" }, "fim": { "valor": 0.5, "origem": "proposta" },
                 "persistencia": { "valor": 0.14, "origem": "proposta" }, "cor": { "valor": "#cce6ff", "origem": "proposta" },
                 "opacidade": { "valor": 0.85, "origem": "proposta" }, "forca": { "valor": 1.6, "origem": "proposta" } } ],
  "eventos": [ { "id": "acerto", "tipo": "acerto", "em": { "valor": 0.32, "origem": "regra" } } ] }
```

**De onde vem o padrão (proposta a partir das regras do jogo):** janela = "tempos" de `aparencia.json` do clipe de postura, senão `TrailWindow` de `Game.Skills.cs` pelo nome de base (AttackDual → Attack → 0,12–0,50); persistência 0,14 s e começo na lâmina 0,35 (`WeaponTrail.Follow`); cor `SkillTrailColor` sem estilo (#cce6ff, 0,85) e força 1,6 (1,0 nos golpes de estilo); acerto = `ImpactFraction` (0,32). **O jogo liga rastro por dois caminhos:** (a) nas habilidades "Skill…" (menos a guarda), só na arma da mão direita, com a janela à mão de `TrailWindow` (`Game.Skills.cs StartSkillTrail`); (b) no ataque normal do Dark Knight (`Attack`, `Attack2`), em cada mão com arma, **quando existe o arquivo exportado do clipe real** em `Client/Assets/Efeitos/Composicoes/` (`StartAttackTrails` + `AttackTrailTable`; desde 2026-12-10). Então: num golpe Skill…, o rastro da direita sai `no_jogo_hoje: true` com janela, persistência e começo na lâmina como **regra**; no ataque normal, `no_jogo_hoje` sai pelo cálculo (true se o clipe já tem arquivo exportado com rastro naquela mão) e os valores continuam **proposta**, porque o jogo usa os do arquivo exportado, não os da composição padrão. Cor e força são sempre **proposta**: no jogo dependem da cor e do estilo do golpe, que a bancada não sabe. O acerto é **regra** em todo golpe.

**Servidor.** `GET /composicoes.json` (lista), `GET /composicao/<nome>`, `POST /composicao` com `{ "acao": "gravar", "composicao": {...}, "substituir": false }` ou `{ "acao": "apagar", "nome": "..." }`. Gravar com um nome que já existe (sem diferenciar maiúsculas) só com `"substituir": true`; sem isso, 409. Mesmas travas das outras gravações (Host e Origin locais, só `application/json`, corpo até 32 KB), nome pela expressão regular antes de virar caminho, o esquema conferido no servidor (`composicoes.py`, as mesmas regras de `pagina/composicao.js`; `testes/casos_composicao.json` é lido pelos dois testes e os dois têm de dar o mesmo veredito), gravação atômica. Qualquer erro inesperado vira resposta JSON (400 ou 500), nunca conexão muda. A pasta `composicoes/` vai para o git.

**Diagnóstico** (painel da direita; limites provisórios em `LIMITES_EFEITO`, `pagina/rastro.js`): âncora que não resolve (vermelho); janela fora do clipe ou invertida (vermelho); acerto fora da janela do rastro (amarelo); velocidade da ponta da lâmina dentro da janela, com os trechos em que ela está quase parada (< 1,5 m/s; amarelo se for mais de 30% da janela); rastro que ainda está sumindo quando o clipe acaba, com quanto sobra (amarelo); armas montadas diferentes das da composição (amarelo); arma sem malha, com a lâmina no padrão (amarelo); o que o formato tem e a bancada não conhece (amarelo, conservado).

### Alvo de treinamento e rajada de impacto (rodada 6, Entrega 2; formato v1.1)

**O alvo** (`"alvo"` na raiz): um boneco de treino desenhado com formas simples (base, poste, tronco, cinta, cabeça; arte própria), à frente do herói (+X). `{ tipo: "boneco", ligado, distancia, lateral, altura, raio }`, todos em m do jogo. Para as contas o corpo é um **cilindro em pé** (raio e altura; o contorno verde fino na tela); o boneco fica dentro dele.

- **Distância 2,0 m, "regra":** é onde o herói para ao chegar no monstro para bater (cliente `Game.cs`: `AttackRange` 2,4 − `ChaseSlack` 0,4; se o alvo já está a até 2,4 m ele bate dali). O servidor aceita o golpe até `PlayerReach.Melee` 35 × 0,12 = 4,2 m (`MonsterWorld.cs`); isso é o teto, não onde o herói fica. Lateral 0, "regra" (o herói vira para o alvo).
- **Altura 1,8 e raio 0,3, "proposta":** o Skeleton Warrior do cliente tem cápsula de clique 1,8 × 0,5, mais larga que o corpo (`Game.cs`, `Looks`).
- Liga e desliga no painel (caixa do alvo). Pontos para âncora: base, centro, peito, cabeça.

**A rajada** (`bloco: "rajada"`): disparo único de partículas num instante e num ponto. Depois de disparada fica no **mundo** (não segue a lâmina).

- **Quando:** `{ "evento": "acerto", "atraso_s": {valor, origem} }` (preso ao acerto: arrastar o acerto leva a rajada junto) ou `{ "em": {valor, origem} }` (solta, fração do clipe). Na linha do tempo: o marcador é o disparo, a barra tracejada é a vida (com risca amarela se passa do fim do clipe). Arrastar o marcador solta do acerto (vira manual); "prender ao acerto" volta.
- **Onde:** `{ "contato": "direita"|"esquerda", "desde": {valor, origem} }`: o ponto do alvo mais perto da **parte que corta** da lâmina daquela mão no instante do disparo, de `desde` (fração da lâmina, 0 cabo, 1 ponta) até a ponta; padrão 0,35, "proposta" (o mesmo começo do rastro do jogo, `WeaponTrail.Follow`); arquivo sem `desde` usa 0,35. Busca exata na distância com sinal ao cilindro (`alvo.js`). Ou `{ "ancora": id }`.
- **Alvo desligado:** contato e âncora no alvo pedem o alvo **ligado**. Com o alvo desligado a rajada não dispara e o aviso é vermelho ("contato pede o alvo ligado"); as contas da lâmina contra o alvo também não rodam. Rajada em outra âncora (mão, arma, mundo) dispara normalmente.
- **Direção:** `"normal_do_alvo"` (padrão: para fora do alvo no ponto do disparo, sempre visível e nunca para dentro do corpo; com a abertura do cone espalha em leque na frente do alvo), `"contra_a_lamina"` (contra a velocidade da ponta da lâmina), `"para_cima"` ou `[x, y, z]`.
- **Conta (`rajada.js`):** cada partícula nasce com direção (uniforme na calota do cone), velocidade e tamanho sorteados por `semente` (mulberry32, 4 sorteios por partícula, sempre na mesma ordem). Posição no instante t: `ponto + direção·velocidade·idade − ½·gravidade·idade²·Y`, `idade = t − disparo`. Fórmula fechada: dá o mesmo quadro a quadro, para trás, em qualquer velocidade e no Node. Cor, opacidade e tamanho vão do início ao fim em linha reta pela fração da vida.
- **Tempo:** `vida` em **segundos de tempo real**, como a persistência do rastro: não escala com a velocidade do golpe (o disparo, preso ao acerto, escala).
- **Padrão no AttackDual (tudo "proposta"):** o ataque normal do jogo hoje não solta partícula no acerto (`ApplyOnlineHitAsync` só mostra o número). Valores de `SkillEffects.Burst` (golpes de habilidade): 18 partículas e 0,35 s (o do `Slash`), 2,25–4,5 m/s (espalhamento 1,5 × 1,5 e × 3), gravidade 4, tamanho 0,06–0,14 m (esfera de 0,1 m × 0,6–1,4). Abertura 60°, cor branca → #cce6ff, opacidade 1 → 0, tamanho constante: da bancada. Uma rajada por espada, no contato de cada lâmina. **Um acerto só ("regra", 0,32), como o jogo**: a rajada da direita dispara nele; a da esquerda com o atraso de quanto a lâmina esquerda chega mais adiante depois da direita (17 ms no AttackDual), em vez de um segundo evento de acerto.
- Na tela as partículas são cubinhos aditivos no tamanho da conta (não imitam o brilho do jogo). **Teto do desenho: 1024 partículas vivas ao mesmo tempo** (`MAX_DESENHO`, `rajada.js`); o resto é cortado, e quando a soma das quantidades das rajadas ligadas passa de 1024 a bancada avisa (amarelo). Cada rajada aceita até 512.

**Campo da composição → propriedade do Godot 4 (ALTERNATIVA DESCARTADA para a Entrega 4: ver "Contrato bancada × Godot"; a tabela fica como registro).** "Existe no cliente" = o nome já é usado pelo `SkillEffects.Burst` (C#, `CpuParticles3D`); "suposição" = não conferido no Godot (a bancada não tem o Godot).

| Composição | CPUParticles3D (no GPUParticles3D, o mesmo no `ParticleProcessMaterial`) | Conferência |
|---|---|---|
| disparo (`quando`) | `Emitting = true` no instante; `OneShot = true`; `Explosiveness = 1` (todas juntas) | existe no cliente (o Burst usa 0,95) |
| `quantidade` | `Amount` | existe no cliente |
| `vida` | `Lifetime` (s); `SpeedScale = 1` | existe no cliente |
| `onde` (ponto calculado) | `GlobalPosition` do nó | existe no cliente |
| fica no mundo | `LocalCoords = false` | suposição |
| `direcao` (vetor já calculado) | `Direction`, com o nó sem giro | existe no cliente; "sem giro" é suposição |
| `abertura` (meio ângulo, graus) | `Spread` | existe no cliente; a distribuição dentro do cone do Godot é outra (suposição) |
| `velocidade_min` / `velocidade_max` | `InitialVelocityMin` / `InitialVelocityMax` | existe no cliente |
| `gravidade` (positivo = para baixo) | `Gravity = (0, −gravidade, 0)` | existe no cliente |
| `tamanho_min` / `tamanho_max` (m) | `ScaleAmountMin` / `ScaleAmountMax`, com a malha de 1 m | existe no cliente; "malha de 1 m" é suposição |
| `tamanho_fim` (× o inicial) | `ScaleAmountCurve`: 1 → `tamanho_fim` (curva com teto ≥ `tamanho_fim`) | suposição |
| `cor_inicio`/`cor_fim` + `opacidade_inicio`/`opacidade_fim` | `ColorRamp` (gradiente de 2 pontos, 0 e 1, alfa = opacidade); material com cor do vértice e transparência | suposição |
| `semente` | `Seed` + `UseFixedSeed` | suposição (versão do Godot); o sorteio do Godot é outro: a mesma semente não dá as mesmas partículas da bancada, só a mesma estatística |

Notas da tabela (correções da rodada 6):
1. **O clarão do Burst não está aqui.** O `SkillEffects.Burst` também acende uma esfera de clarão por 0,25 s (`SkillEffects.cs:83-87`); a composição v1.1 não representa o clarão. Fica para um bloco próprio, se o Diretor quiser.
2. **"Malha de 1 m" = diâmetro 1.** O `tamanho` da bancada é o lado/diâmetro da partícula. O Burst usa uma esfera de **raio 0,05** (diâmetro 0,1) com escala 0,6–1,4: os 0,06–0,14 m do padrão são **diâmetro × escala**. No Godot, ou a malha tem diâmetro 1 e `ScaleAmount` = tamanho, ou a malha do Burst (diâmetro 0,1) com `ScaleAmount` = tamanho ÷ 0,1.
3. **O nó das partículas não pode ficar dentro do herói** (que tem escala 1,8 e gira): a escala multiplicaria tamanho, velocidade e gravidade. O Burst pendura o nó na **raiz da cena**; o adaptador tem de fazer o mesmo e pôr a posição já em m do jogo.
4. **Suspeita a conferir na Entrega 4:** o `Spread` do CPUParticles3D talvez não dê um cone redondo em volta da direção (pode espalhar mais num plano). A bancada sorteia uniforme na calota do cone; conferir no Godot antes de prometer a mesma forma.

**Diagnóstico do alvo e das rajadas** (`diagnosticarRajadas`, limites provisórios em `LIMITES_EFEITO`):
- A lâmina chega ao alvo no acerto? Distância com sinal lâmina–corpo; mais de 0,10 m é amarelo e mais de 0,5 m vermelho.
- A lâmina entra no corpo mais de 100 ms antes do acerto (amarelo).
- Informação: quando cada lâmina chega mais adiante na linha herói → alvo (é daí que sai o atraso proposto da segunda rajada) e quando passa mais perto do alvo. As contas da lâmina contra o alvo usam a parte que corta (0,35 à ponta).
- Rajada: atraso em ms para o acerto (amarelo acima de 50 ms); ponto a mais de 0,30 m da lâmina; ponto a mais de 0,15 m da superfície do alvo; **nasce dentro do corpo: informativo**, com quanto tempo as partículas levam para sair do corpo (o Burst do jogo também nasce dentro do monstro, a alvo + 1,1 m, e sai em ~0,1 s; e quantas não saem durante a vida, se houver); partículas vivas no fim do clipe, com a sobra (onde começaria o próximo golpe a 1×); mais de 64 partículas; soma acima do teto do desenho (1024); partícula maior que 0,27 m (15% do herói) ou menor que 0,01 m; rajada que não dispara, inclusive por alvo desligado (vermelho).

**No painel:** o editor do alvo, um editor por rajada (todos os campos acima, onde e direção em lista), "+ rastro", "+ rajada" e ✕ para tirar. A mudança aparece na hora, tocando ou parado; valor que deixaria a composição inválida (por exemplo velocidade mínima acima da máxima) é recusado com a mensagem e nada muda.

### Comandos para automação (`window.bancada`, no console da página)

Contrato único: todo comando devolve `{ ok: true, ... }` ou `{ ok: false, erro: "..." }` e **nunca rejeita** a promessa. O que muda a montagem confere tudo antes de mexer em qualquer coisa: se falha, nada muda.

- `estado()` → `{ ok, modelo, clipe, nome, postura, armas: {direita, esquerda}, armadura, quadro, quadros, t, duracao, fracao, tocando, vel, composicao, alvo, rajadas, velocidade_do_golpe }` (`vel` = a lente de reprodução; `velocidade_do_golpe` = a das contas dos efeitos); `alvo` = `{ ligado, distancia, lateral, altura, raio }` ou null; `rajadas` = `[{ id, ligado, disparo_s, ponto (m do jogo), vivas (partículas vivas agora), centro (média delas), erro }]`
- `await escolherClipe(nome)` (o nome do clipe ou o nome no jogo; procura também em "todos os clipes"), `await escolherArmas(direita, esquerda)` (ids inteiros ou null; id fora da lista → erro e nada muda); os dois devolvem o estado
- `irParaQuadro(q)` → `{ ok, quadro }`, `tocar()`, `parar()`
- `await aplicarComposicao(objeto)` → confere o esquema, as armas e o clipe; só então monta armas, armadura e clipe e deixa ativa; `{ ok: true, avisos }` ou `{ ok: false, erro }`
- `composicaoAtual()` → `{ ok, composicao }` (a ativa, normalizada, ou null)
- `velocidadeDoGolpe()` → `{ ok, velocidade_do_golpe, faixa_do_jogo }`; `velocidadeDoGolpe(v)` (número maior que 0; 1 = os números de sempre) escolhe a velocidade do golpe das contas dos efeitos e devolve `{ ok, velocidade_do_golpe, faixa_do_jogo: { min, max, origem }, aviso (texto se v fica fora da faixa do jogo, senão null), avisos }`. Não mexe na reprodução. Número que não serve → `{ ok: false, erro }` e nada muda
- `rastroNoJogoHoje()` → `{ ok, rastros: [{ trilha, lado, campo (o no_jogo_hoje do arquivo), calculado (true, false ou null), valor (1 = diverge), evidencia }], regra }`: o jogo liga hoje cada rastro da composição ativa? (calculado; ver "O rastro no jogo hoje")
- `avisos()` → `{ ok, avisos }`: todos os avisos do clipe na tela, `{ origem: "corpo" | "marcha" | "efeito", sev (0 informação, 1 amarelo, 2 vermelho), texto, ... }`
- `await medidas()` (rodada 7) → liga as medidas do golpe se preciso e devolve `{ ok, perfil, contagem, fases, registros }` (contagem: dentro, fora, erros_objetivos, sem_valor, medidas, artistico) do clipe na tela (o mesmo de `cli.mjs medir --json`)
- `await compararCom(nome)` (rodada 7) → compara o clipe na tela com `referencias/medidas/<nome>.json`: `{ ok, referencia, avisos (alvo ou parâmetros diferentes), linhas: [{ chave, metrica, nome, unidade, atual, referencia, diferenca, motivo? }], curvas: { lado: { ponta_m, velocidade_ms } } }`; nunca lança; mostra a tabela, a trajetória da referência (tracejada, cinza) e a curva dela no gráfico. Referência de outro clipe → `ok: false`

## O que cada aviso mede (todos em medidas do jogo: modelo × 1,8)

Os números ficam em um só lugar, `LIMITES` no topo de `pagina/contas.js`, com o motivo de cada um. "Provisório" = proposto pela bancada, sem regra escrita na equipe.

| Aviso | Conta (de onde veio) | Amarelo | Vermelho |
|---|---|---|---|
| Punho (mão × antebraço) | `medir.py` punho_ | > 24° (rig.py WRIST_LIMIT; crítico 2026-12-07) | > 40° (provisório) |
| Cotovelo | `bracos.py` cotovelo e lado | < 5° ou > 150° ou de lado > 12° (bracos.py LIMITS) | < 0° (dobrou ao contrário) |
| Joelho para a frente | `medir.py` joelho_frente_ | < 0 cm | < -1 cm (provisório) |
| Palma ao cabo / fora do cabo | `medir_armas.py` hand_on | > mão direita + 3 cm (provisório) | fora do cabo ou > mão direita + 6 cm (relato 2026-12-08) |
| Ponta da arma ao chão | `medir_armas.py` blade | < 2 cm (provisório) | < 0 cm (relato 2026-12-08) |
| Lâmina ao corpo | `medir_armas.py` blade_gap | < 5 cm (provisório) | < 2 cm (provisório) |
| Pé afunda | `medir.py` sola_ | < -1 cm | < -2,5 cm (provisórios) |
| Pés flutuam (os dois no ar) | `medir.py` sola_ | > 1,5 cm (folga de stance_stats) | > 5 cm (provisório); não conta em Run e Death |
| Quadril de lado (só parado) | `medir2.py` quadril_lado | amplitude < 3 cm (estátua) ou > 12 cm (provisórios; aprovado: 6,4) | – |

## Marcha (só nos clipes Walk… e Run…)

Motivo: o Diretor viu o herói "mancar" andando e a bancada não avisava nada. O bloco **Marcha** no painel mede cada perna em 200 amostras por ciclo (entre as chaves, não só nos quadros), mostra o valor do jogo e, se houver, o do candidato, com o quadro de cada valor (clicar leva até ele; a marca roxa na faixa de baixo é o quadro do pior valor). O **gráfico** mostra a dobra do joelho esquerdo (azul) e direito (laranja) no clipe, a faixa de "gente" alinhada no contato de cada perna, os trechos de pé no chão (tracinhos embaixo) e a linha do quadro atual; clicar vai ao quadro. Com candidato, o jogo é tracejado e o candidato cheio.

Dobra do joelho = 0° com a perna reta. **Pé no chão (apoio):** tornozelo até 1,5 cm acima do mais baixo dele no clipe, ou a junta dos dedos até 1,5 cm acima da mais baixa (a folga de 1,5 cm de `medir.py` stance_stats); vale o maior trecho contínuo, com a volta do ciclo. Antes (no roteiro do coordenador) era "ponta abaixo de 4 cm", que dependia da altura do pé do modelo e cortava o contato do calcanhar: dava 52–54% de apoio no Walk; agora dá 60–61% (gente: ≈ 60%). **Pé plano** (onde se mede o deslize): dedos até 0,5 cm do mais baixo (`medir.py` flat). A velocidade do chão é **lida** pelo servidor de `MovementRules.cs` (TownWalkSpeed, RunSpeed) e conferida com `movimentos.py` (WALK_CLIP_SPEED, RUN_CLIP_SPEED); se as duas não baterem, o painel avisa.

**"Gente" é referência geral de marcha humana, não é regra do projeto**, e **só três valores têm fonte** (lista de fontes de `Documentation/Producao/LEIA.md`): ~60% de apoio (P9), ~15° de joelho logo depois do contato (P9, P10) e ~60° no balanço (P10), todos do andar. Os outros valores (saída do chão, tranco, contato, simetria e **toda a corrida**) são **proposta da bancada (sem fonte)**, e a página mostra assim. Na curva do gráfico, só esses dois pontos do andar têm fonte; o resto da forma e a curva da corrida são da bancada. Todos os limites de marcha são **provisórios** e ficam em `LIMITES.marcha` (contas.js), com o motivo de cada um.

| Medida (por perna) | Gente, com fonte (andar) | Proposta da bancada (sem fonte) | Walk: amarelo / vermelho | Run: amarelo / vermelho |
|---|---|---|---|---|
| Joelho no apoio, máx. (primeiros 60% do apoio; o fim do apoio é a "saída do chão") | ~15° (P9, P10) | andar 15–20°; corrida 40–45° | > 25° / > 35° | > 55° / > 65° |
| Joelho no apoio, mín. | – | ≈ 5° (corrida 15–20°) | só valor | só valor |
| Joelho no contato | – | 0–10° (corrida 15–25°) | > 15° / – | só valor |
| Joelho na saída do chão | – | 35–45° (corrida 15–25°) | < 25° / < 15° | < 10° / – |
| Pico no balanço | ~60° (P10) | andar 60–65°; corrida 90–110° | < 50° ou > 75° / – | só valor |
| Perna no limite de alcance (quadril→tornozelo ÷ perna ≥ 0,995), % do ciclo | – | ≈ ¼ do ciclo | só valor | só valor |
| Tranco (maior velocidade do joelho) | – | 300–450 °/s (corrida 800–1000) | > 500 / > 650 °/s | > 1100 / > 1500 °/s |
| Ponta do pé no apoio × chão (deslize) | – | 0% | > 5% / > 15% | > 5% / > 15% |
| Pé no chão, % do ciclo | ~60% (P9) | corrida 35–40% | só valor | só valor |
| Simetria do joelho (esq. × dir. meio ciclo depois) | – | poucos graus | > 3° / > 6° | > 3° / > 6° |
| Simetria da altura do tornozelo | – | < 1 cm | > 1 / > 2,5 cm | > 1 / > 2,5 cm |

Os limites amarelo e vermelho são todos da bancada (provisórios), também onde a referência tem fonte.
| Quadros no ciclo ímpar | – | amarelo | amarelo |

Medidas do Walk e do Run do jogo de hoje e a conferência com o roteiro do coordenador: `VALIDACAO.md`. Para repetir: `node testes/validar_marcha.mjs [arquivo.glb]`.

A conferência contra os scripts está em `VALIDACAO.md` (diferença 0 nos casos medidos). Para repetir: `python testes/referencia.py saida/referencia.json` e `node testes/validar.mjs`.

## Medidas do golpe (rodada 7)

Botão **Medir** no bloco "Golpe: medidas" (coluna da direita; aparece nos clipes Attack…, Skill…, Idle…, Walk… e Run…) ou tecla **G**. **Desligado (o padrão) nada é calculado**, nem ao trocar de clipe nem por quadro. Ligado, mede uma vez por clipe, armas, modelo e alvo (cerca de 60 ms no AttackDual) e, por quadro, só move a bolinha da ponta e o cursor do gráfico. Contas em `pagina/golpe.js` (puro, roda no Node e na página), registros e comparação em `pagina/perfis.js`, tela em `pagina/golpe_tela.js`.

**Na tela:** a trajetória da ponta (linha cheia) e da base da lâmina (tracejada) de cada arma na vista 3D (direita laranja, esquerda azul; a da referência em cinza tracejado); o gráfico da velocidade da ponta no clipe (clique vai ao quadro; a faixa embaixo são as fases, o trecho claro é a pose segurada, a linha dourada é o acerto); as fases como faixas na linha do tempo, embaixo das trilhas, com o acerto como um traço (passe o mouse para ms e %); a tabela de registros (passe o mouse para a conta, o que ela não prova e a fonte; clique leva ao quadro); a referência (lista, Comparar, Limpar, Gravar como referência com nome e origem).

**Unidades e amostragem.** m do jogo (modelo × 1,8), eixos da composição (+X frente do herói, +Y alto, +Z direita), s do clipe **a 1×** (o jogo acelera o clipe com a velocidade de ataque; todas as frações ficam iguais, os ms e m/s escalam). Amostragem fixa: N = round(T / (1/120 s)) intervalos iguais, t_k = k·T/N (97 instantes no AttackDual). **A velocidade máxima e o alcance máximo saem dessa grade e ficam até ~2% abaixo do valor real** (o pico cai entre duas amostras; no AttackDual, 1,7% na velocidade e até 0,6% no alcance): servem para comparar versões, não como valor físico exato. Picos de junta: nos quadros (30 por s), com o último instante do clipe também quando a duração não é múltipla de 1/30 s. A lâmina é a de `WeaponTrail.BladeAxis` (ancoras.js), base = cabo (fração 0), ponta = fração 1.

**Fases (ANIMATION_BIBLE.md §4; proposta provisória para o Diretor).**
- **Execução**, por arma: o trecho contínuo com velocidade da ponta ≥ **alfa** × o pico do próprio clipe que **contém o acerto**; se nenhum contém, o que termina mais perto antes dele. Duas armas: a execução do golpe é a **união** (do primeiro início ao último fim), e cada arma mostra a sua.
- **Antecipação** = do começo ao início da execução; **recuperação** = do fim da execução ao fim do clipe. As três somam o clipe. O **acerto** é um instante da regra (ImpactFraction), não o fim de uma fase.
- **Pose segurada**: dentro da recuperação, o maior trecho com todas as pontas abaixo de **beta (m/s, absoluto)** por ≥ 2 quadros. Beta vem **só do perfil** (ataque_duplo: 1,5 m/s, o `ponta_lenta` de LIMITES_EFEITO, provisório); sem perfil a pose segurada não é medida e o painel diz por quê.
- Sem fases (e o painel diz por quê): sem arma; sem acerto (não é golpe); a ponta parada; ou nenhuma arma com trecho que contenha o acerto ou termine antes dele (a lâmina só corta depois do acerto).
- Alfa 0,25 (proposta da ANIMATION_BIBLE). AttackDual: execução 25,0–37,5% (100 ms; direita 25,0–36,5%, esquerda 26,0–37,5%); Attack 125 ms; Attack2H 92 ms; AttackDual2 125 ms (os números do QA).

| Medida | Conta | O que NÃO prova |
|---|---|---|
| Caminho da ponta (m) | Σ \|p(t_k+1) − p(t_k)\| da ponta | que o arco seja bonito ou legível |
| Velocidade máxima da ponta (m/s, quadro, %) | diferença central \|p(t_k+1) − p(t_k−1)\| / (t_k+1 − t_k−1), de um lado só nas pontas; o maior valor (até ~2% abaixo do real) | a velocidade no jogo (escala com a velocidade de ataque) nem o "peso" |
| Alcance da ponta à frente (m, instante) | maior x da ponta (a partir dos pés do herói; até ~2% abaixo do real) | que acerte: isso é a distância ao alvo |
| Início e fim da execução (% do clipe) | os da execução do golpe (união das armas) | onde um animador poria o começo do golpe |
| Antecipação / execução / execução da arma / recuperação (ms, %) | como acima; somam T | que a proporção seja boa |
| Pose segurada (ms, %) | como acima (beta do perfil) | que a pose "leia" bem |
| Acerto antes do corte por andar (% do clipe) | o acerto da regra contra o ActionCutPoint (Game.cs) | – |
| Fim da execução antes do corte por andar (% do clipe) | o fim da execução contra o ActionCutPoint | nada sobre a aparência; depende de alfa |
| Acerto − início da execução; fim da execução − acerto (ms) | por arma e do golpe | que o impacto "sinta" no quadro certo |
| Pico, alcance máximo e mais perto do alvo − acerto (ms) | instante de cada um menos o do acerto (+ = depois) | que o acerto esteja "no tempo certo" para o olho |
| Lâmina ao alvo no acerto (m) | distância com sinal da parte que corta (0,35 à ponta) ao cilindro do alvo no acerto (≤ 0 = encosta) | o dano: o servidor não olha a lâmina |
| Fim do golpe → Idle (graus, junta; quadril cm) | maior diferença de rotação LOCAL das juntas principais entre o último quadro do golpe e o primeiro do Idle da mesma postura; nos laços, último × primeiro do próprio clipe | a mistura que o jogo faz entre clipes (não é medida) |
| Velocidade angular máxima (graus/s, quadro) | ombro, cotovelo, punho, quadril (coxa) e joelho de cada lado: ângulo da rotação local entre quadros vizinhos ÷ Δt | dor ou junta quebrada: só a rapidez |
| Mudança brusca (graus/s, quadro) | maior \|w_k+1 − w_k\| da curva acima | tranco visível (pode ser intencional) |
| Peso, leitura e ritmo | **não tem número**: só o Diretor (aprovacoes.json) | – |

**Registros, classes e perfil.** Cada medida vira um registro `{ metrica, alvo, valor, esperado, tolerancia, gravidade, classe, evidencia (quadro, %, arma/junta/lado), sugestao, origem_do_limite, data, ferramenta }` (QUALITY_STANDARDS.md).
- **Medida sem esperado com fonte = classe "medida"**: só o valor, sem gravidade, sem cor, **fora da contagem de dentro/fora** (QUALITY_STANDARDS.md §2 e §3.5).
- As três classes do Diretor só aparecem com esperado que tem fonte, ou no item artístico: **erro objetivo** (regra do jogo lida do código), **aviso técnico** (tolerância provisória do perfil), **avaliação artística** (só o Diretor; nunca número).
- Gravidade: 0 dentro; fora → 2 se erro objetivo, senão 1. **Sem nota agregada:** só a contagem ("x dentro, y fora, z medidas sem referência, 1 artístico").
- **Regras gerais do jogo**: `perfis/regras_do_jogo.json`, valem para **todo golpe**: acerto e fim da execução ≤ 55% (Game.cs ActionCutPoint 0,55), erro objetivo, **não provisório** (lido do código; `testes/validar_golpe.mjs` lê o .cs e falha se o JSON ficar diferente).
- **Perfis de movimento**: `perfis/<nome>.json`, escolhido pelo clipe em `aplica_a.clipes`, cada valor com `fonte` e `provisorio: true`. Hoje só `ataque_duplo` (AttackDual e AttackDual2): alfa 0,25, beta 1,5 m/s, 2 quadros, a lâmina ao alvo no acerto ≤ 0,10 m (o mesmo `lamina_longe` provisório dos avisos de efeito) e o artístico.

**Referências e comparação.** "Gravar como referência" grava `referencias/medidas/<nome>.json` (vai para o git; formato `bancada-medidas` versão 2): só números (as medidas com valor e as curvas da ponta, da base e da velocidade), com data, modelo, clipe, armas, perfil, **origem** (texto obrigatório: de onde vem e se o Diretor aprovou), **alvo usado** (ligado, distância, lateral, altura, raio) e **parâmetros** (alfa, beta, mínimo segurado).
- A página (`perfis.js validarReferencia`) e o servidor (`medidas.py validar`) conferem com as mesmas regras e os mesmos casos (`testes/casos_medidas.json`):
  - cada item de `medidas` tem chave e métrica em texto e valor numérico finito, e `curvas.armas` é obrigatório;
  - origem (até 300 caracteres), nome no jogo, postura e os outros textos têm tamanho máximo e nenhum caractere de controle;
  - `data` no formato AAAA-MM-DD (data que existe) e `modelo` só "jogo" ou "candidato";
  - números finitos, sem surrogate solto, arquivo de até 1 MB, nome por expressão regular e sem nome reservado do Windows.
- Gravar por cima de um nome que já existe (sem diferenciar maiúsculas) só com "substituir" (senão 409). Com "substituir", grava o temporário e troca o arquivo de uma vez; se só a caixa mudou, renomeia depois: fica **um** arquivo, com o nome de dentro igual ao do arquivo.
- "Comparar" mede o clipe na tela e mostra, medida a medida, atual, referência e diferença, e nas curvas a maior distância da ponta e a maior diferença de velocidade.
  - **Se o alvo ou os parâmetros da referência não são os de agora, aparece um aviso**, e as medidas que dependem deles ficam "alvo diferente" ou "parâmetros diferentes", sem diferença (ela não seria do clipe).
  - Comparar nunca lança erro: referência ruim ou de outro clipe → `{ ok: false, erro }`.
- A referência de partida é `AttackDual_903_903_jogo` (AttackDual, 903 + 903, herói do jogo, alvo a 2,0 m e raio 0,30, perfil ataque_duplo, 2026-12-10), marcada "referência de partida, não aprovada pelo Diretor".

**Linha de comando** (sem tela, as mesmas contas; o índice vem de `servir.py indice()`):

```
node Tools/Bancada/cli.mjs medir --clipe AttackDual --direita 903 --esquerda 903 [--modelo jogo|candidato] [--json]
     [--alvo-distancia 2.0] [--alvo-raio 0.3] [--perfil ataque_duplo]
node Tools/Bancada/cli.mjs comparar AttackDual_903_903_jogo [--modelo jogo|candidato] [--alvo-distancia D] [--alvo-raio R] [--json]
node Tools/Bancada/cli.mjs alcance [--modelo jogo|candidato] [--json]      # saida/alcance_golpes.json e .md (fora do git)
node Tools/Bancada/cli.mjs gravar-referencia --clipe C --direita D --esquerda E --nome N --origem "texto" [--modelo M] [--substituir]
```

O comando sai com **erro limpo** (código 1, sem medir) nestes casos:
- arma que não existe no catálogo, que não é de mão direita, ou sem modelo em aparencia.json (a página cairia na espada do arquivo);
- armas que não dão a postura do clipe;
- perfil que não está em `perfis/` (lista real: `--perfil constructor` e `--perfil regras_do_jogo` são recusados);
- distância ou raio do alvo ≤ 0 ou não numéricos.

`alcance` mede todos os golpes Attack… e Skill… do herói com a arma da postura (uma mão 903; Dual 903 + 903; 2H 904). Mede o alcance máximo da ponta, o alcance − acerto e a distância da parte que corta ao alvo no acerto, com o alvo a 2,0 e 2,4 m e raio 0,30 e 0,50.
- A tabela escreve do que depende:
  - o raio do monstro é proposta;
  - as armas 903 e 904;
  - o alvo tem altura 1,8, fica bem à frente, e o herói está de frente e parado;
  - parar a 2,0 m é o caso de quem persegue (AttackRange 2,4 − ChaseSlack 0,4).
- Também traz o resumo das duas leituras.

Testes: `node testes/validar_golpe.mjs` e `python -B testes/validar_medidas.py` (casos, gravação e rotas HTTP num servidor de teste na porta 8767 com pasta temporária).

## Rodada 8: efeitos no registro, captura, versões, estado e ciclo controlado

**Efeitos no mesmo registro.** Os diagnósticos do rastro e da rajada viram registros iguais aos do golpe (`pagina/efeitos_registro.js`, limites em `perfis/efeito_ataque_fisico.json`, formato `bancada-perfil-efeito`, versão 2; o campo `versoes` do próprio perfil diz o que mudou: na 2 nenhum limite mudou e nenhuma medida ganhou valor esperado; o registro passou a trazer a velocidade do golpe e a medida sem referência `rastro.no_jogo_hoje`).
- "Erro objetivo" só nos itens de contrato: âncora que não resolve, janela fora do clipe ou invertida, rajada que não dispara. Um perfil que pedir erro objetivo para outro item é rebaixado a aviso técnico (com nota).
- Limite cuja única fonte é "proposta da bancada" é aviso técnico, provisório.
- `window.bancada.medidas()` e `node Tools/Bancada/cli.mjs medir --composicao <nome> [--velocidade v] [--json]` devolvem golpe + efeitos numa lista, com uma contagem e o estado. Os avisos em texto na tela continuam os mesmos. No `--json`, `avisos` traz os textos amarelos e vermelhos e `notas` as informações do campo `no_jogo_hoje` vencido (ver "O rastro no jogo hoje").
- Cada registro de efeito declara `velocidade_do_golpe` (a velocidade em que foi medido; 1 no padrão) e, nas medidas de tempo, `tempo`: "tempo real na velocidade do golpe" (`rastro.sobra`, `rajada.sobra`, `rajada.atraso`) ou "tempo do clipe a 1×" (`rastro.ponta_lenta`, `alvo.atravessa_antes`, como as medidas do golpe). O resultado de `medidas()` e de `medir --json` traz `velocidade_do_golpe`; fora de 1× o texto do estado diz em que velocidade os efeitos foram medidos.

**Captura** (só quando chamada; nenhuma conta nova por quadro):
- `bancada.capturar({ quadro, vista, gravar, nome, diagnostico })` devolve o PNG do canvas 3D; com `gravar: true` o servidor grava `saida/capturas/<nome>.png` (se a escrita falhar, o temporário é apagado).
- `bancada.folhaDeQuadros({ vista, quadros?, largura, altura, gravar, nome, diagnostico })`: por padrão início, início da execução, acerto, fim da execução, pose segurada e fim. Rótulo de cada célula: `quadro 8 (33,3%) · acerto em 32,0%` (o quadro mais perto do acerto; o % do quadro não é o do acerto) e a fase na linha de baixo.
- Vista padrão da folha: **lado**. Com composição ativa e alvo na tela, "lado" enquadra herói + alvo + o caminho do rastro e da rajada; "frente" sobe a câmera 40° por cima do alvo (senão o alvo tapa o herói). "jogo" continua disponível (o herói fica com ~40 px). Vistas: atual, livre, jogo, perto, frente, lado, esq, dir, costas.
- Por padrão a captura esconde o medidor de ângulos e as linhas do golpe; `diagnostico: true` mantém.
- Depois de capturar, voltam a câmera, o quadro, o tocando/pausado e a densidade de pixels que havia antes (o valor guardado).
- **O que a captura NÃO prova:** a aparência final, que só se aprova no jogo (outra luz, outro desenho de partícula, a mistura de clipes do Godot, a câmera com o mapa atrás). É a vista 3D da bancada, com as contas da bancada.

**Versões.** Toda composição tem `revisao`. Gravar por cima, restaurar e apagar mandam o arquivo anterior para `composicoes/historico/<nome>/<n>.json` (formato `bancada-historico`, com data, motivo e a autorização, se houver). O número do arquivo é sempre a revisão de dentro.
- **O histórico fica fora do git: a volta só existe nesta máquina.** Apagar a pasta `historico/` apaga as versões antigas.
- Teto de 50 versões por composição: a mais velha sai. **Só a revisão aprovada mais nova é protegida**; uma aprovada mais velha pode sair pelo teto.
- **Registro de alterações em toda gravação que cria revisão** (`historico/<nome>/alteracoes.json`, formato `bancada-alteracoes`): quem grava (`composicoes.py`) calcula a diferença campo a campo contra a revisão anterior e anota a origem do pedido (pagina, ciclo, restaurar, apagar). O ciclo acrescenta rodada, correção e métrica-alvo antes → depois.
- Registro ilegível: não é regravado por cima; na gravação seguinte vai para `alteracoes.ilegivel-<data>.json` ao lado, com aviso. Ler o registro ilegível dá erro (não uma lista vazia calada).
- Origem `ajuste_do_ciclo` só vale se uma rodada registrada a sustenta (a desta gravação do ciclo, uma entrada do registro, ou o valor não mudou desde a revisão anterior). Senão a gravação a regrava como `manual`, com aviso; `ciclo` num valor de outra origem sai.
- Dois gravadores (servidor e `cli.mjs` são processos separados): a gravação usa a trava de arquivo `composicoes/.trava` (criação exclusiva; trava com mais de 30 s é de processo que morreu e é removida). O ciclo grava a composição e o registro numa chamada só e confere antes que ninguém gravou no meio (senão recusa: "meça e rode de novo").
- Linha de comando: `versoes --composicao N`, `diferenca --composicao N --de A [--para B]` (campo a campo), `restaurar --composicao N --revisao A [--motivo "…"]`. Restaurar vira uma revisão NOVA (igual à pedida).
- Rotas: `GET /composicao-versoes/<nome>`, `GET /composicao-versao/<nome>/<n>`, `GET /composicao-alteracoes/<nome>`, `POST /composicao-restaurar`, `POST /captura`.
- Página: `bancada.versoes(nome)`, `bancada.diferencaVersoes(nome, a, b?)`, `bancada.restaurarVersao(nome, n, { motivo })`.

**Estado derivado** (`bancada.estadoComposicao()`, e no `medir --composicao`): "medida", "passou nos testes técnicos", "aprovada pelo Diretor" ou "reprovada pelo Diretor". O texto diz quanto tem referência: `28 de 33 métricas com referência dentro (5 fora, 0 erro objetivo); 50 medidas sem referência; artístico (2) espera o Diretor (regras versão …)`. Aprovada só por veredito em `aprovacoes.json` (o botão Aprovar/Reprovar leva a composição gravada ativa, a revisão, o conteúdo, o resumo e a versão das regras; o servidor confere que o conteúdo é igual ao arquivo). Passar nos testes técnicos NUNCA é aprovação.

**Trava de aprovação.** Revisão aprovada: o ciclo, gravar por cima, restaurar e apagar recusam (HTTP 423) sem `autorizado_pelo_diretor`.
- **A trava é proteção contra acidente, NÃO controle de acesso.** `autorizado_pelo_diretor` aceita qualquer texto; o `POST /aprovar` vale de qualquer processo desta máquina; um veredito "reprovado" depois do "aprovado" destrava. Não há autenticação (de propósito: complexidade não validada).
- **Regra de uso:** o veredito é só do Diretor. Agente nunca chama `/aprovar` nem passa `autorizado_pelo_diretor` / `--autorizado-pelo-diretor` por conta própria.
- `aprovacoes.json` que existe e não se lê: toda gravação de composição, o ciclo, restaurar e o `POST /aprovar` recusam ("aprovacoes.json ilegivel: conserte antes de gravar"); o arquivo nunca é regravado a partir de uma lista vazia. Arquivo que não existe vale como "sem veredito".
- `--aprovacoes <arquivo>` (só para teste) só é aceito junto com `--pasta` FORA de `Tools/Bancada/composicoes`. Com a pasta real, as aprovações vêm sempre do `aprovacoes.json` real; fora disso o comando devolve `{ ok: false, erro }`.

**Ciclo controlado** (`pagina/ciclo.js`, tabela em `perfis/correcoes.json`):
- `node Tools/Bancada/cli.mjs ciclo --composicao N [--max 3] [--aplicar] [--json]` e `bancada.ciclo({ max })` (na página só ensaia). `--max`: inteiro decimal simples de 1 a 5.
- Correções conhecidas: (a) a janela do rastro vai para a execução da arma dele; (b) a rajada volta para o acerto; (c) a vida da partícula encurta até caber no clipe, com piso; (d) as quantidades descem na proporção até o teto da soma. Cada passo tem teto na tabela.
- Travas: 3 rodadas por padrão, teto absoluto 5 (a tabela não sobe isso, e um `teto_rodadas` que não é inteiro vira 5). Para se nada melhora ou nada fora tem correção.
- **A rodada só fica se a métrica-alvo melhorou E nenhuma outra métrica com referência piorou.** Piorar é: dentro → fora (ou sumiu); já fora e mais longe do esperado além da `folga_piora` da tabela (1% do excesso, mínimo 1e-6); ou aparecer nova já fora. Qualquer um desfaz a rodada INTEIRA, com o antes/depois de cada métrica que piorou, e o ciclo para. A métrica-alvo é casada pela chave exata (`rajada_dir` não é `rajada_dir_2`).
- Só muda valor de origem `proposta` ou `ajuste_do_ciclo`; nunca `manual`, `regra`, o acerto, perfis, regras, referências, nem composição aprovada.
- Ensaio não grava nada. `--aplicar` grava UMA revisão nova, o registro de alterações e diz como voltar (`restaurar … --revisao <anterior>`).
- O resultado nunca diz "aprovado": o artístico espera o Diretor.

**Monstros.** `alcance` também escreve `saida/alcance_monstros.json` (formato `bancada-monstros`, versão 1) e `.md`, com duas contagens separadas:
- golpes que encostam na **cápsula do clique** (Game.cs Looks × Scale; altura ≥ raio × 2,1);
- golpes que encostam no **corpo**: um cilindro tirado da malha (raio = percentil 90 da distância dos vértices ao eixo, com a mediana e o máximo ao lado; o máximo mistura asa, braço e arma; altura = a faixa real da malha; no voador o corpo sobe o voo).
- Distâncias (2,0 e 2,4 m do centro) e o fator 2,1 vêm de `perfis/regras_do_jogo.json` (bloco `alcance`, conferido contra o Game.cs pelo teste).
- Herói × cápsula: a saída diz o que foi lido (Game.tscn: o Player sem `collision_mask`, vale o padrão do Godot; Game.cs: ClickLayer = 4), sem afirmar mais que isso.
- Valor de Game.cs que não é literal, ou monstro sem Looks: erro alto ("não consegui ler X em Game.cs"), nunca uma cápsula padrão.
- Não conferido: a escala com que o Godot importa o .glb do monstro.

Testes: `node testes/validar_rodada8.mjs` e `python -B testes/validar_versoes.py` (rotas na 8767 com pastas temporárias; dois gravadores em processos separados).

## Contrato bancada × Godot (Entrega 4)

A bancada gera o **pedido** e os **números esperados**; o lado Godot (adaptador e roteiro de teste, de outro dono) lê a composição e o pedido, mede no jogo e escreve o **medido**; a bancada compara. Tudo fica em `Tools/Bancada/saida/godot/<nome>/` (fora do git). Comandos:

    node Tools/Bancada/cli.mjs godot-pedido --composicao AttackDual_903_903 [--quadros 0,6,8,9,14,24 | --quadros todos] [--json]
    node Tools/Bancada/cli.mjs comparar-godot Tools/Bancada/saida/godot/AttackDual_903_903 [--json]

**Desenho.** O Godot lê o JSON **da própria composição** (caminho absoluto no pedido; nada de cópia nem de arquivo derivado em `Client/`). As partículas no Godot são uma malha própria (MultiMesh) com a **mesma fórmula fechada e o mesmo mulberry32** do `rajada.js`, para comparar partícula a partícula. O rastro segue a **lei da bancada** (segmentos retos entre as amostras de `instantes()`), não a curva do `WeaponTrail` do jogo. Tudo a **1×**, sem mistura de clipes.

**Alternativa descartada para a E4: composição → CPUParticles3D** (a tabela da rodada 6, mais acima, fica só como registro). Por quê: (1) o sorteio do Godot é outro, a mesma semente não dá as mesmas partículas, só a mesma estatística, e não haveria como comparar partícula a partícula; (2) o CPUParticles3D simula passo a passo e não volta no tempo (não dá para pedir "o quadro 8" depois do 14); (3) o `Spread` talvez não dê um cone redondo em volta da direção ("não conferido no 4.7").

**Regras gerais do contrato**
- Os três arquivos têm `formato` e `versao` (inteiro). Versão desconhecida = erro, nunca "tentar ler".
- **Eixos da composição:** +X = frente do herói, +Y = cima, +Z = direita do herói (destro). Origem = o pé do herói (o ponto do chão sob a raiz do modelo), herói parado olhando para +X. O adaptador converte o mundo dele para estes eixos antes de escrever.
- **Unidade:** metro do jogo (o modelo do herói × 1,8, a `hero.Scale` do `Game.cs`). Exceção: `eixos` (espaço da arma, abaixo).
- **Tempo:** segundos do clipe a 1×. Quadro k ↔ `s = min(k / fps, duração)` (a conta de `contas.js`).
- Erro em qualquer lado: o arquivo (ou a saída `--json`) é `{ "formato": ..., "versao": ..., "ok": false, "erro": "texto" }`.
- Números em JSON com precisão completa (no Godot, `JSON.stringify(dados, "", false, true)`: o 4º argumento `full_precision`).
- Campo novo pode entrar sem mudar a versão; campo que muda de sentido ou de unidade muda a versão.

### pedido.json (a bancada escreve) — `formato: "bancada-pedido-godot"`, `versao: 1`

| Campo | Tipo e unidade | O que é |
|---|---|---|
| `ok` | `true` | |
| `composicao` | texto, caminho absoluto | o JSON da composição (ex. `<raiz do repositório>\Tools\Bancada\composicoes\AttackDual_903_903.json`) |
| `composicao_nome`, `composicao_revisao` | texto, inteiro | nome e revisão lidos do arquivo (campo a mais) |
| `composicao_sha256` | texto hex | o hash dos bytes do arquivo quando o pedido foi feito: o Godot confere que lê o mesmo arquivo (campo a mais) |
| `clipe` | texto | o clipe do modelo (`"AttackDual"`) |
| `nome_no_jogo` | texto | o nome do golpe no jogo (`"Attack"`), o que dá a regra do acerto |
| `armas` | `{ direita: int|null, esquerda: int|null }` | ids das armas (`903`, `903`) |
| `quadros` | lista de inteiros ≥ 0 | os quadros a medir (padrão `[0, 6, 8, 9, 14, 24]`) |
| `fps` | inteiro | `30` |
| `passo` | número, s do clipe | `1/120`: a grade das amostras do rastro |
| `camera.posicao`, `camera.alvo` | `[x, y, z]`, m do jogo, eixos da composição | onde a câmera está e para onde olha; o "cima" da câmera é +Y |
| `camera.fov_vertical_graus` | graus | campo de visão **vertical** (no Godot: `Camera3D.fov` com `keep_aspect = KEEP_HEIGHT`, o padrão) |
| `camera.largura`, `camera.altura` | px | `1600`, `900` (a imagem que o Godot grava) |
| `camera.como` | texto | de onde veio a câmera (a vista "lado" da bancada, `pagina/vista.js`) |
| `saida` | texto, caminho absoluto | a pasta onde o Godot escreve `medido.json` e as imagens |
| `esperado` | texto | `"esperado.json"` (na mesma pasta) |

### esperado.json (a bancada) e medido.json (o Godot) — o mesmo corpo

`esperado.json`: `formato: "bancada-esperado"`, `versao: 1`. `medido.json`: `formato: "godot-medido"`, `versao: 1`.

| Campo | Tipo e unidade | O que é |
|---|---|---|
| `ok` | `true` (ou o erro acima) | |
| `composicao`, `composicao_revisao`, `composicao_sha256` | texto, inteiro, texto hex | o que foi lido (o sha256 dos bytes do arquivo da composição). **O medido tem de trazer os três iguais aos do esperado, e `clipe.nome` igual**: senão o `comparar-godot` recusa com `{ok:false, erro}` dizendo o campo ("o medido é de outra geração: rode o Godot de novo") |
| `lados` | **só no esperado:** `{ ancoras: { id: "direita"|"esquerda"|null }, trilhas: { id: ... } }` | o braço que move cada âncora (arma/mão) e cada trilha (rastro: a âncora `ate`; rajada: o lado do disparo); serve para a sugestão apontar a chave retirada do braço certo (correção da E4) |
| `clipe.duracao_s` | s | a duração do clipe |
| `clipe.acerto_fracao` | fração 0–1 | o acerto **da composição** (o evento `acerto`, campo `em`) |
| `clipe.acerto_regra` | fração 0–1 | **só no medido:** o acerto que a regra do jogo dá ao `nome_no_jogo` (`AnimationRules.ImpactFraction`) |
| `eixos.direita`, `eixos.esquerda` | `{ base: [x,y,z], ponta: [x,y,z] }` ou `null` | a lâmina (`WeaponTrail.BladeAxis`) no **espaço da arma** (as unidades do .glb da arma, antes da mão e da escala do herói) |
| `sorteio_semente_1` | 8 números em [0, 1) | os 8 primeiros valores do mulberry32 com semente 1 (abaixo) |
| `fim_s` | s | **só no esperado:** o instante em que tudo já apagou (`max(duração, fim·duração + persistência, disparo + vida)` de todas as trilhas ligadas) |
| `quadros` | lista, uma entrada por quadro do pedido, na mesma ordem | |
| `quadros[].k` | inteiro | o quadro |
| `quadros[].s` | s | `min(k/fps, duração)` |
| `quadros[].ancoras` | `{ id: [x,y,z] | null }` | cada âncora da composição, m do jogo, eixos da composição; `null` = não resolve |
| `quadros[].tela` | `{ id: [px, py] | null }` | a mesma âncora projetada pela `camera` do pedido: px da esquerda, py de cima, na imagem de `largura × altura`; `null` = atrás da câmera |
| `quadros[].fitas` | `{ id: [ { s, base: [x,y,z], ponta: [x,y,z], alfa } ] }` ou `{ id: { erro } }` | cada trilha de rastro ligada: as amostras da fita no instante s, em ordem de s; lista vazia = nada na tela; `{ erro }` = âncora que não resolve |
| `quadros[].rajadas` | `{ id: { disparo_s, p: [x,y,z], dir: [x,y,z], vivas, particulas: [[x, y, z, tam]] } }` ou `{ id: { erro } }` | cada rajada ligada |
| `quadros[].claroes` | `{ id: { disparo_s, p: [x,y,z], aceso, energia } }` ou `{ id: { erro } }` | **só quando a composição tem clarão** (F2-E2): ver "Clarão no contrato bancada × Godot" |
| `quadros[].imagem` | texto ou `null` | a imagem do quadro (PNG, nome dentro da pasta de saída). `null` no esperado: as imagens da bancada ficam em `bancada_q<k>.png` |
| `nos_de_efeito_no_fim` | inteiro | nós de efeito que o adaptador criou e que ainda existem depois de `fim_s` (+ 0,1 s). Esperado: `0` |

**As contas (as mesmas da bancada; o Godot repete):**
- **Âncora** (`ancoras.js posicao`): osso = a posição da junta no mundo do esqueleto (+ deslocamento girado com o osso); mão = o osso `RightHand`/`LeftHand`; arma = `mão × pegada × (base + (ponta − base) · f)` com `f` = 0 (base), 1 (ponta) ou a fração; alvo = o ponto do boneco (`alvo.js`: base 0, centro 0,5, peito 0,72, cabeça 0,92 da altura, em `[distância, y, lateral]`); mundo = a posição dada. Tudo × 1,8 para m do jogo.
- **Fita** (`rastro.js`): `instantes(t)`: `a = max(t − persistência, início·duração)`, `b = min(t, fim·duração)`; se `b ≤ a` nada; senão `a`, os `k·passo` com `a + 1e−9 < k·passo < b − 1e−9`, e `b`. Em cada instante `u`: base = âncora `de`, ponta = âncora `ate`; `vida = clamp(1 − (t − u)/persistência, 0, 1)`, `alfa = vida²` (o alfa da ponta; a base com 25% é aparência, fora do contrato). Entre amostras, **segmento reto**.
- **Disparo** (`rajada.js disparo`): `disparo_s` = `acerto·duração + atraso_s` (ou `em·duração`). Contato: o ponto do cilindro do alvo mais perto do trecho da lâmina de `desde` à ponta, no disparo; `dir` = a normal para fora do alvo (padrão `normal_do_alvo`), ou `para_cima` = `[0,1,0]`, ou o vetor normalizado.
- **mulberry32** (`rajada.js sorteio`, inteiros de 32 bits sem sinal): `a = semente`; a cada chamada `a = (a + 0x6D2B79F5) mod 2³²; t = a; t = imul(t ^ (t >>> 15), t | 1); t ^= t + imul(t ^ (t >>> 7), t | 61); devolve ((t ^ (t >>> 14)) >>> 0) / 2³²` (`imul` = os 32 bits de baixo do produto).
- **Nascimento** (`nascimentos`), 4 sorteios por partícula nesta ordem: `c = 1 − r₁·(1 − cos abertura)`, `φ = 2π·r₂`, `v = vmin + (vmax − vmin)·r₃`, `tam = tmin + (tmax − tmin)·r₄`. Base do cone: `ref = [0,1,0]` se `|dir.y| < 0,9`, senão `[1,0,0]`; `u = normalizar(dir × ref)`, `w = dir × u`; `d = dir·c + (u·cos φ + w·sin φ)·√(1 − c²)`.
- **Partícula no instante s** (`particulas`): `idade = s − disparo_s`; viva se `0 ≤ idade ≤ vida`; `p = ponto + d·v·idade − ½·gravidade·idade²·Y`; `tam` (m, diâmetro) `= tam₀ · (1 + (tamanho_fim − 1)·idade/vida)`. A lista vem na ordem de nascimento (índice i = a i-ésima partícula); `vivas` = o tamanho da lista.
- **Projeção na tela:** câmera perspectiva em `posicao` olhando para `alvo` com "cima" +Y; `frente = normalizar(alvo − posicao)`, `direita = normalizar(frente × Y)`, `cima = direita × frente`; para um ponto q: `x = (q − posicao)·direita`, `y = ...·cima`, `z = ...·frente`; atrás se `z ≤ 0`; `px = (x/(z·tg(fov/2)·aspecto)·0,5 + 0,5)·largura`, `py = (−y/(z·tg(fov/2))·0,5 + 0,5)·altura`, `aspecto = largura/altura` (o mesmo do `Camera3D.unproject_position`).

**Precisão do lado Godot:** o Godot devolve as fitas e as partículas **lidas do que foi desenhado** (os vértices da malha e as transformações do MultiMesh), em **float32**: a diferença esperada contra a bancada (double) é da ordem de 1e−7 m, muito abaixo das tolerâncias.

### chaves.json (o Godot, opcional) — `formato: "godot-chaves-do-clipe"`, `versao: 1`

As chaves do clipe **como o Godot o importou**, gravadas pelo roteiro `Tools/Efeitos/chaves_do_clipe.gd` (do lado Godot; a bancada só lê):

    godot --headless --path <projeto> --script Tools/Efeitos/chaves_do_clipe.gd -- <clipe> <saida.json> [res://modelo.glb]

Para a comparação, a saída vai para a pasta do pedido com o nome `chaves.json`. Campos: `ok`; `modelo` (`res://…glb`, padrão o `hero_knight.glb`); `clipe`; `duracao_s` e `passo_s` (s); `versao_godot`; `trilhas: [{ caminho ("<nó>/Skeleton3D:<osso>", ex. `DK2Skeleton/Skeleton3D:mixamorig_RightShoulder`), tipo (1 posição, 2 rotação, 3 escala), interpolacao, comprimida, chaves (inteiro), tempos_s ([s]) }]`. No erro, `{ok:false, erro}`.

O `comparar-godot` compara trilha a trilha com as chaves do mesmo clipe no .glb (pelo carregador da bancada, `godot.mjs trilhasDoGlb`). **Nome do osso** (uma função só, `pagina/chaves_godot.js nomeNoGodot`): o Godot troca ":" por "_" (`mixamorig:RightShoulder` ↔ `mixamorig_RightShoulder`); o osso de um caminho é o que vem depois do último ":". Uma chave do .glb "falta" se nenhum tempo do Godot está a menos de 0,1 ms dela; o quadro é `round(s × 30)`. Saem: `godot.chaves_retiradas` (total), `godot.chaves_do_osso` (um por trilha com falta, com os quadros) e a medida `godot.trilhas_ausentes` (trilhas do .glb que o Godot não tem). O registro diz o fato; a causa provável fica na sugestão, marcada "Dedução". Em todo registro **fora** de âncora, tela, fita ou rajada, a sugestão acrescenta a chave retirada mais perto no tempo (o instante da amostra, do disparo ou do quadro) entre os ossos da cadeia da arma daquele lado (ombro, braço, antebraço, mão). Sem `chaves.json` na pasta: um registro "não comparado: chaves do clipe importado". `chaves.json` ruim (formato, versão, outro clipe, outro modelo): erro limpo.

### Efeito das chaves retiradas em todos os clipes do herói (`chaves-heroi`)

    node Tools/Bancada/cli.mjs chaves-heroi Tools/Bancada/saida/godot/chaves_heroi [--validacao <pasta>] [--json]

Lê `_lista.json` (`formato: "godot-chaves-lista"`, `versao: 1`: `{ ok, modelo, versao_godot, clipes: [nomes] }`) e um `<clipe>.json` por clipe (`godot-chaves-do-clipe` v1 **com `valores`** por trilha: uma por chave, rotação `[x, y, z, w]`, posição e escala `[x, y, z]`), gravados por `Tools/Efeitos/chaves_do_clipe.gd` no modo `-- "*" <pasta>`. Confere tudo antes de medir (arquivo faltando, formato, versão, trilha sem `valores`, clipe que não existe no .glb: erro limpo, nada gravado). Conta em `pagina/efeito_chaves.js` (pura). Grava na mesma pasta:

- `efeito.json` — `formato: "bancada-efeito-chaves"`, `versao: 1`: `{ ok, modelo, versao_godot, data, confiavel (a validação passou), validacao, valores, resumo, suposicoes, clipes: [...] }`. Por clipe: `chaves { total_glb, total_godot, retiradas, trilhas_afetadas, por_trilha: [{ osso, canal, quadros }], trilhas_ausentes }`; `valores` (item b); `pontos { nome: { max_m, s, quadro, max_quadros_m, quadro_max_quadros, acima_s } }` (o afastamento total); `maior`; `acima_1cm_s` (tempo em que algum ponto passa de 1 cm); `so_chaves` (só o que as chaves retiradas mudam); `so_interpolacao` (só o jeito de interpolar); `registros` (classe "medida", estado "sem referência": não há valor esperado com fonte). Distâncias em **m do jogo**, tempos em s do clipe.
- `efeito.md` — uma tabela por clipe do maior afastamento para o menor, o resumo (quantos clipes passam de 1, 3 e 5 cm; os cinco piores; o total de chaves retiradas). Sem nota agregada e sem julgamento: é do Diretor.

**As medidas.** (a) chaves do .glb × do Godot por trilha (`chaves_godot.js compararChaves`). (b) valores das chaves que ficaram × .glb no mesmo tempo: ângulo `2·acos(|q·q'|)` (q e −q dão 0; as de sinal trocado são contadas à parte) e distância das posições em mm. (c) pontos-chave — punhos (`RightHand`/`LeftHand`), pés (`RightFoot`/`LeftFoot`), cabeça (`Head`), quadril (`Hips`) e, nos golpes, a ponta da lâmina com a arma padrão da postura (903; Dual 903 + 903; 2H 904, as do `alcance`) — na grade de 1/120 s: o movimento "como o Godot toca" (só as chaves que ele guardou) × o do .glb pela conta da bancada. **Afastamento total** = tocador reconstruído × bancada; **só das chaves** = tocador reconstruído × o mesmo tocador com todas as chaves do .glb; **só da interpolação** = tocador com todas as chaves × bancada (desde a correção de fidelidade as duas usam a mesma lei, e esta coluna dá 0: fica como conferência). (d) validação contra a execução real da E4 (`--validacao`, padrão `saida/godot/AttackDual_903_903`): nos instantes das amostras da fita, o afastamento reconstruído das duas espadas tem de bater com o medido no Godot em até 2 mm e no mesmo quadro; senão `confiavel: false` e o `efeito.md` abre com "NÃO validada".

**Suposições:** (1) o tocador do Godot interpola entre as chaves **dele** pela mesma lei da bancada (ver "Lei de interpolação": slerp na rotação, linear na posição e na escala; interpolação 0 = a chave anterior; a chave da ponta fora do intervalo) — sugerido pela execução real da E4 (a reconstrução reproduz os 6,33 cm e os 1,10 mm medidos, a menos de 0,001 mm), não lido no código do Godot; (2) trilha que o Godot não tem = a pose de descanso do osso (o TRS do nó no .glb); (3) os valores do Godot são os da importação do **jogo** (a pasta `.godot/imported` da cópia de teste é uma junção para a do jogo); o cache de importação do jogo em si não foi lido; (4) "tempo acima de 1 cm" é contado na grade (resolução 8,3 ms) e 1 cm é o limiar pedido, não um limite de qualidade.

**Contagens** (`comparar-godot` e `chaves-heroi`), sempre separadas, só nas trilhas que existem nos dois: quantas chaves do .glb existem no Godot (e quantas faltam), e quantas o Godot tem ao todo (e quantas em instantes onde o .glb não tem chave: com o otimizador desligado o Godot grava todos os quadros).

**Chaves "a mais"** (`valoresAMais`, por clipe em `a_mais`, total em `resumo.a_mais`): o valor que o Godot gravou num instante sem chave no .glb × o .glb naquele instante pela lei de interpolação; maior diferença de ângulo (°) e de posição (mm). Separadas em `entre_chaves` (dentro do intervalo das chaves do .glb: testam a interpolação) e `na_ponta` (fora dele, como numa trilha de uma chave só: testam só "segura a chave da ponta").

**Validação: o quadro e o medido.** A validação compara valores (tolerância 2 mm) e o quadro onde fica o máximo; o quadro **só conta quando o máximo passa da própria tolerância** (`godot.mjs julgarValidacao`): abaixo dela os dois lados já batem em valor e o quadro de um afastamento ~0 é arbitrário (o texto diz "quadro não comparado"). O texto e `validacao.medido` dizem contra qual medido comparou (arquivo, sha256, data do arquivo, versão do Godot). O padrão é `saida/godot/AttackDual_903_903`, que tem o medido mais novo: para validar uma leitura antiga, passe `--validacao <pasta com o esperado e o medido daquela execução>`.

### comparacao.json / .md / .html (a bancada) — `formato: "bancada-comparacao-godot"`, `versao: 1`

As tolerâncias ficam em `perfis/tolerancias_godot.json` (`formato: "bancada-tolerancias-godot"`, `versao: 1`), **todas com origem "proposta"**. Uma linha por métrica e por id (âncora, trilha, rajada, lado), com o pior quadro como evidência, no registro da bancada: `{ metrica, nome, valor, unidade, esperado, tolerancia, classe, gravidade, estado (dentro|fora|sem valor), evidencia, sugestao, origem }`. Igualdades exatas do contrato (quadro faltando, número de amostras, partículas vivas, sorteio, nós no fim) são **erro objetivo**; distâncias contra uma tolerância proposta são **aviso técnico**. A aparência (luz, mistura, brilho, tamanho na tela) entra como **um** registro "avaliação artística", sem número, só o Diretor. Sem nota agregada.

| Métrica | Conta | Tolerância proposta |
|---|---|---|
| `godot.duracao` | \|duração medida − esperada\| | ≤ 1 ms |
| `godot.acerto_composicao` | \|acerto lido − acerto da composição\| × duração | ≤ 1 ms |
| `godot.acerto_regra` | \|acerto da regra do jogo − acerto da composição\| × duração | ≤ 1 ms |
| `godot.sorteio` | os 8 valores × 2³², inteiros iguais | igual bit a bit |
| `godot.eixo_lamina` | maior distância da base e da ponta (espaço da arma) | ≤ 1 mm |
| `godot.ancora` | distância por âncora, pior quadro | ≤ 5 mm |
| `godot.fita_amostras` | número de amostras por quadro | igual |
| `godot.fita_ponto` | maior distância de base e ponta entre amostras de mesmo índice | ≤ 1 cm |
| `godot.fita_s` | \|s medido − s esperado\| por amostra | ≤ 0,5 ms (campo a mais) |
| `godot.fita_alfa` | \|alfa medido − alfa esperado\| | ≤ 0,001 |
| `godot.rajada_instante` | \|disparo medido − esperado\| | ≤ 0,5 ms |
| `godot.rajada_ponto` | distância do ponto de disparo | ≤ 1 cm |
| `godot.rajada_direcao` | ângulo entre as direções | ≤ 1° |
| `godot.particulas_vivas` | vivas por quadro | igual |
| `godot.particula_posicao` | distância da partícula i − (1 cm + o erro do ponto de disparo naquele quadro) | ≤ 0 (isto é, ≤ 1 cm + erro do ponto) |
| `godot.particula_tamanho` | \|tam medido − esperado\| | ≤ 1 mm (campo a mais) |
| `godot.tela` | distância em px por âncora | ≤ 2 px |
| `godot.nos_no_fim` | nós de efeito depois de `fim_s` | = 0 |
| `godot.chaves_retiradas` | chaves do .glb que faltam no Godot, nas trilhas que existem nos dois (com `chaves.json`) | = 0 (aviso técnico) |
| `godot.chaves_do_osso` | o mesmo por trilha de osso, com os quadros | = 0 (aviso técnico) |
| `godot.trilhas_ausentes` | trilhas do .glb sem trilha no Godot | medida, sem referência |
| `artistico.godot` | só o olho do Diretor | — |

**Não comparado** (estado próprio, contado à parte como "n não comparada(s)", nunca dentro): trilha de rastro ou rajada com `{erro}` **nos dois lados** (o registro traz o erro de cada lado) e as chaves do clipe sem `chaves.json`. Erro só de um lado continua "fora". Com falta no medido (null, NaN, campo ausente), a evidência é a **primeira falta** (quadro, amostra, campo) e o maior valor dos outros vai em `pior_dos_outros`. Quadro com `k` que não é inteiro conta como faltando, com o `k` na evidência.

**Tempo real × tempo do clipe (corrigido na F2-E0):** `persistencia` (rastro) e `vida` (rajada) são **segundos de tempo real**, e a bancada agora as conta assim na velocidade do golpe escolhida (`pagina/tempo.js`; ver "Velocidade do golpe"). O pedido ao Godot continua sendo gerado **a 1×** (aí tempo real = tempo do clipe) e o `esperado.json` declara isso no campo novo `velocidade_do_golpe: 1` (campo a mais, o contrato segue na versão 1). A E4 compara só a 1×: a comparação bancada × Godot com o golpe acelerado ainda não existe.

**A folha da bancada com a câmera do pedido:** `bancada.capturar({ quadro, vista: camera_do_pedido, largura: 1600, altura: 900, gravar: true, nome: "bancada_q8", pasta: "godot/AttackDual_903_903", pontos: { id: [x,y,z] } })` grava em `saida/godot/<composição>/` e devolve `tela` (os pontos projetados pela câmera real do three.js); `folhaDeQuadros` aceita a mesma `vista`, `pasta` e até 1600 px por quadro. Na E4 os px da página e os do `esperado.json` bateram com diferença máxima de 2·10⁻¹³ px nos 6 quadros.

**Unidades da cena da página:** o mundo do three.js está em **m do jogo**: o herói fica num grupo com escala 1,8 (`heroi.scale = ESCALA`) dentro do grupo `giro` (giro de −90° em Y no começo, mais o botão "Girar herói 45°"); os efeitos e o boneco ficam dentro do herói, em espaço do modelo, e saem em m do jogo pela escala do pai. A câmera da página está no mundo (m do jogo, girado pelo `giro`); a câmera do pedido = a mesma vista desfeito o giro, nos eixos da composição. `pagina/vista.js` faz a conta da vista "lado" já nos eixos da composição; a página só aplica o giro.

## Lei de interpolação (uma só)

Declarada num lugar só, `pagina/glb.js` (`slerp`, `valorNaTrilha`), e usada por todos: `Skeleton.sample` / `sampleTRS` (medidas, golpe, esperado, efeito, contas), a reconstrução do tocador do Godot (`efeito_chaves.js`) e a **página**, que põe a pose nos ossos do three.js por `poseNosOssos` (o `AnimationMixer` do three não é usado). Como a especificação do glTF (LINEAR) e o Godot:

- rotação por **slerp** pelo caminho curto (q e −q são a mesma rotação: com produto escalar negativo, a segunda chave troca de sinal); perto de paralelos (cos > 0,9999999) cai no lerp normalizado, com erro abaixo de 1e-9;
- posição e escala lineares; STEP (glTF) ou interpolação 0 (Godot) = a chave anterior;
- fora do intervalo das chaves, a chave da ponta.

Até a correção de fidelidade (2026-12-10) a conta do Node fazia **lerp normalizado** na rotação (como `glb.py`) e a tela fazia slerp pelo three.js. Nos quadros inteiros (k/30 s, onde estão as chaves) nada muda; entre eles mudou até 0,66 cm numa junta e 3,06 cm na ponta da lâmina (SkillSpin2H). Antes e depois em `VALIDACAO.md`. Os scripts da equipe (`glb.py`) continuam com o lerp normalizado: o `validar.mjs` só compara quadros inteiros, onde os dois dão o mesmo número.

## Velocidade do golpe: tempo real × tempo do clipe (F2-E0)

O jogo toca o golpe mais depressa ou mais devagar conforme a velocidade de ataque (`AnimationRules.ActionSpeed`, de `MinActionSpeed` 0,85 a `MaxActionSpeed` 1,8; no cliente é o `SpeedScale` do tocador). A **velocidade do golpe** `v` é esse fator: em 1 s de tempo real passam `v` segundos do clipe (`s_real = s_clipe ÷ v`). Ela é uma **entrada das contas** dos efeitos (`pagina/tempo.js`), com padrão 1, que dá exatamente os números de antes.

| O que a composição dá | Unidade | No tempo do clipe | No tempo real |
|---|---|---|---|
| janela do rastro, acerto, "em" da rajada | fração do clipe | não muda | ÷ v |
| `atraso_s` da rajada | s do clipe a 1× | não muda | ÷ v |
| `persistencia` do rastro | s de tempo real | × v | não muda |
| `vida` das partículas | s de tempo real | × v | não muda |

As contas (t e s em segundos do clipe, T = duração):

- **Fita:** começo = `max(t − persistencia × v, inicio × T)`, fim = `min(t, fim × T)`; vida de cada amostra = `1 − (t − s) ÷ (persistencia × v)`; opacidade = vida². A 1,8× a fita de 0,14 s cobre 0,252 s do clipe; a 0,85×, 0,119 s.
- **Partículas:** nascem no disparo (`acerto × T + atraso_s`, no tempo do clipe: não depende de v) e a idade é tempo real: `idade = (t − disparo) ÷ v`; vivem enquanto `0 ≤ idade ≤ vida`, ou seja, morrem em `disparo + vida × v` no tempo do clipe. Posição, cor, opacidade e tamanho são função dessa idade (as partículas voam em tempo real: m/s e m/s²).
- **Medidas em tempo real** (declaradas assim no registro): `rastro.sobra = fim × T ÷ v + persistencia − T ÷ v`; `rajada.sobra = disparo ÷ v + vida − T ÷ v`; `rajada.atraso = |disparo − acerto × T| ÷ v`. No AttackDual, a 1,8× as partículas passam 0,048 s do fim do clipe; a 1× cabem.
- **Ficam no tempo do clipe a 1×** (os limiares foram definidos a 1×): `rastro.ponta_lenta`, `alvo.atravessa_antes` e todas as medidas do golpe.

**Onde escolher:** na tela, o campo "Velocidade do golpe" do painel de efeitos (com atalhos para a menor e a maior do jogo, lidas de `AnimationRules.cs` pelo servidor: nada é escrito à mão); no console, `bancada.velocidadeDoGolpe(1.8)`; na linha de comando, `node Tools/Bancada/cli.mjs medir --composicao <nome> --velocidade 1.8`. Qualquer número maior que 0 é aceito; fora da faixa do jogo a bancada mede e **avisa** (não recusa). A velocidade não é gravada na composição: é condição de medida, e cada medida declara a que usou.

**O que não muda:** a reprodução da bancada anda no tempo do clipe (com a lente de 0,25× a 1×); o pedido ao Godot é sempre a 1×; o ciclo controlado (`ciclo`, na página e na linha de comando) e o `exportar` medem sempre a 1×; o efeito das chaves (`chaves-heroi`) mede o clipe a 1× e declara `velocidade_do_golpe: 1`.

Teste: `node testes/validar_f2e0.mjs` (a conta escrita no teste; a 1× idêntico; 1,8× e 0,85×).

## Rastro no jogo: criar e exportar composições (2026-12-10)

O jogo amostra a lâmina ao vivo com o `WeaponTrail` que já existe; a composição só dá os **parâmetros** do rastro. O leitor do jogo (do vfx-specialist) lê `res://Assets/Efeitos/Composicoes/<clipe real>.json`, um arquivo por clipe, no formato `bancada-composicao` v1.1 como está, pelo mesmo `EffectComposition.Parse`.

```
node Tools/Bancada/cli.mjs criar-composicao --clipe Attack2H --direita 904 [--esquerda 903] [--pasta <dir>] [--json]
node Tools/Bancada/cli.mjs exportar --composicao Attack2H_904 [--substituir] [--destino <pasta>] [--json]
```

- **criar-composicao** (`exportar.mjs criar`): a composição padrão do golpe (`composicao.js composicaoPadrao`: âncoras da lâmina, um rastro por mão que tem arma) com a janela pela regra abaixo, **sem rajada e sem alvo** (o contrato não pede, o jogo ignora). Tudo `proposta`; o acerto é `regra`. Grava pelo `composicoes.py gravar_revisao` (origem do pedido `cli`, linha "(criada)" no registro de alterações). Nunca por cima.
- **exportar** (`exportar.mjs exportar`): mede a composição como o `medir --composicao` e **recusa se houver erro objetivo** pelo contrato de `perfis/efeito_ataque_fisico.json` (âncoras que não resolvem, janela fora do clipe ou invertida, rajada que não dispara). Grava `Client/Assets/Efeitos/Composicoes/<clipe>.json` (o caminho está só em `carregar.mjs COMPOSICOES_DO_JOGO`); arquivo que existe só com `--substituir`. O arquivo é a composição como está mais o campo `origem_bancada` (`composicao`, `revisao`, `sha256` do arquivo de origem, `exportado_em`, `contagem`), que o `Parse` não lê (ele só busca campos pelo nome: campo desconhecido não quebra, conferido no código). `--destino` serve só aos testes.

**A regra da janela** (a mesma conta para todos os golpes; a mesma da correção `janela_na_execucao` do ciclo): para cada lâmina com rastro, a janela é o trecho de **execução daquela arma** medido no golpe (`golpe.js` fases, `porArma[lado]`): a velocidade da ponta ≥ alfa × o pico, no trecho que contém o acerto; alfa do perfil de movimento do clipe ou o padrão (0,25). Em fração do clipe, arredondada a 0,001. Nenhum número a olho: mudou a animação, recrie e a janela acompanha.

**O que o jogo usa da composição:** de cada trilha `rastro` ligada, `de`/`ate` (as âncoras: fração da base na lâmina, ponta), `inicio`/`fim` (fração do clipe), `persistencia` (s de tempo real), `cor`, `opacidade`, `forca`. **O que ele ignora** para o rastro: rajadas, alvo, eventos (o acerto do jogo vem do servidor, `AnimationRules.ImpactFractionOf`), notas, `origem` dos valores, `unidades`, `origem_bancada`.

**Diferença conhecida:** a bancada desenha a fita por retas na grade de 1/120 s do clipe; o jogo amostra por quadro da tela e alisa a curva. A persistência é tempo real nos dois: com o golpe acelerado (`ActionSpeed` de 0,85× a 1,8×) a janela encolhe junto com o clipe e a persistência não, e a bancada mostra isso quando a "Velocidade do golpe" é a do jogo (a 1,8× a fita de 0,14 s cobre 0,252 s do clipe). A tela da bancada continua andando no tempo do clipe: ela mostra a fita certa em cada instante do clipe, não a duração real na tela.

### O rastro no jogo hoje (calculado)

O campo `no_jogo_hoje` de cada rastro foi gravado junto com a composição e ninguém o regrava sozinho. O que vale é o **estado calculado** (`pagina/composicao.js rastroNoJogoHoje`), feito com o que o servidor da bancada lê do código do jogo por expressão regular (`servir.py rastro_no_jogo`, no índice como `rastro_no_jogo`):

- **habilidade** (`Game.Skills.cs StartSkillTrail`): o nome no jogo começa com "Skill" e não é "SkillDefense" → liga, só na mão direita;
- **ataque normal** (`Game.Skills.cs StartAttackTrails`): o nome no jogo é "Attack" ou "Attack2" **e** existe, na pasta de `AttackTrailTable.Folder` (`Client/Assets/Efeitos/Composicoes`), um arquivo cujo `clipe` é o clipe real, com um rastro ligado que vai até a ponta da arma daquela mão → liga;
- qualquer outro caso → não liga. Condição que o servidor não achou no `.cs` → "não calculado" (a tela diz isso e mostra o campo do arquivo, sem adivinhar).

A tela (painel de efeitos e rótulo da trilha) mostra o calculado com o motivo. O campo do arquivo diferente do calculado é um **campo de registro vencido, não uma medida do efeito**: no registro, `rastro.no_jogo_hoje` sai como **medida sem referência** (valor 1 = diverge, 0 = bate, com o campo, o calculado e o arquivo exportado na evidência); o perfil não lhe dá valor esperado, então ele não conta como "dentro" nem "fora", não muda o estado derivado ("passou nos testes técnicos" continua valendo) e não impede exportar. A divergência aparece como informação: uma linha no painel de efeitos com a cor das linhas sem aviso (não amarela), a linha "nota:" do `medir --composicao` e o campo `notas` do `--json`. Hoje as seis composições gravadas dizem `false` (são de antes do rastro do ataque normal) e o cálculo diz `true` (as seis têm arquivo exportado): a nota aparece em todas e some quando a composição for regravada com o campo certo, o que só acontece numa gravação autorizada.

O cálculo **não vê**: a chave que desliga o rastro do ataque (`MU_RASTRO_ATAQUE=0` ou `--sem-rastro-ataque`), arco ou besta na mão, o modelo do herói, se a arma está visível, e as outras recusas do leitor do jogo (`AttackTrailTable.Convert`: "de" fora da lâmina, deslocamento, janela vazia). A persistência fora da faixa do formato (mais de 0 e até 2 s) o jogo recusa pela mesma regra que a bancada já aplica ao gravar. As rajadas ficam de fora: o jogo não lê rajada de composição.

## Formato 1.2: rastro de habilidade e bloco clarão (F2-E1 e F2-E2)

**O que é.** Duas entregas de FERRAMENTA: a composição passa a saber descrever o rastro que o jogo liga nas habilidades (E1) e a luz de um clarão (E2). Nada muda no jogo e nada aqui é arte aprovada: o adaptador novo do cliente não é chamado pelo jogo, e o que o Diretor decidir sobre o Dark Knight (pouquíssimo efeito, a própria arma é o efeito) vem depois, golpe por golpe.

**Versão.** A `versao_menor` do arquivo passa a 2 **só quando ele usa algo novo** (um dos campos ou o bloco abaixo). Arquivo 1.0 ou 1.1 aberto e regravado continua 1.0 ou 1.1, byte a byte. As seis composições gravadas e as seis exportadas não foram tocadas. Leitor antigo (bancada 1.1, `composicoes.py` 1.1, `EffectComposition.Parse` do jogo): campo novo é conservado ou ignorado, bloco `clarao` é conservado e não desenhado; nenhum deles lança erro. Nenhum campo que já existia mudou de tipo ou de sentido.

**Atenção, leitor novo do jogo:** o `EffectComposition.Parse` desta entrega já entende o clarão, `saturar`, `miolo` e `habilidade`, e um deles **mal escrito** torna a composição inteira inválida (como já acontecia com a rajada): o jogo avisa no registro e o clipe fica sem rastro. Pela bancada isso não chega lá (os validadores em JS e em Python recusam antes; conferido com 23 casos de borda pela revisão independente); só um arquivo editado à mão. Se o que o jogo não desenha deve ou não derrubar o que ele desenha fica para a entrega que ligar esses blocos no jogo.

### Campos novos do rastro e da raiz (F2-E1)

| Campo | Onde | Tipo | Faixa de formato | Sem o campo |
|---|---|---|---|---|
| `saturar` | trilha `rastro` | `{ valor: true/false, origem }` | `true` ou `false` | `false` (o rastro do ataque de hoje) |
| `miolo` | trilha `rastro` | `{ valor: número, origem }` | 0 a 2 (o `hint_range` de `core_white` no shader `vfx_brilho`) | 0,3 |
| `habilidade` | raiz | inteiro | 1 a 999999 | ausente = golpe sem habilidade |

- `saturar: true` = o jogo passa a cor pelo `WeaponTrail.Vivid` antes de desenhar: mesma matiz, saturação `min(1, s × 1,6 + 0,1)`, mesmo valor, mesmo alfa. A `cor` do arquivo continua sendo a cor **da habilidade** (sem saturar); quem desenha é que satura. A conta está em `pagina/cores.js corViva` (ver abaixo).
- `miolo` = quanto a fita vai para o branco (o `core_white` do material do rastro). No shader do jogo (`vfx_brilho`) a mistura é `min(1, (1 − |UV.x·2 − 1|) × miolo × 0,5)`, e a fita do `WeaponTrail` tem UV.x = 0 no lado do cabo e 0,5 no lado da ponta: o branco é 0 na base da fita e `miolo × 0,5` na ponta, em linha reta entre os dois. A bancada desenha assim (`pagina/cores.js corDaFita`: 15% de branco na ponta com 0,3; 2,5% com 0,05); o brilho somado e o brilho de tela são do jogo e só se veem lá.
- `habilidade` = o id da habilidade que a composição descreve (901…). É só registro: diz de que linha da tabela do jogo saíram a cor e o "saturar".
- **Regra "rastro saturado"** (só no padrão, `criar-composicao --habilidade`): `saturar: true`, `miolo: 0,05`, `forca: 1,0`, os três com origem "regra". Vale para as habilidades de `StrikeStyleOf` (901 a 905 e 910) e para o Golpe Mortal (908), como `Game.Skills.cs StartSkillTrail` faz. As outras: `false`, 0,3 e 1,6.
- O que continua sendo regra do jogo e **não** virou campo: a mão (só a direita), o corte da fita na troca de clipe e a borda (`edge_soft` 1).
- **Cor em 8 bits.** O arquivo guarda a cor como `"#rrggbb"`; o jogo guarda em fração (por exemplo 0,72). A cor "regra" do arquivo é a do jogo arredondada para 1/255 (diferença de até 0,002 por canal).

### Bloco `clarao` (F2-E2)

Só a **luz** (um `OmniLight3D` no jogo: cor, alcance, energia no tempo, sem sombra). A esfera que brilha do "halo" é peça (o bloco `peca` do formato 1.3) e o brilho de tela é opção de gráficos, fora do formato. No jogo a luz só existe nas qualidades Alto e Ultra.

| Campo | Tipo | Unidade | Faixa de formato | Sem o campo |
|---|---|---|---|---|
| `id`, `bloco: "clarao"`, `ligado`, `no_jogo_hoje`, `nota` | os de toda trilha | — | os de sempre | `nota` é opcional |
| `quando` | `{ evento, atraso_s }` ou `{ em }` (a forma da rajada) | `atraso_s`: s do clipe a 1× (anda com o golpe); `em`: fração do clipe | −2 a 2; −1 a 2 | obrigatório |
| `onde` | `{ ancora: id }` | — | âncora que existe | obrigatório |
| `onde.seguir` | `{ valor: true/false, origem }` | — | só `false` funciona | `false` |
| `cor` | `{ valor: "#rrggbb", origem }` | — | — | obrigatório |
| `alcance` | `{ valor, origem }` | m do jogo | mais de 0 e até 20 | obrigatório |
| `energia` | `{ valor: CURVA, origem }` | energia da luz (`light_energy`) | cada valor de 0 a 16 | obrigatório |

As faixas acima são **faixas de formato** (o que o arquivo aceita), não limites de qualidade.

**A CURVA** (a mesma forma vai servir à peça da E3): `{ "tempo": "real_s", "chaves": [[t, v], [t, v, "sai_cubica"], …] }`
- `t`: segundos de **tempo real** desde o disparo, de 0 a 5, estritamente crescente; de 1 a 32 chaves. `v`: o valor naquele instante.
- terceiro elemento, opcional: a forma do trecho que **começa** naquela chave: `"linear"` (padrão) ou `"sai_cubica"` (sai depressa e chega devagar: `1 − (1 − x)³`).
- `tempo` ausente = `"real_s"`.

**Formas reservadas do clarão** (o arquivo aceita, conserva ao regravar, **não desenha** a trilha e avisa "forma reservada: conservada no arquivo e ainda não desenhada"): `onde.seguir: true` (a luz seguir a âncora), `onde: { contato }` (o ponto de contato da lâmina), `tempo: "fracao_clipe"` na curva. O campo `repetir` da curva do clarão continua desconhecido (conservado, com aviso); o laço, o relógio `fracao_clipe` e a âncora `heroi` existem na peça (formato 1.3). Forma de trecho com outro nome também é conservada e não desenhada.

**As contas** (`pagina/curvas.js` e `pagina/clarao.js`, sem tela; o adaptador em C# repete em `CompositionMath.cs`), com `v` = a velocidade do golpe:
1. `curva(chaves, u)`: `u ≤ t₀` dá `v₀`; `u ≥ tₙ` dá `vₙ`; senão o trecho `i` com `tᵢ ≤ u < tᵢ₊₁`, `x = (u − tᵢ) ÷ (tᵢ₊₁ − tᵢ)`, `f = x` (linear) ou `f = 1 − (1 − x)·(1 − x)·(1 − x)` (o produto nessa ordem, sem potência) e o resultado `vᵢ + (vᵢ₊₁ − vᵢ)·f`;
2. disparo (s do clipe): `acerto × duração + atraso_s`, ou `em × duração` (a regra da rajada);
3. idade (s de tempo real): `(t − disparo) ÷ v`;
4. aceso: `0 ≤ idade ≤ t da última chave`; energia: `curva(chaves, idade)` quando aceso, 0 quando não;
5. fim (s do clipe): `disparo + t da última chave × v`.

O ponto da luz é a âncora **no instante do disparo** e fica parado no mundo (não segue o herói), como a rajada.

### `corViva` (`pagina/cores.js`)

`corViva(r, g, b) → [r, g, b]`, canais de 0 a 1; o alfa não entra (passa sem mudar):
- ida para HSV: `max`, `min`, `d = max − min`; `h = 0` se `d = 0`; senão `(g − b) ÷ d` se o máximo é o vermelho, `2 + (b − r) ÷ d` se é o verde, `4 + (r − g) ÷ d` se é o azul (no empate vale essa ordem); `h ÷ 6`; se ficou negativo, soma 1. `s = 0` se `max = 0`, senão `d ÷ max`. `v = max`;
- ajuste: `s' = min(1, s × 1,6 + 0,1)`;
- volta: se `s' = 0`, o cinza `(v, v, v)`; senão `h6 = (h × 6) mod 6`, `i = parte inteira de h6`, `f = h6 − i`, `p = v(1 − s')`, `q = v(1 − s'·f)`, `t = v(1 − s'(1 − f))` e, conforme `i` de 0 a 5: `(v, t, p)`, `(q, v, p)`, `(p, v, t)`, `(p, q, v)`, `(t, p, v)`, `(v, p, q)`.

**No desenho da bancada** (`corDaFita`): com `saturar` a cor passa pelo `corViva`; depois é multiplicada por `forca ÷ 1,6` (1,6 = a força do rastro do ataque, que a bancada sempre desenhou como a cor cheia) e presa em 1; a ponta leva o branco do `miolo`. Isto é só desenho: nenhuma medida usa a cor.

**A confirmar na rodada do Godot:** esta conta foi escrita a partir da descrição do `Color.ToHsv` / `Color.FromHsv` do Godot, não copiada do código dele. A referência é o `WeaponTrail.Vivid` do jogo; os casos do grupo `cor_viva` do `esperado.json` do adaptador estão prontos para essa conferência (até 1e-6, porque o Godot calcula em 32 bits).

### `criar-composicao --habilidade` (F2-E1)

```
node Tools/Bancada/cli.mjs criar-composicao --habilidade 902 --direita 903 [--pasta <dir>] [--json]
```

Grava a composição padrão **da habilidade**: o clipe que o jogo toca nela (na postura da arma), um rastro só (a mão direita, como `StartSkillTrail`), sem alvo e sem rajada, raiz com `habilidade` e `versao_menor: 2`, todo valor com origem "regra". Com `--json` devolve também a composição gravada (`composicao`). Nunca grava por cima (como o `--clipe`). **O `exportar` sem `--habilidade` recusa composição de habilidade** (campo `habilidade` na raiz): da pasta dos rastros o jogo só lê o rastro do ataque normal (`AttackTrailTable`), então um `SkillThrust.json` lá não mudaria nada e passaria a constar entre os exportados. O efeito composto de uma habilidade tem a pasta dele e vai para lá com `exportar --habilidade` (F2-E5, ver "Formato 1.4 e F2-E5"). Numa composição de ataque com clarão, rajada, alvo ou `saturar`/`miolo`, o `exportar` grava e **diz o que o jogo de hoje ignora** (`o_jogo_ignora`, os mesmos itens que o `AttackTrailTable` anota em `LeftOut`).

| Valor | De onde vem |
|---|---|
| clipe | `AnimationRules.SkillClip(id)`, trocado pelo da postura da arma (`aparencia.json` "posturas", como o `PostureClip` do jogo) |
| janela (início, fim) | `TrailFor`: os "tempos" de `aparencia.json` do clipe tocado, quando há; senão `TrailWindow` do nome sem postura |
| cor e opacidade | `Game.Skills.cs SkillTrailColor(id)`: a cor da habilidade (R, G, B arredondados para 1/255) e o alfa dela; sem cor própria, a padrão (0,8; 0,9; 1 com alfa 0,85) |
| `saturar`, `miolo`, `forca` | a regra "rastro saturado" acima (lista de `StrikeStyleOf` mais a 908; números de `WeaponTrail.Follow`) |
| persistência e início na lâmina | 0,14 s e 0,35 (os padrões de `WeaponTrail.Follow`) |

Tudo isso é **lido dos `.cs` do jogo** por `servir.py habilidades()` e vai no índice em `habilidades`: `{ nomes, clipes, rastro: { padrao, cores, saturadas, saturado, comum, viva }, origem, nao_lido }`. Se alguma leitura não achar o trecho, o nome dela entra em `nao_lido` e `composicao.js habilidadeDe` **lança** em vez de inventar número (teste: `validar_f2e1e2.mjs` parte B, que confere também dois golpes com uma leitura própria do `.cs`).

Recusa com erro claro: habilidade sem clipe próprio (toca o ataque comum: use `--clipe`), `SkillDefense` (o jogo não liga rastro), sem arma na mão direita, `--clipe` diferente do clipe da habilidade.

Exemplos de hoje: `--habilidade 902 --direita 903` → `SkillThrust_903`, janela 0,18 a 0,40, cor `#73bfff`, opacidade 1, `saturar: true`, `miolo: 0,05`, `forca: 1,0`; `--habilidade 906 --direita 903` → `SkillSpin_903`, janela 0,15 a 0,72, cor `#4099ff`, opacidade 1, `saturar: false`, `miolo: 0,3`, `forca: 1,6`.

### Na página (F2-E1 e F2-E2)

- **Rastro:** caixa "saturar" e campo "miolo" no painel de cada rastro. Mexer cria o campo no arquivo (origem "manual") e o arquivo passa a 1.2; "voltar para a regra" tira os dois quando a composição não tem `habilidade`, e devolve os valores da habilidade quando tem.
- **"+ clarão":** cria um clarão no acerto, no peito do alvo (se a composição não tem alvo nem âncora do peito, cria os dois), com a luz que os golpes de alvo do jogo já usam (`Vfx.Flash`: cor do rastro, alcance 3 m, energia 1,6 caindo a 0 em 0,2 s), tudo "proposta" e `no_jogo_hoje: false`.
- **Campos do clarão:** ligado, evento ou "solto" com a fração, atraso, âncora, cor, alcance e a curva de energia em texto: `t v [forma]` separados por ponto e vírgula, por exemplo `0 1,6; 0,2 0` ou `0 2 sai_cubica; 0,45 0`. Texto que não fecha é recusado com o motivo e o valor anterior fica.
- **Marcador na cena:** uma esfera translúcida no ponto do disparo, com o raio = `alcance`, a cor do clarão e a opacidade `min(0,5; energia × 0,12)`, visível só enquanto aceso. É um **marcador** de onde, quando e quanto: a bancada não ilumina a cena, e como a luz clareia o chão e o herói só se vê no jogo.
- **Linha do tempo:** uma linha por clarão, do disparo ao fim (`disparo + t da última chave × velocidade do golpe`).
- `window.bancada.estado()` traz `claroes: [{ id, ligado, erro, disparo_s, ponto, alcance, aceso, energia }]` do quadro na tela.
- Clarão com forma reservada aparece na lista com o aviso e não é desenhado nem medido.

### Registros do clarão (`medir --composicao`, perfil `efeito_ataque_fisico`)

| Métrica | Conta | Classe | Referência |
|---|---|---|---|
| `clarao.dispara` | 1 se o evento não existe, a âncora não existe ou não resolve, a âncora é do alvo e o alvo está desligado, ou o instante cai fora do clipe | erro objetivo (contrato) | 0 |
| `clarao.atraso` | `|disparo − acerto| ÷ v`, em ms de tempo real | aviso técnico, provisório | até 50 ms (proposta: o mesmo `LIMITES_EFEITO.atraso_max` da rajada) |
| `clarao.sobra` | `disparo ÷ v + t da última chave − duração ÷ v`, em s reais (0 se cabe) | aviso técnico, provisório | 0 (proposta) |
| `clarao.apaga_de_repente` | o valor da última chave da curva | aviso técnico, provisório | 0 (proposta) |
| `clarao.energia_max` | a maior chave da curva | medida | sem referência |
| `clarao.duracao_s` | `t` da última chave (s reais) | medida | sem referência |

Nenhum destes números diz se o clarão está bonito: isso é avaliação do Diretor. As três propostas são tolerâncias configuráveis no perfil, não limites universais; `clarao.energia_max` e `clarao.duracao_s` ficam sem referência até haver uma decisão. O perfil **continua na versão 2** (o acréscimo está escrito em `acrescimos`): nenhum limite que já existia mudou e composição sem clarão dá os mesmos registros, byte a byte.

### Clarão no contrato bancada × Godot

- **Pedido:** não muda (`formato` e `versao` iguais).
- **Esperado e medido:** quando a composição tem clarão ligado e conhecido, cada quadro ganha `claroes: { id: { disparo_s, p: [x, y, z], aceso, energia } }` (ou `{ id: { erro } }`), entre `rajadas` e `imagem`. `disparo_s` em s do clipe; `p` em m do jogo, a âncora no disparo, igual em todos os quadros; `aceso` booleano; `energia` = a curva na idade real, 0 quando apagado. Composição sem clarão não tem a chave (o esperado das seis de hoje não muda).
- `fim_s` passa a contar a luz (`disparo + t da última chave × v`), e a luz conta em `nos_de_efeito_no_fim`.
- **Comparação** (`perfis/tolerancias_godot.json`, todas "proposta"): `godot.clarao_instante` 0,0005 s, `godot.clarao_ponto` 0,01 m e `godot.clarao_energia` 0,00001 (avisos técnicos); `godot.clarao_aceso` tem de ser igual (erro objetivo). Medido sem `claroes`, ou sem um dos campos, conta como falta, não passa.
- **A luz de fato:** além da conta (`energia` e `p`, em double), o medido traz em cada clarão `luz: { energia, p, alcance, cor }` com o que o `OmniLight3D` tem naquele quadro (float32), ou `null` sem luz. Com `luz` no quadro, `godot.clarao_energia` e `godot.clarao_ponto` valem a **pior** das duas diferenças (conta e luz). Rodada com luz (`claroes_com_luz: true` na raiz do medido) e clarão que devia estar aceso sem `luz`: conta como falta. Rodada sem luz (gráficos no Baixo ou no Médio): só a conta é comparada. A tolerância da energia é 1e-5 porque o float32 dá passos de até 1,9e-6 na maior energia do formato (16).
- **Ressalva de ponto flutuante:** no instante exato do fim (`t = fim_s`), com velocidade do golpe diferente de 1×, `(t − disparo) ÷ v` pode passar um fio de `t da última chave` e o clarão sair apagado (na varredura da revisão, 596 de 2 000 casos); a bancada e o C# fazem as mesmas operações e dão o mesmo veredito. O ponto exato do fim só é garantido a 1×.
- **Contas puras no adaptador:** `Tools/Efeitos/TesteComposicao/esperado.json` ganhou os grupos `curvas`, `clarao` e `cor_viva` (listas de `{ entrada, saida }`) e `contrato_f2_e1_e2`; os grupos que já existiam não mudaram.

Teste: `node testes/validar_f2e1e2.mjs` (123 conferências: contas à mão, tabela lida do jogo, formato, `criar-composicao --habilidade`, registros, esperado, comparação com a luz de fato, e o `exportar` diante de habilidade e do que o jogo ignora).

**Limites do texto dos avisos do clarão:** `LIMITES_EFEITO.atraso_max`, `clarao_sobra_max` e `clarao_fim_max` (`pagina/rastro.js`), cada um amarrado ao número do perfil pelo `validar_f2e0.mjs` (parte C). São propostas configuráveis, como os demais.

## Formato 1.3: bloco `peca` (F2-E3)

**O que é.** Uma entrega de FERRAMENTA: a composição passa a saber descrever uma **peça**, isto é, uma malha que gira sobre si, orbita um centro, muda de escala e apaga por curvas. A fonte da malha é uma entrada do **catálogo** (as que o `Vfx.cs` do jogo já fabrica) ou a **cópia da arma equipada** (direita ou esquerda). Nada muda no jogo, nada aqui é arte aprovada e nenhum efeito de habilidade foi criado: cada golpe do Dark Knight vem depois, um por um, com a referência do Diretor. O contrato de trabalho é `Documentation/Reports/2026-12-10_bancada_expansao/CONTRATO_F2_E3.md`.

**Versão.** A `versao_menor` passa a 3 **só quando o arquivo usa** um bloco `peca`, uma âncora `heroi`, o campo `repetir` numa curva ou o relógio `fracao_clipe` (no `tempo` de uma peça ou de uma curva). Arquivo que não usa nada disso continua na versão que tinha, byte a byte. **Teto de trilhas: 16** (era 8), na página e no servidor. No clarão nada mudou: `repetir` na curva dele continua campo desconhecido (conservado, com aviso; não muda nada porque a luz acaba na última chave) e `fracao_clipe` continua reservado.

### O bloco `peca`

Uma trilha com `bloco: "peca"`. Todo valor é `{ valor, origem }`; os campos de curva guardam em `valor` uma CURVA do formato 1.2 com mais um campo, `repetir`. As faixas são **faixas de formato** (o que o arquivo aceita), não limites de qualidade.

| Campo | Tipo | Unidade | Faixa de formato | Sem o campo |
|---|---|---|---|---|
| `id`, `bloco: "peca"`, `ligado`, `no_jogo_hoje`, `nota` | os de toda trilha | — | os de sempre | `nota` é opcional |
| `fonte` | `{ catalogo: nome, parametros? }` ou `{ arma: "direita" \| "esquerda", pivo? }` | — | nome de `perfis/catalogo_pecas.json`; lado conhecido | obrigatório |
| `fonte.parametros` | `{ nome: { valor, origem } }` (só com `catalogo`) | a de cada parâmetro da entrada | a da entrada (mais de 0 e até o teto dela) | o validador aceita; **ao normalizar e ao gravar a bancada escreve todos**, o que falta com o padrão da entrada e origem "proposta" |
| `fonte.pivo` | `{ valor, origem }` (só com `arma`) | fração da lâmina | 0 (base) a 1 (ponta) | 0 |
| `quando` | `{ evento, atraso_s }` ou `{ em }` (a forma do clarão) | como no clarão | −2 a 2; −1 a 2 | obrigatório |
| `duracao` | `{ valor, origem }` | no relógio da peça | `real_s`: mais de 0 e até 10; `fracao_clipe`: mais de 0 e até 2 | obrigatório |
| `tempo` | `"real_s"` ou `"fracao_clipe"` (texto direto, na raiz da peça) | — | — | `"real_s"` |
| `onde` | `{ ancora: id, seguir? }` | — | âncora que existe | obrigatório |
| `onde.seguir` | `{ valor: true/false, origem }` | — | — | `false`: centro preso no instante do disparo |
| `raio`, `altura` | `{ valor: CURVA, origem }` | m do jogo | −10 a 10 | 0 |
| `angulo` | `{ valor: CURVA, origem }` | graus em volta do eixo vertical do herói; 0 = frente (+X); positivo vai para a direita (+Z) | −36000 a 36000 | 0 |
| `base` | `{ valor: [rx, ry, rz], origem }` | graus, ordem **YXZ** | cada um de −360 a 360 | `[0, 0, 0]` |
| `eixo_do_giro` | `{ valor: "x" \| "y" \| "z", origem }` | eixo da peça, depois da `base` | — | `"y"` |
| `giro` | `{ valor: CURVA, origem }` | graus | −36000 a 36000 | 0 |
| `escala` | `{ valor: CURVA, origem }` | fator (1 = o tamanho do catálogo, ou o da arma na mão) | 0 a 10 | 1 |
| `opacidade` | `{ valor: CURVA, origem }` | 0 a 1 | 0 a 1 | 1 |
| `material` | `{ valor: "brilho" \| "brilho_frente" \| "sombra" \| "proprio", origem }` | — | `proprio` só com `arma`; no catálogo, um dos `materiais` da entrada | o validador aceita; **ao normalizar e ao gravar a bancada escreve sempre**: no catálogo o `material_padrao` da entrada, na arma `proprio`, origem "proposta" |
| `material_parametros` | `{ borda?, miolo?, ponta? }`, cada um `{ valor, origem }` (formato 1.4, F2-E5) | 0 a 1 | na `sombra` só `borda`; **não pode existir** com `proprio` | os padrões do material: 0,6; 0,6; 0 (na `sombra`, borda 0,5). Ver "Formato 1.4 e F2-E5" |
| `cor` | `{ valor: GRADIENTE, origem }` | — | **não pode existir** com `proprio` | `#ffffff` |
| `forca` | `{ valor: CURVA, origem }` | brilho (multiplica a cor) | 0 a 4; **não pode existir** com `proprio` | 1 |
| `revelar` | `{ valor: CURVA, origem }` | o `reveal` do shader de brilho (2 = inteira) | 0 a 2 | 2 |
| `esconder_original` | `{ valor: true/false, origem }` | — | **reservado** | — |

**A CURVA da peça:** `{ "tempo"?: relógio, "chaves": [[t, v], [t, v, "sai_cubica"], …], "repetir"?: true/false }`. De 1 a 32 chaves, `t` estritamente crescente, de 0 a 5 no relógio `real_s` e de 0 a 2 no `fracao_clipe`. **O GRADIENTE** tem a mesma forma, com a cor no lugar do número: `chaves: [[t, "#rrggbb", forma?], …]`.

**O arquivo é completo sozinho.** O jogo **não lê** `perfis/catalogo_pecas.json`. Por isso `normalizar` (página e servidor, `completarPeca` / `completar_peca`, o mesmo texto nos dois) e `gravar_revisao` (mesmo chamado direto) escrevem **sempre**, na peça do catálogo, `fonte.parametros` com **todos** os parâmetros da entrada, na ordem dos argumentos da fábrica, e `material`; na cópia da arma, `material: "proprio"`. O que o arquivo já diz fica como está; o que falta entra com o padrão do catálogo e origem "proposta". O validador continua aceitando o arquivo sem eles (a normalização completa). Do lado do jogo, o adaptador **recusa, com o motivo e sem lançar exceção**, a peça de catálogo que chegar sem parâmetros ou sem material: ele não tem de onde tirar o padrão. **Nenhum padrão do catálogo é arte aprovada**: é só o valor que vale quando ninguém escolheu outro. Peça de nome fora do catálogo (conservada) fica como veio: não há entrada de onde completar.

**A peça tem um relógio só.** O `tempo` da peça vale para a `duracao` e para o `t` das chaves de todas as curvas dela. O `tempo` de uma curva ou do gradiente, quando escrito, tem de ser igual ao da peça: diferente é **erro de formato**.
- `"real_s"`: segundos de tempo real desde o disparo, como o clarão; não escala com a velocidade do golpe.
- `"fracao_clipe"`: fração do clipe **desde o disparo**; anda com o golpe (no tempo real dura `duração do clipe ÷ v`). É a arma que gira presa ao movimento do corpo.

**`repetir: true`** = laço: depois da última chave a curva recomeça; o período é `t da última − t da primeira` e tem de ser maior que 0 (pelo menos duas chaves). Antes da primeira chave não há laço para trás.

**Âncora nova** `{ id, tipo: "heroi", deslocamento? }`: a origem do espaço da composição, isto é, o **chão sob a raiz do herói, altura 0**, com os eixos do herói. Não depende de osso, não balança. O `deslocamento` é `[x, y, z]` em m do jogo (até 5), nos eixos do herói. As âncoras dos outros tipos dão só o **ponto**: a orientação da peça usa sempre os eixos do herói, nunca o giro do osso.

**O que é conservado, não desenhado, com aviso** (a peça fica no arquivo e não entra no desenho; no registro conta como `peca.aparece`): nome fora do catálogo, lado da arma, relógio, eixo do giro ou material de nome desconhecido, forma de trecho desconhecida numa curva, forma desconhecida de `fonte`, `quando` ou `onde`, e `esconder_original: true` (reservado: tirar a arma da mão enquanto a cópia gira é decisão do Diretor, na hora do golpe). `esconder_original: false` não muda nada. `revelar` com material `proprio` é conservado e avisado: o material da arma não tem esse parâmetro.

**Erros de formato** (o arquivo é recusado): `fonte` com `catalogo` e `arma` juntos; `pivo` com `catalogo`; `parametros` com `arma`; parâmetro fora da faixa da entrada; `duracao` fora da faixa do relógio; curva com relógio diferente do da peça; `t` fora da faixa do relógio ou fora de ordem; `repetir` que não é `true`/`false`, ou `true` com uma chave só; `material: "proprio"` numa peça do catálogo; material que a entrada do catálogo não permite; `cor` ou `forca` com material `proprio`; mais de 16 trilhas.

### As contas (`pagina/peca.js` e `pagina/curvas.js`; o adaptador repete em `CompositionMath.cs`)

Com `v` = a velocidade do golpe e `T` = a duração do clipe a 1×:

1. **Disparo** (s do clipe): a regra do clarão, `acerto × T + atraso_s`, ou `em × T`.
2. **Tempo da peça:** `u = (t − disparo) ÷ v` (`real_s`) ou `u = (t − disparo) ÷ T` (`fracao_clipe`). **Viva** se `0 ≤ u ≤ duracao`. **Fim** (s do clipe): `disparo + duracao × v` (`real_s`) ou `disparo + duracao × T` (`fracao_clipe`).
3. **Laço** (curva com `repetir`; `P = tₙ − t₀`): se `u > tₙ`, `k = floor((u − t₀) ÷ P)` e `u' = u − k·P`; senão `u' = u`. Depois vale a `curva(chaves, u')` do formato 1.2.
4. **Gradiente:** a mesma curva em cada canal (r, g, b de 0 a 1, lidos do `#rrggbb` como `byte ÷ 255`), com as mesmas chaves, formas e laço.
5. **Rotações** (radianos = graus × π ÷ 180; matrizes em linhas): `Ry(a) = [[c,0,s],[0,1,0],[−s,0,c]]`, `Rx(a) = [[1,0,0],[0,c,−s],[0,s,c]]`, `Rz(a) = [[c,−s,0],[s,c,0],[0,0,1]]`; `R_base = Ry(ry)·Rx(rx)·Rz(rz)`; `R_giro` = a rotação de `giro(u)` em volta do `eixo_do_giro`.
6. **Órbita:** `θ = angulo(u)`, `r = raio(u)`, `h = altura(u)`; `p = [r·cos θ, h, r·sin θ]`; `R_o = Ry(−θ)` (leva o +X da peça para a direção radial). Com raio 0 o ângulo é o rumo da peça.
7. **Transformação** de um ponto `q` da malha, em m do jogo nos eixos da composição, com `s = escala(u)` e `A` = o ponto da âncora (no instante `t` com `seguir`; no instante do disparo sem):
   - catálogo: `M·q = A + p + R_o·R_base·R_giro·(s·q)`;
   - arma: `M·q = A + p + R_o·R_base·R_giro·(s·k·Pc·(q − pivô))`.
8. **Quadro canônico da arma** `Pc`: leva o eixo da lâmina (o de `WeaponTrail.BladeAxis` e de `ancoras.js eixoDaLamina`) para o +Y da peça, conservando a mão direita. Lâmina em Y: identidade. Em X: `Pc·q = [q_z, q_x, q_y]`. Em Z: `Pc·q = [q_y, q_z, q_x]`. Com a ponta no sentido negativo do eixo, depois da permutação vem um giro de 180° em volta de X' (`[x, −y, −z]`). `pivô = base + (ponta − base) × pivo`, no espaço da malha da arma. `k` = o tamanho da arma no mundo do herói: a média dos comprimentos das 3 colunas de `mão × pegada`, em m do jogo por unidade da malha (inclui o 1,8 do herói e a pegada).

Na bancada o herói não sai do lugar: o espaço da composição é o da tela. No jogo o adaptador leva tudo para o mundo com o espaço do herói do instante (`seguir`) ou congelado no disparo.

### Catálogo de peças (`perfis/catalogo_pecas.json`)

`formato: "bancada-catalogo-pecas"`, `versao: 1`. Uma fonte só: o servidor (`composicoes.py`), a página e o Node (`pagina/catalogo.js`) e o roteiro do Godot leem o mesmo arquivo. Cada entrada de `pecas`: `nome`, `vfx` (a fábrica em `Vfx.cs`), `assinatura`, `parametros` **na ordem dos argumentos da fábrica** (`nome` no arquivo da composição, `vfx` = o nome do argumento, `unidade`, `maior_que`, `ate`, `padrao`, `de_onde`), `eixos` (como a malha nasce), `esfera_nominal`, `material_padrao` e `materiais`.

| Nome | Fábrica em `Vfx.cs` | Parâmetros (padrão) | Como nasce |
|---|---|---|---|
| `esfera` | `Sphere(radius)` | `raio` (0,25) | centrada na origem |
| `anel` | `Ring(radius, width)` | `raio` (0,5), `largura` (0,14) | deitado no plano XZ, centrado |
| `faixa` | `Band(radius, height, degrees)` | `raio` (0,95), `altura` (0,2), `graus` (200) | em pé, de y = 0 a y = altura; do ângulo 0 (+X) até `graus` para +Z |
| `arco` | `Arc(radius, width, degrees)` | `raio` (1), `largura` (0,1), `graus` (120) | deitado no XZ; do ângulo 0 (+X) até `graus` para +Z |
| `meia_lua` | `Crescent(radius, width, degrees)` | `raio` (1), `largura` (0,3), `graus` (120) | deitada no XZ; o fio no raio, a largura para dentro |
| `lanca` | `Lance(length, width)` | `comprimento` (1,6), `largura` (0,09) | ao longo de +X, da cauda (x = 0) à ponta |
| `lamina` | `Blade(length, width)` | `comprimento` (1), `largura` (0,6) | deitada no XZ, do cabo (x = 0) à ponta |
| `risco_chao` | `GroundStreak(length, width)` | `comprimento` (1,6), `largura` (0,2) | deitado no XZ, de x = 0 a x = comprimento |

As fábricas do `Vfx.cs` **não têm padrão para as medidas** (só para `segments`, que não é parâmetro da peça). O padrão de cada parâmetro é o de uma chamada literal que existe no jogo quando há uma (o campo `de_onde` diz qual) e proposta da bancada quando não há; nenhum é arte aprovada. Materiais: `brilho` = `Vfx.Glow()`, `brilho_frente` = `Vfx.Glow(onTop: true)`, `sombra` = `Vfx.Dark`. Hélice, catavento, estrela, pedra, chama, fenda e as primitivas antigas ficam de fora.

**Como cada lado desenha.** A bancada desenha um **substituto** com as medidas nominais (`pagina/vfx_pecas.js`): ela não afirma que é a malha do jogo. A cópia da arma é outro `clone()` do objeto da arma já montada. O Godot usa a fábrica do `Vfx.cs` e, na cópia, o mesmo recurso de malha da arma.

### Na página (F2-E3)

- **"+ peça"** (ao lado de "+ clarão"): uma lista com a cópia de cada arma montada e as 8 entradas do catálogo. Cria a âncora `heroi` se a composição ainda não tem. A peça nasce **neutra**: no acerto, parada 0,8 m à frente do herói e a 1,0 m de altura, 0,3 s de tempo real, sem órbita nem giro, tudo "proposta" e `no_jogo_hoje: false` (`composicao.js pecaPadrao`). Não é o efeito de habilidade nenhuma.
- **Painel da peça:** ligado, relógio, duração, evento ou "solto" com a fração, atraso, âncora, "seguir", o pivô (cópia da arma) ou os parâmetros da entrada (catálogo), `base` (`rx ry rz`), eixo do giro, material e as nove curvas (raio, altura, ângulo, giro, escala, opacidade, cor, força, revelar), cada uma com a caixa "repetir". A curva é texto, como a do clarão: `t v [forma]` separados por ponto e vírgula (`0 0; 0,3 360`); a cor é `t #rrggbb [forma]`. Campo de curva vazio tira a curva do arquivo (vale o "sem o campo" da tabela). Trocar o relógio troca o da peça e o das curvas que o escrevem. Texto que não fecha, ou valor que o validador recusa, não muda nada e o motivo aparece.
- **Linha do tempo:** uma barra por peça, do disparo ao fim (`fim` da conta 2, na velocidade do golpe da tela).
- **Desenho** (`pagina/vfx_pecas.js`): a peça do catálogo é um **substituto** com as mesmas divisões e medidas da fábrica do `Vfx.cs` (triângulos soltos, alfa por vértice), com a cor = gradiente × força e a opacidade da curva; `revelar` corta por vértice. É uma aproximação: os shaders do jogo (borda macia, miolo, frente do `reveal`) **não** são imitados. A cópia da arma é um `clone` do objeto da arma já montada, com os materiais clonados para receber a opacidade. A matriz do nó é a da conta 7 dividida por 1,8 (m do jogo → espaço do modelo).
- `window.bancada.estado()` traz `pecas: [{ id, ligado, fonte, parametros, disparo_s, fim_s, erro, material, escala_da_arma, visivel, u, origem, colunas, opacidade, tint, revelar, ponta, pivo, desenhada }]` do quadro na tela.
- Peça conservada (ver "O que é conservado") aparece na lista com o aviso e não é desenhada.

### Registros da peça (`medir --composicao`, perfil `efeito_ataque_fisico`)

Por peça ligada. A grade é a de sempre (1/120 s do clipe), só nos instantes em que a peça está viva.

| Métrica | Conta | Classe | Referência |
|---|---|---|---|
| `peca.aparece` | 1 se a fonte não resolve (nome fora do catálogo, mão sem arma), a âncora não resolve, o disparo cai fora do clipe, ou a peça é das conservadas | erro objetivo (contrato) | 0 |
| `peca.sobra` | `fim − T`, em s do clipe na velocidade do contexto (0 se cabe); `fim` da conta 2 | aviso técnico, provisório | 0 (proposta: `LIMITES_EFEITO.peca_sobra_max`) |
| `peca.atravessa_heroi` | **aproximada:** fração da vida em que a lâmina da cópia (trecho da base à ponta) ou a esfera nominal da peça do catálogo entra no cilindro do herói (raio 0,30 m, altura 1,8 m, eixo na origem da composição) | aviso técnico, provisório | 0 (proposta: `peca_atravessa_max`); o cilindro é número do código (`heroi_raio`, `heroi_altura`), também proposta |
| `peca.salto_no_laco` | quantas curvas com `repetir` terminam num valor diferente do primeiro (nos ângulos: diferença que não é múltipla de 360; na cor: qualquer canal) | aviso técnico, provisório | 0 (proposta: `peca_salto_max`) |
| `peca.velocidade_ponta_max` | maior `|Δ ponto| ÷ (Δt do clipe ÷ v)` entre amostras vizinhas, em m/s reais; o ponto é a ponta da lâmina na cópia e o pivô na peça do catálogo | medida | sem referência |
| `peca.voltas` | o ângulo da órbita desenrolado na grade (cada diferença levada para −180 a 180), do início ao fim, ÷ 360 | medida | sem referência |
| `peca.giro_voltas` | o mesmo com o giro | medida | sem referência |
| `peca.passa_na_camera` | **aproximada:** fração da vida em que a esfera nominal corta o trecho câmera do jogo → peito do herói (`CAMERA_DO_JOGO` = o `CameraOffset` do `Game.cs` nos eixos da composição; peito a 0,72 × 1,8 m) | medida | sem referência |
| `peca.escala_arma` | `k` (só na cópia da arma); a evidência traz as 3 colunas e a diferença entre a maior e a menor | medida | sem referência |

Os três limites e o cilindro do herói estão em `LIMITES_EFEITO` (`pagina/rastro.js`), cada um com o par no perfil, amarrados um ao outro pelo `validar_f2e0.mjs` parte C. **O que se configura no perfil é a tolerância** (`esperado.max` de cada métrica: é ela que decide dentro ou fora no registro). **O cilindro do herói é do código:** a conta usa `LIMITES_EFEITO.heroi_raio` e `heroi_altura`; `metricas['peca.atravessa_heroi'].parametros` só espelha esses dois números para o teste amarrar, e mudar `parametros` no perfil **não muda a medida**. O texto dos avisos da página usa `LIMITES_EFEITO`. São **propostas**, não limites universais. O perfil continua na versão 2 (o acréscimo está em `acrescimos`): composição sem peça dá os mesmos registros, byte a byte. A **esfera nominal** de cada entrada (centro e raio que contêm a malha com as medidas dadas, vezes a escala) está no catálogo e em `peca.js esferaNominal`; é folgada por construção (na `lamina` o vértice mais distante fica a 85% do raio; nas outras, a 98% ou mais) e é **cheia**: cobre o miolo vazio. Por isso `atravessa_heroi` e `passa_na_camera` de peça do catálogo são medidas **aproximadas** que erram para mais, nunca para menos, e dão **aviso falso em peça vazada centrada no herói**: anel, arco e faixa em volta dele acusam sem a malha tocar o corpo (o anel de teste, com 0,53 m de raio interno, dá 100% contra um cilindro de 0,30 m). A conta fica assim porque o contrato pede a esfera nominal; o registro continua aviso técnico provisório, e o texto dele diz que é aproximado. `voltas` com mais de meia volta por amostra da grade sai contada a menos. Nenhum destes números diz se a peça está bonita, se a órbita "lê" ou se a velocidade é a certa: isso é avaliação do Diretor (`artistico.efeito`).

### Peça no contrato bancada × Godot

- **Pedido:** não muda (`formato` e `versao` iguais). O ajudante do Godot recebe o catálogo como segundo argumento do roteiro.
- **Esperado:** quando a composição tem peça ligada e conhecida, cada quadro ganha, entre `rajadas` (ou `claroes`) e `imagem`,
  `pecas: { id: { visivel, origem: [x, y, z], colunas: [[x, y, z], [x, y, z], [x, y, z]], opacidade, revelar?, tint?: [r, g, b, a], ponta?: [x, y, z], malha_da_arma?: true } }` ou `{ id: { erro } }`.
  `origem` e `colunas` são a transformação da conta 7 (m do jogo, eixos da composição; as três colunas da parte linear, com a escala); `revelar` e `tint` (= gradiente × força, alfa 1) só existem fora do material `proprio`; `ponta` (a ponta da lâmina transformada) e `malha_da_arma: true` só na cópia da arma. O esperado traz a forma completa em **todos** os quadros (as curvas valem fora da vida); `visivel` diz se a peça está viva. Composição sem peça não tem a chave. Peça conservada não entra em `pecas`.
- `fim_s` passa a contar o fim da peça, e os nós da peça contam em `nos_de_efeito_no_fim` (tem de ser 0).
- **Comparação** (`pagina/comparar_godot.js`; tolerâncias em `perfis/tolerancias_godot.json`, todas "proposta"). Compara o que o **nó** tem, não a conta repetida:

| Métrica | Conta | Tolerância | Classe |
|---|---|---|---|
| `godot.peca_visivel` | `visivel` igual, quadro a quadro | igual | erro objetivo |
| `godot.peca_malha_da_arma` | na cópia, o nó usa o recurso de malha da arma (`true`); em peça do catálogo o campo não pode vir `true` | igual | erro objetivo |
| `godot.peca_origem` | distância entre as origens | 0,005 m | aviso técnico |
| `godot.peca_giro` | ângulo entre as bases normalizadas: `acos((soma dos produtos escalares das colunas normalizadas − 1) ÷ 2)` | 0,5° | aviso técnico |
| `godot.peca_escala` | maior `|‖coluna medida‖ − ‖coluna esperada‖| ÷ ‖coluna esperada‖` (coluna esperada nula: a diferença absoluta) | 0,0001 | aviso técnico |
| `godot.peca_ponta` | distância entre as pontas (só na cópia) | 0,005 m | aviso técnico |
| `godot.peca_opacidade`, `godot.peca_revelar`, `godot.peca_tint` | maior diferença absoluta (no `tint`, entre os quatro canais) | 0,00001 | aviso técnico |

  Origem, giro, escala, ponta, opacidade, revelar e tint só são comparados nos quadros em que o **esperado** diz `visivel: true`; nos outros o medido pode trazer só `{ visivel: false }` (o nó não existe). Num quadro visível, campo que falta no medido conta como **falta** (fora), não passa. Medido sem `pecas`, ou com `{ erro }` onde o esperado desenha, também. **Peça a mais:** cada id que o medido traz em `pecas` e o esperado não tem naquele quadro conta como `godot.peca_visivel` fora (erro objetivo), com o id e o quadro na evidência; vale também para a composição sem peça. Uma exceção só: a peça a mais que vem como `{ erro }` (a forma do contrato para a peça que o lado não desenha) fica "não comparada", à vista: o jogo diz que não a desenhou, o que concorda com o esperado não a ter. Quadro em que a escala esperada é 0 não entra no giro. Campos a mais no medido (o jogo manda `material`, `disparo_s`, `fim_s`, `u` e, com `proprio`, `transparencia_do_no`) não são comparados.
- **Contas puras no adaptador:** `Tools/Efeitos/TesteComposicao/esperado.json` ganhou os grupos `peca_tempo`, `curvas_repetir`, `gradiente`, `peca_transformacao` e `arma_quadro` (listas de `{ entrada, saida }`) e `contrato_f2_e3`; os grupos que já existiam não mudaram. `curvas_repetir` tem casos com a primeira chave fora do zero e `u` quase no fim de uma volta, que separam `floor((u − t₀) ÷ P)` de `floor(u ÷ P)`.

### Onde o contrato da F2-E3 não fecha (registrado, sem mudar o formato)

1. **Padrões do catálogo.** As fábricas do `Vfx.cs` não têm padrão para as medidas; os do catálogo vêm de uma chamada literal do jogo ou são proposta. Por isso o arquivo gravado traz sempre os parâmetros (ver "O arquivo é completo sozinho").
2. **`tint` com `sombra`.** O `vfx_sombra.gdshader` não tem `tint` por instância: a cor é do material. No jogo a peça `sombra` ganha um material próprio e o `tint` medido é a cor posta nele.
3. **`peca.aparece` por relógio de curva diferente do da peça** só existe fora do validador: no arquivo isso é erro de formato, então o registro nunca chega a acontecer numa composição gravada.
4. **`revelar` com `proprio`** não está definido: aceito, conservado e avisado (o material da arma não tem o parâmetro).
5. **`esconder_original`**: `true` é tratado como peça conservada e não desenhada; `false` não tem efeito.
6. **Clarão:** `repetir` e `fracao_clipe` na curva dele continuam como na 1.2 (aviso e reservado), mas o arquivo que os usa passa à versão menor 3.
7. **Quadros invisíveis:** o medido pode trazer só `visivel`.
8. **Materiais por entrada:** hoje todas as entradas aceitam `brilho`, `brilho_frente` e `sombra`; "material que a entrada não permite" é recusado pelo validador, mas não há entrada que restrinja para servir de caso de teste.
9. **Teto de trilhas:** os 16 valem para a composição inteira, qualquer bloco.
10. **`peca.sobra` na régua do clipe:** o contrato pede `fim − T` em s do clipe; com o relógio `real_s` esse número cresce com a velocidade do golpe (a peça ocupa mais clipe). O registro diz a régua no campo `tempo`. Em s reais seria `(fim − T) ÷ v`.
11. **Versão menor do leitor do jogo.** O §0 do contrato diz que a constante de versão do `Parse` do jogo continua 1. Por decisão da sessão principal ela **subiu de 1 para 3** nesta entrega: o leitor agora lê tudo da 1.2 e da 1.3, e o aviso "versão mais nova que a deste leitor" só deve sair quando for verdade (arquivo acima de 3). O contrato recebe a nota de exceção pela sessão principal; a bancada não lê essa constante.
12. **`peca.atravessa_heroi` e `peca.passa_na_camera` pela esfera nominal** são aproximadas e erram para mais em peça vazada centrada no herói (ver "Registros da peça"). A conta não mudou porque o contrato pede a esfera nominal.
13. **Peça a mais no medido** não estava no contrato: a comparação a conta como `godot.peca_visivel` fora (ver "Peça no contrato bancada × Godot").

Teste: `node testes/validar_f2e3.mjs` (contas à mão e por uma conta à parte, catálogo contra o `Vfx.cs`, formato nos dois validadores, registros, esperado e comparação, editor sem navegador) e os casos "v1.3:" de `testes/casos_composicao.json`, lidos pelos dois validadores.

## F2-E4: a Estocada (902) como prova de ferramenta

**O que é.** `composicoes/Prova_Estocada_902_903.json` descreve o efeito que o jogo já faz à mão para a Estocada (`Client/Scripts/Effects/WeaponStrikeVfx.cs`, estilo `Lunge`), com alvo a 2,0 m, golpe a 1× e gráficos no Alto. Serve para medir se a ferramenta (formato, bancada, adaptador) consegue reproduzir em números um efeito que existe. **Não é arte nem efeito aprovado (#217): reproduzir em números não é aprovação**, e o jogo continua usando o efeito feito à mão (na F2-E4 nada chamava o adaptador; a F2-E5 o liga atrás de uma chave que nasce desligada). As seis composições de ataque e as seis exportadas não mudaram.

**Esta seção conta a F2-E4 (a composição na revisão 2, formato 1.3).** A F2-E5 regravou a prova (revisão 3, formato 1.4): a lança e os sulcos passaram a seguir o alvo e cada peça ganhou `material_parametros`. O que mudou está em "Formato 1.4 e F2-E5", mais abaixo; onde esta seção diz L1 ou L6 como lacuna aberta, vale o que está lá.

**A composição.** Versão menor 3 na F2-E4 (4 desde a F2-E5), 12 trilhas (o teto é 16). Os 12 ids são interface fechada com o ajudante do Godot:

| Id | Bloco | O que é no jogo | De onde vêm os números |
|---|---|---|---|
| `rastro_dir` | rastro | o rastro da habilidade (janela 0,18 a 0,40) | o `criar-composicao --habilidade 902 --direita 903`, sem mexer |
| `clarao` | clarão | a luz do acerto: cor do estilo, alcance 3, energia 1,6 → 0 em 0,2 s | `WeaponStrikeVfx.cs:259, :320` |
| `faiscas` | rajada | 8 faíscas, vida 0,3, direção (−1; 0,5; 0), abertura 45, velocidade 4 a 7, gravidade 5 | `:50, :136, :261-269` |
| `lanca`, `lanca_xray` | peça `lanca` {1,2; 0,42} | a lança e o raio-x dela (opacidade × 0,25, material `brilho_frente`, 0,05 m adiante) | `:128-135, :299-304`; `Vfx.cs:143-156` |
| `pulso`, `pulso_xray` | peça `anel` {0,26; 0,09} | o anel 0,35 m antes do acerto, de pé, que nasce 0,029167 s depois do acerto | `:138-140, :307-313` |
| `sulco_escuro`, `sulco_luz` | peça `risco_chao` {1,25; 0,34} e {1,25; 0,12} | os dois riscos no chão, de 0,85 m à frente do herói com o alvo a 2,0 m (1,15 m antes do alvo) | `:143-147, :322-326` |
| `marca`, `marca_xray` | peça `anel` {0,22; 0,06} | o anel do acerto | `:153-155, :316` |
| `halo` | peça `esfera` {0,15} | a esfera do acerto | `:258, :318-319` |

Todas as peças usam o relógio `real_s`, `seguir: false`, disparo no `acerto` e a vida do efeito (0,40 s). Cada valor que vem do código do jogo tem a origem "regra" e a nota da trilha cita arquivo e linha; são "proposta": o comprimento do `lanca_xray` (até a medida no Godot, ver L2), o tamanho e a semente das faíscas (a rajada não tem a malha `Streak` nem o sorteio do Godot, ver L5), a altura e o raio do alvo. Âncoras: as quatro do `criar-composicao`, mais `lanca_cauda`, `lanca_xray_cauda` e `sulco` (do herói na F2-E4; do alvo desde a F2-E5), `alvo_golpe` e `alvo_pulso` (alvo). O anel de pé usa `base [−90, 0, −90]`, que é a `Basis(direita, frente, cima)` do jogo.

`medir --composicao Prova_Estocada_902_903`: 0 erro objetivo; `peca.aparece` dentro nas 9 peças; 57 dentro, 1 fora, 79 medidas, 2 artísticos. O "fora" é o aviso técnico `rajada.longe_da_lamina` (0,43 m contra 0,30): é um fato do efeito do jogo (as faíscas nascem no peito do alvo, e a Estocada passa a ponta 0,15 m do alvo), não um defeito da prova.

### Pedido com todos os quadros do clipe

    node Tools/Bancada/cli.mjs godot-pedido --composicao Prova_Estocada_902_903 --quadros todos [--saida <pasta>]

`--quadros todos` pede os quadros de 0 ao último do clipe (na Estocada, 25: de 0 a 24), para cobrir a vida inteira do efeito. O padrão (`0,6,8,9,14,24`) e o limite de 24 quadros da lista escrita não mudaram; o pedido e o esperado têm a mesma forma de sempre.

### As três comparações (`comparar-a-mao`)

    node Tools/Bancada/cli.mjs comparar-a-mao <pasta> [--pasta <composições>] [--json]

Lê, da pasta, `esperado.json` (a bancada), `medido.json` (o adaptador no Godot, modo composto) e `medido_a_mao.json` (o efeito do jogo instanciado no Godot, modo feito à mão), mais a própria composição (tem de ser a do pedido: sha256 igual, senão recusa) e grava `comparacao_a_mao.json` (`formato: "bancada-comparacao-a-mao"`, `versao: 1`) e `comparacao_a_mao.md`:

- **C1: bancada × composto no Godot.** A comparação de sempre (`comparar-godot`), com as tolerâncias de sempre.
- **C2: composto no Godot × feito à mão no Godot.** Os dois são nós de verdade no mesmo motor.
- **C3: bancada × feito à mão no Godot.** A conta da bancada contra o efeito do jogo.

Cada uma tem a sua contagem e os seus registros. **Não há nota agregada**: nenhuma soma as três, e "fora" é informação (o comando sai 0 quando comparou).

**Forma lida do `medido_a_mao.json`** (`formato: "godot-medido-a-mao"`, `versao: 1`; quem escreve é o ajudante do Godot):

- na raiz: `ok`, `composicao_sha256`, `alcance_m`, `qualidade`, `velocidade_do_golpe`, `nos_de_efeito_no_fim`, `quadros`, `faiscas` e, opcional, `malhas_da_composicao`;
- por quadro: `k`, `s`, `pecas: { id: {...} }` e `claroes: { id: { aceso, energia, alcance, cor, ponto } }`;
- por peça visível: `visivel`, `origem`, `colunas`, `tint [r, g, b, a]`, `fade`, `alfa_efetivo`, `revelar`, `malha: { aabb: [canto mínimo, tamanho], vertices }` e `material: { shader, edge_soft, core_white, tip_boost }` (na sombra, `material.cor` no lugar do `tint`). Peça escondida pode vir só com `visivel: false`;
- `faiscas`: `quantidade`, `vida`, `direcao`, `abertura`, `vel_min`, `vel_max`, `gravidade` (número para baixo, ou o vetor do Godot), `amortecimento`, `malha`;
- `malhas_da_composicao: { id: { aabb, vertices } }`: a malha que o **adaptador** monta para cada peça da composição. É o par da caixa e dos vértices na C2 (o `medido.json` não traz a caixa); sem ela, a C2 usa a caixa do catálogo da bancada, e o arquivo de saída diz qual foi usada;
- `ok: false` com `erro: "mapeamento"` e `posicoes`: o ajudante não achou as peças onde esperava. Vira o erro objetivo de mapeamento, sem nenhuma medida de peça.

O `shader` pode vir como caminho, com ou sem o prefixo (`res://…/vfx_brilho_frente.gdshader`, `vfx_brilho_frente`, `brilho_frente`).

**Os dois lados numa forma só.** `compararLados(A, B, tolerâncias, contexto)` em `pagina/comparar_godot.js`: o lado A vem da composição (`ladoDaBancada` ou `ladoComposto`), o lado B é o feito à mão (`ladoAMao`). Grandezas:

| Métrica | Conta | Tolerância (bloco `a_mao`, todas "proposta") |
|---|---|---|
| `a_mao.mapeamento` | ids da composição (peças, luz, faíscas) que faltam no feito à mão, mais os que sobram; `ok: false` conta | 0 · **erro objetivo** |
| `a_mao.quadros` | quadros do lado A que o feito à mão não tem | 0 · **erro objetivo** |
| `a_mao.sha` | `composicao_sha256` igual nos dois lados | 0 · **erro objetivo** |
| `a_mao.condicoes` | alvo à distância da composição, golpe a 1×, gráficos no Alto: quantas o medido não declara igual | 0 |
| `a_mao.nos_no_fim` | `nos_de_efeito_no_fim` do feito à mão | 0 |
| `a_mao.peca_visivel` | visível igual, quadro a quadro | igual |
| `a_mao.peca_origem` | distância entre as origens | 0,005 m |
| `a_mao.peca_giro` | ângulo entre as orientações (colunas normalizadas); na esfera, ver L11 | 0,5° |
| `a_mao.peca_escala` | maior diferença relativa de comprimento das colunas | 0,0001 |
| `a_mao.peca_alfa` | **alfa efetivo**: `alfa da cor × opacidade` (lado A) contra `tint.a × fade` (feito à mão) | 0,00001 |
| `a_mao.peca_fade_cru` | `max(|opacidade − fade|, |alfa da cor de um lado − do outro|)`: onde o alfa está guardado | 0,00001 |
| `a_mao.peca_cor` | maior diferença entre r, g, b (na sombra, a cor do material) | 0,0025 |
| `a_mao.peca_revelar` | diferença do revelar | 0,00001 |
| `a_mao.peca_malha` | maior diferença entre os 6 números da caixa `[canto mínimo, tamanho]`; a caixa do catálogo da bancada entra com a espessura que o Godot dá à malha plana (ver "A rodada real") | 0,000001 m |
| `a_mao.peca_vertices` | diferença do número de vértices | 0 |
| `a_mao.peca_material` | 1 se o tipo é outro; senão a maior diferença entre os parâmetros (`edge_soft`, `core_white`, `tip_boost`) dos dois lados. Desde a F2-E5: lado da bancada, os `material_parametros` da composição; lado composto, os do **nó** (o `material` do `medido.json`); sem isso, os padrões do material | 0,000001 |
| `a_mao.luz_aceso`, `luz_energia`, `luz_alcance`, `luz_ponto`, `luz_cor` | acesa = `aceso` e energia > 0 (luz com energia 0 não ilumina); energia só onde os dois lados têm a luz acesa | igual · 0,00001 · 0 · 0,005 m · 0,0025 |
| `a_mao.faiscas_quantidade`, `_vida`, `_direcao`, `_abertura`, `_velocidade`, `_gravidade` | a configuração da rajada contra a das partículas | 0 · 0,000001 s · 0,01° · 0,0001° · 0,00001 · 0,00001 |
| `a_mao.faiscas_sem_par` | o amortecimento e a malha das partículas, que a rajada não tem | medida (L5) |

Origem, giro, escala, alfa, cor, revelar, malha, vértices e material só são comparados nos quadros em que **os dois lados** mostram a peça; visível de um lado e não do outro conta em `a_mao.peca_visivel`. Num quadro visível, campo que falta no feito à mão conta como falta (fora). `luz_ponto` e `luz_cor` não estão na tabela do contrato: entraram porque o medido os traz.

**Classes.** Por (métrica, id): se algum quadro está fora **sem** lacuna que o explique, o registro sai "fora" (aviso técnico; erro objetivo só nas três de cima) e vira um **achado** numerado (A1, A2…); senão, se algum quadro está fora **explicado** por lacuna, sai como **medida sem referência** com o número da lacuna, sem julgamento; senão "dentro". Os vértices da esfera contra o substituto da bancada (C3) saem como medida sem lacuna: a esfera do jogo é uma `SphereMesh` com índice e o substituto é de triângulos soltos; na C2, contra a malha que o adaptador monta, são comparados como os outros.

### Lacunas do formato (L1 a L12) e a regra de cada uma

Uma lacuna é uma diferença **prevista** entre o efeito do jogo e o que o formato consegue descrever (a tabela nasceu com o formato 1.3; a F2-E5 fechou a L1 e a L6 e trouxe a L12). Para um "fora" sair como medida, a regra da lacuna tem de valer **para aquela grandeza, naquela peça, naquele quadro** (`REGRAS_DE_LACUNA`); um fora qualquer não serve.

| Lacuna | O que é | Regra (grandeza · peças · condição) |
|---|---|---|
| L1 | os parâmetros do material por peça (edge, core e tip do `Glow`; a borda do `Dark`). **Fechada pelo formato 1.4** (`material_parametros`): só continua lacuna na peça que não traz o campo | `a_mao.peca_material` · as peças **sem** `material_parametros` na composição · o **tipo** é o mesmo nos dois lados (tipo trocado continua fora). Com o campo escrito, material diferente é achado, não lacuna |
| L2 | o filho do raio-x herda a escala do pai (os 0,05 m crescem até 0,054) e o comprimento da malha do raio-x é arredondado pelo jogo. **Fora de 2,0 m** o raio-x da lança começa noutro ponto e não encurta (limitação à vista com a chave ligada: ver "A prova regravada"); isso não tem número aqui, as comparações são a 2,0 m | `a_mao.peca_origem` · as `_xray` com o pai visível · tirando `(escala do pai no feito à mão − 1) × (origem do raio-x − origem do pai, no lado A)`, o resto cabe na tolerância · e `a_mao.peca_malha` · as `_xray` de `lanca` · a caixa é a da mesma lança com 0,1 m a mais ou a menos |
| L3 | o anel do jogo tem 32 fatias; o catálogo, 64 | `a_mao.peca_vertices` · as de `anel` · o feito à mão tem os vértices de 32 fatias (192, 6 por fatia), o lado da composição os de 64 (384), **e** a caixa da malha é igual; outro número de fatias (48, por exemplo) sai fora. A evidência traz as fatias dos dois lados |
| L4 | `SortingOffset −1` do sulco escuro | sem número: o medido não o lê |
| L5 | faíscas: o sorteio do Godot, o amortecimento, a malha `Streak`, a rampa de 3 cores | `a_mao.faiscas_sem_par` sai sempre como medida, com o amortecimento e a malha na evidência |
| L6 | comprimento da lança, instante do pulso e sulco dependem da distância do alvo. **Fechada para a lança, o sulco e o pulso, com alcance a partir de 1,45 m** (F2-E5: âncoras no alvo); **não para o raio-x da lança** (L2); abaixo disso o feito à mão encurta a lança e a composta não | sem número: as comparações são de uma distância só (2,0 m) |
| L7 | o `atraso_s` do pulso é contado no clipe; no jogo é tempo real | sem número: as comparações são a 1×, onde os dois coincidem |
| L8 | o degrau do revelar (1,05 → 2) em 0,05 s | `a_mao.peca_revelar` · as peças com duas chaves do revelar a 0,00001 s ou menos · o quadro cai **dentro** do degrau |
| L9 | o alfa da cor dobrado na opacidade | `a_mao.peca_fade_cru` · todas · o alfa efetivo é igual dentro da tolerância |
| L10 | o rastro nasce no `Game`, não no efeito | sem número: o medido feito à mão não lê o rastro |
| L11 | peça sem orientação própria fica nos eixos do **mundo**, não nos do herói (na Estocada, só o halo, que é esfera: sem efeito visível). Achada na rodada real | `a_mao.peca_giro` · as de `esfera` (na Estocada, só o `halo`) · as duas coisas, dentro da tolerância de orientação: no feito à mão a orientação é a da raiz do efeito (`efeito.colunas` do medido) **e** no lado da composição a peça está nos eixos do herói (sem giro). A peça composta girada sai fora. A evidência traz os dois giros |

| L12 | alvo em outro nível: o alvo da composição não tem altura de centro; o feito à mão usa o desnível real entre o herói e o alvo (contrato da F2-E5) | sem número: as comparações são em chão plano |

`comparacao_a_mao.json` traz `lacunas`: as doze, com as regras, quantos registros cada comparação marcou com ela e, nas cinco sem número, o porquê.

### A rodada real no Godot (2026-12-11)

(A rodada da F2-E4, com a composição na revisão 2. A da F2-E5 pede o pedido novo: ver "Formato 1.4 e F2-E5".)

Godot 4.7.2, os 25 quadros do clipe, alvo a 2,0 m, 1×, gráficos no Alto; o efeito feito à mão ficou vivo em 12 quadros (8 a 19), as 8 posições foram mapeadas e o raio-x da lança deu 1,2 m. Resultado do `comparar-a-mao`:

| Comparação | Dentro | Fora | Medidas sem referência |
|---|---|---|---|
| C1: bancada × composto | 111 | 0 | 0 (1 artístico, 1 não comparada) |
| C2: composto × feito à mão | 95 | 0 | 21: L1 em 9 peças, L3 nos 4 anéis, L9 em 6 peças, L11 no halo, L5 nas faíscas |
| C3: bancada × feito à mão | 94 | 0 | 22: as mesmas 21 e os vértices da esfera (sem lacuna) |

Nenhum erro objetivo. As maiores diferenças entre o feito à mão e a composição: origem 4,0 mm (o raio-x da lança, L2, dentro dos 5 mm); alfa efetivo 0,0000017 (o pulso, pelo atraso arredondado a 0,029167 s); cor 0,0015 (o `#rrggbb`); escala 0,0000087; revelar 0,00000007; energia da luz 0,00000006; caixa da malha 0 na C2 e 0,00000005 m na C3.

A primeira passada da rodada deu 1 fora na C2 e 11 na C3. Nenhum era diferença do efeito; os três ajustes foram no comparador, e a composição não mudou:

1. **Orientação do halo (90°).** O jogo cria o halo com `Vfx.Piece` sem orientação própria e a raiz do efeito não gira: a esfera fica nos eixos do mundo. A peça composta fica nos eixos da composição (frente do herói = +X). No ajudante o herói olha para o +Z do mundo, daí os 90° em torno de Y; no jogo o ângulo seria o da direção do herói. Virou a **L11**. A regra não é "qualquer orientação fora": só vale em esfera e só quando a orientação medida é a da raiz do efeito.
2. **Caixa da malha plana.** O Godot guarda a caixa (AABB) de uma malha plana com 0,00001 m de espessura (tamanho Y = 9,999999747378752e-06), nas malhas do jogo e nas que o adaptador monta; a caixa geométrica do catálogo da bancada tem 0. Não é lacuna do formato nem diferença do efeito. Onde a caixa do lado da composição vem do **catálogo** (C3, ou C2 sem `malhas_da_composicao`), o eixo de tamanho 0 entra com essa espessura (`ESPESSURA_DA_CAIXA_PLANA_NO_GODOT_M`); a tolerância continua 0,000001 m, e uma malha plana com outra espessura (0 ou 1 mm) sai fora. **A C2 não mudou:** as duas caixas vêm do Godot e têm de bater em 0,000001 m.
3. **Vértices dos anéis na C3.** A regra da L3 pede a mesma caixa; com a caixa da bancada sem a espessura ela não valia na C3 e os 192 vértices de diferença saíam como fora. Com o ajuste 2, saem como L3 nas duas.

**O que a forma real do `medido_a_mao.json` trouxe além do que o teste fabricava:** a espessura da caixa plana; o halo nos eixos do mundo e `efeito.colunas` (a orientação da raiz); com o efeito morto, a luz vem só com `{ aceso: false, energia: 0 }`; o material traz também `nome`, e a sombra traz `core_white` e `tip_boost` nulos; a malha traz `classe`; na raiz há ainda `efeito`, `mapeamento`, `nao_lido`, `catalogo_pecas` e outros campos de registro, que a comparação não usa (fora `efeito.colunas`). O medido fabricado do teste passou a imitar tudo isso.

### O que nenhuma das três comparações prova

A aparência (material, raio-x, partícula em voo: só o Diretor); outra distância de alvo; outra velocidade do golpe; que o jogo toque o efeito composto (essa é a prova da chave `MU_HABILIDADE_COMPOSTA`, no teste dentro do jogo); alvo em outro nível (L12) e alcance menor que 1,45 m; que o efeito esteja aprovado.

**O material do lado composto, na C2.** Na F2-E4 o `medido.json` do modo composto trazia só o **nome** do material de cada peça, e os parâmetros desse lado vinham dos padrões do material (`MATERIAL_DO_CATALOGO`), não do nó: a grandeza media "padrões × jogo". Desde a F2-E5 o medido do composto traz o material **lido do nó** e a C2 compara nó com nó; quando não traz (medido antigo), continua valendo o padrão, e a saída diz em quais peças (`material_do_lado_composto`, e a linha "Material do lado composto" no texto).

**As fotos da rodada.** As `a_mao_q*.png` e a `folha_a_mao.png` saem **sem faíscas** (o relógio do efeito fica parado para medir; no jogo elas existem) e **sem rastro** (L10: o rastro nasce no `Game`, não no efeito). Quem comparar as folhas a olho vê uma diferença que não é do efeito.

### Onde o contrato da F2-E4 não fecha (registrado, sem mudar o formato)

1. **Âncora do raio-x da lança.** Ids de âncoras e de trilhas dividem um espaço de nomes: a âncora não pode se chamar `lanca_xray`, que é uma das 12 trilhas. Ficou `lanca_xray_cauda`.
2. **Cor do pulso.** A tabela do contrato não a traz; vale o código (`WeaponStrikeVfx.cs:138`: a cor do estilo, `#73bfff`).
3. **L2 na origem.** O deslocamento do raio-x chega a 4 mm, abaixo da tolerância de 5 mm: com a tolerância do perfil a origem do `lanca_xray` sai "dentro" e a regra L2 de origem só é usada com tolerância mais apertada (o teste a exercita com 1 mm). O formato conseguiria descrever o deslocamento com uma curva de raio na âncora; segui o contrato.
4. **L2 no comprimento.** Com alcance 2,0 exato, o jogo dá `snapped(1,2 − 0,05; 0,1) = 1,2` em float32, a 0,000001 da fronteira com 1,1. Por isso o comprimento do `lanca_xray` é "proposta" até a medida no Godot.
5. **Caixa da malha na C2.** O `medido.json` do modo composto não traz a caixa: o par é `malhas_da_composicao`, que vem no `medido_a_mao.json`.
6. **`luz_ponto` e `luz_cor`** são grandezas além da tabela do contrato.
7. **Luz "acesa".** Depois de 0,2 s a energia é 0 e o nó pode continuar visível: a comparação trata como apagada.
8. **`rajada.longe_da_lamina` fora** no `medir` da prova (ver acima).
9. **Âncoras do `criar-composicao`.** A prova conserva as quatro (inclui `mao_dir` e `mao_esq`, que nenhuma trilha dela usa), para o rastro ser igual ao gerado.
10. **L4, L6, L7 e L10** não têm número em nenhuma das três comparações.
11. **L11** não estava no contrato: entrou depois da rodada real, por decisão da sessão principal.
    Na revisão 2 a `nota` da composição dizia "lacunas L1 a L10"; foi acertada nas regravações da F2-E5 (revisão 4: "L1 fechada (material_parametros); L2 a L12 abertas").
12. **Espessura da caixa plana no Godot:** não é lacuna (o formato não tem nada a descrever); é um ajuste da comparação com a caixa do catálogo, com o número medido na rodada. Se outra versão do Godot guardar a caixa de outro jeito, a C3 acusa (fora) e o número tem de ser medido de novo.

Teste: `node testes/validar_f2e4.mjs`.

## Formato 1.4 e F2-E5: o caminho bancada → jogo para o efeito de uma habilidade

A F2-E5 liga o efeito composto de uma habilidade dentro do jogo **atrás de uma chave que nasce desligada** (`MU_HABILIDADE_COMPOSTA=1`). O lado da bancada tem quatro partes: o formato 1.4, a prova regravada, a exportação da habilidade e a comparação com o material lido do nó. Continua **prova do caminho, não arte** (#217): nada aqui aprova efeito.

### `material_parametros` (formato 1.4)

Campo novo e opcional da **peça**, irmão de `material` (que continua um texto):

```json
"material": { "valor": "brilho", "origem": "regra" },
"material_parametros": {
  "borda": { "valor": 0.4, "origem": "regra" },
  "miolo": { "valor": 0.5, "origem": "regra" },
  "ponta": { "valor": 0.9, "origem": "regra" }
}
```

| Parâmetro | No shader do jogo | Faixa | Padrão (o que vale sem ele) |
|---|---|---|---|
| `borda` | `edge_soft` (o 1º do `Vfx.Glow`; o 2º do `Vfx.Dark`) | 0 a 1 | 0,6 no `brilho` e no `brilho_frente`; 0,5 na `sombra` |
| `miolo` | `core_white` (o 2º do `Vfx.Glow`) | 0 a 1 | 0,6 |
| `ponta` | `tip_boost` (o 3º do `Vfx.Glow`) | 0 a 1 | 0 |

- Cada parâmetro é opcional e tem a forma `{ valor, origem }` do resto da peça. O que falta vale o padrão do material (`composicao.js MATERIAL_PADRAO`, os padrões das fábricas de `Vfx.cs`; o teste lê o `.cs`). O normalizador **não** completa o que falta: o arquivo só diz o que alguém escreveu.
- Na `sombra` só existe `borda`: `miolo` ou `ponta` é erro. Com material `proprio` (o da arma) o campo inteiro é erro.
- Valor fora de 0 a 1, número puro no lugar de `{ valor, origem }`, o campo que não é objeto ou **chave desconhecida dentro do campo** (qualquer nome que não seja `borda`, `miolo` ou `ponta`): erro, nos dois validadores. É o único lugar do formato em que o desconhecido não é conservado: o leitor do jogo recusa a peça por essa chave (`EffectComposition.ReadPiece`) e, com a peça, a composição inteira da habilidade (`SkillEffectTable.Unfit`); sairia o efeito feito à mão, com um aviso só no log. Chave a mais **dentro** de um parâmetro (ao lado de `valor` e `origem`) continua conservada, com aviso.
- **Versão menor:** o arquivo que usa o campo (mesmo vazio, `{}`) é gravado com `versao_menor: 4` e ganha a unidade `material_parametros`; o que não usa continua na versão que tinha. Os seis arquivos de ataque não mudam.
- Validar e normalizar são iguais em `pagina/composicao.js` e `composicoes.py`; os casos estão em `testes/casos_composicao.json` ("v1.4:").
- `composicao.js parametrosDoMaterial(trilha)` devolve os parâmetros resolvidos (`{ borda, miolo, ponta }`, `{ borda }` na sombra, `null` no `proprio`).

**Na página.** O painel da peça mostra, depois de "Material", os campos que o material tem (três no brilho, só a borda na sombra, nenhum no `proprio`). Campo vazio = o arquivo não traz o parâmetro; o padrão aparece em cinza. Trocar o material tira os parâmetros que o novo não tem. **A página não desenha borda, miolo nem ponta:** a malha da peça aqui é um substituto sem os shaders do jogo (`vfx_pecas.js DESENHO_DO_MATERIAL` só escolhe mistura aditiva e "por cima de tudo"). Imitar os três pediria reescrever os shaders do jogo em three.js e conferi-los contra o Godot; não foi feito. Os parâmetros valem no jogo e na comparação com o Godot.

### A prova regravada (revisões 3 e 4)

`composicoes/Prova_Estocada_902_903.json` foi regravada duas vezes, pelo caminho normal (validar, normalizar, `gravar_revisao`; as revisões 2 e 3 estão em `composicoes/historico/Prova_Estocada_902_903/` e o registro de alterações tem cada passagem campo a campo). A revisão 3 fez os itens 1 e 2; a revisão 4 mudou só a nota (item 3):

1. **Três âncoras passaram do herói para o alvo** (tipo `alvo`, ponto `base`, deslocamento nos eixos do herói): `lanca_cauda` [−1,05; 1,15; 0,15], `lanca_xray_cauda` [−1,00; 1,15; 0,15], `sulco` [−1,15; 0; 0]. Com o alvo de treino a 2,0 m os pontos são os de antes. Pelo código do efeito (`WeaponStrikeVfx.cs:128-147`), para alcance a partir de 1,45 m a cauda da lança fica 1,05 m antes do alvo, o sulco começa 1,15 m antes, o comprimento (1,2), o sulco (1,25) e o atraso do pulso (0,029167 s) não mudam: a lança e o sulco passam a acompanhar o alvo, e a **L6 fecha para alcance a partir de 1,45 m**.
2. **`material_parametros` nas 9 peças**, com os números do código (origem "regra"): lança 0,4; 0,5; 0,9 · pulso 0,8; 0,6; 0 · marca 0,8; 0,8; 0 · sulco de luz 0,7; 0,6 (a ponta fica no padrão) · halo 0; 0,6 (idem) · sulco escuro borda 0,6. Cada raio-x tem os do pai (`Vfx.XrayPiece` cria o filho com `Glow(edgeSoft, core, tipBoost, onTop: true)`, `Vfx.cs:151`). A **L1 fecha**.
3. **A nota** da raiz. Na revisão 3 dizia "lacunas L1 a L12", o que estava errado (a L1 fechou). A **revisão 4 mudou só a nota**: a composição das duas é igual em todo o resto, e o `medir` dá os mesmos 139 registros, com os mesmos estados e valores. A nota de hoje: "L1 fechada (material_parametros); L2 a L12 abertas (a L6 só fecha para lança, sulco e pulso, alcance a partir de 1,45 m); exportada para o jogo atrás de MU_HABILIDADE_COMPOSTA, desligada; prova do caminho, não é arte nem efeito aprovado (#217). O raio-x da lança só é o do jogo com o alvo a 2,0 m (L2): no jogo começa a 1,0 m do herói e encurta." As notas das trilhas dizem L1 e L6 fechadas.

O resto (curvas, cores, parâmetros das malhas, tempos, rastro, luz, faíscas, alvo) é o da revisão 2, valor por valor. O `medir` dá os mesmos 139 registros (57 dentro, 1 fora, 79 medidas, 2 artísticos; o "fora" é o mesmo `rajada.longe_da_lamina`).

**Os pontos a 2,0 m.** O esperado dos 25 quadros da revisão 2 e o de hoje têm a mesma estrutura; 100 números diferem, todos pelo mesmo motivo: `2,0 + (−1,15)` no double dá `0,8500000000000002` e não `0,85` (o X do sulco: a âncora, as duas peças e o ponto na tela, em cada quadro). É 2,2e-16 m; em float32, a conta do Godot, a diferença é zero. Nenhum outro ponto muda.

**Limitação à vista com a chave ligada: o raio-x da lança fora de 2,0 m (classe L2).** No jogo o raio-x da lança começa a `XrayFrom` (1,0 m) do **herói**, não a uma distância fixa do alvo, e a malha dele encurta (`Vfx.XrayPiece`, `skip`). A âncora `lanca_xray_cauda` (1,00 m antes do alvo) só coincide com o jogo com o alvo a 2,0 m. A prova e as três comparações são a 2,0 m, onde a diferença não aparece; **com `MU_HABILIDADE_COMPOSTA=1` ela aparece na tela a qualquer outra distância:**

| Alvo a | Raio-x composto começa a | No jogo começa a | Comprimento no jogo (o composto tem sempre 1,2) |
|---|---|---|---|
| 1,45 m | 0,45 m do herói | 1,00 m | 0,6 |
| 1,6 m | 0,60 m | 1,00 m | 0,8 |
| 2,0 m | 1,00 m | 1,00 m | 1,2 |
| 3,0 m | 2,00 m | 1,95 m | 1,2 |
| 5,0 m | 4,00 m | 3,95 m | 1,2 |

Com o alvo a menos de 2,0 m o raio-x composto começa mais perto do herói do que o jogo deixa e não encurta: a 1,6 m ele começa a 0,60 m do herói, com 1,2 m; o do jogo começa a 1,00 m, com 0,8 m (a regra do jogo existe para o raio-x não riscar as costas do herói visto de costas). Com o alvo a mais de 2,05 m ele começa 0,05 m depois do que o jogo faz e passa 5 cm da ponta. É a **L2** (raio-x), que continua lacuna: o formato não tem "começa a X do herói, mas termina no alvo". **"A L6 fecha a partir de 1,45 m" vale para a lança, o sulco e o pulso, não para o raio-x da lança.** Os números estão conferidos em `testes/validar_f2e5.mjs` contra as contas de `WeaponStrikeVfx.cs`; o teste dentro do jogo mede a cauda e a ponta do raio-x dos dois lados a cada distância.

**Ficam como lacuna:** L2, L3, L4, L5, L7, L8, L9, L10, L11 e a nova **L12** (alvo em outro nível). **Limitação:** alcance menor que 1,45 m (o feito à mão encurta a lança e segura o sulco; a composta poria a cauda atrás do que o jogo deixa).

### Exportar o efeito de uma habilidade

    node Tools/Bancada/cli.mjs exportar --composicao Prova_Estocada_902_903 --habilidade [--substituir] [--destino <pasta>] [--json]

Grava `Client/Assets/Efeitos/Habilidades/<id da habilidade>.json` (o caminho está só em `carregar.mjs HABILIDADES_DO_JOGO`; o jogo lê `res://Assets/Efeitos/Habilidades/<id>.json` e só usa o arquivo com `MU_HABILIDADE_COMPOSTA=1`). O arquivo é a composição como está gravada mais `origem_bancada` (`composicao`, `revisao`, `sha256` do arquivo de origem, `exportado_em`, `habilidade`, `clipe_no_jogo`, `contagem`). **Ninguém escreve esse arquivo à mão.**

- `--habilidade` vai sozinho (o id é o da composição) ou com o id, que então tem de ser o dela.
- **Sem `--habilidade` a composição de habilidade continua recusada** (a pasta dos rastros de ataque só recebe ataque normal).
- Exige: `habilidade` inteira na raiz; o evento de acerto; o clipe igual ao que a habilidade toca com as armas da composição (`AnimationRules.SkillClip`, lido dos `.cs`); ao menos uma peça, rajada ou clarão ligado (o jogo ignora os rastros: uma composição só de rastro deixaria a habilidade sem efeito nenhum com a chave ligada); e nada do que faria o jogo recusar a composição inteira (a lista abaixo).
- Como na exportação de ataque: mede e recusa com erro objetivo; arquivo que existe só com `--substituir`.
- O resultado traz `o_jogo_ignora` (`exportar.mjs oJogoIgnoraHabilidade`): as trilhas `rastro` (o rastro da habilidade continua o do jogo, `StartSkillTrail`), a `distancia` e a `lateral` do alvo de treino (no jogo valem as do alvo real; a altura e o raio continuam os da composição) e trilhas de bloco desconhecido.

**O que a exportação confere contra o jogo, e o que não consegue conferir.** O jogo aceita o efeito composto **inteiro ou não aceita** (`SkillEffectTable.Unfit`): uma peça, rajada ou clarão ligado que o leitor dele deixa de fora derruba a composição, e a habilidade sai com o efeito feito à mão, com um aviso só no log. O validador da bancada **conserva** formas que esse leitor recusa (o desconhecido e o reservado); por isso o `exportar --habilidade` passa também por `exportar.mjs oJogoRecusaria` e recusa, dizendo a trilha, o motivo e a regra:

| Regra do jogo (`SkillEffectTable.cs`, `EffectComposition.cs`) | A exportação confere? | Como |
|---|---|---|
| o nome do arquivo é o número da habilidade | sim | o arquivo é sempre `<habilidade da composição>.json` |
| `habilidade` da raiz igual ao nome do arquivo, inteira de 1 a 999999 | sim | o validador e `conferirHabilidade` |
| tem evento de acerto | sim | `conferirHabilidade`; regra `acerto` |
| o acerto é uma fração de 0 a 1 | sim | regra `acerto_fora` (o validador aceita de −1 a 2) |
| o jogo tem a habilidade (`SkillCatalog.Templates`) e ela tem clipe (`AnimationRules.SkillClip`) | sim, pelo texto dos `.cs` | a tabela das habilidades que a bancada lê do código (`habilidadeDe`) |
| `nome_no_jogo` (sem ele, `clipe`) igual ao clipe que o jogo pede | sim | regra `clipe`; e o `clipe` tem de ser o que toca por trás desse nome com as armas da composição |
| peça ligada recusada pelo `ReadPiece`: fonte sem `catalogo` nem `arma`, nome fora do catálogo, arma, `quando` ou `onde` de forma desconhecida, relógio, eixo do giro ou material desconhecido, forma de trecho desconhecida numa curva, `esconder_original: true` | sim | regra `peca` (`composicao.js desconhecidoNaTrilha`) |
| peça ligada com nome em `fonte.parametros` que a peça do catálogo não tem | sim | regra `parametro` (o validador conserva) |
| peça ligada com chave desconhecida em `material_parametros` | sim | erro do validador (e regra `material`) |
| peça ligada mal escrita no resto (falta campo, tipo errado, número fora da faixa ou que não é finito, `proprio` fora da arma, `cor` ou `forca` com `proprio`, chaves de curva fora de ordem, `repetir` com uma chave só, relógio da curva diferente do da peça) | sim | erro do validador: a composição inválida nem é lida |
| rajada ligada recusada pelo `ReadBurst`: `quando` ou `onde` de forma desconhecida, lado do contato ou direção desconhecidos | sim | regra `rajada` |
| clarão ligado recusado pelo `ReadFlash`: `quando` ou `onde` de forma desconhecida, `onde.contato`, `onde.seguir: true`, relógio da curva que não é `real_s`, forma de trecho desconhecida | sim | regra `clarao` |
| nenhuma peça, rajada ou clarão ligado | sim | `conferirHabilidade`; regra `vazio` |
| erro de leitura (o `Parse` lança e a composição é inválida) no que o validador conserva sem olhar por dentro: evento de tipo desconhecido com `em` que não é `{ valor: número }`; âncora de tipo desconhecido com `deslocamento` que não é `[x, y, z]` | sim | regra `leitura` |
| os nomes que o leitor conhece (catálogo de peças e parâmetros, materiais, relógios, eixos, formas de trecho, direções) e a versão menor que ele lê | no teste, não na hora de exportar | `validar_f2e5.mjs` abre os `.cs` e compara com as listas da bancada |
| âncora que não resolve (tipo, lado ou ponto desconhecido; osso que não existe; arma que o golpe não tem) | não é recusa do jogo: ele aceita a composição e a trilha não aparece | o `medir` recusa (`efeito.ancoras_resolvem`, erro objetivo), com o esqueleto e as armas da bancada |

Trilha **desligada** não é lida pelo jogo e não conta: forma reservada numa trilha desligada não impede a exportação. Trilha de bloco desconhecido também não recusa (o jogo só avisa); ela aparece em `o_jogo_ignora`.

**O que a exportação NÃO consegue conferir:** (1) o leitor do jogo **não roda aqui**: as regras acima foram lidas do código e o teste confere que o texto continua lá, não que o leitor faz o que o texto diz; (2) o que o leitor do jogo recusar por um motivo que não está nessa lista (uma regra nova, ou diferença de leitura de número entre o JSON do jogo e o da bancada); (3) o que só existe com o jogo rodando: o osso no esqueleto do jogo, a arma na mão, o alvo real, o arquivo dentro do pacote do jogo; (4) que a chave esteja ligada e o efeito apareça. **A exportação não garante que o jogo aceite o arquivo: o teste no jogo é que prova** (o comando diz isso ao gravar). Com a chave ligada, o log do jogo lista o que foi aceito e o que foi recusado.

**O teste dentro do jogo** (`Tools/Efeitos/habilidade_composta_jogo.gd`, da sessão principal; a bancada não o roda): roda o golpe a **1,25×**, a velocidade real da Estocada no herói do teste; **nenhuma outra velocidade foi exercitada**. A árvore de referência do efeito feito à mão é o `WeaponStrikeVfx.Play` **chamado direto na mesma rodada**, não uma árvore gravada antes.

Hoje a pasta tem um arquivo só, `902.json` (a prova, revisão 4).

### A comparação com o material lido do nó

No `comparar-a-mao`:

- **C2 (composto × feito à mão):** o material do lado composto vem do **nó** que o adaptador montou, quando o `medido.json` traz, por peça, `material: { shader, edge_soft, core_white, tip_boost, cor? }` (a mesma forma do `medido_a_mao.json`). Medido que traz só o nome (a forma antiga): valem os padrões do material, e a saída diz em quais peças.
- **C3 (bancada × feito à mão):** o lado da bancada usa os `material_parametros` da composição (o que falta, o padrão).
- **L1:** onde os parâmetros batem, `a_mao.peca_material` sai **"dentro"**. A regra da L1 só explica a peça cuja composição não traz `material_parametros`; com o campo escrito, material diferente é **achado** (fora, aviso técnico), não lacuna.
- A saída diz de onde veio o material de cada lado: `material_do_lado_composto` e `material_do_lado_da_bancada` no JSON (`{ no, composicao, catalogo, texto }`), uma linha em cada no texto do comando e no `.md`.
- A C1 não mudou (o esperado não traz os parâmetros do material; as 34 tolerâncias antigas são as mesmas).

A rodada real da F2-E5a (2026-12-12, rodada pela sessão principal com a revisão 3) deu os números que o ensaio previa: C1 111 dentro, 0 fora; C2 104 dentro, 0 fora, 12 medidas (L3 nos 4 anéis, L9 em 6 peças, L11 no halo, L5 nas faíscas); C3 103 dentro, 0 fora, 13 medidas (as mesmas e os vértices da esfera). São os números da F2-E4 com as 9 da L1 passando a "dentro". A revisão 4 mudou só a nota: o pedido e o esperado novos têm os mesmos números (só a revisão e o sha256 mudam), e a rodada com ela é refeita pela sessão principal.

### Onde o contrato da F2-E5 não fecha (registrado, sem mudar o formato)

1. **O raio-x da lança fora de 2,0 m** (a tabela acima): a seção 3 do contrato dizia que a L6 fecha para alcance a partir de 1,45 m; vale para a lança, o sulco e o pulso, não para o raio-x da lança, que no jogo é contado a partir do herói. Fica na L2, como limitação à vista com a chave ligada (a correção do texto do contrato é da sessão principal).
2. **"Pontos idênticos a 2,0 m":** idênticos em float32 (o Godot); no double da bancada o X do sulco difere por 2,2e-16 m.
3. **`ponta` do sulco de luz e do halo:** o contrato diz "padrão"; a prova não escreve a chave (vale 0, o padrão do `Vfx.Glow`), e por isso o arquivo exercita os dois caminhos do leitor (parâmetro escrito e parâmetro ausente).
4. **Chave desconhecida em `material_parametros`:** na primeira entrega a bancada conservava com aviso, e o jogo recusava a composição inteira. Corrigido depois da revisão independente: é erro nos dois validadores, e a exportação recusa o que o jogo recusaria (a tabela de "Exportar o efeito de uma habilidade").
5. **Composição só de rastro com `--habilidade`:** o contrato não fala; a exportação recusa (não haveria o que desenhar).
6. **L1 com o campo escrito:** o contrato diz que a L1 "sai dentro onde os parâmetros batem"; onde **não** batem e o campo está escrito, a comparação dá achado, não lacuna.
7. **L6 e L12** não têm número nas três comparações (uma distância só, chão plano).

Teste: `node testes/validar_f2e5.mjs` (formato, painel, a prova, as distâncias, a exportação) e `node testes/validar_f2e4.mjs` (as comparações).

## O que a bancada NÃO faz

- Não cria nem corrige animação; não grava nada no modelo.
- Não julga beleza, ritmo nem se o golpe "pesa": só mede o corpo e a arma. Quem aprova é o Diretor. As medidas do golpe são descritivas: não há nota nem limite universal; sem perfil com fonte, o registro fica "sem referência".
- Não mede o rosto para a câmera nem a mistura entre clipes que o jogo faz ao trocar de postura (nem a passagem do andar para a corrida).

## Limites conhecidos

- Só o `hero_knight.glb` (Dark Knight). Outra classe precisa de outro arquivo e das pegadas dela.
- A velocidade da ponta é medida na grade de 1/120 s (PASSO do contrato): o pico da grade fica abaixo do pico fino (derivada a 1/2400 s) de 0,5% a 14% conforme o golpe (Attack2H 14%, SkillImpale 11,6%, AttackDual 1,9–2,3%); o pico de um golpe rápido dura menos que 1/120 s. Não há limite para isso: `validar_golpe.mjs` confere que a grade nunca passa do fino e guarda os valores de cada golpe como regressão (`testes/regressao_pico_grade.json`).
- O escudo segue a regra de `MountShield`, mas não foi comparado lado a lado com o jogo.
- O herói inteiro com as texturas pesa algumas centenas de MB no navegador; sem sombras e com no máximo 1,5× de resolução.
- Antes e depois: só a troca rápida. Com o candidato, os dois heróis ficam carregados (61 MB de memória JS na página medida, mais as texturas na placa); a máquina tinha 733 MB livres, por isso não foi feito o modo com os dois na tela ao mesmo tempo.
- O candidato precisa ter os mesmos nomes de clipe; se faltar um, o botão de troca fica apagado naquele clipe.
- Vídeo: os vídeos são de celular filmando o monitor (tremem, cortam o herói, ângulo da câmera do celular); a sobreposição é só para comparar de olho, nunca casa exatamente. O "juntos" estica o trecho do vídeo linearmente sobre o clipe (sem casar fase por fase). Numa tela estreita o painel fica na gaveta "Arma e clipes" e a faixa do vídeo só responde com a gaveta aberta.
- Esqueleto, pesos e deformação: a deformação mede arestas (esticar/encolher), não mede volume perdido, malha atravessando malha nem dobra torta com arestas de tamanho certo. Os limites são provisórios. A pintura troca o material da malha só na bancada; desligar devolve o original.
- Soco (clipes `AttackFist`, `AttackFist2`): a montagem dá a postura "Punho" com as duas mãos vazias e "Escudo" com escudo e a direita vazia, como o jogo. O soco não tem lâmina e por isso não entra na tabela de `alcance` nem na regressão do pico; com o escudo, o `AttackFist` é medido pelo `medir --clipe AttackFist --esquerda <escudo>` (o `alcance` e o `chaves-heroi` usam uma montagem por clipe: a do "Punho").
- Arma guardada (cidade): a camada "Cidade" de `aparencia.json` está traduzida só na conta (`montagem.js clipesDaPostura(…, cidade)`, com teste). A tela não tem o estado "arma guardada": faltam os encaixes das costas (`costas_*` de `hero_knight.pegadas.json`, `HeroGearView.PlaceOnBack`) e desligar as medidas de mão no cabo enquanto a arma está nas costas. Os clipes que a camada usa (IdleFist, WalkFist, RunFist) são vistos e medidos com as mãos vazias.
- Efeitos: rastro, alvo de treinamento, rajada de impacto, clarão, peça e o acerto (o formato não tem outros blocos). A peça (F2-E3) é desenhada por um substituto, sem os shaders do jogo; como ela fica de fato só se vê no jogo. No jogo, só o rastro sai da composição (habilidades pela janela à mão; ataque normal pelo arquivo exportado); a rajada e o alvo são só da bancada. O rastro da bancada mostra tempo, posição e duração; a aparência (brilho, miolo branco, cor saturada, brilho de tela) é a do jogo e não é imitada. O herói não sai do lugar na bancada; no jogo o rastro fica no mundo.
- `saida/` fica fora do git (referência, tabelas e capturas). `aprovacoes.json` e `referencias.json` vão para o git. O histórico das composições (`composicoes/historico/`) e a trava `composicoes/.trava` são locais: a volta só existe nesta máquina.
