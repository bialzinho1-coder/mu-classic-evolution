# Cavaleiro (Dark Knight): posturas, golpes e arma guardada no original

**Estado: REFERÊNCIA DE PESQUISA, nada aprovado aqui.** Feito em 2026-12-07 para o pedido do Diretor: "ajustes de pegada das armas e as animação das armas de uma de duas mãos e as skill do personagem do BK [...] ele guardando a arma quando tá na cidade". Serve ao animador. Onde o documento propõe algo, é proposta para o Director levar ao Diretor.

Pasta: não existe `Documentation/Design/`. Os documentos de design do projeto ficam na raiz de `Documentation/` e em pastas por assunto; este fica em `Documentation/Armas/`, junto da lista das 51 armas (`ARMAS_BK_MAOS_E_NIVEIS.md`), que ele usa.

## Como ler as marcações

- **Confirmado (fonte)**: está numa fonte permitida, citada.
- **Vídeo do Diretor**: os dois vídeos que o Diretor gravou do MU em 2026-12-04 (espada de uma mão), lidos quadro a quadro na época. Só mostram espada de uma mão, parado, andar, correr e ataque normal.
- **De memória / hipótese**: lembrança de quem jogou o MU clássico, sem fonte que confirme. **Quase tudo que é visual neste documento é hipótese**, porque o comportamento visual do original mora no cliente do jogo, e o cliente (e o código vazado dele) é fonte proibida. O OpenMU é só o servidor: não tem posturas nem clipes.

Fontes usadas:
- OpenMU (MIT), `Research/OpenMU/src/...`, caminhos citados linha a linha.
- Guia oficial da Webzen, página do Dark Knight: https://muonline.webzen.com/en/gameinfo/guide/detail/5 (descrições de habilidade em uma frase cada).
- Decisões do projeto: #124 (anda na cidade, corre fora), #107, #126, #168, #172.

## 0. O que os vídeos de 2026-12-07 confirmaram e corrigiram

Em 2026-12-07 o Diretor mandou 35 vídeos gravados do MU (cavaleiro de nível alto, em Devias) para servir de referência das animações. Ficam fora do git, em `Research/VideosMU/2026-12-07/`, com o catálogo (`CATALOGO.md`) e o plano (`PLANO_ANIMACOES.md`) ao lado. São só para olhar: nada é extraído nem gerado a partir deles. **Onde esta seção contradiz as hipóteses das seções 1, 2 e 4, vale esta seção.**

| Assunto | O que os vídeos mostram | Efeito sobre as hipóteses abaixo |
|---|---|---|
| Espada de duas mãos, parado, andando e correndo | as duas mãos juntas no cabo à altura do peito, do lado direito da frente do corpo; lâmina em pé, ponta acima da cabeça; continua assim andando e correndo | **Corrige** a hipótese da seção 1 (lâmina para baixo e para trás, em diagonal, mão esquerda solta). **Aprovado pelo Diretor em 2026-12-07** ("Sim pode seguir nesse jeito pode seguir as referências"), apesar da regra antiga de arma apontada para o chão, que continua valendo para uma mão, escudo e duas armas |
| Duas armas, parado | em pé, ereto, uma espada em cada mão, pontas para o chão e abertas para fora | Confirma |
| Duas armas, correndo | tronco inclinado, as duas espadas arrastadas para trás, quase horizontais na altura do quadril | **Corrige** a hipótese (as duas baixas, balançando com os braços) |
| Duas armas, ataque normal | golpe 1: as duas sobem atrás do ombro, descem, e a pose final é segurada com o tronco dobrado, braço direito e espada estendidos para a frente e para baixo; golpe 2: estocada para a frente com a espada horizontal, joelho da frente dobrado, segurada | **Corrige** a hipótese da seção 2 (um golpe com a direita, o seguinte com a esquerda) |
| Duas mãos, ataque | varrida baixa e horizontal com giro de tronco; sobe; segura no alto em diagonal sobre a cabeça; desce e segura a espada no chão; volta para a lâmina em pé | Confirma em linhas gerais os dois golpes da seção 2 |
| Zona segura | as duas espadas vão para as costas (cabos acima dos ombros, lâminas até a panturrilha) e o espadão vai em diagonal nas costas; a troca das costas para a mão acontece de um quadro para o outro, sem animação de sacar e sem parar o passo | Confirma a arma guardada; acrescenta que a troca é instantânea |
| Espada e escudo, parado | não deu para confirmar onde o escudo descansa (levantado na frente durante a luta; depois, um volume escuro atrás do ombro) | Continua hipótese |
| Haste (lança, foice), espada de uma mão sem escudo, andar no campo com arma na mão | não aparecem | Continuam hipótese |

Ressalva de tempo: no MU o golpe acelera com a velocidade de ataque, e o personagem dos vídeos é de nível alto. Os segundos medidos lá (0,53 s nas duplas, 0,93 s no espadão) valem para ele; o que se aproveita é a proporção entre preparar, segurar e voltar.

Habilidades vistas: sete efeitos diferentes, sem nome na tela. Palpite a confirmar com o Diretor: giro com rastro azul = Golpe Giratório; rachaduras de fogo no chão = Golpe Furioso. Colunas de luz, lâminas saindo do chão, gelo com "Slow" e lâminas voando parecem ser habilidades que este jogo não tem.

## 1. Posturas por tipo de arma (parado, andar, correr)

O que dá a base de regra (Confirmado):
- **Duas armas existe desde a versão mais antiga**: arma de largura 1 (uma mão) do cavaleiro pode ir em qualquer das mãos. Confirmado: `Research/OpenMU/src/Persistence/Initialization/Version075/Items/Weapons.cs:189` (0.75), `Version095d/Items/Weapons.cs:199` (0.95d), `VersionSeasonSix/Items/Weapons.cs:333` (Season 6).
- **Só espadas, machados e maças contam como "duas armas"** (grupo menor que lança e largura 1). Confirmado: `Version075/Items/Weapons.cs:322`.
- **Arma de duas mãos = largura 2** nos grupos espada, machado, maça e lança. Confirmado: `Version075/Items/Weapons.cs:332` (`IsTwoHandedWeaponEquipped`). Arma de duas mãos não deixa usar escudo (aprovado, `ARMAS_BK_MAOS_E_NIVEIS.md`).

| Tipo | Mão direita | Mão esquerda | Para onde a arma aponta (parado / andar) | Corrida | O que muda no corpo | Marcação |
|---|---|---|---|---|---|---|
| Espada de uma mão | segura a arma, braço solto ao lado do corpo | vazia, solta | lâmina reta para o chão ao lado da perna direita | arma baixa, balança junto com o braço; tronco inclinado para a frente, passada larga | ereto, pés na largura dos ombros, pouco balanço de braço | Vídeo do Diretor (com a correção de 2026-12-06: braço perto do corpo, não aberto em "A" nem envergado para trás) |
| Espada de uma mão + escudo | igual à linha acima | escudo no antebraço esquerdo, face para fora, braço solto ao lado do corpo | igual | escudo acompanha o braço, sem levantar | igual à espada de uma mão; só a mão esquerda muda | De memória / hipótese |
| Duas armas (uma em cada mão) | arma apontando para o chão | segunda arma, espelhada, apontando para o chão | as duas lâminas para baixo, cada uma ao lado de uma perna | as duas baixas, balançando com os braços | espelho da espada de uma mão nos dois lados | De memória / hipótese |
| Machado de uma mão, maça de uma mão | igual à espada de uma mão (a cabeça do machado ou da maça fica embaixo) | vazia, escudo ou segunda arma | cabo para cima, cabeça para o chão | igual | **mesma postura da espada de uma mão** | De memória / hipótese |
| Espada de duas mãos | segura o cabo perto da guarda | de memória, solta ao andar e ao ficar parado (a segunda mão entra no golpe) | lâmina para baixo e para trás, em diagonal, a ponta perto do chão atrás do pé direito; a arma é longa demais para ficar reta | arma arrastada atrás, em diagonal | ombro direito um pouco mais baixo pelo peso; resto ereto | De memória / hipótese (fraca: não lembro com certeza se a mão esquerda segura o cabo quando parado) |
| Machado e maça de duas mãos | igual à espada de duas mãos | igual | cabeça da arma para baixo, atrás | igual | **mesma postura da espada de duas mãos** | De memória / hipótese |
| Lança / haste (lança, acha, alabarda, tridente, bardiche) | segura a haste no meio | de memória, solta parado; nas duas mãos no golpe | haste em diagonal à frente do corpo, ponta para cima e para a frente, pé da haste perto do chão atrás | haste inclinada para a frente, ponta à frente | ereto; a arma cruza a frente do corpo | De memória / hipótese |
| Foice (Grande Foice, Podão Infernal) | igual à haste | igual | igual à haste, com a lâmina no alto | igual | **mesma postura da haste** | De memória / hipótese |

**Quem divide postura (hipótese):**
- **Postura A, uma mão**: espada, machado e maça de uma mão; com mão esquerda vazia, com escudo ou com segunda arma. Escudo e segunda arma são só a mão esquerda segurando outra coisa.
- **Postura B, duas mãos pesada**: espada, machado e maça de duas mãos.
- **Postura C, haste**: lança, acha, alabarda, tridente, bardiche e foice.

Contagem nas 51 armas (de `ARMAS_BK_MAOS_E_NIVEIS.md`): postura A **24** (17 espadas, 4 machados, 3 maças); postura B **15** (8 espadas: E09, E11, E12, E14, E15, E17, X03, X04; 5 machados: M05 a M09; 2 maças: C04, C05); postura C **12** (H01 a H10, X02, X09).

## 2. Ataque normal por tipo de arma

Regra do projeto já em código: o ataque normal alterna dois clipes (`AnimationRules.AttackClip`, `Server/src/MuClassicEvolution.Server.Persistence/AnimationRules.cs`).

| Tipo | Quantos golpes alternam | Como é cada golpe | Marcação |
|---|---|---|---|
| Uma mão (espada, machado, maça), com ou sem escudo | 2 | 1) arma sobe atrás do ombro (~0,2 s), corte horizontal com o braço esticado na altura do ombro, pose final segurada (~0,25 s), volta rápida; total ~0,8 s. 2) corte diagonal de cima para baixo, uma mão | Golpe 1: Vídeo do Diretor. Golpe 2: de memória / hipótese |
| Duas armas | 2 | um golpe com a direita, o seguinte com a esquerda (os dois cortes da linha de cima, cada um de um lado) | De memória / hipótese |
| Duas mãos pesada | 2 | 1) arma levantada acima da cabeça com as duas mãos e descida de cima para baixo à frente; 2) corte largo em diagonal, das duas mãos | De memória / hipótese |
| Haste / foice | 2 | 1) estocada à frente com as duas mãos na haste; 2) varrida horizontal larga (a foice puxa a lâmina de lado) | De memória / hipótese |

## 3. Golpes do cavaleiro

O que vale para todos os golpes de arma (Confirmado no OpenMU, servidor):
- Os cinco golpes de arma (Descendente, Estocada, Ascendente, Ciclone, Corte) **levam o atacante até o alvo e empurram o alvo para um lado ao acaso**: `movesToTarget: true, movesTarget: true` em `Research/OpenMU/src/Persistence/Initialization/Version075/SkillsInitializer.cs:60-64`; o efeito em `src/GameLogic/PlayerActions/Skills/TargetedSkillDefaultPlugin.cs:115-123`. Para o animador: o golpe pode ter um passo para a frente, e o alvo recua depois do impacto.
- Golpe que leva até o alvo **exige arma na mão**: `src/GameLogic/PlayerActions/Skills/AttackActionValidator.cs:80-81`.
- Alcance (em casas): Descendente 3, os outros quatro 2 (`Version075/SkillsInitializer.cs:60-64`); Golpe Giratório 2, Golpe Furioso 3, Golpe Mortal 2 com acerto extra a 1 casa do alvo, Empalar 3 (`VersionSeasonSix/SkillsInitializer.cs:161-167`).

| Golpe | Movimento do corpo no original | Duração aproximada | Muda entre uma e duas mãos? | Marcação |
|---|---|---|---|---|
| Golpe Descendente (Falling Slash) | sobe a arma bem acima da cabeça e desce com força, o corpo todo acompanhando (pequeno salto ou flexão dos joelhos na descida) | ~1,0 s | de memória, o mesmo movimento; com duas mãos a segunda mão entra no cabo | "usa o corpo todo para aumentar a força do golpe": Confirmado (guia Webzen). Salto e duração: hipótese |
| Estocada (Lunge) | passo à frente com estocada reta, ponta da arma à frente na altura do peito | ~0,8 s | o mesmo; dá-se com espada de uma mão (Catana, Gládio), de duas (Salamandra, Lendária) e haste (Lança da Serpente) | "golpes rápidos de estocada": Confirmado (guia Webzen). Resto: hipótese |
| Golpe Ascendente (Uppercut) | arma parte de baixo, do lado, e sobe cortando até acima da cabeça | ~0,8 s | só existe em espadas de uma mão (E04, E07, E08) | "corte em movimento de baixo para cima": Confirmado (guia Webzen). Duração: hipótese |
| Ciclone (Cyclone) | corte em arco largo; de memória, o corpo dá um giro completo com a arma esticada | ~0,9 s | o mesmo; dá-se com os três tipos (17 armas) | "brandir a espada num arco largo": Confirmado (guia Webzen). Giro completo: de memória / hipótese |
| Corte (Slash) | corte pesado de duas mãos, de um lado ao outro, segurando a pose no fim | ~1,0 s | só armas de duas mãos (Espada Gigante, Espada de Cristal, Machado do Dragão do Caos, Quebra-Trevas) | arma exigida: Confirmado (guia Webzen e #172). Movimento: hipótese (o guia diz "usa as duas lâminas da espada", tradução confusa) |
| Golpe Giratório (Twisting Slash) | gira o corpo no lugar com a arma esticada, com redemoinho de vento em volta; acerta todos os vizinhos | ~1,0 s (uma ou duas voltas) | o mesmo com qualquer arma | "gira a arma em volta de si e acerta os alvos vizinhos": Confirmado (guia Webzen). Elemento vento e área de 2: Confirmado (OpenMU `VersionSeasonSix/SkillsInitializer.cs:161`). Número de voltas: hipótese |
| Golpe Furioso (Rageful Blow) | arma acima da cabeça e golpe no chão, que racha e solta pedras em volta | ~1,2 s | o mesmo | elemento terra e área de 3: Confirmado (OpenMU `VersionSeasonSix/SkillsInitializer.cs:162`). Movimento: de memória / hipótese (o guia Webzen cita o nome e não descreve) |
| Golpe Mortal (Death Stab) | estocada profunda à frente, mais longa que a Estocada, com rastro de vento | ~1,0 s | o mesmo | "parecido com a Estocada, reforçado pelo vento": Confirmado (guia Webzen); vento: Confirmado (OpenMU linha 163). Duração: hipótese |
| Empalar (Impale) | estocada com a lança, as duas mãos na haste | ~0,8 s | só com lança/haste | "cavaleiro empunhando uma lança": Confirmado (guia Webzen). De memória, no original pede também montaria (Unicórnio/Dinorant): **não conferido** |
| Fortitude (Swell Life / Greater Fortitude) | para, ergue a arma ou os punhos e "grita", aura em volta | ~1,0 s | o mesmo | buff de grupo: Confirmado (OpenMU linha 168). Movimento: de memória / hipótese |
| Defesa (golpe do escudo, #107) | levanta o escudo à frente do corpo e fica na guarda | ~0,6 s para subir | só com escudo | "posição defensiva": Confirmado (guia Webzen). Movimento: hipótese |

**Muda entre uma e duas mãos? (hipótese geral):** de memória, o original tem um clipe por golpe, igual para qualquer arma; a diferença é a pegada (a segunda mão no cabo nas armas de duas mãos e nas hastes). Não confirmei se o cliente troca o clipe do golpe pela arma.

**Divergência a olhar no projeto (não é decisão minha):** `AnimationRules.SkillClip` usa o mesmo clipe `SkillSpin` para Ciclone e Golpe Giratório, `SkillThrust` para Estocada, Golpe Mortal e Empalar, e `SkillDown` para Golpe Descendente e Golpe Furioso. Pelo guia Webzen, Ciclone é um arco largo e Golpe Giratório é girar a arma em volta de si, então os dois podem ficar diferentes. Também a Defesa (911) cai hoje no clipe `Buff`, e no original é levantar o escudo.

## 4. Zona segura (cidade)

| Ponto | No original | Marcação |
|---|---|---|
| Ataque na cidade | bloqueado se o atacante ou o alvo está na zona segura | Confirmado: `Research/OpenMU/src/GameLogic/AttackableExtensions.cs:60-72` |
| Andar na cidade | anda (não corre); fora da zona segura, corre | Já aprovado no projeto: #124, `MovementRules.cs` |
| Onde fica a arma de uma mão | nas costas, em diagonal, cabo acima do ombro direito, lâmina para baixo à esquerda | De memória / hipótese |
| Onde fica o escudo | nas costas, sob a arma | De memória / hipótese (não tenho certeza se fica sob ou sobre a arma) |
| Duas armas | cruzadas em "X" nas costas | De memória / hipótese |
| Arma de duas mãos | nas costas, em diagonal; por ser longa, a ponta passa da cintura | De memória / hipótese |
| Haste e foice | nas costas, em diagonal mais aberta, a ponta acima da cabeça | De memória / hipótese |
| Arma na cintura | não; no original não lembro arma na cintura | De memória / hipótese |
| Como anda sem a arma | parado e andar de mãos vazias, os mesmos para qualquer arma; braços soltos e balanço natural | De memória / hipótese |
| Quando a arma volta para a mão | ao pisar fora da zona segura, na hora, sem animação de sacar; ao entrar, vai para as costas na hora | De memória / hipótese |
| Cavaleiro sem arma nenhuma | parado e andar de mãos vazias, iguais aos da cidade | De memória / hipótese |

## 5. O que não achei ou não tenho certeza

- **Não achei nenhuma fonte permitida que descreva o visual**: posturas, clipes, arma nas costas. O OpenMU é só servidor; os guias públicos descrevem as habilidades em uma frase e não descrevem posturas. Procurei: OpenMU inteiro (nomes de animação, zona segura, tipos de arma), guia oficial da Webzen, buscas na web em inglês e português sobre arma nas costas na cidade (nada).
- **Sem certeza**: se a espada de duas mãos usa as duas mãos parada e andando; se o escudo fica sob ou sobre a arma nas costas; se o Ciclone é um giro completo ou só um arco largo; quantas voltas dá o Golpe Giratório; o movimento do Golpe Furioso; se o Empalar exige montaria; se cada golpe muda de clipe conforme a arma.
- **Durações** são todas estimativa minha, menos o ataque normal de uma mão (~0,8 s, vídeo do Diretor). No projeto o clipe se ajusta à velocidade de ataque (`AnimationRules.ActionSpeed`), então a duração exata importa menos que a ordem: preparação, impacto em ~32% (`ImpactFraction`), pose segura, volta.
- **A melhor forma de confirmar** é o Diretor gravar o MU, como fez em 2026-12-04, com: espada de duas mãos parada e correndo; uma lança parada e correndo; duas armas; entrar e sair da cidade; e cada golpe. Os vídeos ficam como referência descrita, sem extrair nada do jogo.

## Conjunto mínimo de animações para as 51 armas (proposta, hipótese)

Base comum (já é base de todas as classes, #168): Hit e Death podem continuar sendo um só.

1. **Cidade (sem arma na mão)**: Parado e Andar de mãos vazias. A arma nas costas é encaixe de objeto em ponto do esqueleto, não animação: três encaixes (uma mão; duas mãos; haste), e um quarto para duas armas em "X". Também serve para o cavaleiro sem arma.
2. **Postura A, uma mão** (24 armas; com escudo e duas armas): Parado, Correr, Ataque 1, Ataque 2. Para duas armas, Ataque 2 é o espelho com a mão esquerda.
3. **Postura B, duas mãos pesada** (15 armas): Parado, Correr, Ataque 1, Ataque 2.
4. **Postura C, haste** (12 armas): Parado, Correr, Ataque 1 (estocada), Ataque 2 (varrida).
5. **Golpes**, um clipe cada, igual nas três posturas (o que muda é a segunda mão no cabo nas posturas B e C):
   - Golpe Descendente: posturas A e B (nenhuma haste dá esse golpe).
   - Estocada: A, B e C.
   - Golpe Ascendente: só A.
   - Ciclone: A, B e C.
   - Corte: só B.
   - Golpe Giratório, Golpe Furioso, Golpe Mortal: A, B e C (orbes, qualquer arma).
   - Empalar: só C.
   - Fortitude: qualquer postura.
   - Defesa: só A com escudo.

Total mínimo: 2 de cidade + 4 × 3 posturas + 11 golpes = **25 clipes**, mais Hit e Death já existentes. Se os golpes precisarem de versão própria por postura (dúvida acima), entram até 11 versões extras (Descendente em B; Estocada, Ciclone, Giratório, Furioso e Mortal em B e em C), e o total vai a 36.
