# Armas do Dark Knight: pedidos de arte de conceito

> **Estado:** pedidos prontos para o Diretor gerar no ChatGPT (etapa 1 do [padrão de arte](../Workflows/PIPELINE_DE_ARTE.md)). A lista segue o original, a pedido do Diretor ("vê quantas armas tem o BK até level 400 no MU Online e cria a mesma quantidade"). **Nada daqui está aprovado nem no catálogo do jogo**: nomes propostos, encaixe com as armas atuais e duas mãos/uma mão dependem de decisão registrada (revisão da decisão #52 para o cavaleiro) e de implementação depois.

## Como usar

1. Abra uma conversa nova no ChatGPT (o ideal é um Projeto "Armas") e cole a **Parte 1** inteira. Ele desenha a arma 1 e para.
2. Gostou, escreva **próxima**. Não gostou, diga o que mudar ("lâmina mais larga", "cabo mais curto") e ele refaz só aquela.
3. Guarde cada imagem aprovada na pasta da arma: `Documentation/Armas/conceitos/<código>/conceito_01.png` (o código, E01, M03…, está na tabela).
4. Terminou uma parte, abra conversa nova e cole a próxima. Para refazer uma arma solta, cole o **bloco de estilo** e depois o **pedido avulso** dela.
5. Nada vai ao Tripo sem você aprovar a imagem e autorizar o gasto.

**Por que em partes:** são 42 armas (51 com as opcionais). Numa conversa só, o ChatGPT perde as regras no meio do caminho e o limite de imagens por período corta a sequência. Cada parte tem de 5 a 18 armas e repete o bloco de estilo inteiro, então funciona sozinha, em qualquer ordem. O nível de acabamento (1 a 5) escrito em cada arma mantém a progressão entre as partes.

## 1. Quantas armas e por quê

**Base: os dados de item do OpenMU, versão 0.95d** (`Research/OpenMU/src/Persistence/Initialization/Version095d/Items/Weapons.cs`, linhas 95–142; licença MIT). Motivo: o projeto segue a era 97d/99i (`CLAUDE.md`, linha 3; `Documentation/GDD.md`, linha 7), e a 0.95d é a versão do OpenMU mais perto dela (as outras são a 0.75 e a Season 6). Os dados de item servem para contar e para os requisitos; **não dizem a aparência**.

**Critério:** arma (espada, machado, maça, lança/arma de haste) que o Dark Knight equipa no original, sem exigir 3ª classe nem nível mestre; cada arma uma vez (Excelente, Ancient e +nível usam o mesmo desenho); arma só de outra classe fica fora; escudos à parte. No original da era não há exigência de nível nessas armas, só de Força/Agilidade (coluna "exige"): todas cabem no "até o nível 400".

**Conta aberta (0.95d): 42.**

| Grupo no original | Quantas | Quais |
|---|---|---|
| Espadas (grupo 0) | 17 | Kris, Short Sword, Rapier, Katana, Sword of Assassin, Blade, Gladius, Falchion, Serpent Sword, Sword of Salamander, Light Saber, Legendary Sword, Heliacal Sword, Double Blade, Lightning Sword, Giant Sword, Sword of Destruction |
| Machados (grupo 1) | 8 | Small Axe, Hand Axe, Double Axe, Tomahawk, Battle Axe, Nikkea Axe, Larkan Axe, Crescent Axe |
| Maças (grupo 2) | 7 | Mace, Morning Star, Flail, Great Hammer, Crystal Morning Star, Crystal Sword, Chaos Dragon Axe |
| Lanças (grupo 3) | 10 | Light Spear, Spear, Dragon Lance, Giant Trident, Serpent Spear, Double Poleaxe, Halberd, Berdysh, Great Scythe, Bill of Balrog |
| **Total** | **42** | |

O grupo 2 do original guarda duas armas que não são maças pela forma: a Crystal Sword é espada e o Chaos Dragon Axe é machado. **Nos pedidos elas vão pela forma**: 18 espadas, 9 machados, 5 maças e martelos, 10 lanças e armas de haste (a soma continua 42).

**Ficaram de fora, e por quê (Confirmado, mesmo arquivo):** Elven Axe (só mago, elfa e MG); Thunder Blade (só MG); Dark Breaker (na 0.95d não tem classe nenhuma, linha 112); arcos, bestas e cajados (outras classes).

**Onde as fontes divergem:**

| Fonte | Total para o cavaleiro | Diferença |
|---|---|---|
| OpenMU 0.75 (`Version075/Items/Weapons.cs`, 90–134) | 41 | Sem a Sword of Destruction |
| **OpenMU 0.95d** (base deste documento) | **42** | — |
| OpenMU Season 6 (`VersionSeasonSix/Items/Weapons.cs`, 138–215) | 51 | +9: Dark Breaker, Divine Sword of Archangel, Knight Blade, Bone Blade, Daybreak, Flamberge, Sword Breaker, Dragon Spear, Beuroba. Bone Blade, Flamberge e Sword Breaker pedem nível 380. Na Season 6, nenhuma delas é exclusiva da 3ª classe |
| Lista de códigos de fã, sem versão ([SlideShare](https://www.slideshare.net/slideshow/all-items-codes/17417552)) | — | Dá Dark Breaker e Knight Blade como armas do Blade Knight (2ª classe), não do Dark Knight. Não diz em que versão |

As 9 da Season 6 vêm como **Parte 5 (opcional)**, pronta para o caso de você querer 51. Não achei fonte de texto que diga em que versão cada uma entrou: algumas podem ser da 99i e outras bem posteriores (Hipótese).

## 2. Aparência: o que é confirmado

**Nenhuma aparência está confirmada por fonte de texto.** Procurei em buscas abertas por descrições das armas (wiki do jogo, guias da Webzen, listas de fãs): as páginas que existem mostram imagens ou números, não descrevem a forma, e a wiki principal recusou o acesso automático (HTTP 402). Imagem e arquivo do jogo são proibidos aqui. Então:

- **de memória (tipo comum; bate com o nome):** o nome é de uma arma que existe de verdade (florete, gládio, catana, alabarda…) e o desenho segue esse tipo. É o grau mais seguro.
- **de memória (baixa):** desenho lembrado do jogo, sem conferência. Pode errar a cor ou o detalhe.
- **proposta:** não lembro a aparência; o desenho é coerente com as vizinhas.

Por isso a sua aprovação de cada imagem é o que vale: se lembrar de uma arma diferente do que saiu, peça o ajuste.

## 3. Enquadramento escolhido e por quê

O padrão de arte pede **três quartos, de cima, a 45°** ([PIPELINE_DE_ARTE.md](../Workflows/PIPELINE_DE_ARTE.md), seção 2). Esse ângulo foi pensado para cenário (topo e duas faces de um prédio). Numa arma comprida e fina ele encurta a lâmina e esconde o contorno, e o contorno é o que o Tripo mais precisa para montar a peça. Aqui a escolha é outra:

- **De lado, de frente para a face larga, com giro leve (uns 15°):** mostra o contorno inteiro (o que diferencia uma arma da outra) e um pouco da espessura, para o modelo não sair fino como papel nem grosso demais.
- **Sem perspectiva:** a ponta não encolhe; o comprimento lido na imagem é o comprimento real.
- **Na diagonal do quadrado:** é a maior linha que cabe numa imagem quadrada, então a arma fica com mais detalhe.
- **Fundo cinza-claro liso, sem sombra:** o Tripo separa o objeto do fundo sem erro, e o metal escuro não some contra o fundo.

O ângulo de jogo (de cima, pequeno na tela) é tratado na pintura: formas grandes, silhueta forte, nada de detalhe fino.

## 4. Tabela de controle

Colunas: **código** (pasta e ordem); **original** (nome em inglês, grupo/número no OpenMU 0.95d ou S6); **drop** (nível de monstro em que cai no original); **inv.** (tamanho no inventário do original: largura 2 = duas mãos, Confirmado em `Weapons.cs` 0.95d, linhas 348–351); **exige** (no original); **golpe** (habilidade que a arma dá no original); **m** (comprimento alvo, **Hipótese**: proposta minha pelo tamanho no inventário, acertada no Blender); **acab.** (nível de acabamento no prompt); **nome proposto** (**proposta**, quem aprova é o Diretor); **no catálogo hoje**; **certeza** da aparência.

### Parte 1: espadas (18)

| Código | Original | Drop | Inv. | Mãos | Exige | Golpe | m | Acab. | Nome proposto | No catálogo hoje | Certeza da aparência |
|---|---|---|---|---|---|---|---|---|---|---|---|
| E01 | Short Sword (0/1) | 3 | 1x3 | uma mão | FOR 60 | - | 0,75 | 1 | Espada Curta | 1 (Espada Curta, arma inicial) | de memória (tipo comum; bate com o nome) |
| E02 | Kris (0/0) | 6 | 1x2 | uma mão | FOR 40, AGI 40 | - | 0,45 | 1 | Punhal de Ferro | - | de memória (lâmina reta ou ondulada: não confirmado) |
| E03 | Rapier (0/2) | 9 | 1x3 | uma mão | FOR 50, AGI 40 | - | 1,0 | 1 | Florete de Duelo | - | de memória (tipo comum; bate com o nome) |
| E04 | Sword of Assassin (0/4) | 12 | 1x3 | uma mão | FOR 60, AGI 40 | Golpe Ascendente | 0,9 | 2 | Espada do Assassino | 901 Lâmina do Recruta (mesmo golpe, decisão #85) | de memória (baixa) |
| E05 | Katana (0/3) | 16 | 1x3 | uma mão | FOR 80, AGI 40 | Estocada | 1,0 | 2 | Catana Temperada | - | de memória (tipo comum; bate com o nome) |
| E06 | Gladius (0/6) | 20 | 1x3 | uma mão | FOR 110 | Estocada | 0,75 | 2 | Gládio | 902 Espada Longa Temperada (mesmo golpe, decisão #85) | de memória (tipo comum; bate com o nome) |
| E07 | Falchion (0/7) | 24 | 1x3 | uma mão | FOR 120 | Golpe Ascendente | 0,9 | 2 | Cutelo de Guerra | - | de memória (tipo comum; bate com o nome) |
| E08 | Serpent Sword (0/8) | 30 | 1x3 | uma mão | FOR 130 | Golpe Ascendente | 0,95 | 3 | Espada da Serpente | - | de memória (baixa) |
| E09 | Sword of Salamander (0/9) | 32 | 2x3 | duas mãos | FOR 103 | Estocada | 1,3 | 3 | Espada da Salamandra | - | de memória (baixa) |
| E10 | Blade (0/5) | 36 | 1x3 | uma mão | FOR 80, AGI 50 | Ciclone | 1,05 | 3 | Lâmina Larga | 903 Lâmina do Cavaleiro Negro (mesmo golpe, decisão #85) | de memória (baixa) |
| E11 | Light Saber (0/10) | 40 | 2x4 | duas mãos | FOR 80, AGI 60 | Ciclone | 1,4 | 3 | Sabre Pálido | - | de memória (baixa) |
| E12 | Legendary Sword (0/11) | 44 | 2x3 | duas mãos | FOR 120 | Estocada | 1,35 | 4 | Espada Lendária | - | de memória (baixa) |
| E13 | Double Blade (0/13) | 48 | 1x3 | uma mão | FOR 70, AGI 70 | Ciclone | 1,0 | 4 | Lâmina Dupla | - | de memória (baixa) |
| E14 | Giant Sword (0/15) | 52 | 2x3 | duas mãos | FOR 140 | Corte | 1,55 | 4 | Espada Gigante | 904 Espada Soberana das Trevas (a "Espada Gigante", decisões #85 e #107) | de memória (tipo comum; bate com o nome) |
| E15 | Heliacal Sword (0/12) | 56 | 2x3 | duas mãos | FOR 140 | Golpe Descendente | 1,4 | 4 | Espada Solar | - | de memória (baixa) |
| E16 | Lightning Sword (0/14) | 59 | 1x3 | uma mão | FOR 90, AGI 50 | Ciclone | 1,0 | 4 | Espada do Relâmpago | - | de memória (baixa) |
| E17 | Crystal Sword (2/5) | 72 | 2x4 | duas mãos | FOR 130, AGI 70 | Corte | 1,5 | 5 | Espada de Cristal | - | de memória (baixa) |
| E18 | Sword of Destruction (0/16) | 82 | 1x4 | uma mão | FOR 160, AGI 60 | Ciclone | 1,15 | 5 | Espada da Destruição | - | de memória (baixa) |

### Parte 2: machados (9)

| Código | Original | Drop | Inv. | Mãos | Exige | Golpe | m | Acab. | Nome proposto | No catálogo hoje | Certeza da aparência |
|---|---|---|---|---|---|---|---|---|---|---|---|
| M01 | Small Axe (1/0) | 1 | 1x3 | uma mão | FOR 50 | - | 0,55 | 1 | Machadinha | - | de memória (tipo comum) |
| M02 | Hand Axe (1/1) | 4 | 1x3 | uma mão | FOR 70 | - | 0,65 | 1 | Machado de Mão | - | de memória (tipo comum) |
| M03 | Double Axe (1/2) | 14 | 1x3 | uma mão | FOR 90 | Golpe Descendente | 0,75 | 2 | Machado de Duas Lâminas | - | de memória (tipo comum; bate com o nome) |
| M04 | Tomahawk (1/3) | 18 | 1x3 | uma mão | FOR 100 | Golpe Descendente | 0,7 | 2 | Tomahawk | - | de memória (tipo comum) |
| M05 | Battle Axe (1/5) | 30 | 2x3 | duas mãos | FOR 120 | Golpe Descendente | 1,2 | 3 | Machado de Batalha | - | de memória (tipo comum) |
| M06 | Nikkea Axe (1/6) | 34 | 2x3 | duas mãos | FOR 130 | Golpe Descendente | 1,2 | 3 | Machado Nobre | - | de memória (baixa) |
| M07 | Larkan Axe (1/7) | 46 | 2x3 | duas mãos | FOR 140 | Golpe Descendente | 1,25 | 4 | Machado do Abismo | - | de memória (baixa) |
| M08 | Crescent Axe (1/8) | 54 | 2x3 | duas mãos | FOR 100, AGI 40 | Golpe Descendente | 1,3 | 4 | Machado Crescente | - | de memória (tipo pelo nome) |
| M09 | Chaos Dragon Axe (2/6) | 75 | 2x4 | duas mãos | FOR 140, AGI 50 | Corte | 1,35 | 5 | Machado do Dragão do Caos | 45 Machado do Dragão do Caos (o mesmo item) | de memória (baixa) |

### Parte 3: maças e martelos (5)

| Código | Original | Drop | Inv. | Mãos | Exige | Golpe | m | Acab. | Nome proposto | No catálogo hoje | Certeza da aparência |
|---|---|---|---|---|---|---|---|---|---|---|---|
| C01 | Mace (2/0) | 7 | 1x3 | uma mão | FOR 100 | - | 0,7 | 1 | Maça de Ferro | - | de memória (tipo comum) |
| C02 | Morning Star (2/1) | 13 | 1x3 | uma mão | FOR 100 | Golpe Descendente | 0,75 | 2 | Estrela da Manhã | - | de memória (tipo comum) |
| C03 | Flail (2/2) | 22 | 1x3 | uma mão | FOR 80, AGI 50 | - | 0,85 | 2 | Mangual | - | de memória (tipo comum) |
| C04 | Great Hammer (2/3) | 38 | 2x3 | duas mãos | FOR 150 | Golpe Descendente | 1,2 | 3 | Grande Martelo | - | de memória (tipo comum) |
| C05 | Crystal Morning Star (2/4) | 66 | 2x3 | duas mãos | FOR 130 | Golpe Descendente | 1,2 | 5 | Estrela de Cristal | - | de memória (baixa) |

### Parte 4: lanças e armas de haste (10)

| Código | Original | Drop | Inv. | Mãos | Exige | Golpe | m | Acab. | Nome proposto | No catálogo hoje | Certeza da aparência |
|---|---|---|---|---|---|---|---|---|---|---|---|
| H01 | Double Poleaxe (3/5) | 13 | 2x4 | duas mãos | FOR 70, AGI 50 | - | 2,0 | 1 | Acha Dupla | - | de memória (tipo pelo nome) |
| H02 | Dragon Lance (3/2) | 15 | 2x4 | duas mãos | FOR 70, AGI 50 | - | 2,2 | 2 | Lança do Dragão | 27 Lança do Dragão (o mesmo item) | de memória (baixa) |
| H03 | Halberd (3/6) | 19 | 2x4 | duas mãos | FOR 70, AGI 50 | - | 2,2 | 2 | Alabarda | - | de memória (tipo comum) |
| H04 | Spear (3/1) | 23 | 2x4 | duas mãos | FOR 70, AGI 50 | - | 2,0 | 2 | Lança | 26 Lança (o mesmo item) | de memória (tipo comum) |
| H05 | Giant Trident (3/3) | 29 | 2x4 | duas mãos | FOR 90, AGI 30 | - | 2,2 | 3 | Tridente Gigante | - | de memória (tipo comum) |
| H06 | Berdysh (3/7) | 37 | 2x4 | duas mãos | FOR 80, AGI 50 | Ciclone | 2,1 | 3 | Bardiche | - | de memória (tipo comum) |
| H07 | Light Spear (3/0) | 42 | 2x4 | duas mãos | FOR 60, AGI 70 | Ciclone | 2,2 | 3 | Lança Leve | 25 Lança Leve (o mesmo item) | de memória (baixa) |
| H08 | Serpent Spear (3/4) | 46 | 2x4 | duas mãos | FOR 90, AGI 30 | Estocada | 2,3 | 4 | Lança da Serpente | - | de memória (baixa) |
| H09 | Great Scythe (3/8) | 54 | 2x4 | duas mãos | FOR 90, AGI 50 | Ciclone | 2,1 | 4 | Grande Foice | - | de memória (tipo pelo nome) |
| H10 | Bill of Balrog (3/9) | 63 | 2x4 | duas mãos | FOR 80, AGI 50 | Ciclone | 2,3 | 5 | Podão Infernal | - | de memória (baixa) |

### Parte 5 (opcional, Season 6): 9

| Código | Original | Drop | Inv. | Mãos | Exige | Golpe | m | Acab. | Nome proposto | No catálogo hoje | Certeza da aparência |
|---|---|---|---|---|---|---|---|---|---|---|---|
| X01 | Divine Sword of Archangel (0/19) | 86 | 1x4 | uma mão | FOR 140, AGI 50 | Ciclone | 1,15 | 5 | Espada Divina do Arcanjo | - (o projeto tem a "Arma do Arcanjo" 96, que é item de missão e não se equipa) | de memória (baixa) |
| X02 | Dragon Spear (3/10) | 92 | 2x4 | duas mãos | FOR 170, AGI 60 | Ciclone | 2,4 | 5 | Lança Dracônica | - | de memória (baixa) |
| X03 | Dark Breaker (0/17) | 104 | 2x4 | duas mãos | FOR 180, AGI 50 | Corte | 1,6 | 5 | Quebra-Trevas | - | de memória (baixa) |
| X04 | Daybreak (0/24) | 115 | 2x4 | duas mãos | FOR 192, AGI 30 | Ciclone | 1,55 | 5 | Alvorada | - | de memória (baixa) |
| X05 | Sword Breaker (0/27) | 133 | 1x4 | uma mão | nível 380, FOR 53, AGI 176 | Ciclone | 1,1 | 5 | Quebra-Espadas | - | de memória (tipo pelo nome) |
| X06 | Flamberge (0/26) | 137 | 1x4 | uma mão | nível 380, FOR 193, AGI 53 | Ciclone | 1,15 | 5 | Flamberga | - | de memória (tipo pelo nome) |
| X07 | Knight Blade (0/20) | 140 | 1x4 | uma mão | FOR 116, AGI 38 | Ciclone | 1,1 | 5 | Lâmina do Cavaleiro | - | de memória (baixa) |
| X08 | Bone Blade (0/22) | 147 | 1x4 | uma mão | nível 380, FOR 100, AGI 35 | Ciclone | 1,1 | 5 | Lâmina de Osso | - | de memória (baixa) |
| X09 | Beuroba (3/11) | 147 | 2x4 | duas mãos | FOR 152, AGI 25 | Ciclone | 2,4 | 5 | Haste Real Ancestral | - | proposta (sem lembrança da aparência) |

Golpes do original (Confirmado, `Research/OpenMU/.../Skills/SkillNumber.cs`, linhas 34–38, e o 4º número de cada linha de `Weapons.cs`): 19 Golpe Descendente, 20 Estocada, 21 Golpe Ascendente, 22 Ciclone, 23 Corte. Os nomes em português são os do projeto (`SkillCatalog.cs`).

## 5. As armas que o jogo tem hoje e a lista nova

Das 9 armas que o cavaleiro usa hoje, 8 já correspondem a uma das 42, pelo golpe ou pelo próprio item:

| Hoje no catálogo (`ItemCatalog.cs`) | Corresponde a | Fonte da ligação |
|---|---|---|
| 1 Espada Curta | E01 Short Sword | Mesma arma (inicial, como no original) |
| 901 Lâmina do Recruta | E04 Sword of Assassin | Decisão #85 (`ClassicSkills.cs`, linha 171) |
| 902 Espada Longa Temperada | E06 Gladius | Decisão #85 (linha 172) |
| 903 Lâmina do Cavaleiro Negro | E10 Blade | Decisão #85 (linha 173) |
| 904 Espada Soberana das Trevas | E14 Giant Sword | Decisões #85 e #107 ("a Espada Gigante") |
| 25 Lança Leve, 26 Lança, 27 Lança do Dragão | H07, H04, H02 | Decisão #107 |
| 45 Machado do Dragão do Caos | M09 Chaos Dragon Axe | Decisão #71 |

Três caminhos, **a escolha é do Diretor**:

- **A. As atuais viram 8 das 42** (recomendação): 901–904 trocam o nome pelo do original equivalente ou ficam com o nome autoral e o desenho do original. Nenhuma arma some do jogo e a conta fica exata.
- **B. As atuais são substituídas** pelas 42, com IDs novos. Mais limpo no catálogo, mas mexe em loja, drop, testes e no personagem de teste.
- **C. As atuais ficam além das 42** (50 ou 51 no total). Não bate com o "mesma quantidade" do pedido e deixa armas repetidas (duas "espadas gigantes").

Em qualquer caminho, entrar com as 42 exige **uma decisão registrada** (revisão da #52 para o cavaleiro) e a implementação (dano, exigência, drop, loja, golpe de cada arma). Nenhum número de dano é proposto aqui.

**Diferenças do original que já existem no catálogo e pesam no desenho:**

1. **Machado do Dragão do Caos.** No original é de duas mãos (inventário 2×4, `Weapons.cs` 0.95d, linha 131). No projeto é de uma mão (`ItemCatalog.IsTwoHanded`, linha 394, não o inclui). O pedido desenha de duas mãos (cabo longo), como no original.
2. **Lanças em ordem trocada.** No original a Dragon Lance é a mais fraca (drop 15), a Spear a do meio (23) e a Light Spear a mais forte (42). No projeto é o contrário: Lança Leve nível 50, Lança 150, Lança do Dragão 300 (`ItemCatalog.cs`, linhas 253–255). O pedido segue o original: a Lança do Dragão sai simples (acabamento 2) e a Lança Leve sai elegante (acabamento 3). Se o catálogo continuar como está, a Lança do Dragão do jogo vai parecer mais pobre que a Lança Leve.
3. **Trava de classe.** Pelo código, só as lanças e as asas têm trava de classe para armas (`WingShieldRules.cs`, `ItemClassRules.Allowed`, linhas 155–162). As outras armas do catálogo (as das outras 15 classes, as iniciais e as do Caos) passam no `RequirementError` para qualquer classe que tenha o atributo. Na prática, o cavaleiro hoje equipa cajado, florete, martelo e manopla de outras classes. No original, cada arma tem a sua lista de classes. Isto é uma lacuna do catálogo, não do pedido de arte.

## 6. Escudos: fora do pedido

Escudos não entram nos prompts (o pedido foi de armas). O que o cavaleiro equipa hoje no catálogo (`WingShieldRules.cs`, linhas 128–160): Escudo de Ferro (15, próprio do projeto, sem trava), Escudo Pequeno (3000), Escudo de Chifre (3001), Escudo Pipa (3002), Broquel (3004), Escudo do Matador de Dragões (3005), Escudo de Caveira (3006), Escudo Espinhoso (3007), Escudo Torre (3008), Escudo de Placas (3009), Escudo Redondo Grande (3010), Escudo da Serpente (3011), Escudo de Bronze (3012), Escudo do Dragão (3013). **14 escudos.** O Élfico (3003) e o Lendário (3014) não são do cavaleiro.

## 7. Prompts mestres (colar um por conversa)

### Parte 1: espadas (18 armas)

```text
Você vai criar ilustrações de itens de equipamento para o catálogo de um videogame de RPG de fantasia medieval sombria. São adereços fictícios de um herói de armadura, pintados como arte de jogo; nenhum é um objeto real. Todos pertencem ao mesmo herói e precisam parecer saídos da mesma forja. Cada ilustração vai virar um modelo 3D do jogo e aparecer na mão do personagem, visto de cima e de longe, pequeno na tela.

COMO VAMOS TRABALHAR
- Esta é a parte 1 de 4 de uma coleção. Gere uma imagem por vez, na ordem da lista abaixo, começando pela peça 1.
- Antes de cada imagem, escreva só uma linha: "Peça N de 18: (rótulo)".
- Depois de cada imagem, pare e espere. Só gere a próxima quando eu escrever "próxima". Se eu pedir um ajuste, refaça a mesma peça com o ajuste e pare de novo.
- Nunca ponha duas peças na mesma imagem. Todas as regras abaixo valem para todas as imagens, inclusive as refeitas.

ESTILO
- Ilustração de item de jogo, em pintura digital feita à mão, estilizada, de fantasia medieval sombria, como as pranchas de itens de um livro de RPG. Dá para ver a pincelada. O item tem volume, peso e marcas de uso, mas é claramente uma pintura de fantasia: não é fotografia, não é render realista e não parece um objeto do mundo real. Também não é desenho infantil nem anime.
- Metais foscos e gastos, com riscos de uso e bordas polidas pelo uso: ferro escuro, aço acinzentado, bronze escurecido, prata escura e ouro velho. Couro escuro bem apertado. Madeira escura.
- Formas grandes e claras, silhueta forte, que se reconhece de longe numa tela pequena. Nada de filigrana fina, arabesco miúdo, pedrinhas pequenas, letras ou runas pequenas. Gravação, quando houver, rasa, larga e simples.
- Sem brilho mágico, sem aura, sem fogo, sem raio, sem fumaça, sem partículas, sem lâmina luminosa. A peça aparece apagada, só com a cor do material: os efeitos são feitos depois.

ACABAMENTO (cada peça diz o seu nível, de 1 a 5; quanto maior, mais nobre e mais elaborada)
- 1: ferro cru cinzento, couro marrom simples, nenhum enfeite. Peça barata.
- 2: aço mais limpo, um anel ou friso de latão, couro escuro.
- 3: aço bem polido, detalhes de bronze escurecido, uma gravação rasa e simples.
- 4: aço escuro de qualidade, detalhes em ouro velho, formas mais elaboradas e imponentes.
- 5: obra-prima: material raro, ouro velho, desenho rico em formas grandes. Ainda sem brilho.

ENQUADRAMENTO
- Uma única peça, inteira, da ponta ao fim do cabo, sem cortar nada, ocupando quase toda a diagonal da imagem: ponta no canto de cima à direita, cabo no canto de baixo à esquerda, com uma pequena margem livre em volta.
- Vista de lado, de frente para a face larga da lâmina (ou da cabeça do machado, da maça ou da ponta da lança), com um giro leve, de uns 15 graus, só para aparecer a espessura do metal. Sem perspectiva: nenhuma parte parece maior por estar mais perto e a ponta não encolhe, como uma prancha de desenho técnico pintada.
- Fundo liso cinza-claro, uniforme. Sem chão, sem suporte, sem parede, sem bainha, sem mão, sem personagem, sem texto, sem moldura, sem marca-d'água, sem sombra projetada.
- Luz neutra e uniforme, de cima e da frente. Reflexo suave de metal, sem ponto estourado.
- Imagem quadrada, em alta resolução.

FORMA (a peça vai ficar na mão fechada de um personagem de 1,80 m)
- Cabo reto e limpo, envolto em couro liso e apertado ou em metal liso. Nada pendurado: sem fita solta, corrente, borla, cordão ou penduricalho, a não ser que a descrição da peça peça.
- Peça de uma mão: cabo de um punho e meio (uns 15 cm). Peça de duas mãos: cabo de dois punhos e meio ou mais (uns 28 cm ou mais). Peça de haste: o trecho onde as mãos seguram é marcado com couro.
- Guarda (a peça entre a lâmina e o cabo) e pomo (a peça no fim do cabo) bem definidos e maciços.
- Lâmina igual dos dois lados, a não ser que a descrição diga outra coisa.
- Lâminas e cabeças com espessura de verdade, não de papel.
- Respeite o tamanho da descrição: ele diz o comprimento total da peça perto de um personagem de 1,80 m.

Não copie o visual de nenhum jogo, marca ou artista existente.

AS PEÇAS DESTA PARTE (espadas, 18 no total, da mais simples à mais nobre)

1. Espada curta simples (uma mão, cerca de 0,75 m no total, acabamento 1). Lâmina reta de dois gumes, curta e de largura média, com ponta triangular simples e um sulco raso no meio. Guarda reta e curta: uma barra de ferro de pontas arredondadas. Cabo de couro marrom. Pomo redondo e liso. Peça de recruta, honesta, sem nenhum enfeite.

2. Punhal (uma mão, cerca de 0,45 m no total, acabamento 1). Punhal curto: lâmina reta de dois gumes, larga na base e afinando até uma ponta aguda, com nervura central bem marcada. Guarda pequena e reta, pouco mais larga que a lâmina. Cabo curto de couro marrom. Pomo pequeno em bola. Tem de parecer claramente menor que uma espada: pouco mais que um antebraço.

3. Florete (uma mão, cerca de 1,0 m no total, acabamento 1). Florete: lâmina muito estreita e longa, quase uma vareta de aço de seção em losango, feita para estocar, com ponta muito fina. Proteção da mão de duelista com formas grossas e simples: uma pequena concha de ferro sobre o cabo e um único aro grosso curvo que vai da guarda até o pomo. Guarda em cruz com braços retos e finos. Pomo em forma de pera.

4. Espada estreita escura (uma mão, cerca de 0,9 m no total, acabamento 2). Lâmina estreita e afilada de dois gumes, mais longa que a da espada curta, que vai afinando devagar até uma ponta muito aguda. Aço escurecido, quase grafite, com os dois fios mais claros. Guarda pequena e curva, com as duas pontas viradas para a lâmina. Cabo de couro preto. Pomo em forma de gota. Visual de peça ágil e furtiva.

5. Espada curva oriental (uma mão, cerca de 1,0 m no total, acabamento 2). Lâmina de um só gume, com curvatura suave e contínua e ponta inclinada; ao longo do fio, uma faixa clara de têmpera com contorno ondulado largo. Guarda redonda em disco pequeno e grosso, sem recortes finos. Cabo longo e reto, envolto em faixa escura cruzada e bem apertada, formando losangos, sem nenhuma ponta solta. Tampa de metal simples no fim do cabo.

6. Gládio (uma mão, cerca de 0,75 m no total, acabamento 2). Gládio: lâmina curta e larga, de dois gumes paralelos por quase todo o comprimento, que fecha de repente numa ponta triangular curta. Aço claro. Guarda oval, grossa e arredondada, de bronze escurecido. Cabo de madeira escura com sulcos largos para os dedos. Pomo em bola grande de bronze. Mais larga e robusta que a espada curta, com o metal cor de bronze.

7. Cutelo (uma mão, cerca de 0,9 m no total, acabamento 2). Lâmina de um só gume, com as costas retas e grossas; a lâmina se alarga perto da ponta e o fio faz uma curva até encontrar as costas, como um cutelo longo. Aço acinzentado com uma faixa mais escura ao longo das costas. Guarda reta de ferro com as pontas viradas para baixo. Cabo de couro marrom-escuro. Pomo em disco.

8. Espada da serpente (uma mão, cerca de 0,95 m no total, acabamento 3). Lâmina reta de dois gumes que ondula em três curvas largas e suaves, como o corpo de uma cobra. Aço com reflexo verde-escuro. Guarda em forma de serpente estilizada, de formas grossas, com a cabeça da cobra no centro, de onde sai a lâmina. Cabo de couro verde-escuro. Pomo em forma de cauda enrolada, compacta e fechada.

9. Espada de duas mãos cor de brasa (duas mãos, cerca de 1,3 m no total, acabamento 3). Espada de duas mãos. Lâmina larga e reta de dois gumes; perto da guarda, os gumes têm três recortes largos em forma de labareda, e depois seguem retos até a ponta. Metal vermelho-alaranjado escuro, cor de brasa apagada, sem nenhum brilho. Guarda com dois braços grossos curvados para cima como chamas. Cabo longo de couro vermelho-escuro. Pomo em gota facetada.

10. Lâmina larga de um gume (uma mão, cerca de 1,05 m no total, acabamento 3). Lâmina larga de um só gume, de costas retas e grossas, que se alarga em direção à ponta; a ponta é cortada em ângulo reto e forma um bico agudo do lado do fio. Perto da guarda, um palmo da lâmina sem fio. Aço claro no fio e uma faixa escura nas costas. Guarda robusta de aço com as pontas curvadas para a frente e uma placa pontuda que desce sobre a base da lâmina. Cabo de couro preto com anéis de bronze. Pomo facetado.

11. Sabre claro de duas mãos (duas mãos, cerca de 1,4 m no total, acabamento 3). Sabre de duas mãos: lâmina longa, estreita e levemente curva, de um só gume, em aço muito claro, quase prateado, com um sulco estreito perto das costas. Guarda em cruz com braços retos e curtos de prata escura. Cabo longo de couro cinza-claro com dois anéis de prata. Pomo em disco. É claro só pela cor do metal: nada brilha.

12. Espada larga de cavaleiro (duas mãos, cerca de 1,35 m no total, acabamento 4). Espada de duas mãos de cavaleiro heroico: lâmina reta, larga, de dois gumes, com um sulco largo no meio. Guarda em cruz larga de ouro velho, com as pontas em flor-de-lis grossa e simples. Cabo de couro azul-escuro com anéis de ouro velho. Pomo em roda de ouro velho com um disco liso no centro.

13. Lâmina dupla (uma mão, cerca de 1,0 m no total, acabamento 4). A lâmina se divide em duas lâminas finas e paralelas, separadas por um vão estreito ao longo de quase todo o comprimento, que se juntam numa ponta só. Aço claro. Guarda reta e larga, em barra de aço escuro com pontas quadradas. Cabo de couro escuro. Pomo em losango de ouro velho.

14. Espada gigante (duas mãos, cerca de 1,55 m no total, acabamento 4). Espada enorme de duas mãos: lâmina reta, muito larga e longa, de dois gumes, com sulco central largo e um trecho sem fio perto da guarda. Aço escuro azulado com os fios claros. Guarda larga e maciça, reta, de aço escuro com um centro em losango de ouro velho. Cabo bem longo de couro preto, com um anel no meio. Pomo grande e pesado, em losango facetado. Imponente e sóbria.

15. Espada do sol (duas mãos, cerca de 1,4 m no total, acabamento 4). Espada de duas mãos com tema de sol. Lâmina larga e reta de aço claro, com uma faixa de ouro velho ao longo do meio. A guarda é um grande disco de ouro velho, como um sol, com raios curtos e grossos em volta; a lâmina sai do disco. Cabo de couro vermelho-escuro. Pomo em pequeno disco solar.

16. Espada do relâmpago (uma mão, cerca de 1,0 m no total, acabamento 4). Lâmina de dois gumes com o contorno em zigue-zague largo, três quebras grandes de cada lado, como um raio desenhado. Aço prateado-azulado. Guarda com braços angulosos, também em forma de raio. Cabo de couro azul-escuro. Pomo em ponta. Nenhum brilho: o raio está só na forma.

17. Espada de cristal (duas mãos, cerca de 1,5 m no total, acabamento 5). Espada de duas mãos com a lâmina de cristal azul-pálido leitoso, quase opaco, cortada em facetas grandes e planas, como uma pedra lapidada comprida. Nenhuma luz interna. Guarda e cabo de prata escura; a guarda segura a base do cristal com garras grossas. Cabo longo de couro azul-escuro. Pomo com um cristal grande facetado preso em prata.

18. Espada da destruição (uma mão, cerca de 1,15 m no total, acabamento 5). Espada longa de uma mão, a mais imponente: lâmina de aço negro de dois gumes, com os fios vermelho-escuros, e três espinhos grossos curvados para trás saindo dos lados perto da base. Guarda com dois chifres curvos para a frente. Cabo de couro vermelho-escuro. Pomo em garra fechada, compacta. Cor escura, sem brilho.

Comece agora pela peça 1.
```

### Parte 2: machados (9 armas)

```text
Você vai criar ilustrações de itens de equipamento para o catálogo de um videogame de RPG de fantasia medieval sombria. São adereços fictícios de um herói de armadura, pintados como arte de jogo; nenhum é um objeto real. Todos pertencem ao mesmo herói e precisam parecer saídos da mesma forja. Cada ilustração vai virar um modelo 3D do jogo e aparecer na mão do personagem, visto de cima e de longe, pequeno na tela.

COMO VAMOS TRABALHAR
- Esta é a parte 2 de 4 de uma coleção. Gere uma imagem por vez, na ordem da lista abaixo, começando pela peça 1.
- Antes de cada imagem, escreva só uma linha: "Peça N de 9: (rótulo)".
- Depois de cada imagem, pare e espere. Só gere a próxima quando eu escrever "próxima". Se eu pedir um ajuste, refaça a mesma peça com o ajuste e pare de novo.
- Nunca ponha duas peças na mesma imagem. Todas as regras abaixo valem para todas as imagens, inclusive as refeitas.

ESTILO
- Ilustração de item de jogo, em pintura digital feita à mão, estilizada, de fantasia medieval sombria, como as pranchas de itens de um livro de RPG. Dá para ver a pincelada. O item tem volume, peso e marcas de uso, mas é claramente uma pintura de fantasia: não é fotografia, não é render realista e não parece um objeto do mundo real. Também não é desenho infantil nem anime.
- Metais foscos e gastos, com riscos de uso e bordas polidas pelo uso: ferro escuro, aço acinzentado, bronze escurecido, prata escura e ouro velho. Couro escuro bem apertado. Madeira escura.
- Formas grandes e claras, silhueta forte, que se reconhece de longe numa tela pequena. Nada de filigrana fina, arabesco miúdo, pedrinhas pequenas, letras ou runas pequenas. Gravação, quando houver, rasa, larga e simples.
- Sem brilho mágico, sem aura, sem fogo, sem raio, sem fumaça, sem partículas, sem lâmina luminosa. A peça aparece apagada, só com a cor do material: os efeitos são feitos depois.

ACABAMENTO (cada peça diz o seu nível, de 1 a 5; quanto maior, mais nobre e mais elaborada)
- 1: ferro cru cinzento, couro marrom simples, nenhum enfeite. Peça barata.
- 2: aço mais limpo, um anel ou friso de latão, couro escuro.
- 3: aço bem polido, detalhes de bronze escurecido, uma gravação rasa e simples.
- 4: aço escuro de qualidade, detalhes em ouro velho, formas mais elaboradas e imponentes.
- 5: obra-prima: material raro, ouro velho, desenho rico em formas grandes. Ainda sem brilho.

ENQUADRAMENTO
- Uma única peça, inteira, da ponta ao fim do cabo, sem cortar nada, ocupando quase toda a diagonal da imagem: ponta no canto de cima à direita, cabo no canto de baixo à esquerda, com uma pequena margem livre em volta.
- Vista de lado, de frente para a face larga da lâmina (ou da cabeça do machado, da maça ou da ponta da lança), com um giro leve, de uns 15 graus, só para aparecer a espessura do metal. Sem perspectiva: nenhuma parte parece maior por estar mais perto e a ponta não encolhe, como uma prancha de desenho técnico pintada.
- Fundo liso cinza-claro, uniforme. Sem chão, sem suporte, sem parede, sem bainha, sem mão, sem personagem, sem texto, sem moldura, sem marca-d'água, sem sombra projetada.
- Luz neutra e uniforme, de cima e da frente. Reflexo suave de metal, sem ponto estourado.
- Imagem quadrada, em alta resolução.

FORMA (a peça vai ficar na mão fechada de um personagem de 1,80 m)
- Cabo reto e limpo, envolto em couro liso e apertado ou em metal liso. Nada pendurado: sem fita solta, corrente, borla, cordão ou penduricalho, a não ser que a descrição da peça peça.
- Peça de uma mão: cabo de um punho e meio (uns 15 cm). Peça de duas mãos: cabo de dois punhos e meio ou mais (uns 28 cm ou mais). Peça de haste: o trecho onde as mãos seguram é marcado com couro.
- Guarda (a peça entre a lâmina e o cabo) e pomo (a peça no fim do cabo) bem definidos e maciços.
- Lâmina igual dos dois lados, a não ser que a descrição diga outra coisa.
- Lâminas e cabeças com espessura de verdade, não de papel.
- Respeite o tamanho da descrição: ele diz o comprimento total da peça perto de um personagem de 1,80 m.

Não copie o visual de nenhum jogo, marca ou artista existente.

AS PEÇAS DESTA PARTE (machados, 9 no total, da mais simples à mais nobre)

1. Machadinha (uma mão, cerca de 0,55 m no total, acabamento 1). Machadinha simples: cabeça pequena de ferro com uma lâmina reta, presa num cabo reto de madeira. Couro só no fim do cabo. Nenhum enfeite.

2. Machado de mão (uma mão, cerca de 0,65 m no total, acabamento 1). Machado de uma mão: cabeça de ferro um pouco maior que a da machadinha, com o fio curvo em leque que desce abaixo do olho do cabo, e um pequeno martelo do lado oposto. Cabo de madeira com dois anéis de ferro e couro no fim.

3. Machado de duas lâminas (uma mão, cerca de 0,75 m no total, acabamento 2). Machado de uma mão com duas lâminas iguais e simétricas, em leque, uma de cada lado do cabo, e uma ponta curta no topo. Aço acinzentado. Cabo de madeira escura com couro e um anel de latão.

4. Machado leve de lâmina estreita (uma mão, cerca de 0,7 m no total, acabamento 2). Machado leve: lâmina estreita e comprida, levemente curva, com um espigão pontudo do lado oposto. Cabo fino e reto de madeira clara, com couro no fim. Sem penas e sem nada pendurado.

5. Machado grande (duas mãos, cerca de 1,2 m no total, acabamento 3). Machado grande de duas mãos, com duas lâminas largas em meia-lua, uma de cada lado, e uma ponta de lança curta no topo. Cabo longo de madeira escura reforçado com tiras de ferro e couro onde as mãos seguram.

6. Machado de lâmina única com ganchos (duas mãos, cerca de 1,2 m no total, acabamento 3). Machado de duas mãos com uma lâmina única e larga: o fio é um arco amplo e as costas da lâmina são recortadas em dois ganchos curvos. Cabeça de aço com uma placa de bronze escurecido no meio. Do outro lado do cabo, um contrapeso curto e quadrado. Cabo de metal escuro com couro.

7. Machado pesado escuro (duas mãos, cerca de 1,25 m no total, acabamento 4). Machado de duas mãos com uma lâmina única enorme e escura, quase retangular, com o fio levemente curvo e os cantos em bico. Do outro lado, uma contralâmina pequena em bico. Uma gravação rasa e larga no centro da lâmina. Cabo de aço escuro com anéis de ouro velho e couro.

8. Machado de lua crescente (duas mãos, cerca de 1,3 m no total, acabamento 4). Machado de duas mãos com uma lâmina em forma de lua crescente enorme: as duas pontas da lua se curvam de volta até quase encostar no cabo. Aço claro com a borda de dentro em ouro velho. Cabo longo de aço escuro com couro.

9. Machado do dragão (duas mãos, cerca de 1,35 m no total, acabamento 5). Machado de duas mãos, o mais nobre dos machados. Metal quase preto com reflexo vermelho-escuro, fio mais claro. A lâmina tem o contorno de uma asa de dragão: fio liso e curvo, costas recortadas em três pontas largas. Escamas grandes em relevo na cabeça e um chifre curvo no topo, no lugar da ponta. Cabo de metal escuro com couro. O vermelho é só a cor do metal: nada brilha.

Comece agora pela peça 1.
```

### Parte 3: maças e martelos (5 armas)

```text
Você vai criar ilustrações de itens de equipamento para o catálogo de um videogame de RPG de fantasia medieval sombria. São adereços fictícios de um herói de armadura, pintados como arte de jogo; nenhum é um objeto real. Todos pertencem ao mesmo herói e precisam parecer saídos da mesma forja. Cada ilustração vai virar um modelo 3D do jogo e aparecer na mão do personagem, visto de cima e de longe, pequeno na tela.

COMO VAMOS TRABALHAR
- Esta é a parte 3 de 4 de uma coleção. Gere uma imagem por vez, na ordem da lista abaixo, começando pela peça 1.
- Antes de cada imagem, escreva só uma linha: "Peça N de 5: (rótulo)".
- Depois de cada imagem, pare e espere. Só gere a próxima quando eu escrever "próxima". Se eu pedir um ajuste, refaça a mesma peça com o ajuste e pare de novo.
- Nunca ponha duas peças na mesma imagem. Todas as regras abaixo valem para todas as imagens, inclusive as refeitas.

ESTILO
- Ilustração de item de jogo, em pintura digital feita à mão, estilizada, de fantasia medieval sombria, como as pranchas de itens de um livro de RPG. Dá para ver a pincelada. O item tem volume, peso e marcas de uso, mas é claramente uma pintura de fantasia: não é fotografia, não é render realista e não parece um objeto do mundo real. Também não é desenho infantil nem anime.
- Metais foscos e gastos, com riscos de uso e bordas polidas pelo uso: ferro escuro, aço acinzentado, bronze escurecido, prata escura e ouro velho. Couro escuro bem apertado. Madeira escura.
- Formas grandes e claras, silhueta forte, que se reconhece de longe numa tela pequena. Nada de filigrana fina, arabesco miúdo, pedrinhas pequenas, letras ou runas pequenas. Gravação, quando houver, rasa, larga e simples.
- Sem brilho mágico, sem aura, sem fogo, sem raio, sem fumaça, sem partículas, sem lâmina luminosa. A peça aparece apagada, só com a cor do material: os efeitos são feitos depois.

ACABAMENTO (cada peça diz o seu nível, de 1 a 5; quanto maior, mais nobre e mais elaborada)
- 1: ferro cru cinzento, couro marrom simples, nenhum enfeite. Peça barata.
- 2: aço mais limpo, um anel ou friso de latão, couro escuro.
- 3: aço bem polido, detalhes de bronze escurecido, uma gravação rasa e simples.
- 4: aço escuro de qualidade, detalhes em ouro velho, formas mais elaboradas e imponentes.
- 5: obra-prima: material raro, ouro velho, desenho rico em formas grandes. Ainda sem brilho.

ENQUADRAMENTO
- Uma única peça, inteira, da ponta ao fim do cabo, sem cortar nada, ocupando quase toda a diagonal da imagem: ponta no canto de cima à direita, cabo no canto de baixo à esquerda, com uma pequena margem livre em volta.
- Vista de lado, de frente para a face larga da lâmina (ou da cabeça do machado, da maça ou da ponta da lança), com um giro leve, de uns 15 graus, só para aparecer a espessura do metal. Sem perspectiva: nenhuma parte parece maior por estar mais perto e a ponta não encolhe, como uma prancha de desenho técnico pintada.
- Fundo liso cinza-claro, uniforme. Sem chão, sem suporte, sem parede, sem bainha, sem mão, sem personagem, sem texto, sem moldura, sem marca-d'água, sem sombra projetada.
- Luz neutra e uniforme, de cima e da frente. Reflexo suave de metal, sem ponto estourado.
- Imagem quadrada, em alta resolução.

FORMA (a peça vai ficar na mão fechada de um personagem de 1,80 m)
- Cabo reto e limpo, envolto em couro liso e apertado ou em metal liso. Nada pendurado: sem fita solta, corrente, borla, cordão ou penduricalho, a não ser que a descrição da peça peça.
- Peça de uma mão: cabo de um punho e meio (uns 15 cm). Peça de duas mãos: cabo de dois punhos e meio ou mais (uns 28 cm ou mais). Peça de haste: o trecho onde as mãos seguram é marcado com couro.
- Guarda (a peça entre a lâmina e o cabo) e pomo (a peça no fim do cabo) bem definidos e maciços.
- Lâmina igual dos dois lados, a não ser que a descrição diga outra coisa.
- Lâminas e cabeças com espessura de verdade, não de papel.
- Respeite o tamanho da descrição: ele diz o comprimento total da peça perto de um personagem de 1,80 m.

Não copie o visual de nenhum jogo, marca ou artista existente.

AS PEÇAS DESTA PARTE (maças e martelos, 5 no total, da mais simples à mais nobre)

1. Maça de aletas (uma mão, cerca de 0,7 m no total, acabamento 1). Maça simples: cabeça de ferro com seis aletas retas em volta, como as de uma estrela, presa num cabo de ferro reto com couro marrom. Pomo pequeno em bola.

2. Maça de bola com pontas (uma mão, cerca de 0,75 m no total, acabamento 2). Bola de ferro com pontas cônicas grossas em volta, presa direto no topo de um cabo reto (sem corrente). Cabo de madeira escura com anéis de latão e couro.

3. Mangual (uma mão, cerca de 0,85 m no total, acabamento 2). Mangual: cabo curto e reto de madeira com couro; na ponta, uma argola de ferro e uma corrente curta de três elos grossos que pende reta para baixo, terminando numa bola de ferro com pontas grossas. Elos grandes e simples, nada fino.

4. Martelo grande (duas mãos, cerca de 1,2 m no total, acabamento 3). Martelo de duas mãos: cabeça grande e retangular de ferro escuro, com uma face plana e a outra com um bico curto; cantos reforçados com placas de bronze escurecido. Cabo longo de metal com couro onde as mãos seguram.

5. Maça de cristal (duas mãos, cerca de 1,2 m no total, acabamento 5). Maça de duas mãos: cabeça grande de cristal azul-pálido leitoso, quase opaco, com pontas de cristal grandes e facetadas em volta, presa por garras grossas de prata escura. Nenhuma luz interna. Cabo longo de prata escura com couro azul-escuro.

Comece agora pela peça 1.
```

### Parte 4: lanças e armas de haste (10 armas)

```text
Você vai criar ilustrações de itens de equipamento para o catálogo de um videogame de RPG de fantasia medieval sombria. São adereços fictícios de um herói de armadura, pintados como arte de jogo; nenhum é um objeto real. Todos pertencem ao mesmo herói e precisam parecer saídos da mesma forja. Cada ilustração vai virar um modelo 3D do jogo e aparecer na mão do personagem, visto de cima e de longe, pequeno na tela.

COMO VAMOS TRABALHAR
- Esta é a parte 4 de 4 de uma coleção. Gere uma imagem por vez, na ordem da lista abaixo, começando pela peça 1.
- Antes de cada imagem, escreva só uma linha: "Peça N de 10: (rótulo)".
- Depois de cada imagem, pare e espere. Só gere a próxima quando eu escrever "próxima". Se eu pedir um ajuste, refaça a mesma peça com o ajuste e pare de novo.
- Nunca ponha duas peças na mesma imagem. Todas as regras abaixo valem para todas as imagens, inclusive as refeitas.

ESTILO
- Ilustração de item de jogo, em pintura digital feita à mão, estilizada, de fantasia medieval sombria, como as pranchas de itens de um livro de RPG. Dá para ver a pincelada. O item tem volume, peso e marcas de uso, mas é claramente uma pintura de fantasia: não é fotografia, não é render realista e não parece um objeto do mundo real. Também não é desenho infantil nem anime.
- Metais foscos e gastos, com riscos de uso e bordas polidas pelo uso: ferro escuro, aço acinzentado, bronze escurecido, prata escura e ouro velho. Couro escuro bem apertado. Madeira escura.
- Formas grandes e claras, silhueta forte, que se reconhece de longe numa tela pequena. Nada de filigrana fina, arabesco miúdo, pedrinhas pequenas, letras ou runas pequenas. Gravação, quando houver, rasa, larga e simples.
- Sem brilho mágico, sem aura, sem fogo, sem raio, sem fumaça, sem partículas, sem lâmina luminosa. A peça aparece apagada, só com a cor do material: os efeitos são feitos depois.

ACABAMENTO (cada peça diz o seu nível, de 1 a 5; quanto maior, mais nobre e mais elaborada)
- 1: ferro cru cinzento, couro marrom simples, nenhum enfeite. Peça barata.
- 2: aço mais limpo, um anel ou friso de latão, couro escuro.
- 3: aço bem polido, detalhes de bronze escurecido, uma gravação rasa e simples.
- 4: aço escuro de qualidade, detalhes em ouro velho, formas mais elaboradas e imponentes.
- 5: obra-prima: material raro, ouro velho, desenho rico em formas grandes. Ainda sem brilho.

ENQUADRAMENTO
- Uma única peça, inteira, da ponta ao fim do cabo, sem cortar nada, ocupando quase toda a diagonal da imagem: ponta no canto de cima à direita, cabo no canto de baixo à esquerda, com uma pequena margem livre em volta.
- Vista de lado, de frente para a face larga da lâmina (ou da cabeça do machado, da maça ou da ponta da lança), com um giro leve, de uns 15 graus, só para aparecer a espessura do metal. Sem perspectiva: nenhuma parte parece maior por estar mais perto e a ponta não encolhe, como uma prancha de desenho técnico pintada.
- Fundo liso cinza-claro, uniforme. Sem chão, sem suporte, sem parede, sem bainha, sem mão, sem personagem, sem texto, sem moldura, sem marca-d'água, sem sombra projetada.
- Luz neutra e uniforme, de cima e da frente. Reflexo suave de metal, sem ponto estourado.
- Imagem quadrada, em alta resolução.

FORMA (a peça vai ficar na mão fechada de um personagem de 1,80 m)
- Cabo reto e limpo, envolto em couro liso e apertado ou em metal liso. Nada pendurado: sem fita solta, corrente, borla, cordão ou penduricalho, a não ser que a descrição da peça peça.
- Peça de uma mão: cabo de um punho e meio (uns 15 cm). Peça de duas mãos: cabo de dois punhos e meio ou mais (uns 28 cm ou mais). Peça de haste: o trecho onde as mãos seguram é marcado com couro.
- Guarda (a peça entre a lâmina e o cabo) e pomo (a peça no fim do cabo) bem definidos e maciços.
- Lâmina igual dos dois lados, a não ser que a descrição diga outra coisa.
- Lâminas e cabeças com espessura de verdade, não de papel.
- Respeite o tamanho da descrição: ele diz o comprimento total da peça perto de um personagem de 1,80 m.

Não copie o visual de nenhum jogo, marca ou artista existente.

AS PEÇAS DESTA PARTE (lanças e peças de haste, 10 no total, da mais simples à mais nobre)

1. Peça de haste com duas lâminas (duas mãos, cerca de 2,0 m no total, acabamento 1). Peça de haste: haste longa de madeira com anéis de ferro; no topo, duas lâminas de machado pequenas e iguais, uma de cada lado, e uma ponta curta e reta acima delas. Ferro simples.

2. Lança de cavaleiro (duas mãos, cerca de 2,2 m no total, acabamento 2). Lança de cavaleiro: ponta de ferro longa e afinada em cone, com duas pequenas aletas em forma de barbatana na base. Logo acima de onde as mãos seguram, um disco de ferro em funil protege a mão. Haste reta de madeira escura com couro no trecho da empunhadura.

3. Alabarda (duas mãos, cerca de 2,2 m no total, acabamento 2). Alabarda: no topo de uma haste longa, uma ponta de lança reta; abaixo dela, de um lado uma lâmina de machado larga, do outro um gancho curvo pontudo. Aço acinzentado, haste de madeira escura com anéis de latão.

4. Lança (duas mãos, cerca de 2,0 m no total, acabamento 2). Lança simples e robusta: ponta de aço em losango, com nervura central forte, presa por uma gola de ferro; haste de madeira escura com três anéis de ferro e couro onde as mãos seguram; ponteira de ferro no pé.

5. Tridente grande (duas mãos, cerca de 2,2 m no total, acabamento 3). Tridente grande: três dentes retos e grossos, o do meio mais longo, cada um com uma farpa na ponta, saindo de uma base larga de bronze escurecido. Haste de metal escuro com couro.

6. Machado de haste em meia-lua longa (duas mãos, cerca de 2,1 m no total, acabamento 3). Peça de haste com uma lâmina de machado muito comprida e estreita em meia-lua, presa à haste em dois pontos, com a ponta de cima em ponta de lança e passando do topo da haste. Aço acinzentado, haste de madeira escura com anéis de bronze.

7. Lança clara e elegante (duas mãos, cerca de 2,2 m no total, acabamento 3). Lança elegante e leve: ponta longa e fina de aço muito claro, em forma de folha, com nervura; gola de prata escura com duas pequenas aletas. Haste fina de madeira clara, quase branca, com anéis de prata escura e couro cinza onde as mãos seguram.

8. Lança da serpente (duas mãos, cerca de 2,3 m no total, acabamento 4). Lança com a ponta longa e ondulada em três curvas largas, como uma cobra, em aço com reflexo verde-escuro. A gola é uma cabeça de cobra de formas grossas, com a ponta saindo da boca. Haste de metal escuro com escamas gravadas rasas e anéis de ouro velho.

9. Foice grande (duas mãos, cerca de 2,1 m no total, acabamento 4). Foice: lâmina longa e curva, presa no topo da haste quase em ângulo reto, com o fio do lado de dentro da curva. Aço escuro, borda mais clara, junção de ouro velho. Haste reta de metal escuro com couro onde as mãos seguram.

10. Peça de haste demoníaca (duas mãos, cerca de 2,3 m no total, acabamento 5). Peça de haste de aspecto sombrio: no topo, uma lâmina larga com um gancho grande curvado para a frente, uma ponta reta acima e dois chifres curvos para trás na base. Metal negro com reflexo vermelho-escuro e detalhes de ouro velho. Haste de metal escuro com couro.

Comece agora pela peça 1.
```

### Parte 5 (opcional): armas posteriores (9 armas)

Só se você escolher 51 armas (seção 1).

```text
Você vai criar ilustrações de itens de equipamento para o catálogo de um videogame de RPG de fantasia medieval sombria. São adereços fictícios de um herói de armadura, pintados como arte de jogo; nenhum é um objeto real. Todos pertencem ao mesmo herói e precisam parecer saídos da mesma forja. Cada ilustração vai virar um modelo 3D do jogo e aparecer na mão do personagem, visto de cima e de longe, pequeno na tela.

COMO VAMOS TRABALHAR
- Esta é uma parte extra de uma coleção. Gere uma imagem por vez, na ordem da lista abaixo, começando pela peça 1.
- Antes de cada imagem, escreva só uma linha: "Peça N de 9: (rótulo)".
- Depois de cada imagem, pare e espere. Só gere a próxima quando eu escrever "próxima". Se eu pedir um ajuste, refaça a mesma peça com o ajuste e pare de novo.
- Nunca ponha duas peças na mesma imagem. Todas as regras abaixo valem para todas as imagens, inclusive as refeitas.

ESTILO
- Ilustração de item de jogo, em pintura digital feita à mão, estilizada, de fantasia medieval sombria, como as pranchas de itens de um livro de RPG. Dá para ver a pincelada. O item tem volume, peso e marcas de uso, mas é claramente uma pintura de fantasia: não é fotografia, não é render realista e não parece um objeto do mundo real. Também não é desenho infantil nem anime.
- Metais foscos e gastos, com riscos de uso e bordas polidas pelo uso: ferro escuro, aço acinzentado, bronze escurecido, prata escura e ouro velho. Couro escuro bem apertado. Madeira escura.
- Formas grandes e claras, silhueta forte, que se reconhece de longe numa tela pequena. Nada de filigrana fina, arabesco miúdo, pedrinhas pequenas, letras ou runas pequenas. Gravação, quando houver, rasa, larga e simples.
- Sem brilho mágico, sem aura, sem fogo, sem raio, sem fumaça, sem partículas, sem lâmina luminosa. A peça aparece apagada, só com a cor do material: os efeitos são feitos depois.

ACABAMENTO (cada peça diz o seu nível, de 1 a 5; quanto maior, mais nobre e mais elaborada)
- 1: ferro cru cinzento, couro marrom simples, nenhum enfeite. Peça barata.
- 2: aço mais limpo, um anel ou friso de latão, couro escuro.
- 3: aço bem polido, detalhes de bronze escurecido, uma gravação rasa e simples.
- 4: aço escuro de qualidade, detalhes em ouro velho, formas mais elaboradas e imponentes.
- 5: obra-prima: material raro, ouro velho, desenho rico em formas grandes. Ainda sem brilho.

ENQUADRAMENTO
- Uma única peça, inteira, da ponta ao fim do cabo, sem cortar nada, ocupando quase toda a diagonal da imagem: ponta no canto de cima à direita, cabo no canto de baixo à esquerda, com uma pequena margem livre em volta.
- Vista de lado, de frente para a face larga da lâmina (ou da cabeça do machado, da maça ou da ponta da lança), com um giro leve, de uns 15 graus, só para aparecer a espessura do metal. Sem perspectiva: nenhuma parte parece maior por estar mais perto e a ponta não encolhe, como uma prancha de desenho técnico pintada.
- Fundo liso cinza-claro, uniforme. Sem chão, sem suporte, sem parede, sem bainha, sem mão, sem personagem, sem texto, sem moldura, sem marca-d'água, sem sombra projetada.
- Luz neutra e uniforme, de cima e da frente. Reflexo suave de metal, sem ponto estourado.
- Imagem quadrada, em alta resolução.

FORMA (a peça vai ficar na mão fechada de um personagem de 1,80 m)
- Cabo reto e limpo, envolto em couro liso e apertado ou em metal liso. Nada pendurado: sem fita solta, corrente, borla, cordão ou penduricalho, a não ser que a descrição da peça peça.
- Peça de uma mão: cabo de um punho e meio (uns 15 cm). Peça de duas mãos: cabo de dois punhos e meio ou mais (uns 28 cm ou mais). Peça de haste: o trecho onde as mãos seguram é marcado com couro.
- Guarda (a peça entre a lâmina e o cabo) e pomo (a peça no fim do cabo) bem definidos e maciços.
- Lâmina igual dos dois lados, a não ser que a descrição diga outra coisa.
- Lâminas e cabeças com espessura de verdade, não de papel.
- Respeite o tamanho da descrição: ele diz o comprimento total da peça perto de um personagem de 1,80 m.

Não copie o visual de nenhum jogo, marca ou artista existente.

AS PEÇAS DESTA PARTE (peças raras, 9 no total, da mais simples à mais nobre)

1. Espada sagrada alada (uma mão, cerca de 1,15 m no total, acabamento 5). Espada de uma mão, branca e dourada: lâmina reta de aço muito claro com um sulco de ouro velho. A guarda são duas asas abertas de penas grandes e simples, de ouro velho. Cabo de couro branco-acinzentado. Pomo em gota de ouro velho. Sagrada, sem brilho.

2. Lança do dragão nobre (duas mãos, cerca de 2,4 m no total, acabamento 5). Lança nobre: ponta larga de aço com duas aletas laterais em forma de asas abertas. Abaixo da ponta, uma gola grande de ouro velho esculpida como cabeça de dragão rugindo, de formas grandes (focinho, olhos fundos, dois chifres para trás), com a ponta saindo da boca. Haste de metal escuro com anéis de ouro velho.

3. Espada negra de dentes (duas mãos, cerca de 1,6 m no total, acabamento 5). Espada enorme de duas mãos em aço negro: lâmina larga com o gume recortado em dentes grandes perto da base e liso no resto, ponta larga. Guarda com chifres grossos. Detalhes vermelho-escuros. Cabo longo de couro preto. Pomo pesado em ponta.

4. Espada da alvorada (duas mãos, cerca de 1,55 m no total, acabamento 5). Espada de duas mãos: lâmina larga de aço claro que passa para ouro velho perto da guarda. A guarda é um meio-disco de ouro velho com raios curtos e grossos virados para a ponta, como um sol nascendo. Cabo de couro vermelho-escuro. Pomo em losango.

5. Espada de pente (uma mão, cerca de 1,1 m no total, acabamento 5). Espada de uma mão com um só gume liso; as costas da lâmina são recortadas em dentes de pente profundos e retos. Aço escuro com o fio claro. Guarda em barra larga. Cabo de couro preto com anéis de prata. Pomo em disco.

6. Espada de gume ondulado (uma mão, cerca de 1,15 m no total, acabamento 5). Espada longa de uma mão com os dois gumes ondulados do começo ao fim em sete ondas regulares, médias, como uma chama. Aço claro. Guarda em cruz com braços longos e retos e um anel grosso de cada lado. Cabo de couro preto. Pomo em pera.

7. Espada de cavaleiro nobre (uma mão, cerca de 1,1 m no total, acabamento 5). Espada nobre de cavaleiro, de uma mão: lâmina reta e larga de aço prateado, com sulco central. Guarda em cruz com as pontas em ponta de flecha, de prata e azul-escuro esmaltado. Cabo de couro azul-escuro. Pomo com uma placa de brasão lisa.

8. Lâmina de osso (uma mão, cerca de 1,1 m no total, acabamento 5). Lâmina feita de osso cor de marfim, talhado, com saliências de vértebra ao longo das costas e um fio de aço escuro embutido no gume. A guarda são duas costelas curvas. Cabo de couro preto. Pomo em forma de nó de osso.

9. Peça de haste régia (duas mãos, cerca de 2,4 m no total, acabamento 5). Peça de haste de duas mãos, a mais imponente: lâmina larga em forma de folha com duas lâminas menores em meia-lua na base, voltadas para os lados. Aço escuro e ouro velho em formas grandes. Haste de metal escuro com anéis de ouro velho.

Comece agora pela peça 1.
```

## 8. Bloco de estilo, para pedidos avulsos

Cole uma vez numa conversa nova; depois cole o pedido avulso da arma. Se estiver na mesma conversa da parte, cole só o pedido avulso.

```text
Você vai criar ilustrações de itens de equipamento para o catálogo de um videogame de RPG de fantasia medieval sombria. São adereços fictícios de um herói de armadura, pintados como arte de jogo; nenhum é um objeto real. Todos pertencem ao mesmo herói e precisam parecer saídos da mesma forja. Cada ilustração vai virar um modelo 3D do jogo e aparecer na mão do personagem, visto de cima e de longe, pequeno na tela.

Vou mandar uma peça por vez. Para cada pedido, gere uma única imagem e pare.

ESTILO
- Ilustração de item de jogo, em pintura digital feita à mão, estilizada, de fantasia medieval sombria, como as pranchas de itens de um livro de RPG. Dá para ver a pincelada. O item tem volume, peso e marcas de uso, mas é claramente uma pintura de fantasia: não é fotografia, não é render realista e não parece um objeto do mundo real. Também não é desenho infantil nem anime.
- Metais foscos e gastos, com riscos de uso e bordas polidas pelo uso: ferro escuro, aço acinzentado, bronze escurecido, prata escura e ouro velho. Couro escuro bem apertado. Madeira escura.
- Formas grandes e claras, silhueta forte, que se reconhece de longe numa tela pequena. Nada de filigrana fina, arabesco miúdo, pedrinhas pequenas, letras ou runas pequenas. Gravação, quando houver, rasa, larga e simples.
- Sem brilho mágico, sem aura, sem fogo, sem raio, sem fumaça, sem partículas, sem lâmina luminosa. A peça aparece apagada, só com a cor do material: os efeitos são feitos depois.

ACABAMENTO (cada peça diz o seu nível, de 1 a 5; quanto maior, mais nobre e mais elaborada)
- 1: ferro cru cinzento, couro marrom simples, nenhum enfeite. Peça barata.
- 2: aço mais limpo, um anel ou friso de latão, couro escuro.
- 3: aço bem polido, detalhes de bronze escurecido, uma gravação rasa e simples.
- 4: aço escuro de qualidade, detalhes em ouro velho, formas mais elaboradas e imponentes.
- 5: obra-prima: material raro, ouro velho, desenho rico em formas grandes. Ainda sem brilho.

ENQUADRAMENTO
- Uma única peça, inteira, da ponta ao fim do cabo, sem cortar nada, ocupando quase toda a diagonal da imagem: ponta no canto de cima à direita, cabo no canto de baixo à esquerda, com uma pequena margem livre em volta.
- Vista de lado, de frente para a face larga da lâmina (ou da cabeça do machado, da maça ou da ponta da lança), com um giro leve, de uns 15 graus, só para aparecer a espessura do metal. Sem perspectiva: nenhuma parte parece maior por estar mais perto e a ponta não encolhe, como uma prancha de desenho técnico pintada.
- Fundo liso cinza-claro, uniforme. Sem chão, sem suporte, sem parede, sem bainha, sem mão, sem personagem, sem texto, sem moldura, sem marca-d'água, sem sombra projetada.
- Luz neutra e uniforme, de cima e da frente. Reflexo suave de metal, sem ponto estourado.
- Imagem quadrada, em alta resolução.

FORMA (a peça vai ficar na mão fechada de um personagem de 1,80 m)
- Cabo reto e limpo, envolto em couro liso e apertado ou em metal liso. Nada pendurado: sem fita solta, corrente, borla, cordão ou penduricalho, a não ser que a descrição da peça peça.
- Peça de uma mão: cabo de um punho e meio (uns 15 cm). Peça de duas mãos: cabo de dois punhos e meio ou mais (uns 28 cm ou mais). Peça de haste: o trecho onde as mãos seguram é marcado com couro.
- Guarda (a peça entre a lâmina e o cabo) e pomo (a peça no fim do cabo) bem definidos e maciços.
- Lâmina igual dos dois lados, a não ser que a descrição diga outra coisa.
- Lâminas e cabeças com espessura de verdade, não de papel.
- Respeite o tamanho da descrição: ele diz o comprimento total da peça perto de um personagem de 1,80 m.

Não copie o visual de nenhum jogo, marca ou artista existente.
```

## 9. Pedidos avulsos

### Parte 1: espadas

**E01: Espada Curta** (Short Sword)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Espada curta simples (uma mão, cerca de 0,75 m no total, acabamento 1). Lâmina reta de dois gumes, curta e de largura média, com ponta triangular simples e um sulco raso no meio. Guarda reta e curta: uma barra de ferro de pontas arredondadas. Cabo de couro marrom. Pomo redondo e liso. Peça de recruta, honesta, sem nenhum enfeite.
```

**E02: Punhal de Ferro** (Kris)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Punhal (uma mão, cerca de 0,45 m no total, acabamento 1). Punhal curto: lâmina reta de dois gumes, larga na base e afinando até uma ponta aguda, com nervura central bem marcada. Guarda pequena e reta, pouco mais larga que a lâmina. Cabo curto de couro marrom. Pomo pequeno em bola. Tem de parecer claramente menor que uma espada: pouco mais que um antebraço.
```

**E03: Florete de Duelo** (Rapier)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Florete (uma mão, cerca de 1,0 m no total, acabamento 1). Florete: lâmina muito estreita e longa, quase uma vareta de aço de seção em losango, feita para estocar, com ponta muito fina. Proteção da mão de duelista com formas grossas e simples: uma pequena concha de ferro sobre o cabo e um único aro grosso curvo que vai da guarda até o pomo. Guarda em cruz com braços retos e finos. Pomo em forma de pera.
```

**E04: Espada do Assassino** (Sword of Assassin)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Espada estreita escura (uma mão, cerca de 0,9 m no total, acabamento 2). Lâmina estreita e afilada de dois gumes, mais longa que a da espada curta, que vai afinando devagar até uma ponta muito aguda. Aço escurecido, quase grafite, com os dois fios mais claros. Guarda pequena e curva, com as duas pontas viradas para a lâmina. Cabo de couro preto. Pomo em forma de gota. Visual de peça ágil e furtiva.
```

**E05: Catana Temperada** (Katana)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Espada curva oriental (uma mão, cerca de 1,0 m no total, acabamento 2). Lâmina de um só gume, com curvatura suave e contínua e ponta inclinada; ao longo do fio, uma faixa clara de têmpera com contorno ondulado largo. Guarda redonda em disco pequeno e grosso, sem recortes finos. Cabo longo e reto, envolto em faixa escura cruzada e bem apertada, formando losangos, sem nenhuma ponta solta. Tampa de metal simples no fim do cabo.
```

**E06: Gládio** (Gladius)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Gládio (uma mão, cerca de 0,75 m no total, acabamento 2). Gládio: lâmina curta e larga, de dois gumes paralelos por quase todo o comprimento, que fecha de repente numa ponta triangular curta. Aço claro. Guarda oval, grossa e arredondada, de bronze escurecido. Cabo de madeira escura com sulcos largos para os dedos. Pomo em bola grande de bronze. Mais larga e robusta que a espada curta, com o metal cor de bronze.
```

**E07: Cutelo de Guerra** (Falchion)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Cutelo (uma mão, cerca de 0,9 m no total, acabamento 2). Lâmina de um só gume, com as costas retas e grossas; a lâmina se alarga perto da ponta e o fio faz uma curva até encontrar as costas, como um cutelo longo. Aço acinzentado com uma faixa mais escura ao longo das costas. Guarda reta de ferro com as pontas viradas para baixo. Cabo de couro marrom-escuro. Pomo em disco.
```

**E08: Espada da Serpente** (Serpent Sword)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Espada da serpente (uma mão, cerca de 0,95 m no total, acabamento 3). Lâmina reta de dois gumes que ondula em três curvas largas e suaves, como o corpo de uma cobra. Aço com reflexo verde-escuro. Guarda em forma de serpente estilizada, de formas grossas, com a cabeça da cobra no centro, de onde sai a lâmina. Cabo de couro verde-escuro. Pomo em forma de cauda enrolada, compacta e fechada.
```

**E09: Espada da Salamandra** (Sword of Salamander)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Espada de duas mãos cor de brasa (duas mãos, cerca de 1,3 m no total, acabamento 3). Espada de duas mãos. Lâmina larga e reta de dois gumes; perto da guarda, os gumes têm três recortes largos em forma de labareda, e depois seguem retos até a ponta. Metal vermelho-alaranjado escuro, cor de brasa apagada, sem nenhum brilho. Guarda com dois braços grossos curvados para cima como chamas. Cabo longo de couro vermelho-escuro. Pomo em gota facetada.
```

**E10: Lâmina Larga** (Blade)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Lâmina larga de um gume (uma mão, cerca de 1,05 m no total, acabamento 3). Lâmina larga de um só gume, de costas retas e grossas, que se alarga em direção à ponta; a ponta é cortada em ângulo reto e forma um bico agudo do lado do fio. Perto da guarda, um palmo da lâmina sem fio. Aço claro no fio e uma faixa escura nas costas. Guarda robusta de aço com as pontas curvadas para a frente e uma placa pontuda que desce sobre a base da lâmina. Cabo de couro preto com anéis de bronze. Pomo facetado.
```

**E11: Sabre Pálido** (Light Saber)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Sabre claro de duas mãos (duas mãos, cerca de 1,4 m no total, acabamento 3). Sabre de duas mãos: lâmina longa, estreita e levemente curva, de um só gume, em aço muito claro, quase prateado, com um sulco estreito perto das costas. Guarda em cruz com braços retos e curtos de prata escura. Cabo longo de couro cinza-claro com dois anéis de prata. Pomo em disco. É claro só pela cor do metal: nada brilha.
```

**E12: Espada Lendária** (Legendary Sword)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Espada larga de cavaleiro (duas mãos, cerca de 1,35 m no total, acabamento 4). Espada de duas mãos de cavaleiro heroico: lâmina reta, larga, de dois gumes, com um sulco largo no meio. Guarda em cruz larga de ouro velho, com as pontas em flor-de-lis grossa e simples. Cabo de couro azul-escuro com anéis de ouro velho. Pomo em roda de ouro velho com um disco liso no centro.
```

**E13: Lâmina Dupla** (Double Blade)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Lâmina dupla (uma mão, cerca de 1,0 m no total, acabamento 4). A lâmina se divide em duas lâminas finas e paralelas, separadas por um vão estreito ao longo de quase todo o comprimento, que se juntam numa ponta só. Aço claro. Guarda reta e larga, em barra de aço escuro com pontas quadradas. Cabo de couro escuro. Pomo em losango de ouro velho.
```

**E14: Espada Gigante** (Giant Sword)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Espada gigante (duas mãos, cerca de 1,55 m no total, acabamento 4). Espada enorme de duas mãos: lâmina reta, muito larga e longa, de dois gumes, com sulco central largo e um trecho sem fio perto da guarda. Aço escuro azulado com os fios claros. Guarda larga e maciça, reta, de aço escuro com um centro em losango de ouro velho. Cabo bem longo de couro preto, com um anel no meio. Pomo grande e pesado, em losango facetado. Imponente e sóbria.
```

**E15: Espada Solar** (Heliacal Sword)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Espada do sol (duas mãos, cerca de 1,4 m no total, acabamento 4). Espada de duas mãos com tema de sol. Lâmina larga e reta de aço claro, com uma faixa de ouro velho ao longo do meio. A guarda é um grande disco de ouro velho, como um sol, com raios curtos e grossos em volta; a lâmina sai do disco. Cabo de couro vermelho-escuro. Pomo em pequeno disco solar.
```

**E16: Espada do Relâmpago** (Lightning Sword)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Espada do relâmpago (uma mão, cerca de 1,0 m no total, acabamento 4). Lâmina de dois gumes com o contorno em zigue-zague largo, três quebras grandes de cada lado, como um raio desenhado. Aço prateado-azulado. Guarda com braços angulosos, também em forma de raio. Cabo de couro azul-escuro. Pomo em ponta. Nenhum brilho: o raio está só na forma.
```

**E17: Espada de Cristal** (Crystal Sword)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Espada de cristal (duas mãos, cerca de 1,5 m no total, acabamento 5). Espada de duas mãos com a lâmina de cristal azul-pálido leitoso, quase opaco, cortada em facetas grandes e planas, como uma pedra lapidada comprida. Nenhuma luz interna. Guarda e cabo de prata escura; a guarda segura a base do cristal com garras grossas. Cabo longo de couro azul-escuro. Pomo com um cristal grande facetado preso em prata.
```

**E18: Espada da Destruição** (Sword of Destruction)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Espada da destruição (uma mão, cerca de 1,15 m no total, acabamento 5). Espada longa de uma mão, a mais imponente: lâmina de aço negro de dois gumes, com os fios vermelho-escuros, e três espinhos grossos curvados para trás saindo dos lados perto da base. Guarda com dois chifres curvos para a frente. Cabo de couro vermelho-escuro. Pomo em garra fechada, compacta. Cor escura, sem brilho.
```

### Parte 2: machados

**M01: Machadinha** (Small Axe)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Machadinha (uma mão, cerca de 0,55 m no total, acabamento 1). Machadinha simples: cabeça pequena de ferro com uma lâmina reta, presa num cabo reto de madeira. Couro só no fim do cabo. Nenhum enfeite.
```

**M02: Machado de Mão** (Hand Axe)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Machado de mão (uma mão, cerca de 0,65 m no total, acabamento 1). Machado de uma mão: cabeça de ferro um pouco maior que a da machadinha, com o fio curvo em leque que desce abaixo do olho do cabo, e um pequeno martelo do lado oposto. Cabo de madeira com dois anéis de ferro e couro no fim.
```

**M03: Machado de Duas Lâminas** (Double Axe)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Machado de duas lâminas (uma mão, cerca de 0,75 m no total, acabamento 2). Machado de uma mão com duas lâminas iguais e simétricas, em leque, uma de cada lado do cabo, e uma ponta curta no topo. Aço acinzentado. Cabo de madeira escura com couro e um anel de latão.
```

**M04: Tomahawk** (Tomahawk)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Machado leve de lâmina estreita (uma mão, cerca de 0,7 m no total, acabamento 2). Machado leve: lâmina estreita e comprida, levemente curva, com um espigão pontudo do lado oposto. Cabo fino e reto de madeira clara, com couro no fim. Sem penas e sem nada pendurado.
```

**M05: Machado de Batalha** (Battle Axe)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Machado grande (duas mãos, cerca de 1,2 m no total, acabamento 3). Machado grande de duas mãos, com duas lâminas largas em meia-lua, uma de cada lado, e uma ponta de lança curta no topo. Cabo longo de madeira escura reforçado com tiras de ferro e couro onde as mãos seguram.
```

**M06: Machado Nobre** (Nikkea Axe)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Machado de lâmina única com ganchos (duas mãos, cerca de 1,2 m no total, acabamento 3). Machado de duas mãos com uma lâmina única e larga: o fio é um arco amplo e as costas da lâmina são recortadas em dois ganchos curvos. Cabeça de aço com uma placa de bronze escurecido no meio. Do outro lado do cabo, um contrapeso curto e quadrado. Cabo de metal escuro com couro.
```

**M07: Machado do Abismo** (Larkan Axe)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Machado pesado escuro (duas mãos, cerca de 1,25 m no total, acabamento 4). Machado de duas mãos com uma lâmina única enorme e escura, quase retangular, com o fio levemente curvo e os cantos em bico. Do outro lado, uma contralâmina pequena em bico. Uma gravação rasa e larga no centro da lâmina. Cabo de aço escuro com anéis de ouro velho e couro.
```

**M08: Machado Crescente** (Crescent Axe)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Machado de lua crescente (duas mãos, cerca de 1,3 m no total, acabamento 4). Machado de duas mãos com uma lâmina em forma de lua crescente enorme: as duas pontas da lua se curvam de volta até quase encostar no cabo. Aço claro com a borda de dentro em ouro velho. Cabo longo de aço escuro com couro.
```

**M09: Machado do Dragão do Caos** (Chaos Dragon Axe)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Machado do dragão (duas mãos, cerca de 1,35 m no total, acabamento 5). Machado de duas mãos, o mais nobre dos machados. Metal quase preto com reflexo vermelho-escuro, fio mais claro. A lâmina tem o contorno de uma asa de dragão: fio liso e curvo, costas recortadas em três pontas largas. Escamas grandes em relevo na cabeça e um chifre curvo no topo, no lugar da ponta. Cabo de metal escuro com couro. O vermelho é só a cor do metal: nada brilha.
```

### Parte 3: maças e martelos

**C01: Maça de Ferro** (Mace)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Maça de aletas (uma mão, cerca de 0,7 m no total, acabamento 1). Maça simples: cabeça de ferro com seis aletas retas em volta, como as de uma estrela, presa num cabo de ferro reto com couro marrom. Pomo pequeno em bola.
```

**C02: Estrela da Manhã** (Morning Star)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Maça de bola com pontas (uma mão, cerca de 0,75 m no total, acabamento 2). Bola de ferro com pontas cônicas grossas em volta, presa direto no topo de um cabo reto (sem corrente). Cabo de madeira escura com anéis de latão e couro.
```

**C03: Mangual** (Flail)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Mangual (uma mão, cerca de 0,85 m no total, acabamento 2). Mangual: cabo curto e reto de madeira com couro; na ponta, uma argola de ferro e uma corrente curta de três elos grossos que pende reta para baixo, terminando numa bola de ferro com pontas grossas. Elos grandes e simples, nada fino.
```

**C04: Grande Martelo** (Great Hammer)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Martelo grande (duas mãos, cerca de 1,2 m no total, acabamento 3). Martelo de duas mãos: cabeça grande e retangular de ferro escuro, com uma face plana e a outra com um bico curto; cantos reforçados com placas de bronze escurecido. Cabo longo de metal com couro onde as mãos seguram.
```

**C05: Estrela de Cristal** (Crystal Morning Star)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Maça de cristal (duas mãos, cerca de 1,2 m no total, acabamento 5). Maça de duas mãos: cabeça grande de cristal azul-pálido leitoso, quase opaco, com pontas de cristal grandes e facetadas em volta, presa por garras grossas de prata escura. Nenhuma luz interna. Cabo longo de prata escura com couro azul-escuro.
```

### Parte 4: lanças e armas de haste

**H01: Acha Dupla** (Double Poleaxe)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Peça de haste com duas lâminas (duas mãos, cerca de 2,0 m no total, acabamento 1). Peça de haste: haste longa de madeira com anéis de ferro; no topo, duas lâminas de machado pequenas e iguais, uma de cada lado, e uma ponta curta e reta acima delas. Ferro simples.
```

**H02: Lança do Dragão** (Dragon Lance)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Lança de cavaleiro (duas mãos, cerca de 2,2 m no total, acabamento 2). Lança de cavaleiro: ponta de ferro longa e afinada em cone, com duas pequenas aletas em forma de barbatana na base. Logo acima de onde as mãos seguram, um disco de ferro em funil protege a mão. Haste reta de madeira escura com couro no trecho da empunhadura.
```

**H03: Alabarda** (Halberd)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Alabarda (duas mãos, cerca de 2,2 m no total, acabamento 2). Alabarda: no topo de uma haste longa, uma ponta de lança reta; abaixo dela, de um lado uma lâmina de machado larga, do outro um gancho curvo pontudo. Aço acinzentado, haste de madeira escura com anéis de latão.
```

**H04: Lança** (Spear)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Lança (duas mãos, cerca de 2,0 m no total, acabamento 2). Lança simples e robusta: ponta de aço em losango, com nervura central forte, presa por uma gola de ferro; haste de madeira escura com três anéis de ferro e couro onde as mãos seguram; ponteira de ferro no pé.
```

**H05: Tridente Gigante** (Giant Trident)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Tridente grande (duas mãos, cerca de 2,2 m no total, acabamento 3). Tridente grande: três dentes retos e grossos, o do meio mais longo, cada um com uma farpa na ponta, saindo de uma base larga de bronze escurecido. Haste de metal escuro com couro.
```

**H06: Bardiche** (Berdysh)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Machado de haste em meia-lua longa (duas mãos, cerca de 2,1 m no total, acabamento 3). Peça de haste com uma lâmina de machado muito comprida e estreita em meia-lua, presa à haste em dois pontos, com a ponta de cima em ponta de lança e passando do topo da haste. Aço acinzentado, haste de madeira escura com anéis de bronze.
```

**H07: Lança Leve** (Light Spear)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Lança clara e elegante (duas mãos, cerca de 2,2 m no total, acabamento 3). Lança elegante e leve: ponta longa e fina de aço muito claro, em forma de folha, com nervura; gola de prata escura com duas pequenas aletas. Haste fina de madeira clara, quase branca, com anéis de prata escura e couro cinza onde as mãos seguram.
```

**H08: Lança da Serpente** (Serpent Spear)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Lança da serpente (duas mãos, cerca de 2,3 m no total, acabamento 4). Lança com a ponta longa e ondulada em três curvas largas, como uma cobra, em aço com reflexo verde-escuro. A gola é uma cabeça de cobra de formas grossas, com a ponta saindo da boca. Haste de metal escuro com escamas gravadas rasas e anéis de ouro velho.
```

**H09: Grande Foice** (Great Scythe)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Foice grande (duas mãos, cerca de 2,1 m no total, acabamento 4). Foice: lâmina longa e curva, presa no topo da haste quase em ângulo reto, com o fio do lado de dentro da curva. Aço escuro, borda mais clara, junção de ouro velho. Haste reta de metal escuro com couro onde as mãos seguram.
```

**H10: Podão Infernal** (Bill of Balrog)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Peça de haste demoníaca (duas mãos, cerca de 2,3 m no total, acabamento 5). Peça de haste de aspecto sombrio: no topo, uma lâmina larga com um gancho grande curvado para a frente, uma ponta reta acima e dois chifres curvos para trás na base. Metal negro com reflexo vermelho-escuro e detalhes de ouro velho. Haste de metal escuro com couro.
```

### Parte 5 (opcional)

**X01: Espada Divina do Arcanjo** (Divine Sword of Archangel)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Espada sagrada alada (uma mão, cerca de 1,15 m no total, acabamento 5). Espada de uma mão, branca e dourada: lâmina reta de aço muito claro com um sulco de ouro velho. A guarda são duas asas abertas de penas grandes e simples, de ouro velho. Cabo de couro branco-acinzentado. Pomo em gota de ouro velho. Sagrada, sem brilho.
```

**X02: Lança Dracônica** (Dragon Spear)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Lança do dragão nobre (duas mãos, cerca de 2,4 m no total, acabamento 5). Lança nobre: ponta larga de aço com duas aletas laterais em forma de asas abertas. Abaixo da ponta, uma gola grande de ouro velho esculpida como cabeça de dragão rugindo, de formas grandes (focinho, olhos fundos, dois chifres para trás), com a ponta saindo da boca. Haste de metal escuro com anéis de ouro velho.
```

**X03: Quebra-Trevas** (Dark Breaker)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Espada negra de dentes (duas mãos, cerca de 1,6 m no total, acabamento 5). Espada enorme de duas mãos em aço negro: lâmina larga com o gume recortado em dentes grandes perto da base e liso no resto, ponta larga. Guarda com chifres grossos. Detalhes vermelho-escuros. Cabo longo de couro preto. Pomo pesado em ponta.
```

**X04: Alvorada** (Daybreak)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Espada da alvorada (duas mãos, cerca de 1,55 m no total, acabamento 5). Espada de duas mãos: lâmina larga de aço claro que passa para ouro velho perto da guarda. A guarda é um meio-disco de ouro velho com raios curtos e grossos virados para a ponta, como um sol nascendo. Cabo de couro vermelho-escuro. Pomo em losango.
```

**X05: Quebra-Espadas** (Sword Breaker)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Espada de pente (uma mão, cerca de 1,1 m no total, acabamento 5). Espada de uma mão com um só gume liso; as costas da lâmina são recortadas em dentes de pente profundos e retos. Aço escuro com o fio claro. Guarda em barra larga. Cabo de couro preto com anéis de prata. Pomo em disco.
```

**X06: Flamberga** (Flamberge)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Espada de gume ondulado (uma mão, cerca de 1,15 m no total, acabamento 5). Espada longa de uma mão com os dois gumes ondulados do começo ao fim em sete ondas regulares, médias, como uma chama. Aço claro. Guarda em cruz com braços longos e retos e um anel grosso de cada lado. Cabo de couro preto. Pomo em pera.
```

**X07: Lâmina do Cavaleiro** (Knight Blade)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Espada de cavaleiro nobre (uma mão, cerca de 1,1 m no total, acabamento 5). Espada nobre de cavaleiro, de uma mão: lâmina reta e larga de aço prateado, com sulco central. Guarda em cruz com as pontas em ponta de flecha, de prata e azul-escuro esmaltado. Cabo de couro azul-escuro. Pomo com uma placa de brasão lisa.
```

**X08: Lâmina de Osso** (Bone Blade)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Lâmina de osso (uma mão, cerca de 1,1 m no total, acabamento 5). Lâmina feita de osso cor de marfim, talhado, com saliências de vértebra ao longo das costas e um fio de aço escuro embutido no gume. A guarda são duas costelas curvas. Cabo de couro preto. Pomo em forma de nó de osso.
```

**X09: Haste Real Ancestral** (Beuroba)

```text
Item fictício para um videogame de RPG de fantasia, em ilustração pintada à mão e estilizada (não é fotografia nem objeto real). Gere só esta peça, com todas as regras de estilo, acabamento, enquadramento e forma. Uma imagem, e pare.

Peça de haste régia (duas mãos, cerca de 2,4 m no total, acabamento 5). Peça de haste de duas mãos, a mais imponente: lâmina larga em forma de folha com duas lâminas menores em meia-lua na base, voltadas para os lados. Aço escuro e ouro velho em formas grandes. Haste de metal escuro com anéis de ouro velho.
```

## 10. O que não deu para confirmar e o que cabe ao Diretor

**Sem fonte:** a aparência das 51 armas (seção 2); a versão exata em que entrou cada uma das 9 da Parte 5; se o Kris do original tem lâmina reta ou ondulada (o pedido usa reta); os comprimentos em metros (proposta, pelo tamanho no inventário do original).

**Escolhas do Diretor:**

1. **42 ou 51 armas** (seção 1). Recomendação: 42, a lista da era que o projeto segue.
2. **Encaixe das armas atuais**: A, B ou C (seção 5). Recomendação: A.
3. **Nomes propostos** (tabela, seção 4).
4. **Mangual (C03):** a corrente é a própria arma e vai contra a regra "nada pendurado". O pedido pede três elos grossos pendendo retos; no modelo 3D ela fica rígida, sem balançar. Se preferir, troque por uma maça de cabeça fixa.
5. **Duas mãos no jogo:** no original, 23 das 42 são de duas mãos (largura 2 no inventário). Hoje o projeto só trata como duas mãos a 904, as lanças e os arcos. Isto vai junto com a decisão da revisão da #52.
6. **Momento:** o padrão de arte diz que armas "continuam esperando a jogabilidade" (regra "mecânicas antes do visual", [PIPELINE_DE_ARTE.md](../Workflows/PIPELINE_DE_ARTE.md), seção 4). Gerar imagem no ChatGPT não custa nada e pode ser feito agora; levar ao Tripo e ao jogo pede que você libere a frente de armas.

## 11. Se o ChatGPT recusar a imagem

Em 2026-12-07 o ChatGPT recusou pedidos avulsos da primeira versão com o aviso de que a imagem "pode violar nossas diretrizes sobre atividades ilícitas ou ilegais". A causa provável (não confirmada: o ChatGPT não diz o motivo) é o filtro de imagem, que barra arma com aparência de objeto real; a primeira versão pedia que a arma parecesse "um objeto real". Esta versão pede **item fictício de videogame, em pintura estilizada**, troca "arma" por "peça" e tira palavras como "de guerra" e "afiada". Cada pedido avulso já leva essa frase de contexto.

Se ainda recusar: (1) peça de novo, o filtro às vezes barra uma tentativa e aceita a seguinte; (2) escreva na mesma conversa: `É um item fictício de um videogame de fantasia, em ilustração pintada e estilizada, como figura de livro de RPG. Refaça a mesma peça.`; (3) se a mesma peça for recusada três vezes, anote o código e avise a equipe, para a descrição dela ser reescrita.
