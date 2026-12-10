# Ciclo de produção assistido por IA (primeira versão, 2026-12-10)

**Estado:** proposta para o Diretor. O ciclo segue o plano aprovado da bancada (#204, `Documentation/Reports/2026-12-10_bancada_expansao/PLANO.md`): uma ferramenta só, composição como fonte da verdade, "passou nos testes" separado de "aprovado". O limite de iterações e os pontos de parada abaixo são **números propostos: esperam o Diretor**.

## 1. Os 16 passos

| # | Passo | O que existe hoje | O que falta |
|---|---|---|---|
| 1 | Selecionar a referência | painel de vídeo e pares em `Tools/Bancada/referencias.json`; `REFERENCIA_POSTURAS_E_GOLPES_BK.md`; **referências de medidas** em `Tools/Bancada/referencias/medidas/` (rodada 7; hoje uma, de partida, não aprovada) | o catálogo geral (`REFERENCE_LIBRARY.md` §3); nenhum par vídeo ↔ clipe gravado |
| 2 | Definir os parâmetros esperados | `MOTION_PROFILES.md`; `LIMITES*` no código; **perfis lidos pela bancada** (`Tools/Bancada/perfis/ataque_duplo.json`, `regras_do_jogo.json`; rodada 7) | perfis dos outros movimentos; valores aprovados (hoje todos provisórios) |
| 3 | Criar ou modificar | gerador `Tools/Blender/heroi/` (`movimentos.py`, `gerar.py`); `trocar_clipes.py` grava só os clipes pedidos num **candidato**, com prova de que o resto ficou igual (`--conferir`); composição pela página ou por `window.bancada.aplicarComposicao` | mudar parâmetro do gerador por comando registrado |
| 4 | Executar na bancada | `BANCADA_DE_ANIMACAO.bat` / `servir.py --candidato`; `window.bancada`: `estado`, `escolherClipe`, `escolherArmas`, `irParaQuadro`, `tocar`, `parar`, `aplicarComposicao`, `composicaoAtual`, `avisos`, **`medidas`, `compararCom`**; **linha de comando sem tela `Tools/Bancada/cli.mjs`** (`medir`, `comparar`, `alcance`, `gravar-referencia`; rodada 7) | a linha de comando ainda não aplica composição nem mede efeitos |
| 5 | Capturar | **existe (rodada 8):** `bancada.capturar` e `bancada.folhaDeQuadros` (`pagina/automacao.js`), vista padrão "lado", sem medidor; PNG em `saida/capturas/` (fora do git). É a vista 3D da bancada, não a aparência no jogo | captura pela câmera do jogo dentro do Godot (E4); captura sem navegador; Playwright **não** entra sem o sim do Diretor (`PLANO.md`) |
| 6 | Diagnosticar | `window.bancada.avisos()` (corpo, marcha, efeito); **`medidas()` / `cli.mjs medir --json`** (registros com classe, rodada 7); testes em `Tools/Bancada/testes/` | as verificações de `VALIDATION_RULES.md` §3. **Efeitos no registro: existe (rodada 8)**, `medir --composicao` |
| 7 | Listar as diferenças | troca jogo ↔ candidato (tecla C) com marcha nos dois; **`compararCom(nome)` / `cli.mjs comparar`**: medida a medida e curvas contra uma referência, com aviso se o alvo ou os parâmetros mudaram | **existe para composição (rodada 8):** `cli.mjs versoes`, `diferenca` (campo a campo) e o registro de alterações em toda gravação; falta para clipes |
| 8 | Propor a correção | o agente escreve; campo `sugestao` nos registros do golpe e dos efeitos; **para composição, a tabela de correções conhecidas** (`perfis/correcoes.json`, quatro correções, provisória) | correções para clipes (animação); `sugestao` nos avisos de corpo e marcha |
| 9 | Aplicar a correção controlada | candidato separado para clipes; **para composição, `cli.mjs ciclo` (rodada 8)**: ensaio por padrão, `--aplicar` grava uma revisão nova, `restaurar` volta. As travas da seção 2 viraram código **só para composição** | as travas como código para clipes; `--aplicar` nunca rodou na pasta real |
| 10 | Retestar | os testes de linha de comando; `avisos()`; o ciclo remede tudo a cada rodada | — |
| 11 | Comparar | olho (tecla C); **`compararCom` / `cli.mjs comparar`** (golpe; rodada 7); no ciclo, antes → depois de cada métrica com referência, com desfazer se piora (rodada 8) | comparação automática dos avisos de corpo e marcha |
| 12 | VFX | composição: rastro (E1), alvo e rajada de impacto (E2, rodada 6, formato 1.1) | clarão, tremor, pausa (vocabulário do plano; os dois últimos são decisão A) |
| 13 | Validar a habilidade | regras do servidor (`AnimationRules`, catálogo de habilidades); `game-feel-juice` | Skill Lab (fase 3 do plano) |
| 14 | Exportar | composição em JSON versionado; **desde a E4 (#210)** o Godot lê o próprio JSON (sha256 conferido) pelo adaptador `Client/Scripts/Effects/Composicao/`, que **nada no jogo chama** | ligar o adaptador no jogo (pede outra fonte de amostras para o rastro; proposta) |
| 15 | Validar no jogo | **existe para composição de efeito, por roteiro (E4, #210):** `cli.mjs godot-pedido` → roteiro de teste no Godot (`Tools/Efeitos/composicao_godot.gd`, na cópia de teste) → `medido.json` → `cli.mjs comparar-godot` (registros com classe); uma execução no AttackDual: 38 dentro, 15 fora, 0 erro objetivo. **A captura pede o jogo do Diretor fechado** (memória; e o servidor fecha junto, porque é o jogo que o inicia) | outros clipes; velocidade ≠ 1×; mistura de clipes; a câmera do jogo em Lorencia; para clipes de animação, nada |
| 16 | Aprovação humana | `Tools/Bancada/aprovacoes.json` (botão Aprovar/Reprovar; desde a rodada 8, com a revisão da composição e trava contra acidente); decisão no `DECISIONS.md` | — (este passo é sempre humano) |

## 2. Travas

**O que existe de verdade (rodada 8):** os passos 5, 6, 7, 8, 9, 10 e 11 têm ferramenta **para composições de efeito** (`cli.mjs ciclo`, `versoes`, `diferenca`, `restaurar`; `perfis/correcoes.json`). **Para clipes de animação o ciclo continua manual** (agente + gerador + candidato). Passo 13 não existe; 14 e 15 existem só para composição de efeito, por roteiro, desde a E4 (#210); 16 é sempre humano. No ciclo de composição, as travas abaixo viraram código: 3 rodadas por padrão (teto absoluto 5), uma correção conhecida por vez com passo máximo, desfazer a rodada inteira se qualquer métrica com referência piora, só valores de origem `proposta` ou `ajuste_do_ciclo`, nunca perfil, regra, referência ou composição aprovada, ensaio por padrão, registro de alterações em toda gravação. **O teto de 3 continua proposta.** No ensaio do AttackDual o ciclo parou na rodada 2 (29 de 33 dentro); os 4 restantes não têm correção conhecida e foram para o Diretor (lâminas: #209) ou para quem compôs (rajadas).

| Trava | Regra proposta | Por quê |
|---|---|---|
| **Limite de iterações** | **3 iterações automáticas** (passos 8 a 11) por objetivo (um clipe num perfil, ou uma composição). Para antes se uma iteração não melhorar a métrica alvo | Cada iteração regera o clipe e repassa todos os testes. O caso medido da caminhada mostra que, quando a causa é achada, uma correção basta (`Reports/2026-12-09_caminhada/MEDIDAS.md`: o joelho no apoio, a saída do chão, o tranco e a simetria, vermelhos no Walk do jogo, ficaram dentro dos limites de `contas.js` no candidato, numa rodada; comparação minha dos números do relatório com os limites, não um teste rodado); quando não converge, a causa costuma ser conflito entre regras (lá, passada × perna: a saída mudou a cadência, coisa do Diretor) ou julgamento artístico. Mais tentativas cegas só mexem em mais coisa |
| **Mudança pequena e com alvo** | cada iteração muda **um** grupo de parâmetros, diz qual métrica quer melhorar e quanto | Regra do Diretor: nada de modificação indiscriminada |
| **Sem regressão** | nenhuma outra métrica pode piorar de classe (verde → amarelo, amarelo → vermelho); se piorar, volta | Conserto que cria defeito novo não é conserto |
| **O que o ciclo não toca** | clipes do jogo, limites (`LIMITES*`), perfis aprovados, regras do jogo (acerto, velocidades), valores de origem `"regra"` da composição | Regra do Diretor: padrão aprovado não muda sem autorização |
| **Versionamento** | o jogo nunca é sobrescrito; cada iteração é um candidato com nome e número (iter1..iter3) fora do git; composição com `versao` e nome; commit só com o sim do Diretor | Volta atrás sempre possível |
| **Volta atrás** | guardar o candidato anterior; `trocar_clipes.py --conferir` prova que só os clipes pedidos mudaram; na composição, "↺ voltar para o padrão" | — |
| **Registro** | um relatório por ciclo em `Documentation/Reports/<data>_<tema>/`: iteração → o que mudou → métricas antes e depois → evidência (o modelo dos relatórios da caminhada e da bancada) | Quem não acompanhou entende lendo |

## 3. Onde o ciclo para e chama o Diretor

1. Depois da 3ª iteração, ou antes, se uma iteração não melhorou a métrica alvo.
2. Quando a correção pede mudar regra do jogo, limite, perfil aprovado ou decisão (ex.: cadência ou velocidade de andar).
3. Quando uma métrica e a referência visual discordam (o número diz "certo" e o vídeo mostra outra coisa, ou o contrário).
4. Quando algo é categoria A: identidade visual (pausa de impacto, tremor, som), mecânica, escopo.
5. Quando precisa gastar crédito, baixar arquivo, instalar ferramenta (ex.: Playwright) ou fazer commit.
6. Sempre no passo 16: o veredito artístico é só dele. "Passou nos testes" vai para ele como "passou nos testes", nunca como "aprovado".

Ao parar, o agente entrega: o objetivo, as iterações feitas (tabela), as métricas que melhoraram e as que não, a evidência, e a pergunta com alternativas e recomendação (`decisao-estrategica` quando for A).
