# Bancada de Animação: plano de expansão (aprovado em 2026-12-10)

Decisão #204. Este é o plano que as próximas sessões e os agentes seguem para expandir a Bancada de Animação (`Tools/Bancada/`, #200 a #203). Mudança de rumo só com o Diretor.

## O pedido

O Diretor (2026-12-10), nas frases que fixam o rumo:

> "Quero expandir a bancada de animação que você já está desenvolvendo, preservando integralmente as funcionalidades existentes. Não quero criar uma segunda ferramenta nem começar outro projeto do zero."

> "transformar essa bancada em um ambiente integrado de produção e validação de animações, VFX e habilidades, assistido por inteligência artificial"

> "Não considere um efeito artisticamente aprovado apenas porque passou nos testes técnicos."

> "Não descarte o que já foi produzido. Não reinicie o projeto. Não desenvolva todos os módulos simultaneamente. Priorize a primeira habilidade funcional de ponta a ponta."

Os dez módulos que ele listou: Animation Lab; VFX Lab; Timeline integrada; Sistema de sockets; Skill Lab; Game Feel Lab; Diagnóstico automatizado; Automação para IA (API local, linha de comando, Playwright a avaliar); Integração com Godot; e a primeira prova de conceito com o `AttackDual` (dois pontos de ancoragem na espada, rastro, partículas de impacto, sincronização com o acerto, alvo de treinamento, controles, quadro a quadro, diagnóstico, salvamento, exportação e validação no Godot).

**Aprovação.** O plano abaixo foi apresentado por fases com a pergunta "Aprovas o plano e começo pela Entrega 1?". Resposta do Diretor: "Sim eu quero". Sobre o commit, ele disse depois: "Ainda não faz a commit". Nada vai para o GitHub até ele pedir.

## Princípios

1. **Uma ferramenta só.** Os módulos novos entram em arquivos novos dentro de `Tools/Bancada/`, e tudo o que já existe fica preservado.
2. **A fonte da verdade é um arquivo de composição** (JSON versionado), lido pela bancada e por um adaptador do Godot. O vocabulário de efeitos é limitado a blocos que existem dos dois lados: rastro, rajada de partículas, clarão, tremor de câmera e pausa de impacto.
3. **A bancada (three.js) vale para tempo, posição, escala e duração.** A aparência final só se aprova dentro do jogo. Nas primeiras fases não há editor livre de shader: os materiais são parâmetros dos shaders que o jogo já tem.
4. **Tudo é função do tempo do clipe** (determinístico). As contas ficam em módulos puros, que rodam sem tela.
5. **O Skill Lab compõe o visual.** Dano, alcance e recarga continuam sendo regra do servidor.
6. **"Passou nos testes técnicos" e "aprovado pelo Diretor" são estados separados.**
7. **Automação:**
   - comandos na própria página (`window.bancada`);
   - API local no servidor da bancada;
   - linha de comando sem tela.
   
   **Playwright não entra agora**: exige um download de cerca de 300–400 MB e pesa na memória. Fica como opção futura e depende do sim do Diretor.

## Fase 1: `AttackDual` de ponta a ponta

São quatro entregas. Cada uma é mostrada e revisada antes da próxima.

| Entrega | O que | Estado |
|---|---|---|
| E1 | Formato da composição, âncoras, rastro, trilhas, salvar e abrir | **Feita** (2026-12-10, sem commit) |
| E2 | Alvo de treinamento; partículas de impacto no acerto (sugeridas pela regra, com ajuste manual); controles | A seguir |
| E3 | Diagnóstico de efeitos; ciclo automático criar → testar → corrigir → validar; captura de quadros | — |
| E4 | Exportação e validação no Godot, com comparação bancada × jogo | — |

A E4 é a única que mexe no código do cliente. Durante a captura, o jogo do Diretor precisa estar fechado, por causa da memória da máquina.

## Fases seguintes

| Fase | Conteúdo |
|---|---|
| 2. VFX Lab | Biblioteca de blocos, curvas, gradientes, texturas, projétil, aura, marca no chão |
| 3. Skill Lab | Projéteis, reação do alvo, vários alvos |
| 4. Game Feel Lab | Antecipação, recuperação, pausa de impacto, tremor, clarão, legibilidade, comparação com os vídeos de referência |
| 5. Automação em lote | Galeria de regressão |

## Fase 2: VFX Lab (começada em 2026-12-11)

**Pedido do Diretor (2026-12-11):** "Vamos começar a emplantar a parte do vfx dentro da plataforma vamos construir tudo que ficou pendente". "Plataforma" é a bancada.

**Levantamento** (arquiteto e especialista de efeitos, só leitura; os dois chegaram à mesma primeira habilidade):
- Da Fase 1, só o rastro chegou ao jogo (ataque normal, #213). A rajada existe na bancada e no adaptador, mas nada no jogo a chama. A bancada desenha dois dos cinco blocos do princípio 2 (rastro, rajada).
- **Tremor de câmera e pausa de impacto não existem no jogo.** Criá-los muda a sensação do combate: é escolha do Diretor e fica para a Fase 4, como já estava. No formato são só nomes reservados.
- Os efeitos de habilidade do Dark Knight são feitos de poucas peças: rastro, faíscas, clarão e **formas** (malha do catálogo do jogo com o shader do jogo e três curvas: revelar, apagar, escala). O jogo não usa textura nenhuma e só três curvas (rampa, envelope, saída suave).
- A bancada conta persistência e vida em tempo do clipe; o formato e o jogo, em tempo real. Só coincidem a 1×, e o golpe toca de 0,85× a 1,8×.

**Rumo dado pelo Diretor no mesmo dia (#217):** "os ataques do BK geralmente usa a própria arma dele como efeito o BK usa pouquíssimo efeito" — no Golpe Giratório "a arma que está equipada gira envolta dele e o corpo se movimenta fazendo o movimento". E a ordem: "vamos criar por partes cada animação e efeitos um por um quando terminar a bancada de animação e efeitos do vfx (...) cada uma que for criar mando a referência". Por isso:
- a Fase 2 entrega a **ferramenta**; o conteúdo (cada animação e cada efeito) vem depois, um por vez, com a referência dele;
- a peça de efeito aceita a **cópia da arma equipada** como malha (girar, orbitar em volta do herói, seguir o corpo), além das formas do catálogo;
- a habilidade composta da F2-E4 é prova do caminho bancada → jogo, não arte aprovada.

**Escolhas técnicas do Game Director** (dentro do plano aprovado; qualquer uma volta ao Diretor se ele quiser):
- O formato ganha a versão menor 2, só com campos acrescentados: nunca muda o tipo nem o sentido de um campo existente (o leitor do jogo recusa a composição inteira e o ataque perderia o rastro).
- Um bloco genérico de **peça** (forma) em vez de três blocos separados: marca no chão é a peça deitada, aura é a peça que segue o herói em laço, projétil é a peça com trajeto. Projétil e textura não têm uso no Dark Knight e não se constroem agora.
- Material só por nome, da lista dos shaders que o jogo já tem; sem editor de shader. A geometria das malhas não é portada para a bancada como "igual": a bancada desenha um substituto com as medidas nominais, e a comparação com o Godot é em posição, orientação, escala e curvas no tempo.
- Nenhuma função entra na conta do adaptador em C# sem caso no `esperado.json` gerado pela bancada.
- O efeito composto de habilidade entra no jogo **atrás de uma chave, desligado por padrão**. Os efeitos aprovados (#185, #186) não são trocados nem apagados sem a palavra do Diretor.
- Ficam à mão, sem bloco: o redemoinho do Golpe Giratório, as fendas e labaredas do Golpe Furioso e as regras que dependem do jogo ao vivo (câmera, avanço até o alvo).

| Entrega | O que | Estado |
|---|---|---|
| F2-E0 | Fechar o pendente da Fase 1: velocidade do golpe na bancada (tempo real), "no jogo hoje" calculado, textos e testes vencidos (P-24), teste que amarra os limites provisórios, proteções no leitor do jogo | Feita e conferida em 2026-12-11 (#218): 12 suítes da bancada, teste de conta em C# com 23 conferências, página aberta a 0,85×, 1× e 1,8×, teste no jogo com a chave ligada e desligada. As seis composições não foram regravadas (esperam o critério da janela) |
| F2-E1 | Rastro de habilidade descrito na composição como o jogo faz hoje (cor saturada, miolo fino) | Feita e conferida em 2026-12-11 (#219): `criar-composicao --habilidade N` com os valores lidos do código do jogo; a cor viva da bancada a 1,4e-7 da do jogo |
| F2-E2 | Bloco clarão de ponta a ponta (bancada, conta, adaptador, comparação com o Godot) | Feita e conferida em 2026-12-11 (#219): 13 suítes, teste de conta em C# com 31 conferências, rodada no Godot com a luz de fato comparada, revisão independente aprovada com correções aplicadas. O jogo não acende clarão de composição: isso é a F2-E5 |
| F2-E3 | Bloco peça com curvas e gradientes (catálogo de malhas e materiais por nome) | Feita e conferida em 2026-12-11 (#220): peça do catálogo (as oito fábricas do `Vfx.cs`) ou cópia da arma equipada, com órbita, giro, escala, opacidade e gradiente por curvas com laço; 14 suítes, teste de conta em C# com 41 conferências, rodada no Godot (59 medidas dentro, 0 fora), revisão independente aprovada com correções aplicadas. O jogo não desenha peça de composição: isso é a F2-E5. Nenhum golpe foi criado |
| F2-E4 | **Estocada (902)** composta na bancada reproduzindo a atual; três comparações em números: bancada × composto no Godot × feito à mão no Godot | Feita e conferida em 2026-12-11 (#221), como prova de ferramenta: bancada × composta no Godot com 111 medidas dentro e 0 fora; composta × feita à mão com 95 dentro, 0 fora e 21 medidas sem referência; bancada × feita à mão com 94 dentro, 0 fora e 22 medidas sem referência; onze lacunas do formato listadas e medidas; sem mudança de formato nem conta nova; revisão independente aprovada com correções aplicadas. A Estocada não foi refeita nem aprovada |
| F2-E5 | Ligar no jogo atrás da chave, com alvo e acerto reais; fotos com a chave ligada e desligada; custo com dez cópias; veredito do Diretor | Feita e conferida em 2026-12-12 (#222): chave `MU_HABILIDADE_COMPOSTA`, desligada por padrão (desligada, o jogo é o de hoje); Estocada de prova exportada e desenhada no lugar do efeito de sempre a 1,6, 2,0 e 3,0 m; formato 1.4 (`material_parametros`); custo medido com dez cópias em Baixo e Alto; revisão independente aprovada com correções aplicadas. Falta só o veredito do Diretor sobre o caminho funcionar |

Ordem depois da Estocada: Empalar; Corte e Ciclone; Ascendente e Descendente (regra de câmera); Golpe Mortal; os dois buffs (aura); Combo (por alvo, pede vários alvos: Fase 3).

**Espera o Diretor:** o critério da janela do rastro do ataque (as seis composições exportadas só se regravam depois); se o ataque normal ganha clarão e partículas no acerto; tremor e pausa (Fase 4); e, aprovada uma habilidade composta, se ela substitui a feita à mão.

## Riscos

- **Bancada × jogo.** O que se vê no three.js pode não ser o que o Godot mostra. Por isso a aparência só se aprova no jogo (princípio 3) e a E4 compara os dois.
- **Validação no Godot e memória da máquina.** A captura pede o jogo do Diretor fechado.
- **Escopo.** Os dez módulos juntos não cabem numa rodada. A regra é uma fase de cada vez, começando pela primeira habilidade de ponta a ponta.

## Entrega 1: o que foi feito (rodada 5 da bancada)

**Arquivos novos em `Tools/Bancada/`:**
- `pagina/composicao.js`: formato v1 com `versao_menor`, validação e composição padrão.
- `pagina/ancoras.js`, `pagina/rastro.js`, `pagina/vfx.js` e `pagina/trilhas.js`. O rastro é uma fita calculada pelo tempo do clipe, a 1/120 s, com diagnóstico e limites provisórios em `LIMITES_EFEITO`.
- `composicoes.py` e as rotas novas no `servir.py`: GET `/composicoes.json`, GET `/composicao/<nome>`, POST `/composicao` e apagar.
- `composicoes/AttackDual_903_903.json`: o exemplo. A pasta `composicoes/` vai para o git.
- `testes/validar_composicao.mjs`, `testes/validar_composicao.py` e `testes/casos_composicao.json`: 52 casos, com o mesmo veredito na página e no servidor.

**Arquivos alterados:**
- `app.js` e `index.html`, com os ganchos dos módulos novos.
- `LEIA.md` e `VALIDACAO.md`.

**Automação: `window.bancada`.** Os comandos são `estado`, `escolherClipe`, `escolherArmas`, `irParaQuadro`, `tocar`, `parar`, `aplicarComposicao`, `composicaoAtual` e `avisos`. Todo comando devolve `{ok:false, erro}` em vez de estourar.

**Na tela:**
- gaveta "Efeitos (composição)";
- âncoras com nome (tecla A);
- uma fita de rastro por espada;
- trilhas arrastáveis na timeline;
- a marca do acerto.

**Formato da composição:**
- Tempos em fração do clipe.
- A persistência do rastro vai em segundos de tempo real, como o `keep` do rastro do jogo: não escala com a velocidade do golpe.
- Comprimentos em metros do jogo, com os eixos escritos no arquivo.
- Cada valor leva a origem: "regra" (o que o jogo usa hoje neste clipe), "proposta" ou "manual". Cada trilha leva `no_jogo_hoje`.
- Campos e blocos desconhecidos são conservados, com aviso.
- Os tipos de âncora "alvo" e "mundo" estão reservados para a E2.

**Achado.** Hoje o jogo não liga o rastro no ataque normal: só nos golpes `Skill…` e só na mão direita. O rastro do `AttackDual` na bancada é proposta nova: 1 valor é "regra" (o acerto, 0,32) e 14 são "proposta". No exemplo, com a janela 0,12–0,50, o rastro da espada direita fica ligado com a lâmina quase parada em 40% da janela (aviso amarelo). O golpe em si não tem aviso de corpo.

**Conferido:**
- Passam quatro testes de Node e o de Python.
- O Game Director dirigiu a página pelo `window.bancada`: aplicou o exemplo e foi aos quadros 8, 11 e 9. Comandos inválidos devolvem erro sem mudar nada. Os rastros seguem as lâminas para a frente e para trás, sem erro no console.

**Revisão do QA (2026-12-10).** As contas do rastro estão certas, e a lâmina é idêntica à definição do jogo.

O QA pediu, e foi corrigido:
- "regra" dizia "como o jogo faz hoje" para algo que o jogo não faz;
- os validadores da página e do servidor divergiam (fim de linha, tipos, `903.0`, contagem de caracteres);
- o formato não tolerava blocos futuros;
- faltava proteção contra nomes de dispositivo do Windows e contra gravar por cima sem perguntar;
- os comandos de automação deixavam o estado pela metade.

Anotado, sem correção:
- a força da fita na bancada não é o brilho do jogo;
- a fita fica no espaço do herói, e no jogo fica no mundo;
- o rótulo da trilha fica apertado sobre a faixa.

**Não conferido:**
- o rastro no Godot (fica para a E4);
- outras armas além da 903;
- celular;
- a resposta 500 do servidor para erro inesperado, que não foi provocada.

**Espera o Diretor.** Nada bloqueia a E2. Ficam com ele os limites provisórios de efeito, a decisão futura sobre o Playwright e o commit: as #201 a #204 ficam sem commit, por ordem dele.
