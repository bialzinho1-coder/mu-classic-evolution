# Evolução da bancada como produto (hipótese estratégica, 2026-12-10)

> **Hipótese estratégica registrada a pedido do Diretor; nada aqui é decisão de implementação; a prioridade é a bancada resolver os problemas reais dos jogos dele.** Registro: #207. Só as regras baratas da seção 3.2 passam a valer para código novo; produto, MCP, refatoração ou empacotamento não começam sem nova ordem dele.

Palavras do Diretor que valem como regra: "Não quero iniciar agora o desenvolvimento de uma plataforma comercial. Quero apenas evitar decisões arquiteturais que impeçam essa evolução." … "Transformar somente workflows comprovadamente funcionais em padrões reutilizáveis." … "Não aumentar desnecessariamente a complexidade do projeto para atender a necessidades comerciais que ainda não foram validadas."

Inventário lido do código em 2026-12-10, com a rodada 8 (ciclo, versões, captura) sendo escrita por outro agente: cito o arquivo, não a linha.

## 1. Visão de longo prazo

Hoje: uma ferramenta local (`Tools/Bancada/`, plano #204) para ver, medir, compor efeitos e aprovar as animações do herói deste jogo. Se, usada nos jogos do Diretor, ela se mostrar eficiente, confiável e reutilizável (critérios na seção 9), ele avaliará torná-la produto para desenvolvedores indie e iniciantes. Até lá, ela é ferramenta interna.

## 2. Possibilidades de reutilização (em ordem de custo)

1. **Outro personagem deste jogo** (as outras classes): já pede tirar nomes de clipe e a montagem de arma fixos (seção 3.1).
2. **Outro jogo do Diretor feito em Godot com esqueleto de nomes iguais**: pede o "arquivo do projeto" (caminhos, escala, regras lidas).
3. **Outro jogo com outro esqueleto ou outra engine**: pede mapa de ossos e um formato de composição lido por outro adaptador.
4. **Usuário de fora**: pede tudo acima, mais instalação, documentação e licenças limpas (seção 8).

## 3. Arquitetura modular

### 3.1 Inventário de acoplamento (o que é núcleo e o que é deste jogo)

Contagem por arquivo (`wc -l`, 2026-12-10, 8.752 linhas de código da bancada, sem os testes; feita durante a rodada 8: depois dela entraram `pagina/automacao.js`, 283 linhas, misturado, e `monstros.mjs` cresceu para 188, específico; as proporções mudam pouco): **núcleo genérico ~2.870 linhas (33%)**, **misturado ~5.460 (62%)**, **específico do jogo ~420 (5%)**. "Misturado" é quase sempre conta genérica com poucos valores do jogo embutidos; o acoplamento real está concentrado em poucos pontos, mas eles estão no caminho de tudo (todo carregamento passa pelo herói deste jogo).

| Grupo | Arquivos | Por quê |
|---|---|---|
| **Núcleo genérico** | `pagina/glb.js` (leitor de glTF/GLB e pele), `alvo.js` (cilindro e distância), `rastro.js` (fita e diagnóstico pelo tempo do clipe), `trilhas.js`, `vfx.js`, `editores.js`, `video.js` (painel lado a lado/sobreposto), `ciclo.js`, `versoes.js`, `efeitos_registro.js`; `composicoes.py` (gravar, validar, histórico) e `medidas.py` (referências) | nenhum valor do jogo, a não ser a escala que importam de `ancoras.js` |
| **Misturado** | `pagina/contas.js`, `golpe.js`, `composicao.js`, `ancoras.js`, `esqueleto.js`, `malha.js`, `rajada.js`, `perfis.js`, `golpe_tela.js`, `app.js`, `index.html`; `cli.mjs`, `composicoes.mjs`, `servir.py`, `videos.py` | contas genéricas com nomes de osso, nomes de clipe, escala, padrões ou caminhos deste jogo (tabela abaixo) |
| **Específico do jogo** | `pagina/montagem.js` (tradução de `Game.Weapons.cs` e `WeaponLooks.cs`), `monstros.mjs` (raio dos monstros de Lorencia lido de `Game.cs` e `MonsterCatalog.cs`), `carregar.mjs` (caminhos do herói); dados: `perfis/regras_do_jogo.json`, `composicoes/AttackDual_903_903.json`, `referencias/medidas/`, `referencias.json`, `aprovacoes.json`; `testes/referencia.py` (roda os scripts de Blender da equipe) | só fazem sentido neste jogo |

Pontos de acoplamento, onde estão e o que seria preciso para virarem "configuração do projeto":

| Ponto | Onde | Para virar configuração |
|---|---|---|
| **1. O servidor lê o jogo direto** | `servir.py` (índice): `Client/Assets/Models/hero_knight.glb`, `aparencia.json`, `hero_knight.pegadas.json`; expressões regulares sobre `ItemCatalog.cs`, `WingShieldRules.cs`, `DualWieldRules.cs`, `AnimationRules.cs`, `MovementRules.cs` | um arquivo de projeto com os caminhos e uma etapa de "exportar regras" do jogo para JSON; ler código-fonte C# por expressão regular quebra quando o código muda de forma |
| **2. Montagem do herói armado** | `pagina/montagem.js` (posturas, mão esquerda, escudo, ids de item) | interface "montador" por projeto; este módulo vira o montador deste jogo |
| **3. Nomes de osso (Mixamo)** | `contas.js`, `golpe.js` (`JUNTAS_PICO`, `JUNTAS_POSE`), `esqueleto.js`, `ancoras.js`, `malha.js`, `composicao.js` (âncora sem o prefixo `mixamorig:`) | mapa de ossos do projeto (papel → nome: quadril, coxa esquerda, mão direita…) |
| **4. Nomes de clipe e posturas** | `golpe.js` (`ehGolpe` = `Attack…`/`Skill…`; `ehLaco` = `Idle…`/`Walk…`/`Run…`), `perfis.js` (`idleDaPostura`, `aplica_a.clipes`), `contas.js` (`LIMITES.marcha` por Walk/Run), `cli.mjs` (`alcance` varre `Attack…` e `Skill…`) | tipo do clipe declarado no projeto (golpe, laço, transição) em vez de deduzido do nome |
| **5. Escala, eixos e alvo** | `ancoras.js` (`ESCALA` 1,8), `contas.js` (`CM` = 1,8 × 100) **e** `esqueleto.js` (`CM` = 180): a mesma escala definida em três lugares; eixos +X frente, +Y cima (composição); `composicao.js` (`ALVO_JOGO` 2,0 m, altura 1,8, raio 0,3); padrão da rajada copiado de `SkillEffects.Burst` | escala e eixos num lugar só, no arquivo de projeto; alvo e padrões de efeito no perfil |
| Outros | `rajada.js` (`tamanho_max` = 15% de 1,8 m); `cli.mjs` (armas 903/904 de exemplo, `AttackRange`/`ChaseSlack`); `videos.py` (pasta padrão de vídeos de referência deste jogo, fora do git); limites de marcha e de malha calibrados neste herói; `testes/referencia.py` usa `numpy` e os scripts de `Tools/Blender/heroi/` | perfil e regras do projeto |

**Valores do jogo que entraram em código na rodada 8 (Entrega 3, #208)**, contra as regras da §3.2 (a #207 foi registrada quando a rodada 8 já estava sendo escrita):

| Onde | O que ficou em código | Para virar configuração |
|---|---|---|
| `monstros.mjs` | caminhos fixos de `Client/Scripts/Game.cs`, `Client/Scenes/Game.tscn` e `Server/.../MonsterCatalog.cs`; leitura por expressão regular de `Looks`, `Variants`, `ClickLayer`, do `StaticBody3D` do monstro e do nó `Player` (`CharacterBody3D`); a lista `LorenciaAreas`; o corpo tirado do 1º quadro do clipe `Idle` | a regra 2 da §3.2 foi seguida em parte: as distâncias e o fator 2,1 foram para `perfis/regras_do_jogo.json` v2 (com teste contra o `Game.cs`); os caminhos, os nomes de classe e de nó, a área e o clipe ficariam num arquivo de projeto, ou o jogo exportaria a tabela de monstros em JSON |
| `pagina/automacao.js` | a folha de quadros procura o acerto pela chave da métrica `regra.acerto_antes_do_corte` (regra deste jogo) | o acerto como campo próprio das fases, não achado pelo nome de uma regra |

**Acoplamento novo da Entrega 4 (#210):** (1) **adaptador C# dentro do cliente do jogo** (`Client/Scripts/Effects/Composicao/`, ~1.000 linhas; nada no jogo o chama ainda): o formato da composição deixa de ser só da bancada e passa a ser contrato com o jogo; mudar o formato agora pede mudar os dois lados; (2) **a mesma conta em duas linguagens** (JavaScript na bancada, C# em `CompositionMath.cs`): sorteio, nascimento e posição das partículas, fita, âncoras, projeção; amarradas por `testes/validar_godot.mjs` e `Tools/Efeitos/TesteComposicao/` (16 grupos de números); sem esses testes, as duas divergiriam em silêncio; (3) o contrato bancada × Godot é genérico no formato (`formato`/`versao`, eixos e unidades declarados), mas o pedido traz o `nome_no_jogo` e a regra do acerto deste jogo, e o diagnóstico de chaves usa a convenção de nomes do Godot para ossos Mixamo (`pagina/chaves_godot.js`); (4) roteiros de teste do lado Godot em `Tools/Efeitos/` (`AjudanteComposicao.cs`, `composicao_godot.gd`, `chaves_do_clipe.gd`) presos à cena e ao herói deste jogo. Para um produto, o adaptador seria o ponto de integração com Godot; para outra engine, seria preciso outro adaptador com a mesma conta e o mesmo teste.

O que a rodada 8 fez a favor do núcleo: formatos novos com `formato` e `versao` (`bancada-perfil-efeito`, `bancada-correcoes`, `bancada-historico`, `bancada-alteracoes`, `bancada-monstros`); todo comando com `--json` devolve `{ ok: false, erro }` no erro; `efeitos_registro.js`, `ciclo.js` e `versoes.js` são contas puras sem valor do jogo; os limites de efeito saíram do código para o perfil.

**Franqueza sobre o tamanho:** nada da bancada roda hoje sem o herói deste jogo e sem o código-fonte do jogo ao lado. As contas, porém, são puras e quase todas recebem o dado pronto: separar o jogo é sobretudo trocar ~5 pontos de entrada (caminhos, montador, mapa de ossos, tipo de clipe, escala), não reescrever as contas. Estimativa de esforço: **não medida**.

### 3.2 O que fazer agora (regras baratas para código novo)

Valem a partir da #207 para o que for escrito daqui em diante; não pedem mexer no código que já existe.

1. **Valor do jogo novo entra em arquivo de perfil ou de regras** (`perfis/`, `regras_do_jogo.json`), com `fonte` e `provisorio`, não dentro de módulo de contas.
2. **Módulo de contas puro não lê arquivo do jogo**: recebe o dado pronto (como `golpe.js`, `alvo.js`, `rastro.js` já fazem). Quem lê o jogo é o carregador (`servir.py`, `carregar.mjs`, `monstros.mjs`).
3. **Todo formato novo nasce com `formato` e `versao`** (como composição 1.1 e `bancada-medidas` v2), e quem lê recusa versão maior que a sua com mensagem clara.
4. **Todo comando novo de linha de comando tem `--json`** e sai com código 0/1 como os de `cli.mjs`; todo comando novo de `window.bancada` devolve `{ok:false, erro}` em vez de estourar.
5. **Constante de escala, eixo ou nome de osso nova não é redefinida**: importa de um lugar só (hoje `ancoras.js` `ESCALA`). A tripla definição atual (`ancoras.js`, `contas.js`, `esqueleto.js`) fica anotada; unificar só quando se mexer nesses arquivos.
6. **Caminho do jogo novo fica em um carregador**, nunca espalhado por módulos.
7. **Nenhum material do jogo entra em `Tools/Bancada/`** além dos JSON de dados do jogo (composições, referências, aprovações), que já são marcados como do jogo.

### 3.3 O que NÃO fazer agora, e o gatilho de cada um

| Não fazer agora | Gatilho que justificaria |
|---|---|
| Refatorar para "projeto" configurável (arquivo de projeto, mapa de ossos) | a bancada precisar servir a um **segundo personagem com outro esqueleto** ou a um **segundo jogo do Diretor** |
| Empacotar, instalador, versão sem o repositório | um usuário que não é o Diretor precisar rodar (critério 9.4) |
| Servidor MCP | um agente precisar de algo que `cli.mjs --json` e as rotas HTTP não dão (seção 5) |
| Interface para terceiros, contas de usuário, nuvem | os critérios da seção 9 cumpridos e decisão do Diretor |
| Tirar o three.js da rede (vendorizar) | uso sem internet ou produto (seção 7) |
| Suporte a FBX ou a outra engine | um jogo do Diretor que não use glTF/Godot |

## 4. Estratégia futura de Skills

O que existe: 36 skills em `.claude/skills/` (23 de conhecimento, 13 de procedimento; `Documentation/Skills/CATALOGO.md`), no formato de `Documentation/Skills/MODELO_DE_SKILL.md`. As mais perto da bancada: `personagem-3d` (pose, medir antes de mostrar, entrega) e `game-feel-juice` (impacto, sensação de combate). **Nenhuma skill cita a bancada hoje.**

Candidatas futuras (o Diretor pediu para avaliar): animação, VFX, rigging, combate, game feel, technical art, otimização e integração com Godot. Algumas já têm skill parcial (`game-feel-juice`, `combat-design`, `personagem-3d`); as demais não existem.

**Regra:** só vira Skill o workflow com **registro de produção** (`PRODUCTION_LOG.md`) que prove que funciona e com **aprovação do Diretor**. Documentação de cada workflow pelo modelo `WORKFLOW_TEMPLATE.md` (os doze campos dele). **Hoje: nenhum workflow da bancada está aprovado**; quatro candidatos estão listados no modelo.

## 5. Possibilidade de integração MCP

"Não criar um servidor MCP completo antes de validar a necessidade." O que já existe e seria a base:

| Função de hoje | Onde | Como seria exposta (sem projetar o servidor) |
|---|---|---|
| Estado, escolher clipe e armas, ir a quadro, tocar, parar | `window.bancada` (`estado`, `escolherClipe`, `escolherArmas`, `irParaQuadro`, `irParaFracao`, `tocar`, `parar`) | ferramenta "abrir clipe" e "ir a quadro" (precisa da página aberta) |
| Aplicar e ler composição; avisos | `window.bancada` (`aplicarComposicao`, `composicaoAtual`, `avisos`) | ferramenta "diagnosticar composição" |
| Medir golpe; comparar com referência | `window.bancada` (`medidas`, `compararCom`); `cli.mjs medir`, `comparar`, `alcance` (`--json`) | ferramentas "medir" e "comparar" (já sem tela) |
| Gravar referência; ciclo, versões, diferença, restaurar (rodada 8) | `cli.mjs gravar-referencia`, `ciclo`, `versoes`, `diferenca`, `restaurar` | ferramentas de escrita, com a trava "autorizado pelo Diretor" |
| Ler e gravar composições, referências, perfis, versões, aprovações, capturas | rotas HTTP de `servir.py` (só em 127.0.0.1:8766) | recursos e ferramentas de leitura/escrita |
| Formatos | composição 1.1; `bancada-medidas` v2; `bancada-perfil` v1; `regras_do_jogo.json` | esquemas publicados |

Falta para isso ser estável: **contrato de erro único** (hoje `{ok:false, erro}` na página, código de saída na linha de comando e código HTTP no servidor, cada um do seu jeito); **versão da interface** (os formatos têm versão, os comandos não); **documentação de referência** dos comandos fora do `LEIA.md` narrativo; comandos de página que dependem de navegador aberto.

## 6. Requisitos para independência de projetos

1. Arquivo de projeto: caminhos do modelo, das armas, das regras exportadas; escala; eixos.
2. Mapa de ossos por papel (seção 3.1, ponto 3).
3. Tipo de clipe declarado (golpe, laço), não deduzido do nome.
4. Montador de equipamento como módulo do projeto (hoje `montagem.js`).
5. Regras do jogo exportadas para JSON pelo próprio jogo, em vez de lidas do C# por expressão regular.
6. Perfis e limites só em arquivos do projeto, cada um com fonte.
7. Testes do núcleo que rodem com um modelo de exemplo livre (hoje todos usam o herói deste jogo).

## 7. Riscos técnicos

| Risco | Situação hoje |
|---|---|
| three.js carregado da rede (jsDelivr, 0.170.0, `pagina/index.html`) | sem internet a página não abre; versão fixa, mas depende do CDN |
| Fidelidade bancada × Godot | **validada em números uma vez** (E4, #210: AttackDual, 1×, câmera do pedido, cópia de teste): 38 dentro, 15 fora; a diferença vinha de chaves que a importação do Godot retirou do clipe (#211). Aparência, mistura de clipes, velocidade ≠ 1× e outros clipes não comparados |
| A importação muda a animação | o otimizador de animação do importador do Godot tirava chaves (27 076 de 38 943 guardadas nos 34 clipes do herói; até 10,7 cm na ponta). Desligado no herói pela #211 (0,00 cm); monstros e NPCs seguem com ele ligado, sem medida. A bancada lê o `.glb`, o jogo lê o importado: as duas podem diferir sem ninguém ver, a não ser pelo diagnóstico de chaves (`cli.mjs chaves-heroi`) |
| Acoplamento a esqueleto Mixamo e nomes de osso | seção 3.1 |
| Uso real estreito | um personagem (Dark Knight), armas 903 e 904, um golpe medido a fundo (AttackDual) |
| Limites e perfis provisórios | nenhum valor aprovado (#206) |
| Operação dependente de agente de IA | o ciclo e as medidas foram usados por agentes; um humano sozinho não foi testado |
| Formatos de fora | só glTF/GLB; FBX e outros não |
| Leitura de C# por expressão regular | `servir.py`, `monstros.mjs`: quebra em silêncio ou com erro se o código do jogo mudar de forma |
| Testes que escrevem nos arquivos reais | rodada 8: um teste HTTP dividiu a porta 8767 com o servidor da página (Windows) e gravou na composição real, no `aprovacoes.json` e numa captura; desfeito, sem cópia byte a byte para provar. Os testes agora param com a porta ocupada; o `servir.py` de verdade ainda pode dividir a porta |
| Trava de aprovação sem autenticação | é proteção contra acidente; num produto com mais de um usuário, precisaria de controle de acesso |
| Memória da máquina | o Blender não abriu com o jogo aberto (#203); bancada, jogo e Godot juntos não foram medidos |
| Navegador | só testado no navegador embutido e na máquina do Diretor; celular não |

## 8. Questões de licenciamento

**Não é parecer jurídico** (skill `.claude/skills/ip-independence`: sinaliza risco, não decide). Regra do Diretor: "Não incluir automaticamente em um futuro produto comercial personagens, animações, modelos, texturas ou outros materiais sem autorização de redistribuição."

| Grupo | Item | Licença / situação | Fonte |
|---|---|---|---|
| **Genérico da ferramenta** (candidato a produto) | código de `Tools/Bancada/` (seção 3.1, núcleo) | escrito no projeto; a licença do código do projeto **não está definida** neste levantamento | — |
| De terceiros | three.js 0.170.0 (+ `GLTFLoader`, `OrbitControls`), pela rede | **MIT** ("Copyright © 2010-2024 three.js authors") | `LICENSE` na tag r170 do repositório oficial; `Documentation/TERCEIROS.md` |
| De terceiros | Python: só biblioteca padrão em `servir.py`, `composicoes.py`, `medidas.py`, `videos.py` e nos testes de servidor; `testes/referencia.py` usa `numpy` (licença não conferida nesta leva) | biblioteca padrão do Python (licença PSF, não conferida nesta leva) | imports lidos |
| De terceiros | Node: só módulos `node:` (`fs`, `path`, `url`, `child_process`) | licença do Node não conferida nesta leva | imports lidos |
| De terceiros (do jogo, não da ferramenta) | Godot | **MIT** | godotengine.org/license |
| De terceiros (do jogo) | .NET | não conferida nesta leva | — |
| **Proprietário do Diretor** | herói, armas, escudos, texturas, animações geradas, clipes, composições e referências deste jogo | arte própria (pipeline #143); a parte gerada por ChatGPT e Tripo segue **"a conferir com os termos do serviço"** para redistribuição num produto (os termos foram lidos em 2026-12-05 para uso no jogo: `Documentation/Workflows/PIPELINE_DE_ARTE.md`) | — |
| Só estudo, nunca redistribuir | animações da Quaternius (`Research/SoEstudo/`, #181) | licença não resolvida; vale a mais restrita | `TERCEIROS.md` |
| Nunca redistribuir | vídeos de referência do MU gravados pelo Diretor (fora do git) | conteúdo de jogo comercial de terceiros | `REFERENCE_LIBRARY.md` |
| Só leitura | OpenMU (MIT), `Research/OpenMU` fora do git | referência de leitura; nada copiado para a bancada | `TERCEIROS.md` |

Para um produto: só o grupo "genérico" entra; exemplos teriam de usar modelo de licença livre (CC0) ou feito para isso; nomes e marcas do MU nunca (`ip-independence`).

## 9. Critérios para considerar a ferramenta comercialmente viável

**Todos são PROPOSTA para o Diretor ajustar.** Cenário de mercado, concorrentes e preço: **não pesquisados**.

1. **Uso comprovado:** pelo menos 3 workflows com registro de produção (`PRODUCTION_LOG.md`) e aprovados pelo Diretor, em **pelo menos dois jogos diferentes dele**.
2. **Independência:** a bancada mede e compõe um personagem que não é o herói deste jogo (outro esqueleto) **sem mudar código do núcleo**, só arquivos de projeto.
3. **Fidelidade:** comparação bancada × Godot feita (Entrega 4) com a diferença medida e dentro de uma tolerância que o Diretor aprovar, para tempo, posição e escala.
4. **Autonomia de uso:** uma pessoa que não é o Diretor nem a equipe de agentes produz um resultado seguindo só a documentação, e o tempo e as dúvidas dela ficam registrados.
5. **Ganho medido:** pelo menos um workflow com linha de base (o mesmo trabalho feito sem a bancada) e ganho de tempo ou de iterações registrado.
6. **Licenças limpas:** inventário da seção 8 fechado, sem item "não conferido" no grupo genérico e sem material do jogo no pacote.
7. **Estabilidade:** formatos com versão e leitura de versões anteriores testada; contrato de erro único (seção 5).
