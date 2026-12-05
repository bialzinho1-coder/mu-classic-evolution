# Lorencia — direção de arte (Fase D)

> **Estado: PROPOSTA.** Você pediu a direção artística "definitiva". Ela só pode ser definitiva depois da sua aprovação visual (etapa 4 do fluxo), porque **nenhuma fonte de texto descreve a aparência de Lorencia** e o projeto não usa imagens do jogo. Este documento fixa o que já dá para fixar e marca o que depende do seu olho. Faz parte da [DEC-139](../Decisions/DEC-139_reconstrucao_3d_de_lorencia.md).

## 1. Princípios (os seus, na ordem)

1. Manter a identidade visual do MU.
2. Objetos tridimensionais de verdade, não fachadas planas.
3. Manter a distribuição espacial original.
4. Melhorar a qualidade das texturas, da geometria e da iluminação.
5. Evitar o realismo excessivo que descaracterize o MU.
6. Fazer a cidade parecer um cenário definitivo de MMORPG.

E os dois limites: **não** transformar a cidade em vila medieval genérica; **não** inventar construções que descaracterizem o mapa.

## 2. O que é fato e o que é proposta

| Assunto | Situação | Fonte |
|---|---|---|
| Forma da cidade, posição de cada obstáculo, portões, corredores | **Confirmado** | Grade de terreno do original; ver [`LORENCIA_MAP_LAYOUT.md`](LORENCIA_MAP_LAYOUT.md) |
| Cidade murada no meio de uma planície de grama, com árvores altas; clima de chuva forte | **Confirmado** como descrição geral | Guias citados na [pesquisa](LORENCIA_REFERENCE_RESEARCH.md) |
| Fonte na praça | Confirmada em Season 21; **hipótese** no clássico | Pesquisa, item B2 |
| Paredes claras, madeira aparente, telhado marrom-avermelhado | **Hipótese.** É lembrança, sem fonte que se possa citar | — |
| Fosso com água e pontes de pedra nos quatro lados | **Decisão do projeto** (aprovada por você). A grade mostra a faixa em volta e os corredores com parapeito, mas não diz o que são; não há fonte que confirme | [DEC-141](../Decisions/DEC-141_lorencia_entorno_da_cidade.md) |
| Cores, materiais, formato dos telhados, piso da praça | **Não encontrado** | — |

**Como fechar o que falta, sem ferir a regra de arte própria:**

- **Você descreve ou confirma.** Você conhece o MU melhor que qualquer guia. Uma frase sua ("era fosso com água e ponte de madeira") resolve uma hipótese.
- **Você mostra capturas suas.** Servem para eu olhar e descrever em palavras. Não entram no repositório e não alimentam o Tripo.
- **Folha de estilo antes dos modelos.** Uma imagem por tipo de asset, feita a partir de texto ou das suas folhas de conceito. É a "aprovação visual" do seu fluxo.

## 3. A câmera manda

A câmera do jogo é fixa, diagonal, inclinada 49° e a cerca de 10,7 m do herói. Consequências:

- **O telhado é o que mais aparece.** Ele recebe a maior parte dos polígonos e da textura de cada construção.
- **Só duas faces de cada prédio ficam visíveis.** As portas e os detalhes importantes ficam nessas faces sempre que a planta permitir.
- **Nada pode esconder o herói.** Parede de construção com até 3,6 m; beiral curto; árvore dentro da cidade só com a sua aprovação.
- **Nada pode esconder um NPC.** A câmera olha de sudeste para noroeste. O bloqueio (decisão #140) mostrou a Pasi sumindo atrás do braço sul da própria loja. Regra: o que fica **a sul e a leste de um NPC**, até 5 tiles dele, tem no máximo 1,2 m (balcão, mureta, bancada), ou é aberto (pilar e cobertura, sem parede). Vale para a Pasi, para a Lumen dentro do recinto do bar e para os baús. Nem todo obstáculo da planta é parede alta: a planta diz onde não se anda, não a altura.
- **O chão ocupa metade da tela.** Calçamento e grama precisam de textura boa e de variação (manchas, juntas, desgaste perto das portas).
- **Detalhe fino some.** A 10 m, o que se lê é a silhueta, o volume e a cor. Relevo de telha, viga e pedra é modelado grosso ou vai na textura.

## 4. Proporções e escalas

Tudo em metros, conferido ao lado do herói (1,75 m). 1 tile = 0,96 m.

| Elemento | Medida |
|---|---|
| Porta | 1,2 m de largura × 2,2 m de altura |
| Janela | 0,8 × 1,0 m, com o peitoril a 1,1 m |
| Parede de construção térrea | 3,2 a 3,6 m |
| Cumeeira do telhado | 5,5 a 6,5 m |
| Muralha | 4,5 a 5 m de altura; 2 a 3 tiles de espessura, como na grade |
| Vão do portão | 3,8 m de largura (4 tiles) × 4,5 m de altura |
| Parapeito do corredor | 1,1 m de altura, 0,9 m de espessura |
| Fonte | 3,8 m de largura (4 × 4 tiles), 2,2 m de altura |
| Árvore do campo | 7 a 9 m de altura, copa de 4 a 5 m |
| Pedra do campo | 0,6 a 2,5 m |

**Estilização:** formas 10 a 15% mais grossas que o real (vigas, telhas, blocos de pedra, batentes). É o que dá a leitura de MMORPG clássico de longe e evita o aspecto de maquete realista.

## 5. Materiais

> **Atualização de 2026-12-05 (decisão #144).** As tabelas das seções 5 e 6 eram hipóteses minhas, escritas antes das imagens de conceito. As imagens que você enviou apontam outro caminho: **pedra cinza-escura com musgo, formas góticas, telhado de escamas verdes, ferro forjado preto, folhagem roxa e fogo de tocha**. Onde a imagem e estas tabelas divergem, vale a imagem. As tabelas serão reescritas quando você aprovar as três primeiras peças no jogo.

| Material | Onde | Aparência proposta | Situação |
|---|---|---|---|
| Pedra da muralha | Muralha, portões, parapeitos, fonte | Blocos grandes, cinza quente, juntas escuras, cantos gastos | Hipótese |
| Reboco | Paredes das construções | Creme envelhecido, manchas perto do chão | Hipótese |
| Madeira | Vigas, portas, janelas, placas | Escura, veio marcado | Hipótese |
| Telha | Telhados | Barro marrom-avermelhado, fiadas grossas | Hipótese |
| Ardósia | Um ou dois telhados, para variar (ferraria) | Cinza-azulada | Proposta do Game Director |
| Calçamento | Chão da cidade e dos corredores | Pedra irregular, cinza escuro | Já aprovado (decisões #121 e #122) |
| Grama | Campo | Verde fechado, com tufos | Já aprovado (#121) |
| Ferro | Ferragens, lampiões, ferraria | Quase preto, pouco brilho | Hipótese |
| Água | Fonte e fosso (decisão #141) | Azul-esverdeado escuro, pouca transparência | Já existe no cenário |

Regra de material: superfície fosca. Nada de metal espelhado nem de reflexo molhado.

## 6. Paleta

Parte das cores que você já aprovou no cenário atual (decisões #121 e #122), para a cidade nova não destoar do resto do jogo.

| Cor | Código | Uso |
|---|---|---|
| Grama | `#4D6B33` | Campo |
| Calçamento | `#5C574F` | Chão da cidade |
| Pedra | `#787369` | Muralha, fonte, parapeitos |
| Reboco | `#CCBDA1` | Paredes |
| Madeira | `#6E4729` | Vigas, portas |
| Telha | `#A14029` | Telhados |
| Ardósia | `#424A59` | Telhados de variação |
| Água | `#264F6B` | Fonte, fosso |
| Luz quente | `#FFD17A` | Janelas acesas, lampiões |

Regras: saturação contida; o ponto mais vivo da tela é o telhado e a luz quente; nenhuma cor nova entra sem passar por esta tabela.

## 7. Iluminação

- Fica o que existe: um sol com sombra, luz ambiente e sombreamento de contato.
- Clima levemente encoberto, coerente com a "chuva forte" que os guias citam. Chuva como efeito é outra etapa.
- Poucos pontos de luz quente (janelas, forja da ferraria), sem sombra própria, para não pesar.
- Sombra de canto pintada nos vértices de cada modelo, no Blender. É barata e dá volume.
- Nenhuma sombra ou brilho gravado na textura.

## 8. Nível de detalhe por tipo

| Tipo | Modelado | Na textura |
|---|---|---|
| Construção | Volumes, telhado com beiral, porta e janelas recuadas, vigas, chaminé, placa | Relevo de telha, reboco, veio da madeira |
| Muralha e portão | Blocos do topo, arco, contrafortes | Juntas de pedra, musgo |
| Fonte | Bacia, coluna, taça, borda | Desgaste, limo |
| Árvore | Tronco, galhos principais, copa em três ou quatro volumes | Folhagem |
| Pedra | Forma facetada | Rachaduras, musgo |
| Parapeito | Blocos e pilar de ponta | Juntas |

## 9. O que não fazer

- Realismo de fotografia, pedra espelhada, grama fio a fio.
- Casas genéricas espalhadas onde a planta não tem construção.
- Castelo, torre alta, catedral, moinho, mercado coberto: nada disso está na planta.
- Elementos de versões posteriores (rua das lojas, máquina do caos na praça) na cidade clássica.
- Cor fora da paleta; brilho forte; neblina colorida.
- Qualquer modelo, textura ou imagem tirado do jogo original.
