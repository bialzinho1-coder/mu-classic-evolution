# Referência da rodada #167 (Lorencia): NPCs, forja do Hanzo, terreno, mato e água

Autor: mu-game-designer. Data: 2026-12-06.

## 0. Aviso de método (leia primeiro)

- Fontes de **texto** sobre a aparência dos NPCs, o terreno e a água de Lorencia clássica **não existem** nas páginas que consegui ler (guia oficial Webzen, muonlinefanz, wikis de servidor, StrategyWiki bloqueado com 403). As páginas têm só uma imagem, que a minha ferramenta de leitura não enxerga. Por isso quase tudo abaixo é **Hipótese** (memória do jogo + o que o projeto já registrou). Onde há fonte, está marcado **Confirmado**.
- O projeto já tinha chegado à mesma conclusão: `LORENCIA_ART_DIRECTION.md` ("Cores, materiais, formato dos telhados, piso da praça: Não encontrado") e `LORENCIA_OBJETOS_POR_LUGAR.md` (grama: "Hipótese").
- Recomendação: o Diretor, que conhece o MU, olha a lista e corrige antes de gastar crédito na Tripo. Uma frase dele vale mais que esta pesquisa. A equipe 3D pode ver as imagens públicas como referência (permitido), eu não pude.

## 1. NPCs sem modelo

Alturas: o herói tem cerca de 1,75 m; NPC humano adulto 1,70 a 1,80 m (Hipótese de proporção, a do projeto).

Fatos do servidor (`ShopCatalog.cs`, coordenadas internas divididas por 8 dão o tile): Guardião do Baú ids 3 (146,110), 13 (147,145) e 7 (Noria); Treinador `PetRules.TrainerNpcId` (128,120); Marlon `QuestRules.MarlonNpcId` (138,131); **Guarda do Caos id 41** (`ChaosCastleRules.NpcId`), em (150,120), `NpcKind.ChaosCastle`.

### 1.1 Guardião do Baú (Safety Guardian)

- Original: guarda o depósito; "Safety Guardian é uma área de armazenamento seguro, o Vault; cobra uma pequena taxa em Zen" (**Confirmado**, https://muonlinefanz.com/tools/npc/data/npcdb/Safety%20Guardian.php). Fica ao lado de uma casa-forte, olhando para a praça (OpenMU, já em `LORENCIA_OBJETOS_POR_LUGAR.md`).
- Aparência: **Não encontrado em texto.** Proposta (**Hipótese**): homem de meia-idade, forte, de barba curta grisalha, capacete aberto de ferro e armadura de couro e placas escuras, manto curto marrom, chaveiro grande no cinto; postura firme, mãos à frente. Cores: ferro quase preto, couro `#6E4729`, detalhe dourado fosco nas fivelas. A função (guardar bens) pede chaves, não arma; sem arma na mão deixa claro que não é o guarda de portão.
- Altura: 1,75 m.
- Prompt Tripo:
  > Single stylized dark-fantasy vault keeper, a stocky middle-aged man with a short grey beard, wearing an open iron helmet, dark leather armor with iron shoulder plates and a short brown cloak, a large ring of iron keys hanging at his belt, both arms held slightly away from the body in an A-pose, standing upright and straight, hand-painted texture, MU Online classic proportions, no base, no scenery, no weapon.

### 1.2 Treinador dos pets do Dark Lord

- Original: **Pós-clássico no OpenMU**: só existe em Season 6, id 226, em (122,110) (**Confirmado**, `Research/OpenMU` `VersionSeasonSix/Maps/Lorencia.cs`, via `LORENCIA_REFERENCE_RESEARCH.md` seção 2). Guias de servidor o chamam de "Trainer" que cria e melhora Guardians/pets (parte da mesma busca web, Hipótese quanto à versão). É decisão #82, então fica, mas **não há aparência a imitar**.
- Aparência (**Hipótese**, invenção do projeto): domador de bichos, homem magro de uns 40 anos, couro marrom-avermelhado, colete com bolsos, luva grossa de falcoeiro no braço esquerdo, bolsa de ração no cinto, cabelo preso, um cordão com penas pretas (liga ao corvo do Dark Lord). Cavalo e corvo não vão no modelo, são os pets.
- Altura: 1,72 m.
- Prompt Tripo:
  > Single stylized dark-fantasy beast trainer, a lean man of about forty with tied-back dark hair, wearing a reddish-brown leather vest with pouches, a thick leather falconer glove on the left forearm, a feed bag and a cord of black feathers at his belt, arms slightly away from the body in an A-pose, standing upright, hand-painted texture, MU Online classic proportions, no base, no scenery, no animals.

### 1.3 Marlon (missões de herói)

- Original: **Confirmado** que é um guarda continental que trabalha para a Igreja de Devias, em Lorencia (135-137, 87-90), Devias, Noria e Atlans (https://muonlinefanz.com/tools/npc/data/npcdb/Marlon.php; https://devilzmu-red-wiki.pages.dev/game-guides/marlon-quest). Uma fonte fraca de busca diz "guarda usando set +7" (**Hipótese**, não consegui abrir a página que diz isso). No OpenMU só aparece em Season 6, em (136,88) (`LORENCIA_REFERENCE_RESEARCH.md`). A quest Hero Status existe desde o 2nd class, então o NPC é plausível no 99i (**Hipótese**).
- **Posição do projeto difere do original:** (138,131) fica **dentro da praça, atrás da fonte**; o original é na saída norte, fora (136,88). O crítico da #165 já apontou Marlon escondido atrás da asa da fonte. Recomendo ao Diretor (decisão dele, mexe em posição de NPC) mover para perto de (136,92), no corredor norte, como no original.
- Aparência (**Hipótese**): guarda-sacerdote da Igreja. Homem de 35 a 45 anos, cota de malha curta e peitoral de aço polido, tabardo branco-acinzentado com cruz dourada no peito (Igreja de Devias), capa curta azul-escura, cabelo curto castanho, rosto sério. Mão direita no cabo da espada embainhada, esquerda livre.
- Altura: 1,80 m.
- Prompt Tripo:
  > Single stylized dark-fantasy church guard, a serious man in his forties with short brown hair, wearing a steel breastplate over chainmail, a grey-white tabard with a small golden cross on the chest and a short dark-blue cape, a sheathed sword at his hip, arms slightly away from the body in an A-pose, standing upright and straight, hand-painted texture, MU Online classic proportions, no base, no scenery.

### 1.4 Guarda do Caos (id 41)

- Original: **não existe NPC de entrada do Chaos Castle.** Entra-se clicando na Armadura do Guardião (Armor of Guardsman) quando o relógio abre (**Confirmado**, https://muonline.webzen.com/en/gameinfo/guide/detail/119: "To enter the Chaos Castle left click the [Armor of Guardsman] when the timer indicates opening"; "You don't enter through an NPC"). O "Guardsman" da busca é o NPC do Castle Siege em Vale de Loren (84-86, 60), outro NPC.
- **Contraria o título "como no original" da decisão #102**: o Guarda do Caos é invenção do projeto. Não bloqueia nada, mas deve ser registrado como adição (propor ao Director; não é categoria A por si só, mas é decisão de design de mecânica).
- Aparência proposta (**Hipótese**, projeto): o mesmo guarda de portão de Lorencia (Berdysh, alabarda) com o visual do set Guardsman. Armadura pesada de placas cinza-escuro com detalhes vermelho-sangue, elmo fechado com crista, ombreiras grandes, manto curto vermelho escuro; sem alabarda, no lugar um selo/placa de ferro na mão. Postura rígida, de sentinela. Cor de assinatura: ferro `#3A3A3F` e vermelho `#7A2A24`, para ler "Caos" sem ficar demoníaco.
- Altura: 1,85 m.
- Prompt Tripo:
  > Single stylized dark-fantasy castle guardsman in heavy dark-grey plate armor with blood-red trim, a closed crested helmet, large pauldrons and a short dark-red cloak, holding a small iron seal plate in the right hand, arms slightly away from the body in an A-pose, standing upright and rigid, hand-painted texture, MU Online classic proportions, no base, no scenery, no halberd.

### 1.5 O que sai do pedido

- O modelo do Guardião do Baú serve para 3, 13 e 7 (ok). Noria usa o mesmo, só muda a posição.
- Marlon e Treinador são Season 6 no original; a regra "seguir a aparência do NPC original" **não tem o que seguir** neles. O que vale é a decisão #82/#87 e o estilo do projeto.

## 2. Hanzo forjando

- Fontes: **Não encontrado** (nenhuma descrição textual de animação do Hanzo; pesquisei guias Webzen, muonlinefanz e wikis). O que segue é **Hipótese**: memória de que Hanzo martela uma peça em loop enquanto ninguém fala com ele, mais o que o desenho da ferraria do projeto já tem (`LORENCIA_OBJETOS_POR_LUGAR.md` seção 2: forja de pedra, bigorna sobre toco, tina de água, bancada com lâminas; `LORENCIA_CONCEPT_BRIEFS.md` linha 235).
- Para a animação ser "como no MU": poucos quadros-chave, golpe pesado, o corpo parado nas pernas (ver memória do projeto sobre pose ereta e golpe que segura a pose).

Ciclo proposto, loop de **4,0 s** (Hipótese; ritmo ajustável):

| Passo | Tempo | O que acontece |
|---|---|---|
| 1. Posição | 0,0 | De pé ao lado da bigorna, pernas afastadas, tronco inclinado 15 graus; mão esquerda segura a lâmina (tenaz) sobre a bigorna; martelo na direita |
| 2. Subida | 0,0 a 0,7 | Braço direito sobe com o martelo até acima do ombro; tronco levemente para trás |
| 3. Golpe 1 | 0,7 a 0,9 | Martelo desce rápido e bate; **segura a pose 0,2 s**; faíscas (burst de 6 a 10 pontos laranja), som de martelo |
| 4. Subida curta | 0,9 a 1,4 | Sobe menos (meia altura) |
| 5. Golpe 2 | 1,4 a 1,6 | Bate de novo, faíscas menores, som |
| 6. Subida curta | 1,6 a 2,1 | Idem |
| 7. Golpe 3 | 2,1 a 2,3 | Terceira batida, faíscas |
| 8. Pausa | 2,3 a 3,3 | Levanta o olhar, apoia o martelo no ombro, vira a lâmina com a tenaz; leve respiração |
| 9. Retorno | 3,3 a 4,0 | Volta à posição 1 |

Ritmo: três batidas em 1,4 s, depois pausa (padrão "tum tum tum ... "), em vez de metrônomo; mais natural e fácil de ler à distância. **Mão do martelo: direita (Hipótese)**; destro é o padrão e a tenaz na esquerda deixa a leitura clara. Um frame extra de "estrela" na lâmina em brasa a cada batida: a cor da lâmina vai de laranja `#FF7A1A` (recém-saída) a vermelho `#B8321A` perto do passo 8.

Quando o jogador fala com ele (Hipótese): para de martelar, apoia o martelo na bigorna, vira o corpo para o jogador (1 s), mãos abertas, postura de atendimento. Ao fechar a loja volta ao passo 1. O som de martelo para durante a conversa.

Objetos de cena:

| Objeto | Tamanho | Observação |
|---|---|---|
| Martelo de ferreiro | cabo 0,55 m, cabeça 0,18 m | Na mão direita; modelo do Hanzo já o segura |
| Tenaz | 0,5 m | Mão esquerda, só durante o loop |
| Bigorna sobre toco | bigorna 0,6 x 0,25 x 0,3 m sobre toco de 0,5 m | Já planejada no cenário; Hanzo se posiciona nela |
| Lâmina em brasa | 0,7 m | Malha com emissão laranja, troca de cor ao longo do ciclo; fica sobre a bigorna |
| Faíscas | partículas, vida 0,4 s | 6 a 10 por batida, laranja a amarelo, caem com gravidade e somem |
| Forja de pedra com brasas | 2 x 1,5 x 1,2 m | Luz laranja pulsando (OmniLight, variação 15% a 2 Hz); atrás do Hanzo |
| Tina de água | 1 m x 0,6 m | Perto da bigorna; o vapor sai quando a lâmina "resfria" (opcional, depois) |
| Bancada com lâminas e martelos | já existe | Sem animação |
| Som | martelo em ferro (3 variações), brasa crepitando em loop baixo | Volume cai com a distância (raio ~12 m) |

Observação: o Hanzo atual deve ser **reanimado** (rig e esqueleto do modelo já existente); isso é tarefa do 3D, não da Tripo por texto. Confirmar com o técnico se a malha dele permite o braço acima do ombro sem atravessar o avental.

## 3. Terreno de fora e chão da cidade

- Fontes: **Não encontrado** em texto, nenhuma descrição de texturas do clássico. Tudo **Hipótese**, e a memória aponta: fora da muralha, planície de grama com manchas de terra batida; dentro, calçamento de pedra cinza com trilhas de terra nas ruas; árvores altas na borda (já em `arvores.json`). **Confirmado** só o que `LORENCIA_REFERENCE_RESEARCH.md` S6/S9 dizem: "planície de grama ampla", "árvores altas e grama farta", clima de chuva.
- Decisões já aprovadas que valem: #121/#122 (grama verde fechado com tufos `#4D6B33`, calçamento `#5C574F`).
- **Água de fosso** é decisão #141 (hipótese declarada do projeto). Se o Diretor confirmar de memória que no original não há fosso, é dele a decisão.

### 3.1 Chão da cidade (rodada: "terminar as texturas")

`chao_cidade` do `bloqueio.json`: praça (111-156 x 105-150) mais os quatro corredores. Proposta (**Hipótese/Proposta**):

| Zona | Textura | Cor | Observação |
|---|---|---|---|
| Praça central e entorno da fonte | Lajes grandes irregulares, juntas escuras | `#5C574F` com variação +-8% | Desgaste mais claro no centro |
| Ruas entre construções | Pedra menor, em leque ou fileiras | `#57524A` | Trilha de terra batida `#6B5A45` no eixo |
| Corredores dos portões | Lajes compridas, juntas retas | `#5C574F` | Sentido da caminhada |
| Pátio do bar, ferraria e baús | Terra batida com lajes soltas | `#6B5A45` | Marca onde se trabalha |
| Pé da muralha e das paredes | Faixa de musgo e terra, 0,5 m | `#4A5238` | Sem grama alta |
| Margem do fosso (faixa entre muralha e água) | Pedra cinza-clara com terra | `#787369` | Hoje é cor lisa; precisa de textura (roadmap linha 124) |

Regra: no máximo 3 a 4 materiais misturados por máscara; sem brilho (regra de material fosco da direção de arte).

### 3.2 Mato e folhas do terreno de fora

| O quê | Onde | Densidade | Tamanho | Cor | Entra agora? |
|---|---|---|---|---|---|
| Textura de grama com variação (3 tons) | Todo o campo fora da faixa do fosso | 100%, com manchas | n/a | `#4D6B33`, `#5A7A3A`, `#3F5A2B` | **Sim** |
| Manchas de terra | Caminhos de monstro, pé de árvore, saída dos corredores | 8 a 12% da área | 2 a 6 m | `#6B5A45` | **Sim** |
| Tufos de grama (cards cruzados) | Campo, perto das árvores e das pontes; nunca na ponte nem no calçamento | 1 tufo por 1 a 1,5 m2, só a 30 m do herói (cai a zero longe) | 0,25 a 0,45 m de altura | `#5A7A3A` com ponta `#7A9444` | **Sim**, com balanço leve no vento (shader) |
| Arbustos baixos | Margem do fosso e pé das árvores | 1 por 25 m2 | 0,6 a 0,9 m | `#3F5A2B` | Depois |
| Flores pequenas | Pontos soltos do campo | 1 por 40 m2 | 0,15 m | amarelo `#D9B84A`, branco `#E6E0CC` | Depois (Hipótese: no MU pouco usado) |
| Folhas caídas | Sob as árvores altas | Decal 1 a 2 m ao redor do tronco | 0,1 m | `#8A5A2B`, `#6E4729` | Depois |
| Pedras pequenas | Perto de rochas | 1 por 60 m2 | 0,2 a 0,4 m | `#787369` | Depois |
| Mato dentro da cidade | Só no pé da muralha | Poucos | 0,2 m | `#4A5238` | Não (a direção de arte diz "nunca na praça") |

Limite de desempenho: usar MultiMesh com distância de corte de 30 m; a Lorencia nova já gasta 322 a 372 desenhos (roadmap linha 148); o mato deve entrar em **um desenho por região**.

Não colocar: grama alta (esconde o herói da câmera de sudeste, mesmo problema da DEC-141), flores em tapete, qualquer coisa acima de 0,5 m na linha da câmera.

## 4. Água (fosso e rios)

- Original: **Não encontrado** água em Lorencia; a única menção ("rios em volta") vem de resumo de busca ilegível (DEC-141). Hipótese do projeto aprovada (#141). Portanto "mais bonita" é decisão de arte do projeto, só limitada pela direção de arte: "azul-esverdeado escuro, pouca transparência, fosca, nada de espelho" (`LORENCIA_ART_DIRECTION.md`, seções 5 e 6).
- Hoje: plano azul parado `#264F6B`.

Parâmetros propostos (Hipótese/Proposta, todos para o shader do plano):

| Parâmetro | Valor |
|---|---|
| Cor do fundo (centro do fosso) | `#1B3F52` |
| Cor do raso (perto da margem e da muralha) | `#3F7F86` (azul-esverdeado), mistura em 0,8 m a partir da borda |
| Transparência | 55% no raso, 85% de opacidade no fundo (o fundo não se vê; o raso deixa ver a pedra) |
| Movimento | Duas camadas de normal map andando em sentidos opostos, 0,04 e 0,025 UV/s; ondas pequenas, amplitude 0,02 m; sem correnteza visível |
| Brilho | Especular baixo (roughness 0,55), um reflexo leve do céu nublado; sem reflexo espelhado |
| Espuma | **Sim, só junto da margem e das bases das pontes e torres**: faixa de 0,3 m, branco-acinzentado `#C9D2CC` a 40% de opacidade, pulsando devagar (4 s); **não** em águas abertas |

Extras baratos: algumas folhas flutuando (3 a 5 por trecho, decal), um mergulho de névoa leve a 0,1 m acima da água; **sem** peixes e **sem** cachoeira.

Por que não "mais brilhante e transparente": a direção de arte pede superfície fosca e pouca transparência, e a Lorencia do MU tem clima de chuva e tom escuro. "Mais bonita" aqui = cor em duas camadas, movimento lento e espuma na borda, não mais brilho.

## 5. Recomendações

Entra agora: modelos dos 4 NPCs (prompts acima, aprovação do Diretor antes de gastar crédito), textura do chão da cidade (3.1), grama com 3 tons mais manchas de terra e tufos (3.2), água com os 6 parâmetros de 4.

Fica para depois: arbustos, flores, folhas caídas, pedras pequenas, folhas na água, vapor da tina, som ambiente da forja.

## 6. Itens que contrariam o original ou uma decisão aprovada

1. **Guarda do Caos** não existe no original; a entrada é pelo item (Webzen guide 119). Isso contraria o título "como no original" da decisão #102 (adição do projeto). Recomendação: declarar a adição ao Director; se for retirado, o clique no item resolve a entrada.
2. **Marlon** (138,131) está longe da posição original (136,88) e escondido pela fonte. Recomendação: mover para o corredor norte. Decisão do Diretor.
3. **Treinador** no (128,120) ainda conflita com a mureta do bar (C-2); a posição do OpenMU Season 6 é (122,110) (já na lista de "para decidir").
4. Fosso, mato e chão são todos hipótese; o Diretor pode simplesmente dizer como lembra.
5. A animação do Hanzo é de memória; peço ao Diretor um vídeo público de referência (ele já mandou vídeos do MU antes, ver memória "Movimentos como nos vídeos").

## 7. Fontes

- https://muonline.webzen.com/en/gameinfo/guide/detail/56 (Webzen, posição de Hanzo, Lumen, Pasi; sem aparência) **Confirmado** para posição
- https://muonline.webzen.com/en/gameinfo/guide/detail/119 (Webzen, Chaos Castle entra-se clicando o item) **Confirmado**
- https://muonlinefanz.com/tools/npc/data/npcdb/Safety%20Guardian.php (Safety Guardian = Vault, taxa em Zen) **Confirmado**
- https://muonlinefanz.com/tools/npc/data/npcdb/Marlon.php (guarda da Igreja de Devias) **Confirmado**
- https://devilzmu-red-wiki.pages.dev/game-guides/marlon-quest (cidades e coordenadas de Marlon; versão não nomeada) fraca
- `Research/OpenMU` `VersionSeasonSix/Maps/Lorencia.cs` (Marlon e Treinador só em S6), via `Documentation/Lorencia/LORENCIA_REFERENCE_RESEARCH.md`
- `Documentation/Lorencia/LORENCIA_ART_DIRECTION.md`, `LORENCIA_OBJETOS_POR_LUGAR.md`, `LORENCIA_MAP_LAYOUT.md`, `Documentation/Decisions/DEC-141_lorencia_entorno_da_cidade.md`
