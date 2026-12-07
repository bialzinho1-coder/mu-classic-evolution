# Armas do cavaleiro: mãos e exigência de uso

**Estado: MÃOS APROVADAS pelo Diretor em 2026-12-07 ("Sim como o original"). EXIGÊNCIA DE USO APROVADA no mesmo dia, como no original ("Sim confirmado", decisão #170).** Nada aqui está no jogo ainda: falta o código e faltam as decisões de onde cada arma aparece, de 42 ou 51 armas e do dano.

## O que a pesquisa mostrou

Você lembrou certo. No original:

- **A arma exige pontos**, de Força e, em muitas, também de Agilidade. Não exige nível.
- **Só três armas desta lista exigem nível**, e é o nível 380: a Quebra-Espadas, a Flamberga e a Lâmina de Osso. Elas exigem o nível e os pontos.
- **A conta dos pontos** é: 20 + (número da arma × nível do monstro que a solta × 3 ÷ 100). O "número da arma" é o que as tabelas de item mostram (Espada Gigante: 140). A exigência de verdade sai da conta (Espada Gigante: 238 de Força).
- **Arma melhorada exige mais:** cada +1 conta como 3 níveis de queda a mais; a excelente, 25 a mais; cada nível da opção de dano adicional, 4 de Força a mais.
- **O que segura a arma forte no original não é o nível nem os pontos:** um cavaleiro que põe os pontos só no que a arma pede alcança 39 das 51 até o nível 51, e todas as que não pedem nível até o 156. O que segura é onde ela cai: só monstros de nível alto soltam as armas fortes.

Fonte: `Research/OpenMU` (código aberto, licença MIT), arquivos `VersionSeasonSix/Items/Weapons.cs` (os números de cada arma), `Initialization/Items/BuiltInItemStatProfiles.cs` e `GameLogic/ItemExtensions.cs` (a conta). As 51 armas foram conferidas uma a uma contra essa tabela (nível de queda, mãos e classe). Procurei uma segunda fonte na internet para a conta e **não achei**; ela está confirmada só pelo OpenMU.

**Correção:** na versão anterior deste arquivo a coluna "Exige no original" mostrava o número da tabela (por exemplo "FOR 140"), não a exigência de verdade. Agora mostra a exigência de verdade.

## Como ler

- **Mãos (aprovado):** como no original. Arma de duas mãos não deixa usar escudo.
- **Força / Agilidade:** os pontos que a arma +0 comum exige. Traço = não exige.
- **Nível:** o nível que a arma exige. Traço = não exige nível.
- **Mais cedo:** o nível em que um cavaleiro alcança a exigência se puser todos os pontos só nela (ele começa com 28 de Força e 20 de Agilidade e ganha 5 pontos por nível, igual ao original). É o piso; na prática vem depois, porque o jogador também põe pontos em Vitalidade e Energia.
- **Dano no original:** só para comparar a força entre as armas. Os números de dano do nosso jogo são outra escala e ainda não foram decididos.
- **Imagem:** `L2 nº 6` = lote 2, imagem 6 da folha numerada; `L3` = lote 3. `?` = encaixe sugerido por mim; troque à vontade.
- **Hoje no jogo:** a arma do catálogo atual que corresponde, com o que ela exige hoje.

## Resumo

- 51 armas: **24 de uma mão, 27 de duas mãos**.
- **19 exigem só Força; 32 exigem Força e Agilidade.** 3 exigem também o nível 380.
- 3 não caem de monstro no original (vêm de evento ou da máquina do Caos): Machado do Dragão do Caos, Espada Divina do Arcanjo, Haste Real Ancestral.
- Com imagem ou encaixe sugerido: **32**. Sem imagem: **19**.

## Espadas

| Código | Nome proposto | Original | Mãos | Força | Agilidade | Nível | Mais cedo | Dano no original | Imagem | Hoje no jogo |
|---|---|---|---|---|---|---|---|---|---|---|
| E01 | Espada Curta | Short Sword | uma | 25 | - | - | 1 | 3-7 | falta | 1 Espada Curta (nível 1) |
| E02 | Punhal de Ferro | Kris | uma | 27 | 27 | - | 3 | 6-11 | falta | - |
| E03 | Florete de Duelo | Rapier | uma | 33 | 30 | - | 4 | 9-15 | L3 nº 8? | - |
| E04 | Espada do Assassino | Sword of Assassin | uma | 41 | 34 | - | 7 | 12-18 | falta | 901 (nível 20, FOR 24) |
| E05 | Catana Temperada | Katana | uma | 58 | 39 | - | 11 | 16-26 | falta | - |
| E06 | Gládio | Gladius | uma | 86 | - | - | 13 | 20-30 | L3 nº 2? | 902 (nível 120, FOR 187) |
| E07 | Cutelo de Guerra | Falchion | uma | 106 | - | - | 17 | 24-34 | falta | - |
| E08 | Espada da Serpente | Serpent Sword | uma | 137 | - | - | 23 | 30-40 | L3 nº 6? | - |
| E09 | Espada da Salamandra | Sword of Salamander | **duas** | 118 | - | - | 19 | 32-46 | L3 nº 10? | - |
| E10 | Lâmina Larga | Blade | uma | 106 | 74 | - | 28 | 36-47 | L2 nº 1 | 903 (nível 220, FOR 422) |
| E11 | Sabre Pálido | Light Saber | **duas** | 116 | 92 | - | 33 | 47-61 | falta | - |
| E12 | Espada Lendária | Legendary Sword | **duas** | 178 | - | - | 31 | 56-72 | L3 nº 11? | - |
| E13 | Lâmina Dupla | Double Blade | uma | 120 | 120 | - | 40 | 48-56 | falta | - |
| E14 | Espada Gigante | Giant Sword | **duas** | 238 | - | - | 43 | 60-85 | L3 nº 12? | 904 (nível 380, FOR 912) |
| E15 | Espada Solar | Heliacal Sword | **duas** | 255 | - | - | 47 | 73-98 | L3 nº 7? | - |
| E16 | Espada do Relâmpago | Lightning Sword | uma | 179 | 108 | - | 49 | 59-67 | L3 nº 3? | - |
| E17 | Espada de Cristal | Crystal Sword | **duas** | 300 | 171 | - | 86 | 89-120 | L3 nº 15? | - |
| E18 | Espada da Destruição | Sword of Destruction | uma | 413 | 167 | - | 108 | 82-90 | L2 nº 18 | - |

## Machados

| Código | Nome proposto | Original | Mãos | Força | Agilidade | Nível | Mais cedo | Dano no original | Imagem | Hoje no jogo |
|---|---|---|---|---|---|---|---|---|---|---|
| M01 | Machadinha | Small Axe | uma | 21 | - | - | 1 | 1-6 | falta | - |
| M02 | Machado de Mão | Hand Axe | uma | 28 | - | - | 1 | 4-9 | falta | - |
| M03 | Machado de Duas Lâminas | Double Axe | uma | 57 | - | - | 7 | 14-24 | falta | - |
| M04 | Tomahawk | Tomahawk | uma | 74 | - | - | 11 | 18-28 | L2 nº 2? | - |
| M05 | Machado de Batalha | Battle Axe | **duas** | 128 | - | - | 21 | 36-44 | L2 nº 4? | - |
| M06 | Machado Nobre | Nikkea Axe | **duas** | 152 | - | - | 26 | 38-50 | L3 nº 4? | - |
| M07 | Machado do Abismo | Larkan Axe | **duas** | 213 | - | - | 38 | 54-67 | L2 nº 3 | - |
| M08 | Machado Crescente | Crescent Axe | **duas** | 182 | 84 | - | 45 | 69-89 | L2 nº 17? | - |
| M09 | Machado do Dragão do Caos | Chaos Dragon Axe | **duas** | 335 | 132 | - | 85 | 102-130 | L2 nº 14 | 45 (nível 70, FOR 110) |

## Maças e martelos

| Código | Nome proposto | Original | Mãos | Força | Agilidade | Nível | Mais cedo | Dano no original | Imagem | Hoje no jogo |
|---|---|---|---|---|---|---|---|---|---|---|
| C01 | Maça de Ferro | Mace | uma | 41 | - | - | 4 | 7-13 | falta | - |
| C02 | Estrela da Manhã | Morning Star | uma | 59 | - | - | 8 | 13-22 | L2 nº 20 | - |
| C03 | Mangual | Flail | uma | 72 | 53 | - | 17 | 22-32 | falta | - |
| C04 | Grande Martelo | Great Hammer | **duas** | 191 | - | - | 34 | 45-56 | L3 nº 14? | - |
| C05 | Estrela de Cristal | Crystal Morning Star | **duas** | 277 | - | - | 51 | 78-107 | falta | - |

## Lanças e armas de haste

| Código | Nome proposto | Original | Mãos | Força | Agilidade | Nível | Mais cedo | Dano no original | Imagem | Hoje no jogo |
|---|---|---|---|---|---|---|---|---|---|---|
| H01 | Acha Dupla | Double Poleaxe | **duas** | 47 | 39 | - | 9 | 19-31 | falta | - |
| H02 | Lança do Dragão | Dragon Lance | **duas** | 51 | 42 | - | 10 | 21-33 | falta | 27 (nível 300, FOR 620) |
| H03 | Alabarda | Halberd | **duas** | 59 | 48 | - | 13 | 25-35 | falta | - |
| H04 | Lança | Spear | **duas** | 68 | 54 | - | 16 | 30-41 | falta | 26 (nível 150, FOR 300) |
| H05 | Tridente Gigante | Giant Trident | **duas** | 98 | 46 | - | 21 | 35-43 | falta | - |
| H06 | Bardiche | Berdysh | **duas** | 108 | 75 | - | 28 | 42-54 | falta | - |
| H07 | Lança Leve | Light Spear | **duas** | 95 | 108 | - | 32 | 50-63 | L2 nº 15 | 25 (nível 50, FOR 150) |
| H08 | Lança da Serpente | Serpent Spear | **duas** | 144 | 61 | - | 33 | 58-80 | L3 nº 9? | - |
| H09 | Grande Foice | Great Scythe | **duas** | 165 | 101 | - | 45 | 71-92 | L2 nº 16, L3 nº 13? | - |
| H10 | Podão Infernal | Bill of Balrog | **duas** | 171 | 114 | - | 49 | 76-102 | L2 nº 13 | - |

## Posteriores (Parte 5)

| Código | Nome proposto | Original | Mãos | Força | Agilidade | Nível | Mais cedo | Dano no original | Imagem | Hoje no jogo |
|---|---|---|---|---|---|---|---|---|---|---|
| X01 | Espada Divina do Arcanjo | Divine Sword of Archangel | uma | 381 | 149 | - | 98 | 220-230 | L2 nº 5?, L2 nº 19 | - |
| X02 | Lança Dracônica | Dragon Spear | **duas** | 489 | 185 | - | 127 | 112-140 | L2 nº 9 | - |
| X03 | Quebra-Trevas | Dark Breaker | **duas** | 581 | 176 | - | 143 | 128-153 | L2 nº 10, L3 nº 1? | - |
| X04 | Alvorada | Daybreak | **duas** | 682 | 123 | - | 153 | 182-218 | L2 nº 12? | - |
| X05 | Quebra-Espadas | Sword Breaker | uma | 231 | 722 | **380** | 380 | 91-99 | L2 nº 7 | - |
| X06 | Flamberga | Flamberge | uma | 813 | 237 | **380** | 380 | 115-126 | L2 nº 6 | - |
| X07 | Lâmina do Cavaleiro | Knight Blade | uma | 507 | 179 | - | 129 | 107-115 | L3 nº 5? | - |
| X08 | Lâmina de Osso | Bone Blade | uma | 461 | 174 | **380** | 380 | 122-135 | L2 nº 8 | - |
| X09 | Haste Real Ancestral | Beuroba | **duas** | 690 | 130 | - | 156 | 190-226 | L2 nº 11 | - |

## Todas, da que se alcança mais cedo à mais tarde

| Mais cedo | Código | Nome proposto | Família | Mãos | Força | Agilidade | Nível |
|---|---|---|---|---|---|---|---|
| 1 | M01 | Machadinha | Machados | uma | 21 | - | - |
| 1 | E01 | Espada Curta | Espadas | uma | 25 | - | - |
| 1 | M02 | Machado de Mão | Machados | uma | 28 | - | - |
| 3 | E02 | Punhal de Ferro | Espadas | uma | 27 | 27 | - |
| 4 | C01 | Maça de Ferro | Maças | uma | 41 | - | - |
| 4 | E03 | Florete de Duelo | Espadas | uma | 33 | 30 | - |
| 7 | E04 | Espada do Assassino | Espadas | uma | 41 | 34 | - |
| 7 | M03 | Machado de Duas Lâminas | Machados | uma | 57 | - | - |
| 8 | C02 | Estrela da Manhã | Maças | uma | 59 | - | - |
| 9 | H01 | Acha Dupla | Lanças | duas | 47 | 39 | - |
| 10 | H02 | Lança do Dragão | Lanças | duas | 51 | 42 | - |
| 11 | E05 | Catana Temperada | Espadas | uma | 58 | 39 | - |
| 11 | M04 | Tomahawk | Machados | uma | 74 | - | - |
| 13 | H03 | Alabarda | Lanças | duas | 59 | 48 | - |
| 13 | E06 | Gládio | Espadas | uma | 86 | - | - |
| 16 | H04 | Lança | Lanças | duas | 68 | 54 | - |
| 17 | C03 | Mangual | Maças | uma | 72 | 53 | - |
| 17 | E07 | Cutelo de Guerra | Espadas | uma | 106 | - | - |
| 19 | E09 | Espada da Salamandra | Espadas | duas | 118 | - | - |
| 21 | H05 | Tridente Gigante | Lanças | duas | 98 | 46 | - |
| 21 | M05 | Machado de Batalha | Machados | duas | 128 | - | - |
| 23 | E08 | Espada da Serpente | Espadas | uma | 137 | - | - |
| 26 | M06 | Machado Nobre | Machados | duas | 152 | - | - |
| 28 | E10 | Lâmina Larga | Espadas | uma | 106 | 74 | - |
| 28 | H06 | Bardiche | Lanças | duas | 108 | 75 | - |
| 31 | E12 | Espada Lendária | Espadas | duas | 178 | - | - |
| 32 | H07 | Lança Leve | Lanças | duas | 95 | 108 | - |
| 33 | E11 | Sabre Pálido | Espadas | duas | 116 | 92 | - |
| 33 | H08 | Lança da Serpente | Lanças | duas | 144 | 61 | - |
| 34 | C04 | Grande Martelo | Maças | duas | 191 | - | - |
| 38 | M07 | Machado do Abismo | Machados | duas | 213 | - | - |
| 40 | E13 | Lâmina Dupla | Espadas | uma | 120 | 120 | - |
| 43 | E14 | Espada Gigante | Espadas | duas | 238 | - | - |
| 45 | H09 | Grande Foice | Lanças | duas | 165 | 101 | - |
| 45 | M08 | Machado Crescente | Machados | duas | 182 | 84 | - |
| 47 | E15 | Espada Solar | Espadas | duas | 255 | - | - |
| 49 | E16 | Espada do Relâmpago | Espadas | uma | 179 | 108 | - |
| 49 | H10 | Podão Infernal | Lanças | duas | 171 | 114 | - |
| 51 | C05 | Estrela de Cristal | Maças | duas | 277 | - | - |
| 85 | M09 | Machado do Dragão do Caos | Machados | duas | 335 | 132 | - |
| 86 | E17 | Espada de Cristal | Espadas | duas | 300 | 171 | - |
| 98 | X01 | Espada Divina do Arcanjo | Posteriores | uma | 381 | 149 | - |
| 108 | E18 | Espada da Destruição | Espadas | uma | 413 | 167 | - |
| 127 | X02 | Lança Dracônica | Posteriores | duas | 489 | 185 | - |
| 129 | X07 | Lâmina do Cavaleiro | Posteriores | uma | 507 | 179 | - |
| 143 | X03 | Quebra-Trevas | Posteriores | duas | 581 | 176 | - |
| 153 | X04 | Alvorada | Posteriores | duas | 682 | 123 | - |
| 156 | X09 | Haste Real Ancestral | Posteriores | duas | 690 | 130 | - |
| 380 | X05 | Quebra-Espadas | Posteriores | uma | 231 | 722 | 380 |
| 380 | X06 | Flamberga | Posteriores | uma | 813 | 237 | 380 |
| 380 | X08 | Lâmina de Osso | Posteriores | uma | 461 | 174 | 380 |

## Dois desenhos para a mesma arma

- **H09**: L2 nº 16 e L3 nº 13?.
- **X01**: L2 nº 5? e L2 nº 19.
- **X03**: L2 nº 10 e L3 nº 1?.

Em cada caso fica um só, ou o segundo vira outra arma (o que aumenta a contagem acima de 51).

## O que falta desenhar

E01 (Espada Curta), E02 (Punhal de Ferro), E04 (Espada do Assassino), E05 (Catana Temperada), E07 (Cutelo de Guerra), E11 (Sabre Pálido), E13 (Lâmina Dupla), M01 (Machadinha), M02 (Machado de Mão), M03 (Machado de Duas Lâminas), C01 (Maça de Ferro), C03 (Mangual), C05 (Estrela de Cristal), H01 (Acha Dupla), H02 (Lança do Dragão), H03 (Alabarda), H04 (Lança), H05 (Tridente Gigante), H06 (Bardiche).

Do lote 1 ainda dá para refazer em tamanho grande, com `prompts/refazer_lote1.txt`: a nº 1 (serve de E01, Espada Curta), a nº 5 (E05, espada curva) e a nº 7 (E07, cutelo).

## O que muda no jogo se for assim

1. **As nove armas de hoje mudam de exigência.** Hoje cada uma exige um nível e uma Força da curva das decisões #41 e #52. Como no original: 901 (Espada do Assassino) passa de nível 20 e FOR 24 para FOR 41 e AGI 34, sem nível; 902 (Gládio) de nível 120 e FOR 187 para FOR 86; 903 (Lâmina Larga) de nível 220 e FOR 422 para FOR 106 e AGI 74; 904 (Espada Gigante) de nível 380 e FOR 912 para FOR 238; Lança do Dragão de nível 300 e FOR 620 para FOR 51 e AGI 42; Machado do Dragão do Caos de nível 70 e FOR 110 para FOR 335 e AGI 132.
2. **O jogo hoje só sabe exigir um atributo por item.** Para Força e Agilidade juntas é preciso mudar o catálogo, a regra de equipar, a mensagem de rede e a tela do item (servidor e cliente).
3. **Onde cada arma aparece passa a ser o que segura a progressão.** Se o Hanzo vender todas, um cavaleiro de nível 150 compra a melhor espada. Como no original, a arma forte tem de vir só de monstro forte (ou de evento). Isto é a decisão seguinte.
4. **Só o cavaleiro muda.** As outras sete classes clássicas continuam nos quatro degraus da #52 até decisão própria.
5. **Dano:** não está decidido aqui. A coluna "Dano no original" é só referência.

**Não conferido:** a conta contra o jogo original rodando (só contra o código do OpenMU); as animações do herói são de uma mão, sem pegada de duas mãos nem pose de lança.
