# Padrões de qualidade (primeira versão, 2026-12-10)

**Estado:** proposta; nada aprovado. Revisto no mesmo dia: a rodada 7 da bancada implementou o registro, a classe "medida" e a contagem (seções 1 a 3). Organiza o que a bancada já faz (severidade 0/1/2, "provisório", aprovação gravada à parte) num sistema único. Regras do Diretor que este documento segue: separar erro objetivo, aviso técnico e avaliação artística; não dar nota sem critério verificável; "passou nos testes" não é "aprovado".

## 1. O registro de cada avaliação

Toda avaliação, automática ou humana, gera um registro com estes campos:

| Campo | O que é | Exemplo (real, AttackDual 903 + 903) |
|---|---|---|
| `metrica` | id e nome da medida (de `VALIDATION_RULES.md`) | `ponta_lenta` (rastro da direita) |
| `alvo` | clipe, nome no jogo, postura, armas, modelo (jogo ou candidato), composição e versão | `AttackDual`, Attack, Dual, 903/903, jogo, `AttackDual_903_903` v1.0 |
| `valor` | o número medido, com unidade | 40% da janela com a ponta < 1,5 m/s |
| `esperado` | o valor ou a faixa do perfil | ≤ 30% |
| `tolerancia` | a margem e de onde vem | `LIMITES_EFEITO.fracao_lenta`, proposto pela bancada |
| `classe` | erro objetivo / aviso técnico / avaliação artística (seção 2) | aviso técnico |
| `gravidade` | 0 informação, 1 amarelo, 2 vermelho (a mesma escala da bancada) | 1 |
| `evidencia` | quadro ou instante, arquivo de saída do teste, captura | quadros 21,9–24% e 38,6–49,7% (`VALIDACAO.md`) |
| `sugestao` | o que mudar, onde, e qual métrica deve melhorar | encurtar o fim da janela para perto do fim da execução (~38%); efeito esperado: aviso some |
| `origem_do_limite` | regra / literatura / medida aprovada / proposta | proposta |
| `data` e `ferramenta` | quando e com qual versão do teste | 2026-12-10, `testes/validar_composicao.mjs` |

**Como a bancada devolve hoje (rodada 7).** As medidas do golpe já saem neste registro: `window.bancada.medidas()` e `node Tools/Bancada/cli.mjs medir --json` devolvem `{ perfil, contagem, fases, registros }`, cada registro com `metrica, alvo, valor, esperado, tolerancia, gravidade, classe, evidencia (quadro, %, arma/junta/lado), sugestao, origem_do_limite, data, ferramenta` (`pagina/perfis.js`). Os avisos de corpo, marcha e efeito (`window.bancada.avisos()`) ainda saem no formato antigo `{origem, sev, texto, ...}`, sem `esperado`, `tolerancia`, `classe`, `origem_do_limite` e `sugestao`.

Exemplo real do registro novo (AttackDual 903 + 903, herói do jogo, alvo a 2,0 m e raio 0,30): `sincronia.lamina_alvo_no_acerto`, direita, valor 0,35 m, esperado ≤ 0,10 m, tolerância 0, classe aviso técnico, gravidade 1, origem do limite "proposta da bancada: `LIMITES_EFEITO.lamina_longe`", provisório (`Tools/Bancada/perfis/ataque_duplo.json`; `VALIDACAO.md`, rodada 7).

## 2. As três classes

| Classe | Definição | Quem decide | Exemplos no projeto |
|---|---|---|---|
| **Erro objetivo** | viola regra do jogo, contrato técnico ou um limite que o Diretor (ou decisão registrada) já fixou; dá para provar com número | a máquina detecta; não precisa de gosto | âncora que não resolve; janela invertida ou fora do clipe; composição fora do esquema; cotovelo dobrando ao contrário (< 0°); palma fora do cabo; e, proposto (não existe), acerto da composição diferente da regra sem origem "manual" |
| **Aviso técnico** | passou de uma tolerância provisória ou de uma referência geral (gente, outro clipe aprovado); pode ser escolha de estilo | a máquina mostra; o humano decide se é defeito | punho > 24° com vermelho provisório em 40°; tranco do joelho acima do limite provisório; ponta parada dentro da janela do rastro; partícula maior que 15% da altura do herói |
| **Avaliação artística** | beleza, peso, leitura, ritmo, apelo, "parece o MU" | só o Diretor (ou o crítico, como parecer, nunca como aprovação) | se o golpe pesa; se o rastro é bonito; se a antecipação lê pela câmera do jogo |

**Quarta classe, a "medida" (como a bancada implementou na rodada 7):** medida sem valor esperado com fonte não entra em nenhuma das três classes do Diretor. Fica como **"medida"**: só o valor, sem gravidade, sem cor e **fora da contagem** de dentro/fora. Erro objetivo e aviso técnico só aparecem quando há esperado com fonte (regra do jogo lida do código, ou tolerância provisória do perfil com a fonte escrita). Assim nenhum número vira julgamento sem critério.

**Vermelho provisório.** O comentário de `contas.js` dizia "vermelho = defeito que o Diretor já reprovou antes", e vários vermelhos são provisórios. Na rodada 7 o comentário foi corrigido: agora diz "vermelho = aviso mais forte" e lista quais vermelhos são limites provisórios à espera do Diretor (nenhum número mudou). **Proposta que continua de pé:** um vermelho com limite provisório conta como **aviso técnico forte**, não como erro objetivo, até o limite ser aprovado. Nas medidas do golpe já é assim (gravidade 2 só para erro objetivo); nos efeitos também, desde a rodada 8; nos avisos de corpo e marcha a classe ainda não é escrita.

## 3. Pontuação

1. **Só sobre métricas mensuráveis**, com tolerância declarada e origem do limite escrita.
2. **Não é nota.** O resultado é "x de n métricas dentro da tolerância", com a lista das que ficaram fora. Nada de média ponderada, que esconderia um vermelho atrás de vários verdes.
3. **Qualquer erro objetivo** → "não passou", qualquer que seja o resto.
4. **Item artístico nunca recebe número automático.** O campo artístico só aceita o veredito humano (aprovar, reprovar, nota em texto), como `aprovacoes.json` já faz.
5. **Métrica sem tolerância aprovada** entra no relatório como valor, não na contagem de "passou" (o que `contas.js` já faz com "só o valor").
6. **Comparação entre versões** é por métrica (antes → depois), nunca por um número único.

**Efeitos no mesmo registro (rodada 8):** rastro e rajada saem como registros, com o perfil `perfis/efeito_ataque_fisico.json` (provisório). Erro objetivo só nos itens de contrato (âncora que resolve, janela dentro do clipe, rajada que dispara); o resto é aviso técnico. Golpe + efeitos do AttackDual 903 + 903: **28 de 33 métricas com referência dentro, 5 fora, 0 erro objetivo, 48 medidas sem referência, 2 artísticos** (`VALIDACAO.md`, rodada 8). O estado sai em texto: "28 de 33 métricas com referência dentro (5 fora, 0 erro objetivo); 48 medidas sem referência; artístico (2) espera o Diretor".

**Como ficou na bancada (rodada 7):** gravidade 0 dentro; fora → 2 se erro objetivo, senão 1. **Sem nota agregada:** só a contagem `{ dentro, fora, erros_objetivos, sem_valor, medidas, artistico }`, mostrada como "x dentro, y fora, z medidas sem referência, 1 artístico". No AttackDual 903 + 903 de hoje: 2 dentro (as duas regras do corte por andar, erro objetivo se falhassem), 2 fora (as duas lâminas ao alvo no acerto, aviso técnico), 48 medidas sem referência, 1 artístico (`VALIDACAO.md`, correções do QA na rodada 7). A comparação entre versões é por medida (`compararCom`, `cli.mjs comparar`).

**Comparação bancada × Godot como registros (E4, #210).** `cli.mjs comparar-godot` devolve uma linha por métrica e por id, no mesmo registro (`metrica, valor, esperado, tolerancia, classe, gravidade, estado, evidencia, sugestao, origem`). Igualdade exata do contrato (quadro faltando, número de amostras, partículas vivas, sorteio, nós no fim) é **erro objetivo**; distância contra tolerância (todas proposta, `perfis/tolerancias_godot.json`) é **aviso técnico**; a aparência é **um** registro artístico, sem número. Estado novo **"não comparado"**: quando os dois lados dão erro na mesma trilha, ou falta o arquivo das chaves; é contado à parte e **nunca entra como dentro**. O comparador recusa medido de outra composição (nome, revisão, sha256 ou clipe diferentes). Resultado do AttackDual: 38 dentro, 15 fora, 0 erro objetivo, 1 medida, 1 artístico, 0 não comparadas.

**Regra: não atribuir causa sem prova.** O registro diz o fato medido; a causa provável vai na sugestão, marcada "Dedução". Exemplo da E4: "faltam 22 chaves no clipe importado" é fato (lido); "quem tira é o otimizador do importador" era dedução na #210 e só virou fato na #211, quando desligar o otimizador devolveu todas as chaves. A primeira hipótese do Game Director para o erro da espada direita ("interpolação entre quadros") estava errada e só caiu porque o QA mediu: o pico era num quadro inteiro.

## 4. Estados separados

| Estado | Quem marca | Onde fica hoje | Observação |
|---|---|---|---|
| Medido | a bancada | painel; `avisos()`; estado "medida" (rodada 8) | — |
| Passou nos testes técnicos | a bancada, com as regras da versão | **derivado desde a rodada 8** (`bancada.estadoComposicao()`, `medir --composicao`), com a versão das regras no texto; não é gravado | "Passou" com limite provisório não vira "aprovado"; o texto nunca diz "aprovado" |
| Visto no jogo | quem capturou (E4 do plano) | **desde a E4 (#210), para composição:** `comparacao.json` em `Tools/Bancada/saida/godot/<nome>/` (fora do git) com as imagens do Godot; não é gravado como estado | a aparência só se aprova no jogo (`PLANO.md`, princípio 3); o adaptador ainda não está ligado no jogo, então "visto no jogo" hoje é "visto no Godot, na cópia de teste" |
| Aprovado pelo Diretor | só o Diretor | `Tools/Bancada/aprovacoes.json` (hoje sem nenhum veredito) e a decisão no `DECISIONS.md` | desde a rodada 8 o veredito de composição leva a revisão gravada, o conteúdo, o resumo e a versão das regras; composição aprovada fica travada contra gravação, ciclo e restaurar (HTTP 423). **A trava é proteção contra acidente, não controle de acesso**: qualquer processo local passa. Agente nunca chama `/aprovar` |
| Reprovado | o Diretor | `aprovacoes.json` | com a nota dele |

Um padrão aprovado só deixa de valer com nova aprovação (`AI_PRODUCTION_PIPELINE.md` §3).

## 5. Tolerâncias configuráveis

- **Onde moram hoje:** `LIMITES` em `Tools/Bancada/pagina/contas.js` (corpo e marcha), `LIMITES_MALHA` em `pagina/esqueleto.js`, `LIMITES_EFEITO` em `pagina/rastro.js`, cada um com `motivo` e a marca `provisorio`; e, desde a rodada 7, os perfis em `Tools/Bancada/perfis/` (`ataque_duplo.json`, provisório; `regras_do_jogo.json`, regra lida do código e conferida por teste), com `fonte` e `provisorio` por valor.
- **Regra do Diretor:** não usar limite universal arbitrário. Por isso: (a) o limite é por perfil (Walk ≠ Run, já é assim na marcha); (b) cada limite diz de onde veio (regra, literatura, medida aprovada, proposta), como a composição já faz com `origem`; (c) a conta da métrica fica escrita ao lado (`VALIDATION_RULES.md`).
- **Mudar um limite** é mudança de padrão: não é feita pelo ciclo automático (`AI_PRODUCTION_PIPELINE.md`).
